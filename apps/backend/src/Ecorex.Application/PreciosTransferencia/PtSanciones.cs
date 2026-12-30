using System.Globalization;
using Ecorex.Domain.Entities;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Opciones del ano sobre lo que pasa despues de presentar, por validar con la firma.</summary>
/// <param name="AniosCorreccion">Anos para corregir, desde el vencimiento.</param>
/// <param name="MesesRequerimiento">Meses para responder un requerimiento, desde su notificacion.</param>
/// <param name="Reduccion">Reduccion de la sancion al subsanar a tiempo, en %.</param>
/// <param name="UmbralMenor">Operaciones, en UVT, bajo las que rige el tope menor por omision.</param>
public sealed record PtOpcionesDespues(int AniosCorreccion = 3, int MesesRequerimiento = 3, decimal Reduccion = 50m, decimal UmbralMenor = 80_000m)
{
    public static PtOpcionesDespues De(PtParametroAnio p) => new(p.AniosCorreccion ?? 3, p.MesesRequerimiento ?? 3, p.ReduccionSancion ?? 50m, p.UmbralTopeMenor ?? 80_000m);
}

/// <summary>Conducta del art. 260-11.</summary>
/// <param name="Tarifa">Clave de la tarifa. En la extemporaneidad, el prefijo de sus dos tramos.</param>
/// <param name="Reducible">Admite la reduccion por subsanar antes del requerimiento, el pliego o la resolucion.</param>
public sealed record PtConducta(string Clave, string Nombre, string Tarifa, bool Reducible = false, string? TopeMenor = null)
{
    public bool Extemporanea => Clave.EndsWith('1');
    public bool Declaracion => Clave[0] == 'B';
}

/// <param name="Limite">El tope que limito el valor; null si no llego a ninguno.</param>
public sealed record PtSancionResultado(decimal Valor, IReadOnlyList<string> Pasos, string? Limite);

/// <summary>Exposicion a la sancion del art. 260-11 del Estatuto Tributario. Calculo puro; no es una liquidacion oficial.</summary>
public static class PtSanciones
{
    private static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");

    public static readonly IReadOnlyList<PtConducta> Conductas =
    [
        new("B1", "Declaraci\u00f3n informativa presentada tarde", "b1"),
        new("B2", "Declaraci\u00f3n informativa con inconsistencias", "b2", true),
        new("B3", "Declaraci\u00f3n informativa que omite operaciones", "b3", true, "b3TopeMenor"),
        new("B4", "Declaraci\u00f3n informativa que omite operaciones con no cooperantes", "b3Jnc", true),
        new("B5", "Declaraci\u00f3n informativa sin presentar, tras emplazamiento", "b5"),
        new("A1", "Documentaci\u00f3n presentada tarde", "a1"),
        new("A2", "Documentaci\u00f3n con inconsistencias", "a2", true),
        new("A3", "Documentaci\u00f3n sin presentar", "a3"),
        new("A3J", "Documentaci\u00f3n sin presentar, con no cooperantes", "a3Jnc"),
        new("A4", "Documentaci\u00f3n que omite operaciones", "a4", true, "a4TopeMenor"),
        new("A5", "Documentaci\u00f3n que omite operaciones con no cooperantes", "a4Jnc", true),
        new("A7", "Correcci\u00f3n de la documentaci\u00f3n antes de requerimiento o pliego", "a7"),
        new("A7P", "Correcci\u00f3n de la documentaci\u00f3n despu\u00e9s de requerimiento o pliego", "a7Post"),
    ];

    public static PtConducta De(string clave) => Conductas.First(c => c.Clave == clave);

    /// <summary>Conducta y reduccion que corresponden a corregir una obligacion presentada (RN-PT-107).</summary>
    public static (PtConducta Conducta, bool Reducida) DeCorreccion(PtObligacion o, PtSituacion s)
        => o == PtObligacion.DI ? (De("B2"), s == PtSituacion.Voluntaria) : (De(s == PtSituacion.Voluntaria ? "A7" : "A7P"), false);

    /// <summary>Valor de las operaciones; en un prestamo cuenta el principal.</summary>
    public static decimal Base(IEnumerable<(string Tipo, decimal Monto, decimal? Principal)> ops) => ops.Sum(o => PtSujecion.Tipo(o.Tipo)?.EsPrestamo == true ? o.Principal ?? o.Monto : o.Monto);

    /// <summary>Meses calendario o fraccion.</summary>
    public static int Meses(DateOnly desde, DateOnly hasta)
    {
        var n = Math.Max(0, (hasta.Year - desde.Year) * 12 + hasta.Month - desde.Month - 1);
        while (desde.AddMonths(n) < hasta) { n++; }
        return n;
    }

    /// <param name="valor">Valor de las operaciones a que se refiere la conducta.</param>
    /// <param name="total">Total de operaciones del ano: decide el tope menor por omision.</param>
    public static PtSancionResultado Calcular(PtReglas r, PtConducta c, decimal valor, decimal total, DateOnly? vence, DateOnly? presentada, bool reducida)
    {
        var pasos = new List<string>();
        string? limite = null;
        decimal T(string clave) => r.Tarifas[clave];
        string Uvt(decimal n) => $"{n.ToString("N0", Co)} UVT";
        decimal Con(decimal v, decimal topeUvt, string nombre)
        {
            var tope = topeUvt * r.UvtSancion;
            pasos.Add($"Tope {nombre}: {Uvt(topeUvt)} = {PtEmisionReglas.Pesos(tope)}");
            if (v <= tope) { return v; }
            limite = $"{nombre} de {Uvt(topeUvt)}";
            return tope;
        }

        pasos.Add($"Base: {PtEmisionReglas.Pesos(valor)}");
        decimal s;
        if (c.Extemporanea)
        {
            if (vence is not DateOnly v || presentada is not DateOnly p) { return new(0, [vence is null ? "Escriba la fecha en que venc\u00eda y la fecha en que se present\u00f3" : "Escriba la fecha en que se present\u00f3"], null); }
            if (p <= v) { return new(0, [$"Venc\u00eda el {v:dd/MM/yyyy} y se present\u00f3 el {p:dd/MM/yyyy}: sin retraso"], null); }
            var dias = PtCalendario.HabilesEntre(v, p, r.Festivos);
            if (dias <= 5)
            {
                pasos.Add($"Retraso de {dias} d\u00eda(s) h\u00e1bil(es), hasta 5: {T(c.Tarifa + "Corta").ToString("0.####", Co)} %");
                s = Con(valor * T(c.Tarifa + "Corta") / 100, T(c.Tarifa + "CortaTope"), "hasta 5 d\u00edas");
            }
            else
            {
                var meses = Meses(v, p);
                pasos.Add($"Retraso de {dias} d\u00edas h\u00e1biles: {meses} mes(es) o fracci\u00f3n al {T(c.Tarifa + "Larga").ToString("0.####", Co)} % por mes");
                s = Con(valor * T(c.Tarifa + "Larga") / 100 * meses, T(c.Tarifa + "LargaTope") * meses, $"de {meses} mes(es)");
                s = Con(s, T(c.Tarifa + "LargaTotal"), "total");
            }
        }
        else
        {
            pasos.Add($"Tarifa: {T(c.Tarifa).ToString("0.####", Co)} %");
            var menor = c.TopeMenor is not null && r.EnUvt(total) < r.Despues.UmbralMenor;
            if (c.TopeMenor is not null) { pasos.Add($"Las operaciones del a\u00f1o {(menor ? "no llegan" : "llegan")} a {Uvt(r.Despues.UmbralMenor)}: rige el tope {(menor ? "menor" : "mayor")}"); }
            s = Con(valor * T(c.Tarifa) / 100, T(c.TopeMenor is null ? Tope(c.Tarifa) : menor ? c.TopeMenor : c.TopeMenor.Replace("Menor", "Mayor")), "de la conducta");
        }
        var minima = r.SancionMinima * r.UvtSancion;
        if (s < minima)
        {
            pasos.Add($"Sanci\u00f3n m\u00ednima: {Uvt(r.SancionMinima)} = {PtEmisionReglas.Pesos(minima)}");
            (s, limite) = (minima, "m\u00ednima");
        }
        if (reducida && c.Reducible)
        {
            pasos.Add($"Reducci\u00f3n del {r.Despues.Reduccion.ToString("0.##", Co)} % por subsanar a tiempo");
            s *= 1 - r.Despues.Reduccion / 100;
        }
        s = Math.Round(s / 1000, MidpointRounding.AwayFromZero) * 1000;
        pasos.Add($"Resultado, a miles: {PtEmisionReglas.Pesos(s)}");
        return new(s, pasos, limite);
    }

    private static string Tope(string tarifa) => tarifa == "b3Jnc" ? "b3TopeJnc" : tarifa + "Tope";
}
