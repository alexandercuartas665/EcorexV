namespace Ecorex.Application.Requerimientos;

// =====================================================================================================
// PORTAL DE COTIZACION DEL PROVEEDOR (/cotizar/{token}). El flujo de cotizacion (proceso de la RFQ) le envia al
// proveedor un mensaje con el enlace {rfq.enlace}; ahi cotiza con un asistente paso a paso (o en modo tabla):
// disponibilidad (completo / parcial con cantidad / no lo maneja), precio, IVA, fecha de entrega, entrega en
// planta o recoge el cliente, flete (por producto o global) y condiciones (pago, pronto pago, vigencia). Al
// enviar, la respuesta queda en la RFQ (lineas + condiciones) y en el comparador de Requerimientos.
// =====================================================================================================

/// <summary>Constantes del portal (valores que viajan como texto en la RFQ y en el JSON de condiciones).</summary>
public static class RfqPortal
{
    public const string DispCompleto = "si";
    public const string DispParcial = "parcial";
    public const string DispNo = "no";
    public const string EntregaPlanta = "planta";
    public const string EntregaRecoge = "recoge";
    public const string FletePorProducto = "producto";
    public const string FleteGlobal = "global";
    /// <summary>Dias de vigencia del enlace del proveedor desde que se emite.</summary>
    public const int DiasVigenciaEnlace = 10;
}

/// <summary>Condiciones GENERALES de la cotizacion del proveedor (se guardan como JSON en la RFQ).</summary>
public sealed record RfqCondiciones(
    string FleteScope = RfqPortal.FletePorProducto,
    // Solo con flete GLOBAL: entrega en planta o recoge; flete incluido o aparte con su valor (sin IVA).
    string GlobalModo = RfqPortal.EntregaPlanta,
    bool GlobalFleteIncluido = true,
    decimal? GlobalFleteValor = null,
    // Forma de pago: "contado" | "c30" | "c60" | "anticipo" (texto libre tolerado).
    string? Pago = null,
    decimal? ProntoPagoPct = null,
    int? ProntoPagoDias = null,
    int? VigenciaDias = null,
    string? Observaciones = null);

/// <summary>Resultado de validar el enlace (sin tenant en contexto). Neutro si no es valido.</summary>
public sealed record RfqPortalAcceso(bool Valido, Guid TenantId = default, Guid TaskItemId = default);

/// <summary>Lo que ve el proveedor al abrir el enlace.</summary>
public sealed record RfqPortalVista(
    string RfqNumero,
    string Empresa,
    string Proveedor,
    string? ComprasContacto,
    string? ComprasTelefono,
    string? EntregaDireccion,
    DateTimeOffset ResponderAntesDe,
    bool Respondida,
    DateTimeOffset? FechaRespuesta,
    RfqCondiciones Condiciones,
    IReadOnlyList<RfqPortalLinea> Lineas);

/// <summary>Una linea a cotizar, con lo pedido, la respuesta previa (si ya respondio) y el comparativo ANONIMO
/// (precios unitarios sin IVA de OTROS proveedores para el mismo producto, sin nombres).</summary>
public sealed record RfqPortalLinea(
    Guid LineaId,
    string Descripcion,
    decimal Cantidad,
    string Unidad,
    DateTimeOffset? FechaRequerida,
    IReadOnlyList<decimal> OtrasOfertas,
    string? Disponibilidad,
    decimal? CantidadOfrecida,
    decimal? PrecioUnitario,
    decimal? IvaPct,
    DateTimeOffset? FechaEntrega,
    string? ModoEntrega,
    decimal? FleteMonto,
    string? Marca,
    string? Nota);

/// <summary>Respuesta del proveedor para una linea. El precio unitario llega SIN IVA.</summary>
public sealed record RfqPortalRespuestaLinea(
    Guid LineaId,
    string Disponibilidad,
    decimal? CantidadOfrecida,
    decimal? PrecioUnitario,
    decimal IvaPct,
    DateTimeOffset? FechaEntrega,
    string? ModoEntrega,
    decimal? FleteMonto,
    string? Marca,
    string? Nota);

public sealed record RfqPortalEnvio(IReadOnlyList<RfqPortalRespuestaLinea> Lineas, RfqCondiciones Condiciones);

public sealed record RfqPortalResultado(bool Ok, string? Error = null, decimal Total = 0m);

/// <summary>Portal de cotizacion del proveedor. <see cref="ValidarAsync"/> es el UNICO punto cross-tenant (por el
/// token exacto); <see cref="CargarAsync"/> y <see cref="EnviarAsync"/> corren con el tenant del token fijado como
/// ambient por la pagina publica.</summary>
public interface IRfqPortalService
{
    /// <summary>Enlace publico del portal para la tarea portadora de una RFQ (lo crea o reusa el vigente). Lo usa el
    /// aviso del flujo ({rfq.enlace}), que corre post-commit en un scope propio donde el tenant puede no estar en
    /// contexto: por eso el tenant viaja explicito (el de la tarea). Null si no hay URL base configurada.</summary>
    Task<string?> AsegurarEnlaceAsync(Guid taskItemId, Guid tenantId, CancellationToken ct = default);

    Task<RfqPortalAcceso> ValidarAsync(string token, CancellationToken ct = default);

    Task<RfqPortalVista?> CargarAsync(string token, CancellationToken ct = default);

    Task<RfqPortalResultado> EnviarAsync(string token, RfqPortalEnvio envio, CancellationToken ct = default);
}
