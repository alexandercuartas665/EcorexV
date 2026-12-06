/* =====================================================================
   MAQUETA Mantenimientos - CONFIGURACION del modulo:
   - Estructuras de equipo (tipos): icono animado, color, secciones de
     campos, tablas dinamicas y bloques de la biblioteca (vinculados).
   - Biblioteca de bloques reutilizables (campos o tablas).
   - Campos de la grilla (a medida, columnas para todos los equipos).
   - Programacion: flujo / tablero / asignacion por defecto.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;
  var C = { sec: 'estructuras', gid: 'g-motor', bid: 'blk-placa', sel: null, bg: null };

  M.openConfig = function (sec) {
    C.sec = sec || 'estructuras'; C.sel = null;
    C.bg = M.modal('<div class="modal-head"><div class="module-icon">' + I('settings') + '</div><div><h3>Configuraci\u00f3n de Mantenimientos</h3><p>Estructuras de equipo, bloques reutilizables, campos de la grilla y reglas de programaci\u00f3n. Todo sin c\u00f3digo.</p></div><button class="modal-x" data-act="closeModal">\u00d7</button></div>' +
      '<div class="cfg" id="cfg"></div>' +
      '<div class="modal-foot"><span class="muted" style="font-size:12px">Los cambios se aplican al instante en la grilla, el asistente y las hojas de vida (maqueta).</span><span class="sp"></span><button class="btn btn-primary" data-act="closeModal">Listo</button></div>', 'ficha', function () { C.bg = null; M.render(); M.refreshFicha(); });
    render();
  };
  ACT.openConfig = function (el) { var s = el.getAttribute('data-sec'); if (M.$('.wz')) { M.closeModal(); } M.openConfig(s); };

  function render() {
    var box = M.$('#cfg'); if (!box) { return; }
    var nav = [['estructuras', 'layers', 'Estructuras de equipo', M.GRUPOS.length + ' tipos'], ['biblioteca', 'link', 'Biblioteca de bloques', M.BLOQUES.length + ' bloques'], ['grilla', 'columns', 'Campos de la grilla', M.GRID_FIELDS.length + ' campos a medida'], ['programacion', 'calendar', 'Programaci\u00f3n', 'Flujos y tableros']];
    var html = '<div class="cfg-nav">' + nav.map(function (n) { return '<a class="nav-link ' + (C.sec === n[0] ? 'active' : '') + '" data-act="cfgSec" data-s="' + n[0] + '">' + I(n[1]) + '<span>' + n[2] + '<small>' + n[3] + '</small></span></a>'; }).join('') +
      '<div class="note" style="margin-top:auto">' + I('sparkles') + '<span>Como en Requerimientos y Conciliaci\u00f3n: campos EAV + tablas, sin migraciones por cada campo nuevo.</span></div></div>';
    if (C.sec === 'estructuras') { html += listGrupos() + '<div class="cfg-ed" id="cfg-ed">' + edGrupo() + '</div>'; }
    else if (C.sec === 'biblioteca') { html += listBloques() + '<div class="cfg-ed" id="cfg-ed">' + edBloque() + '</div>'; }
    else if (C.sec === 'grilla') { html += '<div class="cfg-list"><div class="dd-title">Campos de la grilla</div><div class="note">' + I('columns') + '<span>Columnas a medida comunes a <b>todos</b> los equipos (como \u201c+ Campos\u201d del conciliador). Se pueden ordenar, agrupar, filtrar y exportar.</span></div></div><div class="cfg-ed" id="cfg-ed">' + edGrilla() + '</div>'; }
    else { html += '<div class="cfg-list"><div class="dd-title">Programaci\u00f3n</div><div class="note">' + I('flow') + '<span>Define qu\u00e9 flujo se lanza seg\u00fan el tipo de mantenimiento y en qu\u00e9 tablero cae la actividad.</span></div></div><div class="cfg-ed" id="cfg-ed">' + edProg() + '</div>'; }
    box.innerHTML = html;
  }
  function renderEd() { var e = M.$('#cfg-ed'); if (!e) { render(); return; } var st = e.scrollTop; e.innerHTML = C.sec === 'estructuras' ? edGrupo() : C.sec === 'biblioteca' ? edBloque() : C.sec === 'grilla' ? edGrilla() : edProg(); e.scrollTop = st; }

  /* ---------------- Estructuras ---------------- */
  function listGrupos() {
    return '<div class="cfg-list"><div class="dd-title">Tipos de equipo</div>' + M.GRUPOS.map(function (g) {
      var n = M.EQUIPOS.filter(function (e) { return e.grupoId === g.id; }).length;
      return '<div class="cfg-li ' + (C.gid === g.id ? 'on' : '') + '" data-act="cfgG" data-id="' + g.id + '"><span class="ill">' + M.ill(g.ill, { tone: g.tone, mini: true }) + '</span><div><div class="t">' + h(g.nombre) + '</div><div class="s">' + n + ' equipos \u00b7 ' + g.secciones.length + ' secciones</div></div></div>';
    }).join('') + '<button class="dd-add" data-act="cfgNewG">' + I('plus', 12) + ' Nuevo tipo de equipo</button></div>';
  }
  function fieldRow(fl, owner, idx, n) {
    var on = C.sel && C.sel.owner === owner && C.sel.idx === idx;
    var flags = [fl.unit ? fl.unit : '', fl.required ? 'obligatorio' : '', fl.grid ? 'en grilla' : ''].filter(Boolean).join(' \u00b7 ');
    var row = '<div class="cfg-fld ' + (on ? 'on' : '') + '" data-act="cfgSel" data-o="' + owner + '" data-i="' + idx + '"><span class="grip">\u22ee\u22ee</span>' + I((M.TIPOS.filter(function (t) { return t.k === fl.type; })[0] || {}).i || 'txt', 14) + '<span style="font-weight:600">' + h(fl.label) + '</span>' + (flags ? '<span class="fl">' + h(flags) + '</span>' : '') + '<span class="ty">' + M.tipoLabel(fl.type) + '</span>' +
      '<button class="mini-btn" data-act="cfgMv" data-o="' + owner + '" data-i="' + idx + '" data-d="-1" ' + (idx === 0 ? 'disabled' : '') + '>\u25b2</button><button class="mini-btn" data-act="cfgMv" data-o="' + owner + '" data-i="' + idx + '" data-d="1" ' + (idx === n - 1 ? 'disabled' : '') + '>\u25bc</button><button class="mini-btn" data-act="cfgDel" data-o="' + owner + '" data-i="' + idx + '" title="Quitar">' + I('trash') + '</button></div>';
    return row + (on ? fieldPanel(fl, owner, idx) : '');
  }
  function fieldPanel(fl, owner, idx) {
    var at = function (p) { return 'data-on="input:cfgF" data-o="' + owner + '" data-i="' + idx + '" data-p="' + p + '"'; };
    var ch = function (p) { return 'data-on="change:cfgF" data-o="' + owner + '" data-i="' + idx + '" data-p="' + p + '"'; };
    var html = '<div class="fld-panel"><div class="fgrid">' +
      '<div class="fld w3"><label>Etiqueta</label><input class="in" value="' + h(fl.label) + '" ' + at('label') + '></div>' +
      '<div class="fld"><label>Clave</label><input class="in" value="' + h(fl.key) + '" disabled></div>' +
      '<div class="fld"><label>Unidad</label><input class="in" value="' + h(fl.unit || '') + '" placeholder="kW, h, psi\u2026" ' + at('unit') + '></div>' +
      '<div class="fld w6"><label>Tipo</label><div class="type-grid">' + M.TIPOS.map(function (t) { return '<button class="type-opt ' + (t.k === fl.type ? 'on' : '') + '" data-act="cfgType" data-o="' + owner + '" data-i="' + idx + '" data-k="' + t.k + '">' + I(t.i) + t.l + '</button>'; }).join('') + '</div></div>';
    if (fl.type === 'select' || fl.type === 'multi') { html += '<div class="fld w6"><label>Opciones (una por l\u00ednea)</label><textarea class="in" rows="4" ' + ch('options') + '>' + h((fl.options || []).join('\n')) + '</textarea></div>'; }
    if (fl.type === 'calc') { html += '<div class="fld w6"><label>F\u00f3rmula (usa {clave} de otros campos; SUM, MIN, MAX, ROUND)</label><input class="in" style="font-family:ui-monospace,Consolas,monospace" value="' + h(fl.formula || '') + '" placeholder="{kva} * 0.22" ' + at('formula') + '></div>'; }
    if (fl.type === 'lookup') {
      html += '<div class="fld"><label>Modelo</label><select class="in"><option>Directorio</option><option>COMPRAS_SISTEMA</option><option>INVENTARIOS</option></select></div><div class="fld"><label>Tabla</label><select class="in"><option>Proveedores</option><option>Clientes</option><option>Repuestos</option></select></div><div class="fld"><label>Columna a mostrar</label><select class="in"><option>Raz\u00f3n social</option><option>NIT</option></select></div>';
    }
    html += '<div class="fld w6" style="flex-direction:row;gap:18px;flex-wrap:wrap;align-items:center">' +
      '<label style="display:flex;gap:8px;align-items:center;text-transform:none;letter-spacing:0;font-size:12.5px;color:var(--ink-2)"><span class="switch"><input type="checkbox" ' + (fl.required ? 'checked' : '') + ' ' + ch('required') + '><span></span></span>Obligatorio</label>' +
      '<label style="display:flex;gap:8px;align-items:center;text-transform:none;letter-spacing:0;font-size:12.5px;color:var(--ink-2)"><span class="switch"><input type="checkbox" ' + (fl.filter !== false ? 'checked' : '') + ' ' + ch('filter') + '><span></span></span>Ofrecer como filtro</label>' +
      (owner.indexOf('grid') === 0 ? '' : '<label style="display:flex;gap:8px;align-items:center;text-transform:none;letter-spacing:0;font-size:12.5px;color:var(--ink-2)"><span class="switch"><input type="checkbox" ' + (fl.grid ? 'checked' : '') + ' ' + ch('grid') + '><span></span></span>Mostrar como columna en la grilla</label>') +
      '<label style="display:flex;gap:8px;align-items:center;text-transform:none;letter-spacing:0;font-size:12.5px;color:var(--ink-2)">Ancho <select class="in" style="height:30px" ' + ch('w') + '><option value="">1/3</option><option value="3"' + (fl.w === 3 ? ' selected' : '') + '>1/2</option></select></label></div>' +
      '<div class="fld w6"><label>Descripci\u00f3n (ayuda / tooltip)</label><input class="in" value="' + h(fl.desc || '') + '" ' + at('desc') + '></div>' +
      '</div></div>';
    return html;
  }
  function ownerList(owner) {
    // owner: "g:<gid>:<secId>" | "b:<bid>" | "grid"
    var p = owner.split(':');
    if (p[0] === 'grid') { return M.GRID_FIELDS; }
    if (p[0] === 'b') { var b = M.bloque(p[1]); return b.tipo === 'tabla' ? b.columnas : b.campos; }
    var g = M.grupo(p[1]), s = g.secciones.filter(function (x) { return x.id === p[2]; })[0];
    if (s.tipo === 'ref') { var bb = M.bloque(s.ref); return bb.tipo === 'tabla' ? bb.columnas : bb.campos; }
    return s.tipo === 'tabla' ? s.columnas : s.campos;
  }
  function edGrupo() {
    var g = M.grupo(C.gid); if (!g) { return ''; }
    var html = '<div style="display:grid;grid-template-columns:1fr 260px;gap:16px;align-items:start;margin-bottom:14px">' +
      '<div><div class="fgrid"><div class="fld w6"><label>Nombre del tipo</label><input class="in" value="' + h(g.nombre) + '" data-on="input:cfgGName"></div>' +
      '<div class="fld w3"><label>Frecuencia sugerida de preventivo</label><div class="unit"><input class="in" type="number" value="' + g.freq + '" data-on="input:cfgGFreq"><span>d\u00edas</span></div></div>' +
      '<div class="fld w3"><label>Color</label><div class="tones">' + Object.keys(window.MI.TONES).map(function (t) { return '<button class="' + (g.tone === t ? 'on' : '') + '" style="background:var(--t-' + t + ')" data-act="cfgTone" data-t="' + t + '"></button>'; }).join('') + '</div></div>' +
      '<div class="fld w6"><label>Marcas y modelos sugeridos</label><div class="chipsel">' + Object.keys(g.marcas).map(function (m) { return '<button class="on" title="' + h(g.marcas[m].join(', ')) + '">' + h(m) + ' \u00b7 ' + g.marcas[m].length + '</button>'; }).join('') + '<button data-act="cfgMarca">+ Marca</button></div></div></div></div>' +
      '<div style="border:1px solid var(--line);border-radius:16px;background:var(--surface-2);height:170px;display:grid;place-items:center">' + M.ill(g.ill, { tone: g.tone, state: 'run' }).replace('<svg ', '<svg style="width:220px;height:160px" ') + '</div></div>';
    html += '<div class="fld w6" style="margin-bottom:14px"><label>Icono animado (representa el equipo en la grilla y en la hoja de vida)</label><div class="icon-pick">' + window.MI.ILL_KEYS.map(function (k) { return '<button class="' + (g.ill === k ? 'on' : '') + '" data-act="cfgIll" data-k="' + k + '" title="' + k + '">' + M.ill(k, { tone: g.tone, mini: true }) + '</button>'; }).join('') + '</div></div>';
    html += '<div style="display:flex;align-items:center;gap:8px;margin:18px 0 10px"><b style="font-size:13.5px">Estructura de la ficha t\u00e9cnica</b><span class="muted" style="font-size:12px">' + g.secciones.length + ' secciones</span></div>';
    g.secciones.forEach(function (s, si) {
      var owner = 'g:' + g.id + ':' + s.id, b = s.tipo === 'ref' ? M.bloque(s.ref) : null;
      var isT = s.tipo === 'tabla' || (b && b.tipo === 'tabla');
      var list = ownerList(owner);
      var uses = b ? M.GRUPOS.filter(function (gg) { return gg.secciones.some(function (x) { return x.ref === b.id; }); }).map(function (gg) { return gg.nombre; }) : [];
      html += '<div class="cfg-sec ' + (b ? 'linked' : '') + '"><div class="cfg-sec-h"><span class="ic">' + I(b ? b.icon : isT ? 'table' : 'form') + '</span>' +
        (b ? '<b style="font-size:13px;flex:1">' + h(b.nombre) + ' <span style="font-size:10.5px;font-weight:700;padding:2px 7px;border-radius:6px;background:var(--t-blue-bg);color:var(--t-blue)">' + I('link', 10) + ' Bloque vinculado</span></b>' : '<input value="' + h(s.nombre) + '" data-on="input:cfgSName" data-s="' + s.id + '">') +
        '<span class="pill ' + (isT ? 't-violet' : 't-blue') + '">' + (isT ? 'Tabla \u00b7 ' + list.length + ' columnas' : list.length + ' campos') + '</span>' +
        '<button class="mini-btn" data-act="cfgSMv" data-i="' + si + '" data-d="-1" ' + (si === 0 ? 'disabled' : '') + '>\u25b2</button><button class="mini-btn" data-act="cfgSMv" data-i="' + si + '" data-d="1" ' + (si === g.secciones.length - 1 ? 'disabled' : '') + '>\u25bc</button>' +
        (b ? '<button class="mini-btn" title="Desvincular: convertir en copia propia editable solo aqu\u00ed" data-act="cfgUnlink" data-s="' + s.id + '">' + I('copy') + '</button>' : '') +
        '<button class="mini-btn" title="Quitar de la estructura" data-act="cfgSDel" data-s="' + s.id + '">' + I('trash') + '</button></div>' +
        (b ? '<div style="padding:8px 12px 0"><div class="note blue" style="padding:6px 10px">' + I('link') + '<span>Usado en: ' + uses.map(h).join(', ') + '. Editar aqu\u00ed cambia el bloque para todos.</span></div></div>' : '') +
        '<div class="cfg-flds">' + list.map(function (fl, i) { return fieldRow(fl, owner, i, list.length); }).join('') +
        '<button class="add-inline" style="margin-top:4px;align-self:flex-start" data-act="cfgAddF" data-o="' + owner + '">' + I('plus') + (isT ? 'Columna' : 'Campo') + '</button></div></div>';
    });
    html += '<div style="display:flex;gap:8px;flex-wrap:wrap;margin-top:6px"><button class="add-inline" data-act="cfgAddS" data-k="campos">' + I('form') + 'Secci\u00f3n de campos</button><button class="add-inline" data-act="cfgAddS" data-k="tabla">' + I('table') + 'Tabla din\u00e1mica</button><button class="add-inline" data-act="cfgAddS" data-k="ref">' + I('link') + 'Asociar bloque de la biblioteca</button></div>';
    return html;
  }

  /* ---------------- Biblioteca ---------------- */
  function listBloques() {
    return '<div class="cfg-list"><div class="dd-title">Bloques reutilizables</div>' + M.BLOQUES.map(function (b) {
      var n = M.GRUPOS.filter(function (g) { return g.secciones.some(function (s) { return s.ref === b.id; }); }).length;
      return '<div class="cfg-li ' + (C.bid === b.id ? 'on' : '') + '" data-act="cfgB" data-id="' + b.id + '"><span class="ill">' + I(b.icon, 18) + '</span><div><div class="t">' + h(b.nombre) + '</div><div class="s">' + (b.tipo === 'tabla' ? 'Tabla' : 'Campos') + ' \u00b7 en ' + n + ' tipo' + (n === 1 ? '' : 's') + '</div></div></div>';
    }).join('') + '<button class="dd-add" data-act="cfgNewB" data-k="campos">' + I('plus', 12) + ' Bloque de campos</button><button class="dd-add" data-act="cfgNewB" data-k="tabla">' + I('plus', 12) + ' Bloque de tabla</button></div>';
  }
  function edBloque() {
    var b = M.bloque(C.bid); if (!b) { return ''; }
    var owner = 'b:' + b.id, list = ownerList(owner);
    var uses = M.GRUPOS.filter(function (g) { return g.secciones.some(function (s) { return s.ref === b.id; }); });
    return '<div class="fgrid" style="margin-bottom:12px"><div class="fld w3"><label>Nombre del bloque</label><input class="in" value="' + h(b.nombre) + '" data-on="input:cfgBName"></div><div class="fld w3"><label>Descripci\u00f3n</label><input class="in" value="' + h(b.desc) + '" data-on="input:cfgBDesc"></div></div>' +
      '<div class="note blue" style="margin-bottom:12px">' + I('link') + '<span>' + (uses.length ? 'Vinculado en <b>' + uses.map(function (g) { return h(g.nombre); }).join(', ') + '</b>. Cualquier cambio aqu\u00ed se refleja en esas estructuras y en sus hojas de vida.' : 'A\u00fan no est\u00e1 asociado a ning\u00fan tipo de equipo.') + '</span></div>' +
      '<div class="cfg-sec"><div class="cfg-sec-h"><span class="ic">' + I(b.icon) + '</span><b style="flex:1;font-size:13px">' + (b.tipo === 'tabla' ? 'Columnas de la tabla' : 'Campos del bloque') + '</b><span class="pill ' + (b.tipo === 'tabla' ? 't-violet' : 't-blue') + '">' + list.length + '</span></div>' +
      '<div class="cfg-flds">' + list.map(function (fl, i) { return fieldRow(fl, owner, i, list.length); }).join('') + '<button class="add-inline" style="margin-top:4px;align-self:flex-start" data-act="cfgAddF" data-o="' + owner + '">' + I('plus') + (b.tipo === 'tabla' ? 'Columna' : 'Campo') + '</button></div></div>';
  }

  /* ---------------- Campos de la grilla ---------------- */
  function edGrilla() {
    var list = M.GRID_FIELDS;
    return '<div class="cfg-sec"><div class="cfg-sec-h"><span class="ic">' + I('columns') + '</span><b style="flex:1;font-size:13px">Campos a medida de la grilla</b><span class="pill t-violet">' + list.length + '</span></div>' +
      '<div class="cfg-flds">' + list.map(function (fl, i) { return fieldRow(fl, 'grid', i, list.length); }).join('') + '<button class="add-inline" style="margin-top:4px;align-self:flex-start" data-act="cfgAddF" data-o="grid">' + I('plus') + 'Campo</button></div></div>' +
      '<div class="note" style="margin-top:10px">' + I('eye') + '<span>Cada campo nuevo aparece como columna (etiqueta <span class="tag-dyn">A MEDIDA</span>) y queda disponible en Ordenar, Agrupar, Filtros, filtros r\u00e1pidos y exportaci\u00f3n a Excel.</span></div>';
  }

  /* ---------------- Programacion ---------------- */
  function edProg() {
    var tipos = [['Preventivo', 'f1', 'coordinador'], ['Correctivo', 'f2', 'coordinador'], ['Inspecci\u00f3n', 'f3', 'fijo'], ['Calibraci\u00f3n', 'f4', 'coordinador']];
    return '<div class="sec" style="margin-bottom:14px"><div class="sec-h"><h5>Flujo y tablero por tipo de mantenimiento</h5></div><table class="dt"><thead><tr><th>Tipo</th><th>Flujo de proceso</th><th>Tablero destino</th><th>Asignaci\u00f3n</th><th>Anticipaci\u00f3n</th></tr></thead><tbody>' +
      tipos.map(function (t) {
        var fl = M.FLUJOS.filter(function (x) { return x.id === t[1]; })[0];
        return '<tr><td class="ro"><b>' + t[0] + '</b></td><td><select class="in">' + M.FLUJOS.map(function (f) { return '<option' + (f.id === t[1] ? ' selected' : '') + '>' + h(f.nombre) + '</option>'; }).join('') + '</select></td>' +
          '<td><select class="in">' + M.TABLEROS.map(function (b) { return '<option' + (b === fl.tablero ? ' selected' : '') + '>' + h(b) + '</option>'; }).join('') + '</select></td>' +
          '<td><select class="in"><option' + (t[2] === 'coordinador' ? ' selected' : '') + '>El coordinador asigna</option><option' + (t[2] === 'fijo' ? ' selected' : '') + '>Responsable del equipo</option><option>Rotativo entre t\u00e9cnicos</option></select></td>' +
          '<td><div class="unit"><input class="in" type="number" value="' + (t[0] === 'Correctivo' ? 0 : 3) + '"><span>d</span></div></td></tr>';
      }).join('') + '</tbody></table></div>' +
      '<div class="sec" style="margin-bottom:14px"><div class="sec-h"><h5>Coordinaci\u00f3n</h5></div><div class="fgrid">' +
        '<div class="fld w3"><label>Coordinador de mantenimiento</label><select class="in">' + M.USERS.map(function (u) { return '<option' + (u.id === 'u4' ? ' selected' : '') + '>' + h(u.nombre) + '</option>'; }).join('') + '</select></div>' +
        '<div class="fld w3"><label>Concepto de actividad (000270)</label><select class="in"><option>MANTENIMIENTO DE EQUIPOS</option><option>SOPORTE EN SITIO</option></select></div>' +
        '<div class="fld w6"><label>Al cerrar la actividad</label><div class="chipsel"><button class="on">Registrar en el historial del equipo</button><button class="on">Actualizar \u00faltimo mantenimiento</button><button class="on">Recalcular pr\u00f3xima fecha</button><button>Pedir firma del cliente</button></div></div>' +
      '</div></div>' + M.pipeHtml('f1', null, 'coordinador');
  }

  /* ---------------- Acciones ---------------- */
  ACT.cfgSec = function (el) { C.sec = el.getAttribute('data-s'); C.sel = null; render(); };
  ACT.cfgG = function (el) { C.gid = el.getAttribute('data-id'); C.sel = null; render(); };
  ACT.cfgB = function (el) { C.bid = el.getAttribute('data-id'); C.sel = null; render(); };
  ACT.cfgSel = function (el, ev) {
    if (ev.target.closest('.mini-btn')) { return; }
    var o = el.getAttribute('data-o'), i = +el.getAttribute('data-i');
    C.sel = C.sel && C.sel.owner === o && C.sel.idx === i ? null : { owner: o, idx: i }; renderEd();
  };
  ACT.cfgMv = function (el) { var l = ownerList(el.getAttribute('data-o')), i = +el.getAttribute('data-i'), d = +el.getAttribute('data-d'), t = l[i]; l[i] = l[i + d]; l[i + d] = t; C.sel = null; renderEd(); };
  ACT.cfgDel = function (el) { var l = ownerList(el.getAttribute('data-o')); var f = l.splice(+el.getAttribute('data-i'), 1)[0]; C.sel = null; renderEd(); if (el.getAttribute('data-o') === 'grid') { M.S.order = null; } M.toast('Campo \u201c' + h(f.label) + '\u201d quitado (los valores quedan en el historial de cambios)'); };
  ACT.cfgType = function (el) {
    var fl = ownerList(el.getAttribute('data-o'))[+el.getAttribute('data-i')];
    fl.type = el.getAttribute('data-k');
    if ((fl.type === 'select' || fl.type === 'multi') && !fl.options) { fl.options = ['Opci\u00f3n 1', 'Opci\u00f3n 2']; }
    if (fl.type === 'calc' && !fl.formula) { fl.formula = '0'; }
    renderEd();
  };
  ON.cfgF = function (el) {
    var fl = ownerList(el.getAttribute('data-o'))[+el.getAttribute('data-i')], p = el.getAttribute('data-p');
    if (el.type === 'checkbox') { fl[p] = el.checked; }
    else if (p === 'options') { fl.options = el.value.split('\n').map(function (x) { return x.trim(); }).filter(Boolean); }
    else if (p === 'w') { fl.w = el.value ? 3 : undefined; }
    else { fl[p] = el.value; }
    if (p === 'label') { var r = el.closest('.fld-panel').previousElementSibling; if (r) { var s = r.querySelector('span[style]'); if (s) { s.textContent = el.value; } } }
    if (el.type === 'checkbox' || p === 'w') { renderEd(); }
  };
  ACT.cfgAddF = function (el) {
    var o = el.getAttribute('data-o'), l = ownerList(o);
    var fl = { key: 'campo_' + Math.random().toString(36).slice(2, 6), label: 'Campo nuevo', type: 'text' };
    l.push(fl); C.sel = { owner: o, idx: l.length - 1 }; renderEd();
    if (o === 'grid') { M.S.order = null; }
    setTimeout(function () { var i = M.$('.fld-panel input.in'); if (i) { i.focus(); i.select(); } }, 30);
  };
  ON.cfgGName = function (el) { M.grupo(C.gid).nombre = el.value; var li = M.$('.cfg-li.on .t'); if (li) { li.textContent = el.value; } };
  ON.cfgGFreq = function (el) { M.grupo(C.gid).freq = Number(el.value) || 30; };
  ACT.cfgTone = function (el) { M.grupo(C.gid).tone = el.getAttribute('data-t'); render(); };
  ACT.cfgIll = function (el) { M.grupo(C.gid).ill = el.getAttribute('data-k'); render(); };
  ACT.cfgMarca = function () { M.promptModal('Nueva marca', 'Marca', '', function (n) { M.grupo(C.gid).marcas[n] = []; renderEd(); }); };
  ON.cfgSName = function (el) { var g = M.grupo(C.gid); g.secciones.filter(function (s) { return s.id === el.getAttribute('data-s'); })[0].nombre = el.value; };
  ACT.cfgSMv = function (el) { var s = M.grupo(C.gid).secciones, i = +el.getAttribute('data-i'), d = +el.getAttribute('data-d'), t = s[i]; s[i] = s[i + d]; s[i + d] = t; renderEd(); };
  ACT.cfgSDel = function (el) { var g = M.grupo(C.gid); g.secciones = g.secciones.filter(function (s) { return s.id !== el.getAttribute('data-s'); }); C.sel = null; render(); M.toast('Secci\u00f3n quitada de ' + h(g.nombre)); };
  ACT.cfgUnlink = function (el) {
    var g = M.grupo(C.gid), s = g.secciones.filter(function (x) { return x.id === el.getAttribute('data-s'); })[0], b = M.bloque(s.ref);
    var copy = JSON.parse(JSON.stringify(b.tipo === 'tabla' ? b.columnas : b.campos));
    s.tipo = b.tipo === 'tabla' ? 'tabla' : 'campos'; s.nombre = b.nombre + ' (propia)'; delete s.ref;
    if (s.tipo === 'tabla') { s.columnas = copy; } else { s.campos = copy; }
    renderEd(); M.toast('Desvinculado: ahora es una copia propia de ' + h(g.nombre));
  };
  ACT.cfgAddS = function (el) {
    var k = el.getAttribute('data-k'), g = M.grupo(C.gid);
    if (k === 'ref') { M.pickBlock(g, function () { render(); }); return; }
    var s = k === 'tabla' ? { id: M.uid('tab'), tipo: 'tabla', nombre: 'Nueva tabla', columnas: [{ key: 'fecha', label: 'Fecha', type: 'date' }, { key: 'detalle', label: 'Detalle', type: 'text' }] }
      : { id: M.uid('sec'), tipo: 'campos', nombre: 'Nueva secci\u00f3n', campos: [{ key: 'campo_' + Math.random().toString(36).slice(2, 6), label: 'Campo nuevo', type: 'text' }] };
    g.secciones.push(s);
    if (k === 'tabla') { M.EQUIPOS.filter(function (x) { return x.grupoId === g.id; }).forEach(function (x) { x.tablas[s.id] = []; }); }
    render(); var ed = M.$('#cfg-ed'); ed.scrollTop = ed.scrollHeight;
  };
  ACT.cfgNewG = function () {
    M.promptModal('Nuevo tipo de equipo', 'Nombre', 'Calderas', function (n) {
      var g = { id: M.uid('g'), nombre: n, ill: 'planta', tone: 'rose', freq: 30, marcas: {}, nombres: [n], secciones: [{ id: M.uid('sec'), tipo: 'campos', nombre: 'Datos de ' + n.toLowerCase(), campos: [{ key: 'capacidad', label: 'Capacidad', type: 'number' }] }, { id: M.uid('ref'), tipo: 'ref', ref: 'tbl-check' }] };
      M.GRUPOS.push(g); C.gid = g.id; render(); M.toast('Tipo \u201c' + h(n) + '\u201d creado con una secci\u00f3n y el checklist de la biblioteca');
    });
  };
  ON.cfgBName = function (el) { M.bloque(C.bid).nombre = el.value; var li = M.$('.cfg-li.on .t'); if (li) { li.textContent = el.value; } };
  ON.cfgBDesc = function (el) { M.bloque(C.bid).desc = el.value; };
  ACT.cfgNewB = function (el) {
    var k = el.getAttribute('data-k');
    M.promptModal(k === 'tabla' ? 'Nuevo bloque de tabla' : 'Nuevo bloque de campos', 'Nombre', k === 'tabla' ? 'Consumo de repuestos' : 'Datos de seguridad', function (n) {
      var b = k === 'tabla' ? { id: M.uid('tbl'), nombre: n, tipo: 'tabla', icon: 'table', desc: 'Tabla reutilizable', columnas: [{ key: 'fecha', label: 'Fecha', type: 'date' }, { key: 'detalle', label: 'Detalle', type: 'text' }] }
        : { id: M.uid('blk'), nombre: n, tipo: 'campos', icon: 'form', desc: 'Campos reutilizables', campos: [{ key: 'campo_' + Math.random().toString(36).slice(2, 6), label: 'Campo nuevo', type: 'text' }] };
      M.BLOQUES.push(b); C.bid = b.id; render();
    });
  };
})();
