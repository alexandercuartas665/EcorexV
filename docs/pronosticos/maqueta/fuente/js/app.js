/* MAQUETA Pronosticos - arranque. Enlaces directos: #inv/ciegas, #pre/resultados, #corridas */
(function () {
  'use strict';
  var M = window.M, ACT = M.ACT;
  ACT.theme = function () { var d = document.documentElement.classList.toggle('dark'); M.save('dark', d); };
  ACT.sidebar = function () { document.documentElement.classList.toggle('sb-collapsed'); setTimeout(red, 240); };
  ACT.fake = function () { M.toast('En la maqueta solo vive el m\u00f3dulo de Pron\u00f3sticos'); };
  function red() { if (M.S.v === 'modelos') { M.render(); } else if (M.S.v === 'modelo') { if (M.S.tab === 'ciegas') { M.redCiegas(); } else if (M.S.tab === 'propio') { M.redPropio(); } else if (M.S.tab === 'resultados') { M.pintaTab(); } } M.redFicha(); }
  var t; window.addEventListener('resize', function () { clearTimeout(t); t = setTimeout(red, 150); });
  document.addEventListener('keydown', function (e) { if (e.key === 'Enter' && e.target.classList && e.target.classList.contains('pm')) { e.target.click(); } });
  document.addEventListener('DOMContentLoaded', function () {
    if (M.load('dark', false)) { document.documentElement.classList.add('dark'); }
    M.$$('[data-ico]').forEach(function (el) { if (!el.innerHTML.trim()) { el.innerHTML = M.I(el.getAttribute('data-ico')); } });
    var q = location.hash.slice(1).split('/');
    if (q[0] === 'nueva') { M.NUEVA = true; M.CORRIDAS.length = 0; M.EXIST.length = 0; M.HIST.length = 0; M.S.v = 'historicos'; if (q[1] === 'modelos') { M.HIST.push({ n: 'Ventas de repuestos', m: 'inv', r: 4812340, peso: '1,1 GB', hoy: 0, desde: 'ene 2021', cargas: [] }); M.S.v = 'modelos'; } }
    if (M.modelo(q[0])) { M.ir(q[0], q[1]); } else { if (['corridas', 'historicos', 'metodos', 'exist', 'cartera'].indexOf(q[0]) >= 0) { M.S.v = q[0]; } M.render(); }
    // los demas modelos se entrenan uno por uno, sin frenar la primera pintura
    var fila = M.MODELOS.filter(function (m) { return !m.entrenado; });
    setTimeout(function sigue() { var m = fila.shift(); if (!m) { if ((M.S.v === 'modelos' || M.S.v === 'metodos') && !M.$('.modal-bg')) { M.render(); } return; } M.entrenaModelo(m); setTimeout(sigue, 40); }, 900);
  });
})();
