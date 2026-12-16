using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Pronosticos;

/// <summary>El informe de compra (ADR-0248): junta lo que ya se calculo. No guarda nada.</summary>
public sealed partial class PronosticoService
{
    public async Task<InformeDatos?> InformeAsync(Guid modeloId, CancellationToken ct = default)
    {
        if (await db.PronosticoModelos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == modeloId, ct) is not { CorridaVigenteId: { } corrida, ExistenciaId: not null } m || !PronosticoTipos.Inventario(m.Tipo)) { return null; }
        var zona = await ZonaAsync(db, m.TenantId, ct);
        var hoy = Hoy(reloj, zona);
        var filas = (await FilasAsync(db, existencias, m, corrida, hoy, ct)).Filas;
        if (filas.Count == 0) { return null; }
        var o = PronosticoOpciones.De(m.Tipo, m.OpcionesJson);
        var empresa = await db.Tenants.AsNoTracking().Where(t => t.Id == m.TenantId).Select(t => t.Name).FirstOrDefaultAsync(ct);
        var extra = await db.PronosticoResultados.AsNoTracking().Where(r => r.CorridaId == corrida).Select(r => new { r.Articulo, r.MetodosJson, r.CiegasJson }).ToDictionaryAsync(r => r.Articulo, ct);
        // El nombre del catalogo, cuando el articulo es un codigo.
        var nombres = (await db.Items.AsNoTracking().Where(i => i.IsActive && i.Sku != null).Select(i => new { i.Sku, i.Name }).ToListAsync(ct))
            .GroupBy(i => i.Sku!.Trim(), StringComparer.OrdinalIgnoreCase).ToDictionary(g => g.Key, g => g.First().Name, StringComparer.OrdinalIgnoreCase);

        var l = new InformeArticulo[filas.Count];
        await Parallel.ForAsync(0, filas.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 4), CancellationToken = ct }, (i, _) =>
        {
            var f = filas[i];
            var x = extra[f.Articulo];
            var notas = (PronosticoJson.Leer<List<PronosticoMetodoNota>>(x.MetodosJson) ?? []).Where(n => n.Sirve).ToList();
            var (u12, antes) = (f.Serie.TakeLast(12).Sum(), f.Serie.Length >= 24 ? f.Serie[^24..^12].Sum() : 0);
            l[i] = new(f.Articulo, nombres.GetValueOrDefault(f.Articulo.Trim(), f.Articulo), f.Proveedor, f.Costo, f.Importancia, f.Serie[^Math.Min(f.Serie.Length, Math.Max(24, m.Oculto))..],
                Previstos(f, notas, PronosticoJson.Leer<double[]>(x.CiegasJson), m.Anios, m.Oculto, i < InformeCompra.TopeDetalle),
                (notas.FirstOrDefault(n => n.Id == PronosticoMezcla.Id) ?? notas.OrderBy(n => n.Error ?? double.MaxValue).FirstOrDefault())?.Id,
                f.Existencias, f.EnCamino ?? 0, f.Camino, f.Lotes, f.Entrega, f.Empaque, f.Minimo, f.Compra?.ContraPedido ?? false, f.Quieto, f.Viejo, f.Ultimos12, antes > 0 ? (u12 / antes - 1) * 100 : null, f.UltimaVenta,
                f.Envio?.Cantidad, f.Envio is { } en ? DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(en.EnviadoAt, zona).DateTime) : null, f.Compra?.Sugerida, f.Aviso);
            return ValueTask.CompletedTask;
        });

        var orden = PronosticoMetodos.Todos.Select(x => x.Id).Prepend(PronosticoMezcla.Id).Append(PronosticoPropio.Id);
        var usados = l.SelectMany(a => a.Metodos.Select(x => x.Id)).ToHashSet();
        var metodos = orden.Where(usados.Contains).Select(id => PronosticoMetodos.De(id)!).Select(x => new InformeMetodo(x.Id, x.Corto, x.Explica)).ToList();
        var farmacia = m.Tipo == Domain.Entities.PronosticoTipo.Medicamentos;
        return new(empresa ?? "", m.Nombre, hoy, filas[0].PrimerMes, o.CadaDias, m.SobraDias, m.Oculto,
            new Dictionary<string, string> { ["A"] = farmacia ? "Vital" : "A", ["B"] = farmacia ? "Esencial" : "B", ["C"] = farmacia ? "No esencial" : "C" },
            new Dictionary<string, int> { ["A"] = m.NivelA, ["B"] = m.NivelB, ["C"] = m.NivelC }, o.CorteA, o.CorteB, o.ContraPedido, farmacia, metodos, l);
    }

    /// <summary>Lo que dijo el metodo que se usa y, si se pide el detalle, los que menos se equivocaron.</summary>
    private static List<InformePrevisto> Previstos(PronosticoFila f, List<PronosticoMetodoNota> notas, double[]? ciegas, int anios, int oculto, bool detalle)
    {
        if (f.Pronostico.Length == 0 || f.Metodo is null) { return []; }
        double? Mes(double? error) => PronosticoInventario.ErrorMensual(error, f.Serie, oculto);
        List<InformePrevisto> l = [new(f.Metodo, f.Pronostico, ciegas, f.Error, Mes(f.Error))];
        if (!detalle) { return l; }
        var todo = f.Serie[Math.Max(0, f.Serie.Length - anios * 12)..];
        var corte = f.Serie.Length - oculto;
        var entreno = corte > 0 ? PronosticoCalculo.Entreno(f.Serie[..corte], anios) : null;
        // La mezcla va primero: es a la que se vuelve.
        foreach (var n in notas.Where(n => n.Id != f.Metodo).OrderBy(n => n.Id == PronosticoMezcla.Id ? 0 : 1).ThenBy(n => n.Error ?? double.MaxValue))
        {
            if (l.Count == InformeCompra.TopeMetodos) { break; }
            var de = (n.De ?? [n.Id]).Select(PronosticoMetodos.De).ToList();
            if (de.Count == 0 || de.Contains(null)) { continue; } // el modelo propio no se puede repetir aqui
            if (Promedio(todo, PronosticoCalculo.Horizonte) is not { } p) { continue; }
            // La mezcla de hoy se escogio viendo todos los meses: repetirla a ciegas seria hacer trampa.
            l.Add(new(n.Id, p, entreno is null || n.De is not null ? null : Promedio(entreno, oculto), n.Error, Mes(n.Error)));

            double[]? Promedio(double[] y, int h)
            {
                var ps = de.ConvertAll(x => PronosticoCalculo.Intentar(x!, y, h).P);
                return ps.Contains(null) ? null : [.. Enumerable.Range(0, h).Select(j => Math.Round(ps.Average(x => x![j]), 3))];
            }
        }
        return l;
    }
}
