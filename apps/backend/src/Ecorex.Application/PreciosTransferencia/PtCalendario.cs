namespace Ecorex.Application.PreciosTransferencia;

/// <summary>
/// Calculo puro de fechas y NIT de Precios de Transferencia (ADR-0264). No conoce cifras legales: recibe los festivos
/// y los ordinales de los parametros del ano. Reglas RN-PT-20 a 23 y RN-PT-30.
/// </summary>
public static class PtCalendario
{
    /// <summary>RN-PT-22: lunes a viernes que no sea festivo.</summary>
    public static bool EsHabil(DateOnly d, IReadOnlySet<DateOnly> festivos)
        => d.DayOfWeek is not (DayOfWeek.Saturday or DayOfWeek.Sunday) && !festivos.Contains(d);

    /// <summary>N-esimo dia habil del mes; null si el mes no tiene tantos dias habiles.</summary>
    public static DateOnly? NHabil(int anio, int mes, int n, IReadOnlySet<DateOnly> festivos)
    {
        if (n < 1) { return null; }
        var k = 0;
        for (var d = new DateOnly(anio, mes, 1); d.Month == mes; d = d.AddDays(1))
        {
            if (EsHabil(d, festivos) && ++k == n) { return d; }
        }
        return null;
    }

    /// <summary>Dias habiles despues de <paramref name="desde"/> y hasta <paramref name="hasta"/> inclusive.</summary>
    public static int HabilesEntre(DateOnly desde, DateOnly hasta, IReadOnlySet<DateOnly> festivos)
    {
        var n = 0;
        for (var d = desde.AddDays(1); d <= hasta; d = d.AddDays(1)) { if (EsHabil(d, festivos)) { n++; } }
        return n;
    }

    /// <summary>Suma dias habiles; con <paramref name="n"/> negativo resta (hito RUT/IFE, RN-PT-23).</summary>
    public static DateOnly SumarHabiles(DateOnly d, int n, IReadOnlySet<DateOnly> festivos)
    {
        var paso = Math.Sign(n);
        for (var k = 0; k < Math.Abs(n);)
        {
            d = d.AddDays(paso);
            if (EsHabil(d, festivos)) { k++; }
        }
        return d;
    }

    /// <summary>RN-PT-20: el digito 1 vence en el dia habil inicial y el 0 nueve dias habiles despues.</summary>
    public static int OrdinalPorDigito(int digito, int diaHabilInicial) => diaHabilInicial + ((digito + 9) % 10);

    /// <summary>Ultimo digito del NIT SIN digito de verificacion; null si no trae digitos.</summary>
    public static int? UltimoDigito(string? nit)
    {
        var s = SoloDigitos(nit);
        return s.Length == 0 ? null : s[^1] - '0';
    }

    /// <summary>Vencimiento de DI, informe local y maestro.</summary>
    public static DateOnly? Vencimiento(int digito, int anioGravable, int mes, int diaHabilInicial, IReadOnlySet<DateOnly> festivos)
        => NHabil(anioGravable + 1, mes, OrdinalPorDigito(digito, diaHabilInicial), festivos);

    /// <summary>RN-PT-21: vencimiento del informe pais por pais, en diciembre del ano siguiente.</summary>
    public static DateOnly? VencimientoCbc(int anioGravable, int diaHabil, IReadOnlySet<DateOnly> festivos)
        => NHabil(anioGravable + 1, 12, diaHabil, festivos);

    private static readonly int[] PesosDv = [3, 7, 13, 17, 19, 23, 29, 37, 41, 43, 47, 53, 59, 67, 71];

    /// <summary>Digito de verificacion (modulo 11 de la DIAN, RN-PT-30); null si el NIT no es valido.</summary>
    public static int? DigitoVerificacion(string? nit)
    {
        var s = SoloDigitos(nit);
        if (s.Length is 0 or > 15) { return null; }
        var suma = 0;
        for (var i = 0; i < s.Length; i++) { suma += (s[^(i + 1)] - '0') * PesosDv[i]; }
        var r = suma % 11;
        return r > 1 ? 11 - r : r;
    }

    /// <summary>
    /// Festivos de Colombia de un ano (Ley 51 de 1983): fijos, trasladados al lunes y los que dependen de la Pascua.
    /// Es una PROPUESTA para un ano nuevo: la firma la verifica y la aprueba como cualquier parametro.
    /// </summary>
    public static IReadOnlyList<DateOnly> FestivosColombia(int anio)
    {
        var pascua = Pascua(anio);
        var set = new SortedSet<DateOnly>
        {
            new(anio, 1, 1), new(anio, 5, 1), new(anio, 7, 20), new(anio, 8, 7), new(anio, 12, 8), new(anio, 12, 25),
            pascua.AddDays(-3), pascua.AddDays(-2),
            // Ascension, Corpus Christi y Sagrado Corazon ya caen en lunes con estos desplazamientos.
            pascua.AddDays(43), pascua.AddDays(64), pascua.AddDays(71),
        };
        foreach (var (mes, dia) in new[] { (1, 6), (3, 19), (6, 29), (8, 15), (10, 12), (11, 1), (11, 11) })
        {
            set.Add(LunesSiguiente(new DateOnly(anio, mes, dia)));
        }
        return set.ToList();
    }

    private static DateOnly LunesSiguiente(DateOnly d) => d.AddDays(((int)DayOfWeek.Monday - (int)d.DayOfWeek + 7) % 7);

    /// <summary>Domingo de Pascua (calendario gregoriano, algoritmo de Meeus).</summary>
    private static DateOnly Pascua(int y)
    {
        int a = y % 19, b = y / 100, c = y % 100, d = b / 4, e = b % 4, f = (b + 8) / 25, g = (b - f + 1) / 3;
        int h = (19 * a + b - d - g + 15) % 30, i = c / 4, k = c % 4, l = (32 + 2 * e + 2 * i - h - k) % 7;
        int m = (a + 11 * h + 22 * l) / 451, n = h + l - 7 * m + 114;
        return new DateOnly(y, n / 31, n % 31 + 1);
    }

    private static string SoloDigitos(string? s) => string.Concat((s ?? string.Empty).Where(char.IsAsciiDigit));
}
