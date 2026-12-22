namespace Ecorex.Application.Requerimientos;

/// <summary>Lo que le falta a una compra planificada para poder generar su orden de compra.</summary>
public enum OcFreno
{
    SinProveedor,
    SinPrecio,
    SinContacto
}

/// <summary>Frenos antes de ordenar. Sin proveedor, sin precio o sin forma de contactar al proveedor NO se genera la
/// orden (planificar si se puede). La fecha de compra pasada solo avisa. Puro, sin IO: lo usan el servicio (que es
/// quien manda) y la pantalla (para mostrar lo que falta antes de intentarlo).</summary>
public static class OcFrenos
{
    private const int MinDigitosTelefono = 7;

    /// <summary>Hay un correo o un telefono utilizable. Textos como "-" o "N/A" no cuentan.</summary>
    public static bool TieneContacto(string? email, string? telefono)
    {
        var mail = (email ?? "").Trim();
        var arroba = mail.IndexOf('@');
        if (arroba > 0 && arroba < mail.Length - 1) { return true; }
        return (telefono ?? "").Count(char.IsAsciiDigit) >= MinDigitosTelefono;
    }

    public static IReadOnlyList<OcFreno> Faltantes(bool tieneProveedor, decimal precio, string? email, string? telefono)
    {
        var res = new List<OcFreno>();
        if (precio <= 0m) { res.Add(OcFreno.SinPrecio); }
        // El contacto es del proveedor: sin proveedor solo se reclama el proveedor.
        if (!tieneProveedor) { res.Insert(0, OcFreno.SinProveedor); }
        else if (!TieneContacto(email, telefono)) { res.Add(OcFreno.SinContacto); }
        return res;
    }

    /// <summary>Aviso (no bloquea): la fecha de compra ya paso. Hoy = fecha local de la empresa.</summary>
    public static bool FechaPasada(DateTime? fechaCompra, DateTime hoy)
        => fechaCompra is { } f && f.Date < hoy.Date;
}
