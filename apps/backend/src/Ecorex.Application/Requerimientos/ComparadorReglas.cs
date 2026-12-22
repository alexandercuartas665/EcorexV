namespace Ecorex.Application.Requerimientos;

/// <summary>Reglas del comparador de cotizaciones que comparten el servicio y la pantalla. Puras, sin IO.</summary>
public static class ComparadorReglas
{
    /// <summary>Orden de la canasta por proveedor: primero quien surte mas articulos; en empate, el de menor sobreprecio
    /// frente al mejor precio de cada articulo; despues, el total mas bajo. El total no manda porque un proveedor que
    /// cubre pocos articulos siempre suma menos.</summary>
    public static IReadOnlyList<BasketProveedorFilaDto> OrdenarCanasta(IEnumerable<BasketProveedorFilaDto> filas)
        => filas
            .OrderByDescending(f => f.CubreCount)
            .ThenBy(f => f.SobreprecioPct)
            .ThenBy(f => f.Total)
            .ThenBy(f => f.ProveedorNombre, StringComparer.OrdinalIgnoreCase)
            .ToList();

    /// <summary>Cuantos proveedores distintos dieron precio. Con menos de dos no hay comparacion: no se habla de "mejor
    /// precio" sino de "unica oferta".</summary>
    public static int ProveedoresConPrecio(IEnumerable<CotizacionDto> ofertas)
        => ofertas.Where(o => o.PrecioUnitario > 0m).Select(o => o.ProveedorId).Distinct().Count();
}
