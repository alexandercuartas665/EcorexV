using System.Security.Cryptography;
using Ecorex.Application.Common;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Tenancy;

/// <summary>
/// URL del webhook POR LINEA de Gupshup (ADR-0215): <c>{base}/webhooks/gupshup/{lineId:N}?token={secreto}</c>.
/// Gupshup no firma sus callbacks con HMAC; el secreto aleatorio de la linea (cifrado en reposo) autentica la
/// llamada y el id de la linea en la ruta la resuelve sin ambiguedad. La base publica es la misma que usan los
/// demas webhooks (config maestra: URL publica en produccion, URL del tunel en desarrollo).
/// </summary>
public static class GupshupWebhook
{
    public const string RoutePrefix = "/webhooks/gupshup";

    /// <summary>Secreto nuevo para el webhook de una linea (32 hex).</summary>
    public static string NewToken() => Convert.ToHexString(RandomNumberGenerator.GetBytes(16)).ToLowerInvariant();

    public static string BuildUrl(string publicBase, Guid lineId, string token)
        => $"{publicBase.TrimEnd('/')}{RoutePrefix}/{lineId:N}?token={Uri.EscapeDataString(token)}";

    /// <summary>Base publica efectiva de los webhooks, o null si no hay (sin URL de produccion ni tunel).</summary>
    public static async Task<string?> PublicBaseAsync(IApplicationDbContext db, CancellationToken ct)
    {
        var master = await db.EvolutionMasterConfigs.AsNoTracking().FirstOrDefaultAsync(ct);
        if (master is null) { return null; }
        var baseUrl = string.Equals(master.WebhookMode, "Production", StringComparison.OrdinalIgnoreCase)
            ? master.WebhookPublicUrl
            : master.WebhookActiveUrl;
        return string.IsNullOrWhiteSpace(baseUrl) ? null : baseUrl!.TrimEnd('/');
    }

    /// <summary>Compara el token recibido con el de la linea en tiempo constante.</summary>
    public static bool TokenMatches(string? received, string? expected)
    {
        if (string.IsNullOrEmpty(received) || string.IsNullOrEmpty(expected)) { return false; }
        var a = System.Text.Encoding.UTF8.GetBytes(received);
        var b = System.Text.Encoding.UTF8.GetBytes(expected);
        return CryptographicOperations.FixedTimeEquals(a, b);
    }
}
