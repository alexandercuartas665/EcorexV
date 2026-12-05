namespace Ecorex.Application.Requerimientos;

/// <summary>Linea planificada a la que se le busca el flete: producto (clave), proveedor, precio y cantidad.</summary>
public sealed record OcFleteLinea(string Clave, Guid ProveedorId, decimal Precio, decimal Cantidad);

/// <summary>Oferta (cotizacion) candidata para resolver el flete de una linea.</summary>
public sealed record OcFleteOferta(Guid Id, string Clave, Guid ProveedorId, decimal Precio, DateTimeOffset? Fecha);

/// <summary>Flete de cada linea de la Orden de compra (punto #4, landed cost). El flete vive en la OFERTA del
/// proveedor (lo indico en el portal o se capturo en el comparador); las lineas planificadas no guardan de que
/// oferta salieron, asi que se resuelve por producto + proveedor: primero la oferta con el MISMO precio de la
/// linea (la mas reciente), si no la mas reciente de ese proveedor para ese producto. Flete por unidad = monto x
/// cantidad de la linea; flete global de la oferta = se reparte entre las lineas que resolvieron a esa oferta en
/// proporcion a su cantidad (asi dividir una compra en varias fechas no duplica el flete). Puro, sin IO.</summary>
public static class OcFletes
{
    public static IReadOnlyList<decimal> Asignar(
        IReadOnlyList<OcFleteLinea> lineas,
        IReadOnlyList<OcFleteOferta> ofertas,
        IReadOnlyDictionary<Guid, FleteSpec> fletes)
    {
        var res = new decimal[lineas.Count];
        if (lineas.Count == 0 || ofertas.Count == 0 || fletes.Count == 0) { return res; }

        var porClaveProv = ofertas
            .GroupBy(o => (o.Clave, o.ProveedorId))
            .ToDictionary(g => g.Key, g => g.OrderByDescending(o => o.Fecha ?? DateTimeOffset.MinValue).ToList());

        // Oferta resuelta por linea (null = sin oferta o sin flete).
        var oferta = new Guid?[lineas.Count];
        for (var i = 0; i < lineas.Count; i++)
        {
            var l = lineas[i];
            if (!porClaveProv.TryGetValue((l.Clave, l.ProveedorId), out var cands) || cands.Count == 0) { continue; }
            var elegida = cands.FirstOrDefault(o => Math.Abs(o.Precio - l.Precio) < 0.005m) ?? cands[0];
            if (fletes.ContainsKey(elegida.Id)) { oferta[i] = elegida.Id; }
        }

        // Flete por unidad: directo. Flete global: reparto por cantidad entre las lineas de la misma oferta.
        foreach (var grupo in Enumerable.Range(0, lineas.Count).Where(i => oferta[i] is not null).GroupBy(i => oferta[i]!.Value))
        {
            var spec = fletes[grupo.Key];
            var idx = grupo.ToList();
            if (spec.PorUnidad)
            {
                foreach (var i in idx) { res[i] = Math.Round(spec.Monto * Math.Max(0m, lineas[i].Cantidad), 2); }
                continue;
            }
            var totalCant = idx.Sum(i => Math.Max(0m, lineas[i].Cantidad));
            decimal asignado = 0m;
            for (var k = 0; k < idx.Count; k++)
            {
                var i = idx[k];
                decimal parte;
                if (k == idx.Count - 1) { parte = spec.Monto - asignado; }
                else if (totalCant <= 0m) { parte = Math.Round(spec.Monto / idx.Count, 2); }
                else { parte = Math.Round(spec.Monto * Math.Max(0m, lineas[i].Cantidad) / totalCant, 2); }
                res[i] = parte;
                asignado += parte;
            }
        }
        return res;
    }
}
