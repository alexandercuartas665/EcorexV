/* =====================================================================
   MAQUETA Pronosticos - OLAS 1 y 2: Contenedor de tipo Historico, carga por
   partes con tope a la vista, carga diaria, correccion de un periodo,
   resumenes y existencias con la fecha del dato. Todo inventado.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON, S = M.S;
  var TOPE = 12000000;
  M.EJ = '<span class="pill t-slate" title="El n\u00famero definitivo lo decide el usuario">Regla de ejemplo</span>';
  M.PROP = '<span class="pill t-violet" title="Idea sugerida, falta aprobarla">[PROPUESTA]</span>';
  function cab(t, p) { return '<div class="modal-head"><div><h3>' + t + '</h3>' + (p ? '<p>' + p + '</p>' : '') + '</div><button class="modal-x" data-act="closeModal">\u00d7</button></div>'; }
  M.cabModal = cab;

  var CARG = [['10 dic 2026, 3:20 a. m.', 1.02], ['9 dic 2026, 3:20 a. m.', 0.97], ['8 dic 2026, 3:20 a. m.', 1.1], ['7 dic 2026, 3:20 a. m.', 0.4], ['6 dic 2026, 3:20 a. m.', 0.9]];
  M.HIST.forEach(function (x) {
    x.prog = x.m === 'inv' ? null : 'Cada d\u00eda, 3:20 a. m.';
    x.cargas = x.m === 'inv' ? [['4 dic 2026, 9:12 a. m.', 18640, 18640, 0]] : CARG.map(function (c) { var n = Math.round(x.hoy * c[1]); return [c[0], Math.round(n * 1.12), n, Math.round(n * 1.12) - n]; });
  });
  M.EXIST = [{ n: 'Existencias y compras en camino', m: 'inv', dias: 3 }];
  M.BOD_F = { 'Bodega Norte': 0, 'Bodega Centro': 0, 'Bodega Sur': 9 };
  M.viejos = function () { return M.NUEVA || !M.EXIST.length ? [] : M.modelo('inv').items.filter(function (x) { return M.BOD_F[x.bod] > M.EXIST[0].dias; }); };
  function fDato(b) { return M.fds(M.addDays(M.TODAY, -M.BOD_F[b])); }

  /* ---------------- Lista de Contenedores ---------------- */
  function barra(x) { var p = x.r / TOPE * 100; return '<div class="tope" title="Cu\u00e1nto cabe en este Contenedor"><span class="bar"><i style="width:' + Math.max(0.5, p) + '%"></i></span><span>' + M.num(x.r / 1e6, 1) + ' de 12 millones</span></div>'; }
  M.vHist = function (cabeza) {
    if (!M.HIST.length && !M.EXIST.length) { return cabeza + '<div class="vacio-g">' + M.art('nuevo', 'slate') + '<h3>Todav\u00eda no hay Contenedores</h3><p>Crea uno de tipo Hist\u00f3rico para guardar las ventas, y otro para las existencias.</p><button class="btn btn-primary" data-act="contNuevo">' + I('plus') + 'Nuevo Contenedor</button></div>'; }
    return cabeza + '<div class="hist-g">' + M.HIST.map(function (x, i) {
      var m = x.m && M.modelo(x.m);
      return '<div class="hist-c"><div class="hist-h"><div class="module-icon">' + I('db') + '</div><div><h3>' + h(x.n) + '</h3><span class="muted">' + (x.r ? 'Desde ' + x.desde + ', ocupa ' + x.peso : 'Sin datos todav\u00eda') + '</span></div><span class="cd-spacer"></span><span class="pill t-blue">Hist\u00f3rico</span></div><div class="hist-v"><b>' + M.num(x.r) + '</b> registros</div>' + barra(x) +
        '<div class="hist-r">' + (x.r ? ['Por d\u00eda', 'Por semana', 'Por mes'].map(function (t) { return '<span class="pill t-green">' + I('check', 12) + t + '</span>'; }).join('') + '<span class="muted">res\u00famenes listos</span>' : '<span class="muted">Los res\u00famenes aparecen al cargar</span>') + '</div>' +
        '<div class="hist-f"><span>' + (x.prog ? I('repeat', 13) + ' ' + x.prog : 'Carga diaria sin programar') + '</span><span class="cd-spacer"></span>' + (m && !M.NUEVA ? '<span>Lo usa <button class="cd-link" data-act="abrir" data-id="' + x.m + '">' + m.tipo + '</button></span>' : '') + '</div><div class="hist-b"><button class="btn btn-sm' + (x.r ? '' : ' btn-primary') + '" data-act="cargar" data-k="' + i + '">' + I('download') + 'Cargar datos</button>' + (x.r ? '<button class="btn btn-sm" data-act="histVer" data-k="' + i + '">' + I('chart') + 'Ver res\u00famenes</button>' : '') + '</div></div>';
    }).join('') + M.EXIST.map(function (x) {
      var v = M.viejos().length;
      return '<div class="hist-c"><div class="hist-h"><div class="module-icon">' + I('box') + '</div><div><h3>' + h(x.n) + '</h3><span class="muted">Lo que hay hoy y lo que viene</span></div><span class="cd-spacer"></span><span class="pill t-slate">Normal</span></div><div class="hist-v"><b>' + (x.vacio ? 0 : M.modelo('inv').items.length) + '</b> art\u00edculos</div><div class="hist-r">' + (x.vacio ? '<span class="muted">Sin datos todav\u00eda</span>' : v ? '<span class="pill t-amber">' + I('alert', 12) + 'Bodega Sur, sin actualizar hace 9 d\u00edas</span>' : '<span class="pill t-green">' + I('check', 12) + 'Al d\u00eda</span>') + '</div><div class="hist-f"><span>Avisa si el dato pasa de ' + x.dias + ' d\u00edas</span></div><div class="hist-b">' + (x.vacio ? '<button class="btn btn-sm btn-primary" data-act="exLlena">' + I('download') + 'Cargar datos</button>' : '<button class="btn btn-sm" data-act="exVer">' + I('table') + 'Ver existencias</button>') + '</div></div>';
    }).join('') + '</div>';
  };

  /* ---------------- Nuevo Contenedor ---------------- */
  var COLS = {
    ventas: [['Fecha de la venta', 'Fecha', 'Ordena la historia'], ['Factura y l\u00ednea', 'Texto', 'Evita duplicados'], ['Art\u00edculo', 'Texto', ''], ['Cantidad', 'N\u00famero', ''], ['Qui\u00e9n compr\u00f3', 'Texto', ''], ['Bodega', 'Texto', ''], ['Precio', 'N\u00famero', ''], ['Costo', 'N\u00famero', ''], ['Proveedor', 'Texto', ''], ['D\u00edas de entrega', 'N\u00famero', '']],
    exist: [['Art\u00edculo', 'Texto', 'Evita duplicados'], ['Bodega', 'Texto', 'Evita duplicados'], ['Existencias', 'N\u00famero', ''], ['En camino', 'N\u00famero', ''], ['Llega el', 'Fecha', ''], ['Fecha del dato', 'Fecha', 'Avisa si est\u00e1 viejo']]
  };
  var N = null;
  function nuevoHtml() {
    return '<div class="fgrid"><div class="fld w3"><label>Nombre</label><input class="in" id="cn-nom" data-on="input:cnNom" placeholder="Por ejemplo: Ventas de repuestos" value="' + h(N.n) + '"></div><div class="fld w3"><label>Empezar con las columnas de</label><select class="in" id="cn-pla" data-on="change:cnPla"><option value="ventas"' + (N.p === 'ventas' ? ' selected' : '') + '>Ventas</option><option value="exist"' + (N.p === 'exist' ? ' selected' : '') + '>Existencias y compras en camino</option></select></div></div>' +
      '<div class="tipos">' + [['norm', 'Normal', 'Listas y datos que cambian. Es el Contenedor de siempre.'], ['hist', 'Hist\u00f3rico', 'Millones de registros con fecha. Trae res\u00famenes por d\u00eda, semana y mes.']].map(function (t) { return '<label class="tipo ' + (N.t === t[0] ? 'on' : '') + '"><input type="radio" name="cn-t" value="' + t[0] + '" data-on="change:cnTipo"' + (N.t === t[0] ? ' checked' : '') + '><span><b>' + t[1] + '</b><small>' + t[2] + '</small></span></label>'; }).join('') + '</div>' +
      '<div class="grid-wrap" style="min-height:0;max-height:none"><table class="cd-grid"><thead><tr><th>Columna</th><th>Guarda</th><th>Para qu\u00e9 sirve</th></tr></thead><tbody>' + COLS[N.p].map(function (c) { return '<tr><td><b>' + c[0] + '</b></td><td>' + c[1] + '</td><td>' + (c[2] ? '<span class="pill t-blue">' + c[2] + '</span>' : '') + '</td></tr>'; }).join('') + '</tbody></table></div>';
  }
  function pintaN() { M.$('.modal-body', N.bg).innerHTML = nuevoHtml(); }
  ACT.contNuevo = function () {
    N = { n: '', t: 'hist', p: 'ventas' };
    N.bg = M.modal(cab('Nuevo Contenedor de datos', 'Es el mismo Contenedor de ECOREX, con un tipo m\u00e1s: Hist\u00f3rico.') + '<div class="modal-body">' + nuevoHtml() + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="cnCrea">' + I('check') + 'Crear Contenedor</button></div>', 'md');
  };
  ON.cnNom = function (el) { N.n = el.value; };
  ON.cnPla = function (el) { N.p = el.value; N.t = N.p === 'exist' ? 'norm' : 'hist'; pintaN(); };
  ON.cnTipo = function (el) { N.t = el.value; pintaN(); };
  ACT.cnCrea = function () {
    if (!N.n.trim()) { M.toast('Escribe un nombre para el Contenedor'); M.$('#cn-nom').focus(); return; }
    if (N.p === 'exist') { M.EXIST.push({ n: N.n, m: 'inv', dias: 3, vacio: 1 }); } else { M.HIST.unshift({ n: N.n, m: M.NUEVA ? 'inv' : null, r: 0, peso: '0 MB', hoy: 0, desde: 'ene 2021', cargas: [] }); }
    M.closeModal(N.bg); S.v = 'historicos'; M.render(); M.toast('Se cre\u00f3 el Contenedor ' + h(N.n));
  };
  ACT.exLlena = function () { M.EXIST.forEach(function (x) { x.vacio = 0; }); M.render(); M.toast('Entraron 48 art\u00edculos con su fecha'); };

  /* ---------------- Cargar por partes, con el tope a la vista ---------------- */
  var C = null;
  function archivos(x) { return x.r ? [['ventas_2019_2020.csv', 600000], ['ventas_2010_2019.csv', 9400000]] : [['ventas_2021_2025.csv', 4812340], ['ventas_2005_2025.csv', 13640000]]; }
  function cargaHtml() {
    var x = C.x, f = archivos(x)[C.f], reg = C.parte ? C.parte : f[1], queda = x.r + reg, sobra = queda - TOPE;
    return '<div class="fld"><label>Archivo</label><select class="in" id="cg-f" data-on="change:cgArch">' + archivos(x).map(function (a, i) { return '<option value="' + i + '"' + (i === C.f ? ' selected' : '') + '>' + a[0] + ', ' + M.num(a[1]) + ' registros</option>'; }).join('') + '</select></div>' +
      '<div class="cg-t"><div><span>Ya hay</span><b>' + M.num(x.r) + '</b></div><div><span>Entran</span><b>' + M.num(reg) + '</b></div><div class="' + (sobra > 0 ? 'al' : '') + '"><span>Quedar\u00edan</span><b>' + M.num(queda) + '</b></div><div><span>Caben</span><b>' + M.num(TOPE) + '</b></div></div>' +
      '<div class="tope gr ' + (sobra > 0 ? 'lleno' : '') + '"><span class="bar"><i style="width:' + Math.min(100, queda / TOPE * 100) + '%"></i></span></div>' +
      (sobra > 0 ? '<div class="note avis cg-no">' + I('alert') + '<span><b>No caben ' + M.num(sobra) + ' registros.</b> No se carga nada hasta que elijas qu\u00e9 hacer.</span></div><div class="cg-op"><button class="btn btn-sm" data-act="cgRecorta">Cargar solo los a\u00f1os m\u00e1s recientes</button><button class="btn btn-sm" data-act="cgPide">Pedir m\u00e1s espacio</button></div>' : C.parte ? '<div class="note blue">' + I('check') + '<span>Entran los a\u00f1os m\u00e1s recientes. Los que quedan fuera se anotan en la bit\u00e1cora.</span></div>' : '');
  }
  function pintaC() { M.$('.modal-body', C.bg).innerHTML = cargaHtml(); var f = archivos(C.x)[C.f], s = C.x.r + (C.parte || f[1]) > TOPE, b = M.$('[data-act=cgVa]', C.bg); b.disabled = s; }
  ACT.cargar = function (el) {
    var x = M.HIST[+el.getAttribute('data-k') || 0]; C = { x: x, f: 0, parte: 0 };
    C.bg = M.modal(cab('Cargar datos en ' + h(x.n), 'Se carga por partes. Si una falla, se repite solo esa.') + '<div class="modal-body"></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="cgVa">' + I('download') + 'Empezar la carga</button></div>', 'sm', function () { clearInterval(C.t); });
    pintaC();
  };
  ON.cgArch = function (el) { C.f = +el.value; C.parte = 0; pintaC(); };
  ACT.cgRecorta = function () { C.parte = Math.floor((TOPE - C.x.r) * 0.9 / 100000) * 100000; pintaC(); };
  ACT.cgPide = function () { M.toast('Se avis\u00f3 al administrador de la plataforma. No se carg\u00f3 nada.'); };
  ACT.cgVa = function () {
    var x = C.x, f = archivos(x)[C.f], tot = C.parte || f[1], partes = 24, hecho = 0, malo = 13, bg = C.bg;
    M.$('.modal-foot', bg).innerHTML = '<span class="sp"></span><button class="btn" data-act="closeModal">Seguir en segundo plano</button>';
    M.$('.modal-body', bg).innerHTML = '<div class="partes">' + new Array(partes).fill('<i></i>').join('') + '</div><div class="carga-n"><b id="cg-n">0</b> de ' + M.num(tot) + ' registros<span class="cd-spacer"></span><span id="cg-e">Leyendo el archivo</span></div><div id="cg-r"></div>';
    var ps = M.$$('.partes i', bg);
    function fin() {
      x.r += tot; x.peso = M.num(x.r / 4300000, 1) + ' GB'; x.cargas.unshift(['Hace un momento', tot, tot, 0]);
      M.$('#cg-e', bg).innerHTML = '<span class="pill t-green">' + I('check', 12) + 'Listo</span>';
      M.$('#cg-r', bg).innerHTML = '<div class="cuadre">' + I('checkc', 20) + '<div><b>El total coincide</b><span>En el archivo: ' + M.num(tot) + '. Cargados: ' + M.num(tot) + '. Repetidos: 0.</span></div></div>';
      M.$('.modal-foot', bg).innerHTML = '<span class="sp"></span><button class="btn btn-primary" data-act="closeModal">Cerrar</button>';
      if (S.v === 'historicos' || S.v === 'hist') { M.render(); }
    }
    C.t = setInterval(function () {
      if (hecho === malo && !ps[malo].classList.contains('mal')) { ps[malo].className = 'mal'; M.$('#cg-e', bg).textContent = 'La parte 14 fall\u00f3, se repite sola'; return; }
      if (hecho < partes) { ps[hecho].className = 'ok'; hecho++; M.$('#cg-n', bg).textContent = M.num(Math.round(tot / partes * hecho)); M.$('#cg-e', bg).textContent = hecho < partes ? 'Cargando la parte ' + (hecho + 1) + ' de ' + partes : 'Armando los res\u00famenes'; return; }
      clearInterval(C.t); fin();
    }, 190);
  };

  /* ---------------- Detalle del Historico: resumenes y cargas ---------------- */
  var H = { k: 0, por: 'mes', art: '' };
  ACT.histVer = function (el) { H.k = +el.getAttribute('data-k'); H.por = 'mes'; H.art = ''; S.v = 'hist'; M.render(); window.scrollTo(0, 0); };
  function modeloDe(x) { return M.modelo(x.m || 'inv'); }
  // reparte el ultimo mes en dias, sin perder ni una unidad
  function porDia(v) { var w = [], i, s = 0, o = []; for (i = 0; i < 30; i++) { var d = new Date(2026, 10, i + 1).getDay(), q = d === 0 ? 0 : (d === 6 ? 0.6 : 1) * (0.8 + ((i * 7) % 5) * 0.1); w.push(q); s += q; } var ac = 0; for (i = 0; i < 30; i++) { var r = i === 29 ? v - ac : Math.round(v * w[i] / s); ac += r; o.push(r); } return o; }
  function datosRes(x) {
    var m = modeloDe(x), it = H.art ? m.items.filter(function (q) { return q.id === H.art; })[0] : null, y = it ? it.y : (m.tot || m.items[0]).y, n = M.N, o = [], i;
    if (H.por === 'mes') { var d = y.slice(-24); d.forEach(function (v, k) { o.push([M.mes(n - d.length + k), v, M.mes(n - d.length + k, true)]); }); }
    else if (H.por === 'dia') { porDia(Math.round(y[y.length - 1])).forEach(function (v, k) { o.push([(k + 1) % 5 === 0 || k === 0 ? (k + 1) + ' nov' : '', v, (k + 1) + ' de noviembre de 2026']); }); }
    else { var tres = y.slice(-3), q = []; tres.forEach(function (v) { q = q.concat([0.22, 0.24, 0.26, 0.28].map(function (f) { return Math.round(v * f); })); }); for (i = 0; i < 12; i++) { var f0 = M.addDays(new Date(2026, 8, 7), i * 7); o.push([M.fdShort(f0), q[i], 'Semana del ' + M.fds(f0)]); } }
    return { o: o, m: m, it: it };
  }
  function grafRes(o, fmt) {
    var W = 720, Hh = 250, L = 10, B = 28, T = 22, mx = Math.max.apply(null, o.map(function (q) { return q[1]; }).concat([1])), bw = (W - L * 2) / o.length, s = '', im = 0;
    o.forEach(function (q, i) { if (q[1] > o[im][1]) { im = i; } });
    o.forEach(function (q, i) { var hh = q[1] / mx * (Hh - B - T); s += '<g class="rb"><title>' + q[2] + ': ' + fmt(q[1]) + '</title><rect x="' + (L + i * bw) + '" y="' + T + '" width="' + bw + '" height="' + (Hh - B - T) + '" fill="transparent"/><rect class="rbv" x="' + (L + i * bw + 2) + '" y="' + (Hh - B - Math.max(q[1] ? 1.5 : 0, hh)) + '" width="' + Math.max(2, bw - 4) + '" height="' + Math.max(q[1] ? 1.5 : 0, hh) + '" rx="3"/></g>' + (i === im ? '<text class="ax fuerte" x="' + (L + i * bw + bw / 2) + '" y="' + (Hh - B - hh - 6) + '" text-anchor="' + (i < 2 ? 'start' : i > o.length - 3 ? 'end' : 'middle') + '">' + fmt(q[1]) + '</text>' : ''); if (q[0] && (o.length < 14 || o.length === 30 || i % 3 === 0)) { s += '<text class="ax" x="' + (L + i * bw + bw / 2) + '" y="' + (Hh - 8) + '" text-anchor="middle">' + q[0] + '</text>'; } });
    return '<svg class="gr res" viewBox="0 0 ' + W + ' ' + Hh + '" width="100%"><line class="gl base" x1="' + L + '" x2="' + (W - L) + '" y1="' + (Hh - B) + '" y2="' + (Hh - B) + '"/>' + s + '</svg>';
  }
  function resumen() {
    var x = M.HIST[H.k], D = datosRes(x), t = D.o.reduce(function (s, q) { return s + q[1]; }, 0), qp = { dia: 'noviembre de 2026', semana: 'las \u00faltimas 12 semanas', mes: 'los \u00faltimos 24 meses' }[H.por];
    return '<div class="cs-h"><h4>Resumen</h4><span class="cd-spacer"></span><select class="in" id="hi-art" data-on="change:hiArt"><option value="">Todos los ' + D.m.varios + '</option>' + D.m.items.slice(0, 30).map(function (q) { return '<option value="' + q.id + '"' + (H.art === q.id ? ' selected' : '') + '>' + h(q.name) + '</option>'; }).join('') + '</select><span class="seg" id="hi-por">' + [['dia', 'Por d\u00eda'], ['semana', 'Por semana'], ['mes', 'Por mes']].map(function (p) { return '<button class="' + (H.por === p[0] ? 'on' : '') + '" data-act="hiPor" data-x="' + p[0] + '">' + p[1] + '</button>'; }).join('') + '</span></div>' + grafRes(D.o, D.m.fmt) +
      '<div class="cuadre">' + I('checkc', 20) + '<div><b>' + D.m.mide + ' en ' + qp + ': ' + D.m.fmt(t) + '</b><span>Suma igual que los registros. Sale del resumen, sin volver a leer los ' + M.num(x.r) + '.</span></div></div>';
  }
  function vHistorico() {
    var x = M.HIST[H.k];
    return '<div class="module-head"><div class="mh"><div class="module-icon gd">' + I('db', 26) + '</div><div><div class="module-eyebrow"><span>Contenedor de tipo Hist\u00f3rico</span></div><h1 class="page-title">' + h(x.n) + '</h1><div class="f-meta"><span class="chip">' + I('db') + M.num(x.r) + ' registros</span><span class="chip">' + I('calendar') + 'Desde ' + x.desde + '</span><span class="chip">' + I('repeat') + (x.prog || 'Carga diaria sin programar') + '</span></div></div></div><div class="head-actions"><button class="btn" data-act="hiCorr">' + I('edit') + 'Corregir un periodo</button><button class="btn" data-act="hiProg">' + I('calendar') + 'Programar la carga</button><button class="btn btn-primary" data-act="cargar" data-k="' + H.k + '">' + I('download') + 'Cargar datos</button></div></div>' +
      '<div class="sala-g hi-g"><section class="caja-s" id="hi-res">' + resumen() + '</section><section class="caja-s"><div class="cs-h"><h4>\u00daltimas cargas</h4></div>' + barra(x) + '<table class="cd-grid hi-c"><thead><tr><th>Cu\u00e1ndo</th><th class="num">Le\u00eddos</th><th class="num">Nuevos</th><th class="num">Repetidos</th></tr></thead><tbody>' + x.cargas.slice(0, 6).map(function (c) { return '<tr><td>' + c[0] + '</td><td class="num">' + M.num(c[1]) + '</td><td class="num"><b>' + M.num(c[2]) + '</b></td><td class="num">' + M.num(c[3]) + '</td></tr>'; }).join('') + '</tbody></table><div class="pie-g">Los repetidos se reconocen por factura y l\u00ednea: no se guardan dos veces.</div></section></div>';
  }
  ACT.hiPor = function (el) { H.por = el.getAttribute('data-x'); M.$('#hi-res').innerHTML = resumen(); };
  ON.hiArt = function (el) { H.art = el.value; M.$('#hi-res').innerHTML = resumen(); };

  /* ---------------- Programar la carga diaria ---------------- */
  ACT.hiProg = function () {
    M.modal(cab('Programar la carga', 'Trae solo lo nuevo. Lo que ya est\u00e1 no se duplica.') + '<div class="modal-body"><div class="fgrid"><div class="fld w3"><label>Traer de</label><select class="in"><option>Conexi\u00f3n de datos: sistema contable</option><option>Archivo en una carpeta</option></select></div><div class="fld w3"><label>Cada</label><select class="in" id="hp-c"><option>D\u00eda</option><option>Lunes</option><option>Hora</option></select></div><div class="fld w3"><label>A las</label><input class="in" type="time" id="hp-h" value="03:20"></div><div class="fld w3"><label>Si un registro ya est\u00e1</label><select class="in"><option>Actualizarlo</option><option>Dejarlo como est\u00e1</option></select></div></div><label class="hp-av"><input type="checkbox" checked> Avisarme si la carga falla o algo no cabe</label></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="hpGuarda">' + I('check') + 'Guardar</button></div>', 'sm');
  };
  function hora(v) { var a = v.split(':'), n = +a[0]; return (n % 12 || 12) + ':' + a[1] + (n < 12 ? ' a. m.' : ' p. m.'); }
  M.hora = hora;
  ACT.hpGuarda = function (el) { var x = M.HIST[H.k], c = M.$('#hp-c').value; x.prog = 'Cada ' + c.toLowerCase() + (c === 'Hora' ? '' : ', ' + hora(M.$('#hp-h').value || '03:20')); M.closeModal(el.closest('.modal-bg')); M.render(); M.toast('La carga qued\u00f3 programada: ' + x.prog.toLowerCase()); };

  /* ---------------- Corregir un periodo ---------------- */
  ACT.hiCorr = function () {
    var op = function (s) { var o = ''; for (var i = M.N - 1; i >= M.N - 12; i--) { o += '<option value="' + i + '"' + (i === s ? ' selected' : '') + '>' + M.mes(i, true) + '</option>'; } return o; };
    M.modal(cab('Corregir un periodo', 'Se vuelven a traer solo los meses que elijas. El resto no se toca.') + '<div class="modal-body"><div class="fgrid"><div class="fld w3"><label>Desde</label><select class="in" id="hc-a">' + op(M.N - 2) + '</select></div><div class="fld w3"><label>Hasta</label><select class="in" id="hc-b">' + op(M.N - 1) + '</select></div></div><div id="hc-r"></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="hcVa">' + I('repeat') + 'Traer de nuevo</button></div>', 'sm');
  };
  ACT.hcVa = function (el) {
    var a = +M.$('#hc-a').value, b = +M.$('#hc-b').value, x = M.HIST[H.k], bg = el.closest('.modal-bg'), f = [], i; if (b < a) { i = a; a = b; b = i; }
    for (i = a; i <= b; i++) { var n = 61204 + (i * 977) % 8000; f.push([M.mes(i, true), n, i === b ? 38 : 0, 0]); }
    M.$('#hc-r').innerHTML = '<table class="cd-grid hi-c" style="margin-top:16px"><thead><tr><th>Mes</th><th class="num">Registros</th><th class="num">Corregidos</th><th class="num">Duplicados</th></tr></thead><tbody>' + f.map(function (q) { return '<tr><td>' + q[0] + '</td><td class="num">' + M.num(q[1]) + '</td><td class="num"><b>' + q[2] + '</b></td><td class="num">' + q[3] + '</td></tr>'; }).join('') + '</tbody></table><div class="cuadre">' + I('checkc', 20) + '<div><b>Se corrigieron 38 registros</b><span>Los res\u00famenes ya est\u00e1n rehechos. ' + (x.m ? 'Conviene volver a calcular ' + M.modelo(x.m).tipo.toLowerCase() + '.' : '') + '</span></div></div>';
    x.cargas.unshift(['Hace un momento', f.reduce(function (s, q) { return s + q[1]; }, 0), 0, f.reduce(function (s, q) { return s + q[1]; }, 0) - 38]);
    M.$('.modal-foot', bg).innerHTML = '<span class="sp"></span><button class="btn btn-primary" data-act="hcFin">Cerrar</button>';
  };
  ACT.hcFin = function (el) { M.closeModal(el.closest('.modal-bg')); M.render(); };

  /* ---------------- Existencias y compras en camino ---------------- */
  ACT.exVer = function () { S.v = 'exist'; M.render(); window.scrollTo(0, 0); };
  function vExist() {
    var E = M.EXIST[0], v = M.viejos(), its = M.modelo('inv').items.slice().sort(function (a, b) { return M.BOD_F[b.bod] - M.BOD_F[a.bod] || (a.code < b.code ? -1 : 1); });
    return '<div class="module-head"><div class="mh"><div class="module-icon gd">' + I('box', 26) + '</div><div><div class="module-eyebrow"><span>Contenedor de datos</span></div><h1 class="page-title">' + h(E.n) + '</h1><div class="f-meta">' + Object.keys(M.BOD_F).map(function (b) { var d = M.BOD_F[b]; return '<span class="chip' + (d > E.dias ? ' al' : '') + '">' + I(d > E.dias ? 'alert' : 'check') + b + ', ' + (d ? 'hace ' + d + ' d\u00edas' : 'de hoy') + '</span>'; }).join('') + '</div></div></div><div class="head-actions"><button class="btn btn-primary" data-act="exHoy">' + I('repeat') + 'Actualizar ahora</button></div></div>' +
      (v.length ? '<div class="note avis">' + I('alert') + '<span>Las existencias de Bodega Sur son del ' + fDato('Bodega Sur') + '. La compra sugerida de ' + v.length + ' art\u00edculos puede estar equivocada.</span></div>' : '') +
      '<div class="ex-r"><label>Avisar si un dato tiene m\u00e1s de <select class="in" id="ex-d" data-on="change:exDias">' + [1, 2, 3, 5, 7, 10].map(function (n) { return '<option' + (n === E.dias ? ' selected' : '') + '>' + n + '</option>'; }).join('') + '</select> d\u00edas</label>' + M.EJ + '</div>' +
      '<div class="grid-wrap" style="max-height:470px"><table class="cd-grid"><thead><tr><th>Art\u00edculo</th><th>Bodega</th><th class="num">Existencias</th><th class="num">En camino</th><th>Llega el</th><th>Fecha del dato</th></tr></thead><tbody>' + its.map(function (x, i) { var d = M.BOD_F[x.bod]; return '<tr><td><span class="code">' + x.code + '</span> <b>' + h(x.name) + '</b></td><td>' + x.bod + '</td><td class="num">' + M.num(x.stock) + '</td><td class="num">' + (x.lleg ? M.num(x.lleg) : '<span class="muted">0</span>') + '</td><td>' + (x.lleg ? M.fds(M.addDays(M.TODAY, 3 + i % 9)) : '<span class="muted">Nada pedido</span>') + '</td><td>' + (d > E.dias ? '<span class="pill t-amber">' + I('alert', 11) + fDato(x.bod) + '</span>' : fDato(x.bod)) + '</td></tr>'; }).join('') + '</tbody></table></div>';
  }
  ACT.exHoy = function () { M.BOD_F['Bodega Sur'] = 0; M.render(); M.toast('Las existencias quedaron al d\u00eda'); };
  ON.exDias = function (el) { M.EXIST[0].dias = +el.value; M.render(); };
  M.notaViejo = function (m) { var v = m.id === 'inv' ? M.viejos() : []; return v.length ? '<div class="note avis" id="n-viejo">' + I('clock') + '<span>Las existencias de Bodega Sur son de hace 9 d\u00edas. La compra sugerida de ' + v.length + ' art\u00edculos puede estar equivocada.</span><span class="cd-spacer"></span><button class="btn btn-sm" data-act="exVer">Ver las existencias</button></div>' : ''; };

  M.VISTAS = { hist: [vHistorico, function () { return h(M.HIST[H.k].n); }, 'historicos'], exist: [vExist, function () { return 'Existencias'; }, 'historicos'] };
})();
