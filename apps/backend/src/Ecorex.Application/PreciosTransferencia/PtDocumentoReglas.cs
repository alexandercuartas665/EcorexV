using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Opciones del ano sobre el documento, por validar con la firma.</summary>
/// <param name="ApruebaQuienEscribe">Quien escribio una seccion puede aprobarla.</param>
public sealed record PtOpcionesDocumento(bool ApruebaQuienEscribe = true)
{
    public static PtOpcionesDocumento De(PtParametroAnio p) => new(p.ApruebaQuienEscribe ?? true);
}

/// <summary>Lo que el documento toma del encargo.</summary>
public sealed record PtDocContexto(PtEncargo E, string Cliente, string Nit, string? Actividad, PtInsumos Ins, IReadOnlyList<PtAnalizado> Analisis, IReadOnlyList<PtJncDto> Jnc, IReadOnlyList<string> Archivos)
{
    public string? MatrizSoporte { get; init; }
    /// <summary>Archivos del F6 aceptado: campo y referencia en el expediente.</summary>
    public IReadOnlyDictionary<string, string> DelGrupo { get; init; } = new Dictionary<string, string>();
}

public sealed record PtInsumoDoc(string Clave, bool Ok, string Texto);

/// <summary>Reglas del informe local. Calculo puro: no toca la base de datos.</summary>
public static partial class PtDocumentoReglas
{
    private static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");

    [GeneratedRegex(@"\[\[validacion: ([^\]]+)\]\]")]
    private static partial Regex MarcaRx();
    [GeneratedRegex(@"\bF\d{1,2}\.\d+\b")]
    private static partial Regex CodigoRx();
    [GeneratedRegex(@"\n{3,}")]
    private static partial Regex HuecosRx();
    [GeneratedRegex(@"\s*\([^()]*\bF\d{1,2}\.\d+\b[^()]*\)")]
    private static partial Regex CodigoEntreParentesisRx();

    public static IReadOnlyList<string> Marcas(string texto) => MarcaRx().Matches(texto).Select(m => m.Groups[1].Value).ToList();

    /// <summary>El texto partido en marcas y no marcas, para resaltarlas en pantalla.</summary>
    public static IEnumerable<(bool Marca, string Texto)> Trozos(string texto)
    {
        var i = 0;
        foreach (Match m in MarcaRx().Matches(texto))
        {
            if (m.Index > i) { yield return (false, texto[i..m.Index]); }
            yield return (true, "Por validar: " + m.Groups[1].Value);
            i = m.Index + m.Length;
        }
        if (i < texto.Length) { yield return (false, texto[i..]); }
    }

    /// <summary>Cambia una marca por su dato validado; null si ya no esta.</summary>
    public static string? Resolver(string texto, int indice, string dato)
    {
        var ms = MarcaRx().Matches(texto);
        return indice < 0 || indice >= ms.Count ? null : string.Concat(texto.AsSpan(0, ms[indice].Index), dato, texto.AsSpan(ms[indice].Index + ms[indice].Length));
    }

    // ============================================== Datos ==============================================

    private static string Pesos(decimal n) => PtEncargosService.Pesos(n);
    private static string Celda(string? s) => (string.IsNullOrWhiteSpace(s) ? "-" : s).Replace("[[", "(").Replace("]]", ")").Replace('|', '/').Replace('\n', ' ').Trim();
    private const string Subordinacion = "Subordinaci\u00f3n (matriz o filial)";

    /// <summary>En el documento se describe el vinculo, no a la empresa: con el codigo 1 el vinculado puede ser la matriz.</summary>
    public static string? Vinculacion(int tipo) => tipo == 1 ? Subordinacion : PtEncargoTextos.Vinculaciones.GetValueOrDefault(tipo);

    private static string Fila(params string?[] xs) => "| " + string.Join(" | ", xs.Select(Celda)) + " |";
    /// <summary>Lo que escribio una persona pasa como dato: no puede abrir ni cerrar una marca de validacion.</summary>
    private static string Libre(string? s) => (s ?? string.Empty).Replace("[[", "(").Replace("]]", ")").Trim().TrimEnd('.');
    private static string Unir(string separador, IEnumerable<string> xs) => string.Join(separador, xs.Where(x => x.Length > 0));

    private static string Titulo(PtDocContexto x, PtAnalizado z) => PtEncargoTextos.Tipo(z.Tipo) + (z.EsPrestamo ? $" con {Vinculado(x.E, z.Operaciones[0])?.Nombre ?? "-"}" : "");
    private static PtEncargoVinculado? Vinculado(PtEncargo e, PtEncargoOperacion o) => e.Vinculados.FirstOrDefault(v => v.Id == o.VinculadoId);
    private static string Metodo(PtAnalizado z) => z.EsPrestamo ? "PC" : z.Analisis?.Metodo ?? "-";
    private static string Unidad(PtAnalizado z) => z.EsPrestamo || Metodo(z) != "PC" ? " %" : "";

    /// <summary>Respuestas de un formulario ya aceptado. Lo que el cliente esta corrigiendo no entra al documento.</summary>
    private static System.Text.Json.Nodes.JsonObject? Respuestas(PtDocContexto x, PtForm k) => x.Ins.De(k) is { Estado: PtFormEstado.Aceptado } f ? f.Datos() : null;

    public static IReadOnlyDictionary<string, string> Datos(PtDocContexto x)
    {
        var e = x.E;
        var ops = e.Operaciones.Where(o => !o.IsDeleted).OrderBy(o => o.Tipo, StringComparer.Ordinal).ThenBy(o => o.Orden).ToList();
        var vs = e.Vinculados.Where(v => !v.IsDeleted && ops.Any(o => o.VinculadoId == v.Id)).OrderBy(v => v.Orden).ToList();
        var (f1, f2, f3, f4, f6) = (Respuestas(x, PtForm.F1), Respuestas(x, PtForm.F2), Respuestas(x, PtForm.F3), Respuestas(x, PtForm.F4), Respuestas(x, PtForm.F6));
        string Tabla(string titulo, IEnumerable<string> filas, string cabeza) => filas.ToList() is { Count: > 0 } xs ? $"{titulo}\n{cabeza}\n{string.Join('\n', xs)}" : "";

        var r = new Dictionary<string, string>
        {
            ["cliente"] = x.Cliente,
            ["nit"] = PtEncargoTextos.NitConDv(x.Nit),
            ["ag"] = e.AnioGravable.ToString(CultureInfo.InvariantCulture),
            ["actividad"] = Libre(f1 is null ? x.Actividad : PtFormReglas.Texto(f1, "actividad")) is { Length: > 0 } act ? act : "[[validacion: actividad econ\u00f3mica principal]]",
            ["grupo"] = !e.GrupoMultinacional ? $"{x.Cliente} no pertenece a un grupo multinacional."
                : $"{x.Cliente} hace parte del grupo multinacional cuya matriz controlante es {(string.IsNullOrWhiteSpace(e.Matriz) ? "[[validacion: matriz controlante]]" : e.Matriz)}{PaisMatriz(e.Matriz, f6)}.",
            ["vinculados"] = Tabla($"Vinculados con operaciones en el a\u00f1o: {vs.Count}.", vs.Select(v => Fila(v.Nombre, v.TaxId ?? "Sin identificaci\u00f3n fiscal", Unir(", ", [v.Ciudad ?? "", v.Pais]), Vinculacion(v.TipoVinculacion))),
                Fila("Vinculado", "Identificaci\u00f3n", "Domicilio", "Vinculaci\u00f3n")) is { Length: > 0 } tv ? tv : "La compa\u00f1\u00eda no tiene vinculados registrados con operaciones en el a\u00f1o.",
            ["politica"] = !e.GrupoMultinacional ? "" : "Pol\u00edtica de precios de transferencia del grupo: [[validacion: resumir la pol\u00edtica del grupo que afecta las operaciones]].",
            ["reestructuracion"] = f1 is null ? "" : PtFormReglas.Texto(f1, "reestr") == PtFormCatalogo.Si ? "En el a\u00f1o hubo reestructuraciones: [[validacion: describir la reestructuraci\u00f3n desde el F1]]."
                : "La compa\u00f1\u00eda no tuvo reestructuraciones empresariales en el a\u00f1o.",
            ["segmentos"] = f3 is null ? "" : Tabla("Ventas por segmento:", PtFormReglas.Filas(f3, "ventasSegmento").Select(r => Fila(r.GetValueOrDefault("segmento"), r.GetValueOrDefault("pct") + " %")), Fila("Segmento", "Participaci\u00f3n")),
            ["competidores"] = f3 is null ? "" : Tabla("Principales competidores:", PtFormReglas.Filas(f3, "competidores").Select(r => Fila(r.GetValueOrDefault("nombre"), r.GetValueOrDefault("pais"), r.GetValueOrDefault("pct") + " %")), Fila("Competidor", "Pa\u00eds", "Participaci\u00f3n"))
                is { Length: > 0 } tc ? tc : "Principales competidores: [[validacion: principales competidores]].",
            ["riesgos"] = Riesgos(f2),
            ["coberturas"] = x.Ins.De(PtForm.F4) is { Aplica: false } || (f4 is not null && PtFormReglas.Texto(f4, "prestamos") == PtFormCatalogo.No) ? "La compa\u00f1\u00eda no tuvo financiamiento con vinculados. Coberturas con vinculados: [[validacion: confirmar si hay coberturas con vinculados]]."
                : f4 is null ? "" : PtFormReglas.Texto(f4, "coberturas") == PtFormCatalogo.Si ? "La compa\u00f1\u00eda tiene coberturas con vinculados: [[validacion: describir las coberturas desde el F4]]."
                : "La compa\u00f1\u00eda inform\u00f3 que no tiene coberturas ni derivados con vinculados.",
            ["operaciones"] = Tabla("Operaciones del a\u00f1o:", ops.Select(o => Fila(PtEncargoTextos.Tipo(o.Tipo), Vinculado(e, o)?.Nombre, Vinculado(e, o)?.Pais, Pesos(o.Monto))), Fila("Tipo de operaci\u00f3n", "Vinculado", "Pa\u00eds", "Monto")),
            ["total"] = Pesos(ops.Sum(o => o.Monto)),
            ["prestamos"] = Tabla("Condiciones de los pr\u00e9stamos con vinculados:", ops.Where(o => PtSujecion.Tipo(o.Tipo)?.EsPrestamo == true).Select(o =>
            {
                var a = x.Analisis.FirstOrDefault(z => z.EsPrestamo && z.Operaciones[0].Id == o.Id)?.Analisis;
                return Fila(Vinculado(e, o)?.Nombre, o.Principal is decimal p ? Pesos(p) : null, o.Tasa is decimal t ? $"{PtAnalisisReglas.N(t)} %" : null, a?.PlazoMeses is int m ? $"{m} meses" : null, a?.Garantia, a?.Calificacion, a?.Solvencia);
            }), Fila("Vinculado", "Principal", "Tasa", "Plazo", "Garant\u00eda", "Calificaci\u00f3n", "Solvencia")),
            ["jnc"] = Unir("\n\n", x.Jnc.Select(j => $"Egresos con {j.Nombre} ({j.Pais}, jurisdicci\u00f3n no cooperante) por {Pesos(j.Egresos)}. Funciones: {Libre(j.Soporte?.Funciones)}. Activos: {Libre(j.Soporte?.Activos)}. Riesgos: {Libre(j.Soporte?.Riesgos)}. Costos y gastos: {Libre(j.Soporte?.Costos)}. Soporte: {j.Archivo ?? "sin cargar"}.")),
            ["metodos"] = Unir("\n\n", x.Analisis.Select(z => TextoMetodo(x, z))) is { Length: > 0 } tm ? tm : SinAnalisis,
            ["parte"] = Unir("\n", x.Analisis.Where(z => !z.EsPrestamo && z.Analisis?.MetodoEn is not null).Select(z => $"Parte analizada en {Titulo(x, z)}: {(z.Analisis!.Parte == 1 ? $"{x.Cliente}, en Colombia" : "el vinculado del exterior")}. Raz\u00f3n: [[validacion: por qu\u00e9 es la parte de an\u00e1lisis menos complejo]].")),
            ["comparables"] = Unir("\n\n", x.Analisis.Select(z => TextoComparables(x, z))) is { Length: > 0 } tcm ? tcm : SinAnalisis,
            ["ajustes"] = Unir("\n", x.Analisis.Where(z => !z.EsPrestamo && z.Analisis is not null).Select(z => z.Analisis!.IndicadorAjustado is not decimal v ? $"En {Titulo(x, z)} no se hicieron ajustes de comparabilidad."
                : $"En {Titulo(x, z)} se hicieron ajustes de comparabilidad ({string.Join(", ", (z.Analisis.TiposAjuste ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries).Select(t => PtAnalisisReglas.TiposAjuste.GetValueOrDefault(int.Parse(t, CultureInfo.InvariantCulture))))}): el resultado pas\u00f3 de {Num(z.R.Indicador, z)} a {Num(v, z)}. Soporte: {Libre(z.Analisis.AjustesSoporte)}.")),
            ["rangos"] = Unir("\n\n", x.Analisis.Select(z => TextoRango(x, z))) is { Length: > 0 } tr ? tr : SinAnalisis,
            ["conclusion"] = Unir("\n\n", x.Analisis.Select(z => Conclusion(x, z))) is { Length: > 0 } tco ? tco : SinAnalisis,
            ["anexos"] = Tabla("Anexos que reposan en el expediente:", x.Archivos.Select(a => Fila(a[..a.IndexOf(' ')], a[(a.IndexOf(' ') + 1)..])), Fila("Referencia", "Archivo")) is { Length: > 0 } ta ? ta : "Anexos: [[validacion: relacionar los anexos del informe]].",
        };
        foreach (var (clave, valor) in PtMaestro.Datos(x, f6)) { r[clave] = valor; }
        return r;
    }

    private const string SinAnalisis = "Ning\u00fan tipo de operaci\u00f3n supera el tope de documentaci\u00f3n del a\u00f1o.";

    private static string Num(decimal? v, PtAnalizado z) => v is decimal n ? PtAnalisisReglas.N(n) + Unidad(z) : "sin dato";

    /// <summary>El pais que dio el cliente en el F6. Si la firma ya escribio otro junto al nombre, lo decide una persona.</summary>
    private static string PaisMatriz(string? matriz, System.Text.Json.Nodes.JsonObject? f6)
        => f6 is null || PtFormReglas.Texto(f6, "paisMatriz") is not { Length: > 0 } p || string.IsNullOrWhiteSpace(matriz) || PtAnexoExcel.Plano(matriz).Contains(PtAnexoExcel.Plano(p), StringComparison.Ordinal) ? ""
            : matriz.Contains('(') ? $" [[validacion: confirmar el pa\u00eds de la matriz; el cliente inform\u00f3 {p}]]" : $" ({p})";

    private static string Riesgos(System.Text.Json.Nodes.JsonObject? f2)
    {
        if (f2 is null) { return ""; }
        var filas = PtFormCatalogo.Riesgos.Select(r => (R: r, C: PtFormReglas.Riesgo(f2, r.Id))).Where(y => y.C is not null).OrderByDescending(y => y.C!.Value.Residual).ToList();
        return filas.Count == 0 ? "La compa\u00f1\u00eda no report\u00f3 riesgos que le apliquen: [[validacion: confirmar que no asume riesgos]]."
            : $"Riesgos que la compa\u00f1\u00eda asume, seg\u00fan su calificaci\u00f3n: {filas.Count}. Los de mayor riesgo residual son:\n{Fila("Riesgo", "Familia", "Inherente", "Residual")}\n{string.Join('\n', filas.Take(8).Select(y => Fila(y.R.Nombre, y.R.Familia, y.C!.Value.Inherente.ToString(Co), y.C.Value.Residual.ToString("0.#", Co))))}";
    }

    private static string TextoMetodo(PtDocContexto x, PtAnalizado z)
    {
        if (z.EsPrestamo) { return $"{Titulo(x, z)}: se aplic\u00f3 el m\u00e9todo PC ({PtEncargoTextos.Metodos["PC"]}) sobre la tasa de inter\u00e9s, comparando el principal, el plazo, la calificaci\u00f3n de riesgo, la garant\u00eda, la solvencia del deudor y la tasa."; }
        if (z.Analisis is not { MetodoEn: not null, Metodo: string m } a) { return $"{Titulo(x, z)}: [[validacion: m\u00e9todo sin guardar en el F-C3]]."; }
        string?[] cs = [a.CriterioHechos, a.CriterioInformacion, a.CriterioComparabilidad, a.CriterioAjustes];
        var pli = a.Pli is null ? "" : $", con el indicador {a.Pli} ({PtEncargoTextos.Indicadores.GetValueOrDefault(a.Pli, a.Pli)})";
        return $"{Titulo(x, z)}: se aplic\u00f3 el m\u00e9todo {m} ({PtEncargoTextos.Metodos[m]}){pli}. {string.Join(" ", PtAnalisisReglas.Criterios.Zip(cs, (c, t) => $"{c.Nombre}: {Libre(t)}."))}"
            + $" M\u00e9todos descartados: {string.Join("; ", PtAnalisisReglas.Descartes(a).OrderBy(d => d.Key, StringComparer.Ordinal).Select(d => $"{d.Key}: {Libre(d.Value)}"))}.";
    }

    private static string TextoComparables(PtDocContexto x, PtAnalizado z)
    {
        var cs = z.Analisis?.Comparables.OrderBy(c => c.Orden).ToList() ?? [];
        if (cs.Count == 0) { return $"{Titulo(x, z)}: [[validacion: faltan los comparables]]."; }
        var filas = cs.Select(c => Fila(c.Nombre, PtAnalisisReglas.N(c.Valor) + Unidad(z), c.Fuente, c.FechaConsulta?.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
            c.Estado == PtComparableEstado.Aceptado ? "Aceptado" : $"Rechazado: {Libre(c.Cambios.OrderBy(h => h.Fecha).LastOrDefault()?.Motivo)}"));
        return $"Comparables de {Titulo(x, z)}: se aceptaron {cs.Count(c => c.Estado == PtComparableEstado.Aceptado)} de {cs.Count} revisados.\n{Fila("Comparable", "Valor", "Fuente", "Consulta", "Resultado")}\n{string.Join('\n', filas)}"
            + (string.IsNullOrWhiteSpace(z.Analisis!.PlurianualMotivo) ? "" : $"\nUso de datos de varios a\u00f1os: {Libre(z.Analisis.PlurianualMotivo)}.");
    }

    private static string TextoRango(PtDocContexto x, PtAnalizado z)
    {
        if (z.R.Rango is { } r)
        {
            return $"Rango intercuartil de {Titulo(x, z)}. Comparables usados: {z.R.Aceptados}.\n{Fila("M\u00ednimo", "Q1", "Mediana", "Q3", "M\u00e1ximo", "Resultado de la parte analizada")}\n"
                + Fila(Num(r.Minimo, z), Num(r.Q1, z), Num(r.Mediana, z), Num(r.Q3, z), Num(r.Maximo, z), Num(z.R.Comparado, z));
        }
        return z.R.Unico is decimal u ? $"{Titulo(x, z)}: con un solo comparable id\u00e9ntico el precio de referencia es {Num(u, z)} y el pactado es {Num(z.R.Comparado, z)}." : $"{Titulo(x, z)}: [[validacion: falta el rango]].";
    }

    private static string Conclusion(PtDocContexto x, PtAnalizado z)
    {
        if (z.R.Dentro is not bool dentro) { return $"{Titulo(x, z)}: [[validacion: falta el resultado del an\u00e1lisis]]."; }
        var contra = z.R.Rango is { } r ? $"del rango intercuartil [{Num(r.Q1, z)} ; {Num(r.Q3, z)}], con mediana {Num(r.Mediana, z)}" : $"del precio de referencia {Num(z.R.Unico, z)}";
        var texto = $"{Titulo(x, z)}: el resultado de la parte analizada ({Num(z.R.Comparado, z)}) {(dentro ? "est\u00e1 dentro" : "est\u00e1 fuera")} {contra}.";
        if (z.EsPrestamo) { return texto + (dentro ? " La tasa cumple el principio de plena competencia." : ""); }
        if (dentro) { return texto + " No se requiere ajuste."; }
        return texto + (z.R.Confirmado && z.Analisis?.AjusteMonto is decimal n ? $" El ajuste a la mediana es de {Pesos(n)}." : " [[validacion: falta que una persona confirme el ajuste]]");
    }

    // ============================================== Secciones ==============================================

    public static string Redactar(PtNodo n, IReadOnlyDictionary<string, string> datos)
        => HuecosRx().Replace(PtBiblioteca.Dato().Replace(n.Plantilla, m => datos.GetValueOrDefault(m.Groups[1].Value, m.Value)), "\n\n").Trim();

    /// <summary>Los datos que usa la seccion, para saber despues si alguno cambio.</summary>
    public static string Foto(PtNodo n, IReadOnlyDictionary<string, string> datos)
        => JsonSerializer.Serialize(PtBiblioteca.DatosDe(n.Plantilla).Where(datos.ContainsKey).Order(StringComparer.Ordinal).ToDictionary(k => k, k => datos[k]));

    /// <summary>RN-PT-81: que datos cambiaron desde que se escribio la seccion.</summary>
    public static IReadOnlyList<string> Cambios(PtNodo n, string foto, IReadOnlyDictionary<string, string> datos)
    {
        var antes = JsonSerializer.Deserialize<Dictionary<string, string>>(foto) ?? [];
        // El rotulo del vinculo cambio de redaccion; el dato es el mismo y no desactualiza lo ya aprobado.
        if (antes.TryGetValue("vinculados", out var tabla)) { antes["vinculados"] = tabla.Replace($"| {PtEncargoTextos.Vinculaciones[1]} |", $"| {Subordinacion} |", StringComparison.Ordinal); }
        return PtBiblioteca.DatosDe(n.Plantilla).Where(k => datos.ContainsKey(k) && antes.GetValueOrDefault(k) != datos[k]).Select(k =>
        {
            var (a, h) = (antes.GetValueOrDefault(k), datos[k]);
            return PtBiblioteca.Datos[k] + (a is { Length: > 0 and <= 60 } && h.Length is > 0 and <= 60 ? $": {a} -> {h}" : "");
        }).ToList();
    }

    /// <summary>RN-PT-85: insumos de una seccion.</summary>
    public static IReadOnlyList<PtInsumoDoc> Insumos(PtNodo n, PtDocContexto x) => n.Insumos.Select(k => Insumo(k, x)).ToList();

    private static PtInsumoDoc Insumo(string k, PtDocContexto x)
    {
        switch (k)
        {
            case "AM": return x.Ins.AmAprobada ? new(k, true, "C-AM aprobada") : new(k, false, "Falta C-AM: insumos del grupo sin aprobar");
            case "MTX": return x.E.MatrizConfirmadaEn is null ? new(k, false, "Matriz sin confirmar") : new(k, true, "Matriz confirmada");
            case "FC3":
                var sin = x.Analisis.Count(z => !z.EsPrestamo && z.Analisis?.MetodoEn is null);
                return new(k, sin == 0, sin == 0 ? "F-C3 guardado" : $"F-C3 sin guardar en {sin} tipo(s)");
            case "CMP":
                var mal = x.Analisis.Count(z => !z.R.Completo);
                return new(k, mal == 0, mal == 0 ? "An\u00e1lisis completos" : $"{mal} an\u00e1lisis sin completar");
            case "JNC":
                var falta = x.Jnc.Count(j => j.Faltas.Count > 0);
                return new(k, falta == 0, x.Jnc.Count == 0 ? "Sin no cooperantes" : falta == 0 ? "Soporte JNC completo" : $"Soporte JNC sin completar en {falta} vinculado(s) (RN-PT-74)");
            default:
                var f = x.Ins.De(Enum.Parse<PtForm>(k));
                return !f.Aplica ? new(k, true, $"{k} no aplica") : f.Estado != PtFormEstado.Aceptado ? new(k, false, $"{k} sin aceptar")
                    : x.Ins.ArrAprobada ? new(k, true, $"{k} aceptado") : new(k, false, $"{k} aceptado, falta C-ARR");
        }
    }

    // ============================================== Verificacion cruzada ==============================================

    /// <summary>RN-PT-88: codigos de pregunta y nombres de otros clientes que quedaron en el texto.</summary>
    public static IReadOnlyList<string> Residuos(string texto, IReadOnlyCollection<string> otros)
        => CodigoRx().Matches(texto).Select(m => $"C\u00f3digo de pregunta \"{m.Value}\"").Distinct()
            .Concat(otros.Where(o => Nombre(o).IsMatch(texto)).Select(o => $"Nombre de otro cliente: \"{o}\"")).ToList();

    private static readonly HashSet<string> Sociedad = ["s", "a", "sas", "sa", "ltda", "c", "i", "e", "u"];

    /// <summary>El nombre sin importar mayusculas, tildes ni puntuacion, con o sin su tipo de sociedad.</summary>
    internal static Regex Nombre(string nombre)
    {
        var xs = PtAnexoExcel.Plano(nombre).ToLowerInvariant().Split(' ', StringSplitOptions.RemoveEmptyEntries);
        var n = xs.Length;
        while (n > 2 && Sociedad.Contains(xs[n - 1])) { n--; }
        const string sep = @"[^\p{L}\p{N}]+";
        static string Letras(string w) => string.Join(@"\.?", w.Select(c => c switch { 'a' => "[a\u00e1]", 'e' => "[e\u00e9]", 'i' => "[i\u00ed]", 'o' => "[o\u00f3]", 'u' => "[u\u00fa\u00fc]", 'n' => "[n\u00f1]", _ => Regex.Escape(c.ToString()) }));
        var resto = n < xs.Length ? $"(?:{sep}{string.Join(sep, xs[n..].Select(Letras))}\\.?)?" : "";
        return new Regex($@"(?<![\p{{L}}\p{{N}}]){string.Join(sep, xs[..n].Select(Letras))}{resto}(?![\p{{L}}\p{{N}}])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
    }

    public static string SinResiduos(string texto, IReadOnlyCollection<string> otros)
    {
        texto = CodigoRx().Replace(CodigoEntreParentesisRx().Replace(texto, ""), "");
        foreach (var o in otros) { texto = Nombre(o).Replace(texto, "[[validacion: nombre retirado]]"); }
        return texto;
    }

    /// <summary>RN-PT-87: lo que lleva la declaracion y el texto del informe no dice.</summary>
    public static IReadOnlyList<string> Cotejo(IReadOnlyList<PtNodo> nodos, IReadOnlyDictionary<string, string> textos, PtDocContexto x)
    {
        var r = new List<string>();
        void Exigir(string numeral, string que, string valor, params string[] formas)
        {
            if (nodos.FirstOrDefault(n => n.Numerales.Contains(numeral)) is { } n && !formas.Any(f => Regex.IsMatch(textos.GetValueOrDefault(n.Codigo, ""), $@"(?<![\w.,]){Regex.Escape(f)}(?!\w|[.,]\d)"))) { r.Add($"{que}: la declaraci\u00f3n lleva {valor} y la secci\u00f3n {n.Codigo} no lo dice"); }
        }
        var ops = x.E.Operaciones.Where(o => !o.IsDeleted).ToList();
        Exigir("IL-3.1", "Total de operaciones", Pesos(ops.Sum(o => o.Monto)), ops.Sum(o => o.Monto).ToString("N0", Co));
        foreach (var z in x.Analisis)
        {
            var t = Titulo(x, z);
            if (Metodo(z) is var m && PtEncargoTextos.Metodos.TryGetValue(m, out var nombre)) { Exigir("IL-3.2", $"M\u00e9todo de {t}", m, m, nombre); }
            if (!z.EsPrestamo && z.Analisis?.Pli is string pli) { Exigir("IL-3.2", $"Indicador de {t}", pli, pli, PtEncargoTextos.Indicadores.GetValueOrDefault(pli, pli)); }
            if (z.R.Rango is { } g) { foreach (var (q, v) in new[] { ("Q1", g.Q1), ("Mediana", g.Mediana), ("Q3", g.Q3) }) { Exigir("IL-3.10", $"{q} de {t}", PtAnalisisReglas.N(v), PtAnalisisReglas.N(v)); } }
            if (z.R.Comparado is decimal c) { Exigir("IL-3.10", $"Resultado de {t}", PtAnalisisReglas.N(c), PtAnalisisReglas.N(c)); }
            if (z.R.Confirmado && !z.EsPrestamo && z.Analisis!.AjusteMonto is decimal a and > 0) { Exigir("IL-3.11", $"Ajuste de {t}", Pesos(a), a.ToString("N0", Co)); }
        }
        return r;
    }

    /// <summary>Con que texto se verifico el documento: si cambia, vuelve a verificarse.</summary>
    public static string Huella(IEnumerable<PtDocumentoSeccion> secciones)
        => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join('\u001e', secciones.OrderBy(s => PtBiblioteca.Orden(s.Codigo)).Select(s => $"{s.Codigo}\u001f{s.Estado}\u001f{s.Texto}\u001f{s.DatosJson}")))));
}
