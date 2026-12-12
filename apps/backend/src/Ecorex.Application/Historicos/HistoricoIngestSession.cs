using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.DataContainers;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Historicos;

/// <summary>
/// Ingesta que mira el TIPO de la tabla destino: si es un Historico escribe en bloque (siempre agregando o corrigiendo por
/// identificador, nunca vaciando), y si no, delega en la ingesta EAV de siempre. Asi los conectores, los agentes y las
/// programaciones que ya existen alimentan un Historico sin cambiar nada (ADR-0232).
/// </summary>
internal sealed class HistoricoIngestSession(
    IApplicationDbContext db, IHistoricoStore store, IRowIngestSession normal, Guid containerId, Guid tenantId,
    IReadOnlyDictionary<Guid, string> mapping) : IRowIngestSession
{
    private readonly HistoricoMapeo _mapeo = new();
    private HistoricoContenedor? _h;
    private HistoricoCarga? _carga;
    private HistoricoInterprete? _interprete;
    private List<string> _campos = [];
    private int _nuevos, _corregidos;

    public int Inserted => _h is null ? normal.Inserted : _nuevos;
    public int Updated => _h is null ? normal.Updated : _corregidos;
    public int Deleted => _h is null ? normal.Deleted : 0;

    public async Task PrepareAsync(CancellationToken ct)
    {
        if (!await db.DataContainers.AnyAsync(c => c.Id == containerId && c.Tipo == DataContainerTipo.Historico, ct))
        {
            await normal.PrepareAsync(ct);
            return;
        }
        _h = await db.HistoricoContenedores.AsNoTracking().FirstAsync(h => h.ContainerId == containerId, ct);
        _campos = mapping.Values.Distinct().ToList();
        var papeles = JsonSerializer.Deserialize<Dictionary<string, Guid>>(_h.ColumnasJson) ?? [];
        foreach (var (papel, col) in papeles)
        {
            if (mapping.TryGetValue(col, out var campo)) { _mapeo.Columnas[papel] = [campo]; }
        }
        foreach (var (col, campo) in mapping)
        {
            if (!papeles.ContainsValue(col)) { _mapeo.Columnas[$"x:{col}"] = [campo]; }
        }
        if (_mapeo.Faltantes() is { Count: > 0 } f) { throw new HistoricoException($"La conexi\u00f3n no trae: {string.Join(", ", f)}. Sin eso no se puede alimentar el Hist\u00f3rico."); }
    }

    public async Task IngestChunkAsync(IReadOnlyList<IReadOnlyDictionary<string, string?>> rows, CancellationToken ct)
    {
        if (_h is null) { await normal.IngestChunkAsync(rows, ct); return; }
        if (rows.Count == 0) { return; }

        if (_interprete is null)
        {
            // Los numeros de una base o de una API vienen con punto; solo si la muestra dice lo contrario se usa la coma.
            string?[] Muestra(params string[] papeles) => papeles.Where(_mapeo.Columnas.ContainsKey)
                .SelectMany(p => rows.Take(2000).Select(r => r.GetValueOrDefault(_mapeo.Columnas[p][0]))).ToArray();
            _mapeo.ComaDecimal = HistoricoInterprete.DetectarComaDecimal(Muestra("cantidad", "precio", "costo"), sinPistas: false);
            _mapeo.MesPrimero = HistoricoInterprete.DetectarMesPrimero(Muestra("fecha"));
            _interprete = new HistoricoInterprete(_mapeo, _campos);
        }

        foreach (var parte in rows.Chunk(HistoricoReglas.LineasPorParte))
        {
            var filas = new List<HistoricoFila>(parte.Length);
            string? motivo = null;
            foreach (var r in parte)
            {
                var v = _campos.Select(k => r.GetValueOrDefault(k)).ToArray();
                if (_interprete.Leer(v, out var m) is { } f) { filas.Add(f); }
                else { motivo ??= m; }
            }

            await using var tx = db.HasActiveTransaction ? null : await db.BeginTransactionAsync(ct);
            if (_carga is null)
            {
                _carga = new HistoricoCarga { TenantId = tenantId, ContainerId = containerId, Origen = HistoricoCargaOrigen.Conexion, Estado = HistoricoCargaEstado.Lista, Nombre = "Conexi\u00f3n" };
                db.HistoricoCargas.Add(_carga);
            }
            var res = await store.GuardarAsync(containerId, _carga.Id, filas, false, ct);
            var caben = await db.HistoricoContenedores.Where(h => h.ContainerId == containerId && h.Registros + res.Nuevos <= h.Tope)
                .ExecuteUpdateAsync(s => s.SetProperty(h => h.Registros, h => h.Registros + res.Nuevos), ct);
            // Al no confirmar la transaccion, esta parte no entra; y se dice: nada se corta en silencio.
            if (caben == 0) { throw new HistoricoException($"El Hist\u00f3rico lleg\u00f3 a su tope de {_h.Tope:N0} registros. Esta parte no se carg\u00f3."); }
            if (res.Nuevos + res.Corregidos > 0)
            {
                // Los resumenes ya no cuadran: el worker los rehace cuando la conexion deje de traer datos.
                DateTimeOffset? ahora = DateTimeOffset.UtcNow;
                await db.HistoricoContenedores.Where(h => h.ContainerId == containerId).ExecuteUpdateAsync(s => s.SetProperty(h => h.CambioAt, ahora), ct);
            }
            if (filas.Count > 0)
            {
                DateOnly min = filas.Min(f => f.Fecha), max = filas.Max(f => f.Fecha);
                await db.HistoricoContenedores.Where(h => h.ContainerId == containerId && (h.Desde == null || h.Desde > min)).ExecuteUpdateAsync(s => s.SetProperty(h => h.Desde, min), ct);
                await db.HistoricoContenedores.Where(h => h.ContainerId == containerId && (h.Hasta == null || h.Hasta < max)).ExecuteUpdateAsync(s => s.SetProperty(h => h.Hasta, max), ct);
            }
            _carga.Leidos += parte.Length;
            _carga.Nuevos += res.Nuevos;
            _carga.Corregidos += res.Corregidos;
            _carga.Repetidos += res.Repetidos;
            _carga.Choques += res.Choques;
            _carga.Rechazados += parte.Length - filas.Count;
            _carga.Detalle ??= motivo;
            _carga.TerminadaAt = DateTimeOffset.UtcNow;
            await db.SaveChangesAsync(ct);
            if (tx is not null) { await tx.CommitAsync(ct); }
            _nuevos += res.Nuevos;
            _corregidos += res.Corregidos;
        }
    }
}
