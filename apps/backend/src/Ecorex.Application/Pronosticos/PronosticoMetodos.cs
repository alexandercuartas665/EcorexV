using System.Globalization;

namespace Ecorex.Application.Pronosticos;

/// <summary>Lo que dice un metodo: los meses que vienen, o por que no aplica. Nunca un cero de relleno.</summary>
/// <param name="P">Pronostico, un valor por mes. Null si el metodo no aplica.</param>
/// <param name="Nota">Como quedo ajustado, o por que no aplica, en palabras simples.</param>
public sealed record MetodoResultado(double[]? P, string Nota)
{
    public bool Aplica => P is not null;
    public static MetodoResultado No(string motivo) => new(null, motivo);
}

/// <summary>Un metodo de prediccion (la matematica). Un "modelo" es otra cosa: lo que configura el usuario.</summary>
/// <param name="Color">Con cual de los colores se dibuja: cada variante usa el de su pariente.</param>
public sealed record PronosticoMetodo(
    string Id, string Nombre, string Corto, string Familia, string Explica, string Sirve, string Pide, string Ajusta, string Color,
    Func<double[], int, MetodoResultado> Calcular);

public sealed record PronosticoFamilia(string Nombre, string Para);

/// <summary>
/// Los 16 metodos (nota 08 del vault), los mismos de la maqueta aprobada. Cada uno recibe la historia mes a mes y cuantos
/// meses predecir, y se ajusta solo: prueba combinaciones contra el pasado y se queda con la que menos se equivoca.
/// Son funciones puras: sin base de datos y sin estado.
/// </summary>
public static class PronosticoMetodos
{
    public static readonly IReadOnlyList<PronosticoFamilia> Familias =
    [
        new("Ventas parejas", "Sin subidas ni temporadas fuertes"),
        new("Que suben o bajan", "Siguen hacia d\u00f3nde van las ventas"),
        new("Con temporadas", "Entienden diciembre, el regreso a clases o la lluvia"),
        new("De vez en cuando", "Para lo que pasa meses sin venderse"),
        new("Mezclan", "Se apoyan en los dem\u00e1s")
    ];

    public static readonly IReadOnlyList<PronosticoMetodo> Todos =
    [
        new("mm", "Promedio m\u00f3vil", "Promedio m\u00f3vil", "Ventas parejas", "Toma los \u00faltimos meses, los promedia y repite ese valor hacia adelante. Simple y dif\u00edcil de enga\u00f1ar.", "Ventas parejas, sin subidas ni temporadas", "6 meses", "Cu\u00e1ntos meses promedia", "mm", PromedioMovil),
        new("ses", "Suavizado simple", "Suavizado", "Ventas parejas", "Tambi\u00e9n promedia, pero lo reciente pesa m\u00e1s que lo antiguo. Cada mes hacia atr\u00e1s cuenta un poco menos.", "Ventas parejas que cambian de nivel despacio", "6 meses", "Cu\u00e1nto pesa lo reciente", "ses", Suavizado),
        new("holt", "Holt (tendencia)", "Holt", "Que suben o bajan", "Sigue dos cosas a la vez: en qu\u00e9 nivel van las ventas y con qu\u00e9 pendiente suben o bajan.", "Ventas que crecen o caen de forma sostenida", "8 meses", "Cu\u00e1nto pesa lo reciente y cu\u00e1nto cambia la pendiente", "holt", Holt),
        new("hd", "Holt amortiguado", "Holt amortiguado", "Que suben o bajan", "Igual que Holt, pero no cree que la subida dure para siempre: cada mes la frena un poco.", "Ventas que vienen creciendo y no van a crecer igual siempre", "8 meses", "Las de Holt, y qu\u00e9 tan r\u00e1pido se frena", "holt", HoltAmortiguado),
        new("theta", "Theta", "Theta", "Que suben o bajan", "Mezcla dos miradas: la tendencia de toda la historia y lo que pas\u00f3 hace poco. Sencillo y muy firme.", "Poca historia, o cuando los dem\u00e1s se confunden", "1 a\u00f1o", "Cu\u00e1nto pesa lo reciente", "ses", Theta),
        new("ari", "ARIMA", "ARIMA", "Que suben o bajan", "Busca cu\u00e1nto depende cada mes de los anteriores y corrige con sus propios errores recientes.", "Ventas donde un mes empuja al siguiente", "2 a\u00f1os", "Cu\u00e1ntos meses hacia atr\u00e1s mira", "reg", Arima),
        new("hw", "Holt-Winters (tendencia y temporada)", "Holt-Winters", "Con temporadas", "Separa las ventas en tres capas: el nivel, la pendiente y lo que se repite cada a\u00f1o. Luego las suma.", "Ventas con temporadas altas y bajas", "2 a\u00f1os", "Nivel, pendiente y temporada", "hw", HoltWinters),
        new("hwm", "Holt-Winters multiplicativo", "Holt-Winters mult.", "Con temporadas", "Las temporadas crecen con las ventas: si diciembre vende el doble, seguir\u00e1 vendiendo el doble aunque el negocio crezca.", "Temporadas que se agrandan a medida que se vende m\u00e1s", "2 a\u00f1os, sin meses en cero", "Nivel, pendiente y temporada", "hw", HoltWintersMultiplicativo),
        new("reg", "Tendencia con temporada", "Tendencia", "Con temporadas", "Traza la recta que mejor sigue las ventas y le suma el comportamiento t\u00edpico de cada mes.", "Crecimiento estable con meses muy marcados", "2 a\u00f1os", "Ninguna", "reg", TendenciaConTemporada),
        new("des", "Descomposici\u00f3n por temporadas", "Descomposici\u00f3n", "Con temporadas", "Le quita a las ventas lo t\u00edpico de cada mes, predice lo que queda y vuelve a poner la temporada.", "Temporadas firmes, aunque haya alg\u00fan mes raro", "2 a\u00f1os", "Las de Holt amortiguado", "sn", Descomposicion),
        new("sari", "SARIMA (ARIMA con temporada)", "SARIMA", "Con temporadas", "Compara cada mes con el mismo del a\u00f1o pasado y le suma lo que vienen haciendo los meses recientes.", "Temporadas claras y 3 a\u00f1os o m\u00e1s de historia", "3 a\u00f1os", "Cu\u00e1ntos meses hacia atr\u00e1s mira", "reg", Sarima),
        new("sn", "Mismo mes del a\u00f1o pasado", "A\u00f1o pasado", "Con temporadas", "Copia el a\u00f1o anterior, mes por mes. Es la vara m\u00ednima: si un m\u00e9todo no le gana, no vale la pena.", "Comparar: es el punto de referencia", "2 a\u00f1os", "Ninguna", "sn", AnioPasado),
        new("cro", "Croston (ventas espaciadas)", "Croston", "De vez en cuando", "Ignora los meses en cero. Estima cada cu\u00e1nto se vende y cu\u00e1nto se lleva el cliente cuando compra.", "Repuestos que se venden de vez en cuando", "Meses en cero: 15 de cada 100 o m\u00e1s", "Cu\u00e1nto pesa lo reciente", "cro", Croston),
        new("sba", "SBA (Croston corregido)", "SBA", "De vez en cuando", "Croston suele pasarse un poco. Este le quita ese exceso.", "Repuestos de vez en cuando, sin comprar de m\u00e1s", "Meses en cero: 15 de cada 100 o m\u00e1s", "Cu\u00e1nto pesa lo reciente", "cro", Sba),
        new("tsb", "TSB (espaciadas que se apagan)", "TSB", "De vez en cuando", "Cada mes calcula qu\u00e9 tan probable es vender. Si algo deja de moverse, lo nota y baja el pron\u00f3stico.", "Art\u00edculos que se est\u00e1n dejando de vender", "Meses en cero: 15 de cada 100 o m\u00e1s", "Cu\u00e1nto pesa lo reciente", "cro", Tsb),
        new("comb", "Combinado", "Combinado", "Mezclan", "Promedia los siete m\u00e9todos m\u00e1s conocidos. Rara vez es el mejor, pero casi nunca es el peor.", "Cuando ning\u00fan m\u00e9todo gana con claridad", "Lo que pidan los que mezcla", "Ninguna", "comb", Combinado)
    ];

    /// <summary>Los cinco que propone "Solo los 5 que mas se usan".</summary>
    public static readonly IReadOnlyList<string> MasUsados = ["mm", "ses", "holt", "hw", "sn"];

    private static readonly Dictionary<string, PronosticoMetodo> PorId = Todos.ToDictionary(m => m.Id);
    /// <summary>Los que promedia el combinado.</summary>
    private static readonly string[] Conocidos = ["mm", "ses", "holt", "hw", "cro", "sn", "reg"];

    /// <summary>La mezcla (ADR-0235): no es uno del catalogo, sale de ellos. La arma PronosticoMezcla.</summary>
    public static readonly PronosticoMetodo Mezcla = new(PronosticoMezcla.Id, "Mezcla de los mejores", "Mezcla", "Mezclan", "Prueba todos los m\u00e9todos en tres \u00e9pocas pasadas, se queda con los que menos se equivocaron, hasta 3, y los promedia. El que falle mucho m\u00e1s que el mejor no entra.", "Cualquier art\u00edculo: es lo que se usa si no dejas uno solo", "3 a\u00f1os, o que otros art\u00edculos los tengan", "Cu\u00e1les, art\u00edculo por art\u00edculo", PronosticoMezcla.Id, (_, _) => MetodoResultado.No("Se arma con los dem\u00e1s m\u00e9todos"));

    /// <summary>El modelo propio (ADR-0239): tampoco es uno del catalogo; aprende con todos los articulos a la vez.</summary>
    public static readonly PronosticoMetodo Propio = new(PronosticoPropio.Id, "Modelo propio", "Propio", "Mezclan", "Aprende con todos los art\u00edculos de la empresa en qu\u00e9 casos el promedio de los m\u00e9todos conocidos se equivoca, y lo corrige. Solo usa los datos de esta empresa.", "Muchos art\u00edculos con varios a\u00f1os de historia", "3 a\u00f1os en por lo menos 50 art\u00edculos", "Cu\u00e1ntas rondas de correcci\u00f3n aprende: para cuando deja de mejorar", "prop", (_, _) => MetodoResultado.No("Se entrena con todos los art\u00edculos a la vez"));

    public static PronosticoMetodo? De(string? id) => id switch { null => null, PronosticoMezcla.Id => Mezcla, PronosticoPropio.Id => Propio, _ => PorId.GetValueOrDefault(id) };

    /// <summary>De una lista cualquiera, los que existen, en el orden del catalogo.</summary>
    public static List<string> Validos(IEnumerable<string>? ids)
    {
        var pedidos = (ids ?? []).ToHashSet();
        return Todos.Where(m => pedidos.Contains(m.Id)).Select(m => m.Id).ToList();
    }

    // ---- Apoyo ----

    private static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");
    private static string N(double v, bool decimales = false) => v.ToString(decimales ? "#,##0.#" : "#,##0", Co);
    private static string Pct(double v) => Math.Round(v * 100).ToString("0", Co) + "%";
    private static double Pos(double v) => Math.Max(0, v);
    private static double[] Repite(double v, int h) { var o = new double[h]; Array.Fill(o, Pos(v)); return o; }
    private static bool Espaciada(double[] y) => y.Count(v => v == 0) >= y.Length * 0.15;

    private static double Promedio(double[] y, int desde, int cuantos)
    {
        double s = 0;
        for (var i = desde; i < desde + cuantos; i++) { s += y[i]; }
        return s / cuantos;
    }

    // ---- Ventas parejas ----

    private static MetodoResultado PromedioMovil(double[] y, int h)
    {
        if (y.Length < 6) { return MetodoResultado.No("Necesita 6 meses de historia"); }
        var mejor = (E: double.MaxValue, K: 0);
        foreach (var k in new[] { 2, 3, 4, 6, 12 })
        {
            if (y.Length < k + 3) { continue; }
            double e = 0;
            var c = 0;
            for (var t = Math.Max(k, y.Length - 24); t < y.Length; t++, c++) { e += Math.Abs(y[t] - Promedio(y, t - k, k)); }
            if (e / c < mejor.E) { mejor = (e / c, k); }
        }
        return new(Repite(Promedio(y, y.Length - mejor.K, mejor.K), h), $"Promedia los \u00faltimos {mejor.K} meses");
    }

    private static MetodoResultado Suavizado(double[] y, int h)
    {
        if (y.Length < 6) { return MetodoResultado.No("Necesita 6 meses de historia"); }
        var (nivel, alfa) = Suaviza(y);
        return new(Repite(nivel, h), $"El \u00faltimo mes pesa {Pct(alfa)}");
    }

    /// <summary>Suavizado simple con el peso que menos se equivoca.</summary>
    private static (double Nivel, double Alfa) Suaviza(double[] y)
    {
        var mejor = (E: double.MaxValue, L: 0d, A: 0d);
        for (var i = 1; i <= 9; i++)
        {
            double a = i / 10d, l = y[0], e = 0;
            for (var t = 1; t < y.Length; t++)
            {
                if (t > 3) { e += Math.Abs(y[t] - l); }
                l += a * (y[t] - l);
            }
            if (e < mejor.E) { mejor = (e, l, a); }
        }
        return (mejor.L, mejor.A);
    }

    // ---- Que suben o bajan ----

    private static MetodoResultado Holt(double[] y, int h)
    {
        if (y.Length < 8) { return MetodoResultado.No("Necesita 8 meses de historia"); }
        var mejor = (E: double.MaxValue, L: 0d, D: 0d);
        foreach (var a in new[] { 0.1, 0.2, 0.3, 0.5, 0.7 })
        {
            foreach (var b in new[] { 0.02, 0.05, 0.1, 0.2 })
            {
                double l = y[0], d = (y[5] - y[0]) / 5, e = 0;
                for (var t = 1; t < y.Length; t++)
                {
                    var f = l + d;
                    if (t > 5) { e += Math.Abs(y[t] - f); }
                    var l2 = f + a * (y[t] - f);
                    d += b * (l2 - l - d);
                    l = l2;
                }
                if (e < mejor.E) { mejor = (e, l, d); }
            }
        }
        var p = new double[h];
        for (var i = 0; i < h; i++) { p[i] = Pos(mejor.L + mejor.D * (i + 1)); }
        return new(p, $"{(mejor.D >= 0 ? "Sube" : "Baja")} {N(Math.Abs(mejor.D), true)} por mes");
    }

    private static MetodoResultado HoltAmortiguado(double[] y, int h)
    {
        if (y.Length < 8) { return MetodoResultado.No("Necesita 8 meses de historia"); }
        var (p, d, freno) = Amortigua(y, h);
        return new(p.Select(Pos).ToArray(), $"{(d >= 0 ? "Sube" : "Baja")}, y cada mes se frena {Pct(1 - freno)}");
    }

    private static (double[] P, double D, double Freno) Amortigua(double[] y, int h)
    {
        var mejor = (E: double.MaxValue, L: 0d, D: 0d, F: 1d);
        foreach (var a in new[] { 0.1, 0.2, 0.3, 0.5, 0.7 })
        {
            foreach (var b in new[] { 0.05, 0.1, 0.2 })
            {
                foreach (var f in new[] { 0.8, 0.9, 0.97 })
                {
                    double l = y[0], d = (y[5] - y[0]) / 5, e = 0;
                    for (var t = 1; t < y.Length; t++)
                    {
                        var p1 = l + f * d;
                        if (t > 5) { e += Math.Abs(y[t] - p1); }
                        var l2 = p1 + a * (y[t] - p1);
                        d = b * (l2 - l) + (1 - b) * f * d;
                        l = l2;
                    }
                    if (e < mejor.E) { mejor = (e, l, d, f); }
                }
            }
        }
        var p = new double[h];
        double s = 0, k = 1;
        for (var i = 0; i < h; i++) { k *= mejor.F; s += k; p[i] = mejor.L + mejor.D * s; }
        return (p, mejor.D, mejor.F);
    }

    private static MetodoResultado Theta(double[] y, int h)
    {
        if (y.Length < 12) { return MetodoResultado.No("Necesita 1 a\u00f1o de historia"); }
        var n = y.Length;
        var s = n >= 24 ? Temporada(y) : null;
        var x = s is null ? y : y.Select((v, i) => v - s[i % 12]).ToArray();
        var b = Recta(x).B;
        var (nivel, a) = Suaviza(x);
        var p = new double[h];
        for (var i = 0; i < h; i++) { p[i] = Pos(nivel + b / 2 * (i + (1 - Math.Pow(1 - a, n)) / a) + (s is null ? 0 : s[(n + i) % 12])); }
        return new(p, "Mitad tendencia larga, mitad lo reciente");
    }

    private static MetodoResultado Arima(double[] y, int h)
    {
        if (y.Length < 24) { return MetodoResultado.No("Necesita 2 a\u00f1os de historia"); }
        var d1 = Diferencia(y, 1);
        var difiere = Varianza(d1) < Varianza(y);
        if (Arma(difiere ? d1 : y, false) is not { } m) { return MetodoResultado.No("No encontr\u00f3 un patr\u00f3n"); }
        var p = m.Sigue(h);
        double u = y[^1], tope = y.Max() * 2;
        for (var i = 0; i < h; i++)
        {
            if (difiere) { u = Math.Min(tope, Pos(u + p[i])); }
            p[i] = difiere ? u : Pos(p[i]);
        }
        var meses = Math.Max(m.P, m.Q);
        return new(p, meses > 0 ? $"Mira {meses} {(meses == 1 ? "mes" : "meses")} hacia atr\u00e1s" : "No vio relaci\u00f3n entre meses seguidos");
    }

    // ---- Con temporadas ----

    private static MetodoResultado HoltWinters(double[] y, int h)
    {
        if (y.Length < 24) { return MetodoResultado.No("Necesita 2 a\u00f1os de historia"); }
        double l0 = Promedio(y, 0, 12), d0 = (Promedio(y, 12, 12) - l0) / 12;
        var s0 = new double[12];
        for (var i = 0; i < 12; i++) { s0[i] = (y[i] - l0 + (y[i + 12] - l0 - d0 * 12)) / 2; }
        var mejor = (E: double.MaxValue, L: 0d, D: 0d, S: s0);
        foreach (var a in new[] { 0.1, 0.25, 0.45 })
        {
            foreach (var b in new[] { 0.01, 0.06 })
            {
                foreach (var g in new[] { 0.1, 0.25, 0.45 })
                {
                    double l = l0, d = d0, e = 0;
                    var s = (double[])s0.Clone();
                    for (var t = 0; t < y.Length; t++)
                    {
                        var k = t % 12;
                        if (t >= 12) { e += Math.Abs(y[t] - (l + d + s[k])); }
                        var l2 = a * (y[t] - s[k]) + (1 - a) * (l + d);
                        d = b * (l2 - l) + (1 - b) * d;
                        s[k] = g * (y[t] - l2) + (1 - g) * s[k];
                        l = l2;
                    }
                    if (e < mejor.E) { mejor = (e, l, d, s); }
                }
            }
        }
        var p = new double[h];
        for (var j = 0; j < h; j++) { p[j] = Pos(mejor.L + mejor.D * (j + 1) + mejor.S[(y.Length + j) % 12]); }
        return new(p, "Nivel, pendiente y 12 meses de temporada");
    }

    private static MetodoResultado HoltWintersMultiplicativo(double[] y, int h)
    {
        if (y.Length < 24) { return MetodoResultado.No("Necesita 2 a\u00f1os de historia"); }
        if (y.Min() <= 0) { return MetodoResultado.No("Hay meses sin ventas"); }
        double l0 = Promedio(y, 0, 12), l1 = Promedio(y, 12, 12), d0 = (l1 - l0) / 12;
        var s0 = new double[12];
        for (var i = 0; i < 12; i++) { s0[i] = (y[i] / l0 + y[i + 12] / l1) / 2; }
        var mejor = (E: double.MaxValue, L: 0d, D: 0d, S: s0);
        foreach (var a in new[] { 0.1, 0.25, 0.45 })
        {
            foreach (var b in new[] { 0.01, 0.06 })
            {
                foreach (var g in new[] { 0.1, 0.25, 0.45 })
                {
                    double l = l0, d = d0, e = 0;
                    var s = (double[])s0.Clone();
                    for (var t = 0; t < y.Length; t++)
                    {
                        var k = t % 12;
                        if (t >= 12) { e += Math.Abs(y[t] - (l + d) * s[k]); }
                        var l2 = Math.Max(1e-6, a * y[t] / s[k] + (1 - a) * (l + d));
                        d = b * (l2 - l) + (1 - b) * d;
                        s[k] = Math.Max(0.02, g * y[t] / l2 + (1 - g) * s[k]);
                        l = l2;
                    }
                    if (e < mejor.E) { mejor = (e, l, d, s); }
                }
            }
        }
        var p = new double[h];
        for (var j = 0; j < h; j++) { p[j] = Pos((mejor.L + mejor.D * (j + 1)) * mejor.S[(y.Length + j) % 12]); }
        return new(p, $"En el mes m\u00e1s alto vende {N(mejor.S.Max(), true)} veces lo normal");
    }

    private static MetodoResultado TendenciaConTemporada(double[] y, int h)
    {
        if (y.Length < 24) { return MetodoResultado.No("Necesita 2 a\u00f1os de historia"); }
        var n = y.Length;
        var s = new double[12];
        double a = 0, b = 0;
        for (var vuelta = 0; vuelta < 4; vuelta++)
        {
            (a, b) = Recta(y.Select((v, t) => v - s[t % 12]).ToArray());
            double[] suma = new double[12], cuantos = new double[12];
            for (var t = 0; t < n; t++) { suma[t % 12] += y[t] - a - b * t; cuantos[t % 12]++; }
            for (var i = 0; i < 12; i++) { s[i] = suma[i] / cuantos[i]; }
        }
        var p = new double[h];
        for (var i = 0; i < h; i++) { p[i] = Pos(a + b * (n + i) + s[(n + i) % 12]); }
        return new(p, $"{(b >= 0 ? "Crece" : "Cae")} {N(Math.Abs(b) * 12)} al a\u00f1o");
    }

    private static MetodoResultado Descomposicion(double[] y, int h)
    {
        if (y.Length < 24) { return MetodoResultado.No("Necesita 2 a\u00f1os de historia"); }
        var s = Temporada(y);
        var (p, _, _) = Amortigua(y.Select((v, i) => v - s[i % 12]).ToArray(), h);
        return new(p.Select((v, i) => Pos(v + s[(y.Length + i) % 12])).ToArray(), "Quita la temporada, predice y la vuelve a poner");
    }

    private static MetodoResultado Sarima(double[] y, int h)
    {
        if (y.Length < 36) { return MetodoResultado.No("Necesita 3 a\u00f1os de historia"); }
        if (Arma(Diferencia(y, 12), true) is not { } m) { return MetodoResultado.No("No encontr\u00f3 un patr\u00f3n"); }
        var z = y.ToList();
        foreach (var v in m.Sigue(h)) { z.Add(Pos(z[^12] + v)); }
        return new(z.Skip(y.Length).ToArray(), "Compara con el a\u00f1o pasado" + (m.P > 0 || m.Q > 0 ? " y con los meses recientes" : ""));
    }

    private static MetodoResultado AnioPasado(double[] y, int h)
    {
        // Con un solo anio, un mes que salio en cero por casualidad se copiaria como si fuera la temporada (ADR-0245).
        if (y.Length < 24) { return MetodoResultado.No("Necesita 2 a\u00f1os de historia"); }
        return new(Enumerable.Range(0, h).Select(i => y[y.Length - 12 + i % 12]).ToArray(), "Copia los \u00faltimos 12 meses");
    }

    /// <summary>Lo tipico de cada mes (suma cero). Usa la mediana para que un mes raro no la dane.</summary>
    private static double[] Temporada(double[] y)
    {
        var s = new double[12];
        var d = Enumerable.Range(0, 12).Select(_ => new List<double>()).ToArray();
        for (var i = 6; i < y.Length - 6; i++)
        {
            var t = (y[i - 6] + y[i + 6]) / 24;
            for (var k = -5; k <= 5; k++) { t += y[i + k] / 12; }
            d[i % 12].Add(y[i] - t);
        }
        for (var k = 0; k < 12; k++)
        {
            d[k].Sort();
            var m = d[k].Count / 2;
            s[k] = d[k].Count == 0 ? 0 : d[k].Count % 2 == 1 ? d[k][m] : (d[k][m - 1] + d[k][m]) / 2;
        }
        var c = s.Average();
        return s.Select(v => v - c).ToArray();
    }

    // ---- De vez en cuando ----

    private static MetodoResultado Croston(double[] y, int h)
        => Cada(y) is not { } c ? MetodoResultado.No(NoEspaciada(y)) : new(Repite(c.Cuanto / c.Meses, h), $"Una venta cada {N(c.Meses, true)} meses, de {N(c.Cuanto)}");

    private static MetodoResultado Sba(double[] y, int h)
        => Cada(y) is not { } c ? MetodoResultado.No(NoEspaciada(y)) : new(Repite(c.Cuanto / c.Meses * 0.925, h), "Croston, con un 7,5% menos");

    private static MetodoResultado Tsb(double[] y, int h)
    {
        if (!Espaciada(y) || y.All(v => v <= 0)) { return MetodoResultado.No(NoEspaciada(y)); }
        double? z = null;
        var p = y.Take(12).Count(v => v > 0) / (double)Math.Min(12, y.Length);
        foreach (var v in y)
        {
            p += 0.1 * ((v > 0 ? 1 : 0) - p);
            if (v > 0) { z = z is null ? v : z + 0.15 * (v - z); }
        }
        return new(Repite(p * z!.Value, h), $"Cada mes hay {Pct(p)} de probabilidad de venta");
    }

    private static string NoEspaciada(double[] y) => y.All(v => v <= 0) ? "Sin ventas" : "Se vende casi todos los meses";

    /// <summary>Cada cuantos meses se vende y cuanto cada vez.</summary>
    private static (double Meses, double Cuanto)? Cada(double[] y)
    {
        if (!Espaciada(y)) { return null; }
        double? q = null, g = null;
        double hueco = 1;
        foreach (var v in y)
        {
            if (v > 0)
            {
                q = q is null ? v : q + 0.15 * (v - q);
                g = g is null ? hueco : g + 0.15 * (hueco - g);
                hueco = 1;
            }
            else { hueco++; }
        }
        return q is null ? null : (g!.Value, q.Value);
    }

    // ---- Mezclan ----

    private static MetodoResultado Combinado(double[] y, int h)
    {
        var p = new double[h];
        var usados = 0;
        foreach (var id in Conocidos)
        {
            if (PorId[id].Calcular(y, h).P is not { } q) { continue; }
            usados++;
            for (var i = 0; i < h; i++) { p[i] += q[i]; }
        }
        return usados == 0 ? MetodoResultado.No("Necesita 6 meses de historia") : new(p.Select(v => v / usados).ToArray(), $"Promedio de {usados} m\u00e9todos");
    }

    // ---- ARIMA y SARIMA: minimos cuadrados en dos pasos ----

    private sealed record ArmaModelo(double[] W, double[] E, double[] C, int P, int Q, bool Anual, double Media, double Sigma)
    {
        public double[] Sigue(int h)
        {
            List<double> z = [.. W], er = [.. E];
            var o = new double[h];
            for (var s = 0; s < h; s++)
            {
                var v = C[0];
                var d = 1;
                for (var i = 1; i <= P; i++) { v += C[d++] * z[^i]; }
                for (var i = 1; i <= Q; i++) { v += C[d++] * er[^i]; }
                if (Anual) { v += C[d] * z[^12]; }
                v = Math.Clamp(v, Media - 4 * Sigma, Media + 4 * Sigma);
                z.Add(v);
                er.Add(0);
                o[s] = v;
            }
            return o;
        }
    }

    /// <summary>Rezagos 1..p, errores 1..q y, si se pide, el rezago de hace 12 meses. Elige p y q por AIC corregido.</summary>
    private static ArmaModelo? Arma(double[] w, bool anual)
    {
        var n = w.Length;
        var e = new double[n];
        var largo = Math.Min(6, n / 5);
        List<double[]> x0 = [];
        for (var t = largo; t < n; t++)
        {
            var r = new double[largo + 1];
            r[0] = 1;
            for (var i = 1; i <= largo; i++) { r[i] = w[t - i]; }
            x0.Add(r);
        }
        if (x0.Count > largo + 2 && Resuelve(x0, w, largo) is { } c0)
        {
            for (var r = 0; r < x0.Count; r++) { e[r + largo] = w[r + largo] - Punto(x0[r], c0); }
        }
        var ini = Math.Max(Math.Max(largo, anual ? 12 : 0), 3);
        (double Aic, double[] C, int P, int Q)? mejor = null;
        for (var p = 0; p <= 3; p++)
        {
            for (var q = 0; q <= 2; q++)
            {
                var k = 1 + p + q + (anual ? 1 : 0);
                if (n - ini < k + 6) { continue; }
                List<double[]> x = [];
                for (var t = ini; t < n; t++)
                {
                    var r = new double[k];
                    var d = 0;
                    r[d++] = 1;
                    for (var i = 1; i <= p; i++) { r[d++] = w[t - i]; }
                    for (var i = 1; i <= q; i++) { r[d++] = e[t - i]; }
                    if (anual) { r[d] = w[t - 12]; }
                    x.Add(r);
                }
                if (Resuelve(x, w, ini) is not { } c) { continue; }
                double ss = 0;
                for (var r = 0; r < x.Count; r++) { ss += Math.Pow(w[ini + r] - Punto(x[r], c), 2); }
                var aic = x.Count * Math.Log(ss / x.Count + 1e-9) + 2 * k + 2d * k * (k + 1) / Math.Max(1, x.Count - k - 1);
                if (mejor is null || aic < mejor.Value.Aic) { mejor = (aic, c, p, q); }
            }
        }
        if (mejor is not { } m) { return null; }
        var sigma = Math.Sqrt(Varianza(w));
        return new ArmaModelo(w, e, m.C, m.P, m.Q, anual, w.Average(), sigma > 0 ? sigma : 1);
    }

    private static double Punto(double[] a, double[] b)
    {
        double s = 0;
        for (var i = 0; i < a.Length; i++) { s += a[i] * b[i]; }
        return s;
    }

    /// <summary>Minimos cuadrados de x contra y[desde..], con un freno pequeno para que no se dispare.</summary>
    private static double[]? Resuelve(List<double[]> x, double[] y, int desde)
    {
        var k = x[0].Length;
        var a = new double[k, k + 1];
        for (var r = 0; r < x.Count; r++)
        {
            for (var i = 0; i < k; i++)
            {
                for (var j = 0; j < k; j++) { a[i, j] += x[r][i] * x[r][j]; }
                a[i, k] += x[r][i] * y[desde + r];
            }
        }
        for (var i = 0; i < k; i++) { a[i, i] = a[i, i] * 1.02 + 1e-9; }
        for (var i = 0; i < k; i++)
        {
            var pv = i;
            for (var j = i + 1; j < k; j++) { if (Math.Abs(a[j, i]) > Math.Abs(a[pv, i])) { pv = j; } }
            if (pv != i) { for (var c = 0; c <= k; c++) { (a[i, c], a[pv, c]) = (a[pv, c], a[i, c]); } }
            if (Math.Abs(a[i, i]) < 1e-12) { return null; }
            for (var j = 0; j < k; j++)
            {
                if (j == i) { continue; }
                var f = a[j, i] / a[i, i];
                for (var c = i; c <= k; c++) { a[j, c] -= f * a[i, c]; }
            }
        }
        var s = new double[k];
        for (var i = 0; i < k; i++) { s[i] = a[i, k] / a[i, i]; }
        return s;
    }

    /// <summary>La recta que mejor sigue los datos: A + B * t.</summary>
    private static (double A, double B) Recta(double[] y)
    {
        double n = y.Length, sx = 0, sy = 0, sxx = 0, sxy = 0;
        for (var t = 0; t < y.Length; t++) { sx += t; sy += y[t]; sxx += (double)t * t; sxy += t * y[t]; }
        var b = (n * sxy - sx * sy) / (n * sxx - sx * sx);
        return ((sy - b * sx) / n, b);
    }

    private static double[] Diferencia(double[] a, int k) => Enumerable.Range(k, a.Length - k).Select(i => a[i] - a[i - k]).ToArray();

    private static double Varianza(double[] a)
    {
        var m = a.Average();
        return a.Sum(v => (v - m) * (v - m)) / a.Length;
    }
}
