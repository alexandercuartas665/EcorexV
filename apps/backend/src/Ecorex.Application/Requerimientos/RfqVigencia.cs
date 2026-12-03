namespace Ecorex.Application.Requerimientos;

/// <summary>
/// Ventana de tiempo de una oferta de proveedor: hasta cuando "sostiene" su precio. Se usa al cotizar segun la
/// matriz para NO volver a pedir cotizacion a un proveedor que ya tiene una oferta VIGENTE del mismo producto.
/// Precedencia: la fecha "vigente hasta" declarada en la oferta gana; si no la trae, los dias de vigencia
/// resueltos de la matriz (regla mas especifica del proveedor, o su default) contados desde la fecha de la
/// cotizacion (o de su captura). Sin fecha ni dias = sin ventana (siempre se vuelve a cotizar). Funcion pura.
/// </summary>
public static class RfqVigencia
{
    /// <summary>Fin de la ventana de la oferta, o null si no hay ventana definida.</summary>
    public static DateTimeOffset? VigenteHasta(DateTimeOffset? vigenciaHasta, DateTimeOffset? fechaCotizacion,
        DateTimeOffset creadaEn, int? vigenciaDias)
    {
        if (vigenciaHasta is DateTimeOffset vh) { return vh; }
        if (vigenciaDias is int d && d > 0) { return (fechaCotizacion ?? creadaEn).AddDays(d); }
        return null;
    }

    /// <summary>True si la oferta sigue vigente en <paramref name="ahora"/> (el dia de vencimiento cuenta completo).</summary>
    public static bool EstaVigente(DateTimeOffset? vigenteHasta, DateTimeOffset ahora)
        => vigenteHasta is DateTimeOffset h && h.UtcDateTime.Date >= ahora.UtcDateTime.Date;
}
