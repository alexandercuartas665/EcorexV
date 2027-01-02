/* Precios de Transferencia - maqueta. Bloque de norma (auditoria de cabo a rabo, temas 3.5 a 3.7):
   de donde sale la sujecion (preliminar hasta que el cliente entrega sus datos), aviso cuando el alcance
   del informe local cambia, y programacion del pais por pais segun se presente o solo se notifique. */
(function () {
  'use strict';
  var M = window.M, ACT = M.ACT, L = M.L, I = M.I;
  function esc(v) { return String(v == null ? '' : v).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/"/g, '&quot;'); }
  function pn(v) { return Number(String(v == null ? '' : v).replace(/\./g, '').replace(',', '.')) || 0; }
  function hoy() { return M.iso(M.TODAY); }

  /* ---------------- Opciones del ano que el encargo conserva ----------------
     Al activarse, el encargo guarda las SEIS opciones del real (tope JNC, tipos 61 a 63, certificacion y relacion del
     art. 118-1, notificacion y UVT del pais por pais). Si el ano cambia despues, la ficha lo avisa y el gerente o el
     socio las aplican con motivo. Se leen con M.opcionEnc(e, 'Clave') (legal.js). */
  var OBL_NOM = { DI: 'Declaraci\u00f3n informativa', IL: 'Informe local', IM: 'Informe maestro', CBC: 'Pa\u00eds por pa\u00eds' };
  var SOLO_LECT = ['Entregado', 'Cerrado', 'Archivado', 'Cancelado'];
  function rolTxt() { return M.rolReal ? M.rolReal() : M.ME.rolTxt; }
  /* Lo que cambiaria si el encargo tomara las opciones del ano: diferencias y su efecto (PtRecalculo.OpcionPorAplicar) */
  M.opcPend = function (e) {
    if (!e || e.borrador || e.presentado || (M.encEstado && SOLO_LECT.indexOf(M.encEstado(e)) >= 0)) { return []; }
    var p = L.param(e.ag); if (!p) { return []; }
    var b = L.criterioAnio(p), dif = M.critFrente(L.reglasDe(e, p), b); if (!dif.length) { return []; }
    var copia = {}; Object.keys(e).forEach(function (k) { copia[k] = e[k]; }); copia.reglasPt = b;
    var s0 = L.sujecion(e), s1 = L.sujecion(copia), ef = [];
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) { var x = !!s0.obligaciones[k].aplica, y = !!s1.obligaciones[k].aplica; if (x !== y) { ef.push(OBL_NOM[k] + ': ' + (y ? 'la exigir\u00eda la ley' : 'la ley ya no la exigir\u00eda')); } });
    var t0 = s0.obligaciones.IL.tipos || [], t1 = s1.obligaciones.IL.tipos || [];
    t1.forEach(function (t) { if (t0.indexOf(t) < 0) { ef.push('Pasar\u00eda a documentarse el tipo ' + t); } });
    t0.forEach(function (t) { if (t1.indexOf(t) < 0) { ef.push('Dejar\u00eda de documentarse el tipo ' + t); } });
    return dif.concat(ef.length ? ef : ['No cambia las obligaciones ni los tipos que se documentan']);
  };
  M.opcionHtml = function (e) {
    var pd = M.opcPend(e); if (!pd.length || M.ME.cara === 'cliente') { return ''; }
    var puede = M.ME.rol === 'T-GER' || M.ME.rol === 'T-SOC';
    return '<div class="note amber" id="f-opcion" style="margin-bottom:8px;font-size:12px">' + I('alert') + '<div><b>Opciones del a\u00f1o por aplicar.</b> El AG ' + e.ag + ' cambi\u00f3 despu\u00e9s de activar este encargo:' + pd.map(function (x) { return '<div>' + esc(x) + '</div>'; }).join('') +
      (puede ? '<button class="btn btn-sm" style="margin-top:6px" data-act="opcionAplicar" id="f-opcion-btn">Aplicar las opciones del a\u00f1o</button>' : '<div class="muted" id="f-opcion-no" style="margin-top:4px">Las aplica el gerente o el socio.</div>') + '</div></div>';
  };
  /* Linea de criterio del Resumen: con que opciones se calcula la sujecion de este encargo */
  M.criterioHtml = function (e) {
    var c = L.reglasDe(e, L.param(e.ag));
    function un(k, extra) { return esc(M.critNombre(k)) + ': <b>' + esc(M.critTexto(k, c[k])) + (extra || '') + '</b>'; }
    return '<div class="src-box" id="f-criterio" style="margin-top:6px">' + [un('solo'), un('obl'), un('cert', ' (' + esc(M.critTexto('rel', c.rel)) + ')'), un('cbc'), un('uvtAnt')].join(' \u00b7 ') + '</div>';
  };
  var SOLO_GES = 'Solo el gerente o el socio aplican las opciones del a\u00f1o a un encargo activado';
  function puedeAplicar(e) {
    if (M.ME.rol === 'T-GER' || M.ME.rol === 'T-SOC') { return true; }
    M.log(e, 'Intento de aplicar las opciones del a\u00f1o: solo el gerente o el socio pueden (' + rolTxt() + ')'); M.persist();
    M.toast(SOLO_GES + '. El intento qued\u00f3 en la bit\u00e1cora. Usuario actual: ' + rolTxt()); return false;
  }
  ACT.opcionAplicar = function () {
    var e = M.F.e, pd = M.opcPend(e);
    if (!puedeAplicar(e)) { return false; }
    if (!pd.length) { M.toast('El encargo ya usa las opciones del a\u00f1o'); return false; }
    M.modal('<div class="modal-head"><h3>Aplicar las opciones del AG ' + e.ag + ' a ' + esc(e.codigo) + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div id="f-opcion-lista">' + pd.map(function (x) { return '<div>' + esc(x) + '</div>'; }).join('') + '</div>' +
      '<div class="fld" style="margin-top:12px"><label>Motivo <span class="req">*</span></label><textarea class="in" id="f-opcion-motivo" rows="2" maxlength="400"></textarea><div class="src-box">Las obligaciones se recalculan y queda en la bit\u00e1cora.</div></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="opcionAplicarOk" id="f-opcion-ok">Aplicar</button></div>', 'md');
    return true;
  };
  ACT.opcionAplicarOk = function (el) {
    var e = M.F.e, p = L.param(e.ag) || {}, m = ((M.$('#f-opcion-motivo') || {}).value || '').trim();
    if (!puedeAplicar(e)) { return false; }
    if (e.borrador) { M.toast('El encargo est\u00e1 en borrador: ya usa las opciones del a\u00f1o'); return false; }
    var b = L.criterioAnio(p), dif = M.critFrente(L.reglasDe(e, p), b);
    if (!dif.length) { M.toast('El encargo ya usa las opciones del a\u00f1o'); return false; }
    if (!m) { M.toast('Escriba el motivo: queda en la bit\u00e1cora del encargo'); return false; }
    e.reglasPt = b; M.recalc(e);
    M.log(e, 'Opciones del AG ' + e.ag + ' aplicadas. ' + dif.join('; ') + '. Motivo: ' + m);
    M.closeModal(el && el.closest ? el.closest('.modal-bg') : null); M.persist(); M.refreshFicha(); M.toast('Opciones del AG ' + e.ag + ' aplicadas'); return true;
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
