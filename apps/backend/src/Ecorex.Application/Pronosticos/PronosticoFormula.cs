using System.Globalization;
using System.Text;

namespace Ecorex.Application.Pronosticos;

/// <summary>Que sale de una formula o que guarda un campo.</summary>
public enum FormulaTipo { Numero, Texto, Condicion, Fecha }

/// <summary>Una pieza de la formula ya leida.</summary>
public abstract record FormulaNodo
{
    public sealed record Num(double Valor) : FormulaNodo;
    public sealed record Txt(string Valor) : FormulaNodo;
    public sealed record Campo(string Clave) : FormulaNodo;
    public sealed record Menos(FormulaNodo De) : FormulaNodo;
    public sealed record Op(string Signo, FormulaNodo A, FormulaNodo B) : FormulaNodo;
    public sealed record Fn(string Nombre, IReadOnlyList<FormulaNodo> Args) : FormulaNodo;
}

/// <summary>Una formula leida: o el nodo, o el error en palabras simples.</summary>
public sealed record FormulaLeida(FormulaNodo? Nodo, string? Error, IReadOnlyList<string> Campos);

public sealed record FormulaFuncion(string Nombre, int Minimo, int Maximo, string Ayuda);

/// <summary>De donde saca los datos una formula al calcularse en una fila.</summary>
public interface IFormulaDatos
{
    /// <summary>El dato de la fila: numero, texto, si/no, fecha, o null si esta vacio.</summary>
    object? Valor(string campo);
    /// <summary>Toda la columna, en numeros, sin los vacios y de mayor a menor.</summary>
    FormulaColumna Columna(string campo);
    DateOnly Hoy { get; }
}

/// <summary>Una columna completa, para comparar cada fila con el total.</summary>
public sealed class FormulaColumna
{
    private readonly double[] _orden;

    public FormulaColumna(IEnumerable<double> valores)
    {
        _orden = [.. valores];
        Array.Sort(_orden);
        Total = _orden.Sum();
    }

    public double Total { get; }
    public int Cuantos => _orden.Length;

    /// <summary>1 para el mas alto. Los empatados comparten puesto.</summary>
    public int Puesto(double v)
    {
        int a = 0, b = _orden.Length;
        while (a < b) { var m = (a + b) / 2; if (_orden[m] > v) { b = m; } else { a = m + 1; } }
        return 1 + _orden.Length - a;
    }
}

/// <summary>
/// Formulas de los campos calculados de Pronosticos. Parte de la gramatica de FormulaEngine (Conciliacion DIAN y
/// Mantenimientos, que sigue igual) y le suma condiciones, textos, fechas y comparar con toda la columna. No ejecuta codigo:
/// solo lo que esta en <see cref="Funciones"/>. Un campo vacio vale 0 y dividir por cero deja la celda vacia.
/// </summary>
public static class PronosticoFormula
{
    /// <summary>Mas larga que esto no es una formula de una celda.</summary>
    public const int LargoMaximo = 2000;
    /// <summary>Cuantos parentesis puede haber unos dentro de otros. Sin tope, una formula maliciosa agota la pila.</summary>
    private const int FondoMaximo = 40;

    public static readonly IReadOnlyDictionary<string, FormulaFuncion> Funciones = new FormulaFuncion[]
    {
        new("SI", 3, 3, "SI(condici\u00f3n, qu\u00e9 mostrar, si no)"),
        new("SEGUN", 3, 99, "SEGUN(condici\u00f3n 1, qu\u00e9 mostrar, condici\u00f3n 2, qu\u00e9 mostrar, en los dem\u00e1s casos)"),
        new("Y", 1, 99, "Y(condici\u00f3n, condici\u00f3n): se cumplen todas"),
        new("O", 1, 99, "O(condici\u00f3n, condici\u00f3n): basta con una"),
        new("NO", 1, 1, "NO(condici\u00f3n): lo contrario"),
        new("ENTRE", 3, 3, "ENTRE(valor, desde, hasta)"),
        new("CONTIENE", 2, 2, "CONTIENE({campo}, \"texto\")"),
        new("VACIO", 1, 1, "VACIO({campo}): no tiene dato"),
        new("SUM", 1, 99, "SUM(valor, valor): suma de varios"),
        new("MIN", 1, 99, "MIN(valor, valor): el menor"),
        new("MAX", 1, 99, "MAX(valor, valor): el mayor"),
        new("ABS", 1, 1, "ABS(valor): sin el signo"),
        new("ROUND", 2, 2, "ROUND(valor, decimales): redondear"),
        new("TOTAL", 1, 1, "TOTAL({campo}): la suma de toda la columna"),
        new("PROMEDIO", 1, 1, "PROMEDIO({campo}): el promedio de toda la columna"),
        new("PUESTO", 1, 1, "PUESTO({campo}): 1 para el m\u00e1s alto, 2 para el siguiente"),
        new("HOY", 0, 0, "HOY(): la fecha de hoy"),
        new("DIAS", 2, 2, "DIAS(desde, hasta): d\u00edas entre dos fechas"),
        new("FECHA", 1, 1, "FECHA(\"2026-12-31\")")
    }.ToDictionary(f => f.Nombre);

    private static readonly Dictionary<string, string> Alias = new()
    {
        ["IF"] = "SI",
        ["IFS"] = "SEGUN",
        ["AND"] = "Y",
        ["OR"] = "O",
        ["NOT"] = "NO",
        ["SUMA"] = "SUM",
        ["REDONDEAR"] = "ROUND",
        ["TODAY"] = "HOY",
        ["DATE"] = "FECHA",
        ["AVG"] = "PROMEDIO",
        ["RANK"] = "PUESTO"
    };

    // ---- Leer ----

    public static FormulaLeida Leer(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) { return new(null, "Escribe la f\u00f3rmula o toca un campo para empezar.", []); }
        if (texto.Length > LargoMaximo) { return new(null, $"La f\u00f3rmula es muy larga: caben {LargoMaximo} letras.", []); }
        var l = new Lector(texto);
        try { return new(l.Todo(), null, l.Campos); }
        catch (FormulaMala e) { return new(null, $"{e.Message} (posici\u00f3n {e.Posicion + 1}).", []); }
    }

    private sealed class FormulaMala(string mensaje, int posicion = 0) : Exception(mensaje) { public int Posicion { get; } = posicion; }

    private sealed class Lector(string txt)
    {
        private int _p;
        private int _fondo;
        public List<string> Campos { get; } = [];

        private FormulaMala Falla(string m, int? en = null) => new(m, en ?? _p);
        private char C => _p < txt.Length ? txt[_p] : '\0';
        private void Blancos() { while (_p < txt.Length && char.IsWhiteSpace(txt[_p])) { _p++; } }
        private static bool Letra(char c) => char.IsLetter(c) || c == '_';
        private static bool Comilla(char c) => c is '"' or '\u201c' or '\u201d';

        public FormulaNodo Todo()
        {
            var n = Expresion();
            Blancos();
            return _p < txt.Length ? throw Falla($"Sobra \"{C}\"") : n;
        }

        private FormulaNodo Expresion()
        {
            if (++_fondo > FondoMaximo) { throw Falla("Hay demasiados par\u00e9ntesis unos dentro de otros"); }
            var n = Une("O", () => Une("Y", Comparacion));
            _fondo--;
            return n;
        }

        private FormulaNodo Une(string op, Func<FormulaNodo> siguiente)
        {
            var a = siguiente();
            while (true)
            {
                var w = Palabra();
                if (w.Length == 0 || Nombre(w) != op) { return a; }
                _p += w.Length;
                a = new FormulaNodo.Fn(op, [a, siguiente()]);
            }
        }

        private string Palabra()
        {
            Blancos();
            var q = _p;
            while (q < txt.Length && Letra(txt[q])) { q++; }
            return txt[_p..q];
        }

        private FormulaNodo Comparacion()
        {
            var a = Suma();
            if (Comparador() is not { } o) { return a; }
            var b = Suma();
            return Comparador() is not null ? throw Falla("Solo se compara de a dos. Une las condiciones con Y") : new FormulaNodo.Op(o, a, b);
        }

        private string? Comparador()
        {
            Blancos();
            foreach (var (s, o) in Comparadores) { if (string.CompareOrdinal(txt, _p, s, 0, s.Length) == 0) { _p += s.Length; return o; } }
            return null;
        }

        private static readonly (string, string)[] Comparadores =
            [("<=", "<="), (">=", ">="), ("<>", "<>"), ("!=", "<>"), ("==", "="), ("<", "<"), (">", ">"), ("=", "="), ("\u2264", "<="), ("\u2265", ">="), ("\u2260", "<>")];

        private FormulaNodo Suma()
        {
            var a = Termino();
            while (true)
            {
                Blancos();
                if (C is not ('+' or '-')) { return a; }
                var o = txt[_p++].ToString();
                a = new FormulaNodo.Op(o, a, Termino());
            }
        }

        private FormulaNodo Termino()
        {
            var a = Factor();
            while (true)
            {
                Blancos();
                if (C is not ('*' or '/')) { return a; }
                var o = txt[_p++].ToString();
                a = new FormulaNodo.Op(o, a, Factor());
            }
        }

        private FormulaNodo Factor()
        {
            Blancos();
            var negativo = false;
            while (C == '-') { negativo = !negativo; _p++; Blancos(); }
            var n = Primario();
            return negativo ? new FormulaNodo.Menos(n) : n;
        }

        private FormulaNodo Primario()
        {
            Blancos();
            if (_p >= txt.Length) { throw Falla("Falta un valor al final de la f\u00f3rmula"); }
            var ini = _p;
            if (C == '(')
            {
                _p++;
                var n = Expresion();
                Blancos();
                if (C != ')') { throw Falla("Falta cerrar el par\u00e9ntesis"); }
                _p++;
                return n;
            }
            if (C == '{')
            {
                var q = txt.IndexOf('}', _p);
                if (q < 0) { throw Falla("Falta cerrar la llave del campo"); }
                var s = txt[(_p + 1)..q].Trim();
                if (s.Length == 0) { throw Falla("Hay un campo sin nombre"); }
                _p = q + 1;
                if (!Campos.Contains(s)) { Campos.Add(s); }
                return new FormulaNodo.Campo(s);
            }
            if (Comilla(C))
            {
                var q = _p + 1;
                while (q < txt.Length && !Comilla(txt[q])) { q++; }
                if (q >= txt.Length) { throw Falla("Faltan las comillas de cierre del texto"); }
                var s = txt[(_p + 1)..q];
                _p = q + 1;
                return new FormulaNodo.Txt(s);
            }
            if (char.IsAsciiDigit(C) || C == '.')
            {
                while (char.IsAsciiDigit(C) || C == '.') { _p++; }
                var s = txt[ini.._p];
                return double.TryParse(s, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v)
                    ? new FormulaNodo.Num(v) : throw Falla($"\"{s}\" no es un n\u00famero v\u00e1lido: usa punto para los decimales", ini);
            }
            if (Letra(C)) { return Funcion(ini); }
            throw Falla($"No se esperaba \"{C}\"");
        }

        private FormulaNodo.Fn Funcion(int ini)
        {
            var s = Palabra();
            _p += s.Length;
            var n = Nombre(s);
            Blancos();
            if (!Funciones.TryGetValue(n, out var f))
            {
                throw Falla(C == '(' ? $"No existe la funci\u00f3n \"{s}\"" : $"\"{s}\" no se reconoce. Un campo va entre llaves y un texto entre comillas", ini);
            }
            if (C != '(') { throw Falla($"Falta el par\u00e9ntesis de {n}", ini); }
            _p++;
            List<FormulaNodo> a = [];
            Blancos();
            if (C == ')') { _p++; }
            else
            {
                while (true)
                {
                    a.Add(Expresion());
                    Blancos();
                    if (C is ',' or ';') { _p++; continue; }
                    if (C == ')') { _p++; break; }
                    throw Falla(_p >= txt.Length ? $"Falta cerrar {n}" : $"Se esperaba una coma o un par\u00e9ntesis en {n}");
                }
            }
            if (a.Count < f.Minimo || a.Count > f.Maximo || (n == "SEGUN" && a.Count % 2 == 0))
            {
                throw Falla((n == "SEGUN" ? "Falta decir qu\u00e9 mostrar en los dem\u00e1s casos: " : "Se escribe as\u00ed: ") + f.Ayuda, ini);
            }
            return new(n, a);
        }

        private static string Nombre(string s)
        {
            var n = Llano(s).ToUpperInvariant();
            return Alias.GetValueOrDefault(n, n);
        }
    }

    // ---- Que sale ----

    /// <summary>El tipo de lo que sale, o el error si se mezclan cosas que no van juntas.</summary>
    /// <param name="tipoDe">Tipo de cada campo.</param>
    public static (FormulaTipo? Tipo, string? Error) Tipo(FormulaNodo n, Func<string, FormulaTipo> tipoDe)
    {
        try { return (TipoDe(n, tipoDe), null); }
        catch (FormulaMala e) { return (null, e.Message); }
    }

    private static string Nom(FormulaTipo t) => t switch
    {
        FormulaTipo.Numero => "un n\u00famero",
        FormulaTipo.Texto => "un texto",
        FormulaTipo.Condicion => "una condici\u00f3n",
        _ => "una fecha"
    };

    private static FormulaTipo TipoDe(FormulaNodo n, Func<string, FormulaTipo> tr)
    {
        void Pide(FormulaNodo x, FormulaTipo t, string donde)
        {
            var q = TipoDe(x, tr);
            if (q != t) { throw new FormulaMala($"{donde} necesita {Nom(t)}, y ah\u00ed hay {Nom(q)}."); }
        }
        switch (n)
        {
            case FormulaNodo.Num: return FormulaTipo.Numero;
            case FormulaNodo.Txt: return FormulaTipo.Texto;
            case FormulaNodo.Campo c: return tr(c.Clave);
            case FormulaNodo.Menos m: Pide(m.De, FormulaTipo.Numero, "El signo menos"); return FormulaTipo.Numero;
            case FormulaNodo.Op o:
                var (a, b) = (TipoDe(o.A, tr), TipoDe(o.B, tr));
                if (o.Signo is "+" or "-" or "*" or "/")
                {
                    if (a == FormulaTipo.Fecha || b == FormulaTipo.Fecha) { throw new FormulaMala("Para restar fechas usa DIAS(desde, hasta)."); }
                    if (a != FormulaTipo.Numero || b != FormulaTipo.Numero) { throw new FormulaMala($"No se puede calcular con {Nom(a != FormulaTipo.Numero ? a : b)}."); }
                    return FormulaTipo.Numero;
                }
                if (a != b) { throw new FormulaMala($"Se est\u00e1 comparando {Nom(a)} con {Nom(b)}."); }
                if (a is FormulaTipo.Texto or FormulaTipo.Condicion && o.Signo is not ("=" or "<>"))
                {
                    throw new FormulaMala($"Con {(a == FormulaTipo.Texto ? "textos" : "condiciones")} solo se usa = o <>.");
                }
                return FormulaTipo.Condicion;
            case FormulaNodo.Fn f:
                var x = f.Args;
                switch (f.Nombre)
                {
                    case "SI" or "SEGUN":
                        FormulaTipo? t = null;
                        for (var i = 0; i < x.Count; i++)
                        {
                            if (i % 2 == 0 && i < x.Count - 1) { Pide(x[i], FormulaTipo.Condicion, f.Nombre); continue; }
                            var q = TipoDe(x[i], tr);
                            if (t is { } y && q != y) { throw new FormulaMala($"Todas las respuestas deben ser del mismo tipo: hay {Nom(y)} y {Nom(q)}."); }
                            t = q;
                        }
                        return t!.Value;
                    case "Y" or "O" or "NO":
                        foreach (var z in x) { Pide(z, FormulaTipo.Condicion, f.Nombre); }
                        return FormulaTipo.Condicion;
                    case "VACIO":
                        TipoDe(x[0], tr);
                        return FormulaTipo.Condicion;
                    case "CONTIENE":
                        foreach (var z in x) { Pide(z, FormulaTipo.Texto, f.Nombre); }
                        return FormulaTipo.Condicion;
                    case "ENTRE":
                        var e = TipoDe(x[0], tr);
                        if (e is not (FormulaTipo.Numero or FormulaTipo.Fecha)) { throw new FormulaMala("ENTRE sirve con n\u00fameros o fechas."); }
                        Pide(x[1], e, f.Nombre);
                        Pide(x[2], e, f.Nombre);
                        return FormulaTipo.Condicion;
                    case "HOY": return FormulaTipo.Fecha;
                    case "FECHA":
                        return x[0] is FormulaNodo.Txt s && Fecha(s.Valor) is not null ? FormulaTipo.Fecha : throw new FormulaMala("La fecha se escribe as\u00ed: FECHA(\"2026-12-31\").");
                    case "DIAS":
                        foreach (var z in x) { Pide(z, FormulaTipo.Fecha, f.Nombre); }
                        return FormulaTipo.Numero;
                    default:
                        if (f.Nombre is "TOTAL" or "PROMEDIO" or "PUESTO" && x[0] is not FormulaNodo.Campo) { throw new FormulaMala($"{f.Nombre} se usa con un solo campo: {f.Nombre}({{campo}})."); }
                        foreach (var z in x) { Pide(z, FormulaTipo.Numero, f.Nombre); }
                        return FormulaTipo.Numero;
                }
            default: throw new InvalidOperationException();
        }
    }

    // ---- Calcular ----

    /// <summary>Marca de "no se puede calcular" (dividir por cero): vacia toda la celda.</summary>
    private static readonly object Nada = new();

    /// <summary>El valor de la celda: numero, texto, si/no, fecha, o null si queda vacia.</summary>
    public static object? Evaluar(FormulaNodo n, IFormulaDatos datos)
    {
        var v = Ev(n, datos);
        return ReferenceEquals(v, Nada) || v is "" || v is double d && !double.IsFinite(d) ? null : v;
    }

    private static object? Ev(FormulaNodo n, IFormulaDatos d)
    {
        switch (n)
        {
            case FormulaNodo.Num x: return x.Valor;
            case FormulaNodo.Txt x: return x.Valor;
            case FormulaNodo.Campo x: return d.Valor(x.Clave);
            case FormulaNodo.Menos x:
                var m = Ev(x.De, d);
                return ReferenceEquals(m, Nada) ? Nada : -Numero(m);
            case FormulaNodo.Fn x: return Fn(x, d);
            case FormulaNodo.Op x:
                var a = Ev(x.A, d);
                if (ReferenceEquals(a, Nada)) { return Nada; }
                var b = Ev(x.B, d);
                if (ReferenceEquals(b, Nada)) { return Nada; }
                return x.Signo switch
                {
                    "+" => Numero(a) + Numero(b),
                    "-" => Numero(a) - Numero(b),
                    "*" => Numero(a) * Numero(b),
                    "/" => Numero(b) == 0 ? Nada : Numero(a) / Numero(b),
                    _ => Compara(x.Signo, a, b)
                };
            default: throw new InvalidOperationException();
        }
    }

    private static bool Compara(string signo, object? a, object? b)
    {
        int c;
        if (a is DateOnly || b is DateOnly)
        {
            if (a is not DateOnly x || b is not DateOnly y) { return signo == "<>"; }
            c = x.CompareTo(y);
        }
        else if (a is string || b is string) { c = string.CompareOrdinal(Parejo(a), Parejo(b)); }
        else if (a is bool || b is bool) { c = (a is true).CompareTo(b is true); }
        else { c = Numero(a).CompareTo(Numero(b)); }
        return signo switch { "=" => c == 0, "<>" => c != 0, "<" => c < 0, ">" => c > 0, "<=" => c <= 0, _ => c >= 0 };
    }

    private static object? Fn(FormulaNodo.Fn f, IFormulaDatos d)
    {
        var a = f.Args;
        switch (f.Nombre)
        {
            // Solo calcula lo que hace falta: por eso SI({b} = 0, 0, {a} / {b}) no falla.
            case "SI" or "SEGUN":
                for (var i = 0; i + 1 < a.Count; i += 2)
                {
                    var c = Ev(a[i], d);
                    if (ReferenceEquals(c, Nada)) { return Nada; }
                    if (c is true) { return Ev(a[i + 1], d); }
                }
                return Ev(a[^1], d);
            case "Y" or "O":
                foreach (var x in a)
                {
                    var c = Ev(x, d);
                    if (ReferenceEquals(c, Nada)) { return Nada; }
                    if (c is true == (f.Nombre == "O")) { return f.Nombre == "O"; }
                }
                return f.Nombre == "Y";
            case "TOTAL" or "PROMEDIO" or "PUESTO":
                if (a[0] is not FormulaNodo.Campo campo) { return Nada; }
                var col = d.Columna(campo.Clave);
                return f.Nombre switch
                {
                    "TOTAL" => col.Total,
                    "PUESTO" => (double)col.Puesto(Numero(d.Valor(campo.Clave))),
                    _ => col.Cuantos == 0 ? Nada : col.Total / col.Cuantos
                };
            case "HOY": return d.Hoy;
        }

        var v = new object?[a.Count];
        for (var i = 0; i < v.Length; i++) { v[i] = Ev(a[i], d); if (ReferenceEquals(v[i], Nada)) { return Nada; } }
        switch (f.Nombre)
        {
            case "NO": return v[0] is not true;
            case "VACIO": return v[0] is null or "";
            case "CONTIENE": return Parejo(v[0]).Contains(Parejo(v[1]), StringComparison.Ordinal);
            case "ENTRE": return v[0] is not null && Compara(">=", v[0], v[1]) && Compara("<=", v[0], v[2]);
            case "FECHA": return (object?)Fecha(v[0] as string) ?? Nada;
            case "DIAS": return v[0] is DateOnly de && v[1] is DateOnly ha ? (double)(ha.DayNumber - de.DayNumber) : Nada;
        }
        var n = Array.ConvertAll(v, Numero);
        return f.Nombre switch
        {
            "SUM" => n.Sum(),
            "MIN" => n.Min(),
            "MAX" => n.Max(),
            "ABS" => Math.Abs(n[0]),
            "ROUND" => Redondea(n[0], n[1]),
            _ => Nada
        };
    }

    private static double Redondea(double v, double decimales)
    {
        var k = Math.Pow(10, (int)Math.Clamp(decimales, 0, 10));
        return Math.Sign(v) * Math.Floor(Math.Abs(v) * k + 0.5 + 1e-9) / k;
    }

    // ---- Apoyo ----

    public static DateOnly? Fecha(string? s)
        => DateOnly.TryParseExact(s, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var f) ? f : null;

    private static double Numero(object? v) => v switch { null => 0, double d => d, bool b => b ? 1 : 0, string s => Numero(s), _ => 0 };

    /// <summary>Lo que escribio una persona, en numero: acepta 1.234,56 y 1234.56. Lo que no se entiende vale 0.</summary>
    public static double Numero(string? texto)
    {
        var s = new string((texto ?? "").Where(c => char.IsAsciiDigit(c) || c is ',' or '.' or '-').ToArray());
        if (s.LastIndexOf(',') > s.LastIndexOf('.')) { s = s.Replace(".", "").Replace(',', '.'); }
        else if (s.Contains(',')) { s = s.Replace(",", ""); }
        else if (s.Contains('.') && s.TrimStart('-').Split('.') is [{ Length: <= 3 and > 0 }, .. var resto] && resto.Length > 0 && resto.All(p => p.Length == 3) && (resto.Length > 1 || texto!.Any(c => !char.IsAsciiDigit(c) && c is not ('.' or '-'))))
        {
            s = s.Replace(".", "");
        }
        return double.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var v) && double.IsFinite(v) ? v : 0;
    }

    private static string Parejo(object? v) => Llano(v switch { null => "", string s => s, bool b => b ? "S\u00ed" : "No", double x => x.ToString(CultureInfo.InvariantCulture), _ => v.ToString() ?? "" }).ToLowerInvariant();

    /// <summary>Sin tildes y sin espacios en los extremos.</summary>
    internal static string Llano(string s)
    {
        var sb = new StringBuilder(s.Length);
        foreach (var c in s.Normalize(NormalizationForm.FormD)) { if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark) { sb.Append(c); } }
        return sb.ToString().Trim();
    }
}
