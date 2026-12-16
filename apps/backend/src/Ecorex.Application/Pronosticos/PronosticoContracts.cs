using System.Globalization;
using System.Text.Json;
using Cronos;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;

namespace Ecorex.Application.Pronosticos;

public sealed record PronosticoRespuesta(bool Ok, string? Mensaje = null, Guid? Id = null)
{
    public static PronosticoRespuesta Mal(string mensaje) => new(false, mensaje);
    public static PronosticoRespuesta Bien(Guid? id = null) => new(true, null, id);
}

/// <summary>Lo que se llena en el asistente.</summary>
public sealed class PronosticoModeloEdit
{
    public Guid? Id { get; set; }
    public string Nombre { get; set; } = "";
    public PronosticoTipo Tipo { get; set; } = PronosticoTipo.Inventario;
    public Guid? HistoricoId { get; set; }
    public Guid? ExistenciaId { get; set; }
    public List<string> Metodos { get; set; } = [];
    public int Anios { get; set; } = 5;
    public int Oculto { get; set; } = 12;
    public int? Articulos { get; set; }
    /// <summary>Si avisa cuando lo disponible no alcanza hasta que llegue un pedido, y cuando ya toca pedir.</summary>
    public bool ComprarYa { get; set; } = true;
    public bool PedirPronto { get; set; } = true;
    public int? SobraDias { get; set; } = PronosticoSemaforo.EjemploSobra;
    public int DiasEntrega { get; set; } = PronosticoInventario.EjemploEntrega;
    public PronosticoHorario? Horario { get; set; }
    public bool EsperarCarga { get; set; } = true;
    public Guid? AvisarA { get; set; }
    /// <summary>Las reglas propias del tipo (ADR-0237).</summary>
    public PronosticoOpciones Opciones { get; set; } = new();
}

/// <summary>Un modelo, como se ve en su tarjeta.</summary>
public sealed record PronosticoModeloDto(
    Guid Id, string Nombre, PronosticoTipo Tipo, Guid HistoricoId, string? Historico, Guid? ExistenciaId, string? Existencia,
    IReadOnlyList<string> Metodos, int Anios, int Oculto, int? Articulos, bool ComprarYa, bool PedirPronto, int? SobraDias, int DiasEntrega,
    PronosticoHorario? Horario, DateTimeOffset? ProximaAt, bool EsperarCarga, Guid? AvisarA,
    PronosticoCorridaDto? Vigente, PronosticoCorridaDto? Ultima)
{
    public bool Calculando => Ultima is { Activa: true };
    /// <summary>El ultimo intento no termino: lo que se ve es de antes.</summary>
    public bool Fallo => Ultima is { Estado: PronosticoCorridaEstado.Fallida or PronosticoCorridaEstado.TiempoAgotado };
    public PronosticoOpciones Opciones { get; init; } = new();

    public PronosticoModeloEdit Editar() => new()
    {
        Id = Id,
        Nombre = Nombre,
        Tipo = Tipo,
        HistoricoId = HistoricoId,
        ExistenciaId = ExistenciaId,
        Metodos = [.. Metodos],
        Anios = Anios,
        Oculto = Oculto,
        Articulos = Articulos,
        ComprarYa = ComprarYa,
        PedirPronto = PedirPronto,
        SobraDias = SobraDias,
        DiasEntrega = DiasEntrega,
        Horario = Horario,
        EsperarCarga = EsperarCarga,
        AvisarA = AvisarA,
        Opciones = Opciones
    };
}

public sealed record PronosticoCorridaDto(
    Guid Id, Guid ModeloId, string Modelo, int Numero, PronosticoCorridaOrigen Origen, PronosticoCorridaEstado Estado, string? Quien, int Paso, int Total, int Listos, int SinPronostico, int Fallos,
    string? Detalle, PronosticoResumen? Resumen, DateTimeOffset CreadaAt, DateTimeOffset? IniciadaAt, DateTimeOffset? TerminadaAt)
{
    public string Codigo => "C-" + Numero.ToString("0000", CultureInfo.InvariantCulture);
    public bool Activa => Estado is PronosticoCorridaEstado.EnCola or PronosticoCorridaEstado.Calculando;
    public bool Termino => Estado is PronosticoCorridaEstado.Lista or PronosticoCorridaEstado.ConAvisos;
    public int Hechos => Listos + SinPronostico + Fallos;
    public TimeSpan? Tardo => TerminadaAt - IniciadaAt;
}

public sealed record PronosticoRenglon(DateTimeOffset Hora, string Tono, string Texto);

/// <summary>Como va la carrera de metodos, y lo ultimo que se calculo.</summary>
public sealed record PronosticoAvance(IReadOnlyList<PronosticoCarril> Carriles, IReadOnlyList<PronosticoTerminado> Ultimos, PronosticoMuestra? Muestra);

/// <summary>Un metodo en la carrera.</summary>
/// <param name="Error">Su error hasta ahora: pesa mas lo que mas se vende.</param>
/// <param name="Aplica">En cuantos articulos se pudo medir.</param>
public sealed record PronosticoCarril(string Id, double? Error, int Aplica);

public sealed record PronosticoTerminado(string Articulo, string? Metodo, double? Error);

/// <summary>Un articulo recien calculado: su historia y lo que dijeron de los meses escondidos los que mas se acercaron.</summary>
public sealed record PronosticoMuestra(string Articulo, DateOnly Desde, double[] Serie, int Oculto, IReadOnlyList<PronosticoMuestraLinea> Lineas);
public sealed record PronosticoMuestraLinea(string Id, double[] P);

/// <summary>Los totales de una corrida.</summary>
/// <param name="Error">Error general: pesa mas lo que mas se vende.</param>
/// <param name="Lider">El metodo que ayuda en mas articulos.</param>
/// <param name="Ganan">En cuantos articulos se usa cada metodo, en la mezcla o solo.</param>
/// <param name="Atencion">Cuantos articulos piden atencion segun las reglas del modelo.</param>
/// <param name="Serie">Los ultimos 24 meses de todos los articulos juntos.</param>
public sealed record PronosticoResumen(double? Error, string? Lider, IReadOnlyDictionary<string, int> Ganan, decimal Ultimos12, decimal Proximos12, int? Atencion, DateOnly Hasta, double[] Serie, double[] Futuro, PronosticoPropioResumen? Propio = null);

/// <summary>Lo que aprendio el modelo propio en una corrida y como le fue contra los demas (ADR-0239).</summary>
/// <param name="Curva">Error en el examen interno al empezar y despues de cada ronda.</param>
/// <param name="Error">De cada 100, en cuantas se equivoco a ciegas, con el mismo peso del error general. Null si no se pudo medir.</param>
/// <param name="Comparados">Articulos donde se pudo comparar con los demas metodos.</param>
/// <param name="Gana">Donde se equivoco menos que todos los demas metodos.</param>
/// <param name="Usa">Donde quedo en uso: solo si compite y acierta mas que lo que habia.</param>
/// <param name="NoAlcanza">Por que no pudo entrenar. Null si entreno.</param>
/// <param name="Total">Articulos con pronostico en la corrida.</param>
public sealed record PronosticoPropioResumen(PronosticoPropioModo Modo, int Articulos, int Meses, int Ejemplos, int Rondas, double[] Curva, IReadOnlyList<PronosticoSenal> Importancia,
    double? Error, int Comparados, int Gana, int Usa, IReadOnlyList<PronosticoPropioGana> Donde, string? NoAlcanza, int Total);

/// <summary>Un articulo donde el propio acerto mas que todos: con cuanto y quien le sigue.</summary>
public sealed record PronosticoPropioGana(string Articulo, double Error, string Sigue, double ErrorSigue);

/// <summary>Un articulo en la tabla de resultados.</summary>
public sealed class PronosticoFila
{
    public required string Articulo { get; init; }
    public PronosticoResultadoEstado Resultado { get; init; }
    /// <summary>Primer mes de <see cref="Serie"/>.</summary>
    public DateOnly Desde { get; init; }
    public double[] Serie { get; init; } = [];
    public double[] Pronostico { get; init; } = [];
    public string? Metodo { get; init; }
    /// <summary>Los metodos que promedia, si usa la mezcla.</summary>
    public IReadOnlyList<string> Mezcla { get; init; } = [];
    /// <summary>Una persona dejo este articulo con un solo metodo.</summary>
    public bool Fijo { get; init; }
    public double? Error { get; init; }
    public decimal Ultimos12 { get; init; }
    public decimal? Proximos12 { get; init; }
    public decimal? ProximoMes { get; init; }
    public string? Aviso { get; init; }

    public decimal? Existencias { get; init; }
    public decimal? EnCamino { get; init; }
    /// <summary>El dato de existencias esta viejo.</summary>
    public bool Viejo { get; init; }
    /// <summary>Dias que alcanza lo que hay mas lo que viene en camino. Null si no se sabe; mas de un anio es <see cref="PronosticoSemaforo.MasDeUnAnio"/>.</summary>
    public double? Alcanza { get; init; }
    public PronosticoSemaforo.Estado Estado { get; init; } = PronosticoSemaforo.SinPronostico;

    /// <summary>Cuanto comprar y por que. Null si no hay pronostico.</summary>
    public Reposicion? Compra { get; init; }
    /// <summary>A, B o C: mientras mas importante, mas reserva.</summary>
    public string Importancia { get; init; } = "C";
    /// <summary>La puso una persona.</summary>
    public bool ImportanciaAMano { get; init; }
    /// <summary>De cada 100 veces, cuantas no se debe agotar.</summary>
    public int Nivel { get; init; }
    /// <summary>Lo que mueve en el anio. Ver <see cref="PronosticoTabla.Base"/>.</summary>
    public decimal Dinero { get; init; }
    /// <summary>Cuantos dias tarda en llegar un pedido, y si se sabe de este articulo o es el general del modelo.</summary>
    public int Entrega { get; init; }
    public bool EntregaGeneral { get; init; }
    public string? Proveedor { get; init; }
    public decimal? Costo { get; init; }
    /// <summary>Lo que se escribio a mano de este articulo.</summary>
    public PronosticoArticuloEdit Corregido { get; init; } = new();
    public DateOnly? UltimaVenta { get; init; }
    /// <summary>Cada cuantos dias se vende. Null si se ha vendido muy pocas veces.</summary>
    public double? CadaDias { get; init; }
    /// <summary>Ya se mando a Compras y todavia no llega.</summary>
    public PronosticoEnvioDto? Envio { get; init; }

    // ---- Ola 6 (ADR-0237): lo propio de cada tipo de modelo ----
    /// <summary>Presupuesto aprobado del anio o capacidad del mes, escrita por una persona.</summary>
    public decimal? Meta { get; init; }
    public decimal? Empaque { get; init; }
    /// <summary>Lo minimo que despacha el proveedor.</summary>
    public decimal? Minimo { get; init; }
    /// <summary>Presupuesto: lo previsto para 12 meses contra lo aprobado, en porcentaje.</summary>
    public double? Diferencia { get; init; }
    /// <summary>Redes: los proximos 12 meses contra los ultimos 12, en porcentaje.</summary>
    public double? Cambio { get; init; }
    /// <summary>Produccion: lo del proximo mes como porcentaje de la capacidad.</summary>
    public double? Uso { get; init; }
    /// <summary>Medicamentos: lo que se venceria antes de venderse, y el vencimiento mas cercano.</summary>
    public decimal Vencera { get; init; }
    public DateOnly? Vence { get; init; }
    public IReadOnlyList<PronosticoOtros.Lote> Lotes { get; init; } = [];
    /// <summary>Lo que ya se pidio y viene, pedido por pedido.</summary>
    public IReadOnlyList<PronosticoCamino> Camino { get; init; } = [];
    /// <summary>Ropa: el articulo sin la talla.</summary>
    public string? Referencia { get; init; }
    /// <summary>Ferreteria: hay existencias y no se vende hace mucho.</summary>
    public bool Quieto { get; init; }
    /// <summary>Lo que vale lo que hay en bodega.</summary>
    public decimal? EnBodega => Existencias * Costo;

    /// <summary>Lo que cuesta la compra sugerida. Null si no se sabe.</summary>
    public decimal? CuestaComprar => Compra?.Sugerida * Costo;
    public DateOnly PrimerMes => Desde.AddMonths(Serie.Length);
}

public sealed record PronosticoTabla(IReadOnlyList<PronosticoFila> Filas, IReadOnlyList<PronosticoCampo> Campos, IReadOnlyDictionary<(string Articulo, string Campo), string> Valores, DateOnly Hoy)
{
    /// <summary>Que no se agote: de cada 100 veces, segun la importancia.</summary>
    public int NivelA { get; init; }
    public int NivelB { get; init; }
    public int NivelC { get; init; }
    public InventarioBase Base { get; init; }
    public PronosticoTipo Tipo { get; init; }
    public PronosticoOpciones Opciones { get; init; } = new();
}

/// <summary>Lo que una persona corrige de un articulo. Null: lo que digan los datos.</summary>
public sealed record PronosticoArticuloEdit(int? Entrega = null, decimal? Costo = null, string? Proveedor = null, decimal? Meta = null, decimal? Empaque = null)
{
    /// <summary>Comprarlo solo contra pedido (true) o tenerlo siempre (false), sin importar lo que diga su importancia.</summary>
    public bool? ContraPedido { get; init; }
    /// <summary>Lo minimo que despacha el proveedor.</summary>
    public decimal? Minimo { get; init; }
}

/// <summary>Unidades que vienen en camino.</summary>
/// <param name="Documento">La orden o factura con que se pidieron.</param>
public sealed record PronosticoCamino(decimal Cantidad, DateOnly? Llega, string? Documento);

/// <summary>Lo que una persona aprueba comprar.</summary>
public sealed record PronosticoCompra(string Articulo, decimal Cantidad);

/// <summary>Una compra aprobada.</summary>
/// <param name="Estado">Como va en Compras. Null si alli la borraron.</param>
/// <param name="Abierta">Todavia no llega: no se puede pedir otra vez.</param>
/// <param name="Vendido">Lo que se ha vendido desde que se aprobo. Solo en el libro.</param>
public sealed record PronosticoEnvioDto(Guid Id, string Articulo, DateTimeOffset EnviadoAt, decimal? Sugerida, decimal Cantidad, string? Quien, RequerimientoEstado? Estado, bool Abierta, decimal? Vendido = null);

/// <summary>El libro de resultados: que tanto se ha podido confiar en el modelo.</summary>
/// <param name="Meses">Lo que se predijo y lo que paso, del mes mas viejo al mas nuevo.</param>
/// <param name="Metodos">Como le fue a cada metodo, del mejor al peor.</param>
/// <param name="Calor">El error de cada metodo en los articulos que mas venden.</param>
public sealed record PronosticoLibro(IReadOnlyList<PronosticoLibroMes> Meses, IReadOnlyList<PronosticoLibroMetodo> Metodos, IReadOnlyList<PronosticoLibroArticulo> Calor, IReadOnlyList<PronosticoEnvioDto> Envios);

/// <param name="Guardado">Se habia guardado antes de que pasara. Si no, es lo que habria dicho sin ver esos meses.</param>
public sealed record PronosticoLibroMes(DateOnly Mes, double Predicho, double Real, bool Guardado)
{
    public double? Error => Real > 0 ? Math.Abs(Predicho - Real) / Real * 100 : null;
}

/// <param name="Articulos">En cuantos articulos se usa, solo o en la mezcla.</param>
public sealed record PronosticoLibroMetodo(string Id, double? Error, int Articulos);
public sealed record PronosticoLibroArticulo(string Articulo, IReadOnlyDictionary<string, double> Errores);

/// <summary>La prueba con los meses escondidos: comprar como antes o con el pronostico.</summary>
/// <param name="EnDinero">La bodega se mide en dinero; si no se conocen los costos, en unidades.</param>
public sealed record PronosticoPrueba(DateOnly Desde, IReadOnlyList<PruebaMes> Meses, int Articulos, bool EnDinero);

/// <summary>Como le fue a un metodo con un articulo, para mostrarlo.</summary>
/// <param name="De">Solo en la mezcla: los metodos que promedia.</param>
public sealed record PronosticoMetodoNota(string Id, double? Error, string Nota, bool Sirve, bool Fallo, IReadOnlyList<string>? De = null);

public sealed record PronosticoOpcion(Guid Id, string Nombre);

/// <summary>Que tan urgente es cada articulo, segun lo que hay y lo que tarda en llegar un pedido. REGLA DE EJEMPLO (E3).</summary>
public static class PronosticoSemaforo
{
    public const int EjemploSobra = 180;
    public const double MasDeUnAnio = 9999;

    public sealed record Estado(string Texto, string Tono, int Orden, bool Atencion);

    public static readonly Estado ComprarYa = new("Comprar ya", "rose", 0, true);
    public static readonly Estado PedirPronto = new("Pedir pronto", "amber", 1, true);
    public static readonly Estado Bien = new("Bien", "green", 2, false);
    public static readonly Estado Sobra = new("Sobra", "blue", 3, false);
    /// <summary>No se guarda: se compra cuando un cliente lo pide (ADR-0245).</summary>
    public static readonly Estado ContraPedido = new("Contra pedido", "slate", 4, false);
    public static readonly Estado SinExistencias = new("Sin existencias", "slate", 4, false);
    public static readonly Estado SinPronostico = new("Sin pron\u00f3stico", "slate", 5, true);
    /// <summary>El modelo no compara con existencias: solo dice que ya hay pronostico.</summary>
    public static readonly Estado Listo = new("Listo", "green", 2, false);

    /// <summary>Para cuantos dias alcanza, gastando mes a mes lo que dice el pronostico.</summary>
    /// <param name="p">El pronostico, desde <paramref name="primerMes"/>.</param>
    public static double? Alcanza(decimal? disponible, double[] p, DateOnly primerMes, DateOnly hoy)
    {
        if (disponible is not { } d || p.Length == 0) { return null; }
        var queda = (double)d;
        if (queda <= 0) { return 0; }
        double dias = 0;
        for (var i = 0; i < p.Length; i++)
        {
            var mes = primerMes.AddMonths(i);
            var delMes = DateTime.DaysInMonth(mes.Year, mes.Month);
            var faltan = mes.AddDays(delMes).DayNumber - Math.Max(mes.DayNumber, hoy.DayNumber);
            if (faltan <= 0) { continue; } // ese mes ya paso
            var gasta = p[i] * faltan / delMes;
            if (gasta >= queda && gasta > 0) { return dias + faltan * queda / gasta; }
            queda -= gasta;
            dias += faltan;
        }
        return MasDeUnAnio;
    }

    /// <param name="r">Null si no hay pronostico.</param>
    public static Estado De(bool conExistencias, Reposicion? r, double? alcanza, bool comprarYa, bool pedirPronto, int? sobra)
        => r is null ? SinPronostico
            : !conExistencias ? Listo
            : r.ContraPedido ? ContraPedido
            : r.Disponible is not { } hay ? SinExistencias
            : comprarYa && (double)hay < r.MientrasLlega ? ComprarYa
            : pedirPronto && hay < r.PuntoPedido ? PedirPronto
            : sobra is { } s && alcanza > s ? Sobra
            : Bien;
}

public enum PronosticoCada { Dia, Semana, Mes }

/// <summary>Cada cuanto se calcula solo un modelo, en la hora de la empresa.</summary>
/// <param name="Dia">Dia de la semana (0 domingo a 6 sabado) o del mes (1 a 28), segun <paramref name="Cada"/>.</param>
public sealed record PronosticoHorario(PronosticoCada Cada, int Dia, TimeOnly Hora)
{
    private static readonly CultureInfo Co = CultureInfo.GetCultureInfo("es-CO");
    private static readonly string[] Dias = ["domingo", "lunes", "martes", "mi\u00e9rcoles", "jueves", "viernes", "s\u00e1bado"];

    public string Cron() => Cada switch
    {
        PronosticoCada.Dia => $"{Hora.Minute} {Hora.Hour} * * *",
        PronosticoCada.Semana => $"{Hora.Minute} {Hora.Hour} * * {Math.Clamp(Dia, 0, 6)}",
        _ => $"{Hora.Minute} {Hora.Hour} {Math.Clamp(Dia, 1, 28)} * *"
    };

    public string Texto() => Cada switch
    {
        PronosticoCada.Dia => "Todos los d\u00edas",
        PronosticoCada.Semana => "Cada " + Dias[Math.Clamp(Dia, 0, 6)],
        _ => $"El d\u00eda {Dia} de cada mes"
    } + ", " + Hora.ToString("h:mm", CultureInfo.InvariantCulture) + (Hora.Hour < 12 ? " a. m." : " p. m.");

    public static PronosticoHorario? De(string? cron)
    {
        var p = (cron ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (p.Length != 5 || !int.TryParse(p[0], out var m) || !int.TryParse(p[1], out var h) || m is < 0 or > 59 || h is < 0 or > 23) { return null; }
        var hora = new TimeOnly(h, m);
        return int.TryParse(p[4], out var sem) ? new(PronosticoCada.Semana, sem, hora) : int.TryParse(p[2], out var dia) ? new(PronosticoCada.Mes, dia, hora) : new(PronosticoCada.Dia, 0, hora);
    }

    /// <summary>La proxima vez, en UTC. Null si no hay horario.</summary>
    public static DateTimeOffset? Proxima(string? cron, DateTimeOffset despuesDe, TimeZoneInfo zona)
        => De(cron) is { } h ? CronExpression.Parse(h.Cron()).GetNextOccurrence(despuesDe, zona)?.ToUniversalTime() : null;
}

/// <summary>Las columnas del sistema que se pueden usar en las formulas de los campos.</summary>
public static class PronosticoColumnas
{
    public static readonly IReadOnlyList<CampoBase> Sistema =
    [
        new("articulo", "Art\u00edculo", FormulaTipo.Texto),
        new("estado", "Estado", FormulaTipo.Texto),
        new("existencias", "Existencias", FormulaTipo.Numero),
        new("en_camino", "En camino", FormulaTipo.Numero),
        new("alcanza_dias", "Alcanza para (d\u00edas)", FormulaTipo.Numero),
        new("proximo_mes", "Pr\u00f3ximo mes", FormulaTipo.Numero),
        new("proximos_12", "Pr\u00f3ximos 12 meses", FormulaTipo.Numero),
        new("ultimos_12", "\u00daltimos 12 meses", FormulaTipo.Numero),
        new("metodo", "M\u00e9todo", FormulaTipo.Texto),
        new("error_pct", "Error a ciegas (%)", FormulaTipo.Numero),
        new("importancia", "Importancia", FormulaTipo.Texto),
        new("dias_entrega", "D\u00edas de entrega", FormulaTipo.Numero),
        new("reserva", "Reserva", FormulaTipo.Numero),
        new("punto_pedido", "Punto de pedido", FormulaTipo.Numero),
        new("compra_sugerida", "Compra sugerida", FormulaTipo.Numero),
        new("costo_unidad", "Costo por unidad", FormulaTipo.Numero),
        new("proveedor_usual", "Proveedor usual", FormulaTipo.Texto),
        // Ola 6 (ADR-0237): lo propio de cada tipo de modelo. Vacio en los tipos que no lo usan.
        new("aprobado", "Presupuesto aprobado", FormulaTipo.Numero),
        new("diferencia_pct", "Diferencia (%)", FormulaTipo.Numero),
        new("cambio_pct", "Cambio (%)", FormulaTipo.Numero),
        new("capacidad", "Capacidad al mes", FormulaTipo.Numero),
        new("uso_pct", "Uso previsto (%)", FormulaTipo.Numero),
        new("referencia", "Referencia", FormulaTipo.Texto),
        new("empaque", "Unidades por empaque", FormulaTipo.Numero),
        new("pedido_minimo", "Pedido m\u00ednimo", FormulaTipo.Numero),
        new("dinero_bodega", "Dinero en bodega", FormulaTipo.Numero),
        new("se_vencerian", "Se vencer\u00edan", FormulaTipo.Numero)
    ];

    public static object? Valor(PronosticoFila f, string clave) => clave switch
    {
        "articulo" => f.Articulo,
        "estado" => f.Estado.Texto,
        "existencias" => (double?)f.Existencias,
        "en_camino" => (double?)f.EnCamino,
        "alcanza_dias" => f.Alcanza,
        "proximo_mes" => (double?)f.ProximoMes,
        "proximos_12" => (double?)f.Proximos12,
        "ultimos_12" => (double)f.Ultimos12,
        "metodo" => PronosticoMetodos.De(f.Metodo)?.Corto,
        "error_pct" => f.Error,
        "importancia" => f.Importancia,
        "dias_entrega" => (double)f.Entrega,
        "reserva" => f.Compra?.Reserva,
        "punto_pedido" => (double?)f.Compra?.PuntoPedido,
        "compra_sugerida" => (double?)f.Compra?.Sugerida,
        "costo_unidad" => (double?)f.Costo,
        "aprobado" or "capacidad" => (double?)f.Meta,
        "diferencia_pct" => f.Diferencia,
        "cambio_pct" => f.Cambio,
        "uso_pct" => f.Uso,
        "referencia" => f.Referencia,
        "empaque" => (double?)f.Empaque,
        "pedido_minimo" => (double?)f.Minimo,
        "dinero_bodega" => (double?)f.EnBodega,
        "se_vencerian" => f.Lotes.Count > 0 ? (double)f.Vencera : null,
        "proveedor_usual" => f.Proveedor,
        _ => null
    };

    /// <summary>Lo que se escribio a mano en un campo, en su tipo.</summary>
    public static object? Escrito(PronosticoCampo c, string? v) => c.Tipo switch
    {
        CampoTipo.SiNo => v == "1",
        _ when string.IsNullOrEmpty(v) => null,
        CampoTipo.Numero => PronosticoFormula.Numero(v),
        CampoTipo.Fecha => PronosticoFormula.Fecha(v),
        _ => v
    };
}

public interface IPronosticoService
{
    Task<IReadOnlyList<PronosticoModeloDto>> ListarAsync(CancellationToken ct = default);
    Task<PronosticoModeloDto?> ObtenerAsync(Guid id, CancellationToken ct = default);
    /// <summary>Crea o cambia un modelo. No calcula: para eso esta <see cref="CalcularAsync"/>.</summary>
    Task<PronosticoRespuesta> GuardarAsync(PronosticoModeloEdit m, CancellationToken ct = default);
    Task<PronosticoRespuesta> EliminarAsync(Guid id, Guid actor, CancellationToken ct = default);
    Task<PronosticoRespuesta> ProgramarAsync(Guid id, PronosticoHorario? horario, bool esperarCarga, Guid? avisarA, CancellationToken ct = default);
    /// <summary>Si el modelo propio compite, solo observa o esta apagado (ADR-0239). Cuenta desde el proximo calculo.</summary>
    Task<PronosticoRespuesta> PropioAsync(Guid id, PronosticoPropioModo modo, CancellationToken ct = default);
    /// <summary>Lo que daria cada escenario sobre el pronostico vigente, en el mismo orden (ADR-0240). Null si el modelo no es de inventario o no tiene calculo.</summary>
    Task<IReadOnlyList<PronosticoQueSiCifras>?> QueSiAsync(Guid modeloId, IReadOnlyList<PronosticoQueSi> casos, CancellationToken ct = default);
    /// <summary>Guarda un escenario en el modelo. Sin nombre, se nombra con lo que cambia.</summary>
    Task<PronosticoRespuesta> GuardarQueSiAsync(Guid modeloId, PronosticoQueSi escenario, CancellationToken ct = default);
    Task<PronosticoRespuesta> BorrarQueSiAsync(Guid modeloId, int indice, CancellationToken ct = default);
    /// <summary>Personas a las que se puede avisar.</summary>
    Task<IReadOnlyList<PronosticoOpcion>> PersonasAsync(CancellationToken ct = default);

    /// <summary>Pone el calculo en la fila. Si ya hay uno andando, lo dice.</summary>
    Task<PronosticoRespuesta> CalcularAsync(Guid id, Guid? actor, PronosticoCorridaOrigen origen = PronosticoCorridaOrigen.Manual, CancellationToken ct = default);
    Task<PronosticoRespuesta> CancelarAsync(Guid corridaId, CancellationToken ct = default);
    Task<IReadOnlyList<PronosticoCorridaDto>> CorridasAsync(Guid? modeloId, int cuantas = 50, CancellationToken ct = default);
    Task<(PronosticoCorridaDto Corrida, IReadOnlyList<PronosticoRenglon> Bitacora, PronosticoAvance? Avance)?> CorridaAsync(Guid corridaId, CancellationToken ct = default);

    Task<PronosticoTabla?> TablaAsync(Guid modeloId, CancellationToken ct = default);
    /// <summary>Como le fue a cada metodo con un articulo.</summary>
    Task<IReadOnlyList<PronosticoMetodoNota>> MetodosAsync(Guid modeloId, string articulo, CancellationToken ct = default);
    /// <summary>Deja un articulo con un solo metodo, desde ya y en los proximos calculos. Null: vuelve a la mezcla.</summary>
    Task<PronosticoRespuesta> ElegirAsync(Guid modeloId, string articulo, string? metodo, Guid? quien, CancellationToken ct = default);
    Task<PronosticoRespuesta> GuardarCamposAsync(Guid modeloId, IReadOnlyList<PronosticoCampo> campos, CancellationToken ct = default);
    Task<PronosticoRespuesta> EscribirAsync(Guid modeloId, string articulo, string campo, string? valor, CancellationToken ct = default);

    // ---- Inventario (ADR-0236) ----

    /// <summary>Cuanta reserva guardar segun la importancia, y que tan importantes son algunos articulos.</summary>
    /// <param name="importancias">Articulo y su importancia (A, B, C). Null: la que le toque por el dinero que mueve.</param>
    /// <param name="contraPedido">Las importancias que se compran contra pedido, por ejemplo "C". Null: como estaba.</param>
    Task<PronosticoRespuesta> ImportanciaAsync(Guid modeloId, int nivelA, int nivelB, int nivelC, IReadOnlyDictionary<string, string?> importancias, string? contraPedido = null, (int A, int B)? cortes = null, CancellationToken ct = default);
    /// <summary>Corrige los dias de entrega, el costo y el proveedor de un articulo.</summary>
    Task<PronosticoRespuesta> CorregirAsync(Guid modeloId, string articulo, PronosticoArticuloEdit datos, CancellationToken ct = default);
    /// <summary>Cambia solo si un articulo se compra contra pedido. Lo demas que le hayan corregido queda igual.</summary>
    Task<PronosticoRespuesta> ComoSeCompraAsync(Guid modeloId, string articulo, bool contraPedido, CancellationToken ct = default);
    /// <summary>Crea las necesidades en Requerimientos y Compras. Todas o ninguna.</summary>
    /// <param name="para">Para cuando se necesita.</param>
    Task<PronosticoRespuesta> AprobarAsync(Guid modeloId, IReadOnlyList<PronosticoCompra> compras, DateOnly? para, Guid? quien, CancellationToken ct = default);
    /// <summary>Ya llego lo que se pidio de un articulo: se puede volver a pedir.</summary>
    Task<PronosticoRespuesta> LiberarAsync(Guid modeloId, string articulo, CancellationToken ct = default);
    Task<PronosticoLibro?> LibroAsync(Guid modeloId, CancellationToken ct = default);
    /// <summary>Repite los meses escondidos comprando con el pronostico. Null si todavia no se puede.</summary>
    Task<PronosticoPrueba?> ProbarAsync(Guid modeloId, CancellationToken ct = default);
    /// <summary>Todo lo que muestra el informe de compra (ADR-0248). Null si el modelo no es de inventario, no tiene existencias o no se ha calculado.</summary>
    Task<InformeDatos?> InformeAsync(Guid modeloId, CancellationToken ct = default);
}

/// <summary>El trabajo en segundo plano (lo llama PronosticoWorker, en el contexto de cada empresa).</summary>
public interface IPronosticoCalculador
{
    /// <summary>Modelos, de todas las empresas, a los que les llego la hora de calcularse.</summary>
    Task<IReadOnlyList<(Guid TenantId, Guid ModeloId)>> VencidosAsync(CancellationToken ct = default);
    /// <summary>Pone en la fila un modelo vencido y deja lista su proxima vez.</summary>
    Task EncolarVencidoAsync(Guid modeloId, CancellationToken ct = default);
    /// <summary>Corridas en la fila, de todas las empresas.</summary>
    Task<IReadOnlyList<(Guid TenantId, Guid CorridaId)>> PendientesAsync(CancellationToken ct = default);
    /// <summary>Vuelve a poner en la fila lo que quedo a medias si el servidor se apago.</summary>
    Task RecuperarAsync(CancellationToken ct = default);
    Task ProcesarAsync(Guid corridaId, CancellationToken ct = default);
}

/// <summary>Un problema que se le puede explicar a la persona tal cual.</summary>
public sealed class PronosticoException(string mensaje) : Exception(mensaje);

internal static class PronosticoJson
{
    private static readonly JsonSerializerOptions Opciones = new(JsonSerializerDefaults.Web);
    public static string De<T>(T v) => JsonSerializer.Serialize(v, Opciones);

    public static T? Leer<T>(string? json) where T : class
    {
        if (string.IsNullOrEmpty(json)) { return null; }
        try { return JsonSerializer.Deserialize<T>(json, Opciones); }
        catch (JsonException) { return null; }
    }
}
