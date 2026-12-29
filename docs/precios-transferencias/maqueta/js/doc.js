/* =====================================================================
   MAQUETA Precios de Transferencia - DOCUMENTO (arbol de la biblioteca),
   BIBLIOTECA METODOLOGICA, CARTERA, EXPEDIENTE, ACCESOS DEL CLIENTE,
   ENTREGABLES, ACUSES y XML 1125 DE EJEMPLO. Todo simulado: no hay IA real,
   no se envian correos ni se presenta nada ante la DIAN.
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
        { v: 3, f: '2026-02-01', por: 'u-met', txt: 'Nuevo subt\u00edtulo 2.8 Coberturas' }
      ],
      nodos: [
        N('RE', 'Resumen ejecutivo', 8, ['F1', 'FC3'], ['rango', 'fc3'], 'Decreto 1625 de 2016, arts. 1.2.2.2.1.1 a 1.2.2.2.1.5 (contenido del informe local)', 'Resumir el alcance, el m\u00e9todo, el rango y la conclusi\u00f3n. Sin cifras nuevas: todas salen de los cap\u00edtulos.', '{cliente} analiz\u00f3 sus operaciones con vinculados del a\u00f1o gravable {ag}. Con el m\u00e9todo {metodo} y el indicador {pli}, el resultado de la compa\u00f1\u00eda ({pliParte} %) {concl} el rango intercuartil [{q1} % ; {q3} %].'),
        N('1', 'Cap. 1 \u00b7 Marco legal y alcance', 6, ['F1'], [], 'Estatuto Tributario, arts. 260-1 a 260-11', 'Citar el r\u00e9gimen aplicable y el a\u00f1o gravable. Las normas salen de la biblioteca, no se escriben de memoria.', 'El informe se prepara bajo los art\u00edculos 260-1 a 260-11 del Estatuto Tributario para el a\u00f1o gravable {ag}.'),
        N('2.1', 'Cap. 2.1 \u00b7 Estructura del grupo', 8, ['F6'], [], 'Contenido del informe local: estructura (IL-1.1)', 'Describir la estructura con el organigrama del F6 y citar su RI-nn.', '{cliente} hace parte del grupo cuya matriz es {matriz}. Tiene {nVinc} vinculado(s) del exterior con operaciones en el a\u00f1o.'),
        N('2.2', 'Cap. 2.2 \u00b7 Actividad y negocio', 8, ['F1', 'F3'], [], 'Contenido del informe local: actividad (IL-1.2)', 'Describir la actividad y la evoluci\u00f3n de ventas. Toda cifra lleva su fuente RI-nn.', '{cliente} se dedica a {actividad}. Las ventas variaron {[[validacion: variaci\u00f3n de ventas sin fuente]]} frente al a\u00f1o anterior.', 1, { txt: 'variaci\u00f3n de ventas sin fuente', sug: 'eeff' }),
        N('2.5', 'Cap. 2.5 \u00b7 Funciones, activos y riesgos', 12, ['F1', 'F2'], [], 'Contenido del informe local: funciones, activos y riesgos (IL-1.5 a IL-1.7)', 'Redactar desde el F1 (funciones y activos) y la matriz de riesgos del F2. No copiar c\u00f3digos de pregunta ni respuestas literales.', 'La compa\u00f1\u00eda asume las funciones de compra, venta y log\u00edstica local {residuo}; los riesgos de mercado e inventario son limitados.'),
        N('2.8', 'Cap. 2.8 \u00b7 Coberturas', 4, ['F4'], [], 'Contenido del informe local: coberturas (IL-1.8)', 'Confirmar con el F4 si hay coberturas cambiarias con vinculados.', 'Sobre coberturas: {[[validacion: confirmar si hay coberturas cambiarias con vinculados]]}.', 3, { txt: 'confirmar si hay coberturas cambiarias con vinculados', sug: 'La compa\u00f1\u00eda no tiene coberturas cambiarias con vinculados, seg\u00fan el F4 aceptado' }),
        N('3.1', 'Cap. 3.1 \u00b7 Operaciones con vinculados', 12, ['MAT', 'MTX', 'F5'], [], 'Contenido del informe local: operaciones (IL-3.1)', 'Listar las operaciones de la matriz con su tipo y monto. La suma cuadra con la DI.', 'En {ag} la compa\u00f1\u00eda registr\u00f3 {nOps} operaci\u00f3n(es) con vinculados por {total}.'),
        N('3.2', 'Cap. 3.2 \u00b7 M\u00e9todo m\u00e1s apropiado', 12, ['FC3'], ['fc3', 'prest'], 'Estatuto Tributario, art. 260-3; contenido del informe local (IL-3.2)', 'Copiar el m\u00e9todo, el indicador y la justificaci\u00f3n del F-C3, con el descarte de los dem\u00e1s m\u00e9todos.', 'Se eligi\u00f3 el m\u00e9todo {metodo} con el indicador {pli}. Los dem\u00e1s m\u00e9todos se descartaron: {descarte}.'),
        N('3.10', 'Cap. 3.10 \u00b7 Rango y resultado', 14, ['FC3', 'CMP'], ['rango', 'prest'], 'Decreto 1625 de 2016, art. 1.2.2.2.4.5 (rango intercuartil)', 'Mostrar la tabla de rango con Q1, mediana y Q3 rotulados y la fuente de los comparables.', 'Con {nComp} comparables aceptados el rango intercuartil es [{q1} % ; {q3} %] con mediana {med} %. El resultado de la compa\u00f1\u00eda es {pliParte} %.'),
        N('4', 'Cap. 4 \u00b7 Conclusiones', 10, ['FC3'], ['rango', 'fc3', 'prest'], 'Estatuto Tributario, art. 260-2', 'Concluir solo con lo que dicen el 3.2 y el 3.10.', 'El resultado de {cliente} {concl} el rango; {ajusteTxt}'),
        N('A', 'Anexos', 6, ['MAT', 'F4'], [], 'Contenido del informe local: anexos (IL-3.12)', 'Adjuntar la matriz, los estados financieros y los contratos con su RI-nn.', 'Anexos: matriz de operaciones, estados financieros y contratos con vinculados (ver expediente).')
      ],
      propuestas: []
    };
  }
  M.BIB = M.load('bib', null) || bibDef();
  function ord(c) { if (c === 'RE') { return 0; } if (c === 'A') { return 99; } var p = c.split('.'); return +p[0] + (p[1] ? +p[1] / 100 : 0); }
  function protOf(n, ver) { return [n.prot].concat((n.cambios || []).filter(function (x) { return x.v <= ver; }).map(function (x) { return x.prot + ' (v' + x.v + ')'; })).join(' '); }
  M.bibVerDe = function (e) { return e.borrador || !e.bibVer ? M.BIB.version : e.bibVer; };
  M.docNodos = function (e) { var v = M.bibVerDe(e); return M.BIB.nodos.filter(function (n) { return n.desde <= v; }).sort(function (a, b) { return ord(a.c) - ord(b.c); }); };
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
    M.docNodos(e).forEach(function (x) { var s = e.doc.nodos[x.c]; if (s && x.usa.indexOf(tag) >= 0 && ['Aprobado', 'En revisi\u00f3n', 'Borrador IA'].indexOf(s.estado) >= 0) { s.estado = 'Desactualizado'; n++; } });
    var pq = tag === 'rango' && e.paquete && e.paquete.estado === 'Generado';
    if (pq) { e.paquete.estado = 'Desactualizado'; }
    if (n || pq) {
      e.doc.verificado = false;
      M.log(e, 'RN-PT-81: ' + n + ' secci\u00f3n(es) del documento' + (pq ? ' y el paquete DI' : '') + ' quedan Desactualizados porque ' + motivo);
      M.toast('RN-PT-81: ' + n + ' secci\u00f3n(es)' + (pq ? ' y el paquete DI' : '') + ' Desactualizados: ' + motivo);
    }
    return n;
  };

  /* ---------------- Pestana Documento ---------------- */
  var NSTYLE = { Pendiente: 't-slate', 'Borrador IA': 't-violet', 'En revisi\u00f3n': 't-amber', Aprobado: 't-green', Desactualizado: 't-rose' };
  function insEstado(e, k) {
    if (/^F\d$/.test(k) || k === 'MAT') { var st = e.forms[k].estado; if (st === 'No aplica') { return { ok: true, txt: k + ' \u00b7 no aplica' }; } var nbr = Object.keys(e.forms[k].brechas || {}).length; return { ok: st === 'Aceptado' && !!e.arrPor, txt: k + ' \u00b7 ' + st + (st === 'Aceptado' && !e.arrPor ? ' (sin C-ARR)' : '') + (nbr ? ' \u00b7 con ' + nbr + ' brecha(s) admitida(s)' : '') }; }
    if (k === 'FC3') { return { ok: !!(e.justMetodo && e.descarte), txt: 'F-C3 \u00b7 ' + (e.justMetodo && e.descarte ? 'guardado' : 'sin guardar') }; }
    if (k === 'MTX') { var a = L.validarMatriz(e).filter(function (x) { return x.sev === 'A'; }).length; return { ok: !a && (e.operaciones || []).length > 0, txt: 'Matriz \u00b7 ' + (e.operaciones || []).length + ' operaci\u00f3n(es)' + (a ? ', ' + a + ' error(es) A' : '') }; }
    if (k === 'CMP') { var n = (e.comparables || []).filter(function (c) { return c.estado === 'Aceptado'; }).length; return { ok: n >= 3, txt: 'Comparables \u00b7 ' + n + ' aceptado(s)' }; }
    return { ok: true, txt: k };
  }
  function insFalta(e, n) { return n.ins.map(function (k) { return insEstado(e, k); }).filter(function (s) { return !s.ok; }); }
  function marcar(t) { return h(t).replace(/\[\[validacion: ([^\]]+)\]\]/g, '<mark class="vmark">[[validaci\u00f3n: $1]]</mark>').replace(/\b(F\d\.\d+)\b/g, '<mark class="rmark" style="background:var(--t-rose-bg)">$1</mark>'); }
  M.tDoc = function (e) {
    if (!e.alcance.IL) { return '<div class="note blue">Este encargo no est\u00e1 obligado a informe local: no hay documento que construir.</div>'; }
    M.docSync(e);
    var d = e.doc, ns = M.docNodos(e), est = M.docEstado(e), ver = M.bibVerDe(e), firma = M.ME.cara === 'firma', res = M.docResiduos(e);
    var sel = F.docSel && d.nodos[F.docSel] && ns.some(function (n) { return n.c === F.docSel; }) ? F.docSel : ns[0].c;
    var stc = { 'En construcci\u00f3n': 't-amber', 'Listo para verificar': 't-blue', Candidato: 't-green', Publicado: 't-violet' }[est] || 't-slate';
    var html = '<div class="form-head" id="doc-head"><h5 style="margin:0;font-size:14px">Informe local \u00b7 \u00e1rbol de la biblioteca v' + ver + ' ' + (e.borrador ? '(provisional: se ancla al activar)' : '(anclada, RN-PT-04)') + '</h5><span class="pill ' + stc + '" id="doc-est">' + est + '</span><span class="sp"></span>';
    if (firma && !d.pub) { html += '<button class="btn btn-sm" data-act="docGenAll" id="doc-genall">' + I('sparkles') + 'Redactar pendientes (IA simulada)</button><button class="btn btn-sm btn-primary" data-act="docVerif" id="doc-verif">' + I('check') + 'Verificaci\u00f3n cruzada</button>'; }
    html += '</div>';
    html += '<div style="display:flex;gap:10px;align-items:center;margin:8px 0 12px" id="doc-av"><span class="muted" style="font-size:12px">Avance por peso de las secciones aprobadas</span>' + M.barHtml(M.docAvance(e)) + '<span class="muted" style="font-size:12px">' + M.docMarcas(e) + ' marca(s) de validaci\u00f3n</span></div>';
    if (d.pub) { html += '<div class="note blue" id="doc-pub">Versi\u00f3n ' + d.pub.v + ' publicada el ' + M.fd(M.parseIso(d.pub.f)) + ' por ' + h(M.user(d.pub.por).nombre) + '. Es inmutable: SHA-256 ' + d.pub.sha.slice(0, 16) + '\u2026 (simulado).</div>'; }
    if (res.length) { html += '<div class="note" id="doc-res" style="background:var(--t-rose-bg);margin-bottom:10px"><b>Residuos en el texto (RN-PT-88):</b> ' + res.map(function (r) { return h(r.txt); }).join(' \u00b7 ') + (firma && !d.pub ? ' <button class="btn btn-sm" data-act="ndQuitar" id="nd-quitar">Quitar residuos</button>' : '') + '</div>'; }
    var ins = {}; ns.forEach(function (n) { n.ins.forEach(function (k) { ins[k] = 1; }); });
    html += '<div class="sec" id="doc-ins" style="margin-bottom:12px"><div class="sec-h">' + I('clipboard') + '<h5>Insumos que pide el \u00e1rbol</h5></div><div style="display:flex;gap:6px;flex-wrap:wrap">' + Object.keys(ins).map(function (k) { var s = insEstado(e, k); return '<span class="pill ' + (s.ok ? 't-green' : 't-amber') + '">' + h(s.txt) + '</span>'; }).join('') + '</div></div>';
    html += '<div style="display:grid;grid-template-columns:270px 1fr;gap:12px"><div class="sec" id="doc-tree" style="padding:8px">';
    html += ns.map(function (n) { var s = d.nodos[n.c]; return '<div class="fitem" data-act="docSel" data-node="' + n.c + '" style="padding:6px 8px;' + (n.c === sel ? 'border-color:var(--ink);' : '') + '"><span style="font-size:12px;flex:1">' + h(n.t) + (n.desde > 3 ? ' <span class="pill t-violet">v' + n.desde + '</span>' : '') + '</span><span class="pill ' + NSTYLE[s.estado] + '" style="font-size:10.5px">' + s.estado + '</span></div>'; }).join('');
    html += '</div><div class="sec" id="doc-panel">' + panel(e, nodo(sel), ver, firma) + '</div></div>';
    return html;
  };
  function panel(e, n, ver, firma) {
    var s = e.doc.nodos[n.c], pub = !!e.doc.pub, mk = marcasDe(s.texto);
    var html = '<div class="sec-h">' + I('file') + '<h5>' + h(n.t) + '</h5><span class="sp"></span><span class="pill ' + NSTYLE[s.estado] + '" id="nd-estado">' + s.estado + '</span><span class="pill t-slate">Peso ' + n.peso + '</span></div>';
    html += '<div class="kv" style="margin-bottom:10px"><div><div class="k">Protocolo de la biblioteca</div><div class="v" style="font-weight:400;font-size:12.5px" id="nd-prot">' + h(protOf(n, ver)) + '</div></div><div><div class="k">Normas</div><div class="v" style="font-weight:400;font-size:12.5px">' + h(n.norma) + ' <span class="src">fuente: biblioteca v' + ver + '</span></div></div></div>';
    html += '<div style="margin-bottom:10px" id="nd-ins"><div class="muted" style="font-size:11.5px;margin-bottom:4px">Insumos (RN-PT-85: sin insumo aceptado no se redacta)</div>' + n.ins.map(function (k) { var x = insEstado(e, k); return '<span class="pill ' + (x.ok ? 't-green' : 't-amber') + '" style="margin-right:6px">' + h(x.txt) + '</span>'; }).join('') + '</div>';
    html += '<div style="margin-bottom:10px"><div class="muted" style="font-size:11.5px;margin-bottom:4px">Plantilla</div><code style="font-size:11.5px;white-space:normal">' + h(n.plant) + '</code></div>';
    html += '<div style="margin-bottom:10px"><div class="muted" style="font-size:11.5px;margin-bottom:4px">Texto' + (s.estado === 'Borrador IA' ? ' \u00b7 borrador de IA (simulado): nadie lo ha aceptado (RN-PT-84)' : '') + '</div><div id="nd-texto" style="border:1px solid var(--line-2);border-radius:10px;padding:10px;min-height:46px;font-size:13px;line-height:1.5">' + (s.texto ? marcar(s.texto) : '<span class="muted">Sin redactar.</span>') + '</div>';
    if (mk.length && firma && !pub) { html += '<div style="margin-top:6px;display:flex;gap:6px;flex-wrap:wrap">' + mk.map(function (m, i) { return '<button class="btn btn-sm" data-act="ndFuente" data-node="' + n.c + '" data-i="' + i + '" id="nd-fuente-' + i + '">' + I('link') + 'Validar con fuente: ' + h(m.slice(14, -2)) + '</button>'; }).join('') + '</div>'; }
    html += '</div>';
    if (firma && !pub && M.novEditBtn) { html += '<div style="margin-bottom:8px">' + M.novEditBtn(e, n.c) + '</div>'; }
    if (s.por) { html += '<div class="muted" style="font-size:11.5px;margin-bottom:8px">\u00daltima acci\u00f3n: ' + h(M.user(s.por).nombre) + (s.f ? ' \u00b7 ' + M.fd(M.parseIso(s.f)) : '') + '</div>'; }
    if (firma && !pub) {
      html += '<div style="display:flex;gap:8px;flex-wrap:wrap">';
      if (s.estado === 'Pendiente' || s.estado === 'Desactualizado') { html += '<button class="btn btn-sm btn-primary" data-act="ndGen" data-node="' + n.c + '" id="nd-gen">' + I('sparkles') + 'Redactar con IA (simulado)</button>'; }
      if (s.estado === 'Borrador IA') { html += '<button class="btn btn-sm" data-act="ndAcc" data-node="' + n.c + '" id="nd-acc">' + I('check') + 'Aceptar borrador para revisi\u00f3n</button>'; }
      if (s.estado === 'En revisi\u00f3n') { html += '<button class="btn btn-sm btn-primary" data-act="ndApr" data-node="' + n.c + '" id="nd-apr">' + I('checkc') + 'Aprobar secci\u00f3n</button>'; }
      html += '</div>';
    }
    return html;
  }
  function rerender() { if (F.e && F.tab === 'documento') { M.refreshFicha(); } else if (F.e) { M.refreshFicha(); } }
  ACT.docSel = function (el) { F.docSel = el.getAttribute('data-node'); rerender(); };
  function gen(e, n) {
    var s = e.doc.nodos[n.c];
    s.estado = 'Borrador IA'; s.texto = genTexto(e, n, false); s.por = M.ME.id; s.f = M.iso(M.TODAY);
    if (n.usa.indexOf('fc3') >= 0 || n.c === '3.2') { s.met = M.metodoIL(e); s.pli = M.pliIL(e); }
    /* Foto de lo que el informe dice, para el cotejo con la declaracion (RN-PT-87) */
    if (n.c === '3.2') { s.cot = M.cotSnap(e); }
    if (n.usa.indexOf('rango') >= 0) { s.cotR = M.cotRango(e); }
  }
  ACT.ndGen = function (el) {
    var e = F.e, n = nodo(el.getAttribute('data-node')), fal = insFalta(e, n);
    if (fal.length) { M.toast('RN-PT-85: el ' + n.c + ' no se redacta; falta ' + fal.map(function (x) { return x.txt; }).join(', ')); return false; }
    gen(e, n); e.doc.verificado = false;
    M.log(e, 'Secci\u00f3n ' + n.c + ' redactada como Borrador IA (simulado, sin IA real) a partir de la plantilla de la biblioteca v' + M.bibVerDe(e));
    rerender(); M.toast('Borrador IA del ' + n.c + ': rev\u00edselo y ac\u00e9ptelo (RN-PT-84)'); return true;
  };
  ACT.docGenAll = function () {
    var e = F.e, ok = [], no = [];
    M.docNodos(e).forEach(function (n) { var s = e.doc.nodos[n.c]; if (s.estado !== 'Pendiente' && s.estado !== 'Desactualizado') { return; } if (insFalta(e, n).length) { no.push(n.c); return; } gen(e, n); ok.push(n.c); });
    if (ok.length) { e.doc.verificado = false; M.log(e, ok.length + ' secci\u00f3n(es) redactadas como Borrador IA (simulado): ' + ok.join(', ')); }
    rerender(); M.toast(ok.length + ' borrador(es) IA' + (no.length ? '; sin insumos (RN-PT-85): ' + no.join(', ') : '')); return true;
  };
  ACT.ndAcc = function (el) { var e = F.e, c = el.getAttribute('data-node'), s = e.doc.nodos[c]; s.estado = 'En revisi\u00f3n'; s.por = M.ME.id; s.f = M.iso(M.TODAY); M.log(e, 'Borrador IA del ' + c + ' aceptado por ' + M.ME.nombre + ': pasa a En revisi\u00f3n (RN-PT-84)'); rerender(); M.toast('El ' + c + ' pasa a En revisi\u00f3n'); return true; };
  /* Validar una cifra marcada: el dato y su soporte (RI) se piden por separado y sin valor precargado */
  var FU = null;
  M.fuenteModal = function (e, que, cb) {
    var vistos = {}, ris = '<option value="">Elija el soporte</option>' + (e.expediente || []).filter(function (r) { if (vistos[r.ri]) { return false; } vistos[r.ri] = 1; return true; }).map(function (r) { return '<option value="' + r.ri + '">' + r.ri + ' \u00b7 ' + h(r.nombre) + '</option>'; }).join('');
    FU = cb;
    M.modal('<div class="modal-head"><div><h3>Validar la cifra con su fuente</h3><p>' + h(que) + '</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body"><div class="fx"><div class="fld w6"><label>Dato validado, como queda en el texto <span class="req">*</span></label><input class="in" id="vf-cifra" placeholder="Escr\u00edbalo tal como lo respalda el soporte"></div><div class="fld w6"><label>Soporte del expediente (RI) <span class="req">*</span></label><select class="in" id="vf-ri">' + ris + '</select><span class="help">Ninguna cifra sin fuente (RN-PT-82)</span></div></div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="vfOk" id="vf-ok">Validar</button></div>', 'sm');
  };
  ACT.vfOk = function () {
    var v = M.$('#vf-cifra').value.trim(), ri = M.$('#vf-ri').value;
    if (!v) { M.$('#vf-cifra').closest('.fld').classList.add('err'); M.toast('Escriba el dato validado: la marca no se cierra en blanco (RN-PT-82)'); return false; }
    if (!ri) { M.$('#vf-ri').closest('.fld').classList.add('err'); M.toast('Elija el soporte del expediente: sin fuente la cifra no queda validada (RN-PT-82)'); return false; }
    var cb = FU; FU = null; M.closeModal(); if (cb) { cb(v + ' (' + ri + ')'); } return true;
  };
  ACT.ndFuente = function (el) {
    var e = F.e, c = el.getAttribute('data-node'), s = e.doc.nodos[c], i = +el.getAttribute('data-i'), mk = marcasDe(s.texto)[i];
    if (!mk) { return false; }
    M.fuenteModal(e, mk.slice(14, -2), function (v) {
      var k = 0; s.texto = s.texto.replace(/\[\[validacion: [^\]]+\]\]/g, function (all) { return k++ === i ? v : all; });
      M.log(e, 'Marca de validaci\u00f3n del ' + c + ' resuelta por ' + M.ME.nombre + ': ' + v); rerender(); M.toast('Marca resuelta con su fuente');
    });
    return true;
  };
  ACT.ndApr = function (el) {
    var e = F.e, c = el.getAttribute('data-node'), s = e.doc.nodos[c], mk = marcasDe(s.texto).length;
    if (mk) { M.toast('RN-PT-82: el ' + c + ' tiene ' + mk + ' marca(s) [[validaci\u00f3n]] sin resolver; no se aprueba'); return false; }
    s.estado = 'Aprobado'; s.por = M.ME.id; s.f = M.iso(M.TODAY);
    M.log(e, 'Secci\u00f3n ' + c + ' aprobada por ' + M.ME.nombre + ': avance del documento ' + M.docAvance(e) + ' %'); rerender(); M.toast('El ' + c + ' queda Aprobado \u00b7 avance ' + M.docAvance(e) + ' %'); return true;
  };
  ACT.ndQuitar = function () {
    var e = F.e, otros = otrosClientes(e), n = 0;
    M.docNodos(e).forEach(function (x) { var s = e.doc.nodos[x.c]; if (!s.texto) { return; } var t0 = s.texto; s.texto = s.texto.replace(/\s*\([^)]*\bF\d\.\d+\b[^)]*\)/g, '').replace(/\bF\d\.\d+\b/g, ''); otros.forEach(function (o) { s.texto = s.texto.split(o).join('[nombre retirado]'); }); if (s.texto !== t0) { n++; } });
    M.log(e, 'Residuos retirados del texto por ' + M.ME.nombre + ' en ' + n + ' secci\u00f3n(es) (RN-PT-88)'); rerender(); M.toast('Residuos retirados en ' + n + ' secci\u00f3n(es)'); return true;
  };
  function addExp(e, nombre, tam, alertas) {
    var x = e.expediente = e.expediente || [], prev = x.filter(function (r) { return r.nombre === nombre; });
    var ri = prev.length ? prev[0].ri : 'RI-' + ('0' + (x.reduce(function (a, r) { return Math.max(a, +r.ri.slice(3)); }, 0) + 1)).slice(-2);
    var r = { ri: ri, nombre: nombre, tam: tam, v: prev.length + 1, por: M.ME.id, f: M.iso(M.TODAY), sha: M.sha(e.id + nombre + (prev.length + 1) + M.iso(M.TODAY)), mal: 'OK', alertas: alertas || [] };
    x.push(r); return r;
  }
  M.addExp = addExp;
  ACT.docVerif = function () {
    var e = F.e, d = e.doc, ns = M.docNodos(e), pend = ns.filter(function (n) { return d.nodos[n.c].estado !== 'Aprobado'; });
    if (pend.length) { M.toast('Verificaci\u00f3n: faltan ' + pend.length + ' secci\u00f3n(es) por aprobar (' + pend.map(function (n) { return n.c; }).join(', ') + ')'); return false; }
    var mk = M.docMarcas(e); if (mk) { M.toast('Verificaci\u00f3n: ' + mk + ' marca(s) sin resolver (RN-PT-82)'); return false; }
    if (e.paquete && e.paquete.estado === 'Desactualizado') { M.log(e, 'Verificaci\u00f3n cruzada detenida: el paquete de soporte de la declaraci\u00f3n est\u00e1 Desactualizado (RN-PT-81); el cotejo AL-DI se hace contra el paquete vigente'); M.persist(); M.toast('Verificaci\u00f3n: el paquete de la declaraci\u00f3n est\u00e1 Desactualizado (RN-PT-81). Gen\u00e9relo de nuevo en la Matriz y vuelva a verificar'); return false; }
    var cj = M.cotejo(e);
    if (cj.length) {
      var txt = cj.map(function (x) { return 'fila ' + x.fila + ' ' + x.campo + ': la DI dice ' + x.di + ' y el informe ' + x.al; }).join('; ');
      var rep = addExp(e, 'reporte-cotejo-al-di-' + M.iso(M.TODAY) + '.pdf', '0,1 MB');
      var ab = (e.hallazgos || []).filter(function (x) { return x.tipo === 'AL-DI' && M.hzAbierto(x); })[0];
      if (!ab) { e.hallazgos.push({ id: M.uid('h'), sev: 'A', tipo: 'AL-DI', ri: rep.ri, txt: 'Cotejo AL-DI autom\u00e1tico: ' + txt, estado: 'Abierto', por: M.ME.id, f: M.iso(M.TODAY), auto: true }); }
      d.verificado = false;
      M.log(e, 'Verificaci\u00f3n cruzada: cotejo AL-DI con diferencias (' + txt + '); reporte ' + rep.ri + (ab ? '; ya hab\u00eda un hallazgo A abierto' : '; hallazgo A creado') + '. El documento no pasa a Candidato (RN-PT-87)');
      rerender(); M.toast('Cotejo AL-DI con diferencias: ' + (ab ? 'sigue el hallazgo A abierto' : 'hallazgo A creado') + '; el documento no pasa a Candidato (RN-PT-87)'); return false;
    }
    var res = M.docResiduos(e); if (res.length) { M.toast('Verificaci\u00f3n: ' + res.length + ' residuo(s) en el texto (RN-PT-88)'); rerender(); return false; }
    d.verificado = true; M.log(e, 'Verificaci\u00f3n cruzada sin diferencias por ' + M.ME.nombre + ': cotejo AL-DI, marcas y residuos en cero. Documento en Candidato (RN-PT-86)');
    rerender(); M.toast('Documento en Candidato: puede ir a la firma del socio'); return true;
  };

  /* ---------------- Publicacion y activacion ---------------- */
  function pubDe(e, por, f) {
    var a = []; if (e.alcance.IL) { a.push('Informe local ' + e.codigo + ' (Word)', 'Informe local ' + e.codigo + ' (PDF)'); } if (e.alcance.IM && M.imPendiente && !(e.im && e.im.delGrupo)) { a.push('Informe maestro ' + e.codigo + ' (Word)', 'Informe maestro ' + e.codigo + ' (PDF)'); } a.push('Matriz y rango ' + e.codigo + ' (Excel)'); if (e.alcance.DI) { a.push('Paquete DI 1125 ' + e.codigo + ' (tabla y XML de ejemplo)'); }
    return { v: 1, f: f, por: por, sha: M.sha(e.id + 'pub' + f), archivos: a.map(function (n) { return { n: n, sha: M.sha(e.id + n) }; }), links: {} };
  }
  ACT.fPublicar = function () {
    var e = F.e;
    if (M.ME.rol !== 'T-GER') { M.toast('Solo el gerente (T-GER) publica la versi\u00f3n. Usuario actual: ' + M.ME.rolTxt); return false; }
    e.doc = e.doc || { nodos: {}, verificado: false, pub: null };
    if (e.doc.pub) { M.toast('La versi\u00f3n ' + e.doc.pub.v + ' ya est\u00e1 publicada y es inmutable'); return false; }
    M.recalc(e);
    if (!e.aprobadoPor) { var ult = (e.emiHist || [])[(e.emiHist || []).length - 1]; M.toast('No se publica: falta la aprobaci\u00f3n del socio (C-EMI)' + (ult ? '. La anterior qued\u00f3 sin efecto: ' + ult.motivo : '')); return false; }
    var falt = M.emiFaltas(e);
    if (falt.length) { M.log(e, 'Publicaci\u00f3n bloqueada para ' + M.ME.nombre + ': ' + falt.join('; ')); M.persist(); M.toast('No se publica: ' + falt[0]); return false; }
    e.doc.pub = pubDe(e, M.ME.id, M.iso(M.TODAY)); e.doc.pub.v = e.doc.nextV || 1; e.doc.pub.emi = { por: e.aprobadoPor, f: e.emiF || '' };
    M.log(e, 'Versi\u00f3n ' + e.doc.pub.v + ' publicada por ' + M.ME.nombre + ': ' + e.doc.pub.archivos.length + ' archivo(s), inmutable, SHA-256 ' + e.doc.pub.sha.slice(0, 16) + '\u2026 (simulado). El cliente la ve en Entregables. El encargo pasa a Entregado: desde aqu\u00ed corre el plazo del cliente para presentar');
    M.refreshFicha(); M.toast('Versi\u00f3n ' + e.doc.pub.v + ' publicada (inmutable): el cliente ya ve los entregables y puede presentar'); return true;
  };
  function progsPorDisparar(e) { return M.PROGS.filter(function (p) { return p.encId === e.id && p.activa && p.estado === 'Programada' && M.disparoDe(p) <= M.TODAY; }); }
  ACT.fActivar = function () {
    var e = F.e, c = M.cliente(e.clienteId);
    if (['T-SOC', 'T-GER'].indexOf(M.ME.rol) < 0) { M.toast('Activan el encargo el socio o el gerente. Usuario actual: ' + M.ME.rolTxt); return false; }
    if (!e.borrador) { M.toast('El encargo ya est\u00e1 activo'); return false; }
    var ps = progsPorDisparar(e), limP = M.iso(M.limPropuesta(e));
    var body = '<p style="margin:0 0 8px">Al activar: se ancla la biblioteca <b>v' + M.BIB.version + '</b> (RN-PT-04), se disparan <b>' + ps.length + '</b> flujo(s) ya vencidos y sale este aviso al cliente:</p>';
    body += '<div id="act-aviso" style="border:1px solid var(--line-2);border-radius:10px;padding:10px;font-size:12.5px;background:var(--surface-3)"><b>Para:</b> ' + h(c.contacto) + '<br><b>Asunto:</b> Su encargo de precios de transferencia del a\u00f1o gravable ' + e.ag + ' est\u00e1 activo<br><br>Hola. ' + h(M.ME.nombre) + ' activ\u00f3 su encargo. Ingrese al portal de la firma para ver qu\u00e9 le falta y diligenciar los formularios. Fecha l\u00edmite para entregar su informaci\u00f3n: <b id="act-lim-txt">' + M.fd(M.parseIso(limP)) + '</b>.<br><span class="muted">Sin cifras, sin nombres de vinculados y sin adjuntos (RN-PT-96). Correo simulado.</span></div>';
    body += '<div class="fld" id="act-lim-box" style="margin-top:10px"><label>Fecha l\u00edmite de insumos del cliente <span class="req">*</span></label><input class="in" type="date" id="act-lim" data-on="change:actLim" value="' + limP + '" min="' + M.iso(M.TODAY) + '" style="max-width:190px"><span class="help" id="act-lim-help">' + M.limPropuestaTxt(e) + ' Puede cambiarla antes de activar. Pasada esa fecha, cada formulario que siga en manos del cliente cuenta como pendiente vencido en el sem\u00e1foro. Vencimiento legal: ' + M.fd(e.vence) + '.</span></div>';
    body += '<div class="muted" style="font-size:11.5px;margin-top:8px">' + (ps.length ? 'Flujos: ' + ps.map(function (p) { return p.flujo; }).join(', ') : 'Ning\u00fan flujo est\u00e1 vencido hoy: el programador los dispara en su fecha.') + '</div>';
    M.modal('<div class="modal-head"><h3>Activar ' + e.codigo + '</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="actOk" id="act-ok">' + I('zap') + 'Activar y enviar aviso</button></div>', 'md');
    return true;
  };
  ACT.actOk = function (el) {
    var e = F.e, ps = progsPorDisparar(e), limEl = M.$('#act-lim'), lim = limEl ? limEl.value : M.iso(M.limPropuesta(e)), limErr = M.limValida(e, lim);
    if (limErr) { M.toast(limErr); F.limBloq = (F.limBloq || 0) + 1; return false; }
    M.closeModal(el.closest('.modal-bg'));
    e.borrador = false; e.bibVer = M.BIB.version; e.activado = { por: M.ME.id, f: M.iso(M.TODAY) }; e.limInsumos = lim; e.reglasPt = { solo: !!(L.param(e.ag) || {}).jncSoloTopeJnc, obl: !!(L.param(e.ag) || {}).noReflJncObligan };
    M.log(e, 'Encargo activado por ' + M.ME.nombre + ': biblioteca v' + e.bibVer + ' anclada (RN-PT-04), ' + ps.length + ' flujo(s) disparado(s), fecha l\u00edmite de insumos del cliente ' + M.fd(M.parseIso(lim)) + ', aviso al cliente sin cifras (RN-PT-96, correo simulado)');
    var cli = M.cliente(e.clienteId), nu = null;
    if (!M.USERS.some(function (u) { return u.clienteId === e.clienteId; })) {
      nu = { id: M.uid('cu'), nombre: cli.admNom || ('Administrador ' + cli.nombre), rol: 'C-ADM', rolTxt: 'Administrador del cliente', cara: 'cliente', clienteId: cli.id, color: '#7C3AED', correo: cli.contacto, extra: true };
      M.USERS.push(nu); M.ACC[nu.id] = { estado: 'Invitado', inv: M.iso(M.TODAY), paso: 'clave', secs: ALL.slice() };
      M.log(e, 'Invitaci\u00f3n al portal enviada a ' + nu.nombre + ' (' + nu.correo + '): administrador del cliente, v\u00e1lida 72 h, con doble factor (correo simulado)');
    }
    ps.forEach(function (p) { M.disparar(p, true); });
    M.docSync(e);
    M.refreshFicha(); M.toast('Encargo activo: biblioteca v' + e.bibVer + ' anclada \u00b7 ' + ps.length + ' tarjeta(s) en el tablero' + (nu ? ' \u00b7 invitaci\u00f3n enviada a ' + nu.nombre : '')); return true;
  };

  /* ---------------- Expediente (RN-PT-42 y RN-PT-44) ---------------- */
  /* El cliente deja constancia de que vio el ajuste que concluye el estudio (se le muestra en el portal, nunca por correo) */
  ACT.entAjOk = function () {
    var e = F.e, aj = M.ajusteDe ? M.ajusteDe(e) : null; if (!e || M.ME.cara !== 'cliente' || !aj || !aj.conf || e.ajVisto) { return false; }
    e.ajVisto = { por: M.ME.id, f: M.iso(M.TODAY), monto: aj.conf.monto };
    M.log(e, M.ME.nombre + ' vio en el portal el resultado del estudio: ajuste a la mediana de ' + M.money(aj.conf.monto) + ' (casilla 86 del 1125)');
    M.persist(); M.refreshFicha(); M.toast('Queda constancia de que vio el resultado del estudio'); return true;
  };
  M.expDe = function (e, nombre) { var x = (e.expediente || []).filter(function (r) { return r.nombre === nombre; }); return x[x.length - 1] || null; };
  M.subir = function (e, fk, k) {
    var otro = M.CLIENTES.filter(function (c) { return c.id !== e.clienteId && c.modos.indexOf('firma') >= 0; })[0];
    var S = { organigrama: ['organigrama-grupo.pdf', '0,8 MB'], matrizXls: ['matriz-operaciones-2025.xlsx', '0,3 MB'], contratos: ['contratos-intercompania.zip', '4,1 MB'], eeff: ['eeff-2025-firmados.pdf', '60 MB'], anexos: ['anexos-eeff-2025.xlsx', '2,4 MB'], matrizPlantilla: ['plantilla-MAT-' + e.codigo + '-diligenciada.xlsx', '0,1 MB'] }[k];
    if (!S) { S = [(M.EJEMPLO[fk] && M.EJEMPLO[fk][k]) || 'soporte.pdf', '0,5 MB']; }
    var al = k === 'anexos' ? ['Alerta RN-PT-44: la hoja "' + (otro ? otro.nombre : 'OTRO CLIENTE') + '" es de otro cliente de la firma', 'Alerta RN-PT-44: 2 v\u00ednculos externos a otros libros (consolidado-grupo.xlsx)'] : [];
    var r = addExp(e, S[0], S[1], al);
    /* RN-PT-44: al cliente solo le llegan los avisos tecnicos (macros, vinculos, hojas ocultas). Que una hoja parezca de
       otra empresa lo ve unicamente la firma: decirselo al cliente dejaria deducir quien mas es cliente. */
    if (al.length) { r.alertasCli = ['Aviso: el libro trae 2 v\u00ednculos a otros archivos. Rev\u00edselos antes de enviarlo (RN-PT-44).']; }
    M.log(e, 'Archivo ' + r.nombre + ' cargado por ' + M.ME.nombre + ': ' + r.ri + ' v' + r.v + ', ' + r.tam + ', SHA-256 ' + r.sha.slice(0, 8) + '\u2026, antimalware OK (simulado)' + (al.length ? '. ' + al.join('. ') : ''));
    return { nombre: r.nombre, toast: 'Archivo cargado (simulado): ' + r.nombre + ' \u00b7 ' + r.ri + ' v' + r.v + ' \u00b7 SHA-256 ' + r.sha.slice(0, 8) + '\u2026' + (r.tam === '60 MB' ? ' \u00b7 60 MB subidos por partes' : '') + (M.ME.cara === 'cliente' ? (r.alertasCli ? ' \u00b7 ' + r.alertasCli.length + ' aviso(s)' : ' \u00b7 antimalware OK') : al.length ? ' \u00b7 ' + al.length + ' alerta(s) RN-PT-44' : ' \u00b7 antimalware OK') };
  };
  function esCli(p) { var u = M.user(p); return p === 'cliente' || (u && u.cara === 'cliente'); }
  M.expedienteHtml = function (e) {
    var cl = M.ME.cara === 'cliente', x = (e.expediente || []).filter(function (r) { return !cl || esCli(r.por); });
    var html = '<div class="sec" id="exp-sec" style="margin-top:12px"><div class="sec-h">' + I('db') + '<h5>' + (cl ? 'Archivos que usted ha enviado' : 'Expediente del encargo (RN-PT-42: huella y versi\u00f3n, nunca se sobrescribe)') + '</h5><span class="sp"></span><span class="pill t-slate">' + x.length + ' archivo(s)</span></div>';
    html += x.length ? x.map(function (r) { return '<div class="obl-row" data-ri="' + r.ri + '"><span class="pill t-blue">' + r.ri + '</span><span>' + h(r.nombre) + ' <span class="src">v' + r.v + ' \u00b7 ' + r.tam + ' \u00b7 SHA-256 ' + r.sha.slice(0, 8) + '\u2026 \u00b7 ' + (r.por === 'cliente' ? 'cliente' : h(M.user(r.por).nombre)) + ' \u00b7 ' + M.fd(M.parseIso(r.f)) + '</span>' + ((cl ? (r.alertasCli || []) : r.alertas).length ? '<br><span class="exp-al" style="color:var(--t-rose);font-size:11.5px">' + (cl ? r.alertasCli : r.alertas).map(h).join(' \u00b7 ') + '</span>' : '') + '</span></div>'; }).join('') : '<div class="muted" style="font-size:12.5px">Sin archivos.</div>';
    return html + '</div>';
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
  function encCods(a) { return a && a.encs ? a.encs.map(function (id) { var e = M.enc(id); return e ? e.codigo : id; }).join(', ') : 'todos los encargos'; }
  function vencida(inv) { return M.diffDays(M.TODAY, M.parseIso(inv)) > 3; }
  function encsDe(cid) { return M.ENCARGOS.filter(function (e) { return e.clienteId === cid; }); }
  M.accesosHtml = function (e) {
    var us = M.USERS.filter(function (u) { return u.clienteId === e.clienteId && M.accEnc(M.ACC[u.id], e); }), inv = M.INVIT.filter(function (x) { return x.clienteId === e.clienteId && M.accEnc(x, e); });
    var row = function (nm, rol, a) { var st = a.bloq ? '<span class="pill t-rose" data-accb="1">Bloqueado el ' + M.fd(M.parseIso(a.bloq.f)) + '</span>' : M.accVencido(a) ? '<span class="pill t-rose" data-accv="1">Acceso vencido el ' + M.fd(M.parseIso(a.vence)) + '</span>' : a.estado === 'Activo' ? '<span class="pill t-green">Activo</span>' : vencida(a.inv) ? '<span class="pill t-rose">Invitaci\u00f3n vencida</span>' : '<span class="pill t-amber">Invitado el ' + M.fd(M.parseIso(a.inv)) + ' \u00b7 72 h</span>'; return '<div class="obl-row"><span>' + h(nm) + ' <span class="src">' + h(rol) + ' \u00b7 ' + (a.secs.length ? 'secciones ' + a.secs.join(', ') : 'solo lectura') + ' \u00b7 ' + (a.encs ? 'solo este encargo' : 'todos los encargos de la empresa') + (a.vence ? ' \u00b7 acceso hasta ' + M.fd(M.parseIso(a.vence)) : '') + '</span></span><span class="sp"></span>' + st + '</div>'; };
    var html = '<div class="sec" id="acc-sec" style="margin-top:12px"><div class="sec-h">' + I('users') + '<h5>Accesos del cliente (RN-PT-98)</h5></div><div class="muted" id="acc-nota" style="font-size:12px;margin-bottom:6px">Qui\u00e9n entra a los datos del cliente lo decide su administrador: \u00e9l invita a su equipo y a terceros, estos con fecha de vencimiento. La firma ve la lista y recibe el aviso; no invita a nadie a los datos del cliente.</div>';
    html += us.map(function (u) { var a = M.ACC[u.id] || { estado: 'Activo', secs: ALL }; return row(u.nombre, u.rolTxt, a) + (a.estado !== 'Activo' ? '<div style="text-align:right;margin:-4px 0 6px"><button class="btn btn-sm" data-act="reenviarInv" data-u="' + u.id + '">Reenviar invitaci\u00f3n</button></div>' : ''); }).join('');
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
    if (acU && (acU.bloq || M.accVencido(acU))) { return deny(acU.bloq ? 'su acceso est\u00e1 bloqueado' : 'su acceso venci\u00f3'); }
    if (acU && !M.accEnc(acU, e)) { return deny('su acceso no incluye este encargo'); }
    if (M.ME.rol === 'C-INV' && x && x.por !== M.ME.id) { return deny('un invitado externo solo ve lo que carg\u00f3 en las secciones que le asignaron'); }
    if (!x || !esCli(x.por)) { return deny('es un papel de trabajo interno de la firma'); }
    M.log(e, 'Archivo ' + x.ri + ' (' + x.nombre + ') visto por ' + M.ME.nombre + ' desde IP ' + IP + ' (simulada, RN-PT-97)'); M.persist();
    M.toast('Abriendo ' + x.nombre + ' (simulado)'); return true;
  };
  M.equipoHtml = function () {
    if (M.ME.rol !== 'C-ADM') { return ''; }
    var us = M.USERS.filter(function (u) { return u.clienteId === M.ME.clienteId; }), inv = M.INVIT.filter(function (x) { return x.clienteId === M.ME.clienteId; });
    var html = '<div class="sec" id="equipo" style="margin-top:12px"><div class="sec-h">' + I('users') + '<h5>Mi equipo</h5><span class="sp"></span><button class="btn btn-sm" data-act="equipoInv" id="eq-inv">' + I('plus') + 'Invitar</button></div>';
    html += us.map(function (u) { var a = M.ACC[u.id] || { secs: ALL, estado: 'Activo' }; return '<div class="obl-row"><span>' + h(u.nombre) + ' <span class="src">' + h(u.rolTxt) + ' \u00b7 ' + (a.secs.length ? a.secs.join(', ') : 'solo lectura') + ' \u00b7 ' + encCods(a) + '</span></span><span class="sp"></span>' + M.accPillCli(u) + '</div>'; }).join('');
    html += inv.map(function (x) { return '<div class="obl-row" data-inv="' + x.id + '"><span>' + h(x.nombre) + ' <span class="src">' + h(x.tipo) + ' \u00b7 ' + x.secs.join(', ') + ' \u00b7 ' + encCods(x) + (x.vence ? ' \u00b7 hasta ' + M.fd(M.parseIso(x.vence)) : '') + '</span></span><span class="sp"></span>' + (M.accVencido(x) ? '<span class="pill t-rose" data-accv="1">Acceso vencido</span>' : '<span class="pill t-amber">Invitado</span>') + '</div>'; }).join('');
    return html + '</div>';
  };
  ON.eqTipo = function (el) {
    var n = M.$('#eq-nom'), m = M.$('#eq-mail'), ext = el.value === 'Externo';
    if (n && m && (n.value === 'Tom\u00e1s Tesorer\u00eda' || n.value === 'Elena Externa')) { n.value = ext ? 'Elena Externa' : 'Tom\u00e1s Tesorer\u00eda'; m.value = ext ? 'elena@asesoresficticios.test' : 'tomas@empresademo.test'; }
    return true;
  };
  ACT.equipoInv = function () {
    var body = '<div class="fx"><div class="fld w3"><label>Nombre <span class="req">*</span></label><input class="in" id="eq-nom" value="Tom\u00e1s Tesorer\u00eda"></div><div class="fld w3"><label>Correo <span class="req">*</span></label><input class="in" id="eq-mail" value="tomas@empresademo.test"></div>';
    body += '<div class="fld w3"><label>Tipo</label><select class="in" id="eq-tipo" data-on="change:eqTipo"><option value="Colaborador">Colaborador de la empresa</option><option value="Externo">Invitado externo (asesor, revisor)</option></select></div><div class="fld w3"><label>Acceso hasta</label><input class="in" id="eq-vence" type="date"><span class="help">Obligatorio para externos (RN-PT-98)</span></div>';
    var mios = M.encVisibles().filter(function (e) { return e.etapa !== 'Presentado'; }).concat(M.encVisibles().filter(function (e) { return e.etapa === 'Presentado'; }));
    body += '<div class="fld w6"><label>Encargo al que entra <span class="req">*</span></label><select class="in" id="eq-enc">' + mios.map(function (e) { return '<option value="' + e.id + '">' + h(M.encTitulo(e)) + ' \u00b7 ' + h(M.cliente(e.clienteId).nombre) + ' (' + e.codigo + ')</option>'; }).join('') + '</select><span class="help">El acceso es por encargo: no ve los dem\u00e1s a\u00f1os ni las otras sociedades del grupo</span></div>';
    body += '<div class="fld w6"><label>Secciones que puede diligenciar <span class="req">*</span></label><div style="display:flex;gap:14px">' + ALL.map(function (k) { return '<label style="display:flex;gap:5px;font-size:13px"><input type="checkbox" class="eq-s" value="' + k + '">' + k + ' \u00b7 ' + h(M.FORMS[k].titulo) + '</label>'; }).join('') + '</div></div></div>';
    M.modal('<div class="modal-head"><h3>Invitar a su equipo</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="eqSave" id="eq-save">' + I('send') + 'Enviar invitaci\u00f3n</button></div>', 'md');
  };
  ACT.eqSave = function (el) {
    var nom = M.$('#eq-nom').value.trim(), mail = M.$('#eq-mail').value.trim(), tipo = M.$('#eq-tipo').value, ven = M.$('#eq-vence').value, encId = M.$('#eq-enc').value, encI = M.enc(encId), secs = M.$$('.eq-s').filter(function (c) { return c.checked; }).map(function (c) { return c.value; });
    if (!nom || !/@/.test(mail)) { M.toast('Nombre y correo son obligatorios'); return false; }
    if (!secs.length) { M.toast('Elija al menos una secci\u00f3n'); return false; }
    if (tipo === 'Externo' && !ven) { M.$('#eq-vence').closest('.fld').classList.add('err'); M.toast('Un invitado externo necesita fecha de vencimiento del acceso (RN-PT-98)'); return false; }
    M.INVIT.push({ id: M.uid('inv'), nombre: nom, correo: mail, tipo: tipo === 'Externo' ? 'Invitado externo' : 'Colaborador', secs: secs, encs: [encId], vence: ven || '', clienteId: M.ME.clienteId, inv: M.iso(M.TODAY), estado: 'Invitado' });
    M.log(encI, M.ME.nombre + ' invit\u00f3 a ' + nom + ' (' + (tipo === 'Externo' ? 'externo hasta ' + ven : 'colaborador') + ') a este encargo con las secciones ' + secs.join(', ') + '; invitaci\u00f3n v\u00e1lida 72 h (correo simulado sin cifras). Aviso a la firma: ' + M.user(encI.gerenteId || 'u-ger').nombre + '.');
    M.closeModal(el.closest('.modal-bg')); M.persist(); M.renderPortal(); M.toast('Invitaci\u00f3n enviada (simulado): v\u00e1lida 72 h; el correo no lleva cifras ni adjuntos (RN-PT-96)'); return true;
  };

  /* ---------------- Entregables, enlaces de 15 min y acuses ---------------- */
  M.entregablesHtml = function (e) {
    var p = e.doc && e.doc.pub, html = '<div class="sec" id="entregables"><div class="sec-h">' + I('download') + '<h5>Entregables publicados</h5><span class="sp"></span>' + (p ? '<button class="btn btn-sm btn-ghost" data-act="lkWait" id="lk-wait">' + I('clock') + 'Esperar 16 min (simulado)</button>' : '') + '</div>';
    if (!p) { html += '<div class="muted" style="font-size:12.5px">A\u00fan no hay versiones publicadas. Aqu\u00ed aparecen cuando la firma publique.</div>'; }
    else {
      html += '<div class="muted" style="font-size:11.5px;margin-bottom:6px">Versi\u00f3n ' + p.v + ' del ' + M.fd(M.parseIso(p.f)) + '. Cada descarga usa un enlace que vence a los 15 minutos y queda en la bit\u00e1cora (RN-PT-97). Reloj simulado: minuto ' + M.MIN + '.</div>';
      html += p.archivos.map(function (a, i) { var lk = p.links[i], vivo = lk && M.MIN <= lk.exp; return '<div class="obl-row"><span>' + I('file') + ' ' + h(a.n) + ' <span class="src">SHA-256 ' + a.sha.slice(0, 8) + '\u2026</span></span><span class="sp"></span>' + (lk ? '<span class="pill ' + (vivo ? 't-green' : 't-rose') + '">' + (vivo ? 'Enlace vence en ' + (lk.exp - M.MIN) + ' min' : 'Enlace vencido') + '</span>' : '') + '<button class="btn btn-sm" data-act="genLink" data-i="' + i + '" id="gl-' + i + '">Generar enlace</button><button class="btn btn-sm btn-primary" data-act="dlLink" data-i="' + i + '" id="dl-' + i + '"' + (lk ? '' : ' disabled') + '>Descargar</button></div>'; }).join('');
    }
    var aj = p && M.ajusteDe ? M.ajusteDe(e) : null;
    if (aj && aj.conf && aj.conf.monto > 0) {
      var cliV = M.ME.cara === 'cliente', vio = e.ajVisto;
      html += '<div class="note amber" id="ent-aj" style="margin-top:10px">' + I('alert') + '<div><b>Resultado del estudio.</b> El margen de la compa\u00f1\u00eda (' + M.num(aj.ind, 2) + ' %) qued\u00f3 por debajo del rango de mercado (de ' + M.num(aj.r.q1, 2) + ' % a ' + M.num(aj.r.q3, 2) + ' %). El informe concluye un <b>ajuste a la mediana de ' + M.money(aj.conf.monto) + '</b>, que va en la casilla 86 del formato 1125 y se refleja en su declaraci\u00f3n de renta. Rev\u00edselo con la firma antes de presentar. ' +
        (vio ? '<span class="src" id="ent-aj-visto">Visto por ' + h(M.user(vio.por).nombre) + ' el ' + M.fd(M.parseIso(vio.f)) + '</span>' : cliV ? '<button class="btn btn-sm" data-act="entAjOk" id="ent-aj-ok">' + I('check') + 'Enterado</button>' : '<span class="src" id="ent-aj-pend">El cliente a\u00fan no lo ha visto en su portal</span>') + '</div></div>';
    }
    html += '</div>';
    var pb = e.doc && e.doc.pub, puede = M.puedeAcuse();
    html += '<div class="sec" id="acuses" style="margin-top:12px"><div class="sec-h">' + I('check') + '<h5>Estado por obligaci\u00f3n y acuses</h5></div>';
    html += '<div class="muted" style="font-size:11.5px;margin-bottom:6px">Presenta el cliente ante la DIAN con su firma electr\u00f3nica; el sistema no presenta. El acuse se carga con su archivo, n\u00famero y fecha, y queda ligado a la versi\u00f3n publicada.</div>';
    html += ['DI', 'IL', 'IM', 'CBC'].filter(function (k) { return e.alcance[k]; }).map(function (k) {
      var o = e.oblEstado[k], ok = o.estado === 'Presentada' || o.estado === 'Notificada' || o.estado === 'Corregida';
      var estO = M.oblEst(e, k), det = ok ? h(o.acuse) + (o.fPres ? ' <span class="src">presentado el ' + M.fd(M.parseIso(o.fPres)) + (o.version ? ' \u00b7 versi\u00f3n ' + o.version : '') + (o.ri ? ' \u00b7 ' + o.ri : '') + '</span>' : '') : (M.ME.cara === 'cliente' && estO === 'Entregada al cliente' ? 'Entregada: falta que su empresa la presente' : estO);
      var acc = ok ? '<span class="pill ' + (o.tarde ? 't-rose' : 't-green') + '">' + o.estado + (o.tarde ? ' \u00b7 extempor\u00e1nea' : '') + '</span>'
        : k === 'CBC' && M.cbcEnF120(e) ? '<span class="muted" style="font-size:11.5px" id="ac-cbc-f120">Va en las casillas 37 a 44 del Formulario 120: queda notificada con el acuse de la DI, sin acuse aparte</span>'
        : !pb ? '<span class="muted" style="font-size:11.5px">Se carga cuando la firma publique la versi\u00f3n y el cliente la presente</span>'
          : puede ? '<button class="btn btn-sm" data-act="cargarAcuse" data-k="' + k + '" id="ac-' + k + '">' + I('upload') + (M.acuseForm(e, k)[0] === 'CORREO' ? 'Cargar constancia del correo' : 'Cargar acuse') + '</button>'
            : '<span class="muted" style="font-size:11.5px" id="ac-espera-' + k + '">Lo carga el cliente despu\u00e9s de presentar</span>';
      return '<div class="obl-row" id="ac-row-' + k + '"><span class="pill t-violet">' + M.OBL_CORTO[k] + '</span><span>' + det + '</span><span class="sp"></span>' + acc + '</div>';
    }).join('');
    return html + '</div>';
  };
  ACT.lkWait = function () { M.MIN += 16; M.persist(); M.refreshFicha(); M.toast('Pasaron 16 minutos (simulado)'); };
  ACT.genLink = function (el) { var e = F.e, p = e.doc.pub, i = +el.getAttribute('data-i'); p.links[i] = { exp: M.MIN + 15 }; M.log(e, 'Enlace temporal de 15 min generado para ' + p.archivos[i].n + ' por ' + M.ME.nombre); M.refreshFicha(); M.toast('Enlace generado: vence en 15 minutos'); return true; };
  ACT.dlLink = function (el) {
    var e = F.e, p = e.doc.pub, i = +el.getAttribute('data-i'), lk = p.links[i];
    if (!lk) { M.toast('Primero genere el enlace'); return false; }
    if (M.MIN > lk.exp) { M.log(e, 'Intento de descarga con enlace vencido de ' + p.archivos[i].n + ' por ' + M.ME.nombre + ' (RN-PT-97)'); M.refreshFicha(); M.toast('El enlace venci\u00f3 (15 min): genere uno nuevo (RN-PT-97)'); return false; }
    M.log(e, 'Descarga de ' + p.archivos[i].n + ' por ' + M.ME.nombre + ' desde IP ' + IP + ' (simulada), SHA-256 ' + p.archivos[i].sha.slice(0, 8) + '\u2026 (RN-PT-97)'); M.refreshFicha(); M.toast('Descargado (simulado): ' + p.archivos[i].n); return true;
  };
  /* Quien carga un acuse: el cliente (o la propia empresa cuando se gestiona a si misma). La firma no. */
  M.puedeAcuse = function () { return M.ME.cara === 'cliente' || (M.MODO === 'propia' && M.ME.rol === 'T-GER'); };
  M.acuseForm = function (e, k) {
    if (k === 'DI') { return ['120', 'Formulario 120 (declaraci\u00f3n informativa)']; }
    if (k === 'IL') { return ['1729', 'Formato 1729 (informe local)']; }
    if (k === 'IM') { return ['5231', 'Formato 5231 (informe maestro)']; }
    var o = e.suj && e.suj.obligaciones && e.suj.obligaciones.CBC;
    return o && o.modo === 'Presenta' ? ['CBC', 'Informe pa\u00eds por pa\u00eds'] : e.alcance && e.alcance.DI ? ['120', 'Formulario 120, casillas 37 a 44 (notificaci\u00f3n del pa\u00eds por pa\u00eds)'] : ['CORREO', 'Correo de notificaci\u00f3n del pa\u00eds por pa\u00eds (constancia de env\u00edo)'];
  };
  /* Archivos que el cliente tiene en su equipo (simulado): el que corresponde y uno de otra declaracion */
  function acuseArchivos(e, k) {
    var c = M.cliente(e.clienteId), fm = M.acuseForm(e, k)[0];
    return [{ id: 'ok', nombre: (fm === 'CORREO' ? 'constancia-correo-notificacion-' : 'acuse-' + fm + '-') + c.nit + '-AG' + e.ag + '.pdf', form: fm, nit: String(c.nit), ag: e.ag }, { id: 'otro', nombre: 'acuse-110-999000077-AG' + (e.ag - 1) + '.pdf', form: '110', nit: '999000077', ag: e.ag - 1 }];
  }
  M.acuseBloqueo = function (e, k) {
    if (!M.puedeAcuse()) { return 'El acuse lo carga el cliente despu\u00e9s de presentar ante la DIAN; la firma no presenta ni registra acuses'; }
    if (k === 'CBC' && M.cbcEnF120(e)) { return 'La notificaci\u00f3n del pa\u00eds por pa\u00eds va dentro del Formulario 120 (casillas 37 a 44): queda notificada con el acuse de la declaraci\u00f3n informativa, sin acuse aparte'; }
    if (!(e.doc && e.doc.pub)) { return (M.novOrden && M.novOrden(e)) || 'A\u00fan no hay versi\u00f3n publicada: el acuse se carga despu\u00e9s de que la firma publique los entregables y usted los presente'; }
    return '';
  };
  ACT.cargarAcuse = function (el) {
    var e = F.e, k = el.getAttribute('data-k'), blq = M.acuseBloqueo(e, k);
    if (blq) { M.F.nvMsg = blq; M.toast(blq); M.log(e, 'Intento bloqueado de cargar el acuse de ' + M.OBL_CORTO[k] + ' por ' + M.ME.nombre + ': ' + blq); M.persist(); return false; }
    var c = M.cliente(e.clienteId), fm = M.acuseForm(e, k), p = e.doc.pub, fs = acuseArchivos(e, k);
    var body = '<div class="src-box" id="ac-espera">Se espera: <b>' + fm[1] + '</b> de ' + h(c.nombre) + ' (NIT ' + L.nitFmt(c.nit) + '), a\u00f1o gravable ' + e.ag + ', sobre la versi\u00f3n ' + p.v + ' publicada el ' + M.fd(M.parseIso(p.f)) + '.</div>';
    body += '<div class="fx" style="margin-top:10px"><div class="fld w6"><label>Archivo del acuse (PDF) <span class="req">*</span></label><select class="in" id="ac-file"><option value="">Elija el archivo de su equipo (simulado)</option>' + fs.map(function (f) { return '<option value="' + f.id + '">' + h(f.nombre) + '</option>'; }).join('') + '</select><span class="help">El sistema lee del archivo el NIT, el a\u00f1o y el formulario</span></div>';
    body += (fm[0] === 'CORREO' ? '' : '<div class="fld w3"><label>N\u00famero del formulario <span class="req">*</span></label><input class="in" id="ac-num" inputmode="numeric" placeholder="Como aparece en el acuse"></div>') + '<div class="fld w3"><label>' + (fm[0] === 'CORREO' ? 'Fecha de env\u00edo del correo' : 'Fecha de presentaci\u00f3n') + ' <span class="req">*</span></label><input class="in" id="ac-fecha" type="date"></div></div>';
    M.modal('<div class="modal-head"><div><h3>' + (fm[0] === 'CORREO' ? 'Cargar la constancia del correo de notificaci\u00f3n' : 'Cargar el acuse de ' + M.OBL_CORTO[k]) + '</h3><p>' + (fm[0] === 'CORREO' ? 'Usted ya envi\u00f3 el correo a la DIAN; aqu\u00ed queda el soporte.' : 'Usted ya present\u00f3 ante la DIAN; aqu\u00ed queda el soporte.') + '</p></div><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '</div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="acuseOk" data-k="' + k + '" id="ac-ok">' + I('upload') + 'Cargar acuse</button></div>', 'md');
    return true;
  };
  ACT.acuseOk = function (el) {
    var e = F.e, k = el.getAttribute('data-k'), blq = M.acuseBloqueo(e, k);
    if (blq) { M.toast(blq); return false; }
    var esCorreo = M.acuseForm(e, k)[0] === 'CORREO', fid = M.$('#ac-file').value, num = esCorreo ? '' : (M.$('#ac-num').value || '').trim(), fe = M.$('#ac-fecha').value, p = e.doc.pub, c = M.cliente(e.clienteId), fm = M.acuseForm(e, k);
    var f = acuseArchivos(e, k).filter(function (x) { return x.id === fid; })[0];
    if (!f) { M.$('#ac-file').closest('.fld').classList.add('err'); M.toast('Adjunte el archivo del acuse: sin el soporte no se registra la presentaci\u00f3n'); return false; }
    if (!esCorreo && !/^\d+$/.test(num)) { M.$('#ac-num').closest('.fld').classList.add('err'); M.toast('Escriba el n\u00famero del formulario como aparece en el acuse (solo d\u00edgitos)'); return false; }
    if (!fe || M.parseIso(fe) > M.TODAY) { M.$('#ac-fecha').closest('.fld').classList.add('err'); M.toast(fe ? 'La fecha de presentaci\u00f3n no puede ser futura' : 'Escriba la fecha de presentaci\u00f3n que trae el acuse'); return false; }
    var mal = [];
    if (f.nit !== String(c.nit)) { mal.push('NIT ' + f.nit + ' (la obligaci\u00f3n es del ' + c.nit + ')'); }
    if (f.ag !== e.ag) { mal.push('a\u00f1o ' + f.ag + ' (la obligaci\u00f3n es del ' + e.ag + ')'); }
    if (f.form !== fm[0]) { mal.push('formulario ' + f.form + ' (se espera el ' + fm[0] + ')'); }
    if (!mal.length && fe < p.f) { mal.push('fecha de presentaci\u00f3n ' + M.fd(M.parseIso(fe)) + ' anterior a la publicaci\u00f3n de la versi\u00f3n ' + p.v + ' (' + M.fd(M.parseIso(p.f)) + ')'); }
    if (mal.length) {
      e.acusesRech = (e.acusesRech || []).concat([{ f: M.iso(M.TODAY), u: M.ME.id, motivo: mal.join('; ') }]);
      M.log(e, 'Acuse rechazado (cargado por ' + M.ME.nombre + '): no corresponde a la obligaci\u00f3n: ' + mal.join('; ') + '. ' + M.OBL_CORTO[k] + ' no cambia de estado');
      M.F.nvMsg = 'Acuse rechazado: ' + mal.join('; '); M.persist(); M.toast(M.F.nvMsg); return false;
    }
    var x = e.expediente = e.expediente || [], ri = 'RI-' + ('0' + (x.reduce(function (a, r) { return Math.max(a, +r.ri.slice(3)); }, 0) + 1)).slice(-2);
    x.push({ ri: ri, nombre: f.nombre, tam: '0,1 MB', v: 1, por: M.ME.id, f: M.iso(M.TODAY), sha: M.sha(e.id + f.nombre + num), mal: 'OK', alertas: [] });
    var venc = M.venceObl(e, k), tarde = !!venc && M.diffDays(M.parseIso(fe), venc) > 0;
    e.oblEstado[k] = { estado: k === 'CBC' && fm[0] !== 'CBC' ? 'Notificada' : 'Presentada', acuse: esCorreo ? 'Correo de notificaci\u00f3n enviado a la DIAN' : fm[1].split(' (')[0].split(',')[0] + ' n.\u00ba ' + num, num: num, fPres: fe, fecha: fe, archivo: f.nombre, ri: ri, version: p.v, por: M.ME.id, hCarga: M.horaTxt ? M.horaTxt() : '', tarde: tarde };
    M.log(e, 'Acuse de ' + M.OBL_CORTO[k] + ' cargado por ' + M.ME.nombre + ': ' + e.oblEstado[k].acuse + ', presentado el ' + M.fd(M.parseIso(fe)) + (tarde ? ' \u00b7 EXTEMPOR\u00c1NEA (venc\u00eda el ' + M.fd(venc) + ')' : ' en plazo') + ', soporte ' + ri + ', sobre la versi\u00f3n ' + p.v);
    M.TAREAS.forEach(function (t) { if (t.encId === e.id && t.obl === k && !t.cancelada) { t.hecho = true; t.paso = M.FLUJOS[t.flujo].pasos.length - 1; } });
    M.PROGS.forEach(function (pg) { if (pg.encId === e.id && pg.obl === k) { pg.estado = 'Cumplida'; } });
    /* La notificacion del pais por pais viaja dentro del F120: queda notificada con el mismo acuse de la DI */
    if (k === 'DI' && M.cbcEnF120(e) && ['Notificada', 'Presentada'].indexOf((e.oblEstado.CBC || {}).estado) < 0) {
      e.oblEstado.CBC = { estado: 'Notificada', acuse: 'Casillas 37 a 44 del Formulario 120 n.\u00ba ' + num, num: num, fPres: fe, fecha: fe, archivo: f.nombre, ri: ri, version: p.v, por: M.ME.id, tarde: tarde, conDi: true };
      M.TAREAS.forEach(function (t) { if (t.encId === e.id && t.obl === 'CBC' && !t.cancelada) { t.hecho = true; t.paso = M.FLUJOS[t.flujo].pasos.length - 1; } });
      M.PROGS.forEach(function (pg) { if (pg.encId === e.id && pg.obl === 'CBC') { pg.estado = 'Cumplida'; } });
      M.log(e, 'Pa\u00eds por pa\u00eds notificado dentro del Formulario 120 (casillas 37 a 44): queda con el mismo acuse de la DI, sin acuse aparte');
    }
    var todas = ['DI', 'IL', 'IM', 'CBC'].filter(function (y) { return e.alcance[y]; }).every(function (y) { return ['Presentada', 'Notificada', 'Corregida'].indexOf(e.oblEstado[y].estado) >= 0; });
    if (todas) { e.etapa = 'Presentado'; e.presentado = true; e.avance = 100; e.diasRestantes = 0; M.log(e, 'Todas las obligaciones con acuse: el encargo sigue Entregado hasta que la socia lo cierre'); }
    M.closeModal(); M.refreshFicha(); M.toast('Acuse de ' + M.OBL_CORTO[k] + ' cargado' + (todas ? ': todas las obligaciones presentadas; la socia ya puede cerrar el encargo' : '') + (tarde ? '. Presentaci\u00f3n extempor\u00e1nea: la firma ve la exposici\u00f3n en Sanciones' : '')); return true;
  };

  /* ---------------- Formato 1125: totales y ventana del XML (el armado vive en decl.js) ---------------- */
  function tipoN(o) { return +o.tipo; }
  M.totales1125 = function (e) {
    var ops = e.operaciones || [], s = function (f) { return ops.filter(f).reduce(function (a, o) { return a + (o.monto || 0); }, 0); };
    return { 27: ops.length, 28: s(function (o) { return tipoN(o) >= 1 && tipoN(o) <= 29; }), 29: s(function (o) { return tipoN(o) >= 30 && tipoN(o) <= 58; }), 30: s(function (o) { return tipoN(o) >= 59 && tipoN(o) <= 60; }), 31: s(function (o) { return tipoN(o) >= 61 && tipoN(o) <= 63; }),
      32: ops.filter(function (o) { return o.tipo === '42'; }).reduce(function (a, o) { return a + (o.principal || 0); }, 0), 33: ops.filter(function (o) { return o.tipo === '13'; }).reduce(function (a, o) { return a + (o.principal || 0); }, 0) };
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
    var act = encs.filter(function (e) { return e.etapa !== 'Presentado'; }), rojos = act.filter(function (e) { return e.sem.c === 'rojo'; }), amar = act.filter(function (e) { return e.sem.c === 'amarillo'; });
    var fin = M.addDays(M.TODAY, 42), prox = act.filter(function (e) { return e.vence >= M.TODAY && e.vence <= fin; });
    var k = function (l, v, id) { return '<div class="kpi" id="' + id + '"><span class="l">' + l + '</span><span class="v">' + v + '</span></div>'; };
    var html = '<div class="kpis" id="ca-kpis">' + k('Encargos activos', act.length, 'ca-act') + k('En rojo', rojos.length, 'ca-rojo') + k('En amarillo', amar.length, 'ca-amar') + k('Vencen en 6 semanas', prox.length, 'ca-prox') + k('Presentados', encs.length - act.length, 'ca-pres') + '</div>';
    html += '<div class="muted" style="font-size:12px;margin-bottom:10px">Hoy (simulado): ' + M.fd(M.TODAY) + '. Sem\u00e1foro RN-PT-92: rojo con holgura negativa, hallazgo A abierto o un pendiente del cliente con m\u00e1s de ' + M.semUmbral(M.TODAY.getFullYear() - 1).atraso + ' d\u00edas de atraso; amarillo con poca holgura, hallazgo B abierto o alg\u00fan pendiente del cliente vencido.</div>';
    html += '<div style="display:grid;grid-template-columns:1fr 1fr;gap:12px"><div class="sec" id="ca-etapas"><div class="sec-h">' + I('board') + '<h5>Encargos por estado</h5></div>' + M.ESTADOS.concat(M.ESTADOS_LAT).map(function (c) { var n = encs.filter(function (e) { return M.encEstado(e) === c; }).length; if (!n && M.ESTADOS.indexOf(c) < 0) { return ''; } return '<div style="display:flex;gap:8px;align-items:center;margin-bottom:6px"><span style="width:160px;font-size:12px">' + h(c) + '</span><span class="bar"><i style="width:' + (encs.length ? n / encs.length * 100 : 0) + '%;background:var(--ink)"></i></span><span style="width:20px;text-align:right;font-size:12px">' + n + '</span></div>'; }).join('') + '</div>';
    var sem = {}; prox.forEach(function (e) { var w = Math.floor(M.diffDays(e.vence, M.TODAY) / 7); (sem[w] = sem[w] || []).push(e); });
    html += '<div class="sec" id="ca-venc"><div class="sec-h">' + I('calendar') + '<h5>Vencimientos de las pr\u00f3ximas 6 semanas</h5></div>' + (Object.keys(sem).length ? Object.keys(sem).sort(function (a, b) { return a - b; }).map(function (w) { return '<div style="margin-bottom:6px"><div class="muted" style="font-size:11.5px">Semana del ' + M.fd(M.addDays(M.TODAY, w * 7)) + '</div>' + sem[w].map(function (e) { return '<div class="obl-row" style="cursor:pointer" data-act="openEnc" data-id="' + e.id + '">' + L.semHtml(e.sem) + '<span>' + e.codigo + ' \u00b7 ' + h(M.cliente(e.clienteId).nombre) + '</span><span class="sp"></span>' + M.dueHtml(e.vence) + '</div>'; }).join('') + '</div>'; }).join('') : '<div class="muted" style="font-size:12.5px">Nada vence en las pr\u00f3ximas 6 semanas.</div>') + '</div></div>';
    html += '<div class="sec" id="ca-rojos" style="margin-top:12px"><div class="sec-h">' + I('alert') + '<h5>Encargos en rojo</h5></div>' + (rojos.length ? rojos.map(function (e) { return '<div class="obl-row"><span class="pill t-rose">Rojo</span><span>' + e.codigo + ' \u00b7 ' + h(M.cliente(e.clienteId).nombre) + ' <span class="src">' + h(e.sem.txt) + ' \u00b7 ' + h(e.etapa) + '</span></span><span class="sp"></span><button class="btn btn-sm" data-act="openEnc" data-id="' + e.id + '" id="ca-open-' + e.id + '">Abrir</button></div>'; }).join('') : '<div class="muted" style="font-size:12.5px">Ning\u00fan encargo en rojo.</div>') + '</div>';
    html += M.carteraPendHtml ? M.carteraPendHtml(act) : '';
    M.$('#tab-cartera').innerHTML = html;
  };

  /* ---------------- Biblioteca: pantalla, versiones y mejora continua ---------------- */
  var NODO_TIPO = { 'AL-DI': '3.2', RANGO: '3.10', CIFRA: '2.2', RESIDUO: '2.5', FORMATO: 'A', INSUMO: '2.1' };
  var PROT_TIPO = { 'AL-DI': 'Antes de aprobar, cotejar m\u00e9todo e indicador de cada operaci\u00f3n con la matriz de la DI, fila por fila.', RANGO: 'Rotular Q1, mediana y Q3 en la tabla de rango.', CIFRA: 'Toda cifra lleva su fuente RI-nn.', RESIDUO: 'Buscar c\u00f3digos de pregunta y nombres de otros clientes antes de aprobar.', FORMATO: 'Usar un separador de miles uniforme.', INSUMO: 'Verificar que el insumo del cliente est\u00e9 aceptado antes de redactar.' };
  var BSEL = null;
  function mejora() {
    var c = {}; M.ENCARGOS.forEach(function (e) { (e.hallazgos || []).forEach(function (x) { if (x.tipo) { (c[x.tipo] = c[x.tipo] || {})[e.id] = 1; } }); });
    return Object.keys(c).map(function (t) { return { tipo: t, n: Object.keys(c[t]).length, encs: Object.keys(c[t]) }; }).sort(function (a, b) { return b.n - a.n; });
  }
  /* Biblioteca en dos pasos (RF-MET-08): metodologia prepara la version y el socio la aprueba; hasta entonces rige la anterior */
  function pendTxt() { var q = M.BIB.pend; return 'Hay una versi\u00f3n v' + q.v + ' esperando la aprobaci\u00f3n del socio: decida esa antes de preparar otra'; }
  M.renderBib = function () {
    var B = M.BIB, ns = B.nodos.slice().sort(function (a, b) { return ord(a.c) - ord(b.c); }), sel = nodo(BSEL) || ns[0], anc = {}, pq = B.pend;
    M.ENCARGOS.forEach(function (e) { var v = e.borrador ? 'borrador' : 'v' + (e.bibVer || B.version); anc[v] = (anc[v] || 0) + 1; });
    var html = '<div class="form-head" id="bib-head"><h5 style="margin:0;font-size:15px">Biblioteca metodol\u00f3gica \u00b7 versi\u00f3n vigente v' + B.version + '</h5><span class="sp"></span><button class="btn btn-sm btn-primary" data-act="bibNew" id="bib-new">' + I('plus') + 'Nuevo subt\u00edtulo</button></div>';
    if (pq) {
      html += '<div class="note amber" id="bib-pend" style="margin-bottom:10px">' + I('alert') + '<div style="flex:1"><b>Versi\u00f3n v' + pq.v + ' en aprobaci\u00f3n.</b> ' + h(pq.txt) + '. La prepar\u00f3 ' + h(M.user(pq.por).nombre) + ' el ' + M.fd(M.parseIso(pq.f)) + '. Hasta que el socio la apruebe sigue rigiendo la v' + B.version + '.' +
        '<div style="display:flex;gap:8px;margin-top:6px;align-items:center"><input class="in" id="bib-nota" placeholder="Motivo, si la devuelve" style="flex:1;max-width:420px"><button class="btn btn-sm btn-primary" data-act="bibApr" id="bib-apr">' + I('check') + 'Aprobar y publicar v' + pq.v + '</button><button class="btn btn-sm" data-act="bibRech" id="bib-rech">' + I('x') + 'Devolver</button></div></div></div>';
    }
    html += '<div class="kpis"><div class="kpi"><span class="l">Secciones</span><span class="v">' + ns.filter(function (n) { return n.desde <= B.version; }).length + '</span></div>' + Object.keys(anc).sort().map(function (v) { return '<div class="kpi" id="bib-anc-' + v + '"><span class="l">Encargos ' + (v === 'borrador' ? 'en borrador (usan la vigente)' : 'anclados a ' + v) + '</span><span class="v">' + anc[v] + '</span></div>'; }).join('') + '</div>';
    html += '<div style="display:grid;grid-template-columns:280px 1fr;gap:12px"><div class="sec" id="bib-tree" style="padding:8px">' + ns.map(function (n) { return '<div class="fitem" data-act="bibSel" data-node="' + n.c + '" style="padding:6px 8px;' + (n === sel ? 'border-color:var(--ink);' : '') + '"><span style="font-size:12px;flex:1">' + h(n.t) + '</span><span class="pill ' + (n.desde > B.version ? 't-amber' : 't-slate') + '" style="font-size:10.5px">v' + n.desde + (n.desde > B.version ? ' en aprobaci\u00f3n' : n.cambios.length ? '+' : '') + '</span></div>'; }).join('') + '</div>';
    html += '<div class="sec" id="bib-det"><div class="sec-h">' + I('layers') + '<h5>' + h(sel.t) + '</h5><span class="sp"></span><span class="pill t-slate">Peso ' + sel.peso + '</span><span class="pill ' + (sel.desde > B.version ? 't-amber' : 't-violet') + '">' + (sel.desde > B.version ? 'En aprobaci\u00f3n (v' + sel.desde + ')' : 'Desde v' + sel.desde) + '</span></div><div class="kv"><div><div class="k">Protocolo vigente</div><div class="v" style="font-weight:400;font-size:12.5px">' + h(protOf(sel, B.version)) + '</div></div><div><div class="k">Normas</div><div class="v" style="font-weight:400;font-size:12.5px">' + h(sel.norma) + '</div></div><div><div class="k">Insumos</div><div class="v" style="font-weight:400;font-size:12.5px">' + sel.ins.join(', ') + '</div></div><div><div class="k">Plantilla</div><div class="v" style="font-weight:400;font-size:12px"><code style="white-space:normal">' + h(sel.plant) + '</code></div></div></div>' + (sel.cambios.length ? '<div class="muted" style="font-size:11.5px;margin-top:8px">Cambios: ' + sel.cambios.map(function (x) { return 'v' + x.v + ': ' + h(x.prot); }).join(' \u00b7 ') + '</div>' : '') + '</div></div>';
    html += '<div style="display:grid;grid-template-columns:1fr 1fr;gap:12px;margin-top:12px"><div class="sec" id="bib-hist"><div class="sec-h">' + I('history') + '<h5>Historial de versiones</h5></div>' + B.versiones.slice().reverse().map(function (x) { return '<div class="obl-row"><span class="pill t-violet">v' + x.v + '</span><span>' + h(x.txt) + ' <span class="src">' + h(M.user(x.por).nombre) + (x.apr ? ', aprobada por ' + h(M.user(x.apr).nombre) : '') + ' \u00b7 ' + M.fd(M.parseIso(x.f)) + '</span></span></div>'; }).join('') +
      (B.devueltas || []).slice().reverse().map(function (x) { return '<div class="obl-row" data-dev="' + x.v + '"><span class="pill t-rose">v' + x.v + ' devuelta</span><span>' + h(x.txt) + ' <span class="src">' + h(M.user(x.dev).nombre) + ' \u00b7 ' + M.fd(M.parseIso(x.f)) + ' \u00b7 ' + h(x.nota) + '</span></span></div>'; }).join('') + '</div>';
    var mj = mejora();
    html += '<div class="sec" id="mejora"><div class="sec-h">' + I('activity') + '<h5>Mejora continua: hallazgos que se repiten</h5></div>' + mj.map(function (x) { var p = B.propuestas.filter(function (q) { return q.tipo === x.tipo; }).slice(-1)[0]; return '<div class="obl-row"><span class="pill ' + (x.n >= 3 ? 't-rose' : 't-slate') + '">' + x.n + ' encargo(s)</span><span>' + h(M.HZ_TIPOS[x.tipo] || x.tipo) + (x.n >= 3 ? '<br><span style="color:var(--t-rose);font-size:11.5px">Alerta: el mismo hallazgo en ' + x.n + ' encargos (' + x.encs.map(function (id) { return M.enc(id).codigo; }).join(', ') + ')</span>' : '') + '</span><span class="sp"></span>' + (p ? '<span class="pill ' + (p.estado === 'Aceptada' ? 't-green' : p.estado === 'Devuelta' ? 't-rose' : 't-amber') + '" id="prop-est-' + x.tipo + '">Propuesta ' + p.estado.toLowerCase() + '</span>' + (p.estado === 'Propuesta' ? '<button class="btn btn-sm" data-act="aceptarProp" data-id="' + p.id + '" id="prop-ok-' + x.tipo + '">Aceptar</button>' : '') : x.n >= 3 ? '<button class="btn btn-sm" data-act="propCambio" data-t="' + x.tipo + '" id="prop-' + x.tipo + '">Proponer cambio en ' + NODO_TIPO[x.tipo] + '</button>' : '') + '</div>'; }).join('') + '</div></div>';
    M.$('#tab-bib').innerHTML = html;
  };
  ACT.bibSel = function (el) { BSEL = el.getAttribute('data-node'); M.renderBib(); };
  ACT.bibNew = function () {
    if (M.ME.rol !== 'T-MET') { M.toast('Solo metodolog\u00eda (T-MET) cambia la biblioteca. Usuario actual: ' + M.ME.rolTxt); return false; }
    if (M.BIB.pend) { M.toast(pendTxt()); return false; }
    var body = '<div class="fx"><div class="fld"><label>C\u00f3digo <span class="req">*</span></label><input class="in" id="bib-c" value="2.9"></div><div class="fld w3"><label>T\u00edtulo <span class="req">*</span></label><input class="in" id="bib-t" value="Cap. 2.9 \u00b7 Reestructuraciones empresariales del a\u00f1o"></div><div class="fld"><label>Peso</label><input class="in" id="bib-peso" type="number" value="4"></div>';
    body += '<div class="fld"><label>Insumo</label><select class="in" id="bib-ins"><option>F1</option><option>F2</option><option>F3</option><option>F4</option><option>F5</option><option>F6</option><option>MAT</option></select></div><div class="fld w3"><label>Normas</label><input class="in" id="bib-norma" value="Contenido del informe local: actividad (IL-1.2)"></div>';
    body += '<div class="fld w6"><label>Protocolo <span class="req">*</span></label><input class="in" id="bib-prot" value="Preguntar en el F1 (2.10) si hubo fusiones, escisiones o traslado de funciones con vinculados."></div><div class="fld w6"><label>Plantilla</label><input class="in" id="bib-plant" value="En {ag}, {cliente} {reestr}."></div></div>';
    M.modal('<div class="modal-head"><h3>Nuevo subt\u00edtulo de la biblioteca</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' + body + '<div class="muted" style="font-size:11.5px;margin-top:8px">Queda como v' + (M.BIB.version + 1) + ' en aprobaci\u00f3n: rige cuando el socio la apruebe. Los encargos activos siguen con su versi\u00f3n anclada (RN-PT-04).</div></div><div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="bibSave" id="bib-save">Enviar v' + (M.BIB.version + 1) + ' a aprobaci\u00f3n</button></div>', 'md');
    return true;
  };
  ACT.bibSave = function (el) {
    var B = M.BIB, c = M.$('#bib-c').value.trim(), t = M.$('#bib-t').value.trim(), prot = M.$('#bib-prot').value.trim();
    if (!c || !t || !prot) { M.toast('C\u00f3digo, t\u00edtulo y protocolo son obligatorios'); return false; }
    if (nodo(c)) { M.toast('Ya existe la secci\u00f3n ' + c); return false; }
    if (B.pend) { M.toast(pendTxt()); return false; }
    var nv = B.version + 1;
    B.nodos.push(N(c, t, +M.$('#bib-peso').value || 4, [M.$('#bib-ins').value], [], M.$('#bib-norma').value.trim(), prot, M.$('#bib-plant').value.trim() || t, nv));
    B.pend = { v: nv, tipo: 'nodo', c: c, txt: 'Nuevo subt\u00edtulo ' + c + ': ' + t, por: M.ME.id, f: M.iso(M.TODAY) };
    BSEL = c; M.closeModal(el.closest('.modal-bg')); M.persist(); M.renderBib();
    M.toast('Versi\u00f3n v' + nv + ' preparada: falta la aprobaci\u00f3n del socio. Mientras tanto rige la v' + B.version); return true;
  };
  ACT.bibApr = function () {
    var B = M.BIB, q = B.pend;
    if (!q) { return false; }
    if (M.ME.rol !== 'T-SOC') { M.toast('Solo el socio (T-SOC) aprueba una versi\u00f3n de la biblioteca. Usuario actual: ' + M.ME.rolTxt); return false; }
    B.version = q.v; B.versiones.push({ v: q.v, f: M.iso(M.TODAY), por: q.por, apr: M.ME.id, txt: q.txt });
    if (q.tipo === 'prop') { B.propuestas.filter(function (x) { return x.id === q.id; }).forEach(function (x) { x.estado = 'Aceptada'; }); }
    B.pend = null; M.persist(); M.renderBib();
    M.toast('Biblioteca v' + B.version + ' publicada con la aprobaci\u00f3n de ' + M.ME.nombre + ': ' + (q.tipo === 'nodo' ? 'el ' + q.c + ' aparece en los encargos nuevos' : 'el ' + q.nodo + ' trae el control nuevo') + '; los activos siguen anclados (RN-PT-04)'); return true;
  };
  ACT.bibRech = function () {
    var B = M.BIB, q = B.pend, nota = (M.$('#bib-nota') ? M.$('#bib-nota').value : '').trim();
    if (!q) { return false; }
    if (M.ME.rol !== 'T-SOC') { M.toast('Solo el socio (T-SOC) decide una versi\u00f3n de la biblioteca. Usuario actual: ' + M.ME.rolTxt); return false; }
    if (!nota) { M.toast('Para devolver la versi\u00f3n escriba el motivo'); return false; }
    if (q.tipo === 'nodo') { B.nodos = B.nodos.filter(function (n) { return n.c !== q.c; }); if (BSEL === q.c) { BSEL = null; } }
    else { var n = nodo(q.nodo); n.cambios = n.cambios.filter(function (x) { return x.v !== q.v; }); B.propuestas.filter(function (x) { return x.id === q.id; }).forEach(function (x) { x.estado = 'Devuelta'; }); }
    (B.devueltas = B.devueltas || []).push({ v: q.v, txt: q.txt, por: q.por, dev: M.ME.id, f: M.iso(M.TODAY), nota: nota });
    B.pend = null; M.persist(); M.renderBib();
    M.toast('Versi\u00f3n v' + q.v + ' devuelta a metodolog\u00eda: sigue rigiendo la v' + B.version); return true;
  };
  ACT.propCambio = function (el) {
    var t = el.getAttribute('data-t'), x = mejora().filter(function (y) { return y.tipo === t; })[0];
    M.BIB.propuestas.push({ id: M.uid('pr'), tipo: t, nodo: NODO_TIPO[t], txt: PROT_TIPO[t], estado: 'Propuesta', por: M.ME.id, n: x.n });
    M.persist(); M.renderBib(); M.toast('Propuesta enviada a metodolog\u00eda: cambiar el protocolo del ' + NODO_TIPO[t]); return true;
  };
  ACT.aceptarProp = function (el) {
    if (M.ME.rol !== 'T-MET') { M.toast('Solo metodolog\u00eda (T-MET) acepta la propuesta. Usuario actual: ' + M.ME.rolTxt); return false; }
    var B = M.BIB, p = B.propuestas.filter(function (q) { return q.id === el.getAttribute('data-id'); })[0], n = nodo(p.nodo);
    if (B.pend) { M.toast(pendTxt()); return false; }
    var nv = B.version + 1;
    n.cambios.push({ v: nv, prot: p.txt }); p.estado = 'En aprobaci\u00f3n';
    B.pend = { v: nv, tipo: 'prop', id: p.id, nodo: p.nodo, txt: 'Protocolo del ' + p.nodo + ' ajustado por hallazgos ' + p.tipo + ' repetidos en ' + p.n + ' encargos', por: M.ME.id, f: M.iso(M.TODAY) };
    BSEL = p.nodo; M.persist(); M.renderBib(); M.toast('Versi\u00f3n v' + nv + ' preparada con el cambio del ' + p.nodo + ': falta la aprobaci\u00f3n del socio'); return true;
  };

  /* ---------------- Persistencia ---------------- */
  var p0 = M.persist; M.persist = function () { p0(); M.save('bib', M.BIB); M.save('acc', M.ACC); M.save('invit', M.INVIT); M.save('min', M.MIN); M.save('usrx', M.USERS.filter(function (u) { return u.extra; })); };
  var r0 = M.resetMem; M.resetMem = function () { r0(); M.BIB = bibDef(); M.ACC = accDef(); M.INVIT = []; M.MIN = 0; M.USERS = M.USERS.filter(function (u) { return !u.extra; }); BSEL = null; M.ENCARGOS.forEach(M.docInit); };
  M.ENCARGOS.forEach(function (e) { if (e.alcance) { M.docInit(e); } });
})();
