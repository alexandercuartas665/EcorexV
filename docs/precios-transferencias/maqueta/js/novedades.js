/* Novedades: suspender, reanudar, cancelar y deshacer la cancelacion de un encargo.
   Paquete HISTORIAS-NOVEDADES.md, grupo A (NV-A01 a NV-A04). Reglas [PROPUESTA] RN-PT-100 a 103.
   Principios: nada se borra (P2), motivo obligatorio (P3), impacto antes de confirmar (P4),
   compensar flujos y tareas (P6), lo legal sigue corriendo (P8), reanudar sin rafaga (P10). */
(function () {
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT;

  function progsDe(e) { return M.PROGS.filter(function (p) { return p.encId === e.id; }); }
  function tareasDe(e) { return M.TAREAS.filter(function (t) { return t.encId === e.id; }); }
  function esSocio() { return M.ME.rol === 'T-SOC'; }
  function dias(a, b) { return Math.round((M.parseIso(b) - M.parseIso(a)) / 86400000); }

  /* Botones y marca en la cabecera de la ficha */
  M.novBtns = function (e) {
    if (e.borrador || e.presentado) { return ''; }
    var lat = e.lateral;
    if (!lat) { return '<button class="btn btn-sm" data-act="novSusp" id="nv-susp">' + I('clock') + 'Suspender</button><button class="btn btn-sm" data-act="novCanc" id="nv-canc">' + I('x') + 'Cancelar encargo</button>'; }
    if (lat.estado === 'Suspendido') { return '<button class="btn btn-sm btn-primary" data-act="novReanudar" id="nv-rean">' + I('zap') + 'Reanudar</button><button class="btn btn-sm" data-act="novCanc" id="nv-canc">' + I('x') + 'Cancelar encargo</button>'; }
    return '<button class="btn btn-sm btn-primary" data-act="novDeshacer" id="nv-desh">' + I('history') + 'Deshacer cancelaci\u00f3n</button>';
  };
  M.novPill = function (e) {
    if (!e.lateral) { return ''; }
    var cl = M.ME.cara === 'cliente', l = e.lateral;
    var txt = cl ? (l.estado === 'Suspendido' ? 'Encargo suspendido: comun\u00edquese con la firma' : 'Encargo cancelado') : l.estado + ' desde ' + M.fd(M.parseIso(l.f)) + ' \u00b7 ' + l.motivo;
    return '<span class="pill ' + (l.estado === 'Suspendido' ? 't-amber' : 't-red') + '" id="nv-pill">' + h(txt) + '</span>';
  };
  M.novBloqueo = function (e) { return e && e.lateral ? 'el encargo est\u00e1 ' + e.lateral.estado.toLowerCase() + ' (' + e.lateral.motivo + ')' : ''; };

  /* Modal comun: impacto + motivo obligatorio */
  function modalMotivo(titulo, impacto, okId, okTxt, okAct) {
    M.modal('<div class="modal-head"><h3>' + titulo + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' +
      '<div class="src-box" id="nv-impacto">' + impacto + '</div>' +
      '<div class="fld" style="margin-top:12px"><label>Motivo (obligatorio, queda en la bit\u00e1cora)</label><textarea class="in" id="nv-motivo" rows="2"></textarea></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="' + okAct + '" id="' + okId + '">' + okTxt + '</button></div>', 'md');
  }
  function motivo() { var v = (M.$('#nv-motivo') || {}).value || ''; v = v.trim(); if (!v) { M.toast('Escriba el motivo: toda marcha atr\u00e1s queda explicada'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; } return v; }
  function soloSocio() { if (!esSocio()) { M.toast('Solo la socia del encargo puede hacerlo'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; } return true; }

  /* NV-A01: suspender */
  ACT.novSusp = function () {
    var e = M.F.e; if (!soloSocio()) { return; }
    var pa = progsDe(e).filter(function (p) { return p.activa && p.estado === 'Programada'; }).length, ta = tareasDe(e).filter(function (t) { return !t.hecho; }).length;
    modalMotivo('Suspender ' + e.codigo, '<b>Se pausar\u00e1n ' + pa + ' programaci\u00f3n(es)</b> y se congelar\u00e1n <b>' + ta + ' tarea(s)</b> del tablero. Nada se borra. El cliente ver\u00e1 "Encargo suspendido". <b>El vencimiento legal sigue corriendo</b> (' + M.fd(e.vence) + ').', 'nv-susp-ok', I('clock') + 'Suspender', 'novSuspOk');
  };
  ACT.novSuspOk = function () {
    var e = M.F.e, m = motivo(); if (!m) { return; }
    var ps = progsDe(e).filter(function (p) { return p.activa && p.estado === 'Programada'; });
    ps.forEach(function (p) { p.activa = false; p.nvSusp = true; });
    tareasDe(e).forEach(function (t) { if (!t.hecho) { t.congelada = true; } });
    e.lateral = { estado: 'Suspendido', motivo: m, f: M.iso(M.TODAY), u: M.ME.id, etapa: e.etapa };
    M.log(e, 'Encargo SUSPENDIDO (RN-PT-100): ' + m + '. ' + ps.length + ' programaci\u00f3n(es) pausadas; tareas congeladas');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Encargo suspendido; nada se borr\u00f3');
  };

  /* NV-A02: reanudar sin rafaga */
  ACT.novReanudar = function () {
    var e = M.F.e; if (!soloSocio()) { return; }
    var ps = progsDe(e).filter(function (p) { return p.nvSusp; });
    var venc = ps.filter(function (p) { return M.disparoDe(p) <= M.TODAY; });
    ps.forEach(function (p) { p.nvSusp = false; if (M.disparoDe(p) <= M.TODAY) { p.nvPend = true; } else { p.activa = true; } });
    tareasDe(e).forEach(function (t) { t.congelada = false; });
    var d = dias(e.lateral.f, M.iso(M.TODAY));
    M.log(e, 'Encargo REANUDADO (RN-PT-101) tras ' + d + ' d\u00eda(s); vuelve a "' + e.lateral.etapa + '". ' + venc.length + ' programaci\u00f3n(es) vencidas en la suspensi\u00f3n quedan para revisar una por una');
    e.etapa = e.lateral.etapa; e.lateral = null; e.sem = M.L.semaforo(e);
    M.persist(); M.refreshFicha();
    if (venc.length) { M.novPendientes(e); } else { M.toast('Encargo reanudado en la misma etapa'); }
  };
  M.novPendientes = function (e) {
    var ps = progsDe(e).filter(function (p) { return p.nvPend; });
    if (!ps.length) { M.closeModal(); M.toast('Revisi\u00f3n terminada'); return; }
    var rows = ps.map(function (p) { return '<div class="obl-row" data-pid="' + p.id + '"><span class="k">' + h(p.flujo) + '</span><span>Deb\u00eda dispararse el ' + M.fd(M.disparoDe(p)) + '</span><span class="sp"></span><button class="btn btn-sm btn-primary" data-act="novDisp" data-id="' + p.id + '">Disparar ahora</button><button class="btn btn-sm" data-act="novOmit" data-id="' + p.id + '">Omitir</button></div>'; }).join('');
    M.$$('.modal-bg').forEach(function (b) { if (b.querySelector('#nv-pend')) { b.remove(); } });
    M.modal('<div class="modal-head"><h3>Programaciones vencidas durante la suspensi\u00f3n</h3></div><div class="modal-body" id="nv-pend"><p class="muted" style="margin:0 0 10px">No se disparan solas ni en r\u00e1faga: decida una por una (P10).</p>' + rows + '</div>', 'md');
  };
  function prog(el) { var id = el.getAttribute('data-id'); return M.PROGS.filter(function (p) { return p.id === id; })[0]; }
  ACT.novDisp = function (el) {
    var p = prog(el), e = M.enc(p.encId); p.nvPend = false; p.activa = true;
    if (p.estado === 'Programada') { M.disparar(p, true); }
    M.log(e, 'Programaci\u00f3n ' + p.flujo + ' disparada al reanudar (disparo tard\u00edo)'); M.persist(); M.novPendientes(e); M.refreshFicha();
  };
  ACT.novOmit = function (el) {
    var p = prog(el), e = M.enc(p.encId); p.nvPend = false; p.activa = false; p.estado = 'Omitida';
    M.log(e, 'Programaci\u00f3n ' + p.flujo + ' omitida al reanudar'); M.persist(); M.novPendientes(e); M.refreshFicha();
  };

  /* NV-A03: cancelar con impacto */
  ACT.novCanc = function () {
    var e = M.F.e; if (!soloSocio()) { return; }
    var ps = progsDe(e).filter(function (p) { return p.estado === 'Programada'; }).length, ta = tareasDe(e).filter(function (t) { return !t.hecho; }).length;
    var inv = (M.INVIT || []).filter(function (x) { return x.clienteId === e.clienteId && x.estado !== 'Revocada'; }).length;
    modalMotivo('Cancelar ' + e.codigo, 'Esto es lo que se afectar\u00e1:<ul style="margin:6px 0 0 18px"><li><b>' + ps + '</b> programaci\u00f3n(es) se detienen</li><li><b>' + ta + '</b> tarea(s) abiertas se cierran como "Cancelada" (no se borran)</li><li><b>' + inv + '</b> invitaci\u00f3n(es) del portal se revocan</li><li>Archivos y papeles se conservan por el t\u00e9rmino de conservaci\u00f3n</li><li>Avance ejecutado para facturar: <b>' + (e.avance || 0) + ' %</b> (etapa "' + h(e.etapa) + '")</li></ul><div style="margin-top:6px">Se puede deshacer durante 30 d\u00edas.</div>', 'nv-canc-ok', I('x') + 'Cancelar encargo', 'novCancOk');
  };
  ACT.novCancOk = function () {
    var e = M.F.e, m = motivo(); if (!m) { return; }
    var prev = e.lateral ? e.lateral.etapa : e.etapa, ps = [], ts = [], iv = [];
    progsDe(e).forEach(function (p) { if (p.estado === 'Programada' || p.nvSusp) { ps.push({ id: p.id, activa: p.activa || !!p.nvSusp }); p.activa = false; p.nvSusp = false; p.estado = 'Cancelada'; } });
    tareasDe(e).forEach(function (t) { if (!t.hecho) { ts.push(t.id); t.cancelada = true; t.congelada = false; } });
    (M.INVIT || []).forEach(function (x) { if (x.clienteId === e.clienteId && x.estado !== 'Revocada') { iv.push({ id: x.id, estado: x.estado }); x.estado = 'Revocada'; } });
    e.lateral = { estado: 'Cancelado', motivo: m, f: M.iso(M.TODAY), u: M.ME.id, etapa: prev, deshacer: { progs: ps, tareas: ts, invit: iv }, avance: e.avance || 0 };
    M.log(e, 'Encargo CANCELADO (RN-PT-102): ' + m + '. ' + ps.length + ' programaci\u00f3n(es) detenidas, ' + ts.length + ' tarea(s) cerradas como Cancelada, ' + iv.length + ' invitaci\u00f3n(es) revocadas. Avance para facturar: ' + (e.avance || 0) + ' %');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Encargo cancelado; se puede deshacer durante 30 d\u00edas');
  };

  /* NV-A04: deshacer la cancelacion (30 dias) */
  ACT.novDeshacer = function () {
    var e = M.F.e; if (!soloSocio()) { return; }
    var d = dias(e.lateral.f, M.iso(M.TODAY));
    if (d > 30) { M.toast('Pasaron ' + d + ' d\u00edas: ya no se puede deshacer. Clone el encargo en uno nuevo'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    var u = e.lateral.deshacer;
    u.progs.forEach(function (x) { var p = M.PROGS.filter(function (q) { return q.id === x.id; })[0]; p.estado = 'Programada'; p.activa = false; p.nvRevisar = true; });
    u.tareas.forEach(function (id) { var t = M.tarea(id); if (t) { t.cancelada = false; } });
    M.log(e, 'Cancelaci\u00f3n DESHECHA (RN-PT-103) a los ' + d + ' d\u00eda(s); vuelve a "' + e.lateral.etapa + '". ' + u.tareas.length + ' tarea(s) reabiertas; ' + u.progs.length + ' programaci\u00f3n(es) quedan pausadas para revisar; las invitaciones revocadas no reviven solas');
    e.etapa = e.lateral.etapa; e.lateral = null; e.sem = M.L.semaforo(e);
    M.persist(); M.refreshFicha(); M.toast('Cancelaci\u00f3n deshecha; revise las programaciones pausadas');
  };
})();
