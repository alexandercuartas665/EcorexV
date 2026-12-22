/* =====================================================================
   MAQUETA Precios de Transferencia - MENU DEL CLIENTE
   El cliente entra al entorno de ECOREX con un menu reducido:
   Mis encargos (inicio, en forms.js), Entregables y Calendario de
   vencimientos. Solo ve lo de su empresa, sin codigos internos.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I;

  function estadoPill(est) {
    var c = est === 'Presentada' || est === 'Notificada' ? 't-green' : 't-amber';
    return '<span class="pill ' + c + '">' + h(est) + '</span>';
  }

  /* Entregables: lo que la firma publico en cada encargo; se descarga desde el encargo */
  M.renderCliEnt = function () {
    var todos = M.encVisibles(), html = '';
    /* mismo orden que el inicio: en curso por fecha y luego los anos presentados */
    var encs = todos.filter(function (e) { return e.etapa !== 'Presentado'; }).sort(function (x, y) { return x.vence - y.vence; })
      .concat(todos.filter(function (e) { return e.etapa === 'Presentado'; }).sort(function (x, y) { return y.ag - x.ag; }));
    var pubs = encs.filter(function (e) { return e.doc && e.doc.pub; }).length;
    html += '<div class="note blue" style="margin-bottom:14px">' + I('download') + '<div>' + (pubs === 1 ? '1 encargo con entregables publicados.' : pubs ? pubs + ' encargos con entregables publicados.' : 'La firma todav\u00eda no ha publicado entregables.') + ' Cada descarga usa un enlace temporal de 15 minutos y queda registrada.</div></div>';
    encs.forEach(function (e) {
      var p = e.doc && e.doc.pub;
      html += '<div class="pcard" data-cent="' + e.id + '"><div class="pcard-h"><h3>' + h(M.encTitulo(e)) + '</h3>' + (M.misEmpresas().length > 1 ? '<span class="chip">' + I('building') + h(M.encEmpresa(e)) + '</span>' : '') + '<span class="sp"></span>' +
        (p ? '<span class="pill t-green">Versi\u00f3n ' + p.v + ' del ' + M.fd(M.parseIso(p.f)) + '</span>' : '<span class="pill t-slate">A\u00fan no publicado</span>') + '</div>';
      if (p) {
        html += '<div class="ce-arch">' + p.archivos.map(function (a) { return '<div class="ce-a">' + I('file') + '<span>' + h(a.n.replace(/ ENC-\d{2}-\d{3}/, '')) + '</span></div>'; }).join('') + '</div>';
      } else {
        html += '<div class="muted" style="font-size:12.5px">Aparecen aqu\u00ed cuando la firma termine el an\u00e1lisis y publique el informe y los archivos para presentar.</div>';
      }
      html += '<div style="margin-top:10px"><button class="btn btn-sm' + (p ? ' btn-primary' : '') + '" data-act="openEnc" data-id="' + e.id + '" data-tab="entregables" id="ce-' + e.id + '">' + I(p ? 'download' : 'eye') + (p ? 'Ver y descargar' : 'Abrir el encargo') + '</button></div></div>';
    });
    M.$('#tab-centreg').innerHTML = html;
  };

  /* Calendario de vencimientos: vistas Mes, Semana, Dia y Lista con las fechas de su empresa */
  var C = { v: 'mes', d: null };
  var r0 = M.resetMem; M.resetMem = function () { r0(); C.v = 'mes'; C.d = null; };
  var DSEM = ['Lun', 'Mar', 'Mi\u00e9', 'Jue', 'Vie', 'S\u00e1b', 'Dom'];
  var DSEM_L = ['Domingo', 'Lunes', 'Martes', 'Mi\u00e9rcoles', 'Jueves', 'Viernes', 'S\u00e1bado'];

  function lunes(d) { return M.addDays(d, -((d.getDay() + 6) % 7)); }
  function ref() { return C.d || M.TODAY; }

  /* Etiqueta corta del encargo: ano, correccion y empresa del grupo */
  function etiqueta(e) {
    var t = (e.correccion ? 'correcci\u00f3n ' : 'AG ') + e.ag;
    if (e.clienteId !== M.ME.clienteId) { t += ' \u00b7 ' + M.encEmpresa(e); }
    return t;
  }
  M.cliEtiqueta = etiqueta;
  function eventos() {
    var encs = M.encVisibles(), ev = [];
    encs.forEach(function (e) {
      ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
        if (!e.alcance[k]) { return; }
        var f = M.venceObl(e, k), o = (e.oblEstado || {})[k] || { estado: 'Pendiente' }, notif = k === 'CBC' && M.cbcModo(e) === 'Notifica';
        if (!f) { return; }
        var pend = o.estado === 'Pendiente', dh = pend && f >= M.TODAY ? L.habilesEntre(M.TODAY, f) : null;
        ev.push({ tipo: 'venc', e: e, k: k, f: f, est: o.estado, dh: dh, t: (e.correccion ? 'Correcci\u00f3n: ' : notif ? 'Notificaci\u00f3n del pa\u00eds por pa\u00eds, ' + (e.alcance.DI ? 'dentro del Formulario 120' : 'por correo a la DIAN') : 'Vence: ' + M.OBL_TXT[k]) + (e.correccion ? M.OBL_TXT[k] : '') + ' (' + etiqueta(e) + ')',
          c: !pend ? 't-green' : (dh !== null && dh <= 10 ? 't-rose' : 't-blue') });
      });
      var ini = (M.PROGS || []).filter(function (p) { return p.encId === e.id && p.activa; }).map(M.disparoDe).sort(function (a, b) { return a - b; })[0];
      if (ini) { ev.push({ tipo: 'sol', e: e, f: ini, t: 'La firma le pide su informaci\u00f3n (' + etiqueta(e) + ')', c: 't-amber' }); }
    });
    return ev.sort(function (a, b) { return a.f - b.f; });
  }
  M.cliEventos = eventos;
  /* Franja del inicio: proximos vencimientos agrupados por encargo y fecha; cada uno abre su encargo */
  M.cliFranja = function () {
    var g = [], idx = {};
    eventos().filter(function (x) { return x.tipo === 'venc' && x.est === 'Pendiente' && x.f >= M.TODAY; }).forEach(function (x) {
      var k = x.e.id + '|' + M.iso(x.f);
      if (!idx[k]) { idx[k] = { e: x.e, f: x.f, dh: x.dh, c: x.c, ks: [] }; g.push(idx[k]); }
      idx[k].ks.push(x.k);
    });
    g = g.slice(0, 4);
    var html = '<div class="sec" id="pv-strip"><div class="sec-h">' + I('calendar') + '<h5>Pr\u00f3ximos vencimientos</h5><span class="sp"></span><button class="btn btn-sm" data-act="tab" data-t="ccal" id="pv-cal">' + I('calendar') + 'Ver el calendario</button></div>';
    if (!g.length) { return html + '<div class="muted" style="font-size:12.5px">No tiene vencimientos pendientes.</div></div>'; }
    html += '<div class="pv-row">' + g.map(function (x) {
      var nom = x.ks.map(function (k) { return M.OBL_TXT[k]; }), txt = nom.length > 1 ? nom.map(function (n, i) { return i ? n.toLowerCase() : n; }).slice(0, -1).join(', ') + (/^h?i/i.test(nom[nom.length - 1]) ? ' e ' : ' y ') + nom[nom.length - 1].toLowerCase() : nom[0];
      return '<div class="pv-item ' + x.c + '" data-act="openEnc" data-id="' + x.e.id + '" data-pv="' + x.e.id + '" title="Abrir el encargo"><div class="pv-f"><b>' + x.f.getDate() + '</b><span>' + M.fdShort(x.f).split(' ')[1] + '</span></div><div><div class="pv-t">' + h(x.e.correccion ? 'Correcci\u00f3n: fecha acordada' : txt) + '</div><div class="pv-s">' + h(M.encTitulo(x.e)) + (x.e.clienteId !== M.ME.clienteId ? ' \u00b7 ' + h(M.encEmpresa(x.e)) : '') + '</div><div class="pv-s"><b>' + x.dh + ' d\u00edas h\u00e1biles</b></div></div></div>';
    }).join('') + '</div></div>';
    return html;
  };
  function delDia(ev, d) { var k = M.iso(d); return ev.filter(function (x) { return M.iso(x.f) === k; }); }
  function evHtml(x) { return '<span class="cal-ev ' + x.c + '" data-act="ccDia" data-f="' + M.iso(x.f) + '" data-k="' + x.tipo + '" data-cc="' + x.e.id + '-' + (x.k || 'ini') + '" title="' + h(x.t) + '">' + h(x.t) + '</span>'; }
  function dn(d, txt) { return '<span class="dn cc-dn" data-act="ccDia" data-f="' + M.iso(d) + '">' + txt + '</span>'; }

  function vistaMes(ev) {
    var r = ref(), first = new Date(r.getFullYear(), r.getMonth(), 1), start = lunes(first), html = '<div class="cal-g">';
    DSEM.forEach(function (d) { html += '<div class="cal-dw">' + d + '</div>'; });
    for (var i = 0; i < 42; i++) {
      var d = M.addDays(start, i), es = delDia(ev, d), fest = L.esFestivo(d);
      html += '<div class="cal-d ' + (d.getMonth() !== first.getMonth() ? 'out ' : '') + (M.iso(d) === M.iso(M.TODAY) ? 'today' : '') + '"' + (fest ? ' style="background:var(--t-rose-bg)" title="Festivo"' : '') + '>' + dn(d, d.getDate()) + es.slice(0, 3).map(evHtml).join('') + (es.length > 3 ? '<span class="cal-more">+' + (es.length - 3) + ' m\u00e1s</span>' : '') + '</div>';
    }
    return html + '</div>';
  }
  function vistaSemana(ev) {
    var start = lunes(ref()), html = '<div class="cal-g cc-sem">';
    for (var i = 0; i < 7; i++) { var d = M.addDays(start, i); html += '<div class="cal-dw">' + DSEM[i] + '</div>'; }
    for (i = 0; i < 7; i++) {
      var d2 = M.addDays(start, i), es = delDia(ev, d2), fest = L.esFestivo(d2);
      html += '<div class="cal-d ' + (M.iso(d2) === M.iso(M.TODAY) ? 'today' : '') + '"' + (fest ? ' style="background:var(--t-rose-bg)" title="Festivo"' : '') + '>' + dn(d2, M.fdShort(d2)) + (fest ? '<span class="muted" style="font-size:10.5px">Festivo</span>' : '') + es.map(evHtml).join('') + '</div>';
    }
    return html + '</div>';
  }
  function vistaDia(ev) {
    var d = ref(), es = delDia(ev, d), html = '<div class="cc-dia" id="cc-dia">';
    if (L.esFestivo(d)) { html += '<div class="note" style="margin-bottom:10px;background:var(--t-rose-bg);color:var(--t-rose);border-color:transparent">' + I('calendar') + '<div>D\u00eda festivo: no cuenta como d\u00eda h\u00e1bil.</div></div>'; }
    if (!es.length) {
      var sig = ev.filter(function (x) { return x.f > d; })[0];
      html += '<div class="muted" style="font-size:12.5px;padding:18px 4px">Nada para este d\u00eda.' + (sig ? ' Lo siguiente: <b>' + h(sig.t) + '</b> el ' + M.fd(sig.f) + '.' : '') + '</div>';
    }
    es.forEach(function (x) {
      html += '<div class="cc-ev ' + x.c + '" data-cc="' + x.e.id + '-' + (x.k || 'ini') + '"><div class="cc-ev-h"><b>' + h(x.t) + '</b><span class="sp"></span>' + (x.tipo === 'venc' ? estadoPill(x.est) : '<span class="pill t-amber">Inicio del proceso</span>') + '</div>' +
        '<div class="cc-ev-b">' + h(M.encTitulo(x.e)) + (x.e.clienteId !== M.ME.clienteId ? ' \u00b7 ' + h(M.encEmpresa(x.e)) : '') + ' \u00b7 ' +
        (x.tipo === 'venc' ? (x.dh !== null ? 'faltan <b>' + x.dh + ' d\u00edas h\u00e1biles</b>' : x.e.correccion ? 'fecha acordada con la firma' : 'fecha ante la DIAN') : 'ese d\u00eda la firma le solicita diligenciar sus formularios del paso 1') + '</div>' +
        '<button class="btn btn-sm" data-act="openEnc" data-id="' + x.e.id + '">' + I('folder') + 'Abrir el encargo</button></div>';
    });
    return html + '</div>';
  }
  function vistaLista(ev) {
    var filas = ev.filter(function (x) { return x.tipo === 'venc'; });
    var html = '<table class="dt" id="cc-tabla"><thead><tr><th>Fecha l\u00edmite</th><th>Obligaci\u00f3n</th><th>Encargo</th><th>Faltan</th><th>Estado</th></tr></thead><tbody>';
    html += filas.map(function (x) {
      return '<tr data-cc="' + x.e.id + '-' + x.k + '"><td class="ro"><b>' + M.fd(x.f) + '</b></td><td class="ro">' + h(M.OBL_TXT[x.k]) + '</td><td class="ro">' + h(M.encTitulo(x.e)) + (x.e.clienteId !== M.ME.clienteId ? '<div class="muted" style="font-size:11px">' + h(M.encEmpresa(x.e)) + '</div>' : '') + '</td><td class="ro">' + (x.dh !== null ? x.dh + ' d\u00edas h\u00e1biles' : '\u2014') + '</td><td class="ro">' + estadoPill(x.est) + '</td></tr>';
    }).join('');
    return html + '</tbody></table>';
  }

  M.renderCliCal = function () {
    var ev = eventos(), r = ref();
    var prox = ev.filter(function (x) { return x.tipo === 'venc' && x.est === 'Pendiente' && x.f >= M.TODAY; })[0];
    var html = '<div class="note blue" style="margin-bottom:14px">' + I('calendar') + '<div>' + (prox ? 'Pr\u00f3xima fecha: <b>' + (prox.e.correccion ? 'correcci\u00f3n ' + prox.e.ag + ' de la ' + h(M.OBL_TXT[prox.k].toLowerCase()) : h(M.OBL_TXT[prox.k]) + ' del a\u00f1o gravable ' + prox.e.ag) + (prox.e.clienteId !== M.ME.clienteId ? ' de ' + h(M.encEmpresa(prox.e)) : '') + '</b> el <b>' + M.fd(prox.f) + '</b> (' + prox.dh + ' d\u00edas h\u00e1biles' + (prox.e.correccion ? ', fecha acordada con la firma' : '') + '). <a href="#" class="cc-lnk" data-act="ccIr" data-f="' + M.iso(prox.f) + '" id="cc-prox">Ir a esa fecha</a>' : 'No tiene vencimientos pendientes.') + '</div></div>';
    var tit = C.v === 'mes' ? M.MESES_L[r.getMonth()] + ' ' + r.getFullYear()
      : C.v === 'semana' ? 'Semana del ' + M.fdShort(lunes(r)) + ' al ' + M.fds(M.addDays(lunes(r), 6))
      : C.v === 'dia' ? DSEM_L[r.getDay()] + ' ' + M.fds(r) : 'Todas las fechas ante la DIAN';
    html += '<div class="cal" id="cc-cal" data-v="' + C.v + '"><div class="cal-h">' +
      (C.v !== 'lista' ? '<button class="mini-btn" data-act="ccNav" data-d="-1" id="cc-prev" title="Anterior">' + I('chevl') + '</button><button class="mini-btn" data-act="ccNav" data-d="1" id="cc-next" title="Siguiente">' + I('chevr') + '</button><button class="btn btn-sm" data-act="ccHoy" id="cc-hoy">Hoy</button>' : '') +
      '<b id="cc-tit">' + tit + '</b><span style="flex:1"></span><div class="seg">' +
      [['mes', 'Mes'], ['semana', 'Semana'], ['dia', 'D\u00eda'], ['lista', 'Lista']].map(function (v) { return '<button class="' + (C.v === v[0] ? 'on' : '') + '" data-act="ccVista" data-v="' + v[0] + '" id="cc-v-' + v[0] + '">' + v[1] + '</button>'; }).join('') + '</div></div>';
    html += C.v === 'mes' ? vistaMes(ev) : C.v === 'semana' ? vistaSemana(ev) : C.v === 'dia' ? vistaDia(ev) : vistaLista(ev);
    html += '</div><div class="cc-ley"><span class="pill t-blue">Vencimiento</span><span class="pill t-rose">Vence en 10 d\u00edas h\u00e1biles o menos</span><span class="pill t-green">Presentada</span><span class="pill t-amber">La firma le pide su informaci\u00f3n</span><span class="pill" style="background:var(--t-rose-bg)">Festivo</span></div>';
    M.$('#tab-ccal').innerHTML = html;
  };
  M.ACT.ccVista = function (el) { C.v = el.getAttribute('data-v'); M.renderCliCal(); };
  M.ACT.ccNav = function (el) {
    var n = +el.getAttribute('data-d'), r = ref();
    C.d = C.v === 'mes' ? new Date(r.getFullYear(), r.getMonth() + n, 1) : M.addDays(r, C.v === 'semana' ? 7 * n : n);
    M.renderCliCal();
  };
  M.ACT.ccHoy = function () { C.d = null; M.renderCliCal(); };
  M.ACT.ccDia = function (el) { C.d = M.parseIso(el.getAttribute('data-f')); C.v = 'dia'; M.renderCliCal(); };
  M.ACT.ccIr = function (el, ev) { if (ev && ev.preventDefault) { ev.preventDefault(); } C.d = M.parseIso(el.getAttribute('data-f')); if (C.v === 'lista') { C.v = 'mes'; } M.renderCliCal(); };
})();
