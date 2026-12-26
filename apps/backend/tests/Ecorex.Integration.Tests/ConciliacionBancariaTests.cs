using System.Text;
using Ecorex.Application.Common;
using Ecorex.Application.ConciliacionBancaria;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Ecorex.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Integration.Tests;

/// <summary>
/// ADR-0263 (Conciliacion bancaria) contra la base real: un mes completo de punta a punta, cierre que crea el mes
/// siguiente, reapertura, concurrencia y aislamiento entre tenants. Datos ficticios. Solo PostgreSQL.
/// </summary>
public sealed class ConciliacionBancariaTests(PostgresTenantIsolationFixture fixture) : IClassFixture<PostgresTenantIsolationFixture>
{
    private static readonly DateTimeOffset Ahora = new(2025, 7, 3, 15, 0, 0, TimeSpan.Zero);
    private static readonly string[] Meses = ["Fecha;Descripcion;Referencia;Valor;Saldo"];

    private static byte[] Csv(params string[] filas) => Encoding.UTF8.GetBytes(string.Join('\n', filas));
    private static readonly byte[] Extracto = Csv(Meses[0], "03/02/2025;PAGO PROVEEDOR;11;-300,00;700,00", "10/02/2025;COMISION TRANSFERENCIA;12;-10,00;690,00", "12/02/2025;CONSIGNACION EFECTIVO;13;50,00;740,00");
    private static readonly byte[] Auxiliar = Csv("Fecha;Tipo;Comprobante;NIT;Tercero;Descripcion;Debito;Credito", "03/02/2025;CE;0001;999.1;ACME;PAGO;0,00;300,00", "20/02/2025;CE;0002;999.2;BETA;CHEQUE 5512;0,00;200,00");

    [Fact]
    public async Task MesCompleto_CierraCreaElSiguiente_YSeReabre()
    {
        var t = await TenantAsync("Cban Mes");
        var (aux, con, rep) = (await UsuarioAsync(t, "aux"), await UsuarioAsync(t, "con"), await UsuarioAsync(t, "rep"));
        var cuenta = await CuentaAsync(t, aux, con, rep);

        var id = (await Bien(t, aux, s => s.CrearAsync(cuenta, new(2025, 2, 15)))).Id!.Value;
        Assert.Contains("Ya existe", (await Con(t, aux, s => s.CrearAsync(cuenta, new(2025, 2, 1)))).Error);
        Assert.Contains("saldos iniciales", (await Op(t, aux, id, (s, v) => s.CargarArchivoAsync(id, v, CbanLado.Banco, Extracto, "e.csv", Lectura(Extracto, CbanLado.Banco), null))).Error);
        var partidas = Csv("Fecha;Tipo;Comprobante;Tercero;Descripcion;Valor", "20/01/2025;CE;0100;GAMMA;CHEQUE 5400;-40,00");
        Assert.Contains("No cuadra", (await Op(t, aux, id, (s, v) => s.SaldosInicialesAsync(id, v, 1000, 1000, partidas, "p.csv", ",", true))).Error);
        await BienOp(t, aux, id, (s, v) => s.SaldosInicialesAsync(id, v, 1000, 960, partidas, "p.csv", ",", true));

        var (rev, err) = await Con(t, aux, s => s.RevisarArchivoAsync(id, CbanLado.Banco, Extracto, "e.csv", null));
        Assert.Null(err); Assert.False(rev!.HayError); Assert.Equal(3, rev.Movimientos);
        await BienOp(t, aux, id, (s, v) => s.CargarArchivoAsync(id, v, CbanLado.Banco, Extracto, "e.csv", Lectura(Extracto, CbanLado.Banco), null));
        Assert.Contains("ya se carg\u00f3", (await Op(t, aux, id, (s, v) => s.CargarArchivoAsync(id, v, CbanLado.Banco, Extracto, "otro-nombre.csv", Lectura(Extracto, CbanLado.Banco), null))).Error);
        await BienOp(t, aux, id, (s, v) => s.CargarArchivoAsync(id, v, CbanLado.Libros, Auxiliar, "a.csv", Lectura(Auxiliar, CbanLado.Libros), null));
        await BienOp(t, aux, id, (s, v) => s.AplicarReglasAsync(id, v, false));

        // Deshacer y volver a aplicar: se crean y borran renglones, no quedan huerfanos.
        var d = await Abrir(t, aux, id);
        await BienOp(t, aux, id, (s, v) => s.DeshacerAsync(id, v, d.Renglones.Single(r => r.Movimientos.Count == 2).Id, "prueba"));
        await BienOp(t, aux, id, (s, v) => s.AplicarReglasAsync(id, v, true));
        d = await Abrir(t, aux, id);
        Assert.Equal(5, d.Renglones.Count);
        await using (var ctx = fixture.CreateContext(t))
        {
            Assert.Equal(5, await ctx.CbanRenglones.CountAsync()); Assert.Equal(6, await ctx.CbanMovimientos.CountAsync());
        }

        await BienOp(t, aux, id, (s, v) => s.ClasificarAsync(id, v, [d.Renglones.Single(r => r.DeLibros?.Descripcion == "CHEQUE 5512").Id], CbanClases.ChequeGirado, null, null, null));
        await BienOp(t, aux, id, (s, v) => s.ClasificarAsync(id, v, [d.Renglones.Single(r => r.DelBanco?.Valor == 50).Id], CbanClases.SinIdentificar, "sin dato", null, null));
        await BienOp(t, aux, id, (s, v) => s.ProponerAjustesAsync(id, v));
        d = await Abrir(t, aux, id);
        Assert.Equal(0, d.Estados.PorExplicar); Assert.Equal(500, d.Estados.BancoConciliado); Assert.Equal(500, d.Estados.LibrosConciliado); // 740 - 200 - 40
        Assert.Equal(2, d.Comprobantes.Count);

        await BienOp(t, aux, id, (s, v) => s.EnviarAsync(id, v));
        Assert.Contains("no se puede cambiar", (await Op(t, aux, id, (s, v) => s.AplicarReglasAsync(id, v, false))).Error);
        Assert.Contains("propio trabajo", (await Op(t, aux, id, (s, v) => s.AprobarAsync(id, v))).Error);
        await BienOp(t, con, id, (s, v) => s.AprobarAsync(id, v));
        await BienOp(t, rep, id, (s, v) => s.AprobarAsync(id, v));
        var (rx, archivo) = await Con(t, con, async s => await s.ExportarComprobantesAsync(id, (await s.AbrirAsync(id))!.Version));
        Assert.True(rx.Ok, rx.Error); Assert.True(archivo!.Contenido.Length > 1000);
        var erp = Csv(Encoding.UTF8.GetString(Auxiliar), "28/02/2025;CD;70;;BANCO;GASTOS;0,00;10,00", "28/02/2025;CD;71;;BANCO;CONSIG;50,00;0,00");
        await BienOp(t, con, id, (s, v) => s.ComprobarErpAsync(id, v, erp, "erp.csv", ","));
        var sig = (await BienOp(t, con, id, (s, v) => s.CerrarAsync(id, v))).Id!.Value;

        var m = await Abrir(t, aux, sig);
        Assert.Equal(740, m.SaldoInicialBanco); Assert.Equal(500, m.SaldoInicialLibros); // 960 - 300 - 200 - 10 + 50
        Assert.Equal(2, m.Renglones.Count); Assert.False(m.PideSaldosIniciales);
        Assert.Contains("El mes que sigue", (await Con(t, aux, s => s.CrearAsync(cuenta, new(2025, 5, 1)))).Error);

        // Consignacion sin dueno: lleva mas de 90 dias, el contador la asigna y el comprobante nace en marzo.
        var sd = Assert.Single(await Con(t, con, s => s.SinDuenoAsync()));
        Assert.True(sd.Vencida); Assert.Equal(50, sd.Valor);
        Assert.Contains("contador", (await Con(t, aux, s => s.DecidirSinDuenoAsync(sd.RenglonId, "ingreso", null, null, "x"))).Error);
        await Bien(t, con, s => s.DecidirSinDuenoAsync(sd.RenglonId, "cliente", "DELTA", "999.4", "Aparecio el soporte"));
        Assert.Empty(await Con(t, con, s => s.SinDuenoAsync()));
        Assert.Single((await Abrir(t, aux, sig)).Comprobantes);

        await BienOp(t, con, id, (s, v) => s.ReabrirAsync(id, v, "Revisar un pago"));
        Assert.Equal(d.Codigo, (await Abrir(t, aux, sig)).EnPausaPor);
        Assert.Equal(2, (await Abrir(t, aux, id)).Revision);
    }

    [Fact]
    public async Task CuentasDeAsiento_SeGuardanPorEmpresa_YVuelvenALaDeEjemplo()
    {
        var (t, otro) = (await TenantAsync("Cban Cuentas"), await TenantAsync("Cban Cuentas Otro"));
        var (u, con) = (await UsuarioAsync(t, "aux"), await UsuarioAsync(t, "con"));
        await CuentaAsync(t, u, con, u);
        const string clave = CbanCatalogo.CentavosAFavor;
        Assert.Contains("n\u00fameros", (await Cfg(t, s => s.GuardarCuentaDeAsientoAsync(clave, "42-95", null))).Error);
        Assert.Contains("de un banco", (await Cfg(t, s => s.GuardarCuentaDeAsientoAsync(clave, "11100501", null))).Error);
        Assert.False((await Cfg(t, s => s.GuardarCuentaDeAsientoAsync("no_existe", "429500", null))).Ok);
        Assert.True((await Cfg(t, s => s.GuardarCuentaDeAsientoAsync(clave, " 429500 ", "Redondeos"))).Ok);

        var c = (await Cfg(t, s => s.CargarAsync())).CuentasDeAsiento;
        Assert.Equal(new CbanCuentaAsientoDto(clave, "Centavos a favor", "429500", "Redondeos", true), c.Single(k => k.Clave == clave));
        Assert.Single(c, k => k.Propia);
        Assert.DoesNotContain((await Cfg(otro, s => s.CargarAsync())).CuentasDeAsiento, k => k.Propia);

        Assert.True((await Cfg(t, s => s.GuardarCuentaDeAsientoAsync(clave, null, null))).Ok);
        Assert.Equal("429581", (await Cfg(t, s => s.CargarAsync())).CuentasDeAsiento.Single(k => k.Clave == clave).Cuenta);
    }

    [Fact]
    public async Task VersionVieja_NoSobrescribe_YOtroTenantNoVeNada()
    {
        var t = await TenantAsync("Cban A"); var otro = await TenantAsync("Cban B");
        var (aux, con, rep) = (await UsuarioAsync(t, "aux"), await UsuarioAsync(t, "con"), await UsuarioAsync(t, "rep"));
        var intruso = await UsuarioAsync(otro, "intruso");
        var id = (await Bien(t, aux, async s => await s.CrearAsync(await CuentaAsync(t, aux, con, rep), new(2025, 2, 1)))).Id!.Value;
        var v0 = (await Abrir(t, aux, id)).Version;
        Assert.True((await Con(t, aux, s => s.SaldosInicialesAsync(id, v0, 1000, 1000, null, null, ",", true))).Ok);
        Assert.Contains("Otra persona", (await Con(t, con, s => s.SuspenderAsync(id, v0, "x"))).Error);

        Assert.Null(await Con(otro, intruso, s => s.AbrirAsync(id)));
        Assert.Empty(await Con(otro, intruso, s => s.ListarAsync()));
        Assert.False((await Con(otro, intruso, s => s.AnularAsync(id, v0 + 1, "x"))).Ok);
        await using var ctx = fixture.CreateContext(otro);
        Assert.Empty(await ctx.CbanCuentas.ToListAsync()); Assert.Empty(await ctx.CbanBitacoras.ToListAsync());
        // Una cuenta no puede apuntar a personas de otra empresa.
        var r = await new CbanConfigService(ctx, new Quien(otro, intruso.Platform), new Reloj()).GuardarCuentaAsync(
            new(Guid.Empty, "Banco", "1", CbanTipoCuenta.Corriente, "11100501", null, null, null, aux.Id, null, null, false, true));
        Assert.False(r.Ok);
    }

    // ------------------------------------------ Ayudas ------------------------------------------

    private sealed record Usuario(Guid Platform, Guid Id);
    private sealed class Quien(Guid t, Guid u) : ITenantContext { public Guid? TenantId => t; public Guid? UserId => u; }
    private sealed class Reloj : TimeProvider { public override DateTimeOffset GetUtcNow() => Ahora; }

    private static CbanLectura Lectura(byte[] b, CbanLado lado) => new(CbanLector.Columnas(CbanLector.Leer(b, "x.csv", lado).Tabla!, lado, null), ",", false, null, null);

    private async Task<T> Con<T>(Guid t, Usuario u, Func<IConciliacionBancariaService, Task<T>> f)
    {
        await using var ctx = fixture.CreateContext(t);
        return await f(new ConciliacionBancariaService(ctx, new Quien(t, u.Platform), new Reloj()));
    }

    private async Task<CbanDetalleDto> Abrir(Guid t, Usuario u, Guid id) => (await Con(t, u, s => s.AbrirAsync(id)))!;
    private async Task<CbanResult> Op(Guid t, Usuario u, Guid id, Func<IConciliacionBancariaService, long, Task<CbanResult>> f) { var v = (await Abrir(t, u, id)).Version; return await Con(t, u, s => f(s, v)); }
    private async Task<CbanResult> BienOp(Guid t, Usuario u, Guid id, Func<IConciliacionBancariaService, long, Task<CbanResult>> f) { var r = await Op(t, u, id, f); Assert.True(r.Ok, r.Error); return r; }
    private async Task<CbanResult> Bien(Guid t, Usuario u, Func<IConciliacionBancariaService, Task<CbanResult>> f) { var r = await Con(t, u, f); Assert.True(r.Ok, r.Error); return r; }

    private async Task<T> Cfg<T>(Guid t, Func<ICbanConfigService, Task<T>> f)
    {
        await using var ctx = fixture.CreateContext(t);
        return await f(new CbanConfigService(ctx, new Quien(t, Guid.Empty), new Reloj()));
    }

    private async Task<Guid> CuentaAsync(Guid t, Usuario aux, Usuario con, Usuario rep)
    {
        await using var ctx = fixture.CreateContext(t);
        var cfg = new CbanConfigService(ctx, new Quien(t, aux.Platform), new Reloj());
        Assert.Equal(CbanCatalogo.Clases.Count, (await cfg.CargarAsync()).Clases.Count);
        var r = await cfg.GuardarCuentaAsync(new(Guid.Empty, "Banco de prueba", "0456-2203", CbanTipoCuenta.Corriente, "11100501", "ADM", "999.000", null, aux.Id, con.Id, rep.Id, true, true));
        Assert.True(r.Ok, r.Error);
        return r.Id!.Value;
    }

    private async Task<Guid> TenantAsync(string nombre)
    {
        var id = Guid.CreateVersion7();
        await using var ctx = fixture.CreateContext(tenantId: null);
        ctx.Tenants.Add(new Tenant { Id = id, Name = nombre });
        await ctx.SaveChangesAsync();
        return id;
    }

    private async Task<Usuario> UsuarioAsync(Guid t, string nombre)
    {
        await using var ctx = fixture.CreateContext(t);
        var p = new PlatformUser { Email = $"{nombre}-{Guid.NewGuid():N}@cban.test", DisplayName = nombre, EmailVerified = true, Status = PlatformUserStatus.Active };
        ctx.PlatformUsers.Add(p);
        var tu = new TenantUser { TenantId = t, PlatformUserId = p.Id, Email = p.Email, TenantRole = TenantRole.Advisor, Status = PlatformUserStatus.Active };
        ctx.TenantUsers.Add(tu);
        await ctx.SaveChangesAsync();
        return new(p.Id, tu.Id);
    }
}
