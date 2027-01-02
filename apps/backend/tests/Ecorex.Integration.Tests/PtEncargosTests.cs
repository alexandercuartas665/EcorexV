using Ecorex.Application.Common;
using Ecorex.Application.DataContainers;
using Ecorex.Application.DataLookups;
using Ecorex.Application.Directorio;
using Ecorex.Application.PreciosTransferencia;
using Ecorex.Application.Organization;
using Ecorex.Application.Tenancy;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0266 (Precios de Transferencia, clientes y encargos) en PostgreSQL. Los nombres citan los casos simulados del manual
/// que cubren: A01, A02, NR02, NR07, S02, S09, NV-C08 y NV-E01. Ademas: roles, concurrencia y aislamiento entre empresas.
/// </summary>
public sealed partial class PtEncargosTests_Postgres : IClassFixture<PostgresTenantIsolationFixture>
{
    private const decimal MM = 1_000_000m;
    private readonly PostgresTenantIsolationFixture _fixture;

    public PtEncargosTests_Postgres(PostgresTenantIsolationFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task A01_CrearEncargoConClienteNuevo()
    {
        var e = await EscenarioAsync("PTE A01");
        var r = await e.Como(e.Gerente, s => s.CrearAsync(Nuevo()));
        Assert.True(r.Ok, r.Mensaje);
        Assert.Equal("ENC-25-001", r.Codigo);

        var f = await e.Ficha(r.EncargoId!.Value);
        Assert.Equal(PtEncargoEstado.Borrador, f.Estado);
        Assert.Equal("CLIENTE NUEVO S.A.S.", f.Cliente);
        Assert.Equal(["Gerardo", "Sofia", "Diego"], f.Equipo.Where(p => p.Nombre is not null).Select(p => p.Nombre));
        Assert.True(f.Obligaciones.Single(o => o.Obligacion == PtObligacion.DI).Exigida);
        Assert.All(f.Obligaciones, o => { Assert.NotEmpty(o.Regla); Assert.NotEmpty(o.Cifra); }); // RN-PT-16
        Assert.Equal(f.Obligaciones.Count(o => o.Aplica), f.Programaciones.Count);
        Assert.Equal(33, f.Programaciones.Single(p => p.Obligacion == PtObligacion.DI).DiasAntes);
        Assert.Contains("creado en Borrador", Assert.Single(f.Bitacora).Texto);

        // El cliente queda en el Directorio, con el DV calculado.
        await using var ctx = _fixture.CreateContext(e.Tenant);
        var t = await ctx.Terceros.SingleAsync();
        Assert.Equal(PtEncargoTextos.NitConDv("900123456"), t.IdValor);
        Assert.True(t.Perfiles.HasFlag(TerceroPerfil.Cliente));
        Assert.Single(await e.Como(e.Gerente, s => s.ClientesAsync()));
    }

    [Fact]
    public async Task A01_ValidacionesDelNit()
    {
        var e = await EscenarioAsync("PTE NIT");
        Task<string?> V(Guid? cli, string nit, string dv, int ag = 2025) => e.Como(e.Gerente, s => s.ValidarNitAsync(cli, nit, dv, ag));
        var dv = Dv("900123456");
        Assert.Null(await V(null, "900123456", dv));
        Assert.Contains("DV inv", await V(null, "900123456", dv == "1" ? "2" : "1"));
        Assert.Contains("6 a 10", await V(null, "900.123", "1"));
        Assert.Contains("6 a 10", await V(null, "12345", "1"));

        Assert.True((await e.Como(e.Gerente, s => s.CrearAsync(Nuevo()))).Ok);
        var cli = (await e.Como(e.Gerente, s => s.ClientesAsync())).Single().Id;
        Assert.Contains("Ya existe un cliente", await V(null, "900123456", dv));
        Assert.Contains("Ya hay un encargo", await V(cli, "900123456", dv));
        Assert.Null(await V(cli, "900123456", dv, 2024));
        Assert.False((await e.Como(e.Gerente, s => s.CrearAsync(Nuevo() with { ClienteId = cli }))).Ok);
    }

    [Fact]
    public async Task A01_ElServidorRechazaLoIncompleto()
    {
        var e = await EscenarioAsync("PTE Incompleto");
        var n = Nuevo();
        async Task Falla(PtNuevoEncargo x, string texto)
        {
            var r = await e.Como(e.Gerente, s => s.CrearAsync(x));
            Assert.False(r.Ok);
            Assert.Contains(texto, r.Mensaje);
        }
        await Falla(n with { AnioGravable = 2026 }, "RN-PT-01"); // en Borrador
        await Falla(n with { Vinculados = [] }, "al menos un vinculado");
        await Falla(n with { Vinculados = [n.Vinculados[0] with { TaxId = " " }] }, "RN-PT-31");
        await Falla(n with { Operaciones = [new("42", 0, 95 * MM)] }, "RN-PT-12");
        await Falla(n with { Operaciones = [new("30", 0, 0)] }, "mayor que cero");
        await Falla(n with { Operaciones = [new("30", 7, 1)] }, "vinculado");
        await Falla(n with { Patrimonio = 0 }, "patrimonio");
        Assert.Empty(await e.Como(e.Gerente, s => s.ListarAsync()));
        Assert.Empty(await e.Como(e.Gerente, s => s.ClientesAsync()));
        Assert.Contains("Solo el gerente o el socio", (await e.Como(e.Diego, s => s.CrearAsync(n))).Mensaje);
    }

    [Fact]
    public async Task ClienteQueYaEstaEnElDirectorioNoSeDuplica()
    {
        var e = await EscenarioAsync("PTE Directorio");
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            ctx.Terceros.Add(new Tercero { TenantId = e.Tenant, Nombre = "YA EXISTIA S.A.S.", IdTipo = TerceroIdTipo.Nit, IdValor = "900.123.456-" + Dv("900123456") });
            await ctx.SaveChangesAsync();
        }
        Assert.True((await e.Como(e.Gerente, s => s.CrearAsync(Nuevo()))).Ok);
        Assert.Equal("YA EXISTIA S.A.S.", (await e.Como(e.Gerente, s => s.ClientesAsync())).Single().Nombre);
    }

    [Fact]
    public async Task NR07_PrestamoSinPrincipalYCambioDeAlcance()
    {
        var e = await EscenarioAsync("PTE NR07");
        var id = await e.CrearAsync(Nuevo());
        await e.ActivarAsync(id);
        Assert.True((await e.Doc(id, (s, v) => s.AgregarOperacionAsync(id, v))).Ok);
        var op = (await e.Ficha(id)).Operaciones[^1].Id;
        Assert.True((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "tipo", "42"))).Ok);
        Assert.True((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "monto", "95.000.000"))).Ok);
        Assert.Equal(["42"], (await e.Ficha(id)).Incompletos);

        Assert.False((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "principal", "abc"))).Ok);
        var r = await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "principal", "4.400.000.000"));
        Assert.True(r.Ok, r.Mensaje);
        var f = await e.Ficha(id);
        Assert.Empty(f.Incompletos);
        var t = f.Tipos.Single(x => x.Tipo == "42");
        Assert.True(t.Documenta);
        Assert.Equal(Math.Round(4400 * MM / f.Reglas.Topes.Uvt), Math.Round(t.Uvt));
        Assert.Contains(f.Bitacora, b => b.Texto.Contains("pasa(n) a documentarse el tipo 42"));

        // Al dejar de ser prestamo, el principal y la tasa se limpian.
        Assert.True((await e.Doc(id, (s, v) => s.GuardarOperacionAsync(id, v, op, "tipo", "33"))).Ok);
        Assert.Null((await e.Ficha(id)).Operaciones.Single(o => o.Id == op).Principal);
    }

    [Fact]
    public async Task NR02_RolEnElPaisPorPaisCambiaObligacionFechaYProgramacion()
    {
        var e = await EscenarioAsync("PTE NR02");
        var id = await e.CrearAsync(Nuevo());
        var antes = await e.Ficha(id);
        var cbc = antes.Obligaciones.Single(o => o.Obligacion == PtObligacion.CBC);
        Assert.True(cbc is { Aplica: true, Presenta: false });
        Assert.Equal(antes.Obligaciones.Single(o => o.Obligacion == PtObligacion.DI).Vence, cbc.Vence);

        Assert.True((await e.Ger(id, (s, v) => s.GuardarCifraAsync(id, v, "consolidados", "9.000.000.000.000"))).Ok);
        Assert.True((await e.Ger(id, (s, v) => s.GuardarCifraAsync(id, v, "rolCbc", "SustitutaDesignada"))).Ok);
        var f = await e.Ficha(id);
        cbc = f.Obligaciones.Single(o => o.Obligacion == PtObligacion.CBC);
        Assert.True(cbc.Presenta);
        Assert.Equal((2026, 12), (cbc.Vence!.Value.Year, cbc.Vence.Value.Month));
        var p = f.Programaciones.Single(x => x.Obligacion == PtObligacion.CBC);
        Assert.Equal(30, p.DiasAntes);
        Assert.Equal(cbc.Vence.Value.AddDays(-30), p.Dispara);
        Assert.Contains(f.Bitacora, b => b.Texto.Contains("RN-PT-15"));
        Assert.False((await e.Doc(id, (s, v) => s.GuardarCifraAsync(id, v, "rolCbc", "Notifica"))).Ok);
    }

    [Fact]
    public async Task RNPT17_AlcanceContratadoFrenteALaLey()
    {
        var e = await EscenarioAsync("PTE Alcance");
        var id = await e.CrearAsync(Nuevo() with { GrupoMultinacional = false });
        var f = await e.Ficha(id);
        Assert.False(f.Obligaciones.Single(o => o.Obligacion == PtObligacion.CBC).Aplica);
        Assert.Contains("ley", (await e.Ger(id, (s, v) => s.CambiarAlcanceAsync(id, v, PtObligacion.DI, false))).Mensaje);

        Assert.True((await e.Ger(id, (s, v) => s.CambiarAlcanceAsync(id, v, PtObligacion.IM, true))).Ok);
        f = await e.Ficha(id);
        var im = f.Obligaciones.Single(o => o.Obligacion == PtObligacion.IM);
        Assert.True(im is { SoloContratada: true, Estado: PtObligacionEstado.Pendiente });
        Assert.Contains(f.Programaciones, p => p.Obligacion == PtObligacion.IM);
        Assert.Contains(f.Bitacora, b => b.Texto.Contains("RN-PT-17"));

        Assert.True((await e.Ger(id, (s, v) => s.CambiarAlcanceAsync(id, v, PtObligacion.IM, false))).Ok);
        f = await e.Ficha(id);
        Assert.DoesNotContain(f.Programaciones, p => p.Obligacion == PtObligacion.IM);
        Assert.False((await e.Doc(id, (s, v) => s.CambiarAlcanceAsync(id, v, PtObligacion.IM, true))).Ok);
    }

    [Fact]
    public async Task NVC08_UnirVinculadosPorTaxId()
    {
        var e = await EscenarioAsync("PTE NVC08");
        var n = Nuevo();
        var id = await e.CrearAsync(n with
        {
            Vinculados = [n.Vinculados[0], new("Demo Trading Limited", "Bahamas", 5, "bs 55120"), new("Demo Trading Ltd.", "Chile", 5, "CL-1")],
            Operaciones = [new("30", 0, 2600 * MM), new("33", 1, 380 * MM), new("33", 2, 1 * MM)],
        });
        var f = await e.Ficha(id);
        var (queda, sobra, otro) = (f.Vinculados[0], f.Vinculados[1], f.Vinculados[2]);
        Assert.Equal(queda.Id, sobra.MismoTaxIdQue);
        Assert.Null(otro.MismoTaxIdQue); // mismo nombre, otro Tax ID: nunca se propone
        Assert.False((await e.Doc(id, (s, v) => s.UnirVinculadosAsync(id, v, queda.Id, otro.Id))).Ok);
        Assert.Contains("tiene operaciones", (await e.Doc(id, (s, v) => s.QuitarVinculadoAsync(id, v, sobra.Id))).Mensaje);

        Assert.True((await e.Doc(id, (s, v) => s.UnirVinculadosAsync(id, v, queda.Id, sobra.Id))).Ok);
        f = await e.Ficha(id);
        Assert.Equal(2, f.Vinculados.Count);
        Assert.Equal(2, f.Operaciones.Count(o => o.VinculadoId == queda.Id));
        Assert.Contains(f.Bitacora, b => b.Texto.Contains("1 operaci"));
        await using var ctx = _fixture.CreateContext(e.Tenant);
        var original = await ctx.PtEncargoVinculados.IgnoreQueryFilters().SingleAsync(v => v.Id == sobra.Id);
        Assert.True(original.IsDeleted);
        Assert.Equal(queda.Id, original.UnidoAId);
    }

    [Fact]
    public async Task Vinculados_JncDireccionesYZonaFranca()
    {
        var e = await EscenarioAsync("PTE Vinculados");
        var id = await e.CrearAsync(Nuevo() with { Vinculados = [new("Socio Chile", "Chile", 5, "CL-1", "Santiago")] });
        var vid = (await e.Ficha(id)).Vinculados.Single().Id;
        Assert.False((await e.Ficha(id)).Vinculados.Single().EsJnc);
        Assert.Contains("RN-PT-18", (await e.Doc(id, (s, v) => s.GuardarVinculadoAsync(id, v, vid, "pais", "Bahamas"))).Mensaje);
        Assert.True((await e.Como(e.Gerente, s => s.ListarAsync())).Single().TieneJnc);

        Assert.True((await e.Doc(id, (s, v) => s.AgregarDireccionAsync(id, v, vid, "Santiago, Bahamas", "Contrato"))).Ok);
        Assert.Equal(1, (await e.Ficha(id)).Vinculados.Single().DireccionesDistintas);
        Assert.Contains("RN-PT-32", (await e.Doc(id, (s, v) => s.AgregarDireccionAsync(id, v, vid, "Calle 1, Nassau", "Contrato"))).Mensaje);
        Assert.Equal(2, (await e.Ficha(id)).Vinculados.Single().DireccionesDistintas);

        Assert.True((await e.Doc(id, (s, v) => s.GuardarVinculadoAsync(id, v, vid, "tipo", "6"))).Ok);
        var malo = "900123456-" + (Dv("900123456") == "1" ? "2" : "1");
        Assert.Contains("DV errado", (await e.Doc(id, (s, v) => s.GuardarVinculadoAsync(id, v, vid, "taxId", malo))).Mensaje);
        Assert.False((await e.Como(e.Sofia, s => s.AgregarVinculadoAsync(id, 1))).Ok); // la socia no captura
    }

    [Fact]
    public async Task OpcionDeSujecion_ElBorradorLaTomaYElActivadoEsperaAlGerente()
    {
        var e = await EscenarioAsync("PTE Opciones");
        // Declara solo por JNC (tipo 33 con Bahamas) y su tipo 30 con Chile supera el tope general: con los dos topes documenta.
        PtNuevoEncargo Chico(string nit) => Nuevo(nit) with
        {
            Patrimonio = 1000 * MM,
            Ingresos = 1000 * MM,
            Vinculados = [new("Socio Chile", "Chile", 5, "CL-1"), new("Demo Trading Ltd.", "Bahamas", 5, "BS-1")],
            Operaciones = [new("30", 0, 2600 * MM), new("33", 1, 100 * MM)],
        };
        async Task<bool> Documenta(Guid x) => (await e.Ficha(x)).Obligaciones.Single(o => o.Obligacion == PtObligacion.IL).Exigida;
        var borrador = await e.CrearAsync(Chico("900123456"));
        var activo = await e.CrearAsync(Chico("900654321"));
        var entregado = await e.CrearAsync(Chico("900123451"));
        await e.ActivarAsync(activo);
        await e.ActivarAsync(entregado, PtEncargoEstado.Entregado);
        Assert.True(await Documenta(borrador));
        Assert.True(await Documenta(activo));

        Assert.True((await e.Par(e.Laura, (s, v) => s.PedirReaperturaAsync(2025, v, "Criterio nuevo"))).Ok);
        Assert.True((await e.Par(e.Sofia, (s, v) => s.AutorizarReaperturaAsync(2025, v))).Ok);
        Assert.False((await e.Par(e.Sofia, (s, v) => s.GuardarCriterioAsync(2025, v, new(true, false)))).Ok); // la edita metodologia
        var g = await e.Par(e.Laura, (s, v) => s.GuardarCriterioAsync(2025, v, new(true, false)));
        Assert.True(g.Ok, g.Mensaje);
        Assert.True((await e.Par(e.Laura, (s, v) => s.GuardarCriterioAsync(2025, v, new(true, false) { Cert118Siempre = true }))).Ok);
        Assert.Empty((await e.Ficha(activo)).OpcionPorAplicar); // todavia sin aprobar
        Assert.True((await e.Par(e.Sofia, (s, v) => s.GuardarFuenteReaperturaAsync(2025, v, "Concepto simulado"))).Ok);
        var imp = (await e.Parametros(e.Sofia, s => s.VerImpactoAsync(2025)))!.Encargos;
        Assert.Contains("IL", imp[0].Pierde);
        Assert.Empty(imp[0].PorAplicar);
        Assert.Empty(imp[1].Pierde);
        Assert.Contains(imp[1].PorAplicar, x => x.Contains("tipo 30"));
        Assert.Empty(imp[2].Pierde);
        Assert.Empty(imp[2].PorAplicar);
        var r = await e.Par(e.Sofia, (s, v) => s.AprobarAsync(2025, v));
        Assert.True(r.Ok, r.Mensaje);
        var ano = (await e.Parametros(e.Sofia, s => s.ListarAsync())).Single(a => a.AnioGravable == 2025);
        Assert.Contains(ano.Cambios, c => c.Texto == "Tope de quien declara solo por operaciones con JNC: los dos topes -> solo el tope JNC" && c.Por == "Laura");

        Assert.False(await Documenta(borrador));
        Assert.True(await Documenta(activo));
        Assert.True(await Documenta(entregado));
        Assert.Empty((await e.Ficha(entregado)).OpcionPorAplicar);
        Assert.Empty((await e.Ficha(entregado)).CambiosTrasCierre);

        // Recalcular no la aplica: hace falta el gerente o el socio, con motivo.
        Assert.True((await e.Ger(activo, (s, v) => s.RecalcularAsync(activo, v))).Ok);
        Assert.True(await Documenta(activo));
        Assert.Contains("gerente", (await e.Doc(activo, (s, v) => s.AplicarOpcionAsync(activo, v, "x"))).Mensaje);
        Assert.Contains((await e.Ficha(activo)).Bitacora, b => b.Texto.StartsWith("Intento de aplicar las opciones"));
        Assert.Contains("motivo", (await e.Ger(activo, (s, v) => s.AplicarOpcionAsync(activo, v, " "))).Mensaje);
        Assert.Contains("borrador", (await e.Ger(borrador, (s, v) => s.AplicarOpcionAsync(borrador, v, "x"))).Mensaje);
        Assert.False((await e.Ger(entregado, (s, v) => s.AplicarOpcionAsync(entregado, v, "x"))).Ok);
        var version = (await e.Ficha(activo)).Version;
        Assert.Equal(default, (await e.Ficha(activo)).Criterio); // conserva las suyas
        var ok = await e.Como(e.Sofia, s => s.AplicarOpcionAsync(activo, version, "Se adopta el criterio del a\u00f1o")); // tambien puede el socio
        Assert.True(ok.Ok, ok.Mensaje);
        var f = await e.Ficha(activo);
        Assert.Equal(new PtCriterio(true, false) { Cert118Siempre = true }, f.Criterio);
        Assert.False(f.Obligaciones.Single(o => o.Obligacion == PtObligacion.IL).Exigida);
        Assert.Empty(f.OpcionPorAplicar);
        Assert.Contains(f.Bitacora, b => b.Texto.Contains("Motivo: Se adopta el criterio"));
    }

    /// <summary>El consolidado pasa el umbral con la UVT de 2024 y no con la de 2025. El activado conserva la suya hasta que se aplique.</summary>
    [Fact]
    public async Task UvtDelConsolidado_ElBorradorLaTomaYElActivadoEspera()
    {
        var e = await EscenarioAsync("PTE Uvt CbC");
        PtNuevoEncargo Grande(string nit) => Nuevo(nit) with { RolCbc = PtRolCbc.MatrizResidente, IngresosConsolidados = 3_900_000 * MM };
        var (borrador, activo) = (await e.CrearAsync(Grande("900123456")), await e.CrearAsync(Grande("900654321")));
        await e.ActivarAsync(activo);
        async Task<PtObligacionDto> Cbc(Guid x) => (await e.Ficha(x)).Obligaciones.Single(o => o.Obligacion == PtObligacion.CBC);
        Assert.False((await Cbc(borrador)).Presenta);

        Assert.True((await e.Par(e.Laura, (s, v) => s.PedirReaperturaAsync(2025, v, "Otra UVT"))).Ok);
        Assert.True((await e.Par(e.Sofia, (s, v) => s.AutorizarReaperturaAsync(2025, v))).Ok);
        Assert.True((await e.Par(e.Laura, (s, v) => s.GuardarCriterioAsync(2025, v, new PtCriterio { CbcUvtAnterior = true }))).Ok);
        Assert.True((await e.Par(e.Sofia, (s, v) => s.GuardarFuenteReaperturaAsync(2025, v, "Concepto simulado"))).Ok);
        await e.Parametros(e.Sofia, s => s.VerImpactoAsync(2025));
        var r = await e.Par(e.Sofia, (s, v) => s.AprobarAsync(2025, v));
        Assert.True(r.Ok, r.Mensaje);

        Assert.True((await Cbc(borrador)).Presenta);
        Assert.Contains("con la UVT de 2024", (await Cbc(borrador)).Cifra);
        Assert.False((await Cbc(activo)).Presenta);
        Assert.Contains((await e.Ficha(activo)).OpcionPorAplicar, x => x.Contains("la del a\u00f1o de los ingresos"));
        Assert.True((await e.Ger(activo, (s, v) => s.AplicarOpcionAsync(activo, v, "Lo pide la socia"))).Ok);
        Assert.True((await Cbc(activo)).Presenta);

        // Si se corrige la UVT de 2024, los encargos de 2025 que la usan se recalculan al aprobarla.
        await using (var ctx = _fixture.CreateContext(e.Tenant))
        {
            var previo = await ctx.PtParametrosAnio.SingleAsync(p => p.AnioGravable == 2024);
            (previo.Estado, previo.Uvt) = (PtParametroEstado.Borrador, 49_000m);
            foreach (var x in await ctx.PtParametroFuentes.Where(x => x.ParametroAnioId == previo.Id).ToListAsync()) { x.ConsultadaEl = new DateOnly(2026, 1, 2); }
            await ctx.SaveChangesAsync();
        }
        var v24 = (await e.Parametros(e.Sofia, s => s.ListarAsync())).Single(a => a.AnioGravable == 2024).Version;
        r = await e.Parametros(e.Sofia, s => s.AprobarAsync(2024, v24));
        Assert.True(r.Ok, r.Mensaje);
        Assert.False((await Cbc(activo)).Presenta);
        Assert.False((await Cbc(borrador)).Presenta);
    }

    [Fact]
    public async Task NVE01_LaReaperturaMuestraImpactoYRecalculaAlAprobar()
    {
        var e = await EscenarioAsync("PTE NVE01");
        // Tipo 30 por 2.600 millones: supera 45.000 UVT con la UVT de 2025 y deja de hacerlo si la UVT sube a 70.000. El pais no es JNC.
        var id = await e.CrearAsync(Nuevo() with { Vinculados = [new("Socio Chile", "Chile", 5, "CL-1")], Operaciones = [new("30", 0, 2600 * MM)] });
        var entregado = await e.CrearAsync(Nuevo("900654321") with { Vinculados = [new("Socio Chile", "Chile", 5, "CL-1")], Operaciones = [new("30", 0, 2600 * MM)] });
        await e.ActivarAsync(id);
        await e.ActivarAsync(entregado, PtEncargoEstado.Entregado);
        Assert.True((await e.Ficha(id)).Obligaciones.Single(o => o.Obligacion == PtObligacion.IL).Exigida);

        Assert.True((await e.Par(e.Laura, (s, v) => s.PedirReaperturaAsync(2025, v, "UVT mal digitada"))).Ok);
        Assert.True((await e.Par(e.Sofia, (s, v) => s.AutorizarReaperturaAsync(2025, v))).Ok);
        Assert.Contains("RN-PT-01", (await e.Ger(id, (s, v) => s.GuardarCifraAsync(id, v, "patrimonio", "1"))).Mensaje);
        Assert.True((await e.Par(e.Laura, (s, v) => s.GuardarCifraAsync(2025, v, "uvt", "70.000"))).Ok);
        Assert.True((await e.Par(e.Sofia, (s, v) => s.GuardarFuenteReaperturaAsync(2025, v, "Res. simulada"))).Ok);

        var imp = (await e.Parametros(e.Sofia, s => s.VerImpactoAsync(2025)))!;
        Assert.Equal(2, imp.Encargos.Count);
        Assert.Contains("IL", imp.Encargos[0].Pierde);
        Assert.False(imp.Encargos[0].Presentado);
        Assert.True(imp.Encargos[1].Presentado);
        Assert.Equal((PtEncargoEstado.Activo, PtEncargoEstado.Entregado), (imp.Encargos[0].Estado, imp.Encargos[1].Estado));
        Assert.True((await e.Ficha(id)).Obligaciones.Single(o => o.Obligacion == PtObligacion.IL).Exigida); // ver no cambia nada

        var r = await e.Par(e.Sofia, (s, v) => s.AprobarAsync(2025, v));
        Assert.True(r.Ok, r.Mensaje);
        var f = await e.Ficha(id);
        Assert.False(f.Obligaciones.Single(o => o.Obligacion == PtObligacion.IL).Exigida);
        Assert.Contains(f.Bitacora, b => b.Texto.Contains("deja(n) de documentarse el tipo 30"));
        var cerrado = await e.Ficha(entregado);
        Assert.True(cerrado.Obligaciones.Single(o => o.Obligacion == PtObligacion.IL).Exigida); // lo entregado no se mueve
        Assert.Contains(cerrado.CambiosTrasCierre, c => c.StartsWith("Informe local", StringComparison.Ordinal)); // pero la ficha lo avisa
        Assert.Empty(f.CambiosTrasCierre);
    }

    [Fact]
    public async Task Concurrencia_SoloLecturaYEquipo()
    {
        var e = await EscenarioAsync("PTE Concurrencia");
        var id = await e.CrearAsync(Nuevo());
        var v0 = (await e.Ficha(id)).Version;
        Assert.True((await e.Como(e.Gerente, s => s.GuardarCifraAsync(id, v0, "patrimonio", "9.500.000.000"))).Ok);
        Assert.Contains("Otra persona", (await e.Como(e.Diego, s => s.AgregarVinculadoAsync(id, v0))).Mensaje);
        Assert.Equal("Sin cambios", (await e.Ger(id, (s, v) => s.GuardarCifraAsync(id, v, "patrimonio", "$ 9.500.000.000"))).Mensaje);

        Assert.False((await e.Ger(id, (s, v) => s.AsignarAsync(id, v, PtRol.Calidad, e.Diego.TenantUserId))).Ok); // no tiene ese rol
        Assert.True((await e.Ger(id, (s, v) => s.AsignarAsync(id, v, PtRol.Documentador, null))).Ok);
        Assert.Null((await e.Ficha(id)).Programaciones.Single(p => p.Obligacion == PtObligacion.IL).ResponsableId);
        Assert.Equal(e.Gerente.TenantUserId, (await e.Ficha(id)).Programaciones.Single(p => p.Obligacion == PtObligacion.DI).ResponsableId);

        await e.ActivarAsync(id, PtEncargoEstado.Cerrado);
        Assert.Contains("solo consulta", (await e.Ger(id, (s, v) => s.GuardarCifraAsync(id, v, "patrimonio", "1"))).Mensaje);
    }

    [Fact]
    public async Task Aislamiento_OtraEmpresaNoVeNiTocaNada()
    {
        var a = await EscenarioAsync("PTE Empresa A");
        var id = await a.CrearAsync(Nuevo());
        var b = await EscenarioAsync("PTE Empresa B");
        Assert.Empty(await b.Como(b.Gerente, s => s.ListarAsync()));
        Assert.Empty(await b.Como(b.Gerente, s => s.ClientesAsync()));
        Assert.Null(await b.Como(b.Gerente, s => s.FichaAsync(id)));
        Assert.Equal("Encargo no encontrado.", (await b.Como(b.Gerente, s => s.GuardarCifraAsync(id, 1, "patrimonio", "1"))).Mensaje);
        Assert.True((await b.Como(b.Gerente, s => s.CrearAsync(Nuevo()))).Ok); // el mismo NIT y codigo sirven en otra empresa
        await using var ctx = _fixture.CreateContext(b.Tenant);
        Assert.Single(await ctx.PtEncargos.ToListAsync());
        Assert.Single(await ctx.PtEncargoBitacora.ToListAsync());
        Assert.DoesNotContain(await ctx.PtEncargoVinculados.ToListAsync(), v => v.EncargoId == id);
    }

    [Fact]
    public async Task Ejemplos_SeCarganUnaSolaVez()
    {
        var e = await EscenarioAsync("PTE Ejemplos", aprobar2024: false);
        Assert.Contains("2024", (await e.Ejemplos()).Mensaje);
        Assert.True((await e.Par(e.Sofia, (s, v) => s.AprobarAsync(2024, v), 2024)).Ok);
        var r = await e.Ejemplos();
        Assert.True(r.Ok, r.Mensaje);
        Assert.StartsWith("12 ", r.Mensaje);
        Assert.StartsWith("0 ", (await e.Ejemplos()).Mensaje);
        var filas = await e.Como(e.Gerente, s => s.ListarAsync());
        var demo = filas.Single(x => x.Codigo == "ENC-25-001");
        Assert.True(demo.TieneJnc);
        Assert.All(demo.Obligaciones, o => Assert.True(o.Aplica));
        // FARMA es matriz colombiana y supera el tope: presenta el pais por pais.
        Assert.True(filas.Single(x => x.Codigo == "ENC-25-008").Obligaciones.Single(o => o.Obligacion == PtObligacion.CBC).Presenta);
        Assert.Equal("ENC-25-014", (await e.Como(e.Gerente, s => s.CrearAsync(Nuevo()))).Codigo);

        // B04: con otra UVT el ejemplo entregado queda con las cifras de su cierre y la ficha avisa; al corregirla y recargar vuelve a cuadrar.
        var farma = filas.Single(x => x.Codigo == "ENC-25-008").Id;
        Assert.Empty((await e.Ficha(farma)).CambiosTrasCierre);
        await e.CambiarUvtAsync("55.000");
        Assert.Contains((await e.Ficha(farma)).CambiosTrasCierre, c => c.Contains("solo notificar"));
        Assert.EndsWith("1 entregado(s) puesto(s) al d\u00eda", (await e.Ejemplos()).Mensaje);
        Assert.False((await e.Ficha(farma)).Obligaciones.Single(o => o.Obligacion == PtObligacion.CBC).Presenta);
        await e.CambiarUvtAsync("49.799");
        await e.Ejemplos();
        var listo = await e.Ficha(farma);
        Assert.Empty(listo.CambiosTrasCierre);
        Assert.True(listo.Obligaciones.Single(o => o.Obligacion == PtObligacion.CBC) is { Presenta: true, Estado: PtObligacionEstado.Presentada });
    }

    // ============================================== Apoyo ==============================================

    private static string Dv(string nit) => PtCalendario.DigitoVerificacion(nit)!.Value.ToString();

    private static PtNuevoEncargo Nuevo(string nit = "900123456") => new(null, "Cliente Nuevo S.A.S.", nit, Dv(nit), "Pruebas", "Cali", "Ana", "ana@cliente.test", 2025, true, PtRolCbc.Notifica, 0,
        "Grupo Demo", 9000 * MM, 4700 * MM, [new("Demo Trading Ltd.", "Bahamas", 5, "BS-55120", "Nassau")], [new("30", 0, 2600 * MM, null, "TU", "MCG")], [],
        [new(PtObligacion.DI, 33, null, true)]);

    private sealed record Usuario(Guid PlatformUserId, Guid TenantUserId);

    /// <summary>Empresa con los roles de PT y los parametros de 2025 aprobados. Cada llamada usa un contexto nuevo, como la app.</summary>
    private sealed partial class Escenario(PostgresTenantIsolationFixture fixture, Guid tenant)
    {
        public Guid Tenant => tenant;
        public required Usuario Admin { get; init; }
        public required Usuario Laura { get; init; }
        public required Usuario Sofia { get; init; }

        public async Task CambiarUvtAsync(string uvt)
        {
            Assert.True((await Par(Laura, (s, v) => s.PedirReaperturaAsync(2025, v, "Prueba de UVT"))).Ok);
            Assert.True((await Par(Sofia, (s, v) => s.AutorizarReaperturaAsync(2025, v))).Ok);
            Assert.True((await Par(Laura, (s, v) => s.GuardarCifraAsync(2025, v, "uvt", uvt))).Ok);
            Assert.True((await Par(Sofia, (s, v) => s.GuardarFuenteReaperturaAsync(2025, v, "Res. simulada"))).Ok);
            await Parametros(Sofia, s => s.VerImpactoAsync(2025));
            var r = await Par(Sofia, (s, v) => s.AprobarAsync(2025, v));
            Assert.True(r.Ok, r.Mensaje);
        }

        public DateOnly Hoy { get; set; } = new(2026, 7, 15);
        public required Usuario Gerente { get; init; }
        public required Usuario Diego { get; init; }

        private async Task<T> Con<T>(Usuario u, Func<IPtParametrosService, IPtEncargosService, PtEjemplos, Task<T>> f)
        {
            await using var ctx = fixture.CreateContext(tenant);
            var t = new Ctx(tenant, u.PlatformUserId);
            var lookup = new DataLookupService(ctx, new DataContainerService(ctx, t));
            var terceros = new TerceroService(ctx, fixture.CreateFactory(tenant), t, new DirectoryVariantService(ctx, t), lookup, new TerceroDefaultsService(ctx, lookup));
            var reloj = new PtReloj(new Reloj(Hoy), []);
            var par = new PtParametrosService(ctx, t, new PtReloj(new Reloj(Hoy), []));
            var enc = new PtEncargosService(ctx, t, par, terceros, reloj, Disparador(ctx, t, reloj), Archivos, new PtFlujos(ctx, Motor(ctx, t)), new PdfFalso(), IaDe(ctx, t));
            return await f(par, enc, new PtEjemplos(ctx, t, terceros, enc, reloj, new PtKitService(ctx, t, par), Archivos));
        }

        /// <summary>El PDF real lo hace un navegador: aqui basta saber que recibio el informe.</summary>
        private sealed class PdfFalso : IQuotePdfRenderer
        {
            public Task<byte[]> RenderUrlToPdfAsync(string url, RenderCookie? cookie, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public Task<byte[]> RenderUrlToImageAsync(string url, RenderCookie? cookie, CancellationToken cancellationToken = default) => throw new NotSupportedException();
            public Task<byte[]> RenderHtmlToPdfAsync(string html, CancellationToken ct = default) => Task.FromResult(System.Text.Encoding.UTF8.GetBytes("%PDF-1.7 " + html));
        }

        public Task<T> Como<T>(Usuario u, Func<IPtEncargosService, Task<T>> f) => Con(u, (_, s, _) => f(s));
        public Task<T> Parametros<T>(Usuario u, Func<IPtParametrosService, Task<T>> f) => Con(u, (s, _, _) => f(s));
        private static PtDisparador Disparador(EcorexDbContext ctx, ITenantContext t, IPtReloj reloj)
        {
            var motor = new WorkflowEngine(ctx, t, new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());
            var tareas = new TaskItemService(ctx, t, new SequenceService(ctx, t), motor, new NoOpEmailSender(), new NodeAssigneeResolver(ctx));
            return new PtDisparador(ctx, t, tareas, new WorkflowStartService(ctx, new NodeAssigneeResolver(ctx)), reloj, new PtFlujos(ctx, motor), NullLogger<PtDisparador>.Instance);
        }

        public async Task<PtResult> InstalarAsync(Usuario u)
        {
            await using var ctx = fixture.CreateContext(tenant);
            var t = new Ctx(tenant, u.PlatformUserId);
            return await new PtKitService(ctx, t, new PtParametrosService(ctx, t, new PtReloj(new Reloj(Hoy), []))).InstalarAsync();
        }

        /// <summary>Lo que corre el proceso automatico: sin usuario.</summary>
        public async Task<PtRevision> ProcesoAsync()
        {
            await using var ctx = fixture.CreateContext(tenant);
            return await Disparador(ctx, new Ctx(tenant, null), new PtReloj(new Reloj(Hoy), [])).RevisarAsync();
        }

        /// <summary>Completa el paso vigente de la tarea; con ruta, la compuerta la elige.</summary>
        public async Task PasoAsync(string tarea, Usuario u, string? ruta = null)
        {
            await using var ctx = fixture.CreateContext(tenant);
            var motor = new WorkflowEngine(ctx, new Ctx(tenant, u.PlatformUserId), new NoOpWorkflowRuleHook(), new NoOpTaskBroadcaster());
            var id = await ctx.TaskItems.Where(x => x.Number == tarea).Select(x => x.Id).SingleAsync();
            var paso = await ctx.WorkflowStepHistories.Include(s => s.Node).SingleAsync(s => s.IsCurrent && s.Status == WorkflowStepStatus.Pending && s.Instance!.TaskItemId == id);
            if (ruta is null)
            {
                var r = await motor.CompleteStepAsync(paso.InstanceId, paso.Id, u.TenantUserId);
                Assert.True(r.IsOk, r.Error);
                return;
            }
            var destino = await ctx.WorkflowEdges.Where(x => x.SourceNodeId == paso.NodeId && x.Name == ruta).Select(x => x.TargetNodeId).SingleAsync();
            var c = await motor.ChooseGatewayRouteAsync(paso.InstanceId, paso.Id, destino, u.TenantUserId);
            Assert.True(c.IsOk, c.Error);
        }

        public Task<PtResult> Ejemplos() => Con(Admin, (_, _, x) => x.CargarAsync());

        public async Task<PtEncargoFichaDto> Ficha(Guid id) => (await Como(Gerente, s => s.FichaAsync(id)))!;
        public async Task<Guid> CrearAsync(PtNuevoEncargo n) { var r = await Como(Gerente, s => s.CrearAsync(n)); Assert.True(r.Ok, r.Mensaje); return r.EncargoId!.Value; }
        public async Task<PtResult> Ger(Guid id, Func<IPtEncargosService, long, Task<PtResult>> f) { var v = (await Ficha(id)).Version; return await Como(Gerente, s => f(s, v)); }
        public async Task<PtResult> Doc(Guid id, Func<IPtEncargosService, long, Task<PtResult>> f) { var v = (await Ficha(id)).Version; return await Como(Diego, s => f(s, v)); }

        public async Task<PtResult> Par(Usuario u, Func<IPtParametrosService, long, Task<PtResult>> f, int ag = 2025)
        {
            var v = (await Parametros(u, s => s.ListarAsync())).Single(a => a.AnioGravable == ag).Version;
            return await Parametros(u, s => f(s, v));
        }

        /// <summary>La activacion llega en la entrega siguiente: aqui se pone el estado directamente.</summary>
        public async Task ActivarAsync(Guid id, PtEncargoEstado estado = PtEncargoEstado.Activo)
        {
            await using var ctx = fixture.CreateContext(tenant);
            (await ctx.PtEncargos.SingleAsync(e => e.Id == id)).Estado = estado;
            await ctx.SaveChangesAsync();
        }
    }

    private async Task<Escenario> EscenarioAsync(string nombre, bool aprobar2024 = true)
    {
        var id = Guid.CreateVersion7();
        await using (var ctx = _fixture.CreateContext(tenantId: null))
        {
            ctx.Tenants.Add(new Tenant { Id = id, Name = nombre });
            await ctx.SaveChangesAsync();
        }
        var e = new Escenario(_fixture, id)
        {
            Admin = await SeedUserAsync(id, "Admin", TenantRole.Admin),
            Laura = await SeedUserAsync(id, "Laura", TenantRole.Advisor),
            Sofia = await SeedUserAsync(id, "Sofia", TenantRole.Advisor),
            Gerente = await SeedUserAsync(id, "Gerardo", TenantRole.Advisor),
            Diego = await SeedUserAsync(id, "Diego", TenantRole.Advisor),
        };
        foreach (var (u, rol) in new[] { (e.Laura, PtRol.Metodologia), (e.Sofia, PtRol.Socio), (e.Gerente, PtRol.Gerente), (e.Diego, PtRol.Documentador) })
        {
            Assert.True((await e.Parametros(e.Admin, s => s.AsignarRolAsync(u.TenantUserId, rol))).Ok);
        }
        Assert.True((await e.Parametros(e.Laura, s => s.CargarBaseAsync())).Ok);
        foreach (var ag in aprobar2024 ? new[] { 2024, 2025 } : [2025])
        {
            var r = await e.Par(e.Sofia, (s, v) => s.AprobarAsync(ag, v), ag);
            Assert.True(r.Ok, r.Mensaje);
        }
        return e;
    }

    private async Task<Usuario> SeedUserAsync(Guid tenantId, string nombre, TenantRole rol)
    {
        await using var ctx = _fixture.CreateContext(tenantId);
        var p = new PlatformUser { Email = $"{nombre}-{Guid.NewGuid():N}@pt.test", DisplayName = nombre, EmailVerified = true, Status = PlatformUserStatus.Active };
        ctx.PlatformUsers.Add(p);
        var tu = new TenantUser { TenantId = tenantId, PlatformUserId = p.Id, Email = p.Email, TenantRole = rol, Status = PlatformUserStatus.Active };
        ctx.TenantUsers.Add(tu);
        await ctx.SaveChangesAsync();
        return new Usuario(p.Id, tu.Id);
    }

    private sealed class Reloj(DateOnly hoy) : TimeProvider
    {
        private static long _tic; // cada consulta avanza un milisegundo: el orden de los hechos se compara por fecha
        public override DateTimeOffset GetUtcNow() => new DateTimeOffset(hoy.ToDateTime(new TimeOnly(15, 0)), TimeSpan.Zero).AddMilliseconds(Interlocked.Increment(ref _tic));
    }

    private sealed class Ctx(Guid? tenantId, Guid? userId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}
