/* =====================================================================
   MAQUETA Pronosticos - MOTOR: metodos de calculo reales, en el navegador.
   Los errores que se ven en pantalla son calculados, no inventados.
   Cada metodo recibe la historia (y) y cuantos meses predecir (h).
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M;

  M.METODOS = [
    { id: 'mm', nombre: 'Promedio m\u00f3vil', corto: 'Promedio m\u00f3vil', explica: 'Toma los \u00faltimos meses, los promedia y repite ese valor hacia adelante. Simple y dif\u00edcil de enga\u00f1ar.', sirve: 'Ventas parejas, sin subidas ni temporadas' },
    { id: 'ses', nombre: 'Suavizado simple', corto: 'Suavizado', explica: 'Tambi\u00e9n promedia, pero lo reciente pesa m\u00e1s que lo antiguo. Cada mes hacia atr\u00e1s cuenta un poco menos.', sirve: 'Ventas parejas que cambian de nivel despacio' },
    { id: 'holt', nombre: 'Holt (tendencia)', corto: 'Holt', explica: 'Sigue dos cosas a la vez: en qu\u00e9 nivel van las ventas y con qu\u00e9 pendiente suben o bajan.', sirve: 'Ventas que crecen o caen de forma sostenida' },
    { id: 'hw', nombre: 'Holt-Winters (tendencia y temporada)', corto: 'Holt-Winters', explica: 'Separa las ventas en tres capas: el nivel, la pendiente y lo que se repite cada a\u00f1o. Luego las suma.', sirve: 'Ventas con temporadas altas y bajas' },
    { id: 'cro', nombre: 'Croston (ventas espaciadas)', corto: 'Croston', explica: 'Ignora los meses en cero. Estima cada cu\u00e1nto se vende y cu\u00e1nto se lleva el cliente cuando compra.', sirve: 'Repuestos que se venden de vez en cuando' },
    { id: 'sn', nombre: 'Mismo mes del a\u00f1o pasado', corto: 'A\u00f1o pasado', explica: 'Copia el a\u00f1o anterior, mes por mes. Es la vara m\u00ednima: si un m\u00e9todo no le gana, no vale la pena.', sirve: 'Comparar: es el punto de referencia' },
    { id: 'reg', nombre: 'Tendencia con temporada', corto: 'Tendencia', explica: 'Traza la recta que mejor sigue las ventas y le suma el comportamiento t\u00edpico de cada mes.', sirve: 'Crecimiento estable con meses muy marcados' },
    { id: 'comb', nombre: 'Combinado', corto: 'Combinado', explica: 'Promedia los siete m\u00e9todos m\u00e1s conocidos. Rara vez es el mejor, pero casi nunca es el peor.', sirve: 'Cuando ning\u00fan m\u00e9todo gana con claridad' },
    { id: 'prop', nombre: 'Modelo propio (entrenado con tus datos)', corto: 'Propio', explica: 'Estudia la historia de todos a la vez y aprende cu\u00e1ndo se equivocan los otros m\u00e9todos. Luego los corrige.', sirve: 'Muchos art\u00edculos con historia parecida' }
  ];
  M.met = function (id) { return M.METODOS.filter(function (m) { return m.id === id; })[0]; };
  M.col = function (id) { return 'var(--m-' + id + ')'; };

  function mean(a) { var s = 0; for (var i = 0; i < a.length; i++) { s += a[i]; } return a.length ? s / a.length : 0; }
  function rep(v, h) { var o = []; for (var i = 0; i < h; i++) { o.push(Math.max(0, v)); } return o; }
  function pos(v) { return Math.max(0, v); }
  M.mean = mean;

  var FIT = M.FIT = {}, BASE = ['mm', 'ses', 'holt', 'hw', 'cro', 'sn', 'reg']; // los que promedia el combinado
  FIT.mm = function (y, h) {
    var best = null;
    [2, 3, 4, 6, 12].forEach(function (k) {
      if (y.length < k + 3) { return; }
      var e = 0, c = 0;
      for (var t = Math.max(k, y.length - 24); t < y.length; t++) { e += Math.abs(y[t] - mean(y.slice(t - k, t))); c++; }
      if (!best || e / c < best.e) { best = { e: e / c, k: k }; }
    });
    if (!best) { return { na: 'Historia muy corta' }; }
    return { p: rep(mean(y.slice(-best.k)), h), par: 'Promedia los \u00faltimos ' + best.k + ' meses' };
  };
  FIT.ses = function (y, h) {
    var best = null;
    for (var a = 1; a <= 9; a++) {
      var l = y[0], e = 0;
      for (var t = 1; t < y.length; t++) { if (t > 3) { e += Math.abs(y[t] - l); } l += a / 10 * (y[t] - l); }
      if (!best || e < best.e) { best = { e: e, a: a / 10, l: l }; }
    }
    return { p: rep(best.l, h), par: 'El \u00faltimo mes pesa ' + Math.round(best.a * 100) + '%' };
  };
  FIT.holt = function (y, h) {
    if (y.length < 8) { return { na: 'Necesita 8 meses de historia' }; }
    var best = null;
    [0.1, 0.2, 0.3, 0.5, 0.7].forEach(function (a) { [0.02, 0.05, 0.1, 0.2].forEach(function (b) {
      var l = y[0], d = (y[5] - y[0]) / 5, e = 0;
      for (var t = 1; t < y.length; t++) { var f = l + d; if (t > 5) { e += Math.abs(y[t] - f); } var l2 = f + a * (y[t] - f); d += b * ((l2 - l) - d); l = l2; }
      if (!best || e < best.e) { best = { e: e, l: l, d: d }; }
    }); });
    var p = []; for (var i = 1; i <= h; i++) { p.push(pos(best.l + best.d * i)); }
    return { p: p, par: (best.d >= 0 ? 'Sube ' : 'Baja ') + M.num(Math.abs(best.d), 1) + ' por mes' };
  };
  FIT.hw = function (y, h) {
    if (y.length < 24) { return { na: 'Necesita 2 a\u00f1os de historia' }; }
    var l0 = mean(y.slice(0, 12)), d0 = (mean(y.slice(12, 24)) - l0) / 12, s0 = [], best = null;
    for (var i = 0; i < 12; i++) { s0.push(((y[i] - l0) + (y[i + 12] - l0 - d0 * 12)) / 2); }
    [0.1, 0.25, 0.45].forEach(function (a) { [0.01, 0.06].forEach(function (b) { [0.1, 0.25, 0.45].forEach(function (g) {
      var l = l0, d = d0, s = s0.slice(), e = 0;
      for (var t = 0; t < y.length; t++) {
        var k = t % 12, f = l + d + s[k];
        if (t >= 12) { e += Math.abs(y[t] - f); }
        var l2 = a * (y[t] - s[k]) + (1 - a) * (l + d);
        d = b * (l2 - l) + (1 - b) * d; s[k] = g * (y[t] - l2) + (1 - g) * s[k]; l = l2;
      }
      if (!best || e < best.e) { best = { e: e, l: l, d: d, s: s }; }
    }); }); });
    var p = []; for (var j = 1; j <= h; j++) { p.push(pos(best.l + best.d * j + best.s[(y.length + j - 1) % 12])); }
    return { p: p, par: 'Nivel, pendiente y 12 meses de temporada' };
  };
  FIT.cro = function (y, h) {
    var z = y.filter(function (v) { return v === 0; }).length / y.length;
    if (z < 0.15) { return { na: 'Se vende casi todos los meses' }; }
    var a = 0.15, q = null, g = null, gap = 1;
    y.forEach(function (v) { if (v > 0) { q = q == null ? v : q + a * (v - q); g = g == null ? gap : g + a * (gap - g); gap = 1; } else { gap++; } });
    if (q == null) { return { na: 'Sin ventas' }; }
    return { p: rep(q / g, h), par: 'Una venta cada ' + M.num(g, 1) + ' meses, de ' + M.num(q, 0), gap: g, q: q };
  };
  FIT.sn = function (y, h) {
    if (y.length < 12) { return { na: 'Necesita 1 a\u00f1o de historia' }; }
    var p = []; for (var i = 0; i < h; i++) { p.push(y[y.length - 12 + (i % 12)]); }
    return { p: p, par: 'Copia los \u00faltimos 12 meses' };
  };
  FIT.reg = function (y, h) {
    if (y.length < 24) { return { na: 'Necesita 2 a\u00f1os de historia' }; }
    var n = y.length, s = []; for (var i = 0; i < 12; i++) { s.push(0); }
    var a = 0, b = 0;
    for (var it = 0; it < 4; it++) {
      var sx = 0, sy = 0, sxx = 0, sxy = 0;
      for (var t = 0; t < n; t++) { var v = y[t] - s[t % 12]; sx += t; sy += v; sxx += t * t; sxy += t * v; }
      b = (n * sxy - sx * sy) / (n * sxx - sx * sx); a = (sy - b * sx) / n;
      var sm = [], sc = []; for (i = 0; i < 12; i++) { sm.push(0); sc.push(0); }
      for (t = 0; t < n; t++) { sm[t % 12] += y[t] - a - b * t; sc[t % 12]++; }
      for (i = 0; i < 12; i++) { s[i] = sm[i] / sc[i]; }
    }
    var p = []; for (i = 0; i < h; i++) { p.push(pos(a + b * (n + i) + s[(n + i) % 12])); }
    return { p: p, par: (b >= 0 ? 'Crece ' : 'Cae ') + M.num(Math.abs(b) * 12, 0) + ' al a\u00f1o' };
  };

  /* Corre los metodos pedidos sobre una historia */
  M.correr = function (y, h, ids, ctx) {
    var out = {}, acc = [], usados = 0;
    M.METODOS.forEach(function (m) {
      if (m.id === 'comb' || m.id === 'prop') { return; }
      var r = FIT[m.id](y, h);
      if (r.p && BASE.indexOf(m.id) >= 0) { usados++; for (var i = 0; i < h; i++) { acc[i] = (acc[i] || 0) + r.p[i]; } }
      if (ids.indexOf(m.id) >= 0) { out[m.id] = r; }
    });
    if (ids.indexOf('comb') >= 0) { out.comb = { p: acc.map(function (v) { return v / usados; }), par: 'Promedio de ' + usados + ' m\u00e9todos' }; }
    if (ids.indexOf('prop') >= 0) { out.prop = ctx ? ctx.predice(y, h) : { na: 'Sin entrenar' }; }
    return out;
  };

  /* Error: de cada 100 unidades reales, en cuantas se equivoco */
  M.error = function (real, pred, hasta) {
    var n = hasta == null ? real.length : hasta, e = 0, r = 0, b = 0;
    for (var i = 0; i < n; i++) { e += Math.abs(real[i] - pred[i]); r += real[i]; b += pred[i] - real[i]; }
    return r > 0 ? { err: e / r * 100, sesgo: b / r * 100, mae: e / n } : null;
  };

  /* Simulacion a ciegas: esconde los ultimos meses (oculto), entrena con los anteriores y compara */
  M.ciegas = function (y, anios, oculto, ids, ctx, observa) {
    var cut = y.length - oculto, ini = Math.max(0, cut - anios * 12);
    var tr = y.slice(ini, cut), real = y.slice(cut);
    if (tr.length < 6) { return { ok: false, real: real, cut: cut, ini: ini, r: {} }; }
    var r = M.correr(tr, oculto, ids, ctx), best = null;
    Object.keys(r).forEach(function (k) {
      if (!r[k].p) { return; }
      var x = M.error(real, r[k].p);
      if (x && M.suma(r[k].p, oculto) === 0 && M.suma(tr, tr.length) > 0) { x = null; }
      if (x) { r[k].err = x.err; r[k].sesgo = x.sesgo; r[k].mae = x.mae; if ((!best || x.err < r[best].err) && !(observa && k === 'prop')) { best = k; } }
    });
    return { ok: true, real: real, cut: cut, ini: ini, r: r, best: best };
  };
})();
