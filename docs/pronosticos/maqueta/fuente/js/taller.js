/* =====================================================================
   MAQUETA Pronosticos - pestana MODELO PROPIO: se entrena de verdad con
   todos los articulos, se ve la curva de aprendizaje y se dice, con los
   numeros a ciegas, si le gana o no a los demas metodos.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;
  var E = { run: false, r: 0, raf: null, pr: {} };
  var PINO = '<svg viewBox="0 0 12 16"><path d="M6 1 1.5 7.4h2L1 11.8h4.3V15h1.4v-3.2H11L8.5 7.4h2z"/></svg>';

  function apagado(m) { return m.metodos.indexOf('prop') < 0; }
  function ent(m) { return apagado(m) ? null : M.ctx(m, m.oculto, m.anios); }
  function donde(m) { // articulos donde el propio fue el de menor error
    var o = []; m.items.forEach(function (x) { var p = x.bt.r.prop, s = null; if (!p || p.err == null) { return; } Object.keys(x.bt.r).forEach(function (k) { var q = x.bt.r[k]; if (k !== 'prop' && k !== 'mez' && q.err != null && (!s || q.err < s.e)) { s = { k: k, e: q.err }; } }); if (s && p.err < s.e) { o.push({ x: x, e: p.err, s: s }); } });
    return o.sort(function (a, b) { return (b.s.e - b.e) - (a.s.e - a.e); });
  }
  function tabla(m) { return M.lista(m).filter(function (k) { return M.cuantos(m, k) >= m.items.length * 0.5; }).map(function (k) { return { k: k, e: M.errMetodo(m, k) }; }).sort(function (a, b) { return a.e - b.e; }).filter(function (q, i) { return i < 8 || q.k === 'prop'; }); }

  M.tabs.propio = function (m) {
    var e = ent(m), est = apagado(m) ? 'apagado' : m.observa ? 'observa' : 'compite';
    var cab = '<section class="sala-top en-top"><span class="copa" style="--c:var(--m-prop)">' + I('sparkles', 22) + '</span><div class="sala-t"><h3 id="en-t">' + titulo(m, e) + '</h3><p id="en-s">' + sub(m, e) + '</p></div><span class="cd-spacer"></span>' +
      '<div class="seg">' + [['compite', 'Compite', 'Entra en la mezcla donde est\u00e9 entre los 3 mejores'], ['observa', 'Solo observa', 'Se calcula y se compara, pero no se usa'], ['apagado', 'Apagado', 'No se entrena']].map(function (o) { return '<button class="' + (est === o[0] ? 'on' : '') + '" title="' + o[2] + '" data-act="enModo" data-v="' + o[0] + '">' + o[1] + '</button>'; }).join('') + '</div>' +
      (e ? '<button class="btn btn-primary btn-sm" data-act="entrena" id="en-go"' + (e.na ? ' disabled' : '') + '>' + I('repeat') + 'Entrenar de nuevo</button>' : '') + '</section>';
    if (!e || e.na) { return '<div class="sala">' + cab + '</div>'; }
    var g = donde(m), q = e.rondas;
    return '<div class="sala">' + cab +
      '<div class="sala-g"><section class="caja-s"><div class="cs-h"><h4>C\u00f3mo aprende</h4><span class="muted">Error en un examen con meses que no estudi\u00f3</span></div><div id="en-c"></div><div class="bosque" id="en-b">' + new Array(e.curva.length - 1).fill(0).map(function (_, i) { return '<i class="' + (i < q ? 'si' : '') + '">' + PINO + '</i>'; }).join('') + '</div><div class="pie-g" id="en-bt">' + bosque(e) + '</div></section>' +
      '<section class="caja-s"><div class="cs-h"><h4>En qu\u00e9 se fija</h4><span class="muted">Lo que m\u00e1s pesa en sus correcciones</span></div>' + (q ? M.barras(e.imp.filter(function (x) { return x.v >= 0.5; }).slice(0, 8).map(function (x) { return { l: x.l, v: x.v, t: M.num(x.v, 0) + '%', color: 'var(--m-prop)' }; })) : '<p class="muted">No encontr\u00f3 ninguna se\u00f1al que sirviera para corregir.</p>') + '</section></div>' +
      '<div class="sala-g"><section class="caja-s"><div class="cs-h"><h4>\u00bfLe gana a los dem\u00e1s?</h4><span class="muted">Errores de cada 100, a ciegas</span></div>' + veredicto(m, g) + M.barras(tabla(m).map(function (r) { return { l: M.met(r.k).corto, v: r.e, t: M.num(r.e, 1), color: M.bg(r.k) }; })) + '</section>' +
      '<section class="caja-s"><div class="cs-h"><h4>D\u00f3nde acierta m\u00e1s</h4><span class="muted">' + g.length + ' de ' + m.items.length + ' ' + m.varios + '</span></div>' + (g.length ? '<div class="en-l">' + g.slice(0, 7).map(function (o) { return '<button data-act="item" data-id="' + o.x.id + '"><span><b>' + h(o.x.name) + '</b><small>Le sigue ' + M.met(o.s.k).corto + ', con ' + M.num(o.s.e, 1) + '</small></span><b class="en-e">' + M.num(o.e, 1) + '</b></button>'; }).join('') + '</div>' : '<p class="muted">Por ahora, en ninguno.</p>') + '</section></div>' +
      '<section class="caja-s"><div class="cs-h"><h4>\u00bfMejora con m\u00e1s datos?</h4><span class="muted">Se entrena otra vez con menos, para ver cu\u00e1nto aporta cada parte</span><span class="cd-spacer"></span><button class="btn btn-sm" data-act="enPrueba" id="en-pb">' + I('play') + 'Hacer la prueba</button></div><div class="en-p" id="en-p"></div></section>' +
      '<section class="caja-s en-r"><label class="ci-f">Se vuelve a entrenar <select class="in" data-on="change:enCada">' + ['Cada mes', 'En cada corrida', 'Solo a mano'].map(function (o) { return '<option' + ((m.cada || 'Cada mes') === o ? ' selected' : '') + '>' + o + '</option>'; }).join('') + '</select></label><span class="muted">Si la versi\u00f3n nueva falla m\u00e1s que la anterior, sigue la anterior.</span><span class="cd-spacer"></span><span class="chip">' + I('lock', 13) + 'Solo aprende con datos de esta empresa</span></section></div>';
  };
  function titulo(m, e) { return !e ? 'El modelo propio est\u00e1 apagado' : e.na ? 'Hay muy poca historia para entrenar' : 'Aprendi\u00f3 de ' + e.arts + ' ' + m.varios + ' y ' + M.num(e.meses) + ' meses de historia'; }
  function sub(m, e) { return !e ? 'No se entrena ni se compara con los dem\u00e1s.' : e.na ? 'Necesita al menos 3 a\u00f1os en varios ' + m.varios + '.' : 'Revis\u00f3 ' + M.num(e.n) + ' ejemplos. Los ' + m.oculto + ' meses escondidos nunca los vio.'; }
  function bosque(e) { var n = e.curva.length - 1; return !e.rondas ? 'Prob\u00f3 ' + n + ' rondas y ninguna mejor\u00f3: qued\u00f3 igual al promedio de los m\u00e9todos.' : e.rondas === n ? 'Cada \u00e1rbol es una ronda de correcci\u00f3n. Las ' + n + ' sirvieron.' : 'Cada \u00e1rbol es una ronda de correcci\u00f3n. Sirvieron ' + e.rondas + '; despu\u00e9s empezaba a memorizar.'; }
  function veredicto(m, g) {
    var t = tabla(m), p = t.filter(function (r) { return r.k === 'prop'; })[0], o = t.filter(function (r) { return r.k !== 'prop'; })[0]; if (!p || !o) { return ''; }
    var gana = p.e < o.e - 0.05, uso = m.observa ? 'Est\u00e1 en observaci\u00f3n: no se usa en ninguno.' : g.length ? 'Se usa solo en ' + (g.length === 1 ? 'el que' : 'los ' + g.length + ' donde') + ' acierta m\u00e1s.' : 'No se usa en ninguno.';
    return '<div class="en-v ' + (gana ? 'si' : '') + '"><b>' + (gana ? 'S\u00ed, en el conjunto' : 'Todav\u00eda no, en el conjunto') + '</b><span>Falla ' + M.num(p.e, 1) + ' de cada 100' + (gana ? '; el que le sigue, ' : '; el mejor, ') + M.met(o.k).corto + ', ' + M.num(o.e, 1) + '. ' + uso + '</span></div>';
  }

  /* ---------------- Curva de aprendizaje ---------------- */
  function curva(e, r) {
    var host = M.$('#en-c'); if (!host) { return; }
    var W = Math.max(280, host.clientWidth), H = 236, L = 46, R = 14, T = 16, B = 34, c = e.curva, n = c.length - 1, vs = c.map(function (q) { return q[0]; });
    var mx = Math.max.apply(null, vs), mn = Math.min.apply(null, vs), al = Math.max(0.6, (mx - mn) * 0.2); mx += al; mn = Math.max(0, mn - al);
    var X = function (i) { return L + i / n * (W - L - R); }, Y = function (v) { return T + (mx - v) / (mx - mn) * (H - T - B); }, s = '', i, v;
    for (i = 0; i <= 3; i++) { v = mn + (mx - mn) * i / 3; s += '<line x1="' + L + '" x2="' + (W - R) + '" y1="' + Y(v) + '" y2="' + Y(v) + '" class="gl"/><text x="' + (L - 8) + '" y="' + (Y(v) + 4) + '" class="ax" text-anchor="end">' + M.num(v, 1) + '%</text>'; }
    for (i = 0; i <= n; i += 20) { s += '<text x="' + X(i) + '" y="' + (H - 18) + '" class="ax" text-anchor="middle">' + i + '</text>'; }
    s += '<text x="' + (L + W - R) / 2 + '" y="' + (H - 3) + '" class="ax" text-anchor="middle">rondas</text>';
    s += '<line x1="' + L + '" x2="' + (W - R) + '" y1="' + Y(vs[0]) + '" y2="' + Y(vs[0]) + '" stroke="var(--ink-3)" stroke-dasharray="3 5" stroke-width="1.6"/><text x="' + (W - R) + '" y="' + (Y(vs[0]) - 6) + '" class="ax" text-anchor="end">promedio de los m\u00e9todos</text>';
    var d = ''; for (i = 0; i <= Math.floor(r); i++) { d += (i ? 'L' : 'M') + X(i).toFixed(1) + ' ' + Y(vs[i]).toFixed(1); }
    s += '<path d="' + d + '" fill="none" style="stroke:var(--m-prop)" stroke-width="2.5" stroke-linejoin="round" stroke-linecap="round"/>';
    var k = r >= n ? e.rondas : Math.floor(r);
    if (r >= n && e.rondas && e.rondas < n) { s += '<line x1="' + X(k) + '" x2="' + X(k) + '" y1="' + T + '" y2="' + (H - B) + '" class="hair"/><text x="' + (X(k) + (k > n * 0.7 ? -8 : 8)) + '" y="' + (H - B - 8) + '" class="ax fuerte" text-anchor="' + (k > n * 0.7 ? 'end' : 'start') + '">aqu\u00ed para</text>'; }
    s += '<circle cx="' + X(k) + '" cy="' + Y(vs[k]) + '" r="5" style="fill:var(--m-prop);stroke:var(--surface)" stroke-width="2"/>';
    if (!host.firstChild) { host.className = 'gr-host'; host.innerHTML = '<div class="gr-in"></div><div class="gr-tip"></div>'; host.addEventListener('mousemove', function (ev) { if (E.run) { return; } var q = host._q, j = Math.round((ev.clientX - host.getBoundingClientRect().left - q.L) / (q.W - q.L - q.R) * q.n), tp = host.querySelector('.gr-tip'); if (j < 0 || j > q.n) { tp.style.display = 'none'; return; } tp.innerHTML = '<div class="h">' + (j ? 'Ronda ' + j : 'Al empezar') + '</div><div class="r"><i style="background:var(--m-prop)"></i><span>Error en el examen</span><b>' + M.num(q.vs[j], 1) + '%</b></div>'; tp.style.display = 'block'; var x = q.X(j); tp.style.left = (x + 14 + tp.offsetWidth > q.W ? x - tp.offsetWidth - 14 : x + 14) + 'px'; tp.style.top = '16px'; host.querySelector('.cross').innerHTML = '<line x1="' + x + '" x2="' + x + '" y1="16" y2="' + (236 - 34) + '" class="hair"/>'; }); host.addEventListener('mouseleave', function () { host.querySelector('.gr-tip').style.display = 'none'; host.querySelector('.cross').innerHTML = ''; }); }
    host._q = { L: L, R: R, W: W, n: n, vs: vs, X: X }; host.querySelector('.gr-in').innerHTML = '<svg class="gr" width="' + W + '" height="' + H + '">' + s + '<g class="cross"></g></svg>';
  }
  M.after.propio = function (m) {
    M.alSalir = function () { E.run = false; if (E.raf) { cancelAnimationFrame(E.raf); E.raf = null; } };
    var e = ent(m); if (!e || e.na) { return; }
    curva(e, e.curva.length - 1); if (E.pr[m.id]) { pintaPrueba(m); }
  };

  /* ---------------- Entrenar a la vista ---------------- */
  ACT.entrena = function () {
    var m = M.mod(); if (E.run) { return; }
    M.entrenaModelo(m, true); M.resetCiegas();
    var e = ent(m), n = e.curva.length - 1, ar = M.$$('#en-b i'), t0 = null;
    if (document.hidden || matchMedia('(prefers-reduced-motion: reduce)').matches) { M.pintaTab(true); M.toast('El modelo propio qued\u00f3 entrenado'); return; }
    E.run = true; M.$('#en-go').disabled = true; M.$('#en-t').textContent = 'Entrenando con ' + e.arts + ' ' + m.varios; ar.forEach(function (a) { a.className = 'no'; });
    (function paso(now) {
      if (!E.run || !M.$('#en-c')) { E.raf = null; return; }
      if (t0 == null && now) { t0 = now; } var r = now ? Math.min(n, (now - t0) / 5200 * n) : 0, k = Math.floor(r);
      curva(e, Math.min(r, n - 0.01)); ar.forEach(function (a, i) { if (i < k && a.className === 'no') { a.className = 'si nace'; } });
      M.$('#en-s').textContent = 'Ronda ' + k + ' de ' + n + '. En cada una corrige un poco de lo que m\u00e1s falla.';
      if (r >= n) { E.run = false; E.raf = null; M.pintaTab(true); M.toast('El modelo propio qued\u00f3 entrenado'); return; }
      E.raf = requestAnimationFrame(paso);
    })(0);
  };
  ACT.enModo = function (el) {
    var m = M.mod(), v = el.getAttribute('data-v'); m.observa = v === 'observa';
    m.metodos = M.TODOS.filter(function (k) { return k === 'prop' ? v !== 'apagado' : m.metodos.indexOf(k) >= 0; });
    M.recalc(m); M.resetCiegas(); M.pintaTab(true);
  };
  ON.enCada = function (el) { M.mod().cada = el.value; M.toast('El modelo propio se vuelve a entrenar: ' + el.value.toLowerCase()); };

  /* ---------------- Con mas o menos datos ---------------- */
  function error(m, anios, filtro) {
    var e = M.entrenar(m, 12, anios, filtro), s = 0, w = 0; if (e.na) { return null; }
    m.items.forEach(function (x) { if (x.y.length < M.N) { return; } var c = x.y.length - 12, p = e.predice(x.y.slice(Math.max(0, c - anios * 12), c), 12, x.grupo), r = x.y.slice(c); if (p.p) { r.forEach(function (v, i) { s += Math.abs(v - p.p[i]); w += v; }); } });
    return w ? s / w * 100 : null;
  }
  ACT.enPrueba = function (el) {
    var m = M.mod(), n = m.items.length, pr = E.pr[m.id] = { a: [], b: [], fin: false }, cola = [2, 3, 4, 5].map(function (a) { return ['a', a + ' a\u00f1os', a, null]; }).concat([[4, 'Una cuarta parte'], [2, 'La mitad'], [1, 'Todos']].map(function (q) { return ['b', q[1] + ' (' + Math.ceil(n / q[0]) + ')', 5, function (i) { return i % q[0] === 0; }]; }));
    el.disabled = true;
    (function sigue() {
      var c = cola.shift(); if (!c) { pr.fin = true; } else { pr[c[0]].push({ l: c[1], v: error(m, c[2], c[3]) }); }
      if (M.$('#en-p') && M.mod() === m) { pintaPrueba(m); } if (c) { setTimeout(sigue, 60); }
    })();
  };
  function pintaPrueba(m) {
    var pr = E.pr[m.id], b = M.$('#en-pb'); if (b) { b.disabled = !pr.fin; }
    M.$('#en-p').innerHTML = [['a', 'M\u00e1s a\u00f1os de historia'], ['b', 'M\u00e1s ' + m.varios]].map(function (q) {
      var f = pr[q[0]], con = f.filter(function (x) { return x.v != null; }), p = con[0], u = con[con.length - 1], d = p && u ? p.v - u.v : 0;
      var mj = con.slice().sort(function (a, b) { return a.v - b.v; })[0], lee = !pr.fin || con.length < 2 ? '' : u.v - mj.v > 0.3 && mj !== p ? 'Lo mejor fue con ' + mj.l.toLowerCase() + ': ' + M.num(mj.v, 1) + '. Con m\u00e1s, no mejora.' : d > 0.3 ? 'S\u00ed ayuda: baja el error de ' + M.num(p.v, 1) + ' a ' + M.num(u.v, 1) + '.' : d < -0.3 ? 'Aqu\u00ed no ayuda: el error pasa de ' + M.num(p.v, 1) + ' a ' + M.num(u.v, 1) + '.' : 'Casi no cambia.';
      return '<div><h5>' + q[1] + '</h5>' + M.barras(f.map(function (x) { return { l: x.l, v: x.v || 0, t: x.v == null ? 'No alcanza' : M.num(x.v, 1), color: 'var(--m-prop)' }; })) + '<p class="muted">' + lee + '</p></div>';
    }).join('');
  }
  M.redPropio = function () { var m = M.mod(), e = m && M.$('#en-c') && ent(m); if (e && !e.na && !E.run) { curva(e, e.curva.length - 1); } };
})();
