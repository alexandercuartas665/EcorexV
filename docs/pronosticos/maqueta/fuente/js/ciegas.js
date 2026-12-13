/* =====================================================================
   MAQUETA Pronosticos - SIMULACION A CIEGAS: se esconde el ultimo tramo de
   la historia, cada metodo lo adivina y luego se revela lo que paso.
   La cortina se arrastra: cambia cuantos meses se esconden.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON, S = M.S;
  var C = { m: null, item: 'tot', anios: 5, oculto: 12, rev: 0, zoom: 0, play: false, foco: null, tabla: false, b: null, raf: null };

  function serie() { return C.item === 'tot' ? C.m.tot : C.m.items.filter(function (x) { return x.id === C.item; })[0]; }
  function calc(rapido) { var x = serie(), oc = Math.min(C.oculto, x.y.length - 8), e = M.ctx(C.m, oc, C.anios, rapido); C.x = x; C.b = M.ciegas(x.y, C.anios, oc, C.m.metodos, e && e.para(C.item === 'tot' ? '*' : x.grupo, M.N - oc)); M.mezclaCiegas(C.m, x, C.item === 'tot' ? '*' : x.grupo, C.b, rapido); C.ids = M.lista(C.m).filter(function (k) { return C.b.r[k] && C.b.r[k].p; }); C.rev = 0; C.zoom = 0; C.play = false; ordena(); }
  var CH = 6, PQ = 8,  POD = 10;
  // orden estable mientras se revela: por los que mas ganan en el modelo, y al final por el error
  function ordena() { C.ord = rank().filter(function (q) { return !q.na; }).map(function (q) { return q.k; }); }
  function vis(n) { return S.verM ? C.ids : C.ord.slice(0, n); }
  function nOc() { return C.b.real.length; }
  function rank() {
    var n = Math.floor(C.rev);
    return M.lista(C.m).map(function (k) { var r = C.b.r[k], e = r && r.p && n > 0 ? M.error(C.b.real, r.p, n) : null; return { k: k, na: !(r && r.p), why: r && r.na, e: e ? e.err : null, s: e ? e.sesgo : null }; })
      .sort(function (a, b) { return (a.na - b.na) || ((a.e == null ? 999 : a.e) - (b.e == null ? 999 : b.e)) || ((b.k === 'mez') - (a.k === 'mez')) || ((C.m.ganan[b.k] || 0) - (C.m.ganan[a.k] || 0)); });
  }

  M.tabs.ciegas = function (m) {
    if (C.m !== m) { C.m = m; C.item = m.total ? 'tot' : m.items[0].id; C.anios = m.anios; C.oculto = m.oculto; C.foco = null; calc(); }
    return '<div class="ci"><div class="cd-toolbar ci-bar"><label class="ci-f">Ver <select class="in" data-on="change:ciItem">' + (m.total ? '<option value="tot">Todos los ' + m.varios + '</option>' : '') + m.items.map(function (x) { return '<option value="' + x.id + '" ' + (C.item === x.id ? 'selected' : '') + '>' + h(x.name) + (m.id === 'red' ? ' en ' + x.grupo : '') + '</option>'; }).join('') + '</select></label>' +
      '<label class="ci-f">Aprende con <span class="seg">' + [2, 3, 4, 5].map(function (a) { return '<button class="' + (C.anios === a ? 'on' : '') + '" data-act="ciAn" data-a="' + a + '">' + a + ' a\u00f1os</button>'; }).join('') + '</span></label>' +
      '<label class="ci-f">Esconde <span class="seg">' + [6, 12, 18].map(function (a) { return '<button class="' + (C.oculto === a ? 'on' : '') + '" data-act="ciOc" data-a="' + a + '">' + (a === 12 ? '1 a\u00f1o' : a + ' meses') + '</button>'; }).join('') + '</span></label><span class="cd-spacer"></span><button class="btn btn-sm" data-act="ciRe" id="ci-re">' + I('repeat') + 'Esconder otra vez</button><button class="btn btn-primary btn-sm" data-act="ciPlay" id="ci-play"></button></div>' +
      '<div class="ci-g"><section class="caja-s"><div class="ci-leg" id="ci-leg"></div><div id="ci-host"><div id="ci-ch"></div><div id="ci-mango" title="Arrastra para esconder m\u00e1s o menos meses"><span>' + I('eye', 14) + '</span></div><div id="ci-cart"></div></div></section>' +
      '<section class="caja-s"><div class="cs-h"><h4>Qui\u00e9n acert\u00f3 m\u00e1s</h4></div><p class="muted" id="ci-sub"></p><div class="podio" id="podio" style="height:' + (S.verM ? M.lista(m).length : Math.min(POD, M.lista(m).length)) * 46 + 'px">' + M.lista(m).map(function (k) { return '<button class="pod" data-k="' + k + '" data-act="ciFoco" style="--c:' + M.col(k) + ';--b:' + M.bg(k) + ';transform:translateY(' + M.lista(m).indexOf(k) * 46 + 'px)"><span class="pos"></span><i></i><b>' + M.met(k).corto + '</b><span class="pb"><em></em></span><span class="pe"></span></button>'; }).join('') + '</div>' + M.masMet(m.metodos.length, POD) + '</section></div>' +
      '<div id="ci-vere"></div>' +
      '<div class="sub-h"><h4>M\u00e9todo por m\u00e9todo</h4><span class="cd-spacer"></span>' + M.masMet(m.metodos.length, PQ) + '<button class="cd-tbtn ' + (C.tabla ? 'on' : '') + '" data-act="ciTabla">' + I('table') + 'Ver mes a mes</button></div><div id="ci-tab"></div><div class="peq" id="peq"></div></div>';
  };
  M.after.ciegas = function () {
    M.alSalir = function () { C.play = false; if (C.raf) { cancelAnimationFrame(C.raf); C.raf = null; } };
    mango(); todo();
  };
  function todo() { if (C.rev >= nOc() || C.rev === 0) { ordena(); } dibuja(); podio(); pequenos(); tabla(); vere(); botones(); }
  function botones() {
    var b = M.$('#ci-play'), fin = C.rev >= nOc();
    b.innerHTML = C.play ? I('pause') + 'Pausar' : fin ? I('check') + 'Revelado' : I('eye') + (C.rev > 0 ? 'Seguir revelando' : 'Revelar lo que pas\u00f3'); b.disabled = fin;
    M.$('#ci-re').disabled = C.rev === 0;
  }
  function tituloOc() { var n = nOc(); return n === 12 ? 'A\u00f1o oculto' : n + ' meses ocultos'; }

  function dibuja() {
    var x = C.x, b = C.b, off = M.N - x.y.length, cut = b.cut + off, n = nOc(), rev = C.rev, ini = b.ini + off, i0 = ini + (Math.max(ini, cut - 12) - ini) * C.zoom, real = [], i, ids = C.ids, lid = rev >= 1 ? rank()[0].k : null, foco = C.foco || lid;
    for (i = ini; i < cut; i++) { real.push([i, x.y[i - off]]); }
    var u = real[real.length - 1], ent = Math.floor(rev);
    for (i = 0; i < ent; i++) { real.push([cut + i, b.real[i]]); }
    if (rev > ent && ent < n) { var a = ent ? b.real[ent - 1] : u[1], fr = rev - ent; real.push([cut - 1 + ent + fr, a + (b.real[ent] - a) * fr]); }
    var mx = Math.max.apply(null, x.y.slice(b.ini)); ids.forEach(function (k) { mx = Math.max(mx, Math.min(mx * 1.5, Math.max.apply(null, b.r[k].p))); });
    var vs = vis(CH), gris = ids.filter(function (k) { return vs.indexOf(k) < 0 && k !== foco; });
    var ser = gris.map(function (k) { return { name: '', color: 'var(--ink-3)', w: 1.2, op: 0.3, noTip: true, pts: [u].concat(b.r[k].p.map(function (v, j) { return [cut + j, v]; })) }; }).concat(vs.filter(function (k) { return k !== foco; }).concat(foco && ids.indexOf(foco) >= 0 ? [foco] : []).map(function (k) { return { name: M.met(k).corto, color: M.col(k), dash: M.dash(k), w: k === foco ? 3.5 : 2, op: foco && k !== foco ? 0.32 : 0.9, pts: [u].concat(b.r[k].p.map(function (v, j) { return [cut + j, v]; })) }; }));
    ser.push({ name: 'Real', color: 'var(--ink)', w: 2.5, pts: real, fin: rev > 0 });
    var g = M.chart(M.$('#ci-ch'), { h: window.innerWidth > 1280 ? 470 : 350, i0: i0, i1: M.N - 1, series: ser, veil: rev < n ? { from: cut - 1 + rev } : null, corte: cut - 1, fmt: C.m.fmt, max: mx, autoMin: true });
    var mg = M.$('#ci-mango'), px = g.X(cut - 1); mg.style.left = px + 'px'; mg.style.top = (g.T - 4) + 'px'; mg.style.height = (g.H - g.B - g.T + 4) + 'px'; mg.style.display = rev > 0 ? 'none' : '';
    var ct = M.$('#ci-cart'), vx = g.X(cut - 1 + rev), vw = g.W - g.R - vx;
    ct.style.display = rev < n - 0.4 && vw > 96 ? '' : 'none'; ct.style.left = (vx + vw / 2) + 'px'; ct.innerHTML = '<b>' + tituloOc() + '</b>Sin revelar';
    M.$('#ci-leg').innerHTML = '<span><i style="background:var(--ink)"></i>Real</span>' + vs.map(function (k) { return '<button data-act="ciFoco" data-k="' + k + '" class="' + (C.foco === k ? 'on' : '') + '"><i style="background:' + M.bg(k) + '"></i>' + M.met(k).corto + '</button>'; }).join('') + (gris.length ? '<button data-act="verM"><i style="background:var(--ink-3);opacity:.45"></i>' + gris.length + ' m\u00e1s, en gris</button>' : '');
  }
  function podio() {
    var r = rank(), n = Math.floor(C.rev), tot = nOc(), mx = Math.max.apply(null, r.map(function (q) { return q.e || 0; }).concat([1]));
    M.$('#ci-sub').textContent = n === 0 ? 'Pulsa "Revelar lo que pas\u00f3" para comparar.' : n < tot ? 'Con ' + n + (n === 1 ? ' mes revelado de ' : ' meses revelados de ') + tot : 'De cada 100 reales, en cu\u00e1ntas se equivoc\u00f3';
    r.forEach(function (q, i) {
      var el = M.$('.pod[data-k="' + q.k + '"]'); if (!el) { return; }
      el.style.transform = 'translateY(' + i * 46 + 'px)'; el.classList.toggle('lider', i === 0 && q.e != null); el.classList.toggle('na', q.na); el.classList.toggle('on', C.foco === q.k);
      el.querySelector('.pos').textContent = q.e == null ? '' : i + 1; el.querySelector('em').style.width = (q.e == null ? 0 : Math.max(2, q.e / mx * 100)) + '%'; el.querySelector('.pe').textContent = q.na ? 'No aplica' : q.e == null ? '?' : M.num(q.e, 1) + '%'; el.title = q.na ? q.why || '' : M.met(q.k).explica;
    });
  }
  function vere() {
    var box = M.$('#ci-vere'); if (C.rev < nOc()) { box.innerHTML = ''; return; }
    var r = rank().filter(function (q) { return !q.na && q.e != null; }), g = r[0], p = r[r.length - 1], sn = r.filter(function (q) { return q.k === 'sn'; })[0];
    var txt = (r[1] && r[1].e - g.e < 0.2 ? 'Por muy poco: casi empata con ' + M.met(r[1].k).corto + '. ' : '') + 'Se equivoc\u00f3 en ' + M.num(g.e, 1) + ' de cada 100 y ' + (Math.abs(g.s) < 2 ? 'no se inclin\u00f3 hacia ning\u00fan lado' : g.s > 0 ? 'tiende a pasarse un ' + M.num(g.s, 1) + '%' : 'tiende a quedarse corto un ' + M.num(-g.s, 1) + '%') + '. El peor fue ' + M.met(p.k).corto + ', con ' + M.num(p.e, 1) + '.' + (sn && g.k !== 'sn' ? ' Copiar el a\u00f1o pasado habr\u00eda fallado en ' + M.num(sn.e, 1) + '.' : g.k === 'sn' ? ' Ning\u00fan m\u00e9todo le gan\u00f3 a copiar el a\u00f1o pasado.' : '');
    box.innerHTML = '<div class="vere" style="--c:' + M.col(g.k) + '"><span class="copa">' + I('check', 20) + '</span><div><b>' + (C.item === 'tot' ? 'En el total, gan\u00f3 ' : 'Gan\u00f3 ') + M.met(g.k).nombre + '</b><p>' + txt + '</p></div><span class="cd-spacer"></span><button class="btn btn-sm" data-act="irRes">' + I('chart') + 'Ver resultados</button></div>';
  }
  function pequenos() {
    var x = C.x, b = C.b, off = M.N - x.y.length, cut = b.cut + off, n = Math.floor(C.rev), r = rank(), pos = {}; r.forEach(function (q, i) { pos[q.k] = { i: i, e: q.e }; });
    M.$('#peq').innerHTML = (S.verM ? C.ord.concat(M.lista(C.m).filter(function (k) { return C.ord.indexOf(k) < 0; })) : C.ord.slice(0, PQ)).map(function (k) {
      var q = b.r[k], na = !(q && q.p);
      return '<button class="pq ' + (C.foco === k ? 'on' : '') + '" data-act="ciFoco" data-k="' + k + '"><div class="pq-h"><i style="background:' + M.bg(k) + '"></i><b>' + M.met(k).corto + '</b>' + (n >= nOc() && pos[k].i === 0 ? '<span class="pill t-green">Mejor</span>' : '') + '<span class="cd-spacer"></span><span class="pe">' + (na ? '' : pos[k].e == null ? '' : M.num(pos[k].e, 1) + '%') + '</span></div>' + (na ? '<div class="pq-na">No aplica. ' + (q ? q.na : '') + '.</div>' : '<div class="pq-c" data-pq="' + k + '"></div><div class="pq-f">' + q.par + '</div>') + '</button>';
    }).join('');
    var i0 = Math.max(off, cut - 24), mx = Math.max.apply(null, x.y.slice(i0 - off)) * 1.25, mn = Math.min.apply(null, x.y.slice(i0 - off)); mn = mn > mx * 0.35 ? mn * 0.85 : 0;
    M.$$('[data-pq]').forEach(function (el) {
      var k = el.getAttribute('data-pq'), W = el.clientWidth, H = 92, X = function (i) { return 2 + (i - i0) / (M.N - 1 - i0) * (W - 4); }, Y = function (v) { return H - 4 - Math.max(0, Math.min(v, mx) - mn) / (mx - mn) * (H - 8); };
      var d = function (a) { return a.map(function (p, i) { return (i ? 'L' : 'M') + X(p[0]).toFixed(1) + ' ' + Y(p[1]).toFixed(1); }).join(''); }, real = [];
      for (var i = i0; i < cut + n; i++) { real.push([i, x.y[i - off]]); }
      var pr = [[cut - 1, x.y[b.cut - 1]]].concat(b.r[k].p.map(function (v, j) { return [cut + j, v]; })), ar = '';
      if (n > 1) { var up = [], dn = []; for (var j = 0; j < n; j++) { up.push([cut + j, b.real[j]]); dn.unshift([cut + j, b.r[k].p[j]]); } ar = '<path d="' + d(up) + 'L' + d(dn).slice(1) + 'Z" style="fill:' + M.col(k) + '" opacity=".2"/>'; }
      el.innerHTML = '<svg width="' + W + '" height="' + H + '"><rect x="' + X(cut - 1) + '" y="0" width="' + (W - X(cut - 1)) + '" height="' + H + '" class="fondo" rx="5"/>' + ar + '<path d="' + d(real) + '" fill="none" stroke="var(--ink)" stroke-width="1.6" stroke-linejoin="round"/><path d="' + d(pr) + '" fill="none" style="stroke:' + M.col(k) + '" stroke-width="2.4" stroke-linejoin="round" stroke-linecap="round"' + (M.dash(k) ? ' stroke-dasharray="' + M.dash(k) + '"' : '') + '/></svg>';
    });
  }
  function tabla() {
    var t = M.$('#ci-tab'); if (!C.tabla) { t.innerHTML = ''; return; }
    var b = C.b, off = M.N - C.x.y.length, n = Math.floor(C.rev), cols = vis(PQ);
    t.innerHTML = '<div class="grid-wrap" style="max-height:420px;margin-bottom:14px"><table class="cd-grid"><thead><tr><th>Mes</th><th class="num">Real</th>' + cols.map(function (k) { return '<th class="num">' + M.met(k).corto + '</th>'; }).join('') + '</tr></thead><tbody>' + b.real.map(function (v, i) {
      var ver = i < n, best = null; if (ver) { cols.forEach(function (k) { if (best == null || Math.abs(b.r[k].p[i] - v) < Math.abs(b.r[best].p[i] - v)) { best = k; } }); }
      return '<tr><td>' + M.mes(b.cut + off + i, true) + '</td><td class="num"><b>' + (ver ? C.m.fmt(v) : '<span class="muted">Oculto</span>') + '</b></td>' + cols.map(function (k) { return '<td class="num ' + (best === k ? 'cerca' : '') + '">' + C.m.fmt(b.r[k].p[i]) + '</td>'; }).join('') + '</tr>';
    }).join('') + '</tbody></table></div>' + (n ? '<div class="pie-g" style="margin:-6px 0 14px">En verde, el que m\u00e1s se acerc\u00f3 cada mes.</div>' : '');
  }

  /* ---------------- Revelar ---------------- */
  function anima() {
    var t0 = performance.now(), r0 = C.rev, n = nOc(), ult = Math.floor(r0), DUR = 560, ZT = C.zoom < 1 ? 900 : 0;
    function paso(now) {
      if (!C.play || !M.$('#ci-ch')) { C.raf = null; return; }
      if (ZT) { var z = Math.max(0, Math.min(1, (now - t0) / ZT)); C.zoom = z * z * (3 - 2 * z); }
      C.rev = Math.min(n, r0 + Math.max(0, now - t0 - ZT) / DUR); dibuja();
      if (Math.floor(C.rev) !== ult) { ult = Math.floor(C.rev); podio(); pequenos(); if (C.tabla) { tabla(); } }
      if (C.rev >= n) { C.play = false; C.raf = null; todo(); return; }
      C.raf = requestAnimationFrame(paso);
    }
    C.raf = requestAnimationFrame(paso);
  }
  ACT.ciPlay = function () {
    C.play = !C.play; C.foco = null;
    if (C.play) { if (document.hidden || matchMedia('(prefers-reduced-motion: reduce)').matches) { C.rev = nOc(); C.zoom = 1; C.play = false; todo(); return; } anima(); }
    botones();
  };
  ACT.ciRe = function () { C.play = false; C.rev = 0; C.zoom = 0; todo(); };
  ACT.ciFoco = function (el) { var k = el.getAttribute('data-k'); if (el.classList.contains('na')) { return; } C.foco = C.foco === k ? null : k; dibuja(); podio(); M.$$('.pq').forEach(function (q) { q.classList.toggle('on', q.getAttribute('data-k') === C.foco); }); };
  ACT.ciTabla = function (el) { C.tabla = !C.tabla; el.classList.toggle('on', C.tabla); tabla(); };
  ACT.ciAn = function (el) { C.anios = +el.getAttribute('data-a'); calc(); M.pintaTab(); };
  ACT.ciOc = function (el) { C.oculto = +el.getAttribute('data-a'); calc(); M.pintaTab(); };
  ON.ciItem = function (el) { C.item = el.value; C.foco = null; calc(); M.pintaTab(); };
  ACT.irRes = function () { M.irTab('resultados'); };
  function mango() {
    var mg = M.$('#ci-mango');
    mg.addEventListener('pointerdown', function (e) {
      e.preventDefault(); mg.setPointerCapture(e.pointerId); mg.classList.add('arr');
      var mv = function (ev) {
        var g = M.$('#ci-ch')._g, off = M.N - C.x.y.length, r = M.$('#ci-host').getBoundingClientRect(), i = Math.round(g.o.i0 + (ev.clientX - r.left - g.L) / (g.W - g.L - g.R) * (g.o.i1 - g.o.i0)) + 1;
        var o = Math.max(3, Math.min(24, M.N - i, C.x.y.length - 14)); if (o !== C.oculto) { C.oculto = o; calc(true); dibuja(); pequenos(); podio(); M.$$('[data-act=ciOc]').forEach(function (b) { b.classList.toggle('on', +b.getAttribute('data-a') === o); }); }
      };
      var up = function () { mg.classList.remove('arr'); mg.removeEventListener('pointermove', mv); mg.removeEventListener('pointerup', up); calc(); M.pintaTab(true); };
      mg.addEventListener('pointermove', mv); mg.addEventListener('pointerup', up);
    });
  }
  M.redCiegas = function () { if (M.$('#ci-ch')) { dibuja(); pequenos(); } };
  M.resetCiegas = function () { C.m = null; };
})();
