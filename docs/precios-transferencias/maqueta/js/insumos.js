/* insumos.js - Fecha limite de insumos del cliente y pendientes vencidos en el semaforo.
   Nota 13, seccion 9 (y RF-RPT-05): ROJO con holgura negativa, hallazgo A abierto o un pendiente
   obligatorio con mas de 5 dias de atraso; AMARILLO con holgura menor de 5 o algun pendiente vencido.
   El requerimiento no dice de donde sale la fecha de cada pendiente. Decision del usuario (2026-12-22):
   UNA fecha limite de insumos por encargo. El sistema la propone al activar (dias habiles desde la
   activacion, parametro del ano) y el gerente o la socia la pueden cambiar con motivo.
   Propuesta de la maqueta, por validar con la firma: el plazo de 30 dias habiles, los 5 dias habiles
   que recibe un formulario devuelto y que el atraso se cuente en dias calendario.
   El calculo (M.pendCliente, M.limDe, M.semUmbral) vive en data.js; el semaforo, en legal.js. */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON, F = M.F, $ = M.$;
  /* Fijan o cambian la fecha los mismos que activan el encargo: gerente o socia */
  'limCambiar limOk'.split(' ').forEach(function (k) { M.ROL_ACC[k] = M.ROL_ACC.fActivar; M.ROL_PROPIO[k] = 1; });
  /* Solo el gerente o el socio: el intento de otro queda en la bitacora (PtEncargosService del real) */
  function limRol(e) {
    if (M.ME.rol === 'T-GER' || M.ME.rol === 'T-SOC') { return true; }
    M.log(e, 'Intento de cambiar la fecha l\u00edmite de insumos: solo el gerente o el socio pueden (' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt) + ')'); M.persist();
    M.toast('Solo el gerente o el socio cambian la fecha l\u00edmite. El intento qued\u00f3 en la bit\u00e1cora. Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt)); F.limBloq = (F.limBloq || 0) + 1; return false;
  }

  function corto(k) { return M.FORMS[k].titulo.split(' \u00b7 ')[0]; }
  function vencidos(e) { return M.pendCliente(e).filter(function (x) { return x.atraso > 0; }); }
  function maxAtraso(v) { return v.reduce(function (a, x) { return Math.max(a, x.atraso); }, 0); }
  function dias(n) { return n + (n === 1 ? ' d\u00eda' : ' d\u00edas'); }
  function vivo(e) { return !!e && !e.borrador && e.etapa !== 'Presentado'; }

  /* La propuesta (M.limPropuestaDe) vive en data.js: tambien la usa la semilla */
  M.limPropuesta = function (e) { return M.limPropuestaDe(e).f; };
  M.limPropuestaTxt = function (e) {
    var q = M.limPropuestaDe(e), rest = q.U.elab;
    return (q.r === 'plazo' ? 'Propuesta: ' + q.U.plazo + ' d\u00edas h\u00e1biles desde hoy (par\u00e1metro del AG ' + e.ag + ', RF-RPT-05).' :
      q.r === 'flujo' ? 'Propuesta: ' + q.U.plazo + ' d\u00edas h\u00e1biles desde el ' + M.fd(q.base) + ', el d\u00eda en que el primer flujo le pide los formularios al cliente (par\u00e1metro del AG ' + e.ag + ', RF-RPT-05).' :
        q.r === 'tope' ? 'Propuesta: el \u00faltimo d\u00eda h\u00e1bil que deja los ' + rest + ' d\u00edas calendario que la firma se reserva para elaborar antes del vencimiento legal (par\u00e1metro del AG ' + e.ag + '); los ' + q.U.plazo + ' d\u00edas h\u00e1biles del par\u00e1metro se pasaban.' :
          'Propuesta: ' + q.U.corr + ' d\u00edas h\u00e1biles desde ' + (+q.base === +M.TODAY ? 'hoy' : 'el ' + M.fd(q.base)) + '. El encargo ya va tarde frente al vencimiento legal.');
  };
  M.limValida = function (e, iso) {
    if (!iso) { return 'Escriba la fecha l\u00edmite de insumos del cliente'; }
    if (iso < M.iso(M.TODAY)) { return 'La fecha l\u00edmite de insumos no puede ser anterior a hoy (' + M.fd(M.TODAY) + ')'; }
    if (e.vence && e.vence > M.TODAY && iso >= M.iso(e.vence)) { return 'La fecha l\u00edmite de insumos debe ser anterior al vencimiento legal (' + M.fd(e.vence) + ')'; }
    return '';
  };
  /* En la ventana de activar: el aviso al cliente muestra la fecha que se escoja */
  ON.actLim = function (el) { var t = $('#act-lim-txt'); if (t) { t.textContent = el.value ? M.fd(M.parseIso(el.value)) : 'sin fecha'; } };

  /* ---------------- Ficha (firma): panel lateral ---------------- */
  M.limSideHtml = function (e) {
    if (M.ME.cara !== 'firma' || !vivo(e)) { return ''; }
    var lim = M.limDe(e), pend = M.pendCliente(e), v = vencidos(e), mx = maxAtraso(v), U = M.semUmbral(e.ag), d = lim ? M.diffDays(lim, M.TODAY) : null, pl;
    var ie = M.ESTADOS.indexOf(M.encEstado(e));
    if (!lim) { pl = ['t-slate', 'Sin fecha']; }
    else if (ie > 3) { pl = ['t-green', 'Recibidos']; }
    else if (ie === 3) { pl = ['t-blue', 'En revisi\u00f3n']; }
    else if (d === 0) { pl = ['t-amber', 'Vence hoy']; }
    else if (d < 0) { pl = ['t-rose', 'Vencida']; }
    else { pl = ['t-slate', 'Faltan ' + d + ' d\u00eda(s)']; }
    var html = '<h6>Insumos del cliente</h6><div class="obl-row" id="f-lim"><span class="k">L\u00edmite</span><span id="f-lim-f">' + (lim ? M.fd(lim) : 'Sin fecha') + '</span><span class="sp"></span><span class="pill ' + pl[0] + '" id="f-lim-pill"><i class="d"></i>' + pl[1] + '</span></div>';
    var tx = !pend.length ? 'El cliente no tiene formularios en sus manos.' :
      pend.length + (pend.length === 1 ? ' formulario sigue' : ' formularios siguen') + ' en manos del cliente' + (v.length ? '; ' + v.length + (v.length === 1 ? ' vencido: ' : ' vencidos: ') + v.map(function (x) { return corto(x.k) + ' (' + x.atraso + ' d)'; }).join(', ') + '.' : ' (' + pend.map(function (x) { return corto(x.k); }).join(', ') + ').');
    var hs = e.limHist || [], u = hs.length ? hs[hs.length - 1] : null;
    html += '<div class="src-box" id="f-lim-pend">' + h(tx) + ' Sem\u00e1foro: amarillo con alg\u00fan pendiente vencido; rojo con m\u00e1s de ' + dias(U.atraso) + ' de atraso (RF-RPT-05).' +
      (u ? '<div id="f-lim-hist" style="margin-top:4px">Fecha cambiada ' + (hs.length === 1 ? 'una vez' : hs.length + ' veces') + '; la \u00faltima, por ' + h(M.user(u.u).nombre) + ' el ' + M.fd(M.parseIso(u.f)) + ': ' + h(u.m) + '</div>' : '') + '</div>';
    html += '<div style="margin-top:6px"><button class="btn btn-sm btn-ghost" data-act="limCambiar" id="f-lim-btn">' + I('calendar') + 'Cambiar la fecha l\u00edmite</button></div>';
    return html;
  };
  /* Nota de la pesta\u00f1a de formularios (firma) */
  M.limFirmaTxt = function (e) {
    var lim = M.limDe(e); if (!vivo(e) || !lim) { return ''; }
    return ' Fecha l\u00edmite: <b id="fm-lim">' + M.fd(lim) + '</b>.';
  };
  /* Pastilla por formulario: vencido, o plazo propio cuando la firma lo devolvio */
  M.limFormPill = function (e, k) {
    if (!vivo(e)) { return ''; }
    var x = M.pendCliente(e).filter(function (q) { return q.k === k; })[0], gen = M.limDe(e), U = M.semUmbral(e.ag);
    if (!x || !x.limite) { return ''; }
    if (x.atraso > 0) { return '<span class="pill ' + (x.atraso > U.atraso ? 't-rose' : 't-amber') + '" data-flim="' + k + '" title="Fecha l\u00edmite: ' + M.fd(x.limite) + '">Vencido hace ' + dias(x.atraso) + '</span>'; }
    if (gen && +x.limite !== +gen) { return '<span class="pill t-slate" data-flim="' + k + '" title="Formulario devuelto por la firma: ' + U.corr + ' d\u00edas h\u00e1biles para corregir">Plazo: ' + M.fd(x.limite) + '</span>'; }
    return '';
  };

  /* ---------------- Portal del cliente ---------------- */
  M.limCliTxt = function (e) {
    var lim = M.limDe(e); if (!vivo(e) || !lim) { return ''; }
    var pend = M.pendCliente(e), v = vencidos(e), d = M.diffDays(lim, M.TODAY), hs = e.limHist || [], u = hs.length ? hs[hs.length - 1] : null;
    /* Texto del real: la fecha y cuanto falta o hace cuanto vencio; despues, por que la movio la firma */
    return ' <span id="cl-lim-' + e.id + '">Fecha l\u00edmite de su informaci\u00f3n: <b>' + M.fd(lim) + '</b>' +
      (d < 0 ? (pend.length ? '<span style="color:var(--t-rose)">, venci\u00f3 hace ' + (-d) + ' d\u00eda(s)</span>' : '') : d === 0 ? ', es hoy' : d === 1 ? ', es ma\u00f1ana' : ', faltan ' + d + ' d\u00edas') + '.' +
      (u ? ' La firma movi\u00f3 la fecha: ' + h(u.m) + '.' : '') + '</span>';
  };
  M.limCliChip = function (e) {
    var lim = M.limDe(e); if (!vivo(e) || !lim) { return ''; }
    return '<span class="chip" id="cl-lim-chip">' + I('clock') + 'Fecha l\u00edmite de su informaci\u00f3n: ' + M.fd(lim) + '</span>';
  };

  /* ---------------- Cartera: pendientes vencidos del cliente ---------------- */
  M.carteraPendHtml = function (act) {
    var rows = [];
    act.forEach(function (e) { var v = vencidos(e); if (v.length) { rows.push({ e: e, v: v, mx: maxAtraso(v) }); } });
    rows.sort(function (a, b) { return b.mx - a.mx; });
    return '<div class="sec" id="ca-pend" style="margin-top:12px"><div class="sec-h">' + I('clock') + '<h5>Pendientes vencidos del cliente</h5></div>' +
      (rows.length ? rows.map(function (r) {
        var e = r.e, U = M.semUmbral(e.ag);
        return '<div class="obl-row" data-capend="' + e.id + '"><span>' + e.codigo + ' \u00b7 ' + h(M.cliente(e.clienteId).nombre) + ' <span class="src">' + h(r.v.map(function (x) { return x.k + ' (l\u00edmite ' + M.fd(x.limite) + ', ' + x.atraso + ' d)'; }).join(', ')) + '</span></span><span class="sp"></span><button class="btn btn-sm" data-act="openEnc" data-id="' + e.id + '" data-tab="formularios" id="ca-pend-open-' + e.id + '">Abrir</button></div>';
      }).join('') : '<div class="muted" style="font-size:12.5px">Ning\u00fan cliente tiene formularios vencidos.</div>') +
      '<div class="src-box">Cuenta cada formulario que sigue en manos del cliente despu\u00e9s de su fecha l\u00edmite. El devuelto para corregir tiene su propio plazo.</div></div>';
  };

  /* ---------------- Cambiar la fecha limite (gerente o socia, con motivo) ---------------- */
  ACT.limCambiar = function () {
    var e = F.e, lim = M.limDe(e);
    if (!limRol(e)) { return false; }
    if (e.borrador) { M.toast('El encargo a\u00fan no est\u00e1 activo: la fecha l\u00edmite se fija al activarlo'); return false; }
    if (e.etapa === 'Presentado') { M.toast('El encargo est\u00e1 ' + M.encEstado(e).toLowerCase() + ': no quedan insumos por entregar'); return false; }
    M.modal('<div class="modal-head"><div><h3>' + I('calendar') + 'Cambiar la fecha l\u00edmite de insumos</h3><p>' + e.codigo + ' \u00b7 ' + h(M.cliente(e.clienteId).nombre) + '</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div>' +
      '<div class="modal-body"><div class="src-box" id="lim-act">Fecha actual: <b>' + (lim ? M.fd(lim) : 'sin fecha') + '</b> \u00b7 vencimiento legal: ' + M.fd(e.vence) + '</div>' +
      '<div class="fx" style="margin-top:10px"><div class="fld"><label>Nueva fecha l\u00edmite <span class="req">*</span></label><input class="in" type="date" id="lim-nueva" value="' + (e.limInsumos || '') + '" min="' + M.iso(M.TODAY) + '"></div>' +
      '<div class="fld w3"><label>Motivo <span class="req">*</span></label><input class="in" id="lim-motivo" placeholder="Por qu\u00e9 se mueve la fecha"></div></div>' +
      '<div class="muted" style="font-size:11.5px;margin-top:8px">El motivo queda en la bit\u00e1cora y el cliente lo ver\u00e1 en su portal.</div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="limOk" id="lim-ok">' + I('check') + 'Guardar la fecha nueva</button></div>', 'md');
    return true;
  };
  ACT.limOk = function (el) {
    var e = F.e, a = ($('#lim-nueva') || {}).value || '', m = (($('#lim-motivo') || {}).value || '').trim(), err = M.limValida(e, a);
    if (!limRol(e)) { return false; }
    if (!err && a === e.limInsumos) { err = 'La fecha nueva es igual a la actual'; }
    if (!err && !m) { err = 'Escriba el motivo del cambio: queda en la bit\u00e1cora y lo ver\u00e1 el cliente'; }
    if (err) { M.toast(err); F.limBloq = (F.limBloq || 0) + 1; return false; }
    M.closeModal(el.closest('.modal-bg'));
    var de = e.limInsumos; (e.limHist = e.limHist || []).push({ de: de || '', a: a, m: m, u: M.ME.id, f: M.iso(M.TODAY) }); e.limInsumos = a; delete e.limAviso;
    M.log(e, 'Fecha l\u00edmite de insumos cambiada: del ' + (de ? M.fd(M.parseIso(de)) : 'sin fecha') + ' al ' + M.fd(M.parseIso(a)) + '. Motivo: ' + m + '. Aviso al cliente con la fecha nueva (correo simulado, sin cifras; RN-PT-96)');
    M.refreshFicha(); M.toast('Fecha l\u00edmite de insumos: ' + M.fd(M.parseIso(a)) + '. El cliente recibe el aviso');
    return true;
  };

  /* ---------------- Worker diario: avisa el dia en que vence la fecha limite ---------------- */
  var avO = M.avanzarDias;
  M.avanzarDias = function (n) {
    var antes = M.TODAY, disp = avO(n), venc = [];
    M.ENCARGOS.forEach(function (e) {
      var lim = M.limDe(e); if (!vivo(e) || !lim || lim >= M.TODAY || e.limAviso === e.limInsumos) { return; }
      var v = vencidos(e); if (!v.length) { return; }
      var d = M.addDays(lim, 1); if (d <= antes) { d = M.TODAY; }
      M.enFecha(d, function () { M.log(e, 'Venci\u00f3 la fecha l\u00edmite de insumos del cliente (' + M.fd(lim) + '): ' + v.length + (v.length === 1 ? ' formulario sigue' : ' formularios siguen') + ' en sus manos (' + v.map(function (x) { return corto(x.k); }).join(', ') + '). Aviso al cliente y al gerente del encargo (correo simulado, sin cifras; RN-PT-96)'); });
      e.limAviso = e.limInsumos; venc.push(e.codigo);
    });
    F.limVenc = venc; if (venc.length) { M.persist(); }
    return disp;
  };
})();
