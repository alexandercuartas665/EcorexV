namespace Ecorex.Application.Requerimientos;

/// <summary>Calculos puros del portal de cotizacion (fuente unica para la pagina y el guardado; testeables).</summary>
public static class RfqPortalCalc
{
    /// <summary>Cantidad efectivamente ofrecida: 0 si no lo maneja o no respondio; la indicada (acotada a lo pedido)
    /// si es parcial; lo pedido si es completo.</summary>
    public static decimal CantidadOfrecida(string? disponibilidad, decimal pedida, decimal? parcial)
        => disponibilidad switch
        {
            RfqPortal.DispCompleto => pedida,
            RfqPortal.DispParcial => Math.Max(0m, Math.Min(parcial ?? 0m, pedida)),
            _ => 0m
        };

    /// <summary>Precio unitario SIN IVA a partir de lo que escribio el proveedor.</summary>
    public static decimal SinIva(decimal precio, decimal ivaPct, bool incluyeIva)
        => incluyeIva && ivaPct > 0m ? Math.Round(precio / (1m + ivaPct / 100m), 4) : precio;

    /// <summary>Reparte un flete GLOBAL entre las lineas en proporcion a su subtotal (landed cost por linea). Las
    /// lineas sin subtotal reciben 0. El redondeo se ajusta en la ultima linea para que la suma cuadre exacto.</summary>
    public static IReadOnlyList<decimal> ProrratearFlete(decimal flete, IReadOnlyList<decimal> subtotales)
    {
        var res = new decimal[subtotales.Count];
        var total = subtotales.Where(s => s > 0m).Sum();
        if (flete <= 0m || total <= 0m) { return res; }
        var asignado = 0m;
        var ultimo = -1;
        for (var i = 0; i < subtotales.Count; i++)
        {
            if (subtotales[i] <= 0m) { continue; }
            res[i] = Math.Round(flete * subtotales[i] / total, 2);
            asignado += res[i];
            ultimo = i;
        }
        if (ultimo >= 0) { res[ultimo] += flete - asignado; }
        return res;
    }

    /// <summary>Posicion ANONIMA de un precio frente a otras ofertas: puesto (1 = mejor), total de ofertas
    /// contando la propia y % por encima del mejor precio de los demas (negativo = mas barato). Null sin datos.</summary>
    public static (int Puesto, int De, decimal DiferenciaPct)? Posicion(decimal miPrecio, IReadOnlyList<decimal> otras)
    {
        var validas = otras.Where(o => o > 0m).ToList();
        if (miPrecio <= 0m || validas.Count == 0) { return null; }
        var mejor = validas.Min();
        var puesto = validas.Count(o => o < miPrecio) + 1;
        return (puesto, validas.Count + 1, Math.Round((miPrecio - mejor) / mejor * 100m, 1));
    }

    /// <summary>Texto legible de las condiciones de pago (va al comparador: CondicionesPago de la oferta).</summary>
    public static string CondicionesPagoTexto(RfqCondiciones c)
    {
        var pago = c.Pago switch
        {
            "contado" => "Contado",
            "c30" => "Credito 30 dias",
            "c60" => "Credito 60 dias",
            "anticipo" => "Anticipo 50%",
            null or "" => "",
            var otro => otro
        };
        var partes = new List<string>();
        if (pago.Length > 0) { partes.Add(pago); }
        if (c.ProntoPagoPct is > 0m)
        {
            partes.Add($"Pronto pago {c.ProntoPagoPct:0.##}%" + (c.ProntoPagoDias is > 0 ? $" a {c.ProntoPagoDias} dias" : ""));
        }
        return string.Join(" - ", partes);
    }

    /// <summary>Texto de la entrega de una linea (va al comparador: CaracteristicasDespacho).</summary>
    public static string EntregaTexto(string? modo, decimal flete, bool fleteGlobal)
        => modo == RfqPortal.EntregaRecoge
            ? "Recoge el cliente en bodega del proveedor"
            : (flete > 0m ? (fleteGlobal ? "Entrega en planta - flete global prorrateado" : "Entrega en planta - flete aparte") : "Entrega en planta - flete incluido");
}
