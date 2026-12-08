using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Ecorex.Application.Common;

/// <summary>
/// Fechas RELATIVAS al dia de hoy en la zona del tenant (regla 9): "hoy", "hoy-N" y "hoy+N" (N en dias). Las usan
/// el conector API (tokens {hoy-3} en el endpoint, resueltos en cada corrida), los filtros de reporte sobre campos
/// fecha y el rango de fechas de una hoja de analisis. Asi un widget "fecha de cierre &gt;= hoy" cambia solo al dia
/// siguiente sin que nadie lo edite. Puro: el "hoy" lo calcula el llamador con su reloj y la zona del tenant.
/// </summary>
public static partial class FechaRelativa
{
    /// <summary>Tope de desplazamiento (100 anios): evita overflow de DateOnly con valores absurdos.</summary>
    public const int MaxDias = 36_500;

    [GeneratedRegex(@"^\s*hoy\s*(?:(?<sig>[+-])\s*(?<n>\d{1,6}))?\s*$", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ValorRx();

    // {hoy}, {hoy-3}, {hoy+10}; tambien escapado en URL (%7Bhoy-3%7D) por si se pego desde el navegador.
    [GeneratedRegex(@"(?:\{|%7B)\s*hoy\s*(?:(?<sig>[+-]|%2B)\s*(?<n>\d{1,6}))?\s*(?:\}|%7D)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex TokenRx();

    /// <summary>Dia de hoy en la zona indicada (null = UTC).</summary>
    public static DateOnly Hoy(DateTimeOffset ahoraUtc, TimeZoneInfo? zona) =>
        DateOnly.FromDateTime(zona is null ? ahoraUtc.UtcDateTime : TimeZoneInfo.ConvertTime(ahoraUtc, zona).DateTime);

    /// <summary>True si el texto es "hoy", "hoy-N" u "hoy+N" (sin llaves, sin mayusculas). Devuelve el desplazamiento.</summary>
    public static bool TryParse(string? valor, out int dias)
    {
        dias = 0;
        if (string.IsNullOrWhiteSpace(valor))
        {
            return false;
        }

        var m = ValorRx().Match(valor);
        return m.Success && TryOffset(m, out dias);
    }

    /// <summary>True si el texto es una fecha relativa valida.</summary>
    public static bool EsRelativa(string? valor) => TryParse(valor, out _);

    /// <summary>Resuelve "hoy-N" contra <paramref name="hoy"/>; null si el texto no es relativo.</summary>
    public static DateOnly? Resolver(string? valor, DateOnly hoy) => TryParse(valor, out var dias) ? hoy.AddDays(dias) : null;

    /// <summary>Forma canonica ("hoy", "hoy-3", "hoy+2") de un desplazamiento.</summary>
    public static string Texto(int dias) => dias switch
    {
        0 => "hoy",
        < 0 => "hoy-" + (-dias).ToString(CultureInfo.InvariantCulture),
        _ => "hoy+" + dias.ToString(CultureInfo.InvariantCulture)
    };

    /// <summary>Etiqueta para el usuario: Hoy, Ayer, Manana, Hace N dias, En N dias.</summary>
    public static string Etiqueta(string? valor)
    {
        if (!TryParse(valor, out var dias))
        {
            return valor ?? string.Empty;
        }

        return dias switch
        {
            0 => "Hoy",
            -1 => "Ayer",
            1 => "Manana",
            < 0 => $"Hace {-dias} dias",
            _ => $"En {dias} dias"
        };
    }

    /// <summary>True si el texto contiene al menos un token {hoy...}.</summary>
    public static bool TieneTokens(string? texto) => !string.IsNullOrEmpty(texto) && TokenRx().IsMatch(texto);

    /// <summary>
    /// Reemplaza cada token {hoy}, {hoy-N}, {hoy+N} por la fecha yyyy-MM-dd ya pasada por <paramref name="codificar"/>
    /// (en una URL: <see cref="Uri.EscapeDataString(string)"/>). Un token con desplazamiento fuera de rango se deja
    /// LITERAL (y se reporta en <paramref name="invalidos"/>) para que el error sea visible en la respuesta del API
    /// en vez de consultar una fecha inventada. Lo que no es token no se toca.
    /// </summary>
    public static string Expandir(string texto, DateOnly hoy, Func<string, string>? codificar, out IReadOnlyList<string> invalidos)
    {
        var malos = new List<string>();
        invalidos = malos;
        if (string.IsNullOrEmpty(texto))
        {
            return texto;
        }

        var sb = new StringBuilder(texto.Length);
        var last = 0;
        foreach (Match m in TokenRx().Matches(texto))
        {
            sb.Append(texto, last, m.Index - last);
            if (TryOffset(m, out var dias))
            {
                var iso = hoy.AddDays(dias).ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
                sb.Append(codificar is null ? iso : codificar(iso));
            }
            else
            {
                malos.Add(m.Value);
                sb.Append(m.Value);
            }

            last = m.Index + m.Length;
        }

        sb.Append(texto, last, texto.Length - last);
        return sb.ToString();
    }

    private static bool TryOffset(Match m, out int dias)
    {
        dias = 0;
        var n = m.Groups["n"];
        if (!n.Success)
        {
            return true;
        }

        if (!int.TryParse(n.Value, NumberStyles.None, CultureInfo.InvariantCulture, out var v) || v > MaxDias)
        {
            return false;
        }

        dias = m.Groups["sig"].Value == "-" ? -v : v;
        return true;
    }
}
