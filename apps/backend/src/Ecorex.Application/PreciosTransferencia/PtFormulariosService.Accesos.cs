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
        var invitadas = await db.PtInvitaciones.AsNoTracking().Where(i => i.EncargoId == encargoId && i.AccesoId == null && i.AnuladaEn == null).ToListAsync(ct);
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

        // Una por correo y encargo: si la anterior se anulo, se vuelve a usar.
        var previa = await db.PtInvitaciones.FirstOrDefaultAsync(i => i.EncargoId == encargoId && i.Correo == correo, ct);
        if (previa is { AccesoId: null, AnuladaEn: null }) { return PtResult.Mal($"{correo} ya est\u00e1 invitado a este encargo"); }
        var ya = await db.PtAccesos.Include(a => a.Formularios).Include(a => a.TenantUser).FirstOrDefaultAsync(a => a.ClienteId == e.ClienteId && a.TenantUser!.Email.ToLower() == correo, ct);
        string texto, ok;
        if (ya is { Activo: false } && ya.TenantUser!.Status == PlatformUserStatus.Active && (datos.Hasta is not null || !(ya.TenantUser.AccessExpiresAt < reloj.Ahora())))
        {
            // Se le habia quitado el acceso y conserva su cuenta: vuelve a entrar, solo con lo que se le da ahora.
            db.PtAccesoFormularios.RemoveRange(ya.Formularios.Where(f => f.EncargoId != encargoId));
            PonerSecciones(ya, encargoId, formularios);
            (ya.Activo, ya.Rol, ya.VenceEl) = (true, rol, datos.Hasta);
            if (datos.Hasta is DateOnly fin) { CorrerCierre(ya, fin); }
            texto = $"{q.Yo.Nombre} devolvi\u00f3 el acceso a {nombre} ({(datos.Externo ? "externo" : "colaborador")}{(datos.Hasta is DateOnly fh ? $" hasta el {fh:dd/MM/yyyy}" : "")}) con las secciones {lista}";
            ok = $"{nombre} vuelve a entrar a este encargo con la cuenta que ya ten\u00eda";
        }
        else if (ya is { Activo: true })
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
            var i = previa;
            if (i is null) { db.PtInvitaciones.Add(i = new PtInvitacion { TenantId = e.TenantId, ClienteId = e.ClienteId, EncargoId = encargoId, Correo = correo }); }
            (i.Nombre, i.Rol, i.Formularios, i.VenceEl) = (nombre, rol, string.Join(',', formularios), datos.Hasta);
            (i.InvitadaPorTenantUserId, i.InvitadaPor, i.Fecha, i.AnuladaEn, i.AccesoId) = (q.TenantUserId!.Value, q.Yo.Nombre, reloj.Ahora(), null, null);
            texto = $"{q.Yo.Nombre} invit\u00f3 a {nombre} ({(datos.Externo ? "externo" : "colaborador")}{(datos.Hasta is DateOnly f ? $" hasta el {f:dd/MM/yyyy}" : "")}) a este encargo con las secciones {lista}";
            ok = $"Invitaci\u00f3n de {nombre} registrada. Todav\u00eda no puede entrar: falta habilitar el env\u00edo de la invitaci\u00f3n por correo";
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
        CorrerCierre(a, h);
        var ids = a.Formularios.Select(f => f.EncargoId).Distinct().ToList();
        var nombre = NombreDe(a);
        foreach (var e in await db.PtEncargos.Where(x => ids.Contains(x.Id)).ToListAsync(ct))
        {
            PtRecalculo.Anotar(db, e, q.Yo, reloj.Ahora(), $"Acceso de {nombre} (invitado externo) renovado hasta el {h:dd/MM/yyyy} por {q.Yo.Nombre} (RN-PT-98)");
        }
        return await GuardarCambiosAsync(ct) is null ? PtResult.Bien($"Acceso renovado hasta el {h:dd/MM/yyyy}") : PtResult.Mal("Otra persona cambi\u00f3 el encargo al mismo tiempo: vuelva a intentarlo");
    }

    /// <summary>La cuenta puede tener su propio cierre (ADR-0270); si es anterior, se corre con el acceso.</summary>
    private static void CorrerCierre(PtAcceso a, DateOnly hasta)
    {
        var fin = PtZona.Fin(hasta).AddMinutes(1);
        if (a.TenantUser!.AccessExpiresAt < fin) { a.TenantUser.AccessExpiresAt = fin; }
    }

    private void PonerSecciones(PtAcceso a, Guid encargoId, IReadOnlyCollection<PtForm> formularios)
    {
        var suyas = a.Formularios.Where(f => f.EncargoId == encargoId).ToList();
        db.PtAccesoFormularios.RemoveRange(suyas.Where(f => !formularios.Contains(f.Formulario)));
        db.PtAccesoFormularios.AddRange(formularios.Except(suyas.Select(f => f.Formulario)).Select(k => new PtAccesoFormulario { TenantId = a.TenantId, AccesoId = a.Id, EncargoId = encargoId, Formulario = k }));
    }

    /// <summary>Una persona de "Mi equipo" que el administrador puede cambiar: una invitacion en pie o un acceso a este encargo que no sea de administrador.</summary>
    private async Task<(string? Error, PtEncargo? E, Quien? Q, PtInvitacion? I, PtAcceso? A)> PersonaAsync(Guid encargoId, Guid id, bool invitada, CancellationToken ct)
    {
        db.SoltarRastreo();
        var e = await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == encargoId, ct);
        if (e is null || await QuienAsync(e.ClienteId, ct) is not { } q || (q.EsCliente && !q.Entra(e.Id))) { return ("Encargo no encontrado.", null, null, null, null); }
        if (q.Acceso?.Rol != PtAccesoRol.Administrador) { return ("Solo el administrador de la empresa cambia los accesos de su equipo", null, null, null, null); }
        var i = invitada ? await db.PtInvitaciones.FirstOrDefaultAsync(x => x.Id == id && x.EncargoId == encargoId && x.AccesoId == null && x.AnuladaEn == null, ct) : null;
        var a = invitada ? null : await db.PtAccesos.Include(x => x.Formularios).Include(x => x.TenantUser!.PlatformUser).FirstOrDefaultAsync(x => x.Id == id && x.ClienteId == e.ClienteId && x.Activo, ct);
        if (a is { Rol: PtAccesoRol.Administrador }) { return ("El administrador lo cambia la firma: p\u00eddaselo a su gerente", null, null, null, null); }
        var esta = i is not null || a is { Rol: PtAccesoRol.Lector } || a?.Formularios.Any(f => f.EncargoId == encargoId) == true;
        return esta ? (null, e, q, i, a) : ("Persona no encontrada: actualice la lista.", null, null, null, null);
    }

    private async Task<PtResult> CerrarPersonaAsync(PtEncargo e, Quien q, string texto, string ok, CancellationToken ct)
    {
        PtRecalculo.Anotar(db, e, q.Yo, reloj.Ahora(), texto);
        if (e.GerenteId is Guid g) { db.Notifications.Add(PtTareas.Aviso(e, g, $"{e.Codigo}: el cliente cambi\u00f3 los accesos de su equipo", texto)); }
        return await GuardarCambiosAsync(ct) is null ? PtResult.Bien(ok) : PtResult.Mal("Otra persona cambi\u00f3 el encargo al mismo tiempo: vuelva a intentarlo");
    }

    public async Task<PtResult> QuitarAccesoAsync(Guid encargoId, Guid id, bool invitada, CancellationToken ct = default)
    {
        // Tambien con el encargo cerrado: retirar a alguien no toca el expediente.
        var (error, e, q, i, a) = await PersonaAsync(encargoId, id, invitada, ct);
        if (error is not null) { return PtResult.Mal(error); }
        if (i is not null)
        {
            i.AnuladaEn = reloj.Ahora();
            return await CerrarPersonaAsync(e!, q!, $"{q!.Yo.Nombre} anul\u00f3 la invitaci\u00f3n de {i.Nombre} ({i.Correo})", $"Invitaci\u00f3n de {i.Nombre} anulada", ct);
        }
        var nombre = NombreDe(a!);
        // Con otro encargo del cliente conserva el acceso alli; sin ninguno, deja de entrar.
        if (a!.Formularios.Any(f => f.EncargoId != encargoId)) { PonerSecciones(a, encargoId, []); } else { a.Activo = false; }
        return await CerrarPersonaAsync(e!, q!, $"{q!.Yo.Nombre} quit\u00f3 a {nombre} ({PtFormTextos.Acceso(a.Rol).ToLowerInvariant()}) el acceso; lo que envi\u00f3 queda a su nombre", $"{nombre} ya no entra a este encargo", ct);
    }

    public async Task<PtResult> CambiarSeccionesAsync(Guid encargoId, Guid id, bool invitada, IReadOnlyCollection<PtForm> formularios, CancellationToken ct = default)
    {
        var (error, e, q, i, a) = await PersonaAsync(encargoId, id, invitada, ct);
        if (error is not null) { return PtResult.Mal(error); }
        if (NoEditable(e!) is string cerrado) { return PtResult.Mal(cerrado); }
        if (a?.Rol == PtAccesoRol.Lector) { return PtResult.Mal("Esta persona solo consulta: no tiene secciones"); }
        var ins = (await PtInsumos.CargarAsync(db, encargoId, false, ct))!;
        var antes = (i is not null ? i.Formularios.Split(',').Select(Enum.Parse<PtForm>) : a!.Formularios.Where(f => f.EncargoId == encargoId).Select(f => f.Formulario)).Order().ToList();
        var elegidos = formularios.Distinct().Where(k => Enum.IsDefined(k) && ins.De(k).Aplica).ToList();
        if (elegidos.Count == 0) { return PtResult.Mal("Elija al menos una secci\u00f3n"); }
        // Lo que hoy no aplica no se ofrece en pantalla: si ya lo tenia, lo conserva.
        var nuevas = elegidos.Concat(antes.Where(k => !ins.De(k).Aplica)).Order().ToList();
        if (antes.SequenceEqual(nuevas)) { return PtResult.Bien("Sin cambios"); }
        if (i is not null) { i.Formularios = string.Join(',', nuevas); } else { PonerSecciones(a!, encargoId, nuevas); }
        var nombre = i?.Nombre ?? NombreDe(a!);
        return await CerrarPersonaAsync(e!, q!, $"{q!.Yo.Nombre} cambi\u00f3 las secciones de {nombre}: {string.Join(", ", antes)} -> {string.Join(", ", nuevas)}", $"Secciones de {nombre} actualizadas", ct);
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
