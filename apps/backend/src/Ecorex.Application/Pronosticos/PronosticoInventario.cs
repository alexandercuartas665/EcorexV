namespace Ecorex.Application.Pronosticos;

/// <summary>Cuanto pedir de un articulo, paso a paso (ADR-0236).</summary>
/// <param name="AlMes">Lo que se vende al mes, segun el pronostico de los proximos 90 dias.</param>
/// <param name="MientrasLlega">Lo que se venderia mientras llega el pedido.</param>
/// <param name="Reserva">Lo que se guarda por si se vende mas de lo esperado.</param>
/// <param name="PuntoPedido">Con menos que esto, ya hay que pedir. Si se compra cada tantos dias, es hasta donde hay que llegar.</param>
/// <param name="Disponible">Lo que hay mas lo que viene en camino. Null si no se sabe.</param>
/// <param name="Sugerida">Cuanto comprar. Null si no se sabe cuanto hay.</param>
public sealed record Reposicion(double AlMes, double MientrasLlega, double Reserva, decimal PuntoPedido, decimal? Disponible, decimal? Sugerida)
{
    /// <summary>Lo que se venderia desde que llega este pedido hasta que llegue el siguiente. Cero si se compra cuando haga falta.</summary>
    public double EntrePedidos { get; init; }
    /// <summary>No se guarda: se compra cuando un cliente lo pide (ADR-0245).</summary>
    public bool ContraPedido { get; init; }

    /// <summary>Lo mismo, pero sin guardar: ni reserva, ni punto de pedido, ni compra sugerida.</summary>
    public Reposicion AContraPedido() => this with { Reserva = 0, EntrePedidos = 0, PuntoPedido = 0, Sugerida = Disponible is null ? null : 0, ContraPedido = true };
}

/// <summary>De donde sale el dinero que mueve un articulo.</summary>
public enum InventarioBase
{
    /// <summary>Lo vendido en el anio, a precio de costo.</summary>
    Costo,
    /// <summary>Lo vendido en el anio, a precio de venta: no se conocen los costos.</summary>
    Ventas,
    /// <summary>Las unidades vendidas: no se conocen ni costos ni precios.</summary>
    Unidades
}

/// <summary>Cuando seria la proxima venta de un articulo.</summary>
/// <param name="CasiDiario">Se vende casi todos los dias: no hay fecha que estimar.</param>
/// <param name="Cada">Cada cuantos dias se vende.</param>
/// <param name="Desde">En 8 de cada 10 casos se vende entre estos dias...</param>
/// <param name="Hasta">...y estos, contados desde hoy.</param>
/// <param name="Lleva">Dias desde la ultima venta.</param>
/// <param name="Tarda">Lleva mucho mas de lo normal sin venderse.</param>
/// <param name="Barras">Que tan probable es que ya se haya vendido, pasados tantos dias.</param>
public sealed record ProximaVenta(bool CasiDiario, double Cada, int Desde, int Hasta, int Lleva, bool Tarda, IReadOnlyList<(int Dias, int Pct)> Barras);

/// <summary>Un mes de la prueba con el anio pasado. Lo primero es comprando como antes; lo segundo, con el pronostico.</summary>
public sealed record PruebaMes(double Vendido, double SinAntes, double SinPron, double PerdidoAntes, double PerdidoPron, double BodegaAntes, double BodegaPron)
{
    public static PruebaMes operator +(PruebaMes a, PruebaMes b) => new(a.Vendido + b.Vendido, a.SinAntes + b.SinAntes, a.SinPron + b.SinPron, a.PerdidoAntes + b.PerdidoAntes, a.PerdidoPron + b.PerdidoPron, a.BodegaAntes + b.BodegaAntes, a.BodegaPron + b.BodegaPron);
    public static readonly PruebaMes Cero = new(0, 0, 0, 0, 0, 0, 0);
}

/// <summary>
/// De un pronostico a una compra (ADR-0236): punto de pedido, reserva, cuanto comprar, que tan importante es cada articulo y
/// cuando seria su proxima venta. Puras cuentas: no lee ni guarda nada.
/// </summary>
public static class PronosticoInventario
{
    // REGLAS DE EJEMPLO (E4, E12, E19; falta que el usuario las fije).
    public const int EjemploA = 98, EjemploB = 95, EjemploC = 90, EjemploEntrega = 15;
    /// <summary>Hasta que porcentaje del dinero se es A, y hasta cual B, en los modelos que no lo dicen: los de antes del ADR-0245. No cambiar: les moveria la compra.</summary>
    public const int EjemploCorteA = 70, EjemploCorteB = 90;
    /// <summary>Con que cortes nace un modelo nuevo. Se cambian en "Importancia".</summary>
    public const int NuevoCorteA = 80, NuevoCorteB = 95;
    /// <summary>Sin error medido, se supone que se equivoca en esta parte de lo que vende.</summary>
    private const double ErrorSupuesto = .20;
    /// <summary>Del error promedio a la desviacion (en una curva normal, 1,25).</summary>
    private const double DeErrorADesviacion = 1.25;
    /// <summary>Aunque el pedido llegue al otro dia, la reserva cubre por lo menos esta parte de un mes.</summary>
    private const double MinimoPlazo = .3;

    /// <summary>De cada 100 veces, cuantas no se agota, y cuantas desviaciones hay que guardar para eso.</summary>
    public static readonly IReadOnlyDictionary<int, double> Niveles = new SortedDictionary<int, double> { [80] = .84, [85] = 1.04, [90] = 1.28, [95] = 1.64, [98] = 2.05, [99] = 2.33 };

    /// <summary>Cuanto se venderia en los proximos dias, gastando dia a dia lo que dice el pronostico.</summary>
    /// <param name="p">El pronostico, desde <paramref name="primerMes"/>.</param>
    public static double Demanda(double[] p, DateOnly primerMes, DateOnly hoy, int dias)
    {
        if (p.Length == 0) { return 0; }
        double s = 0;
        for (var i = 0; i < p.Length && dias > 0; i++)
        {
            var mes = primerMes.AddMonths(i);
            var delMes = DateTime.DaysInMonth(mes.Year, mes.Month);
            var faltan = Math.Min(dias, mes.AddDays(delMes).DayNumber - Math.Max(mes.DayNumber, hoy.DayNumber));
            if (faltan <= 0) { continue; } // ese mes ya paso
            s += p[i] * faltan / delMes;
            dias -= faltan;
        }
        return s + Math.Max(0, dias) * p.Average() * 12 / 365; // mas alla del pronostico, lo normal
    }

    /// <summary>Cuanto se equivoca al mes, en unidades. Null si no se ha medido.</summary>
    /// <param name="error">De cada 100 unidades vendidas en los meses escondidos, en cuantas se equivoco.</param>
    public static double? ErrorMensual(double? error, double[] serie, int oculto)
        => error is { } e && serie.Length >= oculto && oculto > 0 ? e / 100 * serie.TakeLast(oculto).Average() : null;

    /// <param name="dias">Cuanto tarda en llegar un pedido.</param>
    /// <param name="nivel">De cada 100 veces, cuantas no se debe agotar. Ver <see cref="Niveles"/>.</param>
    /// <param name="errorMensual">Ver <see cref="ErrorMensual"/>.</param>
    /// <param name="cada">Cada cuantos dias se compra (ADR-0245). Cero: cuando haga falta.</param>
    public static Reposicion Reponer(double[] p, DateOnly primerMes, DateOnly hoy, int dias, int nivel, double? errorMensual, decimal? disponible, int cada = 0)
    {
        var alMes = Demanda(p, primerMes, hoy, 90) / 3;
        var mientras = Demanda(p, primerMes, hoy, dias);
        // Si solo se compra cada tantos dias, lo de hoy tiene que durar hasta que llegue el pedido siguiente.
        var entre = cada > 0 ? Demanda(p, primerMes, hoy, dias + cada) - mientras : 0;
        var reserva = Niveles.GetValueOrDefault(nivel, Niveles[95]) * (errorMensual ?? alMes * ErrorSupuesto) * DeErrorADesviacion * Math.Sqrt(Math.Max(MinimoPlazo, (dias + cada) / 30d));
        var punto = Arriba(mientras + entre + reserva);
        if (cada > 0) { return new(alMes, mientras, reserva, punto, disponible, disponible is { } x ? Math.Max(0, Arriba(mientras + entre + reserva - (double)x)) : null) { EntrePedidos = entre }; }
        var sugerida = disponible is not { } d ? (decimal?)null : d >= punto ? 0 : Math.Max(0, Arriba(mientras + reserva + alMes - (double)d));
        return new(alMes, mientras, reserva, punto, disponible, sugerida);
    }

    /// <summary>Hacia arriba, sin que un resto de la cuenta (5,0000000001) pida una unidad de mas.</summary>
    private static decimal Arriba(double v) => (decimal)Math.Ceiling(Math.Clamp(v, -1e12, 1e12) - 1e-6);

    /// <summary>Con que se mide el dinero: el primero que se conozca de casi todos los articulos que venden.</summary>
    public static InventarioBase Base(IReadOnlyCollection<(decimal Unidades, decimal? Costo, decimal Vendido)> articulos)
    {
        var venden = articulos.Where(a => a.Unidades > 0).ToList();
        bool Casi(Func<(decimal Unidades, decimal? Costo, decimal Vendido), bool> sabe) => venden.Count > 0 && venden.Count(sabe) >= venden.Count * .9;
        return Casi(a => a.Costo > 0) ? InventarioBase.Costo : Casi(a => a.Vendido > 0) ? InventarioBase.Ventas : InventarioBase.Unidades;
    }

    public static decimal Dinero(InventarioBase b, decimal unidades, decimal? costo, decimal vendido)
        => b switch { InventarioBase.Costo => unidades * (costo ?? 0), InventarioBase.Ventas => vendido, _ => unidades };

    /// <summary>A, B o C: los que mueven el dinero hasta el primer corte, los que siguen hasta el segundo y los demas.</summary>
    public static Dictionary<string, string> Clasificar(IEnumerable<(string Articulo, decimal Dinero)> articulos, int corteA = EjemploCorteA, int corteB = EjemploCorteB)
    {
        var l = articulos.OrderByDescending(a => a.Dinero).ThenBy(a => a.Articulo, StringComparer.Ordinal).ToList();
        var total = (double)l.Sum(a => Math.Max(0, a.Dinero));
        double va = 0;
        var r = new Dictionary<string, string>(l.Count);
        foreach (var (articulo, dinero) in l)
        {
            r[articulo] = dinero <= 0 ? "C" : va < total * corteA / 100 ? "A" : va < total * corteB / 100 ? "B" : "C";
            va += (double)Math.Max(0, dinero);
        }
        return r;
    }

    /// <summary>Menos veces que estas, no se puede saber cada cuanto se vende.</summary>
    public const int MinimoVentas = 4;

    /// <summary>Cada cuantos dias se vende, o null si se ha vendido muy pocas veces.</summary>
    /// <param name="dias">En cuantos dias distintos hubo ventas.</param>
    public static double? Cada(int dias, DateOnly primera, DateOnly ultima)
        => dias < MinimoVentas ? null : Math.Max(1, (ultima.DayNumber - primera.DayNumber) / (double)(dias - 1));

    /// <param name="cada">Ver <see cref="Cada"/>.</param>
    public static ProximaVenta Proxima(double cada, DateOnly ultima, DateOnly hoy)
    {
        var lleva = Math.Max(0, hoy.DayNumber - ultima.DayNumber);
        var diario = cada <= 1.5;
        double[] en = diario ? [1, 2, 3, 5, 7] : [cada * .35, cada * .7, cada, cada * 1.5, cada * 2.3, cada * 3.2];
        var barras = en.Select(d => (int)Math.Max(1, Math.Round(d, MidpointRounding.AwayFromZero))).Distinct().Select(d => (d, Math.Min(99, (int)Math.Round(100 * YaVendido(cada, d))))).ToList();
        var desde = En(cada, .1);
        return new(diario, cada, desde, Math.Max(desde + 1, En(cada, .9)), lleva, lleva > Math.Max(7, cada * 3), barras);
    }

    /// <summary>Que tan probable es que ya se haya vendido en esos dias: cada dia hay la misma posibilidad.</summary>
    private static double YaVendido(double cada, int dias) => 1 - Math.Pow(1 - 1 / cada, dias);

    private static int En(double cada, double q) => cada <= 1 ? 1 : (int)Math.Max(1, Math.Ceiling(Math.Log(1 - q) / Math.Log(1 - 1 / cada) - 1e-9));

    /// <summary>
    /// Repite los meses escondidos dia por dia, con las ventas reales repartidas por igual en cada mes, y compara comprar como
    /// antes (pedir lo del mes anterior) con seguir la compra sugerida. El pronostico solo usa lo que se sabia al empezar.
    /// </summary>
    /// <param name="antes">La historia hasta el dia de empezar.</param>
    /// <param name="real">Lo que de verdad se vendio despues.</param>
    /// <param name="p">Lo que el pronostico habia dicho de esos meses, sin verlos.</param>
    /// <param name="cada">Cada cuantos dias se compra, en los dos modos. Cero: se mira cada semana.</param>
    public static PruebaMes[] Probar(double[] antes, double[] real, double[] p, DateOnly primerMes, int dias, int nivel, int cada = 0)
    {
        var meses = Enumerable.Repeat(PruebaMes.Cero, real.Length).ToArray();
        var inicio = antes.TakeLast(6).DefaultIfEmpty(0).Average() * 1.2; // los dos empiezan con lo mismo
        var error = ErrorDeAntes(antes);
        foreach (var conPron in new[] { false, true })
        {
            var hay = inicio;
            var vienen = new Queue<(int Dia, double Cuanto)>();
            var dia = 0;
            for (var i = 0; i < real.Length; i++)
            {
                var mes = primerMes.AddMonths(i);
                var delMes = DateTime.DaysInMonth(mes.Year, mes.Month);
                double sin = 0, perdido = 0, bodega = 0;
                for (var d = 0; d < delMes; d++, dia++)
                {
                    while (vienen.TryPeek(out var v) && v.Dia <= dia) { hay += vienen.Dequeue().Cuanto; }
                    if (dia % (cada > 0 ? cada : 7) == 0)
                    {
                        var tiene = hay + vienen.Sum(v => v.Cuanto);
                        var anterior = i > 0 ? real[i - 1] : antes.LastOrDefault();
                        var pide = conPron ? (double)Reponer(p, primerMes, mes.AddDays(d), dias, nivel, error, (decimal)Math.Min(tiene, 1e15), cada).Sugerida!.Value : tiene < anterior / 30 * (dias + cada) ? anterior : 0;
                        if (pide > 0) { vienen.Enqueue((dia + dias, pide)); }
                    }
                    var quieren = real[i] / delMes;
                    var falta = Math.Max(0, quieren - hay);
                    if (falta > 1e-9) { sin++; perdido += falta; }
                    hay = Math.Max(0, hay - quieren);
                    bodega += hay / delMes;
                }
                meses[i] += conPron ? new(0, 0, sin, 0, perdido, 0, bodega) : new(real[i], sin, 0, perdido, 0, bodega, 0);
            }
        }
        return meses;
    }

    /// <summary>Cuanto se equivocaba, en el anio anterior a la prueba, decir que el mes seria como el promedio de los tres de antes.</summary>
    private static double? ErrorDeAntes(double[] y)
    {
        var l = new List<double>();
        for (var i = Math.Max(3, y.Length - 12); i < y.Length; i++) { l.Add(Math.Abs(y[i] - (y[i - 1] + y[i - 2] + y[i - 3]) / 3)); }
        return l.Count >= 3 ? l.Average() : null;
    }
}
