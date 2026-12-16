/* Pronosticos (ADR-0235): el grafico de la simulacion a ciegas (cortina que se arrastra y revelado mes a mes), los dibujos
   de "Como piensa" cada metodo y el confeti. Solo dibuja: los numeros los calcula el servidor. Sin librerias. */
window.prn = (function () {
  'use strict';
  var MES = ['ene', 'feb', 'mar', 'abr', 'may', 'jun', 'jul', 'ago', 'sep', 'oct', 'nov', 'dic'];
  var MESL = ['Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio', 'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'];
  var OJO = '<svg viewBox="0 0 24 24" width="14" height="14" fill="none" stroke="currentColor" stroke-width="2" aria-hidden="true"><path d="M2 12s3-7 10-7 10 7 10 7-3 7-10 7-10-7-10-7z"/><circle cx="12" cy="12" r="3"/></svg>';
  function h(s) { return String(s).replace(/[&<>"]/g, function (c) { return { '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;' }[c]; }); }
  function quieto() { return document.hidden || matchMedia('(prefers-reduced-motion: reduce)').matches; }
  function num(n, d) { return (+n).toLocaleString('es-CO', { maximumFractionDigits: d || 0, useGrouping: true }); }
  function cant(v) { return num(v, Math.abs(v) < 10 && v % 1 ? 1 : 0); }
  function corto(v) { var a = Math.abs(v); return a >= 1e6 ? num(v / 1e6, 1) + ' M' : a >= 10000 ? num(v / 1000, 0) + ' mil' : num(v, a < 10 && v % 1 ? 1 : 0); }
  function media(a) { return a.length ? a.reduce(function (s, v) { return s + v; }, 0) / a.length : 0; }

  /* ---------------- Grafico de lineas ----------------
     o: {h, i0, i1, anio, mes, series: [{nombre, color, w, raya, op, tip, pts, fin}], velo, corte, max, fondo (desde que mes es futuro), banda: [[mes, menos, mas]], color} */
  function nice(max) {
    if (max <= 0) { return 1; }
    var raw = max / 4, p = Math.pow(10, Math.floor(Math.log10(raw))), f = raw / p;
    return (f <= 1 ? 1 : f <= 2 ? 2 : f <= 2.5 ? 2.5 : f <= 5 ? 5 : 10) * p;
  }
  function camino(pts, X, Y) { return pts.map(function (p, i) { return (i ? 'L' : 'M') + X(p[0]).toFixed(1) + ' ' + Y(p[1]).toFixed(1); }).join(''); }
  function grafico(host, o) {
    var W = Math.max(260, host.clientWidth || 600), H = o.h || 300, L = 52, R = 16, T = 14, B = 26, max = o.max || 0, mn = Infinity;
    o.series.forEach(function (s) { s.pts.forEach(function (p) { if (p[0] >= o.i0) { if (!o.max && p[1] > max) { max = p[1]; } if (p[1] < mn) { mn = p[1]; } } }); });
    (o.banda || []).forEach(function (p) { max = Math.max(max, p[2]); mn = Math.min(mn, p[1]); });
    var base = mn > max * 0.4 && isFinite(mn) ? mn * 0.92 : 0, st = nice((max - base) * 1.06), top = Math.max(base + st, Math.ceil(max * 1.02 / st) * st);
    base = Math.floor(base / st) * st;
    var X = function (i) { return L + (i - o.i0) / Math.max(1, o.i1 - o.i0) * (W - L - R); };
    var Y = function (v) { return T + (1 - (Math.max(base, Math.min(v, top * 1.02)) - base) / (top - base)) * (H - T - B); };
    var mes = function (i) { return ((o.mes - 1 + i) % 12 + 12) % 12; }, anio = function (i) { return o.anio + Math.floor((o.mes - 1 + i) / 12); };
    var g = '', v, i;
    for (v = base; v <= top + 1e-9; v += st) { g += '<line x1="' + L + '" x2="' + (W - R) + '" y1="' + Y(v) + '" y2="' + Y(v) + '" class="gl' + (v === base ? ' base' : '') + '"/><text x="' + (L - 8) + '" y="' + (Y(v) + 3.5) + '" class="ax" text-anchor="end">' + corto(v) + '</text>'; }
    var span = o.i1 - o.i0, cada = span <= 13 ? (W < 520 ? 2 : 1) : span <= 26 ? (W < 520 ? 6 : 3) : span <= 40 ? (W < 520 ? 12 : 6) : 12;
    for (i = Math.ceil(o.i0); i <= o.i1; i++) {
      if (mes(i) % cada !== 0) { continue; }
      g += '<text x="' + X(i) + '" y="' + (H - 8) + '" class="ax" text-anchor="middle">' + (cada === 12 ? anio(i) : MES[mes(i)] + ' ' + String(anio(i)).slice(2)) + '</text>';
    }
    var body = '';
    if (o.fondo != null) { body += '<rect x="' + X(o.fondo) + '" y="' + T + '" width="' + (W - R - X(o.fondo)) + '" height="' + (H - T - B) + '" class="fondo" rx="8"/>'; }
    if (o.banda) { body += '<path d="' + camino(o.banda.map(function (p) { return [p[0], p[2]]; }).concat(o.banda.slice().reverse().map(function (p) { return [p[0], p[1]]; })), X, Y) + 'Z" style="fill:' + (o.color || 'var(--m-mm)') + '" opacity=".16"/>'; }
    o.series.forEach(function (s) {
      body += '<path d="' + camino(s.pts.filter(function (p) { return p[0] >= o.i0; }), X, Y) + '" fill="none" style="stroke:' + s.color + '" stroke-width="' + (s.w || 2) + '" stroke-linejoin="round" stroke-linecap="round"' + (s.raya ? ' stroke-dasharray="' + s.raya + '"' : '') + ' opacity="' + (s.op == null ? 1 : s.op) + '"/>';
      if (s.fin && s.pts.length) { var u = s.pts[s.pts.length - 1]; body += '<circle cx="' + X(u[0]) + '" cy="' + Y(u[1]) + '" r="4.5" style="fill:' + s.color + ';stroke:var(--surface)" stroke-width="2"/>'; }
    });
    var velo = '', x0 = o.velo == null ? W : X(o.velo), pat = host._pat || (host._pat = 'pr-rayas-' + Math.random().toString(36).slice(2, 8));
    if (W - R - x0 > 1) { var caja = 'x="' + x0 + '" y="' + T + '" width="' + (W - R - x0) + '" height="' + (H - T - B) + '"'; velo = '<rect ' + caja + ' class="velo"/><rect ' + caja + ' fill="url(#' + pat + ')"/>'; }
    var corte = o.corte != null ? '<line x1="' + X(o.corte) + '" x2="' + X(o.corte) + '" y1="' + (T - 4) + '" y2="' + (H - B) + '" class="corte"/>' : '';
    var svg = '<svg width="' + W + '" height="' + H + '" viewBox="0 0 ' + W + ' ' + H + '" role="img" aria-label="' + h(o.titulo || '') + '"><defs><pattern id="' + pat + '" width="9" height="9" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><line x1="0" y1="0" x2="0" y2="9" class="raya"/></pattern></defs>' + g + velo + body + corte + '<g class="cross"></g></svg>';
    var box = host.querySelector('.gr-in');
    if (!box) {
      host.classList.add('gr-host'); host.innerHTML = '<div class="gr-in"></div><div class="gr-tip"></div>'; box = host.querySelector('.gr-in');
      host.addEventListener('pointermove', function (e) { host._mx = e.clientX - host.getBoundingClientRect().left; globo(host); });
      host.addEventListener('pointerleave', function () { host._mx = null; globo(host); });
    }
    box.innerHTML = svg;
    host._g = { o: o, X: X, Y: Y, L: L, R: R, T: T, B: B, W: W, H: H, mes: mes, anio: anio };
    if (host._mx != null) { globo(host); }
    return host._g;
  }
  function globo(host) {
    var g = host._g, tip = host.querySelector('.gr-tip'), c = host.querySelector('.cross');
    if (!g || !tip || !c) { return; }
    var o = g.o, i = host._mx == null ? -1 : Math.round(o.i0 + (host._mx - g.L) / (g.W - g.L - g.R) * (o.i1 - o.i0)), filas = '', puntos = '', x = g.X(i);
    if (host._mx != null && i >= o.i0 && i <= o.i1 && host._mx >= g.L - 6) {
      o.series.forEach(function (s) {
        var p = s.tip === false ? null : s.pts.filter(function (q) { return q[0] === i; })[0];
        if (!p) { return; }
        filas += '<div class="r"><i style="background:' + s.color + '"></i><span>' + h(s.nombre) + '</span><b>' + cant(p[1]) + '</b></div>';
        if ((s.op == null ? 1 : s.op) > 0.4) { puntos += '<circle cx="' + x + '" cy="' + g.Y(p[1]) + '" r="4.5" style="fill:' + s.color + ';stroke:var(--surface)" stroke-width="2"/>'; }
      });
    }
    if (!filas) { tip.style.display = 'none'; c.innerHTML = ''; return; }
    c.innerHTML = '<line x1="' + x + '" x2="' + x + '" y1="' + g.T + '" y2="' + (g.H - g.B) + '" class="hair"/>' + puntos;
    tip.innerHTML = '<div class="h">' + MESL[g.mes(i)] + ' ' + g.anio(i) + '</div>' + filas + (o.velo != null && i > o.velo ? '<div class="oc">Venta real oculta</div>' : '');
    tip.style.display = 'block';
    var tw = tip.offsetWidth; tip.style.left = Math.max(0, x + 14 + tw > g.W ? x - tw - 14 : x + 14) + 'px'; tip.style.top = g.T + 'px';
  }

  /* Un grafico suelto, que se vuelve a dibujar si cambia el ancho. */
  function linea(host, o) {
    if (!host || !o) { return; }
    host._o = o;
    if (!host._ro) { host._ro = new ResizeObserver(function () { if (host._w !== host.clientWidth) { host._w = host.clientWidth; grafico(host, host._o); } }); host._ro.observe(host); }
    host._w = host.clientWidth;
    grafico(host, o);
  }

  /* ---------------- Simulacion a ciegas ----------------
     o: {llave, y, corte, ini, anio, mes, min, max, alto, series: [{nombre, color, raya, w, op, tip, p}]} */
  function ciegas(host, ref, o) {
    var c = host._c;
    if (!c) {
      host.innerHTML = '<div class="ci-ch"></div><div class="ci-mango" role="slider" tabindex="0" aria-label="Meses escondidos" title="Arrastra para esconder m\u00e1s o menos meses"><span>' + OJO + '</span></div><div class="ci-cart"></div>';
      c = host._c = { rev: 0, zoom: 0, ch: host.querySelector('.ci-ch'), mango: host.querySelector('.ci-mango'), cart: host.querySelector('.ci-cart') };
      mango(host);
      c.ro = new ResizeObserver(function () { if (c.ancho !== host.clientWidth) { c.ancho = host.clientWidth; dibuja(host); } });
      c.ro.observe(host);
    }
    c.ref = ref;
    if (!c.o || c.o.llave !== o.llave) { para(host); c.rev = 0; c.zoom = 0; }
    c.o = o;
    dibuja(host);
  }
  function dibuja(host) {
    var c = host._c, o = c.o; if (!o) { return; }
    var N = o.y.length, cut = o.corte, n = N - cut, rev = c.rev, ent = Math.floor(rev), real = [], i, u = [cut - 1, o.y[cut - 1]], i0 = o.ini + (Math.max(o.ini, cut - 12) - o.ini) * c.zoom;
    for (i = o.ini; i < cut + ent; i++) { real.push([i, o.y[i]]); }
    if (rev > ent && ent < n) { var a = o.y[cut + ent - 1], fr = rev - ent; real.push([cut - 1 + ent + fr, a + (o.y[cut + ent] - a) * fr]); }
    var mx = Math.max.apply(null, o.y.slice(o.ini)), tope = mx * 1.5;
    var ser = o.series.map(function (s) { mx = Math.max(mx, Math.min(tope, Math.max.apply(null, s.p))); return { nombre: s.nombre, color: s.color, raya: s.raya, w: s.w, op: s.op, tip: s.tip, pts: [u].concat(s.p.map(function (v, j) { return [cut + j, v]; })) }; });
    ser.push({ nombre: 'Real', color: 'var(--ink)', w: 2.5, pts: real, fin: rev > 0 });
    var alto = window.innerWidth > 1280 ? 470 : 350, g = grafico(c.ch, { h: alto, i0: i0, i1: N - 1, anio: o.anio, mes: o.mes, series: ser, velo: rev < n ? cut - 1 + rev : null, corte: cut - 1, max: mx, titulo: o.titulo });
    c.g = g;
    var m = c.mango; m.style.left = g.X(cut - 1) + 'px'; m.style.top = (g.T - 4) + 'px'; m.style.height = (g.H - g.B - g.T + 4) + 'px'; m.style.display = rev > 0 || o.max <= o.min ? 'none' : '';
    m.setAttribute('aria-valuemin', o.min); m.setAttribute('aria-valuemax', o.max); m.setAttribute('aria-valuenow', n);
    var vx = g.X(cut - 1 + rev), vw = g.W - g.R - vx;
    c.cart.style.display = rev < n - 0.4 && vw > 96 ? '' : 'none'; c.cart.style.left = (vx + vw / 2) + 'px'; c.cart.style.top = (g.T + (g.H - g.T - g.B) * 0.62) + 'px';
    c.cart.innerHTML = '<b>' + (n === 12 ? 'A\u00f1o oculto' : n + ' meses ocultos') + '</b>Sin revelar';
  }
  /* La cortina: avisa al servidor cuantos meses quedan escondidos. Uno a la vez, y siempre el ultimo. */
  function mango(host) {
    var c = host._c, m = c.mango;
    function avisa(oc, fin) {
      if (c.yendo) { c.sigue = [oc, fin]; return; }
      c.yendo = true;
      c.ref.invokeMethodAsync('Esconder', oc, fin).catch(function () { }).then(function () { c.yendo = false; var s = c.sigue; c.sigue = null; if (s) { avisa(s[0], s[1]); } });
    }
    m.addEventListener('pointerdown', function (e) {
      e.preventDefault(); m.setPointerCapture(e.pointerId); m.classList.add('arr');
      var ult = c.o.y.length - c.o.corte;
      function mueve(ev) {
        var g = c.g, o = c.o, i = Math.round(g.o.i0 + (ev.clientX - host.getBoundingClientRect().left - g.L) / (g.W - g.L - g.R) * (g.o.i1 - g.o.i0)) + 1, oc = Math.max(o.min, Math.min(o.max, o.y.length - i));
        if (oc !== ult) { ult = oc; m.style.left = g.X(o.y.length - oc - 1) + 'px'; avisa(oc, false); }
      }
      function suelta() { m.classList.remove('arr'); m.removeEventListener('pointermove', mueve); m.removeEventListener('pointerup', suelta); m.removeEventListener('pointercancel', suelta); avisa(ult, true); }
      m.addEventListener('pointermove', mueve); m.addEventListener('pointerup', suelta); m.addEventListener('pointercancel', suelta);
    });
    m.addEventListener('keydown', function (e) {
      var d = e.key === 'ArrowLeft' ? 1 : e.key === 'ArrowRight' ? -1 : 0, o = c.o; if (!d) { return; }
      e.preventDefault(); var oc = Math.max(o.min, Math.min(o.max, o.y.length - o.corte + d)); if (oc !== o.y.length - o.corte) { avisa(oc, true); }
    });
  }
  function dice(c, n) { if (c.ref) { c.ref.invokeMethodAsync('Revelado', n).catch(function () { }); } }
  function revela(host) {
    var c = host._c; if (!c || !c.o) { return; }
    var n = c.o.y.length - c.o.corte;
    if (quieto()) { c.rev = n; c.zoom = 1; dibuja(host); dice(c, n); return; }
    var t0 = performance.now(), r0 = c.rev, ult = Math.floor(r0), ZT = c.zoom < 1 ? 900 : 0;
    function paso(now) {
      if (!host.isConnected || !c.raf) { return; }
      if (ZT) { var z = Math.max(0, Math.min(1, (now - t0) / ZT)); c.zoom = z * z * (3 - 2 * z); }
      c.rev = Math.min(n, r0 + Math.max(0, now - t0 - ZT) / 560);
      dibuja(host);
      if (Math.floor(c.rev) !== ult) { ult = Math.floor(c.rev); dice(c, ult); }
      c.raf = c.rev >= n ? null : requestAnimationFrame(paso);
    }
    cancelAnimationFrame(c.raf); c.raf = requestAnimationFrame(paso);
  }
  function para(host) { var c = host && host._c; if (c && c.raf) { cancelAnimationFrame(c.raf); c.raf = null; } }
  function esconde(host) { para(host); var c = host._c; if (c) { c.rev = 0; c.zoom = 0; dibuja(host); } }
  function fuera(host) { para(host); var c = host && host._c; if (c) { if (c.ro) { c.ro.disconnect(); } c.ref = null; } }

  /* ---------------- El articulo recien calculado ---------------- */
  function muestra(host, o) {
    if (!host || !o) { return; }
    var N = o.y.length, cut = N - o.oculto, u = [cut - 1, o.y[cut - 1]], mx = Math.max.apply(null, o.y) * 1.15;
    host._m = o;
    grafico(host, { h: 210, i0: 0, i1: N - 1, anio: o.anio, mes: o.mes, velo: cut - 1, max: mx, titulo: o.titulo,
      series: [{ nombre: 'Historia', color: 'var(--ink)', w: 2, pts: o.y.slice(0, cut).map(function (v, i) { return [i, v]; }) }].concat(o.series.map(function (s) { return { nombre: s.nombre, color: s.color, raya: s.raya, w: 2, pts: [u].concat(s.p.map(function (v, j) { return [cut + j, v]; })) }; })) });
  }

  /* ---------------- Como piensa cada metodo ---------------- */
  var colores = {}, ESP = ['cro', 'sba', 'tsb'], BASE7 = ['mm', 'ses', 'holt', 'hw', 'cro', 'sn', 'reg'], N = 24, FUT = 6;
  var RARO = [0, 8, 0, 0, 11, 0, 7, 0, 0, 0, 9, 0, 0, 12, 0, 0, 8, 0, 0, 0, 10, 0, 9, 0];
  function col(id) { return 'var(--m-' + (colores[id] || id) + ')'; }
  var bw = 440 / 30;
  function X(i) { return i * bw + bw / 2; }
  function esc(y) { var mx = Math.max.apply(null, y) * 1.12 || 1; return function (v) { return 152 - v / mx * 138; }; }
  function bar(i, v, Y, op, c) { return '<rect x="' + (X(i) - 4.5) + '" y="' + Y(v) + '" width="9" height="' + Math.max(0, 152 - Y(v)) + '" rx="2" fill="' + (c || 'var(--ink-3)') + '" opacity="' + op + '"/>'; }
  function lin(pts, c, w, ex) { return pts.length < 2 ? '' : '<path d="' + pts.map(function (p, i) { return (i ? 'L' : 'M') + p[0].toFixed(1) + ' ' + p[1].toFixed(1); }).join('') + '" fill="none" style="stroke:' + c + '" stroke-width="' + (w || 3) + '" stroke-linecap="round" stroke-linejoin="round" ' + (ex || '') + '/>'; }
  function pto(x, y, c, r) { return '<circle cx="' + x + '" cy="' + y + '" r="' + (r || 5) + '" style="fill:' + c + ';stroke:var(--surface)" stroke-width="2"/>'; }
  function piso() { return '<line x1="0" x2="440" y1="152.5" y2="152.5" stroke="var(--line-2)"/><rect x="' + N * bw + '" y="4" width="' + FUT * bw + '" height="149" class="fondo" rx="8"/><text x="' + (N + FUT / 2) * bw + '" y="167" class="ax" text-anchor="middle">lo que viene</text>'; }
  function futuro(f, t, Y, c) { var u = [], k = Math.min(FUT, (t - 0.8) / 0.15 * FUT); for (var i = 0; i < k; i++) { u.push([X(N + i), Y(f(i))]); } return t > 0.8 ? lin(u, c, 4) + (u.length ? pto(u[u.length - 1][0], u[u.length - 1][1], c) : '') : ''; }
  var DIB = {
    mm: function (y, t, c) {
      var Y = esc(y), s = piso(), w = 4, p = Math.min(N - 1, w - 1 + t / 0.78 * (N - w)), k = Math.floor(p), i, tr = [];
      y.forEach(function (v, j) { s += bar(j, v, Y, j > p - w && j <= p ? 0.9 : 0.25); });
      for (i = w - 1; i <= k; i++) { tr.push([X(i), Y(media(y.slice(i - w + 1, i + 1)))]); }
      s += lin(tr, c, 3) + '<rect x="' + (X(p) - bw * (w - 0.5)) + '" y="6" width="' + bw * w + '" height="148" rx="7" fill="none" style="stroke:' + c + '" stroke-width="2"/>';
      if (tr.length) { s += pto(tr[tr.length - 1][0], tr[tr.length - 1][1], c); }
      var f = media(y.slice(-w)); return s + futuro(function () { return f; }, t, Y, c);
    },
    ses: function (y, t, c) {
      var Y = esc(y), s = piso(), p = Math.min(N - 1, t / 0.78 * N), k = Math.floor(p), l = y[0], tr = [];
      for (var i = 0; i <= k; i++) { l += 0.35 * (y[i] - l); tr.push([X(i), Y(l)]); }
      y.forEach(function (v, j) { s += bar(j, v, Y, j <= k ? 0.1 + 0.85 * Math.pow(0.72, k - j) : 0.08); });
      s += lin(tr, c, 3) + pto(tr[k][0], tr[k][1], c); var f = l; return s + futuro(function () { return f; }, t, Y, c);
    },
    holt: function (y, t, c) {
      var Y = esc(y), s = piso(), p = Math.min(N - 1, 1 + t / 0.78 * (N - 1)), k = Math.floor(p), l = y[0], d = 0, tr = [];
      for (var i = 0; i <= k; i++) { var l2 = l + d + 0.4 * (y[i] - l - d); d += 0.2 * (l2 - l - d); l = l2; tr.push([X(i), Y(l)]); }
      y.forEach(function (v, j) { s += bar(j, v, Y, j <= k ? 0.4 : 0.15); });
      var dx = bw * 4.5, dy = Y(l + d * 4.5) - Y(l);
      s += lin(tr, c, 3) + lin([[X(k), Y(l)], [X(k) + dx, Y(l) + dy]], c, 2.5, 'stroke-dasharray="1 6"') + pto(X(k) + dx, Y(l) + dy, c, 3.5) + pto(X(k), Y(l), c);
      var fl = l, fd = d; return s + futuro(function (j) { return Math.max(0, fl + fd * (j + 1)); }, t, Y, c);
    },
    hw: function (y, t, c) {
      var s = '', cap = [['Nivel', 28, function () { return 0; }], ['Pendiente', 74, function (u) { return -u * 22 + 11; }], ['Temporada', 120, function (u) { return Math.sin(u * 4 * Math.PI) * 13; }]];
      if (t < 0.62) {
        cap.forEach(function (q, k) { var a = Math.max(0, Math.min(1, (t - k * 0.17) / 0.22)), pts = []; for (var u = 0; u <= a + 1e-6; u += 0.02) { pts.push([96 + u * 330, q[1] + q[2](u)]); } s += '<rect x="86" y="' + (q[1] - 19) + '" width="350" height="38" rx="9" class="fondo"/><text x="76" y="' + (q[1] + 4) + '" class="ax fuerte" text-anchor="end">' + q[0] + '</text>' + lin(pts, c, 3); if (pts.length && a < 1) { s += pto(pts[pts.length - 1][0], pts[pts.length - 1][1], c); } });
        return s;
      }
      var Y = esc(y), j = Math.min(1, (t - 0.62) / 0.16); s = piso(); y.forEach(function (v, i) { s += bar(i, v * j, Y, 0.35); });
      return s + futuro(function (i) { return y[12 + i] + (media(y.slice(12)) - media(y.slice(0, 12))); }, t, Y, c);
    },
    cro: function (y, t, c) {
      var Y = esc(y), s = piso(), p = t / 0.78 * N, ult = null, g = [], q = [];
      y.forEach(function (v, j) {
        if (v > 0) { s += bar(j, v, Y, j <= p ? 0.9 : 0.15, j <= p ? c : null); if (j <= p) { if (ult != null) { var mx = (X(ult) + X(j)) / 2; s += '<path d="M' + X(ult) + ' 158Q' + mx + ' ' + (158 - 12 - (j - ult) * 3) + ' ' + X(j) + ' 158" fill="none" style="stroke:' + c + '" stroke-width="1.6" opacity=".55"/>'; g.push(j - ult); } q.push(v); ult = j; } }
        else { s += '<circle cx="' + X(j) + '" cy="149" r="2" fill="var(--ink-3)" opacity=".6"/>'; }
      });
      if (g.length) { s += '<text x="8" y="16" class="ax fuerte">Cada ' + num(media(g), 1) + ' meses, unas ' + num(media(q), 0) + '</text>'; }
      var paso = Math.max(1, Math.round(media(g) || 2)); if (t > 0.8) { for (var i = 0; i < FUT * Math.min(1, (t - 0.8) / 0.15); i += paso) { s += bar(N + i, media(q), Y, 1, c); } } return s;
    },
    sn: function (y, t, c) {
      var Y = esc(y), s = '<line x1="0" x2="440" y1="152.5" y2="152.5" stroke="var(--line-2)"/><rect x="220" y="4" width="220" height="149" class="fondo" rx="8"/>', w = 440 / 24, o = y.slice(-12);
      o.forEach(function (v, j) { s += '<rect x="' + (j * w + 4) + '" y="' + Y(v) + '" width="10" height="' + (152 - Y(v)) + '" rx="2" fill="var(--ink-3)" opacity=".45"/>'; });
      o.forEach(function (v, j) { var a = Math.max(0, Math.min(1, (t - 0.06 - j * 0.055) / 0.16)), e = a < 0.5 ? 2 * a * a : 1 - Math.pow(-2 * a + 2, 2) / 2; if (a > 0) { s += '<rect x="' + (j * w + 4 + e * 220) + '" y="' + (Y(v) - Math.sin(e * Math.PI) * 26) + '" width="10" height="' + (152 - Y(v)) + '" rx="2" style="fill:' + c + '"/>'; } });
      return s + '<text x="110" y="167" class="ax" text-anchor="middle">el a\u00f1o pasado</text><text x="330" y="167" class="ax" text-anchor="middle">el que viene</text>';
    },
    reg: function (y, t, c) {
      var Y = esc(y), s = piso(), n = N, sx = 0, sy = 0, sxx = 0, sxy = 0; y.forEach(function (v, i) { sx += i; sy += v; sxx += i * i; sxy += i * v; });
      var b = (n * sxy - sx * sy) / (n * sxx - sx * sx), a = (sy - b * sx) / n, u = Math.min(1, t / 0.45), os = Math.cos(u * 14) * Math.exp(-u * 4) * Math.max.apply(null, y) * 0.5;
      y.forEach(function (v, j) { s += bar(j, v, Y, 0.35); if (t > 0.45 && t < 0.8) { s += '<line x1="' + X(j) + '" x2="' + X(j) + '" y1="' + Y(v) + '" y2="' + Y(a + b * j) + '" style="stroke:' + c + '" opacity="' + Math.min(0.7, (t - 0.45) * 6) + '" stroke-width="1.5"/>'; } });
      s += lin([[X(0), Y(a - os)], [X(N - 1), Y(a + b * (N - 1) + os)]], c, 3);
      return s + futuro(function (i) { var k = 12 + i; return Math.max(0, a + b * (N + i) + (y[k] - a - b * k)); }, t, Y, c);
    },
    comb: function (y, t, c) {
      var Y = esc(y), s = piso(); y.forEach(function (v, j) { s += bar(j, v, Y, 0.2); });
      var f = media(y.slice(-6)), k = Math.min(1, t / 0.45), z = Math.max(0, Math.min(1, (t - 0.48) / 0.28)); z = z * z * (3 - 2 * z);
      BASE7.forEach(function (bk, i) { var ds = (i - 3) * f * 0.13 * (1 - z), pts = []; for (var u = 0; u <= k * 29 + 0.01; u++) { var am = u < 18 ? u / 18 : 1; pts.push([X(u), Y(Math.max(0, f + ds * am + Math.sin(u / 2.2 + i) * f * 0.07 * (1 - z)))]); } s += lin(pts, col(bk), 2, 'opacity="' + (0.75 - z * 0.6) + '"'); });
      return z > 0.5 ? s + lin([[X(0), Y(f)], [X(29), Y(f)]], c, 4, 'opacity="' + (z - 0.5) * 2 + '"') : s;
    }
  };
  function tope(v) { return Math.max(0, Math.min(1, v)); }
  function suave(v) { v = tope(v); return v * v * (3 - 2 * v); }
  function txt(s) { return '<text x="8" y="14" class="ax fuerte">' + s + '</text>'; }
  function recta(y) { var n = y.length, sx = 0, sy = 0, sxx = 0, sxy = 0; y.forEach(function (v, i) { sx += i; sy += v; sxx += i * i; sxy += i * v; }); var b = (n * sxy - sx * sy) / (n * sxx - sx * sx); return [(sy - b * sx) / n, b]; }
  function estacion(y) { var m = media(y), o = []; for (var k = 0; k < 12; k++) { o.push(((y[k] || 0) + (y[k + 12] || 0)) / 2 - m); } return o; }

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
    var f = media(q) / (media(g) || 2), e = suave((t - 0.4) / 0.25), z = f * (1 - 0.18 * e), k = tope(t / 0.35) * 29;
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
    var Y = esc(y), s = piso(), p = Math.min(N - 1, 3 + t / 0.78 * (N - 3)), k = Math.floor(p), m = media(y), tr = [], i;
    y.forEach(function (v, j) { s += bar(j, v, Y, j >= k - 3 && j < k ? 0.85 : 0.22); });
    for (i = 3; i <= k; i++) { tr.push([X(i), Y(m + 0.5 * (y[i - 1] - m) + 0.2 * (y[i - 2] - m))]); }
    [3, 2, 1].forEach(function (a) { s += '<path d="M' + X(k - a) + ' 156Q' + (X(k) - a * bw / 2) + ' ' + (156 + 5 + a * 4) + ' ' + X(k) + ' 156" fill="none" style="stroke:' + c + '" stroke-width="' + (4.2 - a) + '"/>'; });
    var u = y[N - 1] - m; return s + lin(tr, c, 3) + pto(X(k), tr[tr.length - 1][1], c) + txt('Cada mes depende de los anteriores') + futuro(function (j) { return Math.max(0, m + u * Math.pow(0.65, j + 1)); }, t, Y, c);
  };
  DIB.sari = function (y, t, c) {
    var Y = esc(y), s = piso(), k = Math.min(N - 1, 12 + Math.floor(t / 0.75 * 12)), a = X(k - 12), b = X(k), f = media(y.slice(-6)) - media(y.slice(-18, -12));
    y.forEach(function (v, j) { s += bar(j, v, Y, j === k || j === k - 12 ? 1 : 0.22, j === k || j === k - 12 ? c : null); });
    if (t < 0.8) { s += '<path d="M' + a + ' ' + (Y(y[k - 12]) - 5) + 'Q' + (a + b) / 2 + ' ' + Math.max(8, Math.min(Y(y[k]), Y(y[k - 12])) - 46) + ' ' + b + ' ' + (Y(y[k]) - 5) + '" fill="none" style="stroke:' + c + '" stroke-width="2" stroke-dasharray="3 5"/>'; }
    return s + txt(t < 0.8 ? 'Cada mes contra el mismo del a\u00f1o pasado' : 'El a\u00f1o pasado, m\u00e1s lo que cambi\u00f3') + futuro(function (i) { return Math.max(0, y[12 + i] + f * 0.7); }, t, Y, c);
  };

  DIB.mez = function (y, t, c) { // todos opinan, quedan tres, y se promedian
    var Y = esc(y), s = piso(), u = y[N - 1], m = media(y.slice(-8)), k = tope(t / 0.3) * 5.5, e = suave((t - 0.34) / 0.14), z = suave((t - 0.58) / 0.22), fin = [0.5, 0.75, 0.95, 1.08, 1.22, 1.5, 1.75], col = { 2: 'var(--m-hw)', 3: 'var(--m-ses)', 4: 'var(--m-reg)' }, med = (fin[2] + fin[3] + fin[4]) / 3;
    y.forEach(function (v, j) { s += bar(j, v, Y, 0.3); });
    fin.forEach(function (q, i) { var b = [2, 3, 4].indexOf(i) >= 0, r = b ? q + (med - q) * z : q, pts = []; for (var a = 0; a <= k; a += 0.5) { pts.push([X(N - 1 + a), Y(Math.max(0, u + (m * r - u) * a / 5.5))]); } s += lin(pts, b && e > 0.5 ? (z > 0.97 ? c : col[i]) : 'var(--ink-3)', b ? 2 + e + (z > 0.97 ? 1 : 0) : 1.6, 'opacity="' + (b ? 0.9 : 0.7 * (1 - e * 0.8)) + '"'); });
    return s + txt(t < 0.34 ? '1. Cada m\u00e9todo da su respuesta' : t < 0.58 ? '2. Quedan los que menos han fallado' : '3. Se promedian');
  };

  /* o: {metodos: [{id, nombre, explica, color, fondo}], y, ver} */
  function piensa(host, o) {
    if (!host) { return; }
    var e = host._e;
    if (!e) {
      host.innerHTML = '<div class="cs-h"><h4 class="ex-t"></h4></div><div class="ex-svg"></div><p class="ex-d"></p><div class="ex-p"></div>';
      e = host._e = { t0: performance.now(), fijo: false };
      host.querySelector('.ex-p').addEventListener('click', function (ev) { var b = ev.target.closest('button'); if (b) { ver(host, b.dataset.k); } });
      var ult = 0, bucle = function (now) { if (!host.isConnected) { return; } if (now - ult > 40) { ult = now; cuadro(host, now); } requestAnimationFrame(bucle); };
      if (quieto()) { e.quieto = true; } else { requestAnimationFrame(bucle); }
    }
    e.o = o;
    o.metodos.forEach(function (m) { colores[m.id] = m.color; });
    if (!e.id || !o.metodos.some(function (m) { return m.id === e.id; })) { e.id = o.metodos[0].id; e.puesto = null; }
    cuadro(host, performance.now());
  }
  function cuadro(host, now) {
    var e = host._e, l = e.o.metodos, CICLO = 6200, i, m;
    if (!e.quieto && now - e.t0 > CICLO) { e.t0 = now; if (!e.fijo) { i = l.findIndex(function (x) { return x.id === e.id; }); e.id = l[(i + 1) % l.length].id; } }
    m = l.filter(function (x) { return x.id === e.id; })[0];
    if (e.puesto !== e.id) {
      e.puesto = e.id;
      host.querySelector('.ex-t').innerHTML = '<i style="background:' + m.fondo + '"></i>C\u00f3mo piensa: ' + h(m.nombre);
      host.querySelector('.ex-d').textContent = m.explica;
      host.querySelector('.ex-p').innerHTML = l.map(function (x) { return '<button type="button" class="' + (x.id === e.id ? 'on' : '') + '" data-k="' + x.id + '" title="' + h(x.nombre) + '" aria-label="' + h(x.nombre) + '" style="background:' + x.fondo + '"></button>'; }).join('');
      var sala = host.closest('.sala'); if (sala) { sala.querySelectorAll('.lane').forEach(function (n) { n.toggleAttribute('data-viendo', n.dataset.k === e.id); }); }
    }
    if (!DIB[e.id]) { host.querySelector('.ex-svg').innerHTML = ''; return; }
    var y = ESP.indexOf(e.id) >= 0 || !e.o.y || e.o.y.length < N || !e.o.y.some(function (v) { return v > 0; }) ? RARO : e.o.y;
    host.querySelector('.ex-svg').innerHTML = '<svg viewBox="0 0 440 170" aria-hidden="true">' + DIB[e.id](y, e.quieto ? 0.98 : Math.max(0, Math.min(1, (now - e.t0) / CICLO)), col(e.id)) + '</svg>';
  }
  function ver(host, id) { var e = host && host._e; if (e) { e.id = id; e.fijo = true; e.t0 = performance.now(); cuadro(host, e.t0); } }

  function confeti(sala) {
    if (!sala || quieto()) { return; }
    var c = document.createElement('div'), k = ['mm', 'ses', 'holt', 'hw', 'cro', 'sn', 'reg', 'comb']; c.className = 'confeti';
    for (var i = 0; i < 46; i++) { c.innerHTML += '<i style="left:' + Math.random() * 100 + '%;background:var(--m-' + k[i % k.length] + ');animation-delay:' + Math.random() * 0.5 + 's;--dx:' + (Math.random() * 120 - 60) + 'px;--rot:' + Math.random() * 720 + 'deg"></i>'; }
    sala.appendChild(c); setTimeout(function () { c.remove(); }, 2700);
  }

  /* ---------------- Informe de compra (ADR-0248) ----------------
     El marco esta aislado (sin el origen de ECOREX): solo puede mandar mensajes, y solo se oyen los de ese marco. */
  function informe(marco, flujo, red) {
    if (!marco) { return; }
    if (marco._oye) { removeEventListener('message', marco._oye); marco._oye = null; }
    if (!flujo) { return; }
    marco._oye = function (e) { if (e.source === marco.contentWindow && e.data && e.data.informe === 1) { red.invokeMethodAsync('Avisa', JSON.stringify(e.data)); } };
    addEventListener('message', marco._oye);
    return flujo.arrayBuffer().then(function (b) { marco.srcdoc = new TextDecoder().decode(b); });
  }
  function baja(nombre, tipo, flujo) {
    return flujo.arrayBuffer().then(function (b) {
      var u = URL.createObjectURL(new Blob([b], { type: tipo })), a = document.createElement('a');
      a.href = u; a.download = nombre; a.click(); setTimeout(function () { URL.revokeObjectURL(u); }, 10000);
    });
  }

  return { informe: informe, baja: baja, ciegas: ciegas, revela: revela, para: para, esconde: esconde, fuera: fuera, muestra: muestra, linea: linea, piensa: piensa, ver: ver, confeti: confeti };
})();
