using System.Globalization;

namespace Ecorex.Application.Reporting.Sources;

/// <summary>
/// Conversion SEGURA del texto de una celda de contenedor (EAV: todo se guarda como texto) a algo comparable en la BD
/// (ADR-0194 adenda v0.16.451). Cada metodo esta mapeado a una funcion de BD creada por migracion en AMBOS motores
/// (PostgreSQL: funciones SQL inmutables; SQL Server: funciones escalares con SCHEMABINDING), asi los filtros y las
/// agregaciones de fecha y numero corren en el servidor sobre TODAS las filas, sin SQL crudo en el codigo.
/// Un valor mal formado devuelve NULL: queda fuera del filtro y no suma, nunca rompe la consulta.
///
/// El cuerpo C# replica la regla para los proveedores en memoria y para documentarla; en BD se ejecuta la funcion.
/// </summary>
public static class ContainerValueFunctions
{
    /// <summary>Nombre de la funcion de BD de <see cref="DateKey"/>.</summary>
    public const string DateKeyFunction = "ecorex_date_key";

    /// <summary>Nombre de la funcion de BD de <see cref="Number"/>.</summary>
    public const string NumberFunction = "ecorex_try_numeric";

    /// <summary>
    /// Dia de una fecha ISO como texto "yyyy-MM-dd" (los primeros 10 caracteres si empieza por AAAA-MM-DD; acepta
    /// "2026-12-10" y "2026-12-10T00:00:00.000"). Ese texto ordena igual que la fecha, asi que se compara como texto.
    /// Cualquier otra forma devuelve null.
    /// </summary>
    public static string? DateKey(string? value)
    {
        if (value is null)
        {
            return null;
        }

        var s = value.Trim(' ');
        if (s.Length < 10)
        {
            return null;
        }

        for (var i = 0; i < 10; i++)
        {
            var ok = i is 4 or 7 ? s[i] == '-' : s[i] is >= '0' and <= '9';
            if (!ok)
            {
                return null;
            }
        }

        return s[..10];
    }

    /// <summary>
    /// Numero de una celda: signo opcional, digitos y punto decimal (formato invariante, el que guardan el importador
    /// y el editor). Sin separador de miles ni exponente: "1,500" o "1e3" devuelven null (como en el EAV, ambiguos).
    /// </summary>
    public static decimal? Number(string? value)
    {
        if (value is null)
        {
            return null;
        }

        var s = value.Trim(' ');
        if (s.Length == 0)
        {
            return null;
        }

        var digits = 0;
        var dots = 0;
        for (var i = 0; i < s.Length; i++)
        {
            var c = s[i];
            if (c is >= '0' and <= '9') { digits++; }
            else if (c == '.') { dots++; }
            else if ((c is '-' or '+') && i == 0) { }
            else { return null; }
        }

        if (digits == 0 || dots > 1)
        {
            return null;
        }

        return decimal.TryParse(s, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var d)
            ? d
            : null;
    }

    /// <summary>Clave de dia ("yyyy-MM-dd") de un VALOR DE FILTRO: fecha ISO, o cualquier fecha que se pueda leer.</summary>
    public static string? FilterDateKey(string? value)
    {
        if (DateKey(value) is string k)
        {
            return k;
        }

        return !string.IsNullOrWhiteSpace(value)
            && DateTimeOffset.TryParse(value.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var d)
            ? d.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)
            : null;
    }
}
