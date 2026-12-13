using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ecorex.Application.Historicos;

/// <summary>
/// Lee el archivo de una carga y lo guarda por partes (ADR-0232). Primero lo REVISA entero sin guardar nada (cuantos
/// registros, de que anios, cuales no se entienden) y, cuando una persona confirma, lo CARGA. El avance se escribe en la
/// misma transaccion que los datos de la parte: si el servidor se apaga, se retoma justo donde iba.
/// </summary>
public sealed class HistoricoCargador(IApplicationDbContext db, IHistoricoStore store, TimeProvider reloj, ILogger<HistoricoCargador> log) : IHistoricoCargador
{
    private const int Reintentos = 3;
    private const int MuestraIdentificador = 200_000;

    public async Task<IReadOnlyList<(Guid TenantId, Guid CargaId)>> PendientesAsync(CancellationToken ct = default)
        => (await db.HistoricoCargas.IgnoreQueryFilters().AsNoTracking()
            .Where(c => c.Equipo == Environment.MachineName && (c.Estado == HistoricoCargaEstado.Revisando || c.Estado == HistoricoCargaEstado.EnCola))
            .OrderBy(c => c.CreatedAt).Select(c => new { c.TenantId, c.Id }).ToListAsync(ct))
            .Select(c => (c.TenantId, c.Id)).ToList();

    public async Task RecuperarAsync(bool arranque, CancellationToken ct = default)
    {
        var ahora = reloj.GetUtcNow();
        var todas = db.HistoricoCargas.IgnoreQueryFilters();
        if (arranque)
        {
            await todas.Where(c => c.Equipo == Environment.MachineName && c.Estado == HistoricoCargaEstado.Cargando)
                .ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, HistoricoCargaEstado.EnCola), ct);
        }
        var callada = ahora.AddMinutes(-15);
        await todas.Where(c => c.Equipo != Environment.MachineName && c.LatidoAt < callada
                && (c.Estado == HistoricoCargaEstado.Revisando || c.Estado == HistoricoCargaEstado.EnCola || c.Estado == HistoricoCargaEstado.Cargando))
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, HistoricoCargaEstado.Fallida).SetProperty(c => c.TerminadaAt, ahora)
                .SetProperty(c => c.Detalle, "El servidor se reinici\u00f3 a mitad de la carga. Vuelve a subir el archivo: lo que ya entr\u00f3 no se duplica."), ct);
        var vieja = ahora.AddDays(-2);
        await todas.Where(c => c.Estado == HistoricoCargaEstado.Revisada && c.CreatedAt < vieja)
            .ExecuteUpdateAsync(s => s.SetProperty(c => c.Estado, HistoricoCargaEstado.Cancelada).SetProperty(c => c.TerminadaAt, ahora), ct);
        HistoricoArchivos.LimpiarViejos(TimeSpan.FromDays(3));
    }

    public async Task ProcesarAsync(Guid cargaId, CancellationToken ct = default)
    {
        var c = await db.HistoricoCargas.AsNoTracking().FirstOrDefaultAsync(x => x.Id == cargaId, ct);
        if (c is null) { return; }
        try
        {
            if (!File.Exists(c.Ruta)) { throw new HistoricoException("El archivo ya no est\u00e1 en el servidor. Vuelve a subirlo."); }
            if (c.Estado == HistoricoCargaEstado.Revisando) { await RevisarAsync(c, ct); }
            else if (c.Estado == HistoricoCargaEstado.EnCola) { await CargarAsync(c, ct); }
        }
        catch (Exception ex) when (!ct.IsCancellationRequested)
        {
            log.LogError(ex, "Fallo la carga {CargaId} del Historico {ContainerId}.", c.Id, c.ContainerId);
            var detalle = ex is HistoricoException ? ex.Message : $"La carga se detuvo por un error: {ex.Message}";
            if (detalle.Length > 1000) { detalle = detalle[..1000]; }
            var ahora = reloj.GetUtcNow();
            await db.HistoricoCargas.Where(x => x.Id == c.Id && (x.Estado == HistoricoCargaEstado.Revisando || x.Estado == HistoricoCargaEstado.EnCola || x.Estado == HistoricoCargaEstado.Cargando))
                .ExecuteUpdateAsync(s => s.SetProperty(x => x.Estado, HistoricoCargaEstado.Fallida).SetProperty(x => x.Detalle, detalle).SetProperty(x => x.TerminadaAt, ahora), CancellationToken.None);
            await ActualizarTotalesAsync(c.ContainerId, CancellationToken.None);
        }
    }

    // ---- Revision ----

    private async Task RevisarAsync(HistoricoCarga c, CancellationToken ct)
    {
        var mapeo = HistoricoMapeo.FromJson(c.MapeoJson);
        var rev = new HistoricoRevision();
        var vistos = new Dictionary<Guid, int>();
        using (var archivo = new HistoricoArchivo(c.Ruta!, mapeo.Separador))
        {
            var interprete = new HistoricoInterprete(mapeo, archivo.Encabezados);
            while (archivo.Siguiente(out var linea))
            {
                var f = interprete.Leer(linea, out var motivo);
                if (f is null)
                {
                    rev.Rechazados++;
                    if (rev.Ejemplos.Count < 20) { rev.Ejemplos.Add(new HistoricoRechazo(rev.Total + 1, motivo!)); }
                }
                else if (Fuera(c, f)) { rev.Fuera++; }
                else
                {
                    rev.Buenos++;
                    rev.PorAnio[f.Fecha.Year] = rev.PorAnio.GetValueOrDefault(f.Fecha.Year) + 1;
                    if (rev.Desde is null || f.Fecha < rev.Desde) { rev.Desde = f.Fecha; }
                    if (rev.Hasta is null || f.Fecha > rev.Hasta) { rev.Hasta = f.Fecha; }
                    if (rev.Buenos <= MuestraIdentificador)
                    {
                        var huella = HashCode.Combine(f.Fecha, f.Articulo, f.Cantidad, f.Bodega, f.Precio, f.Costo, f.Cliente, f.Proveedor);
                        var clave = new Guid(f.Clave);
                        if (!vistos.TryAdd(clave, huella) && vistos[clave] != huella) { rev.MismoDocumento++; }
                    }
                }
                if (rev.Total % 200_000 == 0 && !await LatirAsync(c.Id, rev.Total, ct)) { return; }
            }
        }

        var h = await db.HistoricoContenedores.AsNoTracking().FirstAsync(x => x.ContainerId == c.ContainerId, ct);
        if (c.Origen == HistoricoCargaOrigen.Periodo)
        {
            rev.EnPeriodo = await db.HistoricoRegistros.LongCountAsync(x => x.ContainerId == c.ContainerId && x.Fecha >= c.Desde && x.Fecha <= c.Hasta, ct);
        }
        else if (h.Registros + rev.Buenos > h.Tope && !await ContarLosQueYaEstanAsync(c, mapeo, rev, ct)) { return; }

        var json = JsonSerializer.Serialize(rev);
        var ahora = reloj.GetUtcNow();
        await db.HistoricoCargas.Where(x => x.Id == c.Id && x.Estado == HistoricoCargaEstado.Revisando).ExecuteUpdateAsync(s => s
            .SetProperty(x => x.Estado, HistoricoCargaEstado.Revisada).SetProperty(x => x.Leidos, rev.Total)
            .SetProperty(x => x.RevisionJson, json).SetProperty(x => x.LatidoAt, ahora), ct);
    }

    /// <summary>A primera vista no cabe; pero recargar lo mismo no ocupa mas. Solo entonces vale la pena contarlo.</summary>
    private async Task<bool> ContarLosQueYaEstanAsync(HistoricoCarga c, HistoricoMapeo mapeo, HistoricoRevision rev, CancellationToken ct)
    {
        using var archivo = new HistoricoArchivo(c.Ruta!, mapeo.Separador);
        var interprete = new HistoricoInterprete(mapeo, archivo.Encabezados);
        var parte = new List<HistoricoFila>(HistoricoReglas.LineasPorParte);
        var mas = true;
        while (mas)
        {
            mas = archivo.Siguiente(out var linea);
            if (mas && interprete.Leer(linea, out _) is { } f && !Fuera(c, f)) { parte.Add(f); }
            if (parte.Count < HistoricoReglas.LineasPorParte && mas) { continue; }
            rev.YaEstaban += await store.ContarExistentesAsync(c.ContainerId, parte, ct);
            parte.Clear();
            if (!await LatirAsync(c.Id, rev.Total, ct)) { return false; }
        }
        return true;
    }

    /// <summary>Senal de vida durante la revision. Falso si la cancelaron.</summary>
    private async Task<bool> LatirAsync(Guid id, long leidos, CancellationToken ct)
    {
        var ahora = reloj.GetUtcNow();
        return await db.HistoricoCargas.Where(x => x.Id == id && x.Estado == HistoricoCargaEstado.Revisando)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.Leidos, leidos).SetProperty(x => x.LatidoAt, ahora), ct) == 1;
    }

    private static bool Fuera(HistoricoCarga c, HistoricoFila f) => f.Fecha < c.Desde || f.Fecha > c.Hasta;

    // ---- Carga ----

    private async Task CargarAsync(HistoricoCarga c, CancellationToken ct)
    {
        var rev = JsonSerializer.Deserialize<HistoricoRevision>(c.RevisionJson!)!;
        var partes = (int)((rev.Total + HistoricoReglas.LineasPorParte - 1) / HistoricoReglas.LineasPorParte);
        var inicio = reloj.GetUtcNow();
        if (await db.HistoricoCargas.Where(x => x.Id == c.Id && x.Estado == HistoricoCargaEstado.EnCola).ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Estado, HistoricoCargaEstado.Cargando).SetProperty(x => x.PartesTotal, partes).SetProperty(x => x.LatidoAt, inicio), ct) == 0) { return; }

        var mapeo = HistoricoMapeo.FromJson(c.MapeoJson);
        using (var archivo = new HistoricoArchivo(c.Ruta!, mapeo.Separador))
        {
            var interprete = new HistoricoInterprete(mapeo, archivo.Encabezados);
            // Retomar: las partes que ya entraron se saltan.
            var leidos = (long)c.PartesListas * HistoricoReglas.LineasPorParte;
            for (var salto = leidos; salto > 0 && archivo.Siguiente(out _); salto--) { }

            var filas = new List<HistoricoFila>(HistoricoReglas.LineasPorParte);
            for (var parte = c.PartesListas; parte < partes; parte++)
            {
                filas.Clear();
                int lineas = 0, rechazados = 0, fuera = 0;
                while (lineas < HistoricoReglas.LineasPorParte && archivo.Siguiente(out var linea))
                {
                    lineas++;
                    var f = interprete.Leer(linea, out _);
                    if (f is null) { rechazados++; }
                    else if (Fuera(c, f)) { fuera++; }
                    else { filas.Add(f); }
                }
                leidos += lineas;
                if (!await GuardarParteAsync(c, parte, partes, leidos, rechazados, fuera, filas, ct))
                {
                    await ActualizarTotalesAsync(c.ContainerId, ct);
                    return;
                }
            }
        }
        await TerminarAsync(c, ct);
    }

    /// <summary>Guarda una parte y su avance en la misma transaccion. Falso si cancelaron la carga.</summary>
    private async Task<bool> GuardarParteAsync(HistoricoCarga c, int parte, int partes, long leidos, int rechazados, int fuera, List<HistoricoFila> filas, CancellationToken ct)
    {
        for (var intento = 1; ; intento++)
        {
            try
            {
                await using var tx = await db.BeginTransactionAsync(ct);
                var r = await store.GuardarAsync(c.ContainerId, c.Id, filas, c.Origen == HistoricoCargaOrigen.Periodo, ct);
                var ahora = reloj.GetUtcNow();
                var sigue = await db.HistoricoCargas.Where(x => x.Id == c.Id && x.Estado == HistoricoCargaEstado.Cargando).ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.PartesListas, parte + 1).SetProperty(x => x.Leidos, leidos).SetProperty(x => x.LatidoAt, ahora)
                    .SetProperty(x => x.Nuevos, x => x.Nuevos + r.Nuevos).SetProperty(x => x.Corregidos, x => x.Corregidos + r.Corregidos)
                    .SetProperty(x => x.Repetidos, x => x.Repetidos + r.Repetidos).SetProperty(x => x.Choques, x => x.Choques + r.Choques)
                    .SetProperty(x => x.Rechazados, x => x.Rechazados + rechazados).SetProperty(x => x.Fuera, x => x.Fuera + fuera), ct);
                if (sigue == 0) { await tx.RollbackAsync(ct); return false; }
                await tx.CommitAsync(ct);
                return true;
            }
            catch (Exception ex) when (!ct.IsCancellationRequested)
            {
                if (intento == Reintentos) { throw new HistoricoException($"La parte {parte + 1} de {partes} fall\u00f3 {Reintentos} veces: {ex.Message}", ex); }
                log.LogWarning(ex, "Carga {CargaId}: la parte {Parte} fallo (intento {Intento}); se repite.", c.Id, parte + 1, intento);
                await Task.Delay(TimeSpan.FromSeconds(2 * intento), ct);
            }
        }
    }

    private async Task TerminarAsync(HistoricoCarga c, CancellationToken ct)
    {
        await using (var tx = await db.BeginTransactionAsync(ct))
        {
            var eliminados = c.Origen == HistoricoCargaOrigen.Periodo ? await store.BorrarFaltantesAsync(c.ContainerId, c.Id, c.Desde!.Value, c.Hasta!.Value, ct) : 0;
            var ahora = reloj.GetUtcNow();
            if (await db.HistoricoCargas.Where(x => x.Id == c.Id && x.Estado == HistoricoCargaEstado.Cargando).ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Estado, HistoricoCargaEstado.Lista).SetProperty(x => x.TerminadaAt, ahora).SetProperty(x => x.Eliminados, (long)eliminados), ct) == 1)
            {
                await tx.CommitAsync(ct);
            }
        }
        await ActualizarTotalesAsync(c.ContainerId, ct);
        HistoricoArchivos.Borrar(c.Ruta);
    }

    private async Task ActualizarTotalesAsync(Guid containerId, CancellationToken ct)
    {
        var t = await store.TotalesAsync(containerId, ct);
        DateTimeOffset? ahora = reloj.GetUtcNow();
        await db.HistoricoContenedores.Where(h => h.ContainerId == containerId).ExecuteUpdateAsync(s => s
            .SetProperty(h => h.Registros, t.Registros).SetProperty(h => h.Desde, t.Desde).SetProperty(h => h.Hasta, t.Hasta).SetProperty(h => h.CambioAt, ahora), ct);
    }
}

/// <summary>Error que se le muestra tal cual a la persona.</summary>
public sealed class HistoricoException(string mensaje, Exception? causa = null) : Exception(mensaje, causa);
