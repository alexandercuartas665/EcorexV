/* =====================================================================
   MAQUETA Mantenimientos - GRILLA de equipos (motor de tabla estilo
   Requerimientos / Conciliacion DIAN): filtros Y/O, guardados, filtros
   rapidos anclados, ordenar multi, agrupar apilable con subtotales,
   columnas (mostrar/ocultar/mover/arrastrar), columnas fijas, marcas de
   color, CSV y Excel, vista Tabla / Tarjetas.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, GACT = M.ACT, GON = M.ON;
  M.GRIDS = {};
  /* Fabrica de grillas: cfg = { key, P (prefijo de ids), data(), cols(), kpis, noun:[s,p], open (data-act),
     pinned, hidden, sorts, groups, frozen, saved, groupable, defaultField, groupSummary(list), grand(list),
     kpiExtra(base), card(e), ctxItems(id), file, cardsOff } */
  M.makeGrid = function (cfg) {
  var ACT = {}, ON = {}, P = cfg.P, K = cfg.key + '.';
  var NOUN = cfg.noun || ['registro', 'registros'];
  var S = {
    view: 'tabla', search: '', kpi: null, menu: null,
    pinned: M.load(K + 'pinned', cfg.pinned || []),
    quick: {}, tree: null, activeSaved: null,
    sorts: (cfg.sorts || []).slice(),
    groups: (cfg.groups || []).slice(),
    order: null, hidden: M.load(K + 'hidden', (cfg.hidden || []).slice()),
    frozen: cfg.frozen == null ? 1 : cfg.frozen, collapsed: {}, marks: M.load(K + 'marks', {}),
    saved: M.load(K + 'saved', cfg.saved || [])
  };
  function DATA() { return cfg.data(); }
  function $id(x) { return M.$('#' + P + x); }

  /* ---------------- Columnas ---------------- */
  function cols() { return cfg.cols(); }

  function colBy(k) { return cols().filter(function (c) { return c.k === k; })[0]; }
  function gv(c, e) {
    if (c.gv) { return c.gv(e); }
    var v = c.get(e);
    if (v == null || v === '') { return '(vac\u00edo)'; }
    if (c.t === 'date') { return M.fd(v); }
    if (c.t === 'num') { return c.fl && c.fl.unit === '$' ? M.money(v) : String(v); }
    return Array.isArray(v) ? v.join(', ') : String(v);
  }
  function sk(c, e) {
    if (c.sk) { return c.sk(e); }
    var v = c.get(e);
    if (v == null || v === '') { return null; }
    if (c.t === 'date') { return v.getTime(); }
    if (c.t === 'num') { return Number(v); }
    return String(v).toLowerCase();
  }
  function order() {
    var all = cols().map(function (c) { return c.k; });
    if (!S.order) { S.order = M.load(K + 'order', null) || all.slice(); }
    all.forEach(function (k) { if (S.order.indexOf(k) < 0) { S.order.push(k); } });
    S.order = S.order.filter(function (k) { return all.indexOf(k) >= 0; });
    return S.order;
  }
  function visible() { return order().filter(function (k) { return S.hidden.indexOf(k) < 0; }).map(colBy); }
  function persist() { M.save(K + 'order', S.order); M.save(K + 'hidden', S.hidden); M.save(K + 'pinned', S.pinned); M.save(K + 'marks', S.marks); M.save(K + 'saved', S.saved); }

  /* ---------------- Filtro (arbol Y/O) ---------------- */
  var OPS = M.OPS = {
    text: [['has', 'contiene'], ['eq', 'es igual a'], ['neq', 'no es'], ['empty', 'est\u00e1 vac\u00edo'], ['nempty', 'tiene valor']],
    num: [['eq', '='], ['gt', 'mayor que'], ['lt', 'menor que'], ['empty', 'est\u00e1 vac\u00edo']],
    date: [['before', 'antes de'], ['after', 'despu\u00e9s de'], ['next', 'en los pr\u00f3ximos N d\u00edas'], ['empty', 'est\u00e1 vac\u00edo']]
  };
  function evalCond(cd, e) {
    var c = colBy(cd.f);
    if (!c) { return true; }
    var raw = c.get(e), o = cd.o, v = cd.v;
    var empty = raw == null || raw === '' || (Array.isArray(raw) && !raw.length);
    if (o === 'empty') { return empty; }
    if (o === 'nempty') { return !empty; }
    if (v == null || v === '') { return true; }
    if (c.t === 'num') {
      var x = Number(raw), y = Number(String(v).replace(/\./g, '').replace(',', '.'));
      return o === 'gt' ? x > y : o === 'lt' ? x < y : x === y;
    }
    if (c.t === 'date') {
      if (empty) { return false; }
      if (o === 'next') { var dd = M.diffDays(raw, M.TODAY); return dd >= 0 && dd <= Number(v); }
      var dv = M.parseIso(v);
      return o === 'before' ? raw < dv : raw > dv;
    }
    var s = gv(c, e).toLowerCase(), q = String(v).toLowerCase();
    return o === 'eq' ? s === q : o === 'neq' ? s !== q : s.indexOf(q) >= 0;
  }
  function evalNode(n, e) {
    if (!n) { return true; }
    if (n.items) {
      var act = n.items.filter(function (x) { return x.items ? x.items.length : (x.f && (x.o === 'empty' || x.o === 'nempty' || (x.v != null && x.v !== ''))); });
      if (!act.length) { return true; }
      return n.op === 'or' ? act.some(function (x) { return evalNode(x, e); }) : act.every(function (x) { return evalNode(x, e); });
    }
    return evalCond(n, e);
  }
  function countConds(n) { if (!n) { return 0; } if (n.items) { return n.items.reduce(function (a, x) { return a + countConds(x); }, 0); } return n.f && (n.o === 'empty' || n.o === 'nempty' || (n.v != null && n.v !== '')) ? 1 : 0; }

  function quickPass(e) {
    for (var k in S.quick) {
      var q = S.quick[k], c = colBy(k);
      if (!c || q == null) { continue; }
      if (Array.isArray(q)) { if (q.length && q.indexOf(gv(c, e)) < 0) { return false; } }
      else {
        var x = c.get(e);
        if (c.t === 'num') { if (q.min !== '' && q.min != null && !(x >= Number(q.min))) { return false; } if (q.max !== '' && q.max != null && !(x <= Number(q.max))) { return false; } }
      }
    }
    return true;
  }
  function quickActive(k) { var q = S.quick[k]; if (!q) { return false; } return Array.isArray(q) ? q.length > 0 : ((q.min !== '' && q.min != null) || (q.max !== '' && q.max != null)); }
  var KPIS = cfg.kpis || [{ k: 'all', l: 'Total', f: function () { return true; } }];

  function baseRows() {
    var q = S.search.trim().toLowerCase();
    var vis = cols();
    return DATA().filter(function (e) {
      if (q) {
        var hay = vis.some(function (c) { return gv(c, e).toLowerCase().indexOf(q) >= 0; });
        if (!hay) { return false; }
      }
      return quickPass(e) && evalNode(S.tree, e);
    });
  }
  function rows() {
    var r = baseRows();
    if (S.kpi && S.kpi !== 'all') { var kf = KPIS.filter(function (x) { return x.k === S.kpi; })[0]; r = r.filter(kf.f); }
    var srt = S.groups.map(function (g) { return { k: g, d: 1 }; }).concat(S.sorts);
    var cs = srt.map(function (s) { return { c: colBy(s.k), d: s.d, g: S.groups.indexOf(s.k) >= 0 }; }).filter(function (x) { return x.c; });
    r.sort(function (a, b) {
      for (var i = 0; i < cs.length; i++) {
        var A = cs[i].g ? gv(cs[i].c, a).toLowerCase() : sk(cs[i].c, a), B = cs[i].g ? gv(cs[i].c, b).toLowerCase() : sk(cs[i].c, b);
        if (A === B) { continue; }
        if (A == null) { return 1; } if (B == null) { return -1; }
        return (A < B ? -1 : 1) * cs[i].d;
      }
      return 0;
    });
    return r;
  }

  /* ---------------- Render: KPI + barras ---------------- */
  function renderKpis() {
    var base = baseRows();
    var html = KPIS.map(function (k) {
      var n = base.filter(k.f).length;
      return '<div class="kpi ' + (S.kpi === k.k ? 'on' : '') + '" data-act="kpi" data-k="' + k.k + '"><span class="l">' + (k.dot ? '<i class="dot" style="background:' + k.dot + '"></i>' : '') + k.l + '</span><span class="v">' + n + '</span></div>';
    }).join('');
    if (cfg.kpiExtra) { html += cfg.kpiExtra(base); }
    var kb = $id('kpis'); if (kb) { kb.innerHTML = html; }
  }

  function ddBtn(key, icon, label, on, title) {
    return '<button class="cd-tbtn ' + (on ? 'on' : '') + '" data-act="menu" data-k="' + key + '" title="' + (title || '') + '">' + I(icon) + '<span>' + label + '</span></button>';
  }
  function panel(key, inner, cls) {
    if (S.menu !== key) { return ''; }
    return '<div class="dd-overlay" data-act="closeMenu"></div><div class="dd-panel ' + (cls || '') + '">' + inner + '</div>';
  }
  function colOptions(sel, filterFn) {
    return order().map(colBy).filter(filterFn || function () { return true; }).map(function (c) {
      return '<option value="' + c.k + '"' + (c.k === sel ? ' selected' : '') + '>' + h(c.l) + (c.dyn ? ' (a medida)' : '') + '</option>';
    }).join('');
  }

  function renderBars() {
    var nf = countConds(S.tree);
    var b1 = '';
    b1 += '<div class="cd-dd">' + ddBtn('filtros', 'filter', 'Filtros' + (nf ? ' (' + nf + ')' : ''), nf > 0, 'Construye un filtro con condiciones Y/O anidadas') + '</div>';
    // Guardados
    var sv = '<div class="dd-title">Filtros guardados</div>';
    if (!S.saved.length) { sv += '<div class="dd-empty">No hay filtros guardados.</div>'; }
    S.saved.forEach(function (f) {
      sv += '<div class="saved-row"><button class="saved-apply" data-act="applySaved" data-id="' + f.id + '"><span style="font-weight:' + (S.activeSaved === f.id ? 800 : 600) + '">' + (S.activeSaved === f.id ? '\u2713 ' : '') + h(f.nombre) + '</span><small>Autor: ' + h(f.autor) + '</small></button>' +
        '<button class="saved-ico" title="Renombrar" data-act="renameSaved" data-id="' + f.id + '">' + I('edit') + '</button><button class="saved-ico" title="Eliminar" data-act="delSaved" data-id="' + f.id + '">' + I('trash') + '</button></div>';
    });
    sv += '<div class="dd-sep"></div><button class="dd-add" data-act="saveCurrent">' + I('bookmark', 12) + ' Guardar filtros actuales\u2026</button>';
    b1 += '<div class="cd-dd">' + ddBtn('saved', 'bookmark', 'Guardados (' + S.saved.length + ')', !!S.activeSaved, 'Filtros guardados del equipo') + panel('saved', sv, '') + '</div>';
    b1 += '<span class="cd-sep"></span>';
    // filtros rapidos
    b1 += '<div class="qf-bar">';
    S.pinned.forEach(function (k) {
      var c = colBy(k); if (!c) { return; }
      var act = quickActive(k), q = S.quick[k];
      var sum = act ? (Array.isArray(q) ? (q.length === 1 ? q[0] : q.length + ' valores') : ((q.min || '\u2026') + ' \u2013 ' + (q.max || '\u2026'))) : '';
      b1 += '<div class="cd-dd"><div class="qf-chip ' + (act ? 'on' : '') + '"><button class="qf-main" data-act="menu" data-k="qf:' + k + '">' + h(c.l) + (act ? ': <b>' + h(sum) + '</b>' : '') + ' <span class="qf-caret">\u25be</span></button>' +
        (act ? '<button class="qf-x" title="Quitar este filtro" data-act="qfClear" data-k="' + k + '">\u00d7</button>' : '') + '</div>' + panel('qf:' + k, quickPanel(c)) + '</div>';
    });
    var pinMenu = '<div class="dd-title">Anclar campo como filtro r\u00e1pido</div>' + order().map(colBy).map(function (c) {
      var on = S.pinned.indexOf(c.k) >= 0;
      return '<button class="dd-item ' + (on ? 'on' : '') + '" data-act="togglePin" data-k="' + c.k + '">' + I(on ? 'check' : 'pin') + h(c.l) + (c.dyn ? ' <span class="tag-dyn">A MEDIDA</span>' : '') + '</button>';
    }).join('');
    b1 += '<div class="cd-dd"><button class="qf-pin" data-act="menu" data-k="pin">+ Anclar</button>' + panel('pin', pinMenu) + '</div>';
    b1 += '</div>';
    var anyQuick = Object.keys(S.quick).some(quickActive);
    if (nf || anyQuick || S.kpi || S.search) {
      b1 += '<span class="cd-filter-active">' + rows().length + ' de ' + DATA().length + ' ' + NOUN[1] + (S.activeSaved ? ' \u00b7 ' + h((S.saved.filter(function (x) { return x.id === S.activeSaved; })[0] || {}).nombre || '') : '') + '</span><button class="cd-link" data-act="clearAll">Limpiar</button>';
    }
    b1 += '<span class="cd-spacer"></span><label class="cd-search">' + I('search') + '<input id="' + P + 'gsearch" placeholder="Buscar en todas las columnas\u2026" value="' + h(S.search) + '" data-on="input:search"></label>';
    $id('bar1').innerHTML = b1;

    var b2 = '';
    // Ordenar
    var so = '<div class="dd-title">Ordenar por</div>';
    if (!S.sorts.length) { so += '<div class="dd-empty">Sin orden aplicado.</div>'; }
    S.sorts.forEach(function (s, i) {
      so += '<div class="dd-row"><select class="in" style="flex:1" data-on="change:sortField" data-i="' + i + '">' + colOptions(s.k) + '</select><button class="dd-dir" data-act="sortDir" data-i="' + i + '">' + (s.d > 0 ? 'A\u2192Z' : 'Z\u2192A') + '</button><button class="dd-del" data-act="sortDel" data-i="' + i + '">\u00d7</button></div>';
    });
    so += '<button class="dd-add" data-act="sortAdd">+ Agregar orden</button>';
    b2 += '<div class="cd-dd">' + ddBtn('sort', 'sort', 'Ordenar' + (S.sorts.length ? ' (' + S.sorts.length + ')' : ''), S.sorts.length > 0, 'Ordenar por una o varias columnas') + panel('sort', so) + '</div>';
    // Agrupar
    var gr = '<div class="dd-title">Agrupar por</div>';
    if (!S.groups.length) { gr += '<div class="dd-empty">Sin agrupaci\u00f3n. Al agrupar ves cantidad, vencidos y valor por grupo.</div>'; }
    S.groups.forEach(function (g, i) {
      gr += '<div class="dd-row"><span class="muted" style="font-size:11px;width:16px">' + (i + 1) + '.</span><select class="in" style="flex:1" data-on="change:groupField" data-i="' + i + '">' + colOptions(g) + '</select><button class="dd-del" data-act="groupDel" data-i="' + i + '">\u00d7</button></div>';
    });
    if (S.groups.length < 3) { gr += '<button class="dd-add" data-act="groupAdd">+ Agregar agrupaci\u00f3n</button>'; }
    b2 += '<div class="cd-dd">' + ddBtn('group', 'group', 'Agrupar' + (S.groups.length ? ' (' + S.groups.length + ')' : ''), S.groups.length > 0, 'Agrupar (subtotales y cantidad de registros)') + panel('group', gr) + '</div>';
    // Columnas
    var co = '<div class="dd-title">Columnas (tambi\u00e9n puedes arrastrar el encabezado)</div><div class="collist">';
    var ord = order();
    ord.forEach(function (k, i) {
      var c = colBy(k), on = S.hidden.indexOf(k) < 0;
      co += '<div class="colit"><button class="col-mv" data-act="colMv" data-i="' + i + '" data-d="-1" ' + (i === 0 ? 'disabled' : '') + '>\u25b2</button><button class="col-mv" data-act="colMv" data-i="' + i + '" data-d="1" ' + (i === ord.length - 1 ? 'disabled' : '') + '>\u25bc</button>' +
        '<span class="col-name">' + h(c.l) + (c.dyn ? ' <span class="tag-dyn">A MEDIDA</span>' : '') + '</span><button class="col-eye ' + (on ? 'on' : '') + '" data-act="colEye" data-k="' + k + '">' + (on ? 'Visible' : 'Oculta') + '</button></div>';
    });
    co += '</div><div style="display:flex;gap:6px;margin-top:8px;padding-top:8px;border-top:1px solid var(--line)"><button class="btn btn-sm" style="flex:1" data-act="colAll">Mostrar todas</button><button class="btn btn-sm" style="flex:1" data-act="colReset">Restablecer</button></div>';
    var nh = S.hidden.length;
    b2 += '<div class="cd-dd">' + ddBtn('cols', 'columns', 'Columnas' + (nh ? ' (' + (ord.length - nh) + '/' + ord.length + ')' : ''), false, 'Mover, mostrar u ocultar columnas') + panel('cols', co, '') + '</div>';
    // Columnas fijas
    var fz = '<div class="dd-title">Columnas fijas al desplazar</div>' + [0, 1, 2, 3].map(function (n) {
      return '<button class="dd-item ' + (S.frozen === n ? 'on' : '') + '" data-act="frozen" data-n="' + n + '">' + (n === 0 ? 'Ninguna' : 'Primeras ' + n + ': ' + visible().slice(0, n).map(function (c) { return c.l; }).join(', ')) + '</button>';
    }).join('');
    b2 += '<div class="cd-dd">' + ddBtn('frozen', 'pin', 'Columnas fijas' + (S.frozen ? ' (' + S.frozen + ')' : ''), S.frozen > 0) + panel('frozen', fz) + '</div>';
    if (cfg.camposAct) { b2 += '<button class="cd-tbtn" data-act="' + cfg.camposAct + '" title="Crear campos a medida que se vuelven columnas de la grilla">' + I('plus') + '<span>Campos</span></button>'; }
    b2 += '<span class="cd-sep"></span>';
    b2 += '<button class="cd-tbtn" data-act="expandAll" ' + (S.groups.length ? '' : 'disabled') + '>' + I('expand') + '<span>Expandir todo</span></button>';
    b2 += '<button class="cd-tbtn" data-act="collapseAll" ' + (S.groups.length ? '' : 'disabled') + '>' + I('collapse') + '<span>Colapsar todo</span></button>';
    b2 += '<span class="cd-sep"></span>';
    b2 += '<button class="cd-tbtn" data-act="csv">' + I('file') + '<span>CSV</span></button>';
    b2 += '<button class="cd-tbtn" data-act="excel">' + I('download') + '<span>Exportar Excel</span></button>';
    b2 += '<span class="cd-spacer"></span>';
    if (cfg.card) { b2 += '<div class="seg"><button class="' + (S.view === 'tabla' ? 'on' : '') + '" data-act="view" data-v="tabla">' + I('table') + 'Tabla</button><button class="' + (S.view === 'tarjetas' ? 'on' : '') + '" data-act="view" data-v="tarjetas">' + I('grid') + 'Tarjetas</button></div>'; }
    $id('bar2').innerHTML = b2;
  }

  function quickPanel(c) {
    var q = S.quick[c.k];
    var head = '<div class="dd-title">' + h(c.l) + '</div>';
    if (c.t === 'num') {
      return head + '<div class="qf-range"><label>M\u00ednimo<input class="in" type="number" value="' + h(q && q.min || '') + '" data-on="change:qfRange" data-k="' + c.k + '" data-p="min"></label><label>M\u00e1ximo<input class="in" type="number" value="' + h(q && q.max || '') + '" data-on="change:qfRange" data-k="' + c.k + '" data-p="max"></label></div>';
    }
    return head + '<input class="in" style="width:100%" placeholder="Buscar valor\u2026" data-on="input:qfSearch" data-k="' + c.k + '"><div class="qf-list" id="qfl">' + quickList(c, '') + '</div>';
  }
  function quickList(c, s) {
    var counts = {};
    DATA().forEach(function (e) { var v = gv(c, e); counts[v] = (counts[v] || 0) + 1; });
    var sel = Array.isArray(S.quick[c.k]) ? S.quick[c.k] : [];
    var keys = Object.keys(counts).sort();
    if (c.order) { keys = c.order.filter(function (x) { return counts[x]; }); }
    keys = keys.filter(function (k) { return !s || k.toLowerCase().indexOf(s.toLowerCase()) >= 0; });
    if (!keys.length) { return '<div class="dd-empty">Sin valores.</div>'; }
    return keys.map(function (k) {
      return '<label class="qf-check"><input type="checkbox" ' + (sel.indexOf(k) >= 0 ? 'checked' : '') + ' data-on="change:qfToggle" data-k="' + c.k + '" data-v="' + h(k) + '"><span>' + h(k) + '</span><span class="c">' + counts[k] + '</span></label>';
    }).join('');
  }

  /* ---------------- Render: grilla ---------------- */
  function groupSummary(list) { return cfg.groupSummary ? cfg.groupSummary(list) : ''; }
  function renderGrid() {
    var vis = visible(), r = rows();
    var gc = $id('gcount'); if (gc) { gc.textContent = r.length + ' ' + (r.length === 1 ? NOUN[0] : NOUN[1]) + ' \u00b7 ' + vis.length + ' columnas visibles'; }
    if (S.view === 'tarjetas') { renderCards(r); return; }
    var th = vis.map(function (c, i) {
      var s = S.sorts.filter(function (x) { return x.k === c.k; })[0];
      return '<th draggable="true" data-col="' + c.k + '" class="' + (c.t === 'num' ? 'num ' : '') + (i < S.frozen ? 'frz ' + (i === S.frozen - 1 ? 'frz-last' : '') : '') + '"><span class="th"><span data-act="hsort" data-k="' + c.k + '" style="cursor:pointer" title="Clic: ordenar \u00b7 Shift+clic: agregar orden">' + h(c.l) + '</span>' +
        (s ? '<span class="sort">' + (s.d > 0 ? '\u25b2' : '\u25bc') + '</span>' : '') + (c.dyn ? '<span class="tag-dyn" title="Campo a medida">A</span>' : '') +
        '<button class="caret" data-act="colMenu" data-k="' + c.k + '">\u25be</button></span></th>';
    }).join('');
    var body = '';
    if (!r.length) {
      body = '<tr><td colspan="' + vis.length + '" style="padding:40px;text-align:center;color:var(--ink-3)">Ning\u00fan registro coincide con los filtros. <button class="cd-link" data-act="clearAll">Limpiar filtros</button></td></tr>';
    } else if (!S.groups.length) {
      body = r.map(function (e) { return rowHtml(e, vis); }).join('');
    } else {
      body = groupHtml(r, 0, '', vis);
    }
    body += '<tr class="sub-grand"><td colspan="' + vis.length + '">Total general: ' + r.length + ' ' + NOUN[1] + (cfg.grand ? cfg.grand(r) : '') + '</td></tr>';
    $id('gridbox').innerHTML = '<div class="grid-wrap" id="' + P + 'gwrap"><table class="cd-grid"><thead><tr>' + th + '</tr></thead><tbody>' + body + '</tbody></table></div>';
    applyFrozen();
    wireDrag();
  }
  function rowHtml(e, vis) {
    var mk = S.marks[e.id];
    return '<tr class="row ' + (mk ? 'mk' : '') + '" style="' + (mk ? '--mk:' + mk + ';background:' + mk + '14' : '') + '" data-act="' + (cfg.open || 'noop') + '" data-id="' + e.id + '" data-ctx="' + e.id + '" data-grid="' + cfg.key + '">' + vis.map(function (c, i) {
      return '<td class="' + (c.t === 'num' ? 'num ' : '') + (i < S.frozen ? 'frz ' + (i === S.frozen - 1 ? 'frz-last' : '') : '') + '">' + (c.cell ? c.cell(e) : h(gv(c, e) === '(vac\u00edo)' ? '' : gv(c, e))) + '</td>';
    }).join('') + '</tr>';
  }
  function groupHtml(list, lvl, path, vis) {
    var c = colBy(S.groups[lvl]);
    var buckets = [], map = {};
    list.forEach(function (e) { var k = gv(c, e); if (!map[k]) { map[k] = []; buckets.push(k); } map[k].push(e); });
    return buckets.map(function (k) {
      var p = path + '|' + c.k + '=' + k, closed = !!S.collapsed[p];
      var head = '<tr class="grp l' + (lvl + 1) + (closed ? ' closed' : '') + '" data-act="toggleGroup" data-p="' + h(p) + '"><td colspan="' + vis.length + '"><span class="grp-in" style="padding-left:' + (lvl * 18) + 'px"><span class="grp-tw">\u25be</span><span class="muted" style="font-weight:600">' + h(c.l) + ':</span> ' + h(k) + ' <span class="grp-n">' + map[k].length + '</span></span>' + groupSummary(map[k]) + '</td></tr>';
      if (closed) { return head; }
      return head + (lvl + 1 < S.groups.length ? groupHtml(map[k], lvl + 1, p, vis) : map[k].map(function (e) { return rowHtml(e, vis); }).join(''));
    }).join('');
  }
  function applyFrozen() {
    if (!S.frozen) { return; }
    var ths = M.$$('#' + P + 'gwrap thead th'), left = 0, lefts = [];
    for (var i = 0; i < S.frozen && i < ths.length; i++) { lefts.push(left); ths[i].style.left = left + 'px'; left += ths[i].offsetWidth; }
    M.$$('#' + P + 'gwrap tbody tr.row').forEach(function (tr) { for (var j = 0; j < lefts.length; j++) { if (tr.children[j]) { tr.children[j].style.left = lefts[j] + 'px'; } } });
  }
  var dragK = null;
  function wireDrag() {
    M.$$('#' + P + 'gwrap thead th').forEach(function (th) {
      th.addEventListener('dragstart', function (e) { dragK = th.getAttribute('data-col'); e.dataTransfer.effectAllowed = 'move'; });
      th.addEventListener('dragover', function (e) { e.preventDefault(); th.classList.add('over'); });
      th.addEventListener('dragleave', function () { th.classList.remove('over'); });
      th.addEventListener('drop', function (e) {
        e.preventDefault(); th.classList.remove('over');
        var to = th.getAttribute('data-col');
        if (!dragK || dragK === to) { return; }
        var o = order(); o.splice(o.indexOf(dragK), 1); o.splice(o.indexOf(to), 0, dragK);
        persist(); render(); M.toast('Columna movida');
      });
    });
  }
  function renderCards(r) {
    var html = '<div class="cards">';
    r.forEach(function (e) { html += cfg.card(e); });
    if (!r.length) { html += '<div class="muted" style="padding:30px">Ning\u00fan registro coincide.</div>'; }
    $id('gridbox').innerHTML = html + '</div>';
  }

  function render() { M.G = api; renderKpis(); renderBars(); renderGrid(); if (cfg.after) { cfg.after(); } }
  function closeMenus() { if (S.menu) { S.menu = null; renderBars(); return true; } return false; }

  /* ---------------- Acciones ---------------- */
  ACT.menu = function (el) { var k = el.getAttribute('data-k'); if (k === 'filtros') { openFilterBuilder(); return; } S.menu = S.menu === k ? null : k; renderBars(); var inp = M.$('.dd-panel input.in'); if (inp && k.indexOf('qf:') === 0) { inp.focus(); } };
  ACT.closeMenu = function () { S.menu = null; renderBars(); };
  ON.search = function (el) { S.search = el.value; renderKpis(); renderGrid(); var cnt = M.$('#' + P + 'bar1 .cd-filter-active'); if (!cnt && S.search) { renderBars(); var i = $id('gsearch'); i.focus(); i.setSelectionRange(i.value.length, i.value.length); } };
  ACT.kpi = function (el) { var k = el.getAttribute('data-k'); S.kpi = (S.kpi === k || k === 'all') ? null : k; render(); };
  ACT.clearAll = function () { S.quick = {}; S.tree = null; S.kpi = null; S.search = ''; S.activeSaved = null; S.menu = null; render(); };
  ACT.qfClear = function (el) { delete S.quick[el.getAttribute('data-k')]; S.activeSaved = null; render(); };
  ON.qfToggle = function (el) {
    var k = el.getAttribute('data-k'), v = el.getAttribute('data-v');
    var a = Array.isArray(S.quick[k]) ? S.quick[k] : (S.quick[k] = []);
    var i = a.indexOf(v); if (i >= 0) { a.splice(i, 1); } else { a.push(v); }
    S.activeSaved = null; renderKpis(); renderGrid();
    // refrescar solo el resumen del chip sin cerrar el panel
    var keep = S.menu; renderBars(); S.menu = keep;
  };
  ON.qfSearch = function (el) { M.$('#qfl').innerHTML = quickList(colBy(el.getAttribute('data-k')), el.value); };
  ON.qfRange = function (el) { var k = el.getAttribute('data-k'); var q = S.quick[k] && !Array.isArray(S.quick[k]) ? S.quick[k] : (S.quick[k] = {}); q[el.getAttribute('data-p')] = el.value; renderKpis(); renderGrid(); renderBars(); };
  ACT.togglePin = function (el) { var k = el.getAttribute('data-k'), i = S.pinned.indexOf(k); if (i >= 0) { S.pinned.splice(i, 1); delete S.quick[k]; } else { S.pinned.push(k); } persist(); renderBars(); };
  // ordenar
  ON.sortField = function (el) { S.sorts[+el.getAttribute('data-i')].k = el.value; renderGrid(); renderBars(); };
  ACT.sortDir = function (el) { var s = S.sorts[+el.getAttribute('data-i')]; s.d = -s.d; renderGrid(); renderBars(); };
  ACT.sortDel = function (el) { S.sorts.splice(+el.getAttribute('data-i'), 1); renderGrid(); renderBars(); };
  ACT.sortAdd = function () { var used = S.sorts.map(function (s) { return s.k; }); var c = order().filter(function (k) { return used.indexOf(k) < 0; })[0]; S.sorts.push({ k: c, d: 1 }); renderGrid(); renderBars(); };
  ACT.hsort = function (el, ev) {
    var k = el.getAttribute('data-k'), s = S.sorts.filter(function (x) { return x.k === k; })[0];
    if (ev.shiftKey) { if (s) { s.d = -s.d; } else { S.sorts.push({ k: k, d: 1 }); } }
    else { S.sorts = [{ k: k, d: s && S.sorts.length === 1 ? -s.d : 1 }]; }
    renderGrid(); renderBars();
  };
  // agrupar
  ON.groupField = function (el) { S.groups[+el.getAttribute('data-i')] = el.value; S.collapsed = {}; render(); };
  ACT.groupDel = function (el) { S.groups.splice(+el.getAttribute('data-i'), 1); S.collapsed = {}; render(); };
  ACT.groupAdd = function () { var c = (cfg.groupable || order()).filter(function (k) { return S.groups.indexOf(k) < 0; })[0]; S.groups.push(c); render(); };
  ACT.toggleGroup = function (el) { var p = el.getAttribute('data-p'); S.collapsed[p] = !S.collapsed[p]; renderGrid(); };
  ACT.expandAll = function () { S.collapsed = {}; renderGrid(); };
  ACT.collapseAll = function () {
    var r = rows(), c = colBy(S.groups[0]);
    r.forEach(function (e) { S.collapsed['|' + c.k + '=' + gv(c, e)] = true; });
    renderGrid();
  };
  // columnas
  ACT.colMv = function (el) { var o = order(), i = +el.getAttribute('data-i'), d = +el.getAttribute('data-d'); var t = o[i]; o[i] = o[i + d]; o[i + d] = t; persist(); renderBars(); renderGrid(); };
  ACT.colEye = function (el) { var k = el.getAttribute('data-k'), i = S.hidden.indexOf(k); if (i >= 0) { S.hidden.splice(i, 1); } else { S.hidden.push(k); } persist(); renderBars(); renderGrid(); };
  ACT.colAll = function () { S.hidden = []; persist(); renderBars(); renderGrid(); };
  ACT.colReset = function () { S.hidden = (cfg.hidden || []).slice(); S.order = null; M.save(K + 'order', null); order(); persist(); renderBars(); renderGrid(); };
  ACT.frozen = function (el) { S.frozen = +el.getAttribute('data-n'); S.menu = null; renderBars(); renderGrid(); };
  ACT.view = function (el) { S.view = el.getAttribute('data-v'); renderBars(); renderGrid(); };

  // menu contextual de columna (caret)
  ACT.colMenu = function (el, ev) {
    ev.stopPropagation();
    var k = el.getAttribute('data-k'), c = colBy(k), r = el.getBoundingClientRect();
    ctx(r.left, r.bottom + 4, '<div class="dd-title">' + h(c.l) + '</div>' +
      '<button class="dd-item" data-act="cSort" data-k="' + k + '" data-d="1">' + I('up') + 'Ordenar ascendente</button>' +
      '<button class="dd-item" data-act="cSort" data-k="' + k + '" data-d="-1">' + I('down') + 'Ordenar descendente</button>' +
      '<button class="dd-item" data-act="cGroup" data-k="' + k + '">' + I('group') + 'Agrupar por esta columna</button>' +
      '<button class="dd-item" data-act="cPin" data-k="' + k + '">' + I('pin') + (S.pinned.indexOf(k) >= 0 ? 'Quitar de filtros r\u00e1pidos' : 'Anclar como filtro r\u00e1pido') + '</button>' +
      '<button class="dd-item" data-act="cFreeze" data-k="' + k + '">' + I('panel') + 'Fijar hasta esta columna</button>' +
      '<div class="dd-sep"></div><button class="dd-item" data-act="cHide" data-k="' + k + '">' + I('eye') + 'Ocultar columna</button>');
  };
  function ctx(x, y, html) {
    M.$$('.ctx, .ctx-ov').forEach(function (n) { n.remove(); });
    var ov = document.createElement('div'); ov.className = 'dd-overlay ctx-ov'; ov.onclick = function () { ov.remove(); box.remove(); };
    var box = document.createElement('div'); box.className = 'ctx'; box.innerHTML = html;
    box.style.left = Math.min(x, window.innerWidth - 230) + 'px'; box.style.top = Math.min(y, window.innerHeight - 260) + 'px';
    box.addEventListener('click', function (e) { if (e.target.closest('[data-act]')) { setTimeout(function () { ov.remove(); box.remove(); }, 0); } });
    document.body.appendChild(ov); document.body.appendChild(box);
  }
  ACT.cSort = function (el) { S.sorts = [{ k: el.getAttribute('data-k'), d: +el.getAttribute('data-d') }]; render(); };
  ACT.cGroup = function (el) { var k = el.getAttribute('data-k'); if (S.groups.indexOf(k) < 0) { S.groups.push(k); } S.collapsed = {}; render(); };
  ACT.cPin = function (el) { ACT.togglePin(el); };
  ACT.cHide = function (el) { S.hidden.push(el.getAttribute('data-k')); persist(); render(); };
  ACT.cFreeze = function (el) { var k = el.getAttribute('data-k'); S.frozen = Math.min(4, visible().map(function (c) { return c.k; }).indexOf(k) + 1); render(); };

  // marcador de color por fila (clic derecho): lo invoca el despachador global
  function rowCtx(e, id) {
    var sw = ['#E11D48', '#C77A06', '#EAB308', '#16A34A', '#2563EB', '#7C3AED', '#64748B'].map(function (c) { return '<button style="background:' + c + '" data-act="mark" data-id="' + id + '" data-c="' + c + '"></button>'; }).join('');
    ctx(e.clientX, e.clientY, '<div class="dd-title">Marcar fila</div><div class="sw">' + sw + '</div><button class="dd-item" data-act="mark" data-id="' + id + '" data-c="">' + I('x') + 'Quitar marca</button>' + (cfg.ctxItems ? '<div class="dd-sep"></div>' + cfg.ctxItems(id) : ''));
  }
  ACT.mark = function (el) { var id = el.getAttribute('data-id'), c = el.getAttribute('data-c'); if (c) { S.marks[id] = c; } else { delete S.marks[id]; } persist(); renderGrid(); };

  /* ---------------- Guardados ---------------- */
  ACT.applySaved = function (el) {
    var f = S.saved.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0];
    S.quick = JSON.parse(JSON.stringify(f.quick || {})); S.tree = f.tree ? JSON.parse(JSON.stringify(f.tree)) : null;
    Object.keys(S.quick).forEach(function (k) { if (S.pinned.indexOf(k) < 0) { S.pinned.push(k); } });
    S.activeSaved = f.id; S.menu = null; S.kpi = null; render(); M.toast('Filtro \u201c' + h(f.nombre) + '\u201d aplicado');
  };
  ACT.saveCurrent = function () {
    S.menu = null; renderBars();
    M.promptModal('Guardar filtro', 'Nombre del filtro (visible para el equipo)', 'Mi vista filtrada', function (name) {
      var f = { id: M.uid('sf'), nombre: name, autor: M.ME.nombre, quick: JSON.parse(JSON.stringify(S.quick)), tree: S.tree ? JSON.parse(JSON.stringify(S.tree)) : null };
      S.saved.push(f); S.activeSaved = f.id; persist(); render(); M.toast('Filtro guardado');
    });
  };
  ACT.renameSaved = function (el) {
    var f = S.saved.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0];
    M.promptModal('Renombrar filtro', 'Nombre', f.nombre, function (n) { f.nombre = n; persist(); renderBars(); });
  };
  ACT.delSaved = function (el) { var id = el.getAttribute('data-id'); S.saved = S.saved.filter(function (x) { return x.id !== id; }); if (S.activeSaved === id) { S.activeSaved = null; } persist(); renderBars(); };

  /* ---------------- Constructor de filtros Y/O ---------------- */
  var draft = null;
  var openFilterBuilder = function () {
    S.menu = null; renderBars();
    draft = S.tree ? JSON.parse(JSON.stringify(S.tree)) : { op: 'and', items: [{ f: cfg.defaultField, o: 'eq', v: '' }] };
    M.modal('<div class="modal-head"><div class="module-icon">' + I('filter') + '</div><div><h3>Constructor de filtros</h3><p>Combina condiciones con Y / O y anida grupos. Se puede guardar para el equipo.</p></div><button class="modal-x" data-act="closeModal">\u00d7</button></div>' +
      '<div class="modal-body" id="fb-body"></div>' +
      '<div class="modal-foot"><button class="btn btn-ghost" data-act="fbClear">' + I('trash') + 'Vaciar</button><span class="sp"></span><button class="btn" data-act="fbSaveAs">' + I('bookmark') + 'Aplicar y guardar\u2026</button><button class="btn btn-primary" data-act="fbApply">Aplicar filtro</button></div>', 'md');
    fbRender();
  };
  function nodeAt(path) { var n = draft; if (path === '') { return n; } path.split('.').forEach(function (i) { n = n.items[+i]; }); return n; }
  function fbGroup(n, path, depth) {
    var html = '<div class="fb-group"><div class="fb-gh"><div class="fb-andor"><button class="' + (n.op === 'and' ? 'on' : '') + '" data-act="fbOp" data-p="' + path + '" data-v="and">Y</button><button class="' + (n.op === 'or' ? 'on' : '') + '" data-act="fbOp" data-p="' + path + '" data-v="or">O</button></div>' +
      '<span class="muted" style="font-size:12px">' + (n.op === 'and' ? 'Deben cumplirse todas' : 'Basta con una') + '</span><span class="cd-spacer"></span>' +
      (depth > 0 ? '<button class="dd-del" data-act="fbDel" data-p="' + path + '" title="Quitar grupo">\u00d7</button>' : '') + '</div>';
    n.items.forEach(function (it, i) {
      var p = path === '' ? String(i) : path + '.' + i;
      if (it.items) { html += fbGroup(it, p, depth + 1); return; }
      var c = colBy(it.f) || colBy(cfg.defaultField), ops = M.OPS[c.t] || M.OPS.text;
      var valIn;
      if (it.o === 'empty' || it.o === 'nempty') { valIn = '<span></span>'; }
      else if (c.t === 'date' && it.o !== 'next') { valIn = '<input class="in" type="date" value="' + h(it.v) + '" data-on="change:fbSet" data-p="' + p + '" data-x="v">'; }
      else if (c.t === 'text') {
        var vals = {}; DATA().forEach(function (e) { vals[gv(c, e)] = 1; });
        valIn = '<input class="in" list="dl-' + p + '" value="' + h(it.v) + '" placeholder="Valor" data-on="input:fbSet" data-p="' + p + '" data-x="v"><datalist id="dl-' + p + '">' + Object.keys(vals).sort().map(function (v) { return '<option value="' + h(v) + '">'; }).join('') + '</datalist>';
      } else { valIn = '<input class="in" type="number" value="' + h(it.v) + '" placeholder="' + (it.o === 'next' ? 'D\u00edas' : 'Valor') + '" data-on="input:fbSet" data-p="' + p + '" data-x="v">'; }
      html += '<div class="fb-cond"><select class="in" data-on="change:fbSet" data-p="' + p + '" data-x="f">' + colOptions(it.f) + '</select>' +
        '<select class="in" data-on="change:fbSet" data-p="' + p + '" data-x="o">' + ops.map(function (o) { return '<option value="' + o[0] + '"' + (o[0] === it.o ? ' selected' : '') + '>' + o[1] + '</option>'; }).join('') + '</select>' +
        valIn + '<button class="dd-del" data-act="fbDel" data-p="' + p + '">\u00d7</button></div>';
    });
    html += '<div class="fb-acts"><button class="btn btn-sm" data-act="fbAdd" data-p="' + path + '">' + I('plus') + 'Condici\u00f3n</button>' + (depth < 2 ? '<button class="btn btn-sm btn-ghost" data-act="fbAddG" data-p="' + path + '">' + I('layers') + 'Grupo anidado</button>' : '') + '</div></div>';
    return html;
  }
  function fbRender() {
    var cnt = DATA().filter(function (e) { return evalNode(draft, e); }).length;
    M.$('#fb-body').innerHTML = fbGroup(draft, '', 0) + '<div class="note" style="margin-top:6px">' + I('eye') + '<span>Con este filtro quedan <b>' + cnt + '</b> de ' + DATA().length + ' ' + NOUN[1] + ' (antes de filtros r\u00e1pidos y b\u00fasqueda).</span></div>';
  }
  ACT.fbOp = function (el) { nodeAt(el.getAttribute('data-p')).op = el.getAttribute('data-v'); fbRender(); };
  ACT.fbAdd = function (el) { nodeAt(el.getAttribute('data-p')).items.push({ f: cfg.defaultField, o: 'eq', v: '' }); fbRender(); };
  ACT.fbAddG = function (el) { nodeAt(el.getAttribute('data-p')).items.push({ op: 'or', items: [{ f: cfg.defaultField, o: 'eq', v: '' }] }); fbRender(); };
  ACT.fbDel = function (el) { var p = el.getAttribute('data-p').split('.'), i = +p.pop(); nodeAt(p.join('.')).items.splice(i, 1); fbRender(); };
  ON.fbSet = function (el, ev) {
    var n = nodeAt(el.getAttribute('data-p')), x = el.getAttribute('data-x');
    n[x] = el.value;
    if (x === 'f') { var c = colBy(el.value); n.o = (M.OPS[c.t] || M.OPS.text)[0][0]; n.v = ''; fbRender(); return; }
    if (x === 'o' || ev.type === 'change') { fbRender(); return; }
    var cnt = DATA().filter(function (e) { return evalNode(draft, e); }).length;
    var b = M.$('#fb-body .note b'); if (b) { b.textContent = cnt; }
  };
  ACT.fbClear = function () { draft = { op: 'and', items: [] }; fbRender(); };
  ACT.fbApply = function (el) { S.tree = countConds(draft) ? draft : null; S.activeSaved = null; M.closeModal(el.closest('.modal-bg')); render(); };
  ACT.fbSaveAs = function (el) { ACT.fbApply(el); ACT.saveCurrent(); };

  /* ---------------- Exportar ---------------- */
  function exportData() {
    var vis = visible(), r = rows();
    var head = vis.map(function (c) { return c.l; });
    if (S.groups.length) { head = S.groups.map(function (g) { return 'Grupo: ' + colBy(g).l; }).concat(head); }
    var data = r.map(function (e) {
      var line = vis.map(function (c) {
        var v = c.get(e);
                if (c.t === 'date') { return v ? M.fd(v) : ''; }
        if (c.t === 'num') { return v == null ? '' : Number(v); }
        return v == null ? '' : (Array.isArray(v) ? v.join(', ') : v);
      });
      return S.groups.length ? S.groups.map(function (g) { return gv(colBy(g), e); }).concat(line) : line;
    });
    return { head: head, data: data };
  }
  function download(name, mime, content) {
    var blob = new Blob(['\ufeff' + content], { type: mime });
    var a = document.createElement('a'); a.href = URL.createObjectURL(blob); a.download = name; document.body.appendChild(a); a.click();
    setTimeout(function () { URL.revokeObjectURL(a.href); a.remove(); }, 500);
  }
  ACT.csv = function () {
    var x = exportData();
    var q = function (v) { v = String(v); return /[";\n]/.test(v) ? '"' + v.replace(/"/g, '""') + '"' : v; };
    download((cfg.file || 'grilla') + '.csv', 'text/csv;charset=utf-8', [x.head].concat(x.data).map(function (r) { return r.map(q).join(';'); }).join('\r\n'));
    M.toast('CSV generado: ' + x.data.length + ' filas');
  };
  ACT.excel = function () {
    var x = exportData();
    var esc = function (v) { return String(v).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;'); };
    var cell = function (v, st) { return '<Cell' + (st ? ' ss:StyleID="' + st + '"' : '') + '><Data ss:Type="' + (typeof v === 'number' ? 'Number' : 'String') + '">' + esc(v) + '</Data></Cell>'; };
    var xml = '<?xml version="1.0"?><?mso-application progid="Excel.Sheet"?><Workbook xmlns="urn:schemas-microsoft-com:office:spreadsheet" xmlns:ss="urn:schemas-microsoft-com:office:spreadsheet">' +
      '<Styles><Style ss:ID="h"><Font ss:Bold="1" ss:Color="#FFFFFF"/><Interior ss:Color="#1B1B1E" ss:Pattern="Solid"/></Style></Styles><Worksheet ss:Name="Datos"><Table>' +
      '<Row>' + x.head.map(function (v) { return cell(v, 'h'); }).join('') + '</Row>' +
      x.data.map(function (r) { return '<Row>' + r.map(function (v) { return cell(v); }).join('') + '</Row>'; }).join('') +
      '</Table><WorksheetOptions xmlns="urn:schemas-microsoft-com:office:excel"><FreezePanes/><FrozenNoSplit/><SplitHorizontal>1</SplitHorizontal><TopRowBottomPane>1</TopRowBottomPane></WorksheetOptions></Worksheet></Workbook>';
    download((cfg.file || 'grilla') + '.xls', 'application/vnd.ms-excel', xml);
    M.toast('Excel generado: ' + x.data.length + ' ' + NOUN[1] + ', ' + x.head.length + ' columnas' + (S.groups.length ? ' (con columnas de agrupaci\u00f3n)' : ''));
  };
  var api = { cfg: cfg, S: S, A: ACT, O: ON, render: render, rows: rows, cols: cols, colBy: colBy, gv: gv, closeMenus: closeMenus, rowCtx: rowCtx, persist: persist,
    setQuick: function (k, vals) { S.quick[k] = vals; if (S.pinned.indexOf(k) < 0) { S.pinned.push(k); } render(); },
    setSearch: function (s) { S.search = s; render(); }, setGroups: function (g) { S.groups = g; S.collapsed = {}; render(); }, setView: function (v) { S.view = v; render(); } };
  Object.keys(ACT).forEach(function (k) { if (!GACT[k]) { GACT[k] = function (el, ev) { var g = gridOf(el); return g && g.A[k] ? g.A[k](el, ev) : null; }; } });
  Object.keys(ON).forEach(function (k) { if (!GON[k]) { GON[k] = function (el, ev) { var g = gridOf(el); return g && g.O[k] ? g.O[k](el, ev) : null; }; } });
  M.GRIDS[cfg.key] = api;
  return api;
  };
  function gridOf(el) { var w = el && el.closest && el.closest('[data-gridhost]'); return w ? M.GRIDS[w.getAttribute('data-gridhost')] : M.G; }
  M.closeMenus = function () { return M.G ? M.G.closeMenus() : false; };
  document.addEventListener('contextmenu', function (e) {
    var tr = e.target.closest('[data-ctx][data-grid]');
    if (!tr) { return; }
    e.preventDefault();
    var g = M.GRIDS[tr.getAttribute('data-grid')]; if (g) { M.G = g; g.rowCtx(e, tr.getAttribute('data-ctx')); }
  });
  function ctx(x, y, html) {
    M.$$('.ctx, .ctx-ov').forEach(function (n) { n.remove(); });
    var ov = document.createElement('div'); ov.className = 'dd-overlay ctx-ov'; ov.onclick = function () { ov.remove(); box.remove(); };
    var box = document.createElement('div'); box.className = 'ctx'; box.innerHTML = html;
    box.style.left = Math.min(x, window.innerWidth - 230) + 'px'; box.style.top = Math.min(y, window.innerHeight - 260) + 'px';
    box.addEventListener('click', function (e) { if (e.target.closest('[data-act]')) { setTimeout(function () { ov.remove(); box.remove(); }, 0); } });
    document.body.appendChild(ov); document.body.appendChild(box);
  }
  M.ctx = ctx;
  M.promptModal = function (title, label, val, cb) {
    var bg = M.modal('<div class="modal-head"><div><h3>' + title + '</h3></div><button class="modal-x" data-act="closeModal">\u00d7</button></div>' +
      '<div class="modal-body"><div class="fld w6"><label>' + label + '</label><input class="in" id="pm-in" value="' + h(val || '') + '"></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" id="pm-ok">Guardar</button></div>', 'sm');
    var inp = bg.querySelector('#pm-in'); inp.focus(); inp.select();
    function ok() { var v = inp.value.trim(); if (!v) { return; } M.closeModal(bg); cb(v); }
    bg.querySelector('#pm-ok').onclick = ok;
    inp.addEventListener('keydown', function (e) { if (e.key === 'Enter') { ok(); } });
  };

})();
