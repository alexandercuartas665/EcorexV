namespace Ecorex.Application.Pronosticos;

/// <summary>Una senal y cuanto pesa en las correcciones del modelo propio (de cada 100).</summary>
public sealed record PronosticoSenal(string Nombre, double Peso);

/// <summary>
/// El modelo propio (ola 7, ADR-0239; nota 16 del vault): arboles de decision que se suman (gradient boosting), los mismos de
/// la maqueta. Los demas metodos miran un articulo a la vez; este mira todos los de la empresa y aprende en que casos el
/// promedio de los metodos conocidos se equivoca. Funciones puras: sin base de datos, sin estado y solo con los datos que
/// recibe, que son los de una sola empresa.
/// </summary>
public static class PronosticoPropio
{
    public const string Id = "prop";

    /// <summary>Las senales en que se puede fijar, en el orden en que entran a los arboles.</summary>
    public static readonly IReadOnlyList<string> Senales =
    [
        "Promedio de los métodos", "Últimos 3 meses", "Último mes", "Mismo mes del año pasado", "Mismo mes, hace dos años",
        "Lo que hacen todos ese mes", "Si viene subiendo o bajando", "Meses sin ventas", "Qué tan irregular es", "Qué tan lejos está el mes",
        "Holt-Winters", "Tendencia con temporada"
    ];

    /// <summary>Los metodos que promedia como punto de partida.</summary>
    private static readonly string[] Base = ["mm", "ses", "holt", "hw", "cro", "sn", "reg"];
    private const int H = 12, Rondas = 80, Hondo = 3, Cortes = 10, Examen = 12, Minimo = 18;
    private const double Paso = 0.1, Tope = 1.5;
    /// <summary>Con menos ejemplos que estos no se entrena: aprenderia ruido.</summary>
    public const int MinimoEjemplos = 60;
    /// <summary>Por debajo de estos articulos, lo normal es que todavia no gane (nota 16).</summary>
    public const int PocosArticulos = 50;
    /// <summary>Con cuantos articulos, los que mas venden, aprende. Mas no cabe en un calculo de cada noche.</summary>
    public const int MaximoArticulos = 400;

    /// <summary>
    /// Lo que aprendio. <see cref="NoAlcanza"/> es null si si pudo entrenar. <see cref="Curva"/>: error en el examen (de cada
    /// 100) al empezar y despues de cada ronda. <see cref="Rondas"/>: cuantas sirvieron; despues empezaba a memorizar.
    /// </summary>
    public sealed class Entrenado
    {
        internal Arbol[] Arboles = [];
        internal double[] Perfil = [];
        public int Articulos { get; init; }
        public int Meses { get; init; }
        public int Ejemplos { get; init; }
        public int Rondas { get; init; }
        public double[] Curva { get; init; } = [];
        public IReadOnlyList<PronosticoSenal> Importancia { get; init; } = [];
        public string? NoAlcanza { get; init; }
        internal int Anios;

        /// <summary>Lo que dice para los proximos meses. Null si el articulo no tiene un anio con ventas.</summary>
        /// <param name="y">La historia ya recortada: nunca ve lo escondido.</param>
        /// <param name="proximo">Mes del anio (0 = enero) del primer mes que se predice.</param>
        public double[]? Predecir(double[] y, int h, int proximo)
        {
            if (NoAlcanza is not null || Leer(y[Math.Max(0, y.Length - Anios * 12)..]) is not { } s) { return null; }
            var p = new double[h];
            for (var k = 0; k < h; k++)
            {
                var kk = k % H;
                var x = Fila(s, kk, Perfil[(proximo + k) % 12]);
                var c = 0d;
                foreach (var a in Arboles) { c += Paso * a.Cae(x); }
                p[k] = Math.Max(0, s.B[kk] + c * s.L);
            }
            return p;
        }
    }

    /// <summary>Entrena con todos los articulos. Cada serie termina el mismo mes, justo antes de <paramref name="proximo"/>.</summary>
    /// <param name="series">Lo que se puede ver de cada articulo: lo escondido ya se quito.</param>
    /// <param name="proximo">Mes del anio (0 = enero) que sigue al ultimo mes de todas las series.</param>
    public static Entrenado Entrenar(IReadOnlyList<double[]> series, int proximo, int anios, CancellationToken ct = default)
    {
        var xs = series.Select(y => y[Math.Max(0, y.Length - anios * 12)..]).Where(y => y.Length >= Minimo).ToList();
        var cache = new Dictionary<(int, int), Parte?>[xs.Count];
        for (var i = 0; i < cache.Length; i++) { cache[i] = []; }
        var tr = Muestras(xs, cache, proximo, Examen, ct);
        var tot = Muestras(xs, cache, proximo, 0, ct);
        var meses = xs.Sum(y => y.Length);
        if (tr.X.Count < MinimoEjemplos)
        {
            return new Entrenado { Articulos = xs.Count, Meses = meses, Ejemplos = tot.X.Count, NoAlcanza = "Hay muy poca historia para entrenar: necesita al menos 3 años en varios artículos", Anios = anios };
        }

        // Examen interno: el ultimo anio que se puede ver decide cuantas rondas aprende, para que no memorice.
        var ex = new List<(double[] X, double B, double L, double R)>();
        var pf = tr.Perfil;
        foreach (var y in xs.Where(y => y.Length >= Examen + Minimo))
        {
            if (Leer(y[..^Examen]) is not { } s) { continue; }
            for (var k = 0; k < Examen; k++) { ex.Add((Fila(s, k, pf[Mod(proximo - Examen + k)]), s.B[k], s.L, y[y.Length - Examen + k])); }
        }
        var corr = new double[ex.Count];
        var den = ex.Sum(e => e.R) is > 0 and var d ? d : 1;
        double Mide()
        {
            var e = 0d;
            for (var i = 0; i < ex.Count; i++) { e += Math.Abs(ex[i].R - Math.Max(0, ex[i].B + corr[i] * ex[i].L)); }
            return e / den * 100;
        }
        var curva = new List<double> { Mide() };
        var mejor = 0;
        Entrena(tr, Rondas, a =>
        {
            for (var i = 0; i < ex.Count; i++) { corr[i] += Paso * a.Cae(ex[i].X); }
            curva.Add(Mide());
            if (curva[^1] < curva[mejor]) { mejor = curva.Count - 1; }
        }, ct);

        var (arboles, imp) = mejor > 0 ? Entrena(tot, mejor, null, ct) : ([], new double[Senales.Count]);
        var suma = imp.Sum() is > 0 and var si ? si : 1;
        return new Entrenado
        {
            Arboles = [.. arboles],
            Perfil = tot.Perfil,
            Articulos = xs.Count,
            Meses = meses,
            Ejemplos = tot.X.Count,
            Rondas = mejor,
            Curva = [.. curva.Select(v => Math.Round(v, 2))],
            Importancia = [.. imp.Select((v, j) => new PronosticoSenal(Senales[j], Math.Round(v / suma * 100, 1))).OrderByDescending(x => x.Peso)],
            Anios = anios
        };
    }

    // ---- Lo que se sabe de un articulo en un momento ----

    internal sealed record Parte(double L, double[] B, double[] U, double M3, double Ult, double[]? A, double La, double Tr, double Z, double V, double[]? Hw, double[]? Reg);

    internal static Parte? Leer(double[] y)
    {
        var n = y.Length;
        if (n < 12) { return null; }
        var u = y[^12..];
        var l = u.Average();
        if (!(l > 0)) { return null; }
        var b = new double[H];
        var c = 0;
        double[]? hw = null, reg = null;
        foreach (var id in Base)
        {
            if (PronosticoMetodos.De(id) is not { } m || PronosticoCalculo.Intentar(m, y, H).P is not { } p) { continue; }
            c++;
            for (var i = 0; i < H; i++) { b[i] += p[i]; }
            if (id == "hw") { hw = p; } else if (id == "reg") { reg = p; }
        }
        if (c == 0) { return null; }
        for (var i = 0; i < H; i++) { b[i] /= c; }
        var v = u.Sum(q => Math.Abs(q - l));
        var a = n >= 24 ? y[^24..^12] : null;
        var la = a?.Average() ?? 0;
        return new(l, b, u, y[^3..].Average() / l, y[^1] / l, la > 0 ? a : null, la, la > 0 ? Math.Clamp((l - la) / l, -1, 2) : 0, y.Count(q => q == 0) / (double)n, v / 12 / l, hw, reg);
    }

    internal static double[] Fila(Parte s, int k, double grupo)
    {
        var t = k % 12;
        var l = s.L;
        return [s.B[t] / l, s.M3, s.Ult, s.U[t] / l, s.A is { } a ? a[t] / s.La : s.U[t] / l, grupo, s.Tr, s.Z, s.V, (k + 1) / 12d, (s.Hw?[t] ?? s.B[t]) / l, (s.Reg?[t] ?? s.B[t]) / l];
    }

    private static int Mod(int m) => ((m % 12) + 12) % 12;

    /// <summary>Como se comportan todos los articulos cada mes del anio, contra su propio nivel.</summary>
    /// <param name="proximo">Mes del anio que sigue al ultimo de las series.</param>
    private static double[] Perfil(IEnumerable<double[]> ys, int proximo)
    {
        var s = new double[12];
        var c = new int[12];
        foreach (var y in ys)
        {
            var u = y[Math.Max(0, y.Length - 36)..];
            var l = u.Length == 0 ? 0 : u.Average();
            if (!(l > 0)) { continue; }
            for (var i = 0; i < u.Length; i++) { var mk = Mod(proximo - u.Length + i); s[mk] += u[i] / l; c[mk]++; }
        }
        return [.. s.Select((v, i) => c[i] > 0 ? v / c[i] : 1)];
    }

    private sealed record Datos(List<double[]> X, List<double> Y, double[] Perfil);

    /// <param name="hasta">Cuantos meses finales no se pueden usar como respuesta.</param>
    private static Datos Muestras(List<double[]> xs, Dictionary<(int, int), Parte?>[] cache, int proximo, int hasta, CancellationToken ct)
    {
        var cortadas = xs.Select(y => hasta > 0 ? y[..Math.Max(0, y.Length - hasta)] : y).ToList();
        var fin = Mod(proximo - hasta);
        var pf = Perfil(cortadas, fin);
        var porArticulo = new (List<double[]> X, List<double> Y)[xs.Count];
        Parallel.For(0, xs.Count, new ParallelOptions { MaxDegreeOfParallelism = Math.Clamp(Environment.ProcessorCount / 2, 1, 4), CancellationToken = ct }, i =>
        {
            var y = cortadas[i];
            var n = y.Length;
            var x = new List<double[]>();
            var r = new List<double>();
            if (hasta > 0 && xs[i].Length < Examen + Minimo) { porArticulo[i] = (x, r); return; }
            for (var o = n - 1; o >= 12; o -= 4)
            {
                Parte? s;
                lock (cache[i]) { if (!cache[i].TryGetValue((o, 0), out s)) { s = null; } }
                if (s is null)
                {
                    s = Leer(y[..o]);
                    lock (cache[i]) { cache[i][(o, 0)] = s; }
                }
                if (s is null) { continue; }
                for (var k = 0; k < H && o + k < n; k += o + 5 < n ? 2 : 1)
                {
                    x.Add(Fila(s, k, pf[Mod(fin - n + o + k)]));
                    r.Add(Math.Clamp((y[o + k] - s.B[k]) / s.L, -Tope, Tope));
                }
            }
            porArticulo[i] = (x, r);
        });
        return new([.. porArticulo.SelectMany(p => p.X)], [.. porArticulo.SelectMany(p => p.Y)], pf);
    }

    // ---- Los arboles ----

    internal sealed class Arbol
    {
        public int J = -1;
        public double C, Hoja;
        public Arbol? Izq, Der;
        public double Cae(double[] x)
        {
            var a = this;
            while (a.J >= 0) { a = x[a.J] < a.C ? a.Izq! : a.Der!; }
            return a.Hoja;
        }
    }

    private static (List<Arbol> Arboles, double[] Imp) Entrena(Datos d, int rondas, Action<Arbol>? ver, CancellationToken ct)
    {
        var n = d.X.Count;
        var f = Senales.Count;
        var cortes = new double[f][];
        for (var j = 0; j < f; j++)
        {
            var v = d.X.Select(x => x[j]).Order().ToArray();
            var o = new List<double>();
            for (var i = 1; i < Cortes; i++) { var q = v[(int)Math.Floor(v.Length * i / (double)Cortes)]; if (o.Count == 0 || o[^1] != q) { o.Add(q); } }
            cortes[j] = [.. o];
        }
        var bins = new int[f][];
        for (var j = 0; j < f; j++)
        {
            bins[j] = new int[n];
            for (var i = 0; i < n; i++) { var b = 0; while (b < cortes[j].Length && d.X[i][j] >= cortes[j][b]) { b++; } bins[j][i] = b; }
        }
        var r = d.Y.ToArray();
        var ids = Enumerable.Range(0, n).ToArray();
        var imp = new double[f];
        var mn = Math.Max(8, (int)Math.Round(n / 40d));
        var arboles = new List<Arbol>(rondas);
        for (var k = 0; k < rondas; k++)
        {
            ct.ThrowIfCancellationRequested();
            var a = Crece(bins, cortes, r, ids, Hondo, imp, mn);
            arboles.Add(a);
            for (var i = 0; i < n; i++) { r[i] -= Paso * a.Cae(d.X[i]); }
            ver?.Invoke(a);
        }
        return (arboles, imp);
    }

    private static Arbol Crece(int[][] bins, double[][] cortes, double[] r, int[] ids, int hondo, double[] imp, int mn)
    {
        var n = ids.Length;
        var s = 0d;
        foreach (var i in ids) { s += r[i]; }
        if (hondo == 0 || n < mn * 2) { return new Arbol { Hoja = s / (n + 5) }; }
        double bg = 0, p0 = s * s / (n + 5);
        int bj = -1, bb = 0;
        for (var j = 0; j < cortes.Length; j++)
        {
            var kk = cortes[j].Length + 1;
            var sb = new double[kk];
            var cb = new int[kk];
            foreach (var i in ids) { var b = bins[j][i]; sb[b] += r[i]; cb[b]++; }
            double sl = 0;
            var cl = 0;
            for (var b = 0; b < kk - 1; b++)
            {
                sl += sb[b];
                cl += cb[b];
                if (cl < mn || n - cl < mn) { continue; }
                var g = sl * sl / (cl + 5) + (s - sl) * (s - sl) / (n - cl + 5) - p0;
                if (g > bg) { (bg, bj, bb) = (g, j, b); }
            }
        }
        if (bj < 0) { return new Arbol { Hoja = s / (n + 5) }; }
        imp[bj] += bg;
        var izq = ids.Where(i => bins[bj][i] <= bb).ToArray();
        var der = ids.Where(i => bins[bj][i] > bb).ToArray();
        return new Arbol { J = bj, C = cortes[bj][bb], Izq = Crece(bins, cortes, r, izq, hondo - 1, imp, mn), Der = Crece(bins, cortes, r, der, hondo - 1, imp, mn) };
    }
}
