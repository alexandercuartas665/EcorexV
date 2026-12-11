using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Historicos;

public enum HistoricoPor { Dia, Semana, Mes }

public sealed record HistoricoPunto(DateOnly Desde, decimal Cantidad);

/// <summary>Lo que se vendio en un periodo, por dia, semana o mes, sin huecos: un periodo sin ventas va en cero.</summary>
public sealed record HistoricoSerie(HistoricoPor Por, DateOnly Desde, DateOnly Hasta, IReadOnlyList<HistoricoPunto> Puntos)
{
    public decimal Total => Puntos.Sum(p => p.Cantidad);
}

/// <summary>Un mes en cero por revisar, con los meses de alrededor para poder decidir.</summary>
public sealed record HistoricoCeroDto(Guid Id, string Articulo, DateOnly Mes, decimal Sugerido, HistoricoCeroEstado Estado, IReadOnlyList<HistoricoPunto> Alrededor);

/// <summary>
/// Que mes en cero merece una pregunta. REGLA DE EJEMPLO (E11, falta que el usuario la fije): un solo mes en cero entre
/// dos meses con ventas, en un articulo que normalmente se vende; si estaba agotado, se rellena con el promedio de los dos.
/// </summary>
public static class HistoricoCeros
{
    /// <summary>Con menos historia no se sabe que es lo normal.</summary>
    public const int MesesMinimos = 12;
    /// <summary>Con mas meses en cero que esto, no vender es lo normal en ese articulo.</summary>
    public const decimal MaximoEnCero = 0.15m;

    public sealed record Cero(DateOnly Mes, decimal Sugerido);

    /// <param name="conVentas">Los meses CON ventas de un articulo, del mas viejo al mas nuevo.</param>
    public static IEnumerable<Cero> Buscar(IReadOnlyList<HistoricoPunto> conVentas)
    {
        if (conVentas.Count == 0) { yield break; }
        var meses = Entre(conVentas[0].Desde, conVentas[^1].Desde) + 1;
        if (meses < MesesMinimos || meses - conVentas.Count > meses * MaximoEnCero) { yield break; }
        for (var i = 1; i < conVentas.Count; i++)
        {
            if (Entre(conVentas[i - 1].Desde, conVentas[i].Desde) != 2) { continue; }
            yield return new Cero(conVentas[i - 1].Desde.AddMonths(1), Math.Round((conVentas[i - 1].Cantidad + conVentas[i].Cantidad) / 2, 4));
        }
    }

    private static int Entre(DateOnly a, DateOnly b) => (b.Year - a.Year) * 12 + b.Month - a.Month;
}

public interface IHistoricoResumen
{
    /// <summary>Historicos, de todos los tenants, cuyos registros cambiaron despues del ultimo resumen.</summary>
    Task<IReadOnlyList<(Guid TenantId, Guid ContainerId)>> PendientesAsync(CancellationToken ct = default);
    /// <summary>Rehace los resumenes y vuelve a buscar meses en cero sospechosos.</summary>
    Task ArmarAsync(Guid containerId, CancellationToken ct = default);

    /// <summary>Ultimos 24 meses, 12 semanas o 30 dias de los datos. Null si no hay datos.</summary>
    Task<HistoricoSerie?> SerieAsync(Guid containerId, HistoricoPor por, string? articulo, CancellationToken ct = default);
    /// <summary>Articulos del Historico, primero los que mas venden.</summary>
    Task<IReadOnlyList<string>> ArticulosAsync(Guid containerId, string? buscar, int cuantos, CancellationToken ct = default);

    /// <summary>Meses en cero, primero los de los articulos que mas venden. Con <paramref name="decididos"/>, los que ya se revisaron.</summary>
    Task<(IReadOnlyList<HistoricoCeroDto> Lista, int Total)> CerosAsync(Guid containerId, bool decididos, int cuantos, CancellationToken ct = default);
    Task<bool> DecidirAsync(Guid ceroId, HistoricoCeroEstado estado, Guid actor, CancellationToken ct = default);
}

public sealed class HistoricoResumen(IApplicationDbContext db, IHistoricoStore store, TimeProvider reloj) : IHistoricoResumen
{
    /// <summary>Una conexion trae los datos a pedazos: se espera a que pare para no rehacer los resumenes en cada uno.</summary>
    private static readonly TimeSpan Calma = TimeSpan.FromSeconds(5);

    public async Task<IReadOnlyList<(Guid TenantId, Guid ContainerId)>> PendientesAsync(CancellationToken ct = default)
    {
        var quieto = reloj.GetUtcNow() - Calma;
        return (await db.HistoricoContenedores.IgnoreQueryFilters().AsNoTracking()
            .Where(h => (h.CambioAt == null && h.Registros > 0) || (h.CambioAt < quieto && (h.ResumidoAt == null || h.ResumidoAt != h.CambioAt)))
            .Where(h => !db.HistoricoCargas.IgnoreQueryFilters().Any(c => c.ContainerId == h.ContainerId && (c.Estado == HistoricoCargaEstado.EnCola || c.Estado == HistoricoCargaEstado.Cargando)))
            .Select(h => new { h.TenantId, h.ContainerId }).ToListAsync(ct))
            .Select(h => (h.TenantId, h.ContainerId)).ToList();
    }

    public async Task ArmarAsync(Guid containerId, CancellationToken ct = default)
    {
        DateTimeOffset? ahora = reloj.GetUtcNow();
        await db.HistoricoContenedores.Where(h => h.ContainerId == containerId && h.CambioAt == null).ExecuteUpdateAsync(s => s.SetProperty(h => h.CambioAt, ahora), ct);
        var cambio = await db.HistoricoContenedores.Where(h => h.ContainerId == containerId).Select(h => h.CambioAt).FirstOrDefaultAsync(ct);
        await store.ResumirAsync(containerId, ct);
        await BuscarCerosAsync(containerId, ct);
        // Si mientras tanto entraron datos, CambioAt ya es otro: queda pendiente y se rehace.
        await db.HistoricoContenedores.Where(h => h.ContainerId == containerId).ExecuteUpdateAsync(s => s.SetProperty(h => h.ResumidoAt, cambio), ct);
    }

    private async Task BuscarCerosAsync(Guid containerId, CancellationToken ct)
    {
        var tenantId = await db.HistoricoContenedores.Where(h => h.ContainerId == containerId).Select(h => h.TenantId).FirstAsync(ct);
        var guardados = (await db.HistoricoMesesCero.Where(z => z.ContainerId == containerId).ToListAsync(ct)).ToDictionary(z => (z.Articulo, z.Mes));
        var sospechosos = new Dictionary<(string Articulo, DateOnly Mes), decimal>();
        var conVentas = new HashSet<(string, DateOnly)>();

        void Cerrar(string articulo, List<HistoricoPunto> meses)
        {
            foreach (var c in HistoricoCeros.Buscar(meses)) { sospechosos[(articulo, c.Mes)] = c.Sugerido; }
            foreach (var m in meses) { if (guardados.ContainsKey((articulo, m.Desde))) { conVentas.Add((articulo, m.Desde)); } }
        }

        var actual = "";
        var serie = new List<HistoricoPunto>();
        await foreach (var m in db.HistoricoMeses.AsNoTracking().Where(m => m.ContainerId == containerId)
            .GroupBy(m => new { m.Articulo, m.Mes }).Select(g => new { g.Key.Articulo, g.Key.Mes, Cantidad = g.Sum(x => x.Cantidad) })
            .Where(g => g.Cantidad > 0).OrderBy(g => g.Articulo).ThenBy(g => g.Mes).AsAsyncEnumerable().WithCancellation(ct))
        {
            if (m.Articulo != actual) { Cerrar(actual, serie); serie.Clear(); actual = m.Articulo; }
            serie.Add(new HistoricoPunto(m.Mes, m.Cantidad));
        }
        Cerrar(actual, serie);

        foreach (var (k, sugerido) in sospechosos)
        {
            if (guardados.TryGetValue(k, out var z)) { z.Sugerido = sugerido; }
            else { db.HistoricoMesesCero.Add(new HistoricoMesCero { TenantId = tenantId, ContainerId = containerId, Articulo = k.Articulo, Mes = k.Mes, Sugerido = sugerido }); }
        }
        // Lo que una persona decidio se conserva, salvo que ese mes ya tenga ventas: entonces dejo de ser un cero.
        foreach (var (k, z) in guardados)
        {
            if (conVentas.Contains(k) || (z.Estado == HistoricoCeroEstado.PorRevisar && !sospechosos.ContainsKey(k))) { db.HistoricoMesesCero.Remove(z); }
        }
        await db.SaveChangesAsync(ct);
    }

    // ---- Consulta ----

    public async Task<HistoricoSerie?> SerieAsync(Guid containerId, HistoricoPor por, string? articulo, CancellationToken ct = default)
    {
        var dias = db.HistoricoDias.AsNoTracking().Where(d => d.ContainerId == containerId);
        var limites = await dias.GroupBy(_ => 1).Select(g => new { Desde = g.Min(d => d.Fecha), Hasta = g.Max(d => d.Fecha) }).FirstOrDefaultAsync(ct);
        if (limites is null) { return null; }
        // Una fecha mal escrita en el futuro no debe dejar la grafica vacia.
        var manana = DateOnly.FromDateTime(reloj.GetUtcNow().UtcDateTime).AddDays(1);
        var fin = limites.Hasta > manana && limites.Desde <= manana ? manana : limites.Hasta;
        var ini = por switch
        {
            HistoricoPor.Mes => Inicio(por, fin).AddMonths(-23),
            HistoricoPor.Semana => Inicio(por, fin).AddDays(-7 * 11),
            _ => fin.AddDays(-29)
        };
        if (Inicio(por, limites.Desde) is var primero && ini < primero) { ini = primero; }

        List<HistoricoPunto> datos;
        if (articulo is null)
        {
            datos = await dias.Where(d => d.Fecha >= ini && d.Fecha <= fin).Select(d => new HistoricoPunto(d.Fecha, d.Cantidad)).ToListAsync(ct);
        }
        else if (por == HistoricoPor.Mes)
        {
            var hasta = Inicio(por, fin);
            datos = await db.HistoricoMeses.AsNoTracking().Where(m => m.ContainerId == containerId && m.Articulo == articulo && m.Mes >= ini && m.Mes <= hasta)
                .Select(m => new HistoricoPunto(m.Mes, m.Cantidad)).ToListAsync(ct);
        }
        else
        {
            // Pocas semanas de un articulo: se leen sus registros por indice, sin guardar un resumen por dia de cada uno.
            datos = await db.HistoricoRegistros.AsNoTracking().Where(r => r.ContainerId == containerId && r.Articulo == articulo && r.Fecha >= ini && r.Fecha <= fin)
                .Select(r => new HistoricoPunto(r.Fecha, r.Cantidad)).ToListAsync(ct);
        }

        var suma = datos.GroupBy(d => Inicio(por, d.Desde)).ToDictionary(g => g.Key, g => g.Sum(d => d.Cantidad));
        var puntos = new List<HistoricoPunto>();
        for (var f = ini; f <= fin; f = por switch { HistoricoPor.Mes => f.AddMonths(1), HistoricoPor.Semana => f.AddDays(7), _ => f.AddDays(1) })
        {
            puntos.Add(new HistoricoPunto(f, suma.GetValueOrDefault(f)));
        }
        return new HistoricoSerie(por, ini, fin, puntos);
    }

    /// <summary>El dia, el lunes o el primero del mes al que pertenece una fecha.</summary>
    public static DateOnly Inicio(HistoricoPor por, DateOnly f) => por switch
    {
        HistoricoPor.Mes => new DateOnly(f.Year, f.Month, 1),
        HistoricoPor.Semana => f.AddDays(-(((int)f.DayOfWeek + 6) % 7)),
        _ => f
    };

    public async Task<IReadOnlyList<string>> ArticulosAsync(Guid containerId, string? buscar, int cuantos, CancellationToken ct = default)
    {
        var q = db.HistoricoArticulos.AsNoTracking().Where(a => a.ContainerId == containerId);
        if (!string.IsNullOrWhiteSpace(buscar))
        {
            var b = buscar.Trim().ToLower();
            q = q.Where(a => a.Articulo.ToLower().Contains(b));
        }
        return await q.OrderByDescending(a => a.Valor).ThenByDescending(a => a.Cantidad).ThenBy(a => a.Articulo).Take(cuantos).Select(a => a.Articulo).ToListAsync(ct);
    }

    // ---- Meses en cero ----

    public async Task<(IReadOnlyList<HistoricoCeroDto> Lista, int Total)> CerosAsync(Guid containerId, bool decididos, int cuantos, CancellationToken ct = default)
    {
        var q = db.HistoricoMesesCero.AsNoTracking().Where(z => z.ContainerId == containerId && (z.Estado != HistoricoCeroEstado.PorRevisar) == decididos);
        var total = await q.CountAsync(ct);
        var lista = await (from z in q
                           join a in db.HistoricoArticulos on new { z.ContainerId, z.Articulo } equals new { a.ContainerId, a.Articulo } into aa
                           from a in aa.DefaultIfEmpty()
                           orderby z.DecididoAt descending, a.Valor descending, a.Cantidad descending, z.Articulo, z.Mes descending
                           select z).Take(cuantos).ToListAsync(ct);
        if (lista.Count == 0) { return ([], total); }

        var articulos = lista.Select(z => z.Articulo).Distinct().ToList();
        DateOnly min = lista.Min(z => z.Mes).AddMonths(-6), max = lista.Max(z => z.Mes).AddMonths(6);
        var meses = (await db.HistoricoMeses.AsNoTracking()
            .Where(m => m.ContainerId == containerId && articulos.Contains(m.Articulo) && m.Mes >= min && m.Mes <= max)
            .GroupBy(m => new { m.Articulo, m.Mes }).Select(g => new { g.Key.Articulo, g.Key.Mes, Cantidad = g.Sum(x => x.Cantidad) }).ToListAsync(ct))
            .ToDictionary(m => (m.Articulo, m.Mes), m => m.Cantidad);
        return (lista.Select(z => new HistoricoCeroDto(z.Id, z.Articulo, z.Mes, z.Sugerido, z.Estado,
            Enumerable.Range(-6, 13).Select(i => z.Mes.AddMonths(i)).Select(m => new HistoricoPunto(m, meses.GetValueOrDefault((z.Articulo, m)))).ToList())).ToList(), total);
    }

    public async Task<bool> DecidirAsync(Guid ceroId, HistoricoCeroEstado estado, Guid actor, CancellationToken ct = default)
    {
        var revisado = estado != HistoricoCeroEstado.PorRevisar;
        Guid? quien = revisado ? actor : null;
        DateTimeOffset? cuando = revisado ? reloj.GetUtcNow() : null;
        return await db.HistoricoMesesCero.Where(z => z.Id == ceroId)
            .ExecuteUpdateAsync(s => s.SetProperty(z => z.Estado, estado).SetProperty(z => z.DecididoPor, quien).SetProperty(z => z.DecididoAt, cuando), ct) == 1;
    }
}
