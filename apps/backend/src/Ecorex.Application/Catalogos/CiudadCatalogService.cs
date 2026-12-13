using Ecorex.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Catalogos;

/// <summary>
/// Implementacion de ICiudadCatalogService sobre el catalogo GLOBAL de ciudades. La entidad Ciudad
/// no es tenant-scoped, asi que no lleva filtro de tenant: el mismo listado sirve a todos.
/// Todo es LECTURA: cada consulta usa un contexto EFIMERO propio (ADR-0138), porque varios campos Geografia
/// del mismo formulario (y sus re-render) consultan a la vez; sobre el contexto scoped del circuito eso
/// reventaba con "A second operation was started on this context instance" y tumbaba el circuito.
/// </summary>
public sealed class CiudadCatalogService : ICiudadCatalogService
{
    private readonly IApplicationDbContext _db;
    private readonly IApplicationDbContextFactory? _dbFactory;

    // El Directorio (listado, busqueda, departamentos y municipios) sigue siendo solo Colombia: las ciudades de
    // otros paises (ADR-0243) solo las pide el campo Geografia por ListCiudadesPorPaisAsync.
    private const string Colombia = GeoPaises.Colombia;

    public CiudadCatalogService(IApplicationDbContext db, IApplicationDbContextFactory? dbFactory = null)
    {
        _db = db;
        _dbFactory = dbFactory;
    }

    public async Task<IReadOnlyList<CiudadDto>> ListAsync(CancellationToken cancellationToken = default)
    {
        await using var lease = _dbFactory?.Create();
        var db = lease ?? _db;
        return await db.Ciudades
            .AsNoTracking()
            .Where(c => c.Pais == Colombia)
            .OrderBy(c => c.Nombre)
            .Select(c => new CiudadDto(c.Id, c.Nombre, c.Departamento, c.CodigoDane))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<CiudadDto>> SearchAsync(string? term, int take = 30, CancellationToken cancellationToken = default)
    {
        if (take <= 0) { take = 30; }
        await using var lease = _dbFactory?.Create();
        var db = lease ?? _db;
        var q = db.Ciudades.AsNoTracking().Where(c => c.Pais == Colombia);
        if (!string.IsNullOrWhiteSpace(term))
        {
            // Provider-neutral case-insensitive (mismo patron que TerceroService): ToLower().Contains
            // se traduce a SQL en Postgres y SQL Server sin depender de operadores especificos.
            var t = term.Trim().ToLower();
            q = q.Where(c => c.Nombre.ToLower().Contains(t)
                             || (c.Departamento != null && c.Departamento.ToLower().Contains(t)));
        }

        return await q
            .OrderBy(c => c.Nombre)
            .Take(take)
            .Select(c => new CiudadDto(c.Id, c.Nombre, c.Departamento, c.CodigoDane))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> ListDepartamentosAsync(CancellationToken cancellationToken = default)
    {
        await using var lease = _dbFactory?.Create();
        var db = lease ?? _db;
        return await db.Ciudades.AsNoTracking()
            .Where(c => c.Pais == Colombia && c.Departamento != null && c.Departamento != "")
            .Select(c => c.Departamento!)
            .Distinct()
            .OrderBy(d => d)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> ListMunicipiosAsync(string departamento, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(departamento)) { return Array.Empty<string>(); }
        var dep = departamento.Trim();
        await using var lease = _dbFactory?.Create();
        var db = lease ?? _db;
        return await db.Ciudades.AsNoTracking()
            .Where(c => c.Pais == Colombia && c.Departamento == dep)
            .OrderBy(c => c.Nombre)
            .Select(c => c.Nombre)
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<string>> ListCiudadesPorPaisAsync(string pais, string? term = null, int take = 500, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(pais)) { return Array.Empty<string>(); }
        if (take <= 0) { take = 500; }
        var p = pais.Trim().ToLower();
        await using var lease = _dbFactory?.Create();
        var db = lease ?? _db;
        var q = db.Ciudades.AsNoTracking().Where(c => c.Pais.ToLower() == p);
        if (!string.IsNullOrWhiteSpace(term))
        {
            var t = term.Trim().ToLower();
            q = q.Where(c => c.Nombre.ToLower().Contains(t));
        }

        return await q
            .Select(c => c.Nombre)
            .Distinct()
            .OrderBy(n => n)
            .Take(take)
            .ToListAsync(cancellationToken);
    }
}
