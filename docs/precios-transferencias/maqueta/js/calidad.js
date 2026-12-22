/* =====================================================================
   MAQUETA Precios de Transferencia - CALIDAD, ESTADOS Y ROLES
   1. Hallazgos de calidad como los pide el requerimiento (nota 09):
      codigo C{capa}-{n}, capa C1 a C6, severidad A a D, cuatro estados,
      semaforo de calidad y revision por rondas con informe y matriz.
   2. Estado del encargo (nota 10, seccion 7): once estados y dos
      laterales, calculados con lo que ya paso en el encargo; estado de
      cada obligacion.
   3. Cierre (lo firma la socia del encargo) y archivo (lo hace el worker).
   4. Roles que faltaban: lector del cliente, invitado externo,
      administrador de plataforma y soporte.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON, F = M.F, ROL = M.ROL_ACC;
  var OBL = ['DI', 'IL', 'IM', 'CBC'];
  function hoy() { return M.iso(M.TODAY); }
  function fdIso(s) { return s ? M.fd(M.parseIso(s)) : ''; }
  function pill(cls, t, id) { return '<span class="pill ' + cls + '"' + (id ? ' id="' + id + '"' : '') + '>' + t + '</span>'; }
  function permite(roles, nombres) { nombres.split(' ').forEach(function (n) { ROL[n] = roles; }); }
  function propio(nombres) { nombres.split(' ').forEach(function (n) { M.ROL_PROPIO[n] = 1; }); }
  function negar(e, txt) { M.toast(txt); if (e) { M.log(e, 'Intento bloqueado: ' + txt); } M.persist(); return false; }
  function socioTxt(e) { var a = M.aprobadorDe ? M.aprobadorDe(e) : { socio: e.socioId }; return M.user(a.socio).nombre + ' (socia del encargo)' + (a.suplente ? ' o su suplente vigente, ' + M.user(a.suplente).nombre : ''); }
  function modal(titulo, body, pie, tam) { M.modal('<div class="modal-head"><h3>' + titulo + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button>' + pie + '</div>', tam || 'sm'); }

  M.ROL_TXT['C-LEC'] = 'lector del cliente'; M.ROL_TXT['C-INV'] = 'invitado externo';
  M.ROL_TXT['T-ADM'] = 'administrador de plataforma'; M.ROL_TXT['T-SOP'] = 'soporte';

  /* =================== 1. Hallazgos de calidad =================== */
  M.HZ_SEV = { A: 'cr\u00edtico', B: 'mayor', C: 'menor', D: 'observaci\u00f3n' };
  M.HZ_CAPAS = ['C1', 'C2', 'C3', 'C4', 'C5', 'C6'];
  /* El protocolo que nombra las capas no fue entregado: solo se conocen C4 y C6 */
  var CAPA_TXT = { C4: 'unidad de entidad', C6: 'consultas externas' };
  M.hzCapaTxt = function (c) { return c + ' \u00b7 ' + (CAPA_TXT[c] || 'nombre por definir con la firma'); };
  function hz(e, id) { return (e.hallazgos || []).filter(function (y) { return y.id === id; })[0]; }
  function nuevoCod(e, capa) { var n = (e.hallazgos || []).reduce(function (a, x) { return Math.max(a, x.cod && x.cod.indexOf(capa + '-') === 0 ? +x.cod.slice(capa.length + 1) : 0); }, 0); return capa + '-' + (n + 1); }
  function nom(x) { return x.cod || 'sin capa'; }
  function capaOk(e, capa) {
    if (M.HZ_CAPAS.indexOf(capa) < 0) { M.toast('Elija la capa del hallazgo (C1 a C6)'); return false; }
    if (capa === 'C6' && !e.ext) { M.toast('C6 es la capa de consultas externas: solo aplica si el encargo tuvo una consulta externa (compuerta C-EXT)'); return false; }
    return true;
  }
  /* Semaforo de calidad (RN-PT-92): rojo con un A sin resolver; amarillo sin A y con algun B; verde con solo C o D */
  M.hzSem = function (e) {
    var ab = (e.hallazgos || []).filter(M.hzAbierto), n = function (s) { return ab.filter(function (x) { return x.sev === s; }).length; };
    return { c: n('A') ? 'rojo' : n('B') ? 'amarillo' : 'verde', A: n('A'), B: n('B'), C: n('C'), D: n('D'), n: ab.length,
      txt: n('A') ? n('A') + ' hallazgo(s) A sin resolver' : n('B') ? 'sin A y con ' + n('B') + ' hallazgo(s) B' : ab.length ? 'solo hallazgos C o D por resolver' : 'sin hallazgos por resolver' };
  };
  function estadosDe(e) { var o = {}; (e.hallazgos || []).forEach(function (x) { o[x.id] = x.estado; }); return o; }

  /* ---- Revision por rondas: cada ronda deja informe y matriz, y vale mientras nada cambie ---- */
  var SEMBRANDO = false;
  M.revHuella = function (e) { return (e.alcance.IL && M.emiHuella ? M.emiHuella(e).documento : '') + '|' + (e.hallazgos || []).map(function (x) { return x.id + ':' + x.estado; }).join(','); };
  M.revUlt = function (e) { var r = e.revisiones || []; return r[r.length - 1] || null; };
  M.revCambio = function (e) {
    var u = M.revUlt(e); if (!u) { return ''; }
    var a = u.huella.split('|'), b = M.revHuella(e).split('|');
    return a[0] !== b[0] ? 'cambi\u00f3 el documento' : a[1] !== b[1] ? 'cambi\u00f3 el estado de los hallazgos' : '';
  };
  /* Lo que le falta a la revision de calidad para que la emision se pueda aprobar (solo con informe local) */
  M.revFalta = function (e) {
    if (SEMBRANDO || !e.alcance || !e.alcance.IL) { return ''; }
    var u = M.revUlt(e);
    if (!u) { return 'falta la revisi\u00f3n de calidad: Calidad no ha emitido el informe de revisi\u00f3n'; }
    var c = M.revCambio(e);
    return c ? 'la revisi\u00f3n de calidad ' + u.n + ' qued\u00f3 sin efecto: ' + c + ' despu\u00e9s del informe' : '';
  };
  /* Semilla y preparacion de los casos: deja emitida la revision de un encargo que ya la tuvo */
  M.revListo = function (e, forzar) {
    if (!e.alcance || !e.alcance.IL || e.borrador) { return; }
    if (!forzar && !(e.aprobadoPor || e.presentado || (M.docEstado && ['Candidato', 'Publicado'].indexOf(M.docEstado(e)) >= 0))) { return; }
    if (M.revUlt(e) && !M.revCambio(e)) { return; }
    var q = M.hzSem(e);
    e.revisiones = (e.revisiones || []).concat([{ n: (e.revisiones || []).length + 1, por: e.qaId || 'u-qa', f: hoy(), huella: M.revHuella(e), sem: q.c, ab: { A: q.A, B: q.B, C: q.C, D: q.D }, total: (e.hallazgos || []).length, estados: estadosDe(e), previa: true }]);
  };
  var el0 = M.emiListo; M.emiListo = function (e) { el0(e); M.revListo(e); };
  function sembrar() { M.ENCARGOS.forEach(function (e) { if (e.alcance && !e.borrador && (M.COLUMNAS.indexOf(e.etapa) >= 4 || e.presentado)) { M.revListo(e); } }); }
  sembrar();
  var rm0 = M.resetMem; M.resetMem = function () { SEMBRANDO = true; try { rm0(); } finally { SEMBRANDO = false; } sembrar(); };

  function linea(k, v) { return '<br><span class="muted" style="font-size:11.5px"><b>' + k + ':</b> ' + h(v) + '</span>'; }
  function hzRow(e, x) {
    var sevT = { A: 't-rose', B: 't-amber', C: 't-slate', D: 't-blue' }[x.sev] || 't-slate', det = '';
    if (x.ubic) { det += linea('D\u00f3nde', x.ubic); }
    if (x.evid) { det += linea('La evidencia dice', x.evid); }
    if (x.efecto) { det += linea('Efecto en la defensibilidad', x.efecto); }
    if (x.corr) { det += linea('Correcci\u00f3n propuesta', x.corr); }
    if (x.parcial) { det += linea('Cierre parcial', x.parcial.ev + ' \u00b7 falta: ' + x.parcial.falta); }
    if (x.evidencia) { det += linea('Evidencia de la correcci\u00f3n', x.evidencia); }
    if (x.acep) { det += linea('Aceptado con motivaci\u00f3n por ' + M.user(x.acep.por).nombre + ' el ' + fdIso(x.acep.f), x.acep.motivo); }
    var cod = x.cod ? '<b class="code" data-hzcod="' + x.cod + '" title="' + h(M.hzCapaTxt(x.capa)) + '">' + x.cod + '</b> '
      : '<select class="in" style="width:auto;display:inline-block;padding:2px 6px;font-size:11.5px" data-on="change:hzCapa" data-id="' + x.id + '" id="hz-capa-' + x.id + '" title="El sistema lo abri\u00f3 sin capa: la asigna Calidad"><option value="">Capa por asignar</option>' + M.HZ_CAPAS.map(function (c) { return '<option value="' + c + '">' + h(M.hzCapaTxt(c)) + '</option>'; }).join('') + '</select> ';
    var acc = x.estado === 'Cerrado' ? pill('t-green', 'Cerrado') : x.estado === 'Aceptado con motivaci\u00f3n' ? pill('t-violet', 'Aceptado con motivaci\u00f3n')
      : (x.estado === 'Parcial' ? pill('t-amber', 'Parcial') : '') + '<button class="btn btn-sm" data-act="closeHallazgo" data-id="' + x.id + '">Cerrar</button>' +
        (x.estado === 'Abierto' ? '<button class="btn btn-sm" data-act="hzParcial" data-id="' + x.id + '" id="hz-par-' + x.id + '" title="Se corrigi\u00f3 una parte: lo marca Calidad">Parcial</button>' : '') +
        '<button class="btn btn-sm btn-ghost" data-act="hzAceptar" data-id="' + x.id + '" id="hz-acep-' + x.id + '" title="Aceptar con motivaci\u00f3n: lo decide la socia del encargo">Aceptar</button>';
    return '<div class="obl-row" data-hz="' + x.id + '" data-est="' + x.estado + '"><span class="pill ' + sevT + '" title="Severidad ' + x.sev + ': ' + (M.HZ_SEV[x.sev] || '') + '">' + x.sev + '</span><span>' + cod + h(x.txt) + ' <span class="src">' + x.ri + '</span>' + (x.tipo ? ' <span class="src" title="Tipo de hallazgo">' + x.tipo + '</span>' : '') + det + '</span><span class="sp"></span>' + acc + '</div>';
  }
  M.hzSecHtml = function (e) {
    var hs = e.hallazgos || [], q = M.hzSem(e), u = M.revUlt(e), cam = u ? M.revCambio(e) : '';
    var html = '<div class="sec" id="hz-sec"><div class="sec-h">' + I('alert') + '<h5>Hallazgos de calidad</h5>' + pill({ rojo: 't-rose', amarillo: 't-amber', verde: 't-green' }[q.c], 'Calidad: ' + q.c, 'hz-sem') + '<span class="sp"></span><button class="btn btn-sm" data-act="newHallazgo" id="hz-new">' + I('plus') + 'Hallazgo</button>' +
      (e.alcance.IL ? '<button class="btn btn-sm" data-act="hzInforme" id="hz-inf">' + I('file') + 'Emitir informe de revisi\u00f3n</button>' : '') + '</div>';
    html += '<div class="muted" id="hz-nota" style="font-size:11.5px;margin-bottom:6px">Sem\u00e1foro de calidad (RN-PT-92): ' + h(q.txt) + '. Severidad: A cr\u00edtico, B mayor, C menor, D observaci\u00f3n. Cada hallazgo lleva su capa (C1 a C6) y una evidencia del expediente.</div>';
    html += hs.length ? hs.map(function (x) { return hzRow(e, x); }).join('') : '<div class="muted" style="font-size:12.5px">Sin hallazgos.</div>';
    if (e.alcance.IL) {
      html += '<div class="src-box" id="hz-rev" data-vig="' + (u && !cam ? '1' : '0') + '" style="margin-top:8px">' + (u
        ? '<b>Revisi\u00f3n ' + u.n + '</b> emitida por ' + h(M.user(u.por).nombre) + ' el ' + fdIso(u.f) + ': sem\u00e1foro ' + u.sem + ' (A ' + u.ab.A + ', B ' + u.ab.B + ', C ' + u.ab.C + ', D ' + u.ab.D + ' sin resolver)' + (u.ri ? ' \u00b7 informe ' + u.ri[0] + ' y matriz de hallazgos ' + u.ri[1] : '') + '.' +
          (u.control ? ' <span id="hz-ctl">Control de cierre frente a la revisi\u00f3n ' + (u.n - 1) + ': ' + h(u.control) + '.</span>' : '') +
          (cam ? ' <b style="color:var(--t-rose)">Qued\u00f3 sin efecto: ' + cam + ' despu\u00e9s del informe.</b> Calidad emite una revisi\u00f3n nueva antes de la emisi\u00f3n.' : ' Vigente: la emisi\u00f3n se puede pedir con esta revisi\u00f3n.')
        : 'Sin revisi\u00f3n de calidad emitida. Para aprobar la emisi\u00f3n, Calidad revisa el informe local y emite el informe de revisi\u00f3n con su matriz de hallazgos.') + '</div>';
    }
    return html + '</div>';
  };

  ACT.newHallazgo = function () {
    var e = F.e;
    if (M.ME.id === e.docId) { return negar(e, 'RN-PT-93: quien document\u00f3 el encargo no es su revisor de calidad'); }
    var ris = (e.expediente || []).map(function (x) { return '<option value="' + x.ri + '">' + x.ri + ' \u00b7 ' + h(x.nombre) + '</option>'; }).join('');
    var body = '<div class="fx"><div class="fld"><label>Severidad <span class="req">*</span></label><select class="in" id="hz-sev">' + Object.keys(M.HZ_SEV).map(function (k) { return '<option value="' + k + '">' + k + ' \u00b7 ' + M.HZ_SEV[k] + '</option>'; }).join('') + '</select></div>' +
      '<div class="fld"><label>Capa <span class="req">*</span></label><select class="in" id="hz-capa"><option value="">Seleccione...</option>' + M.HZ_CAPAS.map(function (c) { return '<option value="' + c + '">' + h(M.hzCapaTxt(c)) + '</option>'; }).join('') + '</select><span class="help">El c\u00f3digo sale de la capa: C2-1, C2-2\u2026</span></div>' +
      '<div class="fld"><label>Tipo <span class="req">*</span></label><select class="in" id="hz-tipo"><option value="">Seleccione...</option>' + Object.keys(M.HZ_TIPOS).map(function (k) { return '<option value="' + k + '">' + h(M.HZ_TIPOS[k]) + '</option>'; }).join('') + '</select></div>' +
      '<div class="fld w3"><label>Evidencia en el expediente (RI-nn) <span class="req">*</span></label><select class="in" id="hz-ri"><option value="">Seleccione...</option>' + ris + '</select><span class="help">RN-PT-91: sin RI-nn no se guarda</span></div>' +
      '<div class="fld w3"><label>D\u00f3nde est\u00e1</label><input class="in" id="hz-ubic" placeholder="Ej.: secci\u00f3n 3.10, tabla 4"></div>' +
      '<div class="fld w6"><label>Lo que dice el documento <span class="req">*</span></label><input class="in" id="hz-txt" placeholder="Ej.: tasa del pr\u00e9stamo con error de escala"></div>' +
      '<div class="fld w6"><label>Lo que dice la evidencia</label><input class="in" id="hz-evid" placeholder="Ej.: el contrato fija 8,5 % anual"></div>' +
      '<div class="fld w3"><label>Efecto en la defensibilidad</label><input class="in" id="hz-efecto" placeholder="Qu\u00e9 pasa si la DIAN lo revisa"></div>' +
      '<div class="fld w3"><label>Correcci\u00f3n propuesta</label><input class="in" id="hz-corr" placeholder="Qu\u00e9 debe cambiar el documentador"></div></div>';
    modal('Nuevo hallazgo de calidad', body, '<button class="btn btn-primary" data-act="saveHallazgo" id="hz-save">Guardar</button>', 'md');
    return true;
  };
  ACT.saveHallazgo = function () {
    var e = F.e, v = function (id) { var el = M.$('#' + id); return el ? el.value.trim() : ''; }, err = function (id) { M.$('#' + id).closest('.fld').classList.add('err'); };
    var ri = v('hz-ri'), txt = v('hz-txt'), tp = v('hz-tipo'), capa = v('hz-capa'), sev = v('hz-sev');
    if (M.ME.id === e.docId) { return negar(e, 'RN-PT-93: quien document\u00f3 el encargo no es su revisor de calidad'); }
    if (!ri) { err('hz-ri'); M.toast('RN-PT-91: un hallazgo sin RI-nn no se guarda'); return false; }
    if (!txt) { err('hz-txt'); M.toast('Escriba lo que dice el documento'); return false; }
    if (!tp) { err('hz-tipo'); M.toast('Elija el tipo de hallazgo'); return false; }
    if (!capaOk(e, capa)) { err('hz-capa'); return false; }
    var x = { id: M.uid('h'), cod: nuevoCod(e, capa), capa: capa, sev: sev, tipo: tp, ri: ri, txt: txt, ubic: v('hz-ubic'), evid: v('hz-evid'), efecto: v('hz-efecto'), corr: v('hz-corr'), estado: 'Abierto', por: M.ME.id, f: hoy() };
    e.hallazgos.push(x);
    if (M.novHallazgoPost) { M.novHallazgoPost(e, sev); }
    M.log(e, 'Hallazgo ' + x.cod + ' (' + sev + ', ' + M.HZ_SEV[sev] + ') registrado por ' + M.ME.nombre + ' con la evidencia ' + ri); M.closeModal(); M.refreshFicha(); M.toast('Hallazgo ' + x.cod + ' registrado; sem\u00e1foro: ' + e.sem.c);
    return true;
  };
  /* Un hallazgo que abrio el sistema (cotejo AL-DI) nace sin capa: la asigna Calidad */
  ON.hzCapa = function (el) {
    var e = F.e, x = hz(e, el.getAttribute('data-id')), capa = el.value;
    if (!x || !capa) { return; }
    if (!capaOk(e, capa)) { M.refreshFicha(); return; }
    x.capa = capa; x.cod = nuevoCod(e, capa);
    M.log(e, 'Capa ' + capa + ' asignada por ' + M.ME.nombre + ' al hallazgo abierto por el sistema: queda como ' + x.cod); M.refreshFicha(); M.toast('Hallazgo ' + x.cod + ': capa asignada');
  };
  ACT.hzParcial = function (el) {
    var e = F.e, x = hz(e, el.getAttribute('data-id'));
    if (M.ME.id === e.docId) { return negar(e, 'Segregaci\u00f3n: nadie revisa ni aprueba lo que \u00e9l mismo hizo'); }
    modal('Cierre parcial de ' + nom(x), '<p class="muted" style="margin:0 0 10px">' + h(x.txt) + ' (' + x.ri + ')</p><div class="fx"><div class="fld w6"><label>Qu\u00e9 se corrigi\u00f3 <span class="req">*</span></label><textarea class="in" id="hp-ev" placeholder="Qu\u00e9 parte qued\u00f3 corregida y d\u00f3nde se ve"></textarea></div><div class="fld w6"><label>Qu\u00e9 falta <span class="req">*</span></label><textarea class="in" id="hp-falta" placeholder="Lo que todav\u00eda debe corregir el documentador"></textarea></div></div>',
      '<button class="btn btn-primary" data-act="hzParcialOk" data-id="' + x.id + '" id="hp-ok">Marcar como Parcial</button>');
    return true;
  };
  ACT.hzParcialOk = function (el) {
    var e = F.e, x = hz(e, el.getAttribute('data-id')), ev = M.$('#hp-ev').value.trim(), fa = M.$('#hp-falta').value.trim();
    if (!ev) { M.$('#hp-ev').closest('.fld').classList.add('err'); M.toast('Escriba qu\u00e9 se corrigi\u00f3'); return false; }
    if (!fa) { M.$('#hp-falta').closest('.fld').classList.add('err'); M.toast('Escriba qu\u00e9 falta: si no falta nada, el hallazgo se cierra'); return false; }
    x.estado = 'Parcial'; x.parcial = { ev: ev, falta: fa, por: M.ME.id, f: hoy() };
    M.log(e, 'Hallazgo ' + nom(x) + ' (' + x.sev + ') en Parcial por ' + M.ME.nombre + ': se corrigi\u00f3 ' + ev + '; falta ' + fa + '. Sigue contando como sin resolver'); M.closeModal(); M.refreshFicha(); M.toast('Hallazgo ' + nom(x) + ' en Parcial: sigue sin resolver; sem\u00e1foro: ' + e.sem.c);
    return true;
  };
  /* Aceptar con motivacion: la socia del encargo asume el hallazgo por escrito. No lo hace quien documento */
  function puedeAceptar(e) {
    if (!M.esSocioDe(e)) { return negar(e, 'Solo ' + socioTxt(e) + ' acepta un hallazgo con motivaci\u00f3n. Usuario actual: ' + M.ME.rolTxt); }
    if (M.ME.id === e.docId) { return negar(e, 'RN-PT-93: quien document\u00f3 el encargo no acepta sus propios hallazgos'); }
    return true;
  }
  ACT.hzAceptar = function (el) {
    var e = F.e, x = hz(e, el.getAttribute('data-id'));
    if (!puedeAceptar(e)) { return false; }
    modal('Aceptar ' + nom(x) + ' con motivaci\u00f3n', '<p class="muted" style="margin:0 0 10px">' + h(x.txt) + ' (' + x.ri + ') \u00b7 severidad ' + x.sev + ', ' + M.HZ_SEV[x.sev] + '</p><div class="note amber" style="margin-bottom:10px">' + I('alert') + '<div>El hallazgo no se corrige: la firma lo asume. Queda con su nombre, la fecha y la motivaci\u00f3n en la matriz de hallazgos y en la bit\u00e1cora.</div></div><div class="fld"><label>Motivaci\u00f3n <span class="req">*</span></label><textarea class="in" id="ha-mot" placeholder="Por qu\u00e9 la firma emite con este hallazgo sin corregir"></textarea></div>',
      '<button class="btn btn-primary" data-act="hzAceptarOk" data-id="' + x.id + '" id="ha-ok">Aceptar con motivaci\u00f3n</button>');
    return true;
  };
  ACT.hzAceptarOk = function (el) {
    var e = F.e, x = hz(e, el.getAttribute('data-id')), mot = M.$('#ha-mot').value.trim();
    if (!puedeAceptar(e)) { return false; }
    if (mot.length < 20) { M.$('#ha-mot').closest('.fld').classList.add('err'); M.toast('La motivaci\u00f3n debe explicar la decisi\u00f3n (m\u00ednimo 20 caracteres)'); return false; }
    x.estado = 'Aceptado con motivaci\u00f3n'; x.acep = { por: M.ME.id, f: hoy(), motivo: mot };
    M.log(e, 'Hallazgo ' + nom(x) + ' (' + x.sev + ') ACEPTADO CON MOTIVACI\u00d3N por ' + M.ME.nombre + ': ' + mot); M.closeModal(); M.refreshFicha(); M.toast('Hallazgo ' + nom(x) + ' aceptado con motivaci\u00f3n; sem\u00e1foro: ' + e.sem.c);
    return true;
  };
  /* Cierre de la ronda: informe de revision y matriz de hallazgos, con el control de cierre frente a la ronda anterior */
  ACT.hzInforme = function () {
    var e = F.e;
    if (M.ME.id === e.docId) { return negar(e, 'RN-PT-93: quien document\u00f3 el encargo no emite su revisi\u00f3n de calidad'); }
    if (!e.alcance.IL) { M.toast('La revisi\u00f3n con informe es del informe local: este encargo no lo tiene'); return false; }
    var sin = (e.hallazgos || []).filter(function (x) { return !x.cod; });
    if (sin.length) { M.toast('Asigne la capa a ' + sin.length + ' hallazgo(s) antes de emitir el informe'); return false; }
    var u = M.revUlt(e);
    if (u && !M.revCambio(e)) { M.toast('La revisi\u00f3n ' + u.n + ' sigue vigente: nada cambi\u00f3 desde el informe'); return false; }
    var q = M.hzSem(e), n = (e.revisiones || []).length + 1, cli = M.cliente(e.clienteId).nombre.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toUpperCase().replace(/[^A-Z0-9]+/g, '_').replace(/^_+|_+$/g, '');
    var inf = M.addExp(e, 'Informe_Revision_AL_' + cli + '_' + e.ag + '.docx', '0,2 MB'), mat = M.addExp(e, 'Matriz_Hallazgos_AL_' + cli + '_' + e.ag + '.xlsx', '0,1 MB');
    var ctl = '';
    if (u) {
      var ids = Object.keys(u.estados).filter(function (id) { return u.estados[id] === 'Abierto' || u.estados[id] === 'Parcial'; }), ahora = function (st) { return ids.filter(function (id) { var x = hz(e, id); return x && x.estado === st; }).length; };
      var nuevos = (e.hallazgos || []).filter(function (x) { return !(x.id in u.estados); }).length;
      ctl = 'de ' + ids.length + ' hallazgo(s) sin resolver, ' + ahora('Cerrado') + ' cerrado(s), ' + ahora('Aceptado con motivaci\u00f3n') + ' aceptado(s) con motivaci\u00f3n, ' + ahora('Parcial') + ' parcial(es) y ' + ahora('Abierto') + ' abierto(s); ' + nuevos + ' nuevo(s)';
    }
    e.revisiones = (e.revisiones || []).concat([{ n: n, por: M.ME.id, f: hoy(), huella: M.revHuella(e), sem: q.c, ab: { A: q.A, B: q.B, C: q.C, D: q.D }, total: (e.hallazgos || []).length, estados: estadosDe(e), ri: [inf.ri, mat.ri], control: ctl }]);
    M.log(e, 'Revisi\u00f3n de calidad ' + n + ' emitida por ' + M.ME.nombre + ': sem\u00e1foro ' + q.c + ' (' + q.txt + '). Informe de revisi\u00f3n ' + inf.ri + ' v' + inf.v + ' y matriz de hallazgos ' + mat.ri + ' v' + mat.v + ' (hojas 00_Resumen a 06_Bitacora)' + (ctl ? '. Control de cierre: ' + ctl : ''));
    M.refreshFicha(); M.toast('Informe de revisi\u00f3n ' + n + ' emitido: sem\u00e1foro de calidad ' + q.c);
    return true;
  };
  /* La revision de la correccion de una version nueva (RN-PT-106) es tambien una ronda de calidad:
     al dejarla revisada se emite su informe, para que la version 2 no quede sin revision vigente */
  var nvq0 = ACT.novVerQaOk;
  if (nvq0) { ACT.novVerQaOk = function (el) { var e = F.e, r = nvq0(el); if (r && e && e.alcance && e.alcance.IL && M.revFalta(e)) { ACT.hzInforme(); } return r; }; }
  permite(['T-QA'], 'hzParcial hzParcialOk hzInforme hzCapa');
  permite(['T-SOC'], 'hzAceptar hzAceptarOk');
  propio('hzAceptar hzAceptarOk');

  /* =================== 2. Estado del encargo y de cada obligacion =================== */
  function alc(e) { return OBL.filter(function (k) { return e.alcance && e.alcance[k]; }); }
  /* Documentada: la firma ya tiene listo lo que va a entregar de esa obligacion */
  M.oblDocumentada = function (e, k) {
    if (k === 'DI') { return e.correccion ? !!e.arrPor : !!(e.paquete && e.paquete.estado === 'Generado'); }
    if (k === 'IL') { return !!M.docEstado && ['Candidato', 'Publicado'].indexOf(M.docEstado(e)) >= 0; }
    if (k === 'IM') { return !(M.imPendiente && M.imPendiente(e)); }
    return !(M.cbcPendiente && M.cbcPendiente(e));
  };
  M.OBL_EST = ['No aplica', 'Pendiente', 'Documentada', 'Entregada al cliente', 'Presentada', 'Notificada', 'Corregida'];
  M.oblEst = function (e, k) {
    var o = (e.oblEstado || {})[k] || { estado: 'Pendiente' };
    if (!e.alcance || !e.alcance[k]) { return 'No aplica'; }
    if (o.estado !== 'Pendiente') { return o.estado; }
    if (e.doc && e.doc.pub) { return 'Entregada al cliente'; }
    return e.arrPor && M.oblDocumentada(e, k) ? 'Documentada' : 'Pendiente';
  };
  M.oblEstPill = function (e, k) {
    var st = M.oblEst(e, k), o = (e.oblEstado || {})[k] || {};
    var c = { Presentada: 't-green', Notificada: 't-green', Corregida: 't-green', 'Entregada al cliente': 't-violet', Documentada: 't-blue' }[st] || 't-amber';
    return '<span class="pill ' + c + '" data-oblest="' + k + '" title="' + h(o.acuse || '') + '">' + h(st) + '</span>';
  };
  /* Cumplida para el cierre: con acuse, o dada de baja como No aplica con la aprobacion del socio */
  function conAcuse(e, k) { return ['Presentada', 'Notificada', 'Corregida', 'No aplica'].indexOf(((e.oblEstado || {})[k] || {}).estado) >= 0; }
  function empezo(e) {
    if (M.COLUMNAS.indexOf(e.etapa) >= 4 || e.metodoIL || (e.comparables || []).length || e.paquete) { return true; }
    var d = e.doc && e.doc.nodos;
    return !!d && Object.keys(d).some(function (c) { return d[c] && d[c].texto; });
  }
  /* El estado sin mirar la salida lateral: sirve para saber donde estaba el encargo al suspenderlo */
  function estadoBase(e) {
    if (e.borrador) { return 'Borrador'; }
    if ((e.doc && e.doc.pub) || e.presentado || e.etapa === 'Presentado') { return 'Entregado'; }
    if (e.aprobadoPor) { return 'Emisi\u00f3n aprobada'; }
    if (e.arrPor) { return alc(e).length && alc(e).every(function (k) { return M.oblDocumentada(e, k); }) ? 'En revisi\u00f3n de calidad' : empezo(e) ? 'En elaboraci\u00f3n' : 'Arranque aprobado'; }
    var col = M.COLUMNAS.indexOf(e.etapa);
    return col >= 2 ? 'En validaci\u00f3n' : col === 1 ? 'En recolecci\u00f3n' : 'Activo';
  }
  function cierreDe(e) {
    if (e.cierre) { return e.cierre; }
    var l = e.lateral;
    return l && l.estado === 'Cerrado' ? { por: l.u, f: l.f, archivaEl: l.finAcceso, conservaHasta: conserva(l.f), retiro: true } : null;
  }
  M.cierreDe = cierreDe;
  M.encEstado = function (e) {
    if (e.archivo) { return 'Archivado'; }
    if (cierreDe(e)) { return 'Cerrado'; }
    if (e.lateral) { return e.lateral.estado; }
    return estadoBase(e);
  };
  M.estadoPill = function (e) {
    var est = M.encEstado(e);
    var t = { Borrador: 't-slate', Activo: 't-slate', 'En recolecci\u00f3n': 't-amber', 'En validaci\u00f3n': 't-violet', 'Arranque aprobado': 't-blue', 'En elaboraci\u00f3n': 't-blue', 'En revisi\u00f3n de calidad': 't-amber', 'Emisi\u00f3n aprobada': 't-violet', Entregado: 't-green', Cerrado: 't-slate', Archivado: 't-slate', Suspendido: 't-amber', Cancelado: 't-rose' }[est] || 't-slate';
    return '<span class="pill ' + t + '" data-estado="' + est + '"><i class="d"></i>' + h(est) + '</span>';
  };
  /* Indice del estado en la cadena de once; con salida lateral, el estado donde estaba */
  M.estadoIdx = function (e) { var est = M.encEstado(e), k = M.ESTADOS.indexOf(est); return k >= 0 ? k : M.ESTADOS.indexOf(estadoBase(e)); };
  M.estadoCadena = function (e) {
    var est = M.encEstado(e), k = M.estadoIdx(e), lat = M.ESTADOS.indexOf(est) < 0;
    return '<div class="step-chain" id="est-chain" data-est="' + est + '" style="margin-top:10px">' + M.ESTADOS.map(function (c, i) { return (i ? '<i>\u203a</i>' : '') + '<span class="' + (i < k ? 'done' : i === k && !lat ? 'cur' : '') + '">' + h(c) + '</span>'; }).join('') + (lat ? ' ' + pill(est === 'Suspendido' ? 't-amber' : 't-rose', est + ' estando en ' + M.ESTADOS[k]) : '') + '</div>';
  };

  /* =================== 3. Cierre y archivo =================== */
  /* Parametros de conservacion. El requerimiento los deja como supuesto (decision D6 abierta). */
  M.RETENCION = { anios: 10, diasArchivo: 30 };
  function conserva(isoF) { var d = M.parseIso(isoF); return M.iso(new Date(d.getFullYear() + M.RETENCION.anios, d.getMonth(), d.getDate())); }
  M.encSoloLectura = function (e) { return !!(e && (e.archivo || cierreDe(e))); };
  /* Lo unico que sigue vivo en un encargo cerrado: descargar, y lo que llega despues (correccion, requerimiento de la DIAN) */
  var LIBRE = 'genLink dlLink lkWait novCorr novCorrOk novReq novReqOk imTrad'.split(' ');
  M.guardCal = function (k, el, campo) {
    var e = F.e;
    if (!e || !ROL[k] || LIBRE.indexOf(k) >= 0 || !M.encSoloLectura(e)) { return true; }
    M.toast('El encargo est\u00e1 ' + M.encEstado(e) + ': queda en solo consulta. Una correcci\u00f3n o un requerimiento de la DIAN se tramitan aparte');
    F.calBloq = (F.calBloq || 0) + 1;
    if (campo) { M.refreshFicha(); }
    return false;
  };
  var nbq0 = M.novBloqueo; M.novBloqueo = function (e) { return e && !e.lateral && M.encSoloLectura(e) ? 'el encargo est\u00e1 ' + M.encEstado(e).toLowerCase() : nbq0(e); };
  var nb0 = M.novBtns;
  M.novBtns = function (e) {
    var b = nb0(e);
    if (M.ME.cara !== 'firma' || e.lateral || e.borrador || M.encSoloLectura(e) || M.encEstado(e) !== 'Entregado') { return b; }
    return '<button class="btn btn-sm btn-primary" data-act="encCerrar" id="f-cerrar">' + I('lock') + 'Cerrar el encargo</button>' + b;
  };
  /* Barra que reemplaza los botones de la ficha cuando el encargo ya no se trabaja */
  M.cierreBarra = function (e) {
    var c = cierreDe(e); if (!c) { return ''; }
    return '<div class="f-actions" id="f-cerrado"><span class="pill t-slate">' + I('lock') + (e.archivo ? 'Archivado el ' + fdIso(e.archivo.f) : 'Cerrado el ' + fdIso(c.f)) + ' \u00b7 ' + h(M.user(c.por).nombre) + (c.retiro ? ' \u00b7 retiro del cliente' : '') + '</span><span class="muted" style="font-size:12px">' +
      (e.archivo ? 'Solo consulta. ' : 'Solo consulta. Se archiva el ' + fdIso(c.archivaEl) + '. ') + 'Se conserva hasta el ' + fdIso(c.conservaHasta) + ' (' + M.RETENCION.anios + ' a\u00f1os desde el cierre); al vencer, el sistema propone la eliminaci\u00f3n y una persona la aprueba.</span></div>';
  };
  function faltaCierre(e) {
    if (M.encEstado(e) !== 'Entregado') { return 'solo se cierra un encargo Entregado; este est\u00e1 ' + M.encEstado(e); }
    var sin = alc(e).filter(function (k) { return !conAcuse(e, k); });
    if (sin.length) { return 'falta el acuse de ' + sin.map(function (k) { return M.OBL_CORTO[k]; }).join(', ') + '. El encargo sigue Entregado hasta que el cliente presente y cargue el acuse'; }
    var ab = (e.hallazgos || []).filter(M.hzAbierto);
    if (ab.length) { return 'quedan ' + ab.length + ' hallazgo(s) de calidad sin resolver: Calidad los cierra o la socia los acepta con motivaci\u00f3n'; }
    return '';
  }
  function puedeCerrar(e) {
    if (!M.esSocioDe(e)) { return negar(e, 'Solo ' + socioTxt(e) + ' cierra el encargo. Usuario actual: ' + M.ME.rolTxt); }
    var f = faltaCierre(e);
    if (f) { return negar(e, 'El encargo no se cierra: ' + f); }
    return true;
  }
  ACT.encCerrar = function () {
    var e = F.e;
    if (!puedeCerrar(e)) { return false; }
    var hs = e.hallazgos || [], cer = hs.filter(function (x) { return x.estado === 'Cerrado'; }).length, ace = hs.filter(function (x) { return x.estado === 'Aceptado con motivaci\u00f3n'; }).length;
    var body = '<div class="src-box" id="ec-obl"><b>Obligaciones cumplidas</b>' + alc(e).map(function (k) { var o = e.oblEstado[k]; return '<div class="obl-row"><span class="pill t-violet">' + M.OBL_CORTO[k] + '</span><span>' + h(o.estado) + ' \u00b7 ' + h(o.acuse || '') + (o.fPres ? ' <span class="src">' + fdIso(o.fPres) + '</span>' : '') + '</span></div>'; }).join('') + '</div>' +
      '<div class="src-box" id="ec-hz" style="margin-top:8px"><b>Calidad:</b> ' + (hs.length ? cer + ' hallazgo(s) cerrado(s) y ' + ace + ' aceptado(s) con motivaci\u00f3n; ninguno sin resolver.' : 'sin hallazgos.') + '</div>' +
      '<div class="note" id="ec-ret" style="margin-top:8px">' + I('lock') + '<div>Al cerrar, el encargo queda en <b>solo consulta</b>. El sistema lo archiva solo el <b>' + fdIso(M.iso(M.addDays(M.TODAY, M.RETENCION.diasArchivo))) + '</b> (' + M.RETENCION.diasArchivo + ' d\u00edas despu\u00e9s) y lo conserva hasta el <b>' + fdIso(conserva(hoy())) + '</b> (' + M.RETENCION.anios + ' a\u00f1os desde el cierre). <span class="src">Los dos plazos son par\u00e1metros: el requerimiento deja la retenci\u00f3n como supuesto por confirmar con la firma.</span></div></div>';
    modal('Cerrar ' + e.codigo, body, '<button class="btn btn-primary" data-act="encCerrarOk" id="ec-ok">' + I('lock') + 'Cerrar el encargo</button>', 'md');
    return true;
  };
  ACT.encCerrarOk = function () {
    var e = F.e;
    if (!puedeCerrar(e)) { M.closeModal(); return false; }
    e.cierre = { por: M.ME.id, f: hoy(), archivaEl: M.iso(M.addDays(M.TODAY, M.RETENCION.diasArchivo)), conservaHasta: conserva(hoy()) };
    M.log(e, 'Encargo CERRADO por ' + M.ME.nombre + ': todas las obligaciones con acuse y sin hallazgos por resolver. Queda en solo consulta; se archiva el ' + fdIso(e.cierre.archivaEl) + ' y se conserva hasta el ' + fdIso(e.cierre.conservaHasta) + ' (retenci\u00f3n de ' + M.RETENCION.anios + ' a\u00f1os, par\u00e1metro)');
    M.closeModal(); M.refreshFicha(); M.toast('Encargo Cerrado: queda en solo consulta y se archiva el ' + fdIso(e.cierre.archivaEl));
    return true;
  };
  permite(['T-SOC'], 'encCerrar encCerrarOk'); propio('encCerrar encCerrarOk');
  /* El worker archiva lo cerrado cuando llega su fecha; nunca borra */
  function archivar() {
    var n = [];
    M.ENCARGOS.forEach(function (e) {
      var c = cierreDe(e);
      if (!c || e.archivo || !c.archivaEl || c.archivaEl > hoy()) { return; }
      e.archivo = { f: c.archivaEl, auto: true };
      var txt = 'Worker: encargo ARCHIVADO (cerrado el ' + fdIso(c.f) + '). Sale de la operaci\u00f3n diaria, sigue en solo consulta y se conserva hasta el ' + fdIso(c.conservaHasta) + '; al vencer la retenci\u00f3n el sistema propone la eliminaci\u00f3n y una persona la aprueba';
      if (M.enFecha) { M.enFecha(M.parseIso(c.archivaEl), function () { M.log(e, txt); }); } else { M.log(e, txt); }
      n.push(e);
    });
    return n;
  }
  var av0 = M.avanzarDias; M.avanzarDias = function (n) { var d = av0(n); F.calArch = archivar(); if (F.calArch.length) { M.persist(); M.refreshAll(); } return d; };
  var rk0 = ACT.relojOk; ACT.relojOk = function (el) {
    var r = rk0(el), box = M.$('#reloj-res'), a = F.calArch || [];
    if (box && a.length) { box.insertAdjacentHTML('beforeend', '<div class="src-box" id="reloj-arch" style="margin-top:8px">' + a.length + ' encargo(s) cerrado(s) pasaron a Archivado: ' + a.map(function (e) { return h(e.codigo); }).join(', ') + '.</div>'); }
    return r;
  };
  var np0 = M.novPill; M.novPill = function (e) {
    var c = cierreDe(e);
    if (!c || (e.lateral && !e.archivo)) { return np0(e); }
    return '<span class="pill t-slate" id="nv-pill">' + (M.ME.cara === 'cliente' ? (e.archivo ? 'Encargo archivado: solo consulta' : 'Encargo cerrado: solo consulta') : (e.archivo ? 'Archivado el ' + fdIso(e.archivo.f) : 'Cerrado el ' + fdIso(c.f))) + '</span>';
  };

  /* =================== 4. Roles que faltaban =================== */
  M.esPlat = function () { return M.ME.rol === 'T-ADM' || M.ME.rol === 'T-SOP'; };
  M.ROL_PLAT = ['T-ADM', 'T-SOP'];
  /* Cliente: el lector consulta y descarga; el invitado externo diligencia lo asignado hasta su fecha */
  permite(['C-ADM', 'C-COL', 'C-LEC', 'C-INV'], 'portalForm piClave piVer piPasskey piEntrar');
  permite(['C-ADM', 'C-COL', 'C-INV'], 'fval tval mval tblAdd tblRm fmulti fileUp fileRm formSubmit formEnviarOk brecha obsResp f2Plantilla f2Recargar f2Conf fillEjemplo');
  permite(['C-ADM', 'C-COL', 'C-LEC'], 'genLink dlLink lkWait');
  /* Cargar archivos sueltos para la firma: ni el lector ni la invitada externa (ella solo adjunta dentro de su formulario) */
  permite(['T-MET', 'T-GER', 'T-SOC', 'T-DOC', 'T-QA', 'C-ADM', 'C-COL'], 'novSubir novKdmPick');
  permite(['C-ADM'], 'eqRenovar eqRenovarOk');
  permite(['T-ADM', 'T-SOP'], 'admReenviar');
  permite(['T-ADM'], 'admBloq admBloqOk admReact');
  /* El lector y el invitado externo no cargan acuses: se lo dice su propio mensaje, no el de la firma */
  var ab0 = M.acuseBloqueo;
  if (ab0) { M.acuseBloqueo = function (e, k) { return M.ME.cara === 'cliente' && ['C-LEC', 'C-INV'].indexOf(M.ME.rol) >= 0 ? 'Su acceso (' + M.ME.rolTxt.toLowerCase() + ') no carga acuses: lo hace el administrador o un colaborador de su empresa' : ab0(e, k); }; }
  var pa0 = M.puedeAcuse; M.puedeAcuse = function () { return pa0() && ['C-LEC', 'C-INV'].indexOf(M.ME.rol) < 0; };
  function acc(id) { return M.ACC[id] || (M.ACC[id] = { estado: 'Activo', secs: M.FORM_KEYS.slice() }); }
  function invVencida(a) { return !!a.inv && M.diffDays(M.TODAY, M.parseIso(a.inv)) > 3; }
  M.accEstado = function (u) {
    var a = M.ACC[u.id] || { estado: 'Activo' };
    if (a.bloq) { return ['Bloqueado', 't-rose']; }
    if (M.accVencido(a)) { return ['Acceso vencido', 't-rose']; }
    if (a.estado === 'Activo') { return ['Activo', 't-green']; }
    return invVencida(a) ? ['Invitaci\u00f3n vencida', 't-rose'] : ['Invitado', 't-amber'];
  };
  function sinAcceso() { var a = M.ME.cara === 'cliente' && M.ACC[M.ME.id]; return a && (a.bloq ? 'bloq' : M.accVencido(a) ? 'venc' : ''); }
  var pg0 = M.portalGate;
  M.portalGate = function () {
    var a = M.ACC[M.ME.id], s = sinAcceso();
    if (!s) { return pg0(); }
    var box = '<div class="sec" style="max-width:520px;margin:30px auto" id="pi-box"><div class="sec-h">' + I('lock') + '<h5>' + (s === 'bloq' ? 'Acceso bloqueado' : 'Acceso vencido') + '</h5></div>';
    box += s === 'bloq' ? '<p id="pi-bloq" style="font-size:13px">La firma bloque\u00f3 su acceso el ' + fdIso(a.bloq.f) + '. Comun\u00edquese con la firma para reactivarlo.</p>'
      : '<p id="pi-venc" style="font-size:13px">Su acceso como invitado externo venci\u00f3 el ' + fdIso(a.vence) + '. Un invitado externo entra siempre con fecha de vencimiento: pida al administrador de la empresa que lo renueve.</p>';
    M.$('#tab-portal').innerHTML = box + '</div>'; return true;
  };
  var ev0 = M.encVisibles; M.encVisibles = function () { return sinAcceso() ? [] : ev0(); };
  var rp0 = M.renderPortal;
  M.renderPortal = function () {
    rp0();
    var box = M.$('#tab-portal'), a = M.ACC[M.ME.id];
    if (!box || M.ME.cara !== 'cliente' || M.$('#pi-box') || ['C-LEC', 'C-INV'].indexOf(M.ME.rol) < 0) { return; }
    var txt = M.ME.rol === 'C-LEC' ? '<b>Acceso de solo lectura.</b> Puede consultar los formularios y descargar lo que la firma publique. No diligencia, no env\u00eda y no carga acuses.'
      : '<b>Acceso de invitado externo hasta el ' + fdIso(a.vence) + '.</b> Solo entra al encargo y a las secciones que le asign\u00f3 el administrador de la empresa: ' + (a.secs || []).join(', ') + '. Al vencer la fecha el acceso se cierra solo.';
    box.insertAdjacentHTML('afterbegin', '<div class="note blue" id="rol-nota" style="margin-bottom:14px">' + I(M.ME.rol === 'C-LEC' ? 'eye' : 'clock') + '<div>' + txt + '</div></div>');
  };
  /* Estado del acceso en "Mi equipo"; el administrador del cliente renueva al externo vencido */
  M.accPillCli = function (u) {
    var st = M.accEstado(u), a = M.ACC[u.id] || {};
    return (a.vence && st[0] === 'Activo' ? '<span class="src">hasta ' + fdIso(a.vence) + '</span> ' : '') + '<span class="pill ' + st[1] + '" data-accu="' + u.id + '">' + st[0] + '</span>' +
      (st[0] === 'Acceso vencido' && M.ME.rol === 'C-ADM' ? '<button class="btn btn-sm" data-act="eqRenovar" data-u="' + u.id + '" id="eq-ren-' + u.id + '">Renovar</button>' : '');
  };
  ACT.eqRenovar = function (el) {
    var u = M.user(el.getAttribute('data-u')), a = acc(u.id);
    modal('Renovar el acceso de ' + h(u.nombre), '<p class="muted" style="margin:0 0 10px">Venci\u00f3 el ' + fdIso(a.vence) + '. Un invitado externo siempre entra con fecha de vencimiento (RN-PT-98).</p><div class="fld"><label>Acceso hasta <span class="req">*</span></label><input class="in" type="date" id="eqr-f"></div>',
      '<button class="btn btn-primary" data-act="eqRenovarOk" data-u="' + u.id + '" id="eqr-ok">Renovar</button>');
    return true;
  };
  ACT.eqRenovarOk = function (el) {
    var u = M.user(el.getAttribute('data-u')), a = acc(u.id), f = M.$('#eqr-f').value;
    if (!f || f <= hoy()) { M.$('#eqr-f').closest('.fld').classList.add('err'); M.toast('Ponga una fecha de vencimiento posterior a hoy (RN-PT-98)'); return false; }
    a.vence = f;
    M.ENCARGOS.filter(function (e) { return e.clienteId === u.clienteId && M.accEnc(a, e); }).forEach(function (e) { M.log(e, 'Acceso de ' + u.nombre + ' (' + u.rolTxt + ') renovado hasta el ' + fdIso(f) + ' por ' + M.ME.nombre + ' (RN-PT-98)'); });
    M.persist(); M.closeModal(); M.renderPortal(); M.toast('Acceso renovado hasta el ' + fdIso(f)); return true;
  };

  /* ---- Administrador de plataforma y soporte: usuarios y accesos, nunca el contenido ---- */
  function platNiega(e) {
    var txt = 'El rol ' + M.ME.rolTxt.toLowerCase() + ' administra usuarios y accesos: no lee el contenido de los encargos';
    F.platDeny = (F.platDeny || 0) + 1; M.toast(txt);
    if (e) { M.log(e, 'Acceso al contenido denegado a ' + M.ME.nombre + ' (' + M.ME.rolTxt + '): este rol no lee formularios, matriz, documentos, hallazgos ni cifras'); M.persist(); }
    return false;
  }
  M.platNiega = platNiega;
  var oe0 = M.openEnc;
  M.openEnc = function (id, tab) {
    if (M.esPlat()) { return platNiega(M.enc(id)); }
    if (sinAcceso()) { M.toast('Su acceso est\u00e1 ' + (sinAcceso() === 'bloq' ? 'bloqueado' : 'vencido')); return false; }
    return oe0(id, tab);
  };
  function encsCli(cid) { return M.ENCARGOS.filter(function (e) { return e.clienteId === cid; }); }
  M.renderAdmin = function () {
    var box = M.$('#tab-admin'); if (!box) { return; }
    var adm = M.ME.rol === 'T-ADM';
    var html = '<div class="note blue" id="adm-nota" style="margin-bottom:14px">' + I('shield') + '<div><b>' + h(M.ME.rolTxt) + '.</b> ' + (adm ? 'Administra los usuarios y sus accesos: reenv\u00eda invitaciones y bloquea o reactiva un acceso.' : 'Ayuda a los usuarios a entrar: ve el estado de cada acceso y reenv\u00eda invitaciones. No bloquea accesos ni cambia roles.') + ' Este rol <b>no lee el contenido</b> de los encargos: no abre formularios, matriz, documentos, hallazgos ni cifras.</div></div>';
    html += '<div class="sec" id="adm-firma"><div class="sec-h">' + I('users') + '<h5>Usuarios de la firma</h5></div><table class="dt"><thead><tr><th>Persona</th><th>Rol</th><th>Correo</th><th>Estado</th></tr></thead><tbody>' +
      M.USERS.filter(function (u) { return u.cara === 'firma'; }).map(function (u) { return '<tr data-u="' + u.id + '"><td class="ro"><b>' + h(u.nombre) + '</b></td><td class="ro">' + u.rol + ' \u00b7 ' + h(u.rolTxt) + '</td><td class="ro">' + h(u.correo || '') + '</td><td class="ro">' + pill(u.activo === false ? 't-slate' : 't-green', u.activo === false ? 'Retirado' : 'Activo') + '</td></tr>'; }).join('') + '</tbody></table></div>';
    html += '<div class="sec" id="adm-cli" style="margin-top:12px"><div class="sec-h">' + I('users') + '<h5>Usuarios de los clientes</h5></div><div class="muted" style="font-size:12px;margin-bottom:6px">A cada usuario lo invita el administrador de su empresa. La firma no invita a nadie a los datos de un cliente; el administrador de plataforma puede bloquear un acceso por seguridad.</div><table class="dt"><thead><tr><th>Persona</th><th>Empresa</th><th>Rol</th><th>Alcance</th><th>Estado</th><th></th></tr></thead><tbody>' +
      M.USERS.filter(function (u) { return u.cara === 'cliente'; }).map(function (u) {
        var a = M.ACC[u.id] || { estado: 'Activo' }, st = M.accEstado(u), inv = st[0] === 'Invitado' || st[0] === 'Invitaci\u00f3n vencida';
        var alcance = (a.encs ? a.encs.map(function (id) { var e = M.enc(id); return e ? e.codigo : id; }).join(', ') : 'todos los encargos de la empresa') + (a.vence ? ' \u00b7 hasta ' + fdIso(a.vence) : '');
        var btn = (inv ? '<button class="btn btn-sm" data-act="admReenviar" data-u="' + u.id + '" id="adm-re-' + u.id + '">Reenviar invitaci\u00f3n</button>' : '') +
          (!adm ? '' : a.bloq ? '<button class="btn btn-sm btn-primary" data-act="admReact" data-u="' + u.id + '" id="adm-ra-' + u.id + '">Reactivar</button>' : '<button class="btn btn-sm" data-act="admBloq" data-u="' + u.id + '" id="adm-bl-' + u.id + '">Bloquear</button>');
        return '<tr data-u="' + u.id + '"><td class="ro"><b>' + h(u.nombre) + '</b><div class="muted" style="font-size:11px">' + h(u.correo || '') + '</div></td><td class="ro">' + h(M.cliente(u.clienteId).nombre) + '</td><td class="ro">' + u.rol + ' \u00b7 ' + h(u.rolTxt) + '</td><td class="ro">' + h(alcance) + '</td><td class="ro">' + pill(st[1], st[0]) + (a.bloq ? '<div class="muted" style="font-size:11px">' + h(a.bloq.motivo) + '</div>' : '') + '</td><td class="ro" style="text-align:right;white-space:nowrap">' + btn + '</td></tr>';
      }).join('') + '</tbody></table></div>';
    html += '<div class="sec" id="adm-enc" style="margin-top:12px"><div class="sec-h">' + I('briefcase') + '<h5>Encargos (sin contenido)</h5></div><table class="dt"><thead><tr><th>Encargo</th><th>Cliente</th><th>A\u00f1o</th><th>Estado</th><th>Gerente</th><th>Socia</th></tr></thead><tbody>' +
      ev0().map(function (e) { return '<tr data-enc="' + e.id + '"><td class="ro"><span class="code">' + e.codigo + '</span></td><td class="ro">' + h(M.cliente(e.clienteId).nombre) + '</td><td class="ro">' + e.ag + '</td><td class="ro">' + M.estadoPill(e) + '</td><td class="ro">' + h(M.user(e.gerenteId).nombre) + '</td><td class="ro">' + h(M.user(e.socioId).nombre) + '</td></tr>'; }).join('') + '</tbody></table></div>';
    box.innerHTML = html;
  };
  ACT.admReenviar = function (el) {
    var u = M.user(el.getAttribute('data-u')), a = acc(u.id);
    a.inv = hoy(); a.paso = 'clave';
    encsCli(u.clienteId).forEach(function (e) { M.log(e, 'Invitaci\u00f3n reenviada a ' + u.nombre + ' por ' + M.ME.nombre + ' (' + M.ME.rolTxt + '): v\u00e1lida 72 h (correo simulado)'); });
    M.persist(); M.renderAdmin(); M.toast('Invitaci\u00f3n reenviada a ' + u.nombre + ': v\u00e1lida 72 h'); return true;
  };
  ACT.admBloq = function (el) {
    var u = M.user(el.getAttribute('data-u'));
    modal('Bloquear el acceso de ' + h(u.nombre), '<p class="muted" style="margin:0 0 10px">' + h(u.rolTxt) + ' \u00b7 ' + h(M.cliente(u.clienteId).nombre) + '. Mientras est\u00e9 bloqueado no entra al portal. No se borra nada.</p><div class="fld"><label>Motivo <span class="req">*</span></label><input class="in" id="adm-mot" placeholder="Ej.: el cliente report\u00f3 el correo comprometido"></div>',
      '<button class="btn btn-primary" data-act="admBloqOk" data-u="' + u.id + '" id="adm-bloq-ok">Bloquear</button>');
    return true;
  };
  ACT.admBloqOk = function (el) {
    var u = M.user(el.getAttribute('data-u')), a = acc(u.id), m = M.$('#adm-mot').value.trim();
    if (!m) { M.$('#adm-mot').closest('.fld').classList.add('err'); M.toast('Escriba el motivo del bloqueo'); return false; }
    a.bloq = { por: M.ME.id, f: hoy(), motivo: m };
    encsCli(u.clienteId).forEach(function (e) { M.log(e, 'Acceso de ' + u.nombre + ' (' + u.rolTxt + ') BLOQUEADO por ' + M.ME.nombre + ' (' + M.ME.rolTxt + '): ' + m); });
    M.persist(); M.closeModal(); M.renderAdmin(); M.toast('Acceso de ' + u.nombre + ' bloqueado'); return true;
  };
  ACT.admReact = function (el) {
    var u = M.user(el.getAttribute('data-u')), a = acc(u.id);
    delete a.bloq;
    encsCli(u.clienteId).forEach(function (e) { M.log(e, 'Acceso de ' + u.nombre + ' (' + u.rolTxt + ') reactivado por ' + M.ME.nombre + ' (' + M.ME.rolTxt + ')'); });
    M.persist(); M.renderAdmin(); M.toast('Acceso de ' + u.nombre + ' reactivado'); return true;
  };

  /* Vencimiento en la grilla: un encargo con todo presentado ya no "vence" ni se pinta en rojo. */
  M.dueEnc = function (e) {
    if (e && e.presentado && e.vence) { return M.fd(e.vence) + '<span class="due t-slate" title="Todas las obligaciones tienen su acuse">presentado</span>'; }
    return M.dueHtml(e.vence);
  };
})();
