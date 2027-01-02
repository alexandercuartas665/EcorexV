/* =====================================================================
   MAQUETA Precios de Transferencia - REGLAS DE LA NOTA 13 (ola B).
   Las 31 reglas que faltaban, como extensiones de los modulos existentes:
   envuelve funciones (L.sujecion, L.validarMatriz, M.gates, renderPlan,
   renderParams, avanzarDias, fPaquete, formSubmit, formAceptar, ndGen,
   docGenAll, docVerif, fc3Save, aprobarParams) e inyecta bloques en la
   ficha despues de cada render. Ver docs/precios-transferencias/REGLAS-NOTA13.md.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON, F = M.F;
  function $(s) { return M.$(s); }
  function esc(s) { return h(String(s == null ? '' : s)); }
  function pill(cls, t, id) { return '<span class="pill ' + cls + '"' + (id ? ' id="' + id + '"' : '') + '>' + t + '</span>'; }
  function firma() { return M.ME.cara === 'firma'; }
  function hoy() { return M.iso(M.TODAY); }
  function fdIso(s) { return s ? M.fd(M.parseIso(s)) : ''; }
  function secHtml(id, icon, titulo, inner, right, full) { return '<div class="sec' + (full ? ' full' : '') + '" id="' + id + '" style="margin-top:12px"><div class="sec-h">' + I(icon) + '<h5>' + titulo + '</h5><span class="sp"></span>' + (right || '') + '</div>' + inner + '</div>'; }
  function vincDe(e, id) { return (e.vinculados || []).filter(function (v) { return v.id === id; })[0]; }
  function nombreVinc(e, o) { var v = vincDe(e, o.vinculadoId); return v ? v.nombre : '?'; }
  function esEgreso(o) { return L.TIPOS[o.tipo] && L.TIPOS[o.tipo][1] === 'E'; }
  function rolOk(roles, msg) { if (roles.indexOf(M.ME.rol) < 0) { M.toast(msg || ('Esta acci\u00f3n es de ' + roles.join(' / ') + '. Usuario actual: ' + M.ME.rolTxt)); return false; } return true; }
  function h5Con(txt) { return M.$$('#f-body h5').filter(function (x) { return x.textContent.indexOf(txt) === 0; })[0]; }
  /* Registro en el expediente (misma forma que doc.js: RI-nn, version, huella) */
  function expAdd(e, nombre, tam, alertas, mal) {
    if (e.congelado) { M.toast('Expediente congelado por el requerimiento de la DIAN'); return null; }
    var x = e.expediente = e.expediente || [], prev = x.filter(function (r) { return r.nombre === nombre; });
    var ri = prev.length ? prev[0].ri : 'RI-' + ('0' + (x.reduce(function (a, r) { return Math.max(a, +r.ri.slice(3)); }, 0) + 1)).slice(-2);
    var r = { ri: ri, nombre: nombre, tam: tam, v: prev.length + 1, por: M.ME.id, f: hoy(), sha: M.sha(e.id + nombre + (prev.length + 1) + hoy()), mal: mal || 'OK', alertas: alertas || [] };
    x.push(r); return r;
  }

  /* =================== RN-PT-02 y RN-PT-24: parametros del ano =================== */
  var BLOQUES = [['uvt', 'UVT'], ['topes', 'Topes'], ['plazos', 'Plazos'], ['jnc', 'Lista JNC'], ['formato', 'Formato 1125'], ['festivos', 'Festivos'], ['tarifas', 'Tarifas de sanci\u00f3n']];
  var FECHAS_DEF = { 2024: '2025-01-20', 2025: '2026-01-15', 2026: '2026-07-01' };
  function completarParams(ps) {
    Object.keys(ps).forEach(function (ag) {
      var p = ps[ag]; p.fechas = p.fechas || {};
      BLOQUES.forEach(function (b) { if (p.fechas[b[0]] === undefined) { p.fechas[b[0]] = FECHAS_DEF[ag] || '2026-07-01'; } });
      if (!p.recordatorios) { p.recordatorios = [7, 3, 1]; }
    });
    return ps;
  }
  var pdOrig = M.PARAMS_DEF; M.PARAMS_DEF = function () { return completarParams(pdOrig()); };
  completarParams(M.PARAMS);
  function fechasFaltan(p) { return BLOQUES.filter(function (b) { return !(p.fechas || {})[b[0]]; }).map(function (b) { return b[1]; }); }
  M.parFechasFaltan = fechasFaltan;
  function bid(k) { return k === 'formato' ? 'formato1125' : k; }
  function bnom(k) { return BLOQUES.filter(function (b) { return b[0] === k; })[0][1]; }
  /* Bloque de la pantalla de Parametros (lo pinta prog.js): fuente y fecha de consulta editables por bloque, y recordatorios */
  M.parFuentesHtml = function (ag, p, ed) {
    var falt = fechasFaltan(p);
    var x = '<div class="par-e1" id="rg-02-' + ag + '" style="margin-top:12px"><div class="sec-h" style="margin-top:6px"><h5 style="font-size:13px">Fuente y fecha de consulta por bloque (RN-PT-02)</h5><span class="sp"></span>' + (falt.length ? pill('t-rose', 'Sin fecha: ' + falt.join(', ') + ' \u00b7 bloquea la aprobaci\u00f3n', 'rg-02-est-' + ag) : pill('t-green', 'Fuentes con fecha de consulta', 'rg-02-est-' + ag)) + '</div>';
    x += '<table class="dt rg-tbl"><thead><tr><th>Bloque</th><th>Fuente normativa</th><th>Consultada el</th></tr></thead><tbody>' + BLOQUES.map(function (b) {
      var f = p.fechas[b[0]], k = bid(b[0]);
      return '<tr><td class="ro"><b>' + b[1] + '</b></td><td' + (ed ? '' : ' class="ro"') + '>' + (ed ? '<input class="in" id="rg-ft-' + ag + '-' + k + '" data-on="change:rgFuente" data-ag="' + ag + '" data-k="' + b[0] + '" value="' + esc(p.fuentes[b[0]] || '') + '">' : esc(p.fuentes[b[0]] || '')) + '</td><td class="' + (f ? '' : 'cell-bad') + '">' + (ed ? '<input class="in" type="date" id="rg-fc-' + ag + '-' + k + '" data-on="change:rgFecha" data-ag="' + ag + '" data-k="' + b[0] + '" value="' + esc(f) + '">' : '<b>' + (f ? fdIso(f) : '\u2014') + '</b>') + '</td></tr>';
    }).join('') + '</tbody></table>';
    x += '<div class="sec-h" style="margin-top:10px"><h5 style="font-size:13px">Recordatorios antes del vencimiento, en d\u00edas (RN-PT-24)</h5></div><div style="display:flex;gap:8px;align-items:center">' + (ed ? '<input class="in" id="rg-24-' + ag + '" data-on="change:rgRec" data-ag="' + ag + '" value="' + p.recordatorios.join(', ') + '" style="width:140px">' : '<b id="rg-24-' + ag + '">' + p.recordatorios.join(', ') + '</b>') + '<span class="muted" style="font-size:11.5px">D\u00edas antes de cada vencimiento en que se avisa al equipo y al cliente (RF-NOT).</span></div></div>';
    return x;
  };
  function sinCambios() { M.renderParams(); M.toast('Sin cambios'); return false; }
  ON.rgFuente = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], k = el.getAttribute('data-k'), v = String(el.value).trim();
    if (!M.parSoloMet(p)) { M.renderParams(); return false; }
    if (!v) { M.renderParams(); M.toast(k === 'tarifas' ? 'Escriba la norma que trae la tarifa nueva' : 'Escriba la fuente normativa del bloque'); return false; }
    if (v === p.fuentes[k]) { if (k === 'tarifas' && p.tarPend) { M.renderParams(); M.toast('Esa es la fuente anterior: escriba la norma que trae la tarifa nueva'); return false; } return sinCambios(); }
    p.fuentes[k] = v; if (k === 'tarifas') { p.tarPend = false; }
    M.parCambio(p, 'Fuente de ' + bnom(k) + ': ' + v); return true;
  };
  ON.rgFecha = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], k = el.getAttribute('data-k'), v = el.value;
    if (!M.parSoloMet(p)) { M.renderParams(); return false; }
    if (v && v > hoy()) { M.renderParams(); M.toast('La fecha de consulta no puede ser futura.'); return false; }
    if (v === (p.fechas[k] || '')) { return sinCambios(); }
    p.fechas[k] = v;
    if (v) { M.parCambio(p, 'Fecha de consulta de ' + bnom(k) + ': ' + fdIso(v)); }
    else { M.parCambio(p, 'Fecha de consulta de ' + bnom(k) + ' borrada', 'El bloque ' + bnom(k) + ' qued\u00f3 sin fecha de consulta: la aprobaci\u00f3n del a\u00f1o se bloquea (RN-PT-02)'); }
    return true;
  };
  ON.rgRec = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], partes = String(el.value).split(',').map(function (x) { return x.trim(); }).filter(Boolean), v = [];
    if (!M.parSoloMet(p)) { M.renderParams(); return false; }
    partes.forEach(function (x) { var n = Number(x); if (v.indexOf(n) < 0) { v.push(n); } });
    if (!partes.length || partes.some(function (x) { return !/^\d+$/.test(x) || +x < 1 || +x > 365; })) { M.renderParams(); M.toast('Escriba los d\u00edas separados por coma, por ejemplo 7, 3, 1 (entre 1 y 365).'); return false; }
    v.sort(function (a, b) { return b - a; });
    if (v.join() === p.recordatorios.join()) { return sinCambios(); }
    p.recordatorios = v; M.parCambio(p, 'Recordatorios: ' + v.join(', ') + ' d\u00edas antes del vencimiento (RN-PT-24)'); return true;
  };

  /* =================== RN-PT-16: la sujecion guarda regla y cifra =================== */
  var sujOrig = L.sujecion;
  L.sujecion = function (enc) {
    var s = sujOrig(enc), p = L.param(enc.ag), ob = s.obligaciones;
    if (!p || !ob || !ob.DI) { return s; }
    var patU = L.uvt(enc.patrimonio || 0, enc.ag), ingU = L.uvt(enc.ingresos || 0, enc.ag);
    ob.DI.regla = 'RN-PT-10'; ob.DI.cifra = 'patrimonio ' + M.num(patU) + ' UVT frente a ' + M.num(p.topePatrimonio) + '; ingresos ' + M.num(ingU) + ' UVT frente a ' + M.num(p.topeIngresos);
    var doc = s.tipos.filter(function (t) { return t.documenta; });
    ob.IL.regla = 'RN-PT-11 y RN-PT-12'; ob.IL.cifra = doc.length ? doc.map(function (t) { return 'tipo ' + t.tipo + ': ' + M.num(t.uvt) + ' UVT' + (t.jncUvt > p.topeJnc ? ' (JNC ' + M.num(t.jncUvt) + ')' : ''); }).join('; ') + ' frente a ' + M.num(p.topeTipo) + ' / JNC ' + M.num(p.topeJnc) : 'ning\u00fan tipo supera ' + M.num(p.topeTipo) + ' UVT ni ' + M.num(p.topeJnc) + ' UVT JNC';
    ob.IM.regla = 'RN-PT-14'; ob.IM.cifra = 'IL ' + (ob.IL.aplica ? 's\u00ed' : 'no') + ' \u00b7 grupo multinacional ' + (enc.grupoMultinacional ? 's\u00ed' : 'no');
    ob.CBC.regla = 'RN-PT-15'; ob.CBC.cifra = enc.grupoMultinacional ? 'ingresos consolidados ' + M.num(s.cbcUvt ? s.cbcUvt.consU : L.uvt(enc.ingresosConsolidados || 0, enc.ag)) + ' UVT frente a ' + M.num(p.topeCbc) + (s.cbcUvt && s.cbcUvt.ag !== enc.ag ? ' (con la UVT de ' + s.cbcUvt.ag + ', ' + M.num(s.cbcUvt.uvt) + ')' : '') + '; matriz colombiana ' + (enc.matrizColombiana ? 's\u00ed' : 'no') : 'sin grupo multinacional';
    return s;
  };

  /* =================== RN-PT-17: alcance contratado frente a la sujecion =================== */
  var OBLS = ['DI', 'IL', 'IM', 'CBC'];
  function divergencias(e) {
    var out = []; if (!e.suj || !e.suj.obligaciones || !e.suj.obligaciones.DI) { return out; }
    OBLS.forEach(function (k) {
      var leg = e.suj.obligaciones[k].aplica, on = !!e.alcance[k];
      if (on && !leg) { out.push(M.OBL_CORTO[k] + ' contratado sin que la sujeci\u00f3n lo exija: ' + e.suj.obligaciones[k].motivo); }
      if (leg && !on) { out.push(M.OBL_CORTO[k] + ' exigido por la sujeci\u00f3n y fuera del alcance contratado: ' + e.suj.obligaciones[k].motivo); }
    });
    return out;
  }
  ON.rgAlc = function (el) {
    var e = F.e, k = el.getAttribute('data-k');
    if (!rolOk(['T-GER', 'T-SOC'], 'Solo el gerente o el socio cambian el alcance contratado. Usuario actual: ' + M.ME.rolTxt)) { M.refreshFicha(); return false; }
    e.manual = e.manual || {}; e.manual[k] = !!el.checked;
    e.alcance[k] = !!el.checked;
    M.recalc(e);
    var leg = e.suj.obligaciones[k].aplica;
    M.log(e, 'Alcance contratado: ' + M.OBL_CORTO[k] + (el.checked ? ' agregado' : ' retirado') + ' por ' + M.ME.nombre + (el.checked && !leg ? '. La sujeci\u00f3n calculada no lo exige: alerta al gerente (RN-PT-17)' : ''));
    M.refreshFicha(); M.toast(el.checked && !leg ? 'RN-PT-17: ' + M.OBL_CORTO[k] + ' contratado sin obligaci\u00f3n legal; queda la alerta' : 'Alcance contratado actualizado'); return true;
  };

  /* =================== RN-PT-24: recordatorios 7, 3 y 1 dia antes (worker) =================== */
  var avOrig = M.avanzarDias;
  M.avanzarDias = function (n) {
    var antes = M.TODAY, disp = avOrig(n), env = 0, lista = [];
    M.ENCARGOS.forEach(function (e) {
      if (e.presentado || e.borrador || e.lateral || !e.vence || !e.alcance || !(e.alcance.DI || e.alcance.IL) || (M.encEnCurso && !M.encEnCurso(e))) { return; }
      var p = L.param(e.ag); if (!p) { return; }
      var rs = (p.recordatorios || [7, 3, 1]).slice().sort(function (a, b) { return b - a; }), nAcc = M.USERS.filter(function (u) { return u.clienteId === e.clienteId && u.cara === 'cliente'; }).length;
      function manda(d, f) { e.recordatorios = e.recordatorios || {}; if (e.recordatorios[d]) { return; } env++; lista.push(e.codigo + ': recordatorio de ' + d + ' d\u00eda(s)'); M.enFecha(f, function () { e.recordatorios[d] = M.iso(f); M.log(e, 'Recordatorio de ' + d + ' d\u00eda(s): ' + e.codigo + ' vence el ' + M.fd(e.vence) + ' (RN-PT-24). Aviso al equipo del encargo' + (nAcc ? ' y a ' + nAcc + ' persona(s) del cliente' : '')); }); }
      /* Los dias del salto del reloj: cada uno corrio su proceso diario */
      rs.forEach(function (d) { var f = M.addDays(e.vence, -d); if (f > antes && f <= M.TODAY) { manda(d, f); } });
      /* Hoy: solo el mas cercano de los que ya llegaron, si no habia salido */
      var llegaron = rs.filter(function (d) { return M.addDays(e.vence, -d) <= M.TODAY; });
      if (llegaron.length && e.vence >= M.TODAY) { manda(llegaron[llegaron.length - 1], M.TODAY); }
    });
    M.F.rgRec = env; M.F.rgRecL = lista; if (env) { M.persist(); if (!M.F.procSilencio) { M.toast(env + ' recordatorio(s) de vencimiento enviados (RN-PT-24)'); } }
    return disp;
  };

  /* =================== RN-PT-22, 23 y 24 en el calendario =================== */
  var planOrig = M.renderPlan;
  M.renderPlan = function () {
    planOrig();
    var hb = $('#tab-plan .cal-h b'); if (!hb) { return; }
    var parts = hb.textContent.trim().split(' '), mi = M.MESES_L.indexOf(parts[0]), y = +parts[1]; if (mi < 0 || !y) { return; }
    var first = new Date(y, mi, 1), start = M.addDays(first, -((first.getDay() + 6) % 7)), cells = M.$$('#tab-plan .cal-d');
    function put(d, html) { var i = M.diffDays(d, start); if (i < 0 || i >= cells.length) { return; } cells[i].insertAdjacentHTML('beforeend', html); }
    M.encVisibles().forEach(function (e) {
      if (e.borrador || e.presentado || !e.vence || !e.alcance || !(e.alcance.DI || e.alcance.IL)) { return; }
      var c = M.cliente(e.clienteId), ife = M.novIfeFecha ? M.novIfeFecha(e) : null, p = L.param(e.ag);
      if (ife) { put(ife, '<span class="cal-ev rg-ev" id="rg-ife-' + e.id + '" data-f="' + M.iso(ife) + '" style="color:var(--t-green);background:var(--surface-2)" data-act="openEnc" data-id="' + e.id + '" title="RUT e IFE verificados a m\u00e1s tardar ' + M.opcion(e.ag, 'DiasRutIfe') + ' d\u00edas h\u00e1biles antes del vencimiento (RN-PT-23)">RUT e IFE \u00b7 ' + esc(c.nombre) + '</span>'); }
      ((p && p.recordatorios) || [7, 3, 1]).forEach(function (d) { var f = M.addDays(e.vence, -d); put(f, '<span class="cal-ev rg-ev" id="rg-rec-' + e.id + '-' + d + '" data-f="' + M.iso(f) + '" style="color:var(--ink-3);background:var(--surface-2)" data-act="openEnc" data-id="' + e.id + '" title="Recordatorio ' + d + ' d\u00eda(s) antes del vencimiento (RN-PT-24)">Recordatorio ' + d + ' d\u00eda(s) \u00b7 ' + esc(c.nombre) + '</span>'); });
    });
    var pp = L.param(2025);
    var cal = $('#tab-plan .cal'); if (cal) { cal.insertAdjacentHTML('beforeend', '<div class="src-box" id="rg-22" style="margin-top:8px">D\u00eda h\u00e1bil = lunes a viernes sin los festivos del cat\u00e1logo del a\u00f1o (Ley 51 de 1983; RN-PT-22)' + (pp ? ': ' + pp.festivos.length + ' festivos de ' + pp.festAnio + ' cargados como par\u00e1metro del AG 2025' : '') + '. El hito RUT/IFE va ' + M.opcion(2025, 'DiasRutIfe') + ' d\u00edas h\u00e1biles antes del vencimiento (RN-PT-23; Res. 227 art. 1.6.4.10) y los avisos ' + (pp ? pp.recordatorios.join(', ') : '7, 3, 1') + ' d\u00edas antes (RN-PT-24).</div>'); }
  };

  /* =================== RN-PT-32: direcciones por fuente =================== */
  function dirsDe(e, v) { return (v.direcciones && v.direcciones.length) ? v.direcciones : [{ dir: (v.ciudad ? v.ciudad + ', ' : '') + v.pais, fuente: 'Ficha del vinculado' }]; }
  function nDistintas(ds) { var u = []; ds.forEach(function (d) { var k = String(d.dir).trim().toLowerCase(); if (u.indexOf(k) < 0) { u.push(k); } }); return u.length; }
  function html32(e) {
    var x = (e.vinculados || []).map(function (v) {
      var ds = dirsDe(e, v), n = nDistintas(ds);
      return '<div class="obl-row" data-vid="' + v.id + '"><span style="min-width:180px"><b>' + esc(v.nombre) + '</b></span><span style="flex:1">' + ds.map(function (d) { return '<div style="font-size:12px">' + esc(d.dir) + ' ' + pill('t-slate', esc(d.fuente)) + '</div>'; }).join('') + (n > 1 ? '<div style="margin-top:4px">' + pill('t-rose', n + ' direcciones distintas: revisar con el cliente (RN-PT-32)', 'rg-32-' + v.id) + '</div>' : '') + '</span><button class="btn btn-sm" data-act="rgDir" data-vid="' + v.id + '" id="rg-32-add-' + v.id + '">' + I('plus') + 'Direcci\u00f3n de otra fuente</button></div>';
    }).join('');
    return secHtml('rg-32', 'mappin', 'Direcciones por fuente (RN-PT-32)', x + '<div class="src-box">Cada direcci\u00f3n guarda la fuente de donde sali\u00f3 (ficha, contrato, MAT). Dos direcciones distintas para el mismo vinculado producen la alerta con ambas fuentes (RF-CLI-04).</div>');
  }
  ACT.rgDir = function (el) {
    var e = F.e, v = vincDe(e, el.getAttribute('data-vid')); if (!v) { return false; }
    M.promptModal('Direcci\u00f3n de ' + v.nombre + ' seg\u00fan otra fuente', 'Direcci\u00f3n (la fuente queda como "Contrato intercompa\u00f1\u00eda")', '', function (dir) {
      v.direcciones = dirsDe(e, v).slice(); v.direcciones.push({ dir: dir, fuente: 'Contrato intercompa\u00f1\u00eda' });
      var n = nDistintas(v.direcciones);
      M.log(e, 'Vinculado ' + v.nombre + ': direcci\u00f3n seg\u00fan el contrato "' + dir + '"' + (n > 1 ? '. ' + n + ' direcciones distintas con su fuente: alerta (RN-PT-32)' : ' (coincide con la ficha)'));
      M.refreshFicha(); M.toast(n > 1 ? 'RN-PT-32: ' + v.nombre + ' tiene ' + n + ' direcciones distintas; se muestran con su fuente' : 'Direcci\u00f3n registrada: coincide con la ficha');
    });
    return true;
  };

  /* =================== RN-PT-33: matriz ultima y directa con soporte =================== */
  function grupoFalta(e) { var g = e.grupoDoc || {}; return !e.grupoMultinacional ? [] : [!g.ultima && 'matriz \u00faltima', !g.directa && 'matriz directa', !g.soporte && 'documento soporte'].filter(Boolean); }
  function rgSeed() { M.ENCARGOS.forEach(function (e) { if (e.grupoMultinacional && !e.grupoDoc) { e.grupoDoc = { ultima: e.matriz || '', directa: e.matriz || '', soporte: 'organigrama-grupo.pdf (F6)' }; } }); }
  rgSeed();
  var rmOrig = M.resetMem; M.resetMem = function () { rmOrig(); rgSeed(); };
  function html33(e) {
    var g = e.grupoDoc || {}, falt = grupoFalta(e);
    var x = '<div class="fx"><div class="fld"><label>Matriz \u00faltima del grupo</label><input class="in" id="rg-33-ultima" data-on="change:rgGrupo" data-f="ultima" value="' + esc(g.ultima) + '" placeholder="Obligatoria"></div><div class="fld"><label>Matriz directa (controlante inmediata)</label><input class="in" id="rg-33-directa" data-on="change:rgGrupo" data-f="directa" value="' + esc(g.directa) + '" placeholder="Obligatoria"></div><div class="fld"><label>Documento soporte</label>' + (g.soporte ? '<div style="font-size:12.5px;padding-top:6px">' + I('file') + ' ' + esc(g.soporte) + '</div>' : '<button class="btn btn-sm" data-act="rgGrupoDoc" id="rg-33-doc">' + I(orgBrecha(e) ? 'file' : 'upload') + (orgBrecha(e) ? 'Usar el certificado de existencia del expediente' : 'Adjuntar organigrama o certificado') + '</button>' + (orgBrecha(e) ? '<span class="help" id="rg-33-br">El cliente declar\u00f3 que el organigrama no existe (brecha del F6): sirve el certificado de existencia, donde consta la situaci\u00f3n de control</span>' : '')) + '</div></div>';
    return secHtml('rg-33', 'building', 'Grupo multinacional: matriz \u00faltima y directa con soporte (RN-PT-33)', x + '<div class="src-box">Sin estas tres cosas el socio no puede aprobar la compuerta C-AM del informe maestro (RF-CLI-05). El F6 del cliente es la fuente habitual.</div>', falt.length ? pill('t-rose', 'Falta: ' + falt.join(', ') + ' \u00b7 bloquea C-AM', 'rg-33-est') : pill('t-green', 'Identificadas con soporte', 'rg-33-est'));
  }
  ON.rgGrupo = function (el) { var e = F.e, f = el.getAttribute('data-f'); e.grupoDoc = e.grupoDoc || {}; e.grupoDoc[f] = el.value.trim(); M.log(e, 'Grupo: ' + (f === 'ultima' ? 'matriz \u00faltima' : 'matriz directa') + ' = ' + el.value.trim() + ' (RN-PT-33)'); M.refreshFicha(); return true; };
  /* El cliente declar\u00f3 que el organigrama no existe (brecha del F6 sin rechazar): no se le inventa uno */
  function orgBrecha(e) { var f = e.forms && e.forms.F6; return !!(f && f.brechas && f.brechas.organigrama && M.brEst(f, 'organigrama') !== 'Rechazada'); }
  ACT.rgGrupoDoc = function () {
    var e = F.e;
    if (orgBrecha(e)) {
      var c = (e.expediente || []).filter(function (x) { return /certificado/i.test(x.nombre); }).pop();
      if (!c) { M.toast('El organigrama no existe (brecha del F6) y el expediente no tiene el certificado de existencia: p\u00eddalo al cliente por el portal'); return false; }
      e.grupoDoc = e.grupoDoc || {}; e.grupoDoc.soporte = c.nombre + ' \u00b7 ' + c.ri;
      M.log(e, 'Soporte de la matriz \u00faltima y directa: ' + e.grupoDoc.soporte + ', donde consta la situaci\u00f3n de control; el organigrama no existe (brecha del F6) (RN-PT-33)'); M.refreshFicha(); M.toast('Soporte del grupo: ' + e.grupoDoc.soporte); return true;
    }
    var r = M.subir(e, 'F6', 'organigrama'); if (!r || !r.nombre) { if (r && r.toast) { M.toast(r.toast); } return false; }
    var x = M.expDe(e, r.nombre); e.grupoDoc = e.grupoDoc || {}; e.grupoDoc.soporte = r.nombre + (x ? ' \u00b7 ' + x.ri : '');
    M.log(e, 'Soporte de la matriz \u00faltima y directa: ' + e.grupoDoc.soporte + ' (RN-PT-33)'); M.refreshFicha(); M.toast(r.toast); return true;
  };

  /* =================== RN-PT-74: pagos a JNC documentados =================== */
  function jncPend(e) {
    return (e.vinculados || []).filter(function (v) { return L.isJnc(v.pais, e.ag) && (e.operaciones || []).some(function (o) { return o.vinculadoId === v.id && esEgreso(o); }); })
      .map(function (v) { var d = (e.jncDoc || {})[v.id] || {}; return { v: v, d: d, falta: [!d.funciones && 'funciones', !d.activos && 'activos', !d.riesgos && 'riesgos', !d.costos && 'costos de la contraparte', !d.adj && 'detalle de costos adjunto'].filter(Boolean) }; });
  }
  function html74(e) {
    return jncPend(e).map(function (x) {
      var v = x.v, d = x.d, inp = function (f, l) { return '<div class="fld"><label>' + l + '</label><input class="in" data-on="change:rgJnc" data-vid="' + v.id + '" data-f="' + f + '" value="' + esc(d[f]) + '" placeholder="Obligatorio"></div>'; };
      var body = '<div class="fx">' + inp('funciones', 'Funciones de ' + esc(v.nombre)) + inp('activos', 'Activos que usa') + inp('riesgos', 'Riesgos que asume') + inp('costos', 'Todos los costos y gastos incurridos') + '<div class="fld"><label>Detalle de costos (soporte)</label>' + (d.adj ? '<div style="font-size:12.5px;padding-top:6px">' + I('file') + ' ' + esc(d.adj) + '</div>' : '<button class="btn btn-sm" data-act="rgJncAdj" data-vid="' + v.id + '" id="rg-74-adj-' + v.id + '">' + I('upload') + 'Adjuntar detalle de costos</button>') + '</div></div>';
      return secHtml('rg-74-' + v.id, 'globe', 'Pagos a ' + esc(v.nombre) + ' (JNC): funciones, activos, riesgos y costos de la contraparte (RN-PT-74)', body + '<div class="src-box">ET 260-7 par. 3: sin esto el pago no es deducible y el 3.1 del informe no se redacta.</div>', x.falta.length ? pill('t-amber', 'Falta: ' + x.falta.join(', ') + ' \u00b7 bloquea el 3.1', 'rg-74-est-' + v.id) : pill('t-green', 'Documentado', 'rg-74-est-' + v.id));
    }).join('');
  }
  ON.rgJnc = function (el) { var e = F.e, vid = el.getAttribute('data-vid'), f = el.getAttribute('data-f'); e.jncDoc = e.jncDoc || {}; e.jncDoc[vid] = e.jncDoc[vid] || {}; e.jncDoc[vid][f] = el.value.trim(); var v = vincDe(e, vid); M.log(e, 'JNC ' + (v ? v.nombre : vid) + ': ' + f + ' documentados (RN-PT-74)'); M.refreshFicha(); return true; };
  ACT.rgJncAdj = function (el) {
    var e = F.e, vid = el.getAttribute('data-vid'), v = vincDe(e, vid); if (!v) { return false; }
    var r = expAdd(e, 'detalle-costos-' + v.nombre.toLowerCase().replace(/[^a-z0-9]+/g, '-') + '.xlsx', '0,4 MB'); if (!r) { return false; }
    e.jncDoc = e.jncDoc || {}; e.jncDoc[vid] = e.jncDoc[vid] || {}; e.jncDoc[vid].adj = r.nombre + ' \u00b7 ' + r.ri;
    M.log(e, 'Detalle de costos de ' + v.nombre + ' (JNC) cargado: ' + r.ri + ' (RN-PT-74)'); M.refreshFicha(); M.toast('Archivo cargado (simulado): ' + r.nombre + ' \u00b7 ' + r.ri); return true;
  };

  /* =================== RN-PT-71: EEFF segmentados =================== */
  function segFalta(e) { var s = e.segmentacion; if (!s || !s.on) { return []; } return [!s.cert && 'certificaci\u00f3n del revisor fiscal o contador', !s.rl && 'EEFF segmentados firmados por el representante legal', !s.hdt && 'hojas de trabajo'].filter(Boolean); }
  function html71(e) {
    var s = e.segmentacion || {}, falt = segFalta(e);
    var fila = function (f, l, nombreBtn) { return '<div class="obl-row">' + (s[f] ? pill('t-green', 'OK') : pill('t-amber', 'Falta')) + '<span>' + l + (s[f] ? ' <span class="src">' + esc(s[f]) + '</span>' : '') + '</span><span class="sp"></span>' + (s[f] ? '' : '<button class="btn btn-sm" data-act="rgSegDoc" data-f="' + f + '" id="rg-71-' + f + '">' + I('upload') + nombreBtn + '</button>') + '</div>'; };
    var x = '<label style="display:flex;gap:8px;align-items:center;font-size:13px"><input type="checkbox" id="rg-71-seg" data-on="change:rgSeg"' + (s.on ? ' checked' : '') + '> El an\u00e1lisis usa estados financieros segmentados (global_seg = 1)</label>';
    if (s.on) { x += '<div style="margin-top:8px">' + fila('cert', 'Certificaci\u00f3n del revisor fiscal o contador sobre la segmentaci\u00f3n', 'Adjuntar certificaci\u00f3n') + fila('rl', 'EEFF segmentados firmados por el representante legal', 'Adjuntar EEFF firmados') + fila('hdt', 'Hojas de trabajo de la segmentaci\u00f3n conservadas en el expediente', 'Adjuntar hojas de trabajo') + '</div>'; }
    return secHtml('rg-71', 'layers', 'Segmentaci\u00f3n de los EEFF (RN-PT-71)', x + '<div class="src-box">Con segmentaci\u00f3n, el an\u00e1lisis econ\u00f3mico solo queda completo con los tres soportes.</div>', !s.on ? pill('t-slate', 'Sin segmentaci\u00f3n', 'rg-71-est') : falt.length ? pill('t-rose', 'Falta: ' + falt.join('; ') + ' \u00b7 an\u00e1lisis incompleto', 'rg-71-est') : pill('t-green', 'Segmentaci\u00f3n soportada', 'rg-71-est'));
  }
  ON.rgSeg = function (el) { var e = F.e; e.segmentacion = e.segmentacion || {}; e.segmentacion.on = !!el.checked; M.log(e, el.checked ? 'El an\u00e1lisis usa EEFF segmentados: exige certificaci\u00f3n, firma del RL y hojas de trabajo (RN-PT-71)' : 'El an\u00e1lisis deja de usar EEFF segmentados'); M.refreshFicha(); var g = M.chequeo(e, 'V-ANA'); M.toast(el.checked ? 'RN-PT-71: an\u00e1lisis econ\u00f3mico ' + (g.ok ? 'sigue completo' : 'incompleto: ' + g.motivo) : 'Segmentaci\u00f3n retirada'); return true; };
  var SEGF = { cert: ['certificacion-eeff-segmentados.pdf', '0,2 MB'], rl: ['eeff-segmentados-firmados-rl.pdf', '1,1 MB'], hdt: ['hojas-trabajo-segmentacion.xlsx', '0,6 MB'] };
  ACT.rgSegDoc = function (el) {
    var e = F.e, f = el.getAttribute('data-f'), r = expAdd(e, SEGF[f][0], SEGF[f][1]); if (!r) { return false; }
    e.segmentacion = e.segmentacion || { on: true }; e.segmentacion[f] = r.nombre + ' \u00b7 ' + r.ri;
    M.log(e, 'Segmentaci\u00f3n: ' + r.nombre + ' cargado como ' + r.ri + ' (RN-PT-71)'); M.refreshFicha(); var g = M.chequeo(e, 'V-ANA'); M.toast('Archivo cargado (simulado): ' + r.nombre + (segFalta(e).length ? '' : (g.ok ? ' \u00b7 an\u00e1lisis econ\u00f3mico completo' : ''))); return true;
  };

  /* =================== RN-PT-33 alimenta la compuerta C-AM; RN-PT-71, el chequeo del analisis =================== */
  M.grupoFalta = function (e) { return e.borrador ? [] : grupoFalta(e); };
  var chkOrig = M.chequeos;
  M.chequeos = function (e) {
    var c = chkOrig(e);
    if (e.borrador) { return c; }
    var ana = c.filter(function (x) { return x.id === 'V-ANA'; })[0], sf = segFalta(e);
    if (ana && ana.ok && sf.length) { ana.ok = false; ana.motivo = 'EEFF segmentados sin ' + sf.join(', ') + ' (RN-PT-71)'; }
    return c;
  };

  /* =================== RN-PT-45 y RN-PT-80: hoja de datos consolidada (HDC) =================== */
  var HDC_DEF = { ingresos: 'Ingresos brutos', costos: 'Costos y gastos operacionales', patrimonio: 'Patrimonio bruto a 31 de diciembre', egresosVinc: 'Egresos con vinculados seg\u00fan los estados financieros' };
  function valorEnc(e, k) { return k === 'egresosVinc' ? ((e.eeff || {}).egresosVinc || 0) : k === 'costos' ? (e.costosParte || 0) : (e[k] || 0); }
  function ponerEnc(e, k, v) { if (k === 'egresosVinc') { e.eeff = e.eeff || {}; e.eeff.egresosVinc = v; } else if (k === 'costos') { e.costosParte = v; } else { e[k] = v; } }
  function hdcDe(e) {
    e.hdc = e.hdc || {};
    Object.keys(HDC_DEF).forEach(function (k) { var x = e.hdc[k] = e.hdc[k] || { fuente: 'MAT hoja 10 / EEFF del expediente', conf: 100, estado: 'Validada' }; if (x.estado === 'Validada') { x.v = valorEnc(e, k); } });
    return e.hdc;
  }
  function captura() { return firma() && (M.ME.rol === 'T-DOC' || M.ME.rol === 'T-GER'); }
  /* PDF e imagenes del expediente: lo unico que la IA puede leer */
  function eeffArchivos(e) { var v = {}; return (e.expediente || []).filter(function (r) { if (v[r.ri] || !/\.(pdf|png|jpe?g)$/i.test(r.nombre || '')) { return false; } v[r.ri] = 1; return true; }); }
  function htmlHdc(e) {
    var d = hdcDe(e), ed = captura() && !(e.doc && e.doc.pub), band = Object.keys(d).filter(function (k) { return d[k].ocr; });
    var x = '<table class="dt rg-tbl" id="hdc"><thead><tr><th>Cifra</th><th class="num">Valor en uso</th><th>Fuente</th><th>Validada por</th><th></th></tr></thead><tbody>' + Object.keys(HDC_DEF).map(function (k) {
      var c = d[k];
      return '<tr data-k="' + k + '"><td class="ro">' + HDC_DEF[k] + '</td><td class="ro num">' + (c.v ? M.money(c.v) : 'Sin dato') + '</td><td class="ro" style="font-size:11.5px">' + esc(c.v ? c.fuente : 'Sin dato') + '</td><td class="ro" style="font-size:11.5px">' + (c.ocr ? pill('t-amber', 'Lectura por validar', 'rg-45-est-' + k) : pill('t-green', c.estado, 'rg-45-est-' + k)) + (c.por ? ' ' + esc(c.por) + ', ' + M.fd(M.parseIso(c.f)) : '') + '</td><td class="ro">' + (ed ? '<button class="btn btn-sm" data-act="hdcCorr" data-k="' + k + '" id="hdc-' + k + '">Corregir</button>' : '') + '</td></tr>';
    }).join('') + '</tbody></table>';
    if (band.length) { x += '<div id="rg-45-bandeja" style="margin-top:10px">' + band.map(function (k) { var c = d[k]; return '<div class="note amber" data-k="' + k + '" style="margin-bottom:6px">' + I('alert') + '<div style="flex:1"><b>' + HDC_DEF[k] + ': lectura por validar (RN-PT-45).</b> Se ley\u00f3 ' + M.money(c.ocr.v) + ' con ' + c.ocr.conf + ' % de confianza, en ' + esc(c.ocr.donde) + '. Nadie la usa hasta que una persona la valide.</div>' + (ed ? '<button class="btn btn-sm btn-primary" data-act="rgOcrOk" data-k="' + k + '" id="rg-45-ok-' + k + '">' + I('check') + 'Validar</button><button class="btn btn-sm" data-act="rgOcrNo" data-k="' + k + '" id="rg-45-no-' + k + '">Descartar</button>' : '') + '</div>'; }).join('') + '</div>'; }
    if (ed && M.opcion(e.ag, 'IaEeff')) {
      var as = eeffArchivos(e);
      x += '<div class="sec-h" style="margin-top:12px">' + I('sparkles') + '<h5 style="font-size:13px">Leer los estados financieros con IA</h5></div>';
      x += as.length ? '<div style="display:flex;gap:8px;align-items:center;margin-bottom:8px"><select class="in" id="eeff-archivo" style="max-width:420px"><option value="">Elija el archivo\u2026</option>' + as.map(function (r) { return '<option value="' + r.ri + '">' + r.ri + ' \u00b7 ' + esc(r.nombre) + '</option>'; }).join('') + '</select><button class="btn btn-sm" data-act="rgOcr" id="rg-45-ocr">' + I('sparkles') + 'Leer con IA</button></div>' : '<div class="muted" id="eeff-vacio" style="font-size:12.5px;margin-bottom:8px">El expediente no tiene PDF ni im\u00e1genes de hasta 15 MB: c\u00e1rguelos en Formularios.</div>';
      x += M.iaNota(e, 'eeff-nota', 'el archivo que elija', true);
      x += '<div class="src-box" id="eeff-regla">Ninguna cifra le\u00edda por la IA se usa hasta que una persona la valide, aunque la confianza sea alta. Seg\u00fan el proveedor, de un PDF largo se leen las primeras 10 p\u00e1ginas.</div>';
    }
    x += '<div class="src-box">La sujeci\u00f3n y el cuadre de la matriz usan estas cifras. Los egresos con vinculados son los del formulario de la matriz mientras est\u00e9 por aceptar; al aceptarla entran todas sus cifras.</div>';
    return secHtml('rg-hdc', 'db', 'Hoja de datos consolidada (RN-PT-80)', x);
  }
  /* Leer los estados financieros con IA: TODAS las cifras leidas van a la bandeja; ninguna entra sola, aunque la confianza sea alta */
  var LEE = [['ingresos', 97, 1, 'Ingresos de actividades ordinarias'], ['costos', 94, 1, 'Costos y gastos operacionales'], ['patrimonio', 62, 1.03, 'Patrimonio neto']];
  ACT.rgOcr = function () {
    var e = F.e, d = hdcDe(e), sel = $('#eeff-archivo'), ri = sel ? sel.value : '', a = eeffArchivos(e).filter(function (r) { return r.ri === ri; })[0], ag = M.iaAgente(e);
    if (!M.opcion(e.ag, 'IaEeff')) { M.toast('Leer los estados financieros con IA est\u00e1 apagado en los par\u00e1metros del AG ' + e.ag); return false; }
    if (!a) { M.toast('Elija un PDF o una imagen del expediente, de hasta 15 MB'); return false; }
    if (M.iaIntento(e, 'lectura de ' + a.ri + ' ' + a.nombre, 'La hoja de datos qued\u00f3 como estaba: reintente o escriba las cifras a mano', 'EEFF', ag && !ag.lee ? 'El modelo ' + ag.modelo + ' no lee im\u00e1genes ni PDF: elija otro agente en los par\u00e1metros' : '')) { return false; }
    LEE.forEach(function (q, i) { d[q[0]].ocr = { v: Math.round(valorEnc(e, q[0]) * q[2] / 1000000) * 1000000, conf: q[1], donde: a.ri + ' ' + a.nombre + ', p\u00e1gina ' + (i + 2) + ', rengl\u00f3n "' + q[3] + '" (en pesos)' }; });
    M.iaUso(e, 'EEFF', 'Lectura: ' + LEE.length + ' cifra(s) por validar', 2400);
    M.log(e, 'Hoja de datos: la IA ley\u00f3 ' + LEE.length + ' cifra(s) de ' + a.ri + ' ' + a.nombre + ' con ' + M.iaDestino(e) + '; el archivo sali\u00f3 completo. Quedan por validar (RN-PT-45). No encontr\u00f3: ' + HDC_DEF.egresosVinc);
    M.refreshFicha(); M.toast('La IA ley\u00f3 ' + LEE.length + ' cifra(s): quedan por validar (RN-PT-45). No encontr\u00f3: ' + HDC_DEF.egresosVinc); return true;
  };
  ACT.rgOcrOk = function (el) {
    var e = F.e, k = el.getAttribute('data-k'), c = hdcDe(e)[k]; if (!c || !c.ocr) { M.toast('Esa cifra no tiene una lectura por validar'); return false; }
    var leido = c.ocr.v, antes = c.v;
    c.v = leido; c.conf = c.ocr.conf; c.fuente = c.ocr.donde; c.estado = 'Validada'; c.por = M.ME.nombre; c.f = hoy(); delete c.ocr; ponerEnc(e, k, c.v);
    if (k === 'egresosVinc' && antes !== leido && M.mtxSinConfirmar) { M.mtxSinConfirmar(e); }
    M.log(e, 'Hoja de datos, ' + HDC_DEF[k] + ': lectura de ' + M.money(leido) + ' validada por una persona (RN-PT-45)');
    M.refreshFicha(); M.toast(HDC_DEF[k] + ': lectura de ' + M.money(leido) + ' validada'); return true;
  };
  ACT.rgOcrNo = function (el) { var e = F.e, k = el.getAttribute('data-k'), c = hdcDe(e)[k]; if (!c || !c.ocr) { M.toast('Esa cifra no tiene una lectura por validar'); return false; } M.log(e, 'Hoja de datos, ' + HDC_DEF[k] + ': lectura de ' + M.money(c.ocr.v) + ' descartada; sigue el valor que ten\u00eda (RN-PT-45)'); delete c.ocr; M.refreshFicha(); M.toast('Lectura descartada: sigue el valor que ten\u00eda'); return true; };
  /* Corregir una cifra a mano: el valor y de donde sale (RN-PT-80) */
  ACT.hdcCorr = function (el) {
    var e = F.e, k = el.getAttribute('data-k'), c = hdcDe(e)[k]; if (!c) { return false; }
    M.modal('<div class="modal-head"><h3>' + HDC_DEF[k] + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="fx"><div class="fld w3"><label for="hdc-valor">Valor en pesos</label><input class="in" id="hdc-valor" inputmode="numeric" style="text-align:right" value="' + (c.v ? M.num(c.v) : '') + '"></div><div class="fld w6"><label for="hdc-fuente">\u00bfDe d\u00f3nde sale? <span class="req">*</span></label><input class="in" id="hdc-fuente" maxlength="300" placeholder="Documento, p\u00e1gina o rengl\u00f3n"></div></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="hdcCorrOk" data-k="' + k + '" id="hdc-ok">Guardar</button></div>', 'md');
    return true;
  };
  ACT.hdcCorrOk = function (el) {
    var e = F.e, k = el.getAttribute('data-k'), c = hdcDe(e)[k], tx = ($('#hdc-valor').value || '').trim(), v = /^[\d.\s]+$/.test(tx) ? Number(tx.replace(/[^\d]/g, '')) : 0, f = ($('#hdc-fuente').value || '').trim();
    if (!(v > 0)) { $('#hdc-valor').closest('.fld').classList.add('err'); M.toast('Escriba un valor en pesos mayor que cero, sin decimales'); F.nvBloq = (F.nvBloq || 0) + 1; return false; }
    if (!f) { $('#hdc-fuente').closest('.fld').classList.add('err'); M.toast('Escriba de d\u00f3nde sale la cifra (RN-PT-80)'); F.nvBloq = (F.nvBloq || 0) + 1; return false; }
    var antes = c.v; M.closeModal(el.closest('.modal-bg'));
    if (antes === v && c.fuente === f) { M.toast('Sin cambios'); return false; }
    c.v = v; c.fuente = f; c.conf = 100; c.estado = 'Validada'; c.por = M.ME.nombre; c.f = hoy(); delete c.ocr; ponerEnc(e, k, v);
    /* Cambiar los egresos con vinculados cambia el cuadre (V2): la matriz hay que confirmarla otra vez */
    if (k === 'egresosVinc' && antes !== v && M.mtxSinConfirmar) { M.mtxSinConfirmar(e); }
    M.log(e, 'Hoja de datos, ' + HDC_DEF[k] + ': ' + (antes ? M.money(antes) : 'sin dato') + ' -> ' + M.money(v) + '. Fuente: ' + f);
    if (e.doc) { e.doc.verificado = false; } M.refreshFicha(); M.toast('Hoja de datos, ' + HDC_DEF[k] + ': ' + M.money(v)); return true;
  };

  /* =================== RN-PT-62, 63 y 64: commodities =================== */
  var FUENTES_COT = ['Bolsa o \u00edndice p\u00fablico', 'Aval\u00fao t\u00e9cnico', 'Precio interno del grupo'];
  var vmOrig = L.validarMatriz;
  L.validarMatriz = function (enc) {
    var out = vmOrig(enc);
    out.forEach(function (x) { if ((x.cod === 'R1125-06' || x.cod === 'R1125-07') && x.txt.indexOf('RN-PT-64') < 0) { x.txt += ' (RN-PT-64)'; } });
    (enc.operaciones || []).forEach(function (o, i) {
      var c = (enc.commodities || {})[o.id]; if (!c || !c.on) { return; }
      var r = i + 2;
      if (o.metodo !== 'PC' && !c.just) { out.push({ sev: 'A', cod: 'RN-PT-62', celda: 'Fila ' + r + ' m\u00e9todo', txt: 'Commodity con m\u00e9todo ' + (o.metodo || 'sin definir') + ': debe ser PC (ET 260-3 num. 1 lit. b) o justificar por qu\u00e9 no.' }); }
      var falt = [!c.politica && 'pol\u00edtica de precios', !c.formula && 'f\u00f3rmula', !c.fecha && 'fecha de fijaci\u00f3n', !c.fuente && 'fuente de cotizaci\u00f3n'].filter(Boolean);
      if (falt.length) { out.push({ sev: 'A', cod: 'RN-PT-62', celda: 'Fila ' + r + ' commodity', txt: 'Commodity sin ' + falt.join(', ') + '.' }); }
      if (c.fuente === 'Aval\u00fao t\u00e9cnico') { out.push({ sev: 'B', cod: 'RN-PT-63', celda: 'Fila ' + r + ' fuente', txt: 'PC soportado solo en aval\u00fao: defensibilidad d\u00e9bil (CE 28256/2025). Prefiera una cotizaci\u00f3n p\u00fablica.' }); }
    });
    return out;
  };
  function html62(e) {
    var val = L.validarMatriz(e).filter(function (x) { return x.cod === 'RN-PT-62' || x.cod === 'RN-PT-63'; }), cm = e.commodities || {};
    var rows = (e.operaciones || []).filter(function (o) { return !L.esPrestamo(o.tipo); }).map(function (o, i) {
      var c = cm[o.id] || {}, r = (e.operaciones || []).indexOf(o) + 2;
      var x = '<div class="obl-row" data-oid="' + o.id + '" style="align-items:flex-start"><label style="display:flex;gap:6px;align-items:center;min-width:300px;font-size:12.5px"><input type="checkbox" data-on="change:rgCom" data-oid="' + o.id + '" data-f="on"' + (c.on ? ' checked' : '') + '> Fila ' + r + ' \u00b7 ' + esc(L.tipoTxt(o.tipo)) + ' con ' + esc(nombreVinc(e, o)) + ' <span class="src">' + (o.metodo || '\u2014') + (o.pli ? ' / ' + o.pli : '') + '</span></label>';
      if (c.on) {
        x += '<div class="fx" style="flex:1"><div class="fld"><label>Pol\u00edtica de precios</label><input class="in" data-on="change:rgCom" data-oid="' + o.id + '" data-f="politica" value="' + esc(c.politica) + '" placeholder="Obligatoria"></div><div class="fld"><label>F\u00f3rmula de precio</label><input class="in" data-on="change:rgCom" data-oid="' + o.id + '" data-f="formula" value="' + esc(c.formula) + '" placeholder="Ej. cotizaci\u00f3n promedio del mes menos 2 %"></div><div class="fld"><label>Fecha de fijaci\u00f3n</label><input class="in" type="date" data-on="change:rgCom" data-oid="' + o.id + '" data-f="fecha" value="' + esc(c.fecha) + '"></div><div class="fld"><label>Fuente de cotizaci\u00f3n</label><select class="in" data-on="change:rgCom" data-oid="' + o.id + '" data-f="fuente"><option value="">\u2014</option>' + FUENTES_COT.map(function (f) { return '<option' + (f === c.fuente ? ' selected' : '') + '>' + f + '</option>'; }).join('') + '</select></div>' + (o.metodo !== 'PC' ? '<div class="fld"><label>M\u00e9todo</label><button class="btn btn-sm btn-primary" data-act="rgComPc" data-oid="' + o.id + '" id="rg-62-pc-' + o.id + '">' + I('check') + 'Pasar a PC y vaciar el PLI (RN-PT-64)</button></div>' : '') + '</div>';
      }
      return x + '</div>';
    }).join('');
    var err = val.length ? '<div id="rg-62-err" style="margin-top:8px">' + val.map(function (x) { return '<div class="obl-row">' + pill(x.sev === 'A' ? 't-rose' : 't-amber', x.sev) + '<span class="code">' + x.cod + '</span><span>' + esc(x.txt) + '</span></div>'; }).join('') + '</div>' : '<div class="muted" id="rg-62-err" style="font-size:12px;margin-top:6px">Sin observaciones de commodities.</div>';
    return secHtml('rg-62', 'dollar', 'Operaciones de commodities (RN-PT-62, 63 y 64)', rows + err + '<div class="src-box">Un commodity se analiza con PC (ET 260-3 num. 1 lit. b) con pol\u00edtica, f\u00f3rmula, fecha de fijaci\u00f3n y fuente de cotizaci\u00f3n. Con PC el PLI queda vac\u00edo; un PC soportado solo en aval\u00faos es d\u00e9bil (CE 28256/2025).</div>', val.length ? pill(val.some(function (x) { return x.sev === 'A'; }) ? 't-rose' : 't-amber', val.length + ' observaci\u00f3n(es)', 'rg-62-est') : pill('t-slate', 'Sin commodities marcados', 'rg-62-est'));
  }
  ON.rgCom = function (el) {
    var e = F.e, oid = el.getAttribute('data-oid'), f = el.getAttribute('data-f'); e.commodities = e.commodities || {}; var c = e.commodities[oid] = e.commodities[oid] || {};
    c[f] = f === 'on' ? !!el.checked : el.value; var o = (e.operaciones || []).filter(function (q) { return q.id === oid; })[0];
    if (f === 'on') { M.log(e, 'Fila ' + ((e.operaciones || []).indexOf(o) + 2) + (c.on ? ' marcada como commodity: exige PC con pol\u00edtica, f\u00f3rmula, fecha y fuente (RN-PT-62)' : ' deja de ser commodity')); }
    else if (f === 'fuente' && el.value === 'Aval\u00fao t\u00e9cnico') { M.log(e, 'Commodity de la fila ' + ((e.operaciones || []).indexOf(o) + 2) + ' con fuente "aval\u00fao t\u00e9cnico": alerta de defensibilidad (RN-PT-63)'); }
    M.refreshFicha(); return true;
  };
  ACT.rgComPc = function (el) {
    var e = F.e, oid = el.getAttribute('data-oid'), o = (e.operaciones || []).filter(function (q) { return q.id === oid; })[0]; if (!o) { return false; }
    o.metodo = 'PC'; o.pli = ''; M.log(e, 'Fila ' + ((e.operaciones || []).indexOf(o) + 2) + ' pasa a PC y el PLI queda vac\u00edo (RN-PT-64)'); if (e.doc) { e.doc.verificado = false; }
    M.refreshFicha(); M.toast('M\u00e9todo PC: el indicador (PLI) qued\u00f3 vac\u00edo (RN-PT-64)'); return true;
  };

  /* =================== RN-PT-66: comparables plurianuales =================== */
  function pluri(e) { return (e.comparables || []).filter(function (c) { var m = /^(\d{4})\s*-\s*(\d{4})$/.exec(String(c.anios || '')); return c.estado === 'Aceptado' && m && m[1] !== m[2]; }); }
  function html66(e) {
    var pl = pluri(e); if (!pl.length) { return ''; }
    var ok = !!e.justPlurianual, anios = pl[0].anios;
    return '<div class="note ' + (ok ? 'blue' : 'amber') + '" id="rg-66" style="margin-top:10px">' + I('alert') + '<div><b>' + pl.length + ' comparables con datos plurianuales (' + esc(anios) + ')</b> frente a la parte analizada con datos del AG ' + e.ag + ' (RN-PT-66). ' + (ok ? pill('t-green', 'Justificado', 'rg-66-ok') : 'Justifique el uso de varios a\u00f1os o use solo el a\u00f1o analizado.') + '<div class="fld w6" style="margin-top:6px"><textarea class="in" id="rg-66-just" data-on="change:rgPluri" placeholder="Por qu\u00e9 se usan varios a\u00f1os (ciclo del negocio, volatilidad, disponibilidad de datos)">' + esc(e.justPlurianual) + '</textarea></div></div></div>';
  }
  ON.rgPluri = function (el) { var e = F.e; e.justPlurianual = el.value.trim(); M.log(e, e.justPlurianual ? 'Comparables plurianuales justificados por ' + M.ME.nombre + ': ' + e.justPlurianual + ' (RN-PT-66)' : 'Se retir\u00f3 la justificaci\u00f3n de los comparables plurianuales'); M.refreshFicha(); return true; };

  /* =================== RN-PT-74 en la redaccion =================== */
  var genOrig = ACT.ndGen;
  ACT.ndGen = function (el) {
    var e = F.e, c = el.getAttribute('data-node');
    if (c === '3.1') {
      var pend = jncPend(e).filter(function (x) { return x.falta.length; });
      if (pend.length) { M.toast('RN-PT-74: el 3.1 no se redacta; falta de ' + pend[0].v.nombre + ' (JNC): ' + pend[0].falta.join(', ')); M.log(e, 'Redacci\u00f3n del 3.1 bloqueada: pagos a ' + pend[0].v.nombre + ' (JNC) sin ' + pend[0].falta.join(', ') + ' (RN-PT-74)'); M.persist(); return false; }
    }
    return genOrig(el);
  };
  var gaOrig = ACT.docGenAll;
  ACT.docGenAll = function () {
    var e = F.e, pend = jncPend(e).filter(function (x) { return x.falta.length; }), s31 = e.doc && e.doc.nodos['3.1'], antes = s31 ? s31.estado : null;
    var r = gaOrig();
    if (s31 && pend.length && antes !== 'Borrador IA' && s31.estado === 'Borrador IA') { s31.estado = antes; s31.texto = ''; M.log(e, 'El 3.1 no se redacta: pagos a ' + pend[0].v.nombre + ' (JNC) sin ' + pend[0].falta.join(', ') + ' (RN-PT-74)'); M.toast('RN-PT-74: el 3.1 queda pendiente; falta documentar a ' + pend[0].v.nombre + ' (JNC)'); }
    if (s31 && pend.length) { M.refreshFicha(); }
    return r;
  };

  /* =================== RN-PT-60: la IA sugiere, la persona decide =================== */
  /* La revision queda guardada con su texto, quien la pidio y cuando. No cambia nada: el metodo lo decide una persona. */
  function fc3Sobre(e) { return e.metodoIL === 'PC' || !e.pliIL ? e.metodoIL : e.metodoIL + ' con ' + e.pliIL; }
  ACT.rgIaSug = function () {
    var e = F.e, tipo = M.tipoAnalizado(e), que = 'revisi\u00f3n del m\u00e9todo de ' + (tipo ? L.tipoTxt(tipo) : 'la operaci\u00f3n analizada');
    if (!captura()) { M.toast('Solo el documentador o el gerente usan la IA del encargo. Usuario actual: ' + M.rolReal()); F.rolBloq = (F.rolBloq || 0) + 1; return false; }
    if (!M.opcion(e.ag, 'IaMetodo')) { M.toast('Revisar el m\u00e9todo con IA est\u00e1 apagado en los par\u00e1metros del AG ' + e.ag); return false; }
    if (!(e.justMetodo && e.descarte)) { M.toast('Guarde primero el F-C3: la IA revisa la elecci\u00f3n guardada'); F.nvBloq = (F.nvBloq || 0) + 1; return false; }
    if (M.iaIntento(e, que, 'La elecci\u00f3n del m\u00e9todo qued\u00f3 como estaba: reintente', 'F-C3')) { return false; }
    var sobre = fc3Sobre(e);
    e.fc3 = e.fc3 || { metodo: M.metodoIL(e), pli: M.pliIL(e), just: e.justMetodo || '', descarte: JSON.parse(JSON.stringify(e.descarte || {})) };
    e.fc3.iaSug = { metodo: e.metodoIL, pli: e.pliIL, sobre: sobre, por: M.ME.nombre, f: hoy(), ver: e.fc3Ver || 0,
      txt: 'Con los datos enviados, la elecci\u00f3n de ' + sobre + ' es consistente: la parte analizada cumple funciones de rutina y el indicador se puede calcular con sus cifras. La justificaci\u00f3n cubre los cuatro criterios. Conviene dejar m\u00e1s expl\u00edcito en el descarte por qu\u00e9 no hay comparables internos para PC. No se propone otro m\u00e9todo.' };
    M.iaUso(e, 'F-C3', 'Revisi\u00f3n consultiva', 600);
    M.log(e, 'An\u00e1lisis econ\u00f3mico: la IA revis\u00f3 la elecci\u00f3n de ' + sobre + ' con ' + M.iaDestino(e) + ', solo como consulta (RN-PT-60); los datos salieron ' + M.iaSalida(e) + M.iaOrden(e));
    M.refreshFicha(); M.toast('Revisi\u00f3n guardada: la IA opina y no cambia nada (RN-PT-60)'); return true;
  };
  function htmlFc3Ia(e) {
    var s = e.fc3 && e.fc3.iaSug, on = !!M.opcion(e.ag, 'IaMetodo'), ed = captura() && !(e.doc && e.doc.pub), guardado = !!(e.justMetodo && e.descarte);
    if (!s && !on) { return ''; }
    var x = '<div id="fc3-ia" style="margin-top:12px;border-top:1px solid var(--line-2);padding-top:10px"><div class="sec-h">' + I('sparkles') + '<h5 style="font-size:13px">Revisi\u00f3n de la elecci\u00f3n con IA (solo consulta, RN-PT-60)</h5><span class="sp"></span>';
    if (ed && on && M.iaLista(e, 'Metodo')) { x += '<button class="btn btn-sm" data-act="rgIaSug" id="rg-60-ia"' + (guardado ? '' : ' disabled title="Primero guarde el F-C3"') + '>' + I('sparkles') + 'Pedir a la IA que revise la elecci\u00f3n (solo consulta)</button>'; }
    x += '</div>';
    if (s) {
      x += '<div class="muted" id="fc3-ia-quien" style="font-size:12px;margin-bottom:6px">Sobre ' + esc(s.sobre || (s.metodo + (s.pli && s.metodo !== 'PC' ? ' con ' + s.pli : ''))) + '. La pidi\u00f3 ' + esc(s.por || '') + (s.f ? ', ' + M.fd(M.parseIso(s.f)) : '') + '</div>';
      if ((s.ver || 0) !== (e.fc3Ver || 0)) { x += '<div class="note amber" id="fc3-ia-vieja" style="margin-bottom:6px">' + I('alert') + '<div>El F-C3 se guard\u00f3 de nuevo despu\u00e9s de esta revisi\u00f3n: lo que dice es de la elecci\u00f3n anterior.</div></div>'; }
      x += '<div class="note" id="rg-60-sug" style="background:var(--t-violet-bg);margin-bottom:6px">' + I('sparkles') + '<div>' + esc(s.txt) + '</div></div>';
    } else if (!guardado) { x += '<div class="muted" id="fc3-ia-antes" style="font-size:12.5px;margin-bottom:6px">Guarde primero el F-C3: la IA revisa la elecci\u00f3n guardada.</div>'; }
    x += '<div class="src-box">La IA opina y no cambia nada: el m\u00e9todo lo decide una persona.</div>';
    if (ed && on) { x += M.iaNota(e, 'fc3-ia-nota', 'el m\u00e9todo, el indicador, su justificaci\u00f3n, los descartes y los montos de las operaciones'); }
    return x + '</div>';
  }
  var fcOrig = ACT.fc3Save;
  ACT.fc3Save = function () { var e = F.e, r = fcOrig(); if (r) { e.fc3Ver = (e.fc3Ver || 0) + 1; M.log(e, 'F-C3: m\u00e9todo ' + e.metodoIL + (e.metodoIL === 'PC' ? '' : ' e indicador ' + e.pliIL) + ' decididos por ' + M.ME.nombre + ' (persona), no por la IA (RN-PT-60)'); M.refreshFicha(); } return r; };

  /* =================== RN-PT-50: lista de chequeo R1125-01 a 15 =================== */
  function tipoN(o) { return +o.tipo; }
  function r1125(e) { return M.r1125(e); } /* decl.js: las reglas del formato, con los textos del sistema */
  function html50(e) {
    var rs = r1125(e), inc = rs.filter(function (x) { return x.estado === 'Incumple'; });
    var rows = '<table class="dt"><thead><tr><th>Regla</th><th>Qu\u00e9 revisa</th><th>Resultado</th><th>Detalle</th></tr></thead><tbody>' + rs.map(function (x) { return '<tr data-r="' + x.cod.replace(/^R1125-/, '') + '" data-regla="' + x.cod + '" data-estado="' + x.estado + '"><td class="ro code">' + x.cod + '</td><td class="ro">' + esc(x.txt) + '</td><td class="ro">' + pill(x.estado === 'Incumple' ? 't-rose' : x.estado === 'Revisar' ? 't-amber' : x.estado === 'Cumple' ? 't-green' : x.estado === 'Informativa' ? 't-blue' : 't-slate', x.estado) + '</td><td class="ro">' + esc(x.det) + '</td></tr>'; }).join('') + '</tbody></table>';
    return secHtml('rg-50', 'checks', 'Reglas del formato 1125 (RN-PT-50)', rows, inc.length ? pill('t-rose', inc.length + ' por corregir', 'rg-50-est') : pill('t-green', 'Sin incumplimientos', 'rg-50-est'));
  }
  /* El boton abre la ventana; "Generar" revisa en el orden del sistema y, si todo esta bien, arma el paquete */
  var pqOrig = ACT.fPaquete;
  ACT.fPaquete = function (el) {
    var e = F.e;
    if (!el || el.id !== 'paq-ok') { return M.paqVentana(e); }
    function no(t) { var x = $('#paq-error'); if (x) { x.textContent = t; x.style.display = ''; } M.toast(t); F.nvBloq = (F.nvBloq || 0) + 1; return false; }
    var c = +(($('#paq-cpt') || {}).value || 0), n = Number(($('#paq-num') || {}).value || 0), inc = r1125(e).filter(function (x) { return x.estado === 'Incumple'; }), us = M.paqUsados(e);
    if (c !== 1 && c !== 2) { return no('Escoja si el env\u00edo es inicial o de reemplazo'); }
    if (!(n >= 1 && n <= 99999999) || Math.floor(n) !== n) { return no('El n\u00famero de env\u00edo va de 1 a 99.999.999'); }
    if (!M.docEdita()) { F.rolBloq = (F.rolBloq || 0) + 1; return no('Solo el documentador o el gerente generan el paquete 1125'); }
    if (e.corrigeDe && c !== 2) { return no('Una correcci\u00f3n se env\u00eda con concepto 2, reemplazo (RN-PT-107)'); }
    if (inc.length) { return no('El paquete 1125 no se genera: ' + inc.slice(0, 3).map(function (x) { return x.cod + ', ' + x.det; }).join('; ') + (inc.length > 3 ? '; y ' + (inc.length - 3) + ' regla(s) m\u00e1s' : '')); }
    if (!e.mtxConf) { return no('El paquete 1125 no se genera: falta confirmar la matriz'); }
    if (us.indexOf(n) >= 0) { return no('El env\u00edo n.\u00ba ' + n + ' ya se us\u00f3 en este cliente: use el siguiente, ' + (Math.max.apply(null, us) + 1)); }
    F.paqReq = { concepto: c, num: n };
    var r; try { r = pqOrig(el); } finally { F.paqReq = null; }
    if (r) { M.closeModal(); M.refreshFicha(); }
    return r;
  };

  /* =================== RN-PT-41 y RN-PT-83: textos del cliente =================== */
  var RX41 = /(?:^|[^A-Za-z])(TBD|XXX+|PENDIENTE|OJO|REVISAR|\?\?\?)(?![A-Za-z])/;
  var RX83 = /(ignor[ae] |concluy[ae] que|concluir que|para la IA|asistente|redact[ae] que|debe decir que|instrucci[o\u00f3]n para)/i;
  function datosDe(e, k) { return (e.forms[k] && e.forms[k].datos) || {}; }
  function camposCon(e, k, rx) { var d = datosDe(e, k); return Object.keys(d).filter(function (q) { return typeof d[q] === 'string' && rx.test(d[q]); }); }
  var fsOrig = ACT.formSubmit;
  ACT.formSubmit = function (el) {
    var e = F.e, k = el.getAttribute('data-k'), m = camposCon(e, k, RX41);
    if (m.length) {
      m.forEach(function (q) { var f = $('.fld[data-fk="' + q + '"]'); if (f) { f.classList.add('err'); if (!$('#rg-41-' + q)) { f.insertAdjacentHTML('beforeend', '<span class="msg" id="rg-41-' + q + '">Marca de borrador detectada (PENDIENTE, XXX, TBD, ???, OJO, REVISAR): complete el texto antes de enviar</span>'); } } });
      M.log(e, 'Env\u00edo del ' + k + ' bloqueado: marcas de borrador del preparador en ' + m.length + ' campo(s) (RN-PT-41)'); M.persist();
      M.toast('No se puede enviar: ' + m.length + ' campo(s) con marcas de borrador (PENDIENTE, XXX, TBD...)'); return false;
    }
    return fsOrig(el);
  };
  var faOrig = ACT.formAceptar;
  ACT.formAceptar = function (el) {
    var e = F.e, k = el.getAttribute('data-k'), m = camposCon(e, k, RX83), r = faOrig(el);
    if (r && m.length) { e.forms[k].rg83 = m; M.log(e, k + ': ' + m.length + ' campo(s) con texto en forma de instrucci\u00f3n (' + m.join(', ') + ') se guardan como datos; nunca llegan a la IA como instrucciones (RN-PT-83)'); M.persist(); }
    return r;
  };

  /* RN-PT-43 (archivos que no se reciben): lo valida la carga del archivo, en forms.js (M.archRechazo) y doc.js (M.subir) */
  /* =================== RN-PT-89: marca de agua BORRADOR y vista previa =================== */
  ACT.rgPreview = function () {
    var e = F.e; if (!e.alcance.IL) { return false; }
    M.docSync(e); var d = e.doc, ns = M.docNodos(e), pub = !!d.pub, est = M.docEstado(e);
    var cuerpo = ns.map(function (n) { var s = d.nodos[n.c] || {}; return '<h5 style="margin:10px 0 4px">' + esc(n.t) + ' ' + pill(s.estado === 'Aprobado' ? 't-green' : 't-amber', s.estado || 'Pendiente') + '</h5><p style="margin:0;font-size:13px;line-height:1.5">' + (s.texto ? esc(s.texto) : '<i class="muted">Sin redactar.</i>') + '</p>'; }).join('');
    M.modal('<div class="modal-head"><div><h3>' + I('file') + 'Informe local ' + esc(e.codigo) + ' \u00b7 vista previa</h3><p>' + (pub ? 'Versi\u00f3n ' + d.pub.v + ' publicada el ' + fdIso(d.pub.f) + ' por ' + esc(M.user(d.pub.por).nombre) + ': inmutable, SHA-256 ' + d.pub.sha.slice(0, 16) + '\u2026 Sin marca de agua.' : 'Estado ' + est + ': todo lo no aprobado sale con la marca de agua BORRADOR en cada p\u00e1gina (RN-PT-89).') + '</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body" id="rg-89-modal"><div class="' + (pub ? 'rg-pub' : 'rg-wm') + '" id="' + (pub ? 'rg-89-pub' : 'rg-89-wm') + '">' + (pub ? '<div class="note blue" style="margin-bottom:8px">Versi\u00f3n ' + d.pub.v + ' \u00b7 publicada \u00b7 inmutable</div>' : '') + cuerpo + '</div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cerrar</button></div>');
    return true;
  };

  /* =================== RN-PT-94: cita en la mejora continua =================== */
  var bibOrig = M.renderBib;
  M.renderBib = function () { bibOrig(); M.$$('#mejora span').forEach(function (s) { if (s.textContent.indexOf('Alerta: el mismo hallazgo') === 0 && s.textContent.indexOf('RN-PT-94') < 0) { s.insertAdjacentHTML('beforeend', ' (RN-PT-94)'); } }); };

  /* =================== RN-PT-99: copiar la configuracion de un encargo =================== */
  ACT.rgCopiar = function () {
    var e = F.e; if (!rolOk(['T-GER', 'T-SOC'], 'Solo el gerente o el socio copian un encargo. Usuario actual: ' + M.ME.rolTxt)) { return false; }
    var anios = Object.keys(M.PARAMS).filter(function (ag) { return +ag !== +e.ag; }).sort(), np = M.PROGS.filter(function (p) { return p.encId === e.id; }).length;
    M.modal('<div class="modal-head"><div><h3>' + I('copy') + 'Copiar la configuraci\u00f3n de ' + esc(e.codigo) + '</h3><p>Se copia c\u00f3mo est\u00e1 armado el encargo, nunca su contenido (RN-PT-99, RF-ENC-06).</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div>' +
      '<div class="modal-body"><div class="fld"><label>A\u00f1o gravable del encargo nuevo</label><select class="in" id="rg-99-ag">' + anios.map(function (ag) { var p = M.PARAMS[ag]; return '<option value="' + ag + '">AG ' + ag + ' \u00b7 par\u00e1metros ' + p.estado + '</option>'; }).join('') + '</select></div>' +
      '<div class="note blue" style="margin-top:10px">' + I('check') + '<div><b>Se copia:</b> cliente, ' + (e.vinculados || []).length + ' vinculados, ' + (e.operaciones || []).length + ' tipos de operaci\u00f3n con su m\u00e9todo e indicador (sin montos), alcance contratado, equipo y ' + np + ' programaciones.</div></div>' +
      '<div class="note" style="margin-top:8px">' + I('x') + '<div><b>No se copia:</b> formularios y respuestas del cliente, archivos del expediente, cifras, comparables, documento, hallazgos ni bit\u00e1cora.</div></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="rgCopiarOk" id="rg-99-ok">' + I('copy') + 'Crear el encargo copiado</button></div>', 'sm');
    return true;
  };
  ACT.rgCopiarOk = function (el) {
    var src = F.e, ag = +($('#rg-99-ag') || {}).value;
    if (!L.aprobado(ag)) { M.toast('RN-PT-01: los par\u00e1metros del AG ' + ag + ' est\u00e1n en borrador; apru\u00e9belos antes de copiar'); return false; }
    if (M.ENCARGOS.some(function (x) { return x.clienteId === src.clienteId && +x.ag === ag && !x.correccion; })) { M.toast('Ya existe un encargo del cliente para el AG ' + ag); return false; }
    var n = M.ENCARGOS.length + 1, map = {};
    var vin = (src.vinculados || []).map(function (v) { var id = M.uid('v'); map[v.id] = id; return { id: id, nombre: v.nombre, pais: v.pais, tipoVinc: v.tipoVinc, taxId: v.taxId, ciudad: v.ciudad }; });
    var ops = (src.operaciones || []).map(function (o) { var q = { id: M.uid('op'), tipo: o.tipo, vinculadoId: map[o.vinculadoId], monto: 0, metodo: o.metodo, pli: o.pli }; if (L.esPrestamo(o.tipo)) { q.principal = 0; q.tasa = null; } return q; });
    var e = { id: M.uid('enc'), codigo: 'ENC-' + String(ag).slice(2) + '-' + ('00' + n).slice(-3), clienteId: src.clienteId, ag: ag, etapa: 'Por iniciar', borrador: true, expediente: [], patrimonio: 0, ingresos: 0, grupoMultinacional: src.grupoMultinacional, matrizColombiana: src.matrizColombiana, ingresosConsolidados: 0, matriz: src.matriz,
      grupoDoc: src.grupoDoc ? { ultima: src.grupoDoc.ultima, directa: src.grupoDoc.directa, soporte: '' } : undefined,
      vinculados: vin, operaciones: ops, eeff: {}, forms: M.formsBase(), comparables: [], gerenteId: src.gerenteId, socioId: src.socioId, docId: src.docId, qaId: src.qaId, diasRestantes: 40, hallazgos: [], avance: 0, manual: {}, bitacora: [], copiadoDe: src.codigo };
    OBLS.forEach(function (k) { if (src.alcance[k]) { e.manual[k] = true; } });
    M.ENCARGOS.push(e); M.formAplica(e); M.derivar(e); M.recalc(e);
    var np = 0;
    M.PROGS.filter(function (p) { return p.encId === src.id; }).forEach(function (p) { if (!e.alcance[p.obl]) { return; } M.PROGS.push({ id: M.uid('pg'), encId: e.id, obl: p.obl, flujo: p.flujo, diasAntes: p.diasAntes, vence: M.iso(p.obl === 'CBC' ? e.venceCbc : e.vence), activa: p.activa, responsableId: p.responsableId, tablero: p.tablero, estado: 'Programada', tareaId: null }); np++; });
    M.log(e, 'Copiado de ' + src.codigo + ' (AG ' + src.ag + ') por ' + M.ME.nombre + ': configuraci\u00f3n (cliente, ' + vin.length + ' vinculados, ' + ops.length + ' tipos de operaci\u00f3n sin montos, m\u00e9todo e indicador, alcance contratado, equipo, ' + np + ' programaciones). Sin contenido: formularios, archivos, cifras, comparables, documento ni hallazgos (RN-PT-99)');
    M.log(src, 'Configuraci\u00f3n copiada al encargo ' + e.codigo + ' (AG ' + ag + ') por ' + M.ME.nombre + ' (RN-PT-99)');
    M.lastCreated = e; M.persist();
    M.closeModal(el.closest('.modal-bg')); if (F.bg) { M.closeModal(F.bg); }
    M.refreshAll(); M.openEnc(e.id, 'matriz'); M.toast('Encargo ' + e.codigo + ' creado en Borrador con la configuraci\u00f3n de ' + src.codigo + ', sin contenido (RN-PT-99)'); return true;
  };

  /* =================== Inyeccion en la ficha =================== */
  function injResumen(e) {
    var s = e.suj; if (!s || !s.obligaciones || !s.obligaciones.DI) { return; }
    var p = L.param(e.ag), y = M.TODAY.getFullYear(), py = L.param(y);
    var src = M.$$('#f-body .sec-h .src').filter(function (x) { return /^UVT /.test(x.textContent); })[0];
    if (src && !$('#rg-03')) { src.insertAdjacentHTML('afterend', '<span class="src" id="rg-03" title="RN-PT-03: la UVT es la del a\u00f1o gravable declarado, no la del a\u00f1o en que se trabaja">\u00b7 UVT vigente hoy (' + y + ') = ' + (py ? M.money(py.uvt) : '\u2014') + ' \u00b7 el encargo usa la del AG ' + e.ag + ' (RN-PT-03)</span>'); }
    M.$$('#f-body .oblcard[data-obl]').forEach(function (c) { var o = s.obligaciones[c.getAttribute('data-obl')], box = c.querySelector('.src-box'); if (o && o.regla && box && !box.querySelector('.rg-16')) { box.insertAdjacentHTML('beforeend', '<div class="rg-16" style="margin-top:3px">Regla <b>' + o.regla + '</b> \u00b7 cifra: ' + esc(o.cifra) + ' (RN-PT-16)</div>'); } });
    var h5 = h5Con('Sujeci\u00f3n por tipo'), secEl = h5 && h5.closest('.sec'); if (!secEl) { return; }
    var tb = secEl.querySelector('tbody'), xs = (e.operaciones || []).filter(function (o) { return L.TIPOS[o.tipo] && L.TIPOS[o.tipo][1] === 'X'; }), porTipo = {};
    xs.forEach(function (o) { porTipo[o.tipo] = (porTipo[o.tipo] || 0) + (o.monto || 0); });
    if (tb) { Object.keys(porTipo).sort().forEach(function (t) { tb.insertAdjacentHTML('beforeend', '<tr class="rg-13" data-tipo="' + t + '"><td class="ro">' + esc(L.tipoTxt(t)) + ' <span class="src">ni ingreso ni egreso</span></td><td class="ro num">' + M.money(porTipo[t]) + '</td><td class="ro num">\u2014</td><td class="ro num">\u2014</td><td class="ro">' + pill('t-slate', 'Se declara, no se documenta') + ' <span class="muted">El IL lo menciona; no cuenta para el tope del IL (RN-PT-13)</span></td></tr>'); }); }
    secEl.insertAdjacentHTML('beforeend', '<div class="src-box" id="rg-13">Los tipos 61 a 63 y los egresos no deducibles (casilla 66 = NO) se declaran en la DI y no se documentan; el informe local solo los menciona (RN-PT-13).</div>');
    var div = divergencias(e);
    var x17 = '<div class="sec full" id="rg-17"><div class="sec-h">' + I('briefcase') + '<h5>Alcance contratado frente a la sujeci\u00f3n calculada (RN-PT-17)</h5><span class="sp"></span>' + (div.length ? pill('t-amber', 'Alerta al gerente', 'rg-17-est') : pill('t-green', 'Coinciden', 'rg-17-est')) + '</div><div style="display:flex;gap:16px;flex-wrap:wrap">' + OBLS.map(function (k) { var leg = s.obligaciones[k].aplica, on = !!e.alcance[k]; return '<label style="display:flex;gap:6px;align-items:center;font-size:12.5px"><input type="checkbox" id="rg-alc-' + k + '" data-on="change:rgAlc" data-k="' + k + '"' + (on ? ' checked' : '') + (leg ? ' disabled title="Lo exige la ley: no se puede quitar"' : '') + '> ' + M.OBL_CORTO[k] + ' <span class="src">' + (leg ? 'exigido por ley' : 'opcional') + '</span></label>'; }).join('') + '</div>' + (div.length ? '<div class="note amber" id="rg-17-alerta" style="margin-top:8px">' + I('alert') + '<div>' + div.map(esc).join('<br>') + '</div></div>' : '') + '<div class="src-box">El gerente marca lo contratado; lo que la ley exige no se puede desmarcar. Cualquier diferencia queda como alerta y en la bit\u00e1cora.</div></div>';
    secEl.insertAdjacentHTML('afterend', x17);
  }
  function injVinc(e) {
    var p = L.param(e.ag), note = $('#f-body .note'); if (!note) { return; }
    var inner = note.querySelector('div'); if (inner && p && !$('#rg-18')) { inner.insertAdjacentHTML('beforeend', ' <span id="rg-18">Lista JNC del AG ' + e.ag + ': ' + p.jnc.length + ' jurisdicciones (par\u00e1metro ' + esc(p.estado) + '); la marca aplica topes y sanciones JNC (RN-PT-18; D. 1496/2024).</span>'); }
    M.$$('#f-body .flag-jnc').forEach(function (f) { f.title = 'JNC seg\u00fan la lista del AG ' + e.ag + ' (par\u00e1metro): topes y sanciones JNC (RN-PT-18; ET 260-7, D. 1496/2024)'; });
    note.insertAdjacentHTML('afterend', (e.grupoMultinacional ? html33(e) : '') + html74(e) + html32(e));
  }
  function injMatriz(e) { var mv = $('#mtx-val'), en = $('#enc-1125'); if (!mv) { return; } mv.insertAdjacentHTML('afterend', htmlHdc(e)); (en || mv).insertAdjacentHTML('afterend', html50(e)); }
  function injAnalisis(e) {
    if (!e.alcance.IL) { return; }
    var fc3 = $('#fc3');
    if (fc3 && !$('#fc3-ia')) { fc3.insertAdjacentHTML('beforeend', htmlFc3Ia(e)); }
    var h5 = h5Con('Comparables'), secEl = h5 && h5.closest('.sec');
    if (secEl) { secEl.insertAdjacentHTML('beforeend', html66(e)); secEl.insertAdjacentHTML('afterend', html62(e) + html71(e)); }
    var th = M.$$('#f-body th').filter(function (x) { return x.textContent.indexOf('Estad\u00edstico') === 0; })[0];
    if (th) { th.insertAdjacentHTML('beforeend', ' <span class="src" id="rg-70">5 filas fijas con r\u00f3tulo (RN-PT-70)</span>'); }
  }
  function injDoc(e) {
    if (!e.alcance.IL) { return; }
    var est = $('#nd-estado'), tx = $('#nd-texto'), pub = !!(e.doc && e.doc.pub);
    if (tx && est && est.textContent.trim() !== 'Aprobada' && !pub) { tx.classList.add('rg-borrador'); }
    var de = $('#doc-est'); if (de && !$('#rg-89-prev')) { de.insertAdjacentHTML('afterend', '<button class="btn btn-sm btn-ghost" data-act="rgPreview" id="rg-89-prev">' + I(pub ? 'eye' : 'download') + (pub ? 'Vista previa' : 'Word (borrador)') + '</button>'); }
    var ph = $('#doc-panel .sec-h h5'), ndIns = $('#nd-ins');
    if (ph && ndIns && /Cap\. 3\.1 /.test(ph.textContent)) { jncPend(e).forEach(function (x) { ndIns.insertAdjacentHTML('beforeend', pill(x.falta.length ? 't-amber' : 't-green', 'JNC ' + esc(x.v.nombre) + ' \u00b7 ' + (x.falta.length ? 'falta ' + esc(x.falta.join(', ')) : 'documentado') + ' (RN-PT-74)', 'rg-74-ins-' + x.v.id)); }); }
  }
  function injFormsFirma(e) {
    var k = M.formCur(); if (!k) { return; }
    camposCon(e, k, RX83).forEach(function (q) { var lb = $('.fld[data-fk="' + q + '"] label'); if (lb && !$('#rg-83-' + q)) { lb.insertAdjacentHTML('beforeend', ' ' + pill('t-violet', 'Instrucci\u00f3n detectada: se trata como dato (RN-PT-83)', 'rg-83-' + q)); } });
  }
  function inject() {
    var e = F.e; if (!e || !$('#f-body')) { return; }
    try {
      if (firma()) {
        var fa = $('#f-head .f-actions'); if (fa && !$('#rg-99-copiar') && !e.borrador) { fa.insertAdjacentHTML('beforeend', '<button class="btn btn-sm btn-ghost" data-act="rgCopiar" id="rg-99-copiar">' + I('copy') + 'Copiar configuraci\u00f3n a otro a\u00f1o</button>'); }
        ({ resumen: injResumen, vinculados: injVinc, matriz: injMatriz, analisis: injAnalisis, documento: injDoc, formularios: injFormsFirma }[F.tab] || function () { })(e);
      }
    } catch (x) { if (window.console) { console.warn('reglas.js', x); } }
  }
  var rfOrig = M.refreshFicha; M.refreshFicha = function () { rfOrig(); inject(); };
  var ftOrig = ACT.fTab; ACT.fTab = function (el) { var r = ftOrig(el); inject(); return r; };
  var rbOrig = M.renderFichaBody; M.renderFichaBody = function () { rbOrig(); inject(); };
  M.RG = { r1125: r1125, jncPend: jncPend, divergencias: divergencias, fechasFaltan: fechasFaltan };
})();
