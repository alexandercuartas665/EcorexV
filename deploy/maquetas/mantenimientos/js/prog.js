/* =====================================================================
   MAQUETA Mantenimientos - PROGRAMACIONES y PLANEADOR:
   lista de programaciones de todos los equipos, calendario mensual con
   carga por tecnico, y el modal "Programar mantenimiento"
   (fecha/recurrencia -> flujo de proceso -> tablero -> responsable).
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;
  var P = { f: 'todas', q: '', ym: [M.TODAY.getFullYear(), M.TODAY.getMonth()] };

  function allPlans() {
    var out = [];
    M.EQUIPOS.forEach(function (e) { e.planes.forEach(function (p) { out.push({ p: p, e: e }); }); });
    return out;
  }
  function stepDays(p) { return p.unidad === 'd\u00edas' ? p.cada : p.unidad === 'semanas' ? p.cada * 7 : p.unidad === 'horas' ? Math.max(7, Math.round(p.cada / 8)) : null; }
  function occurrences(p, from, to) {
    var out = [], d = p.proxima, guard = 0;
    if (!d || !p.activa) { return out; }
    while (d <= to && guard++ < 60) {
      if (d >= from) { out.push(d); }
      if (p.unidad === 'meses') { d = new Date(d.getFullYear(), d.getMonth() + p.cada, d.getDate()); }
      else { d = M.addDays(d, stepDays(p)); }
    }
    return out;
  }
  M.occurrences = occurrences;

  /* ---------------- Tab Programaciones ---------------- */
  M.renderProg = function () {
    var box = M.$('#tab-prog'); if (!box || box.style.display === 'none') { return; }
    var all = allPlans();
    var venc = all.filter(function (x) { return x.p.activa && x.p.proxima && x.p.proxima < M.TODAY; });
    var sem = all.filter(function (x) { return x.p.activa && x.p.proxima && M.diffDays(x.p.proxima, M.TODAY) >= 0 && M.diffDays(x.p.proxima, M.TODAY) <= 7; });
    var sinR = all.filter(function (x) { return x.p.activa && x.p.modo !== 'fijo'; });
    var pau = all.filter(function (x) { return !x.p.activa; });
    var F = { todas: all, vencidas: venc, semana: sem, coord: sinR, pausadas: pau }[P.f];
    var q = P.q.toLowerCase();
    F = F.filter(function (x) { return !q || (x.p.nombre + ' ' + x.e.codigo + ' ' + x.e.nombre + ' ' + M.cliente(x.e.clienteId).nombre).toLowerCase().indexOf(q) >= 0; })
      .sort(function (a, b) { return (a.p.proxima || 9e15) - (b.p.proxima || 9e15); });
    var k = function (key, l, n, dot) { return '<div class="kpi ' + (P.f === key ? 'on' : '') + '" data-act="pF" data-f="' + key + '"><span class="l">' + (dot ? '<i class="dot" style="background:' + dot + '"></i>' : '') + l + '</span><span class="v">' + n + '</span></div>'; };
    var html = '<div class="kpis">' + k('todas', 'Programaciones', all.length) + k('vencidas', 'Vencidas', venc.length, 'var(--t-rose)') + k('semana', 'Pr\u00f3ximos 7 d\u00edas', sem.length, 'var(--t-amber)') + k('coord', 'Las asigna el coordinador', sinR.length, 'var(--t-blue)') + k('pausadas', 'Pausadas', pau.length, 'var(--t-slate)') + '</div>';
    html += '<div class="cd-filtros"><label class="cd-search" style="width:320px">' + I('search') + '<input placeholder="Buscar programaci\u00f3n, equipo o cliente\u2026" value="' + h(P.q) + '" data-on="input:pQ"></label><span class="cd-spacer"></span><button class="btn btn-primary btn-sm" data-act="progEquipo">' + I('plus') + 'Programar mantenimiento</button></div>';
    html += M.pipeHtml('f1', null, 'coordinador');
    var last = '';
    F.forEach(function (x) {
      var d = x.p.proxima, key = !d ? 'Sin fecha' : d < M.TODAY ? 'Vencidas' : M.MESES_L[d.getMonth()] + ' ' + d.getFullYear();
      if (key !== last) { last = key; html += '<div class="grp-title" style="margin:16px 0 8px">' + h(key) + '</div>'; }
      html += '<div data-act="openFichaProg" data-id="' + x.e.id + '" style="cursor:pointer">' + M.planHtml(x.p, x.e, true) + '</div>';
    });
    if (!F.length) { html += '<div class="note">' + I('calendar') + '<span>No hay programaciones en esta vista.</span></div>'; }
    box.innerHTML = html;
  };
  ACT.pF = function (el) { P.f = el.getAttribute('data-f'); M.renderProg(); };
  ON.pQ = function (el) { P.q = el.value; var pos = el.selectionStart; M.renderProg(); var i = M.$('#tab-prog .cd-search input'); i.focus(); i.setSelectionRange(pos, pos); };
  ACT.openFichaProg = function (el, ev) { if (ev.target.closest('.switch, .mini-btn')) { return; } M.openFicha(el.getAttribute('data-id'), 'prog'); };

  /* ---------------- Tab Planeador (calendario) ---------------- */
  M.renderPlan = function () {
    var box = M.$('#tab-plan'); if (!box || box.style.display === 'none') { return; }
    var y = P.ym[0], m = P.ym[1], first = new Date(y, m, 1), last = new Date(y, m + 1, 0);
    var start = M.addDays(first, -((first.getDay() + 6) % 7)), end = M.addDays(last, 6 - ((last.getDay() + 6) % 7));
    var ev = {}, load = {};
    allPlans().forEach(function (x) {
      occurrences(x.p, start, end).forEach(function (d) {
        var k = M.iso(d); (ev[k] = ev[k] || []).push(x);
        if (d.getMonth() === m) { var who = x.p.modo === 'fijo' && x.p.userId ? x.p.userId : 'coord'; load[who] = (load[who] || 0) + 1; }
      });
    });
    var tone = function (t) { return t === 'Inspecci\u00f3n' ? 't-blue' : t === 'Calibraci\u00f3n' ? 't-violet' : t === 'Correctivo' ? 't-rose' : 't-green'; };
    var cal = '<div class="cal"><div class="cal-h"><button class="icon-btn" data-act="calMv" data-d="-1">' + I('chevl') + '</button><button class="icon-btn" data-act="calMv" data-d="1">' + I('chevr') + '</button><b>' + M.MESES_L[m] + ' ' + y + '</b><button class="btn btn-sm btn-ghost" data-act="calHoy">Hoy</button><span class="cd-spacer"></span>' +
      ['Preventivo', 'Inspecci\u00f3n', 'Calibraci\u00f3n'].map(function (t) { return '<span class="pill ' + tone(t) + '"><i class="d"></i>' + t + '</span>'; }).join(' ') + '</div><div class="cal-g">' +
      ['Lun', 'Mar', 'Mi\u00e9', 'Jue', 'Vie', 'S\u00e1b', 'Dom'].map(function (d) { return '<div class="cal-dw">' + d + '</div>'; }).join('');
    for (var d = start; d <= end; d = M.addDays(d, 1)) {
      var k = M.iso(d), list = ev[k] || [], out = d.getMonth() !== m, today = M.diffDays(d, M.TODAY) === 0;
      cal += '<div class="cal-d ' + (out ? 'out ' : '') + (today ? 'today' : '') + '"><span class="dn">' + d.getDate() + '</span>' +
        list.slice(0, 3).map(function (x) { var c = M.cliente(x.e.clienteId); return '<div class="cal-ev ' + tone(x.p.tipo) + '" data-act="openFichaCal" data-id="' + x.e.id + '" title="' + h(x.p.nombre + ' \u00b7 ' + x.e.codigo + ' ' + x.e.nombre + ' \u00b7 ' + c.nombre) + '">' + h(x.e.codigo + ' ' + x.e.nombre) + '</div>'; }).join('') +
        (list.length > 3 ? '<span class="cal-more">+' + (list.length - 3) + ' m\u00e1s</span>' : '') + '</div>';
    }
    cal += '</div></div>';
    var mx = Math.max.apply(null, Object.keys(load).map(function (k2) { return load[k2]; }).concat([1]));
    var side = '<div class="sec"><div class="sec-h"><h5>Carga del mes por t\u00e9cnico</h5></div>' + Object.keys(load).sort(function (a, b) { return load[b] - load[a]; }).map(function (k2) {
      var u = M.user(k2), pct = Math.round(load[k2] / mx * 100);
      return '<div style="margin-bottom:10px"><div style="display:flex;justify-content:space-between;font-size:12.5px;margin-bottom:4px">' + (u ? M.avatar(u, 20) : '<span class="mini-av"><i style="background:var(--ink)">' + I('users', 11) + '</i>Por asignar (coordinador)</span>') + '<b>' + load[k2] + '</b></div><div class="life"><div class="bar"><i style="width:' + pct + '%;background:' + (u ? u.color : 'var(--ink)') + '"></i></div></div></div>';
    }).join('') + '<div class="note" style="margin-top:12px">' + I('users') + '<span>Las actividades \u201cpor asignar\u201d caen en el tablero y el coordinador las reparte arrastrando la tarjeta al t\u00e9cnico.</span></div></div>';
    box.innerHTML = '<div style="display:grid;grid-template-columns:1fr 300px;gap:16px;align-items:start">' + cal + side + '</div>';
  };
  ACT.calMv = function (el) { var d = +el.getAttribute('data-d'); var x = new Date(P.ym[0], P.ym[1] + d, 1); P.ym = [x.getFullYear(), x.getMonth()]; M.renderPlan(); };
  ACT.calHoy = function () { P.ym = [M.TODAY.getFullYear(), M.TODAY.getMonth()]; M.renderPlan(); };
  ACT.openFichaCal = function (el) { M.openFicha(el.getAttribute('data-id'), 'prog'); };

  /* ---------------- Modal Programar mantenimiento ---------------- */
  var G = null;
  ACT.progEquipo = function (el) { M.openProgModal(el && el.getAttribute('data-id')); };
  M.openProgModal = function (eqId) {
    var e = eqId ? M.eqBy(eqId) : null;
    G = { eqs: e ? [e.id] : [], nombre: 'Preventivo mensual', tipo: 'Preventivo', rec: true, cada: 1, unidad: 'meses', inicio: M.iso(M.addDays(M.TODAY, 7)), anticipa: 3, flujo: 'f1', tablero: M.FLUJOS[0].tablero, modo: 'coordinador', userId: e && e.responsableId || 'u1', check: 'tbl-check', q: '' };
    G.bg = M.modal('<div class="modal-head"><div class="module-icon">' + I('calendar') + '</div><div><h3>Programar mantenimiento</h3><p>Cuando llegue la fecha, el flujo de proceso crea la actividad y la deja en el tablero configurado.</p></div><button class="modal-x" data-act="closeModal">\u00d7</button></div>' +
      '<div class="modal-body" id="pg-body"></div><div class="modal-foot"><span class="muted" id="pg-sum" style="font-size:12px"></span><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="pgSave">' + I('check') + 'Guardar programaci\u00f3n</button></div>', 'md', function () { G = null; });
    pgRender();
  };
  function pgRender() {
    var b = M.$('#pg-body'); if (!b) { return; }
    var html = '<div class="form-sec"><div class="form-sec-h">' + I('box', 15) + '<h5>Equipos</h5><span class="badge-n">' + G.eqs.length + '</span><span class="cd-spacer"></span><span class="muted" style="font-size:11.5px">Puedes programar varios equipos a la vez</span></div>' +
      '<div class="chipsel" style="margin-bottom:8px">' + G.eqs.map(function (id) { var e = M.eqBy(id); return '<button class="on" data-act="pgRm" data-id="' + id + '">' + h(e.codigo + ' ' + e.nombre) + ' \u00d7</button>'; }).join('') + '</div>' +
      '<label class="cd-search" style="width:100%">' + I('search') + '<input id="pg-q" placeholder="Agregar equipo: c\u00f3digo, nombre, cliente\u2026" value="' + h(G.q) + '" data-on="input:pgQ"></label><div id="pg-res"></div></div>';
    var fl = M.FLUJOS.filter(function (x) { return x.id === G.flujo; })[0];
    html += '<div class="form-sec"><div class="form-sec-h">' + I('repeat', 15) + '<h5>Cu\u00e1ndo</h5></div><div class="fgrid">' +
      '<div class="fld w3"><label>Nombre de la programaci\u00f3n</label><input class="in" value="' + h(G.nombre) + '" data-on="input:pgS" data-k="nombre"></div>' +
      '<div class="fld w3"><label>Tipo</label><div class="chipsel">' + ['Preventivo', 'Inspecci\u00f3n', 'Calibraci\u00f3n', 'Correctivo'].map(function (t) { return '<button class="' + (G.tipo === t ? 'on' : '') + '" data-act="pgTipo" data-t="' + t + '">' + t + '</button>'; }).join('') + '</div></div>' +
      '<div class="fld"><label>Repetici\u00f3n</label><div class="seg"><button class="' + (!G.rec ? 'on' : '') + '" data-act="pgRec" data-v="0">Una vez</button><button class="' + (G.rec ? 'on' : '') + '" data-act="pgRec" data-v="1">Recurrente</button></div></div>' +
      (G.rec ? '<div class="fld"><label>Cada</label><div style="display:flex;gap:6px"><input class="in" type="number" min="1" style="width:70px" value="' + G.cada + '" data-on="input:pgS" data-k="cada"><select class="in" style="flex:1" data-on="change:pgS" data-k="unidad">' + ['d\u00edas', 'semanas', 'meses', 'horas'].map(function (u) { return '<option' + (u === G.unidad ? ' selected' : '') + '>' + u + '</option>'; }).join('') + '</select></div></div>' : '<div class="fld"></div>') +
      '<div class="fld"><label>' + (G.rec ? 'Primera fecha' : 'Fecha') + '</label><input class="in" type="date" value="' + G.inicio + '" data-on="change:pgS" data-k="inicio"></div>' +
      '<div class="fld"><label>Crear la actividad</label><div class="unit"><input class="in" type="number" value="' + G.anticipa + '" data-on="input:pgS" data-k="anticipa"><span>d antes</span></div></div>' +
      (G.unidad === 'horas' && G.rec ? '<div class="fld w6"><div class="note">' + I('gauge') + '<span>Por horas de uso: la fecha se estima con el hor\u00f3metro (promedio 8 h/d\u00eda) y se recalcula con cada lectura.</span></div></div>' : '') +
      '</div></div>';
    html += '<div class="form-sec"><div class="form-sec-h">' + I('flow', 15) + '<h5>Qu\u00e9 se lanza y d\u00f3nde cae</h5></div><div class="fgrid">' +
      '<div class="fld w3"><label>Flujo de proceso</label><select class="in" data-on="change:pgS" data-k="flujo">' + M.FLUJOS.map(function (f) { return '<option value="' + f.id + '"' + (f.id === G.flujo ? ' selected' : '') + '>' + h(f.nombre) + ' \u00b7 ' + f.pasos + ' pasos</option>'; }).join('') + '</select></div>' +
      '<div class="fld w3"><label>Tablero destino</label><select class="in" data-on="change:pgS" data-k="tablero">' + M.TABLEROS.map(function (t) { return '<option' + (t === G.tablero ? ' selected' : '') + '>' + h(t) + '</option>'; }).join('') + '</select></div>' +
      '<div class="fld w3"><label>Responsable</label><select class="in" data-on="change:pgS" data-k="modo"><option value="coordinador"' + (G.modo === 'coordinador' ? ' selected' : '') + '>El coordinador asigna en el tablero</option><option value="fijo"' + (G.modo === 'fijo' ? ' selected' : '') + '>T\u00e9cnico fijo</option><option value="equipo"' + (G.modo === 'equipo' ? ' selected' : '') + '>Responsable de cada equipo</option></select></div>' +
      (G.modo === 'fijo' ? '<div class="fld w3"><label>T\u00e9cnico</label><select class="in" data-on="change:pgS" data-k="userId">' + M.USERS.map(function (u) { return '<option value="' + u.id + '"' + (u.id === G.userId ? ' selected' : '') + '>' + h(u.nombre + ' \u00b7 ' + u.rol) + '</option>'; }).join('') + '</select></div>' :
        '<div class="fld w3"><label>Checklist que acompa\u00f1a la actividad</label><select class="in" data-on="change:pgS" data-k="check">' + M.BLOQUES.filter(function (x) { return x.tipo === 'tabla'; }).map(function (x) { return '<option value="' + x.id + '"' + (x.id === G.check ? ' selected' : '') + '>' + h(x.nombre) + '</option>'; }).join('') + '</select></div>') +
      '</div><div style="margin-top:12px">' + M.pipeHtml(G.flujo, G.tablero, G.modo === 'fijo' ? 'fijo' : 'coordinador', G.userId) + '</div></div>';
    // proximas fechas
    var tmp = { proxima: M.parseIso(G.inicio), cada: G.cada, unidad: G.unidad, activa: true };
    var dates = G.rec ? occurrences(tmp, M.TODAY, M.addDays(M.TODAY, 800)).slice(0, 6) : [tmp.proxima];
    html += '<div class="form-sec"><div class="form-sec-h">' + I('calendar', 15) + '<h5>Pr\u00f3ximas fechas</h5></div><div class="chipsel">' + dates.map(function (d) { return '<button>' + M.fds(d) + ' <span class="muted">\u00b7 actividad el ' + M.fdShort(M.addDays(d, -G.anticipa)) + '</span></button>'; }).join('') + '</div></div>';
    b.innerHTML = html;
    pgSum(); pgRes();
  }
  function pgSum() { var s = M.$('#pg-sum'); if (s) { s.textContent = G.eqs.length ? G.eqs.length + ' equipo(s) \u00b7 ' + (G.rec ? 'cada ' + G.cada + ' ' + G.unidad : 'una vez') : 'Agrega al menos un equipo'; } }
  function pgRes() {
    var r = M.$('#pg-res'); if (!r) { return; }
    var q = G.q.toLowerCase();
    if (!q) { r.innerHTML = ''; return; }
    var list = M.EQUIPOS.filter(function (e) { return G.eqs.indexOf(e.id) < 0 && (e.codigo + ' ' + e.nombre + ' ' + M.cliente(e.clienteId).nombre + ' ' + M.grupo(e.grupoId).nombre).toLowerCase().indexOf(q) >= 0; }).slice(0, 6);
    r.innerHTML = '<div style="border:1px solid var(--line-2);border-radius:10px;margin-top:6px;padding:4px">' + (list.map(function (e) {
      var g = M.grupo(e.grupoId);
      return '<button class="dd-item" data-act="pgAdd" data-id="' + e.id + '"><span class="eq-mini" style="width:26px;height:26px">' + M.ill(g.ill, { tone: g.tone, mini: true }) + '</span><b>' + e.codigo + '</b> ' + h(e.nombre) + ' <span class="muted">\u00b7 ' + h(M.cliente(e.clienteId).nombre) + '</span></button>';
    }).join('') || '<div class="dd-empty">Sin coincidencias</div>') + '</div>';
  }
  ON.pgQ = function (el) { G.q = el.value; pgRes(); };
  ACT.pgAdd = function (el) { G.eqs.push(el.getAttribute('data-id')); G.q = ''; pgRender(); var i = M.$('#pg-q'); if (i) { i.focus(); } };
  ACT.pgRm = function (el) { var id = el.getAttribute('data-id'); G.eqs = G.eqs.filter(function (x) { return x !== id; }); pgRender(); };
  ACT.pgTipo = function (el) {
    G.tipo = el.getAttribute('data-t');
    var map = { 'Preventivo': 'f1', 'Inspecci\u00f3n': 'f3', 'Calibraci\u00f3n': 'f4', 'Correctivo': 'f2' };
    G.flujo = map[G.tipo]; G.tablero = M.FLUJOS.filter(function (x) { return x.id === G.flujo; })[0].tablero;
    if (/^(Preventivo|Inspecci|Calibraci|Correctivo)/.test(G.nombre)) { G.nombre = G.tipo + (G.rec ? ' cada ' + G.cada + ' ' + G.unidad : ''); }
    pgRender();
  };
  ACT.pgRec = function (el) { G.rec = el.getAttribute('data-v') === '1'; pgRender(); };
  ON.pgS = function (el) {
    var k = el.getAttribute('data-k');
    G[k] = (k === 'cada' || k === 'anticipa') ? Math.max(0, Number(el.value) || 0) : el.value;
    if (k === 'flujo') { G.tablero = M.FLUJOS.filter(function (x) { return x.id === G.flujo; })[0].tablero; }
    if (el.tagName === 'SELECT' || el.type === 'date' || k === 'cada' || k === 'anticipa') {
      if (el.tagName === 'INPUT' && el.type === 'number') { var pos = k; pgRender(); var i = M.$('#pg-body [data-k="' + pos + '"]'); if (i) { i.focus(); } }
      else { pgRender(); }
    } else { pgSum(); }
  };
  ACT.pgSave = function () {
    if (!G.eqs.length) { M.toast('Agrega al menos un equipo'); var i = M.$('#pg-q'); if (i) { i.focus(); } return; }
    var d0 = M.parseIso(G.inicio);
    G.eqs.forEach(function (id) {
      var e = M.eqBy(id);
      var modo = G.modo === 'equipo' ? (e.responsableId ? 'fijo' : 'coordinador') : G.modo;
      e.planes.push({ id: M.uid('p'), nombre: G.nombre, tipo: G.tipo, cada: G.rec ? G.cada : 0, unidad: G.rec ? G.unidad : 'una vez', proxima: d0, anticipa: G.anticipa, flujo: G.flujo, tablero: G.tablero, modo: modo, userId: modo === 'fijo' ? (G.modo === 'equipo' ? e.responsableId : G.userId) : null, activa: true });
      if (!e.proximo || d0 < e.proximo) { e.proximo = d0; }
    });
    var n = G.eqs.length, one = n === 1 ? G.eqs[0] : null, tab = G.tablero;
    M.closeModal(G.bg); M.render(); M.renderProg(); M.renderPlan(); M.refreshFicha();
    M.toast('Programaci\u00f3n guardada para ' + n + ' equipo' + (n > 1 ? 's' : '') + ': la actividad caer\u00e1 en \u201c' + h(tab) + '\u201d', one ? 'Ver equipo' : null, one ? function () { M.openFicha(one, 'prog'); } : null);
  };
})();
