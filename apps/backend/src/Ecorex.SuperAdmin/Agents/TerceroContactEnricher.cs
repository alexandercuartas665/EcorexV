using System.Text;
using System.Text.Json.Nodes;
using Ecorex.Application.Common;
using Ecorex.Application.Gestor;
using Ecorex.Application.Scraping;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.SuperAdmin.Agents;

/// <summary>Resultado de completar los datos de UN tercero (ADR-0230). <see cref="Detail"/> = resumen legible de lo
/// que se escribio (va al run como ExternalRef); <see cref="Error"/> = motivo si no se pudo (Failed/Skipped).</summary>
public sealed record ContactEnrichOutcome(ContactWorkflowRunStatus Status, string? Detail, string? Error);

/// <summary>Completa el telefono y/o el correo de UNA empresa del Directorio con la Colmena (ADR-0230).</summary>
public interface ITerceroContactEnricher
{
    Task<ContactEnrichOutcome> EnrichAsync(Guid terceroId, ContactWorkflowEnrichParams p, CancellationToken ct = default);
}

/// <summary>
/// Paso "Completar datos" del motor de acciones por filtro (ADR-0230). Para UNA empresa a la que le falta el
/// telefono o el correo:
/// <list type="number">
///   <item>la Colmena abre su ficha de Google Maps (la guardada en la ficha base, o busca nombre + ciudad + pais) y
///         el agente IA devuelve nombre de la ficha, telefono, sitio web y correo (mismo orquestador y allow-list
///         que el buscador de contactos);</item>
///   <item>si la ficha NO corresponde al nombre del tercero (<see cref="ContactEnrichRules.NameMatches"/>) se descarta:
///         el dato se escribe directo, sin revision, asi que ante la duda no se escribe;</item>
///   <item>el SERVIDOR (no la Colmena) lee el sitio web propio con guardas anti-SSRF para el correo y, si Maps no lo
///         dio, el telefono (mismas reglas del buscador: correos del dominio propio primero);</item>
///   <item>escribe SOLO los campos vacios (nunca pisa), completa sitio_web/maps_url de la ficha base si faltan y deja
///         una nota en la bitacora del tercero, todo en un unico SaveChanges (transaccional).</item>
/// </list>
/// </summary>
public sealed class TerceroContactEnricher(
    IApplicationDbContext db,
    ITenantContext tenant,
    IAiStepOrchestrator orchestrator,
    IScrapeFetcher fetcher,
    ILogger<TerceroContactEnricher> log) : ITerceroContactEnricher
{
    /// <summary>Autor de la nota de bitacora que deja cada dato completado.</summary>
    public const string Autor = "Colmena (Completar datos)";

    public async Task<ContactEnrichOutcome> EnrichAsync(
        Guid terceroId, ContactWorkflowEnrichParams p, CancellationToken ct = default)
    {
        if (tenant.TenantId is not Guid tenantId) { return Fail("Sin tenant activo."); }

        var t = await db.Terceros.FirstOrDefaultAsync(x => x.Id == terceroId, ct);
        if (t is null || t.Estado == TerceroEstado.Inactivo)
        {
            return new(ContactWorkflowRunStatus.Skipped, null, "El contacto ya no existe o esta inactivo.");
        }
        if (t.Tipo != TerceroTipo.Empresa)
        {
            return new(ContactWorkflowRunStatus.Skipped, null, "Solo se completan datos de empresas.");
        }

        var needTel = p.Telefono && string.IsNullOrWhiteSpace(t.Telefono);
        var needMail = p.Correo && string.IsNullOrWhiteSpace(t.Email);
        if (!needTel && !needMail) { return new(ContactWorkflowRunStatus.Skipped, null, "Ya tenia los datos."); }

        if (string.IsNullOrWhiteSpace(p.ClientId) || p.AgenteId is not Guid agentId)
        {
            return Fail("Elige el agente Colmena y el agente IA en el paso.");
        }
        var agent = await db.AiAgents.AsNoTracking().FirstOrDefaultAsync(a => a.Id == agentId, ct);
        if (agent is null) { return Fail("El agente IA elegido ya no existe."); }
        var providerCfg = await db.AiProviderConfigs.AsNoTracking()
            .FirstOrDefaultAsync(c => c.Provider == agent.Provider && c.IsEnabled, ct);
        if (providerCfg is null)
        {
            return Fail($"El proveedor {agent.Provider} del agente no esta habilitado (Super Admin -> Servidores de IA).");
        }

        var (fichaSitio, fichaMaps) = ReadBaseFicha(t.FichasJson);

        // 1) Ficha de Google Maps con la Colmena.
        var sink = new CaptureRowSink();
        var ctx = new AiStepContext(
            p.ClientId!, tenantId, BuildInstruction(agent, t.Nombre, t.Ciudad, p.Pais, fichaMaps),
            Guid.Empty, ContactSearchRunner.BrowserToolsForSearch,
            MaxSteps: 12, MaxSeconds: 180, AiProviderId: providerCfg.Id, Secret: null,
            SinkOverride: sink, SessionKey: null, ExtractScrollRounds: 4);
        var outcome = await orchestrator.RunAsync(ctx, ct);

        string? mapsTel = null, mapsMail = null, mapsWeb = null, mapsUrl = null, descartada = null;
        if (sink.Row is { } row)
        {
            var fichaNombre = ProspectoSearchRowSink.Pick(row, "nombre", "name", "empresa", "titulo");
            if (ContactEnrichRules.NameMatches(t.Nombre, fichaNombre))
            {
                mapsTel = ContactSearchRunner.NormalizePhone(
                    ProspectoSearchRowSink.Pick(row, "telefono", "phone", "tel", "celular") ?? string.Empty);
                mapsWeb = ProspectoSearchRowSink.SafeHttpUrl(
                    ProspectoSearchRowSink.Pick(row, "sitio_web", "website", "web", "sitio", "pagina"));
                mapsMail = ProspectoWebEnrichSink.CleanEmail(
                    ProspectoSearchRowSink.Pick(row, "correo", "email", "mail", "e-mail"));
                mapsUrl = ProspectoSearchRowSink.SafeHttpUrl(
                    ProspectoSearchRowSink.Pick(row, "maps_url", "url_ficha", "url"));
            }
            else
            {
                descartada = string.IsNullOrWhiteSpace(fichaNombre) ? "(sin nombre)" : fichaNombre!.Trim();
            }
        }

        // 2) Sitio web propio, leido por el servidor (correo y, si falta, telefono).
        var sitio = fichaSitio ?? mapsWeb;
        var webMails = new List<string>();
        var webPhones = new List<string>();
        if (sitio is not null && ((needMail && mapsMail is null) || (needTel && mapsTel is null)))
        {
            sitio = await ReadWebsiteAsync(sitio, webMails, webPhones, ct);
        }

        var tel = needTel ? mapsTel ?? webPhones.FirstOrDefault() : null;
        var mail = needMail
            ? mapsMail ?? ContactSearchRunner.RankEmailsByOwnDomain(ContactSearchRunner.DistinctKeep(webMails), sitio ?? string.Empty).FirstOrDefault()
            : null;

        // Sin fila y sin nada que escribir: si el agente NO alcanzo a leer Maps (Colmena apagada, bloqueo, tiempo) es un
        // fallo TECNICO y se reintenta; si si lo leyo, es que la empresa no tiene ficha (Sin datos, mas abajo).
        if (tel is null && mail is null && sink.Row is null && !outcome.Conclusive)
        {
            return Fail("La Colmena no pudo leer Google Maps: "
                + (outcome.Error ?? "la pagina no cargo o Google pidio una verificacion."));
        }

        // 3) Escritura: solo lo vacio; ficha base y nota en el MISMO SaveChanges (transaccional).
        var partes = new List<string>();
        if (tel is not null)
        {
            t.Telefono = tel;
            partes.Add($"Telefono {tel} ({(tel == mapsTel ? "Google Maps" : "sitio web")})");
        }
        if (mail is not null)
        {
            t.Email = mail;
            partes.Add($"Correo {mail} ({(mail == mapsMail ? "Google Maps" : "sitio web")})");
        }
        var fichas = MergeBaseFicha(t.FichasJson, fichaSitio is null ? sitio : null, fichaMaps is null ? mapsUrl : null);
        var fichaCambio = !string.Equals(fichas, t.FichasJson, StringComparison.Ordinal);
        if (fichaCambio) { t.FichasJson = fichas; }

        string detail;
        if (partes.Count > 0)
        {
            detail = string.Join("; ", partes);
            db.TerceroNotas.Add(new TerceroNota
            {
                TenantId = tenantId,
                TerceroId = t.Id,
                Accion = "Nota",
                Autor = Autor,
                Texto = "Datos completados por la Colmena: " + detail + "."
                    + (sitio is not null ? $" Sitio web: {sitio}." : string.Empty)
            });
        }
        else
        {
            detail = descartada is not null
                ? $"La ficha de Maps (\"{Clip(descartada, 60)}\") no coincide con el nombre: no se escribio nada."
                : sink.Row is null
                    ? "No se encontro la ficha de la empresa en Google Maps."
                    : "No se encontraron datos nuevos en Google Maps ni en el sitio web.";
        }

        if (partes.Count > 0 || fichaCambio) { await db.SaveChangesAsync(ct); }

        log.LogInformation("[COMPLETAR-DATOS] tercero={TerceroId} resultado=\"{Detail}\"", t.Id, detail);
        return new(partes.Count > 0 ? ContactWorkflowRunStatus.Sent : ContactWorkflowRunStatus.NoData, Clip(detail, 200), null);
    }

    private static ContactEnrichOutcome Fail(string error) => new(ContactWorkflowRunStatus.Failed, null, Clip(error, 600));

    private static string Clip(string s, int max) => s.Length <= max ? s : s[..max];

    /// <summary>Lee la pagina principal (con reintento al dominio raiz) y la de "Contacto" del mismo sitio; junta
    /// correos y telefonos. Devuelve la URL efectiva (raiz si hubo que caer a ella). Best-effort: nunca lanza.</summary>
    private async Task<string> ReadWebsiteAsync(string sitio, List<string> emails, List<string> phones, CancellationToken ct)
    {
        try
        {
            var res = await fetcher.FetchAsync(sitio, ct);
            if ((!res.Ok || string.IsNullOrWhiteSpace(res.Body)) && ContactSearchRunner.TryRootUrl(sitio) is string root)
            {
                var r2 = await fetcher.FetchAsync(root, ct);
                if (r2.Ok && !string.IsNullOrWhiteSpace(r2.Body)) { res = r2; sitio = root; }
            }
            if (!res.Ok || string.IsNullOrWhiteSpace(res.Body)) { return sitio; }

            emails.AddRange(ContactSearchRunner.ExtractAllEmails(res.Body!));
            phones.AddRange(ContactSearchRunner.ExtractPhones(res.Body!));
            if (ContactSearchRunner.FindContactLink(res.Body!, sitio) is string contacto)
            {
                var r3 = await fetcher.FetchAsync(contacto, ct);
                if (r3.Ok && !string.IsNullOrWhiteSpace(r3.Body))
                {
                    emails.AddRange(ContactSearchRunner.ExtractAllEmails(r3.Body!));
                    phones.AddRange(ContactSearchRunner.ExtractPhones(r3.Body!));
                }
            }
            var distinct = ContactSearchRunner.DistinctKeep(phones);
            phones.Clear();
            phones.AddRange(distinct);
        }
        catch (OperationCanceledException) { throw; }
        catch (Exception ex)
        {
            log.LogWarning("[COMPLETAR-DATOS] sitio={Sitio} error={Error}", sitio, ex.GetType().Name + ": " + ex.Message);
        }
        return sitio;
    }

    /// <summary>Sitio web y URL de Maps guardados en la ficha "base" del tercero (FichasJson), si los hay.</summary>
    internal static (string? Sitio, string? Maps) ReadBaseFicha(string? fichasJson)
    {
        if (string.IsNullOrWhiteSpace(fichasJson)) { return (null, null); }
        try
        {
            if (JsonNode.Parse(fichasJson) is JsonObject root && root["base"] is JsonObject b)
            {
                return (ProspectoSearchRowSink.SafeHttpUrl(Str(b["sitio_web"])),
                        ProspectoSearchRowSink.SafeHttpUrl(Str(b["maps_url"])));
            }
        }
        catch (System.Text.Json.JsonException) { }
        return (null, null);
    }

    /// <summary>Agrega sitio_web / maps_url a la ficha "base" SOLO si se pasan (el llamador ya verifico que faltaban).
    /// Conserva el resto de fichas y campos. Si el JSON existente es invalido, no lo toca.</summary>
    internal static string? MergeBaseFicha(string? fichasJson, string? sitio, string? maps)
    {
        if (sitio is null && maps is null) { return fichasJson; }
        JsonObject root;
        try
        {
            root = string.IsNullOrWhiteSpace(fichasJson)
                ? new JsonObject()
                : JsonNode.Parse(fichasJson) as JsonObject ?? new JsonObject();
        }
        catch (System.Text.Json.JsonException) { return fichasJson; }
        if (root["base"] is not JsonObject b)
        {
            b = new JsonObject();
            root["base"] = b;
        }
        if (sitio is not null && string.IsNullOrWhiteSpace(Str(b["sitio_web"]))) { b["sitio_web"] = sitio; }
        if (maps is not null && string.IsNullOrWhiteSpace(Str(b["maps_url"]))) { b["maps_url"] = maps; }
        return root.ToJsonString();
    }

    private static string? Str(JsonNode? n)
        => n is JsonValue v && v.TryGetValue<string>(out var s) ? s : null;

    /// <summary>Instruccion para el agente IA: abrir la ficha de Maps de la empresa y devolver UNA fila.</summary>
    internal static string BuildInstruction(AiAgent agent, string empresa, string? ciudad, string? pais, string? mapsUrl)
    {
        var sb = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(agent.SystemPrompt)) { sb.AppendLine(agent.SystemPrompt).AppendLine(); }
        sb.AppendLine($"Busca el TELEFONO, el SITIO WEB y el CORREO de la empresa \"{empresa}\".");
        if (!string.IsNullOrWhiteSpace(mapsUrl))
        {
            sb.AppendLine($"NAVEGA a su ficha de Google Maps: {mapsUrl}");
        }
        else
        {
            var q = string.Join(" ", new[] { empresa, ciudad, pais }
                .Where(x => !string.IsNullOrWhiteSpace(x)).Select(x => x!.Trim()));
            sb.AppendLine($"NAVEGA a https://www.google.com/maps/search/{Uri.EscapeDataString(q)} y, si sale una lista, "
                + "abre la ficha del resultado que corresponda a esa empresa (mismo nombre).");
        }
        sb.AppendLine("En la ficha toma: nombre (el titulo de la ficha, tal cual), telefono, sitio_web (URL http/https del "
            + "boton 'Sitio web') y correo (solo si la ficha lo muestra). NO navegues fuera de Google Maps. Si un dato "
            + "no aparece, dejalo vacio. NO inventes datos: si no encuentras la ficha de esa empresa, deja todo vacio.");
        sb.Append("Cuando termines, llama a 'guardar_filas' con UN solo objeto con las claves nombre, telefono, "
            + "sitio_web y correo.");
        return sb.ToString();
    }

    /// <summary>Sumidero que solo CAPTURA la primera fila con algun dato (no escribe en BD).</summary>
    internal sealed class CaptureRowSink : IScrapeRowSink
    {
        public IReadOnlyDictionary<string, string?>? Row { get; private set; }

        public Task<(int Inserted, int Updated, int Deleted)> IngestAsync(
            Guid containerId, Guid tenantId, string? mappingJson,
            IReadOnlyList<IReadOnlyDictionary<string, string?>> rows, CancellationToken ct = default)
        {
            if (Row is null)
            {
                Row = rows.FirstOrDefault(r => r.Values.Any(v => !string.IsNullOrWhiteSpace(v)));
            }
            return Task.FromResult((0, Row is null ? 0 : 1, 0));
        }
    }
}
