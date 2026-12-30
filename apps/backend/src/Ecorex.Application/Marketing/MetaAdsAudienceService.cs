using System.Text;
using Ecorex.Application.Admin;
using Ecorex.Application.Common;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Marketing;

// ===========================================================================
// ADR-0273: publico por perfil para promocionar en Meta. Publicos guardados con nombre (ej. "Duenos de clinicas") y
// "Sugerir con IA": la empresa describe a su cliente ideal, la IA propone terminos y ECOREX los busca en Meta para
// devolver perfiles REALES (con id de Meta). Nada se aplica solo: la persona elige que perfiles deja.
// ===========================================================================

/// <summary>Publico guardado tal como lo ve la UI.</summary>
public sealed record MetaAdAudienceDto(
    Guid Id, string Nombre, string? Descripcion, MetaAdsPublico Publico, string PublicoTexto, string? CreatedByName,
    DateTimeOffset CreatedAt, long Version);

/// <summary>Crear (Id null) o actualizar un publico guardado. Concurrencia optimista por Version.</summary>
public sealed record GuardarPublicoAdsRequest(Guid? Id, long Version, string Nombre, string? Descripcion, MetaAdsPublico Publico);

/// <summary>Lo que devuelve "Sugerir con IA": perfiles reales de Meta para elegir, edad sugerida y por que.</summary>
public sealed record SugerenciaPublicoDto(
    bool Ok, string? Error, IReadOnlyList<MetaPerfilHallado> Perfiles, int? EdadMin, int? EdadMax, string? Explicacion);

public interface IMetaAdsAudienceService
{
    Task<IReadOnlyList<MetaAdAudienceDto>> ListarAsync(CancellationToken ct = default);

    Task<MarketingResult> GuardarAsync(GuardarPublicoAdsRequest req, CancellationToken ct = default);

    /// <summary>Borrado logico. Las promociones ya creadas no cambian (guardan su propia copia del publico).</summary>
    Task<MarketingResult> EliminarAsync(Guid id, CancellationToken ct = default);

    /// <summary>La IA propone terminos para el cliente ideal y se buscan en Meta con la cuenta publicitaria.</summary>
    Task<SugerenciaPublicoDto> SugerirAsync(Guid adAccountId, string descripcion, CancellationToken ct = default);
}

public sealed class MetaAdsAudienceService : IMetaAdsAudienceService
{
    /// <summary>Maximo de perfiles que devuelve una sugerencia (la persona elige cuales deja).</summary>
    public const int MaxSugeridos = 18;

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IMetaAdsService _ads;
    private readonly ISecretProtector _secrets;
    private readonly IAiProviderClient _ai;
    private readonly IAiUsageService _usage;
    private readonly IAuditWriter _audit;
    private readonly TimeProvider _clock;

    public MetaAdsAudienceService(IApplicationDbContext db, ITenantContext tenant, IMetaAdsService ads, ISecretProtector secrets,
        IAiProviderClient ai, IAiUsageService usage, IAuditWriter audit, TimeProvider clock)
    {
        _db = db;
        _tenant = tenant;
        _ads = ads;
        _secrets = secrets;
        _ai = ai;
        _usage = usage;
        _audit = audit;
        _clock = clock;
    }

    public async Task<IReadOnlyList<MetaAdAudienceDto>> ListarAsync(CancellationToken ct = default)
    {
        var filas = await _db.MarketingAdAudiences.AsNoTracking().OrderBy(x => x.Nombre).ToListAsync(ct);
        return filas.Select(Map).ToList();
    }

    public async Task<MarketingResult> GuardarAsync(GuardarPublicoAdsRequest req, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MarketingResult.Mal("No hay empresa activa."); }
        var nombre = (req.Nombre ?? string.Empty).Trim();
        if (nombre.Length == 0) { return MarketingResult.Mal("Ponle un nombre al publico (ej. Duenos de clinicas)."); }
        if (nombre.Length > 150) { return MarketingResult.Mal("El nombre es muy largo (maximo 150 letras)."); }
        var desc = string.IsNullOrWhiteSpace(req.Descripcion) ? null : req.Descripcion.Trim();
        if (desc is { Length: > 1000 }) { desc = desc[..1000]; }
        var err = ValidarPublico(req.Publico);
        if (err is not null) { return MarketingResult.Mal(err); }

        var clave = MetaAdsRules.SinTildes(nombre);
        var nombres = await _db.MarketingAdAudiences.AsNoTracking().Where(x => x.Id != (req.Id ?? Guid.Empty))
            .Select(x => x.Nombre).ToListAsync(ct);
        if (nombres.Any(x => MetaAdsRules.SinTildes(x) == clave)) { return MarketingResult.Mal("Ya hay un publico con ese nombre."); }

        MarketingAdAudience fila;
        if (req.Id is Guid id)
        {
            var f = await _db.MarketingAdAudiences.FirstOrDefaultAsync(x => x.Id == id, ct);
            if (f is null) { return MarketingResult.Mal("Ese publico ya no existe."); }
            if (f.Version != req.Version) { return MarketingResult.Mal("Alguien mas cambio este publico. Vuelve a abrirlo."); }
            fila = f;
        }
        else
        {
            fila = new MarketingAdAudience { TenantId = tenantId, CreatedByName = await NombreActualAsync(ct) };
            _db.MarketingAdAudiences.Add(fila);
        }
        fila.Nombre = nombre;
        fila.Descripcion = desc;
        fila.Publico = MetaAdsRules.PublicoAJson(req.Publico);
        _audit.Write(_tenant.UserId ?? Guid.Empty, req.Id is null ? "meta-audience.create" : "meta-audience.update",
            nameof(MarketingAdAudience), fila.Id, previousValue: null, new { fila.Nombre, Perfiles = req.Publico.PerfilesOVacio.Count },
            tenantId: tenantId);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return MarketingResult.Mal("Alguien mas cambio este publico. Vuelve a abrirlo.");
        }
        return MarketingResult.Bien(fila.Id);
    }

    public async Task<MarketingResult> EliminarAsync(Guid id, CancellationToken ct = default)
    {
        var f = await _db.MarketingAdAudiences.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (f is null) { return MarketingResult.Mal("Ese publico ya no existe."); }
        f.IsDeleted = true;
        f.DeletedAt = _clock.GetUtcNow();
        _audit.Write(_tenant.UserId ?? Guid.Empty, "meta-audience.delete", nameof(MarketingAdAudience), f.Id, previousValue: null,
            new { f.Nombre }, tenantId: f.TenantId);
        await _db.SaveChangesAsync(ct);
        return MarketingResult.Bien(f.Id);
    }

    public async Task<SugerenciaPublicoDto> SugerirAsync(Guid adAccountId, string descripcion, CancellationToken ct = default)
    {
        var texto = (descripcion ?? string.Empty).Trim();
        if (texto.Length < 10) { return Mal("Describe un poco mas a tu cliente ideal (quien es, a que se dedica, que cargo tiene)."); }
        if (texto.Length > 1000) { texto = texto[..1000]; }

        var agent = await _db.AiAgents.AsNoTracking().Where(a => a.IsActive).OrderBy(a => a.SortOrder).FirstOrDefaultAsync(ct);
        if (agent is null) { return Mal("No hay un agente de IA activo en la empresa."); }
        var cfg = await _db.AiProviderConfigs.AsNoTracking().FirstOrDefaultAsync(c => c.Provider == agent.Provider, ct);
        if (cfg is null || !cfg.IsEnabled || string.IsNullOrWhiteSpace(cfg.ApiKeyEncrypted))
        {
            return Mal($"El proveedor de IA {agent.Provider} no esta habilitado en la plataforma.");
        }
        string apiKey;
        try { apiKey = _secrets.Unprotect(cfg.ApiKeyEncrypted); }
        catch { return Mal($"La clave del proveedor de IA {agent.Provider} no se pudo leer."); }
        var model = !string.IsNullOrWhiteSpace(agent.Model) ? agent.Model!
            : !string.IsNullOrWhiteSpace(cfg.Model) ? cfg.Model! : AiProviderCatalog.For(agent.Provider).DefaultModel;

        AiChatResult resp;
        try
        {
            resp = await _ai.CompleteAsync(agent.Provider, apiKey, cfg.BaseUrl, model, PromptSistema(),
                [new AiChatTurn("user", "CLIENTE IDEAL:\n" + texto)], ct);
        }
        catch (Exception)
        {
            await Registrar(agent.Id, agent.Provider, model, 0, 0, false, ct);
            return Mal("La IA no respondio. Intenta de nuevo en un momento.");
        }
        await Registrar(agent.Id, agent.Provider, model, resp.InputTokens, resp.OutputTokens, resp.Ok, ct);
        var sug = resp.Ok ? MetaAdsRules.LeerSugerenciaIa(resp.Text) : null;
        if (sug is null) { return Mal("La IA no devolvio una propuesta clara. Describe al cliente con otras palabras e intenta de nuevo."); }

        // Cada termino se busca en Meta: solo quedan perfiles que existen (con id). Meta empareja por palabra y trae
        // ruido (ej. "clinica" -> "Gobierno del Reino Unido"), asi que se juntan varios candidatos por termino y una
        // segunda pasada de la IA descarta los que no describen al cliente ideal.
        var candidatos = new List<(MetaPerfilHallado Perfil, int Puesto)>();
        string? errorMeta = null;
        async Task Buscar(IEnumerable<string> terminos, MetaAdsPerfilTipo tipo, int tope)
        {
            foreach (var t in terminos)
            {
                if (candidatos.Count >= tope) { return; }
                var r = await _ads.BuscarPerfilesAsync(adAccountId, t, tipo, ct);
                errorMeta ??= r.Error;
                var puesto = 0;
                foreach (var h in r.Perfiles.Take(PorTermino))
                {
                    if (candidatos.Count >= tope) { return; }
                    if (!candidatos.Any(x => x.Perfil.Tipo == h.Tipo && x.Perfil.Id == h.Id)) { candidatos.Add((h, puesto++)); }
                }
            }
        }
        // Tope acumulado por tipo: sin el, industrias y cargos llenan el cupo y los intereses no se buscan.
        const int max = MetaAdsRules.MaxCandidatosFiltro;
        await Buscar(sug.Industrias, MetaAdsPerfilTipo.Industria, max / 3);
        await Buscar(sug.Cargos, MetaAdsPerfilTipo.Cargo, max * 2 / 3);
        await Buscar(sug.Intereses, MetaAdsPerfilTipo.Interes, max);
        if (candidatos.Count == 0 && errorMeta is not null) { return Mal("Meta no dejo buscar: " + errorMeta); }
        if (candidatos.Count == 0)
        {
            return Mal("Meta no encontro perfiles para lo que propuso la IA. Prueba el buscador con palabras como \"clinica\" o \"gerente\".");
        }

        var lista = candidatos.Select(x => x.Perfil).ToList();
        var quedan = await FiltrarAsync(agent.Id, agent.Provider, apiKey, cfg.BaseUrl, model, texto, lista, ct);
        // Respaldo si el filtro falla o no deja nada: los primeros de cada busqueda, como antes.
        var hallados = quedan is { Count: > 0 }
            ? MetaAdsRules.RepartirPorTipo(quedan.Select(i => lista[i]), MaxSugeridos)
            : MetaAdsRules.RepartirPorTipo(candidatos.Where(x => x.Puesto < 2).Select(x => x.Perfil), MaxSugeridos);
        return new SugerenciaPublicoDto(true, null, hallados, sug.EdadMin, sug.EdadMax, sug.Explicacion);
    }

    /// <summary>Candidatos que se toman de cada busqueda en Meta antes del filtro de la IA.</summary>
    private const int PorTermino = 4;

    /// <summary>Segunda pasada: la IA deja solo los perfiles que describen al cliente. Null si no se pudo filtrar.</summary>
    private async Task<IReadOnlyList<int>?> FiltrarAsync(Guid agentId, Ecorex.Domain.Enums.AiProvider provider, string apiKey,
        string? baseUrl, string model, string cliente, IReadOnlyList<MetaPerfilHallado> candidatos, CancellationToken ct)
    {
        AiChatResult resp;
        try
        {
            resp = await _ai.CompleteAsync(provider, apiKey, baseUrl, model, PromptFiltro(),
                [new AiChatTurn("user", "CLIENTE IDEAL:\n" + cliente + "\n\nPERFILES DE META:\n" + MetaAdsRules.ListaParaFiltro(candidatos))], ct);
        }
        catch (Exception)
        {
            await Registrar(agentId, provider, model, 0, 0, false, ct);
            return null;
        }
        await Registrar(agentId, provider, model, resp.InputTokens, resp.OutputTokens, resp.Ok, ct);
        return resp.Ok ? MetaAdsRules.LeerFiltroIa(resp.Text, candidatos.Count) : null;
    }

    internal static string PromptFiltro()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Eres experto en publicidad de Meta (Facebook e Instagram) para empresas de Colombia y Latinoamerica.");
        sb.AppendLine("Te paso el CLIENTE IDEAL de una empresa y una lista numerada de PERFILES DE META (segmentacion detallada).");
        sb.AppendLine("Meta los encontro buscando por palabras, asi que muchos no tienen que ver con el cliente.");
        sb.AppendLine("Quedate SOLO con los perfiles que de verdad describen a ese cliente: su cargo, su sector o sus intereses de trabajo.");
        sb.AppendLine("DESCARTA:");
        sb.AppendLine("- Los que solo coinciden por una palabra pero son de otro tema, otro pais u otra profesion (mira la ruta entre corchetes).");
        sb.AppendLine("- Los temas de consumo masivo que no distinguen a ese cliente (ej. dieta, bienestar personal).");
        sb.AppendLine("- Los que tocan datos sensibles (condiciones de salud, religion, politica, orientacion sexual).");
        sb.AppendLine("Responde SOLO un JSON, sin texto antes ni despues: {\"quedan\":[1,4,7]} con los numeros de los que se quedan.");
        return sb.ToString();
    }

    // ------------------------------------------------------------------ apoyo

    internal static string? ValidarPublico(MetaAdsPublico p)
    {
        if (p.Paises.Count == 0 && p.Ciudades.Count == 0) { return "El publico necesita al menos un pais o una ciudad."; }
        if (p.Ciudades.Count > MetaAdsRules.MaxCiudades) { return $"Maximo {MetaAdsRules.MaxCiudades} ciudades."; }
        if (p.EdadMin < MetaAdsRules.EdadMinima || p.EdadMax > MetaAdsRules.EdadMaxima || p.EdadMin > p.EdadMax)
        {
            return $"La edad va de {MetaAdsRules.EdadMinima} a {MetaAdsRules.EdadMaxima} y la minima no puede pasar la maxima.";
        }
        var err = MetaAdsRules.ValidarPerfiles(p.PerfilesOVacio);
        if (err is not null) { return err; }
        return MetaAdsRules.PublicoAJson(p).Length > MetaAdsRules.MaxPublicoJson
            ? "El publico es demasiado grande: quita algunas ciudades o perfiles." : null;
    }

    internal static string PromptSistema()
    {
        var sb = new StringBuilder();
        sb.AppendLine("Eres experto en publicidad de Meta (Facebook e Instagram) para empresas de Colombia y Latinoamerica.");
        sb.AppendLine("Te describen el CLIENTE IDEAL de una empresa. Propone como encontrarlo con la segmentacion detallada de Meta.");
        sb.AppendLine("Responde SOLO un JSON, sin texto antes ni despues, con esta forma:");
        sb.AppendLine("{\"industrias\":[...],\"cargos\":[...],\"intereses\":[...],\"edad_min\":30,\"edad_max\":60,\"explicacion\":\"...\"}");
        sb.AppendLine("REGLAS:");
        sb.AppendLine("- Cada lista: de 2 a 6 TERMINOS DE BUSQUEDA cortos (1 a 3 palabras), no frases.");
        sb.AppendLine("- industrias: sectores laborales como los nombra Meta (ej. \"salud\", \"servicios medicos\", \"administracion\").");
        sb.AppendLine("- cargos: puestos de trabajo (ej. \"gerente\", \"director medico\", \"propietario\", \"medico\").");
        sb.AppendLine("- intereses: temas que le interesan a ese cliente (ej. \"clinica\", \"hospital\", \"gestion empresarial\").");
        sb.AppendLine("- Escribe los terminos en espanol; si un termino es mas comun en ingles en Meta, agregalo tambien en ingles.");
        sb.AppendLine("- No uses condiciones de salud, religion, politica, orientacion sexual ni datos sensibles de las personas.");
        sb.AppendLine("- edad_min y edad_max entre 18 y 65, segun la edad tipica de ese cliente.");
        sb.AppendLine("- explicacion: una o dos frases en espanol sencillo de por que ese publico.");
        return sb.ToString();
    }

    private static SugerenciaPublicoDto Mal(string error) => new(false, error, Array.Empty<MetaPerfilHallado>(), null, null, null);

    private static MetaAdAudienceDto Map(MarketingAdAudience f)
    {
        var p = MetaAdsRules.PublicoDeJson(f.Publico);
        return new MetaAdAudienceDto(f.Id, f.Nombre, f.Descripcion, p, MetaAdsRules.DescribirPublico(p), f.CreatedByName, f.CreatedAt, f.Version);
    }

    private async Task Registrar(Guid agentId, Ecorex.Domain.Enums.AiProvider provider, string model, int input, int output, bool ok, CancellationToken ct)
    {
        try { await _usage.RecordAsync(agentId, provider, model, input, output, "marketing-ads-publico", ok, ct); }
        catch { /* el conteo de consumo no debe tumbar la sugerencia */ }
    }

    private async Task<string?> NombreActualAsync(CancellationToken ct)
    {
        if (_tenant.UserId is not Guid platformUserId) { return null; }
        var u = await _db.TenantUsers.AsNoTracking().Where(x => x.PlatformUserId == platformUserId)
            .Select(x => new { x.Email, Nombre = x.PlatformUser != null ? x.PlatformUser.DisplayName : null }).FirstOrDefaultAsync(ct);
        return u is null ? null : MarketingService.Clip(string.IsNullOrWhiteSpace(u.Nombre) ? u.Email : u.Nombre, 150);
    }
}
