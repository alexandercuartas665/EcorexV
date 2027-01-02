using System.Globalization;
using System.Text.RegularExpressions;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Definicion de una cifra editable del ano: etiqueta, bloque de su fuente, limites y acceso al campo.</summary>
public sealed record PtCifraDef(string Clave, string Etiqueta, PtBloque? Bloque, string? FuenteFija, bool Entera, decimal Min, decimal Max,
    Func<PtParametroAnio, decimal> Leer, Action<PtParametroAnio, decimal> Escribir);

/// <summary>Fila de la tabla de tarifas de sancion: claves de la tarifa, del tope y del tope total.</summary>
public sealed record PtTarifaFila(string Conducta, string Texto, string? Tarifa, string Tope, string? TopeTotal);

/// <summary>
/// Catalogo de campos del modulo de PT (ADR-0264). Solo describe los campos; las cifras base son la propuesta inicial
/// que la firma verifica y aprueba. Los textos llevan "[Verificar]" donde la fuente esta sin confirmar.
/// </summary>
public static partial class PtCatalogo
{
    public const string Version1125Clave = "version1125";
    /// <summary>Reserva de la firma para elaborar cuando el ano no dice otra.</summary>
    public const int DiasElaboracionBase = 40;
    /// <summary>La norma pide verificar el RUT y la firma al menos tres dias habiles antes.</summary>
    public const int DiasRutIfeBase = 3;
    private const decimal MaxCifra = 1_000_000_000_000m;
    private const string FuenteSemaforo = "RF-RPT-05: umbral que fija la firma (valor de ejemplo, por validar)";

    private const string FuentePorValidar = "Criterio de la firma (valor inicial, por validar): rige al guardarlo";

    public static readonly IReadOnlyList<PtCifraDef> Cifras =
    [
        new("uvt", "Valor UVT del a\u00f1o", PtBloque.Uvt, null, false, 1, MaxCifra, p => p.Uvt, (p, v) => p.Uvt = v),
        new("topePatrimonio", "Tope patrimonio (UVT)", PtBloque.Topes, null, false, 1, MaxCifra, p => p.TopePatrimonio, (p, v) => p.TopePatrimonio = v),
        new("topeIngresos", "Tope ingresos (UVT)", PtBloque.Topes, null, false, 1, MaxCifra, p => p.TopeIngresos, (p, v) => p.TopeIngresos = v),
        new("topeTipo", "Tope por tipo de operaci\u00f3n (UVT)", PtBloque.Topes, null, false, 1, MaxCifra, p => p.TopeTipoOperacion, (p, v) => p.TopeTipoOperacion = v),
        new("topeJnc", "Tope JNC por tipo (UVT)", PtBloque.Topes, null, false, 1, MaxCifra, p => p.TopeJnc, (p, v) => p.TopeJnc = v),
        // El digito 0 vence nueve dias habiles despues: con mas de 9 el mes mas corto no alcanzaria.
        new("diaInicio", "D\u00eda h\u00e1bil inicial (d\u00edgito 1)", PtBloque.Plazos, null, true, 1, 12, p => p.DiaHabilInicial, (p, v) => p.DiaHabilInicial = (int)v),
        new("cbcDia", "D\u00eda h\u00e1bil de diciembre en que vence el pa\u00eds por pa\u00eds", PtBloque.Plazos, null, true, 1, 18, p => p.DiaHabilCbc, (p, v) => p.DiaHabilCbc = (int)v),
        new("topeCbc", "Umbral del pa\u00eds por pa\u00eds (UVT de ingresos consolidados)", null, "ET 260-5 num. 2 [Verificar con asesor]", false, 1, MaxCifra, p => p.TopeCbc, (p, v) => p.TopeCbc = v),
        new("uvtSancion", "UVT con la que se liquidan las sanciones", null, null, false, 1, MaxCifra, p => p.UvtSancion, (p, v) => p.UvtSancion = v),
        new("sancionMin", "Sanci\u00f3n m\u00ednima (UVT)", null, "ET 639 [Verificar con asesor]", false, 1, MaxCifra, p => p.SancionMinima, (p, v) => p.SancionMinima = v),
        new("plazoInsumos", "Plazo de insumos del cliente (d\u00edas h\u00e1biles desde que se le piden los formularios)", null, FuenteSemaforo, true, 1, 250, p => p.PlazoInsumos, (p, v) => p.PlazoInsumos = (int)v),
        new("plazoCorr", "Plazo para corregir un formulario devuelto (d\u00edas h\u00e1biles)", null, FuenteSemaforo, true, 1, 250, p => p.PlazoCorreccion, (p, v) => p.PlazoCorreccion = (int)v),
        new("diasElab", "D\u00edas de elaboraci\u00f3n que la firma se reserva antes del vencimiento (calendario)", null, "Criterio de la firma: al guardarlo se mueve enseguida el sem\u00e1foro de los encargos activos; las fechas l\u00edmite ya fijadas no cambian", true, 1, 180, p => p.DiasElaboracion ?? DiasElaboracionBase, (p, v) => p.DiasElaboracion = (int)v),
        new("atrasoRojo", "Sem\u00e1foro: d\u00edas de atraso de un pendiente del cliente que lo ponen en rojo", null, FuenteSemaforo, true, 1, 365, p => p.AtrasoRojo, (p, v) => p.AtrasoRojo = (int)v),
        new("holguraAmarilla", "Sem\u00e1foro: holgura m\u00ednima en d\u00edas (por debajo, amarillo)", null, FuenteSemaforo, true, 1, 365, p => p.HolguraAmarilla, (p, v) => p.HolguraAmarilla = (int)v),
        new("relacion118", "Relaci\u00f3n deuda a patrimonio del art. 118-1 (veces)", null, "ET 118-1 [Verificar con asesor]: los encargos activados conservan la suya hasta aplicar las opciones del a\u00f1o", false, 0.1m, 100, p => p.Relacion118 ?? PtCriterio.Relacion118Base, (p, v) => p.Relacion118 = v),
        new("toleranciaEeff", "Diferencia aceptada entre la matriz y los estados financieros (%)", null, FuentePorValidar, false, 0.01m, 100, p => p.ToleranciaEeff ?? PtControl.ToleranciaBase, (p, v) => p.ToleranciaEeff = v),
        new("toleranciaSuma", "Diferencia aceptada por redondeo cuando las participaciones deben sumar 100 % (puntos)", null, FuentePorValidar, false, 0, 5, p => p.ToleranciaSuma ?? 0, (p, v) => p.ToleranciaSuma = v),
        new("tasaAlerta", "Tasa desde la que se avisa un posible error de escala (%)", null, FuentePorValidar, false, 1, 1000, p => p.TasaAlerta ?? PtControl.TasaAlertaBase, (p, v) => p.TasaAlerta = v),
        new("diasRutIfe", "D\u00edas h\u00e1biles antes del vencimiento para verificar RUT e IFE", null, "RN-PT-23: la norma pide al menos 3 [Verificar con asesor]", true, DiasRutIfeBase, 30, p => p.DiasRutIfe ?? DiasRutIfeBase, (p, v) => p.DiasRutIfe = (int)v),
    ];

    public static readonly IReadOnlyDictionary<PtBloque, string> Bloques = new Dictionary<PtBloque, string>
    {
        [PtBloque.Uvt] = "UVT",
        [PtBloque.Topes] = "Topes",
        [PtBloque.Plazos] = "Plazos",
        [PtBloque.Jnc] = "Lista JNC",
        [PtBloque.Formato1125] = "Formato 1125",
        [PtBloque.Festivos] = "Festivos",
        [PtBloque.Tarifas] = "Tarifas de sanci\u00f3n",
    };

    public static readonly IReadOnlyList<PtTarifaFila> TablaTarifas =
    [
        new("B1", "DI extempor\u00e1nea, hasta 5 d\u00edas h\u00e1biles", "b1Corta", "b1CortaTope", null),
        new("B1", "DI extempor\u00e1nea, m\u00e1s de 5 d\u00edas (por mes)", "b1Larga", "b1LargaTope", "b1LargaTotal"),
        new("A1", "Documentaci\u00f3n extempor\u00e1nea, hasta 5 d\u00edas h\u00e1biles", "a1Corta", "a1CortaTope", null),
        new("A1", "Documentaci\u00f3n extempor\u00e1nea, m\u00e1s de 5 d\u00edas (por mes)", "a1Larga", "a1LargaTope", "a1LargaTotal"),
        new("B2", "DI con inconsistencias o corregida", "b2", "b2Tope", null),
        new("B3", "Omisi\u00f3n de informaci\u00f3n (operaciones bajo el tope)", "b3", "b3TopeMenor", null),
        new("B3", "Omisi\u00f3n de informaci\u00f3n (operaciones sobre el tope)", null, "b3TopeMayor", null),
        new("B3", "Omisi\u00f3n de informaci\u00f3n con JNC", "b3Jnc", "b3TopeJnc", null),
        new("B5", "No presentar la DI (tras emplazamiento)", "b5", "b5Tope", null),
        new("A2", "Documentaci\u00f3n con inconsistencias", "a2", "a2Tope", null),
        new("A3", "No presentar la documentaci\u00f3n", "a3", "a3Tope", null),
        new("A3", "No presentar la documentaci\u00f3n, con JNC", "a3Jnc", "a3JncTope", null),
        new("A4", "Documentaci\u00f3n que omite operaciones (bajo el tope)", "a4", "a4TopeMenor", null),
        new("A4", "Documentaci\u00f3n que omite operaciones (sobre el tope)", null, "a4TopeMayor", null),
        new("A5", "Documentaci\u00f3n que omite operaciones con JNC", "a4Jnc", "a4JncTope", null),
        new("A7", "Corregir la documentaci\u00f3n antes de requerimiento", "a7", "a7Tope", null),
        new("A7", "Corregir la documentaci\u00f3n despu\u00e9s de requerimiento", "a7Post", "a7PostTope", null),
    ];

    /// <summary>Clave -> (nombre para la bitacora, valor base). Las que contienen "Tope" o "Total" van en UVT; las demas en %.</summary>
    public static readonly IReadOnlyDictionary<string, (string Nombre, decimal Base)> Tarifas = new Dictionary<string, (string, decimal)>
    {
        ["b1Corta"] = ("B1 hasta 5 d\u00edas (%)", 0.02m),
        ["b1CortaTope"] = ("B1 hasta 5 d\u00edas (tope UVT)", 313m),
        ["b1Larga"] = ("B1 por mes (%)", 0.1m),
        ["b1LargaTope"] = ("B1 tope mensual (UVT)", 1250m),
        ["b1LargaTotal"] = ("B1 tope total (UVT)", 15000m),
        ["a1Corta"] = ("A1 hasta 5 d\u00edas (%)", 0.05m),
        ["a1CortaTope"] = ("A1 hasta 5 d\u00edas (tope UVT)", 417m),
        ["a1Larga"] = ("A1 por mes (%)", 0.2m),
        ["a1LargaTope"] = ("A1 tope mensual (UVT)", 1667m),
        ["a1LargaTotal"] = ("A1 tope total (UVT)", 20000m),
        ["b3"] = ("B3 (%)", 1.3m),
        ["b3Jnc"] = ("B3 con JNC (%)", 2.6m),
        ["b3TopeMenor"] = ("B3 tope bajo (UVT)", 1000m),
        ["b3TopeMayor"] = ("B3 tope alto (UVT)", 3000m),
        ["b3TopeJnc"] = ("B3 tope JNC (UVT)", 6000m),
        ["b5"] = ("B5 (%)", 4m),
        ["b5Tope"] = ("B5 tope (UVT)", 20000m),
        ["b2"] = ("B2 (%)", 0.6m),
        ["b2Tope"] = ("B2 tope (UVT)", 2280m),
        ["a2"] = ("A2 (%)", 1m),
        ["a2Tope"] = ("A2 tope (UVT)", 5000m),
        ["a3"] = ("A3 (%)", 4m),
        ["a3Tope"] = ("A3 tope (UVT)", 25000m),
        ["a3Jnc"] = ("A3 con JNC (%)", 6m),
        ["a3JncTope"] = ("A3 tope JNC (UVT)", 30000m),
        ["a4"] = ("A4 (%)", 2m),
        ["a4TopeMenor"] = ("A4 tope bajo (UVT)", 1400m),
        ["a4TopeMayor"] = ("A4 tope alto (UVT)", 5000m),
        ["a4Jnc"] = ("A5 con JNC (%)", 4m),
        ["a4JncTope"] = ("A5 tope JNC (UVT)", 10000m),
        ["a7"] = ("A7 antes de requerimiento (%)", 1m),
        ["a7Tope"] = ("A7 antes de requerimiento (tope UVT)", 5000m),
        ["a7Post"] = ("A7 despu\u00e9s de requerimiento (%)", 4m),
        ["a7PostTope"] = ("A7 despu\u00e9s de requerimiento (tope UVT)", 20000m),
    };

    /// <summary>Tarifas de un ano. Una conducta agregada despues de crear el ano vale lo inicial hasta que alguien la cambie.</summary>
    public static IReadOnlyDictionary<string, decimal> TarifasDe(PtParametroAnio p)
    {
        var suyas = p.Tarifas.ToDictionary(t => t.Clave, t => t.Valor);
        return Tarifas.ToDictionary(t => t.Key, t => suyas.GetValueOrDefault(t.Key, t.Value.Base));
    }

    public static bool EsPorcentaje(string claveTarifa)
        => !claveTarifa.Contains("Tope", StringComparison.Ordinal) && !claveTarifa.EndsWith("Total", StringComparison.Ordinal);

    /// <summary>Lista vigente desde 2025 (D. 1496 de 2024).</summary>
    private static readonly string[] Jnc2025 =
    [
        "Archipi\u00e9lago de Svalbard", "San Pedro y Miquel\u00f3n", "Kuwait", "Qatar", "Samoa Occidental", "Isla Queshm", "Islas Pitcairn",
        "Islas Salom\u00f3n", "Labu\u00e1n", "Macao", "Bahamas", "Bahr\u00e9in", "Jordania", "Guyana", "Angola", "Cabo Verde", "Islas Marshall",
        "Liberia", "Maldivas", "Nauru", "Trinidad y Tobago", "Vanuatu", "Yemen", "Santa Elena", "Om\u00e1n",
    ];

    /// <summary>Jurisdicciones que salieron de la lista desde 2025.</summary>
    private static readonly string[] JncSolo2024 =
    [
        "Antigua y Barbuda", "Brun\u00e9i", "Granada", "Hong Kong", "Islas Cook", "Dominica", "Mauricio", "Seychelles", "L\u00edbano",
        "San Crist\u00f3bal y Nieves", "San Vicente y las Granadinas", "Santa Luc\u00eda",
    ];

    /// <summary>Anos con propuesta base. Nacen en Borrador: nadie los ha aprobado todavia.</summary>
    public static readonly IReadOnlyList<int> AniosBase = [2024, 2025, 2026];

    public static PtParametroAnio CrearBase(Guid tenantId, int ag)
    {
        var (uvt, uvtSancion, version, consultada) = ag switch
        {
            2024 => (47065m, 49799m, "v13 (Res. 1210 de 2022)", new DateOnly(2025, 1, 20)),
            2025 => (49799m, 52374m, "v13 (Anexo T6.3, Res. 227/2025)", new DateOnly(2026, 1, 15)),
            2026 => (52374m, 52374m, "v13 [Verificar si sale v14]", new DateOnly(2026, 7, 1)),
            _ => throw new ArgumentOutOfRangeException(nameof(ag)),
        };
        var p = new PtParametroAnio
        {
            TenantId = tenantId,
            AnioGravable = ag,
            Uvt = uvt,
            UvtSancion = uvtSancion,
            TopePatrimonio = 100_000m,
            TopeIngresos = 61_000m,
            TopeTipoOperacion = 45_000m,
            TopeJnc = 10_000m,
            TopeCbc = 81_000_000m,
            SancionMinima = 10m,
            DiaHabilInicial = 7,
            MesVencimiento = 9,
            DiaHabilCbc = 10,
            Version1125 = version,
            PlazoInsumos = 30,
            PlazoCorreccion = 5,
            AtrasoRojo = 5,
            HolguraAmarilla = 5,
        };
        var fuentes = new Dictionary<PtBloque, string>
        {
            [PtBloque.Uvt] = ag switch { 2025 => "Res. DIAN 193 de 2024 [Verificar]", _ => $"Res. DIAN de UVT {ag} [Verificar]" },
            [PtBloque.Topes] = "ET 260-9; DUR 1.2.2.1.2",
            [PtBloque.Plazos] = ag == 2026 ? "D. 2229 de 2023 [Verificar decreto de plazos nuevo]" : "D. 2229 de 2023 art. 1.6.1.13.2.28-29",
            [PtBloque.Jnc] = ag == 2024 ? "Decretos 1966 y 2095 de 2014 (lista vigente hasta 2024: 37 jurisdicciones) [Verificar]" : "DUR 1.2.2.5.1 (D. 1496/2024)",
            [PtBloque.Formato1125] = ag switch { 2024 => "Res. DIAN 1210 de 2022 (formato 1125 v13)", 2025 => "Res. DIAN 227/2025 art. 1.6.4.4", _ => "Res. DIAN 227/2025" },
            [PtBloque.Festivos] = $"Ley 51 de 1983 y decreto de festivos {ag + 1} [Verificar]",
            [PtBloque.Tarifas] = "ET 260-11 y ET 639 [Verificar con asesor]",
        };
        foreach (var (bloque, fuente) in fuentes) { p.Fuentes.Add(new PtParametroFuente { TenantId = tenantId, Bloque = bloque, Fuente = fuente, ConsultadaEl = consultada }); }
        foreach (var f in PtCalendario.FestivosColombia(ag + 1)) { p.Festivos.Add(new PtParametroFestivo { TenantId = tenantId, Fecha = f }); }
        foreach (var j in ag == 2024 ? Jnc2025.Concat(JncSolo2024) : Jnc2025) { p.Jurisdicciones.Add(new PtParametroJnc { TenantId = tenantId, Nombre = j }); }
        foreach (var (clave, t) in Tarifas) { p.Tarifas.Add(new PtParametroTarifa { TenantId = tenantId, Clave = clave, Valor = t.Base }); }
        return p;
    }

    public static string Numero(decimal v) => v.ToString("#,##0.######", NumeroCo);

    private static readonly NumberFormatInfo NumeroCo = new() { NumberGroupSeparator = ".", NumberDecimalSeparator = ",", NumberGroupSizes = [3] };

    /// <summary>Lee una cifra escrita a la colombiana: 55000, 55.000 o 55.000,5. Lo ambiguo (52374.00) se rechaza.</summary>
    public static bool TryCifra(string? texto, out decimal valor)
    {
        valor = 0;
        var t = (texto ?? string.Empty).Trim();
        return CifraRegex().IsMatch(t) && decimal.TryParse(t.Replace(".", string.Empty).Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out valor);
    }

    /// <summary>Lee un porcentaje: acepta coma o punto como decimal (0,12 o 0.12).</summary>
    public static bool TryPorcentaje(string? texto, out decimal valor)
    {
        valor = 0;
        var t = (texto ?? string.Empty).Trim();
        return PorcentajeRegex().IsMatch(t) && decimal.TryParse(t.Replace(',', '.'), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out valor);
    }

    [GeneratedRegex(@"^([0-9]{1,15}|[0-9]{1,3}(\.[0-9]{3}){1,4})(,[0-9]{1,6})?$")]
    private static partial Regex CifraRegex();

    [GeneratedRegex(@"^[0-9]{1,3}([.,][0-9]{1,4})?$")]
    private static partial Regex PorcentajeRegex();
}
