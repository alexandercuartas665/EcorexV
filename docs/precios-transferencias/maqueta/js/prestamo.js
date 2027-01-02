/* prestamo.js - Analisis propio del prestamo (auditoria de cabo a rabo, S6-06).
   Un prestamo cuyo tipo (13 o 42) supera el tope de documentacion lleva su propio analisis:
   metodo PC sobre la tasa de interes, con los factores de comparabilidad del ET 260-4 num. 1 lit. a
   (principal, plazo, calificacion de riesgo, garantia, solvencia del deudor y tasa).
   Decision del usuario (2026-12-22): si la tasa pactada queda fuera del rango el sistema SOLO AVISA.
   No calcula ajuste: exige que una persona escriba el sustento antes de confirmar y lo muestra en la emision.
   Propuesta de la maqueta, por validar con la firma: la fuente de las tasas y la forma del sustento. */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON, F = M.F, $ = M.$;
  'prF prImp prTog prConf'.split(' ').forEach(function (k) { M.ROL_ACC[k] = ['T-DOC', 'T-GER']; });
  var CALIF = ['AAA a A', 'BBB', 'BB', 'B o inferior', 'Sin calificaci\u00f3n'];
  var BASE = [['Cr\u00e9dito comparable Uno', 4.9], ['Cr\u00e9dito comparable Dos', 5.4], ['Cr\u00e9dito comparable Tres', 5.8], ['Cr\u00e9dito comparable Cuatro', 6.1], ['Cr\u00e9dito comparable Cinco', 6.5], ['Cr\u00e9dito comparable Seis', 6.9], ['Cr\u00e9dito comparable Siete', 7.3], ['Cr\u00e9dito comparable Ocho', 7.8]];
  var NORMA = 'Estatuto Tributario, art. 260-4, num. 1, lit. a';
  function esc(s) { return h(String(s == null ? '' : s)); }
  function pct(v) { return M.num(v, 2); }
  function vinc(e, o) { var v = (e.vinculados || []).filter(function (x) { return x.id === o.vinculadoId; })[0]; return v ? v.nombre : 'el vinculado'; }
  function loans(e) { return (e.operaciones || []).filter(function (o) { return L.esPrestamo(o.tipo); }); }
  function docTipos(e) { var s = L.sujecion(e); return (s.obligaciones && s.obligaciones.IL && s.obligaciones.IL.tipos) || []; }
  /* Los prestamos que llevan analisis: los de un tipo que supera el tope de documentacion */
  M.prestDe = function (e) { if (!e || !e.alcance || !e.alcance.IL) { return []; } var t = docTipos(e); return loans(e).filter(function (o) { return t.indexOf(o.tipo) >= 0; }); };
  var VACIO = { tasas: [], calif: '', solv: '', sust: '', conf: null };
  function get(e, o) { return (e.prest && e.prest[o.id]) || VACIO; }
  function st(e, o) { e.prest = e.prest || {}; if (!e.prest[o.id]) { e.prest[o.id] = { tasas: [], calif: '', solv: '', sust: '', conf: null }; } return e.prest[o.id]; }
  function acc(p) { return p.tasas.filter(function (t) { return t.estado === 'Aceptado'; }); }
  function sig(o, p) { return [o.tasa, o.principal, p.calif, p.solv, p.sust, acc(p).map(function (t) { return t.id + ':' + t.valor; }).join(',')].join('|'); }
  function rTxt(r) { return '[' + pct(r.q1) + ' ; ' + pct(r.q3) + ']'; }

  /* Estado del analisis de un prestamo: lo calcula el sistema; la confirmacion es de una persona */
  M.prestEstado = function (e, o) {
    var p = get(e, o), a = acc(p), r = L.rango(a.map(function (t) { return t.valor; })), sf = a.filter(function (t) { return !t.fuente || !t.consulta; }), nom = vinc(e, o);
    var x = { p: p, r: r, n: a.length, tasa: o.tasa, falta: null, dentro: null, conf: p.conf, viejo: false, ok: false };
    if (o.tasa == null || isNaN(o.tasa)) { x.falta = 'falta la tasa pactada en la matriz'; }
    else if (a.length < 2 || !r) { x.falta = 'sin tasas comparables aceptadas para calcular el rango'; }
    else if (sf.length) { x.falta = 'tasas comparables sin fuente o sin fecha de consulta (RN-PT-65)'; }
    if (!x.falta) { x.dentro = o.tasa >= r.q1 && o.tasa <= r.q3; }
    x.viejo = !!p.conf && p.conf.sig !== sig(o, p);
    x.ok = !x.falta && !!p.conf && !x.viejo;
    x.k = x.falta ? 'sin' : x.viejo ? 'viejo' : !p.conf ? 'porconf' : x.dentro ? 'dentro' : 'fuera';
    x.pill = { sin: ['t-amber', 'Incompleto'], viejo: ['t-rose', 'Desactualizado'], porconf: [x.dentro ? 't-amber' : 't-rose', x.dentro ? 'Por confirmar' : 'Fuera del rango: sin sustento confirmado'], dentro: ['t-green', 'Confirmado \u00b7 dentro del rango'], fuera: ['t-violet', 'Confirmado \u00b7 fuera del rango, con sustento'] }[x.k];
    var cab = 'Pr\u00e9stamo con ' + nom + ': ';
    x.motivo = cab + (x.k === 'sin' ? x.falta
      : x.k === 'viejo' ? 'el an\u00e1lisis confirmado qued\u00f3 desactualizado (cambi\u00f3 la tasa, el principal, un factor o las tasas comparables); hay que confirmarlo de nuevo'
        : x.k === 'porconf' ? (x.dentro ? 'tasa ' + pct(o.tasa) + ' % dentro del rango ' + rTxt(r) + '; falta que una persona confirme el an\u00e1lisis' : 'tasa ' + pct(o.tasa) + ' % FUERA del rango ' + rTxt(r) + '; falta el sustento y la confirmaci\u00f3n de una persona')
          : x.k === 'dentro' ? 'tasa ' + pct(o.tasa) + ' % dentro del rango ' + rTxt(r) + ' de ' + x.n + ' tasas comparables; confirmado por ' + M.user(p.conf.por).nombre
            : 'tasa ' + pct(o.tasa) + ' % FUERA del rango ' + rTxt(r) + '; el sistema no calcula ajuste. Sustento de ' + M.user(p.conf.por).nombre + ': "' + p.conf.sust + '"');
    return x;
  };

  /* Chequeo automatico V-PRE: solo existe si hay un prestamo que se documenta */
  var chO = M.chequeos;
  M.chequeos = function (e) {
    var c = chO(e), ls = M.prestDe(e);
    if (ls.length) {
      var es = ls.map(function (o) { return M.prestEstado(e, o); }), mal = es.filter(function (x) { return !x.ok; });
      c.push({ id: 'V-PRE', n: 'An\u00e1lisis del pr\u00e9stamo', ok: !mal.length, motivo: (mal.length ? mal : es).map(function (x) { return x.motivo; }).join(' \u00b7 ') });
    }
    return c;
  };

  /* Si algo cambia despues de confirmar, el analisis y las secciones del documento que lo citan quedan desactualizados */
  function sync(e, motivo) {
    var n = 0;
    M.prestDe(e).forEach(function (o) {
      var p = get(e, o); if (!p.conf) { return; }
      if (p.conf.sig === sig(o, p)) { p.conf.viejo = false; return; }
      if (!p.conf.viejo) { p.conf.viejo = true; n++; M.log(e, 'RN-PT-81: el an\u00e1lisis del pr\u00e9stamo con ' + vinc(e, o) + ' queda Desactualizado porque ' + motivo + '; hay que confirmarlo de nuevo'); }
    });
    if (n) { M.marcarDesact(e, 'prest', motivo); }
    return n;
  }
  M.prestSync = sync;
  var opO = ON.op;
  ON.op = function (el) { var r = opO(el); if (F.e && sync(F.e, 'cambi\u00f3 el pr\u00e9stamo en la matriz')) { M.refreshFicha(); } return r; };

  /* Lo que el informe local dice del prestamo (capitulos 3.2, 3.10 y 4) */
  M.prestDoc = function (e, c) {
    if (['3.2', '3.10', '4'].indexOf(c) < 0) { return ''; }
    var ta = M.tipoAnalizado ? M.tipoAnalizado(e) : null;
    return M.prestDe(e).map(function (o, i) {
      var x = M.prestEstado(e, o), k = x.p.conf, nom = vinc(e, o);
      if (c === '3.2') { return (i ? '' : ' Ese m\u00e9todo y ese descarte corresponden a ' + (ta ? L.tipoTxt(ta).toLowerCase() : 'la operaci\u00f3n principal') + '.') + ' El pr\u00e9stamo con ' + nom + ' se analiza aparte, con el m\u00e9todo PC (' + L.METODOS.PC + ') sobre la tasa de inter\u00e9s y los factores de comparabilidad del art\u00edculo 260-4, numeral 1, literal a, del Estatuto Tributario: principal, plazo, calificaci\u00f3n de riesgo, garant\u00eda, solvencia del deudor y tasa.'; }
      if (!x.ok) { return ' El an\u00e1lisis de la tasa del pr\u00e9stamo con ' + nom + ' est\u00e1 sin confirmar.'; }
      if (c === '3.10') { return ' La tasa pactada del pr\u00e9stamo con ' + nom + ' (' + pct(k.tasa) + ' % E.A.) ' + (k.dentro ? 'est\u00e1 dentro del' : 'est\u00e1 fuera del') + ' rango intercuartil de ' + k.n + ' tasas comparables [' + pct(k.q1) + ' % ; ' + pct(k.q3) + ' %], con mediana ' + pct(k.med) + ' %.' + (k.dentro ? '' : ' Sustento: ' + k.sust.replace(/\.+$/, '') + '.'); }
      return ' La tasa del pr\u00e9stamo con ' + nom + (k.dentro ? ' est\u00e1 dentro de su rango de tasas comparables.' : ' est\u00e1 fuera de su rango de tasas comparables; el sustento consta en el cap\u00edtulo 3.10.');
    }).join('');
  };

  /* ---------------- Pantalla: bloque en Ficha > Analisis ---------------- */
  function rngHtml(r, tasa) {
    var lo = Math.min(r.min, tasa) - 0.5, hi = Math.max(r.max, tasa) + 0.5;
    var x = function (v) { return ((v - lo) / (hi - lo) * 100).toFixed(2) + '%'; };
    return '<div class="rng"><div class="axis"></div><div class="iqr" style="left:' + x(r.q1) + ';width:calc(' + x(r.q3) + ' - ' + x(r.q1) + ')"></div>' + r.ordenados.map(function (v) { return '<div class="dot" style="left:' + x(v) + '" title="' + pct(v) + '"></div>'; }).join('') + '<div class="med" style="left:' + x(r.med) + '"></div><div class="me" style="left:' + x(tasa) + '" title="Tasa pactada"></div><div class="lt" style="left:' + x(tasa) + ';color:var(--t-rose)">Tasa pactada ' + pct(tasa) + '%</div><div class="lb" style="left:' + x(r.q1) + '">Q1 ' + pct(r.q1) + '</div><div class="lb" style="left:' + x(r.med) + '">Med ' + pct(r.med) + '</div><div class="lb" style="left:' + x(r.q3) + '">Q3 ' + pct(r.q3) + '</div></div>';
  }
  function f4De(e) { var f = e.forms && e.forms.F4; return f && f.datos && f.estado !== 'Pendiente' && f.estado !== 'No aplica' ? f.datos : null; }
  function garTxt(g) { if (!g) { return ''; } if (typeof g === 'string') { return g; } return (g.length ? g : [g]).map(function (x) { return [x.tipo, x.otorgante ? 'de ' + x.otorgante : '', x.monto ? 'por ' + M.money(Number(x.monto)) : ''].filter(Boolean).join(' '); }).join('; '); }
  function blockHtml(e, o, i) {
    var p = get(e, o), x = M.prestEstado(e, o), s = i ? '-' + (i + 1) : '', d = ' data-oid="' + o.id + '"', ro = !!(e.doc && e.doc.pub), dis = ro ? ' disabled' : '', f4 = f4De(e), nom = vinc(e, o), f4no = !!f4 && f4.prestamos === 'No', gar = f4 && !f4no ? garTxt(f4.garantias) : '', sinF4 = f4no ? 'El F4 dice que no hay pr\u00e9stamos' : 'Falta en el F4';
    if (f4no) { f4 = null; }
    var t4 = f4 && f4.tasaRef != null && f4.tasaRef !== '' ? Number(String(f4.tasaRef).replace(',', '.')) : null, dif = t4 != null && o.tasa != null && Math.abs(t4 - o.tasa) > 0.0001;
    function fila(n, v, de, bad) { return '<tr><td class="ro">' + n + '</td><td class="ro' + (bad ? ' cell-bad' : '') + '">' + v + '</td><td class="ro muted">' + de + '</td></tr>'; }
    var html = '<div class="sec full" id="pr-sec' + s + '"' + d + '><div class="sec-h">' + I('scale') + '<h5>An\u00e1lisis del pr\u00e9stamo \u00b7 ' + esc(L.tipoTxt(o.tipo)) + ' con ' + esc(nom) + '</h5><span class="sp"></span><span class="pill ' + x.pill[0] + '" id="pr-st' + s + '">' + x.pill[1] + '</span></div>';
    html += '<div class="src-box" id="pr-norma' + s + '">El pr\u00e9stamo lleva su propio an\u00e1lisis: m\u00e9todo <b>PC</b> (' + esc(L.METODOS.PC) + ') sobre la <b>tasa de inter\u00e9s</b>; no usa el indicador del F-C3. Los factores de comparabilidad son los del ' + NORMA + '. Si no se cumplen, la norma trata los intereses como dividendos (no deducibles): esa conclusi\u00f3n es del asesor, el sistema solo avisa. <b>Propuesta de la maqueta, por validar con la firma:</b> la fuente de las tasas comparables y la forma del sustento cuando la tasa queda fuera del rango.</div>';
    html += '<table class="dt" id="pr-fact' + s + '" style="margin-top:10px"><thead><tr><th>Factor de comparabilidad</th><th>Valor</th><th>De d\u00f3nde sale</th></tr></thead><tbody>';
    html += fila('Principal', o.principal > 0 ? M.money(o.principal) : 'Falta', 'Matriz, columna E', !(o.principal > 0));
    html += fila('Tasa pactada', o.tasa == null ? 'Falta' : pct(o.tasa) + ' % E.A.' + (dif ? ' \u00b7 el F4 del cliente dice ' + pct(t4) + ' %' : ''), 'Matriz, columna F' + (t4 != null && !dif ? ' (coincide con el F4)' : ''), o.tasa == null || dif);
    html += fila('Plazo', f4 && f4.plazo ? esc(f4.plazo) + ' meses' : sinF4, 'F4 del cliente, bloque 2', !(f4 && f4.plazo));
    html += fila('Garant\u00eda', gar ? esc(gar) : f4 && f4.garantias ? 'Sin garant\u00edas' : sinF4, 'F4 del cliente, bloque 5', !f4);
    html += '<tr><td class="ro">Calificaci\u00f3n de riesgo del deudor</td><td><select class="in" id="pr-calif' + s + '"' + d + ' data-on="change:prF" data-f="calif"' + dis + '><option value="">\u2014</option>' + CALIF.map(function (k) { return '<option' + (k === p.calif ? ' selected' : '') + '>' + k + '</option>'; }).join('') + '</select></td><td class="ro muted">La registra el documentador</td></tr>';
    html += '<tr><td class="ro">Solvencia del deudor</td><td><input class="in" id="pr-solv' + s + '"' + d + ' data-on="change:prF" data-f="solv" value="' + esc(p.solv) + '" placeholder="Ej.: patrimonio positivo; deuda sobre patrimonio de 1,2"' + dis + '></td><td class="ro muted">La registra el documentador</td></tr>';
    html += '</tbody></table>';
    html += '<div class="sec-h" style="margin-top:14px">' + I('table') + '<h5>Tasas comparables (' + x.n + ' aceptadas)</h5><span class="sp"></span>' + (ro ? '' : '<button class="btn btn-sm" data-act="prImp" id="pr-imp' + s + '"' + d + '>' + I('upload') + 'Cargar una b\u00fasqueda</button>') + '</div>';
    html += '<table class="dt" id="pr-tasas' + s + '"><thead><tr><th>Operaci\u00f3n comparable</th><th class="num">Tasa % E.A.</th><th>Fuente</th><th>Fecha de consulta</th><th>Estado</th><th>Motivo de rechazo</th></tr></thead><tbody>';
    if (!p.tasas.length) { html += '<tr><td class="ro muted" colspan="6">Sin tasas comparables: consulte la fuente externa (con la autorizaci\u00f3n C-EXT del encargo).</td></tr>'; }
    p.tasas.forEach(function (t, n) { html += '<tr><td class="ro">' + esc(t.nombre) + '</td><td class="ro num">' + pct(t.valor) + '</td><td class="ro">' + esc(t.fuente) + '</td><td class="ro">' + esc(t.consulta) + '</td><td class="ro"><button class="btn btn-sm ' + (t.estado === 'Aceptado' ? '' : 'btn-danger') + '" data-act="prTog" data-id="' + t.id + '" data-n="' + n + '"' + d + dis + '>' + t.estado + '</button></td><td class="ro muted">' + esc(t.motivo) + '</td></tr>'; });
    html += '</tbody></table>';
    if (x.r && o.tasa != null) {
      var r = x.r;
      html += '<div id="pr-rango' + s + '" style="margin-top:14px"><div class="sec-h">' + I('chart') + '<h5>Rango intercuartil (DUR 1.2.2.2.4.5)</h5></div>' + rngHtml(r, o.tasa);
      html += '<table class="dt" style="margin-top:10px;max-width:420px"><thead><tr><th>Fila fija</th><th class="num">Tasa % E.A.</th></tr></thead><tbody>' + [['M\u00ednimo', r.min], ['Q1', r.q1], ['Mediana', r.med], ['Q3', r.q3], ['M\u00e1ximo', r.max]].map(function (y) { return '<tr><td class="ro">' + y[0] + '</td><td class="ro num">' + pct(y[1]) + '</td></tr>'; }).join('') + '</tbody></table></div>';
      if (x.falta) { html += '<div class="note amber" id="pr-ver' + s + '" style="margin-top:10px">' + I('alert') + '<div>Todav\u00eda no hay veredicto: ' + esc(x.falta) + '.</div></div>'; }
      else if (x.dentro) { html += '<div class="note" id="pr-ver' + s + '" style="margin-top:10px">' + I('check') + '<div>La tasa pactada (<b>' + pct(o.tasa) + ' %</b>) est\u00e1 <b>dentro</b> del rango intercuartil ' + rTxt(r) + '.</div></div>'; }
      else {
        html += '<div class="note red" id="pr-ver' + s + '" style="margin-top:10px">' + I('alert') + '<div>La tasa pactada (<b>' + pct(o.tasa) + ' %</b>) queda <b>fuera</b> del rango intercuartil ' + rTxt(r) + '. El sistema solo avisa: <b>no calcula ajuste</b>. Para confirmar el an\u00e1lisis escriba c\u00f3mo se sustenta la tasa; el socio ver\u00e1 ese sustento antes de aprobar la emisi\u00f3n.</div></div>';
        html += '<div class="fld w6" style="margin-top:8px"><label>Sustento de la tasa fuera del rango <span class="req">*</span></label><textarea class="in" id="pr-sust' + s + '"' + d + ' data-on="change:prF" data-f="sust" placeholder="Obligatorio para confirmar"' + dis + '>' + esc(p.sust) + '</textarea></div>';
      }
    } else { html += '<div class="note amber" id="pr-ver' + s + '" style="margin-top:10px">' + I('alert') + '<div>Todav\u00eda no hay rango: ' + esc(x.falta || 'faltan tasas comparables') + '.</div></div>'; }
    html += '<div style="display:flex;gap:8px;align-items:center;margin-top:10px"><span class="muted" id="pr-quien' + s + '" style="font-size:12px">' + (p.conf ? (x.viejo ? 'Lo confirm\u00f3 ' : 'Confirmado por ') + esc(M.user(p.conf.por).nombre) + ' el ' + M.fd(M.parseIso(p.conf.f)) + (x.viejo ? ', pero algo cambi\u00f3 despu\u00e9s: hay que confirmarlo de nuevo' : '') : 'Nadie ha confirmado este an\u00e1lisis') + '</span><span style="flex:1"></span>' + (ro || x.ok ? '' : '<button class="btn btn-sm btn-primary" data-act="prConf" id="pr-conf' + s + '"' + d + '>' + I('check') + (p.conf ? 'Confirmar de nuevo el an\u00e1lisis del pr\u00e9stamo' : 'Confirmar el an\u00e1lisis del pr\u00e9stamo') + '</button>') + '</div></div>';
    return html;
  }
  function naHtml(e, o) {
    var p = L.param(e.ag), u = o.principal > 0 ? L.uvt(o.principal, e.ag) : null;
    return '<div class="note" id="pr-na" style="margin:0">' + I('alert') + '<div>' + (u == null ? 'Al pr\u00e9stamo con ' + esc(vinc(e, o)) + ' le falta el principal: sin ese dato no se sabe si lleva an\u00e1lisis de tasa (RN-PT-12).'
      : 'El pr\u00e9stamo con ' + esc(vinc(e, o)) + ' (principal ' + M.money(o.principal) + ', ' + M.num(u) + ' UVT) no hace que su tipo supere el tope de documentaci\u00f3n' + (p ? ' (' + M.num(p.topeTipo) + ' UVT por tipo)' : '') + ': se declara sin documentar y no lleva an\u00e1lisis de tasa. Si el principal sube sobre el tope, aqu\u00ed aparece su an\u00e1lisis.') + '</div></div>';
  }
  /* Panel lateral: la tasa fuera del rango queda a la vista de quien aprueba la emision */
  function injSide(e) {
    var ch = $('#f-side [data-chk="V-PRE"]'); if (!ch || $('#emi-pr')) { return; }
    var fu = M.prestDe(e).map(function (o) { return { o: o, x: M.prestEstado(e, o) }; }).filter(function (y) { return !y.x.falta && y.x.dentro === false; });
    if (!fu.length) { return; }
    var gl = ch.closest('.gate-l'), h6 = gl && gl.previousElementSibling; if (!h6) { return; }
    h6.insertAdjacentHTML('beforebegin', fu.map(function (y, i) {
      var k = y.x.ok ? y.x.p.conf : null;
      return '<div class="note ' + (k ? 'amber' : 'red') + '"' + (i ? '' : ' id="emi-pr"') + ' style="margin:8px 0">' + I('alert') + '<div><b>Pr\u00e9stamo con ' + esc(vinc(e, y.o)) + ': tasa fuera del rango.</b> La tasa pactada (' + pct(y.o.tasa) + ' %) queda fuera del rango ' + rTxt(y.x.r) + ' de tasas comparables. El sistema no calcula ajuste. ' +
        (k ? 'Sustento de ' + esc(M.user(k.por).nombre) + ' el ' + M.fd(M.parseIso(k.f)) + ': \u00ab' + esc(k.sust) + '\u00bb. Quien aprueba la emisi\u00f3n la aprueba con este sustento a la vista.' : 'Nadie ha confirmado el sustento: la emisi\u00f3n no se puede aprobar.') + '</div></div>';
    }).join(''));
  }
  function inject() {
    var e = F.e; if (!e || M.ME.cara === 'cliente' || !e.alcance || !e.alcance.IL) { return; }
    injSide(e);
    if (F.tab !== 'analisis') { return; }
    var grid = $('#f-body .sec-grid'); if (!grid || $('#pr-sec') || $('#pr-na')) { return; }
    var ls = loans(e), doc = M.prestDe(e), html = '';
    doc.forEach(function (o, i) { html += blockHtml(e, o, i); });
    ls.filter(function (o) { return doc.indexOf(o) < 0; }).forEach(function (o, i) { if (!i) { html += naHtml(e, o); } });
    if (!html) { return; }
    grid.insertAdjacentHTML('beforeend', html);
    var at = $('#an-atajo div'); if (at && doc.length && !$('#pr-atajo')) { at.insertAdjacentHTML('beforeend', ' <span id="pr-atajo">El pr\u00e9stamo lleva su propio an\u00e1lisis, al final de esta pesta\u00f1a.</span>'); }
  }
  var rfO = M.refreshFicha; M.refreshFicha = function () { rfO(); try { inject(); } catch (x) { if (window.console) { console.warn('prestamo.js', x); } } };
  var ftO = ACT.fTab; ACT.fTab = function (el) { var r = ftO(el); try { inject(); } catch (x) { if (window.console) { console.warn('prestamo.js', x); } } return r; };
  var rbO = M.renderFichaBody; M.renderFichaBody = function () { rbO(); try { inject(); } catch (x) { if (window.console) { console.warn('prestamo.js', x); } } };

  /* ---------------- Acciones ---------------- */
  function opDe(el) { var id = el.getAttribute('data-oid'); return F.e.operaciones.filter(function (o) { return o.id === id; })[0]; }
  function no(e, t) { F.prBloq = (F.prBloq || 0) + 1; M.toast(t); M.log(e, 'Intento bloqueado: ' + t); M.persist(); return false; }
  var CAMPO = { calif: 'calificaci\u00f3n de riesgo del deudor', solv: 'solvencia del deudor', sust: 'sustento de la tasa fuera del rango' };
  ON.prF = function (el) {
    var e = F.e, o = opDe(el); if (!o) { return; }
    var p = st(e, o), f = el.getAttribute('data-f');
    p[f] = el.value; M.log(e, 'An\u00e1lisis del pr\u00e9stamo con ' + vinc(e, o) + ': ' + CAMPO[f] + ' = ' + el.value);
    sync(e, 'cambi\u00f3 un dato del an\u00e1lisis del pr\u00e9stamo'); M.refreshFicha();
  };
  /* Cargar las tasas de la fuente externa: exige la autorizacion C-EXT del encargo */
  function cargar(e, o) {
    var gx = M.gateExt(e), aut = gx.estado === 'Aprobada';
    if (M.opcion(e.ag, 'ConsultaAntesDeCargar') && !aut) { return { no: 'Consulta externa sin autorizar (C-EXT): p\u00eddala en esta pesta\u00f1a; la deciden el socio o el gerente' }; }
    var p = st(e, o);
    if (p.tasas.some(function (t) { return t.base; })) { return { ya: true }; }
    p.tasas = p.tasas.concat(BASE.map(function (c) { return { id: M.uid('tz'), nombre: c[0], valor: c[1], fuente: 'Base de tasas de ejemplo', consulta: M.iso(M.TODAY), estado: 'Aceptado', motivo: '', base: true }; }));
    if (aut) { e.ext.usada = M.iso(M.TODAY); }
    var rc = M.addExp ? M.addExp(e, 'consulta-tasas-prestamo-' + M.iso(M.TODAY) + '.pdf', '0,1 MB') : null;
    M.log(e, BASE.length + ' tasas comparables cargadas de la fuente externa por ' + M.ME.nombre + ' para el pr\u00e9stamo con ' + vinc(e, o) + ', con fuente y fecha de consulta ' + M.fd(M.TODAY) + (aut ? ', bajo la autorizaci\u00f3n C-EXT de ' + M.user(e.ext.por).nombre : ', sin autorizaci\u00f3n C-EXT: los par\u00e1metros del AG ' + e.ag + ' no la exigen') + (rc ? '; el resultado de la consulta queda en el expediente como ' + rc.ri : ''));
    sync(e, 'se cargaron tasas comparables del pr\u00e9stamo');
    return { rc: rc };
  }
  M.prestCargar = cargar;
  ACT.prImp = function (el) {
    var e = F.e, o = opDe(el); if (!o) { return false; }
    var r = cargar(e, o);
    if (r.no) { return no(e, r.no); }
    if (r.ya) { M.toast('Las tasas de la fuente externa ya est\u00e1n cargadas'); return false; }
    M.refreshFicha(); M.toast(BASE.length + ' tasas comparables cargadas con su fuente y fecha de consulta' + (r.rc ? ' \u00b7 consulta guardada como ' + r.rc.ri : '')); return true;
  };
  ACT.prTog = function (el) {
    var e = F.e, o = opDe(el); if (!o) { return; }
    var p = st(e, o), t = p.tasas.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0]; if (!t) { return; }
    if (t.estado === 'Aceptado') {
      M.promptModal('Rechazar tasa comparable', 'Motivo del rechazo (queda en la bit\u00e1cora)', 'Plazo o riesgo no comparables', function (m) {
        if (!(m || '').trim()) { no(e, 'Escriba el motivo para rechazar la tasa comparable'); return; }
        t.estado = 'Rechazado'; t.motivo = m; t.hist = (t.hist || []).concat([{ a: 'Rechazado', m: m, f: M.iso(M.TODAY), u: M.ME.id }]);
        M.log(e, 'Tasa comparable ' + t.nombre + ' rechazada en el an\u00e1lisis del pr\u00e9stamo: ' + m); sync(e, 'se rechaz\u00f3 la tasa comparable ' + t.nombre); M.refreshFicha();
      });
    } else {
      M.promptModal('Restaurar tasa comparable', 'Motivo de la restauraci\u00f3n (queda en el historial)', '', function (m) {
        if (!(m || '').trim()) { no(e, 'Escriba el motivo para restaurar la tasa comparable'); return; }
        t.estado = 'Aceptado'; t.motivo = ''; t.hist = (t.hist || []).concat([{ a: 'Restaurado', m: m, f: M.iso(M.TODAY), u: M.ME.id }]);
        M.log(e, 'Tasa comparable ' + t.nombre + ' RESTAURADA en el an\u00e1lisis del pr\u00e9stamo (RN-PT-109): ' + m); sync(e, 'se restaur\u00f3 la tasa comparable ' + t.nombre); M.refreshFicha();
      });
    }
  };
  /* Confirmar: lo hace una persona; fuera del rango exige el sustento y nunca calcula ajuste */
  function confirmar(e, o) {
    var p = st(e, o), x = M.prestEstado(e, o), nom = vinc(e, o), fl = [];
    if (x.falta) { return { no: 'No se puede confirmar el an\u00e1lisis del pr\u00e9stamo: ' + x.falta }; }
    if (!p.calif) { fl.push('la calificaci\u00f3n de riesgo'); }
    if (!(p.solv || '').trim()) { fl.push('la solvencia del deudor'); }
    if (fl.length) { return { no: 'Faltan factores de comparabilidad del pr\u00e9stamo: ' + fl.join(' y ') + ' (' + NORMA + ')' }; }
    if (!x.dentro && !(p.sust || '').trim()) { return { no: 'La tasa pactada (' + pct(o.tasa) + ' %) queda fuera del rango ' + rTxt(x.r) + ': escriba c\u00f3mo se sustenta antes de confirmar. El sistema no calcula ajuste' }; }
    p.conf = { por: M.ME.id, f: M.iso(M.TODAY), sig: sig(o, p), dentro: x.dentro, tasa: o.tasa, q1: x.r.q1, med: x.r.med, q3: x.r.q3, n: x.n, sust: x.dentro ? '' : p.sust.trim() };
    M.log(e, 'An\u00e1lisis del pr\u00e9stamo con ' + nom + ' confirmado por ' + M.ME.nombre + ': tasa ' + pct(o.tasa) + ' % ' + (x.dentro ? 'dentro' : 'FUERA') + ' del rango ' + rTxt(x.r) + ' de ' + x.n + ' tasas comparables' + (x.dentro ? '' : '; sustento: ' + p.conf.sust + '; el sistema no calcula ajuste'));
    M.marcarDesact(e, 'prest', 'se confirm\u00f3 el an\u00e1lisis del pr\u00e9stamo con ' + nom);
    return { dentro: x.dentro };
  }
  M.prestConfirmar = confirmar;
  ACT.prConf = function (el) {
    var e = F.e, o = opDe(el); if (!o) { return false; }
    var r = confirmar(e, o);
    if (r.no) { return no(e, r.no); }
    M.refreshFicha(); M.toast(r.dentro ? 'An\u00e1lisis del pr\u00e9stamo confirmado: tasa dentro del rango' : 'An\u00e1lisis del pr\u00e9stamo confirmado con sustento: el socio lo ver\u00e1 antes de aprobar la emisi\u00f3n'); return true;
  };
})();
