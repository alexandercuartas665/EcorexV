using Ecorex.Application.PreciosTransferencia;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.Tests;

/// <summary>Sujecion de Precios de Transferencia, con las cifras de los casos del manual (AG 2025, UVT 49.799).</summary>
public sealed class PtSujecionTests
{
    private const decimal MM = 1_000_000m;
    private static readonly PtTopes Ag2025 = new(49_799, 100_000, 61_000, 45_000, 10_000, 81_000_000,
        new HashSet<string> { "Bahamas", "Qatar" });

    private static PtSujecionResultado Calc(decimal patrimonio, decimal ingresos, PtOperacionCalculo[] ops, bool grupo = false,
        PtRolCbc rol = PtRolCbc.Notifica, decimal consolidados = 0)
        => PtSujecion.Calcular(new PtCifras(patrimonio * MM, ingresos * MM, grupo, rol, consolidados * MM, ops), Ag2025);

    // EMPRESA DEMO de la maqueta; el principal del prestamo cambia por caso.
    private static PtSujecionResultado EmpresaDemo(decimal? principal, string paisServicios = "Espa\u00f1a", params PtOperacionCalculo[] mas)
        => Calc(9000, 4700,
        [
            new("30", "Bahamas", 2600 * MM), new("33", paisServicios, 380 * MM), new("01", "M\u00e9xico", 2450 * MM),
            new("42", "Panam\u00e1", 95 * MM, principal * MM), new("55", "Panam\u00e1", 120 * MM), .. mas
        ], grupo: true, consolidados: 900_000);

    private static PtTipoResultado Tipo(PtSujecionResultado r, string t) => Assert.Single(r.Tipos, x => x.Tipo == t);

    private static PtSujecionResultado Con(bool soloJnc, bool noReflejadas, decimal patrimonio, params PtOperacionCalculo[] ops)
        => PtSujecion.Calcular(new PtCifras(patrimonio * MM, 1000 * MM, true, PtRolCbc.Notifica, 0, ops), Ag2025 with { Criterio = new(soloJnc, noReflejadas) });

    /// <summary>Pequena: declara solo por JNC. El tipo 30 pasa de 45.000 UVT con Chile; con Bahamas apenas 2.008 UVT.</summary>
    [Theory]
    [InlineData(false, 1000, true)]
    [InlineData(true, 1000, false)]
    [InlineData(true, 9000, true)] // por tamano: siempre los dos topes
    public void Opcion5_TopeDeQuienDeclaraSoloPorJnc(bool soloJnc, int patrimonio, bool documenta)
    {
        var r = Con(soloJnc, false, patrimonio, new("30", "Chile", 2600 * MM), new("30", "Bahamas", 100 * MM));
        Assert.True(r.Declaracion.Aplica);
        Assert.Equal(documenta, r.InformeLocal.Aplica);
        Assert.Equal(documenta, r.InformeMaestro.Aplica);
    }

    [Fact]
    public void Opcion5_LaParteJncSobreSuTopeDocumentaIgual()
    {
        Assert.True(Con(true, false, 1000, new PtOperacionCalculo("30", "Bahamas", 600 * MM)).InformeLocal.Aplica);
        // Prestamo sin principal: solo estorba si es con JNC, porque el resto no cuenta.
        Assert.Empty(Con(true, false, 1000, new PtOperacionCalculo("36", "Bahamas", MM), new PtOperacionCalculo("42", "Chile", MM)).Incompletos);
        Assert.Equal(["42"], Con(true, false, 1000, new PtOperacionCalculo("36", "Bahamas", MM), new PtOperacionCalculo("42", "Bahamas", MM)).Incompletos);
    }

    [Fact]
    public void Opcion6_LosTipos61A63ConJnc()
    {
        Assert.False(Con(false, false, 1000, new PtOperacionCalculo("61", "Bahamas", 900 * MM)).Declaracion.Aplica);
        Assert.False(Con(false, true, 1000, new PtOperacionCalculo("61", "Chile", 900 * MM)).Declaracion.Aplica); // sin JNC no obligan
        var r = Con(false, true, 1000, new PtOperacionCalculo("61", "Bahamas", 900 * MM));
        Assert.True(r.Declaracion.Aplica);
        Assert.Contains("61 a 63", r.Declaracion.Motivo);
        Assert.False(r.InformeLocal.Aplica); // se declaran, nunca se documentan
        Assert.True(Tipo(r, "61").Declara);
    }

    [Fact]
    public void Opciones5Y6_SeCombinan()
    {
        PtOperacionCalculo[] ops = [new("61", "Bahamas", 10 * MM), new("30", "Chile", 2600 * MM)];
        Assert.False(Con(false, false, 1000, ops).Declaracion.Aplica);
        Assert.True(Con(false, true, 1000, ops).InformeLocal.Aplica);  // ahora declara, y el tipo 30 supera el tope general
        var r = Con(true, true, 1000, ops);
        Assert.True(r.Declaracion.Aplica);
        Assert.False(r.InformeLocal.Aplica);
    }

    [Theory]
    [InlineData(null, "2026-07-31")]
    [InlineData(20, "2026-08-20")]
    public void DiasDeElaboracion_SalenDelAno(int? dias, string limite)
    {
        var p = PtCatalogo.CrearBase(Guid.NewGuid(), 2025);
        p.DiasElaboracion = dias;
        var (fecha, porque) = PtLimite.Proponer(new DateOnly(2026, 7, 15), new DateOnly(2026, 9, 9), [], PtReglas.De(p));
        Assert.Equal(DateOnly.Parse(limite, System.Globalization.CultureInfo.InvariantCulture), fecha);
        Assert.Contains($"{dias ?? 40} d\u00edas de elaboraci\u00f3n", porque);
    }

    [Fact]
    public void Catalogo_Tiene63TiposUnicos()
    {
        Assert.Equal(63, PtSujecion.Tipos.Select(t => t.Codigo).Distinct().Count());
        Assert.Equal(["13", "42"], PtSujecion.Tipos.Where(t => t.EsPrestamo).Select(t => t.Codigo));
    }

    [Fact]
    public void A01_ClienteNuevoDeGrupo_TieneLasCuatroObligaciones()
    {
        var r = Calc(6000, 4000, [new("30", "Estados Unidos", 2500 * MM)], grupo: true);
        Assert.True(r.Declaracion.Aplica && r.InformeLocal.Aplica && r.InformeMaestro.Aplica && r.PaisPorPais.Aplica);
        Assert.False(r.PresentaPaisPorPais);
    }

    [Fact]
    public void B01_EmpresaPequena_SoloDeclaraSiOperaConJnc()
    {
        var sin = Calc(1000, 1000, [new("36", "Chile", 100 * MM)]);
        Assert.False(sin.Declaracion.Aplica);
        var con = Calc(1000, 1000, [new("36", "Bahamas", 100 * MM)]);
        Assert.True(con.Declaracion.Aplica);
        Assert.Contains("no cooperante", con.Declaracion.Motivo);
        Assert.False(con.InformeLocal.Aplica);
    }

    [Theory]
    [InlineData(1800, 36_145, false)]
    [InlineData(2500, 50_202, true)]
    public void B02_ElPrestamoSeMidePorElPrincipal(int principal, int uvt, bool documenta)
    {
        var t = Tipo(EmpresaDemo(principal), "42");
        Assert.Equal(uvt, Math.Round(t.Uvt));
        Assert.Equal(documenta, t.Documenta);
    }

    [Fact]
    public void NR07_PrestamoSinPrincipal_QuedaIncompleto()
    {
        var r = EmpresaDemo(null);
        Assert.True(Tipo(r, "42").Incompleta);
        Assert.Equal(["42"], r.Incompletos);
        var con = Tipo(EmpresaDemo(4400), "42");
        Assert.True(con.Documenta);
        Assert.False(con.Incompleta);
        Assert.Equal(88_355, Math.Round(con.Uvt));
    }

    [Theory]
    [InlineData(PtRolCbc.MatrizResidente, 4_400_000, true)]
    [InlineData(PtRolCbc.SustitutaDesignada, 4_400_000, true)]
    [InlineData(PtRolCbc.Notifica, 4_400_000, false)]
    [InlineData(PtRolCbc.MatrizResidente, 900_000, false)]
    public void B04_PresentaElPaisPorPais_SoloConPapelYUmbral(PtRolCbc rol, int consolidados, bool presenta)
    {
        var r = Calc(12000, 9000, [new("30", "Suiza", 5000 * MM)], grupo: true, rol: rol, consolidados: consolidados);
        Assert.Equal(presenta, r.PresentaPaisPorPais);
        Assert.True(r.PaisPorPais.Aplica);
    }

    /// <summary>3,9 billones son 78,3 millones de UVT de 2025 y 82,9 millones de UVT de 2024: el umbral de 81 millones queda en medio.</summary>
    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public void B04_LaUvtQueMideElConsolidado_EsOpcionDelAno(bool anterior, bool presenta)
    {
        var topes = Ag2025 with { Anio = 2025, UvtAnterior = 47_065, Criterio = new PtCriterio { CbcUvtAnterior = anterior } };
        var r = PtSujecion.Calcular(new PtCifras(12000 * MM, 9000 * MM, true, PtRolCbc.MatrizResidente, 3_900_000 * MM, [new("30", "Suiza", 5000 * MM)]), topes);
        Assert.Equal(presenta, r.PresentaPaisPorPais);
        Assert.Equal(anterior, r.PaisPorPais.Cifra.Contains("(con la UVT de 2024, 47.065)"));
        Assert.Equal((anterior ? 2024 : 2025, anterior ? 47_065m : 49_799m), (topes.AnioUvtCbc, topes.UvtCbc));
        Assert.Equal(49_799m, (topes with { UvtAnterior = null }).UvtCbc); // sin el dato, la del ano
        Assert.Equal(r.Declaracion.Cifra, Calc(12000, 9000, [new("30", "Suiza", 5000 * MM)], grupo: true).Declaracion.Cifra); // lo demas sigue con la del ano
        var e = new PtEncargo();
        topes.Criterio.Fijar(e);
        Assert.Equal(anterior, PtCriterio.De(e).CbcUvtAnterior);
    }

    /// <summary>Sin la cifra no se concluye nada; por debajo del umbral, notificar o no es opcion del ano.</summary>
    [Fact]
    public void B04_BajoElUmbral_NotificaSegunLaOpcion_YSinDatoNoDiceCero()
    {
        PtConclusion Cbc(decimal consolidados, bool soloSobreTope, PtRolCbc rol = PtRolCbc.Notifica) => PtSujecion.Calcular(new PtCifras(12000 * MM, 9000 * MM, true, rol, consolidados * MM, [new("30", "Suiza", 5000 * MM)]),
            Ag2025 with { Criterio = new PtCriterio { CbcSoloSobreTope = soloSobreTope } }).PaisPorPais;
        Assert.True(Cbc(900_000, false).Aplica);
        Assert.False(Cbc(900_000, true).Aplica);
        Assert.Contains("opci\u00f3n del a\u00f1o", Cbc(900_000, true).Motivo);
        Assert.True(Cbc(4_400_000, true).Aplica);
        Assert.True(Cbc(0, true).Aplica);
        Assert.StartsWith("ingresos consolidados sin dato frente a", Cbc(0, false).Cifra);
        Assert.Contains("Faltan los ingresos consolidados", Cbc(0, false, PtRolCbc.MatrizResidente).Motivo);
        Assert.Single(default(PtCriterio).Frente(new PtCriterio { CbcSoloSobreTope = true }));
        var e = new PtEncargo();
        new PtCriterio { CbcSoloSobreTope = true }.Fijar(e);
        Assert.True(PtCriterio.De(e).CbcSoloSobreTope);
    }

    [Fact]
    public void S03_Tipo61_NoCuentaParaLaSujecion()
    {
        var r = EmpresaDemo(1800, mas: new PtOperacionCalculo("61", "Panam\u00e1", 500 * MM));
        var t = Tipo(r, "61");
        Assert.True(t is { Total: 500 * MM, Declara: true, Documenta: false, Incompleta: false });
        Assert.Equal(EmpresaDemo(1800).InformeLocal, r.InformeLocal);
        Assert.Equal(EmpresaDemo(1800).Declaracion, r.Declaracion);
    }

    [Fact]
    public void SinObligacionDeDeclarar_NingunTipoDiceQueSeDeclara()
    {
        var r = Calc(100, 100, [new("01", "Chile", 50 * MM), new("61", "Chile", 50 * MM)]);
        Assert.False(r.Declaracion.Aplica);
        Assert.Equal(2, r.Tipos.Count);
        Assert.All(r.Tipos, t => Assert.False(t.Declara));
    }

    [Fact]
    public void EgresoNoDeducible_SeDeclaraPeroNoSeDocumenta()
    {
        var r = Calc(9000, 4700, [new("36", "Chile", 5000 * MM, Deducible: false)]);
        Assert.True(r.Declaracion.Aplica);
        Assert.False(r.InformeLocal.Aplica);
        Assert.Contains("no deducible", Tipo(r, "36").Motivo);
        Assert.True(Calc(9000, 4700, [new("36", "Chile", 5000 * MM)]).InformeLocal.Aplica);
    }

    [Fact]
    public void S04_CadaObligacionGuardaReglaYCifra()
    {
        var r = EmpresaDemo(1800);
        Assert.Equal(["RN-PT-10", "RN-PT-11 y RN-PT-12", "RN-PT-14", "RN-PT-15"],
            new[] { r.Declaracion, r.InformeLocal, r.InformeMaestro, r.PaisPorPais }.Select(o => o.Regla));
        Assert.Contains("180.727 UVT frente a 100.000", r.Declaracion.Cifra);
        Assert.Contains("tipo 30: 52.210 UVT (JNC 52.210)", r.InformeLocal.Cifra);
    }

    [Fact]
    public void S06_ParteJnc_SeMidePorTipo()
    {
        var t = Tipo(EmpresaDemo(1800, "Qatar"), "33");
        Assert.Equal(7_631, Math.Round(t.JncUvt));
        Assert.False(t.Documenta);
        Assert.True(Tipo(Calc(9000, 4700, [new("33", "Qatar", 500 * MM)]), "33").Documenta);
    }

    [Fact]
    public void Topes_PatrimonioIgualObliga_TipoIgualNoDocumenta()
    {
        var uvt = Ag2025.Uvt;
        var r = PtSujecion.Calcular(new PtCifras(100_000 * uvt, 0, false, PtRolCbc.Notifica, 0, [new("30", "Chile", 45_000 * uvt)]), Ag2025);
        Assert.True(r.Declaracion.Aplica);
        Assert.False(r.InformeLocal.Aplica);
    }

    [Fact]
    public void SinOperaciones_NoHayObligacionesPorTamano()
    {
        var r = Calc(9000, 9000, []);
        Assert.False(r.Declaracion.Aplica);
        Assert.False(r.InformeLocal.Aplica);
    }

    [Fact]
    public void TipoDesconocido_SeRechaza() => Assert.Throws<ArgumentException>(() => Calc(1, 1, [new("99", "Chile", 1)]));
}
