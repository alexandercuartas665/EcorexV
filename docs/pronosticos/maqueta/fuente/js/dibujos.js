/* =====================================================================
   MAQUETA Pronosticos - PAGINA DE METODOS: el catalogo completo, y como
   piensa cada uno de los nuevos (dibujos animados).
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, S = M.S, D = M.DIBUJO, DIB = D.DIB, X = D.X, N = D.N, bw = D.bw, esc = D.esc, bar = D.bar, lin = D.lin, pto = D.pto, piso = D.piso, futuro = D.futuro;
  function tope(v) { return Math.max(0, Math.min(1, v)); }
  function suave(v) { v = tope(v); return v * v * (3 - 2 * v); }
  function txt(s) { return '<text x="8" y="14" class="ax fuerte">' + s + '</text>'; }
  function recta(y) { var n = y.length, sx = 0, sy = 0, sxx = 0, sxy = 0; y.forEach(function (v, i) { sx += i; sy += v; sxx += i * i; sxy += i * v; }); var b = (n * sxy - sx * sy) / (n * sxx - sx * sx); return [(sy - b * sx) / n, b]; }
  function estacion(y) { var m = M.mean(y), o = []; for (var k = 0; k < 12; k++) { o.push(((y[k] || 0) + (y[k + 12] || 0)) / 2 - m); } return o; }

  DIB.hd = function (y, t, c) {
    var Y = esc(y), s = piso(), p = Math.min(N - 1, 1 + t / 0.78 * (N - 1)), k = Math.floor(p), l = y[0], d = 0, tr = [], a = [], b = [], i;
    for (i = 0; i <= k; i++) { var l2 = l + d + 0.4 * (y[i] - l - d); d += 0.2 * (l2 - l - d); l = l2; tr.push([X(i), Y(l)]); }
    y.forEach(function (v, j) { s += bar(j, v, Y, j <= k ? 0.4 : 0.15); });
    var f = function (j) { return Math.max(0, l + d * 4 * (1 - Math.pow(0.8, j))); };
    for (i = 0; i <= 5; i++) { a.push([X(k + i), Y(Math.max(0, l + d * i))]); b.push([X(k + i), Y(f(i))]); }
    s += lin(tr, c, 3); if (t < 0.8) { s += lin(a, 'var(--ink-3)', 1.8, 'stroke-dasharray="1 6"') + lin(b, c, 2.5, 'stroke-dasharray="1 6"'); }
    return s + pto(X(k), Y(l), c) + futuro(function (j) { return f(j + 1); }, t, Y, c);
  };
  DIB.hwm = function (y, t, c) {
    var s = piso(), k = tope(t / 0.85) * 29, w = [], a = [], b = [];
    for (var u = 0; u <= k; u += 0.25) { var q = 30 + u * 2.1; w.push([X(u), 150 - q * (1 + 0.55 * Math.sin(u / 12 * 2 * Math.PI - 1.2))]); a.push([X(u), 150 - q * 1.55]); b.push([X(u), 150 - q * 0.45]); }
    s += lin(a, 'var(--ink-3)', 1.5, 'stroke-dasharray="2 6"') + lin(b, 'var(--ink-3)', 1.5, 'stroke-dasharray="2 6"') + lin(w, c, 3.5); if (w.length) { s += pto(w[w.length - 1][0], w[w.length - 1][1], c); }
    return s + txt('Si se vende m\u00e1s, la temporada tambi\u00e9n crece');
  };
  DIB.sba = function (y, t, c) {
    var Y = esc(y), s = piso(), g = [], q = [], u = null; y.forEach(function (v, j) { s += v > 0 ? bar(j, v, Y, 0.45) : '<circle cx="' + X(j) + '" cy="149" r="2" fill="var(--ink-3)" opacity=".6"/>'; if (v > 0) { if (u != null) { g.push(j - u); } q.push(v); u = j; } });
    var f = M.mean(q) / (M.mean(g) || 2), e = suave((t - 0.4) / 0.25), z = f * (1 - 0.18 * e), k = tope(t / 0.35) * 29;
    s += lin([[X(0), Y(f)], [X(k), Y(f)]], 'var(--ink-3)', 2, 'stroke-dasharray="2 6"'); if (t > 0.36) { s += lin([[X(0), Y(z)], [X(29), Y(z)]], c, 3.5); }
    return s + txt(t > 0.4 ? 'Croston se pasa un poco: aqu\u00ed se baja' : 'Primero calcula lo mismo que Croston');
  };
  DIB.tsb = function (y, t, c) {
    var Y = esc(y), s = piso(), k = Math.floor(Math.min(N - 1, t / 0.8 * N)), p = 0.5, z = 0, pts = [];
    y.forEach(function (v, j) { if (j <= k) { p += 0.18 * ((v > 0 ? 1 : 0) - p); if (v > 0) { z = z ? z + 0.2 * (v - z) : v; } pts.push([X(j), 150 - p * 120]); } s += v > 0 ? bar(j, v, Y, j <= k ? 0.5 : 0.15) : '<circle cx="' + X(j) + '" cy="149" r="2" fill="var(--ink-3)" opacity=".6"/>'; });
    s += lin(pts, c, 3) + pto(pts[k][0], pts[k][1], c); var f = p * z;
    return s + txt('Probabilidad de vender: ' + Math.round(p * 100) + '%') + futuro(function () { return f; }, t, Y, c);
  };
  DIB.des = function (y, t, c) {
    var Y = esc(y), s = piso(), e = suave((t - 0.15) / 0.25), o = estacion(y), r, z = [];
    y.forEach(function (v, j) { var q = Math.max(0, v - o[j % 12] * e); z.push(q); s += bar(j, q, Y, 0.4); });
    r = recta(z); if (t > 0.5) { var k = tope((t - 0.5) / 0.22) * (N - 1); s += lin([[X(0), Y(r[0])], [X(k), Y(r[0] + r[1] * k)]], c, 3); }
    return s + txt(t < 0.5 ? '1. Le quita la temporada' : t < 0.8 ? '2. Predice lo que queda' : '3. Le devuelve la temporada') + futuro(function (i) { return Math.max(0, r[0] + r[1] * (N + i) + o[(N + i) % 12]); }, t, Y, c);
  };
  DIB.theta = function (y, t, c) {
    var Y = esc(y), s = piso(), r = recta(y), l = y[0], tr = [], k = tope(t / 0.6) * (N - 1), i;
    y.forEach(function (v, j) { s += bar(j, v, Y, 0.25); }); for (i = 0; i <= Math.floor(k); i++) { l += 0.35 * (y[i] - l); tr.push([X(i), Y(l)]); }
    s += lin([[X(0), Y(Math.max(0, r[0]))], [X(k), Y(Math.max(0, r[0] + r[1] * k))]], 'var(--ink-2)', 2.2, 'stroke-dasharray="2 6"') + lin(tr, c, 2.4, 'opacity=".6"');
    return s + txt(t < 0.65 ? 'Punteada, la historia larga. Continua, lo reciente' : 'El pron\u00f3stico va por la mitad') + futuro(function (j) { return Math.max(0, (r[0] + r[1] * (N + j) + l) / 2); }, t, Y, c);
  };
  DIB.ari = function (y, t, c) {
    var Y = esc(y), s = piso(), p = Math.min(N - 1, 3 + t / 0.78 * (N - 3)), k = Math.floor(p), m = M.mean(y), tr = [], i;
    y.forEach(function (v, j) { s += bar(j, v, Y, j >= k - 3 && j < k ? 0.85 : 0.22); });
    for (i = 3; i <= k; i++) { tr.push([X(i), Y(m + 0.5 * (y[i - 1] - m) + 0.2 * (y[i - 2] - m))]); }
    [3, 2, 1].forEach(function (a) { s += '<path d="M' + X(k - a) + ' 156Q' + (X(k) - a * bw / 2) + ' ' + (156 + 5 + a * 4) + ' ' + X(k) + ' 156" fill="none" style="stroke:' + c + '" stroke-width="' + (4.2 - a) + '"/>'; });
    var u = y[N - 1] - m; return s + lin(tr, c, 3) + pto(X(k), tr[tr.length - 1][1], c) + txt('Cada mes depende de los anteriores') + futuro(function (j) { return Math.max(0, m + u * Math.pow(0.65, j + 1)); }, t, Y, c);
  };
  DIB.sari = function (y, t, c) {
    var Y = esc(y), s = piso(), k = Math.min(N - 1, 12 + Math.floor(t / 0.75 * 12)), a = X(k - 12), b = X(k), f = M.mean(y.slice(-6)) - M.mean(y.slice(-18, -12));
    y.forEach(function (v, j) { s += bar(j, v, Y, j === k || j === k - 12 ? 1 : 0.22, j === k || j === k - 12 ? c : null); });
    if (t < 0.8) { s += '<path d="M' + a + ' ' + (Y(y[k - 12]) - 5) + 'Q' + (a + b) / 2 + ' ' + Math.max(8, Math.min(Y(y[k]), Y(y[k - 12])) - 46) + ' ' + b + ' ' + (Y(y[k]) - 5) + '" fill="none" style="stroke:' + c + '" stroke-width="2" stroke-dasharray="3 5"/>'; }
    return s + txt(t < 0.8 ? 'Cada mes contra el mismo del a\u00f1o pasado' : 'El a\u00f1o pasado, m\u00e1s lo que cambi\u00f3') + futuro(function (i) { return Math.max(0, y[12 + i] + f * 0.7); }, t, Y, c);
  };

  DIB.mez = function (y, t, c) { // todos opinan, quedan tres, y se promedian
    var Y = esc(y), s = piso(), u = y[N - 1], m = M.mean(y.slice(-8)), k = tope(t / 0.3) * 5.5, e = suave((t - 0.34) / 0.14), z = suave((t - 0.58) / 0.22), fin = [0.5, 0.75, 0.95, 1.08, 1.22, 1.5, 1.75], col = { 2: 'var(--m-hw)', 3: 'var(--m-ses)', 4: 'var(--m-reg)' }, med = (fin[2] + fin[3] + fin[4]) / 3;
    y.forEach(function (v, j) { s += bar(j, v, Y, 0.3); });
    fin.forEach(function (q, i) { var b = [2, 3, 4].indexOf(i) >= 0, r = b ? q + (med - q) * z : q, pts = []; for (var a = 0; a <= k; a += 0.5) { pts.push([X(N - 1 + a), Y(Math.max(0, u + (m * r - u) * a / 5.5))]); } s += lin(pts, b && e > 0.5 ? (z > 0.97 ? c : col[i]) : 'var(--ink-3)', b ? 2 + e + (z > 0.97 ? 1 : 0) : 1.6, 'opacity="' + (b ? 0.9 : 0.7 * (1 - e * 0.8)) + '"'); });
    return s + txt(t < 0.34 ? '1. Cada m\u00e9todo da su respuesta' : t < 0.58 ? '2. Quedan los 3 que menos han fallado' : '3. Se promedian');
  };

  /* ---------------- Pagina ---------------- */
  function gana() { var g = {}, n = 0; M.MODELOS.forEach(function (m) { n += m.items.length; Object.keys(m.ganan).forEach(function (k) { g[k] = (g[k] || 0) + m.ganan[k]; }); }); g._n = n; g._mx = Math.max.apply(null, M.METODOS.map(function (q) { return g[q.id] || 0; })); return g; }
  function carta(k, g) {
    var q = M.met(k), n = g[k] || 0;
    return '<button class="mt-c" data-act="metVer" data-k="' + k + '"><div class="mt-h"><i style="background:' + M.bg(k) + '"></i><b>' + q.nombre + '</b></div><p>' + q.sirve + '</p><div class="mt-f"><span class="mt-b"><em style="width:' + n / g._mx * 100 + '%;background:' + M.bg(k) + '"></em></span><span>' + (n ? 'En ' + n + (n === 1 ? ' mezcla' : ' mezclas') : 'En ninguna mezcla') + '</span></div></button>';
  }
  M.vMetodos = function (cab) {
    var g = gana();
    return cab + '<button class="mt-c mt-lead" data-act="metVer" data-k="mez"><span class="copa" style="--c:var(--m-mez)">' + I('layers', 22) + '</span><span><b>' + M.MEZ.nombre + '</b><span>Es lo que usa cada art\u00edculo: prueba todos los m\u00e9todos en tres \u00e9pocas y promedia los 3 que menos fallaron.</span></span><em>Ver c\u00f3mo funciona</em></button>' +
      '<p class="mt-n">La barra dice en cu\u00e1ntas de las ' + g._n + ' mezclas de ejemplo entra cada m\u00e9todo. Toca uno para ver c\u00f3mo piensa.</p>' +
      M.FAMILIAS.map(function (f) { return '<section class="mt-s"><div class="sub-h"><h4>' + f[0] + '</h4><span class="muted">' + f[1] + '</span></div><div class="mt-g">' + f[2].map(function (k) { return carta(k, g); }).join('') + '</div></section>'; }).join('') +
      '<section class="mt-s"><div class="sub-h"><h4>Para m\u00e1s adelante</h4><span class="muted">Todav\u00eda no calculan. Aqu\u00ed dice qu\u00e9 les hace falta</span></div><div class="mt-g tres">' + M.FUTUROS.map(function (f) { return '<article class="mt-c fut"><div class="mt-h"><span class="module-icon">' + I(f.ico) + '</span><b>' + f.nombre + '</b></div><p>' + f.explica + '</p><dl><dt>Sirve para</dt><dd>' + f.sirve + '</dd><dt>Necesita</dt><dd>' + f.pide + '</dd><dt>Por qu\u00e9 espera</dt><dd>' + f.por + '</dd></dl></article>'; }).join('') + '</div></section>';
  };
  ACT.metVer = function (el) {
    var k = el.getAttribute('data-k'), q = M.met(k), esp = ['cro', 'sba', 'tsb'].indexOf(k) >= 0, y = esp ? [0, 8, 0, 0, 11, 0, 7, 0, 0, 0, 9, 0, 0, 12, 0, 0, 8, 0, 0, 0, 10, 0, 9, 0] : M.MODELOS[0].items[0].y.slice(-24), t0 = performance.now(), T;
    var don = M.MODELOS.filter(function (m) { return m.metodos.indexOf(k) >= 0 && k !== 'mez'; }).map(function (m) { var c = M.cuantos(m, k); return { l: m.tipo, v: m.ganan[k] || 0, c: c, n: m.items.length }; });
    var bg = M.modal('<div class="modal-head"><div><h3>' + q.nombre + '</h3><p>' + q.explica + '</p></div><button class="modal-x" data-act="closeModal">\u00d7</button></div><div class="modal-body"><div class="mt-d"></div><div class="mt-i"><div><span>Sirve para</span><b>' + q.sirve + '</b></div><div><span>Historia que necesita</span><b>' + M.PIDE[k][0] + '</b></div><div><span>Se ajusta solo</span><b>' + M.PIDE[k][1] + '</b></div></div><div class="sub-h"><h4>' + (k === 'mez' ? 'Cu\u00e1nto falla en cada modelo' : 'En cu\u00e1ntas mezclas entra') + '</h4></div>' +
      M.barras(k === 'mez' ? M.MODELOS.map(function (m) { var e = M.errMetodo(m, 'mez'); return { l: m.tipo, v: e || 0, t: e == null ? 'Calculando' : M.num(e, 1) + '%', color: M.bg('mez') }; }) : don.map(function (d) { return { l: d.l, v: d.v, t: d.c ? d.v + ' de ' + d.c : 'No aplica', color: M.bg(k) }; })) + '</div>', 'md', function () { clearInterval(T); });
    var dib = function () { var b = bg.querySelector('.mt-d'); if (!b || !bg.isConnected) { clearInterval(T); return; } b.innerHTML = '<svg viewBox="0 0 440 170">' + DIB[k](y, matchMedia('(prefers-reduced-motion: reduce)').matches ? 0.98 : (performance.now() - t0) % 6200 / 6200, M.col(k)) + '</svg>'; };
    dib(); T = setInterval(dib, 40);
  };

  /* ---------------- Con 17 metodos no cabe todo: se ven los mejores ---------------- */
  M.masMet = function (n, tope) { return n <= tope ? '' : '<button class="cd-link mt-mas" data-act="verM">' + (S.verM ? 'Ver solo los mejores' : 'Ver los ' + n + ' m\u00e9todos') + '</button>'; };
  ACT.verM = function () { S.verM = !S.verM; M.pintaTab(true); };
})();
