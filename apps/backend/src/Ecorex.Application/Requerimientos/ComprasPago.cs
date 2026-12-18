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
}
