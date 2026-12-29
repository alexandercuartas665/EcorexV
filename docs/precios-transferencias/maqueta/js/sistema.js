/* =====================================================================
   MAQUETA Precios de Transferencia - PIEZAS DEL SISTEMA ECOREX que el
   modulo usa en vez de construir las suyas (nota 11 del vault):
   - Tablero de tareas del sistema (Tareas / Administrar actividades 000636)
   - Tarea con su flujo (Desc. General, Avanzado, Aplicaciones, Archivos)
   - Flujos del proceso: lista y disenador BPMN (modulo 000291)
   - Formularios: lista y constructor (motor EAV, modulo 000131)
   Replica el prototipo ECOREX.dc.html del vault.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;

  M.TABLERO = { codigo: 'PRY-0071', nombre: 'Precios de Transferencia \u00b7 AG 2025', desc: 'Tablero del sistema donde caen las tareas de los flujos FLW-PT. Sus columnas son las etapas del encargo; las compuertas del flujo deciden si una tarjeta puede avanzar.' };
  M.CONCEPTOS = { DI: 'CAT-PT-01', IL: 'CAT-PT-02', IM: 'CAT-PT-03', CBC: 'CAT-PT-04' };
  M.FORX = { F1: 'FORX-201', F2: 'FORX-202', F3: 'FORX-203', F4: 'FORX-204', F5: 'FORX-205', F6: 'FORX-206', MAT: 'FORX-207', FC3: 'FORX-208' };
  var FC3DEF = { titulo: 'F-C3 \u00b7 Selecci\u00f3n y justificaci\u00f3n del m\u00e9todo', desc: 'Lo diligencia la firma en el an\u00e1lisis econ\u00f3mico: m\u00e9todo elegido, descarte de los dem\u00e1s y conclusi\u00f3n.', secs: { '1': 'M\u00e9todo', '2': 'Descarte de los dem\u00e1s m\u00e9todos' }, dest: { '1': '3.2', '2': '3.2' }, campos: [
    { s: '1', k: 'metodo', l: 'M\u00e9todo seleccionado', t: 'select', ops: ['PC', 'PR', 'CA', 'PU', 'TU'], req: true, w: 3 },
    { s: '1', k: 'pli', l: 'Indicador de rentabilidad (PLI)', t: 'select', ops: ['MB', 'MO', 'MCG', 'ROA'], req: true, w: 3 },
    { s: '1', k: 'just', l: 'Justificaci\u00f3n del m\u00e9todo', t: 'textarea', req: true, w: 6 },
    { s: '2', k: 'dPC', l: 'Por qu\u00e9 se descarta PC', t: 'textarea', req: true, w: 3 },
    { s: '2', k: 'dPR', l: 'Por qu\u00e9 se descarta PR', t: 'textarea', req: true, w: 3 },
    { s: '2', k: 'dCA', l: 'Por qu\u00e9 se descarta CA', t: 'textarea', req: true, w: 3 },
    { s: '2', k: 'dPU', l: 'Por qu\u00e9 se descarta PU', t: 'textarea', req: true, w: 3 }
  ] };
  M.formDef = function (k) { return k === 'FC3' ? FC3DEF : M.FORMS[k]; };
  function seccDe(k) { var d = M.formDef(k), out = [], map = {}; d.campos.forEach(function (c) { var x = c.s || '-'; if (!map[x]) { map[x] = [(d.secs && d.secs[x]) || x, []]; out.push(map[x]); } map[x][1].push(c.k); }); return out; }
  var VAL = { nit: 'Solo d\u00edgitos, 6 a 15', dv: 'M\u00f3dulo 11 de la DIAN (RN-PT-30)', rate: 'Alerta si es mayor que 100 o menor que 0,001 (RN-PT-51)', file: 'Antimalware, huella SHA-256 y n\u00famero RI-nn (simulados)', money: 'N\u00famero positivo en pesos', email: 'Correo v\u00e1lido', number: 'Entero positivo' };
  var TIPO = { pct: ['Porcentaje', 'percent'], tabla: ['Tabla repetible', 'table'], matriz: ['Matriz de calificaci\u00f3n', 'grid'], calc: ['Calculado', 'calc'], info: ['Bloque informativo', 'txt'], text: ['Texto', 'type'], nit: ['NIT', 'hash'], dv: ['N\u00famero', 'hash'], select: ['Lista', 'list'], email: ['Correo', 'mail'], file: ['Adjunto', 'clip'], number: ['N\u00famero', 'hash'], rate: ['Porcentaje', 'percent'], money: ['Moneda', 'dollar'], textarea: ['P\u00e1rrafo', 'align'], multi: ['Selecci\u00f3n m\u00faltiple', 'checks'] };

  function ini(n) { return String(n || '?').split(' ').map(function (x) { return x.charAt(0); }).join('').slice(0, 2).toUpperCase(); }
  function av(u) { return u ? '<span class="sys-av" style="background:' + u.color + '" title="' + h(u.nombre) + '">' + ini(u.nombre) + '</span>' : ''; }
  function rolUser(rol, e) { return M.USERS.filter(function (u) { return u.rol === rol && (!e || !u.clienteId || u.clienteId === e.clienteId); })[0]; }
  M.rolUser = rolUser;
  function corto(u) { if (!u) { return ''; } var p = u.nombre.split(' '); return p[0] + (p[1] ? ' ' + p[1].charAt(0) + '.' : ''); }
  function formsDelFlujo(fid) { var out = []; M.FLUJOS[fid].pasos.forEach(function (p) { (p.forms || []).forEach(function (k) { if (out.indexOf(k) < 0) { out.push(k); } }); }); return out; }
  function estadoForm(e, k) { if (k === 'FC3') { return e.fc3 && e.fc3.guardado ? 'Guardado' : e.fc3 ? 'En curso' : 'Pendiente'; } return (e.forms && e.forms[k] && e.forms[k].estado) || 'Pendiente'; }
  var GATE_TXT = {
    'C-ARR': 'Aprobado si los formularios que aplican al encargo est\u00e1n aceptados y con contenido (RN-PT-40), sin observaciones abiertas y con la veracidad declarada. Si no, vuelve a \u00abSolicitar insumos\u00bb.',
    'C-AM': 'La aprueba el socio cuando los insumos del grupo alcanzan para el informe maestro: matriz \u00faltima y directa con soporte (RN-PT-33) y los insumos de IM-1 a IM-5. Si la rechaza, se piden m\u00e1s insumos al cliente.',
    'C-EXT': 'La autorizan el socio o el gerente cuando el an\u00e1lisis necesita que la IA consulte una fuente externa. Sin autorizaci\u00f3n, la IA solo usa el expediente.',
    'C-EMI': 'Aprobado por la socia si no hay hallazgos A abiertos, el documento est\u00e1 en Candidato y no hay residuos (RN-PT-88). Si no, vuelve a redacci\u00f3n.'
  };
  function sla(p) { return p.gate ? 24 : p.rol && p.rol.charAt(0) === 'C' ? 120 : 48; }

  /* ---------------- Diagrama del flujo (SVG, mismo lenguaje del disenador BPMN) ---------------- */
  function wrap(t, n) { var lines = ['']; String(t).split(' ').forEach(function (x) { var c = lines[lines.length - 1]; if ((c + ' ' + x).trim().length > n && c) { lines.push(x); } else { lines[lines.length - 1] = (c + ' ' + x).trim(); } }); return lines.slice(0, 3); }
  function txt(x, y, lines, cls) { return '<text x="' + x + '" y="' + y + '" class="' + cls + '" text-anchor="middle">' + lines.map(function (l, i) { return '<tspan x="' + x + '" dy="' + (i ? 13 : 0) + '">' + h(l) + '</tspan>'; }).join('') + '</text>'; }
  M.flowSvg = function (fid, o) {
    o = o || {}; var fl = M.FLUJOS[fid], ps = fl.pasos, Y = 74, x = 18, nodes = [], e = o.e;
    nodes.push({ t: 'start', cx: x + 16, hw: 16 }); x += 64;
    ps.forEach(function (p, i) { if (p.gate) { nodes.push({ t: 'gate', i: i, p: p, cx: x + 34, hw: 30 }); x += 128; } else { nodes.push({ t: 'task', i: i, p: p, cx: x + 78, hw: 78 }); x += 206; } });
    nodes.push({ t: 'end', cx: x + 2, hw: 16 });
    var W = x + 40, H = 176, out = '', d = 0;
    function st(i) { if (o.paso == null) { return 'pend'; } return o.hecho || i < o.paso ? 'done' : i === o.paso ? 'cur' : 'pend'; }
    for (var k = 1; k < nodes.length; k++) {
      var a = nodes[k - 1], b = nodes[k], x1 = a.cx + a.hw, x2 = b.cx - b.hw - 4;
      var on = o.paso != null && (o.hecho || (b.i != null ? b.i <= o.paso : true) && (a.i == null || st(a.i) === 'done'));
      out += '<line class="sys-edge ' + (on ? 'on' : '') + '" style="animation-delay:' + (k * 0.09).toFixed(2) + 's" x1="' + x1 + '" y1="' + Y + '" x2="' + x2 + '" y2="' + Y + '" marker-end="url(#sys-arr)"/>';
    }
    nodes.forEach(function (n, k) {
      var del = 'style="animation-delay:' + (k * 0.08).toFixed(2) + 's"';
      if (n.t === 'start' || n.t === 'end') {
        out += '<g class="sys-n ' + n.t + '" ' + del + '><circle cx="' + n.cx + '" cy="' + Y + '" r="16"/>' + txt(n.cx, Y + 4, [n.t === 'start' ? 'Inicio' : 'Fin'], 'sys-tt') + '</g>';
        return;
      }
      var s = st(n.i), sel = o.sel === n.i ? ' sel' : '', u = rolUser(n.p.rol, e), click = o.click ? ' data-act="flNodo" data-f="' + fid + '" data-i="' + n.i + '"' : '';
      if (n.t === 'gate') {
        var r = 30, cx = n.cx;
        out += '<g class="sys-n gate ' + s + sel + '" ' + del + click + '><polygon points="' + cx + ',' + (Y - r) + ' ' + (cx + r) + ',' + Y + ' ' + cx + ',' + (Y + r) + ' ' + (cx - r) + ',' + Y + '"/>' + txt(cx, Y + 4, [n.p.gate], 'sys-gl') + txt(cx, Y - r - 10, wrap(n.p.n.replace(/\s*\(compuerta [^)]*\)/, ''), 18).slice(0, 2), 'sys-sub') + '</g>';
        var prev = nodes[k - 1];
        out += '<path class="sys-back" d="M' + cx + ',' + (Y + r) + ' C' + cx + ',' + (Y + 78) + ' ' + prev.cx + ',' + (Y + 78) + ' ' + prev.cx + ',' + (Y + (prev.t === 'gate' ? 30 : 29)) + '" marker-end="url(#sys-arr-r)"/>' + txt((cx + prev.cx) / 2, Y + 76, ['Devuelto'], 'sys-back-t');
      } else {
        var w = 156, hh = 58, x0 = n.cx - 78, y0 = Y - 29;
        out += '<g class="sys-n task ' + s + sel + '" ' + del + click + '><rect x="' + x0 + '" y="' + y0 + '" width="' + w + '" height="' + hh + '" rx="12"/>' + txt(n.cx, Y - 6 - (wrap(n.p.n, 22).length > 1 ? 5 : 0), wrap(n.p.n, 22).slice(0, 2), 'sys-tt') + txt(n.cx, Y + 20, [u ? corto(u) : n.p.rol], 'sys-who');
        if (s === 'done') { out += '<rect class="sys-badge ok" x="' + (n.cx - 26) + '" y="' + (Y + 33) + '" width="52" height="15" rx="5"/>' + txt(n.cx, Y + 44, ['CERRADO'], 'sys-badge-t ok'); }
        if (s === 'cur') { out += '<rect class="sys-badge cur" x="' + (n.cx - 34) + '" y="' + (Y + 33) + '" width="68" height="15" rx="5"/>' + txt(n.cx, Y + 44, ['ETAPA ACTUAL'], 'sys-badge-t cur'); }
        if (n.p.forms) { out += '<rect class="sys-badge fm" x="' + (n.cx - 44) + '" y="' + (y0 - 20) + '" width="88" height="15" rx="5"/>' + txt(n.cx, y0 - 9, ['Formularios ' + n.p.forms.map(function (f) { return f === 'FC3' ? 'F-C3' : f; }).join(' ')], 'sys-badge-t fm'); }
        out += '</g>';
      }
    });
    return '<div class="sys-flow"><svg class="sys-svg" width="' + W + '" height="' + H + '" viewBox="0 0 ' + W + ' ' + H + '"><defs><marker id="sys-arr" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="7" markerHeight="7" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="#9A9AA5"/></marker><marker id="sys-arr-r" viewBox="0 0 10 10" refX="9" refY="5" markerWidth="7" markerHeight="7" orient="auto"><path d="M0,0 L10,5 L0,10 z" fill="#E11D48"/></marker></defs>' + out + '</svg></div>';
  };

  /* ---------------- Tablero de tareas del sistema ---------------- */
  var B = { estado: null, user: null, obl: null, alc: 'equipo', vista: 'tablero' };
  M.BOARD = B;
  function tareasVisibles() { var ids = M.encVisibles().map(function (e) { return e.id; }); return M.TAREAS.filter(function (t) { return ids.indexOf(t.encId) >= 0 && !t.archivada; }); }
  function filtrar(ts) {
    return ts.filter(function (t) {
      if (B.alc === 'mias' && (t.responsableId !== M.ME.id || t.hecho)) { return false; }
      if (B.alc === 'sin' && t.responsableId) { return false; }
      if (B.user && t.responsableId !== B.user) { return false; }
      if (B.enc && t.encId !== B.enc) { return false; }
      if (B.obl && t.obl !== B.obl) { return false; }
      if (B.estado != null && M.colDe(t) !== B.estado) { return false; }
      return true;
    });
  }
  function avance(t) { var n = M.FLUJOS[t.flujo].pasos.length; return { v: t.hecho ? n : t.paso, n: n }; }
  var OBLC = { DI: 't-blue', IL: 't-violet', IM: 't-amber', CBC: 't-green' };
  var DRAG = null;
  M.renderTablero = function () {
    var all = tareasVisibles(), ts = filtrar(all), users = [];
    all.forEach(function (t) { if (t.responsableId && users.indexOf(t.responsableId) < 0) { users.push(t.responsableId); } });
    var hechas = all.filter(function (t) { return t.hecho; }).length, pct = all.length ? Math.round(hechas * 100 / all.length) : 0;
    var html = '<div class="sys-head"><button class="sys-back-l" data-act="sysTableros">' + I('chevl') + 'Todos los tableros</button>';
    html += '<div class="sys-title"><h2>' + h(M.TABLERO.nombre) + '</h2><span class="pill t-amber"><i class="d"></i>En progreso</span><span class="sys-date">' + I('calendar') + 'Vence ' + M.fd(L.vencimiento('999000011', 2025).fecha) + '</span><span class="sys-code">' + M.TABLERO.codigo + '</span></div>';
    html += '<div class="sys-sub">' + h(M.TABLERO.desc) + ' Toca cualquier valor para filtrar.</div>';
    if (B.enc && M.enc(B.enc)) { var fe = M.enc(B.enc); html += '<div class="sys-frow" id="kb-fenc"><span class="sys-fl">' + I('briefcase') + 'Encargo</span><button class="sys-chip on" data-act="bdEncX" title="Quitar el filtro">' + h(fe.codigo + ' \u00b7 ' + M.cliente(fe.clienteId).nombre) + ' \u00d7</button></div>'; }
    html += '<div class="sys-frow"><span class="sys-fl">' + I('flag') + 'Estado</span>' + M.COLUMNAS.map(function (c, i) { return '<button class="sys-chip ' + (B.estado === i ? 'on' : '') + '" data-act="bdF" data-k="estado" data-v="' + i + '"><i class="d" style="background:' + (i === 6 ? 'var(--t-green)' : i === 0 ? 'var(--ink-3)' : 'var(--t-amber)') + '"></i>' + h(c) + '</button>'; }).join('') + '</div>';
    html += '<div class="sys-frow"><span class="sys-fl">' + I('users') + 'Asignados</span>' + users.map(function (id) { var u = M.user(id); return '<button class="sys-chip ' + (B.user === id ? 'on' : '') + '" data-act="bdF" data-k="user" data-v="' + id + '">' + av(u) + h(corto(u)) + '</button>'; }).join('') + '</div>';
    html += '<div class="sys-frow"><span class="sys-fl">' + I('tag') + 'Etiquetas</span>' + ['DI', 'IL', 'IM', 'CBC'].map(function (k) { return '<button class="sys-chip tag ' + OBLC[k] + (B.obl === k ? ' on' : '') + '" data-act="bdF" data-k="obl" data-v="' + k + '">' + M.OBL_CORTO[k] + ' \u00b7 ' + h(M.OBL_TXT[k]) + '</button>'; }).join('') + '</div>';
    var nM = all.filter(function (t) { return t.responsableId === M.ME.id && !t.hecho; }).length, nS = all.filter(function (t) { return !t.responsableId; }).length;
    html += '<div class="sys-bar"><div class="sys-scope"><button class="' + (B.alc === 'equipo' ? 'on' : '') + '" data-act="bdAlc" data-v="equipo">Todas del equipo <b>' + all.length + '</b></button><button class="' + (B.alc === 'mias' ? 'on' : '') + '" data-act="bdAlc" data-v="mias">Pendientes m\u00edas <b>' + nM + '</b></button><button class="' + (B.alc === 'sin' ? 'on' : '') + '" data-act="bdAlc" data-v="sin">No asignadas <b>' + nS + '</b></button></div>';
    html += '<div class="sys-prog"><span>Avance del tablero</span><div class="sys-pbar"><i style="width:' + pct + '%"></i></div><b>' + pct + '%</b></div></div>';
    html += '<div class="sys-views">' + [['tablero', 'board', 'Tablero'], ['lista', 'list', 'Lista'], ['calendario', 'calendar', 'Calendario'], ['gantt', 'gantt', 'Gantt']].map(function (v) { return '<button class="' + (B.vista === v[0] ? 'on' : '') + '" data-act="bdVista" data-v="' + v[0] + '">' + I(v[1]) + v[2] + '</button>'; }).join('') + '</div>';
    if (B.vista === 'lista') { html += listaHtml(ts); }
    else if (B.vista === 'gantt') { html += ganttHtml(ts); }
    else {
      var GATES = { 2: 'Formularios enviados', 3: 'C-ARR', 4: 'C-AM / C-EXT', 5: 'C-EMI', 6: 'Acuse del cliente' };
      html += '<div class="kb sys-kb" id="kb">';
      M.COLUMNAS.forEach(function (c, i) {
        var cs = ts.filter(function (t) { return M.colDe(t) === i; });
        html += '<div class="kb-col" data-col="' + i + '"><div class="kb-h"><span>' + h(c) + '</span><span class="sys-cnt ' + (i === 6 ? 'ok' : cs.length ? 'am' : '') + '">' + cs.length + '</span>' + (GATES[i] ? '<span class="gate" title="Compuerta del flujo">\u25c6 ' + GATES[i] + '</span>' : '') + '<span class="dots">\u22ef</span></div>';
        cs.forEach(function (t, j) {
          var e = M.enc(t.encId), cl = M.cliente(e.clienteId), fl = M.FLUJOS[t.flujo], u = M.user(t.responsableId), a = avance(t), p = fl.pasos[Math.min(t.paso, fl.pasos.length - 1)];
          html += '<div class="kb-card ' + (t.hecho ? 'done ' : '') + (t.nueva ? 'new' : '') + '" style="animation-delay:' + (j * 0.05).toFixed(2) + 's" draggable="true" data-tid="' + t.id + '" data-act="openTarea">';
          html += '<div class="sk-t"><span>' + h(M.OBL_TXT[t.obl]) + ' \u00b7 ' + h(cl.nombre) + '</span><span class="dots">\u22ef</span></div>';
          html += '<div class="sk-d">' + (t.cancelada ? '<span class="pill t-red" style="font-size:10px">Cancelada</span> ' : (t.congelada ? '<span class="pill t-amber" style="font-size:10px">Suspendido</span> ' : '')) + (t.hecho ? 'Flujo cerrado: ' : 'Paso actual: ') + h(p.n) + '</div>';
          html += '<div class="sk-p"><span>' + I('list') + 'Progreso</span><b>' + a.v + '/' + a.n + '</b></div><div class="sk-bar ' + (t.hecho ? 'ok' : e.sem.c === 'rojo' ? 'ko' : '') + '"><i style="width:' + Math.round(a.v * 100 / a.n) + '%"></i></div>';
          html += '<div class="sk-f"><span class="sk-code">' + t.codigo + '</span><span class="pill ' + OBLC[t.obl] + '" style="font-size:10px">' + M.OBL_CORTO[t.obl] + '</span>' + L.semHtml(e.sem) + '</div><div class="sk-who"><span>Asignado a</span><span class="sp"></span>' + av(u) + '<b style="color:var(--ink-2)">' + h(corto(u)) + '</b></div></div>';
        });
        html += '</div>';
      });
      html += '</div>';
    }
    M.$('#tab-tablero').innerHTML = html;
    all.forEach(function (t) { t.nueva = false; });
    M.$$('#kb .kb-card').forEach(function (c) {
      c.addEventListener('dragstart', function (ev) { DRAG = c.getAttribute('data-tid'); c.classList.add('drag'); ev.dataTransfer.effectAllowed = 'move'; });
      c.addEventListener('dragend', function () { c.classList.remove('drag'); });
    });
    M.$$('#kb .kb-col').forEach(function (col) {
      col.addEventListener('dragover', function (ev) { ev.preventDefault(); col.classList.add('over'); });
      col.addEventListener('dragleave', function () { col.classList.remove('over'); });
      col.addEventListener('drop', function (ev) { ev.preventDefault(); col.classList.remove('over'); var t = M.tarea(DRAG); if (t && M.moverTarea(t, +col.getAttribute('data-col'))) { M.toast(t.codigo + ' movida a ' + M.COLUMNAS[+col.getAttribute('data-col')]); } M.refreshAll(); });
    });
  };
  function listaHtml(ts) {
    return '<table class="dt sys-list" id="kb-list"><thead><tr><th>Tarea</th><th>Encargo</th><th>Flujo</th><th>Columna</th><th>Progreso</th><th>Asignado</th><th>Entrega</th></tr></thead><tbody>' + ts.map(function (t) {
      var e = M.enc(t.encId), a = avance(t), u = M.user(t.responsableId);
      return '<tr data-act="openTarea" data-tid="' + t.id + '" style="cursor:pointer"><td><b>' + t.codigo + '</b> ' + h(M.OBL_TXT[t.obl]) + '</td><td>' + e.codigo + ' \u00b7 ' + h(M.cliente(e.clienteId).nombre) + '</td><td class="ro">' + t.flujo + '</td><td>' + h(M.COLUMNAS[M.colDe(t)]) + '</td><td>' + a.v + '/' + a.n + '</td><td>' + av(u) + ' ' + h(corto(u)) + '</td><td>' + M.fd(M.parseIso(t.vence)) + '</td></tr>';
    }).join('') + '</tbody></table>';
  }
  function ganttHtml(ts) {
    var d0 = M.addDays(M.TODAY, -60), dias = 180, html = '<div class="sys-gantt" id="kb-gantt"><div class="gh"><span></span><div class="gscale">' + [0, 30, 60, 90, 120, 150].map(function (k) { return '<span style="left:' + (k * 100 / dias) + '%">' + M.fd(M.addDays(d0, k)).slice(0, 5) + '</span>'; }).join('') + '<i class="today" style="left:' + (60 * 100 / dias) + '%"></i></div></div>';
    ts.forEach(function (t, j) {
      var a = Math.max(0, M.diffDays(M.parseIso(t.creada), d0)), b = Math.min(dias, M.diffDays(M.parseIso(t.vence), d0)), av2 = avance(t);
      html += '<div class="gr" data-act="openTarea" data-tid="' + t.id + '"><span>' + t.codigo + ' \u00b7 ' + M.OBL_CORTO[t.obl] + ' \u00b7 ' + h(M.cliente(M.enc(t.encId).clienteId).nombre) + '</span><div class="gtrack"><i class="gbar ' + (t.hecho ? 'ok' : '') + '" style="left:' + (a * 100 / dias) + '%;width:' + Math.max(2, (b - a) * 100 / dias) + '%;animation-delay:' + (j * 0.04).toFixed(2) + 's"><b style="width:' + Math.round(av2.v * 100 / av2.n) + '%"></b></i></div></div>';
    });
    return html + '</div>';
  }
  ACT.bdEncX = function () { B.enc = null; M.renderTablero(); };
  ACT.bdF = function (el) { var k = el.getAttribute('data-k'), v = el.getAttribute('data-v'); if (k === 'estado') { v = +v; } B[k] = B[k] === v ? null : v; M.renderTablero(); };
  ACT.bdAlc = function (el) { B.alc = el.getAttribute('data-v'); M.renderTablero(); };
  ACT.bdVista = function (el) { var v = el.getAttribute('data-v'); if (v === 'calendario') { M.showTab('plan'); M.toast('Vista Calendario del tablero: vencimientos y disparos de los flujos'); return; } B.vista = v; M.renderTablero(); };
  ACT.sysTableros = function () {
    var body = '<div class="sys-tbl-list">' + [[M.TABLERO.codigo, M.TABLERO.nombre, 'Tareas de los flujos FLW-PT de precios de transferencia.', M.COLUMNAS.join(' \u00b7 '), true], ['PRY-0042', 'Comercial \u00b7 Requerimiento Infraestructura', 'Flujo de aprobaci\u00f3n comercial, cotizaci\u00f3n y compra del cliente.', 'Por hacer \u00b7 En progreso \u00b7 En revisi\u00f3n \u00b7 Completado'], ['PRY-0060', 'Soporte y mantenimiento', 'Incidencias t\u00e9cnicas y hallazgos.', 'Nuevo \u00b7 Asignado \u00b7 En espera \u00b7 Resuelto']].map(function (b) {
      return '<div class="sys-tbl ' + (b[4] ? 'on' : '') + '"' + (b[4] ? ' data-act="closeModal"' : '') + '><div class="c1"><span class="sys-code">' + b[0] + '</span>' + (b[4] ? '<span class="pill t-green">Este tablero</span>' : '<span class="pill t-gray">Otro m\u00f3dulo</span>') + '</div><h4>' + h(b[1]) + '</h4><p>' + h(b[2]) + '</p><div class="cols">' + I('board') + h(b[3]) + '</div></div>';
    }).join('') + '</div>';
    M.modal('<div class="modal-head"><div><h3>Tableros</h3><p>Cada tablero tiene sus propias columnas. Precios de Transferencia usa uno m\u00e1s del sistema, igual que Comercial o Mantenimientos.</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div>', 'md');
  };

  /* ---------------- Tarea con su flujo (modal del sistema) ---------------- */
  var T = { tid: null, tab: 'gen', form: null };
  M.TM = T;
  ACT.openTarea = function (el) { M.openTarea(el.getAttribute('data-tid')); };
  M.openTarea = function (tid, tab) {
    T.tid = tid; T.tab = tab || 'gen'; T.form = null;
    var bg = M.$('#sys-tm'); if (bg) { M.closeModal(bg.closest('.modal-bg')); }
    var m = M.modal('<div id="sys-tm"></div>', 'sys-tm');
    renderTarea(); return m;
  };
  function prio(e) { return e.sem.c === 'rojo' ? ['Alta', 't-rose'] : e.sem.c === 'amarillo' ? ['Media', 't-amber'] : ['Baja', 't-green']; }
  function renderTarea() {
    var box = M.$('#sys-tm'); if (!box) { return; }
    var t = M.tarea(T.tid), e = M.enc(t.encId), c = M.cliente(e.clienteId), fl = M.FLUJOS[t.flujo], u = M.user(t.responsableId), col = M.colDe(t), p = fl.pasos[Math.min(t.paso, fl.pasos.length - 1)], pr = prio(e);
    var html = '<div class="sys-tm-h"><span class="crumb">ECOREX / Actividades / <b>' + t.codigo + ' \u00b7 ' + h(M.OBL_TXT[t.obl]) + '</b></span>' + (M.novArchBtn ? M.novArchBtn(t) : '') + '<button class="modal-x" data-act="closeModal">' + I('x') + '</button></div>';
    html += '<div class="sys-tm-tabs">' + [['gen', 'Desc. General'], ['adv', 'Avanzado'], ['app', 'Aplicaciones'], ['arc', 'Archivos']].map(function (x) { return '<button class="' + (T.tab === x[0] ? 'on' : '') + '" data-act="tmTab" data-t="' + x[0] + '">' + x[1] + '</button>'; }).join('') + '</div><div class="sys-tm-b">';
    if (T.tab === 'gen') {
      html += '<div class="sys-card"><h3>' + t.codigo + ' \u00b7 ' + h(fl.nombre) + '</h3><div class="muted">Encargado: <b>' + h(corto(u)) + '</b> \u00b7 Cliente: <b>' + h(c.nombre) + '</b> \u00b7 Encargo <b>' + e.codigo + '</b></div>';
      html += '<div class="sys-kv"><div>' + av(u) + '<span><b>' + h(corto(u)) + '</b><small>Encargado</small></span></div><div>' + I('calendar') + '<span><b>' + M.fd(M.parseIso(t.vence)) + '</b><small>Fecha entrega</small></span></div><div>' + I('clock') + '<span><b>' + (2 + t.paso * 3) + 'h ' + (10 + t.paso * 7) + 'm</b><small>Tiempo usado</small></span></div><div><span class="pill ' + pr[1] + '">' + pr[0] + '</span><small>Prioridad</small></div><div><i class="d" style="background:' + (t.hecho ? 'var(--t-green)' : 'var(--t-amber)') + '"></i><span><b>' + h(M.COLUMNAS[col]) + '</b><small>Estado</small></span></div></div>';
      html += '<div class="sys-acts"><button class="btn btn-sm" data-act="tmNav" data-d="-1" title="Tarea anterior">' + I('chevl') + '</button><button class="btn btn-sm" data-act="tmNav" data-d="1" title="Tarea siguiente">' + I('chevr') + '</button><button class="btn btn-sm" data-act="tmEnc" data-id="' + e.id + '">' + I('briefcase') + 'Abrir encargo ' + e.codigo + '</button>' + (M.ME.cara !== 'cliente' && !t.hecho && !t.cancelada && col > 0 && M.novRetroceder ? '<button class="btn btn-sm" data-act="tmDevolver" id="tm-devolver" title="Salida Devuelto del flujo: pide motivo">' + I('chevl') + 'Devolver a la etapa anterior</button>' : '') + '<span class="sp"></span><label class="muted" style="font-size:12px">Avance:</label><select class="in" id="tm-col" style="width:200px" data-on="change:tmCol">' + M.COLUMNAS.map(function (cn, i) { return '<option value="' + i + '"' + (i === col ? ' selected' : '') + '>' + h(cn) + '</option>'; }).join('') + '</select></div></div>';
      html += '<div class="sys-card"><div class="sys-fh"><div><b>FLUJO ' + t.flujo + ' \u00b7 ' + h(fl.nombre) + '</b><div class="muted">Toca un nodo para ver su detalle en el dise\u00f1ador \u00b7 las compuertas \u25c6 deciden si la tarea avanza o se devuelve</div></div><span class="sp"></span><span class="lg"><i style="background:var(--t-green)"></i>Cerrado</span><span class="lg"><i style="background:#7C3AED"></i>Actual</span><span class="lg"><i style="background:var(--t-amber)"></i>Compuerta</span></div>';
      html += M.flowSvg(t.flujo, { paso: t.paso, hecho: t.hecho, e: e, click: true }) + '<div class="sys-now">' + I('target') + '<span>ETAPA ACTUAL \u00b7 <b>' + h(t.hecho ? 'Flujo cerrado' : p.n) + '</b>' + (p.gate && !t.hecho ? ' \u00b7 ' + (M.gate(e, p.gate) && M.gate(e, p.gate).ok ? '<span class="pill t-green">Compuerta lista</span>' : '<span class="pill t-rose">Bloquea: ' + h(M.gate(e, p.gate) ? M.gate(e, p.gate).motivo : '') + '</span>') : '') + '</span></div></div>';
      var bl = (e.bitacora || []).slice(0, 4);
      html += '<div class="sys-card"><b>Registro de trabajo</b><div class="sys-wl">' + bl.map(function (b) { return '<div><span>' + h(b.t) + '</span><small>' + h(b.f || '') + '</small></div>'; }).join('') + '</div></div>';
    } else if (T.tab === 'adv') {
      var pg = M.PROGS.filter(function (x) { return x.tareaId === t.id; })[0];
      html += '<div class="sys-card"><div class="kv">' +
        '<div><div class="k">Concepto</div><div class="v">' + M.CONCEPTOS[t.obl] + ' \u00b7 ' + h(M.OBL_TXT[t.obl]) + '</div></div>' +
        '<div><div class="k">Tablero</div><div class="v">' + M.TABLERO.codigo + ' \u00b7 ' + h(M.TABLERO.nombre) + '</div></div>' +
        '<div><div class="k">Flujo (versi\u00f3n)</div><div class="v">' + t.flujo + ' v3</div></div>' +
        '<div><div class="k">Creada por</div><div class="v">' + (pg ? 'Programar actividad \u00b7 ' + pg.diasAntes + ' d\u00edas antes del vencimiento' : 'Manual') + '</div></div>' +
        '<div><div class="k">Creada el</div><div class="v">' + M.fd(M.parseIso(t.creada)) + '</div></div>' +
        '<div><div class="k">Columna</div><div class="v">' + h(M.COLUMNAS[col]) + '</div></div></div>';
      html += '<h5 style="margin:16px 0 8px">Compuertas del encargo</h5><div class="gate-l">' + M.gates(e).map(function (g) { return '<div class="gate-it ' + (g.ok ? 'ok' : '') + '"><b>\u25c6 ' + g.id + '</b> ' + h(g.ok ? 'Lista' : g.motivo) + '</div>'; }).join('') + '</div></div>';
    } else if (T.tab === 'app') {
      var fs = formsDelFlujo(t.flujo);
      /* La tarea no guarda respuestas: lleva un enlace al formulario dentro del encargo, donde viven la revision y las versiones. */
      html += '<div class="sys-card"><b>Formularios vinculados</b><div class="muted">Formularios del constructor conectados a los nodos de este flujo. Se llenan y se revisan dentro del encargo: una sola copia de las respuestas.</div><div class="sys-fcards">' + fs.map(function (k) { var d = M.formDef(k), es = estadoForm(e, k); return '<button class="sys-fcard" data-act="tmFormEnc" data-k="' + k + '" id="tm-fenc-' + k + '">' + I('form') + '<span><b>' + h(d.titulo) + '</b><small>' + M.FORX[k] + ' \u00b7 ' + h(es) + '</small></span></button>'; }).join('') + '</div></div>';
      html += '<div class="sys-card" id="tm-fview"><div class="note blue">' + I('form') + '<span>Esta tarea no guarda respuestas propias. Cada formulario se abre en la ficha del encargo <b>' + h(e.codigo) + '</b>, con su revisi\u00f3n campo por campo y sus versiones.</span></div><button class="btn btn-primary" style="margin-top:10px" data-act="tmFormEnc" id="tm-fenc">' + I('form') + 'Abrir los formularios en el encargo</button></div>';
    } else {
      var ex = e.expediente || [];
      html += '<div class="sys-card"><b>Archivos de la tarea</b><div class="muted">Expediente del encargo: cada archivo con su n\u00famero RI-nn y huella (simulados)</div>' + (ex.length ? '<table class="dt" style="margin-top:10px"><thead><tr><th>RI</th><th>Archivo</th><th>Origen</th></tr></thead><tbody>' + ex.map(function (x) { return '<tr><td><b>' + x.ri + '</b></td><td>' + h(x.nombre) + '</td><td class="ro">' + h(x.form || x.origen || '') + '</td></tr>'; }).join('') + '</tbody></table>' : '<div class="note" style="margin-top:10px">' + I('clip') + '<span>A\u00fan no hay archivos: llegan con los formularios del cliente.</span></div>') + '</div>';
    }
    box.innerHTML = html + '</div>';
  }
  ACT.tmTab = function (el) { T.tab = el.getAttribute('data-t'); renderTarea(); };
  ACT.tmForm = function (el) { T.form = el.getAttribute('data-k'); renderTarea(); };
  ACT.tmFormEnc = function (el) { var t = M.tarea(T.tid), k = el.getAttribute('data-k'); M.closeModal(); M.openEnc(t.encId, k && !M.FORMS[k] ? 'analisis' : 'formularios'); if (k && M.FORMS[k] && M.formAbrir) { M.formAbrir(k); } };
  ACT.tmDevolver = function () { var t = M.tarea(T.tid), col = M.colDe(t); if (col < 1) { return false; } M.novRetroceder(t, col - 1); return true; };
  ACT.tmNav = function (el) { var ts = filtrar(tareasVisibles()), i = ts.map(function (x) { return x.id; }).indexOf(T.tid), j = i + +el.getAttribute('data-d'); if (j < 0 || j >= ts.length) { M.toast('No hay m\u00e1s tareas en esa direcci\u00f3n'); return; } T.tid = ts[j].id; renderTarea(); };
  ACT.tmEnc = function (el) { M.closeModal(); M.openEnc(el.getAttribute('data-id'), 'flujos'); };
  ON.tmCol = function (el) { var t = M.tarea(T.tid), col = +el.value; if (M.moverTarea(t, col)) { M.toast(t.codigo + ' movida a ' + M.COLUMNAS[col]); } M.refreshAll(); renderTarea(); };
  M.renderTarea = renderTarea;

  /* ---------------- Vista de un formulario con el renderer del constructor ---------------- */
  M.forxPreview = function (k, e, conDatos) {
    var d = M.formDef(k), datos = conDatos && e ? (k === 'FC3' ? (e.fc3 ? { metodo: e.fc3.metodo, pli: e.fc3.pli, just: e.fc3.just, dPC: (e.fc3.descarte || {}).PC, dPR: (e.fc3.descarte || {}).PR, dCA: (e.fc3.descarte || {}).CA, dPU: (e.fc3.descarte || {}).PU } : {}) : (e.forms[k] ? M.formDatos(e, k) : {})) : {};
    var html = '<div class="sys-fx-h">' + I('form') + '<b>' + h(d.titulo) + '</b><span class="sys-code">' + M.FORX[k] + '</span>' + (e ? '<span class="pill t-gray">' + h(estadoForm(e, k)) + '</span>' : '') + (M.ME.cara === 'firma' ? '<span class="sp"></span><button class="btn btn-sm" data-act="openForx" data-k="' + k + '">' + I('edit') + 'Abrir en el constructor</button>' : '') + '</div>';
    seccDe(k).forEach(function (s) {
      html += '<div class="sys-fx-sec"><span class="sys-sec-l">' + h(s[0]) + '</span><div class="sys-fx-g">' + s[1].map(function (key) {
        var c = d.campos.filter(function (x) { return x.k === key; })[0]; if (!c) { return ''; }
        var v = datos[key]; if (Array.isArray(v)) { v = v.join(', '); }
        if (c.t === 'money' && v) { v = M.money(Number(String(v).replace(/\./g, ''))); }
        return '<div class="sys-fx-f" style="grid-column:span ' + Math.max(4, Math.min(12, c.w * 2)) + '"><label>' + I(TIPO[c.t] ? TIPO[c.t][1] : 'type') + h(c.l) + (c.req ? ' <span class="req">*</span>' : '') + '</label><div class="sys-fx-v ' + (v ? '' : 'ph') + '">' + h(v || (c.t === 'file' ? 'Adjuntar archivo' : 'Sin diligenciar')) + '</div></div>';
      }).join('') + '</div></div>';
    });
    return html;
  };

  /* ---------------- Flujos del proceso (modulo 000291) ---------------- */
  var FX = { sel: null, i: 0, q: '' };
  M.FX = FX;
  function nodosDe(fid) { return M.FLUJOS[fid].pasos.length + 2; }
  M.renderFlujos = function () {
    var box = M.$('#tab-flujos'); if (!box) { return; }
    if (FX.sel) { box.innerHTML = disenador(FX.sel); return; }
    var fids = Object.keys(M.FLUJOS), act = M.TAREAS.filter(function (t) { return !t.hecho; }).length;
    var html = '<div class="kpis sys-kpis"><div class="kpi rise"><span class="l">Flujos de PT</span><span class="v">' + fids.length + '</span></div><div class="kpi rise" style="animation-delay:.06s"><span class="l">En marcha</span><span class="v">' + fids.length + '</span></div><div class="kpi rise" style="animation-delay:.12s"><span class="l">Instancias activas</span><span class="v">' + act + '</span></div><div class="kpi rise" style="animation-delay:.18s"><span class="l">Ejecuciones del a\u00f1o</span><span class="v">' + M.TAREAS.length + '</span></div></div>';
    html += '<div class="note blue" style="margin:12px 0">' + I('flow') + '<div>Son flujos BPMN del <b>dise\u00f1ador del sistema</b> (m\u00f3dulo 000291), los mismos que usan Comercial o Mantenimientos. Cada nodo tiene cargo, SLA, formularios y reglas de salida; las compuertas C-ARR, C-AM, C-EXT y C-EMI son gateways que decide una persona, con salida Aprobado o Devuelto.</div></div><div class="sys-fl-grid" id="fl-list">';
    fids.forEach(function (fid, j) {
      var ts = M.TAREAS.filter(function (t) { return t.flujo === fid; }), on = ts.filter(function (t) { return !t.hecho; }).length, ok = ts.length ? Math.round(ts.filter(function (t) { return t.hecho; }).length * 100 / ts.length) : 0;
      html += '<div class="sys-flc rise" style="animation-delay:' + (j * 0.06).toFixed(2) + 's" data-act="openFlujo" data-f="' + fid + '"><div class="c1"><span class="sys-code">' + fid + '</span><span class="pill t-green"><i class="d"></i>En marcha</span></div><h4>' + h(M.FLUJOS[fid].nombre) + '</h4><div class="c2"><span class="pill t-gray">Precios de transferencia</span><span class="muted">' + nodosDe(fid) + ' nodos \u00b7 ' + M.FLUJOS[fid].pasos.filter(function (p) { return p.gate; }).length + ' compuertas</span></div>' + M.flowSvg(fid, {}) + '<div class="c3"><div><b class="b">' + on + '</b><small>en marcha</small></div><div><b>' + ts.length + '</b><small>ejecuciones</small></div><div><b class="g">' + ok + '%</b><small>cerradas</small></div></div></div>';
    });
    box.innerHTML = html + '</div>';
  };
  function cerrarTodo() { while (M.$('.modal-bg')) { M.closeModal(); } }
  ACT.openFlujo = function (el) { var f = el.getAttribute('data-f'); cerrarTodo(); if (M.curTab() !== 'flujos') { M.showTab('flujos'); } FX.sel = f; FX.i = +(el.getAttribute('data-i') || 0); M.renderFlujos(); };
  ACT.flBack = function () { FX.sel = null; M.renderFlujos(); };
  ACT.flNodo = function (el) {
    var f = el.getAttribute('data-f'), i = +el.getAttribute('data-i');
    cerrarTodo(); if (M.curTab() !== 'flujos') { M.showTab('flujos'); }
    FX.sel = f; FX.i = i; M.renderFlujos();
  };
  ACT.flGuardar = function () { M.toast('Flujo ' + FX.sel + ' guardado (simulado): versi\u00f3n 3 publicada; las tareas en curso siguen con la versi\u00f3n con la que nacieron'); };
  function acc(icon, t, body, open) { return '<details class="sys-acc"' + (open ? ' open' : '') + '><summary>' + I(icon) + '<span>' + t + '</span></summary><div class="sys-acc-b">' + body + '</div></details>'; }
  function disenador(fid) {
    var fl = M.FLUJOS[fid], p = fl.pasos[FX.i] || fl.pasos[0], u = rolUser(p.rol), nxt = fl.pasos[FX.i + 1], prv = fl.pasos[FX.i - 1];
    var html = '<div class="sys-des" id="fl-des"><div class="sys-des-top"><button class="mini-btn" data-act="flBack" title="Volver a la lista">' + I('chevl') + '</button><span class="sys-code">FLUJO ' + fid + '</span><b class="nm">' + h(fl.nombre) + '</b><span class="pill t-gray">Precios de transferencia</span><span class="sp"></span><button class="btn btn-sm">' + I('settings') + 'Propiedades</button><button class="btn btn-sm">' + I('download') + 'Exportar</button><button class="btn btn-primary btn-sm" data-act="flGuardar">Guardar cambios</button></div>';
    html += '<div class="sys-des-body"><div class="sys-canvas"><div class="sys-tools">' + ['move', 'flow', 'square', 'circle', 'diamond', 'trash'].map(function (k, i) { return '<span class="' + (i ? '' : 'on') + '">' + I(k) + '</span>'; }).join('') + '</div><div class="sys-cv-info">' + nodosDe(fid) + ' nodos \u00b7 ' + (nodosDe(fid) - 1 + fl.pasos.filter(function (x) { return x.gate; }).length) + ' conexiones \u00b7 toca un nodo</div>' + M.flowSvg(fid, { sel: FX.i, click: true }) + '</div>';
    var tipo = p.gate ? 'Aprobaci\u00f3n \u00b7 usuario (gateway)' : p.rol.charAt(0) === 'C' ? 'Formulario al cliente \u00b7 portal' : 'Tarea \u00b7 usuario';
    var side = '<div class="sys-side" id="fl-side"><small>DETALLE DE ACTIVIDAD</small><h4>' + h(p.n) + '</h4>';
    side += acc('settings', 'Configuraci\u00f3n b\u00e1sica', '<div class="fld"><label>Tipo de actividad</label><div class="in ro">' + tipo + '</div></div><div class="fld"><label>SLA (horas)</label><div class="in ro">' + sla(p) + '</div></div><div class="sys-tg">' + [['Bloqueante', !!p.gate], ['Requiere firma', p.gate === 'C-EMI'], ['Genera tarea', true]].map(function (x) { return '<span class="' + (x[1] ? 'on' : '') + '">' + x[0] + '</span>'; }).join('') + '</div>', true);
    side += acc('users', 'Asignar usuarios', '<div class="sys-who-l">' + av(u) + '<span><b>' + h(u ? u.nombre : p.rol) + '</b><small>Cargo ' + p.rol + (u ? ' \u00b7 ' + h(u.rolTxt) : '') + '</small></span></div>', true);
    side += acc('layers', 'Recursos y componentes', (p.forms ? p.forms.map(function (k) { return '<div class="sys-res">' + I('form') + '<span><b>' + h(M.formDef(k).titulo) + '</b><small>' + M.FORX[k] + ' \u00b7 formulario del constructor</small></span><button class="mini-btn" data-act="openForx" data-k="' + k + '" title="Abrir en el constructor">' + I('edit') + '</button></div>'; }).join('') : '') + (/Redacci/.test(p.n) ? '<div class="sys-res">' + I('sparkles') + '<span><b>Agente de IA \u00b7 borrador de secciones</b><small>Autonom\u00eda: propone, una persona aprueba (simulado)</small></span></div>' : '') + (!p.forms && !/Redacci/.test(p.n) ? '<div class="muted">Sin formularios: el trabajo se hace en la ficha del encargo.</div>' : ''), !!p.forms);
    side += acc('send', 'Reglas de salida', p.gate ? '<div class="sys-rule ok">' + I('check') + '<span><b>Aprobado</b> \u2192 ' + h(nxt ? nxt.n : 'Fin') + '</span></div><div class="sys-rule ko">' + I('x') + '<span><b>Devuelto</b> \u2192 ' + h(prv ? prv.n : 'Inicio') + '</span></div><div class="src-box">' + h(GATE_TXT[p.gate] || '') + '</div>' : '<div class="sys-rule ok">' + I('check') + '<span><b>Completado</b> \u2192 ' + h(nxt ? nxt.n : 'Fin') + '</span></div>', !!p.gate);
    side += acc('bell', 'Reglas de notificaci\u00f3n', '<div class="muted">' + (p.rol.charAt(0) === 'C' ? 'Al entrar: aviso al cliente sin cifras con enlace al portal (correo simulado). Recordatorio a los 5 d\u00edas h\u00e1biles.' : 'Al entrar: aviso de tarea asignada al responsable. Al vencer el SLA: alerta al gerente.') + '</div>', false);
    side += acc('repeat', 'Lo dispara', '<div class="muted">Programar actividad (Programador de PT): N d\u00edas antes del vencimiento de la obligaci\u00f3n crea la tarea con el concepto ' + M.CONCEPTOS[fl.obl] + ' en el tablero ' + h(M.TABLERO.nombre) + '.</div>', false);
    return html + side + '</div></div></div>';
  }

  /* ---------------- Formularios (constructor, modulo 000131) ---------------- */
  var FB = { sel: null, campo: null, tab: 'dis', dev: 'nav' };
  M.FB = FB;
  M.sysReset = function () { B.enc = null; B.estado = null; B.user = null; B.obl = null; B.alc = 'equipo'; B.vista = 'tablero'; FX.sel = null; FX.i = 0; FB.sel = null; FB.tab = 'dis'; FB.dev = 'nav'; T.tid = null; };
  function respuestas(k) { return M.ENCARGOS.filter(function (e) { return k === 'FC3' ? !!e.fc3 : e.forms && e.forms[k] && ['Enviado', 'Aceptado', 'Devuelto'].indexOf(e.forms[k].estado) >= 0; }).length; }
  function reglas(k) { return M.formDef(k).campos.filter(function (c) { return c.showIf || VAL[c.t]; }).length; }
  M.renderFormularios = function () {
    var box = M.$('#tab-formularios'); if (!box) { return; }
    if (FB.sel) { box.innerHTML = constructor(FB.sel); return; }
    var ks = M.FORM_KEYS.concat(['FC3']), tot = ks.reduce(function (a, k) { return a + respuestas(k); }, 0);
    var html = '<div class="kpis sys-kpis"><div class="kpi rise"><span class="l">Formularios de PT</span><span class="v">' + ks.length + '</span></div><div class="kpi rise" style="animation-delay:.06s"><span class="l">Publicados</span><span class="v">' + ks.length + '</span></div><div class="kpi rise" style="animation-delay:.12s"><span class="l">Respuestas</span><span class="v">' + tot + '</span></div><div class="kpi rise" style="animation-delay:.18s"><span class="l">Con reglas</span><span class="v">' + ks.filter(function (k) { return reglas(k); }).length + '</span></div></div>';
    html += '<div class="note blue" style="margin:12px 0">' + I('form') + '<div>Los F1 a F6, la matriz MAT y el F-C3 (cat\u00e1logo de la nota 09 del requerimiento) se dise\u00f1an en el <b>constructor de formularios del sistema</b> (motor EAV, m\u00f3dulo 000131). El flujo los conecta a sus nodos y el portal del cliente los muestra con el mismo renderer.</div></div><div class="sys-fl-grid" id="fx-list">';
    ks.forEach(function (k, j) {
      var d = M.formDef(k);
      html += '<div class="sys-flc rise" style="animation-delay:' + (j * 0.06).toFixed(2) + 's" data-act="openForx" data-k="' + k + '"><div class="c1"><span class="sys-ico">' + I('form') + '</span><span class="pill t-green">Publicado</span></div><h4>' + h(d.titulo) + '</h4><div class="c2"><span class="sys-code">' + M.FORX[k] + '</span><span class="pill t-gray">Precios de transferencia</span></div><div class="c3"><div><b>' + d.campos.length + '</b><small>campos</small></div><div><b>' + respuestas(k) + '</b><small>respuestas</small></div><div><b class="o">' + reglas(k) + '</b><small>reglas</small></div></div></div>';
    });
    box.innerHTML = html + '</div>';
  };
  ACT.openForx = function (el) { var k = el.getAttribute('data-k'); cerrarTodo(); if (M.curTab() !== 'formularios') { M.showTab('formularios'); } FB.sel = k; FB.campo = M.formDef(k).campos[0].k; FB.tab = 'dis'; M.renderFormularios(); };
  ACT.fbBack = function () { FB.sel = null; M.renderFormularios(); };
  ACT.fbCampo = function (el) { FB.campo = el.getAttribute('data-k'); M.renderFormularios(); };
  ACT.fbTab = function (el) { FB.tab = el.getAttribute('data-t'); M.renderFormularios(); };
  ACT.fbDev = function (el) { FB.dev = el.getAttribute('data-v'); M.renderFormularios(); };
  ACT.fbGuardar = function () { M.toast('Formulario ' + M.FORX[FB.sel] + ' guardado (simulado): versi\u00f3n nueva; los encargos en curso conservan la versi\u00f3n con la que se enviaron'); };
  function constructor(k) {
    var d = M.formDef(k), secs = seccDe(k), c = d.campos.filter(function (x) { return x.k === FB.campo; })[0] || d.campos[0];
    var html = '<div class="sys-des" id="fx-des"><div class="sys-des-top"><button class="mini-btn" data-act="fbBack" title="Volver a la lista">' + I('chevl') + '</button><span class="sys-code">' + M.FORX[k] + '</span><b class="nm">' + h(d.titulo) + '</b><span class="sp"></span><button class="btn btn-primary btn-sm" data-act="fbGuardar">Guardar</button></div><div class="sys-fb">';
    html += '<div class="sys-fb-l"><small>1 ELEMENTOS</small><p>Arrastra al lienzo para construir tu formulario</p>' + [['layers', 'Contenedor', 'Filas, columnas o secciones', 't-violet'], ['type', 'Input', 'Texto, fecha, lista, n\u00famero\u2026', 't-blue']].map(function (x) { return '<div class="sys-pal"><span class="ic ' + x[3] + '">' + I(x[0]) + '</span><span><b>' + x[1] + '</b><small>' + x[2] + '</small></span></div>'; }).join('') + '<small>2 DOCUMENTO</small>' + [['align', 'Texto', 'P\u00e1rrafos, encabezados, listas', 't-amber'], ['minus', 'Divisor', 'L\u00ednea horizontal separadora', 't-amber']].map(function (x) { return '<div class="sys-pal"><span class="ic ' + x[3] + '">' + I(x[0]) + '</span><span><b>' + x[1] + '</b><small>' + x[2] + '</small></span></div>'; }).join('');
    html += '<small>3 ESTRUCTURA</small><div class="sys-tree"><div class="r">' + I('file') + '<b>Formulario</b><span>' + d.campos.length + '</span></div>' + secs.map(function (s) { return '<div class="s">' + I('layers') + '<span>' + h(s[0]) + '</span><small>' + s[1].length + '</small></div>' + s[1].map(function (key) { var cc = d.campos.filter(function (x) { return x.k === key; })[0]; return cc ? '<div class="f ' + (cc.k === c.k ? 'on' : '') + '" data-act="fbCampo" data-k="' + cc.k + '">' + I(TIPO[cc.t][1]) + '<span>' + h(cc.l) + '</span><small>' + Math.min(12, cc.w * 2) + '/12</small></div>' : ''; }).join(''); }).join('') + '</div></div>';
    html += '<div class="sys-fb-c"><div class="sys-dev">' + [['nav', 'monitor', 'Navegador'], ['tab', 'tablet', 'Tableta'], ['mov', 'phone', 'M\u00f3vil']].map(function (x) { return '<button class="' + (FB.dev === x[0] ? 'on' : '') + '" data-act="fbDev" data-v="' + x[0] + '">' + I(x[1]) + x[2] + '</button>'; }).join('') + '<span class="muted">A4 \u00b7 820\u00d71180</span></div><div class="sys-paper ' + FB.dev + '">';
    secs.forEach(function (s) {
      html += '<div class="sys-fx-sec"><span class="sys-sec-l">' + h(s[0]) + '</span><div class="sys-fx-g">' + s[1].map(function (key) {
        var cc = d.campos.filter(function (x) { return x.k === key; })[0]; if (!cc) { return ''; }
        return '<div class="sys-fx-f ed ' + (cc.k === c.k ? 'on' : '') + '" data-act="fbCampo" data-k="' + cc.k + '" style="grid-column:span ' + (FB.dev === 'mov' ? 12 : Math.max(4, Math.min(12, cc.w * 2))) + '"><label>' + I(TIPO[cc.t][1]) + h(cc.l).toUpperCase() + (cc.req ? ' <span class="req">*</span>' : '') + '<span class="w">' + Math.min(12, cc.w * 2) + '/12</span></label><div class="sys-fx-v ph">' + h(cc.t === 'file' ? 'Adjuntar archivo' : cc.ops ? cc.ops.join(' / ') : 'Ingrese ' + cc.l.toLowerCase()) + '</div>' + (cc.showIf ? '<span class="sys-cond">' + I('eye') + 'Condicional</span>' : '') + '</div>';
      }).join('') + '</div></div>';
    });
    html += '</div></div>';
    var props = '<div class="sys-side" id="fx-side"><small>PROPIEDADES</small><h4>' + h(c.l) + '</h4><div class="sys-ptabs">' + [['dis', 'Dise\u00f1o'], ['dat', 'Datos'], ['reg', 'Reglas']].map(function (x) { return '<button class="' + (FB.tab === x[0] ? 'on' : '') + '" data-act="fbTab" data-t="' + x[0] + '">' + x[1] + '</button>'; }).join('') + '</div>';
    if (FB.tab === 'dis') { props += '<div class="fld"><label>Etiqueta</label><div class="in ro">' + h(c.l) + '</div></div><div class="fld"><label>Clave estable del campo</label><div class="in ro mono">' + M.formCod(k, c) + '</div></div><div class="fld"><label>Tipo</label><div class="in ro">' + TIPO[c.t][0] + '</div></div><div class="fld"><label>Ancho</label><div class="in ro">' + Math.min(12, c.w * 2) + ' de 12 columnas</div></div><div class="sys-tg"><span class="' + (c.req ? 'on' : '') + '">Obligatorio</span><span class="on">Visible al cliente</span></div>' + (c.help ? '<div class="src-box">' + h(c.help) + '</div>' : ''); }
    else if (FB.tab === 'dat') { props += '<div class="fld"><label>Prellenado</label><div class="in ro">' + (c.pre ? 'Desde el encargo y el directorio ({encargo.' + c.k + '})' : 'Sin prellenado') + '</div></div><div class="fld"><label>Opciones</label><div class="in ro">' + (c.ops ? h(c.ops.join(', ')) : '\u2014') + '</div></div><div class="fld"><label>Destino en el documento</label><div class="in ro">' + (M.formDest(k, c) ? 'Nodo ' + M.formDest(k, c) + ' del informe local (mapa de destino, RF-FRM)' : 'Control interno: no alimenta el documento') + '</div></div>'; }
    else { props += (c.vis ? '<div class="sys-rule ok">' + I('eye') + '<span><b>Visible si</b> ' + h(c.vis) + '</span></div>' : '') + (VAL[c.t] ? '<div class="sys-rule ok">' + I('check') + '<span><b>Validaci\u00f3n</b> ' + h(VAL[c.t]) + '</span></div>' : '') + (c.req ? '<div class="sys-rule ok">' + I('lock') + '<span><b>Obligatorio para enviar</b> (cuenta en el avance %)</span></div>' : '') + (!c.vis && !VAL[c.t] && !c.req ? '<div class="muted">Sin reglas.</div>' : ''); }
    return html + props + '</div></div></div>';
  }
})();
