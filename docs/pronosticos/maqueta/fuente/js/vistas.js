/* =====================================================================
   MAQUETA Pronosticos - VISTAS: inicio con tarjetas, corridas, historicos
   y detalle del modelo con la grilla de datos (lenguaje de Conciliacion).
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;
  var S = M.S = { v: 'modelos', m: null, tab: 'datos', q: '', sem: null, vista: 'tabla', sel: {} };
  M.mod = function () { return M.modelo(S.m); };

  M.semPill = function (s) { return '<span class="pill t-' + s[0] + '"><i class="d"></i>' + s[1] + '</span>'; };
  M.metTag = function (id) { return '<span class="met"><i style="background:' + M.bg(id) + '"></i>' + M.met(id).corto + '</span>'; };
  M.errTxt = function (e) { return e == null ? '<span class="muted">Sin dato</span>' : M.num(e, 0) + '%'; };
  M.pctTxt = function (v) { if (Math.round(v) === 0) { return '0%'; } return (v >= 0 ? '+' : '\u2212') + M.num(Math.abs(v), 0) + '%'; };
  function pl(n, m) { return n + ' ' + (n === 1 ? m.uno : m.varios); }
  M.pl = pl;

  /* ---------------- Inicio ---------------- */
  function atencion() {
    var f = function (id, l) { return M.modelo(id).items.filter(function (x) { return x.sem[1] === l; }).length; };
    return [
      ['inv', 'Comprar ya', 'rose', f('inv', 'Comprar ya'), 'art\u00edculos por comprar ya'],
      ['rop', 'Reponer ya', 'rose', f('rop', 'Reponer ya'), 'art\u00edculos por reponer ya'],
      ['fer', 'Comprar ya', 'rose', f('fer', 'Comprar ya'), 'productos por comprar ya'],
      ['med', 'Comprar ya', 'rose', f('med', 'Comprar ya'), 'medicamentos por comprar ya'],
      ['med', 'Por vencer', 'violet', f('med', 'Por vencer'), 'medicamentos por vencer'],
      ['pre', 'Se pasa', 'rose', f('pre', 'Se pasa'), 'gastos que se pasan'],
      ['red', 'Cayendo', 'rose', f('red', 'Cayendo'), 'formatos perdiendo alcance'],
      ['pro', 'No alcanza', 'rose', f('pro', 'No alcanza'), 'productos sin capacidad']
    ];
  }
  function tarjeta(m) {
    var base = m.total ? m.tot : m.items[0], lid = m.lider;
    var alertas = m.items.filter(function (x) { return x.sem[0] === 'rose'; });
    return '<article class="pm" data-act="abrir" data-id="' + m.id + '" tabindex="0">' +
      '<div class="pm-st" style="--acc-bg:var(--t-' + m.tone + '-bg)">' + M.art(m.id, m.tone) + '<span class="pm-e">' + (m.corriendo ? '<span class="live warn"><i></i>Calculando</span>' : '<span class="live"><i></i>Al d\u00eda</span>') + '</span></div>' +
      '<div class="pm-b"><div class="pm-t">' + m.tipo + '</div><h3>' + m.nombre + '</h3><p>' + m.desc + '</p>' +
      '<div class="pm-sp" data-spark="' + m.id + '"></div><div class="pm-leg"><span><i class="hist"></i>' + (m.total ? m.mide : base.name) + '</span><span><i style="background:' + M.bg(m.entrenado ? 'mez' : m.lider) + '"></i>Pr\u00f3ximos 12 meses</span></div>' +
      '<div class="pm-k"><div><b>' + m.items.length + '</b><span>' + m.varios + '</span></div><div title="De cada 100 ' + m.uni + ' reales, en cu\u00e1ntas se equivoc\u00f3 el pron\u00f3stico en la simulaci\u00f3n a ciegas"><b>' + M.num(m.errProm, 0) + '%</b><span>error a ciegas</span></div><div><b class="' + (alertas.length ? 'al' : '') + '">' + alertas.length + '</b><span>piden atenci\u00f3n</span></div></div>' +
      '<div class="pm-f">' + M.metTag(lid) + '<span class="muted">' + (m.entrenado ? 'ayuda en ' : 'gana en ') + m.ganan[lid] + ' de ' + m.items.length + '</span><span class="cd-spacer"></span><span class="pm-go">Abrir ' + I('chevr', 14) + '</span></div></div></article>';
  }
  function vis() { return M.NUEVA ? M.MODELOS.filter(function (m) { return (M.CREADOS || []).indexOf(m.id) >= 0; }) : M.MODELOS; }
  function cabMod(sub) {
    var t = { modelos: ['Modelos de pron\u00f3stico', 'Cada tarjeta es un modelo: qu\u00e9 se predice, con qu\u00e9 datos y con cu\u00e1les m\u00e9todos.'], corridas: ['Corridas', 'Cada vez que un modelo se calcula queda aqu\u00ed, con lo que tard\u00f3 y lo que fall\u00f3.'], historicos: ['Hist\u00f3ricos', 'Tablas de gran volumen con la historia que alimenta los modelos.'], metodos: ['M\u00e9todos', M.METODOS.length + ' formas de calcular un pron\u00f3stico. Cada modelo corre los que elijas y mezcla los 3 que menos fallan.'] }[sub];
    return '<div class="module-head"><div><div class="module-eyebrow"><div class="module-icon">' + I('activity') + '</div><span>Pron\u00f3sticos</span></div><h1 class="page-title">' + t[0] + '</h1><p class="page-sub">' + t[1] + '</p></div><div class="head-actions">' + (sub === 'historicos' ? '<button class="btn btn-primary" data-act="contNuevo">' + I('plus') + 'Nuevo Contenedor</button>' : (sub === 'modelos' ? '<button class="btn" data-act="iaArma" title="Propuesta: la IA arma el modelo y t\u00fa lo apruebas">' + I('sparkles') + 'Armar con la IA</button>' : '') + '<button class="btn btn-primary" data-act="nuevo">' + I('plus') + 'Nuevo modelo</button>') + '</div></div>' +
      '<div class="mod-tabs">' + [['modelos', 'group', 'Modelos', vis().length], ['corridas', 'history', 'Corridas', M.CORRIDAS.length], ['historicos', 'db', 'Hist\u00f3ricos', M.HIST.length], ['metodos', 'calc', 'M\u00e9todos', M.METODOS.length]].map(function (x) { return '<button class="mod-tab ' + (sub === x[0] ? 'on' : '') + '" data-act="ir" data-v="' + x[0] + '">' + I(x[1]) + x[2] + ' <span class="badge-n">' + x[3] + '</span></button>'; }).join('') + '</div>';
  }
  function vModelos() {
    return cabMod('modelos') + (M.NUEVA ? '' : '<div class="kpis">') + (M.NUEVA ? [] : atencion()).filter(function (a) { return a[3]; }).map(function (a) { return '<div class="kpi" data-act="abrir" data-id="' + a[0] + '" data-sem="' + a[1] + '"><div class="l"><i class="dot" style="background:var(--t-' + a[2] + ')"></i>' + M.modelo(a[0]).tipo + '</div><div class="v">' + a[3] + ' <small>' + a[4] + '</small></div></div>'; }).join('') + (M.NUEVA ? '' : '</div>') +
      '<div class="pms">' + vis().map(tarjeta).join('') + (M.NUEVA ? '' : M.tarjetaCartera()) + '<article class="pm pm-n" data-act="nuevo" tabindex="0">' + M.art('nuevo', 'slate') + '<h3>Nuevo modelo</h3><p>Cartera, flujo de caja o lo que tenga historia en una tabla.</p></article></div>';
  }
  function sparks() {
    M.$$('[data-spark]').forEach(function (el) {
      var m = M.modelo(el.getAttribute('data-spark')), b = m.total ? m.tot : m.items[0], k = b.fut.mez ? 'mez' : m.lider, y = b.y, p = (b.fut[k].p || b.fut.mm.p), n = M.N, off = n - y.length;
      var H = y.map(function (v, i) { return [i + off, v]; }), F = [[n - 1, y[y.length - 1]]].concat(p.map(function (v, i) { return [n + i, v]; }));
      var W = el.clientWidth, mx = Math.max.apply(null, y.slice(-36).concat(p)), mn = Math.min.apply(null, y.slice(-36).concat(p)) * 0.8, i0 = n - 36;
      var X = function (i) { return 2 + (i - i0) / 47 * (W - 6); }, Y = function (v) { return 60 - (v - mn) / (mx - mn) * 54; };
      var d = function (a) { return a.filter(function (q) { return q[0] >= i0; }).map(function (q, i) { return (i ? 'L' : 'M') + X(q[0]).toFixed(1) + ' ' + Y(q[1]).toFixed(1); }).join(''); };
      el.innerHTML = '<svg width="' + W + '" height="66"><rect x="' + X(n - 1) + '" y="0" width="' + (W - X(n - 1)) + '" height="66" class="fondo" rx="6"/><path d="' + d(H) + '" fill="none" stroke="var(--ink-2)" stroke-width="1.8" stroke-linejoin="round"/><path d="' + d(F) + '" fill="none" style="stroke:' + M.col(k) + '" stroke-width="2.4" stroke-linejoin="round" stroke-linecap="round" pathLength="1" class="traza"/></svg>';
    });
  }

  var EST = { ok: ['green', 'check'], av: ['amber', 'alert'], er: ['rose', 'x'], ca: ['slate', 'x'], cu: ['blue', 'repeat'] };
  function vCorridas() {
    var run = M.RUN && M.RUN.on ? '<tr class="row" data-act="abrir" data-id="' + M.RUN.m.id + '" data-tab="calculo"><td><span class="code">C-0152</span></td><td><b>' + M.RUN.m.tipo + '</b> <span class="muted">' + M.RUN.m.nombre + '</span></td><td>Ahora</td><td>Manual</td><td class="num">' + M.num(M.RUN.pct(), 0) + '%</td><td><span class="pill t-blue">' + I('repeat', 12) + 'Calculando</span></td></tr>' : '';
    return cabMod('corridas') + '<div class="grid-wrap"><table class="cd-grid"><thead><tr><th>Corrida</th><th>Modelo</th><th>Cu\u00e1ndo</th><th>Origen</th><th class="num">Tard\u00f3</th><th>Resultado</th></tr></thead><tbody>' + run +
      M.CORRIDAS.map(function (c) { var m = M.modelo(c[1]), e = EST[c[5]]; return '<tr class="row" data-act="verCorrida" data-c="' + c[0] + '"><td><span class="code">' + c[0] + '</span></td><td><b>' + m.tipo + '</b> <span class="muted">' + m.nombre + '</span></td><td>' + c[2] + '</td><td>' + c[3] + '</td><td class="num">' + c[4] + '</td><td><span class="pill t-' + e[0] + '">' + I(e[1], 12) + c[6] + '</span></td></tr>'; }).join('') + '</tbody></table></div>';
  }
  function vHist() {
    return cabMod('historicos') + '<div class="hist-g">' + M.HIST.map(function (x, i) {
      var m = M.modelo(x.m);
      return '<div class="hist-c"><div class="hist-h"><div class="module-icon">' + I('db') + '</div><div><h3>' + x.n + '</h3><span class="muted">Desde ' + x.desde + ', ocupa ' + x.peso + '</span></div></div><div class="hist-v"><b>' + M.num(x.r) + '</b> registros</div>' +
        '<div class="hist-r">' + ['Por d\u00eda', 'Por semana', 'Por mes'].map(function (t) { return '<span class="pill t-green">' + I('check', 12) + t + '</span>'; }).join('') + '<span class="muted">res\u00famenes listos</span></div>' +
        '<div class="hist-f"><span>Hoy entraron ' + M.num(x.hoy) + ' nuevos</span><span class="cd-spacer"></span><span>Lo usa <button class="cd-link" data-act="abrir" data-id="' + x.m + '">' + m.tipo + '</button></span></div><button class="btn btn-sm" data-act="cargar" data-k="' + i + '">' + I('download') + 'Cargar m\u00e1s historia</button></div>';
    }).join('') + '</div>';
  }
  ACT.cargar = function (el) {
    var x = M.HIST[+el.getAttribute('data-k')], tot = 600000, partes = 24, hecho = 0;
    var bg = M.modal('<div class="modal-head"><div><h3>Cargar historia en ' + x.n + '</h3><p>ventas_2019_2020.csv, 600.000 registros. Se carga por partes: si una falla, se repite solo esa.</p></div><button class="modal-x" data-act="closeModal">\u00d7</button></div><div class="modal-body"><div class="partes">' + new Array(partes).fill('<i></i>').join('') + '</div><div class="carga-n"><b id="cg-n">0</b> de 600.000 registros<span class="cd-spacer"></span><span id="cg-e">Leyendo el archivo</span></div></div>', 'sm', function () { clearInterval(t); });
    var ps = M.$$('.partes i', bg), malo = 13;
    var t = setInterval(function () {
      if (hecho === malo && !ps[malo].classList.contains('mal')) { ps[malo].className = 'mal'; M.$('#cg-e', bg).textContent = 'La parte 14 fall\u00f3, se repite sola'; return; }
      if (hecho < partes) { ps[hecho].className = 'ok'; hecho++; M.$('#cg-n', bg).textContent = M.num(tot / partes * hecho); M.$('#cg-e', bg).textContent = hecho < partes ? 'Cargando la parte ' + (hecho + 1) + ' de ' + partes : 'Actualizando los res\u00famenes'; return; }
      clearInterval(t); x.r += tot; M.$('#cg-e', bg).innerHTML = '<span class="pill t-green">' + I('check', 12) + 'Listo, sin duplicados</span>'; if (S.v === 'historicos') { M.render(); }
    }, 190);
  };

  /* ---------------- Detalle del modelo ---------------- */
  var TABS = [['datos', 'table', 'Datos'], ['calculo', 'bolt', 'C\u00e1lculo'], ['propio', 'sparkles', 'Modelo propio'], ['ciegas', 'eye', 'Simulaci\u00f3n a ciegas'], ['resultados', 'chart', 'Resultados']];
  function vModelo() {
    var m = M.mod(); M.entrenaModelo(m);
    return '<div class="module-head"><div class="mh"><div class="mh-art">' + M.art(m.id, m.tone) + '</div><div><div class="module-eyebrow"><span>' + m.tipo + '</span></div><h1 class="page-title">' + m.nombre + '</h1><div class="f-meta"><span class="chip">' + I('db') + m.fuente + ', ' + M.num(m.regs) + ' registros</span><button class="chip chip-b" data-act="programar" title="Cambiar cu\u00e1ndo se calcula">' + I('calendar') + m.freq + '</button><span class="chip">' + I('clock') + '\u00daltima corrida: ' + m.ultima + '</span>' + ({ rop: 1, fer: 1, med: 1 }[m.id] ? M.PROP : '') + '</div></div></div>' +
      '<div class="head-actions">' + (m.k === 'inv' ? '<button class="btn" data-act="importancia">' + I('tag') + 'Importancia</button>' : '') + '<button class="btn" data-act="configurar">' + I('settings') + 'Configurar</button><button class="btn btn-primary" data-act="correr">' + I('bolt') + (m.corriendo ? 'Ver el c\u00e1lculo' : 'Calcular') + '</button></div></div>' +
      '<div class="mod-tabs">' + TABS.concat(m.k === 'inv' ? [['escenarios', 'copy', 'Escenarios']] : []).map(function (t) { return '<button class="mod-tab ' + (S.tab === t[0] ? 'on' : '') + '" data-act="mtab" data-t="' + t[0] + '">' + I(t[1]) + t[2] + (t[0] === 'datos' ? ' <span class="badge-n">' + m.items.length + '</span>' : t[0] === 'calculo' && m.corriendo ? ' <span class="badge-n girando">' + I('repeat', 11) + '</span>' : '') + '</button>'; }).join('') + '</div><div id="cuerpo"></div>';
  }

  /* ---------------- Pestana Datos (la tabla vive en tabla.js) ---------------- */
  M.regDatos = function (m) {
    var cab = { inv: ['Fecha', 'Art\u00edculo', 'Cantidad', 'Qui\u00e9n compr\u00f3', 'Bodega', 'Precio', 'Costo', 'Proveedor', 'Entrega'], pre: ['Fecha', 'Cuenta', 'Rubro', 'Tipo', 'Valor', 'Documento'], red: ['Fecha', 'Red', 'Formato', 'Alcance', 'Reacciones', 'Hora'], pro: ['Fecha', 'Producto', 'L\u00ednea', 'Cantidad', 'Orden', 'Turno'] }[m.id] || m.reg.cab;
    var num = { inv: [2, 5, 6], pre: [4], red: [3, 4], pro: [3] }[m.id] || m.reg.num;
    var filas = [];
    for (var i = 0; i < 40; i++) {
      var x = m.items[(i * 7 + 3) % m.items.length], d = M.addDays(new Date(2026, 10, 30), -Math.floor(i / 5)), q = Math.max(1, Math.round(M.mean(x.y.slice(-6)) / (8 + i % 9)));
      var r = m.reg ? [M.fd(d)].concat(m.reg.fila(x, i, q)) : m.id === 'inv' ? [M.fd(d), '<span class="code">' + x.code + '</span> ' + h(x.name), M.num(q), M.CLI[(i * 3) % M.CLI.length], x.bod, M.money(x.costo * 1.38), M.money(x.costo), x.prov, x.lead + ' d\u00edas'] :
        m.id === 'pre' ? [M.fd(d), '<span class="code">' + x.code + '</span>', x.name, x.grupo, M.money(Math.round(M.mean(x.y.slice(-3)) * 1e6 / (6 + i % 5) / 1000) * 1000), 'DOC-' + (88210 - i)] :
        m.id === 'red' ? [M.fd(d), x.grupo, x.name, M.num(x.u3 / x.pubs * (0.6 + (i % 7) * 0.13)), M.num(x.u3 / x.pubs * 0.07 * (1 + i % 4)), (6 + (i * 5) % 15) + ':' + (i % 2 ? '00' : '30')] :
        [M.fd(d), '<span class="code">' + x.code + '</span> ' + x.name, x.grupo, M.num(x.y[x.y.length - 1] / 8, 1), 'OP-' + (10450 - i), 'Turno ' + (1 + i % 3)];
      filas.push(r.map(String));
    }
    return { cab: cab, num: num, filas: filas };
  };
  M.tabs = {
    datos: function (m) {
      var dudas = m.items.filter(function (x) { return x.duda; }), reg = S.vista === 'reg';
      return (reg ? '' : '<div id="t-k"></div>' + M.notaViejo(m) + (dudas.length ? '<div class="note avis">' + I('alert') + '<span>' + (dudas.length === 1 ? (m.duda ? m.duda.uno : 'Un art\u00edculo tiene un mes en cero') : dudas.length + (m.duda ? m.duda.varios : ' art\u00edculos tienen un mes en cero')) + (m.duda ? m.duda.aviso : ' que no parece normal. \u00bfNo hubo ventas, o estaba agotado?') + '</span><span class="cd-spacer"></span><button class="btn btn-sm" data-act="dudas">Revisar</button></div>' : '')) + '<div class="cd-filtros" id="t-b1"></div><div class="cd-toolbar" id="t-b2"></div><div id="grid"></div>';
    }
  };
  M.after = { datos: function () { M.tabla.pinta(); } };

  ACT.marcar = function (el) { var id = el.getAttribute('data-id'), x = M.mod().items.filter(function (z) { return z.id === id; })[0]; if (!x.sug || x.env) { return; } if (S.sel[id]) { delete S.sel[id]; } else { S.sel[id] = 1; } M.pintaTab(true); };
  ACT.aprobar = function () { var n = Object.keys(S.sel).length; S.sel = {}; M.pintaTab(true); M.toast(n === 1 ? 'Se envi\u00f3 1 art\u00edculo a Requerimientos y Compras' : 'Se enviaron ' + n + ' art\u00edculos a Requerimientos y Compras'); };
  ACT.dudas = function () {
    var m = M.mod(), ds = m.items.filter(function (x) { return x.duda; });
    M.modal('<div class="modal-head"><div><h3>' + (m.duda ? m.duda.titulo : 'Meses en cero') + '</h3><p>' + (m.duda ? m.duda.p : 'Si estaba agotado, ese mes no cuenta como falta de ventas y el pron\u00f3stico sube.') + '</p></div><button class="modal-x" data-act="closeModal">\u00d7</button></div><div class="modal-body">' + ds.map(function (x) { return '<div class="duda"><div><b>' + x.name + '</b><span class="muted">' + x.duda + '</span></div>' + M.mini(x.y, null, '', 150, 34) + '<div class="seg"><button data-act="resDuda" data-id="' + x.id + '">' + (m.duda ? m.duda.no : 'No hubo ventas') + '</button><button data-act="resDuda" data-id="' + x.id + '" data-ag="1">' + (m.duda ? m.duda.si : 'Estaba agotado') + '</button></div></div>'; }).join('') + '</div>', 'sm');
  };
  ACT.resDuda = function (el) {
    var m = M.mod(), x = m.items.filter(function (z) { return z.id === el.getAttribute('data-id'); })[0];
    if (el.getAttribute('data-ag')) { var k = x.y.length - (x.dudaK || 5); x.y[k] = Math.round((x.y[k - 1] + x.y[k + 1]) / 2); M.entrenaModelo(m, true); }
    x.duda = null; var bg = el.closest('.modal-bg'); el.closest('.duda').classList.add('lista'); el.closest('.seg').innerHTML = '<span class="pill t-green">' + I('check', 12) + 'Confirmado</span>';
    M.pintaTab(true);
    if (!m.items.some(function (z) { return z.duda; })) { setTimeout(function () { if (bg && bg.isConnected) { M.closeModal(bg); } }, 600); }
  };

  /* ---------------- Ruteo ---------------- */
  M.pintaTab = function (conserva) {
    var c = M.$('#cuerpo'); if (!c) { return; }
    var w = M.$('.grid-wrap', c), sc = conserva && w ? [w.scrollTop, w.scrollLeft] : null;
    if (M.alSalir) { M.alSalir(); M.alSalir = null; }
    c.innerHTML = M.tabs[S.tab](M.mod());
    if (M.after[S.tab]) { M.after[S.tab](M.mod()); }
    w = M.$('.grid-wrap', c); if (sc && w) { w.scrollTop = sc[0]; w.scrollLeft = sc[1]; }
  };
  M.render = function () {
    var v = M.$('#vista'); if (M.alSalir) { M.alSalir(); M.alSalir = null; }
    if (S.v === 'modelo') { v.innerHTML = vModelo(); M.pintaTab(); }
    else { v.innerHTML = S.v === 'modelos' ? vModelos() : S.v === 'corridas' ? vCorridas() : S.v === 'metodos' ? M.vMetodos(cabMod('metodos')) : M.VISTAS[S.v] ? M.VISTAS[S.v][0]() : M.vHist(cabMod('historicos')); if (S.v === 'modelos') { sparks(); } }
    var m = S.v === 'modelo' ? M.mod() : null;
    M.$('#crumb').innerHTML = '<a data-act="ir" data-v="modelos">Pron\u00f3sticos</a><span class="sep">/</span>' + (m ? '<a data-act="ir" data-v="modelos">Modelos</a><span class="sep">/</span><span class="cur">' + m.nombre + '</span>' : M.VISTAS[S.v] ? '<a data-act="ir" data-v="' + M.VISTAS[S.v][2] + '">' + { modelos: 'Modelos', historicos: 'Hist\u00f3ricos' }[M.VISTAS[S.v][2]] + '</a><span class="sep">/</span><span class="cur">' + M.VISTAS[S.v][1]() + '</span>' : '<span class="cur">' + { modelos: 'Modelos', corridas: 'Corridas', historicos: 'Hist\u00f3ricos', metodos: 'M\u00e9todos' }[S.v] + '</span>');
    M.$$('.nav-sub .nav-link').forEach(function (a) { a.classList.toggle('active', a.getAttribute('data-v') === (m ? 'modelos' : M.VISTAS[S.v] ? M.VISTAS[S.v][2] : S.v)); });
    M.$('#nav-n').textContent = vis().length;
    if (M.pastilla) { M.pastilla(); }
  };
  M.ir = function (id, tab, sem) { S.v = 'modelo'; S.m = id; S.tab = tab || 'datos'; S.q = ''; S.sem = sem || null; S.sel = {}; S.vista = 'tabla'; M.tabla.cierra(); M.render(); window.scrollTo(0, 0); };
  ACT.ir = function (el) { S.v = el.getAttribute('data-v'); M.render(); window.scrollTo(0, 0); };
  ACT.abrir = function (el) { M.ir(el.getAttribute('data-id'), el.getAttribute('data-tab'), el.getAttribute('data-sem')); };
  ACT.mtab = function (el) { S.tab = el.getAttribute('data-t'); M.$$('.mod-tab').forEach(function (b) { b.classList.toggle('on', b === el); }); M.pintaTab(); };
  M.irTab = function (t) { S.tab = t; M.render(); };
})();
