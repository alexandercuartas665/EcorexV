/* =====================================================================
   MAQUETA Precios de Transferencia - FICHA DEL ENCARGO (modal con pestanas)
   Resumen | Vinculados | Matriz de operaciones | Formularios del cliente |
   Analisis economico | Flujos y tareas | Sanciones | Bitacora
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;
  var F = M.F = { e: null, tab: 'resumen', bg: null, sanc: { conducta: 'B1', dias: 12, reduccion: false } };

  /* ---------------- Compuertas (C-ARR, C-AM, C-EXT, C-EMI) ---------------- */
  M.gates = function (e) {
    var forms = ['F1', 'F2', 'F3', 'F4'].filter(function (k) { return e.forms[k].estado !== 'Aceptado'; });
    var mA = L.validarMatriz(e).filter(function (x) { return x.sev === 'A'; });
    var comps = (e.comparables || []).filter(function (c) { return c.estado === 'Aceptado'; });
    var sinFuente = comps.filter(function (c) { return !c.fuente || !c.consulta; });
    var hallA = (e.hallazgos || []).filter(function (x) { return x.sev === 'A' && x.estado !== 'Cerrado'; });
    var needIL = e.alcance.IL;
    return [
      { id: 'C-ARR', n: 'Insumos completos', ok: !forms.length, motivo: forms.length ? 'Faltan aceptar: ' + forms.join(', ') + ' (RN-PT-40)' : 'Los 4 formularios aceptados' },
      { id: 'C-AM', n: 'Matriz y sujeci\u00f3n', ok: !mA.length && (e.operaciones || []).length > 0, motivo: mA.length ? mA.length + ' error(es) A en la matriz (V1/R1125)' : 'Matriz sin errores bloqueantes' },
      { id: 'C-EXT', n: 'An\u00e1lisis econ\u00f3mico', ok: !needIL || (comps.length >= 3 && !sinFuente.length && !!e.justMetodo), motivo: !needIL ? 'No obligado a IL' : comps.length < 3 ? 'Menos de 3 comparables aceptados' : sinFuente.length ? 'Comparables sin fuente o fecha (RN-PT-65)' : !e.justMetodo ? 'Falta justificar el m\u00e9todo con los 4 criterios (RN-PT-61)' : 'Rango y m\u00e9todo justificados' },
      { id: 'C-EMI', n: 'Aprobaci\u00f3n del socio', ok: !hallA.length && !!e.aprobadoPor, motivo: hallA.length ? hallA.length + ' hallazgo(s) A abiertos (RN-PT-92)' : !e.aprobadoPor ? 'Pendiente firma del socio' : 'Aprobado por ' + M.user(e.aprobadoPor).nombre }
    ];
  };
  M.gate = function (e, id) { return M.gates(e).filter(function (g) { return g.id === id; })[0]; };

  M.recalc = function (e) {
    var keep = e.alcance; e.alcance = null; M.derivar(e);
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      if (keep && keep[k] && !e.alcance[k] && e.manual && e.manual[k]) { e.alcance[k] = true; }
      if (!e.oblEstado[k]) { e.oblEstado[k] = { estado: 'Pendiente', acuse: '' }; }
      if (e.alcance[k] && e.oblEstado[k].estado === 'No aplica') { e.oblEstado[k].estado = 'Pendiente'; }
      if (!e.alcance[k] && e.oblEstado[k].estado === 'Pendiente') { e.oblEstado[k].estado = 'No aplica'; }
    });
    var col = M.COLUMNAS.indexOf(e.etapa); if (e.etapa !== 'Presentado') { e.avance = Math.max(e.avance || 0, Math.round(col / 6 * 100)); }
    e.sem = L.semaforo(e);
  };

  M.openEnc = function (id, tab) {
    var e = M.enc(id); if (!e) { return; }
    if (F.bg) { M.closeModal(F.bg); }
    F.e = e; F.tab = tab || (M.ME.cara === 'cliente' ? 'formularios' : 'resumen');
    F.bg = M.modal('<div class="fx-wrap"><div class="f-side" id="f-side"></div><div class="f-main"><div class="f-head" id="f-head"></div><div class="f-body" id="f-body"></div></div></div>', 'ficha', function () { F.bg = null; F.e = null; M.refreshAll(); });
    M.refreshFicha();
  };
  M.refreshFicha = function () { if (!F.e) { return; } M.recalc(F.e); renderSide(); renderHead(); renderBody(); M.persist(); };
  ACT.openEnc = function (el) { M.openEnc(el.getAttribute('data-id'), el.getAttribute('data-tab')); };
  ACT.fTab = function (el) { F.tab = el.getAttribute('data-t'); renderHead(); renderBody(); };

  function renderSide() {
    var e = F.e, c = M.cliente(e.clienteId), html = '';
    html += '<div class="who-c"><span class="tile" style="background:' + c.color + '">' + h(c.nombre.charAt(0)) + '</span><div><div class="nm">' + h(c.nombre) + '</div><div class="sb">NIT ' + L.nitFmt(c.nit) + ' \u00b7 ' + h(c.ciudad) + '</div></div></div>';
    html += '<div style="display:flex;gap:6px;flex-wrap:wrap">' + L.semHtml(e.sem) + M.etapaPill(e.etapa) + '<span class="pill t-violet">AG ' + e.ag + '</span></div>';
    html += '<div class="muted" style="font-size:11.5px">' + h(e.sem.txt) + ' \u00b7 regla de sem\u00e1foro RN-PT-92</div>';
    html += '<h6>Obligaciones y vencimientos</h6><div>';
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      var on = e.alcance[k], st = e.oblEstado[k] || {}, v = k === 'CBC' ? e.venceCbc : e.vence;
      html += '<div class="obl-row"><span class="k">' + M.OBL_CORTO[k] + '</span><span>' + (on ? M.fd(v) : '<span class="muted">No aplica</span>') + '</span><span class="sp"></span>' + (on ? '<span class="pill ' + (st.estado === 'Presentada' || st.estado === 'Notificada' ? 't-green' : 't-amber') + '" title="' + h(st.acuse || '') + '">' + h(st.estado) + '</span>' : '') + '</div>';
    });
    html += '</div><div class="src-box">Vence el <b>' + e.venceOrd + '.\u00ba d\u00eda h\u00e1bil</b> de septiembre de ' + (e.ag + 1) + ' por d\u00edgito ' + L.ultimoDigito(c.nit) + ' del NIT \u00b7 D. 2229/2023 art. 1.6.1.13.2.28. CbC: 10.\u00ba h\u00e1bil de diciembre.</div>';
    if (M.ME.cara === 'firma') {
      html += '<h6>Compuertas</h6><div class="gate-l">' + M.gates(e).map(function (g) { return '<div class="gate-it ' + (g.ok ? 'ok' : 'no') + '" data-gate="' + g.id + '"><span class="ic">' + (g.ok ? '\u2713' : '!') + '</span><div><b>' + g.id + ' \u00b7 ' + g.n + '</b><span>' + h(g.motivo) + '</span></div></div>'; }).join('') + '</div>';
    }
    html += '<h6>Equipo</h6><div class="who">' + [['Gerente', e.gerenteId], ['Socio', e.socioId], ['Documentador', e.docId], ['Calidad', e.qaId]].map(function (x) { return '<div style="display:flex;gap:8px;align-items:center;font-size:12px"><span class="muted" style="width:90px">' + x[0] + '</span>' + M.avatar(M.user(x[1])) + '</div>'; }).join('') + '</div>';
    M.$('#f-side').innerHTML = html;
  }
  var TABS = [['resumen', 'Resumen', 'eye'], ['vinculados', 'Vinculados', 'users'], ['matriz', 'Matriz de operaciones', 'sheet'], ['formularios', 'Formularios', 'form'], ['analisis', 'An\u00e1lisis econ\u00f3mico', 'chart'], ['flujos', 'Flujos y tareas', 'flow'], ['sanciones', 'Sanciones', 'scale'], ['bitacora', 'Bit\u00e1cora', 'history']];
  function renderHead() {
    var e = F.e, cl = M.ME.cara === 'cliente';
    var tabs = cl ? TABS.filter(function (t) { return ['resumen', 'formularios', 'flujos'].indexOf(t[0]) >= 0; }) : TABS;
    var html = '<div class="f-top"><div style="flex:1"><span class="code">' + e.codigo + '</span><div class="f-title">' + h(M.cliente(e.clienteId).nombre) + ' \u00b7 AG ' + e.ag + '</div>';
    html += '<div class="f-meta"><span class="chip">' + I('globe') + (e.grupoMultinacional ? 'Grupo multinacional' : 'Sin grupo multinacional') + '</span>' + (e.matriz ? '<span class="chip">' + I('building') + h(e.matriz) + '</span>' : '') + '<span class="chip">' + I('dollar') + M.money(M.opsTotal(e)) + ' en operaciones</span></div></div>';
    html += '<button class="modal-x" data-act="closeTop">' + I('x') + '</button></div>';
    if (!cl) {
      html += '<div class="f-actions"><button class="btn btn-sm" data-act="fRecalc">' + I('calc') + 'Recalcular obligaciones</button><button class="btn btn-sm" data-act="fAprobar">' + I('shield') + 'Aprobar emisi\u00f3n (C-EMI)</button><button class="btn btn-sm" data-act="fPresentar">' + I('upload') + 'Presentar (simulado)</button><button class="btn btn-sm btn-ghost" data-act="fPaquete">' + I('download') + 'Paquete 1125 (simulado)</button></div>';
    }
    html += '<div class="f-tabs">' + tabs.map(function (t) { return '<button class="f-tab ' + (F.tab === t[0] ? 'on' : '') + '" data-act="fTab" data-t="' + t[0] + '">' + I(t[2]) + t[1] + '</button>'; }).join('') + '</div>';
    M.$('#f-head').innerHTML = html;
  }
  ACT.closeTop = function () { if (F.bg) { M.closeModal(F.bg); } };
  function renderBody() {
    var fn = { resumen: tResumen, vinculados: tVinc, matriz: tMatriz, formularios: M.tForms, analisis: tAnalisis, flujos: tFlujos, sanciones: tSanc, bitacora: tBit }[F.tab];
    M.$('#f-body').innerHTML = fn(F.e);
  }
  M.renderFichaBody = renderBody;

  /* ---------------- Resumen ---------------- */
  function tResumen(e) {
    var s = e.suj, p = L.param(e.ag), html = '<div class="sec-grid">';
    html += '<div class="sec full"><div class="sec-h">' + I('calc') + '<h5>\u00bfPor qu\u00e9 tiene estas obligaciones?</h5><span class="sp"></span><span class="src" title="Fuente: ' + h(p.fuentes.uvt) + '">UVT ' + e.ag + ' = ' + M.money(p.uvt) + '</span></div><div class="obl-grid" id="obl-grid">';
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      var o = s.obligaciones[k], on = e.alcance[k];
      html += '<div class="oblcard ' + (on ? '' : 'off') + '" data-obl="' + k + '"><span class="big">' + M.OBL_CORTO[k] + '</span><div><div class="t">' + M.OBL_TXT[k] + (k === 'CBC' && on ? ' \u00b7 ' + o.modo : '') + '</div><div class="s">' + h(o.motivo) + '</div><div class="src-box">Fuente: <b>' + h(o.fuente) + '</b></div></div></div>';
    });
    html += '</div></div>';
    html += '<div class="sec full"><div class="sec-h">' + I('sheet') + '<h5>Sujeci\u00f3n por tipo de operaci\u00f3n (tope ' + M.num(p.topeTipo) + ' UVT; parte JNC ' + M.num(p.topeJnc) + ' UVT)</h5></div><table class="dt"><thead><tr><th>Tipo</th><th class="num">Monto base</th><th class="num">UVT</th><th class="num">Parte JNC (UVT)</th><th>Resultado</th></tr></thead><tbody>';
    s.tipos.forEach(function (t) { html += '<tr><td class="ro">' + h(L.tipoTxt(t.tipo)) + (L.esPrestamo(t.tipo) ? ' <span class="src" title="Los pr\u00e9stamos se miden por el principal (DUR 1.2.2.1.2)">principal</span>' : '') + '</td><td class="ro num">' + M.money(t.total) + '</td><td class="ro num">' + M.num(t.uvt) + '</td><td class="ro num">' + M.num(t.jncUvt) + '</td><td class="ro">' + (t.documenta ? '<span class="pill t-blue">Documenta en IL</span>' : '<span class="pill t-slate">Solo se declara</span>') + ' <span class="muted">' + h(t.motivo) + '</span></td></tr>'; });
    html += '</tbody></table></div>';
    html += '<div class="sec"><div class="sec-h">' + I('gauge') + '<h5>Avance</h5></div>' + M.barHtml(e.avance) + '<div class="step-chain" style="margin-top:10px">' + M.COLUMNAS.map(function (c, i) { var k = M.COLUMNAS.indexOf(e.etapa); return (i ? '<i>\u203a</i>' : '') + '<span class="' + (i < k ? 'done' : i === k ? 'cur' : '') + '">' + h(c) + '</span>'; }).join('') + '</div></div>';
    html += '<div class="sec"><div class="sec-h">' + I('alert') + '<h5>Hallazgos de calidad</h5><span class="sp"></span>' + (M.ME.cara === 'firma' ? '<button class="btn btn-sm" data-act="newHallazgo">' + I('plus') + 'Hallazgo</button>' : '') + '</div>';
    html += (e.hallazgos || []).length ? e.hallazgos.map(function (x) { return '<div class="obl-row"><span class="pill ' + (x.sev === 'A' ? 't-rose' : x.sev === 'B' ? 't-amber' : 't-slate') + '">' + x.sev + '</span><span>' + h(x.txt) + ' <span class="src">' + x.ri + '</span></span><span class="sp"></span>' + (x.estado === 'Cerrado' ? '<span class="pill t-green">Cerrado</span>' : (M.ME.cara === 'firma' ? '<button class="btn btn-sm" data-act="closeHallazgo" data-id="' + x.id + '">Cerrar</button>' : '')) + '</div>'; }).join('') : '<div class="muted" style="font-size:12.5px">Sin hallazgos.</div>';
    html += '</div></div>';
    return html;
  }
  ACT.fRecalc = function () { M.recalc(F.e); M.log(F.e, 'Obligaciones recalculadas con par\u00e1metros AG ' + F.e.ag); M.refreshFicha(); M.toast('Obligaciones recalculadas: ' + ['DI', 'IL', 'IM', 'CBC'].filter(function (k) { return F.e.alcance[k]; }).map(function (k) { return M.OBL_CORTO[k]; }).join(', ')); };
  ACT.newHallazgo = function () {
    var body = '<div class="fx"><div class="fld"><label>Severidad <span class="req">*</span></label><select class="in" id="hz-sev"><option>A</option><option>B</option><option>C</option></select></div><div class="fld"><label>Riesgo RI-nn <span class="req">*</span></label><select class="in" id="hz-ri"><option value="">Seleccione...</option><option>RI-01</option><option>RI-02</option><option>RI-04</option><option>RI-07</option><option>RI-11</option></select><span class="help">RN-PT-91: sin RI-nn no se guarda</span></div><div class="fld w6"><label>Descripci\u00f3n <span class="req">*</span></label><input class="in" id="hz-txt" placeholder="Ej.: tasa del pr\u00e9stamo con error de escala"></div></div>';
    M.modal('<div class="modal-head"><h3>Nuevo hallazgo de calidad</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="saveHallazgo" id="hz-save">Guardar</button></div>', 'sm');
  };
  ACT.saveHallazgo = function () {
    var ri = M.$('#hz-ri').value, txt = M.$('#hz-txt').value.trim();
    if (!ri) { M.$('#hz-ri').closest('.fld').classList.add('err'); M.toast('RN-PT-91: un hallazgo sin RI-nn no se guarda'); return false; }
    if (!txt) { M.$('#hz-txt').closest('.fld').classList.add('err'); return false; }
    F.e.hallazgos.push({ id: M.uid('h'), sev: M.$('#hz-sev').value, ri: ri, txt: txt, estado: 'Abierto' });
    M.log(F.e, 'Hallazgo ' + M.$('#hz-sev').value + ' registrado (' + ri + ')'); M.closeModal(); M.refreshFicha(); M.toast('Hallazgo registrado; sem\u00e1foro: ' + F.e.sem.c);
    return true;
  };
  ACT.closeHallazgo = function (el) { var x = F.e.hallazgos.filter(function (y) { return y.id === el.getAttribute('data-id'); })[0]; x.estado = 'Cerrado'; M.log(F.e, 'Hallazgo ' + x.sev + ' cerrado (' + x.ri + ')'); M.refreshFicha(); M.toast('Hallazgo cerrado'); };
  ACT.fAprobar = function () {
    var e = F.e;
    if (M.ME.rol !== 'T-SOC') { M.toast('Solo el socio (T-SOC) aprueba la emisi\u00f3n. Usuario actual: ' + M.ME.rolTxt); return false; }
    if (M.ME.id === e.docId) { M.toast('RN-PT-93: quien aprueba no puede ser el documentador'); return false; }
    var hallA = (e.hallazgos || []).filter(function (x) { return x.sev === 'A' && x.estado !== 'Cerrado'; });
    if (hallA.length) { M.toast('C-EMI bloqueada: ' + hallA.length + ' hallazgo(s) A abiertos (RN-PT-92)'); return false; }
    var pre = M.gates(e).filter(function (g) { return g.id !== 'C-EMI' && !g.ok; });
    if (pre.length) { M.toast('C-EMI bloqueada: falta ' + pre.map(function (g) { return g.id; }).join(', ')); return false; }
    e.aprobadoPor = M.ME.id; e.etapa = 'Aprobaci\u00f3n (C-EMI)'; M.log(e, 'Emisi\u00f3n aprobada por ' + M.ME.nombre + ' (C-EMI)'); M.moveTasksTo(e, 5); M.refreshFicha(); M.toast('Compuerta C-EMI aprobada');
    return true;
  };
  ACT.fPresentar = function () {
    var e = F.e;
    if (!e.aprobadoPor) { M.toast('No se puede presentar sin la aprobaci\u00f3n C-EMI'); return false; }
    var nAc = 0;
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) { if (e.alcance[k] && ['Presentada', 'Notificada'].indexOf(e.oblEstado[k].estado) < 0) { e.oblEstado[k] = { estado: k === 'CBC' ? 'Notificada' : 'Presentada', acuse: 'Acuse DIAN ' + (91000000 + M.ri(0, 899999)) + ' (simulado)', fecha: M.iso(M.TODAY) }; nAc++; } });
    e.etapa = 'Presentado'; e.presentado = true; e.avance = 100; e.diasRestantes = 0; M.moveTasksTo(e, 6, true);
    M.PROGS.forEach(function (p) { if (p.encId === e.id) { p.estado = 'Cumplida'; } });
    var tarde = M.diffDays(M.TODAY, e.vence) > 0;
    M.log(e, 'Presentaci\u00f3n simulada ante la DIAN: ' + nAc + ' acuse(s)' + (tarde ? ' \u00b7 EXTEMPOR\u00c1NEA' : ''));
    M.refreshFicha(); M.toast('Presentaci\u00f3n SIMULADA: ' + nAc + ' acuse(s) cargado(s)' + (tarde ? '. Fue extempor\u00e1nea: revise la pesta\u00f1a Sanciones' : ''));
    return true;
  };
  ACT.fPaquete = function () {
    var e = F.e, err = L.validarMatriz(e).filter(function (x) { return x.sev === 'A'; });
    if (err.length) { M.toast('El paquete 1125 no se genera: ' + err.length + ' error(es) A en la matriz'); F.tab = 'matriz'; renderHead(); renderBody(); return false; }
    M.toast('Paquete 1125 generado (simulado): Dmuisca_' + M.cliente(e.clienteId).nit + '_1125_' + e.ag + '.xml \u00b7 ' + (e.operaciones || []).length + ' registros');
    M.log(e, 'Paquete 1125 generado (simulado)'); M.persist();
    return true;
  };

  /* ---------------- Vinculados ---------------- */
  function tVinc(e) {
    var html = '<div class="form-head"><h5 style="margin:0;font-size:14px">Vinculados del encargo</h5><span class="sp"></span><button class="btn btn-sm btn-primary" data-act="addVinc">' + I('plus') + 'Vinculado</button></div>';
    html += '<table class="dt mtx"><thead><tr><th>Nombre</th><th>Pa\u00eds</th><th>Tipo de vinculaci\u00f3n</th><th>Tax ID</th><th>Ciudad</th><th>Alertas</th><th></th></tr></thead><tbody>';
    e.vinculados.forEach(function (v) {
      var jnc = L.isJnc(v.pais), paises = L.PAISES.indexOf(v.pais) < 0 ? L.PAISES.concat([v.pais]) : L.PAISES;
      html += '<tr data-vid="' + v.id + '"><td><input class="in" value="' + h(v.nombre) + '" data-on="change:vinc" data-f="nombre"></td><td><select class="in" data-on="change:vinc" data-f="pais">' + paises.map(function (p) { return '<option ' + (p === v.pais ? 'selected' : '') + '>' + h(p) + '</option>'; }).join('') + '</select></td>';
      html += '<td><select class="in" data-on="change:vinc" data-f="tipoVinc">' + Object.keys(L.VINC).map(function (k) { return '<option value="' + k + '" ' + (+k === +v.tipoVinc ? 'selected' : '') + '>' + k + ' \u00b7 ' + L.VINC[k] + '</option>'; }).join('') + '</select></td>';
      html += '<td class="' + (v.taxId ? '' : 'cell-bad') + '"><input class="in" value="' + h(v.taxId) + '" placeholder="Obligatorio" data-on="change:vinc" data-f="taxId"></td><td><input class="in" value="' + h(v.ciudad) + '" data-on="change:vinc" data-f="ciudad"></td>';
      html += '<td class="ro">' + (jnc ? '<span class="flag-jnc" title="Lista del DUR 1.2.2.5.1">JNC</span> ' : '') + (L.CDI.indexOf(v.pais) >= 0 ? '<span class="pill t-green" title="Pa\u00eds con convenio para evitar la doble imposici\u00f3n">CDI</span>' : '') + '</td><td><button class="rm" data-act="rmVinc" data-id="' + v.id + '">\u00d7</button></td></tr>';
    });
    html += '</tbody></table><div class="note" style="margin-top:10px">' + I('alert') + '<div>Al elegir un pa\u00eds de la lista de <b>jurisdicciones no cooperantes</b> (DUR 1.2.2.5.1) el vinculado se marca JNC: sus operaciones cuentan contra el tope de 10.000 UVT y obligan a declarar aunque no se superen los topes de tama\u00f1o (ET 260-7).</div></div>';
    return html;
  }
  ON.vinc = function (el) { var v = F.e.vinculados.filter(function (x) { return x.id === el.closest('tr').getAttribute('data-vid'); })[0]; var f = el.getAttribute('data-f'); v[f] = f === 'tipoVinc' ? +el.value : el.value; M.log(F.e, 'Vinculado ' + v.nombre + ': ' + f + ' = ' + el.value); M.refreshFicha(); if (f === 'pais' && L.isJnc(el.value)) { M.toast(el.value + ' es jurisdicci\u00f3n no cooperante: operaciones marcadas JNC'); } };
  ACT.addVinc = function () { F.e.vinculados.push({ id: M.uid('v'), nombre: 'Nuevo vinculado', pais: 'Estados Unidos', tipoVinc: 5, taxId: '', ciudad: '' }); M.refreshFicha(); };
  ACT.rmVinc = function (el) { var id = el.getAttribute('data-id'); if (F.e.operaciones.some(function (o) { return o.vinculadoId === id; })) { M.toast('No se puede quitar: tiene operaciones en la matriz'); return; } F.e.vinculados = F.e.vinculados.filter(function (v) { return v.id !== id; }); M.refreshFicha(); };

  /* ---------------- Matriz de operaciones ---------------- */
  function tMatriz(e) {
    var val = L.validarMatriz(e), byCell = {};
    val.forEach(function (x) { if (byCell[x.celda] !== 'A') { byCell[x.celda] = x.sev; } });
    var html = '<div class="form-head"><h5 style="margin:0;font-size:14px">Matriz de operaciones (fuente del formato 1125)</h5><span class="sp"></span><button class="btn btn-sm" data-act="importMatriz">' + I('upload') + 'Importar Excel (simulado)</button><button class="btn btn-sm btn-primary" data-act="addOp">' + I('plus') + 'Operaci\u00f3n</button></div>';
    html += '<table class="dt mtx"><thead><tr><th>Fila</th><th>Tipo (casilla 61)</th><th>Vinculado</th><th class="num">Monto</th><th class="num">Principal</th><th class="num">Tasa %</th><th>M\u00e9todo</th><th>PLI</th><th></th></tr></thead><tbody>';
    e.operaciones.forEach(function (o, i) {
      var r = i + 2;
      var cls = function (col) { var s = byCell[col + r]; return s === 'A' ? 'cell-bad' : s ? 'cell-warn' : ''; };
      var pres = L.esPrestamo(o.tipo);
      html += '<tr data-oid="' + o.id + '"><td class="ro muted">' + r + '</td><td class="' + cls('B') + '"><select class="in" data-on="change:op" data-f="tipo">' + Object.keys(L.TIPOS).map(function (k) { return '<option value="' + k + '" ' + (k === o.tipo ? 'selected' : '') + '>' + h(L.tipoTxt(k)) + ' (' + L.TIPOS[k][1] + ')</option>'; }).join('') + '</select></td>';
      html += '<td class="' + cls('C') + '"><select class="in" data-on="change:op" data-f="vinculadoId">' + e.vinculados.map(function (v) { return '<option value="' + v.id + '" ' + (v.id === o.vinculadoId ? 'selected' : '') + '>' + h(v.nombre) + (L.isJnc(v.pais) ? ' (JNC)' : '') + '</option>'; }).join('') + '</select></td>';
      html += '<td class="' + cls('D') + '"><input class="in" value="' + (o.monto || '') + '" data-on="change:op" data-f="monto" style="text-align:right"></td>';
      html += '<td class="' + cls('E') + '">' + (pres ? '<input class="in" value="' + (o.principal || '') + '" data-on="change:op" data-f="principal" style="text-align:right">' : '<span class="muted">\u2014</span>') + '</td>';
      html += '<td class="' + cls('F') + '">' + (pres ? '<input class="in" value="' + (o.tasa == null ? '' : o.tasa) + '" data-on="change:op" data-f="tasa" style="text-align:right">' : '<span class="muted">\u2014</span>') + '</td>';
      html += '<td><select class="in" data-on="change:op" data-f="metodo"><option value="">\u2014</option>' + Object.keys(L.METODOS).map(function (k) { return '<option value="' + k + '" ' + (k === o.metodo ? 'selected' : '') + ' title="' + L.METODOS[k] + '">' + k + '</option>'; }).join('') + '</select></td>';
      html += '<td class="' + cls('G') + '"><select class="in" data-on="change:op" data-f="pli"><option value="">\u2014</option>' + Object.keys(L.PLI).map(function (k) { return '<option value="' + k + '" ' + (k === o.pli ? 'selected' : '') + '>' + k + '</option>'; }).join('') + '</select></td>';
      html += '<td><button class="rm" data-act="rmOp" data-id="' + o.id + '">\u00d7</button></td></tr>';
    });
    html += '</tbody></table>';
    html += '<div class="sec" style="margin-top:12px" id="mtx-val"><div class="sec-h">' + I('check') + '<h5>Validaciones (V1 estructura \u00b7 V2 cuadre con EEFF \u00b7 R1125 reglas del formato \u00b7 RN-PT-51 escala)</h5><span class="sp"></span>' + (val.length ? '<span class="pill t-rose">' + val.length + ' observaci\u00f3n(es)</span>' : '<span class="pill t-green">Sin errores</span>') + '</div>';
    html += val.length ? val.map(function (x) { return '<div class="obl-row"><span class="pill ' + (x.sev === 'A' ? 't-rose' : 't-amber') + '">' + x.sev + '</span><span class="code">' + x.cod + '</span><span class="muted">' + x.celda + '</span><span>' + h(x.txt) + '</span></div>'; }).join('') : '<div class="muted" style="font-size:12.5px">La matriz pasa las validaciones. El paquete 1125 se puede generar.</div>';
    html += '</div>';
    return html;
  }
  ON.op = function (el) {
    var o = F.e.operaciones.filter(function (x) { return x.id === el.closest('tr').getAttribute('data-oid'); })[0], f = el.getAttribute('data-f'), v = el.value;
    if (f === 'monto' || f === 'principal') { v = Number(String(v).replace(/[^\d]/g, '')) || 0; }
    if (f === 'tasa') { v = v === '' ? null : Number(String(v).replace(',', '.')); }
    o[f] = v; M.log(F.e, 'Matriz: fila ' + (F.e.operaciones.indexOf(o) + 2) + ' ' + f + ' = ' + el.value); M.refreshFicha();
  };
  ACT.addOp = function () { F.e.operaciones.push({ id: M.uid('op'), tipo: '36', vinculadoId: F.e.vinculados[0] && F.e.vinculados[0].id, monto: 0, metodo: 'TU', pli: 'MCG' }); M.refreshFicha(); };
  ACT.rmOp = function (el) { F.e.operaciones = F.e.operaciones.filter(function (o) { return o.id !== el.getAttribute('data-id'); }); M.refreshFicha(); };
  ACT.importMatriz = function () {
    var e = F.e, v = e.vinculados[0];
    e.operaciones.push({ id: M.uid('op'), tipo: '42', vinculadoId: v.id, monto: 40000000, principal: 900000000, tasa: 720, metodo: 'PC' });
    M.log(e, 'Matriz importada desde Excel (simulado): 1 fila nueva; residuos de Excel limpiados (RN-PT-44)');
    M.refreshFicha(); M.toast('Excel importado (simulado): 1 fila nueva. Revise la tasa: posible error de escala');
  };

  /* ---------------- Analisis economico ---------------- */
  function tAnalisis(e) {
    if (!e.alcance.IL) { return '<div class="note">' + I('alert') + '<div>El encargo no est\u00e1 obligado a informe local: no se requiere an\u00e1lisis econ\u00f3mico.</div></div>'; }
    var acc = (e.comparables || []).filter(function (c) { return c.estado === 'Aceptado'; }), r = L.rango(acc.map(function (c) { return c.valor; }));
    var html = '<div class="sec-grid"><div class="sec full"><div class="sec-h">' + I('scale') + '<h5>M\u00e9todo y justificaci\u00f3n (RN-PT-61)</h5></div><div class="fx">';
    html += '<div class="fld"><label>M\u00e9todo</label><select class="in"><option>TU \u00b7 M\u00e1rgenes transaccionales</option><option>CA \u00b7 Costo adicionado</option><option>PR \u00b7 Precio de reventa</option><option>PC \u00b7 Precio comparable</option></select></div><div class="fld"><label>Indicador (PLI)</label><select class="in"><option>MCG \u00b7 Margen sobre costos y gastos</option><option>MO \u00b7 Margen operacional</option></select></div><div class="fld"><label>Parte analizada</label><select class="in"><option>Compa\u00f1\u00eda colombiana</option></select></div>';
    html += '<div class="fld w6"><label>Justificaci\u00f3n con los 4 criterios (hechos y circunstancias, informaci\u00f3n disponible, comparabilidad, confiabilidad de ajustes) <span class="req">*</span></label><textarea class="in" id="just" data-on="change:just" placeholder="Obligatoria para pasar la compuerta C-EXT">' + h(e.justMetodo || '') + '</textarea></div></div></div>';
    html += '<div class="sec full"><div class="sec-h">' + I('table') + '<h5>Comparables (' + acc.length + ' aceptados)</h5><span class="sp"></span><button class="btn btn-sm" data-act="addComp">' + I('plus') + 'Comparable</button></div><table class="dt"><thead><tr><th>Comparable</th><th class="num">MCG %</th><th>Fuente</th><th>Fecha de consulta</th><th>Estado</th><th>Motivo de rechazo</th></tr></thead><tbody>';
    (e.comparables || []).forEach(function (c) { html += '<tr><td class="ro">' + h(c.nombre) + '</td><td class="ro num">' + M.num(c.valor, 2) + '</td><td class="ro ' + (c.fuente ? '' : 'cell-bad') + '">' + h(c.fuente || 'Falta (RN-PT-65)') + '</td><td class="ro">' + h(c.consulta || '') + '</td><td class="ro"><button class="btn btn-sm ' + (c.estado === 'Aceptado' ? '' : 'btn-danger') + '" data-act="toggleComp" data-id="' + c.id + '">' + c.estado + '</button></td><td class="ro muted">' + h(c.motivo) + '</td></tr>'; });
    html += '</tbody></table></div>';
    if (r) {
      var lo = Math.min(r.min, e.pliParte == null ? r.min : e.pliParte) - 1, hi = Math.max(r.max, e.pliParte == null ? r.max : e.pliParte) + 1;
      var x = function (v) { return ((v - lo) / (hi - lo) * 100).toFixed(2) + '%'; };
      html += '<div class="sec full" id="rango"><div class="sec-h">' + I('chart') + '<h5>Rango intercuartil (DUR 1.2.2.2.4.5, c\u00e1lculo literal)</h5></div>';
      html += '<div class="rng"><div class="axis"></div><div class="iqr" style="left:' + x(r.q1) + ';width:calc(' + x(r.q3) + ' - ' + x(r.q1) + ')"></div>' + r.ordenados.map(function (v) { return '<div class="dot" style="left:' + x(v) + '" title="' + M.num(v, 2) + '"></div>'; }).join('') + '<div class="med" style="left:' + x(r.med) + '"></div>' + (e.pliParte != null ? '<div class="me" style="left:' + x(e.pliParte) + '" title="Parte analizada"></div><div class="lt" style="left:' + x(e.pliParte) + ';color:var(--t-rose)">Parte analizada ' + M.num(e.pliParte, 2) + '%</div>' : '') + '<div class="lb" style="left:' + x(r.q1) + '">Q1 ' + M.num(r.q1, 2) + '</div><div class="lb" style="left:' + x(r.med) + '">Med ' + M.num(r.med, 2) + '</div><div class="lb" style="left:' + x(r.q3) + '">Q3 ' + M.num(r.q3, 2) + '</div></div>';
      html += '<div style="display:grid;grid-template-columns:1fr 1fr;gap:12px;margin-top:10px"><div class="calc">' + r.pasos.map(function (p, i) { return '<div class="calc-row"><span>' + (i + 1) + '. ' + h(p) + '</span><span></span></div>'; }).join('') + '</div>';
      html += '<div><table class="dt"><thead><tr><th>Fila fija del entregable</th><th class="num">Valor</th></tr></thead><tbody>' + [['M\u00ednimo', r.min], ['Q1', r.q1], ['Mediana', r.med], ['Q3', r.q3], ['M\u00e1ximo', r.max]].map(function (y) { return '<tr><td class="ro">' + y[0] + '</td><td class="ro num">' + M.num(y[1], 2) + '</td></tr>'; }).join('') + '</tbody></table>';
      html += '<div class="fx" style="margin-top:10px"><div class="fld w3"><label>Indicador de la parte analizada (%)</label><input class="in" id="pli-parte" value="' + (e.pliParte == null ? '' : String(e.pliParte).replace('.', ',')) + '" data-on="change:pliParte"></div></div>';
      var aj = e.pliParte != null && e.ventasParte ? L.ajuste(r, e.pliParte, e.ventasParte, e.costosParte) : null;
      if (aj) { html += '<div class="calc" style="margin-top:10px" id="ajuste"><div class="calc-row ' + (aj.dentro ? 'good' : 'bad') + '"><span>' + h(aj.txt) + '</span><span></span></div>' + (aj.dentro ? '' : '<div class="calc-row"><span>Ventas ' + M.money(e.ventasParte) + ' / (1 + ' + M.num(r.med, 2) + ' %) = costos de plena competencia ' + M.money(Math.round(aj.costosPc)) + '</span><span></span></div><div class="calc-row tot"><span>Ajuste = costos reales ' + M.money(e.costosParte) + ' menos costos de plena competencia</span><span>' + M.money(aj.ajuste) + '</span></div>') + '</div>'; }
      html += '</div></div></div>';
    }
    html += '</div>';
    return html;
  }
  ON.just = function (el) { F.e.justMetodo = el.value.trim(); M.log(F.e, 'Justificaci\u00f3n del m\u00e9todo actualizada'); M.refreshFicha(); };
  ON.pliParte = function (el) { F.e.pliParte = Number(el.value.replace(',', '.')); M.refreshFicha(); };
  ACT.toggleComp = function (el) {
    var c = F.e.comparables.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0];
    if (c.estado === 'Aceptado') { M.promptModal('Rechazar comparable', 'Motivo del rechazo (queda en la bit\u00e1cora)', 'Funciones no comparables', function (m) { c.estado = 'Rechazado'; c.motivo = m; M.log(F.e, 'Comparable ' + c.nombre + ' rechazado: ' + m); M.refreshFicha(); }); }
    else { c.estado = 'Aceptado'; c.motivo = ''; M.log(F.e, 'Comparable ' + c.nombre + ' aceptado'); M.refreshFicha(); }
  };
  ACT.addComp = function () { F.e.comparables.push({ id: M.uid('cp'), nombre: 'Comparable nuevo S.A.', valor: 6.5, fuente: '', consulta: '', anios: '2025', estado: 'Aceptado', motivo: '' }); M.refreshFicha(); M.toast('Comparable agregado sin fuente: C-EXT queda bloqueada (RN-PT-65)'); };

  /* ---------------- Flujos y tareas ---------------- */
  function tFlujos(e) {
    var html = '';
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      if (!e.alcance[k]) { return; }
      var p = M.PROGS.filter(function (x) { return x.encId === e.id && x.obl === k; })[0], fl = M.FLUJOS[M.FLUJO_POR_OBL[k]], t = p && p.tareaId && M.tarea(p.tareaId);
      html += '<div class="sec" style="margin-bottom:12px"><div class="sec-h">' + I('flow') + '<h5>' + M.OBL_CORTO[k] + ' \u00b7 ' + h(fl.nombre) + ' <span class="code">' + M.FLUJO_POR_OBL[k] + '</span></h5><span class="sp"></span>';
      html += p ? (t ? '<span class="pill t-blue">Tarea ' + t.codigo + '</span>' : '<span class="pill t-violet">Dispara ' + M.fd(M.addDays(M.parseIso(p.vence), -p.diasAntes)) + '</span>' + (M.ME.cara === 'firma' ? ' <button class="btn btn-sm" data-act="dispararProg" data-id="' + p.id + '">' + I('zap') + 'Disparar ahora</button>' : '')) : '<span class="pill t-slate">Sin programar</span>';
      html += '</div><div class="step-chain">' + fl.pasos.map(function (ps, i) { var cls = t ? (t.hecho || i < t.paso ? 'done' : i === t.paso ? 'cur' : '') : ''; return (i ? '<i>\u203a</i>' : '') + '<span class="' + cls + '" title="Rol: ' + ps.rol + (ps.forms ? ' \u00b7 formularios ' + ps.forms.join(', ') : '') + '">' + (ps.gate ? '\u25c6 ' : '') + h(ps.n) + '</span>'; }).join('') + '</div></div>';
    });
    return html || '<div class="muted">Sin obligaciones.</div>';
  }

  /* ---------------- Sanciones (calculadora de exposicion) ---------------- */
  function tSanc(e) {
    var s = F.sanc, base = s.conducta === 'B3' ? Math.round(M.opsTotal(e) * 0.2) : M.opsTotal(e);
    var r = L.sancion({ conducta: s.conducta, base: base, vence: e.vence, presenta: M.addDays(e.vence, s.dias), jnc: (e.vinculados || []).some(function (v) { return L.isJnc(v.pais); }), opsTotal: M.opsTotal(e), ag: e.ag, reduccion: s.reduccion });
    var html = '<div class="note blue" style="margin-bottom:12px">' + I('alert') + '<div>Calculadora de <b>exposici\u00f3n</b> (no es una liquidaci\u00f3n oficial). Tarifas y topes de ET 260-11 como par\u00e1metros; marca [Verificar] donde la norma cambia.</div></div>';
    html += '<div class="fx"><div class="fld w3"><label>Conducta</label><select class="in" id="sanc-conducta" data-on="change:sanc" data-f="conducta">' + Object.keys(L.CONDUCTAS).map(function (k) { return '<option value="' + k + '" ' + (k === s.conducta ? 'selected' : '') + '>' + k + ' \u00b7 ' + L.CONDUCTAS[k].txt + '</option>'; }).join('') + '</select></div>';
    if (s.conducta === 'B1' || s.conducta === 'A1') { html += '<div class="fld"><label>D\u00edas calendario de retraso</label><input class="in" id="sanc-dias" type="number" value="' + s.dias + '" data-on="change:sanc" data-f="dias"></div>'; }
    html += '<div class="fld"><label>Reducci\u00f3n 50 %</label><label class="switch"><input type="checkbox" id="sanc-red" ' + (s.reduccion ? 'checked' : '') + ' data-on="change:sanc" data-f="reduccion"><span></span></label></div></div>';
    html += '<div class="calc" style="margin-top:12px" id="sanc-res"><div class="calc-row"><span>Base: ' + (s.conducta === 'B3' ? 'operaciones omitidas (ejemplo 20 %)' : 'valor total de operaciones con vinculados') + '</span><span>' + M.money(base) + '</span></div>' + r.pasos.map(function (p) { return '<div class="calc-row"><span>' + h(p) + '</span><span></span></div>'; }).join('') + '<div class="calc-row tot"><span>Exposici\u00f3n estimada (' + h(r.tope) + ')</span><span id="sanc-valor">' + M.money(r.valor) + '</span></div></div>';
    html += '<div class="src-box">Fuente: <b>' + h(r.fuente) + '</b> \u00b7 sanci\u00f3n m\u00ednima ET 639 \u00b7 reducciones ET 640 / 260-11 A6-B6</div>';
    F.lastSancion = r;
    return html;
  }
  ON.sanc = function (el) { var f = el.getAttribute('data-f'); F.sanc[f] = f === 'reduccion' ? el.checked : f === 'dias' ? Number(el.value) : el.value; renderBody(); };

  /* ---------------- Bitacora ---------------- */
  function tBit(e) {
    return '<div class="tl">' + (e.bitacora || []).map(function (b) { var u = M.user(b.u) || M.ME; return '<div class="tl-it"><span class="tl-dot" style="background:' + u.color + '"></span><div class="tl-h"><b>' + h(b.t) + '</b></div><div class="tl-f"><span>' + M.fd(M.parseIso(b.f)) + '</span><span><b>' + h(u.nombre) + '</b> \u00b7 ' + u.rol + '</span></div></div>'; }).join('') + '</div>';
  }

  /* ---------------- Ficha del cliente ---------------- */
  ACT.openCliente = function (el) {
    var c = M.cliente(el.getAttribute('data-id')), encs = M.ENCARGOS.filter(function (e) { return e.clienteId === c.id; });
    var body = '<div class="kv"><div><div class="k">NIT</div><div class="v">' + L.nitFmt(c.nit) + '</div></div><div><div class="k">Actividad</div><div class="v">' + h(c.actividad) + '</div></div><div><div class="k">Ciudad</div><div class="v">' + h(c.ciudad) + '</div></div><div><div class="k">Contacto</div><div class="v">' + h(c.contacto) + '</div></div></div>';
    body += '<h5 style="margin:16px 0 8px">Encargos por a\u00f1o gravable</h5><div class="flist">' + (encs.length ? encs.map(function (e) { return '<div class="fitem" data-act="openEnc" data-id="' + e.id + '"><span class="code">' + e.codigo + '</span><div><div class="t">AG ' + e.ag + '</div><div class="s">Vence ' + M.fd(e.vence) + '</div></div><span class="sp"></span>' + M.oblHtml(e) + M.etapaPill(e.etapa) + '</div>'; }).join('') : '<div class="muted">Sin encargos.</div>') + '</div>';
    M.modal('<div class="modal-head"><h3>' + h(c.nombre) + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn btn-primary" data-act="newEncargo" data-cli="' + c.id + '">' + I('plus') + 'Nuevo encargo para este cliente</button></div>', 'md');
  };
})();
