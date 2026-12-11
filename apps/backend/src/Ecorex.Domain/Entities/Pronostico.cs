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
    Produccion = 4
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

    // REGLA DE EJEMPLO (E3, falta que el usuario la fije): dias que alcanzan las existencias. Null = apagada.
    public int? ComprarYaDias { get; set; }
    public int? PedirProntoDias { get; set; }
    public int? SobraDias { get; set; }

    /// <summary>Columnas que agrego el usuario. Ver <c>PronosticoCampo</c>.</summary>
    public string CamposJson { get; set; } = "[]";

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
    /// <summary>El metodo que se uso: casi siempre la mezcla de los 3 mejores. Null si no hay pronostico.</summary>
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
