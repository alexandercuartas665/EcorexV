using System.Text.Json;
using Ecorex.Domain.Entities;
using Estado = Ecorex.Application.Pronosticos.PronosticoSemaforo.Estado;

namespace Ecorex.Application.Pronosticos;

/// <summary>Las reglas propias de cada tipo de modelo (ADR-0237). Todas son REGLAS DE EJEMPLO (E17): se cambian en el asistente.</summary>
public sealed record PronosticoOpciones
{
    /// <summary>Presupuesto: desde cuanto por encima se dice "Vigilar". Redes: desde cuanto por debajo se dice "Cayendo".</summary>
    public double Aviso1 { get; init; }
    /// <summary>Presupuesto: desde cuanto por encima se dice "Se pasa". Redes: desde cuanto por encima se dice "Creciendo".</summary>
    public double Aviso2 { get; init; }
    /// <summary>Produccion: desde que porcentaje de la capacidad se avisa "al limite".</summary>
    public int Capacidad { get; init; } = 85;
    /// <summary>Ropa: con existencias para mas de tantos dias, puede pasar la temporada y conviene rebajar.</summary>
    public int RebajarDias { get; init; } = 150;
    /// <summary>Ferreteria: sin venderse en tantos dias, es dinero quieto.</summary>
    public int QuietoDias { get; init; } = 180;
    /// <summary>Ropa: lo que separa la referencia de la talla en el codigo del articulo ("CAMISA-01/M").</summary>
    public string Separador { get; init; } = "/";
    /// <summary>El modelo propio (ADR-0239): compite, solo observa o esta apagado. Observa desde el comienzo (nota 16).</summary>
    public PronosticoPropioModo Propio { get; init; } = PronosticoPropioModo.Observa;
    /// <summary>Los escenarios "que pasa si" guardados (ADR-0240). No cambian el pronostico ni lo que se compra.</summary>
    public IReadOnlyList<PronosticoQueSi> Escenarios { get; init; } = [];

    /// <summary>Cada cuantos dias se compra (ADR-0245). Cero: cuando haga falta.</summary>
    public int CadaDias { get; init; }
    /// <summary>Las importancias que no se guardan y se compran contra pedido, por ejemplo "C" o "BC" (ADR-0245).</summary>
    public string ContraPedido { get; init; } = "";
    /// <summary>Los articulos que mueven el dinero hasta este porcentaje son A (ADR-0245).</summary>
    public int CorteA { get; init; } = PronosticoInventario.EjemploCorteA;
    /// <summary>Los que siguen hasta este porcentaje son B; los demas, C (ADR-0245).</summary>
    public int CorteB { get; init; } = PronosticoInventario.EjemploCorteB;

    public static PronosticoOpciones Ejemplo(PronosticoTipo t) => t switch
    {
        PronosticoTipo.Presupuesto => new() { Aviso1 = 3, Aviso2 = 8 },
        PronosticoTipo.Redes => new() { Aviso1 = 5, Aviso2 = 8 },
        _ => new()
    };

    /// <summary>Las guardadas, o las de ejemplo si el modelo es de antes de esta ola.</summary>
    public static PronosticoOpciones De(PronosticoTipo t, string? json)
        => string.IsNullOrWhiteSpace(json) || json.Trim() == "{}" ? Ejemplo(t) : PronosticoJson.Leer<PronosticoOpciones>(json) ?? Ejemplo(t);

    public string Json() => JsonSerializer.Serialize(this);

    /// <summary>Iguales si dicen lo mismo, escenarios incluidos (una lista se compara por lo que tiene, no por ser la misma).</summary>
    public bool Equals(PronosticoOpciones? o) => o is not null && Json() == o.Json();

    public override int GetHashCode() => Json().GetHashCode(StringComparison.Ordinal);

    /// <summary>Null si estan bien; si no, que corregir.</summary>
    public string? Validar(PronosticoTipo t)
    {
        if (t is PronosticoTipo.Presupuesto or PronosticoTipo.Redes)
        {
            if (Aviso1 is < 0 or > 100 || Aviso2 is < 0 or > 100) { return "Los porcentajes de los avisos van de 0 a 100."; }
            if (t == PronosticoTipo.Presupuesto && Aviso2 <= Aviso1) { return "El aviso de \"Se pasa\" tiene que ser mayor que el de \"Vigilar\"."; }
        }
        if (t == PronosticoTipo.Produccion && Capacidad is < 1 or > 100) { return "El aviso de capacidad va de 1% a 100%."; }
        if (t == PronosticoTipo.Ropa && RebajarDias is < 7 or > 730) { return "Los d\u00edas para rebajar van de 7 a 730."; }
        if (t == PronosticoTipo.Ropa && (Separador ?? "").Trim().Length is < 1 or > 3) { return "Escribe lo que separa la referencia de la talla, por ejemplo /."; }
        if (t == PronosticoTipo.Ferreteria && QuietoDias is < 7 or > 730) { return "Los d\u00edas sin movimiento van de 7 a 730."; }
        if (CadaDias is < 0 or > 90) { return "Se puede comprar cada 1 a 90 d\u00edas, o cuando haga falta."; }
        if ((ContraPedido ?? "").Any(c => c is not ('A' or 'B' or 'C'))) { return "Lo que se compra contra pedido se elige por importancia: A, B o C."; }
        if (CorteA is < 1 or > 99 || CorteB is < 1 or > 99) { return "Los cortes de importancia van de 1% a 99%."; }
        if (CorteB <= CorteA) { return "El corte de los importantes (B) tiene que ser mayor que el de los muy importantes (A)."; }
        if (!Enum.IsDefined(Propio)) { return "Elige si el modelo propio compite, solo observa o est\u00e1 apagado."; }
        return null;
    }
}

/// <summary>Que hace el modelo propio con lo que aprende.</summary>
public enum PronosticoPropioModo
{
    /// <summary>No se entrena.</summary>
    Apagado = 0,
    /// <summary>Se entrena y se compara, pero no se usa.</summary>
    Observa = 1,
    /// <summary>Se usa en los articulos donde acierta mas que lo que habia.</summary>
    Compite = 2
}

/// <summary>Como resulta la demanda en un escenario: la esperada, o tanto como suele equivocarse el pronostico, por debajo o por encima.</summary>
public enum PronosticoDemanda
{
    Baja = -1,
    Esperada = 0,
    Alta = 1
}

/// <summary>Un escenario "que pasa si" (ola 7, ADR-0240). Se calcula sobre el pronostico vigente sin cambiarlo.</summary>
/// <param name="Ventas">Cuanto cambian las ventas, en porcentaje: de -50 a 100.</param>
/// <param name="Dias">Cuantos dias mas tarda el proveedor: de 0 a 45.</param>
public sealed record PronosticoQueSi(string Nombre, int Ventas, int Dias, PronosticoDemanda Demanda)
{
    /// <summary>Cuantos se guardan por modelo.</summary>
    public const int Tope = 12;
    /// <summary>Hasta cuanto mueve la demanda baja o alta: el error del articulo, con este tope.</summary>
    public const double TopeError = 40;

    public static readonly PronosticoQueSi Hoy = new("Lo que dice hoy el pron\u00f3stico", 0, 0, PronosticoDemanda.Esperada);

    /// <summary>Por cuanto se multiplica lo que vende un articulo que suele equivocarse <paramref name="error"/> de cada 100.</summary>
    public double Factor(double error) => (1 + Ventas / 100d) * (1 + (int)Demanda * Math.Clamp(error, 0, TopeError) / 100);

    /// <summary>Null si esta bien; si no, que corregir.</summary>
    public string? Validar() => (Nombre ?? "").Trim().Length is 0 or > 80 ? "Escribe un nombre de hasta 80 letras."
        : Ventas is < -50 or > 100 ? "El cambio de las ventas va de -50% a 100%."
        : Dias is < 0 or > 45 ? "Los d\u00edas de m\u00e1s van de 0 a 45."
        : !Enum.IsDefined(Demanda) ? "Elige c\u00f3mo resulta la demanda."
        : null;

    /// <summary>Lo que cambia, en palabras: "Ventas +20%, Entrega 15 d\u00edas m\u00e1s".</summary>
    public string Texto()
    {
        var t = string.Join(", ", new[]
        {
            Ventas != 0 ? $"Ventas {(Ventas > 0 ? "+" : "")}{Ventas}%" : null,
            Dias != 0 ? $"Entrega {Dias} d\u00edas m\u00e1s" : null,
            Demanda switch { PronosticoDemanda.Baja => "Demanda baja", PronosticoDemanda.Alta => "Demanda alta", _ => null }
        }.OfType<string>());
        return t.Length > 0 ? t : "Sin cambios";
    }
}

/// <summary>Lo que daria un escenario.</summary>
/// <param name="Costo">Costo de la compra sugerida. Un articulo sin costo no suma.</param>
/// <param name="Ya">Articulos que habria que comprar ya.</param>
/// <param name="Unidades">Lo que se venderia en los proximos 12 meses.</param>
public sealed record PronosticoQueSiCifras(decimal Costo, int Ya, decimal Unidades);

public static class PronosticoTipos
{
    /// <summary>Compara con existencias y sugiere compras.</summary>
    public static bool Inventario(PronosticoTipo t) => t is PronosticoTipo.Inventario or PronosticoTipo.Ropa or PronosticoTipo.Ferreteria or PronosticoTipo.Medicamentos;

    /// <summary>Cada fila tiene una meta que escribe una persona: el presupuesto del anio o la capacidad del mes.</summary>
    public static bool ConMeta(PronosticoTipo t) => t is PronosticoTipo.Presupuesto or PronosticoTipo.Produccion;
}

/// <summary>Los estados de los tipos de modelo de la ola 6, con los nombres de la maqueta. REGLAS DE EJEMPLO (E17).</summary>
public static class PronosticoEstados
{
    public static readonly Estado SePasa = new("Se pasa", "rose", 0, true);
    public static readonly Estado Vigilar = new("Vigilar", "amber", 1, true);
    public static readonly Estado EnLinea = new("En l\u00ednea", "green", 2, false);
    public static readonly Estado SinPresupuesto = new("Sin presupuesto", "slate", 4, false);

    public static readonly Estado Cayendo = new("Cayendo", "rose", 0, true);
    public static readonly Estado Creciendo = new("Creciendo", "green", 1, false);
    public static readonly Estado Estable = new("Estable", "slate", 2, false);

    public static readonly Estado NoAlcanza = new("No alcanza", "rose", 0, true);
    public static readonly Estado AlLimite = new("Al l\u00edmite", "amber", 1, true);
    public static readonly Estado Alcanza = new("Alcanza", "green", 2, false);
    public static readonly Estado Libre = new("Capacidad libre", "blue", 3, false);
    public static readonly Estado SinCapacidad = new("Sin capacidad", "slate", 4, false);

    public static readonly Estado ReponerYa = new("Reponer ya", "rose", 0, true);
    public static readonly Estado FaltanTallas = new("Faltan tallas", "amber", 1, true);
    public static readonly Estado Rebajar = new("Rebajar", "violet", 3, true);

    public static readonly Estado SinMovimiento = new("Sin movimiento", "slate", 3, true);

    /// <summary>No se ha vendido en los ultimos 12 meses (ADR-0248).</summary>
    public static readonly Estado SinVenta = new("Sin venta", "blue", 3, false);

    public static readonly Estado PorVencer = new("Por vencer", "violet", 2, true);
}

/// <summary>Las cuentas de presupuesto, redes, produccion, ropa, ferreteria y medicamentos (ADR-0237). Puras cuentas: no leen ni guardan nada.</summary>
public static class PronosticoOtros
{
    /// <summary>Desde este uso de la capacidad se dice que sobra capacidad (de la maqueta).</summary>
    public const int Libre = 45;

    /// <summary>Lo previsto para los proximos 12 meses contra el presupuesto aprobado, en porcentaje. Null sin presupuesto.</summary>
    public static double? Diferencia(decimal? proximos12, decimal? presupuesto)
        => proximos12 is { } f && presupuesto is > 0 ? Math.Round((double)(f / presupuesto.Value - 1) * 100, 1) : null;

    public static Estado EstadoPresupuesto(double? diferencia, PronosticoOpciones o)
        => diferencia is not { } d ? PronosticoEstados.SinPresupuesto : d > o.Aviso2 ? PronosticoEstados.SePasa : d > o.Aviso1 ? PronosticoEstados.Vigilar : PronosticoEstados.EnLinea;

    /// <summary>El alcance del proximo anio contra el del ultimo, en porcentaje. Null si no hay con que comparar.</summary>
    public static double? Cambio(decimal? proximos12, decimal ultimos12)
        => proximos12 is { } f && ultimos12 > 0 ? Math.Round((double)(f / ultimos12 - 1) * 100, 1) : null;

    /// <summary>Aviso1: cuanto tiene que bajar para decir que cae. Aviso2: cuanto tiene que subir para decir que crece.</summary>
    public static Estado EstadoRedes(double? cambio, PronosticoOpciones o)
        => cambio is not { } c ? PronosticoEstados.Estable : c < -o.Aviso1 ? PronosticoEstados.Cayendo : c > o.Aviso2 ? PronosticoEstados.Creciendo : PronosticoEstados.Estable;

    /// <summary>Lo que se necesita el proximo mes como porcentaje de la capacidad del mes. Null sin capacidad.</summary>
    public static double? Uso(decimal? proximoMes, decimal? capacidad)
        => proximoMes is { } p && capacidad is > 0 ? Math.Round((double)(p / capacidad.Value) * 100, 1) : null;

    public static Estado EstadoProduccion(double? uso, PronosticoOpciones o)
        => uso is not { } x ? PronosticoEstados.SinCapacidad : x > 100 ? PronosticoEstados.NoAlcanza : x > o.Capacidad ? PronosticoEstados.AlLimite : x < Libre ? PronosticoEstados.Libre : PronosticoEstados.Alcanza;

    /// <summary>La compra sube al minimo del proveedor y al empaque completo: 23 unidades en cajas de 10 son 30.</summary>
    public static decimal? Redondear(decimal? sugerida, decimal? empaque, decimal? minimo = null)
        => sugerida is not { } s || s <= 0 ? sugerida : Math.Max(s, minimo ?? 0) is var x && empaque is { } e && e > 0 ? Math.Ceiling(x / e) * e : x;

    /// <summary>Lo que hay de un lote.</summary>
    public sealed record Lote(decimal Cantidad, DateOnly? Vence, string? Numero = null);

    /// <summary>Cuanto se venceria antes de venderse: se vende primero lo que se vence primero, al ritmo del pronostico.</summary>
    /// <param name="Proximo">El vencimiento mas cercano de lo que todavia hay.</param>
    public static (decimal Vencera, DateOnly? Proximo) Vencera(IReadOnlyList<Lote> lotes, double[] p, DateOnly primero, DateOnly hoy)
    {
        decimal vencera = 0;
        double usado = 0;
        // Mas alla del pronostico no se sabe cuanto se vende: lo que vence despues no se da por perdido.
        var horizonte = primero.AddMonths(p.Length);
        foreach (var l in lotes.Where(l => l.Cantidad > 0 && l.Vence is not null).OrderBy(l => l.Vence))
        {
            var sale = Math.Clamp(Vende(p, primero, hoy, l.Vence!.Value) - usado, 0, (double)l.Cantidad);
            usado += sale;
            if (l.Vence <= horizonte) { vencera += l.Cantidad - (decimal)sale; }
        }
        var proximo = lotes.Where(l => l.Cantidad > 0 && l.Vence >= hoy).Min(l => l.Vence);
        return (Math.Round(vencera, 2), proximo);
    }

    /// <summary>Lo que se venderia desde hoy hasta el dia anterior a <paramref name="hasta"/>, repartiendo cada mes por dias.</summary>
    internal static double Vende(double[] p, DateOnly primero, DateOnly hoy, DateOnly hasta)
    {
        double total = 0;
        for (var i = 0; i < p.Length; i++)
        {
            var mes = primero.AddMonths(i);
            var dias = DateTime.DaysInMonth(mes.Year, mes.Month);
            var desde = Math.Max(mes.DayNumber, hoy.DayNumber);
            var fin = Math.Min(mes.AddDays(dias).DayNumber, hasta.DayNumber);
            if (fin > desde) { total += Math.Max(0, p[i]) * (fin - desde) / dias; }
        }
        return total;
    }

    /// <summary>La referencia de una prenda: el codigo sin la talla.</summary>
    public static string Referencia(string articulo, string separador)
    {
        var i = string.IsNullOrEmpty(separador) ? -1 : articulo.LastIndexOf(separador, StringComparison.Ordinal);
        return i > 0 ? articulo[..i].Trim() : articulo.Trim();
    }

    /// <summary>Una talla que no alcanza: si la referencia completa alcanza, el problema es el reparto de tallas. Con existencias para mas de lo que dura la temporada, conviene rebajar.</summary>
    public static Estado Ropa(Estado e, bool referenciaAlcanza, double? alcanza, PronosticoOpciones o)
        => e == PronosticoSemaforo.ComprarYa ? (referenciaAlcanza ? PronosticoEstados.FaltanTallas : PronosticoEstados.ReponerYa)
            : (e == PronosticoSemaforo.Bien || e == PronosticoSemaforo.Sobra) && alcanza > o.RebajarDias ? PronosticoEstados.Rebajar
            : e;

    /// <summary>Hay existencias y no se vende hace mucho: es dinero quieto y no se sugiere comprar. Sin la fecha de la ultima venta no se sabe.</summary>
    public static bool Quieto(decimal? existencias, DateOnly? ultimaVenta, DateOnly hoy, PronosticoOpciones o)
        => existencias > 0 && ultimaVenta is { } u && hoy.DayNumber - u.DayNumber > o.QuietoDias;

    /// <summary>Lo que sirve alcanza, pero parte de un lote se venceria antes de venderse.</summary>
    public static Estado Medicamento(Estado e, decimal vencera)
        => vencera > 0 && (e == PronosticoSemaforo.Bien || e == PronosticoSemaforo.Sobra || e == PronosticoSemaforo.ContraPedido) ? PronosticoEstados.PorVencer : e;
}
