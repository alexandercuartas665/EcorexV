using Ecorex.Application.Common;
using Ecorex.Application.Historicos;
using Ecorex.Application.Notifications;
using Ecorex.Application.Pronosticos;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Historicos;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Modelos de pronostico (ADR-0234, Pronosticos ola 3, casos CU-10 a CU-17): calcular en segundo plano, que un articulo
/// que falla no tumbe a los demas, que un calculo que falla deje los resultados anteriores, programarlo y los campos propios.
/// </summary>
public sealed class PronosticoTests_Postgres(PostgresTenantIsolationFixture fixture) : IClassFixture<PostgresTenantIsolationFixture>
{
    private static readonly DateTimeOffset Ahora = new(2026, 12, 11, 15, 0, 0, TimeSpan.Zero);
    /// <summary>El ultimo mes completo.</summary>
    private static readonly DateOnly Fin = new(2026, 11, 1);

    [Fact]
    public async Task Doscientos_articulos_y_el_que_falla_no_tumba_a_los_demas()
    {
        var (tenant, hist) = await HistoricoAsync(Enumerable.Range(1, 203).SelectMany(a => Meses($"ART-{a:000}", 48, i => a == 13 ? 7777 : 1000 - a + i % 12)));
        var (usuario, quien) = await PersonaAsync(tenant);
        Guid exist;
        await using (var ctx = fixture.CreateContext(tenant))
        {
            exist = (await Exist(ctx, tenant).CrearAsync("Existencias")).Id!.Value;
            var ruta = HistoricoArchivos.NuevaRuta();
            await File.WriteAllLinesAsync(ruta, ["Articulo;Bodega;Stock;En camino", "ART-001;Norte;100;50", "art-001;Sur;50;", "ART-002;Norte;9000;"]);
            Assert.True((await Exist(ctx, tenant).CargarAsync(exist, ruta, new ExistenciaMapeo { Columnas = ExistenciaPapeles.Sugerir(["Articulo", "Bodega", "Stock", "En camino"]) })).Ok);
        }
        var id = await ModeloAsync(tenant, hist, e => { e.Articulos = 200; e.ExistenciaId = exist; e.AvisarA = usuario; });

        // El metodo se rompe solo en el articulo 13 (el de los 7777): los demas tienen que salir igual.
        MetodoResultado Delicado(double[] y, int h) => y[0] == 7777 ? throw new InvalidOperationException("prueba") : new(Enumerable.Repeat(y[^1], h).ToArray(), "prueba");
        var c = await CalcularAsync(tenant, id, _ => [Metodo("mm", Delicado), Metodo("ses", Delicado)], quien);

        Assert.Equal((PronosticoCorridaEstado.ConAvisos, 200, 199, 1, 0), (c.Estado, c.Total, c.Listos, c.Fallos, c.SinPronostico));
        Assert.Equal((2, PronosticoCorridaOrigen.Manual, "Ana Prueba", "C-0001"), (c.Paso, c.Origen, c.Quien, c.Codigo));
        Assert.Equal((Fin, 24, 12, "mm"), (c.Resumen!.Hasta, c.Resumen.Serie.Length, c.Resumen.Futuro.Length, c.Resumen.Lider));

        var t = (await EnAsync(tenant, s => s.TablaAsync(id)))!;
        Assert.Equal(200, t.Filas.Count); // los 3 que menos venden quedaron por fuera
        var malo = t.Filas.Single(f => f.Articulo == "ART-013");
        Assert.Equal((PronosticoResultadoEstado.Fallo, 0, null, "Sin pron\u00f3stico"), (malo.Resultado, malo.Pronostico.Length, malo.Proximos12, malo.Estado.Texto));
        var uno = t.Filas.Single(f => f.Articulo == "ART-001");
        Assert.Equal((150m, 50m, "Comprar ya"), (uno.Existencias, uno.EnCamino, uno.Estado.Texto)); // suma las bodegas
        Assert.Equal((48, new DateOnly(2022, 12, 1), new DateOnly(2026, 12, 1)), (uno.Serie.Length, uno.Desde, uno.PrimerMes));
        Assert.Equal((uno.Serie.TakeLast(12).Sum(), uno.Pronostico.Sum()), ((double)uno.Ultimos12, (double)uno.Proximos12!.Value));
        Assert.Equal("Sobra", t.Filas.Single(f => f.Articulo == "ART-002").Estado.Texto);
        Assert.Equal("Comprar ya", t.Filas[0].Estado.Texto); // primero lo urgente
        Assert.Equal(c.Resumen.Atencion, t.Filas.Count(f => f.Estado.Atencion));

        var notas = await EnAsync(tenant, s => s.MetodosAsync(id, "ART-013"));
        Assert.All(notas, n => Assert.True(n.Fallo));
        var bitacora = (await EnAsync(tenant, s => s.CorridaAsync(c.Id)))!.Value.Bitacora;
        Assert.Contains(bitacora, r => r.Tono == "er" && r.Texto.StartsWith("ART-013"));
        await using (var ctx = fixture.CreateContext(tenant))
        {
            // La misma persona lo pidio y esta en la lista de avisos: le llega uno solo.
            var aviso = Assert.Single(await ctx.Notifications.ToListAsync());
            Assert.Equal((usuario, $"/pronosticos/modelo/{id}"), (aviso.RecipientTenantUserId, aviso.LinkRoute));
        }
    }

    [Fact]
    public async Task Un_calculo_que_falla_deja_los_resultados_anteriores()
    {
        var (tenant, hist) = await HistoricoAsync([.. Meses("A", 48, i => 10 + i % 12), .. Meses("B", 3, _ => 5)]);
        var id = await ModeloAsync(tenant, hist);
        var buena = await CalcularAsync(tenant, id);
        Assert.Equal((PronosticoCorridaEstado.ConAvisos, 1, 1), (buena.Estado, buena.Listos, buena.SinPronostico)); // B tiene 3 meses
        var antes = (await EnAsync(tenant, s => s.TablaAsync(id)))!.Filas;
        Assert.Contains("3 meses", antes.Single(f => f.Articulo == "B").Aviso);
        Assert.Equal(17, (await EnAsync(tenant, s => s.MetodosAsync(id, "A"))).Count); // los 16 y la mezcla

        // Se queda sin datos.
        await CambiarAsync(tenant, hist, h => h.Registros = 0);
        var mala = await CalcularAsync(tenant, id);
        Assert.Equal((PronosticoCorridaEstado.Fallida, true), (mala.Estado, mala.Detalle!.Contains("todav\u00eda no tiene ventas")));
        await IgualQueAntesAsync(buena.Id);

        // La cancelan a mitad: lo que alcanzo a guardar se borra.
        await CambiarAsync(tenant, hist, h => h.Registros = 51);
        var cancelada = await CalcularAsync(tenant, id, ids =>
        [
            Metodo("mm", (y, h) =>
            {
                using var ctx = fixture.CreateContext(tenant);
                ctx.PronosticoCorridas.Where(x => x.Estado == PronosticoCorridaEstado.Calculando).ExecuteUpdate(s => s.SetProperty(x => x.Estado, PronosticoCorridaEstado.Cancelada));
                return new(new double[h], "");
            })
        ]);
        Assert.Equal(PronosticoCorridaEstado.Cancelada, cancelada.Estado);
        await IgualQueAntesAsync(buena.Id);
        await using (var ctx = fixture.CreateContext(tenant)) { Assert.Equal(0, await ctx.PronosticoResultados.CountAsync(r => r.CorridaId != buena.Id)); }

        // La tabla de ventas desaparece: el modelo sigue ahi, con lo que ya habia.
        await using (var ctx = fixture.CreateContext(tenant)) { await ctx.DataContainers.Where(x => x.Id == hist).ExecuteDeleteAsync(); }
        Assert.Contains("ya no existe", (await CalcularAsync(tenant, id)).Detalle);
        await IgualQueAntesAsync(buena.Id);

        async Task IgualQueAntesAsync(Guid vigente)
        {
            var m = (await EnAsync(tenant, s => s.ObtenerAsync(id)))!;
            Assert.Equal(vigente, m.Vigente!.Id);
            Assert.NotEqual(vigente, m.Ultima!.Id);
            var ahora = (await EnAsync(tenant, s => s.TablaAsync(id)))!.Filas;
            Assert.Equal(antes.Select(f => (f.Articulo, f.Proximos12, f.Metodo)), ahora.Select(f => (f.Articulo, f.Proximos12, f.Metodo)));
        }
    }

    [Fact]
    public async Task Solo_cuenta_meses_completos_y_respeta_lo_agotado()
    {
        // Diciembre va a medias (hoy es 11) y en mayo de 2026 estaba agotado.
        var (tenant, hist) = await HistoricoAsync([.. Meses("A", 36, _ => 100).Where(m => m.Mes != new DateOnly(2026, 5, 1)), new HistoricoMes { Articulo = "A", Mes = new(2026, 12, 1), Cantidad = 3 },
            new HistoricoMes { Articulo = "NUEVO", Mes = new(2026, 12, 1), Cantidad = 8 }, .. Meses("DEV", 36, i => i == 20 ? -50 : 100)]);
        await using (var ctx = fixture.CreateContext(tenant))
        {
            ctx.HistoricoMesesCero.Add(new HistoricoMesCero { TenantId = tenant, ContainerId = hist, Articulo = "A", Mes = new(2026, 5, 1), Sugerido = 90, Estado = HistoricoCeroEstado.Agotado });
            await ctx.SaveChangesAsync();
        }
        var id = await ModeloAsync(tenant, hist);
        var c = await CalcularAsync(tenant, id);
        Assert.Equal((2, 2, PronosticoCorridaEstado.ConAvisos), (c.Total, c.Listos, c.Estado));
        Assert.Contains((await EnAsync(tenant, s => s.CorridaAsync(c.Id)))!.Value.Bitacora, r => r.Texto.StartsWith("1 art\u00edculo apenas empez\u00f3"));
        var filas = (await EnAsync(tenant, s => s.TablaAsync(id)))!.Filas;
        var a = filas.Single(f => f.Articulo == "A");
        Assert.Equal((36, 90d, 100d, new DateOnly(2026, 12, 1)), (a.Serie.Length, a.Serie[29], a.Serie[^1], a.PrimerMes));
        Assert.Equal(0, filas.Single(f => f.Articulo == "DEV").Serie[20]); // una devolucion grande no es venta negativa

        // Si los datos se quedan a mitad de un mes ya pasado, ese mes tampoco cuenta: pareceria una caida.
        await CambiarAsync(tenant, hist, h => h.Hasta = new DateOnly(2026, 11, 4));
        c = await CalcularAsync(tenant, id);
        Assert.Contains((await EnAsync(tenant, s => s.CorridaAsync(c.Id)))!.Value.Bitacora, r => r.Tono == "av" && r.Texto.Contains("solo hasta el 4"));
        Assert.Equal(new DateOnly(2026, 11, 1), (await EnAsync(tenant, s => s.TablaAsync(id)))!.Filas.Single(f => f.Articulo == "A").PrimerMes);
    }

    [Fact]
    public async Task Cada_articulo_usa_la_mezcla_y_se_puede_dejar_uno_solo()
    {
        string[] pedidos = ["mm", "ses", "holt", "sn", "reg"];
        var (tenant, hist) = await HistoricoAsync([.. Meses("A", 60, i => 100 + i + i % 12 * 5), .. Meses("B", 48, i => 40 + i * 7 % 9), .. Meses("C", 20, i => 10 + i % 3)]);
        var id = await ModeloAsync(tenant, hist, e => e.Metodos = [.. pedidos]);
        var c = await CalcularAsync(tenant, id);
        Assert.Equal(3, c.Listos);
        Assert.Contains(c.Resumen!.Lider, pedidos);

        // Todos salen con la mezcla, hasta C, que es muy corto para examinarlo: lo ayudan los demas.
        var antes = (await EnAsync(tenant, s => s.TablaAsync(id)))!.Filas;
        Assert.All(antes, f => Assert.Equal(("mez", false), (f.Metodo, f.Fijo)));
        Assert.Equal(antes.Sum(f => f.Mezcla.Count), c.Resumen.Ganan.Values.Sum());
        var metodos = pedidos.Select(x => PronosticoMetodos.De(x)!).ToList();
        var vecinos = PronosticoCiegas.Vecinos(antes.Select(f => (f.Articulo, f.Serie)), metodos, 5, 12);
        foreach (var f in antes)
        {
            var notas = await EnAsync(tenant, s => s.MetodosAsync(id, f.Articulo));
            var mez = notas.Single(n => n.Id == "mez");
            Assert.InRange(mez.De!.Count, 1, PronosticoMezcla.Cuantos);
            Assert.Equal(mez.De, f.Mezcla);
            var partes = mez.De.Select(x => PronosticoMetodos.De(x)!.Calcular(f.Serie, 12).P!).ToList();
            Assert.All(f.Pronostico.Select((v, i) => (v, i)), x => Assert.Equal(partes.Average(p => p[x.i]), x.v, 2));
            // El error que se guarda es el mismo que se ve en la simulacion a ciegas.
            var s = PronosticoCiegas.Simular(f.Serie, metodos, 5, 12, vecinos);
            Assert.All(notas.Where(n => n.Error is not null), n => Assert.Equal(n.Error!.Value, PronosticoCalculo.Error(s.Real, s.Metodos.Single(m => m.Id == n.Id).P!)!.Value, 1));
        }
        var avance = (await EnAsync(tenant, s => s.CorridaAsync(c.Id)))!.Value.Avance!;
        Assert.Equal(pedidos.Append("mez").Order(), avance.Carriles.Select(x => x.Id).Order());
        Assert.All(avance.Carriles, x => Assert.True(x.Aplica >= 2 && x.Error is not null)); // a C le falta historia para el del anio pasado y la regresion
        Assert.Equal(3, avance.Carriles.Single(x => x.Id == "mez").Aplica);
        Assert.Equal((6, 12), (avance.Ultimos.Count, avance.Muestra!.Oculto));
        Assert.Equal(c.Resumen.Error!.Value, avance.Carriles.Single(x => x.Id == "mez").Error!.Value, 0);

        // A se deja solo con el del anio pasado: cambia ya mismo, y sigue asi en el proximo calculo.
        Assert.True((await EnAsync(tenant, s => s.ElegirAsync(id, "A", "sn", null))).Ok);
        for (var vez = 0; vez < 2; vez++)
        {
            var filas = (await EnAsync(tenant, s => s.TablaAsync(id)))!.Filas;
            var a = filas.Single(f => f.Articulo == "A");
            Assert.Equal(("sn", true), (a.Metodo, a.Fijo));
            Assert.Equal(a.Serie[^12..], a.Pronostico);
            Assert.Equal((double)a.Proximos12!.Value, a.Pronostico.Sum(), 3);
            var b = filas.Single(f => f.Articulo == "B");
            Assert.Equal(("mez", false), (b.Metodo, b.Fijo));
            if (vez == 0) { await CalcularAsync(tenant, id); }
        }

        // Y vuelve a la mezcla.
        Assert.True((await EnAsync(tenant, s => s.ElegirAsync(id, "A", null, null))).Ok);
        var otra = (await EnAsync(tenant, s => s.TablaAsync(id)))!.Filas.Single(f => f.Articulo == "A");
        var primera = antes.Single(f => f.Articulo == "A");
        Assert.Equal(("mez", false, primera.Proximos12), (otra.Metodo, otra.Fijo, otra.Proximos12));

        // Lo que no se puede, se dice.
        Assert.Contains("no sirve", (await EnAsync(tenant, s => s.ElegirAsync(id, "A", "cro", null))).Mensaje); // no esta en el modelo
        Assert.False((await EnAsync(tenant, s => s.ElegirAsync(id, "NADA", "sn", null))).Ok);
        var (ajeno, _) = await HistoricoAsync([.. Meses("Z", 30, _ => 10)]);
        Assert.False((await EnAsync(ajeno, s => s.ElegirAsync(id, "A", "sn", null))).Ok);
    }

    [Fact]
    public async Task El_metodo_que_se_dejo_y_ya_no_sirve_vuelve_a_la_mezcla()
    {
        var (tenant, hist) = await HistoricoAsync([.. Meses("A", 48, i => 100 + i)]);
        var id = await ModeloAsync(tenant, hist, e => e.Metodos = ["mm", "ses", "holt", "sn"]);
        await CalcularAsync(tenant, id);
        Assert.True((await EnAsync(tenant, s => s.ElegirAsync(id, "A", "sn", null))).Ok);
        // Lo quitan del modelo.
        var e = (await EnAsync(tenant, s => s.ObtenerAsync(id)))!.Editar();
        e.Metodos = ["mm", "ses", "holt"];
        Assert.True((await EnAsync(tenant, s => s.GuardarAsync(e))).Ok);
        await CalcularAsync(tenant, id);
        var a = Assert.Single((await EnAsync(tenant, s => s.TablaAsync(id)))!.Filas);
        Assert.Equal(("mez", false), (a.Metodo, a.Fijo));
        Assert.Contains("ya no sirve", a.Aviso);
    }

    [Fact]
    public async Task De_lo_que_viene_a_la_compra_aprobada()
    {
        var (tenant, hist) = await HistoricoAsync([.. Meses("A", 60, _ => 300), .. Meses("B", 60, _ => 60), .. Meses("C", 60, _ => 3)]);
        var (usuario, quien) = await PersonaAsync(tenant);
        Guid exist;
        await using (var ctx = fixture.CreateContext(tenant))
        {
            exist = (await Exist(ctx, tenant).CrearAsync("Existencias")).Id!.Value;
            var ruta = HistoricoArchivos.NuevaRuta();
            await File.WriteAllLinesAsync(ruta, ["Articulo;Bodega;Stock;En camino", "A;Norte;100;50", "B;Norte;1000;"]);
            Assert.True((await Exist(ctx, tenant).CargarAsync(exist, ruta, new ExistenciaMapeo { Columnas = ExistenciaPapeles.Sugerir(["Articulo", "Bodega", "Stock", "En camino"]) })).Ok);
            ctx.Items.Add(new Item { TenantId = tenant, Sku = "A", Name = "Filtro de aceite" });
            await ctx.SaveChangesAsync();
        }
        // Seis ventas de A, una cada 40 dias: lo que cuesta, quien lo vende y cuanto tarda salen de ahi.
        await VentasAsync(tenant, hist, Enumerable.Range(0, 6).Select(i => ("A", new DateOnly(2026, 5, 1).AddDays(i * 40), 300m, (decimal?)(i == 0 ? 0 : 10 + i), i < 5 ? "Uno" : "Dos", (int?)(i < 3 ? 20 : 30))));
        var id = await ModeloAsync(tenant, hist, e => { e.ExistenciaId = exist; e.Metodos = ["mm", "ses"]; });
        var c = await CalcularAsync(tenant, id);
        Assert.Equal((3, 1), (c.Listos, c.Resumen!.Atencion)); // A, por comprar

        async Task<PronosticoTabla> TablaAsync() => (await EnAsync(tenant, s => s.TablaAsync(id)))!;
        async Task<PronosticoFila> FilaAsync(string articulo) => (await TablaAsync()).Filas.Single(f => f.Articulo == articulo);

        var t = await TablaAsync();
        Assert.Equal((98, 95, 90, InventarioBase.Ventas), (t.NivelA, t.NivelB, t.NivelC, t.Base)); // solo se conoce el costo de uno
        var (a, b, x) = (t.Filas.Single(f => f.Articulo == "A"), t.Filas.Single(f => f.Articulo == "B"), t.Filas.Single(f => f.Articulo == "C"));
        Assert.Equal(("A", "B", "C", 98), (a.Importancia, b.Importancia, x.Importancia, a.Nivel));
        // Siempre vende lo mismo, asi que no hay reserva. En 25 dias: 21 de diciembre y 4 de enero = 241,9. Y un mes mas: 300.
        Assert.Equal((25, false, "Dos", 13m, 242m, 150m, 392m, "Comprar ya"), (a.Entrega, a.EntregaGeneral, a.Proveedor, a.Costo, a.Compra!.PuntoPedido, a.Compra.Disponible, a.Compra.Sugerida, a.Estado.Texto));
        Assert.Equal((new DateOnly(2026, 11, 17), 40d), (a.UltimaVenta, a.CadaDias));
        Assert.Equal((15, true, null, null, 0m, "Sobra"), (b.Entrega, b.EntregaGeneral, b.Proveedor, b.Costo, b.Compra!.Sugerida, b.Estado.Texto));
        Assert.Equal((null, null), (x.Compra!.Sugerida, x.CadaDias));

        // Se corrige lo que haga falta, y se puede volver atras.
        Assert.True((await EnAsync(tenant, s => s.CorregirAsync(id, "A", new(40, 12.5m, " Tres ")))).Ok);
        a = await FilaAsync("A");
        Assert.Equal((40, 12.5m, "Tres"), (a.Entrega, a.Costo, a.Proveedor));
        Assert.True(a.Compra!.PuntoPedido > 242);
        Assert.Equal(new PronosticoArticuloEdit(40, 12.5m, "Tres"), a.Corregido);
        Assert.True((await EnAsync(tenant, s => s.CorregirAsync(id, "A", new()))).Ok);
        Assert.Equal((25, 13m, "Dos"), (await FilaAsync("A")) is var f1 ? (f1.Entrega, f1.Costo, f1.Proveedor) : default);
        await using (var ctx = fixture.CreateContext(tenant)) { Assert.Equal(0, await ctx.PronosticoArticulos.CountAsync()); }
        Assert.False((await EnAsync(tenant, s => s.CorregirAsync(id, "A", new(400)))).Ok);
        Assert.False((await EnAsync(tenant, s => s.CorregirAsync(id, "A", new(null, -1)))).Ok);
        Assert.False((await EnAsync(tenant, s => s.CorregirAsync(id, "NADA", new(5)))).Ok);

        // La importancia: cuanta reserva, y alguien puede decir que C es critico.
        Assert.Contains("98", (await EnAsync(tenant, s => s.ImportanciaAsync(id, 70, 95, 90, new Dictionary<string, string?>()))).Mensaje);
        Assert.True((await EnAsync(tenant, s => s.ImportanciaAsync(id, 99, 90, 80, new Dictionary<string, string?> { ["C"] = "A" }))).Ok);
        x = await FilaAsync("C");
        Assert.Equal(("A", true, 99), (x.Importancia, x.ImportanciaAMano, x.Nivel));
        Assert.True((await EnAsync(tenant, s => s.ImportanciaAsync(id, 99, 90, 80, new Dictionary<string, string?> { ["C"] = null }))).Ok);
        Assert.Equal(("C", 80), (await FilaAsync("C")) is var f2 ? (f2.Importancia, f2.Nivel) : default);

        // ADR-0245: comprar cada 15 dias, y contra pedido por importancia o en un solo articulo.
        var m45 = (await EnAsync(tenant, s => s.ObtenerAsync(id)))!.Editar();
        m45.Opciones = m45.Opciones with { CadaDias = 15 };
        Assert.True((await EnAsync(tenant, s => s.GuardarAsync(m45))).Ok);
        a = await FilaAsync("A");
        // 25 de entrega y 15 hasta el siguiente: 21 de diciembre y 19 de enero, sin reserva.
        Assert.Equal((388m, 238m), (a.Compra!.PuntoPedido, a.Compra.Sugerida));
        Assert.False((await EnAsync(tenant, s => s.ImportanciaAsync(id, 99, 90, 80, new Dictionary<string, string?>(), "X"))).Ok);
        Assert.True((await EnAsync(tenant, s => s.ImportanciaAsync(id, 99, 90, 80, new Dictionary<string, string?>(), "AC"))).Ok);
        Assert.True((await EnAsync(tenant, s => s.GuardarAsync(m45))).Ok); // el asistente no lo toca
        a = await FilaAsync("A");
        Assert.Equal((true, 0m, "Contra pedido"), (a.Compra!.ContraPedido, a.Compra.Sugerida, a.Estado.Texto));
        Assert.False((await FilaAsync("B")).Compra!.ContraPedido);
        Assert.True((await EnAsync(tenant, s => s.CorregirAsync(id, "A", new() { ContraPedido = false }))).Ok);
        Assert.Equal((false, 238m), (await FilaAsync("A")) is var f3 ? (f3.Compra!.ContraPedido, f3.Compra.Sugerida) : default);
        Assert.True((await EnAsync(tenant, s => s.CorregirAsync(id, "A", new()))).Ok);
        await using (var ctx = fixture.CreateContext(tenant)) { Assert.Equal(0, await ctx.PronosticoArticulos.CountAsync()); }
        Assert.True((await EnAsync(tenant, s => s.ImportanciaAsync(id, 99, 90, 80, new Dictionary<string, string?>(), ""))).Ok);
        m45.Opciones = m45.Opciones with { CadaDias = 0 };
        Assert.True((await EnAsync(tenant, s => s.GuardarAsync(m45))).Ok);
        Assert.Equal((242m, 392m), (await FilaAsync("A")) is var f4 ? (f4.Compra!.PuntoPedido, f4.Compra.Sugerida) : default);

        // Nace con 80 y 95, aunque el asistente siga mandando los de siempre.
        Assert.Equal((80, 95), (await EnAsync(tenant, s => s.ObtenerAsync(id)))!.Opciones is var nace ? (nace.CorteA, nace.CorteB) : default);
        // Los cortes de importancia: se guardan, el asistente no los toca y cambiar un solo articulo tampoco.
        Assert.False((await EnAsync(tenant, s => s.ImportanciaAsync(id, 99, 90, 80, new Dictionary<string, string?>(), "", (90, 80)))).Ok);
        Assert.True((await EnAsync(tenant, s => s.ImportanciaAsync(id, 99, 90, 80, new Dictionary<string, string?>(), "", (98, 99)))).Ok);
        Assert.True((await EnAsync(tenant, s => s.GuardarAsync(m45))).Ok);
        Assert.True((await EnAsync(tenant, s => s.ImportanciaAsync(id, 99, 90, 80, new Dictionary<string, string?>()))).Ok);
        Assert.Equal((98, 99), (await EnAsync(tenant, s => s.ObtenerAsync(id)))!.Opciones is var o45 ? (o45.CorteA, o45.CorteB) : default);
        Assert.Equal("A", (await FilaAsync("B")).Importancia);
        Assert.True((await EnAsync(tenant, s => s.ImportanciaAsync(id, 99, 90, 80, new Dictionary<string, string?>(), "", (70, 90)))).Ok);

        // Una persona aprueba: llega a Requerimientos y Compras.
        Assert.False((await EnAsync(tenant, s => s.AprobarAsync(id, [new("A", 0)], null, quien))).Ok);
        Assert.False((await EnAsync(tenant, s => s.AprobarAsync(id, [new("A", 5)], new DateOnly(2026, 12, 10), quien))).Ok);
        Assert.True((await EnAsync(tenant, s => s.AprobarAsync(id, [new("A", 400)], new DateOnly(2026, 12, 18), quien))).Ok);
        await using (var ctx = fixture.CreateContext(tenant))
        {
            var r = await ctx.RequerimientosCompra.Include(r => r.Origen).SingleAsync();
            Assert.Equal(("Reabastecimiento", 400m, "A - Filtro de aceite", RequerimientoEstado.Recibido, usuario, "Ana Prueba"), (r.Origen!.Nombre, r.Cantidad, r.Descripcion, r.Estado, r.SolicitanteUserId, r.SolicitanteNombre));
            Assert.Equal(new DateTimeOffset(2026, 12, 18, 12, 0, 0, TimeSpan.Zero), r.FechaNecesidad);
            Assert.Equal((await ctx.Items.SingleAsync()).Id, r.ItemId);
            Assert.Contains("392", r.Observaciones);
        }
        var envio = (await FilaAsync("A")).Envio!;
        Assert.Equal((400m, 392m, "Ana Prueba", RequerimientoEstado.Recibido, true), (envio.Cantidad, envio.Sugerida, envio.Quien, envio.Estado, envio.Abierta));

        // No se pide dos veces, y si uno de la lista no se puede, no se crea ninguno.
        Assert.Contains("ya se envi\u00f3", (await EnAsync(tenant, s => s.AprobarAsync(id, [new("B", 5), new("A", 3)], null, quien))).Mensaje);
        await using (var ctx = fixture.CreateContext(tenant)) { Assert.Equal((1, 1), (await ctx.RequerimientosCompra.CountAsync(), await ctx.PronosticoEnvios.CountAsync())); }

        // El libro dice cuanto se ha vendido desde entonces, y como le fue al pronostico.
        await VentasAsync(tenant, hist, [("A", new DateOnly(2026, 12, 10), 50m, null, null, null), ("A", new DateOnly(2026, 12, 11), 7m, null, null, null)]);
        var libro = (await EnAsync(tenant, s => s.LibroAsync(id)))!;
        Assert.Equal((12, 363d, 363d, false), (libro.Meses.Count, Math.Round(libro.Meses[^1].Predicho, 1), libro.Meses[^1].Real, libro.Meses[^1].Guardado));
        Assert.Equal(Fin, libro.Meses[^1].Mes);
        Assert.Equal((7m, 400m), (libro.Envios.Single().Vendido, libro.Envios.Single().Cantidad));
        Assert.Equal(["A", "B", "C"], libro.Calor.Select(y => y.Articulo));
        // El propio solo observa por defecto: se mide con los demas.
        Assert.Equal(["mez", "mm", "prop", "ses"], libro.Metodos.Select(y => y.Id).Order());

        // La prueba con el anio pasado: A pierde ventas comprando como antes, y con el pronostico casi nada.
        var prueba = (await EnAsync(tenant, s => s.ProbarAsync(id)))!;
        Assert.Equal((12, 3, false, new DateOnly(2025, 12, 1)), (prueba.Meses.Count, prueba.Articulos, prueba.EnDinero, prueba.Desde));
        Assert.Equal(363, prueba.Meses[0].Vendido, 3);

        // Ya llego: se puede volver a pedir. Tambien si en Compras lo cierran.
        Assert.True((await EnAsync(tenant, s => s.LiberarAsync(id, "A"))).Ok);
        Assert.False((await EnAsync(tenant, s => s.LiberarAsync(id, "A"))).Ok);
        Assert.Null((await FilaAsync("A")).Envio);
        Assert.True((await EnAsync(tenant, s => s.AprobarAsync(id, [new("A", 10), new("B", 2.5m)], null, quien))).Ok);
        await using (var ctx = fixture.CreateContext(tenant))
        {
            Assert.Equal((3, 1), (await ctx.RequerimientosCompra.CountAsync(), await ctx.RequerimientoOrigenes.CountAsync()));
            await ctx.RequerimientosCompra.Where(r => r.Cantidad == 2.5m).ExecuteUpdateAsync(s => s.SetProperty(r => r.Estado, RequerimientoEstado.Cerrado));
        }
        Assert.NotNull((await FilaAsync("A")).Envio);
        Assert.Null((await FilaAsync("B")).Envio);
    }

    [Fact]
    public async Task El_libro_toma_lo_que_se_habia_guardado_antes()
    {
        var (tenant, hist) = await HistoricoAsync([.. Meses("A", 60, i => i == 59 ? 150 : 100)]);
        var id = await ModeloAsync(tenant, hist, e => e.Metodos = ["mm", "ses"]);
        // Se calculo cuando noviembre todavia no habia pasado.
        await CambiarAsync(tenant, hist, h => h.Hasta = new DateOnly(2026, 10, 31));
        await CalcularAsync(tenant, id);
        await CambiarAsync(tenant, hist, h => h.Hasta = new DateOnly(2026, 11, 30));
        await CalcularAsync(tenant, id);
        var l = (await EnAsync(tenant, s => s.LibroAsync(id)))!.Meses;
        Assert.Equal((Fin, 150d, true, 33d), (l[^1].Mes, l[^1].Real, l[^1].Guardado, Math.Round(l[^1].Error!.Value)));
        Assert.Equal(100, l[^1].Predicho, 1);
        Assert.All(l.Take(l.Count - 1), m => Assert.False(m.Guardado));
        Assert.Equal(12, l.Count);
    }

    [Fact]
    public async Task Programado_se_encola_una_vez_y_espera_la_carga()
    {
        var (tenant, hist) = await HistoricoAsync([.. Meses("A", 30, _ => 10)]);
        var id = await ModeloAsync(tenant, hist);
        Assert.True((await EnAsync(tenant, s => s.ProgramarAsync(id, new(PronosticoCada.Dia, 0, new(5, 12)), true, null))).Ok);
        Assert.Equal(new DateTimeOffset(2026, 12, 12, 10, 12, 0, TimeSpan.Zero), (await EnAsync(tenant, s => s.ObtenerAsync(id)))!.ProximaAt);
        Assert.DoesNotContain((tenant, id), await CalculadorAsync(null, c => c.VencidosAsync()));

        var manana = Ahora.AddDays(1);
        Assert.Contains((tenant, id), await CalculadorAsync(null, c => c.VencidosAsync(), manana));
        Guid carga;
        await using (var ctx = fixture.CreateContext(tenant))
        {
            var x = new HistoricoCarga { TenantId = tenant, ContainerId = hist, Nombre = "ventas.csv", Estado = HistoricoCargaEstado.Cargando };
            ctx.HistoricoCargas.Add(x);
            await ctx.SaveChangesAsync();
            carga = x.Id;
        }
        await CalculadorAsync(tenant, c => c.EncolarVencidoAsync(id), manana);
        Assert.Empty(await EnAsync(tenant, s => s.CorridasAsync(id)));

        await using (var ctx = fixture.CreateContext(tenant)) { await ctx.HistoricoCargas.Where(x => x.Id == carga).ExecuteUpdateAsync(s => s.SetProperty(x => x.Estado, HistoricoCargaEstado.Lista)); }
        await CalculadorAsync(tenant, c => c.EncolarVencidoAsync(id), manana);
        await CalculadorAsync(tenant, c => c.EncolarVencidoAsync(id), manana);
        var corrida = Assert.Single(await EnAsync(tenant, s => s.CorridasAsync(id)));
        Assert.Equal((PronosticoCorridaOrigen.Programada, PronosticoCorridaEstado.EnCola), (corrida.Origen, corrida.Estado));
        Assert.Equal(new DateTimeOffset(2026, 12, 13, 10, 12, 0, TimeSpan.Zero), (await EnAsync(tenant, s => s.ObtenerAsync(id)))!.ProximaAt);
        Assert.Contains((tenant, corrida.Id), await CalculadorAsync(null, c => c.PendientesAsync()));
        Assert.False((await EnAsync(tenant, s => s.CalcularAsync(id, null))).Ok); // ya hay uno en la fila

        // El servidor se apaga a mitad: se repite una vez; la segunda se da por fallida.
        foreach (var espera in new[] { PronosticoCorridaEstado.EnCola, PronosticoCorridaEstado.Fallida })
        {
            await using (var ctx = fixture.CreateContext(tenant))
            {
                await ctx.PronosticoCorridas.Where(x => x.Id == corrida.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Estado, PronosticoCorridaEstado.Calculando).SetProperty(x => x.Intentos, x => x.Intentos + 1).SetProperty(x => x.LatidoAt, Ahora.AddMinutes(-20)));
            }
            await CalculadorAsync(null, c => c.RecuperarAsync());
            Assert.Equal(espera, (await EnAsync(tenant, s => s.CorridaAsync(corrida.Id)))!.Value.Corrida.Estado);
        }
    }

    [Fact]
    public async Task Los_campos_propios_se_guardan_y_se_revisan()
    {
        var (tenant, hist) = await HistoricoAsync([.. Meses("A", 30, _ => 10)]);
        var id = await ModeloAsync(tenant, hist);
        await CalcularAsync(tenant, id);
        PronosticoCampo nota = new() { Clave = "nota", Nombre = "Nota", Tipo = CampoTipo.Texto }, lista = new() { Clave = "color", Nombre = "Color", Tipo = CampoTipo.Lista, Opciones = ["Rojo", "Azul"] };
        PronosticoCampo calc = new() { Clave = "doble", Nombre = "Doble", Formula = "{ultimos_12} * 2" };
        Assert.True((await EnAsync(tenant, s => s.GuardarCamposAsync(id, [nota, lista, calc]))).Ok);
        Assert.Contains("Doble: No existe", (await EnAsync(tenant, s => s.GuardarCamposAsync(id, [nota, new() { Clave = "doble", Nombre = "Doble", Formula = "{nada}" }]))).Mensaje);
        Assert.False((await EnAsync(tenant, s => s.GuardarCamposAsync(id, [new() { Clave = "articulo", Nombre = "x", Tipo = CampoTipo.Texto }]))).Ok);

        Assert.True((await EnAsync(tenant, s => s.EscribirAsync(id, "A", "nota", " hola "))).Ok);
        Assert.True((await EnAsync(tenant, s => s.EscribirAsync(id, "A", "color", "Rojo"))).Ok);
        Assert.False((await EnAsync(tenant, s => s.EscribirAsync(id, "A", "color", "Verde"))).Ok);
        Assert.False((await EnAsync(tenant, s => s.EscribirAsync(id, "A", "doble", "3"))).Ok);
        var t = (await EnAsync(tenant, s => s.TablaAsync(id)))!;
        Assert.Equal((3, "hola", "Rojo"), (t.Campos.Count, t.Valores[("A", "nota")], t.Valores[("A", "color")]));
        Assert.Equal(240d, PronosticoCampos.Calcular(1, (k, i) => PronosticoColumnas.Valor(t.Filas[i], k), t.Campos, t.Hoy)["doble"][0]);

        // Los valores siguen ahi despues de otro calculo, y se van con su campo.
        await CalcularAsync(tenant, id);
        Assert.Equal(2, (await EnAsync(tenant, s => s.TablaAsync(id)))!.Valores.Count);
        Assert.True((await EnAsync(tenant, s => s.EscribirAsync(id, "A", "color", ""))).Ok);
        Assert.True((await EnAsync(tenant, s => s.GuardarCamposAsync(id, [calc]))).Ok);
        Assert.Empty((await EnAsync(tenant, s => s.TablaAsync(id)))!.Valores);
    }

    [Fact]
    public async Task Otra_empresa_no_ve_ni_toca_nada()
    {
        var (tenant, hist) = await HistoricoAsync([.. Meses("A", 30, _ => 10)]);
        var id = await ModeloAsync(tenant, hist);
        var c = await CalcularAsync(tenant, id);
        var (ajeno, _) = await HistoricoAsync([.. Meses("Z", 30, _ => 10)]);

        Assert.Empty(await EnAsync(ajeno, s => s.ListarAsync()));
        Assert.Empty(await EnAsync(ajeno, s => s.CorridasAsync(null)));
        Assert.Empty(await EnAsync(ajeno, s => s.MetodosAsync(id, "A")));
        Assert.Null(await EnAsync(ajeno, s => s.ObtenerAsync(id)));
        Assert.Null(await EnAsync(ajeno, s => s.TablaAsync(id)));
        Assert.Null(await EnAsync(ajeno, s => s.CorridaAsync(c.Id)));
        Assert.False((await EnAsync(ajeno, s => s.CalcularAsync(id, null))).Ok);
        Assert.False((await EnAsync(ajeno, s => s.CancelarAsync(c.Id))).Ok);
        Assert.False((await EnAsync(ajeno, s => s.EliminarAsync(id, Guid.Empty))).Ok);
        Assert.False((await EnAsync(ajeno, s => s.ProgramarAsync(id, null, true, null))).Ok);
        Assert.False((await EnAsync(ajeno, s => s.GuardarCamposAsync(id, []))).Ok);
        Assert.False((await EnAsync(ajeno, s => s.EscribirAsync(id, "A", "x", "1"))).Ok);
        Assert.False((await EnAsync(ajeno, s => s.ElegirAsync(id, "A", "sn", null))).Ok);
        Assert.False((await EnAsync(ajeno, s => s.ImportanciaAsync(id, 98, 95, 90, new Dictionary<string, string?> { ["A"] = "C" }))).Ok);
        Assert.False((await EnAsync(ajeno, s => s.CorregirAsync(id, "A", new(3, 5, "Otro")))).Ok);
        Assert.False((await EnAsync(ajeno, s => s.AprobarAsync(id, [new("A", 5)], null, null))).Ok);
        Assert.Null(await EnAsync(ajeno, s => s.LibroAsync(id)));
        Assert.Null(await EnAsync(ajeno, s => s.InformeAsync(id)));
        Assert.False((await EnAsync(ajeno, s => s.ComoSeCompraAsync(id, "A", true))).Ok);
        Assert.Null(await EnAsync(ajeno, s => s.ProbarAsync(id)));
        Assert.True((await EnAsync(tenant, s => s.AprobarAsync(id, [new("A", 5)], null, null))).Ok);
        Assert.False((await EnAsync(ajeno, s => s.LiberarAsync(id, "A"))).Ok);
        await using (var de = fixture.CreateContext(ajeno))
        {
            Assert.Equal((0, 0, 0), (await de.RequerimientosCompra.CountAsync(), await de.PronosticoEnvios.CountAsync(), await de.PronosticoArticulos.CountAsync()));
        }
        // Ni puede armar un modelo con las ventas de otro.
        Assert.Contains("de d\u00f3nde salen", (await EnAsync(ajeno, s => s.GuardarAsync(Edit(hist)))).Mensaje);

        // Y al borrarlo, su dueno tampoco lo vuelve a ver, pero no se pierde de la base.
        Assert.True((await EnAsync(tenant, s => s.EliminarAsync(id, Guid.Empty))).Ok);
        Assert.Empty(await EnAsync(tenant, s => s.ListarAsync()));
        Assert.Empty(await EnAsync(tenant, s => s.CorridasAsync(null)));
        await using var ctx = fixture.CreateContext(tenant);
        Assert.True((await ctx.PronosticoModelos.IgnoreQueryFilters().SingleAsync(m => m.Id == id)).IsDeleted);
    }

    // ---- Ola 6 (ADR-0237): cada negocio con sus avisos ----

    [Fact]
    public async Task Presupuesto_y_produccion_se_comparan_con_lo_que_escribe_una_persona()
    {
        var (tenant, hist) = await HistoricoAsync([.. Meses("ARRIENDO", 36, _ => 100), .. Meses("NOMINA", 36, _ => 100)]);
        Guid exist;
        await using (var ctx = fixture.CreateContext(tenant)) { exist = (await Exist(ctx, tenant).CrearAsync("Existencias")).Id!.Value; }
        // El presupuesto no se compara con existencias, aunque se las pongan.
        var pre = await ModeloAsync(tenant, hist, e => { e.Tipo = PronosticoTipo.Presupuesto; e.Opciones = PronosticoOpciones.Ejemplo(PronosticoTipo.Presupuesto); e.ExistenciaId = exist; e.Metodos = ["mm", "ses"]; });
        Assert.Null((await EnAsync(tenant, s => s.ObtenerAsync(pre)))!.ExistenciaId);
        Assert.Equal(0, (await CalcularAsync(tenant, pre)).Resumen!.Atencion);
        var t = (await EnAsync(tenant, s => s.TablaAsync(pre)))!;
        Assert.Equal((PronosticoTipo.Presupuesto, 8d), (t.Tipo, t.Opciones.Aviso2));
        Assert.All(t.Filas, f => Assert.Equal("Sin presupuesto", f.Estado.Texto));

        Assert.True((await EnAsync(tenant, s => s.CorregirAsync(pre, "ARRIENDO", new(Meta: 1000)))).Ok);
        Assert.True((await EnAsync(tenant, s => s.CorregirAsync(pre, "NOMINA", new(Meta: 1300)))).Ok);
        t = (await EnAsync(tenant, s => s.TablaAsync(pre)))!;
        var (a, n) = (t.Filas.Single(f => f.Articulo == "ARRIENDO"), t.Filas.Single(f => f.Articulo == "NOMINA"));
        Assert.Equal((1000m, 20d, "Se pasa"), (a.Meta, a.Diferencia, a.Estado.Texto)); // 1.200 previsto contra 1.000 aprobado
        Assert.Equal(("En l\u00ednea", 1300m), (n.Estado.Texto, n.Corregido.Meta));
        Assert.Equal("ARRIENDO", t.Filas[0].Articulo); // lo que se pasa va primero
        Assert.Equal(1, (await EnAsync(tenant, s => s.CorridasAsync(pre, 1)))[0].Resumen!.Atencion); // la tarjeta lo cuenta sin recalcular
        Assert.False((await EnAsync(tenant, s => s.CorregirAsync(pre, "NOMINA", new(Meta: -5)))).Ok);

        // Produccion: el proximo mes contra la capacidad del mes.
        var pro = await ModeloAsync(tenant, hist, e => { e.Tipo = PronosticoTipo.Produccion; e.Metodos = ["mm", "ses"]; });
        await CalcularAsync(tenant, pro);
        Assert.True((await EnAsync(tenant, s => s.CorregirAsync(pro, "ARRIENDO", new(Meta: 90)))).Ok);
        Assert.True((await EnAsync(tenant, s => s.CorregirAsync(pro, "NOMINA", new(Meta: 250)))).Ok);
        var filas = (await EnAsync(tenant, s => s.TablaAsync(pro)))!.Filas;
        Assert.Equal(("No alcanza", 111.1), filas.Single(f => f.Articulo == "ARRIENDO") is var x ? (x.Estado.Texto, x.Uso) : default);
        Assert.Equal(("Capacidad libre", 40d), filas.Single(f => f.Articulo == "NOMINA") is var y ? (y.Estado.Texto, y.Uso) : default);
    }

    [Fact]
    public async Task Medicamentos_por_lote_y_lo_que_se_venceria()
    {
        var (tenant, hist) = await HistoricoAsync([.. Meses("AMOXI", 36, _ => 30)]);
        Guid exist;
        await using (var ctx = fixture.CreateContext(tenant))
        {
            exist = (await Exist(ctx, tenant).CrearAsync("Farmacia")).Id!.Value;
            var ruta = HistoricoArchivos.NuevaRuta();
            await File.WriteAllLinesAsync(ruta, ["Articulo;Bodega;Lote;Vencimiento;Stock", "AMOXI;Central;L1;2027-01-01;50", "AMOXI;Central;L2;2027-06-01;100"]);
            var mapeo = new ExistenciaMapeo { Columnas = ExistenciaPapeles.Sugerir(["Articulo", "Bodega", "Lote", "Vencimiento", "Stock"]) };
            Assert.Equal(("Lote", "Vencimiento"), (mapeo.Columnas["lote"], mapeo.Columnas["vence"]));
            var r = await Exist(ctx, tenant).CargarAsync(exist, ruta, mapeo);
            Assert.Equal((true, 2), (r.Ok, r.Nuevas)); // un renglon por lote
            r = await Exist(ctx, tenant).CargarAsync(exist, ruta, mapeo);
            Assert.Equal((2, 0), (r.Actualizadas, r.Nuevas));
        }
        var id = await ModeloAsync(tenant, hist, e => { e.Tipo = PronosticoTipo.Medicamentos; e.ExistenciaId = exist; e.Metodos = ["mm", "ses"]; });
        await CalcularAsync(tenant, id);
        var f = Assert.Single((await EnAsync(tenant, s => s.TablaAsync(id)))!.Filas);
        // Del 11 al 31 de diciembre se venden 20,3 del lote L1: se vencerian 29,7. Lo que sirve: 120,3.
        Assert.Equal((150m, 2, new DateOnly(2027, 1, 1), "Por vencer"), (f.Existencias, f.Lotes.Count, f.Vence, f.Estado.Texto));
        Assert.Equal(29.68m, f.Vencera);
        Assert.Equal(120.32m, f.Compra!.Disponible);
    }

    [Fact]
    public async Task El_informe_de_compra_junta_todo_y_respeta_lo_que_decide_una_persona()
    {
        var (tenant, hist) = await HistoricoAsync([.. Meses("TUBO", 36, i => 20 + i % 5), .. Meses("BROCA", 36, i => i < 20 ? 5 : 0), .. Meses("SIN LISTA", 36, _ => 10)]);
        Guid exist;
        await using (var ctx = fixture.CreateContext(tenant))
        {
            exist = (await Exist(ctx, tenant).CrearAsync("Bodega")).Id!.Value;
            var ruta = HistoricoArchivos.NuevaRuta();
            string[] cols = ["Articulo", "Bodega", "Stock", "En camino", "Llega", "Orden de compra"];
            await File.WriteAllLinesAsync(ruta, [string.Join(';', cols), "TUBO;Norte;1;4;2026-12-20;OC-77", "TUBO;Sur;1;6;;", "BROCA;Norte;40;0;;"]);
            var mapeo = new ExistenciaMapeo { Columnas = ExistenciaPapeles.Sugerir(cols) };
            Assert.Equal("Orden de compra", mapeo.Columnas["documento"]);
            Assert.True((await Exist(ctx, tenant).CargarAsync(exist, ruta, mapeo)).Ok);
        }
        var id = await ModeloAsync(tenant, hist, e => e.ExistenciaId = exist);
        Assert.Null(await EnAsync(tenant, s => s.InformeAsync(id))); // todavia no se calcula
        await CalcularAsync(tenant, id);
        Assert.True((await EnAsync(tenant, s => s.CorregirAsync(id, "TUBO", new(Entrega: 12, Costo: 1000, Empaque: 12) { Minimo = 500 }))).Ok);
        Assert.Contains("pedido m\u00ednimo", (await EnAsync(tenant, s => s.CorregirAsync(id, "TUBO", new() { Minimo = 0 }))).Mensaje);

        var d = (await EnAsync(tenant, s => s.InformeAsync(id)))!;
        Assert.Equal((3, new DateOnly(2026, 12, 1)), (d.Articulos.Count, d.Primero));
        var tubo = d.Articulos.Single(a => a.Codigo == "TUBO");
        Assert.Equal([new(4, new DateOnly(2026, 12, 20), "OC-77"), new PronosticoCamino(6, null, null)], tubo.Camino);
        Assert.Equal((2m, 10m, 504m), (tubo.Hay, tubo.Viene, tubo.Sugerida)); // el minimo de 500, en empaques de 12
        Assert.InRange(tubo.Metodos.Count, 2, InformeCompra.TopeMetodos);
        Assert.Equal("mez", tubo.Metodos[0].Id); // el que se usa va primero
        Assert.All(tubo.Metodos.Skip(1), m => Assert.Equal((12, d.Oculto), (m.P.Length, m.Ciegas!.Length)));
        Assert.All(tubo.Metodos, m => Assert.Contains(d.Metodos, x => x.Id == m.Id));

        // El informe dice lo mismo que la tabla del modelo.
        var l = InformeCompra.Calcular(d);
        var filas = (await EnAsync(tenant, s => s.TablaAsync(id)))!.Filas;
        Assert.All(l, x => Assert.Equal(filas.Single(f => f.Articulo == x.A.Codigo).Compra?.Sugerida, x.Sugerida));
        Assert.Equal(("quieto", "Sin venta", 0m), (l.Single(x => x.A.Codigo == "BROCA").Estado, filas.Single(f => f.Articulo == "BROCA").Estado.Texto, l.Single(x => x.A.Codigo == "BROCA").Sugerida!.Value));
        Assert.Equal(("sinhay", null), (l.Single(x => x.A.Codigo == "SIN LISTA").Estado, l.Single(x => x.A.Codigo == "SIN LISTA").Sugerida));

        // Cambiar como se compra no toca lo demas que se corrigio.
        Assert.True((await EnAsync(tenant, s => s.ComoSeCompraAsync(id, "TUBO", true))).Ok);
        var f = (await EnAsync(tenant, s => s.TablaAsync(id)))!.Filas.Single(x => x.Articulo == "TUBO");
        Assert.Equal((12, 1000m, 12m, 500m, 0m), (f.Entrega, f.Costo, f.Empaque, f.Minimo, f.Compra!.Sugerida));
        Assert.Equal("contra", InformeCompra.Calcular((await EnAsync(tenant, s => s.InformeAsync(id)))!).Single(x => x.A.Codigo == "TUBO").Estado);
        // Lo que ya se pidio no se vuelve a pedir.
        Assert.True((await EnAsync(tenant, s => s.AprobarAsync(id, [new("TUBO", 24)], null, null))).Ok);
        var ya = InformeCompra.Calcular((await EnAsync(tenant, s => s.InformeAsync(id)))!).Single(x => x.A.Codigo == "TUBO");
        Assert.Equal((24m, new DateOnly(2026, 12, 11), 0m), (ya.A.Pedido, ya.A.PedidoEl, ya.Cantidad));
    }

    [Fact]
    public async Task Ferreteria_por_empaque_y_ropa_por_talla()
    {
        var (tenant, hist) = await HistoricoAsync([.. Meses("TUBO", 36, _ => 23), .. Meses("BROCA", 36, _ => 5), .. Meses("CAM/S", 36, _ => 10), .. Meses("CAM/M", 36, _ => 10)]);
        Guid exist;
        await using (var ctx = fixture.CreateContext(tenant))
        {
            exist = (await Exist(ctx, tenant).CrearAsync("Bodega")).Id!.Value;
            var ruta = HistoricoArchivos.NuevaRuta();
            await File.WriteAllLinesAsync(ruta, ["Articulo;Stock", "TUBO;0", "BROCA;40", "CAM/S;0", "CAM/M;100"]);
            Assert.True((await Exist(ctx, tenant).CargarAsync(exist, ruta, new ExistenciaMapeo { Columnas = ExistenciaPapeles.Sugerir(["Articulo", "Stock"]) })).Ok);
        }
        // La broca no se vende desde enero de 2025: es dinero quieto.
        await VentasAsync(tenant, hist, [("TUBO", new DateOnly(2026, 11, 20), 23m, 1000m, null, null), ("BROCA", new DateOnly(2025, 1, 10), 5m, 8000m, null, null)]);
        var fer = await ModeloAsync(tenant, hist, e => { e.Tipo = PronosticoTipo.Ferreteria; e.ExistenciaId = exist; e.Metodos = ["mm", "ses"]; });
        await CalcularAsync(tenant, fer);
        var antes = (await EnAsync(tenant, s => s.TablaAsync(fer)))!.Filas.Single(f => f.Articulo == "TUBO").Compra!.Sugerida!.Value;
        Assert.True((await EnAsync(tenant, s => s.CorregirAsync(fer, "TUBO", new(Empaque: 25)))).Ok);
        Assert.True((await EnAsync(tenant, s => s.CorregirAsync(fer, "BROCA", new(Costo: 8000)))).Ok);
        var filas = (await EnAsync(tenant, s => s.TablaAsync(fer)))!.Filas;
        var (tubo, broca) = (filas.Single(f => f.Articulo == "TUBO"), filas.Single(f => f.Articulo == "BROCA"));
        Assert.Equal(Math.Ceiling(antes / 25) * 25, tubo.Compra!.Sugerida);
        Assert.Equal((true, "Sin movimiento", 0m, 320000m), (broca.Quieto, broca.Estado.Texto, broca.Compra!.Sugerida, broca.EnBodega));

        // Ropa: la camisa tiene 100 en M y nada en S. La referencia alcanza: falta repartir tallas.
        var rop = await ModeloAsync(tenant, hist, e => { e.Tipo = PronosticoTipo.Ropa; e.ExistenciaId = exist; e.Metodos = ["mm", "ses"]; });
        await CalcularAsync(tenant, rop);
        filas = (await EnAsync(tenant, s => s.TablaAsync(rop)))!.Filas;
        Assert.Equal(("CAM", "Faltan tallas"), filas.Single(f => f.Articulo == "CAM/S") is var s1 ? (s1.Referencia, s1.Estado.Texto) : default);
        Assert.Equal("Rebajar", filas.Single(f => f.Articulo == "CAM/M").Estado.Texto); // 100 alcanzan para 10 meses
    }

    [Fact]
    public async Task Lo_que_no_sirve_se_dice_al_guardar()
    {
        var (tenant, hist) = await HistoricoAsync([.. Meses("A", 30, _ => 10)]);
        async Task MalAsync(string parte, Action<PronosticoModeloEdit> cambio)
        {
            var e = Edit(hist);
            cambio(e);
            var r = await EnAsync(tenant, s => s.GuardarAsync(e));
            Assert.False(r.Ok);
            Assert.Contains(parte, r.Mensaje);
        }
        await MalAsync("nombre", e => e.Nombre = " ");
        await MalAsync("dos m\u00e9todos", e => e.Metodos = ["mm", "inventado"]);
        await MalAsync("a 5 a\u00f1os", e => e.Anios = 9);
        await MalAsync("a 24 meses", e => e.Oculto = 2);
        await MalAsync("lo que sobra", e => e.SobraDias = 0);
        await MalAsync("entrega", e => e.DiasEntrega = 400);
        await MalAsync("mayor que", e => { e.Tipo = PronosticoTipo.Presupuesto; e.Opciones = new() { Aviso1 = 8, Aviso2 = 3 }; });
        await MalAsync("Elige qu", e => e.Tipo = (PronosticoTipo)99);
        await MalAsync("existencias", e => e.ExistenciaId = Guid.NewGuid());
        await MalAsync("a la que se avisa", e => e.AvisarA = Guid.NewGuid());
        await MalAsync("ya no existe", e => e.Id = Guid.NewGuid());
    }

    // ---- Apoyo ----

    private static PronosticoMetodo Metodo(string id, Func<double[], int, MetodoResultado> f) => PronosticoMetodos.De(id)! with { Calcular = f };

    /// <summary>Los ultimos meses completos de un articulo.</summary>
    [Fact]
    public async Task El_modelo_propio_aprende_con_todos_y_solo_se_usa_donde_acierta_mas()
    {
        // 60 articulos inventados de 4 anios: diciembre vende el doble y cada uno tiene su nivel.
        var r = new Random(11);
        var (tenant, hist) = await HistoricoAsync(Enumerable.Range(0, 60).SelectMany(a =>
        {
            var nivel = 30 + r.Next(150);
            return Meses($"ART-{a:00}", 48, i => (int)Math.Round(nivel * (Fin.AddMonths(i - 47).Month == 12 ? 2 : 1) * (0.8 + r.NextDouble() * 0.4)));
        }).ToList());
        var compite = await ModeloAsync(tenant, hist, e => { e.Metodos = ["mm", "ses", "sn"]; e.Opciones = new() { Propio = PronosticoPropioModo.Compite }; });
        var c = await CalcularAsync(tenant, compite);
        var p = c.Resumen!.Propio!;
        Assert.Null(p.NoAlcanza);
        Assert.Equal((PronosticoPropioModo.Compite, 60, 60), (p.Modo, p.Articulos, p.Total));
        Assert.Equal(81, p.Curva.Length);
        Assert.True(p.Comparados > 0 && p.Gana <= p.Comparados && p.Usa <= p.Gana + p.Comparados);
        Assert.NotNull(p.Error);
        var t = (await EnAsync(tenant, s => s.TablaAsync(compite)))!;
        Assert.Equal(p.Usa, t.Filas.Count(f => f.Metodo == PronosticoPropio.Id));
        var (corrida, _, avance) = (await EnAsync(tenant, s => s.CorridaAsync(c.Id)))!.Value;
        Assert.Contains(avance!.Carriles, x => x.Id == PronosticoPropio.Id && x.Error is not null);
        Assert.Contains("modelo propio", string.Join(" ", (await EnAsync(tenant, s => s.CorridaAsync(corrida.Id)))!.Value.Bitacora.Select(b => b.Texto)), StringComparison.OrdinalIgnoreCase);

        // Apagado: no se entrena, no se anota y no compite.
        Assert.True((await EnAsync(tenant, s => s.PropioAsync(compite, PronosticoPropioModo.Apagado))).Ok);
        Assert.Equal(PronosticoPropioModo.Apagado, (await EnAsync(tenant, s => s.ObtenerAsync(compite)))!.Opciones.Propio);
        var c2 = await CalcularAsync(tenant, compite);
        Assert.Null(c2.Resumen!.Propio);
        Assert.DoesNotContain((await EnAsync(tenant, s => s.TablaAsync(compite)))!.Filas, f => f.Metodo == PronosticoPropio.Id);
        Assert.False((await EnAsync(tenant, s => s.PropioAsync(compite, (PronosticoPropioModo)9))).Ok);
    }

    [Fact]
    public async Task Un_escenario_que_pasa_si_no_cambia_el_pronostico_y_se_guarda_en_el_modelo()
    {
        var (tenant, hist) = await HistoricoAsync([.. Meses("A", 36, _ => 100), .. Meses("B", 36, i => 50 + i)]);
        var modelo = await ModeloAsync(tenant, hist, e => e.Metodos = ["mm", "ses"]);
        await CalcularAsync(tenant, modelo);
        var antes = (await EnAsync(tenant, s => s.TablaAsync(modelo)))!.Filas.Select(f => f.Proximos12).ToList();

        var mas = new PronosticoQueSi("", 20, 15, PronosticoDemanda.Esperada);
        var c = (await EnAsync(tenant, s => s.QueSiAsync(modelo, [PronosticoQueSi.Hoy, mas, mas with { Ventas = -50 }])))!;
        Assert.Equal(3, c.Count);
        Assert.InRange(c[1].Unidades, c[0].Unidades * 1.2m - 1, c[0].Unidades * 1.2m + 1);
        Assert.True(c[2].Unidades < c[0].Unidades);
        Assert.Null(await EnAsync(tenant, s => s.QueSiAsync(modelo, [mas with { Nombre = "x", Ventas = 300 }])));

        // Guardar sin nombre lo nombra con lo que cambia; editar el modelo en el asistente no lo borra.
        Assert.True((await EnAsync(tenant, s => s.GuardarQueSiAsync(modelo, mas))).Ok);
        Assert.False((await EnAsync(tenant, s => s.GuardarQueSiAsync(modelo, mas with { Dias = 99 }))).Ok);
        var m = (await EnAsync(tenant, s => s.ObtenerAsync(modelo)))!;
        Assert.Equal("Ventas +20%, Entrega 15 d\u00edas m\u00e1s", m.Opciones.Escenarios.Single().Nombre);
        var e = m.Editar();
        e.Opciones = e.Opciones with { Escenarios = [], Propio = PronosticoPropioModo.Apagado };
        Assert.True((await EnAsync(tenant, s => s.GuardarAsync(e))).Ok);
        m = (await EnAsync(tenant, s => s.ObtenerAsync(modelo)))!;
        Assert.Single(m.Opciones.Escenarios);
        Assert.Equal(PronosticoPropioModo.Observa, m.Opciones.Propio);

        Assert.False((await EnAsync(tenant, s => s.BorrarQueSiAsync(modelo, 5))).Ok);
        Assert.True((await EnAsync(tenant, s => s.BorrarQueSiAsync(modelo, 0))).Ok);
        Assert.Empty((await EnAsync(tenant, s => s.ObtenerAsync(modelo)))!.Opciones.Escenarios);
        Assert.Equal(antes, (await EnAsync(tenant, s => s.TablaAsync(modelo)))!.Filas.Select(f => f.Proximos12));
    }

    private static IEnumerable<HistoricoMes> Meses(string articulo, int cuantos, Func<int, int> cantidad)
        => Enumerable.Range(0, cuantos).Select(i => new HistoricoMes { Articulo = articulo, Mes = Fin.AddMonths(i - cuantos + 1), Cantidad = cantidad(i) });

    private static PronosticoModeloEdit Edit(Guid hist) => new() { Nombre = "Repuestos", HistoricoId = hist, Metodos = [.. PronosticoMetodos.Todos.Select(m => m.Id)] };

    private async Task<Guid> ModeloAsync(Guid tenant, Guid hist, Action<PronosticoModeloEdit>? cambio = null)
    {
        var e = Edit(hist);
        cambio?.Invoke(e);
        var r = await EnAsync(tenant, s => s.GuardarAsync(e));
        Assert.True(r.Ok, r.Mensaje);
        return r.Id!.Value;
    }

    private async Task<PronosticoCorridaDto> CalcularAsync(Guid tenant, Guid modelo, Func<IReadOnlyList<string>, IReadOnlyList<PronosticoMetodo>>? catalogo = null, Guid? quien = null)
    {
        var r = await EnAsync(tenant, s => s.CalcularAsync(modelo, quien));
        Assert.True(r.Ok, r.Mensaje);
        await CalculadorAsync(tenant, c => { if (catalogo is not null) { c.Catalogo = catalogo; } return c.ProcesarAsync(r.Id!.Value); });
        return (await EnAsync(tenant, s => s.CorridaAsync(r.Id!.Value)))!.Value.Corrida;
    }

    private async Task<(Guid Tenant, Guid Historico)> HistoricoAsync(IEnumerable<HistoricoMes> meses)
    {
        var tenant = Guid.CreateVersion7();
        var lista = meses.ToList();
        await using (var ctx = fixture.CreateContext(null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenant, Name = "Pronosticos " + tenant });
            await ctx.SaveChangesAsync();
        }
        Guid id;
        await using (var ctx = fixture.CreateContext(tenant)) { id = (await new HistoricoService(ctx, new Tenant1(tenant), new Reloj(Ahora)).CrearAsync("Ventas", Guid.Empty)).Id!.Value; }
        await using (var ctx = fixture.CreateContext(tenant))
        {
            foreach (var m in lista) { (m.TenantId, m.ContainerId, m.Registros, m.Valor) = (tenant, id, 1, m.Cantidad); }
            ctx.HistoricoMeses.AddRange(lista);
            ctx.HistoricoArticulos.AddRange(lista.GroupBy(m => m.Articulo).Select(g => new HistoricoArticulo { TenantId = tenant, ContainerId = id, Articulo = g.Key, Registros = g.Count(), Cantidad = g.Sum(m => m.Cantidad), Valor = g.Sum(m => m.Valor), Desde = g.Min(m => m.Mes), Hasta = g.Max(m => m.Mes) }));
            await ctx.SaveChangesAsync();
        }
        await CambiarAsync(tenant, id, h => (h.Registros, h.Desde, h.Hasta, h.CambioAt, h.ResumidoAt) = (lista.Count, lista.Min(m => m.Mes), lista.Max(m => m.Mes).AddMonths(1).AddDays(-1), Ahora, Ahora));
        return (tenant, id);
    }

    /// <summary>Ventas sueltas, con lo que traiga cada una.</summary>
    private async Task VentasAsync(Guid tenant, Guid hist, IEnumerable<(string Articulo, DateOnly Fecha, decimal Cantidad, decimal? Costo, string? Proveedor, int? Entrega)> ventas)
    {
        await using var ctx = fixture.CreateContext(tenant);
        ctx.HistoricoRegistros.AddRange(ventas.Select(v => new HistoricoRegistro { TenantId = tenant, ContainerId = hist, Clave = Guid.NewGuid().ToByteArray(), Documento = "F", Fecha = v.Fecha, Articulo = v.Articulo, Cantidad = v.Cantidad, Costo = v.Costo, Proveedor = v.Proveedor, DiasEntrega = v.Entrega }));
        await ctx.SaveChangesAsync();
    }

    private async Task CambiarAsync(Guid tenant, Guid hist, Action<HistoricoContenedor> cambio)
    {
        await using var ctx = fixture.CreateContext(tenant);
        cambio(await ctx.HistoricoContenedores.SingleAsync(h => h.ContainerId == hist));
        await ctx.SaveChangesAsync();
    }

    private async Task<(Guid TenantUser, Guid Platform)> PersonaAsync(Guid tenant)
    {
        await using var ctx = fixture.CreateContext(tenant);
        var p = new PlatformUser { Email = $"ana-{tenant:N}@pronosticos.test", DisplayName = "Ana Prueba", PasswordHash = "x" };
        var u = new TenantUser { TenantId = tenant, PlatformUserId = p.Id, Email = p.Email };
        ctx.PlatformUsers.Add(p);
        ctx.TenantUsers.Add(u);
        await ctx.SaveChangesAsync();
        return (u.Id, p.Id);
    }

    private async Task<T> EnAsync<T>(Guid tenant, Func<IPronosticoService, Task<T>> accion)
    {
        await using var ctx = fixture.CreateContext(tenant);
        return await accion(Servicio(ctx, tenant, Ahora));
    }

    private Task CalculadorAsync(Guid? tenant, Func<PronosticoCalculador, Task> accion, DateTimeOffset? ahora = null) => CalculadorAsync(tenant, async c => { await accion(c); return 0; }, ahora);

    private async Task<T> CalculadorAsync<T>(Guid? tenant, Func<PronosticoCalculador, Task<T>> accion, DateTimeOffset? ahora = null)
    {
        await using var ctx = fixture.CreateContext(tenant);
        var t = new Tenant1(tenant ?? Guid.Empty);
        var reloj = new Reloj(ahora ?? Ahora);
        return await accion(new PronosticoCalculador(ctx, fixture.CreateFactory(tenant), Servicio(ctx, t.TenantId!.Value, reloj.GetUtcNow()), new HistoricoResumen(ctx, new PostgresHistoricoStore(ctx, t), reloj),
            new ExistenciaService(ctx, t, reloj), new NotificationService(ctx), reloj, NullLogger<PronosticoCalculador>.Instance));
    }

    private static PronosticoService Servicio(EcorexDbContext ctx, Guid tenant, DateTimeOffset ahora) => new(ctx, new Tenant1(tenant), new ExistenciaService(ctx, new Tenant1(tenant), new Reloj(ahora)), new Reloj(ahora));

    private static ExistenciaService Exist(EcorexDbContext ctx, Guid tenant) => new(ctx, new Tenant1(tenant), new Reloj(Ahora));

    private sealed class Reloj(DateTimeOffset ahora) : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => ahora;
    }

    private sealed class Tenant1(Guid id) : ITenantContext
    {
        public Guid? TenantId { get; } = id;
        public Guid? UserId => null;
    }
}
