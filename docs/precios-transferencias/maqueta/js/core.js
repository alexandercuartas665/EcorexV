/* =====================================================================
   MAQUETA Precios de Transferencia - nucleo (base de Mantenimientos): helpers, delegacion de eventos,
   modales, toasts. Todo vive en window.M.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M = window.M || {};
  M.ACT = {};      // acciones por data-act (click)
  M.ON = {};       // acciones por data-on (input/change)

  M.TODAY = new Date(2026, 6, 15);

  M.$ = function (s, r) { return (r || document).querySelector(s); };
  M.$$ = function (s, r) { return Array.prototype.slice.call((r || document).querySelectorAll(s)); };
  M.h = function (s) {
    return String(s == null ? '' : s).replace(/&/g, '&amp;').replace(/</g, '&lt;').replace(/>/g, '&gt;').replace(/"/g, '&quot;');
  };
  M.I = function (n, s, e) { return window.MI.I(n, s, e); };
  M.ill = function (k, o) { return window.MI.ill(k, o); };

  var MES = ['ene', 'feb', 'mar', 'abr', 'may', 'jun', 'jul', 'ago', 'sep', 'oct', 'nov', 'dic'];
  M.MESES_L = ['Enero', 'Febrero', 'Marzo', 'Abril', 'Mayo', 'Junio', 'Julio', 'Agosto', 'Septiembre', 'Octubre', 'Noviembre', 'Diciembre'];
  function p2(n) { return (n < 10 ? '0' : '') + n; }
  M.iso = function (d) { return d ? d.getFullYear() + '-' + p2(d.getMonth() + 1) + '-' + p2(d.getDate()) : ''; };
  M.parseIso = function (s) { if (!s) { return null; } var a = s.split('-'); return new Date(+a[0], +a[1] - 1, +a[2]); };
  M.fd = function (d) { return d ? p2(d.getDate()) + '/' + p2(d.getMonth() + 1) + '/' + d.getFullYear() : ''; };
  M.fds = function (d) { return d ? d.getDate() + ' ' + MES[d.getMonth()] + ' ' + d.getFullYear() : ''; };
  M.fdShort = function (d) { return d ? d.getDate() + ' ' + MES[d.getMonth()] : ''; };
  M.addDays = function (d, n) { var x = new Date(d.getTime()); x.setDate(x.getDate() + n); return x; };
  M.diffDays = function (a, b) { return Math.round((a - b) / 86400000); };
  M.num = function (n, dec) {
    if (n == null || n === '' || isNaN(n)) { return ''; }
    var s = Number(n).toFixed(dec || 0).split('.');
    s[0] = s[0].replace(/\B(?=(\d{3})+(?!\d))/g, '.');
    return s.join(',');
  };
  M.money = function (n) { return (n == null || n === '' || isNaN(n)) ? '' : '$ ' + M.num(n); };
  M.initials = function (s) { return String(s || '').split(/\s+/).filter(Boolean).slice(0, 2).map(function (w) { return w[0]; }).join('').toUpperCase(); };
  M.slug = function (s) {
    return String(s || '').toLowerCase().normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/[^a-z0-9]+/g, '_').replace(/^_|_$/g, '') || 'campo';
  };
  M.uid = function (p) { return (p || 'id') + '-' + Math.random().toString(36).slice(2, 8); };

  // PRNG determinista (los datos demo salen iguales en cada carga)
  var seed = 20260715;
  M.rnd = function () { seed |= 0; seed = seed + 0x6D2B79F5 | 0; var t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };
  M.ri = function (a, b) { return a + Math.floor(M.rnd() * (b - a + 1)); };
  M.pick = function (arr) { return arr[Math.floor(M.rnd() * arr.length)]; };
  M.wpick = function (pairs) { var tot = 0, i; for (i = 0; i < pairs.length; i++) { tot += pairs[i][1]; } var r = M.rnd() * tot; for (i = 0; i < pairs.length; i++) { r -= pairs[i][1]; if (r <= 0) { return pairs[i][0]; } } return pairs[0][0]; };

  /* ---------------- localStorage seguro ---------------- */
  M.load = function (k, def) { try { var v = localStorage.getItem('pt.' + k); return v ? JSON.parse(v) : def; } catch (e) { return def; } };
  M.save = function (k, v) { try { localStorage.setItem('pt.' + k, JSON.stringify(v)); } catch (e) { /* sin storage */ } };
  /* ?reset=1 en la direccion: empezar de cero (lo usan los enlaces de la portada de escenarios) */
  if (/[?&]reset=1/.test(location.search)) {
    try { Object.keys(localStorage).forEach(function (k) { if (k.indexOf('pt.') === 0) { localStorage.removeItem(k); } }); } catch (e) { /* sin storage */ }
    try { history.replaceState(null, '', location.pathname + location.search.replace(/[?&]reset=1/, '').replace(/^&/, '?') + location.hash); } catch (e) { /* sin history */ }
  }
  /* Si los datos guardados por otra version no cargan, se descartan UNA vez y se recarga */
  M.sanar = function (x) {
    var ya = false; try { ya = sessionStorage.getItem('pt.sanado') === '1'; } catch (e) { /* sin storage */ }
    if (ya) { throw x; }
    try { sessionStorage.setItem('pt.sanado', '1'); Object.keys(localStorage).forEach(function (k) { if (k.indexOf('pt.') === 0) { localStorage.removeItem(k); } }); } catch (e) { /* sin storage */ }
    location.reload();
    throw x;
  };
  /* Version de la semilla: si cambia, se descartan los datos guardados de la maqueta */
  if (M.load('dataV', 0) !== 7) {
    try { Object.keys(localStorage).forEach(function (k) { if (k.indexOf('pt.') === 0) { localStorage.removeItem(k); } }); } catch (e) { /* sin storage */ }
    M.save('dataV', 7);
  }

  /* ---------------- Toasts ---------------- */
  M.toast = function (msg, actLabel, actFn) {
    if (M.ME && M.ME.cara === 'cliente' && M.sinCodigos) { msg = M.sinCodigos(msg); }
    var box = M.$('#toasts');
    var el = document.createElement('div');
    el.className = 'toast';
    el.innerHTML = M.I('checkc') + '<span>' + msg + '</span>' + (actLabel ? '<button>' + actLabel + '</button>' : '');
    if (actLabel) { el.querySelector('button').onclick = function () { el.remove(); actFn(); }; }
    box.appendChild(el);
    setTimeout(function () { el.style.transition = 'opacity .3s'; el.style.opacity = '0'; setTimeout(function () { el.remove(); }, 300); }, 4200);
  };

  /* ---------------- Modales apilables ---------------- */
  M.modal = function (inner, cls, onClose) {
    var bg = document.createElement('div');
    bg.className = 'modal-bg';
    bg.innerHTML = '<div class="modal ' + (cls || '') + '">' + inner + '</div>';
    bg._onClose = onClose;
    bg.addEventListener('mousedown', function (e) { if (e.target === bg) { M.closeModal(bg); } });
    document.body.appendChild(bg);
    return bg;
  };
  M.closeModal = function (bg) {
    if (!bg) { var all = M.$$('.modal-bg'); bg = all[all.length - 1]; }
    if (!bg) { return; }
    if (bg._onClose) { bg._onClose(); }
    bg.remove();
  };
  M.ACT.closeModal = function (el) { M.closeModal(el.closest('.modal-bg')); };
  document.addEventListener('keydown', function (e) {
    if (e.key === 'Escape') {
      if (M.$('.ctx')) { M.$$('.ctx, .ctx-ov').forEach(function (x) { x.remove(); }); return; }
      if (M.closeMenus && M.closeMenus()) { return; }
      M.closeModal();
    }
  });

  /* ---------------- Delegacion de eventos ---------------- */
  document.addEventListener('click', function (e) {
    var el = e.target.closest('[data-act]');
    if (!el) { return; }
    var k = el.getAttribute('data-act'), fn = M.ACT[k];
    if (fn) { e.preventDefault(); if (M.rolGuard && !M.rolGuard(k, el)) { return; } fn(el, e); }
  });
  function onField(e) {
    var el = e.target.closest('[data-on]');
    if (!el) { return; }
    var spec = el.getAttribute('data-on').split(':');
    if (spec.length > 1 && spec[0] !== e.type) { return; }
    var k = spec[spec.length - 1], fn = M.ON[k];
    if (fn) { if (M.rolGuard && !M.rolGuard(k, el, true)) { return; } fn(el, e); }
  }
  document.addEventListener('input', onField);
  document.addEventListener('change', onField);

  /* ---------------- Visual helpers compartidos ---------------- */
  M.ESTADOS = {
    'Operativo': { tone: 't-green', anim: 'run' },
    'En observaci\u00f3n': { tone: 't-blue', anim: 'run' },
    'En mantenimiento': { tone: 't-amber', anim: 'slow' },
    'Fuera de servicio': { tone: 't-rose', anim: 'stop' }
  };
  M.estadoPill = function (e) { var x = M.ESTADOS[e] || { tone: 't-slate' }; return '<span class="pill ' + x.tone + '"><i class="d"></i>' + M.h(e) + '</span>'; };
  M.critHtml = function (c) {
    var lbl = c === 3 ? 'Alta' : c === 2 ? 'Media' : 'Baja';
    return '<span class="crit c' + c + '" title="Criticidad ' + lbl + '"><i></i><i></i><i></i></span> <span style="margin-left:4px">' + lbl + '</span>';
  };
  M.dueHtml = function (d) {
    if (!d) { return '<span class="muted">Sin programar</span>'; }
    var n = M.diffDays(d, M.TODAY);
    var cls = n < 0 ? 't-rose' : n <= 7 ? 't-amber' : 't-slate';
    var txt = n < 0 ? 'vencido ' + (-n) + ' d' : n === 0 ? 'hoy' : 'en ' + n + ' d';
    return M.fd(d) + '<span class="due ' + cls + '">' + txt + '</span>';
  };
  M.avatar = function (u, sz) {
    if (!u) { return '<span class="muted">Sin asignar</span>'; }
    return '<span class="mini-av"><i style="background:' + u.color + (sz ? ';width:' + sz + 'px;height:' + sz + 'px' : '') + '">' + M.initials(u.nombre) + '</i>' + M.h(u.nombre) + '</span>';
  };
})();
