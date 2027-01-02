/* =====================================================================
   MAQUETA Precios de Transferencia - FORMULARIOS DE CAPTURA
   Catalogo oficial del requerimiento (nota 09, RF-FRM-01..15):
   F1 analisis funcional, F2 riesgos, F3 competencia y mercado,
   F4 financiamiento (10 bloques, art. 118-1), F5 PROPUESTA intangibles y
   servicios intragrupo, F6 grupo / maestro, MAT matriz de operaciones.
   Render dinamico con codigo estable por campo y mapa de destino al
   documento, validacion, autoguardado (%), envio con declaracion de
   veracidad, revision de la firma y portal del cliente.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON;
  var SI = 'S\u00ed', NO = 'No', NA = 'No aplica', SINO = [SI, NO], SINA = [SI, NO, NA];

  /* ---------------- Catalogo de riesgos del F2 (2.13): 40 riesgos en 7 familias ---------------- */
  var FAM = [
    ['MER', 'Mercado', ['Ca\u00edda de la demanda', 'Entrada de nuevos competidores', 'Presi\u00f3n de precios', 'Dependencia de pocos clientes', 'Cambios en las preferencias del consumidor', 'Sustituci\u00f3n tecnol\u00f3gica del producto']],
    ['OPE', 'Operativo', ['Interrupci\u00f3n de la producci\u00f3n', 'Fallas de calidad', 'Dependencia de proveedores del grupo', 'Capacidad instalada ociosa', 'P\u00e9rdida de personal clave', 'Fallas de los sistemas de informaci\u00f3n']],
    ['FIN', 'Financiero', ['Liquidez insuficiente', 'Costo de la financiaci\u00f3n', 'Concentraci\u00f3n de deuda con vinculados', 'Incumplimiento de covenants', 'Variaci\u00f3n de las tasas de inter\u00e9s', 'Deterioro de inversiones']],
    ['CAM', 'Cambiario', ['Compras en moneda extranjera', 'Ventas en moneda extranjera', 'Deuda en moneda extranjera sin cobertura', 'Conversi\u00f3n de estados financieros']],
    ['CRE', 'Cr\u00e9dito', ['Cartera de clientes vencida', 'Concentraci\u00f3n de la cartera', 'Contraparte vinculada', 'Garant\u00edas insuficientes', 'Anticipos a proveedores']],
    ['REG', 'Regulatorio y tributario', ['Cambios en la regulaci\u00f3n sectorial', 'Ajustes de precios de transferencia', 'Sanciones por documentaci\u00f3n', 'Aranceles y comercio exterior', 'Retenciones y doble tributaci\u00f3n']],
    ['INV', 'Inventario y producto', ['Obsolescencia de inventarios', 'P\u00e9rdida o merma', 'Garant\u00edas de producto', 'Responsabilidad por producto defectuoso', 'Retiro del mercado', 'Sobreinventario por pron\u00f3stico errado', 'Rotura de la cadena log\u00edstica', 'Propiedad intelectual del producto']]
  ];
  M.RIESGOS = []; FAM.forEach(function (f) { f[2].forEach(function (n, i) { M.RIESGOS.push({ id: f[0] + (i + 1), fam: f[0], famTxt: f[1], n: n }); }); });
  var CTRL = { Ninguno: 1, Parcial: 0.6, Fuerte: 0.3 };
  M.riesgoCalc = function (r) { var inh = (+r.prob || 0) * (+r.imp || 0), res = Math.round(inh * (CTRL[r.ctrl] || 1) * 10) / 10; return { inh: inh, res: res }; };
  /* Riesgos respondidos: marcado No, o marcado Si con probabilidad e impacto. El F2 solo esta completo con los 40. */
  M.riesgosResp = function (d) { var m = (d && d.matriz) || {}, n = 0; M.RIESGOS.forEach(function (r) { var x = m[r.id]; if (x && (x.aplica === NO || (x.aplica === SI && x.prob && x.imp))) { n++; } }); return n; };
  M.riesgosResumen = function (d) {
    var m = (d && d.matriz) || {}, n = 0, si = 0, sr = 0, porFam = {}, inc = 0;
    M.RIESGOS.forEach(function (r) { var x = m[r.id]; if (!x || x.aplica !== SI) { return; } if (!x.prob || !x.imp) { inc++; return; } var c = M.riesgoCalc(x); n++; si += c.inh; sr += c.res; porFam[r.famTxt] = (porFam[r.famTxt] || 0) + c.res; });
    var fam = Object.keys(porFam).sort(function (a, b) { return porFam[b] - porFam[a]; })[0] || '-';
    return { n: n, inh: n ? Math.round(si / n * 10) / 10 : 0, res: n ? Math.round(sr / n * 10) / 10 : 0, fam: fam, incompletos: inc };
  };

  /* ---------------- Ayudantes de definicion ---------------- */
  function C(s, k, l, t, o) { var c = { s: s, k: k, l: l, t: t, w: 3 }; Object.keys(o || {}).forEach(function (x) { c[x] = o[x]; }); return c; }
  var siP = function (d) { return d.prestamos === SI; }, siS = function (d) { return d.servicios === SI; }, siI = function (d) { return d.intangibles === SI; }, siG = function (d) { return d.grupo === SI; };
  function num(v) { return Number(String(v == null ? '' : v).replace(/\./g, '').replace(',', '.')) || 0; }
  /* Relacion deuda a patrimonio del art. 118-1 y tolerancia de las sumas de 100 %: opciones del ano (la relacion, la que conserva el encargo) */
  function rel118(e) { return e ? M.opcionEnc(e, 'Relacion118') : 2; }
  function tolSuma(e) { return Math.max(e ? M.opcion(e.ag, 'ToleranciaSuma') : 0, 0.001); }
  function noSuma(e, c, rows) { if (!c.sum100 || !(rows || []).length) { return null; } var s = sumCol(rows, c.sum100); return Math.abs(s - 100) <= tolSuma(e) ? null : 'Las participaciones suman ' + M.parNum(s) + ' %; deben sumar 100 % (RN-PT-46)'; }
  /* Formularios que no se pueden marcar No aplica (opcion del ano): el motivo, o null si se puede. El F6 solo lo piden el maestro y el pais por pais */
  M.formFijo = function (e, k) {
    if ((M.opcion(e.ag, 'FormulariosFijos') || []).indexOf(k) < 0) { return null; }
    var piden = ['DI', 'IL', 'IM', 'CBC'].filter(function (o) { return e.alcance && e.alcance[o] && (k !== 'F6' || o === 'IM' || o === 'CBC'); }).map(function (o) { return M.OBL_CORTO[o]; });
    return piden.length ? k + ' no se puede marcar No aplica: lo necesita ' + piden.join(', ') : null;
  };
  function ratio118(d) { var p = num(d.patrimonioLiq), q = num(d.deudaProm); return p > 0 ? Math.round(q / p * 100) / 100 : null; }
  /* Umbral del pais por pais: tope y UVT del ano (o la del ano anterior si la opcion del encargo lo pide) */
  function cbcBase(e) { var p = L.param(e.ag) || {}, ant = !!M.opcionEnc(e, 'CbcUvtAnterior'), pa = L.param(e.ag - 1), u = ant ? (pa ? pa.uvt : p.uvtA) : p.uvt; return { uvt: u || 49799, tope: p.topeCbc || 81000000, anio: ant ? e.ag - 1 : null }; }
  function umbralCbc(e) { var b = cbcBase(e); return b.tope * b.uvt; }

  /* Definicion de los formularios (en ECOREX viven en el DynamicFormRenderer, modulo 000131).
     s = seccion del requerimiento; el codigo estable es <form>.<s>.<campo>; dest = nodo del documento. */
  M.FORMS = {
    F1: { titulo: 'F1 \u00b7 An\u00e1lisis funcional', desc: 'Secciones 2.1 a 2.12: identificaci\u00f3n, negocio, funciones, activos, riesgos asumidos y reestructuraciones.', secs: { '2.1': 'Identificaci\u00f3n de la entidad', '2.2': 'Negocio y ventas', '2.4': 'Funciones y activos', '2.6': 'Riesgos asumidos (resumen)', '2.10': 'Reestructuraciones', '2.12': 'Operaciones con vinculados (resumen)' }, dest: { '2.1': '2.2', '2.2': '2.2', '2.4': '2.5', '2.6': '2.5', '2.10': '2.5' }, campos: [
      C('2.1', 'razon', 'Raz\u00f3n social', 'text', { req: true, pre: function (e) { return M.cliente(e.clienteId).nombre; } }),
      C('2.1', 'nit', 'NIT (sin DV)', 'nit', { req: true, w: 2, pre: function (e) { return M.cliente(e.clienteId).nit; } }),
      C('2.1', 'dv', 'DV', 'dv', { req: true, w: 1, pre: function (e) { return String(M.cliente(e.clienteId).dv); }, help: 'M\u00f3dulo 11 DIAN (RN-PT-30)' }),
      C('2.1', 'actividad', 'Actividad econ\u00f3mica principal', 'text', { req: true, pre: function (e) { return M.cliente(e.clienteId).actividad; } }),
      C('2.1', 'contacto', 'Correo del responsable', 'email', { req: true, pre: function (e) { return M.cliente(e.clienteId).contacto; } }),
      C('2.1', 'certExist', 'Certificado de existencia y representaci\u00f3n legal (adjunto)', 'file', { req: true, w: 6, help: 'RN-PT-34: la entidad analizada es la misma del certificado, del RUT y de los estados financieros' }),
      C('2.2', 'negocio', 'Descripci\u00f3n del negocio y evoluci\u00f3n de las ventas', 'textarea', { req: true, w: 6 }),
      C('2.2', 'ventasCiudad', 'Ventas por ciudad (%)', 'tabla', { w: 6, cols: [{ k: 'ciudad', l: 'Ciudad', t: 'text' }, { k: 'pct', l: '% de las ventas', t: 'pct' }], sum100: 'pct', help: 'Las participaciones deben sumar 100 % (RN-PT-46)' }),
      C('2.4', 'funciones', 'Funciones principales que realiza', 'textarea', { req: true, w: 6 }),
      C('2.4', 'activos', 'Activos relevantes (tangibles e intangibles)', 'textarea', { req: true, w: 6 }),
      C('2.6', 'riesgos', 'Riesgos que asume', 'multi', { ops: ['Mercado', 'Inventario', 'Cr\u00e9dito', 'Cambiario', 'Producto'], req: true, w: 6, help: 'El detalle, con probabilidad e impacto, se califica en el F2' }),
      C('2.10', 'reestr', '\u00bfHubo reestructuraciones en el a\u00f1o?', 'select', { ops: [NO, SI], req: true, w: 2 }),
      C('2.10', 'reestrDesc', 'Describa la reestructuraci\u00f3n', 'textarea', { req: true, w: 4, showIf: function (d) { return d.reestr === SI; }, vis: '\u00bfHubo reestructuraciones en el a\u00f1o? = S\u00ed' }),
      C('2.12', 'nVinc', 'N\u00famero de vinculados con operaciones', 'number', { req: true, est: function (e) { return String(e.vinculados.length); }, help: 'V3 lo compara con la matriz (RN-PT-49)' }),
      C('2.12', 'nOps', 'N\u00famero de operaciones', 'number', { req: true, est: function (e) { return String(e.operaciones.length); }, help: 'V3 lo compara con la matriz (RN-PT-49)' })
    ] },
    F2: { titulo: 'F2 \u00b7 Riesgos', desc: 'Secci\u00f3n 2.13: 40 riesgos en 7 familias; probabilidad por impacto, riesgo inherente y residual.', secs: { '13': 'Matriz de calificaci\u00f3n de riesgos' }, dest: { '13': '2.5' }, campos: [
      C('13', 'matriz', 'Responda cada riesgo: si aplica, probabilidad (1-5), impacto (1-5) y control; si no, marque "No"', 'matriz', { req: true, w: 6, help: 'Inherente = probabilidad \u00d7 impacto. Residual = inherente \u00d7 factor del control (Ninguno 1, Parcial 0,6, Fuerte 0,3). Un riesgo sin responder, o marcado "S\u00ed" sin probabilidad o impacto, no deja enviar.' }),
      C('13', 'resumen', 'Resumen de la calificaci\u00f3n', 'calc', { w: 6, calc: function (d) { var r = M.riesgosResumen(d), fr = M.RIESGOS.length - M.riesgosResp(d) - r.incompletos; return (r.n ? r.n + ' riesgo(s) aplican \u00b7 inherente promedio ' + M.num(r.inh, 1) + ' \u00b7 residual promedio ' + M.num(r.res, 1) + ' \u00b7 familia con mayor residual: ' + r.fam : 'Sin riesgos calificados') + (fr > 0 ? ' \u00b7 faltan ' + fr + ' por responder' : ''); } })
    ] },
    F3: { titulo: 'F3 \u00b7 Competencia y mercado', desc: 'Mercado, ciclo de vida, competidores, segmentos y factores que fijan el precio.', secs: { '3.1': 'Mercado', '3.2': 'Competidores', '3.3': 'Segmentos', '3.4': 'Factores del precio' }, dest: { '3.1': '2.2', '3.2': '2.2', '3.3': '2.2', '3.4': '2.2' }, campos: [
      C('3.1', 'mercado', 'Descripci\u00f3n del mercado en que compite', 'textarea', { req: true, w: 6 }),
      C('3.1', 'ciclo', 'Ciclo de vida del producto o servicio', 'select', { ops: ['Introducci\u00f3n', 'Crecimiento', 'Madurez', 'Declive'], req: true }),
      C('3.1', 'barreras', 'Barreras de entrada', 'textarea', { w: 3 }),
      C('3.2', 'competidores', 'Principales competidores', 'tabla', { w: 6, cols: [{ k: 'nombre', l: 'Competidor', t: 'text' }, { k: 'pais', l: 'Pa\u00eds', t: 'text' }, { k: 'pct', l: 'Participaci\u00f3n %', t: 'pct' }] }),
      C('3.2', 'participacion', 'Participaci\u00f3n de mercado propia (%)', 'pct', { req: true, w: 2 }),
      C('3.3', 'ventasSegmento', 'Ventas por segmento (%)', 'tabla', { req: true, w: 6, cols: [{ k: 'segmento', l: 'Segmento', t: 'text' }, { k: 'pct', l: '% de las ventas', t: 'pct' }], sum100: 'pct', help: 'Las participaciones deben sumar 100 % (RN-PT-46)' }),
      C('3.4', 'factoresPrecio', 'Qu\u00e9 determina el precio de venta', 'multi', { ops: ['Costo', 'Competencia', 'Regulaci\u00f3n', 'Marca', 'Volumen'], req: true, w: 6 })
    ] },
    F4: { titulo: 'F4 \u00b7 Financiamiento', desc: '10 bloques: pr\u00e9stamos con vinculados, tasas, garant\u00edas, t\u00e9rminos, subcapitalizaci\u00f3n (art. 118-1 ET), intereses y coberturas.', secs: { '1': 'Bloque 1 \u00b7 Pr\u00e9stamos con vinculados', '2': 'Bloque 2 \u00b7 Pr\u00e9stamo principal recibido', '3': 'Bloque 3 \u00b7 Pr\u00e9stamos otorgados', '4': 'Bloque 4 \u00b7 Tasas especiales', '5': 'Bloque 5 \u00b7 Garant\u00edas', '6': 'Bloque 6 \u00b7 T\u00e9rminos, forma de pago y registro contable', '7': 'Bloque 7 \u00b7 Subcapitalizaci\u00f3n (art. 118-1 ET)', '8': 'Bloque 8 \u00b7 Intereses del a\u00f1o', '9': 'Bloque 9 \u00b7 Coberturas y derivados', '10': 'Bloque 10 \u00b7 Certificaci\u00f3n del revisor fiscal' }, dest: { '2': '3.1', '3': '3.1', '5': 'A', '6': 'A', '7': '3.1', '8': '3.1', '9': '2.8', '10': 'A' }, campos: [
      C('1', 'prestamos', '\u00bfHay pr\u00e9stamos con vinculados?', 'select', { ops: SINO, req: true, pre: function (e) { return e.operaciones.some(function (o) { return L.esPrestamo(o.tipo); }) ? SI : NO; }, help: 'Si la respuesta es No, los bloques 2 a 10 no se muestran y el F4 se env\u00eda corto' }),
      C('2', 'prestVinc', 'Vinculado prestamista', 'text', { req: true, showIf: siP, vis: '\u00bfHay pr\u00e9stamos con vinculados? = S\u00ed' }),
      C('2', 'principal', 'Principal del pr\u00e9stamo', 'money', { req: true, w: 2, showIf: siP, vis: '\u00bfHay pr\u00e9stamos con vinculados? = S\u00ed', help: 'El tope de sujeci\u00f3n se mide con el principal (RN-PT-12)' }),
      C('2', 'tasaRef', 'Tasa pactada (% E.A.)', 'rate', { req: true, w: 2, showIf: siP, vis: '\u00bfHay pr\u00e9stamos con vinculados? = S\u00ed', help: 'Ej.: 6,8. Valores mayores a 100 o menores a 0,001 se alertan (RN-PT-51)' }),
      C('2', 'plazo', 'Plazo (meses)', 'number', { req: true, w: 2, showIf: siP, vis: '\u00bfHay pr\u00e9stamos con vinculados? = S\u00ed' }),
      C('3', 'otorgados', '\u00bfOtorg\u00f3 pr\u00e9stamos a vinculados?', 'select', { ops: SINO, req: true, w: 2, showIf: siP, vis: '\u00bfHay pr\u00e9stamos con vinculados? = S\u00ed' }),
      C('3', 'otorgadosDesc', 'Describa los pr\u00e9stamos otorgados', 'textarea', { w: 4, showIf: function (d) { return siP(d) && d.otorgados === SI; }, vis: '\u00bfOtorg\u00f3 pr\u00e9stamos a vinculados? = S\u00ed' }),
      C('4', 'tasaEspecial', '\u00bfAlguna tasa es variable o indexada?', 'select', { ops: SINO, req: true, showIf: siP, vis: '\u00bfHay pr\u00e9stamos con vinculados? = S\u00ed', help: 'Por ejemplo, atada a SOFR, IBR o Euribor' }),
      C('4', 'indice', '\u00cdndice de referencia', 'select', { ops: ['SOFR', 'IBR', 'Euribor', 'Otro'], req: true, showIf: function (d) { return siP(d) && d.tasaEspecial === SI; }, vis: '\u00bfAlguna tasa es variable o indexada? = S\u00ed' }),
      C('5', 'garantias', 'Garant\u00edas otorgadas o recibidas', 'tabla', { w: 6, showIf: siP, vis: '\u00bfHay pr\u00e9stamos con vinculados? = S\u00ed', cols: [{ k: 'tipo', l: 'Tipo de garant\u00eda', t: 'text' }, { k: 'otorgante', l: 'Otorgante', t: 'text' }, { k: 'monto', l: 'Monto', t: 'money' }] }),
      C('6', 'terminos', 'T\u00e9rminos, forma de pago y registro contable', 'tabla', { w: 6, showIf: siP, vis: '\u00bfHay pr\u00e9stamos con vinculados? = S\u00ed', cols: [{ k: 'operacion', l: 'Operaci\u00f3n', t: 'text' }, { k: 'terminos', l: 'T\u00e9rminos', t: 'text' }, { k: 'forma', l: 'Forma de pago', t: 'text' }, { k: 'cuenta', l: 'Cuenta contable', t: 'text' }] }),
      C('7', 'patrimonioLiq', 'Patrimonio l\u00edquido del a\u00f1o anterior', 'money', { req: true, w: 2, showIf: siP, vis: '\u00bfHay pr\u00e9stamos con vinculados? = S\u00ed' }),
      C('7', 'deudaProm', 'Deuda promedio con vinculados', 'money', { req: true, w: 2, showIf: siP, vis: '\u00bfHay pr\u00e9stamos con vinculados? = S\u00ed' }),
      C('7', 'ratio118', 'Relaci\u00f3n deuda / patrimonio', 'calc', { w: 2, showIf: siP, calc: function (d) { var r = ratio118(d); return r == null ? 'Falta el patrimonio' : M.num(r, 2) + ' a 1'; }, alerta: function (d, e) { var r = ratio118(d), t = rel118(e); return r != null && r > t ? 'Supera ' + M.parNum(t) + ' a 1: los intereses del exceso no son deducibles (art. 118-1 ET; RN-PT-73). Adjunte la certificaci\u00f3n del bloque 10.' : null; } }),
      C('8', 'interesesPag', 'Intereses pagados a vinculados', 'money', { req: true, showIf: siP, vis: '\u00bfHay pr\u00e9stamos con vinculados? = S\u00ed', help: 'V2 lo cruza con el tipo 42 de la matriz (RN-PT-48)' }),
      C('8', 'interesesRec', 'Intereses recibidos de vinculados', 'money', { showIf: siP, vis: '\u00bfHay pr\u00e9stamos con vinculados? = S\u00ed' }),
      C('9', 'coberturas', '\u00bfHay coberturas o derivados con vinculados?', 'select', { ops: SINO, req: true, w: 2, showIf: siP, vis: '\u00bfHay pr\u00e9stamos con vinculados? = S\u00ed' }),
      C('9', 'coberturasDesc', 'Describa las coberturas', 'textarea', { w: 4, showIf: function (d) { return siP(d) && d.coberturas === SI; }, vis: '\u00bfHay coberturas o derivados con vinculados? = S\u00ed' }),
      C('10', 'cert118', 'Certificaci\u00f3n de la entidad acreedora (art. 118-1)', 'file', { w: 6, showIf: siP, vis: '\u00bfHay pr\u00e9stamos con vinculados? = S\u00ed', req: function (d, e) { var r = ratio118(d); return !!(e && M.opcionEnc(e, 'Cert118Siempre')) || (r != null && r > rel118(e)); }, help: 'El art. 118-1 pide la certificaci\u00f3n de quien presta. Es obligatoria cuando aparece con asterisco' })
    ] },
    F5: { titulo: 'F5 \u00b7 Intangibles y servicios intragrupo', desc: 'Servicios recibidos del grupo (RN-PT-72) e intangibles.', propuesta: true, secs: { '5.1': 'Servicios recibidos del grupo', '5.2': 'Intangibles del grupo' }, dest: { '5.1': '3.1', '5.2': '3.1' }, campos: [
      C('5.1', 'servicios', '\u00bfRecibe servicios de empresas del grupo?', 'select', { ops: SINO, req: true, pre: function (e) { return e.operaciones.some(function (o) { return M.ES_SERVICIO(o.tipo); }) ? SI : NO; } }),
      C('5.1', 'serviciosTabla', 'Servicios recibidos', 'tabla', { w: 6, filaCompleta: true, showIf: siS, vis: '\u00bfRecibe servicios de empresas del grupo? = S\u00ed', cols: [{ k: 'servicio', l: 'Servicio', t: 'text' }, { k: 'prestador', l: 'Prestador', t: 'text' }, { k: 'monto', l: 'Monto del a\u00f1o', t: 'money' }] }),
      C('5.1', 'pruebaPrestacion', 'Prueba de la prestaci\u00f3n (adjunto)', 'file', { req: true, showIf: siS, vis: '\u00bfRecibe servicios de empresas del grupo? = S\u00ed', help: 'RN-PT-72: prueba de prestaci\u00f3n, beneficio, no duplicidad y esfuerzo. Sin ella el F5 no se env\u00eda' }),
      C('5.1', 'beneficio', 'Beneficio recibido por la compa\u00f1\u00eda', 'textarea', { req: true, w: 3, showIf: siS, vis: '\u00bfRecibe servicios de empresas del grupo? = S\u00ed' }),
      C('5.1', 'noDuplicidad', '\u00bfConfirma que no duplica funciones propias?', 'select', { ops: SINO, req: true, showIf: siS, vis: '\u00bfRecibe servicios de empresas del grupo? = S\u00ed' }),
      C('5.1', 'bajoValor', '\u00bfSon servicios de bajo valor a\u00f1adido?', 'select', { ops: SINO, req: true, showIf: siS, vis: '\u00bfRecibe servicios de empresas del grupo? = S\u00ed', help: 'Si lo son, el margen de referencia es del 5 % sin estudio de comparables' }),
      C('5.2', 'intangibles', '\u00bfUsa intangibles de empresas del grupo?', 'select', { ops: SINO, req: true, pre: function (e) { return e.operaciones.some(function (o) { return M.ES_INTANGIBLE(o.tipo); }) ? SI : NO; } }),
      C('5.2', 'tipoIntang', 'Tipo de intangible', 'multi', { ops: ['Marca', 'Patente', 'Know-how', 'Software'], req: true, showIf: siI, vis: '\u00bfUsa intangibles de empresas del grupo? = S\u00ed' }),
      C('5.2', 'licencia', 'Contrato de licencia (adjunto)', 'file', { req: true, brecha: true, showIf: siI, vis: '\u00bfUsa intangibles de empresas del grupo? = S\u00ed' }),
      C('5.2', 'dempe', 'An\u00e1lisis DEMPE: qui\u00e9n desarrolla, mejora, mantiene, protege y explota el intangible', 'textarea', { req: true, w: 6, showIf: siI, vis: '\u00bfUsa intangibles de empresas del grupo? = S\u00ed' })
    ] },
    F6: { titulo: 'F6 \u00b7 Grupo / maestro', desc: 'Estructura del grupo multinacional, informe pa\u00eds por pa\u00eds y pol\u00edticas del grupo. Alimenta el informe maestro.', secs: { '6.1': 'Grupo multinacional', '6.2': 'Informe pa\u00eds por pa\u00eds', '6.3': 'Pol\u00edticas del grupo' }, dest: { '6.1': '2.1', '6.2': '2.1', '6.3': '2.1' }, campos: [
      C('6.1', 'grupo', '\u00bfPertenece a un grupo multinacional?', 'select', { ops: SINO, req: true, pre: function (e) { return e.grupoMultinacional ? SI : NO; } }),
      C('6.1', 'matriz', 'Matriz controlante', 'text', { req: true, showIf: siG, vis: '\u00bfPertenece a un grupo multinacional? = S\u00ed', pre: function (e) { return e.matriz || ''; } }),
      C('6.1', 'paisMatriz', 'Pa\u00eds de la matriz', 'text', { req: true, w: 2, showIf: siG, vis: '\u00bfPertenece a un grupo multinacional? = S\u00ed' }),
      C('6.1', 'organigrama', 'Organigrama del grupo (adjunto)', 'file', { req: true, brecha: true, w: 4, showIf: siG, vis: '\u00bfPertenece a un grupo multinacional? = S\u00ed' }),
      C('6.1', 'reestrGrupo', '\u00bfHubo reestructuraciones en el grupo?', 'select', { ops: SINO, w: 2, showIf: siG, vis: '\u00bfPertenece a un grupo multinacional? = S\u00ed' }),
      C('6.2', 'cbc', 'Entidad que presenta el informe pa\u00eds por pa\u00eds', 'text', { req: true, showIf: siG, vis: '\u00bfPertenece a un grupo multinacional? = S\u00ed', help: 'Para la notificaci\u00f3n (F120 casillas 37-44; RN-PT-15)' }),
      C('6.2', 'ingresosConsol', 'Ingresos consolidados del grupo (a\u00f1o anterior)', 'money', { req: true, showIf: siG, vis: '\u00bfPertenece a un grupo multinacional? = S\u00ed', ej: '180000000000', est: function (e) { return e.ingresosConsolidados ? String(e.ingresosConsolidados) : ''; }, help: 'Umbral del informe pa\u00eds por pa\u00eds: 81.000.000 UVT (RN-PT-15)' }),
      C('6.2', 'umbral', 'Informe pa\u00eds por pa\u00eds', 'calc', { w: 6, showIf: siG, calc: function (d, e) { var v = num(d.ingresosConsol); if (!v) { return 'Falta el dato de ingresos consolidados'; } var u = umbralCbc(e); return v >= u ? 'Los ingresos consolidados superan el umbral: el grupo presenta informe pa\u00eds por pa\u00eds y la compa\u00f1\u00eda notifica (RN-PT-15)' : 'Los ingresos consolidados equivalen a ' + M.num(v / cbcBase(e).uvt, 0) + ' UVT' + (cbcBase(e).anio ? ' (con la UVT de ' + cbcBase(e).anio + ')' : '') + ': por debajo del umbral de ' + M.num(cbcBase(e).tope, 0) + ' UVT, no hay informe pa\u00eds por pa\u00eds'; } }),
      C('6.3', 'politicaPT', 'Pol\u00edtica de precios de transferencia del grupo (adjunto)', 'file', { brecha: true, showIf: siG, vis: '\u00bfPertenece a un grupo multinacional? = S\u00ed' }),
      C('6.3', 'intangiblesGrupo', 'Intangibles relevantes del grupo', 'textarea', { showIf: siG, vis: '\u00bfPertenece a un grupo multinacional? = S\u00ed' }),
      C('6.3', 'financGrupo', 'C\u00f3mo se financia el grupo', 'textarea', { w: 6, showIf: siG, vis: '\u00bfPertenece a un grupo multinacional? = S\u00ed' })
    ] },
    MAT: { titulo: 'MAT \u00b7 Matriz de operaciones', desc: 'Plantilla Excel de 10 hojas; la prioritaria es "Reporte Operaciones". Cuadre con los estados financieros (V2) y soportes.', secs: { '02': 'Hoja 02 \u00b7 Reporte Operaciones (prioritaria)', '00': 'Las 10 hojas de la plantilla', '05': 'Hoja 05 \u00b7 Otros ingresos', '10': 'Hoja 10 \u00b7 Cuadre con los estados financieros', 'S': 'Soportes' }, dest: { '02': '3.1', '05': '3.1', '10': '3.1', 'S': 'A' }, campos: [
      C('02', 'matrizXls', 'Matriz de operaciones (plantilla Excel)', 'file', { req: true, w: 6, help: 'Se valida al cargar: V1 estructura, reglas del 1125, escala de tasas (RN-PT-47, 50 y 51)' }),
      C('00', 'hojas', 'Hojas le\u00eddas', 'calc', { w: 6, calc: function (d) { var le = d.hojasLeidas || []; return M.HOJAS_MAT.map(function (n, i) { var c = ('0' + (i + 1)).slice(-2); return '<span class="pill ' + (le.indexOf(c) >= 0 ? 't-green' : 't-slate') + '" data-hoja="' + c + '">' + c + ' ' + h(n) + '</span>'; }).join(' '); }, html: true }),
      C('05', 'otrosIngresos', 'Desglose de otros ingresos', 'tabla', { w: 6, cols: [{ k: 'concepto', l: 'Concepto', t: 'text' }, { k: 'monto', l: 'Monto', t: 'money' }], help: 'Separe cada concepto con su monto' }),
      C('10', 'ingresos', 'Ingresos operacionales', 'money', { req: true, w: 2, est: function (e) { return String(e.ingresos); } }),
      C('10', 'costos', 'Costos y gastos operacionales', 'money', { req: true, w: 2 }),
      C('10', 'patrimonio', 'Patrimonio bruto a 31-dic', 'money', { req: true, w: 2, est: function (e) { return String(e.patrimonio); } }),
      C('10', 'egresosVinc', 'Egresos con vinculados seg\u00fan los EEFF', 'money', { req: true, w: 6, help: 'Se cruza con la matriz (V2, RN-PT-48)' }),
      C('S', 'eeff', 'Estados financieros firmados (adjunto)', 'file', { req: true }),
      C('S', 'anexos', 'Anexos de los estados financieros (Excel)', 'file', { help: 'Se revisa al cargar: macros, v\u00ednculos externos, hojas ocultas y nombres de otros clientes (RN-PT-44)' }),
      C('S', 'contratos', 'Contratos intercompa\u00f1\u00eda (adjuntos)', 'file', { req: true, brecha: true, w: 6, help: 'Si no hay contratos escritos puede declararlo como brecha; la firma decide si la admite' })
    ] }
  };
  M.HOJAS_MAT = ['Vinculados', 'Reporte Operaciones', 'Ingresos', 'Egresos', 'Otros ingresos', 'Activos', 'Pasivos', 'T\u00e9rminos y registro contable', 'Garant\u00edas', 'Cuadre con EEFF'];
  M.FORMS_ORDEN = M.FORM_KEYS;
  M.formCod = function (k, c) { return k + '.' + c.s + '.' + c.k; };
  M.formDest = function (k, c) { var d = M.FORMS[k] && M.FORMS[k].dest; return d && d[c.s] ? d[c.s] : null; };

  function matEj() { var m = {}; M.RIESGOS.forEach(function (r, i) { m[r.id] = i % 3 === 1 ? { aplica: NO } : { aplica: SI, prob: 1 + (i * 7) % 5, imp: 1 + (i * 3) % 5, ctrl: ['Ninguno', 'Parcial', 'Fuerte'][i % 3] }; }); return m; }
  M.EJEMPLO = { // datos de relleno rapido para el simulador
    F1: { certExist: 'certificado-existencia.pdf', negocio: 'Manufactura y venta local de envases; compras de materia prima al grupo. Ventas estables en los \u00faltimos tres a\u00f1os.', ventasCiudad: [{ ciudad: 'Bogot\u00e1', pct: '60' }, { ciudad: 'Medell\u00edn', pct: '25' }, { ciudad: 'Cali', pct: '15' }], funciones: 'Manufactura y venta local de envases; compras de materia prima al grupo.', activos: 'Planta de producci\u00f3n y marca licenciada.', riesgos: ['Mercado', 'Inventario'], reestr: NO },
    F2: { matriz: matEj },
    F3: { mercado: 'Mercado nacional de envases r\u00edgidos, concentrado en cuatro fabricantes.', ciclo: 'Madurez', barreras: 'Inversi\u00f3n en planta y certificaciones sanitarias.', competidores: [{ nombre: 'Envases Andinos', pais: 'Colombia', pct: '30' }, { nombre: 'Pack Latam', pais: 'M\u00e9xico', pct: '20' }], participacion: '18', ventasSegmento: [{ segmento: 'Alimentos', pct: '70' }, { segmento: 'Farmac\u00e9utico', pct: '30' }], factoresPrecio: ['Costo', 'Competencia'] },
    F4: { prestVinc: 'Grupo Demo Holdings', principal: '1800000000', tasaRef: '6,8', plazo: '36', otorgados: NO, tasaEspecial: NO, garantias: [{ tipo: 'Aval', otorgante: 'Matriz', monto: '1800000000' }], terminos: [{ operacion: 'Pr\u00e9stamo matriz', terminos: '36 meses, cuota semestral', forma: 'Transferencia', cuenta: '2305' }], patrimonioLiq: '3000000000', deudaProm: '1800000000', interesesPag: '95000000', interesesRec: '0', coberturas: NO },
    F5: { serviciosTabla: [{ servicio: 'Servicios administrativos', prestador: 'Demo Servicios Corporativos', monto: '380000000' }], pruebaPrestacion: 'evidencia-servicios.zip', beneficio: 'Centraliza contabilidad, tesorer\u00eda y sistemas; evita contratar un equipo propio.', noDuplicidad: SI, bajoValor: SI, tipoIntang: ['Marca'], licencia: 'contrato-licencia-marca.pdf', dempe: 'La matriz desarrolla, protege y mantiene la marca; la compa\u00f1\u00eda la explota en Colombia.' },
    F6: { paisMatriz: function (e) { return ((/\(([^)]+)\)\s*$/.exec(e.matriz || '') || [])[1]) || 'Panam\u00e1'; }, organigrama: 'organigrama-grupo.pdf', reestrGrupo: NO, cbc: function (e) { return e.matriz || 'Grupo Demo Holdings (Panam\u00e1)'; }, politicaPT: 'politica-pt-grupo.pdf', intangiblesGrupo: 'Marca y know-how de producci\u00f3n.', financGrupo: 'Pr\u00e9stamos de la matriz a las filiales a tasa fija.' },
    MAT: { matrizXls: 'matriz-operaciones-2025.xlsx', contratos: 'contratos-intercompania.zip', costos: '4563000000', egresosVinc: '3100000000', eeff: 'eeff-2025-firmados.pdf', otrosIngresos: [{ concepto: 'Arrendamientos', monto: '40000000' }] }
  };

  /* ---------------- Estado, visibilidad, datos y validacion ---------------- */
  function req(c, d, e) { return typeof c.req === 'function' ? c.req(d, e) : !!c.req; }
  function vis(def, d) { return def.campos.filter(function (c) { return !c.showIf || c.showIf(d); }); }
  function datos(e, k) { var f = e.forms[k], d = f.datos; M.FORMS[k].campos.forEach(function (c) { if (d[c.k] == null && c.pre) { d[c.k] = c.pre(e); } }); return d; }
  M.formDatos = datos;
  function vacio(v) { return v == null || v === '' || (Array.isArray(v) && !v.length) || (typeof v === 'object' && !Array.isArray(v) && !Object.keys(v).length); }
  /* Brecha: la propone el cliente y la firma la admite o no (nota 10, P-08). Rechazada no cuenta como respondido. */
  M.brEst = function (f, k) { if (!f.brechas || !f.brechas[k]) { return ''; } var x = f.brechaEst && f.brechaEst[k]; return x ? x.estado : (f.estado === 'Aceptado' ? 'Admitida' : 'Propuesta'); };
  function brOk(f, k) { return !!(f.brechas && f.brechas[k]) && M.brEst(f, k) !== 'Rechazada'; }
  /* Tablas: una fila sin nada escrito no cuenta; la tabla esta vacia si no tiene ninguna fila con algo */
  function celdaVacia(v) { return v == null || String(v).trim() === ''; }
  function filaVacia(c, r) { return c.cols.every(function (col) { return celdaVacia((r || {})[col.k]); }); }
  function campoVacio(c, v) { return c.t === 'tabla' ? !(v || []).length || v.every(function (r) { return filaVacia(c, r); }) : vacio(v); }
  /* Obligatorio: lo que el formulario pide; una tabla de filas completas tambien se pide (F5, servicios recibidos) */
  function oblig(c, d, e) { return req(c, d, e) || !!c.filaCompleta; }
  /* Formato de un valor escrito (campo o celda): el texto del error, o null si esta bien */
  function formato(t, v, d, e) {
    v = String(v);
    if (t === 'email' && !/^[^@\s]+@[^@\s]+\.[a-z]{2,}$/i.test(v)) { return 'Correo inv\u00e1lido'; }
    if (t === 'nit' && !/^\d{6,10}$/.test(v)) { return 'Solo d\u00edgitos (6 a 10)'; }
    if (t === 'dv' && !L.nitValido(d.nit, v)) { return 'DV no corresponde: deber\u00eda ser ' + L.dv(d.nit); }
    if (t === 'rate') { var n = Number(v.replace(',', '.')); if (isNaN(n)) { return 'N\u00famero inv\u00e1lido'; } if (n > M.opcion(e.ag, 'TasaAlerta') || n < 0.001) { return 'Escala sospechosa (x1.000): RN-PT-51'; } }
    if (t === 'pct') { var p = Number(v.replace(',', '.')); if (isNaN(p) || p < 0 || p > 100) { return 'Porcentaje entre 0 y 100'; } }
    if (t === 'money' && !/^\d+$/.test(v.replace(/\./g, ''))) { return 'Solo n\u00fameros'; }
    if (t === 'number' && !/^\d{1,9}$/.test(v)) { return 'Entero positivo'; }
    return null;
  }
  M.formCeldaErr = function (col, v, e) { return celdaVacia(v) ? null : formato(col.t, v, {}, e); };
  /* Una tabla: primero la fila a medias (solo donde se piden filas completas), despues la celda mal escrita */
  function errTabla(c, rows, d, e) {
    for (var i = 0; i < (rows || []).length; i++) {
      var r = rows[i] || {};
      if (c.filaCompleta) { var fl = c.cols.filter(function (col) { return celdaVacia(r[col.k]); }).map(function (col) { return col.l.toLowerCase(); }); if (fl.length && fl.length < c.cols.length) { return 'Fila ' + (i + 1) + ': falta ' + fl.join(', '); } }
      for (var j = 0; j < c.cols.length; j++) { var col = c.cols[j], er = M.formCeldaErr(col, r[col.k], e); if (er) { return 'Fila ' + (i + 1) + ', ' + col.l + ': ' + er.charAt(0).toLowerCase() + er.slice(1); } }
    }
    return null;
  }
  function sumCol(rows, col) { return (rows || []).reduce(function (a, r) { return a + num(r[col]); }, 0); }
  function validar(e, k) {
    var d = datos(e, k), err = {}, f = e.forms[k], br = f.brechas || {};
    vis(M.FORMS[k], d).forEach(function (c) {
      if (c.t === 'calc' || c.t === 'info') { return; }
      var v = d[c.k];
      if (c.t === 'matriz') { var r = M.riesgosResumen(d); if (r.incompletos) { err[c.k] = r.incompletos + ' riesgo(s) marcado(s) "S\u00ed" sin probabilidad o impacto'; } else if (req(c, d, e) && M.riesgosResp(d) < M.RIESGOS.length) { err[c.k] = 'Falta calificar o marcar "No" en ' + (M.RIESGOS.length - M.riesgosResp(d)) + ' de ' + M.RIESGOS.length + ' riesgos'; } return; }
      if (campoVacio(c, v)) {
        if (!oblig(c, d, e) || brOk(f, c.k)) { return; }
        err[c.k] = c.filaCompleta ? 'Agregue al menos una fila completa: ' + c.cols.map(function (col) { return col.l.toLowerCase(); }).join(', ') : br[c.k] ? 'La firma no admiti\u00f3 la brecha: adjunte el documento' : 'Obligatorio'; return;
      }
      if (c.t === 'tabla') {
        var et = errTabla(c, v, d, e);
        /* Participaciones que no suman 100 %: solo impiden enviar si la opcion del ano lo exige (SumaExigida) */
        if (!et && M.opcion(e.ag, 'SumaExigida')) { et = noSuma(e, c, v); }
        if (et) { err[c.k] = et; } return;
      }
      if (typeof v === 'string' || typeof v === 'number') { var ef = formato(c.t, v, d, e); if (ef) { err[c.k] = ef; } }
    });
    return err;
  }
  /* Avisos: no bloquean el envio (RN-PT-46, art. 118-1, CbC) */
  function avisos(e, k) {
    var d = datos(e, k), out = {};
    vis(M.FORMS[k], d).forEach(function (c) {
      if (c.t === 'tabla') { var ns = noSuma(e, c, d[c.k]); if (ns) { out[c.k] = ns; } }
      if (c.t === 'calc' && c.alerta) { var a = c.alerta(d, e); if (a) { out[c.k] = a; } }
    });
    return out;
  }
  /* Avance como en el real: de lo que el formulario pide, cuenta lo que esta bien; un dato con error no cuenta.
     100 solo sin ningun error; con algo por corregir, el tope es 99. */
  function avance(e, k) {
    var d = datos(e, k), f = e.forms[k], err = validar(e, k), tot = 0;
    var vv = vis(M.FORMS[k], d).filter(function (c) { return c.t !== 'calc' && c.t !== 'info' && !c.pre && oblig(c, d, e); });
    vv.forEach(function (c) { tot += brOk(f, c.k) ? 1 : c.t === 'matriz' ? M.riesgosResp(d) / M.RIESGOS.length : err[c.k] ? 0 : 1; });
    if (!Object.keys(err).length && (!vv.length || tot === vv.length)) { return 100; }
    if (!vv.length) { return 99; }
    return Math.min(99, Math.round(tot / vv.length * 100));
  }
  /* Lo que muestra la lista: aceptado 100; pendiente o no aplica 0; lo demas, el avance */
  M.formPct = function (e, k) { var st = e.forms[k].estado; return st === 'Aceptado' ? 100 : st === 'No aplica' || st === 'Pendiente' ? 0 : avance(e, k); };
  /* Por que no se puede enviar (texto del real) */
  M.formNoEnviar = function (e, k) {
    var err = validar(e, k), cs = M.FORMS[k].campos.filter(function (c) { return err[c.k]; }), pt = [], d = datos(e, k);
    if (cs.some(function (c) { return c.t === 'matriz'; })) {
      var r = M.riesgosResumen(d), sr = M.RIESGOS.length - M.riesgosResp(d) - r.incompletos;
      if (sr > 0) { pt.push((sr === 1 ? 'Falta 1 riesgo' : 'Faltan ' + sr + ' riesgos') + ' por responder: marque S\u00ed o No en cada uno'); }
      if (r.incompletos > 0) { pt.push((r.incompletos === 1 ? 'Hay 1 riesgo marcado' : 'Hay ' + r.incompletos + ' riesgos marcados') + ' "S\u00ed" sin probabilidad o impacto'); }
    }
    var ot = cs.filter(function (c) { return c.t !== 'matriz'; });
    if (ot.length) { pt.push((ot.length === 1 ? 'Hay 1 campo' : 'Hay ' + ot.length + ' campos') + ' por completar o corregir: ' + ot.slice(0, 3).map(function (c) { return c.l; }).join(', ') + (ot.length > 3 ? '\u2026' : '')); }
    return 'No se puede enviar. ' + pt.join('. ');
  };
  /* Por que la firma no puede aceptarlo (texto del real): lo que falta y, aparte, lo que esta escrito pero mal */
  M.formNoAceptar = function (e, k) {
    var err = validar(e, k), d = datos(e, k), cs = M.FORMS[k].campos.filter(function (c) { return err[c.k]; }), pt = [];
    var fa = cs.filter(function (c) { return c.t === 'matriz' || campoVacio(c, d[c.k]); });
    if (fa.length) { pt.push((fa.length === 1 ? 'falta 1 dato obligatorio' : 'faltan ' + fa.length + ' datos obligatorios') + ' (' + fa.slice(0, 3).map(function (c) { return c.l; }).join(', ') + (fa.length > 3 ? '\u2026' : '') + ') (RN-PT-40)'); }
    cs.filter(function (c) { return fa.indexOf(c) < 0; }).slice(0, 3).forEach(function (c) { pt.push('"' + c.l + '": ' + err[c.k].charAt(0).toLowerCase() + err[c.k].slice(1)); });
    return pt.join('; ');
  };
  /* Un texto suelto (ayuda, error, descripcion) como lo lee el cliente: sin codigos internos de regla (RN-PT-nn, V1..V3).
     La ficha entera pasa ademas por M.sinCodigos (ficha.js), que trabaja sobre el HTML. */
  M.textoCliente = function (t) {
    return String(t == null ? '' : t).replace(/\s*\((?:[^()]*\b(?:RN|RF)-[A-Z]+-\d+[^()]*|V[123])\)/g, '').replace(/\s*[:\u00b7]\s*(?:RN|RF)-[A-Z]+-\d+\s*$/g, '').replace(/\s*\b(?:RN|RF)-[A-Z]+-\d+\b/g, '').replace(/\bV2 lo /g, 'Se ').replace(/\s{2,}/g, ' ').replace(/\s+([.,;:])/g, '$1').trim();
  };
  /* Contenido propio: lo que escribio el cliente. Los datos que el sistema trae del registro (pre) no cuentan (RN-PT-40). */
  M.formPropio = function (e, k) { var d = datos(e, k); return vis(M.FORMS[k], d).filter(function (c) { if (c.t === 'calc' || c.t === 'info' || c.pre) { return false; } return c.t === 'matriz' ? M.riesgosResp(d) > 0 : !campoVacio(c, d[c.k]); }).length; };
  M.formVacio = function (e, k) { return M.formPropio(e, k) === 0 && Object.keys(validar(e, k)).length > 0; };
  M.formFaltas = function (e, k) { return Object.keys(validar(e, k)).map(function (q) { return lbl(k, q); }); };
  /* Formularios que figuran Aceptados pero no tienen completo lo obligatorio: no sirven para C-ARR */
  M.formsSinContenido = function (e) { return M.formsCliente(e).filter(function (k) { return e.forms[k].estado === 'Aceptado' && Object.keys(validar(e, k)).length > 0; }); };
  M.brechasDe = function (e) { var out = []; M.FORM_KEYS.forEach(function (k) { var f = e.forms[k]; if (!f || f.estado === 'No aplica') { return; } Object.keys(f.brechas || {}).forEach(function (q) { var x = (f.brechaEst && f.brechaEst[q]) || {}; out.push({ k: k, q: q, l: lbl(k, q), m: f.brechas[q], estado: M.brEst(f, q), por: x.por || null }); }); }); return out; };
  M.formAvance = avance;
  M.formValidar = validar;
  M.formAvisos = avisos;

  var CUR = { k: null, showErr: false };
  M.nBrechas = function (e) { return M.FORM_KEYS.reduce(function (a, k) { return a + Object.keys((e.forms[k] && e.forms[k].brechas) || {}).length; }, 0); };
  function lbl(k, q) { var c = M.FORMS[k].campos.filter(function (x) { return x.k === q; })[0]; return c ? c.l : q; }
  M.formsPend = function (e) { return M.formsCliente(e).filter(function (k) { return e.forms[k].estado !== 'Aceptado'; }); };
  var TONE = { Pendiente: 't-slate', 'En diligenciamiento': 't-amber', Enviado: 't-blue', Devuelto: 't-rose', Aceptado: 't-green', 'No aplica': 't-slate' };
  M.formPill = function (st) { return '<span class="pill ' + (TONE[st] || 't-slate') + '"><i class="d"></i>' + h(st) + '</span>'; };
  function tituloCorto(k) { return M.FORMS[k].titulo.split(' \u00b7 ')[0]; }

  M.tForms = function (e) {
    if (CUR.k && !M.FORMS[CUR.k]) { CUR.k = null; }
    if (CUR.k) { return formView(e, CUR.k); }
    var cl = M.ME.cara === 'cliente', html = '', apl = M.formsCliente(e), gest = !cl && (M.ME.rol === 'T-GER' || M.ME.rol === 'T-SOC');
    if (!cl && M.arrBloqueHtml) { html += M.arrBloqueHtml(e); }
    html += '<div class="note ' + (cl ? 'blue' : '') + '" style="margin-bottom:12px">' + I('form') + '<div>' + (cl ? 'Diligencie cada formulario; se guarda solo. Cuando est\u00e9 completo pulse <b>Enviar a la firma</b>. Si la firma lo devuelve ver\u00e1 la observaci\u00f3n.' + (M.limCliTxt ? M.limCliTxt(e) : '') : 'La compuerta <b>C-ARR</b> exige los ' + apl.length + ' que aplican en <b>Aceptado</b> (RN-PT-40); los marcados <b>No aplica</b> no cuentan.' + (M.limFirmaTxt ? M.limFirmaTxt(e) : '')) + '</div></div>';
    if (gest) { var rc = M.recordatorio(e); html += '<div style="display:flex;gap:10px;align-items:center;margin-bottom:12px;flex-wrap:wrap"><button class="btn btn-sm" data-act="recordarCliente" id="fx-recordar"' + (rc.no ? ' disabled title="' + h(rc.no) + '"' : '') + '>' + I('bell') + 'Enviar recordatorio al cliente</button><span class="muted" id="fx-recordar-nota" style="font-size:12px">' + h(rc.no || (rc.ultimo ? 'El \u00faltimo sali\u00f3 el ' + dmy(rc.ultimo.f) + ' ' + rc.ultimo.h : 'A\u00fan no se ha enviado ninguno a mano')) + '</span></div>'; }
    html += '<div class="flist">' + M.FORM_KEYS.map(function (k) {
      var f = e.forms[k], na = f.estado === 'No aplica', p = M.formPct(e, k), def = M.FORMS[k], falta = ['Pendiente', 'En diligenciamiento', 'Devuelto'].indexOf(f.estado) >= 0;
      var acc = gest && (na || f.estado === 'Pendiente') ? '<button class="btn btn-sm btn-ghost" data-act="' + (na ? 'formAplicar' : 'formNoAplica') + '" data-k="' + k + '" id="fna-' + k + '"' + (!na && M.formFijo(e, k) ? ' disabled title="' + h(M.formFijo(e, k)) + '"' : '') + '>' + (na ? 'Reactivar' : 'Marcar No aplica') + '</button>' : '';
      return '<div class="fitem' + (na ? ' fitem-na' : '') + '" ' + (na ? '' : 'data-act="openForm"') + ' data-k="' + k + '" data-form="' + k + '"><span class="prog-ring" style="--p:' + p + '"><b>' + (na ? '\u2014' : p + '%') + '</b></span><div><div class="t">' + h(def.titulo) + (def.propuesta && !cl ? ' <span class="pill t-violet" title="El requerimiento no define este formulario">PROPUESTA</span>' : '') + (cl ? '' : ' <span class="sys-code" title="Formulario del constructor">' + M.FORX[k] + '</span>') + '</div><div class="s">' + h(na ? (f.motivoNa || 'No aplica a este encargo') : cl ? M.textoCliente(def.desc) : def.desc) + '</div>' + (!cl && falta && f.guardadoEn ? '<div class="s" data-fcambio="' + k + '">\u00daltimo cambio del cliente: ' + M.fd(M.parseIso(f.guardadoEn)) + '</div>' : '') + (f.obs.length && f.estado !== 'Enviado' && f.estado !== 'Aceptado' ? '<div class="s" style="color:var(--t-rose)">Observaci\u00f3n: ' + h(f.obs[f.obs.length - 1]) + '</div>' : '') + '</div><span class="sp"></span>' + acc + (!na && Object.keys(f.brechas || {}).length ? '<span class="pill t-amber" data-fbr="' + k + '">' + Object.keys(f.brechas).length + ' brecha(s)</span>' : '') + (!cl && f.estado === 'Aceptado' && Object.keys(validar(e, k)).length ? '<span class="pill t-rose" data-fsin="' + k + '">Sin lo obligatorio</span>' : '') + (M.limFormPill ? M.limFormPill(e, k) : '') + (!cl && f.pedido && !f.pedido.resp && f.estado === 'Aceptado' ? '<span class="pill t-amber" data-fped="' + k + '">Piden reabrirlo</span>' : '') + M.formPill(f.estado) + '</div>';
    }).join('') + '</div>';
    if (!cl && M.novReabrirHtml) { html += M.novReabrirHtml(e) + M.novContextoHtml(e) + M.novAdmHtml(e) + M.novKdmHtml(e) + M.novLabFgHtml(e); }
    if (cl && M.novKdmHtml) { html += M.novKdmHtml(e); }
    html += M.expedienteHtml(e); if (!cl) { html += M.accesosHtml(e); }
    return html;
  };

  /* ---------------- Controles ---------------- */
  function selHtml(a, ops, v) { return '<select class="in"' + a.replace('input:', 'change:') + '><option value="">Seleccione...</option>' + ops.map(function (o) { return '<option ' + (o === v ? 'selected' : '') + '>' + h(o) + '</option>'; }).join('') + '</select>'; }
  function cellHtml(c, col, i, v, ro) {
    var a = ' data-on="change:tval" data-k="' + c.k + '" data-i="' + i + '" data-c="' + col.k + '"' + (ro ? ' disabled' : '');
    if (col.t === 'select') { return selHtml(a, col.ops, v); }
    return '<input class="in' + (col.t === 'money' || col.t === 'pct' ? ' num' : '') + '"' + a + ' value="' + h(v == null ? '' : v) + '" placeholder="' + (col.t === 'pct' ? '%' : col.t === 'money' ? '0' : '') + '">';
  }
  function tablaHtml(c, rows, ro) {
    rows = rows || [];
    var html = '<div class="ftbl" data-tbl="' + c.k + '"><table class="dt"><thead><tr>' + c.cols.map(function (col) { return '<th' + (col.t === 'money' || col.t === 'pct' ? ' class="num"' : '') + '>' + h(col.l) + '</th>'; }).join('') + (ro ? '' : '<th></th>') + '</tr></thead><tbody>';
    html += rows.map(function (r, i) { return '<tr data-row="' + i + '">' + c.cols.map(function (col) { var ce = M.formCeldaErr(col, r[col.k], M.F.e); return '<td>' + cellHtml(c, col, i, r[col.k], ro) + (ce ? '<span class="msg" data-celda="' + col.k + '-' + (i + 1) + '" style="display:block;color:var(--t-rose);font-size:11px">' + h(ce) + '</span>' : '') + '</td>'; }).join('') + (ro ? '' : '<td><button class="rm" data-act="tblRm" data-k="' + c.k + '" data-i="' + i + '" title="Quitar fila">\u00d7</button></td>') + '</tr>'; }).join('');
    if (!rows.length) { html += '<tr><td colspan="' + (c.cols.length + 1) + '" class="muted" style="text-align:center">Sin filas</td></tr>'; }
    html += '</tbody>';
    if (c.sum100 && rows.length) { var s = sumCol(rows, c.sum100), ok = Math.abs(s - 100) <= tolSuma(M.F.e); html += '<tfoot><tr><td colspan="' + c.cols.length + '" class="num" style="font-weight:700;color:' + (ok ? 'var(--t-green)' : 'var(--t-amber)') + '" id="sum-' + c.k + '">Suma: ' + M.num(s, 1) + ' %' + (ok ? '' : ' (debe ser 100 %)') + '</td>' + (ro ? '' : '<td></td>') + '</tr></tfoot>'; }
    html += '</table>' + (ro ? '' : '<button class="btn btn-sm" data-act="tblAdd" data-k="' + c.k + '" id="tadd-' + c.k + '">' + I('plus') + 'Agregar fila</button>') + '</div>';
    return html;
  }
  function matrizHtml(c, m, ro) {
    m = m || {};
    var html = '<div class="fmat" data-mat="' + c.k + '"><table class="dt"><thead><tr><th>Riesgo</th><th>\u00bfAplica?</th><th>Probabilidad</th><th>Impacto</th><th class="num">Inherente</th><th>Control</th><th class="num">Residual</th></tr></thead><tbody>';
    FAM.forEach(function (f) {
      html += '<tr class="fam"><td colspan="7">' + h(f[1]) + ' <span class="muted">(' + f[2].length + ')</span></td></tr>';
      M.RIESGOS.filter(function (r) { return r.fam === f[0]; }).forEach(function (r) {
        var x = m[r.id] || {}, si = x.aplica === SI, cc = si ? M.riesgoCalc(x) : null, inc = si && (!x.prob || !x.imp);
        var a = function (fld) { return ' data-on="change:mval" data-r="' + r.id + '" data-f="' + fld + '"' + (ro ? ' disabled' : ''); };
        html += '<tr data-riesgo="' + r.id + '"' + (inc ? ' class="inc"' : '') + '><td>' + h(r.n) + '</td><td>' + selHtml(a('aplica'), SINO, x.aplica) + '</td><td>' + (si ? selHtml(a('prob'), ['1', '2', '3', '4', '5'], String(x.prob || '')) : '<span class="muted">\u2014</span>') + '</td><td>' + (si ? selHtml(a('imp'), ['1', '2', '3', '4', '5'], String(x.imp || '')) : '<span class="muted">\u2014</span>') + '</td><td class="num"><b>' + (cc && !inc ? cc.inh : '\u2014') + '</b></td><td>' + (si ? selHtml(a('ctrl'), ['Ninguno', 'Parcial', 'Fuerte'], x.ctrl) : '<span class="muted">\u2014</span>') + '</td><td class="num"><b>' + (cc && !inc ? M.num(cc.res, 1) : '\u2014') + '</b></td></tr>';
      });
    });
    return html + '</tbody></table></div>';
  }
  function inputHtml(c, v, ro, f, e, d) {
    var a = ' data-on="input:fval" data-k="' + c.k + '"' + (ro ? ' disabled' : '');
    if (c.t === 'select') { return selHtml(a, c.ops, v); }
    if (c.t === 'textarea') { return '<textarea class="in"' + a + '>' + h(v || '') + '</textarea>'; }
    if (c.t === 'multi') { return '<div style="display:flex;gap:6px;flex-wrap:wrap">' + c.ops.map(function (o) { var on = (v || []).indexOf(o) >= 0; return '<button class="btn btn-sm ' + (on ? 'btn-primary' : '') + '" data-act="fmulti" data-k="' + c.k + '" data-v="' + h(o) + '"' + (ro ? ' disabled' : '') + '>' + h(o) + '</button>'; }).join('') + '</div>'; }
    if (c.t === 'tabla') { return tablaHtml(c, v, ro); }
    if (c.t === 'matriz') { return matrizHtml(c, v, ro); }
    if (c.t === 'calc') { var tx = c.calc(d, e); return '<div class="in ro calc" id="calc-' + c.k + '">' + (c.html ? tx : h(tx)) + '</div>'; }
    if (c.t === 'file') {
      var br = f && f.brechas && f.brechas[c.k], ex = v ? M.expDe(M.F.e, v) : null, clv = M.ME.cara === 'cliente';
      if (br) {
        var be = M.brEst(f, c.k), bx = (f.brechaEst && f.brechaEst[c.k]) || {};
        return '<div class="fitem" style="padding:6px 10px;flex-wrap:wrap;border-color:var(--t-' + (be === 'Rechazada' ? 'rose' : 'amber') + ')" data-brecha="' + c.k + '" data-brest="' + be + '"><span class="pill ' + (be === 'Admitida' ? 't-green' : be === 'Rechazada' ? 't-rose' : 't-amber') + '">Brecha ' + (be === 'Rechazada' ? 'no admitida' : be.toLowerCase()) + '</span><span style="font-size:12px">' + h(br) + (be === 'Propuesta' ? ' \u00b7 la firma decide si la admite' : bx.por ? ' \u00b7 ' + (be === 'Admitida' ? 'admitida' : 'no admitida') + ' por ' + h(M.user(bx.por).nombre) + (bx.motivo ? ': ' + h(bx.motivo) : '') : '') + '</span><span class="sp"></span>' + (!clv && be === 'Propuesta' && f.estado === 'Enviado' ? '<button class="btn btn-sm" data-act="brechaAdm" data-k="' + c.k + '" id="br-adm-' + c.k + '">' + I('check') + 'Admitir la brecha</button><button class="btn btn-sm btn-ghost" data-act="brechaRech" data-k="' + c.k + '" id="br-rech-' + c.k + '">No admitir</button>' : '') + (!ro && be === 'Rechazada' ? '<button class="btn btn-sm" data-act="fileUp" data-k="' + c.k + '" id="br-up-' + c.k + '">' + I('upload') + 'Adjuntar</button>' : '') + (ro ? '' : '<button class="rm" data-act="fileRm" data-k="' + c.k + '">\u00d7</button>') + '</div>';
      }
      var als = ex ? (clv ? (ex.alertasCli || []) : ex.alertas) : [];
      if (v) { return '<div class="fitem" style="padding:6px 10px;flex-wrap:wrap" data-file="' + c.k + '">' + I('file') + '<span>' + h(v) + '</span>' + (ex ? '<span class="src" data-farch="' + c.k + '">' + (clv ? 'Versi\u00f3n ' + ex.v + ' \u00b7 ' + ex.tam + ' \u00b7 ' + M.fd(M.parseIso(ex.f)) : ex.ri + ' \u00b7 v' + ex.v + ' \u00b7 ' + ex.tam + ' \u00b7 SHA-256 ' + ex.sha.slice(0, 8) + '\u2026') + '</span>' : '') + '<span class="sp"></span>' + (ro ? '' : '<button class="rm" data-act="fileRm" data-k="' + c.k + '">\u00d7</button>') + (als.length ? '<div class="exp-alert" style="width:100%;color:var(--t-rose);font-size:11.5px;margin-top:4px">' + als.map(h).join('<br>') + '</div>' : '') + '</div>'; }
      if (ro) { return '<span class="muted" data-sinarch="' + c.k + '" style="font-size:12.5px">Sin archivo</span>'; }
      var ae = CUR.archErr && CUR.archErr.k === c.k ? '<div class="note red" id="f-arch-error" data-archerr="' + c.k + '" style="width:100%;margin-top:6px">' + I('alert') + '<div>' + h(CUR.archErr.t) + '</div></div>' : '';
      return '<div style="display:flex;gap:6px;flex-wrap:wrap"><button class="btn btn-sm" data-act="fileUp" data-k="' + c.k + '">' + I('upload') + 'Adjuntar</button>' + (!c.brecha ? '' : '<button class="btn btn-sm btn-ghost" data-act="brecha" data-k="' + c.k + '">No existe: declarar brecha</button>') + (c.k === 'matrizXls' ? '<button class="btn btn-sm" data-act="f2Plantilla" id="f2-plant">' + I('download') + 'Descargar la plantilla</button><button class="btn btn-sm" data-act="f2Recargar" id="f2-recargar">' + I('upload') + 'Cargar la plantilla</button>' : '') + '<button class="btn btn-sm btn-ghost" data-act="fileOtro" data-k="' + c.k + '" id="fo-' + c.k + '" title="Herramienta de la maqueta: el archivo que el cliente elige en su equipo">Adjuntar otro archivo\u2026</button>' + ae + '</div>';
    }
    if (c.t === 'money') { return '<input class="in" style="text-align:right"' + a + ' value="' + h(v || '') + '" placeholder="0">'; }
    if (c.t === 'pct') { return '<input class="in" style="text-align:right"' + a + ' value="' + h(v || '') + '" placeholder="0 a 100">'; }
    return '<input class="in"' + a + ' value="' + h(v || '') + '"' + (c.t === 'email' ? ' type="email"' : '') + '>';
  }
  function formView(e, k) {
    var def = M.FORMS[k], f = e.forms[k], d = datos(e, k), err = {}, av = avisos(e, k), cl = M.ME.cara === 'cliente';
    if (CUR.base == null) { CUR.base = f.rev || 0; }
    if (cl && f.estado === 'Devuelto' && !f.ultEnv) { f.ultEnv = JSON.stringify(d); }
    var ue = cl ? null : M.formUltEnv(e, k), sinEnv = ue === false, vers = M.formVersiones(f), vv = CUR.ver != null ? vers[CUR.ver] : null;
    /* La firma no ve borradores: de uno sin enviar, solo las preguntas y lo que el sistema ya sabia */
    if (sinEnv) { ue = {}; def.campos.forEach(function (c) { if (c.pre) { ue[c.k] = c.pre(e); } }); }
    if (vv) { ue = vv.datos; }
    if (ue) { d = ue; av = {}; }
    var eAll = ue ? {} : validar(e, k); err = {};
    Object.keys(eAll).forEach(function (q) { var cq = campoDe(k, q); if (CUR.showErr || (cq && cq.t !== 'matriz' && !campoVacio(cq, d[q])) || (cq && cq.t === 'matriz' && M.riesgosResumen(d).incompletos)) { err[q] = eAll[q]; } });
    var tx = function (t) { return cl ? M.textoCliente(t) : t; };
    var ro = cl ? (f.estado === 'Enviado' || f.estado === 'Aceptado' || !M.puedeSeccion(k) || !!vv) : true;
    var p = f.estado === 'Aceptado' ? 100 : avance(e, k), sec = null;
    var html = '<div class="form-head"><button class="btn btn-sm btn-ghost" data-act="formBack" id="form-volver">' + I('chevl') + 'Formularios</button><span class="prog-ring" style="--p:' + p + '"><b id="f-pct">' + p + '%</b></span><div><div style="font-weight:800">' + h(def.titulo) + (def.propuesta && !cl ? ' <span class="pill t-violet" title="El requerimiento no define este formulario">PROPUESTA</span>' : '') + '</div><div class="muted" style="font-size:12px">' + h(tx(def.desc)) + '</div></div><span class="sp"></span><span id="form-estado">' + M.formPill(f.estado) + '</span></div>';
    if (vv) { html += '<div class="note blue" style="margin-bottom:10px" id="f-version">' + I('history') + '<div>Versi\u00f3n ' + vv.n + ', ' + (vv.motivo === 'Enviada' ? 'enviada' : 'aceptada y despu\u00e9s reabierta') + ' por ' + h(M.user(vv.por) ? M.user(vv.por).nombre : 'el cliente') + ' el ' + M.fd(M.parseIso(vv.f)) + (vv.nota ? ': ' + h(vv.nota) : '') + '. Solo consulta. <button class="btn btn-sm" data-act="formVerActual" id="f-ver-actual">Ver la actual</button></div></div>'; }
    var pd = f.pedido;
    if (pd && (f.estado === 'Aceptado' || pd.resp)) { html += '<div class="note ' + (pd.resp ? '' : 'amber') + '" style="margin-bottom:10px" id="f-pedido">' + I('history') + '<div>' + h(M.user(pd.por).nombre) + ' pidi\u00f3 reabrir este formulario el ' + M.fd(M.parseIso(pd.f)) + ': ' + h(pd.m) + '<br>' + (pd.resp ? '<b>La firma no lo reabri\u00f3:</b> ' + h(pd.resp) : cl ? 'La firma a\u00fan no responde.' : 'Lo responde el gerente en la lista de formularios.') + '</div></div>'; }
    if (f.obs.length && f.estado !== 'Enviado' && f.estado !== 'Aceptado') { html += '<div class="note" style="margin-bottom:10px;background:var(--t-rose-bg);color:var(--t-rose)" id="f-devuelto">' + I('alert') + '<div><b>Devuelto por la firma:</b> ' + h(f.obs[f.obs.length - 1]) + '</div></div>'; }
    var soloObs = cl && !ro && f.devCampos && f.devCampos.length ? f.devCampos : null;
    if (soloObs) { html += '<div class="note blue" style="margin-bottom:10px" id="f-devsolo">' + I('lock') + '<div>La firma devolvi\u00f3 solo ' + (soloObs.length === 1 ? 'este campo' : 'estos ' + soloObs.length + ' campos') + ': <b>' + soloObs.map(function (q) { return h(lbl(k, q)); }).join(', ') + '</b>. Lo dem\u00e1s queda como usted lo envi\u00f3 y ya fue revisado.</div></div>'; }
    if (!cl && f.cambios) { html += '<div class="note" style="margin-bottom:10px" id="f-cambios">' + I('history') + '<div><b>Reenviado tras la devoluci\u00f3n.</b> ' + (f.cambios.length ? 'Cambi\u00f3: ' + f.cambios.map(function (q) { return h(lbl(k, q)); }).join(', ') + '.' : 'No cambi\u00f3 ning\u00fan dato frente a la versi\u00f3n devuelta.') + '</div></div>'; }
    if (!cl) { html += '<div class="note" style="margin-bottom:10px">' + I('eye') + '<div>Vista de revisi\u00f3n de la firma (solo lectura). ' + (f.estado === 'Enviado' ? 'Puede aceptarlo o devolverlo con observaci\u00f3n.' : 'Est\u00e1 en estado ' + h(f.estado) + '.') + (ue && !vv ? ' <span id="f-borrador" data-sinenv="' + (sinEnv ? 1 : 0) + '">' + (sinEnv ? 'El cliente a\u00fan no lo ha enviado: aqu\u00ed solo est\u00e1n las preguntas y lo que el sistema ya sab\u00eda.' : 'El cliente lo est\u00e1 corrigiendo: aqu\u00ed ve la versi\u00f3n ' + ((f.envios || []).length || 1) + ', la \u00faltima que conoce la firma.') + ' Avance del borrador: ' + avance(e, k) + ' %.</span>' : '') + '</div></div>'; }
    html += '<div class="fx" id="fx-' + k + '">' + vis(def, d).map(function (c) {
      var pre = '';
      if (c.s !== sec) { sec = c.s; var dst = M.formDest(k, c); pre = '<div class="fsec" data-sec="' + h(c.s) + '"><span>' + h(def.secs[c.s] || c.s) + '</span><span class="sp"></span>' + (cl ? '' : '<span class="cod" title="C\u00f3digo estable de la secci\u00f3n">' + h(k + '.' + c.s) + '</span>' + (dst ? '<span class="dst" title="Nodo del documento que alimenta">\u2192 ' + h(dst) + '</span>' : '')) + '</div>'; }
      var oc = f.obsCampo && f.obsCampo[c.k];
      var obsH = oc ? '<div class="obs-c" data-obs="' + c.k + '" style="margin-top:4px;font-size:11.5px;padding:6px 8px;border-radius:8px;background:' + (oc.estado === 'Cerrada' ? 'var(--t-green-bg)' : 'var(--t-rose-bg)') + '"><b>Observaci\u00f3n ' + oc.estado.toLowerCase() + ':</b> ' + h(oc.txt) + (oc.resp ? '<br><b>Respuesta del cliente:</b> ' + h(oc.resp) : '') + (oc.sinCambio && oc.estado === 'Respondida' ? '<br><b style="color:var(--t-rose)" id="obs-sincambio-' + c.k + '">El dato no cambi\u00f3 con la respuesta</b>' + (!cl ? ' <button class="btn btn-sm" data-act="novObsReabrir" data-f="' + CUR.k + '" data-k="' + c.k + '" id="obs-reab-' + c.k + '">Reabrir</button>' : '') : '') + (cl && oc.estado === 'Abierta' && !ro ? ' <button class="btn btn-sm" data-act="obsResp" data-k="' + c.k + '" id="obs-resp-' + c.k + '">Responder</button>' : '') + (!cl && oc.estado === 'Respondida' && f.estado === 'Enviado' ? ' <button class="btn btn-sm" data-act="obsCerrar" data-k="' + c.k + '" id="obs-cerrar-' + c.k + '">Cerrar observaci\u00f3n</button>' : '') + '</div>' : '';
      var obsBtn = !cl && f.estado === 'Enviado' && !oc && c.t !== 'calc' ? ' <button class="btn btn-sm btn-ghost" style="padding:0 6px;height:20px;font-size:11px" data-act="obsCampo" data-k="' + c.k + '" id="obs-' + c.k + '">Observar</button>' : '';
      var w = c.w === 6 ? 'w6' : c.w === 3 ? 'w3' : '', rq = oblig(c, d, e) && c.t !== 'calc';
      var roC = ro || (soloObs ? soloObs.indexOf(c.k) < 0 : false), estV = !cl && c.est && !vacio(d[c.k]) ? c.est(e) : '';
      var estDif = estV && String(estV) !== String(d[c.k]) ? 'La firma hab\u00eda estimado ' + (c.t === 'money' ? M.money(num(estV)) : h(estV)) + '; el cliente reporta ' + (c.t === 'money' ? M.money(num(d[c.k])) : h(d[c.k])) : '';
      var msg = err[c.k] ? '<span class="msg">' + h(tx(err[c.k])) + '</span>' : av[c.k] ? '<span class="msg warn" id="aviso-' + c.k + '">' + h(tx(av[c.k])) + '</span>' : estDif ? '<span class="msg warn" id="est-' + c.k + '">' + estDif + '</span>' : c.help ? '<span class="help">' + h(tx(c.help)) + '</span>' : '';
      return pre + '<div class="fld ' + w + (err[c.k] ? ' err' : '') + (av[c.k] ? ' warn' : '') + '" style="' + (c.w === 1 ? 'grid-column:span 1' : c.w === 2 ? 'grid-column:span 2' : c.w === 4 ? 'grid-column:span 4' : '') + '" data-fk="' + c.k + '" data-cod="' + h(M.formCod(k, c)) + '"><label>' + h(c.l) + (rq ? ' <span class="req">*</span>' : '') + obsBtn + '</label>' + inputHtml(c, d[c.k], roC, f, e, d) + msg + obsH + '</div>';
    }).join('') + '</div>';
    html += '<div style="display:flex;gap:8px;margin-top:16px;align-items:center;flex-wrap:wrap"><span class="muted" style="font-size:11.5px" id="f-saved">' + guardadoTxt(f) + '</span><span style="flex:1"></span>';
    if (cl && !M.puedeSeccion(k)) { html += '<span class="muted" style="font-size:12px" id="sec-ro">' + (M.ME.rol === 'C-LEC' ? 'Su acceso es de solo lectura: puede consultar, no diligenciar.' : 'Este formulario est\u00e1 asignado a otra persona de su empresa.') + '</span>'; }
    if (cl && !ro) { html += '<button class="btn btn-primary" data-act="formSubmit" data-k="' + k + '" id="form-enviar">' + I('send') + 'Enviar a la firma</button>'; }
    if (cl && f.estado === 'Aceptado' && M.ME.rol === 'C-ADM' && !vv && !(pd && !pd.resp)) { html += '<button class="btn" data-act="formPedir" data-k="' + k + '" id="form-pedir">' + I('history') + 'Pedir reapertura</button>'; }
    if (!cl && f.estado === 'Enviado' && !vv) { html += '<button class="btn btn-danger" data-act="formDevolver" data-k="' + k + '" id="form-devolver">' + I('x') + 'Devolver con observaci\u00f3n</button><button class="btn btn-primary" data-act="formAceptar" data-k="' + k + '" id="form-aceptar">' + I('check') + 'Aceptar</button>'; }
    html += '</div>';
    if (vers.length) { html += '<div class="sec" id="f-versiones" style="margin-top:14px"><div class="sec-h">' + I('history') + '<h5>Versiones guardadas</h5></div>' + vers.map(function (x, i) { return '<div class="obl-row" data-fver="' + x.n + '"><span>Versi\u00f3n ' + x.n + '</span><span class="pill ' + (x.motivo === 'Enviada' ? 't-blue' : 't-amber') + '">' + (x.motivo === 'Enviada' ? 'Enviada' : 'Aceptada y reabierta') + '</span><span class="src">' + M.fd(M.parseIso(x.f)) + '</span><span class="sp"></span><button class="btn btn-sm" data-act="formVer" data-i="' + i + '" id="f-ver-' + x.n + '">Ver</button></div>'; }).join('') + '</div>'; }
    return html;
  }
  /* La firma solo ve lo que el cliente envio. Un formulario sin enviar no se abre (false); uno devuelto que el cliente
     esta corrigiendo muestra la ultima version enviada; en los demas estados lo que hay es lo enviado (null). */
  M.formUltEnv = function (e, k) { var f = e.forms[k]; if (f.estado === 'Pendiente') { return false; } if (f.estado === 'En diligenciamiento') { return f.ultEnv ? JSON.parse(f.ultEnv) : false; } return null; };
  /* Versiones guardadas: cada envio y cada reapertura de un aceptado, numeradas en el orden en que ocurrieron */
  M.formVersiones = function (f) {
    var a = (f.envios || []).map(function (x) { return { motivo: 'Enviada', por: x.por, f: x.f, datos: x.datos, o: x.o || 0 }; })
      .concat((f.versiones || []).map(function (x) { return { motivo: 'Aceptada y reabierta', por: x.por || null, f: x.f, datos: x.datos, nota: x.motivo, o: x.o || 0 }; }));
    a.sort(function (x, y) { return x.f < y.f ? -1 : x.f > y.f ? 1 : x.o - y.o; });
    a.forEach(function (x, i) { x.n = i + 1; });
    return a;
  };
  function guardadoTxt(f) {
    var env = f.veraz && (f.estado === 'Enviado' || f.estado === 'Aceptado') && M.user(f.veraz.por) ? 'Enviado por ' + h(M.user(f.veraz.por).nombre) + ' el ' + M.fd(M.parseIso(f.veraz.f)) : '';
    return (f.guardadoEn ? 'Guardado el ' + M.fd(M.parseIso(f.guardadoEn)) : '') + (f.guardadoEn && env ? ' \u00b7 ' : '') + env;
  }
  M.formAbrir = function (k) { if (M.FORMS[k]) { CUR.k = k; CUR.showErr = false; CUR.ver = null; CUR.archErr = null; CUR.base = null; rerender(); } };
  function rerender() { if (M.F.e && M.F.tab === 'formularios') { M.renderFichaBody(); } }
  ACT.openForm = function (el) { CUR.k = el.getAttribute('data-k'); CUR.showErr = false; CUR.ver = null; CUR.archErr = null; CUR.base = null; rerender(); };
  M.formCur = function () { return CUR.k; };
  ACT.formBack = function () { CUR.k = null; CUR.ver = null; CUR.archErr = null; rerender(); M.refreshFicha(); };
  M.formReset = function () { CUR.k = null; CUR.showErr = false; CUR.ver = null; CUR.archErr = null; CUR.base = null; };
  ACT.formVer = function (el) { CUR.ver = +el.getAttribute('data-i'); rerender(); return true; };
  ACT.formVerActual = function () { CUR.ver = null; rerender(); return true; };
  /* Guardado entre dos pestanas: cada cambio lleva la version del formulario que tenia esta pantalla. Si otra persona
     guardo despues, el cambio no entra: se recarga y se repite (concurrencia optimista, regla 8). */
  M.formOtraPestana = function (e, k, q, v, uid) {
    var f = e.forms[k]; datos(e, k)[q] = v; f.rev = (f.rev || 0) + 1; f.guardadoEn = M.iso(M.TODAY); f.revPor = uid || null;
    if (f.estado === 'Pendiente' || f.estado === 'Devuelto') { f.estado = 'En diligenciamiento'; }
    M.persist();
  };
  function choque(e, k) {
    var f = e.forms[k];
    if (CUR.base == null || CUR.base === (f.rev || 0)) { return false; }
    CUR.base = f.rev || 0; M.F.nvBloq = (M.F.nvBloq || 0) + 1; rerender();
    M.toast('Otra persona cambi\u00f3 este formulario. Se recarg\u00f3 la pantalla: revise y repita el cambio.'); return true;
  }
  function touch(e, k) {
    var f = e.forms[k];
    if (f.estado === 'Pendiente' || f.estado === 'Devuelto') { f.estado = 'En diligenciamiento'; }
    f.avance = avance(e, k); f.guardado = 'hace un momento'; f.guardadoEn = M.iso(M.TODAY); f.rev = (f.rev || 0) + 1; CUR.base = f.rev; CUR.archErr = null; M.persist();
  }
  function pct(e, k) { var pc = M.$('#f-pct'); if (pc) { pc.textContent = avance(e, k) + '%'; pc.parentNode.style.setProperty('--p', avance(e, k)); } var sv = M.$('#f-saved'); if (sv) { sv.textContent = 'Guardado el ' + M.fd(M.TODAY); } }
  ON.fval = function (el) {
    var e = M.F.e, k = CUR.k, d = datos(e, k), c = M.FORMS[k].campos.filter(function (x) { return x.k === el.getAttribute('data-k'); })[0];
    if (choque(e, k)) { return false; }
    d[c.k] = el.value; touch(e, k);
    if (el.tagName === 'SELECT') { rerender(); return; }
    if (c.t === 'dv' || c.t === 'rate' || c.t === 'nit' || c.t === 'email' || c.t === 'pct' || c.t === 'money' || c.t === 'number') {
      var er = validar(e, k)[c.k], fl = el.closest('.fld'), ms = fl.querySelector('.msg, .help');
      fl.classList.toggle('err', !!er && String(el.value).length > 0);
      if (er && String(el.value).length > 0) { if (ms) { ms.className = 'msg'; ms.textContent = M.textoCliente(er); } else { fl.insertAdjacentHTML('beforeend', '<span class="msg">' + h(M.textoCliente(er)) + '</span>'); } }
      else if (ms && ms.className === 'msg') { ms.className = 'help'; ms.textContent = M.textoCliente(c.help || ''); }
    }
    /* Campos calculados que dependen de este valor (ratio 118-1, umbral CbC) */
    M.FORMS[k].campos.filter(function (x) { return x.t === 'calc' && (!x.showIf || x.showIf(d)); }).forEach(function (x) { var box = M.$('#calc-' + x.k); if (box) { var tx = x.calc(d, e); box.innerHTML = x.html ? tx : h(tx); } var fl2 = box && box.closest('.fld'); if (fl2 && x.alerta) { var a = M.textoCliente(x.alerta(d, e) || ''), old = fl2.querySelector('.msg.warn'); if (old) { old.remove(); } fl2.classList.toggle('warn', !!a); if (a) { fl2.insertAdjacentHTML('beforeend', '<span class="msg warn" id="aviso-' + x.k + '">' + h(a) + '</span>'); } } });
    pct(e, k);
  };
  ON.tval = function (el) { if (choque(M.F.e, CUR.k)) { return false; } var d = datos(M.F.e, CUR.k), k = el.getAttribute('data-k'), i = +el.getAttribute('data-i'), c = el.getAttribute('data-c'); d[k] = d[k] || []; d[k][i] = d[k][i] || {}; d[k][i][c] = el.value; touch(M.F.e, CUR.k); rerender(); };
  ACT.tblAdd = function (el) { var d = datos(M.F.e, CUR.k), k = el.getAttribute('data-k'); d[k] = d[k] || []; d[k].push({}); touch(M.F.e, CUR.k); rerender(); };
  ACT.tblRm = function (el) { var d = datos(M.F.e, CUR.k), k = el.getAttribute('data-k'); (d[k] || []).splice(+el.getAttribute('data-i'), 1); touch(M.F.e, CUR.k); rerender(); };
  ON.mval = function (el) { if (choque(M.F.e, CUR.k)) { return false; } var d = datos(M.F.e, CUR.k), r = el.getAttribute('data-r'), f = el.getAttribute('data-f'); d.matriz = d.matriz || {}; d.matriz[r] = d.matriz[r] || {}; d.matriz[r][f] = f === 'prob' || f === 'imp' ? (+el.value || '') : el.value; if (f === 'aplica' && el.value !== SI) { d.matriz[r] = { aplica: el.value }; } touch(M.F.e, CUR.k); rerender(); };
  ACT.fmulti = function (el) { var d = datos(M.F.e, CUR.k), k = el.getAttribute('data-k'), v = el.getAttribute('data-v'); d[k] = d[k] || []; var i = d[k].indexOf(v); if (i >= 0) { d[k].splice(i, 1); } else { d[k].push(v); } touch(M.F.e, CUR.k); rerender(); };
  ACT.fileUp = function (el) { var k = el.getAttribute('data-k'), d = datos(M.F.e, CUR.k), fu = M.F.e.forms[CUR.k], r = M.subir(M.F.e, CUR.k, k); if (!r.nombre) { CUR.archErr = { k: k, t: r.toast }; rerender(); M.toast(r.toast); return false; } if (fu.brechas) { delete fu.brechas[k]; } if (fu.brechaEst) { delete fu.brechaEst[k]; } d[k] = r.nombre; touch(M.F.e, CUR.k); rerender(); M.toast(r.toast); };
  ACT.fileRm = function (el) { var k = el.getAttribute('data-k'), f = M.F.e.forms[CUR.k]; datos(M.F.e, CUR.k)[k] = ''; if (f.brechas) { delete f.brechas[k]; } if (f.brechaEst) { delete f.brechaEst[k]; } touch(M.F.e, CUR.k); rerender(); };
  /* Brecha: el documento no existe. La propone el cliente, solo en los adjuntos que la admiten, y la decide la firma. */
  function campoDe(fk, q) { return M.FORMS[fk].campos.filter(function (x) { return x.k === q; })[0]; }
  ACT.brecha = function (el) {
    var e = M.F.e, fk = CUR.k, k = el.getAttribute('data-k'), c = campoDe(fk, k);
    if (!c || !c.brecha) { M.log(e, 'Intento bloqueado: ' + M.ME.nombre + ' quiso declarar brecha en "' + lbl(fk, k) + '", que es indispensable para el estudio'); M.persist(); M.toast('"' + lbl(fk, k) + '" es indispensable para el estudio: no admite brecha'); return false; }
    M.promptModal('Declarar brecha en "' + lbl(fk, k) + '"', 'Motivo: por qu\u00e9 el documento no existe', 'La compa\u00f1\u00eda no tiene contratos escritos con este vinculado', function (m) { var f = e.forms[fk]; f.brechas = f.brechas || {}; f.brechas[k] = m; f.brechaEst = f.brechaEst || {}; f.brechaEst[k] = { estado: 'Propuesta', por: M.ME.id, f: M.iso(M.TODAY) }; datos(e, fk)[k] = ''; touch(e, fk); M.log(e, fk + ' \u00b7 brecha declarada en "' + lbl(fk, k) + '" por ' + M.ME.nombre + ' (queda propuesta; la firma decide si la admite): ' + m); rerender(); M.toast('Brecha declarada con su motivo: la firma decide si la admite'); });
    return true;
  };
  ACT.brechaAdm = function (el) {
    var e = M.F.e, fk = CUR.k, k = el.getAttribute('data-k'), f = e.forms[fk];
    f.brechaEst = f.brechaEst || {}; f.brechaEst[k] = { estado: 'Admitida', por: M.ME.id, f: M.iso(M.TODAY) };
    M.log(e, fk + ' \u00b7 brecha en "' + lbl(fk, k) + '" admitida por ' + M.ME.nombre + ': el estudio sigue con esa limitaci\u00f3n a la vista'); M.persist(); rerender(); M.toast('Brecha admitida: el socio la ver\u00e1 antes de aprobar C-ARR'); return true;
  };
  ACT.brechaRech = function (el) {
    var e = M.F.e, fk = CUR.k, k = el.getAttribute('data-k');
    M.promptModal('No admitir la brecha en "' + lbl(fk, k) + '"', 'Motivo (lo ver\u00e1 el cliente)', 'El contrato existe: lo citan las notas a los estados financieros', function (m) { var f = e.forms[fk]; f.brechaEst = f.brechaEst || {}; f.brechaEst[k] = { estado: 'Rechazada', por: M.ME.id, f: M.iso(M.TODAY), motivo: m }; f.obsCampo = f.obsCampo || {}; f.obsCampo[k] = { txt: 'Brecha no admitida: ' + m, estado: 'Abierta', f: M.iso(M.TODAY), por: M.ME.id, val0: JSON.stringify('') }; M.log(e, fk + ' \u00b7 brecha en "' + lbl(fk, k) + '" no admitida por ' + M.ME.nombre + ': ' + m); M.persist(); rerender(); M.toast('Brecha no admitida: devuelva el formulario para que el cliente adjunte el documento'); });
    return true;
  };
  /* No aplica (estado del Anexo B): lo fija la firma; no cuenta para C-ARR */
  ACT.formNoAplica = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k');
    if (M.ME.rol !== 'T-GER' && M.ME.rol !== 'T-SOC') { M.toast('Solo el gerente o el socio marcan un formulario como No aplica. Usuario actual: ' + M.ME.rolTxt); return false; }
    if (M.formFijo(e, k)) { M.toast(M.formFijo(e, k)); return false; }
    M.promptModal('Marcar ' + k + ' como No aplica', 'Motivo (lo ver\u00e1 el cliente)', k === 'F6' ? 'La entidad no pertenece a un grupo multinacional' : 'No hay operaciones de este tipo en el a\u00f1o', function (m) { e.forms[k].estado = 'No aplica'; e.forms[k].motivoNa = m; M.log(e, k + ' marcado No aplica por ' + M.ME.nombre + ': ' + m); afterForms(e); M.refreshFicha(); M.toast(k + ' no aplica: no cuenta para la compuerta C-ARR'); });
  };
  ACT.formAplicar = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k');
    if (M.ME.rol !== 'T-GER' && M.ME.rol !== 'T-SOC') { M.toast('Solo el gerente o el socio reactivan un formulario. Usuario actual: ' + M.ME.rolTxt); return false; }
    e.forms[k].estado = 'Pendiente'; e.forms[k].desde = M.iso(M.TODAY); e.forms[k].reactivado = M.iso(M.TODAY); delete e.forms[k].motivoNa; M.log(e, k + ' reactivado por ' + M.ME.nombre + ': vuelve a exigirse para C-ARR'); M.refreshFicha(); M.toast(k + ' vuelve a aplicar: el cliente debe diligenciarlo'); return true;
  };
  /* MAT como plantilla Excel fuera de linea (10 hojas) */
  ACT.f2Plantilla = function () { var e = M.F.e; M.log(e, 'Plantilla de la matriz (MAT) descargada por ' + M.ME.nombre + ' (simulado)'); M.toast('Plantilla descargada (simulado): plantilla-MAT-' + e.codigo + '.xlsx con 10 hojas; la prioritaria es "Reporte Operaciones"'); };
  /* Lo que trae el archivo del cliente: sus propias filas (e.matArchivo cuando las diligencio fuera de linea).
     El resumen muestra el archivo, no un eco del encargo, y confirmar guarda esas filas en la matriz. */
  function copiaOps(ops) { return (ops || []).map(function (o) { var c = {}; for (var q in o) { c[q] = o[q]; } return c; }); }
  M.matLeida = function (e) { return copiaOps(e.matArchivo || (e.matPend && e.matPend.filas) || e.operaciones).map(function (o) { return M.opDelCliente ? M.opDelCliente(o) : o; }); };
  M.matDif = function (e, filas) {
    var act = e.operaciones || [], out = [], nom = function (o) { var v = (e.vinculados || []).filter(function (x) { return x.id === o.vinculadoId; })[0]; return L.tipoTxt(o.tipo) + ' con ' + (v ? v.nombre : '-'); };
    filas.forEach(function (f) {
      var a = act.filter(function (o) { return o.id === f.id; })[0];
      if (!a) { out.push('Fila nueva: ' + nom(f) + ' por ' + M.money(f.monto)); return; }
      if ((a.monto || 0) !== (f.monto || 0)) { out.push(nom(f) + ': monto ' + M.money(a.monto || 0) + ' en el encargo y ' + M.money(f.monto || 0) + ' en el archivo'); }
      if ((a.principal || 0) !== (f.principal || 0)) { out.push(nom(f) + ': principal ' + M.money(a.principal || 0) + ' en el encargo y ' + M.money(f.principal || 0) + ' en el archivo'); }
    });
    act.forEach(function (a) { if (!filas.some(function (f) { return f.id === a.id; })) { out.push('El archivo no trae: ' + nom(a)); } });
    return out;
  };
  ACT.f2Recargar = function () {
    var e = M.F.e, ops = M.matLeida(e), tmp = {}; for (var q in e) { tmp[q] = e[q]; } tmp.operaciones = ops;
    var v = L.validarMatriz(tmp), dif = M.matDif(e, ops), sum = function (t) { return ops.filter(function (o) { return L.TIPOS[o.tipo] && L.TIPOS[o.tipo][1] === t; }).reduce(function (a, o) { return a + (o.monto || 0); }, 0); };
    var body = '<p style="margin:0 0 10px">Esto se ley\u00f3 de <b>plantilla-MAT-' + e.codigo + '-diligenciada.xlsx</b> (10 hojas; la prioritaria es <b>Reporte Operaciones</b>). Nada se guarda hasta que confirme. Al confirmar quedan en su borrador: pasan a ser la matriz del encargo cuando env\u00ede la MAT a la firma.</p>';
    body += '<div class="kv" id="f2-kv"><div><div class="k">Vinculados</div><div class="v">' + e.vinculados.length + '</div></div><div><div class="k">Operaciones</div><div class="v">' + ops.length + '</div></div><div><div class="k">Ingresos con vinculados</div><div class="v">' + M.money(sum('I')) + '</div></div><div><div class="k">Egresos con vinculados</div><div class="v">' + M.money(sum('E')) + '</div></div></div>';
    body += '<table class="dt" style="margin-top:10px"><thead><tr><th>Fila</th><th>Tipo</th><th>Vinculado</th><th class="num">Monto</th><th class="num">Principal</th><th class="num">Saldo</th><th>Cas. 64 / 66</th></tr></thead><tbody>' + ops.map(function (o, i) { var vv = e.vinculados.filter(function (x) { return x.id === o.vinculadoId; })[0]; return '<tr><td class="ro">' + (i + 2) + '</td><td class="ro">' + h(L.tipoTxt(o.tipo)) + '</td><td class="ro">' + h(vv ? vv.nombre : '-') + '</td><td class="ro num">' + M.money(o.monto) + '</td><td class="ro num">' + (L.esPrestamo(o.tipo) ? (o.principal > 0 ? M.money(o.principal) : '<span class="pill t-amber">falta</span>') : '') + '</td><td class="ro num">' + (L.esPrestamo(o.tipo) && o.saldo != null ? M.money(o.saldo) : '') + '</td><td class="ro">' + (o.ded ? 'Deducible: ' + o.ded : o.nat ? 'Naturaleza: ' + o.nat : '') + '</td></tr>'; }).join('') + '</tbody></table>';
    body += '<div id="f2-dif" class="note ' + (dif.length ? 'amber' : 'blue') + '" style="margin-top:10px">' + I('alert') + '<div><b>' + (dif.length ? dif.length + ' diferencia(s) frente a lo que hoy tiene el encargo' : 'Sin diferencias frente a lo que hoy tiene el encargo') + '.</b>' + (dif.length ? '<ul style="margin:6px 0 0 16px;padding:0">' + dif.map(function (x) { return '<li>' + h(x) + '</li>'; }).join('') + '</ul>Al enviar la MAT manda el archivo y la sujeci\u00f3n se vuelve a calcular.' : '') + '</div></div>';
    body += '<div id="f2-alertas" style="margin-top:10px">' + (v.length ? v.map(function (x) { return '<div class="obl-row"><span class="pill ' + (x.sev === 'A' ? 't-rose' : 't-amber') + '">' + x.sev + '</span><span class="code">' + x.cod + '</span><span class="muted">' + h(x.celda) + '</span><span>' + h(x.txt) + '</span></div>'; }).join('') : '<div class="muted">Sin alertas.</div>') + '</div>';
    M.modal('<div class="modal-head"><h3>Resumen de la plantilla antes de confirmar</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="f2Conf" id="f2-conf">' + I('check') + 'Confirmar carga</button></div>', 'md');
  };
  ACT.f2Conf = function (el) {
    var e = M.F.e, d = datos(e, 'MAT'), filas = M.matLeida(e), dif = M.matDif(e, filas), r = M.subir(e, 'MAT', 'matrizPlantilla');
    /* La firma solo ve lo que el cliente envia: las filas quedan en el borrador y pasan al encargo al ENVIAR la MAT (formEnviarOk) */
    e.matPend = { filas: filas, archivo: r.nombre, f: M.iso(M.TODAY), por: M.ME.id }; delete e.matArchivo;
    d.matrizXls = r.nombre; d.hojasLeidas = M.HOJAS_MAT.map(function (n, i) { return ('0' + (i + 1)).slice(-2); }); touch(e, 'MAT');
    M.log(e, 'Plantilla de la matriz cargada y confirmada por ' + M.ME.nombre + ': 10 hojas le\u00eddas, ' + e.vinculados.length + ' vinculados, ' + filas.length + ' operaciones. Quedan en el borrador del cliente: pasan a la matriz del encargo cuando env\u00ede la MAT');
    M.persist(); M.closeModal(el.closest('.modal-bg')); rerender(); M.toast(r.toast + (dif.length ? '. ' + dif.length + ' diferencia(s): se aplican cuando env\u00ede la MAT' : ''));
  };
  /* Observaciones por campo: Abierta -> Respondida (cliente) -> Cerrada (firma) */
  ACT.obsCampo = function (el) {
    var e = M.F.e, fk = CUR.k, q = el.getAttribute('data-k');
    M.promptModal('Observaci\u00f3n en el campo', lbl(fk, q), 'Adjunte la versi\u00f3n firmada por el revisor fiscal', function (t) { var f = e.forms[fk]; f.obsCampo = f.obsCampo || {}; f.obsCampo[q] = { txt: t, estado: 'Abierta', f: M.iso(M.TODAY), por: M.ME.id, val0: valDe(e, fk, q) }; M.log(e, fk + ' \u00b7 observaci\u00f3n abierta en "' + lbl(fk, q) + '": ' + t); rerender(); M.toast('Observaci\u00f3n abierta en el campo'); });
  };
  ACT.obsResp = function (el) {
    var e = M.F.e, fk = CUR.k, q = el.getAttribute('data-k'), oc = e.forms[fk].obsCampo[q];
    M.promptModal('Responder la observaci\u00f3n', oc.txt, 'Se adjunt\u00f3 la versi\u00f3n firmada', function (t) { oc.resp = t; oc.estado = 'Respondida'; oc.sinCambio = valDe(e, fk, q) === oc.val0; touch(e, fk); M.log(e, fk + ' \u00b7 observaci\u00f3n de "' + lbl(fk, q) + '" respondida por ' + M.ME.nombre + ': ' + t); rerender(); M.toast('Respuesta guardada: env\u00ede de nuevo el formulario'); });
  };
  ACT.obsCerrar = function (el) { var e = M.F.e, fk = CUR.k, q = el.getAttribute('data-k'), oc = e.forms[fk].obsCampo[q]; oc.estado = 'Cerrada'; oc.cerradaPor = M.ME.id; M.log(e, fk + ' \u00b7 observaci\u00f3n de "' + lbl(fk, q) + '" cerrada por ' + M.ME.nombre); rerender(); M.toast('Observaci\u00f3n cerrada'); };
  /* Semilla: un formulario que la maqueta trae Enviado o Aceptado debe venir diligenciado (datos de ejemplo). */
  M.seedForms = function () {
    M.ENCARGOS.forEach(function (e) {
      M.FORM_KEYS.forEach(function (k) { var f = e.forms[k]; if (f && (f.estado === 'Enviado' || f.estado === 'Aceptado') && Object.keys(validar(e, k)).length) { var st = f.estado; M.fillForm(e, k); f.estado = st; } });
      /* C-ARR solo viene aprobada si todos los formularios que aplican estan aceptados */
      if (e.arrPor && M.formsPend(e).length) { e.arrPor = null; }
    });
  };
  /* Llenado de ejemplo (ayuda de la maqueta: representa al cliente escribiendo). Respeta la devolucion acotada. */
  M.fillForm = function (e, k) {
    var d = datos(e, k), ej = M.EJEMPLO[k], f = e.forms[k], solo = f.devCampos && f.devCampos.length ? f.devCampos : null, br = f.brechas || {};
    if (f.estado === 'Devuelto' && !f.ultEnv) { f.ultEnv = JSON.stringify(d); }
    Object.keys(ej).forEach(function (x) { if ((solo && solo.indexOf(x) < 0) || br[x]) { return; } var v = typeof ej[x] === 'function' ? ej[x](e) : ej[x]; d[x] = typeof v === 'object' ? JSON.parse(JSON.stringify(v)) : v; });
    M.FORMS[k].campos.forEach(function (c) { if (c.est && vacio(d[c.k]) && !(solo && solo.indexOf(c.k) < 0)) { d[c.k] = c.est(e) || c.ej || ''; } });
    touch(e, k);
  };
  ACT.formSubmit = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), err = validar(e, k);
    if (M.ME.cara === 'cliente' && !M.puedeSeccion(k)) { M.log(e, 'Intento bloqueado: ' + M.ME.nombre + ' quiso enviar el ' + k + ', asignado a otra persona de su empresa'); M.persist(); M.toast(M.ME.rol === 'C-LEC' ? 'Su acceso es de solo lectura: no diligencia ni env\u00eda formularios' : 'El ' + k + ' est\u00e1 asignado a otra persona de su empresa: solo esa persona lo diligencia'); return false; }
    if (Object.keys(err).length) { CUR.showErr = true; rerender(); M.toast(M.formNoEnviar(e, k)); return false; }
    M.modal('<div class="modal-head"><h3>Enviar el ' + k + ' a la firma</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><label style="display:flex;gap:8px;align-items:flex-start;font-size:13px" id="ver-lbl"><input type="checkbox" id="ver-chk" data-on="change:verChk" style="margin-top:3px"><span>Declaro que la informaci\u00f3n es veraz, completa y corresponde a los registros contables de la compa\u00f1\u00eda.</span></label><p class="muted" id="ver-texto" style="margin:10px 0 0;font-size:12.5px">Mientras la firma lo revisa no se puede cambiar. Si falta algo, la firma lo devuelve con la observaci\u00f3n.</p></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="formEnviarOk" data-k="' + k + '" id="ver-ok" disabled>' + I('send') + 'Enviar</button></div>', 'sm');
    return true;
  };
  ON.verChk = function (el) { var b = M.$('#ver-ok'); if (b) { b.disabled = !el.checked; } return true; };
  ACT.formEnviarOk = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k');
    if (M.ME.cara === 'cliente' && !M.puedeSeccion(k)) { M.log(e, 'Intento bloqueado: ' + M.ME.nombre + ' quiso enviar el ' + k + ', asignado a otra persona de su empresa'); M.persist(); M.toast(M.ME.rol === 'C-LEC' ? 'Su acceso es de solo lectura: no diligencia ni env\u00eda formularios' : 'El ' + k + ' est\u00e1 asignado a otra persona de su empresa: solo esa persona lo diligencia'); return false; }
    if (!M.$('#ver-chk').checked) { M.$('#ver-lbl').style.color = 'var(--t-rose)'; M.toast('Marque la declaraci\u00f3n de veracidad para enviar'); return false; }
    M.closeModal(el.closest('.modal-bg'));
    e.forms[k].veraz = { por: M.ME.id, f: M.iso(M.TODAY) };
    e.forms[k].estado = 'Enviado'; e.forms[k].avance = 100; e.forms[k].ultEnv = JSON.stringify(datos(e, k)); CUR.showErr = false; CUR.k = null;
    var fo = e.forms[k];
    if (M.expEnviar) { M.expEnviar(e, k); }
    fo.envios = (fo.envios || []).concat([{ por: M.ME.id, f: M.iso(M.TODAY), o: (fo.envios || []).length + (fo.versiones || []).length, datos: JSON.parse(JSON.stringify(datos(e, k))) }]);
    if (fo.snap) {
      var s0 = JSON.parse(fo.snap), dn = datos(e, k), b0 = s0.b || {}, b1 = fo.brechas || {}, v0 = s0.v || {};
      fo.cambios = M.FORMS[k].campos.filter(function (c) { return c.t !== 'calc' && c.t !== 'info' && (JSON.stringify(s0.d[c.k] == null ? '' : s0.d[c.k]) !== JSON.stringify(dn[c.k] == null ? '' : dn[c.k]) || (b0[c.k] || '') !== (b1[c.k] || '') || (s0.v && (v0[c.k] || '') !== fver(e, k, c.k))); }).map(function (c) { return c.k; });
      /* La marca "el dato no cambio" se recalcula al reenviar: el cliente pudo responder primero y adjuntar despues */
      Object.keys(fo.obsCampo || {}).forEach(function (q) { var oc = fo.obsCampo[q]; if (oc.estado === 'Respondida' && oc.val0 != null) { oc.sinCambio = valDe(e, k, q) === oc.val0; if (oc.sinCambio) { M.log(e, k + ' \u00b7 se reenvi\u00f3 sin cambiar el dato observado en "' + lbl(k, q) + '"'); } } });
      delete fo.snap; delete fo.devCampos;
      M.log(e, k + ' reenviado: ' + (fo.cambios.length ? 'cambi\u00f3 ' + fo.cambios.map(function (q) { return '"' + lbl(k, q) + '"'; }).join(', ') : 'no cambi\u00f3 ning\u00fan dato') + ' frente a la versi\u00f3n devuelta');
    }
    var d = e.forms[k].datos;
    if (k === 'MAT' && e.matPend) { var mp = e.matPend, mdif = M.matDif(e, mp.filas); e.operaciones = mp.filas; e.opsOrigen = { de: 'Plantilla del cliente', archivo: mp.archivo, f: M.iso(M.TODAY), por: M.ME.id }; delete e.matPend; M.log(e, 'Matriz enviada por el cliente: ' + mp.filas.length + ' operaciones de la plantilla pasan a ser la matriz del encargo' + (mdif.length ? '. Diferencias frente a lo que ten\u00eda el encargo: ' + mdif.join('; ') : '. Sin diferencias frente a lo que ten\u00eda el encargo')); M.recalc(e); }
    if (k === 'MAT') { e.eeff = e.eeff || {}; e.eeff.egresosVinc = num(d.egresosVinc); var vn = num(d.ingresos), cs = num(d.costos); if (vn && cs) { e.ventasParte = vn; e.costosParte = cs; if (e.pliParte == null) { e.pliParte = Math.round((vn - cs) / cs * 10000) / 100; M.log(e, 'Indicador de la parte analizada con las cifras de la MAT: MCG = (ingresos - costos) / costos = ' + M.num(e.pliParte, 2) + ' %'); } } }
    if (k === 'F4' && ratio118(d) > rel118(e)) { M.log(e, 'F4 bloque 7: relaci\u00f3n deuda / patrimonio ' + M.num(ratio118(d), 2) + ' a 1, supera ' + M.parNum(rel118(e)) + ' a 1 (art. 118-1 ET; RN-PT-73)'); }
    if (k === 'F6' && num(d.ingresosConsol) >= umbralCbc(e)) { M.log(e, 'F6: los ingresos consolidados superan el umbral: hay informe pa\u00eds por pa\u00eds (RN-PT-15)'); }
    var avs = avisos(e, k); Object.keys(avs).forEach(function (q) { M.log(e, k + ' \u00b7 aviso en "' + lbl(k, q) + '": ' + avs[q]); });
    M.log(e, M.FORMS[k].titulo + ' enviado con declaraci\u00f3n de veracidad'); M.refreshFicha(); M.toast(tituloCorto(k) + ' enviado. La firma ya tiene el aviso');
    return true;
  };
  ACT.formAceptar = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), f = e.forms[k], oc = f.obsCampo || {}, abiertas = Object.keys(oc).filter(function (q) { return oc[q].estado !== 'Cerrada'; });
    if (abiertas.length) { M.toast('No se acepta: ' + abiertas.length + ' observaci\u00f3n(es) sin cerrar'); return false; }
    var prop = Object.keys(f.brechas || {}).filter(function (q) { return M.brEst(f, q) === 'Propuesta'; });
    if (prop.length) { M.toast('No se acepta todav\u00eda: decida primero la brecha que propone el cliente en ' + prop.map(function (q) { return '"' + lbl(k, q) + '"'; }).join(', ')); return false; }
    var falt = M.formFaltas(e, k);
    if (M.formVacio(e, k)) { M.log(e, 'Intento bloqueado: ' + M.ME.nombre + ' quiso aceptar el ' + k + ', que lleg\u00f3 sin nada diligenciado por el cliente (RN-PT-40)'); M.persist(); M.toast('RN-PT-40: un formulario enviado vac\u00edo no puede quedar Aceptado. El ' + k + ' lleg\u00f3 solo con el encabezado: devu\u00e9lvalo.'); return false; }
    if (falt.length) { M.log(e, 'Intento bloqueado: ' + M.ME.nombre + ' quiso aceptar el ' + k + ' con ' + falt.length + ' dato(s) obligatorio(s) sin diligenciar (RN-PT-40)'); M.persist(); M.toast('El ' + k + ' no se acepta as\u00ed: ' + M.formNoAceptar(e, k) + '. Devu\u00e9lvalo.'); return false; }
    f.estado = 'Aceptado'; f.avance = 100; delete f.devCampos; delete f.snap; CUR.k = null; M.log(e, M.FORMS[k].titulo + ' aceptado por ' + M.ME.nombre); afterForms(e); M.refreshFicha(); M.toast(k + ' aceptado'); return true; };
  /* Al devolver se guarda la version que se devuelve: al reenviar la firma ve que cambio.
     Si hay observaciones por campo, el cliente solo puede tocar esos campos. */
  /* Version del adjunto de un campo: un archivo recargado (v2) es un cambio aunque conserve el nombre */
  function fver(e, fk, q) { var c = M.FORMS[fk].campos.filter(function (x) { return x.k === q; })[0], v = datos(e, fk)[q]; if (!c || c.t !== 'file' || !v || !M.expDe) { return ''; } var x = M.expDe(e, v); return x ? '#v' + x.v : ''; }
  function valDe(e, fk, q) { return JSON.stringify(datos(e, fk)[q] || '') + fver(e, fk, q); }
  function snapDe(e, k) { var v = {}; M.FORMS[k].campos.forEach(function (c) { if (c.t === 'file') { v[c.k] = fver(e, k, c.k); } }); return JSON.stringify({ d: datos(e, k), b: e.forms[k].brechas || {}, v: v }); }
  ACT.formDevolver = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), f = e.forms[k], oc = f.obsCampo || {}, ab = Object.keys(oc).filter(function (q) { return oc[q].estado === 'Abierta'; });
    if (f.estado !== 'Enviado') { M.toast('El ' + k + ' est\u00e1 ' + f.estado.toLowerCase() + ': solo se devuelve un formulario enviado'); return false; }
    M.modal('<div class="modal-head"><h3>Devolver el ' + k + ' al cliente</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><p class="muted" id="dv-texto" style="margin:0 0 10px;font-size:13px">' + (ab.length ? 'Hay ' + ab.length + ' observaci\u00f3n(es) abierta(s): el cliente solo podr\u00e1 cambiar esos campos.' : 'El cliente podr\u00e1 cambiar todo el formulario.') + '</p><div class="fld"><label for="pm-in" id="dv-lbl">' + (ab.length ? 'Nota adicional' : 'Observaci\u00f3n para el cliente <span class="req">*</span>') + '</label><textarea class="in" id="pm-in" rows="3"></textarea></div><div class="note red" id="dv-error" style="display:none;margin-top:8px"></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="formDevolverOk" data-k="' + k + '" id="pm-ok">Devolver</button></div>', 'md');
    return true;
  };
  ACT.formDevolverOk = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), f = e.forms[k], oc = f.obsCampo || {}, ab = Object.keys(oc).filter(function (q) { return oc[q].estado === 'Abierta'; }), nota = ((M.$('#pm-in') || {}).value || '').trim();
    if (!ab.length && !nota) { var er = M.$('#dv-error'); if (er) { er.textContent = 'Escriba la observaci\u00f3n: la ver\u00e1 el cliente'; er.style.display = ''; } M.toast('Escriba la observaci\u00f3n: la ver\u00e1 el cliente'); return false; }
    f.snap = snapDe(e, k); delete f.cambios; if (ab.length) { f.devCampos = ab.slice(); } else { delete f.devCampos; }
    f.estado = 'Devuelto'; f.desde = M.iso(M.TODAY);
    f.obs.push(ab.length ? 'Observaci\u00f3n en ' + ab.length + ' campo(s): ' + ab.map(function (q) { return lbl(k, q); }).join(', ') + (nota ? '. ' + nota : '') : nota);
    CUR.k = null;
    M.log(e, ab.length ? k + ' devuelto con observaci\u00f3n en ' + ab.length + ' campo(s): el cliente solo puede cambiar ' + (ab.length === 1 ? 'ese campo' : 'esos campos') + (nota ? '. ' + nota : '') : k + ' devuelto: ' + nota);
    M.closeModal(el.closest('.modal-bg')); M.refreshFicha(); M.toast(k + ' devuelto al cliente con la observaci\u00f3n'); return true;
  };
  /* El administrador del cliente pide reabrir un formulario aceptado; lo responde el gerente en la lista (RN-PT-104) */
  ACT.formPedir = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k'), f = e.forms[k];
    if (M.ME.rol !== 'C-ADM') { M.toast('Solo el administrador de su empresa pide reabrir un formulario aceptado'); return false; }
    if (f.estado !== 'Aceptado') { M.toast('El ' + k + ' est\u00e1 ' + f.estado.toLowerCase() + ': solo se pide reabrir un formulario aceptado'); return false; }
    if (f.pedido && !f.pedido.resp) { M.toast(M.user(f.pedido.por).nombre + ' ya pidi\u00f3 reabrir este formulario: la firma a\u00fan no responde'); return false; }
    M.F.pedK = k;
    M.ptMotivo('Pedir que se reabra el ' + k, 'La firma ya lo acept\u00f3. Si autoriza reabrirlo, usted podr\u00e1 corregirlo y enviarlo de nuevo.', 'Pedir reapertura', 'formPedirOk', 'Motivo');
    return true;
  };
  ACT.formPedirOk = function () {
    var e = M.F.e, k = M.F.pedK, f = e.forms[k], m = M.ptMotivoVal('', 'Escriba el motivo: con \u00e9l decide la firma'); if (!m) { return false; }
    f.pedido = { por: M.ME.id, f: M.iso(M.TODAY), m: m };
    M.log(e, 'El cliente pide reabrir el ' + k + ' (RN-PT-104): ' + m); M.persist(); M.closeModal(); rerender(); M.toast('Pedido enviado: la firma lo responde y le avisamos'); return true;
  };
  /* El archivo que el cliente elige en su equipo. La maqueta no abre el explorador de archivos: ofrece archivos de ejemplo
     para ver que se recibe y que no. Los tipos y el tamano salen de los parametros del ano (TiposArchivo; 250 MB). */
  M.ARCH_MAX_MB = 250;
  M.archTipos = function (ag) { return String(M.opcion(ag, 'TiposArchivo') || '').split(',').map(function (x) { return x.trim().toLowerCase().replace(/^\./, ''); }).filter(function (x) { return x; }); };
  var PROGRAMAS = ['exe', 'bat', 'cmd', 'com', 'msi', 'scr', 'ps1', 'vbs', 'js', 'jar', 'sh', 'dll'];
  /* Por que no se recibe un archivo (textos del real), o '' si entra */
  M.archRechazo = function (ag, a) {
    var tipos = M.archTipos(ag), ext = (/\.([A-Za-z0-9]+)$/.exec(a.n) || [])[1], lista = tipos.join(', ');
    if (!a.n || a.n.length > 200) { return 'El nombre del archivo debe tener entre 1 y 200 caracteres'; }
    if (!ext) { return 'El archivo no tiene extensi\u00f3n. Puede cargar: ' + lista; }
    ext = ext.toLowerCase();
    if (PROGRAMAS.indexOf(ext) >= 0) { return 'No se reciben ejecutables ni scripts (.' + ext + '). Puede cargar: ' + lista; }
    if (tipos.indexOf(ext) < 0) { return 'No se reciben archivos .' + ext + '. Puede cargar: ' + lista; }
    if (a.mb > M.ARCH_MAX_MB) { return 'El archivo supera el tope de ' + M.ARCH_MAX_MB + ' MB'; }
    if (a.corte) { return 'La carga del archivo se interrumpi\u00f3: int\u00e9ntelo de nuevo'; }
    if (a.mb === 0) { return 'El archivo est\u00e1 vac\u00edo'; }
    if (a.programa) { return 'El contenido es el de un programa o un script, aunque el nombre diga otra cosa: no se recibe'; }
    if (a.dentro) { return 'El .zip trae un ejecutable o un script ("' + a.dentro + '"): qu\u00edtelo y vuelva a cargarlo'; }
    return '';
  };
  M.ARCH_EJ = [
    { id: 'ok', n: 'soporte-adicional.pdf', mb: 1.2, t: 'PDF de 1,2 MB' },
    { id: 'exe', n: 'instalador-visor.exe', mb: 3, t: 'programa de 3 MB' },
    { id: 'tipo', n: 'video-de-la-planta.mp4', mb: 48, t: 'video de 48 MB' },
    { id: 'sinext', n: 'balance-firmado', mb: 0.4, t: 'sin extensi\u00f3n' },
    { id: 'grande', n: 'respaldo-contable-completo.zip', mb: 310, t: 'comprimido de 310 MB' },
    { id: 'vacio', n: 'certificado-escaneado.pdf', mb: 0, t: 'PDF de 0 KB: el esc\u00e1ner no guard\u00f3 nada' },
    { id: 'disfraz', n: 'contrato-firmado.pdf', mb: 0.6, programa: true, t: 'dice ser PDF y por dentro es un programa' },
    { id: 'zip', n: 'certificado-existencia.zip', mb: 0.9, dentro: 'abrir-certificado.vbs', t: 'comprimido que trae un script' },
    { id: 'corte', n: 'anexos-del-contrato.pdf', mb: 180, corte: true, t: 'PDF de 180 MB; la red se cae a la mitad' }
  ];
  ACT.fileOtro = function (el) {
    var e = M.F.e, k = el.getAttribute('data-k');
    M.modal('<div class="modal-head"><h3>Archivo del equipo del cliente</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><p class="muted" style="margin:0 0 10px;font-size:12.5px">Herramienta de la maqueta: hace las veces del explorador de archivos. Se reciben: <b id="fo-tipos">' + h(M.archTipos(e.ag).join(', ')) + '</b>, hasta <b>' + M.ARCH_MAX_MB + ' MB</b> por archivo.</p>' +
      M.ARCH_EJ.map(function (a) { return '<div class="obl-row"><span>' + I('file') + ' ' + h(a.n) + ' <span class="src">' + h(a.t) + '</span></span><span class="sp"></span><button class="btn btn-sm" data-act="fileOtroOk" data-k="' + k + '" data-a="' + a.id + '" id="fo-a-' + a.id + '">Elegir</button></div>'; }).join('') + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button></div>', 'md');
    return true;
  };
  ACT.fileOtroOk = function (el) {
    var e = M.F.e, fk = CUR.k, k = el.getAttribute('data-k'), a = M.ARCH_EJ.filter(function (x) { return x.id === el.getAttribute('data-a'); })[0], fu = e.forms[fk], d = datos(e, fk);
    M.closeModal(el.closest('.modal-bg'));
    var no = M.archRechazo(e.ag, a);
    if (no) { CUR.archErr = { k: k, t: no }; M.F.nvBloq = (M.F.nvBloq || 0) + 1; rerender(); M.toast(no); return false; }
    var r = M.subir(e, fk, k, { n: a.n, tam: String(a.mb).replace('.', ',') + ' MB' }); if (!r.nombre) { M.toast(r.toast); return false; }
    if (fu.brechas) { delete fu.brechas[k]; } if (fu.brechaEst) { delete fu.brechaEst[k]; }
    d[k] = r.nombre; touch(e, fk); rerender(); M.toast(r.toast); return true;
  };
  function afterForms(e) {
    if (!M.formsPend(e).length && M.COLUMNAS.indexOf(e.etapa) <= 1) { e.etapa = M.COLUMNAS[2]; M.moveTasksTo(e, 2); M.log(e, 'Insumos completos: pasa a Validaci\u00f3n (C-ARR)'); }
  }
  /* Recordatorio manual al cliente (RN-PT-24, igual al real): lo envian el gerente o el socio. No sale correo:
     queda como aviso en el portal de quienes tienen a su cargo un formulario que falta, y en la bitacora. */
  function recDatos(e) {
    var faltan = M.formsCliente(e).filter(function (k) { return ['Pendiente', 'En diligenciamiento', 'Devuelto'].indexOf(e.forms[k].estado) >= 0; });
    var personas = M.USERS.filter(function (u) {
      if (u.cara !== 'cliente' || u.clienteId !== e.clienteId || u.activo === false) { return false; }
      var a = M.ACC[u.id]; if (a && (a.estado !== 'Activo' || M.accVencido(a) || !M.accEnc(a, e))) { return false; }
      return faltan.some(function (k) { return !a || a.secs.indexOf(k) >= 0; });
    });
    var rs = e.recManual || [], ult = rs.length ? rs[rs.length - 1] : null, est = M.encEstado(e), esp = +M.opcionEnc(e, 'DiasRecordatorio') || 0, desde = ult ? M.addDays(M.parseIso(ult.f), esp) : null;
    var no = e.borrador ? 'Active primero el encargo'
      : ['Entregado', 'Cerrado', 'Archivado', 'Suspendido', 'Cancelado'].indexOf(est) >= 0 ? 'El encargo est\u00e1 ' + est.toLowerCase()
        : !faltan.length ? 'El cliente ya entreg\u00f3 todos sus formularios'
          : !personas.length ? 'Nadie del cliente tiene acceso a los formularios que faltan'
            : desde && +desde > +M.TODAY ? 'El \u00faltimo sali\u00f3 el ' + dmy(ult.f) + ': el siguiente se puede enviar desde el ' + M.fd(desde) : '';
    return { ultimo: ult, no: no, faltan: faltan, personas: personas };
  }
  M.recordatorio = recDatos;
  ACT.recordarCliente = function () {
    var e = M.F.e, dice = function (t) { M.F.recMsg = t; M.toast(t); return false; };
    if (['T-GER', 'T-SOC'].indexOf(M.ME.rol) < 0) { return dice('Solo el gerente o el socio env\u00edan un recordatorio al cliente. Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt)); }
    var r = recDatos(e); if (r.no) { return dice(r.no); }
    e.recManual = (e.recManual || []).concat([{ f: M.iso(M.TODAY), h: M.horaTxt ? M.horaTxt() : '', por: M.ME.id, para: r.personas.map(function (u) { return u.id; }), faltan: r.faltan.slice() }]);
    M.log(e, 'Recordatorio enviado al cliente por ' + M.ME.nombre + ': faltan ' + r.faltan.join(', ') + '. Para ' + r.personas.map(function (u) { return u.nombre; }).join(', '));
    M.persist(); M.refreshFicha();
    M.F.recMsg = 'Recordatorio enviado a ' + r.personas.length + ' persona(s) del cliente: lo ven en su portal'; M.toast(M.F.recMsg); return true;
  };
  /* La firma no invita terceros a los datos del cliente: invita el administrador del cliente (doc.js, Mi equipo). */

  /* ---------------- Portal del cliente: sus encargos en 3 pasos ---------------- */
  function pasosDe(e) {
    var apl = M.formsCliente(e).filter(function (k) { return M.ME.rol !== 'C-INV' || M.puedeSeccion(k, e); }), env = apl.filter(function (k) { return ['Enviado', 'Aceptado'].indexOf(e.forms[k].estado) >= 0; }).length;
    var pub = M.pubActual ? M.pubActual(e) : e.doc && e.doc.pub, emi = M.gate(e, 'C-EMI').ok;
    var obl = ['DI', 'IL', 'IM', 'CBC'].filter(function (k) { return e.alcance[k]; }), ac = obl.filter(function (k) { return ['Presentada', 'Notificada'].indexOf((e.oblEstado[k] || {}).estado) >= 0; }).length;
    var st = [env === apl.length ? 'done' : 'cur', !pub ? 'lock' : e.presentado ? 'done' : 'cur', !pub ? 'lock' : ac === obl.length ? 'done' : 'cur'];
    return { env: env, tot: apl.length, pub: pub, emi: emi, obl: obl.length, ac: ac, st: st };
  }
  /* Avisos de la firma al cliente: salen de lo que la firma hizo en sus encargos. Cada persona marca los suyos como leidos. */
  function dmy(iso) { return String(iso || '').split('-').reverse().join('/'); }
  M.cliAvisos = function () {
    var out = [], yo = M.ME.id, ext = M.ME.rol === 'C-INV';
    M.encVisibles().forEach(function (e) {
      var leidos = (e.avLeidos || {})[yo] || [], add = function (id, t, x, fch, k, tab) { out.push({ id: e.id + '|' + id, e: e, t: t, x: x, f: fch, k: k || '', tab: tab || '', leido: leidos.indexOf(id) >= 0, aid: id }); };
      M.FORM_KEYS.forEach(function (k) {
        var fo = e.forms[k]; if (!fo || !(M.ME.rol === 'C-ADM' || M.puedeSeccion(k, e))) { return; }
        var ult = fo.obs && fo.obs.length ? String(fo.obs[fo.obs.length - 1]) : '';
        if (fo.estado === 'Devuelto' && fo.desde) { var re = ult.indexOf('Reabierto: ') === 0; add((re ? 'reab-' : 'dev-') + k + '-' + fo.desde, e.codigo + ': la firma ' + (re ? 'reabri\u00f3' : 'devolvi\u00f3') + ' el ' + k, '\u00c1bralo para ver qu\u00e9 debe corregir.', fo.desde, k); }
        if (fo.pedido && fo.pedido.resp) { add('neg-' + k + '-' + fo.pedido.respF, e.codigo + ': la firma no reabre el ' + k, '\u00c1bralo para ver el motivo.', fo.pedido.respF, k); }
        if (fo.reactivado && fo.estado === 'Pendiente') { add('apl-' + k + '-' + fo.reactivado, e.codigo + ': el ' + k + ' ahora aplica', 'La firma necesita que lo diligencie.', fo.reactivado, k); }
      });
      var hs = e.limHist || [], u = hs.length ? hs[hs.length - 1] : null, lim = M.limDe ? M.limDe(e) : null;
      if (u && lim && !e.presentado) { add('lim-' + u.f + '-' + M.iso(lim), 'Nueva fecha l\u00edmite para su informaci\u00f3n del a\u00f1o gravable ' + e.ag, 'La firma la movi\u00f3 al ' + dmy(M.iso(lim)) + '. El motivo est\u00e1 en su portal.', u.f); }
      (e.recManual || []).forEach(function (r, i) {
        if (r.para.indexOf(yo) < 0) { return; }
        var lm = M.limDe ? M.limDe(e) : null;
        add('rec-' + i + '-' + r.f, 'La firma le recuerda su informaci\u00f3n del a\u00f1o gravable ' + e.ag, 'Tiene formularios por entregar.' + (lm ? ' La fecha l\u00edmite ' + (+lm < +M.parseIso(r.f) ? 'fue' : 'es') + ' el ' + M.fd(lm) + '.' : '') + ' Entre a su portal para ver cu\u00e1les.', r.f);
      });
      var p = e.doc && e.doc.pub;
      if (p && !ext) { add('pub-' + p.v, p.v === 1 ? 'Sus entregables est\u00e1n listos' : 'Hay una versi\u00f3n nueva de sus entregables', 'La firma public\u00f3 los entregables de precios de transferencia del a\u00f1o gravable ' + e.ag + '. Desc\u00e1rguelos en su portal y, cuando los presente ante la DIAN, cargue all\u00ed el acuse.', p.f, '', 'entregables'); }
    });
    return out.sort(function (a, b) { return a.f < b.f ? 1 : a.f > b.f ? -1 : 0; });
  };
  function avLeer(a) { var e = a.e; e.avLeidos = e.avLeidos || {}; var l = e.avLeidos[M.ME.id] = e.avLeidos[M.ME.id] || []; if (l.indexOf(a.aid) < 0) { l.push(a.aid); } }
  ACT.avLeidos = function () { M.cliAvisos().forEach(avLeer); M.persist(); M.renderPortal(); return true; };
  ACT.avTodos = function () { M.F.avTodos = !M.F.avTodos; M.renderPortal(); return true; };
  ACT.avAbrir = function (el) {
    var a = M.cliAvisos().filter(function (x) { return x.id === el.getAttribute('data-aviso'); })[0]; if (!a) { return false; }
    avLeer(a); M.persist();
    if (a.k) { M.openEnc(a.e.id, 'formularios'); CUR.k = a.k; CUR.showErr = false; CUR.ver = null; CUR.archErr = null; CUR.base = null; rerender(); } else if (a.tab) { M.openEnc(a.e.id, a.tab); } else { M.renderPortal(); }
    return true;
  };
  function avisosHtml() {
    var av = M.cliAvisos(); if (!av.length) { return ''; }
    var nuevos = av.filter(function (a) { return !a.leido; }).length;
    return '<div class="sec" id="portal-avisos" style="margin-bottom:14px"><div class="sec-h">' + I('bell') + '<h5>Avisos de la firma</h5>' + (nuevos ? '<span class="pill t-amber" id="av-nuevos">' + nuevos + ' sin leer</span>' : '') + '<span class="sp"></span>' + (nuevos ? '<button class="btn btn-sm btn-ghost" data-act="avLeidos" id="av-leidos">Marcar todos como le\u00eddos</button>' : '') + '</div>' +
      av.slice(0, M.F.avTodos ? 50 : 4).map(function (a) { return '<div class="obl-row av-it' + (a.leido ? '' : ' nuevo') + '" data-act="avAbrir" data-aviso="' + a.id + '" style="cursor:pointer' + (a.leido ? '' : ';font-weight:600') + '"><span><b>' + h(a.t) + '</b><br><span style="font-weight:400">' + h(a.x) + '</span></span><span class="sp"></span><span class="src">' + M.fd(M.parseIso(a.f)) + '</span></div>'; }).join('') +
      (av.length > 4 ? '<button class="btn btn-sm btn-ghost" data-act="avTodos" id="av-todos">' + (M.F.avTodos ? 'Ver menos' : 'Ver los ' + av.length) + '</button>' : '') + '</div>';
  }
  M.renderPortal = function () {
    if (M.ME.cara !== 'cliente' || M.portalGate()) { return; }
    var encs = M.encVisibles(), html = '', ext = M.ME.rol === 'C-INV';
    if (!encs.length) { M.$('#tab-portal').innerHTML = '<div class="note" id="portal-vacio">' + I('lock') + '<div>No tiene encargos para ver: su acceso puede haber vencido o a\u00fan no le han asignado formularios. Escriba al administrador de su empresa o al gerente de su encargo en la firma.</div></div>'; return; }
    var pend = 0, tot = 0, hechos = 0; encs.forEach(function (e) { var apl = M.formsCliente(e); tot += apl.length; hechos += apl.length - M.formsPend(e).length; pend += M.formsPend(e).filter(function (k) { return e.forms[k].estado !== 'Enviado' && M.puedeSeccion(k, e); }).length; });
    var pct = tot ? Math.round(hechos / tot * 100) : 0;
    html += '<div class="portal-hero"><span class="prog-ring" style="--p:' + pct + ';width:64px;height:64px"><b style="width:50px;height:50px">' + pend + '</b></span><div><div class="big" id="portal-faltan">' + (pend === 1 ? 'Le falta 1 formulario por entregar' : pend ? 'Le faltan ' + pend + ' formularios por entregar' : 'No tiene formularios pendientes') + '</div><div class="muted">Hola, ' + h(M.ME.nombre.split(' ')[0]) + '. Cada encargo se cumple en 3 pasos. La firma solo ve lo que usted env\u00eda.</div></div></div>';
    html += avisosHtml();
    var curso = encs.filter(function (e) { return e.etapa !== 'Presentado'; }).sort(function (x, y) { return x.vence - y.vence; });
    var antes = encs.filter(function (e) { return e.etapa === 'Presentado'; }).sort(function (x, y) { return y.ag - x.ag; });
    html += M.cliFranja ? M.cliFranja() : '';
    html += '<div class="pv-h" id="pv-curso">En curso <span class="muted">(' + curso.length + ')</span></div>';
    curso.forEach(function (e) {
      var P = pasosDe(e);
      html += '<div class="pcard" data-penc="' + e.id + '"><div class="pcard-h"><h3>' + h(M.encTitulo(e)) + '</h3><span class="chip">' + I('building') + h(M.encEmpresa(e)) + '</span>' + (M.novPill ? M.novPill(e) : '') + '<span class="sp"></span><span class="vence">' + I('calendar') + (e.correccion ? ' Fecha acordada con la firma: <b>' : ' Presentaci\u00f3n ante la DIAN: <b>') + M.fd(e.vence) + '</b></span></div>';
      if (e.correccion) { html += '<div class="note" style="margin:0 0 10px;font-size:12.5px">' + I('edit') + '<div><b>' + h(e.correccion.tipo) + ':</b> ' + h(e.correccion.motivo) + '. Solo debe actualizar lo que cambia.</div></div>'; }
      html += '<div class="p-step ' + P.st[0] + '"><span class="p-num">' + (P.st[0] === 'done' ? '\u2713' : '1') + '</span><div><div class="p-t">Entregue su informaci\u00f3n</div><div class="p-s" data-penv="' + e.id + '">' + P.env + ' de ' + P.tot + ' formulario(s) enviado(s). Se guardan solos mientras los llena.' + (M.limCliTxt ? M.limCliTxt(e) : '') + '</div>';
      html += '<div class="flist">' + M.FORM_KEYS.filter(function (k) { return !ext || M.puedeSeccion(k, e); }).map(function (k) {
        var f = e.forms[k], na = f.estado === 'No aplica', p = M.formPct(e, k), lee = !na && M.ME.rol === 'C-LEC' && !(M.accEstado && M.accEstado(M.ME)[0] !== 'Activo'), ok = !na && (lee || M.puedeSeccion(k, e)), def = M.FORMS[k];
        return '<div class="fitem' + (ok ? '' : na ? ' fitem-na' : ' fitem-otro') + '" ' + (ok ? 'data-act="portalForm"' + (lee ? ' title="Solo lectura"' : '') : na ? 'title="No aplica a este encargo"' : 'title="Lo llena otra persona de su empresa"') + ' data-id="' + e.id + '" data-k="' + k + '" data-form="' + k + '"><span class="prog-ring" style="--p:' + p + '"><b>' + (na ? '\u2014' : p + '%') + '</b></span><div><div class="t">' + h(def.titulo) + '</div><div class="s">' + (na ? I('check') + ' No aplica: ' + h(f.motivoNa || 'no hay nada que diligenciar') : !ok ? I('lock') + ' Lo llena otra persona de su empresa' : f.estado === 'Devuelto' ? '<span style="color:var(--t-rose)">Devuelto: ' + h(f.obs[f.obs.length - 1]) + '</span>' : h(M.textoCliente(def.desc))) + '</div></div><span class="sp"></span>' + (M.limFormPill ? M.limFormPill(e, k) : '') + M.formPill(f.estado) + '</div>';
      }).join('') + '</div>';
      var arch = M.expVisibles ? M.expVisibles(e) : [];
      if (arch.length) { html += '<details class="p-arch" data-parch="' + e.id + '" style="margin-top:8px;font-size:12.5px"><summary>Archivos que su empresa ha enviado (' + arch.length + ')</summary>' + arch.map(function (r) { return '<div class="src" style="padding:2px 0">' + h(r.nombre) + ' \u00b7 Versi\u00f3n ' + r.v + ' \u00b7 ' + r.tam + '</div>'; }).join('') + '</details>'; }
      html += '</div><span></span></div>';
      html += '<div class="p-step ' + P.st[1] + '"><span class="p-num">' + (P.st[1] === 'done' ? '\u2713' : '2') + '</span><div><div class="p-t">Reciba los entregables</div><div class="p-s" data-pent="' + e.id + '">' + (M.sinEntregables() ? 'Los recibe la empresa que le dio el acceso: usted solo entrega su parte.' : P.pub ? 'Versi\u00f3n ' + P.pub.v + ' publicada el ' + M.fd(M.parseIso(P.pub.f)) + '.' : 'La firma los publica aqu\u00ed cuando termine el an\u00e1lisis.') + '</div></div>' + (M.sinEntregables() ? '' : '<button class="btn btn-sm' + (P.st[1] === 'cur' ? ' btn-primary' : P.pub ? '' : ' btn-ghost') + '" data-act="openEnc" data-id="' + e.id + '" data-tab="entregables" id="ps-' + e.id + '-2">' + I(P.pub ? 'download' : 'eye') + (P.pub ? 'Ver entregables' : 'Ver el paso') + '</button>') + '</div>';
      var carga = !!P.pub && (!M.puedeAcuse || M.puedeAcuse());
      html += '<div class="p-step ' + P.st[2] + '"><span class="p-num">' + (P.st[2] === 'done' ? '\u2713' : '3') + '</span><div><div class="p-t">Confirme la presentaci\u00f3n</div><div class="p-s" data-ppres="' + e.id + '">' + (M.sinEntregables() ? 'La confirma la empresa que le dio el acceso.' : P.pub ? 'Presente ante la DIAN y cargue el acuse. Listas ' + P.ac + ' de ' + P.obl + '.' : 'Se habilita cuando la firma publique los entregables.') + '</div></div>' + (M.sinEntregables() ? '' : '<button class="btn btn-sm' + (P.st[2] === 'cur' ? ' btn-primary' : P.pub ? '' : ' btn-ghost') + '" data-act="openEnc" data-id="' + e.id + '" data-tab="presentacion" id="ps-' + e.id + '-3">' + I(carga ? 'upload' : 'eye') + (carga ? 'Cargar acuses' : 'Ver el paso') + '</button>') + '</div>';
      if (['C-LEC', 'C-INV'].indexOf(M.ME.rol) < 0) html += '<div class="p-step"><span class="p-num">+</span><div><div class="p-t">Archivos para la firma</div><div class="p-s">Cargue un archivo que la firma le pidi\u00f3 o una versi\u00f3n corregida de uno ya entregado.</div></div><button class="btn btn-sm btn-ghost" data-act="openEnc" data-id="' + e.id + '" data-tab="formularios" id="ps-' + e.id + '-arch">' + I('upload') + 'Cargar archivos</button></div>';
      html += '</div>';
    });
    if (antes.length) {
      html += '<div class="pv-h" id="pv-antes">A\u00f1os anteriores <span class="muted">(' + antes.length + ')</span></div>';
      antes.forEach(function (e) {
        html += '<div class="pcard pcard-min" data-penc="' + e.id + '"><div class="pcard-h"><h3>' + h(M.encTitulo(e)) + '</h3><span class="chip">' + I('building') + h(M.encEmpresa(e)) + '</span><span class="pill t-green">Presentado</span><span class="sp"></span>' +
          (M.sinEntregables() ? '' : '<button class="btn btn-sm" data-act="openEnc" data-id="' + e.id + '" data-tab="entregables" id="ps-' + e.id + '-2">' + I('download') + 'Ver entregables</button>' +
          '<button class="btn btn-sm" data-act="openEnc" data-id="' + e.id + '" data-tab="presentacion" id="ps-' + e.id + '-3">' + I('check') + 'Ver presentaciones</button>') + '</div></div>';
      });
    }
    html += M.equipoHtml();
    M.$('#tab-portal').innerHTML = html;
  };
  /* Abrir un formulario desde el portal. La peticion puede llegar sin pasar por la lista (un enlace guardado): se responde
     con los mismos mensajes del real. */
  ACT.portalForm = function (el) {
    var id = el.getAttribute('data-id'), k = el.getAttribute('data-k'), e = M.enc(id), fo = e && e.forms[k];
    var no = !e || !fo || !M.encVisibles().some(function (x) { return x.id === id; }) ? 'No tiene acceso a ese formulario' : fo.estado === 'No aplica' ? 'Ese formulario no aplica a este encargo' : M.ME.rol !== 'C-LEC' && !M.puedeSeccion(k, e) ? 'Ese formulario lo llena otra persona de su empresa' : '';
    if (no) { if (e) { M.log(e, 'Intento bloqueado: ' + M.ME.nombre + ' quiso abrir el ' + k + (fo && fo.estado === 'No aplica' ? ', que no aplica a este encargo' : e && fo && M.encVisibles().some(function (x) { return x.id === id; }) ? ', asignado a otra persona de su empresa' : ' sin tener acceso a este encargo')); M.persist(); } M.F.nvBloq = (M.F.nvBloq || 0) + 1; M.toast(no); return false; }
    M.openEnc(id, 'formularios'); CUR.k = k; CUR.showErr = false; CUR.ver = null; CUR.archErr = null; CUR.base = null; rerender(); return true;
  };
  M.seedForms();
})();
