/* Novedades: suspender, reanudar, cancelar y deshacer la cancelacion de un encargo (RN-PT-100 a 103),
   iguales al sistema real (PtLateral y PtEncargosService.Suspender). Nada se borra, el motivo es obligatorio,
   el impacto se ve antes de confirmar, lo legal sigue corriendo y lo atrasado no sale en rafaga: queda por revisar. */
(function () {
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT;

  function progsDe(e) { return M.PROGS.filter(function (p) { return p.encId === e.id; }); }
  function tareasDe(e) { return M.TAREAS.filter(function (t) { return t.encId === e.id; }); }
  function dias(a, b) { return Math.round((M.parseIso(b) - M.parseIso(a)) / 86400000); }
  function esSocioRol() { return M.ME.cara === 'firma' && M.ME.rol === 'T-SOC'; }
  function esDerivado(e) { return !!(e.corrigeDe || e.atiendeReq); }
  /* Quien suspende y reanuda: el socio y, si el ano lo permite (opcion GerenteSuspende), tambien el gerente.
     Cancelar y deshacer son siempre del socio. El boton lo ve cualquier socio; el sistema solo deja al del encargo o a su suplente vigente. */
  function maneja(e) { return esSocioRol() || (M.ME.cara === 'firma' && M.ME.rol === 'T-GER' && !!M.opcionEnc(e, 'GerenteSuspende')); }
  function diasDeshacer(e) { return +M.opcionEnc(e, 'DiasDeshacer') || 0; }
  function deshacerHasta(e) { var l = e.lateral, n = diasDeshacer(e); return l && l.estado === 'Cancelado' && !l.definitivo && n > 0 ? M.addDays(M.parseIso(l.f), n) : null; }
  M.novDeshacerHasta = deshacerHasta;
  /* Estado al que vuelve un encargo suspendido o cancelado */
  function previoTxt(e) { return M.ESTADOS[M.estadoIdx(e)]; }
  /* Programacion viva que aun no crea su tarea, y si ya debio salir */
  function espera(p) { return p.activa && !p.tareaId && p.estado !== 'Omitida' && p.estado !== 'Cancelada'; }
  function atrasada(p) { return M.disparoDe(p) <= M.TODAY; }
  function abiertas(e) { return tareasDe(e).filter(function (t) { return !t.hecho && !t.cancelada; }); }
  /* Invitaciones de este encargo que nadie ha usado */
  function sueltas(e) { return (M.INVIT || []).filter(function (x) { return x.clienteId === e.clienteId && x.encs && x.encs.indexOf(e.id) >= 0; }); }
  /* Lo que se afecta, contado antes de decidir */
  function impacto(e) {
    var ps = progsDe(e).filter(espera);
    return { progs: ps.length, tareas: abiertas(e).length, invit: sueltas(e).length, atrasadas: ps.filter(atrasada).map(function (p) { return p.flujo; }), vencidas: vencidas(e) };
  }

  /* Botones en la cabecera de la ficha (PtLateral del real) */
  M.novBtns = function (e) {
    if (M.ME.cara !== 'firma' || e.borrador || esDerivado(e)) { return ''; }
    var l = e.lateral, enc = M.encEnCurso(e), susp = !!l && l.estado === 'Suspendido', hasta = deshacerHasta(e), x = '';
    if (maneja(e) && enc) { x += '<button class="btn btn-sm" data-act="novSusp" id="nv-susp">' + I('clock') + 'Suspender</button>'; }
    if (maneja(e) && susp) { x += '<button class="btn btn-sm btn-primary" data-act="novReanudar" id="nv-rean">' + I('zap') + 'Reanudar</button>'; }
    if (esSocioRol() && (enc || susp)) { x += '<button class="btn btn-sm" data-act="novCanc" id="nv-canc">' + I('x') + 'Cancelar encargo</button>'; }
    if (esSocioRol() && hasta && +M.TODAY <= +hasta) { x += '<button class="btn btn-sm btn-primary" data-act="novDeshacer" id="nv-desh">' + I('history') + 'Deshacer cancelaci\u00f3n</button>'; }
    return x;
  };
  /* En el portal, una pastilla por encargo; en la ficha de la firma, la nota del panel lateral (M.novNota) */
  M.novPill = function (e) {
    var l = e.lateral; if (!l || M.ME.cara !== 'cliente') { return ''; }
    return '<span class="pill t-amber" id="nv-pill-' + e.codigo + '">' + (l.estado === 'Suspendido' ? 'Encargo suspendido: comun\u00edquese con la firma' : 'Encargo cancelado') + '</span>';
  };
  M.novNota = function (e) {
    var l = e.lateral; if (!l) { return ''; }
    var hasta = deshacerHasta(e);
    return '<div class="note ' + (l.estado === 'Suspendido' ? 'amber' : 'red') + '" id="nv-pill">' + I('alert') + '<div><b>' + l.estado + ' desde el ' + M.fd(M.parseIso(l.f)) + '</b> por ' + h(M.user(l.u).nombre) + ': ' + h(l.motivo) + (hasta ? '. Se puede deshacer hasta el ' + M.fd(hasta) : '') + '</div></div>';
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
  /* Ventana comun del real (PtMotivo): un texto obligatorio */
  M.ptMotivo = function (titulo, texto, boton, act, etiqueta) {
    M.modal('<div class="modal-head"><h3>' + titulo + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + (texto ? '<p class="muted" id="mt-texto" style="margin:0 0 10px;font-size:13px">' + texto + '</p>' : '') +
      '<div class="fld"><label for="mt-motivo">' + (etiqueta || 'Motivo') + ' <span class="req">*</span></label><textarea class="in" id="mt-motivo" rows="3"></textarea></div><div class="note red" id="mt-error" style="display:none;margin-top:8px"></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="' + act + '" id="mt-ok">' + boton + '</button></div>', 'md');
  };
  function errEn(id, t) { var el = M.$('#' + id); if (el) { el.textContent = t; el.style.display = ''; } M.toast(t); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
  M.ptMotivoErr = function (t) { return errEn('mt-error', t); };
  M.ptMotivoVal = function (etiqueta, falta) { var v = ((M.$('#mt-motivo') || {}).value || '').trim(); if (!v) { errEn('mt-error', falta || (etiqueta ? 'Falta este dato: escriba \u00ab' + etiqueta + '\u00bb' : 'Falta este dato: escriba el motivo')); } return v; };
  /* El socio del encargo o su suplente vigente (emision, no aplica, correccion y cancelar un derivado) */
  function noSocio(e, que) {
    if (M.ME.rol !== 'T-SOC') { return 'Solo el socio del encargo ' + que + '. Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt); }
    if (!e.socioId) { return 'Asigne primero el socio del encargo'; }
    return M.esSocioDe(e) ? '' : 'Solo ' + M.user(e.socioId).nombre + ', socio de este encargo, o su suplente vigente ' + que;
  }
  function socioDp(e, que) { var t = noSocio(e, que); if (t) { M.toast(t); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; } return true; }

  /* ---- Suspender, reanudar, cancelar y deshacer: una sola ventana (PtLateral del real) ---- */
  var LAT = { 1: ['Suspender ', 'Suspender', 'lo suspende'], 2: ['Reanudar ', 'Reanudar', 'lo reanuda'], 3: ['Cancelar ', 'Cancelar el encargo', 'lo cancela'], 4: ['Deshacer la cancelaci\u00f3n de ', 'Deshacer la cancelaci\u00f3n', 'deshace una cancelaci\u00f3n'] };
  /* Quien decide: null si puede, o el motivo por el que no */
  function noDecide(e, cual) {
    if (cual <= 2 && M.ME.rol === 'T-GER' && M.opcionEnc(e, 'GerenteSuspende')) { return ''; }
    return noSocio(e, LAT[cual][2]);
  }
  function negarLat(e, t) { M.toast(t); M.F.nvMsg = t; M.F.nvBloq = (M.F.nvBloq || 0) + 1; M.log(e, 'Intento bloqueado: ' + t); M.persist(); return false; }
  function errLat(t) { M.F.nvMsg = t; M.F.nvBloq = (M.F.nvBloq || 0) + 1; var el = M.$('#nv-error'); if (el) { el.textContent = t; el.style.display = ''; } else { M.toast(t); } return false; }
  function abrirLat(cual) {
    var e = M.F.e, no = noDecide(e, cual); if (no) { return negarLat(e, no); }
    if (esDerivado(e)) { return negarLat(e, 'Una correcci\u00f3n o un requerimiento no se suspende: lo cancela el socio en "Despu\u00e9s de presentar"'); }
    var i = impacto(e), x = '', pide = cual === 1 || cual === 3 || (cual === 2 && i.vencidas.length > 0);
    if (cual === 1) { x = '<b>Se pausan ' + i.progs + ' programaci\u00f3n(es)</b> y <b>' + i.tareas + ' tarea(s)</b> no podr\u00e1n avanzar. Nada se borra. El cliente ver\u00e1 "Encargo suspendido". <b>El vencimiento legal sigue corriendo</b>' + (e.vence ? ' (' + M.fd(e.vence) + ')' : '') + '.'; }
    else if (cual === 2) { x = 'El encargo vuelve a <b>' + h(previoTxt(e)) + '</b>. ' + (i.atrasadas.length ? h(i.atrasadas.join(', ')) + ': debieron salir mientras estuvo suspendido. No salen solas; quedan por revisar en Flujos y tareas, una por una.' : 'No hay programaciones atrasadas.'); }
    else if (cual === 3) { x = 'Esto es lo que se afectar\u00e1:<ul style="margin:6px 0 0;padding-left:18px"><li><b>' + i.progs + '</b> programaci\u00f3n(es) se detienen</li><li><b>' + i.tareas + '</b> tarea(s) abiertas se cierran; no se borran</li><li><b>' + i.invit + '</b> invitaci\u00f3n(es) sin usar de este encargo se anulan</li></ul>' + (diasDeshacer(e) > 0 ? 'El expediente se conserva. Se puede deshacer durante ' + diasDeshacer(e) + ' d\u00edas.' : 'El expediente se conserva. No se puede deshacer.'); }
    else { x = 'El encargo vuelve a <b>' + h(previoTxt(e)) + '</b>. Las tareas que se cerraron no se reabren: al disparar su flujo sale una nueva. Las invitaciones anuladas no vuelven.'; }
    var body = '<div class="src-box" id="nv-impacto" style="margin-top:0">' + x + '</div>';
    if (cual === 2 && i.vencidas.length) {
      body += '<div class="note red" id="nv-rean-venc" style="margin-top:10px">' + I('alert') + '<div><b>' + i.vencidas.length + ' obligaci\u00f3n(es) vencieron con el encargo suspendido.</b>' +
        i.vencidas.map(function (v) { return '<div data-vencida="' + v.k + '"><b>' + M.OBL_CORTO[v.k] + '</b>: venci\u00f3 el ' + M.fd(v.vence) + ', ' + v.dias + ' d\u00eda(s) de retraso' + (v.valor != null ? '. Exposici\u00f3n a hoy: ' + M.money(v.valor) : '. Sin c\u00e1lculo de exposici\u00f3n') + '</div>'; }).join('') +
        '<div class="src">Estimaci\u00f3n por presentar tarde (ET art. 260-11), por verificar. No es una liquidaci\u00f3n oficial y crece con cada mes de retraso.</div></div></div>';
    }
    if (pide) { body += '<div class="fld" style="margin-top:12px"><label for="nv-motivo">' + (cual === 2 ? 'Decisi\u00f3n sobre lo vencido' : 'Motivo') + ' <span class="req">*</span></label><textarea class="in" id="nv-motivo" rows="2" maxlength="500"></textarea><span class="help">Queda en la bit\u00e1cora.</span></div>'; }
    body += '<span class="msg" id="nv-error" style="display:none"></span>';
    M.F.nvLat = cual;
    M.modal('<div class="modal-head"><h3>' + LAT[cual][0] + e.codigo + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn btn-sm" data-act="closeModal">Volver</button><button class="btn btn-sm btn-primary" data-act="novOk" id="nv-ok">' + LAT[cual][1] + '</button></div>', 'md');
    return true;
  }
  ACT.novSusp = function () { return abrirLat(1); };
  ACT.novReanudar = function () { return abrirLat(2); };
  ACT.novCanc = function () { return abrirLat(3); };
  ACT.novDeshacer = function () { return abrirLat(4); };
  function hechoLat(e, t) { M.log(e, t); e.sem = M.L.semaforo(e); M.persist(); M.closeModal(); M.refreshFicha(); if (M.refreshAll) { M.refreshAll(); } M.F.nvMsg = t; M.toast(t); return true; }
  function aparte(e, estado, m) { e.lateral = { estado: estado, motivo: m, f: M.iso(M.TODAY), u: M.ME.id, etapa: e.lateral ? e.lateral.etapa : e.etapa }; }
  /* Lo que debio salir mientras el encargo estuvo quieto no sale solo: queda por revisar y decide una persona */
  function porRevisar(e) { var n = 0; progsDe(e).forEach(function (p) { if (espera(p) && p.estado !== 'Por revisar' && atrasada(p)) { p.estado = 'Por revisar'; p.nvTarde = M.iso(M.disparoDe(p)); n++; } }); return n; }
  function avisarGerente(e, titulo, texto) { if (M.avisar && e.gerenteId) { M.avisar(e.gerenteId, titulo, texto, e.id); } }
  ACT.novOk = function () {
    var e = M.F.e, cual = M.F.nvLat, no = noDecide(e, cual), m = ((M.$('#nv-motivo') || {}).value || '').trim(), est = M.encEstado(e), i, d, n, previo;
    if (no) { return errLat(no); }
    if (esDerivado(e)) { return errLat('Una correcci\u00f3n o un requerimiento no se suspende: lo cancela el socio en "Despu\u00e9s de presentar"'); }
    if (cual === 1) {
      if (!M.encEnCurso(e)) { return errLat(e.borrador ? 'El encargo est\u00e1 en Borrador: no hay nada que suspender' : 'El encargo est\u00e1 ' + est.toLowerCase() + ': no se suspende'); }
      if (!m) { return errLat('Escriba el motivo'); }
      i = impacto(e);
      abiertas(e).forEach(function (t) { t.congelada = true; });
      aparte(e, 'Suspendido', m);
      return hechoLat(e, 'Encargo suspendido (RN-PT-100): ' + m + '. ' + i.progs + ' programaci\u00f3n(es) en pausa y ' + i.tareas + ' tarea(s) sin poder avanzar. El vencimiento legal sigue corriendo');
    }
    if (cual === 2) {
      if (!e.lateral || e.lateral.estado !== 'Suspendido') { return errLat('El encargo no est\u00e1 suspendido'); }
      i = impacto(e);
      if (i.vencidas.length && !m) { return errLat('Escriba la decisi\u00f3n sobre las obligaciones que vencieron con el encargo suspendido'); }
      d = dias(e.lateral.f, M.iso(M.TODAY)); previo = previoTxt(e);
      tareasDe(e).forEach(function (t) { t.congelada = false; });
      e.etapa = e.lateral.etapa; e.lateral = null;
      n = porRevisar(e);
      if (n) { avisarGerente(e, e.codigo + ': ' + n + ' flujo(s) por revisar', 'Debieron salir con el encargo suspendido. Decida uno por uno si se dispara o se omite.'); }
      return hechoLat(e, 'Encargo reanudado (RN-PT-101) tras ' + d + ' d\u00eda(s); vuelve a "' + previo + '". ' + (n ? n + ' programaci\u00f3n(es) atrasada(s) quedan por revisar, una por una' : 'No hay programaciones atrasadas') +
        (i.vencidas.length ? '. Ya hab\u00edan vencido: ' + i.vencidas.map(function (v) { return M.OBL_CORTO[v.k] + ' el ' + M.fd(v.vence) + ', ' + v.dias + ' d\u00eda(s)' + (v.valor != null ? ', exposici\u00f3n estimada ' + M.money(v.valor) : ''); }).join('; ') + '. Decisi\u00f3n: ' + m : ''));
    }
    if (cual === 3) {
      if (!M.encEnCurso(e) && !(e.lateral && e.lateral.estado === 'Suspendido')) { return errLat('El encargo est\u00e1 ' + est.toLowerCase() + ': no se cancela'); }
      if (e.doc && e.doc.pub) { return errLat('Ya tiene entregables publicados: no se cancela'); }
      if (!m) { return errLat('Escriba el motivo'); }
      i = impacto(e);
      sueltas(e).forEach(function (x) { M.INVIT.splice(M.INVIT.indexOf(x), 1); });
      abiertas(e).forEach(function (t) { t.cancelada = true; t.congelada = false; t.cierreNota = 'Encargo cancelado'; });
      tareasDe(e).forEach(function (t) { t.congelada = false; });
      aparte(e, 'Cancelado', m);
      return hechoLat(e, 'Encargo cancelado (RN-PT-102): ' + m + '. ' + i.progs + ' programaci\u00f3n(es) detenidas, ' + i.tareas + ' tarea(s) por cerrar y ' + i.invit + ' invitaci\u00f3n(es) sin usar anuladas' + (diasDeshacer(e) > 0 ? '. Se puede deshacer durante ' + diasDeshacer(e) + ' d\u00edas' : ''));
    }
    if (!e.lateral || e.lateral.estado !== 'Cancelado' || e.lateral.definitivo) { return errLat('El encargo no tiene una cancelaci\u00f3n que deshacer'); }
    d = dias(e.lateral.f, M.iso(M.TODAY));
    var hasta = deshacerHasta(e);
    if (!hasta || +M.TODAY > +hasta) { return errLat('Pasaron ' + d + ' d\u00edas: ya no se puede deshacer. Abra un encargo nuevo con "Copiar configuraci\u00f3n a otro a\u00f1o" o desde Encargos'); }
    previo = previoTxt(e);
    e.etapa = e.lateral.etapa; e.lateral = null;
    /* Una tarea cerrada no se reabre: su programacion queda por revisar y, al dispararla, sale una tarea nueva */
    var cerradas = [];
    progsDe(e).forEach(function (p) {
      var t = p.tareaId && M.tarea(p.tareaId);
      if (!t || !(t.cancelada || t.hecho) || (e.oblEstado[p.obl] || {}).estado !== 'Pendiente') { return; }
      cerradas.push(t.codigo + ' (' + p.flujo + ')');
      p.tareaId = null; p.estado = 'Por revisar'; p.nvTarde = M.iso(M.disparoDe(p));
    });
    n = porRevisar(e);
    if (cerradas.length + n > 0) { avisarGerente(e, e.codigo + ': flujos por revisar', 'Se deshizo la cancelaci\u00f3n. Decida uno por uno si el flujo se dispara o se omite.'); }
    return hechoLat(e, 'Cancelaci\u00f3n deshecha (RN-PT-103) a los ' + d + ' d\u00eda(s); vuelve a "' + previo + '"' +
      (cerradas.length ? '. ' + (cerradas.length === 1 ? 'La tarea cerrada no se reabre' : 'Las tareas cerradas no se reabren') + ': ' + cerradas.join(', ') + '. Al disparar su flujo sale una tarea nueva' : '') +
      (n ? '. ' + n + ' programaci\u00f3n(es) atrasada(s) quedan por revisar' : '') + '. Las invitaciones anuladas no vuelven: hay que invitar de nuevo');
  };
  /* Lo legal siguio corriendo: lo que vencio con el encargo suspendido se muestra con su exposicion */
  function vencidas(e) {
    return ['DI', 'IL', 'IM', 'CBC'].filter(function (k) { var v = M.venceObl(e, k); return e.alcance[k] && (e.oblEstado[k] || {}).estado === 'Pendiente' && v && v < M.TODAY; }).map(function (k) {
      var v = M.venceObl(e, k), c = k === 'DI' ? 'B1' : k === 'CBC' ? '' : 'A1', r = c ? M.L.sancion({ conducta: c, base: M.sancBase(e, c).v, vence: v, presenta: M.TODAY, opsTotal: M.opsBase(e), ag: e.ag }) : null;
      return { k: k, vence: v, dias: dias(M.iso(v), M.iso(M.TODAY)), valor: r ? r.valor : null, tope: r ? r.tope : '' };
    });
  }
  /* NV-A05: una obligacion exigida que no aplica (RN-PT-108). La pide el gerente con motivo y soporte; la decide el socio:
     aprueba, no acepta o revierte. Vive en el Resumen, seccion "Obligacion exigida que no aplica" (PtDespues del real) */
  var NA_ARCH = ['certificado-composicion-accionaria-2025.pdf', 'certificacion-revisor-fiscal.pdf', 'concepto-asesor-tributario.pdf', 'acta-junta-directiva.pdf'];
  function vivoEnc(e) { return !e.borrador && !e.lateral && !M.encSoloLectura(e); }
  function exigida(e, k) { return !!e.alcance[k] && !!(e.suj && e.suj.obligaciones[k] && e.suj.obligaciones[k].aplica); }
  function conAcuse(e, k) { return ['Presentada', 'Corregida'].indexOf((e.oblEstado[k] || {}).estado) >= 0; }
  function quien(id) { return h((M.user(id) || {}).nombre || ''); }
  function naSecHtml(e) {
    if (esDerivado(e)) { return ''; }
    var vivo = vivoEnc(e), ger = M.ME.rol === 'T-GER', soc = M.ME.rol === 'T-SOC';
    var ks = ['DI', 'IL', 'IM', 'CBC'].filter(function (k) { return (e.noAplica || {})[k] || (vivo && ger && exigida(e, k) && (e.oblEstado[k] || {}).estado === 'Pendiente'); });
    if (!ks.length) { return ''; }
    return '<div class="sec full" id="na-sec"><div class="sec-h">' + I('minus') + '<h5>Obligaci\u00f3n exigida que no aplica (RN-PT-108)</h5></div>' + ks.map(function (k) {
      var na = (e.noAplica || {})[k], x = '<div class="obl-row" data-na="' + k + '" data-estado="' + (!na ? '' : na.ok ? 'aprobada' : 'pedida') + '"><span class="k">' + M.OBL_CORTO[k] + '</span><span>' + h(M.OBL_TXT[k]) + ' ';
      if (!na) { return x + '<span class="muted">Se trabaja</span></span><span class="sp"></span>' + (vivo && ger ? '<button class="btn btn-sm" data-act="novNa" data-k="' + k + '" id="na-pedir-' + k + '">Pedir que no aplique</button>' : '') + '</div>'; }
      x += '<span class="pill ' + (na.ok ? 't-slate' : 't-amber') + '">' + (na.ok ? 'No aplica' : 'Por decidir') + '</span> ' + h(na.motivo) + '<br><span class="src">' + h(na.soporte) + ' \u00b7 pidi\u00f3 ' + quien(na.u) + ', ' + M.fd(M.parseIso(na.f)) + (na.ok && na.aprobo ? ' \u00b7 aprob\u00f3 ' + quien(na.aprobo) + ', ' + M.fd(M.parseIso(na.fAprobo)) : '') + '</span></span><span class="sp"></span>';
      if (vivo && soc) { x += '<button class="btn btn-sm" data-act="novNaRev" data-k="' + k + '" id="na-quitar-' + k + '">' + (na.ok ? 'Revertir' : 'No aceptar') + '</button>' + (na.ok ? '' : '<button class="btn btn-sm btn-primary" data-act="novNaApr" data-k="' + k + '" id="na-aprobar-' + k + '">Aprobar que no aplica</button>'); }
      return x + '</div>';
    }).join('') + '<div class="src-box">Lo pide el gerente con motivo y soporte, y lo decide el socio del encargo. Al aprobarlo se pausa su programaci\u00f3n y se cierra su tarea.</div></div>';
  }
  ACT.novNa = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k');
    if (M.ME.rol !== 'T-GER') { M.toast('Que una obligaci\u00f3n no aplica lo pide el gerente. Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt)); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    M.modal('<div class="modal-head"><h3>' + h(M.OBL_TXT[k]) + ': pedir que no aplique</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' +
      '<div class="fld"><label for="na-motivo">\u00bfPor qu\u00e9 no aplica, si el c\u00e1lculo la exige? <span class="req">*</span></label><textarea class="in" id="na-motivo" rows="3"></textarea></div>' +
      '<div class="fld"><label for="na-archivo">Soporte <span class="req">*</span></label><select class="in" id="na-archivo"><option value="">Elija el archivo de su equipo (simulado)</option>' + NA_ARCH.map(function (n) { return '<option value="' + n + '">' + n + '</option>'; }).join('') + '</select></div>' +
      '<div class="note red" id="dp-error" style="display:none;margin-top:8px"></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="novNaOk" data-k="' + k + '" id="dp-ok">Pedir al socio</button></div>', 'md');
    return true;
  };
  ACT.novNaOk = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), arch = (M.$('#na-archivo') || {}).value || '', m = ((M.$('#na-motivo') || {}).value || '').trim();
    if (M.ME.rol !== 'T-GER') { return errEn('dp-error', 'Que una obligaci\u00f3n no aplica lo pide el gerente. Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt)); }
    if (!arch) { return errEn('dp-error', 'Adjunte el soporte: sin \u00e9l el socio no puede decidir'); }
    if (!m) { return errEn('dp-error', 'Escriba por qu\u00e9 no aplica, aunque el c\u00e1lculo la exija'); }
    if (!exigida(e, k) || (e.oblEstado[k] || {}).estado !== 'Pendiente') { return errEn('dp-error', 'Solo se pide para una obligaci\u00f3n que exige la ley y est\u00e1 pendiente'); }
    if ((e.noAplica || {})[k]) { return errEn('dp-error', 'Ya hay un pedido por decidir'); }
    var r = M.addExp(e, arch, '0,3 MB'), sop = r.ri + ' v' + r.v;
    e.noAplica = e.noAplica || {}; e.noAplica[k] = { ok: false, soporte: sop + ' ' + arch, ri: r.ri, motivo: m, u: M.ME.id, f: M.iso(M.TODAY) };
    var t = M.OBL_TXT[k] + ': el gerente pide que no aplique (RN-PT-108). Motivo: ' + m + '. Soporte ' + sop + '. Falta la decisi\u00f3n del socio';
    M.log(e, t); M.persist(); M.closeModal(); M.refreshFicha(); M.toast(t); return true;
  };
  ACT.novNaApr = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'); if (!socioDp(e, 'decide si una obligaci\u00f3n no aplica')) { return false; }
    var na = (e.noAplica || {})[k], ps = [], ts = [];
    if (!na || na.ok) { M.toast('No hay un pedido por decidir'); return false; }
    if (conAcuse(e, k)) { M.toast('Esa obligaci\u00f3n ya se present\u00f3'); return false; }
    M.PROGS.forEach(function (p) { if (p.encId === e.id && p.obl === k && p.estado !== 'Cumplida') { ps.push({ id: p.id, estado: p.estado }); p.activa = false; p.nvNa = true; } });
    M.TAREAS.forEach(function (t) { if (t.encId === e.id && t.obl === k && !t.hecho) { ts.push(t.id); t.cancelada = true; } });
    na.ok = true; na.aprobo = M.ME.id; na.fAprobo = M.iso(M.TODAY); na.prev = { progs: ps, tareas: ts, estado: e.oblEstado[k].estado }; e.oblEstado[k].estado = 'No aplica';
    var t = M.OBL_TXT[k] + ': No aplica, aprobado por el socio (RN-PT-108). Motivo: ' + na.motivo + '. Su programaci\u00f3n queda pausada' + (ts.length ? '. Su tarea qued\u00f3 cerrada' : '');
    M.log(e, t); M.persist(); M.refreshFicha(); M.toast(t); return true;
  };
  /* "No aceptar" un pedido o "Revertir" uno aprobado: las dos con motivo, que recibe el gerente */
  ACT.novNaRev = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'); if (!socioDp(e, 'decide si una obligaci\u00f3n no aplica')) { return false; }
    M.F.nvK = k;
    M.ptMotivo(h(M.OBL_TXT[k]) + ': s\u00ed aplica', 'La obligaci\u00f3n sigue exigida y el gerente recibe el motivo.', 'Confirmar', 'novNaRevOk');
    return true;
  };
  ACT.novNaRevOk = function () {
    var e = M.F.e, k = M.F.nvK, na = (e.noAplica || {})[k]; if (!socioDp(e, 'decide si una obligaci\u00f3n no aplica')) { return false; }
    if (!na) { M.closeModal(); return false; }
    var m = M.ptMotivoVal('', 'Escriba el motivo: lo ve el gerente'); if (!m) { return false; }
    if (na.ok) {
      na.prev.progs.forEach(function (x) { var p = M.PROGS.filter(function (q) { return q.id === x.id; })[0]; if (p) { p.estado = x.estado; p.activa = false; p.nvNa = false; p.nvRevisar = true; } });
      na.prev.tareas.forEach(function (id) { var t = M.tarea(id); if (t) { t.cancelada = false; } });
      e.oblEstado[k].estado = na.prev.estado;
    }
    delete e.noAplica[k];
    var t = M.OBL_TXT[k] + ': ' + (na.ok ? 'el socio revierte el No aplica y vuelve a exigirse. Reanude su programaci\u00f3n' : 'el socio no acepta que no aplique') + ' (RN-PT-108). Motivo: ' + m;
    M.log(e, t); M.persist(); M.closeModal(); M.refreshFicha(); M.toast(t); return true;
  };

  /* NV-B02: revertir la compuerta C-ARR aprobada por error (RN-PT-105) */
  M.novArrBtn = function (e) {
    return (M.ME.cara === 'firma' && M.ME.rol === 'T-SOC' && M.ME.id === e.socioId && !e.lateral && !M.encSoloLectura(e) && e.arrPor && !e.presentado && !e.aprobadoPor && M.COLUMNAS.indexOf(e.etapa) <= 4) ? '<button class="btn btn-sm" data-act="novArrRev" id="nv-arrrev">' + I('history') + 'Revertir C-ARR</button>' : '';
  };
  ACT.novArrRev = function () {
    var e = M.F.e; if (!M.arrDecide(e)) { return; }
    if (!e.arrPor) { M.toast('C-ARR no est\u00e1 aprobada: no hay nada que revertir'); return; }
    if (e.aprobadoPor) { M.toast('La emisi\u00f3n ya est\u00e1 aprobada: C-ARR no se revierte'); return; }
    var ts = M.TAREAS.filter(function (t) { return t.encId === e.id && !t.hecho && !t.cancelada && (t.obl === 'DI' || t.obl === 'IL'); }).length;
    modalMotivo('Revertir C-ARR de ' + e.codigo, 'La compuerta vuelve a Pendiente; la aprobaci\u00f3n de ' + h(M.user(e.arrPor).nombre) + ' no se borra: queda con su reversa. ' + ts + ' tarea(s) de la declaraci\u00f3n y del informe local vuelven a "Validaci\u00f3n (C-ARR)". El trabajo ya hecho se conserva.', 'nv-arrrev-ok', I('history') + 'Revertir', 'novArrRevOk');
  };
  ACT.novArrRevOk = function () {
    var e = M.F.e, m = motivo(); if (!m) { return; }
    if (!M.arrDecide(e)) { return; }
    e.arrHist = e.arrHist || []; e.arrHist.push({ aprobo: e.arrPor, fAprobo: e.arrF || '', revirtio: M.ME.id, f: M.iso(M.TODAY), motivo: m, etapa: e.etapa }); e.arrReq = false;
    var col = M.COLUMNAS.indexOf(e.etapa);
    M.TAREAS.forEach(function (t) { if (t.encId === e.id && !t.hecho && !t.cancelada && (t.obl === 'DI' || t.obl === 'IL')) { t.devuelta = { motivo: 'C-ARR revertida: ' + m, f: M.iso(M.TODAY) }; } });
    e.arrPor = null; if (col > 2) { e.etapa = M.COLUMNAS[2]; } M.flujoDevolverArr(e);
    M.log(e, 'Compuerta C-ARR REVERTIDA (RN-PT-105) por ' + M.ME.nombre + ': ' + m + '. La aprobaci\u00f3n original queda en el historial; las tareas salen por Devuelto a "' + M.COLUMNAS[2] + '"');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('C-ARR vuelve a Pendiente; nada se borr\u00f3');
  };

  /* Devolver una tarea: solo por la salida Devuelto de una compuerta, con motivo (flujo.js, como PtGuarda) */
  function colDeT(t) { if (t.hecho) { return 6; } var fl = M.FLUJOS[t.flujo]; return fl.pasos[Math.min(t.paso, fl.pasos.length - 1)].col; }
  /* NV-B04: una version publicada con error no se edita: nace una version nueva (RN-PT-106) */
  M.novVerBtn = function (e) {
    return (M.ME.rol === 'T-GER' && e.doc && e.doc.pub && !e.presentado && !e.lateral) ? '<button class="btn btn-sm" data-act="novVer" id="nv-ver">Abrir una versi\u00f3n nueva</button>' : '';
  };
  ACT.novVer = function () {
    var e = M.F.e;
    if (M.ME.rol !== 'T-GER') { M.toast('Una versi\u00f3n nueva la abre el gerente. Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt)); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (!(e.doc && e.doc.pub) || M.encSoloLectura(e)) { M.toast(M.encEstado(e) + '. Solo se corrige lo entregado y sin cerrar'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    M.ptMotivo('Abrir la versi\u00f3n ' + (e.doc.pub.v + 1), 'El encargo vuelve a elaboraci\u00f3n y la correcci\u00f3n exige revisi\u00f3n de calidad y C-EMI. El cliente conserva la versi\u00f3n actual hasta que se publique la nueva.', 'Abrir', 'novVerOk');
    return true;
  };
  ACT.novVerOk = function () {
    var e = M.F.e; if (M.ME.rol !== 'T-GER' || !(e.doc && e.doc.pub)) { return false; }
    var m = M.ptMotivoVal(null, 'Escriba el motivo de la versi\u00f3n nueva'); if (!m) { return false; }
    var p = e.doc.pub, old = {}; for (var k in p) { old[k] = p[k]; }
    old.estado = 'Vigente'; old.reemplazada = null; old.motivoSig = m;
    e.doc.hist = (e.doc.hist || []).concat([old]); e.doc.nextV = p.v + 1; e.doc.pub = null; e.aprobadoPor = null;
    e.doc.v2 = { n: p.v + 1, motivo: m, f: M.iso(M.TODAY), por: M.ME.id, base: p.cont || cont(e), qa: null };
    M.log(e, 'Versi\u00f3n ' + e.doc.nextV + ' abierta (RN-PT-106): ' + m + '. La versi\u00f3n ' + p.v + ' sigue disponible para el cliente hasta que se publique la nueva');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Versi\u00f3n ' + e.doc.nextV + ' abierta (RN-PT-106): ' + m + '. La versi\u00f3n ' + p.v + ' sigue disponible para el cliente hasta que se publique la nueva'); return true;
  };
  /* La version nueva no es la anterior con otro numero: tiene que cambiar algo y calidad tiene que revisarlo */
  var HU_N = { matriz: 'la matriz de operaciones', vinculados: 'los vinculados', analisis: 'el an\u00e1lisis econ\u00f3mico', documento: 'el documento', maestro: 'el informe maestro', cbc: 'el pa\u00eds por pa\u00eds', cliente: 'la raz\u00f3n social del cliente' };
  function cont(e) { var hh = M.emiHuella ? M.emiHuella(e) : {}, o = {}; Object.keys(HU_N).forEach(function (k) { o[k] = k === 'cliente' ? M.cliente(e.clienteId).nombre : hh[k] || ''; }); return o; }
  function difs(a, b) { return Object.keys(HU_N).filter(function (k) { return (a[k] || '') !== (b[k] || ''); }); }
  M.novV2 = function (e) {
    var v = e && e.doc && e.doc.v2; if (!v || e.doc.pub) { return null; }
    var act = cont(e);
    return { v: v, cambios: difs(v.base, act), qaOk: !!v.qa && !difs(v.qa.huella, act).length };
  };
  var efOrig = M.emiFaltas;
  M.emiFaltas = function (e) {
    var out = efOrig(e), x = M.novV2(e);
    if (x && !x.cambios.length) { out.push('No hay ninguna correcci\u00f3n frente a la versi\u00f3n ' + (x.v.n - 1) + ' (RN-PT-106)'); }
    else if (x && !x.qaOk) { out.push(x.v.qa ? 'La revisi\u00f3n de calidad perdi\u00f3 efecto: hubo cambios despu\u00e9s de la \u00faltima ronda' : 'Falta la revisi\u00f3n de calidad de la correcci\u00f3n (RN-PT-106)'); }
    return out;
  };
  ACT.novVerQa = function () {
    var e = M.F.e, x = M.novV2(e); if (!x) { return false; }
    if (M.ME.rol !== 'T-QA') { M.toast('La correcci\u00f3n de una versi\u00f3n nueva la revisa calidad (T-QA)'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (M.ME.id === e.docId) { M.toast('RN-PT-93: quien document\u00f3 no revisa su propio trabajo'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (!x.cambios.length) { M.toast('Todav\u00eda no hay nada que revisar: la versi\u00f3n ' + x.v.n + ' es igual a la ' + (x.v.n - 1)); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    M.modal('<div class="modal-head"><h3>Revisi\u00f3n de calidad de la versi\u00f3n ' + x.v.n + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="src-box" id="nv-v2-cambios"><b>Motivo de la versi\u00f3n:</b> ' + h(x.v.motivo) + '<br><b>Cambi\u00f3 frente a la versi\u00f3n ' + (x.v.n - 1) + ':</b> ' + x.cambios.map(function (k) { return HU_N[k]; }).join(', ') + '.</div><div class="fld" style="margin-top:12px"><label>Conclusi\u00f3n de la revisi\u00f3n (obligatoria)</label><textarea class="in" id="nv-v2-nota" rows="2"></textarea></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="novVerQaOk" id="nv-v2-qa-ok">Dejar revisada</button></div>', 'md');
    return true;
  };
  ACT.novVerQaOk = function () {
    var e = M.F.e, x = M.novV2(e), nota = (M.$('#nv-v2-nota').value || '').trim(); if (!x || M.ME.rol !== 'T-QA') { return false; }
    if (!nota) { M.toast('Escriba la conclusi\u00f3n de la revisi\u00f3n'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    x.v.qa = { por: M.ME.id, f: M.iso(M.TODAY), nota: nota, huella: cont(e), cambios: x.cambios.slice() };
    M.log(e, 'Calidad (' + M.ME.nombre + ') revis\u00f3 la correcci\u00f3n de la versi\u00f3n ' + x.v.n + ' (RN-PT-106): cambi\u00f3 ' + x.cambios.map(function (k) { return HU_N[k]; }).join(', ') + '. ' + nota);
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Versi\u00f3n ' + x.v.n + ' revisada por calidad: ya puede pedirse la aprobaci\u00f3n del socio'); return true;
  };
  var entOrig = M.entregablesHtml;
  M.entregablesHtml = function (e) {
    var s = entOrig(e), hs = [];
    if (!hs.length) { return s; }
    var x = '<div id="nv-hist" style="margin-top:8px">' + hs.map(function (v) { return '<div class="obl-row"><span>' + I('file') + ' Versi\u00f3n ' + v.v + ' del ' + M.fd(M.parseIso(v.f)) + '</span><span class="sp"></span><span class="pill t-amber">Reemplazada el ' + M.fd(M.parseIso(v.reemplazada)) + '</span><span class="muted" style="font-size:11px">sigue descargable</span></div>'; }).join('') + '</div>';
    return enEntregables(s, x);
  };
  /* Inserta dentro de la seccion Entregables (antes de la de acuses que le sigue) */
  function enEntregables(s, x) { var i = s.indexOf('<div class="sec" id="acuses"'); if (i > 6 && s.slice(i - 6, i) === '</div>') { return s.slice(0, i - 6) + x + s.slice(i - 6); } return s.replace(/<\/div>$/, x + '</div>'); }
  /* NV-B01: reabrir un formulario aceptado (RN-PT-104) */
  M.novReabrirHtml = function (e) {
    if (M.ME.rol !== 'T-GER' || e.presentado || e.lateral) { return ''; }
    var ks = M.formsCliente(e).filter(function (k) { return e.forms[k].estado === 'Aceptado'; });
    if (!ks.length) { return ''; }
    var ped = ks.filter(function (k) { var p = e.forms[k].pedido; return p && !p.resp; });
    return '<div class="sec" id="nv-reab"><div class="sec-h">' + I('history') + '<h5>Reabrir un formulario aceptado</h5></div>' +
      ped.map(function (k) { var p = e.forms[k].pedido; return '<div class="obl-row" data-pedido="' + k + '"><span><b>' + h(M.user(p.por).nombre) + '</b> pide reabrirlo \u00b7 ' + M.fd(M.parseIso(p.f)) + '<br><span class="src">' + k + ': ' + h(p.m) + '</span></span><span class="sp"></span><button class="btn btn-sm btn-ghost" data-act="novNegar" data-k="' + k + '" id="nv-negar-' + k + '">No reabrir</button></div>'; }).join('') +
      '<div style="display:flex;gap:6px;flex-wrap:wrap">' + ks.map(function (k) { return '<button class="btn btn-sm" data-act="novReab" data-k="' + k + '" id="nv-reab-' + k + '">Reabrir ' + k + '</button>'; }).join('') + '</div></div>';
  };
  /* Lo que se afecta al reabrir: se calcula con el estado del encargo, como en el real */
  M.novImpactoReab = function (e, k) {
    var r = [e.arrPor ? 'C-ARR queda "Requiere re-aprobaci\u00f3n": el socio debe aprobar de nuevo el arranque' : 'C-ARR no se puede aprobar hasta que el ' + k + ' vuelva a estar aceptado'];
    if (k === 'F6' && (e.amGate || {}).estado === 'Aprobada') { r.push('C-AM vuelve a Pendiente: el socio decide de nuevo el informe maestro'); }
    if (e.aprobadoPor) { r.push('C-EMI queda sin efecto y el encargo vuelve a revisi\u00f3n de calidad'); }
    if (k === 'F1' || k === 'MAT') {
      var otro = e.forms[k === 'F1' ? 'MAT' : 'F1'];
      if (otro && otro.estado === 'Aceptado') { r.push('La sujeci\u00f3n deja de estar en firme hasta aceptarlo otra vez'); }
      if (k === 'MAT') { r.push('Matriz de operaciones: si el cliente la cambia, se recalculan las obligaciones y sus vencimientos'); }
      if (e.paquete && e.paquete.estado === 'Generado') { r.push('Paquete 1125: queda desactualizado si cambia ' + (k === 'F1' ? 'la respuesta de la casilla 87' : 'lo que se declara')); }
    }
    var dest = (M.FORMS[k] && M.FORMS[k].dest) || {}, cods = Object.keys(dest).map(function (s) { return dest[s]; });
    var secs = e.doc && e.doc.nodos ? M.docNodos(e).filter(function (n) { var s = e.doc.nodos[n.c]; return cods.indexOf(n.c) >= 0 && s && s.texto && s.estado !== 'Desactualizado'; }).map(function (n) { return n.c + ' ' + (n.t || n.titulo || ''); }) : [];
    if (secs.length) { r.push('Secciones ya redactadas del informe local que quedan desactualizadas: ' + secs.join('; ')); }
    return r;
  };
  ACT.novReab = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k');
    if (M.ME.rol !== 'T-GER') { M.toast('Solo el gerente reabre un formulario aceptado'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    if (e.forms[k].estado !== 'Aceptado') { M.toast('El ' + k + ' est\u00e1 ' + e.forms[k].estado.toLowerCase() + ': solo se reabre un formulario aceptado'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    M.F.nvK = k;
    modalMotivo('Reabrir ' + k + ' de ' + e.codigo, k + ' vuelve a <b>Devuelto</b> y su versi\u00f3n aceptada queda consultable. El cliente ver\u00e1 el motivo.<div style="margin-top:8px"><b>Lo que se afecta:</b><ul id="nv-afecta" style="margin:4px 0 0 18px;padding:0">' + M.novImpactoReab(e, k).map(function (x) { return '<li>' + h(x) + '</li>'; }).join('') + '</ul></div>', 'nv-reab-ok', I('history') + 'Reabrir', 'novReabOk');
  };
  /* El gerente responde que no reabre: el formulario sigue aceptado y el cliente lee el motivo */
  ACT.novNegar = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), p = e.forms[k].pedido;
    if (M.ME.rol !== 'T-GER') { M.toast('Solo el gerente responde el pedido de reabrir un formulario'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (!p || p.resp) { M.toast('El ' + k + ' no tiene un pedido de reapertura sin responder'); return false; }
    M.F.nvK = k;
    M.ptMotivo('No reabrir ' + k + ' de ' + e.codigo, k + ' sigue aceptado. El cliente ver\u00e1 el motivo.', 'No reabrir', 'novNegarOk', 'Motivo');
    return true;
  };
  ACT.novNegarOk = function () {
    var e = M.F.e, k = M.F.nvK, p = e.forms[k].pedido; if (M.ME.rol !== 'T-GER' || !p || p.resp) { return false; }
    var m = M.ptMotivoVal('', 'Escriba el motivo: lo ver\u00e1 el cliente'); if (!m) { return false; }
    p.resp = m; p.respPor = M.ME.id; p.respF = M.iso(M.TODAY);
    M.log(e, 'No se reabre el ' + k + ' que pidi\u00f3 ' + M.user(p.por).nombre + ': ' + m); M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Pedido respondido: el ' + k + ' sigue aceptado'); return true;
  };
  ACT.novReabOk = function () {
    var e = M.F.e, k = M.F.nvK, f = e.forms[k], m = motivo(); if (!m) { return; }
    var teniaArr = !!e.arrPor, teniaEmi = !!e.aprobadoPor, teniaAm = (e.amGate || {}).estado === 'Aprobada', ped = f.pedido && !f.pedido.resp ? f.pedido : null;
    f.versiones = (f.versiones || []).concat([{ estado: 'Aceptado', datos: JSON.parse(JSON.stringify(f.datos || {})), f: M.iso(M.TODAY), motivo: m, por: M.ME.id, o: (f.envios || []).length + (f.versiones || []).length }]);
    delete f.pedido;
    f.estado = 'Devuelto'; f.desde = M.iso(M.TODAY); f.avance = Math.min(f.avance || 0, 90); f.obs = (f.obs || []).concat(['Reabierto: ' + m]);
    if (e.arrPor) { e.arrHist = (e.arrHist || []).concat([{ aprobo: e.arrPor, revirtio: M.ME.id, f: M.iso(M.TODAY), motivo: 'Reapertura de ' + k + ': ' + m, etapa: e.etapa, fAprobo: e.arrF || '', req: true }]); e.arrPor = null; e.arrReq = true; }
    M.marcarDesact(e, 'rango', 'se reabri\u00f3 ' + k);
    M.log(e, k + ' REABIERTO (RN-PT-104)' + (ped ? ' a pedido de ' + M.user(ped.por).nombre : '') + ': ' + m + '. La versi\u00f3n aceptada queda en el historial' + (e.arrReq ? '; C-ARR requiere re-aprobaci\u00f3n' : ''));
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast(k + ' reabierto' + (teniaArr ? ': C-ARR requiere re-aprobaci\u00f3n' : '') + (teniaEmi && !e.aprobadoPor ? '. C-EMI vuelve a Pendiente' : '') + (teniaAm && (e.amGate || {}).estado !== 'Aprobada' ? '. C-AM vuelve a Pendiente' : ''));
  };

  /* NV-B03: un hallazgo A despues de aprobada la emision revoca C-EMI (RN-PT-105) */
  M.novHallazgoPost = function (e, sev) {
    if (sev !== 'A' || !e.aprobadoPor || (e.doc && e.doc.pub)) { return; }
    e.emiHist = (e.emiHist || []).concat([{ aprobo: e.aprobadoPor, f: M.iso(M.TODAY), motivo: 'hallazgo A abierto despu\u00e9s de la aprobaci\u00f3n' }]);
    e.aprobadoPor = null;
    M.log(e, 'C-EMI vuelve a Pendiente (RN-PT-105): hallazgo A abierto despu\u00e9s de la aprobaci\u00f3n. Aviso a ' + M.user(e.socioId).nombre);
    M.toast('C-EMI vuelve a Pendiente: hay un hallazgo A nuevo. Aviso enviado al socio');
  };

  /* NV-B05 y NV-B06: corregir lo presentado con un encargo de correccion enlazado (RN-PT-107).
     "Despues de presentar" del Resumen: Corregir (socio) y Registrar requerimiento (gerente o socio) por obligacion. */
  var SIT = { vol: 'Voluntaria, antes de requerimiento o pliego', req: 'Despu\u00e9s de requerimiento o pliego de cargos', liq: 'Despu\u00e9s de liquidaci\u00f3n oficial o resoluci\u00f3n sanci\u00f3n' };
  function cancelado(x) { return !!(x.lateral && x.lateral.estado === 'Cancelado'); }
  function derivadosDe(e) { return M.ENCARGOS.filter(function (x) { return x.corrigeDe === e.id || (x.atiendeReq && x.atiendeReq.de === e.id); }); }
  function raiz(s, re) { return String(s).replace(re, ''); }
  function consecutivo(e, letra) { var r = raiz(e.codigo, /-[CR]\d+$/) + '-' + letra; return M.ENCARGOS.filter(function (x) { return String(x.codigo).indexOf(r) === 0; }).length + 1; }
  function estimaCorr(e, k, sit) { if (!sit || sit === 'liq') { return null; } var d = M.L.condCorreccion(k, sit), b = M.opsBase(e); return M.L.sancionCalc({ ag: e.ag, cond: d.cond, valor: b, total: b, reducida: d.reducida }); }
  function tareaDe(n, k, plazo, resp) { var t = { id: M.uid('tk'), codigo: M.tareaSig(), encId: n.id, obl: k, flujo: M.FLUJO_POR_OBL[k], paso: 0, responsableId: resp || 'u-ger', creada: M.iso(M.TODAY), vence: M.iso(plazo), hecho: false, nueva: true }; M.TAREAS.push(t);
    M.PROGS.push({ id: 'pg-' + n.id + '-' + k, encId: n.id, obl: k, flujo: t.flujo, diasAntes: Math.max(0, M.diffDays(plazo, M.TODAY)), vence: M.iso(plazo), activa: true, responsableId: t.responsableId, estado: 'Disparada', tareaId: t.id });
    M.log(n, t.flujo + ' disparado: tarea ' + t.codigo + ' en el tablero'); M.flujoMover(n); return t; }
  function dpSecHtml(e) {
    var der = esDerivado(e), ds = derivadosDe(e), pres = e.atiendeReq ? [] : ['DI', 'IL'].filter(function (k) { return conAcuse(e, k); });
    if (!der && !ds.length && !pres.length) { return ''; }
    var vivo = vivoEnc(e), ger = M.ME.rol === 'T-GER', soc = M.ME.rol === 'T-SOC';
    var x = '<div class="sec full" id="dp-sec"><div class="sec-h">' + I('history') + '<h5>Despu\u00e9s de presentar</h5><span class="sp"></span>' + (der && vivo && soc ? '<button class="btn btn-sm" data-act="dpCancelar" id="dp-cancelar">' + I('x') + 'Cancelar este encargo</button>' : '') + '</div>';
    if (der) {
      var o = M.enc(e.corrigeDe || e.atiendeReq.de), c = e.correccion || {}, a = e.atiendeReq || {}, k = e.corrigeDe ? c.obl : a.obl, plazo = e.corrigeDe ? c.plazo : a.plazo, notif = e.corrigeDe ? c.notificado : a.f;
      x += '<div class="note blue" id="dp-origen" style="margin-bottom:8px"><div><b>' + (e.corrigeDe ? 'Correcci\u00f3n' : 'Respuesta a un requerimiento') + '</b> de ' + h(M.OBL_TXT[k]) + ', del encargo <a href="#" data-act="openEnc" data-id="' + o.id + '">' + o.codigo + '</a>. ' + h(e.corrigeDe ? SIT[c.sit] : (a.asunto || 'Requerimiento de la DIAN')) + '.' + (notif ? ' Notificado el ' + M.fd(M.parseIso(notif)) + '.' : '') + (plazo ? ' Plazo: <b id="dp-plazo">' + M.fd(M.parseIso(plazo)) + '</b>.' : '') +
        (e.corrigeDe && c.sancion != null ? ' Exposici\u00f3n si toca todas las operaciones: <b id="dp-sancion">' + M.money(c.sancion) + '</b> <span class="src">(estimaci\u00f3n, no es una liquidaci\u00f3n oficial)</span>' : '') + '</div></div>';
    }
    x += ds.map(function (d) {
      var esC = !!d.corrigeDe, k = esC ? d.correccion.obl : d.atiendeReq.obl, plazo = esC ? d.correccion.plazo : d.atiendeReq.plazo, est = cancelado(d) ? ['t-slate', 'Cancelado'] : conAcuse(d, k) ? ['t-green', esC ? 'Presentada' : 'Respondido'] : ['t-amber', 'Abierto'];
      return '<div class="obl-row" data-derivado="' + d.codigo + '"><span>' + (esC ? 'Correcci\u00f3n' : 'Requerimiento') + ' <a href="#" data-act="openEnc" data-id="' + d.id + '">' + d.codigo + '</a></span><span class="pill ' + est[0] + '">' + est[1] + '</span>' + (plazo ? '<span class="src">Plazo ' + M.fd(M.parseIso(plazo)) + '</span>' : '') + '</div>';
    }).join('');
    x += pres.map(function (k) {
      return '<div class="obl-row" data-presentada="' + k + '"><span class="k">' + M.OBL_CORTO[k] + '</span><span>' + h(M.OBL_TXT[k]) + '</span>' + M.oblEstPill(e, k) + '<span class="sp"></span>' + (ger || soc ? '<button class="btn btn-sm" data-act="novReq" data-k="' + k + '" id="dp-req-' + k + '">Registrar requerimiento</button>' : '') + (soc ? '<button class="btn btn-sm" data-act="novCorr" data-k="' + k + '" id="dp-corregir-' + k + '">Corregir</button>' : '') + '</div>';
    }).join('');
    return x + '</div>';
  }
  M.despuesHtml = function (e) { return M.ME.cara !== 'firma' || e.borrador ? '' : naSecHtml(e) + dpSecHtml(e); };
  function dpModal(titulo, cuerpo, boton, act, k) {
    M.modal('<div class="modal-head"><h3>' + titulo + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + cuerpo + '<div class="note red" id="dp-error" style="display:none;margin-top:8px"></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="' + act + '" data-k="' + k + '" id="dp-ok">' + boton + '</button></div>', 'md');
  }
  ACT.novCorr = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'); if (!socioDp(e, 'abre una correcci\u00f3n')) { return false; }
    M.F.nvK = k;
    dpModal('Corregir \u00b7 ' + h(M.OBL_TXT[k]), '<div class="fld"><label for="dp-situacion">\u00bfEn qu\u00e9 momento se corrige? <span class="req">*</span></label><select class="in" id="dp-situacion" data-on="change:dpSit"><option value="">Elija\u2026</option>' + Object.keys(SIT).map(function (s) { return '<option value="' + s + '">' + SIT[s] + '</option>'; }).join('') + '</select></div>' +
      '<div class="fld"><label for="dp-motivo">\u00bfQu\u00e9 se corrige y por qu\u00e9? <span class="req">*</span></label><textarea class="in" id="dp-motivo" rows="3"></textarea></div>' +
      '<div class="note blue" id="dp-estima" style="display:none;margin-top:8px"></div>' +
      '<div class="src-box" style="margin-top:8px">Se abre un encargo nuevo con una copia de la matriz, el an\u00e1lisis y el texto. El original no cambia hasta que se cargue el acuse de la correcci\u00f3n.</div>', 'Abrir la correcci\u00f3n', 'novCorrOk', k);
    return true;
  };
  M.ON.dpSit = function (el) {
    var r = estimaCorr(M.F.e, M.F.nvK, el.value), box = M.$('#dp-estima'); if (!box) { return; }
    box.style.display = r ? '' : 'none';
    box.innerHTML = r ? '<div>Exposici\u00f3n si toca todas las operaciones: <b>' + M.money(r.valor) + '</b>. Es una estimaci\u00f3n, no una liquidaci\u00f3n oficial.</div>' : '';
  };
  ACT.novCorrOk = function () {
    var e = M.F.e, k = M.F.nvK, sit = (M.$('#dp-situacion') || {}).value || '', m = ((M.$('#dp-motivo') || {}).value || '').trim();
    if (!socioDp(e, 'abre una correcci\u00f3n')) { return false; }
    if (k !== 'DI' && k !== 'IL') { return errEn('dp-error', 'Solo se abre sobre la declaraci\u00f3n informativa o el informe local'); }
    if (e.atiendeReq) { return errEn('dp-error', 'Este encargo atiende un requerimiento: \u00e1bralo desde el encargo original'); }
    if (!conAcuse(e, k)) { return errEn('dp-error', M.OBL_TXT[k] + ': a\u00fan no tiene acuse. Sin presentar no hay nada que corregir ni responder'); }
    if (!sit) { return errEn('dp-error', 'Elija en qu\u00e9 momento se corrige: de eso depende la sanci\u00f3n'); }
    if (sit === 'liq') { return errEn('dp-error', 'Despu\u00e9s de la liquidaci\u00f3n oficial o de la resoluci\u00f3n sanci\u00f3n ya no se corrige: el camino es el recurso (RN-PT-107)'); }
    if (!m) { return errEn('dp-error', 'Escriba qu\u00e9 se corrige y por qu\u00e9'); }
    var cs = derivadosDe(e).filter(function (x) { return x.corrigeDe && x.correccion.obl === k && !cancelado(x); }), ab = cs.filter(function (x) { return !conAcuse(x, k); })[0], ult = cs.filter(function (x) { return conAcuse(x, k); }).slice(-1)[0];
    if (ab) { return errEn('dp-error', 'Ya hay una correcci\u00f3n abierta: ' + ab.codigo); }
    if (ult) { return errEn('dp-error', 'Lo \u00faltimo presentado es la correcci\u00f3n ' + ult.codigo + ': corrija desde ese encargo'); }
    var rq = e.reqDian && e.reqDian.obl === k ? e.reqDian : null;
    if (rq && sit === 'vol') { return errEn('dp-error', 'La DIAN ya requiri\u00f3 esta obligaci\u00f3n (' + ((M.enc(rq.atencion) || {}).codigo || '') + '): la correcci\u00f3n dej\u00f3 de ser voluntaria. Elija \u00abDespu\u00e9s de requerimiento o pliego de cargos\u00bb'); }
    var v = M.venceObl(e, k) || e.vence || M.TODAY, plazo = rq ? M.parseIso(rq.plazo) : new Date(v.getFullYear() + M.opcion(e.ag, 'AniosCorreccion'), v.getMonth(), v.getDate());
    if (M.TODAY > plazo) { return errEn('dp-error', 'El plazo para corregir venci\u00f3 el ' + M.fd(plazo)); }
    var r = estimaCorr(e, k, sit), nC = consecutivo(e, 'C');
    var texto = 'Correcci\u00f3n de ' + M.OBL_TXT[k] + ' de ' + e.codigo + ' (RN-PT-107). ' + SIT[sit] + '. Motivo: ' + m + '. Plazo: ' + M.fd(plazo) + (r ? '. Exposici\u00f3n si la correcci\u00f3n toca todas las operaciones: ' + M.money(r.valor) + ', estimaci\u00f3n que no es una liquidaci\u00f3n oficial' : '');
    var n = {}; for (var x in e) { n[x] = e[x]; }
    ['vinculados', 'operaciones', 'forms', 'comparables', 'hallazgos'].forEach(function (x) { n[x] = JSON.parse(JSON.stringify(e[x] || [])); });
    e.correcciones = (e.correcciones || []);
    n.id = raiz(e.id, /-[cr]\d+$/) + '-c' + nC; n.codigo = raiz(e.codigo, /-[CR]\d+$/) + '-C' + nC; n.etapa = 'An\u00e1lisis'; n.presentado = false; n.lateral = null; n.doc = null; n.arrPor = e.arrPor; n.aprobadoPor = null; n.emiHuella = null; n.paquete = null; n.xml = null; n.dianRech = false; n.correcciones = []; n.reqDian = null; n.congelado = false; n.noAplica = null; n.cierre = null; n.archivo = null;
    n.corrigeDe = e.id; n.atiendeReq = null; n.correccion = { obl: k, sit: sit, sancion: r ? r.valor : null, txt: texto, motivo: m, plazo: M.iso(plazo), notificado: rq ? rq.f : '' };
    n.oblEstado = {}; ['DI', 'IL', 'IM', 'CBC'].forEach(function (q) { n.oblEstado[q] = { estado: q === k ? 'Pendiente' : 'No aplica', acuse: '' }; });
    n.alcance = { DI: k === 'DI', IL: k === 'IL', IM: false, CBC: false }; n.manual = n.alcance;
    n.bitacora = [{ f: M.iso(M.TODAY), u: M.ME.id, t: texto + '. Conserva la aprobaci\u00f3n de ' + e.codigo + ': son los mismos insumos' }];
    e.correcciones.push(n.id); M.ENCARGOS.push(n); M.lastCorr = n;
    var t = tareaDe(n, k, plazo, k === 'IL' ? e.docId : e.gerenteId);
    M.log(e, texto + '. Se trabaja en ' + n.codigo + '; este encargo no cambia');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast(n.codigo + ' abierto, con plazo al ' + M.fd(plazo) + '. Tarea ' + t.codigo + ' creada'); return true;
  };
  /* Cancelar una correccion o un requerimiento: lo decide el socio, con motivo, y no se deshace */
  ACT.dpCancelar = function () {
    var e = M.F.e; if (!socioDp(e, 'cancela una correcci\u00f3n o un requerimiento')) { return false; }
    M.ptMotivo('Cancelar este encargo', 'Se cierra su tarea y el encargo original queda como estaba. No se puede deshacer.', 'Cancelar el encargo', 'dpCancelarOk');
    return true;
  };
  ACT.dpCancelarOk = function () {
    var e = M.F.e; if (!socioDp(e, 'cancela una correcci\u00f3n o un requerimiento')) { return false; }
    if (!esDerivado(e)) { return M.ptMotivoErr('Solo se cancela as\u00ed una correcci\u00f3n o un requerimiento'); }
    if ((e.doc && e.doc.pub) || e.presentado || e.lateral || M.encSoloLectura(e)) { return M.ptMotivoErr('Ya tiene entregables publicados o est\u00e1 terminado: no se cancela'); }
    var m = M.ptMotivoVal(); if (!m) { return false; }
    var o = M.enc(e.corrigeDe || e.atiendeReq.de), nt = 0;
    M.TAREAS.forEach(function (t) { if (t.encId === e.id && !t.hecho && !t.cancelada) { t.cancelada = true; nt++; } });
    M.PROGS.forEach(function (p) { if (p.encId === e.id && p.estado === 'Programada') { p.estado = 'Cancelada'; p.activa = false; } });
    e.lateral = { estado: 'Cancelado', motivo: m, f: M.iso(M.TODAY), u: M.ME.id, etapa: e.etapa, definitivo: true, avance: e.avance || 0 };
    if (e.atiendeReq && o && o.reqDian && o.reqDian.atencion === e.id) { o.reqDian = null; o.congelado = false; }
    M.log(e, 'Encargo cancelado por el socio: ' + m); if (o) { M.log(o, e.codigo + ' cancelado: ' + m); }
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Encargo cancelado'); return true;
  };
  /* La correccion es un encargo de verdad: cambia la matriz, genera el XML de reemplazo, pasa por C-EMI y
     termina cuando el cliente carga el acuse. La firma no registra la presentacion. */
  function corrOmit(n) { var o = M.enc(n.corrigeDe), ids = (o.operaciones || []).map(function (x) { return x.id; }); return (n.operaciones || []).filter(function (x) { return ids.indexOf(x.id) < 0; }); }
  function corrCambio(n) { var o = M.enc(n.corrigeDe), f = function (e) { return JSON.stringify((e.operaciones || []).map(function (x) { return [x.id, x.tipo, x.vinculadoId, x.monto || 0, x.principal || 0, x.tasa == null ? '' : x.tasa, x.metodo || '', x.pli || '']; })); }; return f(n) !== f(o); }
  M.novCorrSancion = function (n) {
    if (!n.corrigeDe || n.correccion.obl !== 'DI') { return null; }
    var om = corrOmit(n).filter(function (x) { return x.monto > 0; }); if (!om.length) { return null; }
    var jn = function (x) { var v = (n.vinculados || []).filter(function (q) { return q.id === x.vinculadoId; })[0]; return !!v && M.L.isJnc(v.pais, n.ag); }, sum = function (a) { return a.reduce(function (t, x) { return t + (x.monto || 0); }, 0); };
    var base = sum(om.filter(function (x) { return !jn(x); })), baseJnc = sum(om.filter(jn));
    var r = M.L.sancion({ conducta: 'B3', base: base, baseJnc: baseJnc, opsTotal: M.opsTotal(n), ag: n.ag, red: n.correccion.sit === 'vol' ? 'B6' : '' });
    r.omitido = base + baseJnc; return r;
  };
  /* El encargo de correccion solo responde por la obligacion que corrige: tocar la matriz no le devuelve las otras */
  var rcC = M.recalc;
  M.recalc = function (e) {
    rcC(e);
    if (!e.corrigeDe || !e.correccion) { return; }
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) { if (k !== e.correccion.obl) { e.alcance[k] = false; if (e.oblEstado[k] && e.oblEstado[k].estado === 'Pendiente') { e.oblEstado[k].estado = 'No aplica'; } } });
    e.sem = M.L.semaforo(e);
  };
  var efC = M.emiFaltas;
  M.emiFaltas = function (e) {
    var out = efC(e);
    if (e.corrigeDe && e.correccion.obl === 'DI') {
      if (!corrCambio(e)) { out.push('la correcci\u00f3n no cambia nada frente a lo presentado: agregue o corrija la operaci\u00f3n en la matriz (RN-PT-107)'); }
      else if (!e.paquete || e.paquete.estado !== 'Generado' || e.paquete.concepto !== 2) { out.push('XML de reemplazo (concepto 2) ' + (e.paquete ? 'desactualizado' : 'sin generar') + ' (RN-PT-107)'); }
    }
    return out;
  };
  var fpC = ACT.fPaquete;
  ACT.fPaquete = function (el) {
    var r = fpC(el), e = M.F.e;
    if (r && e && e.corrigeDe && e.paquete) { e.paquete.concepto = 2; M.log(e, 'Paquete de la correcci\u00f3n: XML 1125 con concepto 2 (reemplazo, Res. 227) sobre lo presentado en ' + M.enc(e.corrigeDe).codigo); M.persist(); M.refreshFicha(); M.toast('XML 1125 de reemplazo (concepto 2) generado'); }
    return r;
  };
  var acC = ACT.acuseOk;
  ACT.acuseOk = function (el) {
    var n = M.F.e || (M.F.acuseEnc && M.enc(M.F.acuseEnc)), k = el.getAttribute('data-k'), antes = n && (n.oblEstado[k] || {}).estado;
    M.F.nvCorrAcuse = !!(n && n.corrigeDe);
    var r; try { r = acC(el); } finally { M.F.nvCorrAcuse = false; }
    if (r !== false && n && n.corrigeDe && k === n.correccion.obl && antes !== 'Presentada' && n.oblEstado[k].estado === 'Presentada') {
      var o = M.enc(n.corrigeDe);
      o.oblEstado[k].estado = 'Corregida'; o.oblEstado[k].corregidaPor = n.id; o.oblEstado[k].acuse = (o.oblEstado[k].acuse || '') + ' \u00b7 corregida por ' + n.codigo;
      M.log(o, M.OBL_CORTO[k] + ' CORREGIDA por ' + n.codigo + ' (RN-PT-107): el cliente carg\u00f3 el acuse de la correcci\u00f3n (' + n.oblEstado[k].acuse + ')');
      M.log(n, 'Con el acuse de la correcci\u00f3n, ' + o.codigo + ' queda con ' + M.OBL_CORTO[k] + ' Corregida');
      M.persist(); if (M.F.e) { M.refreshFicha(); }
    }
    return r;
  };
  /* Una correccion no tiene vencimiento legal propio: su acuse no se marca como extemporaneo */
  var voC = M.venceObl;
  M.venceObl = function (e, k) { return M.F.nvCorrAcuse && e && e.corrigeDe ? null : voC.apply(this, arguments); };

  /* ================= Grupo C: datos y archivos malos (kit KDM) ================= */
  var TOL = 1; // tolerancia de cuadre matriz vs EEFF en %, parametrizable [PROPUESTA]
  M.KDM = {
    'KDM-01': { n: 'matriz-columnas-desordenadas.xlsx', t: 'Matriz con columnas en otro orden y sin Tax ID' },
    'KDM-02': { n: 'matriz-formato-eeuu.xlsx', t: 'Matriz con n\u00fameros en formato de EE. UU.' },
    'KDM-03': { n: 'eeff-2025-protegido.pdf', t: 'PDF protegido con clave' },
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
  /* Quien carga cada archivo del kit: los insumos, el cliente desde su portal; el Excel de la
     matriz que el cliente adjunto lo importa la firma. La firma no sube insumos por el cliente. */
  var KDM_CLI = ['KDM-03', 'KDM-05', 'KDM-06', 'KDM-06b', 'KDM-07', 'KDM-14'];
  function kdmCli(k) { return KDM_CLI.indexOf(k) >= 0; }
  function nuevoRi(e) { var x = e.expediente = e.expediente || []; return 'RI-' + ('0' + (x.reduce(function (a, r) { return Math.max(a, +String(r.ri).slice(3) || 0); }, 0) + 1)).slice(-2); }
  function ingRows(e, cl) {
    var a = (e.ingestas || []).filter(function (x) { return !cl || x.cli; }).slice(-6);
    if (!a.length) { return '<div class="muted" id="nv-ing" style="font-size:12px">' + (cl ? 'A\u00fan no ha cargado ning\u00fan archivo por aqu\u00ed.' : 'A\u00fan no ha llegado ning\u00fan archivo por aqu\u00ed.') + '</div>'; }
    return '<div id="nv-ing">' + a.map(function (x) { return '<div class="obl-row"><span class="pill ' + (x.ok ? 't-green' : 't-rose') + '">' + h(x.res) + '</span><span>' + h(x.n) + '</span><span class="sp"></span><span class="muted" style="font-size:11px">' + h(x.det) + (!cl && x.cli ? ' \u00b7 lo carg\u00f3 ' + h(M.user(x.por).nombre) : '') + '</span></div>'; }).join('') + '</div>';
  }
  M.novKdmHtml = function (e) {
    if (e.presentado || e.lateral || ['C-LEC', 'C-INV'].indexOf(M.ME.rol) >= 0) { return ''; }
    var cl = M.ME.cara === 'cliente', s = e.subida, al = e.eeffAlerta, x;
    if (cl) {
      x = '<div class="sec" id="nv-kdm"><div class="sec-h">' + I('upload') + '<h5>Archivos para la firma</h5><span class="sp"></span>' +
        (s && s.estado === 'Interrumpida' ? '<button class="btn btn-sm btn-primary" data-act="novUpRean" id="nv-up-rean">Reanudar la subida (' + s.recibido + ' de ' + s.tam + ' MB)</button>' : '<button class="btn btn-sm" data-act="novUpCorte" id="nv-up-corte">' + I('upload') + 'Subir EEFF firmados (60 MB)</button>') +
        '<button class="btn btn-sm" data-act="novEeffcUp" id="nv-eeffc-up">EEFF corregidos</button><button class="btn btn-sm" data-act="novSopUp" id="nv-sop-up">Documento de soporte</button><button class="btn btn-sm" data-act="novSubir" id="nv-subir">' + I('upload') + 'Cargar archivo</button></div>' +
        '<div class="muted" style="font-size:11.5px;margin-bottom:6px">Si un archivo no entra, aqu\u00ed queda el motivo. La firma recibe el mismo aviso.</div>';
    } else {
      x = '<div class="sec" id="nv-kdm"><div class="sec-h">' + I('upload') + '<h5>Archivos del cliente</h5><span class="sp"></span><button class="btn btn-sm" data-act="novSubir" id="nv-subir">' + I('upload') + 'Importar matriz del cliente</button></div>' +
        '<div class="muted" style="font-size:11.5px;margin-bottom:6px">Los insumos los carga el cliente desde su portal y aqu\u00ed llega el aviso de cada carga. La firma solo importa a la matriz el Excel que el cliente adjunt\u00f3.</div>';
    }
    x += ingRows(e, cl);
    if (s) { x += '<div class="obl-row" id="nv-subida"><span class="pill ' + (s.estado === 'Completa' ? 't-green' : 't-amber') + '">' + h(s.estado) + '</span><span>' + h(s.nombre) + '</span><span class="sp"></span><span class="muted" style="font-size:11px">' + (s.estado === 'Completa' ? 'Reanudada desde ' + s.reanudadaDesde + ' MB; huella verificada al final' : 'Recibidos ' + s.recibido + ' de ' + s.tam + ' MB: no se registr\u00f3 un archivo incompleto') + '</span></div>'; }
    if (al) { x += '<div class="note ' + (al.estado === 'Con alerta' ? 'amber' : 'blue') + '" id="nv-eeff-al" style="margin-top:8px"><div>' + h(al.n) + ' es del periodo ' + al.periodo + ' y el encargo es del AG ' + e.ag + '. ' + (al.estado === 'Con alerta' ? (cl ? 'Qued\u00f3 con alerta: la firma decide si lo acepta.' : 'No se acepta sin una observaci\u00f3n firmada. <button class="btn btn-sm" data-act="novEeffRev" id="nv-eeff-rev">Aceptar con observaci\u00f3n</button>') : 'Aceptado con observaci\u00f3n de ' + h(M.user(al.u).nombre) + ': ' + h(al.obs)) + '</div></div>'; }
    var ec = e.eeffCorr;
    if (cl && ec) { x += '<div class="note blue" id="nv-eeffc-est" style="margin-top:8px"><div>EEFF corregidos ' + ec.ri + ' (' + h(ec.archivo) + '): ' + (ec.estado === 'Por revisar' ? 'en revisi\u00f3n de la firma.' : 'aceptados por la firma.') + '</div></div>'; }
    return x + '</div>';
  };
  ACT.novSubir = function () {
    var cl = M.ME.cara === 'cliente';
    M.modal('<div class="modal-head"><h3>' + (cl ? 'Elegir el archivo a cargar' : 'Elegir el Excel de matriz a importar') + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body" id="nv-picker"><p class="muted" style="margin-top:0">' + (cl ? 'Archivos de su equipo (de prueba, del kit de novedades):' : 'Excel de matriz que adjunt\u00f3 el cliente (de prueba, del kit de novedades):') + '</p>' +
      Object.keys(M.KDM).filter(function (k) { return kdmCli(k) === cl; }).map(function (k) { return '<div class="obl-row" style="cursor:pointer" data-act="novKdmPick" data-k="' + k + '" id="nv-' + k.toLowerCase() + '"><span style="display:inline-flex;width:16px;height:16px;flex:none;margin-right:8px">' + I('file') + '</span><b>' + h(M.KDM[k].n) + '</b><span class="sp"></span><span class="muted" style="font-size:11px">' + h(M.KDM[k].t) + '</span></div>'; }).join('') +
      '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button></div>', 'md');
  };
  /* Un soporte (carta, certificado) entra al expediente por el portal, con su RI: no llega por fuera del sistema */
  ACT.novSopUp = function () {
    if (M.ME.cara !== 'cliente') { M.toast('Los documentos de soporte los carga el cliente desde su portal'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    M.modal('<div class="modal-head"><h3>Cargar un documento de soporte</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="fld"><label>Archivo <span class="req">*</span></label><select class="in" id="nv-sop-file"><option value="">Elija el archivo de su equipo (simulado)</option><option>certificado-composicion-accionaria-2025.pdf</option><option>carta-del-grupo.pdf</option></select><span class="help">Queda en el expediente del encargo con su n\u00famero de radicado interno (RI)</span></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="novSopEnv" id="nv-sop-env">' + I('upload') + 'Cargar</button></div>', 'md');
    return true;
  };
  ACT.novSopEnv = function () {
    var e = M.F.e, arch = M.$('#nv-sop-file').value; if (M.ME.cara !== 'cliente') { return false; }
    if (!arch) { M.toast('Elija el archivo'); return false; }
    var ri = nuevoRi(e);
    e.expediente.push({ ri: ri, nombre: arch, tam: '0,4 MB', v: 1, por: M.ME.id, f: M.iso(M.TODAY), sha: M.sha(e.id + arch), mal: 'OK', alertas: [], estado: 'Disponible' });
    e.ingestas = (e.ingestas || []).concat([{ n: arch, ok: true, res: 'Recibido', det: ri + ' en el expediente', f: M.iso(M.TODAY), cli: true, por: M.ME.id }]);
    M.log(e, 'Documento de soporte cargado por ' + M.ME.nombre + ': ' + ri + ' ' + arch);
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Documento recibido: ' + ri + ' en el expediente'); return true;
  };
  /* La firma decide sobre un archivo del cliente que quedo con alerta (EEFF de otro periodo) */
  ACT.novEeffRev = function () {
    var e = M.F.e, a = e.eeffAlerta; if (!a) { return false; }
    M.modal('<div class="modal-head"><h3>Aceptar ' + h(a.n) + ' con observaci\u00f3n</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="note" id="nv-kdm-mot">El documento es del <b>' + a.periodo + '</b> y el encargo es del AG ' + e.ag + '. Solo se acepta con una observaci\u00f3n firmada por quien decide.</div><div class="fld" style="margin-top:10px"><label>Observaci\u00f3n firmada</label><textarea class="in" id="nv-obs" rows="2"></textarea></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="novEeffAcep" id="nv-eeff-acep">Aceptar</button></div>', 'md');
  };
  ACT.novKdmPick = function (el) { M.closeModal(el.closest('.modal-bg')); ACT.novKdm(el); };
  function ingesta(e, k, ok, res, det) {
    e.ingestas = (e.ingestas || []).concat([{ kdm: k, n: M.KDM[k].n, ok: ok, res: res, det: det, f: M.iso(M.TODAY), cli: M.ME.cara === 'cliente', por: M.ME.id }]);
    M.log(e, 'Carga ' + M.KDM[k].n + ' (' + k + '): ' + res + '. ' + det);
  }
  function resModal(tit, body, foot) {
    M.modal('<div class="modal-head"><h3>' + tit + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body" id="nv-kdm-res">' + body + '</div><div class="modal-foot"><span class="sp"></span>' + (foot || '') + '<button class="btn" data-act="closeModal">Cerrar</button></div>', 'md');
  }
  function shaC(k) { return M.sha('contenido:' + k.replace('KDM-06', 'EEFF-OK')); }
  ACT.novKdm = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), f = M.KDM[k], cl = M.ME.cara === 'cliente';
    if (kdmCli(k) !== cl) { M.toast(cl ? 'El Excel de la matriz lo importa la firma' : 'Ese archivo lo carga el cliente desde su portal: la firma no sube insumos por \u00e9l'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (!cl && ['T-DOC', 'T-GER', 'T-SOC'].indexOf(M.ME.rol) < 0) { M.toast('La matriz del cliente la importan el documentador o el gerente'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (k === 'KDM-01') {
      var map = [['Vinculado', 'Vinculado (C)'], ['Monto', 'Monto (D)'], ['Tipo', 'Tipo de operaci\u00f3n (B)'], ['M\u00e9todo', 'M\u00e9todo (E)']];
      ingesta(e, k, false, 'Rechazado completo', 'Falta la columna obligatoria Tax ID; no se carg\u00f3 ninguna fila');
      resModal('Importar ' + f.n, '<p>Columnas reconocidas por su encabezado (mapeo propuesto):</p>' + map.map(function (m) { return '<div class="obl-row"><span>' + m[0] + '</span><span class="sp"></span><span class="pill t-green">' + m[1] + '</span></div>'; }).join('') + '<div class="note" id="nv-kdm-falta" style="margin-top:8px">Falta la columna obligatoria <b>Tax ID</b>. El archivo se rechaza completo: no queda ninguna fila a medio cargar.</div>');
    } else if (k === 'KDM-02') {
      M.F.nvUS = ['1,234,567.89', '380,000,000.00', '95,250.5', '2,600,000,000', '12.75'];
      resModal('Importar ' + f.n, '<p>El formato num\u00e9rico es ambiguo. As\u00ed se leer\u00eda cada valor si es formato de EE. UU.:</p><div id="nv-prev">' + M.F.nvUS.map(function (s) { return '<div class="obl-row"><span class="src">' + s + '</span><span class="sp"></span><b>' + M.num(Number(s.replace(/,/g, '')), 2) + '</b></div>'; }).join('') + '</div><p class="muted">Nada se carga hasta confirmar el formato.</p>', '<button class="btn btn-primary" data-act="novKdmUS" id="nv-kdm-conf">Confirmar formato EE. UU. e importar</button>');
    } else if (k === 'KDM-03' || k === 'KDM-05') {
      var mot = { 'KDM-03': 'protegido con clave: no se puede leer', 'KDM-05': 'archivo vac\u00edo (0 bytes)' }[k];
      e.rechazados = (e.rechazados || []).concat([{ n: f.n, motivo: mot, f: M.iso(M.TODAY), estado: 'Rechazado' }]);
      ingesta(e, k, false, 'Rechazado', mot + '. No entra al expediente; el motivo queda a la vista del cliente y de la firma');
      resModal('Cargar ' + f.n, '<div class="note" id="nv-kdm-mot">Rechazado: ' + mot + '. La solicitud sigue sin cargar y el archivo no entra al expediente. La firma recibe este mismo aviso.</div>');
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
      ingesta(e, k, false, 'Con alerta', 'El periodo del documento (2024) no coincide con el AG ' + e.ag + '; la firma decide si lo acepta con una observaci\u00f3n firmada');
      resModal('Cargar ' + f.n, '<div class="note" id="nv-kdm-mot">El documento es del <b>2024</b> y el encargo es del AG ' + e.ag + '. Queda <b>con alerta</b>: la firma decide si lo acepta con una observaci\u00f3n firmada.</div>');
    } else if (k === 'KDM-08') {
      var ops = [{ monto: 650000 }, { monto: 95000 }], suma = ops.reduce(function (a, o) { return a + o.monto; }, 0), ing = (e.eeff && e.eeff.ingresosNetos) || e.ingresos, rat = ing / suma;
      M.F.nvUSD = ops;
      ingesta(e, k, false, 'Alerta de moneda', 'Las operaciones suman ' + M.money(suma) + ' frente a ingresos de ' + M.money(ing) + ' (x' + M.num(Math.round(rat)) + ')');
      resModal('Importar ' + f.n, '<div class="note" id="nv-kdm-mot">Orden de magnitud sospechoso: las operaciones suman ' + M.money(suma) + ' y los ingresos de los EEFF son ' + M.money(ing) + ' (unas ' + M.num(Math.round(rat)) + ' veces). Parece estar en <b>USD</b>.</div><div class="grid2" style="margin-top:10px"><div class="fld"><label>Tasa de cambio (COP por USD) <span class="req">*</span></label><input class="in" id="nv-trm" inputmode="numeric"></div><div class="fld"><label>Fecha de la tasa <span class="req">*</span></label><input class="in" type="date" id="nv-trm-fecha"></div></div><div class="fld"><label>Fuente <span class="req">*</span></label><input class="in" id="nv-trm-fuente" placeholder="Ej.: TRM certificada, Superintendencia Financiera"></div><p class="muted" style="font-size:11.5px">El sistema no trae una tasa propia: la escribe quien importa y queda con su fuente, su fecha y su nombre en cada fila. El criterio de conversi\u00f3n (tasa de cada operaci\u00f3n, promedio del a\u00f1o o de cierre) est\u00e1 por definir con la firma [Verificar con asesor]; la maqueta aplica una sola tasa a las filas del archivo.</p>', '<button class="btn btn-primary" data-act="novUsd" id="nv-usd">Convertir e importar</button>');
    } else if (k === 'KDM-09') {
      var v0 = e.vinculados[0];
      e.vinculados.push({ id: 'v-dup', nombre: v0.nombre + ' L.L.C.', pais: v0.pais, tipoV: v0.tipoV, taxId: v0.taxId, ciudad: v0.ciudad });
      e.operaciones.push({ id: M.uid('op'), tipo: '30', vinculadoId: 'v-dup', monto: 120000000, metodo: 'TU', ded: 'SI' });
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
      e.operaciones.push({ id: M.uid('op'), tipo: '30', vinculadoId: v1.id, monto: 50000000, metodo: 'TU', ded: 'SI', fecha: (e.ag + 1) + '-02-15' });
      e.operaciones.push({ id: M.uid('op'), tipo: '30', vinculadoId: v1.id, monto: -8000000, metodo: 'TU', ded: 'SI' });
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
    M.F.nvUS.forEach(function (s) { e.operaciones.push({ id: M.uid('op'), tipo: '30', vinculadoId: v.id, monto: Number(s.replace(/,/g, '')), metodo: 'TU', ded: 'SI', nvUS: s }); });
    ingesta(e, 'KDM-02', true, 'Importado', M.F.nvUS.length + ' filas le\u00eddas en formato EE. UU. tras confirmar');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Formato confirmado: ' + M.F.nvUS.length + ' filas importadas');
  };
  ACT.novEeffAcep = function () {
    var e = M.F.e, o = (M.$('#nv-obs').value || '').trim();
    if (!e.eeffAlerta || e.eeffAlerta.estado !== 'Con alerta') { return false; }
    if (!o) { M.toast('Sin observaci\u00f3n firmada no se aceptan EEFF de otro a\u00f1o'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    e.eeffAlerta.estado = 'Aceptado con observaci\u00f3n'; e.eeffAlerta.obs = o; e.eeffAlerta.u = M.ME.id;
    M.log(e, 'EEFF ' + e.eeffAlerta.n + ' aceptados con observaci\u00f3n firmada por ' + M.ME.nombre + ': ' + o);
    M.persist(); M.closeModal(); M.refreshFicha();
  };
  ACT.novUsd = function () {
    var e = M.F.e, v = e.vinculados[0], t = +String(M.$('#nv-trm').value).replace(/\D/g, ''), fu = (M.$('#nv-trm-fuente').value || '').trim(), fe = M.$('#nv-trm-fecha').value;
    if (!(t > 0) || !fu || !fe) { M.toast('Escriba la tasa, su fuente y su fecha: sin eso no se convierte'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    var tx = 'tasa ' + M.num(t) + ' del ' + M.fd(M.parseIso(fe)) + ' (' + fu + '; la escribi\u00f3 ' + M.ME.nombre + ')';
    M.F.nvUSD.forEach(function (o) { e.operaciones.push({ id: M.uid('op'), tipo: '30', vinculadoId: v.id, monto: o.monto * t, metodo: 'TU', ded: 'SI', conv: 'USD ' + M.num(o.monto) + ' x ' + tx }); });
    ingesta(e, 'KDM-08', true, 'Convertido', M.F.nvUSD.length + ' filas convertidas con ' + tx + '; la conversi\u00f3n queda trazada en cada fila');
    M.log(e, 'Matriz en USD convertida a pesos con ' + tx + ' [Verificar con asesor: criterio de conversi\u00f3n por definir]');
    M.persist(); M.closeModal(); M.refreshFicha(); return true;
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
      if (o.dianErr) { out.push({ sev: 'A', cod: 'DIAN', celda: 'D' + (i + 2), txt: 'Rechazo de la DIAN sin corregir: ' + o.dianErr.txt + '.' }); }
    });
    return out;
  };

  /* NV-C11: mover un insumo a la entidad correcta del mismo grupo: boton Mover de cada fila del expediente (doc.js) */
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
  M.novEditBtn = function (e, c) { return '<button class="btn btn-sm" data-act="novEditNodo" data-node="' + c + '" id="nv-edit-' + c.replace(/\./g, '-') + '">' + I('file') + 'Editar</button>'; };
  M.novGuardarNodo = function (e, c, texto, base, uid) {
    var s = e.doc.nodos[c]; s.ver = s.ver || 0;
    if (base !== s.ver) { return { conflicto: true, suyo: texto, otro: s.texto, otroPor: s.por, ver: s.ver }; }
    s.texto = texto; s.ver++; s.por = uid; s.f = M.iso(M.TODAY); s.escritaPor = uid; if (s.estado === 'Borrador IA' || s.estado === 'Aprobado' || s.estado === 'Desactualizado') { s.estado = 'En revisi\u00f3n'; delete s.vieja; } e.doc.verificado = false;
    if (M.docHist) { M.docHist(s, 'Editada', M.user(uid).nombre); }
    M.log(e, 'Documento: secci\u00f3n ' + c + ' editada (versi\u00f3n ' + s.ver + '); queda en revisi\u00f3n. Guard\u00f3 ' + M.user(uid).nombre); M.persist();
    return { conflicto: false, ver: s.ver };
  };
  ACT.novEditNodo = function (el) {
    var e = M.F.e, c = el.getAttribute('data-node'), s = e.doc.nodos[c];
    M.F.nvEd = { c: c, base: s.ver || 0 };
    M.modal('<div class="modal-head"><h3>Editar la secci\u00f3n ' + c + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="fld"><label for="nv-nodo-txt">Texto de la secci\u00f3n</label><textarea class="in" id="nv-nodo-txt" rows="6">' + h(s.texto || '') + '</textarea><span class="help">Las filas de una tabla van en l\u00edneas seguidas, as\u00ed: | dato | dato |. Lo que falte por validar se marca [[validacion: qu\u00e9 falta]].</span></div><div class="muted" style="font-size:11px;margin-top:4px">Abierta sobre la versi\u00f3n ' + (s.ver || 0) + '</div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="novEditSave" id="nv-edit-save">Guardar</button></div>', 'lg');
  };
  ACT.novEditSave = function () {
    var e = M.F.e, d = M.F.nvEd, tx = M.$('#nv-nodo-txt').value;
    if (!e.doc.nodos[d.c].texto && !tx.trim()) { M.toast('Primero redacte la secci\u00f3n'); return false; }
    if (!tx.trim()) { M.toast('Escriba el texto de la secci\u00f3n'); return false; }
    if (tx.length > 40000) { M.toast('El texto pasa de 40.000 caracteres'); return false; }
    var r = M.novGuardarNodo(e, d.c, tx, d.base, M.ME.id);
    M.closeModal();
    if (r.conflicto) {
      M.log(e, 'Conflicto al guardar la secci\u00f3n ' + d.c + ': ' + M.user(r.otroPor).nombre + ' guard\u00f3 antes (versi\u00f3n ' + r.ver + '); nada se pis\u00f3');
      M.modal('<div class="modal-head"><h3>Otra persona guard\u00f3 antes</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body" id="nv-conf"><p>' + h(M.user(r.otroPor).nombre) + ' guard\u00f3 esta secci\u00f3n mientras usted escrib\u00eda (versi\u00f3n ' + r.ver + '). Abajo est\u00e1 el texto guardado y despu\u00e9s el suyo: pase al suyo lo que quiera conservar. Nada se pis\u00f3.</p><div style="display:grid;grid-template-columns:1fr 1fr;gap:10px"><div><b>Lo que est\u00e1 guardado</b><div class="src-box" id="nv-conf-otro">' + h(r.otro) + '</div></div><div><b>Lo suyo (sin guardar)</b><div class="src-box" id="nv-conf-suyo">' + h(r.suyo) + '</div></div></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="novEditEncima" id="nv-conf-encima">Ya lo revis\u00e9: guardar el m\u00edo encima</button></div>', 'lg');
      M.F.nvEd = { c: d.c, base: r.ver, suyo: r.suyo };
    } else { M.refreshFicha(); M.toast('Secci\u00f3n guardada (versi\u00f3n ' + r.ver + ')'); }
  };

  ACT.novEditEncima = function () {
    var e = M.F.e, d = M.F.nvEd; if (!d || d.suyo == null) { return false; }
    var r = M.novGuardarNodo(e, d.c, d.suyo, e.doc.nodos[d.c].ver || 0, M.ME.id);
    M.closeModal(); M.refreshFicha(); M.toast('Secci\u00f3n guardada (versi\u00f3n ' + r.ver + '): qued\u00f3 su texto'); return true;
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
    var ops = M.USERS.filter(function (x) { return x.cara === 'firma' && x.id !== u.id && x.activo !== false && M.conRolPt(x); });
    M.modal('<div class="modal-head"><h3>Retiro de ' + h(u.nombre) + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="src-box" id="nv-carga">Carga actual: <b>' + ts.length + ' tarea(s) abiertas</b> en el tablero y <b>' + es.length + ' encargo(s)</b> como documentador. Sus borradores pasan con su historial.</div>' +
      '<div class="fld" style="margin-top:10px"><label>Reasignar todo a</label><select class="in" id="nv-reasig"><option value="">(elija)</option>' + ops.map(function (x) { return '<option value="' + x.id + '">' + h(x.nombre) + ' \u00b7 ' + h(x.rolTxt) + '</option>'; }).join('') + '</select></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="novRetiroOk" id="nv-retiro-ok">Reasignar y desactivar</button></div>', 'md');
  };
  ACT.novRetiroOk = function () {
    var u = M.user(M.F.nvRet), a = M.$('#nv-reasig').value;
    if (!a) { M.toast('No se desactiva sin reasignar antes su carga'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
    /* Quien documenta no puede ser quien revisa la calidad ni quien aprueba la emision del mismo encargo */
    var choque = M.ENCARGOS.filter(function (x) { return x.docId === u.id && !x.presentado && (x.qaId === a || x.socioId === a); })[0];
    if (choque) { M.F.nvMsg = 'No se reasigna a ' + M.user(a).nombre + ': es ' + (choque.qaId === a ? 'quien revisa la calidad' : 'el socio que aprueba la emisi\u00f3n') + ' de ' + choque.codigo + ', y quien documenta no puede revisar ni aprobar su propio trabajo. Elija a otra persona'; M.toast(M.F.nvMsg); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; }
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
    if (M.ME.rol !== 'T-GER' && M.ME.rol !== 'T-SOC') { return ''; }
    var us = M.USERS.filter(function (u) { return u.clienteId === e.clienteId && u.cara === 'cliente' && u.activo !== false; }), adm = us.filter(function (u) { return u.rol === 'C-ADM'; });
    if (!adm.length) { return ''; }
    /* El rol pasa a una persona de la empresa con acceso vigente; un invitado externo no puede tenerlo */
    var otros = us.filter(function (u) { return u.rol !== 'C-ADM' && u.rol !== 'C-INV' && !M.accVencido(M.ACC[u.id]); });
    return '<div class="sec" id="nv-adm"><div class="sec-h">' + I('users') + '<h5>Administrador del cliente</h5></div><div style="display:flex;gap:6px;flex-wrap:wrap"><button class="btn btn-sm" data-act="novRevAdm" data-u="' + adm[0].id + '" id="nv-rev-adm">Revocar a ' + h(adm[0].nombre) + '</button>' + otros.map(function (o) { return '<button class="btn btn-sm btn-primary" data-act="novTransf" data-de="' + adm[0].id + '" data-a="' + o.id + '" id="nv-transf-' + o.id + '">Transferir a ' + h(o.nombre) + '</button>'; }).join('') + '</div></div>';
  };
  function soloGest() { if (M.ME.rol === 'T-GER' || M.ME.rol === 'T-SOC') { return true; } M.toast('Solo el gerente o el socio cambian al administrador del cliente'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
  ACT.novRevAdm = function (el) {
    if (!soloGest()) { return false; }
    var e = M.F.e, u = M.user(el.getAttribute('data-u')), otros = M.USERS.filter(function (x) { return x.clienteId === u.clienteId && x.rol === 'C-ADM' && x.activo !== false && x.id !== u.id; });
    if (!otros.length) { M.log(e, 'Intento bloqueado: ' + M.ME.nombre + ' quiso revocar a ' + u.nombre + ', \u00fanico administrador del cliente'); M.persist(); M.toast('No se revoca: el cliente quedar\u00eda sin administrador. Transfiera primero el rol'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    M.F.admU = u.id;
    M.ptMotivo('Revocar a ' + h(u.nombre), h(u.nombre) + ' deja de entrar a los datos de su empresa. Lo que envi\u00f3 queda a su nombre.', 'Revocar', 'novRevAdmOk', 'Motivo');
    return true;
  };
  ACT.novRevAdmOk = function () {
    if (!soloGest()) { return false; }
    var e = M.F.e, u = M.user(M.F.admU), m = M.ptMotivoVal('', 'Escriba el motivo: queda en la bit\u00e1cora'); if (!u || !m) { return false; }
    u.activo = false; u.retiro = M.iso(M.TODAY);
    M.log(e, 'Acceso de ' + u.nombre + ' (administrador del cliente) revocado; lo que envi\u00f3 queda a su nombre. Motivo: ' + m);
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Acceso de ' + u.nombre + ' revocado'); return true;
  };
  ACT.novTransf = function (el) {
    if (!soloGest()) { return false; }
    var de = M.user(el.getAttribute('data-de')), a = M.user(el.getAttribute('data-a'));
    if (a.rol === 'C-INV' || M.accVencido(M.ACC[a.id])) { M.toast('El rol pasa a una persona de la empresa con acceso vigente; un invitado externo no puede tenerlo'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    M.F.admDe = de.id; M.F.admA = a.id;
    M.ptMotivo('Transferir el rol de ' + h(de.nombre) + ' a ' + h(a.nombre), h(a.nombre) + ' pasa a ser administrador del cliente en todos sus encargos y ' + h(de.nombre) + ' pierde el acceso. Las invitaciones hechas siguen vigentes.', 'Transferir', 'novTransfOk', 'Motivo');
    return true;
  };
  ACT.novTransfOk = function () {
    if (!soloGest()) { return false; }
    var de = M.user(M.F.admDe), a = M.user(M.F.admA), e = M.F.e, m = M.ptMotivoVal('', 'Escriba el motivo: queda en la bit\u00e1cora'); if (!de || !a || !m) { return false; }
    a.rol = 'C-ADM'; a.rolTxt = 'Administrador del cliente'; de.activo = false; de.retiro = M.iso(M.TODAY);
    if (M.ACC[a.id]) { M.ACC[a.id].secs = M.FORM_KEYS.slice(); delete M.ACC[a.id].encs; }
    (M.INVIT || []).forEach(function (x) { if (x.clienteId === de.clienteId && !x.invitadoPor) { x.invitadoPor = de.id; } });
    M.log(e, 'Rol de administrador del cliente transferido de ' + de.nombre + ' a ' + a.nombre + '; ' + de.nombre + ' pierde el acceso; sus invitaciones siguen vigentes y lo que envi\u00f3 queda a su nombre. Motivo: ' + m);
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Rol de administrador transferido a ' + a.nombre); return true;
  };

  /* NV-D05: no adelantarse a los pasos */
  M.novOrden = function (e) { return (!e.presentado && !(e.doc && e.doc.pub)) ? (e.aprobadoPor ? 'La emisi\u00f3n est\u00e1 aprobada pero falta publicar la versi\u00f3n: la publica ' + M.user(e.gerenteId).nombre + ' (gerente)' : 'A\u00fan no hay emisi\u00f3n aprobada (C-EMI): la tiene ' + M.user(e.socioId).nombre + ' (socio)') + '. El acuse se carga despu\u00e9s de publicar y presentar' : ''; };

  /* NV-D07: la sesion vence mientras se diligencia: autoguardado y recuperacion */
  M.novExpirar = function () {
    M.persist(); M.$$('.modal-bg').forEach(function (b) { if (b.id !== 'simdock') { b._onClose = null; b.remove(); } });
    M.F.nvRecup = { u: M.ME.id, f: M.iso(M.TODAY) }; M.toast('La sesi\u00f3n venci\u00f3 a los 15 minutos de inactividad (simulado); el autoguardado conserv\u00f3 lo escrito');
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
  var SOLO_LECT = ['Entregado', 'Cerrado', 'Archivado', 'Cancelado'];
  M.novImpacto = function (ag) {
    return encsAg(ag).map(function (e) {
      var cl = M.cliente(e.clienteId), s = L2.sujecion(e), a = oblsDe(e.suj), b = oblsDe(s), v = L2.vencimiento(cl.nit, e.ag).fecha, vc = L2.vencimientoCbc(e.ag).fecha;
      var gana = [], pierde = [], est = M.encEstado ? M.encEstado(e) : '', sl = SOLO_LECT.indexOf(est) >= 0 || !!e.presentado;
      ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) { if (b[k] && !a[k]) { gana.push(k); } if (a[k] && !b[k]) { pierde.push(k); } });
      return { e: e, presentado: sl, estado: SOLO_LECT.indexOf(est) >= 0 ? est : 'Entregado', gana: gana, pierde: pierde, v0: M.iso(e.vence), v1: M.iso(v), vc0: M.iso(e.venceCbc), vc1: M.iso(vc), suj: s, porAplicar: sl || !M.opcPend ? [] : M.opcPend(e) };
    });
  };
  /* Reapertura de un ano aprobado: la pide metodologia y la aprueba un socio distinto de quien la pidio (textos del sistema real) */
  M.parReabHtml = function (ag, p) {
    if (M.ME.cara !== 'firma' || !M.conRolPt()) { return ''; }
    var r = p.reab, soc = M.ME.rol === 'T-SOC', x = '';
    if (p.estado === 'Aprobado' && (!r || r.estado === 'Cerrada')) { if (M.ME.rol !== 'T-MET') { return ''; } x = '<button class="btn btn-sm" data-act="novParReab" data-ag="' + ag + '" id="nv-par-reab-' + ag + '">' + I('history') + 'Pedir reapertura de ' + ag + ' (RN-PT-111)</button>'; }
    else if (r && r.estado === 'Solicitada') { x = '<div class="src-box">Reapertura pedida por ' + h(M.user(r.por).nombre) + ': ' + h(r.motivo) + '</div><div style="display:flex;gap:8px;align-items:center;margin-top:6px"><button class="btn btn-sm btn-primary" data-act="novParReabApr" data-ag="' + ag + '" id="nv-par-reabapr-' + ag + '" title="Lo aprueba el socio"' + (soc ? '' : ' disabled') + '>Aprobar la reapertura de ' + ag + '</button>' + (soc ? '' : '<span class="muted" style="font-size:12px">Lo aprueba el socio</span>') + '</div>'; }
    else if (r && r.estado === 'Abierta') {
      x = '<div class="note amber" id="nv-par-abierta-' + ag + '">A\u00f1o ' + ag + ' reabierto: ' + h(r.motivo) + '. Al aprobar se recalcula cada encargo del AG; los ya entregados no se tocan.</div>';
      x += '<div class="fld" style="margin-top:6px"><label for="nv-par-fuente-' + ag + '">Fuente del cambio de ' + ag + ' (obligatoria)</label><input class="in" data-on="change:novParFuente" data-ag="' + ag + '" id="nv-par-fuente-' + ag + '" value="' + h(r.fuente || '') + '"' + (soc || M.ME.rol === 'T-MET' ? '' : ' disabled') + '></div>';
      x += '<div style="display:flex;gap:8px;align-items:center;margin-top:6px"><button class="btn btn-sm" data-act="novParImp" data-ag="' + ag + '" id="nv-par-imp-' + ag + '">Ver el impacto de ' + ag + '</button>' + (r.impVisto ? '<span class="pill t-green" id="nv-par-visto-' + ag + '">Impacto visto</span>' : '') + '</div>';
    }
    else { return ''; }
    return '<div id="nv-par-' + ag + '" style="margin-top:10px;border-top:1px dashed var(--line-2);padding-top:8px">' + x + '</div>';
  };
  ACT.novParReab = function (el) {
    if (!M.parSoloMetRol()) { return false; }
    var ag = M.F.nvParAg = el.getAttribute('data-ag');
    M.modal('<div class="modal-head"><h3>Reabrir los par\u00e1metros del AG ' + ag + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' +
      '<div class="src-box" id="nv-impacto">El a\u00f1o vuelve a Borrador para corregirlo. El socio aprueba la reapertura y despu\u00e9s el cambio; antes de aprobar se ve qu\u00e9 encargos cambian. Lo ya entregado no se toca.</div>' +
      '<div class="fld" style="margin-top:12px"><label>Motivo <span class="req">*</span></label><textarea class="in" id="nv-motivo" rows="2" maxlength="500"></textarea></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="novParReabOk" id="nv-par-reab-ok">Pedir la reapertura</button></div>', 'md');
    return true;
  };
  ACT.novParReabOk = function () {
    if (!M.parSoloMetRol()) { return false; }
    var p = M.PARAMS[M.F.nvParAg], m = ((M.$('#nv-motivo') || {}).value || '').trim();
    if (!m) { M.toast('Escriba el motivo de la reapertura'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (p.estado !== 'Aprobado') { M.toast('El AG ' + p.ag + ' est\u00e1 en Borrador: se puede editar sin reabrirlo'); return false; }
    if (p.reab && p.reab.estado !== 'Cerrada') { M.toast('Ya hay una reapertura pedida para este a\u00f1o'); return false; }
    p.reab = { estado: 'Solicitada', por: M.ME.id, motivo: m, f: M.iso(M.TODAY) };
    p.cambios = p.cambios || []; p.cambios.unshift({ t: M.iso(M.TODAY), por: M.ME.nombre, txt: 'Reapertura pedida: ' + m });
    M.persist(); M.closeModal(); M.renderParams(); M.toast('Reapertura pedida al socio'); return true;
  };
  ACT.novParReabApr = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')];
    if (M.ME.rol !== 'T-SOC') { M.toast('Solo el socio aprueba la reapertura'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (!p.reab || p.reab.estado !== 'Solicitada') { M.toast('No hay una reapertura por aprobar en este a\u00f1o'); return false; }
    if (p.reab.por === M.ME.id) { M.toast('Segregaci\u00f3n: quien pidi\u00f3 la reapertura no puede aprobarla'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    p.reab.estado = 'Abierta'; p.reab.aprobo = M.ME.id; p.reab.impVisto = false; p.estado = 'Borrador'; p.editadoPor = null; p.editores = [];
    p.cambios.unshift({ t: M.iso(M.TODAY), por: M.ME.nombre, txt: 'Reapertura aprobada: el a\u00f1o vuelve a Borrador' });
    M.persist(); M.renderParams(); M.toast('AG ' + p.ag + ' reabierto: corrija y vuelva a aprobar'); return true;
  };
  M.ON.novParFuente = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], v = el.value.trim();
    if (M.ME.rol !== 'T-MET' && M.ME.rol !== 'T-SOC') { M.renderParams(); M.toast('La fuente del cambio la escribe metodolog\u00eda o el socio'); return false; }
    if (!v) { M.renderParams(); M.toast('Escriba la fuente del cambio'); return false; }
    if (!p.reab || p.reab.estado !== 'Abierta') { M.renderParams(); M.toast('El a\u00f1o no est\u00e1 reabierto'); return false; }
    if (p.reab.fuente === v) { M.toast('Sin cambios'); return false; }
    p.reab.fuente = v; p.cambios.unshift({ t: M.iso(M.TODAY), por: M.ME.nombre, txt: 'Fuente del cambio: ' + v });
    M.persist(); M.renderParams(); M.toast('Fuente del cambio guardada'); return true;
  };
  function impHtml(ag) {
    var im = M.novImpacto(ag), nC = 0;
    var rows = im.map(function (r) {
      var mv = r.v0 !== r.v1 || r.vc0 !== r.vc1, ch = r.gana.length || r.pierde.length || mv || r.porAplicar.length; if (ch) { nC++; }
      return '<tr id="nv-imp-' + r.e.id + '"><td>' + h(r.e.codigo) + ' \u00b7 ' + h(M.cliente(r.e.clienteId).nombre) + '</td><td>' + (r.presentado ? '<span class="pill t-slate">' + r.estado + ': solo alerta</span>' : '') + (r.gana.length ? '<span class="pill t-green">Gana ' + r.gana.join(', ') + '</span>' : '') + (r.pierde.length ? '<span class="pill t-rose">Pierde ' + r.pierde.join(', ') + '</span>' : '') + (mv ? '<span class="pill t-amber">Vence ' + M.fd(M.parseIso(r.v0)) + ' \u2192 ' + M.fd(M.parseIso(r.v1)) + '</span>' : '') + (r.porAplicar.length ? '<span class="pill t-violet" data-opc="1" title="' + h(r.porAplicar.join('; ')) + '">Opci\u00f3n por aplicar</span>' : '') + (!ch && !r.presentado ? '<span class="muted">Sin cambio</span>' : '') + '</td></tr>';
    }).join('');
    return { n: im.length, cambian: nC, html: im.length ? '<table class="dt" id="nv-imp"><thead><tr><th>Encargo</th><th>Qu\u00e9 cambia</th></tr></thead><tbody>' + rows + '</tbody></table>' : '' };
  }
  ACT.novParImp = function (el) {
    var ag = el.getAttribute('data-ag'), p = M.PARAMS[ag];
    if (!M.conRolPt()) { return false; }
    var x = impHtml(ag);
    if (p.reab && p.reab.estado === 'Abierta' && !p.reab.impVisto) { p.reab.impVisto = true; M.persist(); M.renderParams(); }
    M.modal('<div class="modal-head"><h3>Impacto de los par\u00e1metros del AG ' + ag + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="src-box" id="nv-imp-res">' + (x.n ? x.n + ' encargo(s) del AG; ' + x.cambian + ' cambian.' : 'No hay encargos del AG ' + ag + ': el cambio no afecta a ninguno.') + '</div>' + x.html + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal" id="nv-imp-volver">Volver</button></div>', 'lg');
    return true;
  };
  /* Al aprobar tras una reapertura se recalcula cada encargo del AG; los ya entregados solo reciben la alerta (lo llama prog.js) */
  M.parRecalcular = function (ag, p, reab) {
    if (!reab) { return; }
    var im = M.novImpacto(ag);
    reab.estado = 'Cerrada'; p.reabHist = (p.reabHist || []).concat([reab]);
    var res = { movidos: 0, cambios: 0, alertas: 0, porAplicar: 0 };
    im.forEach(function (x) {
      var e = x.e, mv = x.v0 !== x.v1 || x.vc0 !== x.vc1;
      if (x.presentado) { { e.alertaParams = 'Par\u00e1metros del AG ' + ag + ' corregidos tras presentar: revisar si procede una correcci\u00f3n'; M.log(e, e.alertaParams + ' (' + reab.fuente + '). No se toc\u00f3 nada'); res.alertas++; } return; }
      e.suj = x.suj;
      if (x.gana.length || x.pierde.length) { e.oblCambio = { gana: x.gana, pierde: x.pierde, f: M.iso(M.TODAY) }; M.log(e, 'Recalculo por par\u00e1metros (' + reab.fuente + '): ' + (x.gana.length ? 'gana ' + x.gana.join(', ') : '') + (x.pierde.length ? ' pierde ' + x.pierde.join(', ') : '') + '. Confirmar el alcance'); res.cambios++; }
      if (x.porAplicar.length) { M.log(e, 'El AG ' + ag + ' tiene otras opciones y este encargo conserva las suyas hasta que el gerente o el socio las aplique. ' + x.porAplicar.join('; ')); M.F.nvAvisos = (M.F.nvAvisos || []).concat([{ u: e.gerenteId || 'u-ger', enc: e.id, txt: e.codigo + ': opciones del a\u00f1o por aplicar' }]); res.porAplicar++; }
      if (mv) {
        var dh = L2.habilesEntre(M.parseIso(x.v0), M.parseIso(x.v1));
        e.vence = M.parseIso(x.v1); e.venceCbc = M.parseIso(x.vc1); e.diasRestantes = (e.diasRestantes || 0) + (x.v1 > x.v0 ? dh : -L2.habilesEntre(M.parseIso(x.v1), M.parseIso(x.v0)));
        M.PROGS.forEach(function (q) { if (q.encId === e.id && q.estado !== 'Cumplida' && q.estado !== 'Cancelada') { q.vence = q.obl === 'CBC' ? x.vc1 : x.v1; } });
        M.TAREAS.forEach(function (t) { if (t.encId === e.id && !t.hecho) { t.vence = t.obl === 'CBC' ? x.vc1 : x.v1; } });
        M.log(e, 'Vencimiento movido de ' + M.fd(M.parseIso(x.v0)) + ' a ' + M.fd(M.parseIso(x.v1)) + ' (' + reab.fuente + '). Programaciones y tareas reprogramadas, no duplicadas. Aviso a ' + M.user(e.gerenteId || 'u-ger').nombre);
        M.F.nvAvisos = (M.F.nvAvisos || []).concat([{ u: e.gerenteId || 'u-ger', enc: e.id }]); res.movidos++;
      }
      e.sem = L2.semaforo(e);
    });
    M.F.nvParRes = res;
  };

  /* NV-E03: el cliente deja de estar obligado (EEFF corregidos) */
  M.novContextoHtml = function (e) {
    if (M.ME.cara !== 'firma' || e.presentado || e.lateral) { return ''; }
    var x = '<div class="sec" id="nv-ctx"><div class="sec-h">' + I('settings') + '<h5>Cambios de contexto</h5></div><div style="display:flex;gap:6px;flex-wrap:wrap">';
    x += '<button class="btn btn-sm" data-act="novVt" id="nv-vt">Vinculado no informado</button><button class="btn btn-sm" data-act="novRz" id="nv-rz">Cambio de raz\u00f3n social</button></div>';
    var ec = e.eeffCorr;
    if (ec && ec.estado === 'Por revisar') { x += '<div class="note blue" style="margin-top:8px" id="nv-eeffc-rev"><div>' + h(M.user(ec.por).nombre) + ' carg\u00f3 EEFF corregidos el ' + M.fd(M.parseIso(ec.f)) + ' (' + ec.ri + ' \u00b7 ' + h(ec.archivo) + '). Patrimonio bruto: <b>' + M.money(ec.patrimonio) + '</b> (antes ' + M.money(e.patrimonio || 0) + '). Ingresos brutos: <b>' + M.money(ec.ingresos) + '</b> (antes ' + M.money(e.ingresos || 0) + '). Motivo: ' + h(ec.motivo) + '. <button class="btn btn-sm btn-primary" data-act="novEeffcOk" id="nv-eeffc-ok">Aceptar y recalcular</button></div></div>'; }
    else { x += '<div class="muted" style="font-size:11.5px;margin-top:6px" id="nv-eeffc-nota">Los estados financieros corregidos los carga el cliente desde su portal' + (ec ? '; los \u00faltimos (' + ec.ri + ') ya se aceptaron' : '') + '.</div>'; }
    var pend = Object.keys(e.noAplica || {}).filter(function (k) { return e.noAplica[k].auto && !e.noAplica[k].ok; });
    if (pend.length) { x += '<div class="note amber" style="margin-top:8px" id="nv-dec">Ya no aplican: ' + pend.map(function (k) { return M.OBL_CORTO[k]; }).join(', ') + '. El trabajo hecho se conserva. Decide el socio: <button class="btn btn-sm" data-act="novReducir" id="nv-reducir">Reducir el alcance</button> o cerrar el encargo.</div>'; }
    return x + '</div>';
  };
  ACT.novEeffcUp = function () {
    var e = M.F.e; if (M.ME.cara !== 'cliente') { M.toast('Los EEFF corregidos los carga el cliente desde su portal'); return false; }
    M.modal('<div class="modal-head"><div><h3>Cargar EEFF corregidos</h3><p>Use esta opci\u00f3n si los estados financieros que ya entreg\u00f3 cambiaron. La firma los revisa y recalcula sus obligaciones.</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="fld"><label>Archivo (PDF firmado) <span class="req">*</span></label><select class="in" id="nv-eeffc-file"><option value="">Elija el archivo de su equipo (simulado)</option><option value="eeff-' + e.ag + '-corregidos-firmados.pdf">eeff-' + e.ag + '-corregidos-firmados.pdf</option></select></div><div class="fx"><div class="fld w6"><label>Patrimonio bruto ($) <span class="req">*</span></label><input class="in" id="nv-pat" inputmode="numeric" placeholder="Como aparece en los EEFF corregidos"></div><div class="fld w6"><label>Ingresos brutos ($) <span class="req">*</span></label><input class="in" id="nv-ingr" inputmode="numeric" placeholder="Como aparece en los EEFF corregidos"></div></div><div class="fld"><label>Motivo de la correcci\u00f3n <span class="req">*</span></label><textarea class="in" id="nv-motivo" rows="2"></textarea></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="novEeffcEnv" id="nv-eeffc-env">' + I('upload') + 'Enviar a la firma</button></div>', 'md');
    return true;
  };
  ACT.novEeffcEnv = function () {
    var e = M.F.e, arch = M.$('#nv-eeffc-file').value, pat = +String(M.$('#nv-pat').value).replace(/\D/g, ''), ing = +String(M.$('#nv-ingr').value).replace(/\D/g, ''), m = (M.$('#nv-motivo').value || '').trim();
    var falta = !arch ? 'Adjunte el archivo de los EEFF corregidos: las cifras solas no valen' : !(pat > 0) || !(ing > 0) ? 'Escriba el patrimonio y los ingresos como aparecen en los EEFF corregidos' : !m ? 'Escriba el motivo de la correcci\u00f3n' : '';
    if (falta) { M.toast(falta); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    var ri = nuevoRi(e);
    e.expediente.push({ ri: ri, nombre: arch, tam: '2,4 MB', v: 1, por: M.ME.id, f: M.iso(M.TODAY), sha: M.sha(e.id + arch + pat + ing), mal: 'OK', alertas: [], estado: 'Disponible' });
    e.eeffCorr = { estado: 'Por revisar', patrimonio: pat, ingresos: ing, ri: ri, archivo: arch, motivo: m, por: M.ME.id, f: M.iso(M.TODAY) };
    M.log(e, 'EEFF corregidos cargados por ' + M.ME.nombre + ' (' + ri + ' ' + arch + '): patrimonio bruto ' + M.money(pat) + ', ingresos brutos ' + M.money(ing) + '. Motivo: ' + m + '. Quedan en revisi\u00f3n de la firma');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('EEFF corregidos enviados: la firma los revisa y le avisa'); return true;
  };
  ACT.novEeffcOk = function () {
    var e = M.F.e, ec = e.eeffCorr;
    if (!ec || ec.estado !== 'Por revisar') { M.toast('No hay EEFF corregidos del cliente por revisar'); return false; }
    var pat = ec.patrimonio, ing = ec.ingresos;
    e.eeffHist = (e.eeffHist || []).concat([{ patrimonio: e.patrimonio, ingresos: e.ingresos, f: M.iso(M.TODAY), u: M.ME.id }]);
    e.patrimonio = pat; e.ingresos = ing; var s = L2.sujecion(e), b = oblsDe(s), sale = [];
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) { if (e.alcance[k] && !b[k] && ['Presentada', 'Notificada', 'No aplica'].indexOf(e.oblEstado[k].estado) < 0) { sale.push(k); e.noAplica = e.noAplica || {}; e.noAplica[k] = { ok: false, auto: true, soporte: 'EEFF corregidos ' + ec.ri + ' (' + ec.archivo + ')', motivo: 'Con los EEFF corregidos ya no supera el umbral (RN-PT-108)', u: M.ME.id, f: M.iso(M.TODAY) }; } });
    e.suj = s;
    ec.estado = 'Aceptado'; ec.acepto = M.ME.id;
    M.log(e, 'EEFF corregidos (' + ec.ri + ') aceptados por ' + M.ME.nombre + ': ' + (sale.length ? sale.map(function (k) { return M.OBL_CORTO[k]; }).join(', ') + ' pasan a No aplica (pendiente del socio)' : 'las obligaciones no cambian') + (b.DI && s.obligaciones.DI.motivo.indexOf('no cooperante') >= 0 ? '. La DI sigue: hay operaciones con jurisdicci\u00f3n no cooperante' : ''));
    M.F.nvSale = sale; M.persist(); M.closeModal(); M.refreshFicha();
  };
  ACT.novReducir = function () {
    var e = M.F.e; if (!socioDp(e, 'reduce el alcance')) { return; }
    var ks = Object.keys(e.noAplica || {}).filter(function (k) { return e.noAplica[k].auto && !e.noAplica[k].ok; });
    ks.forEach(function (k) { ACT.novNaApr({ getAttribute: function () { return k; } }); });
    M.log(e, 'El socio redujo el alcance: ' + ks.map(function (k) { return M.OBL_CORTO[k]; }).join(', ') + ' en No aplica con soporte; el trabajo hecho se conserva');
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
    e.operaciones.push({ id: 'op-tarde-' + e.id, tipo: '42', vinculadoId: vid, monto: Math.round(pr * 0.08), principal: pr, saldo: pr, tasa: 8, ded: 'SI', metodo: 'PC', tardia: true });
    var jnc = L2.isJnc(pais, e.ag), a = e.alcance, s = L2.sujecion(e), b = oblsDe(s), nuevas = [];
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      if (b[k] && !a[k]) {
        a[k] = true; e.oblEstado[k] = { estado: 'Pendiente', acuse: '' }; nuevas.push(k);
        var tpl = M.PROGS.filter(function (q) { return q.obl === k; })[0] || {}, vence = M.venceObl(e, k);
        M.PROGS.push({ id: 'pg-' + e.id + '-' + k, encId: e.id, obl: k, flujo: M.FLUJO_POR_OBL[k], diasAntes: tpl.diasAntes || 60, vence: M.iso(vence), activa: true, responsableId: k === 'DI' || k === 'CBC' ? 'u-ger' : 'u-doc', tablero: 'Precios de Transferencia', estado: 'Programada', nueva: 'Vinculado tard\u00edo' });
      }
    });
    e.suj = s; e.matrizEstado = 'Desactualizado'; e.rangoEstado = 'Desactualizado';
    var nd = M.marcarDesact(e, 'rango', 'Vinculado tard\u00edo ' + nom);
    if (e.arrPor) { e.arrHist = (e.arrHist || []).concat([{ aprobo: e.arrPor, revirtio: M.ME.id, f: M.iso(M.TODAY), motivo: 'Vinculado tard\u00edo ' + nom, etapa: e.etapa, fAprobo: e.arrF || '', req: true }]); e.arrPor = null; e.arrReq = true; }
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
  var pubOrig = ACT.fPublicarOk;
  ACT.fPublicarOk = function (el) { var r = pubOrig(el); var e = M.F.e; if (r && e && e.doc && e.doc.pub) { (e.doc.hist || []).forEach(function (v) { if (!v.reemplazada) { v.reemplazada = M.iso(M.TODAY); v.estado = 'Reemplazada'; } }); e.doc.pub.cliente = M.cliente(e.clienteId).nombre; e.doc.pub.cont = cont(e); if (e.doc.v2) { e.doc.pub.corrige = { motivo: e.doc.v2.motivo, qa: e.doc.v2.qa }; e.doc.v2 = null; } } return r; };
  var ent2 = M.entregablesHtml;
  M.entregablesHtml = function (e) {
    var s = ent2(e), p = e.doc && e.doc.pub;
    if (!p) { return s; }
    return enEntregables(s, '<div class="muted" style="font-size:11.5px" id="nv-pub-cli">Versi\u00f3n ' + p.v + ' emitida a nombre de ' + h(p.cliente || M.cliente(e.clienteId).nombre) + '</div>');
  };
  /* ================= Grupos F (DIAN y terceros) y G (fallas del sistema) ================= */
  M.novLabFgHtml = function (e) {
    if (M.ME.cara !== 'firma' || e.presentado || e.lateral) { return ''; }
    return '<div class="sec" id="nv-labfg"><div class="sec-h">' + I('alert') + '<h5>Herramienta de la maqueta: falla del proveedor de IA</h5></div><div style="display:flex;gap:6px;flex-wrap:wrap"><button class="btn btn-sm" data-act="novIaFallo" id="nv-ia-fallo">La IA no responde (pr\u00f3ximo intento)</button><button class="btn btn-sm" data-act="novIaCifra" id="nv-ia-cifra">La IA devuelve una cifra que no estaba (pr\u00f3ximo borrador)</button></div><div class="muted" style="font-size:11.5px;margin-top:6px">No es parte del producto: solo provoca la falla para poder verla.</div></div>';
  };

  /* NV-F01: la DIAN rechaza el XML 1125. El XML lo envia el cliente y la respuesta la carga el cliente;
     la firma corrige la celda, genera de nuevo el paquete y publica una version nueva. */
  function dianPend(e) { return (e.operaciones || []).filter(function (o) { return o.dianErr; }); }
  function ultRech(e) { var it = ((e.xml || {}).intentos || []).filter(function (i) { return i.resp === 'RECHAZADO'; }); return it[it.length - 1]; }
  M.novDianHtml = function (e) {
    var it = (e.xml && e.xml.intentos) || [], pub = e.doc && e.doc.pub, cl = M.ME.cara === 'cliente';
    if (!e.alcance || !e.alcance.DI || e.corrigeDe || e.atiendeReq || (!pub && !it.length)) { return ''; }
    var puede = cl && pub && !e.lateral && ['Presentada', 'Corregida'].indexOf((e.oblEstado.DI || {}).estado) < 0;
    var x = '<div class="sec" id="nv-dian" style="margin-top:12px"><div class="sec-h">' + I('file') + '<h5>XML 1125: respuestas de la DIAN</h5><span class="sp"></span>' + (puede ? '<button class="btn btn-sm" data-act="novDianUp" id="nv-dian-up">' + I('upload') + 'Cargar la respuesta de la DIAN</button>' : '') + '</div>';
    x += '<div class="muted" style="font-size:11.5px;margin-bottom:6px">' + (cl ? 'Usted env\u00eda el XML 1125 por el portal de la DIAN. Cargue aqu\u00ed la respuesta que recibi\u00f3, sea de aceptaci\u00f3n o de rechazo: si es un rechazo, la firma corrige y le publica un XML nuevo.' : 'El XML lo env\u00eda el cliente y aqu\u00ed llega la respuesta que \u00e9l carga. La firma no env\u00eda el XML ni registra respuestas.') + '</div>';
    x += it.length ? '<div id="nv-xml-int">' + it.map(function (i) { return '<div class="obl-row"><span class="pill ' + (i.resp === 'EXITOSO' ? 't-green' : 't-rose') + '">' + i.resp + '</span><span>Intento ' + i.n + ' \u00b7 ' + h(i.nombre) + '</span><span class="sp"></span><span class="muted" style="font-size:11px">' + (i.errores ? i.errores.length + ' error(es) \u00b7 ' : '') + 'carg\u00f3 ' + h(M.user(i.por).nombre) + ' el ' + M.fd(M.parseIso(i.f)) + '</span></div>'; }).join('') + '</div>' : '<div class="muted" id="nv-xml-int" style="font-size:12px">A\u00fan no hay respuestas cargadas.</div>';
    return x + '</div>';
  };
  ACT.novDianUp = function () {
    var e = M.F.e, p = e.doc && e.doc.pub;
    if (M.ME.cara !== 'cliente') { M.toast('La respuesta de la DIAN la carga el cliente, que es quien env\u00eda el XML'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (!p) { M.toast('A\u00fan no hay un XML publicado para enviar'); return false; }
    M.modal('<div class="modal-head"><div><h3>Cargar la respuesta de la DIAN al XML 1125</h3><p>Sobre el XML de la versi\u00f3n ' + p.v + ', publicada el ' + M.fd(M.parseIso(p.f)) + '.</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="fld"><label>Archivo de respuesta <span class="req">*</span></label><select class="in" id="nv-dian-file"><option value="">Elija el archivo de su equipo (simulado)</option><option value="RECH">respuesta-dian-1125-rechazado.txt</option><option value="OK">respuesta-dian-1125-exitoso.txt</option></select><span class="help">El sistema lee del archivo si la DIAN acept\u00f3 o rechaz\u00f3 y, si rechaz\u00f3, los errores por casilla</span></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="novDianEnv" id="nv-dian-env">' + I('upload') + 'Cargar respuesta</button></div>', 'md');
    return true;
  };
  ACT.novDianEnv = function () {
    var e = M.F.e, r = M.$('#nv-dian-file').value, p = e.doc && e.doc.pub;
    if (M.ME.cara !== 'cliente' || !p) { return false; }
    if (!r) { M.toast('Elija el archivo de respuesta de la DIAN'); return false; }
    e.xml = e.xml || { intentos: [] };
    var n = e.xml.intentos.length + 1, nom = 'Dmuisca_1125_' + e.codigo + '_v' + p.v + '.xml', ops = e.operaciones || [], ur = ultRech(e);
    if (ur && ur.v === p.v) { M.F.nvBloq = (M.F.nvBloq || 0) + 1; M.log(e, 'Intento bloqueado de ' + M.ME.nombre + ': cargar otra respuesta sobre el XML de la versi\u00f3n ' + p.v + ', que ya fue rechazado'); M.persist(); M.toast('El XML de la versi\u00f3n ' + p.v + ' ya fue rechazado: no lo reenv\u00ede. Espere la versi\u00f3n corregida que publicar\u00e1 la firma'); return false; }
    if (r === 'RECH') {
      var TX = ['El monto no coincide con el total declarado para ese tipo de operaci\u00f3n', 'El monto debe ir en pesos, sin decimales ni separadores'];
      var errs = ops.slice(0, 2).map(function (o, i) { o.dianErr = { casilla: 'Casilla 42 (monto de la operaci\u00f3n), registro ' + (i + 1), txt: TX[i], era: o.monto }; return { casilla: o.dianErr.casilla, celda: 'D' + (i + 2), txt: TX[i] }; });
      e.xml.intentos.push({ n: n, nombre: nom, resp: 'RECHAZADO', errores: errs, f: M.iso(M.TODAY), v: p.v, por: M.ME.id }); e.dianRech = true; e.sem = M.L.semaforo(e);
      M.log(e, 'Respuesta DIAN RECHAZADO del XML 1125 (intento ' + n + ', versi\u00f3n ' + p.v + '), cargada por ' + M.ME.nombre + ': ' + errs.length + ' error(es). La DI no cambia de estado; aviso al gerente y al documentador');
      M.persist(); M.closeModal(); M.refreshFicha();
      M.modal('<div class="modal-head"><h3>La DIAN rechaz\u00f3 el XML 1125 (intento ' + n + ')</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body" id="nv-dian-res">' + errs.map(function (x) { return '<div class="obl-row"><span class="pill t-rose">' + h(x.casilla) + '</span><span>' + h(x.txt) + '</span></div>'; }).join('') + '<div class="note blue" style="margin-top:8px"><div>La firma ya recibi\u00f3 este aviso. No vuelva a enviar este XML: cuando la firma publique la versi\u00f3n corregida, env\u00ede el XML nuevo y cargue aqu\u00ed su respuesta.</div></div></div>', 'md');
      return true;
    }
    e.xml.intentos.push({ n: n, nombre: nom, resp: 'EXITOSO', f: M.iso(M.TODAY), v: p.v, por: M.ME.id }); e.dianRech = false; e.sem = M.L.semaforo(e);
    M.log(e, 'Respuesta DIAN EXITOSO del XML 1125 (intento ' + n + ', versi\u00f3n ' + p.v + '), cargada por ' + M.ME.nombre + '. La DI sigue Pendiente hasta que el cliente cargue el acuse del Formulario 120');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast('Respuesta EXITOSO cargada. Falta presentar el Formulario 120 y cargar su acuse'); return true;
  };
  /* La correccion es de verdad: la celda rechazada sigue como error A hasta que alguien cambie el dato */
  var opOrig = M.ON.op;
  M.ON.op = function (el) {
    var e = M.F.e, tr = el.closest('tr'), f = el.getAttribute('data-f'), o = (e.operaciones || []).filter(function (x) { return x.id === tr.getAttribute('data-oid'); })[0], antes = o && o.monto;
    var r = opOrig(el);
    if (o && o.dianErr && f === 'monto' && o.monto !== antes) { M.log(e, 'Celda D' + (e.operaciones.indexOf(o) + 2) + ' corregida tras el rechazo de la DIAN por ' + M.ME.nombre + ': de ' + M.money(antes) + ' a ' + M.money(o.monto)); delete o.dianErr; M.persist(); M.refreshFicha(); }
    return r;
  };
  function dianAviso() {
    var e = M.F.e, b = M.$('#f-body'); if (!e || !b || M.ME.cara !== 'firma' || M.F.tab !== 'matriz' || !e.dianRech || M.$('#nv-dian-al')) { return; }
    var ur = ultRech(e), pend = dianPend(e);
    b.insertAdjacentHTML('afterbegin', '<div class="note ' + (pend.length ? 'red' : 'amber') + '" id="nv-dian-al" style="margin-bottom:12px">' + I('alert') + '<div><b>La DIAN rechaz\u00f3 el XML 1125</b> (intento ' + ur.n + ', versi\u00f3n ' + ur.v + '; respuesta cargada por ' + h(M.user(ur.por).nombre) + '). ' + (pend.length ? 'Celdas por corregir: ' + pend.map(function (o) { return '<b>D' + (e.operaciones.indexOf(o) + 2) + '</b> (' + h(o.dianErr.txt) + ')'; }).join('; ') + '. Mientras no se corrijan, el paquete 1125 no se genera.' : 'Las celdas rechazadas ya se corrigieron: genere de nuevo el paquete 1125 y siga con la versi\u00f3n nueva (calidad, C-EMI y publicaci\u00f3n).') + '</div></div>');
  }
  var rfD = M.refreshFicha; M.refreshFicha = function () { rfD(); dianAviso(); };
  var ftD = ACT.fTab; ACT.fTab = function (el) { var r = ftD(el); dianAviso(); return r; };
  var rbD = M.renderFichaBody; if (rbD) { M.renderFichaBody = function () { rbD(); dianAviso(); }; }
  var oeD = M.openEnc; M.openEnc = function () { var r = oeD.apply(this, arguments); dianAviso(); return r; };
  var fpD = ACT.fPaquete; ACT.fPaquete = function (el) { var r = fpD(el); dianAviso(); return r; };
  var semOrig = M.L.semaforo;
  M.L.semaforo = function (e) {
    var s = semOrig(e);
    if (e.dianRech && e.vence && !e.presentado) { var dh = M.L.habilesEntre(M.TODAY, e.vence); if (dh <= 5) { return { c: 'rojo', txt: 'XML 1125 rechazado y vence en ' + dh + ' d\u00eda(s) h\u00e1bil(es)' }; } }
    return s;
  };

  /* NV-F02: RUT e IFE del representante: el proceso diario crea la tarea del gerente desde el hito (flujo.js, RN-PT-23) */
  M.novIfeFecha = function (e) { var d = new Date(e.vence.getTime()), k = 0, n = M.opcion(e.ag, 'DiasRutIfe'); while (k < n) { d = M.addDays(d, -1); if (M.L.esHabil(d)) { k++; } } return d; };
  function ifeRevisar() { M.F.rutHechos = M.rutRevisar(); }

  /* NV-G01: el proceso diario no corrio unos dias: cada disparo vencido sale una vez, marcado tardio; si el encargo ya paso
     la primera etapa queda Por revisar y el gerente lo omite con motivo o lo dispara (ventana Programacion) */
  var avOrig = M.avanzarDias;
  M.avanzarDias = function (n) {
    var antes = M.TODAY, hasta = M.addDays(M.TODAY, n), omit = [];
    M.PROGS.forEach(function (p) {
      var e = M.enc(p.encId); if (!p.activa || p.estado !== 'Programada' || p.tareaId || e.borrador || !M.kitOk() || !M.encEnCurso(e)) { return; }
      var d = M.disparoDe(p); if (!(d < antes && d <= hasta)) { return; }
      if (M.COLUMNAS.indexOf(e.etapa) > M.FLUJOS[p.flujo].pasos[0].col) { p.estado = 'Por revisar'; p.nvTarde = M.iso(d); omit.push(p); M.log(e, p.flujo + ' debi\u00f3 salir el ' + M.fd(d) + ', pero el encargo ya pas\u00f3 la primera etapa: el gerente decide si lo omite o lo dispara'); }
    });
    var disp = avOrig(n);
    disp.forEach(function (p) { var d = M.disparoDe(p); if (d < antes) { M.marcarTardio(p, d); } });
    ifeRevisar();
    M.F.nvOmit = omit.map(function (p) { return p.id; });
    M.persist(); return disp;
  };

  /* NV-G02: un flujo se dispara dos veces: llave de idempotencia encargo + obligacion + programacion */
  M.novLlave = function (p) { return p.encId + '|' + p.obl + '|' + p.id; };
  var dispOrig = M.disparar;
  M.disparar = function (p, silent) {
    var k = M.novLlave(p), ex = M.TAREAS.filter(function (t) { return t.idem === k && !t.cancelada; })[0];
    if (ex && !p.tareaId) { p.tareaId = ex.id; p.estado = 'Disparada'; M.F.nvIdem = (M.F.nvIdem || 0) + 1; M.log(M.enc(p.encId), 'Reintento de ' + p.flujo + ' con la misma llave (' + k + '): no se cre\u00f3 otra tarea; sigue ' + ex.codigo); M.persist(); return ex; }
    var t = dispOrig(p, silent); if (t && !t.idem) { t.idem = k; } return t;
  };

  /* NV-G03: archivar la tarea que creo el flujo: solo con el flujo terminado o cancelado (flujo.js); nunca se borra */
  ACT.novArchRest = function (el) { var t = M.tarea(el.getAttribute('data-tid')); t.archHist = (t.archHist || []).concat([t.archivada]); t.archivada = null; M.log(M.enc(t.encId), 'Tarea ' + t.codigo + ' restaurada por ' + M.ME.nombre + ' con su historial'); M.persist(); M.refreshAll(); if (M.F.e) { M.refreshFicha(); } };

  /* Lateral de la ficha: tarea del cliente (F02), acuse en archivo (F03), tareas archivadas (G03) */
  var eqOrig = M.novEquipoHtml;
  M.novEquipoHtml = function (e) {
    var x = eqOrig(e), ar = M.TAREAS.filter(function (t) { return t.encId === e.id && t.archivada; });
    if (ar.length && M.ME.cara === 'firma') { x += '<div class="note amber" id="nv-arch-alert" style="margin-top:6px">Tarea del flujo archivada: ' + ar.map(function (t) { return t.codigo + ' <button class="btn btn-sm" data-act="novArchRest" data-tid="' + t.id + '" id="nv-arch-rest-' + t.id + '">Restaurar</button>'; }).join(' ') + '</div>'; }

    return x;
  };

  /* NV-F03: un acuse que no corresponde (NIT, ano o formulario distinto) */
  /* (el acuse que no corresponde se rechaza en el mismo dialogo de carga: doc.js, acuseOk) */

  /* NV-F04: requerimiento de la DIAN despues de presentado */
  ACT.novReq = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), hoy = M.iso(M.TODAY);
    if (M.ME.rol !== 'T-GER' && M.ME.rol !== 'T-SOC') { M.toast('Solo el gerente o el socio registran un requerimiento. Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt)); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    M.F.nvK = k;
    dpModal('Requerimiento de la DIAN \u00b7 ' + h(M.OBL_TXT[k]), '<div class="fld"><label for="dp-notificado">\u00bfCu\u00e1ndo lo notific\u00f3 la DIAN? <span class="req">*</span></label><input class="in" type="date" id="dp-notificado" data-on="change:dpNotif" value="' + hoy + '"></div>' +
      '<div class="fld"><label for="dp-motivo">N\u00famero o asunto <span class="req">*</span></label><input class="in" id="dp-motivo"></div>' +
      '<div class="muted" id="dp-hasta" style="font-size:12.5px">' + hastaTxt(e, hoy) + '</div>' +
      '<div class="src-box" style="margin-top:8px">Se abre un encargo para preparar la respuesta. Mientras tanto el original queda congelado: sin versiones nuevas, sin acuses y sin correcci\u00f3n voluntaria.</div>', 'Registrar', 'novReqOk', k);
    return true;
  };
  function plazoReq(e, iso) { var f = M.parseIso(iso); return new Date(f.getFullYear(), f.getMonth() + M.opcion(e.ag, 'MesesRequerimiento'), f.getDate()); }
  function hastaTxt(e, iso) { return iso ? 'Se responde a m\u00e1s tardar el ' + M.fd(plazoReq(e, iso)) + '.' : ''; }
  M.ON.dpNotif = function (el) { var x = M.$('#dp-hasta'); if (x) { x.textContent = hastaTxt(M.F.e, el.value); } };
  ACT.novReqOk = function () {
    var e = M.F.e, k = M.F.nvK, fi = (M.$('#dp-notificado') || {}).value || '', q = ((M.$('#dp-motivo') || {}).value || '').trim();
    if (M.ME.rol !== 'T-GER' && M.ME.rol !== 'T-SOC') { return errEn('dp-error', 'Solo el gerente o el socio registran un requerimiento. Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt)); }
    if (k !== 'DI' && k !== 'IL') { return errEn('dp-error', 'Solo se abre sobre la declaraci\u00f3n informativa o el informe local'); }
    if (e.atiendeReq) { return errEn('dp-error', 'Este encargo atiende un requerimiento: \u00e1bralo desde el encargo original'); }
    if (!conAcuse(e, k)) { return errEn('dp-error', M.OBL_TXT[k] + ': a\u00fan no tiene acuse. Sin presentar no hay nada que corregir ni responder'); }
    if (!fi) { return errEn('dp-error', 'Escriba la fecha en que la DIAN notific\u00f3 el requerimiento'); }
    if (fi > M.iso(M.TODAY)) { return errEn('dp-error', 'La fecha de notificaci\u00f3n no puede ser futura'); }
    if (!q) { return errEn('dp-error', 'Escriba el n\u00famero o el asunto del requerimiento'); }
    if (e.reqDian) { return errEn('dp-error', 'Ya hay un requerimiento abierto sobre ' + M.OBL_CORTO[e.reqDian.obl] + ': ' + ((M.enc(e.reqDian.atencion) || {}).codigo || '')); }
    var f = M.parseIso(fi), plazo = plazoReq(e, fi), meses = M.opcion(e.ag, 'MesesRequerimiento'), nR = consecutivo(e, 'R');
    var n = {}; for (var x in e) { n[x] = e[x]; }
    ['vinculados', 'operaciones', 'forms', 'comparables', 'hallazgos'].forEach(function (y) { n[y] = JSON.parse(JSON.stringify(e[y] || [])); });
    n.id = raiz(e.id, /-[cr]\d+$/) + '-r' + nR; n.codigo = raiz(e.codigo, /-[CR]\d+$/) + '-R' + nR; n.etapa = 'An\u00e1lisis'; n.presentado = false; n.lateral = null; n.doc = null; n.aprobadoPor = null; n.reqDian = null; n.correcciones = []; n.corrigeDe = null; n.correccion = null; n.noAplica = null; n.cierre = null; n.archivo = null; n.congelado = false;
    n.atiendeReq = { de: e.id, obl: k, f: M.iso(f), plazo: M.iso(plazo), asunto: q }; n.vence = plazo; n.diasRestantes = 20;
    n.alcance = { DI: k === 'DI', IL: k === 'IL', IM: false, CBC: false }; n.manual = n.alcance;
    n.oblEstado = {}; ['DI', 'IL', 'IM', 'CBC'].forEach(function (y) { n.oblEstado[y] = { estado: y === k ? 'Pendiente' : 'No aplica', acuse: '' }; });
    var texto = 'Requerimiento de la DIAN sobre ' + M.OBL_TXT[k] + ' de ' + e.codigo + ': ' + q + '. Notificado el ' + M.fd(f) + '; se responde a m\u00e1s tardar el ' + M.fd(plazo) + ' (' + meses + ' mes(es))';
    n.bitacora = [{ f: M.iso(M.TODAY), u: M.ME.id, t: texto + '. Conserva la aprobaci\u00f3n de ' + e.codigo + ': son los mismos insumos' }];
    n.sem = M.L.semaforo(n); M.ENCARGOS.push(n);
    var t = tareaDe(n, k, plazo, 'u-ger');
    e.reqDian = { obl: k, f: M.iso(f), plazo: M.iso(plazo), atencion: n.id, asunto: q }; e.congelado = true;
    M.log(e, texto + '. Se trabaja en ' + n.codigo + '; este encargo no cambia');
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast(n.codigo + ' abierto, con plazo al ' + M.fd(plazo) + '. Tarea ' + t.codigo + ' creada'); return true;
  };
  var btn2 = M.novBtns;
  M.novBtns = function (e) {
    var x = btn2(e), v2 = M.novV2(e);
    if (M.ME.cara !== 'firma') { return x; }
    if (v2) {
      var est = !v2.cambios.length ? 'sin ninguna correcci\u00f3n todav\u00eda' : v2.qaOk ? 'corregida y revisada por calidad' : v2.v.qa ? 'cambi\u00f3 despu\u00e9s de la revisi\u00f3n de calidad' : 'corregida; falta la revisi\u00f3n de calidad';
      x += '<span class="pill ' + (v2.qaOk ? 't-green' : 't-amber') + '" id="nv-v2-pill">Versi\u00f3n ' + v2.v.n + ': ' + est + '</span>';
      if (M.ME.rol === 'T-QA' && !v2.qaOk) { x += '<button class="btn btn-sm btn-primary" data-act="novVerQa" id="nv-v2-qa">' + I('checks') + 'Revisar la correcci\u00f3n</button>'; }
    }
    if (e.corrigeDe && e.correccion.obl === 'DI' && e.oblEstado.DI.estado !== 'Presentada') {
      var sc = M.novCorrSancion(e);
      x += '<span class="pill ' + (sc ? 't-rose' : 't-amber') + '" id="nv-corr-sanc"' + (sc ? ' title="' + h(sc.pasos.join(' ')) + '"' : '') + '>' + (sc ? 'Sanci\u00f3n por lo omitido (' + M.money(sc.omitido) + '): ' + M.money(sc.valor) + (sc.red ? ', ya con la reducci\u00f3n del ' + M.parNum(M.opcion(e.ag, 'ReduccionSancion')) + ' % (260-11 B6)' : '') + ' [Verificar con asesor]' : 'Correcci\u00f3n de la DI: agregue en la matriz la operaci\u00f3n omitida') + '</span>';
    }
    if (e.dianRech) { var pd = dianPend(e).length; x += '<span class="pill t-red" id="nv-dian-pill">XML 1125 rechazado por la DIAN: ' + (pd ? pd + ' celda(s) por corregir' : 'falta publicar el XML corregido') + '</span>'; }
    return x;
  };
  var ent3 = M.entregablesHtml;
  M.entregablesHtml = function (e) { return ent3(e) + M.novDianHtml(e); };
  var subOrig = M.subir;
  M.subir = function (e, fk, k) {
    if (e && e.congelado) { M.F.nvBloq = (M.F.nvBloq || 0) + 1; M.log(e, 'Intento bloqueado de cambiar el expediente congelado por el requerimiento (' + M.ME.nombre + ')'); return { nombre: '', toast: 'Expediente congelado por el requerimiento de la DIAN' }; }
    return subOrig.apply(this, arguments);
  };
  /* NV-G04: la IA no responde o devuelve una cifra que no estaba (AiUsageLog). La falla la atiende js/ia.js (M.iaIntento). */
  ACT.novIaFallo = function () { var e = M.F.e; e.iaFalla = 1; M.persist(); M.toast('El pr\u00f3ximo pedido a la IA fallar\u00e1: el proveedor no responde a tiempo'); };
  ACT.novIaCifra = function () { var e = M.F.e; e.iaCifra = 1; M.persist(); M.toast('El pr\u00f3ximo borrador de IA traer\u00e1 una cifra que no estaba en los datos enviados'); };

  /* NV-G05: una subida grande se corta a la mitad y se reanuda */
  ACT.novUpCorte = function () {
    var e = M.F.e; if (M.ME.cara !== 'cliente') { M.toast('Los estados financieros los sube el cliente desde su portal'); return false; }
    e.subida = { nombre: 'eeff-2025-firmados.pdf', tam: 60, recibido: 30, estado: 'Interrumpida', f: M.iso(M.TODAY) };
    M.log(e, 'Subida de eeff-2025-firmados.pdf (60 MB) interrumpida en el 50 %: no se registra un archivo incompleto'); M.persist(); M.refreshFicha();
  };
  ACT.novUpRean = function () {
    var e = M.F.e, s = e.subida; if (M.ME.cara !== 'cliente' || !s || s.estado !== 'Interrumpida') { return false; }
    s.reanudadaDesde = s.recibido; s.recibido = s.tam;
    var r = subOrig(e, 'MAT', 'eeff'), f = e.forms.MAT; f.datos = f.datos || {}; f.datos.eeff = r.nombre;
    var x = (e.expediente || []).filter(function (q) { return q.nombre === r.nombre; }).slice(-1)[0];
    s.estado = 'Completa'; s.shaOk = !!(x && x.sha && x.sha.length === 64);
    M.log(e, 'Subida reanudada desde ' + s.reanudadaDesde + ' MB y completada; huella verificada: ' + (s.shaOk ? 'coincide' : 'NO coincide')); M.persist(); M.refreshFicha();
  };
})();
