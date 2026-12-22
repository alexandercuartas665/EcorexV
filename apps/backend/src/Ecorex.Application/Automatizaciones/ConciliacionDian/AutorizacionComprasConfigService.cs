using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Crm;
using Ecorex.Application.Forms;
using Ecorex.Application.Rules;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Automatizaciones.ConciliacionDian;

/// <summary>Config del modulo "Autorizacion facturas compras DIAN": el concepto de actividad (categoria/
/// subcategoria 000270) elegido + el formulario a asociar. Es lo que se muestra en el panel del modulo.</summary>
public sealed record AutorizacionModConfigDto(
    Guid? SubcategoriaId, string? Subcategoria, string? Categoria,
    Guid? FormDefinitionId, string? FormTitle);

/// <summary>Un mapeo del "Direccionar compra": el valor del campo <see cref="FormField"/> del formulario de
/// la tarea se escribe en la columna <see cref="Target"/> del renglon del conciliador. Target = "oc" |
/// "numsol" | "dyn:{fieldKey}".</summary>
public sealed record DireccionarMapDto(string FormField, string Target);

/// <summary>Config del boton "Direccionar compra": habilitado + los mapeos campo-del-formulario -> columna.</summary>
public sealed record DireccionarConfigDto(bool Enabled, IReadOnlyList<DireccionarMapDto> Mappings);

/// <summary>Opcion de campo del formulario (para el editor de mapeos del modal).</summary>
public sealed record FormFieldOptionDto(string Code, string Label);

/// <summary>
/// Una "salida al flujo de tareas": un concepto de actividad (000270, que trae su flujo) + el formulario a usar
/// + su propio "Direccionar compra". Permite que distintos tipos de autorizacion (con modelos de permiso
/// diferentes) tengan cada uno su flujo y su formulario. Cuando hay varias, la grilla pregunta cual usar al crear.
/// </summary>
public sealed record SalidaFlujoDto(
    Guid Id, string Nombre,
    Guid? SubcategoriaId, string? Subcategoria, string? Categoria,
    Guid? FormDefinitionId, string? FormTitle,
    bool DireccionarEnabled, IReadOnlyList<DireccionarMapDto> DireccionarMaps,
    // Secciones (contenedores) del formulario a OCULTAR cuando este se muestra en el modulo de autorizacion
    // (ej. el visor de documentos sobra ahi porque el PDF ya se ve aparte). Ids de FormContainer.
    IReadOnlyList<Guid>? HiddenContainerIds = null);

/// <summary>Una seccion (contenedor con nombre) de un formulario, para el selector de "secciones a ocultar".</summary>
public sealed record FormContainerOptionDto(Guid Id, string Name);

/// <summary>
/// Regla del asistente de IA POR PROVEEDOR: cuando el agente procesa una factura de ese proveedor, valida con la
/// instruccion (prompt) SI la regla se cumple (si/no); si se cumple, se aplica la asignacion PRE-ELEGIDA aqui:
/// el usuario (<see cref="AssignUserId"/>) y/o la salida/concepto de actividad (<see cref="SalidaId"/>). Asi el
/// agente solo decide si la condicion se cumple y el "selector" ya esta resuelto por configuracion. Es solo
/// configuracion (el cableado de la IA viene despues). Proveedor = NIT o nombre (texto libre).
/// </summary>
public sealed record AsistenteProveedorReglaDto(
    Guid Id, string Proveedor, string Prompt,
    Guid? AssignUserId = null, Guid? SalidaId = null,
    AsistenteExtraccionDto? Extraer = null);

/// <summary>
/// Extraccion de un campo con el asistente (ADR-0191): en la MISMA consulta en que evalua la regla, la IA lee el
/// texto del documento (notas, referencia de orden, descripcion de items) siguiendo <see cref="Instruccion"/> y
/// devuelve los valores candidatos; el SISTEMA (no la IA) los valida contra el contenedor <see cref="ContainerId"/>
/// buscando en <see cref="SearchColumn"/> y propone el valor de <see cref="ReturnColumn"/> para escribirlo en
/// <see cref="Target"/> (oc | numsol | dyn:{fieldKey}). <see cref="Prefijos"/> = prefijos validos separados por coma
/// (p. ej. "OMP,OSE") para el match por numero cuando el proveedor omitio el prefijo. Solo se propone; se escribe al
/// confirmar y solo si el campo esta vacio.
/// </summary>
public sealed record AsistenteExtraccionDto(
    string Target, string Instruccion, Guid ContainerId, string ContainerLabel,
    string SearchColumn, string ReturnColumn, string Prefijos = "")
{
    /// <summary>true si tiene lo minimo para correr (campo destino, contenedor y columnas).</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool EsValida => !string.IsNullOrWhiteSpace(Target) && ContainerId != Guid.Empty
        && !string.IsNullOrWhiteSpace(SearchColumn) && !string.IsNullOrWhiteSpace(ReturnColumn);
}

/// <summary>
/// Config de las integraciones con el sistema contable (core VB.NET): al habilitarse, el conciliador puede ENVIAR
/// los documentos de la factura a la API <c>sweb_cargar_documentos.ashx</c>. Se admiten VARIAS integraciones
/// (<see cref="IntegracionContableConfigDto.Integraciones"/>), cada una con su propia URL, concepto, usuario,
/// archivos a enviar y el mapeo de parametros de la API a columnas de la parrilla. Por-tenant. Esto es
/// configuracion; el disparo del envio (al conciliar/aprobar o manual) se cablea aparte.
/// </summary>
public sealed record IntegracionContableConfigDto(
    IReadOnlyList<IntegracionContableItemDto> Integraciones);

/// <summary>
/// Una integracion con el sistema contable. <see cref="Concepto"/> es un codigo FIJO que el contable asigna
/// al documento (se escribe aqui). Los flags eligen que archivos se envian: PDF/XML de la DIAN y PDF/XML del
/// "Proveedor de facturacion" (antes "Newton"). <see cref="Mappings"/> enlaza cada parametro de la API
/// (documento, tipo, observacion, empresa, cedula, contrato) con una columna de la parrilla del conciliador,
/// de donde se toma el valor por renglon al enviar.
/// </summary>
public sealed record IntegracionContableItemDto(
    Guid Id,
    string Nombre,
    bool Enabled,
    string ApiUrl,
    string Concepto,
    string Usuario,
    bool SendPdfProveedor,
    bool SendPdfDian,
    bool SendXmlProveedor,
    bool SendXmlDian,
    IReadOnlyList<IntegracionFieldMapDto> Mappings);

/// <summary>Mapeo de un parametro de la API (<see cref="ApiField"/>: documento/tipo/observacion/empresa/cedula/contrato).
/// <see cref="Source"/> indica el origen del valor: <c>"column"</c> toma el valor de la columna de la parrilla cuya
/// clave esta en <see cref="Value"/> (incluye columnas calculadas/dinamicas <c>dyn:*</c>); <c>"text"</c> envia el
/// literal de <see cref="Value"/> tal cual en todos los renglones. Si no hay mapeo, el parametro no se envia.</summary>
public sealed record IntegracionFieldMapDto(string ApiField, string Source, string Value);

/// <summary>Un "evento de extraccion" configurado en el conciliador: un flujo (DRON) del modulo de Extraccion de
/// datos que "Importar del bot" ejecuta, en el <see cref="Orden"/> dado, ANTES de importar las facturas a la
/// parrilla. <see cref="FlowName"/> se resuelve al leer (si el flujo ya no existe, el evento se omite).</summary>
public sealed record ExtraccionEventoDto(Guid FlowId, string FlowName, int Orden);

/// <summary>Un flujo de extraccion disponible para elegir en el tab (id + nombre + codigo opcional).</summary>
public sealed record ExtraccionFlujoOptDto(Guid FlowId, string Nombre, string? Codigo);

/// <summary>
/// Configuracion POR TENANT del modulo de autorizacion. Guarda en TenantConfiguration (clave/valor, JSON) la
/// subcategoria de actividad (000270) y el formulario a asociar. El formulario se elige APARTE (no se hereda).
/// NO dispara la accion de autorizacion (crear la actividad): eso va en otra fase.
/// </summary>
public interface IAutorizacionComprasConfigService
{
    Task<AutorizacionModConfigDto> GetAsync(CancellationToken ct = default);
    Task SetAsync(Guid? subcategoriaId, Guid? formDefinitionId, CancellationToken ct = default);
    /// <summary>Conceptos de actividad = subcategorias 000270 (con su categoria).</summary>
    Task<IReadOnlyList<TareaProcesoOpcionDto>> ListSubcategoriasAsync(CancellationToken ct = default);
    /// <summary>Formularios disponibles para asociar.</summary>
    Task<IReadOnlyList<FormDefinitionListItemDto>> ListFormulariosAsync(CancellationToken ct = default);

    /// <summary>Usuario asignado (borrador) a una factura para la autorizacion. null si no hay.</summary>
    Task<Guid?> GetAsignadoAsync(Guid renglonId, CancellationToken ct = default);
    /// <summary>Guarda (o limpia con null) el usuario asignado a una factura. Persiste en un unico
    /// TenantConfiguration (mapa JSON renglon->usuario); es el "Guardar cambios" del panel.</summary>
    Task SetAsignadoAsync(Guid renglonId, Guid? userId, CancellationToken ct = default);

    /// <summary>Numero de actividad ya solicitada para una factura (anti-duplicado). null si no se ha solicitado.</summary>
    Task<string?> GetSolicitadaAsync(Guid renglonId, CancellationToken ct = default);
    Task SetSolicitadaAsync(Guid renglonId, string taskNumber, CancellationToken ct = default);
    /// <summary>Quita el vinculo renglon-&gt;tarea del mapa "solicitadas" (al devolver el documento al conciliador,
    /// para que un re-direccionamiento cree una tarea nueva). Idempotente.</summary>
    Task ClearSolicitadaAsync(Guid renglonId, CancellationToken ct = default);
    /// <summary>Mapa COMPLETO renglon->numero de actividad ya creada (una sola lectura; para pintar la grilla
    /// del conciliador en bloque). Lo comparten la autorizacion y la creacion de tareas por linea.</summary>
    Task<IReadOnlyDictionary<Guid, string>> GetSolicitadasMapAsync(CancellationToken ct = default);
    /// <summary>Resuelve el Id de la tarea por su numero (para abrir el detalle desde el badge del conciliador).
    /// null si no existe. El filtro global por tenant aplica.</summary>
    Task<Guid?> ResolveTaskIdByNumberAsync(string number, CancellationToken ct = default);

    /// <summary>True si la tarea con ese numero ya esta TERMINADA o CERRADA (Done/Closed): su factura ya no esta
    /// por autorizar y su formulario queda de solo lectura.</summary>
    Task<bool> IsTareaTerminadaAsync(string number, CancellationToken ct = default);

    /// <summary>Facturas (renglones) cuya tarea ligada ya esta terminada o cerrada: el modulo de autorizacion
    /// no las muestra (la tarea que las portaba se cerro).</summary>
    Task<IReadOnlySet<Guid>> GetRenglonesConTareaTerminadaAsync(CancellationToken ct = default);

    // ---- Integracion contable: renglones ya ENVIADOS al sistema contable (anti-reenvio) ----
    /// <summary>Mapa renglon-&gt;LOT de los ya enviados con exito al contable. "Pendiente" para el envio = NO esta
    /// como clave. El valor es el/los numero(s) LOT que devolvio el contable (puede venir vacio si no se pudo leer).</summary>
    Task<IReadOnlyDictionary<Guid, string>> GetEnviadosContableAsync(CancellationToken ct = default);
    /// <summary>Marca (idempotente, por factura) un renglon como enviado al contable con su LOT. Persiste en un
    /// unico TenantConfiguration (mapa renglon-&gt;LOT). Se llama apenas cada factura sube con exito (durable).</summary>
    Task MarkEnviadoContableAsync(Guid renglonId, string lote, CancellationToken ct = default);

    // ---- "Direccionar compra": boton del formulario que devuelve datos del form al renglon del conciliador ----
    /// <summary>Config del boton "Direccionar compra" (habilitado + mapeos campo->columna).</summary>
    Task<DireccionarConfigDto> GetDireccionarAsync(CancellationToken ct = default);
    /// <summary>Guarda la config y, si queda habilitada con mapeos, AUTO-CABLEA en el formulario el boton
    /// "Direccionar compra" + la regla DIRECCIONAR_CONCILIADOR (idempotente).</summary>
    Task SetDireccionarAsync(bool enabled, IReadOnlyList<DireccionarMapDto> mappings, Guid? formDefinitionId, CancellationToken ct = default);
    /// <summary>Resuelve el renglon del conciliador a partir del numero de tarea (reverse del mapa solicitadas;
    /// no hay FK task->renglon). null si no se encuentra.</summary>
    Task<Guid?> ResolveRenglonByTaskNumberAsync(string taskNumber, CancellationToken ct = default);
    /// <summary>Resuelve el renglon desde la REFERENCIA del formulario, venga como quiera: primero como numero
    /// de tarea (form abierto dentro de la tarea creada), y si no, como id de renglon directo (form abierto en
    /// el PANEL del modulo de autorizacion, cuya referencia ES el id del renglon). null si ninguna aplica.</summary>
    Task<Guid?> ResolveRenglonByReferenceAsync(string reference, CancellationToken ct = default);
    /// <summary>Campos (code+label) de un formulario, para el editor de mapeos (excluye no-dato: Button/Heading/etc.).</summary>
    Task<IReadOnlyList<FormFieldOptionDto>> ListFormFieldsAsync(Guid formDefinitionId, CancellationToken ct = default);

    /// <summary>Codigos de campo que son texto/numero/fecha PLANOS (SourceKind=Options): los unicos seguros para
    /// prellenar con datos crudos de la factura. EXCLUYE campos repurposados a lookup del Contenedor, usuario del
    /// sistema, tercero, item, etc., para no pisarlos con el valor crudo (p. ej. meter la fecha en un campo que
    /// ahora es un selector de usuario).</summary>
    Task<IReadOnlySet<string>> GetPlainTextFieldCodesAsync(Guid formDefinitionId, CancellationToken ct = default);
    /// <summary>Tipo de control (ControlType.ToString(): Text/Date/Toggle/Select/...) por codigo de campo del
    /// formulario. Lo usa el prellenado al crear la tarea para escribir cada campo con su "type" correcto y
    /// coercionar el valor (p. ej. "1" del renglon -> "true" en un Toggle, id de usuario en un Select).</summary>
    Task<IReadOnlyDictionary<string, string>> GetFieldControlTypesAsync(Guid formDefinitionId, CancellationToken ct = default);
    /// <summary>Secciones (contenedores de nivel superior, con nombre) de un formulario, para elegir cuales ocultar.</summary>
    Task<IReadOnlyList<FormContainerOptionDto>> ListFormContainersAsync(Guid formDefinitionId, CancellationToken ct = default);
    /// <summary>Secciones a ocultar en autorizacion para el formulario dado (salen de la salida cuyo form coincide).</summary>
    Task<IReadOnlyList<Guid>> GetHiddenContainerIdsForFormAsync(Guid formDefinitionId, CancellationToken ct = default);

    // ---- Salidas al flujo de tareas (N conceptos+formularios configurables; cada una con su Direccionar) ----
    /// <summary>Lista las salidas configuradas (con nombres resueltos). Si no hay salidas pero existe la config
    /// legacy (un solo concepto+formulario), la migra a UNA salida por defecto (idempotente).</summary>
    Task<IReadOnlyList<SalidaFlujoDto>> ListSalidasAsync(CancellationToken ct = default);
    /// <summary>Guarda la lista de salidas. Por cada salida: asocia el formulario a su concepto (para que el form
    /// "caiga" en la tarea) y, si tiene Direccionar habilitado con mapeos, auto-cablea el boton+regla en su formulario.</summary>
    Task SaveSalidasAsync(IReadOnlyList<SalidaFlujoDto> salidas, CancellationToken ct = default);
    /// <summary>Config de "Direccionar compra" para el formulario dado (busca la salida cuyo formulario coincide;
    /// si ninguna, cae a la config legacy). Lo usa el verbo DIRECCIONAR_CONCILIADOR para resolver los mapeos por form.</summary>
    Task<DireccionarConfigDto> GetDireccionarByFormAsync(Guid formDefinitionId, CancellationToken ct = default);

    // ---- Asistente de IA del conciliador (agente elegido para apoyar la gestion) ----
    /// <summary>Id del agente de IA elegido como asistente del conciliador (null si no hay). Por-tenant.</summary>
    Task<Guid?> GetAsistenteAgentIdAsync(CancellationToken ct = default);
    /// <summary>Guarda (o limpia con null) el agente de IA asistente del conciliador.</summary>
    Task SetAsistenteAgentIdAsync(Guid? agentId, CancellationToken ct = default);

    /// <summary>Reglas del asistente por proveedor (proveedor + prompt para elegir la ruta de flujo). Por-tenant.</summary>
    Task<IReadOnlyList<AsistenteProveedorReglaDto>> GetAsistenteReglasAsync(CancellationToken ct = default);
    /// <summary>Guarda las reglas del asistente por proveedor (descarta las vacias).</summary>
    Task SaveAsistenteReglasAsync(IReadOnlyList<AsistenteProveedorReglaDto> reglas, CancellationToken ct = default);

    // ---- Integracion con el sistema contable (envio de documentos via API del core VB.NET) ----
    /// <summary>Config de la integracion contable (habilitado, URL de la API, concepto fijo, tipo, usuario y
    /// que documentos enviar). Por-tenant.</summary>
    Task<IntegracionContableConfigDto> GetIntegracionAsync(CancellationToken ct = default);
    /// <summary>Guarda la config de la integracion contable.</summary>
    Task SetIntegracionAsync(IntegracionContableConfigDto cfg, CancellationToken ct = default);

    // ---- Eventos de extraccion (flujos del modulo "Extraccion de datos" que "Importar del bot" corre en orden) ----
    /// <summary>Flujos de extraccion configurados, EN ORDEN. Resuelve el nombre de cada uno y descarta los ids
    /// cuyo flujo ya no existe. Por-tenant.</summary>
    Task<IReadOnlyList<ExtraccionEventoDto>> GetExtraccionAsync(CancellationToken ct = default);
    /// <summary>Guarda la lista ORDENADA de flujos de extraccion (por id, dedup). Vacio = ninguno.</summary>
    Task SetExtraccionAsync(IReadOnlyList<Guid> flowIdsEnOrden, CancellationToken ct = default);
    /// <summary>Todos los flujos de extraccion del tenant (id + nombre + codigo) para el desplegable del tab.</summary>
    Task<IReadOnlyList<ExtraccionFlujoOptDto>> ListFlujosExtraccionAsync(CancellationToken ct = default);

    // ---- Filtros rapidos de la grilla: juego POR DEFECTO de la empresa (lo define un admin) ----
    /// <summary>Claves de campo (en orden) que la barra de filtros rapidos muestra a quien aun no personalizo.
    /// null = la empresa no definio juego por defecto.</summary>
    Task<IReadOnlyList<string>?> GetFiltrosRapidosDefaultAsync(CancellationToken ct = default);
    /// <summary>Guarda el juego por defecto (dedup, en orden). Lista vacia = quitar el defecto de la empresa.</summary>
    Task SetFiltrosRapidosDefaultAsync(IReadOnlyList<string> keys, CancellationToken ct = default);
}

public sealed class AutorizacionComprasConfigService : IAutorizacionComprasConfigService
{
    private const string ConfigKey = "autorizacion-compras-dian.config";
    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly IConceptoActividadService _conceptos;
    private readonly IFormDefinitionService _forms;
    private readonly IRuleDocumentService _rules;
    private readonly IConciliacionAsignacionHistorialService _hist;
    // Contextos EFIMEROS (ADR-0157): el ligado factura->tarea se escribe en un contexto propio para no arrastrar lo
    // pendiente del DbContext de larga vida del circuito. Null en pruebas que no lo proveen (cae al _db).
    private readonly IApplicationDbContextFactory? _dbFactory;

    public AutorizacionComprasConfigService(IApplicationDbContext db, ITenantContext tenant,
        IConceptoActividadService conceptos, IFormDefinitionService forms, IRuleDocumentService rules,
        IConciliacionAsignacionHistorialService hist, IApplicationDbContextFactory? dbFactory = null)
    {
        _db = db; _tenant = tenant; _conceptos = conceptos; _forms = forms; _rules = rules; _hist = hist;
        _dbFactory = dbFactory;
    }

    private sealed record Stored(Guid? Sub, Guid? Form);

    public Task<IReadOnlyList<TareaProcesoOpcionDto>> ListSubcategoriasAsync(CancellationToken ct = default)
        => _conceptos.ListTareasProcesoAsync(ct);

    public Task<IReadOnlyList<FormDefinitionListItemDto>> ListFormulariosAsync(CancellationToken ct = default)
        => _forms.ListAsync(false, ct);

    public async Task<AutorizacionModConfigDto> GetAsync(CancellationToken ct = default)
    {
        var raw = await _db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == ConfigKey)
            .Select(c => c.ConfigValue)
            .FirstOrDefaultAsync(ct);
        var stored = Parse(raw);

        string? subNombre = null, categoria = null, formTitle = null;
        if (stored.Sub is Guid sid)
        {
            var sub = (await _conceptos.ListTareasProcesoAsync(ct)).FirstOrDefault(x => x.SubcategoriaId == sid);
            subNombre = sub?.Nombre; categoria = sub?.Categoria;
        }
        if (stored.Form is Guid fid)
        {
            var f = (await _forms.ListAsync(true, ct)).FirstOrDefault(x => x.Id == fid);
            formTitle = f?.Title;
        }
        return new AutorizacionModConfigDto(stored.Sub, subNombre, categoria, stored.Form, formTitle);
    }

    public async Task SetAsync(Guid? subcategoriaId, Guid? formDefinitionId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid) { return; }
        var row = await _db.TenantConfigurations.FirstOrDefaultAsync(c => c.ConfigKey == ConfigKey, ct);
        if (subcategoriaId is null && formDefinitionId is null)
        {
            if (row is not null) { _db.TenantConfigurations.Remove(row); await _db.SaveChangesAsync(ct); }
            return;
        }
        var json = JsonSerializer.Serialize(new Stored(subcategoriaId, formDefinitionId));
        if (row is null)
        {
            _db.TenantConfigurations.Add(new TenantConfiguration { TenantId = tid, ConfigKey = ConfigKey, ConfigValue = json });
        }
        else { row.ConfigValue = json; }

        // ASOCIAR el formulario a la subcategoria: la tarea muestra ActividadSubcategoria.FormDefinitionId,
        // asi que al elegir el form aqui queda enlazado en la actividad que nace del concepto.
        if (subcategoriaId is Guid sid)
        {
            var sub = await _db.ActividadSubcategorias.FirstOrDefaultAsync(s => s.Id == sid, ct);
            if (sub is not null) { sub.FormDefinitionId = formDefinitionId; }
        }
        await _db.SaveChangesAsync(ct);
    }

    private static Stored Parse(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) { return new(null, null); }
        try { return JsonSerializer.Deserialize<Stored>(raw) ?? new(null, null); }
        catch { return new(null, null); }
    }

    // ---- Asignaciones por factura (mapa renglon->usuario en un unico TenantConfiguration) ----
    private const string AsignKey = "autorizacion-compras-dian.asignaciones";

    public async Task<Guid?> GetAsignadoAsync(Guid renglonId, CancellationToken ct = default)
    {
        var map = await LeerAsignacionesAsync(ct);
        return map.TryGetValue(renglonId.ToString(), out var v) && Guid.TryParse(v, out var g) ? g : null;
    }

    public async Task SetAsignadoAsync(Guid renglonId, Guid? userId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid) { return; }
        var map = ParseMap(await LeerConfigFrescaAsync(AsignKey, ct));
        var key = renglonId.ToString();
        var prev = map.TryGetValue(key, out var pv) && Guid.TryParse(pv, out var pg) ? (Guid?)pg : null;
        if (userId is Guid uid) { map[key] = uid.ToString(); } else { map.Remove(key); }
        await PonerConfigAsync(tid, AsignKey, JsonSerializer.Serialize(map), ct);

        // Historial: contar un direccionamiento solo cuando se asigna a un usuario REAL y DISTINTO del anterior
        // (evita doble conteo si se re-escribe el mismo). Al direccionar, el documento deja de estar "rechazado".
        if (userId is Guid nuid && nuid != prev)
        {
            await _hist.RegistrarAsync(renglonId, nuid, null, ConciliacionAsignacionAccion.Asignado, ct);
            var r = await _db.ConciliacionDianRenglones.FirstOrDefaultAsync(x => x.Id == renglonId, ct);
            await _db.RecargarAsync(r, ct);
            if (r is not null) { r.Rechazado = false; }
        }
        await _db.SaveChangesAsync(ct);
    }

    private async Task<Dictionary<string, string>> LeerAsignacionesAsync(CancellationToken ct)
    {
        var raw = await _db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == AsignKey).Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);
        return ParseMap(raw);
    }

    // ---- Facturas ya solicitadas (mapa renglon->numero de actividad) ----
    internal const string SolicKey = "autorizacion-compras-dian.solicitadas";

    public async Task<string?> GetSolicitadaAsync(Guid renglonId, CancellationToken ct = default)
    {
        var raw = await _db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == SolicKey).Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);
        return ParseMap(raw).TryGetValue(renglonId.ToString(), out var v) ? v : null;
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetSolicitadasMapAsync(CancellationToken ct = default)
    {
        var raw = await _db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == SolicKey).Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);
        var result = new Dictionary<Guid, string>();
        foreach (var kv in ParseMap(raw)) { if (Guid.TryParse(kv.Key, out var g)) { result[g] = kv.Value; } }
        return result;
    }

    private static readonly TaskItemStatus[] EstadosTerminados = { TaskItemStatus.Done, TaskItemStatus.Closed };

    public async Task<bool> IsTareaTerminadaAsync(string number, CancellationToken ct = default)
    {
        number = (number ?? string.Empty).Trim();
        if (number.Length == 0) { return false; }
        return await _db.TaskItems.AsNoTracking()
            .AnyAsync(t => t.Number == number && EstadosTerminados.Contains(t.Status), ct);
    }

    public async Task<IReadOnlySet<Guid>> GetRenglonesConTareaTerminadaAsync(CancellationToken ct = default)
    {
        var map = await GetSolicitadasMapAsync(ct);
        if (map.Count == 0) { return new HashSet<Guid>(); }
        var numeros = map.Values.Where(v => !string.IsNullOrWhiteSpace(v)).Distinct().ToList();
        var terminadas = (await _db.TaskItems.AsNoTracking()
                .Where(t => numeros.Contains(t.Number) && EstadosTerminados.Contains(t.Status))
                .Select(t => t.Number)
                .ToListAsync(ct))
            .ToHashSet(StringComparer.Ordinal);
        return map.Where(kv => terminadas.Contains(kv.Value)).Select(kv => kv.Key).ToHashSet();
    }

    public async Task<Guid?> ResolveTaskIdByNumberAsync(string number, CancellationToken ct = default)
    {
        number = (number ?? string.Empty).Trim();
        if (number.Length == 0) { return null; }
        return await _db.TaskItems.AsNoTracking()
            .Where(t => t.Number == number)
            .Select(t => (Guid?)t.Id)
            .FirstOrDefaultAsync(ct);
    }

    public async Task SetSolicitadaAsync(Guid renglonId, string taskNumber, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid) { return; }
        if (_dbFactory is not null)
        {
            // Contexto EFIMERO: lee la fila FRESCA y guarda SOLO el mapa. El SaveChanges del circuito vaciaba TODO lo
            // pendiente de su DbContext; una entidad vieja ajena hacia fallar el ligado (DbUpdateConcurrencyException)
            // y la factura quedaba sin tarea -> otro usuario la volvia a crear (SOLDARCO FEVQ23752, 2026-12-02).
            await using var db = _dbFactory.Create();
            var fila = await db.TenantConfigurations.FirstOrDefaultAsync(c => c.ConfigKey == SolicKey, ct);
            var mapa = ParseMap(fila?.ConfigValue);
            mapa[renglonId.ToString()] = taskNumber;
            var json = JsonSerializer.Serialize(mapa);
            if (fila is null)
            {
                db.TenantConfigurations.Add(new TenantConfiguration { TenantId = tid, ConfigKey = SolicKey, ConfigValue = json });
            }
            else
            {
                fila.ConfigValue = json;
            }
            await db.SaveChangesAsync(ct);
            return;
        }
        var map = ParseMap(await LeerConfigFrescaAsync(SolicKey, ct));
        map[renglonId.ToString()] = taskNumber;
        await PonerConfigAsync(tid, SolicKey, JsonSerializer.Serialize(map), ct);
        await _db.SaveChangesAsync(ct);
    }

    public async Task ClearSolicitadaAsync(Guid renglonId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid) { return; }
        // Lectura FRESCA: con la copia rastreada (vieja) del circuito, el renglon recien ligado no aparecia, Remove
        // devolvia false y el vinculo quedaba -> el conciliador seguia bloqueando el responsable tras "Rechazar".
        var raw = await LeerConfigFrescaAsync(SolicKey, ct);
        if (raw is null) { return; }
        var map = ParseMap(raw);
        if (!map.Remove(renglonId.ToString())) { return; } // ya no estaba: idempotente
        await PonerConfigAsync(tid, SolicKey, JsonSerializer.Serialize(map), ct);
        await _db.SaveChangesAsync(ct);
    }

    /// <summary>Valor ACTUAL en BD de una clave de config (AsNoTracking). El _db del circuito es de larga vida: una
    /// fila ya rastreada NO se refresca al re-consultarla (EF conserva sus valores en memoria), asi que los mapas
    /// JSON compartidos (asignaciones, solicitadas, enviados, salidas) se leen siempre por aqui antes de modificarse.</summary>
    private Task<string?> LeerConfigFrescaAsync(string key, CancellationToken ct)
        => _db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == key).Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);

    /// <summary>Deja el valor de la clave en el contexto (alta o UPDATE forzado; el SaveChanges lo hace quien llama).
    /// Update marca la fila completa como modificada: aunque la copia rastreada este vieja y coincida con el valor
    /// nuevo, el UPDATE se emite igual (sin token de concurrencia en TenantConfiguration).</summary>
    private async Task PonerConfigAsync(Guid tid, string key, string json, CancellationToken ct)
    {
        var row = await _db.TenantConfigurations.FirstOrDefaultAsync(c => c.ConfigKey == key, ct);
        if (row is null)
        {
            _db.TenantConfigurations.Add(new TenantConfiguration { TenantId = tid, ConfigKey = key, ConfigValue = json });
            return;
        }
        row.ConfigValue = json;
        _db.TenantConfigurations.Update(row);
    }

    internal static Dictionary<string, string> ParseMap(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) { return new(); }
        try { return JsonSerializer.Deserialize<Dictionary<string, string>>(raw) ?? new(); }
        catch { return new(); }
    }

    // ---- Facturas ya enviadas al sistema contable (anti-reenvio; mapa renglon->fecha ISO) ----
    private const string EnviadoContableKey = "conciliacion-dian.enviados-contable";

    public async Task<IReadOnlyDictionary<Guid, string>> GetEnviadosContableAsync(CancellationToken ct = default)
    {
        var raw = await _db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == EnviadoContableKey).Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);
        var map = new Dictionary<Guid, string>();
        foreach (var kv in ParseMap(raw)) { if (Guid.TryParse(kv.Key, out var g)) { map[g] = kv.Value; } }
        return map;
    }

    public async Task MarkEnviadoContableAsync(Guid renglonId, string lote, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid) { return; }
        var map = ParseMap(await LeerConfigFrescaAsync(EnviadoContableKey, ct));
        var k = renglonId.ToString();
        // Valor = LOT; si no se pudo leer el LOT, guarda la fecha ISO para dejar constancia del envio.
        var val = string.IsNullOrWhiteSpace(lote) ? DateTimeOffset.UtcNow.ToString("o") : lote;
        if (map.TryGetValue(k, out var prev) && prev == val) { return; } // idempotente
        map[k] = val;
        await PonerConfigAsync(tid, EnviadoContableKey, JsonSerializer.Serialize(map), ct);
        await _db.SaveChangesAsync(ct);
    }

    // ================= "Direccionar compra" (boton del form -> columna del conciliador) =================
    private const string DireccionarKey = "conciliacion-dian.direccionar";
    private const string DireccionarVerb = "DIRECCIONAR_CONCILIADOR";
    private const string DireccionarButtonCode = "btn_direccionar";
    private const string DireccionarDocCode = "DIRECCIONAR-CONCILIADOR";
    private sealed record DireccionarStored(bool Enabled, List<DireccionarMapDto> Mappings);

    public async Task<DireccionarConfigDto> GetDireccionarAsync(CancellationToken ct = default)
    {
        var raw = await _db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == DireccionarKey).Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);
        if (string.IsNullOrWhiteSpace(raw)) { return new DireccionarConfigDto(false, Array.Empty<DireccionarMapDto>()); }
        try
        {
            var s = JsonSerializer.Deserialize<DireccionarStored>(raw);
            return new DireccionarConfigDto(s?.Enabled ?? false,
                (IReadOnlyList<DireccionarMapDto>?)s?.Mappings ?? Array.Empty<DireccionarMapDto>());
        }
        catch { return new DireccionarConfigDto(false, Array.Empty<DireccionarMapDto>()); }
    }

    public async Task SetDireccionarAsync(bool enabled, IReadOnlyList<DireccionarMapDto> mappings, Guid? formDefinitionId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid) { return; }
        var clean = (mappings ?? Array.Empty<DireccionarMapDto>())
            .Where(m => !string.IsNullOrWhiteSpace(m.FormField) && !string.IsNullOrWhiteSpace(m.Target))
            .Select(m => new DireccionarMapDto(m.FormField.Trim(), m.Target.Trim()))
            .ToList();
        // Si el formulario pertenece a una SALIDA, su mapeo vive ahi (es lo que leen GetDireccionarByFormAsync, el
        // verbo y el prellenado). Antes se guardaba siempre en la clave legacy compartida y el modal del
        // FormDesigner "no guardaba": al reabrir volvia a leer la salida sin cambios.
        if (formDefinitionId is Guid formId)
        {
            var salidas = await LeerSalidasAsync(ct);
            if (salidas.Any(s => s.Form == formId))
            {
                var nuevas = salidas
                    .Select(s => s.Form == formId ? s with { DireEnabled = enabled, DireMaps = clean.ToList() } : s)
                    .ToList();
                await GuardarSalidasAsync(nuevas, ct);
                if (enabled && clean.Count > 0) { await EnsureDireccionarWiringAsync(formId, ct); }
                return;
            }
        }

        var json = JsonSerializer.Serialize(new DireccionarStored(enabled, clean));
        var row = await _db.TenantConfigurations.FirstOrDefaultAsync(c => c.ConfigKey == DireccionarKey, ct);
        if (row is null) { _db.TenantConfigurations.Add(new TenantConfiguration { TenantId = tid, ConfigKey = DireccionarKey, ConfigValue = json }); }
        else { row.ConfigValue = json; }
        await _db.SaveChangesAsync(ct);

        // Al habilitar con mapeos, asegurar el boton + la regla en el formulario elegido (idempotente).
        if (enabled && clean.Count > 0 && formDefinitionId is Guid fid)
        {
            await EnsureDireccionarWiringAsync(fid, ct);
        }
    }

    public async Task<Guid?> ResolveRenglonByTaskNumberAsync(string taskNumber, CancellationToken ct = default)
    {
        taskNumber = (taskNumber ?? string.Empty).Trim();
        if (taskNumber.Length == 0) { return null; }
        var map = await GetSolicitadasMapAsync(ct);
        foreach (var kv in map)
        {
            if (string.Equals(kv.Value, taskNumber, StringComparison.OrdinalIgnoreCase)) { return kv.Key; }
        }
        return null;
    }

    public async Task<Guid?> ResolveRenglonByReferenceAsync(string reference, CancellationToken ct = default)
    {
        reference = (reference ?? string.Empty).Trim();
        if (reference.Length == 0) { return null; }
        // 1) Form abierto DENTRO de la tarea: la referencia es el numero de tarea.
        var byTask = await ResolveRenglonByTaskNumberAsync(reference, ct);
        if (byTask is Guid g) { return g; }
        // 2) Form abierto en el PANEL del modulo: la referencia ES el id del renglon. Se valida que exista
        //    (y sea del tenant, via el filtro global) para no escribir sobre un id cualquiera.
        if (Guid.TryParse(reference, out var rid)
            && await _db.ConciliacionDianRenglones.AsNoTracking().AnyAsync(r => r.Id == rid, ct))
        {
            return rid;
        }
        return null;
    }

    public async Task<IReadOnlyList<FormFieldOptionDto>> ListFormFieldsAsync(Guid formDefinitionId, CancellationToken ct = default)
    {
        var def = await _forms.GetAsync(formDefinitionId, ct);
        if (def is null) { return Array.Empty<FormFieldOptionDto>(); }
        var skip = new HashSet<FormControlType>
        {
            FormControlType.Button, FormControlType.Heading, FormControlType.Literal, FormControlType.Html, FormControlType.Chart,
        };
        return def.Questions.Where(q => !skip.Contains(q.ControlType))
            .OrderBy(q => q.SortOrder)
            .Select(q => new FormFieldOptionDto(q.FieldCode, q.Label))
            .ToList();
    }

    public async Task<IReadOnlySet<string>> GetPlainTextFieldCodesAsync(Guid formDefinitionId, CancellationToken ct = default)
    {
        var def = await _forms.GetAsync(formDefinitionId, ct);
        if (def is null) { return new HashSet<string>(StringComparer.OrdinalIgnoreCase); }
        // Solo campos "crudos": texto/area/numero/fecha con origen de opciones (no lookups ni usuarios).
        var plain = new HashSet<FormControlType>
        {
            FormControlType.Text, FormControlType.TextArea, FormControlType.Number, FormControlType.Date,
        };
        return def.Questions
            .Where(q => q.SourceKind == FormSourceKind.Options && plain.Contains(q.ControlType))
            .Select(q => q.FieldCode)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);
    }

    public async Task<IReadOnlyDictionary<string, string>> GetFieldControlTypesAsync(Guid formDefinitionId, CancellationToken ct = default)
    {
        var def = await _forms.GetAsync(formDefinitionId, ct);
        if (def is null) { return new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase); }
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var q in def.Questions) { map[q.FieldCode] = q.ControlType.ToString(); }
        return map;
    }

    public async Task<IReadOnlyList<FormContainerOptionDto>> ListFormContainersAsync(Guid formDefinitionId, CancellationToken ct = default)
    {
        var def = await _forms.GetAsync(formDefinitionId, ct);
        if (def is null) { return Array.Empty<FormContainerOptionDto>(); }
        // Secciones de nivel superior (las que el usuario oculta). Nombre con fallback por tipo.
        return def.Containers
            .Where(c => c.ParentId is null)
            .OrderBy(c => c.SortOrder)
            .Select(c => new FormContainerOptionDto(c.Id, string.IsNullOrWhiteSpace(c.Name) ? $"Seccion ({c.ContainerType})" : c.Name))
            .ToList();
    }

    public async Task<IReadOnlyList<Guid>> GetHiddenContainerIdsForFormAsync(Guid formDefinitionId, CancellationToken ct = default)
    {
        var salidas = await ListSalidasAsync(ct);
        var match = salidas.FirstOrDefault(s => s.FormDefinitionId == formDefinitionId);
        return match?.HiddenContainerIds ?? Array.Empty<Guid>();
    }

    // Auto-cablea (idempotente) el boton "Direccionar compra" + la regla DIRECCIONAR_CONCILIADOR (Active) en el form.
    private async Task EnsureDireccionarWiringAsync(Guid formId, CancellationToken ct)
    {
        var def = await _forms.GetAsync(formId, ct);
        if (def is null) { return; }

        Guid questionId;
        var existing = def.Questions.FirstOrDefault(q => q.FieldCode == DireccionarButtonCode);
        if (existing is not null) { questionId = existing.Id; }
        else
        {
            var qReq = new SaveFormQuestionRequest(ContainerId: null, FieldCode: DireccionarButtonCode,
                Label: "Direccionar compra", ControlType: FormControlType.Button);
            var qRes = await _forms.AddQuestionAsync(formId, qReq, ct);
            if (!qRes.IsOk || qRes.Value is null) { return; }
            questionId = qRes.Value.Id;
        }

        // Ya enlazado al verbo -> listo.
        var links = await _rules.ListQuestionLinksAsync(questionId, ct);
        if (links.Any(l => string.Equals(l.VerbName, DireccionarVerb, StringComparison.OrdinalIgnoreCase))) { return; }

        // Documento de reglas (reutiliza por codigo si existe).
        var docs = await _rules.ListDocumentsAsync(false, ct);
        var doc = docs.FirstOrDefault(d => string.Equals(d.DocumentCode, DireccionarDocCode, StringComparison.OrdinalIgnoreCase));
        Guid docId;
        if (doc is not null) { docId = doc.Id; }
        else
        {
            var docRes = await _rules.CreateDocumentAsync(new SaveRuleDocumentRequest(
                DocumentCode: DireccionarDocCode, Name: "Direccionar compra (conciliador)",
                Category: "Conciliacion", Status: RuleStatus.Active), ct);
            if (!docRes.IsOk || docRes.Value is null) { return; }
            docId = docRes.Value.Id;
        }

        // Regla con el verbo. Status Active: si no, el boton no dispara (GetTriggerFieldCodesAsync solo carga Active).
        var ruleRes = await _rules.CreateRuleAsync(docId, new SaveRuleRequest(
            Name: "Direccionar compra", VerbName: DireccionarVerb, Status: RuleStatus.Active), ct);
        if (!ruleRes.IsOk || ruleRes.Value is null) { return; }

        await _rules.LinkToQuestionAsync(ruleRes.Value.Id, questionId, 0, ct);
    }

    // ================= Salidas al flujo de tareas (N conceptos+formularios, cada una con su Direccionar) =================
    private const string SalidasKey = "conciliacion-dian.salidas";
    private sealed record SalidaStored(Guid Id, string Nombre, Guid? Sub, Guid? Form, bool DireEnabled, List<DireccionarMapDto> DireMaps, List<Guid>? HiddenSecs = null);

    public async Task<IReadOnlyList<SalidaFlujoDto>> ListSalidasAsync(CancellationToken ct = default)
    {
        var stored = await LeerSalidasAsync(ct);
        if (stored.Count == 0)
        {
            // Migracion desde la config legacy (un solo concepto+formulario+direccionar) a UNA salida por defecto.
            var legacy = Parse(await LeerConfigRawAsync(ct));
            var dire = await GetDireccionarAsync(ct);
            if (legacy.Sub is not null || legacy.Form is not null || dire.Enabled)
            {
                stored.Add(new SalidaStored(Guid.CreateVersion7(), "Autorizacion de compra",
                    legacy.Sub, legacy.Form, dire.Enabled, dire.Mappings.ToList()));
                await GuardarSalidasAsync(stored, ct);   // persiste la migracion (idempotente)
            }
        }
        if (stored.Count == 0) { return Array.Empty<SalidaFlujoDto>(); }

        var subs = await _conceptos.ListTareasProcesoAsync(ct);
        var forms = await _forms.ListAsync(true, ct);
        return stored.Select(s =>
        {
            var sub = s.Sub is Guid sid ? subs.FirstOrDefault(x => x.SubcategoriaId == sid) : null;
            var form = s.Form is Guid fid ? forms.FirstOrDefault(x => x.Id == fid) : null;
            return new SalidaFlujoDto(s.Id, s.Nombre, s.Sub, sub?.Nombre, sub?.Categoria,
                s.Form, form?.Title, s.DireEnabled, s.DireMaps ?? new List<DireccionarMapDto>(),
                s.HiddenSecs ?? new List<Guid>());
        }).ToList();
    }

    public async Task SaveSalidasAsync(IReadOnlyList<SalidaFlujoDto> salidas, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid) { return; }
        var list = (salidas ?? Array.Empty<SalidaFlujoDto>()).Select((s, i) => new SalidaStored(
            s.Id == Guid.Empty ? Guid.CreateVersion7() : s.Id,
            string.IsNullOrWhiteSpace(s.Nombre) ? $"Salida {i + 1}" : s.Nombre.Trim(),
            s.SubcategoriaId, s.FormDefinitionId, s.DireccionarEnabled,
            (s.DireccionarMaps ?? Array.Empty<DireccionarMapDto>())
                .Where(m => !string.IsNullOrWhiteSpace(m.FormField) && !string.IsNullOrWhiteSpace(m.Target))
                .Select(m => new DireccionarMapDto(m.FormField.Trim(), m.Target.Trim())).ToList(),
            (s.HiddenContainerIds ?? Array.Empty<Guid>()).Distinct().ToList()))
            .ToList();

        await GuardarSalidasAsync(list, ct);

        // Por cada salida: asociar el formulario a su concepto (el form "cae" en la tarea via
        // ActividadSubcategoria.FormDefinitionId) y, si Direccionar esta activo con mapeos, cablear el boton+regla.
        foreach (var s in list)
        {
            if (s.Sub is Guid sid)
            {
                var sub = await _db.ActividadSubcategorias.FirstOrDefaultAsync(x => x.Id == sid, ct);
                if (sub is not null) { sub.FormDefinitionId = s.Form; }
            }
        }
        await _db.SaveChangesAsync(ct);

        foreach (var s in list)
        {
            if (s.DireEnabled && s.DireMaps.Count > 0 && s.Form is Guid fid)
            {
                await EnsureDireccionarWiringAsync(fid, ct);
            }
        }
    }

    public async Task<DireccionarConfigDto> GetDireccionarByFormAsync(Guid formDefinitionId, CancellationToken ct = default)
    {
        var stored = await LeerSalidasAsync(ct);
        var match = stored.FirstOrDefault(s => s.Form == formDefinitionId);
        if (match is not null)
        {
            return new DireccionarConfigDto(match.DireEnabled,
                (IReadOnlyList<DireccionarMapDto>)(match.DireMaps ?? new List<DireccionarMapDto>()));
        }
        // Sin salidas (o sin coincidencia): cae a la config legacy compartida.
        return await GetDireccionarAsync(ct);
    }

    private async Task<string?> LeerConfigRawAsync(CancellationToken ct)
        => await _db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == ConfigKey).Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);

    private async Task<List<SalidaStored>> LeerSalidasAsync(CancellationToken ct)
    {
        var raw = await _db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == SalidasKey).Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);
        if (string.IsNullOrWhiteSpace(raw)) { return new(); }
        try { return JsonSerializer.Deserialize<List<SalidaStored>>(raw) ?? new(); }
        catch { return new(); }
    }

    private async Task GuardarSalidasAsync(List<SalidaStored> list, CancellationToken ct)
    {
        if (_tenant.TenantId is not Guid tid) { return; }
        await PonerConfigAsync(tid, SalidasKey, JsonSerializer.Serialize(list), ct);
        await _db.SaveChangesAsync(ct);
    }

    // ================= Asistente de IA (agente elegido para apoyar el conciliador) =================
    private const string AsistenteKey = "conciliacion-dian.asistente-ia";

    public async Task<Guid?> GetAsistenteAgentIdAsync(CancellationToken ct = default)
    {
        var raw = await _db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == AsistenteKey).Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);
        return Guid.TryParse(raw, out var g) ? g : null;
    }

    public async Task SetAsistenteAgentIdAsync(Guid? agentId, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid) { return; }
        var row = await _db.TenantConfigurations.FirstOrDefaultAsync(c => c.ConfigKey == AsistenteKey, ct);
        if (agentId is not Guid aid)
        {
            if (row is not null) { _db.TenantConfigurations.Remove(row); await _db.SaveChangesAsync(ct); }
            return;
        }
        if (row is null) { _db.TenantConfigurations.Add(new TenantConfiguration { TenantId = tid, ConfigKey = AsistenteKey, ConfigValue = aid.ToString() }); }
        else { row.ConfigValue = aid.ToString(); }
        await _db.SaveChangesAsync(ct);
    }

    // Reglas del asistente por proveedor (proveedor + prompt). Solo configuracion; la IA se cablea despues.
    private const string AsistenteReglasKey = "conciliacion-dian.asistente-reglas";

    public async Task<IReadOnlyList<AsistenteProveedorReglaDto>> GetAsistenteReglasAsync(CancellationToken ct = default)
    {
        var raw = await _db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == AsistenteReglasKey).Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);
        if (string.IsNullOrWhiteSpace(raw)) { return Array.Empty<AsistenteProveedorReglaDto>(); }
        try { return JsonSerializer.Deserialize<List<AsistenteProveedorReglaDto>>(raw) ?? new(); }
        catch { return Array.Empty<AsistenteProveedorReglaDto>(); }
    }

    public async Task SaveAsistenteReglasAsync(IReadOnlyList<AsistenteProveedorReglaDto> reglas, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid) { return; }
        var clean = (reglas ?? Array.Empty<AsistenteProveedorReglaDto>())
            .Where(r => !string.IsNullOrWhiteSpace(r.Proveedor) || !string.IsNullOrWhiteSpace(r.Prompt))
            .Select(r => new AsistenteProveedorReglaDto(
                r.Id == Guid.Empty ? Guid.CreateVersion7() : r.Id,
                (r.Proveedor ?? string.Empty).Trim(), (r.Prompt ?? string.Empty).Trim(),
                r.AssignUserId, r.SalidaId,
                r.Extraer is { EsValida: true } x
                    ? x with { Instruccion = (x.Instruccion ?? string.Empty).Trim(), Prefijos = (x.Prefijos ?? string.Empty).Trim() }
                    : null))
            .ToList();
        var json = JsonSerializer.Serialize(clean);
        var row = await _db.TenantConfigurations.FirstOrDefaultAsync(c => c.ConfigKey == AsistenteReglasKey, ct);
        if (row is null) { _db.TenantConfigurations.Add(new TenantConfiguration { TenantId = tid, ConfigKey = AsistenteReglasKey, ConfigValue = json }); }
        else { row.ConfigValue = json; }
        await _db.SaveChangesAsync(ct);
    }

    // ================= Integracion con el sistema contable (API del core VB.NET) =================
    private const string IntegracionKey = "conciliacion-dian.integracion-contable";
    // URL local para pruebas (el handler sweb_cargar_documentos.ashx del core).
    public const string IntegracionUrlDefault = "http://localhost:47640/GestionMovil/Servicios/Soldarco/sweb_cargar_documentos.ashx";

    // Source: "column" -> Value = clave de columna de la parrilla ; "text" -> Value = literal.
    // Column se conserva por compatibilidad con el JSON viejo (solo clave de columna).
    private sealed record IntegracionMapStored(string? ApiField, string? Source, string? Value, string? Column);
    private sealed record IntegracionItemStored(Guid Id, string? Nombre, bool Enabled, string? ApiUrl, string? Concepto, string? Usuario,
        bool SendPdfProveedor, bool SendPdfDian, bool SendXmlProveedor, bool SendXmlDian, List<IntegracionMapStored>? Mappings);
    // Contenedor de la lista. Mantiene compatibilidad: si el JSON viejo era un objeto plano (una sola
    // integracion sin Items), Items queda null y GetIntegracionAsync devuelve lista vacia sin romper.
    private sealed record IntegracionStored(List<IntegracionItemStored>? Items);

    public async Task<IntegracionContableConfigDto> GetIntegracionAsync(CancellationToken ct = default)
    {
        var raw = await _db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == IntegracionKey).Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);
        if (string.IsNullOrWhiteSpace(raw)) { return new IntegracionContableConfigDto(Array.Empty<IntegracionContableItemDto>()); }
        try
        {
            var s = JsonSerializer.Deserialize<IntegracionStored>(raw);
            var items = (s?.Items ?? new List<IntegracionItemStored>()).Select(i => new IntegracionContableItemDto(
                i.Id == Guid.Empty ? Guid.CreateVersion7() : i.Id,
                string.IsNullOrWhiteSpace(i.Nombre) ? "Integracion" : i.Nombre!,
                i.Enabled,
                string.IsNullOrWhiteSpace(i.ApiUrl) ? IntegracionUrlDefault : i.ApiUrl!,
                i.Concepto ?? "",
                string.IsNullOrWhiteSpace(i.Usuario) ? "ECOREX" : i.Usuario!,
                i.SendPdfProveedor, i.SendPdfDian, i.SendXmlProveedor, i.SendXmlDian,
                (i.Mappings ?? new List<IntegracionMapStored>())
                    .Select(m => NormalizeMap(m))
                    .Where(m => m is not null).Select(m => m!).ToList()))
                .ToList();
            return new IntegracionContableConfigDto(items);
        }
        catch { return new IntegracionContableConfigDto(Array.Empty<IntegracionContableItemDto>()); }
    }

    public async Task SetIntegracionAsync(IntegracionContableConfigDto cfg, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid) { return; }
        var items = (cfg.Integraciones ?? Array.Empty<IntegracionContableItemDto>()).Select(i => new IntegracionItemStored(
            i.Id == Guid.Empty ? Guid.CreateVersion7() : i.Id,
            string.IsNullOrWhiteSpace(i.Nombre) ? "Integracion" : i.Nombre.Trim(),
            i.Enabled,
            string.IsNullOrWhiteSpace(i.ApiUrl) ? IntegracionUrlDefault : i.ApiUrl.Trim(),
            (i.Concepto ?? "").Trim(),
            string.IsNullOrWhiteSpace(i.Usuario) ? "ECOREX" : i.Usuario.Trim(),
            i.SendPdfProveedor, i.SendPdfDian, i.SendXmlProveedor, i.SendXmlDian,
            (i.Mappings ?? Array.Empty<IntegracionFieldMapDto>())
                .Where(m => !string.IsNullOrWhiteSpace(m.ApiField) && !string.IsNullOrWhiteSpace(m.Value))
                .Select(m => new IntegracionMapStored(m.ApiField.Trim(),
                    string.Equals(m.Source, "text", StringComparison.OrdinalIgnoreCase) ? "text" : "column",
                    m.Value.Trim(), null)).ToList())).ToList();
        var json = JsonSerializer.Serialize(new IntegracionStored(items));
        var row = await _db.TenantConfigurations.FirstOrDefaultAsync(c => c.ConfigKey == IntegracionKey, ct);
        if (row is null) { _db.TenantConfigurations.Add(new TenantConfiguration { TenantId = tid, ConfigKey = IntegracionKey, ConfigValue = json }); }
        else { row.ConfigValue = json; }
        await _db.SaveChangesAsync(ct);
    }

    // ---- Eventos de extraccion ----
    private const string ExtraccionKey = "conciliacion-dian.extraccion";
    private sealed record ExtraccionStored(List<Guid>? FlowIds);

    public async Task<IReadOnlyList<ExtraccionEventoDto>> GetExtraccionAsync(CancellationToken ct = default)
    {
        var raw = await _db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == ExtraccionKey).Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);
        if (string.IsNullOrWhiteSpace(raw)) { return Array.Empty<ExtraccionEventoDto>(); }
        List<Guid> ids;
        try { ids = JsonSerializer.Deserialize<ExtraccionStored>(raw)?.FlowIds ?? new List<Guid>(); }
        catch { return Array.Empty<ExtraccionEventoDto>(); }
        if (ids.Count == 0) { return Array.Empty<ExtraccionEventoDto>(); }
        // Nombres de los flujos que aun existen (el query filter global acota al tenant).
        var flows = await _db.ScrapeFlows.AsNoTracking()
            .Where(f => ids.Contains(f.Id)).Select(f => new { f.Id, f.Name }).ToListAsync(ct);
        var byId = flows.ToDictionary(f => f.Id, f => f.Name);
        var list = new List<ExtraccionEventoDto>();
        var orden = 0;
        foreach (var id in ids)
        {
            if (!byId.TryGetValue(id, out var name)) { continue; } // flujo borrado -> se omite
            list.Add(new ExtraccionEventoDto(id, name, orden++));
        }
        return list;
    }

    public async Task SetExtraccionAsync(IReadOnlyList<Guid> flowIdsEnOrden, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid) { return; }
        // Dedup conservando el orden; descarta Guid.Empty.
        var seen = new HashSet<Guid>();
        var ids = new List<Guid>();
        foreach (var id in flowIdsEnOrden ?? Array.Empty<Guid>())
        {
            if (id == Guid.Empty || !seen.Add(id)) { continue; }
            ids.Add(id);
        }
        var json = JsonSerializer.Serialize(new ExtraccionStored(ids));
        var row = await _db.TenantConfigurations.FirstOrDefaultAsync(c => c.ConfigKey == ExtraccionKey, ct);
        if (row is null) { _db.TenantConfigurations.Add(new TenantConfiguration { TenantId = tid, ConfigKey = ExtraccionKey, ConfigValue = json }); }
        else { row.ConfigValue = json; }
        await _db.SaveChangesAsync(ct);
    }

    private const string FiltrosRapidosKey = "conciliacion-dian.filtros-rapidos";

    public async Task<IReadOnlyList<string>?> GetFiltrosRapidosDefaultAsync(CancellationToken ct = default)
    {
        var raw = await _db.TenantConfigurations.AsNoTracking()
            .Where(c => c.ConfigKey == FiltrosRapidosKey).Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);
        if (string.IsNullOrWhiteSpace(raw)) { return null; }
        try
        {
            var keys = JsonSerializer.Deserialize<List<string>>(raw);
            return keys is { Count: > 0 } ? keys : null;
        }
        catch { return null; }
    }

    public async Task SetFiltrosRapidosDefaultAsync(IReadOnlyList<string> keys, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tid) { return; }
        var clean = (keys ?? Array.Empty<string>())
            .Where(k => !string.IsNullOrWhiteSpace(k)).Select(k => k.Trim()).Distinct().ToList();
        var row = await _db.TenantConfigurations.FirstOrDefaultAsync(c => c.ConfigKey == FiltrosRapidosKey, ct);
        if (clean.Count == 0)
        {
            if (row is not null) { _db.TenantConfigurations.Remove(row); await _db.SaveChangesAsync(ct); }
            return;
        }
        var json = JsonSerializer.Serialize(clean);
        if (row is null) { _db.TenantConfigurations.Add(new TenantConfiguration { TenantId = tid, ConfigKey = FiltrosRapidosKey, ConfigValue = json }); }
        else { row.ConfigValue = json; }
        await _db.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<ExtraccionFlujoOptDto>> ListFlujosExtraccionAsync(CancellationToken ct = default)
    {
        return await _db.ScrapeFlows.AsNoTracking()
            .OrderBy(f => f.Name)
            .Select(f => new ExtraccionFlujoOptDto(f.Id, f.Name, f.Codigo))
            .ToListAsync(ct);
    }

    // Normaliza un mapeo almacenado al DTO. Acepta el formato nuevo (Source/Value) y el viejo (Column).
    private static IntegracionFieldMapDto? NormalizeMap(IntegracionMapStored m)
    {
        if (string.IsNullOrWhiteSpace(m.ApiField)) { return null; }
        var source = string.Equals(m.Source, "text", StringComparison.OrdinalIgnoreCase) ? "text" : "column";
        var value = !string.IsNullOrWhiteSpace(m.Value) ? m.Value!
                  : (source == "column" ? m.Column : null);   // compat: Column solo aplica a columna
        if (string.IsNullOrWhiteSpace(value)) { return null; }
        return new IntegracionFieldMapDto(m.ApiField!.Trim(), source, value!.Trim());
    }
}
