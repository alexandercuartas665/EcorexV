/* =====================================================================
   MAQUETA Pronosticos - OLA 7: escenarios guardados, armar un modelo con la
   IA y cartera. Todo inventado: la IA de aqui es un guion, no responde de
   verdad.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON, S = M.S, cab = M.cabModal;
  function mill(v) { return '$ ' + M.num(v / 1e6, 1) + ' M'; }

  /* ---------------- Escenarios ---------------- */
  var E = { m: null, v: 0, l: 0, n: 'esp' }, GUA = {};
  var NIV = [['baja', 'Baja'], ['esp', 'Esperada'], ['alta', 'Alta']];
  function corre(m, e) {
    var r = { cost: 0, ya: 0, und: 0 }, f = e.n === 'baja' ? -1 : e.n === 'alta' ? 1 : 0;
    m.items.forEach(function (x) {
      var k = (1 + e.v / 100) * (1 + f * Math.min(40, x.err || m.errProm) / 100); x.crecX = (k - 1) * 100; x.leadX = e.l ? x.lead + e.l : null; M.calcItem(m, x);
      r.cost += x.sug * x.costo; r.und += x.f12 * k; if (x.sem[0] === 'rose') { r.ya++; }
      x.crecX = null; x.leadX = null; M.calcItem(m, x);
    });
    return r;
  }
  function lista(m) { return GUA[m.id] || (GUA[m.id] = [{ nom: 'Si las ventas crecen 20%', v: 20, l: 0, n: 'esp' }, { nom: 'Si el proveedor tarda 15 d\u00edas m\u00e1s', v: 0, l: 15, n: 'esp' }]); }
  function txtE(e) { return [e.v ? 'Ventas ' + M.pctTxt(e.v) : '', e.l ? 'Entrega ' + e.l + ' d\u00edas m\u00e1s' : '', e.n === 'baja' ? 'Demanda baja' : e.n === 'alta' ? 'Demanda alta' : ''].filter(Boolean).join(', ') || 'Sin cambios'; }
  function comp(l, a, b, f) { var d = a ? (b / a - 1) * 100 : 0; return '<div class="es-k"><span>' + l + '</span><b>' + f(b) + '</b><small>Hoy: ' + f(a) + (Math.round(d) ? ', cambia ' + M.pctTxt(d) : '') + '</small></div>'; }
  function vivo(m) { var b = corre(m, { v: 0, l: 0, n: 'esp' }), r = corre(m, E), n = function (v) { return M.num(v); }; M.$('#es-r').innerHTML = comp('Costo de la compra sugerida', b.cost, r.cost, mill) + comp(m.varios.charAt(0).toUpperCase() + m.varios.slice(1) + ' por comprar ya', b.ya, r.ya, n) + comp('Unidades que se vender\u00edan en 12 meses', b.und, r.und, function (v) { return M.corto(v); }); }
  function tablaE(m) {
    var b = corre(m, { v: 0, l: 0, n: 'esp' }), fs = [{ nom: 'Lo que dice hoy el pron\u00f3stico', v: 0, l: 0, n: 'esp', fijo: 1 }].concat(lista(m)).map(function (e, i) { return { e: e, r: corre(m, e), i: i - 1 }; }), mx = Math.max.apply(null, fs.map(function (f) { return f.r.cost; }));
    M.$('#es-t').innerHTML = '<table class="cd-grid hi-c"><thead><tr><th>Escenario</th><th>Qu\u00e9 cambia</th><th class="num">Por comprar ya</th><th>Costo de la compra sugerida</th><th class="num">Contra hoy</th><th></th></tr></thead><tbody>' + fs.map(function (f) { return '<tr' + (f.e.nuevo ? ' class="es-n"' : '') + '><td><b>' + h(f.e.nom) + '</b></td><td>' + (f.e.fijo ? '<span class="muted">Es el punto de partida</span>' : txtE(f.e)) + '</td><td class="num">' + f.r.ya + '</td><td><span class="life" style="min-width:240px"><span class="bar"><i style="width:' + f.r.cost / mx * 100 + '%;background:' + (f.e.fijo ? 'var(--ink-3)' : 'var(--m-mez)') + '"></i></span><b>' + mill(f.r.cost) + '</b></span></td><td class="num">' + (f.e.fijo ? '' : M.pctTxt((f.r.cost / b.cost - 1) * 100)) + '</td><td>' + (f.e.fijo ? '' : '<button class="saved-ico" title="Eliminar" data-act="esX" data-i="' + f.i + '">' + I('trash') + '</button>') + '</td></tr>'; }).join('') + '</tbody></table>';
  }
  M.tabs.escenarios = function (m) {
    if (E.m !== m) { E = { m: m, v: 0, l: 0, n: 'esp' }; }
    return '<div class="sala-g es-g"><section class="caja-s"><div class="cs-h"><h4>Qu\u00e9 pasa si</h4>' + M.PROP + '</div><label class="es-l">Las ventas cambian <b id="es-v">' + M.pctTxt(E.v) + '</b><input type="range" min="-50" max="100" step="5" value="' + E.v + '" data-on="input:esV"></label><label class="es-l">El proveedor tarda <b id="es-d">' + E.l + ' d\u00edas m\u00e1s</b><input type="range" min="0" max="45" step="5" value="' + E.l + '" data-on="input:esL"></label><div class="es-l">La demanda resulta <span class="seg" id="es-n">' + NIV.map(function (q) { return '<button class="' + (E.n === q[0] ? 'on' : '') + '" data-act="esN" data-x="' + q[0] + '">' + q[1] + '</button>'; }).join('') + '</span></div><div class="es-s"><input class="in" id="es-nom" placeholder="Nombre del escenario"><button class="btn btn-primary btn-sm" data-act="esG">' + I('check') + 'Guardar</button></div></section><section class="caja-s"><div class="cs-h"><h4>Qu\u00e9 cambiar\u00eda</h4></div><div class="es-ks" id="es-r"></div></section></div><section class="caja-s"><div class="cs-h"><h4>Escenarios guardados</h4><span class="muted">Ninguno cambia el pron\u00f3stico ni lo que se compra</span></div><div id="es-t"></div></section>';
  };
  M.after.escenarios = function (m) { vivo(m); tablaE(m); };
  ON.esV = function (el) { E.v = +el.value; M.$('#es-v').textContent = M.pctTxt(E.v); vivo(E.m); };
  ON.esL = function (el) { E.l = +el.value; M.$('#es-d').textContent = E.l + ' d\u00edas m\u00e1s'; vivo(E.m); };
  ACT.esN = function (el) { E.n = el.getAttribute('data-x'); M.$$('#es-n button').forEach(function (b) { b.classList.toggle('on', b === el); }); vivo(E.m); };
  ACT.esG = function () { var i = M.$('#es-nom'), l = lista(E.m); l.forEach(function (q) { q.nuevo = 0; }); l.push({ nom: i.value.trim() || txtE(E), v: E.v, l: E.l, n: E.n, nuevo: 1 }); i.value = ''; tablaE(E.m); M.toast('Se guard\u00f3 el escenario'); };
  ACT.esX = function (el) { lista(E.m).splice(+el.getAttribute('data-i'), 1); tablaE(E.m); };

  /* ---------------- Armar un modelo con la IA ---------------- */
  var CLAVE = [['rop', /ropa|talla|prenda|moda/i], ['fer', /ferreter|tornill|cemento/i], ['med', /medicament|farmacia|vence/i], ['pre', /presupuest|gasto|ingreso/i], ['red', /redes|instagram|publica/i], ['pro', /produc|planta|fabrica/i]];
  var A = null;
  ACT.iaArma = function () {
    A = { bg: M.modal(cab('Armar un modelo con la IA', 'Cuenta qu\u00e9 quieres saber. La IA propone, t\u00fa revisas y apruebas.') + '<div class="modal-body ia-c" id="ia-c"><div class="ia-m ia">\u00bfQu\u00e9 te gustar\u00eda predecir? Puedes decirlo con tus palabras.</div><div class="ia-s">' + ['Qu\u00e9 repuestos comprar cada lunes', 'Qu\u00e9 tallas me van a faltar', 'Si me voy a pasar del presupuesto'].map(function (t) { return '<button class="chip" data-act="iaSug">' + t + '</button>'; }).join('') + '</div></div><div class="modal-foot"><textarea class="in" id="ia-t" rows="2" placeholder="Escribe aqu\u00ed"></textarea><button class="btn btn-primary" data-act="iaVa">' + I('sparkles') + 'Proponer</button></div>', 'md ia') };
  };
  ACT.iaSug = function (el) { M.$('#ia-t').value = el.textContent; M.$('#ia-t').focus(); };
  ACT.iaVa = function () {
    var t = M.$('#ia-t').value.trim(), c = M.$('#ia-c'); if (!t) { M.$('#ia-t').focus(); return; }
    var k = CLAVE.filter(function (q) { return q[1].test(t); })[0], m = M.modelo(k ? k[0] : 'inv'); A.k = m.id; M.$('#ia-t').value = '';
    var s = M.$('.ia-s', c); if (s) { s.remove(); }
    c.insertAdjacentHTML('beforeend', '<div class="ia-m yo">' + h(t) + '</div><div class="ia-m ia esp" id="ia-e">Revisando qu\u00e9 datos hay</div>'); c.scrollTop = 1e6;
    setTimeout(function () {
      var e = M.$('#ia-e'); if (!e) { return; } var inv = m.k === 'inv';
      e.className = 'ia-m ia'; e.removeAttribute('id');
      e.innerHTML = 'Te propongo este modelo:<div class="ia-p">' + [['Qu\u00e9 predice', m.tipo + ': ' + m.mide.toLowerCase()], ['Con qu\u00e9 datos', 'El Hist\u00f3rico ' + m.fuente + ', que ya existe'], ['M\u00e9todos', 'Los ' + M.METODOS.length + '. Cada ' + m.uno + ' mezcla sus 3 mejores'], ['Prueba', 'Aprende con 5 a\u00f1os y esconde el \u00faltimo'], ['Avisos', inv ? 'Comprar ya y Pedir pronto' : 'Los de siempre para ' + m.tipo.toLowerCase()], ['Se calcula', m.freq]].map(function (r) { return '<div><span class="ok">' + I('check', 13) + '</span><b>' + r[0] + '</b><span>' + r[1] + '</span></div>'; }).join('') + (inv ? '<div class="av"><span class="ok">' + I('alert', 13) + '</span><b>Me falta</b><span>No encontr\u00e9 qui\u00e9n actualiza las existencias. \u00bfPuedes confirmarlo?</span></div>' : '') + '</div><div class="ia-b"><button class="btn btn-primary btn-sm" data-act="iaUsa">Revisar en el asistente</button><button class="btn btn-sm" data-act="iaOtra">Pedir otra cosa</button></div><div class="pie-g">No se crea nada hasta que lo apruebes.</div>'; c.scrollTop = 1e6;
    }, 700);
  };
  ACT.iaOtra = function () { M.$('#ia-t').focus(); };
  ACT.iaUsa = function () { var m = M.modelo(A.k); M.closeModal(A.bg); M.abreAsistente({ paso: 0, tipo: m.id, nombre: m.nombre, fuente: m.fuente, met: M.METODOS.map(function (q) { return q.id; }), anios: 5, oc: 12, ia: 1 }); };

  /* ---------------- Cartera ---------------- */
  var CL = [['Transportes El Roble', 6, 0.28], ['Ingenio La Ceiba', 14, 0.62], ['Constructora Altavista', 27, 0.86], ['Agr\u00edcola Monteverde', 9, 0.45], ['Taller Los Andes', 2, 0.12], ['Cooperativa La Uni\u00f3n', 8, 0.75]], F = [], i;
  for (i = 0; i < 14; i++) { var c = CL[(i * 5) % 6], ve = M.addDays(M.TODAY, [0, 5, 12, 3, 20, 8, 26, 15, 1, 33, 18, 40, 10, 47][i]), at = Math.max(0, c[1] + (i * 3) % 5 - 2); F.push({ c: c[0], d: 'FV-' + (2041 + i * 3), v: [8400, 3150, 21800, 5600, 1250, 9300, 2700, 14600, 18900, 4100, 1980, 7650, 11200, 6300][i] * 1000, ve: ve, at: at, pg: M.addDays(ve, at), a: Math.max(0, Math.round(at * 0.5)), b: Math.round(at * 1.6) + 2, p: c[2] }); }
  F.forEach(function (f) { f.s = f.p > 0.7 ? ['rose', 'Muy probable que se atrase', 0] : f.p > 0.4 ? ['amber', 'Puede atrasarse', 1] : ['green', 'Pagar\u00eda a tiempo', 2]; });
  F.sort(function (a, b) { return a.s[2] - b.s[2] || b.v - a.v; });
  function sem(fn) { var o = []; for (var k = 0; k < 8; k++) { o.push(0); } F.forEach(function (f) { var d = M.diffDays(f[fn], M.TODAY), q = Math.min(7, Math.floor(d / 7)); o[q] += f.v; }); return o; }
  function grafC() {
    var a = sem('ve'), b = sem('pg'), W = 1040, H = 230, B = 30, T = 24, mx = Math.max.apply(null, a.concat(b)), g = (W - 20) / 8, s = '';
    var bar = function (x, v, cl, t) { var hh = v / mx * (H - B - T); return v ? '<g><title>' + t + ': ' + mill(v) + '</title><rect x="' + x + '" y="' + (H - B - hh) + '" width="' + (g / 2 - 9) + '" height="' + hh + '" rx="4" style="fill:' + cl + '"/></g>' : ''; };
    for (var k = 0; k < 8; k++) { var x = 10 + k * g + 8; s += bar(x, a[k], 'var(--ink-3)', 'Vence') + bar(x + g / 2 - 7, b[k], 'var(--m-mez)', 'Pagar\u00eda') + '<text class="ax" x="' + (x + g / 2 - 8) + '" y="' + (H - 9) + '" text-anchor="middle">' + (k === 7 ? 'Despu\u00e9s' : M.fdShort(M.addDays(M.TODAY, k * 7))) + '</text>'; }
    return '<svg class="gr" viewBox="0 0 ' + W + ' ' + H + '" width="100%"><line class="gl base" x1="10" x2="1030" y1="' + (H - B) + '" y2="' + (H - B) + '"/>' + s + '</svg>';
  }
  function vCartera() {
    var tot = F.reduce(function (s, f) { return s + f.v; }, 0), m30 = F.filter(function (f) { return M.diffDays(f.pg, M.TODAY) <= 30; }).reduce(function (s, f) { return s + f.v; }, 0), v30 = F.filter(function (f) { return M.diffDays(f.ve, M.TODAY) <= 30; }).reduce(function (s, f) { return s + f.v; }, 0), rz = F.filter(function (f) { return f.s[0] === 'rose'; }), k = function (ic, t, v, l) { return '<div class="aw"><div class="aw-k"><span class="aw-i t-' + t + '">' + I(ic, 20) + '</span></div><div class="aw-v">' + v + '</div><div class="aw-l">' + l + '</div></div>'; };
    return '<div class="module-head"><div class="mh"><div class="module-icon gd">' + I('dollar', 26) + '</div><div><div class="module-eyebrow"><span>Cartera</span></div><h1 class="page-title">Cu\u00e1ndo pagar\u00eda cada cliente</h1><div class="f-meta">' + M.PROP + '<span class="chip">' + I('file') + F.length + ' facturas por cobrar</span><span class="chip">' + I('clock') + '\u00daltima corrida: hoy</span></div></div></div></div><div class="note blue" id="ca-n">' + I('lock') + '<span><b>Una predicci\u00f3n nunca modifica la contabilidad.</b> Aqu\u00ed no se registra ning\u00fan pago ni se cambia una fecha.</span></div>' +
      '<div class="an-grid" style="margin:14px 0">' + k('dollar', 'blue', mill(tot), 'Por cobrar') + k('calendar', 'slate', mill(v30), 'Vence en los pr\u00f3ximos 30 d\u00edas') + k('check', 'green', mill(m30), 'Entrar\u00eda de verdad en 30 d\u00edas') + k('alert', 'rose', rz.length, 'Facturas que casi seguro se atrasan') + '</div>' +
      '<section class="caja-s" style="margin-bottom:14px"><div class="cs-h"><h4>Cu\u00e1ndo entrar\u00eda el dinero</h4><span class="cd-spacer"></span><div class="ci-leg"><span><i style="background:var(--ink-3)"></i>Cuando vence</span><span><i style="background:var(--m-mez)"></i>Cuando pagar\u00eda</span></div></div>' + grafC() + '</section>' +
      '<div class="grid-wrap" id="ca-g" style="max-height:none"><table class="cd-grid"><thead><tr><th>Estado</th><th>Cliente</th><th>Factura</th><th class="num">Valor</th><th>Vence</th><th>Pagar\u00eda el</th><th class="num">Riesgo de atraso</th></tr></thead><tbody>' + F.map(function (f, j) { return '<tr class="row" data-act="caVer" data-i="' + j + '"><td>' + M.semPill(f.s) + '</td><td><b>' + f.c + '</b></td><td><span class="code">' + f.d + '</span></td><td class="num">' + M.money(f.v) + '</td><td>' + M.fds(f.ve) + '</td><td><b>' + M.fds(f.pg) + '</b> <span class="muted">entre ' + M.fdShort(M.addDays(f.ve, f.a)) + ' y ' + M.fdShort(M.addDays(f.ve, f.b)) + '</span></td><td class="num">' + M.num(f.p * 100) + '%</td></tr>'; }).join('') + '</tbody></table></div>';
  }
  ACT.caVer = function (el) {
    var f = F[+el.getAttribute('data-i')], o = [], q; for (q = 0; q < 8; q++) { o.push(Math.max(0, Math.round(f.at * (0.6 + ((q * 5) % 7) * 0.13)))); }
    M.modal(cab(f.c, 'Factura ' + f.d + ', ' + M.money(f.v)) + '<div class="modal-body"><div class="pv"><div class="pv-t"><span class="aw-i t-' + f.s[0] + '">' + I('calendar', 20) + '</span><div><b>Vence el ' + M.fds(f.ve) + ', pagar\u00eda el ' + M.fds(f.pg) + '</b><span>Hay ' + M.num(f.p * 100) + '% de probabilidad de que se atrase.</span></div></div><h5>Cu\u00e1ntos d\u00edas tard\u00f3 de m\u00e1s en sus \u00faltimas 8 facturas</h5>' + M.barras(o.map(function (v, n) { return { l: 'Factura ' + (n + 1), v: v, t: v + (v === 1 ? ' d\u00eda' : ' d\u00edas'), color: 'var(--m-mez)' }; })) + '</div></div>', 'sm');
  };
  ACT.cartera = function () { S.v = 'cartera'; M.render(); window.scrollTo(0, 0); };
  M.tarjetaCartera = function () { return '<article class="pm" data-act="cartera" tabindex="0"><div class="pm-st" style="--acc-bg:var(--t-slate-bg)">' + M.art('pre', 'slate') + '<span class="pm-e">' + M.PROP + '</span></div><div class="pm-b"><div class="pm-t">Cartera</div><h3>Cu\u00e1ndo pagar\u00eda cada cliente</h3><p>La fecha probable de pago de cada factura, sin tocar la contabilidad.</p><div class="pm-k"><div><b>' + F.length + '</b><span>facturas</span></div><div><b>6</b><span>clientes</span></div><div><b class="al">' + F.filter(function (f) { return f.s[0] === 'rose'; }).length + '</b><span>piden atenci\u00f3n</span></div></div><div class="pm-f"><span class="cd-spacer"></span><span class="pm-go">Abrir ' + I('chevr', 14) + '</span></div></div></article>'; };
  M.VISTAS.cartera = [vCartera, function () { return 'Cartera'; }, 'modelos'];
})();
