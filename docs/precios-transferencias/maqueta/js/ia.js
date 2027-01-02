/* Precios de Transferencia - maqueta. INTELIGENCIA ARTIFICIAL DEL ENCARGO, igual al sistema real
   (PtIa, PtIaReglas, PtEncargosService.Ia y PtIaNota):
   - tres funciones, cada una con su opcion por ano en Parametros (apagadas de inicio): redactar secciones
     del informe, revisar la eleccion del metodo (solo consulta) y leer los estados financieros;
   - la nota que dice que datos salen, a que proveedor y modelo, y con o sin nombres;
   - la falla del proveedor: no cambia nada y queda en la bitacora;
   - la cifra que la IA devuelve y no estaba en los datos enviados queda como marca por validar.
   La IA trabaja solo con los datos del encargo: no consulta fuentes externas.
   Aqui no se llama a ningun proveedor: la respuesta se imita. Solo ASCII. */
(function () {
  'use strict';
  var M = window.M, I = M.I, h = M.h;
  M.iaAgente = function (e) { var id = M.opcion(e.ag, 'IaAgente'); return id ? M.iaAgenteDe(id) : (M.IA_AGENTES[0] || null); };
  /* Por que la IA no esta disponible; vacio si lo esta */
  M.iaProblema = function (e) {
    if (!M.IA_AGENTES.length) { return 'La empresa no tiene un agente de IA activo'; }
    if (!M.iaAgente(e)) { return 'El agente de IA elegido en los par\u00e1metros ya no est\u00e1 activo'; }
    return '';
  };
  /* k: Redactar, Metodo o Eeff. Encendida en los parametros del ano y con un agente que responde */
  M.iaLista = function (e, k) { return !!M.opcion(e.ag, 'Ia' + k) && !M.iaProblema(e); };
  M.iaDestino = function (e) { var a = M.iaAgente(e); return a ? a.prov + ' (' + a.modelo + ')' : ''; };
  M.iaSalida = function (e) { return M.opcion(e.ag, 'IaConNombres') ? 'con nombres e identificaciones' : 'sin nombres ni identificaciones'; };
  /* La nota que acompana a cada boton de IA: que sale, hacia donde y como */
  M.iaNota = function (e, id, que, archivo) {
    var p = M.iaProblema(e);
    if (p) { return '<div class="note amber" id="' + id + '" style="margin-bottom:10px">' + I('alert') + '<div><b>La IA no est\u00e1 disponible:</b> ' + h(p) + '. Lo dem\u00e1s sigue funcionando igual.</div></div>'; }
    return '<div class="note" id="' + id + '" style="margin-bottom:10px">' + I('sparkles') + '<div><b>Datos que salen hacia la IA:</b> al pedirla se env\u00eda a ' + h(M.iaDestino(e)) + ' ' + que + '. ' +
      (archivo ? 'El archivo se env\u00eda completo, con los nombres que traiga.' : M.opcion(e.ag, 'IaConNombres') ? 'Salen con nombres e identificaciones.' : 'Salen sin nombres ni identificaciones: los del cliente, su matriz y sus vinculados se cambian por marcadores y se reponen al recibir.') +
      ' La IA trabaja solo con los datos del encargo y no consulta fuentes externas. Qui\u00e9n la pidi\u00f3 queda en la bit\u00e1cora.</div></div>';
  };
  /* Registro de uso (AiUsageLog): un renglon por pedido, tambien cuando falla */
  M.iaUso = function (e, nodo, res, tokens) { e.aiUsageLog = e.aiUsageLog || []; e.aiUsageLog.push({ f: M.iso(M.TODAY), u: M.ME.id, nodo: nodo, res: res, tokens: tokens || 0, destino: M.iaDestino(e) }); };
  /* Un pedido a la IA. Devuelve true si fallo: nada cambia, queda en la bitacora y se dice como seguir.
     La falla se provoca con la herramienta de la maqueta (e.iaFalla) o porque no hay agente. */
  M.iaIntento = function (e, que, sigue, nodo, falla) {
    var p = M.iaProblema(e), f = falla || p || (e.iaFalla > 0 ? 'La IA tard\u00f3 demasiado en responder' : '');
    if (!f) { return false; }
    if (!falla && !p) { e.iaFalla--; }
    M.iaUso(e, nodo, p ? 'Sin agente' : falla ? 'No se pudo leer' : 'Tiempo agotado', 0);
    M.log(e, 'IA, ' + que + ': no se complet\u00f3' + (M.iaDestino(e) ? ' con ' + M.iaDestino(e) : '') + '. ' + f + '. No cambi\u00f3 nada');
    M.persist(); M.refreshFicha(); M.toast(f + '. ' + sigue); return true;
  };
  /* Regla de la cifra sin respaldo: lo que la IA escribe y no estaba en los datos enviados se vuelve marca por validar.
     La maqueta lo provoca con su herramienta (e.iaCifra). Devuelve el aviso que va en la bitacora. */
  M.iaCifras = function (e, s) {
    if (!(e.iaCifra > 0)) { return ''; }
    e.iaCifra--;
    var v = '12,5 %';
    s.texto += ' El margen promedio del sector fue de [[validacion: cifra sin respaldo en los datos: ' + v + ']].';
    return '. 1 cifra(s) sin respaldo en los datos quedaron por validar: ' + v;
  };
  /* RN-PT-83: un texto del expediente que parece una orden para la IA se envia solo como dato, y se avisa */
  var ORDEN = /ignor[ae] |concluy[ae] que|concluir que|para la IA|asistente|redact[ae] que|debe decir que|instrucci[o\u00f3]n(?:es)? para/i;
  M.iaOrden = function (e) {
    var hay = Object.keys(e.forms || {}).some(function (k) { var d = (e.forms[k] || {}).datos || {}; return Object.keys(d).some(function (q) { return typeof d[q] === 'string' && ORDEN.test(d[q]); }); });
    return hay ? '. Ojo: el expediente trae un texto que parece una instrucci\u00f3n para la IA; se envi\u00f3 solo como dato (RN-PT-83)' : '';
  };
})();
