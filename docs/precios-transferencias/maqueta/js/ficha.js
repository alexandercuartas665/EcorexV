/* =====================================================================
   MAQUETA Precios de Transferencia - FICHA DEL ENCARGO (modal con pestanas)
   Resumen | Vinculados | Matriz de operaciones | Formularios del cliente |
   Analisis economico | Flujos y tareas | Sanciones | Bitacora
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;
  var F = M.F = { e: null, tab: 'resumen', bg: null, sanc: { conducta: 'B1', dias: 12, red: '' } };

  /* ---------------- Chequeos automaticos: los calcula el sistema, nadie los aprueba ---------------- */
  M.chequeos = function (e) {
    var mA = L.validarMatriz(e).filter(function (x) { return x.sev === 'A'; });
    var comps = (e.comparables || []).filter(function (c) { return c.estado === 'Aceptado'; });
    var sinFuente = comps.filter(function (c) { return !c.fuente || !c.consulta; });
    var needIL = e.alcance.IL, cuadre = e.obsCuadre && e.obsCuadre.estado === 'Abierta', nOps = (e.operaciones || []).length;
    return [
      { id: 'V-MAT', n: 'Matriz validada', ok: !mA.length && nOps > 0 && !cuadre, motivo: cuadre ? 'Observaci\u00f3n de cuadre abierta: ' + e.obsCuadre.txt : mA.length ? mA.length + ' error(es) A en la matriz (V1/R1125)' : !nOps ? 'La matriz no tiene operaciones' : 'Matriz sin errores bloqueantes' },
      { id: 'V-ANA', n: 'An\u00e1lisis econ\u00f3mico completo', ok: !needIL || (comps.length >= 2 && !sinFuente.length && !!e.justMetodo && !!e.descarte), motivo: !needIL ? 'No obligado a informe local' : comps.length < 2 ? 'Sin comparables aceptados para calcular el rango' : sinFuente.length ? 'Comparables sin fuente o fecha (RN-PT-65)' : !e.justMetodo || !e.descarte ? 'F-C3 sin guardar: falta justificar el m\u00e9todo y descartar los dem\u00e1s (RN-PT-61)' : 'Rango y m\u00e9todo justificados' }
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
    var a = e.amGate, duro = M.amInsumos(e).filter(function (x) { return x.duro && !x.ok; }), falt = M.amInsumos(e).filter(function (x) { return !x.ok; });
    if (a && a.estado === 'Aprobada' && !duro.length) { g.ok = true; g.estado = 'Aprobada'; g.motivo = 'Aprobada por ' + M.user(a.por).nombre + cuando(a) + ': insumos del grupo suficientes'; return g; }
    g.ok = false;
    if (a && a.estado === 'Rechazada') { g.estado = 'Rechazada'; g.motivo = 'Rechazada por ' + M.user(a.por).nombre + cuando(a) + ': ' + a.nota; return g; }
    g.estado = 'Pendiente';
    g.motivo = duro.length ? 'Grupo multinacional sin ' + duro[0].falta + ' (RN-PT-33)' : falt.length ? 'Faltan insumos del grupo (' + falt.map(function (x) { return x.c; }).join(', ') + '): decide el socio' : 'Insumos del grupo completos: falta la decisi\u00f3n del socio';
    return g;
  };
  /* C-EXT: socio o gerente autorizan que la IA consulte una fuente externa. Sin solicitud, la IA solo usa el expediente */
  M.gateExt = function (e) {
    var g = { id: 'C-EXT', n: 'Consultas externas' }, x = e.ext;
    if (!x) { g.ok = true; g.na = true; g.estado = 'Sin solicitud'; g.motivo = 'Sin consultas externas: la IA trabaja solo con el expediente'; return g; }
    g.estado = x.estado; g.ok = x.estado !== 'Pendiente';
    g.motivo = x.estado === 'Pendiente' ? 'Solicitada por ' + M.user(x.pide).nombre + cuando(x) + ' (' + x.fuente + '): falta que el socio o el gerente decidan'
      : x.estado === 'Aprobada' ? 'Autorizada por ' + M.user(x.por).nombre + cuando({ f: x.fDec }) + ': ' + x.fuente
        : 'Rechazada por ' + M.user(x.por).nombre + cuando({ f: x.fDec }) + ': ' + x.nota + '. La IA no consulta fuentes externas';
    return g;
  };
  /* Todo lo que debe estar en orden para emitir (y para que una emision aprobada siga valiendo) */
  M.emiFaltas = function (e) {
    var out = [], forms = M.formsCliente(e).filter(function (k) { return e.forms[k].estado !== 'Aceptado'; });
    var hallA = (e.hallazgos || []).filter(function (x) { return x.sev === 'A' && x.estado !== 'Cerrado'; });
    if (hallA.length) { out.push(hallA.length + ' hallazgo(s) A abiertos (RN-PT-92)'); }
    if (forms.length || !e.arrPor) { out.push('falta C-ARR'); }
    M.chequeos(e).forEach(function (c) { if (!c.ok) { out.push(c.n.toLowerCase() + ': ' + c.motivo); } });
    var am = M.gateAm(e), ext = M.gateExt(e);
    if (!am.ok) { out.push('falta C-AM: ' + am.motivo); }
    if (!ext.ok) { out.push('falta resolver C-EXT: ' + ext.motivo); }
    var resid = M.docResiduos ? M.docResiduos(e).length : 0;
    if (resid) { out.push(resid + ' residuo(s) en el documento (RN-PT-88)'); }
    if (e.alcance.IL && M.docEstado && ['Candidato', 'Publicado'].indexOf(M.docEstado(e)) < 0) { out.push('el documento no est\u00e1 en Candidato; falta la verificaci\u00f3n cruzada (RN-PT-86)'); }
    if (e.alcance.IM && M.imPendiente) { var ip = M.imPendiente(e); if (ip) { out.push('informe maestro sin terminar: ' + ip); } }
    if (e.alcance.DI && !e.correccion && (!e.paquete || e.paquete.estado !== 'Generado')) { out.push('paquete de soporte de la DI ' + (e.paquete ? 'desactualizado' : 'sin generar') + ' (RN-PT-81)'); }
    if (e.alcance.CBC && M.cbcPendiente) { var cp = M.cbcPendiente(e); if (cp) { out.push('pa\u00eds por pa\u00eds: ' + cp); } }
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
    var nvE = M.enc(id); if (M.ME.cara === 'cliente' && nvE && M.novAccesoCliente && !M.novAccesoCliente(nvE)) { M.toast('El acceso a este encargo venci' + String.fromCharCode(243)); return; }
    var e = M.enc(id); if (!e) { return; }
    if (F.bg) { M.closeModal(F.bg); }
    var cli = M.ME.cara === 'cliente';
    if (cli && CLI_TABS.map(function (t) { return t[0]; }).indexOf(tab) < 0) { tab = 'formularios'; }
    F.e = e; F.tab = tab || 'resumen';
    F.bg = M.modal('<div class="fx-wrap"><div class="f-side" id="f-side"></div><div class="f-main"><div class="f-head" id="f-head"></div><div class="f-body" id="f-body"></div></div></div>', 'ficha', function () { F.bg = null; F.e = null; M.refreshAll(); });
    F.bg.classList.toggle('ficha-cli', cli);
    M.refreshFicha();
  };
  M.refreshFicha = function () { if (!F.e) { return; } M.recalc(F.e); renderSide(); renderHead(); renderBody(); M.persist(); };
  ACT.openEnc = function (el) { M.openEnc(el.getAttribute('data-id'), el.getAttribute('data-tab')); };
  ACT.fTab = function (el) { F.tab = el.getAttribute('data-t'); renderHead(); renderBody(); };

  /* El cliente ve su encargo en 3 pasos, sin el panel interno de la firma */
  var CLI_TABS = [['formularios', 'Entregar informaci\u00f3n', 1], ['entregables', 'Recibir entregables', 2], ['presentacion', 'Confirmar la presentaci\u00f3n', 3]];
  M.CLI_TABS = CLI_TABS;
  /* Quita los codigos internos (reglas, compuertas) de lo que lee el cliente */
  M.sinCodigos = function (s) { return String(s).replace(/\s*\((?:RN-PT-\d+(?:\s*y\s*RN-PT-\d+)?|KDM-\d+)\)/g, '').replace(/RN-PT-\d+:\s*/g, '').replace(/:\s*RN-PT-\d+/g, '').replace(/\s*\u00b7\s*RN-PT-\d+/g, ''); };
  function renderSide() {
    if (M.ME.cara === 'cliente') { M.$('#f-side').innerHTML = ''; return; }
    var e = F.e, c = M.cliente(e.clienteId), html = '';
    html += '<div class="who-c"><span class="tile" style="background:' + c.color + '">' + h(c.nombre.charAt(0)) + '</span><div><div class="nm">' + h(c.nombre) + '</div><div class="sb">NIT ' + L.nitFmt(c.nit) + ' \u00b7 ' + h(c.ciudad) + '</div></div></div>';
    html += '<div style="display:flex;gap:6px;flex-wrap:wrap">' + L.semHtml(e.sem) + M.etapaPill(e.etapa) + '<span class="pill t-violet">AG ' + e.ag + '</span>' + (e.correccion ? '<span class="pill t-amber">Correcci\u00f3n</span>' : '') + '</div>';
    html += '<div class="muted" style="font-size:11.5px">' + h(e.sem.txt) + ' \u00b7 regla de sem\u00e1foro RN-PT-92</div>';
    html += '<h6>Obligaciones y vencimientos</h6>' + (M.sujOrigenHtml ? M.sujOrigenHtml(e) : '') + '<div>';
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      var on = e.alcance[k], st = e.oblEstado[k] || {}, v = M.venceObl(e, k), nt = on && k === 'CBC' && M.cbcModo(e) === 'Notifica' ? ' <span class="src" id="cbc-como" title="Quien solo notifica lo hace en la fecha de la declaraci\u00f3n informativa; diciembre es para quien presenta el informe">' + (e.alcance.DI ? 'va en el F120' : 'por correo') + '</span>' : '';
      html += '<div class="obl-row"><span class="k">' + M.OBL_CORTO[k] + '</span><span>' + (on ? M.fd(v) + nt : '<span class="muted">No aplica</span>') + '</span><span class="sp"></span>' + (on ? '<span class="pill ' + (st.estado === 'Presentada' || st.estado === 'Notificada' ? 't-green' : 't-amber') + '" title="' + h(st.acuse || '') + '">' + h(st.estado) + '</span>' : '') + (M.novOblBtn ? M.novOblBtn(e, k) : '') + '</div>';
    });
    html += '</div><div class="src-box">Vence el <b>' + (e.venceOrd ? e.venceOrd + '.\u00ba d\u00eda h\u00e1bil' : M.fd(e.vence)) + '</b>' + (e.venceOrd ? ' de septiembre de ' + (e.ag + 1) : '') + ' por d\u00edgito ' + L.ultimoDigito(c.nit) + ' del NIT \u00b7 D. 2229/2023 art. 1.6.1.13.2.28.' + (e.alcance.CBC ? (M.cbcModo(e) === 'Presenta' ? ' Pa\u00eds por pa\u00eds: presenta el informe, 10.\u00ba h\u00e1bil de diciembre.' : ' Pa\u00eds por pa\u00eds: solo notifica, ' + (e.alcance.DI ? 'dentro de la declaraci\u00f3n informativa' : 'por correo') + ', en esa misma fecha.') : '') + '</div>';
    if (M.ME.cara === 'firma') {
      html += '<h6>Compuertas (decide una persona)</h6><div class="gate-l">' + M.gates(e).map(function (g) { return '<div class="gate-it ' + (g.na ? 'na' : g.ok ? 'ok' : 'no') + '" data-gate="' + g.id + '" data-est="' + g.estado + '"><span class="ic">' + (g.na ? '\u2013' : g.ok ? '\u2713' : '!') + '</span><div><b>' + g.id + ' \u00b7 ' + g.n + ' \u00b7 ' + g.estado + '</b><span>' + h(g.motivo) + '</span></div></div>'; }).join('') + '</div>';
      var ajR = M.ajusteDe && !e.borrador ? M.ajusteDe(e) : null;
      if (ajR && !ajR.dentro && ajR.lado === 'bajo') {
        html += '<div class="note ' + (ajR.conf ? 'amber' : 'red') + '" id="emi-aj" style="margin:8px 0">' + I('alert') + '<div><b>Resultado del estudio: fuera del rango.</b> El indicador de la parte analizada (' + M.num(ajR.ind, 2) + ' %) queda por debajo del rango (de ' + M.num(ajR.r.q1, 2) + ' % a ' + M.num(ajR.r.q3, 2) + ' %, mediana ' + M.num(ajR.r.med, 2) + ' %). ' +
          (ajR.conf ? 'Ajuste a la mediana confirmado por ' + h(M.user(ajR.conf.por).nombre) + ' el ' + M.fd(M.parseIso(ajR.conf.f)) + ': <b>' + M.money(ajR.conf.monto) + '</b> (casilla 86 del 1125). Quien aprueba la emisi\u00f3n la aprueba con esta cifra a la vista, y el cliente la ver\u00e1 en su portal al publicar.' : 'El ajuste a la mediana est\u00e1 sin confirmar' + (ajR.propuesta ? ' (propuesta ' + M.money(ajR.propuesta) + ')' : '') + ': lo confirma quien documenta, en An\u00e1lisis.') + '</div></div>';
      }
      html += '<h6>Chequeos autom\u00e1ticos (los calcula el sistema)</h6><div class="gate-l">' + M.chequeos(e).map(function (c) { return '<div class="gate-it ' + (c.ok ? 'ok' : 'no') + '" data-chk="' + c.id + '"><span class="ic">' + (c.ok ? '\u2713' : '!') + '</span><div><b>' + c.n + '</b><span>' + h(c.motivo) + '</span></div></div>'; }).join('') + '</div>';
    }
    html += '<h6>Equipo</h6><div class="who">' + [['Gerente', e.gerenteId], ['Socio', e.socioId], ['Documentador', e.docId], ['Calidad', e.qaId]].map(function (x) { return '<div style="display:flex;gap:8px;align-items:center;font-size:12px"><span class="muted" style="width:90px">' + x[0] + '</span>' + M.avatar(M.user(x[1])) + '</div>'; }).join('') + '</div>';
    if (M.novEquipoHtml) { html += M.novEquipoHtml(e); }
    M.$('#f-side').innerHTML = html;
  }
  var TABS = [['resumen', 'Resumen', 'eye'], ['vinculados', 'Vinculados', 'users'], ['matriz', 'Matriz de operaciones', 'sheet'], ['formularios', 'Formularios', 'form'], ['analisis', 'An\u00e1lisis econ\u00f3mico', 'chart'], ['documento', 'Documento', 'file'], ['maestro', 'Maestro y CbC', 'globe'], ['flujos', 'Programaci\u00f3n y tareas', 'repeat'], ['sanciones', 'Sanciones', 'scale'], ['bitacora', 'Bit\u00e1cora', 'history']];
  function renderHeadCli() {
    var e = F.e, c = M.cliente(e.clienteId);
    var html = '<div class="f-top"><div style="flex:1"><div class="f-title">' + h(M.encTitulo(e)) + '</div><div class="f-meta"><span class="chip">' + I('building') + h(c.nombre) + '</span><span class="chip">' + I('calendar') + (e.correccion ? 'Fecha acordada: ' : 'Presentaci\u00f3n ante la DIAN: ') + M.fd(e.vence) + '</span>' + (M.novPill ? M.novPill(e) : '') + '</div></div>';
    html += '<button class="btn btn-sm" data-act="closeTop">' + I('chevl') + 'Mis encargos</button><button class="modal-x" data-act="closeTop">' + I('x') + '</button></div>';
    html += '<div class="f-tabs">' + CLI_TABS.map(function (t) { return '<button class="f-tab ' + (F.tab === t[0] ? 'on' : '') + '" data-act="fTab" data-t="' + t[0] + '"><b class="n">' + t[2] + '</b>' + t[1] + '</button>'; }).join('') + '</div>';
    M.$('#f-head').innerHTML = html;
  }
  function renderHead() {
    if (M.ME.cara === 'cliente') { return renderHeadCli(); }
    var e = F.e, cl = M.ME.cara === 'cliente';
    var tabs = cl ? TABS.filter(function (t) { return ['resumen', 'formularios', 'flujos'].indexOf(t[0]) >= 0; }) : TABS.filter(function (t) { return t[0] !== 'maestro' || (M.tieneMaestro && M.tieneMaestro(F.e)); });
    var html = '<div class="f-top"><div style="flex:1"><span class="code">' + e.codigo + '</span><div class="f-title">' + h(M.cliente(e.clienteId).nombre) + ' \u00b7 AG ' + e.ag + (e.correccion ? ' \u00b7 correcci\u00f3n' : '') + '</div>';
    html += '<div class="f-meta"><span class="chip">' + I('globe') + (e.grupoMultinacional ? 'Grupo multinacional' : 'Sin grupo multinacional') + '</span>' + (e.matriz ? '<span class="chip">' + I('building') + h(e.matriz) + '</span>' : '') + '<span class="chip">' + I('dollar') + M.money(M.opsTotal(e)) + ' en operaciones</span>' + (e.borrador ? '<span class="pill t-amber" id="f-borrador">Borrador \u00b7 por activar</span>' : '') + (M.novPill ? M.novPill(e) : '') + '</div></div>';
    html += '<button class="modal-x" data-act="closeTop">' + I('x') + '</button></div>';
    if (!cl) {
      html += '<div class="f-actions">' + (M.novBtns ? M.novBtns(e) : '') + (e.borrador ? '<button class="btn btn-sm btn-primary" data-act="fActivar" id="f-activar">' + I('zap') + 'Activar encargo</button>' : '') + '<button class="btn btn-sm" data-act="fRecalc">' + I('calc') + 'Recalcular obligaciones</button><button class="btn btn-sm" data-act="fArr" id="f-arr">' + I('gate') + 'Aprobar insumos (C-ARR)</button><button class="btn btn-sm" data-act="fAprobar">' + I('shield') + 'Aprobar emisi\u00f3n (C-EMI)</button><button class="btn btn-sm" data-act="fPublicar" id="f-pub">' + I('share') + 'Publicar versi\u00f3n</button><button class="btn btn-sm btn-ghost" data-act="fPaquete">' + I('download') + 'Paquete 1125 (simulado)</button></div>';
    }
    html += '<div class="f-tabs">' + tabs.map(function (t) { return '<button class="f-tab ' + (F.tab === t[0] ? 'on' : '') + '" data-act="fTab" data-t="' + t[0] + '">' + I(t[2]) + t[1] + '</button>'; }).join('') + '</div>';
    M.$('#f-head').innerHTML = html;
  }
  ACT.closeTop = function () { if (F.bg) { M.closeModal(F.bg); } };
  function renderBody() {
    var fn = { resumen: tResumen, vinculados: tVinc, matriz: tMatriz, formularios: M.tForms, analisis: tAnalisis, documento: M.tDoc, maestro: function (e) { return M.tMaestro(e); }, flujos: tFlujos, sanciones: tSanc, bitacora: tBit, entregables: tEntCli, presentacion: tPresCli }[F.tab];
    var html = fn(F.e);
    M.$('#f-body').innerHTML = M.ME.cara === 'cliente' ? M.sinCodigos(html) : html;
  }
  M.renderFichaBody = renderBody;

  /* ---------------- Cara cliente: paso 2 (entregables) y paso 3 (presentacion) ---------------- */
  function partesEnt(e) { var s = M.entregablesHtml(e), i = s.indexOf('<div class="sec" id="acuses"'); return i < 0 ? [s, ''] : [s.slice(0, i), s.slice(i)]; }
  function tEntCli(e) {
    return '<div class="note blue" style="margin-bottom:12px">' + I('download') + '<div>Cuando la firma termine el an\u00e1lisis publica aqu\u00ed el informe y los archivos para presentar. Desc\u00e1rguelos con un enlace temporal.</div></div>' + partesEnt(e)[0];
  }
  function tPresCli(e) {
    var pub = !!(e.doc && e.doc.pub);
    return '<div class="note blue" style="margin-bottom:12px">' + I('check') + '<div>' + (pub ? 'Usted presenta ante la DIAN con su firma electr\u00f3nica; el sistema no presenta. Despu\u00e9s cargue aqu\u00ed el acuse de cada obligaci\u00f3n con su archivo, n\u00famero y fecha. Con todos los acuses el encargo queda Presentado.' : 'Este paso se habilita cuando la firma publique los entregables; antes no hay nada que presentar ni acuses que cargar.') + '</div></div>' + partesEnt(e)[1] + '<div style="display:flex;gap:8px;flex-wrap:wrap;margin-top:8px">' + (M.novEquipoHtml ? M.novEquipoHtml(e) : '') + '</div>';
  }

  /* ---------------- Resumen ---------------- */
  function tResumen(e) {
    var s = e.suj, p = L.param(e.ag), html = '<div class="sec-grid">' + (M.ME.cara === 'firma' && M.pulsoHtml ? M.pulsoHtml(e) : '');
    html += '<div class="sec full"><div class="sec-h">' + I('calc') + '<h5>\u00bfPor qu\u00e9 tiene estas obligaciones?</h5><span class="sp"></span><span class="src" title="Fuente: ' + h(p.fuentes.uvt) + '">UVT ' + e.ag + ' = ' + M.money(p.uvt) + '</span></div><div class="obl-grid" id="obl-grid">';
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      var o = s.obligaciones[k], on = e.alcance[k];
      html += '<div class="oblcard ' + (on ? '' : 'off') + '" data-obl="' + k + '"><span class="big">' + M.OBL_CORTO[k] + '</span><div><div class="t">' + M.OBL_TXT[k] + (k === 'CBC' && on ? ' \u00b7 ' + o.modo : '') + '</div><div class="s">' + h(o.motivo) + '</div><div class="src-box">Fuente: <b>' + h(o.fuente) + '</b></div></div></div>';
    });
    html += '</div></div>';
    html += '<div class="sec full"><div class="sec-h">' + I('sheet') + '<h5>Sujeci\u00f3n por tipo de operaci\u00f3n (tope ' + M.num(p.topeTipo) + ' UVT; parte JNC ' + M.num(p.topeJnc) + ' UVT)</h5></div><table class="dt"><thead><tr><th>Tipo</th><th class="num">Monto base</th><th class="num">UVT</th><th class="num">Parte JNC (UVT)</th><th>Resultado</th></tr></thead><tbody>';
    s.tipos.forEach(function (t) { html += '<tr><td class="ro">' + h(L.tipoTxt(t.tipo)) + (L.esPrestamo(t.tipo) ? ' <span class="src" title="Los pr\u00e9stamos se miden por el principal (DUR 1.2.2.1.2)">principal</span>' : '') + '</td><td class="ro num">' + M.money(t.total) + '</td><td class="ro num">' + M.num(t.uvt) + '</td><td class="ro num">' + M.num(t.jncUvt) + '</td><td class="ro">' + (t.documenta ? '<span class="pill t-blue">Documenta en IL</span>' : t.incompleta ? '<span class="pill t-amber">Incompleta</span>' : '<span class="pill t-slate">Solo se declara</span>') + ' <span class="muted">' + h(t.motivo) + '</span></td></tr>'; });
    html += '</tbody></table></div>';
    html += '<div class="sec"><div class="sec-h">' + I('gauge') + '<h5>Avance</h5></div>' + M.barHtml(e.avance) + '<div class="step-chain" style="margin-top:10px">' + M.COLUMNAS.map(function (c, i) { var k = M.COLUMNAS.indexOf(e.etapa); return (i ? '<i>\u203a</i>' : '') + '<span class="' + (i < k ? 'done' : i === k ? 'cur' : '') + '">' + h(c) + '</span>'; }).join('') + '</div></div>';
    if (M.ME.cara === 'firma') {
      html += '<div class="sec" id="hz-sec"><div class="sec-h">' + I('alert') + '<h5>Hallazgos de calidad</h5><span class="sp"></span><button class="btn btn-sm" data-act="newHallazgo">' + I('plus') + 'Hallazgo</button></div>';
      html += (e.hallazgos || []).length ? e.hallazgos.map(function (x) { return '<div class="obl-row" data-hz="' + x.id + '"><span class="pill ' + (x.sev === 'A' ? 't-rose' : x.sev === 'B' ? 't-amber' : 't-slate') + '">' + x.sev + '</span><span>' + h(x.txt) + ' <span class="src">' + x.ri + '</span>' + (x.tipo ? ' <span class="src" title="Tipo de hallazgo">' + x.tipo + '</span>' : '') + (x.evidencia ? '<br><span class="muted" style="font-size:11.5px">Evidencia de la correcci\u00f3n: ' + h(x.evidencia) + '</span>' : '') + '</span><span class="sp"></span>' + (x.estado === 'Cerrado' ? '<span class="pill t-green">Cerrado</span>' : '<button class="btn btn-sm" data-act="closeHallazgo" data-id="' + x.id + '">Cerrar</button>') + '</div>'; }).join('') : '<div class="muted" style="font-size:12.5px">Sin hallazgos.</div>';
      html += '</div>';
    } else { html += M.entregablesHtml(e); }
    html += '</div>';
    return html;
  }
  ACT.fRecalc = function () { M.recalc(F.e); M.log(F.e, 'Obligaciones recalculadas con par\u00e1metros AG ' + F.e.ag); M.refreshFicha(); M.toast('Obligaciones recalculadas: ' + ['DI', 'IL', 'IM', 'CBC'].filter(function (k) { return F.e.alcance[k]; }).map(function (k) { return M.OBL_CORTO[k]; }).join(', ')); };
  ACT.newHallazgo = function () {
    var ris = (F.e.expediente || []).map(function (x) { return '<option value="' + x.ri + '">' + x.ri + ' \u00b7 ' + h(x.nombre) + '</option>'; }).join('');
    var body = '<div class="fx"><div class="fld"><label>Severidad <span class="req">*</span></label><select class="in" id="hz-sev"><option>A</option><option>B</option><option>C</option></select></div><div class="fld"><label>Tipo <span class="req">*</span></label><select class="in" id="hz-tipo"><option value="">Seleccione...</option>' + Object.keys(M.HZ_TIPOS).map(function (k) { return '<option value="' + k + '">' + h(M.HZ_TIPOS[k]) + '</option>'; }).join('') + '</select></div><div class="fld w3"><label>Evidencia en el expediente (RI-nn) <span class="req">*</span></label><select class="in" id="hz-ri"><option value="">Seleccione...</option>' + ris + '</select><span class="help">RN-PT-91: sin RI-nn no se guarda</span></div><div class="fld w6"><label>Descripci\u00f3n <span class="req">*</span></label><input class="in" id="hz-txt" placeholder="Ej.: tasa del pr\u00e9stamo con error de escala"></div></div>';
    M.modal('<div class="modal-head"><h3>Nuevo hallazgo de calidad</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="saveHallazgo" id="hz-save">Guardar</button></div>', 'sm');
  };
  ACT.saveHallazgo = function () {
    var ri = M.$('#hz-ri').value, txt = M.$('#hz-txt').value.trim();
    if (!ri) { M.$('#hz-ri').closest('.fld').classList.add('err'); M.toast('RN-PT-91: un hallazgo sin RI-nn no se guarda'); return false; }
    if (!txt) { M.$('#hz-txt').closest('.fld').classList.add('err'); return false; }
    var tp = M.$('#hz-tipo').value; if (!tp) { M.$('#hz-tipo').closest('.fld').classList.add('err'); M.toast('Elija el tipo de hallazgo'); return false; }
    F.e.hallazgos.push({ id: M.uid('h'), sev: M.$('#hz-sev').value, tipo: tp, ri: ri, txt: txt, estado: 'Abierto', por: M.ME.id });
    if (M.novHallazgoPost) { M.novHallazgoPost(F.e, M.$('#hz-sev').value); }
    M.log(F.e, 'Hallazgo ' + M.$('#hz-sev').value + ' registrado (' + ri + ')'); M.closeModal(); M.refreshFicha(); M.toast('Hallazgo registrado; sem\u00e1foro: ' + F.e.sem.c);
    return true;
  };
  M.HZ_TIPOS = { 'AL-DI': 'Informe local distinto a la declaraci\u00f3n (cotejo AL-DI)', RANGO: 'Rango o tabla de comparables', CIFRA: 'Cifra sin fuente', RESIDUO: 'Residuo en el texto', FORMATO: 'Formato y presentaci\u00f3n', INSUMO: 'Insumo incompleto del cliente' };
  ACT.closeHallazgo = function (el) {
    var x = F.e.hallazgos.filter(function (y) { return y.id === el.getAttribute('data-id'); })[0];
    if (M.ME.rol === 'T-QA' && M.ME.id === F.e.docId) { M.log(F.e, 'Intento bloqueado por segregaci\u00f3n: ' + M.ME.nombre + ' quiso cerrar un hallazgo sobre su propio trabajo'); M.persist(); M.toast('Segregaci\u00f3n: nadie revisa ni aprueba lo que \u00e9l mismo hizo'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (M.ME.rol !== 'T-QA') { M.toast('Solo Calidad (T-QA) cierra un hallazgo, con evidencia de la correcci\u00f3n. Usuario actual: ' + M.ME.rolTxt); return false; }
    var ris = '<option value="">(opcional)</option>' + (F.e.expediente || []).map(function (r) { return '<option value="' + r.ri + '">' + r.ri + ' \u00b7 ' + h(r.nombre) + '</option>'; }).join('');
    M.modal('<div class="modal-head"><h3>Cerrar hallazgo ' + x.sev + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><p class="muted" style="margin:0 0 10px">' + h(x.txt) + ' (' + x.ri + ')</p><div class="fx"><div class="fld w6"><label>Evidencia de la correcci\u00f3n <span class="req">*</span></label><textarea class="in" id="hc-ev" placeholder="Qu\u00e9 se corrigi\u00f3 y d\u00f3nde se ve"></textarea></div><div class="fld w3"><label>Soporte en el expediente</label><select class="in" id="hc-ri">' + ris + '</select></div></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="saveCierre" data-id="' + x.id + '" id="hc-ok">Cerrar hallazgo</button></div>', 'sm');
    return true;
  };
  ACT.saveCierre = function (el) {
    var x = F.e.hallazgos.filter(function (y) { return y.id === el.getAttribute('data-id'); })[0], ev = M.$('#hc-ev').value.trim(), ri = M.$('#hc-ri').value;
    if (!ev) { M.$('#hc-ev').closest('.fld').classList.add('err'); M.toast('Sin evidencia de la correcci\u00f3n el hallazgo no se cierra'); return false; }
    x.estado = 'Cerrado'; x.evidencia = ev + (ri ? ' (' + ri + ')' : ''); x.cerradoPor = M.ME.id; x.fCierre = M.iso(M.TODAY);
    M.log(F.e, 'Hallazgo ' + x.sev + ' cerrado por ' + M.ME.nombre + ' con evidencia: ' + x.evidencia); M.closeModal(); M.refreshFicha(); M.toast('Hallazgo cerrado; sem\u00e1foro: ' + F.e.sem.c);
    return true;
  };
  ACT.fArr = function () {
    var e = F.e;
    if (M.ME.rol !== 'T-SOC') { M.toast('Solo el socio (T-SOC) aprueba la compuerta C-ARR. Usuario actual: ' + M.ME.rolTxt); return false; }
    if (M.esSocioDe && !M.esSocioDe(e)) { M.toast('Solo ' + M.user(M.aprobadorDe(e).socio).nombre + ' (socia del encargo) o su suplente vigente aprueba C-ARR'); return false; }
    if (e.arrPor) { M.toast('C-ARR ya fue aprobada por ' + M.user(e.arrPor).nombre); return false; }
    var pend = M.formsPend(e);
    if (pend.length) { M.toast('C-ARR bloqueada: ' + pend.map(function (k) { return k + ' ' + e.forms[k].estado.toLowerCase(); }).join(', ') + '. Sin los formularios aceptados no hay arranque (compuerta C-ARR)'); return false; }
    var sinC = M.formsSinContenido(e);
    if (sinC.length) { M.log(e, 'Intento bloqueado: C-ARR con ' + sinC.join(', ') + ' aceptado(s) sin lo obligatorio diligenciado (RN-PT-40)'); M.persist(); M.toast('C-ARR bloqueada: ' + sinC.join(', ') + ' figura(n) aceptado(s) sin lo obligatorio diligenciado. Un formulario con solo el encabezado no da arranque (RN-PT-40).'); return false; }
    var brs = M.brechasDe(e);
    if (brs.length) {
      /* Con brechas la socia decide con la limitacion a la vista: resumen antes de aprobar */
      var nas = M.FORM_KEYS.filter(function (k) { return e.forms[k].estado === 'No aplica'; });
      var body = '<p style="margin:0 0 8px;font-size:13px">El arranque se aprueba con <b>' + brs.length + ' brecha(s)</b>: documentos que el cliente declar\u00f3 que no existen y que la firma admiti\u00f3. El estudio sale con esa limitaci\u00f3n.</p>' + brs.map(function (b) { return '<div class="obl-row" data-arrbr="' + b.k + '-' + b.q + '"><span class="pill t-amber">' + b.k + '</span><span><b>' + M.h(b.l) + '</b><br><span class="src">' + M.h(b.m) + (b.por ? ' \u00b7 admitida por ' + M.h(M.user(b.por).nombre) : '') + '</span></span></div>'; }).join('') + (nas.length ? '<div class="muted" style="font-size:12px;margin-top:8px">No aplican: ' + nas.map(function (k) { return k + ' (' + M.h(e.forms[k].motivoNa || 'sin motivo') + ')'; }).join('; ') + '.</div>' : '');
      M.modal('<div class="modal-head"><h3>Aprobar el arranque de ' + e.codigo + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body" id="arr-resumen">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="fArrOk" id="arr-ok">' + I('gate') + 'Aprobar con estas brechas</button></div>', 'md');
      return true;
    }
    return arrAprobar(e);
  };
  function arrAprobar(e) {
    e.arrPor = M.ME.id; if (M.COLUMNAS.indexOf(e.etapa) <= 2) { e.etapa = M.COLUMNAS[3]; M.moveTasksTo(e, 3); }
    M.log(e, 'Compuerta C-ARR aprobada por ' + M.ME.nombre + (M.nBrechas(e) ? ' con ' + M.nBrechas(e) + ' brecha(s) admitida(s) a la vista: ' + M.brechasDe(e).map(function (b) { return b.k + ' \u00b7 ' + b.l; }).join('; ') : '') + ': arranque aprobado');
    M.refreshFicha(); M.toast('C-ARR aprobada: el encargo pasa a An\u00e1lisis'); return true;
  }
  ACT.fArrOk = function (el) {
    var e = F.e;
    if (M.ME.rol !== 'T-SOC' || (M.esSocioDe && !M.esSocioDe(e))) { M.toast('Solo la socia del encargo aprueba C-ARR'); return false; }
    if (e.arrPor || M.formsPend(e).length || M.formsSinContenido(e).length) { M.closeModal(el.closest('.modal-bg')); return false; }
    M.closeModal(el.closest('.modal-bg')); return arrAprobar(e);
  };
  ACT.fAprobar = function () {
    var e = F.e;
    if (M.ME.rol !== 'T-SOC') { M.toast('Solo el socio (T-SOC) aprueba la emisi\u00f3n. Usuario actual: ' + M.ME.rolTxt); return false; }
    if (M.ME.id === e.docId) { M.toast('RN-PT-93: quien aprueba no puede ser el documentador'); return false; }
    if (e.aprobadoPor) { M.toast('La emisi\u00f3n ya est\u00e1 aprobada por ' + M.user(e.aprobadoPor).nombre); return false; }
    var falt = M.emiFaltas(e);
    if (falt.length) { M.toast('C-EMI bloqueada: ' + falt[0] + (falt.length > 1 ? ' (y ' + (falt.length - 1) + ' pendiente(s) m\u00e1s)' : '')); M.log(e, 'Intento de aprobar la emisi\u00f3n bloqueado: ' + falt.join('; ')); M.persist(); return false; }
    e.aprobadoPor = M.ME.id; e.emiF = M.iso(M.TODAY); e.emiHuella = M.emiHuella ? M.emiHuella(e) : null; e.etapa = 'Aprobaci\u00f3n (C-EMI)'; var ajE = M.ajusteDe ? M.ajusteDe(e) : null; M.log(e, 'Emisi\u00f3n aprobada por ' + M.ME.nombre + ' (C-EMI)' + (ajE && ajE.conf && ajE.conf.monto > 0 ? ', con el ajuste a la mediana de ' + M.money(ajE.conf.monto) + ' a la vista' : '')); M.moveTasksTo(e, 5); M.refreshFicha(); M.toast('Compuerta C-EMI aprobada');
    return true;
  };
  /* La firma no presenta ante la DIAN ni registra acuses: presenta el cliente y carga el soporte (doc.js, acuses) */
  ACT.fPaquete = function () {
    var e = F.e, err = L.validarMatriz(e).filter(function (x) { return x.sev === 'A'; });
    if (err.length) { M.toast('El paquete 1125 no se genera: ' + err.length + ' error(es) A en la matriz'); F.tab = 'matriz'; renderHead(); renderBody(); return false; }
    e.paquete = { estado: 'Generado', f: M.iso(M.TODAY), n: (e.operaciones || []).length };
    M.toast('Paquete 1125 generado (simulado): tabla 1125 con ' + e.paquete.n + ' registros y totales de las casillas 27 a 33');
    M.log(e, 'Paquete 1125 generado (simulado): ' + e.paquete.n + ' registros y totales 27-33'); M.persist(); if (F.tab === 'matriz') { renderBody(); }
    return true;
  };

  /* ---------------- Vinculados ---------------- */
  function tVinc(e) {
    var html = '<div class="form-head"><h5 style="margin:0;font-size:14px">Vinculados del encargo</h5><span class="sp"></span><button class="btn btn-sm btn-primary" data-act="addVinc">' + I('plus') + 'Vinculado</button></div>';
    html += '<table class="dt mtx"><thead><tr><th>Nombre</th><th>Pa\u00eds</th><th>Tipo de vinculaci\u00f3n</th><th>Tax ID</th><th>Ciudad</th><th>Alertas</th><th></th></tr></thead><tbody>';
    e.vinculados.forEach(function (v) {
      var jnc = L.isJnc(v.pais, F.e.ag), paises = L.PAISES.indexOf(v.pais) < 0 ? L.PAISES.concat([v.pais]) : L.PAISES;
      html += '<tr data-vid="' + v.id + '"><td><input class="in" value="' + h(v.nombre) + '" data-on="change:vinc" data-f="nombre"></td><td><select class="in" data-on="change:vinc" data-f="pais">' + paises.map(function (p) { return '<option ' + (p === v.pais ? 'selected' : '') + '>' + h(p) + '</option>'; }).join('') + '</select></td>';
      html += '<td><select class="in" data-on="change:vinc" data-f="tipoVinc">' + Object.keys(L.VINC).map(function (k) { return '<option value="' + k + '" ' + (+k === +v.tipoVinc ? 'selected' : '') + '>' + k + ' \u00b7 ' + L.VINC[k] + '</option>'; }).join('') + '</select></td>';
      html += '<td class="' + (v.taxId || v.sinId ? '' : 'cell-bad') + '"><input class="in" value="' + h(v.taxId) + '" placeholder="Obligatorio" data-on="change:vinc" data-f="taxId"></td><td><input class="in" value="' + h(v.ciudad) + '" data-on="change:vinc" data-f="ciudad"></td>';
      html += '<td class="ro">' + (jnc ? '<span class="flag-jnc" title="Lista del DUR 1.2.2.5.1">JNC</span> ' : '') + (L.CDI.indexOf(v.pais) >= 0 ? '<span class="pill t-green" title="Pa\u00eds con convenio para evitar la doble imposici\u00f3n">CDI</span>' : '') + M.vincIdHtml(e, v) + '</td><td><button class="rm" data-act="rmVinc" data-id="' + v.id + '">\u00d7</button></td></tr>';
    });
    html += '</tbody></table><div class="note" style="margin-top:10px">' + I('alert') + '<div>Al elegir un pa\u00eds de la lista de <b>jurisdicciones no cooperantes</b> (DUR 1.2.2.5.1) el vinculado se marca JNC: sus operaciones cuentan contra el tope de 10.000 UVT y obligan a declarar aunque no se superen los topes de tama\u00f1o (ET 260-7).</div></div>';
    return html;
  }
  ON.vinc = function (el) { var v = F.e.vinculados.filter(function (x) { return x.id === el.closest('tr').getAttribute('data-vid'); })[0]; var f = el.getAttribute('data-f'); v[f] = f === 'tipoVinc' ? +el.value : el.value; M.log(F.e, 'Vinculado ' + v.nombre + ': ' + f + ' = ' + el.value); M.refreshFicha(); if (f === 'pais' && L.isJnc(el.value, F.e.ag)) { M.toast(el.value + ' es jurisdicci\u00f3n no cooperante: operaciones marcadas JNC'); } };
  ACT.addVinc = function () { F.e.vinculados.push({ id: M.uid('v'), nombre: 'Nuevo vinculado', pais: 'Estados Unidos', tipoVinc: 5, taxId: '', ciudad: '' }); M.refreshFicha(); };
  ACT.rmVinc = function (el) { var id = el.getAttribute('data-id'); if (F.e.operaciones.some(function (o) { return o.vinculadoId === id; })) { M.toast('No se puede quitar: tiene operaciones en la matriz'); return; } F.e.vinculados = F.e.vinculados.filter(function (v) { return v.id !== id; }); M.refreshFicha(); };

  /* ---------------- Matriz de operaciones ---------------- */
  function tMatriz(e) {
    var val = L.validarMatriz(e), byCell = {};
    val.forEach(function (x) { if (byCell[x.celda] !== 'A') { byCell[x.celda] = x.sev; } });
    var pq = e.paquete;
    var html = '<div class="form-head"><h5 style="margin:0;font-size:14px">Matriz de operaciones (fuente del formato 1125)</h5>' + (pq ? '<span class="pill ' + (pq.estado === 'Generado' ? 't-green' : 't-rose') + '" id="pq-estado"' + (pq.estado === 'Generado' ? '' : ' title="RN-PT-81: cambi\u00f3 un dato que usa el paquete"') + '>Paquete DI: ' + pq.estado + ' \u00b7 ' + M.fd(M.parseIso(pq.f)) + '</span>' : '') + '<span class="sp"></span><button class="btn btn-sm" data-act="pqTabla" id="pq-tabla-btn">' + I('table') + 'Tabla 1125</button><button class="btn btn-sm" data-act="verXml" id="xml-btn">' + I('file') + 'XML 1125</button><button class="btn btn-sm" data-act="importMatriz">' + I('upload') + 'Importar Excel (simulado)</button><button class="btn btn-sm btn-primary" data-act="addOp">' + I('plus') + 'Operaci\u00f3n</button></div>';
    html += '<table class="dt mtx mtx-ops"><colgroup><col style="width:3%"><col style="width:16%"><col style="width:12.5%"><col style="width:12%"><col style="width:12%"><col style="width:5.5%"><col style="width:7%"><col style="width:8.5%"><col style="width:12%"><col style="width:8.5%"><col style="width:3%"></colgroup><thead><tr><th>Fila</th><th>B \u00b7 Tipo (casilla 61)</th><th>C \u00b7 Vinculado</th><th class="num">D \u00b7 Monto</th><th class="num">E \u00b7 Principal</th><th class="num">F \u00b7 Tasa %</th><th>M\u00e9todo</th><th>G \u00b7 PLI</th>' + M.mtxExtraTh() + '<th></th></tr></thead><tbody>';
    e.operaciones.forEach(function (o, i) {
      var r = i + 2;
      var cls = function (col) { var s = byCell[col + r]; return s === 'A' ? 'cell-bad' : s ? 'cell-warn' : ''; };
      var pres = L.esPrestamo(o.tipo);
      html += '<tr data-oid="' + o.id + '"><td class="ro muted">' + r + '</td><td class="' + cls('B') + '"><select class="in" data-on="change:op" data-f="tipo">' + Object.keys(L.TIPOS).sort().map(function (k) { return '<option value="' + k + '" ' + (k === o.tipo ? 'selected' : '') + '>' + h(L.tipoTxt(k)) + ' (' + L.TIPOS[k][1] + ')</option>'; }).join('') + '</select></td>';
      html += '<td class="' + cls('C') + '"><select class="in" data-on="change:op" data-f="vinculadoId">' + e.vinculados.map(function (v) { return '<option value="' + v.id + '" ' + (v.id === o.vinculadoId ? 'selected' : '') + '>' + h(v.nombre) + (L.isJnc(v.pais, F.e.ag) ? ' (JNC)' : '') + '</option>'; }).join('') + '</select></td>';
      html += '<td class="' + cls('D') + '"><input class="in" value="' + (o.monto || '') + '" data-on="change:op" data-f="monto" style="text-align:right"></td>';
      html += '<td class="' + cls('E') + '">' + (pres ? '<input class="in" value="' + (o.principal || '') + '" data-on="change:op" data-f="principal" style="text-align:right">' : '<span class="muted">\u2014</span>') + '</td>';
      html += '<td class="' + cls('F') + '">' + (pres ? '<input class="in" value="' + (o.tasa == null ? '' : o.tasa) + '" data-on="change:op" data-f="tasa" style="text-align:right">' : '<span class="muted">\u2014</span>') + '</td>';
      html += '<td><select class="in" data-on="change:op" data-f="metodo"><option value="">\u2014</option>' + Object.keys(L.METODOS).map(function (k) { return '<option value="' + k + '" ' + (k === o.metodo ? 'selected' : '') + ' title="' + L.METODOS[k] + '">' + k + '</option>'; }).join('') + '</select></td>';
      html += '<td class="' + cls('G') + '"><select class="in" data-on="change:op" data-f="pli"><option value="">\u2014</option>' + Object.keys(L.PLI).map(function (k) { return '<option value="' + k + '" ' + (k === o.pli ? 'selected' : '') + '>' + k + '</option>'; }).join('') + '</select></td>';
      html += M.mtxExtraTd(o, cls);
      html += '<td><button class="rm" data-act="rmOp" data-id="' + o.id + '">\u00d7</button></td></tr>';
    });
    html += '</tbody></table>';
    html += '<div class="sec" style="margin-top:12px" id="mtx-val"><div class="sec-h">' + I('check') + '<h5>Validaciones (V1 estructura \u00b7 V2 cuadre con EEFF \u00b7 R1125 reglas del formato \u00b7 RN-PT-51 escala)</h5><span class="sp"></span>' + (val.length ? '<span class="pill t-rose">' + val.length + ' observaci\u00f3n(es)</span>' : '<span class="pill t-green">Sin errores</span>') + '</div>';
    html += val.length ? val.map(function (x) { return '<div class="obl-row"><span class="pill ' + (x.sev === 'A' ? 't-rose' : 't-amber') + '">' + x.sev + '</span><span class="code">' + x.cod + '</span><span class="muted">' + (/^[A-I]\d+$/.test(x.celda) ? 'Hoja Operaciones, celda ' + x.celda + ' <button class="btn btn-sm btn-ghost" data-act="goCell" data-c="' + x.celda + '">Ir</button>' : h(x.celda)) + '</span><span>' + h(x.txt) + '</span></div>'; }).join('') : '<div class="muted" style="font-size:12.5px">La matriz pasa las validaciones. El paquete 1125 se puede generar.</div>';
    html += '</div>';
    html += M.enc1125Html(e);
    html += M.totales1125Html(e);
    return html;
  }
  ACT.goCell = function (el) {
    var c = el.getAttribute('data-c'), col = c.charAt(0), fila = +c.slice(1), f = { B: 'tipo', C: 'vinculadoId', D: 'monto', E: 'principal', F: 'tasa', G: 'pli', H: 'saldo' }[col];
    var tr = M.$$('#f-body table.mtx tbody tr')[fila - 2], inp = tr && (col === 'I' ? tr.querySelector('[data-f="ded"], [data-f="nat"]') : tr.querySelector('[data-f="' + f + '"]'));
    if (!inp) { return; } inp.scrollIntoView({ block: 'center' }); inp.focus(); inp.style.outline = '2px solid var(--t-rose)'; inp.style.outlineOffset = '1px';
  };
  ON.op = function (el) {
    var o = F.e.operaciones.filter(function (x) { return x.id === el.closest('tr').getAttribute('data-oid'); })[0], f = el.getAttribute('data-f'), v = el.value;
    if (f === 'monto' || f === 'principal') { v = Number(String(v).replace(/[^\d]/g, '')) || 0; }
    if (f === 'tasa') { v = v === '' ? null : Number(String(v).replace(',', '.')); }
    o[f] = v; M.log(F.e, 'Matriz: fila ' + (F.e.operaciones.indexOf(o) + 2) + ' ' + f + ' = ' + el.value); if (F.e.doc) { F.e.doc.verificado = false; } M.paqDesact(F.e, 'cambi\u00f3 la fila ' + (F.e.operaciones.indexOf(o) + 2) + ' de la matriz'); M.refreshFicha();
  };
  ACT.addOp = function () { F.e.operaciones.push({ id: M.uid('op'), tipo: '36', vinculadoId: F.e.vinculados[0] && F.e.vinculados[0].id, monto: 0, metodo: 'TU', pli: 'MCG' }); M.paqDesact(F.e, 'se agreg\u00f3 una operaci\u00f3n'); M.refreshFicha(); };
  ACT.rmOp = function (el) { F.e.operaciones = F.e.operaciones.filter(function (o) { return o.id !== el.getAttribute('data-id'); }); M.paqDesact(F.e, 'se quit\u00f3 una operaci\u00f3n'); M.refreshFicha(); };
  M.paqDesact = function (e, motivo) { if (e.paquete && e.paquete.estado === 'Generado') { e.paquete.estado = 'Desactualizado'; M.log(e, 'RN-PT-81: el paquete de la DI queda Desactualizado porque ' + motivo); } };
  ACT.importMatriz = function () {
    var e = F.e, v = e.vinculados[0];
    e.operaciones.push({ id: M.uid('op'), tipo: '42', vinculadoId: v.id, monto: 40000000, principal: 900000000, saldo: 900000000, tasa: 720, metodo: 'PC', ded: 'SI' });
    M.log(e, 'Matriz importada desde Excel (simulado): 1 fila nueva; residuos de Excel limpiados (RN-PT-44)');
    M.refreshFicha(); M.toast('Excel importado (simulado): 1 fila nueva. Revise la tasa: posible error de escala');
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
    html += '<div class="sec full"><div class="sec-h">' + I('table') + '<h5>Comparables (' + acc.length + ' aceptados)</h5><span class="sp"></span><button class="btn btn-sm" data-act="compImp" id="comp-imp">' + I('db') + 'Consultar la base externa (simulado)</button><button class="btn btn-sm" data-act="addComp">' + I('plus') + 'Comparable</button></div><table class="dt"><thead><tr><th>Comparable</th><th class="num">' + h(M.pliIL(e)) + ' %</th><th>Fuente</th><th>Fecha de consulta</th><th>Estado</th><th>Motivo de rechazo</th></tr></thead><tbody>';
    (e.comparables || []).forEach(function (c) { html += '<tr><td class="ro">' + h(c.nombre) + '</td><td class="ro num">' + M.num(c.valor, 2) + '</td><td class="ro ' + (c.fuente ? '' : 'cell-bad') + '">' + h(c.fuente || 'Falta (RN-PT-65)') + '</td><td class="ro">' + h(c.consulta || '') + '</td><td class="ro"><button class="btn btn-sm ' + (c.estado === 'Aceptado' ? '' : 'btn-danger') + '" data-act="toggleComp" data-id="' + c.id + '">' + c.estado + '</button></td><td class="ro muted">' + h(c.motivo) + '</td></tr>'; });
    html += '</tbody></table></div>';
    if (r) {
      var lo = Math.min(r.min, e.pliParte == null ? r.min : e.pliParte) - 1, hi = Math.max(r.max, e.pliParte == null ? r.max : e.pliParte) + 1;
      var x = function (v) { return ((v - lo) / (hi - lo) * 100).toFixed(2) + '%'; };
      html += '<div class="sec full" id="rango"><div class="sec-h">' + I('chart') + '<h5>Rango intercuartil (DUR 1.2.2.2.4.5, c\u00e1lculo literal)</h5></div>';
      html += '<div class="rng"><div class="axis"></div><div class="iqr" style="left:' + x(r.q1) + ';width:calc(' + x(r.q3) + ' - ' + x(r.q1) + ')"></div>' + r.ordenados.map(function (v) { return '<div class="dot" style="left:' + x(v) + '" title="' + M.num(v, 2) + '"></div>'; }).join('') + '<div class="med" style="left:' + x(r.med) + '"></div>' + (e.pliParte != null ? '<div class="me" style="left:' + x(e.pliParte) + '" title="Parte analizada"></div><div class="lt" style="left:' + x(e.pliParte) + ';color:var(--t-rose)">Parte analizada ' + M.num(e.pliParte, 2) + '%</div>' : '') + '<div class="lb" style="left:' + x(r.q1) + '">Q1 ' + M.num(r.q1, 2) + '</div><div class="lb" style="left:' + x(r.med) + '">Med ' + M.num(r.med, 2) + '</div><div class="lb" style="left:' + x(r.q3) + '">Q3 ' + M.num(r.q3, 2) + '</div></div>' + (M.vvGauge ? M.vvGauge(r, e.pliParte) : '');
      html += '<div style="display:grid;grid-template-columns:1fr 1fr;gap:12px;margin-top:10px"><div class="calc">' + r.pasos.map(function (p, i) { return '<div class="calc-row"><span>' + (i + 1) + '. ' + h(p) + '</span><span></span></div>'; }).join('') + '</div>';
      html += '<div><table class="dt"><thead><tr><th>Fila fija del entregable</th><th class="num">Valor</th></tr></thead><tbody>' + [['M\u00ednimo', r.min], ['Q1', r.q1], ['Mediana', r.med], ['Q3', r.q3], ['M\u00e1ximo', r.max]].map(function (y) { return '<tr><td class="ro">' + y[0] + '</td><td class="ro num">' + M.num(y[1], 2) + '</td></tr>'; }).join('') + '</tbody></table>';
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
    var c = F.e.comparables.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0];
    if (c.estado === 'Aceptado') { M.promptModal('Rechazar comparable', 'Motivo del rechazo (queda en la bit\u00e1cora)', 'Funciones no comparables', function (m) { c.estado = 'Rechazado'; c.motivo = m; c.hist = (c.hist || []).concat([{ a: 'Rechazado', m: m, f: M.iso(M.TODAY), u: M.ME.id }]); M.log(F.e, 'Comparable ' + c.nombre + ' rechazado: ' + m); M.marcarDesact(F.e, 'rango', 'se rechaz\u00f3 ' + c.nombre); M.refreshFicha(); }); }
    else { M.promptModal('Restaurar comparable', 'Motivo de la restauraci\u00f3n (queda en el historial)', '', function (m) { if (!(m || '').trim()) { M.toast('Escriba el motivo para restaurar'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return; } c.estado = 'Aceptado'; c.hist = (c.hist || []).concat([{ a: 'Restaurado', m: m, f: M.iso(M.TODAY), u: M.ME.id }]); c.motivo = ''; M.log(F.e, 'Comparable ' + c.nombre + ' RESTAURADO (RN-PT-109): ' + m); M.marcarDesact(F.e, 'rango', 'se restaur\u00f3 ' + c.nombre); M.refreshFicha(); }); }
  };
  var BASE = [['Comparable Uno S.A.', 2.10], ['Comparable Dos Ltd.', 3.40], ['Comparable Tres S.A.', 4.00], ['Comparable Cuatro Inc.', 5.20], ['Comparable Cinco S.A.', 6.80], ['Comparable Seis GmbH', 7.50], ['Comparable Siete S.A.', 8.10], ['Comparable Ocho Ltd.', 9.90], ['Comparable Nueve S.A.', 11.30], ['Comparable Diez Inc.', 14.00]];
  ACT.compImp = function () {
    var e = F.e; if (M.ME.cara === 'cliente') { return false; }
    var gx = M.gateExt(e);
    if (gx.estado !== 'Aprobada') { M.log(e, 'Consulta a la base externa bloqueada para ' + M.ME.nombre + ': C-EXT ' + gx.estado.toLowerCase()); M.persist(); M.toast('Consulta externa sin autorizar (C-EXT ' + gx.estado.toLowerCase() + '): p\u00eddala en esta pesta\u00f1a; la deciden el socio o el gerente'); return false; }
    if ((e.comparables || []).some(function (c) { return c.base; })) { M.toast('Los comparables de la base ya est\u00e1n importados'); return false; }
    e.comparables = (e.comparables || []).concat(BASE.map(function (c, i) { return { id: M.uid('cp'), nombre: c[0], valor: c[1], fuente: 'Base comercial simulada', consulta: M.iso(M.TODAY), anios: '2023-2025', estado: 'Aceptado', motivo: '', base: true }; }));
    e.ext.usada = M.iso(M.TODAY);
    /* El resultado de la consulta queda en el expediente: es el soporte de los comparables (y de un hallazgo sobre ellos) */
    var rc = M.addExp ? M.addExp(e, 'consulta-base-comparables-' + M.iso(M.TODAY) + '.pdf', '0,2 MB') : null; if (rc) { e.ext.ri = rc.ri; }
    M.log(e, BASE.length + ' comparables tra\u00eddos de la base externa (simulado) por ' + M.ME.nombre + ', con fuente y fecha de consulta ' + M.fd(M.TODAY) + ', bajo la autorizaci\u00f3n C-EXT de ' + M.user(e.ext.por).nombre + (rc ? '; el resultado de la consulta queda en el expediente como ' + rc.ri : ''));
    M.marcarDesact(e, 'rango', 'se importaron comparables de la base');
    M.refreshFicha(); M.toast(BASE.length + ' comparables importados con su fuente y fecha de consulta (simulado)' + (rc ? ' \u00b7 consulta guardada como ' + rc.ri : '')); return true;
  };
  ACT.addComp = function () { F.e.comparables.push({ id: M.uid('cp'), nombre: 'Comparable nuevo S.A.', valor: 6.5, fuente: '', consulta: '', anios: '2025', estado: 'Aceptado', motivo: '' }); M.marcarDesact(F.e, 'rango', 'se agreg\u00f3 un comparable'); M.refreshFicha(); M.toast('Comparable agregado sin fuente: el an\u00e1lisis queda incompleto (RN-PT-65)'); };

  /* ---------------- Flujos y tareas ---------------- */
  function tFlujos(e) {
    var ps = M.PROGS.filter(function (x) { return x.encId === e.id; });
    var html = '<div class="sec" id="f-prog" style="margin-bottom:12px"><div class="sec-h">' + I('repeat') + '<h5>Programaci\u00f3n de este encargo</h5><span class="sp"></span><button class="btn btn-sm btn-primary" data-act="verTablero" id="f-vertab">' + I('board') + 'Ver sus tareas en el tablero</button><button class="btn btn-sm" data-act="verProgs" id="f-verprog">' + I('list') + 'Todas las programaciones</button></div>';
    html += ps.length ? ps.map(function (p) { return '<div class="obl-row" data-prog="' + p.id + '"><span class="pill t-violet">' + M.OBL_CORTO[p.obl] + '</span><span>' + h(M.FLUJOS[p.flujo] ? M.FLUJOS[p.flujo].nombre : p.flujo) + ' \u00b7 se dispara ' + p.diasAntes + ' d\u00edas antes del ' + M.fd(M.parseIso(p.vence)) + '</span><span class="sp"></span><span class="pill ' + (p.estado === 'Programada' ? 't-amber' : p.estado === 'Omitida' ? 't-slate' : 't-green') + '">' + h(p.estado) + '</span></div>'; }).join('') : '<div class="muted" style="font-size:12.5px">Sin programaciones: se crean al activar el encargo.</div>';
    html += '<div class="muted" style="font-size:11.5px;margin-top:6px">Las tareas viven en Mis Procesos &gt; Administrar actividades y los flujos en Automatizaci\u00f3n &gt; Flujos del proceso.</div></div>';
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      if (!e.alcance[k]) { return; }
      var p = M.PROGS.filter(function (x) { return x.encId === e.id && x.obl === k; })[0], fl = M.FLUJOS[M.FLUJO_POR_OBL[k]], t = p && p.tareaId && M.tarea(p.tareaId);
      html += '<div class="sec" style="margin-bottom:12px"><div class="sec-h">' + I('flow') + '<h5>' + M.OBL_CORTO[k] + ' \u00b7 ' + h(fl.nombre) + ' <span class="code">' + M.FLUJO_POR_OBL[k] + '</span></h5><span class="sp"></span>';
      html += p ? (t ? '<button class="btn btn-sm" data-act="openTarea" data-tid="' + t.id + '">' + I('board') + 'Tarea ' + t.codigo + ' en el tablero</button> <button class="btn btn-sm" data-act="openFlujo" data-f="' + M.FLUJO_POR_OBL[k] + '">' + I('flow') + 'Ver en el dise\u00f1ador</button>' : '<span class="pill t-violet">Dispara ' + M.fd(M.addDays(M.parseIso(p.vence), -p.diasAntes)) + '</span>' + (M.ME.cara === 'firma' ? ' <button class="btn btn-sm" data-act="dispararProg" data-id="' + p.id + '">' + I('zap') + 'Disparar ahora</button>' : '')) : '<span class="pill t-slate">Sin programar</span>';
      html += '</div>' + M.flowSvg(M.FLUJO_POR_OBL[k], { paso: t ? t.paso : null, hecho: t && t.hecho, e: e }) + '</div>';
    });
    return html || '<div class="muted">Sin obligaciones.</div>';
  }

  ACT.verTablero = function () { var id = F.e.id; M.BOARD.enc = id; if (F.bg) { M.closeModal(F.bg); } M.showTab('tablero'); M.toast('Tablero filtrado por el encargo ' + M.enc(id).codigo); };
  ACT.verProgs = function () { if (F.bg) { M.closeModal(F.bg); } M.showTab('prog'); };

  /* ---------------- Sanciones (calculadora de exposicion) ---------------- */
  M.sancBase = function (e, conducta) {
    var hayP = (e.operaciones || []).some(function (o) { return L.esPrestamo(o.tipo); }), nota = hayP ? ' (en los pr\u00e9stamos cuenta el principal, no los intereses: ET 260-11 par. 2)' : '';
    if (conducta === 'A1') { var tp = ((e.suj && e.suj.tipos) || []).filter(function (t) { return t.documenta; }).map(function (t) { return t.tipo; }); return { v: M.opsBase(e, tp), txt: 'operaciones sujetas a documentar' + (tp.length ? ' (tipos ' + tp.join(', ') + ')' : ' (ning\u00fan tipo documenta)') + nota }; }
    return { v: M.opsBase(e), txt: 'operaciones con vinculados' + nota };
  };
  function tSanc(e) {
    var s = F.sanc, ext = s.conducta === 'B1' || s.conducta === 'A1', b = M.sancBase(e, s.conducta), ops = L.redOpciones(s.conducta);
    if (s.red && ops.indexOf(s.red) < 0) { s.red = ''; }
    var pres = s.unidad === 'habiles' ? L.sumarHabiles(e.vence, s.dias) : M.addDays(e.vence, s.dias);
    var r = L.sancion({ conducta: s.conducta, base: s.conducta === 'B3' ? (s.omit || 0) : b.v, baseJnc: s.conducta === 'B3' ? (s.omitJnc || 0) : 0, vence: e.vence, presenta: pres, opsTotal: M.opsBase(e), ag: e.ag, red: s.red });
    var html = '<div class="note blue" style="margin-bottom:12px">' + I('alert') + '<div>Calculadora de <b>exposici\u00f3n</b> (no es una liquidaci\u00f3n oficial). Cubre cuatro conductas del art. 260-11. <span id="sanc-fuera">' + h(L.SANC_FUERA) + '</span></div></div>';
    html += '<div class="fx"><div class="fld w3"><label>Conducta</label><select class="in" id="sanc-conducta" data-on="change:sanc" data-f="conducta">' + Object.keys(L.CONDUCTAS).map(function (k) { return '<option value="' + k + '" ' + (k === s.conducta ? 'selected' : '') + '>' + k + ' \u00b7 ' + L.CONDUCTAS[k].txt + '</option>'; }).join('') + '</select></div>';
    if (ext) { html += '<div class="fld"><label>D\u00edas de retraso</label><input class="in" id="sanc-dias" type="number" value="' + s.dias + '" data-on="change:sanc" data-f="dias"></div><div class="fld"><label>Contados en</label><select class="in" id="sanc-unidad" data-on="change:sanc" data-f="unidad"><option value="calendario" ' + (s.unidad !== 'habiles' ? 'selected' : '') + '>D\u00edas calendario</option><option value="habiles" ' + (s.unidad === 'habiles' ? 'selected' : '') + '>D\u00edas h\u00e1biles</option></select></div>'; }
    if (s.conducta === 'B3') { html += '<div class="fld w3"><label>Valor omitido, sin jurisdicci\u00f3n no cooperante (COP)</label><input class="in" id="sanc-omit" inputmode="numeric" style="text-align:right" value="' + (s.omit || '') + '" data-on="change:sanc" data-f="omit"></div><div class="fld w3"><label>Valor omitido con jurisdicci\u00f3n no cooperante (COP)</label><input class="in" id="sanc-omit-jnc" inputmode="numeric" style="text-align:right" value="' + (s.omitJnc || '') + '" data-on="change:sanc" data-f="omitJnc"></div>'; }
    html += '<div class="fld w4"><label>Reducci\u00f3n</label><select class="in" id="sanc-red" data-on="change:sanc" data-f="red"><option value="">Sin reducci\u00f3n</option>' + ops.map(function (k) { return '<option value="' + k + '" ' + (k === s.red ? 'selected' : '') + '>' + L.RED[k].corto + '</option>'; }).join('') + '</select><span class="help">' + (s.red ? h(L.RED[s.red].txt) : (ext || s.conducta === 'B5' ? 'En esta conducta solo cabe la del art. 640, que depende de los antecedentes; la del 260-11 no la cubre.' : 'Elija una sola: no se combinan.')) + '</span></div></div>';
    html += '<div class="calc" style="margin-top:12px" id="sanc-res">' + (ext ? '<div class="calc-row"><span>Venc\u00eda el ' + M.fd(e.vence) + ' \u00b7 se presenta el ' + M.fd(pres) + '</span><span></span></div>' : '');
    html += s.conducta === 'B3' ? '<div class="calc-row"><span>Base: lo omitido que usted escribi\u00f3</span><span>' + M.money((s.omit || 0) + (s.omitJnc || 0)) + '</span></div>' : '<div class="calc-row" id="sanc-base"><span>Base: ' + h(b.txt) + '</span><span>' + M.money(b.v) + '</span></div>';
    html += r.pasos.map(function (p) { return '<div class="calc-row"><span>' + h(p) + '</span><span></span></div>'; }).join('') + '<div class="calc-row tot"><span>Exposici\u00f3n estimada (' + h(r.tope) + ')</span><span id="sanc-valor">' + (r.sinBase ? 'Falta el valor omitido' : M.money(r.valor)) + '</span></div></div>';
    html += '<div class="src-box">Fuente: <b>' + h(r.fuente) + '</b> \u00b7 sanci\u00f3n m\u00ednima ET 639 \u00b7 reducciones ET 640 y 260-11 lit. B num. 6 (no se combinan)</div>';
    F.lastSancion = r;
    return html;
  }
  ON.sanc = function (el) { var f = el.getAttribute('data-f'); F.sanc[f] = f === 'dias' ? Number(el.value) : f === 'omit' || f === 'omitJnc' ? (Number(String(el.value).replace(/[^\d]/g, '')) || 0) : el.value; renderBody(); };

  /* ---------------- Bitacora ---------------- */
  function tBit(e) {
    return (M.bitHead ? M.bitHead() : '') + '<div class="tl">' + (e.bitacora || []).map(function (b) { var u = M.user(b.u) || M.ME; return '<div class="tl-it"><span class="tl-dot" style="background:' + u.color + '"></span><div class="tl-h"><b>' + h(b.t) + '</b></div><div class="tl-f"><span>' + (M.bitFecha ? M.bitFecha(b) : M.fd(M.parseIso(b.f))) + '</span><span><b>' + h(u.nombre) + '</b> \u00b7 ' + u.rol + '</span></div></div>'; }).join('') + '</div>';
  }

  /* ---------------- Ficha del cliente ---------------- */
  ACT.openCliente = function (el) {
    var c = M.cliente(el.getAttribute('data-id')), encs = M.ENCARGOS.filter(function (e) { return e.clienteId === c.id; });
    var body = '<div class="kv"><div><div class="k">NIT</div><div class="v">' + L.nitFmt(c.nit) + '</div></div><div><div class="k">Actividad</div><div class="v">' + h(c.actividad) + '</div></div><div><div class="k">Ciudad</div><div class="v">' + h(c.ciudad) + '</div></div><div><div class="k">Contacto</div><div class="v">' + h(c.contacto) + '</div></div></div>';
    body += '<h5 style="margin:16px 0 8px">Encargos por a\u00f1o gravable</h5><div class="flist">' + (encs.length ? encs.map(function (e) { return '<div class="fitem" data-act="openEnc" data-id="' + e.id + '"><span class="code">' + e.codigo + '</span><div><div class="t">AG ' + e.ag + '</div><div class="s">Vence ' + M.fd(e.vence) + '</div></div><span class="sp"></span>' + M.oblHtml(e) + M.etapaPill(e.etapa) + '</div>'; }).join('') : '<div class="muted">Sin encargos.</div>') + '</div>';
    M.modal('<div class="modal-head"><h3>' + h(c.nombre) + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn btn-primary" data-act="newEncargo" data-cli="' + c.id + '">' + I('plus') + 'Nuevo encargo para este cliente</button></div>', 'md');
  };
})();
