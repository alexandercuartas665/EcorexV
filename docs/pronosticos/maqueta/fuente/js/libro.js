/* =====================================================================
   MAQUETA Pronosticos - RESULTADOS: libro de indicadores del modelo
   (mismo lenguaje de Libros: hojas, tarjetas de indicador y graficos).
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT;
  var hoja = 'resumen';
  function w(t, cuerpo, sp, nota) { return '<div class="aw" style="grid-column:span ' + (sp || 1) + '"><div class="aw-h">' + t + '</div>' + cuerpo + (nota ? '<div class="pie-g">' + nota + '</div>' : '') + '</div>'; }
  function kpi(ico, tone, v, l, d, good) { return '<div class="aw"><div class="aw-k"><span class="aw-i t-' + tone + '">' + I(ico, 20) + '</span>' + (d ? '<span class="pill t-' + (good ? 'green' : 'rose') + '">' + d + '</span>' : '') + '</div><div class="aw-v">' + v + '</div><div class="aw-l">' + l + '</div></div>'; }
  function sumF(m) { var a = [0, 0]; m.items.forEach(function (x) { a[0] += x.r12; a[1] += x.f12; }); return a; }

  function resumen(m) {
    var out = '', sn = M.errMetodo(m, 'sn'), s = sumF(m), rosa = m.items.filter(function (x) { return x.sem[0] === 'rose'; });
    out += kpi('gauge', 'blue', M.num(m.errProm, 1) + '%', 'Error a ciegas.' + (sn ? ' Copiar el a\u00f1o pasado dar\u00eda ' + M.num(sn, 1) + '%' : ''), sn && sn > m.errProm ? M.num(sn - m.errProm, 1) + ' puntos mejor' : '', true);
    if (m.id === 'pre') {
      var ing = m.items.filter(function (x) { return x.grupo === 'Ingreso'; }), gas = m.items.filter(function (x) { return x.grupo === 'Gasto'; }), f = function (a, k) { return a.reduce(function (q, x) { return q + x[k]; }, 0); };
      out += kpi('up', 'green', '$ ' + M.num(f(ing, 'f12')) + ' M', 'Ingresos previstos para 12 meses', M.pctTxt((f(ing, 'f12') / f(ing, 'r12') - 1) * 100), f(ing, 'f12') >= f(ing, 'r12'));
      out += kpi('down', 'amber', '$ ' + M.num(f(gas, 'f12')) + ' M', 'Gastos previstos para 12 meses', M.pctTxt((f(gas, 'f12') / f(gas, 'r12') - 1) * 100), f(gas, 'f12') <= f(gas, 'r12'));
    } else {
      out += kpi('activity', 'violet', M.corto(s[1]), { inv: 'Unidades que se vender\u00edan en 12 meses', red: 'Personas alcanzadas en 12 meses', pro: 'Miles de unidades por fabricar en 12 meses' }[m.k || m.id], M.pctTxt((s[1] / s[0] - 1) * 100), s[1] >= s[0]);
      out += m.k === 'inv' ? kpi('dollar', 'amber', '$ ' + M.num(m.items.reduce(function (q, x) { return q + x.sug * x.costo; }, 0) / 1e6, 1) + ' M', 'Costo de toda la compra sugerida') : kpi('group', 'amber', m.items.length, m.varios + ' calculados');
    }
    out += kpi('alert', 'rose', rosa.length, { inv: 'Art\u00edculos por comprar ya', pre: 'Rubros fuera de lo aprobado', red: 'Formatos perdiendo alcance', pro: 'Productos sin capacidad' }[m.id] || m.rosaL);
    out += w(m.total ? 'Lo que pas\u00f3 y lo que viene' : m.items[0].name + ': lo que pas\u00f3 y lo que viene', '<div id="lb-g"></div>', 4, 'La franja muestra el rango probable: qu\u00e9 tan lejos puede quedar la realidad.');
    var ac = m.top || { inv: ['Compra m\u00e1s urgente', function (x) { return x.sug; }, function (x) { return M.num(x.sug) + ' und'; }], pre: ['Mayor diferencia con lo aprobado', function (x) { return Math.abs(x.desv); }, function (x) { return M.pctTxt(x.desv); }], red: ['Formatos que m\u00e1s crecer\u00edan', function (x) { return Math.max(0, x.cambio); }, function (x) { return M.pctTxt(x.cambio); }], pro: ['Productos m\u00e1s apretados', function (x) { return x.uso; }, function (x) { return M.num(x.uso) + '%'; }] }[m.k || m.id];
    var top = m.items.slice().sort(function (a, b) { return ac[1](b) - ac[1](a); }).slice(0, 7).filter(function (x, i) { return m.k !== 'inv' || i < 1 || ac[1](x) > 0; });
    out += w(ac[0], M.barras(top.map(function (x) { return { l: x.name + (m.id === 'red' ? ' en ' + x.grupo : ''), v: ac[1](x), t: ac[2](x) }; })), 2);
    var g = {}; m.items.forEach(function (x) { g[x.sem[1]] = g[x.sem[1]] || { n: 0, s: x.sem }; g[x.sem[1]].n++; });
    out += w('C\u00f3mo est\u00e1n los ' + m.varios, '<div class="sems">' + Object.keys(g).sort(function (a, b) { return g[a].s[2] - g[b].s[2]; }).map(function (k) { return '<button class="smf" data-act="verSem" data-s="' + k + '">' + M.semPill(g[k].s) + '<span class="life"><span class="bar"><i style="width:' + g[k].n / m.items.length * 100 + '%;background:var(--t-' + g[k].s[0] + ')"></i></span></span><b>' + g[k].n + '</b></button>'; }).join('') + '</div>', 2, 'Toca un estado para ver esos ' + m.varios + '.');
    if (m.libro) { out += m.libro(m, w); }
    return out;
  }
  function metodos(m) {
    var ids = M.lista(m), er = ids.map(function (k) { return { k: k, e: M.errMetodo(m, k), c: M.cuantos(m, k) }; }).filter(function (q) { return q.e != null; });
    var todos = er.filter(function (q) { return q.c >= m.items.length * 0.5; }).sort(function (a, b) { return a.e - b.e; }), po = er.filter(function (q) { return q.c < m.items.length * 0.5; });
    var out = w('Error de cada m\u00e9todo', M.barras(todos.map(function (q) { return { l: M.met(q.k).corto, v: q.e, t: M.num(q.e, 1) + '%', color: M.bg(q.k) }; })), 2, (po.length ? po.map(function (q) { return M.met(q.k).corto + ' (' + q.c + ')'; }).join(', ') + (po.length === 1 ? ' queda' : ' quedan') + ' aparte: solo ' + (po.length === 1 ? 'aplica' : 'aplican') + ' en los que pasan meses sin moverse. ' : '') + 'Entre m\u00e1s corta la barra, mejor.');
    out += w('En cu\u00e1ntas mezclas entra cada uno', M.barras(ids.filter(function (k) { return m.ganan[k]; }).sort(function (a, b) { return m.ganan[b] - m.ganan[a]; }).map(function (k) { return { l: M.met(k).corto, v: m.ganan[k], t: String(m.ganan[k]), color: M.bg(k) }; })), 2, 'Cada ' + m.uno + ' mezcla sus 3 mejores. Ninguno sirve para todos.');
    // mapa: error de cada metodo por grupo
    var gs = []; m.items.forEach(function (x) { if (gs.indexOf(x.grupo) < 0) { gs.push(x.grupo); } });
    var val = {}, mx = 0; ids.forEach(function (k) { gs.forEach(function (g) { var e = 0, s = 0; m.items.forEach(function (x) { var r = x.bt.r[k]; if (x.grupo === g && r && r.p && r.err != null) { var q = M.suma(x.bt.real, x.bt.real.length); e += r.err * q; s += q; } }); val[k + g] = s ? e / s : null; mx = Math.max(mx, Math.min(90, val[k + g] || 0)); }); });
    out += w('D\u00f3nde se equivoca cada m\u00e9todo', '<table class="calor err"><thead><tr><th></th>' + gs.map(function (g) { return '<th>' + g + '</th>'; }).join('') + '</tr></thead><tbody>' + ids.map(function (k) { return '<tr><th><span class="met"><i style="background:' + M.bg(k) + '"></i>' + M.met(k).corto + '</span></th>' + gs.map(function (g) { var v = val[k + g]; return v == null ? '<td class="na">No aplica</td>' : '<td style="--k:' + Math.round(Math.min(1, v / mx) * 72) + '%">' + M.num(v, 0) + '%</td>'; }).join('') + '</tr>'; }).join('') + '</tbody></table>', 4, 'Error a ciegas por ' + m.grupoL.toLowerCase() + '. Entre m\u00e1s claro, mejor.');
    return out;
  }
  M.tabs.resultados = function (m) {
    var hs = [['resumen', 'Resumen'], ['vs', M.HOJAS.vs[0]], ['metodos', 'M\u00e9todos']].concat(M.HOJAS.pasado[3](m) ? [['pasado', M.HOJAS.pasado[0]]] : []); if (!hs.some(function (q) { return q[0] === hoja; })) { hoja = 'resumen'; }
    return '<div class="an-tabs">' + hs.map(function (x) { return '<button class="an-tab ' + (hoja === x[0] ? 'on' : '') + '" data-act="hoja" data-x="' + x[0] + '">' + x[1] + '</button>'; }).join('') + '</div><div class="an-grid">' + (hoja === 'resumen' ? resumen(m) : hoja === 'metodos' ? metodos(m) : M.HOJAS[hoja][1](m, w, kpi)) + '</div>';
  };
  M.after.resultados = function (m) {
    if (M.HOJAS[hoja] && M.HOJAS[hoja][2]) { M.HOJAS[hoja][2](m); }
    var host = M.$('#lb-g'); if (!host) { return; }
    var x = m.total ? m.tot : m.items[0], n = M.N, off = n - x.y.length, p, b;
    if (m.total) { p = []; for (var i = 0; i < 12; i++) { p.push(m.items.reduce(function (s, q) { return s + q.p[i]; }, 0)); } var v = 0; m.items.forEach(function (q) { v += q.mae * q.mae * 1.57; }); b = Math.sqrt(v) * 1.8 + M.mean(p) * 0.03; }
    else { p = x.p; b = x.mae * 1.6; }
    var u = [n - 1, x.y[x.y.length - 1]], c = m.total ? 'var(--m-mm)' : M.col(x.usa);
    M.chart(host, { h: 280, i0: off, i1: n + 11, fondo: [n - 1, n + 11], bandColor: c, fmt: m.fmt, autoMin: true, band: [[n - 1, u[1], u[1]]].concat(p.map(function (q, i) { var e = b * (0.6 + i * 0.05); return [n + i, Math.max(0, q - e), q + e]; })), series: [{ name: 'Real', color: 'var(--ink)', w: 2, pts: x.y.map(function (q, i) { return [i + off, q]; }) }, { name: 'Pron\u00f3stico', color: c, w: 3, fin: true, draw: true, pts: [u].concat(p.map(function (q, i) { return [n + i, q]; })) }] });
  };
  ACT.hoja = function (el) { hoja = el.getAttribute('data-x'); M.pintaTab(); };
  ACT.verSem = function (el) { M.S.sem = el.getAttribute('data-s'); M.irTab('datos'); };
})();
