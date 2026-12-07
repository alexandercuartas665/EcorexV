using System.Net;
using Ecorex.Application.Common;
using Ecorex.Application.Notifications;
using Ecorex.Application.Scheduling;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ecorex.Application.DataContainers;

/// <summary>Libro de indicadores elegible para el token {libro.enlace} del aviso.</summary>
/// <param name="TieneEnlace">Tiene enlace publico vigente con el token guardado cifrado (generado desde ADR-0226).</param>
public sealed record ImportNotifyLibroRef(Guid Id, string Nombre, bool TieneEnlace);

/// <summary>
/// "Avisar al terminar" de un proceso de importacion o extraccion (ADR-0226). Config en
/// <c>ImportProcess.NotifyJson</c>; se dispara al cerrar la <c>ImportRun</c> (o la <c>ScrapeFlowRun</c> de un proceso
/// que programa un flujo). Best-effort: NUNCA lanza ni cambia el resultado de la corrida; el resultado del envio se
/// anota en el detalle de la corrida. Idempotente: la corrida se "reclama" con un UPDATE condicionado a
/// <c>NotifiedAt IS NULL</c>, asi dos cierres concurrentes no mandan dos avisos.
/// </summary>
public interface IImportProcessNotifyService
{
    Task<ImportNotifyConfig?> GetAsync(Guid processId, CancellationToken ct = default);

    /// <summary>Guarda (o borra con null) la config. Devuelve el error de validacion, o null si quedo guardada.</summary>
    Task<string?> SaveAsync(Guid processId, ImportNotifyConfig? cfg, CancellationToken ct = default);

    /// <summary>Manda el aviso con datos de ejemplo (sin tocar ninguna corrida), con la config del editor.</summary>
    Task<ImportNotifyOutcome> SendTestAsync(Guid processId, ImportNotifyConfig cfg, CancellationToken ct = default);

    /// <summary>Aviso de una ImportRun ya cerrada; null si no corresponde (sin config, ya avisada, condicion no cumple).</summary>
    Task<ImportNotifyOutcome?> NotifyImportRunAsync(Guid runId, CancellationToken ct = default);

    /// <summary>
    /// Aviso de una ScrapeFlowRun PROGRAMADA ya cerrada, a los procesos que programan ese flujo. La fila resumen de una
    /// secuencia de tramos (correlationId "seq...") avisa a los procesos CON secuencia, sumando los tramos; una corrida
    /// simple avisa a los procesos SIN secuencia. <paramref name="secuenciaEnCurso"/> = el flujo esta corriendo una
    /// secuencia: la corrida es un tramo y no avisa (avisa el resumen al final).
    /// </summary>
    Task<ImportNotifyOutcome?> NotifyFlowRunAsync(Guid flowRunId, bool secuenciaEnCurso, CancellationToken ct = default);

    /// <summary>Libros del tenant para el selector de {libro.enlace}.</summary>
    Task<IReadOnlyList<ImportNotifyLibroRef>> LibrosAsync(CancellationToken ct = default);
}

public sealed class ImportProcessNotifyService : IImportProcessNotifyService
{
    private const int MaxDetail = 600;
    private readonly IApplicationDbContextFactory _factory;
    private readonly INotificationChannelSender? _sender;
    private readonly INotifyLinkBuilder? _links;
    private readonly ISecretProtector? _protector;
    private readonly TimeProvider _time;
    private readonly ILogger<ImportProcessNotifyService> _log;

    public ImportProcessNotifyService(
        IApplicationDbContextFactory factory,
        INotificationChannelSender? sender = null,
        INotifyLinkBuilder? links = null,
        ISecretProtector? protector = null,
        TimeProvider? time = null,
        ILogger<ImportProcessNotifyService>? log = null)
    {
        _factory = factory;
        _sender = sender;
        _links = links;
        _protector = protector;
        _time = time ?? TimeProvider.System;
        _log = log ?? NullLogger<ImportProcessNotifyService>.Instance;
    }

    public async Task<ImportNotifyConfig?> GetAsync(Guid processId, CancellationToken ct = default)
    {
        await using var db = _factory.Create();
        var json = await db.ImportProcesses.AsNoTracking()
            .Where(p => p.Id == processId).Select(p => p.NotifyJson).FirstOrDefaultAsync(ct);
        return ImportNotifyRules.Parse(json);
    }

    public async Task<string?> SaveAsync(Guid processId, ImportNotifyConfig? cfg, CancellationToken ct = default)
    {
        string? json = null;
        if (cfg is not null)
        {
            if (cfg.Activo && ImportNotifyRules.Validar(cfg) is { } error)
            {
                return error;
            }

            json = ImportNotifyRules.Serialize(cfg);
            if (json.Length > ImportNotifyRules.MaxJson)
            {
                return "La configuracion del aviso es demasiado larga (acorta el mensaje o las listas).";
            }
        }

        await using var db = _factory.Create();
        var process = await db.ImportProcesses.FirstOrDefaultAsync(p => p.Id == processId, ct);
        if (process is null)
        {
            return "La programacion no existe.";
        }

        process.NotifyJson = json;
        await db.SaveChangesAsync(ct);
        return null;
    }

    public async Task<ImportNotifyOutcome> SendTestAsync(Guid processId, ImportNotifyConfig cfg, CancellationToken ct = default)
    {
        try
        {
            await using var db = _factory.Create();
            var proc = await db.ImportProcesses.AsNoTracking().Where(p => p.Id == processId)
                .Select(p => new { p.TenantId, p.Name, Modelo = p.Model != null ? p.Model.Name : null })
                .FirstOrDefaultAsync(ct);
            if (proc is null)
            {
                return new ImportNotifyOutcome(false, 0, 0, "La programacion no existe.");
            }

            var ahora = _time.GetUtcNow();
            var run = new ImportNotifyRun(true, 3, 1, 0, ahora.AddMinutes(-2), ahora, "Prueba del aviso (datos de ejemplo).");
            return await SendAsync(db, proc.TenantId, cfg, run, proc.Name, proc.Modelo, ct);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogWarning(ex, "[AVISO-IMPORT] fallo la prueba del aviso del proceso {Process}", processId);
            return new ImportNotifyOutcome(false, 0, 0, "No se pudo enviar: " + ex.Message);
        }
    }

    public async Task<ImportNotifyOutcome?> NotifyImportRunAsync(Guid runId, CancellationToken ct = default)
    {
        try
        {
            await using var db = _factory.Create();
            var run = await db.ImportRuns.AsNoTracking().Where(r => r.Id == runId)
                .Select(r => new
                {
                    r.TenantId,
                    r.ProcessId,
                    r.Result,
                    r.Inserted,
                    r.Updated,
                    r.Deleted,
                    r.FiredAt,
                    r.FinishedAt,
                    r.Detail,
                    r.NotifiedAt
                })
                .FirstOrDefaultAsync(ct);
            if (run is null || run.NotifiedAt is not null || run.Result is not (ImportRunResult.Ok or ImportRunResult.Error))
            {
                return null;
            }

            var proc = await db.ImportProcesses.AsNoTracking().Where(p => p.Id == run.ProcessId)
                .Select(p => new { p.Name, p.NotifyJson, Modelo = p.Model != null ? p.Model.Name : null })
                .FirstOrDefaultAsync(ct);
            var cfg = ImportNotifyRules.Parse(proc?.NotifyJson);
            var ok = run.Result == ImportRunResult.Ok;
            if (proc is null || cfg is null || !cfg.Activo || !ImportNotifyRules.DebeAvisar(cfg.Cuando, ok, run.Inserted, run.Updated))
            {
                return null;
            }

            // Reclamo atomico: solo el primero que pone NotifiedAt manda el aviso.
            var ahora = _time.GetUtcNow();
            var claimed = await db.ImportRuns.Where(r => r.Id == runId && r.NotifiedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.NotifiedAt, ahora), ct);
            if (claimed == 0)
            {
                return null;
            }

            var data = new ImportNotifyRun(ok, run.Inserted, run.Updated, run.Deleted, run.FiredAt, run.FinishedAt, run.Detail);
            var outcome = await SendAsync(db, run.TenantId, cfg, data, proc.Name, proc.Modelo, ct);
            var detail = AppendNote(run.Detail, outcome);
            await db.ImportRuns.Where(r => r.Id == runId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Detail, detail), ct);
            return outcome;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogWarning(ex, "[AVISO-IMPORT] fallo el aviso de la corrida {Run}", runId);
            return new ImportNotifyOutcome(false, 0, 0, "No se pudo enviar el aviso: " + ex.Message);
        }
    }

    public async Task<ImportNotifyOutcome?> NotifyFlowRunAsync(Guid flowRunId, bool secuenciaEnCurso, CancellationToken ct = default)
    {
        try
        {
            await using var db = _factory.Create();
            var run = await db.ScrapeFlowRuns.AsNoTracking().Where(r => r.Id == flowRunId)
                .Select(r => new
                {
                    r.TenantId,
                    r.FlowId,
                    r.Trigger,
                    r.Result,
                    r.Inserted,
                    r.Updated,
                    r.Deleted,
                    r.FiredAt,
                    r.FinishedAt,
                    r.Detail,
                    r.NotifiedAt,
                    r.CorrelationId,
                    FlowName = r.Flow != null ? r.Flow.Name : null
                })
                .FirstOrDefaultAsync(ct);
            if (run is null || run.NotifiedAt is not null || run.Trigger != ImportRunTrigger.Scheduled
                || run.Result is not (ImportRunResult.Ok or ImportRunResult.Error))
            {
                return null;
            }

            var esSecuencia = run.CorrelationId?.StartsWith("seq", StringComparison.Ordinal) == true;
            if (!esSecuencia && secuenciaEnCurso)
            {
                return null; // tramo de una secuencia: avisa el resumen al final.
            }

            var procs = await db.ImportProcesses.AsNoTracking()
                .Where(p => p.FlowId == run.FlowId && p.NotifyJson != null
                    && (esSecuencia ? p.SequenceJson != null : p.SequenceJson == null))
                .Select(p => new { p.Name, p.NotifyJson, Modelo = p.Model != null ? p.Model.Name : null })
                .ToListAsync(ct);
            var ok = run.Result == ImportRunResult.Ok;

            int ins = run.Inserted, upd = run.Updated, del = run.Deleted;
            if (esSecuencia)
            {
                // La fila resumen no trae conteos: se suman los tramos de esta secuencia (desde que arranco).
                var tramos = await db.ScrapeFlowRuns.AsNoTracking()
                    // Solo las corridas de tramo (programadas); los registros de cada paso van como Manual.
                    .Where(r => r.FlowId == run.FlowId && r.Id != flowRunId && r.FiredAt >= run.FiredAt
                        && r.Trigger == ImportRunTrigger.Scheduled
                        && r.FinishedAt != null && r.FinishedAt <= run.FinishedAt
                        && (r.CorrelationId == null || !r.CorrelationId.StartsWith("seq")))
                    .Select(r => new { r.Inserted, r.Updated, r.Deleted })
                    .ToListAsync(ct);
                ins = tramos.Sum(t => t.Inserted);
                upd = tramos.Sum(t => t.Updated);
                del = tramos.Sum(t => t.Deleted);
            }

            var aplican = procs
                .Select(p => (p.Name, p.Modelo, Cfg: ImportNotifyRules.Parse(p.NotifyJson)))
                .Where(p => p.Cfg is { Activo: true } c && ImportNotifyRules.DebeAvisar(c.Cuando, ok, ins, upd))
                .ToList();
            if (aplican.Count == 0)
            {
                return null;
            }

            var ahora = _time.GetUtcNow();
            var claimed = await db.ScrapeFlowRuns.Where(r => r.Id == flowRunId && r.NotifiedAt == null)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.NotifiedAt, ahora), ct);
            if (claimed == 0)
            {
                return null;
            }

            var data = new ImportNotifyRun(ok, ins, upd, del, run.FiredAt, run.FinishedAt, run.Detail);
            int enviados = 0, fallidos = 0;
            var notas = new List<string>();
            var todoOk = true;
            foreach (var (name, modelo, cfg) in aplican)
            {
                var o = await SendAsync(db, run.TenantId, cfg!, data, name, modelo ?? run.FlowName, ct);
                enviados += o.Enviados;
                fallidos += o.Fallidos;
                todoOk &= o.Ok && o.Fallidos == 0;
                notas.Add(aplican.Count > 1 ? $"{name}: {o.Detalle}" : o.Detalle);
            }

            var outcome = new ImportNotifyOutcome(todoOk, enviados, fallidos, string.Join(" | ", notas));
            var detail = AppendNote(run.Detail, outcome);
            await db.ScrapeFlowRuns.Where(r => r.Id == flowRunId)
                .ExecuteUpdateAsync(s => s.SetProperty(r => r.Detail, detail), ct);
            return outcome;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            _log.LogWarning(ex, "[AVISO-IMPORT] fallo el aviso de la corrida de flujo {Run}", flowRunId);
            return new ImportNotifyOutcome(false, 0, 0, "No se pudo enviar el aviso: " + ex.Message);
        }
    }

    public async Task<IReadOnlyList<ImportNotifyLibroRef>> LibrosAsync(CancellationToken ct = default)
    {
        await using var db = _factory.Create();
        var ahora = _time.GetUtcNow();
        var libros = await db.AnalisisLibros.AsNoTracking()
            .OrderBy(l => l.Nombre)
            .Select(l => new { l.Id, l.Nombre, l.Visibilidad })
            .ToListAsync(ct);
        var conEnlace = await db.AnalisisLibroTokens.AsNoTracking()
            .Where(t => t.RevokedAt == null && t.TokenProtected != null && (t.ExpiresAt == null || t.ExpiresAt > ahora))
            .Select(t => t.LibroId).Distinct().ToListAsync(ct);
        var set = conEnlace.ToHashSet();
        return libros.Select(l => new ImportNotifyLibroRef(l.Id, l.Nombre,
            l.Visibilidad == AnalisisVisibilidad.EnlacePublico && set.Contains(l.Id))).ToList();
    }

    // ---------------------------------------------------------------------------------------------------------

    private async Task<ImportNotifyOutcome> SendAsync(IApplicationDbContext db, Guid tenantId, ImportNotifyConfig cfg,
        ImportNotifyRun run, string? proceso, string? contenedor, CancellationToken ct)
    {
        if (ImportNotifyRules.Validar(cfg) is { } error)
        {
            return new ImportNotifyOutcome(false, 0, 0, error);
        }

        if (_sender is null)
        {
            return new ImportNotifyOutcome(false, 0, 0, "El envio de avisos no esta disponible.");
        }

        var tzId = await db.Tenants.AsNoTracking().Where(t => t.Id == tenantId)
            .Select(t => t.TimeZoneId).FirstOrDefaultAsync(ct);
        var zona = ScheduledJobRecurrence.ResolveTimeZone(tzId);
        var hoy = FechaRelativa.Hoy(_time.GetUtcNow(), zona);

        var notas = new List<string>();
        string? libroNombre = null, libroEnlace = null;
        if (cfg.LibroId is Guid libroId)
        {
            (libroNombre, libroEnlace) = await LibroEnlaceAsync(db, libroId, ct);
            if (string.IsNullOrEmpty(libroEnlace))
            {
                notas.Add("el libro no tiene enlace publico vigente (generalo de nuevo en Compartir)");
            }
        }

        var tokens = ImportNotifyRules.Tokens(run, proceso, contenedor, zona, libroNombre, libroEnlace);
        var mensaje = ImportNotifyRules.Render(string.IsNullOrWhiteSpace(cfg.Mensaje) ? ImportNotifyRules.DefaultMensaje : cfg.Mensaje, tokens, hoy);
        var asunto = ImportNotifyRules.Render(string.IsNullOrWhiteSpace(cfg.Asunto) ? ImportNotifyRules.DefaultAsunto : cfg.Asunto, tokens, hoy);

        int ok = 0, fail = 0;
        switch (cfg.Canal)
        {
            case NotifyChannel.WhatsAppGrupo:
                {
                    var sent = await _sender.SendWhatsAppGroupAsync(cfg.LineaId!.Value, cfg.GrupoJid!.Trim(), mensaje, Guid.Empty, ct);
                    Count(sent, "grupo de WhatsApp");
                    break;
                }

            case NotifyChannel.Telegram:
                {
                    var sent = await _sender.SendTelegramAsync(cfg.ChatId!.Trim(), mensaje, ct);
                    Count(sent, "Telegram");
                    break;
                }

            case NotifyChannel.Correo:
                {
                    var correos = await UserFieldAsync(db, cfg.UsuarioIds, email: true, ct);
                    correos.AddRange(ImportNotifyRules.NormalizarCorreos(cfg.Correos));
                    var html = ToHtml(mensaje, libroEnlace);
                    foreach (var c in correos.Distinct(StringComparer.OrdinalIgnoreCase))
                    {
                        Count(await _sender.SendEmailAsync(c, asunto, html, ct), c);
                    }

                    break;
                }

            case NotifyChannel.WhatsApp:
                {
                    var phones = (await UserFieldAsync(db, cfg.UsuarioIds, email: false, ct))
                        .Select(ImportNotifyRules.NormalizarTelefono).OfType<string>().ToList();
                    phones.AddRange(ImportNotifyRules.NormalizarTelefonos(cfg.Telefonos));
                    var vars = ImportNotifyRules.Variables(cfg.Variables, tokens, hoy);
                    var idioma = string.IsNullOrWhiteSpace(cfg.Idioma) ? null : cfg.Idioma.Trim();
                    foreach (var tel in phones.Distinct(StringComparer.Ordinal))
                    {
                        var r = await _sender.SendWhatsAppTemplateAsync(cfg.LineaId!.Value, tel, cfg.Plantilla!.Trim(), idioma, vars,
                            Guid.Empty, cancellationToken: ct);
                        Count(r.Ok, tel, r.Ok ? null : r.Error);
                    }

                    break;
                }
        }

        if (ok + fail == 0)
        {
            notas.Insert(0, "sin destinatarios");
        }

        var detalle = $"aviso por {CanalTexto(cfg.Canal)}: {ok} enviado(s)"
            + (fail > 0 ? $", {fail} fallido(s)" : string.Empty)
            + (notas.Count > 0 ? $" ({string.Join("; ", notas)})" : string.Empty);
        return new ImportNotifyOutcome(fail == 0 && ok > 0, ok, fail, detalle);

        void Count(bool sent, string dest, string? motivo = null)
        {
            if (sent)
            {
                ok++;
                return;
            }

            fail++;
            notas.Add($"{dest} fallo{(string.IsNullOrWhiteSpace(motivo) ? string.Empty : ": " + motivo)}");
        }
    }

    private async Task<(string? Nombre, string? Enlace)> LibroEnlaceAsync(IApplicationDbContext db, Guid libroId, CancellationToken ct)
    {
        var libro = await db.AnalisisLibros.AsNoTracking().Where(l => l.Id == libroId)
            .Select(l => new { l.Nombre, l.Visibilidad }).FirstOrDefaultAsync(ct);
        if (libro is null)
        {
            return (null, null);
        }

        if (libro.Visibilidad != AnalisisVisibilidad.EnlacePublico || _protector is null)
        {
            return (libro.Nombre, null);
        }

        var ahora = _time.GetUtcNow();
        var cifrado = await db.AnalisisLibroTokens.AsNoTracking()
            .Where(t => t.LibroId == libroId && t.RevokedAt == null && t.TokenProtected != null
                && (t.ExpiresAt == null || t.ExpiresAt > ahora))
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => t.TokenProtected)
            .FirstOrDefaultAsync(ct);
        if (string.IsNullOrEmpty(cifrado))
        {
            return (libro.Nombre, null);
        }

        try
        {
            var token = _protector.Unprotect(cifrado);
            return (libro.Nombre, _links?.ToAbsoluteUrl("/a/" + Uri.EscapeDataString(token)));
        }
        catch (Exception ex)
        {
            // Llave de DataProtection rotada o dato corrupto: el aviso sale sin enlace (se anota).
            _log.LogWarning(ex, "[AVISO-IMPORT] no se pudo descifrar el enlace del libro {Libro}", libroId);
            return (libro.Nombre, null);
        }
    }

    private static async Task<List<string>> UserFieldAsync(IApplicationDbContext db, List<Guid>? ids, bool email, CancellationToken ct)
    {
        if (ids is null || ids.Count == 0)
        {
            return [];
        }

        var distinct = ids.Distinct().ToList();
        var rows = await db.TenantUsers.AsNoTracking().Where(u => distinct.Contains(u.Id))
            .Select(u => email ? u.Email : u.Phone).ToListAsync(ct);
        return rows.Where(v => !string.IsNullOrWhiteSpace(v)).Select(v => v!.Trim()).ToList();
    }

    private static string AppendNote(string? detail, ImportNotifyOutcome outcome)
    {
        var nota = (outcome.Ok ? "Aviso: " : "Aviso fallido: ") + outcome.Detalle;
        var s = string.IsNullOrWhiteSpace(detail) ? nota : $"{detail} | {nota}";
        return s.Length <= MaxDetail ? s : s[..(MaxDetail - 3)] + "...";
    }

    private static string ToHtml(string mensaje, string? enlace)
    {
        var body = WebUtility.HtmlEncode(mensaje).Replace("\n", "<br>");
        var boton = string.IsNullOrWhiteSpace(enlace)
            ? string.Empty
            : $"<p><a href=\"{WebUtility.HtmlEncode(enlace)}\" style=\"display:inline-block;padding:8px 14px;background:#0ea5e9;color:#fff;border-radius:6px;text-decoration:none\">Abrir el libro</a></p>";
        return $"<div style=\"font-family:Segoe UI,Arial,sans-serif;font-size:14px;color:#0f172a\"><p>{body}</p>{boton}</div>";
    }

    public static string CanalTexto(NotifyChannel c) => c switch
    {
        NotifyChannel.Correo => "correo",
        NotifyChannel.WhatsApp => "WhatsApp",
        NotifyChannel.WhatsAppGrupo => "grupo de WhatsApp",
        NotifyChannel.Telegram => "Telegram",
        _ => c.ToString()
    };
}
