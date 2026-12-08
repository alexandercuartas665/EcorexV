namespace Ecorex.Application.Directorio;

/// <summary>
/// Ficha por SECCIONES del motor Modular (Capa 8): arma la ficha de una categoria (para el modal de
/// crear/editar) y crea el tercero estampando el motor. Lee las secciones/campos "mod_" (que el motor
/// Clasico oculta) via composicion de la categoria. Tenant-scoped por el filtro global.
/// </summary>
public interface IDirectorioModularFichaService
{
    /// <summary>La ficha que arma la categoria: secciones (en orden de composicion) con sus campos.</summary>
    Task<ModularFichaDto?> GetFichaAsync(string categoriaKey, CancellationToken cancellationToken = default);

    /// <summary>Estructura completa del motor (todas las secciones "mod_" con sus campos y las areas del
    /// catalogo) para el modal "Configurar directorio". Solo lectura.</summary>
    Task<ModularEstructuraDto> GetEstructuraAsync(CancellationToken cancellationToken = default);

    /// <summary>Crea un tercero desde el motor Modular: deduce la naturaleza de lo que se lleno, estampa
    /// DirectoryEngine=Modular, guarda los valores en FichasJson y lo asigna a la categoria. Devuelve el
    /// id del tercero creado, o un mensaje de error.</summary>
    Task<(Guid? Id, string? Error)> CreateTerceroAsync(CreateModularTerceroRequest request, CancellationToken cancellationToken = default);

    /// <summary>Lee un tercero Modular para editarlo (su categoria, estado y valores guardados). Null si no
    /// existe o no es del motor Modular.</summary>
    Task<ModularEditDto?> GetTerceroParaEditarAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Convierte una Persona en una nueva Organizacion (regla 3.2, O4-3): crea el tercero
    /// Organizacion con el nombre dado (heredando ciudad/correo de la persona) y deja a la persona
    /// vinculada como su contacto/representante. Devuelve el id de la organizacion creada o un error.</summary>
    Task<(Guid? OrgId, string? Error)> ConvertirAOrganizacionAsync(Guid personaId, string nombreOrganizacion, CancellationToken cancellationToken = default);

    /// <summary>Busca terceros Modular del tenant que choquen por identificacion, correo o telefono
    /// (alertas de duplicidad en tiempo real, O2-1). En CUALQUIER categoria; excluye el tercero en edicion.
    /// Devuelve las coincidencias (id + nombre + motivo + categoria) para enlazar a la ficha existente.</summary>
    Task<IReadOnlyList<ModularDuplicadoDto>> BuscarDuplicadosAsync(
        string? ide, string? correo, string? telefono, Guid? excludeId, CancellationToken cancellationToken = default);

    /// <summary>Actualiza un tercero Modular existente: re-deduce nombre/naturaleza/campos base de los
    /// valores, guarda FichasJson y el estado. Devuelve un mensaje de error o null si OK.</summary>
    Task<string?> UpdateTerceroAsync(Guid id, CreateModularTerceroRequest request, string estado, CancellationToken cancellationToken = default);

    /// <summary>Cuantos terceros de nivel raiz del motor Clasico existen (candidatos a migrar al Modular).</summary>
    Task<int> CountClasicoAsync(CancellationToken cancellationToken = default);

    /// <summary>Exporta todos los terceros del motor Modular a un .xlsx con la misma estructura que la
    /// plantilla de importacion (re-importable). Devuelve los bytes del archivo.</summary>
    Task<byte[]> ExportXlsxAsync(CancellationToken cancellationToken = default);

    /// <summary>Alta en lote desde la plantilla de importacion (reusa el parser del Directorio basico):
    /// crea cada fila valida como tercero del motor Modular, en la categoria dada, mapeando los campos base
    /// a la seccion publica. Devuelve cuantas se crearon y cuantas fallaron.</summary>
    Task<(int Done, int Failed)> ImportAsync(string categoriaKey, IReadOnlyList<TerceroImportXlsx.TerceroImportRow> rows, CancellationToken cancellationToken = default);

    /// <summary>
    /// Importacion con ACTUALIZACION: por fila valida, si no existe un tercero con ese documento (o, sin
    /// documento, con ese nombre) lo crea en la categoria; si existe y <paramref name="actualizarExistentes"/>,
    /// actualiza solo las celdas llenas (columnas y seccion publica de la ficha) y lo agrega a la categoria
    /// si no estaba; si no, lo omite. Devuelve el resultado por RowNumber.
    /// </summary>
    Task<IReadOnlyDictionary<int, TerceroImportOutcome>> ImportUpsertAsync(string categoriaKey,
        IReadOnlyList<TerceroImportXlsx.TerceroImportRow> rows, bool actualizarExistentes, CancellationToken cancellationToken = default);

    /// <summary>Migra TODOS los terceros del motor Clasico al Modular (no destructivo): estampa el motor,
    /// los asigna a la categoria base "publico" y les agrega una seccion "mod_publica" mapeando los campos
    /// base (nombre/ide/correo/telefono/ciudad/cargo) sin borrar su FichasJson previo. Idempotente.
    /// Devuelve cuantos migro.</summary>
    Task<int> MigrateAllFromClasicoAsync(CancellationToken cancellationToken = default);
}
