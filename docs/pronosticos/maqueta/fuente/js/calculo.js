/* =====================================================================
   MAQUETA Pronosticos - SALA DE CALCULO: lo que se ve mientras un modelo
   calcula. Carrera de metodos, explicacion animada de cada metodo, el
   articulo en curso y el mosaico de articulos. Sigue en segundo plano.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, S = M.S;
  var VEL = { mm: 1.75, ses: 1.55, holt: 1.35, hw: 0.86, cro: 1.45, sn: 2, reg: 1.1, comb: 1.2, prop: 1.05, hd: 1.2, hwm: 0.84, sba: 1.4, tsb: 1.42, theta: 1.3, des: 1.0, ari: 0.82, sari: 0.78, mez: 1.25 }, TOPE = 9, BASE7 = ['mm', 'ses', 'holt', 'hw', 'cro', 'sn', 'reg'], ESP = ['cro', 'sba', 'tsb'];
  var R = M.RUN = { on: false, m: null, pausa: false, vel: 1, done: {}, t: 0, log: [], fin: false, pct: function () { if (!R.m) { return 0; } var s = 0, l = M.lista(R.m); l.forEach(function (k) { s += R.done[k] || 0; }); return Math.min(100, s / (l.length * R.m.items.length) * 100); } };
  var DUR = 26, exp = { id: 'mez', fijo: false, t0: 0 }, escena = { i: -1, t: -9 }, rafId = null, last = 0, ultUI = 0;

  function dur(m) { return m.items.length > 30 ? DUR : 17; }
  function arrancar(m) {
    R.m = m; R.on = true; R.fin = false; R.pausa = false; R.t = 0; R.done = {}; R.log = []; R.hechos = {}; m.metodos.forEach(function (k) { R.done[k] = 0; });
    M.MODELOS.forEach(function (x) { x.corriendo = x === m; }); M.entrenaModelo(m); M.recalc(m);
    escena = { i: -1, t: -9 }; exp.fijo = false; last = performance.now();
    if (!rafId) { rafId = requestAnimationFrame(bucle); }
  }
  ACT.correr = function () {
    var m = M.mod();
    if (R.on && R.m !== m) { M.toast('Ya se est\u00e1 calculando ' + R.m.nombre + '. Este modelo queda en fila.'); return; }
    if (!R.on) { arrancar(m); }
    M.irTab('calculo');
  };
  ACT.rePausa = function () { R.pausa = !R.pausa; M.pintaTab(); };
  ACT.reVel = function (el) { R.vel = +el.getAttribute('data-x'); M.pintaTab(); };
  ACT.reCancela = function () { R.on = false; R.m.corriendo = false; M.toast('Se cancel\u00f3 el c\u00e1lculo. Siguen los resultados de la corrida anterior.'); R.m = null; M.render(); };
  ACT.reFondo = function () { S.v = 'modelos'; M.render(); window.scrollTo(0, 0); M.toast('El c\u00e1lculo sigue en segundo plano'); };
  ACT.expl = function (el) { exp.id = el.getAttribute('data-k'); exp.fijo = true; exp.t0 = performance.now(); };

  function bucle(now) {
    rafId = requestAnimationFrame(bucle);
    var dt = Math.min(1.2, (now - last) / 1000); last = now;
    if (R.on && !R.pausa) { avanza(dt * R.vel); }
    var tab = M.$('#sala');
    if (tab) {
      if (now - ultUI > 110) { ultUI = now; ui(); }
      if (!R.pausa) { explica(now); }
    } else if (R.on && now - ultUI > 400) { ultUI = now; M.pastilla(); }
    if (!R.on && !tab) { cancelAnimationFrame(rafId); rafId = null; }
  }
  // con la ventana oculta el navegador frena la animacion: un reloj aparte mantiene vivo el calculo
  setInterval(function () { if (R.on && !R.pausa && performance.now() - last > 900) { last = performance.now(); avanza(0.9 * R.vel); if (M.$('#sala')) { ui(); } else { M.pastilla(); } } }, 900);

  function avanza(dt) {
    var m = R.m, n = m.items.length, base = n / dur(m); R.t += dt;
    var otros = m.metodos.filter(function (k) { return k !== 'comb' && k !== 'prop'; }), min = n;
    otros.forEach(function (k) { R.done[k] = Math.min(n, R.done[k] + base * VEL[k] * dt); min = Math.min(min, R.done[k]); });
    // el combinado, el propio y la mezcla se apoyan en los demas: van detras
    ['comb', 'prop', 'mez'].forEach(function (k) { if (M.lista(m).indexOf(k) >= 0) { R.done[k] = Math.min(otros.length ? min : n, (R.done[k] || 0) + base * VEL[k] * dt); min = R.done[k]; } });
    for (var i = 0; i < Math.floor(min + 1e-6); i++) {
      if (!R.hechos[i]) {
        R.hechos[i] = 1; var x = m.items[i];
        var na = x.bt.r.cro && x.bt.r.cro.na && i % 9 === 2;
        R.log.unshift({ x: x, t: x.name, d: M.resu(x), k: M.prim(x) });
        if (na) { R.log.unshift({ t: x.name, d: 'Croston no aplica: ' + x.bt.r.cro.na.toLowerCase(), av: 1 }); }
        if (x.bt.r.hw && x.bt.r.hw.na) { R.log.unshift({ t: x.name, d: 'Holt-Winters no pudo: ' + x.bt.r.hw.na.toLowerCase(), av: 1 }); }
      }
    }
    if (min >= n - 1e-6) { fin(); }
  }
  function fin() {
    var m = R.m; R.on = false; R.fin = true; m.corriendo = false; m.ultima = 'Hoy'; M.lista(m).forEach(function (k) { R.done[k] = m.items.length; });
    M.CORRIDAS.unshift(['C-0' + (141 + M.CORRIDAS.length), m.id, 'Ahora mismo', 'Manual', M.num(R.t, 0) + ' s', 'ok', 'Completa']);
    if (M.$('#sala')) { M.render(); confeti(); } else { M.pastilla(); M.toast('Termin\u00f3 el c\u00e1lculo de ' + m.nombre, 'Ver resultados', function () { M.ir(m.id, 'ciegas'); }); if (S.v !== 'modelo') { M.render(); } }
  }
  function confeti() {
    var b = M.$('#sala'); if (!b || matchMedia('(prefers-reduced-motion: reduce)').matches) { return; }
    var c = document.createElement('div'); c.className = 'confeti';
    for (var i = 0; i < 46; i++) { var q = M.METODOS[i % M.METODOS.length].id; c.innerHTML += '<i style="left:' + (Math.random() * 100) + '%;background:' + M.bg(q) + ';animation-delay:' + Math.random() * 0.5 + 's;--dx:' + (Math.random() * 120 - 60) + 'px;--rot:' + (Math.random() * 720) + 'deg"></i>'; }
    b.appendChild(c); setTimeout(function () { c.remove(); }, 2600);
  }

  /* ---------------- Pantalla ---------------- */
  function activo(m) { return R.m === m && (R.on || R.fin); }
  function hecho(m, k) { return activo(m) ? Math.floor(R.done[k] || 0) : m.items.length; }
  function listos(m) { if (!activo(m)) { return m.items.length; } var min = m.items.length; M.lista(m).forEach(function (k) { min = Math.min(min, R.done[k] || 0); }); return Math.floor(min + 1e-6); }
  function errHasta(m, k, n) { var e = 0, w = 0, c = 0; for (var i = 0; i < n; i++) { var x = m.items[i], r = x.bt.r[k]; if (r && r.p && r.err != null) { var s = M.suma(x.bt.real, x.bt.real.length); e += r.err * s; w += s; c++; } } return { e: w ? e / w : null, c: c }; }

  M.tabs.calculo = function (m) {
    var run = R.on && R.m === m, ya = !run;
    return '<div id="sala" class="sala ' + (run ? 'run' : '') + '">' +
      '<section class="sala-top"><div class="aro"><svg viewBox="0 0 92 92"><circle cx="46" cy="46" r="38" class="bgc"/><circle cx="46" cy="46" r="38" class="fgc" id="aro" transform="rotate(-90 46 46)" stroke-dasharray="238.8" stroke-dashoffset="' + (run ? 238.8 : 0) + '"/></svg><b id="aro-n">' + (run ? '0%' : '100%') + '</b></div>' +
      '<div class="sala-t"><h3>' + (run ? (R.pausa ? 'En pausa' : 'Calculando ' + m.items.length + ' ' + m.varios + ' con ' + m.metodos.length + ' m\u00e9todos') : R.fin && R.m === m ? 'Listo. ' + 'El m\u00e9todo que m\u00e1s ayud\u00f3 fue ' + M.met(m.lider).corto : '\u00daltima corrida: ' + m.ultima) + '</h3><p id="sala-s">' + (run ? '' : M.met(m.lider).corto + ' est\u00e1 en la mezcla de ' + m.ganan[m.lider] + ' de ' + m.items.length + ' ' + m.varios + '. En conjunto, el error a ciegas fue de ' + M.num(m.errProm, 0) + '%.') + '</p></div><span class="cd-spacer"></span>' +
      (run ? '<div class="seg" title="Velocidad de la demostraci\u00f3n">' + [1, 3].map(function (v) { return '<button class="' + (R.vel === v ? 'on' : '') + '" data-act="reVel" data-x="' + v + '">' + v + 'x</button>'; }).join('') + '</div><button class="btn btn-sm" data-act="rePausa">' + I(R.pausa ? 'play' : 'pause') + (R.pausa ? 'Seguir' : 'Pausar') + '</button><button class="btn btn-sm" data-act="reFondo">' + I('layers') + 'Seguir en segundo plano</button><button class="btn btn-sm btn-ghost" data-act="reCancela">Cancelar</button>'
        : '<button class="btn btn-sm" data-act="correr">' + I('repeat') + 'Volver a calcular</button><button class="btn btn-primary btn-sm" data-act="aCiegas">' + I('eye') + 'Ver la simulaci\u00f3n a ciegas</button>') + '</section>' +
      '<div class="sala-g"><section class="caja-s"><div class="cs-h"><h4>Carrera de m\u00e9todos</h4><span class="muted">Gana el de menor error. Toca uno para ver c\u00f3mo piensa.</span></div><div class="carrera" id="carrera" style="height:' + (S.verM ? M.lista(m).length : Math.min(TOPE, M.lista(m).length)) * 54 + 'px">' + M.lista(m).map(function (k, i) {
        return '<button class="lane" data-act="expl" data-k="' + k + '" style="--c:' + M.col(k) + ';--b:' + M.bg(k) + ';transform:translateY(' + i * 54 + 'px)"><span class="pos"></span><span class="ln"><b>' + M.met(k).corto + '</b><small></small></span><span class="lb"><i></i></span><span class="le"></span></button>';
      }).join('') + '</div>' + M.masMet(m.metodos.length, TOPE) + '</section>' +
      '<div class="col"><section class="caja-s"><div class="cs-h"><h4 id="ex-t"></h4></div><div id="ex-svg"></div><p id="ex-d"></p><div class="ex-p" id="ex-p"></div></section>' +
      (run ? '<section class="caja-s"><div class="cs-h"><h4 id="esc-t">Preparando los datos</h4><span class="muted" id="esc-d"></span></div><div id="esc-g" style="min-height:210px"></div></section>' : '') + '</div></div>' +
      '<div class="sala-g2"><section class="caja-s"><div class="cs-h"><h4>' + m.varios.charAt(0).toUpperCase() + m.varios.slice(1) + '</h4><span class="muted">Cada uno mezcla sus 3 mejores m\u00e9todos</span></div><div class="mosaico">' + m.items.map(function (x, i) { return '<button class="cel" data-i="' + i + '" data-act="item" data-id="' + x.id + '" title="' + h(x.name) + '"><span>' + h(x.name) + '</span><small></small><em></em></button>'; }).join('') + '</div></section>' +
      '<section class="caja-s bita"><div class="cs-h"><h4>Bit\u00e1cora</h4></div><div id="bita"></div></section></div></div>';
  };
  M.after.calculo = function (m) {
    escena = { i: -1, t: -9 };
    if (!rafId) { last = performance.now(); rafId = requestAnimationFrame(bucle); }
    ui(); explica(performance.now());
  };
  ACT.aCiegas = function () { M.irTab('ciegas'); };

  function ui() {
    var m = M.mod(); if (!m || !M.$('#sala')) { return; }
    var run = R.on && R.m === m, n = m.items.length, ls = listos(m), pct = run ? R.pct() : 100;
    M.$('#aro').style.strokeDashoffset = 238.8 * (1 - pct / 100); M.$('#aro-n').textContent = Math.floor(pct) + '%';
    if (run) { var falta = Math.max(1, Math.round((dur(m) / Math.min.apply(null, m.metodos.map(function (k) { return VEL[k]; })) - R.t) / R.vel)); M.$('#sala-s').textContent = ls + ' de ' + n + ' ' + m.varios + ' listos. Van ' + Math.round(R.t) + ' s, faltan unos ' + falta + ' s.'; }
    // carrera
    var ls17 = M.lista(m), filas = ls17.map(function (k) { var d = hecho(m, k), q = errHasta(m, k, d); return { k: k, d: d, e: q.e, c: q.c, poco: d > 0 && q.c < d * 0.5 }; });
    var ord = filas.slice().sort(function (a, b) { return (a.poco - b.poco) || ((a.e == null ? 999 : a.e) - (b.e == null ? 999 : b.e)); });
    var mx = Math.max.apply(null, filas.map(function (f) { return f.poco ? 0 : f.e || 0; }).concat([1]));
    ord.forEach(function (f, i) {
      var el = M.$('.lane[data-k="' + f.k + '"]'); if (!el) { return; }
      el.style.transform = 'translateY(' + i * 54 + 'px)'; el.classList.toggle('lider', i === 0 && f.e != null); el.classList.toggle('viendo', exp.id === f.k);
      el.querySelector('.pos').textContent = i + 1; el.querySelector('.lb i').style.width = (f.e == null ? 0 : Math.min(100, Math.max(2, f.e / mx * 100))) + '%';
      el.querySelector('.le').innerHTML = f.e == null ? '<span class="muted">\u2014</span>' : M.num(f.e, 1) + '%';
      el.querySelector('small').textContent = run && f.d < n ? f.d + ' de ' + n : f.c === 0 ? 'No aplica en estos datos' : f.poco ? 'Solo aplica en ' + f.c : f.c < n ? 'Listo, aplica en ' + f.c : 'Listo';
      el.style.setProperty('--av', (f.d / n * 100) + '%');
    });
    // mosaico
    M.$$('.cel').forEach(function (c) {
      var i = +c.getAttribute('data-i'), x = m.items[i], ok = i < ls, v = 0;
      if (!ok) { ls17.forEach(function (k) { if (hecho(m, k) > i) { v++; } }); }
      if (ok && !c.classList.contains('ok')) { c.className = 'cel ok'; c.style.setProperty('--c', M.col(M.prim(x))); c.querySelector('small').textContent = x.bt.best ? M.met(M.prim(x)).corto + (x.bt.best === 'mez' ? ' +' + (x.bt.r.mez.ids.length - 1) : '') + ', ' + M.num(x.bt.r[x.bt.best].err, 0) + '%' : 'Sin dato'; }
      else if (!ok) { c.classList.toggle('en', v > 0); c.querySelector('em').style.width = v / ls17.length * 100 + '%'; c.querySelector('small').textContent = v ? v + ' de ' + ls17.length : 'En fila'; }
    });
    // bitacora
    var lg = run || (R.fin && R.m === m) ? R.log : m.items.slice(0, 30).filter(function (x) { return x.bt.best; }).map(function (x) { return { t: x.name, d: M.resu(x), k: M.prim(x) }; });
    var bt = M.$('#bita'); if (bt._n !== lg.length) { bt._n = lg.length; bt.innerHTML = lg.slice(0, 60).map(function (q, i) { return '<div class="bl ' + (i === 0 && run ? 'nva' : '') + '">' + (q.av ? '<span class="pill t-amber">' + I('alert', 11) + '</span>' : '<i style="background:' + M.bg(q.k) + '"></i>') + '<div><b>' + h(q.t) + '</b><span>' + h(q.d) + '</span></div></div>'; }).join('') || '<div class="muted">Esperando el primer resultado</div>'; }
    // escena: articulo en curso
    if (run && M.$('#esc-g') && R.t - escena.t > 2.1 * R.vel) {
      var idx = Math.min(n - 1, Math.max(ls, 0)); escena = { i: idx, t: R.t }; dibujaEscena(m, m.items[idx]);
    }
  }
  function dibujaEscena(m, x) {
    var b = x.bt, off = M.N - x.y.length, real = x.y.slice(0, b.cut).map(function (v, i) { return [i + off, v]; }), u = real[real.length - 1], ser = [{ name: 'Historia', color: 'var(--ink)', w: 2, pts: real, draw: true }];
    M.METODOS.filter(function (q) { var r = b.r[q.id]; return r && r.p && r.err != null; }).sort(function (a, z) { return b.r[a.id].err - b.r[z.id].err; }).slice(0, 6).forEach(function (q) { var r = b.r[q.id]; if (r && r.p) { ser.push({ name: q.corto, color: M.col(q.id), w: 2, draw: 2, pts: [u].concat(r.p.map(function (v, i) { return [b.cut + off + i, v]; })) }); } });
    M.$('#esc-t').textContent = x.name; M.$('#esc-d').textContent = 'Los 6 que m\u00e1s se acercaron al a\u00f1o oculto';
    M.chart(M.$('#esc-g'), { h: 210, i0: Math.max(off, M.N - 48), i1: M.N - 1, series: ser, veil: { from: b.cut + off - 1 }, fmt: m.fmt, max: Math.max.apply(null, x.y.slice(-48)) * 1.15 });
  }

  /* ---------------- Como piensa cada metodo (animado) ---------------- */
  var N = 24, FUT = 6;
  function explica(now) {
    var box = M.$('#ex-svg'), m = M.mod(); if (!box || !m) { return; }
    var run = R.on && R.m === m, CIC = 6200;
    if (!exp.t0) { exp.t0 = now; }
    if (now - exp.t0 > CIC) { exp.t0 = now; if (!exp.fijo) { var a = M.lista(m); exp.id = a[(a.indexOf(exp.id) + 1) % a.length]; } }
    if (M.lista(m).indexOf(exp.id) < 0) { exp.id = m.metodos[0]; }
    if (box._id !== exp.id) { box._id = exp.id; var d = M.met(exp.id); M.$('#ex-t').innerHTML = '<i style="background:' + M.bg(exp.id) + '"></i>C\u00f3mo piensa: ' + d.nombre; M.$('#ex-d').textContent = d.explica; M.$('#ex-p').innerHTML = M.lista(m).map(function (k) { return '<button class="' + (k === exp.id ? 'on' : '') + '" data-act="expl" data-k="' + k + '" title="' + M.met(k).corto + '" style="--c:' + M.col(k) + ';background:' + M.bg(k) + '"></button>'; }).join(''); }
    var esp = ESP.indexOf(exp.id) >= 0, x = esp ? m.items.filter(function (q) { return q.pat === 'espaciado'; })[0] : m.items[run ? Math.max(0, escena.i) : 0];
    var y = x ? x.y.slice(-N) : null; if (!y || y.length < N || (esp && !x)) { y = [0, 8, 0, 0, 11, 0, 7, 0, 0, 0, 9, 0, 0, 12, 0, 0, 8, 0, 0, 0, 10, 0, 9, 0]; }
    box.innerHTML = '<svg viewBox="0 0 440 170">' + DIB[exp.id](y, Math.max(0, Math.min(1, (now - exp.t0) / CIC)), M.col(exp.id)) + '</svg>';
  }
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
      for (i = w - 1; i <= k; i++) { tr.push([X(i), Y(M.mean(y.slice(i - w + 1, i + 1)))]); }
      s += lin(tr, c, 3) + '<rect x="' + (X(p) - bw * (w - 0.5)) + '" y="6" width="' + bw * w + '" height="148" rx="7" fill="none" style="stroke:' + c + '" stroke-width="2"/>';
      if (tr.length) { s += pto(tr[tr.length - 1][0], tr[tr.length - 1][1], c); }
      var f = M.mean(y.slice(-w)); return s + futuro(function () { return f; }, t, Y, c);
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
      return s + futuro(function (i) { return y[12 + i] + (M.mean(y.slice(12)) - M.mean(y.slice(0, 12))); }, t, Y, c);
    },
    cro: function (y, t, c) {
      var Y = esc(y), s = piso(), p = t / 0.78 * N, ult = null, g = [], q = [];
      y.forEach(function (v, j) {
        if (v > 0) { s += bar(j, v, Y, j <= p ? 0.9 : 0.15, j <= p ? c : null); if (j <= p) { if (ult != null) { var mx = (X(ult) + X(j)) / 2; s += '<path d="M' + X(ult) + ' 158Q' + mx + ' ' + (158 - 12 - (j - ult) * 3) + ' ' + X(j) + ' 158" fill="none" style="stroke:' + c + '" stroke-width="1.6" opacity=".55"/>'; g.push(j - ult); } q.push(v); ult = j; } }
        else { s += '<circle cx="' + X(j) + '" cy="149" r="2" fill="var(--ink-3)" opacity=".6"/>'; }
      });
      if (g.length) { s += '<text x="8" y="16" class="ax fuerte">Cada ' + M.num(M.mean(g), 1) + ' meses, unas ' + M.num(M.mean(q), 0) + '</text>'; }
      var paso = Math.max(1, Math.round(M.mean(g) || 2)); if (t > 0.8) { for (var i = 0; i < FUT * Math.min(1, (t - 0.8) / 0.15); i += paso) { s += bar(N + i, M.mean(q), Y, 1, c); } } return s;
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
      var f = M.mean(y.slice(-6)), k = Math.min(1, t / 0.45), z = Math.max(0, Math.min(1, (t - 0.48) / 0.28)); z = z * z * (3 - 2 * z);
      BASE7.forEach(function (bk, i) { var ds = (i - 3) * f * 0.13 * (1 - z), pts = []; for (var u = 0; u <= k * 29 + 0.01; u++) { var am = u < 18 ? u / 18 : 1; pts.push([X(u), Y(Math.max(0, f + ds * am + Math.sin(u / 2.2 + i) * f * 0.07 * (1 - z)))]); } s += lin(pts, M.col(bk), 2, 'opacity="' + (0.75 - z * 0.6) + '"'); });
      return z > 0.5 ? s + lin([[X(0), Y(f)], [X(29), Y(f)]], c, 4, 'opacity="' + (z - 0.5) * 2 + '"') : s;
    },
    prop: function (y, t, c) { // parte del promedio y en cada ronda corrige un poco
      var Y = esc(y), s = piso(), r = Math.min(40, Math.floor(t / 0.78 * 41)), k = 0.8 * (1 - Math.exp(-r / 13)), g = M.mean(y), pts = [], b = y.map(function (v, i) { return (M.mean(y.slice(Math.max(0, i - 4), i + 5)) + g) / 2; });
      y.forEach(function (v, j) { var q = b[j] + (v - b[j]) * k; s += bar(j, v, Y, 0.3); s += '<line x1="' + X(j) + '" x2="' + X(j) + '" y1="' + Y(v) + '" y2="' + Y(q) + '" style="stroke:var(--t-rose)" stroke-width="1.6" opacity=".75"/>'; pts.push([X(j), Y(q)]); });
      s += lin(b.map(function (v, j) { return [X(j), Y(v)]; }), 'var(--ink-3)', 1.8, 'stroke-dasharray="2 5"') + lin(pts, c, 3) + '<text x="8" y="14" class="ax fuerte">' + (r ? 'Ronda ' + r + ', cada vez se equivoca menos' : 'Empieza con el promedio de los dem\u00e1s') + '</text>';
      return s + futuro(function (i) { var q = (y[12 + i] + b[12 + i]) / 2; return q + (y[12 + i] - q) * 0.6; }, t, Y, c);
    }
  };

  M.DIBUJO = { DIB: DIB, X: X, N: N, FUT: FUT, bw: bw, esc: esc, bar: bar, lin: lin, pto: pto, piso: piso, futuro: futuro };

  /* ---------------- Pastilla de segundo plano ---------------- */
  M.pastilla = function () {
    var p = M.$('#pastilla'), ver = R.on && !(S.v === 'modelo' && S.m === R.m.id && S.tab === 'calculo');
    p.className = ver ? 'on' : ''; if (!ver) { p.innerHTML = ''; return; }
    var q = R.pct();
    p.innerHTML = '<button data-act="abrir" data-id="' + R.m.id + '" data-tab="calculo"><svg viewBox="0 0 36 36"><circle cx="18" cy="18" r="14" class="bgc"/><circle cx="18" cy="18" r="14" class="fgc" transform="rotate(-90 18 18)" stroke-dasharray="88" stroke-dashoffset="' + 88 * (1 - q / 100) + '"/></svg><span><b>' + R.m.nombre + '</b><small>' + (R.pausa ? 'En pausa' : 'Calculando, ' + Math.floor(q) + '%') + '</small></span></button>';
  };
})();
