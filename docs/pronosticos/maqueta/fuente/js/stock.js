/* =====================================================================
   MAQUETA Pronosticos - MAS MODELOS DE INVENTARIO: ropa, ferreteria y
   medicamentos. Usan el mismo motor de Inventarios (k: 'inv') y cada uno
   agrega lo propio de su negocio: tallas, empaques o vencimientos.
   Datos inventados.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, N = M.N;

  function suma(a, f) { return a.reduce(function (s, x) { return s + f(x); }, 0); }
  function plu(n, u) { return M.num(n) + ' ' + (n === 1 ? u : u + (/[aeiou]$/.test(u) ? 's' : 'es')); }
  function mill(v) { return '$ ' + M.num(v / 1e6, 1) + ' M'; }
  function mayores(m, f, k) { return m.items.filter(function (x) { return f(x) > 0; }).sort(function (a, b) { return f(b) - f(a); }).slice(0, k || 6); }
  function vacio(t) { return '<p class="muted" style="margin:0">' + t + '</p>'; }
  var COB = [[0.15, 12], [0.6, 12], [1.3, 30], [2.4, 28], [6, 18]];

  /* Cuanto se vende en cada mes del ano, de enero a diciembre */
  var EST = {
    gala: [0.72, 0.74, 0.82, 0.9, 1.2, 1.08, 0.92, 0.86, 0.9, 0.98, 1.1, 1.78],
    frio: [0.6, 0.65, 0.85, 1.35, 1.45, 1.05, 0.75, 0.7, 0.85, 1.3, 1.4, 1.05],
    calor: [1.35, 0.9, 0.95, 0.85, 0.8, 1.25, 1.3, 0.9, 0.8, 0.8, 0.85, 1.25],
    cole: [3.1, 1.9, 0.7, 0.5, 0.45, 0.5, 1.3, 0.8, 0.5, 0.4, 0.45, 1.2],
    todo: [0.95, 0.9, 0.95, 1, 1.05, 1.05, 1, 0.95, 0.95, 1, 1.05, 1.15],
    obra: [0.7, 0.95, 1.08, 1, 1, 1.02, 1.08, 1.12, 1.1, 1.08, 1.02, 0.72],
    pint: [0.8, 0.8, 0.85, 0.85, 0.9, 1, 0.95, 0.9, 0.95, 1.1, 1.45, 1.6],
    resp: [0.8, 0.82, 0.95, 1.3, 1.35, 1.1, 0.9, 0.85, 0.9, 1.2, 1.25, 0.95],
    vac: [0.3, 0.35, 0.8, 2.4, 2.6, 1.5, 0.8, 0.6, 0.6, 0.9, 0.8, 0.4]
  };
  function historia(pat, base) {
    if (pat === 'sube') { return M.serie({ base: base, tr: 0.1 + M.rnd() * 0.08, ru: 0.05, pas: 0.02 }); }
    if (pat === 'espaciado') { return M.serie({ base: base, cero: 0.4, ru: 0.25 }); }
    if (pat === 'nuevo') { return M.serie({ base: base, n: 20, tr: 0.15, est: EST.todo, ru: 0.12 }); }
    if (pat === 'quieto') { var y = M.serie({ base: base, tr: -0.06, ru: 0.2 }); for (var i = y.length - 9; i < y.length; i++) { y[i] = 0; } return y; }
    return M.serie({ base: base, est: EST[pat], tr: 0.01 + M.rnd() * 0.06, ru: 0.08, pas: 0.02 });
  }

  /* =============== 1. ROPA: tallas y temporada =============== */
  var TAL = {
    'Mujer': [['XS', 0.1], ['S', 0.24], ['M', 0.34], ['L', 0.22], ['XL', 0.1]],
    'Hombre': [['S', 0.14], ['M', 0.3], ['L', 0.31], ['XL', 0.18], ['XXL', 0.07]],
    'Ni\u00f1os': [['4', 0.16], ['6', 0.21], ['8', 0.25], ['10', 0.21], ['12', 0.17]],
    'Accesorios': [['\u00danica', 1]]
  };
  var ROP = {
    'Mujer': [['Blusa de lino', 'gala', 120, 38], ['Jean tiro alto', 'todo', 180, 62], ['Vestido estampado', 'nuevo', 70, 58], ['Chaqueta de denim', 'frio', 70, 84], ['Legging deportivo', 'sube', 130, 29], ['Falda midi', 'gala', 60, 45]],
    'Hombre': [['Camisa Oxford', 'gala', 130, 48], ['Polo b\u00e1sica', 'todo', 210, 32], ['Jean recto', 'todo', 170, 64], ['Bermuda', 'calor', 90, 41], ['Saco de hilo', 'frio', 75, 56], ['Camiseta cuello redondo', 'todo', 260, 18]],
    'Ni\u00f1os': [['Uniforme escolar', 'cole', 110, 44], ['Sudadera', 'todo', 120, 36], ['Camiseta estampada', 'calor', 140, 16], ['Pijama', 'gala', 85, 27], ['Conjunto de beb\u00e9', 'nuevo', 55, 34], ['Chaqueta impermeable', 'frio', 55, 52]],
    'Accesorios': [['Medias par', 'todo', 420, 5], ['Gorra', 'calor', 80, 21], ['Bolso', 'gala', 45, 68], ['Cintur\u00f3n', 'gala', 70, 24], ['Bufanda', 'frio', 50, 19], ['Billetera', 'gala', 40, 33]]
  };
  var TIENDA = ['Almac\u00e9n Centro', 'Almac\u00e9n Norte', 'Tienda en l\u00ednea'], COLOR = ['Azul', 'Negro', 'Blanco', 'Beige', 'Rojo'];
  var PRO_R = { 'Mujer': ['Confecciones Aurora', 24], 'Hombre': ['Textiles del Valle', 28], 'Ni\u00f1os': ['Confecciones Aurora', 24], 'Accesorios': ['Importadora Moda Sur', 45] };
  var rop = [], n = 0;
  Object.keys(ROP).forEach(function (g) {
    ROP[g].forEach(function (r) {
      n++;
      var lead = PRO_R[g][1] + M.ri(-4, 6);
      rop.push({ id: 'o' + n, code: 'ROP-' + (300 + n * 6), name: r[0], grupo: g, pat: r[1], y: historia(r[1], r[2]), costo: r[3] * 1000, prov: PRO_R[g][0], lead: lead, bod: M.pick(TIENDA), color: M.pick(COLOR), nueva: r[1] === 'nuevo',
        _cob: n % 6 === 1 ? lead / 30 * 0.6 : lead / 30 + M.wpick(COB), _lleg: M.rnd() < 0.2, tal: TAL[g], _jt: TAL[g].map(function () { return M.wpick([[0.12, 10], [0.7, 25], [1, 40], [1.4, 25]]); }) });
    });
  });
  function finRopa(m, x) {
    if (!x.tl) {
      var w = x.tal.map(function (t, i) { return t[1] * x._jt[i]; }), s = w.reduce(function (a, b) { return a + b; }, 0);
      x.tl = x.tal.map(function (t, i) { return { t: t[0], c: t[1], s: Math.round(x.stock * w[i] / s), ll: Math.round(x.lleg * t[1]) }; });
      x.stock = suma(x.tl, function (q) { return q.s; }); x.lleg = suma(x.tl, function (q) { return q.ll; }); x.disp = x.stock + x.lleg;
    }
    x.faltan = [];
    x.tl.forEach(function (q) {
      var hay = q.s + q.ll; q.hay = hay; q.nec = Math.ceil((x.dEnt + x.res) * q.c);
      q.sug = hay < q.nec ? Math.ceil((x.dEnt + x.res + x.mes) * q.c - hay) : 0;
      if (hay < x.dEnt * q.c) { x.faltan.push(q.t); }
    });
    x.sug = suma(x.tl, function (q) { return q.sug; });
    x.vend = x.r12 / Math.max(1, x.r12 + x.stock) * 100;
    x.sobra = x.cob > 150 && !x.faltan.length ? Math.max(0, Math.round(x.disp - M.suma(x.p, 4))) : 0;
    x.sem = x.disp < x.dEnt ? ['rose', 'Reponer ya', 0] : x.faltan.length ? ['amber', 'Faltan tallas', 1] : x.sug ? ['blue', 'Pedir pronto', 2] : x.sobra ? ['violet', 'Rebajar', 4] : ['green', 'Bien', 3];
  }
  function barTallas(x) {
    var mx = Math.max.apply(null, x.tl.map(function (q) { return Math.max(q.hay, q.nec); }).concat([1]));
    return '<span class="tallas">' + x.tl.map(function (q) { var mal = q.sug > 0; return '<span class="' + (mal ? 'mal' : '') + '" title="Talla ' + q.t + ': hay ' + M.num(q.hay) + ', se necesitan ' + M.num(q.nec) + '"><em><i style="height:' + Math.max(6, q.hay / mx * 100) + '%"></i></em><small>' + (q.t === '\u00danica' ? 'U' : q.t) + '</small></span>'; }).join('') + '</span>';
  }
  function tabTallas(x) {
    var mx = Math.max.apply(null, x.tl.map(function (q) { return Math.max(q.hay, q.nec); }).concat([1]));
    return '<div class="subt"><div class="st-r cab"><span>Talla</span><span>Lo que hay y lo que se necesita</span><b>Hay</b><b>Necesita</b><b>Comprar</b></div>' + x.tl.map(function (q, i) {
      return '<div class="st-r" style="animation-delay:' + i * 60 + 'ms"><span class="st-t">' + q.t + '</span><span class="st-b"><i style="width:' + q.hay / mx * 100 + '%;background:var(--t-' + (q.sug ? 'rose' : 'green') + ')"></i><em style="left:' + Math.min(99.4, q.nec / mx * 100) + '%"></em></span><b>' + M.num(q.hay) + '</b><b>' + M.num(q.nec) + '</b><b class="' + (q.sug ? 'al' : 'muted') + '">' + M.num(q.sug) + '</b></div>';
    }).join('') + '</div><div class="pie-g">La raya marca lo que se necesita hasta que llegue el pedido. Se reparte seg\u00fan c\u00f3mo se vende cada talla en ' + x.grupo.toLowerCase() + '.</div>';
  }

  /* =============== 2. FERRETERIA: empaques, obras y dinero quieto =============== */
  var FER = {
    'Construcci\u00f3n': [['Cemento gris 50 kg', 'obra', 620, 28500, 'estiba', 40], ['Varilla 1/2 pulgada', 'obra', 340, 24800, 'atado', 20], ['Arena lavada bulto', 'obra', 480, 6200, 'viaje', 100], ['Ladrillo farol', 'obra', 5200, 1150, 'estiba', 500], ['Malla electrosoldada', 'obra', 85, 62000, 'paquete', 10], ['Alambre negro kilo', 'obra', 210, 6400, 'rollo', 25]],
    'Torniller\u00eda': [['Tornillo drywall 6x1', 'todo', 9800, 45, 'caja', 1000], ['Chazo pl\u00e1stico 1/4', 'todo', 4200, 60, 'bolsa', 100], ['Puntilla 2 pulgadas libra', 'obra', 380, 3900, 'caja', 25], ['Tuerca hexagonal 3/8', 'todo', 1500, 180, 'caja', 200], ['Arandela plana 3/8', 'sube', 1100, 90, 'caja', 200], ['Perno 1/2 x 3', 'todo', 240, 1400, 'caja', 50]],
    'Pinturas': [['Vinilo blanco gal\u00f3n', 'pint', 190, 48000, 'caja', 4], ['Esmalte negro gal\u00f3n', 'pint', 70, 62000, 'caja', 4], ['Rodillo 9 pulgadas', 'pint', 120, 11500, 'caja', 12], ['Brocha 3 pulgadas', 'pint', 160, 5400, 'caja', 24], ['Thinner gal\u00f3n', 'pint', 95, 23500, 'caja', 4], ['Estuco bulto', 'pint', 130, 31000, 'estiba', 40]],
    'Tuber\u00eda': [['Tubo PVC 1/2 x 6 m', 'obra', 410, 14800, 'atado', 25], ['Codo PVC 1/2', 'obra', 1900, 520, 'bolsa', 50], ['Tee PVC 1/2', 'obra', 1100, 680, 'bolsa', 50], ['Llave de paso 1/2', 'todo', 60, 21500, 'caja', 10], ['Cinta tefl\u00f3n', 'todo', 620, 900, 'caja', 100], ['Codo galvanizado 1 pulgada', 'quieto', 34, 4800, 'bolsa', 25]],
    'Herramienta': [['Martillo de u\u00f1a', 'todo', 28, 27500, 'caja', 6], ['Taladro percutor 650 W', 'espaciado', 7, 215000, 'unidad', 1], ['Pulidora 4 1/2', 'espaciado', 6, 189000, 'unidad', 1], ['Disco de corte 7', 'sube', 260, 5200, 'caja', 25], ['Flex\u00f3metro 5 m', 'todo', 64, 14500, 'caja', 12], ['Llave de tubo 14', 'quieto', 12, 68000, 'unidad', 1]],
    'El\u00e9ctricos': [['Cable 12 AWG metro', 'obra', 3100, 2600, 'rollo', 100], ['Toma doble', 'todo', 170, 6800, 'caja', 20], ['Bombillo LED 9 W', 'sube', 430, 4200, 'caja', 50], ['Interruptor sencillo', 'todo', 150, 5900, 'caja', 20], ['Breaker 20 A', 'espaciado', 14, 18500, 'caja', 6], ['Extensi\u00f3n 10 m', 'quieto', 18, 34000, 'caja', 6]]
  };
  var PRO_F = { 'Construcci\u00f3n': ['Cementos y Agregados', 4], 'Torniller\u00eda': ['Tornillos del Centro', 8], 'Pinturas': ['Pinturas Andinas', 6], 'Tuber\u00eda': ['Tubos y Accesorios', 7], 'Herramienta': ['Importadora Norte', 40], 'El\u00e9ctricos': ['El\u00e9ctricos Unidos', 12] };
  var fer = []; n = 0;
  Object.keys(FER).forEach(function (g) {
    FER[g].forEach(function (r) {
      n++;
      var q = r[1] === 'quieto', x = { id: 'h' + n, code: 'FER-' + (2000 + n * 5), name: r[0], grupo: g, pat: r[1], y: historia(r[1], r[2]), costo: r[3], prov: PRO_F[g][0], lead: Math.max(2, PRO_F[g][1] + M.ri(-2, 3)), bod: M.pick(['Bodega principal', 'Patio', 'Mostrador']), emp: r[4], empQ: r[5], quieto: q, _cob: M.wpick(COB), _lleg: M.rnd() < 0.25 };
      x._cob = n % 5 === 2 ? x.lead / 30 * (n % 10 === 2 ? 0.5 : 1.4) : x._cob + x.lead / 30 * 0.8;
      if (q) { x.stock = Math.round(r[2] * (6 + M.rnd() * 8)); x.lleg = 0; }
      fer.push(x);
    });
  });
  // ventas muy grandes de una sola obra: pueden danar el pronostico
  [[0, 4, 3.1], [18, 7, 2.8]].forEach(function (o) { var x = fer[o[0]], k = x.y.length - o[1]; x.y[k] = Math.round(x.y[k] * o[2]); x.dudaK = o[1]; x.duda = M.mes(N - o[1], true); });
  function finFer(m, x) {
    if (x.sug) { x.paq = Math.ceil(x.sug / x.empQ); x.sinRed = x.sug; x.sug = x.paq * x.empQ; } else { x.paq = 0; }
    x.din = x.stock * x.costo;
    if (x.quieto) { x.sug = 0; x.paq = 0; x.sem = ['slate', 'Sin movimiento', 4]; }
  }

  /* =============== 3. MEDICAMENTOS: lotes y vencimientos =============== */
  var MED = {
    'Analg\u00e9sicos': [['Acetaminof\u00e9n 500 mg caja', 'resp', 640, 5200, 'E'], ['Ibuprofeno 400 mg caja', 'todo', 310, 7400, 'E'], ['Naproxeno 250 mg caja', 'todo', 180, 8900, 'N'], ['Diclofenaco gel', 'todo', 120, 9800, 'N'], ['Dipirona ampolla', 'todo', 420, 2100, 'V']],
    'Antibi\u00f3ticos': [['Amoxicilina 500 mg caja', 'resp', 260, 11200, 'V'], ['Azitromicina 500 mg caja', 'resp', 140, 14800, 'E'], ['Cefalexina 500 mg caja', 'todo', 150, 16400, 'E'], ['Ciprofloxacina 500 mg caja', 'todo', 95, 10900, 'E'], ['Ceftriaxona 1 g ampolla', 'todo', 230, 4600, 'V']],
    'Respiratorios': [['Salbutamol inhalador', 'resp', 210, 12800, 'V'], ['Beclometasona inhalador', 'resp', 130, 18600, 'E'], ['Loratadina 10 mg caja', 'resp', 190, 4300, 'N'], ['Soluci\u00f3n salina 500 ml', 'resp', 380, 3900, 'V'], ['Acetilciste\u00edna sobres', 'resp', 105, 13600, 'N']],
    'Cr\u00f3nicos': [['Losart\u00e1n 50 mg caja', 'sube', 320, 6800, 'V'], ['Metformina 850 mg caja', 'sube', 290, 8200, 'V'], ['Atorvastatina 20 mg caja', 'sube', 180, 12500, 'E'], ['Levotiroxina 50 mcg caja', 'todo', 165, 15200, 'E'], ['Omeprazol 20 mg caja', 'todo', 360, 6100, 'N'], ['Amlodipino 5 mg caja', 'sube', 150, 5400, 'E']],
    'Refrigerados': [['Insulina glargina', 'sube', 72, 58000, 'V'], ['Insulina cristalina', 'todo', 70, 31000, 'V'], ['Vacuna contra influenza', 'vac', 120, 42000, 'V'], ['Toxoide tet\u00e1nico', 'todo', 45, 23000, 'E'], ['Oxitocina ampolla', 'todo', 60, 7800, 'V']]
  };
  var VEN = { V: 'Vital', E: 'Esencial', N: 'No esencial' };
  var med = []; n = 0;
  Object.keys(MED).forEach(function (g, gi) {
    MED[g].forEach(function (r) {
      n++;
      var nl = M.ri(2, 3), lt = [], i;
      for (i = 0; i < nl; i++) { lt.push([M.wpick([[2, 14], [3, 14], [5, 18], [9, 22], [14, 20], [20, 12]]), 0.5 + M.rnd()]); }
      lt.sort(function (a, b) { return a[0] - b[0]; });
      med.push({ id: 'd' + n, code: 'MED-' + (500 + n * 4), name: r[0], grupo: g, pat: r[1], y: historia(r[1], r[2]), costo: r[3], abc: r[4], prov: ['Distrifarma', 'Laboratorios Unidos', 'Distrifarma', 'Droguer\u00eda Mayorista', 'Cadena de Fr\u00edo SAS'][gi], lead: M.ri(4, 12) + (gi === 4 ? 8 : 0), bod: gi === 4 ? 'Nevera 2 a 8 \u00b0C' : M.pick(['Farmacia central', 'Farmacia urgencias']), frio: gi === 4, _cob: 0.2 + M.wpick(COB), _lleg: M.rnd() < 0.2, _lt: lt });
    });
  });
  function demanda(p, k) { var s = 0, md = M.mean(p); for (var i = 0; i < k; i++) { s += i < p.length ? p[i] : md; } return s; }
  function finMed(m, x) {
    if (!x.lotes) {
      var s = suma(x._lt, function (l) { return l[1]; });
      x.lotes = x._lt.map(function (l, i) { return { n: 'L' + (2600 + (x.code.slice(4) * 7 + i * 31) % 400), k: l[0], q: Math.round(x.stock * l[1] / s) }; });
      x.stock = suma(x.lotes, function (l) { return l.q; }); x.disp = x.stock + x.lleg;
    }
    // sale primero lo que vence primero; lo que no se alcanza a vender se pierde
    var v = 0, crec = 1 + (x.crecX || 0) / 100; x.perd = 0;
    x.lotes.forEach(function (l) { var usa = Math.min(l.q, Math.max(0, demanda(x.p, l.k) * crec - v)); l.usa = Math.round(usa); l.pier = l.q - l.usa; if (l.pier < 3) { l.usa = l.q; l.pier = 0; } v += usa; x.perd += l.pier; });
    x.util = x.disp - x.perd;
    var vivos = x.lotes.filter(function (l) { return l.q > 0; }); x.vence = vivos.length ? vivos[0] : null;
    x.sug = x.util < x.pr ? Math.ceil(x.pr + x.mes - x.util) : 0;
    x.sem = x.util < x.dEnt ? ['rose', 'Comprar ya', 0] : x.util < x.pr ? ['amber', 'Pedir pronto', 1] : x.perd ? ['violet', 'Por vencer', 2] : ['green', 'Bien', 3];
  }
  function mesV(l, largo) { return M.mes(N - 1 + l.k, largo); }
  function tabLotes(x) {
    var mx = Math.max.apply(null, x.lotes.map(function (l) { return l.q; }).concat([1]));
    return '<div class="subt lot"><div class="st-r cab"><span>Lote</span><span>Vence</span><span>Se vende y se perder\u00eda</span><b>Hay</b><b>Se perder\u00eda</b></div>' + x.lotes.map(function (l, i) {
      return '<div class="st-r" style="animation-delay:' + i * 60 + 'ms"><span class="code">' + l.n + '</span><span>' + mesV(l, true) + '</span><span class="st-b"><i style="width:' + l.usa / mx * 100 + '%;background:var(--t-green)"></i><i style="width:' + l.pier / mx * 100 + '%;background:var(--t-violet)"></i></span><b>' + M.num(l.q) + '</b><b class="' + (l.pier ? 'al' : 'muted') + '">' + M.num(l.pier) + '</b></div>';
    }).join('') + '</div><div class="pie-g">Sale primero lo que vence primero. ' + (x.perd ? 'Al ritmo previsto, ' + M.num(x.perd) + ' se vencer\u00edan antes de venderse: ' + M.money(x.perd * x.costo) + '. No cuentan como disponibles.' : 'Al ritmo previsto, todo se vende antes de vencer.') + '</div>';
  }

  /* =============== LOS TRES MODELOS =============== */
  var n0 = function (v) { return M.num(v, 0); };
  var ALC = function (x) { return ['Alcanza para', x.cob > 365 ? 'M\u00e1s de 1' : M.num(x.cob), x.cob > 365 ? 'a\u00f1o' : 'd\u00edas']; };
  var nuevos = [
    { id: 'rop', k: 'inv', tipo: 'Inventario de ropa', nombre: 'Almacenes de ropa', desc: 'Qu\u00e9 reponer por talla y qu\u00e9 rebajar antes de que pase la temporada.', tone: 'rose', uno: 'art\u00edculo', varios: 'art\u00edculos', grupoL: 'L\u00ednea', mide: 'Prendas vendidas', uni: 'und', fmt: n0, total: true, items: rop, fuente: 'Ventas de almacenes', regs: 6230900, freq: 'Todos los d\u00edas, 6:10 a. m.', ultima: '10 dic 2026',
      fin: finRopa, rosaL: 'Art\u00edculos por reponer ya',
      marca: function (x) { return x.nueva ? ' <span class="pill t-blue" title="Lleva menos de 2 a\u00f1os: hay menos historia para aprender">Colecci\u00f3n nueva</span>' : ''; },
      cols: function () { return [{ k: 'tl', l: 'Tallas', v: function (x) { return x.faltan.length ? 'Faltan ' + x.faltan.length : 'Completas'; }, sk: function (x) { return -x.faltan.length; }, t: barTallas }, { k: 'vend', l: 'Se ha vendido', num: 1, ref: 'vendido_pct', f: function (v) { return M.num(v) + '%'; }, d: 'De lo que hubo en el \u00faltimo a\u00f1o, cu\u00e1nto se vendi\u00f3', v: function (x) { return x.vend; }, t: function (x) { return M.num(x.vend) + '%'; } }]; },
      meters: function (x) { return [['Tallas que faltan', x.faltan.length ? (x.faltan.length === x.tl.length ? (x.tl.length > 1 ? 'Todas' : '\u00danica') : x.faltan.slice(0, 3).join(', ')) : 'Ninguna', ''], ALC(x), x.sobra ? ['Para rebajar', M.num(x.sobra), 'und'] : ['Se ha vendido', M.num(x.vend) + '%', ''], ['Compra sugerida', M.num(x.sug), 'und']]; },
      chips: function (x) { return [['tag', 'Color ' + x.color.toLowerCase()]]; },
      tab: ['tallas', 'columns', 'Tallas', tabTallas],
      pasos: function (x, ps) { ps[ps.length - 1][2] = x.sug ? 'Sumando lo que le falta a cada talla' : 'Todas las tallas alcanzan'; },
      libro: function (m, w) {
        var t = {}; m.items.forEach(function (x) { x.tl.forEach(function (q) { if (q.t !== '\u00danica' && q.sug) { t[q.t] = (t[q.t] || 0) + q.sug; } }); });
        var ks = Object.keys(t).sort(function (a, b) { return t[b] - t[a]; }).slice(0, 7), re = mayores(m, function (x) { return x.sobra; });
        return w('Tallas que m\u00e1s faltan', ks.length ? M.barras(ks.map(function (k) { return { l: 'Talla ' + k, v: t[k], t: M.num(t[k]) + ' und' }; })) : vacio('No falta ninguna talla.'), 2) + w('Para rebajar antes de que pase la temporada', re.length ? M.barras(re.map(function (x) { return { l: x.name, v: x.sobra, t: M.num(x.sobra) + ' und', color: 'var(--t-violet)' }; })) : vacio('Nada se est\u00e1 quedando.'), 2, 'Lo que sobra despu\u00e9s de vender 4 meses.');
      },
      reg: { cab: ['Fecha', 'Art\u00edculo', 'Talla', 'Color', 'Cantidad', 'Almac\u00e9n', 'Precio', 'Costo', 'Proveedor'], num: [4, 6, 7], fila: function (x, i) { return ['<span class="code">' + x.code + '</span> ' + h(x.name), x.tal[(i * 3) % x.tal.length][0], COLOR[i % 5], 1 + i % 3, TIENDA[i % 3], M.money(x.costo * 1.9), M.money(x.costo), x.prov]; } },
      campos: [['Fecha', 'fecha_venta'], ['Art\u00edculo', 'referencia'], ['Talla', 'talla'], ['Color', 'color'], ['Cantidad', 'cantidad'], ['Almac\u00e9n', 'punto_venta']],
      reglas: [['Reponer ya', 'rose', 'Lo disponible no alcanza hasta que llegue el pedido'], ['Faltan tallas', 'amber', 'El total alcanza, pero se agota al menos una talla'], ['Rebajar', 'violet', 'Hay para m\u00e1s de 150 d\u00edas y puede pasar la temporada']] },

    { id: 'fer', k: 'inv', tipo: 'Inventario de ferreter\u00eda', nombre: 'Ferreter\u00eda y construcci\u00f3n', desc: 'Cu\u00e1ntas cajas o bultos pedir y qu\u00e9 dinero est\u00e1 quieto en la bodega.', tone: 'amber', uno: 'producto', varios: 'productos', grupoL: 'Familia', mide: 'Unidades vendidas', uni: 'und', fmt: n0, total: true, items: fer, fuente: 'Ventas de ferreter\u00eda', regs: 3104220, freq: 'Cada jueves, 4:50 a. m.', ultima: '10 dic 2026',
      fin: finFer, rosaL: 'Productos por comprar ya',
      duda: { pill: 'Venta grande', tip: ' tuvo una venta muy grande. \u00bfSe repite o fue una sola obra?', uno: 'Un producto tiene una venta muy grande', varios: ' productos tienen una venta muy grande', aviso: ' que puede da\u00f1ar el pron\u00f3stico. \u00bfSe repite, o fue una sola obra?', titulo: 'Ventas muy grandes', p: 'Si fue una sola obra, ese mes se lleva a lo normal y el pron\u00f3stico deja de esperar otra igual.', no: 'Se repite', si: 'Fue una sola obra' },
      sugT: function (x) { return '<b>' + plu(x.paq, x.emp) + '</b>' + (x.empQ > 1 ? ' <span class="muted">' + M.num(x.sug) + '</span>' : ''); },
      cols: function () { return [{ k: 'din', l: 'Dinero en bodega', num: 1, ref: 'dinero_bodega', ag: 'sum', f: mill, v: function (x) { return x.din; }, t: function (x) { return x.quieto ? '<b>' + mill(x.din) + '</b>' : mill(x.din); } }, { k: 'pr', l: 'Punto de pedido', num: 1, ref: 'punto_pedido', v: function (x) { return x.pr; }, t: function (x) { return M.num(x.pr); } }]; },
      meters: function (x) { return [x.quieto ? ['Sin vender hace', '9', 'meses'] : ['Pr\u00f3xima venta', x.prox <= 1 ? 'Hoy o ma\u00f1ana' : 'En ' + x.prox, x.prox <= 1 ? '' : 'd\u00edas'], ALC(x), ['Dinero en bodega', mill(x.din), ''], ['Compra sugerida', x.paq ? M.num(x.paq) : '0', x.paq ? plu(x.paq, x.emp).split(' ')[1] : '']]; },
      chips: function (x) { return x.empQ > 1 ? [['box', 'Se compra por ' + x.emp + ' de ' + M.num(x.empQ)]] : []; },
      pasos: function (x, ps) { if (x.quieto) { ps[ps.length - 1][2] = 'Lleva 9 meses sin venderse: no se sugiere comprar'; } else if (x.paq && x.empQ > 1) { ps[ps.length - 1] = ['Compra sugerida', M.num(x.sinRed) + ' und', 'Para llegar al punto de pedido y cubrir un mes m\u00e1s']; ps.push(['Redondeada al empaque', plu(x.paq, x.emp), M.num(x.sug) + ' und, de a ' + M.num(x.empQ) + ' por ' + x.emp]); } },
      top: ['Lo que m\u00e1s costar\u00eda comprar', function (x) { return x.sug * x.costo; }, function (x) { return mill(x.sug * x.costo); }],
      libro: function (m, w) {
        var qs = mayores(m, function (x) { return x.quieto ? x.din : 0; }), g = {}; m.items.forEach(function (x) { g[x.grupo] = (g[x.grupo] || 0) + x.din; });
        return w('Dinero quieto: lo que no se mueve', M.barras(qs.map(function (x) { return { l: x.name, v: x.din, t: mill(x.din), color: 'var(--t-slate)' }; })), 2, 'Llevan 9 meses o m\u00e1s sin una venta.') + w('Dinero en bodega por familia', M.barras(Object.keys(g).sort(function (a, b) { return g[b] - g[a]; }).map(function (k) { return { l: k, v: g[k], t: mill(g[k]) }; })), 2);
      },
      reg: { cab: ['Fecha', 'Producto', 'Cantidad', 'Qui\u00e9n compr\u00f3', 'Precio', 'Costo', 'Proveedor', 'Empaque'], num: [2, 4, 5], fila: function (x, i, q) { return ['<span class="code">' + x.code + '</span> ' + h(x.name), M.num(x.quieto ? 1 : q), ['Mostrador', 'Constructora Altavista', 'Maestro de obra', 'Mostrador', 'Conjunto Los Robles'][i % 5], M.money(Math.round(x.costo * 1.32)), M.money(x.costo), x.prov, x.empQ > 1 ? x.emp + ' de ' + M.num(x.empQ) : 'unidad']; } },
      campos: [['Fecha', 'fecha_factura'], ['Producto', 'cod_producto'], ['Cantidad', 'cantidad'], ['Cliente', 'tercero'], ['Empaque', 'und_compra'], ['Unidades por empaque', 'factor']],
      reglas: [['Comprar ya', 'rose', 'Lo disponible no alcanza hasta que llegue el pedido'], ['Pedir pronto', 'amber', 'Lo disponible est\u00e1 por debajo del punto de pedido'], ['Sin movimiento', 'slate', 'Lleva 6 meses o m\u00e1s sin una venta']] },

    { id: 'med', k: 'inv', sinAbc: true, tipo: 'Inventario de medicamentos', nombre: 'Farmacia y droguer\u00eda', desc: 'Qu\u00e9 pedir sin que falte lo vital y qu\u00e9 se vencer\u00eda antes de venderse.', tone: 'violet', uno: 'medicamento', varios: 'medicamentos', grupoL: 'Grupo', mide: 'Unidades entregadas', uni: 'und', fmt: n0, total: true, items: med, fuente: 'Entregas de farmacia', regs: 2487600, freq: 'Todos los d\u00edas, 5:40 a. m.', ultima: '10 dic 2026',
      fin: finMed, rosaL: 'Medicamentos por comprar ya',
      cols: function () { return [{ k: 'ven', l: 'Vence primero', v: function (x) { return x.vence ? mesV(x.vence, true) : 'Sin lotes'; }, sk: function (x) { return x.vence ? x.vence.k : 99; }, t: function (x) { return x.vence ? mesV(x.vence) : '<span class="muted">Sin lotes</span>'; } }, { k: 'perd', l: 'Se vencer\u00edan', num: 1, ref: 'se_venceria', ag: 'sum', v: function (x) { return x.perd; }, t: function (x) { return x.perd ? '<b>' + M.num(x.perd) + '</b>' : '<span class="muted">0</span>'; } }]; },
      meters: function (x) { return [ALC(x), ['Vence primero', x.vence ? mesV(x.vence) : 'Sin lotes', ''], ['Se vencer\u00edan', M.num(x.perd), 'und'], ['Compra sugerida', M.num(x.sug), 'und']]; },
      chips: function (x) { return x.frio ? [['thermo', 'Cadena de fr\u00edo']] : []; },
      tab: ['lotes', 'calendar', 'Lotes', tabLotes],
      pasos: function (x, ps) { var u = ps.length - 1; ps[u][2] = x.sug ? 'Para llegar al punto de pedido y cubrir un mes m\u00e1s' : 'Lo que sirve supera el punto de pedido'; if (x.perd) { ps.splice(u, 0, ['Se vencer\u00edan antes de venderse', M.num(x.perd) + ' und', 'No cuentan: quedan ' + M.num(x.util) + ' que s\u00ed sirven']); } },
      top: ['Lo que m\u00e1s costar\u00eda comprar', function (x) { return x.sug * x.costo; }, function (x) { return mill(x.sug * x.costo); }],
      libro: function (m, w) {
        var ps = mayores(m, function (x) { return x.perd * x.costo; }), t = [0, 0, 0, 0]; m.items.forEach(function (x) { x.lotes.forEach(function (l) { t[l.k <= 3 ? 0 : l.k <= 6 ? 1 : l.k <= 12 ? 2 : 3] += l.q * x.costo; }); });
        return w('Lo que se vencer\u00eda sin venderse', ps.length ? M.barras(ps.map(function (x) { return { l: x.name, v: x.perd * x.costo, t: mill(x.perd * x.costo), color: 'var(--t-violet)' }; })) : vacio('Todo se vende antes de vencer.'), 2, 'Se puede trasladar, devolver al proveedor o entregar primero.') + w('Cu\u00e1ndo vence lo que hay en bodega', M.barras([['En 3 meses o menos', 0, 'rose'], ['De 4 a 6 meses', 1, 'amber'], ['De 7 a 12 meses', 2, 'blue'], ['M\u00e1s de 1 a\u00f1o', 3, 'green']].map(function (r) { return { l: r[0], v: t[r[1]], t: mill(t[r[1]]), color: 'var(--t-' + r[2] + ')' }; })), 2);
      },
      reg: { cab: ['Fecha', 'Medicamento', 'Lote', 'Vence', 'Cantidad', 'Servicio', 'Costo', 'Proveedor'], num: [4, 6], fila: function (x, i, q) { var l = x.lotes[i % x.lotes.length]; return ['<span class="code">' + x.code + '</span> ' + h(x.name), l.n, mesV(l), M.num(q), ['Urgencias', 'Hospitalizaci\u00f3n', 'Consulta externa', 'Mostrador'][i % 4], M.money(x.costo), x.prov]; }, pie: 'Sin datos de pacientes: solo cantidades por servicio' },
      campos: [['Fecha', 'fecha_entrega'], ['Medicamento', 'cod_medicamento'], ['Cantidad', 'cantidad'], ['Lote', 'lote'], ['Vencimiento', 'fecha_vence'], ['Importancia', 'clase_ven']],
      reglas: [['Comprar ya', 'rose', 'Lo que sirve no alcanza hasta que llegue el pedido'], ['Pedir pronto', 'amber', 'Lo que sirve est\u00e1 por debajo del punto de pedido'], ['Por vencer', 'violet', 'Parte de un lote se vencer\u00eda antes de venderse']] }
  ];
  M.VEN = VEN;
  M.imp = function (x) { return VEN[x.abc] || 'Importancia ' + x.abc; };
  M.MODELOS.splice.apply(M.MODELOS, [1, 0].concat(nuevos));
  nuevos.forEach(function (m) { m.metodos = M.TODOS.slice(); m.anios = 5; m.oculto = 12; m.calculado = true; M.recalc(m); });

  M.CORRIDAS.unshift(
    ['C-0151', 'rop', '10 dic 2026, 6:10 a. m.', 'Programada', '3 min 20 s', 'ok', 'Completa'],
    ['C-0150', 'med', '10 dic 2026, 5:40 a. m.', 'Programada', '2 min 5 s', 'av', 'Completa con 1 aviso'],
    ['C-0149', 'fer', '10 dic 2026, 4:50 a. m.', 'Programada', '4 min 11 s', 'av', 'Completa con 2 avisos']);
  M.HIST.splice(1, 0,
    { n: 'Ventas de almacenes', m: 'rop', r: 6230900, peso: '1,4 GB', hoy: 4870, desde: 'dic 2020' },
    { n: 'Ventas de ferreter\u00eda', m: 'fer', r: 3104220, peso: '720 MB', hoy: 2215, desde: 'dic 2020' },
    { n: 'Entregas de farmacia', m: 'med', r: 2487600, peso: '590 MB', hoy: 1940, desde: 'dic 2020' });

  /* ---------------- Ilustraciones ---------------- */
  var prenda = function (x, cls, kl) { return '<g class="' + cls + '"><path class="stk" d="M' + x + ' 30v8"/><path class="' + kl + '" d="M' + (x - 10) + ' 42h6q4 6 8 0h6l14 10-7 14-7-4v46h-20v-46l-7 4-7-14z"/></g>'; };
  M.ART.rop = '<ellipse class="shadow" cx="120" cy="166" rx="96" ry="7"/><path class="stk" d="M34 164V30M206 164V30M22 30h196M22 164h24M194 164h24"/>' + prenda(70, 'perch', 'accb') + prenda(120, 'perch p2', 'bdy2') + prenda(170, 'perch p3', 'accb') + '<g class="perch p2"><path class="fine" d="M134 66l10 12"/><rect class="bdy" x="138" y="78" width="26" height="16" rx="4"/><path class="stk" d="M144 86h14" style="stroke:var(--acc)"/></g>';
  M.ART.fer = '<ellipse class="shadow" cx="120" cy="166" rx="100" ry="7"/><rect class="bdy2" x="112" y="136" width="104" height="26" rx="4"/><path class="fine" d="M122 149h30M166 149h38"/><g class="clavo"><path class="stk" d="M146 112v24M138 112h16"/></g>' +
    '<g class="golpe"><path class="stk" d="M150 92h62" style="stroke-width:7;stroke:var(--acc)"/><rect class="bdy" x="134" y="74" width="20" height="36" rx="4"/></g>' +
    '<rect class="bdy" x="26" y="98" width="62" height="64" rx="6"/><path class="stk" d="M26 100q31-44 62 0"/><rect class="accb" x="26" y="118" width="62" height="26"/><g class="spin" style="--spd:6s"><path class="accb" d="M57 22l19 11v22L57 66 38 55V33z"/><circle class="bdy" cx="57" cy="44" r="9"/></g>';
  M.ART.med = '<ellipse class="shadow" cx="120" cy="166" rx="96" ry="7"/><rect class="bdy" x="38" y="58" width="76" height="104" rx="12"/><rect class="bdy2" x="46" y="34" width="60" height="26" rx="6"/><path class="fine" d="M58 40v14M70 40v14M82 40v14M94 40v14"/><rect class="accb" x="38" y="86" width="76" height="50"/><path class="stk" d="M76 97v28M62 111h28" style="stroke:var(--acc);stroke-width:7"/>' +
    '<g class="pildora"><rect class="bdy" x="140" y="52" width="66" height="28" rx="14"/><path class="accb" d="M173 52h19a14 14 0 0 1 0 28h-19z"/></g><rect class="bdy2" x="138" y="104" width="76" height="58" rx="8"/><g class="blis"><circle class="accb" cx="156" cy="121" r="7"/><circle class="accb" cx="176" cy="121" r="7"/><circle class="accb" cx="196" cy="121" r="7"/><circle class="accb" cx="156" cy="145" r="7"/><circle class="accb" cx="176" cy="145" r="7"/><circle class="accb" cx="196" cy="145" r="7"/></g>';
})();
