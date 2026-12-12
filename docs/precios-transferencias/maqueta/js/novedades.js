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
    var cer = M.novCerrarBtn(e);
    if (e.borrador || (e.lateral && e.lateral.estado === 'Cerrado')) { return ''; }
    if (e.presentado) { return cer; }
    var lat = e.lateral;
    if (!lat) { return cer + M.novArrBtn(e) + M.novVerBtn(e) + '<button class="btn btn-sm" data-act="novSusp" id="nv-susp">' + I('clock') + 'Suspender</button><button class="btn btn-sm" data-act="novCanc" id="nv-canc">' + I('x') + 'Cancelar encargo</button>'; }
    if (lat.estado === 'Suspendido') { return '<button class="btn btn-sm btn-primary" data-act="novReanudar" id="nv-rean">' + I('zap') + 'Reanudar</button><button class="btn btn-sm" data-act="novCanc" id="nv-canc">' + I('x') + 'Cancelar encargo</button>'; }
    return '<button class="btn btn-sm btn-primary" data-act="novDeshacer" id="nv-desh">' + I('history') + 'Deshacer cancelaci\u00f3n</button>';
  };
  M.novPill = function (e) {
    if (!e.lateral) { return ''; }
    var cl = M.ME.cara === 'cliente', l = e.lateral;
    var txt = cl ? (l.estado === 'Cerrado' ? 'Encargo cerrado: acceso hasta ' + l.finAcceso : l.estado === 'Suspendido' ? 'Encargo suspendido: comun\u00edquese con la firma' : 'Encargo cancelado') : l.estado + ' desde ' + M.fd(M.parseIso(l.f)) + ' \u00b7 ' + l.motivo;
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
  /* NV-A05: una sola obligacion pasa a No aplica (con soporte y aprobacion de la socia) y vuelve */
  M.novOblBtn = function (e, k) {
    if (M.ME.cara !== 'firma' || e.borrador || e.lateral) { return ''; }
    var na = (e.noAplica || {})[k], st = e.oblEstado[k] || {};
    if (na && na.ok) { return '<button class="btn btn-sm" data-act="novNaRev" data-k="' + k + '" id="nv-narev-' + k + '">Revertir</button>'; }
    if (na) { return '<button class="btn btn-sm btn-primary" data-act="novNaApr" data-k="' + k + '" id="nv-naapr-' + k + '">Aprobar No aplica</button>'; }
    if (e.alcance[k] && st.estado === 'Pendiente') { return '<button class="btn btn-sm" data-act="novNa" data-k="' + k + '" id="nv-na-' + k + '">No aplica</button>'; }
    return '';
  };
  ACT.novNa = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k');
    M.modal('<div class="modal-head"><h3>' + M.OBL_CORTO[k] + ': marcar No aplica</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' +
      '<div class="src-box" id="nv-impacto">Solo cambia esta obligaci\u00f3n: su programaci\u00f3n se cancela y sus tareas se cierran como Cancelada. Las dem\u00e1s obligaciones no cambian. Requiere soporte y aprobaci\u00f3n de la socia.</div>' +
      '<div class="fld" style="margin-top:12px"><label>Soporte (obligatorio)</label><input class="in" id="nv-soporte" placeholder="Ej.: carta del grupo.pdf"></div>' +
      '<div class="fld"><label>Motivo (obligatorio)</label><textarea class="in" id="nv-motivo" rows="2"></textarea></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="novNaOk" data-k="' + k + '" id="nv-na-ok">Pedir aprobaci\u00f3n</button></div>', 'md');
  };
  ACT.novNaOk = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), sop = (M.$('#nv-soporte').value || '').trim();
    if (!sop) { M.toast('Adjunte el soporte: sin \u00e9l no se marca No aplica'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    var m = motivo(); if (!m) { return; }
    e.noAplica = e.noAplica || {}; e.noAplica[k] = { ok: false, soporte: sop, motivo: m, u: M.ME.id, f: M.iso(M.TODAY) };
    M.log(e, M.OBL_CORTO[k] + ': se pide marcar No aplica (RN-PT-108). Soporte: ' + sop + '. ' + m);
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Pedido enviado a la socia');
  };
  ACT.novNaApr = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'); if (!soloSocio()) { return; }
    var na = e.noAplica[k], ps = [], ts = [];
    M.PROGS.forEach(function (p) { if (p.encId === e.id && p.obl === k && p.estado !== 'Cumplida') { ps.push({ id: p.id, estado: p.estado }); p.estado = 'Cancelada'; p.activa = false; } });
    M.TAREAS.forEach(function (t) { if (t.encId === e.id && t.obl === k && !t.hecho) { ts.push(t.id); t.cancelada = true; } });
    na.ok = true; na.prev = { progs: ps, tareas: ts, estado: e.oblEstado[k].estado }; e.oblEstado[k].estado = 'No aplica';
    M.log(e, M.OBL_CORTO[k] + ' en No aplica, aprobado por ' + M.ME.nombre + ' (soporte ' + na.soporte + '). ' + ps.length + ' programaci\u00f3n(es) canceladas, ' + ts.length + ' tarea(s) cerradas');
    M.persist(); M.refreshFicha(); M.toast(M.OBL_CORTO[k] + ' en No aplica; las dem\u00e1s obligaciones no cambian');
  };
  ACT.novNaRev = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), na = e.noAplica[k];
    na.prev.progs.forEach(function (x) { var p = M.PROGS.filter(function (q) { return q.id === x.id; })[0]; p.estado = x.estado; p.activa = false; p.nvRevisar = true; });
    na.prev.tareas.forEach(function (id) { var t = M.tarea(id); if (t) { t.cancelada = false; } });
    e.oblEstado[k].estado = na.prev.estado; delete e.noAplica[k];
    M.log(e, M.OBL_CORTO[k] + ' vuelve a ' + e.oblEstado[k].estado + ' (reversa de No aplica); la programaci\u00f3n queda pausada para revisar');
    M.persist(); M.refreshFicha(); M.toast(M.OBL_CORTO[k] + ' vuelve a Pendiente; revise su programaci\u00f3n');
  };

  /* NV-A06: cerrar y entregar el expediente a un cliente que se retira */
  M.novCerrarBtn = function (e) {
    if (M.ME.cara !== 'firma' || (e.lateral && e.lateral.estado !== 'Suspendido')) { return ''; }
    return (e.presentado || (e.doc && e.doc.pub)) ? '<button class="btn btn-sm" data-act="novCerrar" id="nv-cerrar">' + I('download') + 'Cerrar y entregar expediente</button>' : '';
  };
  ACT.novCerrar = function () {
    var e = M.F.e; if (!soloSocio()) { return; }
    var acu = ['DI', 'IL', 'IM', 'CBC'].filter(function (k) { return (e.oblEstado[k] || {}).acuse; });
    var fin = M.iso(M.addDays(M.TODAY, 30));
    M.modal('<div class="modal-head"><h3>Cerrar ' + e.codigo + ' y entregar el expediente</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' +
      '<div class="src-box" id="nv-paquete"><b>El paquete lleva:</b><ul style="margin:6px 0 0 18px"><li>Entregables publicados (versiones inmutables)</li><li>Acuses: ' + (acu.length ? acu.map(function (k) { return M.OBL_CORTO[k]; }).join(', ') : 'ninguno') + '</li><li>Bit\u00e1cora de descargas del portal</li></ul><b>No lleva:</b> papeles de trabajo internos, borradores, hallazgos de calidad ni notas de la firma.</div>' +
      '<div class="fld" style="margin-top:12px"><label>Fin del acceso del cliente al portal</label><input class="in" type="date" id="nv-fin" value="' + fin + '"></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="novCerrarOk" id="nv-cerrar-ok">Cerrar y generar paquete</button></div>', 'md');
  };
  ACT.novCerrarOk = function () {
    var e = M.F.e, fin = M.$('#nv-fin').value;
    M.PROGS.forEach(function (p) { if (p.encId === e.id && p.estado === 'Programada') { p.estado = 'Cancelada'; p.activa = false; } });
    e.lateral = { estado: 'Cerrado', motivo: 'Cliente se retira; expediente entregado', f: M.iso(M.TODAY), u: M.ME.id, etapa: e.etapa, finAcceso: fin, paquete: ['Entregables publicados', 'Acuses', 'Bit\u00e1cora de descargas'] };
    M.log(e, 'Encargo CERRADO y expediente entregado. Acceso del cliente hasta ' + fin + '. No se entregan papeles internos');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Expediente generado; el encargo queda Cerrado (solo consulta)');
  };
  M.novAccesoCliente = function (e) { return !(e.lateral && e.lateral.estado === 'Cerrado' && M.iso(M.TODAY) > e.lateral.finAcceso); };
  /* NV-B02: revertir la compuerta C-ARR aprobada por error (RN-PT-105) */
  M.novArrBtn = function (e) {
    return (M.ME.cara === 'firma' && e.arrPor && !e.presentado && !e.aprobadoPor && M.COLUMNAS.indexOf(e.etapa) <= 4) ? '<button class="btn btn-sm" data-act="novArrRev" id="nv-arrrev">' + I('history') + 'Revertir C-ARR</button>' : '';
  };
  ACT.novArrRev = function () {
    var e = M.F.e; if (!soloSocio()) { return; }
    var ts = M.TAREAS.filter(function (t) { return t.encId === e.id && !t.hecho && !t.cancelada; }).length;
    modalMotivo('Revertir C-ARR de ' + e.codigo, 'La compuerta vuelve a <b>Pendiente</b>; la aprobaci\u00f3n de ' + h(M.user(e.arrPor).nombre) + ' no se borra: queda con su reversa. <b>' + ts + ' tarea(s)</b> vuelven a "Validaci\u00f3n (C-ARR)" y el flujo sale por <b>Devuelto</b>. El trabajo ya hecho en etapas siguientes se conserva y queda marcado.', 'nv-arrrev-ok', I('history') + 'Revertir', 'novArrRevOk');
  };
  ACT.novArrRevOk = function () {
    var e = M.F.e, m = motivo(); if (!m) { return; }
    e.arrHist = e.arrHist || []; e.arrHist.push({ aprobo: e.arrPor, revirtio: M.ME.id, f: M.iso(M.TODAY), motivo: m, etapa: e.etapa });
    var col = M.COLUMNAS.indexOf(e.etapa);
    M.TAREAS.forEach(function (t) { if (t.encId === e.id && !t.hecho && !t.cancelada) { t.devuelta = { motivo: 'C-ARR revertida: ' + m, f: M.iso(M.TODAY) }; } });
    e.arrPor = null; if (col > 2) { e.etapa = M.COLUMNAS[2]; M.moveTasksTo(e, 2); }
    M.log(e, 'Compuerta C-ARR REVERTIDA (RN-PT-105) por ' + M.ME.nombre + ': ' + m + '. La aprobaci\u00f3n original queda en el historial; las tareas salen por Devuelto a "' + M.COLUMNAS[2] + '"');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('C-ARR vuelve a Pendiente; nada se borr\u00f3');
  };

  /* NV-B08: devolver una tarjeta a una columna anterior exige motivo (RN-PT-110) */
  M.novRetroceder = function (t, col) {
    M.F.nvRet = { tid: t.id, col: col };
    M.modal('<div class="modal-head"><h3>Devolver ' + t.codigo + ' a "' + h(M.COLUMNAS[col]) + '"</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' +
      '<div class="src-box" id="nv-impacto">El flujo sale por <b>Devuelto</b> y el responsable recibe el aviso con el motivo.</div>' +
      '<div class="fld" style="margin-top:12px"><label>Motivo (obligatorio)</label><textarea class="in" id="nv-motivo" rows="2"></textarea></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="novRetOk" id="nv-ret-ok">Devolver</button></div>', 'md');
  };
  ACT.novRetOk = function () {
    var m = motivo(); if (!m) { return; }
    var r = M.F.nvRet, t = M.tarea(r.tid), e = M.enc(t.encId), de = M.COLUMNAS[colDeT(t)];
    M.F.nvRetOk = true; var ok = M.moverTarea(t, r.col); M.F.nvRetOk = false;
    if (ok) {
      t.devuelta = { motivo: m, f: M.iso(M.TODAY), u: M.ME.id, de: de, a: M.COLUMNAS[r.col] };
      M.log(e, 'Tarea ' + t.codigo + ' DEVUELTA de "' + de + '" a "' + M.COLUMNAS[r.col] + '" (RN-PT-110): ' + m + '. Flujo por Devuelto; aviso a ' + M.user(t.responsableId).nombre);
      M.persist(); M.toast(t.codigo + ' devuelta; aviso enviado a ' + M.user(t.responsableId).nombre);
    }
    M.closeModal(); if (M.refreshAll) { M.refreshAll(); }
  };
  function colDeT(t) { if (t.hecho) { return 6; } var fl = M.FLUJOS[t.flujo]; return fl.pasos[Math.min(t.paso, fl.pasos.length - 1)].col; }
  /* NV-B04: una version publicada con error no se edita: nace una version nueva (RN-PT-106) */
  M.novVerBtn = function (e) {
    return (M.ME.cara === 'firma' && e.doc && e.doc.pub && !e.presentado) ? '<button class="btn btn-sm" data-act="novVer" id="nv-ver">' + I('file') + 'Nueva versi\u00f3n</button>' : '';
  };
  ACT.novVer = function () {
    var e = M.F.e;
    if (M.ME.rol !== 'T-GER') { M.toast('Solo el gerente abre una versi\u00f3n nueva'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    modalMotivo('Nueva versi\u00f3n de ' + e.codigo, 'La versi\u00f3n ' + e.doc.pub.v + ' <b>no se edita</b>: queda como <b>Reemplazada</b>, descargable y con su bit\u00e1cora de descargas. La versi\u00f3n ' + (e.doc.pub.v + 1) + ' vuelve a pasar por la aprobaci\u00f3n del socio (C-EMI) antes de publicarse. Al cliente se le avisa sin cifras.', 'nv-ver-ok', I('file') + 'Abrir versi\u00f3n ' + (e.doc.pub.v + 1), 'novVerOk');
  };
  ACT.novVerOk = function () {
    var e = M.F.e, m = motivo(); if (!m) { return; }
    var p = e.doc.pub, old = {}; for (var k in p) { old[k] = p[k]; }
    old.estado = 'Reemplazada'; old.reemplazada = M.iso(M.TODAY); old.motivo = m;
    e.doc.hist = (e.doc.hist || []).concat([old]); e.doc.nextV = p.v + 1; e.doc.pub = null; e.aprobadoPor = null;
    M.log(e, 'Versi\u00f3n ' + p.v + ' REEMPLAZADA (RN-PT-106): ' + m + '. Se abre la versi\u00f3n ' + e.doc.nextV + '; C-EMI vuelve a Pendiente');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Versi\u00f3n ' + e.doc.nextV + ' abierta; la ' + p.v + ' queda Reemplazada');
  };
  var entOrig = M.entregablesHtml;
  M.entregablesHtml = function (e) {
    var s = entOrig(e), hs = (e.doc && e.doc.hist) || [];
    if (!hs.length) { return s; }
    var x = '<div id="nv-hist" style="margin-top:8px">' + hs.map(function (v) { return '<div class="obl-row"><span>' + I('file') + ' Versi\u00f3n ' + v.v + ' del ' + M.fd(M.parseIso(v.f)) + '</span><span class="sp"></span><span class="pill t-amber">Reemplazada el ' + M.fd(M.parseIso(v.reemplazada)) + '</span><span class="muted" style="font-size:11px">sigue descargable</span></div>'; }).join('') + '</div>';
    return s.replace(/<\/div>$/, x + '</div>');
  };
})();
