using System.Text.Json;
using Ecorex.Application.Directorio.CargaMasiva;
using Microsoft.AspNetCore.DataProtection;

namespace Ecorex.Infrastructure.Security;

/// <summary>Enlace de la carga masiva de contactos (ADR-0247): Data Protection con proposito propio. El vencimiento lo valida el servicio.</summary>
public sealed class DataProtectionContactBulkTicketProtector(IDataProtectionProvider provider) : IContactBulkTicketProtector
{
    private readonly IDataProtector _protector = provider.CreateProtector("Ecorex.ContactBulk.v1");

    public string Protect(ContactBulkTicket ticket) => _protector.Protect(JsonSerializer.Serialize(ticket));

    public ContactBulkTicket? Unprotect(string token)
    {
        try
        {
            var t = JsonSerializer.Deserialize<ContactBulkTicket>(_protector.Unprotect(token));
            return t is null || t.TenantId == Guid.Empty || t.CargaId == Guid.Empty ? null : t;
        }
        catch
        {
            // Alterado, de otro entorno o con llaves perdidas: invalido, sin dar pistas.
            return null;
        }
    }
}
