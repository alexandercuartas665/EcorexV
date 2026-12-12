/* =====================================================================
   MAQUETA Pronosticos - MEZCLA DE LOS 3 MEJORES: lo que usa cada articulo.
   Prueba los metodos en tres epocas del pasado, mira tambien como les fue
   en los demas articulos, y promedia los tres que menos fallaron. Nunca
   mira los meses escondidos.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, EPOCAS = [12, 18, 24], VECINOS = 2, SIN = M.METODOS.map(function (q) { return q.id; }).filter(function (k) { return k !== 'prop'; });
  M.MEZ = { id: 'mez', nombre: 'Mezcla de los 3 mejores', corto: 'Mezcla', explica: 'Prueba todos los m\u00e9todos en tres \u00e9pocas del pasado, escoge los 3 que menos fallaron y promedia lo que dicen.', sirve: 'Lo que el sistema usa en cada art\u00edculo' };
  var met = M.met; M.met = function (k) { return k === 'mez' ? M.MEZ : met(k); };
  // lo que se compara en pantalla: los metodos del modelo y la mezcla
  M.lista = function (m) { return m.entrenado ? ['mez'].concat(m.metodos) : m.metodos; };

  function fallo(p, real) { var e = 0; real.forEach(function (v, i) { e += Math.abs(p[i] - v); }); return e; }
  // error de cada metodo si se hubiera pronosticado parado en el mes o
  function epoca(x, o) {
    var c = x._v || (x._v = {});
    if (!c[o]) { var r = M.correr(x.y.slice(0, o), 12, SIN), real = x.y.slice(o, o + 12), e = {}; SIN.forEach(function (k) { if (r[k] && r[k].p) { e[k] = fallo(r[k].p, real); } }); c[o] = { e: e, R: M.suma(real, 12) }; }
    return c[o];
  }
  function propia(m, x, o, oc, g, solo) { // el propio se prueba en una sola epoca: entrenarlo es lo que mas tarda
    if (m.metodos.indexOf('prop') < 0 || m.observa || M.sinPropio) { return null; }
    var e = M.ctx(m, oc + 12, m.anios, solo); if (!e || e.na) { return null; }
    var r = e.para(g, M.N - oc - 12).predice(x.y.slice(0, o), 12); if (!r.p) { return null; }
    var real = x.y.slice(o, o + 12); return { e: fallo(r.p, real), R: M.suma(real, 12) };
  }
  function historia(m, x, oc, g, solo) { // por metodo: cuanto fallo, sobre cuanto, y en cuantas epocas
    var h = {}, cut = x.y.length - oc;
    EPOCAS.forEach(function (a) { var o = cut - a; if (o < 24) { return; } var v = epoca(x, o); SIN.forEach(function (k) { if (v.e[k] != null) { var q = h[k] || (h[k] = { e: 0, R: 0, n: 0 }); q.e += v.e[k]; q.R += v.R; q.n++; } }); });
    var o1 = cut - 12; if (o1 >= 24) { var p = propia(m, x, o1, oc, g, solo); if (p) { h.prop = { e: p.e, R: p.R, n: 1 }; } }
    return h;
  }
  function vecinos(m, oc) {
    var c = m._vec || (m._vec = {}); if (c[oc]) { return c[oc]; }
    var t = {}; m.items.forEach(function (x) { if (x.y.length - oc < 36) { return; } var h = historia(m, x, oc, x.grupo); Object.keys(h).forEach(function (k) { var q = t[k] || (t[k] = { e: 0, R: 0 }); q.e += h[k].e; q.R += h[k].R; }); });
    c[oc] = {}; Object.keys(t).forEach(function (k) { if (t[k].R > 0) { c[oc][k] = t[k].e / t[k].R; } });
    return c[oc];
  }
  /* Agrega la mezcla a los resultados r. oc = meses escondidos (0 = pronostico). solo = sin cuentas largas */
  M.mezclar = function (m, x, g, oc, r, solo) {
    var h = historia(m, x, oc, g, solo), v = solo ? (m._vec && m._vec[oc]) || {} : vecinos(m, oc), pt = {};
    var ids = m.metodos.filter(function (k) {
      if (!r[k] || !r[k].p) { return false; }
      var a = h[k] && h[k].R > 0 ? h[k] : null, b = v[k]; if (!a && b == null) { return false; }
      pt[k] = a && b != null ? (a.e / a.R * a.n + VECINOS * b) / (a.n + VECINOS) : a ? a.e / a.R : b; return true;
    }).sort(function (a, b) { return pt[a] - pt[b]; }).slice(0, 3);
    if (!ids.length) { return null; }
    var p = r[ids[0]].p.map(function (_, i) { return ids.reduce(function (s, k) { return s + r[k].p[i]; }, 0) / ids.length; });
    var n = ids.map(function (k) { return M.met(k).corto; }); r.mez = { p: p, ids: ids, par: n.length > 1 ? n.slice(0, -1).join(', ') + ' y ' + n[n.length - 1] : n[0] };
    return r.mez;
  };
  M.mezclaCiegas = function (m, x, g, b, solo) {
    if (!m.entrenado || !b.ok) { return; }
    var q = M.mezclar(m, x, g, b.real.length, b.r, solo); if (!q) { return; }
    var e = M.error(b.real, q.p); if (e) { q.err = e.err; q.sesgo = e.sesgo; q.mae = e.mae; b.best = 'mez'; }
  };
  // resultado de un articulo, en una linea
  M.resu = function (x) { var b = x.bt, q = b.best && b.r[b.best]; return !q ? 'Sin historia suficiente' : (b.best === 'mez' ? 'Mezcla ' + q.par : 'Gan\u00f3 ' + M.met(b.best).corto) + '. Error ' + M.num(q.err, 0) + '%'; };
  M.prim = function (x) { var b = x.bt; return b.best === 'mez' ? b.r.mez.ids[0] : b.best || 'mm'; };
})();
