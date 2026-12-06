using Ecorex.Domain.Entities;

namespace Ecorex.Application.Mantenimientos;

// Contratos del modulo de Mantenimientos (ADR-0222). Solo ASCII.

/// <summary>Resultado de una operacion de escritura: Ok + Id (si creo algo) o el error para mostrar.</summary>
public sealed record MttoResult(bool Ok, string? Error, Guid? Id = null, string? Codigo = null)
{
    public static MttoResult Bien(Guid? id = null, string? codigo = null) => new(true, null, id, codigo);
    public static MttoResult Mal(string error) => new(false, error);
}

/// <summary>Opcion simple (usuario, cliente) para selectores.</summary>
public sealed record MttoOpcionDto(Guid Id, string Nombre, string? Detalle = null);

/// <summary>Una marca con sus modelos.</summary>
public sealed record MttoMarcaDto(string Marca, IReadOnlyList<string> Modelos);

/// <summary>Campo de un bloque. <see cref="Options"/> aplica a Select/MultiSelect y <see cref="Formula"/> a Calculated.</summary>
public sealed record MttoCampoDto(
    Guid Id,
    Guid BloqueId,
    string FieldKey,
    string Label,
    string Type,
    IReadOnlyList<string> Options,
    string? Formula,
    string? Unidad,
    bool Required,
    bool ShowInFilter,
    bool ShowInGrid,
    string? Description,
    int Orden);

/// <summary>Bloque con sus campos. <see cref="UsadoEn"/> = nombres de los tipos que lo usan.</summary>
public sealed record MttoBloqueDto(
    Guid Id,
    string Nombre,
    MttoBloqueKind Kind,
    MttoBloqueAmbito Ambito,
    string? Descripcion,
    IReadOnlyList<MttoCampoDto> Campos,
    IReadOnlyList<string> UsadoEn);

/// <summary>Seccion de un tipo: la fila de union + su bloque.</summary>
public sealed record MttoSeccionDto(Guid SeccionId, int Orden, MttoBloqueDto Bloque);

/// <summary>Tipo de equipo (estructura) con sus secciones en orden.</summary>
public sealed record MttoTipoDto(
    Guid Id,
    string Nombre,
    string Ilustracion,
    string Tono,
    int? FrecuenciaDias,
    IReadOnlyList<MttoMarcaDto> Marcas,
    int Orden,
    bool Activo,
    IReadOnlyList<MttoSeccionDto> Secciones,
    int Equipos);

public sealed record GuardarTipoRequest(
    Guid? Id,
    string Nombre,
    string Ilustracion,
    string Tono,
    int? FrecuenciaDias,
    IReadOnlyList<MttoMarcaDto>? Marcas,
    bool Activo = true);

public sealed record GuardarCampoRequest(
    Guid? Id,
    Guid BloqueId,
    string Label,
    string Type,
    IReadOnlyList<string>? Options,
    string? Formula,
    string? Unidad,
    bool Required,
    bool ShowInFilter,
    bool ShowInGrid,
    string? Description);

/// <summary>Columna dinamica de la grilla de equipos (campo de la grilla o campo marcado "mostrar en la grilla").</summary>
public sealed record MttoGridCampoDto(Guid CampoId, string Label, string Type, string? Unidad, bool ShowInFilter, string Bloque, IReadOnlyList<string> Options);

/// <summary>Fila de la grilla de equipos. <see cref="Valores"/> = valores para mostrar de las columnas dinamicas, por CampoId.</summary>
public sealed record MttoEquipoRowDto(
    Guid Id,
    string Codigo,
    string Nombre,
    Guid TipoId,
    string Tipo,
    string Ilustracion,
    string Tono,
    Guid? ClienteId,
    string Cliente,
    bool Propio,
    string? Sede,
    string? Ubicacion,
    string? Marca,
    string? Modelo,
    string? Serial,
    MttoEquipoEstado Estado,
    MttoCriticidad Criticidad,
    Guid? ResponsableId,
    string? Responsable,
    DateOnly? FechaInstalacion,
    string? MarcaColor,
    DateOnly? UltimaIntervencion,
    int Intervenciones,
    decimal CostoTotal,
    IReadOnlyDictionary<Guid, string?> Valores);

/// <summary>Fila de una seccion de tabla: celdas por FieldKey.</summary>
public sealed record MttoFilaDto(Guid Id, int Orden, IReadOnlyDictionary<string, string?> Celdas);

/// <summary>Seccion de la ficha de un equipo con sus valores (Campos) o filas (Tabla).</summary>
public sealed record MttoFichaSeccionDto(
    Guid BloqueId,
    Guid? SeccionId,
    string Nombre,
    MttoBloqueKind Kind,
    MttoBloqueAmbito Ambito,
    IReadOnlyList<MttoCampoDto> Campos,
    IReadOnlyDictionary<Guid, string?> Valores,
    IReadOnlyList<MttoFilaDto> Filas);

public sealed record MttoIntervencionDto(
    Guid Id,
    DateOnly Fecha,
    MttoIntervencionTipo Tipo,
    string Titulo,
    string? Descripcion,
    Guid? TecnicoId,
    string? Tecnico,
    decimal? Costo,
    decimal? Horas,
    string? TaskNumber);

/// <summary>Hoja de vida completa de un equipo.</summary>
public sealed record MttoEquipoDetalleDto(
    MttoEquipoRowDto Equipo,
    long Version,
    string? Notas,
    IReadOnlyList<MttoMarcaDto> MarcasDelTipo,
    IReadOnlyList<MttoFichaSeccionDto> Secciones,
    IReadOnlyList<MttoIntervencionDto> Intervenciones);

/// <summary>Datos generales de un equipo (alta y edicion).</summary>
public sealed record MttoEquipoDatos(
    string Nombre,
    Guid TipoId,
    Guid? ClienteId,
    string? Sede,
    string? Ubicacion,
    string? Marca,
    string? Modelo,
    string? Serial,
    MttoEquipoEstado Estado,
    MttoCriticidad Criticidad,
    Guid? ResponsableId,
    DateOnly? FechaInstalacion,
    string? Notas);

/// <summary>Alta de un equipo: datos generales + valores de los campos (por CampoId) + filas de las tablas (por BloqueId).</summary>
public sealed record CrearEquipoRequest(
    MttoEquipoDatos Datos,
    IReadOnlyDictionary<Guid, string?>? Valores,
    IReadOnlyDictionary<Guid, IReadOnlyList<IReadOnlyDictionary<string, string?>>>? Filas);

/// <summary>Edicion de un equipo con concurrencia optimista (<see cref="Version"/> leida).</summary>
public sealed record ActualizarEquipoRequest(
    Guid Id,
    long Version,
    MttoEquipoDatos Datos,
    IReadOnlyDictionary<Guid, string?>? Valores);

public sealed record RegistrarIntervencionRequest(
    Guid EquipoId,
    DateOnly Fecha,
    MttoIntervencionTipo Tipo,
    string Titulo,
    string? Descripcion,
    Guid? TecnicoId,
    decimal? Costo,
    decimal? Horas,
    string? TaskNumber,
    MttoEquipoEstado? NuevoEstado);
