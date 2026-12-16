using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Pronosticos;

/// <summary>Del pronostico a la compra: importancia, aprobacion y libro de resultados (ADR-0236).</summary>
public sealed partial class PronosticoService
{
    /// <summary>El origen con el que las compras llegan a Requerimientos y Compras.</summary>
    public const string Origen = "Reabastecimiento";
    /// <summary>Cuantas compras aprobadas se muestran en el libro.</summary>
    private const int TopeEnvios = 100;
    private const int TopeCalor = 10;

    public async Task<PronosticoRespuesta> ImportanciaAsync(Guid modeloId, int nivelA, int nivelB, int nivelC, IReadOnlyDictionary<string, string?> importancias, string? contraPedido = null, (int A, int B)? cortes = null, CancellationToken ct = default)
    {
        if (new[] { nivelA, nivelB, nivelC }.Any(n => !PronosticoInventario.Niveles.ContainsKey(n))) { return PronosticoRespuesta.Mal($"Elige uno de estos porcentajes: {string.Join(", ", PronosticoInventario.Niveles.Keys)}."); }
        if (importancias.Values.Any(v => v is not (null or "A" or "B" or "C"))) { return PronosticoRespuesta.Mal("La importancia es A, B o C."); }
        if (await db.PronosticoModelos.FirstOrDefaultAsync(x => x.Id == modeloId, ct) is not { } m) { return PronosticoRespuesta.Mal("Ese modelo ya no existe."); }
        if (contraPedido is not null || cortes is not null)
        {
            var o = PronosticoOpciones.De(m.Tipo, m.OpcionesJson);
            o = o with { ContraPedido = contraPedido ?? o.ContraPedido, CorteA = cortes?.A ?? o.CorteA, CorteB = cortes?.B ?? o.CorteB };
            if (o.Validar(m.Tipo) is { } malo) { return PronosticoRespuesta.Mal(malo); }
            m.OpcionesJson = o.Json();
        }
        (m.NivelA, m.NivelB, m.NivelC) = (nivelA, nivelB, nivelC);
        var articulos = importancias.Keys.ToList();
        var hay = await db.PronosticoArticulos.Where(x => x.ModeloId == modeloId && articulos.Contains(x.Articulo)).ToDictionaryAsync(x => x.Articulo, ct);
        var existen = await db.PronosticoResultados.Where(r => r.CorridaId == m.CorridaVigenteId && articulos.Contains(r.Articulo)).Select(r => r.Articulo).ToListAsync(ct);
        foreach (var articulo in existen)
        {
            Poner(hay.GetValueOrDefault(articulo), modeloId, articulo, x => x.Importancia = importancias[articulo]);
        }
        await db.SaveChangesAsync(ct);
        await RecontarAsync(modeloId, ct);
        return PronosticoRespuesta.Bien(modeloId);
    }

    public async Task<PronosticoRespuesta> CorregirAsync(Guid modeloId, string articulo, PronosticoArticuloEdit e, CancellationToken ct = default)
    {
        var proveedor = string.IsNullOrWhiteSpace(e.Proveedor) ? null : e.Proveedor.Trim();
        if (e.Entrega is < 1 or > 365) { return PronosticoRespuesta.Mal("Los d\u00edas de entrega van de 1 a 365."); }
        if (e.Costo is <= 0 or > 1_000_000_000_000m) { return PronosticoRespuesta.Mal("Ese costo no es v\u00e1lido."); }
        if (proveedor is { Length: > 160 }) { return PronosticoRespuesta.Mal("El nombre del proveedor es muy largo."); }
        if (e.Meta is < 0 or > 1_000_000_000_000m) { return PronosticoRespuesta.Mal("Ese valor no es v\u00e1lido."); }
        if (e.Empaque is <= 0 or > 1_000_000m) { return PronosticoRespuesta.Mal("Las unidades del empaque van de 1 en adelante."); }
        if (e.Minimo is <= 0 or > 1_000_000m) { return PronosticoRespuesta.Mal("El pedido m\u00ednimo va de 1 en adelante."); }
        if (!await db.PronosticoModelos.AnyAsync(m => m.Id == modeloId && db.PronosticoResultados.Any(r => r.CorridaId == m.CorridaVigenteId && r.Articulo == articulo), ct)) { return PronosticoRespuesta.Mal("Ese art\u00edculo todav\u00eda no se ha calculado."); }
        Poner(await db.PronosticoArticulos.FirstOrDefaultAsync(x => x.ModeloId == modeloId && x.Articulo == articulo, ct), modeloId, articulo, x => (x.DiasEntrega, x.Costo, x.Proveedor, x.Meta, x.Empaque, x.ContraPedido, x.Minimo) = (e.Entrega, e.Costo, proveedor, e.Meta, e.Empaque, e.ContraPedido, e.Minimo));
        await db.SaveChangesAsync(ct);
        await RecontarAsync(modeloId, ct);
        return PronosticoRespuesta.Bien(modeloId);
    }

    public async Task<PronosticoRespuesta> ComoSeCompraAsync(Guid modeloId, string articulo, bool contraPedido, CancellationToken ct = default)
    {
        if (!await db.PronosticoModelos.AnyAsync(m => m.Id == modeloId && db.PronosticoResultados.Any(r => r.CorridaId == m.CorridaVigenteId && r.Articulo == articulo), ct)) { return PronosticoRespuesta.Mal("Ese art\u00edculo todav\u00eda no se ha calculado."); }
        Poner(await db.PronosticoArticulos.FirstOrDefaultAsync(x => x.ModeloId == modeloId && x.Articulo == articulo, ct), modeloId, articulo, x => x.ContraPedido = contraPedido);
        await db.SaveChangesAsync(ct);
        await RecontarAsync(modeloId, ct);
        return PronosticoRespuesta.Bien(modeloId);
    }

    /// <summary>Lo escrito a mano cambia los colores: la tarjeta del modelo vuelve a contar cuantos piden atencion.</summary>
    private async Task RecontarAsync(Guid modeloId, CancellationToken ct)
    {
        if (await db.PronosticoModelos.AsNoTracking().FirstOrDefaultAsync(m => m.Id == modeloId, ct) is not { CorridaVigenteId: { } vigente } m) { return; }
        var corrida = db.PronosticoCorridas.Where(c => c.Id == vigente);
        if (PronosticoJson.Leer<PronosticoResumen>(await corrida.Select(c => c.ResumenJson).FirstOrDefaultAsync(ct)) is not { } r) { return; }
        var atencion = (await FilasAsync(db, existencias, m, vigente, Hoy(reloj, await ZonaAsync(db, m.TenantId, ct)), ct)).Filas.Count(f => f.Estado.Atencion);
        if (atencion == r.Atencion) { return; }
        var json = PronosticoJson.De(r with { Atencion = atencion });
        await corrida.ExecuteUpdateAsync(s => s.SetProperty(c => c.ResumenJson, json), ct);
    }

    /// <summary>Cambia lo corregido de un articulo. Si ya no queda nada corregido, la fila se quita.</summary>
    private void Poner(PronosticoArticulo? x, Guid modeloId, string articulo, Action<PronosticoArticulo> cambio)
    {
        var nuevo = x is null;
        x ??= new PronosticoArticulo { TenantId = Tenant(), ModeloId = modeloId, Articulo = articulo };
        cambio(x);
        var vacio = x is { Importancia: null, DiasEntrega: null, Costo: null, Proveedor: null, Meta: null, Empaque: null, ContraPedido: null, Minimo: null };
        if (nuevo && !vacio) { db.PronosticoArticulos.Add(x); }
        else if (!nuevo && vacio) { db.PronosticoArticulos.Remove(x); }
    }

    // ---- A Compras ----

    public async Task<PronosticoRespuesta> AprobarAsync(Guid modeloId, IReadOnlyList<PronosticoCompra> compras, DateOnly? para, Guid? quien, CancellationToken ct = default)
    {
        var van = compras.Where(c => c.Cantidad > 0).ToList();
        if (van.Count == 0) { return PronosticoRespuesta.Mal("Elige por lo menos un art\u00edculo con cantidad."); }
        if (van.Any(c => c.Cantidad > 1_000_000_000m)) { return PronosticoRespuesta.Mal("Una de las cantidades es demasiado grande."); }
        if (van.GroupBy(c => c.Articulo).Any(g => g.Count() > 1)) { return PronosticoRespuesta.Mal("Hay un art\u00edculo repetido."); }

        await using var tx = await db.BeginTransactionAsync(ct);
        // Dos personas aprobando a la vez pasan de una en una: la segunda ya ve lo que mando la primera.
        if (await db.PronosticoModelos.Where(m => m.Id == modeloId).ExecuteUpdateAsync(s => s.SetProperty(m => m.NivelA, m => m.NivelA), ct) == 0) { return PronosticoRespuesta.Mal("Ese modelo ya no existe."); }
        var m = await db.PronosticoModelos.AsNoTracking().FirstAsync(x => x.Id == modeloId, ct);
        if (m.CorridaVigenteId is not { } corrida) { return PronosticoRespuesta.Mal("Este modelo todav\u00eda no se ha calculado."); }
        var zona = await ZonaAsync(db, m.TenantId, ct);
        var hoy = Hoy(reloj, zona);
        if (para < hoy) { return PronosticoRespuesta.Mal("La fecha en que se necesita ya pas\u00f3."); }
        var filas = (await FilasAsync(db, existencias, m, corrida, hoy, ct)).Filas.ToDictionary(f => f.Articulo);
        foreach (var c in van)
        {
            if (filas.GetValueOrDefault(c.Articulo) is not { } f) { return PronosticoRespuesta.Mal($"{c.Articulo} ya no est\u00e1 en este modelo."); }
            if (f.Envio is { } ya) { return PronosticoRespuesta.Mal($"{c.Articulo} ya se envi\u00f3 a Compras el {TimeZoneInfo.ConvertTime(ya.EnviadoAt, zona).ToString("d 'de' MMMM", System.Globalization.CultureInfo.GetCultureInfo("es-CO"))}. Qu\u00edtalo de la lista."); }
        }

        var origen = await db.RequerimientoOrigenes.Where(o => o.Nombre == Origen).OrderByDescending(o => o.Activo).FirstOrDefaultAsync(ct);
        if (origen is null) { db.RequerimientoOrigenes.Add(origen = new RequerimientoOrigen { TenantId = Tenant(), Nombre = Origen, Area = "Inventario" }); }
        var persona = quien is null ? null : await db.TenantUsers.AsNoTracking().Where(u => u.PlatformUserId == quien).Select(u => new { u.Id, Nombre = u.PlatformUser!.DisplayName ?? u.Email }).FirstOrDefaultAsync(ct);
        var articulos = van.ConvertAll(c => c.Articulo.Trim());
        var items = await db.Items.AsNoTracking().Where(i => i.IsActive && ((i.Sku != null && articulos.Contains(i.Sku)) || articulos.Contains(i.Name))).Select(i => new { i.Id, i.Sku, i.Name }).ToListAsync(ct);
        var ahora = reloj.GetUtcNow();
        foreach (var c in van)
        {
            var f = filas[c.Articulo];
            var codigo = c.Articulo.Trim();
            var item = items.FirstOrDefault(i => i.Sku == codigo) ?? items.FirstOrDefault(i => i.Name == codigo);
            var nombre = item is null || item.Name == codigo ? codigo : $"{codigo} - {item.Name}";
            var r = new RequerimientoCompra
            {
                TenantId = Tenant(),
                Origen = origen,
                Area = origen.Area,
                ItemId = item?.Id,
                Descripcion = nombre.Length > 400 ? nombre[..400] : nombre,
                Cantidad = c.Cantidad,
                // A mediodia UTC: la fecha se lee igual en cualquier hora de America.
                FechaNecesidad = para is { } p ? new DateTimeOffset(p.ToDateTime(new TimeOnly(12, 0)), TimeSpan.Zero) : null,
                ClaveAgrupacion = item?.Id.ToString() ?? codigo.ToUpperInvariant(),
                SolicitanteUserId = persona?.Id,
                SolicitanteNombre = persona?.Nombre,
                Observaciones = $"Compra aprobada desde el pron\u00f3stico \"{m.Nombre}\"." + (f.Compra?.Sugerida is { } s ? $" Suger\u00eda {s:0.##}." : "") + (f.Proveedor is { } pr ? $" Proveedor usual: {pr}." : "")
            };
            db.RequerimientosCompra.Add(r);
            db.PronosticoEnvios.Add(new PronosticoEnvio { TenantId = Tenant(), ModeloId = modeloId, Articulo = c.Articulo, Sugerida = f.Compra?.Sugerida, Cantidad = c.Cantidad, RequerimientoId = r.Id, Por = quien, EnviadoAt = ahora });
        }
        await db.SaveChangesAsync(ct);
        await tx.CommitAsync(ct);
        return PronosticoRespuesta.Bien(modeloId);
    }

    public async Task<PronosticoRespuesta> LiberarAsync(Guid modeloId, string articulo, CancellationToken ct = default)
    {
        DateTimeOffset? ahora = reloj.GetUtcNow();
        var n = await db.PronosticoEnvios.Where(e => e.ModeloId == modeloId && e.Articulo == articulo && e.LiberadoAt == null).ExecuteUpdateAsync(s => s.SetProperty(e => e.LiberadoAt, ahora), ct);
        return n > 0 ? PronosticoRespuesta.Bien(modeloId) : PronosticoRespuesta.Mal("Ese art\u00edculo no tiene compras pendientes.");
    }

    /// <summary>Las compras aprobadas, de la mas nueva a la mas vieja.</summary>
    /// <param name="soloAbiertas">Solo las que no han llegado: nadie dijo que llegaron, y su necesidad sigue viva en Compras.</param>
    private static async Task<List<PronosticoEnvioDto>> EnviosAsync(IApplicationDbContext db, Guid modeloId, bool soloAbiertas, CancellationToken ct)
    {
        var q = from e in db.PronosticoEnvios.AsNoTracking()
                where e.ModeloId == modeloId
                join r in db.RequerimientosCompra on e.RequerimientoId equals r.Id into rs
                from r in rs.DefaultIfEmpty()
                select new { e.Id, e.Articulo, e.EnviadoAt, e.Sugerida, e.Cantidad, e.Por, Estado = r == null ? (RequerimientoEstado?)null : r.Estado, Abierta = e.LiberadoAt == null && r != null && r.Estado != RequerimientoEstado.Cerrado };
        if (soloAbiertas) { q = q.Where(x => x.Abierta); }
        var l = await q.OrderByDescending(x => x.EnviadoAt).ThenBy(x => x.Articulo).Take(soloAbiertas ? int.MaxValue : TopeEnvios).ToListAsync(ct);
        var quienes = l.Where(x => x.Por != null).Select(x => x.Por!.Value).Distinct().ToList();
        var nombres = quienes.Count == 0 ? [] : await db.TenantUsers.AsNoTracking().Where(u => quienes.Contains(u.PlatformUserId)).Select(u => new { u.PlatformUserId, u.PlatformUser!.DisplayName }).ToDictionaryAsync(u => u.PlatformUserId, u => u.DisplayName, ct);
        return l.ConvertAll(x => new PronosticoEnvioDto(x.Id, x.Articulo, x.EnviadoAt, x.Sugerida, x.Cantidad, x.Por is { } p ? nombres.GetValueOrDefault(p) : null, x.Estado, x.Abierta));
    }

    // ---- El libro ----

    public async Task<PronosticoLibro?> LibroAsync(Guid modeloId, CancellationToken ct = default)
    {
        if (await db.PronosticoModelos.AsNoTracking().FirstOrDefaultAsync(m => m.Id == modeloId, ct) is not { CorridaVigenteId: { } vigente } m) { return null; }
        var corridas = await db.PronosticoCorridas.AsNoTracking().Where(c => c.ModeloId == modeloId && (c.Estado == PronosticoCorridaEstado.Lista || c.Estado == PronosticoCorridaEstado.ConAvisos)).OrderBy(c => c.Numero)
            .Select(c => new { c.Id, c.Total, c.ResumenJson, Avance = c.Id == vigente ? c.AvanceJson : null }).ToListAsync(ct);
        var actual = corridas.FirstOrDefault(c => c.Id == vigente);
        if (PronosticoJson.Leer<PronosticoResumen>(actual?.ResumenJson) is not { } r) { return null; }

        // 1) Lo que habria dicho sin ver los ultimos meses.
        var meses = new SortedDictionary<DateOnly, (double P, double R, bool Guardado)>();
        var resultados = await db.PronosticoResultados.AsNoTracking().Where(x => x.CorridaId == vigente && x.Estado == PronosticoResultadoEstado.Listo)
            .Select(x => new { x.Articulo, x.SerieJson, x.CiegasJson, x.Ultimos12 }).ToListAsync(ct);
        foreach (var x in resultados)
        {
            if (Escondidos(x.SerieJson, x.CiegasJson) is not { } e) { continue; }
            var desde = r.Hasta.AddMonths(1 - e.Real.Length);
            for (var i = 0; i < e.Real.Length; i++)
            {
                var (p, real, _) = meses.GetValueOrDefault(desde.AddMonths(i));
                meses[desde.AddMonths(i)] = (p + e.Dijo[i], real + e.Real[i], false);
            }
        }
        // 2) Manda lo que de verdad se guardo antes de cada mes: la ultima corrida que todavia no lo conocia.
        var viejas = corridas.Where(c => c.Id != vigente && Math.Abs(c.Total - actual!.Total) <= actual.Total * .1).Select(c => PronosticoJson.Leer<PronosticoResumen>(c.ResumenJson)).OfType<PronosticoResumen>().Where(x => x.Hasta < r.Hasta).ToList();
        for (var i = 0; i < r.Serie.Length; i++)
        {
            var mes = r.Hasta.AddMonths(i - r.Serie.Length + 1);
            if (viejas.Where(x => x.Hasta < mes).OrderBy(x => x.Hasta).LastOrDefault() is not { } v) { continue; }
            var j = (mes.Year - v.Hasta.Year) * 12 + mes.Month - v.Hasta.Month - 1;
            if (j < v.Futuro.Length) { meses[mes] = (v.Futuro[j], r.Serie[i], true); }
        }

        var carriles = PronosticoJson.Leer<PronosticoAvance>(actual!.Avance)?.Carriles ?? [];
        var metodos = carriles.Select(c => new PronosticoLibroMetodo(c.Id, c.Error, c.Id == PronosticoMezcla.Id ? c.Aplica : r.Ganan.GetValueOrDefault(c.Id))).OrderBy(c => c.Error ?? double.MaxValue).ToList();
        var mas = resultados.OrderByDescending(x => x.Ultimos12).ThenBy(x => x.Articulo, StringComparer.Ordinal).Take(TopeCalor).Select(x => x.Articulo).ToList();
        var calor = (await db.PronosticoResultados.AsNoTracking().Where(x => x.CorridaId == vigente && mas.Contains(x.Articulo)).Select(x => new { x.Articulo, x.MetodosJson }).ToListAsync(ct)).OrderBy(x => mas.IndexOf(x.Articulo))
            .Select(x => new PronosticoLibroArticulo(x.Articulo, (PronosticoJson.Leer<List<PronosticoMetodoNota>>(x.MetodosJson) ?? []).Where(n => n.Error is not null).ToDictionary(n => n.Id, n => n.Error!.Value))).ToList();
        return new(meses.Select(x => new PronosticoLibroMes(x.Key, x.Value.P, x.Value.R, x.Value.Guardado)).ToList(), metodos, calor, await VendidoAsync(m, await EnviosAsync(db, modeloId, false, ct), ct));
    }

    /// <summary>Los meses escondidos de un articulo: lo que paso y lo que se habria dicho.</summary>
    private static (double[] Real, double[] Dijo, double[] Antes)? Escondidos(string serie, string? ciegas)
        => PronosticoJson.Leer<double[]>(ciegas) is { Length: > 0 } p && PronosticoJson.Leer<double[]>(serie) is { } y && y.Length > p.Length ? (y[^p.Length..], p, y[..^p.Length]) : null;

    /// <summary>A cada compra aprobada le pone lo que se ha vendido desde ese dia.</summary>
    private async Task<IReadOnlyList<PronosticoEnvioDto>> VendidoAsync(PronosticoModelo m, List<PronosticoEnvioDto> envios, CancellationToken ct)
    {
        if (envios.Count == 0) { return envios; }
        var zona = await ZonaAsync(db, m.TenantId, ct);
        DateOnly Dia(PronosticoEnvioDto e) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(e.EnviadoAt, zona).DateTime);
        var articulos = envios.Select(e => e.Articulo).Distinct().ToList();
        var desde = envios.Min(Dia);
        var ventas = (await db.HistoricoRegistros.AsNoTracking().Where(x => x.ContainerId == m.HistoricoId && articulos.Contains(x.Articulo) && x.Fecha >= desde)
            .GroupBy(x => new { x.Articulo, x.Fecha }).Select(g => new { g.Key.Articulo, g.Key.Fecha, Cantidad = g.Sum(x => x.Cantidad) }).ToListAsync(ct)).ToLookup(x => x.Articulo);
        return envios.ConvertAll(e => e with { Vendido = ventas[e.Articulo].Where(x => x.Fecha >= Dia(e)).Sum(x => x.Cantidad) });
    }

    public async Task<PronosticoPrueba?> ProbarAsync(Guid modeloId, CancellationToken ct = default)
    {
        if (await db.PronosticoModelos.AsNoTracking().FirstOrDefaultAsync(m => m.Id == modeloId, ct) is not { CorridaVigenteId: { } vigente } m) { return null; }
        if (PronosticoJson.Leer<PronosticoResumen>(await db.PronosticoCorridas.Where(c => c.Id == vigente).Select(c => c.ResumenJson).FirstOrDefaultAsync(ct)) is not { } r) { return null; }
        var ciegas = await db.PronosticoResultados.AsNoTracking().Where(x => x.CorridaId == vigente && x.CiegasJson != null).Select(x => new { x.Articulo, x.SerieJson, x.CiegasJson }).ToListAsync(ct);
        if (ciegas.Count == 0) { return null; }
        var (filas, dinero) = await FilasAsync(db, existencias, m, vigente, Hoy(reloj, await ZonaAsync(db, m.TenantId, ct)), ct);
        var porArticulo = filas.ToDictionary(f => f.Articulo);
        var primero = r.Hasta.AddMonths(1 - m.Oculto);
        var cada = PronosticoOpciones.De(m.Tipo, m.OpcionesJson).CadaDias;
        PruebaMes[]? total = null;
        var cuantos = 0;
        foreach (var x in ciegas)
        {
            if (Escondidos(x.SerieJson, x.CiegasJson) is not { } e || porArticulo.GetValueOrDefault(x.Articulo) is not { } f || f.Compra is { ContraPedido: true }) { continue; } // lo que no se guarda no se puede agotar
            if (total is not null && total.Length != Math.Min(12, e.Real.Length)) { continue; } // el modelo cambio y aun no se ha recalculado
            primero = r.Hasta.AddMonths(1 - e.Real.Length);
            var uno = PronosticoInventario.Probar(e.Antes, e.Real[..Math.Min(12, e.Real.Length)], e.Dijo, primero, f.Entrega, f.Nivel, cada);
            var vale = dinero == InventarioBase.Costo ? (double)(f.Costo ?? 0) : 1;
            for (var i = 0; i < uno.Length; i++) { uno[i] = uno[i] with { BodegaAntes = uno[i].BodegaAntes * vale, BodegaPron = uno[i].BodegaPron * vale }; }
            total = total is null ? uno : [.. total.Zip(uno, (a, b) => a + b)];
            cuantos++;
        }
        return total is null ? null : new(primero, total, cuantos, dinero == InventarioBase.Costo);
    }
}
