using Ecorex.Application.Common;
using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0264 (Precios de Transferencia, parametros del ano) en PostgreSQL. Los nombres citan los casos simulados del
/// manual: A03, A09, S01, IN-09 y NV-E01. Ademas: roles, concurrencia optimista y aislamiento entre empresas.
/// </summary>
public sealed class PtParametrosTests_Postgres : IClassFixture<PostgresTenantIsolationFixture>
{
    private readonly PostgresTenantIsolationFixture _fixture;

    public PtParametrosTests_Postgres(PostgresTenantIsolationFixture fixture) => _fixture = fixture;

    [Fact]
    public async Task A03_AprobarConSegregacion()
    {
        var e = await EscenarioAsync("PT A03");
        Assert.True((await e.Met(2026, (s, v) => s.GuardarCifraAsync(2026, v, "uvt", "52.500"))).Ok);

        var bloqueo = await e.Met(2026, (s, v) => s.AprobarAsync(2026, v));
        Assert.False(bloqueo.Ok);
        Assert.Contains("Solo el socio", bloqueo.Mensaje);
        Assert.False(await e.Como(e.Laura, s => s.EstaAprobadoAsync(2026)));

        Assert.True((await e.Soc(2026, (s, v) => s.AprobarAsync(2026, v))).Ok);
        var a = await e.Anio(2026);
        Assert.Equal(PtParametroEstado.Aprobado, a.Estado);
        Assert.Equal("Sofia", a.AprobadoPor);
        Assert.Equal("52.500", a.Cifras.Single(c => c.Clave == "uvt").Valor);

        // Aprobado = no se edita, y volver a aprobar no hace nada.
        Assert.False((await e.Met(2026, (s, v) => s.GuardarCifraAsync(2026, v, "uvt", "1"))).Ok);
        Assert.False((await e.Soc(2026, (s, v) => s.AprobarAsync(2026, v))).Ok);
    }

    [Fact]
    public async Task Segregacion_QuienEditoNoApruebaAunqueCambieDeRol()
    {
        var e = await EscenarioAsync("PT Segregacion");
        Assert.True((await e.Met(2026, (s, v) => s.GuardarCifraAsync(2026, v, "uvt", "52.500"))).Ok);
        Assert.True((await e.Como(e.Admin, s => s.AsignarRolAsync(e.Laura.TenantUserId, PtRol.Socio))).Ok);
        var r = await e.Met(2026, (s, v) => s.AprobarAsync(2026, v));
        Assert.False(r.Ok);
        Assert.Contains("Segregaci", r.Mensaje);
    }

    [Fact]
    public async Task A09_FestivosJncYTarifas()
    {
        var e = await EscenarioAsync("PT A09");
        var antes = await e.Anio(2026);
        Assert.Equal(new DateOnly(2027, 9, 9), antes.Vencimientos.Single(x => x.Digito == 1).Fecha);

        Assert.False((await e.Met(2026, (s, v) => s.AgregarFestivoAsync(2026, v, new DateOnly(2026, 9, 1)))).Ok); // otro ano
        Assert.False((await e.Met(2026, (s, v) => s.AgregarFestivoAsync(2026, v, new DateOnly(2027, 9, 4)))).Ok); // sabado
        Assert.True((await e.Met(2026, (s, v) => s.AgregarFestivoAsync(2026, v, new DateOnly(2027, 9, 1)))).Ok);
        Assert.False((await e.Met(2026, (s, v) => s.AgregarFestivoAsync(2026, v, new DateOnly(2027, 9, 1)))).Ok); // repetido
        Assert.True((await e.Met(2026, (s, v) => s.AgregarJncAsync(2026, v, "Jurisdiccion Demo"))).Ok);
        Assert.False((await e.Met(2026, (s, v) => s.AgregarJncAsync(2026, v, "jurisdiccion demo"))).Ok);
        Assert.True((await e.Met(2026, (s, v) => s.GuardarTarifaAsync(2026, v, "b1Larga", "0,12"))).Ok);

        var sinFuente = await e.Soc(2026, (s, v) => s.AprobarAsync(2026, v));
        Assert.False(sinFuente.Ok);
        Assert.Contains("fuente del cambio de tarifas", sinFuente.Mensaje);
        Assert.False((await e.Met(2026, (s, v) => s.GuardarFuenteAsync(2026, v, PtBloque.Tarifas, antes.Fuentes.Single(f => f.Bloque == PtBloque.Tarifas).Fuente))).Ok);
        Assert.True((await e.Met(2026, (s, v) => s.GuardarFuenteAsync(2026, v, PtBloque.Tarifas, "Ley simulada 1 de 2027"))).Ok);
        Assert.False((await e.Met(2026, (s, v) => s.AprobarAsync(2026, v))).Ok);
        Assert.True((await e.Soc(2026, (s, v) => s.AprobarAsync(2026, v))).Ok);

        var a = await e.Anio(2026);
        Assert.Equal(new DateOnly(2027, 9, 10), a.Vencimientos.Single(x => x.Digito == 1).Fecha);
        Assert.Contains("Jurisdiccion Demo", a.Jurisdicciones);
        Assert.Equal(0.12m, a.Tarifas["b1Larga"]);
        var otro = await e.Anio(2025);
        Assert.DoesNotContain("Jurisdiccion Demo", otro.Jurisdicciones);
        Assert.Equal(0.1m, otro.Tarifas["b1Larga"]);
        Assert.Equal(37, (await e.Anio(2024)).Jurisdicciones.Count);
    }

    [Fact]
    public async Task S01_SinFechaDeConsultaNoSeAprueba()
    {
        var e = await EscenarioAsync("PT S01");
        Assert.True((await e.Met(2026, (s, v) => s.GuardarFechaConsultaAsync(2026, v, PtBloque.Uvt, null))).Ok);
        var r = await e.Soc(2026, (s, v) => s.AprobarAsync(2026, v));
        Assert.False(r.Ok);
        Assert.Contains("RN-PT-02", r.Mensaje);
        Assert.Contains("UVT", r.Mensaje);
        Assert.False((await e.Met(2026, (s, v) => s.GuardarFechaConsultaAsync(2026, v, PtBloque.Uvt, new DateOnly(2030, 1, 1)))).Ok);
        Assert.True((await e.Met(2026, (s, v) => s.GuardarFechaConsultaAsync(2026, v, PtBloque.Uvt, new DateOnly(2026, 7, 1)))).Ok);
        Assert.True((await e.Soc(2026, (s, v) => s.AprobarAsync(2026, v))).Ok);
    }

    [Fact]
    public async Task IN09_UmbralesYRecordatorios()
    {
        var e = await EscenarioAsync("PT IN09");
        Assert.True((await e.Met(2026, (s, v) => s.GuardarCifraAsync(2026, v, "plazoInsumos", "20"))).Ok);
        Assert.False((await e.Met(2026, (s, v) => s.GuardarCifraAsync(2026, v, "plazoInsumos", "20,5"))).Ok);
        Assert.False((await e.Met(2026, (s, v) => s.GuardarCifraAsync(2026, v, "diaInicio", "15"))).Ok);
        Assert.True((await e.Met(2026, (s, v) => s.GuardarRecordatoriosAsync(2026, v, "1, 15 ,5"))).Ok);
        Assert.False((await e.Met(2026, (s, v) => s.GuardarRecordatoriosAsync(2026, v, "a, 3"))).Ok);
        var a = await e.Anio(2026);
        Assert.Equal("20", a.Cifras.Single(c => c.Clave == "plazoInsumos").Valor);
        Assert.Equal("15,5,1", a.Recordatorios);
        Assert.Equal("40", a.Cifras.Single(c => c.Clave == "diasElab").Valor); // sin dato en la base
        Assert.True((await e.Met(2026, (s, v) => s.GuardarCifraAsync(2026, v, "diasElab", "25"))).Ok);
        Assert.False((await e.Met(2026, (s, v) => s.GuardarCifraAsync(2026, v, "diasElab", "0"))).Ok);
        Assert.Equal("25", (await e.Anio(2026)).Cifras.Single(c => c.Clave == "diasElab").Valor);
        Assert.Equal("40", (await e.Anio(2025)).Cifras.Single(c => c.Clave == "diasElab").Valor);
        a = await e.Anio(2026);
        Assert.Equal("Laura", a.EditadoPor);
        Assert.Equal("30", (await e.Anio(2025)).Cifras.Single(c => c.Clave == "plazoInsumos").Valor);
    }

    [Fact]
    public async Task NVE01_ReabrirUnAnoAprobado()
    {
        var e = await EscenarioAsync("PT NVE01");
        Assert.True((await e.Soc(2025, (s, v) => s.AprobarAsync(2025, v))).Ok);
        Assert.False((await e.Met(2025, (s, v) => s.PedirReaperturaAsync(2025, v, "  "))).Ok);
        Assert.True((await e.Met(2025, (s, v) => s.PedirReaperturaAsync(2025, v, "UVT mal digitada"))).Ok);
        Assert.False((await e.Met(2025, (s, v) => s.PedirReaperturaAsync(2025, v, "otra vez"))).Ok);
        Assert.False((await e.Met(2025, (s, v) => s.AutorizarReaperturaAsync(2025, v))).Ok);
        Assert.True(await e.Como(e.Sofia, s => s.EstaAprobadoAsync(2025))); // pedirla no abre el ano
        Assert.True((await e.Soc(2025, (s, v) => s.AutorizarReaperturaAsync(2025, v))).Ok);
        Assert.False(await e.Como(e.Sofia, s => s.EstaAprobadoAsync(2025)));

        Assert.True((await e.Met(2025, (s, v) => s.GuardarCifraAsync(2025, v, "uvt", "55.000"))).Ok);
        Assert.Contains("fuente del cambio", (await e.Soc(2025, (s, v) => s.AprobarAsync(2025, v))).Mensaje);
        Assert.True((await e.Soc(2025, (s, v) => s.GuardarFuenteReaperturaAsync(2025, v, "Res. simulada"))).Ok);
        Assert.Contains("impacto", (await e.Soc(2025, (s, v) => s.AprobarAsync(2025, v))).Mensaje);
        Assert.NotNull(await e.Como(e.Sofia, s => s.VerImpactoAsync(2025)));

        // Un cambio posterior obliga a ver el impacto otra vez.
        Assert.True((await e.Met(2025, (s, v) => s.GuardarCifraAsync(2025, v, "uvt", "55.001"))).Ok);
        Assert.False((await e.Soc(2025, (s, v) => s.AprobarAsync(2025, v))).Ok);
        await e.Como(e.Sofia, s => s.VerImpactoAsync(2025));
        Assert.True((await e.Soc(2025, (s, v) => s.AprobarAsync(2025, v))).Ok);

        var a = await e.Anio(2025);
        Assert.Null(a.Reapertura);
        Assert.Contains(a.Cambios, c => c.Texto.Contains("UVT mal digitada"));
        // Cerrada la primera, se puede pedir otra.
        Assert.True((await e.Met(2025, (s, v) => s.PedirReaperturaAsync(2025, v, "segunda"))).Ok);
    }

    [Fact]
    public async Task Roles_SoloMetodologiaEditaYSoloAdminAsigna()
    {
        var e = await EscenarioAsync("PT Roles");
        Assert.False((await e.Soc(2026, (s, v) => s.GuardarCifraAsync(2026, v, "uvt", "1"))).Ok);
        Assert.False((await e.Como(e.Admin, s => s.CargarBaseAsync())).Ok); // admin sin rol de PT
        Assert.False((await e.Como(e.Laura, s => s.AsignarRolAsync(e.Laura.TenantUserId, PtRol.Socio))).Ok);
        Assert.False((await e.Como(e.Laura, s => s.CargarBaseAsync())).Ok); // ya cargados
        Assert.Null(await e.Como(e.Admin, s => s.VerImpactoAsync(2026)));
    }

    [Fact]
    public async Task Concurrencia_LaVersionViejaSeRechaza_TambienConCambiosDeDetalle()
    {
        var e = await EscenarioAsync("PT Concurrencia");
        var v0 = (await e.Anio(2026)).Version;
        Assert.True((await e.Como(e.Laura, s => s.AgregarJncAsync(2026, v0, "Demo Uno"))).Ok);
        Assert.True((await e.Anio(2026)).Version > v0);
        var r = await e.Como(e.Laura, s => s.AgregarJncAsync(2026, v0, "Demo Dos"));
        Assert.False(r.Ok);
        Assert.DoesNotContain("Demo Dos", (await e.Anio(2026)).Jurisdicciones);
    }

    [Fact]
    public async Task NuevoAnio_CopiaCifrasSinFechasDeConsulta()
    {
        var e = await EscenarioAsync("PT Nuevo");
        var criterio = new PtCriterio(true, true) { Cert118Siempre = true, Relacion118 = 1.5m, CbcSoloSobreTope = true };
        Assert.True((await e.Met(2026, (s, v) => s.GuardarCriterioAsync(2026, v, new(true, true)))).Ok);
        Assert.Equal("Sin cambios", (await e.Met(2026, (s, v) => s.GuardarCriterioAsync(2026, v, new(true, true)))).Mensaje);
        Assert.True((await e.Met(2026, (s, v) => s.GuardarCriterioAsync(2026, v, criterio with { Relacion118 = 2 }))).Ok);
        Assert.True((await e.Met(2026, (s, v) => s.GuardarCifraAsync(2026, v, "relacion118", "1,5"))).Ok);
        Assert.True((await e.Met(2026, (s, v) => s.GuardarMoverAsync(2026, v, true))).Ok);
        Assert.True((await e.Met(2026, (s, v) => s.GuardarOpcionesAnalisisAsync(2026, v, new(MetodoBajoTope: false)))).Ok);
        Assert.Contains((await e.Anio(2026)).Cambios, c => c.Texto == "Operaciones bajo el tope con m\u00e9todo e indicador en el XML 1125: s\u00ed -> no");
        Assert.True((await e.Met(2026, (s, v) => s.GuardarCriterioAsync(2026, v, criterio = criterio with { CbcUvtAnterior = true }))).Ok); // la UVT sale de 2025
        Assert.Contains((await e.Anio(2026)).Cambios, c => c.Texto == "Pa\u00eds por pa\u00eds: UVT para medir los ingresos consolidados: la del a\u00f1o gravable -> la del a\u00f1o de los ingresos");
        Assert.Contains("de ese a\u00f1o", (await e.Met(2026, (s, v) => s.GuardarUvtAnteriorAsync(2026, v, "1"))).Mensaje);
        Assert.Contains("quite exe, ps1", (await e.Met(2026, (s, v) => s.GuardarTiposArchivoAsync(2026, v, "pdf, .exe; ps1"))).Mensaje);
        Assert.True((await e.Met(2026, (s, v) => s.GuardarTiposArchivoAsync(2026, v, "PDF, .xlsx; jpeg jpg"))).Ok);
        Assert.Equal([PtForm.F1, PtForm.F6, PtForm.MAT], (await e.Anio(2026)).FormulariosFijos);
        Assert.True((await e.Met(2026, (s, v) => s.GuardarFormulariosFijosAsync(2026, v, []))).Ok);
        Assert.Empty((await e.Anio(2026)).FormulariosFijos); // ninguno no es lo mismo que sin elegir
        Assert.True((await e.Met(2026, (s, v) => s.GuardarFormulariosFijosAsync(2026, v, [PtForm.MAT, PtForm.F2]))).Ok);
        Assert.Contains((await e.Anio(2026)).Cambios, c => c.Texto == "Formularios que no se pueden marcar No aplica: ninguno -> F2, MAT");
        Assert.True((await e.Met(2026, (s, v) => s.GuardarSumaExigidaAsync(2026, v, true))).Ok);
        Assert.True((await e.Met(2026, (s, v) => s.GuardarCifraAsync(2026, v, "toleranciaSuma", "0,5"))).Ok);
        Assert.False((await e.Met(2026, (s, v) => s.GuardarCifraAsync(2026, v, "diasRutIfe", "2"))).Ok); // la norma pide al menos 3
        Assert.True((await e.Met(2026, (s, v) => s.GuardarCifraAsync(2026, v, "diasRutIfe", "5"))).Ok);
        Assert.Contains((await e.Anio(2026)).Cambios, c => c.Texto == "Certificaci\u00f3n del art. 118-1: solo si se supera la relaci\u00f3n -> siempre que haya pr\u00e9stamos con vinculados; Integrante de un grupo que no llega al umbral del pa\u00eds por pa\u00eds: notifica igual -> no notifica");
        Assert.True((await e.Como(e.Laura, s => s.NuevoAnioAsync())).Ok);
        var a = await e.Anio(2027);
        Assert.Equal(criterio, a.Criterio);
        Assert.True(a.MoverSoloMismoCliente);
        Assert.False(a.Analisis.MetodoBajoTope);
        Assert.Equal("pdf, xlsx, jpg", a.TiposArchivo);
        Assert.Equal([PtForm.F2, PtForm.MAT], a.FormulariosFijos);
        Assert.Equal((true, "0,5"), (a.SumaExigida, a.Cifras.Single(c => c.Clave == "toleranciaSuma").Valor));
        Assert.Equal("5", a.Cifras.Single(c => c.Clave == "diasRutIfe").Valor);
        Assert.Equal(PtParametroEstado.Borrador, a.Estado);
        Assert.Equal(7, a.BloquesSinFecha.Count());
        Assert.All(a.Festivos, f => Assert.Equal(2028, f.Year));
        Assert.Equal((await e.Anio(2026)).Tarifas, a.Tarifas);
        Assert.False((await e.Soc(2027, (s, v) => s.AprobarAsync(2027, v))).Ok);
    }

    [Fact]
    public async Task UvtDelConsolidado_SinElAnoAnterior_PideElDato()
    {
        var e = await EscenarioAsync("PT Uvt anterior");
        var si = new PtCriterio { CbcUvtAnterior = true };
        await using (var ctx = _fixture.CreateContext(e.Tenant)) { await ctx.PtParametrosAnio.Where(p => p.AnioGravable == 2025).ExecuteUpdateAsync(x => x.SetProperty(p => p.AnioGravable, 2020)); }
        Assert.Null((await e.Anio(2026)).UvtAnterior);
        Assert.Contains("Falta la UVT de 2025", (await e.Met(2026, (s, v) => s.GuardarCriterioAsync(2026, v, si))).Mensaje);
        Assert.False((await e.Met(2026, (s, v) => s.GuardarUvtAnteriorAsync(2026, v, "0"))).Ok);
        Assert.True((await e.Met(2026, (s, v) => s.GuardarUvtAnteriorAsync(2026, v, "49.799"))).Ok);
        Assert.False((await e.Met(2026, (s, v) => s.GuardarUvtAnteriorAsync(2026, v, ""))).Ok);
        Assert.True((await e.Met(2026, (s, v) => s.GuardarCriterioAsync(2026, v, si))).Ok);
        var a = await e.Anio(2026);
        Assert.Equal((49_799m, false, true), (a.UvtAnterior, a.UvtAnteriorDeSuAnio, a.Criterio.CbcUvtAnterior));
        Assert.Contains(a.Cambios, c => c.Texto == "UVT de 2025: sin dato -> 49.799");
    }

    [Fact]
    public async Task Aislamiento_OtraEmpresaNoVeNada()
    {
        var a = await EscenarioAsync("PT Empresa A");
        var otra = await SeedTenantAsync("PT Empresa B");
        var u = await SeedUserAsync(otra, "Otro", TenantRole.Admin);
        await using var ctx = _fixture.CreateContext(otra);
        var s = new PtParametrosService(ctx, new Ctx(otra, u.PlatformUserId), new PtReloj(new Reloj(), []));
        Assert.Empty(await s.ListarAsync());
        Assert.Single(await s.MiembrosAsync());
        Assert.False((await s.AsignarRolAsync(a.Laura.TenantUserId, PtRol.Calidad)).Ok);
        Assert.Empty(await ctx.PtParametroCambios.ToListAsync());
        Assert.Empty(await ctx.PtParametroFestivos.ToListAsync());
    }

    // ============================================== Apoyo ==============================================

    private sealed record Usuario(Guid PlatformUserId, Guid TenantUserId);

    /// <summary>Empresa con administrador, metodologia (Laura) y socia (Sofia). Cada llamada usa un contexto nuevo, como la app.</summary>
    private sealed record Escenario(PostgresTenantIsolationFixture Fixture, Guid Tenant, Usuario Admin, Usuario Laura, Usuario Sofia)
    {
        public async Task<T> Como<T>(Usuario u, Func<IPtParametrosService, Task<T>> f)
        {
            await using var ctx = Fixture.CreateContext(Tenant);
            return await f(new PtParametrosService(ctx, new Ctx(Tenant, u.PlatformUserId), new PtReloj(new Reloj(), [])));
        }

        public Task<PtAnioDto> Anio(int ag) => Como(Laura, async s => (await s.ListarAsync()).Single(a => a.AnioGravable == ag));
        public async Task<PtResult> Met(int ag, Func<IPtParametrosService, long, Task<PtResult>> f) { var v = (await Anio(ag)).Version; return await Como(Laura, s => f(s, v)); }
        public async Task<PtResult> Soc(int ag, Func<IPtParametrosService, long, Task<PtResult>> f) { var v = (await Anio(ag)).Version; return await Como(Sofia, s => f(s, v)); }
    }

    private async Task<Escenario> EscenarioAsync(string nombre)
    {
        var t = await SeedTenantAsync(nombre);
        var e = new Escenario(_fixture, t, await SeedUserAsync(t, "Admin", TenantRole.Admin), await SeedUserAsync(t, "Laura", TenantRole.Advisor), await SeedUserAsync(t, "Sofia", TenantRole.Advisor));
        Assert.True((await e.Como(e.Admin, s => s.AsignarRolAsync(e.Laura.TenantUserId, PtRol.Metodologia))).Ok);
        Assert.True((await e.Como(e.Admin, s => s.AsignarRolAsync(e.Sofia.TenantUserId, PtRol.Socio))).Ok);
        var r = await e.Como(e.Laura, s => s.CargarBaseAsync());
        Assert.True(r.Ok, r.Mensaje);
        return e;
    }

    private async Task<Guid> SeedTenantAsync(string name)
    {
        var id = Guid.CreateVersion7();
        await using var ctx = _fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = id, Name = name });
        await ctx.SaveChangesAsync();
        return id;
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

    private sealed class Reloj : TimeProvider
    {
        public override DateTimeOffset GetUtcNow() => new(2026, 12, 26, 15, 0, 0, TimeSpan.Zero);
    }

    private sealed class Ctx(Guid? tenantId, Guid? userId) : ITenantContext
    {
        public Guid? TenantId { get; } = tenantId;
        public Guid? UserId { get; } = userId;
    }
}
