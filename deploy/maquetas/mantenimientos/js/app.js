/* =====================================================================
   MAQUETA Mantenimientos - arranque: shell (rail + sidebar + topbar),
   pestanas del modulo, tema claro/oscuro.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, I = M.I, ACT = M.ACT;

  function shellIcons() {
    M.$$('[data-ico]').forEach(function (el) { if (!el.innerHTML.trim()) { el.innerHTML = I(el.getAttribute('data-ico')); } });
  }

  var TAB = 'equipos';
  function showTab(t) {
    TAB = t;
    ['equipos', 'prog', 'plan'].forEach(function (k) { M.$('#tab-' + (k === 'equipos' ? 'eq' : k)).style.display = k === t ? '' : 'none'; });
    M.$$('.mod-tab').forEach(function (b) { b.classList.toggle('on', b.getAttribute('data-t') === t); });
    M.$$('.nav-sub .nav-link').forEach(function (a) { a.classList.toggle('active', a.getAttribute('data-t') === t); });
    var crumb = { equipos: 'Equipos', prog: 'Programaciones', plan: 'Planeador' }[t];
    M.$('#crumb-cur').textContent = crumb;
    if (t === 'prog') { M.renderProg(); }
    if (t === 'plan') { M.renderPlan(); }
  }
  M.renderTabCounts = function () {
    var np = 0; M.EQUIPOS.forEach(function (e) { np += e.planes.length; });
    M.$('#n-eq').textContent = M.EQUIPOS.length;
    M.$('#n-prog').textContent = np;
    M.$('#nav-n-eq').textContent = M.EQUIPOS.length;
  };
  ACT.tab = function (el) { var t = el.getAttribute('data-t'); if (t === 'config') { M.openConfig('estructuras'); return; } showTab(t); };
  ACT.theme = function () { var d = document.documentElement.classList.toggle('dark'); M.save('dark', d); };
  ACT.sidebar = function () { document.documentElement.classList.toggle('sb-collapsed'); };
  ACT.navGroup = function (el) { var n = el.nextElementSibling; if (n) { n.style.display = n.style.display === 'none' ? '' : 'none'; } };
  ACT.fake = function (el) { M.toast('Navegaci\u00f3n del shell: en la maqueta solo vive el m\u00f3dulo de Mantenimientos'); };

  document.addEventListener('DOMContentLoaded', function () {
    if (M.load('dark', false)) { document.documentElement.classList.add('dark'); }
    shellIcons();
    M.render();
    showTab('equipos');
    // abrir una hoja de vida por hash (#ficha=EQ-0003) para compartir la vista
    var m = location.hash.match(/ficha=(EQ-\d+)/);
    if (m) { var e = M.EQUIPOS.filter(function (x) { return x.codigo === m[1]; })[0]; if (e) { M.openFicha(e.id); } }
    window.addEventListener('resize', function () { if (TAB === 'equipos') { M.render(); } });
  });
})();
