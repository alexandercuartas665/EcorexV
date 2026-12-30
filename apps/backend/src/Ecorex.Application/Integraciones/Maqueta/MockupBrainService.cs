using System.IO.Compression;
using System.Text;
using Ecorex.Application.Common;
using Ecorex.Application.Mcp;
using Ecorex.Application.Storage;
using Ecorex.Application.Tenancy;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Integraciones.Maqueta;

/// <summary>Nota en la lista del cerebro.</summary>
/// <param name="Folder">Carpeta de la nota (v0.16.450); null = raiz.</param>
public sealed record MockupNoteSummaryDto(
    Guid Id, string Title, string Snippet, DateTimeOffset UpdatedAt, string? UpdatedByName, int OutLinks, int BackLinks, string? Folder = null);

/// <summary>Enlace saliente de una nota, ya resuelto (si el destino existe).</summary>
/// <param name="Exists">La nota/tarjeta existe. Para pantallas siempre true (la UI valida contra la version).</param>
public sealed record MockupNoteLinkDto(string Kind, string Key, string Label, bool Exists, Guid? NoteId);

/// <summary>Nota que enlaza a otra (backlink).</summary>
public sealed record MockupNoteRefDto(Guid Id, string Title, string Snippet);

/// <summary>Nota completa con sus enlaces y backlinks.</summary>
public sealed record MockupNoteDto(
    Guid Id, string Title, string Body, long Version, Guid? AuthorTenantUserId, string? AuthorName, string? UpdatedByName,
    DateTimeOffset CreatedAt, DateTimeOffset UpdatedAt, string? ImportedFrom,
    IReadOnlyList<MockupNoteLinkDto> Links, IReadOnlyList<MockupNoteRefDto> Backlinks, string? Folder = null);

/// <summary>Nodo del grafo. Id = "{tipo}:{llave}" (nota por id; el resto por llave).</summary>
/// <param name="Kind">note | page | task | tag | missing (nota enlazada que aun no existe).</param>
/// <param name="Folder">Carpeta de la nota (null = raiz, o no es una nota).</param>
public sealed record MockupBrainNodeDto(string Id, string Kind, string Label, int Degree, Guid? NoteId, string? Key, string? Folder = null);

public sealed record MockupBrainEdgeDto(string Source, string Target);

public sealed record MockupBrainGraphDto(IReadOnlyList<MockupBrainNodeDto> Nodes, IReadOnlyList<MockupBrainEdgeDto> Edges);

/// <summary>Resultado de importar un vault de Obsidian.</summary>
/// <param name="AssetsCreated">Adjuntos (imagenes/PDF) guardados en el gestor de archivos (ola 3b).</param>
/// <param name="AssetsSkipped">Adjuntos omitidos porque ya existia uno con el mismo nombre (sin "sobrescribir").</param>
/// <param name="Relocated">Notas que ya existian SIN carpeta y se ubicaron en la carpeta del vault (aun sin "sobrescribir").</param>
/// <param name="Folders">Carpetas del cerebro creadas por la importacion (v0.16.450).</param>
public sealed record MockupBrainImportResult(int Created, int Updated, int Skipped, int IgnoredFiles, int Links, IReadOnlyList<string> Warnings,
    int AssetsCreated = 0, int AssetsSkipped = 0, int Relocated = 0, int Folders = 0);

/// <summary>Nota archivada (papelera del cerebro, v0.16.352).</summary>
/// <param name="ArchivedByName">Quien la archivo (ultimo nombre que la toco).</param>
/// <param name="CanRestore">El usuario puede restaurarla (autor u Owner/Admin, la misma regla de archivar).</param>
/// <param name="TitleTaken">Ya hay otra nota activa con ese titulo: al restaurar se le agrega " (restaurada)".</param>
public sealed record MockupArchivedNoteDto(Guid Id, string Title, string Snippet, DateTimeOffset? ArchivedAt, string? ArchivedByName,
    string? AuthorName, bool CanRestore, bool TitleTaken);

/// <summary>
/// Cerebro digital de un proyecto de maqueta (ADR-0183): notas markdown enlazadas al estilo Obsidian, con backlinks y
/// grafo. Uno por proyecto. Cualquier usuario del tenant escribe; archiva el autor o un Owner/Admin. Los enlaces se
/// derivan del cuerpo y se reescriben en la MISMA transaccion (un SaveChanges) en que se guarda la nota.
/// </summary>
public interface IMockupBrainService
{
    Task<IReadOnlyList<MockupNoteSummaryDto>> ListNotesAsync(string slug, string? search = null, CancellationToken ct = default);

    /// <summary>Nota por id o, si no viene, por titulo (sin distinguir mayusculas). Null si no existe.</summary>
    Task<MockupNoteDto?> GetNoteAsync(string slug, Guid? id, string? title = null, CancellationToken ct = default);

    /// <summary>
    /// Crea (<paramref name="id"/> null) o actualiza una nota. Al actualizar exige la <paramref name="expectedVersion"/>
    /// leida (conflicto si otro la cambio). Si el titulo cambia, reescribe los <c>[[...]]</c> de las demas notas que
    /// apuntaban a ella.
    /// </summary>
    /// <param name="folder">Carpeta de la nota NUEVA (null = raiz). Al actualizar se ignora: para mover usa <see cref="MoveNoteAsync"/>.</param>
    Task<TaskCoreResult<MockupNoteDto>> SaveNoteAsync(string slug, Guid? id, string title, string body, long? expectedVersion,
        McpActor actor, CancellationToken ct = default, string? folder = null);

    Task<TaskCoreResult<bool>> ArchiveNoteAsync(string slug, Guid id, McpActor actor, CancellationToken ct = default);

    Task<MockupBrainGraphDto?> GetGraphAsync(string slug, CancellationToken ct = default);

    /// <summary>Importa un ZIP de vault de Obsidian (.md). Las notas con titulo existente se omiten salvo <paramref name="overwrite"/>.</summary>
    Task<TaskCoreResult<MockupBrainImportResult>> ImportVaultAsync(string slug, byte[] zip, bool overwrite, McpActor actor,
        CancellationToken ct = default);

    /// <summary>Id de la tarjeta por numero (T00046) dentro del tenant, para abrirla desde un enlace. Null si no existe.</summary>
    Task<Guid?> FindTaskIdAsync(string number, CancellationToken ct = default);

    /// <summary>Adjuntos (imagenes/PDF) del cerebro del proyecto, por nombre (ola 3b).</summary>
    /// <param name="withUsage">true = calcula en que notas se embebe cada adjunto (lee los cuerpos de las notas).</param>
    Task<IReadOnlyList<MockupBrainAssetDto>> ListAssetsAsync(string slug, bool withUsage = false, CancellationToken ct = default);

    /// <summary>Sube un adjunto (imagen o PDF, max 10 MB, firma verificada). Si el nombre existe, se numera.</summary>
    /// <param name="folder">Carpeta donde queda el adjunto (la de la nota abierta; null = raiz).</param>
    Task<TaskCoreResult<MockupBrainAssetDto>> UploadAssetAsync(string slug, string fileName, byte[] content, McpActor actor,
        CancellationToken ct = default, string? folder = null);

    /// <summary>
    /// Borra un adjunto del proyecto (binario + registro del gestor de archivos, sin papelera). Solo Owner/Admin y queda
    /// auditado. Las notas que lo embebian lo muestran como "no encontrado".
    /// </summary>
    Task<TaskCoreResult<bool>> DeleteAssetAsync(string slug, Guid assetId, McpActor actor, CancellationToken ct = default);

    /// <summary>
    /// Exporta el cerebro como vault de Obsidian: un ZIP con una <c>.md</c> por nota activa y la carpeta
    /// <c>adjuntos/</c> (v0.16.352). Cualquier usuario del tenant (ya puede leer todas las notas); queda auditado.
    /// </summary>
    Task<TaskCoreResult<MockupBrainExportZip>> ExportVaultAsync(string slug, McpActor actor, CancellationToken ct = default);

    /// <summary>Papelera: notas archivadas del proyecto, la mas reciente primero.</summary>
    Task<IReadOnlyList<MockupArchivedNoteDto>> ListArchivedNotesAsync(string slug, McpActor actor, CancellationToken ct = default);

    /// <summary>
    /// Restaura una nota archivada (autor u Owner/Admin) y recalcula sus enlaces. Si otra nota activa ya usa su titulo,
    /// vuelve como "Titulo (restaurada)".
    /// </summary>
    Task<TaskCoreResult<MockupNoteDto>> RestoreNoteAsync(string slug, Guid id, McpActor actor, CancellationToken ct = default);

    // ---- carpetas (v0.16.450): arbol tipo Obsidian. Escribe cualquier usuario del tenant (como las notas).

    /// <summary>Carpetas del cerebro (todas, incluidas las vacias) con cuantas notas activas tiene cada una.</summary>
    Task<IReadOnlyList<BrainFolderDto>> ListFoldersAsync(string slug, CancellationToken ct = default);

    /// <summary>
    /// Cuantas notas quedaron SUELTAS por haberse importado antes de que el cerebro tuviera carpetas (v0.16.450): conservan
    /// la ruta del vault en ImportedFrom. 0 si el cerebro ya usa carpetas (una nota en la raiz es entonces decision del usuario).
    /// </summary>
    Task<int> CountLooseImportsAsync(string slug, CancellationToken ct = default);

    /// <summary>
    /// Ubica esas notas en la carpeta que tenian en el vault (contenido intacto). Devuelve cuantas movio. Auditado.
    /// </summary>
    Task<TaskCoreResult<int>> OrganizeLooseImportsAsync(string slug, McpActor actor, CancellationToken ct = default);

    /// <summary>Crea la carpeta y sus ancestros (idempotente: si ya existe la devuelve).</summary>
    Task<TaskCoreResult<BrainFolderDto>> CreateFolderAsync(string slug, string path, McpActor actor, CancellationToken ct = default);

    /// <summary>Mueve la nota a otra carpeta (null o vacio = raiz). Crea la carpeta destino si no existe.</summary>
    Task<TaskCoreResult<MockupNoteDto>> MoveNoteAsync(string slug, Guid id, string? folder, McpActor actor, CancellationToken ct = default);

    /// <summary>
    /// Renombra o mueve una carpeta con todo su contenido (subcarpetas, notas y adjuntos): <paramref name="newPath"/> es la
    /// ruta completa nueva ("A/Nuevo" renombra; "B/Capa 1" la mueve dentro de B; "Capa 1" la sube a la raiz).
    /// Devuelve la ruta final.
    /// </summary>
    Task<TaskCoreResult<string>> MoveFolderAsync(string slug, string path, string newPath, McpActor actor, CancellationToken ct = default);

    /// <summary>Borra una carpeta VACIA (sin notas activas ni adjuntos en ella o en sus subcarpetas) y sus subcarpetas vacias.</summary>
    Task<TaskCoreResult<bool>> DeleteFolderAsync(string slug, string path, McpActor actor, CancellationToken ct = default);
}

public sealed class MockupBrainService : IMockupBrainService
{
    public const int MaxBodyLength = 200_000;
    public const int MaxNotesPerProject = 5_000;
    /// <summary>Tope del ZIP del vault (con imagenes desde la ola 3b).</summary>
    public const int MaxVaultZipBytes = 80 * 1024 * 1024;
    public const int MaxVaultNotes = 3_000;
    public const int MaxLinksPerNote = 500;

    private const string AuditReason = "maqueta-cerebro";

    /// <summary>Respuesta para escrituras sobre un cerebro sembrado bloqueado (ola 3).</summary>
    private const string LockedMessage = Ecorex.Application.Integraciones.Cerebro.BrainService.LockedMessage;

    private readonly IApplicationDbContext _db;
    private readonly IAuditWriter _audit;
    private readonly IFileStorageService _files;

    public MockupBrainService(IApplicationDbContext db, IAuditWriter audit, IFileStorageService files)
    {
        _db = db;
        _audit = audit;
        _files = files;
    }

    // ------------------------------------------------------------------ lectura

    public async Task<IReadOnlyList<MockupNoteSummaryDto>> ListNotesAsync(string slug, string? search = null, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return Array.Empty<MockupNoteSummaryDto>(); }

        var query = _db.MockupNotes.AsNoTracking().Where(n => n.BrainId == brain.Id);
        var s = (search ?? string.Empty).Trim().ToLowerInvariant();
        if (s.Length > 0)
        {
            query = query.Where(n => n.TitleKey.Contains(s) || n.Body.ToLower().Contains(s));
        }
        var notes = await query
            .OrderByDescending(n => n.UpdatedAt ?? n.CreatedAt)
            .Take(MaxNotesPerProject)
            .Select(n => new { n.Id, n.Title, n.TitleKey, n.Body, n.CreatedAt, n.UpdatedAt, n.UpdatedByName, n.AuthorName, n.Folder })
            .ToListAsync(ct);

        var counts = await LinkCountsAsync(brain.Id, ct);
        return notes.Select(n => new MockupNoteSummaryDto(
                n.Id, n.Title, MockupBrainLinks.Snippet(n.Body), n.UpdatedAt ?? n.CreatedAt, n.UpdatedByName ?? n.AuthorName,
                counts.Out.GetValueOrDefault(n.Id), counts.Back.GetValueOrDefault(n.TitleKey), n.Folder))
            .ToList();
    }

    public async Task<MockupNoteDto?> GetNoteAsync(string slug, Guid? id, string? title = null, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return null; }
        MockupNote? note;
        if (id is Guid noteId)
        {
            note = await _db.MockupNotes.AsNoTracking().FirstOrDefaultAsync(n => n.Id == noteId && n.BrainId == brain.Id, ct);
        }
        else
        {
            var key = MockupBrainLinks.NormalizeTitle(title);
            if (key.Length == 0) { return null; }
            note = await _db.MockupNotes.AsNoTracking().FirstOrDefaultAsync(n => n.TitleKey == key && n.BrainId == brain.Id, ct);
        }
        return note is null ? null : await ToDtoAsync(note, ct);
    }

    public async Task<MockupBrainGraphDto?> GetGraphAsync(string slug, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return null; }
        var notes = await _db.MockupNotes.AsNoTracking()
            .Where(n => n.BrainId == brain.Id)
            .Select(n => new { n.Id, n.Title, n.TitleKey, n.Folder })
            .ToListAsync(ct);
        var links = await ActiveLinksQuery(brain.Id)
            .Select(l => new { l.FromNoteId, l.TargetKind, l.TargetKey, l.Label })
            .ToListAsync(ct);

        var byKey = notes.ToDictionary(n => n.TitleKey, n => n.Id);
        var taskNumbers = links.Where(l => l.TargetKind == MockupBrainLinkKinds.Task).Select(l => l.TargetKey).Distinct().ToList();
        var tasks = await TaskTitlesAsync(taskNumbers, ct);

        var nodes = new Dictionary<string, MockupBrainNodeDto>(StringComparer.Ordinal);
        foreach (var n in notes)
        {
            var nid = NoteNodeId(n.Id);
            nodes[nid] = new MockupBrainNodeDto(nid, "note", n.Title, 0, n.Id, n.TitleKey, n.Folder);
        }

        var edges = new HashSet<(string, string)>();
        foreach (var l in links)
        {
            string target;
            if (l.TargetKind == MockupBrainLinkKinds.Note)
            {
                if (byKey.TryGetValue(l.TargetKey, out var targetId))
                {
                    target = NoteNodeId(targetId);
                }
                else
                {
                    target = "missing:" + l.TargetKey;
                    if (!nodes.ContainsKey(target)) { nodes[target] = new MockupBrainNodeDto(target, "missing", l.Label ?? l.TargetKey, 0, null, l.TargetKey); }
                }
            }
            else
            {
                target = l.TargetKind + ":" + l.TargetKey;
                if (!nodes.ContainsKey(target))
                {
                    var label = l.TargetKind switch
                    {
                        MockupBrainLinkKinds.Task => tasks.TryGetValue(l.TargetKey, out var t) ? $"{l.TargetKey} {t}" : l.TargetKey,
                        MockupBrainLinkKinds.Tag => "#" + (l.Label ?? l.TargetKey),
                        _ => l.Label ?? l.TargetKey
                    };
                    nodes[target] = new MockupBrainNodeDto(target, l.TargetKind, label, 0, null, l.TargetKey);
                }
            }
            var source = NoteNodeId(l.FromNoteId);
            if (source != target && nodes.ContainsKey(source)) { edges.Add((source, target)); }
        }

        var degree = new Dictionary<string, int>(StringComparer.Ordinal);
        foreach (var (a, b) in edges)
        {
            degree[a] = degree.GetValueOrDefault(a) + 1;
            degree[b] = degree.GetValueOrDefault(b) + 1;
        }
        return new MockupBrainGraphDto(
            nodes.Values.Select(n => n with { Degree = degree.GetValueOrDefault(n.Id) }).ToList(),
            edges.Select(e => new MockupBrainEdgeDto(e.Item1, e.Item2)).ToList());
    }

    // ------------------------------------------------------------------ escritura

    public async Task<TaskCoreResult<MockupNoteDto>> SaveNoteAsync(string slug, Guid? id, string title, string body, long? expectedVersion,
        McpActor actor, CancellationToken ct = default, string? folder = null)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return TaskCoreResult<MockupNoteDto>.NotFound($"No existe el cerebro '{slug}'."); }
        // ADR-0200 ola 3: los cerebros sembrados bloqueados son de solo lectura para el tenant.
        if (brain.IsLocked) { return TaskCoreResult<MockupNoteDto>.Forbidden(LockedMessage); }
        var (cleanTitle, titleError) = MockupBrainLinks.CleanTitle(title);
        if (titleError is not null) { return TaskCoreResult<MockupNoteDto>.Invalid(titleError); }
        var cleanBody = (body ?? string.Empty).Replace("\r\n", "\n");
        if (cleanBody.Length > MaxBodyLength) { return TaskCoreResult<MockupNoteDto>.Invalid($"La nota supera {MaxBodyLength:N0} caracteres."); }
        var key = MockupBrainLinks.NormalizeTitle(cleanTitle);
        var userName = Trim150(actor.DisplayName);

        var duplicate = await _db.MockupNotes.AnyAsync(n => n.BrainId == brain.Id && n.TitleKey == key && n.Id != (id ?? Guid.Empty), ct);
        if (duplicate) { return TaskCoreResult<MockupNoteDto>.Conflict($"Ya existe una nota llamada '{cleanTitle}'."); }

        MockupNote note;
        string? oldKey = null;
        if (id is Guid noteId)
        {
            var found = await _db.MockupNotes.FirstOrDefaultAsync(n => n.Id == noteId && n.BrainId == brain.Id, ct);
            if (found is null) { return TaskCoreResult<MockupNoteDto>.NotFound("La nota no existe o fue archivada."); }
            note = found;
            if (expectedVersion is long v && v != note.Version)
            {
                return TaskCoreResult<MockupNoteDto>.Conflict("Otra persona modifico la nota mientras la editabas. Recargala para ver sus cambios.");
            }
            // El token de concurrencia usa la version leida por el cliente (no la de esta lectura).
            if (expectedVersion is long ev) { _db.MockupNotes.Entry(note).Property(n => n.Version).OriginalValue = ev; }
            if (note.TitleKey != key) { oldKey = note.TitleKey; }
            note.Title = cleanTitle!;
            note.TitleKey = key;
            note.Body = cleanBody;
            note.UpdatedByName = userName;
        }
        else
        {
            var total = await _db.MockupNotes.CountAsync(n => n.BrainId == brain.Id, ct);
            if (total >= MaxNotesPerProject) { return TaskCoreResult<MockupNoteDto>.Invalid($"El cerebro ya tiene {MaxNotesPerProject:N0} notas (tope)."); }
            var (cleanFolder, folderError) = BrainFolderPaths.Normalize(folder);
            if (folderError is not null) { return TaskCoreResult<MockupNoteDto>.Invalid(folderError); }
            var folders = await LoadFoldersAsync(_db, brain.Id, ct);
            var canonical = EnsureFolder(_db, folders, brain.Id, actor.TenantId, cleanFolder);
            if (folders.Count > BrainFolderPaths.MaxFoldersPerBrain) { return TaskCoreResult<MockupNoteDto>.Invalid(TooManyFolders); }
            note = new MockupNote
            {
                TenantId = actor.TenantId,
                BrainId = brain.Id,
                Title = cleanTitle!,
                TitleKey = key,
                Body = cleanBody,
                AuthorTenantUserId = actor.TenantUserId,
                AuthorName = userName,
                UpdatedByName = userName,
                Folder = canonical
            };
            _db.MockupNotes.Add(note);
        }

        await ReplaceLinksAsync(note, brain.Id, ct);

        // Renombrar: los [[Viejo]] de las demas notas pasan a [[Nuevo]] (y sus enlaces derivados se recalculan).
        var renamed = 0;
        if (oldKey is not null)
        {
            var referencing = await ActiveLinksQuery(brain.Id)
                .Where(l => l.TargetKind == MockupBrainLinkKinds.Note && l.TargetKey == oldKey && l.FromNoteId != note.Id)
                .Select(l => l.FromNoteId).Distinct().ToListAsync(ct);
            if (referencing.Count > 0)
            {
                var others = await _db.MockupNotes.Where(n => referencing.Contains(n.Id)).ToListAsync(ct);
                foreach (var other in others)
                {
                    var rewritten = MockupBrainLinks.RewriteNoteLinks(other.Body, oldKey, note.Title);
                    if (rewritten == other.Body) { continue; }
                    other.Body = rewritten;
                    other.UpdatedByName = userName;
                    await ReplaceLinksAsync(other, brain.Id, ct);
                    renamed++;
                }
            }
        }

        _audit.Write(actor.PlatformUserId, id is null ? "maqueta.nota.create" : "maqueta.nota.update", nameof(MockupNote), note.Id,
            previousValue: oldKey is null ? null : new { titulo = oldKey },
            newValue: new { cerebro = brain.Slug, note.Title, carpeta = note.Folder, caracteres = note.Body.Length, notasRenombradas = renamed },
            tenantId: actor.TenantId, reason: AuditReason);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<MockupNoteDto>.Conflict("Otra persona modifico la nota mientras la editabas. Recargala para ver sus cambios.");
        }
        catch (DbUpdateException)
        {
            return TaskCoreResult<MockupNoteDto>.Conflict($"Ya existe una nota llamada '{cleanTitle}'.");
        }

        var saved = await _db.MockupNotes.AsNoTracking().FirstAsync(n => n.Id == note.Id, ct);
        return TaskCoreResult<MockupNoteDto>.Ok(await ToDtoAsync(saved, ct));
    }

    public async Task<TaskCoreResult<bool>> ArchiveNoteAsync(string slug, Guid id, McpActor actor, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return TaskCoreResult<bool>.NotFound($"No existe el cerebro '{slug}'."); }
        // ADR-0200 ola 3: los cerebros sembrados bloqueados son de solo lectura para el tenant.
        if (brain.IsLocked) { return TaskCoreResult<bool>.Forbidden(LockedMessage); }
        var note = await _db.MockupNotes.FirstOrDefaultAsync(n => n.Id == id && n.BrainId == brain.Id, ct);
        if (note is null) { return TaskCoreResult<bool>.NotFound("La nota no existe o ya fue archivada."); }
        if (!actor.IsOwnerOrAdmin && note.AuthorTenantUserId != actor.TenantUserId)
        {
            return TaskCoreResult<bool>.Forbidden("Solo quien creo la nota o un Owner/Admin puede archivarla.");
        }

        note.IsDeleted = true;
        note.DeletedAt = DateTimeOffset.UtcNow;
        note.DeletedByTenantUserId = actor.TenantUserId;
        // La papelera muestra quien la archivo.
        note.UpdatedByName = Trim150(actor.DisplayName);
        // Los enlaces SALIENTES son derivados: se quitan. Los ENTRANTES quedan y su destino pasa a "fantasma".
        var outgoing = await _db.MockupNoteLinks.Where(l => l.FromNoteId == note.Id).ToListAsync(ct);
        _db.MockupNoteLinks.RemoveRange(outgoing);
        _audit.Write(actor.PlatformUserId, "maqueta.nota.archive", nameof(MockupNote), note.Id,
            previousValue: null, newValue: new { cerebro = brain.Slug, note.Title }, tenantId: actor.TenantId, reason: AuditReason);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<bool>.Conflict("Otra persona modifico la nota. Recargala e intenta de nuevo.");
        }
        return TaskCoreResult<bool>.Ok(true);
    }

    public async Task<TaskCoreResult<MockupBrainImportResult>> ImportVaultAsync(string slug, byte[] zip, bool overwrite, McpActor actor,
        CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return TaskCoreResult<MockupBrainImportResult>.NotFound($"No existe el cerebro '{slug}'."); }
        // ADR-0200 ola 3: los cerebros sembrados bloqueados son de solo lectura para el tenant.
        if (brain.IsLocked) { return TaskCoreResult<MockupBrainImportResult>.Forbidden(LockedMessage); }
        var read = ReadVault(zip);
        if (read.Error is not null) { return TaskCoreResult<MockupBrainImportResult>.Invalid(read.Error); }

        var warnings = new List<string>(read.Warnings);
        var userName = Trim150(actor.DisplayName);
        var existing = await _db.MockupNotes.Where(n => n.BrainId == brain.Id).ToListAsync(ct);
        var byKey = existing.ToDictionary(n => n.TitleKey);
        if (existing.Count + read.Notes.Count(n => !byKey.ContainsKey(MockupBrainLinks.NormalizeTitle(n.Title))) > MaxNotesPerProject)
        {
            return TaskCoreResult<MockupBrainImportResult>.Invalid($"La importacion superaria el tope de {MaxNotesPerProject:N0} notas del cerebro.");
        }

        // v0.16.450: las carpetas del vault se conservan (antes se perdian y todo quedaba suelto en la raiz).
        var folders = await LoadFoldersAsync(_db, brain.Id, ct);
        var foldersBefore = folders.Count;
        foreach (var dir in read.Folders ?? Array.Empty<string>()) { EnsureFolder(_db, folders, brain.Id, actor.TenantId, dir); }

        int created = 0, updated = 0, skipped = 0, relocated = 0, links = 0;
        foreach (var v in read.Notes)
        {
            var key = MockupBrainLinks.NormalizeTitle(v.Title);
            var folder = EnsureFolder(_db, folders, brain.Id, actor.TenantId, v.Folder);
            MockupNote note;
            if (byKey.TryGetValue(key, out var current))
            {
                if (!overwrite)
                {
                    // Sin sobrescribir no se toca el contenido, pero una nota que quedo suelta (sin carpeta, p. ej. de una
                    // importacion anterior a las carpetas) se ubica en la carpeta que trae el vault.
                    if (current.Folder is null && folder is not null)
                    {
                        current.Folder = folder;
                        current.UpdatedByName = userName;
                        relocated++;
                    }
                    else
                    {
                        skipped++;
                    }
                    continue;
                }
                note = current;
                note.Body = v.Body;
                note.UpdatedByName = userName;
                note.ImportedFrom = v.Path;
                note.Folder = folder;
                updated++;
            }
            else
            {
                note = new MockupNote
                {
                    TenantId = actor.TenantId,
                    BrainId = brain.Id,
                    Title = v.Title,
                    TitleKey = key,
                    Body = v.Body,
                    AuthorTenantUserId = actor.TenantUserId,
                    AuthorName = userName,
                    UpdatedByName = userName,
                    ImportedFrom = v.Path,
                    Folder = folder
                };
                _db.MockupNotes.Add(note);
                byKey[key] = note;
                created++;
            }
            links += await ReplaceLinksAsync(note, brain.Id, ct);
        }

        // Carpeta (canonica) de cada adjunto: se crea en la MISMA transaccion que las notas.
        var assetFolders = read.Assets.Select(a => EnsureFolder(_db, folders, brain.Id, actor.TenantId, a.Folder)).ToList();
        if (folders.Count > BrainFolderPaths.MaxFoldersPerBrain) { return TaskCoreResult<MockupBrainImportResult>.Invalid(TooManyFolders); }
        var foldersCreated = folders.Count - foldersBefore;

        _audit.Write(actor.PlatformUserId, "maqueta.nota.import", nameof(Brain), brain.Id,
            previousValue: null,
            newValue: new { cerebro = brain.Slug, created, updated, skipped, relocated, carpetas = foldersCreated, ignorados = read.IgnoredFiles, overwrite },
            tenantId: actor.TenantId, reason: AuditReason);
        try
        {
            // Un solo SaveChanges = una transaccion: o entra todo el vault (notas + carpetas) o nada.
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return TaskCoreResult<MockupBrainImportResult>.Conflict("Otra persona cambio el cerebro durante la importacion; intenta de nuevo.");
        }

        // Ola 3b: adjuntos al gestor de archivos DESPUES de confirmar las notas (el binario no participa de la
        // transaccion de BD). Si uno falla, las notas quedan y la imagen se ve como "no encontrada": se avisa.
        // v0.16.450: el adjunto guarda su carpeta en Ref2 (Id estable de la carpeta), asi dos archivos con el mismo
        // nombre en carpetas distintas ya no chocan.
        int assetsCreated = 0, assetsSkipped = 0;
        if (read.Assets.Count > 0)
        {
            var current = (await _files.ListAsync(MockupBrainAssets.Module, brain.Id.ToString(), null, ct)).ToList();
            var rootNamesInVault = read.Assets.Where((a, i) => assetFolders[i] is null)
                .Select(a => a.Name).ToHashSet(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < read.Assets.Count; i++)
            {
                var asset = read.Assets[i];
                var folderRef = FolderRef(folders, assetFolders[i]);
                // Mismo archivo logico: mismo nombre en la misma carpeta. Un adjunto viejo SIN carpeta con ese nombre
                // tambien cuenta (lo subio una importacion anterior a las carpetas) si el vault no trae uno en la raiz.
                var olds = current.Where(f => string.Equals(f.FileName, asset.Name, StringComparison.OrdinalIgnoreCase)
                        && (string.Equals(f.Ref2, folderRef, StringComparison.Ordinal)
                            || (f.Ref2 is null && folderRef is not null && !rootNamesInVault.Contains(asset.Name))))
                    .ToList();
                if (olds.Count > 0)
                {
                    if (!overwrite) { assetsSkipped++; continue; }
                    foreach (var old in olds)
                    {
                        await _files.DeleteAsync(old.Id, ct);
                        current.Remove(old);
                    }
                }
                try
                {
                    await _files.SaveAsync(new FileStorageSaveRequest(MockupBrainAssets.Module, brain.Id.ToString(), folderRef, asset.Name,
                        asset.ContentType, asset.Content), ct);
                    assetsCreated++;
                }
                catch (Exception ex) when (ex is IOException or InvalidOperationException)
                {
                    warnings.Add($"No se pudo guardar el adjunto '{asset.Path}': {ex.Message}");
                }
            }
            _audit.Write(actor.PlatformUserId, "maqueta.nota.import-adjuntos", nameof(Brain), brain.Id,
                previousValue: null, newValue: new { cerebro = brain.Slug, assetsCreated, assetsSkipped, overwrite },
                tenantId: actor.TenantId, reason: AuditReason);
            await _db.SaveChangesAsync(ct);
        }

        return TaskCoreResult<MockupBrainImportResult>.Ok(new MockupBrainImportResult(created, updated, skipped, read.IgnoredFiles, links, warnings,
            assetsCreated, assetsSkipped, relocated, foldersCreated));
    }

    public async Task<IReadOnlyList<MockupBrainAssetDto>> ListAssetsAsync(string slug, bool withUsage = false, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return Array.Empty<MockupBrainAssetDto>(); }
        var files = await _files.ListAsync(MockupBrainAssets.Module, brain.Id.ToString(), null, ct);

        // Uso: que notas (activas) embeben cada adjunto, por la llave del nombre.
        var usage = new Dictionary<string, List<string>>(StringComparer.Ordinal);
        if (withUsage && files.Count > 0)
        {
            var notes = await _db.MockupNotes.AsNoTracking()
                .Where(n => n.BrainId == brain.Id)
                .Select(n => new { n.Title, n.Body })
                .ToListAsync(ct);
            foreach (var n in notes)
            {
                foreach (var key in MockupBrainAssets.Embeds(n.Body))
                {
                    if (!usage.TryGetValue(key, out var list)) { usage[key] = list = new List<string>(); }
                    list.Add(n.Title);
                }
            }
        }

        var folderPaths = await FolderPathsByRefAsync(brain.Id, ct);
        return files
            .Where(f => MockupBrainAssets.ContentTypeFor(f.FileName) is not null)
            .Select(f => new MockupBrainAssetDto(f.Id, f.FileName, MockupBrainAssets.ContentTypeFor(f.FileName)!, f.SizeBytes, f.Url,
                withUsage
                    ? (usage.TryGetValue(MockupBrainAssets.Key(f.FileName), out var used) ? used.OrderBy(t => t, StringComparer.OrdinalIgnoreCase).ToList() : new List<string>())
                    : null,
                f.Ref2 is not null && folderPaths.TryGetValue(f.Ref2, out var folderPath) ? folderPath : null))
            .OrderBy(a => a.Folder ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(a => a.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<TaskCoreResult<bool>> DeleteAssetAsync(string slug, Guid assetId, McpActor actor, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return TaskCoreResult<bool>.NotFound($"No existe el cerebro '{slug}'."); }
        // ADR-0200 ola 3: los cerebros sembrados bloqueados son de solo lectura para el tenant.
        if (brain.IsLocked) { return TaskCoreResult<bool>.Forbidden(LockedMessage); }
        if (!actor.IsOwnerOrAdmin) { return TaskCoreResult<bool>.Forbidden("Solo Owner/Admin borra adjuntos del cerebro (el borrado es definitivo)."); }
        // El adjunto debe ser de ESTE proyecto (modulo + Ref1): no se borra cualquier archivo del gestor por su id.
        var asset = (await _files.ListAsync(MockupBrainAssets.Module, brain.Id.ToString(), null, ct)).FirstOrDefault(f => f.Id == assetId);
        if (asset is null) { return TaskCoreResult<bool>.NotFound("El adjunto no existe en este proyecto."); }
        var usedIn = (await ListAssetsAsync(slug, withUsage: true, ct)).FirstOrDefault(a => a.Id == assetId)?.UsedIn ?? Array.Empty<string>();

        if (!await _files.DeleteAsync(asset.Id, ct)) { return TaskCoreResult<bool>.NotFound("El adjunto ya no existe."); }
        _audit.Write(actor.PlatformUserId, "maqueta.nota.adjunto-borrar", nameof(Brain), brain.Id,
            previousValue: new { nombre = asset.FileName, bytes = asset.SizeBytes, notas = usedIn }, newValue: null,
            tenantId: actor.TenantId, reason: AuditReason);
        await _db.SaveChangesAsync(ct);
        return TaskCoreResult<bool>.Ok(true);
    }

    public async Task<TaskCoreResult<MockupBrainAssetDto>> UploadAssetAsync(string slug, string fileName, byte[] content, McpActor actor,
        CancellationToken ct = default, string? folder = null)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return TaskCoreResult<MockupBrainAssetDto>.NotFound($"No existe el cerebro '{slug}'."); }
        // ADR-0200 ola 3: los cerebros sembrados bloqueados son de solo lectura para el tenant.
        if (brain.IsLocked) { return TaskCoreResult<MockupBrainAssetDto>.Forbidden(LockedMessage); }
        var name = MockupBrainAssets.SafeName(fileName);
        var type = MockupBrainAssets.ContentTypeFor(name);
        if (name is null || type is null)
        {
            return TaskCoreResult<MockupBrainAssetDto>.Invalid("Solo se adjuntan imagenes PNG, JPG, GIF, WEBP o BMP y documentos PDF.");
        }
        if (content is null || content.Length == 0) { return TaskCoreResult<MockupBrainAssetDto>.Invalid("El archivo esta vacio."); }
        if (content.Length > MockupBrainAssets.MaxAssetBytes)
        {
            return TaskCoreResult<MockupBrainAssetDto>.Invalid($"El adjunto supera {MockupBrainAssets.MaxAssetBytes / (1024 * 1024)} MB.");
        }
        if (!MockupBrainAssets.MatchesSignature(content, type))
        {
            return TaskCoreResult<MockupBrainAssetDto>.Invalid("El contenido del archivo no corresponde a su extension.");
        }

        var (cleanFolder, folderError) = BrainFolderPaths.Normalize(folder);
        if (folderError is not null) { return TaskCoreResult<MockupBrainAssetDto>.Invalid(folderError); }
        // La carpeta (y sus ancestros) se confirma ANTES de subir el binario: el adjunto la referencia por Id.
        var folders = await LoadFoldersAsync(_db, brain.Id, ct);
        var canonical = EnsureFolder(_db, folders, brain.Id, actor.TenantId, cleanFolder);
        if (folders.Count > BrainFolderPaths.MaxFoldersPerBrain) { return TaskCoreResult<MockupBrainAssetDto>.Invalid(TooManyFolders); }
        await _db.SaveChangesAsync(ct);
        var folderRef = FolderRef(folders, canonical);

        // El nombre se numera solo si ya existe en la MISMA carpeta.
        var taken = (await _files.ListAsync(MockupBrainAssets.Module, brain.Id.ToString(), null, ct))
            .Where(f => string.Equals(f.Ref2, folderRef, StringComparison.Ordinal))
            .Select(f => f.FileName).ToHashSet(StringComparer.OrdinalIgnoreCase);
        name = MockupBrainAssets.UniqueName(name, taken);
        var stored = await _files.SaveAsync(new FileStorageSaveRequest(MockupBrainAssets.Module, brain.Id.ToString(), folderRef, name, type, content), ct);
        _audit.Write(actor.PlatformUserId, "maqueta.nota.adjunto", nameof(Brain), brain.Id,
            previousValue: null, newValue: new { cerebro = brain.Slug, nombre = name, carpeta = canonical, bytes = content.Length },
            tenantId: actor.TenantId, reason: AuditReason);
        await _db.SaveChangesAsync(ct);
        return TaskCoreResult<MockupBrainAssetDto>.Ok(new MockupBrainAssetDto(stored.Id, stored.FileName, type, stored.SizeBytes, stored.Url, null, canonical));
    }

    // ------------------------------------------------------------------ exportar y papelera (v0.16.352)

    public async Task<TaskCoreResult<MockupBrainExportZip>> ExportVaultAsync(string slug, McpActor actor, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return TaskCoreResult<MockupBrainExportZip>.NotFound($"No existe el cerebro '{slug}'."); }

        var notes = (await _db.MockupNotes.AsNoTracking()
                .Where(n => n.BrainId == brain.Id)
                .Select(n => new { n.Title, n.Body, n.CreatedAt, n.UpdatedAt, n.Folder })
                .ToListAsync(ct))
            .Select(n => new MockupBrainExportNote(n.Title, n.Body, n.UpdatedAt ?? n.CreatedAt, n.Folder))
            .ToList();
        var folderPaths = await FolderPathsByRefAsync(brain.Id, ct);

        // Los binarios salen del gestor de archivos; si uno no se puede leer se avisa dentro del ZIP.
        var warnings = new List<string>();
        var assets = new List<MockupBrainExportAsset>();
        foreach (var f in await _files.ListAsync(MockupBrainAssets.Module, brain.Id.ToString(), null, ct))
        {
            if (MockupBrainAssets.ContentTypeFor(f.FileName) is null) { continue; }
            try
            {
                var content = await _files.ReadAsync(f.Id, ct);
                if (content is null) { warnings.Add($"No se encontro el binario del adjunto '{f.FileName}'."); continue; }
                assets.Add(new MockupBrainExportAsset(f.FileName, content.Content,
                    f.Ref2 is not null && folderPaths.TryGetValue(f.Ref2, out var folderPath) ? folderPath : null));
            }
            catch (Exception ex) when (ex is IOException or InvalidOperationException)
            {
                warnings.Add($"No se pudo leer el adjunto '{f.FileName}': {ex.Message}");
            }
        }

        var zip = MockupBrainExport.Build(brain.Slug, notes, assets, warnings, folderPaths.Values.ToList());
        _audit.Write(actor.PlatformUserId, "maqueta.nota.export", nameof(Brain), brain.Id,
            previousValue: null, newValue: new { cerebro = brain.Slug, notas = zip.Notes, adjuntos = zip.Assets, bytes = zip.Zip.Length },
            tenantId: actor.TenantId, reason: AuditReason);
        await _db.SaveChangesAsync(ct);
        return TaskCoreResult<MockupBrainExportZip>.Ok(zip);
    }

    public async Task<IReadOnlyList<MockupArchivedNoteDto>> ListArchivedNotesAsync(string slug, McpActor actor, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return Array.Empty<MockupArchivedNoteDto>(); }
        var rows = await ArchivedQuery(brain.Id, actor.TenantId)
            .OrderByDescending(n => n.DeletedAt)
            .Take(MaxNotesPerProject)
            .Select(n => new { n.Id, n.Title, n.TitleKey, n.Body, n.DeletedAt, n.UpdatedByName, n.AuthorName, n.AuthorTenantUserId })
            .ToListAsync(ct);
        if (rows.Count == 0) { return Array.Empty<MockupArchivedNoteDto>(); }

        var keys = rows.Select(r => r.TitleKey).Distinct().ToList();
        var taken = (await _db.MockupNotes.AsNoTracking()
                .Where(n => n.BrainId == brain.Id && keys.Contains(n.TitleKey))
                .Select(n => n.TitleKey)
                .ToListAsync(ct))
            .ToHashSet(StringComparer.Ordinal);
        return rows.Select(r => new MockupArchivedNoteDto(r.Id, r.Title, MockupBrainLinks.Snippet(r.Body), r.DeletedAt, r.UpdatedByName, r.AuthorName,
                actor.IsOwnerOrAdmin || r.AuthorTenantUserId == actor.TenantUserId, taken.Contains(r.TitleKey)))
            .ToList();
    }

    public async Task<TaskCoreResult<MockupNoteDto>> RestoreNoteAsync(string slug, Guid id, McpActor actor, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return TaskCoreResult<MockupNoteDto>.NotFound($"No existe el cerebro '{slug}'."); }
        // ADR-0200 ola 3: los cerebros sembrados bloqueados son de solo lectura para el tenant.
        if (brain.IsLocked) { return TaskCoreResult<MockupNoteDto>.Forbidden(LockedMessage); }
        var note = await ArchivedQuery(brain.Id, actor.TenantId).FirstOrDefaultAsync(n => n.Id == id, ct);
        if (note is null) { return TaskCoreResult<MockupNoteDto>.NotFound("La nota no esta en la papelera (quizas ya la restauraron)."); }
        if (!actor.IsOwnerOrAdmin && note.AuthorTenantUserId != actor.TenantUserId)
        {
            return TaskCoreResult<MockupNoteDto>.Forbidden("Solo quien creo la nota o un Owner/Admin puede restaurarla.");
        }
        var total = await _db.MockupNotes.CountAsync(n => n.BrainId == brain.Id, ct);
        if (total >= MaxNotesPerProject) { return TaskCoreResult<MockupNoteDto>.Invalid($"El cerebro ya tiene {MaxNotesPerProject:N0} notas (tope)."); }

        // Si el titulo ya lo usa otra nota activa, vuelve como "Titulo (restaurada)" (o "(restaurada 2)", ...).
        var originalTitle = note.Title;
        var activeKeys = (await _db.MockupNotes.AsNoTracking()
                .Where(n => n.BrainId == brain.Id && n.TitleKey.StartsWith(note.TitleKey))
                .Select(n => n.TitleKey)
                .ToListAsync(ct))
            .ToHashSet(StringComparer.Ordinal);
        var title = RestoredTitle(note.Title, activeKeys);

        note.IsDeleted = false;
        note.DeletedAt = null;
        note.DeletedByTenantUserId = null;
        note.Title = title;
        note.TitleKey = MockupBrainLinks.NormalizeTitle(title);
        note.UpdatedByName = Trim150(actor.DisplayName);
        // Su carpeta pudo borrarse mientras estaba archivada (solo se borran vacias de notas activas): se recrea.
        if (note.Folder is not null)
        {
            note.Folder = EnsureFolder(_db, await LoadFoldersAsync(_db, brain.Id, ct), brain.Id, actor.TenantId, note.Folder);
        }
        // Los enlaces salientes se borraron al archivar: se derivan de nuevo del cuerpo. Los entrantes vuelven solos
        // (se resuelven por titulo); con titulo nuevo, los [[Titulo]] de las demas notas siguen apuntando a la activa.
        var links = await ReplaceLinksAsync(note, brain.Id, ct);
        _audit.Write(actor.PlatformUserId, "maqueta.nota.restore", nameof(MockupNote), note.Id,
            previousValue: null,
            newValue: new { cerebro = brain.Slug, note.Title, tituloOriginal = title == originalTitle ? null : originalTitle, enlaces = links },
            tenantId: actor.TenantId, reason: AuditReason);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            return TaskCoreResult<MockupNoteDto>.Conflict("Otra persona cambio la nota. Recarga la papelera e intenta de nuevo.");
        }
        catch (DbUpdateException)
        {
            return TaskCoreResult<MockupNoteDto>.Conflict($"Ya existe una nota llamada '{title}'. Recarga e intenta de nuevo.");
        }

        var saved = await _db.MockupNotes.AsNoTracking().FirstAsync(n => n.Id == note.Id, ct);
        return TaskCoreResult<MockupNoteDto>.Ok(await ToDtoAsync(saved, ct));
    }

    /// <summary>Titulo con el que vuelve una nota: el suyo o, si ya lo usa una activa, "Titulo (restaurada[ n])" (max 200).</summary>
    public static string RestoredTitle(string title, ISet<string> activeKeys)
    {
        var result = title;
        for (var i = 1; activeKeys.Contains(MockupBrainLinks.NormalizeTitle(result)); i++)
        {
            var suffix = i == 1 ? " (restaurada)" : $" (restaurada {i})";
            var stem = title.Length + suffix.Length > 200 ? title[..(200 - suffix.Length)].TrimEnd() : title;
            result = stem + suffix;
        }
        return result;
    }

    // ------------------------------------------------------------------ carpetas (v0.16.450)

    public async Task<IReadOnlyList<BrainFolderDto>> ListFoldersAsync(string slug, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return Array.Empty<BrainFolderDto>(); }
        var rows = await _db.BrainFolders.AsNoTracking().Where(f => f.BrainId == brain.Id)
            .Select(f => new { f.Id, f.Path, f.PathKey }).ToListAsync(ct);
        var counts = (await _db.MockupNotes.AsNoTracking().Where(n => n.BrainId == brain.Id && n.Folder != null)
                .Select(n => n.Folder!).ToListAsync(ct))
            .GroupBy(BrainFolderPaths.Key).ToDictionary(g => g.Key, g => g.Count(), StringComparer.Ordinal);

        var byKey = rows.ToDictionary(r => r.PathKey, r => (r.Id, r.Path), StringComparer.Ordinal);
        // Red de seguridad: una carpeta usada por una nota siempre aparece, aunque le falte su fila.
        foreach (var key in counts.Keys.ToList())
        {
            if (byKey.ContainsKey(key)) { continue; }
            var path = (await _db.MockupNotes.AsNoTracking().Where(n => n.BrainId == brain.Id && n.Folder != null && n.Folder.ToLower() == key)
                .Select(n => n.Folder!).FirstOrDefaultAsync(ct)) ?? key;
            foreach (var p in BrainFolderPaths.WithAncestors(path))
            {
                byKey.TryAdd(BrainFolderPaths.Key(p), (Guid.Empty, p));
            }
        }
        return byKey.Values
            .Select(f => new BrainFolderDto(f.Id, f.Path, BrainFolderPaths.Name(f.Path), BrainFolderPaths.Parent(f.Path),
                counts.GetValueOrDefault(BrainFolderPaths.Key(f.Path))))
            .OrderBy(f => f.Path, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public async Task<int> CountLooseImportsAsync(string slug, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null || brain.IsLocked || await UsesFoldersAsync(brain.Id, ct)) { return 0; }
        var paths = await _db.MockupNotes.AsNoTracking().Where(n => n.BrainId == brain.Id && n.ImportedFrom != null)
            .Select(n => new { n.Id, n.ImportedFrom }).ToListAsync(ct);
        return ImportFolders(paths.Select(p => (p.Id, p.ImportedFrom!))).Count;
    }

    public async Task<TaskCoreResult<int>> OrganizeLooseImportsAsync(string slug, McpActor actor, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return TaskCoreResult<int>.NotFound($"No existe el cerebro '{slug}'."); }
        if (brain.IsLocked) { return TaskCoreResult<int>.Forbidden(LockedMessage); }
        if (await UsesFoldersAsync(brain.Id, ct)) { return TaskCoreResult<int>.Conflict("Este cerebro ya tiene carpetas; mueve las notas sueltas a mano."); }

        var notes = await _db.MockupNotes.Where(n => n.BrainId == brain.Id && n.ImportedFrom != null).ToListAsync(ct);
        var target = ImportFolders(notes.Select(n => (n.Id, n.ImportedFrom!)));
        if (target.Count == 0) { return TaskCoreResult<int>.Ok(0); }
        var folders = await LoadFoldersAsync(_db, brain.Id, ct);
        foreach (var note in notes)
        {
            if (target.TryGetValue(note.Id, out var folder)) { note.Folder = EnsureFolder(_db, folders, brain.Id, actor.TenantId, folder); }
        }
        if (folders.Count > BrainFolderPaths.MaxFoldersPerBrain) { return TaskCoreResult<int>.Invalid(TooManyFolders); }
        _audit.Write(actor.PlatformUserId, "maqueta.carpeta.organizar", nameof(Brain), brain.Id,
            previousValue: null, newValue: new { cerebro = brain.Slug, notas = target.Count, carpetas = folders.Count },
            tenantId: actor.TenantId, reason: AuditReason);
        try
        {
            // Un solo SaveChanges = una transaccion: todas las notas quedan ubicadas o ninguna.
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return TaskCoreResult<int>.Conflict("Otra persona cambio las notas o las carpetas al mismo tiempo; recarga e intenta de nuevo.");
        }
        return TaskCoreResult<int>.Ok(target.Count);
    }

    private async Task<bool> UsesFoldersAsync(Guid brainId, CancellationToken ct)
        => await _db.BrainFolders.AsNoTracking().AnyAsync(f => f.BrainId == brainId, ct)
           || await _db.MockupNotes.AsNoTracking().AnyAsync(n => n.BrainId == brainId && n.Folder != null, ct);

    /// <summary>
    /// Carpeta de cada nota segun su ruta en el vault (PURO). Solo cuenta rutas .md ("plantilla" y similares no lo son); la
    /// raiz comun se quita igual que al importar. Las que estaban en la raiz del vault no salen.
    /// </summary>
    public static IReadOnlyDictionary<Guid, string> ImportFolders(IEnumerable<(Guid Id, string Path)> imported)
    {
        var rows = imported.Where(n => n.Path.EndsWith(".md", StringComparison.OrdinalIgnoreCase)).ToList();
        var root = BrainFolderPaths.CommonRoot(rows.Select(n => n.Path));
        var result = new Dictionary<Guid, string>();
        foreach (var (id, path) in rows)
        {
            if (BrainFolderPaths.FolderOf(path, root) is { } folder) { result[id] = folder; }
        }
        return result;
    }

    public async Task<TaskCoreResult<BrainFolderDto>> CreateFolderAsync(string slug, string path, McpActor actor, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return TaskCoreResult<BrainFolderDto>.NotFound($"No existe el cerebro '{slug}'."); }
        if (brain.IsLocked) { return TaskCoreResult<BrainFolderDto>.Forbidden(LockedMessage); }
        var (clean, error) = BrainFolderPaths.Normalize(path);
        if (error is not null) { return TaskCoreResult<BrainFolderDto>.Invalid(error); }
        if (clean is null) { return TaskCoreResult<BrainFolderDto>.Invalid("Escribe el nombre de la carpeta."); }

        var folders = await LoadFoldersAsync(_db, brain.Id, ct);
        var before = folders.Count;
        var canonical = EnsureFolder(_db, folders, brain.Id, actor.TenantId, clean)!;
        if (folders.Count > BrainFolderPaths.MaxFoldersPerBrain) { return TaskCoreResult<BrainFolderDto>.Invalid(TooManyFolders); }
        if (folders.Count > before)
        {
            _audit.Write(actor.PlatformUserId, "maqueta.carpeta.crear", nameof(Brain), brain.Id,
                previousValue: null, newValue: new { cerebro = brain.Slug, carpeta = canonical }, tenantId: actor.TenantId, reason: AuditReason);
            try { await _db.SaveChangesAsync(ct); }
            catch (DbUpdateException) { return TaskCoreResult<BrainFolderDto>.Conflict("Otra persona creo esa carpeta al mismo tiempo; recarga."); }
        }
        var row = folders[BrainFolderPaths.Key(canonical)];
        var notes = await _db.MockupNotes.CountAsync(n => n.BrainId == brain.Id && n.Folder == canonical, ct);
        return TaskCoreResult<BrainFolderDto>.Ok(new BrainFolderDto(row.Id, row.Path, BrainFolderPaths.Name(row.Path), BrainFolderPaths.Parent(row.Path), notes));
    }

    public async Task<TaskCoreResult<MockupNoteDto>> MoveNoteAsync(string slug, Guid id, string? folder, McpActor actor, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return TaskCoreResult<MockupNoteDto>.NotFound($"No existe el cerebro '{slug}'."); }
        if (brain.IsLocked) { return TaskCoreResult<MockupNoteDto>.Forbidden(LockedMessage); }
        var (clean, error) = BrainFolderPaths.Normalize(folder);
        if (error is not null) { return TaskCoreResult<MockupNoteDto>.Invalid(error); }
        var note = await _db.MockupNotes.FirstOrDefaultAsync(n => n.Id == id && n.BrainId == brain.Id, ct);
        if (note is null) { return TaskCoreResult<MockupNoteDto>.NotFound("La nota no existe o fue archivada."); }

        var folders = await LoadFoldersAsync(_db, brain.Id, ct);
        var canonical = EnsureFolder(_db, folders, brain.Id, actor.TenantId, clean);
        if (folders.Count > BrainFolderPaths.MaxFoldersPerBrain) { return TaskCoreResult<MockupNoteDto>.Invalid(TooManyFolders); }
        if (string.Equals(note.Folder, canonical, StringComparison.Ordinal))
        {
            return TaskCoreResult<MockupNoteDto>.Ok(await ToDtoAsync(note, ct));
        }
        var previous = note.Folder;
        note.Folder = canonical;
        note.UpdatedByName = Trim150(actor.DisplayName);
        _audit.Write(actor.PlatformUserId, "maqueta.nota.mover", nameof(MockupNote), note.Id,
            previousValue: new { carpeta = previous }, newValue: new { cerebro = brain.Slug, note.Title, carpeta = canonical },
            tenantId: actor.TenantId, reason: AuditReason);
        try
        {
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return TaskCoreResult<MockupNoteDto>.Conflict("Otra persona cambio la nota o la carpeta al mismo tiempo; recarga e intenta de nuevo.");
        }
        var saved = await _db.MockupNotes.AsNoTracking().FirstAsync(n => n.Id == note.Id, ct);
        return TaskCoreResult<MockupNoteDto>.Ok(await ToDtoAsync(saved, ct));
    }

    public async Task<TaskCoreResult<string>> MoveFolderAsync(string slug, string path, string newPath, McpActor actor, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return TaskCoreResult<string>.NotFound($"No existe el cerebro '{slug}'."); }
        if (brain.IsLocked) { return TaskCoreResult<string>.Forbidden(LockedMessage); }
        var (from, fromError) = BrainFolderPaths.Normalize(path);
        if (fromError is not null || from is null) { return TaskCoreResult<string>.Invalid(fromError ?? "Indica la carpeta a mover."); }
        var (to, toError) = BrainFolderPaths.Normalize(newPath);
        if (toError is not null) { return TaskCoreResult<string>.Invalid(toError); }
        if (to is null) { return TaskCoreResult<string>.Invalid("Indica el nombre o la ruta nueva de la carpeta."); }

        var folders = await LoadFoldersAsync(_db, brain.Id, ct);
        if (!folders.TryGetValue(BrainFolderPaths.Key(from), out var source)) { return TaskCoreResult<string>.NotFound($"No existe la carpeta '{from}'."); }
        from = source.Path;
        var sameKey = BrainFolderPaths.Key(to) == BrainFolderPaths.Key(from);
        if (to == from) { return TaskCoreResult<string>.Ok(from); }
        if (!sameKey && BrainFolderPaths.IsSameOrUnder(to, from)) { return TaskCoreResult<string>.Invalid("Una carpeta no se puede mover dentro de si misma."); }
        if (!sameKey && folders.ContainsKey(BrainFolderPaths.Key(to))) { return TaskCoreResult<string>.Conflict($"Ya existe la carpeta '{folders[BrainFolderPaths.Key(to)].Path}'."); }

        // El destino se acomoda a las mayusculas de su carpeta padre si ya existe ("docs/x" bajo "Docs").
        var parent = BrainFolderPaths.Parent(to);
        var canonicalParent = parent is null ? null : EnsureFolder(_db, folders, brain.Id, actor.TenantId, parent);
        var target = canonicalParent is null ? BrainFolderPaths.Name(to) : canonicalParent + "/" + BrainFolderPaths.Name(to);
        if (target == from) { return TaskCoreResult<string>.Ok(from); }

        var moving = folders.Values.Where(f => BrainFolderPaths.IsSameOrUnder(f.Path, from)).ToList();
        foreach (var f in moving)
        {
            var rebased = BrainFolderPaths.Rebase(f.Path, from, target)!;
            var (_, err) = BrainFolderPaths.Normalize(rebased);
            if (err is not null) { return TaskCoreResult<string>.Invalid($"'{rebased}': {err}"); }
        }
        foreach (var f in moving)
        {
            folders.Remove(f.PathKey);
            f.Path = BrainFolderPaths.Rebase(f.Path, from, target)!;
            f.PathKey = BrainFolderPaths.Key(f.Path);
            folders[f.PathKey] = f;
        }

        // Notas activas Y archivadas (al restaurarse vuelven a la carpeta ya renombrada).
        var userName = Trim150(actor.DisplayName);
        var notes = await _db.MockupNotes.Where(n => n.BrainId == brain.Id && n.Folder != null).ToListAsync(ct);
        notes.AddRange(await ArchivedQuery(brain.Id, actor.TenantId).Where(n => n.Folder != null).ToListAsync(ct));
        var movedNotes = 0;
        foreach (var n in notes.Where(n => BrainFolderPaths.IsSameOrUnder(n.Folder, from)))
        {
            n.Folder = BrainFolderPaths.Rebase(n.Folder, from, target);
            if (!n.IsDeleted) { n.UpdatedByName = userName; movedNotes++; }
        }

        _audit.Write(actor.PlatformUserId, "maqueta.carpeta.mover", nameof(Brain), brain.Id,
            previousValue: new { carpeta = from }, newValue: new { cerebro = brain.Slug, carpeta = target, subcarpetas = moving.Count - 1, notas = movedNotes },
            tenantId: actor.TenantId, reason: AuditReason);
        try
        {
            // Un solo SaveChanges = una transaccion: carpetas y notas cambian juntas o nada.
            await _db.SaveChangesAsync(ct);
        }
        catch (DbUpdateException)
        {
            return TaskCoreResult<string>.Conflict("Otra persona cambio las carpetas o las notas al mismo tiempo; recarga e intenta de nuevo.");
        }
        return TaskCoreResult<string>.Ok(target);
    }

    public async Task<TaskCoreResult<bool>> DeleteFolderAsync(string slug, string path, McpActor actor, CancellationToken ct = default)
    {
        var brain = await FindBrainAsync(slug, ct);
        if (brain is null) { return TaskCoreResult<bool>.NotFound($"No existe el cerebro '{slug}'."); }
        if (brain.IsLocked) { return TaskCoreResult<bool>.Forbidden(LockedMessage); }
        var (clean, error) = BrainFolderPaths.Normalize(path);
        if (error is not null || clean is null) { return TaskCoreResult<bool>.Invalid(error ?? "Indica la carpeta a borrar."); }
        var folders = await LoadFoldersAsync(_db, brain.Id, ct);
        if (!folders.TryGetValue(BrainFolderPaths.Key(clean), out var source)) { return TaskCoreResult<bool>.NotFound($"No existe la carpeta '{clean}'."); }

        var inside = folders.Values.Where(f => BrainFolderPaths.IsSameOrUnder(f.Path, source.Path)).ToList();
        var noteCount = (await _db.MockupNotes.AsNoTracking().Where(n => n.BrainId == brain.Id && n.Folder != null).Select(n => n.Folder).ToListAsync(ct))
            .Count(f => BrainFolderPaths.IsSameOrUnder(f, source.Path));
        if (noteCount > 0)
        {
            return TaskCoreResult<bool>.Invalid($"La carpeta '{source.Path}' tiene {noteCount} nota(s). Muevelas o archivalas antes de borrarla.");
        }
        var refs = inside.Select(f => f.Id.ToString("N")).ToHashSet(StringComparer.Ordinal);
        var assetCount = (await _files.ListAsync(MockupBrainAssets.Module, brain.Id.ToString(), null, ct)).Count(f => f.Ref2 is not null && refs.Contains(f.Ref2));
        if (assetCount > 0)
        {
            return TaskCoreResult<bool>.Invalid($"La carpeta '{source.Path}' tiene {assetCount} adjunto(s). Borralos antes de borrar la carpeta.");
        }

        _db.BrainFolders.RemoveRange(inside);
        _audit.Write(actor.PlatformUserId, "maqueta.carpeta.borrar", nameof(Brain), brain.Id,
            previousValue: new { carpeta = source.Path, subcarpetas = inside.Count - 1 }, newValue: null,
            tenantId: actor.TenantId, reason: AuditReason);
        await _db.SaveChangesAsync(ct);
        return TaskCoreResult<bool>.Ok(true);
    }

    public async Task<Guid?> FindTaskIdAsync(string number, CancellationToken ct = default)
    {
        var n = (number ?? string.Empty).Trim().ToUpperInvariant();
        if (n.Length == 0) { return null; }
        return await _db.TaskItems.AsNoTracking().Where(t => t.Number == n).Select(t => (Guid?)t.Id).FirstOrDefaultAsync(ct);
    }

    // ------------------------------------------------------------------ vault de Obsidian

    /// <summary>Nota leida del vault. <paramref name="Folder"/> = carpeta dentro del vault (sin la raiz comun); null = raiz.</summary>
    public sealed record VaultNote(string Title, string Body, string Path, string? Folder = null);

    /// <summary>Adjunto leido del vault (imagen o PDF ya validado por extension y firma), con su carpeta.</summary>
    public sealed record VaultAsset(string Name, string Path, string ContentType, byte[] Content, string? Folder = null);

    /// <param name="Folders">Carpetas que trae el ZIP como entradas de directorio (asi se conservan tambien las vacias).</param>
    public sealed record VaultRead(string? Error, IReadOnlyList<VaultNote> Notes, int IgnoredFiles, IReadOnlyList<string> Warnings,
        IReadOnlyList<VaultAsset> Assets, IReadOnlyList<string>? Folders = null);

    /// <summary>
    /// Lee los .md de un ZIP de vault de Obsidian (PURO, sin BD): el titulo es el nombre del archivo (asi enlaza Obsidian).
    /// Ignora la carpeta .obsidian, ocultos, __MACOSX y los adjuntos no permitidos. Desde v0.16.450 conserva la CARPETA
    /// de cada nota y adjunto (quitando la carpeta raiz del vault si todo el ZIP esta dentro de una). Si dos archivos de
    /// carpetas distintas se llaman igual, el segundo se titula "Nombre (carpeta)" y se avisa (el titulo es unico).
    /// </summary>
    public static VaultRead ReadVault(byte[] zip)
    {
        if (zip is null || zip.Length == 0) { return Fail("El archivo esta vacio."); }
        if (zip.Length > MaxVaultZipBytes) { return Fail($"El ZIP supera {MaxVaultZipBytes / (1024 * 1024)} MB."); }
        var notes = new List<VaultNote>();
        var warnings = new List<string>();
        var keys = new HashSet<string>(StringComparer.Ordinal);
        var assets = new List<VaultAsset>();
        var assetKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var folders = new List<string>();
        var folderKeys = new HashSet<string>(StringComparer.Ordinal);
        var ignored = 0;
        try
        {
            using var archive = new ZipArchive(new MemoryStream(zip, writable: false), ZipArchiveMode.Read);
            if (archive.Entries.Count > MockupService.MaxEntries) { return Fail($"El ZIP tiene mas de {MockupService.MaxEntries} entradas."); }

            // 1) Entradas utiles (rutas seguras, sin ocultos). La raiz comun se calcula sobre ellas.
            var entries = new List<(ZipArchiveEntry Entry, string Path)>();
            foreach (var e in archive.Entries.OrderBy(e => e.FullName.Count(c => c == '/' || c == '\\')).ThenBy(e => e.FullName, StringComparer.Ordinal))
            {
                var path = MockupService.NormalizeEntry(e.FullName);
                if (path is null) { return Fail($"Ruta no permitida en el ZIP: '{e.FullName}'."); }
                if (path.Length == 0 || MockupService.IsHiddenPath(path.TrimEnd('/'))) { continue; }
                entries.Add((e, path));
            }
            var root = BrainFolderPaths.CommonRoot(entries.Select(x => x.Path.EndsWith('/') ? x.Path + "_" : x.Path));

            foreach (var (e, path) in entries)
            {
                if (path.EndsWith('/'))
                {
                    // Directorio: se conserva como carpeta (aunque este vacio).
                    if (BrainFolderPaths.DirectoryOf(path, root) is { } dir && folderKeys.Add(BrainFolderPaths.Key(dir))) { folders.Add(dir); }
                    continue;
                }
                var folder = BrainFolderPaths.FolderOf(path, root);
                if (!path.EndsWith(".md", StringComparison.OrdinalIgnoreCase))
                {
                    // Ola 3b: imagenes y PDF del vault van al gestor de archivos (los embebe ![[nombre]]).
                    var type = MockupBrainAssets.ContentTypeFor(path);
                    if (type is null) { ignored++; continue; }
                    if (assets.Count >= MockupBrainAssets.MaxAssetsPerImport) { warnings.Add($"'{path}': tope de {MockupBrainAssets.MaxAssetsPerImport} adjuntos; se omitio."); continue; }
                    if (e.Length > MockupBrainAssets.MaxAssetBytes) { warnings.Add($"'{path}' supera {MockupBrainAssets.MaxAssetBytes / (1024 * 1024)} MB; se omitio."); continue; }
                    var assetName = MockupBrainAssets.SafeName(path)!;
                    // v0.16.450: el mismo nombre en carpetas distintas ya no choca (cada adjunto queda en su carpeta).
                    if (!assetKeys.Add(BrainFolderPaths.Key(folder) + "/" + assetName.ToLowerInvariant()))
                    {
                        warnings.Add($"'{path}' repite el nombre de otro adjunto de la misma carpeta ('{assetName}'); se omitio.");
                        continue;
                    }
                    byte[] bytes;
                    using (var ms = new MemoryStream())
                    {
                        using (var s = e.Open()) { s.CopyTo(ms); }
                        bytes = ms.ToArray();
                    }
                    if (!MockupBrainAssets.MatchesSignature(bytes, type)) { warnings.Add($"'{path}' no es un {type} valido; se omitio."); continue; }
                    assets.Add(new VaultAsset(assetName, path, type, bytes, folder));
                    continue;
                }
                if (notes.Count >= MaxVaultNotes) { return Fail($"El vault trae mas de {MaxVaultNotes} notas (tope por importacion)."); }
                if (e.Length > MaxBodyLength * 4L) { warnings.Add($"'{path}' es demasiado grande; se omitio."); continue; }

                string body;
                using (var reader = new StreamReader(e.Open(), Encoding.UTF8, detectEncodingFromByteOrderMarks: true))
                {
                    body = reader.ReadToEnd().Replace("\r\n", "\n");
                }
                if (body.Length > MaxBodyLength) { warnings.Add($"'{path}' supera {MaxBodyLength:N0} caracteres; se omitio."); continue; }

                var name = System.IO.Path.GetFileNameWithoutExtension(path);
                var (title, error) = MockupBrainLinks.CleanTitle(name);
                if (error is not null)
                {
                    // Nombres con caracteres reservados: se limpian para no perder la nota.
                    (title, error) = MockupBrainLinks.CleanTitle(MockupBrainLinks.SafeTitle(name) + " (nota)");
                    if (error is not null) { warnings.Add($"'{path}': {error} Se omitio."); continue; }
                    warnings.Add($"'{path}' se importo como '{title}' (el nombre tenia caracteres reservados).");
                }
                if (!keys.Add(MockupBrainLinks.NormalizeTitle(title)))
                {
                    var last = path.Contains('/') ? path[..path.LastIndexOf('/')].Split('/').Last() : "raiz";
                    var alt = MockupBrainLinks.CleanTitle($"{title} ({last})").Title;
                    if (alt is null || !keys.Add(MockupBrainLinks.NormalizeTitle(alt)))
                    {
                        warnings.Add($"'{path}' repite el titulo '{title}'; se omitio.");
                        continue;
                    }
                    warnings.Add($"'{path}' repite el titulo '{title}'; se importo como '{alt}'.");
                    title = alt;
                }
                notes.Add(new VaultNote(title!, body, path.Length > 400 ? path[^400..] : path, folder));
            }
        }
        catch (InvalidDataException)
        {
            return Fail("El archivo no es un ZIP valido.");
        }
        if (notes.Count == 0) { return Fail("El ZIP no trae notas .md."); }
        if (ignored > 0) { warnings.Add($"Se ignoraron {ignored} archivos que no son notas .md ni adjuntos permitidos (imagenes PNG/JPG/GIF/WEBP/BMP o PDF)."); }
        return new VaultRead(null, notes, ignored, warnings, assets, folders);

        static VaultRead Fail(string error) => new(error, Array.Empty<VaultNote>(), 0, Array.Empty<string>(), Array.Empty<VaultAsset>());
    }

    // ------------------------------------------------------------------ helpers

    private const string TooManyFolders = "El cerebro llego al tope de carpetas; agrupa o borra las vacias.";

    /// <summary>Carpetas del cerebro (rastreadas, para crear/mover) por <see cref="BrainFolder.PathKey"/>.</summary>
    internal static async Task<Dictionary<string, BrainFolder>> LoadFoldersAsync(IApplicationDbContext db, Guid brainId, CancellationToken ct)
        => (await db.BrainFolders.Where(f => f.BrainId == brainId).ToListAsync(ct))
            .GroupBy(f => f.PathKey, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

    /// <summary>
    /// Asegura la carpeta y sus ancestros (en el change tracker; se guardan con la operacion). Devuelve la ruta CANONICA:
    /// cada segmento toma las mayusculas de la carpeta que ya existia ("docs/x" bajo "Docs" queda "Docs/x"). Null = raiz.
    /// </summary>
    internal static string? EnsureFolder(IApplicationDbContext db, Dictionary<string, BrainFolder> folders, Guid brainId, Guid tenantId, string? path)
    {
        if (string.IsNullOrEmpty(path)) { return null; }
        string? canonical = null;
        foreach (var segment in path.Split('/'))
        {
            var candidate = canonical is null ? segment : canonical + "/" + segment;
            var key = BrainFolderPaths.Key(candidate);
            if (folders.TryGetValue(key, out var existing))
            {
                canonical = existing.Path;
                continue;
            }
            var row = new BrainFolder { TenantId = tenantId, BrainId = brainId, Path = candidate, PathKey = key };
            db.BrainFolders.Add(row);
            folders[key] = row;
            canonical = candidate;
        }
        return canonical;
    }

    /// <summary>Ref2 del gestor de archivos para un adjunto de esa carpeta (Id de la carpeta); null = raiz.</summary>
    private static string? FolderRef(Dictionary<string, BrainFolder> folders, string? canonical)
        => canonical is not null && folders.TryGetValue(BrainFolderPaths.Key(canonical), out var f) ? f.Id.ToString("N") : null;

    /// <summary>Ruta de cada carpeta por su Ref2 (Id "N"), para mostrar en que carpeta esta cada adjunto.</summary>
    private async Task<Dictionary<string, string>> FolderPathsByRefAsync(Guid brainId, CancellationToken ct)
        => (await _db.BrainFolders.AsNoTracking().Where(f => f.BrainId == brainId).Select(f => new { f.Id, f.Path }).ToListAsync(ct))
            .ToDictionary(f => f.Id.ToString("N"), f => f.Path, StringComparer.Ordinal);

    private sealed record BrainRef(Guid Id, string Slug, bool IsLocked);

    /// <summary>Cerebro ACTIVO por slug (ADR-0200). El filtro global ya lo acota al tenant y oculta los archivados.</summary>
    private async Task<BrainRef?> FindBrainAsync(string slug, CancellationToken ct)
    {
        var clean = (slug ?? string.Empty).Trim().ToLowerInvariant();
        if (!MockupService.IsValidSlug(clean)) { return null; }
        return await _db.Brains.AsNoTracking()
            .Where(b => b.Slug == clean)
            .Select(b => new BrainRef(b.Id, b.Slug, b.IsLocked))
            .FirstOrDefaultAsync(ct);
    }

    /// <summary>
    /// Notas ARCHIVADAS del proyecto. El filtro global las oculta, asi que se ignora y se repone a mano el tenant
    /// (patron documentado en EcorexDbContext para ver/restaurar soft-borrados); el proyecto ya salio filtrado por tenant.
    /// </summary>
    private IQueryable<MockupNote> ArchivedQuery(Guid brainId, Guid tenantId)
        => _db.MockupNotes.IgnoreQueryFilters()
            .Where(n => n.TenantId == tenantId && n.BrainId == brainId && n.IsDeleted);

    /// <summary>Enlaces cuyo origen es una nota activa (el join aplica el filtro de tenant y de soft-delete de la nota).</summary>
    private IQueryable<MockupNoteLink> ActiveLinksQuery(Guid brainId)
        => from l in _db.MockupNoteLinks.AsNoTracking()
           where l.BrainId == brainId
           join n in _db.MockupNotes.AsNoTracking() on l.FromNoteId equals n.Id
           select l;

    /// <summary>Reescribe los enlaces derivados de la nota (en el change tracker; se guardan con la nota). Devuelve cuantos.</summary>
    private async Task<int> ReplaceLinksAsync(MockupNote note, Guid brainId, CancellationToken ct)
    {
        if (_db.MockupNotes.Entry(note).State != EntityState.Added)
        {
            var old = await _db.MockupNoteLinks.Where(l => l.FromNoteId == note.Id).ToListAsync(ct);
            _db.MockupNoteLinks.RemoveRange(old);
        }
        var parsed = MockupBrainLinks.Parse(note.Body)
            .Where(l => !(l.Kind == MockupBrainLinkKinds.Note && l.Key == note.TitleKey))
            .Take(MaxLinksPerNote)
            .ToList();
        foreach (var l in parsed)
        {
            _db.MockupNoteLinks.Add(new MockupNoteLink
            {
                TenantId = note.TenantId,
                BrainId = brainId,
                FromNoteId = note.Id,
                TargetKind = l.Kind,
                TargetKey = l.Key.Length > 200 ? l.Key[..200] : l.Key,
                Label = l.Label.Length > 200 ? l.Label[..200] : l.Label
            });
        }
        return parsed.Count;
    }

    private async Task<(Dictionary<Guid, int> Out, Dictionary<string, int> Back)> LinkCountsAsync(Guid brainId, CancellationToken ct)
    {
        var rows = await ActiveLinksQuery(brainId)
            .Select(l => new { l.FromNoteId, l.TargetKind, l.TargetKey })
            .ToListAsync(ct);
        var outCounts = rows.Where(r => r.TargetKind != MockupBrainLinkKinds.Tag).GroupBy(r => r.FromNoteId).ToDictionary(g => g.Key, g => g.Count());
        var back = rows.Where(r => r.TargetKind == MockupBrainLinkKinds.Note)
            .GroupBy(r => r.TargetKey, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.Select(x => x.FromNoteId).Distinct().Count(), StringComparer.Ordinal);
        return (outCounts, back);
    }

    private async Task<Dictionary<string, string>> TaskTitlesAsync(IReadOnlyCollection<string> numbers, CancellationToken ct)
    {
        if (numbers.Count == 0) { return new Dictionary<string, string>(StringComparer.Ordinal); }
        var rows = await _db.TaskItems.AsNoTracking()
            .Where(t => numbers.Contains(t.Number))
            .Select(t => new { t.Number, t.Title })
            .ToListAsync(ct);
        return rows.GroupBy(r => r.Number).ToDictionary(g => g.Key, g => g.First().Title, StringComparer.Ordinal);
    }

    private async Task<MockupNoteDto> ToDtoAsync(MockupNote note, CancellationToken ct)
    {
        var outgoing = MockupBrainLinks.Parse(note.Body)
            .Where(l => !(l.Kind == MockupBrainLinkKinds.Note && l.Key == note.TitleKey))
            .Take(MaxLinksPerNote)
            .ToList();
        var noteKeys = outgoing.Where(l => l.Kind == MockupBrainLinkKinds.Note).Select(l => l.Key).ToList();
        var targets = noteKeys.Count == 0
            ? new Dictionary<string, Guid>()
            : await _db.MockupNotes.AsNoTracking()
                .Where(n => n.BrainId == note.BrainId && noteKeys.Contains(n.TitleKey))
                .ToDictionaryAsync(n => n.TitleKey, n => n.Id, ct);
        var tasks = await TaskTitlesAsync(outgoing.Where(l => l.Kind == MockupBrainLinkKinds.Task).Select(l => l.Key).ToList(), ct);

        var links = outgoing.Select(l => l.Kind switch
        {
            MockupBrainLinkKinds.Note => new MockupNoteLinkDto(l.Kind, l.Key, l.Label, targets.ContainsKey(l.Key), targets.TryGetValue(l.Key, out var nid) ? nid : null),
            MockupBrainLinkKinds.Task => new MockupNoteLinkDto(l.Kind, l.Key, tasks.TryGetValue(l.Key, out var tt) ? $"{l.Key} {tt}" : l.Key, tasks.ContainsKey(l.Key), null),
            _ => new MockupNoteLinkDto(l.Kind, l.Key, l.Label, true, null)
        }).ToList();

        var backIds = await ActiveLinksQuery(note.BrainId)
            .Where(l => l.TargetKind == MockupBrainLinkKinds.Note && l.TargetKey == note.TitleKey && l.FromNoteId != note.Id)
            .Select(l => l.FromNoteId).Distinct().ToListAsync(ct);
        var backlinks = backIds.Count == 0
            ? new List<MockupNoteRefDto>()
            : (await _db.MockupNotes.AsNoTracking()
                    .Where(n => backIds.Contains(n.Id))
                    .Select(n => new { n.Id, n.Title, n.Body })
                    .ToListAsync(ct))
                .OrderBy(n => n.Title, StringComparer.OrdinalIgnoreCase)
                .Select(n => new MockupNoteRefDto(n.Id, n.Title, MockupBrainLinks.Snippet(n.Body)))
                .ToList();

        return new MockupNoteDto(note.Id, note.Title, note.Body, note.Version, note.AuthorTenantUserId, note.AuthorName, note.UpdatedByName,
            note.CreatedAt, note.UpdatedAt ?? note.CreatedAt, note.ImportedFrom, links, backlinks, note.Folder);
    }

    private static string NoteNodeId(Guid id) => "note:" + id.ToString("N");

    private static string? Trim150(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) { return null; }
        var t = s.Trim();
        return t.Length > 150 ? t[..150] : t;
    }
}
