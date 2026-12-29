/* Precios de Transferencia - maqueta. Bloque de norma (auditoria de cabo a rabo, temas 3.5 a 3.7):
   de donde sale la sujecion (preliminar hasta que el cliente entrega sus datos), aviso cuando el alcance
   del informe local cambia, y programacion del pais por pais segun se presente o solo se notifique. */
(function () {
  'use strict';
  var M = window.M, ACT = M.ACT, L = M.L, I = M.I;
  function esc(v) { return String(v == null ? '' : v).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/"/g, '&quot;'); }
  function pn(v) { return Number(String(v == null ? '' : v).replace(/\./g, '').replace(',', '.')) || 0; }
  function hoy() { return M.iso(M.TODAY); }

  /* ---------------- Reglas que fija la firma por ano ----------------
     Un encargo activado conserva la regla con la que se activo. Si la firma la cambia despues en Parametros,
     la ficha lo avisa y el gerente o la socia la aplican en ese encargo, con motivo y registro en la bitacora. */
  var RTXT = { solo: ['los dos topes (10.000 y 45.000 UVT)', 'solo el tope de 10.000 UVT'], obl: ['los tipos 61 a 63 con jurisdicci\u00f3n no cooperante no obligan a declarar', 'los tipos 61 a 63 con jurisdicci\u00f3n no cooperante obligan a declarar'] };
  function alcTxt(e) { return Object.keys(e.alcance || {}).filter(function (k) { return e.alcance[k]; }).join(', ') || 'ninguna'; }
  M.reglaPend = function (e) {
    if (!e || e.borrador || e.presentado) { return []; }
    var p = L.param(e.ag) || {}, r = e.reglasPt || { solo: false, obl: false }, out = [];
    if (!!p.jncSoloTopeJnc !== !!r.solo) { out.push({ k: 'solo', de: RTXT.solo[r.solo ? 1 : 0], a: RTXT.solo[p.jncSoloTopeJnc ? 1 : 0] }); }
    if (!!p.noReflJncObligan !== !!r.obl) { out.push({ k: 'obl', de: RTXT.obl[r.obl ? 1 : 0], a: RTXT.obl[p.noReflJncObligan ? 1 : 0] }); }
    return out;
  };
  M.reglaPtHtml = function (e) {
    var pd = M.reglaPend(e); if (!pd.length || M.ME.cara === 'cliente') { return ''; }
    return '<div class="note" id="f-regla" style="margin-bottom:8px;font-size:12px">' + I('alert') + '<div><b>La firma cambi\u00f3 una regla del AG ' + e.ag + '.</b> Este encargo conserva la regla con la que se activ\u00f3: ' + pd.map(function (x) { return esc(x.de) + ' (la nueva: ' + esc(x.a) + ')'; }).join('; ') + '.<br><button class="btn btn-sm" style="margin-top:6px" data-act="reglaAplicar" id="f-regla-btn">Aplicar la regla nueva a este encargo</button></div></div>';
  };
  ACT.reglaAplicar = function () {
    var e = M.F.e;
    if (['T-GER', 'T-SOC'].indexOf(M.ME.rol) < 0) { M.log(e, 'Intento bloqueado: ' + M.ME.nombre + ' quiso aplicar la regla nueva del a\u00f1o a este encargo; es del gerente o de la socia'); M.persist(); M.toast('Solo el gerente o la socia aplican la regla nueva a un encargo'); return false; }
    M.promptModal('Aplicar la regla nueva a ' + e.codigo, 'Motivo (queda en la bit\u00e1cora)', '', function (m) {
      if (!String(m || '').trim()) { M.toast('Escriba el motivo: sin motivo la regla no se aplica'); return; }
      var p = L.param(e.ag) || {}, a0 = alcTxt(e);
      e.reglasPt = { solo: !!p.jncSoloTopeJnc, obl: !!p.noReflJncObligan }; M.recalc(e);
      M.log(e, 'Regla del AG ' + e.ag + ' aplicada a este encargo por ' + M.ME.nombre + ': ' + m + '. Obligaciones antes: ' + a0 + '; despu\u00e9s: ' + alcTxt(e));
      M.refreshFicha(); M.toast('Regla aplicada. Obligaciones: ' + alcTxt(e));
    });
    return true;
  };

  /* ---------------- Origen de la sujecion ---------------- */
  M.sujOrigen = function (e) {
    var f = e.forms || {}, ok = function (k) { return !!f[k] && f[k].estado === 'Aceptado'; }, falta = [];
    if (!ok('F1')) { falta.push('F1 (an\u00e1lisis funcional: vinculados y operaciones que reporta el cliente)'); }
    if (!ok('MAT')) { falta.push('MAT (matriz de operaciones, con el patrimonio y los ingresos de sus estados financieros)'); }
    return { firme: !falta.length, falta: falta };
  };
  M.sujOrigenHtml = function (e) {
    var o = M.sujOrigen(e), inc = (e.suj && e.suj.incompleta) || [];
    var html = o.firme ? '<div class="src-box" id="suj-origen" data-firme="1" style="margin-bottom:8px"><span class="pill t-green">Sujeci\u00f3n en firme</span> Calculada con los datos que entreg\u00f3 el cliente (F1 y matriz aceptados por la firma).</div>'
      : '<div class="src-box" id="suj-origen" data-firme="0" style="margin-bottom:8px"><span class="pill t-amber">Sujeci\u00f3n preliminar</span> Calculada con cifras que digit\u00f3 la firma. Queda en firme cuando el cliente entregue y la firma acepte: ' + esc(o.falta.join(' y ')) + '.</div>';
    if (inc.length) { html += '<div class="note amber" id="suj-incompleta" style="margin-bottom:8px">' + I('alert') + '<div><b>Sujeci\u00f3n incompleta.</b> Falta el principal de un pr\u00e9stamo (tipo ' + esc(inc.join(', ')) + '): hasta que se escriba no se puede decir si ese tipo se documenta (RN-PT-12).</div></div>'; }
    return html;
  };
  /* Al aceptar la matriz mandan las cifras del cliente (hoja 10); se deja rastro de la diferencia con el estimado de la firma */
  M.sujAdoptar = function (e, k) {
    if (k === 'MAT') {
      var d = (e.forms.MAT && e.forms.MAT.datos) || {}, cambios = [];
      [['patrimonio', 'Patrimonio bruto'], ['ingresos', 'Ingresos']].forEach(function (c) {
        var v = pn(d[c[0]]);
        if (v > 0 && v !== e[c[0]]) { cambios.push(c[1] + ': la firma hab\u00eda estimado ' + M.money(e[c[0]] || 0) + ' y la matriz del cliente dice ' + M.money(v)); e[c[0]] = v; }
      });
      e.cifrasOrigen = { de: 'matriz del cliente (hoja 10)', f: hoy(), por: M.ME.id };
      M.log(e, 'Cifras de sujeci\u00f3n tomadas de la matriz del cliente (hoja 10, cuadre con los estados financieros)' + (cambios.length ? ': ' + cambios.join('; ') : ' (coinciden con el estimado de la firma)'));
      M.recalc(e);
    }
    if (M.sujOrigen(e).firme && !e.sujFirmeEl) { e.sujFirmeEl = hoy(); M.log(e, 'Sujeci\u00f3n en firme: calculada con el F1 y la matriz que entreg\u00f3 el cliente y acept\u00f3 la firma'); }
  };
  var faOrig = ACT.formAceptar;
  ACT.formAceptar = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), r = faOrig.apply(this, arguments);
    if (r && e && e.forms[k] && e.forms[k].estado === 'Aceptado' && (k === 'F1' || k === 'MAT')) { M.sujAdoptar(e, k); M.persist(); M.refreshFicha(); }
    return r;
  };

  /* ---------------- Cambio en el alcance del informe local y programacion del pais por pais ---------------- */
  M.sujTipos = function (e) { return ((e.suj && e.suj.obligaciones && e.suj.obligaciones.IL && e.suj.obligaciones.IL.tipos) || []).join(','); };
  var rc = M.recalc;
  M.recalc = function (e) {
    var antes = e.sujTiposVista; rc(e);
    var ahora = M.sujTipos(e);
    if (antes !== undefined && antes !== ahora && !e.borrador && !e.presentado) {
      var a = antes ? antes.split(',') : [], b = ahora ? ahora.split(',') : [], entra = b.filter(function (t) { return a.indexOf(t) < 0; }), sale = a.filter(function (t) { return b.indexOf(t) < 0; }), tx = [];
      if (entra.length) { tx.push('pasa(n) a documentarse el tipo ' + entra.join(', ')); }
      if (sale.length) { tx.push('deja(n) de documentarse el tipo ' + sale.join(', ')); }
      var g = M.user(e.gerenteId);
      M.log(e, 'Cambi\u00f3 el alcance del informe local: ' + tx.join(' y ') + '. Aviso a ' + (g ? g.nombre : 'el gerente') + ' para revisar el plan y avisar al cliente');
      e.sujCambios = (e.sujCambios || []).concat([{ f: hoy(), txt: tx.join(' y ') }]);
      if (M.toast) { M.toast('Cambi\u00f3 el alcance del informe local: ' + tx.join(' y ')); }
    }
    e.sujTiposVista = ahora;
    /* Si el pais por pais pasa de notificar a presentar (o al reves), cambia su fecha: la programacion la sigue */
    if (e.alcance && e.alcance.CBC && e.vence) {
      var v = M.iso(M.venceObl(e, 'CBC'));
      (M.PROGS || []).forEach(function (p) {
        if (p.encId !== e.id || p.obl !== 'CBC' || p.estado === 'Cumplida' || p.vence === v) { return; }
        var era = p.vence; p.vence = v; if (!p.tareaId) { p.diasAntes = M.disparoDef(e, 'CBC'); }
        (M.TAREAS || []).forEach(function (t) { if (t.encId === e.id && t.obl === 'CBC' && !t.hecho && t.vence) { t.vence = v; } });
        M.log(e, 'Pa\u00eds por pa\u00eds: ahora ' + (M.cbcModo(e) === 'Presenta' ? 'se presenta el informe (d\u00e9cimo d\u00eda h\u00e1bil de diciembre)' : 'solo se notifica (con la declaraci\u00f3n informativa, en septiembre)') + '. Su vencimiento pasa del ' + M.fd(M.parseIso(era)) + ' al ' + M.fd(M.parseIso(v)));
      });
    }
  };
})();
