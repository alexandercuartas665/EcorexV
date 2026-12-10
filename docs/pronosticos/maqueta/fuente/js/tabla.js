/* =====================================================================
   MAQUETA Pronosticos - TABLA. Mismo motor de Mantenimientos y Conciliacion
   DIAN: filtros Y/O, guardados, filtros rapidos, ordenar por varias columnas,
   agrupar con subtotales, mover, ocultar, ensanchar, renombrar y fijar
   columnas, totales, marcas de color, notas, CSV y Excel.
   Lo que cada quien arma queda guardado por modelo.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON, S = M.S;
  var T = null, ST = {}, MEN = null, flash = null;
  var PERS = ['sorts', 'groups', 'order', 'hidden', 'frozen', 'pinned', 'labels', 'anchos', 'aggs', 'campos', 'vals', 'saved', 'marks', 'notas', 'sem2'];
  var VACIO = '(vac\u00edo)';
  function copia(o) { return JSON.parse(JSON.stringify(o)); }
  function cap(s) { return s.charAt(0).toUpperCase() + s.slice(1); }
  function at(el, n) { return el.getAttribute('data-' + n); }
  function n0(v) { return M.num(v, 0); }

  /* ---------------- Columnas del sistema ---------------- */
  // k clave, l titulo, t tipo, v valor, g texto para agrupar y filtrar, sk para ordenar,
  // c celda, f formato del numero, ref nombre en las formulas, ag total por defecto, hid oculta al empezar
  function viejas(c, f) { return typeof c.t === 'function' ? Object.assign({}, c, { c: c.t, t: c.num ? 'num' : 'text', f: c.f || f }) : c; }
  function colsModelo(m) {
    var inv = m.k === 'inv', F = m.fmt, c, P = function (k, l, ref, v, o) { return Object.assign({ k: k, l: l, t: 'num', ref: ref, v: v, f: F, ag: 'sum' }, o || {}); }, X = function (k, l, v, o) { return Object.assign({ k: k, l: l, t: 'text', v: v }, o || {}); };
    var sem = X('sem', 'Estado', function (x) { return x.sem[1]; }, { sk: function (x) { return x.sem[2]; }, c: function (x) { return M.semPill(x.sem); } });
    var nom = X('name', cap(m.uno), function (x) { return x.name; }, { c: function (x) { return '<span class="cell-eq"><span class="code">' + x.code + '</span><b>' + h(x.name) + '</b>' + (x.duda ? ' <span class="pill t-amber" title="' + x.duda + (m.duda ? m.duda.tip : ' qued\u00f3 en cero. \u00bfNo hubo ventas o estaba agotado?') + '">' + I('alert', 11) + (m.duda ? m.duda.pill : 'Mes en cero') + '</span>' : '') + (m.marca ? m.marca(x) : '') + (x.env ? ' <span class="pill t-blue" title="Ya est\u00e1 en Requerimientos y Compras">' + I('check', 11) + 'Enviado, ' + x.env + '</span>' : '') + (x.abc ? ' <span class="abc" title="' + M.imp(x) + (m.sinAbc ? '' : ': seg\u00fan el dinero que mueve') + '">' + x.abc + '</span>' : '') + '</span>'; } });
    var gru = X('grupo', m.grupoL, function (x) { return x.grupo; }, { hid: 1 });
    var sp = { k: 'sp', l: '2 a\u00f1os y lo que viene', t: 'graf', v: function (x) { return x.f12; }, c: function (x) { return M.mini(x.y, x.p, M.col(x.usa)); } };
    var r12 = P('r12', '\u00daltimos 12 meses', 'ultimos_12', function (x) { return x.r12; }, { hid: inv ? 1 : 0 }), f12 = P('f12', 'Pr\u00f3ximos 12 meses', 'proximos_12', function (x) { return x.f12; }, { c: function (x) { return '<b>' + F(x.f12) + '</b>'; } });
    var mes1 = P('p1', 'Pr\u00f3ximo mes', 'proximo_mes', function (x) { return x.p[0]; }, { hid: 1 });
    if (inv) {
      c = [sem, nom, P('sug', 'Compra sugerida', 'compra', function (x) { return x.sug; }, { f: n0, c: function (x) { return !x.sug ? '<span class="muted">0</span>' : m.sugT ? m.sugT(x) : '<b>' + M.num(x.sug) + '</b>'; } }), sp,
        P('stock', 'Existencias', 'existencias', function (x) { return x.stock; }, { f: n0, c: function (x) { return M.num(x.stock) + (x.lleg ? ' <span class="muted" title="Compras en camino">+' + M.num(x.lleg) + '</span>' : ''); } }),
        P('cob', 'Alcanza para', 'alcanza_dias', function (x) { return x.cob; }, { ag: 'no', f: function (v) { return v > 365 ? 'M\u00e1s de 1 a\u00f1o' : M.num(v) + ' d\u00edas'; }, gb: function (x) { return x.cob < 15 ? 'Menos de 15 d\u00edas' : x.cob < 30 ? 'De 15 a 30 d\u00edas' : x.cob < 90 ? 'De 1 a 3 meses' : 'M\u00e1s de 3 meses'; } })]
        .concat((m.cols ? m.cols() : []).map(function (q) { return viejas(q, n0); }));
      if (!c.some(function (q) { return q.k === 'pr'; })) { c.push(P('pr', 'Punto de pedido', 'punto_pedido', function (x) { return x.pr; }, { f: n0, ag: 'no', hid: m.cols ? 1 : 0 })); }
      c = c.concat([f12, gru, r12, mes1, P('lleg', 'En camino', 'en_camino', function (x) { return x.lleg; }, { f: n0, hid: 1 }), P('costo', 'Costo unitario', 'costo', function (x) { return x.costo; }, { f: M.money, ag: 'no', hid: 1 }), P('lead', 'D\u00edas de entrega', 'dias_entrega', function (x) { return x.lead; }, { f: n0, ag: 'no', hid: 1 }),
        X('prov', 'Proveedor', function (x) { return x.prov; }, { hid: 1 }), X('bod', 'Bodega', function (x) { return x.bod; }, { hid: 1 }), X('abc', 'Importancia', function (x) { return M.imp(x); }, { hid: 1, sk: function (x) { return 'VENABC'.indexOf(x.abc); } })]);
    } else if (m.id === 'pre') {
      c = [sem, nom, sp, r12, f12, P('aprob', 'Presupuesto aprobado', 'aprobado', function (x) { return x.aprob; }), P('desv', 'Diferencia', 'diferencia_pct', function (x) { return x.desv; }, { f: M.pctTxt, ag: 'no' }), gru, mes1];
    } else if (m.id === 'red') {
      c = [sem, nom, sp, r12, f12, P('pubs', 'Publica al mes', 'publica_mes', function (x) { return x.pubs; }, { f: n0 }), P('pp', 'Alcance por publicaci\u00f3n', 'por_publicacion', function (x) { return x.porPub; }, { f: n0, ag: 'avg' }), X('mj', 'Mejor momento', function (x) { return x.mejor; }), gru, mes1];
    } else {
      c = [sem, nom, sp, r12, f12, P('cap', 'Capacidad al mes', 'capacidad', function (x) { return x.cap; }), P('uso', 'Uso previsto', 'uso_pct', function (x) { return x.uso; }, { ag: 'avg', f: function (v) { return M.num(v) + '%'; }, c: function (x) { return '<span class="life" style="min-width:130px"><span class="bar"><i style="width:' + Math.min(100, x.uso) + '%;background:var(--t-' + x.sem[0] + ')"></i></span><b>' + M.num(x.uso) + '%</b></span>'; } }), P('tu', 'Turnos', 'turnos', function (x) { return x.turnos; }, { f: n0, ag: 'no', gb: function (x) { return x.turnos + (x.turnos === 1 ? ' turno' : ' turnos'); } }), gru, mes1];
    }
    c.push(X('met', 'M\u00e9todo', function (x) { return M.met(x.usa === 'mez' ? x.fut.mez.ids[0] : x.usa).corto; }, { c: function (x) { return (x.usa === 'mez' ? '<span title="Mezcla: ' + x.fut.mez.par + '">' + M.metTag(x.fut.mez.ids[0]) + (x.fut.mez.ids.length > 1 ? ' <span class="muted">y ' + (x.fut.mez.ids.length - 1) + ' m\u00e1s</span>' : '') + '</span>' : M.metTag(x.usa)) + (x.sel ? ' <span class="muted" title="Lo eligi\u00f3 una persona">' + I('user', 11) + '</span>' : ''); } }),
      P('err', 'Error a ciegas', 'error_pct', function (x) { return x.err; }, { ag: 'no', f: function (v) { return M.num(v) + '%'; }, c: function (x) { return M.errTxt(x.err); }, gb: function (x) { return x.err == null ? 'Sin dato' : x.err < 10 ? 'Menos de 10%' : x.err < 25 ? 'De 10% a 25%' : 'M\u00e1s de 25%'; } }));
    return c;
  }
  function limpio(s) { return String(s).replace(/<[^>]*>/g, ' ').replace(/\s+/g, ' ').trim(); }
  function colsReg(D) {
    return D.cab.map(function (l, i) {
      var num = D.num.indexOf(i) >= 0, t = num ? 'num' : l === 'Fecha' ? 'date' : 'text', u = limpio(D.filas[0][i]);
      var fecha = function (x) { var a = x.c[i].split('/'); return new Date(+a[2], +a[1] - 1, +a[0]); };
      return { k: 'c' + i, l: l, t: t, ref: num ? M.slug(l) : null, v: function (x) { return num ? M.aNum(limpio(x.c[i])) : t === 'date' ? fecha(x) : limpio(x.c[i]); }, c: function (x) { return x.c[i]; },
        f: /\$/.test(u) ? M.money : function (v) { return M.num(v, /,\d$/.test(u) ? 1 : 0); }, ag: num && !/precio|costo/i.test(l) ? 'sum' : 'no' };
    });
  }

  /* ---------------- Estado guardado por modelo ---------------- */
  function semillas(m, reg, base) {
    var refs = base.map(function (c) { return c.ref; }), f = function (key, l, formula, fmt, dec, tras, d) { return { key: key, l: l, t: 'calc', formula: formula, fmt: fmt, dec: dec, ag: 'sum', filtro: true, tras: tras, d: d }; };
    if (reg) {
      if (refs.indexOf('cantidad') < 0) { return []; }
      return refs.indexOf('precio') >= 0 ? [f('total_venta', 'Total de la venta', '{cantidad} * {precio}', 'pesos', 0, null, 'Cantidad por precio')] : refs.indexOf('costo') >= 0 ? [f('costo_total', 'Costo total', '{cantidad} * {costo}', 'pesos', 0, null, 'Cantidad por costo')] : [];
    }
    var g = function (key, l, tras, d, casos, sino) { return { key: key, l: l, t: 'calc', modo: 'cond', casos: casos.map(function (c) { return { op: c[3] || 'Y', cs: c[0].map(function (z) { return { f: z[0], o: z[1], v: z[2] || '', r: z[3] || '' }; }), r: c[1], c: c[2] }; }), sino: { r: sino[0], c: sino[1] }, fmt: 'num', dec: 0, ag: 'no', filtro: true, tras: tras, d: d }; };
    var qh = function (casos, sino) { return g('que_hacer', 'Qu\u00e9 hacer', 'name', 'Se llena sola seg\u00fan tus condiciones', casos, sino); };
    var o = m.k === 'inv' ? [f('costo_compra', 'Costo de la compra', '{compra} * {costo}', 'pesos', 0, 'sug', 'Compra sugerida por el costo unitario'), qh([[[['costo_compra', '>', '20000000']], 'Pedir aprobaci\u00f3n', 'violet'], [[['alcanza_dias', '<', '', 'dias_entrega'], ['compra', '>', '0']], 'Pedir hoy', 'rose'], [[['compra', '>', '0']], 'Pedir esta semana', 'amber']], ['Esperar', 'green'])] :
      m.id === 'pre' ? [f('diferencia_m', 'Diferencia en millones', '{proximos_12} - {aprobado}', 'num', 1, 'aprob', 'Lo previsto menos lo aprobado'), qh([[[['diferencia_pct', '>', '8']], 'Revisar con el \u00e1rea', 'rose'], [[['diferencia_pct', '>', '3']], 'Vigilar', 'amber'], [[['diferencia_pct', '<', '-8']], 'Liberar presupuesto', 'blue']], ['Dejar igual', 'green'])] :
      m.id === 'red' ? [f('alcance_extra', 'Alcance de m\u00e1s', '{proximos_12} - {ultimos_12}', 'num', 0, 'f12', 'Lo que viene menos lo que pas\u00f3'), qh([[[['estado', '=', 'Cayendo']], 'Cambiar el formato', 'rose'], [[['estado', '=', 'Creciendo'], ['publica_mes', '<', '15']], 'Publicar m\u00e1s', 'blue']], ['Seguir igual', 'slate'])] :
      [f('cap_libre', 'Capacidad libre', '{capacidad} - {proximo_mes}', 'num', 1, 'cap', 'Lo que se puede fabricar menos lo que se necesita'), qh([[[['uso_pct', '>', '100']], 'Abrir un turno', 'rose'], [[['uso_pct', '>', '85']], 'Vigilar', 'amber'], [[['uso_pct', '<', '45']], 'Ofrecer capacidad', 'blue']], ['Seguir igual', 'green'])];
    o.forEach(function (q) { if (q.modo) { arreglaCond(q, o); } }); return o;
  }
  function estado(key, m, reg, base) {
    if (ST[key]) { return ST[key]; }
    var d = { sorts: reg ? [] : [{ k: 'sem', d: 1 }].concat(m.k === 'inv' ? [{ k: 'sug', d: -1 }] : []), groups: reg ? [] : ['grupo'], order: null, hidden: base.filter(function (c) { return c.hid; }).map(function (c) { return c.k; }), frozen: reg ? 0 : 2,
      pinned: reg ? base.filter(function (c) { return c.t === 'text'; }).slice(0, 2).map(function (c) { return c.k; }) : m.k === 'inv' ? ['grupo', 'prov', 'abc'] : ['grupo', 'met'], labels: {}, anchos: {}, aggs: {}, campos: semillas(m, reg, base), vals: {}, marks: {}, notas: {},
      saved: !reg && m.k === 'inv' ? [{ id: 'sf1', n: 'Compras de m\u00e1s de 5 millones', quick: {}, tree: { op: 'and', items: [{ f: 'dyn:costo_compra', o: 'gt', v: '5000000' }] } }] : [] };
    var gua = M.load('t1.' + key, {}); if (gua.campos && !gua.sem2) { d.campos.forEach(function (q) { if (q.modo && !gua.campos.some(function (z) { return z.key === q.key; })) { gua.campos.push(q); } }); gua.sem2 = true; }
    d.sem2 = true; ST[key] = Object.assign(d, gua, { quick: {}, tree: null, activo: null, cerr: {} });
    return ST[key];
  }
  function guarda() { var o = {}; PERS.forEach(function (k) { o[k] = T.st[k]; }); M.save('t1.' + T.key, o); }

  /* ---------------- Campos a medida ---------------- */
  var TIPOS = { text: 'Texto', num: 'N\u00famero', date: 'Fecha', bool: 'S\u00ed o no', sel: 'Lista', multi: 'Lista de varias', url: 'Enlace', look: 'Lista del Contenedor', calc: 'Calculado' };
  var AGC = {};
  var CONT = { 'Proveedores': ['Filtros del Pac\u00edfico', 'Rodamientos Andinos', 'Importadora Norte', 'El\u00e9ctricos Unidos', 'Confecciones Aurora', 'Cementos y Agregados', 'Distrifarma'], 'Responsables': ['Camila Rojas', 'Andr\u00e9s Pe\u00f1a', 'Laura Quintero', 'Felipe Mora'], 'Centros de costo': ['100 Administraci\u00f3n', '200 Operaci\u00f3n', '300 Ventas', '400 Bodega'] };
  function valorDe(fl, x) { return (T.st.vals[fl.key] || {})[x.id]; }
  function tipoRef(k, lista, pila) { // num, txt, fec o si; null si el campo no existe
    var b = T.base.filter(function (c) { return c.ref === k; })[0]; if (b) { return b.t === 'num' ? 'num' : b.t === 'date' ? 'fec' : 'txt'; }
    var o = lista.filter(function (f) { return f.key === k; })[0]; if (!o) { return null; }
    if (o.t === 'calc') { return (pila || []).indexOf(k) >= 0 ? 'num' : tipoCalc(o, lista, (pila || []).concat(k)); }
    return o.t === 'num' ? 'num' : o.t === 'date' ? 'fec' : o.t === 'bool' ? 'si' : 'txt';
  }
  function tipoCalc(fl, lista, pila) { var p = M.formula(fl.formula); if (p.e) { return 'num'; } try { return M.tipoDe(p.n, function (k) { return tipoRef(k, lista, pila || [fl.key]); }); } catch (e) { if (!e.m) { throw e; } return 'num'; } }
  function dato(k, x, lista, pila) {
    var b = T.base.filter(function (c) { return c.ref === k; })[0]; if (b) { var w = b.v(x); return w === '' ? null : w; }
    var o = lista.filter(function (f) { return f.key === k; })[0]; if (!o) { return null; }
    if (o.t === 'calc') { return pila.indexOf(k) >= 0 ? null : calcula(o, x, lista, pila.concat(k)); }
    var v = valorDe(o, x); if (o.t === 'bool') { return !!v; } if (v == null || v === '' || (Array.isArray(v) && !v.length)) { return null; }
    return o.t === 'num' ? M.aNum(v) : o.t === 'date' ? M.parseIso(v) : Array.isArray(v) ? v.join(', ') : v;
  }
  function calcula(fl, x, lista, pila) {
    var p = M.formula(fl.formula); if (p.e) { return null; }
    var res = function (k) { return dato(k, x, lista, pila); };
    res.todo = function (k) { return AGC[k] || (AGC[k] = T.rows.map(function (q) { var v = dato(k, q, lista, pila); return v == null ? null : M.aNum(v); })); };
    return M.evalua(p.n, res);
  }
  function revisa(fl, lista) {
    if (!String(fl.l || '').trim()) { return 'Ponle un nombre al campo.'; }
    if (fl.t !== 'calc') { return (fl.t === 'sel' || fl.t === 'multi') && !(fl.ops || []).length ? 'Escribe las opciones de la lista.' : fl.t === 'look' && !fl.tabla ? 'Elige la tabla del Contenedor.' : null; }
    if (fl.modo === 'cond') {
      for (var c = 0; c < fl.casos.length; c++) { var q = fl.casos[c], nom = fl.casos.length > 1 ? ' en el caso ' + (c + 1) : ''; if (q.cs.some(function (z) { return !SINV.test(z.o) && !z.r && String(z.v).trim() === ''; })) { return 'Falta el valor para comparar' + nom + '.'; } if (!String(q.r).trim()) { return 'Falta decir qu\u00e9 mostrar' + nom + '.'; } }
      if (!String(fl.sino.r).trim()) { return 'Falta decir qu\u00e9 mostrar en los dem\u00e1s casos.'; }
    }
    var p = M.formula(fl.formula); if (p.e) { return p.e; }
    for (var i = 0; i < p.refs.length; i++) { if (tipoRef(p.refs[i], lista) === null) { return 'No existe el campo {' + p.refs[i] + '}.'; } }
    var da = function (f, vis) { return M.formula(f.formula).refs.some(function (k) { if (k === fl.key) { return true; } var o = lista.filter(function (q) { return q.key === k && q.t === 'calc'; })[0]; return o && vis.indexOf(k) < 0 && da(o, vis.concat(k)); }); };
    if (da(fl, [])) { return 'Este c\u00e1lculo termina us\u00e1ndose a s\u00ed mismo.'; }
    try { M.tipoDe(p.n, function (k) { return tipoRef(k, lista, [fl.key]); }); } catch (e) { if (!e.m) { throw e; } return e.m; }
    return null;
  }

  /* Condiciones armadas con listas: se guardan como casos y se traducen a formula */
  var SINV = /^(vacio|nvacio|si|no)$/, COPS = { num: [['>', 'es mayor que'], ['>=', 'es mayor o igual a'], ['<', 'es menor que'], ['<=', 'es menor o igual a'], ['=', 'es igual a'], ['<>', 'es distinto de'], ['vacio', 'est\u00e1 vac\u00edo']], txt: [['=', 'es'], ['<>', 'no es'], ['has', 'contiene'], ['vacio', 'est\u00e1 vac\u00edo'], ['nvacio', 'tiene dato']], fec: [['<', 'es antes de'], ['>', 'es despu\u00e9s de'], ['=', 'es'], ['vacio', 'est\u00e1 vac\u00eda'], ['nvacio', 'tiene dato']], si: [['si', 'es s\u00ed'], ['no', 'es no']] };
  function limpiaTxt(s) { return String(s).replace(/["\u201c\u201d]/g, '').trim(); }
  function condTxt(q, lista) {
    var c = '{' + q.f + '}', t = tipoRef(q.f, lista), v = q.r === '@hoy' ? 'HOY()' : q.r ? '{' + q.r + '}' : t === 'num' ? String(M.aNum(q.v)) : t === 'fec' ? 'FECHA("' + q.v + '")' : '"' + limpiaTxt(q.v) + '"';
    return q.o === 'si' ? c : q.o === 'no' ? 'NO(' + c + ')' : q.o === 'vacio' ? 'VACIO(' + c + ')' : q.o === 'nvacio' ? 'NO(VACIO(' + c + '))' : q.o === 'has' ? 'CONTIENE(' + c + ', ' + v + ')' : c + ' ' + q.o + ' ' + v;
  }
  function resTxt(r) { r = String(r).trim(); return r[0] === '=' ? r.slice(1).trim() : /^-?\d+([.,]\d+)?$/.test(r) ? r.replace(',', '.') : '"' + limpiaTxt(r) + '"'; }
  function arreglaCond(fl, lista) {
    var p = []; fl.col = {};
    fl.casos.forEach(function (q) { p.push(q.cs.map(function (z) { return condTxt(z, lista); }).join(' ' + q.op + ' '), resTxt(q.r)); if (q.c) { fl.col[limpiaTxt(q.r)] = q.c; } });
    p.push(resTxt(fl.sino.r)); if (fl.sino.c) { fl.col[limpiaTxt(fl.sino.r)] = fl.sino.c; }
    fl.formula = (fl.casos.length > 1 ? 'SEGUN(' : 'SI(') + p.join(', ') + ')';
  }
  function pinta1(fl, r) { var s = typeof r === 'boolean' ? (r ? 'S\u00ed' : 'No') : r instanceof Date ? M.fd(r) : String(r), c = fl.col && fl.col[s]; return c ? '<span class="pill t-' + c + '"><i class="d"></i>' + h(s) + '</span>' : h(s); }
  function fmtCampo(fl) { return function (v) { return fl.fmt === 'pesos' ? (v < 0 ? '\u2212' : '') + '$ ' + M.num(Math.abs(v), fl.dec || 0) : M.num(v, fl.dec || 0) + (fl.fmt === 'pct' ? '%' : ''); }; }
  function colCampo(fl) {
    var lista = T.st.campos, tc = fl.t === 'calc' ? tipoCalc(fl, lista) : null, num = fl.t === 'num' || tc === 'num', ord = fl.modo === 'cond' && tc === 'txt' ? fl.casos.map(function (q) { return limpiaTxt(q.r); }).concat(limpiaTxt(fl.sino.r)) : null;
    return { k: 'dyn:' + fl.key, l: fl.l, dyn: true, fl: fl, ref: fl.key, t: num ? 'num' : fl.t === 'date' || tc === 'fec' ? 'date' : 'text', f: fmtCampo(fl), ag: num ? fl.ag || 'sum' : 'no', d: fl.d, sk: ord ? function (x) { return ord.indexOf(this.v(x)); } : null,
      v: function (x) { var v = fl.t === 'calc' ? calcula(fl, x, lista, [fl.key]) : valorDe(fl, x); if (typeof v === 'boolean') { return v ? 'S\u00ed' : 'No'; } if (fl.t === 'date') { return M.parseIso(v); } if (fl.t === 'num') { return v == null || v === '' ? null : M.aNum(v); } return fl.t === 'bool' ? (v ? 'S\u00ed' : 'No') : v; },
      c: function (x) { return celda(fl, x, this); } };
  }
  function celda(fl, x, c) {
    var v = fl.t === 'calc' ? null : valorDe(fl, x), a = 'data-on="change:tCelda" data-f="' + fl.key + '" data-id="' + x.id + '" aria-label="' + h(fl.l) + '"';
    if (fl.t === 'calc') { var r = c.v(x); return r == null ? '<span class="muted">\u2014</span>' : c.t !== 'num' ? pinta1(fl, r) : '<span class="' + (r < 0 ? 'neg' : '') + '">' + c.f(r) + '</span>'; }
    if (fl.t === 'bool') { return '<input type="checkbox" class="cel-ck" ' + (v ? 'checked ' : '') + a + '>'; }
    if (fl.t === 'sel') { return '<select class="cel-in" ' + a + '><option value=""></option>' + fl.ops.map(function (o) { return '<option' + (o === v ? ' selected' : '') + '>' + h(o) + '</option>'; }).join('') + '</select>'; }
    if (fl.t === 'multi') { return '<button class="cel-in cel-b" data-act="tMulti" data-f="' + fl.key + '" data-id="' + x.id + '">' + (v && v.length ? h(v.join(', ')) : '<span class="muted">Elegir</span>') + '</button>'; }
    if (fl.t === 'look') { return '<input class="cel-in" list="cl-' + fl.key + '" value="' + h(v) + '" placeholder="Buscar" ' + a + '>'; }
    if (fl.t === 'url') { return '<span class="cel-u"><input class="cel-in" type="url" value="' + h(v) + '" placeholder="https://" ' + a + '>' + (/^https?:\/\//i.test(v || '') ? '<a href="' + h(v) + '" target="_blank" rel="noopener" title="Abrir">' + I('link', 13) + '</a>' : '') + '</span>'; }
    return '<input class="cel-in ' + fl.t + '" type="' + (fl.t === 'num' ? 'number" step="any' : fl.t === 'date' ? 'date' : 'text') + '" value="' + h(v) + '" ' + a + '>';
  }

  /* ---------------- Armado ---------------- */
  function arma() {
    var m = M.mod(), reg = S.vista === 'reg', D = reg ? M.regDatos(m) : null, base = reg ? colsReg(D) : colsModelo(m), key = m.id + (reg ? '.reg' : '');
    T = { m: m, reg: reg, key: key, base: base, rows: reg ? D.filas.map(function (f, i) { return { id: 'r' + i, c: f }; }) : m.items, uno: reg ? 'registro' : m.uno, varios: reg ? 'registros' : m.varios };
    base.forEach(function (c) { if (!c.ref && c.t !== 'graf') { var s = M.slug(c.l), k = s, i = 2; while (base.some(function (q) { return q.ref === k; })) { k = s + '_' + i++; } c.ref = k; } });
    AGC = {}; T.st = estado(key, m, reg, base);
    T.cols = base.concat(T.st.campos.map(colCampo)); T.by = {};
    T.cols.forEach(function (c) { T.by[c.k] = c; if (T.st.labels[c.k]) { c.l0 = c.l; c.l = T.st.labels[c.k]; } });
    var st = T.st, ok = function (k) { return !!T.by[k]; };
    if (!st.order) { st.order = base.map(function (c) { return c.k; }); }
    T.cols.forEach(function (c) { if (st.order.indexOf(c.k) < 0) { var i = c.fl && c.fl.tras ? st.order.indexOf(c.fl.tras) : -1; if (i >= 0) { st.order.splice(i + 1, 0, c.k); } else { st.order.push(c.k); } } });
    ['order', 'groups', 'hidden', 'pinned'].forEach(function (p) { st[p] = st[p].filter(ok); }); st.sorts = st.sorts.filter(function (s) { return ok(s.k); });
    T.vis = st.order.filter(function (k) { return st.hidden.indexOf(k) < 0; }).map(function (k) { return T.by[k]; });
    T.ord = st.order.map(function (k) { return T.by[k]; });
  }
  function nums(c) { return c.t === 'num'; }
  function agrupable(c) { return c.gb || c.t === 'text' || c.t === 'date'; }
  function filtrable(c) { return c.t !== 'graf' && !(c.fl && c.fl.filtro === false); }
  function txt(c, x) { var v = c.g ? c.g(x) : c.v(x); if (v == null || v === '' || (Array.isArray(v) && !v.length)) { return VACIO; } return c.t === 'date' ? M.fd(v) : nums(c) ? c.f(v) : Array.isArray(v) ? v.join(', ') : String(v); }
  function grp(c, x) { if (c.gb) { return c.gb(x); } var v = c.v(x); return c.t === 'date' && v ? M.MESES_L[v.getMonth()] + ' ' + v.getFullYear() : txt(c, x); }
  function rap(c, x) { return c.gb && !nums(c) ? c.gb(x) : c.t === 'date' ? grp(c, x) : txt(c, x); }
  function sk(c, x) { if (c.sk) { return c.sk(x); } var v = c.v(x); if (v == null || v === '' || v === VACIO) { return null; } return c.t === 'date' ? v.getTime() : nums(c) ? Number(v) : String(v).toLowerCase(); }

  /* ---------------- Filtros ---------------- */
  var OPS = { text: [['has', 'contiene'], ['eq', 'es igual a'], ['neq', 'no es'], ['empty', 'est\u00e1 vac\u00edo'], ['nempty', 'tiene valor']], num: [['gt', 'mayor que'], ['lt', 'menor que'], ['eq', 'igual a'], ['empty', 'est\u00e1 vac\u00edo']], date: [['before', 'antes de'], ['after', 'despu\u00e9s de'], ['empty', 'est\u00e1 vac\u00edo']] };
  function listo(n) { return n.items ? n.items.some(listo) : n.f && (n.o === 'empty' || n.o === 'nempty' || (n.v != null && n.v !== '')); }
  function cuenta(n) { return !n ? 0 : n.items ? n.items.reduce(function (a, x) { return a + cuenta(x); }, 0) : listo(n) ? 1 : 0; }
  function cumple(n, x) {
    if (!n) { return true; }
    if (n.items) { var a = n.items.filter(listo); return !a.length || (n.op === 'or' ? a.some(function (q) { return cumple(q, x); }) : a.every(function (q) { return cumple(q, x); })); }
    var c = T.by[n.f]; if (!c) { return true; }
    var s = txt(c, x), vac = s === VACIO, v = c.v(x);
    if (n.o === 'empty') { return vac; } if (n.o === 'nempty') { return !vac; } if (vac) { return n.o === 'neq'; }
    if (nums(c)) { var y = Number(n.v); return n.o === 'gt' ? v > y : n.o === 'lt' ? v < y : v === y; }
    if (c.t === 'date') { var d = M.parseIso(n.v); return n.o === 'before' ? v < d : v > d; }
    s = s.toLowerCase(); var q = String(n.v).toLowerCase(); return n.o === 'eq' ? s === q : n.o === 'neq' ? s !== q : s.indexOf(q) >= 0;
  }
  function rapOn(k) { var q = T.st.quick[k]; return !q ? false : Array.isArray(q) ? q.length > 0 : !!((q.min != null && q.min !== '') || (q.max != null && q.max !== '')); }
  function rapido(x) {
    return Object.keys(T.st.quick).every(function (k) {
      var q = T.st.quick[k], c = T.by[k]; if (!c || !rapOn(k)) { return true; }
      if (Array.isArray(q)) { return q.indexOf(rap(c, x)) >= 0; }
      var v = c.v(x); return v != null && !(q.min !== '' && q.min != null && v < Number(q.min)) && !(q.max !== '' && q.max != null && v > Number(q.max));
    });
  }
  function baseFilas() {
    var q = S.q.trim().toLowerCase();
    return T.rows.filter(function (x) { return (!q || String(x.code || '').toLowerCase().indexOf(q) >= 0 || T.cols.some(function (c) { return c.t !== 'graf' && txt(c, x).toLowerCase().indexOf(q) >= 0; })) && rapido(x) && cumple(T.st.tree, x); });
  }
  function filas() {
    var r = baseFilas(); if (S.sem && !T.reg) { r = r.filter(function (x) { return x.sem[1] === S.sem; }); }
    var st = T.st, cs = st.groups.map(function (g) { return { c: T.by[g], d: 1, g: 1 }; }).concat(st.sorts.map(function (s) { return { c: T.by[s.k], d: s.d }; }));
    return r.map(function (x, i) { return [x, i, cs.map(function (q) { return q.g && !q.c.sk && q.c.t !== 'date' ? (q.c.gb ? sk(q.c, x) : grp(q.c, x).toLowerCase()) : sk(q.c, x); })]; }).sort(function (a, b) {
      for (var i = 0; i < cs.length; i++) { var A = a[2][i], B = b[2][i]; if (A === B) { continue; } if (A == null) { return 1; } if (B == null) { return -1; } return (typeof A === 'string' ? A.localeCompare(B, 'es') : A - B) * cs[i].d; }
      return a[1] - b[1];
    }).map(function (q) { return q[0]; });
  }

  /* ---------------- Barras ---------------- */
  function kpis() {
    var el = M.$('#t-k'); if (!el) { return; }
    var g = {}; T.rows.forEach(function (x) { g[x.sem[1]] = g[x.sem[1]] || { n: 0, s: x.sem }; }); var b = baseFilas(); b.forEach(function (x) { g[x.sem[1]].n++; });
    el.innerHTML = '<div class="kpis"><div class="kpi ' + (!S.sem ? 'on' : '') + '" data-act="fSem" data-s=""><div class="l">Todos</div><div class="v">' + b.length + '</div></div>' + Object.keys(g).sort(function (a, c) { return g[a].s[2] - g[c].s[2]; }).map(function (k) { return '<div class="kpi ' + (S.sem === k ? 'on' : '') + '" data-act="fSem" data-s="' + k + '"><div class="l"><i class="dot" style="background:var(--t-' + g[k].s[0] + ')"></i>' + k + '</div><div class="v">' + g[k].n + '</div></div>'; }).join('') + '</div>';
  }
  function dd(k, ico, l, on, tip, inner) { return '<div class="cd-dd"><button class="cd-tbtn ' + (on ? 'on' : '') + '" data-act="tMenu" data-k="' + k + '" title="' + (tip || '') + '">' + I(ico) + '<span>' + l + '</span></button>' + panel(k, inner) + '</div>'; }
  function panel(k, inner) { return MEN === k ? '<div class="dd-overlay" data-act="tCierra"></div><div class="dd-panel">' + (typeof inner === 'function' ? inner() : inner) + '</div>' : ''; }
  function med(c) { return c.dyn ? ' <span class="tag-dyn">' + (c.fl.t === 'calc' ? 'C\u00c1LCULO' : 'A MEDIDA') + '</span>' : ''; }
  function opts(sel, fn) { return T.ord.filter(fn || function () { return true; }).map(function (c) { return '<option value="' + c.k + '"' + (c.k === sel ? ' selected' : '') + '>' + h(c.l) + '</option>'; }).join(''); }
  function panRapido(c) {
    var q = T.st.quick[c.k], H = '<div class="dd-title">' + h(c.l) + '</div>';
    if (nums(c)) { var i = function (p, l) { return '<label>' + l + '<input class="in" type="number" step="any" value="' + h(q && q[p] != null ? q[p] : '') + '" data-on="change:tRango" data-k="' + c.k + '" data-p="' + p + '"></label>'; }; return H + '<div class="qf-range">' + i('min', 'Desde') + i('max', 'Hasta') + '</div>'; }
    return H + '<input class="in" id="t-qs" style="width:100%" placeholder="Buscar" data-on="input:tRapBus" data-k="' + c.k + '"><div class="qf-list" id="t-ql">' + listaRapida(c, '') + '</div>';
  }
  function listaRapida(c, s) {
    var n = {}, sel = T.st.quick[c.k] || []; T.rows.forEach(function (x) { var v = rap(c, x); n[v] = (n[v] || 0) + 1; });
    var ks = Object.keys(n).sort(function (a, b) { return a.localeCompare(b, 'es'); }).filter(function (k) { return !s || k.toLowerCase().indexOf(s.toLowerCase()) >= 0; });
    return ks.length ? ks.map(function (k) { return '<label class="qf-check"><input type="checkbox" ' + (sel.indexOf(k) >= 0 ? 'checked' : '') + ' data-on="change:tRap" data-k="' + c.k + '" data-v="' + h(k) + '"><span>' + h(k) + '</span><span class="c">' + n[k] + '</span></label>'; }).join('') : '<div class="dd-empty">Sin valores.</div>';
  }
  function barra1() {
    var el = M.$('#t-b1'); if (!el) { return; }
    var st = T.st, nf = cuenta(st.tree), x = '';
    x += '<button class="cd-tbtn ' + (nf ? 'on' : '') + '" data-act="tFiltros" title="Combina condiciones con Y / O">' + I('filter') + '<span>Filtros' + (nf ? ' (' + nf + ')' : '') + '</span></button>';
    x += dd('saved', 'bookmark', 'Guardados' + (st.saved.length ? ' (' + st.saved.length + ')' : ''), !!st.activo, 'Filtros guardados', function () {
      return '<div class="dd-title">Filtros guardados</div>' + (st.saved.length ? st.saved.map(function (f) { return '<div class="saved-row"><button class="saved-apply" data-act="tAplica" data-id="' + f.id + '"><span style="font-weight:' + (st.activo === f.id ? 800 : 600) + '">' + (st.activo === f.id ? '\u2713 ' : '') + h(f.n) + '</span></button><button class="saved-ico" title="Renombrar" data-act="tRenF" data-id="' + f.id + '">' + I('edit') + '</button><button class="saved-ico" title="Eliminar" data-act="tDelF" data-id="' + f.id + '">' + I('trash') + '</button></div>'; }).join('') : '<div class="dd-empty">Todav\u00eda no hay filtros guardados.</div>') + '<div class="dd-sep"></div><button class="dd-add" data-act="tGuardaF">Guardar los filtros actuales</button>';
    });
    x += '<span class="cd-sep"></span><div class="qf-bar">' + st.pinned.map(function (k) {
      var c = T.by[k], on = rapOn(k), q = st.quick[k], s = !on ? '' : Array.isArray(q) ? (q.length === 1 ? q[0] : q.length + ' valores') : (q.min || '\u2026') + ' a ' + (q.max || '\u2026');
      return '<div class="cd-dd"><div class="qf-chip ' + (on ? 'on' : '') + '"><button class="qf-main" data-act="tMenu" data-k="q:' + k + '">' + h(c.l) + (on ? ': <b>' + h(s) + '</b>' : '') + ' <span class="qf-caret">\u25be</span></button>' + (on ? '<button class="qf-x" title="Quitar este filtro" data-act="tRapX" data-k="' + k + '">\u00d7</button>' : '') + '</div>' + panel('q:' + k, function () { return panRapido(c); }) + '</div>';
    }).join('') + '<div class="cd-dd"><button class="qf-pin" data-act="tMenu" data-k="pin">+ Anclar</button>' + panel('pin', function () { return '<div class="dd-title">Filtros a la vista</div>' + T.ord.filter(filtrable).map(function (c) { var on = st.pinned.indexOf(c.k) >= 0; return '<button class="dd-item ' + (on ? 'on' : '') + '" data-act="tPin" data-k="' + c.k + '">' + I(on ? 'check' : 'pin') + h(c.l) + med(c) + '</button>'; }).join(''); }) + '</div></div>';
    x += '<span id="t-act">' + activos() + '</span><span class="cd-spacer"></span><label class="cd-search">' + I('search') + '<input id="t-q" placeholder="Buscar en todas las columnas" value="' + h(S.q) + '" data-on="input:buscar"></label>';
    x += '<div class="seg">' + [['tabla', 'table', 'Tabla'], ['tarj', 'grid', 'Tarjetas'], ['reg', 'list', 'Registros']].map(function (v) { return '<button class="' + (S.vista === v[0] ? 'on' : '') + '" data-act="vw" data-x="' + v[0] + '">' + I(v[1]) + v[2] + '</button>'; }).join('') + '</div>';
    el.innerHTML = x;
  }
  function activos() {
    if (!(cuenta(T.st.tree) || Object.keys(T.st.quick).some(rapOn) || S.q || (S.sem && !T.reg))) { return ''; }
    return '<span class="cd-filter-active">' + M.num(filas().length) + ' de ' + M.num(T.rows.length) + '</span> <button class="cd-link" data-act="limpiar">Limpiar</button>';
  }
  function barra2() {
    var el = M.$('#t-b2'); if (!el) { return; }
    var st = T.st, nh = st.hidden.length, nSel = Object.keys(S.sel).length, x = '';
    x += dd('sort', 'sort', 'Ordenar' + (st.sorts.length ? ' (' + st.sorts.length + ')' : ''), st.sorts.length, 'Por una o varias columnas', function () { return '<div class="dd-title">Ordenar por</div>' + (st.sorts.length ? '' : '<div class="dd-empty">Sin orden aplicado.</div>') + st.sorts.map(function (s, i) { return '<div class="dd-row"><select class="in" style="flex:1" data-on="change:tOrdC" data-i="' + i + '">' + opts(s.k, filtrable) + '</select><button class="dd-dir" data-act="tOrdD" data-i="' + i + '">' + (nums(T.by[s.k]) ? (s.d > 0 ? '0\u21929' : '9\u21920') : s.d > 0 ? 'A\u2192Z' : 'Z\u2192A') + '</button><button class="dd-del" title="Quitar" data-act="tOrdX" data-i="' + i + '">\u00d7</button></div>'; }).join('') + '<button class="dd-add" data-act="tOrdN">+ Agregar orden</button>'; });
    x += dd('group', 'group', 'Agrupar' + (st.groups.length ? ' (' + st.groups.length + ')' : ''), st.groups.length, 'Agrupar con subtotales', function () { return '<div class="dd-title">Agrupar por</div>' + (st.groups.length ? '' : '<div class="dd-empty">Sin grupos. Al agrupar se ven los subtotales.</div>') + st.groups.map(function (g, i) { return '<div class="dd-row"><span class="muted" style="width:16px">' + (i + 1) + '.</span><select class="in" style="flex:1" data-on="change:tGruC" data-i="' + i + '">' + opts(g, agrupable) + '</select><button class="dd-del" title="Quitar" data-act="tGruX" data-i="' + i + '">\u00d7</button></div>'; }).join('') + (st.groups.length < 3 ? '<button class="dd-add" data-act="tGruN">+ Agregar grupo</button>' : ''); });
    x += dd('cols', 'columns', 'Columnas' + (nh ? ' (' + T.vis.length + '/' + T.cols.length + ')' : ''), false, 'Mover, mostrar u ocultar', function () { return '<div class="dd-title">Tambi\u00e9n puedes arrastrar el t\u00edtulo</div><div class="collist">' + T.ord.map(function (c, i) { var on = st.hidden.indexOf(c.k) < 0; return '<div class="colit"><button class="col-mv" title="Subir" data-act="tColM" data-i="' + i + '" data-d="-1" ' + (i ? '' : 'disabled') + '>\u25b2</button><button class="col-mv" title="Bajar" data-act="tColM" data-i="' + i + '" data-d="1" ' + (i < T.ord.length - 1 ? '' : 'disabled') + '>\u25bc</button><span class="col-name">' + h(c.l) + med(c) + '</span><button class="col-eye ' + (on ? 'on' : '') + '" data-act="tColV" data-k="' + c.k + '">' + (on ? 'Visible' : 'Oculta') + '</button></div>'; }).join('') + '</div><div class="dd-pie"><button class="btn btn-sm" data-act="tColT">Mostrar todas</button><button class="btn btn-sm" data-act="tColR">Restablecer</button></div>'; });
    x += dd('fija', 'pin', 'Columnas fijas' + (st.frozen ? ' (' + st.frozen + ')' : ''), st.frozen, 'Quedan quietas al desplazarte', function () { return '<div class="dd-title">Columnas fijas</div>' + [0, 1, 2, 3, 4].map(function (n) { return '<button class="dd-item ' + (st.frozen === n ? 'on' : '') + '" data-act="tFija" data-n="' + n + '">' + (n ? 'Hasta ' + h((T.vis[n - 1] || {}).l) : 'Ninguna') + '</button>'; }).join(''); });
    x += '<button class="cd-tbtn" data-act="tCampos" title="Crear columnas nuevas y c\u00e1lculos">' + I('plus') + '<span>Campos' + (st.campos.length ? ' (' + st.campos.length + ')' : '') + '</span></button>';
    if (st.groups.length) { x += '<span class="cd-sep"></span><button class="cd-tbtn" data-act="tAbreT">' + I('expand') + '<span>Expandir</span></button><button class="cd-tbtn" data-act="tCierraT">' + I('collapse') + '<span>Colapsar</span></button>'; }
    x += '<span class="cd-sep"></span>' + dd('exp', 'download', 'Exportar', false, 'Lo que se ve en la tabla', '<button class="dd-item" data-act="tExcel">' + I('sheet') + 'Excel</button><button class="dd-item" data-act="tCsv">' + I('file') + 'CSV</button>') + '<span class="cd-spacer"></span>';
    if (T.m.k === 'inv' && !T.reg) { x += '<button class="btn btn-sm ' + (nSel ? 'btn-primary' : '') + '" data-act="aprobar" ' + (nSel ? '' : 'disabled') + '>' + I('check') + (nSel ? 'Aprobar ' + nSel + ' y enviar a Compras' : 'Aprobar compra') + '</button>'; }
    el.innerHTML = x;
  }
  function barras() {
    var p = M.$('.dd-panel'), sc = p ? p.scrollTop : 0, ql = M.$('#t-ql'), qs = ql ? ql.scrollTop : 0, qt = M.$('#t-qs') ? M.$('#t-qs').value : '';
    barra1(); barra2();
    var np = M.$('.dd-panel'); if (np && p) { np.style.animation = 'none'; np.scrollTop = sc; }
    var nq = M.$('#t-ql'); if (nq && ql) { if (qt) { M.$('#t-qs').value = qt; nq.innerHTML = listaRapida(T.by[MEN.slice(2)], qt); } nq.scrollTop = qs; }
  }

  /* ---------------- Grilla ---------------- */
  var AG = { sum: 'Sumar', avg: 'Promedio', min: 'El menor', max: 'El mayor', no: 'Nada' }, AGC = { avg: 'prom. ', min: 'm\u00edn. ', max: 'm\u00e1x. ' };
  function agDe(c) { return nums(c) ? T.st.aggs[c.k] || c.ag || 'no' : 'no'; }
  function total(c, xs) {
    var a = agDe(c); if (a === 'no') { return null; }
    var v = xs.map(c.v).filter(function (q) { return q != null && isFinite(q); }); if (!v.length) { return null; }
    return a === 'min' ? Math.min.apply(null, v) : a === 'max' ? Math.max.apply(null, v) : v.reduce(function (s, q) { return s + q; }, 0) / (a === 'avg' ? v.length : 1);
  }
  function cls(c, i) { return (nums(c) ? 'num ' : '') + (i < T.st.frozen ? 'frz ' + (i === T.st.frozen - 1 ? 'frz-last ' : '') : '') + (flash === c.k ? 'nueva ' : ''); }
  function anc(c) { var w = T.st.anchos[c.k]; return w ? 'min-width:' + w + 'px;max-width:' + w + 'px;' : ''; }
  function chk() { return T.m.k === 'inv' && !T.reg; }
  function filaTot(xs, gran, lv) {
    var iL = T.vis.map(nums).indexOf(false); if (iL < 0) { iL = 0; }
    return '<tr class="' + (gran ? 'sub-grand' : 'cd-sub') + '">' + (chk() ? '<td class="ck ' + (T.st.frozen ? 'frz' : '') + '"></td>' : '') + T.vis.map(function (c, i) {
      var t = total(c, xs), s = t == null ? '' : '<b>' + (AGC[agDe(c)] ? '<small>' + AGC[agDe(c)] + '</small>' : '') + c.f(t) + '</b>';
      if (i === iL) { s = '<span class="cd-sub-lbl" style="padding-left:' + (lv || 0) * 18 + 'px">' + (gran ? (T.reg ? 'Total de estos ' : 'Total: ') : 'Subtotal: ') + M.num(xs.length) + ' ' + (xs.length === 1 ? T.uno : T.varios) + '</span> ' + s; }
      return '<td class="' + cls(c, i) + '" style="' + anc(c) + '">' + s + '</td>';
    }).join('') + '</tr>';
  }
  function fila(x) {
    var mk = T.st.marks[x.id], nt = T.st.notas[x.id];
    return '<tr class="' + (T.reg ? '' : 'row ') + (mk ? 'mk' : '') + '" style="' + (mk ? '--mk:' + mk : '') + '" data-ctx="' + x.id + '" ' + (T.reg ? '' : 'data-act="item" data-id="' + x.id + '"') + (nt ? ' title="' + h(nt) + '"' : '') + '>' +
      (chk() ? '<td class="ck ' + (T.st.frozen ? 'frz' : '') + '" data-act="marcar" data-id="' + x.id + '"><input type="checkbox" aria-label="Aprobar compra de ' + h(x.name) + '" ' + (S.sel[x.id] ? 'checked' : '') + (x.sug && !x.env ? '' : ' disabled') + '></td>' : '') +
      T.vis.map(function (c, i) { var ed = c.dyn && c.fl.t !== 'calc'; return '<td class="' + cls(c, i) + (ed ? 'ed' : '') + (T.st.anchos[c.k] ? ' corta' : '') + '" style="' + anc(c) + '"' + (ed ? ' data-act="nada"' : '') + '>' + (c.c ? c.c(x) : txt(c, x) === VACIO ? '<span class="muted">\u2014</span>' : h(txt(c, x))) + (nt && c === T.vis[0] ? ' <span class="nota-i">' + I('chat', 12) + '</span>' : '') + '</td>'; }).join('') + '</tr>';
  }
  function grupos(xs, lv, path) {
    var c = T.by[T.st.groups[lv]], ks = [], mp = {}, sp = T.vis.length + (chk() ? 1 : 0);
    xs.forEach(function (x) { var k = grp(c, x); if (!mp[k]) { mp[k] = []; ks.push(k); } mp[k].push(x); });
    return ks.map(function (k) {
      var p = path + '|' + c.k + '=' + k, cer = !!T.st.cerr[p], gs = mp[k], al = T.reg ? 0 : gs.filter(function (x) { return x.sem[0] === 'rose'; }).length;
      var tt = cer ? T.vis.filter(function (q) { return agDe(q) === 'sum'; }).slice(0, 3).map(function (q) { var t = total(q, gs); return t == null ? '' : '<span class="grp-meta">' + h(q.l) + ': ' + q.f(t) + '</span>'; }).join('') : '';
      return '<tr class="grp l' + (lv + 1) + (cer ? ' closed' : '') + '" data-act="tGrupo" data-p="' + h(p) + '"><td colspan="' + sp + '"><span class="grp-in" style="padding-left:' + lv * 18 + 'px"><span class="grp-tw">\u25be</span><span class="muted" style="font-weight:600">' + h(c.l) + ':</span> ' + h(k) + ' <span class="grp-n">' + gs.length + '</span>' + (al ? '<span class="pill t-rose">' + al + (al === 1 ? ' pide atenci\u00f3n' : ' piden atenci\u00f3n') + '</span>' : '') + tt + '</span></td></tr>' +
        (cer ? '' : (lv + 1 < T.st.groups.length ? grupos(gs, lv + 1, p) : gs.map(fila).join('')) + filaTot(gs, false, lv));
    }).join('');
  }
  function grilla() {
    var el = M.$('#grid'); if (!el) { return; }
    var w = M.$('.grid-wrap', el), sc = w ? [w.scrollTop, w.scrollLeft] : null, xs = filas(), st = T.st;
    if (S.vista === 'tarj') { el.innerHTML = tarjetas(xs); return; }
    var th = (chk() ? '<th class="ck ' + (st.frozen ? 'frz' : '') + '"></th>' : '') + T.vis.map(function (c, i) {
      var s = st.sorts.filter(function (q) { return q.k === c.k; })[0], n = st.sorts.indexOf(s);
      return '<th draggable="true" data-col="' + c.k + '" class="' + cls(c, i) + '" style="' + anc(c) + '"><span class="th"><span ' + (c.t === 'graf' ? '' : 'data-act="tOrd" data-k="' + c.k + '" style="cursor:pointer" ') + 'title="' + h(c.d || (c.t === 'graf' ? '' : 'Clic: ordenar. May\u00fas + clic: ordenar tambi\u00e9n por esta')) + '">' + h(c.l) + '</span>' + (s ? '<span class="sort">' + (s.d > 0 ? '\u25b2' : '\u25bc') + (st.sorts.length > 1 ? n + 1 : '') + '</span>' : '') + (c.dyn ? '<span class="tag-dyn" title="' + (c.fl.t === 'calc' ? 'C\u00e1lculo: ' + h(c.fl.formula) : 'Campo creado por ti') + '">' + (c.fl.t === 'calc' ? '\u0192' : 'A') + '</span>' : '') + '<button class="caret" title="Opciones de la columna" data-act="tColMenu" data-k="' + c.k + '">\u25be</button></span><span class="cd-rz" title="Arrastra para cambiar el ancho"></span></th>';
    }).join('');
    var sp = T.vis.length + (chk() ? 1 : 0), b = !xs.length ? '<tr><td colspan="' + sp + '" class="vacio">Nada coincide con el filtro. <button class="cd-link" data-act="limpiar">Quitar filtros</button></td></tr>' : (st.groups.length ? grupos(xs, 0, '') : xs.map(fila).join('')) + filaTot(xs, true, 0);
    el.innerHTML = '<div class="grid-wrap" id="gwrap"><table class="cd-grid"><thead><tr>' + th + '</tr></thead><tbody>' + b + '</tbody></table></div><div class="grid-foot"><span>' + (T.reg ? 'Los 40 registros m\u00e1s recientes de ' + M.num(T.m.regs) : M.pl(xs.length, T.m) + ' de ' + T.rows.length) + '</span><span>' + (T.reg ? T.m.reg && T.m.reg.pie || 'Un Hist\u00f3rico se consulta, no se edita celda por celda' : 'Clic en una fila para ver c\u00f3mo se calcul\u00f3. Clic derecho para marcarla o dejar una nota') + '</span></div>' +
      st.campos.filter(function (f) { return f.t === 'look'; }).map(function (f) { return '<datalist id="cl-' + f.key + '">' + (CONT[f.tabla] || []).map(function (o) { return '<option value="' + h(o) + '">'; }).join('') + '</datalist>'; }).join('');
    w = M.$('.grid-wrap', el); if (sc) { w.scrollTop = sc[0]; w.scrollLeft = sc[1]; }
    fijas(); cables();
  }
  function fijas() {
    var on = T.st.frozen && window.innerWidth > 760, ls = [], l = 0;
    M.$$('#gwrap thead th.frz').forEach(function (t) { ls.push(l); l += t.offsetWidth; });
    M.$$('#gwrap tr:not(.grp)').forEach(function (tr) { M.$$('.frz', tr).forEach(function (td, i) { if (on) { td.style.left = ls[i] + 'px'; } else { td.style.position = 'static'; if (td.tagName === 'TH') { td.style.position = ''; td.style.zIndex = 3; } } }); });
  }
  var lleva = null;
  function cables() {
    M.$$('#gwrap thead th[data-col]').forEach(function (t) {
      var k = at(t, 'col');
      t.addEventListener('dragstart', function (e) { lleva = k; e.dataTransfer.effectAllowed = 'move'; e.dataTransfer.setData('text/plain', k); });
      t.addEventListener('dragover', function (e) { if (lleva) { e.preventDefault(); t.classList.add('over'); } });
      t.addEventListener('dragleave', function () { t.classList.remove('over'); });
      t.addEventListener('dragend', function () { lleva = null; });
      t.addEventListener('drop', function (e) { e.preventDefault(); if (!lleva || lleva === k) { return; } var o = T.st.order, a = o.indexOf(lleva), b = o.indexOf(k); o.splice(a, 1); o.splice(b, 0, lleva); lleva = null; guarda(); pinta(); });
      var z = M.$('.cd-rz', t);
      z.addEventListener('mousedown', function (e) {
        e.preventDefault(); e.stopPropagation(); t.draggable = false; var x0 = e.clientX, w0 = t.offsetWidth, w = w0;
        function mv(q) { w = Math.max(60, w0 + q.clientX - x0); t.style.minWidth = t.style.maxWidth = w + 'px'; }
        function up() { document.removeEventListener('mousemove', mv); document.removeEventListener('mouseup', up); t.draggable = true; if (w !== w0) { T.st.anchos[k] = Math.round(w); guarda(); grilla(); } }
        document.addEventListener('mousemove', mv); document.addEventListener('mouseup', up);
      });
      z.addEventListener('dblclick', function () { delete T.st.anchos[k]; guarda(); grilla(); });
    });
  }
  function tarjetas(xs) {
    var gc = T.by[T.st.groups[0]], ult = null, ns = T.vis.filter(nums).slice(0, 3);
    if (!xs.length) { return '<div class="vacio">Nada coincide con el filtro. <button class="cd-link" data-act="limpiar">Quitar filtros</button></div>'; }
    return '<div class="cards">' + xs.map(function (x) {
      var H = '', g = gc && grp(gc, x); if (gc && g !== ult) { ult = g; H = '<div class="grp-title">' + h(gc.l) + ': ' + h(g) + '</div>'; }
      return H + '<div class="eq-card" data-act="item" data-id="' + x.id + '"><div class="row2"><span class="code">' + x.code + '</span>' + M.semPill(x.sem) + '</div><div class="t">' + h(x.name) + '</div><div class="tj-g">' + M.mini(x.y, x.p, M.col(x.usa), 220, 54) + '</div>' + ns.map(function (c) { return '<div class="row2"><span class="muted">' + h(c.l) + '</span><b>' + h(txt(c, x) === VACIO ? '' : txt(c, x)) + '</b></div>'; }).join('') + '</div>';
    }).join('') + '</div>';
  }
  function pinta() { arma(); kpis(); barras(); grilla(); }
  M.tabla = { pinta: pinta, cierra: function () { MEN = null; } };
  M.closeMenus = function () { if (!MEN) { return false; } MEN = null; barras(); return true; };

  /* ---------------- Acciones ---------------- */
  ACT.tMenu = function (el) { var k = at(el, 'k'); MEN = MEN === k ? null : k; barras(); };
  ACT.tCierra = function () { MEN = null; barras(); };
  ACT.fSem = function (el) { S.sem = at(el, 's') || null; pinta(); };
  ACT.vw = function (el) { S.vista = at(el, 'x'); MEN = null; M.pintaTab(); };
  ACT.limpiar = function () { S.q = ''; S.sem = null; T.st.quick = {}; T.st.tree = null; T.st.activo = null; pinta(); };
  ON.buscar = function (el) { S.q = el.value; kpis(); grilla(); M.$('#t-act').innerHTML = activos(); };
  ON.tRap = function (el) { var k = at(el, 'k'), v = at(el, 'v'), a = T.st.quick[k] || (T.st.quick[k] = []), i = a.indexOf(v); if (i >= 0) { a.splice(i, 1); } else { a.push(v); } T.st.activo = null; kpis(); barras(); grilla(); };
  ON.tRapBus = function (el) { M.$('#t-ql').innerHTML = listaRapida(T.by[at(el, 'k')], el.value); };
  ON.tRango = function (el) { var k = at(el, 'k'), q = T.st.quick[k] || (T.st.quick[k] = {}); q[at(el, 'p')] = el.value; kpis(); barras(); grilla(); };
  ACT.tRapX = function (el) { delete T.st.quick[at(el, 'k')]; pinta(); };
  ACT.tPin = function (el) { var k = at(el, 'k'), a = T.st.pinned, i = a.indexOf(k); if (i >= 0) { a.splice(i, 1); delete T.st.quick[k]; } else { a.push(k); } guarda(); pinta(); };
  function sorts(f) { f(T.st.sorts); guarda(); pinta(); }
  ON.tOrdC = function (el) { sorts(function (s) { s[+at(el, 'i')].k = el.value; }); };
  ACT.tOrdD = function (el) { sorts(function (s) { s[+at(el, 'i')].d *= -1; }); };
  ACT.tOrdX = function (el) { sorts(function (s) { s.splice(+at(el, 'i'), 1); }); };
  ACT.tOrdN = function () { sorts(function (s) { var c = T.ord.filter(function (q) { return filtrable(q) && !s.some(function (z) { return z.k === q.k; }); })[0]; if (c) { s.push({ k: c.k, d: 1 }); } }); };
  ACT.tOrd = function (el, e) {
    var k = at(el, 'k'); sorts(function (s) {
      var q = s.filter(function (z) { return z.k === k; })[0], solo = s.length === 1;
      if (e.shiftKey) { if (!q) { s.push({ k: k, d: 1 }); } else if (q.d > 0) { q.d = -1; } else { s.splice(s.indexOf(q), 1); } return; }
      var d = q && solo ? q.d : 0; s.length = 0; if (d >= 0) { s.push({ k: k, d: d ? -1 : 1 }); }
    });
  };
  function grups(f) { f(T.st.groups); T.st.cerr = {}; guarda(); pinta(); }
  ON.tGruC = function (el) { grups(function (g) { var i = +at(el, 'i'); if (g.indexOf(el.value) < 0) { g[i] = el.value; } }); };
  ACT.tGruX = function (el) { grups(function (g) { g.splice(+at(el, 'i'), 1); }); };
  ACT.tGruN = function () { grups(function (g) { var p = ['grupo', 'sem', 'prov', 'abc', 'met'], c = p.map(function (k) { return T.by[k]; }).concat(T.ord).filter(function (q) { return q && agrupable(q) && g.indexOf(q.k) < 0; })[0]; if (c) { g.push(c.k); } }); };
  ACT.tGrupo = function (el) { var p = at(el, 'p'); T.st.cerr[p] = !T.st.cerr[p]; grilla(); };
  ACT.tAbreT = function () { T.st.cerr = {}; grilla(); };
  ACT.tCierraT = function () { var c = T.by[T.st.groups[0]]; filas().forEach(function (x) { T.st.cerr['|' + c.k + '=' + grp(c, x)] = true; }); grilla(); };
  ACT.tColM = function (el) { var o = T.st.order, i = +at(el, 'i'), d = +at(el, 'd'), t = o[i]; o[i] = o[i + d]; o[i + d] = t; guarda(); pinta(); };
  ACT.tColV = function (el) { var k = at(el, 'k'), a = T.st.hidden, i = a.indexOf(k); if (i >= 0) { a.splice(i, 1); } else if (T.vis.length > 1) { a.push(k); } guarda(); pinta(); };
  ACT.tColT = function () { T.st.hidden = []; guarda(); pinta(); };
  ACT.tColR = function () { T.st.hidden = T.base.filter(function (c) { return c.hid; }).map(function (c) { return c.k; }); T.st.order = null; T.st.anchos = {}; T.st.labels = {}; T.st.aggs = {}; arma(); guarda(); pinta(); };
  ACT.tFija = function (el) { T.st.frozen = +at(el, 'n'); MEN = null; guarda(); pinta(); };

  /* Menu del titulo de la columna */
  function ctx(x, y, html) {
    M.$$('.ctx, .ctx-ov').forEach(function (n) { n.remove(); });
    var ov = document.createElement('div'), box = document.createElement('div'), fin = function () { ov.remove(); box.remove(); };
    ov.className = 'dd-overlay ctx-ov'; ov.onclick = fin; ov.oncontextmenu = function (e) { e.preventDefault(); fin(); }; box.className = 'ctx'; box.innerHTML = html;
    box.addEventListener('click', function (e) { if (e.target.closest('[data-act]')) { setTimeout(fin, 0); } });
    document.body.appendChild(ov); document.body.appendChild(box);
    box.style.left = Math.max(8, Math.min(x, window.innerWidth - box.offsetWidth - 8)) + 'px'; box.style.top = Math.max(8, Math.min(y, window.innerHeight - box.offsetHeight - 8)) + 'px';
  }
  ACT.tColMenu = function (el, e) {
    e.stopPropagation(); var k = at(el, 'k'), c = T.by[k], r = el.getBoundingClientRect(), a = agDe(c), it = function (act, ico, l, ex) { return '<button class="dd-item" data-act="' + act + '" data-k="' + k + '" ' + (ex || '') + '>' + I(ico) + l + '</button>'; };
    ctx(r.left - 120, r.bottom + 6, '<div class="dd-title">' + h(c.l) + '</div>' +
      (c.t === 'graf' ? '' : it('tcOrd', 'up', nums(c) ? 'Ordenar de menor a mayor' : 'Ordenar de la A a la Z', 'data-d="1"') + it('tcOrd', 'down', nums(c) ? 'Ordenar de mayor a menor' : 'Ordenar de la Z a la A', 'data-d="-1"')) +
      (agrupable(c) ? it('tcGru', 'group', T.st.groups.indexOf(k) >= 0 ? 'Quitar el grupo' : 'Agrupar por esta columna') : '') +
      (filtrable(c) ? it('tPin', 'filter', T.st.pinned.indexOf(k) >= 0 ? 'Quitar el filtro de la vista' : 'Anclar como filtro') : '') + it('tcFija', 'pin', 'Fijar hasta esta columna') +
      (nums(c) ? '<div class="dd-sep"></div><div class="dd-title">En los totales</div><div class="ag-g">' + Object.keys(AG).map(function (q) { return '<button class="' + (a === q ? 'on' : '') + '" data-act="tcAg" data-k="' + k + '" data-a="' + q + '">' + AG[q] + '</button>'; }).join('') + '</div>' : '') +
      '<div class="dd-sep"></div>' + (c.dyn ? it('tCampos', 'settings', 'Configurar este campo') : it('tcEti', 'edit', 'Cambiar el t\u00edtulo')) + it('tcOcu', 'eye', 'Ocultar columna'));
  };
  ACT.tcOrd = function (el) { T.st.sorts = [{ k: at(el, 'k'), d: +at(el, 'd') }]; guarda(); pinta(); };
  ACT.tcGru = function (el) { var k = at(el, 'k'); grups(function (g) { var i = g.indexOf(k); if (i >= 0) { g.splice(i, 1); } else { g.push(k); } }); };
  ACT.tcFija = function (el) { T.st.frozen = T.vis.indexOf(T.by[at(el, 'k')]) + 1; guarda(); pinta(); };
  ACT.tcOcu = function (el) { if (T.vis.length > 1) { T.st.hidden.push(at(el, 'k')); } guarda(); pinta(); };
  ACT.tcAg = function (el) { T.st.aggs[at(el, 'k')] = at(el, 'a'); guarda(); pinta(); };
  ACT.tcEti = function (el) { var k = at(el, 'k'), c = T.by[k]; pide('Cambiar el t\u00edtulo', 'T\u00edtulo de la columna', c.l, function (v) { if (v === (c.l0 || c.l)) { delete T.st.labels[k]; } else { T.st.labels[k] = v; } guarda(); pinta(); }); };

  /* Clic derecho: color y nota */
  document.addEventListener('contextmenu', function (e) {
    var tr = e.target.closest('tr[data-ctx]'); if (!tr) { return; }
    e.preventDefault(); var id = at(tr, 'ctx'), nt = T.st.notas[id] || '';
    ctx(e.clientX, e.clientY, '<div class="dd-title">Marcar fila</div><div class="sw">' + ['#E11D48', '#C77A06', '#EAB308', '#16A34A', '#2563EB', '#7C3AED', '#64748B'].map(function (c) { return '<button style="background:' + c + '" data-act="tColor" data-id="' + id + '" data-c="' + c + '"></button>'; }).join('') + '</div><button class="dd-item" data-act="tColor" data-id="' + id + '" data-c="">' + I('x') + 'Quitar color</button><div class="dd-sep"></div><div class="dd-title">Nota</div><textarea class="in" id="t-nota" rows="2" style="width:100%" placeholder="Se ve al pasar el mouse">' + h(nt) + '</textarea><button class="dd-add" data-act="tNota" data-id="' + id + '">Guardar nota</button>');
  });
  ACT.tColor = function (el) { var id = at(el, 'id'), c = at(el, 'c'); if (c) { T.st.marks[id] = c; } else { delete T.st.marks[id]; } guarda(); grilla(); };
  ACT.tNota = function (el) { var id = at(el, 'id'), v = M.$('#t-nota').value.trim(); if (v) { T.st.notas[id] = v; } else { delete T.st.notas[id]; } guarda(); grilla(); };

  /* Valores de los campos a medida */
  function pon(key, id, v) { (T.st.vals[key] = T.st.vals[key] || {})[id] = v; guarda(); }
  ON.tCelda = function (el) {
    AGC = {}; pon(at(el, 'f'), at(el, 'id'), el.type === 'checkbox' ? el.checked : el.value);
    setTimeout(function () { var a = document.activeElement, f = a && at(a, 'f'), id = a && at(a, 'id'); kpis(); grilla(); if (f) { var q = M.$('#gwrap [data-f="' + f + '"][data-id="' + id + '"]'); if (q) { q.focus(); } } }, 0);
  };
  ACT.tMulti = function (el) {
    var f = at(el, 'f'), id = at(el, 'id'), fl = T.st.campos.filter(function (q) { return q.key === f; })[0], v = (T.st.vals[f] || {})[id] || [], r = el.getBoundingClientRect();
    ctx(r.left, r.bottom + 4, '<div class="dd-title">' + h(fl.l) + '</div>' + fl.ops.map(function (o) { return '<label class="qf-check"><input type="checkbox" ' + (v.indexOf(o) >= 0 ? 'checked' : '') + ' data-on="change:tMultiV" data-f="' + f + '" data-id="' + id + '" data-v="' + h(o) + '"><span>' + h(o) + '</span></label>'; }).join(''));
  };
  ON.tMultiV = function (el) { var f = at(el, 'f'), id = at(el, 'id'), fl = T.st.campos.filter(function (q) { return q.key === f; })[0], a = ((T.st.vals[f] || {})[id] || []).slice(), i = a.indexOf(at(el, 'v')); if (i >= 0) { a.splice(i, 1); } else { a.push(at(el, 'v')); } pon(f, id, fl.ops.filter(function (o) { return a.indexOf(o) >= 0; })); grilla(); };

  /* ---------------- Filtros guardados y constructor ---------------- */
  function pide(t, l, v, cb) {
    var bg = M.modal('<div class="modal-head"><div><h3>' + t + '</h3></div><button class="modal-x" data-act="closeModal">\u00d7</button></div><div class="modal-body"><div class="fld"><label>' + l + '</label><input class="in" id="pd-i" value="' + h(v) + '"></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" id="pd-ok">Guardar</button></div>', 'sm'), i = M.$('#pd-i', bg);
    i.focus(); i.select(); function ok() { var q = i.value.trim(); if (q) { M.closeModal(bg); cb(q); } } M.$('#pd-ok', bg).onclick = ok; i.addEventListener('keydown', function (e) { if (e.key === 'Enter') { ok(); } });
  }
  function fil(el) { return T.st.saved.filter(function (f) { return f.id === at(el, 'id'); })[0]; }
  ACT.tAplica = function (el) { var f = fil(el); T.st.quick = copia(f.quick || {}); T.st.tree = f.tree ? copia(f.tree) : null; Object.keys(T.st.quick).forEach(function (k) { if (T.st.pinned.indexOf(k) < 0) { T.st.pinned.push(k); } }); T.st.activo = f.id; MEN = null; pinta(); };
  ACT.tGuardaF = function () { MEN = null; barras(); pide('Guardar filtro', 'Nombre', '', function (n) { var f = { id: M.uid('sf'), n: n, quick: copia(T.st.quick), tree: T.st.tree ? copia(T.st.tree) : null }; T.st.saved.push(f); T.st.activo = f.id; guarda(); pinta(); M.toast('Filtro guardado'); }); };
  ACT.tRenF = function (el) { var f = fil(el); pide('Renombrar filtro', 'Nombre', f.n, function (n) { f.n = n; guarda(); pinta(); }); };
  ACT.tDelF = function (el) { var f = fil(el); T.st.saved.splice(T.st.saved.indexOf(f), 1); if (T.st.activo === f.id) { T.st.activo = null; } guarda(); pinta(); };
  var B = null;
  function cond() { var c = T.ord.filter(filtrable)[0]; return { f: c.k, o: OPS[c.t][0][0], v: '' }; }
  ACT.tFiltros = function () {
    MEN = null; barras(); B = T.st.tree ? copia(T.st.tree) : { op: 'and', items: [cond()] };
    M.modal('<div class="modal-head"><div class="module-icon">' + I('filter') + '</div><div><h3>Filtros</h3><p>Combina condiciones con Y / O, tambi\u00e9n sobre tus campos calculados.</p></div><button class="modal-x" data-act="closeModal">\u00d7</button></div><div class="modal-body" id="fb"></div><div class="modal-foot"><button class="btn btn-ghost" data-act="fbVacia">Vaciar</button><span class="sp"></span><button class="btn" data-act="fbGuarda">Aplicar y guardar</button><button class="btn btn-primary" data-act="fbAplica">Aplicar</button></div>', 'md'); fb();
  };
  function nodo(p) { var n = B; if (p) { p.split('.').forEach(function (i) { n = n.items[+i]; }); } return n; }
  function fbG(n, path, prof) {
    return '<div class="fb-group"><div class="fb-gh"><div class="fb-andor"><button class="' + (n.op === 'and' ? 'on' : '') + '" data-act="fbOp" data-p="' + path + '" data-v="and">Y</button><button class="' + (n.op === 'or' ? 'on' : '') + '" data-act="fbOp" data-p="' + path + '" data-v="or">O</button></div><span class="muted" style="font-size:12px">' + (n.op === 'and' ? 'Deben cumplirse todas' : 'Basta con una') + '</span><span class="cd-spacer"></span>' + (prof ? '<button class="dd-del" data-act="fbX" data-p="' + path + '" title="Quitar grupo">\u00d7</button>' : '') + '</div>' +
      n.items.map(function (it, i) {
        var p = path === '' ? String(i) : path + '.' + i; if (it.items) { return fbG(it, p, prof + 1); }
        var c = T.by[it.f] || T.ord[0], at2 = 'data-p="' + p + '" data-x="v"', val = it.o === 'empty' || it.o === 'nempty' ? '<span></span>' : c.t === 'text' ? '<input class="in" list="dl-' + p + '" value="' + h(it.v) + '" placeholder="Valor" data-on="input:fbSet" ' + at2 + '><datalist id="dl-' + p + '">' + Object.keys(T.rows.reduce(function (o, x) { o[txt(c, x)] = 1; return o; }, {})).sort().map(function (v) { return '<option value="' + h(v) + '">'; }).join('') + '</datalist>' : '<input class="in" type="' + (c.t === 'date' ? 'date' : 'number" step="any') + '" value="' + h(it.v) + '" placeholder="Valor" data-on="input:fbSet" ' + at2 + '>';
        return '<div class="fb-cond"><select class="in" data-on="change:fbSet" data-p="' + p + '" data-x="f">' + opts(c.k, filtrable) + '</select><select class="in" data-on="change:fbSet" data-p="' + p + '" data-x="o">' + OPS[c.t].map(function (o) { return '<option value="' + o[0] + '"' + (o[0] === it.o ? ' selected' : '') + '>' + o[1] + '</option>'; }).join('') + '</select>' + val + '<button class="dd-del" title="Quitar" data-act="fbX" data-p="' + p + '">\u00d7</button></div>';
      }).join('') + '<div class="fb-acts"><button class="btn btn-sm" data-act="fbN" data-p="' + path + '">' + I('plus') + 'Condici\u00f3n</button>' + (prof < 2 ? '<button class="btn btn-sm btn-ghost" data-act="fbNG" data-p="' + path + '">' + I('layers') + 'Grupo</button>' : '') + '</div></div>';
  }
  function fbCta() { return 'Quedan <b>' + T.rows.filter(function (x) { return cumple(B, x); }).length + '</b> de ' + T.rows.length + ' ' + T.varios; }
  function fb() { M.$('#fb').innerHTML = fbG(B, '', 0) + '<div class="note">' + I('eye') + '<span id="fb-n">' + fbCta() + '</span></div>'; }
  ACT.fbOp = function (el) { nodo(at(el, 'p')).op = at(el, 'v'); fb(); };
  ACT.fbN = function (el) { nodo(at(el, 'p')).items.push(cond()); fb(); };
  ACT.fbNG = function (el) { nodo(at(el, 'p')).items.push({ op: 'or', items: [cond()] }); fb(); };
  ACT.fbX = function (el) { var p = at(el, 'p').split('.'), i = +p.pop(); nodo(p.join('.')).items.splice(i, 1); fb(); };
  ON.fbSet = function (el) { var n = nodo(at(el, 'p')), x = at(el, 'x'); n[x] = el.value; if (x === 'f') { n.o = OPS[T.by[el.value].t][0][0]; n.v = ''; } if (x !== 'v') { fb(); } else { M.$('#fb-n').innerHTML = fbCta(); } };
  ACT.fbVacia = function () { B = { op: 'and', items: [] }; fb(); };
  ACT.fbAplica = function (el) { T.st.tree = cuenta(B) ? B : null; T.st.activo = null; M.closeModal(el.closest('.modal-bg')); pinta(); };
  ACT.fbGuarda = function (el) { ACT.fbAplica(el); ACT.tGuardaF(); };

  /* ---------------- Editor de campos y calculos ---------------- */
  var C = null;
  ACT.tCampos = function (el) {
    var k = at(el, 'k'); MEN = null; barras();
    C = { l: copia(T.st.campos), sel: k ? k.replace('dyn:', '') : (T.st.campos[0] || {}).key, sucio: false };
    C.l.forEach(function (f) { f.id = f.key; });
    M.modal('<div class="modal-head"><div class="module-icon">' + I('columns') + '</div><div><h3>Campos de la tabla</h3><p>' + (T.reg ? 'C\u00e1lculos sobre los registros.' : 'Columnas nuevas y c\u00e1lculos para ' + h(T.m.nombre) + '.') + '</p></div><button class="modal-x" data-act="closeModal">\u00d7</button></div><div class="cp"><div class="cp-l" id="cp-l"></div><div class="cp-r" id="cp-r"></div></div><div class="modal-foot"><span class="cp-e" id="cp-e"></span><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="cpGuarda">Guardar</button></div>', 'ancho');
    cp();
  };
  function sel() { return C.l.filter(function (f) { return f.id === C.sel; })[0]; }
  function cp() { cpL(); cpR(); }
  function cpL() {
    M.$('#cp-l').innerHTML = '<button class="dd-add" data-act="cpN">+ Campo nuevo</button><div class="cp-s">Creados por ti</div>' + (C.l.length ? '' : '<div class="dd-empty">Todav\u00eda no hay campos.</div>') +
      C.l.map(function (f, i) { return '<div class="cp-i ' + (f.id === C.sel ? 'on' : '') + '" data-act="cpSel" data-k="' + f.id + '"><span class="cp-o">' + (f.t === 'calc' ? '\u0192' : i + 1) + '</span><span class="cp-n"><b>' + h(f.l || 'Sin nombre') + '</b><small>' + TIPOS[f.t] + '</small></span><button class="saved-ico" title="Subir" data-act="cpMv" data-i="' + i + '" data-d="-1" ' + (i ? '' : 'disabled') + '>\u2191</button><button class="saved-ico" title="Eliminar" data-act="cpX" data-i="' + i + '">' + I('trash') + '</button></div>'; }).join('') +
      '<div class="cp-s sis">Del sistema</div>' + T.base.filter(function (c) { return c.t !== 'graf'; }).map(function (c) { return '<div class="cp-i sis"><span class="cp-o">' + I(nums(c) ? 'hash' : c.t === 'date' ? 'calendar' : 'txt', 12) + '</span><span class="cp-n"><b>' + h(c.l) + '</b>' + (c.ref ? '<small>{' + c.ref + '}</small>' : '') + '</span></div>'; }).join('');
  }
  function cpR() {
    var f = sel(), R = M.$('#cp-r');
    if (!f) { R.innerHTML = '<div class="cp-v">' + I('calc', 34) + '<b>Crea una columna nueva</b><span>Puede ser un dato que escribes o un c\u00e1lculo con las otras columnas.</span><button class="btn btn-primary btn-sm" data-act="cpN">' + I('plus') + 'Campo nuevo</button></div>'; return; }
    var S1 = function (p, l, ops) { return '<div class="fld"><label>' + l + '</label><select class="in" data-on="change:cpSet" data-x="' + p + '">' + ops.map(function (o) { return '<option value="' + o[0] + '"' + (String(f[p]) === String(o[0]) ? ' selected' : '') + '>' + o[1] + '</option>'; }).join('') + '</select></div>'; };
    var x = '<div class="cp-g"><div class="fld"><label>Nombre</label><input class="in" id="cp-nom" value="' + h(f.l) + '" placeholder="Nombre de la columna" data-on="input:cpSet" data-x="l"></div>' + (T.reg ? '<div class="fld"><label>Tipo</label><input class="in" value="Calculado" disabled></div>' : S1('t', 'Tipo', Object.keys(TIPOS).map(function (k) { return [k, TIPOS[k]]; }))) + '</div>';
    if (f.t === 'calc') { x += '<div class="cp-m"><div class="seg">' + [['formula', 'calc', 'Escribir la f\u00f3rmula'], ['cond', 'flow', 'Armar con condiciones']].map(function (o) { return '<button class="' + ((f.modo || 'formula') === o[0] ? 'on' : '') + '" data-act="cpModo" data-v="' + o[0] + '">' + I(o[1]) + o[2] + '</button>'; }).join('') + '</div></div>' + (f.modo === 'cond' ? condHtml(f) : formHtml(f)) + '<div id="cp-p"></div>'; }
    if (f.t === 'sel' || f.t === 'multi') { x += '<div class="fld"><label>Opciones, separadas por coma</label><input class="in" value="' + h((f.ops || []).join(', ')) + '" placeholder="Alta, Media, Baja" data-on="input:cpSet" data-x="ops"></div>'; }
    if (f.t === 'look') { x += S1('tabla', 'Tabla del Contenedor', [['', 'Elige una tabla']].concat(Object.keys(CONT).map(function (k) { return [k, k]; }))); }
    if (f.t === 'calc' || f.t === 'num') { x += '<div class="cp-g tres" id="cp-fmt">' + S1('fmt', 'Se muestra como', [['num', 'N\u00famero'], ['pesos', 'Pesos'], ['pct', 'Porcentaje']]) + S1('dec', 'Decimales', [[0, '0'], [1, '1'], [2, '2']]) + S1('ag', 'En los totales', Object.keys(AG).map(function (k) { return [k, AG[k]]; })) + '</div>'; }
    x += '<div class="fld"><label>Descripci\u00f3n (opcional)</label><input class="in" value="' + h(f.d) + '" placeholder="Se ve al pasar el mouse por el t\u00edtulo" data-on="input:cpSet" data-x="d"></div><label class="cp-ck"><input type="checkbox" ' + (f.filtro !== false ? 'checked' : '') + ' data-on="change:cpSet" data-x="filtro">Ofrecer como filtro</label>';
    R.innerHTML = x; cpP();
  }
  function camposDe(f) { return T.base.filter(function (c) { return c.ref; }).map(function (c) { return [c.ref, c.l, tipoRef(c.ref, C.l)]; }).concat(C.l.filter(function (q) { return q !== f && q.l; }).map(function (q) { return [q.key, q.l, tipoRef(q.key, C.l), 1]; })); }
  function formHtml(f) {
    var b = function (v, l, c, fn) { return '<button class="' + (c || '') + '" ' + (fn ? 'title="' + h(M.FUNCIONES[fn][2]) + '" data-fn="' + fn + '" ' : '') + 'data-act="cpMete" data-v="' + h(v) + '">' + h(l) + '</button>'; }, fs = function (a) { return a.map(function (n) { return b(n + (n === 'HOY' ? '()' : '('), n, 'fn', n); }).join(''); };
    return '<div class="fld"><label>F\u00f3rmula</label><textarea class="in cp-f" id="cp-f" rows="3" spellcheck="false" placeholder="SI({compra} > 100, &quot;Pedir&quot;, &quot;Esperar&quot;)" data-on="input:cpSet" data-x="formula">' + h(f.formula) + '</textarea></div><div class="cp-ops">' + [['+', '+'], ['\u2212', '-'], ['\u00d7', '*'], ['\u00f7', '/'], ['(', '('], [')', ')'], ['>', '>'], ['<', '<'], ['=', '=']].map(function (o) { return b(' ' + o[1] + ' ', o[0]); }).join('') + b(', ', ',') + '</div>' +
      '<div class="cp-fg">' + [['Condiciones', ['SI', 'SEGUN', 'Y', 'O', 'NO', 'ENTRE', 'CONTIENE', 'VACIO']], ['N\u00fameros', ['SUM', 'MIN', 'MAX', 'ABS', 'ROUND']], ['Toda la columna', ['TOTAL', 'PROMEDIO', 'PUESTO']], ['Fechas', ['HOY', 'DIAS']]].map(function (q) { return '<div class="cp-fs"><span>' + q[0] + '</span>' + fs(q[1]) + '</div>'; }).join('') + '</div><div class="cp-ay" id="cp-ay"></div>' +
      '<div class="cp-cs">' + camposDe(f).map(function (c) { return '<button class="' + (c[3] ? 'mio' : '') + '" title="{' + c[0] + '}" data-act="cpMete" data-v="{' + c[0] + '}">' + h(c[1]) + '</button>'; }).join('') + '</div>';
  }
  var TONOS = [['', 'Sin color'], ['rose', 'Rojo'], ['amber', 'Amarillo'], ['green', 'Verde'], ['blue', 'Azul'], ['violet', 'Morado'], ['slate', 'Gris']];
  function tonos(c, attr) { return '<span class="cn-t">' + TONOS.map(function (t) { return '<button class="' + ((c || '') === t[0] ? 'on ' : '') + (t[0] ? '' : 'nin') + '" title="' + t[1] + '" style="' + (t[0] ? 'background:var(--t-' + t[0] + ')' : '') + '" ' + attr + ' data-c="' + t[0] + '"></button>'; }).join('') + '</span>'; }
  function condNueva() { var c = camposDe(sel()).filter(function (q) { return q[2] === 'num'; })[0]; return { f: c[0], o: '>', v: '', r: '' }; }
  function casoNuevo() { return { op: 'Y', cs: [condNueva()], r: '', c: '' }; }
  function condHtml(f) {
    var cs = camposDe(f), op = function (a, s) { return a.map(function (o) { return '<option value="' + o[0] + '"' + (o[0] === s ? ' selected' : '') + '>' + h(o[1]) + '</option>'; }).join(''); };
    var fila = function (q, i, j, caso) {
      var t = (cs.filter(function (c) { return c[0] === q.f; })[0] || ['', '', 'num'])[2], d = 'data-i="' + i + '" data-j="' + j + '"', sv = SINV.test(q.o), bc = t === 'txt' && T.base.filter(function (c) { return c.ref === q.f; })[0];
      var mas = (t === 'fec' ? [['@hoy', 'hoy']] : []).concat(cs.filter(function (c) { return c[2] === t && c[0] !== q.f; }).map(function (c) { return [c[0], c[1]]; }));
      return '<div class="cn-q">' + (j ? '<button class="cn-yo" data-act="cnYO" data-i="' + i + '" title="Cambiar entre Y y O">' + caso.op + '</button>' : '<b class="cn-l">' + (i ? 'Si no, pero' : 'Si') + '</b>') + '<select class="in" aria-label="Campo" data-on="change:cnSet" ' + d + ' data-x="f">' + op(cs, q.f) + '</select><select class="in" aria-label="Comparaci\u00f3n" data-on="change:cnSet" ' + d + ' data-x="o">' + op(COPS[t], q.o) + '</select>' +
        (sv ? '<span class="cn-v"></span>' : '<span class="cn-v"><select class="in" aria-label="Contra qu\u00e9" data-on="change:cnSet" ' + d + ' data-x="r">' + op([['', 'este valor']].concat(mas), q.r) + '</select>' + (q.r ? '' : '<input class="in" aria-label="Valor" ' + (t === 'num' ? 'type="number" step="any"' : t === 'fec' ? 'type="date"' : 'list="cn-' + i + '-' + j + '"') + ' value="' + h(q.v) + '" data-on="input:cnSet" ' + d + ' data-x="v">' + (bc ? '<datalist id="cn-' + i + '-' + j + '">' + Object.keys(T.rows.reduce(function (o, x) { o[txt(bc, x)] = 1; return o; }, {})).map(function (v) { return '<option value="' + h(v) + '">'; }).join('') + '</datalist>' : '')) + '</span>') +
        (caso.cs.length > 1 ? '<button class="dd-del" title="Quitar condici\u00f3n" data-act="cnQX" ' + d + '>\u00d7</button>' : '<span></span>') + '</div>';
    };
    return '<div class="cn">' + f.casos.map(function (q, i) {
      return '<div class="cn-c">' + q.cs.map(function (z, j) { return fila(z, i, j, q); }).join('') + '<div class="cn-r"><b class="cn-l">mostrar</b><input class="in" value="' + h(q.r) + '" placeholder="Un texto, un n\u00famero o = y un c\u00e1lculo" data-on="input:cnSet" data-i="' + i + '" data-x="res">' + tonos(q.c, 'data-act="cnTono" data-i="' + i + '"') + '<button class="btn btn-sm btn-ghost" data-act="cnQ" data-i="' + i + '">' + I('plus') + 'Condici\u00f3n</button>' + (f.casos.length > 1 ? '<button class="dd-del" title="Quitar caso" data-act="cnX" data-i="' + i + '">' + I('trash', 13) + '</button>' : '') + '</div></div>';
    }).join('') + '<button class="dd-add" data-act="cnMas">+ Otro caso</button><div class="cn-c fin"><div class="cn-r"><b class="cn-l">En los dem\u00e1s</b><input class="in" value="' + h(f.sino.r) + '" placeholder="Qu\u00e9 mostrar si nada se cumple" data-on="input:cnSet" data-i="n" data-x="res">' + tonos(f.sino.c, 'data-act="cnTono" data-i="n"') + '</div></div></div><code class="cn-f" id="cn-f"></code>';
  }
  function cpP() {
    var f = sel(), el = M.$('#cp-p'); if (!f || !el) { return; }
    AGC = {}; if (f.modo === 'cond') { arreglaCond(f, C.l); M.$('#cn-f').textContent = f.formula; }
    var e = revisa(Object.assign({}, f, { l: f.l || 'x' }), C.l), tc = tipoCalc(f, C.l), suave = !f.formula || (f.modo === 'cond' && /^Falta/.test(e || ''));
    if (M.$('#cp-fmt')) { M.$('#cp-fmt').style.display = !e && tc !== 'num' ? 'none' : ''; }
    if (e) { el.innerHTML = '<div class="cp-pv ' + (suave ? '' : 'mal') + '">' + I(suave ? 'calc' : 'alert', 16) + '<span>' + h(e) + '</span></div>'; return; }
    var val = T.rows.map(function (x) { return [x, calcula(f, x, C.l, [f.key])]; });
    if (tc === 'txt' || tc === 'si') {
      var n = {}, nom = {}; val.forEach(function (v) { var s = v[1] == null ? '' : typeof v[1] === 'boolean' ? (v[1] ? 'S\u00ed' : 'No') : String(v[1]); n[s] = (n[s] || 0) + 1; nom[s] = v[1]; });
      var ks = Object.keys(n).sort(function (a, b) { return n[b] - n[a]; });
      el.innerHTML = '<div class="cp-pv ok"><div class="cp-pt">As\u00ed quedan los ' + T.rows.length + ' ' + T.varios + '</div>' + ks.slice(0, 7).map(function (k) { return '<div class="row2"><span class="cp-res">' + (k === '' ? '<span class="muted">Vac\u00edo</span>' : pinta1(f, nom[k])) + (f.modo !== 'cond' && k !== '' ? tonos((f.col || {})[k], 'data-act="cpTono" data-r="' + h(k) + '"') : '') + '</span><span class="cp-ba"><i style="width:' + n[k] / T.rows.length * 100 + '%"></i></span><b>' + n[k] + '</b></div>'; }).join('') + (ks.length > 7 ? '<div class="muted">y ' + (ks.length - 7) + ' m\u00e1s</div>' : '') + '</div>'; return;
    }
    var fm = tc === 'fec' ? M.fd : fmtCampo(f), xs = val.filter(function (v) { return v[1]; }).slice(0, 3), nc = T.reg ? T.base.filter(function (c) { return c.t === 'text'; })[0] : T.by.name;
    if (!xs.length) { xs = val.slice(0, 3); }
    el.innerHTML = '<div class="cp-pv ok"><div class="cp-pt">As\u00ed queda</div>' + xs.map(function (v) { return '<div class="row2"><span>' + h(nc.v(v[0])) + '</span><b>' + (v[1] == null ? 'Vac\u00edo' : fm(v[1])) + '</b></div>'; }).join('') + '</div>';
  }
  ACT.cpModo = function (el) {
    var f = sel(), v = at(el, 'v'); if ((f.modo || 'formula') === v) { return; }
    if (v === 'cond') { if (!f.casos) { f.casos = [casoNuevo()]; f.sino = { r: '', c: '' }; } f.mano = f.formula; }
    else { var e = revisa(Object.assign({}, f, { l: 'x' }), C.l); if (e && f.mano != null) { f.formula = f.mano; } else if (e) { f.formula = ''; } }
    f.modo = v; cpR();
  };
  ACT.cpTono = function (el) { var f = sel(); f.col = f.col || {}; f.col[at(el, 'r')] = at(el, 'c'); cpP(); };
  ACT.cnTono = function (el) { var f = sel(), i = at(el, 'i'); (i === 'n' ? f.sino : f.casos[+i]).c = at(el, 'c'); cpR(); };
  ACT.cnYO = function (el) { var q = sel().casos[+at(el, 'i')]; q.op = q.op === 'Y' ? 'O' : 'Y'; cpR(); };
  ACT.cnQ = function (el) { sel().casos[+at(el, 'i')].cs.push(condNueva()); cpR(); };
  ACT.cnQX = function (el) { sel().casos[+at(el, 'i')].cs.splice(+at(el, 'j'), 1); cpR(); };
  ACT.cnMas = function () { sel().casos.push(casoNuevo()); cpR(); };
  ACT.cnX = function (el) { sel().casos.splice(+at(el, 'i'), 1); cpR(); };
  ON.cnSet = function (el) {
    var f = sel(), i = at(el, 'i'), x = at(el, 'x'); M.$('#cp-e').textContent = '';
    if (x === 'res') { (i === 'n' ? f.sino : f.casos[+i]).r = el.value; cpP(); return; }
    var q = f.casos[+i].cs[+at(el, 'j')]; q[x] = el.value;
    if (x === 'f') { q.o = COPS[tipoRef(q.f, C.l) || 'num'][0][0]; q.v = ''; q.r = ''; }
    if (x === 'v') { cpP(); } else { cpR(); }
  };
  function claveNueva(f) { var b = M.slug(f.l || 'campo'), k = b, i = 2, u = function (q) { return T.base.some(function (c) { return c.ref === q; }) || C.l.some(function (o) { return o !== f && o.key === q; }); }; while (u(k)) { k = b + '_' + i++; } return k; }
  ACT.cpN = function () { var f = { id: M.uid('n'), key: '', l: '', t: 'calc', formula: '', fmt: 'num', dec: 0, ag: 'sum', filtro: true, d: '', nuevo: true, modo: 'formula' }; f.key = claveNueva(f); C.l.push(f); C.sel = f.id; cp(); M.$('#cp-nom').focus(); };
  ACT.cpSel = function (el) { C.sel = at(el, 'k'); cp(); };
  ACT.cpMv = function (el, e) { e.stopPropagation(); var i = +at(el, 'i'), t = C.l[i]; C.l[i] = C.l[i - 1]; C.l[i - 1] = t; cpL(); };
  ACT.cpX = function (el, e) { e.stopPropagation(); var f = C.l.splice(+at(el, 'i'), 1)[0]; if (f.id === C.sel) { C.sel = (C.l[0] || {}).id; } cp(); };
  ON.cpSet = function (el) {
    var f = sel(), p = at(el, 'x'); f[p] = el.type === 'checkbox' ? el.checked : p === 'ops' ? el.value.split(',').map(function (q) { return q.trim(); }).filter(Boolean) : p === 'dec' ? +el.value : el.value;
    M.$('#cp-e').textContent = '';
    if (p === 'l' && f.nuevo) { f.key = claveNueva(f); }
    if (p === 'ag') { f.agMano = true; }
    agSolo(f);
    if (p === 'l') { cpL(); } else if (p === 't') { cp(); } else { cpP(); }
  };
  ACT.cpMete = function (el) {
    var t = M.$('#cp-f'), v = at(el, 'v'), a = t.selectionStart, b = t.selectionEnd, antes = t.value.slice(0, a);
    if (/^ [-+*\/<>=]/.test(v) && /\s$/.test(antes)) { v = v.slice(1); }
    if (at(el, 'fn')) { M.$('#cp-ay').textContent = M.FUNCIONES[at(el, 'fn')][2]; }
    t.value = antes + v + t.value.slice(b); t.focus(); t.setSelectionRange(a + v.length, a + v.length); sel().formula = t.value; agSolo(sel()); cpP();
  };
  // una division (dias, meses, porcentajes) no se suma: por defecto va el promedio
  function agSolo(f) { if (!f.nuevo || f.agMano || f.t !== 'calc' || f.modo === 'cond') { return; } f.ag = /\/\s*[{(]/.test(f.formula) ? 'avg' : 'sum'; var s = M.$('#cp-r [data-x=ag]'); if (s) { s.value = f.ag; } }
  ACT.cpGuarda = function (el) {
    for (var i = 0; i < C.l.length; i++) { var e = revisa(C.l[i], C.l); if (e) { C.sel = C.l[i].id; cp(); M.$('#cp-e').textContent = (C.l[i].l ? C.l[i].l + ': ' : '') + e; return; } }
    var nv = C.l.filter(function (f) { return f.nuevo; }), ant = T.st.campos.map(function (f) { return f.key; });
    T.st.campos = C.l.map(function (f) { var o = Object.assign({}, f); delete o.id; delete o.nuevo; delete o.agMano; delete o.mano; return o; });
    // el total elegido en el editor manda sobre el del menu de la columna
    T.st.campos.forEach(function (f) { delete T.st.aggs['dyn:' + f.key]; });
    ant.forEach(function (k) { if (!T.st.campos.some(function (f) { return f.key === k; })) { delete T.st.vals[k]; } });
    M.closeModal(el.closest('.modal-bg')); flash = nv.length ? 'dyn:' + nv[nv.length - 1].key : null; pinta(); guarda();
    if (flash) {
      var t = M.$('#gwrap th[data-col="' + flash + '"]'), w = M.$('#gwrap'); if (t && w) { w.scrollLeft = t.offsetLeft - w.clientWidth / 2; }
      flash = null; M.toast(nv.length === 1 ? 'Columna ' + h(nv[0].l) + ' agregada' : nv.length + ' columnas agregadas');
    }
  };

  /* ---------------- Exportar ---------------- */
  function datosExp() {
    var cs = T.vis.filter(function (c) { return c.t !== 'graf'; }), xs = filas(), gs = T.st.groups.map(function (g) { return T.by[g]; });
    var r = xs.map(function (x) { return gs.map(function (c) { return grp(c, x); }).concat(cs.map(function (c) { var v = c.v(x); return nums(c) ? (v == null ? '' : Math.round(v * 100) / 100) : txt(c, x) === VACIO ? '' : txt(c, x); })); });
    return { cab: gs.map(function (c) { return 'Grupo: ' + c.l; }).concat(cs.map(function (c) { return c.l; })), filas: r, tot: gs.map(function () { return ''; }).concat(cs.map(function (c, i) { var t = total(c, xs); return t == null ? (i ? '' : 'Total') : Math.round(t * 100) / 100; })) };
  }
  M.tabla.datosExp = datosExp;
  function baja(nom, tipo, s) { var a = document.createElement('a'); a.href = URL.createObjectURL(new Blob(['\ufeff' + s], { type: tipo })); a.download = nom; document.body.appendChild(a); a.click(); setTimeout(function () { URL.revokeObjectURL(a.href); a.remove(); }, 500); }
  ACT.tCsv = function () { MEN = null; barras(); var d = datosExp(); baja('pronostico-' + T.m.id + '.csv', 'text/csv;charset=utf-8', [d.cab].concat(d.filas, [d.tot]).map(function (r) { return r.map(function (v) { v = typeof v === 'number' ? String(v).replace('.', ',') : String(v); return /[";\n]/.test(v) ? '"' + v.replace(/"/g, '""') + '"' : v; }).join(';'); }).join('\r\n')); };
  ACT.tExcel = function () {
    MEN = null; barras(); var d = datosExp(), c = function (v, s) { return '<Cell' + (s ? ' ss:StyleID="' + s + '"' : '') + '><Data ss:Type="' + (typeof v === 'number' ? 'Number' : 'String') + '">' + h(v) + '</Data></Cell>'; }, f = function (r, s) { return '<Row>' + r.map(function (v) { return c(v, s); }).join('') + '</Row>'; };
    baja('pronostico-' + T.m.id + '.xls', 'application/vnd.ms-excel', '<?xml version="1.0"?><?mso-application progid="Excel.Sheet"?><Workbook xmlns="urn:schemas-microsoft-com:office:spreadsheet" xmlns:ss="urn:schemas-microsoft-com:office:spreadsheet"><Styles><Style ss:ID="h"><Font ss:Bold="1" ss:Color="#FFFFFF"/><Interior ss:Color="#1B1B1E" ss:Pattern="Solid"/></Style><Style ss:ID="t"><Font ss:Bold="1"/></Style></Styles><Worksheet ss:Name="Pronostico"><Table>' + f(d.cab, 'h') + d.filas.map(function (r) { return f(r); }).join('') + f(d.tot, 't') + '</Table></Worksheet></Workbook>');
  };
})();
