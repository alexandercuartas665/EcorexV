using Ecorex.Application.Common;
using Ecorex.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Ecorex.Application.PreciosTransferencia;

/// <summary>Revision de la firma y compuerta C-ARR.</summary>
public sealed partial class PtFormulariosService
{
    private async Task<(Sesion? S, string? Error)> ParaRevisarAsync(Guid encargoId, PtForm k, long version, PtRol[] roles, string quien, CancellationToken ct)
    {
        var (s, error) = await SesionAsync(encargoId, k, version, ct);
        return s is null ? (null, error) : s.Q.Es(roles) ? (s, null) : (null, $"{quien}. Usuario actual: {s.Q.RolTexto}");
    }

    private Task<(Sesion? S, string? Error)> ParaRevisarAsync(Guid encargoId, PtForm k, long version, CancellationToken ct)
        => ParaRevisarAsync(encargoId, k, version, Revisan, "Los formularios los revisan el documentador, el gerente y el socio", ct);

    public async Task<PtResult> ObservarAsync(Guid encargoId, PtForm k, long version, string campo, string? texto, CancellationToken ct = default)
    {
        var (s, error) = await ParaRevisarAsync(encargoId, k, version, ct);
        if (s is null) { return PtResult.Mal(error!); }
        if (s.F.Estado != PtFormEstado.Enviado) { return PtResult.Mal($"Solo se observa un formulario enviado: el {k} est\u00e1 {EstadoTxt(s.F)}"); }
        if (s.F.Def.Campo(campo) is not { } c || c.Tipo == PtCampoTipo.Calculo || !PtFormReglas.Visible(s.F.Def, s.F.Datos(), c)) { return PtResult.Mal("Ese campo no se puede observar"); }
        if (Clip(texto, 1000) is not string t) { return PtResult.Mal("Escriba la observaci\u00f3n"); }
        if ((await ObservacionesAsync(s.F, ct)).Any(o => o.Campo == campo && o.Estado != PtObservacionEstado.Cerrada)) { return PtResult.Mal("Ese campo ya tiene una observaci\u00f3n sin cerrar"); }
        Tocar(s);
        Observar(s, c, t);
        Anotar(s, $"{k} \u00b7 observaci\u00f3n abierta en \"{c.Nombre}\": {t}");
        return await CerrarAsync("Observaci\u00f3n abierta en el campo", ct);
    }

    private void Observar(Sesion s, PtCampo c, string texto) => db.PtFormularioObservaciones.Add(new PtFormularioObservacion
    {
        TenantId = s.E.TenantId,
        FormularioId = s.Fila.Id,
        Campo = c.Clave,
        Texto = texto,
        Por = s.Q.Yo.Nombre,
        Fecha = reloj.Ahora(),
        HuellaValor = PtFormReglas.Huella(s.F.Datos(), c),
    });

    private void Cerrar(Sesion s, PtFormularioObservacion o)
    {
        o.Estado = PtObservacionEstado.Cerrada;
        o.CerradaPor = s.Q.Yo.Nombre;
        o.CerradaEn = reloj.Ahora();
    }

    public async Task<PtResult> CerrarObservacionAsync(Guid encargoId, PtForm k, long version, string campo, CancellationToken ct = default)
    {
        var (s, error) = await ParaRevisarAsync(encargoId, k, version, ct);
        if (s is null) { return PtResult.Mal(error!); }
        if (s.F.Estado != PtFormEstado.Enviado) { return PtResult.Mal("Las observaciones se cierran con el formulario enviado"); }
        if ((await ObservacionesAsync(s.F, ct)).LastOrDefault(o => o.Campo == campo && o.Estado != PtObservacionEstado.Cerrada) is not { } o) { return PtResult.Bien("La observaci\u00f3n ya estaba cerrada"); }
        Cerrar(s, o);
        Tocar(s);
        Anotar(s, $"{k} \u00b7 observaci\u00f3n de \"{Lbl(s.F, campo)}\" cerrada");
        return await CerrarAsync("Observaci\u00f3n cerrada", ct);
    }

    public async Task<PtResult> ReabrirObservacionAsync(Guid encargoId, PtForm k, long version, string campo, CancellationToken ct = default)
    {
        var (s, error) = await ParaRevisarAsync(encargoId, k, version, Gestion, "Solo el gerente o el socio reabren una observaci\u00f3n", ct);
        if (s is null) { return PtResult.Mal(error!); }
        if (s.F.Estado != PtFormEstado.Enviado || (await ObservacionesAsync(s.F, ct)).LastOrDefault(o => o.Campo == campo && o.Estado == PtObservacionEstado.Respondida) is not { } o)
        {
            return PtResult.Mal("Solo se reabre una observaci\u00f3n respondida de un formulario enviado");
        }
        o.Estado = PtObservacionEstado.Abierta;
        Tocar(s);
        Anotar(s, $"{k} \u00b7 observaci\u00f3n de \"{Lbl(s.F, campo)}\" reabierta" + (o.SinCambio ? ": el dato no cambi\u00f3 con la respuesta" : ""));
        return await CerrarAsync("Observaci\u00f3n reabierta: devuelva el formulario para que el cliente la atienda", ct);
    }

    public async Task<PtResult> DecidirBrechaAsync(Guid encargoId, PtForm k, long version, string campo, bool admite, string? motivo, CancellationToken ct = default)
    {
        var (s, error) = await ParaRevisarAsync(encargoId, k, version, ct);
        if (s is null) { return PtResult.Mal(error!); }
        if (s.F.Estado != PtFormEstado.Enviado || s.F.Brechas.FirstOrDefault(b => b.Campo == campo && b.Estado == PtBrechaEstado.Propuesta) is not { } b)
        {
            return PtResult.Mal("Esa brecha ya fue decidida o el formulario no est\u00e1 enviado");
        }
        var c = s.F.Def.Campo(campo)!;
        var m = Clip(motivo, 500);
        if (!admite && m is null) { return PtResult.Mal("Escriba el motivo: lo ver\u00e1 el cliente"); }
        b.Estado = admite ? PtBrechaEstado.Admitida : PtBrechaEstado.Rechazada;
        b.DecididaPor = s.Q.Yo.Nombre;
        b.DecididaEn = reloj.Ahora();
        b.MotivoDecision = m;
        Tocar(s);
        if (admite)
        {
            Anotar(s, $"{k} \u00b7 brecha en \"{c.Nombre}\" admitida: el estudio sigue con esa limitaci\u00f3n a la vista");
            return await CerrarAsync("Brecha admitida: el socio la ver\u00e1 antes de aprobar C-ARR", ct);
        }
        // La observacion abre el campo cuando se devuelva el formulario. Una anterior queda reemplazada.
        foreach (var o in (await ObservacionesAsync(s.F, ct)).Where(o => o.Campo == campo && o.Estado != PtObservacionEstado.Cerrada)) { Cerrar(s, o); }
        Observar(s, c, "Brecha no admitida: " + m);
        Anotar(s, $"{k} \u00b7 brecha en \"{c.Nombre}\" no admitida: {m}");
        return await CerrarAsync("Brecha no admitida: devuelva el formulario para que el cliente adjunte el documento", ct);
    }

    public async Task<PtResult> DevolverAsync(Guid encargoId, PtForm k, long version, string? observacion, CancellationToken ct = default)
    {
        var (s, error) = await ParaRevisarAsync(encargoId, k, version, ct);
        if (s is null) { return PtResult.Mal(error!); }
        if (s.F.Estado != PtFormEstado.Enviado) { return PtResult.Mal($"El {k} est\u00e1 {EstadoTxt(s.F)}: solo se devuelve un formulario enviado"); }
        var abiertas = (await ObservacionesAsync(s.F, ct)).Where(o => o.Estado == PtObservacionEstado.Abierta).Select(o => o.Campo).Distinct().ToList();
        var nota = Clip(observacion, 800);
        if (abiertas.Count == 0 && nota is null) { return PtResult.Mal("Escriba la observaci\u00f3n: la ver\u00e1 el cliente"); }
        var fila = Tocar(s);
        fila.Estado = PtFormEstado.Devuelto;
        fila.CorreccionDesde = reloj.Hoy();
        fila.CamposCambiados = null;
        if (abiertas.Count == 0)
        {
            fila.CamposAbiertos = null;
            fila.UltimaDevolucion = nota;
            Anotar(s, $"{k} devuelto: {nota}");
        }
        else
        {
            var extra = nota is null ? "" : $". {nota}";
            fila.CamposAbiertos = string.Join(',', abiertas);
            fila.UltimaDevolucion = Clip($"Observaci\u00f3n en {abiertas.Count} campo(s): {string.Join(", ", abiertas.Select(c => Lbl(s.F, c)))}{extra}", 1000);
            Anotar(s, $"{k} devuelto con observaci\u00f3n en {abiertas.Count} campo(s): el cliente solo puede cambiar {(abiertas.Count == 1 ? "ese campo" : "esos campos")}{extra}");
        }
        await AvisarClienteAsync(s.E, k, $"{s.E.Codigo}: la firma devolvi\u00f3 el {k}", "\u00c1bralo para ver qu\u00e9 debe corregir.", ct);
        return await CerrarAsync($"{k} devuelto al cliente con la observaci\u00f3n", ct);
    }

    public async Task<PtResult> AceptarAsync(Guid encargoId, PtForm k, long version, CancellationToken ct = default)
    {
        var (s, error) = await ParaRevisarAsync(encargoId, k, version, ct);
        if (s is null) { return PtResult.Mal(error!); }
        if (s.F.Estado != PtFormEstado.Enviado) { return PtResult.Mal($"El {k} est\u00e1 {EstadoTxt(s.F)}: solo se acepta un formulario enviado"); }
        var n = (await ObservacionesAsync(s.F, ct)).Count(o => o.Estado != PtObservacionEstado.Cerrada);
        if (n > 0) { return PtResult.Mal($"No se acepta: {n} observaci\u00f3n(es) sin cerrar"); }
        if (s.F.Brechas.Where(b => b.Estado == PtBrechaEstado.Propuesta).ToList() is { Count: > 0 } prop)
        {
            return PtResult.Mal($"No se acepta todav\u00eda: decida primero la brecha que propone el cliente en {string.Join(", ", prop.Select(b => $"\"{Lbl(s.F, b.Campo)}\""))}");
        }
        if (s.F.LlegoVacio())
        {
            return PtResult.Mal(await BloqueoAsync(s, $"aceptar el {k}, que lleg\u00f3 sin nada diligenciado por el cliente (RN-PT-40)",
                $"RN-PT-40: un formulario enviado vac\u00edo no puede quedar Aceptado. El {k} lleg\u00f3 solo con el encabezado: devu\u00e9lvalo.", ct));
        }
        if (s.F.Errores() is { Count: > 0 } faltan)
        {
            var causa = PtFormReglas.NoSePuedeAceptar(s.F.Def, s.F.Datos(), faltan);
            return PtResult.Mal(await BloqueoAsync(s, $"aceptar el {k}: {causa}", $"El {k} no se acepta as\u00ed: {causa}. Devu\u00e9lvalo.", ct));
        }
        var fila = Tocar(s);
        await CerrarAvisosAsync(s.E.Id, k, ct);
        fila.Estado = PtFormEstado.Aceptado;
        fila.AceptadoEn = reloj.Ahora();
        fila.AceptadoPor = s.Q.Yo.Nombre;
        Anotar(s, $"{s.F.Def.Titulo} aceptado");
        await AdoptarCifrasAsync(s, ct);
        SiCompletos(s);
        return await CerrarConFlujosAsync(s.E, s.Q, $"{k} aceptado", null, ct);
    }

    private void SiCompletos(Sesion s)
    {
        if (!s.Ins.Completos || s.E.Estado > PtEncargoEstado.EnRecoleccion) { return; }
        s.E.Estado = PtEncargoEstado.EnValidacion;
        Anotar(s, "Insumos completos: pasa a Validaci\u00f3n (C-ARR)");
    }

    public async Task<PtResult> NoAplicaAsync(Guid encargoId, PtForm k, long version, string? motivo, CancellationToken ct = default)
    {
        var (s, error) = await ParaRevisarAsync(encargoId, k, version, Gestion, "Solo el gerente o el socio marcan un formulario como No aplica", ct);
        if (s is null) { return PtResult.Mal(error!); }
        if (s.F.Estado != PtFormEstado.Pendiente) { return PtResult.Mal($"El {k} est\u00e1 {EstadoTxt(s.F)}: solo un formulario pendiente se marca como No aplica"); }
        if (s.Ins.PorQueFijo(k) is string fijo) { return PtResult.Mal(fijo); }
        if (Clip(motivo, 500) is not string m) { return PtResult.Mal("Escriba el motivo: lo ver\u00e1 el cliente"); }
        var fila = Tocar(s);
        fila.Estado = PtFormEstado.NoAplica;
        fila.AplicaManual = true;
        fila.MotivoNoAplica = m;
        Anotar(s, $"{k} marcado No aplica: {m}");
        SiCompletos(s);
        return await CerrarConFlujosAsync(s.E, s.Q, $"{k} no aplica: no cuenta para la compuerta C-ARR", null, ct);
    }

    public async Task<PtResult> ReactivarAsync(Guid encargoId, PtForm k, long version, CancellationToken ct = default)
    {
        var (s, error) = await ParaRevisarAsync(encargoId, k, version, Gestion, "Solo el gerente o el socio reactivan un formulario", ct);
        if (s is null) { return PtResult.Mal(error!); }
        if (s.F.Estado != PtFormEstado.NoAplica) { return PtResult.Mal($"El {k} ya aplica"); }
        var fila = Tocar(s);
        fila.Estado = PtFormEstado.Pendiente;
        fila.AplicaManual = true;
        fila.MotivoNoAplica = null;
        fila.CorreccionDesde = reloj.Hoy();
        var reaprobar = ReaprobarSi(s, $"{k} reactivado");
        Anotar(s, $"{k} reactivado: vuelve a exigirse para C-ARR" + (reaprobar ? ", que requiere re-aprobaci\u00f3n" : ""));
        await AvisarClienteAsync(s.E, k, $"{s.E.Codigo}: el {k} ahora aplica", "La firma necesita que lo diligencie.", ct);
        return await CerrarRevisandoEmiAsync(s, $"{k} vuelve a aplicar: el cliente debe diligenciarlo", ct);
    }

    /// <summary>Lo que pidio el cliente sobre un formulario aceptado, respondido o no.</summary>
    private static PtPedidoDto? Pedido(PtFormVivo f)
        => f.Fila is { Estado: PtFormEstado.Aceptado, PedidoEn: DateTimeOffset en } x ? new PtPedidoDto(x.PedidoPor ?? "", en, x.PedidoMotivo ?? "", x.PedidoRespuesta) : null;

    public async Task<PtGuardado> PedirReaperturaAsync(Guid encargoId, PtForm k, long version, string? motivo, CancellationToken ct = default)
    {
        var (s, error) = await SesionAsync(encargoId, k, version, ct);
        if (s is null) { return new PtGuardado(false, error!, version); }
        PtGuardado Mal(string m) => new(false, m, version);
        if (s.Q.Acceso?.Rol != PtAccesoRol.Administrador) { return Mal("Solo el administrador de su empresa pide reabrir un formulario aceptado"); }
        if (s.F.Estado != PtFormEstado.Aceptado) { return Mal($"El {k} est\u00e1 {EstadoTxt(s.F)}: solo se pide reabrir un formulario aceptado"); }
        if (Pedido(s.F) is { Respuesta: null } ya) { return Mal($"{ya.Por} ya pidi\u00f3 reabrir este formulario: la firma a\u00fan no responde"); }
        if (Clip(motivo, 500) is not string m) { return Mal("Escriba el motivo: con \u00e9l decide la firma"); }
        var fila = Tocar(s);
        (fila.PedidoEn, fila.PedidoPor, fila.PedidoMotivo, fila.PedidoRespuesta) = (reloj.Ahora(), s.Q.Yo.Nombre, m, null);
        Anotar(s, $"El cliente pide reabrir el {k} (RN-PT-104): {m}");
        if (s.E.GerenteId is Guid g) { db.Notifications.Add(PtTareas.Aviso(s.E, g, $"{s.E.Codigo}: el cliente pide reabrir el {k}", $"{s.Q.Yo.Nombre}: {m}")); }
        var nueva = fila.Version;
        return await GuardarCambiosAsync(ct) is string mal ? Mal(mal) : new PtGuardado(true, "Pedido enviado: la firma lo responde y le avisamos", nueva);
    }

    public async Task<PtResult> NegarReaperturaAsync(Guid encargoId, PtForm k, long version, string? motivo, CancellationToken ct = default)
    {
        var (s, error) = await ParaRevisarAsync(encargoId, k, version, [PtRol.Gerente], "Solo el gerente responde el pedido de reabrir un formulario", ct);
        if (s is null) { return PtResult.Mal(error!); }
        if (Pedido(s.F) is not { Respuesta: null }) { return PtResult.Mal($"El {k} no tiene un pedido de reapertura sin responder"); }
        if (Clip(motivo, 500) is not string m) { return PtResult.Mal("Escriba el motivo: lo ver\u00e1 el cliente"); }
        Tocar(s).PedidoRespuesta = m;
        Anotar(s, $"No se reabre el {k} que pidi\u00f3 {s.Fila.PedidoPor}: {m}");
        await AvisarClienteAsync(s.E, k, $"{s.E.Codigo}: la firma no reabre el {k}", "\u00c1bralo para ver el motivo.", ct);
        return await CerrarAsync($"Pedido respondido: el {k} sigue aceptado", ct);
    }

    public async Task<PtResult> ReabrirAsync(Guid encargoId, PtForm k, long version, string? motivo, CancellationToken ct = default)
    {
        var (s, error) = await ParaRevisarAsync(encargoId, k, version, [PtRol.Gerente], "Solo el gerente reabre un formulario aceptado", ct);
        if (s is null) { return PtResult.Mal(error!); }
        if (s.F.Estado != PtFormEstado.Aceptado) { return PtResult.Mal($"El {k} est\u00e1 {EstadoTxt(s.F)}: solo se reabre un formulario aceptado"); }
        if (Clip(motivo, 500) is not string m) { return PtResult.Mal("Escriba el motivo: queda en la bit\u00e1cora y lo ver\u00e1 el cliente"); }
        var previa = await UltimaVersionAsync(s.F, ct);
        var fila = Tocar(s);
        db.PtFormularioVersiones.Add(new PtFormularioVersion
        {
            TenantId = s.E.TenantId,
            FormularioId = fila.Id,
            Numero = (previa?.Numero ?? 0) + 1,
            Motivo = PtVersionMotivo.Reabierta,
            DatosJson = fila.DatosJson,
            BrechasJson = BrechasJson(s.F).ToJsonString(),
            Nota = m,
            UserNombre = s.Q.Yo.Nombre,
            Fecha = reloj.Ahora(),
        });
        var pidio = fila is { PedidoEn: not null, PedidoRespuesta: null } ? fila.PedidoPor : null;
        (fila.PedidoEn, fila.PedidoPor, fila.PedidoMotivo, fila.PedidoRespuesta) = (null, null, null, null);
        fila.Estado = PtFormEstado.Devuelto;
        fila.CorreccionDesde = reloj.Hoy();
        fila.UltimaDevolucion = "Reabierto: " + m;
        fila.CamposAbiertos = null;
        fila.CamposCambiados = null;
        fila.AceptadoEn = null;
        fila.AceptadoPor = null;
        var reaprobar = ReaprobarSi(s, $"Reapertura de {k}: {m}");
        Anotar(s, $"{k} REABIERTO (RN-PT-104){(pidio is null ? "" : $" a pedido de {pidio}")}: {m}. La versi\u00f3n aceptada queda en el historial" + (reaprobar ? "; C-ARR requiere re-aprobaci\u00f3n" : ""));
        await AvisarClienteAsync(s.E, k, $"{s.E.Codigo}: la firma reabri\u00f3 el {k}", "\u00c1bralo para ver qu\u00e9 debe corregir.", ct);
        return await CerrarRevisandoEmiAsync(s, $"{k} reabierto" + (reaprobar ? ": C-ARR requiere re-aprobaci\u00f3n" : ""), ct);
    }

    private string? _emiSinEfecto, _amSinEfecto;

    private async Task<PtResult> CerrarRevisandoEmiAsync(Sesion s, string ok, CancellationToken ct)
    {
        var (emi, am) = (_emiSinEfecto, _amSinEfecto);
        if (emi is null && am is null) { return await CerrarAsync(ok, ct); }
        (_emiSinEfecto, _amSinEfecto) = (null, null);
        try { return await flujos.GuardarYMoverAsync(s.E.Id, s.Q.TenantUserId, null, ct, emi, emi is null ? am : null) is string error ? PtResult.Mal(error) : PtResult.Bien(ok + (emi is null ? "" : ". C-EMI vuelve a Pendiente") + (am is null ? "" : ". C-AM vuelve a Pendiente")); }
        catch (DbUpdateException) { db.SoltarRastreo(); return PtResult.Mal(Recargar); }
    }

    /// <summary>Cambio un insumo despues de aprobar el arranque o la emision: esas aprobaciones dejan de valer.</summary>
    private bool ReaprobarSi(Sesion s, string nota)
    {
        if (s.E.EmisionHuellaJson is not null && !PtEncargoTextos.SoloLectura(s.E.Estado))
        {
            // RN-PT-105.
            _emiSinEfecto = "C-EMI sin efecto: " + nota;
            (s.E.EmisionHuellaJson, s.E.Estado) = (null, PtEncargoEstado.EnRevisionCalidad);
            db.PtCompuertaEventos.Add(new PtCompuertaEvento { TenantId = s.E.TenantId, EncargoId = s.E.Id, Compuerta = PtCompuerta.EMI, Orden = db.PtCompuertaEventos.Where(x => x.EncargoId == s.E.Id && x.Compuerta == PtCompuerta.EMI).Max(x => x.Orden) + 1, Accion = PtCompuertaAccion.RequiereReaprobacion, Nota = Clip(nota, 1000), UserId = s.Q.Yo.UserId, UserNombre = s.Q.Yo.Nombre, Fecha = reloj.Ahora() });
            Anotar(s, $"C-EMI vuelve a Pendiente (RN-PT-105): {nota}");
            if (s.E.SocioId is Guid socio) { db.Notifications.Add(PtTareas.Aviso(s.E, socio, $"{s.E.Codigo}: hay que volver a aprobar la emisi\u00f3n", $"La aprobaci\u00f3n C-EMI qued\u00f3 sin efecto: {nota}.")); }
        }
        if (s.F.Clave == PtForm.F6 && s.Ins.AmAprobada)
        {
            _amSinEfecto = "C-AM sin efecto: " + nota;
            db.PtCompuertaEventos.Add(new PtCompuertaEvento { TenantId = s.E.TenantId, EncargoId = s.E.Id, Compuerta = PtCompuerta.AM, Orden = s.Ins.Am[^1].Orden + 1, Accion = PtCompuertaAccion.RequiereReaprobacion, Nota = Clip(nota, 1000), UserId = s.Q.Yo.UserId, UserNombre = s.Q.Yo.Nombre, Fecha = reloj.Ahora() });
            Anotar(s, $"C-AM vuelve a Pendiente: {nota}");
        }
        if (!s.Ins.ArrAprobada) { return false; }
        Decidir(s.E, s.Ins, s.Q, PtCompuertaAccion.RequiereReaprobacion, nota);
        return true;
    }

    // ============================================== C-ARR ==============================================

    private void Decidir(PtEncargo e, PtInsumos ins, Quien q, PtCompuertaAccion accion, string? nota)
    {
        var ev = new PtCompuertaEvento
        {
            TenantId = e.TenantId,
            EncargoId = e.Id,
            Compuerta = PtCompuerta.ARR,
            Orden = (ins.UltimoArr?.Orden ?? 0) + 1,
            Accion = accion,
            Nota = Clip(nota, 1000),
            UserId = q.Yo.UserId,
            UserNombre = q.Yo.Nombre,
            Fecha = reloj.Ahora(),
        };
        db.PtCompuertaEventos.Add(ev);
        ins.Arr.Add(ev);
    }

    private sealed record Decision(PtEncargo E, Quien Q, PtInsumos Ins);

    private async Task<(Decision? D, string? Error)> ParaDecidirAsync(Guid encargoId, CancellationToken ct)
    {
        db.SoltarRastreo();
        var e = await db.PtEncargos.FirstOrDefaultAsync(x => x.Id == encargoId, ct);
        if (e is null || await QuienAsync(e.ClienteId, ct) is not { } q) { return (null, "Encargo no encontrado."); }
        if (!q.Es(PtRol.Socio)) { return (null, $"Solo el socio decide la compuerta C-ARR. Usuario actual: {q.RolTexto}"); }
        if (e.SocioId is null) { return (null, "Asigne primero el socio del encargo"); }
        if (e.SocioId != q.TenantUserId)
        {
            var socio = await db.TenantUsers.AsNoTracking().Where(u => u.Id == e.SocioId).Select(u => u.PlatformUser!.DisplayName ?? u.Email).FirstOrDefaultAsync(ct);
            return (null, $"Solo {socio}, socio de este encargo, decide C-ARR");
        }
        return NoEditable(e) is string cerrado ? (null, cerrado) : (new Decision(e, q, (await PtInsumos.CargarAsync(db, encargoId, false, ct))!), null);
    }

    public async Task<PtResult> AprobarArrAsync(Guid encargoId, long version, bool conBrechas, CancellationToken ct = default)
    {
        var (d, error) = await ParaDecidirAsync(encargoId, ct);
        if (d is null) { return PtResult.Mal(error!); }
        var (e, q, ins) = d;
        if (ins.ArrAprobada) { return PtResult.Bien($"C-ARR ya fue aprobada por {ins.UltimoArr!.UserNombre}"); } // doble clic
        if (e.Version != version) { return PtResult.Mal(Recargar); }
        if (!ins.Completos)
        {
            return PtResult.Mal($"C-ARR bloqueada: {string.Join(", ", ins.SinAceptar.Select(f => $"{f.Clave} {EstadoTxt(f)}"))}. Sin los formularios aceptados no hay arranque");
        }
        if (ins.SinContenido is { Count: > 0 } sin)
        {
            var lista = string.Join(", ", sin.Select(f => f.Clave));
            PtRecalculo.Anotar(db, e, q.Yo, reloj.Ahora(), $"Intento bloqueado: C-ARR con {lista} aceptado(s) sin lo obligatorio diligenciado (RN-PT-40)");
            await GuardarCambiosAsync(ct);
            return PtResult.Mal($"C-ARR bloqueada: {lista} figura(n) aceptado(s) sin lo obligatorio diligenciado. Un formulario con solo el encabezado no da arranque (RN-PT-40).");
        }
        if (ins.FaltaArr() is string falta) { return PtResult.Mal($"C-ARR bloqueada: {falta}"); }
        var brechas = ins.Admitidas;
        if (brechas.Count > 0 && !conBrechas) { return PtResult.Mal($"Hay {brechas.Count} brecha(s) admitida(s): rev\u00edselas antes de aprobar"); }
        var texto = brechas.Count == 0 ? "" : $" con {brechas.Count} brecha(s) admitida(s) a la vista: {string.Join("; ", brechas.Select(b => $"{b.Form.Clave} \u00b7 {Lbl(b.Form, b.Brecha.Campo)}"))}";
        Decidir(e, ins, q, PtCompuertaAccion.Aprobada, texto.Length == 0 ? null : "Aprobada" + texto);
        if (e.Estado < PtEncargoEstado.ArranqueAprobado) { e.Estado = PtEncargoEstado.ArranqueAprobado; }
        PtRecalculo.Anotar(db, e, q.Yo, reloj.Ahora(), $"Compuerta C-ARR aprobada{texto}: arranque aprobado");
        return await CerrarConFlujosAsync(e, q, "C-ARR aprobada: el encargo queda en Arranque aprobado", null, ct);
    }

    public async Task<PtResult> RevertirArrAsync(Guid encargoId, long version, string? motivo, CancellationToken ct = default)
    {
        var (d, error) = await ParaDecidirAsync(encargoId, ct);
        if (d is null) { return PtResult.Mal(error!); }
        var (e, q, ins) = d;
        if (!ins.ArrAprobada) { return PtResult.Mal("C-ARR no est\u00e1 aprobada: no hay nada que revertir"); }
        if (e.Version != version) { return PtResult.Mal(Recargar); }
        if (e.Estado >= PtEncargoEstado.EmisionAprobada) { return PtResult.Mal("La emisi\u00f3n ya est\u00e1 aprobada: C-ARR no se revierte"); }
        if (Clip(motivo, 500) is not string m) { return PtResult.Mal("Escriba el motivo: queda en la bit\u00e1cora y en las tareas"); }
        Decidir(e, ins, q, PtCompuertaAccion.Revertida, m);
        e.Estado = PtEncargoEstado.EnValidacion;
        PtRecalculo.Anotar(db, e, q.Yo, reloj.Ahora(), $"Compuerta C-ARR REVERTIDA (RN-PT-105): {m}. La aprobaci\u00f3n original queda en el historial; las tareas vuelven a \"{PtKitService.Columnas[2]}\"");
        return await CerrarConFlujosAsync(e, q, "C-ARR vuelve a Pendiente; nada se borr\u00f3", "C-ARR revertida: " + m, ct);
    }
}
