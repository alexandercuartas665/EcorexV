/* =====================================================================
   MAQUETA Pronosticos - FICHA de un articulo (como la hoja de vida de un
   equipo): escenario animado, medidores, grafico, calculo paso a paso,
   historia y "que pasa si".
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;
  var F = { x: null, m: null, tab: 'pron', foco: null };

  function med(l, v, u, d) { return '<div class="meter" style="animation-delay:' + d + 's"><div class="l">' + l + '</div><div class="v">' + v + (u ? '<small>' + u + '</small>' : '') + '</div></div>'; }
  function medidores() {
    var x = F.x, m = F.m, a;
    if (m.meters) { a = m.meters(x); }
    else if (m.id === 'inv') { a = [['Pr\u00f3xima venta', x.prox <= 1 ? 'Hoy o ma\u00f1ana' : 'En ' + x.prox, x.prox <= 1 ? '' : 'd\u00edas'], ['Alcanza para', x.cob > 365 ? 'M\u00e1s de 1' : M.num(x.cob), x.cob > 365 ? 'a\u00f1o' : 'd\u00edas'], ['Punto de pedido', M.num(x.pr), m.uni], ['Compra sugerida', M.num(x.sug), m.uni]]; }
    else if (m.id === 'pre') { a = [['Pr\u00f3ximo mes', M.num(x.p[0], 1), 'M'], ['A\u00f1o que viene', M.num(x.f12, 0), 'M'], ['Aprobado', M.num(x.aprob, 0), 'M'], ['Diferencia', M.pctTxt(x.desv), '']]; }
    else if (m.id === 'red') { a = [['Pr\u00f3ximo mes', M.corto(x.p[0]), 'personas'], ['Por publicaci\u00f3n', M.num(x.porPub), 'personas'], ['Publica al mes', x.pubs, 'veces'], ['Pr\u00f3ximo a\u00f1o', M.pctTxt(x.cambio), '']]; }
    else { a = [['Pr\u00f3ximo mes', M.num(x.p[0], 1), 'mil'], ['Capacidad', M.num(x.cap, 1), 'mil'], ['Turnos', x.turnos, ''], ['Faltar\u00eda fabricar', M.num(x.falta, 1), 'mil']]; }
    var ac = x.err == null ? null : Math.max(0, 100 - x.err), C = 2 * Math.PI * 22;
    return a.map(function (r, i) { return med(r[0], r[1], r[2], 0.15 + i * 0.07); }).join('') +
      '<div class="meter wide" style="animation-delay:.45s"><svg class="ring" viewBox="0 0 54 54"><circle class="bgc" cx="27" cy="27" r="22" fill="none" stroke-width="6"/><circle class="fgc" cx="27" cy="27" r="22" fill="none" stroke-width="6" stroke-linecap="round" transform="rotate(-90 27 27)" stroke-dasharray="' + C.toFixed(1) + '" stroke-dashoffset="' + (C * (1 - (ac || 0) / 100)).toFixed(1) + '" style="stroke:' + M.col(x.usa) + '"/></svg><div><div class="l">Acierto a ciegas</div><div class="v">' + (ac == null ? 'Sin dato' : M.num(ac, 0) + '%') + '</div><div class="muted" style="font-size:11.5px">' + M.met(x.usa).nombre + '</div></div></div>';
  }
  function si() {
    var x = F.x;
    if (F.m.k !== 'inv') { return ''; }
    return '<div class="quepasa"><div class="qp-t">' + I('sparkles', 14) + 'Qu\u00e9 pasa si</div><label>El proveedor tarda <b id="qp-l">' + (x.leadX || x.lead) + ' d\u00edas</b><input type="range" min="2" max="90" value="' + (x.leadX || x.lead) + '" data-on="input:qpLead"></label><label>Las ventas cambian <b id="qp-c">' + M.pctTxt(x.crecX || 0) + '</b><input type="range" min="-50" max="100" step="5" value="' + (x.crecX || 0) + '" data-on="input:qpCrec"></label><button class="cd-link" data-act="qpReset">Volver a lo real</button></div>';
  }
  function izq() {
    var x = F.x, m = F.m;
    return '<div class="stage-hero" style="height:210px;--acc-bg:var(--t-' + m.tone + '-bg)">' + M.art(m.id, m.tone, 'ill') + '</div><div class="stage-meters" id="fi-med">' + medidores() + '</div><div id="fi-si">' + si() + '</div>';
  }
  function cab() {
    var x = F.x, m = F.m, T = [['pron', 'activity', 'Pron\u00f3stico'], ['calc', 'calc', 'C\u00f3mo se calcul\u00f3'], ['hist', 'history', 'Historia']]; if (m.k === 'inv') { T.push(['prox', 'clock', 'Pr\u00f3xima venta']); } if (m.tab) { T.splice(1, 0, m.tab); }
    var chips = m.k === 'inv' ? [[I('mappin'), x.bod], [I('building'), x.prov], [I('clock'), 'Entrega en ' + x.lead + ' d\u00edas'], [I('tag'), M.imp(x)]].concat((m.chips ? m.chips(x) : []).map(function (c) { return [I(c[0]), c[1]]; })) : [[I('tag'), x.grupo]].concat(m.id === 'red' ? [[I('clock'), 'Mejor momento: ' + x.mejor]] : []);
    return '<div class="f-top"><span class="code">' + x.code + '</span><span class="muted">' + x.grupo + '</span><span class="cd-spacer"></span><button class="modal-x" data-act="closeModal" title="Cerrar (Esc)">\u00d7</button></div><div class="f-title">' + h(x.name) + ' <span id="fi-sem">' + M.semPill(x.sem) + '</span></div><div class="f-meta">' + chips.map(function (c) { return '<span class="chip">' + c[0] + h(c[1]) + '</span>'; }).join('') + '</div><div class="f-tabs">' + T.map(function (t) { return '<button class="f-tab ' + (F.tab === t[0] ? 'on' : '') + '" data-act="fiTab" data-t="' + t[0] + '">' + I(t[1]) + t[2] + '</button>'; }).join('') + '</div>';
  }
  var TOPE = 8;
  // los mejores primero; los que no aplican, al final
  function orden() { var x = F.x, e = function (k) { var r = x.fut[k], b = x.bt.r[k]; return !r || !r.p ? 1e9 : b && b.err != null ? b.err : 1e6; }; return (x.fut.mez ? ['mez'] : []).concat(M.METODOS.map(function (q) { return q.id; }).sort(function (a, b) { return e(a) - e(b); })); }
  function enMezcla(k) { return F.x.fut.mez && F.x.fut.mez.ids.indexOf(k) >= 0; }
  function aLaVista() { var o = orden(); return F.todos ? o : o.filter(function (k, i) { return i < TOPE || k === F.x.usa || enMezcla(k); }); }
  ACT.fiTodos = function () { F.todos = !F.todos; pinta(); };
  function metodosLista() {
    var x = F.x;
    return '<div class="fm">' + aLaVista().map(M.met).map(function (q) {
      var r = x.fut[q.id], b = x.bt.r[q.id] || {}, na = !r || !r.p;
      return '<button class="fm-i ' + (x.usa === q.id ? 'on' : '') + (na ? ' na' : '') + '" data-act="fiMet" data-k="' + q.id + '" ' + (na ? 'disabled' : '') + '><i style="background:' + M.bg(q.id) + '"></i><span class="n">' + q.corto + (x.bt.best === q.id ? ' <span class="pill t-green">Recomendado</span>' : enMezcla(q.id) ? ' <span class="pill t-slate">En la mezcla</span>' : '') + '<small>' + (na ? (r ? r.na : '') : r.par) + '</small></span><b>' + (na ? '' : M.errTxt(b.err)) + '</b></button>';
    }).join('') + '</div><button class="cd-link mt-mas" data-act="fiTodos">' + (F.todos ? 'Ver solo los mejores' : 'Ver los ' + M.METODOS.length + ' m\u00e9todos') + '</button>';
  }
  function cuerpo() {
    var x = F.x, m = F.m;
    if (F.tab === 'pron') { return '<div><div id="fi-g"></div><div class="pie-g">Se usa la mezcla. Toca un m\u00e9todo para usar solo ese en este ' + m.uno + '. El porcentaje es su error en la simulaci\u00f3n a ciegas.</div></div>' + metodosLista(); }
    if (m.tab && F.tab === m.tab[0]) { return m.tab[3](x); }
    if (F.tab === 'prox') { return M.proxVenta(x); }
    if (F.tab === 'calc') {
      var ps;
      if (m.k === 'inv') {
        var lead = x.leadX || x.lead;
        ps = [['Se vende al mes', M.num(x.p[0] * (1 + (x.crecX || 0) / 100), 0) + ' und', M.met(x.usa).nombre], ['Se vender\u00eda mientras llega el pedido', M.num(x.dEnt, 0) + ' und', lead + ' d\u00edas de entrega'], ['Reserva por si se vende m\u00e1s', M.num(x.res, 0) + ' und', M.imp(x) + ': ' + M.NIV[x.abc] + '% de las veces sin agotarse'], ['Punto de pedido', M.num(x.pr) + ' und', 'Lo anterior, sumado'], ['Hay disponible', M.num(x.disp) + ' und', x.lleg ? M.num(x.stock) + ' en bodega y ' + M.num(x.lleg) + ' en camino' : 'Todo en bodega'], ['Compra sugerida', M.num(x.sug) + ' und', x.sug ? 'Para llegar al punto de pedido y cubrir un mes m\u00e1s' : 'Lo disponible supera el punto de pedido']]; if (m.pasos) { m.pasos(x, ps); }
      } else if (m.id === 'pre') { ps = [['\u00daltimo a\u00f1o', m.fmt(x.r12), 'Suma de los 12 meses reales'], ['Pr\u00f3ximo a\u00f1o', m.fmt(x.f12), M.met(x.usa).nombre], ['Presupuesto aprobado', m.fmt(x.aprob), 'Lo carg\u00f3 Finanzas'], ['Diferencia', M.pctTxt(x.desv), x.sem[1]]]; }
      else if (m.id === 'red') { ps = [['Alcance del pr\u00f3ximo mes', M.num(x.p[0]), M.met(x.usa).nombre], ['Publicaciones al mes', x.pubs, 'Promedio de los \u00faltimos 3 meses'], ['Alcance por publicaci\u00f3n', M.num(x.porPub), 'Lo primero, dividido en lo segundo'], ['Contra los \u00faltimos 3 meses', M.pctTxt(x.vs), x.sem[1]]]; }
      else { ps = [['Demanda del pr\u00f3ximo mes', m.fmt(x.p[0]) + ' mil', M.met(x.usa).nombre], ['Capacidad de la l\u00ednea', m.fmt(x.cap) + ' mil', 'Un mes con los turnos actuales'], ['Uso previsto', M.num(x.uso) + '%', 'Demanda sobre capacidad'], ['Turnos sugeridos', x.turnos, x.sem[1]]]; }
      return '<div class="pasos">' + ps.map(function (p, i) { return '<div class="paso ' + (i === ps.length - 1 ? 'fin' : '') + '" style="animation-delay:' + i * 70 + 'ms"><span class="pn">' + (i + 1) + '</span><div><div class="pl">' + p[0] + '</div><div class="ps">' + p[2] + '</div></div><b>' + p[1] + '</b></div>'; }).join('') + '</div>';
    }
    var an = {}, off = M.N - x.y.length; x.y.forEach(function (v, i) { var g = i + off; (an[M.mesA(g)] = an[M.mesA(g)] || [])[M.mesK(g)] = v; });
    var mx = Math.max.apply(null, x.y);
    return '<div><table class="calor"><thead><tr><th></th>' + M.MES3.map(function (q) { return '<th>' + q + '</th>'; }).join('') + '</tr></thead><tbody>' + Object.keys(an).map(function (a) { var r = '<tr><th>' + a + '</th>'; for (var k = 0; k < 12; k++) { var v = an[a][k]; r += v == null ? '<td></td>' : '<td style="--k:' + Math.round(v / mx * 70) + '%" class="' + (v === 0 ? 'cero' : '') + '" title="' + M.MESES_L[k] + ' ' + a + ': ' + m.fmt(v) + '">' + (v >= 10000 ? M.corto(v).replace(' mil', 'k') : M.num(v, m.id === 'pre' ? 0 : 0)) + '</td>'; } return r + '</tr>'; }).join('') + '</tbody></table><div class="pie-g">' + m.mide + ' por mes. Entre m\u00e1s oscuro, m\u00e1s alto.</div></div>';
  }
  function graf() {
    var x = F.x, m = F.m, n = M.N, off = n - x.y.length; if (F.tab !== 'pron') { return; }
    var real = x.y.map(function (v, i) { return [i + off, v]; }), u = [n - 1, x.y[x.y.length - 1]];
    var ser = aLaVista().map(M.met).filter(function (q) { return x.fut[q.id] && x.fut[q.id].p && q.id !== x.usa; }).map(function (q) { return { id: q.id, name: q.corto, color: M.col(q.id), w: 1.5, op: 0.28, noTip: true, pts: [u].concat(x.fut[q.id].p.map(function (v, i) { return [n + i, v]; })) }; });
    ser.push({ name: 'Real', color: 'var(--ink)', w: 2, pts: real });
    ser.push({ name: M.met(x.usa).corto, color: M.col(x.usa), w: 3, fin: true, draw: true, pts: [u].concat(x.p.map(function (v, i) { return [n + i, v]; })) });
    M.chart(M.$('#fi-g'), { h: 310, i0: Math.max(off, n - 36), i1: n + 11, series: ser, fondo: [n - 1, n + 11], band: [[n - 1, u[1], u[1]]].concat(x.p.map(function (v, i) { var b = x.mae * 1.6; return [n + i, Math.max(0, v - b), v + b]; })), bandColor: M.col(x.usa), fmt: m.fmt });
  }
  function pinta() { M.$('#fi-cab').innerHTML = cab(); M.$('#fi-cuerpo').innerHTML = cuerpo(); graf(); }
  function vivo() { M.calcItem(F.m, F.x); M.$('#fi-med').innerHTML = medidores(); M.$('#fi-sem').innerHTML = M.semPill(F.x.sem); if (F.tab === 'calc' || (F.m.tab && F.tab === F.m.tab[0])) { M.$('#fi-cuerpo').innerHTML = cuerpo(); } M.$('#fi-med').classList.add('quieto'); }

  ACT.item = function (el) {
    var m = M.mod(), x = m.items.filter(function (z) { return z.id === el.getAttribute('data-id'); })[0]; if (!x) { return; }
    F = { x: x, m: m, tab: 'pron' };
    M.modal('<div class="ficha-wrap"><div class="stage">' + izq() + '</div><div class="f-main"><div class="f-head" id="fi-cab"></div><div class="f-body" id="fi-cuerpo"></div></div></div>', 'ficha', function () { x.leadX = null; x.crecX = null; M.calcItem(m, x); if (M.S.tab === 'datos') { M.pintaTab(true); } });
    pinta();
  };
  ACT.fiTab = function (el) { F.tab = el.getAttribute('data-t'); pinta(); };
  ACT.fiMet = function (el) { var k = el.getAttribute('data-k'); F.x.sel = k === F.x.bt.best ? null : k; M.calcItem(F.m, F.x); pinta(); M.$('#fi-med').innerHTML = medidores(); };
  ON.qpLead = function (el) { F.x.leadX = +el.value; M.$('#qp-l').textContent = el.value + ' d\u00edas'; vivo(); };
  ON.qpCrec = function (el) { F.x.crecX = +el.value; M.$('#qp-c').textContent = M.pctTxt(+el.value); vivo(); };
  ACT.qpReset = function () { F.x.leadX = null; F.x.crecX = null; M.$('#fi-si').innerHTML = si(); vivo(); };
  M.redFicha = function () { if (M.$('#fi-g')) { graf(); } };
})();
