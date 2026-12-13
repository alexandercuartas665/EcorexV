using System.Globalization;
using System.Text.RegularExpressions;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// Interpreta lo que una persona teclea (o lee con el lector) como NUMERO de tarea. Los numeros se guardan como
/// "T" + 5 digitos ("T01258"), pero en la practica se buscan como "1258", "001258", "t1258" o con el sufijo de la
/// cotizacion impresa ("T01258-1"): todas apuntan a la misma tarea.
/// </summary>
public static partial class TaskNumberText
{
    /// <summary>Numero canonico ("T01258"), o null si el texto no parece un numero de tarea.</summary>
    public static string? Canonical(string? text)
    {
        var m = NumberRegex().Match(text ?? string.Empty);
        if (!m.Success) { return null; }
        var n = long.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture);
        return n == 0 ? null : TaskItemService.SequencePrefix + n.ToString("D" + TaskItemService.SequencePadding, CultureInfo.InvariantCulture);
    }

    // T opcional + ceros de relleno + hasta 9 digitos + sufijo "-n" opcional (consecutivo de cotizacion).
    [GeneratedRegex(@"^\s*(?:T\s*-?\s*)?0*([0-9]{1,9})(?:-[0-9]{1,3})?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex NumberRegex();
}
