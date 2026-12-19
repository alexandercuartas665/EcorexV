/* =====================================================================
   MAQUETA Precios de Transferencia - FORMULARIOS DE CAPTURA (F1-F4)
   que el flujo envia al cliente; render dinamico con validacion,
   autoguardado (%), envio, revision de la firma (aceptar / devolver con
   observacion) y portal del cliente "Que me falta".
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;

  /* Definicion de los formularios (en ECOREX vivirian en el DynamicFormRenderer) */
  M.FORMS = {
    F1: { titulo: 'F1 \u00b7 Informaci\u00f3n general y del grupo', desc: 'Datos del contribuyente, grupo multinacional y entidad que presenta el informe pa\u00eds por pa\u00eds.', campos: [
      { k: 'razon', l: 'Raz\u00f3n social', t: 'text', req: true, w: 3, pre: function (e) { return M.cliente(e.clienteId).nombre; } },
      { k: 'nit', l: 'NIT (sin DV)', t: 'nit', req: true, w: 2, pre: function (e) { return M.cliente(e.clienteId).nit; } },
      { k: 'dv', l: 'DV', t: 'dv', req: true, w: 1, pre: function (e) { return String(M.cliente(e.clienteId).dv); }, help: 'M\u00f3dulo 11 DIAN (RN-PT-30)' },
      { k: 'actividad', l: 'Actividad econ\u00f3mica principal', t: 'text', req: true, w: 3, pre: function (e) { return M.cliente(e.clienteId).actividad; } },
      { k: 'grupo', l: '\u00bfPertenece a un grupo multinacional?', t: 'select', ops: ['S\u00ed', 'No'], req: true, w: 3, pre: function (e) { return e.grupoMultinacional ? 'S\u00ed' : 'No'; } },
      { k: 'matriz', l: 'Matriz controlante y pa\u00eds', t: 'text', req: false, w: 3, pre: function (e) { return e.matriz || ''; }, showIf: function (d) { return d.grupo === 'S\u00ed'; } },
      { k: 'cbc', l: 'Entidad que presenta el informe pa\u00eds por pa\u00eds', t: 'text', req: false, w: 3, showIf: function (d) { return d.grupo === 'S\u00ed'; }, help: 'Para la notificaci\u00f3n (F120 casillas 37-44)' },
      { k: 'contacto', l: 'Correo del responsable', t: 'email', req: true, w: 3, pre: function (e) { return M.cliente(e.clienteId).contacto; } },
      { k: 'organigrama', l: 'Organigrama del grupo (adjunto)', t: 'file', req: true, w: 3 }
    ] },
    F2: { titulo: 'F2 \u00b7 Vinculados y operaciones', desc: 'Matriz de operaciones con vinculados (plantilla Excel) y soporte de cada contrato.', campos: [
      { k: 'matrizXls', l: 'Matriz de operaciones (plantilla Excel)', t: 'file', req: true, w: 3, help: 'Se valida al cargar: V1 estructura, R1125, escala de tasas' },
      { k: 'nVinc', l: 'N\u00famero de vinculados', t: 'number', req: true, w: 1, pre: function (e) { return String(e.vinculados.length); } },
      { k: 'nOps', l: 'N\u00famero de operaciones', t: 'number', req: true, w: 2, pre: function (e) { return String(e.operaciones.length); } },
      { k: 'contratos', l: 'Contratos intercompa\u00f1\u00eda (adjuntos)', t: 'file', req: true, w: 3 },
      { k: 'prestamos', l: '\u00bfHay pr\u00e9stamos con vinculados?', t: 'select', ops: ['S\u00ed', 'No'], req: true, w: 3, pre: function (e) { return e.operaciones.some(function (o) { return L.esPrestamo(o.tipo); }) ? 'S\u00ed' : 'No'; } },
      { k: 'tasaRef', l: 'Tasa pactada del pr\u00e9stamo (% E.A.)', t: 'rate', req: true, w: 3, showIf: function (d) { return d.prestamos === 'S\u00ed'; }, help: 'Ej.: 6,8. Valores mayores a 100 o menores a 0,001 se alertan (RN-PT-51)' }
    ] },
    F3: { titulo: 'F3 \u00b7 Estados financieros segmentados', desc: 'Cifras del a\u00f1o gravable para el an\u00e1lisis econ\u00f3mico y el cuadre V2.', campos: [
      { k: 'ingresos', l: 'Ingresos operacionales', t: 'money', req: true, w: 2, pre: function (e) { return String(e.ingresos); } },
      { k: 'costos', l: 'Costos y gastos operacionales', t: 'money', req: true, w: 2 },
      { k: 'patrimonio', l: 'Patrimonio bruto a 31-dic', t: 'money', req: true, w: 2, pre: function (e) { return String(e.patrimonio); } },
      { k: 'egresosVinc', l: 'Egresos con vinculados seg\u00fan EEFF', t: 'money', req: true, w: 3, help: 'Se cruza con la matriz (V2)' },
      { k: 'eeff', l: 'Estados financieros firmados (adjunto)', t: 'file', req: true, w: 3 },
      { k: 'anexos', l: 'Anexos de los estados financieros (Excel)', t: 'file', req: false, w: 3, help: 'Se revisa al cargar: macros, v\u00ednculos externos, hojas ocultas y nombres de otros clientes (RN-PT-44)' }
    ] },
    F4: { titulo: 'F4 \u00b7 An\u00e1lisis funcional', desc: 'Funciones, activos y riesgos de la compa\u00f1\u00eda y de sus vinculados.', campos: [
      { k: 'funciones', l: 'Funciones principales que realiza', t: 'textarea', req: true, w: 6 },
      { k: 'activos', l: 'Activos relevantes (tangibles e intangibles)', t: 'textarea', req: true, w: 3 },
      { k: 'riesgos', l: 'Riesgos que asume (mercado, inventario, cr\u00e9dito, cambiario)', t: 'multi', ops: ['Mercado', 'Inventario', 'Cr\u00e9dito', 'Cambiario', 'Producto'], req: true, w: 3 },
      { k: 'reestr', l: '\u00bfHubo reestructuraciones en el a\u00f1o?', t: 'select', ops: ['No', 'S\u00ed'], req: true, w: 2 },
      { k: 'reestrDesc', l: 'Describa la reestructuraci\u00f3n', t: 'textarea', req: true, w: 4, showIf: function (d) { return d.reestr === 'S\u00ed'; } }
    ] }
  };
  M.EJEMPLO = { // datos de relleno rapido para el simulador
    F1: { organigrama: 'organigrama-grupo.pdf', cbc: 'Grupo Demo Holdings (Panam\u00e1)' },
    F2: { matrizXls: 'matriz-operaciones-2025.xlsx', contratos: 'contratos-intercompania.zip', tasaRef: '6,8' },
    F3: { costos: '4563000000', egresosVinc: '3100000000', eeff: 'eeff-2025-firmados.pdf' },
    F4: { funciones: 'Manufactura y venta local de envases; compras de materia prima al grupo.', activos: 'Planta de producci\u00f3n y marca licenciada.', riesgos: ['Mercado', 'Inventario'], reestr: 'No' }
  };

  function vis(def, d) { return def.campos.filter(function (c) { return !c.showIf || c.showIf(d); }); }
  function datos(e, k) { var f = e.forms[k], d = f.datos; M.FORMS[k].campos.forEach(function (c) { if (d[c.k] == null && c.pre) { d[c.k] = c.pre(e); } }); return d; }
  M.formDatos = datos;
  function validar(e, k) {
    var d = datos(e, k), err = {}, br = e.forms[k].brechas || {};
    vis(M.FORMS[k], d).forEach(function (c) {
      var v = d[c.k], vacio = v == null || v === '' || (Array.isArray(v) && !v.length);
      if (c.req && vacio && !br[c.k]) { err[c.k] = 'Obligatorio'; return; }
      if (vacio) { return; }
      if (c.t === 'email' && !/^[^@\s]+@[^@\s]+\.[a-z]{2,}$/i.test(v)) { err[c.k] = 'Correo inv\u00e1lido'; }
      if (c.t === 'nit' && !/^\d{6,10}$/.test(v)) { err[c.k] = 'Solo d\u00edgitos (6 a 10)'; }
      if (c.t === 'dv' && !L.nitValido(d.nit, v)) { err[c.k] = 'DV no corresponde: deber\u00eda ser ' + L.dv(d.nit); }
      if (c.t === 'rate') { var n = Number(String(v).replace(',', '.')); if (isNaN(n)) { err[c.k] = 'N\u00famero inv\u00e1lido'; } else if (n > 100 || n < 0.001) { err[c.k] = 'Escala sospechosa (x1.000): RN-PT-51'; } }
      if (c.t === 'money' && !/^\d+$/.test(String(v).replace(/\./g, ''))) { err[c.k] = 'Solo n\u00fameros'; }
    });
    return err;
  }
  function avance(e, k) { var d = datos(e, k), vv = vis(M.FORMS[k], d).filter(function (c) { return c.req; }), ok = vv.filter(function (c) { var v = d[c.k]; return !(v == null || v === '' || (Array.isArray(v) && !v.length)) || !!(e.forms[k].brechas && e.forms[k].brechas[c.k]); }); return vv.length ? Math.round(ok.length / vv.length * 100) : 100; }
  M.formAvance = avance;
  M.formValidar = validar;

  var CUR = { k: null, showErr: false };
  M.nBrechas = function (e) { return ['F1', 'F2', 'F3', 'F4'].reduce(function (a, k) { return a + Object.keys(e.forms[k].brechas || {}).length; }, 0); };
  function lbl(k, q) { var c = M.FORMS[k].campos.filter(function (x) { return x.k === q; })[0]; return c ? c.l : q; }
  M.formsPend = function (e) { return ['F1', 'F2', 'F3', 'F4'].filter(function (k) { return e.forms[k].estado !== 'Aceptado'; }); };
  var TONE = { Pendiente: 't-slate', 'En diligenciamiento': 't-amber', Enviado: 't-blue', Devuelto: 't-rose', Aceptado: 't-green' };
  M.formPill = function (st) { return '<span class="pill ' + (TONE[st] || 't-slate') + '"><i class="d"></i>' + h(st) + '</span>'; };

  M.tForms = function (e) {
    if (CUR.k && !M.FORMS[CUR.k]) { CUR.k = null; }
    if (CUR.k) { return formView(e, CUR.k); }
    var cl = M.ME.cara === 'cliente', html = '';
    html += '<div class="note ' + (cl ? 'blue' : '') + '" style="margin-bottom:12px">' + I('form') + '<div>' + (cl ? 'Diligencie cada formulario; se guarda solo. Cuando est\u00e9 completo pulse <b>Enviar a la firma</b>. Si la firma lo devuelve ver\u00e1 la observaci\u00f3n.' : 'El paso <b>Solicitar insumos</b> del flujo env\u00eda estos formularios al cliente (correo simulado). La compuerta <b>C-ARR</b> exige los cuatro <b>Aceptados</b> (RN-PT-40).') + '</div></div>';
    if (!cl) { html += '<div style="display:flex;gap:8px;margin-bottom:12px"><button class="btn btn-sm" data-act="enviarForms">' + I('send') + 'Enviar recordatorio al cliente (simulado)</button><button class="btn btn-sm" data-act="invitarExterno">' + I('user') + 'Invitar colaborador externo</button></div>'; }
    html += '<div class="flist">' + ['F1', 'F2', 'F3', 'F4'].map(function (k) {
      var f = e.forms[k], p = f.estado === 'Aceptado' ? 100 : avance(e, k);
      return '<div class="fitem" data-act="openForm" data-k="' + k + '" data-form="' + k + '"><span class="prog-ring" style="--p:' + p + '"><b>' + p + '%</b></span><div><div class="t">' + h(M.FORMS[k].titulo) + ' <span class="sys-code" title="Formulario del constructor del sistema">' + M.FORX[k] + '</span></div><div class="s">' + h(M.FORMS[k].desc) + '</div>' + (f.obs.length ? '<div class="s" style="color:var(--t-rose)">Observaci\u00f3n: ' + h(f.obs[f.obs.length - 1]) + '</div>' : '') + '</div><span class="sp"></span>' + M.formPill(f.estado) + '</div>';
    }).join('') + '</div>';
    if (!cl && M.novReabrirHtml) { html += M.novReabrirHtml(e) + M.novContextoHtml(e) + M.novAdmHtml(e) + M.novKdmHtml(e) + M.novLabFgHtml(e) + M.novMoverHtml(e); }
    html += M.expedienteHtml(e); if (!cl) { html += M.accesosHtml(e); }
    return html;
  };
  function inputHtml(c, v, ro, f) {
    var a = ' data-on="input:fval" data-k="' + c.k + '"' + (ro ? ' disabled' : '');
    if (c.t === 'select') { return '<select class="in"' + a.replace('input:', 'change:') + '><option value="">Seleccione...</option>' + c.ops.map(function (o) { return '<option ' + (o === v ? 'selected' : '') + '>' + h(o) + '</option>'; }).join('') + '</select>'; }
    if (c.t === 'textarea') { return '<textarea class="in"' + a + '>' + h(v || '') + '</textarea>'; }
    if (c.t === 'multi') { return '<div style="display:flex;gap:6px;flex-wrap:wrap">' + c.ops.map(function (o) { var on = (v || []).indexOf(o) >= 0; return '<button class="btn btn-sm ' + (on ? 'btn-primary' : '') + '" data-act="fmulti" data-k="' + c.k + '" data-v="' + h(o) + '"' + (ro ? ' disabled' : '') + '>' + h(o) + '</button>'; }).join('') + '</div>'; }
    if (c.t === 'file') {
      var br = f && f.brechas && f.brechas[c.k], ex = v ? M.expDe(M.F.e, v) : null;
      if (br) { return '<div class="fitem" style="padding:6px 10px;border-color:var(--t-amber)" data-brecha="' + c.k + '"><span class="pill t-amber">Brecha declarada</span><span style="font-size:12px">' + h(br) + '</span><span class="sp"></span>' + (ro ? '' : '<button class="rm" data-act="fileRm" data-k="' + c.k + '">\u00d7</button>') + '</div>'; }
      if (v) { return '<div class="fitem" style="padding:6px 10px;flex-wrap:wrap" data-file="' + c.k + '">' + I('file') + '<span>' + h(v) + '</span>' + (ex ? '<span class="src">' + ex.ri + ' \u00b7 v' + ex.v + ' \u00b7 ' + ex.tam + ' \u00b7 SHA-256 ' + ex.sha.slice(0, 8) + '\u2026 (simulado)</span>' : '') + '<span class="sp"></span>' + (ro ? '' : '<button class="rm" data-act="fileRm" data-k="' + c.k + '">\u00d7</button>') + (ex && ex.alertas.length ? '<div class="exp-alert" style="width:100%;color:var(--t-rose);font-size:11.5px;margin-top:4px">' + ex.alertas.map(h).join('<br>') + '</div>' : '') + '</div>'; }
      return '<div style="display:flex;gap:6px;flex-wrap:wrap"><button class="btn btn-sm" data-act="fileUp" data-k="' + c.k + '"' + (ro ? ' disabled' : '') + '>' + I('upload') + 'Adjuntar (simulado)</button>' + (ro ? '' : '<button class="btn btn-sm btn-ghost" data-act="brecha" data-k="' + c.k + '">No existe: declarar brecha</button>') + (c.k === 'matrizXls' && !ro ? '<button class="btn btn-sm" data-act="f2Plantilla" id="f2-plant">' + I('download') + 'Descargar plantilla</button><button class="btn btn-sm" data-act="f2Recargar" id="f2-recargar">' + I('upload') + 'Cargar plantilla diligenciada</button>' : '') + '</div>';
    }
    if (c.t === 'money') { return '<input class="in" style="text-align:right"' + a + ' value="' + h(v || '') + '" placeholder="0">'; }
    return '<input class="in"' + a + ' value="' + h(v || '') + '"' + (c.t === 'email' ? ' type="email"' : '') + '>';
  }
  function formView(e, k) {
    var def = M.FORMS[k], f = e.forms[k], d = datos(e, k), err = CUR.showErr ? validar(e, k) : {}, cl = M.ME.cara === 'cliente';
    var ro = cl ? (f.estado === 'Enviado' || f.estado === 'Aceptado' || !M.puedeSeccion(k)) : true;
    var p = f.estado === 'Aceptado' ? 100 : avance(e, k);
    var html = '<div class="form-head"><button class="btn btn-sm btn-ghost" data-act="formBack">' + I('chevl') + 'Formularios</button><span class="prog-ring" style="--p:' + p + '"><b id="f-pct">' + p + '%</b></span><div><div style="font-weight:800">' + h(def.titulo) + '</div><div class="muted" style="font-size:12px">' + h(def.desc) + '</div></div><span class="sp"></span>' + M.formPill(f.estado) + '</div>';
    if (f.obs.length) { html += '<div class="note" style="margin-bottom:10px;background:var(--t-rose-bg);color:var(--t-rose)">' + I('alert') + '<div><b>Devuelto por la firma:</b> ' + h(f.obs[f.obs.length - 1]) + '</div></div>'; }
    if (!cl) { html += '<div class="note" style="margin-bottom:10px">' + I('eye') + '<div>Vista de revisi\u00f3n de la firma (solo lectura). ' + (f.estado === 'Enviado' ? 'Puede aceptarlo o devolverlo con observaci\u00f3n.' : 'Est\u00e1 en estado ' + h(f.estado) + '.') + '</div></div>'; }
    html += '<div class="fx" id="fx-' + k + '">' + vis(def, d).map(function (c) {
      var oc = f.obsCampo && f.obsCampo[c.k];
      var obsH = oc ? '<div class="obs-c" data-obs="' + c.k + '" style="margin-top:4px;font-size:11.5px;padding:6px 8px;border-radius:8px;background:' + (oc.estado === 'Cerrada' ? 'var(--t-green-bg)' : 'var(--t-rose-bg)') + '"><b>Observaci\u00f3n ' + oc.estado.toLowerCase() + ':</b> ' + h(oc.txt) + (oc.resp ? '<br><b>Respuesta del cliente:</b> ' + h(oc.resp) : '') + (oc.sinCambio && oc.estado === 'Respondida' ? '<br><b style="color:var(--t-rose)" id="obs-sincambio-' + c.k + '">El dato no cambi\u00f3 con la respuesta</b>' + (!cl ? ' <button class="btn btn-sm" data-act="novObsReabrir" data-f="' + CUR.k + '" data-k="' + c.k + '" id="obs-reab-' + c.k + '">Reabrir</button>' : '') : '') + (cl && oc.estado === 'Abierta' && !ro ? ' <button class="btn btn-sm" data-act="obsResp" data-k="' + c.k + '" id="obs-resp-' + c.k + '">Responder</button>' : '') + (!cl && oc.estado === 'Respondida' && f.estado === 'Enviado' ? ' <button class="btn btn-sm" data-act="obsCerrar" data-k="' + c.k + '" id="obs-cerrar-' + c.k + '">Cerrar observaci\u00f3n</button>' : '') + '</div>' : '';
      var obsBtn = !cl && f.estado === 'Enviado' && !oc ? ' <button class="btn btn-sm btn-ghost" style="padding:0 6px;height:20px;font-size:11px" data-act="obsCampo" data-k="' + c.k + '" id="obs-' + c.k + '">Observar</button>' : '';
      return '<div class="fld ' + (c.w === 6 ? 'w6' : c.w === 3 ? 'w3' : '') + (err[c.k] ? ' err' : '') + '" style="' + (c.w === 1 ? 'grid-column:span 1' : '') + '" data-fk="' + c.k + '"><label>' + h(c.l) + (c.req ? ' <span class="req">*</span>' : '') + obsBtn + '</label>' + inputHtml(c, d[c.k], ro, f) + (err[c.k] ? '<span class="msg">' + h(err[c.k]) + '</span>' : c.help ? '<span class="help">' + h(c.help) + '</span>' : '') + obsH + '</div>';
    }).join('') + '</div>';
    html += '<div style="display:flex;gap:8px;margin-top:16px;align-items:center"><span class="muted" style="font-size:11.5px" id="f-saved">' + (f.guardado ? 'Guardado autom\u00e1ticamente ' + h(f.guardado) : '') + '</span><span style="flex:1"></span>';
    if (cl && !M.puedeSeccion(k)) { html += '<span class="muted" style="font-size:12px">Esta secci\u00f3n est\u00e1 asignada a otro usuario de su empresa.</span>'; }
    if (cl && !ro) { html += '<button class="btn" data-act="fillEjemplo" data-k="' + k + '">' + I('sparkles') + 'Llenar con ejemplo</button><button class="btn btn-primary" data-act="formSubmit" data-k="' + k + '">' + I('send') + 'Enviar a la firma</button>'; }
    if (!cl && f.estado === 'Enviado') { html += '<button class="btn btn-danger" data-act="formDevolver" data-k="' + k + '">' + I('x') + 'Devolver con observaci\u00f3n</button><button class="btn btn-primary" data-act="formAceptar" data-k="' + k + '">' + I('check') + 'Aceptar</button>'; }
    html += '</div>';
    return html;
  }
  function rerender() { if (M.F.e && M.F.tab === 'formularios') { M.renderFichaBody(); } }
  ACT.openForm = function (el) { CUR.k = el.getAttribute('data-k'); CUR.showErr = false; rerender(); };
  M.formCur = function () { return CUR.k; };
  ACT.formBack = function () { CUR.k = null; rerender(); M.refreshFicha(); };
  M.formReset = function () { CUR.k = null; CUR.showErr = false; };
  function touch(e, k) {
    var f = e.forms[k];
    if (f.estado === 'Pendiente' || f.estado === 'Devuelto') { f.estado = 'En diligenciamiento'; }
    f.avance = avance(e, k); f.guardado = 'hace un momento'; M.persist();
  }
  ON.fval = function (el) {
    var e = M.F.e, k = CUR.k, d = datos(e, k), c = M.FORMS[k].campos.filter(function (x) { return x.k === el.getAttribute('data-k'); })[0];
    d[c.k] = el.value; touch(e, k);
    if (el.tagName === 'SELECT') { rerender(); return; }
    if (c.t === 'dv' || c.t === 'rate' || c.t === 'nit' || c.t === 'email') {
      var er = validar(e, k)[c.k], fl = el.closest('.fld'), ms = fl.querySelector('.msg, .help');
      fl.classList.toggle('err', !!er && String(el.value).length > 0);
      if (er && String(el.value).length > 0) { if (ms) { ms.className = 'msg'; ms.textContent = er; } else { fl.insertAdjacentHTML('beforeend', '<span class="msg">' + h(er) + '</span>'); } }
      else if (ms && ms.className === 'msg') { ms.className = 'help'; ms.textContent = c.help || ''; }
    }
    var pc = M.$('#f-pct'); if (pc) { pc.textContent = avance(e, k) + '%'; pc.parentNode.style.setProperty('--p', avance(e, k)); }
    var sv = M.$('#f-saved'); if (sv) { sv.textContent = 'Guardado autom\u00e1ticamente hace un momento'; }
  };
  ACT.fmulti = function (el) { var d = datos(M.F.e, CUR.k), k = el.getAttribute('data-k'), v = el.getAttribute('data-v'); d[k] = d[k] || []; var i = d[k].indexOf(v); if (i >= 0) { d[k].splice(i, 1); } else { d[k].push(v); } touch(M.F.e, CUR.k); rerender(); };
  ACT.fileUp = function (el) { var k = el.getAttribute('data-k'), d = datos(M.F.e, CUR.k), r = M.subir(M.F.e, CUR.k, k); d[k] = r.nombre; touch(M.F.e, CUR.k); rerender(); M.toast(r.toast); };
  ACT.fileRm = function (el) { var k = el.getAttribute('data-k'), f = M.F.e.forms[CUR.k]; datos(M.F.e, CUR.k)[k] = ''; if (f.brechas) { delete f.brechas[k]; } touch(M.F.e, CUR.k); rerender(); };
  /* Brecha declarada: el documento no existe; cuenta para C-ARR con su motivo */
  ACT.brecha = function (el) {
    var e = M.F.e, fk = CUR.k, k = el.getAttribute('data-k');
    M.promptModal('Declarar brecha en "' + lbl(fk, k) + '"', 'Motivo: por qu\u00e9 el documento no existe', 'La compa\u00f1\u00eda no tiene contratos escritos con este vinculado', function (m) { var f = e.forms[fk]; f.brechas = f.brechas || {}; f.brechas[k] = m; datos(e, fk)[k] = ''; touch(e, fk); M.log(e, fk + ' \u00b7 brecha declarada en "' + lbl(fk, k) + '" por ' + M.ME.nombre + ': ' + m); rerender(); M.toast('Brecha declarada con motivo: cuenta para la compuerta C-ARR'); });
  };
  /* F2 como plantilla Excel fuera de linea */
  ACT.f2Plantilla = function () { var e = M.F.e; M.log(e, 'Plantilla del F2 descargada por ' + M.ME.nombre + ' (simulado)'); M.toast('Plantilla descargada (simulado): plantilla-F2-' + e.codigo + '.xlsx con las hojas Vinculados y Operaciones'); };
  ACT.f2Recargar = function () {
    var e = M.F.e, v = L.validarMatriz(e), ops = e.operaciones || [], sum = function (t) { return ops.filter(function (o) { return L.TIPOS[o.tipo] && L.TIPOS[o.tipo][1] === t; }).reduce(function (a, o) { return a + (o.monto || 0); }, 0); };
    var body = '<p style="margin:0 0 10px">Esto se ley\u00f3 de <b>plantilla-F2-' + e.codigo + '-diligenciada.xlsx</b>. Nada se guarda hasta que confirme.</p>';
    body += '<div class="kv" id="f2-kv"><div><div class="k">Vinculados</div><div class="v">' + e.vinculados.length + '</div></div><div><div class="k">Operaciones</div><div class="v">' + ops.length + '</div></div><div><div class="k">Ingresos con vinculados</div><div class="v">' + M.money(sum('I')) + '</div></div><div><div class="k">Egresos con vinculados</div><div class="v">' + M.money(sum('E')) + '</div></div></div>';
    body += '<table class="dt" style="margin-top:10px"><thead><tr><th>Fila</th><th>Tipo</th><th>Vinculado</th><th class="num">Monto</th></tr></thead><tbody>' + ops.map(function (o, i) { var vv = e.vinculados.filter(function (x) { return x.id === o.vinculadoId; })[0]; return '<tr><td class="ro">' + (i + 2) + '</td><td class="ro">' + h(L.tipoTxt(o.tipo)) + '</td><td class="ro">' + h(vv ? vv.nombre : '-') + '</td><td class="ro num">' + M.money(o.monto) + '</td></tr>'; }).join('') + '</tbody></table>';
    body += '<div id="f2-alertas" style="margin-top:10px">' + (v.length ? v.map(function (x) { return '<div class="obl-row"><span class="pill ' + (x.sev === 'A' ? 't-rose' : 't-amber') + '">' + x.sev + '</span><span class="code">' + x.cod + '</span><span class="muted">' + h(x.celda) + '</span><span>' + h(x.txt) + '</span></div>'; }).join('') : '<div class="muted">Sin alertas.</div>') + '</div>';
    M.modal('<div class="modal-head"><h3>Resumen de la plantilla antes de confirmar</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="f2Conf" id="f2-conf">' + I('check') + 'Confirmar carga</button></div>', 'md');
  };
  ACT.f2Conf = function (el) {
    var e = M.F.e, d = datos(e, 'F2'), r = M.subir(e, 'F2', 'matrizPlantilla');
    d.matrizXls = r.nombre; d.nVinc = String(e.vinculados.length); d.nOps = String(e.operaciones.length); touch(e, 'F2');
    M.log(e, 'Plantilla del F2 recargada y confirmada por ' + M.ME.nombre + ': ' + d.nVinc + ' vinculados, ' + d.nOps + ' operaciones'); M.closeModal(el.closest('.modal-bg')); rerender(); M.toast(r.toast);
  };
  /* Observaciones por campo: Abierta -> Respondida (cliente) -> Cerrada (firma) */
  ACT.obsCampo = function (el) {
    var e = M.F.e, fk = CUR.k, q = el.getAttribute('data-k');
    M.promptModal('Observaci\u00f3n en el campo', lbl(fk, q), 'Adjunte la versi\u00f3n firmada por el revisor fiscal', function (t) { var f = e.forms[fk]; f.obsCampo = f.obsCampo || {}; f.obsCampo[q] = { txt: t, estado: 'Abierta', f: M.iso(M.TODAY), por: M.ME.id, val0: JSON.stringify(datos(e, fk)[q] || '') }; M.log(e, fk + ' \u00b7 observaci\u00f3n abierta en "' + lbl(fk, q) + '": ' + t); rerender(); M.toast('Observaci\u00f3n abierta en el campo'); });
  };
  ACT.obsResp = function (el) {
    var e = M.F.e, fk = CUR.k, q = el.getAttribute('data-k'), oc = e.forms[fk].obsCampo[q];
    M.promptModal('Responder la observaci\u00f3n', oc.txt, 'Se adjunt\u00f3 la versi\u00f3n firmada', function (t) { oc.resp = t; oc.estado = 'Respondida'; oc.sinCambio = JSON.stringify(datos(e, fk)[q] || '') === oc.val0; if (oc.sinCambio) { M.log(e, fk + ' \u00b7 la respuesta no cambi\u00f3 el dato de "' + lbl(fk, q) + '"'); } touch(e, fk); M.log(e, fk + ' \u00b7 observaci\u00f3n de "' + lbl(fk, q) + '" respondida por ' + M.ME.nombre + ': ' + t); rerender(); M.toast('Respuesta guardada: env\u00ede de nuevo el formulario'); });
  };
  ACT.obsCerrar = function (el) { var e = M.F.e, fk = CUR.k, q = el.getAttribute('data-k'), oc = e.forms[fk].obsCampo[q]; oc.estado = 'Cerrada'; oc.cerradaPor = M.ME.id; M.log(e, fk + ' \u00b7 observaci\u00f3n de "' + lbl(fk, q) + '" cerrada por ' + M.ME.nombre); rerender(); M.toast('Observaci\u00f3n cerrada'); };
  M.fillForm = function (e, k) { var d = datos(e, k), ej = M.EJEMPLO[k]; Object.keys(ej).forEach(function (x) { d[x] = Array.isArray(ej[x]) ? ej[x].slice() : ej[x]; }); touch(e, k); };
  ACT.fillEjemplo = function (el) { M.fillForm(M.F.e, el.getAttribute('data-k')); rerender(); M.toast('Formulario llenado con datos de ejemplo'); };
  ACT.formSubmit = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), err = validar(e, k);
    if (M.ME.cara === 'cliente' && !M.puedeSeccion(k)) { M.log(e, 'Intento bloqueado: ' + M.ME.nombre + ' quiso enviar el ' + k + ', asignado a otro usuario de su empresa'); M.persist(); M.toast('El ' + k + ' est\u00e1 asignado a otro usuario de su empresa: solo esa persona lo env\u00eda'); return false; }
    if (Object.keys(err).length) { CUR.showErr = true; rerender(); M.toast('No se puede enviar: ' + Object.keys(err).length + ' campo(s) con error'); return false; }
    M.modal('<div class="modal-head"><h3>Enviar ' + k + ' a la firma</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><p style="margin:0 0 10px">Revise antes de enviar: despu\u00e9s solo la firma puede devolv\u00e9rselo.</p><label style="display:flex;gap:8px;align-items:flex-start;font-size:13px" id="ver-lbl"><input type="checkbox" id="ver-chk" style="margin-top:3px"><span><b>Declaraci\u00f3n de veracidad.</b> Declaro que la informaci\u00f3n y los soportes de este formulario son veraces, completos y corresponden a la compa\u00f1\u00eda.</span></label></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="formEnviarOk" data-k="' + k + '" id="ver-ok">' + I('send') + 'Confirmar env\u00edo</button></div>', 'sm');
    return true;
  };
  ACT.formEnviarOk = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k');
    if (M.ME.cara === 'cliente' && !M.puedeSeccion(k)) { M.log(e, 'Intento bloqueado: ' + M.ME.nombre + ' quiso enviar el ' + k + ', asignado a otro usuario de su empresa'); M.persist(); M.toast('El ' + k + ' est\u00e1 asignado a otro usuario de su empresa: solo esa persona lo env\u00eda'); return false; }
    if (!M.$('#ver-chk').checked) { M.$('#ver-lbl').style.color = 'var(--t-rose)'; M.toast('Marque la declaraci\u00f3n de veracidad para enviar'); return false; }
    M.closeModal(el.closest('.modal-bg'));
    e.forms[k].veraz = { por: M.ME.id, f: M.iso(M.TODAY) };
    e.forms[k].estado = 'Enviado'; e.forms[k].avance = 100; CUR.showErr = false; CUR.k = null;
    var d = e.forms[k].datos;
    if (k === 'F3') { e.eeff = e.eeff || {}; e.eeff.egresosVinc = Number(String(d.egresosVinc).replace(/\./g, '')); var vn = Number(String(d.ingresos || '').replace(/\./g, '')), cs = Number(String(d.costos || '').replace(/\./g, '')); if (vn && cs) { e.ventasParte = vn; e.costosParte = cs; if (e.pliParte == null) { e.pliParte = Math.round((vn - cs) / cs * 10000) / 100; M.log(e, 'Indicador de la parte analizada calculado del F3: MCG = (ingresos - costos) / costos = ' + M.num(e.pliParte, 2) + ' %'); } } }
    M.log(e, M.FORMS[k].titulo + ' enviado por ' + M.ME.nombre + ' con declaraci\u00f3n de veracidad'); M.refreshFicha(); M.toast(M.FORMS[k].titulo.split(' \u00b7 ')[0] + ' enviado. La firma fue notificada (simulado)');
    return true;
  };
  ACT.formAceptar = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), oc = e.forms[k].obsCampo || {}, abiertas = Object.keys(oc).filter(function (q) { return oc[q].estado !== 'Cerrada'; });
    if (abiertas.length) { M.toast('No se acepta: ' + abiertas.length + ' observaci\u00f3n(es) sin cerrar'); return false; }
    if (avance(e, k) === 0) { M.toast('RN-PT-40: un formulario enviado vac\u00edo no puede quedar Aceptado'); return false; }
    e.forms[k].estado = 'Aceptado'; e.forms[k].avance = 100; CUR.k = null; M.log(e, M.FORMS[k].titulo + ' aceptado por ' + M.ME.nombre); afterForms(e); M.refreshFicha(); M.toast(k + ' aceptado'); return true; };
  ACT.formDevolver = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), oc = e.forms[k].obsCampo || {}, ab = Object.keys(oc).filter(function (q) { return oc[q].estado === 'Abierta'; });
    if (ab.length) { e.forms[k].estado = 'Devuelto'; e.forms[k].obs.push('Observaci\u00f3n en ' + ab.length + ' campo(s): ' + ab.map(function (q) { return lbl(k, q); }).join(', ')); CUR.k = null; M.log(e, k + ' devuelto con observaci\u00f3n en ' + ab.length + ' campo(s)'); M.refreshFicha(); M.toast(k + ' devuelto al cliente con la observaci\u00f3n por campo (correo simulado)'); return true; }
    M.promptModal('Devolver ' + k + ' al cliente', 'Observaci\u00f3n (la ver\u00e1 el cliente)', 'Falta el soporte del contrato del pr\u00e9stamo', function (o) { e.forms[k].estado = 'Devuelto'; e.forms[k].obs.push(o); CUR.k = null; M.log(e, k + ' devuelto: ' + o); M.refreshFicha(); M.toast(k + ' devuelto al cliente con observaci\u00f3n (correo simulado)'); });
  };
  function afterForms(e) {
    if (!M.formsPend(e).length && M.COLUMNAS.indexOf(e.etapa) <= 1) { e.etapa = M.COLUMNAS[2]; M.moveTasksTo(e, 2); M.log(e, 'Insumos completos: pasa a Validaci\u00f3n (C-ARR)'); }
  }
  ACT.enviarForms = function () { var e = M.F.e; M.log(e, 'Recordatorio de formularios enviado al cliente (simulado)'); M.toast('Recordatorio enviado (simulado) a ' + M.cliente(e.clienteId).contacto); };
  ACT.invitarExterno = function () {
    var body = '<div class="fx"><div class="fld w3"><label>Correo del invitado <span class="req">*</span></label><input class="in" id="inv-mail" value="auditor@externo.test"></div><div class="fld w3"><label>Vence el acceso <span class="req">*</span></label><input class="in" id="inv-vence" type="date" value=""><span class="help">RN-PT-98: un invitado externo debe tener fecha de vencimiento</span></div><div class="fld w6"><label>Formularios que puede ver</label><div style="display:flex;gap:6px">' + ['F1', 'F2', 'F3', 'F4'].map(function (k) { return '<span class="pill t-blue">' + k + '</span>'; }).join('') + '</div></div></div>';
    M.modal('<div class="modal-head"><h3>Invitar colaborador externo</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="saveInvitado" id="inv-save">Invitar</button></div>', 'sm');
  };
  ACT.saveInvitado = function () {
    var v = M.$('#inv-vence').value;
    if (!v) { M.$('#inv-vence').closest('.fld').classList.add('err'); M.toast('RN-PT-98: falta la fecha de vencimiento del acceso'); return false; }
    M.log(M.F.e, 'Invitado externo ' + M.$('#inv-mail').value + ' hasta ' + v); M.closeModal(); M.toast('Invitaci\u00f3n enviada (simulado); acceso hasta ' + v); return true;
  };

  /* ---------------- Portal del cliente: sus encargos en 3 pasos ---------------- */
  function pasosDe(e) {
    var env = ['F1', 'F2', 'F3', 'F4'].filter(function (k) { return ['Enviado', 'Aceptado'].indexOf(e.forms[k].estado) >= 0; }).length;
    var pub = e.doc && e.doc.pub, emi = M.gate(e, 'C-EMI').ok;
    var obl = ['DI', 'IL', 'IM', 'CBC'].filter(function (k) { return e.alcance[k]; }), ac = obl.filter(function (k) { return ['Presentada', 'Notificada'].indexOf((e.oblEstado[k] || {}).estado) >= 0; }).length;
    var st = [env === 4 ? 'done' : 'cur', !pub ? 'lock' : e.presentado ? 'done' : 'cur', !emi ? 'lock' : ac === obl.length ? 'done' : 'cur'];
    return { env: env, pub: pub, emi: emi, obl: obl.length, ac: ac, st: st };
  }
  M.renderPortal = function () {
    if (M.ME.cara !== 'cliente' || M.portalGate()) { return; }
    var encs = M.encVisibles(), html = '';
    var pend = 0; encs.forEach(function (e) { pend += M.formsPend(e).filter(function (k) { return e.forms[k].estado !== 'Enviado' && M.puedeSeccion(k); }).length; });
    var pct = encs.length ? Math.round(encs.reduce(function (a, e) { return a + (4 - M.formsPend(e).length); }, 0) / (encs.length * 4) * 100) : 0;
    html += '<div class="portal-hero"><span class="prog-ring" style="--p:' + pct + ';width:64px;height:64px"><b style="width:50px;height:50px">' + pend + '</b></span><div><div class="big">' + (pend === 1 ? 'Le falta 1 formulario por entregar' : pend ? 'Le faltan ' + pend + ' formularios por entregar' : 'No tiene formularios pendientes') + '</div><div class="muted">Hola, ' + h(M.ME.nombre.split(' ')[0]) + '. Cada encargo se cumple en 3 pasos. La firma solo ve lo que usted env\u00eda.</div></div></div>';
    var varias = M.misEmpresas().length > 1;
    var curso = encs.filter(function (e) { return e.etapa !== 'Presentado'; }).sort(function (x, y) { return x.vence - y.vence; });
    var antes = encs.filter(function (e) { return e.etapa === 'Presentado'; }).sort(function (x, y) { return y.ag - x.ag; });
    html += M.cliFranja ? M.cliFranja() : '';
    html += '<div class="pv-h" id="pv-curso">En curso <span class="muted">(' + curso.length + ')</span></div>';
    curso.forEach(function (e) {
      var P = pasosDe(e);
      html += '<div class="pcard" data-penc="' + e.id + '"><div class="pcard-h"><h3>' + h(M.encTitulo(e)) + '</h3>' + (varias ? '<span class="chip">' + I('building') + h(M.encEmpresa(e)) + '</span>' : '') + (M.novPill ? M.novPill(e) : '') + '<span class="sp"></span><span class="vence">' + I('calendar') + (e.correccion ? ' Fecha acordada con la firma: <b>' : ' Presentaci\u00f3n ante la DIAN: <b>') + M.fd(e.vence) + '</b></span></div>';
      if (e.correccion) { html += '<div class="note" style="margin:0 0 10px;font-size:12.5px">' + I('edit') + '<div><b>' + h(e.correccion.tipo) + ':</b> ' + h(e.correccion.motivo) + '. Solo debe actualizar lo que cambia.</div></div>'; }
      html += '<div class="p-step ' + P.st[0] + '"><span class="p-num">' + (P.st[0] === 'done' ? '\u2713' : '1') + '</span><div><div class="p-t">Entregue su informaci\u00f3n</div><div class="p-s">' + P.env + ' de 4 formularios enviados. Se guardan solos mientras los llena.</div>';
      html += '<div class="flist">' + ['F1', 'F2', 'F3', 'F4'].map(function (k) { var f = e.forms[k], p = f.estado === 'Aceptado' ? 100 : avance(e, k), ok = M.puedeSeccion(k); return '<div class="fitem' + (ok ? '' : ' fitem-otro') + '" ' + (ok ? 'data-act="portalForm"' : 'title="Lo llena otra persona de su empresa"') + ' data-id="' + e.id + '" data-k="' + k + '" data-form="' + k + '"><span class="prog-ring" style="--p:' + p + '"><b>' + p + '%</b></span><div><div class="t">' + h(M.FORMS[k].titulo) + '</div><div class="s">' + (!ok ? I('lock') + ' Lo llena otra persona de su empresa' : f.estado === 'Devuelto' ? '<span style="color:var(--t-rose)">Devuelto: ' + h(f.obs[f.obs.length - 1]) + '</span>' : h(M.FORMS[k].desc)) + '</div></div><span class="sp"></span>' + M.formPill(f.estado) + '</div>'; }).join('') + '</div></div><span></span></div>';
      html += '<div class="p-step ' + P.st[1] + '"><span class="p-num">' + (P.st[1] === 'done' ? '\u2713' : '2') + '</span><div><div class="p-t">Reciba los entregables</div><div class="p-s">' + (P.pub ? 'Versi\u00f3n ' + P.pub.v + ' lista para descargar.' : 'La firma los publica aqu\u00ed cuando termine el an\u00e1lisis.') + '</div></div><button class="btn btn-sm' + (P.st[1] === 'cur' ? ' btn-primary' : P.pub ? '' : ' btn-ghost') + '" data-act="openEnc" data-id="' + e.id + '" data-tab="entregables" id="ps-' + e.id + '-2">' + I(P.pub ? 'download' : 'eye') + (P.pub ? 'Ver entregables' : 'Ver el paso') + '</button></div>';
      html += '<div class="p-step ' + P.st[2] + '"><span class="p-num">' + (P.st[2] === 'done' ? '\u2713' : '3') + '</span><div><div class="p-t">Confirme la presentaci\u00f3n</div><div class="p-s">' + (P.emi ? P.ac + ' de ' + P.obl + ' acuses de la DIAN cargados.' : 'Se habilita cuando la firma apruebe el informe.') + '</div></div><button class="btn btn-sm' + (P.st[2] === 'cur' ? ' btn-primary' : P.emi ? '' : ' btn-ghost') + '" data-act="openEnc" data-id="' + e.id + '" data-tab="presentacion" id="ps-' + e.id + '-3">' + I(P.emi ? 'upload' : 'eye') + (P.emi ? 'Cargar acuses' : 'Ver el paso') + '</button></div>';
      html += '</div>';
    });
    if (antes.length) {
      html += '<div class="pv-h" id="pv-antes">A\u00f1os anteriores <span class="muted">(' + antes.length + ')</span></div>';
      antes.forEach(function (e) {
        html += '<div class="pcard pcard-min" data-penc="' + e.id + '"><div class="pcard-h"><h3>' + h(M.encTitulo(e)) + '</h3>' + (varias ? '<span class="chip">' + I('building') + h(M.encEmpresa(e)) + '</span>' : '') + '<span class="pill t-green">Presentado</span><span class="sp"></span>' +
          '<button class="btn btn-sm" data-act="openEnc" data-id="' + e.id + '" data-tab="entregables" id="ps-' + e.id + '-2">' + I('download') + 'Ver entregables</button>' +
          '<button class="btn btn-sm" data-act="openEnc" data-id="' + e.id + '" data-tab="presentacion" id="ps-' + e.id + '-3">' + I('check') + 'Ver acuses</button></div></div>';
      });
    }
    html += M.equipoHtml();
    M.$('#tab-portal').innerHTML = html || '<div class="muted">Sin encargos.</div>';
  };
  ACT.portalForm = function (el) { M.openEnc(el.getAttribute('data-id'), 'formularios'); CUR.k = el.getAttribute('data-k'); CUR.showErr = false; rerender(); };
})();
