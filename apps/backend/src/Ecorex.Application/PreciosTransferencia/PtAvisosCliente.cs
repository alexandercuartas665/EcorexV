using System.Net;
using Ecorex.Application.Common;
using Ecorex.Application.Workflows;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>
/// Avisos a las personas del cliente (ADR-0269). Cada uno queda en la lista del portal y en la bandeja de correos, en la misma
/// transaccion del cambio que lo causa. RN-PT-96: el texto no lleva cifras ni nombres de vinculados; quien llama lo cumple.
/// </summary>
internal static class PtAvisosCliente
{
    public const string RutaPortal = "pt-portal";

    /// <summary>Personas con acceso vigente a ese cliente.</summary>
    public static Task<List<PtAcceso>> PersonasAsync(IApplicationDbContext db, Guid clienteId, DateOnly hoy, CancellationToken ct)
        => db.PtAccesos.AsNoTracking().Include(a => a.Formularios).Include(a => a.TenantUser!.PlatformUser)
            .Where(a => a.ClienteId == clienteId && a.Activo && (a.VenceEl == null || a.VenceEl >= hoy) && a.TenantUser!.Status == PlatformUserStatus.Active).ToListAsync(ct);

    /// <summary>Tiene algo que diligenciar en ese encargo. Al lector no se le avisa.</summary>
    public static bool Participa(PtAcceso a, Guid encargo) => a.Rol == PtAccesoRol.Administrador || a.Formularios.Any(f => f.EncargoId == encargo);

    public static string Ruta(Guid encargo, PtForm? k) => $"{RutaPortal}?id={encargo}{(k is null ? "" : $"&f={k}")}";

    /// <summary>No guarda.</summary>
    public static void Avisar(IApplicationDbContext db, PtEncargo e, IEnumerable<PtAcceso> personas, PtForm? k, string titulo, string texto, DateTimeOffset ahora)
    {
        var ruta = Ruta(e.Id, k);
        foreach (var a in personas)
        {
            var n = PtTareas.Aviso(e, a.TenantUserId, titulo, texto);
            n.LinkRoute = ruta;
            db.Notifications.Add(n);
            db.PtCorreos.Add(new PtCorreo
            {
                TenantId = e.TenantId,
                EncargoId = e.Id,
                TenantUserId = a.TenantUserId,
                Para = a.TenantUser!.Email,
                Nombre = a.TenantUser.PlatformUser?.DisplayName ?? a.TenantUser.Email,
                Asunto = titulo,
                Texto = texto,
                Ruta = ruta,
                Fecha = ahora,
            });
        }
    }
}

/// <summary>
/// Envio de los correos al cliente. Apagado por defecto: mientras <paramref name="Enviar"/> sea false se escriben en la bandeja y no
/// sale ninguno. Con <paramref name="Prueba"/> todos van a esa direccion y no a la del cliente.
/// </summary>
public sealed record PtCorreoOpciones(bool Enviar = false, string? Prueba = null)
{
    /// <summary>Fuera de produccion no se escribe a un cliente: sin direccion de prueba, el correo solo queda en la bandeja.</summary>
    public static PtCorreoOpciones De(bool enviar, string? prueba, bool produccion)
    {
        var p = string.IsNullOrWhiteSpace(prueba) ? null : prueba.Trim();
        return new(enviar && (produccion || p is not null), p);
    }
}

public interface IPtCorreos
{
    /// <summary>Envia lo pendiente de la empresa en contexto. Devuelve cuantos salieron.</summary>
    Task<int> EnviarPendientesAsync(CancellationToken ct = default);
}

public sealed class PtCorreos(IApplicationDbContext db, IEmailSender correo, INotifyLinkBuilder enlaces, IPtReloj reloj, PtCorreoOpciones opciones, ILogger<PtCorreos> log) : IPtCorreos
{
    /// <summary>Lo mas viejo ya no se manda: al prender el envio no salen de golpe los avisos acumulados.</summary>
    public static readonly TimeSpan Vigencia = TimeSpan.FromHours(24);

    public async Task<int> EnviarPendientesAsync(CancellationToken ct = default)
    {
        if (!opciones.Enviar) { return 0; }
        var desde = reloj.Ahora() - Vigencia;
        var n = 0;
        foreach (var c in await db.PtCorreos.AsNoTracking().Where(c => c.Estado == PtCorreoEstado.Pendiente && c.Fecha >= desde).OrderBy(c => c.Fecha).Take(100).ToListAsync(ct))
        {
            // Quien cambia el estado es quien lo envia: dos procesos no mandan el mismo.
            if (await db.PtCorreos.Where(x => x.Id == c.Id && x.Estado == PtCorreoEstado.Pendiente).ExecuteUpdateAsync(s => s.SetProperty(x => x.Estado, PtCorreoEstado.Enviando), ct) == 0) { continue; }
            string? error;
            try
            {
                var r = await correo.SendAsync(opciones.Prueba ?? c.Para, opciones.Prueba is null ? c.Asunto : $"[Prueba para {c.Para}] {c.Asunto}", Html(c), ct);
                error = r.Ok ? null : r.Error ?? "El servidor de correo no lo acept\u00f3";
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                log.LogWarning(ex, "PT: no salio el correo {Correo}.", c.Id);
                error = "No se pudo enviar";
            }
            var (estado, ahora) = (error is null ? PtCorreoEstado.Enviado : PtCorreoEstado.Fallido, reloj.Ahora());
            error = error is { Length: > 500 } ? error[..500] : error;
            await db.PtCorreos.Where(x => x.Id == c.Id).ExecuteUpdateAsync(s => s.SetProperty(x => x.Estado, estado).SetProperty(x => x.Error, error)
                .SetProperty(x => x.EnviadoEn, error == null ? ahora : (DateTimeOffset?)null), CancellationToken.None);
            if (error is null) { n++; }
        }
        return n;
    }

    private string Html(PtCorreo c)
    {
        var url = enlaces.ToAbsoluteUrl("/" + c.Ruta);
        return $"<p>Hola, {WebUtility.HtmlEncode(c.Nombre)}.</p><p><b>{WebUtility.HtmlEncode(c.Asunto)}</b></p><p>{WebUtility.HtmlEncode(c.Texto)}</p>"
            + (url is null ? "" : $"<p><a href=\"{WebUtility.HtmlEncode(url)}\">Abrir mi expediente</a></p>")
            + "<p>Este correo no trae cifras ni adjuntos: la informaci&oacute;n est&aacute; en su portal.</p>";
    }
}
