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
  permite(R_MET, 'bibNew bibEdit bibSave parAdd parRm parTar parTarFte param parOpc parUvtAnt parTipos parFijo parPaises parNuevo parBase rgFuente novParReab novParReabOk aceptarProp');
  permite(['T-MET', 'T-SOC'], 'novParFuente');
  permite(R_SOC, 'aprobarParams novParReabApr fArr fArrOk fAprobar novNaApr novNaRev novNaRevOk novArrRev novArrRevOk');
  permite(R_GES, 'opcionAplicar opcionAplicarOk vincSinId vincSinIdOk formNoAplica formAplicar newEncargo wz wzNit wzNext wzAddVinc wzV wzAddOp wzO wzCreate wzCli fActivar actOk saveProg dispararProg reenviarInv ' +
    'novRetiro novRetiroOk novReq novReqOk eqAsignar cifraEnc ' +
    'novVer novVerOk novReab novReabOk novNegar novNegarOk novRetOk expMover expMoverOk novUnir novRevAdm novRevAdmOk novTransf novTransfOk novObsReabrir novEeffcOk novEeffRev novVt novVtOk novRz novRzOk novTardOmit novArch novArchRest novEeffAcep');
  /* Lo que la nota 22 reserva a la socia del encargo */
  permite(R_SOC, 'novCanc novDeshacer novCorr novCorrOk novReducir');
  /* Suspender y reanudar: el socio, y el gerente solo si el ano lo permite (lo decide la accion) */
  permite(R_GES, 'novSusp novReanudar novOk recordarCliente');
  permite(R_GER, 'fPublicar novNa novNaOk');
  permite(R_SOC, 'dpCancelar dpCancelarOk');
  permite(R_VAL, 'formAceptar formDevolver formDevolverOk obsCampo obsCerrar brechaAdm brechaRech novKdmUS novUsd novCuadreOk');
  permite(R_DOC, 'ajConf ajConfOk pliOrigen pliUsar cifra enc1125 importMatriz importMatrizOk mtxConfirmar mtxConfirmarOk rmOpOk hdcCorr hdcCorrOk rgOcr rgOcrOk rgOcrNo op addOp rmOp vinc addVinc rmVinc vincUnir fPaquete toggleComp toggleCompOk addComp compEdit compSave compImp fc3 fc3Sug fc3Save pliParte ndGen ndRed docGenAll docTodas ndAcc ndFuente vfOk ndQuitar novEditNodo novEditSave novEditEncima novIaFallo novIaCifra');
  /* Como en el sistema real: aprueban una seccion el documentador, el gerente o el socio; verifican el documentador, el gerente o calidad */
  permite(['T-DOC', 'T-GER', 'T-SOC'], 'ndApr');
  permite(['T-DOC', 'T-GER', 'T-QA'], 'docVerif');
  permite(R_QA, 'newHallazgo saveHallazgo saveCierre closeHallazgo propCambio novVerQa novVerQaOk');
  permite(R_CLI, 'portalForm fval tval mval tblAdd tblRm fmulti fileUp fileRm formSubmit formEnviarOk brecha obsResp f2Plantilla f2Recargar f2Conf fileOtro fileOtroOk formPedir formPedirOk piClave piVer piPasskey piEntrar dlLink cargarAcuse acuseOk novUpCorte novUpRean novEeffcUp novEeffcEnv novDianUp novDianEnv novSopUp novSopEnv');
  permite(R_CADM, 'equipoInv eqSave eqSecs eqSecsOk eqAnular eqAnularOk eqQuitar eqQuitarOk');
  permite(R_MET, 'rgFecha rgRec');
  permite(R_GES, 'rgAlc rgCopiar rgCopiarOk');
  permite(R_VAL, 'rgGrupo rgGrupoDoc');
  permite(R_DOC, 'rgDir rgJnc rgJncAdj rgSeg rgSegDoc rgOcr rgOcrOk rgOcrNo rgHdc rgCom rgComPc rgPluri rgIaSug');
  permite(R_GES, 'imIdioma imTrad imGrupo cbcRol cbcIng');
  permite(R_DOC, 'imGen imApr imFuente imGrupoDoc imProdMat imProd imSinInt imSinIntMot imIntAdd imFin imEeff imApa cbcAdd cbcJ cbcF6 cbcN cbcQuitar cbcMoneda cbcEnt cbcEntOk cbcEntQuitar');
  permite(R_DOC, 'xmlChk xcDesc xcRegen xcCargar xcFile');
  permite(R_GES, 'amPedir');
  permite(R_SOC, 'spAdd spSave spRev amApr amOk amDev amDevOk');
  /* Compuertas con decision humana */
  permite(R_SOC, 'camApr camDev camDevOk');
  permite(['T-DOC', 'T-QA'], 'extPedir');
  permite(R_GES, 'extAut extRech');
  M.ROL_TXT = { 'T-MET': 'metodolog\u00eda', 'T-GER': 'gerente', 'T-SOC': 'socio', 'T-DOC': 'documentador', 'T-QA': 'calidad', 'C-ADM': 'administrador del cliente', 'C-COL': 'colaborador del cliente' };
  /* Acciones que explican su propio bloqueo con la regla del caso (no con el aviso general) */
  var PROPIO = {};
  ('parAdd parRm parTar parTarFte param parOpc parUvtAnt parTipos parFijo parPaises parNuevo parBase rgFuente rgFecha rgRec novParReab novParReabOk novParFuente opcionAplicar opcionAplicarOk ptRoles ptRol ' +
    'aceptarProp aprobarParams bibNew cbcAdd cbcF6 cbcIng cbcJ cbcN cbcRol cbcQuitar cbcMoneda cbcEnt cbcEntOk cbcEntQuitar closeHallazgo fActivar fAprobar fArr fArrOk fPublicar formAplicar formEnviarOk formNoAplica formSubmit ' +
    'imApa imApr imEeff imFin imFuente imGen imGrupo imGrupoDoc imIdioma imIntAdd imProd imProdMat imSinInt imSinIntMot imTrad newEncargo novParReabApr novReab novVer rgAlc rgCopiar spAdd ' +
    'novSusp novReanudar novCanc novDeshacer novOk recordarCliente novNa novNaOk novNaApr novNaRev novNaRevOk novArrRev novArrRevOk novCorr novCorrOk novReq novReqOk dpCancelar dpCancelarOk eqAsignar cifraEnc novReducir cargarAcuse acuseOk camApr camDev camDevOk extPedir extAut extRech extRechOk compImp saveCierre fPaquete parIaAgente').split(' ').forEach(function (k) { PROPIO[k] = 1; });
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
  function socioTxt(e) { var a = M.aprobadorDe ? M.aprobadorDe(e) : { socio: e.socioId }; return M.user(a.socio).nombre + ' (socio del encargo)' + (a.suplente ? ' o su suplente vigente, ' + M.user(a.suplente).nombre : ''); }
  function negar(e, txt) { M.toast(txt); M.log(e, 'Intento bloqueado: ' + txt); M.persist(); return false; }

  /* =================== 2a. Compuerta C-AM: insumos del grupo (bloque PtGrupo del sistema real) =================== */
  function amProp(e) { var g = e.grupoDoc || {}; return { ultima: g.ultima || '', directa: g.directa || '', soporte: g.soporte || '' }; }
  function paisDe(t) { var m = /\(([^)]+)\)\s*$/.exec(t || ''); return m ? m[1] : ''; }
  function llano(t) { return String(t || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').trim(); }
  /* Lo que impide aprobar (PtInsumos.FaltasAm) */
  M.amFaltas = function (e) {
    var p = amProp(e), f6 = e.forms && e.forms.F6, out = [];
    if (f6 && f6.estado !== 'Aceptado' && f6.estado !== 'No aplica' && !f6.na) { out.push('el F6 (grupo) est\u00e1 sin aceptar'); }
    if (!p.ultima) { out.push('falta la matriz \u00faltima del grupo (RN-PT-33)'); }
    if (!p.directa) { out.push('falta la matriz directa (RN-PT-33)'); }
    if (!p.soporte) { out.push('falta el soporte de la propiedad (RN-PT-33)'); }
    return out;
  };
  M.amNoDecide = function (e) {
    if (M.ME.rol !== 'T-SOC') { return 'Solo el socio del encargo decide el informe maestro (C-AM). Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt); }
    if (!e.socioId) { return 'Asigne primero el socio del encargo'; }
    return M.esSocioDe(e) ? '' : 'Solo ' + M.user(e.socioId).nombre + ', socio de este encargo, o su suplente vigente decide el informe maestro (C-AM)';
  };
  function amDecisiones(e) {
    var a = e.amGate || {}, d = (e.amHist || []).slice(), u = d[d.length - 1];
    if (a.estado === 'Aprobada' && !(u && u.a === 'Aprobada')) { var p = amProp(e); d.push({ a: 'Aprobada', nota: a.nota || 'Matriz \u00faltima ' + p.ultima + '; matriz directa ' + p.directa, por: a.por, f: a.f }); }
    return d.reverse();
  }
  M.camHtml = function (e) {
    var g = M.gateAm(e), apr = g.estado === 'Aprobada', ro = cerrado(e) || !!(M.encSoloLectura && M.encSoloLectura(e)) || !!e.borrador;
    var falt = M.amFaltas(e), no = M.amNoDecide(e), escribe = !ro && ['T-DOC', 'T-GER', 'T-SOC'].indexOf(M.ME.rol) >= 0, p = amProp(e);
    var f6 = e.forms && e.forms.F6, pais = f6 && f6.datos && f6.datos.paisMatriz, pm = paisDe(p.ultima), dist = !!(pais && pm && llano(pais) !== llano(pm));
    var html = '<div class="sec full" id="cam" style="margin-top:12px"><div class="sec-h">' + I('lock') + '<h5>Compuerta C-AM: insumos del grupo</h5>' + pill(apr ? 't-green' : 't-amber', apr ? 'Aprobada' : 'Pendiente', 'cam-est') + '<span class="sp"></span>' +
      (!ro && !no ? '<button class="btn btn-sm" data-act="camDev" id="cam-dev">Devolver</button>' + (apr ? '' : '<button class="btn btn-sm btn-primary" data-act="camApr" id="cam-apr"' + (falt.length ? ' disabled' : '') + '>Aprobar C-AM</button>') : '') + '</div>';
    html += '<div class="fx"><div class="fld w3"><label for="cam-ultima">Matriz \u00faltima del grupo</label><input class="in" id="cam-ultima" maxlength="200" data-on="change:rgGrupo" data-f="ultima" value="' + esc(p.ultima) + '"' + (escribe ? '' : ' disabled') + '></div>' +
      '<div class="fld w3"><label for="cam-directa">Matriz directa del cliente</label><input class="in" id="cam-directa" maxlength="200" data-on="change:rgGrupo" data-f="directa" value="' + esc(p.directa) + '"' + (escribe ? '' : ' disabled') + '></div></div>';
    if (pais) { html += '<div class="' + (dist ? 'note amber' : 'src') + '" id="cam-pais" data-distinto="' + (dist ? '1' : '0') + '" style="margin:6px 0 8px"><div>Pa\u00eds de la matriz seg\u00fan el F6 del cliente: <b>' + esc(pais) + '</b>.' + (dist ? ' No coincide con el de la matriz \u00faltima: acl\u00e1relo con el cliente. El informe usa el de la matriz \u00faltima y deja una marca por validar.' : '') + '</div></div>'; }
    html += '<div class="obl-row" id="cam-soporte" style="flex-wrap:wrap"><b>Soporte de la propiedad</b><span>' + esc(p.soporte || 'Sin cargar') + '</span><span class="sp"></span>' + (escribe ? '<button class="btn btn-sm" data-act="rgGrupoDoc" id="cam-sop">' + (p.soporte ? 'Reemplazar' : 'Cargar') + '</button>' : '') + '</div>';
    if (falt.length) { html += '<div class="note amber" id="cam-faltas" style="margin-top:8px">' + I('alert') + '<div><b>Para aprobar C-AM:</b>' + falt.map(function (x) { return '<div>' + esc(x) + '</div>'; }).join('') + '</div></div>'; }
    if (!ro && M.ME.rol === 'T-SOC' && no) { html += '<div class="src" id="cam-no" style="margin-top:6px">' + esc(no) + '</div>'; }
    html += amDecisiones(e).map(function (x) { return '<div class="obl-row" data-am="' + x.a + '" style="flex-wrap:wrap">' + pill(x.a === 'Aprobada' ? 't-green' : 't-rose', x.a) + '<span style="overflow-wrap:anywhere">' + esc(x.nota || '') + '</span><span class="sp"></span><span class="src">' + esc((M.user(x.por) || {}).nombre || '') + (x.f ? ', ' + fdIso(x.f) : '') + '</span></div>'; }).join('');
    return html + '<div class="src-box">Autoriza redactar el informe maestro. Cambiar la propiedad del grupo o reabrir el F6 deja la aprobaci\u00f3n sin efecto (RN-PT-33).</div></div>';
  };
  function camDecide(e) {
    var no = M.amNoDecide(e); if (no) { return negar(e, no); }
    if (e.borrador || (M.encSoloLectura && M.encSoloLectura(e))) { M.toast('El encargo est\u00e1 ' + String(M.encEstado ? M.encEstado(e) : 'cerrado').toLowerCase()); return false; }
    if (cerrado(e)) { M.toast('El encargo ya tiene versi\u00f3n publicada: C-AM no se cambia'); return false; }
    if (!e.alcance.IM) { M.toast('Este encargo no est\u00e1 obligado a informe maestro'); return false; }
    return true;
  }
  function avisoA(e, ids, asunto, texto) { var n = ids.filter(function (u, i, l) { return u && l.indexOf(u) === i; }).map(function (u) { return M.user(u).nombre; }); if (n.length) { M.log(e, 'Aviso a ' + n.join(' y ') + ': ' + e.codigo + ': ' + asunto + '. ' + texto); } }
  ACT.camApr = function () {
    var e = F.e;
    if (!camDecide(e)) { return false; }
    if (M.gateAm(e).estado === 'Aprobada') { M.toast('C-AM ya fue aprobada por ' + M.user(e.amGate.por).nombre); return true; }
    var falt = M.amFaltas(e), p = amProp(e);
    if (falt.length) { var t = 'C-AM bloqueada: ' + falt.join('; '); M.toast(t); M.log(e, 'Intento bloqueado: ' + t); M.persist(); return false; }
    var nota = 'Matriz \u00faltima ' + p.ultima + '; matriz directa ' + p.directa;
    e.amGate = { estado: 'Aprobada', por: M.ME.id, f: hoy(), nota: nota, huella: p };
    e.amHist = (e.amHist || []).concat([{ a: 'Aprobada', nota: nota, por: M.ME.id, f: hoy() }]);
    M.log(e, 'Compuerta C-AM aprobada: matriz \u00faltima ' + p.ultima + ', matriz directa ' + p.directa + '. Se puede redactar el informe maestro');
    avisoA(e, [e.docId, e.gerenteId], 'ya se puede redactar el informe maestro', M.ME.nombre + ' aprob\u00f3 la compuerta C-AM.');
    M.persist(); M.refreshFicha(); M.toast('Compuerta C-AM aprobada: matriz \u00faltima ' + p.ultima + ', matriz directa ' + p.directa + '. Se puede redactar el informe maestro'); return true;
  };
  ACT.camDev = function () {
    var e = F.e;
    if (!camDecide(e)) { return false; }
    M.ptMotivo('Devolver los insumos del grupo', 'El gerente y el documentador reciben el motivo.', 'Devolver', 'camDevOk');
    return true;
  };
  ACT.camDevOk = function () {
    var e = F.e;
    if (!camDecide(e)) { M.closeModal(); return false; }
    if (e.aprobadoPor) { return M.ptMotivoErr('La emisi\u00f3n ya est\u00e1 aprobada: devuelva primero C-EMI'); }
    var m = M.ptMotivoVal(null, 'Escriba el motivo de la devoluci\u00f3n: lo ven el gerente y el documentador'); if (!m) { return false; }
    e.amHist = (e.amHist || []).concat([{ a: 'Devuelta', nota: m, por: M.ME.id, f: hoy() }]);
    e.amGate = { estado: 'Pendiente', devuelta: { por: M.ME.id, f: hoy(), motivo: m } };
    M.log(e, 'Compuerta C-AM devuelta por el socio: ' + m);
    avisoA(e, [e.gerenteId, e.docId], 'insumos del grupo devueltos', M.ME.nombre + ' devolvi\u00f3 C-AM: ' + m);
    if (M.flujoDevolverAm) { M.flujoDevolverAm(e); }
    M.closeModal(); M.persist(); M.refreshFicha(); M.toast('Compuerta C-AM devuelta por el socio: ' + m); return true;
  };
  /* La aprobacion vale para la propiedad del grupo que el socio vio: si cambia, C-AM vuelve a Pendiente sola */
  function amAsegurar(e) { var a = e && e.amGate; if (a && a.estado === 'Aprobada' && !a.huella) { a.huella = amProp(e); } }
  M.camRevisar = function (e) {
    var a = e && e.amGate; if (!a || a.estado !== 'Aprobada' || !a.huella) { return false; }
    var p = amProp(e), que = [a.huella.ultima !== p.ultima && 'cambi\u00f3 la matriz \u00faltima', a.huella.directa !== p.directa && 'cambi\u00f3 la matriz directa', a.huella.soporte !== p.soporte && 'cambi\u00f3 el soporte de la propiedad'].filter(Boolean).join(', ');
    if (!que) { return false; }
    e.amHist = amDecisiones(e).reverse().concat([{ a: 'Sin efecto', nota: que, por: M.ME.id, f: hoy() }]);
    e.amGate = { estado: 'Pendiente' };
    M.log(e, 'C-AM vuelve a Pendiente: ' + que);
    avisoA(e, [e.socioId], 'hay que volver a aprobar C-AM', 'La aprobaci\u00f3n qued\u00f3 sin efecto: ' + que + '.');
    if (M.flujoDevolverAm) { M.flujoDevolverAm(e); }
    M.persist(); if (F.e === e && M.$('#f-body')) { M.refreshFicha(); } M.toast('C-AM vuelve a Pendiente: ' + que); return true;
  };
  var rgG0 = M.ON.rgGrupo, rgD0 = ACT.rgGrupoDoc;
  M.ON.rgGrupo = function (el) { var e = F.e; amAsegurar(e); var r = rgG0(el); M.camRevisar(e); return r; };
  ACT.rgGrupoDoc = function (el) { var e = F.e; amAsegurar(e); var r = rgD0(el); M.camRevisar(e); return r; };

  /* =================== 2b. Consulta a fuentes externas (C-EXT): la pide una persona y la deciden el socio o el gerente =================== */
  M.extHtml = function (e) {
    if (M.ME.cara !== 'firma') { return ''; }
    var g = M.gateExt(e), x = e.ext, exige = !!M.opcion(e.ag, 'ConsultaAntesDeCargar'), pide = ['T-DOC', 'T-QA'].indexOf(M.ME.rol) >= 0 && !cerrado(e), decide = ['T-SOC', 'T-GER'].indexOf(M.ME.rol) >= 0 && !cerrado(e);
    var est = !exige ? 'No se exige este a\u00f1o' : g.estado === 'Aprobada' ? 'Autorizada' : g.estado === 'Pendiente' ? 'Por decidir' : 'Sin autorizar', html = '';
    (e.extAnt || []).concat(x ? [x] : []).forEach(function (c, i, l) {
      var ult = i === l.length - 1, nom = c.estado === 'Pendiente' ? 'Pedida' : c.estado;
      html += '<div class="obl-row" data-consulta="' + (c.n || i + 1) + '" style="flex-wrap:wrap">' + pill(c.estado === 'Aprobada' ? 't-green' : c.estado === 'Rechazada' ? 't-rose' : 't-amber', nom) + '<b>N.\u00ba ' + (c.n || i + 1) + ' \u00b7 ' + esc(c.fuente) + '</b><span>' + esc(c.motivo) + '</span><span class="src"' + (ult ? ' id="cext-dec"' : '') + '>Pide ' + esc(M.user(c.pide).nombre) + ', ' + fdIso(c.f) + (c.por ? '. Decide ' + esc(M.user(c.por).nombre) + ', ' + fdIso(c.fDec) + (c.nota ? ': ' + esc(c.nota) : '') : '') + (c.usada ? '. Usada el ' + fdIso(c.usada) : '') + '</span><span class="sp"></span>' +
        (ult && c.estado === 'Pendiente' && decide ? '<button class="btn btn-sm btn-primary" data-act="extAut" id="ext-aut">Aprobar</button><button class="btn btn-sm" data-act="extRech" id="ext-rech">Rechazar</button>' : '') + '</div>';
    });
    if (pide && (!x || x.estado === 'Rechazada')) {
      html += '<div class="fx" style="margin-top:8px"><div class="fld w3"><label for="ext-fuente">Fuente que se va a consultar <span class="req">*</span></label><input class="in" id="ext-fuente" maxlength="200" value="Base externa de comparables"></div><div class="fld w6"><label for="ext-motivo">\u00bfPara qu\u00e9? <span class="req">*</span></label><input class="in" id="ext-motivo" maxlength="500"></div></div>';
      html += '<div style="display:flex;gap:8px;margin-top:6px"><button class="btn btn-sm" data-act="extPedir" id="ext-pedir">Pedir autorizaci\u00f3n</button></div>';
    }
    html += '<div class="src-box">La piden el documentador o calidad y la deciden el socio o el gerente. Los comparables que se escriben a mano no la necesitan.</div>';
    return '<div class="sec full" id="cext"><div class="sec-h">' + I('lock') + '<h5>Consulta a fuentes externas (C-EXT)</h5><span class="sp"></span>' + pill(est === 'Autorizada' || !exige ? 't-green' : 't-amber', est, 'cext-est') + '</div>' + html + '</div>';
  };
  ACT.extPedir = function () {
    var e = F.e, mot = ((M.$('#ext-motivo') || {}).value || '').trim(), fu = ((M.$('#ext-fuente') || {}).value || '').trim();
    if (['T-DOC', 'T-QA'].indexOf(M.ME.rol) < 0) { return negar(e, 'La consulta externa la piden el documentador o calidad. Usuario actual: ' + M.ME.rolTxt); }
    if (!fu) { M.$('#ext-fuente').closest('.fld').classList.add('err'); M.toast('Escriba qu\u00e9 fuente externa se va a consultar'); return false; }
    if (!mot) { M.$('#ext-motivo').closest('.fld').classList.add('err'); M.toast('Escriba para qu\u00e9 se necesita la consulta'); return false; }
    var n = (e.extAnt || []).length + 1; if (e.ext) { (e.extAnt = e.extAnt || []).push(e.ext); n = e.extAnt.length + 1; }
    e.ext = { n: n, estado: 'Pendiente', pide: M.ME.id, f: hoy(), fuente: fu, motivo: mot };
    M.log(e, 'C-EXT n.\u00ba ' + n + ' pedida: ' + fu + '. Motivo: ' + mot);
    M.refreshFicha(); M.toast('Consulta pedida: la deciden el socio o el gerente'); return true;
  };
  function extDecide(e) {
    var okRol = M.esSocioDe(e) || (M.ME.rol === 'T-GER' && (!e.gerenteId || e.gerenteId === M.ME.id));
    if (!okRol) { return negar(e, 'La consulta externa la autorizan el socio o el gerente. Usuario actual: ' + M.ME.rolTxt); }
    if (!e.ext || e.ext.estado !== 'Pendiente') { M.toast('Esa consulta ya se decidi\u00f3'); return false; }
    return true;
  }
  ACT.extAut = function () {
    var e = F.e; if (!extDecide(e)) { return false; }
    e.ext.estado = 'Aprobada'; e.ext.por = M.ME.id; e.ext.fDec = hoy();
    M.log(e, 'C-EXT n.\u00ba ' + (e.ext.n || 1) + ' aprobada: ' + e.ext.fuente);
    M.refreshFicha(); M.toast('Consulta externa aprobada'); return true;
  };
  ACT.extRech = function () {
    var e = F.e; if (!extDecide(e)) { return false; }
    M.ptMotivo('Rechazar la consulta externa', esc(e.ext.fuente), 'Rechazar', 'extRechOk'); return true;
  };
  ACT.extRechOk = function () {
    var e = F.e; if (!extDecide(e)) { return false; }
    var m = M.ptMotivoVal('', 'Escriba el motivo del rechazo'); if (!m) { return false; }
    e.ext.estado = 'Rechazada'; e.ext.por = M.ME.id; e.ext.fDec = hoy(); e.ext.nota = m;
    M.log(e, 'C-EXT n.\u00ba ' + (e.ext.n || 1) + ' rechazada: ' + e.ext.fuente + '. Motivo: ' + m); M.closeModal(); M.refreshFicha(); M.toast('Consulta externa rechazada'); return true;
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
    e.emiHist = (e.emiHist || []).concat([{ aprobo: e.aprobadoPor, fAprob: e.emiF || '', v: (e.doc && e.doc.nextV) || 1, f: hoy(), motivo: motivo }]);
    e.aprobadoPor = null; e.emiHuella = null; e.aprobSupl = null; e.aprobCel = null;
    M.log(e, 'C-EMI vuelve a Pendiente (RN-PT-105): ' + motivo + '. La aprobaci\u00f3n de ' + (quien ? quien.nombre : 'el socio') + ' queda sin efecto; aviso a ' + M.user(e.socioId).nombre);
    M.toast('C-EMI vuelve a Pendiente: ' + motivo + '. Aviso enviado al socio');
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
    if (e.alcance.DI && !e.correccion) { e.paquete = { estado: 'Generado', f: (e.paquete && e.paquete.f) || '2026-08-18', n: (e.operaciones || []).length, num: (e.paquete && e.paquete.num) || 1, concepto: 1, por: M.user('u-doc').nombre }; e.paquete.xml = M.xmlNombre(e); e.paquete.regs = M.reg1125(e).map(function (g) { return g.at; }); if (!e.mtxConf) { e.mtxConf = { por: M.user('u-doc').nombre, f: e.paquete.f, motivo: '' }; } }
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
