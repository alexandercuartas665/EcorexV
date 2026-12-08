using Ecorex.Application.Common;
using Ecorex.Application.Documentos;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Mantenimientos;

/// <summary>Documento adjunto a un equipo (manual, garantia, plano...).</summary>
public sealed record MttoDocumentoDto(Guid Id, string Titulo, string NombreArchivo, string? TipoMime, long TamanoBytes, DateTimeOffset Subido, int Versiones);

/// <summary>
/// Documentos de un equipo de Mantenimientos (ADR-0225, hallazgo 6). NO crea tablas: guarda en el Gestor Documental
/// (categoria "Equipos (Mantenimientos)", origen <see cref="OrigenDocumento.Equipo"/>, OrigenEntidadId = equipo), asi
/// los archivos heredan versiones, auditoria, soft-delete y busqueda del gestor.
/// </summary>
public interface IMttoDocumentosService
{
    Task<IReadOnlyList<MttoDocumentoDto>> ListAsync(Guid equipoId, CancellationToken ct = default);
    Task<MttoResult> SubirAsync(Guid equipoId, string titulo, string nombreArchivo, string? tipoMime, byte[] contenido, CancellationToken ct = default);
    Task<(byte[] Contenido, string NombreArchivo, string TipoMime)?> DescargarAsync(Guid documentoId, CancellationToken ct = default);
    Task<MttoResult> EliminarAsync(Guid documentoId, CancellationToken ct = default);
}

public sealed class MttoDocumentosService : IMttoDocumentosService
{
    public const string CategoriaNombre = "Equipos (Mantenimientos)";
    public const long MaxBytes = 25L * 1024 * 1024;

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IDocumentoService _docs;

    public MttoDocumentosService(IApplicationDbContext db, ITenantContext tenant, IDocumentoService docs)
    {
        _db = db;
        _tenant = tenant;
        _docs = docs;
    }

    public async Task<IReadOnlyList<MttoDocumentoDto>> ListAsync(Guid equipoId, CancellationToken ct = default)
    {
        var docs = await _db.Documentos.AsNoTracking()
            .Where(d => d.Origen == OrigenDocumento.Equipo && d.OrigenEntidadId == equipoId && d.Activo)
            .OrderByDescending(d => d.CreatedAt)
            .Select(d => new { d.Id, d.Titulo, d.NombreArchivoOriginal, d.VersionActualId, d.CreatedAt, d.NumeroVersiones })
            .ToListAsync(ct);
        var vids = docs.Where(d => d.VersionActualId != null).Select(d => d.VersionActualId!.Value).ToList();
        var versiones = await _db.DocumentoVersiones.AsNoTracking().Where(v => vids.Contains(v.Id))
            .Select(v => new { v.Id, v.TipoMime, v.TamanoBytes }).ToDictionaryAsync(v => v.Id, ct);
        return docs.Select(d =>
        {
            var v = d.VersionActualId is Guid id && versiones.TryGetValue(id, out var x) ? x : null;
            return new MttoDocumentoDto(d.Id, d.Titulo, d.NombreArchivoOriginal, v?.TipoMime, v?.TamanoBytes ?? 0, d.CreatedAt, d.NumeroVersiones);
        }).ToList();
    }

    public async Task<MttoResult> SubirAsync(Guid equipoId, string titulo, string nombreArchivo, string? tipoMime, byte[] contenido, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return MttoResult.Mal("No hay tenant activo."); }
        if (contenido.Length == 0) { return MttoResult.Mal("El archivo est\u00e1 vac\u00edo."); }
        if (contenido.LongLength > MaxBytes) { return MttoResult.Mal("El archivo supera 25 MB."); }
        var equipo = await _db.MttoEquipos.AsNoTracking().Where(e => e.Id == equipoId).Select(e => new { e.Codigo }).FirstOrDefaultAsync(ct);
        if (equipo is null) { return MttoResult.Mal("El equipo no existe."); }
        var nombre = string.IsNullOrWhiteSpace(titulo) ? Path.GetFileNameWithoutExtension(nombreArchivo) : titulo.Trim();
        if (string.IsNullOrWhiteSpace(nombre)) { nombre = "Documento"; }

        var categoria = await CategoriaAsync(tenantId, ct);
        var r = await _docs.SubirDocumentoAsync(new SubirDocumentoRequest(
            CategoriaId: categoria,
            CarpetaId: null,
            Titulo: nombre.Length > 300 ? nombre[..300] : nombre,
            Descripcion: "Documento del equipo " + equipo.Codigo,
            NombreArchivo: string.IsNullOrWhiteSpace(nombreArchivo) ? "archivo" : nombreArchivo.Trim(),
            TipoMime: string.IsNullOrWhiteSpace(tipoMime) ? "application/octet-stream" : tipoMime,
            Contenido: contenido,
            Visibilidad: VisibilidadDocumento.Equipo,
            Origen: OrigenDocumento.Equipo,
            OrigenEntidadId: equipoId), ct);
        return r.IsOk ? MttoResult.Bien(r.Id) : MttoResult.Mal(r.Error ?? "No se pudo guardar el documento.");
    }

    public async Task<(byte[] Contenido, string NombreArchivo, string TipoMime)?> DescargarAsync(Guid documentoId, CancellationToken ct = default)
        => await EsDeEquipoAsync(documentoId, ct) ? await _docs.DescargarAsync(documentoId, null, ct) : null;

    public async Task<MttoResult> EliminarAsync(Guid documentoId, CancellationToken ct = default)
    {
        if (!await EsDeEquipoAsync(documentoId, ct)) { return MttoResult.Mal("El documento no existe."); }
        var r = await _docs.EliminarDocumentoAsync(documentoId, ct);
        return r.IsOk ? MttoResult.Bien(documentoId) : MttoResult.Mal(r.Error ?? "No se pudo eliminar.");
    }

    private Task<bool> EsDeEquipoAsync(Guid documentoId, CancellationToken ct)
        => _db.Documentos.AsNoTracking().AnyAsync(d => d.Id == documentoId && d.Activo && d.Origen == OrigenDocumento.Equipo, ct);

    private async Task<Guid> CategoriaAsync(Guid tenantId, CancellationToken ct)
    {
        var existente = await _db.DocumentoCategorias.Where(c => c.Nombre == CategoriaNombre && c.Activa).Select(c => (Guid?)c.Id).FirstOrDefaultAsync(ct);
        if (existente is Guid id) { return id; }
        var orden = (await _db.DocumentoCategorias.Select(c => (int?)c.Orden).MaxAsync(ct) ?? -1) + 1;
        var cat = new DocumentoCategoria
        {
            TenantId = tenantId,
            Nombre = CategoriaNombre,
            Descripcion = "Manuales, garant\u00edas y planos de los equipos del m\u00f3dulo de Mantenimientos.",
            Icono = "file",
            Color = "#0E9F6E",
            Activa = true,
            Orden = orden
        };
        _db.DocumentoCategorias.Add(cat);
        await _db.SaveChangesAsync(ct);
        return cat.Id;
    }
}
