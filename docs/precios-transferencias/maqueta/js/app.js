/* =====================================================================
   MAQUETA Precios de Transferencia - arranque: shell, pestanas, modo
   (firma con varios clientes / empresa en autogestion), usuario y rol
   (cara firma / cara cliente), tema claro-oscuro.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, I = M.I, h = M.h, ACT = M.ACT;
  var TAB = 'encargos';
  var TITLES = {
    encargos: ['Encargos de precios de transferencia', 'Cada encargo es un cliente y un a\u00f1o gravable. El asistente calcula qu\u00e9 obligaciones tiene (DI, IL, IM, CbC), su vencimiento por NIT y deja programados los flujos que crean las tareas en el tablero.'],
    clientes: ['Clientes', 'Directorio de clientes de la firma con sus encargos por a\u00f1o gravable.'],
    prog: ['Programar actividad', 'Programaciones de todos los encargos: cada obligaci\u00f3n se dispara N d\u00edas antes de su vencimiento y el worker crea la tarea en el tablero. Cada encargo muestra las suyas en su pesta\u00f1a Programaci\u00f3n y tareas.'],
    tablero: ['Administrar actividades', 'El tablero del sistema: cada flujo disparado por un encargo es una tarea; las compuertas del flujo bloquean el avance si falta algo.'],
    flujos: ['Flujos del proceso', 'Los flujos de precios de transferencia en el dise\u00f1ador BPMN del sistema (m\u00f3dulo 000291): nodos, cargos, formularios y compuertas.'],
    formularios: ['Formularios', 'Los formularios F1 a F6, la matriz MAT y el F-C3 en el constructor del sistema (motor EAV, m\u00f3dulo 000131).'],
    plan: ['Calendario de vencimientos', 'Vencimientos por NIT, pa\u00eds por pa\u00eds y fechas de disparo de los flujos.'],
    params: ['Par\u00e1metros del a\u00f1o gravable', 'UVT, topes, plazos y versi\u00f3n del formato: todo con su fuente y aprobaci\u00f3n.'],
    sim: ['Simulador de casos de uso', 'Herramienta de la maqueta (no es parte del producto): casos paso a paso que mueven la interfaz real y verifican el resultado esperado.'],
    bib: ['Biblioteca metodol\u00f3gica', 'Plantilla versionada del documento: cada nodo con protocolo, insumos, plantilla y normas. Metodolog\u00eda la prepara, un socio aprueba cada versi\u00f3n y el cliente nunca la ve.'],
    equipo: ['Equipo y suplencias', 'Qui\u00e9n es socio, gerente y documentador de cada encargo, y qui\u00e9n aprueba la emisi\u00f3n cuando el socio no est\u00e1.'],
    cartera: ['Cartera de encargos', 'Encargos por etapa, sem\u00e1foros y vencimientos de las pr\u00f3ximas 6 semanas.'],
    portal: ['Mis encargos', 'Sus encargos de precios de transferencia: cada uno se cumple en 3 pasos.'],
    centreg: ['Entregables', 'Los archivos que la firma le publica en cada encargo. Se descargan desde el encargo con un enlace temporal.'],
    ccal: ['Calendario de vencimientos', 'Las fechas de cada obligaci\u00f3n de sus encargos, en mes, semana, d\u00eda o lista.'],
    admin: ['Usuarios y accesos', 'Administraci\u00f3n de la plataforma: qui\u00e9n entra, con qu\u00e9 rol y c\u00f3mo est\u00e1 su acceso. Este rol no lee el contenido de los encargos.']
  };
  /* Donde vive cada pantalla en el menu del sistema: [grupo, icono] */
  var GRUPO = { tablero: ['Mis Procesos', 'list', 'procesos'], prog: ['Mis Procesos', 'list', 'procesos'], flujos: ['Automatizaci\u00f3n', 'flow', 'auto'], formularios: ['Automatizaci\u00f3n', 'flow', 'auto'], sim: ['Maqueta', 'play', ''] };

  function shellIcons() { M.$$('[data-ico]').forEach(function (el) { if (!el.innerHTML.trim()) { el.innerHTML = I(el.getAttribute('data-ico')); } }); }
  var GRIDTAB = { encargos: 'enc', clientes: 'cli', prog: 'prg' };
  function showTab(t) {
    if (M.ME.cara === 'cliente' && t === 'plan') { t = 'ccal'; }
    if (M.ME.cara === 'cliente' && ['portal', 'sim', 'centreg', 'ccal'].indexOf(t) < 0) { t = 'portal'; }
    if (M.ME.cara !== 'cliente' && (t === 'centreg' || t === 'ccal')) { t = 'encargos'; }
    if (t === 'centreg' && M.sinEntregables()) { t = 'portal'; }
    /* Administrador de plataforma y soporte: solo usuarios y accesos (y el simulador de la maqueta) */
    var plat = M.esPlat && M.esPlat();
    if (plat && t !== 'sim') { t = 'admin'; }
    if (!plat && t === 'admin') { t = M.ME.cara === 'cliente' ? 'portal' : 'encargos'; }
    TAB = t;
    ['encargos', 'clientes', 'prog', 'tablero', 'flujos', 'formularios', 'plan', 'cartera', 'equipo', 'params', 'bib', 'sim', 'portal', 'centreg', 'ccal', 'admin'].forEach(function (k) { M.$('#tab-' + k).style.display = k === t ? '' : 'none'; });
    var gr = GRUPO[t] || ['Precios de Transferencia', 'globe', 'pt'];
    M.$$('.nav-sub .nav-link, #cli-mnav .cm-b').forEach(function (a) { a.classList.toggle('active', a.getAttribute('data-t') === t); });
    M.$$('.nav-grp').forEach(function (a) { a.classList.toggle('active', a.getAttribute('data-g') === gr[2]); });
    M.$('#mod-name').textContent = gr[0]; M.$('#mod-ico').innerHTML = I(gr[1]); M.$('#crumb-mod').textContent = gr[0];
    M.$('#ag-chip').style.display = t === 'sim' || plat || M.ME.cara === 'cliente' ? 'none' : '';
    document.documentElement.classList.toggle('vista-sim', t === 'sim');
    M.$('#head-actions').style.display = M.ME.cara === 'cliente' || plat || GRUPO[t] ? 'none' : '';
    var tt = TITLES[t]; if (t === 'clientes' && M.MODO === 'propia') { tt = ['Entidades del grupo', 'En autogesti\u00f3n la empresa administra sus propias entidades y sus encargos por a\u00f1o.']; }
    M.$('#page-title').textContent = tt[0]; M.$('#page-sub').textContent = tt[1];
    M.$('#crumb-cur').textContent = tt[0];
    renderTab();
  }
  M.showTab = showTab;
  M.curTab = function () { return TAB; };
  function renderTab() {
    if (GRIDTAB[TAB]) { M.GRIDS[GRIDTAB[TAB]].render(); }
    if (TAB === 'tablero') { M.renderTablero(); }
    if (TAB === 'flujos') { M.renderFlujos(); }
    if (TAB === 'formularios') { M.renderFormularios(); }
    if (TAB === 'plan') { M.renderPlan(); }
    if (TAB === 'params') { M.renderParams(); }
    if (TAB === 'sim') { M.renderSim(); }
    if (TAB === 'portal') { M.renderPortal(); }
    if (TAB === 'centreg') { M.renderCliEnt(); }
    if (TAB === 'ccal') { M.renderCliCal(); }
    if (TAB === 'bib') { M.renderBib(); }
    if (TAB === 'cartera') { M.renderCartera(); }
    if (TAB === 'equipo' && M.renderEquipo) { M.renderEquipo(); }
    if (TAB === 'admin') { M.renderAdmin(); }
    counts();
  }
  M.refreshAll = function () { M.ENCARGOS.forEach(function (e) { e.sem = M.L.semaforo(e); }); renderTab(); };
  function counts() {
    var encs = M.encVisibles(), ids = encs.map(function (e) { return e.id; });
    M.$('#nav-n-enc').textContent = encs.length; M.$('#nav-c-enc').textContent = encs.length;
    M.$('#nav-n-prog').textContent = M.PROGS.filter(function (p) { return ids.indexOf(p.encId) >= 0; }).length;
    M.$('#nav-n-tab').textContent = M.TAREAS.filter(function (t) { return ids.indexOf(t.encId) >= 0 && !t.hecho; }).length;
    M.$('#hoy').textContent = M.fd(M.TODAY);
  }
  function shell() {
    var ten = M.TENANTS[M.MODO], cli = M.ME.cara === 'cliente';
    if (cli) { ten = { nombre: M.cliente(M.ME.clienteId).nombre, sub: 'Portal del cliente', tile: M.cliente(M.ME.clienteId).nombre.charAt(0) }; }
    M.$('#ten-name').textContent = ten.nombre; M.$('#ten-sub').textContent = ten.sub; M.$('#ten-tile').textContent = ten.tile; M.$('#crumb-ten').textContent = ten.nombre;
    var ini = M.initials(M.ME.nombre);
    M.$('#u-av').textContent = ini; M.$('#u-av').style.background = M.ME.color; M.$('#rail-av').textContent = ini; M.$('#rail-av').style.background = M.ME.color; M.$('#rail-av').title = M.ME.nombre;
    M.$('#u-nm').textContent = M.ME.nombre; M.$('#u-rl').textContent = M.ME.rol + ' \u00b7 ' + M.ME.rolTxt; M.$('#top-user').textContent = M.ME.nombre + ' (' + (cli ? 'cliente' : M.ME.rol) + ')';
    M.$('#top-av').textContent = ini; M.$('#top-av').style.background = M.ME.color; M.$('#top-nm').textContent = M.ME.nombre;
    document.documentElement.classList.toggle('cara-cliente', cli);
    ['#nav-c-ent', '#cm-centreg'].forEach(function (s) { var el = M.$(s); if (el) { el.style.display = M.sinEntregables() ? 'none' : ''; } });
    document.documentElement.classList.toggle('cara-plat', !!(M.esPlat && M.esPlat()));
    if (cli) { M.$('#ptop-firma').textContent = M.TENANTS.firma.nombre; M.$('#ptop-logo').textContent = M.TENANTS.firma.tile; M.$('#ptop-emp').textContent = M.cliente(M.ME.clienteId).nombre; M.$('#ptop-av').textContent = ini; M.$('#ptop-av').style.background = M.ME.color; M.$('#ptop-nm').textContent = M.ME.nombre; }
    M.vp();
    var lbl = M.MODO === 'propia' ? 'Entidades del grupo' : 'Clientes';
    M.$('#nav-clientes').textContent = lbl;
    shellIcons();
  }
  M.setModo = function (m) { M.MODO = m; M.save('modo', m); M.formReset(); shell(); showTab(M.ME.cara === 'cliente' ? 'portal' : (TAB === 'portal' || TAB === 'sim' ? 'encargos' : TAB)); };
  M.setUser = function (id) { M.ME = M.user(id); M.save('me', id); M.formReset(); if (M.F.bg) { M.closeModal(M.F.bg); } shell(); showTab(M.ME.cara === 'cliente' ? 'portal' : (TAB === 'portal' || TAB === 'sim' ? 'encargos' : TAB)); };
  ACT.setModo = function (el) { M.setModo(el.getAttribute('data-m')); M.toast(M.MODO === 'firma' ? 'Modo firma: gestiona varios clientes' : 'Modo autogesti\u00f3n: EMPRESA DEMO S.A.S. gestiona sus propias entidades'); };
  ACT.pickMode = function () { M.setModo(M.MODO === 'firma' ? 'propia' : 'firma'); };
  /* El bloque de usuario del menu lleva al inicio de la simulacion (cambiar de vista) */
  ACT.pickUser = function (el, ev) {
    if (ev && ev.target.closest('[data-act="theme"]')) { return; }
    M.homeShow();
  };
  /* ---------------- Inicio de la simulacion (fuera de ECOREX) ----------------
     Pantalla propia de la maqueta: elegir como entrar (firma o cliente) y las
     herramientas que no son del producto. Cada vista muestra solo lo suyo. */
  function homeUser(u) {
    var sub = u.cara === 'cliente' ? M.cliente(u.clienteId).nombre : u.rol;
    return '<button class="sh-u' + (u.id === M.ME.id ? ' on' : '') + '" data-act="shUser" data-id="' + u.id + '"><span class="avatar" style="background:' + u.color + '">' + M.initials(u.nombre) + '</span><span class="sh-ut"><b>' + h(u.nombre) + '</b><span>' + h(u.rolTxt) + ' \u00b7 ' + h(sub) + '</span></span>' + (u.id === M.ME.id ? '<em>vista actual</em>' : '') + '</button>';
  }
  M.renderHome = function () {
    var cli = M.ME.cara === 'cliente', n = (M.CASOS || []).length;
    var firma = M.USERS.filter(function (u) { return u.cara === 'firma'; }), clientes = M.USERS.filter(function (u) { return u.cara === 'cliente'; });
    M.$('#sim-home').innerHTML = '<div class="sh-wrap">' +
      '<div class="sh-hero"><span class="sh-badge">' + I('alert') + 'Simulaci\u00f3n</span><h1>Precios de Transferencia</h1><p>Elija c\u00f3mo quiere ver la maqueta. Cada vista muestra solo lo que esa persona ve en ECOREX. Esta pantalla no es parte del producto: para cambiar de vista vuelva aqu\u00ed con <b>Inicio de la simulaci\u00f3n</b>, en la barra de arriba.</p></div>' +
      '<div class="sh-cols">' +
      '<section class="sh-card" id="sh-firma"><div class="sh-h">' + I('briefcase') + '<div><b>La firma</b><span>Dentro de ECOREX: men\u00fa del sistema y m\u00f3dulo Precios de Transferencia</span></div></div><div class="sh-list">' + firma.map(homeUser).join('') + '</div></section>' +
      '<section class="sh-card" id="sh-cliente"><div class="sh-h">' + I('user') + '<div><b>El cliente</b><span>Dentro de ECOREX con un men\u00fa reducido: sus encargos, entregables y vencimientos</span></div></div><div class="sh-list">' + clientes.map(homeUser).join('') + '</div></section>' +
      '</div>' +
      '<section class="sh-card sh-tools" id="sh-tools"><div class="sh-h">' + I('settings') + '<div><b>Herramientas de la maqueta</b><span>No son parte del producto</span></div></div><div class="sh-tgrid">' +
      '<div class="sh-t"><b>Tipo de empresa</b><span>En ECOREX cada empresa es de un tipo; aqu\u00ed se prueban los dos.</span><div class="sh-seg"><button class="' + (M.MODO === 'firma' ? 'on' : '') + '" data-act="shModo" data-m="firma" id="mode-firma">' + I('briefcase') + 'Firma \u00b7 varios clientes</button><button class="' + (M.MODO === 'propia' ? 'on' : '') + '" data-act="shModo" data-m="propia" id="mode-propia">' + I('building') + 'Mi empresa \u00b7 autogesti\u00f3n</button></div></div>' +
      '<div class="sh-t"><b>Reloj de la maqueta</b><span>Hoy es ' + M.fd(M.TODAY) + '. Adelantarlo corre el worker diario.</span><button class="btn btn-sm" data-act="shReloj" id="sh-reloj">' + I('clock') + 'Adelantar el reloj</button></div>' +
      '<div class="sh-t"><b>Abrir un enlace recibido</b><span>' + (cli ? 'Simula pegar en el navegador la direcci\u00f3n de un archivo: el servidor revisa que sea de su empresa.' : 'Simula abrir en el celular un enlace recibido, como el de aprobaci\u00f3n de la emisi\u00f3n.') + '</span><button class="btn btn-sm" data-act="shUrl" id="sh-url">' + I('link') + 'Pegar un enlace</button></div>' +
      '<div class="sh-t"><b>Simulador de casos</b><span>' + n + ' casos paso a paso que mueven la interfaz y verifican el resultado.</span><button class="btn btn-sm" data-act="shSim" id="sh-sim">' + I('play') + 'Abrir el simulador</button></div>' +
      '</div></section>' +
      '<div class="sh-foot"><button class="btn" data-act="shBack" id="sh-back">' + I('chevl') + 'Seguir como ' + h(M.ME.nombre) + '</button></div>' +
      '</div>';
  };
  /* Celular: el inicio y el cliente usan el ancho real; la firma (grillas) se ve como en computador */
  M.vp = function () { var m = document.getElementById('vp'); if (!m) { return; } var movil = document.documentElement.classList.contains('en-home') || M.ME.cara === 'cliente'; var c = movil ? 'width=device-width, initial-scale=1' : 'width=1280'; if (m.getAttribute('content') !== c) { m.setAttribute('content', c); } };
  M.homeShow = function () { M.$$('.modal-bg').forEach(function (b) { if (b.id !== 'simdock') { b._onClose = null; b.parentNode.removeChild(b); } }); M.F.bg = null; M.renderHome(); M.$('#sim-home').style.display = ''; M.$('#sim-home').scrollTop = 0; document.documentElement.classList.add('en-home'); M.vp(); };
  M.homeHide = function () { M.$('#sim-home').style.display = 'none'; document.documentElement.classList.remove('en-home'); M.vp(); };
  ACT.simHome = function () { M.homeShow(); };
  ACT.shBack = function () { M.homeHide(); };
  ACT.shUser = function (el) { M.homeHide(); M.setUser(el.getAttribute('data-id')); M.toast('Ahora es ' + M.ME.nombre + ' (' + M.ME.rolTxt + ')'); };
  ACT.shModo = function (el) { M.homeHide(); M.setModo(el.getAttribute('data-m')); M.toast(M.MODO === 'firma' ? 'Tipo de empresa: firma que gestiona varios clientes' : 'Tipo de empresa: EMPRESA DEMO S.A.S. gestiona sus propias entidades'); };
  ACT.shReloj = function () { M.homeHide(); ACT.reloj(); };
  ACT.shUrl = function () { M.homeHide(); ACT.urlPrueba(); };
  ACT.shSim = function () { M.homeHide(); showTab('sim'); };
  ACT.setUser = function (el) { M.closeModal(el.closest('.modal-bg')); M.setUser(el.getAttribute('data-id')); M.toast('Ahora es ' + M.ME.nombre + ' (' + M.ME.rolTxt + ')'); };
  ACT.tab = function (el) { showTab(el.getAttribute('data-t')); };
  ACT.theme = function () { var d = document.documentElement.classList.toggle('dark'); M.save('dark', d); };
  ACT.sidebar = function () { document.documentElement.classList.toggle('sb-collapsed'); };
  ACT.navGroup = function (el) { var n = el.nextElementSibling; if (n) { n.style.display = n.style.display === 'none' ? '' : 'none'; } };
  ACT.pSalir = function () { M.toast('Cerrar sesi\u00f3n (simulado). Para ver otra vista use "Inicio de la simulaci\u00f3n" en la barra de la maqueta'); };
  ACT.fake = function () { M.toast('Navegaci\u00f3n del shell: en la maqueta solo vive el m\u00f3dulo de Precios de Transferencia'); };
  ACT.noop = function () {};

  /* Entrada directa desde la portada de escenarios (../index.html):
     ?as=usuario &modo=firma|propia &t=pestana-del-modulo &enc=id&tab=pestana-de-la-ficha &sim=1
     Sin "as" se muestra el inicio de la simulacion, como siempre. */
  function entradaDirecta() {
    var q = {}; location.search.replace(/[?&]([^=&]+)=([^&]*)/g, function (s, k, v) { q[k] = decodeURIComponent(v); return s; });
    if (!q.as || !M.user(q.as)) { return null; }
    M.ME = M.user(q.as); M.save('me', q.as);
    if (q.modo === 'firma' || q.modo === 'propia') { M.MODO = q.modo; M.save('modo', q.modo); }
    return q;
  }
  document.addEventListener('DOMContentLoaded', function () {
    if (M.load('dark', false)) { document.documentElement.classList.add('dark'); }
    var td = M.load('today', null); if (td) { M.TODAY = M.parseIso(td); M.ENCARGOS.forEach(function (e) { e.sem = M.L.semaforo(e); }); }
    var q = entradaDirecta();
    shell();
    var m = location.hash.match(/caso=([A-Z]+-?[A-Z]?\d+)/);
    showTab(M.ME.cara === 'cliente' ? 'portal' : (q && q.t && TITLES[q.t] && q.t !== 'portal' ? q.t : 'encargos'));
    if (m && M.runCaso) { showTab('sim'); M.runCaso(m[1]); }
    else if (q) {
      if (q.sim) { showTab('sim'); } else if (q.enc && M.enc(q.enc)) { M.openEnc(q.enc, q.tab || 'resumen'); }
      M.toast('Ahora es ' + M.ME.nombre + ' (' + M.ME.rolTxt + ')');
    } else { M.homeShow(); }
    try { sessionStorage.removeItem('pt.sanado'); sessionStorage.removeItem('pt.recarga'); } catch (x) { /* sin storage */ }
  });
})();
