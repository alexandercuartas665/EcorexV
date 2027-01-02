/* =====================================================================
   MAQUETA Precios de Transferencia - LA TARJETA LA MUEVE EL FLUJO.
   Lo mismo que hace el sistema real:
   - El flujo avanza solo cuando el paso se cumple en la ficha (PtFlujos).
   - El tablero y la tarea no dejan mover, archivar ni devolver por fuera
     del flujo (PtGuarda), con sus mensajes.
   - Programador de flujos y ventana Programacion (PtProgramadorPage, PtPrograma).
   - Pestana Flujos y tareas de la ficha y tarea de RUT e IFE (PtDisparador).
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, F = M.F;
  var MUEVE = 'La tarjeta la mueve el flujo: complete el paso o devu\u00e9lvalo desde la tarea';
  var SIGUE = 'La tarea sigue un flujo de Precios de Transferencia: se cierra cuando el flujo termina o cuando se cancela el encargo';
  var REVIERTA = 'C-ARR est\u00e1 aprobada: para volver atr\u00e1s, el socio la revierte en la ficha del encargo';
  var EMITIDA = 'La emisi\u00f3n (C-EMI) est\u00e1 aprobada: para volver atr\u00e1s, el socio la devuelve o el gerente abre una versi\u00f3n nueva en la ficha del encargo';
  var FALTAN = 'Faltan los flujos de Precios de Transferencia: inst\u00e1lelos en el Programador';
  var SOLO = 'Solo el gerente o el socio cambian las programaciones';
  var LISTA = ['Presentada', 'Notificada', 'Corregida'];

  /* ---------------- Los flujos instalados (tablero, cuatro flujos, conceptos y cargos) ---------------- */
  M.KIT = M.load('kit', true) !== false;
  M.kitOk = function () { return M.KIT !== false; };
  var pe0 = M.persist; M.persist = function () { pe0(); M.save('kit', M.KIT); };
  var rm0 = M.resetMem; M.resetMem = function () { rm0(); M.KIT = true; CALX = {}; M.ENCARGOS.forEach(function (e) { M.flujoMover(e); }); };

  function pasoDe(t) { var ps = M.FLUJOS[t.flujo].pasos; return ps[Math.min(t.paso, ps.length - 1)]; }
  function idxDe(t, id) { var k = -1; M.FLUJOS[t.flujo].pasos.forEach(function (s, i) { if (s.id === id) { k = i; } }); return k; }
  function emitida(e) { return !!e.aprobadoPor; }
  function lista(e, k) { return LISTA.indexOf(((e.oblEstado || {})[k] || {}).estado) >= 0; }
  function completos(e) { return !M.arrFalta(e); }
  function faltaCliente(e) { var f = M.formsCliente(e).filter(function (k) { return ['Enviado', 'Aceptado'].indexOf(e.forms[k].estado) < 0; }); return f.length ? 'El cliente no ha enviado ' + f.join(', ') : null; }
  function amOk(e) { var g = M.gate(e, 'C-AM'); return !!g && g.ok && g.estado === 'Aprobada'; }
  function nota(t, txt) { t.notas = t.notas || []; t.notas.unshift({ f: M.iso(M.TODAY), t: txt }); }
  function enMarcha(t) { return !t.hecho && !t.cancelada; }
  function fdIso(s) { return M.fd(M.parseIso(s)); }
  /* Lo que le falta a C-ARR, como lo dice el real (PtInsumos.MotivoArr) */
  M.arrMotivo = function (e) {
    if (e.arrPor) { return null; }
    var f = M.arrFalta(e); if (f) { return f; }
    var n = M.nBrechas ? M.nBrechas(e) : 0;
    return 'Formularios aceptados: falta ' + (M.arrReaprobar(e) ? 'volver a aprobarla: cambi\u00f3 un insumo despu\u00e9s de la aprobaci\u00f3n' : 'la aprobaci\u00f3n del socio') + (n ? ' \u00b7 ' + n + ' brecha(s) admitida(s) a la vista' : '');
  };

  /* ---------------- El flujo mueve la tarea (PtFlujos.MoverAsync) ----------------
     Insumos se cierra cuando los formularios estan completos y aceptados; C-ARR, C-AM y C-EMI cuando el socio las
     aprueba en la ficha; Presentar, cuando el cliente carga el acuse. Con la emision aprobada todo lo que faltaba
     queda terminado. Los pasos intermedios (matriz, formato, analisis, documento) los completa una persona en la tarea. */
  M.flujoMover = function (e) {
    var n = 0;
    if (!e || e.borrador || e.lateral) { return n; }
    M.TAREAS.forEach(function (t) {
      if (t.encId !== e.id || !enMarcha(t)) { return; }
      var s = pasoDe(t), em = emitida(e), g, nt;
      /* La emision se devolvio o se abrio una version nueva: de Presentar vuelve a C-EMI */
      if (s.id === 'Presentar' && !em && idxDe(t, 'C_EMI') >= 0 && !lista(e, t.obl)) { t.paso = idxDe(t, 'C_EMI'); nota(t, 'La emisi\u00f3n (C-EMI) dej\u00f3 de estar aprobada: la tarea vuelve a la compuerta'); n++; }
      for (g = 0; g < 8; g++) {
        s = pasoDe(t); nt = null;
        if (s.id === 'Presentar') { if (lista(e, t.obl)) { t.hecho = true; nota(t, 'Acuse cargado'); n++; } break; }
        if (s.id === 'Insumos') { if (completos(e)) { nt = 'Insumos del cliente completos y aceptados'; } }
        else if (s.id === 'C_ARR') { if (e.arrPor) { nt = 'C-ARR aprobada en la ficha del encargo'; } }
        else if (s.id === 'C_AM' && amOk(e)) { nt = 'C-AM aprobada en la ficha del encargo'; }
        else if (s.id === 'C_EMI' && em) { nt = 'C-EMI aprobada en la ficha del encargo'; }
        else if (em) { nt = 'Terminado: la emisi\u00f3n (C-EMI) est\u00e1 aprobada'; }
        if (!nt) { break; }
        nota(t, nt); t.paso++; n++;
      }
    });
    return n;
  };
  /* El socio revierte C-ARR: las tareas de la declaracion y del informe local vuelven a la compuerta */
  M.flujoDevolverArr = function (e) {
    M.TAREAS.forEach(function (t) {
      if (t.encId !== e.id || !enMarcha(t) || (t.obl !== 'DI' && t.obl !== 'IL')) { return; }
      var k = idxDe(t, 'C_ARR'); if (k >= 0 && t.paso > k) { t.paso = k; nota(t, 'C-ARR revertida en la ficha del encargo: la tarea vuelve a la compuerta'); }
    });
  };
  /* El socio devuelve C-AM: la tarea del informe maestro vuelve a la compuerta */
  M.flujoDevolverAm = function (e) {
    M.TAREAS.forEach(function (t) {
      if (t.encId !== e.id || !enMarcha(t) || t.obl !== 'IM') { return; }
      var k = idxDe(t, 'C_AM'); if (k >= 0 && t.paso > k) { t.paso = k; nota(t, 'C-AM devuelta en la ficha del encargo: la tarea vuelve a la compuerta'); }
    });
  };
  M.moveTasksTo = function (e) { M.flujoMover(e); };
  var di0 = M.disparar;
  M.disparar = function (p, silent) { var t = di0(p, silent); if (t) { M.flujoMover(M.enc(p.encId)); M.persist(); } return t; };
  /* Un disparo que sale despues de su fecha queda marcado, en la tarea y en la bitacora */
  M.marcarTardio = function (p, d) {
    var t = p.tareaId && M.tarea(p.tareaId), e = M.enc(p.encId); if (!t) { return; }
    t.tardio = M.iso(d);
    var pre = p.flujo + ' disparado: tarea ' + t.codigo, b = (e.bitacora || []).filter(function (x) { return x.t.indexOf(pre) === 0; })[0];
    if (b && b.t.indexOf('Sali\u00f3 tarde') < 0) { b.t += '. Sali\u00f3 tarde: le tocaba el ' + M.fd(d); }
  };

  /* ---------------- El guarda del tablero y de la tarea (PtGuarda) ---------------- */
  function paraColumna(e, col) {
    var a = col >= 3 ? M.arrMotivo(e) : null;
    return (col >= 2 ? faltaCliente(e) : null) || (a ? 'Compuerta C-ARR: ' + a : null) || (col >= 6 && !emitida(e) ? 'Compuerta C-EMI: falta la aprobaci\u00f3n del socio' : null);
  }
  M.moverTarea = function (t, col) {
    var e = M.enc(t.encId), cur = M.colDe(t);
    if (col === cur) { return true; }
    if (M.ME.cara === 'cliente') { M.toast('El cliente no mueve tareas del tablero'); return false; }
    /* Sin flujo en marcha (terminado o cancelado) la tarjeta es una tarea mas del tablero */
    if (!enMarcha(t)) { t.colLibre = col; M.persist(); return true; }
    var m = (col > cur && t.obl !== 'CBC' ? paraColumna(e, col) : null) || MUEVE;
    M.toast(m); M.log(e, 'Intento bloqueado de mover ' + t.codigo + ' a ' + M.COLUMNAS[col] + ': ' + m); M.persist();
    return false;
  };
  /* Devuelve { ok } o { m: motivo } o { pide: texto }. "que" es completar, devuelto o reabrir; "s" es el paso sobre el que se actua. */
  function guarda(t, que, s) {
    var e = M.enc(t.encId), no = function (m, anota) { if (anota) { M.log(e, 'Intento bloqueado de completar "' + s.n + '" en ' + t.codigo + ': ' + m); M.persist(); } return { m: m }; };
    if (t.cancelada) { return no(e.alcance && e.alcance[t.obl] && ((e.oblEstado || {})[t.obl] || {}).estado !== 'No aplica' ? 'El encargo fue cancelado: la tarea solo se puede cerrar' : 'La obligaci\u00f3n ya no aplica a este encargo: la tarea solo se puede cerrar'); }
    if (e.lateral && e.lateral.estado === 'Suspendido') { return no('El encargo est\u00e1 suspendido'); }
    if (t.obl === 'CBC' && s.id !== 'Presentar') { return { ok: true }; }
    var em = emitida(e), antes = s.id === 'Insumos' || s.id === 'C_ARR';
    if (que === 'reabrir') { return em ? no(EMITIDA) : antes && e.arrPor ? no(REVIERTA) : { ok: true }; }
    if (que === 'devuelto') { return { pide: 'Escriba el motivo de la devoluci\u00f3n: queda en la tarea' }; }
    if (s.id === 'Presentar') { return lista(e, t.obl) ? { ok: true } : no('Falta el acuse: lo carga el cliente en su portal despu\u00e9s de presentar ante la DIAN', true); }
    var m = null, a;
    if (s.id === 'Insumos') { m = completos(e) ? null : faltaCliente(e) || M.arrFalta(e) + '. Rev\u00edselos en la ficha del encargo'; }
    else if (t.obl === 'IM') { m = amOk(e) ? null : 'Compuerta C-AM: falta la aprobaci\u00f3n del socio a los insumos del grupo. Se decide en Maestro y pa\u00eds por pa\u00eds, en la ficha del encargo'; }
    else { a = M.arrMotivo(e); m = a ? 'Compuerta C-ARR: ' + a + (s.id === 'C_ARR' && completos(e) ? '. Se aprueba en la ficha del encargo' : '') : null; }
    if (!m && !em) {
      if (s.id === 'C_EMI') { m = 'Compuerta C-EMI: falta la aprobaci\u00f3n del socio. Se decide en Calidad y emisi\u00f3n, en la ficha del encargo'; }
      else if (s.id === 'Formato' && !(e.paquete && e.paquete.estado === 'Generado')) { m = 'Falta generar el paquete 1125 en la Matriz de operaciones'; }
      else if (s.id === 'Documento' && t.obl === 'IL' && !M.oblDocumentada(e, 'IL')) { m = 'El informe local no ha llegado a Candidato (RN-PT-86)'; }
      else if (s.id === 'Documento' && t.obl === 'IM' && !M.oblDocumentada(e, 'IM')) { m = 'El informe maestro no ha llegado a Candidato (RN-PT-86)'; }
    }
    return m ? no(m, true) : { ok: true };
  }
  M.flujoGuarda = guarda;

  /* ---------------- La tarea: boton fijo al encargo y acciones del paso ---------------- */
  function tAct() { return M.tarea(M.TM.tid); }
  function pintar(e) { M.persist(); M.refreshAll(); M.renderTarea(); if (F.e && F.e.id === e.id) { F.noMover = true; try { M.refreshFicha(); } finally { F.noMover = false; } } }
  M.tmAcciones = function (t) {
    var e = M.enc(t.encId), s = pasoDe(t), f6 = t.obl === 'IM' || t.obl === 'CBC';
    var x = '<button class="btn btn-sm" data-act="tmEnc" data-id="' + e.id + '" id="tm-enc" title="Abre los formularios en la ficha del encargo">' + I('form') + h(e.codigo) + ' \u00b7 ' + (f6 ? 'Formulario F6' : 'Formularios') + '</button>';
    if (M.ME.cara === 'cliente' || t.hecho) { return x; }
    x += s.gate ? '<button class="btn btn-sm btn-primary" data-act="tmCompletar" id="tm-aprobado">' + I('check') + 'Aprobado</button><button class="btn btn-sm" data-act="tmDevuelto" id="tm-devuelto">' + I('chevl') + 'Devuelto</button>'
      : '<button class="btn btn-sm btn-primary" data-act="tmCompletar" id="tm-completar">' + I('check') + 'Completar paso</button>';
    if (t.paso > 0) { x += '<button class="btn btn-sm" data-act="tmReabrir" id="tm-reabrir" title="Vuelve este paso a pendiente. Disponible mientras no se haya cerrado un paso posterior.">' + I('history') + 'Reabrir actividad</button>'; }
    return x;
  };
  ACT.tmEnc = function (el) {
    var t = tAct(), f6 = t && (t.obl === 'IM' || t.obl === 'CBC');
    M.closeModal(); M.openEnc(el.getAttribute('data-id'), 'formularios');
    if (f6 && M.formAbrir && M.enc(el.getAttribute('data-id')).forms && M.enc(el.getAttribute('data-id')).forms.F6 && M.enc(el.getAttribute('data-id')).forms.F6.estado !== 'No aplica') { M.formAbrir('F6'); }
    return true;
  };
  ACT.tmCompletar = function () {
    var t = tAct(), e = M.enc(t.encId), s = pasoDe(t), g = guarda(t, 'completar', s);
    F.tmMsg = g.m || '';
    if (!g.ok) { M.toast(g.m); return false; }
    nota(t, (s.gate ? 'Aprobado' : 'Completado') + ' por ' + M.ME.nombre + ': ' + s.n);
    if (s.id === 'Presentar') { t.hecho = true; } else { t.paso++; }
    pintar(e); M.toast(t.hecho ? 'Flujo terminado: la tarea ' + t.codigo + ' queda cerrada' : 'Paso completado: sigue "' + pasoDe(t).n + '"'); return true;
  };
  ACT.tmDevuelto = function () {
    var t = tAct(), s = pasoDe(t), g = guarda(t, 'devuelto', s);
    F.tmMsg = g.m || '';
    if (g.m) { M.toast(g.m); return false; }
    M.ptMotivo('Devolver a: ' + h(M.FLUJOS[t.flujo].pasos[idxDe(t, s.dev)].n), g.pide, 'Devolver', 'tmDevueltoOk');
    return true;
  };
  ACT.tmDevueltoOk = function () {
    var t = tAct(), e = M.enc(t.encId), s = pasoDe(t), m = M.ptMotivoVal(null, 'Escriba el motivo de la devoluci\u00f3n: queda en la tarea'); if (!m) { return false; }
    var k = idxDe(t, s.dev), a = M.FLUJOS[t.flujo].pasos[k];
    t.devuelta = { motivo: m, f: M.iso(M.TODAY), u: M.ME.id, de: s.n, a: a.n };
    nota(t, 'Devuelto por ' + M.ME.nombre + ' a "' + a.n + '": ' + m); t.paso = k;
    M.closeModal(); pintar(e); M.toast(t.codigo + ' devuelta a "' + a.n + '"'); return true;
  };
  ACT.tmReabrir = function () {
    var t = tAct(), e = M.enc(t.encId); if (!t || t.paso < 1) { return false; }
    var s = M.FLUJOS[t.flujo].pasos[t.paso - 1], g = guarda(t, 'reabrir', s);
    F.tmMsg = g.m || '';
    if (!g.ok) { M.toast(g.m); return false; }
    nota(t, 'Reabierto por ' + M.ME.nombre + ': ' + s.n); t.paso--;
    pintar(e); M.toast('Paso reabierto: "' + s.n + '" vuelve a pendiente'); return true;
  };
  /* Archivar: con el flujo en marcha no se puede; la tarea se cierra con el flujo o con la cancelacion del encargo */
  M.novArchBtn = function (t) { return t.archivada || M.ME.cara === 'cliente' ? '' : '<button class="btn btn-sm" data-act="novArch" data-tid="' + t.id + '" id="nv-arch">Archivar</button>'; };
  ACT.novArch = function (el) {
    F.archTid = el.getAttribute('data-tid');
    M.modal('<div class="modal-head"><h3>\u00bfArchivar la tarea?</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><p class="muted" style="margin:0;font-size:13px">La tarea sale del tablero. No se borra: se puede restaurar.</p></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">No</button><button class="btn btn-primary" data-act="novArchOk" id="arch-si">S\u00ed, archivar</button></div>', 'sm');
    return true;
  };
  ACT.novArchOk = function () {
    var t = M.tarea(F.archTid), e = M.enc(t.encId);
    M.closeModal();
    if (enMarcha(t)) { F.tmMsg = SIGUE; M.toast(SIGUE); return false; }
    t.archivada = { u: M.ME.id, f: M.iso(M.TODAY) }; M.log(e, 'Tarea ' + t.codigo + ' del flujo ' + t.flujo + ' archivada por ' + M.ME.nombre + ' (no se borra)');
    M.persist(); M.closeModal(); M.refreshAll(); return true;
  };

  /* ---------------- Tarea de RUT e IFE (RN-PT-23): una tarea del gerente, sin flujo ---------------- */
  M.rutTareas = function () { return M.encVisibles().filter(function (e) { return e.ifeTarea && !e.ifeTarea.hecho; }); };
  M.rutCards = function () {
    return M.ME.cara === 'cliente' ? '' : M.rutTareas().map(function (e) {
      var t = e.ifeTarea, u = M.user(t.resp);
      return '<div class="kb-card" data-act="openRut" data-id="' + e.id + '" data-rut="' + e.id + '"><div class="sk-t"><span>' + h(e.codigo + ' \u00b7 ' + t.titulo) + '</span><span class="dots">\u22ef</span></div><div class="sk-d">Vence el ' + fdIso(t.vence) + '</div><div class="sk-f"><span class="sk-code">' + t.codigo + '</span><span class="pill t-slate" style="font-size:10px">RUT e IFE</span></div><div class="sk-who"><span>Asignado a</span><span class="sp"></span><b style="color:var(--ink-2)">' + h(u ? u.nombre : 'Sin asignar') + '</b></div></div>';
    }).join('');
  };
  ACT.openRut = function (el) { M.openRut(el.getAttribute('data-id')); return true; };
  M.openRut = function (encId) {
    var e = M.enc(encId), t = e && e.ifeTarea; if (!t) { return false; }
    var u = M.user(t.resp), mia = M.ME.id === t.resp;
    F.rutEnc = encId;
    M.modal('<div id="rut-tm"><div class="sys-tm-h"><span class="crumb">ECOREX / Actividades / <b>' + t.codigo + '</b></span><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="sys-tm-b">' +
      '<div class="sys-card"><h3 id="rut-titulo">' + h(e.codigo + ' \u00b7 ' + t.titulo) + '</h3><p class="muted" id="rut-desc" style="font-size:13px;margin:6px 0 10px">' + h(M.opcion(e.ag, 'DiasRutIfe') + ' d\u00edas h\u00e1biles antes de presentar (RN-PT-23): el RUT debe estar al d\u00eda y el instrumento de firma electr\u00f3nica del representante, vigente. La declaraci\u00f3n vence el ' + fdIso(t.vence) + '.') + '</p>' +
      '<div class="kv"><div><div class="k">Encargado</div><div class="v" id="rut-resp">' + h(u ? u.nombre : 'Sin asignar') + '</div></div><div><div class="k">Concepto</div><div class="v">' + M.CONCEPTOS.RUT + ' \u00b7 Verificar RUT e IFE del representante</div></div><div><div class="k">Tablero</div><div class="v">' + M.TABLERO.codigo + ' \u00b7 ' + h(M.TABLERO.nombre) + '</div></div><div><div class="k">Estado</div><div class="v">' + (t.hecho ? 'Cerrada' : 'Abierta') + '</div></div></div>' +
      '<div class="sys-acts" style="margin-top:12px"><button class="btn btn-sm" data-act="rutEnc" id="rut-enc">' + I('briefcase') + 'Encargo ' + h(e.codigo) + '</button><span class="sp"></span>' + (!t.hecho && mia ? '<button class="btn btn-sm btn-primary" data-act="rutOk" id="rut-ok">' + I('check') + 'Cerrar la tarea</button>' : '') + '</div></div></div></div>', 'sys-tm');
    return true;
  };
  ACT.rutEnc = function () { var id = F.rutEnc; M.closeModal(); M.openEnc(id, 'resumen'); return true; };
  ACT.rutOk = function () {
    var e = M.enc(F.rutEnc), t = e.ifeTarea; if (M.ME.id !== t.resp) { M.toast('La tarea es de ' + M.user(t.resp).nombre); return false; }
    t.hecho = true; t.cerro = { u: M.ME.id, f: M.iso(M.TODAY) }; M.persist(); M.closeModal(); M.refreshAll(); if (F.e) { M.refreshFicha(); }
    M.toast('Tarea ' + t.codigo + ' cerrada'); return true;
  };
  /* La crea el proceso diario desde el hito (dias habiles antes del vencimiento de la declaracion) y hasta el vencimiento */
  M.rutRevisar = function () {
    var out = [];
    M.ENCARGOS.forEach(function (e) {
      if (e.ifeTarea || e.presentado || e.lateral || e.borrador || !e.alcance || !e.alcance.DI || !e.vence || (M.encSoloLectura && M.encSoloLectura(e))) { return; }
      var hito = M.novIfeFecha(e); if (M.TODAY < hito || M.TODAY > e.vence) { return; }
      var dias = M.opcion(e.ag, 'DiasRutIfe'), cod = M.tareaSig();
      e.ifeTarea = { codigo: cod, titulo: 'Verificar RUT e IFE del representante', resp: e.gerenteId || 'u-ger', creada: M.iso(M.TODAY), vence: M.iso(e.vence), hecho: false };
      M.log(e, 'Tarea ' + cod + ': verificar RUT e IFE del representante, ' + dias + ' d\u00edas h\u00e1biles antes del vencimiento (RN-PT-23)');
      out.push(e.codigo + ': tarea de RUT e IFE');
    });
    return out;
  };

  /* ---------------- Programador de flujos ---------------- */
  function prog(id) { return M.PROGS.filter(function (x) { return x.id === id; })[0]; }
  function gestiona() { return M.ME.rol === 'T-GER' || M.ME.rol === 'T-SOC'; }
  function soloLectura(e) { return ['Entregado', 'Cerrado', 'Archivado'].indexOf(M.encEstado(e)) >= 0; }
  function enCurso(e) { return ['Activo', 'En recolecci\u00f3n', 'En validaci\u00f3n', 'Arranque aprobado', 'En elaboraci\u00f3n', 'En revisi\u00f3n de calidad', 'Emisi\u00f3n aprobada'].indexOf(M.encEstado(e)) >= 0; }
  M.encEnCurso = enCurso;
  M.progGestiona = gestiona;
  var TONO = { Programada: 't-violet', Pausada: 't-slate', Disparada: 't-blue', Cumplida: 't-green', 'Por revisar': 't-amber', Omitida: 't-slate' };
  /* Estado de la programacion, derivado como en el real */
  M.progEstado = function (p) {
    var t = p.tareaId && M.tarea(p.tareaId), e = M.enc(p.encId);
    if (t) { return t.hecho || t.cancelada ? 'Cumplida' : 'Disparada'; }
    if (p.estado === 'Omitida') { return 'Omitida'; }
    if (e && soloLectura(e)) { return 'Cumplida'; }
    if (p.estado === 'Por revisar') { return 'Por revisar'; }
    return p.activa ? 'Programada' : 'Pausada';
  };
  M.progTocaba = function (p) { var t = p.tareaId && M.tarea(p.tareaId); return t && t.tardio ? t.tardio : null; };
  M.progPill = function (p, id) { var s = M.progEstado(p); return '<span class="pill ' + TONO[s] + '"' + (id ? ' id="' + id + '"' : '') + ' data-pgest="' + s + '"><i class="d"></i>' + s + '</span>'; };
  M.progResp = function (p) { var u = p.responsableId && M.user(p.responsableId); return u ? u.nombre : 'Sin asignar'; };
  /* Pasos del flujo en texto (PtPasos): el actual y los cerrados segun la tarea */
  M.pasosHtml = function (p, id) {
    var t = p.tareaId && M.tarea(p.tareaId);
    return '<div class="step-chain"' + (id ? ' id="' + id + '"' : '') + '>' + M.FLUJOS[p.flujo].pasos.map(function (s, i) { var c = !t ? '' : t.hecho || i < t.paso ? 'done' : i === t.paso ? 'cur' : ''; return (i ? '<i>\u203a</i>' : '') + '<span' + (c ? ' class="' + c + '"' : '') + '>' + (s.gate ? '\u25c6 ' : '') + h(s.n) + '</span>'; }).join('') + '</div>';
  };
  function pgError(m) { var el = M.$('#pg-error'); if (el) { el.textContent = m; el.style.display = ''; } F.pgMsg = m; M.toast(m); return false; }
  ACT.openProg = function (el) {
    var p = prog(el.getAttribute('data-id') || el.getAttribute('data-prog')), e = M.enc(p.encId), t = p.tareaId && M.tarea(p.tareaId), est = M.progEstado(p), edita = gestiona() && !soloLectura(e), toc = M.progTocaba(p);
    F.pg = p.id;
    var body = '<div class="note red" id="pg-error" style="display:none;margin-bottom:10px"></div><div class="kv"><div><div class="k">Encargo</div><div class="v">' + e.codigo + ' \u00b7 ' + h(M.cliente(e.clienteId).nombre) + '</div></div><div><div class="k">Obligaci\u00f3n</div><div class="v">' + M.OBL_TXT[p.obl] + '</div></div><div><div class="k">Vence</div><div class="v">' + fdIso(p.vence) + '</div></div><div><div class="k">Dispara</div><div class="v" id="pg-dispara">' + M.fd(M.disparoDe(p)) + '</div></div>' +
      '<div><div class="k">Estado</div><div class="v">' + M.progPill(p, 'pg-estado') + (toc ? '<span class="src"> sali\u00f3 tarde: le tocaba el ' + fdIso(toc) + '</span>' : '') + '</div></div><div><div class="k">Tarea</div><div class="v">' + (t ? '<a class="code" id="pg-tarea" data-act="openTarea" data-tid="' + t.id + '" style="cursor:pointer">' + t.codigo + '</a>' : 'A\u00fan no se crea') + '</div></div></div>';
    if (est === 'Por revisar') { body += '<div class="note amber" id="pg-revisar" style="margin-top:12px">' + I('alert') + '<div>Este flujo debi\u00f3 salir el ' + M.fd(M.disparoDe(p)) + ' y el encargo ya pas\u00f3 su primera etapa. Om\u00edtalo con un motivo, o disp\u00e1relo si el trabajo todav\u00eda hace falta.</div></div>'; }
    if (p.omitMotivo) { body += '<div class="src-box" id="pg-omitida" style="margin-top:12px">Omitida: ' + h(p.omitMotivo) + '</div>'; }
    body += '<div class="fx" style="margin-top:14px"><div class="fld w3"><label for="pg-dias">D\u00edas antes</label><input class="in" type="number" min="0" max="365" id="pg-dias" value="' + p.diasAntes + '"' + (!edita || t ? ' disabled' : '') + '></div><div class="fld w3"><label for="pg-resp">Responsable</label><select class="in" id="pg-resp"' + (!edita ? ' disabled' : '') + '><option value="">Sin asignar</option>' + M.USERS.filter(function (u) { return u.cara === 'firma' && M.conRolPt(u) && !u.extra; }).map(function (u) { return '<option value="' + u.id + '"' + (u.id === p.responsableId ? ' selected' : '') + '>' + h(u.nombre) + ' \u00b7 ' + h(M.rolReal(u)) + '</option>'; }).join('') + '</select></div></div>';
    body += '<h5 style="margin:16px 0 8px">Pasos del flujo ' + p.flujo + '</h5>' + (M.kitOk() ? M.pasosHtml(p, 'pg-pasos') : '<div class="note amber">' + I('alert') + '<div>Los flujos de Precios de Transferencia a\u00fan no est\u00e1n instalados.</div></div>');
    var foot = '';
    if (edita && !t && est !== 'Omitida') {
      foot += '<button class="btn btn-sm" data-act="dispararProg" data-id="' + p.id + '" id="pg-disparar"' + (!p.activa || e.borrador ? ' disabled title="' + (e.borrador ? 'Active primero el encargo' : 'Est\u00e1 en pausa: rean\u00fadela primero') + '"' : '') + '>' + I('zap') + 'Disparar ahora</button>';
      foot += est === 'Por revisar' ? '<button class="btn btn-sm" data-act="progOmitir" data-id="' + p.id + '" id="pg-omitir">Omitir</button>' : '<button class="btn btn-sm" data-act="progPausar" data-id="' + p.id + '" id="pg-activa">' + I(p.activa ? 'pause' : 'play') + (p.activa ? 'Pausar' : 'Reanudar') + '</button>';
    }
    foot += '<span class="sp"></span><button class="btn btn-sm" data-act="closeModal">Cerrar</button>' + (edita ? '<button class="btn btn-sm btn-primary" data-act="saveProg" data-id="' + p.id + '" id="pg-ok">Guardar</button>' : '');
    M.modal('<div class="modal-head"><h3>Programaci\u00f3n ' + p.flujo + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot">' + foot + '</div>', 'md');
    return true;
  };
  function hecho(e, m) { M.closeModal(); M.persist(); M.refreshAll(); if (F.e && F.e.id === e.id) { M.refreshFicha(); } F.pgMsg = m; M.toast(m); return true; }
  ACT.saveProg = function (el) {
    var p = prog(el.getAttribute('data-id')), e = M.enc(p.encId), raw = (M.$('#pg-dias') || {}).value, d = +raw, r = (M.$('#pg-resp') || {}).value || null, t = p.tareaId && M.tarea(p.tareaId);
    if (!gestiona()) { return pgError(SOLO); }
    if (raw === '' || raw == null || isNaN(d) || d < 0 || d > 365 || d !== Math.round(d)) { return pgError('Los d\u00edas antes del vencimiento van de 0 a 365'); }
    if (r && !(M.user(r) && M.conRolPt(M.user(r)))) { return pgError('El responsable debe tener un rol de Precios de Transferencia'); }
    if (t && d !== p.diasAntes) { return pgError('El flujo ya sali\u00f3 (tarea ' + t.codigo + '): los d\u00edas ya no cambian nada'); }
    p.diasAntes = d; p.responsableId = r; if (t) { t.responsableId = r; }
    var m = 'Programaci\u00f3n ' + p.flujo + ': dispara el ' + M.fd(M.disparoDe(p)) + ', ' + d + ' d\u00eda(s) antes; responsable ' + (r ? M.user(r).nombre : 'sin asignar');
    M.log(e, m); return hecho(e, m);
  };
  ACT.dispararProg = function (el) {
    var p = prog(el.getAttribute('data-id')), e = M.enc(p.encId), est = M.encEstado(e);
    if (!gestiona()) { return pgError('Solo el gerente o el socio disparan un flujo. Usuario actual: ' + M.rolReal()); }
    if (!M.kitOk()) { return pgError(FALTAN); }
    if (e.borrador) { return pgError('El encargo est\u00e1 en Borrador: act\u00edvelo primero'); }
    if (!enCurso(e)) { return pgError('El encargo est\u00e1 ' + est + ': no se disparan flujos'); }
    if (p.estado === 'Omitida') { return pgError('La programaci\u00f3n fue omitida'); }
    if (p.tareaId) { return pgError('Ya fue disparada: tarea ' + M.tarea(p.tareaId).codigo); }
    if (!p.activa) { return pgError('La programaci\u00f3n est\u00e1 pausada'); }
    var d = M.disparoDe(p), tarde = d < M.TODAY;
    p.estado = 'Programada';
    var t = M.disparar(p, true); if (tarde) { M.marcarTardio(p, d); }
    return hecho(e, p.flujo + ' disparado: tarea ' + t.codigo + ' creada en el tablero');
  };
  ACT.progPausar = function (el) {
    var p = prog(el.getAttribute('data-id')), e = M.enc(p.encId);
    if (!gestiona()) { return pgError(SOLO); }
    if (p.tareaId) { return pgError('El flujo ya sali\u00f3: tarea ' + M.tarea(p.tareaId).codigo); }
    p.activa = !p.activa;
    var m = 'Programaci\u00f3n ' + p.flujo + (p.activa ? ' reanudada' : ' pausada');
    M.log(e, m); return hecho(e, m);
  };
  ACT.toggleProg = ACT.progPausar;
  ACT.progOmitir = function (el) {
    var p = prog(el.getAttribute('data-id')), e = M.enc(p.encId);
    if (!gestiona()) { return pgError(SOLO); }
    F.pg = p.id;
    M.ptMotivo('Omitir el disparo', p.flujo + ' de ' + e.codigo + ' no crear\u00e1 tarea. El motivo queda en la bit\u00e1cora.', 'Omitir', 'progOmitirOk');
    return true;
  };
  ACT.progOmitirOk = function () {
    var p = prog(F.pg), e = M.enc(p.encId);
    if (!gestiona()) { return M.ptMotivoErr(SOLO); }
    var m = M.ptMotivoVal(null, 'Escriba el motivo de la omisi\u00f3n'); if (!m) { return false; }
    if (p.estado !== 'Por revisar' || p.tareaId) { return M.ptMotivoErr('Solo se omite un disparo atrasado que est\u00e1 por revisar'); }
    p.estado = 'Omitida'; p.omitMotivo = m;
    var txt = 'Disparo de ' + p.flujo + ' omitido. Motivo: ' + m;
    M.log(e, txt); M.closeModal(); return hecho(e, txt);
  };
  ['saveProg', 'dispararProg', 'progPausar', 'toggleProg', 'progOmitir', 'progOmitirOk', 'workerRun', 'kitInstalar', 'novArch', 'novArchOk', 'fActivar', 'actOk'].forEach(function (k) { if (M.ROL_PROPIO) { M.ROL_PROPIO[k] = 1; } });

  /* "Revisar vencidas ahora": el proceso diario de hoy, sin mover el reloj. El reloj de la maqueta corre el mismo proceso. */
  var av9 = M.avanzarDias;
  M.avanzarDias = function (n) {
    var rut0 = M.ENCARGOS.filter(function (e) { return e.ifeTarea; }).length;
    F.rgRecL = [];
    var disp = av9(n), r = { disp: [], rev: [], avisos: [] };
    disp.forEach(function (p) { var toc = M.progTocaba(p); r.disp.push(p.flujo + ' ' + M.enc(p.encId).codigo + (toc ? ' (tard\u00edo, le tocaba el ' + fdIso(toc) + ')' : '')); });
    (F.nvOmit || []).forEach(function (id) { var p = prog(id); if (p) { r.rev.push(p.flujo + ' ' + M.enc(p.encId).codigo); } });
    r.avisos = (F.rgRecL || []).concat(F.rutHechos || []).concat((F.limVenc || []).map(function (c) { return c + ': venci\u00f3 la fecha l\u00edmite de insumos'; })).concat((F.calArch || []).map(function (e) { return (e.codigo || e) + ' archivado'; }));
    F.proc = r; F.rutNuevas = M.ENCARGOS.filter(function (e) { return e.ifeTarea; }).length - rut0;
    return disp;
  };
  M.procTexto = function (r) {
    var x = [];
    if (r.disp.length) { x.push(r.disp.length + ' flujo(s) disparado(s): ' + r.disp.join(', ')); }
    if (r.rev.length) { x.push(r.rev.length + ' por revisar: ' + r.rev.join(', ')); }
    if (r.avisos.length) { x.push(r.avisos.length + ' aviso(s): ' + r.avisos.join(', ')); }
    return x.length ? 'Proceso diario: ' + x.join('. ') : 'Proceso diario: nada pendiente';
  };
  ACT.workerRun = function () {
    if (!gestiona()) { F.procMsg = 'Solo el gerente o el socio corren el proceso diario'; M.toast(F.procMsg); return false; }
    if (!M.kitOk()) { F.procMsg = FALTAN; M.toast(FALTAN); return false; }
    F.procSilencio = true; try { F.procDisp = M.avanzarDias(0); } finally { F.procSilencio = false; }
    F.procMsg = M.procTexto(F.proc); M.toast(F.procMsg); return true;
  };
  ACT.kitInstalar = function () {
    if (!(M.ME.adminEmpresa || M.ME.rol === 'T-SOC')) { F.kitMsg = 'Los flujos los instala un administrador de la empresa o el socio'; M.toast(F.kitMsg); return false; }
    F.kitMsg = M.kitOk() ? 'Los flujos ya estaban instalados' : 'Instalados el tablero Precios de Transferencia, 4 flujos y sus conceptos';
    M.KIT = true; M.persist(); M.refreshAll(); M.toast(F.kitMsg); return true;
  };
  /* Cabecera del Programador: el boton del proceso diario o el aviso de que faltan los flujos */
  M.progCabecera = function () {
    var box = M.$('#p-cab'); if (!box) { return; }
    var puede = M.ME.adminEmpresa || M.ME.rol === 'T-SOC';
    box.innerHTML = !M.kitOk()
      ? '<div class="note amber" id="p-instalar" style="margin-bottom:12px">' + I('alert') + '<div><b>Faltan los flujos.</b> Para activar encargos la empresa necesita el tablero, los cuatro flujos, sus conceptos y los cargos. Se crean una vez y despu\u00e9s se ajustan en sus propias pantallas.</div>' + (puede ? '<button class="btn btn-sm btn-primary" data-act="kitInstalar" id="p-instalar-ok" style="margin-left:auto;align-self:center;white-space:nowrap">Instalar los flujos</button>' : '<span class="muted" style="margin-left:auto;align-self:center;white-space:nowrap">Los instala un administrador o el socio.</span>') + '</div>'
      : gestiona() ? '<div style="display:flex;justify-content:flex-end;margin-bottom:10px"><button class="btn btn-sm" data-act="workerRun" id="p-worker">' + I('play') + 'Revisar vencidas ahora</button></div>' : '';
  };

  /* ---------------- Ficha del encargo: pestana Flujos y tareas (PtFicha) ---------------- */
  M.avisosDe = function (e) {
    var out = [], p = L.param(e.ag), rec = e.recordatorios || {};
    if (!e.vence || e.borrador || !e.alcance || !(e.alcance.DI || e.alcance.IL)) { return out; }
    ((p && p.recordatorios) || [7, 3, 1]).forEach(function (d) { var f = M.addDays(e.vence, -d); out.push({ k: 'rec-' + d, n: 'Recordatorio ' + d + ' d\u00eda(s) antes', f: f, est: rec[d] ? 'Enviado' : f <= M.TODAY ? 'Fecha pasada' : 'Pendiente' }); });
    if (e.alcance.DI) { var hito = M.novIfeFecha(e), t = e.ifeTarea; out.push({ k: 'rut', n: 'Verificar RUT e IFE del representante', f: hito, est: t ? 'Enviado' : e.vence < M.TODAY ? 'Fecha pasada' : 'Pendiente', tarea: t }); }
    return out.sort(function (a, b) { return a.f - b.f; });
  };
  M.flujosTabHtml = function (e) {
    var ps = M.PROGS.filter(function (x) { return x.encId === e.id; }), lim = M.limDe && M.limDe(e), firma = M.ME.cara === 'firma';
    var html = '<div class="sec" id="fm-flujos"><div class="sec-h">' + I('repeat') + '<h5>Flujos y tareas</h5><span class="sp"></span>' + (lim ? '<span class="muted" style="font-size:12px">Fecha l\u00edmite de insumos: <b id="fm-lim">' + M.fd(lim) + '</b></span>' : '') + '</div>';
    if (e.borrador) { html += '<div class="note amber" style="margin-bottom:10px">' + I('alert') + '<div>El encargo est\u00e1 en Borrador: ning\u00fan flujo sale hasta que se active.</div></div>'; }
    html += ps.length ? ps.map(function (p) {
      var t = p.tareaId && M.tarea(p.tareaId), toc = M.progTocaba(p), est = M.progEstado(p);
      return '<div class="pt-flujo" data-obl="' + p.obl + '"><div class="pt-flujo-h"><b>' + h(M.OBL_TXT[p.obl]) + '</b><span class="code">' + p.flujo + '</span>' + M.progPill(p) + (toc ? '<span class="src">sali\u00f3 tarde: le tocaba el ' + fdIso(toc) + '</span>' : '') + '<span class="sp"></span>' +
        (t && firma ? '<button class="btn btn-sm" data-act="openTarea" data-tid="' + t.id + '" data-tarea="' + t.codigo + '">' + I('board') + 'Abrir la tarea ' + t.codigo + '</button>' : '') + (firma ? '<button class="btn btn-sm" data-act="openProg" data-id="' + p.id + '" data-prog="' + p.id + '">' + I('repeat') + 'Programaci\u00f3n</button>' : '') + '</div>' +
        '<div class="pt-flujo-b">' + (t ? M.pasosHtml(p) : est === 'Omitida' ? '<span class="muted">Omitida: ' + h(p.omitMotivo || '') + '</span>' : '<span class="muted">Dispara el ' + M.fd(M.disparoDe(p)) + ', ' + p.diasAntes + ' d\u00eda(s) antes del vencimiento \u00b7 Responsable: ' + h(M.progResp(p)) + '</span>') + '</div></div>';
    }).join('') : '<div class="muted" style="font-size:12.5px">Sin programaciones: ninguna obligaci\u00f3n aplica.</div>';
    html += '<div class="src-box">Cada fecha sale del vencimiento menos los d\u00edas indicados: si el vencimiento cambia, la programaci\u00f3n y la tarea lo siguen. La tarjeta la mueve el flujo a medida que se cierran los pasos.</div></div>';
    var av = M.avisosDe(e), TP = { Enviado: 't-green', Pendiente: 't-violet', 'Fecha pasada': 't-slate' };
    if (av.length) {
      html += '<div class="sec" id="rg-24" style="margin-top:12px"><div class="sec-h">' + I('bell') + '<h5>Recordatorios (RN-PT-24) y RUT e IFE (RN-PT-23)</h5></div><table class="rg-tbl" style="width:100%"><thead><tr><th>Aviso</th><th>Fecha</th><th>Estado</th></tr></thead><tbody>' +
        av.map(function (a) { return '<tr data-aviso="' + a.k + '"><td>' + h(a.n) + '</td><td>' + M.fd(a.f) + '</td><td><span class="pill ' + TP[a.est] + '" id="rg-24-' + a.k + '" data-est="' + a.est + '">' + a.est + '</span>' + (a.tarea && firma ? ' <a class="code" data-act="openRut" data-id="' + e.id + '" id="rg-24-tarea" style="cursor:pointer">' + a.tarea.codigo + '</a>' : '') + '</td></tr>'; }).join('') +
        '</tbody></table><div class="src-box">Los d\u00edas de aviso son par\u00e1metro del a\u00f1o. Llegan al gerente y al documentador como notificaci\u00f3n.</div></div>';
    }
    return html;
  };

  /* ---------------- Calendario de la firma: Hoy, "+N mas" y aviso de parametros en borrador ---------------- */
  var CALX = {};
  var pl0 = M.renderPlan;
  M.renderPlan = function () {
    pl0();
    var box = M.$('#tab-plan'), hb = box && box.querySelector('.cal-h b'); if (!hb) { return; }
    var parts = hb.textContent.trim().split(' '), mi = M.MESES_L.indexOf(parts[0]), y = +parts[1];
    var cab = hb.parentNode, nav = cab.querySelectorAll('[data-act="calNav"]');
    if (nav[0]) { nav[0].id = 'cal-ant'; } if (nav[1]) { nav[1].id = 'cal-sig'; nav[1].insertAdjacentHTML('afterend', '<button class="btn btn-sm" data-act="calHoy" id="cal-hoy">Hoy</button>'); }
    hb.id = 'cal-mes';
    Array.prototype.slice.call(cab.querySelectorAll('.pill')).forEach(function (x) { x.remove(); });
    cab.insertAdjacentHTML('beforeend', '<span class="pill t-blue">Vencimiento</span><span class="pill t-violet">CbC</span><span class="pill t-amber">Disparo</span><span class="pill t-slate">Aviso</span><span class="pill t-rose">Vencido o festivo</span>');
    if (mi < 0 || !y) { return; }
    var first = new Date(y, mi, 1), start = M.addDays(first, -((first.getDay() + 6) % 7));
    Array.prototype.slice.call(box.querySelectorAll('.cal-d')).forEach(function (c, i) {
      var k = M.iso(M.addDays(start, i)), evs = c.querySelectorAll('.cal-ev'), old = c.querySelector('.cal-more'); if (old) { old.remove(); }
      if (evs.length <= 3) { return; }
      var abierto = !!CALX[k];
      Array.prototype.slice.call(evs).forEach(function (x, j) { if (j >= 3 && !abierto) { x.style.display = 'none'; } });
      c.insertAdjacentHTML('beforeend', '<button class="cal-more" data-act="calMas" data-k="' + k + '">' + (abierto ? 'ver menos' : '+' + (evs.length - 3) + ' m\u00e1s') + '</button>');
    });
    var ag = L.param(y - 1) ? y - 1 : 2025, pa = L.param(ag), sec = box.querySelector('.sec');
    if (sec) { sec.id = 'cal-plazos'; }
    if (sec && pa && pa.estado !== 'Aprobado') { sec.querySelector('.sec-h').insertAdjacentHTML('afterend', '<div class="note amber" id="cal-borrador" style="margin-bottom:8px">' + I('alert') + '<div>Par\u00e1metros en borrador: estas fechas pueden cambiar.</div></div>'); }
  };
  ACT.calHoy = function () { M.calGo(M.TODAY.getFullYear(), M.TODAY.getMonth()); return true; };
  ACT.calMas = function (el) { var k = el.getAttribute('data-k'); CALX[k] = !CALX[k]; M.renderPlan(); return true; };

  /* Al cargar: cada tarea queda donde el flujo la tiene segun lo ya cumplido en su encargo */
  M.ENCARGOS.forEach(function (e) { M.flujoMover(e); });
})();
