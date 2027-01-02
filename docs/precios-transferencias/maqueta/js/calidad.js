/* =====================================================================
   MAQUETA Precios de Transferencia - CALIDAD, ESTADOS Y ROLES
   1. Hallazgos de calidad como los pide el requerimiento (nota 09):
      codigo C{capa}-{n}, capa C1 a C6, severidad A a D, cuatro estados,
      semaforo de calidad y revision por rondas con informe y matriz.
   2. Estado del encargo (nota 10, seccion 7): once estados y dos
      laterales, calculados con lo que ya paso en el encargo; estado de
      cada obligacion.
   3. Cierre (lo firma la socia del encargo) y archivo (lo hace el proceso diario).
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
  function socioTxt(e) { var a = M.aprobadorDe ? M.aprobadorDe(e) : { socio: e.socioId }; return M.user(a.socio).nombre + ' (socio del encargo)' + (a.suplente ? ' o su suplente vigente, ' + M.user(a.suplente).nombre : ''); }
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
    if (capa === 'C6' && !e.ext) { M.toast('C6 es la capa de consultas externas: solo aplica si el encargo tuvo una (C-EXT)'); return false; }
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
    if (!u) { return 'Falta la revisi\u00f3n de calidad'; }
    return M.revCambio(e) ? 'La revisi\u00f3n de calidad perdi\u00f3 efecto: hubo cambios despu\u00e9s de la \u00faltima ronda' : '';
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

  function linea(k, v, extra) { return '<br><span class="muted" style="font-size:11.5px"><b>' + k + ':</b> ' + h(v) + (extra || '') + '</span>'; }
  function hzRow(e, x) {
    var sevT = { A: 't-rose', B: 't-amber', C: 't-slate', D: 't-slate' }[x.sev] || 't-slate', det = '';
    if (x.evid) { det += linea('Evidencia', x.evid); }
    if (x.efecto) { det += linea('Efecto', x.efecto); }
    if (x.corr) { det += linea('Correcci\u00f3n propuesta', x.corr); }
    if (x.parcial) { det += linea('Corregido', x.parcial.ev, ' <span class="src">' + h(M.user(x.parcial.por).nombre) + ', ' + fdIso(x.parcial.f) + '</span>') + linea('Falta', x.parcial.falta); }
    if (x.evidencia) { det += linea('Resoluci\u00f3n', x.evidencia, x.cerradoPor ? ' <span class="src">' + h(M.user(x.cerradoPor).nombre) + '</span>' : ''); }
    if (x.acep) { det += linea('Resoluci\u00f3n', x.acep.motivo, ' <span class="src">' + h(M.user(x.acep.por).nombre) + ', ' + fdIso(x.acep.f) + '</span>'); }
    var cod = x.cod ? '<b class="code" data-hzcod="' + x.cod + '" title="' + h(M.hzCapaTxt(x.capa)) + '">' + x.cod + '</b> '
      : '<select class="in" style="width:auto;display:inline-block;padding:2px 6px;font-size:11.5px" data-on="change:hzCapa" data-id="' + x.id + '" id="hz-capa-' + x.id + '" aria-label="Capa del hallazgo" title="El sistema lo abri\u00f3 sin capa: la asigna Calidad"><option value="">Asignar capa\u2026</option>' + M.HZ_CAPAS.map(function (c) { return '<option value="' + c + '">' + h(M.hzCapaTxt(c)) + '</option>'; }).join('') + '</select> ';
    var acc = x.estado === 'Cerrado' ? pill('t-green', 'Cerrado') : x.estado === 'Aceptado con motivaci\u00f3n' ? pill('t-green', 'Aceptado con motivaci\u00f3n')
      : pill('t-amber', x.estado === 'Parcial' ? 'Parcial' : 'Abierto') + '<button class="btn btn-sm" data-act="closeHallazgo" data-id="' + x.id + '">Cerrar con evidencia</button>' +
        (x.estado === 'Abierto' ? '<button class="btn btn-sm" data-act="hzParcial" data-id="' + x.id + '" id="hz-par-' + x.id + '">Corregido en parte</button>' : '') +
        '<button class="btn btn-sm" data-act="hzAceptar" data-id="' + x.id + '" id="hz-acep-' + x.id + '">Aceptar con motivaci\u00f3n</button>';
    return '<div class="obl-row" data-hz="' + x.id + '" data-est="' + x.estado + '" style="flex-wrap:wrap"><span class="pill ' + sevT + '">' + x.sev + ' \u00b7 ' + (M.HZ_SEV[x.sev] || '') + '</span><span>' + cod + (x.ubic ? h(x.ubic) + '. ' : '') + h(x.txt) + '<br><span class="src">' + (x.tipo ? h(M.HZ_TIPOS[x.tipo] || x.tipo) + ' \u00b7 ' : '') + (x.capa ? h(M.hzCapaTxt(x.capa)) + ' \u00b7 ' : '') + (x.auto ? 'lo abri\u00f3 el sistema' : x.ri) + (x.por && M.user(x.por) ? ' \u00b7 ' + h(M.user(x.por).nombre) + (x.f ? ', ' + fdIso(x.f) : '') : '') + '</span>' + det + '</span><span class="sp"></span>' + acc + '</div>';
  }
  function conteo(q) { return 'A ' + q.A + ' \u00b7 B ' + q.B + ' \u00b7 C ' + q.C + ' \u00b7 D ' + q.D; }
  function verEnCurso(e) { return e.doc && e.doc.pub ? e.doc.pub.v : (e.doc && e.doc.nextV) || 1; }
  function redactado(e) { var nd = (e.doc && e.doc.nodos) || {}; return Object.keys(nd).some(function (c) { return nd[c] && nd[c].texto; }); }
  /* Lo que impide emitir la ronda (PtEmisionReglas.FaltasRevision del real) */
  M.revFaltasEmitir = function (e) {
    if (!e.alcance.IL) { return ['Este encargo no lleva informe local: su primera versi\u00f3n no exige revisi\u00f3n de calidad']; }
    var f = [], sin = (e.hallazgos || []).filter(function (x) { return !x.cod; }).length, u = M.revUlt(e);
    if (!redactado(e)) { f.push('El informe local no se ha redactado'); }
    if (sin) { f.push(sin + (sin === 1 ? ' hallazgo' : ' hallazgos') + ' sin capa: as\u00edgnela primero'); }
    if (u && !M.revCambio(e)) { f.push('Nada cambi\u00f3 desde la ronda ' + u.n); }
    return f;
  };
  /* Pestana Calidad de la ficha: "Revision de calidad" y "Rondas" (PtCalidad del real) */
  M.hzSecHtml = function (e) {
    var hs = e.hallazgos || [], q = M.hzSem(e), rs = e.revisiones || [], u = M.revUlt(e), cam = u ? M.revCambio(e) : '', fa = M.ME.rol === 'T-QA' && e.alcance.IL ? M.revFaltasEmitir(e) : [];
    var html = '<div class="sec" id="hz-sec"><div class="sec-h">' + I('check') + '<h5>Revisi\u00f3n de calidad</h5><span class="pill ' + { rojo: 't-rose', amarillo: 't-amber', verde: 't-green' }[q.c] + '" id="hz-sem" data-color="' + q.c + '">' + { rojo: 'Rojo', amarillo: 'Amarillo', verde: 'Verde' }[q.c] + '</span><span class="src" id="cal-conteo">Sin resolver: ' + conteo(q) + '</span><span class="sp"></span><button class="btn btn-sm btn-primary" data-act="newHallazgo" id="hz-new">' + I('plus') + 'Registrar hallazgo</button></div>';
    html += '<div class="src" id="hz-nota">Con un hallazgo A abierto no hay emisi\u00f3n (RN-PT-92). El amarillo no bloquea: avisa.</div>';
    html += hs.length ? hs.map(function (x) { return hzRow(e, x); }).join('') : '<div class="muted" id="cal-vacio" style="margin-top:8px;font-size:12.5px">Todav\u00eda no hay hallazgos.</div>';
    html += '</div><div class="sec" id="cal-rondas" style="margin-top:12px"><div class="sec-h">' + I('history') + '<h5>Rondas</h5><span class="sp"></span>' + (e.alcance.IL ? '<button class="btn btn-sm btn-primary" data-act="hzInforme" id="hz-inf">Emitir la revisi\u00f3n</button>' : '') + '</div>';
    if (fa.length && !M.encSoloLectura(e)) { html += '<div class="src" id="cal-faltas">' + h(fa.join('. ')) + '</div>'; }
    html += '<div id="hz-rev" data-vig="' + (u && !cam ? '1' : '0') + '">' + (rs.length ? rs.map(function (r) {
      var vig = r === u && !cam;
      return '<div class="obl-row" data-ronda="' + r.n + '" style="flex-wrap:wrap"><b>Ronda ' + r.n + '</b><span class="pill ' + (vig ? 't-green' : 't-slate') + '">' + (vig ? 'Vigente' : 'Sin efecto') + '</span><span style="overflow-wrap:anywhere">' + h(r.conclusion || '') + '</span><span class="sp"></span><span class="src">versi\u00f3n ' + (r.v || 1) + ' \u00b7 ' + h(M.user(r.por).nombre) + ', ' + fdIso(r.f) + '</span>' +
        (r.ri ? '<button class="btn btn-sm btn-ghost" data-act="hzBajar" data-ri="' + r.ri[0] + '">Informe</button><button class="btn btn-sm btn-ghost" data-act="hzBajar" data-ri="' + r.ri[1] + '">Matriz de hallazgos</button>' : '') + '</div>' +
        (r === u && r.control ? '<div class="src" id="hz-ctl">Control de cierre frente a la ronda ' + (r.n - 1) + ': ' + h(r.control) + '.</div>' : '');
    }).join('') : '<div class="muted" style="font-size:12.5px">' + (e.alcance.IL ? 'Falta la primera ronda: es requisito de C-EMI.' : 'Sin rondas.') + '</div>') + '</div>';
    return html + '<div class="src-box">Cada ronda deja en el expediente el informe en Word y la matriz de hallazgos en Excel. Si despu\u00e9s cambia el contenido o un hallazgo, la ronda pierde efecto y hace falta otra.</div></div>';
  };
  M.tCalidad = function (e) { return M.hzSecHtml(e); };
  ACT.hzBajar = function (el) { var e = F.e, ri = el.getAttribute('data-ri'), a = (e.expediente || []).filter(function (x) { return x.ri === ri; }).slice(-1)[0]; M.toast('Descarga simulada: ' + (a ? a.nombre : ri)); return true; };

  ACT.newHallazgo = function () {
    var e = F.e;
    if (M.ME.id === e.docId) { return negar(e, 'RN-PT-93: quien document\u00f3 el encargo no es su revisor de calidad'); }
    var ris = (e.expediente || []).map(function (x) { return '<option value="' + x.ri + '">' + x.ri + ' \u00b7 ' + h(x.nombre) + '</option>'; }).join('');
    var body = '<div class="fx"><div class="fld"><label for="hz-sev">Severidad <span class="req">*</span></label><select class="in" id="hz-sev">' + Object.keys(M.HZ_SEV).map(function (k) { return '<option value="' + k + '">' + k + ' \u00b7 ' + M.HZ_SEV[k] + '</option>'; }).join('') + '</select></div>' +
      '<div class="fld"><label>Capa <span class="req">*</span></label><select class="in" id="hz-capa"><option value="">Elija\u2026</option>' + M.HZ_CAPAS.map(function (c) { return '<option value="' + c + '">' + h(M.hzCapaTxt(c)) + '</option>'; }).join('') + '</select><span class="help">El c\u00f3digo sale de la capa: C2-1, C2-2\u2026</span></div>' +
      '<div class="fld"><label>Tipo <span class="req">*</span></label><select class="in" id="hz-tipo"><option value="">Elija\u2026</option>' + Object.keys(M.HZ_TIPOS).map(function (k) { return '<option value="' + k + '">' + h(M.HZ_TIPOS[k]) + '</option>'; }).join('') + '</select></div>' +
      '<div class="fld w3"><label>Soporte del expediente <span class="req">*</span></label><select class="in" id="hz-ri"><option value="">Elija\u2026</option>' + ris + '</select><span class="help">Sin soporte el hallazgo no se guarda (RN-PT-91).</span></div>' +
      '<div class="fld w3"><label>Ubicaci\u00f3n: secci\u00f3n, tabla o p\u00e1gina</label><input class="in" id="hz-ubic" placeholder="Ej.: secci\u00f3n 3.10, tabla 4"></div>' +
      '<div class="fld w6"><label>Qu\u00e9 dice el documento <span class="req">*</span></label><input class="in" id="hz-txt" placeholder="Ej.: tasa del pr\u00e9stamo con error de escala"></div>' +
      '<div class="fld w6"><label>Evidencia</label><input class="in" id="hz-evid" placeholder="Ej.: el contrato fija 8,5 % anual"></div>' +
      '<div class="fld w3"><label>Efecto</label><input class="in" id="hz-efecto" placeholder="Qu\u00e9 pasa si la DIAN lo revisa"></div>' +
      '<div class="fld w3"><label>Correcci\u00f3n propuesta</label><input class="in" id="hz-corr" placeholder="Qu\u00e9 debe cambiar el documentador"></div></div>';
    modal('Registrar hallazgo', body, '<button class="btn btn-primary" data-act="saveHallazgo" id="hz-save">Registrar</button>', 'md');
    return true;
  };
  ACT.saveHallazgo = function () {
    var e = F.e, v = function (id) { var el = M.$('#' + id); return el ? el.value.trim() : ''; }, err = function (id) { M.$('#' + id).closest('.fld').classList.add('err'); };
    var ri = v('hz-ri'), txt = v('hz-txt'), tp = v('hz-tipo'), capa = v('hz-capa'), sev = v('hz-sev');
    if (M.ME.id === e.docId) { return negar(e, 'RN-PT-93: quien document\u00f3 el encargo no es su revisor de calidad'); }
    if (!ri) { err('hz-ri'); M.toast('Elija el soporte del expediente (RI-nn): sin \u00e9l el hallazgo no se guarda (RN-PT-91)'); return false; }
    if (!txt) { err('hz-txt'); M.toast('Escriba qu\u00e9 dice el documento'); return false; }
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
    modal('Corregido en parte \u00b7 ' + nom(x), '<p class="muted" style="margin:0 0 10px">' + h(x.txt) + ' (' + x.ri + ')</p><div class="fx"><div class="fld w6"><label>Qu\u00e9 se corrigi\u00f3 <span class="req">*</span></label><textarea class="in" id="hp-ev" placeholder="Qu\u00e9 parte qued\u00f3 corregida y d\u00f3nde se ve"></textarea></div><div class="fld w6"><label>Qu\u00e9 falta <span class="req">*</span></label><textarea class="in" id="hp-falta" placeholder="Lo que todav\u00eda debe corregir el documentador"></textarea></div></div>',
      '<button class="btn btn-primary" data-act="hzParcialOk" data-id="' + x.id + '" id="hp-ok">Guardar</button>');
    return true;
  };
  ACT.hzParcialOk = function (el) {
    var e = F.e, x = hz(e, el.getAttribute('data-id')), ev = M.$('#hp-ev').value.trim(), fa = M.$('#hp-falta').value.trim();
    if (!ev) { M.$('#hp-ev').closest('.fld').classList.add('err'); M.toast('Escriba qu\u00e9 se corrigi\u00f3 y qu\u00e9 falta'); return false; }
    if (!fa) { M.$('#hp-falta').closest('.fld').classList.add('err'); M.toast('Escriba qu\u00e9 se corrigi\u00f3 y qu\u00e9 falta'); return false; }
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
    modal('Aceptar con motivaci\u00f3n \u00b7 ' + nom(x), '<p class="muted" style="margin:0 0 10px">' + h(x.txt) + ' (' + x.ri + ') \u00b7 severidad ' + x.sev + ', ' + M.HZ_SEV[x.sev] + '</p><div class="note amber" style="margin-bottom:10px">' + I('alert') + '<div>El hallazgo no se corrige: la firma lo asume. Queda con su nombre, la fecha y la motivaci\u00f3n en la matriz de hallazgos y en la bit\u00e1cora.</div></div><div class="fld"><label>Por qu\u00e9 se acepta (m\u00ednimo 20 caracteres) <span class="req">*</span></label><textarea class="in" id="ha-mot" placeholder="Por qu\u00e9 la firma emite con este hallazgo sin corregir"></textarea></div>',
      '<button class="btn btn-primary" data-act="hzAceptarOk" data-id="' + x.id + '" id="ha-ok">Guardar</button>');
    return true;
  };
  ACT.hzAceptarOk = function (el) {
    var e = F.e, x = hz(e, el.getAttribute('data-id')), mot = M.$('#ha-mot').value.trim();
    if (!puedeAceptar(e)) { return false; }
    if (mot.length < 20) { M.$('#ha-mot').closest('.fld').classList.add('err'); M.toast('Explique por qu\u00e9 se acepta, con al menos 20 caracteres'); return false; }
    x.estado = 'Aceptado con motivaci\u00f3n'; x.acep = { por: M.ME.id, f: hoy(), motivo: mot };
    M.log(e, 'Hallazgo ' + nom(x) + ' (' + x.sev + ') ACEPTADO CON MOTIVACI\u00d3N por ' + M.ME.nombre + ': ' + mot); M.closeModal(); M.refreshFicha(); M.toast('Hallazgo ' + nom(x) + ' aceptado con motivaci\u00f3n; sem\u00e1foro: ' + e.sem.c);
    return true;
  };
  /* Cierre de la ronda: informe de revision y matriz de hallazgos, con el control de cierre frente a la ronda anterior */
  function emitirRonda(e, conclusion) {
    var u = M.revUlt(e), hzDe = function (id) { return hz(e, id); };
    var q = M.hzSem(e), n = (e.revisiones || []).length + 1, cli = M.cliente(e.clienteId).nombre.normalize('NFD').replace(/[\u0300-\u036f]/g, '').toUpperCase().replace(/[^A-Z0-9]+/g, '_').replace(/^_+|_+$/g, '');
    var inf = M.addExp(e, 'Informe_Revision_AL_' + cli + '_' + e.ag + '.docx', '0,2 MB'), mat = M.addExp(e, 'Matriz_Hallazgos_AL_' + cli + '_' + e.ag + '.xlsx', '0,1 MB');
    var ctl = '';
    if (u) {
      var ids = Object.keys(u.estados).filter(function (id) { return u.estados[id] === 'Abierto' || u.estados[id] === 'Parcial'; }), ahora = function (st) { return ids.filter(function (id) { var x = hzDe(id); return x && x.estado === st; }).length; };
      var nuevos = (e.hallazgos || []).filter(function (x) { return !(x.id in u.estados); }).length;
      ctl = 'de ' + ids.length + ' hallazgo(s) sin resolver, ' + ahora('Cerrado') + ' cerrado(s), ' + ahora('Aceptado con motivaci\u00f3n') + ' aceptado(s) con motivaci\u00f3n, ' + ahora('Parcial') + ' parcial(es) y ' + ahora('Abierto') + ' abierto(s); ' + nuevos + ' nuevo(s)';
    }
    e.revisiones = (e.revisiones || []).concat([{ n: n, por: M.ME.id, f: hoy(), huella: M.revHuella(e), sem: q.c, ab: { A: q.A, B: q.B, C: q.C, D: q.D }, total: (e.hallazgos || []).length, estados: estadosDe(e), ri: [inf.ri, mat.ri], control: ctl, conclusion: conclusion, v: verEnCurso(e) }]);
    M.log(e, 'Revisi\u00f3n de calidad ' + n + ' emitida por ' + M.ME.nombre + ': sem\u00e1foro ' + q.c + ' (' + q.txt + '). Conclusi\u00f3n: ' + conclusion + '. Informe de revisi\u00f3n ' + inf.ri + ' v' + inf.v + ' y matriz de hallazgos ' + mat.ri + ' v' + mat.v + ' (hojas 00_Resumen a 06_Bitacora)' + (ctl ? '. Control de cierre: ' + ctl : ''));
    M.refreshFicha(); M.toast('Ronda ' + n + ' emitida: sem\u00e1foro de calidad ' + q.c);
    return true;
  }
  function puedeEmitir(e) {
    if (M.ME.id === e.docId) { return negar(e, 'RN-PT-93: quien document\u00f3 el encargo no emite su revisi\u00f3n de calidad'); }
    var f = M.revFaltasEmitir(e);
    if (f.length) { M.toast(f.join('. ')); return false; }
    return true;
  }
  ACT.hzInforme = function () {
    var e = F.e; if (!puedeEmitir(e)) { return false; }
    var q = M.hzSem(e);
    M.ptMotivo('Emitir la ronda ' + ((e.revisiones || []).length + 1), 'Sem\u00e1foro ' + q.c + '. Sin resolver: ' + conteo(q) + '. Se guardan en el expediente el informe y la matriz de hallazgos.', 'Emitir la revisi\u00f3n', 'hzInformeOk', 'Conclusi\u00f3n');
    return true;
  };
  ACT.hzInformeOk = function () {
    var e = F.e; if (!puedeEmitir(e)) { M.closeModal(); return false; }
    var c = M.ptMotivoVal('Conclusi\u00f3n'); if (!c) { return false; }
    M.closeModal(); return emitirRonda(e, c);
  };
  /* La revision de la correccion de una version nueva (RN-PT-106) es tambien una ronda de calidad:
     al dejarla revisada se emite su informe, para que la version 2 no quede sin revision vigente */
  var nvq0 = ACT.novVerQaOk;
  if (nvq0) { ACT.novVerQaOk = function (el) { var e = F.e, r = nvq0(el); if (r && e && e.alcance && e.alcance.IL && M.revFalta(e)) { emitirRonda(e, 'Correcci\u00f3n de la versi\u00f3n ' + verEnCurso(e) + ' revisada'); } return r; }; }
  permite(['T-QA'], 'hzParcial hzParcialOk hzInforme hzInformeOk hzCapa');
  permite(['T-SOC'], 'hzAceptar hzAceptarOk');
  propio('hzAceptar hzAceptarOk');

  /* =================== 2. Estado del encargo y de cada obligacion =================== */
  function alc(e) { return OBL.filter(function (k) { return e.alcance && e.alcance[k]; }); }
  /* Documentada: la firma ya tiene listo lo que va a entregar de esa obligacion */
  M.oblDocumentada = function (e, k) {
    if (k === 'DI') { return !!(e.paquete && e.paquete.estado === 'Generado'); }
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
  function cierreDe(e) { return e.cierre || null; }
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
  /* Conservacion y archivo: opciones del ano del encargo (AniosConservacion y DiasParaArchivar, en Parametros) */
  M.retencion = function (e) { return { anios: M.opcion(e.ag, 'AniosConservacion'), diasArchivo: M.opcion(e.ag, 'DiasParaArchivar') }; };
  function conserva(isoF, e) { var d = M.parseIso(isoF); return M.iso(new Date(d.getFullYear() + M.retencion(e).anios, d.getMonth(), d.getDate())); }
  M.encSoloLectura = function (e) { return !!(e && (e.archivo || cierreDe(e))); };
  /* Lo unico que sigue vivo en un encargo cerrado: descargar, y lo que llega despues (correccion, requerimiento de la DIAN) */
  var LIBRE = 'dlLink acuseVer novCorr novCorrOk novReq novReqOk imTrad'.split(' ');
  M.guardCal = function (k, el, campo) {
    var e = F.e;
    if (!e || !ROL[k] || LIBRE.indexOf(k) >= 0 || !M.encSoloLectura(e)) { return true; }
    M.toast('El encargo est\u00e1 ' + M.encEstado(e) + ': queda en solo consulta. Una correcci\u00f3n o un requerimiento de la DIAN se tramitan aparte');
    F.calBloq = (F.calBloq || 0) + 1;
    if (campo) { M.refreshFicha(); }
    return false;
  };
  var nbq0 = M.novBloqueo; M.novBloqueo = function (e) { return e && !e.lateral && M.encSoloLectura(e) ? 'el encargo est\u00e1 ' + M.encEstado(e).toLowerCase() : nbq0(e); };
  /* Barra que reemplaza los botones de la ficha cuando el encargo ya no se trabaja */
  M.cierreBarra = function (e) {
    var c = cierreDe(e); if (!c) { return ''; }
    return '<div class="f-actions" id="f-cerrado"><span class="pill t-slate">' + I('lock') + (e.archivo ? 'Archivado el ' + fdIso(e.archivo.f) : 'Cerrado el ' + fdIso(c.f)) + ' \u00b7 ' + h(M.user(c.por).nombre) + '</span><span class="muted" style="font-size:12px">' +
      (e.archivo ? 'Solo consulta. ' : 'Solo consulta. Se archiva el ' + fdIso(c.archivaEl) + '. ') + 'Se conserva hasta el ' + fdIso(c.conservaHasta) + ' (' + M.retencion(e).anios + ' a\u00f1os desde el cierre); al vencer, el sistema propone la eliminaci\u00f3n y una persona la aprueba.</span></div>';
  };
  /* Lo que falta para cerrar, como lo dice el real (FaltasCierre) */
  function faltasCierre(e) {
    var f = [], st = M.encEstado(e);
    if (st !== 'Entregado') { f.push(st + '. El encargo se cierra despu\u00e9s de entregado'); }
    if (!(e.doc && e.doc.pub) && !e.presentado) { f.push('No tiene entregables publicados en el sistema'); }
    var sin = alc(e).filter(function (k) { return !conAcuse(e, k); });
    if (sin.length) { f.push('Falta el acuse de ' + sin.map(function (k) { return M.OBL_CORTO[k]; }).join(', ')); }
    else if (M.opcionEnc(e, 'CierreExigeUltima') && e.doc && e.doc.pub) {
      var vieja = alc(e).filter(function (k) { var o = (e.oblEstado || {})[k] || {}; return o.estado !== 'No aplica' && !o.conDi && o.version && o.version < e.doc.pub.v; });
      if (vieja.length) { f.push('El acuse de ' + vieja.map(function (k) { return M.OBL_CORTO[k]; }).join(', ') + ' es de una versi\u00f3n anterior a la ' + e.doc.pub.v); }
    }
    var ab = (e.hallazgos || []).filter(M.hzAbierto);
    if (ab.length) { f.push(ab.length + ' hallazgo(s) de calidad sin resolver'); }
    return f;
  }
  M.faltasCierre = faltasCierre;
  function puedeCerrar(e) {
    if (M.ME.rol !== 'T-SOC' || M.ME.id !== e.socioId) { return negar(e, 'El encargo lo cierra su socio'); }
    var f = faltasCierre(e);
    if (f.length) { return negar(e, 'No se puede cerrar: ' + f.join('. ')); }
    return true;
  }
  /* Por que la persona actual no decide la emision (NoSocio y Segregacion del real); vacio si la decide */
  M.emiNoFirma = function (e) {
    if (M.ME.rol !== 'T-SOC') { return 'Solo el socio del encargo decide la emisi\u00f3n (C-EMI). Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt); }
    if (!e.socioId) { return 'Asigne primero el socio del encargo'; }
    if (!M.esSocioDe(e)) { return 'Solo ' + M.user(e.socioId).nombre + ', socio de este encargo, o su suplente vigente decide la emisi\u00f3n (C-EMI)'; }
    return M.ME.id === e.docId ? 'Segregaci\u00f3n de funciones (RN-PT-93): nadie revisa ni aprueba lo que hizo' : '';
  };
  /* Lo que se mira para saber si algo cambio desde que el socio devolvio la emision (opcion DevolverExigeCambio) */
  M.emiHuellaDev = function (e) { return JSON.stringify(M.emiHuella(e)) + '|' + (e.revisiones || []).length + '|' + (e.hallazgos || []).map(function (x) { return x.id + ':' + x.estado; }).join(','); };
  /* Pestana "Emision y entregables": los cuatro bloques del real (PtEmision) */
  M.tEmision = function (e) {
    var ro = M.encSoloLectura(e), falt = M.emiFaltas(e), ap = !!e.aprobadoPor, pub = !!(e.doc && e.doc.pub) || !!e.presentado;
    var camb = ap && !pub && M.emiCambios ? M.emiCambios(e) : [], vale = ap && !camb.length && (!falt.length || pub);
    var term = ro || pub || !!e.lateral || !!e.borrador, firma = M.ME.cara === 'firma', noF = firma ? M.emiNoFirma(e) : 'x';
    var ent = M.partesEnt(e), ver = (e.doc && e.doc.pub ? e.doc.pub.v : (e.doc && e.doc.nextV) || 1);
    var html = '<div class="sec" id="emi-cab"><div class="sec-h">' + I('lock') + '<h5>Compuerta C-EMI</h5><span class="pill ' + (vale ? 't-green' : ap ? 't-rose' : 't-amber') + '" id="emi-estado" data-aprobada="' + (vale ? '1' : '0') + '">' + (vale ? 'Aprobada' : ap ? 'Sin efecto' : 'Pendiente') + '</span><span class="src">versi\u00f3n ' + ver + '</span><span class="sp"></span>' +
      (term || !firma ? '' : (noF ? '' : '<button class="btn btn-sm" data-act="emiDevolver" id="emi-devolver">Devolver</button>' + (vale ? '' : '<button class="btn btn-sm btn-primary" data-act="fAprobar" id="emi-aprobar"' + (falt.length ? ' disabled' : '') + '>Aprobar la emisi\u00f3n</button>')) +
        (M.ME.rol === 'T-GER' ? '<button class="btn btn-sm btn-primary" data-act="fPublicar" id="f-pub"' + (vale ? '' : ' disabled title="Falta la aprobaci\u00f3n del socio (C-EMI)"') + '>Publicar los entregables</button>' : '')) + '</div>';
    if (e.doc && e.doc.v2 && !term) { html += '<div class="src" id="emi-motivo">Correcci\u00f3n: ' + h(e.doc.v2.motivo) + '</div>'; }
    if (camb.length) { html += '<div class="note red" id="emi-vencio" style="margin-top:8px">' + I('alert') + '<div>La aprobaci\u00f3n ya no vale: cambi\u00f3 ' + h(camb.join(', ')) + ' (RN-PT-105).</div></div>'; }
    if (!pub && falt.length) { html += '<div class="note amber" id="emi-faltas" style="margin-top:8px">' + I('alert') + '<div><b>Para emitir falta:</b>' + falt.map(function (x) { return '<div>' + h(x) + '</div>'; }).join('') + '</div></div>'; }
    else if (!ro && !pub) { html += '<div class="note" id="emi-listo" style="margin-top:8px">' + I('check') + '<div>' + (vale ? 'Todo listo: el gerente puede publicar.' : 'Todo listo: el socio puede aprobar.') + '</div></div>'; }
    if (firma && !term && noF && M.ME.rol === 'T-SOC') { html += '<div class="src" id="emi-no" style="margin-top:6px">' + h(noF) + '</div>'; }
    var dec = [];
    (e.emiHist || []).forEach(function (x) {
      if (x.aprobo) { dec.push({ a: 'Aprobada', c: 't-green', nota: 'Versi\u00f3n ' + (x.v || ver), por: x.aprobo, f: x.fAprob || x.f }); }
      dec.push({ a: x.a || 'Vuelve a pendiente', c: 't-rose', nota: x.motivo, por: x.por || x.aprobo, f: x.f });
    });
    if (ap) { dec.push({ a: 'Aprobada', c: 't-green', nota: 'Versi\u00f3n ' + ver, por: e.aprobadoPor, f: e.emiF || '' }); }
    html += dec.reverse().map(function (x) { return '<div class="obl-row" data-emi="' + x.a + '" style="flex-wrap:wrap"><span class="pill ' + x.c + '">' + x.a + '</span><span style="overflow-wrap:anywhere">' + h(x.nota || '') + '</span><span class="sp"></span><span class="src">' + h((M.user(x.por) || {}).nombre || '') + (x.f ? ', ' + fdIso(x.f) : '') + '</span></div>'; }).join('');
    html += '<div class="src-box">Aprueba el socio del encargo o su suplente vigente, y nunca quien document\u00f3 (RN-PT-93). La aprobaci\u00f3n vale para lo que se revis\u00f3: cualquier cambio la quita.</div></div>';
    /* Entregables publicados: lo mismo que ve el cliente, con "Abrir una version nueva" del gerente */
    var p1 = ent[0].replace('<div class="sec" id="entregables">', '<div class="sec" id="entregables" style="margin-top:12px">');
    var nv = (!ro && M.novVerBtn ? M.novVerBtn(e) : ''), i1 = p1.indexOf('</h5>');
    if (nv && i1 >= 0) { var j1 = p1.indexOf('</div>', i1); p1 = p1.slice(0, j1) + (p1.slice(i1, j1).indexOf('class="sp"') < 0 ? '<span class="sp"></span>' : '') + nv + p1.slice(j1); }
    html += '<div id="emi-pub">' + p1 + '</div>';
    html += '<div id="emi-obl">' + ent[1].replace('<div class="sec" id="acuses"', '<div class="sec" style="margin-top:12px" id="acuses"').replace('Estado por obligaci\u00f3n y acuses', 'Presentaci\u00f3n y acuses') + '</div>';
    var c = cierreDe(e), fc = c ? [] : faltasCierre(e);
    html += '<div class="sec" id="emi-cierre" style="margin-top:12px"><div class="sec-h">' + I('lock') + '<h5>Cierre</h5><span class="sp"></span>' + (!c && !e.lateral && !e.borrador && M.ME.rol === 'T-SOC' && M.encEstado(e) === 'Entregado' ? '<button class="btn btn-sm btn-primary" data-act="encCerrar" id="f-cerrar"' + (fc.length ? ' disabled' : '') + '>Cerrar el encargo</button>' : '') + '</div>' +
      (c ? '<div id="emi-cerrado" style="font-size:12.5px">Lo cerr\u00f3 ' + h(M.user(c.por).nombre) + ', ' + fdIso(c.f) + '. ' + (e.archivo ? 'Archivado.' : 'Se archiva el ' + fdIso(c.archivaEl) + '.') + ' Se conserva hasta el ' + fdIso(c.conservaHasta) + '.</div>'
        : '<div class="src" id="emi-nocierra">' + (fc.length ? h(fc.join('. ')) : 'Listo para que el socio lo cierre.') + '</div>') + '</div>';
    return html;
  };
  /* Devolver la emision (DevolverEmisionAsync del real): la decide quien la aprueba y pide el motivo */
  ACT.emiDevolver = function () {
    var e = F.e, no = M.emiNoFirma(e);
    if (no) { return negar(e, no); }
    var st = M.encEstado(e);
    if (['En elaboraci\u00f3n', 'En revisi\u00f3n de calidad', 'Emisi\u00f3n aprobada'].indexOf(st) < 0) { return negar(e, 'El encargo est\u00e1 ' + st.toLowerCase() + ': no hay emisi\u00f3n que devolver'); }
    M.ptMotivo('Devolver la emisi\u00f3n', 'El gerente y quien documenta reciben el motivo.', 'Devolver', 'emiDevolverOk');
    return true;
  };
  ACT.emiDevolverOk = function () {
    var e = F.e, no = M.emiNoFirma(e);
    if (no) { M.closeModal(); return negar(e, no); }
    var m = M.ptMotivoVal(null, 'Escriba el motivo de la devoluci\u00f3n: lo ve el gerente'); if (!m) { return false; }
    e.emiHist = (e.emiHist || []).concat([{ a: 'Devuelta', por: M.ME.id, aprobo: e.aprobadoPor || null, fAprob: e.emiF || '', v: (e.doc && e.doc.nextV) || 1, f: hoy(), motivo: m }]);
    e.aprobadoPor = null; e.emiHuella = null; e.aprobSupl = null; e.aprobCel = null; e.emiDevuelta = { f: hoy(), por: M.ME.id, huella: M.emiHuellaDev(e) };
    M.log(e, 'Compuerta C-EMI devuelta por el socio: ' + m);
    M.log(e, 'Aviso a ' + [e.gerenteId, e.docId].filter(function (u, i, a) { return u && a.indexOf(u) === i; }).map(function (u) { return M.user(u).nombre; }).join(' y ') + ': ' + e.codigo + ': emisi\u00f3n devuelta. ' + M.ME.nombre + ' devolvi\u00f3 la emisi\u00f3n: ' + m);
    M.closeModal(); M.recalc(e); M.persist(); M.refreshFicha(); M.toast('Compuerta C-EMI devuelta por el socio: ' + m); return true;
  };
  permite(['T-SOC'], 'emiDevolver emiDevolverOk'); propio('emiDevolver emiDevolverOk');
  /* La opcion del ano "DevolverExigeCambio": tras devolver, hace falta un cambio o una ronda nueva para volver a aprobar */
  var efDev = M.emiFaltas;
  M.emiFaltas = function (e) {
    var out = efDev(e), d = e.emiDevuelta;
    if (d && !e.aprobadoPor && M.opcionEnc(e, 'DevolverExigeCambio') && d.huella === M.emiHuellaDev(e)) { out.push('El socio devolvi\u00f3 la emisi\u00f3n y nada ha cambiado: haga la correcci\u00f3n' + (e.alcance.IL ? ' o emita una ronda nueva de calidad' : '')); }
    return out;
  };
  /* Personas del cliente que reciben el aviso de la publicacion: las de su portal, sin el invitado externo */
  M.pubPersonas = function (e) { return M.USERS.filter(function (u) { return u.cara === 'cliente' && u.clienteId === e.clienteId && u.rol !== 'C-INV' && !u.baja; }); };
  /* Publicar pide confirmacion (PtConfirmar): a quien le llega y que archivos salen */
  ACT.fPublicar = function () {
    var e = F.e;
    if (M.ME.rol !== 'T-GER') { M.toast('Los entregables los publica el gerente. Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt)); return false; }
    e.doc = e.doc || { nodos: {}, verificado: false, pub: null };
    if (e.doc.pub) { M.toast('La versi\u00f3n ' + e.doc.pub.v + ' ya est\u00e1 publicada y es inmutable'); return false; }
    M.recalc(e);
    if (!e.aprobadoPor || M.emiFaltas(e).length) { return ACT.fPublicarOk(); }
    var v = e.doc.nextV || 1, ar = M.pubArchivos(e, v), n = M.pubPersonas(e).length;
    M.modal('<div class="modal-head"><h3>Publicar la versi\u00f3n ' + v + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div id="pub-cliente">Le llega a <b>' + h(M.cliente(e.clienteId).nombre) + '</b>: ' + (n === 0 ? 'nadie de la empresa tiene acceso al portal todav\u00eda, as\u00ed que nadie recibe el aviso.' : n === 1 ? 'una persona de su portal recibe el aviso.' : n + ' personas de su portal reciben el aviso.') + '</div><div style="margin-top:8px"><b>' + ar.length + ' archivos:</b></div><ul id="pub-archivos" style="margin:4px 0 0;padding-left:18px;font-size:12.5px;overflow-wrap:anywhere">' + ar.map(function (x) { return '<li>' + h(x) + '</li>'; }).join('') + '</ul></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal" id="cf-no">Cancelar</button><button class="btn btn-primary" data-act="fPublicarOk" id="cf-si">Publicar</button></div>', 'md');
    return true;
  };
  permite(['T-GER'], 'fPublicarOk'); propio('fPublicarOk');
  ACT.encCerrar = function () {
    var e = F.e;
    if (!puedeCerrar(e)) { return false; }
    var hs = e.hallazgos || [], cer = hs.filter(function (x) { return x.estado === 'Cerrado'; }).length, ace = hs.filter(function (x) { return x.estado === 'Aceptado con motivaci\u00f3n'; }).length;
    var body = '<div class="src-box" id="ec-obl"><b>Obligaciones cumplidas</b>' + alc(e).map(function (k) { var o = e.oblEstado[k]; return '<div class="obl-row"><span class="pill t-violet">' + M.OBL_CORTO[k] + '</span><span>' + h(o.estado) + ' \u00b7 ' + h(o.acuse || '') + (o.fPres ? ' <span class="src">' + fdIso(o.fPres) + '</span>' : '') + '</span></div>'; }).join('') + '</div>' +
      '<div class="src-box" id="ec-hz" style="margin-top:8px"><b>Calidad:</b> ' + (hs.length ? cer + ' hallazgo(s) cerrado(s) y ' + ace + ' aceptado(s) con motivaci\u00f3n; ninguno sin resolver.' : 'sin hallazgos.') + '</div>' +
      '<div class="note" id="ec-ret" style="margin-top:8px">' + I('lock') + '<div>Al cerrar, el encargo queda en <b>solo consulta</b>. El sistema lo archiva solo el <b>' + fdIso(M.iso(M.addDays(M.TODAY, M.retencion(e).diasArchivo))) + '</b> (' + M.retencion(e).diasArchivo + ' d\u00edas despu\u00e9s) y lo conserva hasta el <b>' + fdIso(conserva(hoy(), e)) + '</b> (' + M.retencion(e).anios + ' a\u00f1os desde el cierre). <span class="src">Los dos plazos son opciones del a\u00f1o, en Par\u00e1metros (Cierre y conservaci\u00f3n).</span></div></div>';
    modal('Cerrar el encargo', '<p class="muted" id="ec-texto" style="margin:0 0 10px;font-size:13px">Despu\u00e9s de cerrarlo ya no se abren versiones nuevas ni se cargan acuses.</p>' + body, '<button class="btn btn-primary" data-act="encCerrarOk" id="ec-ok">' + I('lock') + 'Cerrar el encargo</button>', 'md');
    return true;
  };
  ACT.encCerrarOk = function () {
    var e = F.e;
    if (!puedeCerrar(e)) { M.closeModal(); return false; }
    e.cierre = { por: M.ME.id, f: hoy(), archivaEl: M.iso(M.addDays(M.TODAY, M.retencion(e).diasArchivo)), conservaHasta: conserva(hoy(), e) };
    M.log(e, 'Encargo CERRADO por ' + M.ME.nombre + ': todas las obligaciones con acuse y sin hallazgos por resolver. Queda en solo consulta; se archiva el ' + fdIso(e.cierre.archivaEl) + ' y se conserva hasta el ' + fdIso(e.cierre.conservaHasta) + ' (retenci\u00f3n de ' + M.retencion(e).anios + ' a\u00f1os, opci\u00f3n del a\u00f1o)');
    M.closeModal(); M.refreshFicha(); M.toast('Encargo cerrado. Se archiva en ' + M.retencion(e).diasArchivo + ' d\u00edas y se conserva ' + M.retencion(e).anios + ' a\u00f1os');
    return true;
  };
  permite(['T-SOC'], 'encCerrar encCerrarOk'); propio('encCerrar encCerrarOk');
  /* El proceso diario archiva lo cerrado cuando llega su fecha; nunca borra */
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
  /* Persona de la empresa sin rol en Precios de Transferencia (el real no le muestra ningun encargo): solo ve Parametros.
     Los roles los asigna un administrador de la empresa en Parametros, ventana "Roles del equipo" (prog.js). */
  M.esPlat = function () { return M.ME.cara === 'firma' && !(M.conRolPt && M.conRolPt()); };
  /* Cliente: el lector consulta y descarga; el invitado externo diligencia lo asignado hasta su fecha */
  permite(['C-ADM', 'C-COL', 'C-LEC', 'C-INV'], 'portalForm piClave piVer piPasskey piEntrar');
  permite(['C-ADM', 'C-COL', 'C-INV'], 'fval tval mval tblAdd tblRm fmulti fileUp fileRm fileOtro fileOtroOk formSubmit formEnviarOk brecha obsResp f2Plantilla f2Recargar f2Conf');
  permite(['C-ADM'], 'formPedir formPedirOk eqSecs eqSecsOk eqAnular eqAnularOk eqQuitar eqQuitarOk');
  permite(['C-ADM', 'C-COL', 'C-LEC', 'T-MET', 'T-GER', 'T-SOC', 'T-DOC', 'T-QA'], 'dlLink');
  permite(['C-ADM', 'C-COL', 'T-GER', 'T-SOC'], 'cargarAcuse acuseOk');
  /* Cargar archivos sueltos para la firma: ni el lector ni la invitada externa (ella solo adjunta dentro de su formulario) */
  permite(['T-MET', 'T-GER', 'T-SOC', 'T-DOC', 'T-QA', 'C-ADM', 'C-COL'], 'novSubir novKdmPick');
  permite(['C-ADM'], 'eqRenovar eqRenovarOk');
  /* El lector y el invitado externo no cargan acuses: se lo dice su propio mensaje, no el de la firma */
  var ab0 = M.acuseBloqueo;
  if (ab0) { M.acuseBloqueo = function (e, k) { return M.ME.cara === 'cliente' && ['C-LEC', 'C-INV'].indexOf(M.ME.rol) >= 0 ? 'Su acceso (' + M.ME.rolTxt.toLowerCase() + ') no carga acuses: lo hace el administrador o un colaborador de su empresa' : ab0(e, k); }; }
  var pa0 = M.puedeAcuse; M.puedeAcuse = function (e) { return pa0(e) && ['C-LEC', 'C-INV'].indexOf(M.ME.rol) < 0; };
  function acc(id) { return M.ACC[id] || (M.ACC[id] = { estado: 'Activo', secs: M.FORM_KEYS.slice() }); }
  function invVencida(a) { return !!a.inv && M.diffDays(M.TODAY, M.parseIso(a.inv)) > 3; }
  M.accEstado = function (u) {
    var a = M.ACC[u.id] || { estado: 'Activo' };
    if (M.accVencido(a)) { return ['Acceso vencido', 't-rose']; }
    if (a.estado === 'Activo') { return ['Activo', 't-green']; }
    return invVencida(a) ? ['Invitaci\u00f3n vencida', 't-rose'] : ['Invitado', 't-amber'];
  };
  function sinAcceso() { var a = M.ME.cara === 'cliente' && M.ACC[M.ME.id]; return a && (M.accVencido(a) ? 'venc' : ''); }
  var pg0 = M.portalGate;
  M.portalGate = function () {
    var a = M.ACC[M.ME.id], s = sinAcceso();
    if (!s) { return pg0(); }
    var box = '<div class="sec" style="max-width:520px;margin:30px auto" id="pi-box"><div class="sec-h">' + I('lock') + '<h5>Acceso vencido</h5></div>';
    box += '<p id="pi-venc" style="font-size:13px">Su acceso como invitado externo venci\u00f3 el ' + fdIso(a.vence) + '. Un invitado externo entra siempre con fecha de vencimiento: pida al administrador de la empresa que lo renueve.</p>';
    M.$('#tab-portal').innerHTML = box + '</div>'; return true;
  };
  var ev0 = M.encVisibles; M.encVisibles = function () { return sinAcceso() ? [] : ev0(); };
  var rp0 = M.renderPortal;
  M.renderPortal = function () {
    rp0();
    var box = M.$('#tab-portal'), a = M.ACC[M.ME.id];
    if (!box || M.ME.cara !== 'cliente' || M.$('#pi-box') || ['C-LEC', 'C-INV'].indexOf(M.ME.rol) < 0) { return; }
    var txt = M.ME.rol === 'C-LEC' ? '<b>Acceso de solo lectura.</b> Puede consultar los formularios y descargar lo que la firma publique. No diligencia ni env\u00eda.'
      : '<b>Acceso de invitado externo hasta el ' + fdIso(a.vence) + '.</b> Solo entra al encargo y a las secciones que le asign\u00f3 el administrador de la empresa. Al vencer la fecha el acceso se cierra solo.';
    box.insertAdjacentHTML('afterbegin', '<div class="note blue" id="rol-nota" style="margin-bottom:14px">' + I(M.ME.rol === 'C-LEC' ? 'eye' : 'clock') + '<div>' + txt + '</div></div>');
  };
  /* Estado del acceso en "Mi equipo"; el administrador del cliente renueva al externo vencido */
  M.accPillCli = function (u) {
    var st = M.accEstado(u), a = M.ACC[u.id] || {};
    return '<span class="pill ' + st[1] + '" data-accu="' + u.id + '">' + st[0] + '</span>' +
      (st[0] === 'Acceso vencido' && M.ME.rol === 'C-ADM' ? '<button class="btn btn-sm" data-act="eqRenovar" data-u="' + u.id + '" id="eq-ren-' + u.id + '">Renovar</button>' : '');
  };
  ACT.eqRenovar = function (el) {
    var u = M.user(el.getAttribute('data-u')), a = acc(u.id);
    modal('Renovar el acceso de ' + h(u.nombre), '<p class="muted" style="margin:0 0 10px">Venci\u00f3 el ' + fdIso(a.vence) + '. Un invitado externo siempre entra con fecha de vencimiento.</p><div class="fld"><label>Acceso hasta <span class="req">*</span></label><input class="in" type="date" id="eqr-f"></div>',
      '<button class="btn btn-primary" data-act="eqRenovarOk" data-u="' + u.id + '" id="eqr-ok">Renovar</button>');
    return true;
  };
  ACT.eqRenovarOk = function (el) {
    var u = M.user(el.getAttribute('data-u')), a = acc(u.id), f = M.$('#eqr-f').value;
    if (!f || f <= hoy()) { M.$('#eqr-f').closest('.fld').classList.add('err'); M.toast('Ponga una fecha de vencimiento posterior a hoy'); return false; }
    a.vence = f;
    M.ENCARGOS.filter(function (e) { return e.clienteId === u.clienteId && M.accEnc(a, e); }).forEach(function (e) { M.log(e, 'Acceso de ' + u.nombre + ' (invitado externo) renovado hasta el ' + fdIso(f) + ' por ' + M.ME.nombre + ' (RN-PT-98)'); });
    M.persist(); M.closeModal(); M.renderPortal(); M.toast('Acceso renovado hasta el ' + fdIso(f)); return true;
  };

  /* ---- Sin rol en Precios de Transferencia (administrador de la empresa, soporte): nunca el contenido de un encargo ---- */
  function platNiega(e) {
    var txt = 'Encargo no encontrado.';
    F.platDeny = (F.platDeny || 0) + 1; M.toast(txt);
    if (e) { M.log(e, 'Acceso al contenido denegado a ' + M.ME.nombre + ' (' + M.ME.rolTxt + '): este rol no lee formularios, matriz, documentos, hallazgos ni cifras'); M.persist(); }
    return false;
  }
  M.platNiega = platNiega;
  var oe0 = M.openEnc;
  M.openEnc = function (id, tab) {
    if (M.esPlat()) { return platNiega(M.enc(id)); }
    if (sinAcceso()) { M.toast('Su acceso est\u00e1 vencido'); return false; }
    /* Un usuario del cliente solo abre los encargos a los que tiene acceso (el acceso es por encargo) */
    var ex = M.enc(id);
    if (M.ME.cara === 'cliente' && ex && !M.encVisibles().some(function (x) { return x.id === id; })) { M.log(ex, 'Intento bloqueado: ' + M.ME.nombre + ' quiso abrir este encargo sin tener acceso'); M.persist(); F.nvBloq = (F.nvBloq || 0) + 1; M.toast('No tiene acceso a ese formulario'); return false; }
    return oe0(id, tab);
  };

  /* Vencimiento en la grilla: un encargo con todo presentado ya no "vence" ni se pinta en rojo. */
  M.dueEnc = function (e) {
    if (e && e.presentado && e.vence) { return M.fd(e.vence) + '<span class="due t-slate" title="Todas las obligaciones tienen su acuse">presentado</span>'; }
    return M.dueHtml(e.vence);
  };
})();
