using System.Globalization;
using System.Text.RegularExpressions;

namespace Ecorex.Application.Pronosticos;

public enum CampoTipo { Texto, Numero, Fecha, SiNo, Lista, Calculado }

public enum CampoFormato { Numero, Pesos, Porcentaje }

/// <summary>Columna que agrega el usuario a la tabla: un dato que escribe o un calculo con las otras columnas.</summary>
public sealed class PronosticoCampo
{
    public string Clave { get; set; } = "";
    public string Nombre { get; set; } = "";
    public CampoTipo Tipo { get; set; } = CampoTipo.Calculado;
    public List<string> Opciones { get; set; } = [];
    public string Formula { get; set; } = "";
    /// <summary>Se armo con listas en vez de escribir la formula: la formula sale de <see cref="Casos"/>.</summary>
    public bool PorCondiciones { get; set; }
    public List<CampoCaso> Casos { get; set; } = [];
    /// <summary>Que mostrar cuando ningun caso se cumple.</summary>
    public CampoSalida Sino { get; set; } = new();
    public CampoFormato Formato { get; set; }
    public int Decimales { get; set; }
    /// <summary>Se suma al pie y en los grupos. Un porcentaje o un promedio no se suma.</summary>
    public bool Suma { get; set; } = true;
    public string Descripcion { get; set; } = "";
}

/// <summary>Lo que se muestra: un texto, un numero o "=" y un calculo, con su color.</summary>
public class CampoSalida
{
    public string Mostrar { get; set; } = "";
    public string Color { get; set; } = "";
}

public sealed class CampoCaso : CampoSalida
{
    /// <summary>Basta con que se cumpla una (O). Si no, deben cumplirse todas (Y).</summary>
    public bool Alguna { get; set; }
    public List<CampoCondicion> Condiciones { get; set; } = [];
}

public sealed class CampoCondicion
{
    public string Campo { get; set; } = "";
    public string Operador { get; set; } = ">";
    public string Valor { get; set; } = "";
    /// <summary>Contra otro campo, contra hoy ("@hoy") o contra <see cref="Valor"/> (vacio).</summary>
    public string Contra { get; set; } = "";
}

/// <summary>Columna del sistema que se puede usar en las formulas.</summary>
public sealed record CampoBase(string Clave, string Nombre, FormulaTipo Tipo);

/// <summary>Revisa y calcula los campos que agrega el usuario. Funciones puras.</summary>
public static partial class PronosticoCampos
{
    public const int Maximo = 40;

    public static readonly IReadOnlyDictionary<FormulaTipo, IReadOnlyList<(string Id, string Nombre)>> Operadores = new Dictionary<FormulaTipo, IReadOnlyList<(string, string)>>
    {
        [FormulaTipo.Numero] = [(">", "es mayor que"), (">=", "es mayor o igual a"), ("<", "es menor que"), ("<=", "es menor o igual a"), ("=", "es igual a"), ("<>", "es distinto de"), ("vacio", "est\u00e1 vac\u00edo")],
        [FormulaTipo.Texto] = [("=", "es"), ("<>", "no es"), ("contiene", "contiene"), ("vacio", "est\u00e1 vac\u00edo"), ("nvacio", "tiene dato")],
        [FormulaTipo.Fecha] = [("<", "es antes de"), (">", "es despu\u00e9s de"), ("=", "es"), ("vacio", "est\u00e1 vac\u00eda"), ("nvacio", "tiene dato")],
        [FormulaTipo.Condicion] = [("si", "es s\u00ed"), ("no", "es no")]
    };

    /// <summary>Colores que puede llevar un resultado.</summary>
    public static readonly IReadOnlyList<(string Id, string Nombre)> Colores = [("", "Sin color"), ("rose", "Rojo"), ("amber", "Amarillo"), ("green", "Verde"), ("blue", "Azul"), ("violet", "Morado"), ("slate", "Gris")];

    public static bool SinValor(string operador) => operador is "vacio" or "nvacio" or "si" or "no";

    /// <summary>Clave para usar en las formulas, sin repetir: "Que hacer" queda como que_hacer.</summary>
    public static string ClaveNueva(string nombre, IEnumerable<string> usadas)
    {
        var b = NoLetras().Replace(PronosticoFormula.Llano(nombre).ToLowerInvariant(), "_").Trim('_');
        if (b.Length == 0) { b = "campo"; }
        if (b.Length > 60) { b = b[..60].Trim('_'); }
        var todas = usadas.ToHashSet();
        var k = b;
        for (var i = 2; todas.Contains(k); i++) { k = $"{b}_{i}"; }
        return k;
    }

    [GeneratedRegex("[^a-z0-9]+")]
    private static partial Regex NoLetras();

    // ---- Tipos ----

    /// <summary>El tipo de un campo, o null si no existe.</summary>
    public static FormulaTipo? TipoDe(string clave, IReadOnlyList<CampoBase> sistema, IReadOnlyList<PronosticoCampo> campos, string? pila = null)
    {
        if (sistema.FirstOrDefault(c => c.Clave == clave) is { } b) { return b.Tipo; }
        if (campos.FirstOrDefault(c => c.Clave == clave) is not { } o) { return null; }
        return o.Tipo switch
        {
            CampoTipo.Numero => FormulaTipo.Numero,
            CampoTipo.Fecha => FormulaTipo.Fecha,
            CampoTipo.SiNo => FormulaTipo.Condicion,
            CampoTipo.Calculado => pila is not null && pila.Contains($"|{clave}|", StringComparison.Ordinal) ? FormulaTipo.Numero : TipoCalculado(o, sistema, campos, $"{pila}|{clave}|"),
            _ => FormulaTipo.Texto
        };
    }

    private static FormulaTipo TipoCalculado(PronosticoCampo c, IReadOnlyList<CampoBase> sistema, IReadOnlyList<PronosticoCampo> campos, string pila)
        => PronosticoFormula.Leer(c.Formula).Nodo is { } n && PronosticoFormula.Tipo(n, k => TipoDe(k, sistema, campos, pila) ?? FormulaTipo.Numero).Tipo is { } t ? t : FormulaTipo.Numero;

    // ---- Revisar ----

    /// <summary>Que le falta a un campo, en palabras simples. Null si esta bien.</summary>
    public static string? Revisar(PronosticoCampo c, IReadOnlyList<CampoBase> sistema, IReadOnlyList<PronosticoCampo> campos)
    {
        if (string.IsNullOrWhiteSpace(c.Nombre)) { return "Ponle un nombre al campo."; }
        if (c.Nombre.Length > 80) { return "El nombre es muy largo."; }
        if (c.Tipo == CampoTipo.Lista && c.Opciones.Count == 0) { return "Escribe las opciones de la lista."; }
        if (c.Tipo != CampoTipo.Calculado) { return null; }

        if (c.PorCondiciones)
        {
            if (c.Casos.Count == 0) { return "Agrega al menos un caso."; }
            for (var i = 0; i < c.Casos.Count; i++)
            {
                var q = c.Casos[i];
                var donde = c.Casos.Count > 1 ? $" en el caso {i + 1}" : "";
                if (q.Condiciones.Count == 0 || q.Condiciones.Any(z => !SinValor(z.Operador) && z.Contra.Length == 0 && string.IsNullOrWhiteSpace(z.Valor))) { return $"Falta el valor para comparar{donde}."; }
                if (string.IsNullOrWhiteSpace(q.Mostrar)) { return $"Falta decir qu\u00e9 mostrar{donde}."; }
            }
            if (string.IsNullOrWhiteSpace(c.Sino.Mostrar)) { return "Falta decir qu\u00e9 mostrar en los dem\u00e1s casos."; }
        }

        var l = PronosticoFormula.Leer(c.Formula);
        if (l.Nodo is null) { return l.Error; }
        if (l.Campos.FirstOrDefault(k => TipoDe(k, sistema, campos, "|" + c.Clave + "|") is null) is { } falta) { return $"No existe el campo {{{falta}}}."; }
        if (SeUsa(c.Clave, l.Campos, campos, [])) { return "Este c\u00e1lculo termina us\u00e1ndose a s\u00ed mismo."; }
        return PronosticoFormula.Tipo(l.Nodo, k => TipoDe(k, sistema, campos, "|" + c.Clave + "|") ?? FormulaTipo.Numero).Error;
    }

    private static bool SeUsa(string clave, IReadOnlyList<string> refs, IReadOnlyList<PronosticoCampo> campos, HashSet<string> vistos)
    {
        foreach (var k in refs)
        {
            if (k == clave) { return true; }
            if (vistos.Add(k) && campos.FirstOrDefault(c => c.Clave == k && c.Tipo == CampoTipo.Calculado) is { } o && SeUsa(clave, PronosticoFormula.Leer(o.Formula).Campos, campos, vistos)) { return true; }
        }
        return false;
    }

    // ---- Condiciones armadas con listas ----

    /// <summary>La formula que sale de los casos armados con listas.</summary>
    public static string ArmarFormula(PronosticoCampo c, IReadOnlyList<CampoBase> sistema, IReadOnlyList<PronosticoCampo> campos)
    {
        List<string> p = [];
        foreach (var q in c.Casos)
        {
            p.Add(string.Join(q.Alguna ? " O " : " Y ", q.Condiciones.Select(z => Texto(z, TipoDe(z.Campo, sistema, campos) ?? FormulaTipo.Numero))));
            p.Add(Salida(q.Mostrar));
        }
        p.Add(Salida(c.Sino.Mostrar));
        return $"{(c.Casos.Count > 1 ? "SEGUN" : "SI")}({string.Join(", ", p)})";
    }

    private static string Texto(CampoCondicion z, FormulaTipo t)
    {
        var c = "{" + z.Campo + "}";
        var v = z.Contra == "@hoy" ? "HOY()" : z.Contra.Length > 0 ? "{" + z.Contra + "}" : t switch
        {
            FormulaTipo.Numero => PronosticoFormula.Numero(z.Valor).ToString("0.##########", CultureInfo.InvariantCulture),
            FormulaTipo.Fecha => $"FECHA(\"{Limpio(z.Valor)}\")",
            _ => $"\"{Limpio(z.Valor)}\""
        };
        return z.Operador switch
        {
            "si" => c,
            "no" => $"NO({c})",
            "vacio" => $"VACIO({c})",
            "nvacio" => $"NO(VACIO({c}))",
            "contiene" => $"CONTIENE({c}, {v})",
            _ => $"{c} {z.Operador} {v}"
        };
    }

    private static string Salida(string r)
    {
        r = r.Trim();
        return r.StartsWith('=') ? r[1..].Trim() : Numero().IsMatch(r) ? r.Replace(',', '.') : $"\"{Limpio(r)}\"";
    }

    [GeneratedRegex(@"^-?\d+([.,]\d+)?$")]
    private static partial Regex Numero();

    private static string Limpio(string s) => s.Replace("\"", "").Replace("\u201c", "").Replace("\u201d", "").Trim();

    /// <summary>El color de un resultado, si el usuario le puso uno.</summary>
    public static string? Color(PronosticoCampo c, object? valor)
        => !c.PorCondiciones || valor is not string s ? null
            : c.Casos.Append(c.Sino).FirstOrDefault(q => Limpio(q.Mostrar) == s && q.Color.Length > 0)?.Color;

    /// <summary>El puesto de un resultado segun el orden de los casos, para ordenar la columna. Null si no aplica.</summary>
    public static int? Orden(PronosticoCampo c, object? valor)
        => !c.PorCondiciones || valor is not string s ? null : c.Casos.Append(c.Sino).ToList().FindIndex(q => Limpio(q.Mostrar) == s) is >= 0 and var i ? i : null;

    // ---- Calcular ----

    /// <summary>Calcula todas las columnas calculadas para todas las filas.</summary>
    /// <param name="dato">El dato de una columna del sistema o escrita a mano, en una fila.</param>
    public static Dictionary<string, object?[]> Calcular(int filas, Func<string, int, object?> dato, IReadOnlyList<PronosticoCampo> campos, DateOnly hoy)
    {
        var t = new Tabla(filas, dato, campos, hoy);
        return campos.Where(c => c.Tipo == CampoTipo.Calculado).ToDictionary(c => c.Clave, c => t.Calculada(c.Clave)!);
    }

    private sealed class Tabla(int filas, Func<string, int, object?> dato, IReadOnlyList<PronosticoCampo> campos, DateOnly hoy)
    {
        private readonly Dictionary<string, PronosticoCampo> _calc = campos.Where(c => c.Tipo == CampoTipo.Calculado).DistinctBy(c => c.Clave).ToDictionary(c => c.Clave);
        private readonly HashSet<string> _siNo = campos.Where(c => c.Tipo == CampoTipo.SiNo).Select(c => c.Clave).ToHashSet();
        private readonly Dictionary<string, object?[]> _hechas = [];
        private readonly Dictionary<string, FormulaColumna> _columnas = [];

        /// <summary>La columna calculada, o null si no es calculada.</summary>
        public object?[]? Calculada(string k)
        {
            if (!_calc.TryGetValue(k, out var c)) { return null; }
            if (_hechas.TryGetValue(k, out var v)) { return v; }
            v = new object?[filas];
            _hechas[k] = v; // antes de calcular: si se usa a si misma, ve vacios y no se queda dando vueltas
            if (PronosticoFormula.Leer(c.Formula).Nodo is { } n)
            {
                var f = new Fila(this);
                for (var i = 0; i < filas; i++) { f.I = i; v[i] = PronosticoFormula.Evaluar(n, f); }
            }
            return v;
        }

        private object? Valor(string k, int i) => Calculada(k) is { } v ? v[i] : dato(k, i) ?? (_siNo.Contains(k) ? false : null);

        private FormulaColumna Columna(string k)
        {
            if (_columnas.TryGetValue(k, out var c)) { return c; }
            List<double> l = [];
            for (var i = 0; i < filas; i++) { if (Valor(k, i) is double d) { l.Add(d); } }
            return _columnas[k] = new FormulaColumna(l);
        }

        private sealed class Fila(Tabla t) : IFormulaDatos
        {
            public int I { get; set; }
            public object? Valor(string campo) => t.Valor(campo, I);
            public FormulaColumna Columna(string campo) => t.Columna(campo);
            public DateOnly Hoy => t.HoyEs;
        }

        private DateOnly HoyEs => hoy;
    }
}
