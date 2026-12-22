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
  var rpOrig = M.renderParams;
  M.renderParams = function () {
    rpOrig();
    M.$$('#tab-params .sec[data-ag]').forEach(function (s) {
      var ag = s.getAttribute('data-ag'), p = M.PARAMS[ag], ed = p.estado !== 'Aprobado', falt = fechasFaltan(p);
      var x = '<div class="par-e1" id="rg-02-' + ag + '" style="margin-top:12px"><div class="sec-h" style="margin-top:6px"><h5 style="font-size:13px">Fuente y fecha de consulta por bloque (RN-PT-02)</h5><span class="sp"></span>' + (falt.length ? pill('t-rose', 'Sin fecha: ' + falt.join(', ') + ' \u00b7 bloquea la aprobaci\u00f3n', 'rg-02-est-' + ag) : pill('t-green', 'Fuentes con fecha de consulta', 'rg-02-est-' + ag)) + '</div>';
      x += '<table class="dt rg-tbl"><thead><tr><th>Bloque</th><th>Fuente normativa</th><th>Consultada el</th></tr></thead><tbody>' + BLOQUES.map(function (b) {
        var f = p.fechas[b[0]];
        return '<tr><td class="ro"><b>' + b[1] + '</b></td><td class="ro">' + esc(p.fuentes[b[0]] || '') + '</td><td class="' + (f ? '' : 'cell-bad') + '">' + (ed ? '<input class="in" type="date" id="rg-fc-' + ag + '-' + b[0] + '" data-on="change:rgFecha" data-ag="' + ag + '" data-k="' + b[0] + '" value="' + esc(f) + '">' : '<b>' + (f ? fdIso(f) : '\u2014') + '</b>') + '</td></tr>';
      }).join('') + '</tbody></table>';
      x += '<div class="sec-h" style="margin-top:10px"><h5 style="font-size:13px">Recordatorios antes del vencimiento, en d\u00edas (RN-PT-24)</h5></div><div style="display:flex;gap:8px;align-items:center">' + (ed ? '<input class="in" id="rg-24-' + ag + '" data-on="change:rgRec" data-ag="' + ag + '" value="' + p.recordatorios.join(', ') + '" style="width:140px">' : '<b>' + p.recordatorios.join(', ') + '</b>') + '<span class="muted" style="font-size:11.5px">El worker avisa al equipo y al cliente esos d\u00edas antes de cada vencimiento (RF-NOT).</span></div></div>';
      var ancla = s.querySelector('.par-e1'); if (ancla) { ancla.insertAdjacentHTML('afterend', x); } else { s.insertAdjacentHTML('beforeend', x); }
    });
  };
  ON.rgFecha = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], k = el.getAttribute('data-k');
    if (p.estado === 'Aprobado') { M.renderParams(); return false; }
    p.fechas[k] = el.value; p.editadoPor = M.ME.id; M.persist(); M.renderParams();
    M.toast(el.value ? 'Fecha de consulta del bloque ' + k + ': ' + fdIso(el.value) : 'El bloque ' + k + ' qued\u00f3 sin fecha de consulta: la aprobaci\u00f3n del a\u00f1o se bloquea (RN-PT-02)'); return true;
  };
  ON.rgRec = function (el) {
    var p = M.PARAMS[el.getAttribute('data-ag')], v = String(el.value).split(/[^\d]+/).filter(Boolean).map(Number).filter(function (n) { return n > 0; });
    if (!v.length) { M.toast('Escriba al menos un d\u00eda'); M.renderParams(); return false; }
    v.sort(function (a, b) { return b - a; }); p.recordatorios = v; p.editadoPor = M.ME.id; M.persist(); M.renderParams();
    M.toast('Recordatorios del AG ' + p.ag + ': ' + v.join(', ') + ' d\u00edas antes del vencimiento (RN-PT-24)'); return true;
  };
  var apOrig = ACT.aprobarParams;
  ACT.aprobarParams = function (el) {
    var ag = el.getAttribute('data-ag'), p = M.PARAMS[ag], falt = fechasFaltan(p);
    if (M.ME.rol === 'T-SOC' && falt.length) { M.toast('RN-PT-02: no se aprueba el AG ' + ag + ' sin la fecha de consulta de ' + falt.join(', ')); var s = $('#rg-02-est-' + ag); if (s) { s.scrollIntoView({ block: 'center' }); } return false; }
    return apOrig(el);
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
    ob.CBC.regla = 'RN-PT-15'; ob.CBC.cifra = enc.grupoMultinacional ? 'ingresos consolidados ' + M.num(L.uvt(enc.ingresosConsolidados || 0, enc.ag)) + ' UVT frente a ' + M.num(p.topeCbc) + '; matriz colombiana ' + (enc.matrizColombiana ? 's\u00ed' : 'no') : 'sin grupo multinacional';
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
    if (!rolOk(['T-GER', 'T-SOC'], 'Solo el gerente o la socia cambian el alcance contratado. Usuario actual: ' + M.ME.rolTxt)) { M.refreshFicha(); return false; }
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
    var antes = M.TODAY, disp = avOrig(n), env = 0;
    M.ENCARGOS.forEach(function (e) {
      if (e.presentado || e.borrador || !e.vence || !e.alcance || !(e.alcance.DI || e.alcance.IL)) { return; }
      var p = L.param(e.ag); if (!p) { return; }
      (p.recordatorios || [7, 3, 1]).forEach(function (d) {
        var f = M.addDays(e.vence, -d);
        if (f > antes && f <= M.TODAY) { e.recordatorios = e.recordatorios || {}; if (!e.recordatorios[d]) { e.recordatorios[d] = hoy(); env++; M.log(e, 'Recordatorio ' + d + ' d\u00eda(s) antes del vencimiento del ' + M.fd(e.vence) + ' enviado al equipo y al cliente (simulado; RN-PT-24)'); } }
      });
    });
    M.F.rgRec = env; if (env) { M.persist(); M.toast(env + ' recordatorio(s) de vencimiento enviados (RN-PT-24)'); }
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
      if (ife) { put(ife, '<span class="cal-ev rg-ev" id="rg-ife-' + e.id + '" data-f="' + M.iso(ife) + '" style="color:var(--t-green);background:var(--surface-2)" data-act="openEnc" data-id="' + e.id + '" title="RUT e IFE verificados a m\u00e1s tardar 3 d\u00edas h\u00e1biles antes del vencimiento (RN-PT-23)">RUT/IFE \u00b7 ' + esc(c.nombre) + '</span>'); }
      ((p && p.recordatorios) || [7, 3, 1]).forEach(function (d) { var f = M.addDays(e.vence, -d); put(f, '<span class="cal-ev rg-ev" id="rg-rec-' + e.id + '-' + d + '" data-f="' + M.iso(f) + '" style="color:var(--ink-3);background:var(--surface-2)" data-act="openEnc" data-id="' + e.id + '" title="Recordatorio ' + d + ' d\u00eda(s) antes del vencimiento (RN-PT-24)">Aviso -' + d + ' \u00b7 ' + esc(c.nombre) + '</span>'); });
    });
    var pp = L.param(2025);
    hb.parentNode.insertAdjacentHTML('beforeend', '<span class="pill t-green">RUT/IFE</span><span class="pill t-slate">Aviso</span>');
    var cal = $('#tab-plan .cal'); if (cal) { cal.insertAdjacentHTML('beforeend', '<div class="src-box" id="rg-22" style="margin-top:8px">D\u00eda h\u00e1bil = lunes a viernes sin los festivos del cat\u00e1logo del a\u00f1o (Ley 51 de 1983; RN-PT-22)' + (pp ? ': ' + pp.festivos.length + ' festivos de ' + pp.festAnio + ' cargados como par\u00e1metro del AG 2025' : '') + '. El hito RUT/IFE va 3 d\u00edas h\u00e1biles antes del vencimiento (RN-PT-23; Res. 227 art. 1.6.4.10) y los avisos ' + (pp ? pp.recordatorios.join(', ') : '7, 3, 1') + ' d\u00edas antes (RN-PT-24).</div>'); }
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
    var x = '<div class="fx"><div class="fld"><label>Matriz \u00faltima del grupo</label><input class="in" id="rg-33-ultima" data-on="change:rgGrupo" data-f="ultima" value="' + esc(g.ultima) + '" placeholder="Obligatoria"></div><div class="fld"><label>Matriz directa (controlante inmediata)</label><input class="in" id="rg-33-directa" data-on="change:rgGrupo" data-f="directa" value="' + esc(g.directa) + '" placeholder="Obligatoria"></div><div class="fld"><label>Documento soporte</label>' + (g.soporte ? '<div style="font-size:12.5px;padding-top:6px">' + I('file') + ' ' + esc(g.soporte) + '</div>' : '<button class="btn btn-sm" data-act="rgGrupoDoc" id="rg-33-doc">' + I('upload') + 'Adjuntar organigrama o certificado</button>') + '</div></div>';
    return secHtml('rg-33', 'building', 'Grupo multinacional: matriz \u00faltima y directa con soporte (RN-PT-33)', x + '<div class="src-box">Sin estas tres cosas el socio no puede aprobar la compuerta C-AM del informe maestro (RF-CLI-05). El F6 del cliente es la fuente habitual.</div>', falt.length ? pill('t-rose', 'Falta: ' + falt.join(', ') + ' \u00b7 bloquea C-AM', 'rg-33-est') : pill('t-green', 'Identificadas con soporte', 'rg-33-est'));
  }
  ON.rgGrupo = function (el) { var e = F.e, f = el.getAttribute('data-f'); e.grupoDoc = e.grupoDoc || {}; e.grupoDoc[f] = el.value.trim(); M.log(e, 'Grupo: ' + (f === 'ultima' ? 'matriz \u00faltima' : 'matriz directa') + ' = ' + el.value.trim() + ' (RN-PT-33)'); M.refreshFicha(); return true; };
  ACT.rgGrupoDoc = function () {
    var e = F.e, r = M.subir(e, 'F6', 'organigrama'); if (!r || !r.nombre) { if (r && r.toast) { M.toast(r.toast); } return false; }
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
  var HDC_DEF = { ingresos: 'Ingresos operacionales', costos: 'Costos y gastos de la parte analizada', patrimonio: 'Patrimonio bruto', egresosVinc: 'Egresos con vinculados (EEFF)' };
  function valorEnc(e, k) { return k === 'egresosVinc' ? ((e.eeff || {}).egresosVinc || 0) : k === 'costos' ? (e.costosParte || 0) : (e[k] || 0); }
  function ponerEnc(e, k, v) { if (k === 'egresosVinc') { e.eeff = e.eeff || {}; e.eeff.egresosVinc = v; } else if (k === 'costos') { e.costosParte = v; } else { e[k] = v; } }
  function hdcDe(e) {
    e.hdc = e.hdc || {};
    Object.keys(HDC_DEF).forEach(function (k) { var x = e.hdc[k] = e.hdc[k] || { fuente: 'MAT hoja 10 / EEFF del expediente', conf: 100, estado: 'Validada' }; if (x.estado === 'Validada') { x.v = valorEnc(e, k); } });
    return e.hdc;
  }
  function htmlHdc(e) {
    var d = hdcDe(e), band = Object.keys(d).filter(function (k) { return d[k].ocr; });
    var x = '<table class="dt rg-tbl"><thead><tr><th>Cifra</th><th class="num">Valor en uso</th><th>Fuente</th><th class="num">Confianza</th><th>Estado</th></tr></thead><tbody>' + Object.keys(HDC_DEF).map(function (k) {
      var c = d[k];
      return '<tr data-k="' + k + '"><td class="ro">' + HDC_DEF[k] + '</td><td class="num">' + (k === 'egresosVinc' ? '<input class="in" id="rg-hdc-egresos" data-on="change:rgHdc" data-k="egresosVinc" value="' + c.v + '" style="text-align:right;width:150px">' : '<span class="ro">' + M.money(c.v) + '</span>') + '</td><td class="ro" style="font-size:11.5px">' + esc(c.fuente) + '</td><td class="ro num">' + c.conf + ' %</td><td class="ro">' + (c.ocr ? pill('t-amber', 'En validaci\u00f3n humana', 'rg-45-est-' + k) : pill('t-green', c.estado, 'rg-45-est-' + k)) + '</td></tr>';
    }).join('') + '</tbody></table>';
    if (band.length) { x += '<div class="note amber" id="rg-45-bandeja" style="margin-top:10px">' + I('alert') + '<div><b>Bandeja de validaci\u00f3n humana (RN-PT-45).</b> Lecturas con confianza baja: no entran a la HDC hasta que una persona las valide.' + band.map(function (k) { var c = d[k]; return '<div class="obl-row" style="margin-top:6px"><span>' + HDC_DEF[k] + ': le\u00eddo <b>' + M.money(c.ocr.v) + '</b> con confianza ' + c.ocr.conf + ' % (' + esc(c.ocr.donde) + '). Valor en uso: ' + M.money(c.v) + '</span><span class="sp"></span><button class="btn btn-sm btn-primary" data-act="rgOcrOk" data-k="' + k + '" id="rg-45-ok">' + I('check') + 'Validar y usar</button><button class="btn btn-sm" data-act="rgOcrNo" data-k="' + k + '" id="rg-45-no">Descartar</button></div>'; }).join('') + '</div></div>'; }
    x += '<div class="src-box">RN-PT-80: la matriz (cuadre V2), el rango y el documento leen las cifras solo de esta hoja. La MAT del cliente y el OCR la alimentan; la firma la valida o corrige.</div>';
    return secHtml('rg-hdc', 'db', 'Hoja de datos consolidada (HDC) \u00b7 RN-PT-80', x, '<button class="btn btn-sm" data-act="rgOcr" id="rg-45-ocr">' + I('sparkles') + 'Leer los EEFF con OCR (simulado)</button>');
  }
  ACT.rgOcr = function () {
    var e = F.e, d = hdcDe(e);
    if (d.patrimonio.ocr) { M.toast('Ya hay una lectura en la bandeja de validaci\u00f3n'); return false; }
    d.ingresos.fuente = 'OCR de los EEFF (confianza 97 %), coincide con la MAT'; d.ingresos.conf = 97;
    d.costos.fuente = 'OCR de los EEFF (confianza 94 %), coincide con la MAT'; d.costos.conf = 94;
    d.patrimonio.ocr = { v: Math.round(valorEnc(e, 'patrimonio') * 1.03 / 1000000) * 1000000, conf: 62, donde: 'p\u00e1gina 3, rengl\u00f3n "patrimonio neto"; la tabla est\u00e1 escaneada en diagonal' };
    M.log(e, 'OCR de eeff-2025-firmados.pdf: 3 cifras le\u00eddas. Ingresos y costos con confianza alta entran a la HDC; el patrimonio (62 %) va a la bandeja de validaci\u00f3n humana y no se usa (RN-PT-45)');
    M.refreshFicha(); M.toast('OCR (simulado): 2 cifras validadas y 1 en la bandeja de validaci\u00f3n humana (RN-PT-45)'); return true;
  };
  ACT.rgOcrOk = function (el) {
    var e = F.e, k = el.getAttribute('data-k'), c = hdcDe(e)[k]; if (!c || !c.ocr) { return false; }
    c.v = c.ocr.v; c.conf = c.ocr.conf; c.fuente = 'OCR validado por ' + M.ME.nombre + ' el ' + M.fd(M.TODAY); c.estado = 'Validada'; delete c.ocr; ponerEnc(e, k, c.v);
    M.log(e, HDC_DEF[k] + ' validado por persona: ' + M.money(c.v) + ' entra a la HDC y lo usan la sujeci\u00f3n, la matriz y el documento (RN-PT-45, RN-PT-80)');
    M.refreshFicha(); M.toast(HDC_DEF[k] + ' validado: ' + M.money(c.v) + ' ya est\u00e1 en la HDC'); return true;
  };
  ACT.rgOcrNo = function (el) { var e = F.e, k = el.getAttribute('data-k'), c = hdcDe(e)[k]; if (!c || !c.ocr) { return false; } M.log(e, 'Lectura OCR de ' + HDC_DEF[k] + ' (' + M.money(c.ocr.v) + ', ' + c.ocr.conf + ' %) descartada por ' + M.ME.nombre + '; sigue el valor validado (RN-PT-45)'); delete c.ocr; M.refreshFicha(); M.toast('Lectura descartada: sigue el valor validado'); return true; };
  ON.rgHdc = function (el) {
    var e = F.e, k = el.getAttribute('data-k'), v = Number(String(el.value).replace(/[^\d]/g, '')) || 0, c = hdcDe(e)[k];
    c.v = v; c.fuente = 'Corregida por ' + M.ME.nombre + ' el ' + M.fd(M.TODAY); c.conf = 100; c.estado = 'Validada'; ponerEnc(e, k, v);
    M.log(e, 'HDC: ' + HDC_DEF[k] + ' = ' + M.money(v) + ' corregida por ' + M.ME.nombre + '; la matriz (V2), el rango y el documento leen de la HDC (RN-PT-80)');
    if (F.e.doc) { F.e.doc.verificado = false; } M.refreshFicha(); M.toast('HDC actualizada: ' + HDC_DEF[k] + ' = ' + M.money(v)); return true;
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

  /* =================== RN-PT-52: conducta efectiva frente al contrato =================== */
  var COND = [['ok', 'Coincide con el contrato'], ['fun', 'Difiere: la compa\u00f1\u00eda asume funciones que el contrato no prev\u00e9'], ['rie', 'Difiere: la contraparte asume un riesgo que el contrato le da a la compa\u00f1\u00eda'], ['pre', 'Difiere: el precio se fija distinto a la cl\u00e1usula del contrato']];
  function condTxt(k) { return (COND.filter(function (c) { return c[0] === k; })[0] || COND[0])[1]; }
  function divergen(e) { var cd = e.conducta || {}; return (e.operaciones || []).filter(function (o) { return cd[o.id] && cd[o.id] !== 'ok'; }); }
  function html52(e) {
    var cd = e.conducta || {}, dv = divergen(e);
    var rows = (e.operaciones || []).filter(function (o) { return !L.esPrestamo(o.tipo); }).map(function (o) {
      var k = cd[o.id] || '';
      return '<tr data-oid="' + o.id + '"><td class="ro">' + esc(L.tipoTxt(o.tipo)) + ' con ' + esc(nombreVinc(e, o)) + '</td><td class="ro" style="font-size:11.5px">Contrato: ' + esc(L.tipoTxt(o.tipo)) + ', precio por ' + (o.metodo || '\u2014') + '</td><td><select class="in" data-on="change:rgCond" data-oid="' + o.id + '"><option value="">\u2014 sin revisar</option>' + COND.map(function (c) { return '<option value="' + c[0] + '"' + (c[0] === k ? ' selected' : '') + '>' + c[1] + '</option>'; }).join('') + '</select></td><td class="ro">' + (!k ? pill('t-slate', 'Sin revisar') : k === 'ok' ? pill('t-green', 'Coincide') : pill('t-rose', 'Divergencia: el 3.1 lleva [[validaci\u00f3n]]', 'rg-52-div-' + o.id)) + '</td></tr>';
    }).join('');
    return secHtml('rg-52', 'scale', 'Conducta efectiva frente al contrato (RN-PT-52)', '<table class="dt rg-tbl"><thead><tr><th>Operaci\u00f3n</th><th>Lo que dice el contrato</th><th>Conducta observada (F1, F2, entrevistas)</th><th>Estado</th></tr></thead><tbody>' + rows + '</tbody></table><div class="src-box">La conducta efectiva prevalece sobre el contrato (OCDE 1.45). Cada divergencia entra al borrador del 3.1 como [[validaci\u00f3n]] para que el documentador la resuelva con su fuente.</div>', dv.length ? pill('t-rose', dv.length + ' divergencia(s)', 'rg-52-est') : pill('t-green', 'Sin divergencias', 'rg-52-est'));
  }
  ON.rgCond = function (el) {
    var e = F.e, oid = el.getAttribute('data-oid'), o = (e.operaciones || []).filter(function (q) { return q.id === oid; })[0]; e.conducta = e.conducta || {}; e.conducta[oid] = el.value;
    if (o) { M.log(e, 'Conducta efectiva de ' + L.tipoTxt(o.tipo) + ' con ' + nombreVinc(e, o) + ': ' + (el.value ? condTxt(el.value) : 'sin revisar') + (el.value && el.value !== 'ok' ? '. Divergencia: pasa al 3.1 como [[validaci\u00f3n]] (RN-PT-52)' : '')); }
    M.refreshFicha(); return true;
  };
  function marcarConducta(e, c) {
    var s = e.doc && e.doc.nodos[c]; if (!s || !s.texto || s.texto.indexOf('RN-PT-52') >= 0) { return false; }
    var dv = divergen(e); if (!dv.length) { return false; }
    s.texto += dv.map(function (o) { return ' [[validacion: la conducta efectiva difiere del contrato en ' + L.tipoTxt(o.tipo) + ' con ' + nombreVinc(e, o) + ' (' + condTxt(e.conducta[o.id]).replace(/^Difiere: /, '') + '); documentar con su fuente (RN-PT-52)]]'; }).join('');
    e.doc.verificado = false; M.log(e, 'El ' + c + ' lleva ' + dv.length + ' marca(s) [[validaci\u00f3n]] por divergencia entre contrato y conducta (RN-PT-52)'); return true;
  }

  /* =================== RN-PT-74 y RN-PT-52 en la redaccion =================== */
  var genOrig = ACT.ndGen;
  ACT.ndGen = function (el) {
    var e = F.e, c = el.getAttribute('data-node');
    if (c === '3.1') {
      var pend = jncPend(e).filter(function (x) { return x.falta.length; });
      if (pend.length) { M.toast('RN-PT-74: el 3.1 no se redacta; falta de ' + pend[0].v.nombre + ' (JNC): ' + pend[0].falta.join(', ')); M.log(e, 'Redacci\u00f3n del 3.1 bloqueada: pagos a ' + pend[0].v.nombre + ' (JNC) sin ' + pend[0].falta.join(', ') + ' (RN-PT-74)'); M.persist(); return false; }
    }
    var r = genOrig(el);
    if (r && (c === '3.1' || c === '2.5') && marcarConducta(e, c)) { M.refreshFicha(); }
    return r;
  };
  var gaOrig = ACT.docGenAll;
  ACT.docGenAll = function () {
    var e = F.e, pend = jncPend(e).filter(function (x) { return x.falta.length; }), s31 = e.doc && e.doc.nodos['3.1'], antes = s31 ? s31.estado : null;
    var r = gaOrig();
    if (s31 && pend.length && antes !== 'Borrador IA' && s31.estado === 'Borrador IA') { s31.estado = antes; s31.texto = ''; M.log(e, 'El 3.1 no se redacta: pagos a ' + pend[0].v.nombre + ' (JNC) sin ' + pend[0].falta.join(', ') + ' (RN-PT-74)'); M.toast('RN-PT-74: el 3.1 queda pendiente; falta documentar a ' + pend[0].v.nombre + ' (JNC)'); }
    var mk = false; ['3.1', '2.5'].forEach(function (c) { if (e.doc && e.doc.nodos[c] && e.doc.nodos[c].estado === 'Borrador IA' && marcarConducta(e, c)) { mk = true; } });
    if (mk || (s31 && pend.length)) { M.refreshFicha(); }
    return r;
  };

  /* =================== RN-PT-60: la IA sugiere, la persona decide =================== */
  ACT.rgIaSug = function () {
    var e = F.e, o = M.opPrincipal(e), met = (o && o.metodo) || 'TU', pli = (o && o.pli) || 'MCG';
    e.fc3 = e.fc3 || { metodo: M.metodoIL(e), pli: M.pliIL(e), just: e.justMetodo || '', descarte: JSON.parse(JSON.stringify(e.descarte || {})) };
    e.fc3.iaSug = { metodo: met, pli: pli, txt: 'Revisi\u00f3n de la IA (simulada): lo que ya est\u00e1 elegido en la matriz, ' + met + ' (' + L.METODOS[met] + ')' + (met === 'PC' ? '' : ' con ' + pli) + ', no contradice los hechos del expediente (la parte analizada es la compa\u00f1\u00eda colombiana con funciones de rutina). La IA no propone otro m\u00e9todo ni decide: es solo consulta y no cambia los selectores. M\u00e9todo, parte analizada e indicador los decide una persona en el F-C3 (RN-PT-60; ERS 6.9.1).' };
    e.aiUsageLog = e.aiUsageLog || []; e.aiUsageLog.push({ f: hoy(), u: M.ME.id, nodo: 'F-C3', res: 'Revisi\u00f3n consultiva', tokens: 600 });
    M.log(e, 'La IA sugiri\u00f3 ' + met + (met === 'PC' ? '' : ' con ' + pli) + ' en el F-C3; registrado como consulta, sin cambiar la decisi\u00f3n (RN-PT-60)');
    M.refreshFicha(); M.toast('Revisi\u00f3n registrada: la IA no decide; la decisi\u00f3n es de la persona (RN-PT-60)'); return true;
  };
  var fcOrig = ACT.fc3Save;
  ACT.fc3Save = function () { var e = F.e, r = fcOrig(); if (r) { M.log(e, 'F-C3: m\u00e9todo ' + e.metodoIL + (e.metodoIL === 'PC' ? '' : ' e indicador ' + e.pliIL) + ' decididos por ' + M.ME.nombre + ' (persona), no por la IA (RN-PT-60)'); M.persist(); } return r; };

  /* =================== RN-PT-50: lista de chequeo R1125-01 a 15 =================== */
  function tipoN(o) { return +o.tipo; }
  function r1125(e) {
    var ops = e.operaciones || [], vm = L.validarMatriz(e), out = [];
    function add(n, txt, estado, det) { out.push({ cod: 'R1125-' + n, txt: txt, estado: estado, det: det || '' }); }
    function has(cod) { return vm.filter(function (x) { return x.cod === cod; }); }
    var x61 = ops.filter(function (o) { return tipoN(o) >= 61 && tipoN(o) <= 63; }), sinNat = x61.filter(function (o) { return !o.nat; });
    add('01', 'Tipos 61 a 63 con naturaleza de la operaci\u00f3n (casilla 89) y sin casillas 66 a 88', !x61.length ? 'No aplica' : sinNat.length ? 'Incumple' : 'Cumple', !x61.length ? 'No hay tipos 61 a 63' : sinNat.length ? 'Fila(s) ' + sinNat.map(function (o) { return ops.indexOf(o) + 2; }).join(', ') + ' sin la naturaleza de la operaci\u00f3n' : '');
    add('02', 'Naturaleza de la operaci\u00f3n solo en tipos 61 a 63', ops.some(function (o) { return o.nat && !(tipoN(o) >= 61 && tipoN(o) <= 63); }) ? 'Incumple' : 'Cumple');
    var eg = ops.filter(function (o) { return tipoN(o) >= 30 && tipoN(o) <= 58; });
    add('03', 'Egresos (30 a 58) con costo deducible en renta (casilla 66)', eg.length ? 'Cumple' : 'No aplica', eg.length ? eg.length + ' egreso(s) marcados deducibles' : 'Sin egresos');
    add('04', 'Egreso no deducible sin datos en 67 a 86', 'No aplica', 'No hay egresos no deducibles');
    var pr = ops.filter(function (o) { return L.esPrestamo(o.tipo); });
    add('05', 'Pr\u00e9stamos (13 y 42) con principal, saldo y tasa en 71 a 74', !pr.length ? 'No aplica' : has('R1125-05').length ? 'Incumple' : 'Cumple', has('R1125-05').map(function (x) { return x.celda + ' ' + x.txt; }).join(' '));
    add('06', 'Con PC el indicador (PLI) va vac\u00edo (RN-PT-64)', has('R1125-06').length ? 'Incumple' : 'Cumple', has('R1125-06').map(function (x) { return x.celda; }).join(', '));
    add('07', 'Con PR, CA o TU el indicador es obligatorio (RN-PT-64)', has('R1125-07').length ? 'Incumple' : 'Cumple', has('R1125-07').map(function (x) { return x.celda; }).join(', '));
    add('08', 'Sin ajustes de comparabilidad, 73 y 74 iguales a 71 y 72', 'No aplica', 'La matriz no captura ajustes de comparabilidad');
    add('09', 'Valor acordado (vaco) excluye el rango (78 a 84)', 'No aplica', 'No se declara valor acordado');
    var r = L.rango((e.comparables || []).filter(function (c) { return c.estado === 'Aceptado'; }).map(function (c) { return c.valor; }));
    var aj = r && e.pliParte != null && e.ventasParte ? L.ajuste(r, e.pliParte, e.ventasParte, e.costosParte) : null;
    add('10', 'Resultado fuera del rango lleva ajuste a la mediana (casilla 86)', !aj ? 'No aplica' : 'Cumple', !aj ? 'Sin rango o sin indicador de la parte analizada' : aj.dentro ? 'Dentro del rango: sin ajuste' : 'Ajuste de ' + M.money(aj.ajuste) + ' a la mediana');
    var sinId = (e.vinculados || []).filter(function (v) { return !v.taxId && ops.some(function (o) { return o.vinculadoId === v.id; }); });
    add('11', 'Vinculado sin identificaci\u00f3n fiscal usa la serie 444444001 en adelante (tdoc 43)', sinId.length ? 'Incumple' : 'No aplica', sinId.length ? sinId.map(function (v) { return v.nombre; }).join(', ') + ' sin Tax ID: no se asigna la serie (RN-PT-31)' : 'Todos los vinculados con operaciones tienen Tax ID');
    var zf = (e.vinculados || []).filter(function (v) { return +v.tipoVinc === 6; }), zfMal = zf.filter(function (v) { return !/^Colombia/.test(v.pais); });
    add('12', 'Vinculado de zona franca (tipvinc 6) con documento 31 y pa\u00eds Colombia', !zf.length ? 'No aplica' : zfMal.length ? 'Incumple' : 'Cumple', zfMal.length ? zfMal.map(function (v) { return v.nombre + ' en ' + v.pais; }).join(', ') : zf.length ? zf.length + ' vinculado(s) de zona franca en Colombia' : 'Sin vinculados de zona franca');
    var bajo = ((e.suj && e.suj.tipos) || []).filter(function (t) { return !t.documenta; });
    add('13', 'Tipos bajo el umbral con 69 a 86 vac\u00edos, sin error', 'Cumple', bajo.length + ' tipo(s) bajo el tope se declaran sin m\u00e9todo ni rango');
    add('14', 'Totales de las casillas 27 a 33 iguales a las sumas de la hoja 2', 'Cumple', 'Calculados de la matriz');
    var cj = e.doc && e.doc.nodos && e.doc.nodos['3.2'] && e.doc.nodos['3.2'].met ? M.cotejo(e) : null;
    add('15', 'Cotejo del informe local con la DI: m\u00e9todo e indicador iguales', cj === null ? 'No aplica' : cj.length ? 'Revisar' : 'Cumple', cj === null ? 'El informe a\u00fan no tiene el 3.2 redactado' : cj.length ? cj.map(function (x) { return 'fila ' + x.fila + ' ' + x.campo + ': DI ' + x.di + ' / IL ' + x.al; }).join('; ') : 'Sin diferencias');
    return out;
  }
  function html50(e) {
    var rs = r1125(e), inc = rs.filter(function (x) { return x.estado === 'Incumple'; });
    var rows = rs.map(function (x) { return '<div class="obl-row" data-r="' + x.cod.slice(6) + '">' + pill(x.estado === 'Incumple' ? 't-rose' : x.estado === 'Revisar' ? 't-amber' : x.estado === 'Cumple' ? 't-green' : 't-slate', x.estado) + '<span class="code">' + x.cod + '</span><span>' + esc(x.txt) + (x.det ? ' <span class="muted">' + esc(x.det) + '</span>' : '') + '</span></div>'; }).join('');
    return secHtml('rg-50', 'checks', 'Lista de chequeo del formato 1125: R1125-01 a 15 (RN-PT-50)', rows + '<div class="src-box">Nota 05 del requerimiento. Una regla que incumple bloquea el paquete DI; "No aplica" dice por qu\u00e9 no hay dato que probar.</div>', inc.length ? pill('t-rose', inc.length + ' incumple \u00b7 bloquea el paquete', 'rg-50-est') : pill('t-green', 'Sin incumplimientos', 'rg-50-est'));
  }
  var pqOrig = ACT.fPaquete;
  ACT.fPaquete = function () {
    var e = F.e, inc = r1125(e).filter(function (x) { return x.estado === 'Incumple'; });
    if (inc.length) { M.toast('El paquete 1125 no se genera: ' + inc.map(function (x) { return x.cod; }).join(', ') + ' incumple (RN-PT-50)'); F.tab = 'matriz'; M.refreshFicha(); var s = $('#rg-50'); if (s) { s.scrollIntoView({ block: 'center' }); } return false; }
    return pqOrig();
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

  /* =================== RN-PT-43: antimalware =================== */
  ACT.rgMalware = function (el) {
    var e = F.e, fk = M.formCur(), k = el.getAttribute('data-k'); if (!fk) { return false; }
    var r = expAdd(e, 'certificado-existencia.zip', '0,9 MB', ['RN-PT-43: el antimalware detect\u00f3 una firma de prueba (EICAR); archivo en cuarentena, no es soporte del expediente'], 'CUARENTENA'); if (!r) { return false; }
    e.forms[fk].rg43 = e.forms[fk].rg43 || {}; e.forms[fk].rg43[k] = r.nombre;
    M.log(e, 'Archivo ' + r.nombre + ' rechazado por el antimalware: cuarentena ' + r.ri + ', aviso al cliente; el campo sigue vac\u00edo (RN-PT-43)'); M.persist();
    M.renderFichaBody(); M.toast('El archivo fue puesto en cuarentena por el antimalware: no qued\u00f3 como soporte'); return true;
  };
  var exOrig = M.expedienteHtml;
  M.expedienteHtml = function (e) {
    var html = exOrig(e);
    (e.expediente || []).forEach(function (r) { if (r.mal && r.mal !== 'OK') { html = html.replace('<div class="obl-row" data-ri="' + r.ri + '"><span class="pill t-blue">' + r.ri + '</span>', '<div class="obl-row" data-ri="' + r.ri + '"><span class="pill t-rose" id="rg-43-exp">' + esc(r.mal) + '</span><span class="pill t-blue">' + r.ri + '</span>'); } });
    return html;
  };

  /* =================== RN-PT-89: marca de agua BORRADOR y vista previa =================== */
  ACT.rgPreview = function () {
    var e = F.e; if (!e.alcance.IL) { return false; }
    M.docSync(e); var d = e.doc, ns = M.docNodos(e), pub = !!d.pub, est = M.docEstado(e);
    var cuerpo = ns.map(function (n) { var s = d.nodos[n.c] || {}; return '<h5 style="margin:10px 0 4px">' + esc(n.t) + ' ' + pill(s.estado === 'Aprobado' ? 't-green' : 't-amber', s.estado || 'Pendiente') + '</h5><p style="margin:0;font-size:13px;line-height:1.5">' + (s.texto ? esc(s.texto) : '<i class="muted">Sin redactar.</i>') + '</p>'; }).join('');
    M.modal('<div class="modal-head"><div><h3>' + I('file') + 'Informe local ' + esc(e.codigo) + ' \u00b7 vista previa</h3><p>' + (pub ? 'Versi\u00f3n ' + d.pub.v + ' publicada el ' + fdIso(d.pub.f) + ' por ' + esc(M.user(d.pub.por).nombre) + ': inmutable, SHA-256 ' + d.pub.sha.slice(0, 16) + '\u2026 Sin marca de agua.' : 'Estado ' + est + ': todo lo no aprobado sale con la marca de agua BORRADOR en cada p\u00e1gina (RN-PT-89).') + '</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body" id="rg-89-modal"><div class="' + (pub ? 'rg-pub' : 'rg-wm') + '" id="' + (pub ? 'rg-89-pub' : 'rg-89-wm') + '">' + (pub ? '<div class="note blue" style="margin-bottom:8px">Versi\u00f3n ' + d.pub.v + ' \u00b7 publicada \u00b7 inmutable</div>' : '') + cuerpo + '</div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cerrar</button></div>');
    return true;
  };

  /* =================== RN-PT-90: cobertura legal numeral por numeral =================== */
  var NUMS = [['IL-0', 'Resumen ejecutivo', 'RE'], ['IL-1.1', 'Estructura organizacional y del grupo', '2.1'], ['IL-1.2', 'Actividad y estrategia de negocio', '2.2'], ['IL-1.3', 'Competidores', '2.2'], ['IL-1.4', 'Contratos con vinculados', 'A'], ['IL-1.5', 'Funciones', '2.5'], ['IL-1.6', 'Activos', '2.5'], ['IL-1.7', 'Riesgos', '2.5'], ['IL-1.8', 'Coberturas', '2.8'], ['IL-1.9', 'Compensaciones y reestructuraciones', '2.5'], ['IL-1.10', 'Otra informaci\u00f3n de la compa\u00f1\u00eda', '2.5'],
    ['IL-2.1', 'Sector', '2.2'], ['IL-2.2', 'Tama\u00f1o del mercado', '2.2'], ['IL-2.3', 'Participaci\u00f3n de mercado', '2.2'], ['IL-2.4', 'Productos sustitutos', '2.2'], ['IL-2.5', 'Regulaci\u00f3n', '2.2'],
    ['IL-3.1', 'Operaciones con vinculados', '3.1'], ['IL-3.2', 'M\u00e9todo m\u00e1s apropiado', '3.2'], ['IL-3.3', 'Parte analizada', '3.2'], ['IL-3.4', 'Comparables', '3.10'], ['IL-3.5', 'Comparables internos', '3.10'], ['IL-3.6', 'Actividad de los comparables', '3.10'], ['IL-3.7', 'Estados financieros de los comparables', '3.10'], ['IL-3.8', 'Ajustes de comparabilidad', '3.10'], ['IL-3.9', 'M\u00e1rgenes', '3.10'], ['IL-3.10', 'Rango', '3.10'], ['IL-3.11', 'Conclusi\u00f3n', '4'], ['IL-3.12', 'Anexos', 'A'], ['IL-3.13', 'Pol\u00edticas globales de PT', '2.1'], ['IL-3.14', 'Otra informaci\u00f3n', '4']];
  function cobertura(e) {
    var ns = M.docNodos(e), d = e.doc || { nodos: {} }, cb = e.cobertura || {};
    return NUMS.map(function (x) { var n = ns.filter(function (q) { return q.c === x[2]; })[0], na = cb[x[0]]; return { num: x[0], t: x[1], c: x[2], nodo: n, na: na, estado: n ? 'Cubierto' : na ? 'No aplica' : 'Sin cubrir', nest: n && d.nodos[n.c] ? d.nodos[n.c].estado : '' }; });
  }
  function html90(e) {
    var cb = cobertura(e), sc = cb.filter(function (x) { return x.estado === 'Sin cubrir'; }), na = cb.filter(function (x) { return x.estado === 'No aplica'; }), pub = !!(e.doc && e.doc.pub);
    var rows = cb.map(function (x) { return '<div class="obl-row" data-num="' + x.num + '" style="padding:3px 0"><span class="code" style="min-width:58px">' + x.num + '</span><span style="flex:1;font-size:12px">' + esc(x.t) + '</span>' + (x.estado === 'Cubierto' ? pill('t-green', 'Nodo ' + x.c + (x.nest ? ' \u00b7 ' + esc(x.nest) : '')) : x.estado === 'No aplica' ? pill('t-slate', 'No aplica: ' + esc(x.na.motivo)) : pill('t-rose', 'Sin cubrir') + (firma() && !pub ? ' <button class="btn btn-sm" data-act="rgNa" data-num="' + x.num + '" id="rg-90-na-' + x.num.replace(/\./g, '-') + '">No aplica\u2026</button>' : '')) + '</div>'; }).join('');
    return secHtml('rg-90', 'shield', 'Cobertura legal del informe local: 30 numerales del DUR 1.2.2.2.1.1 a 1.2.2.2.1.5 (RN-PT-90)', '<div style="columns:2;column-gap:14px">' + rows + '</div><div class="src-box">Cada numeral IL-x tiene un nodo de la biblioteca v' + M.bibVerDe(e) + ' que lo cubre o un "No aplica" con motivo. Un numeral sin cubrir impide que el documento pase a Candidato.</div>', (sc.length ? pill('t-rose', sc.length + ' sin cubrir \u00b7 bloquea Candidato', 'rg-90-est') : pill('t-green', (cb.length - na.length) + ' cubiertos' + (na.length ? ' \u00b7 ' + na.length + ' no aplica' : ''), 'rg-90-est')));
  }
  ACT.rgNa = function (el) {
    var e = F.e, num = el.getAttribute('data-num'), x = cobertura(e).filter(function (q) { return q.num === num; })[0]; if (!x) { return false; }
    M.promptModal('No aplica: ' + num + ' ' + x.t, 'Motivo (queda en la bit\u00e1cora y en el informe)', 'La compa\u00f1\u00eda no tiene ' + x.t.toLowerCase() + ' con vinculados en el AG ' + e.ag, function (m) {
      e.cobertura = e.cobertura || {}; e.cobertura[num] = { na: true, motivo: m, por: M.ME.id, f: hoy() };
      M.log(e, 'Cobertura legal: ' + num + ' ' + x.t + ' marcado No aplica por ' + M.ME.nombre + ': ' + m + ' (RN-PT-90)'); M.refreshFicha(); M.toast(num + ' queda como No aplica con motivo');
    });
    return true;
  };
  var dvOrig = ACT.docVerif;
  ACT.docVerif = function () {
    var e = F.e, sc = cobertura(e).filter(function (x) { return x.estado === 'Sin cubrir'; });
    if (sc.length) { M.toast('RN-PT-90: ' + sc.length + ' numeral(es) sin cubrir (' + sc.map(function (x) { return x.num; }).join(', ') + '); marque No aplica con motivo o agregue el nodo. No pasa a Candidato'); M.log(e, 'Verificaci\u00f3n cruzada detenida: cobertura legal incompleta, ' + sc.map(function (x) { return x.num + ' ' + x.t; }).join('; ') + ' (RN-PT-90)'); M.persist(); return false; }
    var r = dvOrig();
    if (r) { var cb = cobertura(e), na = cb.filter(function (x) { return x.estado === 'No aplica'; }); M.log(e, 'Cobertura legal verificada: ' + cb.length + ' numerales, ' + (cb.length - na.length) + ' cubiertos por nodos de la biblioteca v' + M.bibVerDe(e) + (na.length ? ', ' + na.length + ' No aplica con motivo' : '') + ' (RN-PT-90)'); M.persist(); }
    return r;
  };

  /* =================== RN-PT-94: cita en la mejora continua =================== */
  var bibOrig = M.renderBib;
  M.renderBib = function () { bibOrig(); M.$$('#mejora span').forEach(function (s) { if (s.textContent.indexOf('Alerta: el mismo hallazgo') === 0 && s.textContent.indexOf('RN-PT-94') < 0) { s.insertAdjacentHTML('beforeend', ' (RN-PT-94)'); } }); };

  /* =================== RN-PT-99: copiar la configuracion de un encargo =================== */
  ACT.rgCopiar = function () {
    var e = F.e; if (!rolOk(['T-GER', 'T-SOC'], 'Solo el gerente o la socia copian un encargo. Usuario actual: ' + M.ME.rolTxt)) { return false; }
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
    if ((e.alcance.DI || e.alcance.IL) && !e.presentado && e.vence && p) {
      var rec = e.recordatorios || {};
      var x24 = '<div class="sec full" id="rg-24"><div class="sec-h">' + I('bell') + '<h5>Recordatorios del vencimiento del ' + M.fd(e.vence) + ' (RN-PT-24)</h5></div><div style="display:flex;gap:8px;flex-wrap:wrap">' + (p.recordatorios || [7, 3, 1]).map(function (d) { var f = M.addDays(e.vence, -d); return '<div class="obl-row" style="flex:1;min-width:200px" data-d="' + d + '"><span><b>' + d + ' d\u00eda(s) antes</b> \u00b7 ' + M.fd(f) + '</span><span class="sp"></span>' + (rec[d] ? pill('t-green', 'Enviado el ' + fdIso(rec[d]), 'rg-24-ok-' + d) : f <= M.TODAY ? pill('t-slate', 'Fecha pasada sin worker') : pill('t-amber', 'Pendiente')) + '</div>'; }).join('') + '</div><div class="src-box">D\u00edas configurados como par\u00e1metro del AG ' + e.ag + '. El worker diario los env\u00eda al equipo y al cliente (RF-NOT).</div></div>';
      $('#rg-17').insertAdjacentHTML('afterend', x24);
    }
  }
  function injVinc(e) {
    var p = L.param(e.ag), note = $('#f-body .note'); if (!note) { return; }
    var inner = note.querySelector('div'); if (inner && p && !$('#rg-18')) { inner.insertAdjacentHTML('beforeend', ' <span id="rg-18">Lista JNC del AG ' + e.ag + ': ' + p.jnc.length + ' jurisdicciones (par\u00e1metro ' + esc(p.estado) + '); la marca aplica topes y sanciones JNC (RN-PT-18; D. 1496/2024).</span>'); }
    M.$$('#f-body .flag-jnc').forEach(function (f) { f.title = 'JNC seg\u00fan la lista del AG ' + e.ag + ' (par\u00e1metro): topes y sanciones JNC (RN-PT-18; ET 260-7, D. 1496/2024)'; });
    note.insertAdjacentHTML('afterend', (e.grupoMultinacional ? html33(e) : '') + html74(e) + html32(e));
  }
  function injMatriz(e) { var mv = $('#mtx-val'); if (!mv) { return; } mv.insertAdjacentHTML('beforebegin', htmlHdc(e)); mv.insertAdjacentHTML('afterend', html50(e)); }
  function injAnalisis(e) {
    if (!e.alcance.IL) { return; }
    var sug = $('#fc3-sug');
    if (sug && !$('#rg-60-ia')) {
      sug.insertAdjacentHTML('beforebegin', '<button class="btn btn-sm" data-act="rgIaSug" id="rg-60-ia">' + I('sparkles') + 'Pedir a la IA que revise la elecci\u00f3n (solo consulta)</button>');
      if (e.fc3 && e.fc3.iaSug) { sug.parentNode.insertAdjacentHTML('beforebegin', '<div class="note" id="rg-60-sug" style="margin-top:8px;background:var(--t-violet-bg)">' + I('sparkles') + '<div>' + esc(e.fc3.iaSug.txt) + '</div></div>'); }
    }
    var h5 = h5Con('Comparables'), secEl = h5 && h5.closest('.sec');
    if (secEl) { secEl.insertAdjacentHTML('beforeend', html66(e)); secEl.insertAdjacentHTML('afterend', html52(e) + html62(e) + html71(e)); }
    var th = M.$$('#f-body th').filter(function (x) { return x.textContent.indexOf('Fila fija del entregable') === 0; })[0];
    if (th) { th.insertAdjacentHTML('beforeend', ' <span class="src" id="rg-70">5 filas fijas con r\u00f3tulo (RN-PT-70)</span>'); }
    var aj = $('#ajuste'), o = M.opPrincipal(e);
    if (aj && o) {
      var r = L.rango((e.comparables || []).filter(function (c) { return c.estado === 'Aceptado'; }).map(function (c) { return c.valor; })), a = r ? L.ajuste(r, e.pliParte, e.ventasParte, e.costosParte) : null;
      var egT = (e.operaciones || []).filter(function (q) { return q.tipo === o.tipo && esEgreso(q); }).reduce(function (s, q) { return s + (q.monto || 0); }, 0);
      if (a && !a.dentro) {
        var exc = egT > 0 && a.ajuste > egT;
        aj.insertAdjacentHTML('beforeend', '<div class="calc-row ' + (exc ? 'bad' : 'good') + '" id="rg-69"><span>' + (esEgreso(o) ? 'Egresos con vinculados del tipo ' + o.tipo + ' (' + esc(L.tipoTxt(o.tipo)) + '): ' + M.money(egT) + '. ' + (exc ? 'El ajuste los excede: se limita a ' + M.money(egT) : 'El ajuste no los excede') : 'La operaci\u00f3n principal es un ingreso: el ajuste aumenta la renta sin tope de egresos') + ' (RN-PT-69)</span><span>' + pill(exc ? 't-rose' : 't-green', exc ? 'Limitado' : 'Dentro del tope') + '</span></div><div class="calc-row"><span class="muted">Con el m\u00e9todo TU no se hacen ajustes proporcionales a cada operaci\u00f3n: el ajuste es uno solo, a la mediana (Concepto DIAN 16119/2025 [Verificar]; RN-PT-69)</span><span></span></div>');
      }
    }
  }
  function injDoc(e) {
    if (!e.alcance.IL) { return; }
    var est = $('#nd-estado'), tx = $('#nd-texto'), pub = !!(e.doc && e.doc.pub);
    if (tx && est && est.textContent.trim() !== 'Aprobado' && !pub) { tx.classList.add('rg-borrador'); }
    var de = $('#doc-est'); if (de && !$('#rg-89-prev')) { de.insertAdjacentHTML('afterend', '<button class="btn btn-sm btn-ghost" data-act="rgPreview" id="rg-89-prev">' + I('eye') + 'Vista previa' + (pub ? '' : ' (BORRADOR)') + '</button>'); }
    var ins = $('#doc-ins'); if (ins) { ins.insertAdjacentHTML('afterend', html90(e)); }
    var ph = $('#doc-panel .sec-h h5'), ndIns = $('#nd-ins');
    if (ph && ndIns && /Cap\. 3\.1 /.test(ph.textContent)) { jncPend(e).forEach(function (x) { ndIns.insertAdjacentHTML('beforeend', pill(x.falta.length ? 't-amber' : 't-green', 'JNC ' + esc(x.v.nombre) + ' \u00b7 ' + (x.falta.length ? 'falta ' + esc(x.falta.join(', ')) : 'documentado') + ' (RN-PT-74)', 'rg-74-ins-' + x.v.id)); }); }
  }
  function injFormsFirma(e) {
    var k = M.formCur(); if (!k) { return; }
    camposCon(e, k, RX83).forEach(function (q) { var lb = $('.fld[data-fk="' + q + '"] label'); if (lb && !$('#rg-83-' + q)) { lb.insertAdjacentHTML('beforeend', ' ' + pill('t-violet', 'Instrucci\u00f3n detectada: se trata como dato (RN-PT-83)', 'rg-83-' + q)); } });
  }
  function injFormsCli(e) {
    var k = M.formCur(); if (!k || !e.forms[k]) { return; }
    var f = e.forms[k], ro = f.estado === 'Enviado' || f.estado === 'Aceptado', fld = $('.fld[data-fk="certExist"]'); if (!fld) { return; }
    var q = (f.rg43 || {}).certExist;
    if (q) { fld.insertAdjacentHTML('beforeend', '<div class="note red" id="rg-43-alerta" style="margin-top:6px">' + I('alert') + '<div>El archivo <b>' + esc(q) + '</b> fue puesto en cuarentena por el antimalware y no qued\u00f3 como soporte. Env\u00ede el PDF original del certificado.</div></div>'); }
    if (!ro && M.puedeSeccion(k)) { fld.insertAdjacentHTML('beforeend', '<div style="margin-top:4px"><button class="btn btn-sm btn-ghost" data-act="rgMalware" data-k="certExist" id="rg-43-up">' + I('upload') + 'Adjuntar certificado-existencia.zip (prueba antimalware)</button></div>'); }
  }
  function inject() {
    var e = F.e; if (!e || !$('#f-body')) { return; }
    try {
      if (firma()) {
        var fa = $('#f-head .f-actions'); if (fa && !$('#rg-99-copiar') && !e.borrador) { fa.insertAdjacentHTML('beforeend', '<button class="btn btn-sm btn-ghost" data-act="rgCopiar" id="rg-99-copiar">' + I('copy') + 'Copiar configuraci\u00f3n a otro a\u00f1o</button>'); }
        ({ resumen: injResumen, vinculados: injVinc, matriz: injMatriz, analisis: injAnalisis, documento: injDoc, formularios: injFormsFirma }[F.tab] || function () { })(e);
      } else if (F.tab === 'formularios') { injFormsCli(e); }
    } catch (x) { if (window.console) { console.warn('reglas.js', x); } }
  }
  var rfOrig = M.refreshFicha; M.refreshFicha = function () { rfOrig(); inject(); };
  var ftOrig = ACT.fTab; ACT.fTab = function (el) { var r = ftOrig(el); inject(); return r; };
  var rbOrig = M.renderFichaBody; M.renderFichaBody = function () { rbOrig(); inject(); };
  M.RG = { r1125: r1125, cobertura: cobertura, jncPend: jncPend, divergencias: divergencias, fechasFaltan: fechasFaltan, NUMS: NUMS };
})();
