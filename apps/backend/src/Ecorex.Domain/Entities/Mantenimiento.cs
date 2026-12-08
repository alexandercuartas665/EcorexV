using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

// =====================================================================================================
// Modulo de MANTENIMIENTOS (ADR-0225, ola 1): equipos propios y de clientes, su hoja de vida y las
// estructuras configurables por tipo de equipo. Todas tenant-scoped (TenantId + filtro global), migracion dual.
// =====================================================================================================

/// <summary>De quien es un bloque de campos (ADR-0225).</summary>
public enum MttoBloqueAmbito
{
    /// <summary>Seccion propia de un solo tipo de equipo.</summary>
    Propio = 1,
    /// <summary>Bloque de la biblioteca: se asocia a varios tipos y un cambio se ve en todos.</summary>
    Biblioteca = 2,
    /// <summary>Campos de la grilla: aplican a todos los equipos sin importar el tipo (un bloque por tenant).</summary>
    Grilla = 3
}

/// <summary>Forma de un bloque: campos sueltos o una tabla con filas.</summary>
public enum MttoBloqueKind
{
    Campos = 1,
    Tabla = 2
}

/// <summary>Estado operativo de un equipo.</summary>
public enum MttoEquipoEstado
{
    Operativo = 1,
    EnObservacion = 2,
    EnMantenimiento = 3,
    FueraDeServicio = 4
}

/// <summary>Criticidad del equipo para la operacion.</summary>
public enum MttoCriticidad
{
    Baja = 1,
    Media = 2,
    Alta = 3
}

/// <summary>Tipo de intervencion registrada en la hoja de vida.</summary>
public enum MttoIntervencionTipo
{
    Preventivo = 1,
    Correctivo = 2,
    Inspeccion = 3,
    Instalacion = 4,
    Mejora = 5,
    Calibracion = 6
}

/// <summary>
/// Tipo de equipo (la ESTRUCTURA): define la ilustracion, las marcas/modelos y las secciones de la ficha tecnica
/// (via <see cref="MttoTipoSeccion"/>). Borrado logico.
/// </summary>
public sealed class MttoTipoEquipo : TenantEntity, ISoftDeletable
{
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Clave de la ilustracion animada: motor, compresor, planta, aire, bomba, montacargas, servidor, vehiculo.</summary>
    public string Ilustracion { get; set; } = "motor";

    /// <summary>Tono de color de la ilustracion: blue, green, amber, rose, violet, slate.</summary>
    public string Tono { get; set; } = "blue";

    /// <summary>Frecuencia sugerida del preventivo, en dias (informativa en la ola 1).</summary>
    public int? FrecuenciaDias { get; set; }

    /// <summary>Marcas y sus modelos en JSON: [{"marca":"WEG","modelos":["W22"]}].</summary>
    public string? MarcasJson { get; set; }

    public int Orden { get; set; }

    public bool Activo { get; set; } = true;

    public ICollection<MttoTipoSeccion> Secciones { get; set; } = new List<MttoTipoSeccion>();

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}

/// <summary>
/// Bloque de campos o de tabla. TODA seccion de una ficha es un bloque; su <see cref="Ambito"/> dice si es propio de
/// un tipo, de la biblioteca (compartido) o de la grilla. Borrado logico.
/// </summary>
public sealed class MttoBloque : TenantEntity, ISoftDeletable
{
    public string Nombre { get; set; } = string.Empty;

    public MttoBloqueKind Kind { get; set; } = MttoBloqueKind.Campos;

    public MttoBloqueAmbito Ambito { get; set; } = MttoBloqueAmbito.Propio;

    public string? Descripcion { get; set; }

    public ICollection<MttoCampo> Campos { get; set; } = new List<MttoCampo>();

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}

/// <summary>Seccion de un tipo de equipo: apunta a un bloque (propio o de la biblioteca) con su orden.</summary>
public sealed class MttoTipoSeccion : TenantEntity
{
    public Guid TipoEquipoId { get; set; }
    public MttoTipoEquipo? TipoEquipo { get; set; }

    public Guid BloqueId { get; set; }
    public MttoBloque? Bloque { get; set; }

    public int Orden { get; set; }
}

/// <summary>
/// Campo de un bloque (en un bloque de tabla, una columna). Tipos: Text, Number, Date, Bool, Select, MultiSelect,
/// Url, Calculated (formula con {clave}), ReadOnly, User. Clave unica por bloque.
/// </summary>
public sealed class MttoCampo : TenantEntity
{
    public Guid BloqueId { get; set; }
    public MttoBloque? Bloque { get; set; }

    /// <summary>Clave estable (slug). No cambia aunque cambie la etiqueta.</summary>
    public string FieldKey { get; set; } = string.Empty;

    public string Label { get; set; } = string.Empty;

    public string Type { get; set; } = "Text";

    /// <summary>Opciones (Select/MultiSelect: array de strings) o formula (Calculated: string), en JSON.</summary>
    public string? OptionsJson { get; set; }

    /// <summary>Unidad que se muestra junto al valor (kW, rpm, h...).</summary>
    public string? Unidad { get; set; }

    public bool Required { get; set; }

    public bool ShowInFilter { get; set; } = true;

    /// <summary>Se ofrece como columna de la grilla de equipos.</summary>
    public bool ShowInGrid { get; set; }

    public string? Description { get; set; }

    public int Orden { get; set; }
}

/// <summary>
/// Equipo (propio o de un cliente) con su hoja de vida. Codigo consecutivo por tenant. Borrado logico y
/// concurrencia optimista.
/// </summary>
public sealed class MttoEquipo : TenantEntity, ISoftDeletable, IVersioned
{
    /// <summary>Codigo consecutivo legible (EQ-0001).</summary>
    public string Codigo { get; set; } = string.Empty;

    public string Nombre { get; set; } = string.Empty;

    public Guid TipoEquipoId { get; set; }
    public MttoTipoEquipo? TipoEquipo { get; set; }

    /// <summary>Cliente duenio (Tercero del Directorio). Null = equipo propio del tenant.</summary>
    public Guid? ClienteId { get; set; }
    public Tercero? Cliente { get; set; }

    public string? Sede { get; set; }
    public string? Ubicacion { get; set; }
    public string? Marca { get; set; }
    public string? Modelo { get; set; }
    public string? Serial { get; set; }

    public MttoEquipoEstado Estado { get; set; } = MttoEquipoEstado.Operativo;

    public MttoCriticidad Criticidad { get; set; } = MttoCriticidad.Media;

    /// <summary>Responsable del equipo (TenantUser).</summary>
    public Guid? ResponsableTenantUserId { get; set; }

    public DateOnly? FechaInstalacion { get; set; }

    public string? Notas { get; set; }

    /// <summary>Marca de color de la fila en la grilla (red, amber, green, blue, violet). Null = sin marca.</summary>
    public string? MarcaColor { get; set; }

    /// <summary>Ilustracion animada propia del equipo (clave de la galeria). Null = la de su tipo.</summary>
    public string? Ilustracion { get; set; }

    /// <summary>Tono de color propio de la ilustracion. Null = el de su tipo.</summary>
    public string? Tono { get; set; }

    /// <summary>Donde esta fisicamente el equipo respecto al taller (G3). Cambia SOLO con un movimiento
    /// (<see cref="MttoMovimiento"/>): recibir, recogida, listo para entregar, entrega.</summary>
    public MttoCustodia Custodia { get; set; } = MttoCustodia.EnSitio;

    /// <summary>Desde cuando esta en la custodia actual (UTC).</summary>
    public DateTimeOffset? CustodiaDesde { get; set; }

    public long Version { get; set; }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}

/// <summary>Valor de un campo de la ficha para un equipo (EAV, como texto). Clave logica: (EquipoId, CampoId).</summary>
public sealed class MttoEquipoValor : TenantEntity
{
    public Guid EquipoId { get; set; }
    public MttoEquipo? Equipo { get; set; }

    public Guid CampoId { get; set; }
    public MttoCampo? Campo { get; set; }

    public string? Value { get; set; }
}

/// <summary>Fila de una seccion de tabla de un equipo. Las celdas van en JSON: {"clave":"valor"}.</summary>
public sealed class MttoEquipoFila : TenantEntity
{
    public Guid EquipoId { get; set; }
    public MttoEquipo? Equipo { get; set; }

    public Guid BloqueId { get; set; }
    public MttoBloque? Bloque { get; set; }

    public int Orden { get; set; }

    public string ValoresJson { get; set; } = "{}";
}

/// <summary>Intervencion de la hoja de vida (preventivo, correctivo, inspeccion...). Borrado logico.</summary>
public sealed class MttoIntervencion : TenantEntity, ISoftDeletable
{
    public Guid EquipoId { get; set; }
    public MttoEquipo? Equipo { get; set; }

    public DateOnly Fecha { get; set; }

    public MttoIntervencionTipo Tipo { get; set; } = MttoIntervencionTipo.Preventivo;

    public string Titulo { get; set; } = string.Empty;

    public string? Descripcion { get; set; }

    public Guid? TecnicoTenantUserId { get; set; }

    public string? TecnicoNombre { get; set; }

    public decimal? Costo { get; set; }

    public decimal? Horas { get; set; }

    /// <summary>Numero de la tarea relacionada (T00812), si la hay.</summary>
    public string? TaskNumber { get; set; }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}

// =====================================================================================================
// Ola 2 (ADR-0225): PROGRAMACION de mantenimientos. Cada programacion de un equipo, al llegar su fecha
// (menos la anticipacion), crea una ACTIVIDAD (TaskItem) del concepto de mantenimientos configurado en
// MttoAjustes: ese concepto arranca SU flujo de proceso y deja la tarjeta en SU tablero, de modo que todos
// los mantenimientos caen al mismo tablero. MttoActividad es el puente equipo <-> tarea (y la idempotencia).
// =====================================================================================================

/// <summary>Unidad de la recurrencia de una programacion.</summary>
public enum MttoRecurrenciaUnidad
{
    Dias = 1,
    Semanas = 2,
    Meses = 3
}

/// <summary>Quien queda asignado en la actividad que crea la programacion.</summary>
public enum MttoAsignacionModo
{
    /// <summary>La actividad nace sin asignar y el coordinador la reparte en el tablero.</summary>
    Coordinador = 1,
    /// <summary>Un tecnico fijo elegido en la programacion.</summary>
    TecnicoFijo = 2,
    /// <summary>El responsable de cada equipo (si no tiene, la reparte el coordinador).</summary>
    ResponsableEquipo = 3
}

/// <summary>De donde salio una actividad de mantenimiento.</summary>
public enum MttoActividadOrigen
{
    Programacion = 1,
    Falla = 2,
    Manual = 3,
    /// <summary>El equipo se recibio en el taller (boton Recibir o recogida terminada).</summary>
    Recepcion = 4,
    /// <summary>Tarea de RECOGER el equipo en la sede del cliente (concepto de recogida). Al cerrarse pasa el
    /// equipo a En taller y crea la actividad de reparacion; no genera intervencion.</summary>
    Recogida = 5
}

/// <summary>Custodia del equipo (G3): donde esta respecto al taller.</summary>
public enum MttoCustodia
{
    /// <summary>En la sede del cliente o en su sitio de operacion (equipos propios).</summary>
    EnSitio = 1,
    /// <summary>Hay una recogida programada.</summary>
    PorRecoger = 2,
    EnTaller = 3,
    /// <summary>Se termino el trabajo y espera la entrega.</summary>
    ListoParaEntregar = 4
}

public enum MttoMovimientoTipo
{
    Recepcion = 1,
    RecogidaProgramada = 2,
    Recogida = 3,
    RecogidaCancelada = 4,
    ListoParaEntregar = 5,
    Entrega = 6
}

/// <summary>
/// Bitacora de custodia (G3): cada cambio de <see cref="MttoEquipo.Custodia"/> deja un movimiento con quien,
/// cuando, la tarea que lo origina y el acta (respuesta de MTTO-REC / MTTO-ENT). Inmutable: no se edita ni borra.
/// </summary>
public sealed class MttoMovimiento : TenantEntity
{
    public Guid EquipoId { get; set; }
    public MttoEquipo? Equipo { get; set; }

    /// <summary>Momento del movimiento (UTC).</summary>
    public DateTimeOffset Fecha { get; set; }

    public MttoMovimientoTipo Tipo { get; set; }
    public MttoCustodia Desde { get; set; }
    public MttoCustodia Hacia { get; set; }

    /// <summary>Quien entrega (recepcion/recogida) o quien recibe (entrega), segun el acta.</summary>
    public string? Persona { get; set; }

    public string? Observacion { get; set; }

    /// <summary>Tarea relacionada (la de reparacion o la de recogida).</summary>
    public string? TaskNumber { get; set; }

    /// <summary>Acta: respuesta enviada del formulario de recepcion o de entrega. Null = acta pendiente.</summary>
    public Guid? FormResponseId { get; set; }

    public string? RegistradoPor { get; set; }
}

/// <summary>
/// Ajustes del modulo por tenant (una fila por tenant): el CONCEPTO (subcategoria de actividad) que se usa
/// para crear las actividades de mantenimiento. El concepto define el flujo de proceso y el tablero.
/// </summary>
public sealed class MttoAjustes : TenantEntity
{
    public Guid? SubcategoriaId { get; set; }

    /// <summary>Concepto de las tareas "Recoger equipo" (G3): su propio flujo corto, mismo tablero o no.</summary>
    public Guid? RecogidaSubcategoriaId { get; set; }
}

/// <summary>
/// Programacion de mantenimiento de UN equipo: una sola vez (<see cref="Cada"/> null) o recurrente cada N
/// dias/semanas/meses. <see cref="DisparoFecha"/> = <see cref="ProximaFecha"/> - <see cref="AnticipaDias"/>
/// se guarda para que el barrido del worker sea una comparacion simple en ambos motores.
/// </summary>
public sealed class MttoProgramacion : TenantEntity, ISoftDeletable, IVersioned
{
    public Guid EquipoId { get; set; }
    public MttoEquipo? Equipo { get; set; }

    public string Nombre { get; set; } = string.Empty;

    public MttoIntervencionTipo Tipo { get; set; } = MttoIntervencionTipo.Preventivo;

    /// <summary>Cada cuanto se repite; null = una sola vez.</summary>
    public int? Cada { get; set; }

    public MttoRecurrenciaUnidad Unidad { get; set; } = MttoRecurrenciaUnidad.Meses;

    /// <summary>Fecha del proximo mantenimiento (dia de la zona horaria del tenant).</summary>
    public DateOnly ProximaFecha { get; set; }

    /// <summary>Dias de anticipacion con que se crea la actividad.</summary>
    public int AnticipaDias { get; set; }

    /// <summary>Dia en que se debe crear la actividad de <see cref="ProximaFecha"/>.</summary>
    public DateOnly DisparoFecha { get; set; }

    public MttoAsignacionModo Modo { get; set; } = MttoAsignacionModo.Coordinador;

    /// <summary>Solo con <see cref="MttoAsignacionModo.TecnicoFijo"/>.</summary>
    public Guid? TecnicoTenantUserId { get; set; }

    /// <summary>Pausada = false. Una programacion de una sola vez se desactiva al crear su actividad.</summary>
    public bool Activa { get; set; } = true;

    /// <summary>Ultimo error al crear la actividad (se limpia al acertar).</summary>
    public string? UltimoError { get; set; }

    public long Version { get; set; }

    public bool IsDeleted { get; set; }
    public DateTimeOffset? DeletedAt { get; set; }
    public Guid? DeletedByTenantUserId { get; set; }
}

/// <summary>
/// Actividad (tarea del tablero) creada para un equipo. Con <see cref="ProgramacionId"/> el par
/// (programacion, fecha) es unico: una ventana genera una sola actividad aunque el worker corra dos veces.
/// </summary>
public sealed class MttoActividad : TenantEntity
{
    public Guid EquipoId { get; set; }
    public MttoEquipo? Equipo { get; set; }

    public Guid? ProgramacionId { get; set; }

    /// <summary>Fecha programada del mantenimiento.</summary>
    public DateOnly Fecha { get; set; }

    public MttoIntervencionTipo Tipo { get; set; } = MttoIntervencionTipo.Preventivo;

    public MttoActividadOrigen Origen { get; set; } = MttoActividadOrigen.Programacion;

    public string Titulo { get; set; } = string.Empty;

    /// <summary>Tarea creada; null mientras se reserva la ventana (antes de crear la tarea).</summary>
    public Guid? TaskItemId { get; set; }

    public string? TaskNumber { get; set; }

    /// <summary>Cuando el cierre de la tarea (Hecha/Cerrada) ya se paso a la hoja de vida: intervencion con
    /// horas/costo/tecnico del informe y estado del equipo. Null = pendiente (lo toma el barrido de cierres).</summary>
    public DateTimeOffset? CerradaEn { get; set; }
}
