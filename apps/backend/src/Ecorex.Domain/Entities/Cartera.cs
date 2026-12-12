using Ecorex.Domain.Common;

namespace Ecorex.Domain.Entities;

/// <summary>
/// Un Contenedor de datos que trae las facturas por cobrar y las ya pagadas (Pronosticos, ola 7, ADR-0242). Vive en un
/// Contenedor NORMAL; aqui solo se sabe que columna es cada cosa. Una prediccion de pago nunca modifica la contabilidad.
/// </summary>
public sealed class CarteraContenedor : TenantEntity
{
    public Guid ContainerId { get; set; }
    public DataContainer? Container { get; set; }
    /// <summary>JSON papel -> Id de columna. Ver <c>CarteraPapeles</c>.</summary>
    public string ColumnasJson { get; set; } = "{}";
}
