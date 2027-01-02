/* =====================================================================
   MAQUETA Precios de Transferencia - FICHA DEL ENCARGO (modal con pestanas)
   Resumen | Vinculados | Matriz de operaciones | Formularios del cliente |
   Analisis economico | Flujos y tareas | Sanciones | Bitacora
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;
  var F = M.F = { e: null, tab: 'resumen', bg: null, sanc: { enc: null } };

  /* ---------------- Chequeos automaticos: los calcula el sistema, nadie los aprueba ---------------- */
  M.chequeos = function (e) {
    var mA = L.validarMatriz(e).filter(function (x) { return x.sev === 'A'; });
    var comps = (e.comparables || []).filter(function (c) { return c.estado === 'Aceptado'; });
    var sinFuente = comps.filter(function (c) { return !c.fuente || !c.consulta; });
    var needIL = e.alcance.IL, cuadre = e.obsCuadre && e.obsCuadre.estado === 'Abierta', nOps = (e.operaciones || []).length;
    return [
      { id: 'V-MAT', n: 'Matriz validada', ok: !mA.length && nOps > 0 && !cuadre, motivo: cuadre ? 'Observaci\u00f3n de cuadre abierta: ' + e.obsCuadre.txt : mA.length ? mA.length + ' error(es) A en la matriz (V1/R1125)' : !nOps ? 'La matriz no tiene operaciones' : 'Matriz sin errores bloqueantes' },
      { id: 'V-ANA', n: 'An\u00e1lisis econ\u00f3mico completo', ok: !needIL || (comps.length >= M.opcion(e.ag, 'MinimoComparables') && !sinFuente.length && !!e.justMetodo && !!e.descarte), motivo: !needIL ? 'No obligado a informe local' : comps.length < M.opcion(e.ag, 'MinimoComparables') ? 'Sin comparables aceptados para calcular el rango' : sinFuente.length ? 'Comparables sin fuente o fecha (RN-PT-65)' : !e.justMetodo || !e.descarte ? 'F-C3 sin guardar: falta justificar el m\u00e9todo y descartar los dem\u00e1s (RN-PT-61)' : 'Rango y m\u00e9todo justificados' }
    ];
  };
  M.chequeo = function (e, id) { return M.chequeos(e).filter(function (c) { return c.id === id; })[0]; };

  /* ---------------- Compuertas: cuatro decisiones de una persona, con registro (nota 09) ----------------
     C-ARR arranque (socio) | C-AM archivo maestro (socio) | C-EXT consultas externas (socio o gerente) |
     C-EMI emision (socio distinto del documentador). Cada una: Pendiente, Aprobada o Rechazada. */
  function cuando(x) { return x && x.f ? ' el ' + M.fd(M.parseIso(x.f)) : ''; }
  /* C-AM: el socio decide si los insumos del grupo alcanzan para el informe maestro */
  M.amInsumos = function (e) {
    var gf = M.grupoFalta ? M.grupoFalta(e) : [], out = [{ c: 'RN-PT-33', txt: 'Matriz \u00faltima y directa con su documento soporte', ok: !gf.length, falta: gf.join(', '), duro: true }];
    return out.concat(M.imInsumos ? M.imInsumos(e) : []);
  };
  M.gateAm = function (e) {
    var g = { id: 'C-AM', n: 'Archivo maestro' };
    if (!e.alcance.IM) { g.ok = true; g.na = true; g.estado = 'No aplica'; g.motivo = 'El informe maestro no est\u00e1 en el alcance'; return g; }
    var a = e.amGate, falt = M.amFaltas ? M.amFaltas(e) : [], dv = a && a.devuelta;
    if (a && a.estado === 'Aprobada' && !falt.length) { g.ok = true; g.estado = 'Aprobada'; g.motivo = 'Aprobada por ' + M.user(a.por).nombre + cuando(a) + (a.nota ? ': ' + a.nota : ''); return g; }
    g.ok = false; g.estado = 'Pendiente';
    g.motivo = falt.length ? 'Para aprobar C-AM: ' + falt.join('; ') : dv ? 'Devuelta por ' + M.user(dv.por).nombre + cuando(dv) + ': ' + dv.motivo : 'Falta la aprobaci\u00f3n del socio a los insumos del grupo';
    return g;
  };
  /* C-EXT: socio o gerente autorizan que una persona cargue datos de una fuente externa. La IA no consulta fuentes externas */
  M.gateExt = function (e) {
    var g = { id: 'C-EXT', n: 'Consultas externas' }, x = e.ext;
    if (!x) { g.ok = true; g.na = true; g.estado = 'Sin solicitud'; g.motivo = 'Sin consultas a fuentes externas'; return g; }
    g.estado = x.estado; g.ok = x.estado !== 'Pendiente';
    g.motivo = x.estado === 'Pendiente' ? 'Solicitada por ' + M.user(x.pide).nombre + cuando(x) + ' (' + x.fuente + '): falta que el socio o el gerente decidan'
      : x.estado === 'Aprobada' ? 'Autorizada por ' + M.user(x.por).nombre + cuando({ f: x.fDec }) + ': ' + x.fuente
        : 'Rechazada por ' + M.user(x.por).nombre + cuando({ f: x.fDec }) + ': ' + x.nota;
    return g;
  };
  /* Un hallazgo sigue sin resolver mientras este Abierto o Parcial; Cerrado y Aceptado con motivacion ya no bloquean */
  M.hzAbierto = function (x) { return x.estado === 'Abierto' || x.estado === 'Parcial'; };
  M.hzAcepTxt = function (e) { var n = (e.hallazgos || []).filter(function (x) { return x.estado === 'Aceptado con motivaci\u00f3n'; }).length; return n ? ', con ' + n + ' hallazgo(s) aceptado(s) con motivaci\u00f3n a la vista' : ''; };
  /* Todo lo que debe estar en orden para emitir (y para que una emision aprobada siga valiendo) */
  M.emiFaltas = function (e) {
    var out = [], forms = M.formsCliente(e).filter(function (k) { return e.forms[k].estado !== 'Aceptado'; });
    var hallA = (e.hallazgos || []).filter(function (x) { return x.sev === 'A' && M.hzAbierto(x); });
    if (hallA.length) { out.push('Hallazgos cr\u00edticos sin resolver (RN-PT-92): ' + hallA.map(function (x) { return x.cod || 'sin capa'; }).join(', ')); }
    if (forms.length || !e.arrPor) { out.push('Compuerta C-ARR: ' + (forms.length ? 'Faltan aceptar: ' + forms.join(', ') : 'Formularios aceptados: falta la aprobaci\u00f3n del socio')); }
    M.chequeos(e).forEach(function (c) { if (!c.ok) { out.push(c.n.toLowerCase() + ': ' + c.motivo); } });
    var am = M.gateAm(e), ext = M.gateExt(e);
    if (!am.ok) { out.push('Compuerta C-AM: falta la aprobaci\u00f3n del socio a los insumos del grupo'); }
    if (!ext.ok) { out.push('Hay una consulta externa (C-EXT) sin decidir'); }
    var resid = M.docResiduos ? M.docResiduos(e).length : 0;
    if (resid) { out.push(resid + ' residuo(s) en el documento (RN-PT-88)'); }
    if (e.alcance.IL && M.docEstado && ['Candidato', 'Publicado'].indexOf(M.docEstado(e)) < 0) { out.push('Falta verificar el informe local para que quede en Candidato (RN-PT-86)'); }
    var revF = M.revFalta ? M.revFalta(e) : ''; if (revF) { out.push(revF); }
    if (e.alcance.IM && M.imPendiente) { var ip = M.imPendiente(e); if (ip) { out.push('El informe maestro no es Candidato (RN-PT-86): ' + ip); } }
    if (e.alcance.DI && !e.correccion && (!e.paquete || e.paquete.estado !== 'Generado')) { out.push('Falta generar el paquete 1125'); }
    if (e.alcance.CBC && M.cbcPendiente) { var cp = M.cbcPendiente(e); if (cp) { out.push('Pa\u00eds por pa\u00eds, falta ' + cp); } }
    return out;
  };
  M.gates = function (e) {
    var forms = M.formsCliente(e).filter(function (k) { return e.forms[k].estado !== 'Aceptado'; });
    var nBr = M.nBrechas ? M.nBrechas(e) : 0, sinC = M.formsSinContenido ? M.formsSinContenido(e) : [], falt = e.borrador ? [] : M.emiFaltas(e), cerr = e.presentado || (e.doc && e.doc.pub);
    var emiOk = !!e.aprobadoPor && (cerr || !falt.length);
    return [
      { id: 'C-ARR', n: 'Insumos completos', ok: !forms.length && !sinC.length && !!e.arrPor, estado: !forms.length && !sinC.length && e.arrPor ? 'Aprobada' : 'Pendiente', motivo: forms.length ? 'Faltan aceptar: ' + forms.join(', ') : sinC.length ? 'Figuran aceptados sin lo obligatorio: ' + sinC.join(', ') + ' (RN-PT-40)' : !e.arrPor ? 'Formularios aceptados: falta la aprobaci\u00f3n del socio' + (nBr ? ' \u00b7 ' + nBr + ' brecha(s) admitida(s) a la vista' : '') : 'Aprobada por ' + M.user(e.arrPor).nombre + (nBr ? ' \u00b7 con ' + nBr + ' brecha(s) admitida(s)' : '') },
      M.gateAm(e), M.gateExt(e),
      { id: 'C-EMI', n: 'Emisi\u00f3n', ok: emiOk, estado: emiOk ? 'Aprobada' : 'Pendiente', motivo: emiOk ? 'Aprobado por ' + M.user(e.aprobadoPor).nombre : falt.length ? falt[0].charAt(0).toUpperCase() + falt[0].slice(1) : 'Pendiente firma del socio' }
    ];
  };
  M.gate = function (e, id) { return M.gates(e).filter(function (g) { return g.id === id; })[0]; };

  M.recalc = function (e) {
    var keep = e.alcance; e.alcance = null; M.derivar(e);
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      if (keep && keep[k] && !e.alcance[k] && e.manual && e.manual[k]) { e.alcance[k] = true; }
      if (!e.oblEstado[k]) { e.oblEstado[k] = { estado: 'Pendiente', acuse: '' }; }
      if (e.alcance[k] && e.oblEstado[k].estado === 'No aplica' && !(e.noAplica && e.noAplica[k] && e.noAplica[k].ok)) { e.oblEstado[k].estado = 'Pendiente'; }
      if (!e.alcance[k] && e.oblEstado[k].estado === 'Pendiente') { e.oblEstado[k].estado = 'No aplica'; }
    });
    var col = M.COLUMNAS.indexOf(e.etapa); if (e.etapa !== 'Presentado') { e.avance = Math.max(e.avance || 0, Math.round(col / 6 * 100)); }
    e.sem = L.semaforo(e);
  };

  M.openEnc = function (id, tab) {
    var e = M.enc(id); if (!e) { return; }
    if (F.bg) { M.closeModal(F.bg); }
    var cli = M.ME.cara === 'cliente';
    if (cli && M.cliTabs().map(function (t) { return t[0]; }).indexOf(tab) < 0) { tab = 'formularios'; }
    if (!cli && tab === 'sanciones') { tab = 'resumen'; F.sanc = { enc: null, abrir: true }; }
    F.e = e; F.tab = tab || 'resumen';
    F.bg = M.modal('<div class="fx-wrap"><div class="f-side" id="f-side"></div><div class="f-main"><div class="f-head" id="f-head"></div><div class="f-body" id="f-body"></div></div></div>', 'ficha', function () { F.bg = null; F.e = null; M.refreshAll(); });
    F.bg.classList.toggle('ficha-cli', cli);
    M.refreshFicha();
  };
  M.refreshFicha = function () { if (!F.e) { return; } M.recalc(F.e); if (M.flujoMover && !F.noMover) { M.flujoMover(F.e); } renderSide(); renderHead(); renderBody(); M.persist(); };
  ACT.openEnc = function (el) { M.openEnc(el.getAttribute('data-id'), el.getAttribute('data-tab')); };
  ACT.fTab = function (el) { F.tab = el.getAttribute('data-t'); renderHead(); renderBody(); };

  /* El cliente ve su encargo en 3 pasos, sin el panel interno de la firma */
  var CLI_TABS = [['formularios', 'Entregar informaci\u00f3n', 1], ['entregables', 'Recibir entregables', 2], ['presentacion', 'Confirmar la presentaci\u00f3n', 3]];
  M.CLI_TABS = CLI_TABS;
  /* El invitado externo (C-INV) solo entrega su parte: no ve lo que la firma publica */
  M.sinEntregables = function () { return M.ME.rol === 'C-INV'; };
  M.cliTabs = function () { return CLI_TABS.filter(function (t) { return !(t[0] === 'entregables' && M.sinEntregables()); }); };
  /* Quita los codigos internos (reglas, compuertas) de lo que lee el cliente */
  M.sinCodigos = function (s) { return String(s).replace(/\s*\((?:RN-PT-\d+(?:\s*y\s*RN-PT-\d+)?|KDM-\d+)\)/g, '').replace(/RN-PT-\d+:\s*/g, '').replace(/:\s*RN-PT-\d+/g, '').replace(/\s*\u00b7\s*RN-PT-\d+/g, ''); };
  function renderSide() {
    if (M.ME.cara === 'cliente') { M.$('#f-side').innerHTML = ''; return; }
    var e = F.e, c = M.cliente(e.clienteId), html = '';
    html += '<div class="who-c"><span class="tile" style="background:' + c.color + '">' + h(c.nombre.charAt(0)) + '</span><div><div class="nm">' + h(c.nombre) + '</div><div class="sb">NIT ' + L.nitFmt(c.nit) + ' \u00b7 ' + h(c.ciudad) + '</div></div></div>';
    html += '<div style="display:flex;gap:6px;flex-wrap:wrap">' + L.semHtml(e.sem) + M.estadoPill(e) + (M.arrReaprobar(e) && !M.encSoloLectura(e) ? '<span class="pill t-amber" id="f-reaprobar" title="Se reabri\u00f3 un formulario despu\u00e9s de aprobar el arranque: el socio debe aprobar de nuevo C-ARR">C-ARR requiere re-aprobaci\u00f3n</span>' : '') + (e.reqDian ? '<span class="pill t-rose" id="f-congelado" title="Se atiende en ' + h((M.enc(e.reqDian.atencion) || {}).codigo || '') + '">Requerimiento sobre ' + M.OBL_CORTO[e.reqDian.obl] + ': expediente congelado</span>' : '') + '<span class="pill t-violet">AG ' + e.ag + '</span>' + (e.correccion ? '<span class="pill t-amber">Correcci\u00f3n</span>' : '') + '</div>';
    html += M.novNota ? M.novNota(e) : '';
    html += '<div class="muted" style="font-size:11.5px" id="f-sem-txt">' + h(e.sem.txt) + ' \u00b7 regla de sem\u00e1foro RN-PT-92</div>';
    html += M.limSideHtml ? M.limSideHtml(e) : '';
    html += '<h6>Obligaciones y vencimientos</h6>' + (M.sujOrigenHtml ? M.sujOrigenHtml(e) : '') + (M.opcionHtml ? M.opcionHtml(e) : '') + '<div>';
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      var on = e.alcance[k], st = e.oblEstado[k] || {}, v = M.venceObl(e, k), nt = on && k === 'CBC' && M.cbcModo(e) === 'Notifica' ? ' <span class="src" id="cbc-como" title="Quien solo notifica lo hace en la fecha de la declaraci\u00f3n informativa; diciembre es para quien presenta el informe">' + (e.alcance.DI ? 'va en el F120' : 'por correo') + '</span>' : '';
      html += '<div class="obl-row"><span class="k">' + M.OBL_CORTO[k] + '</span><span>' + (on ? M.fd(v) + nt : '<span class="muted">No aplica</span>') + '</span><span class="sp"></span>' + (on ? M.oblEstPill(e, k) : '') + '</div>';
    });
    html += '</div><div class="src-box">Vence el <b>' + (e.venceOrd ? e.venceOrd + '.\u00ba d\u00eda h\u00e1bil' : M.fd(e.vence)) + '</b>' + (e.venceOrd ? ' de septiembre de ' + (e.ag + 1) : '') + ' por d\u00edgito ' + L.ultimoDigito(c.nit) + ' del NIT \u00b7 D. 2229/2023 art. 1.6.1.13.2.28.' + (e.alcance.CBC ? (M.cbcModo(e) === 'Presenta' ? ' Pa\u00eds por pa\u00eds: presenta el informe, 10.\u00ba h\u00e1bil de diciembre.' : ' Pa\u00eds por pa\u00eds: solo notifica, ' + (e.alcance.DI ? 'dentro de la declaraci\u00f3n informativa' : 'por correo') + ', en esa misma fecha.') : '') + '</div>';
    if (M.ME.cara === 'firma') {
      var ajR = M.ajusteDe && !e.borrador ? M.ajusteDe(e) : null;
      if (ajR && !ajR.dentro && ajR.lado === 'bajo') {
        html += '<div class="note ' + (ajR.conf ? 'amber' : 'red') + '" id="emi-aj" style="margin:8px 0">' + I('alert') + '<div><b>Resultado del estudio: fuera del rango.</b> El indicador de la parte analizada (' + M.num(ajR.ind, 2) + ' %) queda por debajo del rango (de ' + M.num(ajR.r.q1, 2) + ' % a ' + M.num(ajR.r.q3, 2) + ' %, mediana ' + M.num(ajR.r.med, 2) + ' %). ' +
          (ajR.conf ? 'Ajuste a la mediana confirmado por ' + h(M.user(ajR.conf.por).nombre) + ' el ' + M.fd(M.parseIso(ajR.conf.f)) + ': <b>' + M.money(ajR.conf.monto) + '</b> (casilla 86 del 1125). Quien aprueba la emisi\u00f3n la aprueba con esta cifra a la vista, y el cliente la ver\u00e1 en su portal al publicar.' : 'El ajuste a la mediana est\u00e1 sin confirmar' + (ajR.propuesta ? ' (propuesta ' + M.money(ajR.propuesta) + ')' : '') + ': lo confirma quien documenta, en An\u00e1lisis.') + '</div></div>';
      }
      html += '<h6>Chequeos autom\u00e1ticos (los calcula el sistema)</h6><div class="gate-l">' + M.chequeos(e).map(function (c) { return '<div class="gate-it ' + (c.ok ? 'ok' : 'no') + '" data-chk="' + c.id + '"><span class="ic">' + (c.ok ? '\u2713' : '!') + '</span><div><b>' + c.n + '</b><span>' + h(c.motivo) + '</span></div></div>'; }).join('') + '</div>';
    }
    html += equipoHtml(e);
    if (M.novEquipoHtml) { html += M.novEquipoHtml(e); }
    M.$('#f-side').innerHTML = html;
  }
  /* Equipo del encargo: un selector por rol para el gerente y el socio; los demas ven el nombre (PtFicha del real) */
  var EQ = [['Gerente', 'gerenteId', 'T-GER'], ['Socio', 'socioId', 'T-SOC'], ['Documentador', 'docId', 'T-DOC'], ['Calidad', 'qaId', 'T-QA']];
  function actuaron(e, x) {
    var ids = [];
    if (x[0] === 'Calidad') { (e.hallazgos || []).forEach(function (y) { if (!y.auto) { ids.push(y.por); } ids.push(y.cerradoPor); }); (e.revisiones || []).forEach(function (r) { if (!r.previa) { ids.push(r.por); } }); }
    if (x[0] === 'Documentador') { var nd = (e.doc && e.doc.nodos) || {}; Object.keys(nd).forEach(function (c) { ids.push(nd[c].por); }); }
    return ids.filter(function (id, i) { var u = id && M.user(id); return u && u.rol === x[2] && id !== e[x[1]] && ids.indexOf(id) === i; }).map(function (id) { return M.user(id).nombre; });
  }
  function equipoHtml(e) {
    var gest = M.ME.cara === 'firma' && (M.ME.rol === 'T-GER' || M.ME.rol === 'T-SOC') && !M.encSoloLectura(e);
    return '<h6>Equipo</h6><div class="who" id="f-equipo">' + EQ.map(function (x) {
      var u = e[x[1]] ? M.user(e[x[1]]) : null, ops = M.USERS.filter(function (q) { return q.rol === x[2] && (q.activo !== false || q === u); }), act = actuaron(e, x);
      var ctl = gest ? '<select class="in" id="eq-' + x[0] + '" data-on="change:eqAsignar" data-rol="' + x[0] + '" style="flex:1;min-width:0;padding:3px 6px;font-size:12px">' + (u ? '' : '<option value="">Sin asignar</option>') + ops.map(function (q) { return '<option value="' + q.id + '"' + (q === u ? ' selected' : '') + '>' + h(q.nombre) + '</option>'; }).join('') + '</select>' : '<span>' + (u ? h(u.nombre) : 'Sin asignar') + '</span>';
      return '<div class="pt-eq" style="display:flex;gap:8px;align-items:center;font-size:12px"><span class="muted" style="width:90px">' + x[0] + '</span>' + ctl + '</div>' +
        (act.length ? '<div class="src" data-actuo="' + x[0] + '" title="El rol permite trabajar sin estar asignado; la asignaci\u00f3n decide a qui\u00e9n se avisa">' + (x[0] === 'Calidad' ? 'Revis\u00f3: ' : 'Escribi\u00f3 el informe: ') + h(act.join(', ')) + '</div>' : '');
    }).join('') + '</div>';
  }
  ON.eqAsignar = function (el) {
    var e = F.e, rol = el.getAttribute('data-rol'), x = EQ.filter(function (q) { return q[0] === rol; })[0], id = el.value, antes = e[x[1]], u = M.user(id);
    if (M.ME.rol !== 'T-GER' && M.ME.rol !== 'T-SOC') { M.toast('Solo el gerente o el socio asignan el equipo'); M.refreshFicha(); return false; }
    if (!u || u.rol !== x[2]) { M.toast('Esa persona no tiene el rol de ' + rol.toLowerCase()); M.refreshFicha(); return false; }
    if (antes === id) { return true; }
    e[x[1]] = id;
    M.PROGS.forEach(function (p) { if (p.encId !== e.id || (p.responsableId && p.responsableId !== antes)) { return; } if (rol === (p.obl === 'IL' || p.obl === 'IM' ? 'Documentador' : 'Gerente')) { p.responsableId = id; } });
    M.log(e, 'Equipo: ' + rol + ' = ' + u.nombre); M.refreshFicha(); M.toast('Equipo: ' + rol + ' = ' + u.nombre); return true;
  };
  /* Las 11 pestanas de la ficha, siempre a la vista y en este orden (PtFicha del real) */
  var TABS = [['resumen', 'Resumen', 'eye'], ['vinculados', 'Vinculados', 'users'], ['matriz', 'Matriz de operaciones', 'sheet'], ['analisis', 'An\u00e1lisis econ\u00f3mico', 'chart'], ['documento', 'Documento', 'file'], ['calidad', 'Calidad', 'check'], ['emision', 'Emisi\u00f3n y entregables', 'download'], ['maestro', 'Maestro y pa\u00eds por pa\u00eds', 'globe'], ['formularios', 'Formularios', 'form'], ['flujos', 'Flujos y tareas', 'repeat'], ['bitacora', 'Bit\u00e1cora', 'history']];
  M.FICHA_TABS = TABS;
  /* "Aprobar C-ARR" solo lo ve el socio y solo antes del arranque; si no se puede, queda deshabilitado con el motivo al lado */
  function arrBtn(e) {
    if (M.ME.rol !== 'T-SOC' || ['Activo', 'En recolecci\u00f3n', 'En validaci\u00f3n'].indexOf(M.encEstado(e)) < 0) { return ''; }
    var fa = M.arrFaltaVer(e);
    return '<button class="btn btn-sm btn-primary" data-act="fArr" id="f-arr"' + (fa ? ' disabled title="' + h(fa) + '"' : '') + '>' + I('gate') + 'Aprobar C-ARR</button><span class="muted" id="f-arr-falta" style="font-size:12px;align-self:center">' + h(fa) + '</span>';
  }
  function renderHeadCli() {
    var e = F.e, c = M.cliente(e.clienteId);
    var html = '<div class="f-top"><div style="flex:1"><div class="f-title">' + h(M.encTitulo(e)) + '</div><div class="f-meta"><span class="chip">' + I('building') + h(c.nombre) + '</span><span class="chip">' + I('calendar') + (e.correccion ? 'Fecha acordada: ' : 'Presentaci\u00f3n ante la DIAN: ') + M.fd(e.vence) + '</span>' + (M.limCliChip ? M.limCliChip(e) : '') + (M.novPill ? M.novPill(e) : '') + '</div></div>';
    html += '<button class="btn btn-sm" data-act="closeTop">' + I('chevl') + 'Mis encargos</button><button class="modal-x" data-act="closeTop">' + I('x') + '</button></div>';
    html += '<div class="f-tabs">' + M.cliTabs().map(function (t, i) { return '<button class="f-tab ' + (F.tab === t[0] ? 'on' : '') + '" data-act="fTab" data-t="' + t[0] + '"><b class="n">' + (i + 1) + '</b>' + t[1] + '</button>'; }).join('') + '</div>';
    M.$('#f-head').innerHTML = html;
  }
  function renderHead() {
    if (M.ME.cara === 'cliente') { return renderHeadCli(); }
    var e = F.e, cl = M.ME.cara === 'cliente';
    var tabs = TABS;
    var html = '<div class="f-top"><div style="flex:1"><span class="code">' + e.codigo + '</span><div class="f-title">' + h(M.cliente(e.clienteId).nombre) + ' \u00b7 AG ' + e.ag + (e.correccion ? ' \u00b7 correcci\u00f3n' : '') + '</div>';
    html += '<div class="f-meta"><span class="chip">' + I('globe') + (e.grupoMultinacional ? 'Grupo multinacional' : 'Sin grupo multinacional') + '</span>' + (e.matriz ? '<span class="chip">' + I('building') + h(e.matriz) + '</span>' : '') + '<span class="chip">' + I('dollar') + M.money(M.opsTotal(e)) + ' en operaciones</span>' + (e.borrador ? '<span class="pill t-amber" id="f-borrador">Borrador \u00b7 por activar</span>' : '') + (M.novPill ? M.novPill(e) : '') + '</div></div>';
    html += '<button class="modal-x" data-act="closeTop">' + I('x') + '</button></div>';
    if (!cl && M.encSoloLectura(e)) { html += M.cierreBarra(e); } else if (!cl) {
      html += '<div class="f-actions">' + (M.novBtns ? M.novBtns(e) : '') + (e.borrador ? '<button class="btn btn-sm btn-primary" data-act="fActivar" id="f-activar">' + I('zap') + 'Activar encargo</button>' : '') + '<button class="btn btn-sm" data-act="fRecalc" id="f-recalc">' + I('calc') + 'Recalcular obligaciones</button>' + arrBtn(e) + '<button class="btn btn-sm btn-ghost" data-act="fPaquete">' + I('download') + 'Paquete 1125 (simulado)</button></div>';
    }
    html += '<div class="f-tabs">' + tabs.map(function (t) { return '<button class="f-tab ' + (F.tab === t[0] ? 'on' : '') + '" data-act="fTab" data-t="' + t[0] + '">' + I(t[2]) + t[1] + '</button>'; }).join('') + '</div>';
    M.$('#f-head').innerHTML = html;
  }
  ACT.closeTop = function () { if (F.bg) { M.closeModal(F.bg); } };
  function renderBody() {
    var fn = { resumen: tResumen, vinculados: tVinc, matriz: tMatriz, formularios: M.tForms, analisis: tAnalisis, documento: M.tDoc, calidad: function (e) { return M.tCalidad(e); }, emision: function (e) { return M.tEmision(e); }, maestro: function (e) { return M.tMaestro(e); }, flujos: tFlujos, bitacora: tBit, entregables: tEntCli, presentacion: tPresCli }[F.tab];
    if (!fn) { F.tab = M.ME.cara === 'cliente' ? 'formularios' : 'resumen'; fn = M.ME.cara === 'cliente' ? M.tForms : tResumen; }
    if (M.ME.cara === 'cliente' && F.tab === 'entregables' && M.sinEntregables()) { F.tab = 'formularios'; fn = M.tForms; }
    var html = fn(F.e);
    M.$('#f-body').innerHTML = M.ME.cara === 'cliente' ? M.sinCodigos(html) : html;
  }
  M.renderFichaBody = renderBody;

  /* ---------------- Cara cliente: paso 2 (entregables) y paso 3 (presentacion) ---------------- */
  function partesEnt(e) { var s = M.entregablesHtml(e), i = s.indexOf('<div class="sec" id="acuses"'); return i < 0 ? [s, ''] : [s.slice(0, i), s.slice(i)]; }
  M.partesEnt = partesEnt;
  function tEntCli(e) {
    return '<div class="note blue" style="margin-bottom:12px">' + I('download') + '<div>Cuando la firma termine el an\u00e1lisis publica aqu\u00ed el informe y los archivos para presentar. Desc\u00e1rguelos con un enlace temporal.</div></div>' + partesEnt(e)[0];
  }
  function tPresCli(e) {
    var pub = !!(M.pubActual ? M.pubActual(e) : e.doc && e.doc.pub);
    return '<div class="note blue" style="margin-bottom:12px">' + I('check') + '<div>' + (pub ? 'Usted presenta ante la DIAN; el sistema no presenta. Despu\u00e9s cargue aqu\u00ed el acuse de cada obligaci\u00f3n con su archivo, n\u00famero y fecha. Con todos los acuses el encargo queda Presentado.' : 'Este paso se habilita cuando la firma publique los entregables; antes no hay nada que presentar ni acuses que cargar.') + '</div></div>' + partesEnt(e)[1] + '<div style="display:flex;gap:8px;flex-wrap:wrap;margin-top:8px">' + (M.novEquipoHtml ? M.novEquipoHtml(e) : '') + '</div>';
  }

  /* ---------------- Resumen ---------------- */
  function tResumen(e) {
    var s = e.suj, p = L.param(e.ag), der = e.corrigeDe && e.correccion ? e.correccion.obl : e.atiendeReq ? e.atiendeReq.obl : '', html = '<div class="sec-grid">' + (M.ME.cara === 'firma' && M.pulsoHtml ? M.pulsoHtml(e) : '');
    html += '<div class="sec full"><div class="sec-h">' + I('calc') + '<h5>\u00bfPor qu\u00e9 tiene estas obligaciones?</h5><span class="sp"></span><span class="src" title="Fuente: ' + h(p.fuentes.uvt) + '">UVT ' + e.ag + ' = ' + M.money(p.uvt) + '</span></div>' + (M.ME.cara === 'firma' ? '<div class="fx" id="f-cifras" style="margin-bottom:10px">' + cifraHtml(e, 'patrimonio', 'Patrimonio bruto (COP)') + cifraHtml(e, 'ingresos', 'Ingresos brutos (COP)') + '</div>' : '') + (der ? '<div class="note" id="obl-unica" style="margin-bottom:10px"><div>Este encargo solo trabaja la obligaci\u00f3n <b>' + h(M.OBL_TXT[der]) + '</b>. Las dem\u00e1s se muestran como referencia: se atienden en el encargo original.</div></div>' : '') + '<div class="obl-grid" id="obl-grid">';
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      var o = s.obligaciones[k], on = e.alcance[k];
      html += '<div class="oblcard ' + (on ? '' : 'off') + '" data-obl="' + k + '"><span class="big">' + M.OBL_CORTO[k] + '</span><div><div class="t">' + M.OBL_TXT[k] + (k === 'CBC' && on ? ' \u00b7 ' + o.modo : '') + '</div><div class="s">' + h(o.motivo) + '</div><div class="src-box">Fuente: <b>' + h(o.fuente) + '</b></div></div></div>';
    });
    html += '</div></div>';
    if (M.ME.cara === 'firma') { html += (M.despuesHtml ? M.despuesHtml(e) : '') + tCalc(e); }
    html += '<div class="sec full"><div class="sec-h">' + I('sheet') + '<h5>Sujeci\u00f3n por tipo de operaci\u00f3n (tope ' + M.num(p.topeTipo) + ' UVT; parte JNC ' + M.num(p.topeJnc) + ' UVT)</h5></div><table class="dt"><thead><tr><th>Tipo</th><th class="num">Monto base</th><th class="num">UVT</th><th class="num">Parte JNC (UVT)</th><th>Resultado</th></tr></thead><tbody>';
    s.tipos.forEach(function (t) { html += '<tr><td class="ro">' + h(L.tipoTxt(t.tipo)) + (L.esPrestamo(t.tipo) ? ' <span class="src" title="Los pr\u00e9stamos se miden por el principal (DUR 1.2.2.1.2)">principal</span>' : '') + '</td><td class="ro num">' + M.money(t.total) + '</td><td class="ro num">' + M.num(t.uvt) + '</td><td class="ro num">' + M.num(t.jncUvt) + '</td><td class="ro">' + (t.documenta ? '<span class="pill t-blue">Documenta en IL</span>' : t.incompleta ? '<span class="pill t-amber">Incompleta</span>' : '<span class="pill t-slate">Solo se declara</span>') + ' <span class="muted">' + h(t.motivo) + '</span></td></tr>'; });
    html += '</tbody></table>' + (M.criterioHtml ? M.criterioHtml(e) : '') + '</div>';
    html += '<div class="sec"><div class="sec-h">' + I('gauge') + '<h5>Avance</h5></div>' + M.barHtml(e.avance) + M.estadoCadena(e) + '</div>';
    if (M.ME.cara !== 'firma') { html += M.entregablesHtml(e); }
    html += '</div>';
    return html;
  }
  /* Patrimonio e ingresos del ano: los cambian el gerente o el socio, con los parametros aprobados */
  function cifraHtml(e, campo, rot) {
    var p = L.param(e.ag), puede = (M.ME.rol === 'T-GER' || M.ME.rol === 'T-SOC') && !M.encSoloLectura(e) && !!p && p.estado === 'Aprobado';
    return '<div class="fld w3"><label for="cif-' + campo + '">' + rot + '</label><input class="in num" id="cif-' + campo + '" inputmode="numeric" data-on="change:cifraEnc" data-f="' + campo + '" value="' + M.num(e[campo] || 0) + '"' + (puede ? '' : ' disabled') + '><span class="help">' + M.num(L.uvt(e[campo] || 0, e.ag)) + ' UVT</span></div>';
  }
  ON.cifraEnc = function (el) {
    var e = F.e, f = el.getAttribute('data-f'), nom = f === 'patrimonio' ? 'Patrimonio bruto' : 'Ingresos brutos', txt = String(el.value).trim(), antes = e[f] || 0;
    if (M.ME.rol !== 'T-GER' && M.ME.rol !== 'T-SOC') { M.toast('Solo el gerente o el socio cambian las cifras y el grupo'); M.refreshFicha(); return false; }
    if (!/^\$?[\d.\s]+$/.test(txt)) { M.toast('Escriba un valor en pesos, sin decimales'); M.refreshFicha(); return false; }
    var n = Number(txt.replace(/[^\d]/g, ''));
    if (!n) { M.toast(nom + ': debe ser mayor que cero'); M.refreshFicha(); return false; }
    if (n === antes) { M.refreshFicha(); return true; }
    e[f] = n; M.log(e, nom + ': ' + M.money(antes) + ' -> ' + M.money(n)); M.refreshFicha(); M.toast(nom + ': ' + M.money(antes) + ' -> ' + M.money(n)); return true;
  };
  ACT.fRecalc = function () { M.recalc(F.e); M.log(F.e, 'Obligaciones recalculadas con par\u00e1metros AG ' + F.e.ag); M.refreshFicha(); M.toast('Obligaciones recalculadas: ' + ['DI', 'IL', 'IM', 'CBC'].filter(function (k) { return F.e.alcance[k]; }).map(function (k) { return M.OBL_CORTO[k]; }).join(', ')); };
  /* El registro del hallazgo, su cierre parcial, la aceptacion motivada y el informe de revision viven en calidad.js */
  M.HZ_TIPOS = { 'AL-DI': 'Informe local distinto a la declaraci\u00f3n (cotejo AL-DI)', RANGO: 'Rango o tabla de comparables', CIFRA: 'Cifra sin fuente', RESIDUO: 'Residuo en el texto', FORMATO: 'Formato y presentaci\u00f3n', INSUMO: 'Insumo incompleto del cliente' };
  ACT.closeHallazgo = function (el) {
    var x = F.e.hallazgos.filter(function (y) { return y.id === el.getAttribute('data-id'); })[0];
    if (M.ME.rol === 'T-QA' && M.ME.id === F.e.docId) { M.log(F.e, 'Intento bloqueado por segregaci\u00f3n: ' + M.ME.nombre + ' quiso cerrar un hallazgo sobre su propio trabajo'); M.persist(); M.toast('Segregaci\u00f3n: nadie revisa ni aprueba lo que \u00e9l mismo hizo'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (M.ME.rol !== 'T-QA') { M.toast('Solo Calidad (T-QA) cierra un hallazgo, con evidencia de la correcci\u00f3n. Usuario actual: ' + M.ME.rolTxt); return false; }
    var ris = '<option value="">(opcional)</option>' + (F.e.expediente || []).map(function (r) { return '<option value="' + r.ri + '">' + r.ri + ' \u00b7 ' + h(r.nombre) + '</option>'; }).join('');
    M.modal('<div class="modal-head"><h3>Cerrar con evidencia \u00b7 ' + (x.cod || x.sev) + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><p class="muted" style="margin:0 0 10px">' + h(x.txt) + ' (' + x.ri + ')</p><div class="fx"><div class="fld w6"><label>Evidencia de la correcci\u00f3n <span class="req">*</span></label><textarea class="in" id="hc-ev" placeholder="Qu\u00e9 se corrigi\u00f3 y d\u00f3nde se ve"></textarea></div><div class="fld w3"><label>Soporte en el expediente</label><select class="in" id="hc-ri">' + ris + '</select></div></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="saveCierre" data-id="' + x.id + '" id="hc-ok">Guardar</button></div>', 'sm');
    return true;
  };
  ACT.saveCierre = function (el) {
    var x = F.e.hallazgos.filter(function (y) { return y.id === el.getAttribute('data-id'); })[0], ev = M.$('#hc-ev').value.trim(), ri = M.$('#hc-ri').value;
    if (!ev) { M.$('#hc-ev').closest('.fld').classList.add('err'); M.toast('Sin evidencia de la correcci\u00f3n el hallazgo no se cierra'); return false; }
    x.estado = 'Cerrado'; x.evidencia = ev + (ri ? ' (' + ri + ')' : ''); x.cerradoPor = M.ME.id; x.fCierre = M.iso(M.TODAY);
    M.log(F.e, 'Hallazgo ' + (x.cod ? x.cod + ' (' + x.sev + ')' : x.sev) + ' cerrado por ' + M.ME.nombre + ' con evidencia: ' + x.evidencia); M.closeModal(); M.refreshFicha(); M.toast('Hallazgo cerrado; sem\u00e1foro: ' + F.e.sem.c);
    return true;
  };
  /* ---------------- Compuerta C-ARR: la decide el socio DEL ENCARGO (la suplencia cubre la emision, no esta compuerta) ---------------- */
  M.arrReaprobar = function (e) { return !!(e && e.arrReq && !e.arrPor && !e.borrador); };
  /* Lo que falta para aprobar, como lo dice el real (PtInsumos.FaltaArr) */
  M.arrFalta = function (e) {
    var pend = M.formsPend(e); if (pend.length) { return 'Faltan aceptar: ' + pend.join(', '); }
    var sinC = M.formsSinContenido(e); if (sinC.length) { return 'Figuran aceptados sin lo obligatorio: ' + sinC.join(', ') + ' (RN-PT-40)'; }
    return '';
  };
  M.arrFaltaVer = function (e) { return !e.socioId ? 'Asigne primero el socio del encargo' : M.ME.id !== e.socioId ? 'La decide el socio de este encargo' : M.arrFalta(e); };
  M.arrDecide = function (e) {
    if (M.ME.rol !== 'T-SOC') { M.toast('Solo el socio decide la compuerta C-ARR. Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt)); return false; }
    if (!e.socioId) { M.toast('Asigne primero el socio del encargo'); return false; }
    if (M.ME.id !== e.socioId) { M.toast('Solo ' + M.user(e.socioId).nombre + ', socio de este encargo, decide C-ARR'); F.nvBloq = (F.nvBloq || 0) + 1; return false; }
    return true;
  };
  function arrHistoria(e) {
    var out = [];
    (e.arrHist || []).forEach(function (x) {
      out.push({ a: 'Aprobada', por: x.aprobo, f: x.fAprobo || '', nota: '' });
      out.push({ a: x.req ? 'Requiere re-aprobaci\u00f3n' : 'Revertida', por: x.revirtio, f: x.f, nota: x.motivo });
    });
    if (e.arrPor) { out.push({ a: 'Aprobada', por: e.arrPor, f: e.arrF || '', nota: '' }); }
    return out;
  }
  /* Bloque de la compuerta, arriba de la pestana Formularios (PtFormularios del real) */
  M.arrBloqueHtml = function (e) {
    if (M.ME.cara !== 'firma' || e.borrador) { return ''; }
    var ap = !!e.arrPor, re = M.arrReaprobar(e), est = ap ? 'Aprobada' : re ? 'Reaprobar' : 'Pendiente', soc = M.ME.rol === 'T-SOC' && M.ME.id === e.socioId, ro = M.encSoloLectura(e) || !!e.lateral;
    var falta = M.arrFalta(e), brs = M.brechasDe(e), hist = arrHistoria(e), nBr = M.nBrechas ? M.nBrechas(e) : 0;
    var bloqueo = falta || 'Formularios aceptados: falta ' + (re ? 'volver a aprobarla: cambi\u00f3 un insumo despu\u00e9s de la aprobaci\u00f3n' : 'la aprobaci\u00f3n del socio') + (nBr ? ' \u00b7 ' + nBr + ' brecha(s) admitida(s) a la vista' : '');
    var html = '<div class="sec" id="arr" data-arr="' + est + '" style="margin-bottom:14px"><div class="sec-h">' + I('lock') + '<h5>Compuerta C-ARR: arranque del estudio</h5><span class="pill ' + (ap ? 't-green' : re ? 't-rose' : 't-amber') + '" id="arr-pill">' + (ap ? 'Aprobada' : re ? 'Requiere re-aprobaci\u00f3n' : 'Pendiente') + '</span><span class="sp"></span>' +
      (soc && !ro && !ap ? '<button class="btn btn-sm btn-primary" data-act="fArr" id="arr-aprobar"' + (falta ? ' disabled title="' + h(falta) + '"' : '') + '>Aprobar C-ARR</button>' : '') + (M.novArrBtn ? M.novArrBtn(e) : '') + '</div>';
    html += '<div class="muted" id="arr-estado" style="font-size:12.5px">' + (ap ? 'Aprobada por ' + h(M.user(e.arrPor).nombre) + (e.arrF ? ' el ' + M.fd(M.parseIso(e.arrF)) : '') + '.' : ro ? 'El encargo est\u00e1 en solo consulta.' : h(bloqueo) + '.') + '</div>';
    if (brs.length) { html += '<div class="src-box" id="arr-brechas">Brechas admitidas: ' + brs.map(function (b) { return b.k + ' \u00b7 ' + h(b.l); }).join('; ') + '</div>'; }
    if (hist.length > 1) { html += '<div id="arr-hist" style="margin-top:8px">' + hist.map(function (x) { return '<div class="src"><b>' + x.a + '</b> ' + h((M.user(x.por) || {}).nombre || '') + (x.f ? ' \u00b7 ' + M.fd(M.parseIso(x.f)) : '') + (x.nota ? ' ' + h(x.nota) : '') + '</div>'; }).join('') + '</div>'; }
    return html + '</div>';
  };
  ACT.fArr = function () {
    var e = F.e;
    if (!M.arrDecide(e)) { return false; }
    if (e.arrPor) { M.toast('C-ARR ya fue aprobada por ' + M.user(e.arrPor).nombre); return false; }
    var pend = M.formsPend(e);
    if (pend.length) { M.toast('C-ARR bloqueada: ' + pend.map(function (k) { return k + ' ' + e.forms[k].estado.toLowerCase(); }).join(', ') + '. Sin los formularios aceptados no hay arranque'); return false; }
    var sinC = M.formsSinContenido(e);
    if (sinC.length) { M.log(e, 'Intento bloqueado: C-ARR con ' + sinC.join(', ') + ' aceptado(s) sin lo obligatorio diligenciado (RN-PT-40)'); M.persist(); M.toast('C-ARR bloqueada: ' + sinC.join(', ') + ' figura(n) aceptado(s) sin lo obligatorio diligenciado. Un formulario con solo el encabezado no da arranque (RN-PT-40).'); return false; }
    /* La compuerta se decide en la pestana Formularios: el boton de la cabecera lleva alla */
    if (F.tab !== 'formularios') { F.tab = 'formularios'; if (M.formReset) { M.formReset(); } renderHead(); M.renderFichaBody(); }
    var brs = M.brechasDe(e);
    if (brs.length) {
      /* Con brechas el socio decide con la limitacion a la vista: resumen antes de aprobar */
      var nas = M.FORM_KEYS.filter(function (k) { return e.forms[k].estado === 'No aplica'; });
      var body = '<p style="margin:0 0 8px;font-size:13px">El arranque se aprueba con <b>' + brs.length + ' brecha(s)</b>: documentos que el cliente declar\u00f3 que no existen y que la firma admiti\u00f3. El estudio sale con esa limitaci\u00f3n.</p>' + brs.map(function (b) { return '<div class="obl-row" data-arrbr="' + b.k + '-' + b.q + '"><span class="pill t-amber">' + b.k + '</span><span><b>' + M.h(b.l) + '</b><br><span class="src">' + M.h(b.m) + (b.por ? ' \u00b7 admitida por ' + M.h(M.user(b.por).nombre) : '') + '</span></span></div>'; }).join('') + (nas.length ? '<div class="muted" style="font-size:12px;margin-top:8px">No aplican: ' + nas.map(function (k) { return k + ' (' + M.h(e.forms[k].motivoNa || 'sin motivo') + ')'; }).join('; ') + '.</div>' : '');
      M.modal('<div class="modal-head"><h3>Aprobar el arranque de ' + e.codigo + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body" id="arr-resumen">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="fArrOk" id="arr-ok">' + I('gate') + 'Aprobar con estas brechas</button></div>', 'md');
      return true;
    }
    return arrAprobar(e);
  };
  function arrAprobar(e) {
    e.arrPor = M.ME.id; e.arrF = M.iso(M.TODAY); e.arrReq = false; if (M.COLUMNAS.indexOf(e.etapa) <= 2) { e.etapa = M.COLUMNAS[3]; M.moveTasksTo(e, 3); }
    M.log(e, 'Compuerta C-ARR aprobada por ' + M.ME.nombre + (M.nBrechas(e) ? ' con ' + M.nBrechas(e) + ' brecha(s) admitida(s) a la vista: ' + M.brechasDe(e).map(function (b) { return b.k + ' \u00b7 ' + b.l; }).join('; ') : '') + ': arranque aprobado');
    M.refreshFicha(); M.toast('C-ARR aprobada: el encargo queda en Arranque aprobado'); return true;
  }
  ACT.fArrOk = function (el) {
    var e = F.e;
    if (M.ME.rol !== 'T-SOC' || M.ME.id !== e.socioId) { M.toast('Solo ' + M.user(e.socioId).nombre + ', socio de este encargo, decide C-ARR'); return false; }
    if (e.arrPor || M.formsPend(e).length || M.formsSinContenido(e).length) { M.closeModal(el.closest('.modal-bg')); return false; }
    M.closeModal(el.closest('.modal-bg')); return arrAprobar(e);
  };
  ACT.fAprobar = function () {
    var e = F.e;
    if (M.ME.rol !== 'T-SOC') { M.toast('Solo el socio del encargo decide la emisi\u00f3n (C-EMI). Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt)); return false; }
    if (M.ME.id === e.docId) { M.toast('Segregaci\u00f3n de funciones (RN-PT-93): nadie revisa ni aprueba lo que hizo'); return false; }
    if (e.aprobadoPor) { M.toast('La emisi\u00f3n ya fue aprobada por ' + M.user(e.aprobadoPor).nombre); return false; }
    var falt = M.emiFaltas(e);
    if (falt.length) { M.toast('C-EMI bloqueada: ' + falt.join('. ')); M.log(e, 'Intento de aprobar la emisi\u00f3n bloqueado: ' + falt.join('; ')); M.persist(); return false; }
    e.emiDevuelta = null; e.aprobadoPor = M.ME.id; e.emiF = M.iso(M.TODAY); e.emiHuella = M.emiHuella ? M.emiHuella(e) : null; e.etapa = 'Aprobaci\u00f3n (C-EMI)'; var ajE = M.ajusteDe ? M.ajusteDe(e) : null; M.log(e, 'Emisi\u00f3n aprobada por ' + M.ME.nombre + ' (C-EMI)' + M.hzAcepTxt(e) + (ajE && ajE.conf && ajE.conf.monto > 0 ? ', con el ajuste a la mediana de ' + M.money(ajE.conf.monto) + ' a la vista' : '')); M.moveTasksTo(e, 5); M.refreshFicha(); M.toast('Compuerta C-EMI aprobada');
    return true;
  };
  /* La firma no presenta ante la DIAN ni registra acuses: presenta el cliente y carga el soporte (doc.js, acuses) */
  ACT.fPaquete = function () {
    var e = F.e, q = F.paqReq || { concepto: M.xmlConcepto(e), num: M.paqSiguiente(e) }, v = e.paquete;
    if (v) { if (v.estado === 'Generado') { v.estado = 'Desactualizado'; v.cayo = M.iso(M.TODAY); v.motivo = 'Lo reemplaza el paquete ' + q.num; } (e.paquetes = e.paquetes || []).push(v); }
    e.paquete = { estado: 'Generado', f: M.iso(M.TODAY), n: (e.operaciones || []).length, num: q.num, concepto: q.concepto, por: M.ME.nombre };
    var arch = M.xmlNombre(e);
    M.toast('Paquete 1125 n.\u00ba ' + q.num + ' generado: ' + e.paquete.n + ' registro(s), archivo ' + arch);
    M.log(e, 'Paquete 1125 n.\u00ba ' + q.num + ' generado: ' + e.paquete.n + ' registro(s), archivo ' + arch); M.persist(); if (F.tab === 'matriz') { renderBody(); }
    return true;
  };

  /* ---------------- Vinculados ---------------- */
  function tVinc(e) {
    var html = '<div class="form-head"><h5 style="margin:0;font-size:14px">Vinculados del encargo</h5><span class="sp"></span><button class="btn btn-sm btn-primary" data-act="addVinc" id="v-add">' + I('plus') + 'Vinculado</button></div>';
    html += '<table class="dt mtx" id="tab-vinc"><thead><tr><th>Nombre</th><th>Persona</th><th>Pa\u00eds</th><th>Tipo de vinculaci\u00f3n</th><th>Tax ID</th><th>Ciudad</th><th>Alertas</th><th></th></tr></thead><tbody>';
    e.vinculados.forEach(function (v, i) {
      var jnc = L.isJnc(v.pais, F.e.ag), paises = L.PAISES.indexOf(v.pais) < 0 ? L.PAISES.concat([v.pais]) : L.PAISES, nat = +v.persona === 2;
      var sinOps = !(e.operaciones || []).some(function (o) { return o.vinculadoId === v.id; }), ck = claveTax(v.taxId), otro = ck ? e.vinculados.slice(0, i).filter(function (q) { return claveTax(q.taxId) === ck; })[0] : null;
      html += '<tr data-vid="' + v.id + '"><td><input class="in" value="' + h(v.nombre) + '" data-on="change:vinc" data-f="nombre"></td><td><select class="in" data-on="change:vinc" data-f="persona" aria-label="Tipo de persona"><option value="1"' + (nat ? '' : ' selected') + '>Jur\u00eddica</option><option value="2"' + (nat ? ' selected' : '') + '>Natural</option></select>' + (nat ? NAT.map(function (q) { return '<input class="in" style="margin-top:4px" maxlength="60" placeholder="' + q[1] + '" value="' + h(v[q[0]] || '') + '" data-on="change:vinc" data-f="' + q[0] + '">'; }).join('') : '') + '</td><td><select class="in" data-on="change:vinc" data-f="pais">' + paises.map(function (p) { return '<option ' + (p === v.pais ? 'selected' : '') + '>' + h(p) + '</option>'; }).join('') + '</select></td>';
      html += '<td><select class="in" data-on="change:vinc" data-f="tipoVinc">' + Object.keys(L.VINC).map(function (k) { return '<option value="' + k + '" ' + (+k === +v.tipoVinc ? 'selected' : '') + '>' + k + ' \u00b7 ' + L.VINC[k] + '</option>'; }).join('') + '</select></td>';
      html += '<td class="' + (v.taxId || v.sinId ? '' : 'cell-bad') + '"><input class="in" value="' + h(v.taxId) + '" placeholder="Obligatorio" data-on="change:vinc" data-f="taxId"></td><td><input class="in" value="' + h(v.ciudad) + '" data-on="change:vinc" data-f="ciudad"></td>';
      html += '<td class="ro">' + (jnc ? '<span class="flag-jnc" title="Lista del DUR 1.2.2.5.1">JNC</span> ' : '') + (sinOps ? ' <span class="pill t-slate" data-sinops="' + v.id + '" title="No cuenta en los cruces de la matriz ni sale en el informe local">Sin operaciones</span>' : '') + M.vincIdHtml(e, v) + (otro ? ' <span class="pill t-amber" data-dup="' + v.id + '">Mismo Tax ID que ' + h(otro.nombre) + '</span> <button class="btn btn-sm" data-act="vincUnir" data-id="' + v.id + '" data-q="' + otro.id + '" id="v-unir-' + v.id + '">Unir</button>' : '') + '</td><td><button class="rm" data-act="rmVinc" data-id="' + v.id + '">\u00d7</button></td></tr>';
    });
    html += '</tbody></table><div class="note" style="margin-top:10px">' + I('alert') + '<div>Al elegir un pa\u00eds de la lista de <b>jurisdicciones no cooperantes</b> (DUR 1.2.2.5.1) el vinculado se marca JNC: sus operaciones cuentan contra el tope de 10.000 UVT y obligan a declarar aunque no se superen los topes de tama\u00f1o (ET 260-7).</div></div>';
    return html;
  }
  var NAT = [['apellido1', 'Primer apellido', 'primer apellido'], ['apellido2', 'Segundo apellido', 'segundo apellido'], ['nombre1', 'Primer nombre', 'primer nombre'], ['nombre2', 'Otros nombres', 'otros nombres']];
  function claveTax(s) { s = String(s || '').toUpperCase().replace(/[^A-Z0-9]/g, ''); return s || null; }
  /* Dos vinculados con el mismo Tax ID se unen: nunca por el nombre (RN-PT-47) */
  ACT.vincUnir = function (el) {
    var e = F.e, sobra = e.vinculados.filter(function (v) { return v.id === el.getAttribute('data-id'); })[0], queda = e.vinculados.filter(function (v) { return v.id === el.getAttribute('data-q'); })[0], n = 0;
    if (!sobra || !queda || sobra === queda) { M.toast('Vinculado no encontrado.'); return false; }
    if (!claveTax(queda.taxId) || claveTax(queda.taxId) !== claveTax(sobra.taxId)) { M.toast('Solo se unen vinculados con el mismo Tax ID, nunca por el nombre (RN-PT-47)'); return false; }
    e.operaciones.forEach(function (o) { if (o.vinculadoId === sobra.id) { o.vinculadoId = queda.id; o.unidoDe = sobra.id; n++; } });
    e.vinculados = e.vinculados.filter(function (v) { return v !== sobra; });
    e.vinculadosUnidos = (e.vinculadosUnidos || []).concat([{ v: sobra, en: queda.id, f: M.iso(M.TODAY), u: M.ME.id }]);
    var t = 'Vinculados unidos por Tax ID ' + queda.taxId + ': ' + sobra.nombre + ' -> ' + queda.nombre + '; ' + n + ' operaci\u00f3n(es) reasignada(s). El registro original se conserva';
    M.log(e, t); M.refreshFicha(); M.toast(t); return true;
  };
  ON.vinc = function (el) { var v = F.e.vinculados.filter(function (x) { return x.id === el.closest('tr').getAttribute('data-vid'); })[0]; var f = el.getAttribute('data-f');
    if (f === 'persona') { var nt = el.value === '2'; if (nt === (+v.persona === 2)) { return; } v.persona = nt ? 2 : 1; if (!nt) { NAT.forEach(function (q) { delete v[q[0]]; }); } M.log(F.e, 'Vinculado ' + v.nombre + ': persona ' + (nt ? 'natural' : 'jur\u00eddica')); M.refreshFicha(); return; }
    var qn = NAT.filter(function (q) { return q[0] === f; })[0];
    if (qn) { if (+v.persona !== 2) { M.toast('Los apellidos y nombres son de las personas naturales'); M.refreshFicha(); return; } var nv = String(el.value).trim().slice(0, 60); if ((v[f] || '') === nv) { return; } v[f] = nv; M.log(F.e, 'Vinculado ' + v.nombre + ': ' + qn[2] + ' = ' + (nv || 'sin dato')); M.refreshFicha(); return; }
    v[f] = f === 'tipoVinc' ? +el.value : el.value; M.log(F.e, 'Vinculado ' + v.nombre + ': ' + f + ' = ' + el.value); M.refreshFicha(); if (f === 'pais' && L.isJnc(el.value, F.e.ag)) { M.toast(el.value + ' es jurisdicci\u00f3n no cooperante: operaciones marcadas JNC'); } };
  ACT.addVinc = function () { F.e.vinculados.push({ id: M.uid('v'), nombre: 'Nuevo vinculado', pais: 'Estados Unidos', tipoVinc: 5, taxId: '', ciudad: '' }); M.refreshFicha(); };
  ACT.rmVinc = function (el) { var id = el.getAttribute('data-id'); if (F.e.operaciones.some(function (o) { return o.vinculadoId === id; })) { M.toast('No se puede quitar: tiene operaciones en la matriz'); return; } F.e.vinculados = F.e.vinculados.filter(function (v) { return v.id !== id; }); M.refreshFicha(); };

  /* ---------------- Matriz de operaciones ---------------- */
  function tMatriz(e) {
    var val = L.validarMatriz(e), byCell = {}, cap = M.mtxCaptura(e), dis = cap ? '' : ' disabled';
    val.forEach(function (x) { if (byCell[x.celda] !== 'A') { byCell[x.celda] = x.sev; } });
    var html = '<div class="form-head"><h5 style="margin:0;font-size:14px">Matriz de operaciones (fuente del formato 1125)</h5><span class="sp"></span>' + (cap ? '<button class="btn btn-sm" data-act="importMatriz" id="mtx-importar">' + I('upload') + 'Importar Excel</button><button class="btn btn-sm btn-primary" data-act="addOp" id="op-add">' + I('plus') + 'Operaci\u00f3n</button>' : '') + '</div>';
    html += '<table class="dt mtx mtx-ops" id="tab-mtx"><colgroup><col style="width:3%"><col style="width:16%"><col style="width:12.5%"><col style="width:12%"><col style="width:12%"><col style="width:5.5%"><col style="width:7%"><col style="width:8.5%"><col style="width:12%"><col style="width:8.5%"><col style="width:3%"></colgroup><thead><tr><th>Fila</th><th>B \u00b7 Tipo (casilla 61)</th><th>C \u00b7 Vinculado</th><th class="num">D \u00b7 Monto</th><th class="num">E \u00b7 Principal</th><th class="num">F \u00b7 Tasa %</th><th>M\u00e9todo</th><th>G \u00b7 PLI</th>' + M.mtxExtraTh() + '<th></th></tr></thead><tbody>';
    e.operaciones.forEach(function (o, i) {
      var r = i + 2;
      var cls = function (col) { var s = byCell[col + r]; return s === 'A' ? 'cell-bad' : s ? 'cell-warn' : ''; };
      var pres = L.esPrestamo(o.tipo);
      html += '<tr data-oid="' + o.id + '"><td class="ro muted">' + r + '</td><td class="' + cls('B') + '"><select class="in" data-on="change:op" data-f="tipo"' + dis + '>' + Object.keys(L.TIPOS).sort().map(function (k) { return '<option value="' + k + '" ' + (k === o.tipo ? 'selected' : '') + '>' + h(L.tipoTxt(k)) + ' (' + L.TIPOS[k][1] + ')</option>'; }).join('') + '</select></td>';
      html += '<td class="' + cls('C') + '"><select class="in" data-on="change:op" data-f="vinculadoId"' + dis + '>' + e.vinculados.map(function (v) { return '<option value="' + v.id + '" ' + (v.id === o.vinculadoId ? 'selected' : '') + '>' + h(v.nombre) + (L.isJnc(v.pais, F.e.ag) ? ' (JNC)' : '') + '</option>'; }).join('') + '</select></td>';
      html += '<td class="' + cls('D') + '"><input class="in" value="' + (o.monto || '') + '" data-on="change:op" data-f="monto" style="text-align:right"' + dis + '></td>';
      html += '<td class="' + cls('E') + '">' + (pres ? '<input class="in" value="' + (o.principal || '') + '" data-on="change:op" data-f="principal" style="text-align:right"' + dis + '>' : '<span class="muted">\u2014</span>') + '</td>';
      html += '<td class="' + cls('F') + '">' + (pres ? '<input class="in" value="' + (o.tasa == null ? '' : o.tasa) + '" data-on="change:op" data-f="tasa" style="text-align:right"' + dis + '>' : '<span class="muted">\u2014</span>') + '</td>';
      html += '<td><select class="in" data-on="change:op" data-f="metodo"' + dis + '><option value="">\u2014</option>' + Object.keys(L.METODOS).map(function (k) { return '<option value="' + k + '" ' + (k === o.metodo ? 'selected' : '') + ' title="' + L.METODOS[k] + '">' + k + '</option>'; }).join('') + '</select></td>';
      html += '<td class="' + cls('G') + '"><select class="in" data-on="change:op" data-f="pli"' + dis + '><option value="">\u2014</option>' + Object.keys(L.PLI).map(function (k) { return '<option value="' + k + '" ' + (k === o.pli ? 'selected' : '') + '>' + k + '</option>'; }).join('') + '</select></td>';
      html += M.mtxExtraTd(o, cls);
      html += '<td>' + (cap ? '<button class="rm" data-act="rmOp" data-id="' + o.id + '" title="Quitar operaci\u00f3n">\u00d7</button>' : '') + '</td></tr>';
    });
    html += '</tbody></table>';
    var alta = val.some(function (x) { return x.sev === 'A'; });
    html += '<div class="sec" style="margin-top:12px" id="mtx-val"><div class="sec-h">' + I('check') + '<h5>Validaciones de la matriz</h5><span class="sp"></span><span class="pill ' + (!val.length ? 't-green' : alta ? 't-rose' : 't-amber') + '" id="mtx-val-est">' + (val.length ? val.length + ' alerta(s)' : 'Sin alertas') + '</span></div>';
    html += val.map(function (x) { return '<div class="obl-row" data-cod="' + x.cod + '"><span class="pill ' + (x.sev === 'A' ? 't-rose' : 't-amber') + '">' + x.cod + '</span><span class="code">' + h(x.celda) + '</span><span>' + h(x.txt) + '</span></div>'; }).join('');
    html += '<div class="src-box">El cruce con los estados financieros y con el F1 usa lo que el cliente ya envi\u00f3.</div></div>';
    html += M.enc1125Html(e);
    html += M.paqHtml(e);
    return html;
  }
  ON.op = function (el) {
    var o = F.e.operaciones.filter(function (x) { return x.id === el.closest('tr').getAttribute('data-oid'); })[0], f = el.getAttribute('data-f'), v = el.value;
    if (f === 'monto' || f === 'principal') { v = Number(String(v).replace(/[^\d]/g, '')) || 0; }
    if (f === 'tasa') { v = v === '' ? null : Number(String(v).replace(',', '.')); }
    o[f] = v; M.log(F.e, 'Matriz: fila ' + (F.e.operaciones.indexOf(o) + 2) + ' ' + f + ' = ' + el.value); if (F.e.doc) { F.e.doc.verificado = false; } M.paqDesact(F.e, 'cambi\u00f3 la fila ' + (F.e.operaciones.indexOf(o) + 2) + ' de la matriz'); M.refreshFicha();
  };
  ACT.addOp = function () { F.e.operaciones.push({ id: M.uid('op'), tipo: '36', vinculadoId: F.e.vinculados[0] && F.e.vinculados[0].id, monto: 0, metodo: 'TU', pli: 'MCG' }); M.paqDesact(F.e, 'se agreg\u00f3 una operaci\u00f3n'); M.refreshFicha(); };
  ACT.rmOp = function (el) {
    var o = F.e.operaciones.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0]; if (!o) { return false; }
    M.modal('<div class="modal-head"><h3>Quitar operaci\u00f3n</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><p style="margin:0" id="cf-texto">Se quita la operaci\u00f3n ' + h(L.tipoTxt(o.tipo)) + ' por ' + M.money(o.monto || 0) + '. Las obligaciones se recalculan.</p></div><div class="modal-foot"><span class="sp"></span><button class="btn btn-sm" data-act="closeModal">No</button><button class="btn btn-sm btn-primary" data-act="rmOpOk" data-id="' + o.id + '" id="cf-ok">S\u00ed</button></div>', 'sm');
    return true;
  };
  ACT.rmOpOk = function (el) { var e = F.e, o = e.operaciones.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0]; M.closeModal(); if (!o) { return false; } e.operaciones = e.operaciones.filter(function (x) { return x !== o; }); M.log(e, 'Matriz: se quit\u00f3 la operaci\u00f3n ' + L.tipoTxt(o.tipo) + ' por ' + M.money(o.monto || 0)); if (e.doc) { e.doc.verificado = false; } M.paqDesact(e, 'se quit\u00f3 una operaci\u00f3n'); M.refreshFicha(); return true; };
  M.paqDesact = function (e, motivo) { if (M.mtxSinConfirmar) { M.mtxSinConfirmar(e); } if (e.paquete && e.paquete.estado === 'Generado') { e.paquete.estado = 'Desactualizado'; e.paquete.cayo = M.iso(M.TODAY); e.paquete.motivo = motivo || ''; M.log(e, 'RN-PT-81: el paquete de la DI queda Desactualizado porque ' + motivo); } };
  /* Importar la matriz desde Excel (funcion propia de la maqueta): pide el motivo, no borra las filas que no vienen y deja C-ARR por aprobar otra vez */
  ACT.importMatriz = function () {
    M.modal('<div class="modal-head"><h3>Importar la matriz desde Excel</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><p class="muted" id="imp-texto" style="margin:0 0 10px;font-size:13px">Archivo de ejemplo: <b>matriz-operaciones.xlsx</b>, con 1 fila nueva (un pr\u00e9stamo recibido). Las filas de la matriz que no vienen en el archivo <b>no se borran</b>. Si algo cambia, la compuerta C-ARR queda por aprobar otra vez.</p>' +
      '<div class="fld"><label for="imp-motivo">Motivo <span class="req">*</span></label><input class="in" id="imp-motivo" maxlength="500" placeholder="Por qu\u00e9 se importa de nuevo"></div><div class="note red" id="imp-error" style="display:none;margin-top:8px"></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn btn-sm" data-act="closeModal">Volver</button><button class="btn btn-sm btn-primary" data-act="importMatrizOk" id="imp-ok">Importar</button></div>', 'sm');
    return true;
  };
  ACT.importMatrizOk = function () {
    var e = F.e, v = e.vinculados[0], m = ((M.$('#imp-motivo') || {}).value || '').trim(), er = M.$('#imp-error');
    if (!m) { var t = 'Escriba el motivo de la importaci\u00f3n: queda en la bit\u00e1cora'; if (er) { er.textContent = t; er.style.display = ''; } M.toast(t); F.nvBloq = (F.nvBloq || 0) + 1; return false; }
    var antes = e.operaciones.length, arr = false;
    e.operaciones.push({ id: M.uid('op'), tipo: '42', vinculadoId: v.id, monto: 40000000, principal: 900000000, saldo: 900000000, tasa: 720, metodo: 'PC', ded: 'SI' });
    if (e.arrPor) { e.arrHist = (e.arrHist || []).concat([{ aprobo: e.arrPor, revirtio: M.ME.id, f: M.iso(M.TODAY), motivo: 'Importaci\u00f3n de la matriz: ' + m, etapa: e.etapa, fAprobo: e.arrF || '', req: true }]); e.arrPor = null; e.arrReq = true; arr = true; }
    if (e.doc) { e.doc.verificado = false; }
    M.paqDesact(e, 'se import\u00f3 la matriz desde Excel');
    M.log(e, 'Matriz importada desde Excel por ' + M.ME.nombre + ': 1 fila nueva y las ' + antes + ' que hab\u00eda se conservan; residuos de Excel limpiados (RN-PT-44). Motivo: ' + m + (arr ? '. C-ARR requiere re-aprobaci\u00f3n' : ''));
    M.closeModal(); M.refreshFicha(); M.toast('Excel importado: 1 fila nueva, ninguna borrada. ' + (arr ? 'C-ARR requiere re-aprobaci\u00f3n. ' : '') + 'Revise la tasa: posible error de escala'); return true;
  };

  /* ---------------- Analisis economico ---------------- */
  function tAnalisis(e) {
    if (!e.alcance.IL) { return '<div class="note">' + I('alert') + '<div>El encargo no est\u00e1 obligado a informe local: no se requiere an\u00e1lisis econ\u00f3mico.</div></div>'; }
    var acc = (e.comparables || []).filter(function (c) { return c.estado === 'Aceptado'; }), r = L.rango(acc.map(function (c) { return c.valor; }));
    var fc = e.fc3 = e.fc3 || { metodo: M.metodoIL(e), pli: M.pliIL(e), just: e.justMetodo || '', descarte: JSON.parse(JSON.stringify(e.descarte || {})) };
    var html = '<div class="sec-grid"><div class="sec full" id="fc3"><div class="sec-h">' + I('scale') + '<h5>F-C3 \u00b7 M\u00e9todo, justificaci\u00f3n y descarte de los dem\u00e1s m\u00e9todos (RN-PT-61)</h5><span class="sp"></span>' + (e.justMetodo && e.descarte ? '<span class="pill t-green" id="fc3-st">Guardado</span>' : '<span class="pill t-amber" id="fc3-st">Sin guardar</span>') + '</div><div class="fx">';
    html += '<div class="fld"><label>M\u00e9todo</label><select class="in" id="fc3-met" data-on="change:fc3" data-f="metodo">' + Object.keys(L.METODOS).map(function (k) { return '<option value="' + k + '" ' + (k === fc.metodo ? 'selected' : '') + '>' + k + ' \u00b7 ' + L.METODOS[k] + '</option>'; }).join('') + '</select></div>';
    html += '<div class="fld"><label>Indicador (PLI)</label><select class="in" id="fc3-pli" data-on="change:fc3" data-f="pli">' + Object.keys(L.PLI).map(function (k) { return '<option value="' + k + '" ' + (k === fc.pli ? 'selected' : '') + '>' + k + ' \u00b7 ' + L.PLI[k] + '</option>'; }).join('') + '</select></div><div class="fld"><label>Parte analizada (casilla 85)</label><select class="in" id="fc3-parte" data-on="change:fc3" data-f="parteAn"><option value="1" ' + (+(fc.parteAn || e.parteAn || 1) === 1 ? 'selected' : '') + '>1 \u00b7 Compa\u00f1\u00eda colombiana</option><option value="2" ' + (+(fc.parteAn || e.parteAn || 1) === 2 ? 'selected' : '') + '>2 \u00b7 Vinculado del exterior</option></select></div>';
    html += '<div class="fld w6"><label>Justificaci\u00f3n con los 4 criterios (hechos y circunstancias, informaci\u00f3n disponible, comparabilidad, confiabilidad de ajustes) <span class="req">*</span></label><textarea class="in" id="just" data-on="change:fc3" data-f="just" placeholder="Obligatoria (RN-PT-61)">' + h(fc.just) + '</textarea></div>';
    html += '<div class="fld w6"><label>Descarte de los dem\u00e1s m\u00e9todos <span class="req">*</span></label><div id="desc-l">' + Object.keys(L.METODOS).filter(function (k) { return k !== fc.metodo; }).map(function (k) { return '<div style="display:flex;gap:8px;align-items:center;margin-bottom:6px"><span class="pill t-slate" style="min-width:38px;justify-content:center">' + k + '</span><input class="in" style="flex:1" id="desc-' + k + '" data-on="change:fc3" data-f="d-' + k + '" value="' + h(fc.descarte[k] || '') + '" placeholder="Por qu\u00e9 no aplica: ' + h(L.METODOS[k]) + '"></div>'; }).join('') + '</div></div></div>';
    html += '<div style="display:flex;gap:8px;margin-top:10px"><button class="btn btn-sm" data-act="fc3Sug" id="fc3-sug">' + I('sparkles') + 'Motivos tipo de la biblioteca</button><span style="flex:1"></span><button class="btn btn-sm btn-primary" data-act="fc3Save" id="fc3-save">' + I('check') + 'Guardar F-C3</button></div></div>';
    html += '<div class="note" id="an-atajo" style="margin:0">' + I('alert') + '<div>La maqueta analiza <b>un solo tipo de operaci\u00f3n</b>: el de mayor monto' + (M.tipoAnalizado(e) ? ' (' + h(L.tipoTxt(M.tipoAnalizado(e))) + ')' : '') + '. En el sistema cada tipo que supera el tope lleva su propio m\u00e9todo, comparables y rango.</div></div>';
    if (M.extHtml) { html += M.extHtml(e); }
    var capC = M.mtxCaptura(e);
    html += '<div class="sec full" id="comp"><div class="sec-h">' + I('table') + '<h5>Comparables (' + acc.length + ' aceptados)</h5><span class="sp"></span>' + (capC ? '<button class="btn btn-sm" data-act="compImp" id="comp-imp">' + I('upload') + 'Cargar una b\u00fasqueda</button><button class="btn btn-sm btn-primary" data-act="addComp" id="comp-add">' + I('plus') + 'Comparable</button>' : '') + '</div>';
    if (capC) { html += '<div class="fx" style="margin-bottom:8px"><div class="fld w3"><label for="comp-src">Fuente de la b\u00fasqueda</label><input class="in" id="comp-src" maxlength="300" value="Base comercial de ejemplo"></div><div class="fld"><label for="comp-fec">Fecha de consulta</label><input class="in" type="date" id="comp-fec" value="' + M.iso(M.TODAY) + '"></div></div>'; }
    html += '<table class="dt mtx-ops" id="tab-comp"><thead><tr><th>Nombre</th><th class="num">' + (M.metodoIL(e) === 'PC' ? 'Precio' : 'Valor %') + '</th><th>Fuente</th><th>Consulta</th><th>Estado</th><th></th></tr></thead><tbody>';
    (e.comparables || []).forEach(function (c) {
      var ok = c.estado === 'Aceptado';
      html += '<tr data-comp="' + c.id + '"><td class="ro">' + h(c.nombre) + '</td><td class="ro num">' + M.num(c.valor, 2) + '</td><td class="ro ' + (c.fuente ? '' : 'cell-bad') + '">' + h(c.fuente || 'Falta (RN-PT-65)') + '</td><td class="ro ' + (c.consulta ? '' : 'cell-bad') + '">' + (c.consulta ? M.fd(M.parseIso(c.consulta)) : 'Falta') + '</td><td class="ro"><span class="pill ' + (ok ? 't-green' : 't-rose') + '">' + c.estado + '</span>' + (c.motivo ? ' <span class="muted">' + h(c.motivo) + '</span>' : '') + '</td><td>' + (capC ? '<button class="btn btn-sm" data-act="compEdit" data-id="' + c.id + '">Corregir</button> <button class="btn btn-sm" data-act="toggleComp" data-id="' + c.id + '">' + (ok ? 'Rechazar' : 'Restaurar') + '</button>' : '') + '</td></tr>';
    });
    html += '</tbody></table></div>';
    if (r) {
      var lo = Math.min(r.min, e.pliParte == null ? r.min : e.pliParte) - 1, hi = Math.max(r.max, e.pliParte == null ? r.max : e.pliParte) + 1;
      var x = function (v) { return ((v - lo) / (hi - lo) * 100).toFixed(2) + '%'; };
      html += '<div class="sec full" id="rango"><div class="sec-h">' + I('chart') + '<h5>Rango intercuartil (DUR 1.2.2.2.4.5)</h5></div>';
      html += '<div class="rng"><div class="axis"></div><div class="iqr" style="left:' + x(r.q1) + ';width:calc(' + x(r.q3) + ' - ' + x(r.q1) + ')"></div>' + r.ordenados.map(function (v) { return '<div class="dot" style="left:' + x(v) + '" title="' + M.num(v, 2) + '"></div>'; }).join('') + '<div class="med" style="left:' + x(r.med) + '"></div>' + (e.pliParte != null ? '<div class="me" style="left:' + x(e.pliParte) + '" title="Parte analizada"></div><div class="lt" style="left:' + x(e.pliParte) + ';color:var(--t-rose)">Parte analizada ' + M.num(e.pliParte, 2) + '%</div>' : '') + '<div class="lb" style="left:' + x(r.q1) + '">Q1 ' + M.num(r.q1, 2) + '</div><div class="lb" style="left:' + x(r.med) + '">Med ' + M.num(r.med, 2) + '</div><div class="lb" style="left:' + x(r.q3) + '">Q3 ' + M.num(r.q3, 2) + '</div></div>';
      html += '<div style="display:grid;grid-template-columns:1fr 1fr;gap:12px;margin-top:10px"><div class="calc">' + r.pasos.map(function (p, i) { return '<div class="calc-row"><span>' + (i + 1) + '. ' + h(p) + '</span><span></span></div>'; }).join('') + '</div>';
      html += '<div><table class="dt"><thead><tr><th>Estad\u00edstico</th><th class="num">Valor</th></tr></thead><tbody>' + [['M\u00ednimo', r.min], ['Cuartil inferior', r.q1], ['Mediana', r.med], ['Cuartil superior', r.q3], ['M\u00e1ximo', r.max]].map(function (y) { return '<tr><td class="ro">' + y[0] + '</td><td class="ro num">' + M.num(y[1], 2) + '</td></tr>'; }).join('') + '</tbody></table>';
      html += '<div class="fx" style="margin-top:10px"><div class="fld w3"><label>Indicador de la parte analizada (%)</label><input class="in" id="pli-parte" value="' + (e.pliParte == null ? '' : String(e.pliParte).replace('.', ',')) + '" data-on="change:pliParte"></div></div>';
      html += M.pliHtml(e);
      html += M.ajusteHtml(e);
      html += '</div></div></div>';
    }
    html += '</div>';
    return html;
  }
  ON.fc3 = function (el) { var fc = F.e.fc3, f = el.getAttribute('data-f'); if (f.indexOf('d-') === 0) { fc.descarte[f.slice(2)] = el.value.trim(); } else { fc[f] = f === 'just' ? el.value.trim() : el.value; } if (f === 'metodo') { renderBody(); } };
  ACT.fc3Sug = function () { var fc = F.e.fc3; Object.keys(L.METODOS).forEach(function (k) { if (k !== fc.metodo && !fc.descarte[k]) { fc.descarte[k] = M.DESCARTE_STD[k]; } }); renderBody(); M.toast('Motivos tipo de la biblioteca cargados: rev\u00edselos antes de guardar'); };
  ACT.fc3Save = function () {
    var e = F.e, fc = e.fc3, faltan = Object.keys(L.METODOS).filter(function (k) { return k !== fc.metodo && !fc.descarte[k]; });
    if (!fc.just) { M.$('#just').closest('.fld').classList.add('err'); M.toast('El F-C3 no se guarda: falta la justificaci\u00f3n con los 4 criterios (RN-PT-61)'); return false; }
    if (faltan.length) { faltan.forEach(function (k) { var i = M.$('#desc-' + k); if (i) { i.style.borderColor = 'var(--t-rose)'; } }); M.toast('El F-C3 no se guarda: falta descartar ' + faltan.join(', ') + ' (RN-PT-61)'); return false; }
    var cambio = (e.metodoIL && e.metodoIL !== fc.metodo) || (e.pliIL && e.pliIL !== fc.pli);
    e.metodoIL = fc.metodo; e.pliIL = fc.pli; e.parteAn = +fc.parteAn === 2 ? 2 : (fc.parteAn ? 1 : (e.parteAn || 1)); e.justMetodo = fc.just; e.descarte = {};
    Object.keys(L.METODOS).forEach(function (k) { if (k !== fc.metodo) { e.descarte[k] = fc.descarte[k]; } });
    M.log(e, 'F-C3 guardado por ' + M.ME.nombre + ': ' + fc.metodo + ' con ' + fc.pli + '; descartados ' + Object.keys(e.descarte).join(', '));
    if (cambio) { M.marcarDesact(e, 'fc3', 'cambi\u00f3 el m\u00e9todo o el indicador del F-C3'); }
    M.refreshFicha(); var g = M.chequeo(e, 'V-ANA'); M.toast('F-C3 guardado' + (g.ok ? ': an\u00e1lisis econ\u00f3mico completo' : '; el an\u00e1lisis sigue incompleto: ' + g.motivo)); return true;
  };
  ON.pliParte = function (el) { F.e.pliParte = Number(el.value.replace(',', '.')); M.marcarDesact(F.e, 'rango', 'cambi\u00f3 el indicador de la parte analizada'); M.refreshFicha(); };
  ACT.toggleComp = function (el) {
    var c = F.e.comparables.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0]; if (!c) { return false; }
    F.compDec = c.id;
    M.ptMotivo(c.estado === 'Aceptado' ? 'Rechazar el comparable' : 'Restaurar el comparable', h(c.nombre) + '. El motivo queda en su historial y el rango se vuelve a calcular.', c.estado === 'Aceptado' ? 'Rechazar' : 'Restaurar', 'toggleCompOk');
    return true;
  };
  ACT.toggleCompOk = function () {
    var e = F.e, c = e.comparables.filter(function (x) { return x.id === F.compDec; })[0]; if (!c) { return false; }
    var acepta = c.estado !== 'Aceptado', m = M.ptMotivoVal('', acepta ? 'Escriba el motivo para restaurarlo (RN-PT-109)' : 'Escriba el motivo del rechazo: queda en el historial'); if (!m) { return false; }
    c.estado = acepta ? 'Aceptado' : 'Rechazado'; c.motivo = acepta ? '' : m; c.hist = (c.hist || []).concat([{ a: acepta ? 'Restaurado' : 'Rechazado', m: m, f: M.iso(M.TODAY), u: M.ME.id }]);
    M.log(e, 'An\u00e1lisis, tipo ' + (M.tipoAnalizado(e) || '') + ': comparable ' + c.nombre + ' ' + (acepta ? 'restaurado (RN-PT-109)' : 'rechazado') + '. Motivo: ' + m);
    M.closeModal(); M.marcarDesact(e, 'rango', acepta ? 'se restaur\u00f3 ' + c.nombre : 'se rechaz\u00f3 ' + c.nombre); M.refreshFicha(); return true;
  };
  var BASE = [['Comparable Uno S.A.', 2.10], ['Comparable Dos Ltd.', 3.40], ['Comparable Tres S.A.', 4.00], ['Comparable Cuatro Inc.', 5.20], ['Comparable Cinco S.A.', 6.80], ['Comparable Seis GmbH', 7.50], ['Comparable Siete S.A.', 8.10], ['Comparable Ocho Ltd.', 9.90], ['Comparable Nueve S.A.', 11.30], ['Comparable Diez Inc.', 14.00]];
  ACT.compImp = function () {
    var e = F.e; if (M.ME.cara === 'cliente') { return false; }
    /* La autorizacion C-EXT se exige segun la opcion del ano (ConsultaAntesDeCargar; inicial: si) */
    var gx = M.gateExt(e), aut = gx.estado === 'Aprobada';
    if (M.opcion(e.ag, 'ConsultaAntesDeCargar') && !aut) { M.log(e, 'Consulta a la base externa bloqueada para ' + M.ME.nombre + ': C-EXT ' + gx.estado.toLowerCase()); M.persist(); M.toast('Consulta externa sin autorizar (C-EXT): p\u00eddala en esta pesta\u00f1a; la deciden el socio o el gerente'); return false; }
    var src = ((M.$('#comp-src') || {}).value || '').trim() || 'Base comercial de ejemplo', fec = (M.$('#comp-fec') || {}).value || M.iso(M.TODAY);
    if (fec > M.iso(M.TODAY)) { M.toast('La fecha de consulta no puede ser futura'); return false; }
    if ((e.comparables || []).some(function (c) { return c.base; })) { M.toast('Todos los comparables del archivo ya est\u00e1n en la lista'); return false; }
    e.comparables = (e.comparables || []).concat(BASE.map(function (c, i) { return { id: M.uid('cp'), nombre: c[0], valor: c[1], fuente: src, consulta: fec, anios: '2023-2025', estado: 'Aceptado', motivo: '', base: true }; }));
    if (aut) { e.ext.usada = M.iso(M.TODAY); }
    /* El resultado de la consulta queda en el expediente: es el soporte de los comparables (y de un hallazgo sobre ellos) */
    var rc = M.addExp ? M.addExp(e, 'busqueda-comparables-' + M.iso(M.TODAY) + '.xlsx', '0,2 MB') : null; if (rc && aut) { e.ext.ri = rc.ri; }
    M.log(e, BASE.length + ' comparable(s) cargados' + (rc ? ' de ' + rc.ri + ' ' + rc.nombre : '') + ' por ' + M.ME.nombre + ', con fuente ' + src + ' y fecha de consulta ' + M.fd(M.parseIso(fec)) + (aut ? ', bajo la autorizaci\u00f3n C-EXT de ' + M.user(e.ext.por).nombre : ', sin autorizaci\u00f3n C-EXT: los par\u00e1metros del AG ' + e.ag + ' no la exigen') + (rc ? '; el resultado de la consulta queda en el expediente como ' + rc.ri : ''));
    M.marcarDesact(e, 'rango', 'se carg\u00f3 una b\u00fasqueda de comparables');
    M.refreshFicha(); M.toast(BASE.length + ' comparable(s) cargados' + (rc ? ' de ' + rc.ri + ' ' + rc.nombre : '')); return true;
  };
  /* Ventana "Nuevo comparable" / "Corregir el comparable" */
  function compVentana(c) {
    F.compEd = c ? c.id : '';
    M.modal('<div class="modal-head"><h3>' + (c ? 'Corregir el comparable' : 'Nuevo comparable') + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="fx"><div class="fld w6"><label for="cp-nombre">Nombre <span class="req">*</span></label><input class="in" id="cp-nombre" maxlength="200" value="' + h(c ? c.nombre : '') + '"></div>' +
      '<div class="fld w3"><label for="cp-valor">Valor</label><input class="in" id="cp-valor" inputmode="decimal" style="text-align:right" value="' + (c && c.valor != null ? String(c.valor).replace('.', ',') : '') + '"></div>' +
      '<div class="fld w3"><label for="cp-anios">O por a\u00f1o (queda el promedio)</label><input class="in" id="cp-anios" maxlength="300" placeholder="2023: 4,1; 2024: 4,3"></div>' +
      '<div class="fld w4"><label for="cp-fuente">Fuente</label><input class="in" id="cp-fuente" maxlength="300" value="' + h(c ? c.fuente || '' : '') + '"></div>' +
      '<div class="fld"><label for="cp-fecha">Fecha de consulta</label><input class="in" type="date" id="cp-fecha" value="' + h(c ? c.consulta || '' : '') + '"></div></div><div class="note red" id="cp-error" style="display:none;margin-top:8px"></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn btn-sm" data-act="closeModal">Cancelar</button><button class="btn btn-sm btn-primary" data-act="compSave" id="cp-ok">Guardar</button></div>', 'md');
    return true;
  }
  ACT.addComp = function () { return compVentana(null); };
  ACT.compEdit = function (el) { var c = F.e.comparables.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0]; return c ? compVentana(c) : false; };
  ACT.compSave = function () {
    var e = F.e, c = F.compEd ? e.comparables.filter(function (x) { return x.id === F.compEd; })[0] : null, g = function (id) { return ((M.$('#' + id) || {}).value || '').trim(); };
    function no(t) { var x = M.$('#cp-error'); if (x) { x.textContent = t; x.style.display = ''; } M.toast(t); F.nvBloq = (F.nvBloq || 0) + 1; return false; }
    var nombre = g('cp-nombre'), anios = g('cp-anios'), valor = null, fuente = g('cp-fuente'), fecha = g('cp-fecha');
    if (!nombre) { return no('Escriba el nombre del comparable'); }
    if (anios) { var vs = anios.split(';').map(function (p) { return Number(String(p.split(':')[1] || '').trim().replace(',', '.')); }); if (!vs.length || vs.some(function (v) { return isNaN(v); })) { return no('Escriba el valor del comparable, por ejemplo 7,15'); } valor = Math.round(vs.reduce(function (a, v) { return a + v; }, 0) / vs.length * 10000) / 10000; }
    else { valor = Number(g('cp-valor').replace(',', '.')); if (g('cp-valor') === '' || isNaN(valor)) { return no('Escriba el valor del comparable, por ejemplo 7,15'); } }
    if (fecha && fecha > M.iso(M.TODAY)) { return no('La fecha de consulta no puede ser futura'); }
    if (e.comparables.some(function (x) { return x !== c && String(x.nombre).toLowerCase() === nombre.toLowerCase(); })) { return no(nombre + ' ya est\u00e1 en la lista'); }
    function desc(x) { return x.nombre + ', ' + String(x.valor).replace('.', ',') + (!x.fuente || !x.consulta ? ', sin fuente o sin fecha de consulta (RN-PT-65)' : ', ' + x.fuente + ' (' + M.fd(M.parseIso(x.consulta)) + ')'); }
    if (c) { var antes = desc(c); c.nombre = nombre; c.valor = valor; c.fuente = fuente; c.consulta = fecha; if (anios) { c.anios = anios; } M.log(e, 'An\u00e1lisis, tipo ' + (M.tipoAnalizado(e) || '') + ': comparable corregido: ' + antes + ' -> ' + desc(c)); }
    else { c = { id: M.uid('cp'), nombre: nombre, valor: valor, fuente: fuente, consulta: fecha, anios: anios || String(e.ag), estado: 'Aceptado', motivo: '' }; e.comparables.push(c); M.log(e, 'An\u00e1lisis, tipo ' + (M.tipoAnalizado(e) || '') + ': comparable agregado: ' + desc(c)); }
    M.closeModal(); M.marcarDesact(e, 'rango', F.compEd ? 'se corrigi\u00f3 un comparable' : 'se agreg\u00f3 un comparable'); M.refreshFicha();
    if (!c.fuente || !c.consulta) { M.toast('Comparable guardado sin fuente o sin fecha de consulta: el an\u00e1lisis queda incompleto (RN-PT-65)'); }
    return true;
  };

  /* ---------------- Flujos y tareas ---------------- */
  function tFlujos(e) { return M.flujosTabHtml(e); }


  /* ---------------- Calculadora de exposicion: desplegable del Resumen (PtDespues y PtSanciones del real) ---------------- */
  /* Valor de las operaciones: en un prestamo cuenta el principal */
  M.sancBase = function (e) {
    var hayP = (e.operaciones || []).some(function (o) { return L.esPrestamo(o.tipo); });
    return { v: M.opsBase(e), txt: 'operaciones con vinculados' + (hayP ? ' (en los pr\u00e9stamos cuenta el principal, no los intereses: ET 260-11 par. 2)' : '') };
  };
  function sancVence(e, cond) { if (e.corrigeDe || e.atiendeReq || !e.vence) { return ''; } var v = M.venceObl(e, cond.charAt(0) === 'B' ? 'DI' : 'IL'); return v ? M.iso(v) : ''; }
  function sancDe(e) {
    var s = F.sanc;
    if (!s || s.enc !== e.id) {
      var d = e.corrigeDe && e.correccion ? L.condCorreccion(e.correccion.obl, e.correccion.sit) : { cond: 'B1', reducida: false };
      s = F.sanc = { enc: e.id, cond: d.cond, base: M.opsBase(e), pres: '', red: d.reducida ? '1' : '', open: !!(s && s.abrir) };
      s.vence = sancVence(e, s.cond);
    }
    return s;
  }
  function tCalc(e) {
    var s = sancDe(e), c = L.CONDUCTAS[s.cond], p = L.param(e.ag) || L.param(2025), q = M.opcion(e.ag, 'ReduccionSancion');
    var r = L.sancionCalc({ ag: e.ag, cond: s.cond, valor: s.base || 0, total: M.opsBase(e), vence: s.vence ? M.parseIso(s.vence) : null, pres: s.pres ? M.parseIso(s.pres) : null, reducida: s.red === '1' });
    F.lastSancion = r;
    var html = '<details class="sec full" id="sanc"' + (s.open ? ' open' : '') + '><summary class="sec-h" style="cursor:pointer" data-act="sancAbrir" id="sanc-sum">' + I('calc') + '<h5>Calculadora de exposici\u00f3n (no es una liquidaci\u00f3n oficial)</h5></summary>';
    html += '<div class="fx"><div class="fld w4"><label for="sanc-cond">Conducta</label><select class="in" id="sanc-cond" data-on="change:sanc" data-f="cond">' + Object.keys(L.CONDUCTAS).map(function (k) { return '<option value="' + k + '"' + (k === s.cond ? ' selected' : '') + '>' + h(L.CONDUCTAS[k].n) + '</option>'; }).join('') + '</select></div>';
    html += '<div class="fld w3"><label for="sanc-base">Valor de las operaciones afectadas (COP)</label><input class="in num" id="sanc-base" inputmode="numeric" data-on="change:sanc" data-f="base" value="' + M.num(s.base || 0) + '"></div>';
    if (L.condExt(s.cond)) {
      html += '<div class="fld w2"><label for="sanc-vence">Venc\u00eda el</label><input class="in" type="date" id="sanc-vence" data-on="change:sanc" data-f="vence" value="' + (s.vence || '') + '"></div>';
      html += '<div class="fld w2"><label for="sanc-pres">Se present\u00f3 el</label><input class="in" type="date" id="sanc-pres" data-on="change:sanc" data-f="pres" value="' + (s.pres || '') + '"></div>';
    }
    if (c.red) { html += '<div class="fld w4"><label for="sanc-red">\u00bfSe subsana antes de requerimiento, pliego o resoluci\u00f3n?</label><select class="in" id="sanc-red" data-on="change:sanc" data-f="red"><option value="">No</option><option value="1"' + (s.red === '1' ? ' selected' : '') + '>S\u00ed: reducci\u00f3n del ' + String(q).replace('.', ',') + ' %</option></select></div>'; }
    html += '</div><div class="note blue" id="sanc-res" style="margin-top:10px"><div><b id="sanc-valor">' + M.money(r.valor) + '</b>' + (r.limite ? ' <span class="pill t-amber" id="sanc-limite">Limitada: ' + h(r.limite) + '</span>' : '') + r.pasos.map(function (x) { return '<div class="src">' + h(x) + '</div>'; }).join('') + '</div></div>';
    html += '<div class="src-box" id="sanc-pie">Tarifas y topes del art. 260-11 del Estatuto Tributario, tomados de los par\u00e1metros del a\u00f1o. UVT usada: ' + M.money(p.uvtSancion) + '; cu\u00e1l corresponde lo confirma el asesor. Si la DIAN liquida la sanci\u00f3n de la declaraci\u00f3n, sube 30 %. Omitir operaciones o no presentar la documentaci\u00f3n puede llevar adem\u00e1s al desconocimiento de los costos y deducciones de esas operaciones. No incluye alivios temporales.</div></details>';
    return html;
  }
  ACT.sancAbrir = function () { var s = sancDe(F.e); s.open = !s.open; M.renderFichaBody(); return true; };
  ON.sanc = function (el) {
    var s = sancDe(F.e), f = el.getAttribute('data-f');
    if (f === 'base') { s.base = Number(String(el.value).replace(/[^\d]/g, '')) || 0; } else { s[f] = el.value; if (f === 'cond') { s.vence = sancVence(F.e, s.cond); } }
    s.open = true; M.renderFichaBody();
  };

  /* ---------------- Bitacora ---------------- */
  function tBit(e) {
    return (M.bitHead ? M.bitHead() : '') + '<div class="tl">' + (e.bitacora || []).map(function (b) { var u = M.user(b.u) || M.ME; return '<div class="tl-it"><span class="tl-dot" style="background:' + u.color + '"></span><div class="tl-h"><b>' + h(b.t) + '</b></div><div class="tl-f"><span>' + (M.bitFecha ? M.bitFecha(b) : M.fd(M.parseIso(b.f))) + '</span><span><b>' + h(u.nombre) + '</b> \u00b7 ' + u.rol + '</span></div></div>'; }).join('') + '</div>';
  }

  /* ---------------- Ficha del cliente ---------------- */
  ACT.openCliente = function (el) {
    var c = M.cliente(el.getAttribute('data-id')), encs = M.ENCARGOS.filter(function (e) { return e.clienteId === c.id; });
    var body = '<div class="kv"><div><div class="k">NIT</div><div class="v">' + L.nitFmt(c.nit) + '</div></div><div><div class="k">Actividad</div><div class="v">' + h(c.actividad) + '</div></div><div><div class="k">Ciudad</div><div class="v">' + h(c.ciudad) + '</div></div><div><div class="k">Contacto</div><div class="v">' + h(c.contacto) + '</div></div></div>';
    body += '<h5 style="margin:16px 0 8px">Encargos por a\u00f1o gravable</h5><div class="flist">' + (encs.length ? encs.map(function (e) { return '<div class="fitem" data-act="openEnc" data-id="' + e.id + '"><span class="code">' + e.codigo + '</span><div><div class="t">AG ' + e.ag + '</div><div class="s">Vence ' + M.fd(e.vence) + '</div></div><span class="sp"></span>' + M.oblHtml(e) + M.estadoPill(e) + '</div>'; }).join('') : '<div class="muted">Sin encargos.</div>') + '</div>';
    M.modal('<div class="modal-head"><h3>' + h(c.nombre) + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn btn-primary" data-act="newEncargo" data-cli="' + c.id + '">' + I('plus') + 'Nuevo encargo para este cliente</button></div>', 'md');
  };
})();
