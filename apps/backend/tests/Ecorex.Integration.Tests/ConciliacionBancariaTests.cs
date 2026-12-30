using System.Text;
using Ecorex.Application.Common;
using Ecorex.Application.ConciliacionBancaria;
using Ecorex.Application.Tenancy;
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

    [Fact]
    public async Task Tareas_SiguenElFlujo_YLaPreguntaVuelveAlRenglon()
    {
        var t = await TenantAsync("Cban Tareas"); var otro = await TenantAsync("Cban Tareas Otro");
        var (aux, con, rep, car) = (await UsuarioAsync(t, "aux"), await UsuarioAsync(t, "con"), await UsuarioAsync(t, "rep"), await UsuarioAsync(t, "cartera"));
        var intruso = await UsuarioAsync(otro, "intruso");
        var cuenta = await CuentaAsync(t, aux, con, rep);
        var id = await CargadaAsync(t, aux, cuenta);
        var ren = (await Abrir(t, aux, id)).Renglones.Single(r => r.DelBanco?.Valor == 50).Id;

        // Sin concepto no hay tareas, y el error dice donde se elige.
        Assert.Contains("Configuraci\u00f3n", (await Tar(t, aux, s => s.PedirInformacionAsync(id, ren, car.Id, "De quien es?"))).Error);
        await CbanFabrica.ConfigurarAsync(fixture, t, new Quien(t, aux.Platform), new Reloj());

        Assert.Contains("otra persona", (await Tar(t, aux, s => s.PedirInformacionAsync(id, ren, aux.Id, "De quien es?"))).Error);
        Assert.False((await Tar(t, aux, s => s.PedirInformacionAsync(id, ren, intruso.Id, "De quien es?"))).Ok);
        Assert.False((await Tar(otro, intruso, s => s.PedirInformacionAsync(id, ren, intruso.Id, "De quien es?"))).Ok);
        Assert.True((await Tar(t, aux, s => s.PedirInformacionAsync(id, ren, car.Id, "De quien es?"))).Ok);
        Assert.Contains("sin responder", (await Tar(t, aux, s => s.PedirInformacionAsync(id, ren, car.Id, "Otra vez"))).Error);
        var q = Assert.Single((await Abrir(t, aux, id)).Tareas);
        Assert.Equal((CbanTipoTarea.Pregunta, "cartera", false, (Guid?)ren), (q.Tipo, q.Persona, q.Archivada, q.RenglonId));

        // Alguien la archiva: el renglon lo dice y se puede reactivar. Despues la contestan.
        var item = await Tarea(t, q.Numero);
        await Item(t, car, s => s.ArchiveAsync(item, car.Platform, "cartera"));
        Assert.True(Assert.Single((await Abrir(t, aux, id)).Tareas).Archivada);
        Assert.True((await Tar(t, aux, s => s.ReactivarAsync(q.Id))).Ok);
        await Item(t, car, s => s.AddCommentAsync(item, "Es de El Roble, factura 322", car.Platform, "cartera"));
        await Item(t, car, s => s.ChangeStatusAsync(item, TaskItemStatus.Done, null, car.Platform, "cartera"));
        q = Assert.Single((await Abrir(t, aux, id)).Tareas);
        Assert.True(q.Terminada); Assert.False(q.Archivada); Assert.Equal("Es de El Roble, factura 322", q.Comentario);

        await ResolverAsync(t, aux, id);
        await BienOp(t, aux, id, (s, v) => s.EnviarAsync(id, v));
        await PasoAsync(t, aux, id, CbanTipoTarea.Revisar, "con", 1);
        await BienOp(t, con, id, (s, v) => s.DevolverAsync(id, v, "Falta un soporte"));
        await PasoAsync(t, aux, id, CbanTipoTarea.Corregir, "aux", 2);
        await BienOp(t, aux, id, (s, v) => s.EnviarAsync(id, v));
        await BienOp(t, con, id, (s, v) => s.AprobarAsync(id, v));
        await PasoAsync(t, aux, id, CbanTipoTarea.Aprobar, "rep", 4);
        await BienOp(t, rep, id, (s, v) => s.AprobarAsync(id, v));
        Assert.All((await Abrir(t, aux, id)).Tareas, z => Assert.True(z.Terminada));

        // Lo que el sistema cierra pasa a la columna final del tablero.
        await using var ctx = fixture.CreateContext(t);
        Assert.Equal([await ctx.TaskBoardColumns.Where(k => k.IsDone).Select(k => (Guid?)k.Id).SingleAsync()], await ctx.TaskItems.Where(i => i.Number != q.Numero && i.Status == TaskItemStatus.Done).Select(i => i.ColumnId).Distinct().ToListAsync());
        Assert.Contains(t, await Tar(t, con, s => s.TenantsConTareasAsync())); Assert.DoesNotContain(otro, await Tar(t, con, s => s.TenantsConTareasAsync()));
    }

    [Fact]
    public async Task ConsignacionVencida_AvisaUnaVez_YSeCierraAlDecidir()
    {
        var t = await TenantAsync("Cban Vencida");
        var (aux, con, rep) = (await UsuarioAsync(t, "aux"), await UsuarioAsync(t, "con"), await UsuarioAsync(t, "rep"));
        var cuenta = await CuentaAsync(t, aux, con, rep);
        await CbanFabrica.ConfigurarAsync(fixture, t, new Quien(t, aux.Platform), new Reloj());
        var id = await CargadaAsync(t, aux, cuenta);
        await ResolverAsync(t, aux, id);
        await BienOp(t, aux, id, (s, v) => s.EnviarAsync(id, v)); await BienOp(t, con, id, (s, v) => s.AprobarAsync(id, v)); await BienOp(t, rep, id, (s, v) => s.AprobarAsync(id, v));
        var (rx, _) = await Con(t, con, async s => await s.ExportarComprobantesAsync(id, (await s.AbrirAsync(id))!.Version));
        Assert.True(rx.Ok, rx.Error);
        var erp = Csv(Encoding.UTF8.GetString(Auxiliar), "28/02/2025;CD;70;;BANCO;GASTOS;0,00;10,00", "28/02/2025;CD;71;;BANCO;CONSIG;50,00;0,00");
        await BienOp(t, con, id, (s, v) => s.ComprobarErpAsync(id, v, erp, "erp.csv", ","));
        await BienOp(t, con, id, (s, v) => s.CerrarAsync(id, v));

        Assert.Equal(1, await Con(t, con, s => s.AvisarVencidasAsync()));
        Assert.Equal(0, await Con(t, con, s => s.AvisarVencidasAsync()));
        var sd = Assert.Single(await Con(t, con, s => s.SinDuenoAsync()));
        var d = (await Abrir(t, con, id)).Tareas.Single(z => z.Tipo == CbanTipoTarea.Decidir);
        Assert.Equal(("con", false), (d.Persona, d.Terminada));
        await Bien(t, con, s => s.DecidirSinDuenoAsync(sd.RenglonId, "ingreso", null, null, "Acta 12"));
        d = (await Abrir(t, con, id)).Tareas.Single(z => z.Tipo == CbanTipoTarea.Decidir);
        Assert.True(d.Terminada); Assert.Contains("Acta 12", d.Comentario);
        Assert.Equal(0, await Con(t, con, s => s.AvisarVencidasAsync()));
    }

    [Fact]
    public async Task ElContadorRechazaUnComprobante_SinQuedarComoAutor()
    {
        var t = await TenantAsync("Cban Rechazo");
        var (aux, con, rep) = (await UsuarioAsync(t, "aux"), await UsuarioAsync(t, "con"), await UsuarioAsync(t, "rep"));
        var id = await CargadaAsync(t, aux, await CuentaAsync(t, aux, con, rep));
        await ResolverAsync(t, aux, id);
        await BienOp(t, aux, id, (s, v) => s.EnviarAsync(id, v));
        var d = await Abrir(t, con, id); var malo = d.Comprobantes.Single(k => k.Valor == 50).Id;
        Assert.Contains("contador", (await Op(t, aux, id, (s, v) => s.RechazarComprobanteAsync(id, v, malo, "x"))).Error);
        await BienOp(t, con, id, (s, v) => s.RechazarComprobanteAsync(id, v, malo, "Es pago de un cliente"));
        Assert.Contains("Queda 1", (await Op(t, con, id, (s, v) => s.AprobarAsync(id, v))).Error);
        await BienOp(t, con, id, (s, v) => s.DevolverAsync(id, v, "Cambie la clase"));
        d = await Abrir(t, aux, id);
        await BienOp(t, aux, id, (s, v) => s.ClasificarAsync(id, v, [d.Renglones.Single(r => r.DelBanco?.Valor == 50).Id], CbanClases.RecaudoCliente, null, "EL ROBLE", null));
        await BienOp(t, aux, id, (s, v) => s.ProponerAjustesAsync(id, v));
        await BienOp(t, aux, id, (s, v) => s.EnviarAsync(id, v));
        await BienOp(t, con, id, (s, v) => s.AprobarAsync(id, v)); // sigue pudiendo revisar: rechazar no fue trabajarla
        d = await Abrir(t, con, id);
        Assert.Equal((CbanEstado.PorAprobar, 2, 1), (d.Estado, d.Comprobantes.Count(k => k.Estado == CbanEstadoComprobante.Aprobado), d.Comprobantes.Count(k => k.Estado == CbanEstadoComprobante.Rechazado)));
    }

    [Fact]
    public async Task ChequeDevuelto_LaEmpresaQueYaUsabaElModuloRecibeLaClase_YElClienteQuedaEnElComprobante()
    {
        var t = await TenantAsync("Cban Cheque");
        var (aux, con, rep) = (await UsuarioAsync(t, "aux"), await UsuarioAsync(t, "con"), await UsuarioAsync(t, "rep"));
        var cuenta = await CuentaAsync(t, aux, con, rep);
        await using (var db = fixture.CreateContext(t))
        {
            await db.CbanClases.Where(k => k.Codigo == CbanClases.ChequeDevuelto).ExecuteDeleteAsync(); // como quedo una empresa sembrada antes
        }
        var id = await CargadaAsync(t, aux, cuenta);
        var d = await Abrir(t, aux, id);
        var salida = d.Renglones.First(r => r.DeLibros is null && r.DelBanco?.Valor < 0).Id;
        Assert.Contains("Escriba el cliente", (await Op(t, aux, id, (s, v) => s.ClasificarAsync(id, v, [salida], CbanClases.ChequeDevuelto, null, null, null))).Error);
        await BienOp(t, aux, id, (s, v) => s.ClasificarAsync(id, v, [salida], CbanClases.ChequeDevuelto, null, "EL ROBLE", "900123"));
        var r = (await Abrir(t, aux, id)).Renglones.Single(z => z.Id == salida);
        Assert.Equal((CbanClases.ChequeDevuelto, "EL ROBLE", "900123"), (r.ClaseCodigo, r.Tercero, r.Nit));
    }

    [Fact]
    public async Task ExtractoEnPdf_LaIaLee_LaPersonaCorrige_YElSaldoManda()
    {
        await CbanFabrica.ProveedorAsync(fixture);
        var t = await TenantAsync("Cban Pdf");
        var (aux, con, rep) = (await UsuarioAsync(t, "aux"), await UsuarioAsync(t, "con"), await UsuarioAsync(t, "rep"));
        var cuenta = await CuentaAsync(t, aux, con, rep);
        var id = (await Bien(t, aux, s => s.CrearAsync(cuenta, new(2025, 2, 1)))).Id!.Value;
        await BienOp(t, aux, id, (s, v) => s.SaldosInicialesAsync(id, v, 1000, 1000, null, null, ",", true));
        var pdf = "%PDF-1.7 prueba"u8.ToArray(); var uso = new CbanFabrica.Uso();
        Assert.Contains("Falta elegir el agente", (await Pdf(t, aux, id, pdf, new(), uso)).Error);
        await CbanFabrica.ConfigurarAsync(fixture, t, new Quien(t, aux.Platform), new Reloj());

        // Caida, archivo que no es PDF y lectura que nunca termina: nada se carga.
        Assert.Equal(CbanPdfService.NoRespondio, (await Pdf(t, aux, id, pdf, new(), uso)).Error);
        Assert.Contains("no es un PDF", (await Pdf(t, aux, id, "hola"u8.ToArray(), new(), uso)).Error);
        Assert.Contains("no alcanz\u00f3", (await Pdf(t, aux, id, pdf, new([CbanFabrica.Movimientos(M("2025-02-03", "PAGO", -300, 700))]), uso)).Error);
        Assert.Equal([("cban-extracto-pdf", false), ("cban-extracto-pdf", true)], uso.Registros);

        // Lee 250 donde dice 300. Una llamada danada se rechaza completa y la IA la repite.
        var ia = new CbanFabrica.Ia([CbanFabrica.Movimientos(M("sin fecha", "PAGO", -1, null))], [new("c", "agregar_movimientos", "{\"movimientos\":[{")],
            [CbanFabrica.Movimientos(M("2025-02-03", "PAGO PROVEEDOR", -250, 700), M("2025-02-10", "COMISION TRANSFERENCIA", -10, 690))], [CbanFabrica.Movimientos(M("2025-02-12", "CONSIGNACION EFECTIVO", 50, 740)), CbanFabrica.Terminar("0456-2203", 1000, 740)]);
        var (l, e) = await Pdf(t, aux, id, pdf, ia, uso);
        Assert.Null(e); Assert.Contains("Error", ia.Recibidos[1]); Assert.Contains("cortado", ia.Recibidos[2]);
        Assert.Equal([true, false, false], l!.Filas.Select(f => f.Dudoso));

        CbanLectura Lec(IReadOnlyList<CbanFilaPdf> fs, bool conf) => new(new Dictionary<string, string>(), ",", l.InvertirSigno, null, null, new(l.NumeroCuenta, l.SaldoInicial, l.SaldoFinal, fs, conf));
        var (rev, _) = await Con(t, aux, s => s.RevisarArchivoAsync(id, CbanLado.Banco, pdf, "e.pdf", Lec(l.Filas, true)));
        Assert.True(rev!.HayError); Assert.Contains(rev.Mensajes, m => m.Texto.Contains("Diferencia: $ 50"));
        Assert.Contains("no cuadra", (await Op(t, aux, id, (s, v) => s.CargarArchivoAsync(id, v, CbanLado.Banco, pdf, "e.pdf", Lec(l.Filas, true), null))).Error);
        var bien = l.Filas.Select((f, i) => i == 0 ? f with { Valor = -300, Corregida = true } : f).ToList();
        Assert.Contains("Compare los saldos", (await Op(t, aux, id, (s, v) => s.CargarArchivoAsync(id, v, CbanLado.Banco, pdf, "e.pdf", Lec(bien, false), null))).Error);
        Assert.Contains("auxiliar se carga en Excel", (await Op(t, aux, id, (s, v) => s.CargarArchivoAsync(id, v, CbanLado.Libros, pdf, "e.pdf", Lec(bien, true), null))).Error);
        await BienOp(t, aux, id, (s, v) => s.CargarArchivoAsync(id, v, CbanLado.Banco, pdf, "e.pdf", Lec(bien, true), null));
        var d = await Abrir(t, aux, id);
        Assert.Equal((740m, 3), (d.Estados.SaldoBanco, d.Renglones.Count));
        Assert.Contains(d.Bitacora, b => b.Quien == "aux" && b.Texto.Contains("confirm\u00f3 la lectura, con 1 rengl\u00f3n corregido"));
        Assert.Contains("ya se carg\u00f3", (await Op(t, aux, id, (s, v) => s.CargarArchivoAsync(id, v, CbanLado.Banco, pdf, "otro.pdf", Lec(bien, true), null))).Error);
    }

    // ------------------------------------------ Ayudas ------------------------------------------

    private sealed record Usuario(Guid Platform, Guid Id);
    private sealed class Quien(Guid t, Guid u) : ITenantContext { public Guid? TenantId => t; public Guid? UserId => u; }
    private sealed class Reloj : TimeProvider { public override DateTimeOffset GetUtcNow() => Ahora; }

    private static CbanLectura Lectura(byte[] b, CbanLado lado) => new(CbanLector.Columnas(CbanLector.Leer(b, "x.csv", lado).Tabla!, lado, null), ",", false, null, null);

    private async Task<T> Con<T>(Guid t, Usuario u, Func<IConciliacionBancariaService, Task<T>> f)
    {
        await using var ctx = fixture.CreateContext(t);
        var q = new Quien(t, u.Platform); var r = new Reloj();
        return await f(new ConciliacionBancariaService(ctx, q, r, CbanFabrica.Tareas(fixture, ctx, q, r).Cban));
    }

    private static object M(string fecha, string d, decimal v, decimal? s) => new { fecha, descripcion = d, valor = v, saldo = s };

    private async Task<(CbanLecturaPdf? L, string? Error)> Pdf(Guid t, Usuario u, Guid id, byte[] pdf, CbanFabrica.Ia ia, CbanFabrica.Uso uso)
    {
        await using var ctx = fixture.CreateContext(t);
        return await new CbanPdfService(ctx, ia, new CbanFabrica.Secreto(), uso).LeerAsync(id, pdf);
    }

    private async Task<T> Tar<T>(Guid t, Usuario u, Func<ICbanTareasService, Task<T>> f)
    {
        await using var ctx = fixture.CreateContext(t);
        return await f(CbanFabrica.Tareas(fixture, ctx, new Quien(t, u.Platform), new Reloj()).Cban);
    }

    private async Task Item<T>(Guid t, Usuario u, Func<ITaskItemService, Task<TaskCoreResult<T>>> f)
    {
        await using var ctx = fixture.CreateContext(t);
        var r = await f(CbanFabrica.Tareas(fixture, ctx, new Quien(t, u.Platform), new Reloj()).Tareas);
        Assert.True(r.IsOk, r.Error);
    }

    private async Task<Guid> Tarea(Guid t, string numero) { await using var ctx = fixture.CreateContext(t); return await ctx.TaskItems.Where(i => i.Number == numero).Select(i => i.Id).SingleAsync(); }

    /// <summary>La tarea del paso es la unica abierta y es de quien toca; las anteriores quedaron terminadas.</summary>
    private async Task PasoAsync(Guid t, Usuario u, Guid id, CbanTipoTarea tipo, string persona, int deFlujo)
    {
        var ts = (await Abrir(t, u, id)).Tareas.Where(z => z.Tipo != CbanTipoTarea.Pregunta).ToList();
        Assert.Equal(deFlujo, ts.Count);
        var a = Assert.Single(ts, z => !z.Terminada);
        Assert.Equal((tipo, persona), (a.Tipo, a.Persona));
    }

    /// <summary>Febrero con extracto y auxiliar cargados y las reglas aplicadas.</summary>
    private async Task<Guid> CargadaAsync(Guid t, Usuario aux, Guid cuenta)
    {
        var id = (await Bien(t, aux, s => s.CrearAsync(cuenta, new(2025, 2, 1)))).Id!.Value;
        await BienOp(t, aux, id, (s, v) => s.SaldosInicialesAsync(id, v, 1000, 1000, null, null, ",", true));
        await BienOp(t, aux, id, (s, v) => s.CargarArchivoAsync(id, v, CbanLado.Banco, Extracto, "e.csv", Lectura(Extracto, CbanLado.Banco), null));
        await BienOp(t, aux, id, (s, v) => s.CargarArchivoAsync(id, v, CbanLado.Libros, Auxiliar, "a.csv", Lectura(Auxiliar, CbanLado.Libros), null));
        await BienOp(t, aux, id, (s, v) => s.AplicarReglasAsync(id, v, false));
        return id;
    }

    private async Task ResolverAsync(Guid t, Usuario aux, Guid id)
    {
        var d = await Abrir(t, aux, id);
        await BienOp(t, aux, id, (s, v) => s.ClasificarAsync(id, v, [d.Renglones.Single(r => r.DeLibros?.Descripcion == "CHEQUE 5512").Id], CbanClases.ChequeGirado, null, null, null));
        await BienOp(t, aux, id, (s, v) => s.ClasificarAsync(id, v, [d.Renglones.Single(r => r.DelBanco?.Valor == 50).Id], CbanClases.SinIdentificar, "sin dato", null, null));
        await BienOp(t, aux, id, (s, v) => s.ProponerAjustesAsync(id, v));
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
