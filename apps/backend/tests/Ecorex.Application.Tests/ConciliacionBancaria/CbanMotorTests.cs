using System.Text;
using ClosedXML.Excel;
using Ecorex.Application.ConciliacionBancaria;
using Ecorex.Domain.Entities;
using static Ecorex.Application.Tests.ConciliacionBancaria.CbanPrueba;

namespace Ecorex.Application.Tests.ConciliacionBancaria;

/// <summary>ADR-0263: reglas del negocio que no dependen de la base de datos.</summary>
public sealed class CbanMotorTests
{
    private static CbanConciliacion Conc(CbanCuenta k, string mes = "2025-02-01") => CbanMotor.Crear(k, DateOnly.Parse(mes), "CB-0001", null, false);
    private static Func<string> Seq() { var n = 0; return () => $"AJ-{++n:0000}"; }

    /// <summary>Un mes con un cheque en espera, un gasto y un cruce exacto, ya resuelto.</summary>
    private static (CbanMotor M, CbanConciliacion C, CbanCuenta K) Mes(CbanTipoCuenta tipo = CbanTipoCuenta.Corriente)
    {
        var k = Cuenta(tipo: tipo); var c = Conc(k); var m = Motor(c, k);
        Cargar(m, c, CbanLado.Banco, 1000, Mov(CbanLado.Banco, "2025-02-03", "PAGO PROVEEDOR", -300, "77"), Mov(CbanLado.Banco, "2025-02-10", "COMISION TRANSFERENCIA", -10));
        Cargar(m, c, CbanLado.Libros, 1000, Mov(CbanLado.Libros, "2025-02-03", "PAGO", -300, "0001", "ACME"), Mov(CbanLado.Libros, "2025-02-20", "CHEQUE 5512", -200, "0002", "BETA"));
        m.AplicarReglas();
        Assert.True(m.Clasificar(c.Renglones.Single(r => r.Estado == CbanEstadoRenglon.SinCruzar && CbanMotor.Tiene(r, CbanLado.Libros)).Id, CbanClases.ChequeGirado, null).Ok);
        return (m, c, k);
    }

    [Theory]
    [InlineData(CbanClases.SinIdentificar)]
    [InlineData(CbanClases.RecaudoCliente)]
    public void UnIngresoQueSoloEstaEnLibros_NoEsPlataSinIdentificar(string clase)
    {
        var k = Cuenta(); var c = Conc(k); var m = Motor(c, k);
        Cargar(m, c, CbanLado.Banco, 0, Mov(CbanLado.Banco, "2025-02-05", "CONSIGNACION", 300));
        Cargar(m, c, CbanLado.Libros, 0, Mov(CbanLado.Libros, "2025-02-20", "RECIBO", 500, "9"));
        Assert.False(m.Clasificar(c.Renglones.Single(r => r.Movimientos.Any(z => z.Lado == CbanLado.Libros)).Id, clase, null, "Cliente").Ok);
        Assert.True(m.Clasificar(c.Renglones.Single(r => r.Movimientos.Any(z => z.Lado == CbanLado.Banco)).Id, clase, null, "Cliente").Ok);
    }

    [Fact]
    public void ChequeDevuelto_PideElCliente_YElComprobanteSaleASuNombre()
    {
        var k = Cuenta(); var c = Conc(k); var m = Motor(c, k);
        Cargar(m, c, CbanLado.Banco, 0, Mov(CbanLado.Banco, "2025-02-05", "CONSIGNACION CHEQUE", 500), Mov(CbanLado.Banco, "2025-02-07", "CHEQUE DEVUELTO FONDOS INSUFICIENTES", -500, "88"),
            Mov(CbanLado.Banco, "2025-02-08", "CHEQUE DEVUELTO FONDOS INSUFICIENTES", -70, "89"));
        Cargar(m, c, CbanLado.Libros, 0, Mov(CbanLado.Libros, "2025-02-05", "RECIBO DE CAJA", 500, "9", "CLIENTE UNO"));
        m.AplicarReglas();
        Guid Id(decimal v) => c.Renglones.Single(r => r.Movimientos.Count == 1 && CbanMotor.Dif(r) == v).Id;
        Assert.All(c.Renglones.Where(r => r.Movimientos.Count == 1), r => Assert.Null(r.ClaseCodigo)); // la descripcion no dice quien lo giro
        Assert.Contains("Escriba el cliente", m.Clasificar(Id(-500), CbanClases.ChequeDevuelto, null).Error);
        Assert.True(m.Clasificar(Id(-500), CbanClases.ChequeDevuelto, null, "CLIENTE UNO", "900111").Ok);
        Assert.True(m.Clasificar(Id(-70), CbanClases.ChequeDevuelto, null, "CLIENTE DOS", "900222").Ok);
        Assert.True(m.ProponerAjustes(Seq()).Ok);
        var a = Assert.Single(c.Comprobantes);
        Assert.Equal([("CLIENTE DOS", "900222", 70m), ("CLIENTE UNO", "900111", 500m)],
            a.Lineas.Where(l => l.CuentaContable == "130505").Select(l => (l.Tercero!, l.Nit!, l.Debito)).OrderBy(l => l.Item1, StringComparer.Ordinal));
        Assert.Equal(570, a.Lineas.Single(l => l.CuentaContable == k.CuentaContable).Credito);
        Assert.Equal(0, m.EstadoCuenta().PorExplicar);
    }

    [Fact]
    public void AvisoDelNitDelBanco_NombraLosComprobantesQueSalieronSinEl()
    {
        var (m, c, k) = Mes(); k.Nit = null;
        string? Aviso(bool editable = true) => CbanCatalogo.AvisoNitBanco(CbanConfigService.Dto(k), editable, c.Comprobantes.Select(a => new CbanComprobanteDto(a.Id, a.Codigo, a.Concepto, a.Fecha, a.Estado, a.Motivo, a.NumeroErp, CbanMotor.Valor(a),
            a.Lineas.Select(l => new CbanLineaDto(l.CuentaContable, l.NombreCuenta, l.Tercero, l.Nit, l.Debito, l.Credito)).ToList())).ToList());
        Assert.Contains("antes de proponer ajustes", Aviso()); // antes de proponer: ahorra rehacerlos
        Assert.Null(Aviso(editable: false));
        var seq = Seq();
        Assert.True(m.ProponerAjustes(seq).Ok);
        var a1 = Assert.Single(c.Comprobantes);
        Assert.StartsWith($"Sale sin el NIT del banco: {a1.Codigo}. Escr\u00edbalo", Aviso());
        Assert.StartsWith($"Sale sin el NIT del banco: {a1.Codigo}.", Aviso(editable: false)); // el contador tambien lo ve en revision

        k.Nit = "860999111"; // escribirlo en la cuenta no cambia el comprobante que ya salio
        Assert.Contains("La cuenta ya lo tiene", Aviso());
        Assert.True(m.Rechazar(a1.Id, "Falta el NIT").Ok);
        Assert.True(m.ProponerAjustes(seq).Ok);
        Assert.Equal(2, c.Comprobantes.Count);
        Assert.Null(Aviso());
    }

    [Fact]
    public void ChequeDevuelto_NoSirveParaDineroQueEntra_NiAlConciliarSinCliente()
    {
        var k = Cuenta(); var c = Conc(k); var m = Motor(c, k);
        Cargar(m, c, CbanLado.Banco, 0, Mov(CbanLado.Banco, "2025-02-05", "ABONO", 300), Mov(CbanLado.Banco, "2025-02-07", "CHEQUE DEVUELTO", -500));
        Cargar(m, c, CbanLado.Libros, 0, Mov(CbanLado.Libros, "2025-02-05", "NOTA", 300 - 1, "9"));
        Guid Id(string d) => c.Renglones.Single(r => r.Movimientos.Any(z => z.Descripcion == d)).Id;
        Assert.Contains("sac\u00f3", m.Clasificar(Id("ABONO"), CbanClases.ChequeDevuelto, null, "CLIENTE").Error);
        Guid[] ids = [Id("ABONO"), Id("CHEQUE DEVUELTO")];
        Assert.Contains("Escriba el cliente", m.Cruzar(ids, CbanClases.ChequeDevuelto, null).Error);
        Assert.True(m.Cruzar(ids, CbanClases.ChequeDevuelto, null, tercero: "CLIENTE", nit: "900").Ok);
        Assert.True(m.ProponerAjustes(Seq()).Ok);
        var l = c.Comprobantes.Single().Lineas.Single(z => z.CuentaContable == "130505");
        Assert.Equal(("CLIENTE", "900", 200m), (l.Tercero, l.Nit, l.Debito));
    }

    [Fact]
    public void Flujo_NadieRevisaLoSuyo_YElMesSiguienteAbreConElCierre()
    {
        var (m, c, k) = Mes();
        Assert.Contains("Falta 1 rengl\u00f3n", m.Enviar().Error);
        Assert.True(m.ProponerAjustes(Seq()).Ok);
        Assert.Equal(0, m.EstadoCuenta().PorExplicar);
        Assert.True(m.Enviar().Ok);
        Assert.False(Motor(c, k, Auxiliar).Aprobar().Ok);
        Assert.False(Motor(c, k, Representante).Aprobar().Ok); // todavia la tiene el contador
        Assert.True(Motor(c, k, Contador).Aprobar().Ok);
        Assert.Equal(CbanEstado.PorAprobar, c.Estado);
        Assert.True(Motor(c, k, Representante).Aprobar().Ok);

        var cont = Motor(c, k, Contador);
        Assert.Contains("Falta exportar AJ-0001", cont.Cerrar().Error);
        Assert.True(cont.MarcarExportados(c.Comprobantes.Select(a => a.Id).ToList()).Ok);
        Assert.Contains("Falta comprobar", cont.Cerrar().Error);
        // Otro valor el mismo dia se avisa; el correcto se reconoce aunque el ERP le ponga su propio numero.
        var (_, malo) = cont.Comprobar("a.xlsx", [new(new(2025, 2, 28), "CD", "9", -11m)]);
        Assert.Equal(1, malo!.Distintos);
        Assert.Contains("tiene otro valor", cont.Cerrar().Error);
        var (_, bien) = cont.Comprobar("b.xlsx", [new(new(2025, 2, 3), "CE", "0001", -300m), new(new(2025, 2, 28), "CD", "9", -10m)]);
        Assert.Equal(1, bien!.Iguales);
        Assert.Equal("CD 9", c.Comprobantes.Single().NumeroErp);
        Assert.False(Motor(c, k, Auxiliar).Cerrar().Ok);
        Assert.True(cont.Cerrar().Ok);
        Assert.Equal(490, c.SaldoLibrosAjustado); // 1000 - 300 - 200 - 10

        var s = CbanMotor.Crear(k, new(2025, 3, 1), "CB-0002", c, false);
        Assert.Equal(690, s.SaldoInicialBanco); Assert.Equal(490, s.SaldoInicialLibros);
        Assert.Equal(CbanClases.ChequeGirado, Assert.Single(s.Renglones).ClaseCodigo);
        // El banco cobra el cheque en marzo: lo reconoce la regla del mes anterior y todo queda explicado.
        var ms = Motor(s, k);
        Cargar(ms, s, CbanLado.Banco, 0, Mov(CbanLado.Banco, "2025-03-04", "PAGO CHEQUE 005512", -200));
        s.SaldoFinalLibros = s.SaldoInicialLibros;
        Assert.Equal(1, ms.AplicarReglas().Cruces);
        Assert.Equal(0, ms.EstadoCuenta().PorExplicar);

        // Se reabre febrero: marzo se conserva, queda en pausa y se actualiza al volver a cerrar.
        Assert.True(cont.Reabrir("Faltaba un pago", ms).Ok);
        Assert.Equal(2, c.Revision); Assert.Equal("CB-0001", s.EnPausaPor);
        var cheque = c.Renglones.Single(r => r.Estado == CbanEstadoRenglon.EnEsperaDelBanco);
        cheque.Estado = CbanEstadoRenglon.Conciliado; c.SaldoLibrosAjustado = 490;
        Assert.True(ms.Sincronizar(c).Ok);
        Assert.Null(s.EnPausaPor);
        Assert.Equal(CbanEstadoRenglon.SinCruzar, Assert.Single(s.Renglones).Estado); // el cobro del banco se queda, la partida sale
    }

    [Fact]
    public void Pdf_DudaDondeElSaldoImpresoNoSale_YLaTarjetaCambiaDeSigno()
    {
        static CbanFilaPdf F(decimal v, decimal? s) => new(new(2025, 2, 3), "X", null, v, s);
        bool[] D(decimal? ini, params CbanFilaPdf[] fs) => CbanPdfService.MarcarDudas(fs, ini).Select(f => f.Dudoso).ToArray();
        Assert.Equal([false, true, false], D(100, F(-10, 90), F(-25, 70), F(5, 75)));
        Assert.Equal([false, false, false], D(100, F(5, 75), F(-20, 70), F(-10, 90)));   // del mas nuevo al mas viejo
        Assert.Equal([false, false], D(100, F(-10, null), F(-25, 70)));                 // sin saldo en todos no hay prueba
        Assert.Equal([false, false, false], D(0, F(1, 500), F(2, 500), F(3, 500)));      // un saldo por dia no es corrido

        var l = new CbanLectura(new Dictionary<string, string>(), ",", true, null, null, new("4111", 100, 120, [F(20, 120)], true));
        var (t, l2, e) = CbanLector.DesdePdf([1], "t.PDF", CbanLado.Banco, l);
        Assert.Null(e); Assert.Equal((-100m, -120m), (l2!.SaldoInicial, l2.SaldoFinal));
        var k = Cuenta(tipo: CbanTipoCuenta.TarjetaCredito); var c = Conc(k); c.TieneSaldosIniciales = true;
        var r = CbanLector.Revisar(c, k, [], t!, CbanLado.Banco, l2);
        Assert.False(r.HayError, r.PrimerError); Assert.Equal(-20, Assert.Single(r.Movimientos).Valor);
    }

    [Fact]
    public void ChequeConOtroNumero_NoSeCruzaAunqueElValorSeaIgual()
    {
        var k = Cuenta(); var c = Conc(k); var m = Motor(c, k);
        Cargar(m, c, CbanLado.Banco, 0, Mov(CbanLado.Banco, "2025-02-03", "PAGO CHEQUE 0101", -500));
        Cargar(m, c, CbanLado.Libros, 0, Mov(CbanLado.Libros, "2025-02-03", "CHEQUE 102", -500, "1"), Mov(CbanLado.Libros, "2025-02-04", "CHEQUE 101", -500, "2"));
        m.AplicarReglas();
        var r = Assert.Single(c.Renglones, z => z.Estado == CbanEstadoRenglon.Conciliado);
        Assert.Contains(r.Movimientos, z => z.Comprobante == "2");
    }

    [Fact]
    public void PagosIdenticosElMismoDia_QuedanParaUnaPersona()
    {
        var k = Cuenta(); var c = Conc(k); var m = Motor(c, k);
        Cargar(m, c, CbanLado.Banco, 0, Mov(CbanLado.Banco, "2025-02-03", "TRANSFERENCIA", -500), Mov(CbanLado.Banco, "2025-02-03", "TRANSFERENCIA", -500));
        Cargar(m, c, CbanLado.Libros, 0, Mov(CbanLado.Libros, "2025-02-03", "PAGO", -500, "1", "A"), Mov(CbanLado.Libros, "2025-02-03", "PAGO", -500, "2", "B"));
        Assert.Equal(0, m.AplicarReglas().Cruces);
        var ps = m.Proponer();
        Assert.Equal(2, ps.Count); Assert.All(ps, p => Assert.False(p.Segura));
    }

    [Fact]
    public void Datafono_SeparaImpuestosYRetenciones_YCuadra()
    {
        var k = Cuenta(); var c = Conc(k); var m = Motor(c, k);
        Cargar(m, c, CbanLado.Banco, 0, Mov(CbanLado.Banco, "2025-02-05", "ABONO DATAFONO", 950000));
        Cargar(m, c, CbanLado.Libros, 0, Mov(CbanLado.Libros, "2025-02-04", "VENTA TARJETA", 1000000, "7", "VENTAS"));
        Assert.True(m.Confirmar(m.Proponer()).Ok);
        Assert.Contains("Falta repartir", m.ProponerAjustes(Seq()).Error);
        var r = m.Repartibles().Single();
        IReadOnlyDictionary<Guid, IReadOnlyDictionary<string, decimal?>> V(decimal? iva, decimal? rf, decimal? ri, decimal? rc) => new Dictionary<Guid, IReadOnlyDictionary<string, decimal?>> { [r.Id] = new Dictionary<string, decimal?> { ["iva"] = iva, ["rf"] = rf, ["ri"] = ri, ["rc"] = rc } };
        Assert.Contains("Falta el valor", m.Repartir(V(4000, null, 0, 0)).Error);
        Assert.Contains("suman", m.Repartir(V(40000, 15000, 0, 0)).Error);
        Assert.True(m.Repartir(V(4000, 15000, 5000, 3000)).Ok);
        Assert.True(m.ProponerAjustes(Seq()).Ok);
        var ls = c.Comprobantes.Single().Lineas;
        Assert.Equal(23000, ls.Single(l => l.CuentaContable == "530515").Debito); // comision = resto
        Assert.Equal(50000, ls.Single(l => l.CuentaContable == k.CuentaContable).Credito);
        Assert.Equal(ls.Sum(l => l.Debito), ls.Sum(l => l.Credito));
        Assert.Equal(0, m.EstadoCuenta().PorExplicar);

        // Si el comprobante se rechaza por un reparto malo, el renglon vuelve con sus valores y se pueden corregir.
        Assert.True(m.Rechazar(c.Comprobantes.Single().Id, "La retencion no es esa").Ok);
        Assert.Equal(15000, CbanMotor.Partes(m.Repartibles().Single())["rf"]);
        Assert.True(m.Repartir(V(4000, 14000, 5000, 3000)).Ok);
        Assert.True(m.ProponerAjustes(Seq()).Ok);
        ls = c.Comprobantes.Single(a => a.Estado == CbanEstadoComprobante.Propuesto).Lineas;
        Assert.Equal(24000, ls.Single(l => l.CuentaContable == "530515").Debito);
    }

    [Fact]
    public void Datafono_UnAbonoDeVariosDias_VaEnUnSoloComprobantePorAbono()
    {
        var k = Cuenta(); var c = Conc(k); var m = Motor(c, k);
        Cargar(m, c, CbanLado.Banco, 0, Mov(CbanLado.Banco, "2025-02-10", "ABONO DATAFONO", 5820000), Mov(CbanLado.Banco, "2025-02-12", "ABONO DATAFONO", 970000));
        Cargar(m, c, CbanLado.Libros, 0,
            Mov(CbanLado.Libros, "2025-02-07", "VENTAS DEL DIA", 2000000, "1", "VENTAS CON TARJETA"), Mov(CbanLado.Libros, "2025-02-08", "VENTAS DEL DIA", 2500000, "2", "VENTAS CON TARJETA"),
            Mov(CbanLado.Libros, "2025-02-09", "VENTAS DEL DIA", 1500000, "3", "VENTAS CON TARJETA"), Mov(CbanLado.Libros, "2025-02-09", "ABONO FACTURA", 1900000, "4", "OTRO CLIENTE"),
            Mov(CbanLado.Libros, "2025-02-11", "VENTAS DEL DIA", 1000000, "5", "VENTAS CON TARJETA"));
        var ps = m.Proponer().Where(p => p.ClaseCodigo == CbanClases.Datafono).ToList();
        Assert.Equal([2, 4], ps.Select(p => p.Renglones.Count).Order());
        Assert.All(ps, p => Assert.True(p.Segura));
        Assert.True(m.Confirmar(ps).Ok);
        Assert.True(m.Repartir(m.Repartibles().ToDictionary(r => r.Id, _ => (IReadOnlyDictionary<string, decimal?>)new Dictionary<string, decimal?> { ["iva"] = 0, ["rf"] = 0, ["ri"] = 0, ["rc"] = 0 })).Ok);
        Assert.True(m.ProponerAjustes(Seq()).Ok);
        Assert.Equal([30000m, 180000m], c.Comprobantes.Select(CbanMotor.Valor).Order());
        Assert.Contains(c.Comprobantes, a => a.Concepto.EndsWith("10/02/2025", StringComparison.Ordinal));
    }

    [Fact]
    public void Datafono_SiCabenVariosTramos_LaPropuestaSaleSinMarcar()
    {
        var k = Cuenta(); var c = Conc(k); var m = Motor(c, k);
        Cargar(m, c, CbanLado.Banco, 0, Mov(CbanLado.Banco, "2025-02-10", "ABONO DATAFONO", 1950000));
        Cargar(m, c, CbanLado.Libros, 0, Mov(CbanLado.Libros, "2025-02-07", "VENTAS", 1000000, "1", "V"), Mov(CbanLado.Libros, "2025-02-08", "VENTAS", 1000000, "2", "V"), Mov(CbanLado.Libros, "2025-02-09", "VENTAS", 1000000, "3", "V"));
        var p = m.Proponer().Single();
        Assert.False(p.Segura); Assert.Equal(3, p.Renglones.Count);
    }

    [Fact]
    public void Centavos_ExigenComprobante_YGmfEnDosCuentasNoPierdeCentavos()
    {
        var k = Cuenta(); var c = Conc(k); var m = Motor(c, k, ajustes: new CbanAjustes { TenantId = CbanPrueba.Tenant, Gmf50 = true });
        Cargar(m, c, CbanLado.Banco, 0, Mov(CbanLado.Banco, "2025-02-05", "PAGO", -100.40m), Mov(CbanLado.Banco, "2025-02-06", "GRAVAMEN 4X1000", -33.33m));
        Cargar(m, c, CbanLado.Libros, 0, Mov(CbanLado.Libros, "2025-02-05", "PAGO", -100, "7"));
        m.AplicarReglas();
        Assert.Equal(1, m.EstadoCuenta().RenglonesConCentavos);
        Assert.True(m.ProponerAjustes(Seq()).Ok);
        Assert.Equal(0.40m, c.Comprobantes.Single(a => a.Concepto == CbanMotor.AjusteAlPeso).Lineas.Single(l => l.CuentaContable == "539581").Debito);
        var g = c.Comprobantes.Single(a => a.Concepto == CbanMotor.GastosDelMes);
        Assert.Equal(33.33m, g.Lineas.Sum(l => l.Debito)); Assert.Equal(33.33m, g.Lineas.Sum(l => l.Credito));
        Assert.Contains(g.Lineas, l => l.CuentaContable == "531520");
        Assert.True(m.Enviar().Ok);
    }

    [Fact]
    public void CuentasDeLaEmpresa_ReemplazanLasDeEjemplo_YLasDemasSiguenIgual()
    {
        var aj = new CbanAjustes { TenantId = CbanPrueba.Tenant };
        Assert.Equal(11, CbanCatalogo.CuentasDeAsiento.Count);
        Assert.Equal(11, CbanCatalogo.CuentasDeAsiento.Select(d => d.Clave).Distinct().Count());
        aj.CuentasJson = "{\"centavos_contra\":{\"Cuenta\":\"531595\",\"Nombre\":\"Redondeos\"},\"descuento_datafono.iva\":{\"Cuenta\":\"240899\",\"Nombre\":\"IVA propio\"}}";
        var k = Cuenta(); var c = Conc(k); var m = Motor(c, k, ajustes: aj);
        Cargar(m, c, CbanLado.Banco, 0, Mov(CbanLado.Banco, "2025-02-05", "PAGO", -100.40m));
        Cargar(m, c, CbanLado.Libros, 0, Mov(CbanLado.Libros, "2025-02-05", "PAGO", -100, "7"));
        m.AplicarReglas();
        Assert.True(m.ProponerAjustes(Seq()).Ok);
        var l = c.Comprobantes.Single().Lineas.Single(z => z.Debito > 0);
        Assert.Equal(("531595", "Redondeos", 0.40m), (l.CuentaContable, l.NombreCuenta, l.Debito));
        Assert.Equal("240899", CbanCatalogo.CuentaDe(aj, CbanCatalogo.ClaveParte(CbanClases.Datafono, "iva")).Cuenta);
        Assert.Equal("429581", CbanCatalogo.CuentaDe(aj, CbanCatalogo.CentavosAFavor).Cuenta);
    }

    [Fact]
    public void Dolares_UsaLaTasaDeCadaDia_YCalculaLaDiferenciaEnCambio()
    {
        var k = Cuenta(tipo: CbanTipoCuenta.Dolares); var c = Conc(k); var m = Motor(c, k);
        Cargar(m, c, CbanLado.Banco, 1000, Mov(CbanLado.Banco, "2025-02-05", "COMISION", -10));
        Cargar(m, c, CbanLado.Libros, 1000); c.SaldoLibrosPesos = 4_000_000;
        m.AplicarReglas();
        Assert.Contains("tasa", m.ProponerAjustes(Seq()).Error);
        Assert.True(m.GuardarTasas(new Dictionary<DateOnly, decimal> { [new(2025, 2, 5)] = 4100, [new(2025, 2, 28)] = 4200 }).Ok);
        Assert.True(m.ProponerAjustes(Seq()).Ok);
        Assert.Equal(41000, c.Comprobantes.Single(a => a.Concepto == CbanMotor.GastosDelMes).Lineas.Sum(l => l.Debito));
        // 990 x 4200 = 4.158.000; libros en pesos 4.000.000 - 41.000 = 3.959.000; diferencia 199.000 a favor.
        Assert.Equal(199000, c.Comprobantes.Single(a => a.Concepto == CbanMotor.DiferenciaEnCambio).Lineas.Single(l => l.CuentaContable == "421020").Credito);
        Assert.Equal(0, m.Cambio());
        Assert.Null(m.Enviar().Error);
    }

    [Fact]
    public void Reversar_DevuelveLosRenglones_YElReversoTieneLineasContrarias()
    {
        var (m, c, k) = Mes();
        m.ProponerAjustes(Seq()); m.Enviar(); Motor(c, k, Contador).Aprobar(); Motor(c, k, Representante).Aprobar();
        var a = c.Comprobantes.Single();
        Motor(c, k, Contador).MarcarExportados([a.Id]);
        Assert.False(Motor(c, k, Contador).Anular("x").Ok);
        Assert.True(Motor(c, k, Contador).Reversar(a.Id, "Valor equivocado", () => "AJ-0002").Ok);
        Assert.Equal(CbanEstado.Devuelta, c.Estado);
        var rev = c.Comprobantes.Single(z => z.ReversaDeId == a.Id);
        Assert.Equal(0, a.Lineas.Concat(rev.Lineas).GroupBy(l => l.CuentaContable).Max(g => Math.Abs(g.Sum(l => l.Debito - l.Credito))));
        Assert.Single(c.Renglones, r => r.Estado == CbanEstadoRenglon.SinCruzar);
    }

    // ------------------------------------------ Lector ------------------------------------------

    private static byte[] Libro(params object?[][] filas)
    {
        using var wb = new XLWorkbook(); var ws = wb.AddWorksheet("1_EXTRACTO");
        for (var i = 0; i < filas.Length; i++) { for (var j = 0; j < filas[i].Length; j++) { ws.Cell(i + 1, j + 1).Value = XLCellValue.FromObject(filas[i][j]); } }
        using var ms = new MemoryStream(); wb.SaveAs(ms); return ms.ToArray();
    }

    private static CbanRevision Revisar(byte[] b, string nombre, CbanLado lado, CbanConciliacion? c = null, CbanCuenta? k = null, string dec = ",", decimal? ini = null, decimal? fin = null)
    {
        k ??= Cuenta(); c ??= Conc(k);
        var (t, e) = CbanLector.Leer(b, nombre, lado); Assert.Null(e);
        return CbanLector.Revisar(c, k, [k], t!, lado, new(CbanLector.Columnas(t!, lado, null), dec, false, ini, fin));
    }

    [Fact]
    public void Lector_FormatoRealDelBanco_ConTitulosTotalesYAbonoCargo()
    {
        var b = Libro(["EXTRACTO BANCARIO"], [], ["Empresa: PRUEBA   Banco: Uno"], [],
            ["FECHA", "DESCRIPCION", "SUCURSAL", "REFERENCIA", "VALOR", "ABONO", "CARGO", "SALDO"],
            [new DateTime(2025, 2, 1), "IMPTO GOBIERNO 4X1000", "", "", null, 0, 347.43, 7230103.43], [new DateTime(2025, 2, 4), "REV CUOTA MANEJO", "", "", null, 4909, 0, 7235012.43], [],
            ["TOTALES", null, null, null, 0, 4909, 347.43], [], ["OPCIONES DE VALOR: use VALOR si el banco lo trae"]);
        var r = Revisar(b, "x.xlsx", CbanLado.Banco);
        Assert.False(r.HayError, r.PrimerError);
        Assert.Equal([-347.43m, 4909m], r.Movimientos.Select(m => m.Valor));
        Assert.Equal(7230450.86m, r.SaldoInicial); Assert.Equal(7235012.43m, r.SaldoFinal);
    }

    [Fact]
    public void Lector_Csv_DecimalEstricto_YAvisaLoQueNoCuadra()
    {
        var b = Encoding.Latin1.GetBytes("Fecha;Descripci\u00f3n;Referencia;Valor;Saldo\n03/02/2025;\"PAGO; VARIOS\";1;-1.234,50;8.765,50\n04/02/2025;ABONO;2;100,00;8.865,50\n");
        var r = Revisar(b, "x.csv", CbanLado.Banco);
        Assert.False(r.HayError, r.PrimerError);
        Assert.Equal("PAGO; VARIOS", r.Movimientos[0].Descripcion); Assert.Equal(10000, r.SaldoInicial);
        Assert.Contains("no se pueden leer", Revisar(b, "x.csv", CbanLado.Banco, dec: ".").PrimerError);
        Assert.Contains("no cuadra", Revisar(b, "x.csv", CbanLado.Banco, fin: 9000).PrimerError);
        var c = Conc(Cuenta()); c.SaldoInicialBanco = 9999;
        Assert.Contains("el mes anterior cerr\u00f3 en", Revisar(b, "x.csv", CbanLado.Banco, c).PrimerError);
        Assert.Contains("Elija el archivo del mes correcto", Revisar(b, "x.csv", CbanLado.Banco, Conc(Cuenta(), "2025-03-01")).PrimerError);
        var sin = Encoding.UTF8.GetBytes("Fecha;Descripcion;Valor\n03/02/2025;PAGO;-10,00\n");
        Assert.Contains("Escriba el saldo final", Revisar(sin, "x.csv", CbanLado.Banco, ini: 100).PrimerError);
        Assert.False(Revisar(sin, "x.csv", CbanLado.Banco, ini: 100, fin: 90).HayError);
    }

    [Theory]
    [InlineData("1.234,5", ",", "1234.5")]
    [InlineData("(1,234.56)", ".", "-1234.56")]
    [InlineData("$ 20-", ",", "-20")]
    [InlineData("1.234", ".", "1.234")]
    [InlineData("1,234,5", ",", null)]
    [InlineData("12.34", ",", null)]
    public void Lector_Numero(string s, string dec, string? esperado)
        => Assert.Equal(esperado is null ? null : decimal.Parse(esperado, System.Globalization.CultureInfo.InvariantCulture), CbanLector.Numero(s, dec));
}
