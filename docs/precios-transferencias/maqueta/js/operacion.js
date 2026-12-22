/* =====================================================================
   MAQUETA Precios de Transferencia - ENTREGABLES Y OPERACION (ola D).
   - Chequeo del XML 1125: el archivo descargado (o uno traido de otro
     sistema) se revisa contra 15 chequeos: estructura, reglas R1125 que se
     ven en el archivo y cuadre con la matriz vigente.
   - Hora Colombia y UTC: cada evento de la bitacora guarda la hora; se ve
     en hora Colombia (UTC-5) o en UTC. El vencimiento legal es una fecha
     del calendario colombiano, sin hora.
   - Suplencias: la socia delega la aprobacion C-EMI por fechas a otro
     socio; nunca al documentador del encargo; vence sola.
   - Aprobacion desde el celular: enlace personal al socio (o a su suplente
     vigente), pagina para pantalla de telefono y confirmacion con huella o
     PIN del telefono (simulada).
   Ver docs/precios-transferencias/OPERACION.md.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON, F = M.F;
  function esc(s) { return h(String(s == null ? '' : s)); }
  function pill(cls, t, id) { return '<span class="pill ' + cls + '"' + (id ? ' id="' + id + '"' : '') + '>' + t + '</span>'; }
  function hoy() { return M.iso(M.TODAY); }
  function fdIso(s) { return s ? M.fd(M.parseIso(s)) : ''; }
  function firma() { return M.ME.cara === 'firma'; }

  /* =================== Hora del dia (hora Colombia, UTC-5) =================== */
  M.HORA = M.load('hora', null); if (M.HORA == null) { M.HORA = 8 * 60; }
  M.ZONA = 'CO';
  function hhmm(min) { min = Math.max(0, Math.min(23 * 60 + 59, Math.round(min))); return ('0' + Math.floor(min / 60)).slice(-2) + ':' + ('0' + (min % 60)).slice(-2); }
  function parseHora(s) { var m = String(s || '').match(/^(\d{1,2}):(\d{2})$/); if (!m || +m[1] > 23 || +m[2] > 59) { return null; } return +m[1] * 60 + +m[2]; }
  M.horaTxt = function () { return hhmm(M.HORA); };
  /* Fecha y hora de un evento en la zona elegida */
  M.cuando = function (f, hr, zona) {
    if (!hr) { return { f: f, h: '', z: '' }; }
    var min = parseHora(hr);
    if ((zona || M.ZONA) === 'UTC') { min += 5 * 60; var d = M.parseIso(f); if (min >= 1440) { min -= 1440; d = M.addDays(d, 1); } return { f: M.iso(d), h: hhmm(min), z: 'UTC' }; }
    return { f: f, h: hhmm(min), z: 'hora Colombia' };
  };
  M.bitFecha = function (b) { var c = M.cuando(b.f, b.h); return M.fd(M.parseIso(c.f)) + (c.h ? ' \u00b7 ' + c.h + ' ' + c.z : ''); };
  M.bitHead = function () {
    return '<div class="sec" id="bit-zona-box" style="margin-bottom:10px"><div style="display:flex;gap:10px;align-items:center;flex-wrap:wrap"><span class="muted" style="font-size:12px">Ver las horas en</span>' +
      '<select class="in" id="bit-zona" data-on="change:bitZona" style="width:auto"><option value="CO"' + (M.ZONA === 'CO' ? ' selected' : '') + '>Hora Colombia (UTC-5)</option><option value="UTC"' + (M.ZONA === 'UTC' ? ' selected' : '') + '>UTC</option></select>' +
      '<span class="src">Se guardan en UTC y se muestran en hora Colombia; Colombia no tiene horario de verano. El vencimiento legal es una fecha del calendario colombiano, sin hora.</span></div></div>';
  };
  ON.bitZona = function (el) { M.ZONA = el.value === 'UTC' ? 'UTC' : 'CO'; M.renderFichaBody(); return true; };
  var logOrig = M.log;
  M.log = function (e, t) { logOrig(e, t); var b = e.bitacora && e.bitacora[0]; if (b && !b.h) { b.h = hhmm(M.HORA); M.HORA = Math.min(M.HORA + 3, 23 * 60 + 59); } };
  var avOrig = M.avanzarDias;
  M.avanzarDias = function (n) { var r = avOrig(n); if (n > 0) { M.HORA = 8 * 60; } return r; };
  if (ACT.lkWait) { var lkOrig = ACT.lkWait; ACT.lkWait = function (el) { M.HORA = Math.min(M.HORA + 16, 23 * 60 + 59); return lkOrig(el); }; }
  /* Reloj de la maqueta: ademas de los dias, la hora (hora Colombia) */
  var rlOrig = ACT.reloj;
  ACT.reloj = function (el) {
    var r = rlOrig(el), b = M.$('#reloj-body');
    if (b) { b.insertAdjacentHTML('beforeend', '<div class="fld" style="margin-top:10px"><label>Hora del d\u00eda (hora Colombia)</label><input class="in" id="reloj-hora" value="' + hhmm(M.HORA) + '" placeholder="HH:MM"></div>'); }
    return r;
  };
  var rokOrig = ACT.relojOk;
  ACT.relojOk = function (el) {
    var v = (M.$('#reloj-hora') || {}).value, hr = v == null || v === '' ? null : parseHora(v);
    if (v && hr == null) { M.toast('Hora no v\u00e1lida: use HH:MM, de 00:00 a 23:59'); return false; }
    var r = rokOrig(el); if (hr != null) { M.HORA = hr; }
    var res = M.$('#reloj-res'); if (res && hr != null) { res.insertAdjacentHTML('beforeend', '<div class="src-box" id="reloj-hora-res" style="margin-top:8px">Hora: <b>' + hhmm(hr) + ' hora Colombia</b> (' + (function () { var c = M.cuando(hoy(), hhmm(hr), 'UTC'); return c.h + ' UTC del ' + M.fd(M.parseIso(c.f)); })() + ').</div>'); }
    return r;
  };
  /* =================== Chequeo del XML 1125 =================== */
  var XC = [
    ['X01', 'XML bien formado'],
    ['X02', 'Codificaci\u00f3n ISO-8859-1'],
    ['X03', 'Nombre del archivo Dmuisca_ con formato 01125 versi\u00f3n 13'],
    ['X04', 'Encabezado: formato 1125, versi\u00f3n 13, a\u00f1o y periodo'],
    ['R1125-01', 'Tipos 61 a 63 con naturaleza de la operaci\u00f3n'],
    ['R1125-02', 'Fuera de 61 a 63 sin naturaleza de la operaci\u00f3n'],
    ['R1125-03', 'Tipos 30 a 58 con costo o deducci\u00f3n'],
    ['R1125-05', 'Pr\u00e9stamos (13 y 42) con principal y saldo'],
    ['R1125-06', 'Con PC el indicador va vac\u00edo'],
    ['R1125-07', 'Con PR, CA o TU el indicador es obligatorio'],
    ['R1125-10', 'Resultado fuera del rango con ajuste'],
    ['R1125-11', 'Extranjeros (documento 43) con NIT de la serie 444444001'],
    ['R1125-12', 'Zona franca (vinculaci\u00f3n 6) con NIT colombiano (31) y pa\u00eds 170'],
    ['R1125-14', 'Totales del encabezado: registros y valor total'],
    ['X15', 'Coincide con la matriz vigente del encargo']
  ];
  M.XC = XC;
  M.xmlCheck = function (txt, nombre, e) {
    var res = {}, put = function (k, ok, det) { res[k] = { estado: ok === null ? 'No aplica' : ok ? 'Cumple' : 'Incumple', det: det || '' }; };
    var doc = null; try { doc = new DOMParser().parseFromString(txt, 'application/xml'); } catch (x) { doc = null; }
    var bad = !doc || doc.getElementsByTagName('parsererror').length;
    put('X01', !bad, bad ? 'El archivo no es un XML v\u00e1lido' : '');
    put('X02', /^<\?xml[^>]*encoding="ISO-8859-1"/.test(txt), /encoding="([^"]+)"/.test(txt) ? 'Declara ' + txt.match(/encoding="([^"]+)"/)[1] : 'Sin declaraci\u00f3n de codificaci\u00f3n');
    put('X03', /^Dmuisca_\d{2}01125\d{2}\d{4}\d{8}\.xml$/.test(nombre || '') && /^Dmuisca_\d{2}0112513/.test(nombre || ''), nombre || '');
    if (bad) { XC.slice(3).forEach(function (c) { put(c[0], false, 'No se puede leer: el XML est\u00e1 mal formado'); }); return res; }
    var tag = function (n) { var x = doc.getElementsByTagName(n)[0]; return x ? x.textContent.trim() : ''; };
    put('X04', tag('Formato') === '1125' && tag('Version') === '13' && !!tag('Ano') && !!tag('FecInicial') && !!tag('FecFinal'), 'Formato ' + (tag('Formato') || '?') + ', versi\u00f3n ' + (tag('Version') || '?'));
    var ops = [].slice.call(doc.getElementsByTagName('opvin')).map(function (o) { var a = {}; [].slice.call(o.attributes).forEach(function (t) { a[t.name] = t.value; }); return a; });
    function regla(k, aplica, falla, msg) { var ap = ops.filter(aplica); if (!ap.length) { put(k, null, 'Ning\u00fan registro'); return; } var f = ap.filter(falla); put(k, !f.length, f.length ? f.length + ' registro(s): ' + f.map(msg).join('; ') : ap.length + ' registro(s) revisados'); }
    var top = function (o) { return +o.top; };
    regla('R1125-01', function (o) { return top(o) >= 61 && top(o) <= 63; }, function (o) { return !o.natdeope; }, function (o) { return 'tipo ' + o.top + ' sin naturaleza'; });
    regla('R1125-02', function (o) { return !(top(o) >= 61 && top(o) <= 63); }, function (o) { return !!o.natdeope; }, function (o) { return 'tipo ' + o.top + ' con naturaleza'; });
    regla('R1125-03', function (o) { return top(o) >= 30 && top(o) <= 58; }, function (o) { return !(+o.cosdedren > 0); }, function (o) { return 'tipo ' + o.top + ' sin costo o deducci\u00f3n'; });
    regla('R1125-05', function (o) { return top(o) === 13 || top(o) === 42; }, function (o) { return !(+o.montoprin > 0) || !(+o.saldoprin > 0); }, function (o) { return 'tipo ' + o.top + ' sin principal o saldo'; });
    regla('R1125-06', function (o) { return o.met === 'PC'; }, function (o) { return !!o.indrent; }, function (o) { return esc(o.raz) + ' con indicador ' + esc(o.indrent); });
    regla('R1125-07', function (o) { return ['PR', 'CA', 'TU'].indexOf(o.met) >= 0; }, function (o) { return !o.indrent; }, function (o) { return esc(o.raz) + ' sin indicador'; });
    regla('R1125-10', function (o) { return o.liminp !== '' && o.limsup !== '' && o.paranlz !== '' && o.liminp != null && o.paranlz != null && (+o.paranlz < +o.liminp || +o.paranlz > +o.limsup); }, function (o) { return !(+o.ajuste); }, function (o) { return esc(o.raz) + ' fuera del rango sin ajuste'; });
    var serie = 444444001, ext = {};
    regla('R1125-11', function (o) { return o.tdoc === '43'; }, function (o) { var n = +o.nid; if (!(n >= serie && n < serie + 1000)) { return true; } if (ext[n] && ext[n] !== o.raz) { return true; } ext[n] = o.raz; return false; }, function (o) { return esc(o.raz) + ' con ' + esc(o.nid || 'sin NIT'); });
    regla('R1125-12', function (o) { return o.tipvinc === '6'; }, function (o) { return o.tdoc !== '31' || o.pais !== '170'; }, function (o) { return esc(o.raz) + ' con documento ' + esc(o.tdoc) + ' y pa\u00eds ' + esc(o.pais); });
    var suma = ops.reduce(function (a, o) { return a + (+o.monto || 0); }, 0), cant = +tag('CantReg'), vt = +tag('ValorTotal');
    put('R1125-14', cant === ops.length && vt === suma, 'CantReg ' + cant + ' frente a ' + ops.length + ' registros; ValorTotal ' + M.money(vt) + ' frente a ' + M.money(suma));
    if (e) {
      var mo = e.operaciones || [], ms = mo.reduce(function (a, o) { return a + (o.monto || 0); }, 0), dif = [];
      if (mo.length !== ops.length) { dif.push('la matriz tiene ' + mo.length + ' operaci\u00f3n(es) y el XML ' + ops.length); }
      if (ms !== suma) { dif.push('la matriz suma ' + M.money(ms) + ' y el XML ' + M.money(suma)); }
      if (String(tag('FecFinal')).slice(0, 4) !== String(e.ag)) { dif.push('el XML es del a\u00f1o ' + String(tag('FecFinal')).slice(0, 4) + ' y el encargo del ' + e.ag); }
      put('X15', !dif.length, dif.length ? dif.join('; ') + '. Regenere el XML desde la matriz.' : mo.length + ' operaci\u00f3n(es) y ' + M.money(ms));
    } else { put('X15', null, 'Sin encargo'); }
    return res;
  };
  function xcResumen(r) { var n = XC.filter(function (c) { return r[c[0]] && r[c[0]].estado === 'Incumple'; }).length; return n ? n + ' de 15 incumplen' : '15 de 15 sin errores'; }
  function xcTabla(r) {
    return '<table class="rg-tbl" id="xc-tbl"><thead><tr><th>Chequeo</th><th>Qu\u00e9 revisa</th><th>Estado</th><th>Detalle</th></tr></thead><tbody>' + XC.map(function (c) {
      var x = r[c[0]] || { estado: '-', det: '' }, cls = x.estado === 'Cumple' ? 't-green' : x.estado === 'Incumple' ? 't-rose' : 't-slate';
      return '<tr data-xc="' + c[0] + '"><td><b>' + c[0] + '</b></td><td>' + c[1] + '</td><td>' + pill(cls, x.estado) + '</td><td class="muted" style="font-size:12px">' + esc(x.det) + '</td></tr>';
    }).join('') + '</tbody></table>';
  }
  function xcSec(e) {
    var d = e.xmlDesc, c = e.xmlChk;
    var html = '<div class="sec full" id="xc" style="margin-top:12px"><div class="sec-h">' + I('checks') + '<h5>Chequeo del XML 1125 antes de presentarlo</h5><span class="sp"></span>' + (c ? pill(c.n ? 't-rose' : 't-green', c.res, 'xc-est') : pill('t-slate', 'Sin chequear', 'xc-est')) + '</div>';
    html += '<div class="muted" style="font-size:12px;margin-bottom:8px">Revisa el archivo, no la matriz: que est\u00e9 bien formado, las reglas R1125 que se ven en el XML y que corresponda a la matriz vigente. Sirve para el XML que descarg\u00f3 la firma y para uno armado en otro sistema.</div>';
    html += '<div class="obl-row" id="xc-desc-row"><span>' + I('file') + ' ' + (d ? '<b>' + esc(d.nombre) + '</b> <span class="src">descargado el ' + fdIso(d.f) + (d.h ? ' ' + d.h + ' hora Colombia' : '') + ' por ' + esc(M.user(d.por).nombre) + ' \u00b7 ' + d.n + ' registro(s)</span>' : '<span class="muted">A\u00fan no se ha descargado el XML de este encargo (Matriz &gt; Ver XML &gt; Descargar).</span>') + '</span><span class="sp"></span>' +
      (d ? '<button class="btn btn-sm" data-act="xcDesc" id="xc-desc">' + I('checks') + 'Chequear el XML descargado</button>' : '') +
      '<button class="btn btn-sm" data-act="xcCargar" id="xc-cargar">' + I('upload') + 'Cargar un XML para chequear</button></div>';
    if (c) { html += '<div class="muted" style="font-size:12px;margin:8px 0 6px" id="xc-de">Chequeado: <b>' + esc(c.nombre) + '</b> \u00b7 ' + (c.origen === 'cargado' ? 'cargado de otro sistema' : 'descargado de la maqueta') + ' \u00b7 ' + fdIso(c.f) + '</div>' + xcTabla(c.r);
      if (c.n && c.origen === 'descargado') { html += '<div style="margin-top:8px"><button class="btn btn-sm btn-primary" data-act="xcRegen" id="xc-regen">' + I('repeat') + 'Regenerar y descargar desde la matriz</button></div>'; } }
    return html + '</div>';
  }
  function xcGuardar(e, txt, nombre, origen) {
    var r = M.xmlCheck(txt, nombre, e), n = XC.filter(function (c) { return r[c[0]].estado === 'Incumple'; }).length;
    e.xmlChk = { nombre: nombre, origen: origen, f: hoy(), r: r, n: n, res: xcResumen(r) };
    M.log(e, 'Chequeo del XML ' + nombre + ' (' + (origen === 'cargado' ? 'cargado de otro sistema' : 'descargado') + ') por ' + M.ME.nombre + ': ' + e.xmlChk.res);
    M.persist(); M.renderFichaBody(); return n;
  }
  var dlOrig = ACT.xmlDl;
  ACT.xmlDl = function (el) {
    var e = F.e, r = dlOrig(el);
    if (e) { e.xmlDesc = { nombre: M.xmlNombre(), txt: M.xml1125(e), f: hoy(), h: e.bitacora && e.bitacora[0] ? e.bitacora[0].h : '', por: M.ME.id, n: (e.operaciones || []).length }; M.persist(); }
    var foot = el && el.closest && el.closest('.modal-bg'); foot = foot && foot.querySelector('.modal-foot');
    if (foot && !foot.querySelector('#xml-chk')) { foot.insertAdjacentHTML('afterbegin', '<button class="btn" data-act="xmlChk" id="xml-chk">' + I('checks') + 'Chequear este XML</button>'); }
    return r;
  };
  ACT.xmlChk = function () { var e = F.e; if (!e || !e.xmlDesc) { M.toast('Primero descargue el XML'); return false; } M.closeModal(); F.tab = 'matriz'; M.refreshFicha(); var n = xcGuardar(e, e.xmlDesc.txt, e.xmlDesc.nombre, 'descargado'); var x = M.$('#xc'); if (x) { x.scrollIntoView({ block: 'start' }); } M.toast(n ? 'El XML tiene ' + n + ' chequeo(s) que incumplen' : 'El XML pasa los 15 chequeos'); return true; };
  ACT.xcDesc = function () { var e = F.e; if (!e.xmlDesc) { return false; } var n = xcGuardar(e, e.xmlDesc.txt, e.xmlDesc.nombre, 'descargado'); M.toast(n ? 'El XML descargado tiene ' + n + ' chequeo(s) que incumplen' : 'El XML descargado pasa los 15 chequeos'); return true; };
  ACT.xcRegen = function () {
    var e = F.e, a = L.validarMatriz(e).filter(function (x) { return x.sev === 'A'; });
    if (a.length) { M.toast('No se regenera: ' + a.length + ' error(es) A en la matriz'); return false; }
    e.xmlDesc = { nombre: M.xmlNombre(), txt: M.xml1125(e), f: hoy(), h: hhmm(M.HORA), por: M.ME.id, n: (e.operaciones || []).length };
    M.log(e, 'XML 1125 regenerado desde la matriz y descargado por ' + M.ME.nombre + ': ' + e.xmlDesc.nombre + ' (simulado, no se presenta)');
    var n = xcGuardar(e, e.xmlDesc.txt, e.xmlDesc.nombre, 'descargado'); M.toast(n ? 'Regenerado, pero ' + n + ' chequeo(s) incumplen' : 'XML regenerado: pasa los 15 chequeos'); return true;
  };
  /* XML de ejemplo armado en otro sistema: errores tipicos */
  function xmlExterno(e) {
    var x = M.xml1125(e), k = 0;
    x = x.replace(/<CantReg>(\d+)<\/CantReg>/, function (a, n) { return '<CantReg>' + (+n + 1) + '</CantReg>'; });
    x = x.replace('encoding="ISO-8859-1"', 'encoding="UTF-8"');
    x = x.replace(/<opvin tdoc="43" nid="\d+" raz="([^"]*)"/g, function (a, raz) { k++; var v = (e.vinculados || []).filter(function (z) { return h(z.nombre) === raz || z.nombre === raz; })[0]; return k === 1 && v && v.taxId ? '<opvin tdoc="43" nid="' + v.taxId + '" raz="' + raz + '"' : a; });
    x = x.replace(/tdoc="31"/, 'tdoc="43"');
    return x;
  }
  ACT.xcCargar = function () {
    var e = F.e, nom = 'Dmuisca_0101125132026' + '00000007.xml';
    M.modal('<div class="modal-head"><div><h3>' + I('upload') + 'Cargar un XML para chequear</h3><p>Selector de archivos (simulado). El archivo no se presenta: solo se revisa.</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="obl-row"><span>' + I('file') + ' <b>' + nom + '</b> <span class="src">armado en el sistema anterior de la firma \u00b7 18 KB</span></span><span class="sp"></span><button class="btn btn-sm btn-primary" data-act="xcFile" id="xc-file-0">Elegir</button></div></div>', 'sm');
    F.xcNom = nom; return true;
  };
  ACT.xcFile = function () { var e = F.e; M.closeModal(); var n = xcGuardar(e, xmlExterno(e), F.xcNom, 'cargado'); M.toast(n ? 'El XML cargado tiene ' + n + ' chequeo(s) que incumplen: no se presenta as\u00ed' : 'El XML cargado pasa los 15 chequeos'); return true; };

  /* =================== Suplencias de la aprobacion C-EMI =================== */
  M.SUPL = M.load('supl', null) || [];
  M.suplVigente = function (de, a, dia) {
    var d = M.iso(dia || M.TODAY);
    return M.SUPL.filter(function (s) { return s.estado === 'Activa' && s.de === de && (!a || s.a === a) && s.desde <= d && d <= s.hasta; })[0] || null;
  };
  function suplEstado(s) { var d = hoy(); if (s.estado === 'Revocada') { return 'Revocada'; } if (d < s.desde) { return 'Programada'; } if (d > s.hasta) { return 'Vencida'; } return 'Vigente'; }
  /* Quien puede aprobar la emision de un encargo */
  M.aprobadorDe = function (e) {
    var soc = e.socioId || 'u-soc', s = M.suplVigente(soc);
    return { socio: soc, suplente: s ? s.a : null, supl: s };
  };
  function puedeAprobar(e, uid) { var a = M.aprobadorDe(e); return uid === a.socio || uid === a.suplente; }
  var apOrig = ACT.fAprobar;
  ACT.fAprobar = function (el) {
    var e = F.e;
    if (e && M.ME.rol === 'T-SOC' && !puedeAprobar(e, M.ME.id)) {
      var a = M.aprobadorDe(e), vencida = M.SUPL.filter(function (s) { return s.de === a.socio && s.a === M.ME.id && s.estado === 'Activa'; })[0];
      M.toast('Solo ' + M.user(a.socio).nombre + ' (socia del encargo)' + (a.suplente ? ' o su suplente vigente, ' + M.user(a.suplente).nombre + ',' : '') + ' aprueba esta emisi\u00f3n' + (vencida ? '. Su suplencia ' + (suplEstado(vencida) === 'Vencida' ? 'venci\u00f3 el ' + fdIso(vencida.hasta) : 'empieza el ' + fdIso(vencida.desde)) : ''));
      return false;
    }
    var r = apOrig(el);
    if (r && e) {
      var s = M.aprobadorDe(e); if (s.suplente === M.ME.id) {
        var b = e.bitacora[0]; if (b) { b.t = 'Emisi\u00f3n aprobada por ' + M.ME.nombre + ' en suplencia de ' + M.user(s.socio).nombre + ' (del ' + fdIso(s.supl.desde) + ' al ' + fdIso(s.supl.hasta) + ') (C-EMI)'; }
        e.aprobSupl = { de: s.socio, a: M.ME.id }; M.persist();
      }
    }
    return r;
  };
  M.renderEquipo = function () {
    var box = M.$('#tab-equipo'); if (!box) { return; }
    var fu = M.USERS.filter(function (u) { return u.cara === 'firma' && !u.extra; });
    var cuenta = function (u, k) { return M.ENCARGOS.filter(function (e) { return e[k] === u.id; }).length; };
    var html = '<div class="sec" id="eq-firma"><div class="sec-h">' + I('users') + '<h5>Equipo de la firma</h5></div><table class="rg-tbl" style="width:100%"><thead><tr><th>Persona</th><th>Rol</th><th>Socio de</th><th>Gerente de</th><th>Documenta</th><th>Suplente vigente</th></tr></thead><tbody>' +
      fu.map(function (u) { var s = M.suplVigente(u.id); return '<tr data-u="' + u.id + '"><td><b>' + esc(u.nombre) + '</b></td><td>' + esc(u.rolTxt) + '</td><td>' + cuenta(u, 'socioId') + '</td><td>' + cuenta(u, 'gerenteId') + '</td><td>' + cuenta(u, 'docId') + '</td><td>' + (s ? esc(M.user(s.a).nombre) + ' <span class="src">hasta ' + fdIso(s.hasta) + '</span>' : '<span class="muted">-</span>') + '</td></tr>'; }).join('') + '</tbody></table></div>';
    html += '<div class="sec" id="supl" style="margin-top:12px"><div class="sec-h">' + I('users') + '<h5>Suplencias de la aprobaci\u00f3n del socio (C-EMI)</h5><span class="sp"></span>' + (M.ME.rol === 'T-SOC' ? '<button class="btn btn-sm btn-primary" data-act="spAdd" id="sp-add">' + I('plus') + 'Nueva suplencia</button>' : '') + '</div>';
    html += '<div class="muted" style="font-size:12px;margin-bottom:8px">Un socio delega su firma de emisi\u00f3n en otro socio por fechas (vacaciones, incapacidad). La suplencia vence sola, se puede revocar y queda en la bit\u00e1cora de cada aprobaci\u00f3n. El suplente nunca aprueba un encargo que \u00e9l mismo document\u00f3.</div>';
    html += M.SUPL.length ? M.SUPL.map(function (s) { var st = suplEstado(s); return '<div class="obl-row" data-sp="' + s.id + '"><span><b>' + esc(M.user(s.de).nombre) + '</b> delega en <b>' + esc(M.user(s.a).nombre) + '</b> <span class="src">del ' + fdIso(s.desde) + ' al ' + fdIso(s.hasta) + ' \u00b7 ' + esc(s.motivo) + ' \u00b7 registrada el ' + fdIso(s.f) + '</span></span><span class="sp"></span>' + pill(st === 'Vigente' ? 't-green' : st === 'Programada' ? 't-blue' : 't-slate', st, 'sp-est-' + s.id) + (st !== 'Revocada' && st !== 'Vencida' && M.ME.id === s.de ? ' <button class="btn btn-sm" data-act="spRev" data-id="' + s.id + '" id="sp-rev-' + s.id + '">Revocar</button>' : '') + '</div>'; }).join('') : '<div class="muted" id="sp-vacio">No hay suplencias registradas.</div>';
    box.innerHTML = html + '</div>';
  };
  ACT.spAdd = function () {
    if (M.ME.rol !== 'T-SOC') { M.toast('Solo un socio delega su aprobaci\u00f3n'); return false; }
    var otros = M.USERS.filter(function (u) { return u.rol === 'T-SOC' && u.id !== M.ME.id && !u.extra; });
    var body = '<div class="fx"><div class="fld w3"><label>Delega</label><input class="in" value="' + esc(M.ME.nombre) + '" disabled></div><div class="fld w3"><label>Suplente <span class="req">*</span></label><select class="in" id="sp-a">' + otros.map(function (u) { return '<option value="' + u.id + '">' + esc(u.nombre) + '</option>'; }).join('') + '</select></div>' +
      '<div class="fld"><label>Desde</label><input class="in" type="date" id="sp-desde" value="' + hoy() + '"></div><div class="fld"><label>Hasta</label><input class="in" type="date" id="sp-hasta" value="' + M.iso(M.addDays(M.TODAY, 16)) + '"></div>' +
      '<div class="fld w3"><label>Motivo <span class="req">*</span></label><input class="in" id="sp-mot" value="Vacaciones"></div><div class="fld w3"><label>Permiso</label><input class="in" value="Aprobaci\u00f3n del socio (C-EMI)" disabled></div></div>';
    M.modal('<div class="modal-head"><h3>' + I('users') + 'Nueva suplencia</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="spSave" id="sp-save">Guardar suplencia</button></div>', 'md');
    return true;
  };
  ACT.spSave = function () {
    var a = M.$('#sp-a').value, d = M.$('#sp-desde').value, hh = M.$('#sp-hasta').value, mot = M.$('#sp-mot').value.trim();
    if (!a || !d || !hh || !mot) { M.toast('Complete suplente, fechas y motivo'); return false; }
    if (hh < d) { M.toast('La fecha final es anterior a la inicial'); return false; }
    if (M.diffDays(M.parseIso(hh), M.parseIso(d)) > 60) { M.toast('Una suplencia dura como m\u00e1ximo 60 d\u00edas; registre otra al vencer'); return false; }
    var cruce = M.SUPL.filter(function (s) { return s.de === M.ME.id && s.estado === 'Activa' && !(hh < s.desde || d > s.hasta); })[0];
    if (cruce) { M.toast('Ya hay una suplencia en esas fechas (con ' + M.user(cruce.a).nombre + '): rev\u00f3quela primero'); return false; }
    var s = { id: 'sp-' + (M.SUPL.length + 1), de: M.ME.id, a: a, desde: d, hasta: hh, motivo: mot, por: M.ME.id, f: hoy(), estado: 'Activa' };
    M.SUPL.push(s);
    M.ENCARGOS.filter(function (e) { return e.socioId === M.ME.id && !e.presentado; }).forEach(function (e) { M.log(e, 'Suplencia registrada por ' + M.ME.nombre + ': ' + M.user(a).nombre + ' aprueba la emisi\u00f3n del ' + fdIso(d) + ' al ' + fdIso(hh) + ' (' + mot + ')'); });
    M.closeModal(); M.persist(); M.renderEquipo(); M.toast('Suplencia registrada: ' + M.user(a).nombre + ' del ' + fdIso(d) + ' al ' + fdIso(hh)); return true;
  };
  ACT.spRev = function (el) {
    var s = M.SUPL.filter(function (x) { return x.id === el.getAttribute('data-id'); })[0];
    if (!s || s.de !== M.ME.id) { M.toast('Solo quien deleg\u00f3 revoca la suplencia'); return false; }
    s.estado = 'Revocada'; s.rev = hoy(); M.persist(); M.renderEquipo(); M.toast('Suplencia revocada: desde hoy aprueba solo ' + M.ME.nombre); return true;
  };

  /* =================== Aprobacion desde el celular =================== */
  function amUrl(e) { return '/pt/aprobar/' + e.codigo; }
  ACT.amPedir = function () {
    var e = F.e, a = M.aprobadorDe(e), para = a.suplente || a.socio;
    if (e.aprobadoPor) { M.toast('La emisi\u00f3n ya est\u00e1 aprobada'); return false; }
    e.emiDev = null;
    e.amLink = { para: para, f: hoy(), h: hhmm(M.HORA), por: M.ME.id, vence: M.iso(M.addDays(M.TODAY, 1)) };
    M.log(e, 'Enlace de aprobaci\u00f3n enviado al celular de ' + M.user(para).nombre + ' por ' + M.ME.nombre + ': ' + amUrl(e) + ' (simulado, personal, vence en 24 horas)');
    M.refreshFicha(); M.toast('Enlace enviado al celular de ' + M.user(para).nombre + ': ' + amUrl(e)); return true;
  };
  function amCerrar() { var x = M.$('#apr-m'); if (x) { x.parentNode.removeChild(x); } document.documentElement.classList.remove('en-movil'); if (M.vp) { M.vp(); } }
  function amPintar(e, inner) {
    amCerrar();
    document.body.insertAdjacentHTML('beforeend', '<div class="am-wrap" id="apr-m"><div class="am-phone"><div class="am-top"><b>ECOREX</b><span class="sp"></span><span class="muted">' + hhmm(M.HORA) + '</span><button class="btn btn-sm btn-ghost" data-act="amX" id="am-x">' + I('x') + '</button></div><div class="am-body" id="am-body">' + inner + '</div></div></div>');
    document.documentElement.classList.add('en-movil'); if (M.vp) { M.vp(); }
  }
  function amResumen(e) {
    var gates = M.gates(e), hallA = (e.hallazgos || []).filter(function (x) { return x.sev === 'A' && x.estado !== 'Cerrado'; }).length, de = M.docEstado ? M.docEstado(e) : '-';
    var html = '<div class="am-card" id="am-enc"><div class="muted" style="font-size:12px">' + esc(e.codigo) + ' \u00b7 AG ' + e.ag + '</div><h3 style="margin:2px 0 6px">' + esc(M.cliente(e.clienteId).nombre) + '</h3><div class="muted" style="font-size:12.5px">Vence el ' + M.fd(e.vence) + ' \u00b7 documento: <b>' + esc(de) + '</b></div></div>';
    html += '<div class="am-card" id="am-gates"><h5 style="margin:0 0 6px">Compuertas</h5>' + gates.map(function (g) { return '<div class="am-row"><span>' + (g.ok ? '\u2714' : '\u2716') + ' ' + esc(g.id) + '</span><span class="muted" style="font-size:12px">' + esc(g.ok ? g.n : g.motivo || g.n) + '</span></div>'; }).join('') + '</div>';
    html += '<div class="am-card"><div class="am-row"><span>Hallazgos A abiertos</span><b id="am-hall">' + hallA + '</b></div><div class="am-row"><span>Residuos en el texto</span><b>' + (M.docResiduos ? M.docResiduos(e).length : 0) + '</b></div></div>';
    return html;
  }
  M.amAbrir = function (e) {
    var a = M.aprobadorDe(e), lk = e.amLink;
    if (!lk) { amPintar(e, '<div class="note" id="am-deny" style="background:var(--t-rose-bg)">Este enlace no existe o ya se us\u00f3. Pida uno nuevo al gerente del encargo.</div>'); return false; }
    var ahora = M.iso(M.TODAY) + ' ' + hhmm(M.HORA);
    if (ahora > lk.vence + ' ' + lk.h) {
      M.log(e, 'Enlace de aprobaci\u00f3n vencido: ' + M.ME.nombre + ' lo abri\u00f3 despu\u00e9s de las 24 horas (se envi\u00f3 el ' + fdIso(lk.f) + ' a las ' + lk.h + ')'); e.amLink = null; M.persist();
      amPintar(e, '<div class="note" id="am-venc" style="background:var(--t-rose-bg)">Este enlace <b>venci\u00f3</b>: val\u00eda 24 horas desde el ' + fdIso(lk.f) + ' a las ' + lk.h + '. Pida uno nuevo al gerente del encargo.</div>'); return false;
    }
    if (M.ME.id !== lk.para || !puedeAprobar(e, M.ME.id)) {
      M.log(e, 'Acceso denegado al enlace de aprobaci\u00f3n del celular para ' + M.ME.nombre + ' (es personal de ' + M.user(lk.para).nombre + ')'); M.persist();
      amPintar(e, '<div class="note" id="am-deny" style="background:var(--t-rose-bg)">Este enlace de aprobaci\u00f3n es personal de <b>' + esc(M.user(lk.para).nombre) + '</b>. El intento qued\u00f3 en la bit\u00e1cora del encargo.</div>'); return false;
    }
    if (e.aprobadoPor) { amPintar(e, amResumen(e) + '<div class="note blue" id="am-done">La emisi\u00f3n ya est\u00e1 aprobada.</div>'); return true; }
    amPintar(e, amResumen(e) + '<div class="am-acts" id="am-acts"><button class="btn btn-primary am-big" data-act="amApr" id="am-apr">' + I('checkc') + 'Aprobar la emisi\u00f3n</button><button class="btn am-big" data-act="amDev" id="am-dev">Devolver con comentario</button></div>');
    F.am = e.id; return true;
  };
  ACT.amX = function () { amCerrar(); return true; };
  ACT.amApr = function () {
    var acts = M.$('#am-acts'); if (!acts) { return false; }
    acts.innerHTML = '<div class="am-card" id="am-conf"><b>Confirme que es usted</b><div class="muted" style="font-size:12.5px;margin:4px 0 10px">Huella o PIN del tel\u00e9fono (simulado). La aprobaci\u00f3n queda con fecha, hora y dispositivo.</div><button class="btn btn-primary am-big" data-act="amOk" id="am-ok">' + I('lock') + 'Confirmar con la huella</button></div>';
    return true;
  };
  ACT.amOk = function () {
    var e = M.enc(F.am); if (!e) { return false; }
    M.openEnc(e.id, 'resumen');
    var x = M.$('#apr-m'); if (x) { document.body.appendChild(x); }
    var r = ACT.fAprobar();
    if (!r) { M.$('#am-body').insertAdjacentHTML('beforeend', '<div class="note" id="am-no" style="background:var(--t-rose-bg)">No se pudo aprobar: revise el mensaje.</div>'); return false; }
    var b = e.bitacora[0]; if (b) { b.t = b.t.replace(' (C-EMI)', '') + ' desde el celular (C-EMI)'; }
    e.amLink = null; e.aprobCel = { f: hoy(), h: b ? b.h : '' }; M.persist(); M.refreshFicha();
    M.$('#am-acts').innerHTML = '<div class="note" id="am-done" style="background:var(--t-green-bg)">Emisi\u00f3n aprobada desde el celular el ' + M.fd(M.TODAY) + ' a las ' + (b ? b.h : '') + ' hora Colombia. El gerente ya puede publicar.</div>';
    return true;
  };
  ACT.amDev = function () {
    var acts = M.$('#am-acts'); if (!acts) { return false; }
    acts.innerHTML = '<div class="am-card"><label class="muted" style="font-size:12.5px">Comentario para el gerente</label><textarea class="in" id="am-dev-txt" rows="3">Revisar la conclusi\u00f3n del an\u00e1lisis antes de emitir.</textarea><button class="btn btn-primary am-big" style="margin-top:8px" data-act="amDevOk" id="am-dev-ok">Devolver</button></div>';
    return true;
  };
  ACT.amDevOk = function () {
    var e = M.enc(F.am), t = (M.$('#am-dev-txt') || {}).value || ''; if (!e || !t.trim()) { M.toast('Escriba el comentario'); return false; }
    e.emiDev = { por: M.ME.id, txt: t.trim(), f: hoy(), h: hhmm(M.HORA) };
    M.log(e, 'Emisi\u00f3n devuelta desde el celular por ' + M.ME.nombre + ': ' + t.trim() + '. Aviso a ' + M.user(e.gerenteId).nombre + ' (gerente)'); e.amLink = null; M.persist();
    M.$('#am-acts').innerHTML = '<div class="note" id="am-done-dev" style="background:var(--t-amber-bg)">Devuelta al gerente con su comentario. El enlace ya no sirve.</div>';
    return true;
  };
  var ugOrig = ACT.urlGo;
  ACT.urlGo = function (el) {
    var v = (M.$('#url-in') || {}).value || '', m = v.match(/\/pt\/aprobar\/(ENC-\d{2}-\d{3})/);
    if (!m) { return ugOrig(el); }
    var e = M.ENCARGOS.filter(function (x) { return x.codigo === m[1]; })[0];
    if (!e) { M.toast('Ruta no encontrada (404)'); return false; }
    M.closeModal(); return M.amAbrir(e);
  };
  /* M.vp y M.homeShow nacen en app.js, que carga despues: se envuelven al terminar de cargar los scripts */
  document.addEventListener('DOMContentLoaded', function () {
    var vpOrig = M.vp;
    M.vp = function () { if (vpOrig) { vpOrig(); } var m = document.getElementById('vp'); if (m && document.documentElement.classList.contains('en-movil')) { m.setAttribute('content', 'width=device-width, initial-scale=1'); } };
    var hsOrig = M.homeShow; M.homeShow = function () { amCerrar(); return hsOrig.apply(this, arguments); };
  });

  /* =================== Inyeccion en la ficha =================== */
  function inject() {
    var e = F.e; if (!e || !M.$('#f-body') || !firma()) { return; }
    try {
      if (F.tab === 'matriz' && !M.$('#xc')) { M.$('#f-body').insertAdjacentHTML('beforeend', xcSec(e)); }
      var fa = M.$('#f-head .f-actions');
      if (fa && !M.$('#f-cel') && !e.borrador && !e.aprobadoPor && !e.presentado && ['T-GER', 'T-SOC'].indexOf(M.ME.rol) >= 0) { fa.insertAdjacentHTML('beforeend', '<button class="btn btn-sm btn-ghost" data-act="amPedir" id="f-cel">' + I('phone') + 'Pedir aprobaci\u00f3n al celular</button>'); }
    } catch (x) { if (window.console) { console.warn('operacion.js', x); } }
  }
  var rfOrig = M.refreshFicha; M.refreshFicha = function () { rfOrig(); inject(); };
  var ftOrig = ACT.fTab; ACT.fTab = function (el) { var r = ftOrig(el); inject(); return r; };
  var rbOrig = M.renderFichaBody; M.renderFichaBody = function () { rbOrig(); inject(); };

  /* =================== Estado =================== */
  var pOrig = M.persist; M.persist = function () { pOrig(); M.save('hora', M.HORA); M.save('supl', M.SUPL); };
  var rmOrig = M.resetMem; M.resetMem = function () { rmOrig(); M.HORA = 8 * 60; M.ZONA = 'CO'; M.SUPL = []; amCerrar(); };
})();
