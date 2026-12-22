using Ecorex.Domain.Enums;

namespace Ecorex.Application.Automatizaciones.ConciliacionDian;

/// <summary>
/// Servicio del modulo "Conciliacion DIAN Compras" (Automatizaciones). Migra el nucleo real del molde legacy
/// soldarco_conciliacion_provdian. Fase 1: la logica de Importar/Cruzar corre sobre fuentes DUMMY internas;
/// en Fase 2 esas fuentes se cambian por consultas a la conexion externa (ADR-0084). Aislamiento por el filtro
/// global de tenant (nunca se filtra a mano por TenantId).
/// </summary>
public interface IConciliacionDianService
{
    // ---- Documentos CCD (encabezado mensual) ----
    Task<IReadOnlyList<ConciliacionDianDocumentoDto>> ListDocumentosAsync(CancellationToken ct = default);
    Task<ConciliacionDianDocumentoDto?> GetDocumentoAsync(Guid documentoId, CancellationToken ct = default);
    /// <summary>Crea el CCD del periodo (unico por tenant+anio+mes). Devuelve (doc, error).</summary>
    Task<(ConciliacionDianDocumentoDto? Doc, string? Error)> CrearDocumentoAsync(int anio, int mes, CancellationToken ct = default);

    // ---- Renglones ----
    Task<IReadOnlyList<ConciliacionDianRenglonDto>> ListRenglonesAsync(
        Guid documentoId, EstadoConciliacionDian estado, ConciliacionDianFiltro filtro, CancellationToken ct = default);
    /// <summary>Conteo por estado (para los badges de las 4 pestanas), respetando el filtro.</summary>
    Task<IReadOnlyDictionary<EstadoConciliacionDian, int>> ContarPorEstadoAsync(
        Guid documentoId, ConciliacionDianFiltro filtro, CancellationToken ct = default);

    /// <summary>
    /// Facturas de compra DIAN PENDIENTES DE AUTORIZAR del tenant (sin importar el documento CCD): estado
    /// CONCILIAR y SIN orden de compra valida (vacia, o que no empieza por OC ni OMP). Ordenadas por fecha de
    /// emision desc. Es la lista del modulo "Autorizacion facturas compras DIAN" (solo lectura / visor).
    /// </summary>
    Task<IReadOnlyList<ConciliacionDianRenglonDto>> ListPorAutorizarAsync(ConciliacionDianFiltro filtro, CancellationToken ct = default);

    /// <summary>Renglones por Id (sin importar su estado), respetando el filtro de proveedor y fechas. Lo usa la
    /// pestana "Aprobados" del modulo de autorizacion: la factura ya autorizada pudo cambiar de estado u OC.</summary>
    Task<IReadOnlyList<ConciliacionDianRenglonDto>> ListRenglonesPorIdsAsync(IReadOnlyCollection<Guid> ids, ConciliacionDianFiltro filtro, CancellationToken ct = default);

    // ---- Acciones ----
    /// <summary>Importa del bot DIAN (dummy en Fase 1) las facturas del periodo que falten (idempotente por CUFE).
    /// Devuelve cuantas se insertaron.</summary>
    Task<int> ImportarDesdeBotAsync(Guid documentoId, CancellationToken ct = default);
    /// <summary>CUFE de las facturas que el bot DIAN YA proceso (fuente Bot) con fecha del documento entre
    /// <paramref name="desdeUtc"/> y <paramref name="hastaUtc"/>. El dron los recibe para saltarse lo que ya
    /// esta cargado y bajar solo lo nuevo.</summary>
    Task<IReadOnlyList<string>> CufesDelBotAsync(DateTimeOffset desdeUtc, DateTimeOffset hastaUtc, CancellationToken ct = default);
    /// <summary>Valor de la variable CUFES_CONOCIDOS para una corrida del dron que busca
    /// <paramref name="diasDesde"/>..<paramref name="diasDesde"/>+<paramref name="diasAtras"/> dias atras: prefijos
    /// de 12 hex (minusculas, sin repetir, separados por coma) de los CUFE que la fuente Bot ya proceso en ese
    /// rango con una semana de holgura a cada lado (la DIAN filtra por su propia fecha). Lo usan el boton
    /// "Importar del bot" y la secuencia de tramos programada (ADR-0169/0171), para que hagan lo mismo.</summary>
    Task<string> CufesConocidosAsync(int diasDesde, int diasAtras, CancellationToken ct = default);
    /// <summary>Cruza los renglones contra el ERP (dummy): llena NumFacturaSoldarco, marca Inconsistencia!, auto-aprueba
    /// y recalcula PlataformaProveedor desde NEWTON (dummy).</summary>
    Task<ConciliacionCruceResult> CruzarAsync(Guid documentoId, CancellationToken ct = default);
    Task UpdateOrdenCompraAsync(Guid renglonId, string ordenCompra, CancellationToken ct = default);
    /// <summary>Fija el N° de factura SISTEMA (numsol) a mano / desde una fuente de datos configurada en la columna.</summary>
    Task UpdateNumFacturaSoldarcoAsync(Guid renglonId, string numFactura, CancellationToken ct = default);
    /// <summary>true si <paramref name="value"/> ya esta usado en OTRO renglon del documento en la columna dada
    /// (oc/numsol). Para la regla "no reusar" configurable por columna.</summary>
    Task<bool> IsColumnValueUsedAsync(Guid documentoId, string column, Guid excludeRenglonId, string value, CancellationToken ct = default);
    /// <summary>Fija (o limpia con null/"") el color del marcador PERSISTENTE de la fila. Solo visual; valida
    /// contra una whitelist de colores (cualquier otro valor limpia el marcador).</summary>
    Task SetMarkerColorAsync(Guid renglonId, string? color, CancellationToken ct = default);
    /// <summary>Fija (o limpia con null/"") la observacion PERSISTENTE de la fila (nota libre; se muestra como
    /// tooltip de la fila). Solo visual; no afecta el cruce ni los eventos. Tope de 500 caracteres.</summary>
    Task SetMarkerNoteAsync(Guid renglonId, string? note, CancellationToken ct = default);
    /// <summary>Asigna (o limpia con null) el usuario (TenantUser) responsable del renglon. Primer paso para
    /// gestionar tareas desde cada linea; no afecta el cruce ni los eventos.</summary>
    Task SetAssigneeAsync(Guid renglonId, Guid? tenantUserId, CancellationToken ct = default);
    Task ToggleAprobadaAsync(Guid renglonId, bool aprobada, CancellationToken ct = default);
    Task SetSeleccionAsync(IReadOnlyList<Guid> renglonIds, bool seleccionado, CancellationToken ct = default);
    /// <summary>Radica los eventos RADIAN 030/032/033 (ACUSE / RECIBO_DE_PRESTACION / ACEPTACION_EXPRESA) en NEWTON
    /// para los renglones aprobados con plataforma, por su EventId (de la fuente NEWTON, por CUFE). Solo envia los
    /// que falten; marca el flag SOLO si el POST a NEWTON devolvio OK. Si <paramref name="simular"/> es true es un
    /// DRY-RUN: NO llama a la API, no radica ni marca nada (solo cuenta que se enviaria). El envio real es un acto
    /// LEGAL IRREVERSIBLE ante la DIAN. Si renglonIds viene vacio, toma los seleccionados del documento.</summary>
    Task<ConciliacionRadicacionResult> RadicarEventosAsync(Guid documentoId, IReadOnlyList<Guid> renglonIds, bool simular, CancellationToken ct = default);

    /// <summary>Siembra datos DUMMY (fuentes bot/newton/erp + un CCD del mes actual) para el tenant activo, para
    /// poder validar el modulo en Fase 1. Idempotente. Devuelve un resumen legible.</summary>
    Task<string> SeedDummyAsync(CancellationToken ct = default);
}
