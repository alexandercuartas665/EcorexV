using System.Text.Json;
using System.Text.RegularExpressions;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Seccion de la biblioteca metodologica.</summary>
/// <param name="Insumos">F1 a F6 y MAT, MTX (matriz confirmada), FC3 (metodo), CMP (resultado) y JNC (soporte de no cooperantes).</param>
/// <param name="Numerales">Contenido minimo del informe local que cubre (RN-PT-90).</param>
/// <param name="Desde">Version en que entro o cambio por ultima vez.</param>
public sealed record PtNodo(string Codigo, string Titulo, int Peso, IReadOnlyList<string> Insumos, IReadOnlyList<string> Numerales, string Norma, string Protocolo, string Plantilla, int Desde = 1);

/// <summary>Datos que puede usar una plantilla.</summary>
public static partial class PtBiblioteca
{
    public const int Inicial = 1;

    public static readonly IReadOnlyList<string> Insumos = ["F1", "F2", "F3", "F4", "F5", "F6", "MAT", "MTX", "FC3", "CMP", "JNC"];

    /// <summary>Contenido minimo del informe local (DUR 1625 de 2016, arts. 1.2.2.2.1.1 a 1.2.2.2.1.5).</summary>
    public static readonly IReadOnlyList<(string Clave, string Nombre)> Numerales =
    [
        ("IL-1.1", "Estructura organizacional y de gesti\u00f3n"),
        ("IL-1.2", "Actividad, estrategias y reestructuraciones"),
        ("IL-1.3", "Principales competidores"),
        ("IL-1.4", "Contratos o acuerdos con vinculados"),
        ("IL-1.5", "Funciones de cada parte"),
        ("IL-1.6", "Activos utilizados"),
        ("IL-1.7", "Riesgos asumidos"),
        ("IL-1.8", "Coberturas y mitigaci\u00f3n"),
        ("IL-1.9", "Compensaciones entre operaciones"),
        ("IL-1.10", "Otra informaci\u00f3n relevante de la compa\u00f1\u00eda"),
        ("IL-3.1", "Descripci\u00f3n de cada operaci\u00f3n y sus vinculados"),
        ("IL-3.2", "M\u00e9todo y su justificaci\u00f3n"),
        ("IL-3.3", "Parte analizada"),
        ("IL-3.4", "Comparables, fuentes, fecha y rechazados"),
        ("IL-3.5", "Comparables internos"),
        ("IL-3.6", "Actividad de cada comparable"),
        ("IL-3.7", "Estados financieros de comparables y parte analizada"),
        ("IL-3.8", "Ajustes de comparabilidad"),
        ("IL-3.9", "Precios o m\u00e1rgenes de las partes"),
        ("IL-3.10", "Rango y estad\u00edstica usada"),
        ("IL-3.11", "Conclusi\u00f3n: rango, mediana y ajuste"),
        ("IL-3.12", "Anexos"),
        ("IL-3.13", "Pol\u00edticas globales de precios de transferencia"),
        ("IL-3.14", "Otra informaci\u00f3n relevante de las operaciones"),
    ];

    /// <summary>Nombre de cada dato que una plantilla escribe entre llaves.</summary>
    public static readonly IReadOnlyDictionary<string, string> Datos = new Dictionary<string, string>
    {
        ["cliente"] = "Nombre del cliente",
        ["imPropiedad"] = "Matriz \u00faltima y directa",
        ["imOrganigrama"] = "Organigrama del grupo",
        ["imReestructuracion"] = "Reestructuraciones del grupo",
        ["imIntangibles"] = "Intangibles del grupo",
        ["imFinanciacion"] = "Financiaci\u00f3n del grupo",
        ["imPolitica"] = "Pol\u00edtica de precios del grupo",
        ["imConsolidado"] = "Ingresos consolidados y pa\u00eds por pa\u00eds",
        ["nit"] = "NIT",
        ["ag"] = "A\u00f1o gravable",
        ["actividad"] = "Actividad econ\u00f3mica",
        ["grupo"] = "Grupo y matriz controlante",
        ["vinculados"] = "Vinculados",
        ["politica"] = "Pol\u00edtica del grupo",
        ["reestructuracion"] = "Reestructuraciones del a\u00f1o",
        ["segmentos"] = "Ventas por segmento",
        ["competidores"] = "Competidores",
        ["riesgos"] = "Riesgos calificados",
        ["coberturas"] = "Coberturas",
        ["operaciones"] = "Operaciones de la matriz",
        ["total"] = "Total de operaciones",
        ["prestamos"] = "Condiciones de los pr\u00e9stamos",
        ["jnc"] = "Soporte de jurisdicciones no cooperantes",
        ["metodos"] = "M\u00e9todo, justificaci\u00f3n y descarte",
        ["parte"] = "Parte analizada",
        ["comparables"] = "Comparables aceptados y rechazados",
        ["ajustes"] = "Ajustes de comparabilidad",
        ["rangos"] = "Rango y resultado",
        ["conclusion"] = "Conclusi\u00f3n y ajuste",
        ["anexos"] = "Archivos del expediente",
    };

    private const string Marca = "[[validacion: ";

    public static readonly IReadOnlyList<PtNodo> Base =
    [
        new("RE", "Resumen ejecutivo", 8, ["F1", "MTX", "FC3", "CMP"], [], "DUR 1625 de 2016, arts. 1.2.2.2.1.1 a 1.2.2.2.1.5",
            "Resumir el alcance, el m\u00e9todo, el rango y la conclusi\u00f3n. Sin cifras nuevas: todas salen de los cap\u00edtulos.",
            "{cliente} (NIT {nit}) analiz\u00f3 sus operaciones con vinculados del a\u00f1o gravable {ag}, por un total de {total}.\n\n{conclusion}"),
        new("1", "Cap. 1 \u00b7 Marco legal y alcance", 6, ["F1"], ["IL-1.10"], "Estatuto Tributario, arts. 260-1 a 260-11",
            "Citar el r\u00e9gimen aplicable y el a\u00f1o gravable. Las normas salen de la biblioteca, no se escriben de memoria.",
            "Este informe local se prepara para {cliente}, NIT {nit}, por el a\u00f1o gravable {ag}, bajo los art\u00edculos 260-1 a 260-11 del Estatuto Tributario y el Decreto 1625 de 2016.\n\nHechos relevantes del a\u00f1o: " + Marca + "otra informaci\u00f3n relevante de la compa\u00f1\u00eda, o indicar que no la hay]]."),
        new("2.1", "Cap. 2.1 \u00b7 Estructura del grupo", 8, ["F6"], ["IL-1.1", "IL-3.13"], "Contenido del informe local: estructura (IL-1.1) y pol\u00edticas del grupo (IL-3.13)",
            "Describir la estructura con el organigrama del F6 y citar su RI. Decir a qui\u00e9n reporta la direcci\u00f3n local y en qu\u00e9 pa\u00eds est\u00e1.",
            "{grupo}\n\nLa direcci\u00f3n local reporta a " + Marca + "personas a quienes reporta la direcci\u00f3n local y pa\u00eds]].\n\n{vinculados}\n\n{politica}"),
        new("2.2", "Cap. 2.2 \u00b7 Actividad y negocio", 8, ["F1", "F3"], ["IL-1.2", "IL-1.3"], "Contenido del informe local: actividad (IL-1.2) y competidores (IL-1.3)",
            "Describir la actividad y la evoluci\u00f3n de ventas. Toda cifra lleva su fuente. Redactar desde el F1 y el F3 sin copiar respuestas literales.",
            "{cliente} se dedica a {actividad}.\n\nDescripci\u00f3n del negocio y del mercado: " + Marca + "redactar desde el F1 y el F3]]. Las ventas variaron " + Marca + "variaci\u00f3n de ventas frente al a\u00f1o anterior]].\n\n{segmentos}\n\n{competidores}\n\n{reestructuracion}"),
        new("2.5", "Cap. 2.5 \u00b7 Funciones, activos y riesgos", 12, ["F1", "F2"], ["IL-1.5", "IL-1.6", "IL-1.7"], "Contenido del informe local: funciones, activos y riesgos (IL-1.5 a IL-1.7)",
            "Redactar desde el F1 (funciones y activos) y la matriz de riesgos del F2. No copiar c\u00f3digos de pregunta ni respuestas literales.",
            "Funciones de cada parte: " + Marca + "redactar las funciones desde el F1]].\n\nActivos utilizados: " + Marca + "redactar los activos desde el F1]].\n\n{riesgos}"),
        new("2.8", "Cap. 2.8 \u00b7 Coberturas", 4, ["F4"], ["IL-1.8", "IL-1.9"], "Contenido del informe local: coberturas (IL-1.8) y compensaciones (IL-1.9)",
            "Confirmar con el F4 si hay coberturas con vinculados. Decir si se compensaron operaciones entre s\u00ed.",
            "{coberturas}\n\nCompensaciones entre operaciones: " + Marca + "confirmar si hubo compensaciones entre operaciones con vinculados]]."),
        new("3.1", "Cap. 3.1 \u00b7 Operaciones con vinculados", 12, ["MAT", "MTX", "F5", "JNC"], ["IL-3.1", "IL-3.14"], "Contenido del informe local: operaciones (IL-3.1); Estatuto Tributario, art. 260-7 (no cooperantes)",
            "Listar las operaciones de la matriz con su tipo y monto. La suma cuadra con la declaraci\u00f3n informativa.",
            "En {ag} la compa\u00f1\u00eda registr\u00f3 operaciones con vinculados por {total}.\n\n{operaciones}\n\n{prestamos}\n\n{jnc}"),
        new("3.2", "Cap. 3.2 \u00b7 M\u00e9todo m\u00e1s apropiado", 12, ["FC3"], ["IL-3.2", "IL-3.3"], "Estatuto Tributario, art. 260-3; contenido del informe local (IL-3.2 e IL-3.3)",
            "Llevar el m\u00e9todo, el indicador y la justificaci\u00f3n del F-C3, con el descarte de los dem\u00e1s m\u00e9todos. Decir qu\u00e9 parte se analiz\u00f3 y por qu\u00e9.",
            "{metodos}\n\n{parte}"),
        new("3.10", "Cap. 3.10 \u00b7 Comparables, rango y resultado", 14, ["FC3", "CMP"], ["IL-3.4", "IL-3.5", "IL-3.6", "IL-3.7", "IL-3.8", "IL-3.9", "IL-3.10"], "DUR 1625 de 2016, art. 1.2.2.2.4.5 (rango intercuartil); contenido del informe local (IL-3.4 a IL-3.10)",
            "Mostrar la tabla de rango con Q1, mediana y Q3 rotulados y la fuente de los comparables. Decir por qu\u00e9 no hay comparables internos y a qu\u00e9 se dedica cada comparable.",
            "{comparables}\n\nComparables internos: " + Marca + "decir si existen y por qu\u00e9 no se usaron]]. Actividad de los comparables: " + Marca + "describir a qu\u00e9 se dedica cada comparable y citar sus estados financieros]].\n\n{ajustes}\n\n{rangos}"),
        new("4", "Cap. 4 \u00b7 Conclusiones", 10, ["FC3", "CMP"], ["IL-3.11"], "Estatuto Tributario, art. 260-2",
            "Concluir solo con lo que dicen el 3.2 y el 3.10.", "{conclusion}"),
        new("A", "Anexos", 6, ["MAT"], ["IL-1.4", "IL-3.12"], "Contenido del informe local: contratos (IL-1.4) y anexos (IL-3.12)",
            "Relacionar los estados financieros, los contratos, los cambios societarios y los acuerdos anticipados de precios vigentes con su RI.",
            "{anexos}\n\nAcuerdos anticipados de precios vigentes: " + Marca + "indicar si hay acuerdos anticipados de precios]]."),
    ];

    /// <summary>RE primero, los capitulos por su numero y los anexos al final.</summary>
    public static decimal Orden(string codigo)
    {
        if (codigo == "RE") { return -1; }
        if (PtMaestro.Es(codigo)) { return 1000 + int.Parse(codigo[PtMaestro.Prefijo.Length..], System.Globalization.CultureInfo.InvariantCulture); }
        if (codigo.Length == 0 || !char.IsDigit(codigo[0])) { return 9999; }
        var p = codigo.Split('.');
        return int.Parse(p[0], System.Globalization.CultureInfo.InvariantCulture) + (p.Length > 1 ? int.Parse(p[1], System.Globalization.CultureInfo.InvariantCulture) / 1000m : 0);
    }

    public static IReadOnlyList<PtNodo> Leer(string json) => JsonSerializer.Deserialize<List<PtNodo>>(json) ?? [];
    public static string Escribir(IEnumerable<PtNodo> nodos) => JsonSerializer.Serialize(nodos.OrderBy(n => Orden(n.Codigo)));

    [GeneratedRegex(@"^(RE|A|[1-9]\d?(\.[1-9]\d?)?)$")]
    private static partial Regex CodigoValido();
    [GeneratedRegex(@"\{(\w+)\}")]
    internal static partial Regex Dato();

    public static IReadOnlyList<string> DatosDe(string plantilla) => Dato().Matches(plantilla).Select(m => m.Groups[1].Value).Distinct().ToList();

    /// <summary>Que esta mal en una seccion; null si se puede guardar.</summary>
    public static string? Error(PtNodo n)
    {
        if (!CodigoValido().IsMatch(n.Codigo)) { return "El c\u00f3digo es un cap\u00edtulo o subcap\u00edtulo, por ejemplo 2.9"; }
        if (n.Titulo.Length == 0 || n.Protocolo.Length == 0 || n.Plantilla.Length == 0) { return "T\u00edtulo, protocolo y plantilla son obligatorios"; }
        if (n.Peso is < 1 or > 50) { return "El peso va de 1 a 50"; }
        if (n.Insumos.Count == 0 || n.Insumos.Any(i => !Insumos.Contains(i))) { return $"Escoja al menos un insumo entre {string.Join(", ", Insumos)}"; }
        if (n.Numerales.FirstOrDefault(x => Numerales.All(y => y.Clave != x)) is string mal) { return $"El numeral {mal} no existe en el contenido del informe local"; }
        return DatosDe(n.Plantilla).FirstOrDefault(d => !Datos.ContainsKey(d)) is string dato ? $"La plantilla usa el dato {{{dato}}}, que no existe" : null;
    }

    /// <summary>RN-PT-90: numerales del contenido minimo que ninguna seccion cubre.</summary>
    public static IReadOnlyList<string> SinCubrir(IEnumerable<PtNodo> nodos)
    {
        var cubiertos = nodos.SelectMany(n => n.Numerales).ToHashSet();
        return Numerales.Where(n => !cubiertos.Contains(n.Clave)).Select(n => n.Clave).ToList();
    }
}
