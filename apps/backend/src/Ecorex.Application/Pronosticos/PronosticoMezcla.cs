namespace Ecorex.Application.Pronosticos;

/// <summary>Cuanto se equivoco un metodo en las epocas de prueba de un articulo.</summary>
/// <param name="E">Unidades en las que se equivoco.</param>
/// <param name="R">Unidades que de verdad se vendieron.</param>
/// <param name="N">En cuantas epocas pudo predecir.</param>
public readonly record struct Examen(double E, double R, int N)
{
    public double? Nota => N > 0 && R > 0 ? E / R : null;
    public static Examen operator +(Examen a, Examen b) => new(a.E + b.E, a.R + b.R, a.N + b.N);
}

/// <summary>El promedio de los mejores metodos de un articulo.</summary>
/// <param name="De">Los metodos que se mezclaron, del mejor al tercero. Puede ser uno solo.</param>
public sealed record Mezclado(double[] P, IReadOnlyList<string> De);

/// <summary>
/// La mezcla de los mejores (ADR-0235): cada metodo rinde examen en tres epocas pasadas, se quedan hasta 3, los que menos se
/// equivocaron, y se promedian. Uno que falle mucho mas que el mejor no entra, aunque quede solo el mejor. A la nota propia del articulo se le suma un poco la de los articulos que mas venden, para que
/// la suerte de una sola epoca no decida. Todo recibe la historia YA RECORTADA: no hay forma de que vea los meses escondidos.
/// </summary>
public static class PronosticoMezcla
{
    public const string Id = "mez";
    public const int Cuantos = 3;
    /// <summary>Entra el que se equivoque hasta estas veces lo que se equivoca el mejor.</summary>
    public const double Parecido = 1.5;
    /// <summary>Cada epoca empieza estos meses antes del final y se prueba con los 12 que siguen.</summary>
    private static readonly int[] Epocas = [12, 18, 24];
    private const int Tramo = 12;
    /// <summary>Con menos historia antes de la epoca, no se prueba.</summary>
    private const int MinimoAntes = 24;
    /// <summary>La nota de los demas articulos pesa como estas epocas.</summary>
    private const double PesoVecinos = 2;
    /// <summary>De cuantos articulos, los que mas venden, se toma la nota de los demas.</summary>
    public const int MaximoVecinos = 100;

    /// <summary>Los examenes de un articulo, en el orden de <paramref name="metodos"/>.</summary>
    /// <param name="visto">Solo los meses que se pueden ver.</param>
    public static Examen[] Examinar(double[] visto, IReadOnlyList<PronosticoMetodo> metodos, int anios)
    {
        var notas = new Examen[metodos.Count];
        foreach (var a in Epocas)
        {
            var corte = visto.Length - a;
            if (corte < MinimoAntes) { continue; }
            var entreno = PronosticoCalculo.Entreno(visto[..corte], anios)!;
            var real = visto[corte..(corte + Tramo)];
            var vendido = real.Sum();
            for (var i = 0; i < metodos.Count; i++)
            {
                if (Predecir(metodos[i], entreno, Tramo) is not { } p) { continue; }
                double e = 0;
                for (var j = 0; j < Tramo; j++) { e += Math.Abs(real[j] - p[j]); }
                notas[i] += new Examen(e, vendido, 1);
            }
        }
        return notas;
    }

    /// <summary>Si con esa historia alcanza para por lo menos una epoca.</summary>
    public static bool Alcanza(int meses) => meses - Epocas[0] >= MinimoAntes;

    /// <summary>Cuanto vende un articulo, para escoger a los vecinos: sus ultimos 12 meses vistos.</summary>
    public static double Peso(double[] visto) => visto.Skip(Math.Max(0, visto.Length - Tramo)).Sum();

    /// <summary>La nota de los articulos que mas venden, todos juntos.</summary>
    public static double?[] Vecinos(IEnumerable<(string Articulo, double Peso, Examen[] Notas)> articulos, int metodos)
    {
        var suma = new Examen[metodos];
        foreach (var x in articulos.Where(x => x.Notas.Any(n => n.N > 0)).OrderByDescending(x => x.Peso).ThenBy(x => x.Articulo, StringComparer.Ordinal).Take(MaximoVecinos))
        {
            for (var i = 0; i < metodos; i++) { suma[i] += x.Notas[i]; }
        }
        return Array.ConvertAll(suma, s => s.Nota);
    }

    /// <summary>Mezcla los mejores. Null si no hay por lo menos dos con nota que puedan predecir: no habria con que comparar.</summary>
    /// <param name="visto">Solo los meses que se pueden ver.</param>
    /// <param name="propias">Los examenes de este articulo, con los mismos meses vistos.</param>
    public static Mezclado? Mezclar(double[] visto, IReadOnlyList<PronosticoMetodo> metodos, int anios, int horizonte, Examen[] propias, double?[] vecinos)
    {
        if (PronosticoCalculo.Entreno(visto, anios) is not { } entreno) { return null; }
        List<(string Id, double Nota, double[] P)> van = [];
        foreach (var i in Enumerable.Range(0, metodos.Count).Where(i => Nota(propias[i], vecinos[i]) is not null).OrderBy(i => Nota(propias[i], vecinos[i])))
        {
            if (Predecir(metodos[i], entreno, horizonte) is not { } p) { continue; }
            van.Add((metodos[i].Id, Nota(propias[i], vecinos[i])!.Value, p));
            if (van.Count == Cuantos) { break; }
        }
        if (van.Count < 2) { return null; }
        van.RemoveAll(x => x.Nota > van[0].Nota * Parecido);
        return new([.. Enumerable.Range(0, horizonte).Select(j => van.Average(x => x.P[j]))], van.ConvertAll(x => x.Id));
    }

    internal static double? Nota(Examen propia, double? vecinos)
        => propia.Nota is not { } n ? vecinos : vecinos is not { } v ? n : (n * propia.N + v * PesoVecinos) / (propia.N + PesoVecinos);

    /// <summary>Lo que dice un metodo. Null si no aplica o si dice puros ceros de algo que si se vende.</summary>
    private static double[]? Predecir(PronosticoMetodo m, double[] entreno, int h)
        => PronosticoCalculo.Intentar(m, entreno, h).P is { } p && (p.Any(v => v > 0) || entreno.All(v => v <= 0)) ? p : null;

    /// <summary>"Holt, Theta y ARIMA".</summary>
    public static string Nombres(IReadOnlyList<string> de)
    {
        var n = de.Select(i => PronosticoMetodos.De(i)?.Corto ?? i).ToList();
        return n.Count < 2 ? string.Concat(n) : string.Join(", ", n.Take(n.Count - 1)) + " y " + n[^1];
    }
}

/// <summary>Una simulacion a ciegas: lo que cada metodo dijo de los meses escondidos.</summary>
/// <param name="Visto">La historia que vieron los metodos.</param>
/// <param name="Aprende">Desde que mes de <paramref name="Visto"/> aprendieron.</param>
/// <param name="Real">Lo que paso en los meses escondidos.</param>
public sealed record SimulacionCiega(double[] Visto, int Aprende, double[] Real, IReadOnlyList<CiegaMetodo> Metodos);

/// <param name="P">Lo que dijo de los meses escondidos. Null si no aplica.</param>
/// <param name="Nota">Como quedo ajustado o, si no aplica, por que.</param>
public sealed record CiegaMetodo(string Id, double[]? P, string Nota);

public static class PronosticoCiegas
{
    public const int MinimoOculto = 3, MaximoOculto = 24;
    /// <summary>Meses que tienen que quedar a la vista.</summary>
    public const int MinimoVisto = 14;

    /// <summary>Cuantos meses se pueden esconder de una historia. 0 si es muy corta para simular.</summary>
    public static int Tope(int meses) => meses - MinimoVisto is var t && t < MinimoOculto ? 0 : Math.Min(t, MaximoOculto);

    /// <summary>Esconde los ultimos meses, cada metodo los adivina y se suma la mezcla de los mejores.</summary>
    /// <param name="vecinos">La nota de los demas articulos, medida con los mismos meses escondidos. Null si no hay con quien comparar.</param>
    public static SimulacionCiega Simular(double[] y, IReadOnlyList<PronosticoMetodo> metodos, int anios, int oculto, double?[]? vecinos = null)
    {
        var corte = y.Length - oculto;
        // Desde aqui nadie vuelve a ver la historia completa, salvo para devolver lo que paso.
        var visto = y[..corte];
        var entreno = PronosticoCalculo.Entreno(visto, anios) ?? visto;
        var l = new List<CiegaMetodo>(metodos.Count + 1);
        foreach (var m in metodos)
        {
            var (p, nota, _) = PronosticoCalculo.Intentar(m, entreno, oculto);
            l.Add(new(m.Id, p, nota));
        }
        var mezcla = PronosticoMezcla.Mezclar(visto, metodos, anios, oculto, PronosticoMezcla.Examinar(visto, metodos, anios), vecinos ?? new double?[metodos.Count]);
        l.Insert(0, mezcla is null ? new(PronosticoMezcla.Id, null, "Falta historia para saber cu\u00e1les mezclar") : new(PronosticoMezcla.Id, mezcla.P, PronosticoMezcla.Nombres(mezcla.De)));
        return new(visto, corte - entreno.Length, y[corte..], l);
    }

    /// <summary>La nota de los articulos que mas venden, escondiendo los mismos meses.</summary>
    public static double?[] Vecinos(IEnumerable<(string Articulo, double[] Y)> articulos, IReadOnlyList<PronosticoMetodo> metodos, int anios, int oculto, CancellationToken ct = default)
    {
        var mas = articulos.Where(a => a.Y.Length - oculto > 0).Select(a => (a.Articulo, Visto: a.Y[..^oculto])).Select(a => (a.Articulo, a.Visto, Peso: PronosticoMezcla.Peso(a.Visto)))
            .Where(a => PronosticoMezcla.Alcanza(a.Visto.Length)).OrderByDescending(a => a.Peso).ThenBy(a => a.Articulo, StringComparer.Ordinal).Take(PronosticoMezcla.MaximoVecinos).ToList();
        var notas = new Examen[mas.Count][];
        Parallel.For(0, mas.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 4), CancellationToken = ct }, i => notas[i] = PronosticoMezcla.Examinar(mas[i].Visto, metodos, anios));
        return PronosticoMezcla.Vecinos(mas.Select((a, i) => (a.Articulo, a.Peso, notas[i])), metodos.Count);
    }

    /// <summary>Que tan inclinado quedo: positivo si se pasa, negativo si se queda corto (en % de lo vendido).</summary>
    public static double? Sesgo(double[] real, double[] p)
    {
        double s = 0, r = 0;
        for (var i = 0; i < real.Length; i++) { s += p[i] - real[i]; r += real[i]; }
        return r > 0 ? s / r * 100 : null;
    }
}
