using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

// =====================================================================================================
// Modulo de MANTENIMIENTOS (ADR-0222, ola 1): equipos propios y de clientes, su hoja de vida y las
// estructuras configurables por tipo de equipo. Todas tenant-scoped (TenantId + filtro global), migracion dual.
// =====================================================================================================

/// <summary>De quien es un bloque de campos (ADR-0222).</summary>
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
    Mejora = 5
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
