namespace Ecorex.Application.Directorio;

/// <summary>
/// Gestion del Directorio General (modulo 000232): terceros (empresas / personas) con perfiles
/// de negocio, contactos embebidos y fichas dinamicas por perfil. Tenant-scoped (filtro global +
/// estampado en alta). El aislamiento cross-tenant lo garantiza el filtro global por reflexion;
/// aqui NUNCA se filtra a mano por TenantId.
/// </summary>
public interface ITerceroService
{
    /// <summary>
    /// Lista empresas + personas individuales (oculta las personas asignadas a una empresa, que
    /// cuentan como contactos). Aplica los tabs (tipo/naturaleza), la busqueda y el estado.
    /// </summary>
    Task<IReadOnlyList<TerceroListItemDto>> ListAsync(
        TerceroListFilter filter, CancellationToken cancellationToken = default);

    Task<TerceroDetailDto?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<TerceroResult<TerceroDetailDto>> CreateAsync(
        SaveTerceroRequest request, CancellationToken cancellationToken = default);

    /// <summary>Claves existentes (documentos + nombres, normalizados) para de-duplicar una importacion
    /// en lote. Incluye TODOS los terceros del tenant (empresas y personas, activos o no).</summary>
    Task<TerceroDedupKeys> GetDedupKeysAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Importa UNA fila del Excel: si no existe un tercero con ese documento (o, sin documento, con ese
    /// nombre) lo crea; si existe y <paramref name="actualizarExistentes"/>, lo actualiza solo con las
    /// celdas llenas (las vacias conservan lo que habia); si no, lo omite.
    /// </summary>
    Task<TerceroImportOutcome> ImportRowAsync(
        TerceroImportXlsx.TerceroImportRow row, bool actualizarExistentes, CancellationToken cancellationToken = default);

    Task<TerceroResult<TerceroDetailDto>> UpdateAsync(
        Guid id, SaveTerceroRequest request, CancellationToken cancellationToken = default);

    /// <summary>Baja logica (soft-delete): pone el tercero en estado Inactivo.</summary>
    Task<TerceroResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default);

    /// <summary>Asigna una persona individual como contacto (persona) de una empresa.</summary>
    Task<TerceroResult<bool>> AssignToEmpresaAsync(
        Guid personaId, Guid empresaId, CancellationToken cancellationToken = default);

    /// <summary>Devuelve la persona a la lista principal como cliente individual (EmpresaId = null).</summary>
    Task<TerceroResult<bool>> UnassignFromEmpresaAsync(
        Guid personaId, CancellationToken cancellationToken = default);

    // ---- Contactos embebidos ----

    Task<IReadOnlyList<TerceroContactoDto>> ListContactosAsync(
        Guid terceroId, CancellationToken cancellationToken = default);

    Task<TerceroResult<TerceroContactoDto>> AddContactoAsync(
        Guid terceroId, SaveContactoRequest request, CancellationToken cancellationToken = default);

    Task<TerceroResult<TerceroContactoDto>> UpdateContactoAsync(
        Guid contactoId, SaveContactoRequest request, CancellationToken cancellationToken = default);

    Task<TerceroResult<bool>> DeleteContactoAsync(
        Guid contactoId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Promueve un contacto ligero heredado (<see cref="Ecorex.Domain.Entities.TerceroContacto"/>) a un
    /// Tercero tipo Persona vinculado a la misma empresa, para que se edite con el modal COMPLETO (unifica
    /// el contacto: todo contacto es un tercero). Copia nombre/cargo/correo/telefono, borra el ligero y
    /// devuelve el Id del nuevo tercero.
    /// </summary>
    Task<TerceroResult<Guid>> PromoteContactoToTerceroAsync(
        Guid contactoId, CancellationToken cancellationToken = default);

    // ---- Notas / gestiones "Contacto cliente" (timeline) ----

    Task<IReadOnlyList<TerceroNotaDto>> ListNotasAsync(
        Guid terceroId, CancellationToken cancellationToken = default);

    Task<TerceroResult<TerceroNotaDto>> AddNotaAsync(
        Guid terceroId, SaveNotaRequest request, CancellationToken cancellationToken = default);

    Task<TerceroResult<bool>> DeleteNotaAsync(
        Guid notaId, CancellationToken cancellationToken = default);

    Task<TerceroKpisDto> GetKpisAsync(CancellationToken cancellationToken = default);
}
