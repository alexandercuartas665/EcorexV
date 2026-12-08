using System.Globalization;
using System.Security.Cryptography;
using System.Text.Json;
using Ecorex.Application.Common;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Requerimientos;

public sealed record OcPortalAcceso(bool Valido, Guid TenantId = default, Guid TaskItemId = default);

public sealed record OcPortalLinea(string Descripcion, decimal Cantidad, string Unidad, decimal Precio, decimal Total, string? FechaEntrega);

/// <summary>Confirmacion del pedido por el proveedor: fecha estimada de entrega y observacion.</summary>
public sealed record OcConfirmacion(DateOnly? FechaEntrega, string? Observacion, DateTimeOffset ConfirmadoEn);

public sealed record OcPortalVista(
    string Numero, string Empresa, string Proveedor, string? Fecha, string? ComprasContacto, string? EntregaDireccion,
    IReadOnlyList<OcPortalLinea> Lineas, decimal Total, Guid? PdfResponseId, OcConfirmacion? Confirmacion,
    Guid? PlantillaId = null);

/// <summary>Portal de la ORDEN DE COMPRA para el proveedor (/orden/{token}): ve la orden, descarga el PDF y CONFIRMA
/// el pedido con su fecha estimada de entrega. El enlace lo emite el aviso del paso del flujo ({oc.enlace}).
/// <see cref="ValidarAsync"/> es el UNICO punto cross-tenant (por el token exacto); lo demas corre con el tenant del
/// token fijado como ambient por la pagina publica. Reusa la tabla de tokens del portal de cotizacion (sin
/// migracion): el token queda ligado a la tarea de la OC, que no tiene RFQ, asi que no abre /cotizar.</summary>
public interface IOcPortalService
{
    Task<string?> AsegurarEnlaceAsync(Guid taskItemId, Guid tenantId, CancellationToken ct = default);
    Task<OcPortalAcceso> ValidarAsync(string token, CancellationToken ct = default);
    Task<OcPortalVista?> CargarAsync(string token, CancellationToken ct = default);
    Task<(bool Ok, string? Error)> ConfirmarAsync(string token, DateOnly? fechaEntrega, string? observacion, CancellationToken ct = default);
}

/// <inheritdoc />
public sealed class OcPortalService : IOcPortalService
{
    /// <summary>Confirmaciones de las OC por tarea (TenantConfiguration, sin migracion).</summary>
    public const string ConfirmacionesKey = "requerimientos.oc_confirmaciones";
    private const int DiasVigencia = 30;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    private readonly IApplicationDbContext _db;
    private readonly INotifyLinkBuilder _link;
    private readonly IRequerimientoConfigService _config;

    public OcPortalService(IApplicationDbContext db, INotifyLinkBuilder link, IRequerimientoConfigService config)
    {
        _db = db; _link = link; _config = config;
    }

    public async Task<string?> AsegurarEnlaceAsync(Guid taskItemId, Guid tenantId, CancellationToken ct = default)
    {
        if (tenantId == Guid.Empty) { return null; }
        var now = DateTimeOffset.UtcNow;
        var vivo = await _db.RequerimientoRfqTokens.IgnoreQueryFilters()
            .Where(t => t.TenantId == tenantId && t.TaskItemId == taskItemId && t.RevokedAt == null && t.ExpiresAt > now)
            .OrderByDescending(t => t.ExpiresAt).Select(t => t.Token).FirstOrDefaultAsync(ct);
        if (vivo is not null) { return _link.BuildOcLink(vivo); }
        var secreto = NuevoSecreto();
        _db.RequerimientoRfqTokens.Add(new RequerimientoRfqToken
        {
            TenantId = tenantId,
            Token = secreto,
            TaskItemId = taskItemId,
            ExpiresAt = now.AddDays(DiasVigencia),
        });
        await _db.SaveChangesAsync(ct);
        return _link.BuildOcLink(secreto);
    }

    public async Task<OcPortalAcceso> ValidarAsync(string token, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(token) || token.Length > 80) { return new OcPortalAcceso(false); }
        var t = await _db.RequerimientoRfqTokens.IgnoreQueryFilters().AsNoTracking()
            .FirstOrDefaultAsync(x => x.Token == token, ct);
        if (t is null || t.RevokedAt != null || t.ExpiresAt <= DateTimeOffset.UtcNow) { return new OcPortalAcceso(false); }
        // Debe ser la tarea de una Orden de compra (tiene lineas de requerimiento ligadas).
        var esOc = await _db.RequerimientoCompraHijos.IgnoreQueryFilters().AsNoTracking()
            .AnyAsync(h => h.TenantId == t.TenantId && h.TaskItemId == t.TaskItemId, ct);
        return esOc ? new OcPortalAcceso(true, t.TenantId, t.TaskItemId) : new OcPortalAcceso(false);
    }

    public async Task<OcPortalVista?> CargarAsync(string token, CancellationToken ct = default)
    {
        var tk = await _db.RequerimientoRfqTokens.FirstOrDefaultAsync(x => x.Token == token, ct);
        if (tk is null) { return null; }
        var task = await _db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tk.TaskItemId, ct);
        if (task is null) { return null; }
        tk.LastOpenedAt = DateTimeOffset.UtcNow;
        await _db.SaveChangesAsync(ct);

        var tenantNombre = await _db.Tenants.AsNoTracking().Where(t => t.Id == tk.TenantId).Select(t => t.Name).FirstOrDefaultAsync(ct);
        var empresa = await _db.Entidades.AsNoTracking()
            .Where(e => e.IsActive && !e.IsArchived && e.IsPrincipal)
            .Select(e => new { e.Nombre, e.Direccion, e.Ciudad }).FirstOrDefaultAsync(ct);
        var compras = task.AssigneeTenantUserId is Guid au
            ? await _db.TenantUsers.AsNoTracking().Where(u => u.Id == au).Select(u =>
                u.PlatformUser != null && u.PlatformUser.DisplayName != null ? u.PlatformUser.DisplayName : u.Email).FirstOrDefaultAsync(ct)
            : null;

        var hijos = await _db.RequerimientoCompraHijos.AsNoTracking().Where(h => h.TaskItemId == task.Id)
            .OrderBy(h => h.CreatedAt).ToListAsync(ct);
        var reqIds = hijos.Select(h => h.RequerimientoId).Distinct().ToList();
        var padres = await _db.RequerimientosCompra.AsNoTracking().Where(r => reqIds.Contains(r.Id)).ToDictionaryAsync(r => r.Id, ct);
        var provId = hijos.Select(h => h.ProveedorId).FirstOrDefault(p => p != null);
        var proveedor = provId is Guid pid
            ? await _db.Terceros.AsNoTracking().Where(t => t.Id == pid).Select(t => t.Nombre).FirstOrDefaultAsync(ct)
            : null;

        // Lineas y totales: del formulario de la OC sembrado al emitir (la misma fuente del PDF); si no esta
        // configurado, de las lineas del requerimiento (precio x cantidad).
        var map = await _config.GetOcFormMapAsync(ct);
        Guid? respId = null;
        string? numero = null, fecha = null;
        decimal total = 0m;
        var lineas = new List<OcPortalLinea>();
        if (map.FormDefinitionId is Guid ocDef)
        {
            var resp = await _db.FormResponses.AsNoTracking()
                .Where(r => r.DefinitionId == ocDef && r.Reference == task.Number)
                .OrderBy(r => r.CreatedAt).Select(r => new { r.Id, r.Data }).FirstOrDefaultAsync(ct);
            if (resp is not null)
            {
                respId = resp.Id;
                var campos = LeerCampos(resp.Data);
                numero = Campo(campos, map.CampoNumero);
                fecha = Campo(campos, map.CampoFecha);
                total = OcRecepcion.Num(Campo(campos, map.CampoTotal));
                foreach (var row in Filas(Campo(campos, map.GridFieldCode)))
                {
                    lineas.Add(new OcPortalLinea(
                        Celda(row, map.ColDescripcion) ?? "(producto)",
                        OcRecepcion.Num(Celda(row, map.ColCantidad)),
                        Celda(row, map.ColUnidad) ?? "",
                        OcRecepcion.Num(Celda(row, map.ColPrecio)),
                        OcRecepcion.Num(Celda(row, map.ColTotal)),
                        Celda(row, map.ColFechaEntrega)));
                }
            }
        }
        if (lineas.Count == 0)
        {
            foreach (var h in hijos)
            {
                var p = padres.GetValueOrDefault(h.RequerimientoId);
                lineas.Add(new OcPortalLinea(p?.Descripcion ?? "(producto)", h.Cantidad, p?.UnidadMedida ?? "",
                    h.PrecioUnitario, Math.Round(h.PrecioUnitario * h.Cantidad, 2),
                    h.FechaProgramadaCompra?.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)));
            }
        }
        if (total <= 0m) { total = lineas.Sum(l => l.Total); }
        numero ??= task.Title.Split(' ', 2)[0];

        var dir = empresa is null ? null
            : string.Join(", ", new[] { empresa.Direccion, empresa.Ciudad }.Where(s => !string.IsNullOrWhiteSpace(s)));
        var conf = (await LeerConfirmacionesAsync(ct)).GetValueOrDefault(task.Id);
        return new OcPortalVista(numero, tenantNombre ?? empresa?.Nombre ?? "", proveedor ?? "Proveedor", fecha, compras,
            string.IsNullOrWhiteSpace(dir) ? null : dir, lineas, total, respId, conf, map.PlantillaId);
    }

    public async Task<(bool Ok, string? Error)> ConfirmarAsync(string token, DateOnly? fechaEntrega, string? observacion, CancellationToken ct = default)
    {
        var tk = await _db.RequerimientoRfqTokens.AsNoTracking().FirstOrDefaultAsync(x => x.Token == token, ct);
        if (tk is null || tk.RevokedAt != null || tk.ExpiresAt <= DateTimeOffset.UtcNow) { return (false, "Este enlace ya no esta disponible."); }
        var task = await _db.TaskItems.AsNoTracking().FirstOrDefaultAsync(t => t.Id == tk.TaskItemId, ct);
        if (task is null) { return (false, "La orden de compra no existe."); }
        var obs = string.IsNullOrWhiteSpace(observacion) ? null : observacion.Trim();
        if (obs is { Length: > 1000 }) { obs = obs[..1000]; }

        var all = await LeerConfirmacionesAsync(ct);
        all[task.Id] = new OcConfirmacion(fechaEntrega, obs, DateTimeOffset.UtcNow);
        var json = JsonSerializer.Serialize(all.ToDictionary(k => k.Key.ToString(), v => v.Value), Json);
        var row = await _db.TenantConfigurations.FirstOrDefaultAsync(c => c.ConfigKey == ConfirmacionesKey, ct);
        if (row is null) { _db.TenantConfigurations.Add(new TenantConfiguration { TenantId = tk.TenantId, ConfigKey = ConfirmacionesKey, ConfigValue = json }); }
        else { row.ConfigValue = json; }

        var texto = "El proveedor CONFIRMO el pedido desde el enlace de la orden de compra"
            + (fechaEntrega is DateOnly f ? $"; entrega estimada {f:yyyy-MM-dd}" : "")
            + (obs is null ? "." : $". Observacion: {obs}");
        _db.TaskItemActivities.Add(new TaskItemActivity
        {
            TenantId = tk.TenantId,
            TaskItemId = task.Id,
            Type = TaskActivityType.Comment,
            ActorUserId = null,
            ActorName = "Proveedor (enlace OC)",
            Text = texto,
        });
        await _db.SaveChangesAsync(ct);
        return (true, null);
    }

    private async Task<Dictionary<Guid, OcConfirmacion>> LeerConfirmacionesAsync(CancellationToken ct)
    {
        var val = await _db.TenantConfigurations.AsNoTracking().Where(c => c.ConfigKey == ConfirmacionesKey)
            .Select(c => c.ConfigValue).FirstOrDefaultAsync(ct);
        var res = new Dictionary<Guid, OcConfirmacion>();
        if (string.IsNullOrWhiteSpace(val)) { return res; }
        try
        {
            var raw = JsonSerializer.Deserialize<Dictionary<string, OcConfirmacion>>(val, Json) ?? new();
            foreach (var (k, v) in raw) { if (Guid.TryParse(k, out var id)) { res[id] = v; } }
        }
        catch (JsonException) { }
        return res;
    }

    private static Dictionary<string, string?> LeerCampos(string? data)
    {
        var res = new Dictionary<string, string?>(StringComparer.Ordinal);
        if (string.IsNullOrWhiteSpace(data)) { return res; }
        try
        {
            using var doc = JsonDocument.Parse(data);
            if (doc.RootElement.ValueKind != JsonValueKind.Object) { return res; }
            foreach (var p in doc.RootElement.EnumerateObject())
            {
                if (p.Value.ValueKind == JsonValueKind.Object && p.Value.TryGetProperty("value", out var v))
                {
                    res[p.Name] = v.ValueKind == JsonValueKind.String ? v.GetString() : v.ValueKind == JsonValueKind.Null ? null : v.GetRawText();
                }
                else { res[p.Name] = p.Value.ValueKind == JsonValueKind.String ? p.Value.GetString() : p.Value.GetRawText(); }
            }
        }
        catch (JsonException) { }
        return res;
    }

    private static string? Campo(Dictionary<string, string?> campos, string? code)
        => string.IsNullOrWhiteSpace(code) ? null : campos.GetValueOrDefault(code!);

    private static string? Celda(Dictionary<string, string?> row, string? col)
        => string.IsNullOrWhiteSpace(col) ? null : row.GetValueOrDefault(col!);

    private static List<Dictionary<string, string?>> Filas(string? gridValue)
    {
        var result = new List<Dictionary<string, string?>>();
        if (string.IsNullOrWhiteSpace(gridValue)) { return result; }
        try
        {
            using var doc = JsonDocument.Parse(gridValue);
            if (doc.RootElement.ValueKind != JsonValueKind.Array) { return result; }
            foreach (var el in doc.RootElement.EnumerateArray())
            {
                if (el.ValueKind != JsonValueKind.Object) { continue; }
                var row = new Dictionary<string, string?>(StringComparer.Ordinal);
                foreach (var prop in el.EnumerateObject())
                {
                    row[prop.Name] = prop.Value.ValueKind == JsonValueKind.String ? prop.Value.GetString()
                        : prop.Value.ValueKind == JsonValueKind.Null ? null : prop.Value.GetRawText();
                }
                result.Add(row);
            }
        }
        catch (JsonException) { }
        return result;
    }

    private static string NuevoSecreto()
    {
        Span<byte> b = stackalloc byte[32];
        RandomNumberGenerator.Fill(b);
        return Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
