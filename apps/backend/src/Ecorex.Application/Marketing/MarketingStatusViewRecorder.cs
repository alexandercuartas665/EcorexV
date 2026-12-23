using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.Marketing;

/// <summary>Resultado de registrar una vista de estado.</summary>
public enum StatusViewOutcome
{
    /// <summary>Nueva persona contada para la publicacion.</summary>
    Registrada = 1,
    /// <summary>Esa persona ya estaba contada (otra parte del mismo estado o acuse repetido).</summary>
    Duplicada = 2,
    /// <summary>El id no corresponde a ninguna publicacion reciente de la linea (estado publicado fuera del estudio).</summary>
    SinPublicacion = 3,
    /// <summary>No hay empresa activa.</summary>
    SinTenant = 4
}

/// <summary>Registra quien vio un estado de WhatsApp publicado desde el estudio (ADR-0219).</summary>
public interface IMarketingStatusViewRecorder
{
    /// <summary>
    /// Cuenta la vista de <paramref name="viewerJid"/> sobre el estado <paramref name="messageId"/> de la linea.
    /// Requiere la empresa activa (el webhook la fija con el nombre de la instancia). <paramref name="viewerPn"/> es el
    /// jid telefonico del lector cuando WhatsApp lo mando con id privado (@lid) y Evolution conoce la pareja.
    /// </summary>
    Task<StatusViewOutcome> RegistrarAsync(Guid lineId, string messageId, string viewerJid, DateTimeOffset? vistoAtUtc,
        string? viewerPn = null, CancellationToken ct = default);
}

public sealed class MarketingStatusViewRecorder : IMarketingStatusViewRecorder
{
    /// <summary>Un estado vive 24 h; se deja margen para acuses tardios y publicaciones que tardaron en salir.</summary>
    private static readonly TimeSpan Ventana = TimeSpan.FromDays(3);

    private readonly IApplicationDbContext _db;
    private readonly ITenantContext _tenant;
    private readonly TimeProvider _clock;

    public MarketingStatusViewRecorder(IApplicationDbContext db, ITenantContext tenant, TimeProvider clock)
    {
        _db = db;
        _tenant = tenant;
        _clock = clock;
    }

    public async Task<StatusViewOutcome> RegistrarAsync(Guid lineId, string messageId, string viewerJid, DateTimeOffset? vistoAtUtc,
        string? viewerPn = null, CancellationToken ct = default)
    {
        if (_tenant.TenantId is not Guid tenantId) { return StatusViewOutcome.SinTenant; }
        messageId = (messageId ?? string.Empty).Trim();
        viewerJid = NormalizarJid(viewerJid);
        if (messageId.Length == 0 || messageId.Length > 100 || viewerJid.Length == 0 || viewerJid.Length > 100)
        {
            return StatusViewOutcome.SinPublicacion;
        }

        var now = _clock.GetUtcNow();
        var desde = now - Ventana;
        // Prefiltro en BD (LIKE parametrizado) y verificacion exacta en memoria: ExternalIds es "id1,id2,...".
        var candidatas = await _db.MarketingPublications.AsNoTracking()
            .Where(p => p.WhatsAppLineId == lineId
                && p.Channel == MarketingChannel.WhatsAppEstado
                && p.ExternalIds != null && p.ExternalIds.Contains(messageId)
                && (p.PublicadaAtUtc ?? p.UltimoIntentoAtUtc ?? p.ScheduledAtUtc) >= desde)
            .Select(p => new { p.Id, p.ExternalIds })
            .ToListAsync(ct);
        var pub = candidatas.FirstOrDefault(p => p.ExternalIds!
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Contains(messageId, StringComparer.Ordinal));
        if (pub is null) { return StatusViewOutcome.SinPublicacion; }

        var telefono = TelefonoDe(NormalizarJid(viewerPn)) ?? TelefonoDe(viewerJid);
        var ya = await _db.MarketingPublicationViews
            .FirstOrDefaultAsync(v => v.PublicationId == pub.Id && v.ViewerJid == viewerJid, ct);
        if (ya is not null)
        {
            // Vista contada antes sin telefono (id privado) y ahora Evolution ya conoce el numero: se completa.
            if (ya.ViewerPhone is null && telefono is not null)
            {
                ya.ViewerPhone = telefono;
                await _db.SaveChangesAsync(ct);
            }
            return StatusViewOutcome.Duplicada;
        }

        var vista = new MarketingPublicationView
        {
            TenantId = tenantId,
            PublicationId = pub.Id,
            ExternalMessageId = messageId,
            ViewerJid = viewerJid,
            ViewerPhone = telefono,
            VistoAtUtc = vistoAtUtc is DateTimeOffset at && at <= now.AddMinutes(5) ? at : now
        };
        _db.MarketingPublicationViews.Add(vista);
        try
        {
            await _db.SaveChangesAsync(ct);
            return StatusViewOutcome.Registrada;
        }
        catch (DbUpdateException)
        {
            // Carrera: dos partes del mismo estado vistas a la vez; el indice unico deja una sola fila.
            _db.MarketingPublicationViews.Entry(vista).State = EntityState.Detached;
            return StatusViewOutcome.Duplicada;
        }
    }

    /// <summary>Quita el sufijo de dispositivo ("573001112233:12@s.whatsapp.net") y pasa a minusculas.</summary>
    public static string NormalizarJid(string? jid)
    {
        var j = (jid ?? string.Empty).Trim().ToLowerInvariant();
        var at = j.IndexOf('@');
        if (at <= 0) { return j; }
        var user = j[..at];
        var colon = user.IndexOf(':');
        if (colon > 0) { user = user[..colon]; }
        return user + j[at..];
    }

    /// <summary>Digitos del jid si es un numero real; null para ids privados (@lid) u otros dominios.</summary>
    public static string? TelefonoDe(string jid)
    {
        var at = jid.IndexOf('@');
        if (at <= 0) { return null; }
        var dom = jid[at..];
        if (dom != "@s.whatsapp.net" && dom != "@c.us") { return null; }
        var digits = new string(jid[..at].Where(char.IsDigit).ToArray());
        return digits.Length is >= 6 and <= 20 ? digits : null;
    }
}
