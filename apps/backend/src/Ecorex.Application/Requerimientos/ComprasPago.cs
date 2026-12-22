using Ecorex.Domain.Enums;

namespace Ecorex.Application.Requerimientos;

/// <summary>
/// Condiciones de pago de compras: interpreta el texto libre de una oferta ("contado", "credito 30 dias",
/// "2 meses") a dias de credito. Fuente unica para el comparador (mejor credito, precio efectivo) y para la
/// planificacion (fecha de pago = fecha de compra + dias de credito).
/// </summary>
public static class ComprasPago
{
    /// <summary>"Contado"/"Anticipado"/"Inmediato" -> 0; "Credito 30 dias"/"30 dias"/"a 45" -> N;
    /// "2 meses" -> 60; "3 semanas" -> 21. Null si el texto no se puede interpretar.</summary>
    public static int? DiasCredito(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) { return null; }
        var t = texto.Trim().ToLowerInvariant();
        if (t.Contains("contado") || t.Contains("anticip") || t.Contains("inmediat")) { return 0; }
        var m = System.Text.RegularExpressions.Regex.Match(t, @"\d+");
        if (!m.Success || !int.TryParse(m.Value, out var n)) { return null; }
        if (t.Contains("mes")) { n *= 30; }
        else if (t.Contains("seman")) { n *= 7; }
        return n;
    }

    /// <summary>La compra ya tiene su orden emitida (o ya se recibio): es deuda con el proveedor. "En orden de
    /// compra" sin emitir todavia NO lo es: la linea esta apartada, pero nadie le ha pedido nada al proveedor.</summary>
    public static bool OrdenEmitida(RequerimientoEstado estado)
        => estado is RequerimientoEstado.Ejecutado or RequerimientoEstado.Cerrado;

    /// <summary>Que hacer con una compra en la proyeccion de caja. Con orden emitida cuenta (recibida o no) hasta su
    /// fecha de pago y ese dia inclusive; despues se da por pagada. Sin orden, si la fecha de compra ya paso no es
    /// deuda: es una compra por reprogramar.</summary>
    public static CompromisoSituacion Situacion(RequerimientoEstado estado, DateTime fechaCompra, DateTime fechaPago, DateTime hoy)
    {
        if (OrdenEmitida(estado)) { return fechaPago.Date < hoy.Date ? CompromisoSituacion.Pagada : CompromisoSituacion.PorPagar; }
        return fechaCompra.Date < hoy.Date ? CompromisoSituacion.SinComprar : CompromisoSituacion.PorPagar;
    }
}

/// <summary>Situacion de una compra frente a la caja (ver <see cref="ComprasPago.Situacion"/>).</summary>
public enum CompromisoSituacion
{
    /// <summary>Suma en la proyeccion de pagos.</summary>
    PorPagar,
    /// <summary>Planificada con fecha de compra pasada y sin orden emitida: fuera del total, hay que reprogramarla.</summary>
    SinComprar,
    /// <summary>Con orden emitida y fecha de pago cumplida: se da por pagada y sale de la proyeccion.</summary>
    Pagada
}
