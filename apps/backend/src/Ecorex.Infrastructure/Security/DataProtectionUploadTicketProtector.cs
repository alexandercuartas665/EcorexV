using System.Text.Json;
using Ecorex.Application.Medios;
using Microsoft.AspNetCore.DataProtection;

namespace Ecorex.Infrastructure.Security;

/// <summary>
/// Token del enlace de subida (ADR-0228) con Data Protection y PROPOSITO PROPIO ("Ecorex.UploadTicket.v1"): no sirve
/// para descifrar secretos, bajas de correo ni ningun otro token. La salida de Protect(string) ya es base64url (apta
/// para la ruta /subir/{token}). El vencimiento va dentro del ticket y lo valida el servicio con su reloj.
/// </summary>
public sealed class DataProtectionUploadTicketProtector : IUploadTicketProtector
{
    private readonly IDataProtector _protector;

    public DataProtectionUploadTicketProtector(IDataProtectionProvider provider)
        => _protector = provider.CreateProtector("Ecorex.UploadTicket.v1");

    public string Protect(UploadTicket ticket) => _protector.Protect(JsonSerializer.Serialize(ticket));

    public UploadTicket? Unprotect(string token)
    {
        try
        {
            var t = JsonSerializer.Deserialize<UploadTicket>(_protector.Unprotect(token));
            return t is null || t.TenantId == Guid.Empty || t.Id == Guid.Empty ? null : t;
        }
        catch
        {
            // Token alterado, de otro entorno o con llaves perdidas: invalido (mensaje neutro en la pagina).
            return null;
        }
    }
}
