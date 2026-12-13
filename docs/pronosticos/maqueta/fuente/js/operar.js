/* =====================================================================
   MAQUETA Pronosticos - OLAS 3 y 5: por que fallo una corrida, programar el
   calculo, importancia, proxima venta, aprobar la compra, lo predicho contra
   lo vendido y la prueba con el ano pasado.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON, S = M.S, cab = M.cabModal;
  function mill(v) { return '$ ' + M.num(v / 1e6, 1) + ' M'; }

  /* ---------------- Detalle de una corrida ---------------- */
  var EST = { ok: ['green', 'Completado'], av: ['amber', 'Con advertencias'], er: ['rose', 'Fallido'], ca: ['slate', 'Cancelado'] };
  ACT.verCorrida = function (el) {
    var c = M.CORRIDAS.filter(function (q) { return q[0] === el.getAttribute('data-c'); })[0], m = M.modelo(c[1]), k = c[5], mal = k === 'er', pasos = [['Leer los datos', mal ? 'er' : 'ok', mal ? 'El Hist\u00f3rico ' + m.fuente + ' no respondi\u00f3. Se intent\u00f3 3 veces, cada 20 segundos.' : M.num(m.regs) + ' registros del Hist\u00f3rico ' + m.fuente], ['Calcular los m\u00e9todos', mal ? 'no' : k === 'ca' ? 'ca' : k, mal ? 'No se lleg\u00f3 a este paso' : k === 'ca' ? 'La detuvo el usuario' : m.metodos.length + ' m\u00e9todos en ' + m.items.length + ' ' + m.varios], ['Comparar y mezclar', mal || k === 'ca' ? 'no' : 'ok', mal || k === 'ca' ? 'No se lleg\u00f3 a este paso' : 'Cada ' + m.uno + ' qued\u00f3 con sus 3 mejores'], ['Guardar los resultados', mal || k === 'ca' ? 'no' : 'ok', mal || k === 'ca' ? 'Siguen los resultados de la corrida anterior' : 'Ya se ven en la tabla']];
    var avisos = k !== 'av' ? '' : '<div class="sub-h" style="margin-top:18px"><h4>Advertencias</h4>' + M.PROP + '</div>' + m.items.filter(function (x) { return x.bt.r.cro && x.bt.r.cro.na; }).slice(0, /2/.test(c[6]) ? 2 : 1).map(function (x) { return '<div class="cr-av">' + I('alert', 15) + '<div><b>' + h(x.name) + '</b><span>Croston no aplica: ' + x.bt.r.cro.na.toLowerCase() + '. Los dem\u00e1s m\u00e9todos siguieron.</span></div></div>'; }).join('');
    M.modal(cab('Corrida ' + c[0], m.tipo + ', ' + c[2]) + '<div class="modal-body"><div class="cr-e"><span class="pill t-' + EST[k][0] + '"><i class="d"></i>' + EST[k][1] + '</span><span class="muted">' + c[3] + ', tard\u00f3 ' + c[4] + '</span></div><div class="cr-p">' + pasos.map(function (p) { return '<div class="' + p[1] + '"><span class="pn">' + (p[1] === 'ok' ? I('check', 14) : p[1] === 'er' ? I('x', 14) : p[1] === 'av' ? I('alert', 14) : '') + '</span><div><b>' + p[0] + '</b><span>' + p[2] + '</span></div></div>'; }).join('') + '</div>' + avisos + (mal ? '<div class="note blue" id="cr-nota">' + I('check') + '<span>Nada se perdi\u00f3 ni se reemplaz\u00f3 por ceros: la tabla muestra la \u00faltima corrida buena.</span></div>' : '') + '</div><div class="modal-foot"><button class="btn" data-act="crVer" data-id="' + m.id + '">Ver los resultados</button><span class="sp"></span><button class="btn btn-primary" data-act="crRep" data-id="' + m.id + '">' + I('repeat') + 'Repetir</button></div>', 'sm');
  };
  ACT.crVer = function (el) { M.closeModal(el.closest('.modal-bg')); M.ir(el.getAttribute('data-id'), 'resultados'); };
  ACT.crRep = function (el) { M.closeModal(el.closest('.modal-bg')); M.ir(el.getAttribute('data-id'), 'calculo'); ACT.correr(); };

  /* ---------------- Programar el calculo ---------------- */
  ACT.programar = function () {
    var m = M.mod();
    M.modal(cab('Programar el c\u00e1lculo', h(m.nombre) + ' se calcula solo. Tambi\u00e9n puedes hacerlo a mano cuando quieras.') + '<div class="modal-body"><div class="fgrid"><div class="fld w3"><label>Se calcula</label><select class="in" id="pg-c"><option>Cada lunes</option><option>Todos los d\u00edas</option><option>El d\u00eda 5 de cada mes</option><option>Solo cuando yo lo pida</option></select></div><div class="fld w3"><label>A las</label><input class="in" type="time" id="pg-h" value="05:12"></div><div class="fld w6"><label>Avisar a</label><select class="in"><option>Analista y comprador</option><option>Solo al analista</option><option>Nadie</option></select></div></div><label class="hp-av"><input type="checkbox" checked> Esperar a que termine la carga diaria de datos</label><label class="hp-av"><input type="checkbox" checked> Si falla, dejar los resultados anteriores y avisar</label></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="pgGuarda">' + I('check') + 'Guardar</button></div>', 'sm');
  };
  ACT.pgGuarda = function (el) { var c = M.$('#pg-c').value; M.mod().freq = /Solo/.test(c) ? 'Solo a mano' : c + ', ' + M.hora(M.$('#pg-h').value || '05:12'); M.closeModal(el.closest('.modal-bg')); M.render(); M.toast('El c\u00e1lculo qued\u00f3 programado'); };

  /* ---------------- Importancia ---------------- */
  var G = null;
  function niveles(m) { return m.sinAbc && m.id === 'med' ? ['V', 'E', 'N'] : ['A', 'B', 'C']; }
  var QUE = { A: 'Mueven la mayor parte del dinero', B: 'Mueven una parte media', C: 'Mueven poco dinero', V: 'Sin ellos corre riesgo una vida', E: 'Hacen falta, pero hay otra opci\u00f3n', N: 'Se puede esperar' };
  ACT.importancia = function () {
    var m = M.mod(), o = m.items.slice().sort(function (a, b) { return b.r12 * b.costo - a.r12 * a.costo; }).slice(0, 9); G = {};
    M.modal(cab('Importancia de los ' + m.varios, 'Entre m\u00e1s importante, m\u00e1s reserva para que casi nunca se agote.') + '<div class="modal-body"><div class="niv">' + niveles(m).map(function (k) { return '<div class="niv-c"><span class="abc">' + k + '</span><div><b>' + M.imp({ abc: k }) + '</b><small>' + QUE[k] + '</small><small>' + m.items.filter(function (x) { return x.abc === k; }).length + ' ' + m.varios + '</small></div><label>Que no se agote<select class="in" data-on="change:imNiv" data-k="' + k + '">' + [80, 85, 90, 95, 98, 99].map(function (p) { return '<option value="' + p + '"' + (M.NIV[k] === p ? ' selected' : '') + '>' + p + '% de las veces</option>'; }).join('') + '</select></label></div>'; }).join('') + '</div><div class="ex-r">' + M.EJ + '<span class="muted">Los porcentajes y qui\u00e9n marca lo cr\u00edtico est\u00e1n por decidir.</span></div><table class="cd-grid hi-c"><thead><tr><th>' + m.uno.charAt(0).toUpperCase() + m.uno.slice(1) + '</th><th class="num">Dinero que mueve en el a\u00f1o</th><th>Importancia</th></tr></thead><tbody>' + o.map(function (x) { return '<tr><td><span class="code">' + x.code + '</span> <b>' + h(x.name) + '</b></td><td class="num">' + mill(x.r12 * x.costo) + '</td><td><select class="in" data-on="change:imArt" data-id="' + x.id + '">' + niveles(m).map(function (k) { return '<option' + (x.abc === k ? ' selected' : '') + '>' + k + '</option>'; }).join('') + '</select></td></tr>'; }).join('') + '</tbody></table></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="imGuarda">' + I('check') + 'Guardar</button></div>', 'md');
  };
  ON.imNiv = function (el) { (G.n = G.n || {})[el.getAttribute('data-k')] = +el.value; };
  ON.imArt = function (el) { (G.a = G.a || {})[el.getAttribute('data-id')] = el.value; };
  ACT.imGuarda = function (el) {
    var m = M.mod(), antes = m.items.reduce(function (s, x) { return s + x.res; }, 0); m.sinAbc = true;
    Object.keys(G.n || {}).forEach(function (k) { M.NIV[k] = G.n[k]; M.Z[k] = { 80: 0.84, 85: 1.04, 90: 1.28, 95: 1.64, 98: 2.05, 99: 2.33 }[G.n[k]]; });
    m.items.forEach(function (x) { if (G.a && G.a[x.id]) { x.abc = G.a[x.id]; } M.calcItem(m, x); });
    var d = m.items.reduce(function (s, x) { return s + x.res; }, 0) - antes; M.closeModal(el.closest('.modal-bg')); M.render();
    M.toast('Importancia guardada. La reserva total ' + (Math.abs(d) < 1 ? 'queda igual' : (d > 0 ? 'sube ' : 'baja ') + M.num(Math.abs(d)) + ' unidades'));
  };

  /* ---------------- Proxima venta ---------------- */
  M.proxVenta = function (x) {
    var px = Math.max(1, x.prox), q = function (p) { return Math.max(0, Math.round(-Math.log(1 - p) * px)); }, a = q(0.1), b = Math.max(a + 1, q(0.9)), dias = [];
    [0.35, 0.7, 1, 1.5, 2.3, 3.2].forEach(function (f) { var d = Math.max(1, Math.round(px * f)); if (dias.indexOf(d) < 0) { dias.push(d); } }); if (dias.length < 4) { dias = [1, 2, 3, 5, 7]; }
    var todos = px <= 1;
    return '<div class="pv"><div class="pv-t"><span class="aw-i t-blue">' + I('clock', 20) + '</span><div><b>' + (todos ? 'Se vende casi todos los d\u00edas' : 'Entre el ' + M.fdShort(M.addDays(M.TODAY, a)) + ' y el ' + M.fdShort(M.addDays(M.TODAY, b))) + '</b><span>' + (todos ? 'La pr\u00f3xima venta ser\u00eda hoy o ma\u00f1ana.' : 'Lo m\u00e1s probable, en unos ' + px + ' d\u00edas. En 8 de cada 10 casos cae dentro de ese rango.') + '</span></div></div><h5>Probabilidad de que ya se haya vendido</h5>' + M.barras(dias.map(function (d) { var p = (1 - Math.exp(-d / px)) * 100; if (todos) { p = Math.min(99, 100 - 100 * Math.pow(0.12, d)); } return { l: 'En ' + d + (d === 1 ? ' d\u00eda' : ' d\u00edas'), v: p, t: M.num(p) + '%', color: 'var(--m-mez)' }; })) + '<div class="pie-g">Se calcula para el art\u00edculo, no para un cliente: cada cu\u00e1nto se ha vendido y cu\u00e1nto hace de la \u00faltima vez.</div></div>';
  };

  /* ---------------- Aprobar la compra ---------------- */
  var P = null, SEQ = 418;
  function totalP() { return P.f.reduce(function (s, r) { return s + (r.si ? r.q * r.x.costo : 0); }, 0); }
  function pieP() { var n = P.f.filter(function (r) { return r.si && r.q > 0; }).length; M.$('#ap-t').innerHTML = M.num(n) + ' ' + (n === 1 ? P.m.uno : P.m.varios) + ', <b>' + M.money(totalP()) + '</b>'; M.$('[data-act=apVa]').disabled = !n; }
  ACT.aprobar = function () {
    var m = M.mod(), ids = Object.keys(S.sel); P = { m: m, f: m.items.filter(function (x) { return ids.indexOf(x.id) >= 0; }).map(function (x) { return { x: x, q: x.sug, si: true }; }) };
    M.modal(cab('Aprobar la compra', 'Revisa y ajusta las cantidades. Nada se compra hasta que apruebes.') + '<div class="modal-body"><table class="cd-grid hi-c" id="ap-g"><thead><tr><th class="ck"></th><th>Art\u00edculo</th><th>Proveedor</th><th class="num">Sugerido</th><th class="num">Comprar</th><th class="num">Costo</th></tr></thead><tbody>' + P.f.map(function (r, i) { return '<tr><td class="ck"><input type="checkbox" checked data-on="change:apSi" data-i="' + i + '" aria-label="Incluir"></td><td><b>' + h(r.x.name) + '</b></td><td>' + h(r.x.prov) + '</td><td class="num">' + M.num(r.x.sug) + '</td><td class="num"><input class="in ap-q" type="number" min="0" value="' + r.q + '" data-on="input:apQ" data-i="' + i + '"></td><td class="num" id="ap-c' + i + '">' + M.money(r.q * r.x.costo) + '</td></tr>'; }).join('') + '</tbody></table><div class="fgrid" style="margin-top:16px"><div class="fld w3"><label>Origen</label><select class="in"><option>Reabastecimiento</option></select></div><div class="fld w3"><label>Se necesita para</label><input class="in" type="date" value="2026-12-18"></div></div></div><div class="modal-foot"><span id="ap-t"></span><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="apVa">' + I('check') + 'Aprobar y enviar</button></div>', 'md');
    pieP();
  };
  ON.apSi = function (el) { P.f[+el.getAttribute('data-i')].si = el.checked; pieP(); };
  ON.apQ = function (el) { var r = P.f[+el.getAttribute('data-i')]; r.q = Math.max(0, +el.value || 0); M.$('#ap-c' + el.getAttribute('data-i')).textContent = M.money(r.q * r.x.costo); pieP(); };
  ACT.apVa = function (el) {
    var bg = el.closest('.modal-bg'), f = P.f.filter(function (r) { return r.si && r.q > 0; }); f.forEach(function (r) { SEQ++; r.n = 'REQ-' + ('0000' + SEQ).slice(-4); r.x.env = r.n; }); S.sel = {};
    M.$('.modal', bg).innerHTML = cab('Compra enviada', 'Las necesidades ya est\u00e1n en Requerimientos y Compras.') + '<div class="modal-body"><div class="cuadre">' + I('checkc', 20) + '<div><b>Se ' + (f.length === 1 ? 'cre\u00f3 1 necesidad' : 'crearon ' + f.length + ' necesidades') + '</b><span>Desde aqu\u00ed sigue el proceso de siempre: planificar, cotizar y hacer la orden de compra.</span></div></div><table class="cd-grid hi-c" style="margin-top:14px"><thead><tr><th>Necesidad</th><th>Art\u00edculo</th><th class="num">Cantidad</th><th>Origen</th><th>Estado</th></tr></thead><tbody>' + f.map(function (r) { return '<tr><td><span class="code">' + r.n + '</span></td><td><b>' + h(r.x.name) + '</b></td><td class="num">' + M.num(r.q) + '</td><td>Reabastecimiento</td><td><span class="pill t-blue">Recibido</span></td></tr>'; }).join('') + '</tbody></table></div><div class="modal-foot"><span class="sp"></span><button class="btn btn-primary" data-act="closeModal">Cerrar</button></div>';
    M.pintaTab(true);
  };

  /* ---------------- Libro: lo predicho contra lo vendido ---------------- */
  M.HOJAS = M.HOJAS || {};
  function meses(m) {
    var xs = m.total ? m.items.filter(function (x) { return x.bt.real && x.bt.real.length === m.oculto && x.bt.best; }) : [m.items[0]], n = m.oculto, o = [], i;
    for (i = 0; i < n; i++) { var p = 0, r = 0; xs.forEach(function (x) { p += x.bt.r[x.bt.best].p[i]; r += x.bt.real[i]; }); o.push({ i: M.N - n + i, p: p, r: r }); }
    return { o: o, n: xs.length };
  }
  M.HOJAS.vs = ['Predicho y real', function (m, w, kpi) {
    var d = meses(m), p = 0, r = 0, mejor = null, peor = null; d.o.forEach(function (q) { p += q.p; r += q.r; q.d = (q.p / q.r - 1) * 100; if (!mejor || Math.abs(q.d) < Math.abs(mejor.d)) { mejor = q; } if (!peor || Math.abs(q.d) > Math.abs(peor.d)) { peor = q; } });
    return kpi('activity', 'blue', M.corto(p), 'Se predijo, hace ' + (m.oculto === 12 ? 'un a\u00f1o' : m.oculto + ' meses')) + kpi('check', 'green', M.corto(r), 'Pas\u00f3 de verdad', M.pctTxt((p / r - 1) * 100) + ' de diferencia', Math.abs(p / r - 1) < 0.08) + kpi('calendar', 'violet', M.mes(mejor.i), 'El mes m\u00e1s acertado: ' + M.pctTxt(mejor.d)) + kpi('alert', 'amber', M.mes(peor.i), 'El mes menos acertado: ' + M.pctTxt(peor.d)) +
      w(m.total ? 'Lo que se dijo y lo que pas\u00f3' : h(m.items[0].name) + ': lo que se dijo y lo que pas\u00f3', '<div class="ci-leg"><span><i style="background:var(--ink)"></i>Real</span><span><i style="background:var(--m-mez)"></i>Predicho</span></div><div id="lb-vs"></div>', 2, 'Se toma el pron\u00f3stico tal como se guard\u00f3, sin corregirlo despu\u00e9s.') +
      w('Mes a mes', '<div style="max-height:296px;overflow:auto"><table class="cd-grid hi-c"><thead><tr><th>Mes</th><th class="num">Predicho</th><th class="num">Real</th><th class="num">Diferencia</th></tr></thead><tbody>' + d.o.map(function (q) { return '<tr><td>' + M.mes(q.i, true) + '</td><td class="num">' + m.fmt(q.p) + '</td><td class="num"><b>' + m.fmt(q.r) + '</b></td><td class="num">' + M.pctTxt(q.d) + '</td></tr>'; }).join('') + '</tbody></table></div>', 2);
  }, function (m) { var d = meses(m), o = d.o; M.chart(M.$('#lb-vs'), { h: 262, i0: o[0].i, i1: o[o.length - 1].i, fmt: m.fmt, autoMin: true, series: [{ name: 'Real', color: 'var(--ink)', w: 2.5, pts: o.map(function (q) { return [q.i, q.r]; }) }, { name: 'Predicho', color: 'var(--m-mez)', w: 3, pts: o.map(function (q) { return [q.i, q.p]; }) }] }); }];

  /* ---------------- Libro: probar con el ano pasado [PROPUESTA] ---------------- */
  // dia por dia: la misma demanda y el mismo arranque, dos formas de pedir
  function simula(m) {
    var A = { ag: 0, per: 0, din: 0, mes: [] }, B = { ag: 0, per: 0, din: 0, mes: [] }, i; for (i = 0; i < 12; i++) { A.mes.push(0); B.mes.push(0); }
    var xs = m.items.filter(function (x) { return x.bt.real && x.bt.real.length === 12 && x.bt.best && x.y.length >= 40; });
    xs.forEach(function (x) {
      var y = x.bt.real, p = x.bt.r[x.bt.best].p, ant = x.y.slice(-18, -12), lead = Math.max(2, x.lead);
      [[A, false], [B, true]].forEach(function (z) {
        var st = M.mean(ant) * 1.2, cam = [], R = z[0];
        for (var d = 0; d < 360; d++) {
          var k = Math.floor(d / 30), dem = y[k] / 30; cam = cam.filter(function (c) { if (c[0] <= d) { st += c[1]; return false; } return true; });
          if (dem > st + 1e-6) { R.ag++; R.mes[k]++; R.per += dem - st; st = 0; } else { st -= dem; }
          R.din += st * x.costo / 360;
          if (d % 7 === 0) {
            var pos = st + cam.reduce(function (s, c) { return s + c[1]; }, 0);
            if (z[1]) { var dE = 0; for (var e = 0; e < lead; e++) { dE += p[Math.min(11, Math.floor((d + e) / 30))] / 30; } if (pos < dE + x.res) { cam.push([d + lead, dE + x.res + p[Math.min(11, k)] - pos]); } }
            else { var ult = k ? y[k - 1] : ant[5]; if (pos < ult / 30 * lead) { cam.push([d + lead, ult]); } }
          }
        }
      });
    });
    return { A: A, B: B, n: xs.length };
  }
  M.HOJAS.pasado = ['Probar con el a\u00f1o pasado', function (m, w) {
    var r = m._sim || (m._sim = simula(m)), A = r.A, B = r.B, t = A.mes.reduce(function (s, v) { return s + v; }, 0);
    var fila = function (l, a, b, f, n) { var mx = Math.max(a, b, 1e-9), mj = b < a; return '<div class="ap-f"><div class="ap-l"><b>' + l + '</b><small>' + n + '</small></div><div class="ap-b"><span>Como antes</span><em><i style="width:' + Math.max(1, a / mx * 100) + '%;background:var(--ink-3)"></i></em><b>' + f(a) + '</b><span>Con el pron\u00f3stico</span><em><i style="width:' + Math.max(1, b / mx * 100) + '%;background:var(--m-mez)"></i></em><b>' + f(b) + '</b></div><span class="pill t-' + (mj ? 'green' : 'amber') + '">' + (a ? M.pctTxt((b / a - 1) * 100) : '') + '</span></div>'; };
    var por = m.items.length ? t / r.n : 0;
    return '<div class="ex-r" style="grid-column:span 4">' + M.PROP + M.EJ + '<span class="muted">"Como antes" es un ejemplo: pedir lo mismo que se vendi\u00f3 el mes pasado, sin reserva.</span></div>' +
      w('Si el a\u00f1o pasado se hubiera comprado con el pron\u00f3stico', fila('D\u00edas sin existencias', A.ag, B.ag, function (v) { return M.num(v); }, 'Sumados en ' + r.n + ' ' + m.varios) + fila('Ventas que se perdieron', A.per, B.per, function (v) { return M.num(v) + ' und'; }, 'Alguien pidi\u00f3 y no hab\u00eda') + fila('Dinero en bodega', A.din, B.din, mill, 'Promedio del a\u00f1o'), 4, 'Se repite el a\u00f1o d\u00eda por d\u00eda con las ventas reales. El pron\u00f3stico solo usa lo que se sab\u00eda antes de empezar.') +
      w('D\u00edas sin existencias, mes a mes', '<table class="cd-grid hi-c"><thead><tr><th></th>' + A.mes.map(function (_, i) { return '<th class="num">' + M.mes(M.N - 12 + i) + '</th>'; }).join('') + '</tr></thead><tbody><tr><td><b>Como antes</b></td>' + A.mes.map(function (v) { return '<td class="num">' + M.num(v) + '</td>'; }).join('') + '</tr><tr><td><b>Con el pron\u00f3stico</b></td>' + B.mes.map(function (v, i) { return '<td class="num ' + (v < A.mes[i] ? 'cerca' : '') + '">' + M.num(v) + '</td>'; }).join('') + '</tr></tbody></table>', 4, por ? '' : '');
  }, null, function (m) { return m.k === 'inv'; }];
})();
