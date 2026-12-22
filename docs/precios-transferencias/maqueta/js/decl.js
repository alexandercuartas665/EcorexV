/* Precios de Transferencia - maqueta. Bloque de declaracion y analisis (auditoria de cabo a rabo, tema 3.9):
   XML del formato 1125 alineado al Anexo T6.3 (elemento item, enumeraciones, 3 decimales), tipo de documento
   42 / 43 / 31, lista R1125 que evalua datos capturados, tabla de la hoja 2, indicador que sale de las cifras,
   ajuste a la mediana propuesto por indicador y confirmado por una persona, y cotejo del informe con la DI. */
(function () {
  'use strict';
  var M = window.M, ACT = M.ACT, ON = M.ON, L = M.L, I = M.I, F = M.F;
  function esc(v) { return String(v == null ? '' : v).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/"/g, '&quot;'); }
  function pill(cls, t, id) { return '<span class="pill ' + cls + '"' + (id ? ' id="' + id + '"' : '') + '>' + t + '</span>'; }
  function hoy() { return M.iso(M.TODAY); }
  function tn(o) { return +o.tipo; }
  function esEg(o) { return tn(o) >= 30 && tn(o) <= 58; }
  function esInfo(o) { return tn(o) >= 61 && tn(o) <= 63; }
  function vincDe(e, o) { return (e.vinculados || []).filter(function (z) { return z.id === o.vinculadoId; })[0] || null; }
  function rangoDe(e) { return L.rango((e.comparables || []).filter(function (c) { return c.estado === 'Aceptado'; }).map(function (c) { return c.valor; })); }
  function d3(x) { return Math.abs(Number(x)).toFixed(3); }
  function pn(v) { return Number(String(v == null ? '' : v).replace(/\./g, '').replace(',', '.')) || 0; }
  M.declEsEgreso = esEg; M.declEsInfo = esInfo;

  /* ================= Identificacion del vinculado (casillas 54 y 55) ================= */
  M.sinIdSerie = function (e, v) { var l = (e.vinculados || []).filter(function (z) { return z.sinId && !z.taxId && +z.tipoVinc !== 6; }); return 444444001 + Math.max(0, l.indexOf(v)); };
  M.tdocDe = function (e, v) {
    if (!v) { return null; }
    if (+v.tipoVinc === 6) { return v.taxId ? { tdoc: '31', nid: String(v.taxId).split('-')[0].replace(/\D/g, '') } : null; }
    if (v.taxId) { return { tdoc: '42', nid: String(v.taxId).replace(/[^0-9A-Za-z]/g, '') }; }
    if (v.sinId) { return { tdoc: '43', nid: String(M.sinIdSerie(e, v)) }; }
    return null;
  };
  ACT.vincSinId = function (el) {
    var e = F.e, v = e.vinculados.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0];
    if (!v) { return false; }
    M.modal('<div class="modal-head"><h3>Vinculado sin identificaci\u00f3n fiscal</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="src-box" id="vs-impacto"><b>' + esc(v.nombre) + '</b> no tiene n\u00famero de identificaci\u00f3n fiscal en ' + esc(v.pais) + '. En el formato 1125 sale con tipo de documento <b>43</b> y un n\u00famero de la serie 444444001 en adelante (Instructivo del Formulario 120). Si tiene identificaci\u00f3n, escr\u00edbala en la columna Tax ID: sale con documento 42.</div><div class="fld" style="margin-top:12px"><label>Por qu\u00e9 no tiene identificaci\u00f3n (obligatorio, queda en la bit\u00e1cora)</label><textarea class="in" id="vs-motivo" rows="2"></textarea></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="vincSinIdOk" data-id="' + v.id + '" id="vs-ok">Declarar sin identificaci\u00f3n</button></div>', 'md');
    return true;
  };
  ACT.vincSinIdOk = function (el) {
    var e = F.e, v = e.vinculados.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0], m = (M.$('#vs-motivo').value || '').trim();
    if (!m) { M.$('#vs-motivo').closest('.fld').classList.add('err'); M.toast('Escriba por qu\u00e9 el vinculado no tiene identificaci\u00f3n fiscal'); F.nvBloq = (F.nvBloq || 0) + 1; return false; }
    v.sinId = { motivo: m, por: M.ME.id, f: hoy() };
    M.log(e, 'Vinculado ' + v.nombre + ' declarado sin identificaci\u00f3n fiscal por ' + M.ME.nombre + ': ' + m + '. En el 1125 sale con documento 43 y el n\u00famero ' + M.sinIdSerie(e, v));
    M.paqDesact(e, 'cambi\u00f3 la identificaci\u00f3n de ' + v.nombre); M.closeModal(el.closest('.modal-bg')); M.refreshFicha(); M.toast(v.nombre + ': documento 43 con el n\u00famero ' + M.sinIdSerie(e, v));
    return true;
  };
  M.vincIdHtml = function (e, v) {
    if (+v.tipoVinc === 6) { return ''; }
    if (v.taxId) { return ' <span class="pill t-slate" title="Con identificaci\u00f3n fiscal: documento 42 en el formato 1125">Doc. 42</span>'; }
    if (v.sinId) { return ' <span class="pill t-amber" id="vs-pill-' + v.id + '" title="' + esc(v.sinId.motivo) + '">Doc. 43 \u00b7 ' + M.sinIdSerie(e, v) + '</span>'; }
    return ' <button class="btn btn-sm" data-act="vincSinId" data-id="' + v.id + '" id="vs-' + v.id + '">No tiene ID fiscal</button>';
  };
  var vincOrig = ON.vinc;
  ON.vinc = function (el) {
    var e = F.e, tr = el.closest('tr'), v = e.vinculados.filter(function (x) { return x.id === tr.getAttribute('data-vid'); })[0], f = el.getAttribute('data-f');
    if (v && f === 'taxId' && el.value && v.sinId) { delete v.sinId; M.log(e, 'Vinculado ' + v.nombre + ': se retira la declaraci\u00f3n de sin identificaci\u00f3n porque se escribi\u00f3 el Tax ID'); }
    if (v && (f === 'taxId' || f === 'tipoVinc' || f === 'pais' || f === 'nombre' || f === 'ciudad')) { M.paqDesact(e, 'cambi\u00f3 un dato del vinculado ' + v.nombre); }
    return vincOrig(el);
  };

  /* ================= Datos del 1125 que la matriz debe traer ================= */
  /* Lo que trae el archivo del cliente: la plantilla tiene las columnas de deducibilidad, saldo, tasa y naturaleza. */
  M.opDelCliente = function (o) {
    if (esEg(o) && !o.ded) { o.ded = 'SI'; }
    if (L.esPrestamo(o.tipo)) { if (o.saldo == null && o.principal > 0) { o.saldo = o.principal; } if (o.tasa == null && o.principal > 0 && o.monto > 0) { o.tasa = Math.round(o.monto / o.principal * 100000) / 1000; } }
    if (esInfo(o) && !o.nat) { o.nat = '1'; }
    return o;
  };
  var vmOrig = L.validarMatriz;
  L.validarMatriz = function (enc) {
    var out = vmOrig(enc), vincs = enc.vinculados || [];
    out = out.filter(function (x) { if (x.cod !== 'RN-PT-31') { return true; } var i = +String(x.celda).slice(1) - 2, o = (enc.operaciones || [])[i], v = o && vincs.filter(function (z) { return z.id === o.vinculadoId; })[0]; return !(v && v.sinId); });
    out.forEach(function (x) { if (x.cod === 'RN-PT-31') { x.txt = x.txt.replace(/\.$/, '') + ': escr\u00edbalo o declare que no tiene identificaci\u00f3n fiscal (pesta\u00f1a Vinculados).'; } });
    (enc.operaciones || []).forEach(function (o, i) {
      var r = i + 2;
      if (esEg(o) && o.ded !== 'SI' && o.ded !== 'NO') { out.push({ sev: 'A', cod: 'R1125-03', celda: 'I' + r, txt: 'Egreso sin indicar si se solicit\u00f3 como costo o deducci\u00f3n en renta (casilla 66).' }); }
      if (esInfo(o) && o.nat !== '1' && o.nat !== '2') { out.push({ sev: 'A', cod: 'R1125-01', celda: 'I' + r, txt: 'Tipo ' + o.tipo + ' sin la naturaleza de la operaci\u00f3n (casilla 64: cr\u00e9dito o d\u00e9bito).' }); }
      if (!esInfo(o) && o.nat) { out.push({ sev: 'A', cod: 'R1125-02', celda: 'I' + r, txt: 'La naturaleza (casilla 64) solo va en los tipos 61 a 63.' }); }
      if (esEg(o) && o.ded === 'NO' && (o.metodo || o.pli)) { out.push({ sev: 'A', cod: 'R1125-04', celda: 'G' + r, txt: 'Egreso no solicitado como deducci\u00f3n: las casillas 67 a 86 (m\u00e9todo e indicador) van vac\u00edas.' }); }
      if (L.esPrestamo(o.tipo)) {
        if (o.saldo == null || o.saldo === '') { out.push({ sev: 'A', cod: 'R1125-05', celda: 'H' + r, txt: 'Pr\u00e9stamo sin el saldo del principal a 31 de diciembre (casilla 68).' }); }
        if (o.tasa == null) { out.push({ sev: 'A', cod: 'R1125-05', celda: 'F' + r, txt: 'Pr\u00e9stamo sin la tasa pactada (casillas 71 a 74).' }); }
        if (o.principal > 0 && o.monto > o.principal) { out.push({ sev: 'B', cod: 'R1125-05', celda: 'D' + r, txt: 'El monto de un pr\u00e9stamo es el inter\u00e9s del a\u00f1o, no el principal: aqu\u00ed supera al principal.' }); }
      }
    });
    return out;
  };
  /* Al cambiar el tipo se retiran los datos que ya no corresponden a ese tipo */
  var opOrig = ON.op;
  ON.op = function (el) {
    var e = F.e, o = e.operaciones.filter(function (x) { return x.id === el.closest('tr').getAttribute('data-oid'); })[0], f = el.getAttribute('data-f');
    if (o && f === 'saldo') { o.saldo = el.value === '' ? null : Number(String(el.value).replace(/[^\d]/g, '')) || 0; M.log(e, 'Matriz: fila ' + (e.operaciones.indexOf(o) + 2) + ' saldo = ' + el.value); if (e.doc) { e.doc.verificado = false; } M.paqDesact(e, 'cambi\u00f3 la fila ' + (e.operaciones.indexOf(o) + 2) + ' de la matriz'); M.refreshFicha(); return; }
    var r = opOrig(el);
    if (o && f === 'tipo') {
      var q = [];
      if (!esEg(o) && o.ded) { delete o.ded; q.push('deducibilidad'); }
      if (!esInfo(o) && o.nat) { delete o.nat; q.push('naturaleza'); }
      if (!L.esPrestamo(o.tipo) && (o.saldo != null || o.principal || o.tasa != null)) { delete o.saldo; delete o.principal; delete o.tasa; q.push('principal, saldo y tasa'); }
      if (esInfo(o) && (o.metodo || o.pli)) { o.metodo = ''; o.pli = ''; q.push('m\u00e9todo e indicador'); }
      if (q.length) { M.log(e, 'Matriz: fila ' + (e.operaciones.indexOf(o) + 2) + ' cambi\u00f3 de tipo; se retiran ' + q.join(', ') + ' porque no corresponden al tipo ' + o.tipo); M.refreshFicha(); }
    }
    return r;
  };
  /* Celdas nuevas de la matriz: H saldo del principal, I casilla 64 o 66 */
  M.mtxExtraTh = function () { return '<th class="num" title="Casilla 68: saldo del principal a 31 de diciembre (solo pr\u00e9stamos)">H \u00b7 Saldo 31-dic</th><th title="Casilla 66: egreso solicitado como costo o deducci\u00f3n en renta. Casilla 64: naturaleza de los tipos 61 a 63">I \u00b7 Deducible (66)</th>'; };
  M.mtxExtraTd = function (o, cls) {
    var pres = L.esPrestamo(o.tipo), h = '<td class="' + cls('H') + '">' + (pres ? '<input class="in" value="' + (o.saldo == null ? '' : o.saldo) + '" data-on="change:op" data-f="saldo" style="text-align:right">' : '<span class="muted">\u2014</span>') + '</td>';
    var sel = function (f, ops, v) { return '<select class="in" data-on="change:op" data-f="' + f + '"><option value="">\u2014</option>' + ops.map(function (x) { return '<option value="' + x[0] + '" ' + (x[0] === v ? 'selected' : '') + '>' + x[1] + '</option>'; }).join('') + '</select>'; };
    h += '<td class="' + cls('I') + '">' + (esEg(o) ? sel('ded', [['SI', 'SI'], ['NO', 'NO']], o.ded) : esInfo(o) ? sel('nat', [['1', 'Cr\u00e9dito'], ['2', 'D\u00e9bito']], o.nat) : '<span class="muted">\u2014</span>') + '</td>';
    return h;
  };
  /* Casillas 87 y 88: una respuesta por encargo. La 87 sale del F1 del cliente cuando ya la respondi\u00f3. */
  M.cas87 = function (e) { var d = e.forms && e.forms.F1 && e.forms.F1.datos, r = d && d.reestr; if (r) { return { v: /^s/i.test(r) ? 'SI' : 'NO', de: 'F1 2.10 del cliente' }; } return { v: e.reest || '', de: '' }; };
  M.cas88 = function (e) { return e.accost || ''; };
  M.enc1125Html = function (e) {
    var c87 = M.cas87(e), c88 = M.cas88(e), op = function (v) { return '<option value="">\u2014</option><option value="SI" ' + (v === 'SI' ? 'selected' : '') + '>SI</option><option value="NO" ' + (v === 'NO' ? 'selected' : '') + '>NO</option>'; };
    var h = '<div class="sec" id="enc-1125" style="margin-top:12px"><div class="sec-h">' + I('file') + '<h5>Datos del encargo que van en cada registro del 1125</h5><span class="sp"></span>' + (c87.v && c88 ? pill('t-green', 'Completos', 'e1125-est') : pill('t-rose', 'Falta responder', 'e1125-est')) + '</div><div class="fx">';
    h += '<div class="fld w3"><label>Casilla 87 \u00b7 Reestructuraci\u00f3n empresarial en el a\u00f1o</label>' + (c87.de ? '<input class="in" id="cas87" value="' + c87.v + '" disabled><div class="src">Respuesta del cliente (' + c87.de + ')</div>' : '<select class="in" id="cas87" data-on="change:enc1125" data-f="reest">' + op(c87.v) + '</select>') + '</div>';
    h += '<div class="fld w3"><label>Casilla 88 \u00b7 Acuerdo de costos compartidos</label><select class="in" id="cas88" data-on="change:enc1125" data-f="accost">' + op(c88) + '</select></div></div></div>';
    return h;
  };
  ON.enc1125 = function (el) { var e = F.e, f = el.getAttribute('data-f'); e[f] = el.value; M.log(e, 'Formato 1125: casilla ' + (f === 'reest' ? '87 (reestructuraci\u00f3n)' : '88 (acuerdo de costos compartidos)') + ' = ' + (el.value || 'sin responder') + ', por ' + M.ME.nombre); M.paqDesact(e, 'cambi\u00f3 la casilla ' + (f === 'reest' ? '87' : '88')); M.refreshFicha(); };

  /* ================= Indicador de la parte analizada: sale de las cifras ================= */
  var CIF = { ventasParte: 'Ingresos operacionales', costosParte: 'Costos y gastos operacionales', cvParte: 'Costo de ventas', activosParte: 'Activos operacionales' };
  var PLI_DEF = {
    MCG: { usa: ['ventasParte', 'costosParte'], f: function (c) { return (c.ventasParte - c.costosParte) / c.costosParte; }, t: '(ingresos \u2212 costos y gastos) / costos y gastos' },
    MO: { usa: ['ventasParte', 'costosParte'], f: function (c) { return (c.ventasParte - c.costosParte) / c.ventasParte; }, t: '(ingresos \u2212 costos y gastos) / ingresos' },
    MB: { usa: ['ventasParte', 'cvParte'], f: function (c) { return (c.ventasParte - c.cvParte) / c.ventasParte; }, t: '(ingresos \u2212 costo de ventas) / ingresos' },
    MB2: { usa: ['ventasParte', 'cvParte'], f: function (c) { return (c.ventasParte - c.cvParte) / c.cvParte; }, t: '(ingresos \u2212 costo de ventas) / costo de ventas' },
    ROA: { usa: ['ventasParte', 'costosParte', 'activosParte'], f: function (c) { return (c.ventasParte - c.costosParte) / c.activosParte; }, t: '(ingresos \u2212 costos y gastos) / activos operacionales' }
  };
  M.pliCalc = function (e) {
    var k = M.pliIL(e), d = PLI_DEF[k];
    if (!d) { return { k: k, v: null, t: '', falta: [], otro: true }; }
    var falta = d.usa.filter(function (q) { return !(e[q] > 0); });
    return { k: k, v: falta.length ? null : Math.round(d.f(e) * 10000) / 100, t: d.t, falta: falta.map(function (q) { return CIF[q]; }), usa: d.usa };
  };
  M.pliCoincide = function (e) { var c = M.pliCalc(e); return c.v != null && e.pliParte != null && Math.abs(c.v - e.pliParte) < 0.005; };
  M.pliHtml = function (e) {
    var c = M.pliCalc(e), ok = M.pliCoincide(e), usa = c.usa || ['ventasParte', 'costosParte'];
    var h = '<div class="calc" id="pli-calc" style="margin-top:8px"><div class="calc-row"><span><b>Cifras de la parte analizada</b> (' + (M.parteAn(e) === 2 ? 'vinculado del exterior: las escribe el documentador con su fuente' : 'hoja 10 de la matriz del cliente') + ')</span><span></span></div>';
    usa.forEach(function (q) {
      var edit = q === 'cvParte' || q === 'activosParte' || M.parteAn(e) === 2;
      h += '<div class="calc-row"><span>' + CIF[q] + '</span><span>' + (edit ? '<input class="in" style="width:170px;text-align:right" id="cif-' + q + '" value="' + (e[q] ? M.num(e[q]) : '') + '" placeholder="Falta" data-on="change:cifra" data-f="' + q + '">' : (e[q] ? M.money(e[q]) : '<span class="pill t-amber">Falta</span>')) + '</span></div>';
    });
    if (c.otro) { h += '<div class="calc-row"><span>Con "Otros" no hay f\u00f3rmula fija: el indicador se escribe y se dice de d\u00f3nde sale.</span><span></span></div>'; }
    else if (c.v == null) { h += '<div class="calc-row bad"><span>' + c.k + ' = ' + c.t + '. No se puede calcular: falta ' + c.falta.join(' y ').toLowerCase() + '.</span><span></span></div>'; }
    else { h += '<div class="calc-row ' + (ok ? 'good' : 'bad') + '" id="pli-calc-v"><span>' + c.k + ' = ' + c.t + ' = <b>' + M.num(c.v, 2) + ' %</b>' + (e.pliParte == null ? '' : ok ? '. Coincide con el indicador escrito.' : '. El indicador escrito es ' + M.num(e.pliParte, 2) + ' %: no sale de estas cifras.') + '</span><span>' + (ok ? pill('t-green', 'Coincide', 'pli-st') : '<button class="btn btn-sm" data-act="pliUsar" id="pli-usar">Usar el calculado</button>') + '</span></div>'; }
    if (!ok && e.pliParte != null) { h += '<div class="fld" style="margin-top:8px"><label>De d\u00f3nde sale el indicador escrito <span class="req">*</span></label><input class="in" id="pli-origen" value="' + esc(e.pliOrigen || '') + '" placeholder="Por ejemplo: estados financieros segmentados del negocio analizado, con su soporte" data-on="change:pliOrigen"></div>'; }
    return h + '</div>';
  };
  M.parteAn = function (e) { return e.parteAn === 2 ? 2 : 1; };
  ON.cifra = function (el) { var e = F.e, f = el.getAttribute('data-f'); e[f] = pn(el.value); M.log(e, 'An\u00e1lisis: ' + CIF[f].toLowerCase() + ' de la parte analizada = ' + M.money(e[f]) + ', por ' + M.ME.nombre); M.marcarDesact(e, 'rango', 'cambi\u00f3 una cifra de la parte analizada'); M.refreshFicha(); };
  ON.pliOrigen = function (el) { var e = F.e; e.pliOrigen = el.value.trim(); M.log(e, 'An\u00e1lisis: origen del indicador escrito (' + M.num(e.pliParte, 2) + ' %): ' + (e.pliOrigen || 'sin origen')); M.refreshFicha(); };
  ACT.pliUsar = function () { var e = F.e, c = M.pliCalc(e); if (c.v == null) { return false; } e.pliParte = c.v; delete e.pliOrigen; M.log(e, 'An\u00e1lisis: el indicador de la parte analizada se toma de las cifras: ' + c.k + ' = ' + M.num(c.v, 2) + ' %'); M.marcarDesact(e, 'rango', 'cambi\u00f3 el indicador de la parte analizada'); M.refreshFicha(); M.toast('Indicador tomado de las cifras: ' + M.num(c.v, 2) + ' %'); return true; };
  var pliOrig = ON.pliParte;
  ON.pliParte = function (el) { var e = F.e, r = pliOrig(el); if (M.pliCoincide(e)) { delete e.pliOrigen; M.persist(); } return r; };
  /* El analisis no queda completo con un indicador que no sale de las cifras y no dice de donde sale */
  var chkOrig = M.chequeos;
  M.chequeos = function (e) {
    var c = chkOrig(e);
    if (e.borrador || !e.alcance || !e.alcance.IL) { return c; }
    var ana = c.filter(function (x) { return x.id === 'V-ANA'; })[0];
    if (ana && ana.ok && e.pliParte != null && rangoDe(e) && !M.pliCoincide(e) && !e.pliOrigen) { ana.ok = false; ana.motivo = 'el indicador de la parte analizada no sale de las cifras y no dice de d\u00f3nde sale'; }
    return c;
  };

  /* ================= Ajuste a la mediana: propuesta por indicador, confirmada por una persona ================= */
  function ajBase(e, r, k) { return [M.num(r.q1, 3), M.num(r.med, 3), M.num(r.q3, 3), k, e.pliParte, e.ventasParte || 0, e.costosParte || 0, e.cvParte || 0, e.activosParte || 0, M.tipoAnalizado(e) || ''].join('|'); }
  M.tipoAnalizado = function (e) { var o = M.opPrincipal(e); return o ? o.tipo : null; };
  M.ajusteDe = function (e) {
    var r = rangoDe(e); if (!r || e.pliParte == null) { return null; }
    var ind = e.pliParte, k = M.pliIL(e), o = M.opPrincipal(e), sent = o && L.TIPOS[o.tipo] && L.TIPOS[o.tipo][1] === 'I' ? 'I' : 'E', m = r.med / 100;
    var a = { r: r, ind: ind, pli: k, sentido: sent, dentro: ind >= r.q1 && ind <= r.q3, lado: ind < r.q1 ? 'bajo' : ind > r.q3 ? 'sobre' : '', propuesta: null, pasos: [], tope: null, limitado: false, base: ajBase(e, r, k) };
    if (a.dentro) { a.monto = 0; a.ajuste = 0; a.txt = 'Dentro del rango [' + M.num(r.q1, 2) + ' ; ' + M.num(r.q3, 2) + ']: no hay ajuste.'; return a; }
    var V = e.ventasParte || 0, C = e.costosParte || 0, CV = e.cvParte || 0, A = e.activosParte || 0, calc = null, quien = sent === 'E' ? 'el costo o gasto de la operaci\u00f3n' : 'el ingreso de la operaci\u00f3n';
    if (a.lado === 'sobre') { a.propuesta = 0; a.pasos.push('El resultado (' + M.num(ind, 2) + ' %) supera el l\u00edmite superior del rango (' + M.num(r.q3, 2) + ' %): no hay menor utilidad que llevar a la mediana.'); a.pasos.push('La decisi\u00f3n de no ajustar se deja escrita con su soporte [Verificar con asesor].'); }
    else if (!M.pliCoincide(e)) { a.pasos.push('El indicador escrito no sale de las cifras de la parte analizada: el sistema no propone una cifra. El documentador escribe el ajuste con su memoria de c\u00e1lculo.'); }
    else if (k === 'MCG' || k === 'MB2') {
      var c1 = k === 'MCG' ? C : CV, n1 = k === 'MCG' ? 'costos y gastos' : 'costo de ventas';
      if (sent === 'E') { calc = c1 - V / (1 + m); a.pasos.push('Ingresos ' + M.money(V) + ' / (1 + ' + M.num(r.med, 2) + ' %) = ' + n1 + ' de plena competencia ' + M.money(Math.round(V / (1 + m))) + '.'); a.pasos.push('Ajuste = ' + n1 + ' reales ' + M.money(c1) + ' menos los de plena competencia.'); }
      else { calc = c1 * (1 + m) - V; a.pasos.push(n1.charAt(0).toUpperCase() + n1.slice(1) + ' ' + M.money(c1) + ' x (1 + ' + M.num(r.med, 2) + ' %) = ingresos de plena competencia ' + M.money(Math.round(c1 * (1 + m))) + '.'); a.pasos.push('Ajuste = ingresos de plena competencia menos ingresos reales ' + M.money(V) + '.'); }
    } else if (k === 'MO' || k === 'MB') {
      var c2 = k === 'MO' ? C : CV, n2 = k === 'MO' ? 'costos y gastos' : 'costo de ventas';
      if (sent === 'E') { calc = c2 - V * (1 - m); a.pasos.push('Ingresos ' + M.money(V) + ' x (1 \u2212 ' + M.num(r.med, 2) + ' %) = ' + n2 + ' de plena competencia ' + M.money(Math.round(V * (1 - m))) + '.'); a.pasos.push('Ajuste = ' + n2 + ' reales ' + M.money(c2) + ' menos los de plena competencia.'); }
      else { calc = c2 / (1 - m) - V; a.pasos.push(n2.charAt(0).toUpperCase() + n2.slice(1) + ' ' + M.money(c2) + ' / (1 \u2212 ' + M.num(r.med, 2) + ' %) = ingresos de plena competencia ' + M.money(Math.round(c2 / (1 - m))) + '.'); a.pasos.push('Ajuste = ingresos de plena competencia menos ingresos reales ' + M.money(V) + '.'); }
    } else if (k === 'ROA') { calc = (r.med - ind) / 100 * A; a.pasos.push('(Mediana ' + M.num(r.med, 2) + ' % \u2212 resultado ' + M.num(ind, 2) + ' %) x activos operacionales ' + M.money(A) + '.'); }
    else { a.pasos.push('Con el indicador "Otros" el sistema no propone una cifra: el documentador escribe el ajuste con su memoria de c\u00e1lculo.'); }
    if (calc != null) {
      a.calc = Math.max(0, Math.round(calc)); a.propuesta = a.calc; a.quien = quien;
      if (sent === 'E' && o) { a.tope = (e.operaciones || []).filter(function (q) { return q.tipo === o.tipo; }).reduce(function (s, q) { return s + (q.monto || 0); }, 0); if (a.tope > 0 && a.calc > a.tope) { a.limitado = true; a.propuesta = a.tope; } }
    }
    var cf = e.ajusteConf; a.conf = cf && cf.base === a.base ? cf : null;
    a.monto = a.conf ? a.conf.monto : null; a.ajuste = a.monto != null ? a.monto : (a.propuesta || 0);
    a.txt = a.lado === 'sobre' ? 'Fuera del rango por encima: resultado ' + M.num(ind, 2) + ' % frente a un m\u00e1ximo de ' + M.num(r.q3, 2) + ' %.' : 'Fuera del rango: se lleva a la mediana ' + M.num(r.med, 2) + ' %.' + (a.monto != null ? ' Ajuste en renta (casilla 86) = ' + M.money(a.monto) + '.' : a.propuesta != null ? ' Ajuste propuesto = ' + M.money(a.propuesta) + ', por confirmar.' : ' Ajuste por escribir.');
    return a;
  };
  /* Compatibilidad: el texto del informe y las reglas preguntan por el ajuste del encargo */
  M.ajusteTxtDoc = function (e) { var a = M.ajusteDe(e); if (!a) { return 'sin rango calculado.'; } if (a.dentro) { return 'no hay ajuste.'; } if (a.monto == null) { return 'el ajuste a la mediana est\u00e1 por confirmar.'; } return a.lado === 'sobre' ? 'el resultado supera el rango y no se ajusta (' + (a.conf.soporte || 'decisi\u00f3n documentada') + ').' : 'se ajusta a la mediana por ' + M.money(a.monto) + ' (casilla 86).'; };
  M.ajusteHtml = function (e) {
    var a = M.ajusteDe(e); if (!a) { return ''; }
    var h = '<div class="calc" style="margin-top:10px" id="ajuste"><div class="calc-row ' + (a.dentro ? 'good' : 'bad') + '"><span>' + esc(a.txt) + '</span><span></span></div>';
    if (a.dentro) { return h + '</div>'; }
    if (a.calc != null) { h += '<div class="calc-row"><span><b>Propuesta del sistema</b> para el indicador ' + a.pli + ': se ajusta ' + a.quien + ' (la operaci\u00f3n analizada es un ' + (a.sentido === 'E' ? 'egreso' : 'ingreso') + ').</span><span></span></div>'; }
    h += a.pasos.map(function (p) { return '<div class="calc-row"><span>' + esc(p) + '</span><span></span></div>'; }).join('');
    if (a.calc != null) {
      h += '<div class="calc-row tot" id="aj-prop"><span>Ajuste calculado</span><span>' + M.money(a.calc) + '</span></div>';
      if (a.sentido === 'E') { h += '<div class="calc-row ' + (a.limitado ? 'bad' : 'good') + '" id="rg-69"><span>Egresos con vinculados del tipo ' + M.tipoAnalizado(e) + ' (' + esc(L.tipoTxt(M.tipoAnalizado(e))) + '): ' + M.money(a.tope) + '. ' + (a.limitado ? 'El ajuste calculado los excede: la propuesta se limita a ' + M.money(a.tope) : 'El ajuste no los excede') + ' (RN-PT-69)</span><span>' + pill(a.limitado ? 't-rose' : 't-green', a.limitado ? 'Limitado' : 'Dentro del tope') + '</span></div>'; }
      else { h += '<div class="calc-row good" id="rg-69"><span>La operaci\u00f3n analizada es un ingreso: el ajuste aumenta la renta y no tiene tope de egresos (RN-PT-69)</span><span>' + pill('t-green', 'Sin tope') + '</span></div>'; }
      h += '<div class="calc-row"><span class="muted">El ajuste es uno solo para el tipo de operaci\u00f3n analizado, no proporcional a cada operaci\u00f3n (Concepto DIAN 16119/2025 [Verificar]; RN-PT-69).</span><span></span></div>';
    }
    h += '<div class="calc-row" id="cas86"><span>Casilla 86 del formato 1125 (atributo ajuste; regla R1125-10): ' + (a.conf ? '<b>' + M.money(a.conf.monto) + '</b> confirmado por ' + esc(M.user(a.conf.por).nombre) + ' el ' + M.fd(M.parseIso(a.conf.f)) + (a.conf.soporte ? '. Soporte: ' + esc(a.conf.soporte) : '') : 'sin confirmar. Mientras no se confirme, el paquete de la declaraci\u00f3n no se genera.') + '</span><span>' + pill(a.conf ? 't-green' : 't-amber', a.conf ? 'Confirmado' : 'Por confirmar', 'aj-est') + '</span></div>';
    h += '<div style="display:flex;gap:8px;align-items:center;margin-top:8px"><button class="btn btn-sm btn-primary" data-act="ajConf" id="aj-conf">' + I('check') + (a.conf ? 'Cambiar el ajuste confirmado' : 'Confirmar el ajuste') + '</button><span class="muted" style="font-size:12px">La f\u00f3rmula es una propuesta del sistema: la valida el asesor de la firma antes de usarla [Verificar con asesor].</span></div>';
    return h + '</div>';
  };
  ACT.ajConf = function () {
    var e = F.e, a = M.ajusteDe(e); if (!a || a.dentro) { return false; }
    if (!M.pliCoincide(e) && !e.pliOrigen && a.lado !== 'sobre') { M.toast('Antes de confirmar el ajuste diga de d\u00f3nde sale el indicador escrito, o use el calculado'); F.nvBloq = (F.nvBloq || 0) + 1; return false; }
    var body = '<div class="src-box" id="aj-res">' + esc(a.txt) + (a.propuesta != null && a.lado !== 'sobre' ? '<br>Propuesta del sistema: <b>' + M.money(a.propuesta) + '</b>' + (a.limitado ? ' (limitada a los egresos del tipo analizado)' : '') + '.' : '') + '</div>';
    body += '<div class="fx" style="margin-top:12px"><div class="fld w3"><label>Ajuste en renta (casilla 86) <span class="req">*</span></label><input class="in" id="aj-monto" style="text-align:right" value="' + (a.conf ? M.num(a.conf.monto) : a.propuesta != null ? M.num(a.propuesta) : '') + '"></div>';
    body += '<div class="fld w6"><label>Soporte o memoria de c\u00e1lculo' + (a.propuesta != null && a.lado !== 'sobre' ? ' (obligatorio si cambia la cifra propuesta)' : ' <span class="req">*</span>') + '</label><textarea class="in" id="aj-sop" rows="2" placeholder="Qu\u00e9 se revis\u00f3 y d\u00f3nde queda el soporte">' + esc(a.conf ? a.conf.soporte : '') + '</textarea></div></div>';
    M.modal('<div class="modal-head"><h3>Confirmar el ajuste a la mediana</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="ajConfOk" id="aj-ok">' + I('check') + 'Confirmar</button></div>', 'md');
    return true;
  };
  ACT.ajConfOk = function (el) {
    var e = F.e, a = M.ajusteDe(e), txt = (M.$('#aj-monto').value || '').trim(), monto = pn(txt), sop = (M.$('#aj-sop').value || '').trim();
    if (!a || a.dentro) { return false; }
    if (txt === '') { M.$('#aj-monto').closest('.fld').classList.add('err'); M.toast('Escriba el ajuste (cero si decide no ajustar)'); F.nvBloq = (F.nvBloq || 0) + 1; return false; }
    var igual = a.propuesta != null && a.lado !== 'sobre' && monto === a.propuesta;
    if (!igual && !sop) { M.$('#aj-sop').closest('.fld').classList.add('err'); M.toast(a.lado === 'sobre' ? 'Deje escrito por qu\u00e9 no se ajusta un resultado por encima del rango' : 'La cifra no es la propuesta del sistema: escriba el soporte o la memoria de c\u00e1lculo'); F.nvBloq = (F.nvBloq || 0) + 1; return false; }
    e.ajusteConf = { monto: monto, propuesta: a.propuesta, soporte: sop, por: M.ME.id, f: hoy(), base: a.base };
    M.log(e, 'Ajuste a la mediana confirmado por ' + M.ME.nombre + ': ' + M.money(monto) + (igual ? ' (la propuesta del sistema para ' + a.pli + ')' : a.propuesta != null ? ' (la propuesta era ' + M.money(a.propuesta) + ')' : '') + (sop ? '. Soporte: ' + sop : '') + '. Va a la casilla 86');
    M.closeModal(el.closest('.modal-bg')); M.marcarDesact(e, 'rango', 'se confirm\u00f3 el ajuste a la mediana'); M.paqDesact(e, 'se confirm\u00f3 el ajuste a la mediana'); M.refreshFicha(); M.toast('Ajuste confirmado: ' + M.money(monto) + ' a la casilla 86');
    return true;
  };

  /* ================= Registros del formato 1125 (hoja 2), segun el Anexo T6.3 ================= */
  var ISO = { 'Panam\u00e1': '591', 'Bahamas': '044', 'Espa\u00f1a': '724', 'M\u00e9xico': '484', 'Estados Unidos': '840', 'Chile': '152', 'Suiza': '756', 'Brasil': '076', 'Pa\u00edses Bajos': '528', 'Qatar': '634', 'Per\u00fa': '604', 'Colombia (zona franca)': '170', 'Colombia': '170' };
  var ATR = ['tdoc', 'nid', 'raz', 'tipvinc', 'top', 'pais', 'ciudad', 'natdeope', 'monto', 'cosdedren', 'montoprin', 'saldoprin', 'met', 'indrent', 'spos', 'sneg', 'apos', 'aneg', 'vaco', 'globseg', 'tipajus', 'tiprang', 'liminp', 'med', 'limsup', 'liminn', 'medn', 'limsun', 'paranlz', 'ajuste', 'reest', 'accost'];
  var CAS = { tdoc: '54', nid: '55', raz: '56-59', tipvinc: '60', top: '61', pais: '62', ciudad: '63', natdeope: '64', monto: '65', cosdedren: '66', montoprin: '67', saldoprin: '68', met: '69', indrent: '70', spos: '71', sneg: '72', apos: '73', aneg: '74', vaco: '75', globseg: '76', tipajus: '77', tiprang: '78', liminp: '79', med: '80', limsup: '81', liminn: '82', medn: '83', limsun: '84', paranlz: '85', ajuste: '86', reest: '87', accost: '88' };
  var ANALISIS = ['met', 'indrent', 'spos', 'sneg', 'apos', 'aneg', 'vaco', 'globseg', 'tipajus', 'tiprang', 'liminp', 'med', 'limsup', 'liminn', 'medn', 'limsun', 'paranlz', 'ajuste'];
  var DE67A86 = ['montoprin', 'saldoprin'].concat(ANALISIS);
  M.ATR1125 = ATR; M.CAS1125 = CAS;
  function sig(at, pos, neg, v) { if (v < 0) { at[neg] = d3(v); } else { at[pos] = d3(v); } }
  M.reg1125 = function (e) {
    var ops = e.operaciones || [], r = rangoDe(e), aj = M.ajusteDe(e), tAn = M.tipoAnalizado(e), prin = M.opPrincipal(e), c87 = M.cas87(e).v, c88 = M.cas88(e);
    var docT = ((e.suj && e.suj.tipos) || []).filter(function (t) { return t.documenta; }).map(function (t) { return t.tipo; });
    return ops.map(function (o, i) {
      var v = vincDe(e, o) || {}, id = M.tdocDe(e, v) || { tdoc: '', nid: '' }, at = {};
      at.tdoc = id.tdoc; at.nid = id.nid; at.raz = v.nombre || ''; at.tipvinc = v.tipoVinc || ''; at.top = o.tipo; at.pais = ISO[v.pais] || '000'; at.ciudad = v.ciudad || '';
      if (esInfo(o)) { at.natdeope = o.nat || ''; }
      at.monto = o.monto || 0;
      var sigue = true;
      if (esInfo(o)) { sigue = false; }
      if (esEg(o)) { at.cosdedren = o.ded || ''; if (o.ded === 'NO') { sigue = false; } }
      if (sigue) {
        if (L.esPrestamo(o.tipo)) { at.montoprin = o.principal || 0; at.saldoprin = o.saldo == null ? '' : o.saldo; if (o.tasa != null) { sig(at, 'spos', 'sneg', o.tasa); sig(at, 'apos', 'aneg', o.tasa); } }
        if (o.metodo) { at.met = o.metodo; }
        if (o.pli && o.metodo !== 'PC') { at.indrent = o.pli; }
        var analizado = o.tipo === tAn && docT.indexOf(o.tipo) >= 0 && r && o.metodo && o.metodo !== 'PC' && !L.esPrestamo(o.tipo) && e.pliParte != null;
        if (analizado) {
          sig(at, 'spos', 'sneg', e.pliParte); sig(at, 'apos', 'aneg', e.pliParte);
          at.globseg = e.segmentacion && e.segmentacion.on ? 1 : 2; at.tiprang = 2;
          sig(at, 'liminp', 'liminn', r.q1); sig(at, 'med', 'medn', r.med); sig(at, 'limsup', 'limsun', r.q3);
          at.paranlz = M.parteAn(e);
          if (aj && !aj.dentro && o === prin) { at.ajuste = aj.monto == null ? '' : aj.monto; }
        }
      }
      at.reest = c87; at.accost = c88;
      return { fila: i + 2, op: o, analizado: !!(sigue && at.tiprang), at: at };
    });
  };
  function xa(v) { return String(v == null ? '' : v).replace(/&/g, '&amp;').replace(/"/g, '&quot;').replace(/</g, '&lt;'); }
  M.xmlConcepto = function (e) { return e && e.paquete && e.paquete.concepto === 2 ? 2 : e && e.corrigeDe ? 2 : 1; };
  M.xmlNombre = function (e) { e = e || F.e; return 'Dmuisca_0' + M.xmlConcepto(e) + '01125' + '13' + M.TODAY.getFullYear() + '00000001.xml'; };
  M.xml1125 = function (e) {
    var regs = M.reg1125(e), tot = regs.reduce(function (a, x) { return a + (+x.at.monto || 0); }, 0), y = M.TODAY.getFullYear();
    var x = '<?xml version="1.0" encoding="ISO-8859-1"?>\n<mas xmlns:xsi="http://www.w3.org/2001/XMLSchema-instance">\n';
    x += '  <Cab>\n    <Ano>' + y + '</Ano>\n    <CodCpt>' + M.xmlConcepto(e) + '</CodCpt>\n    <Formato>1125</Formato>\n    <Version>13</Version>\n    <NumEnvio>1</NumEnvio>\n    <FecEnvio>' + M.iso(M.TODAY) + 'T09:00:00</FecEnvio>\n    <FecInicial>' + e.ag + '-01-01</FecInicial>\n    <FecFinal>' + e.ag + '-12-31</FecFinal>\n    <ValorTotal>' + tot + '</ValorTotal>\n    <CantReg>' + regs.length + '</CantReg>\n  </Cab>\n';
    regs.forEach(function (g) { x += '  <item ' + ATR.filter(function (k) { return g.at[k] != null && g.at[k] !== ''; }).map(function (k) { return k + '="' + xa(g.at[k]) + '"'; }).join(' ') + '/>\n'; });
    return x + '</mas>\n';
  };
  /* Tabla de la hoja 2: lo que el sistema entrega para la declaracion, casilla por casilla */
  ACT.pqTabla = function () {
    var e = F.e, regs = M.reg1125(e), cols = ATR.filter(function (k) { return k !== 'vaco' && k !== 'tipajus'; });
    var sinAn = regs.filter(function (g) { var t = ((e.suj && e.suj.tipos) || []).filter(function (z) { return z.tipo === g.op.tipo; })[0]; return t && t.documenta && !g.analizado && !L.esPrestamo(g.op.tipo) && g.op.metodo !== 'PC'; });
    var h = '<div class="muted" style="font-size:12px;margin-bottom:8px" id="pq-tabla-nota">Un registro por vinculado y tipo de operaci\u00f3n. Las casillas vac\u00edas no aplican a ese registro. Los porcentajes van sin signo y con 3 decimales. Las casillas 75 (valor del comparable) y 77 (tipo de ajuste de comparabilidad) no se capturan en la maqueta y salen vac\u00edas. Los c\u00f3digos de pa\u00eds son ilustrativos: la tabla de pa\u00edses de la DIAN no est\u00e1 cargada.</div>';
    h += '<div style="overflow:auto;max-height:380px"><table class="dt" id="pq-tabla"><thead><tr><th>53<br><span class="muted" style="font-weight:400">registro</span></th>' + cols.map(function (k) { return '<th title="' + k + '">' + CAS[k] + '<br><span class="muted" style="font-weight:400">' + k + '</span></th>'; }).join('') + '</tr></thead><tbody>';
    h += regs.map(function (g, i) { return '<tr data-f="' + g.fila + '"><td class="ro">' + (i + 1) + '</td>' + cols.map(function (k) { var v = g.at[k]; return '<td class="ro' + (k === 'monto' || k === 'ajuste' || k === 'montoprin' || k === 'saldoprin' ? ' num' : '') + '">' + (v == null || v === '' ? '' : (k === 'monto' || k === 'ajuste' || k === 'montoprin' || k === 'saldoprin') ? M.num(v) : esc(v)) + '</td>'; }).join('') + '</tr>'; }).join('');
    h += '</tbody></table></div>';
    if (sinAn.length) { h += '<div class="note amber" style="margin-top:8px" id="pq-sin-an">' + I('alert') + '<div>' + sinAn.length + ' registro(s) de tipos que superan el tope salen con m\u00e9todo e indicador y <b>sin rango</b> (fila(s) ' + sinAn.map(function (g) { return g.fila; }).join(', ') + '): la maqueta analiza un solo tipo de operaci\u00f3n, el de mayor monto. En el sistema cada tipo documentado lleva su propio an\u00e1lisis.</div></div>'; }
    M.modal('<div class="modal-head"><div><h3>Tabla del formato 1125 (hoja 2)</h3><p>' + regs.length + ' registro(s) \u00b7 lo mismo que lleva el XML, casilla por casilla</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + h + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cerrar</button></div>', 'lg');
    return true;
  };

  /* ================= Revision del archivo XML contra el Anexo T6.3 ================= */
  var XCN = [
    ['X01', 'XML bien formado'], ['X02', 'Codificaci\u00f3n ISO-8859-1'], ['X03', 'Nombre del archivo Dmuisca_ con formato 01125 versi\u00f3n 13'], ['X04', 'Encabezado: formato 1125, versi\u00f3n 13, a\u00f1o y periodo'],
    ['X05', 'Registros en el elemento item, m\u00e1ximo 5.000'], ['X06', 'Tipo y n\u00famero de documento, vinculaci\u00f3n y tipo de operaci\u00f3n en cada registro'],
    ['R1125-01', 'Tipos 61 a 63 con naturaleza (1 o 2) y sin casillas 66 a 86'], ['R1125-02', 'Fuera de 61 a 63 sin naturaleza de la operaci\u00f3n'],
    ['R1125-03', 'Egresos (30 a 58) con costo o deducci\u00f3n SI o NO'], ['R1125-04', 'Egreso no deducible sin casillas 67 a 86'],
    ['R1125-05', 'Pr\u00e9stamos (13 y 42) con principal, saldo y tasa'], ['R1125-06', 'Con PC el indicador va vac\u00edo'], ['R1125-07', 'Con PR, CA o TU el indicador es obligatorio'],
    ['R1125-08', 'Sin tipo de ajuste, margen ajustado igual al margen sin ajuste'], ['R1125-09', 'Valor del comparable sin rango'],
    ['R1125-10', 'Resultado por debajo del rango con ajuste'], ['R1125-11', 'Documento 43 con la serie 444444001; documento 42 con el ID real'],
    ['R1125-12', 'Zona franca (vinculaci\u00f3n 6) con NIT colombiano (31) y pa\u00eds 170'], ['R1125-14', 'Totales del encabezado: registros y valor total'],
    ['X16', 'Porcentajes sin signo y con 3 decimales; enumeraciones del anexo'], ['X15', 'Coincide con la matriz vigente del encargo']
  ];
  M.XC1125 = XCN;
  M.xmlCheck = function (txt, nombre, e) {
    var res = {}, put = function (k, ok, det) { res[k] = { estado: ok === null ? 'No aplica' : ok ? 'Cumple' : 'Incumple', det: det || '' }; };
    var doc = null; try { doc = new DOMParser().parseFromString(txt, 'application/xml'); } catch (x) { doc = null; }
    var bad = !doc || doc.getElementsByTagName('parsererror').length;
    put('X01', !bad, bad ? 'El archivo no es un XML v\u00e1lido' : '');
    put('X02', /^<\?xml[^>]*encoding="ISO-8859-1"/.test(txt), /encoding="([^"]+)"/.test(txt) ? 'Declara ' + txt.match(/encoding="([^"]+)"/)[1] : 'Sin declaraci\u00f3n de codificaci\u00f3n');
    put('X03', /^Dmuisca_0[12]0112513\d{4}\d{8}\.xml$/.test(nombre || ''), nombre || '');
    if (bad) { XCN.slice(3).forEach(function (c) { put(c[0], false, 'No se puede leer: el XML est\u00e1 mal formado'); }); return res; }
    var tag = function (n) { var x = doc.getElementsByTagName(n)[0]; return x ? x.textContent.trim() : ''; };
    put('X04', tag('Formato') === '1125' && tag('Version') === '13' && !!tag('Ano') && !!tag('FecInicial') && !!tag('FecFinal'), 'Formato ' + (tag('Formato') || '?') + ', versi\u00f3n ' + (tag('Version') || '?'));
    var items = [].slice.call(doc.getElementsByTagName('item')), otros = [].slice.call(doc.documentElement.children).filter(function (n) { return n.tagName !== 'Cab' && n.tagName !== 'item'; });
    put('X05', items.length > 0 && items.length <= 5000 && !otros.length, otros.length ? otros.length + ' registro(s) en el elemento ' + otros[0].tagName + ': el anexo pide item' : items.length + ' registro(s) en item');
    var ops = items.map(function (o) { var a = {}; [].slice.call(o.attributes).forEach(function (t) { a[t.name] = t.value; }); return a; });
    var has = function (o, k) { return o[k] != null && o[k] !== ''; }, alguno = function (o, l) { return l.filter(function (k) { return has(o, k); }); };
    function regla(k, aplica, falla, msg) { var ap = ops.filter(aplica); if (!ap.length) { put(k, null, 'Ning\u00fan registro'); return; } var f = ap.filter(falla); put(k, !f.length, f.length ? f.length + ' registro(s): ' + f.slice(0, 4).map(msg).join('; ') : ap.length + ' registro(s) revisados'); }
    var top = function (o) { return +o.top; }, es61 = function (o) { return top(o) >= 61 && top(o) <= 63; }, esE = function (o) { return top(o) >= 30 && top(o) <= 58; };
    regla('X06', function () { return true; }, function (o) { return ['31', '42', '43'].indexOf(o.tdoc) < 0 || !has(o, 'nid') || !(+o.tipvinc >= 1 && +o.tipvinc <= 8) || !(top(o) >= 1 && top(o) <= 63) || !has(o, 'reest') || !has(o, 'accost'); }, function (o) { return esc(o.raz || 'registro') + ' con documento ' + esc(o.tdoc || 'vac\u00edo') + (has(o, 'reest') && has(o, 'accost') ? '' : ' y sin las casillas 87 u 88'); });
    regla('R1125-01', es61, function (o) { return ['1', '2'].indexOf(o.natdeope) < 0 || alguno(o, ['cosdedren'].concat(DE67A86)).length > 0; }, function (o) { return 'tipo ' + o.top + (['1', '2'].indexOf(o.natdeope) < 0 ? ' sin naturaleza' : ' con ' + alguno(o, ['cosdedren'].concat(DE67A86)).join(', ')); });
    regla('R1125-02', function (o) { return !es61(o); }, function (o) { return has(o, 'natdeope'); }, function (o) { return 'tipo ' + o.top + ' con naturaleza'; });
    regla('R1125-03', esE, function (o) { return o.cosdedren !== 'SI' && o.cosdedren !== 'NO'; }, function (o) { return 'tipo ' + o.top + ' con cosdedren = ' + esc(has(o, 'cosdedren') ? o.cosdedren : 'vac\u00edo'); });
    regla('R1125-04', function (o) { return o.cosdedren === 'NO'; }, function (o) { return alguno(o, DE67A86).length > 0; }, function (o) { return esc(o.raz) + ' con ' + alguno(o, DE67A86).join(', '); });
    regla('R1125-05', function (o) { return (top(o) === 13 || top(o) === 42) && o.cosdedren !== 'NO'; }, function (o) { return !(+o.montoprin > 0) || !has(o, 'saldoprin') || !(has(o, 'spos') || has(o, 'sneg')); }, function (o) { return 'tipo ' + o.top + ' sin ' + [!(+o.montoprin > 0) ? 'principal' : '', !has(o, 'saldoprin') ? 'saldo' : '', !(has(o, 'spos') || has(o, 'sneg')) ? 'tasa' : ''].filter(Boolean).join(', '); });
    regla('R1125-06', function (o) { return o.met === 'PC'; }, function (o) { return has(o, 'indrent'); }, function (o) { return esc(o.raz) + ' con indicador ' + esc(o.indrent); });
    regla('R1125-07', function (o) { return ['PR', 'CA', 'TU'].indexOf(o.met) >= 0; }, function (o) { return !has(o, 'indrent'); }, function (o) { return esc(o.raz) + ' sin indicador'; });
    regla('R1125-08', function (o) { return !has(o, 'tipajus') && (has(o, 'spos') || has(o, 'sneg') || has(o, 'apos') || has(o, 'aneg')); }, function (o) { return (o.spos || '') !== (o.apos || '') || (o.sneg || '') !== (o.aneg || ''); }, function (o) { return esc(o.raz) + ' con 73/74 distintos de 71/72'; });
    regla('R1125-09', function (o) { return has(o, 'vaco'); }, function (o) { return alguno(o, ['tiprang', 'liminp', 'med', 'limsup', 'liminn', 'medn', 'limsun']).length > 0; }, function (o) { return esc(o.raz) + ' con valor del comparable y rango'; });
    var val = function (o, p, n) { return has(o, p) ? +o[p] : has(o, n) ? -(+o[n]) : null; };
    regla('R1125-10', function (o) { var i = val(o, 'spos', 'sneg'), lo = val(o, 'liminp', 'liminn'); return has(o, 'tiprang') && i != null && lo != null && i < lo; }, function (o) { return !(+o.ajuste > 0); }, function (o) { return esc(o.raz) + ' por debajo del rango sin ajuste'; });
    var serie = 444444001, ext = {};
    regla('R1125-11', function (o) { return o.tdoc === '43' || o.tdoc === '42'; }, function (o) { var n = +o.nid, enSerie = n >= serie && n < serie + 5000; if (o.tdoc === '42') { return !has(o, 'nid') || enSerie; } if (!enSerie) { return true; } if (ext[n] && ext[n] !== o.raz) { return true; } ext[n] = o.raz; return false; }, function (o) { return esc(o.raz) + ' con documento ' + o.tdoc + ' y n\u00famero ' + esc(o.nid || 'vac\u00edo'); });
    regla('R1125-12', function (o) { return o.tipvinc === '6'; }, function (o) { return o.tdoc !== '31' || o.pais !== '170'; }, function (o) { return esc(o.raz) + ' con documento ' + esc(o.tdoc) + ' y pa\u00eds ' + esc(o.pais); });
    var suma = ops.reduce(function (a, o) { return a + (+o.monto || 0); }, 0), cant = +tag('CantReg'), vt = +tag('ValorTotal');
    put('R1125-14', cant === ops.length && vt === suma, 'CantReg ' + cant + ' frente a ' + ops.length + ' registros; ValorTotal ' + M.money(vt) + ' frente a ' + M.money(suma));
    var PCT = ['spos', 'sneg', 'apos', 'aneg', 'vaco', 'liminp', 'med', 'limsup', 'liminn', 'medn', 'limsun'];
    regla('X16', function () { return true; }, function (o) { return PCT.some(function (k) { return has(o, k) && !/^\d+\.\d{3}$/.test(o[k]); }) || (has(o, 'globseg') && ['1', '2'].indexOf(o.globseg) < 0) || (has(o, 'tiprang') && ['1', '2', '3'].indexOf(o.tiprang) < 0) || (has(o, 'paranlz') && ['1', '2'].indexOf(o.paranlz) < 0) || (has(o, 'reest') && ['SI', 'NO'].indexOf(o.reest) < 0) || (has(o, 'accost') && ['SI', 'NO'].indexOf(o.accost) < 0); }, function (o) { var k = PCT.filter(function (q) { return has(o, q) && !/^\d+\.\d{3}$/.test(o[q]); })[0]; return esc(o.raz) + (k ? ' con ' + k + ' = ' + esc(o[k]) : ' con una enumeraci\u00f3n fuera del anexo'); });
    if (e) {
      var mo = e.operaciones || [], ms = mo.reduce(function (a, o) { return a + (o.monto || 0); }, 0), dif = [];
      if (mo.length !== ops.length) { dif.push('la matriz tiene ' + mo.length + ' operaci\u00f3n(es) y el XML ' + ops.length); }
      if (ms !== suma) { dif.push('la matriz suma ' + M.money(ms) + ' y el XML ' + M.money(suma)); }
      if (String(tag('FecFinal')).slice(0, 4) !== String(e.ag)) { dif.push('el XML es del a\u00f1o ' + String(tag('FecFinal')).slice(0, 4) + ' y el encargo del ' + e.ag); }
      put('X15', !dif.length, dif.length ? dif.join('; ') + '. Regenere el XML desde la matriz.' : mo.length + ' operaci\u00f3n(es) y ' + M.money(ms));
    } else { put('X15', null, 'Sin encargo'); }
    return res;
  };

  /* ================= RN-PT-50: lista de chequeo R1125 sobre la matriz ================= */
  M.r1125 = function (e) {
    var ops = e.operaciones || [], vm = L.validarMatriz(e), out = [];
    function add(n, txt, estado, det) { out.push({ cod: 'R1125-' + n, txt: txt, estado: estado, det: det || '' }); }
    function has(cod, sev) { return vm.filter(function (x) { return x.cod === cod && (!sev || x.sev === sev); }); }
    function filas(l) { return l.map(function (x) { return x.celda; }).join(', '); }
    var x61 = ops.filter(esInfo), con66 = x61.filter(function (o) { return o.ded || o.metodo || o.pli || o.principal; });
    add('01', 'Tipos 61 a 63 con naturaleza (casilla 64) y sin casillas 66 a 86', !x61.length ? 'No aplica' : has('R1125-01').length || con66.length ? 'Incumple' : 'Cumple', !x61.length ? 'No hay tipos 61 a 63' : has('R1125-01').length ? 'Sin naturaleza: ' + filas(has('R1125-01')) : con66.length ? 'Fila(s) ' + con66.map(function (o) { return ops.indexOf(o) + 2; }).join(', ') + ' con datos de las casillas 66 a 86' : x61.length + ' registro(s) con naturaleza');
    add('02', 'Naturaleza de la operaci\u00f3n solo en tipos 61 a 63', has('R1125-02').length ? 'Incumple' : 'Cumple', has('R1125-02').length ? filas(has('R1125-02')) : 'Ning\u00fan otro tipo la trae');
    var eg = ops.filter(esEg), egNo = eg.filter(function (o) { return o.ded === 'NO'; });
    add('03', 'Egresos (30 a 58) con costo o deducci\u00f3n solicitado en renta: SI o NO (casilla 66)', !eg.length ? 'No aplica' : has('R1125-03').length ? 'Incumple' : 'Cumple', !eg.length ? 'Sin egresos' : has('R1125-03').length ? 'Sin responder: ' + filas(has('R1125-03')) : (eg.length - egNo.length) + ' con SI y ' + egNo.length + ' con NO');
    add('04', 'Egreso no deducible sin datos en 67 a 86', !egNo.length ? 'No aplica' : has('R1125-04').length ? 'Incumple' : 'Cumple', !egNo.length ? 'No hay egresos con NO' : has('R1125-04').length ? 'Con m\u00e9todo o indicador: ' + filas(has('R1125-04')) : egNo.length + ' egreso(s) con NO, sin m\u00e9todo ni indicador');
    var pr = ops.filter(function (o) { return L.esPrestamo(o.tipo); });
    add('05', 'Pr\u00e9stamos (13 y 42) con principal, saldo y tasa; el monto es el inter\u00e9s', !pr.length ? 'No aplica' : has('R1125-05', 'A').length ? 'Incumple' : has('R1125-05', 'B').length ? 'Revisar' : 'Cumple', has('R1125-05').map(function (x) { return x.celda + ' ' + x.txt; }).join(' ') || (pr.length ? pr.length + ' pr\u00e9stamo(s) completos' : 'Sin pr\u00e9stamos'));
    add('06', 'Con PC el indicador (PLI) va vac\u00edo (RN-PT-64)', has('R1125-06').length ? 'Incumple' : 'Cumple', filas(has('R1125-06')));
    add('07', 'Con PR, CA o TU el indicador es obligatorio (RN-PT-64)', has('R1125-07').length ? 'Incumple' : 'Cumple', filas(has('R1125-07')));
    add('08', 'Sin ajustes de comparabilidad, 73 y 74 iguales a 71 y 72', 'No evaluada', 'La maqueta no captura ajustes de comparabilidad (casilla 77): el XML repite 71 y 72 en 73 y 74');
    add('09', 'Valor del comparable (casilla 75) excluye el rango (78 a 84)', 'No evaluada', 'La maqueta no captura el valor de un comparable \u00fanico');
    var aj = e.alcance && e.alcance.IL ? M.ajusteDe(e) : null;
    add('10', 'Resultado fuera del rango con el ajuste a la mediana confirmado (casilla 86)', !aj ? 'No aplica' : aj.dentro ? 'Cumple' : aj.monto == null ? 'Incumple' : 'Cumple', !aj ? 'Sin rango o sin indicador de la parte analizada' : aj.dentro ? 'Dentro del rango: sin ajuste' : aj.monto == null ? 'Fuera del rango y el ajuste est\u00e1 sin confirmar (pesta\u00f1a An\u00e1lisis)' : aj.lado === 'sobre' ? 'Por encima del rango: decisi\u00f3n documentada, ajuste ' + M.money(aj.monto) : 'Ajuste confirmado de ' + M.money(aj.monto));
    var conOps = (e.vinculados || []).filter(function (v) { return ops.some(function (o) { return o.vinculadoId === v.id; }); }), ext = conOps.filter(function (v) { return +v.tipoVinc !== 6; });
    var sinNada = ext.filter(function (v) { return !v.taxId && !v.sinId; }), con43 = ext.filter(function (v) { return !v.taxId && v.sinId; });
    add('11', 'Con identificaci\u00f3n fiscal, documento 42; sin ella, documento 43 con la serie 444444001', sinNada.length ? 'Incumple' : ext.length ? 'Cumple' : 'No aplica', sinNada.length ? sinNada.map(function (v) { return v.nombre; }).join(', ') + ' sin Tax ID y sin declarar que no lo tiene' : !ext.length ? 'Sin vinculados del exterior' : (ext.length - con43.length) + ' con documento 42' + (con43.length ? ' y ' + con43.map(function (v) { return v.nombre + ' con 43 y el n\u00famero ' + M.sinIdSerie(e, v); }).join(', ') : ''));
    var zf = (e.vinculados || []).filter(function (v) { return +v.tipoVinc === 6; }), zfMal = zf.filter(function (v) { return !/^Colombia/.test(v.pais) || String(v.taxId || '').split('-')[0].replace(/\D/g, '').length < 9; });
    add('12', 'Vinculado de zona franca (vinculaci\u00f3n 6) con NIT (documento 31) y pa\u00eds Colombia', !zf.length ? 'No aplica' : zfMal.length ? 'Incumple' : 'Cumple', zfMal.length ? zfMal.map(function (v) { return v.nombre + ' en ' + v.pais + ' con ' + (v.taxId || 'sin NIT'); }).join(', ') : zf.length ? zf.length + ' vinculado(s) de zona franca con NIT' : 'Sin vinculados de zona franca');
    var bajo = ((e.suj && e.suj.tipos) || []).filter(function (t) { return !t.documenta; });
    add('13', 'Tipos bajo el umbral: 69 a 86 no son obligatorias', 'Informativa', bajo.length + ' tipo(s) bajo el tope: se declaran sin rango ni ajuste');
    add('14', 'Totales de las casillas 27 a 33 iguales a las sumas de la hoja 2', 'Informativa', 'El sistema los suma de la misma matriz; la revisi\u00f3n del archivo XML s\u00ed compara registros y valor total');
    var cj = e.doc && e.doc.nodos && e.doc.nodos['3.2'] && e.doc.nodos['3.2'].met ? M.cotejo(e) : null;
    add('15', 'Cotejo del informe local con la DI: m\u00e9todo, indicador, rango, monto, vinculaci\u00f3n y deducibilidad', cj === null ? 'No aplica' : cj.length ? 'Revisar' : 'Cumple', cj === null ? 'El informe a\u00fan no tiene el 3.2 redactado' : cj.length ? cj.map(function (x) { return 'fila ' + x.fila + ' ' + x.campo + ': DI ' + x.di + ' / IL ' + x.al; }).join('; ') : 'Sin diferencias');
    var c87 = M.cas87(e).v, c88 = M.cas88(e);
    out.push({ cod: 'R1125-87/88', txt: 'Reestructuraci\u00f3n y acuerdo de costos compartidos respondidos (obligatorios en cada registro)', estado: c87 && c88 ? 'Cumple' : 'Incumple', det: c87 && c88 ? 'Reestructuraci\u00f3n ' + c87 + '; costos compartidos ' + c88 : 'Falta responder ' + [c87 ? '' : 'la casilla 87', c88 ? '' : 'la casilla 88'].filter(Boolean).join(' y ') + ' (pesta\u00f1a Matriz)' });
    return out;
  };

  /* ================= Cotejo del informe local con la declaracion (RN-PT-87) ================= */
  function rTxt(r) { return r ? M.num(r.q1, 2) + ' ; ' + M.num(r.med, 2) + ' ; ' + M.num(r.q3, 2) : 'sin rango'; }
  M.cotSnap = function (e) {
    var t = M.tipoAnalizado(e), regs = (e.operaciones || []).filter(function (o) { return o.tipo === t; });
    return { tipo: t, monto: regs.reduce(function (a, o) { return a + (o.monto || 0); }, 0), vinc: regs.map(function (o) { var v = vincDe(e, o); return v ? v.tipoVinc : '-'; }).join(', '), ded: regs.map(function (o) { return o.ded || '-'; }).join(', ') };
  };
  M.cotRango = function (e) { return rTxt(rangoDe(e)); };
  M.cotejo = function (e) {
    var o = M.opPrincipal(e), n = e.doc && e.doc.nodos['3.2'];
    if (!o || !n || !n.met) { return []; }
    var fila = e.operaciones.indexOf(o) + 2, out = [];
    if (o.metodo !== n.met) { out.push({ fila: fila, campo: 'm\u00e9todo', di: o.metodo || '-', al: n.met }); }
    if ((o.pli || '') !== (n.pli || '') && o.metodo !== 'PC') { out.push({ fila: fila, campo: 'indicador', di: o.pli || '-', al: n.pli }); }
    if (n.cot) {
      var s = n.cot, a = M.cotSnap(e);
      if (s.tipo !== a.tipo) { out.push({ fila: fila, campo: 'tipo de operaci\u00f3n analizado', di: a.tipo || '-', al: s.tipo || '-' }); }
      else {
        if (s.monto !== a.monto) { out.push({ fila: fila, campo: 'monto del tipo analizado', di: M.money(a.monto), al: M.money(s.monto) }); }
        if (s.vinc !== a.vinc) { out.push({ fila: fila, campo: 'tipo de vinculaci\u00f3n', di: a.vinc, al: s.vinc }); }
        if (s.ded !== a.ded) { out.push({ fila: fila, campo: 'deducibilidad', di: a.ded, al: s.ded }); }
      }
    }
    var act = M.cotRango(e);
    Object.keys(e.doc.nodos).some(function (c) { var x = e.doc.nodos[c]; if (x && x.cotR && x.cotR !== act) { out.push({ fila: fila, campo: 'rango (secci\u00f3n ' + c + ')', di: act, al: x.cotR }); return true; } return false; });
    return out;
  };
  /* Al generar el paquete queda la foto de la tabla, para ver que se entrego */
  var pqOrig = ACT.fPaquete;
  ACT.fPaquete = function (el) {
    var e = F.e, r = pqOrig(el);
    if (r && e.paquete && e.paquete.estado === 'Generado') { e.paquete.xml = M.xmlNombre(e); M.persist(); }
    return r;
  };
})();
