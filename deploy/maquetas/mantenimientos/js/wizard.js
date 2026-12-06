/* =====================================================================
   MAQUETA Mantenimientos - asistente "Nuevo equipo":
   1 Cliente (de quien es el equipo) -> 2 Tipo de equipo (estructura)
   -> 3 Ficha tecnica (campos + tablas dinamicas de la estructura)
   -> 4 Programacion inicial y confirmacion.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;
  var W = null;

  var STEPS = [['Cliente', 'De qui\u00e9n es el equipo'], ['Tipo de equipo', 'Estructura de la ficha'], ['Ficha t\u00e9cnica', 'Caracter\u00edsticas'], ['Programaci\u00f3n', 'Mantenimiento y confirmar']];

  M.openWizard = function (clienteId) {
    W = { step: clienteId ? 1 : 0, clienteId: clienteId || null, grupoId: null, q: '', base: { estado: 'Operativo', criticidad: 2, responsable: '', horometro: 0, instalado: M.iso(M.TODAY) }, valores: {}, tablas: {}, dyn: { contrato: 'Mensual' },
      prog: { on: true, cada: 1, unidad: 'meses', flujo: 'f1', modo: 'coordinador', userId: 'u1', anticipa: 3, inicio: M.iso(M.addDays(M.TODAY, 30)) } };
    W.bg = M.modal('<div class="modal-head"><div class="module-icon">' + I('plus') + '</div><div><h3>Nuevo equipo</h3><p>Registra un equipo propio o de un cliente y crea su hoja de vida.</p></div><button class="modal-x" data-act="closeModal">\u00d7</button></div>' +
      '<div class="wz"><aside class="wz-aside" id="wz-aside"></aside><div class="wz-main" id="wz-main"></div></div>' +
      '<div class="modal-foot" id="wz-foot"></div>', '', function () { W = null; });
    render();
  };

  function render() {
    if (!W) { return; }
    var cl = M.cliente(W.clienteId), g = M.grupo(W.grupoId);
    var asideSummary = [cl ? cl.nombre : '', g ? g.nombre : '', W.base.nombre || '', W.prog.on ? 'Preventivo cada ' + W.prog.cada + ' ' + W.prog.unidad : 'Sin programaci\u00f3n'];
    M.$('#wz-aside').innerHTML = STEPS.map(function (s, i) {
      var st = i === W.step ? 'on' : i < W.step ? 'done' : '';
      return '<div class="wz-step ' + st + '" ' + (i < W.step ? 'data-act="wzGo" data-s="' + i + '"' : '') + '><span class="n">' + (i < W.step ? I('check', 13) : i + 1) + '</span><div>' + s[0] + '<small>' + h(i < W.step && asideSummary[i] ? asideSummary[i] : s[1]) + '</small></div></div>';
    }).join('') +
      '<div class="wz-preview">' + (g ? M.ill(g.ill, { tone: g.tone, state: 'run' }) : '<div style="height:130px;display:grid;place-items:center;color:var(--ink-3)">' + I('box', 34) + '</div>') +
      '<div class="t">' + h(W.base.nombre || (g ? g.nombre : 'Equipo sin tipo')) + '</div><div class="s">' + h(cl ? cl.nombre : 'Sin cliente') + '</div></div>';
    var main = M.$('#wz-main');
    main.innerHTML = W.step === 0 ? stepCliente() : W.step === 1 ? stepGrupo() : W.step === 2 ? stepFicha() : stepProg();
    main.scrollTop = 0;
    M.$('#wz-foot').innerHTML = '<span class="muted" style="font-size:12px">Paso ' + (W.step + 1) + ' de 4</span><span class="sp"></span>' +
      (W.step > 0 ? '<button class="btn" data-act="wzGo" data-s="' + (W.step - 1) + '">' + I('chevl') + 'Atr\u00e1s</button>' : '<button class="btn" data-act="closeModal">Cancelar</button>') +
      (W.step < 3 ? '<button class="btn btn-primary" data-act="wzNext">Continuar ' + I('chevr') + '</button>' : '<button class="btn btn-primary" data-act="wzCreate">' + I('check') + 'Crear equipo</button>');
  }

  function stepCliente() {
    var q = W.q.toLowerCase();
    var list = M.CLIENTES.filter(function (c) { return !q || (c.nombre + ' ' + c.nit + ' ' + c.ciudad).toLowerCase().indexOf(q) >= 0; });
    return '<h4>\u00bfDe qui\u00e9n es el equipo?</h4><p class="hint">Elige el cliente del Directorio o marca que es un equipo propio de la empresa.</p>' +
      '<label class="cd-search" style="width:100%;height:40px">' + I('search') + '<input id="wz-q" placeholder="Buscar cliente por nombre, NIT o ciudad\u2026" value="' + h(W.q) + '" data-on="input:wzQ"></label>' +
      '<div class="cli-list" id="wz-cli">' + cliCards(list) + '</div>' +
      '<div style="margin-top:12px"><button class="add-inline" data-act="wzNewCli">' + I('plus') + 'Crear cliente en el Directorio</button></div>';
  }
  function cliCards(list) {
    return list.map(function (c) {
      var n = M.EQUIPOS.filter(function (e) { return e.clienteId === c.id; }).length;
      return '<div class="cli ' + (W.clienteId === c.id ? 'on' : '') + '" data-act="wzCli" data-id="' + c.id + '"><span class="lg" style="background:' + c.color + '">' + M.initials(c.nombre) + '</span><div style="min-width:0"><div class="t">' + h(c.nombre) + (c.propio ? '<span class="own">PROPIO</span>' : '') + '</div><div class="s">NIT ' + h(c.nit) + ' \u00b7 ' + h(c.ciudad) + '</div><div class="s">' + n + ' equipo' + (n === 1 ? '' : 's') + ' registrados</div></div></div>';
    }).join('') || '<div class="muted">Sin coincidencias.</div>';
  }
  function stepGrupo() {
    return '<h4>Tipo de equipo</h4><p class="hint">Cada tipo trae su <b>estructura</b>: secciones de campos, tablas din\u00e1micas y bloques compartidos. Puedes crear tipos nuevos en Configuraci\u00f3n.</p>' +
      '<div class="grp-tiles">' + M.GRUPOS.map(function (g) {
        var ss = M.secciones(g), nf = ss.filter(function (s) { return s.tipo === 'campos'; }).reduce(function (a, s) { return a + s.campos.length; }, 0), nt = ss.filter(function (s) { return s.tipo === 'tabla'; }).length;
        return '<div class="gtile ' + (W.grupoId === g.id ? 'on' : '') + '" data-act="wzGrp" data-id="' + g.id + '"><div class="ill">' + M.ill(g.ill, { tone: g.tone, mini: true }) + '</div><div class="t">' + h(g.nombre) + '</div><div class="s">' + nf + ' campos \u00b7 ' + nt + ' tabla' + (nt === 1 ? '' : 's') + '</div></div>';
      }).join('') + '<div class="gtile" data-act="openConfig" data-sec="estructuras" style="border-style:dashed;display:flex;flex-direction:column;justify-content:center;color:var(--ink-3)"><div style="display:grid;place-items:center;height:104px">' + I('plus', 28) + '</div><div class="t">Nuevo tipo</div><div class="s">Dise\u00f1ar estructura</div></div></div>';
  }
  function fld(label, inner, cls, req) { return '<div class="fld ' + (cls || '') + '"><label>' + label + (req ? ' <span class="req">*</span>' : '') + '</label>' + inner + '</div>'; }
  function stepFicha() {
    var g = M.grupo(W.grupoId), cl = M.cliente(W.clienteId), b = W.base;
    var marcas = Object.keys(g.marcas);
    var html = '<h4>Ficha t\u00e9cnica \u00b7 ' + h(g.nombre) + '</h4><p class="hint">Los campos salen de la estructura del tipo de equipo. Todo es editable despu\u00e9s desde la hoja de vida.</p>';
    html += '<div class="form-sec"><div class="form-sec-h">' + I('clipboard', 15) + '<h5>Datos generales</h5></div><div class="fgrid">' +
      fld('Nombre del equipo', '<input class="in" id="wz-nombre" value="' + h(b.nombre || '') + '" placeholder="Ej: ' + h(g.nombres[0]) + ' 1" data-on="input:wzBase" data-k="nombre">', 'w3', true) +
      fld('Sede / ubicaci\u00f3n', '<select class="in" data-on="change:wzBase" data-k="sede">' + cl.sedes.map(function (s) { return '<option' + (s === b.sede ? ' selected' : '') + '>' + h(s) + '</option>'; }).join('') + '</select>', 'w3') +
      fld('Marca', '<input class="in" list="wz-marcas" value="' + h(b.marca || '') + '" placeholder="Elegir o escribir" data-on="input:wzBase" data-k="marca"><datalist id="wz-marcas">' + marcas.map(function (m) { return '<option value="' + h(m) + '">'; }).join('') + '</datalist>') +
      fld('Modelo', '<input class="in" list="wz-modelos" value="' + h(b.modelo || '') + '" data-on="input:wzBase" data-k="modelo"><datalist id="wz-modelos">' + (g.marcas[b.marca] || []).map(function (m) { return '<option value="' + h(m) + '">'; }).join('') + '</datalist>') +
      fld('Serial', '<input class="in" value="' + h(b.serial || '') + '" data-on="input:wzBase" data-k="serial">') +
      fld('Estado', '<select class="in" data-on="change:wzBase" data-k="estado">' + Object.keys(M.ESTADOS).map(function (s) { return '<option' + (s === b.estado ? ' selected' : '') + '>' + s + '</option>'; }).join('') + '</select>') +
      fld('Instalado el', '<input class="in" type="date" value="' + h(b.instalado) + '" data-on="change:wzBase" data-k="instalado">') +
      fld('Hor\u00f3metro inicial', '<div class="unit"><input class="in" type="number" value="' + h(b.horometro) + '" data-on="input:wzBase" data-k="horometro"><span>h</span></div>') +
      fld('Criticidad', '<div class="chipsel">' + [[3, 'Alta'], [2, 'Media'], [1, 'Baja']].map(function (c) { return '<button class="' + (b.criticidad === c[0] ? 'on' : '') + '" data-act="wzCrit" data-v="' + c[0] + '">' + c[1] + '</button>'; }).join('') + '</div>', 'w3') +
      fld('Responsable del equipo', '<select class="in" data-on="change:wzBase" data-k="responsable"><option value="">El coordinador asigna</option>' + M.USERS.map(function (u) { return '<option value="' + u.id + '"' + (u.id === b.responsable ? ' selected' : '') + '>' + h(u.nombre) + ' \u00b7 ' + h(u.rol) + '</option>'; }).join('') + '</select>', 'w3') +
      '</div></div>';
    M.secciones(g).forEach(function (s) {
      var lnk = s.linked ? '<span class="lnk">' + I('link') + 'Bloque compartido</span>' : '';
      if (s.tipo === 'campos') {
        html += '<div class="form-sec"><div class="form-sec-h">' + I(s.icon || 'form', 15) + '<h5>' + h(s.nombre) + '</h5>' + lnk + '</div><div class="fgrid">' + s.campos.map(function (fl) {
          return fld(h(fl.label) + (fl.type === 'lookup' ? ' <span class="tag-dyn">' + I('db', 9) + '</span>' : ''), M.fieldInput(fl, W.valores[fl.key], 'data-on="change:wzVal" data-k="' + fl.key + '"'), fl.w === 3 || fl.type === 'multi' || fl.type === 'url' ? 'w3' : '');
        }).join('') + '</div></div>';
      } else {
        var rows = W.tablas[s.id] || (W.tablas[s.id] = [{}]);
        html += '<div class="form-sec"><div class="form-sec-h">' + I(s.icon || 'table', 15) + '<h5>' + h(s.nombre) + '</h5>' + lnk + '<span class="cd-spacer"></span><span class="muted" style="font-size:11.5px">Tabla din\u00e1mica \u00b7 opcional</span></div>' +
          '<div style="overflow:auto"><table class="dt"><thead><tr>' + s.columnas.map(function (c) { return '<th>' + h(c.label) + '</th>'; }).join('') + '<th style="width:30px"></th></tr></thead><tbody>' +
          rows.map(function (r, ri) { return '<tr>' + s.columnas.map(function (c) { return '<td>' + M.fieldInput(c, r[c.key], 'data-on="change:wzCell" data-s="' + s.id + '" data-r="' + ri + '" data-c="' + c.key + '"') + '</td>'; }).join('') + '<td><button class="rm" data-act="wzRowDel" data-s="' + s.id + '" data-r="' + ri + '">\u00d7</button></td></tr>'; }).join('') +
          '</tbody></table></div><button class="add-inline dt-add" data-act="wzRowAdd" data-s="' + s.id + '">' + I('plus') + 'Agregar fila</button></div>';
      }
    });
    html += '<div class="form-sec"><div class="form-sec-h">' + I('columns', 15) + '<h5>Campos de la grilla</h5><span class="lnk" style="background:var(--t-violet-bg);color:var(--t-violet)">A medida \u00b7 todos los tipos</span></div><div class="fgrid">' + M.GRID_FIELDS.map(function (fl) {
      return fld(h(fl.label), M.fieldInput(fl, W.dyn[fl.key], 'data-on="change:wzDyn" data-k="' + fl.key + '"'));
    }).join('') + '</div></div>';
    html += '<button class="add-inline" data-act="wzAddField">' + I('plus') + 'Crear un campo nuevo para ' + h(g.nombre) + '</button>';
    return html;
  }
  function stepProg() {
    var g = M.grupo(W.grupoId), p = W.prog, cl = M.cliente(W.clienteId);
    var html = '<h4>Programaci\u00f3n inicial</h4><p class="hint">Opcional: deja programado el mantenimiento preventivo. Cuando llegue la fecha, el flujo crea la actividad y la deja en el tablero.</p>';
    html += '<div class="form-sec"><div class="form-sec-h"><label class="switch"><input type="checkbox" ' + (p.on ? 'checked' : '') + ' data-on="change:wzProgOn"><span></span></label><h5>Programar mantenimiento preventivo</h5><span class="cd-spacer"></span><span class="muted" style="font-size:11.5px">Sugerido para ' + h(g.nombre) + ': cada ' + g.freq + ' d\u00edas</span></div>';
    if (p.on) {
      html += '<div class="fgrid">' +
        fld('Repetir cada', '<div style="display:flex;gap:6px"><input class="in" type="number" min="1" style="width:80px" value="' + p.cada + '" data-on="input:wzProg" data-k="cada"><select class="in" style="flex:1" data-on="change:wzProg" data-k="unidad">' + ['d\u00edas', 'semanas', 'meses', 'horas'].map(function (u) { return '<option' + (u === p.unidad ? ' selected' : '') + '>' + u + '</option>'; }).join('') + '</select></div>') +
        fld('Primera fecha', '<input class="in" type="date" value="' + p.inicio + '" data-on="change:wzProg" data-k="inicio">') +
        fld('Crear la actividad', '<div class="unit"><input class="in" type="number" value="' + p.anticipa + '" data-on="input:wzProg" data-k="anticipa"><span>d\u00edas antes</span></div>') +
        fld('Flujo de proceso', '<select class="in" data-on="change:wzProg" data-k="flujo">' + M.FLUJOS.map(function (f) { return '<option value="' + f.id + '"' + (f.id === p.flujo ? ' selected' : '') + '>' + h(f.nombre) + '</option>'; }).join('') + '</select>', 'w3') +
        fld('Responsable', '<select class="in" data-on="change:wzProg" data-k="modo"><option value="coordinador"' + (p.modo === 'coordinador' ? ' selected' : '') + '>El coordinador asigna en el tablero</option><option value="fijo"' + (p.modo === 'fijo' ? ' selected' : '') + '>Responsable fijo</option></select>', 'w3') +
        (p.modo === 'fijo' ? fld('T\u00e9cnico', '<select class="in" data-on="change:wzProg" data-k="userId">' + M.USERS.map(function (u) { return '<option value="' + u.id + '"' + (u.id === p.userId ? ' selected' : '') + '>' + h(u.nombre) + '</option>'; }).join('') + '</select>', 'w3') : '') +
        '</div><div style="margin-top:12px">' + M.pipeHtml(p.flujo, null, p.modo, p.userId) + '</div>';
    }
    html += '</div>';
    var nf = Object.keys(W.valores).filter(function (k) { var v = W.valores[k]; return v !== '' && v != null; }).length;
    var nr = Object.keys(W.tablas).reduce(function (a, k) { return a + W.tablas[k].filter(function (r) { return Object.keys(r).some(function (x) { return r[x]; }); }).length; }, 0);
    html += '<div class="form-sec"><div class="form-sec-h">' + I('checkc', 15) + '<h5>Resumen</h5></div><div class="kv">' +
      '<div><div class="k">Cliente</div><div class="v">' + h(cl.nombre) + '</div></div><div><div class="k">Tipo</div><div class="v">' + h(g.nombre) + '</div></div>' +
      '<div><div class="k">Equipo</div><div class="v">' + h(W.base.nombre || '\u2014') + '</div></div><div><div class="k">Marca / modelo</div><div class="v">' + h((W.base.marca || '\u2014') + ' ' + (W.base.modelo || '')) + '</div></div>' +
      '<div><div class="k">Campos diligenciados</div><div class="v">' + nf + '</div></div><div><div class="k">Filas en tablas</div><div class="v">' + nr + '</div></div>' +
      '<div><div class="k">C\u00f3digo que se asignar\u00e1</div><div class="v"><span class="code">EQ-' + ('000' + M.nextN).slice(-4) + '</span></div></div><div><div class="k">Etiqueta QR</div><div class="v">Se genera al crear</div></div></div></div>';
    return html;
  }

  /* ---------------- Acciones ---------------- */
  ACT.newEquipo = function () { M.openWizard(); };
  ON.wzQ = function (el) { W.q = el.value; var q = W.q.toLowerCase(); M.$('#wz-cli').innerHTML = cliCards(M.CLIENTES.filter(function (c) { return !q || (c.nombre + ' ' + c.nit + ' ' + c.ciudad).toLowerCase().indexOf(q) >= 0; })); };
  ACT.wzCli = function (el) { W.clienteId = el.getAttribute('data-id'); var cl = M.cliente(W.clienteId); W.base.sede = cl.sedes[0]; if (cl.propio) { W.dyn.contrato = 'Sin contrato'; } render(); setTimeout(function () { if (W && W.step === 0) { W.step = 1; render(); } }, 260); };
  ACT.wzNewCli = function () {
    M.promptModal('Nuevo cliente', 'Raz\u00f3n social (se crea en el Directorio General)', '', function (n) {
      var c = { id: M.uid('c'), nombre: n, nit: 'Por completar', ciudad: 'Cali', color: M.pick(['#0EA5E9', '#DB2777', '#059669', '#9333EA']), sedes: ['Sede principal'] };
      M.CLIENTES.push(c); W.clienteId = c.id; W.base.sede = c.sedes[0]; render(); M.toast('Cliente creado en el Directorio');
    });
  };
  ACT.wzGrp = function (el) {
    var id = el.getAttribute('data-id');
    if (W.grupoId !== id) { W.grupoId = id; W.valores = {}; W.tablas = {}; var g = M.grupo(id); W.base.marca = Object.keys(g.marcas)[0]; W.prog.cada = g.freq === 90 ? 3 : g.freq / 30; W.prog.inicio = M.iso(M.addDays(M.TODAY, g.freq)); }
    render(); setTimeout(function () { if (W && W.step === 1) { W.step = 2; render(); } }, 320);
  };
  ACT.wzGo = function (el) { W.step = +el.getAttribute('data-s'); render(); };
  ACT.wzNext = function () {
    if (W.step === 0 && !W.clienteId) { M.toast('Elige el cliente del equipo'); return; }
    if (W.step === 1 && !W.grupoId) { M.toast('Elige el tipo de equipo'); return; }
    if (W.step === 2 && !(W.base.nombre || '').trim()) { var i = M.$('#wz-nombre'); i.focus(); i.style.borderColor = 'var(--danger)'; return; }
    W.step++; render();
  };
  ON.wzBase = function (el) { var k = el.getAttribute('data-k'); W.base[k] = el.value; if (k === 'nombre') { var t = M.$('.wz-preview .t'); if (t) { t.textContent = el.value || M.grupo(W.grupoId).nombre; } } if (k === 'marca' && el.type !== 'text') { render(); } };
  ACT.wzCrit = function (el) { W.base.criticidad = +el.getAttribute('data-v'); render(); };
  ON.wzVal = function (el) { var g = M.grupo(W.grupoId), k = el.getAttribute('data-k'); var fl = null; M.secciones(g).forEach(function (s) { (s.campos || []).forEach(function (x) { if (x.key === k) { fl = x; } }); }); W.valores[k] = fl && fl.type === 'bool' ? el.checked : fl && fl.type === 'number' ? Number(el.value) : fl && fl.type === 'multi' ? Array.prototype.filter.call(el.options, function (o) { return o.selected; }).map(function (o) { return o.value; }) : el.value; };
  ON.wzDyn = function (el) { W.dyn[el.getAttribute('data-k')] = el.type === 'number' ? Number(el.value) : el.value; };
  ON.wzCell = function (el) { W.tablas[el.getAttribute('data-s')][+el.getAttribute('data-r')][el.getAttribute('data-c')] = el.type === 'number' ? Number(el.value) : el.value; };
  ACT.wzRowAdd = function (el) { W.tablas[el.getAttribute('data-s')].push({}); render(); M.$('#wz-main').scrollTop = 9999; };
  ACT.wzRowDel = function (el) { W.tablas[el.getAttribute('data-s')].splice(+el.getAttribute('data-r'), 1); render(); };
  ACT.wzAddField = function () {
    var g = M.grupo(W.grupoId), own = g.secciones.filter(function (s) { return s.tipo === 'campos'; })[0];
    M.quickFieldModal('<div class="note">' + I('layers') + '<span>Se agrega a la secci\u00f3n <b>' + h(own.nombre) + '</b> de la estructura <b>' + h(g.nombre) + '</b>: lo ver\u00e1n todos los equipos de este tipo.</span></div>', function (fl) { own.campos.push(fl); render(); M.toast('Campo \u201c' + h(fl.label) + '\u201d creado'); });
  };
  ON.wzProgOn = function (el) { W.prog.on = el.checked; render(); };
  ON.wzProg = function (el) { var k = el.getAttribute('data-k'); W.prog[k] = (k === 'cada' || k === 'anticipa') ? Number(el.value) : el.value; if (el.tagName === 'SELECT') { render(); } };
  ACT.wzCreate = function () {
    var g = M.grupo(W.grupoId), n = M.nextN++;
    var e = { n: n, id: 'eq' + n, codigo: 'EQ-' + ('000' + n).slice(-4), grupoId: g.id, clienteId: W.clienteId, nombre: W.base.nombre.trim(), marca: W.base.marca || '', modelo: W.base.modelo || '', serial: W.base.serial || '',
      sede: W.base.sede, estado: W.base.estado, criticidad: W.base.criticidad, horometro: Number(W.base.horometro) || 0, responsableId: W.base.responsable || null, instalado: M.parseIso(W.base.instalado) || M.TODAY,
      valores: W.valores, tablas: {}, dyn: W.dyn, ultimo: null, proximo: null, planes: [],
      historial: [{ id: M.uid('h'), tipo: 'Instalaci\u00f3n', fecha: M.parseIso(W.base.instalado) || M.TODAY, titulo: 'Alta del equipo en ECOREX', desc: 'Hoja de vida creada con el asistente. Etiqueta QR generada.', tecnico: 'u4', tarea: null, horas: 0, costo: 0, estado: 'Cerrada' }] };
    Object.keys(W.tablas).forEach(function (k) { e.tablas[k] = W.tablas[k].filter(function (r) { return Object.keys(r).some(function (x) { return r[x] !== '' && r[x] != null; }); }); });
    if (W.prog.on) {
      var p = W.prog, fl = M.FLUJOS.filter(function (x) { return x.id === p.flujo; })[0];
      e.proximo = M.parseIso(p.inicio);
      e.planes.push({ id: M.uid('p'), nombre: 'Preventivo cada ' + p.cada + ' ' + p.unidad, tipo: 'Preventivo', cada: p.cada, unidad: p.unidad, proxima: e.proximo, anticipa: p.anticipa, flujo: p.flujo, tablero: fl.tablero, modo: p.modo, userId: p.modo === 'fijo' ? p.userId : null, activa: true });
    }
    M.EQUIPOS.push(e);
    M.closeModal(W.bg);
    M.S.kpi = null; M.render();
    M.toast('Equipo ' + e.codigo + ' creado' + (e.planes.length ? ' con su programaci\u00f3n' : ''), 'Abrir hoja de vida', function () { M.openFicha(e.id); });
    setTimeout(function () { var tr = M.$('tr[data-id="' + e.id + '"]'); if (tr) { tr.scrollIntoView({ block: 'center', behavior: 'smooth' }); tr.style.transition = 'background 1.2s'; tr.style.background = 'var(--t-green-bg)'; setTimeout(function () { tr.style.background = ''; }, 1600); } }, 80);
  };
})();
