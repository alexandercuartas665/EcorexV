using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Xml;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

public enum PtChequeoEstado { Cumple, Incumple, Revisar, NoAplica, NoEvaluada, Informativa }

/// <summary>Una regla del formato 1125 y como le fue. Solo Incumple impide generar el paquete.</summary>
public sealed record PtChequeoDto(string Codigo, string Texto, PtChequeoEstado Estado, string Detalle);

/// <summary>Un registro de la hoja 2, con las casillas por el nombre de su atributo en el XML. Lo que no aplica no esta.</summary>
public sealed record Pt1125Registro(int Fila, IReadOnlyDictionary<string, string> At)
{
    public string this[string atributo] => At.GetValueOrDefault(atributo, string.Empty);
    public decimal Monto => Pt1125.Numero(this["monto"]);
}

/// <summary>Casillas 27 a 33 de la hoja principal.</summary>
public sealed record Pt1125Totales(int Registros, decimal Ingresos, decimal Egresos, decimal Otras, decimal Informacion, decimal SaldoRecibidos, decimal SaldoOtorgados);

/// <summary>Encabezado del archivo.</summary>
public sealed record Pt1125Cabeza(int Concepto, int NumeroEnvio, DateTime Envio, int AnioGravable, bool TotalPorPais);

/// <summary>
/// Hoja 2 del Formulario 120 (formato 1125 version 13): registros, totales, reglas R1125 y XML segun el Anexo T6.3. Calculo puro.
/// Las casillas 71 a 86 salen del analisis economico de cada tipo que se documenta.
/// </summary>
public static class Pt1125
{
    public const int SerieSinId = 444444001, MaxRegistros = 5000, Formato = 1125, Version = 13;

    /// <summary>Atributos en el orden del anexo, con la casilla del formulario.</summary>
    public static readonly IReadOnlyList<(string Atributo, string Casilla)> Columnas =
    [
        ("tdoc", "54"), ("nid", "55"), ("apl1", "56"), ("apl2", "57"), ("nom1", "58"), ("nom2", "58"), ("raz", "59"), ("tipvinc", "60"), ("top", "61"), ("pais", "62"),
        ("ciudad", "63"), ("natdeope", "64"), ("monto", "65"), ("cosdedren", "66"), ("montoprin", "67"), ("saldoprin", "68"), ("met", "69"), ("indrent", "70"),
        ("spos", "71"), ("sneg", "72"), ("apos", "73"), ("aneg", "74"), ("vaco", "75"), ("globseg", "76"), ("tipajus", "77"), ("tiprang", "78"), ("liminp", "79"),
        ("med", "80"), ("limsup", "81"), ("liminn", "82"), ("medn", "83"), ("limsun", "84"), ("paranlz", "85"), ("ajuste", "86"), ("reest", "87"), ("accost", "88"),
    ];
    internal static readonly string[] Porcentajes = ["spos", "sneg", "apos", "aneg", "vaco", "liminp", "med", "limsup", "liminn", "medn", "limsun"];
    private static readonly string[] De78A84 = ["tiprang", "liminp", "med", "limsup", "liminn", "medn", "limsun"];
    internal static readonly string[] De67A86 = [.. Columnas.Where(c => int.Parse(c.Casilla, CultureInfo.InvariantCulture) is >= 67 and <= 86).Select(c => c.Atributo)];

    // ============================================== Paises ==============================================

    /// <summary>
    /// Codigos numericos ISO 3166 como valor inicial: la tabla "Codigo pais" de la DIAN no esta en las fuentes del modulo. Cada ano puede
    /// cambiar o agregar los suyos en sus parametros.
    /// </summary>
    public static readonly IReadOnlyDictionary<string, string> PaisesBase = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        ["Alemania"] = "276",
        ["Argentina"] = "032",
        ["Bahamas"] = "044",
        ["Brasil"] = "076",
        ["Canad\u00e1"] = "124",
        ["Chile"] = "152",
        ["China"] = "156",
        ["Colombia"] = "170",
        ["Colombia (zona franca)"] = "170",
        ["Costa Rica"] = "188",
        ["Ecuador"] = "218",
        ["Espa\u00f1a"] = "724",
        ["Estados Unidos"] = "840",
        ["Francia"] = "250",
        ["Hong Kong"] = "344",
        ["India"] = "356",
        ["Irlanda"] = "372",
        ["Italia"] = "380",
        ["Jap\u00f3n"] = "392",
        ["Luxemburgo"] = "442",
        ["Mauricio"] = "480",
        ["M\u00e9xico"] = "484",
        ["Pa\u00edses Bajos"] = "528",
        ["Panam\u00e1"] = "591",
        ["Per\u00fa"] = "604",
        ["Portugal"] = "620",
        ["Qatar"] = "634",
        ["Reino Unido"] = "826",
        ["Singapur"] = "702",
        ["Suecia"] = "752",
        ["Suiza"] = "756",
        ["Uruguay"] = "858",
    };

    /// <summary>Lee "Pais=123" separados por punto y coma o por linea. Vacio: sin cambios sobre los iniciales.</summary>
    public static (string? Error, string? Normal) NormalizarPaises(string? texto)
    {
        var r = new SortedDictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var p in (texto ?? string.Empty).Split([';', '\n', '\r'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
        {
            var i = p.LastIndexOf('=');
            var (pais, cod) = i < 0 ? (p, string.Empty) : (p[..i].Trim(), p[(i + 1)..].Trim());
            if (pais.Length is 0 or > 120 || cod.Length is 0 or > 3 || !cod.All(char.IsAsciiDigit) || cod.All(c => c == '0')) { return ($"\"{(p.Length > 40 ? p[..40] : p)}\" no se entiende: escriba Pa\u00eds=c\u00f3digo, por ejemplo Panam\u00e1=591", null); }
            r[pais] = cod.PadLeft(3, '0');
        }
        var t = string.Join("; ", r.Where(x => PaisesBase.GetValueOrDefault(x.Key) != x.Value).Select(x => $"{x.Key}={x.Value}"));
        return t.Length > 4000 ? ("La lista de c\u00f3digos es demasiado larga", null) : (null, t.Length == 0 ? null : t);
    }

    public static IReadOnlyDictionary<string, string> Paises(string? propios)
    {
        if (string.IsNullOrEmpty(propios)) { return PaisesBase; }
        var r = new Dictionary<string, string>(PaisesBase, StringComparer.OrdinalIgnoreCase);
        foreach (var p in propios.Split("; ")) { var i = p.LastIndexOf('='); if (i > 0) { r[p[..i]] = p[(i + 1)..]; } }
        return r;
    }

    // ============================================== Registros ==============================================

    /// <summary>Quien no tiene identificacion fiscal lleva la serie 444444001, seguida y sin huecos. Se llama al cambiar los vinculados.</summary>
    public static void Numerar(PtEncargo e)
    {
        var n = SerieSinId;
        foreach (var v in e.Vinculados.Where(v => !v.IsDeleted).OrderBy(v => v.Orden).ThenBy(v => v.Id)) { v.SinIdNumero = DeclaradoSinId(v) ? n++ : null; }
    }

    public static bool DeclaradoSinId(PtEncargoVinculado v) => v is { SinIdMotivo: not null, TaxId: null, TipoVinculacion: not 6 };

    /// <summary>Casillas 54 y 55; null si al vinculado le falta la identificacion.</summary>
    public static (string Tdoc, string Nid)? Documento(PtEncargoVinculado? v)
    {
        if (v is null) { return null; }
        if (DeclaradoSinId(v)) { return ("43", (v.SinIdNumero ?? SerieSinId).ToString(CultureInfo.InvariantCulture)); }
        if (v.TipoVinculacion == 6) { var nit = string.Concat((v.TaxId ?? string.Empty).Split('-')[0].Where(char.IsAsciiDigit)); return nit.Length == 0 ? null : ("31", nit); }
        return PtEncargosService.ClaveTaxId(v.TaxId) is string k ? ("42", k) : null;
    }

    public static bool NitCompleto(PtEncargoVinculado v) => v.Pais.StartsWith("Colombia", StringComparison.OrdinalIgnoreCase) && Documento(v) is ("31", { Length: 9 or 10 });

    private static IReadOnlyList<PtEncargoOperacion> Operaciones(PtEncargo e) => e.Operaciones.Where(o => !o.IsDeleted).OrderBy(o => o.Orden).ThenBy(o => o.Id).ToList();

    /// <summary>Un registro por fila de la matriz. <paramref name="cas87"/> es la respuesta del F1 o, si no hay, la de la firma.</summary>
    public static IReadOnlyList<Pt1125Registro> Registros(PtEncargo e, bool? cas87, IReadOnlyDictionary<string, string> paises,
        IReadOnlyList<PtAnalizado>? analisis = null, PtOpcionesAnalisis? opciones = null)
    {
        opciones ??= new PtOpcionesAnalisis();
        var vs = e.Vinculados.Where(v => !v.IsDeleted).ToDictionary(v => v.Id);
        var documenta = e.TiposDocumentados.Split(',', StringSplitOptions.RemoveEmptyEntries);
        return Operaciones(e).Select((o, i) =>
        {
            var v = vs.GetValueOrDefault(o.VinculadoId);
            var t = PtSujecion.Tipo(o.Tipo)!;
            var a = new Dictionary<string, string>();
            void P(string k, string? x) { if (!string.IsNullOrEmpty(x)) { a[k] = x; } }
            if (Documento(v) is var (tdoc, nid)) { P("tdoc", tdoc); P("nid", nid); }
            if (v?.Persona == PtPersona.Natural) { P("apl1", v.PrimerApellido); P("apl2", v.SegundoApellido); P("nom1", v.PrimerNombre); P("nom2", v.OtrosNombres); }
            else { P("raz", v?.Nombre); }
            P("tipvinc", v?.TipoVinculacion.ToString(CultureInfo.InvariantCulture));
            P("top", o.Tipo);
            P("pais", v is null ? null : paises.GetValueOrDefault(v.Pais));
            P("ciudad", Ciudad(v?.Ciudad));
            P("monto", Entero(o.Monto));
            var sigue = true;
            if (t.Naturaleza == PtNaturaleza.NoReflejada) { P("natdeope", o.Naturaleza?.ToString(CultureInfo.InvariantCulture)); sigue = false; }
            if (t.Naturaleza == PtNaturaleza.Egreso) { P("cosdedren", SiNo(o.Deducible)); sigue = o.Deducible != false; }
            if (sigue)
            {
                if (t.EsPrestamo)
                {
                    P("montoprin", o.Principal is decimal p ? Entero(p) : null);
                    P("saldoprin", o.Saldo is decimal s ? Entero(s) : null);
                    // La tasa pactada va como precio sin ajustar y, sin ajustes de comparabilidad, se repite como ajustado.
                    if (o.Tasa is decimal tasa) { P("spos", Tres(tasa)); P("apos", Tres(tasa)); }
                }
                if (opciones.MetodoBajoTope || documenta.Contains(o.Tipo))
                {
                    P("met", o.Metodo);
                    if (o.Metodo != "PC") { P("indrent", o.Pli); }
                }
                if (analisis?.FirstOrDefault(z => z.Operaciones.Any(x => x.Id == o.Id)) is { } z) { PtAnalisisReglas.Casillas(z, o, opciones.AjusteRepartido, opciones.RangoPrestamos, P); }
            }
            P("reest", SiNo(cas87));
            P("accost", SiNo(e.CostosCompartidos));
            return new Pt1125Registro(i + 2, a);
        }).ToList();
    }

    /// <summary>El instructivo pide la ciudad en mayuscula y sin simbolos.</summary>
    internal static string? Ciudad(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) { return null; }
        var plano = s.Normalize(NormalizationForm.FormD).Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark).Select(c => char.IsLetterOrDigit(c) ? char.ToUpperInvariant(c) : ' ');
        var t = string.Join(' ', string.Concat(plano).Split(' ', StringSplitOptions.RemoveEmptyEntries));
        return t.Length == 0 ? null : t.Length > 40 ? t[..40].TrimEnd() : t;
    }

    private static string Entero(decimal n) => Math.Round(n, 0, MidpointRounding.AwayFromZero).ToString("0", CultureInfo.InvariantCulture);
    private static string Tres(decimal n) => Math.Abs(n).ToString("0.000", CultureInfo.InvariantCulture);
    private static string? SiNo(bool? b) => b is bool x ? x ? "SI" : "NO" : null;
    internal static decimal Numero(string s) => decimal.TryParse(s, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out var n) ? n : 0;

    public static Pt1125Totales Totales(IReadOnlyList<Pt1125Registro> rs)
    {
        decimal De(PtNaturaleza n) => rs.Where(r => PtSujecion.Tipo(r["top"])?.Naturaleza == n).Sum(r => r.Monto);
        decimal Saldo(string tipo) => rs.Where(r => r["top"] == tipo).Sum(r => Numero(r["saldoprin"]));
        return new Pt1125Totales(rs.Count, De(PtNaturaleza.Ingreso), De(PtNaturaleza.Egreso), De(PtNaturaleza.Aporte), De(PtNaturaleza.NoReflejada), Saldo("42"), Saldo("13"));
    }

    /// <summary>Tipos que se documentan y cuyo analisis no esta completo: mientras falten, el XML es un borrador. Un tipo sin nada deducible no lleva casillas del analisis.</summary>
    public static IReadOnlyList<string> SinAnalisis(IReadOnlyList<PtAnalizado> analisis)
        => analisis.Where(z => !z.R.Completo && z.Operaciones.Any(o => o.Deducible != false)).Select(z => z.Tipo).Distinct().ToList();

    public static string Json(IReadOnlyList<Pt1125Registro> rs) => JsonSerializer.Serialize(rs.Select(r => new { fila = r.Fila, at = Columnas.Where(c => r.At.ContainsKey(c.Atributo)).ToDictionary(c => c.Atributo, c => r[c.Atributo]) }));

    /// <summary>Los registros que guardo un paquete.</summary>
    public static IReadOnlyList<Pt1125Registro> Leer(string tablaJson)
    {
        using var doc = JsonDocument.Parse(tablaJson);
        return doc.RootElement.EnumerateArray().Select(r => new Pt1125Registro(r.GetProperty("fila").GetInt32(), r.GetProperty("at").EnumerateObject().ToDictionary(x => x.Name, x => x.Value.GetString() ?? ""))).ToList();
    }

    /// <summary>Lo que dice una casilla; la 58 lleva dos datos. Null si la casilla no es del registro.</summary>
    public static string? Valor(Pt1125Registro r, int casilla)
        => Columnas.Where(c => c.Casilla == casilla.ToString(CultureInfo.InvariantCulture)).Select(c => r[c.Atributo]).ToList() is { Count: > 0 } v ? string.Join(' ', v).Trim() : null;

    /// <summary>En que se apartan los registros de hoy de los que guardo un paquete.</summary>
    public static IReadOnlyList<string> Diferencias(string tablaJson, IReadOnlyList<Pt1125Registro> hoy)
    {
        var antes = Leer(tablaJson);
        if (antes.Count != hoy.Count) { return [$"el paquete tiene {antes.Count} registro(s) y la matriz, {hoy.Count}"]; }
        static string V(string s) => s.Length == 0 ? "sin dato" : s;
        return antes.Zip(hoy).SelectMany(x => Columnas.Where(c => x.First[c.Atributo] != x.Second[c.Atributo])
            .Select(c => $"fila {x.Second.Fila}, casilla {c.Casilla}: el paquete dice {V(x.First[c.Atributo])} y hoy es {V(x.Second[c.Atributo])}")).ToList();
    }

    /// <summary>Identifica los datos con que se genera: si cambia, el paquete ya no corresponde a la matriz.</summary>
    public static string Huella(IReadOnlyList<Pt1125Registro> rs) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(Json(rs))));

    // ============================================== Reglas sobre la matriz ==============================================

    /// <summary>Lista de chequeo RN-PT-50 sobre lo capturado. Una regla que no se puede probar lo dice.</summary>
    public static IReadOnlyList<PtChequeoDto> Chequear(PtEncargo e, IReadOnlyList<Pt1125Registro> rs, IReadOnlyList<PtMatAlerta> alertas, IReadOnlyDictionary<string, string> paises, IReadOnlyList<PtAnalizado>? analisis = null)
    {
        var r = new List<PtChequeoDto>();
        var ops = Operaciones(e);
        var usados = e.Vinculados.Where(v => !v.IsDeleted && ops.Any(o => o.VinculadoId == v.Id)).OrderBy(v => v.Orden).ToList();
        PtNaturaleza N(PtEncargoOperacion o) => PtSujecion.Tipo(o.Tipo)!.Naturaleza;
        string Celdas(string cod, bool? alta = null) => string.Join(", ", alertas.Where(a => a.Codigo == cod && (alta is null || a.Alta == alta)).Select(a => a.Celda));
        void Add(string cod, string texto, PtChequeoEstado st, string detalle) => r.Add(new PtChequeoDto(cod, texto, st, detalle));
        void Regla(string cod, string texto, int cuantos, string ninguno, string bien)
        {
            var mal = Celdas(cod, true);
            var ojo = Celdas(cod, false);
            Add(cod, texto, mal.Length > 0 ? PtChequeoEstado.Incumple : ojo.Length > 0 ? PtChequeoEstado.Revisar : cuantos == 0 ? PtChequeoEstado.NoAplica : PtChequeoEstado.Cumple,
                mal.Length > 0 ? $"Corrija: {mal}" : ojo.Length > 0 ? $"Revise: {ojo}" : cuantos == 0 ? ninguno : bien);
        }

        Add("Matriz", $"La matriz tiene operaciones, sin pasar de 5.000 registros", ops.Count is > 0 and <= MaxRegistros ? PtChequeoEstado.Cumple : PtChequeoEstado.Incumple, $"{ops.Count} registro(s)");
        var montos = Celdas("V1", true);
        Add("V1", "Todas las operaciones con monto mayor que cero", montos.Length > 0 ? PtChequeoEstado.Incumple : PtChequeoEstado.Cumple, montos.Length > 0 ? $"Corrija: {montos}" : "Sin montos en cero");

        var faltas = usados.Select(v => (v.Nombre, Falta: FaltaEstructura(v, paises))).Where(x => x.Falta.Count > 0).Select(x => $"{x.Nombre}: {string.Join(", ", x.Falta)}").ToList();
        Add("RN-PT-31", "Datos del vinculado que el anexo exige: nombre, pa\u00eds con c\u00f3digo y ciudad", faltas.Count > 0 ? PtChequeoEstado.Incumple : PtChequeoEstado.Cumple, faltas.Count > 0 ? string.Join("; ", faltas) : $"{usados.Count} vinculado(s) completos");

        var info = ops.Count(o => N(o) == PtNaturaleza.NoReflejada);
        Regla("R1125-01", "Tipos 61 a 63 con naturaleza (casilla 64) y sin casillas 66 a 86", info, "No hay tipos 61 a 63", $"{info} registro(s) con naturaleza");
        Regla("R1125-02", "La naturaleza solo va en los tipos 61 a 63", 1, "", "Ning\u00fan otro tipo la trae");
        var egresos = ops.Where(o => N(o) == PtNaturaleza.Egreso).ToList();
        var no = egresos.Count(o => o.Deducible == false);
        Regla("R1125-03", "Egresos (30 a 58) con costo o deducci\u00f3n solicitado en renta: s\u00ed o no (casilla 66)", egresos.Count, "Sin egresos", $"{egresos.Count - no} con s\u00ed y {no} con no");
        Regla("R1125-04", "Egreso no deducible sin m\u00e9todo ni indicador", no, "No hay egresos no deducibles", $"{no} egreso(s) sin m\u00e9todo ni indicador");
        var prestamos = ops.Count(o => PtSujecion.Tipo(o.Tipo)!.EsPrestamo);
        Regla("R1125-05", "Pr\u00e9stamos (13 y 42) con principal, saldo y tasa; el monto es el inter\u00e9s", prestamos, "Sin pr\u00e9stamos", $"{prestamos} pr\u00e9stamo(s) completos");
        Regla("R1125-06", "Con PC el indicador va vac\u00edo (RN-PT-64)", ops.Count(o => o.Metodo == "PC"), "Ninguna operaci\u00f3n con PC", "PC sin indicador");
        Regla("R1125-07", "Con PR, CA o TU el indicador es obligatorio (RN-PT-64)", ops.Count(o => o.Metodo is "PR" or "CA" or "TU"), "Ninguna operaci\u00f3n con PR, CA o TU", "Todas con indicador");
        var zs = analisis ?? [];
        string Filas(IEnumerable<Pt1125Registro> xs) => string.Join(", ", xs.Select(x => $"fila {x.Fila}"));
        var con = rs.Where(x => x["spos"].Length + x["sneg"].Length > 0).ToList();
        var desigual = con.Where(x => x["tipajus"].Length == 0 && (x["spos"], x["sneg"]) != (x["apos"], x["aneg"])).ToList();
        Add("R1125-08", "Sin ajustes de comparabilidad, casillas 73 y 74 iguales a 71 y 72", desigual.Count > 0 ? PtChequeoEstado.Incumple : con.Count == 0 ? PtChequeoEstado.NoAplica : PtChequeoEstado.Cumple,
            desigual.Count > 0 ? $"Corrija: {Filas(desigual)}" : con.Count == 0 ? "Ning\u00fan registro lleva a\u00fan las casillas 71 a 74" : $"{con.Count} registro(s) con precio o margen");
        var (uno, rango) = (rs.Where(x => x["vaco"].Length > 0).ToList(), rs.Count(x => x["tiprang"].Length > 0));
        var ambos = uno.Where(x => De78A84.Any(k => x[k].Length > 0)).ToList();
        Add("R1125-09", "El valor del comparable (75) excluye el rango (78 a 84)", ambos.Count > 0 ? PtChequeoEstado.Incumple : uno.Count + rango == 0 ? PtChequeoEstado.NoAplica : PtChequeoEstado.Cumple,
            ambos.Count > 0 ? $"Corrija: {Filas(ambos)}" : uno.Count + rango == 0 ? "Ning\u00fan registro lleva a\u00fan comparable ni rango" : $"{rango} registro(s) con rango y {uno.Count} con comparable \u00fanico");
        var fuera = zs.Where(z => !z.EsPrestamo && z.R.Dentro == false && z.Operaciones.Any(o => o.Deducible != false)).ToList();
        var sin = fuera.Where(z => !z.R.Confirmado).ToList();
        Add("R1125-10", "Resultado fuera del rango con su ajuste confirmado (casilla 86)", sin.Count > 0 ? PtChequeoEstado.Incumple : fuera.Count == 0 ? PtChequeoEstado.NoAplica : PtChequeoEstado.Cumple,
            sin.Count > 0 ? string.Join("; ", sin.Select(z => $"tipo {z.Tipo}: {PtAnalisisReglas.N(z.R.Comparado!.Value)} fuera de {z.R.Rango?.Texto ?? PtAnalisisReglas.N(z.R.Unico!.Value)}, falta que una persona confirme el ajuste{(z.R.Estado == PtAnalisisEstado.Desactualizado ? " otra vez: cambiaron las cifras" : "")}"))
                : fuera.Count == 0 ? "Ning\u00fan resultado fuera del rango" : string.Join("; ", fuera.Select(z => $"tipo {z.Tipo}: {PtEncargosService.Pesos(z.Analisis!.AjusteMonto ?? 0)}")));
        var incompletos = zs.Where(z => !z.R.Completo).ToList();
        Add("V-ANA", "An\u00e1lisis econ\u00f3mico completo en cada tipo que se documenta", incompletos.Count > 0 ? PtChequeoEstado.Revisar : zs.Count == 0 ? PtChequeoEstado.NoAplica : PtChequeoEstado.Cumple,
            incompletos.Count > 0 ? string.Join("; ", incompletos.Select(z => $"tipo {z.Tipo}: {z.R.Faltas.FirstOrDefault() ?? "falta confirmar el resultado"}")) : zs.Count == 0 ? "Ning\u00fan tipo supera el tope" : $"{zs.Count} an\u00e1lisis completos");

        var exterior = usados.Where(v => v.TipoVinculacion != 6).ToList();
        var sinId = exterior.Where(v => Documento(v) is null).ToList();
        var con43 = exterior.Where(DeclaradoSinId).ToList();
        Add("R1125-11", "Con identificaci\u00f3n fiscal, documento 42; sin ella, documento 43 con la serie 444444001",
            sinId.Count > 0 ? PtChequeoEstado.Incumple : exterior.Count == 0 ? PtChequeoEstado.NoAplica : PtChequeoEstado.Cumple,
            sinId.Count > 0 ? $"Sin Tax ID y sin declarar que no lo tiene: {string.Join(", ", sinId.Select(v => v.Nombre))}" : exterior.Count == 0 ? "Sin vinculados del exterior"
                : $"{exterior.Count - con43.Count} con documento 42" + string.Concat(con43.Select(v => $"; {v.Nombre} con 43 y el n\u00famero {v.SinIdNumero}")));
        var zf = usados.Where(v => v.TipoVinculacion == 6).ToList();
        var zfMal = zf.Where(v => !NitCompleto(v)).ToList();
        Add("R1125-12", "Vinculado de zona franca (vinculaci\u00f3n 6) con NIT (documento 31) y pa\u00eds Colombia",
            zfMal.Count > 0 ? PtChequeoEstado.Incumple : zf.Count == 0 ? PtChequeoEstado.NoAplica : PtChequeoEstado.Cumple,
            zfMal.Count > 0 ? string.Join("; ", zfMal.Select(v => $"{v.Nombre} en {v.Pais} con {v.TaxId ?? "sin NIT"}")) : zf.Count == 0 ? "Sin vinculados de zona franca" : $"{zf.Count} vinculado(s) con NIT");
        var documenta = e.TiposDocumentados.Split(',', StringSplitOptions.RemoveEmptyEntries);
        var bajo = ops.Select(o => o.Tipo).Distinct().Except(documenta).ToList();
        var conMetodo = rs.Any(x => bajo.Contains(x["top"]) && x["met"].Length > 0);
        Add("R1125-13", "Tipos bajo el tope: casillas 69 a 86 no obligatorias", PtChequeoEstado.Informativa, $"{bajo.Count} tipo(s) se declaran sin an\u00e1lisis{(bajo.Count == 0 ? "" : conMetodo ? ", con m\u00e9todo e indicador (69 y 70)" : ", sin m\u00e9todo ni indicador (69 y 70)")}");
        Add("R1125-14", "Totales de las casillas 27 a 33 iguales a las sumas de la hoja 2", PtChequeoEstado.Informativa, "Se suman de los mismos registros");
        Add("R1125-15", "Cotejo del informe local con la declaraci\u00f3n", PtChequeoEstado.NoEvaluada, "Se prueba cuando el informe local est\u00e9 redactado");
        var pendientes = new[] { rs.Any(x => x["reest"].Length == 0) ? "87 (reestructuraci\u00f3n)" : null, rs.Any(x => x["accost"].Length == 0) ? "88 (acuerdo de costos compartidos)" : null }.OfType<string>().ToList();
        Add("R1125-87/88", "Reestructuraci\u00f3n y acuerdo de costos compartidos respondidos", pendientes.Count > 0 ? PtChequeoEstado.Incumple : PtChequeoEstado.Cumple, pendientes.Count > 0 ? $"Falta responder la casilla {string.Join(" y la ", pendientes)}" : "Van en cada registro");
        return r;
    }

    private static List<string> FaltaEstructura(PtEncargoVinculado v, IReadOnlyDictionary<string, string> paises)
    {
        var f = new List<string>();
        if (v.Persona == PtPersona.Natural && (string.IsNullOrWhiteSpace(v.PrimerApellido) || string.IsNullOrWhiteSpace(v.PrimerNombre))) { f.Add("falta el primer apellido o el primer nombre"); }
        if (Ciudad(v.Ciudad) is null) { f.Add("falta la ciudad"); }
        if (!paises.ContainsKey(v.Pais)) { f.Add($"{v.Pais} no tiene c\u00f3digo de pa\u00eds en los par\u00e1metros del a\u00f1o"); }
        if (Documento(v) is ({ }, { Length: > 20 })) { f.Add("la identificaci\u00f3n pasa de 20 caracteres"); }
        return f;
    }

    // ============================================== XML ==============================================

    public static string Nombre(Pt1125Cabeza c) => $"Dmuisca_{c.Concepto:00}{Formato:00000}{Version:00}{c.Envio.Year:0000}{c.NumeroEnvio:00000000}.xml";

    /// <summary>El anexo describe el valor total como la suma de la casilla "pais"; lo usual es sumar los montos. Decide el parametro del ano.</summary>
    internal static decimal ValorTotal(IEnumerable<string> montos, IEnumerable<string> paises, bool porPais) => (porPais ? paises : montos).Sum(Numero);

    public static byte[] Xml(Pt1125Cabeza c, IReadOnlyList<Pt1125Registro> rs)
    {
        using var s = new MemoryStream();
        using (var w = XmlWriter.Create(s, new XmlWriterSettings { Encoding = Encoding.Latin1, Indent = true }))
        {
            w.WriteStartDocument();
            w.WriteStartElement("mas");
            w.WriteAttributeString("xmlns", "xsi", null, "http://www.w3.org/2001/XMLSchema-instance");
            w.WriteStartElement("Cab");
            void E(string k, IFormattable x) => w.WriteElementString(k, x.ToString(null, CultureInfo.InvariantCulture));
            E("Ano", c.Envio.Year);
            E("CodCpt", c.Concepto);
            E("Formato", Formato);
            E("Version", Version);
            E("NumEnvio", c.NumeroEnvio);
            w.WriteElementString("FecEnvio", c.Envio.ToString("yyyy-MM-dd'T'HH:mm:ss", CultureInfo.InvariantCulture));
            w.WriteElementString("FecInicial", $"{c.AnioGravable}-01-01");
            w.WriteElementString("FecFinal", $"{c.AnioGravable}-12-31");
            w.WriteElementString("ValorTotal", ValorTotal(rs.Select(r => r["monto"]), rs.Select(r => r["pais"]), c.TotalPorPais).ToString("0", CultureInfo.InvariantCulture));
            E("CantReg", rs.Count);
            w.WriteEndElement();
            foreach (var r in rs)
            {
                w.WriteStartElement("item");
                foreach (var (k, _) in Columnas) { if (r.At.TryGetValue(k, out var x)) { w.WriteAttributeString(k, x); } }
                w.WriteEndElement();
            }
            w.WriteEndElement();
        }
        return s.ToArray();
    }
}
