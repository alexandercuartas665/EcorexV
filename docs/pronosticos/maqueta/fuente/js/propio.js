/* =====================================================================
   MAQUETA Pronosticos - MODELO PROPIO: se entrena de verdad, en el navegador.
   Son arboles de decision que se suman (gradient boosting). Parten del
   promedio de los metodos y aprenden, con la historia de todos los articulos,
   en que casos ese promedio se equivoca. Nunca ve los meses escondidos.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, FIT = M.FIT, mean = M.mean, H = 12;
  var SEN = M.SENALES = ['Promedio de los m\u00e9todos', '\u00daltimos 3 meses', '\u00daltimo mes', 'Mismo mes del a\u00f1o pasado', 'Mismo mes, hace dos a\u00f1os', 'Lo que hace su grupo ese mes', 'Si viene subiendo o bajando', 'Meses sin ventas', 'Qu\u00e9 tan irregular es', 'Qu\u00e9 tan lejos est\u00e1 el mes', 'Holt-Winters', 'Tendencia con temporada'];
  var BASE = ['mm', 'ses', 'holt', 'hw', 'cro', 'sn', 'reg'], P = { rondas: 80, hondo: 3, paso: 0.1, cortes: 10 };

  function parte(y) { // lo que se sabe de un articulo en un momento dado
    var n = y.length; if (n < 12) { return null; }
    var u = y.slice(-12), L = mean(u); if (!(L > 0)) { return null; }
    var b = [], c = 0, r = {}, i, v = 0;
    BASE.forEach(function (k) { var q = FIT[k](y, H); if (q.p) { r[k] = q.p; c++; for (i = 0; i < H; i++) { b[i] = (b[i] || 0) + q.p[i]; } } });
    for (i = 0; i < H; i++) { b[i] /= c; }
    u.forEach(function (q) { v += Math.abs(q - L); });
    var a = n >= 24 ? y.slice(-24, -12) : null, La = a ? mean(a) : 0;
    return { n: n, L: L, b: b, r: r, u: u, m3: mean(y.slice(-3)) / L, ult: y[n - 1] / L, a: La > 0 ? a : null, La: La, tr: La > 0 ? Math.max(-1, Math.min(2, (L - La) / L)) : 0, z: y.filter(function (q) { return q === 0; }).length / n, v: v / 12 / L };
  }
  function senales(s, k, g) { var t = k % 12, L = s.L; return [s.b[t] / L, s.m3, s.ult, s.u[t] / L, s.a ? s.a[t] / s.La : s.u[t] / L, g, s.tr, s.z, s.v, (k + 1) / 12, (s.r.hw ? s.r.hw[t] : s.b[t]) / L, (s.r.reg ? s.r.reg[t] : s.b[t]) / L]; }

  // comportamiento tipico de cada mes dentro del grupo (fin = ultimo mes conocido, en calendario)
  function perfiles(xs, fin) {
    var o = {}, pon = function (k, x) { var q = o[k] || (o[k] = { s: new Array(12).fill(0), c: new Array(12).fill(0) }), n = x.y.length, L = mean(x.y.slice(-36)); if (!(L > 0)) { return; } x.y.slice(-36).forEach(function (v, i, a) { var mk = M.mesK(fin - a.length + i); q.s[mk] += v / L; q.c[mk]++; }); };
    xs.forEach(function (x) { pon(x.g, x); pon('*', x); });
    Object.keys(o).forEach(function (k) { o[k] = o[k].s.map(function (v, i) { return o[k].c[i] ? v / o[k].c[i] : 1; }); });
    return function (g, mk) { var q = o[g] || o['*']; return q ? q[mk] : 1; };
  }
  // lo ya calculado de un articulo se reutiliza: el examen, el simulacro y el pronostico comparten casi todo
  function parteC(x, y, o) { var c = x.x._pt || (x.x._pt = {}), k = x.ini + ':' + o; if (c[k] === undefined) { c[k] = parte(y.slice(0, o)); } return c[k]; }
  function muestras(xs, fin, hasta) { // hasta: cuantos meses finales no se pueden usar como respuesta
    var X = [], Y = [], pf = perfiles(xs.map(function (x) { return { g: x.g, y: hasta ? x.y.slice(0, -hasta) : x.y }; }), fin - hasta), n = fin - hasta;
    xs.forEach(function (x) {
      var y = hasta ? x.y.slice(0, -hasta) : x.y, N = y.length;
      for (var o = N - 1; o >= 12; o -= 4) {
        var s = parteC(x, y, o); if (!s) { continue; }
        for (var k = 0; k < H && o + k < N; k += (o + 5 < N ? 2 : 1)) { X.push(senales(s, k, pf(x.g, M.mesK(n - N + o + k)))); Y.push(Math.max(-1.5, Math.min(1.5, (y[o + k] - s.b[k]) / s.L))); }
      }
    });
    return { X: X, Y: Y, pf: pf };
  }

  /* ---- arboles ---- */
  function cortes(X) { return SEN.map(function (_, j) { var v = X.map(function (x) { return x[j]; }).sort(function (a, b) { return a - b; }), o = []; for (var i = 1; i < P.cortes; i++) { var q = v[Math.floor(v.length * i / P.cortes)]; if (o[o.length - 1] !== q) { o.push(q); } } return o; }); }
  function arbol(X, B, R, ct, ids, d, imp, mn) {
    var s = 0, i, j, b, n = ids.length; for (i = 0; i < n; i++) { s += R[ids[i]]; }
    if (d === 0 || n < mn * 2) { return s / (n + 5); }
    var bg = 0, bj = -1, bb = 0, p0 = s * s / (n + 5);
    for (j = 0; j < ct.length; j++) {
      var K = ct[j].length + 1, S = new Array(K).fill(0), C = new Array(K).fill(0), sl = 0, cl = 0, Bj = B[j];
      for (i = 0; i < n; i++) { b = Bj[ids[i]]; S[b] += R[ids[i]]; C[b]++; }
      for (b = 0; b < K - 1; b++) { sl += S[b]; cl += C[b]; if (cl < mn || n - cl < mn) { continue; } var g = sl * sl / (cl + 5) + (s - sl) * (s - sl) / (n - cl + 5) - p0; if (g > bg) { bg = g; bj = j; bb = b; } }
    }
    if (bj < 0) { return s / (n + 5); }
    imp[bj] += bg; var l = [], r = []; for (i = 0; i < n; i++) { (B[bj][ids[i]] <= bb ? l : r).push(ids[i]); }
    return { j: bj, c: ct[bj][bb], l: arbol(X, B, R, ct, l, d - 1, imp, mn), r: arbol(X, B, R, ct, r, d - 1, imp, mn) };
  }
  function cae(a, x) { while (typeof a === 'object') { a = x[a.j] < a.c ? a.l : a.r; } return a; }
  function entrena(d, rondas, ver) {
    var X = d.X, n = X.length, ct = cortes(X), R = d.Y.slice(), ids = R.map(function (_, i) { return i; }), imp = SEN.map(function () { return 0; }), arb = [], cur = [], mn = Math.max(8, Math.round(n / 40));
    var B = ct.map(function (c, j) { return X.map(function (x) { var b = 0; while (b < c.length && x[j] >= c[b]) { b++; } return b; }); });
    for (var k = 0; k < rondas; k++) {
      var a = arbol(X, B, R, ct, ids, P.hondo, imp, mn); arb.push(a);
      for (var i = 0; i < n; i++) { R[i] -= P.paso * cae(a, X[i]); }
      if (ver) { ver(a, R); }
    }
    return { arb: arb, imp: imp };
  }

  /* Entrena un modelo con todos los articulos de m, sin ver los ultimos `oculto` meses */
  M.entrenar = function (m, oculto, anios, filtro) {
    var fin = M.N - oculto, xs = [];
    m.items.forEach(function (x, i) { if (filtro && !filtro(i)) { return; } var z = x.y.slice(0, x.y.length - oculto), y = z.slice(-(anios || m.anios) * 12); if (y.length >= 18) { xs.push({ g: x.grupo, y: y, x: x, ini: z.length - y.length }); } });
    var V = 12, tr = muestras(xs.filter(function (x) { return x.y.length >= V + 18; }), fin, V), tot = muestras(xs, fin, 0), o = { n: tot.X.length, arts: xs.length, meses: xs.reduce(function (s, x) { return s + x.y.length; }, 0), curva: [], rondas: 0 };
    if (tr.X.length < 60) { o.predice = function () { return { na: 'Hay muy poca historia para entrenar' }; }; o.para = function () { return o; }; o.na = true; o.curva = [[0, 0]]; o.imp = []; return o; }
    // examen interno: el ultimo anio conocido decide cuantas rondas aprende, para que no memorice
    var ex = []; xs.forEach(function (x) { if (x.y.length < V + 18) { return; } var y = x.y.slice(0, -V), s = parte(y); if (s) { for (var k = 0; k < V; k++) { ex.push({ x: senales(s, k, tr.pf(x.g, M.mesK(fin - V + k))), b: s.b[k], L: s.L, r: x.y[y.length + k], c: 0 }); } } });
    var den = ex.reduce(function (s, e) { return s + e.r; }, 0) || 1, mide = function () { return ex.reduce(function (s, e) { return s + Math.abs(e.r - Math.max(0, e.b + e.c * e.L)); }, 0) / den * 100; };
    var cur = [[mide(), 0]], mejor = 0, e0 = tr.Y.reduce(function (s, v) { return s + Math.abs(v); }, 0); cur[0][1] = cur[0][0];
    entrena(tr, P.rondas, function (a, R) { ex.forEach(function (e) { e.c += P.paso * cae(a, e.x); }); cur.push([mide(), R.reduce(function (s, v) { return s + Math.abs(v); }, 0) / e0 * cur[0][0]]); if (cur[cur.length - 1][0] < cur[mejor][0]) { mejor = cur.length - 1; } });
    o.curva = cur; o.rondas = mejor;
    var f = mejor ? entrena(tot, mejor) : { arb: [], imp: SEN.map(function () { return 0; }) }, si = f.imp.reduce(function (a, b) { return a + b; }, 0) || 1;
    o.imp = f.imp.map(function (v, j) { return { l: SEN[j], v: v / si * 100 }; }).sort(function (a, b) { return b.v - a.v; });
    var pf = tot.pf;
    o.para = function (g, f0) { return { predice: function (y, h) { return o.predice(y, h, g, f0); } }; };
    o.predice = function (y, h, g, f0) {
      var s = parte(y); if (!s) { return { na: 'Necesita 1 a\u00f1o con ventas' }; }
      var p = []; for (var k = 0; k < h; k++) { var kk = k % 12, x = senales(s, kk, pf(g, M.mesK((f0 == null ? fin : f0) + k))), c = 0; for (var q = 0; q < f.arb.length; q++) { c += P.paso * cae(f.arb[q], x); } p.push(Math.max(0, s.b[kk] + c * s.L)); }
      return { p: p, par: f.arb.length ? 'Aprendi\u00f3 de ' + o.arts + ' ' + m.varios : 'Todav\u00eda no encontr\u00f3 qu\u00e9 corregir' };
    };
    return o;
  };
})();
