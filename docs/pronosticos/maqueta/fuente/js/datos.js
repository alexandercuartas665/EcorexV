/* =====================================================================
   MAQUETA Pronosticos - DATOS DE DEMOSTRACION (inventados, siempre iguales).
   Cuatro modelos: inventarios, presupuesto, redes sociales y produccion.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, N = 72; // dic 2020 a nov 2026
  var MES = ['ene', 'feb', 'mar', 'abr', 'may', 'jun', 'jul', 'ago', 'sep', 'oct', 'nov', 'dic'];
  M.N = N;
  M.mes = function (i, largo) { var k = (11 + i) % 12, a = 2020 + Math.floor((11 + i) / 12); return largo ? M.MESES_L[k] + ' ' + a : MES[k] + ' ' + String(a).slice(2); };
  M.mesK = function (i) { return (11 + i) % 12; };
  M.mesA = function (i) { return 2020 + Math.floor((11 + i) / 12); };
  M.MES3 = MES;

  function gauss() { return Math.sqrt(-2 * Math.log(M.rnd() || 1e-6)) * Math.cos(2 * Math.PI * M.rnd()); }
  function serie(o) {
    var y = [], n = o.n || N, ph = o.ph == null ? M.ri(0, 11) : o.ph, dec = o.dec || 0, f = Math.pow(10, dec), niv = 1;
    for (var i = 0; i < n; i++) {
      var t = i + (N - n), mk = M.mesK(t);
      var v = o.base * (1 + (o.tr || 0) * t / 12);
      v *= 1 + (o.amp || 0) * Math.cos(2 * Math.PI * (mk - ph) / 12) + (o.amp2 || 0) * (mk === 11 ? 1 : mk === 0 ? -0.7 : 0);
      if (o.est) { v *= o.est[mk]; }
      niv *= 1 + (o.pas || 0) * gauss(); v *= niv * (1 + (o.ru || 0.08) * gauss());
      if (o.cambio && t > o.cambio[0]) { v *= o.cambio[1]; }
      if (o.cero && M.rnd() < o.cero) { v = 0; }
      y.push(Math.max(0, Math.round(v * f) / f));
    }
    return y;
  }
  M.serie = serie;
  function patron(base) {
    var k = M.wpick([['temporada', 32], ['sube', 20], ['baja', 8], ['parejo', 22], ['espaciado', 13], ['nuevo', 5]]);
    var o = { base: base };
    if (k === 'temporada') { o.amp = 0.28 + M.rnd() * 0.32; o.ph = M.pick([10, 11, 0, 0, 5]); o.pas = 0.02; o.tr = 0.02 + M.rnd() * 0.06; o.ru = 0.09; }
    else if (k === 'sube') { o.tr = 0.12 + M.rnd() * 0.18; o.amp = M.rnd() * 0.1; o.ru = 0.08; o.pas = 0.03; }
    else if (k === 'baja') { o.tr = -0.08 - M.rnd() * 0.05; o.ru = 0.12; }
    else if (k === 'espaciado') { o.base = M.ri(5, 16); o.cero = 0.4; o.ru = 0.25; }
    else if (k === 'nuevo') { o.n = 22; o.base = M.ri(14, 40); o.tr = 0.12; o.ru = 0.12; }
    else { o.ru = 0.12; o.tr = 0; o.pas = 0.05; }
    return { k: k, y: serie(o) };
  }
  var TODOS = M.TODOS = M.METODOS.map(function (m) { return m.id; });

  /* ---------------- 1. INVENTARIOS ---------------- */
  var FAM = {
    'Filtros': ['Filtro de aceite', 'Filtro de aire primario', 'Filtro de aire secundario', 'Filtro de combustible', 'Filtro hidr\u00e1ulico 10 micras', 'Filtro separador de agua', 'Filtro de cabina', 'Kit de filtros 250 h'],
    'Rodamientos': ['Rodamiento 6204', 'Rodamiento 6305', 'Rodamiento c\u00f3nico 32008', 'Chumacera UCP 205', 'Rodamiento de agujas HK', 'Retenedor 45x62', 'Chumacera UCF 207', 'Buje de bronce 30 mm'],
    'Transmisi\u00f3n': ['Correa B-52', 'Correa dentada XL', 'Correa de alternador', 'Correa de ventilador', 'Cadena paso 50', 'Pi\u00f1\u00f3n 18 dientes', 'Polea doble B', 'Tensor autom\u00e1tico'],
    'Lubricantes': ['Aceite 15W40 gal\u00f3n', 'Aceite hidr\u00e1ulico 68', 'Grasa de litio cartucho', 'Refrigerante gal\u00f3n', 'Aceite de transmisi\u00f3n', 'Limpiador diel\u00e9ctrico', 'Grasa alta temperatura', 'Aceite dos tiempos'],
    'El\u00e9ctricos': ['Bater\u00eda 12 V 100 Ah', 'Bombillo H4', 'Fusible 30 A', 'Rel\u00e9 24 V', 'Cable 12 AWG metro', 'Terminal de bater\u00eda', 'Alternador 24 V', 'Motor de arranque'],
    'Seguridad': ['Guante de nitrilo caja', 'Casco diel\u00e9ctrico', 'Gafa transparente', 'Tap\u00f3n auditivo caja', 'Respirador N95 caja', 'Chaleco reflectivo', 'Bota diel\u00e9ctrica', 'Arn\u00e9s 4 argollas']
  };
  var PROV = [['Filtros del Pac\u00edfico', 12], ['Rodamientos Andinos', 8], ['Importadora Norte', 45], ['Lubricentro Mayorista', 6], ['El\u00e9ctricos Unidos', 20], ['Dotaciones Seguras', 15]];
  var BOD = ['Bodega Norte', 'Bodega Centro', 'Bodega Sur'];
  var CLI = ['Transportes El Roble', 'Ingenio La Ceiba', 'Constructora Altavista', 'Agr\u00edcola Monteverde', 'Mostrador', 'Taller Los Andes', 'Cooperativa La Uni\u00f3n'];
  M.CLI = CLI;
  var inv = [], n = 1;
  Object.keys(FAM).forEach(function (f, fi) {
    FAM[f].forEach(function (nom) {
      var p = patron(M.ri(40, 420));
      var pv = M.rnd() < 0.8 ? PROV[fi] : PROV[2];
      inv.push({ id: 'i' + n, code: 'ART-' + (1000 + n * 7), name: nom, grupo: f, pat: p.k, y: p.y, costo: M.ri(6, 190) * 1000, prov: pv[0], lead: Math.max(3, pv[1] + M.ri(-3, 4)), bod: M.pick(BOD), _cob: M.wpick([[0.15, 14], [0.5, 14], [1.1, 26], [2.4, 26], [7.5, 9]]), _lleg: M.rnd() < 0.3 });
      n++;
    });
  });
  // dos articulos con un mes en cero sospechoso (posible agotado)
  [3, 25].forEach(function (k) { var a = inv[k]; if (a.pat !== 'espaciado' && a.y.length > 60) { a.y[a.y.length - 5] = 0; a.duda = M.mes(N - 5, true); } });

  /* ---------------- 2. PRESUPUESTO (millones) ---------------- */
  var pre = [
    ['Ventas nacionales', 'Ingreso', 480, 0.09, 0.18], ['Ventas de exportaci\u00f3n', 'Ingreso', 120, 0.2, 0.1], ['Servicios t\u00e9cnicos', 'Ingreso', 85, 0.07, 0.08], ['Arriendos recibidos', 'Ingreso', 22, 0.04, 0],
    ['N\u00f3mina', 'Gasto', 165, 0.085, 0.02], ['Materia prima', 'Gasto', 190, 0.1, 0.16], ['Transporte y fletes', 'Gasto', 46, 0.12, 0.14], ['Energ\u00eda', 'Gasto', 31, 0.14, 0.12], ['Publicidad', 'Gasto', 18, 0.05, 0.3], ['Mantenimiento', 'Gasto', 14, 0.04, 0.1], ['Arriendos pagados', 'Gasto', 24, 0.06, 0], ['Honorarios', 'Gasto', 16, 0.02, 0.05], ['Tecnolog\u00eda', 'Gasto', 12, 0.22, 0], ['Viajes', 'Gasto', 9, 0.03, 0.35]
  ].map(function (r, i) {
    return { id: 'p' + i, code: (r[1] === 'Ingreso' ? '41' : '51') + (10 + i * 5), name: r[0], grupo: r[1], y: serie({ base: r[2], tr: r[3], amp: r[4], amp2: i === 4 ? 0.5 : 0.06, ru: 0.06, pas: 0.015, dec: 1, ph: 10 }), _ap: 1 + (M.rnd() - 0.52) * 0.24 };
  });

  /* ---------------- 3. REDES SOCIALES ---------------- */
  var red = [
    ['Reels', 'Instagram', 18400, 0.28, 0.12, 'Martes 7 p. m.'], ['Fotos', 'Instagram', 9200, -0.03, 0.1, 'Jueves 12 m.'], ['Historias', 'Instagram', 6100, 0.05, 0.06, 'Todos los d\u00edas 8 a. m.'],
    ['Publicaciones', 'Facebook', 12800, -0.06, 0.08, 'Mi\u00e9rcoles 1 p. m.'], ['Videos', 'Facebook', 8700, 0.02, 0.1, 'Domingo 8 p. m.'],
    ['Videos', 'TikTok', 26500, 0.35, 0.18, 'Viernes 8 p. m.'], ['En vivo', 'TikTok', 5200, 0.2, 0.2, 'S\u00e1bado 6 p. m.'],
    ['Art\u00edculos', 'LinkedIn', 3400, 0.16, 0.12, 'Martes 8 a. m.'], ['Documentos', 'LinkedIn', 4800, 0.22, 0.1, 'Mi\u00e9rcoles 9 a. m.'],
    ['Cortos', 'YouTube', 14300, 0.24, 0.08, 'Jueves 6 p. m.'], ['Videos largos', 'YouTube', 7600, 0.08, 0.14, 'Domingo 10 a. m.'], ['Estados', 'WhatsApp', 2100, 0.1, 0.04, 'Lunes 7 a. m.']
  ].map(function (r, i) { return { id: 'r' + i, code: r[1].slice(0, 2).toUpperCase() + '-' + (i + 1), name: r[0], grupo: r[1], y: serie({ base: r[2], tr: r[3] * 0.8, amp: r[4] * 0.3, ru: 0.06, pas: 0.06 }), mejor: r[5], pubs: M.ri(6, 24) }; });

  /* ---------------- 4. PRODUCCION (miles de unidades) ---------------- */
  var pro = [
    ['Botella 500 ml', 'Soplado', 320, 0.08, 0.28], ['Botella 1 L', 'Soplado', 210, 0.05, 0.24], ['Botella 2 L', 'Soplado', 140, 0.02, 0.3], ['Garrafa 5 L', 'Soplado', 46, 0.1, 0.12],
    ['Preforma 22 g', 'Inyecci\u00f3n', 540, 0.07, 0.26], ['Preforma 48 g', 'Inyecci\u00f3n', 190, 0.04, 0.22], ['Tapa 28 mm', 'Inyecci\u00f3n', 680, 0.06, 0.25], ['Tapa 38 mm', 'Inyecci\u00f3n', 260, 0.03, 0.2],
    ['Envase crema 250 g', 'Inyecci\u00f3n', 58, 0.15, 0.08], ['Envase champ\u00fa 400 ml', 'Soplado', 72, 0.12, 0.1], ['Etiqueta termo', 'Empaque', 410, 0.07, 0.2], ['Caja corrugada', 'Empaque', 96, 0.06, 0.18]
  ].map(function (r, i) { return { id: 'f' + i, code: 'PT-' + (200 + i * 4), name: r[0], grupo: r[1], y: serie({ base: r[2], tr: r[3], amp: r[4], ru: 0.07, dec: 1, ph: 1 }), _cap: M.pick([0.86, 1.02, 1.18, 1.3, 1.5, 2.6]) }; });

  /* ---------------- MODELOS ---------------- */
  var n0 = function (v) { return M.num(v, 0); };
  M.MODELOS = [
    { id: 'inv', k: 'inv', tipo: 'Inventario de repuestos', nombre: 'Repuestos y consumibles', desc: 'Qu\u00e9 comprar, cu\u00e1nto y cu\u00e1ndo, art\u00edculo por art\u00edculo.', tone: 'blue', ico: 'box', uno: 'art\u00edculo', varios: 'art\u00edculos', grupoL: 'Familia', mide: 'Unidades vendidas', uni: 'und', fmt: n0, total: true, items: inv, fuente: 'Ventas 2020-2026', regs: 4812340, freq: 'Cada lunes, 5:12 a. m.', ultima: '7 dic 2026', dura: '6 min 40 s' },
    { id: 'pre', tipo: 'Presupuesto', nombre: 'Presupuesto 2027', desc: 'Cu\u00e1nto entrar\u00e1 y saldr\u00e1 el pr\u00f3ximo a\u00f1o, rubro por rubro.', tone: 'green', ico: 'dollar', uno: 'rubro', varios: 'rubros', grupoL: 'Tipo', mide: 'Millones de pesos', uni: 'M', fmt: function (v) { return '$ ' + M.num(v, 1) + ' M'; }, total: false, items: pre, fuente: 'Movimientos contables', regs: 386120, freq: 'El d\u00eda 5 de cada mes', ultima: '5 dic 2026', dura: '48 s' },
    { id: 'red', tipo: 'Redes sociales', nombre: 'Alcance de publicaciones', desc: 'Qu\u00e9 formato conviene publicar y a cu\u00e1nta gente llegar\u00eda.', tone: 'violet', ico: 'chat', uno: 'formato', varios: 'formatos', grupoL: 'Red', mide: 'Personas alcanzadas', uni: 'personas', fmt: n0, total: true, items: red, fuente: 'M\u00e9tricas de publicaciones', regs: 128450, freq: 'Todos los d\u00edas, 4:20 a. m.', ultima: '10 dic 2026', dura: '31 s' },
    { id: 'pro', tipo: 'Producci\u00f3n', nombre: 'Planta de envases', desc: 'Cu\u00e1nto fabricar y si la capacidad alcanza, l\u00ednea por l\u00ednea.', tone: 'amber', ico: 'layers', uno: 'producto', varios: 'productos', grupoL: 'L\u00ednea', mide: 'Miles de unidades', uni: 'mil', fmt: function (v) { return M.num(v, 1); }, total: true, items: pro, fuente: '\u00d3rdenes de producci\u00f3n', regs: 914700, freq: 'Cada viernes, 8:40 p. m.', ultima: '4 dic 2026', dura: '52 s' }
  ];
  M.modelo = function (id) { return M.MODELOS.filter(function (m) { return m.id === id; })[0]; };

  var Z = M.Z = { A: 2.05, B: 1.64, C: 1.28, V: 2.33, E: 1.64, N: 1.28 };
  M.NIV = { A: 98, B: 95, C: 90, V: 99, E: 95, N: 90 };
  function suma(a, k) { var s = 0; for (var i = 0; i < k; i++) { s += a[i]; } return s; }
  M.suma = suma;

  /* Calcula todo lo de un articulo con el metodo elegido */
  M.calcItem = function (m, it) {
    var sel = it.sel || it.bt.best || 'mm';
    var p = it.fut[sel] && it.fut[sel].p ? it.fut[sel].p : it.fut.mm.p;
    it.usa = sel; it.p = p;
    it.f12 = suma(p, 12); it.r12 = suma(it.y.slice(-12), Math.min(12, it.y.length));
    var b = it.bt.r[sel] || {};
    it.err = b.err; it.mae = b.mae || M.mean(it.y) * 0.2; it.sesgo = b.sesgo || 0;
    it.cambio = it.r12 ? (it.f12 / it.r12 - 1) * 100 : 0;
    if (m.k === 'inv') {
      var lead = it.leadX || it.lead, crec = 1 + (it.crecX || 0) / 100, dia = M.mean(p.slice(0, 3)) * crec / 30; it.mes = dia * 30;
      it.dEnt = suma(p, Math.floor(lead / 30)) * crec + (lead % 30) / 30 * p[Math.floor(lead / 30)] * crec;
      it.res = (Z[it.abc] || 1.28) * it.mae * 1.25 * Math.sqrt(Math.max(0.3, lead / 30));
      it.pr = Math.ceil(it.dEnt + it.res);
      if (it.stock == null) { var bs = M.mean(p) || M.mean(it.y.slice(-12)); it.stock = Math.round(bs * it._cob); it.lleg = it._lleg ? Math.round(bs * 0.6) : 0; }
      it.disp = it.stock + it.lleg;
      // cuanto alcanza: se descuenta mes a mes lo que se venderia
      var queda = it.disp, dd = 0, kk = 0;
      for (; kk < 12; kk++) { var vm = p[kk] * crec; if (vm > queda) { dd += 30 * queda / vm; break; } queda -= vm; dd += 30; }
      it.cob = kk === 12 ? 999 : dd;
      it.sug = Math.max(0, Math.ceil(it.dEnt + it.res + dia * 30 - it.disp));
      if (it.disp >= it.pr) { it.sug = 0; }
      it.prox = it.pat === 'espaciado' ? Math.round(30 / Math.max(0.2, p[0] / Math.max(1, M.mean(it.y.filter(function (v) { return v > 0; }))))) : Math.max(1, Math.round(1 / Math.max(0.05, dia)));
      it.sem = it.disp < it.dEnt ? ['rose', 'Comprar ya', 0] : it.disp < it.pr ? ['amber', 'Pedir pronto', 1] : it.cob > 180 ? ['blue', 'Sobra', 3] : ['green', 'Bien', 2];
      if (m.fin) { m.fin(m, it); }
    } else if (m.id === 'pre') {
      it.aprob = it.r12 * 1.07 * it._ap; it.desv = (it.f12 / it.aprob - 1) * 100;
      var d = it.grupo === 'Gasto' ? it.desv : -it.desv;
      it.sem = d > 8 ? ['rose', it.grupo === 'Gasto' ? 'Se pasa' : 'No alcanza', 0] : d > 3 ? ['amber', 'Vigilar', 1] : ['green', 'En l\u00ednea', 2];
    } else if (m.id === 'red') {
      it.u3 = M.mean(it.y.slice(-3)); it.vs = (p[0] / it.u3 - 1) * 100; it.porPub = p[0] / it.pubs;
      it.sem = it.cambio > 8 ? ['green', 'Creciendo', 0] : it.cambio < -5 ? ['rose', 'Cayendo', 2] : ['slate', 'Estable', 1];
    } else {
      if (it.cap == null) { it.cap = M.mean(p) * it._cap; }
      it.uso = p[0] / it.cap * 100; it.turnos = it.uso > 100 ? 3 : it.uso > 72 ? 2 : 1; it.falta = Math.max(0, p[0] - it.cap);
      it.sem = it.uso > 100 ? ['rose', 'No alcanza', 0] : it.uso > 85 ? ['amber', 'Al l\u00edmite', 1] : it.uso < 45 ? ['blue', 'Capacidad libre', 3] : ['green', 'Alcanza', 2];
    }
  };

  /* Modelo propio: un entrenamiento por cada combinacion de meses escondidos y anios (se guarda) */
  M.ctx = function (m, oculto, anios, solo) {
    if (m.metodos.indexOf('prop') < 0) { return null; }
    var e = m._ent || (m._ent = {}), k = oculto + '-' + anios;
    if (!e[k]) { if (solo) { return null; } e[k] = M.entrenar(m, oculto, anios); }
    return e[k];
  };
  M.entrenaModelo = function (m, nuevo) { if (m.entrenado && !nuevo) { return; } if (nuevo) { m._ent = {}; m.items.forEach(function (x) { x._pt = null; x._v = null; }); } m.entrenado = true; M.recalc(m); };

  M.recalc = function (m) {
    var cb = m.entrenado ? M.ctx(m, m.oculto, m.anios) : null, cf = m.entrenado ? M.ctx(m, 0, 99) : null; m._vec = null;
    m.items.forEach(function (it) {
      var oc = Math.min(m.oculto, Math.max(6, Math.floor(it.y.length * 0.3)));
      it.bt = M.ciegas(it.y, m.anios, oc, m.metodos, cb && cb.para(it.grupo, N - oc), m.observa);
      it.fut = M.correr(it.y, 12, TODOS, cf && cf.para(it.grupo));
      if (m.entrenado) { M.mezclaCiegas(m, it, it.grupo, it.bt); M.mezclar(m, it, it.grupo, 0, it.fut); }
    });
    if (m.k === 'inv' && !m.sinAbc) {
      var o = m.items.slice().sort(function (a, b) { return suma(b.y.slice(-12), 12) * b.costo - suma(a.y.slice(-12), 12) * a.costo; }), tot = 0, ac = 0;
      o.forEach(function (x) { tot += suma(x.y.slice(-12), 12) * x.costo; });
      o.forEach(function (x) { ac += suma(x.y.slice(-12), 12) * x.costo; x.abc = ac / tot <= 0.7 ? 'A' : ac / tot <= 0.9 ? 'B' : 'C'; });
    }
    m.items.forEach(function (it) { M.calcItem(m, it); });
    // serie total del modelo
    var t = []; for (var i = 0; i < N; i++) { t.push(0); }
    m.items.forEach(function (it) { it.y.forEach(function (v, k) { t[k + N - it.y.length] += v; }); });
    m.tot = { id: 'tot', name: 'Todos los ' + m.varios, code: 'TOTAL', y: t };
    m.tot.fut = M.correr(t, 12, TODOS, cf && cf.para('*')); if (m.entrenado) { M.mezclar(m, m.tot, '*', 0, m.tot.fut); }
    var es = m.items.filter(function (x) { return x.err != null; }), se = 0, sp = 0;
    es.forEach(function (x) { var w = suma(x.bt.real, x.bt.real.length); se += x.err * w; sp += w; });
    m.errProm = sp ? se / sp : 0;
    var g = {}; m.items.forEach(function (x) { (x.bt.best === 'mez' ? x.bt.r.mez.ids : x.bt.best ? [x.bt.best] : []).forEach(function (k) { g[k] = (g[k] || 0) + 1; }); });
    m.ganan = g; m.lider = Object.keys(g).sort(function (a, b) { return g[b] - g[a]; })[0];
  };
  M.MODELOS.forEach(function (m) { m.metodos = TODOS.slice(); m.anios = 5; m.oculto = 12; m.calculado = true; M.recalc(m); });

  /* Error de cada metodo en todo el modelo (ponderado por tamano) */
  M.errMetodo = function (m, id) {
    var e = 0, w = 0; m.items.forEach(function (it) { var r = it.bt.r[id]; if (r && r.p && r.err != null) { var s = suma(it.bt.real, it.bt.real.length); e += r.err * s; w += s; } });
    return w ? e / w : null;
  };
  // articulos comparables: los errores por metodo solo son justos sobre los mismos articulos
  M.cuantos = function (m, id) { return m.items.filter(function (it) { return it.bt.r[id] && it.bt.r[id].p; }).length; };

  M.CORRIDAS = [
    ['C-0148', 'red', '10 dic 2026, 4:20 a. m.', 'Programada', '31 s', 'ok', 'Completa'],
    ['C-0147', 'inv', '7 dic 2026, 5:12 a. m.', 'Programada', '6 min 40 s', 'av', 'Completa con 2 avisos'],
    ['C-0146', 'pre', '5 dic 2026, 6:02 a. m.', 'Programada', '48 s', 'ok', 'Completa'],
    ['C-0145', 'pro', '4 dic 2026, 8:40 p. m.', 'Programada', '52 s', 'ok', 'Completa'],
    ['C-0144', 'inv', '3 dic 2026, 10:15 a. m.', 'Manual', '1 min 12 s', 'er', 'Fall\u00f3: el Hist\u00f3rico no respondi\u00f3'],
    ['C-0143', 'inv', '30 nov 2026, 5:12 a. m.', 'Programada', '6 min 31 s', 'ok', 'Completa'],
    ['C-0142', 'pro', '27 nov 2026, 8:40 p. m.', 'Programada', '50 s', 'ok', 'Completa'],
    ['C-0141', 'red', '26 nov 2026, 3:07 p. m.', 'Manual', '9 s', 'ca', 'Cancelada por el usuario']
  ];
  M.HIST = [
    { n: 'Ventas 2020-2026', m: 'inv', r: 4812340, peso: '1,1 GB', hoy: 3120, desde: 'dic 2020' },
    { n: '\u00d3rdenes de producci\u00f3n', m: 'pro', r: 914700, peso: '212 MB', hoy: 410, desde: 'dic 2020' },
    { n: 'Movimientos contables', m: 'pre', r: 386120, peso: '94 MB', hoy: 268, desde: 'dic 2020' },
    { n: 'M\u00e9tricas de publicaciones', m: 'red', r: 128450, peso: '31 MB', hoy: 95, desde: 'dic 2020' }
  ];
})();
