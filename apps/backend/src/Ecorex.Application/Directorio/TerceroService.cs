using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.DataLookups;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Directorio;

/// <summary>
/// Implementacion de ITerceroService (Directorio General, modulo 000232). Aislamiento por tenant
/// via filtro global (nunca se filtra a mano por TenantId); el alta estampa el TenantId del
/// contexto. La baja es logica (Estado = Inactivo). Los contactos embebidos y las personas
/// asignadas a una empresa cuentan como "contactos" de esa empresa.
/// </summary>
public sealed class TerceroService : ITerceroService
{
    private readonly IApplicationDbContext _db;
    private readonly IApplicationDbContextFactory _dbFactory;
    private readonly ITenantContext _tenant;
    private readonly IDirectoryVariantService _variant;
    private readonly IDataLookupService _lookup;
    private readonly ITerceroDefaultsService _defaults;

    public TerceroService(
        IApplicationDbContext db, IApplicationDbContextFactory dbFactory,
        ITenantContext tenant, IDirectoryVariantService variant, IDataLookupService lookup,
        ITerceroDefaultsService defaults)
    {
        _variant = variant;
        _db = db;
        // Las LECTURAS usan un contexto EF efimero (ADR-0138, [[dbcontext-efimero-lectura-factory]]) para no
        // chocar con otras operaciones del circuito sobre el _db scoped ("A second operation was started...");
        // pasa p.ej. cuando el buscador del Directorio y el modal del tercero leen a la vez. Las ESCRITURAS
        // siguen en el _db scoped (unidad de trabajo/transaccion del circuito).
        _dbFactory = dbFactory;
        _tenant = tenant;
        _lookup = lookup;
        _defaults = defaults;
    }

    public async Task<IReadOnlyList<TerceroListItemDto>> ListAsync(
        TerceroListFilter filter, CancellationToken cancellationToken = default)
    {
        await using var db = _dbFactory.Create();
        // Solo empresas + personas individuales: las personas asignadas a una empresa (EmpresaId
        // != null) se ocultan (cuentan como contacto de la empresa).
        var query = db.Terceros.AsNoTracking().AsQueryable();
        // Clasico: solo nivel raiz. Modular (IncludeSubContacts): tambien las personas vinculadas a una empresa.
        if (!filter.IncludeSubContacts)
        {
            query = query.Where(t => t.EmpresaId == null);
        }

        if (!filter.IncludeInactive)
        {
            query = query.Where(t => t.Estado != TerceroEstado.Inactivo);
        }

        // Motor de directorio: el listado Modular pide solo sus registros; Clasico no pasa filtro (todos).
        if (filter.Engine is DirectoryEngine engine)
        {
            query = query.Where(t => t.DirectoryEngine == engine);
        }

        query = filter.Naturaleza switch
        {
            TerceroTabNaturaleza.Empresas => query.Where(t => t.Tipo == TerceroTipo.Empresa),
            TerceroTabNaturaleza.Contactos => query.Where(t => t.Tipo == TerceroTipo.Persona),
            _ => query
        };

        query = filter.Tipo switch
        {
            TerceroTabTipo.Clientes => query.Where(t => (t.Perfiles & TerceroPerfil.Cliente) == TerceroPerfil.Cliente),
            TerceroTabTipo.Proveedores => query.Where(t => (t.Perfiles & TerceroPerfil.Proveedor) == TerceroPerfil.Proveedor),
            TerceroTabTipo.Empleados => query.Where(t => (t.Perfiles & TerceroPerfil.Empleado) == TerceroPerfil.Empleado),
            _ => query
        };

        var term = filter.Busqueda?.Trim().ToLowerInvariant();
        if (!string.IsNullOrEmpty(term))
        {
            // Busca en CUALQUIER campo del tercero (el buscador del modal lo usa para encontrar existentes).
            query = query.Where(t =>
                t.Nombre.ToLower().Contains(term)
                || (t.IdValor != null && t.IdValor.ToLower().Contains(term))
                || (t.Vendedor != null && t.Vendedor.ToLower().Contains(term))
                || (t.Ciudad != null && t.Ciudad.ToLower().Contains(term))
                || (t.Email != null && t.Email.ToLower().Contains(term))
                || (t.Telefono != null && t.Telefono.ToLower().Contains(term))
                || (t.Cargo != null && t.Cargo.ToLower().Contains(term))
                || (t.Sector != null && t.Sector.ToLower().Contains(term)));
        }

        var rows = await query
            .OrderBy(t => t.Nombre)
            .Select(t => new
            {
                t.Id,
                t.Nombre,
                t.Tipo,
                t.Perfiles,
                t.IdTipo,
                t.IdValor,
                t.Vendedor,
                t.VendedorAsesorId,
                t.Estado,
                t.Ciudad,
                t.Sector,
                t.Cargo,
                t.FichasJson,
                t.ImagenUrl,
                t.EmpresaId,
                t.Email,
                t.Telefono,
                // Nombre de la empresa a la que esta vinculada la persona (para el enlace del listado Modular).
                EmpresaNombre = t.EmpresaId != null
                    ? db.Terceros.Where(e => e.Id == t.EmpresaId).Select(e => e.Nombre).FirstOrDefault()
                    : null,
                // Contactos = contactos embebidos + terceros activos vinculados a esta empresa. El mismo
                // predicado (activos) que usa ListContactosAsync, para que el contador y la lista coincidan.
                Contactos = db.TerceroContactos.Count(c => c.TerceroId == t.Id)
                    + db.Terceros.Count(p => p.EmpresaId == t.Id && p.Estado != TerceroEstado.Inactivo)
            })
            .ToListAsync(cancellationToken);

        // Claves marcadas "ofrecer como filtro" (ADR-0029). Se traen definiciones (tipo + config) una vez.
        // Excluye campos de secciones del motor Modular (clave "mod_"): no aplican al listado Clasico (Capa 8).
        var filterDefs = await db.TerceroFieldDefinitions
            .AsNoTracking()
            .Where(f => (f.ShowInFilter || (filter.IncludeAllFields && f.FieldType != TerceroFieldType.Separator))
                && !f.FichaKey.StartsWith(DirectorioModularDefaults.SeccionPrefix))
            .Select(f => new FilterFieldDef(f.FieldKey, f.FieldType, f.Options))
            .ToListAsync(cancellationToken);
        var filterKeys = filterDefs.Select(f => f.FieldKey).ToList();

        // Modular (Capa 8, O2-2): la razon social, el nombre comercial, la sigla y el codigo consecutivo NO
        // estan marcados como filtro, pero deben entrar al buscador. Se agregan como claves extra para
        // extraerlas de FichasJson (el buscador del listado Modular corre en memoria sobre Filtrables).
        if (filter.Engine == DirectoryEngine.Modular)
        {
            filterKeys.AddRange(new[] { "razon_social", "nombre_comercial", "sigla", "codigo" });
        }

        // Campos filtrables tipo Lookup: la ficha guarda el Id de fila; para el filtro se resuelve a su
        // ETIQUETA (columna a mostrar) por lote, para no ofrecer Guids en el desplegable ni filtrar por Id.
        var lookupLabels = await BuildLookupFilterLabelsAsync(filterDefs, rows.Select(r => r.FichasJson), cancellationToken);

        // Nombre del asesor asignado (catalogo 000074), en una consulta, no por fila.
        var asesorIds = rows.Where(r => r.VendedorAsesorId is not null)
            .Select(r => r.VendedorAsesorId!.Value).Distinct().ToList();
        var asesorNombres = asesorIds.Count == 0
            ? new Dictionary<Guid, string>()
            : await db.Asesores.AsNoTracking()
                .Where(a => asesorIds.Contains(a.Id))
                .ToDictionaryAsync(a => a.Id, a => a.Nombre, cancellationToken);

        return rows.Select(t => new TerceroListItemDto(
            t.Id,
            t.Nombre,
            t.Tipo,
            t.Perfiles,
            FormatIdentificacion(t.IdTipo, t.IdValor),
            t.Vendedor,
            t.Estado,
            t.Ciudad,
            t.Tipo == TerceroTipo.Empresa ? t.Sector : t.Cargo,
            t.Contactos,
            t.Tipo == TerceroTipo.Empresa,
            t.Tipo == TerceroTipo.Persona,
            ExtractFilterables(t.FichasJson, filterKeys, lookupLabels),
            t.VendedorAsesorId,
            t.VendedorAsesorId is Guid aid && asesorNombres.TryGetValue(aid, out var an) ? an : null,
            t.ImagenUrl,
            t.EmpresaId,
            t.EmpresaNombre,
            t.Email,
            t.Telefono)).ToList();
    }

    /// <summary>
    /// Saca del FichasJson solo los valores de las claves filtrables. Devuelve null si no hay ninguna
    /// marcada, para no cargar el listado con un diccionario vacio por fila.
    /// </summary>
    private static IReadOnlyDictionary<string, string>? ExtractFilterables(
        string? fichasJson, IReadOnlyCollection<string> filterKeys,
        IReadOnlyDictionary<string, Dictionary<string, string>> lookupLabels)
    {
        if (filterKeys.Count == 0 || string.IsNullOrWhiteSpace(fichasJson)) { return null; }

        try
        {
            var fichas = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(fichasJson);
            if (fichas is null) { return null; }

            var result = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var (_, campos) in fichas)
            {
                foreach (var (key, value) in campos)
                {
                    if (!filterKeys.Contains(key) || string.IsNullOrWhiteSpace(value)) { continue; }
                    // Campo Lookup: se guarda la ETIQUETA de la fila (no el Id) para el filtro; si no se
                    // pudo resolver (fila borrada, etc.) cae al valor crudo.
                    result[key] = lookupLabels.TryGetValue(key, out var m) && m.TryGetValue(value, out var lbl)
                        ? lbl
                        : value;
                }
            }
            return result.Count > 0 ? result : null;
        }
        catch (JsonException)
        {
            // Un tercero con el JSON corrupto no debe tumbar el listado entero.
            return null;
        }
    }

    /// <summary>Definicion minima de un campo filtrable (clave + tipo + config JSON).</summary>
    private sealed record FilterFieldDef(string FieldKey, TerceroFieldType FieldType, string? Options);

    /// <summary>
    /// Para los campos filtrables tipo Lookup, resuelve por LOTE el Id de fila guardado -> etiqueta (columna
    /// a mostrar), leyendo todos los Ids presentes en las fichas. Devuelve fieldKey -> (idString -> etiqueta).
    /// Best-effort: un campo sin config o una fila borrada simplemente no aporta etiqueta (cae al Id crudo).
    /// </summary>
    private async Task<Dictionary<string, Dictionary<string, string>>> BuildLookupFilterLabelsAsync(
        IReadOnlyList<FilterFieldDef> filterDefs, IEnumerable<string?> fichasJsons, CancellationToken ct)
    {
        var result = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);

        // Config por campo Lookup (solo los que tengan JSON valido con tabla).
        var cfgByKey = new Dictionary<string, DataLookupConfig>(StringComparer.Ordinal);
        foreach (var d in filterDefs.Where(f => f.FieldType == TerceroFieldType.Lookup))
        {
            var cfg = DataLookupConfig.TryParse(d.Options);
            if (cfg is not null) { cfgByKey[d.FieldKey] = cfg; }
        }
        if (cfgByKey.Count == 0) { return result; }

        // Ids guardados por campo, en todas las fichas.
        var idsByKey = new Dictionary<string, HashSet<Guid>>(StringComparer.Ordinal);
        foreach (var json in fichasJsons)
        {
            if (string.IsNullOrWhiteSpace(json)) { continue; }
            Dictionary<string, Dictionary<string, string>>? fichas;
            try { fichas = JsonSerializer.Deserialize<Dictionary<string, Dictionary<string, string>>>(json); }
            catch (JsonException) { continue; }
            if (fichas is null) { continue; }
            foreach (var (_, campos) in fichas)
            {
                foreach (var (key, value) in campos)
                {
                    if (!cfgByKey.ContainsKey(key) || !Guid.TryParse(value, out var id)) { continue; }
                    if (!idsByKey.TryGetValue(key, out var set)) { set = idsByKey[key] = new HashSet<Guid>(); }
                    set.Add(id);
                }
            }
        }

        // Resolucion por lote contra el Contenedor (tenant-safe por el filtro global del lookup).
        foreach (var (key, cfg) in cfgByKey)
        {
            if (!idsByKey.TryGetValue(key, out var ids) || ids.Count == 0) { continue; }
            var filas = await _lookup.ResolveAsync(cfg.TableId, ids.ToList(), cfg.DisplayColumnId, cancellationToken: ct);
            var map = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (var f in filas) { map[f.RowId.ToString()] = f.Label; }
            if (map.Count > 0) { result[key] = map; }
        }
        return result;
    }

    public async Task<TerceroDetailDto?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        await using var db = _dbFactory.Create();
        var t = await db.Terceros.AsNoTracking().FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (t is null) { return null; }

        var contactos = await db.TerceroContactos.AsNoTracking()
            .Where(c => c.TerceroId == id)
            .OrderBy(c => c.Nombre)
            .Select(c => new TerceroContactoDto(c.Id, c.TerceroId, c.Nombre, c.Cargo, c.Email, c.Telefono))
            .ToListAsync(cancellationToken);

        string? empresaNombre = null;
        if (t.EmpresaId is Guid empresaId)
        {
            empresaNombre = await db.Terceros.AsNoTracking()
                .Where(e => e.Id == empresaId).Select(e => e.Nombre).FirstOrDefaultAsync(cancellationToken);
        }

        string? vendedorAsesorNombre = null;
        if (t.VendedorAsesorId is Guid asesorId)
        {
            vendedorAsesorNombre = await db.Asesores.AsNoTracking()
                .Where(a => a.Id == asesorId).Select(a => a.Nombre).FirstOrDefaultAsync(cancellationToken);
        }

        return ToDetail(t, empresaNombre, contactos, vendedorAsesorNombre);
    }

    public async Task<TerceroResult<TerceroDetailDto>> CreateAsync(
        SaveTerceroRequest request, CancellationToken cancellationToken = default)
    {
        if (_tenant.TenantId is not Guid tenantId)
        {
            return TerceroResult<TerceroDetailDto>.Invalid("No hay tenant activo.");
        }
        var nombre = (request.Nombre ?? string.Empty).Trim();
        if (nombre.Length == 0)
        {
            return TerceroResult<TerceroDetailDto>.Invalid("El nombre es obligatorio.");
        }
        if (nombre.Length > 200)
        {
            return TerceroResult<TerceroDetailDto>.Invalid("El nombre no puede superar 200 caracteres.");
        }

        var fichasError = ValidateFichas(request.FichasJson);
        if (fichasError is not null)
        {
            return TerceroResult<TerceroDetailDto>.Invalid(fichasError);
        }

        // Una empresa nunca pertenece a otra empresa.
        Guid? empresaId = request.EmpresaId;
        if (request.Tipo == TerceroTipo.Empresa)
        {
            empresaId = null;
        }
        else if (empresaId is Guid targetEmpresaId)
        {
            var empresaError = await ValidateEmpresaTargetAsync(targetEmpresaId, cancellationToken);
            if (empresaError is not null)
            {
                return TerceroResult<TerceroDetailDto>.Invalid(empresaError);
            }
        }

        var entity = new Tercero { TenantId = tenantId };
        ApplyRequest(entity, request, nombre, empresaId);

        // El alta HEREDA el motor de directorio que usa el tenant (Capa 8): si esta en Modular, el tercero
        // nace Modular y entra a la categoria base "publico" (asi aparece en SU Directorio, se cree desde la
        // tarea, el Gestor o el modal Clasico). En cualquier otra variante queda Clasico (comportamiento previo).
        if (await _variant.GetAsync(cancellationToken) == DirectoryVariant.Modular)
        {
            entity.DirectoryEngine = DirectoryEngine.Modular;
            if (empresaId is null)
            {
                entity.Categorias.Add(new TerceroCategoria { TenantId = tenantId, CategoriaKey = "publico" });
            }
        }

        // Campos con "valor por defecto al crear" (ADR-0231): se estampan aqui y no solo en el modal, para que
        // apliquen a toda alta (importacion, agentes...) y aunque la ficha no se vea con ese perfil.
        entity.FichasJson = TerceroFieldDefaults.Stamp(
            entity.FichasJson, await _defaults.GetAsync(entity.DirectoryEngine, cancellationToken));

        _db.Terceros.Add(entity);
        await _db.SaveChangesAsync(cancellationToken);

        return TerceroResult<TerceroDetailDto>.Ok(ToDetail(entity, null, Array.Empty<TerceroContactoDto>()));
    }

    public async Task<TerceroDedupKeys> GetDedupKeysAsync(CancellationToken cancellationToken = default)
    {
        await using var db = _dbFactory.Create();
        // TODOS los terceros del tenant (empresas + personas, incluidas las asignadas a empresa y las
        // inactivas): el filtro global por tenant ya acota; aqui NO se filtra a mano por TenantId.
        var rows = await db.Terceros.AsNoTracking()
            .Select(t => new { t.Nombre, t.IdValor })
            .ToListAsync(cancellationToken);

        var docs = new HashSet<string>(StringComparer.Ordinal);
        var nombres = new HashSet<string>(StringComparer.Ordinal);
        foreach (var r in rows)
        {
            if (!string.IsNullOrWhiteSpace(r.IdValor)) { docs.Add(r.IdValor.Trim().ToLowerInvariant()); }
            if (!string.IsNullOrWhiteSpace(r.Nombre)) { nombres.Add(r.Nombre.Trim().ToLowerInvariant()); }
        }
        return new TerceroDedupKeys(docs, nombres);
    }

    public async Task<TerceroImportOutcome> ImportRowAsync(
        TerceroImportXlsx.TerceroImportRow row, bool actualizarExistentes, CancellationToken cancellationToken = default)
    {
        if (!row.IsValid) { return new TerceroImportOutcome(TerceroImportAccion.Fallido, Error: row.Error); }

        // Mismo criterio de identidad que la deteccion de duplicados (GetDedupKeysAsync): documento
        // normalizado (trim + minusculas) y, si la fila no trae documento, el nombre normalizado. Solo
        // terceros del tenant (filtro global); se toman 2 para detectar ambiguedad.
        List<Guid> ids;
        await using (var db = _dbFactory.Create())
        {
            if (row.DocKey is string doc)
            {
                ids = await db.Terceros.AsNoTracking()
                    .Where(t => t.IdValor != null && t.IdValor.Trim().ToLower() == doc)
                    .OrderBy(t => t.CreatedAt).Select(t => t.Id).Take(2).ToListAsync(cancellationToken);
            }
            else
            {
                var name = row.NameKey;
                ids = await db.Terceros.AsNoTracking()
                    .Where(t => t.Nombre.Trim().ToLower() == name)
                    .OrderBy(t => t.CreatedAt).Select(t => t.Id).Take(2).ToListAsync(cancellationToken);
            }
        }

        if (ids.Count == 0)
        {
            var created = await CreateAsync(row.ToRequest(), cancellationToken);
            return created.IsOk
                ? new TerceroImportOutcome(TerceroImportAccion.Creado, created.Value!.Id)
                : new TerceroImportOutcome(TerceroImportAccion.Fallido, Error: created.Error);
        }
        if (!actualizarExistentes) { return new TerceroImportOutcome(TerceroImportAccion.Omitido, ids[0]); }
        if (ids.Count > 1)
        {
            return new TerceroImportOutcome(TerceroImportAccion.Fallido, Error: row.DocKey is not null
                ? "Hay varios terceros con ese documento: corrigelo a mano en el directorio."
                : "Hay varios terceros con ese nombre y la fila no trae documento: agrega el documento.");
        }

        var actual = await GetAsync(ids[0], cancellationToken);
        if (actual is null) { return new TerceroImportOutcome(TerceroImportAccion.Fallido, Error: "El tercero no existe."); }
        var request = TerceroImportXlsx.MergeInto(actual, row);
        if (TerceroImportXlsx.SinCambios(actual, request))
        {
            return new TerceroImportOutcome(TerceroImportAccion.SinCambios, actual.Id);
        }
        var updated = await UpdateAsync(actual.Id, request, cancellationToken);
        return updated.IsOk
            ? new TerceroImportOutcome(TerceroImportAccion.Actualizado, actual.Id)
            : new TerceroImportOutcome(TerceroImportAccion.Fallido, actual.Id, updated.Error);
    }

    public async Task<TerceroResult<TerceroDetailDto>> UpdateAsync(
        Guid id, SaveTerceroRequest request, CancellationToken cancellationToken = default)
    {
        var entity = await _db.Terceros.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return TerceroResult<TerceroDetailDto>.NotFound("El tercero no existe.");
        }
        var nombre = (request.Nombre ?? string.Empty).Trim();
        if (nombre.Length == 0)
        {
            return TerceroResult<TerceroDetailDto>.Invalid("El nombre es obligatorio.");
        }
        if (nombre.Length > 200)
        {
            return TerceroResult<TerceroDetailDto>.Invalid("El nombre no puede superar 200 caracteres.");
        }

        var fichasError = ValidateFichas(request.FichasJson);
        if (fichasError is not null)
        {
            return TerceroResult<TerceroDetailDto>.Invalid(fichasError);
        }

        Guid? empresaId = request.EmpresaId;
        if (request.Tipo == TerceroTipo.Empresa)
        {
            empresaId = null;
        }
        else if (empresaId is Guid targetEmpresaId)
        {
            if (targetEmpresaId == id)
            {
                return TerceroResult<TerceroDetailDto>.Invalid("Un tercero no puede asignarse a si mismo.");
            }
            var empresaError = await ValidateEmpresaTargetAsync(targetEmpresaId, cancellationToken);
            if (empresaError is not null)
            {
                return TerceroResult<TerceroDetailDto>.Invalid(empresaError);
            }
        }

        ApplyRequest(entity, request, nombre, empresaId);
        await _db.SaveChangesAsync(cancellationToken);

        string? empresaNombre = null;
        if (entity.EmpresaId is Guid eid)
        {
            empresaNombre = await _db.Terceros.AsNoTracking()
                .Where(e => e.Id == eid).Select(e => e.Nombre).FirstOrDefaultAsync(cancellationToken);
        }
        var contactos = await _db.TerceroContactos.AsNoTracking()
            .Where(c => c.TerceroId == id)
            .OrderBy(c => c.Nombre)
            .Select(c => new TerceroContactoDto(c.Id, c.TerceroId, c.Nombre, c.Cargo, c.Email, c.Telefono))
            .ToListAsync(cancellationToken);
        return TerceroResult<TerceroDetailDto>.Ok(ToDetail(entity, empresaNombre, contactos));
    }

    public async Task<TerceroResult<bool>> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var entity = await _db.Terceros.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entity is null)
        {
            return TerceroResult<bool>.NotFound("El tercero no existe.");
        }
        // Baja logica (soft-delete): nunca DELETE fisico de un agregado del directorio.
        entity.Estado = TerceroEstado.Inactivo;
        await _db.SaveChangesAsync(cancellationToken);
        return TerceroResult<bool>.Ok(true);
    }

    public async Task<TerceroResult<bool>> AssignToEmpresaAsync(
        Guid personaId, Guid empresaId, CancellationToken cancellationToken = default)
    {
        var persona = await _db.Terceros.FirstOrDefaultAsync(x => x.Id == personaId, cancellationToken);
        if (persona is null)
        {
            return TerceroResult<bool>.NotFound("La persona no existe.");
        }
        if (persona.Tipo != TerceroTipo.Persona)
        {
            return TerceroResult<bool>.Invalid("Solo una persona natural se puede asignar a una empresa.");
        }
        if (empresaId == personaId)
        {
            return TerceroResult<bool>.Invalid("Un tercero no puede asignarse a si mismo.");
        }
        var empresaError = await ValidateEmpresaTargetAsync(empresaId, cancellationToken);
        if (empresaError is not null)
        {
            return TerceroResult<bool>.Invalid(empresaError);
        }

        persona.EmpresaId = empresaId;
        await _db.SaveChangesAsync(cancellationToken);
        return TerceroResult<bool>.Ok(true);
    }

    public async Task<TerceroResult<bool>> UnassignFromEmpresaAsync(
        Guid personaId, CancellationToken cancellationToken = default)
    {
        var persona = await _db.Terceros.FirstOrDefaultAsync(x => x.Id == personaId, cancellationToken);
        if (persona is null)
        {
            return TerceroResult<bool>.NotFound("La persona no existe.");
        }
        persona.EmpresaId = null;
        await _db.SaveChangesAsync(cancellationToken);
        return TerceroResult<bool>.Ok(true);
    }

    public async Task<IReadOnlyList<TerceroContactoDto>> ListContactosAsync(
        Guid terceroId, CancellationToken cancellationToken = default)
    {
        await using var db = _dbFactory.Create();
        // Un contacto asociado nuevo ES un Tercero tipo Persona vinculado por EmpresaId (modal completo).
        // Se listan JUNTO con los contactos ligeros heredados (entidad TerceroContacto), que se siguen
        // mostrando y editando pero ya no se crean. El flag EsTercero le dice a la UI como tratarlos.
        var ligeros = await db.TerceroContactos.AsNoTracking()
            .Where(c => c.TerceroId == terceroId)
            .Select(c => new TerceroContactoDto(c.Id, c.TerceroId, c.Nombre, c.Cargo, c.Email, c.Telefono, false))
            .ToListAsync(cancellationToken);

        // Se muestran TODOS los terceros activos vinculados por EmpresaId (no solo Tipo=Persona): el
        // contador de la empresa cuenta todos los vinculados, asi que la lista debe coincidir. Antes el
        // filtro extra Tipo=Persona podia ocultar contactos que el contador SI sumaba ("dice 10, muestra 0").
        var personas = await db.Terceros.AsNoTracking()
            .Where(p => p.EmpresaId == terceroId && p.Estado != TerceroEstado.Inactivo)
            .Select(p => new TerceroContactoDto(p.Id, terceroId, p.Nombre, p.Cargo, p.Email, p.Telefono, true))
            .ToListAsync(cancellationToken);

        return ligeros.Concat(personas)
            .OrderBy(c => c.Nombre, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
    }

    public async Task<TerceroResult<TerceroContactoDto>> AddContactoAsync(
        Guid terceroId, SaveContactoRequest request, CancellationToken cancellationToken = default)
    {
        if (_tenant.TenantId is not Guid tenantId)
        {
            return TerceroResult<TerceroContactoDto>.Invalid("No hay tenant activo.");
        }
        var empresa = await _db.Terceros.AsNoTracking().FirstOrDefaultAsync(x => x.Id == terceroId, cancellationToken);
        if (empresa is null)
        {
            return TerceroResult<TerceroContactoDto>.NotFound("El tercero no existe.");
        }
        var nombre = (request.Nombre ?? string.Empty).Trim();
        if (nombre.Length == 0)
        {
            return TerceroResult<TerceroContactoDto>.Invalid("El nombre del contacto es obligatorio.");
        }

        var contacto = new TerceroContacto
        {
            TenantId = tenantId,
            TerceroId = terceroId,
            Nombre = nombre,
            Cargo = Normalize(request.Cargo),
            Email = Normalize(request.Email),
            Telefono = Normalize(request.Telefono)
        };
        _db.TerceroContactos.Add(contacto);
        await _db.SaveChangesAsync(cancellationToken);
        return TerceroResult<TerceroContactoDto>.Ok(new TerceroContactoDto(
            contacto.Id, contacto.TerceroId, contacto.Nombre, contacto.Cargo, contacto.Email, contacto.Telefono));
    }

    public async Task<TerceroResult<TerceroContactoDto>> UpdateContactoAsync(
        Guid contactoId, SaveContactoRequest request, CancellationToken cancellationToken = default)
    {
        var contacto = await _db.TerceroContactos.FirstOrDefaultAsync(x => x.Id == contactoId, cancellationToken);
        if (contacto is null)
        {
            return TerceroResult<TerceroContactoDto>.NotFound("El contacto no existe.");
        }
        var nombre = (request.Nombre ?? string.Empty).Trim();
        if (nombre.Length == 0)
        {
            return TerceroResult<TerceroContactoDto>.Invalid("El nombre del contacto es obligatorio.");
        }
        contacto.Nombre = nombre;
        contacto.Cargo = Normalize(request.Cargo);
        contacto.Email = Normalize(request.Email);
        contacto.Telefono = Normalize(request.Telefono);
        await _db.SaveChangesAsync(cancellationToken);
        return TerceroResult<TerceroContactoDto>.Ok(new TerceroContactoDto(
            contacto.Id, contacto.TerceroId, contacto.Nombre, contacto.Cargo, contacto.Email, contacto.Telefono));
    }

    public async Task<TerceroResult<bool>> DeleteContactoAsync(
        Guid contactoId, CancellationToken cancellationToken = default)
    {
        var contacto = await _db.TerceroContactos.FirstOrDefaultAsync(x => x.Id == contactoId, cancellationToken);
        if (contacto is null)
        {
            return TerceroResult<bool>.NotFound("El contacto no existe.");
        }
        // Contacto embebido: no es un agregado propio, se elimina fisicamente.
        _db.TerceroContactos.Remove(contacto);
        await _db.SaveChangesAsync(cancellationToken);
        return TerceroResult<bool>.Ok(true);
    }

    public async Task<TerceroResult<Guid>> PromoteContactoToTerceroAsync(
        Guid contactoId, CancellationToken cancellationToken = default)
    {
        if (_tenant.TenantId is not Guid tenantId)
        {
            return TerceroResult<Guid>.Invalid("No hay tenant activo.");
        }
        var contacto = await _db.TerceroContactos.FirstOrDefaultAsync(x => x.Id == contactoId, cancellationToken);
        if (contacto is null)
        {
            return TerceroResult<Guid>.NotFound("El contacto no existe.");
        }
        // Reproduce exactamente lo que crea "Agregar contacto": una Persona vinculada por EmpresaId, sin
        // documento, sin perfiles. Copia los datos ligeros y elimina el registro heredado (misma transaccion).
        var persona = new Tercero
        {
            TenantId = tenantId,
            Nombre = contacto.Nombre,
            Tipo = TerceroTipo.Persona,
            Perfiles = TerceroPerfil.Ninguno,
            Estado = TerceroEstado.Activo,
            IdTipo = TerceroIdTipo.Ninguno,
            IdValor = null,
            Cargo = Normalize(contacto.Cargo),
            Email = Normalize(contacto.Email),
            Telefono = Normalize(contacto.Telefono),
            EmpresaId = contacto.TerceroId
        };
        persona.FichasJson = TerceroFieldDefaults.Stamp(
            persona.FichasJson, await _defaults.GetAsync(persona.DirectoryEngine, cancellationToken));
        _db.Terceros.Add(persona);
        _db.TerceroContactos.Remove(contacto);
        await _db.SaveChangesAsync(cancellationToken);
        return TerceroResult<Guid>.Ok(persona.Id);
    }

    // ---- Notas / gestiones "Contacto cliente" ----

    public async Task<IReadOnlyList<TerceroNotaDto>> ListNotasAsync(
        Guid terceroId, CancellationToken cancellationToken = default)
    {
        await using var db = _dbFactory.Create();
        return await db.TerceroNotas.AsNoTracking()
            .Where(n => n.TerceroId == terceroId)
            .OrderByDescending(n => n.CreatedAt)
            .Select(n => new TerceroNotaDto(
                n.Id, n.TerceroId, n.Texto, n.Accion, n.Categoria, n.Subcategoria, n.Autor, n.CreatedAt,
                n.ConceptoActividadId,
                n.ConceptoActividadId == null ? null : db.ConceptosActividad.Where(c => c.Id == n.ConceptoActividadId).Select(c => c.Name).FirstOrDefault(),
                n.FormResponseId, n.Valor))
            .ToListAsync(cancellationToken);
    }

    public async Task<TerceroResult<TerceroNotaDto>> AddNotaAsync(
        Guid terceroId, SaveNotaRequest request, CancellationToken cancellationToken = default)
    {
        if (_tenant.TenantId is not Guid tenantId)
        {
            return TerceroResult<TerceroNotaDto>.Invalid("No hay tenant activo.");
        }
        var tercero = await _db.Terceros.AsNoTracking().FirstOrDefaultAsync(x => x.Id == terceroId, cancellationToken);
        if (tercero is null)
        {
            return TerceroResult<TerceroNotaDto>.NotFound("El tercero no existe.");
        }
        var texto = (request.Texto ?? string.Empty).Trim();
        if (texto.Length == 0)
        {
            return TerceroResult<TerceroNotaDto>.Invalid("El texto de la nota es obligatorio.");
        }

        var nota = new TerceroNota
        {
            TenantId = tenantId,
            TerceroId = terceroId,
            Texto = texto,
            Accion = Normalize(request.Accion) ?? "Nota",
            Categoria = Normalize(request.Categoria),
            Subcategoria = Normalize(request.Subcategoria),
            Autor = Normalize(request.Autor),
            ConceptoActividadId = request.ConceptoActividadId,
            FormResponseId = request.FormResponseId,
            Valor = request.Valor
        };
        _db.TerceroNotas.Add(nota);
        await _db.SaveChangesAsync(cancellationToken);
        var conceptoNombre = request.ConceptoActividadId is Guid cid
            ? await _db.ConceptosActividad.Where(c => c.Id == cid).Select(c => c.Name).FirstOrDefaultAsync(cancellationToken)
            : null;
        return TerceroResult<TerceroNotaDto>.Ok(new TerceroNotaDto(
            nota.Id, nota.TerceroId, nota.Texto, nota.Accion, nota.Categoria, nota.Subcategoria, nota.Autor, nota.CreatedAt,
            nota.ConceptoActividadId, conceptoNombre, nota.FormResponseId, nota.Valor));
    }

    public async Task<TerceroResult<bool>> DeleteNotaAsync(
        Guid notaId, CancellationToken cancellationToken = default)
    {
        var nota = await _db.TerceroNotas.FirstOrDefaultAsync(x => x.Id == notaId, cancellationToken);
        if (nota is null)
        {
            return TerceroResult<bool>.NotFound("La nota no existe.");
        }
        _db.TerceroNotas.Remove(nota);
        await _db.SaveChangesAsync(cancellationToken);
        return TerceroResult<bool>.Ok(true);
    }

    public async Task<TerceroKpisDto> GetKpisAsync(CancellationToken cancellationToken = default)
    {
        await using var db = _dbFactory.Create();
        var activos = db.Terceros.AsNoTracking().Where(t => t.Estado != TerceroEstado.Inactivo);
        var clientes = await activos.CountAsync(
            t => (t.Perfiles & TerceroPerfil.Cliente) == TerceroPerfil.Cliente, cancellationToken);
        var empresas = await activos.CountAsync(t => t.Tipo == TerceroTipo.Empresa, cancellationToken);
        var personas = await activos.CountAsync(t => t.Tipo == TerceroTipo.Persona, cancellationToken);
        // Contactos asociados = contactos embebidos + personas reasignadas a una empresa.
        var contactosEmbebidos = await db.TerceroContactos.AsNoTracking().CountAsync(cancellationToken);
        var personasAsignadas = await activos.CountAsync(t => t.EmpresaId != null, cancellationToken);
        return new TerceroKpisDto(clientes, empresas, personas, contactosEmbebidos + personasAsignadas);
    }

    // ---- Internos ----

    private async Task<string?> ValidateEmpresaTargetAsync(Guid empresaId, CancellationToken cancellationToken)
    {
        var empresa = await _db.Terceros.AsNoTracking()
            .FirstOrDefaultAsync(x => x.Id == empresaId, cancellationToken);
        if (empresa is null)
        {
            return "La empresa destino no existe.";
        }
        if (empresa.Tipo != TerceroTipo.Empresa)
        {
            return "El destino de la asignacion debe ser una empresa.";
        }
        return null;
    }

    private static void ApplyRequest(Tercero entity, SaveTerceroRequest request, string nombre, Guid? empresaId)
    {
        entity.Nombre = nombre;
        entity.Tipo = request.Tipo;
        entity.Perfiles = request.Perfiles;
        entity.Estado = request.Estado;
        entity.Vendedor = Normalize(request.Vendedor);
        entity.VendedorAsesorId = request.VendedorAsesorId;
        entity.Ciudad = Normalize(request.Ciudad);
        entity.IdTipo = request.IdTipo;
        entity.IdValor = request.IdTipo == TerceroIdTipo.Ninguno ? null : Normalize(request.IdValor);
        entity.Sector = Normalize(request.Sector);
        entity.Cargo = Normalize(request.Cargo);
        entity.Email = Normalize(request.Email);
        entity.Telefono = Normalize(request.Telefono);
        entity.EmpresaId = empresaId;
        entity.FichasJson = Normalize(request.FichasJson);
        entity.ImagenUrl = Normalize(request.ImagenUrl);
    }

    private static TerceroDetailDto ToDetail(
        Tercero t, string? empresaNombre, IReadOnlyList<TerceroContactoDto> contactos,
        string? vendedorAsesorNombre = null) => new(
        t.Id,
        t.Nombre,
        t.Tipo,
        t.Perfiles,
        t.Estado,
        t.Vendedor,
        t.Ciudad,
        t.IdTipo,
        t.IdValor,
        FormatIdentificacion(t.IdTipo, t.IdValor),
        t.Sector,
        t.Cargo,
        t.Email,
        t.Telefono,
        t.EmpresaId,
        empresaNombre,
        t.Tipo == TerceroTipo.Empresa,
        t.Tipo == TerceroTipo.Persona,
        t.FichasJson,
        ParseFichas(t.FichasJson),
        contactos,
        t.VendedorAsesorId,
        vendedorAsesorNombre,
        t.ImagenUrl);

    private static string FormatIdentificacion(TerceroIdTipo tipo, string? valor)
    {
        if (tipo == TerceroIdTipo.Ninguno || string.IsNullOrWhiteSpace(valor))
        {
            return "Sin identificacion";
        }
        return tipo switch
        {
            TerceroIdTipo.Nit => $"NIT {valor}",
            TerceroIdTipo.Identificacion => $"CC {valor}",
            TerceroIdTipo.Correo => valor,
            TerceroIdTipo.Telefono => $"Tel {valor}",
            _ => valor
        };
    }

    private static string? Normalize(string? value)
        => string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>Valida que FichasJson (si viene) sea un objeto JSON. Devuelve el error o null.</summary>
    private static string? ValidateFichas(string? fichasJson)
    {
        if (string.IsNullOrWhiteSpace(fichasJson)) { return null; }
        try
        {
            using var doc = JsonDocument.Parse(fichasJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object)
            {
                return "Las fichas deben ser un objeto JSON (ficha -> campos).";
            }
        }
        catch (JsonException ex)
        {
            return $"Fichas: JSON invalido ({ex.Message}).";
        }
        return null;
    }

    /// <summary>
    /// Parsea FichasJson a un diccionario ficha -&gt; (campo -&gt; valor). Defensivo: ante JSON
    /// invalido o formas inesperadas devuelve un diccionario vacio (el detalle nunca falla por esto).
    /// </summary>
    private static IReadOnlyDictionary<string, IReadOnlyDictionary<string, string?>> ParseFichas(string? fichasJson)
    {
        var result = new Dictionary<string, IReadOnlyDictionary<string, string?>>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(fichasJson)) { return result; }
        try
        {
            using var doc = JsonDocument.Parse(fichasJson);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) { return result; }
            foreach (var ficha in doc.RootElement.EnumerateObject())
            {
                var campos = new Dictionary<string, string?>(StringComparer.Ordinal);
                if (ficha.Value.ValueKind == JsonValueKind.Object)
                {
                    foreach (var campo in ficha.Value.EnumerateObject())
                    {
                        campos[campo.Name] = campo.Value.ValueKind switch
                        {
                            JsonValueKind.String => campo.Value.GetString(),
                            JsonValueKind.Null => null,
                            _ => campo.Value.GetRawText()
                        };
                    }
                }
                result[ficha.Name] = campos;
            }
        }
        catch (JsonException)
        {
            return new Dictionary<string, IReadOnlyDictionary<string, string?>>(StringComparer.Ordinal);
        }
        return result;
    }
}
