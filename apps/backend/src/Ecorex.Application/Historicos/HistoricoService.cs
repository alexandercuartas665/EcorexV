using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Historicos;

/// <summary>Archivos temporales de las cargas: viven en el disco de ESTE servidor hasta que la carga termina.</summary>
public static class HistoricoArchivos
{
    public static string Carpeta { get; } = Path.Combine(Path.GetTempPath(), "ecorex-historicos");

    public static string NuevaRuta()
    {
        Directory.CreateDirectory(Carpeta);
        return Path.Combine(Carpeta, $"{Guid.NewGuid():N}.csv");
    }

    public static void Borrar(string? ruta)
    {
        if (string.IsNullOrEmpty(ruta)) { return; }
        try { File.Delete(ruta); }
        catch (IOException) { /* lo esta leyendo la carga que se cancela: lo borra la limpieza */ }
        catch (UnauthorizedAccessException) { }
    }

    /// <summary>Borra lo que lleva dias sin tocarse (subidas abandonadas a mitad).</summary>
    public static void LimpiarViejos(TimeSpan edad)
    {
        if (!Directory.Exists(Carpeta)) { return; }
        foreach (var f in Directory.EnumerateFiles(Carpeta, "*.csv"))
        {
            if (DateTime.UtcNow - File.GetLastWriteTimeUtc(f) > edad) { Borrar(f); }
        }
    }
}

public sealed class HistoricoService(IApplicationDbContext db, ITenantContext tenant, TimeProvider reloj) : IHistoricoService
{
    private static readonly HistoricoCargaEstado[] Activas = [HistoricoCargaEstado.Revisando, HistoricoCargaEstado.EnCola, HistoricoCargaEstado.Cargando];

    public Task<IReadOnlyList<HistoricoDto>> ListarAsync(CancellationToken ct = default) => LeerAsync(null, ct);

    public async Task<HistoricoDto?> ObtenerAsync(Guid containerId, CancellationToken ct = default)
        => (await LeerAsync(containerId, ct)).FirstOrDefault();

    private async Task<IReadOnlyList<HistoricoDto>> LeerAsync(Guid? soloEste, CancellationToken ct)
    {
        var filas = await db.HistoricoContenedores.AsNoTracking()
            .Where(h => soloEste == null || h.ContainerId == soloEste)
            .OrderBy(h => h.Container!.Name)
            .Select(h => new { h.ContainerId, h.Container!.ModelId, h.Container.Name, h.Registros, h.Tope, h.Desde, h.Hasta, h.CambioAt, h.ResumidoAt })
            .ToListAsync(ct);
        if (filas.Count == 0) { return []; }
        var ids = filas.Select(f => f.ContainerId).ToList();
        var activas = (await db.HistoricoCargas.AsNoTracking().Where(c => ids.Contains(c.ContainerId) && Activas.Contains(c.Estado)).ToListAsync(ct))
            .GroupBy(c => c.ContainerId).ToDictionary(g => g.Key, g => g.OrderByDescending(c => c.CreatedAt).First());
        var programas = (await db.ImportProcesses.AsNoTracking()
            .Where(p => p.IsActive && p.ScheduleKind != ImportScheduleKind.Manual && p.Connector != null && p.Connector.ContainerId != null && ids.Contains(p.Connector.ContainerId.Value))
            .Select(p => new { p.Connector!.ContainerId, p.Name }).ToListAsync(ct))
            .GroupBy(p => p.ContainerId!.Value).ToDictionary(g => g.Key, g => g.First().Name);
        var ceros = await db.HistoricoMesesCero.AsNoTracking().Where(z => ids.Contains(z.ContainerId) && z.Estado == HistoricoCeroEstado.PorRevisar)
            .GroupBy(z => z.ContainerId).Select(g => new { g.Key, N = g.Select(z => z.Articulo).Distinct().Count() }).ToDictionaryAsync(g => g.Key, g => g.N, ct);
        return filas.Select(f => new HistoricoDto(f.ContainerId, f.ModelId, f.Name, f.Registros, f.Tope, f.Desde, f.Hasta,
            programas.GetValueOrDefault(f.ContainerId), activas.TryGetValue(f.ContainerId, out var c) ? Dto(c) : null,
            f.CambioAt == f.ResumidoAt && (f.CambioAt is not null || f.Registros == 0), ceros.GetValueOrDefault(f.ContainerId))).ToList();
    }

    public async Task<IReadOnlyList<HistoricoCargaDto>> CargasAsync(Guid containerId, int cuantas = 10, CancellationToken ct = default)
        => (await db.HistoricoCargas.AsNoTracking().Where(c => c.ContainerId == containerId)
            .OrderByDescending(c => c.CreatedAt).Take(cuantas).ToListAsync(ct)).Select(Dto).ToList();

    public async Task<HistoricoCargaDto?> CargaAsync(Guid cargaId, CancellationToken ct = default)
        => await db.HistoricoCargas.AsNoTracking().FirstOrDefaultAsync(c => c.Id == cargaId, ct) is { } c ? Dto(c) : null;

    private static HistoricoCargaDto Dto(HistoricoCarga c) => new(
        c.Id, c.ContainerId, c.Origen, c.Estado, c.Nombre, c.Desde, c.Hasta, c.PartesTotal, c.PartesListas, c.Leidos, c.Nuevos, c.Corregidos,
        c.Repetidos, c.Rechazados, c.Fuera, c.Eliminados, c.Choques, c.Detalle,
        c.RevisionJson is null ? null : JsonSerializer.Deserialize<HistoricoRevision>(c.RevisionJson), c.CreatedAt, c.TerminadaAt);

    public async Task<HistoricoResultado> CrearAsync(string nombre, Guid actor, CancellationToken ct = default)
    {
        if (tenant.TenantId is not { } tenantId) { return HistoricoResultado.Mal("No hay una empresa activa."); }
        nombre = (nombre ?? "").Trim();
        if (nombre.Length == 0) { return HistoricoResultado.Mal("Escribe un nombre."); }
        if (nombre.Length > 150) { return HistoricoResultado.Mal("El nombre es demasiado largo."); }
        if (await db.DataModels.AnyAsync(m => m.Name == nombre, ct)) { return HistoricoResultado.Mal($"Ya hay un Contenedor llamado \"{nombre}\"."); }

        await using var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct);
        var modelo = new DataModel { TenantId = tenantId, Name = nombre };
        var tabla = new DataContainer { TenantId = tenantId, ModelId = modelo.Id, Name = nombre, Tipo = DataContainerTipo.Historico, CanvasX = 40, CanvasY = 40 };
        db.DataModels.Add(modelo);
        db.DataContainers.Add(tabla);
        var papeles = new Dictionary<string, Guid>();
        for (var i = 0; i < HistoricoPapeles.Todos.Count; i++)
        {
            var p = HistoricoPapeles.Todos[i];
            var col = new DataContainerColumn { TenantId = tenantId, ContainerId = tabla.Id, Name = p.Nombre, Type = p.Tipo, SortOrder = i, IsRequired = p.Obligatorio };
            db.DataContainerColumns.Add(col);
            papeles[p.Clave] = col.Id;
        }
        db.HistoricoContenedores.Add(new HistoricoContenedor { TenantId = tenantId, ContainerId = tabla.Id, ColumnasJson = JsonSerializer.Serialize(papeles), Tope = HistoricoReglas.TopePorDefecto });
        await db.SaveChangesAsync(ct);
        if (tx is not null) { await tx.CommitAsync(ct); }
        return HistoricoResultado.Bien(tabla.Id);
    }

    public async Task<HistoricoResultado> IniciarAsync(Guid containerId, string nombreArchivo, string ruta, HistoricoMapeo mapeo, DateOnly? desde, DateOnly? hasta, CancellationToken ct = default)
    {
        if (tenant.TenantId is not { } tenantId) { return HistoricoResultado.Mal("No hay una empresa activa."); }
        if (!await db.HistoricoContenedores.AnyAsync(h => h.ContainerId == containerId, ct)) { return HistoricoResultado.Mal("El Hist\u00f3rico no existe."); }
        if (mapeo.Faltantes() is { Count: > 0 } faltan) { return HistoricoResultado.Mal($"Falta decir qu\u00e9 columna trae: {string.Join(", ", faltan)}."); }
        if ((desde is null) != (hasta is null) || desde > hasta) { return HistoricoResultado.Mal("Revisa las fechas: el inicio va antes del final."); }
        if (await HayOtraAsync(containerId, null, ct)) { return HistoricoResultado.Mal(YaHayUna); }
        if (nombreArchivo.Length > 260) { nombreArchivo = nombreArchivo[..260]; }
        var c = new HistoricoCarga
        {
            TenantId = tenantId,
            ContainerId = containerId,
            Nombre = nombreArchivo,
            Ruta = ruta,
            Equipo = Environment.MachineName,
            Origen = desde is null ? HistoricoCargaOrigen.Archivo : HistoricoCargaOrigen.Periodo,
            Estado = HistoricoCargaEstado.Revisando,
            MapeoJson = mapeo.ToJson(),
            Desde = desde,
            Hasta = hasta,
            LatidoAt = reloj.GetUtcNow()
        };
        db.HistoricoCargas.Add(c);
        await db.SaveChangesAsync(ct);
        return HistoricoResultado.Bien(c.Id);
    }

    private const string YaHayUna = "Ya hay una carga en marcha en este Hist\u00f3rico. Espera a que termine.";

    private Task<bool> HayOtraAsync(Guid containerId, Guid? menos, CancellationToken ct)
        => db.HistoricoCargas.AnyAsync(c => c.ContainerId == containerId && c.Id != menos && Activas.Contains(c.Estado), ct);

    public async Task<HistoricoResultado> ConfirmarAsync(Guid cargaId, DateOnly? soloDesde, CancellationToken ct = default)
    {
        if (await CargaAsync(cargaId, ct) is not { Estado: HistoricoCargaEstado.Revisada, Revision: { } rev } c) { return HistoricoResultado.Mal("Esta carga ya no est\u00e1 por empezar."); }
        if (rev.Buenos == 0) { return HistoricoResultado.Mal("El archivo no trae ning\u00fan registro que se pueda cargar."); }
        if (c.Origen == HistoricoCargaOrigen.Periodo && rev.Rechazados > 0)
        {
            // Corregir un periodo borra lo que el archivo no trae: un registro mal escrito se perderia.
            return HistoricoResultado.Mal($"El archivo trae {rev.Rechazados:N0} registros que no se entienden. Para corregir un periodo tienen que estar todos bien.");
        }
        var h = await db.HistoricoContenedores.AsNoTracking().FirstAsync(x => x.ContainerId == c.ContainerId, ct);
        var entran = rev.Entran(soloDesde);
        if (h.Registros + entran > h.Tope) { return HistoricoResultado.Mal($"No caben {h.Registros + entran - h.Tope:N0} registros."); }
        if (await HayOtraAsync(c.ContainerId, cargaId, ct)) { return HistoricoResultado.Mal(YaHayUna); }
        return await PasarAsync(cargaId, HistoricoCargaEstado.Revisada, soloDesde ?? c.Desde, ct);
    }

    public async Task<HistoricoResultado> ReanudarAsync(Guid cargaId, CancellationToken ct = default)
    {
        if (await CargaAsync(cargaId, ct) is not { Estado: HistoricoCargaEstado.Fallida, Revision: not null } c) { return HistoricoResultado.Mal("Esta carga no se puede retomar: vuelve a subir el archivo."); }
        if (await HayOtraAsync(c.ContainerId, cargaId, ct)) { return HistoricoResultado.Mal(YaHayUna); }
        return await PasarAsync(cargaId, HistoricoCargaEstado.Fallida, c.Desde, ct);
    }

    private async Task<HistoricoResultado> PasarAsync(Guid cargaId, HistoricoCargaEstado de, DateOnly? desde, CancellationToken ct)
    {
        var ruta = await db.HistoricoCargas.Where(x => x.Id == cargaId && x.Equipo == Environment.MachineName).Select(x => x.Ruta).FirstOrDefaultAsync(ct);
        if (ruta is null || !File.Exists(ruta)) { return HistoricoResultado.Mal("El archivo ya no est\u00e1 en el servidor. Vuelve a subirlo."); }
        var ahora = reloj.GetUtcNow();
        var n = await db.HistoricoCargas.Where(x => x.Id == cargaId && x.Estado == de).ExecuteUpdateAsync(s => s
            .SetProperty(x => x.Estado, HistoricoCargaEstado.EnCola).SetProperty(x => x.Desde, desde)
            .SetProperty(x => x.Detalle, (string?)null).SetProperty(x => x.TerminadaAt, (DateTimeOffset?)null).SetProperty(x => x.LatidoAt, ahora), ct);
        return n == 1 ? HistoricoResultado.Bien(cargaId) : HistoricoResultado.Mal("Esta carga ya cambi\u00f3. Mira su estado.");
    }

    public async Task<HistoricoResultado> CancelarAsync(Guid cargaId, CancellationToken ct = default)
    {
        var ahora = reloj.GetUtcNow();
        var n = await db.HistoricoCargas
            .Where(x => x.Id == cargaId && (Activas.Contains(x.Estado) || x.Estado == HistoricoCargaEstado.Revisada))
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Estado, HistoricoCargaEstado.Cancelada).SetProperty(x => x.TerminadaAt, ahora), ct);
        if (n == 0) { return HistoricoResultado.Mal("Esta carga ya termin\u00f3."); }
        // Las partes ya guardadas se quedan: volver a cargar no duplica. Si el cargador esta en marcha, el ajusta los totales.
        HistoricoArchivos.Borrar(await db.HistoricoCargas.Where(x => x.Id == cargaId).Select(x => x.Ruta).FirstOrDefaultAsync(ct));
        return HistoricoResultado.Bien(cargaId);
    }
}
