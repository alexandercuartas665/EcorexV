using System.Text;
using Ecorex.Application.Common;
using Ecorex.Application.Mcp;
using Ecorex.Application.Notifications;
using Ecorex.Application.Storage;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Integraciones.Maqueta;

/// <summary>Lo que manda el visitante. Todo es externo: se limpia y se acota antes de guardarlo.</summary>
public sealed record MockupSuggestionInput(
    string? Author, string? Text, string? File, string? PageTitle, string? Selector, string? ElementTag, string? ElementText,
    string? Viewport, byte[]? Capture);

/// <summary>Como ve el visitante una sugerencia de su enlace: sin tarjeta, notas ni nombres del equipo.</summary>
/// <param name="State">pendiente | en-curso | resuelta | descartada.</param>
public sealed record MockupPublicSuggestionDto(
    Guid Id, string Author, string Text, string? File, string? PageTitle, string? Selector, DateTimeOffset CreatedAt, string State);

/// <summary>Sugerencia para la bandeja del equipo.</summary>
public sealed record MockupSuggestionDto(
    Guid Id, string? LinkLabel, string Author, string Text, string? File, string? PageTitle, string? Selector, string? ElementTag,
    string? ElementText, string? Viewport, int? VersionNumber, string? CaptureUrl, MockupSuggestionStatus Status, DateTimeOffset CreatedAt,
    string? DecidedByName, Guid? TaskId, string? TaskNumber);

/// <summary>
/// Sugerencias que dejan los visitantes de un enlace publico de maqueta (ADR-0262). Enviar y ver las del enlace es anonimo
/// (el llamador ya resolvio el enlace y comprobo la clave; corre bajo el filtro de la empresa del enlace); revisar la
/// bandeja es de Owner/Admin.
/// </summary>
public interface IMockupSuggestionService
{
    Task<TaskCoreResult<MockupPublicSuggestionDto>> SubmitAsync(Guid linkId, MockupSuggestionInput input, CancellationToken ct = default);

    /// <summary>Sugerencias de ESE enlace, mas recientes primero.</summary>
    Task<IReadOnlyList<MockupPublicSuggestionDto>> ListForLinkAsync(Guid linkId, CancellationToken ct = default);

    Task<IReadOnlyList<MockupSuggestionDto>> ListAsync(Guid projectId, bool isOwnerOrAdmin, CancellationToken ct = default);

    /// <summary>Sugerencias sin revisar por proyecto (solo los que tienen alguna).</summary>
    Task<IReadOnlyDictionary<Guid, int>> CountPendingAsync(bool isOwnerOrAdmin, CancellationToken ct = default);

    /// <summary>Acepta la sugerencia: crea la tarjeta en el tablero de la maqueta con el titulo y la prioridad dados.</summary>
    Task<TaskCoreResult<MaquetaSolicitudResult>> AcceptAsync(Guid suggestionId, string title, string? priority, McpActor actor, CancellationToken ct = default);

    Task<TaskCoreResult<bool>> DiscardAsync(Guid suggestionId, McpActor actor, CancellationToken ct = default);
}

public sealed class MockupSuggestionService : IMockupSuggestionService
{
    public const string FileModule = "maqueta-sugerencias";
    public const string TagName = "Sugerencia externa";
    public const int MaxAuthorLength = 80;
    public const int MaxTextLength = 2000;
    public const int MaxCaptureBytes = 1536 * 1024;

    /// <summary>Sin revisar por enlace: frena a quien quiera llenar la bandeja (o el disco) teniendo la clave.</summary>
    public const int MaxPendingPerLink = 200;

    private const int MaxListed = 200;
    private const string AuditReason = "maqueta-sugerencia";

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IFileStorageService _files;
    private readonly IMaquetaSolicitudService _requests;
    private readonly INotificationService _notifications;
    private readonly IAuditWriter _audit;
    private readonly TimeProvider _clock;

    public MockupSuggestionService(IApplicationDbContext db, ITenantContext tenant, IFileStorageService files,
        IMaquetaSolicitudService requests, INotificationService notifications, IAuditWriter audit, TimeProvider? clock = null)
    {
        _db = db;
        _tenant = tenant;
        _files = files;
        _requests = requests;
        _notifications = notifications;
        _audit = audit;
        _clock = clock ?? TimeProvider.System;
    }

    /// <summary>Ruta de la bandeja de una maqueta (campana y galeria).</summary>
    public static string InboxRoute(string slug) => $"/maqueta/{slug}?panel=sugerencias";

    public async Task<TaskCoreResult<MockupPublicSuggestionDto>> SubmitAsync(Guid linkId, MockupSuggestionInput input, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return TaskCoreResult<MockupPublicSuggestionDto>.Invalid("No hay empresa activa."); }
        var author = CleanLine(input.Author, MaxAuthorLength);
        if (author is null) { return TaskCoreResult<MockupPublicSuggestionDto>.Invalid("Escribe tu nombre."); }
        var text = CleanText(input.Text);
        if (text is null) { return TaskCoreResult<MockupPublicSuggestionDto>.Invalid("Escribe tu sugerencia."); }
        if (text.Length > MaxTextLength) { return TaskCoreResult<MockupPublicSuggestionDto>.Invalid($"La sugerencia no puede pasar de {MaxTextLength} caracteres."); }

        var now = _clock.GetUtcNow();
        var link = await _db.MockupShareLinks.AsNoTracking()
            .Where(l => l.Id == linkId && l.AllowSuggestions && l.RevokedAt == null && l.ExpiresAt > now && l.MockupProject!.DeletedAt == null)
            .Select(l => new { l.Id, l.MockupProjectId, l.Label, l.SuggestionsNotifyUserId, l.MockupProject!.Slug, l.MockupProject.Name, l.MockupProject.CurrentVersionId })
            .FirstOrDefaultAsync(ct);
        if (link is null) { return TaskCoreResult<MockupPublicSuggestionDto>.NotFound("Este enlace no recibe sugerencias."); }
        if (await _db.MockupSuggestions.CountAsync(s => s.MockupShareLinkId == linkId && s.Status == MockupSuggestionStatus.Pending, ct) >= MaxPendingPerLink)
        {
            return TaskCoreResult<MockupPublicSuggestionDto>.Conflict("Hay muchas sugerencias por revisar. Vuelve a intentarlo mas adelante.");
        }

        var suggestion = new MockupSuggestion
        {
            TenantId = tenantId,
            MockupShareLinkId = link.Id,
            MockupProjectId = link.MockupProjectId,
            AuthorName = author,
            Body = text,
            PageFile = SafePageFile(input.File),
            PageTitle = CleanLine(input.PageTitle, 200),
            Selector = CleanLine(input.Selector, 600),
            ElementTag = CleanLine(input.ElementTag, 40),
            ElementText = CleanLine(input.ElementText, 200),
            Viewport = CleanLine(input.Viewport, 20),
            VersionNumber = await _db.MockupVersions.AsNoTracking().Where(v => v.Id == link.CurrentVersionId).Select(v => (int?)v.Number).FirstOrDefaultAsync(ct)
        };

        // La captura es un extra: si no es una imagen valida o pesa de mas, la sugerencia se guarda sin ella.
        if (input.Capture is { Length: > 0 and <= MaxCaptureBytes } capture && ImageType(capture) is var (mime, ext))
        {
            var stored = await _files.SaveAsync(new FileStorageSaveRequest(FileModule, link.Slug, suggestion.Id.ToString("N"),
                $"sugerencia-{suggestion.Id:N}{ext}", mime, capture), ct);
            suggestion.CaptureFileId = stored.Id;
        }
        _db.MockupSuggestions.Add(suggestion);
        await _db.SaveChangesAsync(ct);
        await NotifyAsync(link.SuggestionsNotifyUserId, link.Slug, link.Name, author, ct);
        return TaskCoreResult<MockupPublicSuggestionDto>.Ok(ToPublic(suggestion, null));
    }

    public async Task<IReadOnlyList<MockupPublicSuggestionDto>> ListForLinkAsync(Guid linkId, CancellationToken ct = default)
    {
        var rows = await _db.MockupSuggestions.AsNoTracking()
            .Where(s => s.MockupShareLinkId == linkId)
            .OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id)
            .Take(MaxListed)
            .Select(s => new { Suggestion = s, TaskStatus = s.TaskItem != null ? (TaskItemStatus?)s.TaskItem.Status : null })
            .ToListAsync(ct);
        return rows.Select(r => ToPublic(r.Suggestion, r.TaskStatus)).ToList();
    }

    public async Task<IReadOnlyList<MockupSuggestionDto>> ListAsync(Guid projectId, bool isOwnerOrAdmin, CancellationToken ct = default)
    {
        if (!isOwnerOrAdmin) { return Array.Empty<MockupSuggestionDto>(); }
        var rows = await _db.MockupSuggestions.AsNoTracking()
            .Where(s => s.MockupProjectId == projectId)
            .OrderByDescending(s => s.CreatedAt).ThenByDescending(s => s.Id)
            .Take(500)
            .Select(s => new { S = s, s.MockupShareLink!.Label, Number = s.TaskItem != null ? s.TaskItem.Number : null })
            .ToListAsync(ct);
        return rows.Select(r => new MockupSuggestionDto(r.S.Id, r.Label, r.S.AuthorName, r.S.Body, r.S.PageFile, r.S.PageTitle, r.S.Selector,
            r.S.ElementTag, r.S.ElementText, r.S.Viewport, r.S.VersionNumber, r.S.CaptureFileId is Guid f ? $"/archivo/{f}" : null, r.S.Status,
            r.S.CreatedAt, r.S.DecidedByName, r.S.TaskItemId, r.Number)).ToList();
    }

    public async Task<IReadOnlyDictionary<Guid, int>> CountPendingAsync(bool isOwnerOrAdmin, CancellationToken ct = default)
    {
        if (!isOwnerOrAdmin) { return new Dictionary<Guid, int>(); }
        return await _db.MockupSuggestions.AsNoTracking()
            .Where(s => s.Status == MockupSuggestionStatus.Pending)
            .GroupBy(s => s.MockupProjectId)
            .Select(g => new { g.Key, Count = g.Count() })
            .ToDictionaryAsync(g => g.Key, g => g.Count, ct);
    }

    public async Task<TaskCoreResult<MaquetaSolicitudResult>> AcceptAsync(Guid suggestionId, string title, string? priority, McpActor actor, CancellationToken ct = default)
    {
        if (!actor.IsOwnerOrAdmin) { return TaskCoreResult<MaquetaSolicitudResult>.Forbidden("Solo Owner/Admin revisa sugerencias."); }
        if (string.IsNullOrWhiteSpace(title)) { return TaskCoreResult<MaquetaSolicitudResult>.Invalid("Escribe el titulo de la tarjeta."); }
        var s = await _db.MockupSuggestions.Include(x => x.MockupProject).Include(x => x.MockupShareLink)
            .FirstOrDefaultAsync(x => x.Id == suggestionId, ct);
        if (s is null) { return TaskCoreResult<MaquetaSolicitudResult>.NotFound("Sugerencia no encontrada."); }
        if (s.Status == MockupSuggestionStatus.Accepted) { return TaskCoreResult<MaquetaSolicitudResult>.Conflict("Esta sugerencia ya se acepto."); }

        var project = s.MockupProject!;
        MaquetaCaptura? capture = null;
        if (s.CaptureFileId is Guid fileId && await _files.ReadAsync(fileId, ct) is { } file)
        {
            capture = new MaquetaCaptura { Nombre = file.FileName, Mime = file.ContentType, Base64 = Convert.ToBase64String(file.Content) };
        }
        // idLocal estable: si algo falla despues de crear la tarjeta, volver a aceptar reutiliza la MISMA (ADR-0176).
        var created = await _requests.RecibirAsync(new MaquetaSolicitudRequest
        {
            Origen = MockupService.SourceFor(project.Slug),
            IdLocal = "sug-" + s.Id.ToString("N"),
            Tablero = project.BoardName ?? MockupService.DefaultBoardFor(project.Name),
            Titulo = title.Trim(),
            Descripcion = BuildDescription(s, project),
            Categoria = TagName,
            Prioridad = priority,
            Autor = s.AuthorName,
            Pantalla = s.PageTitle ?? s.PageFile,
            ArchivoMaqueta = s.PageFile,
            Elemento = s.Selector is null ? null : new MaquetaElemento { Tag = s.ElementTag, Texto = s.ElementText, Selector = s.Selector },
            Viewport = s.Viewport,
            CreadoEn = s.CreatedAt.ToString("O"),
            Captura = capture
        }, actor, ct);
        if (!created.IsOk || created.Value is null) { return created; }

        Decide(s, MockupSuggestionStatus.Accepted, actor);
        s.TaskItemId = created.Value.TaskId;
        _audit.Write(actor.PlatformUserId, "maqueta.sugerencia.accept", nameof(MockupSuggestion), s.Id,
            previousValue: null, newValue: new { created.Value.Number, s.AuthorName }, tenantId: s.TenantId, reason: AuditReason);
        await _db.SaveChangesAsync(ct);
        return created;
    }

    public async Task<TaskCoreResult<bool>> DiscardAsync(Guid suggestionId, McpActor actor, CancellationToken ct = default)
    {
        if (!actor.IsOwnerOrAdmin) { return TaskCoreResult<bool>.Forbidden("Solo Owner/Admin revisa sugerencias."); }
        var s = await _db.MockupSuggestions.FirstOrDefaultAsync(x => x.Id == suggestionId, ct);
        if (s is null) { return TaskCoreResult<bool>.NotFound("Sugerencia no encontrada."); }
        if (s.Status == MockupSuggestionStatus.Accepted) { return TaskCoreResult<bool>.Conflict("Esta sugerencia ya es una tarjeta."); }
        if (s.Status == MockupSuggestionStatus.Discarded) { return TaskCoreResult<bool>.Ok(true); }
        Decide(s, MockupSuggestionStatus.Discarded, actor);
        _audit.Write(actor.PlatformUserId, "maqueta.sugerencia.discard", nameof(MockupSuggestion), s.Id,
            previousValue: null, newValue: new { s.AuthorName }, tenantId: s.TenantId, reason: AuditReason);
        await _db.SaveChangesAsync(ct);
        return TaskCoreResult<bool>.Ok(true);
    }

    // ---------------------------------------------------------------------------------------------------------

    private void Decide(MockupSuggestion s, MockupSuggestionStatus status, McpActor actor)
    {
        s.Status = status;
        s.DecidedAt = _clock.GetUtcNow();
        s.DecidedByName = CleanLine(actor.DisplayName, 150);
    }

    /// <summary>Campana a quien activo las sugerencias. Una sola mientras no la lea: veinte comentarios no son veinte avisos.</summary>
    private async Task NotifyAsync(Guid? platformUserId, string slug, string projectName, string author, CancellationToken ct)
    {
        if (platformUserId is not Guid userId || await _notifications.ResolveTenantUserIdAsync(userId, ct) is not Guid recipient) { return; }
        var route = InboxRoute(slug);
        if (await _db.Notifications.AnyAsync(n => n.RecipientTenantUserId == recipient && !n.IsRead && n.LinkRoute == route, ct)) { return; }
        await _notifications.CreateAsync(recipient, NotificationKind.General, $"Sugerencias sobre la maqueta {projectName}",
            $"{author} dejo una sugerencia desde el enlace compartido.", route, actorName: author, cancellationToken: ct);
    }

    private static MockupPublicSuggestionDto ToPublic(MockupSuggestion s, TaskItemStatus? task)
        => new(s.Id, s.AuthorName, s.Body, s.PageFile, s.PageTitle, s.Selector, s.CreatedAt, s.Status switch
        {
            MockupSuggestionStatus.Pending => "pendiente",
            MockupSuggestionStatus.Discarded => "descartada",
            _ => task is TaskItemStatus.Done or TaskItemStatus.Closed ? "resuelta" : "en-curso"
        });

    private static string BuildDescription(MockupSuggestion s, MockupProject project)
    {
        var sb = new StringBuilder();
        sb.AppendLine(s.Body).AppendLine().AppendLine("---");
        sb.AppendLine($"Sugerencia externa de {s.AuthorName} (nombre sin verificar), enlace \"{s.MockupShareLink?.Label ?? "sin nombre"}\".");
        sb.AppendLine($"Maqueta: {project.Name}{(s.VersionNumber is int v ? $" (v{v})" : "")}");
        if (s.PageFile is not null) { sb.AppendLine($"Pantalla: {s.PageTitle ?? s.PageFile} ({s.PageFile})"); }
        if (s.Selector is not null) { sb.AppendLine($"Elemento: <{s.ElementTag}> {s.ElementText}").AppendLine($"Selector: {s.Selector}"); }
        if (s.Viewport is not null) { sb.AppendLine($"Ventana: {s.Viewport}"); }
        return sb.ToString().TrimEnd();
    }

    /// <summary>
    /// Pantalla dentro de la maqueta. El editor abre esta ruta en un iframe con la sesion de quien revisa, asi que no puede
    /// salirse de la carpeta ni ser otra cosa que una pagina.
    /// </summary>
    public static string? SafePageFile(string? value)
    {
        var file = value?.Trim();
        if (string.IsNullOrEmpty(file) || file.Length > 400 || file.Any(c => char.IsControl(c) || c is '\\' or '?' or '#' or ':' or '%')) { return null; }
        if (file.Split('/').Any(p => p.Length == 0 || p.StartsWith('.'))) { return null; }
        return file.EndsWith(".html", StringComparison.OrdinalIgnoreCase) || file.EndsWith(".htm", StringComparison.OrdinalIgnoreCase) ? file : null;
    }

    /// <summary>Tipo por los primeros bytes (nunca por lo que diga el visitante): solo PNG y JPEG.</summary>
    private static (string Mime, string Ext)? ImageType(byte[] b)
        => b.AsSpan().StartsWith(new byte[] { 0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A }) ? ("image/png", ".png")
            : b.AsSpan().StartsWith(new byte[] { 0xFF, 0xD8, 0xFF }) ? ("image/jpeg", ".jpg")
            : null;

    private static string? CleanLine(string? value, int max)
    {
        if (string.IsNullOrWhiteSpace(value)) { return null; }
        var line = string.Join(' ', new string(value.Select(c => char.IsControl(c) ? ' ' : c).ToArray()).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return line.Length == 0 ? null : Cut(line, max);
    }

    private static string? CleanText(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) { return null; }
        var text = new string(value.Replace("\r\n", "\n").Where(c => c == '\n' || !char.IsControl(c)).ToArray()).Trim();
        return text.Length == 0 ? null : text;
    }

    /// <summary>Corta sin partir un emoji (un surrogate suelto no se puede guardar en PostgreSQL).</summary>
    private static string Cut(string value, int max)
        => value.Length <= max ? value : value[..(char.IsHighSurrogate(value[max - 1]) ? max - 1 : max)];
}
