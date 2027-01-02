using System.Globalization;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Naturaleza de un tipo de operacion del formato 1125.</summary>
public enum PtNaturaleza
{
    Ingreso,
    Egreso,
    /// <summary>Aportes a entidades extranjeras (59 y 60).</summary>
    Aporte,
    /// <summary>No reflejada en resultados (61 a 63): se declara y no se documenta (RN-PT-13).</summary>
    NoReflejada
}

public sealed record PtTipoOperacion(string Codigo, string Nombre, PtNaturaleza Naturaleza)
{
    /// <summary>Prestamos: el tope se mide por el principal y no por los intereses (RN-PT-12).</summary>
    public bool EsPrestamo => Codigo is "13" or "42";
}

/// <summary>
/// Opciones de la firma donde la norma admite dos lecturas. El valor por defecto es la opcion inicial: los dos topes para todos y
/// los tipos 61 a 63 no obligan; la certificacion del art. 118-1 se pide solo si la deuda pasa de 2 a 1. Un encargo activado conserva las suyas.
/// </summary>
public readonly record struct PtCriterio(bool SoloTopeJnc, bool NoReflejadasObligan)
{
    public const string NombreTope = "Tope de quien declara solo por operaciones con JNC";
    public const string NombreNoReflejadas = "Tipos 61 a 63 con JNC";
    public const string NombreCert118 = "Certificaci\u00f3n del art. 118-1";
    public const string NombreRelacion118 = "Relaci\u00f3n deuda a patrimonio del art. 118-1";
    public const string NombreCbc = "Integrante de un grupo que no llega al umbral del pa\u00eds por pa\u00eds";
    public const string NombreUvtCbc = "Pa\u00eds por pa\u00eds: UVT para medir los ingresos consolidados";
    public const decimal Relacion118Base = 2;

    private readonly decimal _relacion; // cero equivale a la base: asi dos criterios iguales lo son tambien al compararlos

    /// <summary>La certificacion se pide siempre que haya prestamos con vinculados, y no solo al pasar la relacion.</summary>
    public bool Cert118Siempre { get; init; }
    /// <summary>El integrante de un grupo que no llega al umbral tampoco notifica. Inicial: notifica igual.</summary>
    public bool CbcSoloSobreTope { get; init; }
    /// <summary>Los ingresos consolidados se miden con la UVT del ano en que se obtuvieron. Inicial: con la del ano gravable.</summary>
    public bool CbcUvtAnterior { get; init; }
    public decimal Relacion118 { get => _relacion == 0 ? Relacion118Base : _relacion; init => _relacion = value == Relacion118Base ? 0 : value; }

    public static PtCriterio De(PtParametroAnio p) => De(p.JncSoloTopeJnc, p.NoReflejadasJncObligan, p.Cert118Siempre, p.Relacion118, p.CbcSoloSobreTope, p.CbcUvtAnterior);
    /// <summary>Las opciones con que se activo el encargo.</summary>
    public static PtCriterio De(PtEncargo e) => De(e.JncSoloTopeJnc, e.NoReflejadasJncObligan, e.Cert118Siempre, e.Relacion118, e.CbcSoloSobreTope, e.CbcUvtAnterior);

    private static PtCriterio De(bool? soloJnc, bool? noReflejadas, bool? cert, decimal? relacion, bool? cbc, bool? uvtAnterior)
        => new(soloJnc ?? false, noReflejadas ?? false) { Cert118Siempre = cert ?? false, Relacion118 = relacion ?? Relacion118Base, CbcSoloSobreTope = cbc ?? false, CbcUvtAnterior = uvtAnterior ?? false };

    public void Fijar(PtEncargo e) => (e.JncSoloTopeJnc, e.NoReflejadasJncObligan, e.Cert118Siempre, e.Relacion118, e.CbcSoloSobreTope, e.CbcUvtAnterior) = (SoloTopeJnc, NoReflejadasObligan, Cert118Siempre, Relacion118, CbcSoloSobreTope, CbcUvtAnterior);

    public static string TextoTope(bool soloJnc) => soloJnc ? "solo el tope JNC" : "los dos topes";
    public static string TextoNoReflejadas(bool obligan) => obligan ? "obligan por s\u00ed solos a declarar" : "no obligan a declarar";
    public static string TextoCert118(bool siempre) => siempre ? "siempre que haya pr\u00e9stamos con vinculados" : "solo si se supera la relaci\u00f3n";
    public static string TextoCbc(bool soloSobreTope) => soloSobreTope ? "no notifica" : "notifica igual";
    public static string TextoUvtCbc(bool anterior) => anterior ? "la del a\u00f1o de los ingresos" : "la del a\u00f1o gravable";
    public static string TextoRelacion(decimal r) => $"{PtCatalogo.Numero(r)} a 1";

    /// <summary>En que se diferencia esta opcion de otra, en palabras.</summary>
    public IEnumerable<string> Frente(PtCriterio otra)
    {
        if (SoloTopeJnc != otra.SoloTopeJnc) { yield return $"{NombreTope}: {TextoTope(SoloTopeJnc)} -> {TextoTope(otra.SoloTopeJnc)}"; }
        if (NoReflejadasObligan != otra.NoReflejadasObligan) { yield return $"{NombreNoReflejadas}: {TextoNoReflejadas(NoReflejadasObligan)} -> {TextoNoReflejadas(otra.NoReflejadasObligan)}"; }
        if (Cert118Siempre != otra.Cert118Siempre) { yield return $"{NombreCert118}: {TextoCert118(Cert118Siempre)} -> {TextoCert118(otra.Cert118Siempre)}"; }
        if (Relacion118 != otra.Relacion118) { yield return $"{NombreRelacion118}: {TextoRelacion(Relacion118)} -> {TextoRelacion(otra.Relacion118)}"; }
        if (CbcSoloSobreTope != otra.CbcSoloSobreTope) { yield return $"{NombreCbc}: {TextoCbc(CbcSoloSobreTope)} -> {TextoCbc(otra.CbcSoloSobreTope)}"; }
        if (CbcUvtAnterior != otra.CbcUvtAnterior) { yield return $"{NombreUvtCbc}: {TextoUvtCbc(CbcUvtAnterior)} -> {TextoUvtCbc(otra.CbcUvtAnterior)}"; }
    }
}

/// <summary>Lo que miran las validaciones de los formularios y de la matriz: opciones del encargo y umbrales del ano.</summary>
public sealed record PtControl(PtCriterio Criterio, decimal TasaAlerta, decimal ToleranciaEeff)
{
    public const decimal TasaAlertaBase = 100, ToleranciaBase = 1;
    /// <summary>RN-PT-46: true si la suma distinta de 100 % impide enviar; si no, solo avisa.</summary>
    public bool SumaExigida { get; init; }
    public decimal ToleranciaSuma { get; init; }
    /// <summary>False solo en lo ya aceptado: esa exigencia llego despues.</summary>
    public bool FilasCompletas { get; init; } = true;
    public bool Suma100(decimal suma) => Math.Abs(suma - 100) <= Math.Max(ToleranciaSuma, 0.001m);
    public static readonly PtControl Base = new(default, TasaAlertaBase, ToleranciaBase);
    /// <summary>Para lo que la firma ya acepto: un umbral que cambio despues no lo vuelve incompleto.</summary>
    public PtControl YaAceptado() => this with { Criterio = Criterio with { Cert118Siempre = false, Relacion118 = decimal.MaxValue }, TasaAlerta = decimal.MaxValue, SumaExigida = false, FilasCompletas = false };
}

/// <summary>Topes del ano gravable, en UVT, y su lista de jurisdicciones. Salen de los parametros aprobados.</summary>
public sealed record PtTopes(decimal Uvt, decimal Patrimonio, decimal Ingresos, decimal TipoOperacion, decimal Jnc, decimal Cbc,
    IReadOnlySet<string> Jurisdicciones)
{
    public PtCriterio Criterio { get; init; }
    public int Anio { get; init; }
    /// <summary>UVT del ano anterior: la de sus parametros o, si no existen, la que se escribio en este ano.</summary>
    public decimal? UvtAnterior { get; init; }
    private bool ConAnterior => Criterio.CbcUvtAnterior && UvtAnterior is > 0;
    /// <summary>UVT con que se miden los ingresos consolidados del grupo, que son los del ano anterior.</summary>
    public decimal UvtCbc => ConAnterior ? UvtAnterior!.Value : Uvt;
    public int AnioUvtCbc => ConAnterior ? Anio - 1 : Anio;
}

/// <summary>
/// Operacion de un encargo. <paramref name="Pais"/> es el del vinculado; montos en pesos.
/// <paramref name="Deducible"/> es la casilla 66: null mientras no se responda.
/// </summary>
public sealed record PtOperacionCalculo(string Tipo, string? Pais, decimal Monto, decimal? Principal = null, bool? Deducible = null);

public sealed record PtCifras(decimal Patrimonio, decimal Ingresos, bool GrupoMultinacional, PtRolCbc RolCbc, decimal IngresosConsolidados,
    IReadOnlyList<PtOperacionCalculo> Operaciones);

/// <summary>Conclusion de una obligacion con la regla y la cifra que la activo (RN-PT-16).</summary>
public sealed record PtConclusion(bool Aplica, string Regla, string Motivo, string Cifra, string Fuente);

/// <summary>Resultado por tipo de operacion. <paramref name="Incompleta"/>: falta un dato y no se puede concluir.</summary>
/// <summary>Resultado por tipo. <paramref name="Declara"/> es false si la entidad no esta obligada a declarar.</summary>
public sealed record PtTipoResultado(string Tipo, decimal Total, decimal Uvt, decimal JncUvt, bool Documenta, bool Incompleta, string Motivo, bool Declara = true);

public sealed record PtSujecionResultado(PtConclusion Declaracion, PtConclusion InformeLocal, PtConclusion InformeMaestro, PtConclusion PaisPorPais,
    bool PresentaPaisPorPais, IReadOnlyList<PtTipoResultado> Tipos)
{
    /// <summary>Tipos que no se pudieron concluir (prestamos sin principal).</summary>
    public IReadOnlyList<string> Incompletos => Tipos.Where(t => t.Incompleta).Select(t => t.Tipo).ToList();
}

/// <summary>
/// Sujecion al regimen de Precios de Transferencia: que obligaciones tiene una entidad en un ano gravable
/// (RN-PT-10 a 16 y 18). Calculo puro: las cifras legales llegan de los parametros del ano.
/// </summary>
public static class PtSujecion
{
    /// <summary>Tipos de operacion del formato 1125, version 13.</summary>
    public static IReadOnlyList<PtTipoOperacion> Tipos { get; } =
    [
        new("01", "Netos por venta de inventarios producidos", PtNaturaleza.Ingreso),
        new("02", "Netos por venta de inventarios no producidos", PtNaturaleza.Ingreso),
        new("03", "Servicios intermedios de la producci\u00f3n - maquila", PtNaturaleza.Ingreso),
        new("04", "Servicios administrativos", PtNaturaleza.Ingreso),
        new("05", "Asistencia t\u00e9cnica", PtNaturaleza.Ingreso),
        new("06", "Servicios t\u00e9cnicos", PtNaturaleza.Ingreso),
        new("07", "Otros servicios", PtNaturaleza.Ingreso),
        new("08", "Honorarios", PtNaturaleza.Ingreso),
        new("09", "Comisiones", PtNaturaleza.Ingreso),
        new("10", "Publicidad", PtNaturaleza.Ingreso),
        new("11", "Seguros y reaseguros", PtNaturaleza.Ingreso),
        new("12", "Ingresos por derivados financieros", PtNaturaleza.Ingreso),
        new("13", "Intereses sobre pr\u00e9stamos", PtNaturaleza.Ingreso),
        new("14", "Arrendamientos", PtNaturaleza.Ingreso),
        new("15", "Arrendamientos financieros", PtNaturaleza.Ingreso),
        new("16", "Prestaci\u00f3n de otros servicios financieros", PtNaturaleza.Ingreso),
        new("17", "Garant\u00edas", PtNaturaleza.Ingreso),
        new("18", "Enajenaci\u00f3n de acciones (inventario)", PtNaturaleza.Ingreso),
        new("19", "Enajenaci\u00f3n de acciones y aportes (activo fijo)", PtNaturaleza.Ingreso),
        new("20", "Venta de cartera", PtNaturaleza.Ingreso),
        new("21", "Venta de activos fijos no depreciables", PtNaturaleza.Ingreso),
        new("22", "Venta de activos fijos depreciables, amortizables y agotables", PtNaturaleza.Ingreso),
        new("23", "Venta de intangibles o derechos", PtNaturaleza.Ingreso),
        new("24", "Cesi\u00f3n de intangibles, derechos u obligaciones", PtNaturaleza.Ingreso),
        new("25", "Licenciamientos o franquicias", PtNaturaleza.Ingreso),
        new("26", "Regal\u00edas", PtNaturaleza.Ingreso),
        new("27", "Otras inversiones", PtNaturaleza.Ingreso),
        new("28", "Otros activos", PtNaturaleza.Ingreso),
        new("29", "Otros ingresos", PtNaturaleza.Ingreso),
        new("30", "Compra neta de inventarios para producci\u00f3n", PtNaturaleza.Egreso),
        new("31", "Compra neta de inventarios para distribuci\u00f3n", PtNaturaleza.Egreso),
        new("32", "Servicios intermedios de la producci\u00f3n - maquila", PtNaturaleza.Egreso),
        new("33", "Servicios administrativos", PtNaturaleza.Egreso),
        new("34", "Asistencia t\u00e9cnica", PtNaturaleza.Egreso),
        new("35", "Servicios t\u00e9cnicos", PtNaturaleza.Egreso),
        new("36", "Otros servicios", PtNaturaleza.Egreso),
        new("37", "Honorarios", PtNaturaleza.Egreso),
        new("38", "Comisiones", PtNaturaleza.Egreso),
        new("39", "Publicidad", PtNaturaleza.Egreso),
        new("40", "Seguros y reaseguros", PtNaturaleza.Egreso),
        new("41", "Egresos por derivados financieros", PtNaturaleza.Egreso),
        new("42", "Intereses sobre pr\u00e9stamos", PtNaturaleza.Egreso),
        new("43", "Arrendamientos", PtNaturaleza.Egreso),
        new("44", "Arrendamientos financieros", PtNaturaleza.Egreso),
        new("45", "Prestaci\u00f3n de otros servicios financieros", PtNaturaleza.Egreso),
        new("46", "Garant\u00edas", PtNaturaleza.Egreso),
        new("47", "Compra de acciones (inventario)", PtNaturaleza.Egreso),
        new("48", "Compra de acciones y aportes (activo fijo)", PtNaturaleza.Egreso),
        new("49", "Compra de cartera", PtNaturaleza.Egreso),
        new("50", "Compra de activos fijos no depreciables", PtNaturaleza.Egreso),
        new("51", "Compra de activos fijos depreciables, amortizables y agotables", PtNaturaleza.Egreso),
        new("52", "Compra de intangibles o derechos", PtNaturaleza.Egreso),
        new("53", "Cesi\u00f3n de intangibles, derechos u obligaciones", PtNaturaleza.Egreso),
        new("54", "Licenciamientos o franquicias", PtNaturaleza.Egreso),
        new("55", "Regal\u00edas", PtNaturaleza.Egreso),
        new("56", "Otras inversiones", PtNaturaleza.Egreso),
        new("57", "Otros activos", PtNaturaleza.Egreso),
        new("58", "Otros egresos", PtNaturaleza.Egreso),
        new("59", "Aportes en especie o en industria a entidades extranjeras", PtNaturaleza.Aporte),
        new("60", "Aportes de intangibles a entidades extranjeras", PtNaturaleza.Aporte),
        new("61", "Pr\u00e9stamos no reflejados en resultados", PtNaturaleza.NoReflejada),
        new("62", "Reintegros o reembolsos de gastos no reflejados en resultados", PtNaturaleza.NoReflejada),
        new("63", "Operaciones a nombre de vinculados no reflejadas en resultados", PtNaturaleza.NoReflejada),
    ];

    private static readonly Dictionary<string, PtTipoOperacion> PorCodigo = Tipos.ToDictionary(t => t.Codigo);
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-CO");

    public static PtTipoOperacion? Tipo(string? codigo) => codigo is not null && PorCodigo.TryGetValue(codigo, out var t) ? t : null;

    public static PtSujecionResultado Calcular(PtCifras c, PtTopes p)
    {
        if (p.Uvt <= 0) { throw new ArgumentOutOfRangeException(nameof(p), "La UVT del ano debe ser mayor que cero."); }

        // RN-PT-13: los tipos 61 a 63 no cuentan para ningun tope ni se documentan. Si con JNC obligan a declarar lo dice la opcion del ano.
        var ops = c.Operaciones
            .Select(o => (Op: o, Tipo: Tipo(o.Tipo) ?? throw new ArgumentException($"Tipo de operacion desconocido: {o.Tipo}.", nameof(c))))
            .Where(x => x.Tipo.Naturaleza != PtNaturaleza.NoReflejada)
            .ToList();
        var aparteJnc = p.Criterio.NoReflejadasObligan ? c.Operaciones.Count(o => Tipo(o.Tipo)!.Naturaleza == PtNaturaleza.NoReflejada && EsJnc(o)) : 0;
        var enJnc = ops.Count(x => EsJnc(x.Op)) + aparteJnc;

        // RN-PT-10: por tamano con operaciones, o por cualquier operacion con una jurisdiccion no cooperante.
        var patUvt = c.Patrimonio / p.Uvt;
        var ingUvt = c.Ingresos / p.Uvt;
        var porTamano = ops.Count > 0 && (patUvt >= p.Patrimonio || ingUvt >= p.Ingresos);
        var di = porTamano || enJnc > 0;
        var soloTopeJnc = !porTamano && p.Criterio.SoloTopeJnc;
        var declaracion = new PtConclusion(di, "RN-PT-10",
            porTamano ? "Supera tope de patrimonio o ingresos y tiene operaciones con vinculados"
                : di ? enJnc == aparteJnc ? "Operaciones no reflejadas en resultados (tipos 61 a 63) con jurisdicci\u00f3n no cooperante" : "Operaciones con jurisdicci\u00f3n no cooperante"
                : ops.Count == 0 ? "No tiene operaciones con vinculados" : "No supera topes ni opera con jurisdicciones no cooperantes",
            $"patrimonio {N(patUvt)} UVT frente a {N(p.Patrimonio)}; ingresos {N(ingUvt)} UVT frente a {N(p.Ingresos)}"
                + (enJnc > 0 ? $"; {enJnc} operaci\u00f3n(es) con JNC" : ""),
            "ET 260-9; ET 260-7");

        var tipos = ops.GroupBy(x => x.Tipo).OrderBy(g => g.Key.Codigo, StringComparer.Ordinal)
            .Select(g => PorTipo(g.Key, g.Select(x => x.Op).ToList())).ToList();
        var documenta = tipos.Where(t => t.Documenta).ToList();
        var incompletos = tipos.Where(t => t.Incompleta).Select(t => t.Tipo).ToList();
        var il = documenta.Count > 0;
        var local = new PtConclusion(il, "RN-PT-11 y RN-PT-12",
            il ? $"{documenta.Count} tipo(s) superan el tope: {string.Join(", ", documenta.Select(t => t.Tipo))}"
                : incompletos.Count > 0 ? $"Sin concluir: falta el principal del pr\u00e9stamo (tipo {string.Join(", ", incompletos)})"
                : di ? "Ning\u00fan tipo de operaci\u00f3n supera el tope" : "No est\u00e1 obligado a declarar",
            (il ? string.Join("; ", documenta.Select(t => $"tipo {t.Tipo}: {N(t.Uvt)} UVT" + (t.JncUvt > p.Jnc ? $" (JNC {N(t.JncUvt)})" : "")))
                : "ning\u00fan tipo documenta") + (di && soloTopeJnc ? $" frente a JNC {N(p.Jnc)}: declara solo por JNC" : $" frente a {N(p.TipoOperacion)} / JNC {N(p.Jnc)}"),
            "DUR 1.2.2.1.2 par. 2");

        // RN-PT-14
        var im = il && c.GrupoMultinacional;
        var maestro = new PtConclusion(im, "RN-PT-14",
            im ? "Obligado al informe local y pertenece a grupo multinacional"
                : c.GrupoMultinacional ? "No est\u00e1 obligado al informe local" : "No pertenece a grupo multinacional",
            $"informe local {SiNo(il)} \u00b7 grupo multinacional {SiNo(c.GrupoMultinacional)}",
            "DUR 1.2.2.1.2 par. 4");

        // RN-PT-15: todo integrante de grupo notifica, salvo la opcion del ano; presenta quien tiene el papel y supera el umbral.
        // Sin la cifra no se concluye que el grupo este por debajo.
        var consUvt = c.IngresosConsolidados / p.UvtCbc;
        var sinDato = c.IngresosConsolidados <= 0;
        var notifica = c.GrupoMultinacional && (sinDato || consUvt >= p.Cbc || !p.Criterio.CbcSoloSobreTope);
        var presenta = c.GrupoMultinacional && c.RolCbc != PtRolCbc.Notifica && consUvt >= p.Cbc;
        var cbc = new PtConclusion(notifica, "RN-PT-15",
            !c.GrupoMultinacional ? "No pertenece a grupo multinacional"
                : !notifica ? "El grupo no llega al umbral: ni presenta ni notifica, seg\u00fan la opci\u00f3n del a\u00f1o"
                : presenta ? "Presenta el informe: el grupo supera el umbral"
                : c.RolCbc == PtRolCbc.Notifica ? "Integrante de grupo: notifica qui\u00e9n presenta el informe"
                : sinDato ? "Faltan los ingresos consolidados del grupo: sin ese dato no se sabe si presenta el informe o solo notifica"
                : "El grupo no llega al umbral: no hay informe, solo notifica",
            c.GrupoMultinacional ? $"ingresos consolidados {(sinDato ? "sin dato" : N(consUvt) + " UVT" + (p.AnioUvtCbc == p.Anio ? "" : $" (con la UVT de {p.AnioUvtCbc}, {PtCatalogo.Numero(p.UvtCbc)})"))} frente a {N(p.Cbc)}{(sinDato ? " UVT" : "")}" : "sin grupo multinacional",
            "Res. 227 de 2025 art. 1.6.4.5");

        // Los tipos 61 a 63 se muestran aparte: se declaran, no se documentan y no cuentan para ningun tope.
        var aparte = c.Operaciones.Where(o => Tipo(o.Tipo)!.Naturaleza == PtNaturaleza.NoReflejada).GroupBy(o => o.Tipo).OrderBy(g => g.Key, StringComparer.Ordinal)
            .Select(g => new PtTipoResultado(g.Key, g.Sum(o => o.Monto), 0, 0, false, false, di ? "Ni ingreso ni egreso: no cuenta para los topes" : "No est\u00e1 obligado a declarar", di));

        return new PtSujecionResultado(declaracion, local, maestro, cbc, presenta, [.. tipos, .. aparte]);

        bool EsJnc(PtOperacionCalculo o) => o.Pais is not null && p.Jurisdicciones.Contains(o.Pais); // RN-PT-18

        PtTipoResultado PorTipo(PtTipoOperacion t, List<PtOperacionCalculo> lista)
        {
            // RN-PT-13: un egreso que no se pide como costo o deduccion se declara, pero no se documenta.
            var noDeducibles = t.Naturaleza == PtNaturaleza.Egreso ? lista.RemoveAll(o => o.Deducible == false) : 0;
            decimal Base(PtOperacionCalculo o) => t.EsPrestamo ? o.Principal ?? 0 : o.Monto;
            var total = lista.Sum(Base);
            var uvt = total / p.Uvt;
            var jnc = lista.Where(EsJnc).Sum(Base) / p.Uvt;
            var sinPrincipal = t.EsPrestamo ? lista.Count(o => o.Principal is not > 0 && (!soloTopeJnc || EsJnc(o))) : 0;
            var superaTipo = !soloTopeJnc && uvt > p.TipoOperacion;
            var doc = di && (superaTipo || jnc > p.Jnc);
            var incompleta = !doc && sinPrincipal > 0;
            var motivo = incompleta ? $"Falta el principal de {sinPrincipal} pr\u00e9stamo(s): con ese dato en blanco no se puede concluir"
                : noDeducibles > 0 && lista.Count == 0 ? "Egreso no deducible: se declara sin documentar"
                : !di ? "No est\u00e1 obligado a declarar"
                : superaTipo ? $"Acumulado {N(uvt)} UVT > {N(p.TipoOperacion)}"
                : jnc > p.Jnc ? $"Parte JNC {N(jnc)} UVT > {N(p.Jnc)}"
                : uvt > p.TipoOperacion ? "Declara solo por JNC: cuenta \u00fanicamente la parte JNC, que no supera su tope"
                : "Bajo topes: se declara sin documentar";
            return new PtTipoResultado(t.Codigo, total, uvt, jnc, doc, incompleta, motivo, di);
        }
    }

    private static string N(decimal v) => Math.Round(v, MidpointRounding.AwayFromZero).ToString("N0", Cultura);
    private static string SiNo(bool v) => v ? "s\u00ed" : "no";
}
