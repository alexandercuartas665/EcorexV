/* =====================================================================
   MAQUETA Pronosticos - ASISTENTE para crear o configurar un modelo
   (mismo asistente de Mantenimientos: pasos a la izquierda, vista previa).
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;
  var A = null;
  var PAS = [['Qu\u00e9 predecir', 'tipo'], ['Los datos', 'fuente'], ['Los m\u00e9todos', 'met'], ['Simulaci\u00f3n a ciegas', 'sim'], ['Cu\u00e1ndo avisar', 'reg']];
  var CAMPOS = { inv: [['Fecha', 'fecha_venta'], ['Art\u00edculo', 'cod_producto'], ['Cantidad', 'cantidad'], ['Bodega', 'bodega'], ['Costo', 'costo_unitario'], ['Proveedor', 'proveedor']], pre: [['Fecha', 'fecha'], ['Rubro', 'cuenta'], ['Valor', 'valor_neto'], ['Centro de costo', 'centro']], red: [['Fecha', 'publicado_el'], ['Formato', 'tipo'], ['Alcance', 'personas'], ['Red', 'canal']], pro: [['Fecha', 'fecha_orden'], ['Producto', 'cod_producto'], ['Cantidad', 'cant_producida'], ['L\u00ednea', 'maquina']] };
  var REG = { inv: [['Comprar ya', 'rose', 'Lo disponible no alcanza hasta que llegue el pedido'], ['Pedir pronto', 'amber', 'Lo disponible est\u00e1 por debajo del punto de pedido'], ['Sobra', 'blue', 'Hay para m\u00e1s de 180 d\u00edas']], pre: [['Se pasa', 'rose', 'El gasto previsto supera lo aprobado en m\u00e1s de 8%'], ['Vigilar', 'amber', 'La diferencia est\u00e1 entre 3% y 8%']], red: [['Cayendo', 'rose', 'El alcance del pr\u00f3ximo a\u00f1o baja m\u00e1s de 5%'], ['Creciendo', 'green', 'El alcance del pr\u00f3ximo a\u00f1o sube m\u00e1s de 8%']], pro: [['No alcanza', 'rose', 'La demanda supera la capacidad del mes'], ['Al l\u00edmite', 'amber', 'Se usar\u00eda m\u00e1s del 85% de la capacidad']] };

  function previa() {
    var t = M.modelo(A.tipo);
    return M.art(A.tipo, t.tone) + '<div class="t">' + h(A.nombre || t.tipo) + '</div><div class="s">' + A.met.length + ' m\u00e9todos, aprende de ' + A.anios + ' a\u00f1os</div>';
  }
  function pasoHtml() {
    var t = M.modelo(A.tipo);
    if (A.paso === 0) {
      return (A.ia ? '<div class="note blue" style="margin-bottom:14px">' + I('sparkles') + '<span>La IA llen\u00f3 los cinco pasos. Rev\u00edsalos y cambia lo que quieras.</span></div>' : '') + '<h4>\u00bfQu\u00e9 quieres predecir?</h4><p class="hint">Elige el tipo. Trae su tabla, sus avisos y sus c\u00e1lculos listos para ajustar.</p><div class="grp-tiles">' + M.MODELOS.map(function (m) { return '<div class="gtile ' + (A.tipo === m.id ? 'on' : '') + '" data-act="wzTipo" data-k="' + m.id + '"><div class="ill">' + M.art(m.id, m.tone) + '</div><div class="t">' + m.tipo + '</div><div class="s">' + m.desc + '</div></div>'; }).join('') + '</div><div class="fgrid" style="margin-top:18px"><div class="fld w6"><label>Nombre del modelo</label><input class="in" id="wz-nom" data-on="input:wzNom" value="' + h(A.nombre) + '" placeholder="Por ejemplo: Repuestos de la bodega norte"></div></div>';
    }
    if (A.paso === 1) {
      return '<h4>\u00bfDe d\u00f3nde salen los datos?</h4><p class="hint">Un Hist\u00f3rico guarda millones de registros y ya trae res\u00famenes por mes.</p><div class="cli-list" style="margin:0 0 18px">' + M.HIST.map(function (x) { return '<div class="cli ' + (A.fuente === x.n ? 'on' : '') + '" data-act="wzFte" data-k="' + h(x.n) + '"><span class="module-icon">' + I('db') + '</span><div><div class="t">' + x.n + '</div><div class="s">' + M.num(x.r) + ' registros</div></div></div>'; }).join('') + '</div><div class="form-sec"><div class="form-sec-h"><h5>Qu\u00e9 es cada columna</h5></div><div class="mapa">' + (t.campos || CAMPOS[A.tipo]).map(function (c) { return '<div><b>' + c[0] + '</b>' + I('chevl', 14) + '<select class="in"><option>' + c[1] + '</option></select><span class="pill t-green">' + I('check', 12) + 'Reconocida</span></div>'; }).join('') + '</div></div>';
    }
    if (A.paso === 2) {
      return '<h4>\u00bfCon qu\u00e9 m\u00e9todos?</h4><p class="hint">Corren todos los que marques y cada ' + t.uno + ' mezcla los 3 que menos se equivoquen.</p><div class="wz-fb"><button class="btn btn-sm" data-act="wzTodos">Marcar los ' + M.METODOS.length + '</button><button class="btn btn-sm" data-act="wzPocos">Solo los 5 que m\u00e1s se usan</button></div>' + M.FAMILIAS.map(function (fa) { return '<h5 class="wz-fam">' + fa[0] + ' <span class="muted">' + fa[1] + '</span></h5><div class="wz-met">' + fa[2].map(M.met).map(function (q) { var on = A.met.indexOf(q.id) >= 0; return '<button class="wm ' + (on ? 'on' : '') + '" data-act="wzMet" data-k="' + q.id + '"><i style="background:' + M.bg(q.id) + '"></i><div><b>' + q.nombre + '</b><span>' + q.sirve + '</span></div><em>' + (on ? I('check', 14) : '') + '</em></button>'; }).join('') + '</div>'; }).join('') + '<h5 class="wz-fam">Para m\u00e1s adelante</h5><p class="hint">' + M.FUTUROS.map(function (q) { return q.nombre; }).join(', ') + '.</p>';
    }
    if (A.paso === 3) {
      var tot = A.anios * 12 + A.oc;
      return '<h4>\u00bfC\u00f3mo ponerlo a prueba?</h4><p class="hint">Se esconde el \u00faltimo tramo, cada m\u00e9todo lo adivina y se compara con lo que de verdad pas\u00f3.</p><div class="linea"><div class="li-a" style="flex:' + A.anios * 12 + '"><b>Aprende con esto</b><span>' + A.anios + ' a\u00f1os</span></div><div class="li-o" style="flex:' + A.oc + '"><b>' + I('eye', 13) + ' Oculto</b><span>' + (A.oc === 12 ? '1 a\u00f1o' : A.oc + ' meses') + '</span></div></div><div class="pie-g" style="display:flex;justify-content:space-between"><span>' + M.mes(Math.max(0, M.N - tot), true) + '</span><span>' + M.mes(M.N - 1, true) + '</span></div><div class="fgrid" style="margin-top:20px"><div class="fld w3"><label>A\u00f1os para aprender</label><input type="range" min="1" max="5" value="' + A.anios + '" data-on="input:wzAn"></div><div class="fld w3"><label>Meses que se esconden</label><input type="range" min="3" max="24" step="3" value="' + A.oc + '" data-on="input:wzOc"></div></div>';
    }
    return '<h4>\u00bfCu\u00e1ndo avisar?</h4><p class="hint">Estas reglas ponen el color de cada ' + t.uno + '. La compra o el cambio siempre lo aprueba una persona. ' + M.EJ + '</p><div class="regs">' + (t.reglas || REG[A.tipo]).map(function (r) { return '<div class="reg"><span class="pill t-' + r[1] + '"><i class="d"></i>' + r[0] + '</span><span>' + r[2] + '</span><label class="switch"><input type="checkbox" checked><span></span></label></div>'; }).join('') + '</div><div class="fgrid" style="margin-top:18px"><div class="fld w3"><label>Se calcula</label><select class="in"><option>' + t.freq + '</option><option>Solo cuando yo lo pida</option></select></div><div class="fld w3"><label>Avisar a</label><select class="in"><option>Usuario demo</option><option>Nadie</option></select></div></div>';
  }
  function pinta() {
    var t = M.modelo(A.tipo), sub = [t.tipo, A.paso > 1 || A.ed ? A.fuente : '', A.paso > 2 || A.ed ? A.met.length + ' elegidos' : '', A.paso > 3 || A.ed ? A.anios + ' a\u00f1os y ' + A.oc + ' meses' : '', ''];
    var pm = A.bg.querySelector('.wz-main'), sc = pm ? pm.scrollTop : 0, pp = A._p; A._p = A.paso;
    A.bg.querySelector('.wz').innerHTML = '<aside class="wz-aside">' + PAS.map(function (p, i) { return '<div class="wz-step ' + (i === A.paso ? 'on' : i < A.paso || A.ed ? 'done' : '') + '" ' + (i < A.paso || A.ed ? 'data-act="wzIr" data-i="' + i + '"' : '') + '><span class="n">' + (i < A.paso ? I('check', 14) : i + 1) + '</span><span>' + p[0] + (i < A.paso || A.ed ? '<small>' + h(sub[i]) + '</small>' : '') + '</span></div>'; }).join('') + '<div class="wz-preview">' + previa() + '</div></aside><div class="wz-main">' + pasoHtml() + '</div>';
    if (pp === A.paso) { A.bg.querySelector('.wz-main').scrollTop = sc; }
    A.bg.querySelector('.modal-foot').innerHTML = (A.paso ? '<button class="btn" data-act="wzAtras">Atr\u00e1s</button>' : '') + '<span class="sp"></span>' + (A.ed || A.paso === 4 ? '<button class="btn btn-primary" data-act="wzFin">' + I('bolt') + (A.ed ? 'Guardar y calcular' : 'Crear y calcular') + '</button>' : '') + (A.paso < 4 ? '<button class="btn ' + (A.ed ? '' : 'btn-primary') + '" data-act="wzSig">Siguiente</button>' : '');
  }
  function abre(o) {
    A = o; A.bg = M.modal('<div class="modal-head"><div><h3>' + (A.ed ? 'Configurar ' + h(A.nombre) : 'Nuevo modelo') + '</h3></div><button class="modal-x" data-act="closeModal">\u00d7</button></div><div class="wz" style="flex:1;min-height:0;overflow:hidden"></div><div class="modal-foot"></div>', 'md ancho'); pinta();
  }
  M.abreAsistente = abre;
  ACT.nuevo = function () { abre({ paso: 0, tipo: 'inv', nombre: '', fuente: M.HIST.length ? M.HIST[0].n : '', met: M.METODOS.map(function (q) { return q.id; }), anios: 5, oc: 12 }); };
  ACT.configurar = function () { var m = M.mod(); abre({ ed: m, paso: 2, tipo: m.id, nombre: m.nombre, fuente: m.fuente, met: m.metodos.slice(), anios: m.anios, oc: m.oculto }); };
  ACT.wzIr = function (el) { A.paso = +el.getAttribute('data-i'); pinta(); };
  ACT.wzSig = function () { A.paso++; pinta(); }; ACT.wzAtras = function () { A.paso--; pinta(); };
  ACT.wzTipo = function (el) { if (A.ed) { M.toast('El tipo no se cambia en un modelo que ya existe'); return; } A.tipo = el.getAttribute('data-k'); A.fuente = M.NUEVA && M.HIST.length ? M.HIST[0].n : M.modelo(A.tipo).fuente; pinta(); };
  ACT.wzFte = function (el) { A.fuente = el.getAttribute('data-k'); pinta(); };
  ACT.wzMet = function (el) { var k = el.getAttribute('data-k'), i = A.met.indexOf(k); if (i >= 0) { if (A.met.length < 3) { M.toast('Deja al menos dos m\u00e9todos para poder comparar'); return; } A.met.splice(i, 1); } else { A.met.push(k); } A.met = M.METODOS.map(function (q) { return q.id; }).filter(function (q) { return A.met.indexOf(q) >= 0; }); pinta(); };
  ACT.wzTodos = function () { A.met = M.METODOS.map(function (q) { return q.id; }); pinta(); };
  ACT.wzPocos = function () { var t = M.modelo(A.tipo), g = t.ganan; A.met = M.METODOS.map(function (q) { return q.id; }).sort(function (a, b) { return (g[b] || 0) - (g[a] || 0); }).slice(0, 5); A.met = M.METODOS.map(function (q) { return q.id; }).filter(function (q) { return A.met.indexOf(q) >= 0; }); pinta(); };
  ON.wzNom = function (el) { A.nombre = el.value; A.bg.querySelector('.wz-preview').innerHTML = previa(); };
  function rango(el, k) { A[k] = +el.value; var on = el.getAttribute('data-on'); pinta(); var n = A.bg.querySelector('[data-on="' + on + '"]'); if (n) { n.focus(); } }
  ON.wzAn = function (el) { A.anios = +el.value; linea(); }; ON.wzOc = function (el) { A.oc = +el.value; linea(); };
  function linea() { var a = A.bg.querySelector('.li-a'), o = A.bg.querySelector('.li-o'); a.style.flex = A.anios * 12; o.style.flex = A.oc; a.querySelector('span').textContent = A.anios + (A.anios === 1 ? ' a\u00f1o' : ' a\u00f1os'); o.querySelector('span').textContent = A.oc === 12 ? '1 a\u00f1o' : A.oc + ' meses'; A.bg.querySelector('.linea + .pie-g span').textContent = M.mes(Math.max(0, M.N - A.anios * 12 - A.oc), true); A.bg.querySelector('.wz-preview').innerHTML = previa(); }
  ACT.wzFin = function () {
    var m = A.ed || M.modelo(A.tipo); m.metodos = A.met.slice(); m.anios = A.anios; m.oculto = A.oc;
    if (M.NUEVA) { M.CREADOS = [m.id]; m.nombre = A.nombre || m.nombre; m.fuente = A.fuente; }
    else if (!A.ed && A.nombre) { M.toast('En la maqueta, el modelo nuevo usa los datos de ejemplo de ' + m.tipo); }
    M.resetCiegas(); M.closeModal(A.bg); if (M.RUN.on) { M.RUN.on = false; } M.ir(m.id, 'calculo'); ACT.correr();
  };
})();
