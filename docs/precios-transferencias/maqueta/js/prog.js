/* =====================================================================
   MAQUETA Precios de Transferencia - PROGRAMADOR + WORKER (simulado),
   TABLERO PT (kanban con compuertas), CALENDARIO y PARAMETROS DEL ANO.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;

  /* ---------------- Disparo de programaciones ---------------- */
  M.disparoDe = function (p) { return M.addDays(M.parseIso(p.vence), -p.diasAntes); };
  M.disparar = function (p, silent) {
    if (p.tareaId) { return M.tarea(p.tareaId); }
    var e = M.enc(p.encId), n = M.TAREAS.length + 1;
    var t = { id: M.uid('tk'), codigo: 'T-PT-' + ('000' + n).slice(-4), encId: e.id, obl: p.obl, flujo: p.flujo, paso: 0, responsableId: p.responsableId, creada: M.iso(M.TODAY), vence: p.vence, hecho: false, nueva: true };
    M.TAREAS.push(t); p.estado = 'Disparada'; p.tareaId = t.id;
    if (e.etapa === 'Por iniciar') { e.etapa = 'Insumos del cliente'; }
    var fl = M.FLUJOS[p.flujo];
    /* Solo se piden los formularios que aplican al encargo y que ningun otro flujo pidio antes */
    var fs = (fl.pasos[0].forms || []).filter(function (k) { return !e.forms || !e.forms[k] || e.forms[k].estado !== 'No aplica'; });
    /* En los encargos de ejemplo, lo que pidieron los flujos que ya estaban disparados */
    if (!e.formsPedidos) { e.formsPedidos = {}; M.TAREAS.forEach(function (x) { if (x.encId === e.id && x !== t) { ((M.FLUJOS[x.flujo] || { pasos: [{}] }).pasos[0].forms || []).forEach(function (k) { e.formsPedidos[k] = e.formsPedidos[k] || x.creada; }); } }); }
    var nuevos = fs.filter(function (k) { return !e.formsPedidos[k]; });
    nuevos.forEach(function (k) { e.formsPedidos[k] = M.iso(M.TODAY); });
    M.log(e, 'Programador dispar\u00f3 ' + p.flujo + ': tarea ' + t.codigo + ' en el tablero' + (nuevos.length ? '; formularios ' + nuevos.join(', ') + ' enviados al cliente (correo simulado)' : fs.length ? '; sus formularios (' + fs.join(', ') + ') ya se le hab\u00edan pedido al cliente con otro flujo' : ''));
    if (!silent) { M.toast('Flujo ' + p.flujo + ' disparado: tarea ' + t.codigo + ' creada en el tablero', 'Ver tablero', function () { M.showTab('tablero'); }); }
    M.persist();
    return t;
  };
  ACT.dispararProg = function (el) {
    var p = M.PROGS.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0];
    if (M.enc(p.encId).borrador) { M.toast('El encargo est\u00e1 en Borrador: el socio debe activarlo primero'); return; }
    if (!p.activa) { M.toast('La programaci\u00f3n est\u00e1 pausada'); return; }
    if (p.tareaId) { M.toast('Ya fue disparada: tarea ' + M.tarea(p.tareaId).codigo); return; }
    M.disparar(p); M.refreshAll(); if (M.F.e) { M.refreshFicha(); }
  };
  ACT.toggleProg = function (el) {
    var p = M.PROGS.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0];
    p.activa = !p.activa; M.log(M.enc(p.encId), 'Programaci\u00f3n ' + p.flujo + (p.activa ? ' reanudada' : ' pausada')); M.persist(); M.refreshAll();
    M.toast('Programaci\u00f3n ' + (p.activa ? 'reanudada' : 'pausada'));
  };
  /* Worker diario (simulado): avanza el reloj y dispara lo que corresponda */
  /* Lo que el proceso diario hizo en un dia intermedio queda con la fecha de ese dia, no con la del dia al que salta el reloj */
  M.enFecha = function (d, fn) { if (+d === +M.TODAY) { return fn(); } var t = M.TODAY, hr = M.HORA; M.TODAY = d; if (hr != null) { M.HORA = 5 * 60; } try { return fn(); } finally { M.TODAY = t; if (hr != null) { M.HORA = Math.max(hr, 5 * 60); } } };
  M.avanzarDias = function (n) {
    var antes = M.TODAY;
    M.TODAY = M.addDays(M.TODAY, n); M.save('today', M.iso(M.TODAY));
    var disp = [];
    M.PROGS.filter(function (p) { return p.activa && p.estado === 'Programada' && !M.enc(p.encId).borrador && M.disparoDe(p) <= M.TODAY; })
      .sort(function (a, b) { return M.disparoDe(a) - M.disparoDe(b); })
      .forEach(function (p) { var d = M.disparoDe(p); if (d > antes && d < M.TODAY) { M.enFecha(d, function () { M.disparar(p, true); }); } else { M.disparar(p, true); } disp.push(p); });
    M.ENCARGOS.forEach(function (e) { e.diasRestantes = Math.max(0, (e.diasRestantes || 0) - Math.round(n / 3)); e.sem = L.semaforo(e); });
    M.persist(); M.refreshAll();
    M.toast('Worker: ' + M.fd(M.TODAY) + ' \u00b7 ' + disp.length + ' flujo(s) disparado(s)');
    return disp;
  };
  ACT.workerRun = function () { M.F.simDisp = M.avanzarDias(10); };
  /* Fecha de arranque de una simulaci\u00f3n (la temporada completa empieza en marzo): fija el reloj sin correr el worker */
  M.fijarHoy = function (iso) { M.TODAY = M.parseIso(iso); M.save('today', iso); M.ENCARGOS.forEach(function (e) { e.sem = L.semaforo(e); }); M.persist(); M.refreshAll(); };
  /* Reloj de la maqueta (chip "Hoy" de la cabecera): adelanta dias y corre el worker a la vista */
  ACT.reloj = function () {
    M.modal('<div class="modal-head"><div><h3>' + I('clock') + 'Reloj de la maqueta</h3><p>Hoy es ' + M.fd(M.TODAY) + '. Adelantar el reloj corre el worker diario, como pasar\u00eda en el sistema real.</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div>' +
      '<div class="modal-body" id="reloj-body"><div class="fld"><label>D\u00edas a adelantar (0 = correr el worker hoy)</label><input class="in" type="number" min="0" id="reloj-dias" value="1"></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="relojOk" id="reloj-ok">' + I('zap') + 'Adelantar y correr el worker</button></div>', 'sm');
  };
  ACT.relojOk = function (el) {
    var v = (M.$('#reloj-dias') || {}).value, n = (v === '' || v == null) ? 1 : Math.max(0, Math.round(+v) || 0), desde = M.TODAY, disp = M.avanzarDias(n);
    M.F.relojDisp = disp;
    var bg = el.closest('.modal-bg'), body = bg && bg.querySelector('#reloj-body');
    if (body) {
      body.id = 'reloj-res';
      body.innerHTML = '<div class="src-box">Del <b>' + M.fd(desde) + '</b> al <b>' + M.fd(M.TODAY) + '</b> (' + n + ' d\u00eda' + (n === 1 ? '' : 's') + ').</div>' +
        '<h5 style="margin:12px 0 6px">El worker dispar\u00f3 ' + disp.length + ' flujo(s)</h5>' +
        (disp.length ? disp.map(function (p) { return '<div class="obl-row"><span class="pill t-blue">' + h(p.flujo) + '</span><span>' + h(M.enc(p.encId).codigo + ' \u00b7 ' + M.cliente(M.enc(p.encId).clienteId).nombre) + '</span></div>'; }).join('') : '<p class="muted">Nada que disparar en esas fechas.</p>');
      /* Lo demas que hizo el proceso diario en esas fechas: recordatorios de vencimiento y la tarea de RUT e IFE */
      var hoyIso = M.iso(M.TODAY), ife = M.ENCARGOS.filter(function (e) { return e.ifeTarea && e.ifeTarea.creada === hoyIso; });
      if (M.F.rgRec) { body.innerHTML += '<div class="src-box" id="reloj-rec" style="margin-top:8px">' + M.F.rgRec + ' recordatorio(s) de vencimiento enviados al equipo y al cliente (RN-PT-24).</div>'; }
      if (n > 0 && ife.length) { body.innerHTML += '<div class="src-box" id="reloj-ife" style="margin-top:8px">Tarea del cliente creada: verificar RUT e IFE, tres d\u00edas h\u00e1biles antes del vencimiento (RN-PT-23): ' + ife.map(function (e) { return h(e.codigo); }).join(', ') + '.</div>'; }
      if (M.F.limVenc && M.F.limVenc.length) { body.innerHTML += '<div class="src-box" id="reloj-lim" style="margin-top:8px">Venci\u00f3 la fecha l\u00edmite de insumos del cliente en ' + M.F.limVenc.length + ' encargo(s): ' + M.F.limVenc.map(function (c) { return h(c); }).join(', ') + '. Aviso al cliente y al gerente (correo simulado, sin cifras).</div>'; }
      var ok = bg.querySelector('#reloj-ok'); if (ok) { ok.remove(); }
    }
  };
  ACT.openProg = function (el) {
    var p = M.PROGS.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0], e = M.enc(p.encId), fl = M.FLUJOS[p.flujo];
    var body = '<div class="kv"><div><div class="k">Encargo</div><div class="v">' + e.codigo + ' \u00b7 ' + h(M.cliente(e.clienteId).nombre) + '</div></div><div><div class="k">Obligaci\u00f3n</div><div class="v">' + M.OBL_TXT[p.obl] + '</div></div><div><div class="k">Vence</div><div class="v">' + M.fd(M.parseIso(p.vence)) + '</div></div><div><div class="k">Dispara</div><div class="v">' + M.fd(M.disparoDe(p)) + '</div></div></div>';
    body += '<div class="fx" style="margin-top:14px"><div class="fld"><label>D\u00edas antes</label><input class="in" type="number" id="pg-dias" value="' + p.diasAntes + '"></div><div class="fld w3"><label>Responsable</label><select class="in" id="pg-resp">' + M.USERS.filter(function (u) { return u.cara === 'firma' && ['T-ADM', 'T-SOP'].indexOf(u.rol) < 0; }).map(function (u) { return '<option value="' + u.id + '" ' + (u.id === p.responsableId ? 'selected' : '') + '>' + h(u.nombre) + ' \u00b7 ' + u.rol + '</option>'; }).join('') + '</select></div></div>';
    body += '<h5 style="margin:16px 0 8px">Pasos del flujo ' + p.flujo + '</h5><div class="step-chain">' + fl.pasos.map(function (s, i) { return (i ? '<i>\u203a</i>' : '') + '<span>' + (s.gate ? '\u25c6 ' : '') + h(s.n) + '</span>'; }).join('') + '</div>';
    M.modal('<div class="modal-head"><h3>Programaci\u00f3n ' + p.flujo + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><button class="btn" data-act="dispararProg" data-id="' + p.id + '">' + I('zap') + 'Disparar ahora</button><span class="sp"></span><button class="btn" data-act="closeModal">Cerrar</button><button class="btn btn-primary" data-act="saveProg" data-id="' + p.id + '">Guardar</button></div>', 'md');
  };
  ACT.saveProg = function (el) { var p = M.PROGS.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0]; p.diasAntes = +M.$('#pg-dias').value; p.responsableId = M.$('#pg-resp').value; M.closeModal(); M.persist(); M.refreshAll(); M.toast('Programaci\u00f3n guardada: dispara el ' + M.fd(M.disparoDe(p))); };

  /* ---------------- Tablero PT (kanban) ---------------- */
  function colDe(t) { if (t.hecho) { return 6; } var fl = M.FLUJOS[t.flujo]; return fl.pasos[Math.min(t.paso, fl.pasos.length - 1)].col; }
  M.colDe = colDe;
  M.moveTasksTo = function (e, col, done) {
    M.TAREAS.filter(function (t) { return t.encId === e.id; }).forEach(function (t) {
      var fl = M.FLUJOS[t.flujo], idx = 0; fl.pasos.forEach(function (s, i) { if (s.col <= col) { idx = i; } });
      t.paso = idx; if (done) { t.hecho = true; t.paso = fl.pasos.length - 1; }
    });
  };
  /* Compuerta que exige entrar a cada columna */
  M.gateParaColumna = function (e, t, col) {
    if (col >= 2) { var faltan = M.formsCliente(e).filter(function (k) { return ['Enviado', 'Aceptado'].indexOf(e.forms[k].estado) < 0; }); if (faltan.length && t.obl !== 'CBC') { return 'El cliente no ha enviado ' + faltan.join(', '); } }
    if (col >= 3) { var g = M.gate(e, 'C-ARR'); if (!g.ok && t.obl !== 'CBC') { return 'Compuerta C-ARR: ' + g.motivo; } }
    if (col >= 4) {
      var c1 = M.chequeo(e, 'V-MAT'); if (!c1.ok && (t.obl === 'DI' || t.obl === 'IL')) { return 'Matriz sin validar: ' + c1.motivo; }
      if (t.obl === 'IL') { var c2 = M.chequeo(e, 'V-ANA'); if (!c2.ok) { return 'An\u00e1lisis econ\u00f3mico incompleto: ' + c2.motivo; } var g3 = M.gate(e, 'C-EXT'); if (!g3.ok) { return 'Compuerta C-EXT: ' + g3.motivo; } }
      if (t.obl === 'IM') { var g2 = M.gate(e, 'C-AM'); if (!g2.ok) { return 'Compuerta C-AM: ' + g2.motivo; } }
    }
    if (col >= 6) {
      if (!e.aprobadoPor) { return 'Compuerta C-EMI: falta la aprobaci\u00f3n del socio'; }
      if (!(e.doc && e.doc.pub)) { return 'Falta publicar la versi\u00f3n al cliente: sin entregables no hay qu\u00e9 presentar'; }
      var o = e.oblEstado[t.obl] || {}; if (['Presentada', 'Notificada', 'Corregida'].indexOf(o.estado) < 0) { return 'A la columna Presentado solo se llega cuando el cliente carga el acuse de ' + M.OBL_CORTO[t.obl]; }
    }
    return null;
  };
  M.moverTarea = function (t, col) {
    var e = M.enc(t.encId), cur = colDe(t);
    if (col === cur) { return true; }
    if (M.ME.cara === 'cliente') { M.toast('El cliente no mueve tareas del tablero'); return false; }
    if (t.cancelada) { M.toast('No se puede mover: la tarea fue cancelada con el encargo'); return false; }
    /* Mientras el flujo corre la tarjeta no se arrastra hacia atras: devolver es una salida del flujo, con motivo, desde la tarea */
    if (col < cur && M.novRetroceder && !M.F.nvRetOk) { M.toast('La tarjeta no se arrastra hacia atr\u00e1s mientras el flujo corre: abra la tarea y use Devolver a la etapa anterior'); M.log(e, 'Intento bloqueado de retroceder ' + t.codigo + ' arrastrando la tarjeta: la devoluci\u00f3n va por la salida Devuelto del flujo, con motivo'); M.persist(); return false; }
    if (M.novBloqueo && M.novBloqueo(e)) { M.toast('No se puede mover: ' + M.novBloqueo(e)); M.log(e, 'Intento bloqueado de mover ' + t.codigo + ': ' + M.novBloqueo(e)); M.persist(); return false; }
    if (col > cur) { var err = M.gateParaColumna(e, t, col); if (err) { M.toast('No se puede mover: ' + err); M.log(e, 'Intento bloqueado de mover ' + t.codigo + ' a ' + M.COLUMNAS[col] + ': ' + err); M.persist(); return false; } }
    var fl = M.FLUJOS[t.flujo], idx = 0; fl.pasos.forEach(function (s, i) { if (s.col <= col) { idx = i; } });
    t.paso = idx; t.hecho = col === 6;
    var act = M.TAREAS.filter(function (x) { return x.encId === e.id && !x.hecho; });
    var minCol = act.length ? Math.min.apply(null, act.map(colDe)) : 6;
    if (e.etapa !== 'Presentado') { e.etapa = M.COLUMNAS[Math.max(1, minCol)]; }
    M.log(e, t.codigo + ' movida a ' + M.COLUMNAS[col]); M.recalc(e); M.persist();
    return true;
  };
  var DRAG = null;
  M.renderTablero = function () {
    var ids = M.encVisibles().map(function (e) { return e.id; }), ts = M.TAREAS.filter(function (t) { return ids.indexOf(t.encId) >= 0; });
    var html = '<div class="note blue" style="margin-bottom:12px">' + I('board') + '<div>Tablero <b>Precios de Transferencia</b>: una tarjeta por flujo disparado. Arrastre la tarjeta para avanzar; el tablero aplica las compuertas (\u25c6) y bloquea si falta algo.</div></div><div class="kb" id="kb">';
    var GATES = { 2: 'Formularios enviados', 3: 'C-ARR', 4: 'C-AM / C-EXT', 5: 'C-EMI', 6: 'Acuse del cliente' };
    M.COLUMNAS.forEach(function (c, i) {
      var cs = ts.filter(function (t) { return colDe(t) === i; });
      html += '<div class="kb-col" data-col="' + i + '"><div class="kb-h">' + h(c) + (GATES[i] ? ' <span class="gate">\u25c6 ' + GATES[i] + '</span>' : '') + '<span class="n">' + cs.length + '</span></div>';
      cs.forEach(function (t) {
        var e = M.enc(t.encId), cl = M.cliente(e.clienteId), fl = M.FLUJOS[t.flujo], u = M.user(t.responsableId);
        html += '<div class="kb-card ' + (t.hecho ? 'done ' : '') + (t.nueva ? 'new' : '') + '" draggable="true" data-tid="' + t.id + '" data-act="openEnc" data-id="' + e.id + '" data-tab="flujos"><div class="c1"><span>' + t.codigo + '</span><span style="flex:1"></span>' + L.semHtml(e.sem) + '</div><div class="c2">' + M.OBL_CORTO[t.obl] + ' \u00b7 ' + h(cl.nombre) + '</div><div class="muted" style="font-size:11px;margin-bottom:6px">' + h(fl.pasos[Math.min(t.paso, fl.pasos.length - 1)].n) + '</div><div class="c3">' + M.dueHtml(M.parseIso(t.vence)) + '<span style="flex:1"></span>' + (u ? '<span class="mini-av"><i style="background:' + u.color + '">' + u.nombre.split(' ').map(function (x) { return x[0]; }).join('').slice(0, 2) + '</i></span>' : '') + '</div></div>';
      });
      html += '</div>';
    });
    html += '</div>';
    M.$('#tab-tablero').innerHTML = html;
    ts.forEach(function (t) { t.nueva = false; });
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

  /* ---------------- Calendario de vencimientos ---------------- */
  var CAL = { y: 2026, m: 8 };
  M.calGo = function (y, m) { CAL.y = y; CAL.m = m; M.renderPlan(); };
  ACT.calNav = function (el) { var d = +el.getAttribute('data-d'); CAL.m += d; if (CAL.m < 0) { CAL.m = 11; CAL.y--; } if (CAL.m > 11) { CAL.m = 0; CAL.y++; } M.renderPlan(); };
  M.renderPlan = function () {
    var encs = M.encVisibles(), ev = {};
    function add(d, x) { var k = M.iso(d); (ev[k] = ev[k] || []).push(x); }
    encs.forEach(function (e) {
      var c = M.cliente(e.clienteId);
      if (e.alcance.DI || e.alcance.IL) { add(e.vence, { t: 'Vence ' + ['DI', 'IL', 'IM'].filter(function (k) { return e.alcance[k]; }).map(function (k) { return M.OBL_CORTO[k]; }).join('+') + ' \u00b7 ' + c.nombre, c: e.etapa === 'Presentado' ? 'var(--t-green)' : e.sem.c === 'rojo' ? 'var(--t-rose)' : 'var(--t-blue)', id: e.id }); }
      if (e.alcance.CBC) { add(M.venceObl(e, 'CBC'), { t: (M.cbcModo(e) === 'Presenta' ? 'CbC \u00b7 ' : 'Notificaci\u00f3n CbC \u00b7 ') + c.nombre, c: 'var(--t-violet)', id: e.id }); }
    });
    if (M.ME.cara !== 'cliente') { encs.forEach(function (e) { var lim = M.limDe && M.limDe(e); if (lim && !e.borrador && e.etapa !== 'Presentado') { add(lim, { t: 'Insumos \u00b7 ' + M.cliente(e.clienteId).nombre, c: 'var(--ink-2, #475569)', id: e.id, k: 'ins' }); } }); }
    M.PROGS.forEach(function (p) {
      if (encs.indexOf(M.enc(p.encId)) < 0) { return; }
      var cn = M.cliente(M.enc(p.encId).clienteId).nombre;
      if (p.estado === 'Programada' && p.activa) { add(M.disparoDe(p), { t: 'Dispara ' + p.flujo + ' \u00b7 ' + cn, c: 'var(--t-amber)', id: p.encId, k: 'disp' }); }
      else if (p.estado === 'Por revisar') { add(M.disparoDe(p), { t: 'Por revisar ' + p.flujo + ' \u00b7 ' + cn, c: 'var(--t-rose)', id: p.encId, k: 'rev' }); }
    });
    var first = new Date(CAL.y, CAL.m, 1), start = M.addDays(first, -((first.getDay() + 6) % 7));
    var html = '<div style="display:grid;grid-template-columns:1fr 300px;gap:14px"><div class="cal"><div class="cal-h"><button class="mini-btn" data-act="calNav" data-d="-1">' + I('chevl') + '</button><b>' + M.MESES_L[CAL.m] + ' ' + CAL.y + '</b><button class="mini-btn" data-act="calNav" data-d="1">' + I('chevr') + '</button><span style="flex:1"></span><span class="pill t-blue">Vencimiento</span><span class="pill t-violet">CbC</span><span class="pill t-amber">Disparo</span><span class="pill t-slate">Insumos</span></div><div class="cal-g">';
    ['Lun', 'Mar', 'Mi\u00e9', 'Jue', 'Vie', 'S\u00e1b', 'Dom'].forEach(function (d) { html += '<div class="cal-dw">' + d + '</div>'; });
    for (var i = 0; i < 42; i++) {
      var d = M.addDays(start, i), k = M.iso(d), es = ev[k] || [], fest = L.esFestivo(d);
      html += '<div class="cal-d ' + (d.getMonth() !== CAL.m ? 'out ' : '') + (k === M.iso(M.TODAY) ? 'today' : '') + '"' + (fest ? ' style="background:var(--t-rose-bg)" title="Festivo"' : '') + '><span class="dn">' + d.getDate() + '</span>' + es.slice(0, 3).map(function (x) { return '<span class="cal-ev" style="color:' + x.c + ';background:var(--surface-2)" data-act="openEnc" data-id="' + x.id + '" data-ev="' + (x.k || '') + '" title="' + h(x.t) + '">' + h(x.t) + '</span>'; }).join('') + (es.length > 3 ? '<span class="cal-more">+' + (es.length - 3) + ' m\u00e1s</span>' : '') + '</div>';
    }
    html += '</div></div>';
    var ag = L.param(CAL.y - 1) ? CAL.y - 1 : 2025;
    html += '<div class="sec"><div class="sec-h">' + I('calendar') + '<h5>Plazos AG ' + ag + ' por \u00faltimo d\u00edgito del NIT</h5></div><table class="dt"><thead><tr><th>D\u00edgito</th><th>H\u00e1bil</th><th>Fecha</th></tr></thead><tbody>';
    [1, 2, 3, 4, 5, 6, 7, 8, 9, 0].forEach(function (dg) { var n = L.ordinalPorDigito(dg, L.param(ag)), f = L.nHabil(ag + 1, 9, n); html += '<tr><td class="ro"><b>' + dg + '</b></td><td class="ro">' + n + '.\u00ba</td><td class="ro">' + M.fd(f) + '</td></tr>'; });
    html += '<tr><td class="ro"><b>CbC</b></td><td class="ro">10.\u00ba dic</td><td class="ro">' + M.fd(L.vencimientoCbc(ag).fecha) + '</td></tr></tbody></table><div class="src-box">D. 2229/2023 art. 1.6.1.13.2.28 y .29 \u00b7 festivos ' + (ag + 1) + ' cargados como par\u00e1metro [Verificar con calendario oficial].</div></div></div>';
    M.$('#tab-plan').innerHTML = html;
  };

  /* ---------------- Parametros del ano (RF-ADM-04, RN-PT-01) ---------------- */
  var PCAMPOS = [['uvt', 'Valor UVT del a\u00f1o', 'uvt'], ['topePatrimonio', 'Tope patrimonio (UVT)', 'topes'], ['topeIngresos', 'Tope ingresos (UVT)', 'topes'], ['topeTipo', 'Tope por tipo de operaci\u00f3n (UVT)', 'topes'], ['topeJnc', 'Tope JNC por tipo (UVT)', 'topes'], ['diaInicio', 'D\u00eda h\u00e1bil inicial (d\u00edgito 1)', 'plazos'], ['version1125', 'Versi\u00f3n del formato 1125', 'formato'], ['cbcDia', 'D\u00eda h\u00e1bil de diciembre en que vence el pa\u00eds por pa\u00eds', 'plazos'], ['topeCbc', 'Umbral del pa\u00eds por pa\u00eds (UVT de ingresos consolidados)', 'cbc'], ['uvtSancion', 'UVT con la que se liquidan las sanciones', 'uvtSancion'], ['sancionMin', 'Sanci\u00f3n m\u00ednima (UVT)', 'sancionMin'], ['plazoInsumos', 'Plazo de insumos del cliente (d\u00edas h\u00e1biles desde que se le piden los formularios)', 'sem'], ['plazoCorr', 'Plazo para corregir un formulario devuelto (d\u00edas h\u00e1biles)', 'sem'], ['atrasoRojo', 'Sem\u00e1foro: d\u00edas de atraso de un pendiente del cliente que lo ponen en rojo', 'sem'], ['holguraAmarilla', 'Sem\u00e1foro: holgura m\u00ednima en d\u00edas (por debajo, amarillo)', 'sem'], ['diasElab', 'D\u00edas calendario que la firma se reserva para elaborar, entre la fecha l\u00edmite de insumos y el vencimiento legal', 'sem']];
  /* Dos reglas que dependen de como lea la firma la norma: se escogen por ano y siguen el camino de los demas parametros */
  var REGLAS = [
    ['jncSoloTopeJnc', 'jncsolo', 'Quien declara solo por operaciones con jurisdicciones no cooperantes', 'Los dos topes: 10.000 UVT por la parte con esas jurisdicciones y 45.000 UVT por tipo de operaci\u00f3n', 'Solo el tope de 10.000 UVT'],
    ['noReflJncObligan', 'nr61', 'Operaciones tipo 61 a 63 con una jurisdicci\u00f3n no cooperante', 'No obligan a declarar: se declaran y no se documentan', 'Obligan por s\u00ed solas a presentar la declaraci\u00f3n informativa']];
  function parReglas(ag, p, ed) {
    var x = '<div class="par-reg" id="par-reg-' + ag + '" style="margin-top:12px"><div class="sec-h" style="margin-top:6px"><h5 style="font-size:13px">Reglas que fija la firma</h5></div><table class="dt"><tbody>' + REGLAS.map(function (r) {
      return '<tr><td class="ro" style="width:45%">' + r[2] + '</td><td>' + (ed ? '<select class="in" id="par-' + r[1] + '-' + ag + '" data-on="change:parRegla" data-ag="' + ag + '" data-k="' + r[0] + '"><option value="0"' + (p[r[0]] ? '' : ' selected') + '>' + r[3] + '</option><option value="1"' + (p[r[0]] ? ' selected' : '') + '>' + r[4] + '</option></select>' : '<b id="par-' + r[1] + '-' + ag + '">' + (p[r[0]] ? r[4] : r[3]) + '</b>') + '</td></tr>';
    }).join('') + '</tbody></table>';
    x += '<div class="src-box" id="par-reg-src-' + ag + '">Lectura de la norma por validar con la firma (ET 260-7; DUR 1.2.2.1.2). Efecto cruzado: si los tipos 61 a 63 obligan a declarar, una empresa que no llega a los topes de tama\u00f1o pasa a declarar y sus dem\u00e1s operaciones se miden contra los topes; con &laquo;solo el tope de 10.000 UVT&raquo; eso no ocurre. Los encargos ya activados conservan la regla con la que se activaron: el gerente o la socia la aplican en cada uno, con motivo.</div>';
    return x + '</div>';
  }
  ON.parRegla = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], k = el.getAttribute('data-k'), r = REGLAS.filter(function (x) { return x[0] === k; })[0], v = el.value === '1';
    if (!editable(p)) { M.renderParams(); return false; }
    if (!!p[k] === v) { return false; }
    p[k] = v; cambio(p, 'Regla \u00ab' + r[2] + '\u00bb: ' + (v ? r[4] : r[3])); return true;
  };
  /* Fuente de las cifras que no traen la suya en los parametros del ano */
  function fuenteDe(p, k) {
    if (p.fuentes[k]) { return p.fuentes[k]; }
    if (k === 'cbc') { return 'ET 260-5 num. 2 [Verificar con asesor]'; }
    if (k === 'sancionMin') { return 'ET 639 [Verificar con asesor]'; }
    if (k === 'uvtSancion') { return p.uvtSancion === p.uvt ? 'Provisional: la UVT del a\u00f1o en que se liquide la sanci\u00f3n a\u00fan no se conoce; por ahora repite la del a\u00f1o [Verificar]' : 'UVT del a\u00f1o siguiente, cuando se liquida la sanci\u00f3n [Verificar con asesor]'; }
    if (k === 'sem') { return 'RF-RPT-05: umbral que fija la firma (valor de ejemplo, por validar)'; }
    return '';
  }

  /* E1: festivos, JNC y tarifas por a\u00f1o, con fuente; se editan en Borrador y los aprueba la socia */
  var TARF = [
    ['B1', 'DI extempor\u00e1nea, hasta 5 d\u00edas h\u00e1biles', 'b1Corta', 'b1CortaTope', null],
    ['B1', 'DI extempor\u00e1nea, m\u00e1s de 5 d\u00edas (por mes)', 'b1Larga', 'b1LargaTope', 'b1LargaTotal'],
    ['A1', 'Documentaci\u00f3n extempor\u00e1nea, hasta 5 d\u00edas h\u00e1biles', 'a1Corta', 'a1CortaTope', null],
    ['A1', 'Documentaci\u00f3n extempor\u00e1nea, m\u00e1s de 5 d\u00edas (por mes)', 'a1Larga', 'a1LargaTope', 'a1LargaTotal'],
    ['B3', 'Omisi\u00f3n de informaci\u00f3n (operaciones bajo el tope)', 'b3', 'b3TopeMenor', null],
    ['B3', 'Omisi\u00f3n de informaci\u00f3n (operaciones sobre el tope)', null, 'b3TopeMayor', null],
    ['B3', 'Omisi\u00f3n de informaci\u00f3n con JNC', 'b3Jnc', 'b3TopeJnc', null],
    ['B5', 'No presentar la DI (tras emplazamiento)', 'b5', 'b5Tope', null]];
  var TARN = { b1Corta: 'B1 hasta 5 d\u00edas (%)', b1CortaTope: 'B1 hasta 5 d\u00edas (tope UVT)', b1Larga: 'B1 por mes (%)', b1LargaTope: 'B1 tope mensual (UVT)', b1LargaTotal: 'B1 tope total (UVT)', a1Corta: 'A1 hasta 5 d\u00edas (%)', a1CortaTope: 'A1 hasta 5 d\u00edas (tope UVT)', a1Larga: 'A1 por mes (%)', a1LargaTope: 'A1 tope mensual (UVT)', a1LargaTotal: 'A1 tope total (UVT)', b3: 'B3 (%)', b3Jnc: 'B3 con JNC (%)', b3TopeMenor: 'B3 tope bajo (UVT)', b3TopeMayor: 'B3 tope alto (UVT)', b3TopeJnc: 'B3 tope JNC (UVT)', b5: 'B5 (%)', b5Tope: 'B5 tope (UVT)' };
  function nfmt(v) { return String(v).replace('.', ','); }
  function tarCell(ag, p, k, ed) { if (!k) { return '<td class="ro">&mdash;</td>'; } return '<td>' + (ed ? '<input class="in" style="width:86px" data-on="change:parTar" data-ag="' + ag + '" data-k="' + k + '" value="' + nfmt(p.tarifas[k]) + '">' : '<b>' + nfmt(p.tarifas[k]) + '</b>') + '</td>'; }
  function parE1(ag, p, ed) {
    var x = '<div class="par-e1" style="margin-top:12px">';
    x += '<div class="sec-h" style="margin-top:6px"><h5 style="font-size:13px">Festivos de ' + p.festAnio + ' (a\u00f1o de los vencimientos) &middot; ' + p.festivos.length + '</h5></div>';
    x += '<div id="par-fest-' + ag + '" style="display:flex;flex-wrap:wrap;gap:5px">' + p.festivos.slice().sort().map(function (f) { return '<span class="pill" style="background:var(--surface-2,#F3F4F6)">' + M.fd(M.parse ? M.parse(f) : new Date(f + 'T00:00:00')).slice(0, 5) + (ed ? ' <a href="javascript:void 0" data-act="parRm" data-ag="' + ag + '" data-k="festivos" data-v="' + f + '" title="Quitar">&times;</a>' : '') + '</span>'; }).join('') + '</div>';
    if (ed) { x += '<div style="display:flex;gap:6px;margin-top:6px"><input class="in" type="date" id="par-fest-new-' + ag + '" style="width:160px"><button class="btn btn-sm" data-act="parAdd" data-ag="' + ag + '" data-k="festivos" id="par-fest-add-' + ag + '">' + I('plus') + 'Agregar festivo</button></div>'; }
    x += '<div class="src-box">' + h(p.fuentes.festivos) + '</div>';
    x += '<div class="sec-h" style="margin-top:10px"><h5 style="font-size:13px">Jurisdicciones no cooperantes (JNC) &middot; ' + p.jnc.length + '</h5></div>';
    x += '<div id="par-jnc-' + ag + '" style="display:flex;flex-wrap:wrap;gap:5px;max-height:96px;overflow:auto">' + p.jnc.map(function (j) { return '<span class="pill" style="background:var(--surface-2,#F3F4F6)">' + h(j) + (ed ? ' <a href="javascript:void 0" data-act="parRm" data-ag="' + ag + '" data-k="jnc" data-v="' + h(j) + '" title="Quitar">&times;</a>' : '') + '</span>'; }).join('') + '</div>';
    if (ed) { x += '<div style="display:flex;gap:6px;margin-top:6px"><input class="in" id="par-jnc-new-' + ag + '" placeholder="Jurisdicci\u00f3n a agregar" style="width:220px"><button class="btn btn-sm" data-act="parAdd" data-ag="' + ag + '" data-k="jnc" id="par-jnc-add-' + ag + '">' + I('plus') + 'Agregar a la lista</button></div>'; }
    x += '<div class="src-box">' + h(p.fuentes.jnc) + '</div>';
    x += '<div class="sec-h" style="margin-top:10px"><h5 style="font-size:13px">Tarifas de sanci\u00f3n</h5></div>';
    x += '<table class="dt" id="par-tar-' + ag + '"><thead><tr><th>Conducta</th><th>Tarifa %</th><th>Tope UVT</th><th>Tope total UVT</th></tr></thead><tbody>' + TARF.map(function (r) { return '<tr><td class="ro"><b>' + r[0] + '</b> ' + r[1] + '</td>' + (r[2] ? tarCell(ag, p, r[2], ed) : '<td class="ro">igual</td>') + tarCell(ag, p, r[3], ed) + tarCell(ag, p, r[4], ed) + '</tr>'; }).join('') + '</tbody></table>';
    x += '<div class="src-box" id="par-tar-src-' + ag + '">' + h(p.fuentes.tarifas) + '</div>';
    if (ed && p.tarPend) { x += '<div class="fld" id="par-tar-fte-box-' + ag + '" style="margin-top:6px"><label>Fuente del cambio de tarifas <span class="req">*</span></label><input class="in" id="par-tar-fte-' + ag + '" data-on="change:parTarFte" data-ag="' + ag + '" placeholder="Norma que trae la tarifa nueva"><span class="help" style="color:var(--t-rose)">Cambi\u00f3 una tarifa: la fuente anterior ya no la respalda. Sin la fuente nueva no se aprueban los par\u00e1metros.</span></div>'; }
    if (p.cambios.length) { x += '<div id="par-cambios-' + ag + '" style="margin-top:8px;font-size:12px"><b>Cambios ' + (ed ? 'del borrador' : 'aprobados') + '</b><ul style="margin:4px 0 0 16px">' + p.cambios.slice(0, 5).map(function (c) { return '<li>' + h(c.txt) + ' <span class="muted">(' + h(c.por) + ', ' + h(M.fd(new Date(c.t + 'T00:00:00'))) + ')</span></li>'; }).join('') + '</ul></div>'; }
    return x + '</div>';
  }
  function cambio(p, txt) { p.editadoPor = M.ME.id; if ((p.editores = p.editores || []).indexOf(M.ME.id) < 0) { p.editores.push(M.ME.id); } p.cambios = p.cambios || []; p.cambios.unshift({ t: M.iso(M.TODAY), por: M.ME.nombre, txt: txt }); M.persist(); M.renderParams(); M.toast(txt + ' (queda en borrador hasta que la socia apruebe)'); }
  function editable(p) { if (p.estado === 'Aprobado') { M.toast('El AG ' + p.ag + ' ya est\u00e1 aprobado: sus par\u00e1metros no se editan'); return false; } if (M.ME.cara === 'cliente') { M.toast('El cliente no edita par\u00e1metros'); return false; } return true; }
  ON.parTar = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], k = el.getAttribute('data-k'), raw = String(el.value).trim(), v = Number(raw.indexOf(',') >= 0 ? raw.replace(/\./g, '').replace(',', '.') : raw);
    if (!editable(p)) { M.renderParams(); return false; }
    if (!(v > 0)) { M.toast('Valor inv\u00e1lido para ' + TARN[k] + ': debe ser un n\u00famero mayor que cero'); M.renderParams(); return false; }
    var a = p.tarifas[k]; if (a === v) { return false; } p.tarifas[k] = v; p.tarPend = true; cambio(p, 'Tarifa ' + TARN[k] + ': ' + nfmt(a) + ' -> ' + nfmt(v)); return true;
  };
  ON.parTarFte = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], v = String(el.value).trim();
    if (!editable(p)) { M.renderParams(); return false; }
    if (!v) { M.toast('Escriba la norma que trae la tarifa nueva'); return false; }
    p.fuentes.tarifas = v; p.tarPend = false; cambio(p, 'Fuente de las tarifas: ' + v); return true;
  };
  ACT.parAdd = function (el) {
    var ag = el.getAttribute('data-ag'), k = el.getAttribute('data-k'), p = M.PARAMS[ag];
    if (!editable(p)) { return false; }
    var inp = M.$('#par-' + (k === 'festivos' ? 'fest' : 'jnc') + '-new-' + ag), v = String(inp ? inp.value : '').trim();
    if (!v) { M.toast(k === 'festivos' ? 'Escoja la fecha del festivo' : 'Escriba la jurisdicci\u00f3n'); return false; }
    if (k === 'festivos') {
      if (+v.slice(0, 4) !== p.festAnio) { M.toast('Rechazado: los festivos del AG ' + ag + ' son del a\u00f1o ' + p.festAnio + ', cuando vencen sus obligaciones'); return false; }
      if (p.festivos.indexOf(v) >= 0) { M.toast('Ese festivo ya est\u00e1 en la lista'); return false; }
      var d = new Date(v + 'T00:00:00'); if (d.getDay() === 0 || d.getDay() === 6) { M.toast('Rechazado: ' + M.fd(d) + ' es fin de semana; no cambia los d\u00edas h\u00e1biles'); return false; }
      p.festivos.push(v); p.festivos.sort(); cambio(p, 'Festivo agregado: ' + M.fd(d)); return true;
    }
    if (p.jnc.some(function (j) { return j.toLowerCase() === v.toLowerCase(); })) { M.toast('Rechazado: ' + v + ' ya est\u00e1 en la lista JNC del AG ' + ag); return false; }
    p.jnc.push(v); cambio(p, 'JNC agregada: ' + v); return true;
  };
  ACT.parRm = function (el) {
    var ag = el.getAttribute('data-ag'), k = el.getAttribute('data-k'), v = el.getAttribute('data-v'), p = M.PARAMS[ag];
    if (!editable(p)) { return false; }
    p[k] = p[k].filter(function (x) { return x !== v; }); cambio(p, (k === 'festivos' ? 'Festivo quitado: ' + M.fd(new Date(v + 'T00:00:00')) : 'JNC quitada: ' + v)); return true;
  };
  M.renderParams = function () {
    var html = '<div class="note blue" style="margin-bottom:12px">' + I('lock') + '<div>Todas las cifras legales son <b>par\u00e1metros del a\u00f1o con su fuente</b>. Un a\u00f1o en <b>Borrador</b> no permite calcular obligaciones (RN-PT-01). La responsable de metodolog\u00eda propone y el socio aprueba; quien edit\u00f3 no aprueba.</div></div><div class="sec-grid">';
    [2025, 2026].forEach(function (ag) {
      var p = M.PARAMS[ag], ed = p.estado !== 'Aprobado';
      html += '<div class="sec" data-ag="' + ag + '"><div class="sec-h">' + I('settings') + '<h5>A\u00f1o gravable ' + ag + '</h5><span class="sp"></span><span class="pill ' + (ed ? 't-amber' : 't-green') + '" id="par-est-' + ag + '">' + p.estado + '</span></div>';
      html += '<table class="dt"><tbody>' + PCAMPOS.map(function (c) { return '<tr><td class="ro" style="width:45%">' + c[1] + '</td><td>' + (ed ? '<input class="in" data-on="change:param" data-ag="' + ag + '" data-k="' + c[0] + '" value="' + h(p[c[0]]) + '">' : '<b>' + h(typeof p[c[0]] === 'number' ? M.num(p[c[0]]) : p[c[0]]) + '</b>') + '<div class="src-box">' + h(fuenteDe(p, c[2])) + '</div></td></tr>'; }).join('') + '</tbody></table>' + parReglas(ag, p, ed) + parE1(ag, p, ed);
      html += '<div style="display:flex;gap:8px;margin-top:10px;align-items:center">' + (ed ? '<span class="muted" style="font-size:12px">' + (p.editadoPor ? 'Editado por ' + h(M.user(p.editadoPor).nombre) : 'Sin cambios') + '</span><span style="flex:1"></span><button class="btn btn-primary btn-sm" data-act="aprobarParams" data-ag="' + ag + '" id="par-apr-' + ag + '">' + I('check') + 'Aprobar par\u00e1metros</button>' : '<span class="muted" style="font-size:12px">Aprobado por ' + h(p.aprobadoPor) + ' el ' + h(p.aprobadoEl) + '</span>') + '</div></div>';
    });
    html += '</div>';
    M.$('#tab-params').innerHTML = html;
  };
  ON.param = function (el) { var p = M.PARAMS[el.getAttribute('data-ag')], k = el.getAttribute('data-k'); p[k] = k === 'version1125' ? el.value : Number(String(el.value).replace(/\./g, '').replace(',', '.')); p.editadoPor = M.ME.id; if ((p.editores = p.editores || []).indexOf(M.ME.id) < 0) { p.editores.push(M.ME.id); } M.persist(); M.renderParams(); M.toast('Par\u00e1metro ' + k + ' actualizado'); };
  ACT.aprobarParams = function (el) {
    var ag = el.getAttribute('data-ag'), p = M.PARAMS[ag];
    if (M.ME.rol !== 'T-SOC') { M.toast('Solo el socio (T-SOC) aprueba los par\u00e1metros. Usuario actual: ' + M.ME.rolTxt); return false; }
    if (p.editadoPor === M.ME.id || (p.editores || []).indexOf(M.ME.id) >= 0) { M.toast('Segregaci\u00f3n: quien edit\u00f3 los par\u00e1metros no puede aprobarlos'); return false; }
    if (p.tarPend) { M.toast('Falta la fuente del cambio de tarifas: una tarifa distinta de la que trae la ley necesita la norma que la respalda'); return false; }
    p.estado = 'Aprobado'; p.aprobadoPor = M.ME.nombre; p.aprobadoEl = M.iso(M.TODAY); p.editores = []; M.persist(); M.renderParams(); M.toast('Par\u00e1metros AG ' + ag + ' aprobados' + (p.cambios.length ? ' con ' + p.cambios.length + ' cambio(s) de festivos, JNC o tarifas' : '') + ': ya se pueden calcular obligaciones');
    return true;
  };
})();
