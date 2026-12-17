using System.Globalization;

namespace Ecorex.Application.Forms.Calc;

/// <summary>Columna de una tabla tal como se imprime: <see cref="WidthPercent"/> es su parte del ancho de la hoja.</summary>
public sealed record FormGridPrintColumn(FormGridColumn Column, decimal WidthPercent)
{
    /// <summary>Ancho listo para CSS ("12.5%"), siempre con punto decimal.</summary>
    public string CssWidth => WidthPercent.ToString("0.##", CultureInfo.InvariantCulture) + "%";

    /// <summary>Numero con formato: en papel no se parte a mitad de cifra.</summary>
    public bool IsNumeric => Column.Format is "currency" or "integer" or "decimal" or "percent";
}

/// <summary>
/// Reparto de una tabla (GridDetail) en el documento impreso. En papel no hay desplazamiento horizontal: los anchos
/// en px que la columna declara para la pantalla se usan como PROPORCION, asi la tabla siempre cabe en la hoja. Antes
/// de repartir, cada columna asegura el ancho de su palabra mas larga, para no partir palabras ni cifras.
/// </summary>
public static class FormGridPrintLayout
{
    /// <summary>Desde cuantas columnas la tabla ocupa todo el ancho de la hoja (con el titulo del campo encima).</summary>
    public const int FullWidthFrom = 6;

    // Medidas de referencia en px para la letra de 9px del impreso (A4 vertical con margenes normales).
    private const decimal AnchoHoja = 700m;
    private const decimal AnchoJuntoAlTitulo = 460m;
    private const decimal PxPorLetra = 5.3m;
    private const decimal PxRelleno = 8m;
    private const int MaxLetras = 16;   // un correo o un enlace si se parte

    /// <summary>Columnas que se imprimen (sin las marcadas "printHidden"), con su parte del ancho.
    /// <paramref name="textos"/> da los valores YA FORMATEADOS de una columna (null = solo cuenta el encabezado).</summary>
    public static IReadOnlyList<FormGridPrintColumn> Columns(string? optionsJson,
        Func<FormGridColumn, IEnumerable<string?>>? textos = null)
    {
        var cols = FormGridCalculator.ParseColumns(optionsJson).Where(c => !c.PrintHidden).ToList();
        if (cols.Count == 0) { return Array.Empty<FormGridPrintColumn>(); }

        var hoja = cols.Count >= FullWidthFrom ? AnchoHoja : AnchoJuntoAlTitulo;
        decimal total = cols.Sum(Weight);
        var ideal = cols.Select(c => Weight(c) * hoja / total).ToList();
        var minimo = cols.Select(c => MinWidth(c, textos?.Invoke(c))).ToList();

        // Cada columna recibe su minimo y lo que sobra se reparte entre las que querian mas. Si todos los minimos
        // caben en su ideal, el resultado es exactamente el ideal.
        var sobra = Math.Max(0m, hoja - minimo.Sum());
        var falta = ideal.Select((w, i) => Math.Max(0m, w - minimo[i])).ToList();
        var totalFalta = falta.Sum();
        var ancho = minimo.Select((m, i) => m + (totalFalta > 0 ? sobra * falta[i] / totalFalta : 0m)).ToList();
        var suma = ancho.Sum();
        return cols.Select((c, i) => new FormGridPrintColumn(c, Math.Round(ancho[i] * 100m / suma, 2))).ToList();
    }

    private static decimal MinWidth(FormGridColumn c, IEnumerable<string?>? textos)
    {
        // Una cifra con formato ("$ 33,880") cuenta entera; un texto, por su palabra mas larga.
        var cifra = c.Format is "currency" or "integer" or "decimal" or "percent";
        var letras = (textos ?? Array.Empty<string?>()).Select(t => cifra ? t?.Length ?? 0 : LongestWord(t))
            .Append(LongestWord(c.Label)).Max();
        return Math.Min(letras, MaxLetras) * PxPorLetra + PxRelleno;
    }

    private static int LongestWord(string? s)
        => string.IsNullOrWhiteSpace(s) ? 0 : s.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Max(w => w.Length);

    // Sin ancho declarado: los mismos valores por tipo que usa la tabla en pantalla.
    private static int Weight(FormGridColumn c)
        => c.Width ?? (c.IsActivities ? 260 : c.Calc is not null ? 110 : c.IsSelect ? 130 : c.IsSeq ? 46 : 100);
}
