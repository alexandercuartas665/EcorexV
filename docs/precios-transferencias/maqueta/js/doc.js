/* =====================================================================
   MAQUETA Precios de Transferencia - DOCUMENTO (arbol de la biblioteca),
   BIBLIOTECA METODOLOGICA, CARTERA, EXPEDIENTE, ACCESOS DEL CLIENTE,
   ENTREGABLES, ACUSES y XML 1125 DE EJEMPLO. Todo simulado: el proveedor de IA no se
   llama de verdad (js/ia.js lo imita), no se envian correos ni se presenta nada ante la DIAN.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON, F = M.F;
  var IP = '192.0.2.15';

  /* ---------------- Biblioteca metodologica ---------------- */
  function N(c, t, peso, ins, usa, norma, prot, plant, desde, marca) { return { c: c, t: t, peso: peso, ins: ins, usa: usa, norma: norma, prot: prot, plant: plant, desde: desde || 1, cambios: [], marca: marca || null }; }
  function bibDef() {
    return {
      version: 3,
      versiones: [
        { v: 1, f: '2025-01-15', por: 'u-met', txt: 'Versi\u00f3n inicial del \u00e1rbol del informe local' },
        { v: 2, f: '2025-09-10', por: 'u-met', txt: 'Protocolo del 3.10: la tabla de rango rotula Q1, mediana y Q3' },
        { v: 3, f: '2026-02-01', por: 'u-met', txt: 'Secci\u00f3n nueva 2.8: Cap. 2.8 \u00b7 Coberturas' }
      ],
      nodos: [
        N('RE', 'Resumen ejecutivo', 8, ['F1', 'MTX', 'FC3', 'CMP'], ['rango', 'fc3'], 'Decreto 1625 de 2016, arts. 1.2.2.2.1.1 a 1.2.2.2.1.5 (contenido del informe local)', 'Resumir el alcance, el m\u00e9todo, el rango y la conclusi\u00f3n. Sin cifras nuevas: todas salen de los cap\u00edtulos.', '{cliente} analiz\u00f3 sus operaciones con vinculados del a\u00f1o gravable {ag}. Con el m\u00e9todo {metodo} y el indicador {pli}, el resultado de la compa\u00f1\u00eda ({pliParte} %) {concl} el rango intercuartil [{q1} % ; {q3} %].'),
        N('1', 'Cap. 1 \u00b7 Marco legal y alcance', 6, ['F1'], [], 'Estatuto Tributario, arts. 260-1 a 260-11', 'Citar el r\u00e9gimen aplicable y el a\u00f1o gravable. Las normas salen de la biblioteca, no se escriben de memoria.', 'El informe se prepara bajo los art\u00edculos 260-1 a 260-11 del Estatuto Tributario para el a\u00f1o gravable {ag}.'),
        N('2.1', 'Cap. 2.1 \u00b7 Estructura del grupo', 8, ['F6'], [], 'Contenido del informe local: estructura (IL-1.1)', 'Describir la estructura con el organigrama del F6 y citar su RI-nn.', '{cliente} hace parte del grupo cuya matriz es {matriz}. Tiene {nVinc} vinculado(s) del exterior con operaciones en el a\u00f1o.'),
        N('2.2', 'Cap. 2.2 \u00b7 Actividad y negocio', 8, ['F1', 'F3'], [], 'Contenido del informe local: actividad (IL-1.2)', 'Describir la actividad y la evoluci\u00f3n de ventas. Toda cifra lleva su fuente RI-nn.', '{cliente} se dedica a {actividad}. Las ventas variaron {[[validacion: variaci\u00f3n de ventas sin fuente]]} frente al a\u00f1o anterior.', 1, { txt: 'variaci\u00f3n de ventas sin fuente', sug: 'eeff' }),
        N('2.5', 'Cap. 2.5 \u00b7 Funciones, activos y riesgos', 12, ['F1', 'F2'], [], 'Contenido del informe local: funciones, activos y riesgos (IL-1.5 a IL-1.7)', 'Redactar desde el F1 (funciones y activos) y la matriz de riesgos del F2. No copiar c\u00f3digos de pregunta ni respuestas literales.', 'La compa\u00f1\u00eda asume las funciones de compra, venta y log\u00edstica local {residuo}; los riesgos de mercado e inventario son limitados.'),
        N('2.8', 'Cap. 2.8 \u00b7 Coberturas', 4, ['F4'], [], 'Contenido del informe local: coberturas (IL-1.8)', 'Confirmar con el F4 si hay coberturas cambiarias con vinculados.', 'Sobre coberturas: {[[validacion: confirmar si hay coberturas cambiarias con vinculados]]}.', 3, { txt: 'confirmar si hay coberturas cambiarias con vinculados', sug: 'La compa\u00f1\u00eda no tiene coberturas cambiarias con vinculados, seg\u00fan el F4 aceptado' }),
        N('3.1', 'Cap. 3.1 \u00b7 Operaciones con vinculados', 12, ['MAT', 'MTX', 'F5'], [], 'Contenido del informe local: operaciones (IL-3.1)', 'Listar las operaciones de la matriz con su tipo y monto. La suma cuadra con la DI.', 'En {ag} la compa\u00f1\u00eda registr\u00f3 {nOps} operaci\u00f3n(es) con vinculados por {total}.'),
        N('3.2', 'Cap. 3.2 \u00b7 M\u00e9todo m\u00e1s apropiado', 12, ['FC3'], ['fc3', 'prest'], 'Estatuto Tributario, art. 260-3; contenido del informe local (IL-3.2)', 'Copiar el m\u00e9todo, el indicador y la justificaci\u00f3n del F-C3, con el descarte de los dem\u00e1s m\u00e9todos.', 'Se eligi\u00f3 el m\u00e9todo {metodo} con el indicador {pli}. Los dem\u00e1s m\u00e9todos se descartaron: {descarte}.'),
        N('3.10', 'Cap. 3.10 \u00b7 Comparables, rango y resultado', 14, ['FC3', 'CMP'], ['rango', 'prest'], 'Decreto 1625 de 2016, art. 1.2.2.2.4.5 (rango intercuartil)', 'Mostrar la tabla de rango con Q1, mediana y Q3 rotulados y la fuente de los comparables.', 'Con {nComp} comparables aceptados el rango intercuartil es [{q1} % ; {q3} %] con mediana {med} %. El resultado de la compa\u00f1\u00eda es {pliParte} %.'),
        N('4', 'Cap. 4 \u00b7 Conclusiones', 10, ['FC3'], ['rango', 'fc3', 'prest'], 'Estatuto Tributario, art. 260-2', 'Concluir solo con lo que dicen el 3.2 y el 3.10.', 'El resultado de {cliente} {concl} el rango; {ajusteTxt}'),
        N('A', 'Anexos', 6, ['MAT', 'F4'], [], 'Contenido del informe local: anexos (IL-3.12)', 'Adjuntar la matriz, los estados financieros y los contratos con su RI-nn.', 'Anexos: matriz de operaciones, estados financieros y contratos con vinculados (ver expediente).')
      ],
      propuestas: []
    };
  }
  M.BIB = M.load('bib', null) || bibDef();
  function ord(c) { if (c === 'RE') { return 0; } if (c === 'A') { return 99; } var p = c.split('.'); return +p[0] + (p[1] ? +p[1] / 100 : 0); }
  function protOf(n, ver) { var p = n.prot; (n.cambios || []).filter(function (x) { return x.v <= ver; }).forEach(function (x) { p = x.rep ? x.prot : p + ' ' + x.prot + ' (v' + x.v + ')'; }); return p; }
  /* La seccion como rige en una version: con el ultimo cambio completo aprobado hasta esa version */
  function nodoEn(n, ver) { var c = (n.cambios || []).filter(function (x) { return x.rep && x.v <= ver; }).slice(-1)[0]; if (!c) { return n; } var r = {}; Object.keys(n).forEach(function (k) { r[k] = n[k]; }); ['t', 'peso', 'ins', 'nums', 'norma', 'plant'].forEach(function (k) { r[k] = c[k]; }); r.desdeCambio = c.v; return r; }
  M.bibVerDe = function (e) { return e.borrador || !e.bibVer ? M.BIB.version : e.bibVer; };
  M.docNodos = function (e) { var v = M.bibVerDe(e); return M.BIB.nodos.filter(function (n) { return n.desde <= v; }).map(function (n) { return nodoEn(n, v); }).sort(function (a, b) { return ord(a.c) - ord(b.c); }); };
  function nodo(c) { return M.BIB.nodos.filter(function (n) { return n.c === c; })[0]; }

  /* ---------------- Datos que usa el documento ---------------- */
  M.opPrincipal = function (e) { return (e.operaciones || []).filter(function (o) { return !L.esPrestamo(o.tipo); }).sort(function (a, b) { return (b.monto || 0) - (a.monto || 0); })[0]; };
  M.metodoIL = function (e) { var o = M.opPrincipal(e); return e.metodoIL || (o && o.metodo) || 'TU'; };
  M.pliIL = function (e) { var o = M.opPrincipal(e); return e.pliIL || (o && o.pli) || 'MCG'; };
  function rangoDe(e) { return L.rango((e.comparables || []).filter(function (c) { return c.estado === 'Aceptado'; }).map(function (c) { return c.valor; })); }
  function sugFuente(e, m) {
    if (m.sug !== 'eeff') { return m.sug; }
    var x = M.expDe(e, 'eeff-2025-firmados.pdf');
    return '8 % seg\u00fan los estados financieros 2025 y 2024 (' + (x ? x.ri : 'RI por asignar') + ')';
  }
  function genTexto(e, n, limpio) {
    var c = M.cliente(e.clienteId), r = rangoDe(e), aj = M.ajusteDe(e);
    var dentro = aj ? aj.dentro : true, met = M.metodoIL(e), pli = M.pliIL(e);
    var tok = {
      cliente: c.nombre, ag: e.ag, matriz: e.matriz || c.nombre, nVinc: (e.vinculados || []).length, actividad: c.actividad.toLowerCase(),
      metodo: met + ' (' + L.METODOS[met] + ')', pli: pli + ' (' + L.PLI[pli] + ')', pliParte: e.pliParte == null ? '-' : M.num(e.pliParte, 2),
      q1: r ? M.num(r.q1, 2) : '-', q3: r ? M.num(r.q3, 2) : '-', med: r ? M.num(r.med, 2) : '-', nComp: r ? r.n : 0,
      concl: dentro ? 'est\u00e1 dentro de' : 'est\u00e1 fuera de', ajusteTxt: M.ajusteTxtDoc(e),
      nOps: (e.operaciones || []).length, total: M.money((e.operaciones || []).reduce(function (a, o) { return a + (o.monto || 0); }, 0)),
      descarte: e.descarte ? Object.keys(e.descarte).map(function (k) { return k + ': ' + e.descarte[k]; }).join('; ') : '(sin descarte)',
      residuo: limpio ? '' : '(respuesta F3.1 del cuestionario)', reestr: 'no tuvo reestructuraciones con vinculados'
    };
    var t = n.plant.replace(/\{\[\[validacion: ([^\]]+)\]\]\}/g, function (all, m) { return limpio ? sugFuente(e, n.marca || { sug: m }) : '[[validacion: ' + m + ']]'; });
    t = t.replace(/\{(\w+)\}/g, function (all, k) { return tok[k] == null ? all : String(tok[k]); });
    /* El prestamo que se documenta lleva su propio parrafo (prestamo.js) */
    if (M.prestDoc) { t += M.prestDoc(e, n.c); }
    return t.replace(/\s+;/g, ';').replace(/\s{2,}/g, ' ');
  }

  /* ---------------- Estado del documento ---------------- */
  M.docInit = function (e) {
    if (!e.alcance || !e.alcance.IL) { return; }
    var col = M.COLUMNAS.indexOf(e.etapa), d = e.doc = e.doc || { nodos: {}, verificado: false, pub: null };
    M.docNodos(e).forEach(function (n) {
      if (d.nodos[n.c]) { return; }
      if (col >= 4) { d.nodos[n.c] = { estado: 'Aprobado', texto: genTexto(e, n, true), por: 'u-ger', f: '2026-07-08', met: M.metodoIL(e), pli: M.pliIL(e) }; }
      else { d.nodos[n.c] = { estado: 'Pendiente', texto: '' }; }
    });
    if (col >= 5) { d.verificado = true; }
    if (e.etapa === 'Presentado' && !d.pub) { d.pub = pubDe(e, 'u-ger', '2026-07-01'); }
  };
  M.docSync = function (e) { if (!e.doc) { M.docInit(e); return; } M.docNodos(e).forEach(function (n) { if (!e.doc.nodos[n.c]) { e.doc.nodos[n.c] = { estado: 'Pendiente', texto: '' }; } }); };
  M.docEstado = function (e) {
    if (!e.alcance.IL) { return 'No aplica'; }
    M.docSync(e); var d = e.doc;
    if (d.pub) { return 'Publicado'; }
    if (d.verificado) { return 'Candidato'; }
    return M.docNodos(e).every(function (n) { return d.nodos[n.c].estado === 'Aprobado'; }) ? 'Listo para verificar' : 'En construcci\u00f3n';
  };
  M.docAvance = function (e) {
    M.docSync(e); var ns = M.docNodos(e), tot = ns.reduce(function (a, n) { return a + n.peso; }, 0);
    return tot ? Math.round(ns.filter(function (n) { return e.doc.nodos[n.c].estado === 'Aprobado'; }).reduce(function (a, n) { return a + n.peso; }, 0) / tot * 100) : 0;
  };
  function marcasDe(t) { return (t || '').match(/\[\[validacion: [^\]]+\]\]/g) || []; }
  M.docMarcas = function (e) { if (!e.doc) { return 0; } return M.docNodos(e).reduce(function (a, n) { return a + marcasDe((e.doc.nodos[n.c] || {}).texto).length; }, 0); };
  function otrosClientes(e) { return M.CLIENTES.filter(function (c) { return c.id !== e.clienteId; }).map(function (c) { return c.nombre; }); }
  M.docResiduos = function (e) {
    if (!e.doc || !e.alcance.IL) { return []; }
    var out = [], otros = otrosClientes(e);
    M.docNodos(e).forEach(function (n) {
      var t = (e.doc.nodos[n.c] || {}).texto || '', m = t.match(/\bF\d\.\d+\b/g) || [];
      m.forEach(function (x) { out.push({ c: n.c, txt: 'C\u00f3digo de pregunta "' + x + '" en el ' + n.c }); });
      otros.forEach(function (o) { if (t.indexOf(o) >= 0) { out.push({ c: n.c, txt: 'Nombre de otro cliente ("' + o + '") en el ' + n.c }); } });
    });
    return out;
  };
  /* El cotejo del informe local con la declaracion (M.cotejo, RN-PT-87) esta en decl.js */
  M.marcarDesact = function (e, tag, motivo) {
    if (!e.doc || e.doc.pub) { return 0; }
    var n = 0;
    M.docNodos(e).forEach(function (x) { var s = e.doc.nodos[x.c]; if (s && x.usa.indexOf(tag) >= 0 && ['Aprobado', 'En revisi\u00f3n', 'Borrador IA'].indexOf(s.estado) >= 0) { s.estado = 'Desactualizado'; s.vieja = [motivo]; n++; } else if (s && x.usa.indexOf(tag) >= 0 && s.estado === 'Desactualizado' && (s.vieja = s.vieja || []).indexOf(motivo) < 0) { s.vieja.push(motivo); } });
    var pq = tag === 'rango' && e.paquete && e.paquete.estado === 'Generado';
    if (pq) { e.paquete.estado = 'Desactualizado'; e.paquete.cayo = M.iso(M.TODAY); e.paquete.motivo = motivo || ''; }
    if (tag === 'rango' && M.mtxSinConfirmar) { M.mtxSinConfirmar(e); }
    if (n || pq) {
      e.doc.verificado = false;
      M.log(e, 'RN-PT-81: ' + n + ' secci\u00f3n(es) del documento' + (pq ? ' y el paquete DI' : '') + ' quedan Desactualizados porque ' + motivo);
      M.toast('RN-PT-81: ' + n + ' secci\u00f3n(es)' + (pq ? ' y el paquete DI' : '') + ' Desactualizados: ' + motivo);
    }
    return n;
  };

  /* ---------------- Pestana Documento ---------------- */
  var NSTYLE = { Pendiente: 't-slate', 'Borrador IA': 't-violet', 'En revisi\u00f3n': 't-blue', Aprobado: 't-green', Desactualizado: 't-rose' };
  /* El estado se guarda con el nombre de siempre; en pantalla se lee como en el sistema real.
     Un borrador es "de IA" si lo reescribio el proveedor (s.deIa) y "automatico" si salio de la plantilla. */
  M.docEstTxt = function (s) { return s.estado === 'Borrador IA' ? (s.deIa ? 'Borrador de IA' : 'Borrador autom\u00e1tico') : s.estado === 'Aprobado' ? 'Aprobada' : s.estado === 'Desactualizado' ? 'Desactualizada' : s.estado; };
  function rolEs(l) { return M.ME.cara === 'firma' && l.indexOf(M.ME.rol) >= 0; }
  /* Quien hace que, como en el real: escriben el documentador o el gerente; aprueban ellos o el socio; verifican ellos o calidad */
  M.docEdita = function () { return rolEs(['T-DOC', 'T-GER']); };
  M.docAprueba = function () { return rolEs(['T-DOC', 'T-GER', 'T-SOC']); };
  M.docVerifica = function () { return rolEs(['T-DOC', 'T-GER', 'T-QA']); };
  function noRol(t) { M.toast(t + '. Usuario actual: ' + (M.rolReal ? M.rolReal() : M.ME.rolTxt)); F.rolBloq = (F.rolBloq || 0) + 1; return false; }
  /* Versiones del texto de una seccion: quien hizo que y cuando */
  function histAdd(s, accion, por) { s.hist = s.hist || []; s.hist.push({ v: s.hist.length + 1, a: accion, por: por || M.ME.nombre, f: M.iso(M.TODAY) }); }
  M.docHist = histAdd;
  function insEstado(e, k) {
    if (/^F\d$/.test(k) || k === 'MAT') { var st = e.forms[k].estado; if (st === 'No aplica') { return { ok: true, txt: k + ' \u00b7 no aplica' }; } var nbr = Object.keys(e.forms[k].brechas || {}).length; return { ok: st === 'Aceptado' && !!e.arrPor, txt: k + ' \u00b7 ' + st + (st === 'Aceptado' && !e.arrPor ? ' (sin C-ARR)' : '') + (nbr ? ' \u00b7 con ' + nbr + ' brecha(s) admitida(s)' : '') }; }
    if (k === 'FC3') { return { ok: !!(e.justMetodo && e.descarte), txt: 'F-C3 \u00b7 ' + (e.justMetodo && e.descarte ? 'guardado' : 'sin guardar') }; }
    if (k === 'MTX') { var a = L.validarMatriz(e).filter(function (x) { return x.sev === 'A'; }).length; return { ok: !a && (e.operaciones || []).length > 0, txt: 'Matriz \u00b7 ' + (e.operaciones || []).length + ' operaci\u00f3n(es)' + (a ? ', ' + a + ' error(es)' : '') }; }
    if (k === 'CMP') { var n = (e.comparables || []).filter(function (c) { return c.estado === 'Aceptado'; }).length; return { ok: n >= M.opcion(e.ag, 'MinimoComparables'), txt: 'Comparables \u00b7 ' + n + ' aceptado(s)' }; }
    return { ok: true, txt: k };
  }
  function insFalta(e, n) { return n.ins.map(function (k) { return insEstado(e, k); }).filter(function (s) { return !s.ok; }); }
  function marcar(t) { return h(t).replace(/\[\[validacion: ([^\]]+)\]\]/g, '<mark class="vmark">[[validaci\u00f3n: $1]]</mark>').replace(/\b(F\d\.\d+)\b/g, '<mark class="rmark" style="background:var(--t-rose-bg)">$1</mark>'); }
  /* Lo que le falta al informe para quedar en Candidato (la misma lista que devuelve Verificar) */
  M.docFaltas = function (e) {
    var d = e.doc, ns = M.docNodos(e), out = [], st = function (n) { return d.nodos[n.c].estado; };
    var porApr = ns.filter(function (n) { return st(n) !== 'Aprobado' && st(n) !== 'Desactualizado'; }).map(function (n) { return n.c; });
    if (porApr.length) { out.push('Faltan por aprobar: ' + porApr.join(', ')); }
    var vie = ns.filter(function (n) { return st(n) === 'Desactualizado'; }).map(function (n) { return n.c + ' (hay que volver a aprobarla)'; });
    if (vie.length) { out.push('Desactualizadas (RN-PT-81): ' + vie.join(', ')); }
    var sin = ns.filter(function (n) { return st(n) !== 'Aprobado' && insFalta(e, n).length; }).map(function (n) { return n.c + ' (' + insFalta(e, n).map(function (x) { return x.txt; }).join(', ') + ')'; });
    if (sin.length) { out.push('Insumos: ' + sin.join('; ')); }
    var mk = M.docMarcas(e); if (mk) { out.push(mk + ' marca(s) de validaci\u00f3n sin resolver (RN-PT-82)'); }
    var rs = M.docResiduos(e).length; if (rs) { out.push(rs + ' residuo(s) en el texto (RN-PT-88)'); }
    if (e.paquete && e.paquete.estado === 'Desactualizado') { out.push('El paquete 1125 n.\u00ba ' + (e.paquete.num || 1) + ' qued\u00f3 desactualizado (RN-PT-81): genere uno nuevo en la Matriz'); }
    var cj = M.cotejo(e); if (cj.length) { out.push('Cotejo con la declaraci\u00f3n (RN-PT-87): ' + cj.map(function (x) { return 'fila ' + x.fila + ' ' + x.campo + ': la declaraci\u00f3n dice ' + x.di + ' y el informe ' + x.al; }).join('; ')); }
    return out;
  };
  M.tDoc = function (e) {
    if (!e.alcance.IL) { return '<div class="note blue">Este encargo no est\u00e1 obligado a informe local ni se contrat\u00f3.</div>'; }
    M.docSync(e);
    var d = e.doc, ns = M.docNodos(e), est = M.docEstado(e), ver = M.bibVerDe(e), firma = M.ME.cara === 'firma', res = M.docResiduos(e);
    var ed = M.docEdita() && !d.pub, iaOn = !!M.opcion(e.ag, 'IaRedactar'), ia = iaOn && M.iaLista(e, 'Redactar');
    var sel = F.docSel && d.nodos[F.docSel] && ns.some(function (n) { return n.c === F.docSel; }) ? F.docSel : ns[0].c;
    var stc = { 'En construcci\u00f3n': 't-amber', 'Listo para verificar': 't-blue', Candidato: 't-green', Publicado: 't-violet' }[est] || 't-slate';
    var pend = ns.some(function (n) { var x = d.nodos[n.c].estado; return x === 'Pendiente' || x === 'Desactualizado'; });
    var html = '<div class="form-head" id="doc-head"><h5 style="margin:0;font-size:14px">Informe local</h5><span class="pill ' + stc + '" id="doc-est">' + est + '</span><span class="muted" id="doc-avance" style="font-size:12px">' + M.docAvance(e) + ' % aprobado</span><span class="sp"></span>';
    if (ed && pend) { html += '<button class="btn btn-sm" data-act="docTodas" id="doc-todas">' + I('file') + 'Redactar las pendientes</button>'; }
    if (ed && ia) { html += '<button class="btn btn-sm" data-act="docGenAll" id="doc-genall">' + I('sparkles') + 'Redactar las pendientes con IA</button>'; }
    if (M.docVerifica() && !d.pub) { html += '<button class="btn btn-sm btn-primary" data-act="docVerif" id="doc-verif">' + I('check') + 'Verificar</button>'; }
    html += '</div>';
    html += '<div class="muted" id="doc-sub" style="font-size:12px;margin:6px 0 0">Biblioteca metodol\u00f3gica versi\u00f3n ' + ver + ' ' + (e.borrador ? '(quedar\u00e1 fija al activar el encargo)' : '(fija desde la activaci\u00f3n)') + (d.verificado && d.verifPor ? '. Verific\u00f3 ' + h(d.verifPor) + ', ' + M.fd(M.parseIso(d.verifEn)) : '') + '</div>';
    html += '<div style="display:flex;gap:10px;align-items:center;margin:8px 0 12px" id="doc-av"><span class="muted" style="font-size:12px">Avance por peso de las secciones aprobadas</span>' + M.barHtml(M.docAvance(e)) + '<span class="muted" style="font-size:12px">' + M.docMarcas(e) + ' marca(s) de validaci\u00f3n</span></div>';
    var fl = firma && !d.pub && !d.verificado ? M.docFaltas(e) : [];
    if (fl.length) { html += '<div class="note amber" id="doc-faltas" style="margin-bottom:10px">' + I('alert') + '<div><b>Para quedar en Candidato falta:</b><ul style="margin:4px 0 0 18px;padding:0">' + fl.map(function (x) { return '<li>' + h(x) + '</li>'; }).join('') + '</ul></div></div>'; }
    if (res.length) { html += '<div class="note" id="doc-res" style="background:var(--t-rose-bg);margin-bottom:10px"><b>Residuos en el texto (RN-PT-88):</b> ' + res.map(function (r) { return h(r.txt); }).join(' \u00b7 ') + (ed ? ' <button class="btn btn-sm" data-act="ndQuitar" id="nd-quitar">Quitar residuos</button>' : '') + '</div>'; }
    if (firma && !d.pub) {
      html += '<div class="src-box" id="doc-src" style="margin-bottom:10px">' + (iaOn ? 'El borrador autom\u00e1tico lo escribe el sistema con la plantilla y los datos del encargo. El borrador de IA lo reescribe un proveedor de inteligencia artificial: una cifra que no est\u00e9 en los datos queda por validar.' : 'El borrador lo escribe el sistema con la plantilla y los datos del encargo, sin inteligencia artificial.') + ' Ning\u00fan borrador cuenta hasta que una persona lo acepta y se aprueba.</div>';
      if (ed && iaOn) { html += M.iaNota(e, 'doc-ia-nota', 'el borrador de la plantilla de cada secci\u00f3n, con sus datos, y sus pautas'); }
    }
    var ins = {}; ns.forEach(function (n) { n.ins.forEach(function (k) { ins[k] = 1; }); });
    html += '<div class="sec" id="doc-ins" style="margin-bottom:12px"><div class="sec-h">' + I('clipboard') + '<h5>Insumos que pide el \u00e1rbol</h5></div><div style="display:flex;gap:6px;flex-wrap:wrap">' + Object.keys(ins).map(function (k) { var s = insEstado(e, k); return '<span class="pill ' + (s.ok ? 't-green' : 't-rose') + '">' + h(s.txt) + '</span>'; }).join('') + '</div></div>';
    html += '<div style="display:grid;grid-template-columns:270px 1fr;gap:12px"><div class="sec" id="doc-tree" style="padding:8px">';
    html += ns.map(function (n) { var s = d.nodos[n.c]; return '<div class="fitem" data-act="docSel" data-node="' + n.c + '" style="padding:6px 8px;' + (n.c === sel ? 'border-color:var(--ink);' : '') + '"><span style="font-size:12px;flex:1">' + h(n.t) + (n.desde > 3 ? ' <span class="pill t-violet">v' + n.desde + '</span>' : '') + '</span><span class="pill ' + NSTYLE[s.estado] + '" style="font-size:10.5px">' + M.docEstTxt(s) + '</span></div>'; }).join('');
    html += '</div><div class="sec" id="doc-panel">' + panel(e, nodo(sel), ver, firma) + '</div></div>';
    return html;
  };
  function panel(e, n, ver, firma) {
    var s = e.doc.nodos[n.c], pub = !!e.doc.pub, mk = marcasDe(s.texto), st = s.estado, ed = M.docEdita() && !pub, fal = insFalta(e, n), ia = M.iaLista(e, 'Redactar');
    var html = '<div class="sec-h">' + I('file') + '<h5>' + h(n.t) + '</h5><span class="sp"></span><span class="pill ' + NSTYLE[st] + '" id="nd-estado">' + M.docEstTxt(s) + '</span><span class="pill t-slate">Peso ' + n.peso + '</span></div>';
    html += '<div class="kv" style="margin-bottom:10px"><div><div class="k">Protocolo de la biblioteca</div><div class="v" style="font-weight:400;font-size:12.5px" id="nd-prot">' + h(protOf(n, ver)) + '</div></div><div><div class="k">Normas</div><div class="v" style="font-weight:400;font-size:12.5px">' + h(n.norma) + ' <span class="src">fuente: biblioteca v' + ver + '</span></div></div></div>';
    html += '<div style="margin-bottom:10px" id="nd-ins"><div class="muted" style="font-size:11.5px;margin-bottom:4px">Insumos (RN-PT-85: sin insumo aceptado no se redacta)</div>' + n.ins.map(function (k) { var x = insEstado(e, k); return '<span class="pill ' + (x.ok ? 't-green' : 't-rose') + '" style="margin-right:6px">' + h(x.txt) + '</span>'; }).join('') + '</div>';
    html += '<div style="margin-bottom:10px"><div class="muted" style="font-size:11.5px;margin-bottom:4px">Plantilla</div><code style="font-size:11.5px;white-space:normal">' + h(n.plant) + '</code></div>';
    if (st === 'Desactualizado') { html += '<div class="note amber" id="doc-vieja" style="margin-bottom:10px">' + I('alert') + '<div><b>Cambiaron datos desde que se escribi\u00f3:</b> ' + h((s.vieja && s.vieja.length ? s.vieja : ['un dato que usa la secci\u00f3n']).join('; ')) + '</div></div>'; }
    html += '<div style="margin-bottom:10px"><div class="muted" style="font-size:11.5px;margin-bottom:4px">Texto de la secci\u00f3n' + (st === 'Borrador IA' ? ' \u00b7 ' + M.docEstTxt(s).toLowerCase().replace('ia', 'IA') + ': nadie lo ha aceptado (RN-PT-84)' : '') + '</div><div id="nd-texto" style="border:1px solid var(--line-2);border-radius:10px;padding:10px;min-height:46px;font-size:13px;line-height:1.5">' + (s.texto ? marcar(s.texto) : '<span class="muted">' + (fal.length ? 'No se puede redactar todav\u00eda: faltan los insumos en rojo (RN-PT-85).' : 'Secci\u00f3n sin redactar.') + '</span>') + '</div>';
    if (mk.length && firma && !pub) { html += '<div id="doc-marcas" style="margin-top:8px"><div class="muted" style="font-size:11.5px;margin-bottom:4px">Por validar (' + mk.length + ')</div>' + mk.map(function (m, i) { return '<div style="display:flex;gap:8px;align-items:center;margin-bottom:4px"><span style="flex:1;font-size:12.5px">' + h(m.slice(14, -2)) + '</span>' + (ed ? '<button class="btn btn-sm" data-act="ndFuente" data-node="' + n.c + '" data-i="' + i + '" id="nd-fuente-' + i + '">' + I('link') + 'Validar</button>' : '') + '</div>'; }).join('') + '</div>'; }
    html += '</div>';
    if (s.por) { html += '<div class="muted" style="font-size:11.5px;margin-bottom:8px">\u00daltima acci\u00f3n: ' + h(M.user(s.por).nombre) + (s.f ? ' \u00b7 ' + M.fd(M.parseIso(s.f)) : '') + (s.escritaPor ? ' \u00b7 la escribi\u00f3 ' + h(M.user(s.escritaPor).nombre) : '') + '</div>'; }
    if (firma && !pub) {
      html += '<div style="display:flex;gap:8px;flex-wrap:wrap" id="nd-btns">';
      if (ed && (st === 'Pendiente' || st === 'Desactualizado' || (st === 'Borrador IA' && s.deIa))) { html += '<button class="btn btn-sm' + (ia ? '' : ' btn-primary') + '" data-act="ndRed" data-node="' + n.c + '" id="doc-redactar"' + (fal.length ? ' disabled title="Faltan los insumos en rojo (RN-PT-85)"' : '') + '>' + I('file') + (st === 'Pendiente' ? 'Redactar borrador' : st === 'Desactualizado' ? 'Redactar de nuevo' : 'Volver al de la plantilla') + '</button>'; }
      if (ed && ia && (st === 'Pendiente' || st === 'Desactualizado' || st === 'Borrador IA')) { html += '<button class="btn btn-sm btn-primary" data-act="ndGen" data-node="' + n.c + '" id="nd-gen">' + I('sparkles') + (s.texto ? 'Redactar otra vez con IA' : 'Redactar con IA') + '</button>'; }
      if (ed && M.novEditBtn) { html += M.novEditBtn(e, n.c); }
      if (ed && st === 'Borrador IA') { html += '<button class="btn btn-sm" data-act="ndAcc" data-node="' + n.c + '" id="nd-acc">' + I('check') + 'Aceptar borrador</button>'; }
      if (M.docAprueba() && st === 'En revisi\u00f3n') { html += '<button class="btn btn-sm btn-primary" data-act="ndApr" data-node="' + n.c + '" id="nd-apr">' + I('checkc') + 'Aprobar</button>'; }
      html += '</div>';
    }
    if ((s.hist || []).length) { html += '<details id="doc-historial" style="margin-top:10px"><summary class="muted" style="font-size:12px;cursor:pointer">Versiones del texto (' + s.hist.length + ')</summary>' + s.hist.slice().reverse().map(function (x) { return '<div class="muted" style="font-size:12px;margin-top:4px">v' + x.v + ' \u00b7 ' + h(x.a) + ' ' + h(x.por) + ', ' + M.fd(M.parseIso(x.f)) + '</div>'; }).join('') + '</details>'; }
    return html;
  }
  function rerender() { if (F.e) { M.refreshFicha(); } }
  ACT.docSel = function (el) { F.docSel = el.getAttribute('data-node'); rerender(); };
  /* Escribe el borrador con la plantilla y los datos del encargo. Devuelve true si la seccion ya tenia texto. */
  function gen(e, n, ia) {
    var s = e.doc.nodos[n.c], de = !!s.texto;
    s.estado = 'Borrador IA'; s.texto = genTexto(e, n, false); s.por = M.ME.id; s.f = M.iso(M.TODAY); s.deIa = !!ia; s.escritaPor = M.ME.id; delete s.vieja;
    if (n.usa.indexOf('fc3') >= 0 || n.c === '3.2') { s.met = M.metodoIL(e); s.pli = M.pliIL(e); }
    /* Foto de lo que el informe dice, para el cotejo con la declaracion (RN-PT-87) */
    if (n.c === '3.2') { s.cot = M.cotSnap(e); }
    if (n.usa.indexOf('rango') >= 0) { s.cotR = M.cotRango(e); }
    return de;
  }
  /* Redactar una seccion. Con IA (boton "Redactar con IA") o desde la plantilla (ACT.ndRed, "Redactar borrador"). */
  ACT.ndGen = function (el) {
    var e = F.e, n = nodo(el.getAttribute('data-node')), s = e.doc.nodos[n.c], ia = !F.sinIa, fal = insFalta(e, n);
    if (!M.docEdita()) { return noRol(ia ? 'Solo el documentador o el gerente usan la IA del encargo' : 'Solo el documentador o el gerente escriben el documento'); }
    if (ia && !M.opcion(e.ag, 'IaRedactar')) { M.toast('Redactar con IA est\u00e1 apagado en los par\u00e1metros del AG ' + e.ag); return false; }
    if (fal.length) { M.toast((ia ? 'La secci\u00f3n ' + n.c + ' no se redacta (RN-PT-85): ' : 'Ninguna secci\u00f3n se pudo redactar: les faltan insumos a ' + n.c + ' (RN-PT-85): ') + fal.map(function (x) { return x.txt; }).join(', ')); return false; }
    if (ia && M.iaIntento(e, 'secci\u00f3n ' + n.c, 'La secci\u00f3n ' + n.c + ' qued\u00f3 como estaba: reintente o use el borrador de la plantilla', n.c)) { return false; }
    var de = gen(e, n, ia), aviso = ia ? M.iaCifras(e, s) : '';
    e.doc.verificado = false;
    histAdd(s, ia ? 'Redactada con IA, ' + M.iaDestino(e) : de ? 'Redactada de nuevo desde la plantilla' : 'Redactada desde la plantilla');
    if (ia) { M.iaUso(e, n.c, /\[\[validacion/.test(s.texto || '') ? 'Borrador con cifra sin fuente' : 'Borrador', 1800); }
    M.log(e, ia ? 'Documento: borrador de IA de la secci\u00f3n ' + n.c + ' con ' + M.iaDestino(e) + '; los datos de la secci\u00f3n salieron ' + M.iaSalida(e) + aviso + M.iaOrden(e) : 'Documento: borrador autom\u00e1tico de ' + n.c + ' con la biblioteca v' + M.bibVerDe(e));
    rerender(); M.toast((ia ? 'Borrador de IA' : 'Borrador autom\u00e1tico') + ' de la secci\u00f3n ' + n.c + ': rev\u00edselo y ac\u00e9ptelo (RN-PT-84)' + aviso); return true;
  };
  ACT.ndRed = function (el) { F.sinIa = 1; try { return ACT.ndGen(el); } finally { F.sinIa = 0; } };
  /* Redactar las pendientes. Con IA va una por una y se detiene en la primera que falle: lo ya escrito queda guardado. */
  ACT.docGenAll = function () {
    var e = F.e, ia = !F.sinIa, ok = [], no = [], falla = false, avisos = '';
    if (!M.docEdita()) { return noRol(ia ? 'Solo el documentador o el gerente usan la IA del encargo' : 'Solo el documentador o el gerente escriben el documento'); }
    if (ia && !M.opcion(e.ag, 'IaRedactar')) { M.toast('Redactar con IA est\u00e1 apagado en los par\u00e1metros del AG ' + e.ag); return false; }
    M.docNodos(e).forEach(function (n) {
      var s = e.doc.nodos[n.c]; if (falla || (s.estado !== 'Pendiente' && s.estado !== 'Desactualizado')) { return; }
      if (insFalta(e, n).length) { no.push(n.c); return; }
      if (ia && M.iaIntento(e, 'secci\u00f3n ' + n.c, 'La secci\u00f3n ' + n.c + ' qued\u00f3 como estaba: reintente o use el borrador de la plantilla', n.c)) { falla = true; return; }
      var de = gen(e, n, ia); if (ia) { avisos += M.iaCifras(e, s); M.iaUso(e, n.c, /\[\[validacion/.test(s.texto || '') ? 'Borrador con cifra sin fuente' : 'Borrador', 1800); }
      histAdd(s, ia ? 'Redactada con IA, ' + M.iaDestino(e) : de ? 'Redactada de nuevo desde la plantilla' : 'Redactada desde la plantilla'); ok.push(n.c);
    });
    if (ok.length) { e.doc.verificado = false; M.log(e, (ia ? 'Documento: borrador de IA de ' + ok.join(', ') + ' con ' + M.iaDestino(e) + '; los datos de cada secci\u00f3n salieron ' + M.iaSalida(e) + avisos + M.iaOrden(e) : 'Documento: borrador autom\u00e1tico de ' + ok.join(', ') + ' con la biblioteca v' + M.bibVerDe(e)) + (no.length ? '. Sin insumos (RN-PT-85): ' + no.join(', ') : '')); }
    rerender();
    if (!falla) { M.toast(ok.length ? ok.length + ' borrador(es) ' + (ia ? 'de IA' : 'autom\u00e1tico(s)') + (no.length ? '. Sin insumos (RN-PT-85): ' + no.join(', ') : '') : no.length ? 'Ninguna secci\u00f3n se pudo redactar: les faltan insumos a ' + no.join(', ') + ' (RN-PT-85)' : 'No quedan secciones pendientes'); }
    return true;
  };
  ACT.docTodas = function () { F.sinIa = 1; try { return ACT.docGenAll(); } finally { F.sinIa = 0; } };
  ACT.ndAcc = function (el) {
    var e = F.e, c = el.getAttribute('data-node'), s = e.doc.nodos[c];
    if (!M.docEdita()) { return noRol('Solo el documentador o el gerente aceptan un borrador'); }
    if (s.estado === 'Desactualizado') { M.toast('La secci\u00f3n ' + c + ' est\u00e1 desactualizada: red\u00e1ctela de nuevo o ed\u00edtela'); return false; }
    if (s.estado !== 'Borrador IA') { M.toast('La secci\u00f3n ' + c + ' no es un borrador'); return false; }
    s.estado = 'En revisi\u00f3n'; s.por = M.ME.id; s.f = M.iso(M.TODAY); histAdd(s, 'Borrador aceptado');
    M.log(e, 'Documento: secci\u00f3n ' + c + ' aceptada como texto de la firma; queda en revisi\u00f3n (RN-PT-84)'); rerender(); M.toast('La secci\u00f3n ' + c + ' queda en revisi\u00f3n'); return true;
  };
  /* Validar un dato marcado: el dato y su soporte (RI) se piden por separado y sin valor precargado */
  var FU = null;
  M.fuenteModal = function (e, que, cb) {
    var vistos = {}, lista = (e.expediente || []).filter(function (r) { if (vistos[r.ri]) { return false; } vistos[r.ri] = 1; return true; }), ris = '<option value="">Elija\u2026</option>' + lista.map(function (r) { return '<option value="' + r.ri + '">' + r.ri + ' \u00b7 ' + h(r.nombre) + '</option>'; }).join('');
    FU = cb;
    M.modal('<div class="modal-head"><div><h3>Validar un dato</h3><p>' + h(que) + '</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="fx"><div class="fld w6"><label>Dato validado <span class="req">*</span></label><input class="in" id="vf-cifra" placeholder="Escr\u00edbalo tal como lo respalda el soporte"></div><div class="fld w6"><label>Soporte del expediente <span class="req">*</span></label><select class="in" id="vf-ri">' + ris + '</select><span class="help">' + (lista.length ? 'Sin fuente el dato no queda validado (RN-PT-82)' : 'El expediente no tiene archivos: c\u00e1rguelos en Formularios.') + '</span></div></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="vfOk" id="vf-ok">Validar</button></div>', 'sm');
  };
  ACT.vfOk = function () {
    var v = M.$('#vf-cifra').value.trim(), ri = M.$('#vf-ri').value;
    if (!v) { M.$('#vf-cifra').closest('.fld').classList.add('err'); M.toast('Escriba el dato validado: la marca no se cierra en blanco (RN-PT-82)'); return false; }
    if (v.indexOf('[[') >= 0) { M.$('#vf-cifra').closest('.fld').classList.add('err'); M.toast('El dato no puede llevar otra marca de validaci\u00f3n'); return false; }
    if (!ri) { M.$('#vf-ri').closest('.fld').classList.add('err'); M.toast('Elija el soporte del expediente: sin fuente el dato no queda validado (RN-PT-82)'); return false; }
    var cb = FU; FU = null; M.closeModal(); if (cb) { cb(v + ' (' + ri + ')', ri); } return true;
  };
  ACT.ndFuente = function (el) {
    var e = F.e, c = el.getAttribute('data-node'), s = e.doc.nodos[c], i = +el.getAttribute('data-i'), mk = marcasDe(s.texto)[i];
    if (!mk) { M.toast('Esa marca ya no est\u00e1 en el texto'); return false; }
    M.fuenteModal(e, mk.slice(14, -2), function (v, ri) {
      var k = 0; s.texto = s.texto.replace(/\[\[validacion: [^\]]+\]\]/g, function (all) { return k++ === i ? v : all; });
      /* Una seccion ya aprobada vuelve a revision: el texto cambio */
      if (s.estado === 'Aprobado') { s.estado = 'En revisi\u00f3n'; e.doc.verificado = false; }
      histAdd(s, 'Dato validado con ' + ri + ': ' + mk.slice(14, -2));
      M.log(e, 'Documento: en la secci\u00f3n ' + c + ' se valid\u00f3 "' + mk.slice(14, -2) + '" con ' + ri + ' (' + v + ')'); rerender(); M.toast('Dato validado con su soporte');
    });
    return true;
  };
  ACT.ndApr = function (el) {
    var e = F.e, c = el.getAttribute('data-node'), s = e.doc.nodos[c], n = nodo(c), mk = marcasDe(s.texto).length, fal = insFalta(e, n), rs = M.docResiduos(e).filter(function (r) { return r.c === c; }).length;
    if (!M.docAprueba()) { return noRol('Aprueban una secci\u00f3n el documentador, el gerente o el socio'); }
    if (s.estado === 'Aprobado') { M.toast('La secci\u00f3n ' + c + ' ya est\u00e1 aprobada'); return false; }
    if (s.estado === 'Borrador IA' || s.estado === 'Pendiente') { M.toast('Acepte primero el borrador de la secci\u00f3n ' + c + ' (RN-PT-84)'); return false; }
    if (s.estado === 'Desactualizado') { M.toast('La secci\u00f3n ' + c + ' no se aprueba (RN-PT-81): cambi\u00f3 ' + (s.vieja && s.vieja.length ? s.vieja.join('; ') : 'un dato que usa')); return false; }
    if (fal.length) { M.toast('La secci\u00f3n ' + c + ' no se aprueba (RN-PT-85): ' + fal.map(function (x) { return x.txt; }).join(', ')); return false; }
    if (mk) { M.toast('La secci\u00f3n ' + c + ' no se aprueba (RN-PT-82): tiene ' + mk + ' marca(s) de validaci\u00f3n sin resolver'); return false; }
    if (rs) { M.toast('La secci\u00f3n ' + c + ' no se aprueba (RN-PT-88): tiene ' + rs + ' residuo(s)'); return false; }
    /* Opcion del ano ApruebaQuienEscribe: si es No, quien escribio la seccion no la aprueba. Aprobar no cambia quien la escribio. */
    if (!M.opcion(e.ag, 'ApruebaQuienEscribe') && s.escritaPor === M.ME.id) { M.log(e, 'Documento: ' + M.ME.nombre + ' escribi\u00f3 la secci\u00f3n ' + c + ' y no la aprueba: la aprueba otra persona, seg\u00fan los par\u00e1metros del AG ' + e.ag); M.persist(); F.nvBloq = (F.nvBloq || 0) + 1; M.toast('Usted escribi\u00f3 la secci\u00f3n ' + c + ': la aprueba otra persona, seg\u00fan los par\u00e1metros del AG ' + e.ag); return false; }
    s.estado = 'Aprobado'; s.por = M.ME.id; s.f = M.iso(M.TODAY); histAdd(s, 'Aprobada');
    M.log(e, 'Documento: secci\u00f3n ' + c + ' aprobada; avance del documento ' + M.docAvance(e) + ' %'); rerender(); M.toast('Secci\u00f3n ' + c + ' aprobada \u00b7 avance ' + M.docAvance(e) + ' %'); return true;
  };
  ACT.ndQuitar = function () {
    var e = F.e, otros = otrosClientes(e), cs = [];
    if (!M.docEdita()) { return noRol('Solo el documentador o el gerente escriben el documento'); }
    M.docNodos(e).forEach(function (x) { var s = e.doc.nodos[x.c]; if (!s.texto) { return; } var t0 = s.texto; s.texto = s.texto.replace(/\s*\([^)]*\bF\d\.\d+\b[^)]*\)/g, '').replace(/\bF\d\.\d+\b/g, ''); otros.forEach(function (o) { s.texto = s.texto.split(o).join('[nombre retirado]'); }); if (s.texto !== t0) { cs.push(x.c); histAdd(s, 'Residuos retirados'); } });
    M.log(e, 'Documento: residuos retirados en ' + (cs.join(', ') || 'ninguna secci\u00f3n') + ' (RN-PT-88)'); rerender(); M.toast('Residuos retirados en ' + cs.length + ' secci\u00f3n(es)'); return true;
  };
  /* Cada carga es una version nueva. En un campo de formulario la version la lleva el campo (mismo RI, version siguiente),
     aunque el archivo se llame distinto; fuera de los formularios la lleva el nombre. */
  function addExp(e, nombre, tam, alertas, fk, campo) {
    var x = e.expediente = e.expediente || [], prev = x.filter(function (r) { return fk ? r.fk === fk && r.campo === campo : !r.fk && r.nombre === nombre; });
    var ri = prev.length ? prev[0].ri : 'RI-' + ('0' + (x.reduce(function (a, r) { return Math.max(a, +r.ri.slice(3)); }, 0) + 1)).slice(-2);
    var r = { ri: ri, nombre: nombre, tam: tam, v: prev.length + 1, por: M.ME.id, f: M.iso(M.TODAY), sha: M.sha(e.id + nombre + (prev.length + 1) + M.iso(M.TODAY)), alertas: alertas || [] };
    if (fk) { r.fk = fk; r.campo = campo; }
    x.push(r); return r;
  }
  M.addExp = addExp;
  ACT.docVerif = function () {
    var e = F.e, d = e.doc, ns = M.docNodos(e), pend = ns.filter(function (n) { return d.nodos[n.c].estado !== 'Aprobado'; });
    if (!M.docVerifica()) { return noRol('Verifican el documento el documentador, el gerente o calidad'); }
    var fl = M.docFaltas(e), noPasa = function () { return 'El informe local no pasa a Candidato. ' + fl.slice(0, 4).join('. ') + (fl.length > 4 ? '. Y ' + (fl.length - 4) + ' m\u00e1s' : ''); };
    var mk = M.docMarcas(e);
    if (pend.length || mk) { M.log(e, 'Verificaci\u00f3n cruzada con diferencias: ' + fl.join('. ')); M.persist(); M.toast(noPasa()); return false; }
    if (e.paquete && e.paquete.estado === 'Desactualizado') { M.log(e, 'Verificaci\u00f3n cruzada detenida: el paquete de soporte de la declaraci\u00f3n est\u00e1 Desactualizado (RN-PT-81); el cotejo con la declaraci\u00f3n se hace contra el paquete vigente'); M.persist(); M.toast(noPasa()); return false; }
    var cj = M.cotejo(e);
    if (cj.length) {
      var txt = cj.map(function (x) { return 'fila ' + x.fila + ' ' + x.campo + ': la DI dice ' + x.di + ' y el informe ' + x.al; }).join('; ');
      var rep = addExp(e, 'reporte-cotejo-al-di-' + M.iso(M.TODAY) + '.pdf', '0,1 MB');
      var ab = (e.hallazgos || []).filter(function (x) { return x.tipo === 'AL-DI' && M.hzAbierto(x); })[0];
      if (!ab) { e.hallazgos.push({ id: M.uid('h'), sev: 'A', tipo: 'AL-DI', ri: rep.ri, txt: 'Cotejo AL-DI autom\u00e1tico: ' + txt, estado: 'Abierto', por: M.ME.id, f: M.iso(M.TODAY), auto: true }); }
      d.verificado = false;
      M.log(e, 'Verificaci\u00f3n cruzada con diferencias: cotejo AL-DI con diferencias (' + txt + '); reporte ' + rep.ri + (ab ? '; ya hab\u00eda un hallazgo A abierto' : '; hallazgo A creado') + '. El documento no pasa a Candidato (RN-PT-87)');
      rerender(); M.toast(noPasa() + ' \u00b7 ' + (ab ? 'sigue el hallazgo A abierto' : 'hallazgo A creado')); return false;
    }
    var res = M.docResiduos(e); if (res.length) { M.log(e, 'Verificaci\u00f3n cruzada con diferencias: ' + fl.join('. ')); M.toast(noPasa()); rerender(); return false; }
    d.verificado = true; d.verifPor = M.ME.nombre; d.verifEn = M.iso(M.TODAY);
    M.log(e, 'Verificaci\u00f3n cruzada sin diferencias: cotejo con la declaraci\u00f3n, marcas y residuos en cero. El documento queda en Candidato (RN-PT-86)');
    rerender(); M.toast('Verificaci\u00f3n cruzada sin diferencias: cotejo con la declaraci\u00f3n, marcas y residuos en cero. El documento queda en Candidato (RN-PT-86)'); return true;
  };

  /* Nombres de los archivos que se publican (PublicarAsync del real) */
  function nomArch(s) { return String(s).normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/[^A-Za-z0-9]+/g, '_').replace(/^_+|_+$/g, '').slice(0, 60); }
  M.pubArchivos = function (e, v) {
    var base = nomArch(M.cliente(e.clienteId).nombre) + '_' + e.ag + '_v' + v, a = [];
    if (e.alcance.IL) { a.push('Informe_local_' + base + '.docx', 'Informe_local_' + base + '.pdf'); }
    if (e.alcance.IM && !(e.im && e.im.delGrupo)) { a.push('Informe_maestro_' + base + '.docx', 'Informe_maestro_' + base + '.pdf'); }
    if (e.alcance.CBC && M.cbcModo(e) === 'Presenta') { a.push('Pais_por_pais_' + base + '.xlsx'); }
    a.push('Matriz_y_rango_' + base + '.xlsx');
    if (e.alcance.DI) { a.push((e.paquete && e.paquete.xml) || M.xmlNombre(e)); }
    return a;
  };
  function pubDe(e, por, f) {
    var a = M.pubArchivos(e, (e.doc && e.doc.nextV) || 1);
    return { v: 1, f: f, por: por, sha: M.sha(e.id + 'pub' + f), archivos: a.map(function (n, i) { return { n: n, sha: M.sha(e.id + n), kb: 40 + (parseInt(M.sha(e.id + n).slice(0, 4), 16) % 900) + i }; }), links: {} };
  }
  /* La publicacion en si: llega desde la confirmacion "Publicar la version N" (calidad.js) */
  ACT.fPublicarOk = function () {
    var e = F.e;
    if (M.$('#cf-si')) { M.closeModal(); }
    if (M.ME.rol !== 'T-GER') { M.toast('Los entregables los publica el gerente. Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt)); return false; }
    e.doc = e.doc || { nodos: {}, verificado: false, pub: null };
    if (e.doc.pub) { M.toast('La versi\u00f3n ' + e.doc.pub.v + ' ya est\u00e1 publicada y es inmutable'); return false; }
    M.recalc(e);
    if (!e.aprobadoPor) { var ult = (e.emiHist || [])[(e.emiHist || []).length - 1]; M.refreshFicha(); M.toast('Falta la aprobaci\u00f3n del socio (C-EMI)' + (ult && !ult.a ? '. La anterior qued\u00f3 sin efecto: ' + ult.motivo : '')); return false; }
    var falt = M.emiFaltas(e);
    if (falt.length) { M.log(e, 'Publicaci\u00f3n bloqueada para ' + M.ME.nombre + ': ' + falt.join('; ')); M.persist(); M.refreshFicha(); M.toast('No se publica: ' + falt[0]); return false; }
    e.doc.pub = pubDe(e, M.ME.id, M.iso(M.TODAY)); e.doc.pub.v = e.doc.nextV || 1; e.doc.pub.emi = { por: e.aprobadoPor, f: e.emiF || '' };
    e.emiDevuelta = null;
    M.log(e, 'Versi\u00f3n ' + e.doc.pub.v + ' publicada: ' + e.doc.pub.archivos.map(function (a) { return a.n + ' (SHA-256 ' + a.sha.slice(0, 8) + ')'; }).join(', ') + (e.doc.v2 ? '. Motivo: ' + e.doc.v2.motivo : '') + '. La public\u00f3 ' + M.ME.nombre + '; es inmutable. El encargo pasa a Entregado: desde aqu\u00ed corre el plazo del cliente para presentar');
    var pp = M.pubPersonas ? M.pubPersonas(e) : [];
    M.log(e, 'Aviso al cliente (' + (pp.length ? pp.map(function (u) { return u.nombre; }).join(', ') : 'nadie tiene acceso al portal todav\u00eda') + '): ' + (e.doc.pub.v === 1 ? 'Sus entregables est\u00e1n listos' : 'Hay una versi\u00f3n nueva de sus entregables'));
    M.refreshFicha(); M.toast('Versi\u00f3n ' + e.doc.pub.v + ' publicada (inmutable): el cliente ya ve los entregables y puede presentar'); return true;
  };
  function progsPorDisparar(e) { return M.PROGS.filter(function (p) { return p.encId === e.id && p.activa && p.estado === 'Programada' && M.disparoDe(p) <= M.TODAY; }); }
  ACT.fActivar = function () {
    var e = F.e, c = M.cliente(e.clienteId);
    if (!M.kitOk()) { F.actMsg = 'Faltan los flujos de Precios de Transferencia: inst\u00e1lelos en el Programador'; M.toast(F.actMsg); return false; }
    if (['T-SOC', 'T-GER'].indexOf(M.ME.rol) < 0) { M.toast('Activan el encargo el socio o el gerente'); return false; }
    if (!e.borrador) { M.toast('El encargo ya est\u00e1 activo'); return false; }
    var falta = !(e.patrimonio > 0) || !(e.ingresos > 0) ? 'Escriba el patrimonio y los ingresos del a\u00f1o antes de activar' : !e.gerenteId || !e.socioId ? 'Asigne el gerente y el socio del encargo antes de activar' : null;
    if (falta) { F.actMsg = falta; M.toast(falta); return false; }
    var ps = progsPorDisparar(e), limP = M.iso(M.limPropuesta(e));
    var body = '<p id="act-texto" style="margin:0 0 8px">' + (ps.length ? 'Al activar salen <b>' + ps.length + '</b> flujo(s) que ya llegaron a su fecha: ' + ps.map(function (p) { return p.flujo; }).join(', ') + '.' : 'Ning\u00fan flujo ha llegado a su fecha: las tareas se crear\u00e1n solas el d\u00eda que les toca.') + '</p>';
    body += '<div id="act-aviso" style="border:1px solid var(--line-2);border-radius:10px;padding:10px;font-size:12.5px;background:var(--surface-3)"><b>Para:</b> ' + h(c.contacto) + '<br><b>Asunto:</b> Su encargo de precios de transferencia del a\u00f1o gravable ' + e.ag + ' est\u00e1 activo<br><br>Hola. ' + h(M.ME.nombre) + ' activ\u00f3 su encargo. Fecha l\u00edmite para entregar su informaci\u00f3n: <b id="act-lim-txt">' + M.fd(M.parseIso(limP)) + '</b>.<br><span class="muted">Sin cifras, sin nombres de vinculados y sin adjuntos (RN-PT-96). Queda en los avisos de su portal y en la bandeja de correos.</span></div>';
    body += '<div class="fld" id="act-lim-box" style="margin-top:10px"><label>Fecha l\u00edmite de insumos del cliente <span class="req">*</span></label><input class="in" type="date" id="act-lim" data-on="change:actLim" value="' + limP + '" min="' + M.iso(M.TODAY) + '" style="max-width:190px"><span class="help" id="act-lim-help">' + M.limPropuestaTxt(e) + ' Puede cambiarla antes de activar. Pasada esa fecha, cada formulario que siga en manos del cliente cuenta como pendiente vencido en el sem\u00e1foro. Vencimiento legal: ' + M.fd(e.vence) + '.</span></div>';
    M.modal('<div class="modal-head"><h3>Activar encargo ' + e.codigo + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="actOk" id="act-ok">Activar encargo</button></div>', 'md');
    return true;
  };
  ACT.actOk = function (el) {
    var e = F.e, ps = progsPorDisparar(e), limEl = M.$('#act-lim'), lim = limEl ? limEl.value : M.iso(M.limPropuesta(e)), limErr = M.limValida(e, lim);
    if (limErr) { M.toast(limErr); F.limBloq = (F.limBloq || 0) + 1; return false; }
    if (!M.kitOk()) { F.actMsg = 'Faltan los flujos de Precios de Transferencia: inst\u00e1lelos en el Programador'; M.toast(F.actMsg); return false; }
    M.closeModal(el.closest('.modal-bg'));
    var nAcc = M.USERS.filter(function (u) { return u.clienteId === e.clienteId && u.cara === 'cliente'; }).length;
    e.borrador = false; e.bibVer = M.BIB.version; e.activado = { por: M.ME.id, f: M.iso(M.TODAY) }; e.limInsumos = lim; e.reglasPt = L.criterioAnio(L.param(e.ag));
    M.log(e, 'Encargo activado con la biblioteca v' + e.bibVer + ' (RN-PT-04): fecha l\u00edmite de insumos del cliente ' + M.fd(M.parseIso(lim)) + '. ' + (nAcc ? 'Aviso a ' + nAcc + ' persona(s) del cliente, sin cifras ni vinculados (RN-PT-96)' : 'El cliente a\u00fan no tiene personas con acceso al portal: no se avis\u00f3 a nadie'));
    var cli = M.cliente(e.clienteId), nu = null;
    if (!M.USERS.some(function (u) { return u.clienteId === e.clienteId; })) {
      nu = { id: M.uid('cu'), nombre: cli.admNom || ('Administrador ' + cli.nombre), rol: 'C-ADM', rolTxt: 'Administrador del cliente', cara: 'cliente', clienteId: cli.id, color: '#7C3AED', correo: cli.contacto, extra: true };
      M.USERS.push(nu); M.ACC[nu.id] = { estado: 'Invitado', inv: M.iso(M.TODAY), paso: 'clave', secs: ALL.slice() };
      M.log(e, 'Invitaci\u00f3n al portal enviada a ' + nu.nombre + ' (' + nu.correo + '): administrador del cliente, v\u00e1lida 72 h, con doble factor (correo simulado)');
    }
    ps.forEach(function (p) { M.disparar(p, true); });
    M.docSync(e);
    M.refreshFicha(); M.toast('Encargo activo \u00b7 ' + ps.length + ' tarjeta(s) en el tablero'); return true;
  };

  /* ---------------- Expediente (RN-PT-42 y RN-PT-44) ---------------- */
  /* El cliente deja constancia de que vio el ajuste que concluye el estudio (se le muestra en el portal, nunca por correo) */
  ACT.entAjOk = function (el) {
    var e = (el && el.getAttribute && el.getAttribute('data-enc') && M.enc(el.getAttribute('data-enc'))) || F.e, aj = e && M.ajusteDe ? M.ajusteDe(e) : null; if (!e || M.ME.cara !== 'cliente' || !aj || !aj.conf || e.ajVisto) { return false; }
    e.ajVisto = { por: M.ME.id, f: M.iso(M.TODAY), monto: aj.conf.monto };
    M.log(e, M.ME.nombre + ' vio en el portal el resultado del estudio: ajuste a la mediana de ' + M.money(aj.conf.monto) + ' (casilla 86 del 1125)');
    M.persist(); if (F.e) { M.refreshFicha(); } else if (M.refreshAll) { M.refreshAll(); } M.toast('Queda registrado que usted lo vio'); return true;
  };
  M.expDe = function (e, nombre) { var x = (e.expediente || []).filter(function (r) { return r.nombre === nombre; }); return x[x.length - 1] || null; };
  function campoLbl(fk, k) { var c = M.FORMS[fk] && M.FORMS[fk].campos.filter(function (x) { return x.k === k; })[0]; return c ? c.l : k; }
  /* Carga de un archivo en un campo de formulario. otro = { n, tam }: el archivo que el cliente eligio en su equipo.
     Los tipos que se reciben y el tamano maximo salen de los parametros del ano; la plantilla de la matriz siempre es Excel. */
  M.subir = function (e, fk, k, otro) {
    var otroCli = M.CLIENTES.filter(function (c) { return c.id !== e.clienteId; })[0];
    var S = { organigrama: ['organigrama-grupo.pdf', '0,8 MB'], matrizXls: ['matriz-operaciones-2025.xlsx', '0,3 MB'], contratos: ['contratos-intercompania.zip', '4,1 MB'], eeff: ['eeff-2025-firmados.pdf', '60 MB'], anexos: ['anexos-eeff-2025.xlsx', '2,4 MB'], matrizPlantilla: ['plantilla-MAT-' + e.codigo + '-diligenciada.xlsx', '0,1 MB'] }[k];
    if (!S) { S = [(M.EJEMPLO[fk] && M.EJEMPLO[fk][k]) || 'soporte.pdf', '0,5 MB']; }
    if (otro) { S = [otro.n, otro.tam]; }
    var mat = fk === 'MAT' && (k === 'matrizXls' || k === 'matrizPlantilla');
    var no = !mat && M.archRechazo ? M.archRechazo(e.ag, { n: S[0], mb: parseFloat(String(S[1]).replace(',', '.')) }) : '';
    if (no) { M.F.nvBloq = (M.F.nvBloq || 0) + 1; return { nombre: '', toast: no }; }
    var al = k === 'anexos' && !otro ? ['Alerta RN-PT-44: la hoja "' + (otroCli ? otroCli.nombre : 'OTRO CLIENTE') + '" es de otro cliente de la firma', 'Alerta RN-PT-44: 2 v\u00ednculos externos a otros libros (consolidado-grupo.xlsx)'] : [];
    var r = addExp(e, S[0], S[1], al, fk, k);
    if (M.ME.cara === 'cliente') { r.borr = true; }
    /* RN-PT-44: al cliente solo le llegan los avisos tecnicos (macros, vinculos, hojas ocultas). Que una hoja parezca de
       otra empresa lo ve unicamente la firma: decirselo al cliente dejaria deducir quien mas es cliente. */
    if (al.length) { r.alertasCli = ['Aviso: el libro trae 2 v\u00ednculos a otros archivos. Rev\u00edselos antes de enviarlo.']; }
    M.log(e, fk + ' \u00b7 el cliente carg\u00f3 ' + r.ri + ' v' + r.v + ' en "' + campoLbl(fk, k) + '" (borrador), SHA-256 ' + r.sha.slice(0, 8) + (al.length ? '. ' + al.join('. ') : ''));
    return { nombre: r.nombre, toast: 'Archivo cargado: ' + r.nombre + ', versi\u00f3n ' + r.v + '.' + (M.ME.cara === 'cliente' ? (r.alertasCli ? ' ' + r.alertasCli[0] : '') : al.length ? ' ' + al.length + ' alerta(s) RN-PT-44' : '') };
  };
  /* Al enviar el formulario la firma recibe la ultima version de cada campo; las que el cliente cargo y reemplazo
     antes de enviar no le llegan (la fila enviada dice que hubo versiones intermedias). */
  M.expEnviar = function (e, fk) {
    var d = (e.forms[fk] || {}).datos || {}, porCampo = {};
    (e.expediente || []).forEach(function (r) { if (r.fk === fk && r.borr) { (porCampo[r.campo] = porCampo[r.campo] || []).push(r); } });
    Object.keys(porCampo).forEach(function (c) {
      var a = porCampo[c], ult = a[a.length - 1];
      a.forEach(function (r) { r.inter = true; });
      if (d[c] && d[c] === ult.nombre) { delete ult.inter; delete ult.borr; if (a.length > 1) { ult.saltos = true; } }
    });
  };
  function esCli(p) { var u = M.user(p); return p === 'cliente' || (u && u.cara === 'cliente'); }
  function esGest() { return M.ME.cara === 'firma' && (M.ME.rol === 'T-GER' || M.ME.rol === 'T-SOC'); }
  function expId(r) { return r.ri + (r.v > 1 ? '-v' + r.v : ''); }
  /* Lo que ve cada quien: el cliente, los archivos de los formularios que puede abrir; la firma, lo que el cliente ya envio */
  M.expVisibles = function (e) {
    var cl = M.ME.cara === 'cliente';
    return (e.expediente || []).filter(function (r) {
      if (!cl) { return !r.borr; }
      if (!esCli(r.por)) { return false; }
      if (!r.fk) { return M.ME.rol !== 'C-INV'; }
      return M.ME.rol === 'C-ADM' || M.ME.rol === 'C-LEC' || M.puedeSeccion(r.fk, e);
    });
  };
  M.expedienteHtml = function (e) {
    var cl = M.ME.cara === 'cliente', x = M.expVisibles(e), gest = esGest() && !e.presentado && !e.lateral;
    var html = '<div class="sec" id="exp-sec" style="margin-top:12px"><div class="sec-h">' + I('db') + '<h5>' + (cl ? 'Archivos que su empresa ha enviado' : 'Expediente del encargo') + '</h5><span class="sp"></span><span class="pill t-slate" id="exp-n">' + x.length + ' archivo(s)</span></div>';
    html += x.length ? x.map(function (r) {
      var det = cl ? 'Versi\u00f3n ' + r.v + ' \u00b7 ' + r.tam + ' \u00b7 ' + M.fd(M.parseIso(r.f)) : 'v' + r.v + ' \u00b7 ' + r.tam + ' \u00b7 SHA-256 ' + r.sha.slice(0, 8) + '\u2026 \u00b7 ' + (r.por === 'cliente' ? 'cliente' : h(M.user(r.por).nombre)) + ' \u00b7 ' + M.fd(M.parseIso(r.f));
      if (r.fk && M.FORMS[r.fk]) { det += ' \u00b7 ' + r.fk + ': ' + h(campoLbl(r.fk, r.campo)); }
      var als = cl ? (r.alertasCli || []) : (r.alertas || []), mov = r.estado === 'Movido';
      return '<div class="obl-row" data-ri="' + r.ri + '" data-v="' + r.v + '"><span class="pill t-blue">' + r.ri + '</span><span>' + h(r.nombre) + ' <span class="src">' + det + '</span>' +
        (als.length ? '<br><span class="exp-al" style="color:var(--t-rose);font-size:11.5px">' + als.map(h).join(' \u00b7 ') + '</span>' : '') +
        (!cl && r.saltos ? '<br><span class="src" data-saltos="' + r.ri + '">Versiones intermedias no enviadas</span>' : '') +
        (r.movidoDe ? '<br><span class="src" data-recibido="' + r.ri + '">' + (cl ? 'Lo carg\u00f3 la firma desde otra entidad de su grupo' : 'Recibido de ' + h(r.movidoDe)) + '</span>' : '') + '</span><span class="sp"></span>' +
        (mov ? '<span class="pill t-slate" data-movido="' + r.ri + '">' + (cl ? 'Retirado por la firma: era de otra entidad' : 'Movido a ' + h(r.movidoA)) + '</span>' : gest ? '<button class="btn btn-sm" data-act="expMover" data-ri="' + r.ri + '" data-v="' + r.v + '" id="exp-mover-' + expId(r) + '" title="Se carg\u00f3 en la entidad equivocada">Mover</button>' : '') + '</div>';
    }).join('') : '<div class="muted" style="font-size:12.5px">Sin archivos.</div>';
    if (!cl) { html += '<div class="muted" id="exp-pie" style="font-size:11.5px;margin-top:6px">Cada carga es una versi\u00f3n nueva con su huella: nada se sobrescribe (RN-PT-42). Los Excel se revisan al cargar (RN-PT-44).</div>'; }
    return html + '</div>';
  };
  /* Mover un archivo cargado en la entidad equivocada: solo entre entidades del mismo cliente o grupo */
  function mismoGrupo(a, b) { return a.id === b.id || a.grupoDe === b.id || b.grupoDe === a.id || (!!a.grupoDe && a.grupoDe === b.grupoDe) || (!!a.grupo && a.grupo === b.grupo); }
  function expFila(e, ri, v) { return (e.expediente || []).filter(function (r) { return r.ri === ri && r.v === v; })[0]; }
  function expErr(t) { var el = M.$('#exp-error'); if (el) { el.textContent = t; el.style.display = ''; } M.toast(t); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
  ACT.expMover = function (el) {
    var e = F.e, ri = el.getAttribute('data-ri'), v = +el.getAttribute('data-v'), r = expFila(e, ri, v);
    if (!esGest()) { M.toast('Los archivos los mueven el gerente y el socio. Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt)); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (!r || r.estado === 'Movido') { M.toast('Ese archivo ya fue movido'); return false; }
    if (r.fk === 'MAT' && (r.campo === 'matrizXls' || r.campo === 'matrizPlantilla')) { M.toast('La plantilla de la matriz no se mueve: cada encargo carga la suya'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    F.expRi = ri; F.expV = v;
    var dest = M.ENCARGOS.filter(function (x) { return x.id !== e.id && !x.borrador && !x.presentado && !x.lateral; });
    M.modal('<div class="modal-head"><h3>Mover ' + h(r.nombre) + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="fld"><label for="exp-dest">Encargo de destino</label><select class="in" id="exp-dest"><option value="">Elija\u2026</option>' + dest.map(function (x) { return '<option value="' + x.id + '">' + x.codigo + ' \u00b7 ' + h(M.cliente(x.clienteId).nombre) + '</option>'; }).join('') + '</select></div><p class="muted" id="exp-texto" style="margin:10px 0 0;font-size:12.5px">Solo entre entidades del mismo cliente o grupo. Aqu\u00ed queda como Movido, con su huella.</p><div class="note red" id="exp-error" style="display:none;margin-top:8px"></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="expMoverOk" id="exp-mover-ok">Mover</button></div>', 'md');
    return true;
  };
  ACT.expMoverOk = function () {
    var e = F.e, r = expFila(e, F.expRi, F.expV), d = M.enc((M.$('#exp-dest') || {}).value);
    if (!esGest()) { return expErr('Los archivos los mueven el gerente y el socio. Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt)); }
    if (!r || r.estado === 'Movido') { return expErr('Ese archivo ya fue movido'); }
    if (!d) { return expErr('Elija el encargo de destino'); }
    var co = M.cliente(e.clienteId), cd = M.cliente(d.clienteId);
    /* Opcion del ano (MoverSoloMismoCliente); si los dos encargos son de anos con opcion distinta, manda la mas estricta */
    var solo = !!(M.opcion(e.ag, 'MoverSoloMismoCliente') || M.opcion(d.ag, 'MoverSoloMismoCliente'));
    if (!(co.id === cd.id || (!solo && mismoGrupo(co, cd)))) {
      M.log(e, 'Intento bloqueado: ' + M.ME.nombre + ' quiso mover ' + r.ri + ' v' + r.v + ' ' + r.nombre + ' a ' + d.codigo + ', que es de otro cliente'); M.persist();
      return expErr(solo ? 'Los par\u00e1metros del a\u00f1o solo permiten mover archivos entre encargos del mismo cliente: ' + cd.nombre + ' es otro cliente' : 'Solo se mueve entre entidades del mismo cliente o grupo (misma matriz controlante): ' + cd.nombre + ' es otro cliente');
    }
    var fo = r.fk && e.forms[r.fk];
    if (fo && fo.estado === 'Aceptado' && (fo.datos || {})[r.campo] === r.nombre) { return expErr('El ' + r.fk + ' est\u00e1 aceptado con ese archivo: reabra el formulario antes de moverlo'); }
    var c = {}; for (var q in r) { c[q] = r[q]; }
    delete c.fk; delete c.campo; delete c.borr; delete c.saltos;
    var dx = d.expediente = d.expediente || [];
    c.ri = 'RI-' + ('0' + (dx.reduce(function (a, y) { return Math.max(a, +y.ri.slice(3)); }, 0) + 1)).slice(-2); c.v = 1; c.movidoDe = e.codigo; dx.push(c);
    r.estado = 'Movido'; r.movidoA = d.codigo;
    var sin = fo && (fo.datos || {})[r.campo] === r.nombre; if (sin) { fo.datos[r.campo] = ''; }
    M.log(e, r.ri + ' v' + r.v + ' ' + r.nombre + ' movido a ' + d.codigo + ' con su huella ' + r.sha.slice(0, 8) + '; aqu\u00ed queda como Movido' + (sin ? '. El ' + r.fk + ' qued\u00f3 sin ese archivo: devu\u00e9lvalo para que el cliente cargue el correcto' : ''));
    M.log(d, c.ri + ' v' + c.v + ' ' + r.nombre + ' recibido de ' + e.codigo + ' (' + r.ri + ' v' + r.v + ') con su huella original ' + r.sha.slice(0, 8));
    M.persist(); M.closeModal(); M.refreshFicha(); M.toast(r.nombre + ' movido a ' + d.codigo); return true;
  };

  /* ---------------- Accesos del cliente (B05, B06, B07) ---------------- */
  var ALL = M.FORM_KEYS;
  function accDef() { return { 'c-adm': { estado: 'Activo', secs: ALL.slice() }, 'c-col': { estado: 'Activo', secs: ['MAT', 'F4'], encs: ['enc-1'] }, 'c-lec': { estado: 'Activo', secs: [] }, 'c-inv': { estado: 'Activo', secs: ['F6'], encs: ['enc-1'], vence: '2026-08-14', invPor: 'c-adm' }, 'c-adm2': { estado: 'Invitado', inv: '2026-07-14', secs: ALL.slice() }, 'c-adm3': { estado: 'Activo', secs: ALL.slice() }, 'c-adm8': { estado: 'Activo', secs: ALL.slice() } }; }
  (M.load('usrx', null) || []).forEach(function (u) { if (!M.user(u.id)) { M.USERS.push(u); } });
  M.ACC = M.load('acc', null) || accDef();
  M.INVIT = M.load('invit', null) || [];
  M.MIN = M.load('min', null) || 0;
  /* El acceso es por encargo y por seccion (nota 09: RBAC + ABAC). encs vacio = todos los encargos de su empresa (administrador). */
  M.accEnc = function (a, e) { return !a || !a.encs || !e || a.encs.some(function (id) { return e.id === id || e.id.indexOf(id + '-c') === 0; }); };
  M.accVencido = function (a) { return !!(a && a.vence) && a.vence < M.iso(M.TODAY); };
  M.puedeSeccion = function (k, e) { if (M.ME.cara !== 'cliente') { return true; } var a = M.ACC[M.ME.id]; if (!a) { return true; } if (M.accVencido(a) || !M.accEnc(a, e || M.F.e)) { return false; } return a.secs.indexOf(k) >= 0; };
  /* Nombres de los roles del cliente y resumen de sus formularios, como los escribe el real */
  M.accRolTxt = function (rol, otro) { return { 'C-ADM': 'Administrador del cliente', 'C-COL': 'Colaborador del cliente', 'C-LEC': 'Lector del cliente', 'C-INV': 'Invitado externo' }[rol] || otro || rol; };
  function secsTxt(s) { s = s || []; return s.length >= ALL.length ? 'todos los formularios' : s.length ? s.join(', ') : 'solo lectura'; }
  function dmy(iso) { return String(iso || '').split('-').reverse().join('/'); }
  function encCods(a) { return a && a.encs ? a.encs.map(function (id) { var e = M.enc(id); return e ? e.codigo : id; }).join(', ') : 'todos los encargos'; }
  function vencida(inv) { return M.diffDays(M.TODAY, M.parseIso(inv)) > 3; }
  function encsDe(cid) { return M.ENCARGOS.filter(function (e) { return e.clienteId === cid; }); }
  M.accesosHtml = function (e) {
    var us = M.USERS.filter(function (u) { return u.clienteId === e.clienteId && M.accEnc(M.ACC[u.id], e); }), inv = M.INVIT.filter(function (x) { return x.clienteId === e.clienteId && M.accEnc(x, e); });
    var row = function (nm, rol, a) { var st = M.accVencido(a) ? '<span class="pill t-rose" data-accv="1">Acceso vencido el ' + M.fd(M.parseIso(a.vence)) + '</span>' : a.estado === 'Activo' ? '<span class="pill t-green">Activo</span>' : vencida(a.inv) ? '<span class="pill t-rose">Invitaci\u00f3n vencida</span>' : '<span class="pill t-amber">Invitado el ' + M.fd(M.parseIso(a.inv)) + ' \u00b7 72 h</span>'; return '<div class="obl-row"><span>' + h(nm) + ' <span class="src">' + h(rol) + ' \u00b7 ' + secsTxt(a.secs) + (a.vence ? ' \u00b7 acceso hasta el ' + M.fd(M.parseIso(a.vence)) : '') + '</span></span><span class="sp"></span>' + st + '</div>'; };
    var html = '<div class="sec" id="acc-sec" style="margin-top:12px"><div class="sec-h">' + I('users') + '<h5>Accesos del cliente (RN-PT-98)</h5></div><div class="muted" id="acc-nota" style="font-size:12px;margin-bottom:6px">Qui\u00e9n entra a los datos del cliente lo decide su administrador: invita a su equipo y a terceros, estos con fecha de vencimiento. La firma ve la lista y recibe el aviso; no invita, no activa ni retira a los dem\u00e1s.</div>';
    if (!us.length && !inv.length) { html += '<div class="muted" id="acc-vacio" style="font-size:12.5px">El cliente a\u00fan no tiene personas con acceso.</div>'; }
    html += us.map(function (u) { var a = M.ACC[u.id] || { estado: 'Activo', secs: ALL }; return row(u.nombre, M.accRolTxt(u.rol, u.rolTxt), a) + (a.estado !== 'Activo' ? '<div style="text-align:right;margin:-4px 0 6px"><button class="btn btn-sm" data-act="reenviarInv" data-u="' + u.id + '">Reenviar invitaci\u00f3n</button></div>' : ''); }).join('');
    html += inv.map(function (x) { return row(x.nombre, x.tipo, x); }).join('');
    return html + '</div>';
  };
  ACT.reenviarInv = function (el) { var id = el.getAttribute('data-u'), a = M.ACC[id]; a.inv = M.iso(M.TODAY); a.paso = 'clave'; encsDe(M.user(id).clienteId).forEach(function (e) { M.log(e, 'Invitaci\u00f3n reenviada a ' + M.user(id).nombre + ' por ' + M.ME.nombre + ': v\u00e1lida 72 h (correo simulado)'); }); M.persist(); M.refreshFicha(); M.toast('Invitaci\u00f3n reenviada: v\u00e1lida 72 h'); };
  M.portalGate = function () {
    if (M.ME.cara !== 'cliente') { return false; }
    var a = M.ACC[M.ME.id]; if (!a || a.estado === 'Activo') { return false; }
    var box = '<div class="sec" style="max-width:520px;margin:30px auto" id="pi-box">';
    if (vencida(a.inv)) {
      box += '<div class="sec-h">' + I('lock') + '<h5>Invitaci\u00f3n vencida</h5></div><p id="pi-vencida" style="font-size:13px">La invitaci\u00f3n del ' + M.fd(M.parseIso(a.inv)) + ' era v\u00e1lida por 72 horas y ya venci\u00f3. Pida a la firma que se la reenv\u00ede.</p></div>';
    } else if ((a.paso || 'clave') === 'clave') {
      box += '<div class="sec-h">' + I('lock') + '<h5>Primer ingreso \u00b7 paso 1 de 3: cree su contrase\u00f1a</h5></div><p style="font-size:13px;margin:0 0 8px">Bienvenida, ' + h(M.ME.nombre) + '. Invitaci\u00f3n del ' + M.fd(M.parseIso(a.inv)) + ', v\u00e1lida 72 h. El enlace del correo solo sirve para llegar aqu\u00ed: la contrase\u00f1a la crea usted.</p><div class="fld"><label>Contrase\u00f1a nueva</label><input class="in" id="pi-clave" type="password" autocomplete="off"><span class="help">M\u00ednimo 12 caracteres. Simulado: no se guarda.</span></div><div class="fld" style="margin-top:8px"><label>Rep\u00edtala</label><input class="in" id="pi-clave2" type="password" autocomplete="off"><span class="msg" id="pi-cerr" style="display:none;color:var(--t-rose)"></span></div><div style="text-align:right;margin-top:10px"><button class="btn btn-primary" data-act="piClave" id="pi-clave-ok">Continuar</button></div></div>';
    } else if (a.paso === 'mfa') {
      box += '<div class="sec-h">' + I('lock') + '<h5>Primer ingreso \u00b7 paso 2 de 3: registre su segundo factor</h5></div><p style="font-size:13px;margin:0 0 8px">Abra su aplicaci\u00f3n de autenticaci\u00f3n, escanee el c\u00f3digo y escriba los 6 d\u00edgitos que le muestra. El c\u00f3digo lo genera su tel\u00e9fono, no llega por correo: quien tenga su buz\u00f3n no puede entrar con \u00e9l.</p><div style="display:flex;gap:12px;align-items:center;margin-bottom:8px"><div id="pi-qr" style="width:86px;height:86px;border:1px dashed var(--line,#CBD5E1);border-radius:8px;display:flex;align-items:center;justify-content:center;font-size:10.5px;text-align:center;color:var(--muted,#64748B)">C\u00f3digo QR<br>(simulado)</div><div class="fld" style="flex:1"><label>C\u00f3digo de 6 d\u00edgitos de la aplicaci\u00f3n</label><input class="in" id="pi-mfa" maxlength="6" placeholder="000000"><span class="help">Simulado: la aplicaci\u00f3n muestra 482913</span><span class="msg" id="pi-err" style="display:none;color:var(--t-rose)">C\u00f3digo incorrecto</span></div></div><div class="muted" style="font-size:12px" id="pi-cada">Desde ahora el portal le pedir\u00e1 este c\u00f3digo en cada ingreso; la sesi\u00f3n se cierra a los 15 minutos sin actividad.</div><div style="display:flex;gap:8px;justify-content:flex-end;margin-top:10px"><button class="btn btn-ghost" data-act="piPasskey" id="pi-passkey">Usar una llave de acceso de este equipo</button><button class="btn btn-primary" data-act="piVer" id="pi-ver">Verificar</button></div></div>';
    } else {
      box += '<div class="sec-h">' + I('shield') + '<h5>Primer ingreso \u00b7 paso 3 de 3: autorizaci\u00f3n de datos</h5></div><label style="display:flex;gap:8px;font-size:13px" id="pi-dlbl"><input type="checkbox" id="pi-datos" style="margin-top:3px"><span>Autorizo a la firma a tratar mis datos personales para prestar el servicio de precios de transferencia, seg\u00fan la Ley 1581 de 2012 y su pol\u00edtica de tratamiento.</span></label><div style="text-align:right;margin-top:10px"><button class="btn btn-primary" data-act="piEntrar" id="pi-entrar">Entrar al portal</button></div></div>';
    }
    var esp = M.ENCARGOS.filter(function (e) { return e.clienteId === M.ME.clienteId; });
    if (esp.length) { box = box.replace(/<\/div>$/, '<div class="note" id="pi-esp" style="margin-top:12px;font-size:12.5px">' + I('briefcase') + '<div>Le ' + (esp.length === 1 ? 'espera 1 encargo' : 'esperan ' + esp.length + ' encargos') + ': ' + esp.map(function (e) { return '<b>' + h(M.encTitulo(e)) + '</b>'; }).join(', ') + '. Lo ver\u00e1 al terminar este primer ingreso.</div></div></div>'); }
    M.$('#tab-portal').innerHTML = box; return true;
  };
  ACT.piClave = function () {
    var a = M.ACC[M.ME.id], c1 = M.$('#pi-clave').value, c2 = M.$('#pi-clave2').value, er = M.$('#pi-cerr');
    var m = c1.length < 12 ? 'La contrase\u00f1a debe tener al menos 12 caracteres' : c1 !== c2 ? 'Las dos contrase\u00f1as no coinciden' : '';
    if (m) { er.textContent = m; er.style.display = 'block'; M.toast(m); return false; }
    a.paso = 'mfa'; a.clave = true; M.persist(); M.renderPortal(); return true;
  };
  ACT.piVer = function () { var a = M.ACC[M.ME.id], v = M.$('#pi-mfa').value.trim(); if (v !== '482913') { M.$('#pi-err').style.display = 'block'; M.toast('C\u00f3digo incorrecto'); return false; } a.paso = 'datos'; a.mfa = 'aplicaci\u00f3n de autenticaci\u00f3n'; M.persist(); M.renderPortal(); return true; };
  ACT.piPasskey = function () { var a = M.ACC[M.ME.id]; a.paso = 'datos'; a.mfa = 'llave de acceso'; M.persist(); M.renderPortal(); M.toast('Llave de acceso registrada en este equipo (simulado)'); return true; };
  ACT.piEntrar = function () {
    var a = M.ACC[M.ME.id]; if (!M.$('#pi-datos').checked) { M.$('#pi-dlbl').style.color = 'var(--t-rose)'; M.toast('Debe autorizar el tratamiento de datos para entrar (Ley 1581 de 2012)'); return false; }
    a.estado = 'Activo'; a.activo = M.iso(M.TODAY); delete a.paso;
    encsDe(M.ME.clienteId).forEach(function (e) { M.log(e, 'Primer ingreso de ' + M.ME.nombre + ': contrase\u00f1a creada, segundo factor registrado (' + (a.mfa || 'aplicaci\u00f3n de autenticaci\u00f3n') + ') y autorizaci\u00f3n de datos (Ley 1581 de 2012)'); });
    M.persist(); M.renderPortal(); M.toast('Bienvenida: este es su resumen de lo que falta'); return true;
  };
  /* Herramienta de la maqueta (barra de simulacion): pegar una URL como en el navegador */
  ACT.urlPrueba = function () {
    M.modal('<div class="modal-head"><div><h3>' + I('link') + 'Pegar un enlace (prueba de la maqueta)</h3><p>Simula pegar una URL en el navegador: el servidor revisa que el archivo sea de su empresa.</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div style="display:flex;gap:8px"><input class="in" id="url-in" style="flex:1" value="/pt/archivo/ENC-25-002/RI-02"><button class="btn btn-primary" data-act="urlGo" id="url-go">Abrir</button></div></div>', 'sm');
  };
  ACT.urlGo = function () {
    var v = M.$('#url-in').value.trim(), m = v.match(/ENC-\d{2}-\d{3}/), r = v.match(/RI-\d+/), e = m && M.ENCARGOS.filter(function (x) { return x.codigo === m[0]; })[0];
    if (!e || !r) { M.toast('Ruta no encontrada (404)'); return false; }
    var x = M.expDe(e, ((e.expediente || []).filter(function (y) { return y.ri === r[0]; })[0] || {}).nombre || '');
    var deny = function (why) {
      M.log(e, 'Acceso denegado (403) a ' + r[0] + ' para ' + M.ME.nombre + ' (' + why + ') desde IP ' + IP + ' (simulada)'); M.persist();
      M.modal('<div class="modal-head"><h3>Acceso denegado (403)</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div id="deny-box" class="note" style="background:var(--t-rose-bg)">No tiene permiso para ver este archivo: ' + h(why) + '. El intento qued\u00f3 registrado en la bit\u00e1cora con su usuario, la hora y la IP.</div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cerrar</button></div>', 'sm');
      return false;
    };
    if (M.esPlat && M.esPlat()) { F.platDeny = (F.platDeny || 0) + 1; return deny('el rol ' + M.ME.rolTxt.toLowerCase() + ' no lee el contenido de los encargos'); }
    if (M.misEmpresas().indexOf(e.clienteId) < 0) { return deny('el archivo pertenece a otro cliente'); }
    var acU = M.ME.cara === 'cliente' ? M.ACC[M.ME.id] : null;
    if (acU && M.accVencido(acU)) { return deny('su acceso venci\u00f3'); }
    if (acU && !M.accEnc(acU, e)) { return deny('su acceso no incluye este encargo'); }
    if (M.ME.rol === 'C-INV' && x && x.por !== M.ME.id) { return deny('un invitado externo solo ve lo que carg\u00f3 en las secciones que le asignaron'); }
    if (!x || !esCli(x.por)) { return deny('es un papel de trabajo interno de la firma'); }
    M.log(e, 'Archivo ' + x.ri + ' (' + x.nombre + ') visto por ' + M.ME.nombre + ' desde IP ' + IP + ' (simulada, RN-PT-97)'); M.persist();
    M.toast('Abriendo ' + x.nombre + ' (simulado)'); return true;
  };
  /* Mi equipo (portal del administrador del cliente): el acceso es por encargo */
  M.eqEncs = function () { var v = M.encVisibles(); return v.filter(function (e) { return e.etapa !== 'Presentado'; }).concat(v.filter(function (e) { return e.etapa === 'Presentado'; })); };
  M.eqEnc = function () { var a = M.eqEncs(); return a.filter(function (e) { return e.id === F.eqEncId; })[0] || a[0] || null; };
  ON.eqEncSel = function (el) { F.eqEncId = el.value; M.renderPortal(); return true; };
  M.equipoHtml = function () {
    if (M.ME.rol !== 'C-ADM') { return ''; }
    var enc = M.eqEnc(), encs = M.eqEncs(); if (!enc) { return ''; }
    var us = M.USERS.filter(function (u) { return u.clienteId === M.ME.clienteId && u.activo !== false && M.accEnc(M.ACC[u.id], enc); }), inv = M.INVIT.filter(function (x) { return x.clienteId === M.ME.clienteId && M.accEnc(x, enc); });
    var html = '<div class="sec" id="equipo" style="margin-top:12px"><div class="sec-h">' + I('users') + '<h5>Mi equipo</h5><span class="sp"></span>' + (encs.length > 1 ? '<label class="src" for="eq-enc-sel">Encargo del equipo</label> <select class="in" id="eq-enc-sel" data-on="change:eqEncSel" style="width:auto">' + encs.map(function (e) { return '<option value="' + e.id + '"' + (e.id === enc.id ? ' selected' : '') + '>' + h(M.encTitulo(e)) + ' \u00b7 ' + h(M.encEmpresa(e)) + '</option>'; }).join('') + '</select>' : '') + '<button class="btn btn-sm" data-act="equipoInv" id="eq-inv">' + I('plus') + 'Invitar</button></div>';
    html += us.map(function (u) {
      var a = M.ACC[u.id] || { secs: ALL, estado: 'Activo' }, yo = u.rol === 'C-ADM';
      return '<div class="obl-row" data-equ="' + u.id + '"><span>' + h(u.nombre) + ' <span class="src">' + h(M.accRolTxt(u.rol, u.rolTxt)) + ' \u00b7 ' + secsTxt(a.secs) + (a.vence ? ' \u00b7 acceso hasta el ' + M.fd(M.parseIso(a.vence)) : '') + '</span></span><span class="sp"></span>' + M.accPillCli(u) +
        (yo ? '' : (a.secs.length ? '<button class="btn btn-sm" data-act="eqSecs" data-u="' + u.id + '" id="eq-secs-' + u.id + '">Secciones</button>' : '') + '<button class="btn btn-sm btn-ghost" data-act="eqQuitar" data-u="' + u.id + '" id="eq-quitar-' + u.id + '">Quitar acceso</button>') + '</div>';
    }).join('');
    html += inv.map(function (x) { return '<div class="obl-row" data-inv="' + x.id + '"><span>' + h(x.nombre) + ' <span class="src">' + h(x.tipo === 'Invitado externo' ? 'Invitado externo' : 'Colaborador del cliente') + ' \u00b7 ' + secsTxt(x.secs) + (x.vence ? ' \u00b7 acceso hasta el ' + M.fd(M.parseIso(x.vence)) : '') + '</span></span><span class="sp"></span>' + (M.accVencido(x) ? '<span class="pill t-rose" data-accv="1">Acceso vencido</span>' : '<span class="pill t-amber">Invitado el ' + M.fd(M.parseIso(x.inv)) + '</span>') + '<button class="btn btn-sm" data-act="eqSecs" data-inv="' + x.id + '" id="eq-secs-' + x.id + '">Secciones</button><button class="btn btn-sm btn-ghost" data-act="eqAnular" data-inv="' + x.id + '" id="eq-anular-' + x.id + '">Anular</button></div>'; }).join('');
    return html + '</div>';
  };
  function soloAdmCli() { if (M.ME.rol === 'C-ADM') { return true; } M.toast('Solo el administrador de la empresa cambia los accesos de su equipo'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
  function eqConf(titulo, texto, boton, act, attr) {
    M.modal('<div class="modal-head"><h3>' + titulo + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><p id="eq-conf-texto" style="margin:0;font-size:13px">' + texto + '</p></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="' + act + '" ' + attr + ' id="eq-conf-ok">' + boton + '</button></div>', 'sm');
    return true;
  }
  ACT.eqAnular = function (el) {
    if (!soloAdmCli()) { return false; }
    var x = M.INVIT.filter(function (y) { return y.id === el.getAttribute('data-inv'); })[0]; if (!x) { return false; }
    return eqConf('Anular la invitaci\u00f3n', 'La invitaci\u00f3n de ' + h(x.nombre) + ' (' + h(x.correo) + ') queda sin efecto. Puede volver a invitarla cuando quiera.', 'Anular', 'eqAnularOk', 'data-inv="' + x.id + '"');
  };
  ACT.eqAnularOk = function (el) {
    if (!soloAdmCli()) { return false; }
    var id = el.getAttribute('data-inv'), x = M.INVIT.filter(function (y) { return y.id === id; })[0], enc = M.eqEnc(); if (!x) { return false; }
    M.INVIT.splice(M.INVIT.indexOf(x), 1);
    if (enc) { M.log(enc, M.ME.nombre + ' anul\u00f3 la invitaci\u00f3n de ' + x.nombre + ' (' + x.correo + ')'); }
    M.persist(); M.closeModal(); M.renderPortal(); M.toast('Invitaci\u00f3n de ' + x.nombre + ' anulada'); return true;
  };
  ACT.eqQuitar = function (el) {
    if (!soloAdmCli()) { return false; }
    var u = M.user(el.getAttribute('data-u')); if (!u) { return false; }
    if (u.rol === 'C-ADM') { M.toast('El administrador lo cambia la firma: p\u00eddaselo a su gerente'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    return eqConf('Quitar el acceso', u.rol === 'C-LEC' ? h(u.nombre) + ' deja de ver los encargos de su empresa.' : h(u.nombre) + ' deja de entrar a este encargo. Lo que envi\u00f3 queda a su nombre.', 'Quitar acceso', 'eqQuitarOk', 'data-u="' + u.id + '"');
  };
  ACT.eqQuitarOk = function (el) {
    if (!soloAdmCli()) { return false; }
    var u = M.user(el.getAttribute('data-u')), enc = M.eqEnc(); if (!u || !enc) { return false; }
    if (u.rol === 'C-ADM') { M.toast('El administrador lo cambia la firma: p\u00eddaselo a su gerente'); return false; }
    var a = M.ACC[u.id] || (M.ACC[u.id] = { estado: 'Activo', secs: [] });
    var todos = M.ENCARGOS.filter(function (e) { return e.clienteId === u.clienteId || M.misEmpresas().indexOf(e.clienteId) >= 0; }).map(function (e) { return e.id; });
    a.encs = u.rol === 'C-LEC' ? [] : (a.encs || todos).filter(function (id) { return id !== enc.id && enc.id.indexOf(id + '-c') !== 0; });
    M.log(enc, M.ME.nombre + ' quit\u00f3 a ' + u.nombre + ' (' + M.accRolTxt(u.rol, u.rolTxt).toLowerCase() + ') el acceso; lo que envi\u00f3 queda a su nombre');
    M.persist(); M.closeModal(); M.renderPortal(); M.toast(u.nombre + ' ya no entra a este encargo'); return true;
  };
  ACT.eqSecs = function (el) {
    if (!soloAdmCli()) { return false; }
    var uid = el.getAttribute('data-u'), iid = el.getAttribute('data-inv'), x = uid ? M.ACC[uid] : M.INVIT.filter(function (y) { return y.id === iid; })[0], nom = uid ? M.user(uid).nombre : (x || {}).nombre;
    if (!x) { return false; }
    if (uid && M.user(uid).rol === 'C-LEC') { M.toast('Esta persona solo consulta: no tiene secciones'); return false; }
    M.modal('<div class="modal-head"><h3>Secciones de ' + h(nom) + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="fld"><label>Secciones que puede diligenciar <span class="req">*</span></label><div style="display:flex;flex-direction:column;gap:6px">' + ALL.map(function (k) { return '<label style="display:flex;gap:6px;font-size:13px"><input type="checkbox" class="eqs-s" value="' + k + '"' + (x.secs.indexOf(k) >= 0 ? ' checked' : '') + ' id="eqs-' + k + '">' + h(M.FORMS[k].titulo) + '</label>'; }).join('') + '</div></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Volver</button><button class="btn btn-primary" data-act="eqSecsOk" ' + (uid ? 'data-u="' + uid + '"' : 'data-inv="' + iid + '"') + ' id="eqs-ok">Guardar</button></div>', 'md');
    return true;
  };
  ACT.eqSecsOk = function (el) {
    if (!soloAdmCli()) { return false; }
    var uid = el.getAttribute('data-u'), iid = el.getAttribute('data-inv'), x = uid ? M.ACC[uid] : M.INVIT.filter(function (y) { return y.id === iid; })[0], nom = uid ? M.user(uid).nombre : (x || {}).nombre, enc = M.eqEnc();
    if (!x) { return false; }
    var secs = M.$$('.eqs-s').filter(function (c) { return c.checked; }).map(function (c) { return c.value; }), antes = x.secs.slice();
    if (!secs.length) { M.toast('Elija al menos una secci\u00f3n'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (secs.join(',') === ALL.filter(function (k) { return antes.indexOf(k) >= 0; }).join(',')) { M.closeModal(); M.toast('Sin cambios'); return false; }
    x.secs = secs;
    if (enc) { M.log(enc, M.ME.nombre + ' cambi\u00f3 las secciones de ' + nom + ': ' + antes.join(', ') + ' -> ' + secs.join(', ')); }
    M.persist(); M.closeModal(); M.renderPortal(); M.toast('Secciones de ' + nom + ' actualizadas'); return true;
  };
  ON.eqTipo = function (el) {
    var n = M.$('#eq-nom'), m = M.$('#eq-mail'), ext = el.value === 'Externo';
    if (n && m && (n.value === 'Tom\u00e1s Tesorer\u00eda' || n.value === 'Elena Externa')) { n.value = ext ? 'Elena Externa' : 'Tom\u00e1s Tesorer\u00eda'; m.value = ext ? 'elena@asesoresficticios.test' : 'tomas@empresademo.test'; }
    return true;
  };
  ACT.equipoInv = function () {
    var body = '<div class="fx"><div class="fld w3"><label>Nombre <span class="req">*</span></label><input class="in" id="eq-nom" value="Tom\u00e1s Tesorer\u00eda"></div><div class="fld w3"><label>Correo <span class="req">*</span></label><input class="in" id="eq-mail" value="tomas@empresademo.test"></div>';
    body += '<div class="fld w3"><label>Tipo</label><select class="in" id="eq-tipo" data-on="change:eqTipo"><option value="Colaborador">Colaborador de la empresa</option><option value="Externo">Invitado externo (asesor, revisor)</option></select></div><div class="fld w3"><label>Acceso hasta</label><input class="in" id="eq-vence" type="date"><span class="help">Obligatorio para externos</span></div>';
    var eqE = M.eqEnc(); if (!eqE) { return false; }
    body += '<div class="fld w6"><label>Encargo al que entra</label><div class="in ro" id="eq-enc-txt">' + h(M.encTitulo(eqE)) + ' \u00b7 ' + h(M.cliente(eqE.clienteId).nombre) + '</div><input type="hidden" id="eq-enc" value="' + eqE.id + '"><span class="help">El acceso es por encargo: no ve los dem\u00e1s a\u00f1os ni las otras sociedades del grupo.</span></div>';
    body += '<div class="fld w6"><label>Secciones que puede diligenciar <span class="req">*</span></label><div style="display:flex;gap:6px 14px;flex-wrap:wrap">' + ALL.map(function (k) { return '<label style="display:flex;gap:5px;font-size:13px"><input type="checkbox" class="eq-s" value="' + k + '">' + h(M.FORMS[k].titulo) + '</label>'; }).join('') + '</div></div></div>';
    M.modal('<div class="modal-head"><h3>Invitar a su equipo</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="eqSave" id="eq-save">' + I('send') + 'Invitar</button></div>', 'md');
  };
  ACT.eqSave = function (el) {
    var nom = M.$('#eq-nom').value.trim(), mail = M.$('#eq-mail').value.trim(), tipo = M.$('#eq-tipo').value, ven = M.$('#eq-vence').value, encId = M.$('#eq-enc').value, encI = M.enc(encId), secs = M.$$('.eq-s').filter(function (c) { return c.checked; }).map(function (c) { return c.value; });
    if (M.ME.rol !== 'C-ADM') { M.toast('Solo el administrador de la empresa invita a su equipo'); return false; }
    if (!nom || !mail) { M.toast('Nombre y correo son obligatorios'); return false; }
    if (!/^[^@\s]+@[^@\s]+\.[a-z]{2,}$/i.test(mail)) { M.toast('Escriba un correo v\u00e1lido'); return false; }
    if (tipo === 'Externo' && !ven) { M.$('#eq-vence').closest('.fld').classList.add('err'); M.toast('Un invitado externo necesita fecha de vencimiento del acceso'); return false; }
    if (ven && ven <= M.iso(M.TODAY)) { M.$('#eq-vence').closest('.fld').classList.add('err'); M.toast('La fecha de vencimiento debe ser posterior a hoy'); return false; }
    if (!secs.length) { M.toast('Elija al menos una secci\u00f3n'); return false; }
    var ml = mail.toLowerCase(), ya = M.INVIT.filter(function (x) { return x.clienteId === M.ME.clienteId && String(x.correo).toLowerCase() === ml && M.accEnc(x, encI); })[0], uy = M.USERS.filter(function (u) { return u.clienteId === M.ME.clienteId && String(u.correo || '').toLowerCase() === ml && u.activo !== false && M.accEnc(M.ACC[u.id], encI); })[0];
    if (ya) { M.toast(M.accVencido(ya) ? 'El acceso de ' + mail + ' venci\u00f3: renu\u00e9velo primero' : mail + ' ya est\u00e1 invitado a este encargo'); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    if (uy) { M.toast(M.accVencido(M.ACC[uy.id]) ? 'El acceso de ' + mail + ' venci\u00f3: renu\u00e9velo primero' : mail + ' ya tiene acceso como ' + M.accRolTxt(uy.rol, uy.rolTxt).toLowerCase()); M.F.nvBloq = (M.F.nvBloq || 0) + 1; return false; }
    M.INVIT.push({ id: M.uid('inv'), nombre: nom, correo: mail, tipo: tipo === 'Externo' ? 'Invitado externo' : 'Colaborador', secs: secs, encs: [encId], vence: ven || '', clienteId: M.ME.clienteId, inv: M.iso(M.TODAY), estado: 'Invitado' });
    M.log(encI, M.ME.nombre + ' invit\u00f3 a ' + nom + ' (' + (tipo === 'Externo' ? 'externo hasta el ' + dmy(ven) : 'colaborador') + ') a este encargo con las secciones ' + secs.join(', ') + '; invitaci\u00f3n v\u00e1lida 72 h (correo simulado sin cifras). Aviso a la firma: ' + M.user(encI.gerenteId || 'u-ger').nombre + '.');
    M.closeModal(el.closest('.modal-bg')); M.persist(); M.renderPortal(); M.toast('Invitaci\u00f3n enviada (simulado): v\u00e1lida 72 h; el correo no lleva cifras ni adjuntos (RN-PT-96)'); return true;
  };

  /* ---------------- Entregables, descargas y acuses (PtEmision, PtPortalEntregables, PtBajar y PtAcuseCargar del real) ---------------- */
  var TARJETA = false;
  function idc(e, base) { return base + (TARJETA ? '-' + e.id : ''); }
  function encDe(el) { var id = el && el.getAttribute && el.getAttribute('data-enc'); return (id && M.enc(id)) || F.e || (F.acuseEnc && M.enc(F.acuseEnc)) || null; }
  function repintar() { if (F.e && M.$('#f-body')) { M.refreshFicha(); } else { M.persist(); if (M.refreshAll) { M.refreshAll(); } } }
  function nomU(id) { var u = id && M.user(id); return u ? u.nombre : 'la firma'; }
  /* Versiones publicadas, de la mas reciente a la mas antigua. Al abrir una version nueva, el cliente conserva la actual hasta que se publique la siguiente */
  M.pubVersiones = function (e) { var d = (e && e.doc) || {}; return (d.pub ? [d.pub] : []).concat((d.hist || []).slice().reverse()); };
  M.pubActual = function (e) { return M.pubVersiones(e)[0] || null; };
  /* La firma prepara una version nueva: hay una publicada pero el encargo volvio a elaboracion */
  M.pubEnPreparacion = function (e) { return !!M.pubActual(e) && !(e.doc && e.doc.pub) && !e.presentado; };
  /* Archivos de una version: cada descarga pide su enlace personal de 15 minutos (RN-PT-97). La firma ve la huella; el cliente no */
  function bajarHtml(e, p, firmaV, actual) {
    return p.archivos.map(function (a, i) {
      return '<div class="obl-row" data-entregable="' + i + '" style="flex-wrap:wrap"><span style="overflow-wrap:anywhere">' + h(a.n) + '</span><span class="sp"></span><span class="src"' + (firmaV ? ' title="' + a.sha + '"' : '') + '>' + M.num(a.kb || 120, 0) + ' KB' + (firmaV ? ' \u00b7 SHA-256 ' + a.sha.slice(0, 8) : '') + '</span><button class="btn btn-sm" data-act="dlLink" data-enc="' + e.id + '" data-v="' + p.v + '" data-i="' + i + '" id="' + idc(e, actual ? 'dl-' + i : 'dl-v' + p.v + '-' + i) + '">' + I('download') + 'Descargar</button></div>';
    }).join('');
  }
  function ajMonto(e) { var aj = M.ajusteDe ? M.ajusteDe(e) : null; return aj && aj.conf && aj.conf.monto > 0 ? aj.conf.monto : 0; }
  /* Bloque "Entregables publicados" de la firma: una fila desplegable por version */
  function entFirma(e) {
    var vs = M.pubVersiones(e), act = vs[0], aj = ajMonto(e), vio = e.ajVisto;
    if (!vs.length) { return '<div class="muted" style="font-size:12.5px" id="ent-nada">A\u00fan no se ha publicado nada.</div>'; }
    return vs.map(function (p) {
      var rem = !!p.reemplazada;
      return '<details data-version="' + p.v + '"' + (rem ? '' : ' open') + ' style="font-size:13px;padding:6px 0"><summary><b>Versi\u00f3n ' + p.v + '</b> <span class="pill ' + (rem ? 't-slate' : 't-green') + '">' + (rem ? 'Reemplazada' : 'Vigente') + '</span> <span class="src">aprob\u00f3 ' + h(nomU(p.emi && p.emi.por)) + ' \u00b7 public\u00f3 ' + h(nomU(p.por)) + ', ' + M.fd(M.parseIso(p.f)) + '</span></summary>' +
        (p.corrige ? '<div class="src">Motivo: ' + h(p.corrige.motivo) + '</div>' : '') + bajarHtml(e, p, true, p === act) +
        (p === act && aj ? '<div class="src" id="ent-aj">Ajuste total ' + M.money(aj) + ': ' + (vio ? 'lo vio ' + h(nomU(vio.por)) + ', ' + M.fd(M.parseIso(vio.f)) : 'el cliente a\u00fan no confirma que lo vio') + '</div>' : '') + '</details>';
    }).join('');
  }
  /* Lo que ve el cliente: la version vigente, sus archivos y el aviso del ajuste */
  function entCli(e) {
    var act = M.pubActual(e), aj = ajMonto(e), vio = e.ajVisto;
    if (!act) { return '<div class="muted" style="font-size:12.5px" id="' + idc(e, 'ent-nada') + '">' + (M.encSoloLectura && M.encSoloLectura(e) ? 'La firma a\u00fan no ha publicado aqu\u00ed los archivos de ese a\u00f1o.' : 'Aparecen aqu\u00ed cuando la firma termine el an\u00e1lisis y publique el informe y los archivos para presentar.') + '</div>'; }
    var html = '<div data-version="' + act.v + '" style="font-size:13px"><b>Versi\u00f3n ' + act.v + '</b> <span class="src">publicada el ' + M.fd(M.parseIso(act.f)) + '</span>' + (act.corrige ? '<div class="src">Reemplaza a la anterior: ' + h(act.corrige.motivo) + '</div>' : '') + '</div>' + bajarHtml(e, act, false, true);
    if (aj) {
      html += '<div class="note amber" id="' + idc(e, 'ent-aj') + '" style="margin-top:8px">' + I('alert') + '<div><b>El estudio propone un ajuste de ' + M.money(aj) + '.</b> Hable con el gerente de su encargo sobre su efecto en la declaraci\u00f3n de renta.' +
        (vio ? '<div class="src" id="' + idc(e, 'ent-aj-visto') + '">Lo vio ' + h(nomU(vio.por)) + ', ' + M.fd(M.parseIso(vio.f)) + '</div>' : '<div style="margin-top:6px"><button class="btn btn-sm" data-act="entAjOk" data-enc="' + e.id + '" id="' + idc(e, 'ent-aj-ok') + '">Enterado</button></div>') + '</div></div>';
    }
    return html;
  }
  function antCli(e) {
    var vs = M.pubVersiones(e).slice(1);
    return vs.length ? '<details class="p-arch" id="' + idc(e, 'ent-ant') + '" style="margin-top:10px"><summary>Versiones anteriores (' + vs.length + ')</summary>' + vs.map(function (v) { return '<div style="margin-top:8px;font-size:13px" data-version="' + v.v + '"><b>Versi\u00f3n ' + v.v + '</b> <span class="pill t-slate">Reemplazada</span></div>' + bajarHtml(e, v, false, false); }).join('') + '</details>' : '';
  }
  M.oblNombre = function (e, k) { return k === 'CBC' && M.cbcModo(e) !== 'Presenta' ? 'Notificaci\u00f3n del pa\u00eds por pa\u00eds' : M.OBL_TXT[k]; };
  function oblLista(o) { return ['Presentada', 'Notificada', 'Corregida'].indexOf((o || {}).estado) >= 0; }
  /* Filas de "Presentacion y acuses" (firma) y "Presentacion ante la DIAN" (cliente) */
  function acusesHtml(e) {
    var cli = M.ME.cara === 'cliente', act = M.pubActual(e), carga = !!act && M.puedeAcuse(e), cerrado = !!(M.encSoloLectura && M.encSoloLectura(e)), html = '';
    if (cli && act && !cerrado) {
      if (M.ME.rol === 'C-LEC') { html += '<div class="src" id="' + idc(e, 'ac-lector') + '">Los acuses los carga el administrador o un colaborador de su empresa.</div>'; }
      else if (M.pubEnPreparacion(e)) { html += '<div class="note amber" id="' + idc(e, 'ac-espere') + '">' + I('alert') + '<div>La firma est\u00e1 preparando una versi\u00f3n nueva. Si a\u00fan no ha presentado, espere a que la publique.</div></div>'; }
    }
    html += ['DI', 'IL', 'IM', 'CBC'].filter(function (k) { return e.alcance[k]; }).map(function (k) {
      var o = e.oblEstado[k] || {}, lista = oblLista(o), dentro = k === 'CBC' && M.cbcEnF120(e), ult = lista && o.acuse && !o.conDi;
      var s = '<div class="obl-row" id="' + idc(e, 'ac-row-' + k) + '" data-obl="' + k + '" data-lista="' + (lista ? '1' : '0') + '" style="flex-wrap:wrap"><span>' + h(M.oblNombre(e, k)) + '</span><span class="pill ' + (lista ? 't-green' : 't-slate') + '" data-oblest="' + k + '">' + h(M.oblEst(e, k)) + '</span><span class="sp"></span>';
      if (ult) {
        var f = o.fPres ? ', ' + M.fd(M.parseIso(o.fPres)) : '';
        s += cli ? '<span class="src">' + h(o.acuse) + f + (o.tarde ? ', fuera de plazo' : '') + '</span>' + (o.deLaFirma ? '<span class="pill t-violet" data-firma="1">Cargado por la firma</span>' : '') + '<button class="btn btn-sm btn-ghost" data-act="acuseVer" data-enc="' + e.id + '" data-k="' + k + '">Ver</button>'
          : '<span class="src">' + h(o.acuse) + f + (o.tarde ? ', extempor\u00e1neo' : '') + (o.version ? ' \u00b7 versi\u00f3n ' + o.version : '') + (o.por ? ' \u00b7 ' + h(nomU(o.por)) + (o.deLaFirma ? ', de la firma' : '') : '') + '</span><button class="btn btn-sm btn-ghost" data-act="acuseVer" data-enc="' + e.id + '" data-k="' + k + '">Ver el acuse</button>';
      }
      if (dentro) { s += cli ? '<span class="src" id="' + idc(e, 'ac-cbc-f120') + '">queda notificado con el Formulario 120</span>' : ult ? '' : '<span class="src" id="ac-cbc-f120">va dentro del Formulario 120</span>'; }
      else if (carga) { s += '<button class="btn btn-sm' + (cli && !lista ? ' btn-primary' : '') + '" data-act="cargarAcuse" data-enc="' + e.id + '" data-k="' + k + '" data-acuse="' + k + '" id="' + idc(e, 'ac-' + k) + '">' + (cli ? (lista ? 'Cargar una correcci\u00f3n' : 'Cargar el acuse') : (lista ? 'Cargar otro acuse' : 'Cargar acuse')) + '</button>'; }
      return s + '</div>';
    }).join('');
    if (!cli) { html += '<div class="src-box" id="ac-nota">El acuse lo carga el cliente en su portal despu\u00e9s de presentar ante la DIAN.' + (M.opcionEnc(e, 'FirmaCargaAcuse') ? ' Si la firma present\u00f3 por \u00e9l, el gerente o el socio lo cargan aqu\u00ed: el cliente lo ve marcado como cargado por la firma.' : '') + '</div>'; }
    return html;
  }
  M.entregablesHtml = function (e) {
    var cli = M.ME.cara === 'cliente';
    return '<div class="sec" id="entregables"><div class="sec-h">' + I('download') + '<h5>Entregables publicados</h5><span class="sp"></span></div>' + (cli ? entCli(e) + antCli(e) : entFirma(e)) + '</div>' +
      '<div class="sec" id="acuses" style="margin-top:12px"><div class="sec-h">' + I('check') + '<h5>' + (cli ? 'Presentaci\u00f3n ante la DIAN' : 'Presentaci\u00f3n y acuses') + '</h5></div>' + acusesHtml(e) + '</div>';
  };
  /* Tarjeta del encargo en la pagina Entregables del portal (PtPortalEntregables del real): todo a la vista, sin abrir el encargo */
  M.entTarjetaHtml = function (e) {
    TARJETA = true;
    try { var act = M.pubActual(e); return entCli(e) + (act ? '<div class="sec-h" style="margin-top:12px"><h5>Presentaci\u00f3n ante la DIAN</h5></div>' + acusesHtml(e) + antCli(e) : ''); } finally { TARJETA = false; }
  };
  ACT.dlLink = function (el) {
    var e = encDe(el), v = +el.getAttribute('data-v'), p = M.pubVersiones(e).filter(function (x) { return x.v === v; })[0] || M.pubActual(e), i = +el.getAttribute('data-i'), a = p && p.archivos[i];
    if (!a) { return false; }
    p.links = p.links || {}; p.links[i] = { exp: M.MIN + 15, por: M.ME.id };
    M.log(e, 'Descarga de ' + a.n + ', versi\u00f3n ' + p.v + ', SHA-256 ' + a.sha.slice(0, 8) + ', IP ' + IP + ' (simulada) (RN-PT-97). La pidi\u00f3 ' + M.ME.nombre + ' con su enlace personal de 15 minutos');
    repintar(); M.toast('Descargado (simulado): ' + a.n); return true;
  };
  /* Prueba tecnica: alguien abre el enlace de una descarga anterior cuando ya pasaron los minutos que se indiquen */
  M.dlEnlaceViejo = function (e, i, min) {
    var p = M.pubActual(e), a = p && p.archivos[i], lk = p && p.links && p.links[i]; if (!a || !lk) { M.toast('Ese enlace no existe'); return false; }
    M.MIN += min;
    if (M.MIN <= lk.exp) { M.persist(); M.toast('Descargado (simulado): ' + a.n); return true; }
    M.log(e, 'Intento de descarga con un enlace vencido de ' + a.n + ', versi\u00f3n ' + p.v + ' (RN-PT-97)'); M.persist(); M.toast('El enlace de descarga venci\u00f3 a los 15 minutos: pulse Descargar otra vez (RN-PT-97)'); return false;
  };
  ACT.acuseVer = function (el) { var e = encDe(el), o = (e.oblEstado || {})[el.getAttribute('data-k')] || {}; M.toast('Se abre el acuse (simulado): ' + (o.archivo || o.acuse || 'sin archivo')); return true; };
  /* Quien carga un acuse: el cliente. Con la opcion del ano "FirmaCargaAcuse",
     tambien el gerente y el socio, en nombre del cliente, mientras el encargo esta Entregado */
  M.puedeAcuse = function (e) {
    if (M.ME.cara === 'cliente') { return true; }
    return !!e && ['T-GER', 'T-SOC'].indexOf(M.ME.rol) >= 0 && !!M.opcionEnc(e, 'FirmaCargaAcuse') && !!(e.doc && e.doc.pub) && !(M.encSoloLectura && M.encSoloLectura(e)) && !e.lateral;
  };
  M.acuseForm = function (e, k) {
    if (k === 'DI') { return ['120', 'Formulario 120 (declaraci\u00f3n informativa)']; }
    if (k === 'IL') { return ['1729', 'Formato 1729 (informe local)']; }
    if (k === 'IM') { return ['5231', 'Formato 5231 (informe maestro)']; }
    var o = e.suj && e.suj.obligaciones && e.suj.obligaciones.CBC;
    return o && o.modo === 'Presenta' ? ['CBC', 'Informe pa\u00eds por pa\u00eds'] : e.alcance && e.alcance.DI ? ['120', 'Formulario 120 (declaraci\u00f3n informativa)'] : ['CORREO', 'Constancia del correo de notificaci\u00f3n del pa\u00eds por pa\u00eds'];
  };
  /* Archivos que la persona tiene en su equipo (simulado). El sistema no lee el archivo: los datos los copia la persona */
  function acuseArchivos(e, k) {
    var c = M.cliente(e.clienteId), fm = M.acuseForm(e, k)[0];
    return [{ id: 'ok', nombre: (fm === 'CORREO' ? 'constancia-correo-notificacion-' : 'acuse-' + fm + '-') + c.nit + '-AG' + e.ag + '.pdf' }, { id: 'foto', nombre: (fm === 'CORREO' ? 'constancia-correo-' : 'acuse-' + fm + '-') + 'foto-celular.jpg' }, { id: 'otro', nombre: 'acuse-110-999000077-AG' + (e.ag - 1) + '.pdf' }];
  }
  M.acuseBloqueo = function (e, k) {
    if (!M.puedeAcuse(e)) { return 'El acuse lo carga el cliente despu\u00e9s de presentar ante la DIAN: la firma no presenta ni registra acuses'; }
    if (!M.pubActual(e)) { return (M.novOrden && M.novOrden(e)) || 'A\u00fan no hay entregables publicados: el acuse se carga despu\u00e9s de recibirlos y presentarlos'; }
    if (M.pubEnPreparacion(e)) { return 'La firma est\u00e1 preparando una versi\u00f3n nueva: espere a que la publique para presentar'; }
    if (k === 'CBC' && M.cbcEnF120(e)) { return 'La notificaci\u00f3n del pa\u00eds por pa\u00eds va dentro del Formulario 120: queda notificada con el acuse de la declaraci\u00f3n'; }
    return '';
  };
  ACT.cargarAcuse = function (el) {
    var e = encDe(el), k = el.getAttribute('data-k'), blq = M.acuseBloqueo(e, k);
    if (blq) { M.F.nvMsg = blq; M.toast(blq); M.log(e, 'Intento bloqueado de cargar el acuse de ' + M.OBL_CORTO[k] + ' por ' + M.ME.nombre + ': ' + blq); M.persist(); return false; }
    F.acuseEnc = e.id;
    var fm = M.acuseForm(e, k), correo = fm[0] === 'CORREO', fs = acuseArchivos(e, k);
    var body = '<p class="muted" style="margin:0 0 12px;font-size:12.5px" id="ac-copie">Copie los datos tal como salen en ' + (correo ? 'la constancia' : 'el acuse') + ' de: <b>' + fm[1] + '</b>.</p>';
    body += '<div class="fld"><label for="ac-file">Archivo (PDF, JPG o PNG) <span class="req">*</span></label><select class="in" id="ac-file"><option value="">Elija el archivo de su equipo (simulado)</option>' + fs.map(function (f) { return '<option value="' + f.id + '">' + h(f.nombre) + '</option>'; }).join('') + '</select></div>';
    body += correo ? '' : '<div class="fld" style="margin-top:10px"><label for="ac-num">N\u00famero del formulario <span class="req">*</span></label><input class="in" id="ac-num" inputmode="numeric" maxlength="30"></div>';
    body += '<div class="fld" style="margin-top:10px"><label for="ac-nit">NIT que aparece <span class="req">*</span></label><input class="in" id="ac-nit" inputmode="numeric" maxlength="20"></div>';
    body += '<div class="fld" style="margin-top:10px"><label for="ac-ag">A\u00f1o gravable que aparece <span class="req">*</span></label><input class="in" id="ac-ag" type="number"></div>';
    body += '<div class="fld" style="margin-top:10px"><label for="ac-fecha">Fecha ' + (correo ? 'del correo' : 'de presentaci\u00f3n') + ' <span class="req">*</span></label><input class="in" id="ac-fecha" type="date"></div><div class="note red" id="ac-error" style="display:none;margin-top:10px"></div>';
    M.modal('<div class="modal-head"><h3>Cargar el acuse \u00b7 ' + h(M.oblNombre(e, k)) + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="acuseOk" data-enc="' + e.id + '" data-k="' + k + '" id="ac-ok">Cargar el acuse</button></div>', 'md');
    return true;
  };
  function acuseErr(t) { var x = M.$('#ac-error'); if (x) { x.textContent = t; x.style.display = ''; } M.toast(t); return false; }
  ACT.acuseOk = function (el) {
    var e = encDe(el), k = el.getAttribute('data-k'), blq = M.acuseBloqueo(e, k);
    if (blq) { M.toast(blq); return false; }
    var fm = M.acuseForm(e, k), esCorreo = fm[0] === 'CORREO', fid = M.$('#ac-file').value, num = esCorreo ? '' : (M.$('#ac-num').value || '').trim(), fe = M.$('#ac-fecha').value, p = e.doc.pub || M.pubActual(e), c = M.cliente(e.clienteId);
    var nit = (M.$('#ac-nit').value || '').replace(/\D/g, ''), agTxt = (M.$('#ac-ag').value || '').trim(), cn = String(c.nit);
    var f = acuseArchivos(e, k).filter(function (x) { return x.id === fid; })[0];
    if (!f) { return acuseErr('Adjunte el archivo del acuse: sin el soporte no se registra la presentaci\u00f3n'); }
    /* Lo que no corresponde entre el acuse y la obligacion (PtEmisionReglas.Revisar): no se mira el tipo de formulario */
    var mal = [];
    if (!esCorreo && !/^\d{1,30}$/.test(num)) { mal.push('escriba el n\u00famero del formulario como aparece en el acuse, solo d\u00edgitos'); }
    if (nit !== cn && nit !== cn + L.dv(cn)) { mal.push('NIT ' + (nit || 'sin escribir') + ': la obligaci\u00f3n es del ' + cn); }
    if (+agTxt !== e.ag) { mal.push('a\u00f1o ' + (agTxt || 'sin escribir') + ': la obligaci\u00f3n es del ' + e.ag); }
    if (!fe) { mal.push('escriba la fecha que trae el acuse'); }
    else if (M.parseIso(fe) > M.TODAY) { mal.push('la fecha no puede ser futura'); }
    else if (fe < p.f) { mal.push('la fecha ' + dmy(fe) + ' es anterior a la publicaci\u00f3n de los entregables (' + dmy(p.f) + ')'); }
    if (mal.length) {
      e.acusesRech = (e.acusesRech || []).concat([{ f: M.iso(M.TODAY), u: M.ME.id, motivo: mal.join('; ') }]);
      M.log(e, 'Acuse rechazado (lo cargaba ' + M.ME.nombre + '): no corresponde a la obligaci\u00f3n: ' + mal.join('; ') + '. ' + M.OBL_CORTO[k] + ' no cambia de estado');
      M.F.nvMsg = 'El acuse no corresponde: ' + mal.join('; '); M.persist(); return acuseErr(M.F.nvMsg);
    }
    var deLaFirma = M.ME.cara === 'firma', yaLista = oblLista(e.oblEstado[k]);
    var x = e.expediente = e.expediente || [], ri = 'RI-' + ('0' + (x.reduce(function (a, r) { return Math.max(a, +r.ri.slice(3)); }, 0) + 1)).slice(-2);
    x.push({ ri: ri, nombre: f.nombre, tam: '0,1 MB', v: 1, por: M.ME.id, f: M.iso(M.TODAY), sha: M.sha(e.id + f.nombre + num), mal: 'OK', alertas: [] });
    var venc = M.venceObl(e, k), tarde = !!venc && M.diffDays(M.parseIso(fe), venc) > 0;
    e.oblEstado[k] = { estado: yaLista ? 'Corregida' : esCorreo ? 'Notificada' : 'Presentada', acuse: esCorreo ? 'Constancia de correo' : fm[1].split(' (')[0] + ' n.\u00ba ' + num, num: num, fPres: fe, fecha: fe, archivo: f.nombre, ri: ri, version: p.v, por: M.ME.id, hCarga: M.horaTxt ? M.horaTxt() : '', tarde: tarde, deLaFirma: deLaFirma };
    M.log(e, 'Acuse de ' + M.OBL_CORTO[k] + ' cargado por ' + M.ME.nombre + ': ' + e.oblEstado[k].acuse + ', presentado el ' + M.fd(M.parseIso(fe)) + (tarde ? ' \u00b7 EXTEMPOR\u00c1NEA (venc\u00eda el ' + M.fd(venc) + ')' : ' en plazo') + ', soporte ' + ri + ', sobre la versi\u00f3n ' + p.v + (yaLista ? '. Es otro acuse de la misma obligaci\u00f3n: queda Corregida' : '') + (deLaFirma ? '. Lo carg\u00f3 ' + M.ME.nombre + ', de la firma, en nombre del cliente' : ''));
    [e.gerenteId, e.socioId].filter(function (u, i, a) { return u && u !== M.ME.id && a.indexOf(u) === i; }).forEach(function (u) { M.log(e, 'Aviso a ' + M.user(u).nombre + ': ' + e.codigo + ': acuse cargado. ' + M.ME.nombre + ' carg\u00f3 el acuse de ' + M.oblNombre(e, k) + (tarde ? ', presentado fuera de plazo' : '') + '.'); });
    M.TAREAS.forEach(function (t) { if (t.encId === e.id && t.obl === k && !t.cancelada) { t.hecho = true; t.paso = M.FLUJOS[t.flujo].pasos.length - 1; } });
    M.PROGS.forEach(function (pg) { if (pg.encId === e.id && pg.obl === k) { pg.estado = 'Cumplida'; } });
    /* La notificacion del pais por pais viaja dentro del F120: queda notificada con el mismo acuse de la DI */
    if (k === 'DI' && M.cbcEnF120(e) && !oblLista(e.oblEstado.CBC)) {
      e.oblEstado.CBC = { estado: 'Notificada', acuse: 'Casillas 37 a 44 del Formulario 120 n.\u00ba ' + num, num: num, fPres: fe, fecha: fe, archivo: f.nombre, ri: ri, version: p.v, por: M.ME.id, tarde: tarde, conDi: true };
      M.TAREAS.forEach(function (t) { if (t.encId === e.id && t.obl === 'CBC' && !t.cancelada) { t.hecho = true; t.paso = M.FLUJOS[t.flujo].pasos.length - 1; } });
      M.PROGS.forEach(function (pg) { if (pg.encId === e.id && pg.obl === 'CBC') { pg.estado = 'Cumplida'; } });
      M.log(e, 'Pa\u00eds por pa\u00eds notificado dentro del Formulario 120 (casillas 37 a 44): queda con el mismo acuse de la DI, sin acuse aparte');
    }
    var todas = ['DI', 'IL', 'IM', 'CBC'].filter(function (y) { return e.alcance[y]; }).every(function (y) { return ['Presentada', 'Notificada', 'Corregida'].indexOf(e.oblEstado[y].estado) >= 0; });
    if (todas) { e.etapa = 'Presentado'; e.presentado = true; e.avance = 100; e.diasRestantes = 0; M.log(e, 'Todas las obligaciones con acuse: el encargo sigue Entregado hasta que el socio lo cierre'); }
    M.closeModal(); repintar(); M.toast('Acuse registrado' + (!tarde ? '' : M.ME.cara === 'cliente' ? '. Se present\u00f3 fuera de plazo: hable con el gerente de su encargo en la firma' : '. Se present\u00f3 fuera de plazo')); return true;
  };

  /* ---------------- Formato 1125: totales y ventana del XML (el armado vive en decl.js) ---------------- */
  function tipoN(o) { return +o.tipo; }
  M.totales1125 = function (e) {
    var ops = e.operaciones || [], s = function (f) { return ops.filter(f).reduce(function (a, o) { return a + (o.monto || 0); }, 0); };
    return { 27: ops.length, 28: s(function (o) { return tipoN(o) >= 1 && tipoN(o) <= 29; }), 29: s(function (o) { return tipoN(o) >= 30 && tipoN(o) <= 58; }), 30: s(function (o) { return tipoN(o) >= 59 && tipoN(o) <= 60; }), 31: s(function (o) { return tipoN(o) >= 61 && tipoN(o) <= 63; }),
      32: ops.filter(function (o) { return o.tipo === '42'; }).reduce(function (a, o) { return a + (+o.saldo || 0); }, 0), 33: ops.filter(function (o) { return o.tipo === '13'; }).reduce(function (a, o) { return a + (+o.saldo || 0); }, 0) };
  };
  M.totales1125Html = function (e) {
    var t = M.totales1125(e), lab = { 27: 'Total registros', 28: 'Total ingresos (tipos 01 a 29)', 29: 'Total egresos (tipos 30 a 58)', 30: 'Otras operaciones (tipos 59 y 60)', 31: 'Informaci\u00f3n adicional (tipos 61 a 63)', 32: 'Principal de pr\u00e9stamos recibidos (tipo 42)', 33: 'Principal de pr\u00e9stamos otorgados (tipo 13)' };
    return '<div class="sec" id="f120-tot" style="margin-top:12px"><div class="sec-h">' + I('calc') + '<h5>Totales del formato 1125 (casillas 27 a 33)</h5><span class="sp"></span><span class="pill t-slate">Sumados de la matriz</span></div><div class="calc">' + Object.keys(lab).map(function (k) { return '<div class="calc-row"><span>Casilla ' + k + ' \u00b7 ' + lab[k] + '</span><span>' + (k === '27' ? t[k] : M.money(t[k])) + '</span></div>'; }).join('') + '</div><div class="muted" style="font-size:11.5px;margin-top:6px">Las casillas 32 y 33 suman el principal de los pr\u00e9stamos [Verificar con el instructivo si va el principal o el saldo]. Fuente: Res. DIAN 227 de 2025 y Anexo T6.3 (nota 05).</div></div>';
  };
  /* El XML del formato 1125 (M.xml1125, M.xmlNombre) se arma en decl.js, segun el Anexo T6.3 */
  ACT.verXml = function () {
    var e = F.e, a = L.validarMatriz(e).filter(function (x) { return x.sev === 'A'; });
    if (a.length) { M.toast('El XML no se arma: ' + a.length + ' error(es) A en la matriz'); return false; }
    var body = '<div class="note" style="background:var(--t-amber-bg);margin-bottom:8px" id="xml-aviso"><b>SIMULACI\u00d3N.</b> El archivo sigue la estructura del Anexo T6.3 (Res. DIAN 227 de 2025): registros en <code>item</code>, porcentajes sin signo y con 3 decimales, y solo los atributos que aplican a cada registro. Lo presenta el cliente, no la firma. Falta para un archivo real: la tabla de pa\u00edses de la DIAN (aqu\u00ed van c\u00f3digos ilustrativos) y pasarlo por el prevalidador de la DIAN.</div>';
    body += '<div class="muted" style="font-size:12px;margin-bottom:6px">Archivo: <b id="xml-nombre">' + M.xmlNombre() + '</b> \u00b7 codificaci\u00f3n ISO-8859-1</div><pre id="xml-pre" style="max-height:340px;overflow:auto;font-size:11px;background:var(--surface-3);padding:10px;border-radius:10px;white-space:pre-wrap">' + h(M.xml1125(e)) + '</pre>';
    M.modal('<div class="modal-head"><h3>XML del formato 1125</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cerrar</button><button class="btn btn-primary" data-act="xmlDl" id="xml-dl">' + I('download') + 'Descargar (simulado)</button></div>', 'md');
    return true;
  };
  ACT.xmlDl = function () { var e = F.e; M.log(e, 'XML 1125 descargado por ' + M.ME.nombre + ': ' + M.xmlNombre() + ' (simulado, no se presenta)'); M.persist(); M.toast('Descargado (simulado): ' + M.xmlNombre()); };

  /* ---------------- Cartera del socio (H03) ---------------- */
  M.renderCartera = function () {
    var encs = M.encVisibles(); encs.forEach(function (e) { e.sem = L.semaforo(e); });
    var act = encs.filter(function (e) { return !L.terminado(e); }), rojos = act.filter(function (e) { return e.sem.c === 'rojo'; }), amar = act.filter(function (e) { return e.sem.c === 'amarillo'; });
    var fin = M.addDays(M.TODAY, 42), prox = act.filter(function (e) { return e.vence >= M.TODAY && e.vence <= fin; });
    var k = function (l, v, id) { return '<div class="kpi" id="' + id + '"><span class="l">' + l + '</span><span class="v">' + v + '</span></div>'; };
    var html = '<div class="kpis" id="ca-kpis">' + k('Encargos activos', act.length, 'ca-act') + k('En rojo', rojos.length, 'ca-rojo') + k('En amarillo', amar.length, 'ca-amar') + k('Vencen en 6 semanas', prox.length, 'ca-prox') + k('Terminados', encs.length - act.length, 'ca-pres') + '</div>';
    html += '<div class="muted" id="ca-leyenda" style="font-size:12px;margin-bottom:10px">Hoy: ' + M.fd(M.TODAY) + '. <b>Rojo</b>: la holgura es negativa o un pendiente del cliente pas\u00f3 los d\u00edas de atraso permitidos. <b>Amarillo</b>: poca holgura o alg\u00fan pendiente vencido. La holgura son los d\u00edas que faltan para el vencimiento menos los que la firma se reserva para elaborar. Los l\u00edmites se fijan en Par\u00e1metros. Los hallazgos de calidad todav\u00eda no cuentan.</div>';
    html += '<div style="display:grid;grid-template-columns:1fr 1fr;gap:12px"><div class="sec" id="ca-etapas"><div class="sec-h">' + I('board') + '<h5>Encargos por estado</h5></div>' + M.ESTADOS.concat(M.ESTADOS_LAT).map(function (c) { var n = encs.filter(function (e) { return M.encEstado(e) === c; }).length; if (!n && M.ESTADOS.indexOf(c) < 0) { return ''; } return '<div style="display:flex;gap:8px;align-items:center;margin-bottom:6px"><span style="width:160px;font-size:12px">' + h(c) + '</span><span class="bar"><i style="width:' + (encs.length ? n / encs.length * 100 : 0) + '%;background:var(--ink)"></i></span><span style="width:20px;text-align:right;font-size:12px">' + n + '</span></div>'; }).join('') + '</div>';
    var sem = {}; prox.forEach(function (e) { var w = Math.floor(M.diffDays(e.vence, M.TODAY) / 7); (sem[w] = sem[w] || []).push(e); });
    html += '<div class="sec" id="ca-venc"><div class="sec-h">' + I('calendar') + '<h5>Vencimientos de las pr\u00f3ximas 6 semanas</h5></div>' + (Object.keys(sem).length ? Object.keys(sem).sort(function (a, b) { return a - b; }).map(function (w) { return '<div style="margin-bottom:6px"><div class="muted" style="font-size:11.5px">Semana del ' + M.fd(M.addDays(M.TODAY, w * 7)) + '</div>' + sem[w].map(function (e) { return '<div class="obl-row" style="cursor:pointer" data-act="openEnc" data-id="' + e.id + '">' + L.semHtml(e.sem) + '<span>' + e.codigo + ' \u00b7 ' + h(M.cliente(e.clienteId).nombre) + '</span><span class="sp"></span>' + M.dueHtml(e.vence) + '</div>'; }).join('') + '</div>'; }).join('') : '<div class="muted" style="font-size:12.5px">Nada vence en las pr\u00f3ximas 6 semanas.</div>') + '</div></div>';
    html += '<div class="sec" id="ca-rojos" style="margin-top:12px"><div class="sec-h">' + I('alert') + '<h5>Encargos en rojo</h5></div>' + (rojos.length ? rojos.map(function (e) { return '<div class="obl-row" data-rojo="' + e.id + '"><span class="pill t-rose">Rojo</span><span>' + e.codigo + ' \u00b7 ' + h(M.cliente(e.clienteId).nombre) + ' <span class="src">' + h(e.sem.txt) + ' \u00b7 ' + h(M.encEstado(e)) + '</span></span><span class="sp"></span><button class="btn btn-sm" data-act="openEnc" data-id="' + e.id + '" id="ca-open-' + e.id + '">Abrir</button></div>'; }).join('') : '<div class="muted" style="font-size:12.5px">Ning\u00fan encargo en rojo.</div>') + '</div>';
    html += M.carteraPendHtml ? M.carteraPendHtml(act) : '';
    M.$('#tab-cartera').innerHTML = html;
  };

  /* ---------------- Biblioteca: pantalla, versiones y mejora continua ---------------- */
  var NODO_TIPO = { 'AL-DI': '3.2', RANGO: '3.10', CIFRA: '2.2', RESIDUO: '2.5', FORMATO: 'A', INSUMO: '2.1' };
  var PROT_TIPO = { 'AL-DI': 'Antes de aprobar, cotejar m\u00e9todo e indicador de cada operaci\u00f3n con la matriz de la DI, fila por fila.', RANGO: 'Rotular Q1, mediana y Q3 en la tabla de rango.', CIFRA: 'Toda cifra lleva su fuente RI-nn.', RESIDUO: 'Buscar c\u00f3digos de pregunta y nombres de otros clientes antes de aprobar.', FORMATO: 'Usar un separador de miles uniforme.', INSUMO: 'Verificar que el insumo del cliente est\u00e9 aceptado antes de redactar.' };
  var BSEL = null;
  M.mejoraAlerta = function () { var ags = Object.keys(M.PARAMS).map(Number).filter(function (a) { return M.L.aprobado(a); }).sort(function (a, b) { return b - a; }); return ags.length ? (+M.opcion(ags[0], 'EncargosAlerta') || 3) : 3; };
  function mejora() {
    var c = {}; M.ENCARGOS.forEach(function (e) { (e.hallazgos || []).forEach(function (x) { if (x.tipo) { (c[x.tipo] = c[x.tipo] || {})[e.id] = 1; } }); });
    return Object.keys(c).map(function (t) { return { tipo: t, n: Object.keys(c[t]).length, encs: Object.keys(c[t]) }; }).sort(function (a, b) { return b.n - a.n; });
  }
  /* Biblioteca en dos pasos (RF-MET-08): metodologia prepara la version y el socio la aprueba; hasta entonces rige la anterior */
  function pendTxt() { return 'Ya hay una versi\u00f3n esperando la aprobaci\u00f3n del socio: decidan esa antes de preparar otra'; }
  var BIB_INS = ['F1', 'F2', 'F3', 'F4', 'F5', 'F6', 'MAT', 'MTX', 'FC3', 'CMP', 'JNC'];
  /* Contenido minimo del informe local (DUR 1625 de 2016, arts. 1.2.2.2.1.1 a 1.2.2.2.1.5) */
  var BIB_NUM = [['IL-1.1', 'Estructura organizacional y de gesti\u00f3n'], ['IL-1.2', 'Actividad, estrategias y reestructuraciones'], ['IL-1.3', 'Principales competidores'], ['IL-1.4', 'Contratos o acuerdos con vinculados'], ['IL-1.5', 'Funciones de cada parte'], ['IL-1.6', 'Activos utilizados'], ['IL-1.7', 'Riesgos asumidos'], ['IL-1.8', 'Coberturas y mitigaci\u00f3n'], ['IL-1.9', 'Compensaciones entre operaciones'], ['IL-1.10', 'Otra informaci\u00f3n relevante de la compa\u00f1\u00eda'],
    ['IL-3.1', 'Descripci\u00f3n de cada operaci\u00f3n y sus vinculados'], ['IL-3.2', 'M\u00e9todo y su justificaci\u00f3n'], ['IL-3.3', 'Parte analizada'], ['IL-3.4', 'Comparables, fuentes, fecha y rechazados'], ['IL-3.5', 'Comparables internos'], ['IL-3.6', 'Actividad de cada comparable'], ['IL-3.7', 'Estados financieros de comparables y parte analizada'], ['IL-3.8', 'Ajustes de comparabilidad'], ['IL-3.9', 'Precios o m\u00e1rgenes de las partes'], ['IL-3.10', 'Rango y estad\u00edstica usada'], ['IL-3.11', 'Conclusi\u00f3n: rango, mediana y ajuste'], ['IL-3.12', 'Anexos'], ['IL-3.13', 'Pol\u00edticas globales de precios de transferencia'], ['IL-3.14', 'Otra informaci\u00f3n relevante de las operaciones']];
  var NUMS_BASE = { RE: [], '1': ['IL-1.10'], '2.1': ['IL-1.1', 'IL-3.13'], '2.2': ['IL-1.2', 'IL-1.3'], '2.5': ['IL-1.5', 'IL-1.6', 'IL-1.7'], '2.8': ['IL-1.8', 'IL-1.9'], '3.1': ['IL-3.1', 'IL-3.14'], '3.2': ['IL-3.2', 'IL-3.3'], '3.10': ['IL-3.4', 'IL-3.5', 'IL-3.6', 'IL-3.7', 'IL-3.8', 'IL-3.9', 'IL-3.10'], '4': ['IL-3.11'], A: ['IL-1.4', 'IL-3.12'] };
  function numsDe(n) { return n.nums || NUMS_BASE[n.c] || []; }
  function bibDetalle(n, prot) {
    return '<div class="src" style="padding:6px 0 8px"><div><b>Normas:</b> ' + h(n.norma) + '</div><div><b>Protocolo:</b> ' + h(prot) + '</div><div><b>Insumos:</b> ' + (n.ins.length ? n.ins.join(', ') : 'ninguno') + ' \u00b7 <b>Cubre:</b> ' + (numsDe(n).length ? numsDe(n).join(', ') : 'ninguno') + '</div><pre style="white-space:pre-wrap;font-family:inherit;margin:6px 0 0;padding:8px 10px;background:var(--surface-2);border-radius:8px">' + h(n.plant) + '</pre></div>';
  }
  function bibNumero() { var B = M.BIB; return Math.max.apply(null, [B.version].concat((B.devueltas || []).map(function (x) { return x.v; }))) + 1; }
  M.renderBib = function () {
    var B = M.BIB, ns = B.nodos.slice().sort(function (a, b) { return ord(a.c) - ord(b.c); }), sel = nodo(BSEL) || ns[0], pq = B.pend, prepara = M.ME.rol === 'T-MET' && !pq;
    var vig = ns.filter(function (n) { return n.desde <= B.version; }), sv = nodoEn(sel, B.version);
    var html = '<div class="form-head" id="bib-head"><h5 style="margin:0;font-size:15px">Biblioteca metodol\u00f3gica \u00b7 Versi\u00f3n ' + B.version + ', vigente</h5><span class="src">' + vig.length + ' secciones</span><span class="sp"></span>' + (prepara ? '<button class="btn btn-sm btn-primary" data-act="bibNew" id="bib-new">' + I('plus') + 'Nueva secci\u00f3n</button>' : '') + '</div>';
    html += '<div class="muted" style="font-size:12px;margin:-4px 0 10px">Secciones, protocolos y plantillas con que se escribe el informe local.</div>';
    if (pq) {
      var prop = pq.tipo === 'edit' ? bibDetalle(pq.nuevo, pq.nuevo.prot) : pq.tipo === 'nodo' && nodo(pq.c) ? bibDetalle(nodo(pq.c), nodo(pq.c).prot) : pq.tipo === 'prop' ? bibDetalle(nodo(pq.nodo), protOf(nodo(pq.nodo), pq.v)) : '';
      html += '<div class="note amber" id="bib-pend" style="margin-bottom:10px">' + I('alert') + '<div style="flex:1"><b>Versi\u00f3n ' + pq.v + ' por aprobar.</b> ' + h(pq.txt) + '. La prepar\u00f3 ' + h(M.user(pq.por).nombre) + ', ' + M.fd(M.parseIso(pq.f)) + '. Mientras tanto rige la ' + B.version + '.' +
        (prop ? '<details style="margin-top:6px" id="bib-prop"><summary>Ver la secci\u00f3n propuesta</summary>' + prop + '</details>' : '') +
        (M.ME.rol === 'T-SOC' ? '<div style="display:flex;gap:8px;margin-top:8px"><button class="btn btn-sm btn-primary" data-act="bibApr" id="bib-apr">Aprobar</button><button class="btn btn-sm" data-act="bibRech" id="bib-rech">Devolver</button></div>' : '') + '</div></div>';
    }
    html += '<div style="display:grid;grid-template-columns:280px 1fr;gap:12px"><div class="sec" id="bib-tree" style="padding:8px">' + ns.map(function (n) { var x = nodoEn(n, B.version); return '<div class="fitem" data-act="bibSel" data-node="' + n.c + '" style="padding:6px 8px;' + (n === sel ? 'border-color:var(--ink);' : '') + '"><span style="font-size:12px;flex:1">' + h(x.t) + '</span><span class="pill ' + (n.desde > B.version ? 't-amber' : 't-slate') + '" style="font-size:10.5px">' + (n.desde > B.version ? 'Por aprobar' : 'v' + (x.desdeCambio || n.desde) + (n.cambios.length && !x.desdeCambio ? '+' : '')) + '</span></div>'; }).join('') + '</div>';
    html += '<div class="sec" id="bib-det" data-nodo="' + sel.c + '"><div class="sec-h">' + I('layers') + '<h5>' + h(sv.t) + '</h5><span class="src">peso ' + sv.peso + ' \u00b7 ' + (sel.desde > B.version ? 'por aprobar en la versi\u00f3n ' + sel.desde : 'desde la versi\u00f3n ' + (sv.desdeCambio || sel.desde)) + '</span><span class="sp"></span>' + (prepara && sel.desde <= B.version ? '<button class="btn btn-sm" data-act="bibEdit" data-node="' + sel.c + '" id="bib-edit">Cambiar esta secci\u00f3n</button>' : '') + '</div>' + bibDetalle(sv, protOf(sel, B.version)) +
      '<div class="src-box">Un cambio crea una versi\u00f3n nueva que aprueba el socio. Rige para los encargos que se activen despu\u00e9s; los activos terminan con la suya (RN-PT-04).</div></div></div>';
    var vs = B.versiones.map(function (x) { return { v: x.v, est: 'Aprobada', txt: x.txt, por: x.por, f: x.f, dec: x.apr, fd: x.f, nota: '' }; }).concat((B.devueltas || []).map(function (x) { return { v: x.v, est: 'Devuelta', txt: x.txt, por: x.por, f: x.fPrep || x.f, dec: x.dev, fd: x.f, nota: x.nota }; })).concat(pq ? [{ v: pq.v, est: 'Por aprobar', txt: pq.txt, por: pq.por, f: pq.f }] : []).sort(function (a, b) { return b.v - a.v; });
    var anc = {}; M.ENCARGOS.forEach(function (e) { var v = e.borrador ? 'b' : String(e.bibVer || B.version); anc[v] = (anc[v] || 0) + 1; });
    html += '<div style="display:grid;grid-template-columns:1fr 1fr;gap:12px;margin-top:12px"><div class="sec" id="bib-hist"><div class="sec-h">' + I('history') + '<h5>Versiones</h5></div>' + vs.map(function (x) { return '<div class="obl-row" data-version="' + x.v + '"' + (x.est === 'Devuelta' ? ' data-dev="' + x.v + '"' : '') + '><span class="pill ' + (x.est === 'Aprobada' ? 't-green' : x.est === 'Devuelta' ? 't-rose' : 't-amber') + '">' + x.est + '</span><b>v' + x.v + '</b><span>' + h(x.txt) + '</span><span class="src">Prepar\u00f3 ' + h(M.user(x.por).nombre) + ', ' + M.fd(M.parseIso(x.f)) + (x.dec ? '. Decidi\u00f3 ' + h(M.user(x.dec).nombre) + ', ' + M.fd(M.parseIso(x.fd)) + (x.nota ? ': ' + h(x.nota) : '') : '') + '</span></div>'; }).join('') +
      '<div class="src-box" id="bib-anclados">Encargos: ' + Object.keys(anc).sort().map(function (v) { return v === 'b' ? anc[v] + ' en borrador, sin fijar' : anc[v] + ' con la v' + v; }).join(' \u00b7 ') + '</div></div>';
    var mj = mejora(), al = M.mejoraAlerta();
    html += '<div class="sec" id="mejora"><div class="sec-h">' + I('activity') + '<h5>Mejora continua: hallazgos de calidad que se repiten (RN-PT-94)</h5></div>' + mj.map(function (x) { var p = B.propuestas.filter(function (q) { return q.tipo === x.tipo; }).slice(-1)[0]; return '<div class="obl-row" data-repetido="' + x.tipo + '"><span class="pill ' + (x.n >= al ? 't-rose' : 't-slate') + '">' + x.n + ' encargo(s)</span><span>' + h(M.HZ_TIPOS[x.tipo] || x.tipo) + (x.n >= al ? '<br><span style="color:var(--t-rose);font-size:11.5px">Alerta: el mismo hallazgo en ' + x.n + ' encargos (' + x.encs.map(function (id) { return M.enc(id).codigo; }).join(', ') + ')</span>' : '') + '</span><span class="sp"></span>' + (p ? '<span class="pill ' + (p.estado === 'Aceptada' ? 't-green' : p.estado === 'Devuelta' ? 't-rose' : 't-amber') + '" id="prop-est-' + x.tipo + '">Propuesta ' + p.estado.toLowerCase() + '</span>' + (p.estado === 'Propuesta' ? '<button class="btn btn-sm" data-act="aceptarProp" data-id="' + p.id + '" id="prop-ok-' + x.tipo + '">Aceptar</button>' : '') : x.n >= al ? '<button class="btn btn-sm" data-act="propCambio" data-t="' + x.tipo + '" id="prop-' + x.tipo + '">Proponer cambio en ' + NODO_TIPO[x.tipo] + '</button>' : '') + '</div>'; }).join('') + '<div class="src-box">Revise si hay que cambiar el protocolo de alguna secci\u00f3n.</div></div></div>';
    M.$('#tab-bib').innerHTML = html;
  };
  ACT.bibSel = function (el) { BSEL = el.getAttribute('data-node'); M.renderBib(); };
  /* Ventana "Nueva seccion" / "Cambiar la seccion X" */
  function bibVentana(n) {
    var nueva = !n, x = n ? nodoEn(n, M.BIB.version) : { c: '2.9', t: 'Cap. 2.9 \u00b7 Reestructuraciones empresariales del a\u00f1o', peso: 4, ins: ['F1'], nums: ['IL-1.2'], norma: 'Contenido del informe local: actividad (IL-1.2)', plant: 'En {ag}, {cliente} {reestr}.' };
    var prot = n ? protOf(n, M.BIB.version) : 'Preguntar en el F1 (2.10) si hubo fusiones, escisiones o traslado de funciones con vinculados.';
    F.bibEd = n ? n.c : '';
    var body = '<div class="note red" id="bn-error" style="display:none;margin-bottom:8px"></div><div class="fx"><div class="fld w3"><label for="bn-cod">C\u00f3digo <span class="req">*</span></label><input class="in" id="bn-cod" maxlength="10"' + (nueva ? '' : ' disabled') + ' value="' + h(x.c) + '"></div><div class="fld w3"><label for="bn-peso">Peso en el avance <span class="req">*</span></label><input class="in" id="bn-peso" type="number" min="1" max="50" value="' + x.peso + '"></div>' +
      '<div class="fld w6"><label for="bn-tit">T\u00edtulo <span class="req">*</span></label><input class="in" id="bn-tit" maxlength="150" value="' + h(x.t) + '"></div><div class="fld w6"><label for="bn-norma">Normas <span class="req">*</span></label><input class="in" id="bn-norma" maxlength="500" value="' + h(x.norma) + '"></div>' +
      '<div class="fld w6"><label for="bn-prot">Protocolo <span class="req">*</span></label><textarea class="in" id="bn-prot" rows="2" maxlength="2000">' + h(prot) + '</textarea></div><div class="fld w6"><label for="bn-plan">Plantilla del borrador <span class="req">*</span></label><textarea class="in" id="bn-plan" rows="4" maxlength="8000">' + h(x.plant) + '</textarea></div>' +
      '<div class="fld w6"><label>Insumos que exige</label><div style="display:flex;gap:10px;flex-wrap:wrap">' + BIB_INS.map(function (i) { return '<label style="display:inline-flex;gap:4px;align-items:center"><input type="checkbox" data-ins="' + i + '"' + (x.ins.indexOf(i) >= 0 ? ' checked' : '') + '>' + i + '</label>'; }).join('') + '</div></div>' +
      '<div class="fld w6"><label>Contenido m\u00ednimo que cubre (RN-PT-90)</label><div style="display:grid;grid-template-columns:repeat(auto-fill,minmax(230px,1fr));gap:4px 12px">' + BIB_NUM.map(function (k) { return '<label style="display:flex;gap:4px;align-items:flex-start;font-weight:400"><input type="checkbox" data-num="' + k[0] + '"' + (numsDe(x).indexOf(k[0]) >= 0 ? ' checked' : '') + '><span><b>' + k[0] + '</b> ' + k[1] + '</span></label>'; }).join('') + '</div></div></div>';
    M.modal('<div class="modal-head"><h3>' + (nueva ? 'Nueva secci\u00f3n' : 'Cambiar la secci\u00f3n ' + h(x.c)) + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn btn-sm" data-act="closeModal">Cancelar</button><button class="btn btn-sm btn-primary" data-act="bibSave" id="bib-save">Enviar al socio</button></div>', 'md');
    return true;
  }
  function bibNo(t) { M.toast(t); return false; }
  ACT.bibNew = function () {
    if (M.ME.rol !== 'T-MET') { return bibNo('Solo metodolog\u00eda cambia la biblioteca. Usuario actual: ' + M.ME.rolTxt); }
    if (M.BIB.pend) { return bibNo(pendTxt()); }
    return bibVentana(null);
  };
  ACT.bibEdit = function (el) {
    if (M.ME.rol !== 'T-MET') { return bibNo('Solo metodolog\u00eda cambia la biblioteca. Usuario actual: ' + M.ME.rolTxt); }
    if (M.BIB.pend) { return bibNo(pendTxt()); }
    var n = nodo(el.getAttribute('data-node')); return n ? bibVentana(n) : false;
  };
  ACT.bibSave = function (el) {
    var B = M.BIB, nueva = !F.bibEd, g = function (id) { return ((M.$('#' + id) || {}).value || '').trim(); };
    function no(t) { var x = M.$('#bn-error'); if (x) { x.textContent = t; x.style.display = ''; } M.toast(t); return false; }
    if (M.ME.rol !== 'T-MET') { return no('Solo metodolog\u00eda cambia la biblioteca. Usuario actual: ' + M.ME.rolTxt); }
    var c = nueva ? g('bn-cod').toUpperCase() : F.bibEd, t = g('bn-tit'), prot = g('bn-prot'), plant = g('bn-plan'), peso = Number(g('bn-peso')), norma = g('bn-norma');
    var ins = BIB_INS.filter(function (i) { var x = M.$('[data-ins="' + i + '"]'); return x && x.checked; }), nums = BIB_NUM.map(function (k) { return k[0]; }).filter(function (k) { var x = M.$('[data-num="' + k + '"]'); return x && x.checked; });
    if (!/^(RE|A|[1-9]\d?(\.[1-9]\d?)?)$/.test(c)) { return no('El c\u00f3digo es un cap\u00edtulo o subcap\u00edtulo, por ejemplo 2.9'); }
    if (!t || !prot || !plant) { return no('T\u00edtulo, protocolo y plantilla son obligatorios'); }
    if (!(peso >= 1 && peso <= 50) || peso !== Math.floor(peso)) { return no('El peso va de 1 a 50'); }
    if (!ins.length) { return no('Escoja al menos un insumo entre ' + BIB_INS.join(', ')); }
    if (B.pend) { return no(pendTxt()); }
    var antes = nodo(c);
    if (nueva && antes) { return no('Ya existe la secci\u00f3n ' + c); }
    if (!nueva && !antes) { return no('Esa secci\u00f3n no est\u00e1 en la biblioteca de este encargo'); }
    var nv = bibNumero(), nuevo = { c: c, t: t, peso: peso, ins: ins, nums: nums, norma: norma, prot: prot, plant: plant }, cambio;
    if (antes) {
      var a = nodoEn(antes, B.version), ap = protOf(antes, B.version), q = [];
      if (a.t !== t) { q.push('t\u00edtulo'); } if (a.peso !== peso) { q.push('peso ' + a.peso + ' -> ' + peso); } if (a.ins.join() !== ins.join()) { q.push('insumos'); } if (numsDe(a).join() !== nums.join()) { q.push('numerales'); } if (a.norma !== norma) { q.push('normas'); } if (ap !== prot) { q.push('protocolo'); } if (a.plant !== plant) { q.push('plantilla'); }
      if (!q.length) { M.closeModal(el.closest('.modal-bg')); M.toast('Sin cambios'); return true; }
      cambio = 'Cambios en la secci\u00f3n ' + c + ': ' + q.join(', ');
    } else { cambio = 'Secci\u00f3n nueva ' + c + ': ' + t; }
    var cub = {}; B.nodos.filter(function (n) { return n.desde <= B.version && n.c !== c; }).forEach(function (n) { numsDe(nodoEn(n, B.version)).forEach(function (k) { cub[k] = 1; }); }); nums.forEach(function (k) { cub[k] = 1; });
    var sin = BIB_NUM.map(function (k) { return k[0]; }).filter(function (k) { return !cub[k]; });
    if (sin.length) { return no('Ninguna secci\u00f3n cubrir\u00eda ' + sin.join(', ') + ' del contenido m\u00ednimo del informe local (RN-PT-90)'); }
    if (antes) { B.pend = { v: nv, tipo: 'edit', c: c, nuevo: nuevo, txt: cambio, por: M.ME.id, f: M.iso(M.TODAY) }; }
    else { var nn = N(c, t, peso, ins, [], norma, prot, plant, nv); nn.nums = nums; B.nodos.push(nn); B.pend = { v: nv, tipo: 'nodo', c: c, txt: cambio, por: M.ME.id, f: M.iso(M.TODAY) }; }
    BSEL = c; M.closeModal(el.closest('.modal-bg')); M.persist(); M.renderBib();
    M.toast('Versi\u00f3n ' + nv + ' preparada: falta la aprobaci\u00f3n del socio. Mientras tanto rige la ' + B.version); return true;
  };
  ACT.bibApr = function () {
    var B = M.BIB, q = B.pend;
    if (!q) { return bibNo('Esa versi\u00f3n ya se decidi\u00f3'); }
    if (M.ME.rol !== 'T-SOC') { return bibNo('Solo el socio decide una versi\u00f3n de la biblioteca. Usuario actual: ' + M.ME.rolTxt); }
    if (q.tipo === 'edit') { var n = nodo(q.c), x = q.nuevo; n.cambios.push({ v: q.v, rep: true, t: x.t, peso: x.peso, ins: x.ins, nums: x.nums, norma: x.norma, prot: x.prot, plant: x.plant }); }
    B.version = q.v; B.versiones.push({ v: q.v, f: M.iso(M.TODAY), por: q.por, apr: M.ME.id, txt: q.txt });
    if (q.tipo === 'prop') { B.propuestas.filter(function (x) { return x.id === q.id; }).forEach(function (x) { x.estado = 'Aceptada'; }); }
    B.pend = null; M.persist(); M.renderBib();
    M.toast('Biblioteca versi\u00f3n ' + B.version + ' aprobada: rige para los encargos que se activen desde ahora; los activos siguen con la suya (RN-PT-04)'); return true;
  };
  ACT.bibRech = function () {
    var q = M.BIB.pend;
    if (!q) { return bibNo('Esa versi\u00f3n ya se decidi\u00f3'); }
    if (M.ME.rol !== 'T-SOC') { return bibNo('Solo el socio decide una versi\u00f3n de la biblioteca. Usuario actual: ' + M.ME.rolTxt); }
    M.ptMotivo('Devolver la versi\u00f3n ' + q.v, h(q.txt), 'Devolver', 'bibRechOk'); return true;
  };
  ACT.bibRechOk = function () {
    var B = M.BIB, q = B.pend;
    if (!q) { return bibNo('Esa versi\u00f3n ya se decidi\u00f3'); }
    if (M.ME.rol !== 'T-SOC') { return bibNo('Solo el socio decide una versi\u00f3n de la biblioteca. Usuario actual: ' + M.ME.rolTxt); }
    var nota = M.ptMotivoVal('', 'Para devolver la versi\u00f3n escriba el motivo'); if (!nota) { return false; }
    if (q.tipo === 'nodo') { B.nodos = B.nodos.filter(function (n) { return n.c !== q.c; }); if (BSEL === q.c) { BSEL = null; } }
    else if (q.tipo === 'prop') { var n = nodo(q.nodo); n.cambios = n.cambios.filter(function (x) { return x.v !== q.v; }); B.propuestas.filter(function (x) { return x.id === q.id; }).forEach(function (x) { x.estado = 'Devuelta'; }); }
    (B.devueltas = B.devueltas || []).push({ v: q.v, txt: q.txt, por: q.por, dev: M.ME.id, fPrep: q.f, f: M.iso(M.TODAY), nota: nota });
    B.pend = null; M.closeModal(); M.persist(); M.renderBib();
    M.toast('Versi\u00f3n ' + q.v + ' devuelta a metodolog\u00eda: sigue rigiendo la anterior'); return true;
  };
  ACT.propCambio = function (el) {
    var t = el.getAttribute('data-t'), x = mejora().filter(function (y) { return y.tipo === t; })[0];
    if (!x || x.n < M.mejoraAlerta()) { M.toast('Ese hallazgo a\u00fan no se repite lo suficiente'); return false; }
    M.BIB.propuestas.push({ id: M.uid('pr'), tipo: t, nodo: NODO_TIPO[t], txt: PROT_TIPO[t], estado: 'Propuesta', por: M.ME.id, n: x.n });
    M.persist(); M.renderBib(); M.toast('Propuesta enviada a metodolog\u00eda: cambiar el protocolo del ' + NODO_TIPO[t]); return true;
  };
  ACT.aceptarProp = function (el) {
    if (M.ME.rol !== 'T-MET') { M.toast('Solo metodolog\u00eda cambia la biblioteca. Usuario actual: ' + M.ME.rolTxt); return false; }
    var B = M.BIB, p = B.propuestas.filter(function (q) { return q.id === el.getAttribute('data-id'); })[0], n = nodo(p.nodo);
    if (B.pend) { M.toast(pendTxt()); return false; }
    var nv = bibNumero();
    n.cambios.push({ v: nv, prot: p.txt }); p.estado = 'En aprobaci\u00f3n';
    B.pend = { v: nv, tipo: 'prop', id: p.id, nodo: p.nodo, txt: 'Protocolo del ' + p.nodo + ' ajustado por hallazgos ' + p.tipo + ' repetidos en ' + p.n + ' encargos', por: M.ME.id, f: M.iso(M.TODAY) };
    BSEL = p.nodo; M.persist(); M.renderBib(); M.toast('Versi\u00f3n ' + nv + ' preparada: falta la aprobaci\u00f3n del socio. Mientras tanto rige la ' + B.version); return true;
  };

  /* ---------------- Persistencia ---------------- */
  var p0 = M.persist; M.persist = function () { p0(); M.save('bib', M.BIB); M.save('acc', M.ACC); M.save('invit', M.INVIT); M.save('min', M.MIN); M.save('usrx', M.USERS.filter(function (u) { return u.extra; })); };
  var r0 = M.resetMem; M.resetMem = function () { r0(); M.BIB = bibDef(); M.ACC = accDef(); M.INVIT = []; M.MIN = 0; M.USERS = M.USERS.filter(function (u) { return !u.extra; }); BSEL = null; M.ENCARGOS.forEach(M.docInit); };
  M.ENCARGOS.forEach(function (e) { if (e.alcance) { M.docInit(e); } });
})();
