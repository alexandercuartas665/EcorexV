/* =====================================================================
   MAQUETA Precios de Transferencia - CONTROLES DE LA EMISION
   1. Tabla unica de roles: el despachador de acciones la consulta, bloquea
      y avisa (la misma tabla la usa el auditor del simulador).
   2. Compuertas C-AM (archivo maestro) y C-EXT (consultas externas) con
      quien decide, cuando y por que (nota 09 del requerimiento).
   3. Vigencia de la emision: todo cambio posterior a la aprobacion de la
      socia devuelve C-EMI a Pendiente; sin C-EMI vigente no se publica.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, F = M.F;
  function hoy() { return M.iso(M.TODAY); }
  function esc(s) { return h(String(s == null ? '' : s)); }
  function fdIso(s) { return s ? M.fd(M.parseIso(s)) : ''; }
  function pill(cls, t, id) { return '<span class="pill ' + cls + '"' + (id ? ' id="' + id + '"' : '') + '>' + t + '</span>'; }
  function cerrado(e) { return !!(e.presentado || (e.doc && e.doc.pub) || e.lateral); }

  /* =================== 1. Tabla de roles =================== */
  var R_GES = ['T-GER', 'T-SOC'], R_SOC = ['T-SOC'], R_GER = ['T-GER'], R_MET = ['T-MET'], R_VAL = ['T-DOC', 'T-GER', 'T-SOC'], R_DOC = ['T-DOC', 'T-GER'], R_QA = ['T-QA'], R_CLI = ['C-ADM', 'C-COL'], R_CADM = ['C-ADM'];
  var ROL_ACC = M.ROL_ACC = {};
  function permite(roles, nombres) { nombres.split(' ').forEach(function (n) { ROL_ACC[n] = roles; }); }
  permite(R_MET, 'bibNew bibSave parAdd parTar param novParReab novParReabOk aceptarProp');
  permite(['T-MET', 'T-SOC'], 'novParFuente');
  permite(R_SOC, 'aprobarParams novParReabApr fArr fArrOk fAprobar novNaApr novNaRev novNaRevOk novReanOk novArrRev novArrRevOk');
  permite(R_GES, 'vincSinId vincSinIdOk formNoAplica formAplicar newEncargo wz wzNit wzNext wzAddVinc wzV wzAddOp wzO wzCreate wzCli fActivar actOk saveProg dispararProg reenviarInv ' +
    'novRetiro novRetiroOk novReq novReqOk novSit ' +
    'novNa novNaOk novVer novVerOk novReab novReabOk novRetOk novMover novUnir novRevAdm novTransf novObsReabrir novEeffcOk novEeffRev novVt novVtOk novRz novRzOk novTardOmit novArch novArchRest novEeffAcep novDisp');
  /* Lo que la nota 22 reserva a la socia del encargo */
  permite(R_SOC, 'novSusp novSuspOk novReanudar novCanc novCancOk novDeshacer novCerrar novCerrarOk novCorr novCorrOk novReducir');
  permite(R_GER, 'fPublicar');
  permite(R_VAL, 'formAceptar formDevolver obsCampo obsCerrar brechaAdm brechaRech novKdmUS novUsd novCuadreOk');
  permite(R_DOC, 'ajConf ajConfOk pliOrigen pliUsar cifra enc1125 importMatriz op addOp rmOp vinc addVinc rmVinc fPaquete toggleComp addComp compImp fc3 fc3Sug fc3Save pliParte ndGen ndAcc ndApr ndFuente vfOk ndQuitar docVerif novEditNodo novEditSave novIaFallo');
  permite(R_QA, 'newHallazgo saveHallazgo saveCierre closeHallazgo propCambio novVerQa novVerQaOk');
  permite(R_CLI, 'portalForm fval tval mval tblAdd tblRm fmulti fileUp fileRm formSubmit formEnviarOk brecha obsResp f2Plantilla f2Recargar f2Conf fillEjemplo piClave piVer piPasskey piEntrar genLink dlLink lkWait cargarAcuse acuseOk novUpCorte novUpRean novEeffcUp novEeffcEnv novDianUp novDianEnv novSopUp novSopEnv');
  permite(R_CADM, 'equipoInv eqSave');
  permite(R_MET, 'rgFecha rgRec');
  permite(R_GES, 'rgAlc rgCopiar rgCopiarOk');
  permite(R_DOC, 'rgDir rgGrupo rgGrupoDoc rgJnc rgJncAdj rgSeg rgSegDoc rgOcr rgOcrOk rgOcrNo rgHdc rgCom rgComPc rgPluri rgCond rgIaSug rgNa');
  permite(R_CLI, 'rgMalware');
  permite(R_GES, 'imIdioma imTrad imGrupo cbcRol cbcIng');
  permite(R_DOC, 'imGen imApr imFuente imGrupoDoc imProdMat imProd imSinInt imSinIntMot imIntAdd imFin imEeff imApa cbcAdd cbcJ cbcXml cbcF6 cbcN cbcCorreo');
  permite(R_DOC, 'xmlChk xcDesc xcRegen xcCargar xcFile');
  permite(R_GES, 'amPedir');
  permite(R_SOC, 'spAdd spSave spRev amApr amOk amDev amDevOk');
  /* Compuertas con decision humana */
  permite(R_SOC, 'camApr camRech');
  permite(['T-DOC', 'T-QA'], 'extPedir');
  permite(R_GES, 'extAut extRech');
  M.ROL_TXT = { 'T-MET': 'metodolog\u00eda', 'T-GER': 'gerente', 'T-SOC': 'socia', 'T-DOC': 'documentador', 'T-QA': 'calidad', 'C-ADM': 'administrador del cliente', 'C-COL': 'colaboradora del cliente' };
  /* Acciones que explican su propio bloqueo con la regla del caso (no con el aviso general) */
  var PROPIO = {};
  ('aceptarProp aprobarParams bibNew cbcAdd cbcCorreo cbcF6 cbcIng cbcJ cbcN cbcRol cbcXml closeHallazgo fActivar fAprobar fArr fArrOk fPublicar formAplicar formEnviarOk formNoAplica formSubmit ' +
    'imApa imApr imEeff imFin imFuente imGen imGrupo imGrupoDoc imIdioma imIntAdd imProd imProdMat imSinInt imSinIntMot imTrad newEncargo novParReabApr novReab novVer rgAlc rgCopiar spAdd ' +
    'novSusp novReanudar novCanc novDeshacer novNaApr novCerrar novArrRev novCorr novReducir cargarAcuse acuseOk camApr camRech extPedir extAut extRech compImp saveCierre').split(' ').forEach(function (k) { PROPIO[k] = 1; });
  M.ROL_PROPIO = PROPIO;
  function rolesTxt(roles) { return roles.map(function (r) { return M.ROL_TXT[r] || r; }).join(' o '); }
  /* El despachador pregunta aqui antes de correr cualquier accion (clic o campo) */
  M.rolGuard = function (k, el, campo) {
    var roles = ROL_ACC[k];
    if (M.guardCal && !M.guardCal(k, el, campo)) { return false; }
    if (!roles || roles.indexOf(M.ME.rol) >= 0 || PROPIO[k]) { return true; }
    var que = ((el && (el.getAttribute('title') || el.textContent)) || '').replace(/\s+/g, ' ').trim().slice(0, 60);
    M.toast('Esta acci\u00f3n es de ' + rolesTxt(roles) + '. Usted entr\u00f3 como ' + M.ME.rolTxt + '.');
    F.rolBloq = (F.rolBloq || 0) + 1; F.rolBloqK = k;
    if (F.e && F.e.bitacora) { M.log(F.e, 'Acci\u00f3n bloqueada por rol: ' + M.ME.nombre + ' (' + M.ME.rolTxt + ') intent\u00f3 ' + (que ? '"' + que + '"' : 'cambiar un dato') + '; es de ' + rolesTxt(roles)); M.persist(); }
    if (campo) { if (F.e) { M.refreshFicha(); } else if (M.refreshAll) { M.refreshAll(); } }
    return false;
  };
  /* El socio del encargo o su suplente vigente; el gerente del encargo */
  M.esSocioDe = function (e) { if (M.ME.rol !== 'T-SOC') { return false; } var a = M.aprobadorDe ? M.aprobadorDe(e) : { socio: e.socioId }; return M.ME.id === a.socio || M.ME.id === a.suplente; };
  function socioTxt(e) { var a = M.aprobadorDe ? M.aprobadorDe(e) : { socio: e.socioId }; return M.user(a.socio).nombre + ' (socia del encargo)' + (a.suplente ? ' o su suplente vigente, ' + M.user(a.suplente).nombre : ''); }
  function negar(e, txt) { M.toast(txt); M.log(e, 'Intento bloqueado: ' + txt); M.persist(); return false; }

  /* =================== 2a. Compuerta C-AM: insumos del grupo para el informe maestro =================== */
  M.camHtml = function (e) {
    var g = M.gateAm(e), ins = M.amInsumos(e), a = e.amGate, abierta = g.estado !== 'Aprobada' && !cerrado(e);
    var html = '<div class="muted" style="font-size:12px;margin-bottom:8px">La decide <b>' + esc(M.user(e.socioId).nombre) + '</b> (socia del encargo). Sin C-AM aprobada el informe maestro no se redacta ni entra en la emisi\u00f3n.</div>';
    html += '<table class="dt rg-tbl" id="cam-tbl"><thead><tr><th>Insumo del grupo</th><th>Qu\u00e9 hay</th><th>Estado</th></tr></thead><tbody>' + ins.map(function (x) {
      return '<tr data-ins="' + x.c + '"><td class="ro"><b>' + x.c + '</b> ' + esc(x.txt) + '</td><td class="ro muted">' + esc(x.ok ? (x.det || 'Completo') : 'Falta ' + x.falta) + '</td><td class="ro">' + pill(x.ok ? 't-green' : x.duro ? 't-rose' : 't-amber', x.ok ? 'Completo' : x.duro ? 'Falta (bloquea)' : 'Falta') + '</td></tr>';
    }).join('') + '</tbody></table>';
    if (a && a.estado !== 'Pendiente') { html += '<div class="src-box" id="cam-dec" style="margin-top:8px">' + esc(g.motivo) + (a.estado === 'Aprobada' && a.nota ? '. Nota: ' + esc(a.nota) : '') + '</div>'; }
    if (abierta) {
      html += '<div class="fx" style="margin-top:8px"><div class="fld w6"><label>Nota de la decisi\u00f3n</label><input class="in" id="cam-nota" placeholder="Obligatoria si rechaza o si aprueba con insumos pendientes"></div></div>';
      html += '<div style="display:flex;gap:8px;margin-top:6px"><button class="btn btn-sm btn-primary" data-act="camApr" id="cam-apr">' + I('check') + 'Aprobar C-AM</button><button class="btn btn-sm" data-act="camRech" id="cam-rech">' + I('x') + 'Rechazar y pedir m\u00e1s insumos</button></div>';
    }
    return '<div class="sec full" id="cam" style="margin-top:12px"><div class="sec-h">' + I('gate') + '<h5>Compuerta C-AM \u00b7 \u00bfAlcanzan los insumos del grupo para el informe maestro?</h5><span class="sp"></span>' + pill(g.estado === 'Aprobada' ? 't-green' : g.estado === 'Rechazada' ? 't-rose' : 't-amber', g.estado, 'cam-est') + '</div>' + html + '</div>';
  };
  function camDecide(e) {
    if (!M.esSocioDe(e)) { return negar(e, 'Solo ' + socioTxt(e) + ' decide la compuerta C-AM. Usuario actual: ' + M.ME.rolTxt); }
    if (cerrado(e)) { M.toast('El encargo ya tiene versi\u00f3n publicada: C-AM no se cambia'); return false; }
    return true;
  }
  ACT.camApr = function () {
    var e = F.e, nota = (M.$('#cam-nota') ? M.$('#cam-nota').value : '').trim();
    if (!camDecide(e)) { return false; }
    var ins = M.amInsumos(e), duro = ins.filter(function (x) { return x.duro && !x.ok; }), pend = ins.filter(function (x) { return !x.ok && !x.duro; });
    if (duro.length) { M.toast('C-AM no se puede aprobar: falta ' + duro[0].falta + ' (RN-PT-33)'); return false; }
    if (pend.length && !nota) { M.$('#cam-nota').closest('.fld').classList.add('err'); M.toast('Hay insumos pendientes (' + pend.map(function (x) { return x.c; }).join(', ') + '): escriba en la nota por qu\u00e9 alcanzan, o rechace para pedirlos'); return false; }
    e.amGate = { estado: 'Aprobada', por: M.ME.id, f: hoy(), nota: nota, pend: pend.map(function (x) { return x.c; }) };
    M.log(e, 'Compuerta C-AM aprobada por ' + M.ME.nombre + ': insumos del grupo suficientes para el informe maestro' + (pend.length ? ', con pendientes (' + e.amGate.pend.join(', ') + '): ' + nota : nota ? '. Nota: ' + nota : ''));
    M.refreshFicha(); M.toast('C-AM aprobada: ya se puede redactar el informe maestro'); return true;
  };
  ACT.camRech = function () {
    var e = F.e, nota = (M.$('#cam-nota') ? M.$('#cam-nota').value : '').trim();
    if (!camDecide(e)) { return false; }
    if (!nota) { M.$('#cam-nota').closest('.fld').classList.add('err'); M.toast('Para rechazar escriba qu\u00e9 insumo del grupo falta'); return false; }
    e.amGate = { estado: 'Rechazada', por: M.ME.id, f: hoy(), nota: nota };
    M.log(e, 'Compuerta C-AM rechazada por ' + M.ME.nombre + ': ' + nota + '. Aviso a ' + M.user(e.gerenteId).nombre + ' (gerente) para pedir m\u00e1s insumos del grupo al cliente');
    M.refreshFicha(); M.toast('C-AM rechazada: el gerente pide m\u00e1s insumos del grupo'); return true;
  };

  /* =================== 2b. Compuerta C-EXT: consultas de la IA a fuentes externas =================== */
  var FUENTES = ['Base externa de comparables (simulada)', 'Tasas de mercado de referencia (simulado)'];
  M.extHtml = function (e) {
    if (M.ME.cara !== 'firma') { return ''; }
    var g = M.gateExt(e), x = e.ext, html = '<div class="muted" style="font-size:12px;margin-bottom:8px">Sin esta autorizaci\u00f3n la IA trabaja solo con el expediente del encargo. La pide el documentador o calidad; la deciden el socio o el gerente, y queda en la bit\u00e1cora.</div>';
    if (x) { html += '<div class="src-box" id="cext-dec">' + esc(g.motivo) + (x.estado !== 'Rechazada' ? '. Para: ' + esc(x.motivo) : '') + (x.usada ? ' \u00b7 usada el ' + fdIso(x.usada) : '') + '</div>'; }
    if (!cerrado(e) && (!x || x.estado === 'Rechazada')) {
      html += '<div class="fx" style="margin-top:8px"><div class="fld w3"><label>Fuente que se quiere consultar</label><select class="in" id="ext-fuente">' + FUENTES.map(function (f) { return '<option>' + f + '</option>'; }).join('') + '</select></div><div class="fld w6"><label>Para qu\u00e9 se necesita <span class="req">*</span></label><input class="in" id="ext-motivo" placeholder="Qu\u00e9 no est\u00e1 en el expediente y por qu\u00e9 hace falta"></div></div>';
      html += '<div style="display:flex;gap:8px;margin-top:6px"><button class="btn btn-sm" data-act="extPedir" id="ext-pedir">' + I('send') + 'Pedir autorizaci\u00f3n</button></div>';
    }
    if (x && x.estado === 'Pendiente' && !cerrado(e)) { html += '<div style="display:flex;gap:8px;margin-top:8px"><button class="btn btn-sm btn-primary" data-act="extAut" id="ext-aut">' + I('check') + 'Autorizar la consulta</button><button class="btn btn-sm" data-act="extRech" id="ext-rech">' + I('x') + 'Rechazar</button></div>'; }
    return '<div class="sec full" id="cext"><div class="sec-h">' + I('shield') + '<h5>Compuerta C-EXT \u00b7 Consultas de la IA a fuentes externas</h5><span class="sp"></span>' + pill(g.estado === 'Aprobada' ? 't-green' : g.estado === 'Pendiente' ? 't-amber' : g.estado === 'Rechazada' ? 't-rose' : 't-slate', g.estado, 'cext-est') + '</div>' + html + '</div>';
  };
  ACT.extPedir = function () {
    var e = F.e, mot = (M.$('#ext-motivo').value || '').trim(), fu = M.$('#ext-fuente').value;
    if (['T-DOC', 'T-QA'].indexOf(M.ME.rol) < 0) { return negar(e, 'La consulta externa la pide quien la necesita para su trabajo (documentador o calidad); el socio y el gerente la deciden. Usuario actual: ' + M.ME.rolTxt); }
    if (!mot) { M.$('#ext-motivo').closest('.fld').classList.add('err'); M.toast('Escriba para qu\u00e9 se necesita la consulta externa'); return false; }
    e.ext = { estado: 'Pendiente', pide: M.ME.id, f: hoy(), fuente: fu, motivo: mot };
    M.log(e, 'Consulta externa solicitada por ' + M.ME.nombre + ' (' + fu + '): ' + mot + '. Compuerta C-EXT pendiente del socio o del gerente');
    M.refreshFicha(); M.toast('Solicitud enviada: la deciden el socio o el gerente'); return true;
  };
  function extDecide(e) {
    var okRol = M.esSocioDe(e) || (M.ME.rol === 'T-GER' && (!e.gerenteId || e.gerenteId === M.ME.id));
    if (!okRol) { return negar(e, 'La compuerta C-EXT la deciden ' + socioTxt(e) + ' o ' + M.user(e.gerenteId).nombre + ' (gerente del encargo). Usuario actual: ' + M.ME.rolTxt); }
    if (!e.ext || e.ext.estado !== 'Pendiente') { M.toast('No hay una solicitud de consulta externa pendiente'); return false; }
    return true;
  }
  ACT.extAut = function () {
    var e = F.e; if (!extDecide(e)) { return false; }
    e.ext.estado = 'Aprobada'; e.ext.por = M.ME.id; e.ext.fDec = hoy();
    M.log(e, 'Compuerta C-EXT aprobada por ' + M.ME.nombre + ': la IA puede consultar ' + e.ext.fuente + ' para este encargo (solicit\u00f3 ' + M.user(e.ext.pide).nombre + ')');
    M.refreshFicha(); M.toast('C-EXT aprobada: la consulta externa queda autorizada'); return true;
  };
  ACT.extRech = function () {
    var e = F.e; if (!extDecide(e)) { return false; }
    M.promptModal('Rechazar la consulta externa', 'Motivo (queda en la bit\u00e1cora)', '', function (m) {
      e.ext.estado = 'Rechazada'; e.ext.por = M.ME.id; e.ext.fDec = hoy(); e.ext.nota = m;
      M.log(e, 'Compuerta C-EXT rechazada por ' + M.ME.nombre + ': ' + m + '. La IA no consulta fuentes externas'); M.refreshFicha(); M.toast('C-EXT rechazada: la IA sigue solo con el expediente');
    });
    return true;
  };

  /* =================== 3. Vigencia de la emision aprobada =================== */
  function H(s) { return M.sha(String(s)).slice(0, 12); }
  var HU_TXT = { matriz: 'la matriz de operaciones', vinculados: 'los vinculados', analisis: 'el an\u00e1lisis econ\u00f3mico', documento: 'el documento', maestro: 'el informe maestro', cbc: 'el pa\u00eds por pa\u00eds', paquete: 'el paquete de la DI' };
  M.emiHuella = function (e) {
    if (e.alcance.IL && M.docSync) { M.docSync(e); }
    var ops = (e.operaciones || []).map(function (o) { return [o.tipo, o.vinculadoId, o.monto || 0, o.principal || 0, o.tasa == null ? '' : o.tasa, o.metodo || '', o.pli || '', o.saldo == null ? '' : o.saldo, o.ded || '', o.nat || ''].join(','); }).join(';');
    var vin = (e.vinculados || []).map(function (v) { return [v.nombre, v.pais, v.tipoVinc, v.taxId, v.sinId ? 'sinId' : ''].join(','); }).join(';');
    var ana = [e.metodoIL || '', e.pliIL || '', e.justMetodo || '', JSON.stringify(e.descarte || {}), e.pliParte == null ? '' : e.pliParte, e.parteAn || 1, e.pliOrigen || '', e.cvParte || 0, e.activosParte || 0, e.ajusteConf ? e.ajusteConf.monto + ':' + e.ajusteConf.base : ''].concat((e.comparables || []).map(function (c) { return [c.nombre, c.valor, c.estado, c.fuente || ''].join(','); })).join(';');
    var doc = e.alcance.IL && e.doc ? M.docNodos(e).map(function (n) { var s = e.doc.nodos[n.c] || {}; return n.c + ':' + (s.estado || '') + ':' + (s.texto || ''); }).join('|') : '';
    return { matriz: H(ops), vinculados: H(vin), analisis: H(ana), documento: H(doc), maestro: e.alcance.IM && M.imHuella ? H(M.imHuella(e)) : '', cbc: e.alcance.CBC && M.cbcHuella ? H(M.cbcHuella(e)) : '', paquete: e.paquete ? e.paquete.estado + ':' + e.paquete.n : '' };
  };
  M.emiCambios = function (e) { var a = e.emiHuella; if (!a) { return []; } var b = M.emiHuella(e); return Object.keys(HU_TXT).filter(function (k) { return a[k] !== b[k]; }).map(function (k) { return HU_TXT[k]; }); };
  M.emiRevocar = function (e, motivo) {
    var quien = M.user(e.aprobadoPor);
    e.emiHist = (e.emiHist || []).concat([{ aprobo: e.aprobadoPor, f: hoy(), motivo: motivo }]);
    e.aprobadoPor = null; e.emiHuella = null; e.aprobSupl = null; e.aprobCel = null;
    M.log(e, 'C-EMI vuelve a Pendiente (RN-PT-105): ' + motivo + '. La aprobaci\u00f3n de ' + (quien ? quien.nombre : 'la socia') + ' queda sin efecto; aviso a ' + M.user(e.socioId).nombre);
    M.toast('C-EMI vuelve a Pendiente: ' + motivo + '. Aviso enviado a la socia');
  };
  var rcOrig = M.recalc;
  M.recalc = function (e) {
    rcOrig(e);
    if (!e.aprobadoPor || cerrado(e) || e.borrador) { return; }
    var c = M.emiCambios(e), f = c.length ? [] : M.emiFaltas(e);
    if (!c.length && !f.length) { return; }
    M.emiRevocar(e, c.length ? 'cambi\u00f3 ' + c.join(' y ') + ' despu\u00e9s de la aprobaci\u00f3n' : f[0] + ', despu\u00e9s de la aprobaci\u00f3n');
    rcOrig(e);
  };
  /* Aviso al gerente cuando la socia devuelve la emision desde el celular */
  function aviso() {
    var e = F.e, b = M.$('#f-body'); if (!e || !b || M.ME.cara !== 'firma' || M.$('#emi-dev')) { return; }
    if (e.emiDev && !e.aprobadoPor) { b.insertAdjacentHTML('afterbegin', '<div class="note amber" id="emi-dev" style="margin-bottom:12px">' + I('alert') + '<div><b>Emisi\u00f3n devuelta por ' + esc(M.user(e.emiDev.por).nombre) + '</b> el ' + fdIso(e.emiDev.f) + ' a las ' + esc(e.emiDev.h) + ': \u00ab' + esc(e.emiDev.txt) + '\u00bb. Corr\u00edjalo y pida de nuevo la aprobaci\u00f3n.</div></div>'); }
  }
  var rfOrig = M.refreshFicha; M.refreshFicha = function () { rfOrig(); aviso(); };
  var ftOrig = ACT.fTab; ACT.fTab = function (el) { var r = ftOrig(el); aviso(); return r; };
  var rbOrig = M.renderFichaBody; M.renderFichaBody = function () { rbOrig(); aviso(); };

  /* =================== Semilla: lo que ya estaba decidido en los encargos avanzados =================== */
  /* Deja un encargo con lo necesario para pedir la emision (lo usan la semilla y la preparacion de los casos) */
  M.emiListo = function (e) {
    if (e.alcance.IM) {
      if (!e.amGate) { e.amGate = { estado: 'Aprobada', por: e.socioId, f: (e.ag + 1) + '-07-06', nota: '' }; }
      var im = e.im = e.im || {}, cl = M.cliente(e.clienteId).nombre;
      im.idioma = im.idioma || 'es'; im.nodos = im.nodos || {};
      if (!im.delGrupo) {
        if (!(im.prod || []).length) { im.prod = [{ nombre: 'L\u00ednea principal', pct: 52 }, { nombre: 'L\u00ednea secundaria', pct: 23 }, { nombre: 'Servicios', pct: 12 }, { nombre: 'Repuestos', pct: 8 }, { nombre: 'Otros', pct: 5 }]; }
        if (!(im.intang || []).length && !im.sinIntang) { im.intang = [{ nombre: 'Marca del grupo', prop: (e.matriz || 'Matriz').replace(/\s*\([^)]*\)$/, '') }]; }
        im.finEnt = im.finEnt || (e.matriz || '').replace(/\s*\([^)]*\)$/, ''); im.finPais = im.finPais || ((/\(([^)]+)\)/.exec(e.matriz || '') || [])[1] || '');
        im.eeff = im.eeff || 'RI-90'; im.apa = im.apa || 'No hay';
        (M.IM_BLOQ || []).forEach(function (b) { var n = im.nodos[b[0]]; if (!n || n.estado !== 'Aprobado') { im.nodos[b[0]] = { estado: 'Aprobado', texto: 'Bloque ' + b[0] + ' del informe maestro de ' + cl + ', AG ' + e.ag + ', revisado y aprobado.', aprPor: e.docId, aprF: (e.ag + 1) + '-07-08' }; } });
      }
    }
    if (e.alcance.CBC) {
      var c = e.cbc = e.cbc || {}; c.rol = c.rol || (e.matrizColombiana ? 'matriz' : 'notifica'); c.jur = c.jur || [];
      var n = c.notif = c.notif || {}, m = /\(([^)]+)\)/.exec(e.matriz || '');
      n.rol = n.rol || (c.rol === 'notifica' ? 'otra' : c.rol); n.ent = n.ent || (e.matriz || '').replace(/\s*\([^)]*\)$/, ''); n.pais = n.pais || (m ? m[1] : 'Colombia'); n.tin = n.tin || 'TIN-000-DEMO'; n.fecha = n.fecha || e.ag + '-12-31';
    }
    if (e.alcance.DI && !e.correccion) { e.paquete = { estado: 'Generado', f: (e.paquete && e.paquete.f) || '2026-08-18', n: (e.operaciones || []).length }; }
  };
  function seed() {
    M.ENCARGOS.forEach(function (e) {
      if (e.borrador || !e.alcance) { return; }
      var col = M.COLUMNAS.indexOf(e.etapa);
      if (col >= 4 || e.presentado) { M.emiListo(e); }
      if (e.aprobadoPor && !e.emiHuella && !cerrado(e)) { e.emiHuella = M.emiHuella(e); }
    });
  }
  seed();
  var rmOrig = M.resetMem; M.resetMem = function () { rmOrig(); seed(); };
})();
