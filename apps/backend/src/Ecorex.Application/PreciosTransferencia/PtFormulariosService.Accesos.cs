using System.Net.Mail;
using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Ecorex.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>
/// Personas del cliente (RN-PT-98). Quien entra a los datos lo decide su administrador; la firma ve la lista y solo puede cambiar quien
/// es ese administrador, para que el cliente nunca quede sin uno.
/// </summary>
public sealed partial class PtFormulariosService
{
    private const string SoloAdministrador = "Solo el administrador de la empresa invita a su equipo";
    private const string FaltaMotivo = "Escriba el motivo: queda en la bit\u00e1cora";
    private const string FechaExterno = "Un invitado externo necesita fecha de vencimiento del acceso";

    public async Task<IReadOnlyList<PtAccesoDto>> AccesosAsync(Guid encargoId, CancellationToken ct = default)
    {
        db.SoltarRastreo();
        var e = await db.PtEncargos.AsNoTracking().FirstOrDefaultAsync(x => x.Id == encargoId, ct);
        if (e is null || await QuienAsync(e.ClienteId, ct) is not { } q || (q.EsCliente ? q.Acceso!.Rol != PtAccesoRol.Administrador : q.Yo.Rol is null)) { return []; }
        var hoy = reloj.Hoy();
        var accesos = (await db.PtAccesos.AsNoTracking().Include(a => a.Formularios).Include(a => a.TenantUser!.PlatformUser).Where(a => a.ClienteId == e.ClienteId && a.Activo).ToListAsync(ct))
            .Where(a => a.Rol is PtAccesoRol.Administrador or PtAccesoRol.Lector || a.Formularios.Any(f => f.EncargoId == encargoId));
        var invitadas = await db.PtInvitaciones.AsNoTracking().Where(i => i.EncargoId == encargoId && i.AccesoId == null).ToListAsync(ct);
        return accesos.Select(a => new PtAccesoDto(a.Id, false, a.TenantUser!.PlatformUser?.DisplayName ?? a.TenantUser.Email, a.TenantUser.Email, a.Rol,
                a.Rol is PtAccesoRol.Administrador ? Enum.GetValues<PtForm>() : a.Formularios.Where(f => f.EncargoId == encargoId).Select(f => f.Formulario).Order().ToList(), a.VenceEl, a.VenceEl < hoy, null))
            .Concat(invitadas.Select(i => new PtAccesoDto(i.Id, true, i.Nombre, i.Correo, i.Rol, i.Formularios.Split(',').Select(Enum.Parse<PtForm>).ToList(), i.VenceEl, i.VenceEl < hoy, i.Fecha)))
            .OrderBy(a => a.Invitada).ThenBy(a => a.Rol).ThenBy(a => a.Nombre, StringComparer.CurrentCulture).ToList();
    }

    public async Task<PtResult> InvitarAsync(Guid encargoId, PtInvitar datos, CancellationToken ct = default)
    {
        db.SoltarRastreo();
        var e = await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == encargoId, ct);
        if (e is null || await QuienAsync(e.ClienteId, ct) is not { } q || !q.Entra(e.Id)) { return PtResult.Mal("Encargo no encontrado."); }
        if (q.Acceso?.Rol != PtAccesoRol.Administrador) { return PtResult.Mal(SoloAdministrador); }
        if (NoEditable(e) is string cerrado) { return PtResult.Mal(cerrado); }

        var nombre = datos.Nombre?.Trim();
        var correo = datos.Correo?.Trim().ToLowerInvariant();
        if (nombre is not { Length: > 0 and <= 200 } || correo is not { Length: > 0 and <= 200 }) { return PtResult.Mal("Nombre y correo son obligatorios"); }
        if (!MailAddress.TryCreate(correo, out var m) || m.Address != correo || !m.Host.Contains('.')) { return PtResult.Mal("Escriba un correo v\u00e1lido"); }
        var hoy = reloj.Hoy();
        if (datos.Externo && datos.Hasta is null) { return PtResult.Mal(FechaExterno); }
        if (datos.Hasta is DateOnly h && h <= hoy) { return PtResult.Mal("La fecha de vencimiento debe ser posterior a hoy"); }
        var ins = (await PtInsumos.CargarAsync(db, encargoId, false, ct))!;
        var formularios = datos.Formularios.Distinct().Where(k => Enum.IsDefined(k) && ins.De(k).Aplica).Order().ToList();
        if (formularios.Count == 0) { return PtResult.Mal("Elija al menos una secci\u00f3n"); }
        var lista = string.Join(", ", formularios);
        var rol = datos.Externo ? PtAccesoRol.Externo : PtAccesoRol.Colaborador;

        if (await db.PtInvitaciones.AnyAsync(i => i.EncargoId == encargoId && i.Correo == correo && i.AccesoId == null, ct)) { return PtResult.Mal($"{correo} ya est\u00e1 invitado a este encargo"); }
        var ya = await db.PtAccesos.Include(a => a.Formularios).FirstOrDefaultAsync(a => a.ClienteId == e.ClienteId && a.Activo && a.TenantUser!.Email.ToLower() == correo, ct);
        string texto, ok;
        if (ya is not null)
        {
            if (ya.Rol != rol || ya.Formularios.Any(f => f.EncargoId == encargoId)) { return PtResult.Mal($"{correo} ya tiene acceso como {PtFormTextos.Acceso(ya.Rol).ToLowerInvariant()}"); }
            if (ya.VenceEl < hoy) { return PtResult.Mal($"El acceso de {correo} venci\u00f3: renu\u00e9velo primero"); }
            // Ya entra al portal por otro encargo: se le agrega este.
            db.PtAccesoFormularios.AddRange(formularios.Select(k => new PtAccesoFormulario { TenantId = e.TenantId, AccesoId = ya.Id, EncargoId = encargoId, Formulario = k }));
            texto = $"{q.Yo.Nombre} dio acceso a este encargo a {nombre}, que ya entraba al portal, con las secciones {lista}";
            ok = $"{nombre} ya entraba al portal: desde ahora tambi\u00e9n ve este encargo";
        }
        else
        {
            db.PtInvitaciones.Add(new PtInvitacion
            {
                TenantId = e.TenantId,
                ClienteId = e.ClienteId,
                EncargoId = encargoId,
                Nombre = nombre,
                Correo = correo,
                Rol = rol,
                Formularios = string.Join(',', formularios),
                VenceEl = datos.Hasta,
                InvitadaPorTenantUserId = q.TenantUserId!.Value,
                InvitadaPor = q.Yo.Nombre,
                Fecha = reloj.Ahora(),
            });
            texto = $"{q.Yo.Nombre} invit\u00f3 a {nombre} ({(datos.Externo ? "externo" : "colaborador")}{(datos.Hasta is DateOnly f ? $" hasta el {f:dd/MM/yyyy}" : "")}) a este encargo con las secciones {lista}";
            ok = $"Invitaci\u00f3n de {nombre} registrada. A\u00fan no se env\u00eda el correo: la firma activa su ingreso";
        }
        PtRecalculo.Anotar(db, e, q.Yo, reloj.Ahora(), texto);
        if (e.GerenteId is Guid g) { db.Notifications.Add(PtTareas.Aviso(e, g, $"{e.Codigo}: el cliente dio acceso a otra persona", texto)); }
        return await GuardarCambiosAsync(ct) is null ? PtResult.Bien(ok) : PtResult.Mal("Otra persona cambi\u00f3 el encargo al mismo tiempo: vuelva a intentarlo");
    }

    public async Task<PtResult> RenovarAccesoAsync(Guid accesoId, DateOnly? hasta, CancellationToken ct = default)
    {
        db.SoltarRastreo();
        var a = await db.PtAccesos.Include(x => x.Formularios).Include(x => x.TenantUser!.PlatformUser).FirstOrDefaultAsync(x => x.Id == accesoId && x.Activo, ct);
        if (a is null || await QuienAsync(a.ClienteId, ct) is not { } q) { return PtResult.Mal("Persona no encontrada."); }
        if (q.Acceso?.Rol != PtAccesoRol.Administrador) { return PtResult.Mal(SoloAdministrador); }
        if (a.Rol != PtAccesoRol.Externo) { return PtResult.Mal("Solo el acceso de un invitado externo tiene vencimiento"); }
        if (hasta is not DateOnly h || h <= reloj.Hoy()) { return PtResult.Mal("Ponga una fecha de vencimiento posterior a hoy"); }
        a.VenceEl = h;
        // La cuenta puede tener su propio cierre (ADR-0270); si es anterior, se corre con el acceso.
        var fin = PtZona.Fin(h).AddMinutes(1);
        if (a.TenantUser!.AccessExpiresAt < fin) { a.TenantUser.AccessExpiresAt = fin; }
        var ids = a.Formularios.Select(f => f.EncargoId).Distinct().ToList();
        var nombre = a.TenantUser.PlatformUser?.DisplayName ?? a.TenantUser.Email;
        foreach (var e in await db.PtEncargos.Where(x => ids.Contains(x.Id)).ToListAsync(ct))
        {
            PtRecalculo.Anotar(db, e, q.Yo, reloj.Ahora(), $"Acceso de {nombre} (invitado externo) renovado hasta el {h:dd/MM/yyyy} por {q.Yo.Nombre} (RN-PT-98)");
        }
        return await GuardarCambiosAsync(ct) is null ? PtResult.Bien($"Acceso renovado hasta el {h:dd/MM/yyyy}") : PtResult.Mal("Otra persona cambi\u00f3 el encargo al mismo tiempo: vuelva a intentarlo");
    }

    /// <summary>Encargos vivos del cliente y sus personas, para cambiar de administrador. Se anota en todos: su version es la que evita dos cambios a la vez.</summary>
    private async Task<(string? Error, Quien? Q, List<PtEncargo> Encargos, List<PtAcceso> Accesos)> AdministradoresAsync(Guid encargoId, CancellationToken ct)
    {
        db.SoltarRastreo();
        var cliente = await db.PtEncargos.AsNoTracking().Where(x => x.Id == encargoId).Select(x => (Guid?)x.ClienteId).FirstOrDefaultAsync(ct);
        if (cliente is not Guid c || await QuienAsync(c, ct) is not { } q || (!q.EsCliente && q.Yo.Rol is null)) { return ("Encargo no encontrado.", null, [], []); }
        if (!q.Es(Gestion)) { return ("Solo el gerente o el socio cambian al administrador del cliente", null, [], []); }
        var encargos = await db.PtEncargos.Where(x => x.ClienteId == c).ToListAsync(ct);
        var accesos = await db.PtAccesos.Include(a => a.TenantUser!.PlatformUser).Where(a => a.ClienteId == c && a.Activo).ToListAsync(ct);
        return (null, q, encargos, accesos);
    }

    private static string NombreDe(PtAcceso a) => a.TenantUser!.PlatformUser?.DisplayName ?? a.TenantUser.Email;

    private async Task<PtResult> CerrarAdministradorAsync(Quien q, List<PtEncargo> encargos, string texto, CancellationToken ct)
    {
        foreach (var e in encargos) { PtRecalculo.Anotar(db, e, q.Yo, reloj.Ahora(), texto); }
        return await GuardarCambiosAsync(ct) is null ? PtResult.Bien(texto) : PtResult.Mal("Otra persona cambi\u00f3 el encargo al mismo tiempo: vuelva a intentarlo");
    }

    public async Task<PtResult> RevocarAdministradorAsync(Guid encargoId, Guid accesoId, string? motivo, CancellationToken ct = default)
    {
        var (error, q, encargos, accesos) = await AdministradoresAsync(encargoId, ct);
        if (error is not null) { return PtResult.Mal(error); }
        if (accesos.FirstOrDefault(x => x.Id == accesoId && x.Rol == PtAccesoRol.Administrador) is not { } a) { return PtResult.Mal("Administrador no encontrado."); }
        var hoy = reloj.Hoy();
        if (!accesos.Any(x => x.Id != a.Id && x.Rol == PtAccesoRol.Administrador && !(x.VenceEl < hoy) && x.TenantUser!.Status == PlatformUserStatus.Active))
        {
            var este = encargos.First(e => e.Id == encargoId);
            PtRecalculo.Anotar(db, este, q!.Yo, reloj.Ahora(), $"Intento bloqueado: {q.Yo.Nombre} quiso revocar a {NombreDe(a)}, \u00fanico administrador del cliente");
            await GuardarCambiosAsync(ct);
            return PtResult.Mal("No se revoca: el cliente quedar\u00eda sin administrador. Transfiera primero el rol");
        }
        if (Clip(motivo, 500) is not string m) { return PtResult.Mal(FaltaMotivo); }
        a.Activo = false;
        return await CerrarAdministradorAsync(q!, encargos, $"Acceso de {NombreDe(a)} (administrador del cliente) revocado; lo que envi\u00f3 queda a su nombre. Motivo: {m}", ct);
    }

    public async Task<PtResult> TransferirAdministradorAsync(Guid encargoId, Guid deId, Guid aId, string? motivo, CancellationToken ct = default)
    {
        var (error, q, encargos, accesos) = await AdministradoresAsync(encargoId, ct);
        if (error is not null) { return PtResult.Mal(error); }
        var hoy = reloj.Hoy();
        if (accesos.FirstOrDefault(x => x.Id == deId && x.Rol == PtAccesoRol.Administrador) is not { } de) { return PtResult.Mal("Administrador no encontrado."); }
        if (accesos.FirstOrDefault(x => x.Id == aId && x.Rol is PtAccesoRol.Colaborador or PtAccesoRol.Lector) is not { } a || a.VenceEl < hoy || a.TenantUser!.Status != PlatformUserStatus.Active)
        {
            return PtResult.Mal("El rol pasa a una persona de la empresa con acceso vigente; un invitado externo no puede tenerlo");
        }
        if (Clip(motivo, 500) is not string m) { return PtResult.Mal(FaltaMotivo); }
        (a.Rol, a.VenceEl, de.Activo) = (PtAccesoRol.Administrador, null, false);
        return await CerrarAdministradorAsync(q!, encargos,
            $"Rol de administrador del cliente transferido de {NombreDe(de)} a {NombreDe(a)}; {NombreDe(de)} pierde el acceso; sus invitaciones siguen vigentes y lo que envi\u00f3 queda a su nombre. Motivo: {m}", ct);
    }
}
