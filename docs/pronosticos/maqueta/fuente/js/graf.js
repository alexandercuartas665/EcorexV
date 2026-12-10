/* =====================================================================
   MAQUETA Pronosticos - GRAFICOS (SVG propio, sin librerias) e
   ILUSTRACIONES animadas de cada tipo de modelo.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h;

  function nice(max) {
    if (max <= 0) { return 1; }
    var raw = max / 4, p = Math.pow(10, Math.floor(Math.log10(raw))), f = raw / p;
    return (f <= 1 ? 1 : f <= 2 ? 2 : f <= 2.5 ? 2.5 : f <= 5 ? 5 : 10) * p;
  }
  function corto(v) { var a = Math.abs(v); return a >= 1e6 ? M.num(v / 1e6, 1) + ' M' : a >= 10000 ? M.num(v / 1000, 0) + ' mil' : a >= 1000 ? M.num(v, 0) : M.num(v, a < 10 && v % 1 ? 1 : 0); }
  M.corto = corto;
  function camino(pts, X, Y) { return pts.map(function (p, i) { return (i ? 'L' : 'M') + X(p[0]).toFixed(1) + ' ' + Y(p[1]).toFixed(1); }).join(''); }

  /* Grafico de lineas. o: {h, i0, i1, series:[{id,name,color,w,dash,op,pts,tipIf}], veil, band, fmt, max, marca} */
  M.chart = function (host, o) {
    if (!host) { return null; }
    var W = Math.max(280, host.clientWidth || 600), H = o.h || 300, L = 52, R = o.r == null ? 16 : o.r, T = 14, B = 26;
    var max = o.max || 0;
    if (!max) {
      o.series.forEach(function (s) { s.pts.forEach(function (p) { if (p[0] >= o.i0 && p[1] > max) { max = p[1]; } }); });
      if (o.band) { o.band.forEach(function (p) { if (p[2] > max) { max = p[2]; } }); }
    }
    var mn = Infinity; if (o.autoMin) { o.series.forEach(function (s) { s.pts.forEach(function (p) { if (p[0] >= o.i0 && p[1] < mn) { mn = p[1]; } }); }); }
    var base = o.autoMin && mn > max * 0.4 ? mn * 0.92 : 0, st = nice((max - base) * 1.06), top = Math.ceil(max * 1.02 / st) * st; base = Math.floor(base / st) * st;
    var X = function (i) { return L + (i - o.i0) / Math.max(1, o.i1 - o.i0) * (W - L - R); };
    var Y = function (v) { return T + (1 - (Math.max(base, Math.min(v, top * 1.02)) - base) / (top - base)) * (H - T - B); };
    var g = '', v;
    for (v = base; v <= top + 1e-9; v += st) {
      g += '<line x1="' + L + '" x2="' + (W - R) + '" y1="' + Y(v) + '" y2="' + Y(v) + '" class="gl' + (v === base ? ' base' : '') + '"/><text x="' + (L - 8) + '" y="' + (Y(v) + 3.5) + '" class="ax" text-anchor="end">' + corto(v) + '</text>';
    }
    var span = o.i1 - o.i0, cada = span <= 13 ? (W < 520 ? 2 : 1) : span <= 26 ? 3 : span <= 40 ? 6 : 12;
    for (var i = Math.ceil(o.i0); i <= o.i1; i++) {
      if (M.mesK(i) % cada !== 0) { continue; }
      g += '<text x="' + X(i) + '" y="' + (H - 8) + '" class="ax" text-anchor="middle">' + (cada === 12 ? M.mesA(i) : M.mes(i)) + '</text>';
      if (cada === 12) { g += '<line x1="' + X(i) + '" x2="' + X(i) + '" y1="' + (H - B) + '" y2="' + (H - B + 4) + '" class="gl"/>'; }
    }
    var body = '';
    if (o.fondo) { body += '<rect x="' + X(o.fondo[0]) + '" y="' + T + '" width="' + Math.max(0, X(o.fondo[1]) - X(o.fondo[0])) + '" height="' + (H - T - B) + '" class="fondo"/>'; }
    if (o.band && o.band.length) {
      body += '<path d="' + camino(o.band.map(function (p) { return [p[0], p[2]]; }), X, Y) + 'L' + camino(o.band.slice().reverse().map(function (p) { return [p[0], p[1]]; }), X, Y).slice(1) + 'Z" fill="' + (o.bandColor || 'var(--t-blue)') + '" opacity=".13"/>';
    }
    o.series.forEach(function (s) {
      var d = camino(s.pts.filter(function (p) { return p[0] >= o.i0; }), X, Y);
      body += '<path d="' + d + '" fill="none" style="stroke:' + s.color + '" stroke-width="' + (s.w || 2) + '" stroke-linejoin="round" stroke-linecap="round"' + (s.dash ? ' stroke-dasharray="' + s.dash + '"' : '') + ' opacity="' + (s.op == null ? 1 : s.op) + '"' + (s.draw ? ' pathLength="1" class="traza' + (s.draw === 2 ? ' tarde' : '') + '"' : '') + '/>';
      if (s.fin && s.pts.length) { var u = s.pts[s.pts.length - 1]; body += '<circle cx="' + X(u[0]) + '" cy="' + Y(u[1]) + '" r="' + (s.finR || 4.5) + '" style="fill:' + s.color + ';stroke:var(--surface)" stroke-width="2"/>'; }
    });
    var veil = '';
    if (o.veil) {
      var x0 = X(o.veil.from), x1 = W - R;
      if (x1 - x0 > 1) {
        veil = '<rect x="' + x0 + '" y="' + T + '" width="' + (x1 - x0) + '" height="' + (H - T - B) + '" class="velo"/><rect x="' + x0 + '" y="' + T + '" width="' + (x1 - x0) + '" height="' + (H - T - B) + '" fill="url(#rayas)"/>';
      }
    }
    var corte = o.corte != null ? '<line x1="' + X(o.corte) + '" x2="' + X(o.corte) + '" y1="' + (T - 4) + '" y2="' + (H - B) + '" class="corte"/>' : '';
    var svg = '<svg class="gr" width="' + W + '" height="' + H + '" viewBox="0 0 ' + W + ' ' + H + '"><defs><pattern id="rayas" width="9" height="9" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><line x1="0" y1="0" x2="0" y2="9" class="raya"/></pattern></defs>' + g + veil + body + corte + '<g class="cross"></g></svg>';
    var box = host.querySelector('.gr-in');
    if (!box) { host.classList.add('gr-host'); host.innerHTML = '<div class="gr-in"></div><div class="gr-tip"></div>'; box = host.querySelector('.gr-in'); if (o.tip !== false) { tips(host); } }
    box.innerHTML = svg;
    host._g = { o: o, X: X, Y: Y, L: L, R: R, T: T, B: B, W: W, H: H };
    if (host._mx != null && o.tip !== false) { pinta(host, host._mx); }
    return host._g;
  };
  function tips(host) {
    host.addEventListener('mousemove', function (e) { host._mx = e.clientX - host.getBoundingClientRect().left; pinta(host, host._mx); });
    host.addEventListener('mouseleave', function () { host._mx = null; var c = host.querySelector('.cross'); if (c) { c.innerHTML = ''; } host.querySelector('.gr-tip').style.display = 'none'; });
  }
  function pinta(host, mx) {
    var g = host._g, o = g.o, tip = host.querySelector('.gr-tip'), c = host.querySelector('.cross');
    var i = Math.round(o.i0 + (mx - g.L) / (g.W - g.L - g.R) * (o.i1 - o.i0));
    if (i < o.i0 || i > o.i1 || mx < g.L - 6) { tip.style.display = 'none'; c.innerHTML = ''; return; }
    var x = g.X(i), rows = '', dots = '';
    o.series.forEach(function (s) {
      if (s.noTip) { return; }
      var p = s.pts.filter(function (q) { return q[0] === i; })[0];
      if (!p) { return; }
      rows += '<div class="r"><i style="background:' + s.color + '"></i><span>' + h(s.name) + '</span><b>' + (o.fmt || corto)(p[1]) + '</b></div>';
      if ((s.op == null ? 1 : s.op) > 0.4) { dots += '<circle cx="' + x + '" cy="' + g.Y(p[1]) + '" r="4.5" style="fill:' + s.color + ';stroke:var(--surface)" stroke-width="2"/>'; }
    });
    if (!rows) { tip.style.display = 'none'; c.innerHTML = ''; return; }
    c.innerHTML = '<line x1="' + x + '" x2="' + x + '" y1="' + g.T + '" y2="' + (g.H - g.B) + '" class="hair"/>' + dots;
    var oculto = o.veil && i > o.veil.from ? '<div class="oc">Venta real oculta</div>' : '';
    tip.innerHTML = '<div class="h">' + M.mes(i, true) + '</div>' + rows + oculto;
    tip.style.display = 'block';
    var tw = tip.offsetWidth; tip.style.left = (x + 14 + tw > g.W ? x - tw - 14 : x + 14) + 'px'; tip.style.top = g.T + 'px';
  }

  /* Linea pequena: historia + pronostico punteado */
  M.mini = function (y, p, color, w, hh) {
    w = w || 110; hh = hh || 28;
    var t = y.slice(-24), all = t.concat(p || []), mx = Math.max.apply(null, all) || 1, mn = Math.min.apply(null, all) * 0.6;
    var X = function (i) { return 2 + i / (all.length - 1) * (w - 4); }, Y = function (v) { return hh - 3 - (v - mn) / ((mx - mn) || 1) * (hh - 6); };
    var a = t.map(function (v, i) { return [i, v]; }), b = (p || []).map(function (v, i) { return [t.length + i, v]; });
    if (b.length) { b.unshift(a[a.length - 1]); }
    return '<svg class="mini-l" width="' + w + '" height="' + hh + '" viewBox="0 0 ' + w + ' ' + hh + '"><path d="' + camino(a, X, Y) + '" fill="none" stroke="var(--ink-2)" stroke-width="1.6" stroke-linejoin="round"/>' + (b.length ? '<path d="' + camino(b, X, Y) + '" fill="none" style="stroke:' + color + '" stroke-width="2" stroke-linejoin="round" stroke-linecap="round"/>' : '') + '</svg>';
  };

  /* Barras horizontales: filas {l, v, color, t, nota} */
  M.barras = function (rows, o) {
    o = o || {};
    var mx = Math.max.apply(null, rows.map(function (r) { return r.v; }).concat([1e-9]));
    return '<div class="hb">' + rows.map(function (r, i) {
      return '<div class="hb-r" title="' + h(r.l) + ': ' + h(r.t) + '"><span class="hb-l">' + h(r.l) + '</span><span class="hb-t"><i style="width:' + Math.max(1.5, r.v / mx * 100) + '%;background:' + (r.color || 'var(--m-mm)') + ';animation-delay:' + i * 50 + 'ms"></i></span><b>' + h(r.t) + '</b></div>';
    }).join('') + '</div>';
  };

  /* ---------------- Ilustraciones ---------------- */
  var ART = {
    inv: '<ellipse class="shadow" cx="120" cy="166" rx="96" ry="7"/>' +
      '<path class="stk" d="M30 20v144M30 70h140M30 116h140M30 162h140M170 60v104"/>' +
      '<g class="caja c1"><rect class="accb" x="42" y="136" width="30" height="26" rx="3"/><path class="fine" d="M57 136v9"/></g>' +
      '<g class="caja c2"><rect class="bdy2" x="78" y="142" width="26" height="20" rx="3"/></g>' +
      '<g class="caja c3"><rect class="accb" x="112" y="132" width="34" height="30" rx="3"/><path class="fine" d="M129 132v10"/></g>' +
      '<g class="caja c4"><rect class="bdy2" x="44" y="92" width="24" height="24" rx="3"/></g>' +
      '<g class="caja c5"><rect class="accb" x="76" y="84" width="36" height="32" rx="3"/><path class="fine" d="M94 84v10"/></g>' +
      '<g class="caja c6"><rect class="bdy2" x="42" y="48" width="30" height="22" rx="3"/></g>' +
      '<path class="accs curva" pathLength="1" d="M122 104C142 92 152 98 168 78S196 54 216 30"/><path class="stk pun" d="M204 30h13v13" style="stroke:var(--acc)"/><circle class="punto" r="4.5" fill="var(--acc)"><animateMotion dur="3.4s" repeatCount="indefinite" path="M122 104C142 92 152 98 168 78S196 54 216 30"/></circle>',
    pre: '<ellipse class="shadow" cx="120" cy="166" rx="96" ry="7"/><path class="stk" d="M32 24v138h180"/>' +
      '<rect class="bdy2 barra b1" x="46" y="112" width="22" height="50" rx="3"/><rect class="bdy2 barra b2" x="78" y="92" width="22" height="70" rx="3"/><rect class="bdy2 barra b3" x="110" y="102" width="22" height="60" rx="3"/><rect class="accb barra b4" x="142" y="76" width="22" height="86" rx="3"/><rect class="accb barra b5" x="174" y="56" width="22" height="106" rx="3"/>' +
      '<path class="accs flowd" d="M57 96 89 76l32 8 32-28 32-20"/>' +
      '<g class="moneda"><circle class="bdy" cx="186" cy="30" r="16"/><path class="stk" d="M191 24c-2-2-9-2-9 2s9 2 9 6-7 4-10 2M186 20v20" style="stroke:var(--acc)"/></g>',
    red: '<ellipse class="shadow" cx="120" cy="168" rx="80" ry="6"/><rect class="bdy" x="84" y="14" width="72" height="148" rx="13"/><path class="fine" d="M110 22h20"/>' +
      '<rect class="accb" x="93" y="34" width="54" height="48" rx="6"/><path class="stk" d="M112 49v18l16-9z" style="fill:var(--surface)"/><path class="fine" d="M94 94h40M94 104h26"/>' +
      '<rect class="barra2 d1" x="96" y="128" width="8" height="22" rx="2"/><rect class="barra2 d2" x="110" y="122" width="8" height="28" rx="2"/><rect class="barra2 d3" x="124" y="116" width="8" height="34" rx="2"/><rect class="barra2 d4" x="138" y="112" width="8" height="38" rx="2"/>' +
      '<g class="cora k1"><path d="M0 4C-6-4-14 2-8 9L0 16 8 9C14 2 6-4 0 4Z" transform="translate(182 96)"/></g><g class="cora k2"><path d="M0 4C-6-4-14 2-8 9L0 16 8 9C14 2 6-4 0 4Z" transform="translate(204 112) scale(.75)"/></g><g class="cora k3"><path d="M0 4C-6-4-14 2-8 9L0 16 8 9C14 2 6-4 0 4Z" transform="translate(190 120) scale(.6)"/></g>' +
      '<path class="fine" d="M84 60 46 42M84 96H40M84 126l-34 20"/><circle class="bdy2 nodo" cx="40" cy="38" r="11"/><circle class="accb nodo d2" cx="30" cy="96" r="13"/><circle class="bdy2 nodo d3" cx="42" cy="150" r="10"/>',
    pro: '<ellipse class="shadow" cx="120" cy="168" rx="100" ry="6"/><rect class="bdy2" x="18" y="128" width="204" height="22" rx="11"/>' +
      '<g class="spin-slow"><circle class="bdy" cx="32" cy="139" r="7"/><path class="fine" d="M32 132v14"/></g><g class="spin-slow"><circle class="bdy" cx="120" cy="139" r="7"/><path class="fine" d="M120 132v14"/></g><g class="spin-slow"><circle class="bdy" cx="208" cy="139" r="7"/><path class="fine" d="M208 132v14"/></g>' +
      '<g class="banda"><path class="accb" d="M26 128v-22q0-5 4-8v-8h12v8q4 3 4 8v22z"/><path class="accb" d="M86 128v-22q0-5 4-8v-8h12v8q4 3 4 8v22z"/><path class="accb" d="M146 128v-22q0-5 4-8v-8h12v8q4 3 4 8v22z"/></g>' +
      '<g class="prensa"><path class="stk" d="M126 16v40"/><rect class="bdy2" x="106" y="54" width="40" height="20" rx="4"/></g><rect class="bdy" x="92" y="8" width="68" height="18" rx="5"/><circle class="acc blink" cx="104" cy="17" r="3"/>' +
      '<g class="spin" style="--spd:4s"><circle class="bdy2" cx="198" cy="50" r="19"/><path class="stk" d="M198 25v9M198 66v9M173 50h9M214 50h9M180 32l7 7M209 61l7 7M216 32l-7 7M187 61l-7 7"/><circle class="accb" cx="198" cy="50" r="7"/></g>',
    nuevo: '<rect class="fine" x="60" y="36" width="120" height="108" rx="20" stroke-dasharray="6 7"/><path class="accs" d="M120 68v44M98 90h44" style="stroke:var(--ink-3)"/>'
  };
  M.ART = ART;
  M.art = function (k, tone, cls) {
    var t = window.MI.TONES[tone] || window.MI.TONES.blue;
    return '<svg class="eqsvg ' + (cls || '') + '" viewBox="0 0 240 180" style="--acc:' + t[0] + ';--acc-bg:' + t[1] + ';color:var(--ink)">' + ART[k] + '</svg>';
  };
})();
