/* =====================================================================
   MAQUETA Precios de Transferencia - ASISTENTE "NUEVO ENCARGO" (6 pasos)
   1 Cliente | 2 Grupo y vinculados | 3 Cifras del AG | 4 Operaciones |
   5 Obligaciones calculadas | 6 Programar flujos
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;
  var STEPS = [['Cliente', 'NIT, DV y a\u00f1o gravable'], ['Grupo y vinculados', 'Pa\u00eds, JNC, tipo de v\u00ednculo'], ['Cifras del a\u00f1o', 'Patrimonio e ingresos en UVT'], ['Operaciones', 'Por tipo y vinculado'], ['Obligaciones', 'Calculadas con su fuente'], ['Programar flujos', 'D\u00edas antes y responsables']];
  var W = M.W = null, BG = null;

  function nuevo(cliId) {
    var c = cliId && M.cliente(cliId);
    return { step: 0, cliId: c ? c.id : '', nombre: c ? c.nombre : '', nit: c ? c.nit : '', dv: c ? String(c.dv) : '', actividad: c ? c.actividad : '', ciudad: c ? c.ciudad : 'Bogot\u00e1', admNom: '', admMail: '', ag: 2025,
      grupo: true, matrizCol: false, consolidados: 0, matriz: '', vinculados: [], patrimonio: 0, ingresos: 0, operaciones: [], manual: {}, progs: null, errs: {} };
  }
  function encLike() { return { ag: W.ag, patrimonio: W.patrimonio, ingresos: W.ingresos, grupoMultinacional: W.grupo, matrizColombiana: W.matrizCol, ingresosConsolidados: W.consolidados, vinculados: W.vinculados, operaciones: W.operaciones }; }
  function suj() { return L.sujecion(encLike()); }
  function alcance() { var s = suj(), a = {}; ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) { a[k] = s.obligaciones[k].aplica || !!W.manual[k]; }); return a; }

  M.openWizard = function (cliId) {
    W = M.W = nuevo(cliId);
    BG = M.modal('<div class="modal-head"><div><h3>Nuevo encargo de precios de transferencia</h3><p>El asistente calcula las obligaciones con los par\u00e1metros aprobados del a\u00f1o y deja programados los flujos.</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="wz"><div class="wz-aside" id="wz-aside"></div><div class="wz-main" id="wz-main"></div></div><div class="modal-foot" id="wz-foot"></div>', '', function () { BG = null; W = M.W = null; });
    render();
  };
  ACT.newEncargo = function (el) { if (M.ME.cara === 'cliente') { M.toast('El cliente no crea encargos: los crea la firma'); return; } var top = el && el.closest('.modal-bg'); if (top) { M.closeModal(top); } M.openWizard(el && el.getAttribute('data-cli')); };
  M.wzRender = render;
  function render() {
    if (!W) { return; }
    M.$('#wz-aside').innerHTML = STEPS.map(function (s, i) { return '<div class="wz-step ' + (i === W.step ? 'on' : i < W.step ? 'done' : '') + '" data-act="wzGo" data-i="' + i + '"><span class="n">' + (i < W.step ? '\u2713' : i + 1) + '</span><div>' + s[0] + '<small>' + s[1] + '</small></div></div>'; }).join('') + preview();
    M.$('#wz-main').innerHTML = [s1, s2, s3, s4, s5, s6][W.step]();
    M.$('#wz-foot').innerHTML = '<span class="muted" style="font-size:12px">Paso ' + (W.step + 1) + ' de 6</span><span class="sp"></span>' + (W.step ? '<button class="btn" data-act="wzPrev">' + I('chevl') + 'Atr\u00e1s</button>' : '') + (W.step < 5 ? '<button class="btn btn-primary" data-act="wzNext" id="wz-next">Siguiente' + I('chevr') + '</button>' : '<button class="btn btn-primary" data-act="wzCreate" id="wz-create">' + I('check') + 'Crear encargo y programar</button>');
  }
  function preview() {
    if (!W.nit) { return ''; }
    var a = alcance(), v = L.vencimiento(W.nit, W.ag);
    return '<div class="wz-preview" style="text-align:left"><div class="t">' + h(W.nombre || 'Cliente nuevo') + '</div><div class="s">NIT ' + L.nitFmt(W.nit) + ' \u00b7 AG ' + W.ag + '</div><div style="margin:8px 0">' + M.oblHtml({ alcance: a, oblEstado: {} }) + '</div><div class="s">Vence DI/IL: <b>' + M.fd(v.fecha) + '</b> (' + v.ordinal + '.\u00ba h\u00e1bil)</div></div>';
  }
  function fld(lbl, inner, cls, err, help) { return '<div class="fld ' + (cls || '') + (err ? ' err' : '') + '"><label>' + lbl + '</label>' + inner + (err ? '<span class="msg">' + h(err) + '</span>' : help ? '<span class="help">' + help + '</span>' : '') + '</div>'; }
  function inp(k, v, extra) { return '<input class="in" data-on="change:wz" data-k="' + k + '" value="' + h(v == null ? '' : v) + '" ' + (extra || '') + '>'; }

  function s1() {
    var opts = M.CLIENTES.filter(function (c) { return c.modos.indexOf(M.MODO) >= 0; });
    var html = '<h4>Cliente y a\u00f1o gravable</h4><p class="hint">' + (M.MODO === 'firma' ? 'Elija un cliente del directorio o registre uno nuevo. La firma puede gestionar muchos clientes.' : 'En autogesti\u00f3n la empresa registra sus propias entidades del grupo.') + '</p><div class="fx">';
    html += fld('Cliente existente', '<select class="in" data-on="change:wzCli" id="wz-cli"><option value="">\u2014 Cliente nuevo \u2014</option>' + opts.map(function (c) { return '<option value="' + c.id + '" ' + (c.id === W.cliId ? 'selected' : '') + '>' + h(c.nombre) + '</option>'; }).join('') + '</select>', 'w3');
    html += fld('A\u00f1o gravable <span class="req">*</span>', '<select class="in" data-on="change:wz" data-k="ag" id="wz-ag">' + [2025, 2026].map(function (y) { return '<option ' + (y === W.ag ? 'selected' : '') + '>' + y + '</option>'; }).join('') + '</select>', '', null, L.aprobado(W.ag) ? 'Par\u00e1metros ' + W.ag + ' aprobados' : '<span style="color:var(--danger)">Par\u00e1metros ' + W.ag + ' en borrador (RN-PT-01)</span>');
    html += fld('Raz\u00f3n social <span class="req">*</span>', inp('nombre', W.nombre, 'id="wz-nombre"'), 'w3', W.errs.nombre);
    html += fld('NIT sin DV <span class="req">*</span>', '<input class="in" data-on="input:wzNit" data-k="nit" id="wz-nit" value="' + h(W.nit) + '">', '', W.errs.nit, 'DV calculado: <b id="wz-dvcalc">' + (W.nit ? L.dv(W.nit) : '\u2014') + '</b>');
    html += fld('DV <span class="req">*</span>', inp('dv', W.dv, 'id="wz-dv"'), '', W.errs.dv, 'M\u00f3dulo 11 DIAN (RN-PT-30)');
    html += fld('Actividad', inp('actividad', W.actividad), 'w3');
    html += fld('Ciudad', inp('ciudad', W.ciudad), 'w3');
    if (!W.cliId) { html += fld('Administrador del portal del cliente', inp('admNom', W.admNom, 'id="wz-admnom" placeholder="Nombre de quien recibe la invitaci\u00f3n"'), 'w3', null, 'Se invita al activar el encargo (72 h, doble factor)'); html += fld('Correo del administrador', inp('admMail', W.admMail, 'id="wz-admmail" placeholder="correo@cliente.test"'), 'w3'); }
    html += '</div>';
    if (W.nit) { var v = L.vencimiento(W.nit, W.ag); html += '<div class="note blue" style="margin-top:14px">' + I('calendar') + '<div>\u00daltimo d\u00edgito <b>' + L.ultimoDigito(W.nit) + '</b>: vence el <b>' + v.ordinal + '.\u00ba d\u00eda h\u00e1bil de septiembre de ' + (W.ag + 1) + ' = ' + M.fd(v.fecha) + '</b>. <span class="src">' + v.fuente + '</span></div></div>'; }
    return html;
  }
  function s2() {
    var html = '<h4>Grupo y vinculados</h4><p class="hint">El pa\u00eds define si es jurisdicci\u00f3n no cooperante (JNC); el tipo de vinculaci\u00f3n va al formato 1125.</p><div class="fx">';
    html += fld('\u00bfGrupo multinacional?', '<label class="switch"><input type="checkbox" data-on="change:wzChk" data-k="grupo" ' + (W.grupo ? 'checked' : '') + '><span></span></label>', '');
    html += fld('\u00bfLa matriz es colombiana?', '<label class="switch"><input type="checkbox" data-on="change:wzChk" data-k="matrizCol" ' + (W.matrizCol ? 'checked' : '') + '><span></span></label>', '');
    html += fld('Ingresos consolidados del grupo en ' + (W.ag - 1) + ' (COP)', inp('consolidados', W.consolidados || ''), '', null, 'Del a\u00f1o inmediatamente anterior (DUR 1.2.2.2.3.3). Presenta el pa\u00eds por pa\u00eds si es matriz y supera 81.000.000 UVT');
    html += fld('Matriz controlante', inp('matriz', W.matriz), 'w6');
    html += '</div><div class="form-head" style="margin-top:16px"><b>Vinculados</b><span class="sp"></span><button class="btn btn-sm" data-act="wzAddVinc" id="wz-addvinc">' + I('plus') + 'Vinculado</button></div>';
    html += '<table class="dt mtx"><thead><tr><th>Nombre</th><th>Pa\u00eds</th><th>Tipo</th><th>Tax ID</th><th></th></tr></thead><tbody>' + W.vinculados.map(function (v, i) {
      return '<tr><td><input class="in" data-on="change:wzV" data-i="' + i + '" data-f="nombre" value="' + h(v.nombre) + '"></td><td><select class="in" data-on="change:wzV" data-i="' + i + '" data-f="pais">' + L.PAISES.map(function (p) { return '<option ' + (p === v.pais ? 'selected' : '') + '>' + h(p) + '</option>'; }).join('') + '</select>' + (L.isJnc(v.pais, W.ag) ? '<span class="flag-jnc">JNC</span>' : '') + '</td><td><select class="in" data-on="change:wzV" data-i="' + i + '" data-f="tipoVinc">' + Object.keys(L.VINC).map(function (k) { return '<option value="' + k + '" ' + (+k === +v.tipoVinc ? 'selected' : '') + '>' + k + ' \u00b7 ' + L.VINC[k] + '</option>'; }).join('') + '</select></td><td class="' + (v.taxId ? '' : 'cell-warn') + '"><input class="in" data-on="change:wzV" data-i="' + i + '" data-f="taxId" value="' + h(v.taxId) + '" placeholder="Requerido"></td><td><button class="rm" data-act="wzRmVinc" data-i="' + i + '">\u00d7</button></td></tr>';
    }).join('') + '</tbody></table>' + (W.errs.vinc ? '<div class="msg" style="color:var(--danger);font-size:12px;margin-top:6px">' + h(W.errs.vinc) + '</div>' : '');
    return html;
  }
  function s3() {
    var p = L.param(W.ag), ok = L.aprobado(W.ag);
    var html = '<h4>Cifras del a\u00f1o gravable ' + W.ag + '</h4><p class="hint">Se convierten a UVT con el valor del a\u00f1o (par\u00e1metro, no c\u00f3digo). Son un <b>estimado de la firma</b>: se confirman con el F1 y los estados financieros del cliente.</p>';
    if (!ok) { return html + '<div class="note" style="background:var(--t-rose-bg);color:var(--t-rose)" id="wz-block">' + I('lock') + '<div><b>Bloqueado (RN-PT-01):</b> los par\u00e1metros del AG ' + W.ag + ' est\u00e1n en <b>' + p.estado + '</b>. El socio o la responsable de metodolog\u00eda deben aprobarlos en <b>Par\u00e1metros del a\u00f1o</b> antes de calcular obligaciones.</div></div>'; }
    html += '<div class="fx">' + fld('Patrimonio bruto a 31-dic (COP) <span class="req">*</span>', inp('patrimonio', W.patrimonio || '', 'id="wz-pat" style="text-align:right"'), 'w3', W.errs.pat) + fld('Ingresos brutos del a\u00f1o (COP) <span class="req">*</span>', inp('ingresos', W.ingresos || '', 'id="wz-ing" style="text-align:right"'), 'w3', W.errs.ing) + '</div>';
    var pu = L.uvt(W.patrimonio, W.ag), iu = L.uvt(W.ingresos, W.ag);
    html += '<div class="calc" style="margin-top:14px" id="wz-uvt"><div class="calc-row"><span>UVT ' + W.ag + ' <span class="src" title="' + h(p.fuentes.uvt) + '">fuente</span></span><span>' + M.money(p.uvt) + '</span></div>';
    html += '<div class="calc-row ' + (pu >= p.topePatrimonio ? 'good' : '') + '"><span>Patrimonio = ' + M.num(pu) + ' UVT (tope ' + M.num(p.topePatrimonio) + ')</span><span>' + (pu >= p.topePatrimonio ? 'Supera' : 'No supera') + '</span></div>';
    html += '<div class="calc-row ' + (iu >= p.topeIngresos ? 'good' : '') + '"><span>Ingresos = ' + M.num(iu) + ' UVT (tope ' + M.num(p.topeIngresos) + ')</span><span>' + (iu >= p.topeIngresos ? 'Supera' : 'No supera') + '</span></div>';
    html += '<div class="calc-row tot"><span>Por tama\u00f1o ' + (pu >= p.topePatrimonio || iu >= p.topeIngresos ? 'S\u00cd' : 'NO') + ' est\u00e1 sujeto (si tiene operaciones con vinculados)</span><span class="src">' + h(p.fuentes.topes) + '</span></div></div>';
    return html;
  }
  function s4() {
    var s = suj(), p = L.param(W.ag);
    var html = '<h4>Operaciones con vinculados</h4><p class="hint">Se acumulan por tipo. Pr\u00e9stamos (13/42) se miden por el principal. Un tipo documenta si supera ' + M.num(p ? p.topeTipo : 45000) + ' UVT o si su parte JNC supera ' + M.num(p ? p.topeJnc : 10000) + ' UVT.</p>';
    html += '<div class="form-head"><span class="sp"></span><button class="btn btn-sm" data-act="wzAddOp" id="wz-addop">' + I('plus') + 'Operaci\u00f3n</button></div><table class="dt mtx"><thead><tr><th>Tipo</th><th>Vinculado</th><th class="num">Monto</th><th class="num">Principal</th><th></th></tr></thead><tbody>';
    html += W.operaciones.map(function (o, i) {
      return '<tr><td><select class="in" data-on="change:wzO" data-i="' + i + '" data-f="tipo">' + Object.keys(L.TIPOS).filter(function (k) { return L.TIPOS[k][1] !== 'X'; }).map(function (k) { return '<option value="' + k + '" ' + (k === o.tipo ? 'selected' : '') + '>' + h(L.tipoTxt(k)) + '</option>'; }).join('') + '</select></td><td><select class="in" data-on="change:wzO" data-i="' + i + '" data-f="vinculadoId">' + W.vinculados.map(function (v) { return '<option value="' + v.id + '" ' + (v.id === o.vinculadoId ? 'selected' : '') + '>' + h(v.nombre) + (L.isJnc(v.pais, W.ag) ? ' (JNC)' : '') + '</option>'; }).join('') + '</select></td><td><input class="in" style="text-align:right" data-on="change:wzO" data-i="' + i + '" data-f="monto" value="' + (o.monto || '') + '"></td><td>' + (L.esPrestamo(o.tipo) ? '<input class="in" style="text-align:right" data-on="change:wzO" data-i="' + i + '" data-f="principal" value="' + (o.principal || '') + '">' : '<span class="muted">\u2014</span>') + '</td><td><button class="rm" data-act="wzRmOp" data-i="' + i + '">\u00d7</button></td></tr>';
    }).join('') + '</tbody></table>';
    if (s.tipos.length) {
      html += '<table class="dt" style="margin-top:12px" id="wz-suj"><thead><tr><th>Tipo</th><th class="num">UVT</th><th class="num">JNC UVT</th><th>Resultado</th></tr></thead><tbody>' + s.tipos.map(function (t) { return '<tr><td class="ro">' + h(L.tipoTxt(t.tipo)) + '</td><td class="ro num">' + M.num(t.uvt) + '</td><td class="ro num">' + M.num(t.jncUvt) + '</td><td class="ro">' + (t.documenta ? '<span class="pill t-blue">Documenta</span>' : t.incompleta ? '<span class="pill t-amber">Incompleta</span>' : '<span class="pill t-slate">Solo declara</span>') + ' <span class="muted">' + h(t.motivo) + '</span></td></tr>'; }).join('') + '</tbody></table>';
    }
    if (W.errs.ops) { html += '<div class="msg" style="color:var(--danger);font-size:12px;margin-top:6px">' + h(W.errs.ops) + '</div>'; }
    return html;
  }
  function s5() {
    var s = suj(), v = L.vencimiento(W.nit, W.ag), vc = L.vencimientoCbc(W.ag);
    var html = '<h4>Obligaciones calculadas (preliminar)</h4><div class="note amber" id="wz-prelim" style="margin-bottom:10px">' + I('alert') + '<div><b>Sujeci\u00f3n preliminar.</b> Sale de las cifras que la firma digit\u00f3 en este asistente, sin soporte del cliente. Queda en firme cuando el cliente entregue el F1 (patrimonio e ingresos, con sus estados financieros) y la matriz de operaciones, y la firma los acepte.</div></div><p class="hint">Cada resultado muestra la regla, la cifra y su fuente. Puede agregar una obligaci\u00f3n voluntaria (queda marcada como decisi\u00f3n manual).</p><div class="obl-grid" id="wz-obl">';
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      var o = s.obligaciones[k], on = o.aplica || !!W.manual[k];
      html += '<div class="oblcard ' + (on ? '' : 'off') + '" data-obl="' + k + '"><span class="big">' + M.OBL_CORTO[k] + '</span><div style="flex:1"><div class="t">' + M.OBL_TXT[k] + (on ? (k === 'CBC' && o.modo !== 'Presenta' ? ' \u00b7 se notifica ' + (s.obligaciones.DI.aplica || W.manual.DI ? 'con la DI' : 'por correo') + ', hasta el ' + M.fd(v.fecha) : ' \u00b7 vence ' + M.fd(k === 'CBC' ? vc.fecha : v.fecha)) : '') + '</div><div class="s">' + h(o.motivo) + (W.manual[k] && !o.aplica ? ' \u00b7 <b>agregada manualmente</b>' : '') + '</div><div class="src-box">Fuente: <b>' + h(o.fuente) + '</b></div></div>' + (!o.aplica ? '<button class="btn btn-sm" data-act="wzManual" data-k="' + k + '">' + (W.manual[k] ? 'Quitar' : 'Agregar') + '</button>' : '') + '</div>';
    });
    html += '</div><div class="note" style="margin-top:12px">' + I('alert') + '<div>Regla de sujeci\u00f3n: ' + h(s.reglas[0].txt) + ' <span class="src">' + s.reglas[0].fuente + '</span></div></div>';
    return html;
  }
  function s6() {
    var a = alcance(), vence = L.vencimiento(W.nit, W.ag).fecha, vc = L.vencimientoCbc(W.ag).fecha;
    if (!W.progs) { W.progs = {}; ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) { W.progs[k] = { dias: k === 'CBC' && suj().obligaciones.CBC.modo !== 'Presenta' ? 45 : M.DISPARO_DEF[k], resp: k === 'IL' || k === 'IM' ? 'u-doc' : 'u-ger', activa: true }; }); }
    var html = '<h4>Programar flujos de trabajo</h4><p class="hint">El programador disparar\u00e1 cada flujo N d\u00edas antes del vencimiento: crea la tarea en el tablero <b>Precios de Transferencia</b> y le pide al cliente los formularios que apliquen al encargo.</p>';
    html += '<table class="dt mtx" id="wz-progs"><thead><tr><th>Obligaci\u00f3n</th><th>Flujo</th><th>D\u00edas antes</th><th>Dispara</th><th>Responsable</th><th>Activa</th></tr></thead><tbody>';
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      if (!a[k]) { return; }
      var p = W.progs[k], d = M.addDays(k === 'CBC' && suj().obligaciones.CBC.modo === 'Presenta' ? vc : vence, -p.dias); /* si solo notifica, viaja con la declaracion y en su fecha */
      html += '<tr><td class="ro"><b>' + M.OBL_CORTO[k] + '</b> ' + M.OBL_TXT[k] + '</td><td class="ro"><span class="code">' + M.FLUJO_POR_OBL[k] + '</span></td><td><input class="in" type="number" data-on="change:wzP" data-k="' + k + '" data-f="dias" value="' + p.dias + '" style="width:80px"></td><td class="ro">' + M.fd(d) + (d <= M.TODAY ? ' <span class="pill t-amber">se dispara al crear</span>' : '') + '</td><td><select class="in" data-on="change:wzP" data-k="' + k + '" data-f="resp">' + M.USERS.filter(function (u) { return u.cara === 'firma'; }).map(function (u) { return '<option value="' + u.id + '" ' + (u.id === p.resp ? 'selected' : '') + '>' + h(u.nombre) + '</option>'; }).join('') + '</select></td><td><label class="switch"><input type="checkbox" data-on="change:wzP" data-k="' + k + '" data-f="activa" ' + (p.activa ? 'checked' : '') + '><span></span></label></td></tr>';
    });
    html += '</tbody></table>';
    return html;
  }

  /* ---------------- Eventos ---------------- */
  function num(v) { return Number(String(v).replace(/[^\d]/g, '')) || 0; }
  ON.wz = function (el) { var k = el.getAttribute('data-k'), v = el.value; if (k === 'ag') { v = +v; } if (k === 'patrimonio' || k === 'ingresos' || k === 'consolidados') { v = num(v); } W[k] = v; W.errs = {}; render(); };
  ON.wzNit = function (el) { W.nit = el.value.replace(/\D/g, ''); var d = M.$('#wz-dvcalc'); if (d) { d.textContent = W.nit ? L.dv(W.nit) : '\u2014'; } };
  ON.wzCli = function (el) { var c = M.cliente(el.value); var ag = W.ag; W = M.W = nuevo(c && c.id); W.ag = ag; render(); };
  ON.wzChk = function (el) { W[el.getAttribute('data-k')] = el.checked; render(); };
  ON.wzV = function (el) { var v = W.vinculados[+el.getAttribute('data-i')], f = el.getAttribute('data-f'); v[f] = f === 'tipoVinc' ? +el.value : el.value; if (f === 'pais' && L.isJnc(el.value, W.ag)) { M.toast(el.value + ' est\u00e1 en la lista de jurisdicciones no cooperantes'); } render(); };
  ON.wzO = function (el) { var o = W.operaciones[+el.getAttribute('data-i')], f = el.getAttribute('data-f'); o[f] = f === 'monto' || f === 'principal' ? num(el.value) : el.value; render(); };
  ON.wzP = function (el) { var p = W.progs[el.getAttribute('data-k')], f = el.getAttribute('data-f'); p[f] = f === 'activa' ? el.checked : f === 'dias' ? +el.value : el.value; render(); };
  ACT.wzAddVinc = function () { W.vinculados.push({ id: M.uid('v'), nombre: 'Vinculado ' + (W.vinculados.length + 1), pais: 'Estados Unidos', tipoVinc: 5, taxId: '', ciudad: '' }); render(); };
  ACT.wzRmVinc = function (el) { W.vinculados.splice(+el.getAttribute('data-i'), 1); render(); };
  ACT.wzAddOp = function () { if (!W.vinculados.length) { M.toast('Primero registre un vinculado'); return; } W.operaciones.push({ id: M.uid('op'), tipo: '30', vinculadoId: W.vinculados[0].id, monto: 0 }); render(); };
  ACT.wzRmOp = function (el) { W.operaciones.splice(+el.getAttribute('data-i'), 1); render(); };
  ACT.wzManual = function (el) { var k = el.getAttribute('data-k'); W.manual[k] = !W.manual[k]; render(); };
  ACT.wzGo = function (el) { var i = +el.getAttribute('data-i'); if (i < W.step) { W.step = i; render(); } };
  ACT.wzPrev = function () { W.step--; render(); };
  function check() {
    var e = {};
    if (W.step === 0) {
      if (!W.nombre) { e.nombre = 'Obligatorio'; }
      if (!/^\d{6,10}$/.test(W.nit)) { e.nit = 'Solo d\u00edgitos (6 a 10)'; }
      else if (!L.nitValido(W.nit, W.dv)) { e.dv = 'DV inv\u00e1lido: el m\u00f3dulo 11 da ' + L.dv(W.nit); }
      else if (!W.cliId && M.CLIENTES.some(function (c) { return c.nit === W.nit; })) { e.nit = 'Ya existe un cliente con este NIT'; }
      if (!e.nit && !e.dv && M.ENCARGOS.some(function (x) { var c = M.cliente(x.clienteId); return c.nit === W.nit && x.ag === W.ag; })) { e.nit = 'Ya hay un encargo para este NIT y AG ' + W.ag; }
    }
    if (W.step === 1 && !W.vinculados.length) { e.vinc = 'Registre al menos un vinculado'; }
    if (W.step === 1 && W.vinculados.some(function (v) { return !v.taxId; })) { e.vinc = 'Todos los vinculados requieren Tax ID (RN-PT-31)'; }
    if (W.step === 2) { if (!L.aprobado(W.ag)) { e.block = 'RN-PT-01'; } if (!W.patrimonio) { e.pat = 'Obligatorio'; } if (!W.ingresos) { e.ing = 'Obligatorio'; } }
    if (W.step === 3 && (!W.operaciones.length || W.operaciones.some(function (o) { return !(o.monto > 0); }))) { e.ops = 'Cada operaci\u00f3n necesita monto mayor que cero'; }
    if (W.step === 3 && !e.ops && W.operaciones.some(function (o) { return L.esPrestamo(o.tipo) && !(o.principal > 0); })) { e.ops = 'Un pr\u00e9stamo (tipos 13 y 42) necesita el principal: el tope se mide con ese dato y, en blanco, la sujeci\u00f3n no se puede concluir (RN-PT-12)'; }
    return e;
  }
  M.wzNext = ACT.wzNext = function () {
    var e = check(); W.errs = e;
    if (Object.keys(e).length) { render(); M.toast(e.block ? 'Bloqueado: par\u00e1metros del AG ' + W.ag + ' sin aprobar (RN-PT-01)' : 'Revise los campos marcados'); return false; }
    W.step++; render(); return true;
  };
  M.wzCreate = ACT.wzCreate = function () {
    var a = alcance(), cli = W.cliId && M.cliente(W.cliId);
    if (!cli) { cli = { id: M.uid('cl'), nombre: W.nombre.toUpperCase(), nit: W.nit, dv: L.dv(W.nit), actividad: W.actividad, ciudad: W.ciudad, color: ['#0891B2', '#DB2777', '#65A30D', '#EA580C'][M.CLIENTES.length % 4], modos: [M.MODO], contacto: W.admMail || 'contacto@' + W.nit + '.test', admNom: W.admNom || '' }; M.CLIENTES.push(cli); }
    var n = M.ENCARGOS.length + 1;
    var e = { id: M.uid('enc'), codigo: 'ENC-' + String(W.ag).slice(2) + '-' + ('00' + n).slice(-3), clienteId: cli.id, ag: W.ag, etapa: 'Por iniciar', borrador: true, expediente: [], patrimonio: W.patrimonio, ingresos: W.ingresos, grupoMultinacional: W.grupo, matrizColombiana: W.matrizCol, ingresosConsolidados: W.consolidados, matriz: W.matriz,
      vinculados: W.vinculados, operaciones: W.operaciones, eeff: {}, forms: null, comparables: [], gerenteId: 'u-ger', socioId: 'u-soc', docId: 'u-doc', qaId: 'u-qa', diasRestantes: 40, hallazgos: [], avance: 0, alcance: a, manual: W.manual, bitacora: [] };
    e.forms = M.formsBase();
    M.ENCARGOS.push(e); M.formAplica(e); M.derivar(e); e.alcance = a;
    M.log(e, 'Encargo creado en Borrador desde el asistente: ' + ['DI', 'IL', 'IM', 'CBC'].filter(function (k) { return a[k]; }).map(function (k) { return M.OBL_CORTO[k]; }).join(', '));
    var nDisp = 0;
    ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
      if (!a[k]) { return; }
      var pp = W.progs[k], p = { id: M.uid('pg'), encId: e.id, obl: k, flujo: M.FLUJO_POR_OBL[k], diasAntes: pp.dias, vence: M.iso(M.venceObl(e, k)), activa: pp.activa, responsableId: pp.resp, tablero: 'Precios de Transferencia', estado: 'Programada', tareaId: null };
      M.PROGS.push(p);
      if (p.activa && M.addDays(M.parseIso(p.vence), -p.diasAntes) <= M.TODAY) { nDisp++; }
    });
    var top = BG; M.closeModal(top);
    M.persist(); M.refreshAll();
    M.toast('Encargo ' + e.codigo + ' creado en Borrador \u00b7 ' + M.PROGS.filter(function (p) { return p.encId === e.id; }).length + ' programaci\u00f3n(es)' + ' \u00b7 el socio debe activarlo' + (nDisp ? ' (' + nDisp + ' flujo(s) se disparan al activar)' : ''), 'Abrir', function () { M.openEnc(e.id); });
    M.lastCreated = e;
    return e;
  };
})();
