/* =====================================================================
   MAQUETA Pronosticos - FORMULAS de los campos calculados. Parte de la
   gramatica del producto (FormulaEngine, el de Conciliacion DIAN) y le suma
   lo que hoy no tiene: condiciones, textos, fechas y comparar con el total.
   Un campo vacio vale 0 y dividir por cero deja la celda vacia.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M;
  // minimo y maximo de valores, y la ayuda que se muestra
  var FUN = M.FUNCIONES = {
    SI: [3, 3, 'SI(condici\u00f3n, qu\u00e9 mostrar, si no)'], SEGUN: [3, 99, 'SEGUN(condici\u00f3n 1, qu\u00e9 mostrar, condici\u00f3n 2, qu\u00e9 mostrar, en los dem\u00e1s casos)'],
    Y: [1, 99, 'Y(condici\u00f3n, condici\u00f3n): se cumplen todas'], O: [1, 99, 'O(condici\u00f3n, condici\u00f3n): basta con una'], NO: [1, 1, 'NO(condici\u00f3n): lo contrario'],
    ENTRE: [3, 3, 'ENTRE(valor, desde, hasta)'], CONTIENE: [2, 2, 'CONTIENE({campo}, "texto")'], VACIO: [1, 1, 'VACIO({campo}): no tiene dato'],
    SUM: [1, 99, 'SUM(valor, valor): suma de varios'], MIN: [1, 99, 'MIN(valor, valor): el menor'], MAX: [1, 99, 'MAX(valor, valor): el mayor'], ABS: [1, 1, 'ABS(valor): sin el signo'], ROUND: [2, 2, 'ROUND(valor, decimales): redondear'],
    TOTAL: [1, 1, 'TOTAL({campo}): la suma de toda la columna'], PROMEDIO: [1, 1, 'PROMEDIO({campo}): el promedio de toda la columna'], PUESTO: [1, 1, 'PUESTO({campo}): 1 para el m\u00e1s alto, 2 para el siguiente'],
    HOY: [0, 0, 'HOY(): la fecha de hoy'], DIAS: [2, 2, 'DIAS(desde, hasta): d\u00edas entre dos fechas'], FECHA: [1, 1, 'FECHA("2026-12-31")']
  };
  var ALIAS = { IF: 'SI', IFS: 'SEGUN', AND: 'Y', OR: 'O', NOT: 'NO', SUMA: 'SUM', REDONDEAR: 'ROUND', TODAY: 'HOY', DATE: 'FECHA', AVG: 'PROMEDIO', RANK: 'PUESTO' };
  var DIV = { div: true }, cache = {}, LET = /[a-zA-Z\u00e1\u00e9\u00ed\u00f3\u00fa\u00f1\u00c1\u00c9\u00cd\u00d3\u00da\u00d1_]/;
  function llano(s) { return String(s == null ? '' : s).normalize('NFD').replace(/[\u0300-\u036f]/g, '').trim(); }
  function nomFun(s) { var n = llano(s).toUpperCase(); return ALIAS[n] || n; }

  function lee(txt) {
    var p = 0, refs = [];
    function falla(m, en) { throw { m: m, p: en == null ? p : en }; }
    function ws() { while (p < txt.length && /\s/.test(txt[p])) { p++; } }
    function palabra() { ws(); var q = p; while (q < txt.length && LET.test(txt[q])) { q++; } return txt.slice(p, q); }
    function une(op, sig) { var a = sig(), w; for (;;) { w = palabra(); if (!w || nomFun(w) !== op) { return a; } p += w.length; a = ['fn', op, [a, sig()]]; } }
    function expr() { return une('O', function () { return une('Y', comp); }); }
    function comp() {
      var a = suma(); ws(); var m = /^(<=|>=|<>|!=|==|[<>=\u2264\u2265\u2260])/.exec(txt.slice(p)); if (!m) { return a; }
      p += m[0].length; var b = suma(); ws(); if (/[<>=]/.test(txt[p] || '')) { falla('Solo se compara de a dos. Une las condiciones con Y'); }
      return [{ '!=': '<>', '==': '=', '\u2264': '<=', '\u2265': '>=', '\u2260': '<>' }[m[0]] || m[0], a, b];
    }
    function suma() { var a = term(), c; for (;;) { ws(); c = txt[p]; if (c !== '+' && c !== '-') { return a; } p++; a = [c, a, term()]; } }
    function term() { var a = factor(), c; for (;;) { ws(); c = txt[p]; if (c !== '*' && c !== '/') { return a; } p++; a = [c, a, factor()]; } }
    function factor() { ws(); if (txt[p] === '-') { p++; return ['neg', factor()]; } return prim(); }
    function prim() {
      ws(); if (p >= txt.length) { falla('Falta un valor al final de la f\u00f3rmula'); }
      var c = txt[p], ini = p, s, q;
      if (c === '(') { p++; q = expr(); ws(); if (txt[p] !== ')') { falla('Falta cerrar el par\u00e9ntesis'); } p++; return q; }
      if (c === '{') {
        q = txt.indexOf('}', p); if (q < 0) { falla('Falta cerrar la llave del campo'); }
        s = txt.slice(p + 1, q).trim(); if (!s) { falla('Hay un campo sin nombre'); }
        p = q + 1; if (refs.indexOf(s) < 0) { refs.push(s); } return ['ref', s];
      }
      if (c === '"' || c === '\u201c' || c === '\u201d') { q = p + 1; while (q < txt.length && !/["\u201c\u201d]/.test(txt[q])) { q++; } if (q >= txt.length) { falla('Faltan las comillas de cierre del texto'); } s = txt.slice(p + 1, q); p = q + 1; return ['txt', s]; }
      if (/[0-9.]/.test(c)) { while (p < txt.length && /[0-9.]/.test(txt[p])) { p++; } s = txt.slice(ini, p); if (!/^(\d+\.?\d*|\.\d+)$/.test(s)) { falla('"' + s + '" no es un n\u00famero v\u00e1lido: usa punto para los decimales', ini); } return +s; }
      if (LET.test(c)) {
        s = palabra(); p += s.length; var n = nomFun(s); ws();
        if (!FUN[n]) { falla(txt[p] === '(' ? 'No existe la funci\u00f3n "' + s + '"' : '"' + s + '" no se reconoce. Un campo va entre llaves y un texto entre comillas', ini); }
        if (txt[p] !== '(') { falla('Falta el par\u00e9ntesis de ' + n, ini); } p++;
        var a = []; ws();
        if (txt[p] === ')') { p++; } else { for (;;) { a.push(expr()); ws(); if (txt[p] === ',' || txt[p] === ';') { p++; continue; } if (txt[p] === ')') { p++; break; } falla(p >= txt.length ? 'Falta cerrar ' + n : 'Se esperaba una coma o un par\u00e9ntesis en ' + n); } }
        if (a.length < FUN[n][0] || a.length > FUN[n][1] || (n === 'SEGUN' && a.length % 2 === 0)) { falla((n === 'SEGUN' ? 'Falta decir qu\u00e9 mostrar en los dem\u00e1s casos: ' : 'Se escribe as\u00ed: ') + FUN[n][2], ini); }
        return ['fn', n, a];
      }
      falla('No se esperaba "' + c + '"');
    }
    var n = expr(); ws(); if (p < txt.length) { falla('Sobra "' + txt[p] + '"'); }
    return { n: n, refs: refs };
  }
  M.formula = function (txt) {
    txt = String(txt || ''); if (cache[txt]) { return cache[txt]; }
    var r;
    if (!txt.trim()) { r = { e: 'Escribe la f\u00f3rmula o toca un campo para empezar.', refs: [] }; }
    else { try { r = lee(txt); } catch (e) { if (!e.m) { throw e; } r = { e: e.m + ' (posici\u00f3n ' + (e.p + 1) + ').', refs: [] }; } }
    cache[txt] = r; return r;
  };

  /* Que sale de la formula: num, txt, si (se cumple o no) o fec. Lanza {m} si se mezclan */
  var NOM = { num: 'un n\u00famero', txt: 'un texto', si: 'una condici\u00f3n', fec: 'una fecha' };
  M.tipoDe = function tipo(n, tr) {
    function mal(m) { throw { m: m }; }
    function pide(x, t, donde) { var q = tipo(x, tr); if (q !== t) { mal(donde + ' necesita ' + NOM[t] + ', y ah\u00ed hay ' + NOM[q] + '.'); } }
    if (typeof n === 'number') { return 'num'; }
    if (n[0] === 'txt') { return 'txt'; }
    if (n[0] === 'ref') { return tr(n[1]) || 'num'; }
    if (n[0] === 'neg') { pide(n[1], 'num', 'El signo menos'); return 'num'; }
    if (n[0] === 'fn') {
      var f = n[1], a = n[2];
      if (f === 'SI' || f === 'SEGUN') {
        var t = null; for (var i = 0; i < a.length; i++) { if (i % 2 === 0 && i < a.length - 1) { pide(a[i], 'si', f); } else { var q = tipo(a[i], tr); if (t && q !== t) { mal('Todas las respuestas deben ser del mismo tipo: hay ' + NOM[t] + ' y ' + NOM[q] + '.'); } t = q; } } return t;
      }
      if (f === 'Y' || f === 'O' || f === 'NO') { a.forEach(function (x) { pide(x, 'si', f); }); return 'si'; }
      if (f === 'VACIO') { tipo(a[0], tr); return 'si'; }
      if (f === 'CONTIENE') { a.forEach(function (x) { pide(x, 'txt', f); }); return 'si'; }
      if (f === 'ENTRE') { var e = tipo(a[0], tr); if (e !== 'num' && e !== 'fec') { mal('ENTRE sirve con n\u00fameros o fechas.'); } pide(a[1], e, f); pide(a[2], e, f); return 'si'; }
      if (f === 'HOY') { return 'fec'; }
      if (f === 'FECHA') { if (a[0][0] !== 'txt' || !/^\d{4}-\d{2}-\d{2}$/.test(a[0][1])) { mal('La fecha se escribe as\u00ed: FECHA("2026-12-31").'); } return 'fec'; }
      if (f === 'DIAS') { a.forEach(function (x) { pide(x, 'fec', f); }); return 'num'; }
      if (f === 'TOTAL' || f === 'PROMEDIO' || f === 'PUESTO') { if (a[0][0] !== 'ref') { mal(f + ' se usa con un solo campo: ' + f + '({campo}).'); } }
      a.forEach(function (x) { pide(x, 'num', f); }); return 'num';
    }
    var A = tipo(n[1], tr), B = tipo(n[2], tr);
    if (/^[-+*\/]$/.test(n[0])) { if (A === 'fec' || B === 'fec') { mal('Para restar fechas usa DIAS(desde, hasta).'); } if (A !== 'num' || B !== 'num') { mal('No se puede calcular con ' + NOM[A !== 'num' ? A : B] + '.'); } return 'num'; }
    if (A !== B) { mal('Se est\u00e1 comparando ' + NOM[A] + ' con ' + NOM[B] + '.'); }
    if ((A === 'txt' || A === 'si') && n[0] !== '=' && n[0] !== '<>') { mal('Con ' + (A === 'txt' ? 'textos' : 'condiciones') + ' solo se usa = o <>.'); }
    return 'si';
  };

  function N(v) { return v == null || v === '' ? 0 : typeof v === 'number' ? v : M.aNum(v); }
  function ev(n, res) {
    if (typeof n === 'number') { return n; }
    if (n[0] === 'txt') { return n[1]; }
    if (n[0] === 'ref') { return res(n[1]); }
    if (n[0] === 'neg') { return -N(ev(n[1], res)); }
    if (n[0] === 'fn') { return fn(n[1], n[2], res); }
    var x = ev(n[1], res), y = ev(n[2], res), o = n[0];
    if (o === '+') { return N(x) + N(y); } if (o === '-') { return N(x) - N(y); } if (o === '*') { return N(x) * N(y); }
    if (o === '/') { if (N(y) === 0) { throw DIV; } return N(x) / N(y); }
    if (x instanceof Date || y instanceof Date) { if (!x || !y) { return o === '<>'; } x = x.getTime(); y = y.getTime(); }
    else if (typeof x === 'string' || typeof y === 'string') { x = llano(x).toLowerCase(); y = llano(y).toLowerCase(); }
    else if (typeof x === 'boolean' || typeof y === 'boolean') { x = !!x; y = !!y; }
    else { x = N(x); y = N(y); }
    return o === '=' ? x === y : o === '<>' ? x !== y : o === '<' ? x < y : o === '>' ? x > y : o === '<=' ? x <= y : x >= y;
  }
  function fn(f, a, res) {
    var i, v;
    // las condiciones solo calculan lo que hace falta: por eso SI({b} = 0, 0, {a} / {b}) no falla
    if (f === 'SI' || f === 'SEGUN') { for (i = 0; i + 1 < a.length; i += 2) { if (ev(a[i], res)) { return ev(a[i + 1], res); } } return ev(a[a.length - 1], res); }
    if (f === 'Y') { return a.every(function (x) { return ev(x, res); }); }
    if (f === 'O') { return a.some(function (x) { return ev(x, res); }); }
    if (f === 'TOTAL' || f === 'PROMEDIO' || f === 'PUESTO') {
      var t = res.todo(a[0][1]).filter(function (q) { return q != null; }); if (f === 'PUESTO') { v = N(res(a[0][1])); return 1 + t.filter(function (q) { return q > v; }).length; }
      var s = t.reduce(function (q, w) { return q + w; }, 0); if (f === 'TOTAL') { return s; } if (!t.length) { throw DIV; } return s / t.length;
    }
    v = a.map(function (x) { return ev(x, res); });
    if (f === 'NO') { return !v[0]; }
    if (f === 'VACIO') { return v[0] == null || v[0] === ''; }
    if (f === 'CONTIENE') { return llano(v[0]).toLowerCase().indexOf(llano(v[1]).toLowerCase()) >= 0; }
    if (f === 'ENTRE') { if (v[0] == null) { return false; } return +v[0] >= +v[1] && +v[0] <= +v[2]; }
    if (f === 'HOY') { return M.TODAY; }
    if (f === 'FECHA') { return M.parseIso(v[0]); }
    if (f === 'DIAS') { if (!v[0] || !v[1]) { throw DIV; } return M.diffDays(v[1], v[0]); }
    v = v.map(N);
    if (f === 'SUM') { return v.reduce(function (s, q) { return s + q; }, 0); }
    if (f === 'MIN') { return Math.min.apply(null, v); }
    if (f === 'MAX') { return Math.max.apply(null, v); }
    if (f === 'ABS') { return Math.abs(v[0]); }
    var k = Math.pow(10, Math.max(0, Math.min(10, Math.trunc(v[1])))); return Math.sign(v[0]) * Math.round(Math.abs(v[0]) * k + 1e-9) / k;
  }
  M.evalua = function (n, res) { try { var v = ev(n, res); return typeof v === 'number' && !isFinite(v) ? null : v === '' || v == null ? null : v; } catch (e) { if (e === DIV) { return null; } throw e; } };
  /* Texto escrito por una persona a numero: acepta 1.234,56 y 1234.56 */
  M.aNum = function (v) {
    if (typeof v === 'number') { return isFinite(v) ? v : 0; }
    var s = String(v == null ? '' : v); if (/^-?\d+(\.\d+)?$/.test(s)) { return +s; }
    s = s.replace(/[^0-9,.-]/g, ''); s = s.lastIndexOf(',') > s.lastIndexOf('.') ? s.replace(/\./g, '').replace(',', '.') : /^-?\d{1,3}(\.\d{3})+$/.test(s) ? s.replace(/\./g, '') : s.replace(/,/g, '');
    var n = parseFloat(s); return isFinite(n) ? n : 0;
  };
})();
