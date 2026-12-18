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
    formularios: ['Formularios', 'Los formularios F1 a F4 y F-C3 en el constructor del sistema (motor EAV, m\u00f3dulo 000131).'],
    plan: ['Calendario de vencimientos', 'Vencimientos por NIT, pa\u00eds por pa\u00eds y fechas de disparo de los flujos.'],
    params: ['Par\u00e1metros del a\u00f1o gravable', 'UVT, topes, plazos y versi\u00f3n del formato: todo con su fuente y aprobaci\u00f3n.'],
    sim: ['Simulador de casos de uso', 'Herramienta de la maqueta (no es parte del producto): casos paso a paso que mueven la interfaz real y verifican el resultado esperado.'],
    bib: ['Biblioteca metodol\u00f3gica', 'Plantilla versionada del documento: cada nodo con protocolo, insumos, plantilla y normas. Solo Metodolog\u00eda la edita y el cliente nunca la ve.'],
    cartera: ['Cartera de encargos', 'Encargos por etapa, sem\u00e1foros y vencimientos de las pr\u00f3ximas 6 semanas.'],
    portal: ['Mis encargos', 'Portal del cliente.']
  };
  /* Donde vive cada pantalla en el menu del sistema: [grupo, icono] */
  var GRUPO = { tablero: ['Mis Procesos', 'list', 'procesos'], prog: ['Mis Procesos', 'list', 'procesos'], flujos: ['Automatizaci\u00f3n', 'flow', 'auto'], formularios: ['Automatizaci\u00f3n', 'flow', 'auto'], sim: ['Maqueta', 'play', ''] };

  function shellIcons() { M.$$('[data-ico]').forEach(function (el) { if (!el.innerHTML.trim()) { el.innerHTML = I(el.getAttribute('data-ico')); } }); }
  var GRIDTAB = { encargos: 'enc', clientes: 'cli', prog: 'prg' };
  function showTab(t) {
    if (M.ME.cara === 'cliente' && ['portal', 'sim'].indexOf(t) < 0) { t = 'portal'; }
    TAB = t;
    ['encargos', 'clientes', 'prog', 'tablero', 'flujos', 'formularios', 'plan', 'cartera', 'params', 'bib', 'sim', 'portal'].forEach(function (k) { M.$('#tab-' + k).style.display = k === t ? '' : 'none'; });
    var gr = GRUPO[t] || ['Precios de Transferencia', 'globe', 'pt'];
    M.$$('.nav-sub .nav-link').forEach(function (a) { a.classList.toggle('active', a.getAttribute('data-t') === t); });
    M.$$('.nav-grp').forEach(function (a) { a.classList.toggle('active', a.getAttribute('data-g') === gr[2]); });
    M.$('#mod-name').textContent = gr[0]; M.$('#mod-ico').innerHTML = I(gr[1]); M.$('#crumb-mod').textContent = gr[0];
    M.$('#ag-chip').style.display = t === 'sim' ? 'none' : '';
    M.$('#head-actions').style.display = M.ME.cara === 'cliente' || GRUPO[t] ? 'none' : '';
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
    if (TAB === 'bib') { M.renderBib(); }
    if (TAB === 'cartera') { M.renderCartera(); }
    counts();
  }
  M.refreshAll = function () { M.ENCARGOS.forEach(function (e) { e.sem = M.L.semaforo(e); }); renderTab(); };
  function counts() {
    var encs = M.encVisibles(), ids = encs.map(function (e) { return e.id; });
    M.$('#nav-n-enc').textContent = encs.length;
    M.$('#nav-n-prog').textContent = M.PROGS.filter(function (p) { return ids.indexOf(p.encId) >= 0; }).length;
    M.$('#nav-n-tab').textContent = M.TAREAS.filter(function (t) { return ids.indexOf(t.encId) >= 0 && !t.hecho; }).length;
    M.$('#n-sim').textContent = (M.CASOS || []).length;
    M.$('#hoy').textContent = M.fd(M.TODAY);
  }
  function shell() {
    var ten = M.TENANTS[M.MODO], cli = M.ME.cara === 'cliente';
    if (cli) { ten = { nombre: M.cliente(M.ME.clienteId).nombre, sub: 'Portal del cliente', tile: M.cliente(M.ME.clienteId).nombre.charAt(0) }; }
    M.$('#ten-name').textContent = ten.nombre; M.$('#ten-sub').textContent = ten.sub; M.$('#ten-tile').textContent = ten.tile; M.$('#crumb-ten').textContent = ten.nombre;
    var ini = M.initials(M.ME.nombre);
    M.$('#u-av').textContent = ini; M.$('#u-av').style.background = M.ME.color; M.$('#rail-av').textContent = ini; M.$('#rail-av').style.background = M.ME.color; M.$('#rail-av').title = M.ME.nombre;
    M.$('#u-nm').textContent = M.ME.nombre; M.$('#u-rl').textContent = M.ME.rol + ' \u00b7 ' + M.ME.rolTxt; M.$('#top-user').textContent = M.ME.nombre + ' (' + M.ME.rol + ')';
    M.$('#top-av').textContent = ini; M.$('#top-av').style.background = M.ME.color; M.$('#top-nm').textContent = M.ME.nombre;
    document.documentElement.classList.toggle('cara-cliente', cli);
    if (cli) { M.$('#ptop-firma').textContent = M.TENANTS.firma.nombre; M.$('#ptop-logo').textContent = M.TENANTS.firma.tile; M.$('#ptop-emp').textContent = M.cliente(M.ME.clienteId).nombre; M.$('#ptop-av').textContent = ini; M.$('#ptop-av').style.background = M.ME.color; M.$('#ptop-nm').textContent = M.ME.nombre; }
    M.$('#modesw').innerHTML = cli ? '<button class="on">' + I('user') + 'Cara cliente</button>' : '<button class="' + (M.MODO === 'firma' ? 'on' : '') + '" data-act="setModo" data-m="firma" id="mode-firma">' + I('briefcase') + 'Firma</button><button class="' + (M.MODO === 'propia' ? 'on' : '') + '" data-act="setModo" data-m="propia" id="mode-propia">' + I('building') + 'Mi empresa</button>';
    var lbl = M.MODO === 'propia' ? 'Entidades del grupo' : 'Clientes';
    M.$('#nav-clientes').textContent = lbl;
    shellIcons();
  }
  M.setModo = function (m) { M.MODO = m; M.save('modo', m); M.formReset(); shell(); showTab(TAB === 'portal' ? 'encargos' : TAB); };
  M.setUser = function (id) { M.ME = M.user(id); M.save('me', id); M.formReset(); if (M.F.bg) { M.closeModal(M.F.bg); } shell(); showTab(M.ME.cara === 'cliente' ? 'portal' : (TAB === 'portal' ? 'encargos' : TAB)); };
  ACT.setModo = function (el) { M.setModo(el.getAttribute('data-m')); M.toast(M.MODO === 'firma' ? 'Modo firma: gestiona varios clientes' : 'Modo autogesti\u00f3n: EMPRESA DEMO S.A.S. gestiona sus propias entidades'); };
  ACT.pickMode = function () { M.setModo(M.MODO === 'firma' ? 'propia' : 'firma'); };
  ACT.pickUser = function (el, ev) {
    if (ev && ev.target.closest('[data-act="theme"]')) { return; }
    var body = '<div class="who">' + M.USERS.map(function (u) { return '<div class="blk ' + (u.id === M.ME.id ? 'on' : '') + '" data-act="setUser" data-id="' + u.id + '"><span class="ic" style="background:' + u.color + ';color:#fff;font-weight:800;font-size:12px">' + M.initials(u.nombre) + '</span><div><div class="t">' + h(u.nombre) + ' \u00b7 ' + u.rol + '</div><div class="s">' + h(u.rolTxt) + (u.cara === 'cliente' ? ' \u00b7 ' + h(M.cliente(u.clienteId).nombre) : ' \u00b7 FIRMA DEMO PT') + '</div></div></div>'; }).join('') + '</div>';
    M.modal('<div class="modal-head"><div><h3>Entrar como...</h3><p>Cada rol ve y puede hacer cosas distintas (cara firma / cara cliente).</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div>', 'sm');
  };
  ACT.setUser = function (el) { M.closeModal(el.closest('.modal-bg')); M.setUser(el.getAttribute('data-id')); M.toast('Ahora es ' + M.ME.nombre + ' (' + M.ME.rolTxt + ')'); };
  ACT.tab = function (el) { showTab(el.getAttribute('data-t')); };
  ACT.theme = function () { var d = document.documentElement.classList.toggle('dark'); M.save('dark', d); };
  ACT.sidebar = function () { document.documentElement.classList.toggle('sb-collapsed'); };
  ACT.navGroup = function (el) { var n = el.nextElementSibling; if (n) { n.style.display = n.style.display === 'none' ? '' : 'none'; } };
  ACT.pSalir = function () { M.toast('Cerrar sesi\u00f3n (simulado). Para volver a la firma use "Entrar como" en la barra de la maqueta'); };
  ACT.fake = function () { M.toast('Navegaci\u00f3n del shell: en la maqueta solo vive el m\u00f3dulo de Precios de Transferencia'); };
  ACT.noop = function () {};

  document.addEventListener('DOMContentLoaded', function () {
    if (M.load('dark', false)) { document.documentElement.classList.add('dark'); }
    var td = M.load('today', null); if (td) { M.TODAY = M.parseIso(td); M.ENCARGOS.forEach(function (e) { e.sem = M.L.semaforo(e); }); }
    shell();
    var m = location.hash.match(/caso=([A-Z]\d+)/);
    showTab(M.ME.cara === 'cliente' ? 'portal' : 'encargos');
    if (m && M.runCaso) { showTab('sim'); M.runCaso(m[1]); }
  });
})();
