/* =====================================================================
   MAQUETA Pronosticos - CATALOGO DE METODOS: los que se suman a los del
   motor (calculados de verdad) y los que quedan para mas adelante (ficha).
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, FIT = M.FIT, mean = M.mean;
  function pos(v) { return Math.max(0, v); }
  function rep(v, h) { var o = []; for (var i = 0; i < h; i++) { o.push(pos(v)); } return o; }

  /* ---------------- Tendencia que se frena ---------------- */
  function amortiguado(y) {
    var best = null;
    [0.1, 0.2, 0.3, 0.5, 0.7].forEach(function (a) { [0.05, 0.1, 0.2].forEach(function (b) { [0.8, 0.9, 0.97].forEach(function (f) {
      var l = y[0], d = (y[5] - y[0]) / 5, e = 0;
      for (var t = 1; t < y.length; t++) { var p = l + f * d; if (t > 5) { e += Math.abs(y[t] - p); } var l2 = p + a * (y[t] - p); d = b * (l2 - l) + (1 - b) * f * d; l = l2; }
      if (!best || e < best.e) { best = { e: e, l: l, d: d, f: f }; }
    }); }); });
    best.p = function (h) { var o = [], s = 0, k = 1; for (var i = 0; i < h; i++) { k *= best.f; s += k; o.push(best.l + best.d * s); } return o; };
    return best;
  }
  FIT.hd = function (y, h) {
    if (y.length < 8) { return { na: 'Necesita 8 meses de historia' }; }
    var b = amortiguado(y); return { p: b.p(h).map(pos), par: (b.d >= 0 ? 'Sube' : 'Baja') + ', y cada mes se frena ' + Math.round((1 - b.f) * 100) + '%' };
  };

  /* ---------------- Holt-Winters que multiplica ---------------- */
  FIT.hwm = function (y, h) {
    if (y.length < 24) { return { na: 'Necesita 2 a\u00f1os de historia' }; }
    if (Math.min.apply(null, y) <= 0) { return { na: 'Hay meses sin ventas' }; }
    var l0 = mean(y.slice(0, 12)), l1 = mean(y.slice(12, 24)), d0 = (l1 - l0) / 12, s0 = [], best = null;
    for (var i = 0; i < 12; i++) { s0.push((y[i] / l0 + y[i + 12] / l1) / 2); }
    [0.1, 0.25, 0.45].forEach(function (a) { [0.01, 0.06].forEach(function (b) { [0.1, 0.25, 0.45].forEach(function (g) {
      var l = l0, d = d0, s = s0.slice(), e = 0;
      for (var t = 0; t < y.length; t++) { var k = t % 12, f = (l + d) * s[k]; if (t >= 12) { e += Math.abs(y[t] - f); } var l2 = Math.max(1e-6, a * y[t] / s[k] + (1 - a) * (l + d)); d = b * (l2 - l) + (1 - b) * d; s[k] = Math.max(0.02, g * y[t] / l2 + (1 - g) * s[k]); l = l2; }
      if (!best || e < best.e) { best = { e: e, l: l, d: d, s: s }; }
    }); }); });
    var p = [], alto = 0; for (var j = 1; j <= h; j++) { p.push(pos((best.l + best.d * j) * best.s[(y.length + j - 1) % 12])); }
    best.s.forEach(function (v, k) { if (v > best.s[alto]) { alto = k; } });
    return { p: p, par: 'En el mes m\u00e1s alto vende ' + M.num(best.s[alto], 1) + ' veces lo normal' };
  };

  /* ---------------- Ventas espaciadas ---------------- */
  function espaciada(y) { return y.filter(function (v) { return v === 0; }).length / y.length >= 0.15; }
  FIT.sba = function (y, h) {
    var c = FIT.cro(y, h); if (!c.p) { return c; }
    return { p: rep(c.q / c.gap * 0.925, h), par: 'Croston, con un 7,5% menos' };
  };
  FIT.tsb = function (y, h) {
    if (!espaciada(y)) { return { na: 'Se vende casi todos los meses' }; }
    var z = null, p = y.slice(0, 12).filter(function (v) { return v > 0; }).length / Math.min(12, y.length);
    y.forEach(function (v) { p += 0.1 * ((v > 0 ? 1 : 0) - p); if (v > 0) { z = z == null ? v : z + 0.15 * (v - z); } });
    if (z == null) { return { na: 'Sin ventas' }; }
    return { p: rep(p * z, h), par: 'Cada mes hay ' + Math.round(p * 100) + '% de probabilidad de venta' };
  };

  /* ---------------- Temporadas: lo tipico de cada mes ---------------- */
  function temporada(y) { // suma 0; usa la mediana para que un mes raro no la dane
    var n = y.length, d = [], s = [], i, k;
    for (i = 6; i < n - 6; i++) { var t = (y[i - 6] + y[i + 6]) / 24; for (k = -5; k <= 5; k++) { t += y[i + k] / 12; } (d[i % 12] = d[i % 12] || []).push(y[i] - t); }
    for (k = 0; k < 12; k++) { var a = (d[k] || [0]).slice().sort(function (p, q) { return p - q; }), m = a.length >> 1; s[k] = a.length % 2 ? a[m] : (a[m - 1] + a[m]) / 2; }
    var c = mean(s); return s.map(function (v) { return v - c; });
  }
  FIT.des = function (y, h) {
    if (y.length < 24) { return { na: 'Necesita 2 a\u00f1os de historia' }; }
    var s = temporada(y), b = amortiguado(y.map(function (v, i) { return v - s[i % 12]; }));
    return { p: b.p(h).map(function (v, i) { return pos(v + s[(y.length + i) % 12]); }), par: 'Quita la temporada, predice y la vuelve a poner' };
  };
  FIT.theta = function (y, h) {
    if (y.length < 12) { return { na: 'Necesita 1 a\u00f1o de historia' }; }
    var n = y.length, s = n >= 24 ? temporada(y) : null, x = s ? y.map(function (v, i) { return v - s[i % 12]; }) : y, sx = 0, sy = 0, sxx = 0, sxy = 0, best = null;
    x.forEach(function (v, i) { sx += i; sy += v; sxx += i * i; sxy += i * v; });
    var b = (n * sxy - sx * sy) / (n * sxx - sx * sx);
    for (var a = 1; a <= 9; a++) { var l = x[0], e = 0; for (var t = 1; t < n; t++) { if (t > 3) { e += Math.abs(x[t] - l); } l += a / 10 * (x[t] - l); } if (!best || e < best.e) { best = { e: e, l: l, a: a / 10 }; } }
    var p = []; for (var i = 0; i < h; i++) { p.push(pos(best.l + b / 2 * (i + (1 - Math.pow(1 - best.a, n)) / best.a) + (s ? s[(n + i) % 12] : 0))); }
    return { p: p, par: 'Mitad tendencia larga, mitad lo reciente' };
  };

  /* ---------------- ARIMA y SARIMA (minimos cuadrados en dos pasos) ---------------- */
  function resuelve(X, Y) { // minimos cuadrados, con un freno pequeno para que no se dispare
    var k = X[0].length, A = [], i, j, r;
    for (i = 0; i < k; i++) { A.push(new Array(k + 1).fill(0)); }
    for (r = 0; r < X.length; r++) { for (i = 0; i < k; i++) { for (j = 0; j < k; j++) { A[i][j] += X[r][i] * X[r][j]; } A[i][k] += X[r][i] * Y[r]; } }
    for (i = 0; i < k; i++) { A[i][i] *= 1.02; A[i][i] += 1e-9; }
    for (i = 0; i < k; i++) { var pv = i; for (j = i + 1; j < k; j++) { if (Math.abs(A[j][i]) > Math.abs(A[pv][i])) { pv = j; } } var tm = A[i]; A[i] = A[pv]; A[pv] = tm; if (Math.abs(A[i][i]) < 1e-12) { return null; } for (j = 0; j < k; j++) { if (j !== i) { var f = A[j][i] / A[i][i]; for (r = i; r <= k; r++) { A[j][r] -= f * A[i][r]; } } } }
    return A.map(function (q, z) { return q[k] / q[z]; });
  }
  function vari(a) { var m = mean(a); return a.reduce(function (s, v) { return s + (v - m) * (v - m); }, 0) / a.length; }
  function dif(a, k) { var o = []; for (var i = k; i < a.length; i++) { o.push(a[i] - a[i - k]); } return o; }
  // arma sobre w: rezagos 1..p, errores 1..q y, si se pide, el rezago de hace 12 meses
  function arma(w, anual) {
    var n = w.length, e = new Array(n).fill(0), L = Math.min(6, Math.floor(n / 5)), X = [], Y = [], t, i, best = null, sig = Math.sqrt(vari(w)) || 1, ini = Math.max(L, anual ? 12 : 0, 3);
    for (t = L; t < n; t++) { var f = [1]; for (i = 1; i <= L; i++) { f.push(w[t - i]); } X.push(f); Y.push(w[t]); }
    var c0 = X.length > L + 2 ? resuelve(X, Y) : null; if (c0) { X.forEach(function (x, r) { e[r + L] = Y[r] - x.reduce(function (s, v, z) { return s + v * c0[z]; }, 0); }); }
    [0, 1, 2, 3].forEach(function (p) { [0, 1, 2].forEach(function (q) {
      var A = [], B = []; for (t = ini; t < n; t++) { var r = [1]; for (i = 1; i <= p; i++) { r.push(w[t - i]); } for (i = 1; i <= q; i++) { r.push(e[t - i]); } if (anual) { r.push(w[t - 12]); } A.push(r); B.push(w[t]); }
      var k = A.length ? A[0].length : 0; if (A.length < k + 6) { return; }
      var c = resuelve(A, B); if (!c) { return; }
      var ss = 0; A.forEach(function (r, z) { var v = B[z]; r.forEach(function (x, u) { v -= x * c[u]; }); ss += v * v; });
      var aic = A.length * Math.log(ss / A.length + 1e-9) + 2 * k + 2 * k * (k + 1) / Math.max(1, A.length - k - 1);
      if (!best || aic < best.aic) { best = { aic: aic, c: c, p: p, q: q }; }
    }); });
    if (!best) { return null; }
    best.sigue = function (h) { var z = w.slice(), er = e.slice(), o = [], m = mean(w); for (var s = 0; s < h; s++) { var u = z.length, v = best.c[0], d = 1; for (i = 1; i <= best.p; i++) { v += best.c[d++] * z[u - i]; } for (i = 1; i <= best.q; i++) { v += best.c[d++] * (er[u - i] || 0); } if (anual) { v += best.c[d] * z[u - 12]; } v = Math.max(m - 4 * sig, Math.min(m + 4 * sig, v)); z.push(v); er.push(0); o.push(v); } return o; };
    return best;
  }
  FIT.ari = function (y, h) {
    if (y.length < 24) { return { na: 'Necesita 2 a\u00f1os de historia' }; }
    var d1 = dif(y, 1), d = vari(d1) < vari(y) ? 1 : 0, m = arma(d ? d1 : y, false); if (!m) { return { na: 'No encontr\u00f3 un patr\u00f3n' }; }
    var u = y[y.length - 1], tope = Math.max.apply(null, y) * 2;
    return { p: m.sigue(h).map(function (v) { if (d) { u = Math.min(tope, Math.max(0, u + v)); return u; } return pos(v); }), par: m.p || m.q ? 'Mira ' + Math.max(m.p, m.q) + (Math.max(m.p, m.q) === 1 ? ' mes' : ' meses') + ' hacia atr\u00e1s' : 'No vio relaci\u00f3n entre meses seguidos' };
  };
  FIT.sari = function (y, h) {
    if (y.length < 36) { return { na: 'Necesita 3 a\u00f1os de historia' }; }
    var m = arma(dif(y, 12), true); if (!m) { return { na: 'No encontr\u00f3 un patr\u00f3n' }; }
    var z = y.slice(); m.sigue(h).forEach(function (v) { z.push(pos(z[z.length - 12] + v)); });
    return { p: z.slice(y.length), par: 'Compara con el a\u00f1o pasado' + (m.p || m.q ? ' y con los meses recientes' : '') };
  };

  /* ---------------- Datos de cada metodo ---------------- */
  var NUEVOS = {
    hd: ['Holt amortiguado', 'Holt amortiguado', 'Igual que Holt, pero no cree que la subida dure para siempre: cada mes la frena un poco.', 'Ventas que vienen creciendo y no van a crecer igual siempre', 'holt'],
    hwm: ['Holt-Winters multiplicativo', 'Holt-Winters mult.', 'Las temporadas crecen con las ventas: si diciembre vende el doble, seguir\u00e1 vendiendo el doble aunque el negocio crezca.', 'Temporadas que se agrandan a medida que se vende m\u00e1s', 'hw'],
    sba: ['SBA (Croston corregido)', 'SBA', 'Croston suele pasarse un poco. Este le quita ese exceso.', 'Repuestos de vez en cuando, sin comprar de m\u00e1s', 'cro'],
    tsb: ['TSB (espaciadas que se apagan)', 'TSB', 'Cada mes calcula qu\u00e9 tan probable es vender. Si algo deja de moverse, lo nota y baja el pron\u00f3stico.', 'Art\u00edculos que se est\u00e1n dejando de vender', 'cro'],
    des: ['Descomposici\u00f3n por temporadas', 'Descomposici\u00f3n', 'Le quita a las ventas lo t\u00edpico de cada mes, predice lo que queda y vuelve a poner la temporada.', 'Temporadas firmes, aunque haya alg\u00fan mes raro', 'sn'],
    theta: ['Theta', 'Theta', 'Mezcla dos miradas: la tendencia de toda la historia y lo que pas\u00f3 hace poco. Sencillo y muy firme.', 'Poca historia, o cuando los dem\u00e1s se confunden', 'ses'],
    ari: ['ARIMA', 'ARIMA', 'Busca cu\u00e1nto depende cada mes de los anteriores y corrige con sus propios errores recientes.', 'Ventas donde un mes empuja al siguiente', 'holt'],
    sari: ['SARIMA (ARIMA con temporada)', 'SARIMA', 'Compara cada mes con el mismo del a\u00f1o pasado y le suma lo que vienen haciendo los meses recientes.', 'Temporadas claras y 3 a\u00f1os o m\u00e1s de historia', 'hw']
  };
  Object.keys(NUEVOS).forEach(function (k) { var n = NUEVOS[k], i = M.METODOS.map(function (q) { return q.id; }).indexOf(n[4]); M.METODOS.splice(i + 1, 0, { id: k, nombre: n[0], corto: n[1], explica: n[2], sirve: n[3] }); });
  // color: cada variante usa el de su pariente, con raya distinta (9 colores es lo que el ojo separa)
  var PAR = { hd: ['holt', '8 5'], hwm: ['hw', '8 5'], sba: ['cro', '8 5'], tsb: ['cro', '2 5'], des: ['sn', '8 5'], theta: ['ses', '8 5'], ari: ['reg', '8 5'], sari: ['reg', '2 5'] };
  M.col = function (id) { return 'var(--m-' + (PAR[id] ? PAR[id][0] : id) + ')'; };
  M.dash = function (id) { return PAR[id] ? PAR[id][1] : null; };
  M.bg = function (id) { var c = M.col(id); return !PAR[id] ? c : 'repeating-linear-gradient(' + (PAR[id][1][0] === '2' ? '45deg' : '135deg') + ',' + c + ' 0 3px,color-mix(in srgb,' + c + ' 35%,var(--surface)) 3px 6px)'; };

  M.FAMILIAS = [
    ['Ventas parejas', 'Sin subidas ni temporadas fuertes', ['mm', 'ses']],
    ['Que suben o bajan', 'Siguen hacia d\u00f3nde van las ventas', ['holt', 'hd', 'theta', 'ari']],
    ['Con temporadas', 'Entienden diciembre, el regreso a clases o la lluvia', ['hw', 'hwm', 'reg', 'des', 'sari', 'sn']],
    ['De vez en cuando', 'Para lo que pasa meses sin venderse', ['cro', 'sba', 'tsb']],
    ['Mezclan y aprenden', 'Se apoyan en los dem\u00e1s o en muchos art\u00edculos', ['comb', 'prop']]
  ];
  M.FUTUROS = [
    { id: 'prophet', ico: 'calendar', nombre: 'Prophet', explica: 'Suma tendencia, temporadas y festivos, y aguanta bien los huecos en los datos.', sirve: 'Historia diaria con festivos y fechas especiales', pide: '2 a\u00f1os de ventas por d\u00eda', por: 'Pide un programa aparte, en Python.' },
    { id: 'regx', ico: 'dollar', nombre: 'Regresi\u00f3n con precio y promociones', explica: 'Calcula cu\u00e1nto suben las ventas cuando baja el precio, hay promoci\u00f3n o cae un festivo.', sirve: 'Responder qu\u00e9 pasa si bajo el precio', pide: 'Precio, promociones y festivos en el Hist\u00f3rico', por: 'La historia todav\u00eda no trae promociones ni festivos.' },
    { id: 'arboles', ico: 'flow', nombre: '\u00c1rboles (LightGBM, XGBoost)', explica: 'Aprenden de todos los art\u00edculos a la vez. El modelo propio ya usa una versi\u00f3n peque\u00f1a.', sirve: 'Cientos o miles de art\u00edculos', pide: 'Muchos art\u00edculos y 3 a\u00f1os', por: 'Es el paso siguiente del modelo propio.' },
    { id: 'neuronal', ico: 'share', nombre: 'Redes neuronales (N-BEATS, LSTM)', explica: 'Encuentran patrones muy complejos, pero con poca historia memorizan en vez de aprender.', sirve: 'Miles de art\u00edculos con historia larga', pide: 'Miles de art\u00edculos y a\u00f1os de datos diarios', por: 'Con un piloto de 200 art\u00edculos no alcanza.' },
    { id: 'listo', ico: 'globe', nombre: 'Modelos ya entrenados (Chronos, TimesFM)', explica: 'Llegan aprendidos de millones de historias de otros. Predicen sin entrenarse con las tuyas.', sirve: 'Art\u00edculos nuevos, casi sin historia', pide: 'Casi nada de historia', por: 'Pide un servidor potente.' }
  ];
  M.PIDE = { mm: ['6 meses', 'Cu\u00e1ntos meses promedia'], ses: ['6 meses', 'Cu\u00e1nto pesa lo reciente'], holt: ['8 meses', 'Cu\u00e1nto pesa lo reciente y cu\u00e1nto cambia la pendiente'], hd: ['8 meses', 'Las de Holt, y qu\u00e9 tan r\u00e1pido se frena'], theta: ['1 a\u00f1o', 'Cu\u00e1nto pesa lo reciente'], ari: ['2 a\u00f1os', 'Cu\u00e1ntos meses hacia atr\u00e1s mira'], hw: ['2 a\u00f1os', 'Nivel, pendiente y temporada'], hwm: ['2 a\u00f1os, sin meses en cero', 'Nivel, pendiente y temporada'], reg: ['2 a\u00f1os', 'Ninguna'], des: ['2 a\u00f1os', 'Las de Holt amortiguado'], sari: ['3 a\u00f1os', 'Cu\u00e1ntos meses hacia atr\u00e1s mira'], sn: ['1 a\u00f1o', 'Ninguna'], cro: ['Meses en cero: 15 de cada 100 o m\u00e1s', 'Cu\u00e1nto pesa lo reciente'], sba: ['Meses en cero: 15 de cada 100 o m\u00e1s', 'Cu\u00e1nto pesa lo reciente'], tsb: ['Meses en cero: 15 de cada 100 o m\u00e1s', 'Cu\u00e1nto pesa lo reciente'], comb: ['Lo que pidan los que mezcla', 'Ninguna'], prop: ['3 a\u00f1os en varios art\u00edculos', 'Cu\u00e1ntas rondas aprende'], mez: ['3 a\u00f1os. Con menos, mira a los dem\u00e1s', 'Cu\u00e1les 3 mezclar'] };
})();
