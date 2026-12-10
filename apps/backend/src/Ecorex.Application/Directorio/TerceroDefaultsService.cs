using Ecorex.Application.Common;
using Ecorex.Application.DataLookups;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Directorio;

/// <summary>
/// Resuelve los valores con los que nace un registro del Directorio (ADR-0231), segun lo configurado en
/// cada campo. Lo usan los dos modales (para precargar la ficha) y TODAS las altas en el servidor (modal,
/// contacto de una empresa, importacion, agentes, promocion de prospectos).
/// </summary>
public interface ITerceroDefaultsService
{
    /// <summary>Defaults vigentes del motor indicado: los campos "mod_" del Modular o los del Clasico.</summary>
    Task<IReadOnlyList<TerceroDefaultValue>> GetAsync(DirectoryEngine engine, CancellationToken cancellationToken = default);
}

/// <summary>Implementacion de <see cref="ITerceroDefaultsService"/>. Aislamiento por el filtro global.</summary>
public sealed class TerceroDefaultsService : ITerceroDefaultsService
{
    private readonly IApplicationDbContext _db;
    private readonly IDataLookupService _lookup;

    public TerceroDefaultsService(IApplicationDbContext db, IDataLookupService lookup)
    {
        _db = db;
        _lookup = lookup;
    }

    public async Task<IReadOnlyList<TerceroDefaultValue>> GetAsync(
        DirectoryEngine engine, CancellationToken cancellationToken = default)
    {
        var modular = engine == DirectoryEngine.Modular;
        var campos = await _db.TerceroFieldDefinitions.AsNoTracking()
            .Where(f => f.DefaultOnCreate != null
                && f.FichaKey.StartsWith(DirectorioModularDefaults.SeccionPrefix) == modular)
            .OrderBy(f => f.FichaKey).ThenBy(f => f.SortOrder)
            .ToListAsync(cancellationToken);

        var result = new List<TerceroDefaultValue>(campos.Count);
        foreach (var f in campos)
        {
            // Un campo que guarda VARIOS valores (arreglo JSON) no tiene un unico valor por defecto.
            if (f.AllowMultiple || !string.IsNullOrWhiteSpace(f.RepeatWithFieldKey)) { continue; }
            var valor = await ResolveAsync(f, cancellationToken);
            if (!string.IsNullOrWhiteSpace(valor)) { result.Add(new TerceroDefaultValue(f.FichaKey, f.FieldKey, valor)); }
        }
        return result;
    }

    private async Task<string?> ResolveAsync(TerceroFieldDefinition f, CancellationToken cancellationToken)
    {
        if (f.FieldType == TerceroFieldType.Select)
        {
            return TerceroFieldDefaults.ResolveSelect(f.Options, f.DefaultOnCreate);
        }
        if (f.FieldType != TerceroFieldType.Lookup || DataLookupConfig.TryParse(f.Options) is not { } cfg) { return null; }

        if (f.DefaultOnCreate == TerceroFieldDefaults.First)
        {
            // El mismo orden que ve el usuario en la lista desplegable (alfabetico por la columna mostrada).
            var page = await _lookup.SearchForFieldAsync(cfg, null, pageSize: 1, cancellationToken: cancellationToken);
            return page.Rows.Count > 0 ? page.Rows[0].RowId.ToString() : null;
        }
        // Valor fijo: la fila tiene que seguir existiendo en la tabla.
        if (!Guid.TryParse(f.DefaultOnCreate, out var rowId)) { return null; }
        var viva = await _db.DataContainerRows.AsNoTracking()
            .AnyAsync(r => r.Id == rowId && r.ContainerId == cfg.TableId, cancellationToken);
        return viva ? rowId.ToString() : null;
    }
}
