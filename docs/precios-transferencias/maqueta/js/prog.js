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
    var e = M.enc(p.encId);
    var t = { id: M.uid('tk'), codigo: M.tareaSig(), encId: e.id, obl: p.obl, flujo: p.flujo, paso: 0, responsableId: p.responsableId, creada: M.iso(M.TODAY), vence: p.vence, hecho: false, nueva: true };
    M.TAREAS.push(t); p.estado = 'Disparada'; p.tareaId = t.id;
    if (e.etapa === 'Por iniciar') { e.etapa = 'Insumos del cliente'; }
    /* El disparo solo crea la tarea: los formularios ya estan en el portal del cliente desde que se activa el encargo */
    M.log(e, p.flujo + ' disparado: tarea ' + t.codigo + ' en el tablero');
    if (!silent) { M.toast(p.flujo + ' disparado: tarea ' + t.codigo + ' creada en el tablero', 'Ver tablero', function () { M.showTab('tablero'); }); }
    M.persist();
    return t;
  };
  /* Worker diario (simulado): avanza el reloj y dispara lo que corresponda */
  /* Lo que el proceso diario hizo en un dia intermedio queda con la fecha de ese dia, no con la del dia al que salta el reloj */
  M.enFecha = function (d, fn) { if (+d === +M.TODAY) { return fn(); } var t = M.TODAY, hr = M.HORA; M.TODAY = d; if (hr != null) { M.HORA = 5 * 60; } try { return fn(); } finally { M.TODAY = t; if (hr != null) { M.HORA = Math.max(hr, 5 * 60); } } };
  M.avanzarDias = function (n) {
    var antes = M.TODAY;
    M.TODAY = M.addDays(M.TODAY, n); M.save('today', M.iso(M.TODAY));
    var disp = [];
    M.PROGS.filter(function (p) { return p.activa && p.estado === 'Programada' && !p.tareaId && M.kitOk() && M.encEnCurso(M.enc(p.encId)) && M.disparoDe(p) <= M.TODAY; })
      .sort(function (a, b) { return M.disparoDe(a) - M.disparoDe(b); })
      .forEach(function (p) { var d = M.disparoDe(p); if (d > antes && d < M.TODAY) { M.enFecha(d, function () { M.disparar(p, true); }); } else { M.disparar(p, true); } disp.push(p); });
    M.ENCARGOS.forEach(function (e) { e.diasRestantes = Math.max(0, (e.diasRestantes || 0) - Math.round(n / 3)); e.sem = L.semaforo(e); });
    M.persist(); M.refreshAll();
    if (!M.F.procSilencio) { M.toast('Proceso diario: ' + M.fd(M.TODAY) + ' \u00b7 ' + disp.length + ' flujo(s) disparado(s)'); }
    return disp;
  };
  /* Fecha de arranque de una simulaci\u00f3n (la temporada completa empieza en marzo): fija el reloj sin correr el proceso diario */
  M.fijarHoy = function (iso) { M.TODAY = M.parseIso(iso); M.save('today', iso); M.ENCARGOS.forEach(function (e) { e.sem = L.semaforo(e); }); M.persist(); M.refreshAll(); };
  /* Reloj de la maqueta (chip "Hoy" de la cabecera): adelanta dias y corre el proceso diario a la vista */
  ACT.reloj = function () {
    M.modal('<div class="modal-head"><div><h3>' + I('clock') + 'Reloj de la maqueta</h3><p>Hoy es ' + M.fd(M.TODAY) + '. Adelantar el reloj corre el proceso diario, como pasar\u00eda en el sistema real.</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div>' +
      '<div class="modal-body" id="reloj-body"><div class="fld"><label>D\u00edas a adelantar (0 = correr el proceso diario hoy)</label><input class="in" type="number" min="0" id="reloj-dias" value="1"></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="relojOk" id="reloj-ok">' + I('zap') + 'Adelantar y correr el proceso diario</button></div>', 'sm');
  };
  ACT.relojOk = function (el) {
    var v = (M.$('#reloj-dias') || {}).value, n = (v === '' || v == null) ? 1 : Math.max(0, Math.round(+v) || 0), desde = M.TODAY, disp = M.avanzarDias(n);
    M.F.relojDisp = disp;
    var bg = el.closest('.modal-bg'), body = bg && bg.querySelector('#reloj-body');
    if (body) {
      body.id = 'reloj-res';
      body.innerHTML = '<div class="src-box">Del <b>' + M.fd(desde) + '</b> al <b>' + M.fd(M.TODAY) + '</b> (' + n + ' d\u00eda' + (n === 1 ? '' : 's') + ').</div>' +
        '<h5 style="margin:12px 0 6px">El proceso diario dispar\u00f3 ' + disp.length + ' flujo(s)</h5>' +
        (disp.length ? disp.map(function (p) { return '<div class="obl-row"><span class="pill t-blue">' + h(p.flujo) + '</span><span>' + h(M.enc(p.encId).codigo + ' \u00b7 ' + M.cliente(M.enc(p.encId).clienteId).nombre) + '</span></div>'; }).join('') : '<p class="muted">Nada que disparar en esas fechas.</p>');
      /* Lo demas que hizo el proceso diario en esas fechas: recordatorios de vencimiento y la tarea de RUT e IFE */
      var hoyIso = M.iso(M.TODAY), ife = M.ENCARGOS.filter(function (e) { return e.ifeTarea && e.ifeTarea.creada === hoyIso; });
      if (M.F.rgRec) { body.innerHTML += '<div class="src-box" id="reloj-rec" style="margin-top:8px">' + M.F.rgRec + ' recordatorio(s) de vencimiento enviados al equipo y al cliente (RN-PT-24).</div>'; }
      if (n > 0 && ife.length) { body.innerHTML += '<div class="src-box" id="reloj-ife" style="margin-top:8px">Tarea del gerente creada: verificar RUT e IFE del representante, ' + M.opcion(ife[0].ag, 'DiasRutIfe') + ' d\u00edas h\u00e1biles antes del vencimiento (RN-PT-23): ' + ife.map(function (e) { return h(e.codigo); }).join(', ') + '.</div>'; }
      if (M.F.limVenc && M.F.limVenc.length) { body.innerHTML += '<div class="src-box" id="reloj-lim" style="margin-top:8px">Venci\u00f3 la fecha l\u00edmite de insumos del cliente en ' + M.F.limVenc.length + ' encargo(s): ' + M.F.limVenc.map(function (c) { return h(c); }).join(', ') + '. Aviso al cliente y al gerente (correo simulado, sin cifras).</div>'; }
      var ok = bg.querySelector('#reloj-ok'); if (ok) { ok.remove(); }
    }
  };

  /* ---------------- Tablero PT (kanban) ---------------- */
  function colDe(t) { if (t.colLibre != null && (t.hecho || t.cancelada)) { return t.colLibre; } if (t.hecho) { return 6; } var fl = M.FLUJOS[t.flujo]; return fl.pasos[Math.min(t.paso, fl.pasos.length - 1)].col; }
  M.colDe = colDe;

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
      var est = M.progEstado ? M.progEstado(p) : p.estado, fl = p.flujo.replace('FLW-PT-', '');
      if (est === 'Programada') { add(M.disparoDe(p), { t: 'Dispara ' + fl + ' \u00b7 ' + cn, c: 'var(--t-amber)', id: p.encId, k: 'disp' }); }
      else if (est === 'Por revisar') { add(M.disparoDe(p), { t: 'Por revisar ' + fl + ' \u00b7 ' + cn, c: 'var(--t-rose)', id: p.encId, k: 'rev' }); }
    });
    var first = new Date(CAL.y, CAL.m, 1), start = M.addDays(first, -((first.getDay() + 6) % 7));
    var html = '<div style="display:grid;grid-template-columns:1fr 300px;gap:14px"><div class="cal"><div class="cal-h"><button class="mini-btn" data-act="calNav" data-d="-1">' + I('chevl') + '</button><b>' + M.MESES_L[CAL.m] + ' ' + CAL.y + '</b><button class="mini-btn" data-act="calNav" data-d="1">' + I('chevr') + '</button><span style="flex:1"></span><span class="pill t-blue">Vencimiento</span><span class="pill t-violet">CbC</span><span class="pill t-amber">Disparo</span><span class="pill t-slate">Insumos</span></div><div class="cal-g">';
    ['Lun', 'Mar', 'Mi\u00e9', 'Jue', 'Vie', 'S\u00e1b', 'Dom'].forEach(function (d) { html += '<div class="cal-dw">' + d + '</div>'; });
    for (var i = 0; i < 42; i++) {
      var d = M.addDays(start, i), k = M.iso(d), es = ev[k] || [], fest = L.esFestivo(d);
      html += '<div class="cal-d ' + (d.getMonth() !== CAL.m ? 'out ' : '') + (k === M.iso(M.TODAY) ? 'today' : '') + '"' + (fest ? ' style="background:var(--t-rose-bg)" title="Festivo"' : '') + '><span class="dn">' + d.getDate() + '</span>' + es.map(function (x) { return '<span class="cal-ev" style="color:' + x.c + ';background:var(--surface-2)" data-act="openEnc" data-id="' + x.id + '" data-ev="' + (x.k || '') + '" title="' + h(x.t) + '">' + h(x.t) + '</span>'; }).join('') + '</div>';
    }
    html += '</div></div>';
    var ag = L.param(CAL.y - 1) ? CAL.y - 1 : 2025;
    html += '<div class="sec"><div class="sec-h">' + I('calendar') + '<h5>Plazos AG ' + ag + ' por \u00faltimo d\u00edgito del NIT</h5></div><table class="dt"><thead><tr><th>D\u00edgito</th><th>H\u00e1bil</th><th>Fecha</th></tr></thead><tbody>';
    [1, 2, 3, 4, 5, 6, 7, 8, 9, 0].forEach(function (dg) { var n = L.ordinalPorDigito(dg, L.param(ag)), f = L.nHabil(ag + 1, 9, n); html += '<tr><td class="ro"><b>' + dg + '</b></td><td class="ro">' + n + '.\u00ba</td><td class="ro">' + M.fd(f) + '</td></tr>'; });
    html += '<tr><td class="ro"><b>CbC</b></td><td class="ro">10.\u00ba dic</td><td class="ro">' + M.fd(L.vencimientoCbc(ag).fecha) + '</td></tr></tbody></table><div class="src-box">D. 2229/2023 art. 1.6.1.13.2.28 y .29 \u00b7 festivos de ' + (ag + 1) + ' cargados como par\u00e1metro.</div></div></div>';
    M.$('#tab-plan').innerHTML = html;
  };

  /* ---------------- Parametros del ano gravable (RF-ADM-04, RN-PT-01) ----------------
     Misma pantalla del sistema real (PtParametrosPage): cifras, festivos, JNC, opciones del ano, tarifas,
     fuentes por bloque, vencimientos que resultan, cambios y aprobacion. Edita solo metodologia y solo con
     el ano en Borrador; aprueba el socio y no quien edito. Las opciones se leen con M.opcion / M.opcionEnc (legal.js). */
  var ROLR = { 'T-MET': 'metodolog\u00eda', 'T-GER': 'gerente', 'T-SOC': 'socio', 'T-DOC': 'documentador', 'T-QA': 'calidad' };
  M.rolReal = function (u) { return ROLR[(u || M.ME).rol] || 'alguien sin rol en Precios de Transferencia'; };
  M.conRolPt = function (u) { return !!ROLR[(u || M.ME).rol]; };
  function esMet() { return M.ME.rol === 'T-MET'; }
  function esSoc() { return M.ME.rol === 'T-SOC'; }
  /* Numeros como en el real: punto de miles y coma decimal (maximo 2 decimales) */
  function nfmt(v) { if (v == null || v === '') { return ''; } var s = String(Math.round(Number(v) * 100) / 100).split('.'); s[0] = s[0].replace(/\B(?=(\d{3})+(?!\d))/g, '.'); return s.join(','); }
  function nleer(raw) { var t = String(raw == null ? '' : raw).replace(/\s/g, ''); if (!/^(\d{1,3}(\.\d{3})+|\d+)(,\d{1,2})?$/.test(t)) { return NaN; } return Number(t.replace(/\./g, '').replace(',', '.')); }
  M.parNum = nfmt;
  /* Cifras del ano, en el orden del real: [clave, nombre visible, fuente, entera, minimo, maximo] */
  var PCAMPOS = [['uvt', 'Valor UVT del a\u00f1o', 'uvt'], ['topePatrimonio', 'Tope patrimonio (UVT)', 'topes'], ['topeIngresos', 'Tope ingresos (UVT)', 'topes'], ['topeTipo', 'Tope por tipo de operaci\u00f3n (UVT)', 'topes'], ['topeJnc', 'Tope JNC por tipo (UVT)', 'topes'],
    ['diaInicio', 'D\u00eda h\u00e1bil inicial (d\u00edgito 1)', 'plazos', 1, 1, 12], ['version1125', 'Versi\u00f3n del formato 1125', 'formato'], ['cbcDia', 'D\u00eda h\u00e1bil de diciembre en que vence el pa\u00eds por pa\u00eds', 'plazos', 1, 1, 18],
    ['topeCbc', 'Umbral del pa\u00eds por pa\u00eds (UVT de ingresos consolidados)', 'cbc'], ['uvtSancion', 'UVT con la que se liquidan las sanciones', 'uvtSancion'], ['sancionMin', 'Sanci\u00f3n m\u00ednima (UVT)', 'sancionMin'],
    ['plazoInsumos', 'Plazo de insumos del cliente (d\u00edas h\u00e1biles desde que se le piden los formularios)', 'sem', 1, 1, 250], ['plazoCorr', 'Plazo para corregir un formulario devuelto (d\u00edas h\u00e1biles)', 'sem', 1, 1, 250],
    ['diasElab', 'D\u00edas de elaboraci\u00f3n que la firma se reserva antes del vencimiento (calendario)', 'elab', 1, 1, 180],
    ['atrasoRojo', 'Sem\u00e1foro: d\u00edas de atraso de un pendiente del cliente que lo ponen en rojo', 'sem', 1, 1, 365], ['holguraAmarilla', 'Sem\u00e1foro: holgura m\u00ednima en d\u00edas (por debajo, amarillo)', 'sem', 1, 1, 365],
    ['relacion118', 'Relaci\u00f3n deuda a patrimonio del art. 118-1 (veces)', 'r118', 0, 0.1, 100], ['toleranciaEeff', 'Diferencia aceptada entre la matriz y los estados financieros (%)', 'firma', 0, 0.01, 100],
    ['toleranciaSuma', 'Diferencia aceptada por redondeo cuando las participaciones deben sumar 100 % (puntos)', 'firma', 0, 0, 5], ['tasaAlerta', 'Tasa desde la que se avisa un posible error de escala (%)', 'firma', 0, 1, 1000],
    ['diasRutIfe', 'D\u00edas h\u00e1biles antes del vencimiento para verificar RUT e IFE', 'rut', 1, 3, 30]];
  /* Fuente de las cifras que no traen la suya en los parametros del ano */
  function fuenteDe(p, k) {
    if (p.fuentes[k]) { return p.fuentes[k]; }
    if (k === 'cbc') { return 'ET 260-5 num. 2 [Verificar con asesor]'; }
    if (k === 'sancionMin') { return 'ET 639 [Verificar con asesor]'; }
    if (k === 'uvtSancion') { return p.uvtSancion === p.uvt ? 'Provisional: la UVT del a\u00f1o en que se liquide la sanci\u00f3n a\u00fan no se conoce; por ahora repite la del a\u00f1o [Verificar]' : 'UVT del a\u00f1o siguiente, cuando se liquida la sanci\u00f3n [Verificar con asesor]'; }
    if (k === 'sem') { return 'RF-RPT-05: umbral que fija la firma (valor de ejemplo, por validar)'; }
    if (k === 'elab') { return 'Criterio de la firma: al guardarlo se mueve enseguida el sem\u00e1foro de los encargos activos; las fechas l\u00edmite ya fijadas no cambian'; }
    if (k === 'r118') { return 'ET 118-1 [Verificar con asesor]: los encargos activados conservan la suya hasta aplicar las opciones del a\u00f1o'; }
    if (k === 'firma') { return 'Criterio de la firma (valor inicial, por validar): rige al guardarlo'; }
    if (k === 'rut') { return 'RN-PT-23: la norma pide al menos 3 [Verificar con asesor]'; }
    return '';
  }

  /* Opciones del ano (1.2 del inventario). Cada una: nombre con que queda en los cambios y sus dos textos, o sus limites. */
  var SN = ['no', 's\u00ed'];
  var OPC = {
    jncSoloTopeJnc: { n: 'Tope de quien declara solo por operaciones con JNC', t: ['los dos topes', 'solo el tope JNC'] },
    noReflJncObligan: { n: 'Tipos 61 a 63 con JNC', t: ['no obligan a declarar', 'obligan por s\u00ed solos a declarar'] },
    cert118Siempre: { n: 'Certificaci\u00f3n del art. 118-1', t: ['solo si se supera la relaci\u00f3n', 'siempre que haya pr\u00e9stamos con vinculados'] },
    cbcSoloSobreTope: { n: 'Integrante de un grupo que no llega al umbral del pa\u00eds por pa\u00eds', t: ['notifica igual', 'no notifica'] },
    cbcUvtAnterior: { n: 'Pa\u00eds por pa\u00eds: UVT para medir los ingresos consolidados', t: ['la del a\u00f1o gravable', 'la del a\u00f1o de los ingresos'] },
    moverSoloMismoCliente: { n: 'Mover un archivo entre encargos', t: ['del mismo cliente o de la misma matriz controlante', 'solo del mismo cliente'] },
    sumaExigida: { n: 'Participaciones que no suman 100 %', t: ['solo avisan', 'impiden enviar el formulario'] },
    total1125PorPais: { n: 'Valor total del XML 1125', t: ['suma de los montos', 'suma de la casilla pa\u00eds, como lo describe el anexo'] },
    consultaAntesDeCargar: { n: 'Autorizaci\u00f3n C-EXT antes de cargar una b\u00fasqueda', t: SN },
    ajusteRepartido: { n: 'Casilla 86 repartida entre las filas del tipo', t: SN },
    rangoPrestamos1125: { n: 'Rango de tasas de los pr\u00e9stamos en el XML 1125', t: SN },
    metodoBajoTope1125: { n: 'Operaciones bajo el tope con m\u00e9todo e indicador en el XML 1125', t: SN },
    apruebaQuienEscribe: { n: 'Quien escribe una secci\u00f3n del informe local puede aprobarla', t: SN },
    iaRedactar: { n: 'Usar IA para redactar los informes', t: SN },
    iaMetodo: { n: 'Usar IA para revisar la elecci\u00f3n del m\u00e9todo', t: SN },
    iaEeff: { n: 'Usar IA para leer los estados financieros', t: SN },
    iaConNombres: { n: 'Datos que salen hacia la IA', t: ['sin nombres ni identificaciones', 'con nombres'] },
    diasTraduccion: { n: 'D\u00edas h\u00e1biles para la traducci\u00f3n oficial del informe maestro', lim: [1, 60], e: 'El plazo de la traducci\u00f3n va de 1 a 60 d\u00edas h\u00e1biles', ent: 1 },
    xmlCbc: { n: 'XML ilustrativo del pa\u00eds por pa\u00eds', t: ['no se ofrece', 'se ofrece'] },
    encargosAlerta: { n: 'Encargos con el mismo hallazgo que encienden la alerta', lim: [2, 50], e: 'La alerta de mejora continua va de 2 a 50 encargos', ent: 1 },
    horasEnlaceCelular: { n: 'Horas de vigencia del enlace para aprobar desde el celular', lim: [1, 168], e: 'La vigencia del enlace va de 1 a 168 horas', ent: 1 },
    gerenteSuspende: { n: 'Qui\u00e9n suspende y reanuda un encargo', t: ['solo el socio o su suplente', 'tambi\u00e9n el gerente'] },
    diasDeshacer: { n: 'D\u00edas para deshacer una cancelaci\u00f3n', lim: [0, 365], e: 'Los d\u00edas para deshacer una cancelaci\u00f3n van de 0 a 365', ent: 1 },
    diasRecordatorio: { n: 'D\u00edas entre recordatorios manuales al cliente', lim: [0, 90], e: 'Los d\u00edas entre recordatorios van de 0 a 90', ent: 1 },
    cierreExigeUltima: { n: 'Cerrar exige los acuses de la \u00faltima versi\u00f3n', t: SN },
    devolverExigeCambio: { n: 'Aprobar una emisi\u00f3n devuelta exige un cambio o una ronda nueva', t: SN },
    firmaCargaAcuse: { n: 'La firma puede cargar el acuse en nombre del cliente', t: SN },
    minimoComparables: { n: 'Comparables m\u00ednimos por an\u00e1lisis', lim: [2, 20], e: 'El m\u00ednimo de comparables va de 2 a 20: con uno solo no hay rango', ent: 1 },
    diasParaArchivar: { n: 'D\u00edas entre el cierre y el archivo', lim: [1, 365], e: 'Los d\u00edas para archivar van de 1 a 365', ent: 1 },
    aniosConservacion: { n: 'A\u00f1os de conservaci\u00f3n del expediente', lim: [5, 30], e: 'La conservaci\u00f3n va de 5 a 30 a\u00f1os', ent: 1 },
    aniosCorreccion: { n: 'A\u00f1os para corregir lo presentado', lim: [1, 10], e: 'El plazo para corregir va de 1 a 10 a\u00f1os', ent: 1 },
    mesesRequerimiento: { n: 'Meses para responder un requerimiento', lim: [1, 12], e: 'El plazo para responder un requerimiento va de 1 a 12 meses', ent: 1 },
    reduccionSancion: { n: 'Reducci\u00f3n de la sanci\u00f3n al subsanar (%)', lim: [0, 100], e: 'La reducci\u00f3n va de 0 a 100 %' },
    umbralTopeMenor: { n: 'Operaciones bajo las que rige el tope menor por omisi\u00f3n (UVT)', lim: [0, 10000000], e: 'El umbral va de 0 a 10.000.000 de UVT' }
  };
  var FIJOS = ['F1', 'F2', 'F3', 'F4', 'F5', 'F6', 'MAT'];
  /* Texto de un criterio (las seis opciones que el encargo conserva), como en PtCriterio del real */
  var CRIT = [['solo', 'jncSoloTopeJnc'], ['obl', 'noReflJncObligan'], ['cert', 'cert118Siempre'], ['rel', 'relacion118'], ['cbc', 'cbcSoloSobreTope'], ['uvtAnt', 'cbcUvtAnterior']];
  M.critNombre = function (k) { return k === 'rel' ? 'Relaci\u00f3n deuda a patrimonio del art. 118-1' : OPC[CRIT.filter(function (c) { return c[0] === k; })[0][1]].n; };
  M.critTexto = function (k, v) { return k === 'rel' ? nfmt(v) + ' a 1' : OPC[CRIT.filter(function (c) { return c[0] === k; })[0][1]].t[v ? 1 : 0]; };
  /* Diferencias entre el criterio de un encargo (a) y el del ano (b): "Nombre: antes -> ahora" */
  M.critFrente = function (a, b) { return CRIT.filter(function (c) { return a[c[0]] !== b[c[0]]; }).map(function (c) { return M.critNombre(c[0]) + ': ' + M.critTexto(c[0], a[c[0]]) + ' -> ' + M.critTexto(c[0], b[c[0]]); }); };

  function dis(ed) { return ed ? '' : ' disabled'; }
  function at(ag, k) { return ' data-ag="' + ag + '" data-k="' + k + '"'; }
  function opSel(ag, p, ed, id, k, rot, ops, ayuda) {
    return '<div class="fld" style="margin-top:8px"><label for="par-' + id + '-' + ag + '">' + rot + '</label><select class="in" id="par-' + id + '-' + ag + '" data-on="change:parOpc"' + at(ag, k) + dis(ed) + '>' + ops.map(function (o) { return '<option value="' + o[0] + '"' + ((p[k] ? 1 : 0) === o[0] ? ' selected' : '') + (o[2] ? ' disabled' : '') + '>' + o[1] + '</option>'; }).join('') + '</select>' + (ayuda ? '<div class="src-box">' + ayuda + '</div>' : '') + '</div>';
  }
  function opNum(ag, p, ed, id, k, rot, ayuda) {
    return '<div class="fld" style="margin-top:8px"><label for="par-' + id + '-' + ag + '">' + rot + '</label><input class="in" style="width:140px;text-align:right" inputmode="decimal" id="par-' + id + '-' + ag + '" data-on="change:parOpc"' + at(ag, k) + dis(ed) + ' value="' + nfmt(p[k]) + '">' + (ayuda ? '<div class="src-box">' + ayuda + '</div>' : '') + '</div>';
  }
  function h5(t) { return '<div class="sec-h" style="margin-top:12px"><h5 style="font-size:13px">' + t + '</h5></div>'; }
  function parCrit(ag, p, ed) {
    var ant = M.PARAMS[ag - 1], ua = ant ? ant.uvt : p.uvtAnterior, x = '<div class="par-crit" id="par-crit-' + ag + '">';
    x += h5('Opciones de sujeci\u00f3n con JNC');
    x += opSel(ag, p, ed, 'crit5', 'jncSoloTopeJnc', 'Quien declara solo por operaciones con JNC, \u00bfcon qu\u00e9 tope documenta?', [[0, 'Los dos topes: por tipo y parte JNC (inicial)'], [1, 'Solo el tope JNC']]);
    x += opSel(ag, p, ed, 'crit6', 'noReflJncObligan', 'Tipos 61 a 63 (no reflejados en resultados) con JNC, \u00bfobligan a declarar?', [[0, 'No obligan (inicial)'], [1, 'Obligan por s\u00ed solos a la declaraci\u00f3n']]);
    x += '<div class="src-box" id="par-crit-src-' + ag + '">Las dos opciones se combinan. Si los tipos 61 a 63 obligan, una entidad que no declaraba pasa a declarar, y entonces sus dem\u00e1s operaciones se comparan con la primera opci\u00f3n: con <b>los dos topes</b> se documenta todo tipo que supere el tope general, con cualquier pa\u00eds; con <b>solo el tope JNC</b> cuenta \u00fanicamente la parte con JNC. Los tipos 61 a 63 nunca se documentan. Los encargos en borrador toman la opci\u00f3n nueva; los activados conservan la suya hasta que el gerente o el socio la aplique; los entregados no cambian.</div>';
    x += h5('Otras opciones de la firma (por validar)');
    x += opSel(ag, p, ed, 'cert118', 'cert118Siempre', 'Certificaci\u00f3n de la entidad acreedora (art. 118-1) en el F4, \u00bfcu\u00e1ndo se exige?', [[0, 'Solo si la deuda supera ' + nfmt(p.relacion118) + ' a 1 (inicial)'], [1, 'Siempre que haya pr\u00e9stamos con vinculados']]);
    x += opSel(ag, p, ed, 'cbc', 'cbcSoloSobreTope', 'Integrante de un grupo que no llega al umbral del pa\u00eds por pa\u00eds, \u00bfnotifica?', [[0, 'Notifica igual (inicial)'], [1, 'No notifica']], 'Si faltan los ingresos consolidados del grupo, la obligaci\u00f3n se mantiene hasta tener el dato.');
    x += opSel(ag, p, ed, 'uvtcbc', 'cbcUvtAnterior', 'Pa\u00eds por pa\u00eds: UVT para medir los ingresos consolidados', [[0, 'La del a\u00f1o gravable, ' + ag + ' (inicial)'], [1, 'La del a\u00f1o de los ingresos, ' + (ag - 1), !(ua > 0)]], ant ? 'UVT de ' + (ag - 1) + ': ' + nfmt(ant.uvt) + ', de los par\u00e1metros de ese a\u00f1o.' : '');
    if (!ant) { x += '<div class="fld" style="margin-top:8px"><label for="par-uvtant-' + ag + '">UVT de ' + (ag - 1) + '</label><input class="in" style="width:140px;text-align:right" inputmode="decimal" id="par-uvtant-' + ag + '" data-on="change:parUvtAnt" data-ag="' + ag + '"' + dis(ed) + ' value="' + nfmt(p.uvtAnterior) + '"><div class="src-box">La empresa no tiene par\u00e1metros de ' + (ag - 1) + '. Sin este dato no se puede elegir la UVT del a\u00f1o de los ingresos.</div></div>'; }
    x += opSel(ag, p, ed, 'mover', 'moverSoloMismoCliente', '\u00bfEntre qu\u00e9 encargos se puede mover un archivo?', [[0, 'Del mismo cliente o de la misma matriz controlante (inicial)'], [1, 'Solo del mismo cliente']]);
    x += '<div class="fld" style="margin-top:8px"><label for="par-tipos-' + ag + '">Tipos de archivo que puede cargar el cliente</label><input class="in" id="par-tipos-' + ag + '" maxlength="300" data-on="change:parTipos" data-ag="' + ag + '"' + dis(ed) + ' value="' + h(p.tiposArchivo) + '"><div class="src-box">Separados por coma. Rige al guardarla. Los ejecutables y los scripts no se admiten nunca, tampoco dentro de un .zip.</div></div>';
    x += opSel(ag, p, ed, 'suma', 'sumaExigida', 'Participaciones que no suman 100 % (RN-PT-46; ventas del F1 y del F3)', [[0, 'Solo avisan (inicial)'], [1, 'Impiden enviar el formulario']], 'La diferencia que se acepta por redondeo est\u00e1 en las cifras del a\u00f1o; inicial: 0.');
    x += '<div class="fld" style="margin-top:8px" id="par-fijos-' + ag + '"><label>Formularios que no se pueden marcar No aplica (por validar)</label><div style="display:flex;gap:12px;flex-wrap:wrap">' + FIJOS.map(function (k) { return '<label style="display:inline-flex;gap:5px;align-items:center;font-size:12.5px;text-transform:none;letter-spacing:0"><input type="checkbox" id="par-fijo-' + k + '-' + ag + '" data-on="change:parFijo"' + at(ag, k) + dis(ed) + (p.formulariosFijos.indexOf(k) >= 0 ? ' checked' : '') + '>' + k + '</label>'; }).join('') + '</div><div class="src-box">Inicial: F1, F6 y MAT. Rige mientras el encargo tenga una obligaci\u00f3n; el F6, solo si aplica el informe maestro o el pa\u00eds por pa\u00eds.</div></div>';
    x += opSel(ag, p, ed, 'tot1125', 'total1125PorPais', 'Valor total en el encabezado del XML 1125', [[0, 'Suma de los montos (inicial)'], [1, 'Suma de la casilla pa\u00eds, como lo describe el Anexo T6.3']]);
    x += '<div class="fld" style="margin-top:8px"><label for="par-paises-' + ag + '">C\u00f3digos de pa\u00eds del 1125 que cambian o completan los iniciales</label><textarea class="in" id="par-paises-' + ag + '" rows="2" maxlength="4000" style="height:auto;padding:8px 10px" placeholder="Panam\u00e1=591; Qatar=634" data-on="change:parPaises" data-ag="' + ag + '"' + dis(ed) + '>' + h(p.codigosPais || '') + '</textarea><div class="src-box">Los iniciales son los num\u00e9ricos ISO 3166: conf\u00edrmelos con la tabla de la DIAN. Un pa\u00eds sin c\u00f3digo no deja generar el paquete.</div></div>';
    x += h5('An\u00e1lisis econ\u00f3mico (por validar)');
    x += opNum(ag, p, ed, 'mincomp', 'minimoComparables', 'Comparables aceptados que exige cada an\u00e1lisis', 'Inicial: 2, lo m\u00ednimo para calcular un rango. Con PC y un comparable id\u00e9ntico basta uno (casilla 75).');
    x += opSel(ag, p, ed, 'cext', 'consultaAntesDeCargar', '\u00bfCargar una b\u00fasqueda externa exige la autorizaci\u00f3n C-EXT?', [[1, 'S\u00ed, del socio o el gerente (inicial)'], [0, 'No']]);
    x += opSel(ag, p, ed, 'reparte', 'ajusteRepartido', 'Casilla 86 cuando el tipo tiene varias filas', [[1, 'Repartida entre las filas del tipo, seg\u00fan su monto'], [0, 'Toda en la fila de mayor monto (inicial)']]);
    x += opSel(ag, p, ed, 'rangoprest', 'rangoPrestamos1125', '\u00bfLos pr\u00e9stamos llevan su rango de tasas en el XML 1125?', [[1, 'S\u00ed, casillas 76 a 85'], [0, 'No, solo la tasa pactada (inicial)']]);
    x += opSel(ag, p, ed, 'bajotope', 'metodoBajoTope1125', 'Operaciones bajo el tope: enviar m\u00e9todo e indicador (casillas 69 y 70)', [[1, 'S\u00ed, como en la matriz (inicial)'], [0, 'No, sin casillas 69 y 70']]);
    x += h5('Informe local (por validar)');
    x += opSel(ag, p, ed, 'aprueba', 'apruebaQuienEscribe', '\u00bfQuien escribe una secci\u00f3n puede aprobarla?', [[1, 'S\u00ed (inicial)'], [0, 'No, la aprueba otra persona']]);
    x += h5('Inteligencia artificial (por validar)');
    x += opSel(ag, p, ed, 'iaredactar', 'iaRedactar', '\u00bfUsar IA para redactar los informes?', [[0, 'No (inicial)'], [1, 'S\u00ed']]);
    x += opSel(ag, p, ed, 'iametodo', 'iaMetodo', '\u00bfUsar IA para revisar la elecci\u00f3n del m\u00e9todo?', [[0, 'No (inicial)'], [1, 'S\u00ed, solo como consulta']]);
    x += opSel(ag, p, ed, 'iaeeff', 'iaEeff', '\u00bfUsar IA para leer los estados financieros?', [[0, 'No (inicial)'], [1, 'S\u00ed, cada cifra queda por validar']]);
    x += opSel(ag, p, ed, 'ianombres', 'iaConNombres', 'Datos que salen hacia la IA', [[0, 'Sin nombres ni identificaciones (inicial)'], [1, 'Con nombres']]);
    x += '<div class="fld" style="margin-top:8px"><label for="par-iaagente-' + ag + '">Agente de IA que se usa</label><select class="in" id="par-iaagente-' + ag + '" data-on="change:parIaAgente" data-ag="' + ag + '"' + dis(ed) + '><option value=""' + (p.iaAgente ? '' : ' selected') + '>El primero activo de la empresa (inicial)</option>' + M.IA_AGENTES.map(function (a) { return '<option value="' + a.id + '"' + (p.iaAgente === a.id ? ' selected' : '') + '>' + h(a.nombre + ' (' + a.prov + ')') + '</option>'; }).join('') + (p.iaAgente && !M.iaAgenteDe(p.iaAgente) ? '<option value="' + h(p.iaAgente) + '" selected>Uno que ya no est\u00e1 activo</option>' : '') + '</select><div class="src-box">Del agente se toman solo el proveedor y el modelo. Para leer estados financieros, el modelo debe aceptar im\u00e1genes o PDF: el archivo se env\u00eda completo.</div></div>';
    x += h5('Suspender, cancelar y recordar (por validar)');
    x += opSel(ag, p, ed, 'suspende', 'gerenteSuspende', '\u00bfQui\u00e9n puede suspender y reanudar un encargo?', [[0, 'Solo el socio o su suplente (inicial)'], [1, 'Tambi\u00e9n el gerente']], 'Cancelar y deshacer una cancelaci\u00f3n los decide siempre el socio o su suplente.');
    x += opNum(ag, p, ed, 'deshacer', 'diasDeshacer', 'D\u00edas para deshacer una cancelaci\u00f3n (0: no se deshace; inicial 30)');
    x += opNum(ag, p, ed, 'recordar', 'diasRecordatorio', 'D\u00edas entre recordatorios manuales al cliente (0: sin espera, inicial)');
    x += h5('Maestro, pa\u00eds por pa\u00eds, mejora y celular (por validar)');
    x += opNum(ag, p, ed, 'traduccion', 'diasTraduccion', 'D\u00edas h\u00e1biles para entregar la traducci\u00f3n oficial del informe maestro (inicial 20)');
    x += opSel(ag, p, ed, 'xmlcbc', 'xmlCbc', '\u00bfOfrecer el XML ilustrativo del pa\u00eds por pa\u00eds?', [[0, 'No (inicial)'], [1, 'S\u00ed, rotulado como ilustrativo']], 'La estructura est\u00e1 por verificar con el esquema oficial: el archivo no sirve para presentar.');
    x += opNum(ag, p, ed, 'alerta', 'encargosAlerta', 'Encargos con el mismo hallazgo que encienden la alerta de mejora continua (inicial 3)');
    x += opNum(ag, p, ed, 'celular', 'horasEnlaceCelular', 'Horas que vale el enlace para aprobar la emisi\u00f3n desde el celular (inicial 24)', 'El enlace es personal, llega como aviso dentro del sistema y exige haber iniciado sesi\u00f3n.');
    x += h5('Cierre y conservaci\u00f3n (por validar)');
    x += opNum(ag, p, ed, 'archivar', 'diasParaArchivar', 'D\u00edas entre el cierre y el archivo autom\u00e1tico');
    x += opNum(ag, p, ed, 'conservar', 'aniosConservacion', 'A\u00f1os que se conserva el expediente');
    x += opSel(ag, p, ed, 'ultima', 'cierreExigeUltima', '\u00bfCerrar exige que los acuses sean de la \u00faltima versi\u00f3n publicada?', [[0, 'No (inicial)'], [1, 'S\u00ed']]);
    x += opSel(ag, p, ed, 'devuelta', 'devolverExigeCambio', 'Si el socio devuelve la emisi\u00f3n, \u00bfhace falta un cambio o una ronda nueva de calidad para aprobarla?', [[0, 'No (inicial)'], [1, 'S\u00ed']]);
    x += opSel(ag, p, ed, 'firmaacuse', 'firmaCargaAcuse', 'La firma puede cargar el acuse en nombre del cliente', [[0, 'No (inicial)'], [1, 'S\u00ed, el gerente o el socio']]);
    x += h5('Correcci\u00f3n, requerimiento y sanciones (por validar)');
    x += opNum(ag, p, ed, 'correccion', 'aniosCorreccion', 'A\u00f1os para corregir, desde el vencimiento');
    x += opNum(ag, p, ed, 'requerimiento', 'mesesRequerimiento', 'Meses para responder un requerimiento, desde su notificaci\u00f3n');
    x += opNum(ag, p, ed, 'reduccion', 'reduccionSancion', 'Reducci\u00f3n de la sanci\u00f3n al subsanar a tiempo, en %');
    x += opNum(ag, p, ed, 'topemenor', 'umbralTopeMenor', 'Operaciones del a\u00f1o, en UVT, bajo las que rige el tope menor por omisi\u00f3n');
    x += '<div class="src-box" id="par-crit-fin-' + ag + '" style="margin-top:8px">Las reglas del art. 118-1 y del pa\u00eds por pa\u00eds siguen el mismo camino que las de sujeci\u00f3n: un encargo activado conserva las suyas hasta que el gerente o el socio aplique las del a\u00f1o, y un F4 ya aceptado no se reabre. La de mover archivos rige al guardarla; entre a\u00f1os con opci\u00f3n distinta manda la m\u00e1s estricta.</div>';
    return x + '</div>';
  }

  /* Tarifas de sancion: las 17 filas del real [conducta, texto, tarifa, tope, tope total] */
  var TARF = [
    ['B1', 'DI extempor\u00e1nea, hasta 5 d\u00edas h\u00e1biles', 'b1Corta', 'b1CortaTope', null],
    ['B1', 'DI extempor\u00e1nea, m\u00e1s de 5 d\u00edas (por mes)', 'b1Larga', 'b1LargaTope', 'b1LargaTotal'],
    ['A1', 'Documentaci\u00f3n extempor\u00e1nea, hasta 5 d\u00edas h\u00e1biles', 'a1Corta', 'a1CortaTope', null],
    ['A1', 'Documentaci\u00f3n extempor\u00e1nea, m\u00e1s de 5 d\u00edas (por mes)', 'a1Larga', 'a1LargaTope', 'a1LargaTotal'],
    ['B2', 'DI con inconsistencias o corregida', 'b2', 'b2Tope', null],
    ['B3', 'Omisi\u00f3n de informaci\u00f3n (operaciones bajo el tope)', 'b3', 'b3TopeMenor', null],
    ['B3', 'Omisi\u00f3n de informaci\u00f3n (operaciones sobre el tope)', null, 'b3TopeMayor', null],
    ['B3', 'Omisi\u00f3n de informaci\u00f3n con JNC', 'b3Jnc', 'b3TopeJnc', null],
    ['B5', 'No presentar la DI (tras emplazamiento)', 'b5', 'b5Tope', null],
    ['A2', 'Documentaci\u00f3n con inconsistencias', 'a2', 'a2Tope', null],
    ['A3', 'No presentar la documentaci\u00f3n', 'a3', 'a3Tope', null],
    ['A3', 'No presentar la documentaci\u00f3n, con JNC', 'a3Jnc', 'a3JncTope', null],
    ['A4', 'Documentaci\u00f3n que omite operaciones (bajo el tope)', 'a4', 'a4TopeMenor', null],
    ['A4', 'Documentaci\u00f3n que omite operaciones (sobre el tope)', null, 'a4TopeMayor', null],
    ['A5', 'Documentaci\u00f3n que omite operaciones con JNC', 'a4Jnc', 'a4JncTope', null],
    ['A7', 'Corregir la documentaci\u00f3n antes de requerimiento', 'a7', 'a7Tope', null],
    ['A7', 'Corregir la documentaci\u00f3n despu\u00e9s de requerimiento', 'a7Post', 'a7PostTope', null]];
  var TARN = { b1Corta: 'B1 hasta 5 d\u00edas (%)', b1CortaTope: 'B1 hasta 5 d\u00edas (tope UVT)', b1Larga: 'B1 por mes (%)', b1LargaTope: 'B1 tope mensual (UVT)', b1LargaTotal: 'B1 tope total (UVT)', a1Corta: 'A1 hasta 5 d\u00edas (%)', a1CortaTope: 'A1 hasta 5 d\u00edas (tope UVT)', a1Larga: 'A1 por mes (%)', a1LargaTope: 'A1 tope mensual (UVT)', a1LargaTotal: 'A1 tope total (UVT)', b3: 'B3 (%)', b3Jnc: 'B3 con JNC (%)', b3TopeMenor: 'B3 tope bajo (UVT)', b3TopeMayor: 'B3 tope alto (UVT)', b3TopeJnc: 'B3 tope JNC (UVT)', b5: 'B5 (%)', b5Tope: 'B5 tope (UVT)',
    b2: 'B2 (%)', b2Tope: 'B2 tope (UVT)', a2: 'A2 (%)', a2Tope: 'A2 tope (UVT)', a3: 'A3 (%)', a3Tope: 'A3 tope (UVT)', a3Jnc: 'A3 con JNC (%)', a3JncTope: 'A3 tope JNC (UVT)', a4: 'A4 (%)', a4TopeMenor: 'A4 tope bajo (UVT)', a4TopeMayor: 'A4 tope alto (UVT)', a4Jnc: 'A5 con JNC (%)', a4JncTope: 'A5 tope JNC (UVT)', a7: 'A7 antes de requerimiento (%)', a7Tope: 'A7 antes de requerimiento (tope UVT)', a7Post: 'A7 despu\u00e9s de requerimiento (%)', a7PostTope: 'A7 despu\u00e9s de requerimiento (tope UVT)' };
  function tfmt(v) { return String(v).replace('.', ','); }
  function tarCell(ag, p, k, ed) { if (!k) { return '<td class="ro">&mdash;</td>'; } return '<td>' + (ed ? '<input class="in" style="width:86px" id="par-' + k + '-' + ag + '" data-on="change:parTar" data-ag="' + ag + '" data-k="' + k + '" value="' + tfmt(p.tarifas[k]) + '">' : '<b>' + tfmt(p.tarifas[k]) + '</b>') + '</td>'; }
  function fdIso(s) { return s ? M.fd(new Date(s + 'T00:00:00')) : ''; }
  function parListas(ag, p, ed) {
    var x = '<div class="par-e1" style="margin-top:12px">';
    x += '<div class="sec-h" style="margin-top:6px"><h5 style="font-size:13px">Festivos de ' + p.festAnio + ' (a\u00f1o de los vencimientos) &middot; ' + p.festivos.length + '</h5></div>';
    x += '<div id="par-fest-' + ag + '" style="display:flex;flex-wrap:wrap;gap:5px">' + p.festivos.slice().sort().map(function (f) { return '<span class="pill" style="background:var(--surface-2,#F3F4F6)">' + fdIso(f).slice(0, 5) + (ed ? ' <a href="javascript:void 0" data-act="parRm" data-ag="' + ag + '" data-k="festivos" data-v="' + f + '" title="Quitar">&times;</a>' : '') + '</span>'; }).join('') + '</div>';
    if (ed) { x += '<div style="display:flex;gap:6px;margin-top:6px"><input class="in" type="date" id="par-fest-new-' + ag + '" style="width:160px"><button class="btn btn-sm" data-act="parAdd" data-ag="' + ag + '" data-k="festivos" id="par-fest-add-' + ag + '">' + I('plus') + 'Agregar festivo</button></div>'; }
    x += '<div class="src-box">' + h(p.fuentes.festivos) + '</div>';
    x += '<div class="sec-h" style="margin-top:10px"><h5 style="font-size:13px">Jurisdicciones no cooperantes (JNC) &middot; ' + p.jnc.length + '</h5></div>';
    x += '<div id="par-jnc-' + ag + '" style="display:flex;flex-wrap:wrap;gap:5px;max-height:96px;overflow:auto">' + p.jnc.map(function (j) { return '<span class="pill" style="background:var(--surface-2,#F3F4F6)">' + h(j) + (ed ? ' <a href="javascript:void 0" data-act="parRm" data-ag="' + ag + '" data-k="jnc" data-v="' + h(j) + '" title="Quitar">&times;</a>' : '') + '</span>'; }).join('') + '</div>';
    if (ed) { x += '<div style="display:flex;gap:6px;margin-top:6px"><input class="in" id="par-jnc-new-' + ag + '" placeholder="Jurisdicci\u00f3n a agregar" style="width:220px"><button class="btn btn-sm" data-act="parAdd" data-ag="' + ag + '" data-k="jnc" id="par-jnc-add-' + ag + '">' + I('plus') + 'Agregar a la lista</button></div>'; }
    return x + '<div class="src-box">' + h(p.fuentes.jnc) + '</div></div>';
  }
  function parTarifas(ag, p, ed) {
    var x = '<div class="sec-h" style="margin-top:12px"><h5 style="font-size:13px">Tarifas de sanci\u00f3n</h5></div>';
    x += '<table class="dt" id="par-tar-' + ag + '"><thead><tr><th>Conducta</th><th>Tarifa %</th><th>Tope UVT</th><th>Tope total UVT</th></tr></thead><tbody>' + TARF.map(function (r) { return '<tr><td class="ro"><b>' + r[0] + '</b> ' + r[1] + '</td>' + (r[2] ? tarCell(ag, p, r[2], ed) : '<td class="ro">igual</td>') + tarCell(ag, p, r[3], ed) + tarCell(ag, p, r[4], ed) + '</tr>'; }).join('') + '</tbody></table>';
    x += '<div class="src-box" id="par-tar-src-' + ag + '">' + h(p.fuentes.tarifas) + '</div>';
    if (ed && p.tarPend) { x += '<div class="fld" id="par-tar-fte-box-' + ag + '" style="margin-top:6px"><label>Fuente del cambio de tarifas <span class="req">*</span></label><input class="in" id="par-tar-fte-' + ag + '" data-on="change:parTarFte" data-ag="' + ag + '" placeholder="Norma que trae la tarifa nueva"><span class="help" style="color:var(--t-rose)">Cambi\u00f3 una tarifa: la fuente anterior ya no la respalda. Sin la fuente nueva no se aprueban los par\u00e1metros.</span></div>'; }
    return x;
  }
  function parVence(ag, p) {
    var x = '<div class="sec-h" style="margin-top:12px"><h5 style="font-size:13px">Vencimientos que resultan, por \u00faltimo d\u00edgito del NIT</h5></div><div id="par-venc-' + ag + '" style="display:flex;flex-wrap:wrap;gap:5px">';
    x += [1, 2, 3, 4, 5, 6, 7, 8, 9, 0].map(function (d) { return '<span class="pill" style="background:var(--surface-2,#F3F4F6)" data-dig="' + d + '"><b>' + d + '</b>&nbsp;' + M.fd(L.nHabil(+ag + 1, p.mesVence || 9, L.ordinalPorDigito(d, p))) + '</span>'; }).join('');
    return x + '<span class="pill t-violet" data-dig="cbc"><b>Pa\u00eds por pa\u00eds</b>&nbsp;' + M.fd(L.vencimientoCbc(+ag).fecha) + '</span></div>';
  }
  function parCambios(ag, p) {
    if (!p.cambios.length) { return ''; }
    var todo = !!(M.F.parCamb || {})[ag], lista = todo ? p.cambios : p.cambios.slice(0, 5);
    return '<div id="par-cambios-' + ag + '" style="margin-top:10px;font-size:12px"><b>Cambios</b><ul style="margin:4px 0 0 16px">' + lista.map(function (c) { return '<li>' + h(c.txt) + ' <span class="muted">(' + h(c.por) + ', ' + h(fdIso(c.t)) + ')</span></li>'; }).join('') + '</ul>' +
      (p.cambios.length > 5 ? '<button class="btn btn-sm btn-ghost" style="margin-top:4px" data-act="parCambios" data-ag="' + ag + '" id="par-cambios-mas-' + ag + '">' + (todo ? 'Ver menos' : 'Ver los ' + p.cambios.length + ' cambios') + '</button>' : '') + '</div>';
  }
  ACT.parCambios = function (el) { var ag = el.getAttribute('data-ag'); M.F.parCamb = M.F.parCamb || {}; M.F.parCamb[ag] = !M.F.parCamb[ag]; M.renderParams(); return true; };

  /* Quien puede: el mensaje es el del sistema real */
  function soloMet(p) {
    if (!esMet()) { M.toast('Esta acci\u00f3n es de metodolog\u00eda. Usted entr\u00f3 como ' + M.rolReal() + '.'); M.F.rolBloq = (M.F.rolBloq || 0) + 1; M.F.rolBloqK = 'params'; return false; }
    if (p && p.estado === 'Aprobado') { M.toast('El AG ' + p.ag + ' ya est\u00e1 aprobado: sus par\u00e1metros no se editan'); return false; }
    return true;
  }
  M.parSoloMet = soloMet;
  M.parSoloMetRol = function () { return soloMet(null); };
  function cambio(p, txt, aviso) {
    p.editadoPor = M.ME.id; if ((p.editores = p.editores || []).indexOf(M.ME.id) < 0) { p.editores.push(M.ME.id); }
    p.cambios = p.cambios || []; p.cambios.unshift({ t: M.iso(M.TODAY), por: M.ME.nombre, txt: txt });
    if (p.reab && p.reab.estado === 'Abierta') { p.reab.impVisto = false; }
    M.persist(); M.renderParams(); M.toast(aviso || txt + ' (queda en borrador hasta que el socio apruebe)');
  }
  M.parCambio = cambio;
  function nada() { M.renderParams(); M.toast('Sin cambios'); return false; }
  function mal(txt) { M.renderParams(); M.toast(txt); return false; }

  ON.param = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], k = el.getAttribute('data-k'), c = PCAMPOS.filter(function (x) { return x[0] === k; })[0];
    if (!soloMet(p)) { M.renderParams(); return false; }
    if (k === 'version1125') {
      var t = String(el.value).trim(); if (!t) { return mal('Escriba la versi\u00f3n del formato 1125.'); }
      if (t === p[k]) { return nada(); }
      var t0 = p[k]; p[k] = t; cambio(p, 'Versi\u00f3n del formato 1125: ' + t0 + ' -> ' + t); return true;
    }
    var v = nleer(el.value), min = c[4] == null ? 1 : c[4], max = c[5] == null ? 1e12 : c[5];
    if (isNaN(v) || v < min || v > max || (c[3] && v % 1)) { return mal('Valor inv\u00e1lido para ' + c[1] + ': ' + (c[3] ? 'debe ser un n\u00famero entero entre ' + nfmt(min) + ' y ' + nfmt(max) : max <= 1000 ? 'debe estar entre ' + nfmt(min) + ' y ' + nfmt(max) + ', con coma para los decimales (m\u00e1ximo 2)' : 'debe ser un n\u00famero mayor que cero, con coma para los decimales (m\u00e1ximo 2)')); }
    if (v === p[k]) { return nada(); }
    var a = p[k]; p[k] = v; cambio(p, c[1] + ': ' + nfmt(a) + ' -> ' + nfmt(v)); return true;
  };
  ON.parOpc = function (el) {
    var ag = +el.getAttribute('data-ag'), p = M.PARAMS[ag], k = el.getAttribute('data-k'), o = OPC[k];
    if (!soloMet(p)) { M.renderParams(); return false; }
    if (o.lim) {
      var n = nleer(el.value); if (isNaN(n) || n < o.lim[0] || n > o.lim[1] || (o.ent && n % 1)) { return mal(o.e); }
      if (n === p[k]) { return nada(); }
      var n0 = p[k]; p[k] = n; cambio(p, o.n + ': ' + nfmt(n0) + ' -> ' + nfmt(n)); return true;
    }
    var v = el.value === '1';
    if (!!p[k] === v) { return nada(); }
    if (k === 'cbcUvtAnterior' && v && !((M.PARAMS[ag - 1] ? M.PARAMS[ag - 1].uvt : p.uvtAnterior) > 0)) { return mal('Falta la UVT de ' + (ag - 1) + ': escr\u00edbala antes de elegir esa opci\u00f3n'); }
    p[k] = v; cambio(p, o.n + ': ' + o.t[v ? 0 : 1] + ' -> ' + o.t[v ? 1 : 0]); return true;
  };
  ON.parUvtAnt = function (el) {
    var ag = +el.getAttribute('data-ag'), p = M.PARAMS[ag], v = nleer(el.value);
    if (!soloMet(p)) { M.renderParams(); return false; }
    if (M.PARAMS[ag - 1]) { return mal('La UVT de ' + (ag - 1) + ' sale de los par\u00e1metros de ese a\u00f1o: corr\u00edjala all\u00ed'); }
    if (!(v > 0)) { return mal('Valor inv\u00e1lido para la UVT de ' + (ag - 1) + ': debe ser un n\u00famero mayor que cero'); }
    if (v === p.uvtAnterior) { return nada(); }
    var a = p.uvtAnterior; p.uvtAnterior = v; cambio(p, 'UVT de ' + (ag - 1) + ': ' + (a > 0 ? nfmt(a) : 'sin dato') + ' -> ' + nfmt(v)); return true;
  };
  /* Tipos de archivo: solo la extension; nunca ejecutables ni scripts */
  var PROHIB = ['exe', 'bat', 'cmd', 'com', 'msi', 'scr', 'js', 'vbs', 'ps1', 'sh', 'jar', 'dll'];
  M.tiposNormalizar = function (txt) {
    var out = [], malo = null;
    String(txt || '').split(',').forEach(function (x) { var t = x.trim().toLowerCase().replace(/^\*?\./, ''); if (!t) { return; } if (t === 'jpeg') { t = 'jpg'; } if (!/^[a-z0-9]{1,8}$/.test(t)) { malo = malo || x.trim(); return; } if (out.indexOf(t) < 0) { out.push(t); } });
    if (malo) { return { e: '"' + malo + '" no es un tipo de archivo: escriba solo la extensi\u00f3n, por ejemplo pdf' }; }
    if (!out.length) { return { e: 'Escriba al menos un tipo de archivo' }; }
    var p = out.filter(function (t) { return PROHIB.indexOf(t) >= 0; });
    if (p.length) { return { e: 'Nunca se admiten ejecutables ni scripts: quite ' + p.join(', ') }; }
    var v = out.join(', '); return v.length > 300 ? { e: 'La lista es demasiado larga' } : { v: v };
  };
  ON.parTipos = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], r = M.tiposNormalizar(el.value);
    if (!soloMet(p)) { M.renderParams(); return false; }
    if (r.e) { return mal(r.e); }
    if (r.v === p.tiposArchivo) { return nada(); }
    var a = p.tiposArchivo; p.tiposArchivo = r.v; cambio(p, 'Tipos de archivo que carga el cliente: ' + a + ' -> ' + r.v); return true;
  };
  ON.parFijo = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], k = el.getAttribute('data-k');
    if (!soloMet(p)) { M.renderParams(); return false; }
    var a = p.formulariosFijos.slice(), b = FIJOS.filter(function (x) { return x === k ? !!el.checked : a.indexOf(x) >= 0; });
    if (a.join() === b.join()) { return nada(); }
    p.formulariosFijos = b; cambio(p, 'Formularios que no se pueden marcar No aplica: ' + (a.join(', ') || 'ninguno') + ' -> ' + (b.join(', ') || 'ninguno')); return true;
  };
  /* Agentes de IA de la empresa (ficticios): del agente solo se toman el proveedor y el modelo */
  M.IA_AGENTES = [{ id: 'ia-1', nombre: 'Redactor de informes', prov: 'Proveedor Uno', modelo: 'modelo-documentos-1', lee: true }, { id: 'ia-2', nombre: 'Asistente de texto', prov: 'Proveedor Dos', modelo: 'modelo-texto-2', lee: false }];
  M.iaAgenteDe = function (id) { return M.IA_AGENTES.filter(function (a) { return a.id === id; })[0] || null; };
  function iaAgTxt(id) { return !id ? 'el primero activo' : M.iaAgenteDe(id) ? M.iaAgenteDe(id).nombre : 'uno que ya no existe'; }
  ON.parIaAgente = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], v = el.value || '';
    if (!soloMet(p)) { M.renderParams(); return false; }
    if (v && !M.iaAgenteDe(v)) { return mal('Elija un agente de IA activo de la empresa'); }
    if (v === (p.iaAgente || '')) { return nada(); }
    var a = p.iaAgente || ''; p.iaAgente = v; cambio(p, 'Agente de IA: ' + iaAgTxt(a) + ' -> ' + iaAgTxt(v)); return true;
  };
  ON.parPaises = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], m = {}, err = null;
    if (!soloMet(p)) { M.renderParams(); return false; }
    String(el.value || '').split(/[;\n\r]+/).forEach(function (x) {
      var t = x.trim(); if (!t || err) { return; }
      var i = t.lastIndexOf('='), pais = i < 0 ? t : t.slice(0, i).trim(), cod = i < 0 ? '' : t.slice(i + 1).trim();
      if (!pais || pais.length > 120 || !/^\d{1,3}$/.test(cod) || /^0+$/.test(cod)) { err = '"' + t.slice(0, 40) + '" no se entiende: escriba Pa\u00eds=c\u00f3digo, por ejemplo Panam\u00e1=591'; return; }
      m[pais] = ('00' + cod).slice(-3);
    });
    if (err) { return mal(err); }
    var v = Object.keys(m).sort(function (a, b) { return a.localeCompare(b, 'es'); }).map(function (k) { return k + '=' + m[k]; }).join('; ');
    if (v.length > 4000) { return mal('La lista de c\u00f3digos es demasiado larga'); }
    if (v === (p.codigosPais || '')) { return nada(); }
    var a = p.codigosPais; p.codigosPais = v; cambio(p, 'C\u00f3digos de pa\u00eds del 1125: ' + (a || 'los iniciales') + ' -> ' + (v || 'los iniciales')); return true;
  };
  ON.parTar = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], k = el.getAttribute('data-k'), raw = String(el.value).trim(), v = Number(raw.indexOf(',') >= 0 ? raw.replace(/\./g, '').replace(',', '.') : raw);
    if (!soloMet(p)) { M.renderParams(); return false; }
    if (!(v > 0) || (/\(%\)$/.test(TARN[k]) && v > 100)) { return mal('Valor inv\u00e1lido para ' + TARN[k] + ': debe ser un n\u00famero mayor que cero'); }
    var a = p.tarifas[k]; if (a === v) { return nada(); } p.tarifas[k] = v; p.tarPend = true; cambio(p, 'Tarifa ' + TARN[k] + ': ' + tfmt(a) + ' -> ' + tfmt(v)); return true;
  };
  ON.parTarFte = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], v = String(el.value).trim();
    if (!soloMet(p)) { M.renderParams(); return false; }
    if (!v) { return mal('Escriba la norma que trae la tarifa nueva'); }
    if (v === p.fuentes.tarifas) { return mal('Esa es la fuente anterior: escriba la norma que trae la tarifa nueva'); }
    p.fuentes.tarifas = v; p.tarPend = false; cambio(p, 'Fuente de Tarifas de sanci\u00f3n: ' + v); return true;
  };
  ACT.parAdd = function (el) {
    var ag = el.getAttribute('data-ag'), k = el.getAttribute('data-k'), p = M.PARAMS[ag];
    if (!soloMet(p)) { return false; }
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
    if (!soloMet(p)) { return false; }
    p[k] = p[k].filter(function (x) { return x !== v; }); cambio(p, (k === 'festivos' ? 'Festivo quitado: ' + M.fd(new Date(v + 'T00:00:00')) : 'JNC quitada: ' + v)); return true;
  };

  /* Anos a la vista: los dos ultimos; con mas de dos, chips para mostrar u ocultar cada uno */
  function anios() { return Object.keys(M.PARAMS).map(Number).sort(function (a, b) { return a - b; }); }
  function aniosVista() {
    var ags = anios(), v = (M.F.parVer || []).filter(function (a) { return ags.indexOf(a) >= 0; });
    if (!v.length) { v = ags.slice(-2); } M.F.parVer = v; return v;
  }
  ACT.parVer = function (el) {
    var ag = +el.getAttribute('data-ag'), v = aniosVista(), i = v.indexOf(ag);
    if (i >= 0) { if (v.length === 1) { return false; } v.splice(i, 1); } else { v.push(ag); v.sort(function (a, b) { return a - b; }); }
    M.F.parVer = v; M.renderParams(); return true;
  };
  ACT.parBase = function () {
    if (!esMet()) { M.toast('Esta acci\u00f3n es de metodolog\u00eda. Usted entr\u00f3 como ' + M.rolReal() + '.'); return false; }
    if (anios().length) { M.toast('La empresa ya tiene par\u00e1metros cargados.'); return false; }
    var ps = M.PARAMS_DEF();
    Object.keys(ps).forEach(function (ag) { var p = ps[ag]; p.estado = 'Borrador'; p.aprobadoPor = ''; p.aprobadoEl = ''; p.cambios = [{ t: M.iso(M.TODAY), por: M.ME.nombre, txt: 'Valores base cargados: verifique cada fuente antes de aprobar' }]; M.PARAMS[ag] = p; });
    M.F.parVer = null; M.persist(); M.renderParams(); M.toast('Valores base cargados en Borrador: verifique las fuentes y p\u00eddale al socio que los apruebe'); return true;
  };
  ACT.parNuevo = function () {
    if (!esMet()) { M.toast('Esta acci\u00f3n es de metodolog\u00eda. Usted entr\u00f3 como ' + M.rolReal() + '.'); return false; }
    var ags = anios(); if (!ags.length) { M.toast('Cargue primero los valores base.'); return false; }
    var u = ags[ags.length - 1], ag = u + 1, p = JSON.parse(JSON.stringify(M.PARAMS[u]));
    p.ag = ag; p.estado = 'Borrador'; p.aprobadoPor = ''; p.aprobadoEl = ''; p.editadoPor = null; p.editores = []; p.tarPend = false; delete p.reab; delete p.reabHist; delete p.uvtAnterior;
    p.festAnio = ag + 1; p.festivos = L.festivosBase(ag + 1); p.fuentes.festivos = 'Ley 51 de 1983 y decreto de festivos ' + (ag + 1) + ' [Verificar]';
    Object.keys(p.fechas || {}).forEach(function (k) { p.fechas[k] = ''; });
    p.cambios = [{ t: M.iso(M.TODAY), por: M.ME.nombre, txt: 'A\u00f1o creado con las cifras del AG ' + u }];
    M.PARAMS[ag] = p; M.F.parVer = aniosVista().filter(function (a) { return a !== ag; }).slice(-1).concat([ag]);
    M.persist(); M.renderParams(); M.toast('AG ' + ag + ' creado en Borrador con las cifras del AG ' + u + ': revise cada bloque y su fecha de consulta'); return true;
  };

  M.renderParams = function () {
    var box = M.$('#tab-params'), ags = anios(), met = esMet(), html = '';
    var btns = (M.ME.adminEmpresa ? '<button class="btn btn-sm" data-act="ptRoles" id="pt-roles">' + I('users') + 'Roles del equipo</button>' : '') + (met && ags.length ? '<button class="btn btn-sm" data-act="parNuevo" id="par-nuevo">' + I('plus') + 'Nuevo a\u00f1o</button>' : '');
    if (btns) { html += '<div id="par-acciones" style="display:flex;gap:8px;justify-content:flex-end;margin-bottom:10px">' + btns + '</div>'; }
    html += '<div class="note blue" style="margin-bottom:12px">' + I('lock') + '<div>Todas las cifras legales son <b>par\u00e1metros del a\u00f1o con su fuente</b>. Un a\u00f1o en <b>Borrador</b> no permite calcular obligaciones (RN-PT-01). La responsable de metodolog\u00eda propone y el socio aprueba; quien edit\u00f3 no aprueba.</div></div>';
    if (!ags.length) {
      html += '<div class="sec" id="par-vacio" style="text-align:center;padding:28px"><h5 style="font-size:15px;margin:0 0 6px">A\u00fan no hay par\u00e1metros</h5><p class="muted" style="margin:0 0 12px">Se cargan los a\u00f1os 2024 a 2026 en Borrador, con las fuentes que falta verificar marcadas como [Verificar].</p>' + (met ? '<button class="btn btn-primary" data-act="parBase" id="par-base">Cargar valores base</button>' : '<span class="muted" id="par-base-no">Los carga la persona con el rol de metodolog\u00eda.</span>') + '</div>';
      box.innerHTML = html; return;
    }
    var vista = aniosVista();
    if (ags.length > 2) { html += '<div id="par-anios" style="display:flex;gap:6px;align-items:center;flex-wrap:wrap;margin-bottom:12px"><span class="muted" style="font-size:12px">A\u00f1os a la vista (pulse uno para mostrarlo u ocultarlo):</span>' + ags.map(function (ag) { return '<button class="pt-chip' + (vista.indexOf(ag) >= 0 ? ' on' : '') + '" data-act="parVer" data-ag="' + ag + '" id="par-ver-' + ag + '">' + ag + '</button>'; }).join('') + '</div>'; }
    html += '<div class="sec-grid">';
    vista.forEach(function (ag) {
      var p = M.PARAMS[ag], bor = p.estado !== 'Aprobado', ed = bor && met;
      html += '<div class="sec" data-ag="' + ag + '"><div class="sec-h">' + I('settings') + '<h5>A\u00f1o gravable ' + ag + '</h5><span class="sp"></span><span class="pill ' + (bor ? 't-amber' : 't-green') + '" id="par-est-' + ag + '">' + p.estado + '</span></div>';
      html += '<table class="dt"><tbody>' + PCAMPOS.map(function (c) { var v = p[c[0]], tx = typeof v === 'number' ? nfmt(v) : v; return '<tr><td class="ro" style="width:45%">' + c[1] + '</td><td>' + (ed ? '<input class="in" id="par-' + c[0] + '-' + ag + '" data-on="change:param" data-ag="' + ag + '" data-k="' + c[0] + '" value="' + h(tx) + '">' : '<b id="par-' + c[0] + '-' + ag + '">' + h(tx) + '</b>') + '<div class="src-box">' + h(fuenteDe(p, c[2])) + '</div></td></tr>'; }).join('') + '</tbody></table>';
      html += parListas(ag, p, ed) + parCrit(ag, p, ed) + parTarifas(ag, p, ed) + (M.parFuentesHtml ? M.parFuentesHtml(ag, p, ed) : '') + parVence(ag, p) + parCambios(ag, p);
      html += '<div style="display:flex;gap:8px;margin-top:10px;align-items:center" id="par-pie-' + ag + '">' + (bor ? '<span class="muted" style="font-size:12px" id="par-quien-' + ag + '">' + (p.editadoPor ? 'Editado por ' + h(M.user(p.editadoPor).nombre) : 'Sin cambios') + (M.conRolPt() && !esSoc() ? '. Lo aprueba el socio' : '') + '</span><span style="flex:1"></span>' + (M.conRolPt() ? '<button class="btn btn-primary btn-sm" data-act="aprobarParams" data-ag="' + ag + '" id="par-apr-' + ag + '" title="Lo aprueba el socio"' + (esSoc() ? '' : ' disabled') + '>' + I('check') + 'Aprobar par\u00e1metros de ' + ag + '</button>' : '') : '<span class="muted" style="font-size:12px">Aprobado por ' + h(p.aprobadoPor) + ' el ' + h(fdIso(p.aprobadoEl)) + '</span>') + '</div>';
      html += (M.parReabHtml ? M.parReabHtml(ag, p) : '') + '</div>';
    });
    box.innerHTML = html + '</div>';
  };
  ACT.aprobarParams = function (el) {
    var ag = el.getAttribute('data-ag'), p = M.PARAMS[ag];
    if (p.estado === 'Aprobado') { M.toast('El AG ' + ag + ' ya est\u00e1 aprobado.'); return false; }
    if (!esSoc()) { M.toast('Solo el socio (T-SOC) aprueba los par\u00e1metros. Usuario actual: ' + M.rolReal()); return false; }
    var falt = M.parFechasFaltan ? M.parFechasFaltan(p) : [];
    if (falt.length) { M.toast('RN-PT-02: no se aprueba el AG ' + ag + ' sin la fecha de consulta de ' + falt.join(', ')); var s = M.$('#rg-02-est-' + ag); if (s) { s.scrollIntoView({ block: 'center' }); } return false; }
    if (p.reab && p.reab.estado === 'Abierta') {
      if (!p.reab.fuente) { M.toast('Escriba la fuente del cambio antes de aprobar'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
      if (!p.reab.impVisto) { M.toast('Vea primero la lista de impacto'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    }
    if (p.editadoPor === M.ME.id || (p.editores || []).indexOf(M.ME.id) >= 0) { M.toast('Segregaci\u00f3n: quien edit\u00f3 los par\u00e1metros no puede aprobarlos'); return false; }
    if (p.tarPend) { M.toast('Falta la fuente del cambio de tarifas: una tarifa distinta de la que trae la ley necesita la norma que la respalda'); return false; }
    if (!p.festivos.length) { M.toast('El AG ' + ag + ' no tiene festivos: sin ellos los vencimientos quedan mal calculados'); return false; }
    var reab = p.reab && p.reab.estado === 'Abierta' ? p.reab : null;
    p.estado = 'Aprobado'; p.aprobadoPor = M.ME.nombre; p.aprobadoEl = M.iso(M.TODAY); p.editores = []; p.editadoPor = null;
    p.cambios.unshift({ t: M.iso(M.TODAY), por: M.ME.nombre, txt: reab ? 'Aprobado tras reapertura (' + reab.fuente + ')' : 'Par\u00e1metros aprobados' });
    if (M.parRecalcular) { M.parRecalcular(ag, p, reab); }
    M.persist(); M.renderParams(); M.toast('Par\u00e1metros AG ' + ag + ' aprobados: ya se pueden calcular obligaciones');
    return true;
  };

  /* ---------------- Roles del equipo de Precios de Transferencia (lo usa un administrador de la empresa) ---------------- */
  var ROLES_PT = [['', 'Sin rol'], ['T-MET', 'Metodolog\u00eda (T-MET)'], ['T-GER', 'Gerente (T-GER)'], ['T-SOC', 'Socio (T-SOC)'], ['T-DOC', 'Documentador (T-DOC)'], ['T-QA', 'Calidad (T-QA)']];
  var ROL_NOMBRE = { 'T-MET': 'Metodolog\u00eda', 'T-GER': 'Gerente', 'T-SOC': 'Socio', 'T-DOC': 'Documentador', 'T-QA': 'Calidad' };
  function rolesHtml() {
    var us = M.USERS.filter(function (u) { return u.cara === 'firma' && u.activo !== false; }).sort(function (a, b) { return a.nombre.localeCompare(b.nombre, 'es'); });
    return '<table class="dt" id="pt-roles-tbl"><thead><tr><th>Persona</th><th>Rol</th></tr></thead><tbody>' + us.map(function (u) {
      var r = ROLR[u.rol] ? u.rol : '';
      return '<tr data-u="' + u.id + '"><td class="ro"><b>' + h(u.nombre) + '</b><div class="src-box">' + h(u.correo || '') + '</div></td><td><select class="in" id="pt-rol-' + u.id + '" aria-label="Rol de ' + h(u.nombre) + '" data-email="' + h(u.correo || '') + '" data-on="change:ptRol" data-u="' + u.id + '">' + ROLES_PT.map(function (o) { return '<option value="' + o[0] + '"' + (o[0] === r ? ' selected' : '') + '>' + o[1] + '</option>'; }).join('') + '</select></td></tr>';
    }).join('') + '</tbody></table>';
  }
  ACT.ptRoles = function () {
    if (!M.ME.adminEmpresa) { M.toast('Solo un administrador de la empresa asigna los roles de Precios de Transferencia.'); return false; }
    M.modal('<div class="modal-head"><h3>Roles del equipo de Precios de Transferencia</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body" id="pt-roles-body">' + rolesHtml() + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal" id="pt-roles-cerrar">Cerrar</button></div>', 'md');
    return true;
  };
  ON.ptRol = function (el) {
    var u = M.user(el.getAttribute('data-u')), r = el.value;
    if (!M.ME.adminEmpresa) { M.toast('Solo un administrador de la empresa asigna los roles de Precios de Transferencia.'); M.F.rolBloq = (M.F.rolBloq || 0) + 1; return false; }
    if (!u || u.cara !== 'firma') { M.toast('Usuario no encontrado.'); return false; }
    if (r && !ROL_NOMBRE[r]) { M.toast('Rol desconocido.'); return false; }
    u.rol = r || 'T-SIN'; u.rolTxt = r ? ROL_NOMBRE[r] : 'Sin rol en Precios de Transferencia';
    if (M.rolesGuardar) { M.rolesGuardar(); }
    var b = M.$('#pt-roles-body'); if (b) { b.innerHTML = rolesHtml(); }
    if (u.id === M.ME.id) { M.setUser(u.id); }
    M.toast('Rol actualizado.'); return true;
  };
})();
