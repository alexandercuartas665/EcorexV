using Ecorex.Domain.Enums;

namespace Ecorex.Application.Requerimientos;

/// <summary>Opcion generica para los selectores de la config (subcategorias, formularios...).</summary>
/// <param name="Clave">Valor a guardar cuando la opcion NO se identifica por Guid (p. ej. la Familia, que se guarda
/// por nombre). Null = usar <paramref name="Id"/>.</param>
public sealed record RequerimientoOpcionDto(Guid Id, string Nombre, string? Clave = null);

/// <summary>Un origen de requerimientos configurado (con nombres resueltos para mostrar).</summary>
public sealed record RequerimientoOrigenDto(
    Guid Id,
    string Nombre,
    string Area,
    RequerimientoFuenteTipo TipoFuente,
    Guid? FuenteRefId,
    string? FuenteNombre,
    Guid? SubcategoriaCompraId,
    string? SubcategoriaNombre,
    Guid? SubcategoriaCotizacionId,
    string? SubcategoriaCotizacionNombre,
    bool Activo);

/// <summary>Alta/edicion de un origen. Id null = alta.</summary>
public sealed record SaveRequerimientoOrigenRequest(
    Guid? Id,
    string Nombre,
    string Area,
    RequerimientoFuenteTipo TipoFuente,
    Guid? FuenteRefId,
    Guid? SubcategoriaCompraId,
    Guid? SubcategoriaCotizacionId,
    bool Activo);

/// <summary>Una condicion de una regla: dimension + valor (Guid del catalogo de inventario como texto).
/// Las condiciones de una regla se combinan con AND (la regla aplica si el item cumple TODAS).</summary>
public sealed record ReglaCondicion(RequerimientoDimension Dimension, string Valor);

/// <summary>Condicion de una regla con el nombre del valor ya resuelto (para mostrar).</summary>
public sealed record ReglaCondicionResueltaDto(RequerimientoDimension Dimension, string Valor, string? ValorNombre);

/// <summary>Una fila de la matriz de proveedores (con nombres resueltos para mostrar). Una regla puede
/// COMBINAR varias dimensiones (<see cref="Condiciones"/>, AND); Dimension/ValorDimension/ValorNombre son la
/// primera condicion (compatibilidad). <see cref="VigenciaDias"/> = dias que sostiene una cotizacion por esta
/// regla (gana sobre el default del proveedor); null = usar el del proveedor.</summary>
public sealed record RequerimientoReglaDto(
    Guid Id,
    RequerimientoDimension Dimension,
    string ValorDimension,
    string? ValorNombre,
    Guid ProveedorId,
    string? ProveedorNombre,
    int Prioridad,
    bool Aprendida,
    bool Activo,
    IReadOnlyList<ReglaCondicionResueltaDto> Condiciones,
    int? VigenciaDias,
    // Proceso de cotizacion (flujo/subcategoria) de ESTE proveedor dentro de la regla. Null = usa la
    // precedencia del modulo (producto > proveedor global > origen > default). Una misma regla (mismo juego
    // de condiciones) puede tener VARIOS proveedores, cada uno su proceso: una fila por proveedor.
    Guid? SubcategoriaCotizacionId = null,
    string? SubcategoriaNombre = null,
    // Proceso de COMPRA (flujo/subcategoria que corre al Ejecutar la compra) de ESTE proveedor en la regla.
    // Null = usa la precedencia del modulo (matriz > origen > default de compra). Espejo del de cotizacion.
    Guid? SubcategoriaCompraId = null,
    string? SubcategoriaCompraNombre = null);

/// <summary>Alta/edicion de una regla de la matriz. Id null = alta. <see cref="Condiciones"/> debe traer al
/// menos una (AND entre todas). <see cref="VigenciaDias"/> null = hereda del proveedor.
/// <see cref="SubcategoriaCotizacionId"/> = proceso de cotizacion de ESTE proveedor en la regla (null = default).</summary>
public sealed record SaveReglaRequest(
    Guid? Id,
    IReadOnlyList<ReglaCondicion> Condiciones,
    Guid ProveedorId,
    int Prioridad,
    bool Activo,
    int? VigenciaDias,
    Guid? SubcategoriaCotizacionId = null,
    // Proceso de COMPRA de ESTE proveedor en la regla (null = default). Espejo de SubcategoriaCotizacionId.
    Guid? SubcategoriaCompraId = null);

/// <summary>Dias de vigencia de cotizacion por proveedor (default del proveedor; una regla puede sobreescribirlo).</summary>
public sealed record ProveedorVigenciaDto(Guid ProveedorId, int? VigenciaDias);

/// <summary>Mapeo del FORMULARIO de cotizacion (RFQ) para inyectar las lineas al proveedor (Ola B). El flujo de la
/// subcategoria de cotizacion presenta este formulario; su campo GRILLA (<see cref="GridFieldCode"/>) recibe una
/// fila por linea, con la CLAVE tecnica por fila en <see cref="ColClave"/> (columna OCULTA) para empatar la
/// respuesta en la Ola C. <see cref="ColDescripcion"/>/<see cref="ColCantidad"/>/<see cref="ColUnidad"/>/
/// <see cref="ColFecha"/> reciben el snapshot de la linea (lo que se cotiza). Todo opcional: sin definicion o sin
/// grilla no se inyecta nada (la RFQ se crea igual). Config por tenant en TenantConfiguration (sin migracion).
/// Las columnas de RESPUESTA (<see cref="ColPrecio"/>/<see cref="ColVigencia"/>/<see cref="ColLeadTime"/>/
/// <see cref="ColMarca"/>/<see cref="ColNota"/>) las llena el proveedor y la Ola C las empata por clave para
/// escribir la linea del RFQ y volcar la oferta al comparador (<see cref="ColPrecio"/> es la unica imprescindible).
/// <see cref="ColumnaRespondidaId"/>: columna del tablero a la que pasa la tarjeta cuando el proveedor responde por el
/// portal (null = la tarjeta no se mueve sola).</summary>
public sealed record RfqFormMapDto(
    Guid? FormDefinitionId, string? GridFieldCode,
    string? ColClave, string? ColDescripcion, string? ColCantidad, string? ColUnidad, string? ColFecha,
    string? ColPrecio = null, string? ColVigencia = null, string? ColLeadTime = null,
    string? ColMarca = null, string? ColNota = null, Guid? ColumnaRespondidaId = null);

/// <summary>Mapeo de los formularios de la ORDEN DE COMPRA (OC) y de la RECEPCION de mercancia. Al emitir la OC
/// (Gestionar compra) el sistema SIEMBRA, anclados a la tarea de cada proveedor (Reference = numero de tarea):
/// (1) el formulario de la OC: encabezado (numero OC-0001, fecha, proveedor, NIT, totales) + una fila por linea en
/// la grilla (clave oculta, descripcion, cantidad, unidad, precio, IVA %, descuento, flete, total, fecha entrega).
/// De esa respuesta sale el PDF que el PASO del flujo adjunta al WhatsApp y al correo del proveedor.
/// (2) el borrador de la recepcion: una fila por linea con lo PEDIDO (clave, descripcion, cantidad pedida, unidad);
/// almacen llena lo RECIBIDO, la novedad y la observacion. Todo opcional: sin formulario no se siembra nada (la OC
/// se emite igual). Config por tenant en TenantConfiguration (sin migracion), clave "requerimientos.oc".</summary>
public sealed record OcFormMapDto(
    Guid? FormDefinitionId = null, string? GridFieldCode = null,
    string? ColClave = null, string? ColDescripcion = null, string? ColCantidad = null, string? ColUnidad = null,
    string? ColPrecio = null, string? ColIva = null, string? ColDescuento = null, string? ColFlete = null,
    string? ColTotal = null, string? ColFechaEntrega = null,
    string? CampoNumero = null, string? CampoFecha = null, string? CampoProveedor = null, string? CampoNit = null,
    string? CampoContacto = null, string? CampoSubtotal = null, string? CampoDescuento = null, string? CampoIva = null,
    string? CampoFletes = null, string? CampoTotal = null,
    Guid? RecepcionFormId = null, string? RecepcionGrid = null,
    string? RecColClave = null, string? RecColDescripcion = null, string? RecColPedida = null, string? RecColUnidad = null,
    string? RecColRecibida = null, string? RecColNovedad = null, string? RecColObservacion = null,
    string? RecCampoNumero = null, string? RecCampoProveedor = null,
    string? Prefijo = null, Guid? PlantillaId = null);

/// <summary>Campo simple (no grilla) de un formulario, para mapear el encabezado de la OC.</summary>
public sealed record FormFieldOptionDto(string FieldCode, string Label, string ControlType);

/// <summary>Una columna de una grilla (GridDetail), para los selectores del mapeo RFQ. <see cref="Hidden"/> marca
/// las columnas ocultas (candidatas naturales para la clave tecnica).</summary>
public sealed record RfqGridColDto(string Id, string Label, bool Hidden);

/// <summary>Un campo GRILLA (GridDetail) de un formulario con sus columnas, para elegir cual recibe las lineas.</summary>
public sealed record RfqGridFieldDto(string FieldCode, string Label, IReadOnlyList<RfqGridColDto> Columns);

/// <summary>
/// Configuracion del modulo de Requerimientos (Capa 10): ORIGENES (Ola 1) + MATRIZ de proveedores (Ola 4).
/// Tenant-scoped por el filtro global.
/// </summary>
/// <summary>Una calificacion que el comprador le da a un proveedor tras una compra (punto #3): puntualidad y
/// calidad en escala 1-5, con nota opcional. Se captura desde la tarjeta del comparador.</summary>
public sealed record ProveedorRatingInput(Guid ProveedorId, int Puntualidad, int Calidad, string? Nota);

/// <summary>Flete de una oferta (punto #4, landed cost): monto y si es por unidad (se multiplica por la
/// cantidad) o fijo por orden. Se guarda aparte de la oferta (sin migracion), por id de cotizacion.</summary>
public sealed record FleteSpec(decimal Monto, bool PorUnidad);

/// <summary>Scorecard agregado de confiabilidad de un proveedor: promedios de puntualidad/calidad, el general
/// y cuantas calificaciones lo respaldan. Se arma sobre las calificaciones guardadas (sin migracion, en
/// TenantConfiguration). General &lt;= 2 marca "problemas".</summary>
public sealed record ProveedorScoreDto(
    Guid ProveedorId, int Calificaciones, decimal Puntualidad, decimal Calidad, decimal General,
    string? UltimaNota, DateTimeOffset? UltimaFecha);

public interface IRequerimientoConfigService
{
    Task<IReadOnlyList<RequerimientoOrigenDto>> ListOrigenesAsync(CancellationToken ct = default);
    Task<RequerimientoOrigenDto?> SaveOrigenAsync(SaveRequerimientoOrigenRequest req, CancellationToken ct = default);
    Task<bool> DeleteOrigenAsync(Guid id, CancellationToken ct = default);

    /// <summary>Modo de trabajo del modulo (Consolidado/Dividido). Config por tenant, se guarda en
    /// TenantConfiguration (clave/valor). Default Consolidado si no hay nada guardado.</summary>
    Task<RequerimientoModo> GetModoAsync(CancellationToken ct = default);
    /// <summary>Guarda el modo de trabajo del modulo para el tenant.</summary>
    Task SetModoAsync(RequerimientoModo modo, CancellationToken ct = default);

    /// <summary>Agente (del modulo de agentes) que evalua las cotizaciones del comparador de compras. Se
    /// guarda en TenantConfiguration. Null si no hay uno elegido.</summary>
    Task<Guid?> GetAgenteCotizacionesAsync(CancellationToken ct = default);
    /// <summary>Elige el agente evaluador de cotizaciones (null para quitarlo).</summary>
    Task SetAgenteCotizacionesAsync(Guid? agentId, CancellationToken ct = default);
    /// <summary>Agentes ACTIVOS del modulo de agentes para el selector de la config.</summary>
    Task<IReadOnlyList<RequerimientoOpcionDto>> ListAgentesAsync(CancellationToken ct = default);

    /// <summary>Catalogo de unidades de medida del modulo (p.ej. Unidad, Caja, Kilogramo). Config por tenant
    /// en TenantConfiguration. Si el tenant no ha guardado ninguna, devuelve las comunes por defecto
    /// (<see cref="RequerimientoUnidades.Comunes"/>).</summary>
    Task<IReadOnlyList<string>> GetUnidadesAsync(CancellationToken ct = default);
    /// <summary>Guarda el catalogo de unidades de medida del tenant (se normaliza: recorta, descarta vacias y
    /// deduplica conservando el orden). Lista vacia = vuelve a las unidades comunes por defecto.</summary>
    Task SetUnidadesAsync(IEnumerable<string> unidades, CancellationToken ct = default);

    /// <summary>Subcategorias (conceptos 000270) para elegir el proceso de compra del origen.</summary>
    Task<IReadOnlyList<RequerimientoOpcionDto>> ListSubcategoriasAsync(CancellationToken ct = default);
    /// <summary>Formularios publicados/activos para elegir la fuente (TipoFuente=Formulario).</summary>
    Task<IReadOnlyList<RequerimientoOpcionDto>> ListFormulariosAsync(CancellationToken ct = default);

    // ---- Ola 4: matriz de proveedores por dimension del item ----
    Task<IReadOnlyList<RequerimientoReglaDto>> ListReglasAsync(CancellationToken ct = default);
    Task<RequerimientoReglaDto?> SaveReglaAsync(SaveReglaRequest req, CancellationToken ct = default);
    Task<bool> DeleteReglaAsync(Guid id, CancellationToken ct = default);
    /// <summary>Proveedores del Directorio General (Tercero) para el selector.</summary>
    Task<IReadOnlyList<RequerimientoOpcionDto>> ListProveedoresAsync(CancellationToken ct = default);
    /// <summary>Valores posibles de una dimension (catalogo de inventario: tipo/grupo/subgrupo/marca/item).</summary>
    Task<IReadOnlyList<RequerimientoOpcionDto>> ListValoresDimensionAsync(RequerimientoDimension dimension, CancellationToken ct = default);

    /// <summary>Tablas de Contenedor de datos de donde sale la jerarquia Familia > Grupo > Subgrupo (columnas por
    /// nombre). Config por tenant en TenantConfiguration; vacia = sin catalogo (solo valores ya usados).</summary>
    Task<IReadOnlyList<Guid>> GetJerarquiaContenedoresAsync(CancellationToken ct = default);
    /// <summary>Guarda las tablas de la jerarquia.</summary>
    Task SetJerarquiaContenedoresAsync(IEnumerable<Guid> containerIds, CancellationToken ct = default);
    /// <summary>Tablas de Contenedor elegibles como catalogo de la jerarquia (las que tienen columna Familia).</summary>
    Task<IReadOnlyList<RequerimientoOpcionDto>> ListContenedoresJerarquiaAsync(CancellationToken ct = default);
    /// <summary>Nodos de la jerarquia (de las tablas configuradas + combinaciones ya usadas en reglas), para la
    /// cascada del editor de reglas: cada nivel se filtra por el anterior.</summary>
    Task<IReadOnlyList<RequerimientoJerarquiaNodo>> ListJerarquiaAsync(CancellationToken ct = default);

    /// <summary>Dias de vigencia de cotizacion por proveedor (default del proveedor). Mapa proveedorId -> dias.
    /// Config por tenant en TenantConfiguration (sin migracion). Solo incluye proveedores con valor definido.</summary>
    Task<IReadOnlyDictionary<Guid, int>> GetProveedorVigenciaMapAsync(CancellationToken ct = default);
    /// <summary>Fija (o limpia, con null) los dias de vigencia default de un proveedor.</summary>
    Task SetProveedorVigenciaAsync(Guid proveedorId, int? dias, CancellationToken ct = default);

    // ---- Punto #3: scorecard de confiabilidad del proveedor (calificacion manual, sin migracion) ----
    /// <summary>Scorecards de confiabilidad por proveedor (promedios de puntualidad/calidad y conteo). Solo
    /// incluye proveedores con al menos una calificacion. Config por tenant en TenantConfiguration.</summary>
    Task<IReadOnlyDictionary<Guid, ProveedorScoreDto>> GetProveedorScoresAsync(CancellationToken ct = default);
    /// <summary>Registra una calificacion (puntualidad/calidad 1-5 + nota) de un proveedor y devuelve su score
    /// actualizado. La captura la hace el comprador desde la tarjeta del comparador.</summary>
    Task<ProveedorScoreDto> RateProveedorAsync(ProveedorRatingInput input, CancellationToken ct = default);

    // ---- Punto #4: flete por oferta (landed cost), guardado aparte de la oferta (sin migracion) ----
    /// <summary>Fletes por id de cotizacion. Solo incluye ofertas con flete definido (monto &gt; 0).</summary>
    Task<IReadOnlyDictionary<Guid, FleteSpec>> GetCotizacionFletesAsync(CancellationToken ct = default);
    /// <summary>Fija (monto &gt; 0) o limpia (monto &lt;= 0) el flete de una cotizacion.</summary>
    Task SetCotizacionFleteAsync(Guid cotizacionId, decimal monto, bool porUnidad, CancellationToken ct = default);

    // ---- Ola D: precedencia del PROCESO de cotizacion (subcategoria/flujo que corre la RFQ) ----
    // Cadena de resolucion al "Cotizar por proveedor": producto (en planificacion) > matriz del proveedor >
    // origen de la linea (comportamiento previo) > default del modulo. Las tres capas nuevas viven en
    // TenantConfiguration (sin migracion).

    /// <summary>Proceso de cotizacion por DEFECTO del modulo (ultimo recurso de la cadena). Null si no se fijo.</summary>
    Task<Guid?> GetCotizacionDefaultAsync(CancellationToken ct = default);
    /// <summary>Fija (o limpia, con null) el proceso de cotizacion por defecto del modulo.</summary>
    Task SetCotizacionDefaultAsync(Guid? subcategoriaId, CancellationToken ct = default);

    /// <summary>Proceso de COMPRA por DEFECTO del modulo (ultimo recurso al Ejecutar la compra). La cadena del
    /// planificador es: matriz del proveedor (regla) > origen de la necesidad > este default. Null si no se fijo.</summary>
    Task<Guid?> GetCompraDefaultAsync(CancellationToken ct = default);
    /// <summary>Fija (o limpia, con null) el proceso de compra por defecto del modulo.</summary>
    Task SetCompraDefaultAsync(Guid? subcategoriaId, CancellationToken ct = default);

    /// <summary>Dependencia (cargo/area del organigrama) de COMPRAS: su RESPONSABLE puede emitir la orden de compra
    /// ("Gestionar compra") y liberar lineas aunque no sea Owner/Admin. Null si no se fijo.</summary>
    Task<Guid?> GetDependenciaComprasAsync(CancellationToken ct = default);
    /// <summary>Fija (o limpia, con null) la dependencia de compras.</summary>
    Task SetDependenciaComprasAsync(Guid? orgUnitId, CancellationToken ct = default);
    /// <summary>Dependencias activas del organigrama del tenant, para el selector de configuracion.</summary>
    Task<IReadOnlyList<RequerimientoOpcionDto>> ListDependenciasAsync(CancellationToken ct = default);
    /// <summary>True si el usuario (PlatformUserId del claim) es RESPONSABLE de la dependencia de compras
    /// configurada (miembro con IsResponsible o responsable de la unidad). False si no hay dependencia fijada.</summary>
    Task<bool> EsResponsableComprasAsync(Guid platformUserId, CancellationToken ct = default);

    /// <summary>Proceso de cotizacion fijado por PROVEEDOR (capa "matriz"). Mapa proveedorId -> subcategoria.
    /// Solo incluye proveedores con valor definido.</summary>
    Task<IReadOnlyDictionary<Guid, Guid>> GetProveedorProcesoMapAsync(CancellationToken ct = default);
    /// <summary>Fija (o limpia, con null) el proceso de cotizacion de un proveedor.</summary>
    Task SetProveedorProcesoAsync(Guid proveedorId, Guid? subcategoriaId, CancellationToken ct = default);

    /// <summary>Proceso de cotizacion fijado por PRODUCTO (capa mas especifica, "producto en planificacion").
    /// Mapa claveProducto -> subcategoria. La clave es la misma del comparador (<see cref="RequerimientoClave"/>).</summary>
    Task<IReadOnlyDictionary<string, Guid>> GetProductoProcesoMapAsync(CancellationToken ct = default);
    /// <summary>Lee el proceso de cotizacion fijado para un producto (por su item/descripcion). Null si no hay.</summary>
    Task<Guid?> GetProductoProcesoAsync(Guid? itemId, string? descripcion, CancellationToken ct = default);
    /// <summary>Fija (o limpia, con null) el proceso de cotizacion de un producto (por su item/descripcion).</summary>
    Task SetProductoProcesoAsync(Guid? itemId, string? descripcion, Guid? subcategoriaId, CancellationToken ct = default);

    // ---- Ola B: formulario de cotizacion (RFQ) ----

    /// <summary>Mapeo del formulario de cotizacion (RFQ) del tenant (Ola B). Nunca null: todo vacio si no se ha
    /// configurado. Config por tenant en TenantConfiguration (sin migracion).</summary>
    Task<RfqFormMapDto> GetRfqFormMapAsync(CancellationToken ct = default);
    /// <summary>Guarda el mapeo del formulario de cotizacion (RFQ) del tenant.</summary>
    Task SetRfqFormMapAsync(RfqFormMapDto map, CancellationToken ct = default);

    /// <summary>Columnas que NO son de cierre de los tableros de actividades vivos ("Tablero / Columna"), para elegir
    /// a donde pasa la tarjeta de la cotizacion cuando el proveedor responde.</summary>
    Task<IReadOnlyList<RequerimientoOpcionDto>> ListColumnasTableroAsync(CancellationToken ct = default);
    /// <summary>Campos GRILLA (GridDetail) de un formulario con sus columnas, para configurar el mapeo RFQ.
    /// Vacio si el formulario no existe o no tiene grillas.</summary>
    Task<IReadOnlyList<RfqGridFieldDto>> ListGridFieldsAsync(Guid definitionId, CancellationToken ct = default);

    // ---- Orden de compra + recepcion ----

    /// <summary>Mapeo de los formularios de la Orden de compra y de la recepcion (nunca null).</summary>
    Task<OcFormMapDto> GetOcFormMapAsync(CancellationToken ct = default);
    /// <summary>Guarda el mapeo de los formularios de la Orden de compra y de la recepcion.</summary>
    Task SetOcFormMapAsync(OcFormMapDto map, CancellationToken ct = default);
    /// <summary>Campos simples (no grilla) de un formulario, para mapear el encabezado de la OC.</summary>
    Task<IReadOnlyList<FormFieldOptionDto>> ListSimpleFieldsAsync(Guid definitionId, CancellationToken ct = default);
    /// <summary>Plantillas de impresion del tenant (para el PDF de la Orden de compra).</summary>
    Task<IReadOnlyList<RequerimientoOpcionDto>> ListPlantillasImpresionAsync(CancellationToken ct = default);
}
