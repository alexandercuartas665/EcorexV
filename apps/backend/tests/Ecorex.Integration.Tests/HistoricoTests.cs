using System.Diagnostics;
using System.Globalization;
using Ecorex.Application.Common;
using Ecorex.Application.DataContainers;
using Ecorex.Application.Historicos;
using Ecorex.Domain.Entities;
using Ecorex.Infrastructure.Historicos;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;
using Xunit.Abstractions;

namespace Ecorex.Integration.Tests;

/// <summary>
/// Historico de gran volumen (ADR-0232, Pronosticos ola 1, casos CU-01 a CU-05): el total cuadra con el archivo, cargar dos
/// veces lo mismo no duplica, una parte que falla se repite sola, lo que no cabe se dice antes de guardar, y corregir un
/// periodo no toca el resto. En los dos motores, con su SQL propio (COPY / SqlBulkCopy).
/// </summary>
public abstract class HistoricoTestsBase(TenantIsolationDbFixture fixture, ITestOutputHelper salida)
{
    private const string Encabezado = "Fecha;Factura;Linea;Articulo;Cantidad;Cliente;Bodega;Precio";

    [Fact]
    public async Task El_total_cuadra_y_cargar_dos_veces_no_duplica()
    {
        var (tenant, id) = await CrearAsync();
        // 120.000 lineas: tres partes, la ultima incompleta. Dos lineas malas: se rechazan, no se adivinan.
        var lineas = Ventas(120_000).Append("2026-13-45;F9;1;A1;5;;;").Append("2026-01-05;F9;2;A1;12.5;;;").ToList();

        var c = await CargarAsync(tenant, id, lineas);
        Assert.Equal(HistoricoCargaEstado.Lista, c.Estado);
        Assert.Equal((120_002, 120_000, 0, 0, 2), (c.Leidos, c.Nuevos, c.Corregidos, c.Repetidos, c.Rechazados));
        Assert.Equal((3, 3), (c.PartesListas, c.PartesTotal));
        Assert.Contains(c.Revision!.Ejemplos, e => e.Linea == 120_002 && e.Motivo.Contains("fecha"));
        await TotalAsync(tenant, id, 120_000);

        var otra = await CargarAsync(tenant, id, lineas);
        Assert.Equal((0, 0, 120_000), (otra.Nuevos, otra.Corregidos, otra.Repetidos));
        await TotalAsync(tenant, id, 120_000);

        // Un registro cambia y llegan dos nuevos: solo eso se mueve.
        lineas[0] = "2025-01-01;F0;1;A0;999,5;Ana;Norte;1.500,25";
        var dia = await CargarAsync(tenant, id, [lineas[0], lineas[1], "2026-06-01;N1;1;A1;3;;;", "2026-06-01;N1;2;A1;4;;;"]);
        Assert.Equal((2, 1, 1), (dia.Nuevos, dia.Corregidos, dia.Repetidos));
        await using var ctx = fixture.CreateContext(tenant);
        var r = await ctx.HistoricoRegistros.SingleAsync(x => x.ContainerId == id && x.Documento == "F0-1");
        Assert.Equal((999.5m, 1500.25m, "Ana", new DateOnly(2025, 1, 1)), (r.Cantidad, r.Precio, r.Cliente, r.Fecha));
    }

    [Fact]
    public async Task Una_parte_que_falla_se_repite_y_una_carga_caida_se_retoma_donde_iba()
    {
        var (tenant, id) = await CrearAsync();
        var lineas = Ventas(120_000).ToList();

        // Falla una vez en la segunda parte: se repite sola y nadie lo nota.
        var c = await CargarAsync(tenant, id, lineas, llamada => llamada == 2);
        Assert.Equal((HistoricoCargaEstado.Lista, 120_000L), (c.Estado, c.Nuevos));

        // Falla siempre desde la segunda parte: la carga se detiene diciendo cual fue, con la primera ya guardada.
        var (tenant2, id2) = await CrearAsync();
        var caida = await CargarAsync(tenant2, id2, lineas, llamada => llamada > 1);
        Assert.Equal((HistoricoCargaEstado.Fallida, 1, 50_000L), (caida.Estado, caida.PartesListas, caida.Nuevos));
        Assert.Contains("parte 2 de 3", caida.Detalle);
        await TotalAsync(tenant2, id2, 50_000);

        await using (var ctx = fixture.CreateContext(tenant2)) { Assert.True((await Servicio(ctx, tenant2).ReanudarAsync(caida.Id)).Ok); }
        var lista = await ProcesarAsync(tenant2, caida.Id);
        Assert.Equal((HistoricoCargaEstado.Lista, 120_000L, 120_000L, 0L), (lista.Estado, lista.Leidos, lista.Nuevos, lista.Repetidos));
        await TotalAsync(tenant2, id2, 120_000);
    }

    [Fact]
    public async Task Lo_que_no_cabe_se_dice_antes_de_guardar_nada()
    {
        var (tenant, id) = await CrearAsync();
        await TopeAsync(tenant, id, 10);
        string[] lineas = [.. Enumerable.Range(1, 8).Select(i => $"2024-05-01;V{i};1;A;1;;;"), .. Enumerable.Range(1, 6).Select(i => $"2025-05-01;W{i};1;A;1;;;")];

        var (cargaId, rev) = await RevisarAsync(tenant, id, lineas);
        Assert.Equal((14L, 2025), (rev.Buenos, rev.AnioQueCabe(10)));
        await using (var ctx = fixture.CreateContext(tenant))
        {
            var r = await Servicio(ctx, tenant).ConfirmarAsync(cargaId, null);
            Assert.False(r.Ok);
            Assert.Contains("No caben 4", r.Mensaje);
            Assert.Equal(0, await ctx.HistoricoRegistros.CountAsync());
            Assert.True((await Servicio(ctx, tenant).ConfirmarAsync(cargaId, new DateOnly(2025, 1, 1))).Ok);
        }
        var c = await ProcesarAsync(tenant, cargaId);
        Assert.Equal((6L, 8L), (c.Nuevos, c.Fuera));

        // Recargar lo mismo mas 4 nuevos: parece que no cabe (6 + 10 > 10), pero 6 ya estan.
        var (otra, rev2) = await RevisarAsync(tenant, id, [.. lineas.Skip(8), .. Enumerable.Range(1, 4).Select(i => $"2025-06-01;X{i};1;A;1;;;")]);
        Assert.Equal(6, rev2.YaEstaban);
        await using (var ctx = fixture.CreateContext(tenant)) { Assert.True((await Servicio(ctx, tenant).ConfirmarAsync(otra, null)).Ok); }
        Assert.Equal(4, (await ProcesarAsync(tenant, otra)).Nuevos);
        await TotalAsync(tenant, id, 10);
    }

    [Fact]
    public async Task Corregir_un_periodo_no_toca_el_resto()
    {
        var (tenant, id) = await CrearAsync();
        await CargarAsync(tenant, id, ["2026-10-31;A;1;X;1;;;", "2026-11-01;B;1;X;2;;;", "2026-11-15;C;1;X;3;;;", "2026-11-30;D;1;X;4;;;", "2026-12-01;E;1;X;5;;;"]);

        // Noviembre de nuevo: B igual, C corregida, D ya no viene, F nueva; y una de diciembre que se ignora.
        var c = await CargarAsync(tenant, id, ["2026-11-01;B;1;X;2;;;", "2026-11-15;C;1;X;30;;;", "2026-11-20;F;1;X;6;;;", "2026-12-01;E;1;X;500;;;"],
            desde: new(2026, 11, 1), hasta: new(2026, 11, 30));
        Assert.Equal((1, 1, 1, 1, 1), (c.Nuevos, c.Corregidos, c.Repetidos, c.Fuera, c.Eliminados));
        await using var ctx = fixture.CreateContext(tenant);
        var todo = await ctx.HistoricoRegistros.Where(r => r.ContainerId == id).OrderBy(r => r.Fecha).Select(r => r.Documento + "=" + (int)r.Cantidad).ToListAsync();
        Assert.Equal(["A-1=1", "B-1=2", "C-1=30", "F-1=6", "E-1=5"], todo);

        Assert.Equal((3, 0L), (c.Revision!.EnPeriodo, c.Revision.Entran(null)));

        // Con un registro que no se entiende no se corrige: lo que el archivo no trae se borraria.
        var (mala, _) = await RevisarAsync(tenant, id, ["2026-11-01;B;1;X;dos;;;", "2026-11-02;G;1;X;1;;;"], new(2026, 11, 1), new(2026, 11, 30));
        Assert.False((await Servicio(ctx, tenant).ConfirmarAsync(mala, null)).Ok);
    }

    [Fact]
    public async Task Un_identificador_incompleto_se_nota()
    {
        var (tenant, id) = await CrearAsync();
        // Solo la factura, sin la linea: dos ventas distintas con el mismo identificador.
        var ruta = HistoricoArchivos.NuevaRuta();
        await File.WriteAllLinesAsync(ruta, ["Fecha;Factura;Articulo;Cantidad", "2026-01-01;F1;A;1", "2026-01-01;F1;B;2"]);
        var mapeo = HistoricoArchivo.Vistazo(ruta).Sugerido;
        Guid cargaId;
        await using (var ctx = fixture.CreateContext(tenant)) { cargaId = (await Servicio(ctx, tenant).IniciarAsync(id, "x.csv", ruta, mapeo, null, null)).Id!.Value; }
        var c = await ProcesarAsync(tenant, cargaId);
        Assert.Equal(1, c.Revision!.MismoDocumento);
        await using (var ctx = fixture.CreateContext(tenant)) { Assert.True((await Servicio(ctx, tenant).ConfirmarAsync(cargaId, null)).Ok); }
        c = await ProcesarAsync(tenant, cargaId);
        Assert.Equal((1, 1, 1), (c.Nuevos, c.Corregidos, c.Choques));
    }

    [Fact]
    public async Task Una_conexion_alimenta_el_Historico_sin_vaciarlo()
    {
        var (tenant, id) = await CrearAsync();
        await using (var ctx = fixture.CreateContext(tenant))
        {
            var s = await SesionAsync(ctx, tenant, id);
            await s.IngestChunkAsync([Fila("2026-01-01T00:00:00", "F1-1", "A", "2.5"), Fila("2026-01-02", "F1-2", "B", "1234.567"), Fila("ayer", "F1-3", "B", "1")], default);
            Assert.Equal((2, 0), (s.Inserted, s.Updated));
        }
        // Segunda corrida en modo Reemplazar: en un Historico corrige y agrega, nunca vacia.
        await using (var ctx = fixture.CreateContext(tenant))
        {
            var s = await SesionAsync(ctx, tenant, id);
            await s.IngestChunkAsync([Fila("2026-01-02", "F1-2", "B", "9"), Fila("2026-02-01", "F2-1", "C", "1")], default);
            Assert.Equal((1, 1, 0), (s.Inserted, s.Updated, s.Deleted));
        }
        await TotalAsync(tenant, id, 3);
        await using (var ctx = fixture.CreateContext(tenant))
        {
            var cargas = await Servicio(ctx, tenant).CargasAsync(id);
            Assert.Equal((3L, 2L, 1L), (cargas[1].Leidos, cargas[1].Nuevos, cargas[1].Rechazados));
            Assert.Contains("ayer", cargas[1].Detalle);
            var h = await ctx.HistoricoContenedores.SingleAsync(x => x.ContainerId == id);
            Assert.Equal((3L, new DateOnly(2026, 1, 1), new DateOnly(2026, 2, 1)), (h.Registros, h.Desde, h.Hasta));
            Assert.Equal(2.5m, (await ctx.HistoricoRegistros.SingleAsync(r => r.Documento == "F1-1")).Cantidad);
        }
        // Al llegar al tope la parte no entra, y se dice.
        await TopeAsync(tenant, id, 4);
        await using (var ctx = fixture.CreateContext(tenant))
        {
            var s = await SesionAsync(ctx, tenant, id);
            var ex = await Assert.ThrowsAsync<HistoricoException>(() => s.IngestChunkAsync([Fila("2026-03-01", "Z1", "A", "1"), Fila("2026-03-01", "Z2", "A", "1")], default));
            Assert.Contains("tope", ex.Message);
        }
        await TotalAsync(tenant, id, 3);
    }

    [Fact]
    public async Task Un_Historico_no_se_edita_por_filas_ni_lo_ve_otra_empresa()
    {
        var (tenant, id) = await CrearAsync();
        var (ajeno, _) = await CrearAsync();
        await CargarAsync(tenant, id, ["2026-01-01;A;1;X;1;;;"]);

        await using (var ctx = fixture.CreateContext(tenant))
        {
            var dc = new DataContainerService(ctx, new Tenant1(tenant));
            await Assert.ThrowsAsync<InvalidOperationException>(() => dc.SaveRowAsync(new SaveDataRowRequest(id, null, new Dictionary<Guid, string?>()), Guid.Empty));
            await Assert.ThrowsAsync<InvalidOperationException>(() => dc.ClearRowsAsync(id, Guid.Empty));
            var det = (await dc.GetAsync(id))!;
            var modelo = (await ctx.DataContainers.AsNoTracking().SingleAsync(c => c.Id == id)).ModelId!.Value;
            var sinFecha = det.Columns.Skip(1).Select(c => new SaveDataColumnInput(c.Id, c.Name, null, c.Type, c.SortOrder, c.IsRequired)).ToList();
            await Assert.ThrowsAsync<InvalidOperationException>(() => dc.SaveTableAsync(modelo, id, det.Name, null, 0, 0, sinFecha, Guid.Empty));
        }
        await using (var ctx = fixture.CreateContext(ajeno))
        {
            Assert.Equal(0, await ctx.HistoricoRegistros.CountAsync());
            Assert.Null(await Servicio(ctx, ajeno).ObtenerAsync(id));
            Assert.Equal(0, (await Almacen(ctx, ajeno).TotalesAsync(id)).Registros);
            var f = new HistoricoFila(new byte[16], "Z", new(2026, 1, 1), "A", 1, null, null, null, null, null, null, null);
            await Assert.ThrowsAsync<InvalidOperationException>(() => Almacen(ctx, ajeno).GuardarAsync(id, Guid.NewGuid(), [f], false));
            Assert.Equal(0, await Almacen(ctx, ajeno).BorrarFaltantesAsync(id, Guid.NewGuid(), new(2000, 1, 1), new(2100, 1, 1)));
        }
        await TotalAsync(tenant, id, 1);

        // Borrar la tabla se lleva sus registros y sus cargas.
        await using (var ctx = fixture.CreateContext(tenant))
        {
            Assert.True(await new DataContainerService(ctx, new Tenant1(tenant)).DeleteAsync(id, Guid.Empty));
            Assert.Equal((0, 0), (await ctx.HistoricoRegistros.CountAsync(), await ctx.HistoricoCargas.CountAsync()));
        }
    }

    /// <summary>Criterio de salida de la ola 1. Tarda minutos: solo con ECOREX_PRUEBA_VOLUMEN=5000000.</summary>
    [Fact]
    public async Task Volumen()
    {
        if (!int.TryParse(Environment.GetEnvironmentVariable("ECOREX_PRUEBA_VOLUMEN"), out var n)) { return; }
        var (tenant, id) = await CrearAsync();
        var reloj = Stopwatch.StartNew();
        var c = await CargarAsync(tenant, id, Ventas(n));
        salida.WriteLine($"Primera carga de {n:N0}: {reloj.Elapsed}. {c.Estado} nuevos={c.Nuevos:N0} {c.Detalle}");
        Assert.Equal((HistoricoCargaEstado.Lista, (long)n), (c.Estado, c.Nuevos));
        await TotalAsync(tenant, id, n);
        reloj.Restart();
        c = await CargarAsync(tenant, id, Ventas(n));
        salida.WriteLine($"Segunda carga: {reloj.Elapsed}. {c.Estado} nuevos={c.Nuevos:N0} repetidos={c.Repetidos:N0} {c.Detalle}");
        Assert.Equal((0, (long)n), (c.Nuevos, c.Repetidos));
        await TotalAsync(tenant, id, n);
    }

    // ---- Apoyo ----

    private static IEnumerable<string> Ventas(int n)
    {
        for (var i = 0; i < n; i++)
        {
            var f = new DateOnly(2021, 1, 1).AddDays((int)((long)i * 2100 / n));
            yield return string.Create(CultureInfo.InvariantCulture, $"{f:yyyy-MM-dd};F{i / 4};{i % 4 + 1};ART-{i * 7 % 3000:0000};{i % 20 + 1};Cliente {i % 900};Bodega {i % 3};{1000 + i % 500},50");
        }
    }

    private static Dictionary<string, string?> Fila(string fecha, string doc, string art, string cant)
        => new() { ["f"] = fecha, ["d"] = doc, ["a"] = art, ["c"] = cant };

    private async Task<IRowIngestSession> SesionAsync(EcorexDbContext ctx, Guid tenant, Guid id)
    {
        var cols = await ctx.DataContainerColumns.Where(c => c.ContainerId == id).OrderBy(c => c.SortOrder).Select(c => c.Id).ToListAsync();
        var mapa = new Dictionary<Guid, string> { [cols[0]] = "f", [cols[1]] = "d", [cols[2]] = "a", [cols[3]] = "c" };
        var s = new RowIngestService(ctx, Almacen(ctx, tenant)).CreateSession(id, tenant, mapa, ApiImportMode.Replace, null);
        await s.PrepareAsync(default);
        return s;
    }

    private async Task<(Guid Tenant, Guid Id)> CrearAsync()
    {
        var tenant = Guid.CreateVersion7();
        await using (var ctx = fixture.CreateContext(null))
        {
            ctx.Tenants.Add(new Tenant { Id = tenant, Name = "Historico " + tenant });
            await ctx.SaveChangesAsync();
        }
        await using (var ctx = fixture.CreateContext(tenant))
        {
            var r = await Servicio(ctx, tenant).CrearAsync("Ventas de prueba", Guid.Empty);
            Assert.True(r.Ok, r.Mensaje);
            return (tenant, r.Id!.Value);
        }
    }

    private async Task<(Guid CargaId, HistoricoRevision Revision)> RevisarAsync(Guid tenant, Guid id, IEnumerable<string> lineas, DateOnly? desde = null, DateOnly? hasta = null)
    {
        var ruta = HistoricoArchivos.NuevaRuta();
        await File.WriteAllLinesAsync(ruta, lineas.Prepend(Encabezado));
        var mapeo = HistoricoArchivo.Vistazo(ruta).Sugerido;
        Assert.Empty(mapeo.Faltantes());
        Guid cargaId;
        await using (var ctx = fixture.CreateContext(tenant))
        {
            var r = await Servicio(ctx, tenant).IniciarAsync(id, "ventas.csv", ruta, mapeo, desde, hasta);
            Assert.True(r.Ok, r.Mensaje);
            cargaId = r.Id!.Value;
        }
        var c = await ProcesarAsync(tenant, cargaId);
        Assert.True(c.Estado == HistoricoCargaEstado.Revisada, c.Detalle);
        return (cargaId, c.Revision!);
    }

    private async Task<HistoricoCargaDto> CargarAsync(Guid tenant, Guid id, IEnumerable<string> lineas, Func<int, bool>? falla = null, DateOnly? desde = null, DateOnly? hasta = null)
    {
        var (cargaId, _) = await RevisarAsync(tenant, id, lineas, desde, hasta);
        await using (var ctx = fixture.CreateContext(tenant))
        {
            var r = await Servicio(ctx, tenant).ConfirmarAsync(cargaId, null);
            Assert.True(r.Ok, r.Mensaje);
        }
        return await ProcesarAsync(tenant, cargaId, falla);
    }

    private async Task<HistoricoCargaDto> ProcesarAsync(Guid tenant, Guid cargaId, Func<int, bool>? falla = null)
    {
        await using var ctx = fixture.CreateContext(tenant);
        IHistoricoStore store = Almacen(ctx, tenant);
        if (falla is not null) { store = new QueFalla(store, falla); }
        await new HistoricoCargador(ctx, store, TimeProvider.System, NullLogger<HistoricoCargador>.Instance).ProcesarAsync(cargaId);
        return (await Servicio(ctx, tenant).CargaAsync(cargaId))!;
    }

    private async Task TotalAsync(Guid tenant, Guid id, long esperado)
    {
        await using var ctx = fixture.CreateContext(tenant);
        Assert.Equal(esperado, (await Almacen(ctx, tenant).TotalesAsync(id)).Registros);
        Assert.Equal(esperado, (await Servicio(ctx, tenant).ObtenerAsync(id))!.Registros);
    }

    private async Task TopeAsync(Guid tenant, Guid id, long tope)
    {
        await using var ctx = fixture.CreateContext(tenant);
        await ctx.HistoricoContenedores.Where(h => h.ContainerId == id).ExecuteUpdateAsync(s => s.SetProperty(h => h.Tope, tope));
    }

    private static HistoricoService Servicio(EcorexDbContext ctx, Guid tenant) => new(ctx, new Tenant1(tenant), TimeProvider.System);

    private static HistoricoStore Almacen(EcorexDbContext ctx, Guid tenant)
        => ctx.Database.IsNpgsql() ? new PostgresHistoricoStore(ctx, new Tenant1(tenant)) : new SqlServerHistoricoStore(ctx, new Tenant1(tenant));

    private sealed class Tenant1(Guid id) : ITenantContext
    {
        public Guid? TenantId { get; } = id;
        public Guid? UserId => null;
    }

    /// <summary>Almacen que falla en las llamadas que se le digan, despues de haber escrito (para probar que se deshace).</summary>
    private sealed class QueFalla(IHistoricoStore real, Func<int, bool> falla) : IHistoricoStore
    {
        private int _llamadas;

        public async Task<HistoricoParteResultado> GuardarAsync(Guid containerId, Guid cargaId, IReadOnlyList<HistoricoFila> filas, bool marcarTodas, CancellationToken ct = default)
        {
            var r = await real.GuardarAsync(containerId, cargaId, filas, marcarTodas, ct);
            return falla(++_llamadas) ? throw new IOException("Se corto la conexion (prueba).") : r;
        }

        public Task<int> ContarExistentesAsync(Guid containerId, IReadOnlyList<HistoricoFila> filas, CancellationToken ct = default) => real.ContarExistentesAsync(containerId, filas, ct);
        public Task<int> BorrarFaltantesAsync(Guid containerId, Guid cargaId, DateOnly desde, DateOnly hasta, CancellationToken ct = default) => real.BorrarFaltantesAsync(containerId, cargaId, desde, hasta, ct);
        public Task<HistoricoTotales> TotalesAsync(Guid containerId, CancellationToken ct = default) => real.TotalesAsync(containerId, ct);
    }
}

/// <summary>Matriz dual, motor PostgreSQL.</summary>
public sealed class HistoricoTests_Postgres(PostgresTenantIsolationFixture fixture, ITestOutputHelper salida)
    : HistoricoTestsBase(fixture, salida), IClassFixture<PostgresTenantIsolationFixture>;

/// <summary>Matriz dual, motor SQL Server.</summary>
public sealed class HistoricoTests_SqlServer(SqlServerTenantIsolationFixture fixture, ITestOutputHelper salida)
    : HistoricoTestsBase(fixture, salida), IClassFixture<SqlServerTenantIsolationFixture>;
