using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

// =====================================================================================================
// PRONOSTICOS (ADR-0234 y ADR-0235). Un MODELO es lo que configura el usuario: que predecir, con que datos, con que
// metodos y cuando. Cada calculo es una CORRIDA, y sus resultados se guardan aparte de los anteriores: solo cuando
// termina bien el modelo pasa a mostrar los nuevos. Una corrida que falla nunca borra ni reemplaza lo que habia.
// =====================================================================================================

/// <summary>Que predice un modelo. En la ola 3 solo se puede crear Inventario.</summary>
public enum PronosticoTipo
{
    Inventario = 1,
    Presupuesto = 2,
    Redes = 3,
    Produccion = 4,
    /// <summary>Inventario por tallas, con aviso de rebajar (ADR-0237).</summary>
    Ropa = 5,
    /// <summary>Inventario que se compra por empaque, con aviso de lo que no se mueve.</summary>
    Ferreteria = 6,
    /// <summary>Inventario con lotes que se vencen.</summary>
    Medicamentos = 7
}

public enum PronosticoCorridaEstado
{
    EnCola = 1,
    Calculando = 2,
    Lista = 3,
    /// <summary>Termino, pero hay articulos sin pronostico o con algo que revisar.</summary>
    ConAvisos = 4,
    Fallida = 5,
    Cancelada = 6,
    /// <summary>Se paso del tiempo permitido.</summary>
    TiempoAgotado = 7
}

public enum PronosticoCorridaOrigen
{
    Manual = 1,
    Programada = 2
}

public enum PronosticoResultadoEstado
{
    Listo = 1,
    /// <summary>Ningun metodo aplica (poca historia, sin ventas). No es un error.</summary>
    SinPronostico = 2,
    /// <summary>El calculo de este articulo se rompio. Los demas siguieron.</summary>
    Fallo = 3
}

public sealed class PronosticoModelo : TenantEntity, ISoftDeletable
{
    public string Nombre { get; set; } = null!;
    public PronosticoTipo Tipo { get; set; } = PronosticoTipo.Inventario;

    /// <summary>De donde salen las ventas (un DataContainer Historico). Sin FK: si borran la tabla, el modelo queda y lo dice.</summary>
    public Guid HistoricoId { get; set; }
    /// <summary>Con que existencias se compara (un DataContainer de existencias). Opcional.</summary>
    public Guid? ExistenciaId { get; set; }

    /// <summary>Ids de los metodos, separados por coma. Ver <c>PronosticoMetodos</c>.</summary>
    public string Metodos { get; set; } = "";
    /// <summary>Con cuantos anios aprende.</summary>
    public int Anios { get; set; } = 5;
    /// <summary>Cuantos de los ultimos meses se esconden para medir el error.</summary>
    public int Oculto { get; set; } = 12;
    /// <summary>Solo los que mas venden. Null: todos.</summary>
    public int? Articulos { get; set; }

    // REGLA DE EJEMPLO (E3, falta que el usuario la fije). Null = apagada. Desde la ola 5 (ADR-0236) las dos primeras solo
    // dicen si estan encendidas: cuando comprar lo dice el punto de pedido de cada articulo, y el numero ya no se usa.
    public int? ComprarYaDias { get; set; }
    public int? PedirProntoDias { get; set; }
    public int? SobraDias { get; set; }

    // REGLA DE EJEMPLO (E4): de cada 100 veces, cuantas no se debe agotar un articulo segun su importancia.
    public int NivelA { get; set; } = 98;
    public int NivelB { get; set; } = 95;
    public int NivelC { get; set; } = 90;
    /// <summary>Cuantos dias tarda en llegar un pedido, cuando no se sabe del articulo.</summary>
    public int DiasEntrega { get; set; } = 15;

    /// <summary>Columnas que agrego el usuario. Ver <c>PronosticoCampo</c>.</summary>
    public string CamposJson { get; set; } = "[]";
    /// <summary>Las reglas propias de cada tipo de modelo (ADR-0237). Ver <c>PronosticoOpciones</c>.</summary>
    public string OpcionesJson { get; set; } = "{}";

    /// <summary>Cada cuanto se calcula solo (cron de 5 campos, en la hora de la empresa). Null: solo a mano.</summary>
    public string? Cron { get; set; }
    public DateTimeOffset? ProximaAt { get; set; }
    /// <summary>Si hay una carga de datos en curso a esa hora, espera a que termine.</summary>
    public bool EsperarCarga { get; set; } = true;
    /// <summary>A quien avisar (TenantUser). Null: a nadie.</summary>
    public Guid? AvisarA { get; set; }

    /// <summary>La corrida cuyos resultados se muestran: la ultima que termino bien.</summary>
    public Guid? CorridaVigenteId { get; set; }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}

/// <summary>Un calculo de un modelo.</summary>
public sealed class PronosticoCorrida : TenantEntity
{
    public Guid ModeloId { get; set; }
    /// <summary>Consecutivo en la empresa: C-0001.</summary>
    public int Numero { get; set; }
    public PronosticoCorridaOrigen Origen { get; set; }
    public PronosticoCorridaEstado Estado { get; set; } = PronosticoCorridaEstado.EnCola;
    public Guid? PedidaPor { get; set; }

    public DateTimeOffset? IniciadaAt { get; set; }
    public DateTimeOffset? TerminadaAt { get; set; }
    /// <summary>Ultima senal de vida. Si se queda quieto, el servidor se apago a mitad.</summary>
    public DateTimeOffset? LatidoAt { get; set; }
    public int Intentos { get; set; }

    /// <summary>0 leer los datos, 1 calcular, 2 mezclar y guardar. Dice en que iba si fallo.</summary>
    public int Paso { get; set; }
    public int Total { get; set; }
    public int Listos { get; set; }
    public int SinPronostico { get; set; }
    public int Fallos { get; set; }

    /// <summary>Que paso, en palabras simples.</summary>
    public string? Detalle { get; set; }
    /// <summary>Error general, metodo que mas gana y totales (JSON). Ver <c>PronosticoResumen</c>.</summary>
    public string? ResumenJson { get; set; }
    /// <summary>Renglones de la bitacora (JSON), con tope.</summary>
    public string? BitacoraJson { get; set; }
    /// <summary>La carrera de metodos y lo ultimo que se calculo (JSON). Ver <c>PronosticoAvance</c>.</summary>
    public string? AvanceJson { get; set; }
}

/// <summary>El pronostico de un articulo en una corrida. Se escribe en bloque; solo cambia si alguien elige otro metodo para el articulo.</summary>
public sealed class PronosticoResultado : ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid CorridaId { get; set; }
    public string Articulo { get; set; } = null!;
    public PronosticoResultadoEstado Estado { get; set; }
    /// <summary>El metodo que se uso: casi siempre la mezcla de los mejores. Null si no hay pronostico.</summary>
    public string? Metodo { get; set; }
    /// <summary>Si se uso la mezcla, los metodos que promedia (ids separados por coma).</summary>
    public string? Mezcla { get; set; }
    /// <summary>De cada 100 unidades, en cuantas se equivoco. Null si no se pudo medir.</summary>
    public double? Error { get; set; }

    /// <summary>Primer mes de la historia.</summary>
    public DateOnly Desde { get; set; }
    /// <summary>La historia mes a mes (JSON, numeros).</summary>
    public string SerieJson { get; set; } = "[]";
    /// <summary>Los meses que vienen (JSON, numeros). Vacio si no hay pronostico.</summary>
    public string PronosticoJson { get; set; } = "[]";
    /// <summary>Como le fue a cada metodo (JSON).</summary>
    public string MetodosJson { get; set; } = "[]";

    public decimal Ultimos12 { get; set; }
    public decimal? Proximos12 { get; set; }
    public decimal? ProximoMes { get; set; }
    /// <summary>Por que no hay pronostico, o que conviene revisar.</summary>
    public string? Aviso { get; set; }

    /// <summary>Lo que habria dicho de los ultimos meses, sin verlos (JSON, numeros). Null si no se pudo probar.</summary>
    public string? CiegasJson { get; set; }
    /// <summary>La plata vendida en los ultimos 12 meses.</summary>
    public decimal Valor12 { get; set; }

    // Lo que dicen las ventas del articulo (ADR-0236). Null: los datos no lo traen.
    public decimal? Costo { get; set; }
    public string? Proveedor { get; set; }
    public int? DiasEntrega { get; set; }
    public DateOnly? UltimaVenta { get; set; }
    /// <summary>Cada cuantos dias se vende. Null si se ha vendido muy pocas veces.</summary>
    public double? CadaDias { get; set; }
}

/// <summary>Lo que una persona corrigio de un articulo: manda sobre lo que digan los datos. Sin fila o en null: lo de los datos.</summary>
public sealed class PronosticoArticulo : ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ModeloId { get; set; }
    public string Articulo { get; set; } = null!;
    /// <summary>A, B o C.</summary>
    public string? Importancia { get; set; }
    public int? DiasEntrega { get; set; }
    public decimal? Costo { get; set; }
    public string? Proveedor { get; set; }
    /// <summary>Presupuesto del anio o capacidad del mes, segun el tipo de modelo (ADR-0237).</summary>
    public decimal? Meta { get; set; }
    /// <summary>Cuantas unidades trae el empaque en que se compra.</summary>
    public decimal? Empaque { get; set; }
    /// <summary>Lo minimo que el proveedor despacha de este articulo (ADR-0248).</summary>
    public decimal? Minimo { get; set; }
    /// <summary>Se compra solo contra pedido (true) o se tiene siempre (false). Null: lo que diga su importancia (ADR-0245).</summary>
    public bool? ContraPedido { get; set; }
}

/// <summary>Una compra sugerida que alguien aprobo y paso a Requerimientos y Compras.</summary>
public sealed class PronosticoEnvio : TenantEntity
{
    public Guid ModeloId { get; set; }
    public string Articulo { get; set; } = null!;
    /// <summary>Lo que sugeria el sistema en ese momento.</summary>
    public decimal? Sugerida { get; set; }
    /// <summary>Lo que aprobo la persona.</summary>
    public decimal Cantidad { get; set; }
    /// <summary>La necesidad que se creo. Sin FK: si la borran, el articulo se puede volver a pedir.</summary>
    public Guid RequerimientoId { get; set; }
    /// <summary>Quien la aprobo (PlatformUser).</summary>
    public Guid? Por { get; set; }
    public DateTimeOffset EnviadoAt { get; set; }
    /// <summary>Alguien dijo que ya llego: se puede volver a pedir.</summary>
    public DateTimeOffset? LiberadoAt { get; set; }
}

/// <summary>Lo que una persona escribio en una columna que ella misma agrego.</summary>
public sealed class PronosticoCampoValor : ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ModeloId { get; set; }
    public string Articulo { get; set; } = null!;
    public string Campo { get; set; } = null!;
    public string Valor { get; set; } = "";
}

/// <summary>El unico metodo con el que una persona quiso dejar un articulo. Sin fila: usa la mezcla.</summary>
public sealed class PronosticoEleccion : ITenantScoped
{
    public Guid TenantId { get; set; }
    public Guid ModeloId { get; set; }
    public string Articulo { get; set; } = null!;
    public string Metodo { get; set; } = null!;
    /// <summary>Quien lo eligio (PlatformUser).</summary>
    public Guid? ElegidoPor { get; set; }
    public DateTimeOffset ElegidoAt { get; set; }
}
