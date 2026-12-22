/* Novedades: suspender, reanudar, cancelar y deshacer la cancelacion de un encargo.
   Paquete HISTORIAS-NOVEDADES.md, grupo A (NV-A01 a NV-A04). Reglas [PROPUESTA] RN-PT-100 a 103.
   Principios: nada se borra (P2), motivo obligatorio (P3), impacto antes de confirmar (P4),
   compensar flujos y tareas (P6), lo legal sigue corriendo (P8), reanudar sin rafaga (P10). */
(function () {
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT;

  function progsDe(e) { return M.PROGS.filter(function (p) { return p.encId === e.id; }); }
  function tareasDe(e) { return M.TAREAS.filter(function (t) { return t.encId === e.id; }); }
  /* La socia del encargo o su suplente vigente (no cualquier socio de la firma) */
  function esSocio() { var e = M.F.e; if (M.ME.rol !== 'T-SOC') { return false; } return !e || !M.esSocioDe || M.esSocioDe(e); }
  function dias(a, b) { return Math.round((M.parseIso(b) - M.parseIso(a)) / 86400000); }

  /* Botones y marca en la cabecera de la ficha */
  M.novBtns = function (e) {
    var cer = M.novCerrarBtn(e);
    if (e.borrador || (e.lateral && e.lateral.estado === 'Cerrado')) { return ''; }
    if (e.presentado) { return cer; }
    var lat = e.lateral;
    if (!lat) { return cer + M.novAcuseCorrBtn(e) + M.novArrBtn(e) + M.novVerBtn(e) + '<button class="btn btn-sm" data-act="novSusp" id="nv-susp">' + I('clock') + 'Suspender</button><button class="btn btn-sm" data-act="novCanc" id="nv-canc">' + I('x') + 'Cancelar encargo</button>'; }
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
  function soloSocio() { if (!esSocio()) { M.toast('Solo la socia del encargo puede hacerlo' + (M.ME.rol === 'T-SOC' ? ' (o su suplente vigente)' : '')); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; } return true; }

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
    if ((k === 'DI' || k === 'IL') && (e.oblEstado[k] || {}).estado === 'Presentada' && !e.corrigeDe) { return '<button class="btn btn-sm" data-act="novCorr" data-k="' + k + '" id="nv-corr-' + k + '">Corregir</button>'; }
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
    return enEntregables(s, x);
  };
  /* Inserta dentro de la seccion Entregables (antes de la de acuses que le sigue) */
  function enEntregables(s, x) { var i = s.indexOf('<div class="sec" id="acuses"'); if (i > 6 && s.slice(i - 6, i) === '</div>') { return s.slice(0, i - 6) + x + s.slice(i - 6); } return s.replace(/<\/div>$/, x + '</div>'); }
  /* NV-B01: reabrir un formulario aceptado (RN-PT-104) */
  M.novReabrirHtml = function (e) {
    if (M.ME.cara !== 'firma' || e.presentado || e.lateral) { return ''; }
    var ks = M.formsCliente(e).filter(function (k) { return e.forms[k].estado === 'Aceptado'; });
    if (!ks.length) { return ''; }
    return '<div class="sec" id="nv-reab"><div class="sec-h">' + I('history') + '<h5>Reabrir un formulario aceptado</h5></div><div style="display:flex;gap:6px;flex-wrap:wrap">' + ks.map(function (k) { return '<button class="btn btn-sm" data-act="novReab" data-k="' + k + '" id="nv-reab-' + k + '">Reabrir ' + k + '</button>'; }).join('') + '</div></div>';
  };
  ACT.novReab = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k');
    if (M.ME.rol !== 'T-GER') { M.toast('Solo el gerente reabre un formulario aceptado'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    M.F.nvK = k;
    modalMotivo('Reabrir ' + k + ' de ' + e.codigo, k + ' vuelve a <b>Devuelto</b> y su versi\u00f3n aceptada queda consultable. Pasan a <b>Desactualizado</b> el rango, las secciones del documento que lo usan y el paquete DI.' + (e.arrPor ? ' <b>C-ARR queda "Requiere re-aprobaci\u00f3n"</b> porque cambia un insumo esencial.' : ''), 'nv-reab-ok', I('history') + 'Reabrir', 'novReabOk');
  };
  ACT.novReabOk = function () {
    var e = M.F.e, k = M.F.nvK, f = e.forms[k], m = motivo(); if (!m) { return; }
    f.versiones = (f.versiones || []).concat([{ estado: 'Aceptado', datos: JSON.parse(JSON.stringify(f.datos || {})), f: M.iso(M.TODAY), motivo: m }]);
    f.estado = 'Devuelto'; f.avance = Math.min(f.avance || 0, 90); f.obs = (f.obs || []).concat([{ campo: '', txt: 'Reabierto: ' + m, estado: 'Abierta', f: M.iso(M.TODAY), u: M.ME.id }]);
    if (e.arrPor) { e.arrHist = (e.arrHist || []).concat([{ aprobo: e.arrPor, revirtio: M.ME.id, f: M.iso(M.TODAY), motivo: 'Reapertura de ' + k + ': ' + m, etapa: e.etapa }]); e.arrPor = null; e.arrReq = true; }
    M.marcarDesact(e, 'rango', 'se reabri\u00f3 ' + k);
    M.log(e, k + ' REABIERTO (RN-PT-104): ' + m + '. La versi\u00f3n aceptada queda en el historial' + (e.arrReq ? '; C-ARR requiere re-aprobaci\u00f3n' : ''));
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast(k + ' reabierto; lo que depende de \u00e9l queda Desactualizado');
  };

  /* NV-B03: un hallazgo A despues de aprobada la emision revoca C-EMI (RN-PT-105) */
  M.novHallazgoPost = function (e, sev) {
    if (sev !== 'A' || !e.aprobadoPor || (e.doc && e.doc.pub)) { return; }
    e.emiHist = (e.emiHist || []).concat([{ aprobo: e.aprobadoPor, f: M.iso(M.TODAY), motivo: 'hallazgo A abierto despu\u00e9s de la aprobaci\u00f3n' }]);
    e.aprobadoPor = null;
    M.log(e, 'C-EMI vuelve a Pendiente (RN-PT-105): hallazgo A abierto despu\u00e9s de la aprobaci\u00f3n. Aviso a ' + M.user(e.socioId).nombre);
    M.toast('C-EMI vuelve a Pendiente: hay un hallazgo A nuevo. Aviso enviado a la socia');
  };

  /* NV-B05 y NV-B06: corregir lo presentado con un encargo de correccion enlazado (RN-PT-107) */
  var SIT = { vol: 'Voluntaria, antes de requerimiento o pliego', req: 'Despu\u00e9s de requerimiento o pliego de cargos', liq: 'Despu\u00e9s de liquidaci\u00f3n oficial o resoluci\u00f3n sanci\u00f3n' };
  M.novSancionCorr = function (e, k, sit) {
    var U = (M.L.param(e.ag) || M.L.param(2025)).uvtSancion, base = M.opsBase(e, ((e.suj && e.suj.tipos) || []).filter(function (t) { return t.documenta; }).map(function (t) { return t.tipo; }));
    if (sit === 'liq') { return { bloq: true, txt: 'No se puede corregir: despu\u00e9s de la liquidaci\u00f3n oficial o la resoluci\u00f3n sanci\u00f3n la correcci\u00f3n no procede (ET 260-11 A7 [Verificar con asesor]).' }; }
    if (k === 'IL') {
      var t = sit === 'vol' ? [0.01, 5000] : [0.04, 20000], s = Math.min(base * t[0], t[1] * U);
      return { bloq: false, valor: s, txt: 'Sanci\u00f3n: ' + M.num(t[0] * 100) + ' % del valor de las operaciones que se corrigen, con tope de ' + M.num(t[1]) + ' UVT. Lo m\u00e1ximo, si se corrigieran todas las documentadas (' + M.money(base) + '), ser\u00eda <b>' + M.money(s) + '</b> (ET 260-11 A7 [Verificar con asesor]).' };
    }
    return { bloq: false, txt: sit === 'vol' ? 'Sanci\u00f3n autoliquidada por la inconsistencia (B2 a B4) <b>reducida al 50 %</b> por corregir antes del pliego o requerimiento (ET 260-11 B6 [Verificar con asesor]). XML con concepto 2 (reemplazo), Res. 227.' : 'Sanci\u00f3n por la inconsistencia (B2 a B4) <b>sin la reducci\u00f3n del 50 %</b>: ya hubo pliego o requerimiento (ET 260-11 B6 [Verificar con asesor]).' };
  };
  ACT.novCorr = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'); if (!soloSocio()) { return; }
    M.F.nvK = k;
    M.modal('<div class="modal-head"><h3>Corregir ' + M.OBL_CORTO[k] + ' presentada de ' + e.codigo + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' +
      '<div class="note blue" style="margin-bottom:10px">Lo presentado no se toca: se crea un <b>encargo de correcci\u00f3n enlazado</b>. El plazo m\u00e1ximo es el t\u00e9rmino del art. 588, hoy 3 a\u00f1os [Verificar].</div>' +
      '<div class="fld"><label>Situaci\u00f3n</label><select class="in" id="nv-sit" data-on="change:novSit">' + Object.keys(SIT).map(function (s) { return '<option value="' + s + '">' + SIT[s] + '</option>'; }).join('') + '</select></div>' +
      '<div class="src-box" id="nv-sanc" style="margin-top:10px">' + M.novSancionCorr(e, k, 'vol').txt + '</div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="novCorrOk" id="nv-corr-ok">Crear encargo de correcci\u00f3n</button></div>', 'md');
  };
  M.ON.novSit = function (el) { M.$('#nv-sanc').innerHTML = M.novSancionCorr(M.F.e, M.F.nvK, el.value).txt; };
  ACT.novCorrOk = function () {
    var e = M.F.e, k = M.F.nvK, sit = M.$('#nv-sit').value, r = M.novSancionCorr(e, k, sit);
    if (r.bloq) { M.toast(r.txt); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    var n = {}; for (var x in e) { n[x] = e[x]; }
    ['vinculados', 'operaciones', 'forms', 'comparables', 'hallazgos'].forEach(function (x) { n[x] = JSON.parse(JSON.stringify(e[x] || [])); });
    e.correcciones = (e.correcciones || []);
    n.id = e.id + '-c' + (e.correcciones.length + 1); n.codigo = e.codigo + '-C' + (e.correcciones.length + 1); n.etapa = 'Insumos del cliente'; n.presentado = false; n.lateral = null; n.doc = null; n.arrPor = e.arrPor; n.aprobadoPor = null;
    n.corrigeDe = e.id; n.correccion = { obl: k, sit: sit, sancion: r.valor || null, txt: r.txt.replace(/<[^>]+>/g, '') };
    n.oblEstado = {}; ['DI', 'IL', 'IM', 'CBC'].forEach(function (q) { n.oblEstado[q] = { estado: q === k ? 'Pendiente' : 'No aplica', acuse: '' }; });
    n.alcance = { DI: k === 'DI', IL: k === 'IL', IM: false, CBC: false }; n.manual = n.alcance;
    n.bitacora = [{ f: M.iso(M.TODAY), u: M.ME.id, t: 'Encargo de correcci\u00f3n de ' + M.OBL_CORTO[k] + ' creado desde ' + e.codigo + ' (' + SIT[sit] + '). ' + n.correccion.txt }];
    e.correcciones.push(n.id); M.ENCARGOS.push(n); M.lastCorr = n;
    M.log(e, 'Correcci\u00f3n de ' + M.OBL_CORTO[k] + ' abierta en ' + n.codigo + ' (RN-PT-107). Lo presentado queda intacto');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Encargo de correcci\u00f3n ' + n.codigo + ' creado');
  };
  M.novAcuseCorrBtn = function (e) { return (e.corrigeDe && M.ME.cara === 'firma' && e.oblEstado[e.correccion.obl].estado !== 'Presentada') ? '<button class="btn btn-sm btn-primary" data-act="novAcuseCorr" id="nv-acuse-corr">Cargar acuse de la correcci\u00f3n</button>' : ''; };
  ACT.novAcuseCorr = function () {
    var n = M.F.e, k = n.correccion.obl, o = M.enc(n.corrigeDe);
    n.oblEstado[k] = { estado: 'Presentada', acuse: 'Acuse DIAN de la correcci\u00f3n (simulado)' };
    o.oblEstado[k] = { estado: 'Corregida', acuse: (o.oblEstado[k].acuse || '') + ' \u00b7 corregida por ' + n.codigo };
    M.log(o, M.OBL_CORTO[k] + ' CORREGIDA por ' + n.codigo + ' (RN-PT-107)'); M.log(n, 'Acuse de la correcci\u00f3n cargado; ' + o.codigo + ' queda con ' + M.OBL_CORTO[k] + ' Corregida');
    M.persist(); M.refreshFicha(); M.toast(M.OBL_CORTO[k] + ' de ' + o.codigo + ' queda Corregida');
  };
  /* ================= Grupo C: datos y archivos malos (kit KDM) ================= */
  var TRM = 4000; // valor de prueba de los parametros del ano; fuente real: Banco de la Republica [Verificar con asesor]
  var TOL = 1; // tolerancia de cuadre matriz vs EEFF en %, parametrizable [PROPUESTA]
  M.KDM = {
    'KDM-01': { n: 'matriz-columnas-desordenadas.xlsx', t: 'Matriz con columnas en otro orden y sin Tax ID' },
    'KDM-02': { n: 'matriz-formato-eeuu.xlsx', t: 'Matriz con n\u00fameros en formato de EE. UU.' },
    'KDM-03': { n: 'eeff-2025-protegido.pdf', t: 'PDF protegido con clave' },
    'KDM-04': { n: 'contrato-servicios.pdf', t: 'Archivo con la firma de prueba antivirus EICAR' },
    'KDM-05': { n: 'contrato-licencia.pdf', t: 'Archivo de 0 bytes' },
    'KDM-06': { n: 'eeff-2025-firmados.pdf', t: 'El mismo EEFF otra vez (misma huella)' },
    'KDM-06b': { n: 'eeff-2025-firmados.pdf', t: 'Versi\u00f3n corregida de los EEFF' },
    'KDM-07': { n: 'eeff-2024.pdf', t: 'EEFF del a\u00f1o 2024' },
    'KDM-08': { n: 'matriz-en-usd.xlsx', t: 'Matriz en USD marcada como COP' },
    'KDM-09': { n: 'vinculados-duplicados.xlsx', t: 'Vinculado repetido con otro nombre y NIT con DV errado' },
    'KDM-10': { n: 'matriz-descuadrada.xlsx', t: 'Matriz que supera en 12 % los ingresos de los EEFF' },
    'KDM-11': { n: 'matriz-fechas-signos.xlsx', t: 'Operaci\u00f3n de 2026 y monto negativo' },
    'KDM-14': { n: 'plantilla-MAT-v1.xlsx', t: 'Plantilla de la matriz (MAT) de la versi\u00f3n anterior' }
  };
  /* Archivos que llegan del cliente: se cargan con "Cargar archivo" y se eligen en el
     selector (los archivos del kit KDM de HISTORIAS-NOVEDADES, con contenido de prueba). */
  M.novKdmHtml = function (e) {
    if (M.ME.cara !== 'firma' || e.presentado || e.lateral) { return ''; }
    return '<div class="sec" id="nv-kdm"><div class="sec-h">' + I('upload') + '<h5>Archivos recibidos del cliente</h5><span class="sp"></span><button class="btn btn-sm" data-act="novSubir" id="nv-subir">' + I('upload') + 'Cargar archivo</button></div>' +
      ((e.ingestas || []).length ? '<div id="nv-ing">' + e.ingestas.slice(-6).map(function (x) { return '<div class="obl-row"><span class="pill ' + (x.ok ? 't-green' : 't-rose') + '">' + h(x.res) + '</span><span>' + h(x.n) + '</span><span class="sp"></span><span class="muted" style="font-size:11px">' + h(x.det) + '</span></div>'; }).join('') + '</div>' : '<div class="muted" id="nv-ing" style="font-size:12px">A\u00fan no se ha cargado ning\u00fan archivo por aqu\u00ed.</div>') + '</div>';
  };
  ACT.novSubir = function () {
    M.modal('<div class="modal-head"><h3>Elegir el archivo a cargar</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body" id="nv-picker"><p class="muted" style="margin-top:0">Carpeta del cliente (archivos de prueba del kit de novedades):</p>' +
      Object.keys(M.KDM).map(function (k) { return '<div class="obl-row" style="cursor:pointer" data-act="novKdmPick" data-k="' + k + '" id="nv-' + k.toLowerCase() + '"><span style="display:inline-flex;width:16px;height:16px;flex:none;margin-right:8px">' + I('file') + '</span><b>' + h(M.KDM[k].n) + '</b><span class="sp"></span><span class="muted" style="font-size:11px">' + h(M.KDM[k].t) + '</span></div>'; }).join('') +
      '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button></div>', 'md');
  };
  ACT.novKdmPick = function (el) { M.closeModal(el.closest('.modal-bg')); ACT.novKdm(el); };
  function ingesta(e, k, ok, res, det) {
    e.ingestas = (e.ingestas || []).concat([{ kdm: k, n: M.KDM[k].n, ok: ok, res: res, det: det, f: M.iso(M.TODAY) }]);
    M.log(e, 'Carga ' + M.KDM[k].n + ' (' + k + '): ' + res + '. ' + det);
  }
  function resModal(tit, body, foot) {
    M.modal('<div class="modal-head"><h3>' + tit + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body" id="nv-kdm-res">' + body + '</div><div class="modal-foot"><span class="sp"></span>' + (foot || '') + '<button class="btn" data-act="closeModal">Cerrar</button></div>', 'md');
  }
  function shaC(k) { return M.sha('contenido:' + k.replace('KDM-06', 'EEFF-OK')); }
  ACT.novKdm = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), f = M.KDM[k];
    if (k === 'KDM-01') {
      var map = [['Vinculado', 'Vinculado (C)'], ['Monto', 'Monto (D)'], ['Tipo', 'Tipo de operaci\u00f3n (B)'], ['M\u00e9todo', 'M\u00e9todo (E)']];
      ingesta(e, k, false, 'Rechazado completo', 'Falta la columna obligatoria Tax ID; no se carg\u00f3 ninguna fila');
      resModal('Importar ' + f.n, '<p>Columnas reconocidas por su encabezado (mapeo propuesto):</p>' + map.map(function (m) { return '<div class="obl-row"><span>' + m[0] + '</span><span class="sp"></span><span class="pill t-green">' + m[1] + '</span></div>'; }).join('') + '<div class="note" id="nv-kdm-falta" style="margin-top:8px">Falta la columna obligatoria <b>Tax ID</b>. El archivo se rechaza completo: no queda ninguna fila a medio cargar.</div>');
    } else if (k === 'KDM-02') {
      M.F.nvUS = ['1,234,567.89', '380,000,000.00', '95,250.5', '2,600,000,000', '12.75'];
      resModal('Importar ' + f.n, '<p>El formato num\u00e9rico es ambiguo. As\u00ed se leer\u00eda cada valor si es formato de EE. UU.:</p><div id="nv-prev">' + M.F.nvUS.map(function (s) { return '<div class="obl-row"><span class="src">' + s + '</span><span class="sp"></span><b>' + M.num(Number(s.replace(/,/g, '')), 2) + '</b></div>'; }).join('') + '</div><p class="muted">Nada se carga hasta confirmar el formato.</p>', '<button class="btn btn-primary" data-act="novKdmUS" id="nv-kdm-conf">Confirmar formato EE. UU. e importar</button>');
    } else if (k === 'KDM-03' || k === 'KDM-04' || k === 'KDM-05') {
      var mot = { 'KDM-03': 'protegido con clave: no se puede leer', 'KDM-04': 'fall\u00f3 el an\u00e1lisis de seguridad (firma EICAR)', 'KDM-05': 'archivo vac\u00edo (0 bytes)' }[k];
      e.cuarentena = (e.cuarentena || []).concat([{ n: f.n, motivo: mot, f: M.iso(M.TODAY), estado: k === 'KDM-04' ? 'En cuarentena' : 'Rechazado' }]);
      ingesta(e, k, false, k === 'KDM-04' ? 'En cuarentena' : 'Rechazado', mot + '. No entra al expediente; aviso al cliente y al gerente');
      resModal('Cargar ' + f.n, '<div class="note" id="nv-kdm-mot">' + (k === 'KDM-04' ? 'En cuarentena' : 'Rechazado') + ': ' + mot + '. La solicitud sigue sin cargar y el archivo no entra al expediente. Se avis\u00f3 al cliente y al gerente.</div>');
    } else if (k === 'KDM-06' || k === 'KDM-06b') {
      var x = e.expediente = e.expediente || [], vivo = x.filter(function (r) { return r.nombre === f.n && r.estado !== 'Reemplazado'; })[0];
      if (vivo && (vivo.shaC || shaC('KDM-06')) === shaC(k)) {
        ingesta(e, k, false, 'Duplicado', 'Misma huella SHA-256 que ' + vivo.ri + ' v' + vivo.v + ': no se duplica');
        resModal('Cargar ' + f.n, '<div class="note" id="nv-kdm-mot">Duplicado: tiene la misma huella SHA-256 que ' + vivo.ri + ' v' + vivo.v + '. No se agrega otra vez.</div>');
      } else {
        var v = x.filter(function (r) { return r.nombre === f.n; }).length;
        if (vivo) { vivo.estado = 'Reemplazado'; }
        var r = { ri: vivo ? vivo.ri : 'RI-' + ('0' + (x.length + 1)).slice(-2), nombre: f.n, tam: '58 MB', v: v + 1, por: M.ME.id, f: M.iso(M.TODAY), sha: M.sha(e.id + f.n + (v + 1)), shaC: shaC(k), mal: 'OK', alertas: [], estado: 'Disponible' };
        x.push(r); e.eeffDesact = true; M.marcarDesact(e, 'rango', 'cambiaron los EEFF');
        ingesta(e, k, true, 'Versi\u00f3n nueva', (vivo ? vivo.ri + ' v' + vivo.v + ' queda Reemplazado (consultable)' : 'primera versi\u00f3n') + '; lo que depende de los EEFF queda Desactualizado');
        resModal('Cargar ' + f.n, '<div class="note blue" id="nv-kdm-mot">Versi\u00f3n ' + r.v + ' cargada. ' + (vivo ? 'La versi\u00f3n ' + vivo.v + ' queda Reemplazada y sigue consultable.' : '') + ' Lo que depende de los EEFF queda Desactualizado.</div>');
      }
    } else if (k === 'KDM-07') {
      e.eeffAlerta = { n: f.n, periodo: 2024, estado: 'Con alerta' };
      ingesta(e, k, false, 'Con alerta', 'El periodo del documento (2024) no coincide con el AG ' + e.ag + '; no se acepta sin observaci\u00f3n firmada');
      resModal('Cargar ' + f.n, '<div class="note" id="nv-kdm-mot">El documento es del <b>2024</b> y el encargo es del AG ' + e.ag + '. No se puede aceptar sin una observaci\u00f3n firmada.</div><div class="fld" style="margin-top:10px"><label>Observaci\u00f3n firmada (para aceptar de todos modos)</label><textarea class="in" id="nv-obs" rows="2"></textarea></div>', '<button class="btn btn-primary" data-act="novEeffAcep" id="nv-eeff-acep">Aceptar</button>');
    } else if (k === 'KDM-08') {
      var ops = [{ monto: 650000 }, { monto: 95000 }], suma = ops.reduce(function (a, o) { return a + o.monto; }, 0), ing = (e.eeff && e.eeff.ingresosNetos) || e.ingresos, rat = ing / suma;
      M.F.nvUSD = ops;
      ingesta(e, k, false, 'Alerta de moneda', 'Las operaciones suman ' + M.money(suma) + ' frente a ingresos de ' + M.money(ing) + ' (x' + M.num(Math.round(rat)) + ')');
      resModal('Importar ' + f.n, '<div class="note" id="nv-kdm-mot">Orden de magnitud sospechoso: las operaciones suman ' + M.money(suma) + ' y los ingresos de los EEFF son ' + M.money(ing) + ' (unas ' + M.num(Math.round(rat)) + ' veces). Parece estar en <b>USD</b>.</div><p class="muted">TRM de los par\u00e1metros del a\u00f1o: ' + M.num(TRM) + ' (valor de prueba; fuente: Banco de la Rep\u00fablica [Verificar con asesor]).</p>', '<button class="btn btn-primary" data-act="novUsd" id="nv-usd">Convertir con la TRM e importar</button>');
    } else if (k === 'KDM-09') {
      var v0 = e.vinculados[0];
      e.vinculados.push({ id: 'v-dup', nombre: v0.nombre + ' L.L.C.', pais: v0.pais, tipoV: v0.tipoV, taxId: v0.taxId, ciudad: v0.ciudad });
      e.operaciones.push({ id: M.uid('op'), tipo: '30', vinculadoId: 'v-dup', monto: 120000000, metodo: 'TU' });
      var dvOk = M.L.dv('999000001'), dvMal = (dvOk + 1) % 10;
      M.F.nvDup = { a: v0.id, b: 'v-dup', dvMal: dvMal, dvOk: dvOk };
      ingesta(e, k, false, 'Posible duplicado', v0.nombre + ' y ' + v0.nombre + ' L.L.C. tienen el mismo Tax ID ' + v0.taxId + '; NIT 999.000.001 con DV ' + dvMal + ' rechazado (es ' + dvOk + ')');
      resModal('Importar ' + f.n, '<div class="note" id="nv-kdm-mot">Posible duplicado por <b>Tax ID ' + h(v0.taxId) + '</b> (nunca por nombre): ' + h(v0.nombre) + ' y ' + h(v0.nombre) + ' L.L.C.</div><div class="note" style="margin-top:6px">El NIT 999.000.001-' + dvMal + ' tiene el DV errado: el correcto es ' + dvOk + '. No se acepta.</div>', '<button class="btn btn-primary" data-act="novUnir" id="nv-unir">Unir los dos vinculados</button>');
    } else if (k === 'KDM-10') {
      var ing2 = (e.eeff && e.eeff.ingresosNetos) || e.ingresos, dif = 12;
      e.obsCuadre = { dif: dif, tol: TOL, estado: 'Abierta', txt: 'Las operaciones con vinculados superan en ' + dif + ' % los ingresos de los EEFF (tolerancia ' + TOL + ' %)' };
      ingesta(e, k, true, 'Cargado con observaci\u00f3n', e.obsCuadre.txt + '; la matriz queda sin validar hasta explicarlo');
      resModal('Importar ' + f.n, '<div class="note" id="nv-kdm-mot">' + e.obsCuadre.txt + '. La carga se permite, pero <b>la matriz queda sin validar</b> hasta cerrar la observaci\u00f3n con una explicaci\u00f3n.</div><div class="fld" style="margin-top:10px"><label>Explicaci\u00f3n para cerrar la observaci\u00f3n</label><textarea class="in" id="nv-obs" rows="2"></textarea></div>', '<button class="btn btn-primary" data-act="novCuadreOk" id="nv-cuadre-ok">Cerrar la observaci\u00f3n</button>');
    } else if (k === 'KDM-11') {
      var v1 = e.vinculados[0];
      e.operaciones.push({ id: M.uid('op'), tipo: '30', vinculadoId: v1.id, monto: 50000000, metodo: 'TU', fecha: (e.ag + 1) + '-02-15' });
      e.operaciones.push({ id: M.uid('op'), tipo: '30', vinculadoId: v1.id, monto: -8000000, metodo: 'TU' });
      ingesta(e, k, false, 'Errores A', 'Una operaci\u00f3n fechada fuera del AG y un monto negativo; ver la celda exacta en la matriz');
      resModal('Importar ' + f.n, '<div class="note" id="nv-kdm-mot">Se cargaron 2 filas con <b>errores A</b>: una fechada el 15/02/' + (e.ag + 1) + ' (fuera del AG ' + e.ag + ') y una con monto negativo. Vea la celda exacta en la matriz.</div>');
    } else if (k === 'KDM-14') {
      ingesta(e, k, false, 'Rechazado', 'Plantilla MAT v1 (sin la columna de tasa); la vigente es la v2. No se ley\u00f3 nada');
      resModal('Cargar ' + f.n, '<div class="note" id="nv-kdm-mot">La plantilla es la <b>versi\u00f3n 1</b> (sin la columna de tasa). La vigente es la <b>versi\u00f3n 2</b>: <a href="#" data-act="f2Plantilla">descargar la vigente</a>. No se ley\u00f3 ninguna fila.</div>');
    }
    M.persist(); M.refreshFicha();
  };
  ACT.novKdmUS = function () {
    var e = M.F.e, v = e.vinculados[0];
    M.F.nvUS.forEach(function (s) { e.operaciones.push({ id: M.uid('op'), tipo: '30', vinculadoId: v.id, monto: Number(s.replace(/,/g, '')), metodo: 'TU', nvUS: s }); });
    ingesta(e, 'KDM-02', true, 'Importado', M.F.nvUS.length + ' filas le\u00eddas en formato EE. UU. tras confirmar');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Formato confirmado: ' + M.F.nvUS.length + ' filas importadas');
  };
  ACT.novEeffAcep = function () {
    var e = M.F.e, o = (M.$('#nv-obs').value || '').trim();
    if (!o) { M.toast('Sin observaci\u00f3n firmada no se aceptan EEFF de otro a\u00f1o'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    e.eeffAlerta.estado = 'Aceptado con observaci\u00f3n'; e.eeffAlerta.obs = o; e.eeffAlerta.u = M.ME.id;
    M.log(e, 'EEFF ' + e.eeffAlerta.n + ' aceptados con observaci\u00f3n firmada por ' + M.ME.nombre + ': ' + o);
    M.persist(); M.closeModal(); M.refreshFicha();
  };
  ACT.novUsd = function () {
    var e = M.F.e, v = e.vinculados[0];
    M.F.nvUSD.forEach(function (o) { e.operaciones.push({ id: M.uid('op'), tipo: '30', vinculadoId: v.id, monto: o.monto * TRM, metodo: 'TU', conv: 'USD ' + M.num(o.monto) + ' x TRM ' + M.num(TRM) }); });
    ingesta(e, 'KDM-08', true, 'Convertido', M.F.nvUSD.length + ' filas convertidas con TRM ' + M.num(TRM) + '; la conversi\u00f3n queda trazada en cada fila');
    M.persist(); M.closeModal(); M.refreshFicha();
  };
  ACT.novUnir = function () {
    var e = M.F.e, d = M.F.nvDup, n = 0;
    e.operaciones.forEach(function (o) { if (o.vinculadoId === d.b) { o.vinculadoId = d.a; o.unidoDe = d.b; n++; } });
    var dup = e.vinculados.filter(function (v) { return v.id === d.b; })[0];
    e.vinculados = e.vinculados.filter(function (v) { return v.id !== d.b; });
    e.vinculadosUnidos = (e.vinculadosUnidos || []).concat([{ v: dup, en: d.a, f: M.iso(M.TODAY), u: M.ME.id }]);
    M.log(e, 'Vinculados unidos por Tax ID: ' + dup.nombre + ' pasa a ' + e.vinculados.filter(function (v) { return v.id === d.a; })[0].nombre + '; ' + n + ' operaci\u00f3n(es) reasignadas; el registro original queda en el historial');
    M.persist(); M.closeModal(); M.refreshFicha();
  };
  ACT.novCuadreOk = function () {
    var e = M.F.e, o = (M.$('#nv-obs').value || '').trim();
    if (!o) { M.toast('Explique la diferencia para cerrar la observaci\u00f3n'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    e.obsCuadre.estado = 'Cerrada'; e.obsCuadre.expl = o;
    M.log(e, 'Observaci\u00f3n de cuadre cerrada: ' + o); M.persist(); M.closeModal(); M.refreshFicha();
  };
  var vmOrig = M.L.validarMatriz;
  M.L.validarMatriz = function (enc) {
    var out = vmOrig(enc);
    (enc.operaciones || []).forEach(function (o, i) {
      if (o.fecha && +o.fecha.slice(0, 4) !== enc.ag) { out.push({ sev: 'A', cod: 'RN-PT-31', celda: 'F' + (i + 2), txt: 'Operaci\u00f3n fechada ' + o.fecha + ', fuera del AG ' + enc.ag + '.' }); }
      if (o.monto < 0) { out.push({ sev: 'A', cod: 'RN-PT-31', celda: 'D' + (i + 2), txt: 'Monto negativo (' + M.money(o.monto) + ').' }); }
    });
    return out;
  };

  /* NV-C11: mover un insumo a la entidad correcta del mismo grupo */
  M.novMoverHtml = function (e) {
    if (M.ME.cara !== 'firma' || !(e.expediente || []).length) { return ''; }
    var r = e.expediente.filter(function (x) { return x.estado !== 'Movido' && x.estado !== 'Reemplazado'; })[0];
    if (!r) { return ''; }
    return '<div class="sec" id="nv-mover"><div class="sec-h">' + I('history') + '<h5>Insumo cargado en la entidad equivocada</h5></div><div class="fx"><span>' + h(r.ri + ' ' + r.nombre) + '</span><select class="in" id="nv-mover-dest">' + M.ENCARGOS.filter(function (x) { return x.id !== e.id && !x.corrigeDe; }).map(function (x) { return '<option value="' + x.id + '">' + x.codigo + ' \u00b7 ' + h(M.cliente(x.clienteId).nombre) + '</option>'; }).join('') + '</select><button class="btn btn-sm" data-act="novMover" data-ri="' + r.ri + '" id="nv-mover-ok">Mover</button></div></div>';
  };
  ACT.novMover = function (el) {
    var e = M.F.e, ri = el.getAttribute('data-ri'), d = M.enc(M.$('#nv-mover-dest').value), co = M.cliente(e.clienteId), cd = M.cliente(d.clienteId);
    var grupo = co.id === cd.id || (co.modos.indexOf('propia') >= 0 && cd.modos.indexOf('propia') >= 0);
    if (!grupo) { M.toast('Solo se mueve entre entidades del mismo cliente o grupo: ' + cd.nombre + ' es otro cliente'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    var r = e.expediente.filter(function (x) { return x.ri === ri && x.estado !== 'Movido'; })[0], c = {}; for (var k in r) { c[k] = r[k]; }
    d.expediente = (d.expediente || []).concat([c]); c.movidoDe = e.codigo; r.estado = 'Movido'; r.movidoA = d.codigo;
    M.log(e, r.ri + ' ' + r.nombre + ' MOVIDO a ' + d.codigo + ' con su huella; aqu\u00ed queda como Movido'); M.log(d, r.ri + ' ' + r.nombre + ' recibido desde ' + e.codigo + ' con su huella original');
    M.persist(); M.refreshFicha(); M.toast(r.nombre + ' movido a ' + d.codigo);
  };
  /* ================= Grupo D: mal uso del procedimiento y de los usuarios ================= */
  /* Usuarios: se restauran en cada reset del simulador (D03 y D04 los modifican) */
  var USERS0 = JSON.stringify(M.USERS);
  var srOrig = M.sysReset;
  M.sysReset = function () {
    var u0 = JSON.parse(USERS0);
    M.USERS.length = 0; u0.forEach(function (u) { M.USERS.push(u); });
    if (srOrig) { return srOrig.apply(this, arguments); }
  };

  /* NV-D01: un boton no procesa dos clics seguidos (P7) */
  var envOrig = ACT.formEnviarOk;
  ACT.formEnviarOk = function (el) { if (!M.$('#ver-chk')) { M.F.nvIgn = (M.F.nvIgn || 0) + 1; return false; } return envOrig(el); };

  /* NV-D02: dos personas editan la misma seccion (concurrencia optimista, regla 8) */
  M.novEditBtn = function (e, c) { return '<button class="btn btn-sm" data-act="novEditNodo" data-node="' + c + '" id="nv-edit-' + c.replace(/\./g, '-') + '">' + I('file') + 'Editar el texto</button>'; };
  M.novGuardarNodo = function (e, c, texto, base, uid) {
    var s = e.doc.nodos[c]; s.ver = s.ver || 0;
    if (base !== s.ver) { return { conflicto: true, suyo: texto, otro: s.texto, otroPor: s.por, ver: s.ver }; }
    s.texto = texto; s.ver++; s.por = uid; s.f = M.iso(M.TODAY); if (s.estado === 'Borrador IA' || s.estado === 'Aprobado') { s.estado = 'En edici\u00f3n'; }
    M.log(e, 'Secci\u00f3n ' + c + ' guardada por ' + M.user(uid).nombre + ' (versi\u00f3n ' + s.ver + ')'); M.persist();
    return { conflicto: false, ver: s.ver };
  };
  ACT.novEditNodo = function (el) {
    var e = M.F.e, c = el.getAttribute('data-node'), s = e.doc.nodos[c];
    M.F.nvEd = { c: c, base: s.ver || 0 };
    M.modal('<div class="modal-head"><h3>Editar la secci\u00f3n ' + c + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><textarea class="in" id="nv-nodo-txt" rows="6">' + h(s.texto || '') + '</textarea><div class="muted" style="font-size:11px;margin-top:4px">Abierta sobre la versi\u00f3n ' + (s.ver || 0) + '</div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="novEditSave" id="nv-edit-save">Guardar</button></div>', 'lg');
  };
  ACT.novEditSave = function () {
    var e = M.F.e, d = M.F.nvEd, r = M.novGuardarNodo(e, d.c, M.$('#nv-nodo-txt').value, d.base, M.ME.id);
    M.closeModal();
    if (r.conflicto) {
      M.log(e, 'Conflicto al guardar la secci\u00f3n ' + d.c + ': ' + M.user(r.otroPor).nombre + ' guard\u00f3 antes (versi\u00f3n ' + r.ver + '); nada se pis\u00f3');
      M.modal('<div class="modal-head"><h3>Otra persona guard\u00f3 antes</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body" id="nv-conf"><p>' + h(M.user(r.otroPor).nombre) + ' guard\u00f3 la versi\u00f3n ' + r.ver + ' mientras usted editaba. Nada se pis\u00f3: compare y vuelva a guardar sobre la versi\u00f3n nueva.</p><div style="display:grid;grid-template-columns:1fr 1fr;gap:10px"><div><b>Lo que est\u00e1 guardado</b><div class="src-box" id="nv-conf-otro">' + h(r.otro) + '</div></div><div><b>Lo suyo (sin guardar)</b><div class="src-box" id="nv-conf-suyo">' + h(r.suyo) + '</div></div></div></div>', 'lg');
    } else { M.refreshFicha(); M.toast('Secci\u00f3n guardada (versi\u00f3n ' + r.ver + ')'); }
  };

  /* NV-D03: retiro de un documentador con tareas abiertas */
  M.novEquipoHtml = function (e) {
    if (M.ME.cara !== 'firma' || (M.ME.rol !== 'T-SOC' && M.ME.rol !== 'T-GER')) { return ''; }
    var d = M.user(e.docId);
    return d && d.activo !== false ? '<button class="btn btn-sm" data-act="novRetiro" data-u="' + d.id + '" id="nv-retiro" style="margin-top:6px">' + I('user') + 'Retiro de ' + h(d.nombre) + '</button>' : '';
  };
  ACT.novRetiro = function (el) {
    var u = M.user(el.getAttribute('data-u')), ts = M.TAREAS.filter(function (t) { return t.responsableId === u.id && !t.hecho && !t.cancelada; }), es = M.ENCARGOS.filter(function (x) { return x.docId === u.id; });
    M.F.nvRet = u.id;
    var ops = M.USERS.filter(function (x) { return x.cara === 'firma' && x.id !== u.id && x.activo !== false; });
    M.modal('<div class="modal-head"><h3>Retiro de ' + h(u.nombre) + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="src-box" id="nv-carga">Carga actual: <b>' + ts.length + ' tarea(s) abiertas</b> en el tablero y <b>' + es.length + ' encargo(s)</b> como documentador. Sus borradores pasan con su historial.</div>' +
      '<div class="fld" style="margin-top:10px"><label>Reasignar todo a</label><select class="in" id="nv-reasig"><option value="">(elija)</option>' + ops.map(function (x) { return '<option value="' + x.id + '">' + h(x.nombre) + ' \u00b7 ' + h(x.rolTxt) + '</option>'; }).join('') + '</select></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="novRetiroOk" id="nv-retiro-ok">Reasignar y desactivar</button></div>', 'md');
  };
  ACT.novRetiroOk = function () {
    var u = M.user(M.F.nvRet), a = M.$('#nv-reasig').value;
    if (!a) { M.toast('No se desactiva sin reasignar antes su carga'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    /* Quien documenta no puede ser quien revisa la calidad ni quien aprueba la emision del mismo encargo */
    var choque = M.ENCARGOS.filter(function (x) { return x.docId === u.id && !x.presentado && (x.qaId === a || x.socioId === a); })[0];
    if (choque) { M.F.nvMsg = 'No se reasigna a ' + M.user(a).nombre + ': es ' + (choque.qaId === a ? 'quien revisa la calidad' : 'la socia que aprueba la emisi\u00f3n') + ' de ' + choque.codigo + ', y quien documenta no puede revisar ni aprobar su propio trabajo. Elija a otra persona'; M.toast(M.F.nvMsg); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    var n = 0, m = 0;
    M.TAREAS.forEach(function (t) { if (t.responsableId === u.id && !t.hecho && !t.cancelada) { t.responsableId = a; t.reasignadaDe = u.id; n++; } });
    M.ENCARGOS.forEach(function (x) { if (x.docId === u.id) { x.docId = a; m++; M.log(x, 'Documentador reasignado de ' + u.nombre + ' a ' + M.user(a).nombre + ' por retiro; borradores e historial pasan completos'); } });
    u.activo = false; u.retiro = M.iso(M.TODAY);
    M.persist(); M.closeModal(); if (M.F.e) { M.refreshFicha(); }
    M.toast(u.nombre + ' desactivado: ' + n + ' tarea(s) y ' + m + ' encargo(s) reasignados');
  };
  M.novPuedeEntrar = function (id) { var u = M.user(id); return !!u && u.activo !== false; };

  /* NV-D04: cambia la administradora del cliente */
  M.novAdmHtml = function (e) {
    if (M.ME.cara !== 'firma') { return ''; }
    var us = M.USERS.filter(function (u) { return u.clienteId === e.clienteId && u.cara === 'cliente' && u.activo !== false; }), adm = us.filter(function (u) { return u.rol === 'C-ADM'; });
    if (!adm.length) { return ''; }
    var otros = us.filter(function (u) { return u.rol !== 'C-ADM'; });
    return '<div class="sec" id="nv-adm"><div class="sec-h">' + I('users') + '<h5>Administrador del cliente</h5></div><div style="display:flex;gap:6px;flex-wrap:wrap"><button class="btn btn-sm" data-act="novRevAdm" data-u="' + adm[0].id + '" id="nv-rev-adm">Revocar a ' + h(adm[0].nombre) + '</button>' + otros.map(function (o) { return '<button class="btn btn-sm btn-primary" data-act="novTransf" data-de="' + adm[0].id + '" data-a="' + o.id + '" id="nv-transf-' + o.id + '">Transferir C-ADM a ' + h(o.nombre) + '</button>'; }).join('') + '</div></div>';
  };
  ACT.novRevAdm = function (el) {
    var u = M.user(el.getAttribute('data-u')), otros = M.USERS.filter(function (x) { return x.clienteId === u.clienteId && x.rol === 'C-ADM' && x.activo !== false && x.id !== u.id; });
    if (!otros.length) { M.toast('No se revoca: el cliente quedar\u00eda sin administrador. Transfiera primero el rol'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    u.activo = false; M.persist(); M.refreshFicha();
  };
  ACT.novTransf = function (el) {
    var de = M.user(el.getAttribute('data-de')), a = M.user(el.getAttribute('data-a')), e = M.F.e;
    a.rol = 'C-ADM'; a.rolTxt = 'Administrador del cliente'; de.activo = false; de.retiro = M.iso(M.TODAY);
    if (M.ACC[a.id]) { M.ACC[a.id].secs = M.FORM_KEYS.slice(); delete M.ACC[a.id].encs; }
    (M.INVIT || []).forEach(function (x) { if (x.clienteId === de.clienteId && !x.invitadoPor) { x.invitadoPor = de.id; } });
    M.log(e, 'Rol C-ADM transferido de ' + de.nombre + ' a ' + a.nombre + '; ' + de.nombre + ' pierde el acceso; sus invitaciones siguen vigentes y lo que envi\u00f3 queda a su nombre');
    M.persist(); M.refreshFicha(); M.toast('C-ADM transferido a ' + a.nombre);
  };

  /* NV-D05: no adelantarse a los pasos */
  M.novOrden = function (e) { return (!e.presentado && !(e.doc && e.doc.pub)) ? (e.aprobadoPor ? 'La emisi\u00f3n est\u00e1 aprobada pero falta publicar la versi\u00f3n: la publica ' + M.user(e.gerenteId).nombre + ' (gerente)' : 'A\u00fan no hay emisi\u00f3n aprobada (C-EMI): la tiene ' + M.user(e.socioId).nombre + ' (socia)') + '. El acuse se carga despu\u00e9s de publicar y presentar' : ''; };

  /* NV-D07: la sesion vence mientras se diligencia: autoguardado y recuperacion */
  M.novExpirar = function () {
    M.persist(); M.$$('.modal-bg').forEach(function (b) { if (b.id !== 'simdock') { b._onClose = null; b.remove(); } });
    M.F.nvRecup = { u: M.ME.id, f: M.iso(M.TODAY) }; M.toast('La sesi\u00f3n venci\u00f3 por inactividad (simulado); lo escrito qued\u00f3 guardado');
  };
  function recup() {
    if (M.F.nvRecup && M.F.nvRecup.u === M.ME.id) { M.F.nvRecup = null; M.F.nvRecupOk = true; M.toast('Se recuper\u00f3 lo que escribi\u00f3 antes de que venciera la sesi\u00f3n'); }
  }
  var pfOrig = ACT.portalForm;
  if (pfOrig) { ACT.portalForm = function (el) { var r = pfOrig(el); recup(); return r; }; }
  var ofOrig = ACT.openForm;
  ACT.openForm = function (el) {
    var r = ofOrig(el);
    if (M.F.nvRecup && M.F.nvRecup.u === M.ME.id) { M.F.nvRecup = null; M.F.nvRecupOk = true; M.toast('Se recuper\u00f3 lo que escribi\u00f3 antes de que venciera la sesi\u00f3n'); }
    return r;
  };

  /* NV-D08: responder sin corregir no cierra la observacion */
  ACT.novObsReabrir = function (el) {
    var e = M.F.e, fk = el.getAttribute('data-f'), q = el.getAttribute('data-k'), oc = e.forms[fk].obsCampo[q];
    oc.estado = 'Abierta'; oc.reabierta = (oc.reabierta || 0) + 1;
    M.log(e, fk + ' \u00b7 observaci\u00f3n reabierta por ' + M.ME.nombre + ': la respuesta no cambi\u00f3 el dato'); M.persist(); M.refreshFicha();
  };
  /* ================= Grupo E: cambios de contexto ================= */
  /* NV-E01 / E02 / E06: reabrir un ano aprobado (RN-PT-111) con lista de impacto antes de aprobar */
  var L2 = M.L;
  function encsAg(ag) { return M.ENCARGOS.filter(function (e) { return e.ag === +ag && !e.corrigeDe; }); }
  function oblsDe(s) { var o = {}; ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) { o[k] = !!(s.obligaciones[k] && s.obligaciones[k].aplica); }); return o; }
  M.novImpacto = function (ag) {
    return encsAg(ag).map(function (e) {
      var cl = M.cliente(e.clienteId), s = L2.sujecion(e), a = oblsDe(e.suj), b = oblsDe(s), v = L2.vencimiento(cl.nit, e.ag).fecha, vc = L2.vencimientoCbc(e.ag).fecha;
      var gana = [], pierde = [];
      ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) { if (b[k] && !a[k]) { gana.push(k); } if (a[k] && !b[k]) { pierde.push(k); } });
      return { e: e, presentado: !!e.presentado, gana: gana, pierde: pierde, v0: M.iso(e.vence), v1: M.iso(v), vc0: M.iso(e.venceCbc), vc1: M.iso(vc), suj: s };
    });
  };
  function parHtml(ag, p) {
    if (M.ME.cara !== 'firma') { return ''; }
    var r = p.reab, x = '<div id="nv-par-' + ag + '" style="margin-top:10px;border-top:1px dashed var(--line-2);padding-top:8px">';
    if (p.estado === 'Aprobado' && (!r || r.estado === 'Cerrada')) { x += '<button class="btn btn-sm" data-act="novParReab" data-ag="' + ag + '" id="nv-par-reab-' + ag + '">' + I('history') + 'Pedir reapertura (RN-PT-111)</button>'; }
    else if (r && r.estado === 'Solicitada') { x += '<div class="src-box">Reapertura pedida por ' + h(M.user(r.por).nombre) + ': ' + h(r.motivo) + '</div><button class="btn btn-sm btn-primary" data-act="novParReabApr" data-ag="' + ag + '" id="nv-par-reabapr-' + ag + '">Aprobar la reapertura</button>'; }
    else if (r && r.estado === 'Abierta') {
      x += '<div class="note amber" id="nv-par-abierta-' + ag + '">A\u00f1o reabierto: ' + h(r.motivo) + '. Al aprobar se recalcula cada encargo del AG; los presentados no se tocan.</div>';
      x += '<div class="fld" style="margin-top:6px"><label>Fuente del cambio (obligatoria)</label><input class="in" data-on="change:novParFuente" data-ag="' + ag + '" id="nv-par-fuente-' + ag + '" value="' + h(r.fuente || '') + '"></div>';
      x += '<button class="btn btn-sm" data-act="novParImp" data-ag="' + ag + '" id="nv-par-imp-' + ag + '">Ver el impacto</button>';
    }
    return x + '</div>';
  }
  var rpOrig = M.renderParams;
  M.renderParams = function () {
    rpOrig();
    [2025, 2026].forEach(function (ag) { var sec = M.$('#tab-params .sec[data-ag="' + ag + '"]'); if (sec) { sec.insertAdjacentHTML('beforeend', parHtml(ag, M.PARAMS[ag])); } });
  };
  ACT.novParReab = function (el) {
    M.F.nvParAg = el.getAttribute('data-ag');
    modalMotivo('Reabrir los par\u00e1metros del AG ' + M.F.nvParAg, 'El a\u00f1o vuelve a Borrador para corregirlo. La socia aprueba la reapertura y despu\u00e9s el cambio; antes de aprobar se ve qu\u00e9 encargos cambian. Lo presentado no se toca.', 'nv-par-reab-ok', 'Pedir la reapertura', 'novParReabOk');
  };
  ACT.novParReabOk = function () {
    var m = motivo(); if (!m) { return; }
    var p = M.PARAMS[M.F.nvParAg]; p.reab = { estado: 'Solicitada', por: M.ME.id, motivo: m, f: M.iso(M.TODAY) };
    p.cambios = p.cambios || []; p.cambios.unshift({ t: M.iso(M.TODAY), por: M.ME.nombre, txt: 'Reapertura pedida: ' + m });
    M.persist(); M.closeModal(); M.renderParams(); M.toast('Reapertura pedida a la socia');
  };
  ACT.novParReabApr = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')];
    if (M.ME.rol !== 'T-SOC') { M.toast('Solo la socia aprueba la reapertura'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    p.reab.estado = 'Abierta'; p.reab.aprobo = M.ME.id; p.estado = 'Borrador'; p.editadoPor = null;
    p.cambios.unshift({ t: M.iso(M.TODAY), por: M.ME.nombre, txt: 'Reapertura aprobada: el a\u00f1o vuelve a Borrador' });
    M.persist(); M.renderParams(); M.toast('AG ' + p.ag + ' reabierto: corrija y vuelva a aprobar');
  };
  M.ON.novParFuente = function (el) { var p = M.PARAMS[el.getAttribute('data-ag')]; p.reab.fuente = el.value.trim(); M.persist(); };
  function impHtml(ag) {
    var im = M.novImpacto(ag), nC = 0;
    var rows = im.map(function (r) {
      var mv = r.v0 !== r.v1 || r.vc0 !== r.vc1, ch = r.gana.length || r.pierde.length || mv; if (ch) { nC++; }
      return '<tr id="nv-imp-' + r.e.id + '"><td>' + h(M.cliente(r.e.clienteId).nombre) + '</td><td>' + (r.presentado ? '<span class="pill t-slate">Presentado: solo alerta</span>' : '') + (r.gana.length ? '<span class="pill t-green">Gana ' + r.gana.join(', ') + '</span>' : '') + (r.pierde.length ? '<span class="pill t-red">Pierde ' + r.pierde.join(', ') + '</span>' : '') + (mv ? '<span class="pill t-amber">Vence ' + M.fd(M.parseIso(r.v0)) + ' > ' + M.fd(M.parseIso(r.v1)) + '</span>' : '') + (!ch ? '<span class="muted">Sin cambio</span>' : '') + '</td></tr>';
    }).join('');
    return { n: im.length, cambian: nC, html: '<table class="dt" id="nv-imp"><thead><tr><th>Encargo</th><th>Qu\u00e9 cambia</th></tr></thead><tbody>' + rows + '</tbody></table>' };
  }
  ACT.novParImp = function (el) {
    var ag = el.getAttribute('data-ag'), x = impHtml(ag);
    M.F.nvImpVisto = ag;
    M.modal('<div class="modal-head"><h3>Impacto de los par\u00e1metros del AG ' + ag + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="src-box" id="nv-imp-res">' + x.n + ' encargo(s) del AG; ' + x.cambian + ' cambian.</div>' + x.html + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button></div>', 'lg');
  };
  var apOrig = ACT.aprobarParams;
  ACT.aprobarParams = function (el) {
    var ag = el.getAttribute('data-ag'), p = M.PARAMS[ag];
    if (!p.reab || p.reab.estado !== 'Abierta') { return apOrig(el); }
    if (!p.reab.fuente) { M.toast('Escriba la fuente del cambio antes de aprobar'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (M.F.nvImpVisto !== ag) { M.toast('Vea primero la lista de impacto (P4)'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    var im = M.novImpacto(ag), r = apOrig(el); if (!r) { return r; }
    M.F.nvImpVisto = null; p.reab.estado = 'Cerrada'; p.reabHist = (p.reabHist || []).concat([p.reab]);
    var res = { movidos: 0, cambios: 0, alertas: 0 };
    im.forEach(function (x) {
      var e = x.e, mv = x.v0 !== x.v1 || x.vc0 !== x.vc1;
      if (x.presentado) { { e.alertaParams = 'Par\u00e1metros del AG ' + ag + ' corregidos tras presentar: revisar si procede una correcci\u00f3n'; M.log(e, e.alertaParams + ' (' + p.reab.fuente + '). No se toc\u00f3 nada'); res.alertas++; } return; }
      e.suj = x.suj;
      if (x.gana.length || x.pierde.length) { e.oblCambio = { gana: x.gana, pierde: x.pierde, f: M.iso(M.TODAY) }; M.log(e, 'Recalculo por par\u00e1metros (' + p.reab.fuente + '): ' + (x.gana.length ? 'gana ' + x.gana.join(', ') : '') + (x.pierde.length ? ' pierde ' + x.pierde.join(', ') : '') + '. Confirmar el alcance'); res.cambios++; }
      if (mv) {
        var dh = L2.habilesEntre(M.parseIso(x.v0), M.parseIso(x.v1));
        e.vence = M.parseIso(x.v1); e.venceCbc = M.parseIso(x.vc1); e.diasRestantes = (e.diasRestantes || 0) + (x.v1 > x.v0 ? dh : -L2.habilesEntre(M.parseIso(x.v1), M.parseIso(x.v0)));
        M.PROGS.forEach(function (q) { if (q.encId === e.id && q.estado !== 'Cumplida' && q.estado !== 'Cancelada') { q.vence = q.obl === 'CBC' ? x.vc1 : x.v1; } });
        M.TAREAS.forEach(function (t) { if (t.encId === e.id && !t.hecho) { t.vence = t.obl === 'CBC' ? x.vc1 : x.v1; } });
        M.log(e, 'Vencimiento movido de ' + M.fd(M.parseIso(x.v0)) + ' a ' + M.fd(M.parseIso(x.v1)) + ' (' + p.reab.fuente + '). Programaciones y tareas reprogramadas, no duplicadas. Aviso a ' + M.user(e.gerenteId || 'u-ger').nombre);
        M.F.nvAvisos = (M.F.nvAvisos || []).concat([{ u: e.gerenteId || 'u-ger', enc: e.id }]); res.movidos++;
      }
      e.sem = L2.semaforo(e);
    });
    p.cambios.unshift({ t: M.iso(M.TODAY), por: M.ME.nombre, txt: 'Aprobado tras reapertura: ' + res.movidos + ' vencimiento(s) movidos, ' + res.cambios + ' encargo(s) con obligaciones distintas, ' + res.alertas + ' alerta(s) a presentados' });
    M.F.nvParRes = res; M.persist(); M.renderParams(); return r;
  };

  /* NV-E03: el cliente deja de estar obligado (EEFF corregidos) */
  M.novContextoHtml = function (e) {
    if (M.ME.cara !== 'firma' || e.presentado || e.lateral) { return ''; }
    var x = '<div class="sec" id="nv-ctx"><div class="sec-h">' + I('settings') + '<h5>Cambios de contexto</h5></div><div style="display:flex;gap:6px;flex-wrap:wrap">';
    x += '<button class="btn btn-sm" data-act="novEeffc" id="nv-eeffc">EEFF corregidos</button><button class="btn btn-sm" data-act="novVt" id="nv-vt">Vinculado no informado</button><button class="btn btn-sm" data-act="novRz" id="nv-rz">Cambio de raz\u00f3n social</button></div>';
    var pend = Object.keys(e.noAplica || {}).filter(function (k) { return e.noAplica[k].auto && !e.noAplica[k].ok; });
    if (pend.length) { x += '<div class="note amber" style="margin-top:8px" id="nv-dec">Ya no aplican: ' + pend.map(function (k) { return M.OBL_CORTO[k]; }).join(', ') + '. El trabajo hecho se conserva. Decide la socia: <button class="btn btn-sm" data-act="novReducir" id="nv-reducir">Reducir el alcance</button> o cerrar el encargo.</div>'; }
    return x + '</div>';
  };
  ACT.novEeffc = function () {
    var e = M.F.e;
    M.modal('<div class="modal-head"><h3>EEFF corregidos</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="fld"><label>Patrimonio bruto ($)</label><input class="in" id="nv-pat" value="' + (e.patrimonio || 0) + '"></div><div class="fld"><label>Ingresos brutos ($)</label><input class="in" id="nv-ingr" value="' + (e.ingresos || 0) + '"></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="novEeffcOk" id="nv-eeffc-ok">Aceptar y recalcular</button></div>', 'md');
  };
  ACT.novEeffcOk = function () {
    var e = M.F.e, pat = +String(M.$('#nv-pat').value).replace(/\D/g, ''), ing = +String(M.$('#nv-ingr').value).replace(/\D/g, '');
    e.eeffHist = (e.eeffHist || []).concat([{ patrimonio: e.patrimonio, ingresos: e.ingresos, f: M.iso(M.TODAY), u: M.ME.id }]);
    e.patrimonio = pat; e.ingresos = ing; var s = L2.sujecion(e), b = oblsDe(s), sale = [];
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) { if (e.alcance[k] && !b[k] && ['Presentada', 'Notificada', 'No aplica'].indexOf(e.oblEstado[k].estado) < 0) { sale.push(k); e.noAplica = e.noAplica || {}; e.noAplica[k] = { ok: false, auto: true, soporte: 'EEFF corregidos del ' + M.fd(M.TODAY), motivo: 'Con los EEFF corregidos ya no supera el umbral (RN-PT-108)', u: M.ME.id, f: M.iso(M.TODAY) }; } });
    e.suj = s;
    M.log(e, 'EEFF corregidos aceptados por ' + M.ME.nombre + ': ' + (sale.length ? sale.map(function (k) { return M.OBL_CORTO[k]; }).join(', ') + ' pasan a No aplica (pendiente de la socia)' : 'las obligaciones no cambian') + (b.DI && s.obligaciones.DI.motivo.indexOf('no cooperante') >= 0 ? '. La DI sigue: hay operaciones con jurisdicci\u00f3n no cooperante' : ''));
    M.F.nvSale = sale; M.persist(); M.closeModal(); M.refreshFicha();
  };
  ACT.novReducir = function () {
    var e = M.F.e; if (!soloSocio()) { return; }
    var ks = Object.keys(e.noAplica || {}).filter(function (k) { return e.noAplica[k].auto && !e.noAplica[k].ok; });
    ks.forEach(function (k) { ACT.novNaApr({ getAttribute: function () { return k; } }); });
    M.log(e, 'La socia redujo el alcance: ' + ks.map(function (k) { return M.OBL_CORTO[k]; }).join(', ') + ' en No aplica con soporte; el trabajo hecho se conserva');
    M.persist(); M.refreshFicha();
  };

  /* NV-E04: aparece tarde un vinculado no informado */
  ACT.novVt = function () {
    var ps = (L2.param(M.F.e.ag).jnc || []).slice(0, 6).concat(['Estados Unidos', 'Panam\u00e1']);
    M.modal('<div class="modal-head"><h3>Vinculado no informado</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="fld"><label>Nombre</label><input class="in" id="nv-vt-nombre"></div><div class="fld"><label>Pa\u00eds</label><select class="in" id="nv-vt-pais">' + ps.map(function (x) { return '<option>' + h(x) + '</option>'; }).join('') + '</select></div><div class="fld"><label>Principal del pr\u00e9stamo recibido ($)</label><input class="in" id="nv-vt-monto"></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="novVtOk" id="nv-vt-ok">Agregar y ver la cascada</button></div>', 'md');
  };
  ACT.novVtOk = function () {
    var e = M.F.e, nom = M.$('#nv-vt-nombre').value.trim(), pais = M.$('#nv-vt-pais').value, pr = +String(M.$('#nv-vt-monto').value).replace(/\D/g, '');
    if (!nom || !(pr > 0)) { M.toast('Nombre y principal son obligatorios'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    var vid = 'v-tarde-' + e.id; e.vinculados.push({ id: vid, nombre: nom, pais: pais, tipoVinc: 1, taxId: 'XX-' + e.id, ciudad: '', tardio: M.iso(M.TODAY) });
    e.operaciones.push({ id: 'op-tarde-' + e.id, tipo: '42', vinculadoId: vid, monto: Math.round(pr * 0.08), principal: pr, metodo: 'PC', tardia: true });
    var jnc = L2.isJnc(pais, e.ag), a = e.alcance, s = L2.sujecion(e), b = oblsDe(s), nuevas = [];
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      if (b[k] && !a[k]) {
        a[k] = true; e.oblEstado[k] = { estado: 'Pendiente', acuse: '' }; nuevas.push(k);
        var tpl = M.PROGS.filter(function (q) { return q.obl === k; })[0] || {}, vence = M.venceObl(e, k);
        M.PROGS.push({ id: 'pg-' + e.id + '-' + k, encId: e.id, obl: k, flujo: M.FLUJO_POR_OBL[k], diasAntes: tpl.diasAntes || 60, vence: M.iso(vence), activa: true, responsableId: k === 'DI' || k === 'CBC' ? 'u-ger' : 'u-doc', tablero: 'Encargos PT', estado: 'Programada', nueva: 'Vinculado tard\u00edo' });
      }
    });
    e.suj = s; e.matrizEstado = 'Desactualizado'; e.rangoEstado = 'Desactualizado';
    var nd = M.marcarDesact(e, 'rango', 'Vinculado tard\u00edo ' + nom);
    if (e.arrPor) { e.arrHist = (e.arrHist || []).concat([{ aprobo: e.arrPor, revirtio: M.ME.id, f: M.iso(M.TODAY), motivo: 'Vinculado tard\u00edo ' + nom, etapa: e.etapa }]); e.arrPor = null; e.arrReq = true; }
    M.log(e, 'Vinculado no informado agregado: ' + nom + ' (' + pais + (jnc ? ', JNC' : '') + '). Matriz y rango Desactualizado; ' + nd + ' nodo(s) y el paquete DI Desactualizado' + (e.arrReq ? '; C-ARR requiere re-aprobaci\u00f3n' : '') + (nuevas.length ? '; obligaci\u00f3n nueva: ' + nuevas.join(', ') + ' con su programaci\u00f3n' : ''));
    M.F.nvNuevas = nuevas; M.persist(); M.closeModal(); M.refreshFicha();
  };

  /* NV-E05: cambio de razon social (lo publicado conserva el nombre de su fecha) */
  ACT.novRz = function () {
    var cl = M.cliente(M.F.e.clienteId);
    M.modal('<div class="modal-head"><h3>Cambio de raz\u00f3n social</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="fld"><label>Raz\u00f3n social nueva</label><input class="in" id="nv-rz-nombre" value="' + h(cl.nombre) + '"></div><div class="fld"><label>NIT</label><input class="in" id="nv-rz-nit" value="' + h(cl.nit) + '"></div><div class="muted" style="font-size:11.5px">Si cambia el NIT se crea un cliente nuevo enlazado; lo publicado no cambia.</div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="novRzOk" id="nv-rz-ok">Guardar</button></div>', 'md');
  };
  ACT.novRzOk = function () {
    var e = M.F.e, cl = M.cliente(e.clienteId), nom = M.$('#nv-rz-nombre').value.trim(), nit = M.$('#nv-rz-nit').value.replace(/\D/g, '');
    if (nit !== String(cl.nit)) {
      var n = JSON.parse(JSON.stringify(cl)); n.id = cl.id + '-n'; n.nombre = nom; n.nit = nit; n.enlazadoDe = cl.id; M.CLIENTES.push(n);
      M.log(e, 'Cambio de NIT: se cre\u00f3 el cliente nuevo ' + nom + ' enlazado a ' + cl.nombre + '; este encargo y lo publicado no cambian');
      M.persist(); M.closeModal(); M.refreshFicha(); return;
    }
    var old = cl.nombre;
    M.ENCARGOS.forEach(function (x) { if (x.clienteId !== cl.id || !x.doc) { return; } if (x.doc.pub && !x.doc.pub.cliente) { x.doc.pub.cliente = old; } (x.doc.hist || []).forEach(function (v) { if (!v.cliente) { v.cliente = old; } }); M.log(x, 'Raz\u00f3n social cambiada de ' + old + ' a ' + nom + ' (mismo NIT). Lo publicado conserva el nombre de su fecha'); });
    cl.nombres = (cl.nombres || []).concat([{ nombre: old, hasta: M.iso(M.TODAY) }]); cl.nombre = nom;
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Raz\u00f3n social actualizada');
  };
  var pubOrig = ACT.fPublicar;
  ACT.fPublicar = function (el) { var r = pubOrig(el); var e = M.F.e; if (r && e && e.doc && e.doc.pub) { e.doc.pub.cliente = M.cliente(e.clienteId).nombre; } return r; };
  var ent2 = M.entregablesHtml;
  M.entregablesHtml = function (e) {
    var s = ent2(e), p = e.doc && e.doc.pub;
    if (!p) { return s; }
    return enEntregables(s, '<div class="muted" style="font-size:11.5px" id="nv-pub-cli">Versi\u00f3n ' + p.v + ' emitida a nombre de ' + h(p.cliente || M.cliente(e.clienteId).nombre) + '</div>');
  };
  /* ================= Grupos F (DIAN y terceros) y G (fallas del sistema) ================= */
  M.novLabFgHtml = function (e) {
    if (M.ME.cara !== 'firma' || e.presentado || e.lateral) { return ''; }
    var x = '<div class="sec" id="nv-labfg"><div class="sec-h">' + I('alert') + '<h5>Laboratorio DIAN y fallas del sistema</h5></div><div style="display:flex;gap:6px;flex-wrap:wrap">' +
      '<button class="btn btn-sm" data-act="novDianResp" data-r="RECH" id="nv-dian-rech">Respuesta DIAN: RECHAZADO (KDM-12)</button>' +
      '<button class="btn btn-sm" data-act="novDianResp" data-r="OK" id="nv-dian-ok">Regenerar y reintentar</button>' +
      '<button class="btn btn-sm" data-act="novIaFallo" id="nv-ia-fallo">La IA no responde (pr\u00f3ximo intento)</button>' +
      '<button class="btn btn-sm" data-act="novUpCorte" id="nv-up-corte">Subir EEFF 60 MB con corte</button>' +
      (e.subida && e.subida.estado === 'Interrumpida' ? '<button class="btn btn-sm btn-primary" data-act="novUpRean" id="nv-up-rean">Reanudar la subida (' + e.subida.recibido + ' de ' + e.subida.tam + ' MB)</button>' : '') + '</div>';
    var it = (e.xml && e.xml.intentos) || [];
    if (it.length) { x += '<div id="nv-xml-int" style="margin-top:8px">' + it.map(function (i) { return '<div class="obl-row"><span class="pill ' + (i.resp === 'EXITOSO' ? 't-green' : 't-rose') + '">' + i.resp + '</span><span>Intento ' + i.n + ' \u00b7 ' + h(i.nombre) + '</span></div>'; }).join('') + '</div>'; }
    return x + '</div>';
  };

  /* NV-F01: la DIAN rechaza el XML 1125 */
  ACT.novDianResp = function (el) {
    var e = M.F.e, r = el.getAttribute('data-r'); e.xml = e.xml || { intentos: [] };
    var n = e.xml.intentos.length + 1, nom = 'Dmuisca_1125_' + e.codigo + '_intento' + n + '.xml', ops = e.operaciones || [];
    if (r === 'RECH') {
      var errs = [{ casilla: 'Casilla 42 (monto de la operaci\u00f3n)', celda: 'D2', op: ops[0] && ops[0].id, txt: 'El monto no coincide con el total del tipo de operaci\u00f3n' }, { casilla: 'Casilla 18 (identificaci\u00f3n del vinculado)', celda: 'B3', op: ops[1] && ops[1].id, txt: 'Identificaci\u00f3n del vinculado no v\u00e1lida' }];
      e.xml.intentos.push({ n: n, nombre: nom, resp: 'RECHAZADO', errores: errs, f: M.iso(M.TODAY) }); e.dianRech = true; e.sem = M.L.semaforo(e);
      M.log(e, 'Respuesta DIAN RECHAZADO del XML 1125 (intento ' + n + ', ' + nom + '): ' + errs.length + ' error(es). La DI no cambia de estado');
      M.persist(); M.refreshFicha();
      M.modal('<div class="modal-head"><h3>XML 1125 rechazado (intento ' + n + ')</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body" id="nv-dian-res">' + errs.map(function (x, i) { return '<div class="obl-row"><span class="pill t-rose">' + h(x.casilla) + '</span><span>' + h(x.txt) + '</span><span class="sp"></span><button class="btn btn-sm" data-act="novDianCelda" data-c="' + x.celda + '" id="nv-dian-celda-' + i + '">Ir a la celda ' + x.celda + '</button></div>'; }).join('') + '<div class="muted" style="margin-top:8px">Intentos: ' + n + '. Cada XML queda guardado con su respuesta.</div></div>', 'md');
      return;
    }
    e.xml.intentos.push({ n: n, nombre: nom, resp: 'EXITOSO', f: M.iso(M.TODAY) }); e.dianRech = false; e.sem = M.L.semaforo(e);
    M.log(e, 'XML 1125 regenerado y reenviado (intento ' + n + '): respuesta EXITOSO'); M.persist(); M.refreshFicha();
  };
  ACT.novDianCelda = function (el) { var e = M.F.e; M.F.nvCelda = el.getAttribute('data-c'); M.closeModal(); M.openEnc(e.id, 'matriz'); M.toast('Celda ' + M.F.nvCelda + ' de la matriz'); };
  var semOrig = M.L.semaforo;
  M.L.semaforo = function (e) {
    var s = semOrig(e);
    if (e.dianRech && e.vence && !e.presentado) { var dh = M.L.habilesEntre(M.TODAY, e.vence); if (dh <= 5) { return { c: 'rojo', txt: 'XML 1125 rechazado y vence en ' + dh + ' d\u00eda(s) h\u00e1bil(es)' }; } }
    return s;
  };

  /* NV-F02: la firma electronica del cliente esta vencida (tarea 3 dias habiles antes, escala a la socia) */
  M.novIfeFecha = function (e) { var d = new Date(e.vence.getTime()), k = 0; while (k < 3) { d = M.addDays(d, -1); if (M.L.esHabil(d)) { k++; } } return d; };
  function ifeRevisar() {
    M.ENCARGOS.forEach(function (e) {
      if (e.presentado || e.lateral || e.borrador || !e.alcance || !e.alcance.DI || !e.vence) { return; }
      var t = e.ifeTarea;
      if (!t && M.TODAY >= M.novIfeFecha(e)) { e.ifeTarea = { titulo: 'Verificar RUT e IFE del representante', resp: 'c-adm', creada: M.iso(M.TODAY), vence: M.iso(e.vence), hecho: false }; M.log(e, 'Tarea del cliente creada: Verificar RUT e IFE (3 d\u00edas h\u00e1biles antes del vencimiento)'); return; }
      if (t && !t.hecho && !t.escalada && M.iso(M.TODAY) > t.creada) { t.escalada = 'u-soc'; e.exposicion = 'Firma electr\u00f3nica del cliente sin verificar; vence el ' + M.fd(e.vence); M.log(e, 'La tarea Verificar RUT e IFE no se marc\u00f3: escala a ' + M.user('u-soc').nombre + '. ' + e.exposicion); }
    });
  }
  ACT.novIfeOk = function () { var e = M.F.e; e.ifeTarea.hecho = true; M.log(e, 'RUT e IFE verificados por ' + M.ME.nombre); M.persist(); M.refreshFicha(); };
  var carOrig = M.renderCartera;
  M.renderCartera = function () {
    carOrig();
    var ex = M.encVisibles().filter(function (e) { return e.exposicion && !e.presentado; }), box = M.$('#tab-cartera');
    if (ex.length && box) { box.insertAdjacentHTML('beforeend', '<div class="sec" id="nv-expo" style="margin-top:12px"><div class="sec-h">' + I('alert') + '<h5>Exposici\u00f3n por terceros</h5></div>' + ex.map(function (e) { return '<div class="obl-row"><span class="pill t-rose">' + h(M.cliente(e.clienteId).nombre) + '</span><span>' + h(e.exposicion) + '</span></div>'; }).join('') + '</div>'); }
  };

  /* NV-G01: el worker estuvo caido: cada disparo vencido sale una vez, marcado tardio; lo que ya paso se ofrece para omitir */
  var avOrig = M.avanzarDias;
  M.avanzarDias = function (n) {
    var antes = M.TODAY, hasta = M.addDays(M.TODAY, n), omit = [];
    M.PROGS.forEach(function (p) {
      var e = M.enc(p.encId); if (!p.activa || p.estado !== 'Programada' || e.borrador) { return; }
      var d = M.disparoDe(p); if (!(d < antes && d <= hasta)) { return; }
      if (M.COLUMNAS.indexOf(e.etapa) > M.FLUJOS[p.flujo].pasos[0].col) { p.estado = 'Por revisar'; p.nvTarde = M.iso(d); omit.push(p); M.log(e, 'Worker: ' + p.flujo + ' ten\u00eda que dispararse el ' + M.fd(d) + ', pero el encargo ya pas\u00f3 esa etapa: se ofrece omitirlo (P10)'); }
    });
    var disp = avOrig(n);
    disp.forEach(function (p) { var d = M.disparoDe(p); if (d < antes) { var t = M.tarea(p.tareaId); t.tardio = M.iso(d); M.log(M.enc(p.encId), 'Disparo tard\u00edo de ' + p.flujo + ' (tarea ' + t.codigo + '): le tocaba el ' + M.fd(d)); } });
    ifeRevisar();
    M.F.nvOmit = omit.map(function (p) { return p.id; });
    if (omit.length) {
      M.modal('<div class="modal-head"><h3>Disparos que ya no tienen sentido</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body" id="nv-tard">' + omit.map(function (p) { var e = M.enc(p.encId); return '<div class="obl-row"><span>' + h(p.flujo) + ' \u00b7 ' + h(M.cliente(e.clienteId).nombre) + ' (le tocaba el ' + M.fd(M.parseIso(p.nvTarde)) + '; etapa actual: ' + h(e.etapa) + ')</span><span class="sp"></span><button class="btn btn-sm" data-act="novTardOmit" data-id="' + p.id + '" id="nv-tard-omit-' + p.id + '">Omitir</button><button class="btn btn-sm" data-act="novTardDisp" data-id="' + p.id + '" id="nv-tard-disp-' + p.id + '">Disparar</button></div>'; }).join('') + '</div>', 'lg');
    }
    M.persist(); return disp;
  };
  function progId(id) { return M.PROGS.filter(function (q) { return q.id === id; })[0]; }
  ACT.novTardOmit = function (el) { var p = progId(el.getAttribute('data-id')); p.estado = 'Omitida'; M.log(M.enc(p.encId), p.flujo + ' omitido por ' + M.ME.nombre + ': la etapa ya hab\u00eda pasado'); el.closest('.obl-row').remove(); M.persist(); };
  ACT.novTardDisp = function (el) { var p = progId(el.getAttribute('data-id')); p.estado = 'Programada'; var t = M.disparar(p, true); t.tardio = p.nvTarde; el.closest('.obl-row').remove(); M.persist(); };

  /* NV-G02: un flujo se dispara dos veces: llave de idempotencia encargo + obligacion + programacion */
  M.novLlave = function (p) { return p.encId + '|' + p.obl + '|' + p.id; };
  var dispOrig = M.disparar;
  M.disparar = function (p, silent) {
    var k = M.novLlave(p), ex = M.TAREAS.filter(function (t) { return t.idem === k && !t.cancelada; })[0];
    if (ex && !p.tareaId) { p.tareaId = ex.id; p.estado = 'Disparada'; M.F.nvIdem = (M.F.nvIdem || 0) + 1; M.log(M.enc(p.encId), 'Reintento de ' + p.flujo + ' con la misma llave (' + k + '): no se cre\u00f3 otra tarea; sigue ' + ex.codigo); M.persist(); return ex; }
    var t = dispOrig(p, silent); if (t && !t.idem) { t.idem = k; } return t;
  };

  /* NV-G03: archivar la tarea que creo el flujo (nunca se borra) */
  M.novArchBtn = function (t) { return t.archivada ? '' : '<button class="btn btn-sm" data-act="novArch" data-tid="' + t.id + '" id="nv-arch">Archivar</button>'; };
  ACT.novArch = function (el) { var t = M.tarea(el.getAttribute('data-tid')); t.archivada = { u: M.ME.id, f: M.iso(M.TODAY) }; M.log(M.enc(t.encId), 'Tarea ' + t.codigo + ' del flujo ' + t.flujo + ' archivada por ' + M.ME.nombre + ' (no se borra)'); M.persist(); M.closeModal(); M.refreshAll(); };
  ACT.novArchRest = function (el) { var t = M.tarea(el.getAttribute('data-tid')); t.archHist = (t.archHist || []).concat([t.archivada]); t.archivada = null; M.log(M.enc(t.encId), 'Tarea ' + t.codigo + ' restaurada por ' + M.ME.nombre + ' con su historial'); M.persist(); M.refreshAll(); if (M.F.e) { M.refreshFicha(); } };

  /* Lateral de la ficha: tarea del cliente (F02), acuse en archivo (F03), tareas archivadas (G03) */
  var eqOrig = M.novEquipoHtml;
  M.novEquipoHtml = function (e) {
    var x = eqOrig(e), ar = M.TAREAS.filter(function (t) { return t.encId === e.id && t.archivada; });
    if (ar.length && M.ME.cara === 'firma') { x += '<div class="note amber" id="nv-arch-alert" style="margin-top:6px">Tarea del flujo archivada: ' + ar.map(function (t) { return t.codigo + ' <button class="btn btn-sm" data-act="novArchRest" data-tid="' + t.id + '" id="nv-arch-rest-' + t.id + '">Restaurar</button>'; }).join(' ') + '</div>'; }
    if (e.ifeTarea && !e.ifeTarea.hecho) { x += '<div class="note ' + (e.ifeTarea.escalada ? 'red' : 'amber') + '" id="nv-ife" style="margin-top:6px">' + h(e.ifeTarea.titulo) + (e.ifeTarea.escalada ? ' \u00b7 escalada a la socia' : '') + (M.ME.cara === 'cliente' ? ' <button class="btn btn-sm" data-act="novIfeOk" id="nv-ife-ok">Marcar verificado</button>' : '') + '</div>'; }

    return x;
  };

  /* NV-F03: un acuse que no corresponde (NIT, ano o formulario distinto) */
  /* (el acuse que no corresponde se rechaza en el mismo dialogo de carga: doc.js, acuseOk) */

  /* NV-F04: requerimiento de la DIAN despues de presentado */
  var btnOrig = M.novBtns;
  M.novBtns = function (e) {
    var x = btnOrig(e);
    if (e.presentado && M.ME.cara === 'firma' && !e.reqDian && !e.corrigeDe) { x += '<button class="btn btn-sm" data-act="novReq" id="nv-req">' + I('alert') + 'Registrar requerimiento DIAN</button>'; }
    if (e.reqDian) { x += '<span class="pill t-red" id="nv-req-pill">Requerimiento sobre ' + M.OBL_CORTO[e.reqDian.obl] + ': expediente congelado</span>'; }
    return x;
  };
  ACT.novReq = function () {
    M.modal('<div class="modal-head"><h3>Requerimiento de la DIAN</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="fld"><label>Obligaci\u00f3n</label><select class="in" id="nv-req-obl"><option value="IL">Informe local</option><option value="DI">Declaraci\u00f3n informativa</option></select></div><div class="fld"><label>Fecha de notificaci\u00f3n</label><input class="in" type="date" id="nv-req-f" value="' + M.iso(M.TODAY) + '"></div><div class="muted" style="font-size:11.5px">Plazo de respuesta del requerimiento ordinario: 3 meses (ET 707) [Verificar con asesor].</div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="novReqOk" id="nv-req-ok">Registrar</button></div>', 'md');
  };
  ACT.novReqOk = function () {
    var e = M.F.e, k = M.$('#nv-req-obl').value, f = M.parseIso(M.$('#nv-req-f').value), plazo = new Date(f.getFullYear(), f.getMonth() + 3, f.getDate());
    var n = {}; for (var x in e) { n[x] = e[x]; }
    ['vinculados', 'operaciones', 'forms', 'comparables', 'hallazgos'].forEach(function (q) { n[q] = JSON.parse(JSON.stringify(e[q] || [])); });
    n.id = e.id + '-r1'; n.codigo = e.codigo + '-R1'; n.etapa = 'An\u00e1lisis'; n.presentado = false; n.lateral = null; n.doc = null; n.aprobadoPor = null; n.reqDian = null; n.correcciones = [];
    n.atiendeReq = { de: e.id, obl: k, f: M.iso(f), plazo: M.iso(plazo) }; n.vence = plazo; n.diasRestantes = 20;
    n.alcance = { DI: k === 'DI', IL: k === 'IL', IM: false, CBC: false }; n.manual = n.alcance;
    n.oblEstado = {}; ['DI', 'IL', 'IM', 'CBC'].forEach(function (q) { n.oblEstado[q] = { estado: q === k ? 'Pendiente' : 'No aplica', acuse: '' }; });
    n.bitacora = [{ f: M.iso(M.TODAY), u: M.ME.id, t: 'Encargo de atenci\u00f3n del requerimiento sobre ' + M.OBL_CORTO[k] + ' de ' + e.codigo + '; responder antes del ' + M.fd(plazo) }];
    n.sem = M.L.semaforo(n); M.ENCARGOS.push(n);
    var nT = M.TAREAS.length + 1; M.TAREAS.push({ id: M.uid('tk'), codigo: 'T-PT-' + ('000' + nT).slice(-4), encId: n.id, obl: k, flujo: M.FLUJO_POR_OBL[k], paso: 0, responsableId: 'u-ger', creada: M.iso(M.TODAY), vence: M.iso(plazo), hecho: false, nueva: true });
    e.reqDian = { obl: k, f: M.iso(f), plazo: M.iso(plazo), atencion: n.id }; e.congelado = true;
    M.log(e, 'Requerimiento ordinario sobre ' + M.OBL_CORTO[k] + ' notificado el ' + M.fd(f) + ': encargo de atenci\u00f3n ' + n.codigo + ' con plazo ' + M.fd(plazo) + '. El expediente original queda congelado');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Requerimiento registrado: ' + n.codigo);
  };
  var subOrig = M.subir;
  M.subir = function (e, fk, k) {
    if (e && e.congelado) { M.F.nvBloq = (M.F.nvBloq || 0) + 1; M.log(e, 'Intento bloqueado de cambiar el expediente congelado por el requerimiento (' + M.ME.nombre + ')'); return { nombre: '', toast: 'Expediente congelado por el requerimiento de la DIAN' }; }
    return subOrig.apply(this, arguments);
  };
  var corrOrig = ACT.novCorr;
  ACT.novCorr = function (el) {
    var r = corrOrig(el), e = M.F.e, s = M.$('#nv-sit');
    if (e && e.reqDian && s) { s.value = 'req'; Array.prototype.forEach.call(s.options, function (o) { if (o.value === 'vol') { o.disabled = true; } }); s.dispatchEvent(new Event('change', { bubbles: true })); }
    return r;
  };

  /* NV-G04: la IA no responde o inventa una cifra (AiUsageLog) */
  ACT.novIaFallo = function () { var e = M.F.e; e.iaFalla = 1; M.toast('El pr\u00f3ximo borrador IA fallar\u00e1 por tiempo agotado (simulado)'); };
  var genOrig = ACT.ndGen;
  ACT.ndGen = function (el) {
    var e = M.F.e, c = el.getAttribute('data-node'); e.aiUsageLog = e.aiUsageLog || [];
    if (e.iaFalla > 0) {
      e.iaFalla--; e.aiUsageLog.push({ f: M.iso(M.TODAY), u: M.ME.id, nodo: c, res: 'Tiempo agotado', tokens: 0 });
      M.log(e, 'Borrador IA del ' + c + ' fall\u00f3: el proveedor no respondi\u00f3 a tiempo. El nodo no cambi\u00f3; intento registrado en AiUsageLog');
      M.persist(); M.refreshFicha(); M.toast('La IA no respondi\u00f3: el ' + c + ' qued\u00f3 como estaba; reintente'); return false;
    }
    var r = genOrig(el); if (r) { var s = e.doc.nodos[c]; e.aiUsageLog.push({ f: M.iso(M.TODAY), u: M.ME.id, nodo: c, res: /\[\[validacion/.test(s.texto || '') ? 'Borrador con cifra sin fuente' : 'Borrador', tokens: 1800 }); M.persist(); }
    return r;
  };

  /* NV-G05: una subida grande se corta a la mitad y se reanuda */
  ACT.novUpCorte = function () {
    var e = M.F.e; e.subida = { nombre: 'eeff-2025-firmados.pdf', tam: 60, recibido: 30, estado: 'Interrumpida', f: M.iso(M.TODAY) };
    M.log(e, 'Subida de eeff-2025-firmados.pdf (60 MB) interrumpida en el 50 %: no se registra un archivo incompleto'); M.persist(); M.refreshFicha();
  };
  ACT.novUpRean = function () {
    var e = M.F.e, s = e.subida; s.reanudadaDesde = s.recibido; s.recibido = s.tam;
    var r = subOrig(e, 'MAT', 'eeff'), f = e.forms.MAT; f.datos = f.datos || {}; f.datos.eeff = r.nombre;
    var x = (e.expediente || []).filter(function (q) { return q.nombre === r.nombre; }).slice(-1)[0];
    s.estado = 'Completa'; s.shaOk = !!(x && x.sha && x.sha.length === 64);
    M.log(e, 'Subida reanudada desde ' + s.reanudadaDesde + ' MB y completada; huella verificada: ' + (s.shaOk ? 'coincide' : 'NO coincide')); M.persist(); M.refreshFicha();
  };
})();
