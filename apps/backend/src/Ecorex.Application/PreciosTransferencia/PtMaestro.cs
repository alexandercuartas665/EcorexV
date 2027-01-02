using System.Globalization;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Contenido del informe maestro (DUR 1625 de 2016, arts. 1.2.2.2.2.1 a 1.2.2.2.2.6). Calculo puro.</summary>
public static partial class PtMaestro
{
    public const string Prefijo = "IM-";
    public static bool Es(string codigo) => codigo.StartsWith(Prefijo, StringComparison.Ordinal);

    [GeneratedRegex(@"^\s*no aplica\W*$", RegexOptions.IgnoreCase)]
    private static partial Regex SinMotivoRx();
    /// <summary>RN-PT-90: una seccion que no aplica dice por que.</summary>
    public static bool SinMotivo(string texto) => SinMotivoRx().IsMatch(texto);

    private static PtNodo Nodo(int n, string titulo, string articulo, string protocolo, string plantilla) => new($"{Prefijo}{n}", $"IM-{n} {titulo}", 1, ["AM"], [$"{Prefijo}{n}"], $"DUR 1625 de 2016, art. {articulo}", protocolo + " Si algo no aplica al grupo, escriba \"No aplica\" y el motivo.", plantilla);

    public static readonly IReadOnlyList<PtNodo> Nodos =
    [
        Nodo(1, "Estructura organizativa", "1.2.2.2.2.1", "Organigrama legal y de propiedad del grupo, con la ubicaci\u00f3n de cada entidad.", "{imPropiedad}\n\n{imOrganigrama}\n\n{vinculados}"),
        Nodo(2, "Descripci\u00f3n del negocio", "1.2.2.2.2.2", "Factores de beneficio, cadena de suministro de los cinco productos o servicios principales y de los que pasen del 5 % de los ingresos, acuerdos de servicios, mercados y an\u00e1lisis funcional breve.",
            "Factores que generan los beneficios del grupo: [[validacion: factores de beneficio del grupo]].\n\nCadena de suministro de los cinco productos o servicios principales y de los que superan el 5 % de los ingresos: [[validacion: cadena de suministro]].\n\nAcuerdos importantes de prestaci\u00f3n de servicios entre entidades del grupo y c\u00f3mo se asignan sus costos: [[validacion: acuerdos de servicios intragrupo]].\n\nPrincipales mercados geogr\u00e1ficos: [[validacion: mercados del grupo]].\n\nContribuci\u00f3n de cada entidad a la creaci\u00f3n de valor (funciones, activos y riesgos): [[validacion: an\u00e1lisis funcional del grupo]].\n\n{imReestructuracion}"),
        Nodo(3, "Intangibles del grupo", "1.2.2.2.2.3", "Estrategia de investigaci\u00f3n y desarrollo, lista de intangibles y su due\u00f1o legal, acuerdos, pol\u00edtica de precios y transferencias del a\u00f1o.",
            "{imIntangibles}\n\nEntidades propietarias de los intangibles y acuerdos entre ellas: [[validacion: due\u00f1o legal y acuerdos de los intangibles]].\n\nTransferencias de intangibles en el a\u00f1o: [[validacion: transferencias de intangibles]].\n\n{imPolitica}"),
        Nodo(4, "Actividad financiera del grupo", "1.2.2.2.2.4", "C\u00f3mo se financia el grupo, qu\u00e9 entidades cumplen una funci\u00f3n central de financiaci\u00f3n y la pol\u00edtica de precios.",
            "{imFinanciacion}\n\nEntidades con funci\u00f3n central de financiaci\u00f3n, con su pa\u00eds y su sede de direcci\u00f3n efectiva: [[validacion: entidades financieras del grupo]].\n\n{imPolitica}"),
        Nodo(5, "Posici\u00f3n financiera y fiscal", "1.2.2.2.2.5", "Estados financieros consolidados del a\u00f1o, acuerdos anticipados de precios unilaterales y resoluciones sobre atribuci\u00f3n de ingresos entre pa\u00edses.",
            "{imConsolidado}\n\nEstados financieros consolidados del a\u00f1o {ag}: [[validacion: referencia de los estados financieros consolidados]].\n\nAcuerdos anticipados de precios unilaterales y otras resoluciones: [[validacion: acuerdos anticipados y resoluciones]]."),
    ];

    /// <summary>Datos del F6 y del encargo que usan las plantillas del maestro. Vacio si el F6 no esta aceptado.</summary>
    public static IEnumerable<(string Clave, string Valor)> Datos(PtDocContexto x, JsonObject? f6)
    {
        string T(string campo) => (f6 is null ? null : PtFormReglas.Texto(f6, campo))?.Replace("[[", "(").Replace("]]", ")").Trim().TrimEnd('.') ?? "";
        string O(string valor, string falta) => valor.Length > 0 ? valor : $"[[validacion: {falta}]]";
        var e = x.E;
        yield return ("imPropiedad", $"Matriz \u00faltima del grupo: {O(e.Matriz ?? "", "matriz \u00faltima")}{(T("paisMatriz") is { Length: > 0 } p && !PtAnexoExcel.Plano(e.Matriz ?? "").Contains(PtAnexoExcel.Plano(p), StringComparison.Ordinal) ? (e.Matriz ?? "").Contains('(') ? $" [[validacion: el F6 dice que la matriz es de {p}]]" : $" ({p})" : "")}. Matriz directa de {x.Cliente}: {O(e.MatrizDirecta ?? "", "matriz directa")}. Soporte de la propiedad: {O(x.MatrizSoporte ?? "", "soporte de la propiedad")}.");
        yield return ("imOrganigrama", $"Organigrama legal y de propiedad: {O(x.DelGrupo.GetValueOrDefault("organigrama", ""), "organigrama del grupo")}.");
        yield return ("imReestructuracion", T("reestrGrupo") switch { PtFormCatalogo.Si => "En el a\u00f1o hubo reestructuraciones en el grupo: [[validacion: describir las reestructuraciones, adquisiciones y desinversiones]].", PtFormCatalogo.No => "El grupo inform\u00f3 que no tuvo reestructuraciones en el a\u00f1o.", _ => "Reestructuraciones, adquisiciones y desinversiones del a\u00f1o: [[validacion: confirmar con el grupo]]." });
        yield return ("imIntangibles", $"Intangibles relevantes del grupo: {O(T("intangiblesGrupo"), "intangibles del grupo")}.");
        yield return ("imFinanciacion", $"C\u00f3mo se financia el grupo: {O(T("financGrupo"), "c\u00f3mo se financia el grupo")}.");
        yield return ("imPolitica", $"Pol\u00edtica de precios de transferencia del grupo: {O(x.DelGrupo.GetValueOrDefault("politicaPT", ""), "pol\u00edtica de precios de transferencia del grupo")}.");
        yield return ("imConsolidado", $"Ingresos consolidados del grupo en el a\u00f1o anterior: {(e.IngresosConsolidados > 0 ? PtEmisionReglas.Pesos(e.IngresosConsolidados) : "[[validacion: ingresos consolidados del grupo]]")}. Entidad que presenta el informe pa\u00eds por pa\u00eds: {O(e.CbcEntidad ?? T("cbc"), "entidad que presenta el pa\u00eds por pa\u00eds")}.");
    }
}

/// <summary>Informe pais por pais: tablas, notificacion y Excel. Calculo puro.</summary>
public static class PtCbc
{
    /// <summary>Columnas de la tabla 1, con su campo.</summary>
    public static readonly IReadOnlyList<(string Campo, string Nombre)> Cifras =
    [
        ("noVinculados", "Ingresos con no vinculados"), ("vinculados", "Ingresos con vinculados"), ("utilidad", "Utilidad antes de impuestos"), ("pagado", "Impuesto de renta pagado"), ("causado", "Impuesto de renta causado"),
        ("capital", "Capital declarado"), ("acumuladas", "Utilidades acumuladas"), ("empleados", "Empleados"), ("activos", "Activos tangibles"),
    ];

    /// <summary>Actividades de la tabla 2.</summary>
    public static readonly IReadOnlyList<string> Actividades =
    [
        "Investigaci\u00f3n y desarrollo", "Propiedad intelectual", "Compras o suministros", "Manufactura o producci\u00f3n", "Ventas, mercadeo o distribuci\u00f3n", "Administraci\u00f3n o servicios de apoyo", "Servicios a no vinculados",
        "Finanzas internas del grupo", "Servicios financieros regulados", "Seguros", "Tenencia de acciones", "Sin actividad", "Otra",
    ];

    public static decimal? Valor(PtCbcJurisdiccion j, string campo) => campo switch
    {
        "noVinculados" => j.IngresosNoVinculados,
        "vinculados" => j.IngresosVinculados,
        "utilidad" => j.UtilidadAntesImpuestos,
        "pagado" => j.ImpuestoPagado,
        "causado" => j.ImpuestoCausado,
        "capital" => j.Capital,
        "acumuladas" => j.UtilidadesAcumuladas,
        "empleados" => j.Empleados,
        "activos" => j.ActivosTangibles,
        _ => null,
    };

    public static void Poner(PtCbcJurisdiccion j, string campo, decimal? n)
    {
        switch (campo)
        {
            case "noVinculados": j.IngresosNoVinculados = n; break;
            case "vinculados": j.IngresosVinculados = n; break;
            case "utilidad": j.UtilidadAntesImpuestos = n; break;
            case "pagado": j.ImpuestoPagado = n; break;
            case "causado": j.ImpuestoCausado = n; break;
            case "capital": j.Capital = n; break;
            case "acumuladas": j.UtilidadesAcumuladas = n; break;
            case "empleados": j.Empleados = (int?)n; break;
            case "activos": j.ActivosTangibles = n; break;
        }
    }

    public static IReadOnlyList<int> Codigos(string actividades) => actividades.Split(',', StringSplitOptions.RemoveEmptyEntries).Select(a => int.Parse(a, CultureInfo.InvariantCulture)).ToList();

    /// <summary>Lo que falta para emitir: la notificacion si otra entidad presenta, o las dos tablas si presenta esta.</summary>
    public static IReadOnlyList<string> Faltas(PtEncargo e, bool presenta, IReadOnlyCollection<PtCbcJurisdiccion> js, IReadOnlyCollection<PtCbcEntidad> es)
    {
        var r = new List<string>();
        if (!presenta)
        {
            if (string.IsNullOrWhiteSpace(e.CbcEntidad)) { r.Add("la entidad que presenta"); }
            if (string.IsNullOrWhiteSpace(e.CbcPais)) { r.Add("su pa\u00eds"); }
            if (string.IsNullOrWhiteSpace(e.CbcTaxId)) { r.Add("su identificaci\u00f3n fiscal"); }
            return r;
        }
        if (js.Count == 0) { return ["al menos una jurisdicci\u00f3n"]; }
        foreach (var j in js.OrderBy(j => j.Pais, StringComparer.Ordinal))
        {
            var vacias = Cifras.Count(c => Valor(j, c.Campo) is null);
            if (vacias > 0) { r.Add($"{vacias} cifra(s) de {j.Pais}"); }
            var suyas = es.Where(x => x.Pais == j.Pais).ToList();
            if (suyas.Count == 0) { r.Add($"las entidades de {j.Pais}"); }
            else if (suyas.Any(x => x.Actividades.Length == 0)) { r.Add($"la actividad de las entidades de {j.Pais}"); }
        }
        return r;
    }

    public static string Huella(PtEncargo e, bool presenta, IEnumerable<PtCbcJurisdiccion> js, IEnumerable<PtCbcEntidad> es)
        => PtEmisionReglas.Sha($"{presenta}|{e.CbcEntidad}|{e.CbcPais}|{e.CbcTaxId}|{e.CbcMoneda}|"
            + string.Join('\u001e', js.OrderBy(j => j.Pais, StringComparer.Ordinal).Select(j => j.Pais + "|" + string.Join('|', Cifras.Select(c => Valor(j, c.Campo)?.ToString("0.##", CultureInfo.InvariantCulture)))))
            + string.Join('\u001e', es.OrderBy(x => x.Id).Select(x => $"{x.Pais}|{x.Nombre}|{x.TaxId}|{x.Actividades}")));

    /// <summary>XML ilustrativo: la estructura esta por verificar y no sirve para presentar.</summary>
    public static byte[] Xml(string cliente, string nit, PtEncargo e, IReadOnlyCollection<PtCbcJurisdiccion> js, IReadOnlyCollection<PtCbcEntidad> es)
    {
        var moneda = e.CbcMoneda ?? "COP";
        var doc = new XDocument(new XDeclaration("1.0", "utf-8", null),
            new XComment(" ILUSTRATIVO. Estructura por verificar con el esquema oficial. No sirve para presentar. "),
            new XElement("InformePaisPorPais", new XAttribute("ilustrativo", "true"), new XAttribute("anioGravable", e.AnioGravable),
                new XElement("EntidadInformante", new XElement("Nombre", cliente), new XElement("Nit", nit), new XElement("Grupo", e.Matriz), new XElement("Rol", PtEncargoTextos.RolCbc(e.RolCbc)), new XElement("Moneda", moneda)),
                js.OrderBy(j => j.Pais, StringComparer.Ordinal).Select(j => new XElement("Jurisdiccion", new XAttribute("pais", j.Pais),
                    Cifras.Select(c => new XElement(char.ToUpperInvariant(c.Campo[0]) + c.Campo[1..], c.Campo == "empleados" ? null : new XAttribute("moneda", moneda), Valor(j, c.Campo)?.ToString("0.##", CultureInfo.InvariantCulture))),
                    es.Where(x => x.Pais == j.Pais).OrderBy(x => x.Nombre, StringComparer.Ordinal).Select(x => new XElement("Entidad", new XElement("Nombre", x.Nombre), new XElement("IdentificacionFiscal", x.TaxId), Codigos(x.Actividades).Select(a => new XElement("Actividad", new XAttribute("codigo", a), Actividades[a - 1]))))))));
        using var ms = new MemoryStream();
        doc.Save(ms);
        return ms.ToArray();
    }

    public static byte[] Excel(string cliente, string nit, PtEncargo e, IReadOnlyCollection<PtCbcJurisdiccion> js, IReadOnlyCollection<PtCbcEntidad> es) => PtEmisionReglas.Libro(
    [
        ("Encabezado", ["Dato", "Valor"], [["Entidad que presenta", cliente], ["NIT", nit], ["A\u00f1o gravable", e.AnioGravable.ToString(CultureInfo.InvariantCulture)], ["Grupo", e.Matriz], ["Rol", PtEncargoTextos.RolCbc(e.RolCbc)], ["Moneda", e.CbcMoneda ?? "COP"]]),
        ("Tabla 1", ["Jurisdicci\u00f3n", .. Cifras.Select(c => c.Nombre)], js.OrderBy(j => j.Pais, StringComparer.Ordinal).Select(j => Cifras.Select(c => c.Campo == "empleados" ? j.Empleados : (object?)Valor(j, c.Campo)).Prepend(j.Pais).ToArray())),
        ("Tabla 2", ["Jurisdicci\u00f3n", "Entidad", "Identificaci\u00f3n fiscal", "Actividades"], es.OrderBy(x => x.Pais, StringComparer.Ordinal).ThenBy(x => x.Nombre, StringComparer.Ordinal).Select(x => new object?[] { x.Pais, x.Nombre, x.TaxId, string.Join("; ", Codigos(x.Actividades).Select(a => Actividades[a - 1])) })),
    ]);
}
