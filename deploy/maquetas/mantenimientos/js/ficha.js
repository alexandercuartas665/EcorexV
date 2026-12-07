/* =====================================================================
   MAQUETA Mantenimientos - HOJA DE VIDA del equipo (modal estrella):
   escenario animado + telemetria simulada + QR, y pestanas Ficha tecnica
   (campos dinamicos editables), Tablas dinamicas, Historial (timeline),
   Programaciones (programacion -> flujo -> tablero) y Documentos.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;
  var F = { eq: null, tab: 'ficha', edit: false, paused: false, timer: null, tele: null, htype: 'Todos', bg: null };

  function eqBy(id) { return M.EQUIPOS.filter(function (e) { return e.id === id; })[0]; }
  M.eqBy = eqBy;

  /* ---------------- QR decorativo determinista ---------------- */
  function qr(code) {
    var n = 21, s = 0, i, x, y, out = '';
    for (i = 0; i < code.length; i++) { s = (s * 31 + code.charCodeAt(i)) >>> 0; }
    function rnd() { s = (s * 1103515245 + 12345) >>> 0; return (s >>> 16) / 65536; }
    function finder(fx, fy) { return '<rect x="' + fx + '" y="' + fy + '" width="7" height="7" fill="currentColor"/><rect x="' + (fx + 1) + '" y="' + (fy + 1) + '" width="5" height="5" fill="var(--surface)"/><rect x="' + (fx + 2) + '" y="' + (fy + 2) + '" width="3" height="3" fill="currentColor"/>'; }
    for (y = 0; y < n; y++) { for (x = 0; x < n; x++) {
      var inF = (x < 8 && y < 8) || (x > 12 && y < 8) || (x < 8 && y > 12);
      if (!inF && rnd() > 0.52) { out += '<rect x="' + x + '" y="' + y + '" width="1" height="1"/>'; }
    } }
    return '<svg viewBox="-1 -1 23 23" style="color:var(--ink)"><rect x="-1" y="-1" width="23" height="23" fill="var(--surface)"/><g fill="currentColor">' + out + '</g>' + finder(0, 0) + finder(14, 0) + finder(0, 14) + '</svg>';
  }

  /* ---------------- Telemetria simulada ---------------- */
  function spark(arr, color) {
    var mn = Math.min.apply(null, arr), mx = Math.max.apply(null, arr), rg = mx - mn || 1;
    var pts = arr.map(function (v, i) { return (i * (70 / (arr.length - 1))).toFixed(1) + ',' + (24 - ((v - mn) / rg) * 20).toFixed(1); }).join(' ');
    return '<svg class="spark" viewBox="0 0 70 26"><polyline points="' + pts + '" fill="none" stroke="' + color + '" stroke-width="1.8" stroke-linecap="round" stroke-linejoin="round"/></svg>';
  }
  function teleInit(e) {
    var stop = e.estado === 'Fuera de servicio';
    var base = { t: 48 + (e.n % 9), v: 1.6 + (e.n % 5) * 0.4, a: 8 + (e.n % 30) };
    var mk = function (b, j) { var a = []; for (var i = 0; i < 18; i++) { a.push(stop ? b * 0.4 : b + (Math.random() - 0.5) * j); } return a; };
    F.tele = { hor: e.horometro + 0.37, t: mk(base.t, 4), v: mk(base.v, 0.6), a: mk(base.a, 3), base: base, stop: stop };
  }
  function teleTick() {
    var T = F.tele, e = F.eq;
    if (!T || F.paused || !e) { return; }
    var run = e.estado !== 'Fuera de servicio', slow = e.estado === 'En mantenimiento';
    if (run) { T.hor += slow ? 0.002 : 0.008; }
    [['t', 4], ['v', 0.6], ['a', 3]].forEach(function (p) {
      var arr = T[p[0]], last = arr[arr.length - 1], b = T.base[p[0]] * (run ? 1 : 0.4);
      arr.push(Math.max(0, last + (b - last) * 0.3 + (Math.random() - 0.5) * p[1] * (run ? 1 : 0.1))); arr.shift();
    });
    paintMeters();
  }
  function paintMeters() {
    var T = F.tele, box = M.$('#f-meters');
    if (!T || !box) { return; }
    var last = function (a) { return a[a.length - 1]; };
    var hot = last(T.t) > 55;
    M.$('#m-hor').innerHTML = M.num(T.hor, 2) + '<small>h</small>';
    M.$('#m-t').innerHTML = M.num(last(T.t), 1) + '<small>\u00b0C</small>';
    M.$('#m-v').innerHTML = M.num(last(T.v), 2) + '<small>mm/s</small>';
    M.$('#m-a').innerHTML = M.num(last(T.a), 1) + '<small>A</small>';
    M.$('#s-t').innerHTML = spark(T.t, hot ? 'var(--t-rose)' : 'var(--t-amber)');
    M.$('#s-v').innerHTML = spark(T.v, 'var(--t-violet)');
    M.$('#s-a').innerHTML = spark(T.a, 'var(--t-blue)');
  }

  /* ---------------- Escenario (columna izquierda) ---------------- */
  function stageHtml(e) {
    var g = M.grupo(e.grupoId), st = M.ESTADOS[e.estado] || {}, tone = M.TONES_BG ? '' : '';
    var liveCls = e.estado === 'Fuera de servicio' ? 'off' : e.estado === 'En mantenimiento' ? 'warn' : '';
    var liveTxt = e.estado === 'Fuera de servicio' ? 'Detenido' : e.estado === 'En mantenimiento' ? 'En intervenci\u00f3n' : 'En operaci\u00f3n';
    var corr = e.historial.filter(function (x) { return x.tipo === 'Correctivo'; }).length;
    var disp = e.estado === 'Fuera de servicio' ? 61 : Math.max(82, 99.4 - corr * 2.1 - (e.estado === 'En mantenimiento' ? 4 : 0));
    var C = 2 * Math.PI * 22, off = C * (1 - disp / 100);
    return '<div class="stage-hero" style="--acc-bg:var(--t-' + g.tone + '-bg)">' +
      '<div class="stage-ctrl"><span class="live ' + liveCls + '"><i></i>' + liveTxt + '</span><span class="sp"></span>' +
      '<button class="stage-btn" data-act="fPlay" title="Pausar / reanudar la animaci\u00f3n">' + I(F.paused ? 'play' : 'pause') + (F.paused ? 'Animar' : 'Pausar') + '</button>' +
      '<button class="stage-btn" data-act="fRedraw" title="Repetir la animaci\u00f3n de entrada">' + I('repeat') + '</button></div>' +
      M.ill(g.ill, { tone: g.tone, state: st.anim, draw: true, cls: 'ill' + (F.paused ? ' paused' : '') }) +
      (e.estado === 'En mantenimiento' ? '<div class="wrench-badge" title="Equipo en intervenci\u00f3n">' + I('wrench') + '</div>' : '') +
      '</div>' +
      '<div class="stage-meters" id="f-meters">' +
        '<div class="meter" style="animation-delay:.25s"><div class="l">Hor\u00f3metro</div><div class="v" id="m-hor"></div></div>' +
        '<div class="meter" style="animation-delay:.32s"><div class="l">Temperatura</div><div class="v" id="m-t"></div><span id="s-t"></span></div>' +
        '<div class="meter" style="animation-delay:.39s"><div class="l">Vibraci\u00f3n</div><div class="v" id="m-v"></div><span id="s-v"></span></div>' +
        '<div class="meter" style="animation-delay:.46s"><div class="l">Corriente</div><div class="v" id="m-a"></div><span id="s-a"></span></div>' +
        '<div class="meter wide" style="animation-delay:.53s"><svg class="ring" viewBox="0 0 54 54"><circle class="bgc" cx="27" cy="27" r="22" fill="none" stroke-width="6"/><circle class="fgc" id="ring" cx="27" cy="27" r="22" fill="none" stroke-width="6" stroke-linecap="round" transform="rotate(-90 27 27)" stroke-dasharray="' + C.toFixed(1) + '" stroke-dashoffset="' + C.toFixed(1) + '" data-off="' + off.toFixed(1) + '"/></svg>' +
          '<div><div class="l" style="font-size:10.5px;font-weight:700;text-transform:uppercase;letter-spacing:.06em;color:var(--ink-3)">Disponibilidad 12 meses</div><div class="v" style="font-size:20px;font-weight:800">' + M.num(disp, 1) + '%</div>' +
          '<div class="muted" style="font-size:11.5px">MTBF ' + M.num(2400 / (corr + 1)) + ' h \u00b7 MTTR ' + M.num(2 + corr * 0.7, 1) + ' h</div></div></div>' +
      '</div>' +
      '<div class="qr-card">' + qr(e.codigo) + '<div><div class="t">Etiqueta ' + e.codigo + '</div><div class="s">Escanea para abrir la hoja de vida o reportar una falla desde el celular.</div>' +
      '<button class="btn btn-sm" style="margin-top:8px" data-act="fPrintQr">' + I('printer') + 'Imprimir etiqueta</button></div></div>';
  }

  /* ---------------- Cabecera derecha ---------------- */
  function headHtml(e) {
    var g = M.grupo(e.grupoId), c = M.cliente(e.clienteId), u = M.user(e.responsableId);
    var nT = M.secciones(g).filter(function (s) { return s.tipo === 'tabla'; }).length;
    var docs = 4;
    var tabs = [['ficha', 'form', 'Ficha t\u00e9cnica', null], ['tablas', 'table', 'Tablas', nT], ['historial', 'history', 'Historial', e.historial.length], ['prog', 'calendar', 'Programaciones', e.planes.length], ['docs', 'file', 'Documentos', docs]];
    return '<div class="f-top"><div class="module-eyebrow"><span class="code" style="font-size:12px">' + e.codigo + '</span><span style="letter-spacing:.14em">' + h(g.nombre) + '</span></div><span class="cd-spacer"></span>' +
      '<button class="modal-x" data-act="closeModal" title="Cerrar (Esc)">\u00d7</button></div>' +
      '<div class="f-title">' + h(e.nombre) + ' ' + M.estadoPill(e.estado) + '</div>' +
      '<div class="f-meta">' +
        '<span class="chip"><i style="width:8px;height:8px;border-radius:50%;background:' + c.color + '"></i>' + h(c.nombre) + (c.propio ? ' \u00b7 propio' : '') + '</span>' +
        '<span class="chip">' + I('mappin') + h(e.sede) + '</span>' +
        '<span class="chip">' + I('tag') + h(e.marca + ' ' + e.modelo) + '</span>' +
        '<span class="chip">' + I('hash') + 'S/N ' + h(e.serial) + '</span>' +
        '<span class="chip">' + M.critHtml(e.criticidad) + '</span>' +
        '<span class="chip">' + (u ? M.avatar(u, 18) : I('users') + 'El coordinador asigna') + '</span>' +
      '</div>' +
      '<div class="f-actions">' +
        (F.edit ? '<button class="btn btn-primary btn-sm" data-act="fSave">' + I('check') + 'Guardar cambios</button><button class="btn btn-sm" data-act="fEdit">Cancelar</button>'
          : '<button class="btn btn-sm" data-act="fEdit">' + I('edit') + 'Editar ficha</button>') +
        '<button class="btn btn-sm" data-act="progEquipo" data-id="' + e.id + '">' + I('calendar') + 'Programar mantenimiento</button>' +
        '<button class="btn btn-sm" data-act="fFalla">' + I('alert') + 'Reportar falla</button>' +
        '<button class="btn btn-sm" data-act="fPrint">' + I('printer') + 'Hoja de vida PDF</button>' +
        '<button class="btn btn-sm btn-ghost" data-act="fDup">' + I('copy') + 'Duplicar</button>' +
      '</div>' +
      '<div class="f-tabs">' + tabs.map(function (t) {
        return '<button class="f-tab ' + (F.tab === t[0] ? 'on' : '') + '" data-act="fTab" data-t="' + t[0] + '">' + I(t[1]) + t[2] + (t[3] != null ? ' <span class="badge-n">' + t[3] + '</span>' : '') + '</button>';
      }).join('') + '</div>';
  }

  /* ---------------- Campos: valor e input ---------------- */
  function calcVal(fl, vals) {
    try {
      var expr = String(fl.formula || '').replace(/\{(\w+)\}/g, function (m, k) { var v = Number(vals[k]); return isNaN(v) ? 0 : v; });
      if (!/^[\d\s+\-*/().]+$/.test(expr)) { return ''; }
      return Math.round(Function('return (' + expr + ')')() * 100) / 100;
    } catch (x) { return ''; }
  }
  function showVal(fl, v, vals) {
    if (fl.type === 'calc') { v = calcVal(fl, vals); return v === '' ? '<span class="v empty">\u2014</span>' : '<div class="v">' + M.num(v, 1) + (fl.unit ? ' <span class="muted">' + fl.unit + '</span>' : '') + ' <span class="tag-dyn" title="' + h(fl.formula) + '">\u0192x</span></div>'; }
    if (v == null || v === '' || (Array.isArray(v) && !v.length)) { return '<div class="v empty">Sin dato</div>'; }
    var out;
    switch (fl.type) {
      case 'number': out = fl.unit === '$' ? M.money(v) : M.num(v) + (fl.unit ? ' <span class="muted">' + fl.unit + '</span>' : ''); break;
      case 'date': var d = M.parseIso(v); out = M.fds(d) + (fl.key.indexOf('garantia') === 0 || fl.key === 'soat' || fl.key === 'tecno' ? (d < M.TODAY ? ' <span class="pill t-rose">Vencida</span>' : ' <span class="pill t-green">Vigente</span>') : ''); break;
      case 'bool': out = v ? '<span class="pill t-green">' + I('check', 11) + ' S\u00ed</span>' : '<span class="pill t-slate">No</span>'; break;
      case 'multi': out = v.map(function (x) { return '<span class="pill t-slate" style="margin:0 4px 4px 0">' + h(x) + '</span>'; }).join(''); break;
      case 'url': out = '<a href="#" style="color:var(--t-blue)" data-act="noop">' + I('globe', 12) + ' Abrir enlace</a>'; break;
      case 'lookup': out = h(v) + ' <span class="tag-dyn" title="Lista del Contenedor: ' + h(fl.source || '') + '">' + I('db', 9) + '</span>'; break;
      case 'file': out = '<span class="pill t-blue">' + I('image', 11) + ' ' + h(v) + '</span>'; break;
      case 'readonly': out = h(v) + ' <span class="muted" title="Lo llena una regla o importaci\u00f3n">' + I('lock', 11) + '</span>'; break;
      default: out = h(v);
    }
    return '<div class="v">' + out + '</div>';
  }
  M.fieldInput = function (fl, v, attrs) {
    attrs = attrs || '';
    var cls = 'in';
    switch (fl.type) {
      case 'number': return (fl.unit ? '<div class="unit">' : '') + '<input class="' + cls + '" type="number" value="' + h(v) + '" ' + attrs + '>' + (fl.unit ? '<span>' + h(fl.unit) + '</span></div>' : '');
      case 'date': return '<input class="' + cls + '" type="date" value="' + h(v) + '" ' + attrs + '>';
      case 'bool': return '<label class="switch"><input type="checkbox" ' + (v ? 'checked' : '') + ' ' + attrs + '><span></span></label>';
      case 'select': case 'lookup': case 'user':
        var opts = fl.type === 'user' ? M.USERS.map(function (u) { return u.nombre; }) : fl.type === 'lookup' ? ['Distribuciones El\u00e9ctricas del Valle', 'Ferreter\u00eda Industrial Cali', 'Repuestos & Motores S.A.S.', 'Climatizaci\u00f3n Total'] : (fl.options || []);
        return '<select class="' + cls + '" ' + attrs + '><option value="">\u2014</option>' + opts.map(function (o) { return '<option' + (o === v ? ' selected' : '') + '>' + h(o) + '</option>'; }).join('') + '</select>';
      case 'multi': return '<select class="' + cls + '" multiple style="height:72px" ' + attrs + '>' + (fl.options || []).map(function (o) { return '<option' + ((v || []).indexOf(o) >= 0 ? ' selected' : '') + '>' + h(o) + '</option>'; }).join('') + '</select>';
      case 'calc': return '<input class="' + cls + '" disabled value="Se calcula: ' + h(fl.formula) + '">';
      case 'readonly': return '<input class="' + cls + '" disabled value="' + h(v) + '">';
      case 'file': return '<label class="btn btn-sm" style="width:100%">' + I('image') + (v ? h(v) : 'Subir archivo') + '</label>';
      default: return '<input class="' + cls + '" value="' + h(v) + '" ' + attrs + '>';
    }
  };
  function readInput(fl, el) {
    if (!el) { return undefined; }
    if (fl.type === 'bool') { return el.checked; }
    if (fl.type === 'multi') { return Array.prototype.filter.call(el.options, function (o) { return o.selected; }).map(function (o) { return o.value; }); }
    if (fl.type === 'number') { return el.value === '' ? '' : Number(el.value); }
    return el.value;
  }

  /* ---------------- Pestana: Ficha tecnica ---------------- */
  var BASE = [
    { key: '_cliente', label: 'Cliente', type: 'select' }, { key: '_sede', label: 'Sede / ubicaci\u00f3n', type: 'text' },
    { key: '_marca', label: 'Marca', type: 'text' }, { key: '_modelo', label: 'Modelo', type: 'text' },
    { key: '_serial', label: 'Serial', type: 'text' }, { key: '_estado', label: 'Estado', type: 'select', options: Object.keys(M.ESTADOS) },
    { key: '_crit', label: 'Criticidad', type: 'select', options: ['Alta', 'Media', 'Baja'] }, { key: '_inst', label: 'Instalado el', type: 'date' },
    { key: '_resp', label: 'Responsable', type: 'select', options: ['El coordinador asigna'].concat(M.USERS.map(function (u) { return u.nombre; })) },
    { key: '_hor', label: 'Hor\u00f3metro', type: 'number', unit: 'h' }
  ];
  function baseVals(e) {
    var u = M.user(e.responsableId);
    return { _cliente: M.cliente(e.clienteId).nombre, _sede: e.sede, _marca: e.marca, _modelo: e.modelo, _serial: e.serial, _estado: e.estado,
      _crit: e.criticidad === 3 ? 'Alta' : e.criticidad === 2 ? 'Media' : 'Baja', _inst: M.iso(e.instalado), _resp: u ? u.nombre : 'El coordinador asigna', _hor: e.horometro };
  }
  function kvSection(title, fields, vals, opts) {
    opts = opts || {};
    var body = '<div class="' + (F.edit ? 'fgrid' : 'kv') + '">' + fields.map(function (fl) {
      if (F.edit) {
        var f2 = fl.key === '_cliente' ? { key: fl.key, type: 'select', options: M.CLIENTES.map(function (c) { return c.nombre; }) } : fl;
        return '<div class="fld ' + (fl.w === 3 || fl.type === 'multi' ? 'w3' : '') + '"><label>' + h(fl.label) + (fl.type === 'calc' ? ' <span class="tag-dyn">\u0192x</span>' : '') + '</label>' + M.fieldInput(f2, vals[fl.key], 'data-fk="' + fl.key + '"') + '</div>';
      }
      return '<div style="' + (fl.w === 3 ? 'grid-column:span 2' : '') + '"><div class="k">' + h(fl.label) + '</div>' + showVal(fl, vals[fl.key], vals) + '</div>';
    }).join('') + '</div>';
    return '<div class="sec ' + (opts.full ? 'full' : '') + '"><div class="sec-h">' + (opts.icon ? '<span class="muted">' + I(opts.icon, 15) + '</span>' : '') + '<h5>' + h(title) + '</h5>' +
      (opts.linked ? '<span class="lnk" style="font-size:10.5px;font-weight:700;padding:2px 7px;border-radius:6px;background:var(--t-blue-bg);color:var(--t-blue);display:inline-flex;gap:4px;align-items:center" title="Bloque de la biblioteca: un cambio en su estructura se refleja en todas las estructuras que lo usan">' + I('link', 11) + 'Bloque compartido</span>' : '') +
      '<span class="sp"></span>' + (opts.secId && !F.edit ? '<button class="mini-btn" title="Agregar un campo a esta secci\u00f3n" data-act="fAddField" data-s="' + opts.secId + '">' + I('plus') + '</button>' : '') + '</div>' + body + '</div>';
  }
  function tabFicha(e) {
    var g = M.grupo(e.grupoId), html = '<div class="sec-grid">';
    html += kvSection('Datos generales', BASE, baseVals(e), { icon: 'clipboard', full: true });
    M.secciones(g).filter(function (s) { return s.tipo === 'campos'; }).forEach(function (s) {
      html += kvSection(s.nombre, s.campos, e.valores, { icon: s.icon || 'form', linked: s.linked, secId: s.id });
    });
    html += kvSection('Campos de la grilla (a medida)', M.GRID_FIELDS.map(function (fl) { return { key: 'dyn:' + fl.key, label: fl.label, type: fl.type, unit: fl.unit, options: fl.options }; }), (function () { var o = {}; for (var k in e.dyn) { o['dyn:' + k] = e.dyn[k]; } return o; })(), { icon: 'columns' });
    html += '</div>';
    if (!F.edit) {
      html += '<div style="display:flex;gap:8px;margin-top:14px;flex-wrap:wrap"><button class="add-inline" data-act="fAddSection" data-kind="campos">' + I('plus') + 'Secci\u00f3n de campos</button><button class="add-inline" data-act="fAddSection" data-kind="tabla">' + I('table') + 'Tabla din\u00e1mica</button><button class="add-inline" data-act="fAddSection" data-kind="ref">' + I('link') + 'Asociar bloque de la biblioteca</button>' +
        '<span class="muted" style="font-size:12px;align-self:center">Se agrega a la estructura <b>' + h(g.nombre) + '</b> y aparece en todos sus equipos.</span></div>';
    }
    return html;
  }

  /* ---------------- Pestana: Tablas ---------------- */
  function dtCell(fl, v, sid, ri) {
    var at = 'data-on="change:fCell" data-s="' + sid + '" data-r="' + ri + '" data-c="' + fl.key + '"';
    if (fl.key === 'resultado') {
      var tn = v === 'OK' ? 't-green' : v === 'Falla' ? 't-rose' : 't-amber';
      return '<td><select class="in pill ' + tn + '" style="height:26px;border:0;font-weight:700" ' + at + '>' + fl.options.map(function (o) { return '<option' + (o === v ? ' selected' : '') + '>' + o + '</option>'; }).join('') + '</select></td>';
    }
    if (fl.key === 'uso') {
      return '<td style="min-width:150px">' + '<div class="life"><input class="in" type="number" value="' + h(v) + '" style="width:76px" ' + at + '><div class="bar"><i></i></div></div></td>';
    }
    return '<td>' + M.fieldInput(fl, v, at) + '</td>';
  }
  function paintLife() {
    M.$$('#f-body tr[data-life]').forEach(function (tr) {
      var vida = Number(tr.getAttribute('data-life')), uso = Number((tr.querySelector('[data-c="uso"]') || {}).value || 0);
      var p = Math.min(100, Math.round(uso / vida * 100)), i = tr.querySelector('.life .bar i');
      if (i) { i.style.width = p + '%'; i.style.background = p > 85 ? 'var(--t-rose)' : p > 60 ? 'var(--t-amber)' : 'var(--t-green)'; i.title = p + '% de la vida util'; }
    });
  }
  function tabTablas(e) {
    var g = M.grupo(e.grupoId), ts = M.secciones(g).filter(function (s) { return s.tipo === 'tabla'; });
    var html = '';
    if (!ts.length) { html += '<div class="note">' + I('table') + '<span>Esta estructura no tiene tablas. Agrega una tabla din\u00e1mica (componentes, lecturas, checklist\u2026) desde la ficha o desde Configuraci\u00f3n.</span></div>'; }
    ts.forEach(function (s) {
      var rows = e.tablas[s.id] || (e.tablas[s.id] = []);
      html += '<div class="sec" style="margin-bottom:14px"><div class="sec-h"><span class="muted">' + I(s.icon || 'table', 15) + '</span><h5>' + h(s.nombre) + '</h5>' +
        (s.linked ? '<span style="font-size:10.5px;font-weight:700;padding:2px 7px;border-radius:6px;background:var(--t-blue-bg);color:var(--t-blue);display:inline-flex;gap:4px;align-items:center">' + I('link', 11) + 'Bloque compartido</span>' : '') +
        '<span class="badge-n">' + rows.length + '</span><span class="sp"></span><button class="btn btn-sm" data-act="fRowAdd" data-s="' + s.id + '">' + I('plus') + 'Fila</button></div>' +
        '<div style="overflow:auto"><table class="dt"><thead><tr>' + s.columnas.map(function (c) { return '<th>' + h(c.label) + (c.unit ? ' <span class="muted">(' + c.unit + ')</span>' : '') + '</th>'; }).join('') + '<th style="width:30px"></th></tr></thead><tbody>' +
        rows.map(function (r, ri) {
          return '<tr ' + (r.vida ? 'data-life="' + r.vida + '"' : '') + '>' + s.columnas.map(function (c) { return dtCell(c, r[c.key], s.id, ri); }).join('') + '<td><button class="rm" data-act="fRowDel" data-s="' + s.id + '" data-r="' + ri + '" title="Quitar fila">\u00d7</button></td></tr>';
        }).join('') + '</tbody>' +
        (s.columnas.some(function (c) { return c.key === 'resultado'; }) ? '<tfoot><tr><td colspan="' + (s.columnas.length + 1) + '">' + ['OK', 'Observaci\u00f3n', 'Falla'].map(function (k) { var n = rows.filter(function (r) { return r.resultado === k; }).length; return k + ': ' + n; }).join(' \u00b7 ') + '</td></tr></tfoot>' : '') +
        '</table></div></div>';
    });
    return html;
  }

  /* ---------------- Pestana: Historial ---------------- */
  var HT = { 'Preventivo': ['t-green', 'checkc'], 'Correctivo': ['t-rose', 'alert'], 'Inspecci\u00f3n': ['t-blue', 'eye'], 'Calibraci\u00f3n': ['t-violet', 'gauge'], 'Instalaci\u00f3n': ['t-slate', 'box'] };
  function costChart(e) {
    var months = [], i;
    for (i = 11; i >= 0; i--) { var d = new Date(M.TODAY.getFullYear(), M.TODAY.getMonth() - i, 1); months.push({ y: d.getFullYear(), m: d.getMonth(), v: 0, c: 0 }); }
    e.historial.forEach(function (x) { months.forEach(function (mm) { if (x.fecha.getFullYear() === mm.y && x.fecha.getMonth() === mm.m) { mm.v += x.costo; if (x.tipo === 'Correctivo') { mm.c += x.costo; } } }); });
    var mx = Math.max.apply(null, months.map(function (x) { return x.v; })) || 1;
    var bars = months.map(function (mm, k) {
      var hh = Math.round(mm.v / mx * 40), hc = Math.round(mm.c / mx * 40);
      return '<rect x="' + (k * 22 + 4) + '" y="' + (46 - hh) + '" width="14" height="' + Math.max(hh, 1) + '" rx="3" fill="var(--surface-3)"><animate attributeName="height" from="0" to="' + Math.max(hh, 1) + '" dur=".6s" fill="freeze"/><animate attributeName="y" from="46" to="' + (46 - hh) + '" dur=".6s" fill="freeze"/><title>' + M.MESES_L[mm.m] + ': ' + M.money(mm.v) + '</title></rect>' +
        (hc ? '<rect x="' + (k * 22 + 4) + '" y="' + (46 - hc) + '" width="14" height="' + hc + '" rx="3" fill="var(--t-rose)" opacity=".75"/>' : '') +
        '<text x="' + (k * 22 + 11) + '" y="54" font-size="6.5" text-anchor="middle" fill="var(--ink-3)">' + M.MESES_L[mm.m].slice(0, 1) + '</text>';
    }).join('');
    return '<svg viewBox="0 0 268 56" preserveAspectRatio="none">' + bars + '</svg>';
  }
  function tabHist(e) {
    var hs = e.historial, cost = hs.reduce(function (a, x) { return a + x.costo; }, 0), hrs = hs.reduce(function (a, x) { return a + x.horas; }, 0);
    var html = '<div class="hist-top">' +
      '<div class="hk"><div class="l">Intervenciones</div><div class="v">' + hs.length + '</div></div>' +
      '<div class="hk"><div class="l">Correctivos</div><div class="v" style="color:var(--t-rose)">' + hs.filter(function (x) { return x.tipo === 'Correctivo'; }).length + '</div></div>' +
      '<div class="hk"><div class="l">Horas t\u00e9cnicas</div><div class="v">' + hrs + ' h</div></div>' +
      '<div class="hk"><div class="l">Costo acumulado</div><div class="v">' + M.money(cost) + '</div></div>' +
      '<div class="hk"><div class="l">Costo por mes \u00b7 <span style="color:var(--t-rose)">correctivo</span></div>' + costChart(e) + '</div></div>';
    html += '<div style="display:flex;gap:8px;align-items:center;margin-bottom:12px"><div class="chipsel">' + ['Todos', 'Preventivo', 'Correctivo', 'Inspecci\u00f3n', 'Calibraci\u00f3n', 'Instalaci\u00f3n'].map(function (t) {
      return '<button class="' + (F.htype === t ? 'on' : '') + '" data-act="fHType" data-t="' + t + '">' + t + '</button>'; }).join('') + '</div><span class="cd-spacer"></span><button class="btn btn-sm" data-act="fHistAdd">' + I('plus') + 'Registrar intervenci\u00f3n</button></div>';
    html += '<div class="tl">' + hs.filter(function (x) { return F.htype === 'Todos' || x.tipo === F.htype; }).map(function (x) {
      var t = HT[x.tipo] || ['t-slate', 'box'], u = M.user(x.tecnico);
      return '<div class="tl-it"><span class="tl-dot" style="background:var(--' + t[0].replace('t-', 't-') + ')"></span>' +
        '<div class="tl-h"><span class="pill ' + t[0] + '">' + I(t[1], 11) + ' ' + h(x.tipo) + '</span><b>' + h(x.titulo) + '</b>' + (x.estado === 'En curso' ? '<span class="pill t-amber">En curso</span>' : '') + '<span class="sp"></span><span class="muted" style="font-size:12px">' + M.fds(x.fecha) + '</span></div>' +
        '<div class="tl-d">' + h(x.desc) + '</div>' +
        '<div class="tl-f">' + (u ? M.avatar(u, 20) : '') + '<span>' + I('clock', 11) + ' <b>' + x.horas + ' h</b></span>' + (x.costo ? '<span>' + I('dollar', 11) + ' <b>' + M.money(x.costo) + '</b></span>' : '') +
        (x.tarea ? '<span>Actividad <button class="task-badge" data-act="fTask" data-t="' + x.tarea + '">' + x.tarea + '</button></span>' : '') + '</div></div>';
    }).join('') + '</div>';
    return html;
  }

  /* ---------------- Pestana: Programaciones ---------------- */
  M.pipeHtml = function (flujoId, tablero, modo, userId) {
    var fl = M.FLUJOS.filter(function (x) { return x.id === flujoId; })[0] || M.FLUJOS[0], u = M.user(userId);
    return '<div class="pipe">' +
      '<div class="pipe-n"><span class="ic">' + I('calendar') + '</span><b>Programaci\u00f3n</b><small>Llega la fecha (menos la anticipaci\u00f3n)</small></div><span class="pipe-a"></span>' +
      '<div class="pipe-n"><span class="ic">' + I('flow') + '</span><b>' + h(fl.nombre) + '</b><small>Flujo de proceso \u00b7 ' + fl.pasos + ' pasos</small></div><span class="pipe-a"></span>' +
      '<div class="pipe-n"><span class="ic">' + I('board') + '</span><b>' + h(tablero || fl.tablero) + '</b><small>La actividad cae en el tablero</small></div><span class="pipe-a"></span>' +
      '<div class="pipe-n"><span class="ic">' + I(modo === 'fijo' && u ? 'user' : 'users') + '</span><b>' + (modo === 'fijo' && u ? h(u.nombre) : 'Coordinador') + '</b><small>' + (modo === 'fijo' && u ? 'Responsable fijo' : 'Asigna al t\u00e9cnico en el tablero') + '</small></div></div>';
  };
  M.planHtml = function (p, e, showEq) {
    var fl = M.FLUJOS.filter(function (x) { return x.id === p.flujo; })[0] || M.FLUJOS[0], u = M.user(p.userId);
    var tn = p.tipo === 'Inspecci\u00f3n' ? 't-blue' : p.tipo === 'Correctivo' ? 't-rose' : p.tipo === 'Calibraci\u00f3n' ? 't-violet' : 't-green';
    var n = p.proxima ? M.diffDays(p.proxima, M.TODAY) : null;
    return '<div class="plan" style="' + (p.activa ? '' : 'opacity:.55') + '"><span class="ic ' + tn + '">' + I(p.unidad === 'horas' ? 'gauge' : 'repeat') + '</span>' +
      '<div><div class="t">' + h(p.nombre) + (showEq ? ' <span class="muted" style="font-weight:600">\u00b7 ' + h(e.codigo + ' ' + e.nombre) + '</span>' : '') + '</div><div class="s">' +
        '<span>' + I('repeat') + 'Cada ' + p.cada + ' ' + p.unidad + '</span><span>' + I('flow') + h(fl.nombre) + '</span><span>' + I('board') + h(p.tablero) + '</span>' +
        '<span>' + I(p.modo === 'fijo' && u ? 'user' : 'users') + (p.modo === 'fijo' && u ? h(u.nombre) : 'El coordinador asigna') + '</span><span>' + I('clock') + 'Se crea ' + p.anticipa + ' d antes</span></div></div>' +
      '<div class="nx">' + (p.proxima ? '<b>' + M.fds(p.proxima) + '</b><small>' + (n < 0 ? 'vencida hace ' + (-n) + ' d' : n === 0 ? 'hoy' : 'en ' + n + ' d') + '</small>' : '<small>Sin fecha</small>') +
      '<div style="display:flex;gap:6px;justify-content:flex-end;margin-top:6px;align-items:center"><label class="switch" title="Activa"><input type="checkbox" ' + (p.activa ? 'checked' : '') + ' data-on="change:planToggle" data-e="' + e.id + '" data-p="' + p.id + '"><span></span></label>' +
      '<button class="mini-btn" title="Lanzar ahora (crear la actividad ya)" data-act="planRun" data-e="' + e.id + '" data-p="' + p.id + '">' + I('play') + '</button></div></div></div>';
  };
  function tabProg(e) {
    var p0 = e.planes[0];
    var html = M.pipeHtml(p0 ? p0.flujo : 'f1', p0 ? p0.tablero : null, p0 ? p0.modo : 'coordinador', p0 ? p0.userId : null);
    html += '<div style="display:flex;align-items:center;margin-bottom:10px"><b style="font-size:13px">Programaciones de este equipo</b><span class="cd-spacer"></span><button class="btn btn-sm btn-primary" data-act="progEquipo" data-id="' + e.id + '">' + I('plus') + 'Programar mantenimiento</button></div>';
    if (!e.planes.length) { html += '<div class="note">' + I('calendar') + '<span>Este equipo no tiene programaciones. Programa un preventivo para que la actividad caiga sola en el tablero del equipo t\u00e9cnico.</span></div>'; }
    html += e.planes.map(function (p) { return M.planHtml(p, e, false); }).join('');
    return html;
  }

  /* ---------------- Pestana: Documentos ---------------- */
  function tabDocs(e) {
    var docs = [['Manual del fabricante.pdf', 'file', '2,4 MB', 't-rose'], ['Certificado de calibraci\u00f3n 2026.pdf', 'checkc', '380 KB', 't-green'], ['Foto placa de datos.jpg', 'image', '1,1 MB', 't-blue'], ['Informe \u00faltimo mantenimiento.pdf', 'clipboard', '640 KB', 't-violet']];
    return '<div class="cards" style="grid-template-columns:repeat(auto-fill,minmax(200px,1fr))">' + docs.map(function (d) {
      return '<div class="eq-card" style="flex-direction:row;align-items:center"><span class="pill ' + d[3] + '" style="width:40px;height:40px;justify-content:center;border-radius:12px">' + I(d[1], 18) + '</span><div><div class="t" style="font-size:12.5px">' + h(d[0]) + '</div><div class="s">' + d[2] + ' \u00b7 ' + M.fds(M.addDays(M.TODAY, -e.n * 3)) + '</div></div></div>';
    }).join('') + '<label class="eq-card" style="border-style:dashed;align-items:center;justify-content:center;color:var(--ink-3);min-height:74px">' + I('plus', 18) + '<span style="font-size:12.5px;font-weight:700">Arrastra archivos o haz clic</span></label></div>' +
      '<div class="note" style="margin-top:14px">' + I('link') + '<span>Los documentos viven en el Gestor Documental del tenant y se vinculan al equipo; los informes de cada actividad cerrada se adjuntan aqu\u00ed autom\u00e1ticamente.</span></div>';
  }

  /* ---------------- Render y ciclo de vida ---------------- */
  function renderBody() {
    var e = F.eq, b = M.$('#f-body');
    if (!b) { return; }
    b.innerHTML = F.tab === 'ficha' ? tabFicha(e) : F.tab === 'tablas' ? tabTablas(e) : F.tab === 'historial' ? tabHist(e) : F.tab === 'prog' ? tabProg(e) : tabDocs(e);
    b.scrollTop = 0;
    if (F.tab === 'tablas') { paintLife(); }
  }
  function renderHead() { var x = M.$('#f-head'); if (x) { x.innerHTML = headHtml(F.eq); } }
  function renderStage() {
    var x = M.$('#f-stage'); if (!x) { return; }
    x.innerHTML = stageHtml(F.eq);
    paintMeters();
    setTimeout(function () { var r = M.$('#ring'); if (r) { r.style.strokeDashoffset = r.getAttribute('data-off'); } }, 120);
  }
  M.openFicha = function (id, tab) {
    var e = eqBy(id); if (!e) { return; }
    if (F.bg) { M.closeModal(F.bg); }
    F.eq = e; F.tab = tab || 'ficha'; F.edit = false; F.paused = false; F.htype = 'Todos';
    teleInit(e);
    F.bg = M.modal('<div class="ficha-wrap"><div class="stage" id="f-stage"></div><div class="f-main"><div class="f-head" id="f-head"></div><div class="f-body" id="f-body"></div></div></div>', 'ficha', function () {
      clearInterval(F.timer); F.timer = null; F.bg = null; F.eq = null;
    });
    renderStage(); renderHead(); renderBody();
    clearInterval(F.timer); F.timer = setInterval(teleTick, 1000);
  };
  M.refreshFicha = function () { if (F.eq) { renderStage(); renderHead(); renderBody(); } };
  ACT.openFicha = function (el) { M.openFicha(el.getAttribute('data-id')); };
  ACT.fTab = function (el) { F.tab = el.getAttribute('data-t'); if (F.tab !== 'ficha') { F.edit = false; } renderHead(); renderBody(); };
  ACT.fPlay = function () { F.paused = !F.paused; var s = M.$('#f-stage svg.ill'); if (s) { s.classList.toggle('paused', F.paused); } M.$('#f-stage .stage-ctrl').outerHTML; renderStageCtrl(); };
  function renderStageCtrl() { var b = M.$('[data-act="fPlay"]'); if (b) { b.innerHTML = I(F.paused ? 'play' : 'pause') + (F.paused ? 'Animar' : 'Pausar'); } }
  ACT.fRedraw = function () { renderStage(); };
  ACT.fEdit = function () { F.edit = !F.edit; F.tab = 'ficha'; renderHead(); renderBody(); };
  ACT.fSave = function () {
    var e = F.eq, g = M.grupo(e.grupoId);
    var val = function (k) { var el = M.$('#f-body [data-fk="' + k + '"]'); return el; };
    var cl = M.CLIENTES.filter(function (c) { return c.nombre === val('_cliente').value; })[0];
    if (cl) { e.clienteId = cl.id; }
    e.sede = val('_sede').value; e.marca = val('_marca').value; e.modelo = val('_modelo').value; e.serial = val('_serial').value;
    e.estado = val('_estado').value || e.estado;
    e.criticidad = { 'Alta': 3, 'Media': 2, 'Baja': 1 }[val('_crit').value] || e.criticidad;
    e.instalado = M.parseIso(val('_inst').value) || e.instalado;
    var u = M.USERS.filter(function (x) { return x.nombre === val('_resp').value; })[0]; e.responsableId = u ? u.id : null;
    e.horometro = Number(val('_hor').value) || e.horometro;
    M.secciones(g).filter(function (s) { return s.tipo === 'campos'; }).forEach(function (s) { s.campos.forEach(function (fl) { var r = readInput(fl, val(fl.key)); if (r !== undefined) { e.valores[fl.key] = r; } }); });
    M.GRID_FIELDS.forEach(function (fl) { var r = readInput(fl, val('dyn:' + fl.key)); if (r !== undefined) { e.dyn[fl.key] = r; } });
    F.edit = false; teleInit(e); renderStage(); renderHead(); renderBody(); M.render();
    M.toast('Hoja de vida de ' + e.codigo + ' actualizada');
  };
  ON.fCell = function (el) {
    var e = F.eq, sid = el.getAttribute('data-s'), ri = +el.getAttribute('data-r'), k = el.getAttribute('data-c');
    var row = e.tablas[sid][ri];
    row[k] = el.type === 'number' ? Number(el.value) : el.value;
    if (k === 'resultado') { renderBody(); } else { paintLife(); }
  };
  ACT.fRowAdd = function (el) {
    var e = F.eq, sid = el.getAttribute('data-s'), s = M.secciones(M.grupo(e.grupoId)).filter(function (x) { return x.id === sid; })[0], r = {};
    s.columnas.forEach(function (c) { r[c.key] = c.type === 'date' ? M.iso(M.TODAY) : c.key === 'resultado' ? 'OK' : c.key === 'vida' ? 4000 : c.type === 'number' ? 0 : ''; });
    e.tablas[sid].push(r); renderBody(); renderHead();
    var last = M.$$('#f-body tr:last-child .in')[0]; if (last) { last.focus(); }
  };
  ACT.fRowDel = function (el) { F.eq.tablas[el.getAttribute('data-s')].splice(+el.getAttribute('data-r'), 1); renderBody(); };
  ACT.fHType = function (el) { F.htype = el.getAttribute('data-t'); renderBody(); };
  ACT.fTask = function (el) {
    var t = el.getAttribute('data-t');
    M.modal('<div class="modal-head"><div class="module-icon">' + I('tasks') + '</div><div><h3>Actividad ' + t + '</h3><p>As\u00ed se ver\u00eda el v\u00ednculo: la actividad del tablero que gener\u00f3 la programaci\u00f3n.</p></div><button class="modal-x" data-act="closeModal">\u00d7</button></div>' +
      '<div class="modal-body">' + M.pipeHtml('f1', null, 'coordinador') + '<div class="note">' + I('link') + '<span>En el producto este bot\u00f3n abre el <b>detalle de la tarea</b> (TaskDetailModal) con su flujo embebido, formulario de mantenimiento, checklist y documentos. Al cerrarla, el registro vuelve al historial del equipo con horas, costo y hallazgos.</span></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn btn-primary" data-act="closeModal">Entendido</button></div>', 'md');
  };
  ACT.fHistAdd = function () {
    var e = F.eq;
    e.historial.unshift({ id: M.uid('h'), tipo: 'Inspecci\u00f3n', fecha: M.TODAY, titulo: 'Inspecci\u00f3n \u00b7 registro manual', desc: 'Registro agregado desde la hoja de vida (maqueta).', tecnico: 'u4', tarea: null, horas: 1, costo: 0, estado: 'Cerrada' });
    renderHead(); renderBody(); M.toast('Intervenci\u00f3n registrada en el historial');
  };
  ACT.fFalla = function () {
    var e = F.eq, t = 'T00' + (900 + e.n);
    e.historial.unshift({ id: M.uid('h'), tipo: 'Correctivo', fecha: M.TODAY, titulo: 'Correctivo \u00b7 falla reportada', desc: 'Falla reportada desde la hoja de vida. Se lanz\u00f3 el flujo MTTO CORRECTIVO.', tecnico: e.responsableId || 'u4', tarea: t, horas: 0, costo: 0, estado: 'En curso' });
    e.estado = 'En mantenimiento'; teleInit(e); renderStage(); renderHead(); F.tab = 'historial'; renderHead(); renderBody(); M.render();
    M.toast('Actividad ' + t + ' creada en \u201cMantenimientos \u00b7 Coordinaci\u00f3n\u201d (flujo MTTO CORRECTIVO)');
  };
  ACT.fPrint = function () { M.toast('Se generar\u00eda la hoja de vida en PDF con membrete (plantilla de documentos)'); };
  ACT.fPrintQr = function () { M.toast('Etiqueta QR enviada a impresi\u00f3n (maqueta)'); };
  ACT.noop = function () {};
  ACT.fDup = function () {
    var e = F.eq, c = JSON.parse(JSON.stringify(e));
    c.id = 'eq' + M.nextN; c.n = M.nextN; c.codigo = 'EQ-' + ('000' + M.nextN).slice(-4); M.nextN++;
    c.nombre = e.nombre + ' (copia)'; c.serial = ''; c.historial = []; c.planes = [];
    c.instalado = M.TODAY; c.ultimo = null; c.proximo = null;
    M.EQUIPOS.push(c); M.render(); M.openFicha(c.id); M.toast('Equipo duplicado como ' + c.codigo + ' (misma estructura y ficha, sin historial)');
  };
  ACT.planToggle = function () {};
  ON.planToggle = function (el) {
    var e = eqBy(el.getAttribute('data-e')), p = e.planes.filter(function (x) { return x.id === el.getAttribute('data-p'); })[0];
    p.activa = el.checked; if (F.eq) { renderBody(); } if (M.renderProg) { M.renderProg(); } M.render();
  };
  ACT.planRun = function (el) {
    var e = eqBy(el.getAttribute('data-e')), p = e.planes.filter(function (x) { return x.id === el.getAttribute('data-p'); })[0];
    var t = 'T00' + (950 + e.n);
    e.historial.unshift({ id: M.uid('h'), tipo: p.tipo, fecha: M.TODAY, titulo: p.nombre + ' \u00b7 lanzado manualmente', desc: 'Actividad creada desde la programaci\u00f3n. Pendiente de ejecuci\u00f3n.', tecnico: p.userId || 'u4', tarea: t, horas: 0, costo: 0, estado: 'En curso' });
    if (F.eq) { renderHead(); renderBody(); }
    var fl = M.FLUJOS.filter(function (x) { return x.id === p.flujo; })[0];
    M.toast('Actividad ' + t + ' creada en \u201c' + h(p.tablero) + '\u201d con el flujo ' + h(fl.nombre));
  };

  /* -------- Crear campo / seccion desde la ficha (impacta la estructura) -------- */
  ACT.fAddField = function (el) {
    var e = F.eq, g = M.grupo(e.grupoId), sid = el.getAttribute('data-s');
    var raw = g.secciones.filter(function (s) { return s.id === sid; })[0];
    var linked = raw && raw.tipo === 'ref' ? M.bloque(raw.ref) : null;
    var uses = linked ? M.GRUPOS.filter(function (gg) { return gg.secciones.some(function (s) { return s.ref === linked.id; }); }).length : 0;
    M.quickFieldModal(linked ? '<div class="note blue">' + I('link') + '<span>Esta secci\u00f3n es el bloque compartido <b>' + h(linked.nombre) + '</b>: el campo nuevo aparecer\u00e1 en las <b>' + uses + '</b> estructuras que lo usan.</span></div>' : '', function (fl) {
      (linked ? linked.campos : raw.campos).push(fl);
      M.toast('Campo \u201c' + h(fl.label) + '\u201d agregado a ' + h(linked ? linked.nombre : raw.nombre));
      renderBody();
    });
  };
  M.quickFieldModal = function (extra, cb) {
    var sel = 'text';
    var bg = M.modal('<div class="modal-head"><div class="module-icon">' + I('plus') + '</div><div><h3>Nuevo campo</h3><p>Se crea sin c\u00f3digo y queda disponible en filtros y exportaci\u00f3n.</p></div><button class="modal-x" data-act="closeModal">\u00d7</button></div>' +
      '<div class="modal-body">' + (extra || '') + '<div class="fgrid" style="margin-top:10px"><div class="fld w3"><label>Etiqueta</label><input class="in" id="qf-l" placeholder="Ej: Presi\u00f3n de trabajo"></div><div class="fld"><label>Unidad (opcional)</label><input class="in" id="qf-u" placeholder="psi, h, kW\u2026"></div><div class="fld"><label>Clave</label><input class="in" id="qf-k" disabled placeholder="auto"></div>' +
      '<div class="fld w6"><label>Tipo de campo</label><div class="type-grid" id="qf-t">' + M.TIPOS.map(function (t) { return '<button class="type-opt ' + (t.k === sel ? 'on' : '') + '" data-k="' + t.k + '">' + I(t.i) + t.l + '</button>'; }).join('') + '</div></div>' +
      '<div class="fld w6" id="qf-opts" style="display:none"><label>Opciones (una por l\u00ednea)</label><textarea class="in" rows="3" id="qf-o"></textarea></div></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" id="qf-ok">Crear campo</button></div>', 'md');
    var L = bg.querySelector('#qf-l'); L.focus();
    L.oninput = function () { bg.querySelector('#qf-k').value = M.slug(L.value); };
    bg.querySelector('#qf-t').onclick = function (ev) {
      var b = ev.target.closest('.type-opt'); if (!b) { return; }
      sel = b.getAttribute('data-k');
      bg.querySelectorAll('.type-opt').forEach(function (x) { x.classList.toggle('on', x === b); });
      bg.querySelector('#qf-opts').style.display = (sel === 'select' || sel === 'multi') ? '' : 'none';
    };
    bg.querySelector('#qf-ok').onclick = function () {
      if (!L.value.trim()) { L.focus(); return; }
      var fl = { key: M.slug(L.value) + '_' + Math.random().toString(36).slice(2, 5), label: L.value.trim(), type: sel };
      var u = bg.querySelector('#qf-u').value.trim(); if (u) { fl.unit = u; }
      if (sel === 'select' || sel === 'multi') { fl.options = bg.querySelector('#qf-o').value.split('\n').map(function (x) { return x.trim(); }).filter(Boolean); }
      if (sel === 'calc') { fl.formula = '0'; }
      M.closeModal(bg); cb(fl);
    };
  };
  ACT.fAddSection = function (el) {
    var kind = el.getAttribute('data-kind'), e = F.eq, g = M.grupo(e.grupoId);
    if (kind === 'ref') { M.pickBlock(g, function () { renderHead(); renderBody(); }); return; }
    M.promptModal(kind === 'tabla' ? 'Nueva tabla din\u00e1mica' : 'Nueva secci\u00f3n de campos', 'Nombre', kind === 'tabla' ? 'Mediciones de aislamiento' : 'Datos adicionales', function (n) {
      var s = kind === 'tabla'
        ? { id: M.uid('tab'), tipo: 'tabla', nombre: n, columnas: [{ key: 'fecha', label: 'Fecha', type: 'date' }, { key: 'descripcion', label: 'Descripci\u00f3n', type: 'text' }, { key: 'valor', label: 'Valor', type: 'number' }] }
        : { id: M.uid('sec'), tipo: 'campos', nombre: n, campos: [{ key: 'observacion_' + Math.random().toString(36).slice(2, 5), label: 'Observaci\u00f3n', type: 'text', w: 3 }] };
      g.secciones.push(s);
      if (kind === 'tabla') { M.EQUIPOS.filter(function (x) { return x.grupoId === g.id; }).forEach(function (x) { x.tablas[s.id] = []; }); F.tab = 'tablas'; }
      renderHead(); renderBody();
      M.toast((kind === 'tabla' ? 'Tabla' : 'Secci\u00f3n') + ' \u201c' + h(n) + '\u201d agregada a la estructura ' + h(g.nombre));
    });
  };
  M.pickBlock = function (g, cb) {
    var used = g.secciones.filter(function (s) { return s.tipo === 'ref'; }).map(function (s) { return s.ref; });
    var bg = M.modal('<div class="modal-head"><div class="module-icon">' + I('link') + '</div><div><h3>Asociar bloque de la biblioteca</h3><p>Los bloques son estructuras reutilizables (campos o tablas). Quedan vinculados: si cambian, cambian en todas.</p></div><button class="modal-x" data-act="closeModal">\u00d7</button></div>' +
      '<div class="modal-body"><div class="cli-list" style="grid-template-columns:1fr 1fr">' + M.BLOQUES.map(function (b) {
        var on = used.indexOf(b.id) >= 0;
        var n = M.GRUPOS.filter(function (gg) { return gg.secciones.some(function (s) { return s.ref === b.id; }); }).length;
        return '<div class="blk" data-b="' + b.id + '" style="' + (on ? 'opacity:.5;cursor:not-allowed' : '') + '"><span class="ic">' + I(b.icon) + '</span><div><div class="t">' + h(b.nombre) + ' <span class="pill ' + (b.tipo === 'tabla' ? 't-violet' : 't-blue') + '">' + (b.tipo === 'tabla' ? 'Tabla' : 'Campos') + '</span></div><div class="s">' + h(b.desc) + '</div><div class="used">' + (on ? 'Ya est\u00e1 en esta estructura' : 'Usado en ' + n + ' estructura' + (n === 1 ? '' : 's')) + '</div></div></div>';
      }).join('') + '</div></div>', 'md');
    bg.querySelector('.cli-list').onclick = function (ev) {
      var b = ev.target.closest('.blk'); if (!b) { return; }
      var id = b.getAttribute('data-b'); if (used.indexOf(id) >= 0) { return; }
      var s = { id: M.uid('ref'), tipo: 'ref', ref: id }; g.secciones.push(s);
      var blk = M.bloque(id);
      if (blk.tipo === 'tabla') { M.EQUIPOS.filter(function (x) { return x.grupoId === g.id; }).forEach(function (x) { x.tablas[s.id] = []; }); }
      M.closeModal(bg); cb(s); M.toast('Bloque \u201c' + h(blk.nombre) + '\u201d asociado a ' + h(g.nombre));
    };
  };
})();
