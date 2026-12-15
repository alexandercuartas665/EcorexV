using Ecorex.Domain.Entities;

namespace Ecorex.Application.Mantenimientos;

// Contratos del modulo de Mantenimientos (ADR-0225). Solo ASCII.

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
    IReadOnlyDictionary<Guid, string?> Valores,
    DateOnly? ProximoMantenimiento = null,
    bool IlustracionPropia = false,
    MttoCustodia Custodia = MttoCustodia.EnSitio);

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

/// <summary>Error de una fila del Excel de importacion (numero de fila de la hoja).</summary>
public sealed record MttoImportErrorDto(int Fila, string Mensaje);

/// <summary>Resultado de importar equipos: filas leidas, validas, creadas, errores por fila y encabezados no reconocidos.</summary>
public sealed record MttoImportResultDto(
    int Total,
    int Validas,
    int Creados,
    IReadOnlyList<MttoImportErrorDto> Errores,
    IReadOnlyList<string> ColumnasIgnoradas,
    string? Fatal = null);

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

// ======================================== Ola 2: programaciones ========================================

/// <summary>Concepto de actividad elegible para los mantenimientos, con su flujo y su tablero.</summary>
public sealed record MttoConceptoDto(Guid Id, string Nombre, string Categoria, string? Flujo, string? Tablero, string? Columna);

/// <summary>Ajustes del modulo: el concepto que crea las actividades (null = sin configurar).</summary>
public sealed record MttoAjustesDto(MttoConceptoDto? Concepto, MttoConceptoDto? Recogida = null);

/// <summary>Codigo de la convencion de cierre/actas que falta: el codigo, el dato de la hoja de vida que deja de
/// llenarse y donde se espera.</summary>
public sealed record MttoCodigoFaltanteDto(string Codigo, string Dato, string Donde);

/// <summary>Programacion de un equipo para la ficha y la lista.</summary>
public sealed record MttoProgramacionDto(
    Guid Id,
    Guid EquipoId,
    string EquipoCodigo,
    string EquipoNombre,
    string Cliente,
    string Nombre,
    MttoIntervencionTipo Tipo,
    int? Cada,
    MttoRecurrenciaUnidad Unidad,
    DateOnly ProximaFecha,
    int AnticipaDias,
    DateOnly DisparoFecha,
    MttoAsignacionModo Modo,
    Guid? TecnicoId,
    string? Responsable,
    bool Activa,
    string? UltimoError,
    int Generadas,
    long Version);

/// <summary>Estado de una fecha del planeador de mantenimientos.</summary>
public enum MttoPlanEstado
{
    /// <summary>Fecha futura de una programacion activa (aun sin actividad).</summary>
    Programado = 1,
    /// <summary>Fecha ya pasada de una programacion activa que no genero actividad.</summary>
    Vencido = 2,
    /// <summary>Actividad creada y abierta.</summary>
    EnCurso = 3,
    /// <summary>Actividad cerrada (ya paso a la hoja de vida).</summary>
    Cerrado = 4
}

/// <summary>Una fecha del planeador: ocurrencia proyectada de una programacion o actividad ya creada.</summary>
public sealed record MttoPlanItemDto(
    DateOnly Fecha,
    Guid EquipoId,
    string EquipoCodigo,
    string EquipoNombre,
    string Cliente,
    string Titulo,
    MttoIntervencionTipo Tipo,
    MttoPlanEstado Estado,
    Guid? ProgramacionId,
    string? TaskNumber,
    Guid? TaskItemId);

/// <summary>Actividad (tarea) creada para un equipo, con el estado vivo de la tarea.</summary>
/// <param name="Paso">Paso vigente del flujo de la tarea (null si no hay flujo o ya termino).</param>
/// <param name="PasoEncargado">Encargado del paso vigente.</param>
/// <param name="CierreAplicado">Ya se paso el cierre a la hoja de vida (intervencion + estado del equipo).</param>
public sealed record MttoActividadDto(
    Guid Id,
    DateOnly Fecha,
    MttoIntervencionTipo Tipo,
    MttoActividadOrigen Origen,
    string Titulo,
    Guid? TaskItemId,
    string? TaskNumber,
    string? Estado,
    string? Columna,
    string? Asignado,
    string? Programacion,
    string? Paso = null,
    string? PasoEncargado = null,
    bool CierreAplicado = false);

/// <summary>Alta (varios equipos) o edicion (Id + un equipo) de una programacion.</summary>
public sealed record GuardarProgramacionRequest(
    Guid? Id,
    IReadOnlyList<Guid> EquipoIds,
    string Nombre,
    MttoIntervencionTipo Tipo,
    int? Cada,
    MttoRecurrenciaUnidad Unidad,
    DateOnly ProximaFecha,
    int AnticipaDias,
    MttoAsignacionModo Modo,
    Guid? TecnicoId);

/// <summary>Actividad suelta de un equipo (falla reportada o mantenimiento manual) en el tablero de mantenimientos.</summary>
// ======================================== G3: custodia (recibir / recoger / entregar) ========================================

/// <summary>Movimiento de custodia para la hoja de vida.</summary>
public sealed record MttoMovimientoDto(
    Guid Id,
    DateTimeOffset Fecha,
    MttoMovimientoTipo Tipo,
    MttoCustodia Desde,
    MttoCustodia Hacia,
    string? Persona,
    string? Observacion,
    string? TaskNumber,
    Guid? TaskItemId,
    Guid? FormResponseId,
    string? RegistradoPor);

/// <summary>Custodia de un equipo: donde esta, su bitacora y lo que necesita la hoja de vida para las actas.</summary>
/// <param name="ReferenciaActa">Referencia para el acta de entrega (numero de la ultima actividad o el codigo del equipo).</param>
/// <param name="FormRecepcionId">Formulario MTTO-REC activo (null = no configurado).</param>
/// <param name="FormEntregaId">Formulario MTTO-ENT activo (null = no configurado).</param>
public sealed record MttoCustodiaDto(
    MttoCustodia Custodia,
    DateTimeOffset? Desde,
    IReadOnlyList<MttoMovimientoDto> Movimientos,
    string ReferenciaActa,
    Guid? FormRecepcionId,
    Guid? FormEntregaId,
    string? RecogidaTaskNumber,
    Guid? RecogidaTaskItemId,
    bool RecogidaConfigurada,
    int TotalMovimientos = 0);

/// <summary>Recibir el equipo en el taller: crea la actividad de reparacion (al coordinador) y lo deja En taller.</summary>
public sealed record RecibirEquipoRequest(Guid EquipoId, MttoIntervencionTipo Tipo, string Motivo, string? Detalle);

/// <summary>Programar la recogida en la sede del cliente: tarea "Recoger equipo" con el concepto de recogida.</summary>
public sealed record ProgramarRecogidaRequest(
    Guid EquipoId, DateOnly Fecha, MttoIntervencionTipo Tipo, string Motivo, string? Detalle, Guid? TecnicoId);

public sealed record CrearActividadMttoRequest(
    Guid EquipoId,
    MttoIntervencionTipo Tipo,
    MttoActividadOrigen Origen,
    string Titulo,
    string? Descripcion,
    DateOnly Fecha,
    Guid? TecnicoId);
