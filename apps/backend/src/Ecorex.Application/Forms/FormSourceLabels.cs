using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Forms;

/// <summary>
/// Etiquetas legibles para los campos de lista cuyo origen NO son opciones fijas sino una fuente del sistema
/// (usuarios del tenant, origenes de compra). Esos campos guardan el ID (Guid) en la respuesta; la impresion
/// ({{campo.x}}) y los avisos de flujo ({form.x}) deben mostrar el NOMBRE. Sin esto, una requisicion imprimia
/// "fea3dbf8-..." como solicitante.
/// </summary>
public static class FormSourceLabels
{
    private static readonly JsonSerializerOptions WebJson = new(JsonSerializerDefaults.Web);

    /// <summary>True si el campo (lista) toma sus valores de una fuente que este helper sabe nombrar.</summary>
    public static bool Supports(FormSourceKind kind)
        => kind is FormSourceKind.SystemUser or FormSourceKind.RequerimientoOrigen;

    /// <summary>
    /// Mapa id -&gt; nombre por cada fuente pedida, acotado al tenant del registro. Se usa IgnoreQueryFilters +
    /// TenantId explicito porque la impresion corre en el loopback ANONIMO (sin tenant en contexto), igual que
    /// el resto de <see cref="FormTemplateRenderService"/>.
    /// </summary>
    public static async Task<IReadOnlyDictionary<FormSourceKind, IReadOnlyDictionary<string, string>>> LoadAsync(
        IApplicationDbContext db, Guid tenantId, IEnumerable<FormSourceKind> kinds, CancellationToken cancellationToken)
    {
        var result = new Dictionary<FormSourceKind, IReadOnlyDictionary<string, string>>();
        foreach (var kind in kinds.Where(Supports).Distinct())
        {
            Dictionary<string, string> map;
            if (kind == FormSourceKind.SystemUser)
            {
                var users = await db.TenantUsers.IgnoreQueryFilters()
                    .Where(u => u.TenantId == tenantId)
                    .Select(u => new { u.Id, u.Email, Display = u.PlatformUser != null ? u.PlatformUser.DisplayName : null })
                    .ToListAsync(cancellationToken);
                map = users.ToDictionary(u => u.Id.ToString(),
                    u => string.IsNullOrWhiteSpace(u.Display) ? u.Email : u.Display!, StringComparer.OrdinalIgnoreCase);
            }
            else
            {
                var origenes = await db.RequerimientoOrigenes.IgnoreQueryFilters()
                    .Where(o => o.TenantId == tenantId)
                    .Select(o => new { o.Id, o.Nombre })
                    .ToListAsync(cancellationToken);
                map = origenes.ToDictionary(o => o.Id.ToString(), o => o.Nombre, StringComparer.OrdinalIgnoreCase);
            }
            result[kind] = map;
        }
        return result;
    }

    /// <summary>Opciones sinteticas ([{id,label}]) para reusar el formateo de campos de eleccion de la impresion.</summary>
    public static string ToOptionsJson(IReadOnlyDictionary<string, string> labels)
        => JsonSerializer.Serialize(labels.Select(kv => new FormOption(kv.Key, kv.Value)), WebJson);

    /// <summary>
    /// Traduce el valor crudo (un id, un arreglo JSON de ids o ids separados por coma/punto y coma) a nombres
    /// separados por ", ". Los ids desconocidos se dejan tal cual.
    /// </summary>
    public static string Translate(string raw, IReadOnlyDictionary<string, string> labels)
    {
        if (string.IsNullOrWhiteSpace(raw)) { return raw; }
        return string.Join(", ", SplitValues(raw).Select(id => labels.TryGetValue(id, out var name) ? name : id));
    }

    /// <summary>Valores de un campo: arreglo JSON de strings o lista separada por coma/punto y coma.</summary>
    public static IReadOnlyList<string> SplitValues(string raw)
    {
        var trimmed = raw.Trim();
        if (trimmed.StartsWith('['))
        {
            try
            {
                var list = JsonSerializer.Deserialize<List<string>>(trimmed, WebJson);
                if (list is not null) { return list.Where(s => !string.IsNullOrWhiteSpace(s)).Select(s => s.Trim()).ToList(); }
            }
            catch (JsonException) { /* cae al split plano */ }
        }
        return trimmed.Split([',', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }
}
