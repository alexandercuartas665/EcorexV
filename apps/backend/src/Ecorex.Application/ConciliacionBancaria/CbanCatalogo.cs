using System.Globalization;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.ConciliacionBancaria;

/// <summary>Claves de las clases que el motor conoce.</summary>
public static class CbanClases
{
    public const string ChequeGirado = "cheque_girado", ConsignacionTransito = "consignacion_transito", ReclamoBanco = "reclamo_banco",
        GastoBancario = "gasto_bancario", Gmf = "gmf", IvaBancario = "iva_bancario", InteresesSobregiro = "intereses_sobregiro",
        PagoCredito = "pago_credito", Seguro = "seguro", SinIdentificar = "consignacion_sin_identificar", RecaudoCliente = "recaudo_cliente",
        ErrorLibros = "error_libros", ChequeVencido = "cheque_vencido", Datafono = "descuento_datafono", CompraTransito = "compra_transito",
        GiroCamino = "giro_camino", InteresesTarjeta = "intereses_tarjeta", CompraLegalizar = "compra_legalizar",
        Rendimiento = "rendimiento", RetencionFuente = "retencion_fuente", ChequeDevuelto = "cheque_devuelto";
}

/// <summary>Definicion fija de una regla de cruce o de una busqueda avanzada (lo ajustable vive en CbanRegla).</summary>
public sealed record CbanReglaDef(string Codigo, string Nombre, string Descripcion, bool EsBusqueda, bool UsaDias, bool UsaTolerancia,
    int Dias, decimal Tolerancia, decimal? Limite, string? Unidad);

/// <summary>Parte de un cobro que va a su propia cuenta.</summary>
public sealed record CbanParteDef(string Clave, string Nombre, string Cuenta, string NombreCuenta);

public sealed record CbanRepartoDef(string Titulo, string Resto, IReadOnlyList<CbanParteDef> Partes);

/// <summary>Cuenta contable con su nombre.</summary>
public sealed record CbanCta(string Cuenta, string Nombre);

/// <summary>Cuenta de un asiento que no sale de una clase. Trae la de ejemplo; la empresa la cambia en Configuracion.</summary>
public sealed record CbanCuentaAsientoDef(string Clave, string Concepto, string Cuenta, string NombreCuenta);

/// <summary>Catalogos fijos del modulo: reglas, busquedas, clases sembradas y reparto. Es la especificacion del manual simulado.</summary>
public static partial class CbanCatalogo
{
    public static readonly IReadOnlyList<CbanReglaDef> Reglas =
    [
        new("r-prev", "Partida del mes anterior", "El banco cobra o abona algo que ven\u00eda sin cruzar. Si hay n\u00famero de cheque, debe ser el mismo.", false, false, false, 0, 0, null, null),
        new("r-exacto", "Mismo valor y misma fecha", "Un movimiento del banco contra un comprobante.", false, false, false, 0, 0, null, null),
        new("r-dias", "Mismo valor con d\u00edas de diferencia", "Un movimiento del banco contra un comprobante cercano.", false, true, false, 3, 0, null, null),
        new("r-cent", "Diferencia de centavos", "Valores que cambian por redondeo.", false, true, true, 3, 1, null, null),
        new("r-nomina", "Un d\u00e9bito contra varios comprobantes", "Suma los comprobantes del mismo d\u00eda, como la n\u00f3mina.", false, false, false, 0, 0, null, null),
        new("r-gastos", "Gastos del mes contra un comprobante", "Suma comisiones, IVA, intereses y 4x1000 del mes.", false, false, false, 0, 0, null, null),
        new("r-texto", "Clasificar por la descripci\u00f3n", "Pone la clase seg\u00fan palabras del extracto.", false, false, false, 0, 0, null, null),
        new("b-neto", "Desembolso menos gastos", "Un abono del banco igual a un desembolso menos sus gastos.", true, false, false, 0, 0, null, null),
        new("b-digitos", "D\u00edgitos invertidos", "Dos valores con los mismos d\u00edgitos en otro orden, con pocos d\u00edas entre banco y libros.", true, false, false, 0, 0, 3, "d\u00edas"),
        new("b-gemelos", "Pagos gemelos", "Varios pagos del mismo valor el mismo d\u00eda. Propone la pareja y pide confirmar el tercero.", true, false, false, 0, 0, null, null),
        new("b-nomina", "N\u00f3mina que no suma igual", "El pago de n\u00f3mina se acerca a la suma de los comprobantes del d\u00eda.", true, false, false, 0, 0, 5, "%"),
        new("b-devol", "Devoluci\u00f3n o reverso", "El banco devuelve o reversa un movimiento suyo, con la misma referencia.", true, false, false, 0, 0, null, null),
        new("b-datafono", "Dat\u00e1fono con descuentos", "El abono del dat\u00e1fono es menor que la venta de un d\u00eda, o de varios d\u00edas seguidos, dentro del l\u00edmite.", true, false, false, 0, 0, 8, "%"),
        new("b-repetido", "Cobro repetido del banco", "El banco cobra dos veces lo mismo en d\u00edas seguidos, con la misma referencia.", true, false, false, 0, 0, null, null),
    ];

    /// <summary>Clases que se siembran. Las cuentas contables son ejemplos: el contador las revisa en Configuracion.</summary>
    public static readonly IReadOnlyList<(string Codigo, string Nombre, CbanTipoClase Tipo, string? Cuenta, string? NombreCuenta)> Clases =
    [
        (CbanClases.ChequeGirado, "Cheque girado no cobrado", CbanTipoClase.Esperar, null, null),
        (CbanClases.ConsignacionTransito, "Consignaci\u00f3n en tr\u00e1nsito", CbanTipoClase.Esperar, null, null),
        (CbanClases.ReclamoBanco, "Reclamo al banco", CbanTipoClase.Esperar, null, null),
        (CbanClases.GastoBancario, "Gasto bancario", CbanTipoClase.Ajuste, "530505", "Gastos bancarios"),
        (CbanClases.Gmf, "Gravamen 4x1000", CbanTipoClase.Ajuste, "511595", "Gravamen a los movimientos financieros"),
        (CbanClases.IvaBancario, "IVA bancario", CbanTipoClase.Ajuste, "240820", "IVA descontable en servicios"),
        (CbanClases.InteresesSobregiro, "Intereses de sobregiro", CbanTipoClase.Ajuste, "530520", "Intereses"),
        (CbanClases.PagoCredito, "Pago de cr\u00e9dito", CbanTipoClase.Ajuste, "210510", "Obligaciones financieras"),
        (CbanClases.Seguro, "Seguro", CbanTipoClase.Ajuste, "513095", "Seguros"),
        (CbanClases.SinIdentificar, "Consignaci\u00f3n sin identificar", CbanTipoClase.Ajuste, "280595", "Consignaciones por identificar"),
        (CbanClases.RecaudoCliente, "Recaudo de cliente", CbanTipoClase.Ajuste, "130505", "Clientes"),
        (CbanClases.ErrorLibros, "Error en libros", CbanTipoClase.Ajuste, "138095", "Cuentas por cobrar por aclarar"),
        (CbanClases.ChequeVencido, "Cheque vencido", CbanTipoClase.Ajuste, "233595", "Cheques vencidos por pagar"),
        (CbanClases.Datafono, "Descuento de dat\u00e1fono", CbanTipoClase.Ajuste, "530515", "Comisiones"),
        (CbanClases.CompraTransito, "Compra en tr\u00e1nsito", CbanTipoClase.Esperar, null, null),
        (CbanClases.GiroCamino, "Giro en camino", CbanTipoClase.Esperar, null, null),
        (CbanClases.InteresesTarjeta, "Intereses de tarjeta", CbanTipoClase.Ajuste, "530520", "Intereses"),
        (CbanClases.CompraLegalizar, "Compra por legalizar", CbanTipoClase.Ajuste, "133095", "Anticipos por legalizar"),
        (CbanClases.Rendimiento, "Rendimiento de inversi\u00f3n", CbanTipoClase.Ajuste, "421005", "Rendimientos financieros"),
        (CbanClases.RetencionFuente, "Retenci\u00f3n en la fuente", CbanTipoClase.Ajuste, "135515", "Retenci\u00f3n en la fuente a favor"),
        (CbanClases.ChequeDevuelto, "Cheque devuelto de cliente", CbanTipoClase.Ajuste, "130505", "Clientes"),
    ];

    /// <summary>Clases que mueven la cartera de un cliente: hay que decir quien es, o el comprobante sale a nombre del banco.</summary>
    public static bool PideCliente(string? clase) => clase is CbanClases.RecaudoCliente or CbanClases.ChequeDevuelto;

    /// <summary>
    /// Aviso (no bloquea) de comprobantes propuestos a nombre del banco sin su NIT: el contador no puede soportar con ellos
    /// las retenciones ni el IVA. La linea de la cuenta del banco no cuenta: el tercero ahi es solo informativo.
    /// </summary>
    public static string? AvisoNitBanco(CbanCuentaDto cuenta, bool editable, IReadOnlyList<CbanComprobanteDto> comprobantes)
    {
        var sinNit = string.IsNullOrWhiteSpace(cuenta.Nit);
        var xs = comprobantes.Where(a => a.Estado == CbanEstadoComprobante.Propuesto
            && a.Lineas.Any(l => l.Cuenta != cuenta.CuentaContable && l.Tercero == cuenta.Banco && string.IsNullOrWhiteSpace(l.Nit))).Select(a => a.Codigo).ToList();
        if (xs.Count > 0)
        {
            return $"{(xs.Count == 1 ? "Sale" : "Salen")} sin el NIT del banco: {string.Join(", ", xs)}. "
                + (sinNit ? "Escr\u00edbalo en Configuraci\u00f3n, rechace" : "La cuenta ya lo tiene: rechace")
                + (xs.Count == 1 ? " ese comprobante" : " esos comprobantes") + " y pulse \"Proponer ajustes\" otra vez.";
        }
        return sinNit && editable ? "La cuenta no tiene el NIT del banco y los comprobantes saldr\u00edan sin \u00e9l. Escr\u00edbalo en Configuraci\u00f3n antes de proponer ajustes." : null;
    }

    /// <summary>Clases que van juntas en el comprobante "Gastos bancarios del mes".</summary>
    public static readonly IReadOnlySet<string> Gastos = new HashSet<string>(StringComparer.Ordinal)
    {
        CbanClases.GastoBancario, CbanClases.Gmf, CbanClases.IvaBancario, CbanClases.InteresesSobregiro, CbanClases.InteresesTarjeta
    };

    /// <summary>Cobros que el banco trae en un solo valor y en libros van a varias cuentas.</summary>
    public static readonly IReadOnlyDictionary<string, CbanRepartoDef> Repartos = new Dictionary<string, CbanRepartoDef>(StringComparer.Ordinal)
    {
        [CbanClases.PagoCredito] = new("Cuotas de cr\u00e9dito", "Capital", [new("int", "Intereses", "530520", "Intereses")]),
        [CbanClases.Datafono] = new("Descuentos del dat\u00e1fono", "Comisi\u00f3n",
        [
            new("iva", "IVA", "240820", "IVA descontable en servicios"),
            new("rf", "Retenci\u00f3n de renta", "135515", "Retenci\u00f3n en la fuente a favor"),
            new("ri", "Retenci\u00f3n de IVA", "135517", "Retenci\u00f3n de IVA a favor"),
            new("rc", "Retenci\u00f3n de ICA", "135518", "Retenci\u00f3n de ICA a favor"),
        ]),
    };

    public const string CentavosEnContra = "centavos_contra", CentavosAFavor = "centavos_favor", CambioPerdida = "cambio_perdida", CambioGanancia = "cambio_ganancia",
        IdentificadaCliente = "identificada_cliente", IdentificadaIngreso = "identificada_ingreso";

    /// <summary>Clave de la cuenta de una parte del reparto.</summary>
    public static string ClaveParte(string clase, string parte) => clase + "." + parte;

    /// <summary>Todas las cuentas de asientos que no salen de una clase.</summary>
    public static readonly IReadOnlyList<CbanCuentaAsientoDef> CuentasDeAsiento =
    [
        .. Repartos.SelectMany(r => r.Value.Partes.Select(p => new CbanCuentaAsientoDef(ClaveParte(r.Key, p.Clave), $"{r.Value.Titulo}: {p.Nombre}", p.Cuenta, p.NombreCuenta))),
        new(CentavosEnContra, "Centavos en contra", "539581", "Ajuste al peso"),
        new(CentavosAFavor, "Centavos a favor", "429581", "Ajuste al peso"),
        new(CambioPerdida, "P\u00e9rdida por diferencia en cambio", "530525", "Diferencia en cambio"),
        new(CambioGanancia, "Ganancia por diferencia en cambio", "421020", "Diferencia en cambio"),
        new(IdentificadaCliente, "Consignaci\u00f3n pendiente: ya se sabe de qui\u00e9n es", "130505", "Clientes"),
        new(IdentificadaIngreso, "Consignaci\u00f3n pendiente: va a otros ingresos", "429595", "Otros ingresos"),
    ];

    internal static Dictionary<string, CbanCta> CuentasPropias(CbanAjustes a)
        => string.IsNullOrEmpty(a.CuentasJson) ? new(StringComparer.Ordinal) : JsonSerializer.Deserialize<Dictionary<string, CbanCta>>(a.CuentasJson) ?? new(StringComparer.Ordinal);

    /// <summary>La cuenta que escribio la empresa o, si no la ha cambiado, la de ejemplo.</summary>
    public static CbanCta CuentaDe(CbanAjustes a, string clave)
    {
        if (CuentasPropias(a).TryGetValue(clave, out var propia)) { return propia; }
        var d = CuentasDeAsiento.First(d => d.Clave == clave);
        return new(d.Cuenta, d.NombreCuenta);
    }

    private static readonly (Regex Patron, string Clase)[] Palabras =
    [
        (R(@"GRAVAMEN|4X1000|4 X 1000|\bGMF\b"), CbanClases.Gmf),
        (R(@"\bIVA\b"), CbanClases.IvaBancario),
        (R("SOBREGIRO"), CbanClases.InteresesSobregiro),
        (R("INTERES CORRIENTE"), CbanClases.InteresesTarjeta),
        (R("RENDIMIENTO"), CbanClases.Rendimiento),
        (R("RETENCION EN LA FUENTE"), CbanClases.RetencionFuente),
        (R("PAGO CREDITO|CUOTA CREDITO"), CbanClases.PagoCredito),
        (R("COMISION|CUOTA MANEJO|SERVICIO MANEJO|CHEQUERA|CUOT MANEJO"), CbanClases.GastoBancario),
        (R("SEGURO"), CbanClases.Seguro),
    ];

    private static readonly Regex Cheque = R(@"CHEQUE\D{0,12}?0*(\d{3,})");

    private static Regex R(string p) => new(p, RegexOptions.Compiled | RegexOptions.CultureInvariant);

    public static string? ClasePorTexto(string? descripcion)
    {
        var t = Norm(descripcion);
        foreach (var (patron, clase) in Palabras) { if (patron.IsMatch(t)) { return clase; } }
        return null;
    }

    /// <summary>Numero de cheque que trae el texto, sin ceros a la izquierda; null si no trae.</summary>
    public static string? NumeroCheque(string? descripcion)
    {
        var m = Cheque.Match(Norm(descripcion));
        return m.Success ? m.Groups[1].Value : null;
    }

    /// <summary>Mayusculas y sin tildes, para comparar textos de bancos.</summary>
    public static string Norm(string? s)
    {
        if (string.IsNullOrEmpty(s)) { return string.Empty; }
        var sb = new StringBuilder(s.Length);
        foreach (var ch in s.ToUpperInvariant().Normalize(NormalizationForm.FormD))
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) != UnicodeCategory.NonSpacingMark) { sb.Append(ch); }
        }
        return sb.ToString().Trim();
    }

    private static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");

    /// <summary>"$ 1.234.567" o "$ 1.234,50"; "US$" en cuentas en dolares.</summary>
    public static string Plata(decimal n, string moneda = "$")
        => (n < 0 ? "-" : "") + moneda + " " + Math.Abs(n).ToString(n == Math.Truncate(n) ? "#,##0" : "#,##0.00", Co);

    /// <summary>"1 renglon" o "3 renglones".</summary>
    public static string Cuantos(int n, string uno, string varios) => n == 1 ? "1 " + uno : $"{n} {varios}";

    public static string Dia(DateOnly d) => d.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);

    public static string Mes(DateOnly d) => d.ToString("MMMM 'de' yyyy", Co);

    public static string Estado(CbanEstado e) => e switch
    {
        CbanEstado.SinArchivos => "Sin archivos",
        CbanEstado.EnProceso => "En proceso",
        CbanEstado.Devuelta => "Devuelta",
        CbanEstado.EnRevision => "En revisi\u00f3n",
        CbanEstado.PorAprobar => "Por aprobar",
        CbanEstado.Aprobada => "Aprobada",
        CbanEstado.Cerrada => "Cerrada",
        CbanEstado.Suspendida => "Suspendida",
        _ => "Anulada"
    };

    public static string Estado(CbanEstadoRenglon e) => e switch
    {
        CbanEstadoRenglon.SinCruzar => "Sin cruzar",
        CbanEstadoRenglon.ConDiferencia => "Con diferencia",
        CbanEstadoRenglon.EnEsperaDelBanco => "En espera del banco",
        CbanEstadoRenglon.EnAjuste => "En ajuste",
        _ => "Conciliado"
    };

    public static string Estado(CbanEstadoComprobante e) => e == CbanEstadoComprobante.DistintoEnErp ? "Distinto en el ERP" : e.ToString();

    public static string Metodo(CbanMetodo m) => m switch
    {
        CbanMetodo.Regla => "Regla",
        CbanMetodo.ClasePorDescripcion => "Clase por descripci\u00f3n",
        CbanMetodo.BusquedaAvanzada => "B\u00fasqueda avanzada",
        CbanMetodo.Persona => "Persona",
        CbanMetodo.MesAnterior => "Viene del mes anterior",
        CbanMetodo.PartidaInicial => "Partida inicial",
        _ => ""
    };

    public static string Tipo(CbanTipoCuenta t) => t switch
    {
        CbanTipoCuenta.TarjetaCredito => "Tarjeta de cr\u00e9dito",
        CbanTipoCuenta.Dolares => "D\u00f3lares",
        _ => t.ToString()
    };
}
