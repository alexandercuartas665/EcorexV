/* =====================================================================
   MAQUETA Precios de Transferencia - INFORME MAESTRO Y PAIS POR PAIS (ola C).
   Pestana "Maestro y CbC" de la ficha (firma):
   - Informe maestro IM-1 a IM-5 (DUR 1.2.2.2.2.1 a 1.2.2.2.2.6): insumos por
     bloque, redaccion y aprobacion, idioma (ingles con traduccion oficial en
     20 dias habiles) y "un solo informe del grupo".
   - Pais por pais (260-5 num. 2, DUR 1.2.2.2.3.x): rol de la entidad
     (matriz, sustituta, falla sistemica o solo notifica), tabla por
     jurisdiccion con validaciones, XML ilustrativo, vencimiento y sancion
     del art. 651 ET; notificacion en las casillas 37 a 44 del F120 o por
     correo cuando no hay DI. Ver docs/precios-transferencias/MAESTRO-CBC.md.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT, ON = M.ON, F = M.F, MM = 1000000;
  function esc(s) { return h(String(s == null ? '' : s)); }
  function pill(cls, t, id) { return '<span class="pill ' + cls + '"' + (id ? ' id="' + id + '"' : '') + '>' + t + '</span>'; }
  function hoy() { return M.iso(M.TODAY); }
  function fdIso(s) { return s ? M.fd(M.parseIso(s)) : ''; }
  function rolOk(roles, msg) { if (roles.indexOf(M.ME.rol) < 0) { M.toast(msg || ('Esta acci\u00f3n es de ' + roles.join(' / ') + '. Usuario actual: ' + M.ME.rolTxt)); return false; } return true; }
  function pn(v) { var s = String(v == null ? '' : v).replace(/\$/g, '').replace(/\s/g, '').replace(/\./g, '').replace(',', '.'); var n = parseFloat(s); return isNaN(n) ? 0 : n; }
  function secHtml(id, icon, titulo, inner, right) { return '<div class="sec full" id="' + id + '" style="margin-top:12px"><div class="sec-h">' + I(icon) + '<h5>' + titulo + '</h5><span class="sp"></span>' + (right || '') + '</div>' + inner + '</div>'; }
  function expAdd(e, nombre, tam) {
    if (e.congelado) { M.toast('Expediente congelado por el requerimiento de la DIAN'); return null; }
    var x = e.expediente = e.expediente || [], prev = x.filter(function (r) { return r.nombre === nombre; });
    var ri = prev.length ? prev[0].ri : 'RI-' + ('0' + (x.reduce(function (a, r) { return Math.max(a, +r.ri.slice(3)); }, 0) + 1)).slice(-2);
    var r = { ri: ri, nombre: nombre, tam: tam, v: prev.length + 1, por: M.ME.id, f: hoy(), sha: M.sha(e.id + nombre + (prev.length + 1) + hoy()), mal: 'OK', alertas: [] };
    x.push(r); return r;
  }
  var R_DOC = ['T-DOC', 'T-GER'], R_GES = ['T-GER', 'T-SOC'];

  /* =================== Informe maestro =================== */
  var BLOQ = [
    ['IM-1', 'Estructura organizativa', 'DUR 1.2.2.2.2.2', 'Organigrama legal y de propiedad del grupo con la ubicaci\u00f3n geogr\u00e1fica de cada entidad.'],
    ['IM-2', 'Descripci\u00f3n del negocio', 'DUR 1.2.2.2.2.3', 'Factores clave de beneficio; cadena de suministro de los 5 principales productos o servicios y de los que superen el 5 % de la facturaci\u00f3n del grupo; mercados; contribuciones a la creaci\u00f3n de valor; reestructuraciones del a\u00f1o.'],
    ['IM-3', 'Intangibles', 'DUR 1.2.2.2.2.4', 'Estrategia y centros de I+D; lista de intangibles importantes con su entidad propietaria; acuerdos; pol\u00edticas de PT; transferencias del a\u00f1o.'],
    ['IM-4', 'Actividades financieras intercompa\u00f1\u00eda', 'DUR 1.2.2.2.2.5', 'Forma de financiaci\u00f3n del grupo; entidad con la funci\u00f3n central de financiaci\u00f3n y su pa\u00eds; pol\u00edtica de PT en financiamiento.'],
    ['IM-5', 'Posici\u00f3n financiera y fiscal', 'DUR 1.2.2.2.2.6', 'Estados financieros consolidados anuales; lista de APA unilaterales y otras resoluciones fiscales sobre asignaci\u00f3n de ingresos entre pa\u00edses.']
  ];
  M.IM_BLOQ = BLOQ;
  function imDe(e) {
    var x = e.im = e.im || {};
    x.idioma = x.idioma || 'es'; x.nodos = x.nodos || {}; x.prod = x.prod || []; x.intang = x.intang || [];
    BLOQ.forEach(function (b) { if (!x.nodos[b[0]]) { x.nodos[b[0]] = { estado: 'Pendiente', texto: '' }; } });
    return x;
  }
  function sumPct(p) { return p.reduce(function (a, r) { return a + (+r.pct || 0); }, 0); }
  function insumo(e, c) {
    var im = imDe(e), g = e.grupoDoc || {};
    if (c === 'IM-1') {
      var f6 = e.forms && e.forms.F6, deF6 = /\(F6\)/.test(g.soporte || ''), f6ok = !deF6 || (!!f6 && f6.estado === 'Aceptado'), hay = !!(g.ultima && g.soporte);
      return { ok: hay && f6ok, txt: hay && !f6ok ? 'El organigrama sale del F6 y el F6 est\u00e1 ' + (f6 ? f6.estado.toLowerCase() : 'sin enviar') : 'Matriz \u00faltima y organigrama del grupo (Vinculados, RN-PT-33)', falta: hay ? 'aceptar el F6, de donde sale el organigrama del grupo' : 'la matriz \u00faltima y el organigrama del grupo (pesta\u00f1a Vinculados)' };
    }
    if (c === 'IM-2') { var s = sumPct(im.prod), ok2 = im.prod.length >= 5 || (im.prod.length > 0 && s >= 99.5); return { ok: ok2, txt: im.prod.length + ' productos que suman ' + M.num(s) + ' % de la facturaci\u00f3n', falta: 'la lista de los 5 principales productos y de los que superen el 5 % de la facturaci\u00f3n' }; }
    if (c === 'IM-3') { return { ok: im.sinIntang ? !!(im.sinIntangMotivo || '').trim() : im.intang.length > 0, txt: im.sinIntang ? 'Sin intangibles importantes: ' + (im.sinIntangMotivo || 'falta el motivo') : im.intang.length + ' intangibles con su propietario', falta: 'la lista de intangibles con su propietario, o marcar que no hay y por qu\u00e9' }; }
    if (c === 'IM-4') { var f4 = e.forms && e.forms.F4, okF = !!f4 && (f4.estado === 'Aceptado' || f4.estado === 'No aplica'); return { ok: okF && !!(im.finEnt || '').trim(), txt: 'F4 ' + (f4 ? f4.estado : '-') + ' \u00b7 funci\u00f3n central de financiaci\u00f3n: ' + (im.finEnt || 'sin registrar'), falta: (okF ? '' : 'el F4 aceptado y ') + 'la entidad con la funci\u00f3n central de financiaci\u00f3n' }; }
    return { ok: !!im.eeff && !!(im.apa || '').trim(), txt: 'EEFF consolidados: ' + (im.eeff ? 'adjuntos' : 'faltan') + ' \u00b7 APA: ' + (im.apa || 'sin registrar'), falta: 'los EEFF consolidados del grupo y la lista de APA (o "No hay")' };
  }
  function imEstado(e) {
    var im = imDe(e);
    if (im.delGrupo) { return im.delGrupoDoc ? 'Cubierto por el informe del grupo' : 'Falta el informe del grupo'; }
    var ap = BLOQ.filter(function (b) { return im.nodos[b[0]].estado === 'Aprobado'; }).length;
    return ap === BLOQ.length ? 'Aprobado' : ap + ' de ' + BLOQ.length + ' aprobados';
  }
  M.imEstado = imEstado;
  function marcasIm(t) { return (t || '').match(/\[\[validacion: [^\]]+\]\]/g) || []; }
  /* Insumos del grupo que mira el socio en C-AM, y lo que le falta al maestro para emitir */
  M.imInsumos = function (e) {
    var im = imDe(e);
    if (im.delGrupo) { return [{ c: 'IM', txt: 'Informe maestro del grupo adjunto (lo prepara la matriz)', ok: !!im.delGrupoDoc, det: im.delGrupoDoc || 'falta adjuntarlo', falta: 'el informe maestro del grupo' }]; }
    return BLOQ.map(function (b) { var i = insumo(e, b[0]); return { c: b[0], txt: b[1], ok: i.ok, det: i.txt, falta: i.falta }; });
  };
  M.imPendiente = function (e) {
    var im = imDe(e), est = imEstado(e);
    if (im.delGrupo) { return im.delGrupoDoc ? '' : 'falta adjuntar el informe del grupo'; }
    var mk = BLOQ.reduce(function (a, b) { return a + marcasIm(im.nodos[b[0]].texto).length; }, 0);
    return est === 'Aprobado' && !mk ? '' : est + (mk ? ', ' + mk + ' marca(s) [[validaci\u00f3n]] abiertas' : '');
  };
  M.imHuella = function (e) { var im = e.im || {}, n = im.nodos || {}; return [im.idioma || 'es', im.delGrupo ? im.delGrupoDoc || 'grupo' : ''].concat(BLOQ.map(function (b) { var x = n[b[0]] || {}; return (x.estado || 'Pendiente') + ':' + (x.texto || ''); })).join('|'); };
  function textoBloque(e, c) {
    var im = imDe(e), g = e.grupoDoc || {}, cl = M.cliente(e.clienteId);
    if (c === 'IM-1') { return 'La entidad ' + cl.nombre + ' pertenece al grupo cuya matriz \u00faltima es ' + g.ultima + ' y su matriz directa ' + (g.directa || g.ultima) + '. El organigrama legal y de propiedad (' + g.soporte + ') ubica cada entidad por pa\u00eds.'; }
    if (c === 'IM-2') { return 'Principales productos del grupo: ' + im.prod.map(function (p) { return p.nombre + ' (' + M.num(+p.pct) + ' %)'; }).join(', ') + '. [[validacion: factores clave de beneficio seg\u00fan el F1 y el F6]]'; }
    if (c === 'IM-3') { return im.sinIntang ? 'El grupo no tiene intangibles importantes: ' + im.sinIntangMotivo + '.' : 'Intangibles importantes y entidad propietaria: ' + im.intang.map(function (x) { return x.nombre + ' (' + x.prop + ')'; }).join('; ') + '.'; }
    if (c === 'IM-4') { return 'La funci\u00f3n central de financiaci\u00f3n la ejerce ' + im.finEnt + (im.finPais ? ' (' + im.finPais + ')' : '') + '. La pol\u00edtica de precios de los pr\u00e9stamos intragrupo sigue el F4 aceptado.'; }
    return 'Estados financieros consolidados del grupo en el expediente. APA y resoluciones fiscales: ' + im.apa + '.';
  }
  ACT.imGen = function (el) {
    var e = F.e, c = el.getAttribute('data-c'), im = imDe(e), n = im.nodos[c];
    if (!rolOk(R_DOC, 'Redacta el documentador o el gerente. Usuario actual: ' + M.ME.rolTxt)) { return false; }
    if (im.delGrupo) { M.toast('El informe maestro lo presenta el grupo: no se redacta aqu\u00ed'); return false; }
    var arr = M.gate(e, 'C-ARR');
    if (!arr.ok) { M.log(e, 'Informe maestro: no se redacta el ' + c + ', compuerta C-ARR pendiente (RN-PT-85)'); M.toast('No se redacta el ' + c + ': compuerta C-ARR pendiente. ' + arr.motivo + ' (RN-PT-85)'); M.refreshFicha(); return false; }
    var am = M.gateAm(e);
    if (!am.ok) { M.log(e, 'Informe maestro: no se redacta el ' + c + ', compuerta C-AM ' + am.estado.toLowerCase()); M.toast('No se redacta el ' + c + ': compuerta C-AM ' + am.estado.toLowerCase() + '. ' + am.motivo); M.refreshFicha(); return false; }
    var ins = insumo(e, c);
    if (!ins.ok) { M.log(e, 'Informe maestro: no se redacta el ' + c + ', falta ' + ins.falta); M.toast('No se redacta el ' + c + ': falta ' + ins.falta); M.refreshFicha(); return false; }
    n.estado = 'Borrador IA'; n.texto = textoBloque(e, c); n.por = M.ME.id; n.f = hoy();
    M.log(e, 'Informe maestro: ' + c + ' redactado con IA (borrador) por ' + M.ME.nombre);
    M.refreshFicha(); M.toast(c + ' en Borrador IA: rev\u00edselo y apru\u00e9belo'); return true;
  };
  ACT.imApr = function (el) {
    var e = F.e, c = el.getAttribute('data-c'), n = imDe(e).nodos[c];
    if (!rolOk(R_DOC)) { return false; }
    if (n.estado !== 'Borrador IA') { M.toast('Primero redacte el ' + c); return false; }
    var mk = marcasIm(n.texto).length;
    if (mk) { M.toast('RN-PT-82: el ' + c + ' tiene ' + mk + ' marca(s) [[validaci\u00f3n]] sin resolver; no se aprueba'); return false; }
    n.estado = 'Aprobado'; n.aprPor = M.ME.id; n.aprF = hoy();
    M.log(e, 'Informe maestro: ' + c + ' aprobado por ' + M.ME.nombre + ' (' + imEstado(e) + ')');
    M.refreshFicha(); M.toast(c + ' aprobado \u00b7 ' + imEstado(e)); return true;
  };
  ACT.imFuente = function (el) {
    var e = F.e, c = el.getAttribute('data-c'), n = imDe(e).nodos[c], mk = marcasIm(n.texto)[0];
    if (!rolOk(R_DOC)) { return false; }
    if (!mk) { return false; }
    M.fuenteModal(e, mk.slice(14, -2), function (v) {
      var k = 0; n.texto = n.texto.replace(/\[\[validacion: [^\]]+\]\]/g, function (all) { return k++ === 0 ? v : all; });
      M.log(e, 'Informe maestro: marca de validaci\u00f3n del ' + c + ' resuelta por ' + M.ME.nombre + ': ' + v); M.refreshFicha(); M.toast('Marca resuelta con su fuente');
    });
    return true;
  };
  ON.imIdioma = function (el) {
    var e = F.e, im = imDe(e);
    if (!rolOk(R_GES, 'El idioma del informe lo decide el gerente o la socia. Usuario actual: ' + M.ME.rolTxt)) { M.refreshFicha(); return false; }
    im.idioma = el.value; M.log(e, 'Informe maestro en ' + (el.value === 'en' ? 'ingl\u00e9s: la DIAN puede pedir la traducci\u00f3n oficial (20 d\u00edas h\u00e1biles)' : 'espa\u00f1ol'));
    M.refreshFicha(); return true;
  };
  ACT.imTrad = function () {
    var e = F.e;
    if (!rolOk(R_GES)) { return false; }
    M.promptModal('Requerimiento de traducci\u00f3n oficial', 'Fecha en que la DIAN pidi\u00f3 la traducci\u00f3n (AAAA-MM-DD)', hoy(), function (v) {
      var d = M.parseIso(String(v).trim()); if (!d || isNaN(d.getTime())) { M.toast('Escriba la fecha como AAAA-MM-DD'); return; }
      if (+d > +M.TODAY) { M.log(e, 'Intento bloqueado: requerimiento de traducci\u00f3n con fecha futura (' + M.fd(d) + ')'); M.persist(); M.toast('La fecha del requerimiento no puede ser posterior a hoy (' + M.fd(M.TODAY) + '): se registra cuando la DIAN ya lo pidi\u00f3'); return; }
      var im = imDe(e); im.trad = { req: M.iso(d), vence: M.iso(L.sumarHabiles(d, 20)) };
      M.log(e, 'DIAN pidi\u00f3 la traducci\u00f3n oficial del informe maestro el ' + fdIso(im.trad.req) + ': vence el ' + fdIso(im.trad.vence) + ' (20 d\u00edas h\u00e1biles, DUR 1.2.2.2.2.1, par\u00e1grafo)');
      M.refreshFicha(); M.toast('Traducci\u00f3n oficial: vence el ' + fdIso(im.trad.vence));
    });
    return true;
  };
  ON.imGrupo = function (el) {
    var e = F.e, im = imDe(e);
    if (!rolOk(R_GES, 'Lo decide el gerente o la socia. Usuario actual: ' + M.ME.rolTxt)) { M.refreshFicha(); return false; }
    im.delGrupo = !!el.checked; if (!im.delGrupo) { im.delGrupoDoc = null; }
    M.log(e, im.delGrupo ? 'Informe maestro: lo presenta el grupo (un solo informe); falta adjuntarlo' : 'Informe maestro: se prepara para la entidad');
    M.refreshFicha(); return true;
  };
  ACT.imGrupoDoc = function () {
    var e = F.e, im = imDe(e);
    if (!rolOk(R_DOC)) { return false; }
    var r = expAdd(e, 'informe-maestro-grupo-' + e.ag + '.pdf', '3,8 MB'); if (!r) { return false; }
    im.delGrupoDoc = r.ri; M.log(e, 'Informe maestro del grupo adjunto (' + r.ri + '): cubre IM-1 a IM-5');
    M.refreshFicha(); M.toast('Informe del grupo en el expediente (' + r.ri + ')'); return true;
  };
  ACT.imProdMat = function () {
    var e = F.e, im = imDe(e);
    if (!rolOk(R_DOC)) { return false; }
    im.prod = [{ nombre: 'Insumos industriales', pct: 34 }, { nombre: 'Empaques flexibles', pct: 22 }, { nombre: 'Resinas', pct: 17 }, { nombre: 'Aditivos', pct: 11 }, { nombre: 'Servicios t\u00e9cnicos', pct: 9 }, { nombre: 'Otros productos', pct: 7 }];
    M.log(e, 'Informe maestro: 6 productos tra\u00eddos de la MAT (ventas por producto, simulado)');
    M.refreshFicha(); M.toast('6 productos tra\u00eddos de la MAT'); return true;
  };
  ON.imProd = function (el) {
    var e = F.e, im = imDe(e), i = +el.getAttribute('data-i'), f = el.getAttribute('data-f');
    if (!rolOk(R_DOC)) { M.refreshFicha(); return false; }
    if (!im.prod[i]) { return false; }
    im.prod[i][f] = f === 'pct' ? pn(el.value) : el.value; M.refreshFicha(); return true;
  };
  ON.imSinInt = function (el) { var e = F.e, im = imDe(e); if (!rolOk(R_DOC)) { M.refreshFicha(); return false; } im.sinIntang = !!el.checked; M.refreshFicha(); return true; };
  ON.imSinIntMot = function (el) { var e = F.e, im = imDe(e); if (!rolOk(R_DOC)) { M.refreshFicha(); return false; } im.sinIntangMotivo = el.value; M.refreshFicha(); return true; };
  ACT.imIntAdd = function () {
    var e = F.e;
    if (!rolOk(R_DOC)) { return false; }
    M.promptModal('Intangible importante', 'Nombre del intangible y entidad propietaria (separe con " - ")', '', function (v) {
      var p = String(v).split(' - '); if (p.length < 2 || !p[0].trim() || !p[1].trim()) { M.toast('Escriba el intangible y su propietario separados por " - "'); return; }
      imDe(e).intang.push({ nombre: p[0].trim(), prop: p.slice(1).join(' - ').trim() }); M.refreshFicha();
    });
    return true;
  };
  ON.imFin = function (el) { var e = F.e, im = imDe(e); if (!rolOk(R_DOC)) { M.refreshFicha(); return false; } im[el.getAttribute('data-f')] = el.value; M.refreshFicha(); return true; };
  ACT.imEeff = function () {
    var e = F.e, im = imDe(e);
    if (!rolOk(R_DOC)) { return false; }
    var r = expAdd(e, 'eeff-consolidados-grupo-' + e.ag + '.pdf', '2,1 MB'); if (!r) { return false; }
    im.eeff = r.ri; M.log(e, 'EEFF consolidados del grupo adjuntos (' + r.ri + ') para el IM-5'); M.refreshFicha(); return true;
  };
  ON.imApa = function (el) { var e = F.e, im = imDe(e); if (!rolOk(R_DOC)) { M.refreshFicha(); return false; } im.apa = el.value; M.refreshFicha(); return true; };

  function imHtml(e) {
    var im = imDe(e), est = imEstado(e), okAll = est === 'Aprobado' || est === 'Cubierto por el informe del grupo';
    var html = '', arrG = M.gate(e, 'C-ARR');
    if (!im.delGrupo && !arrG.ok) { html += '<div class="note amber" id="im-arr" style="margin-bottom:8px">' + I('alert') + '<div>El informe maestro se redacta cuando los formularios del cliente est\u00e9n aceptados y la socia apruebe el arranque (C-ARR). Hoy: ' + esc(arrG.motivo) + '.</div></div>'; }
    html += '<div class="frow" style="display:flex;gap:16px;flex-wrap:wrap;align-items:flex-end">';
    html += '<div class="fld"><label>Idioma del informe</label><select class="in" id="im-idioma" data-on="change:imIdioma"><option value="es"' + (im.idioma === 'es' ? ' selected' : '') + '>Espa\u00f1ol</option><option value="en"' + (im.idioma === 'en' ? ' selected' : '') + '>Ingl\u00e9s</option></select></div>';
    html += '<label class="chk" style="display:flex;gap:6px;align-items:center"><input type="checkbox" id="im-grupo" data-on="change:imGrupo"' + (im.delGrupo ? ' checked' : '') + '> Un solo informe maestro del grupo (lo prepara la matriz)</label>';
    if (im.delGrupo) { html += im.delGrupoDoc ? pill('t-green', 'Informe del grupo ' + im.delGrupoDoc, 'im-grupo-est') : '<button class="btn btn-sm" id="im-grupo-doc" data-act="imGrupoDoc">' + I('upload') + 'Adjuntar el informe del grupo</button>'; }
    html += '</div>';
    if (im.idioma === 'en') {
      html += '<div class="note amber" id="im-trad-note" style="margin-top:8px">' + I('globe') + '<div>El informe maestro puede ir en ingl\u00e9s. La DIAN puede pedir la traducci\u00f3n oficial, que se entrega en <b>20 d\u00edas h\u00e1biles</b> (DUR 1.2.2.2.2.1, par\u00e1grafo). ' +
        (im.trad ? pill('t-amber', 'Pedida el ' + fdIso(im.trad.req) + ' \u00b7 vence el ' + fdIso(im.trad.vence), 'im-trad-vence') : '<button class="btn btn-sm" id="im-trad" data-act="imTrad">' + I('calendar') + 'Registrar requerimiento de traducci\u00f3n</button>') + '</div></div>';
    }
    html += '<table class="dt rg-tbl" id="im-tbl" style="margin-top:10px"><thead><tr><th>Bloque</th><th>Contenido m\u00ednimo</th><th>Insumo</th><th>Estado</th><th></th></tr></thead><tbody>';
    BLOQ.forEach(function (b) {
      var c = b[0], n = im.nodos[c], ins = insumo(e, c), id = c.replace('-', '');
      var st = im.delGrupo ? (im.delGrupoDoc ? pill('t-green', 'Cubierto por el informe del grupo', 'im-est-' + c) : pill('t-slate', 'Lo presenta el grupo', 'im-est-' + c)) : pill(n.estado === 'Aprobado' ? 't-green' : n.estado === 'Borrador IA' ? 't-amber' : 't-slate', n.estado, 'im-est-' + c);
      var btn = im.delGrupo ? '' : (n.estado === 'Borrador IA' ? (marcasIm(n.texto).length ? '<button class="btn btn-sm" id="im-fuente-' + c + '" data-act="imFuente" data-c="' + c + '">' + I('link') + 'Validar con fuente</button> ' : '') + '<button class="btn btn-sm" id="im-apr-' + c + '" data-act="imApr" data-c="' + c + '">' + I('check') + 'Aprobar</button>' : n.estado === 'Pendiente' ? '<button class="btn btn-sm" id="im-gen-' + c + '" data-act="imGen" data-c="' + c + '">' + I('sparkles') + 'Redactar</button>' : '');
      html += '<tr data-c="' + c + '" id="im-row-' + id + '"><td class="ro"><b>' + c + '</b><br>' + b[1] + '</td><td class="ro">' + b[3] + ' <span class="muted">' + b[2] + '</span>' + (n.texto && !im.delGrupo ? '<div class="muted" id="im-txt-' + c + '" style="margin-top:4px">' + esc(n.texto) + '</div>' : '') + '</td><td class="ro">' + pill(ins.ok ? 't-green' : 't-rose', ins.ok ? 'Completo' : 'Falta', 'im-ins-' + c) + '<div class="muted">' + esc(ins.txt) + '</div></td><td class="ro">' + st + '</td><td class="ro">' + btn + '</td></tr>';
    });
    html += '</tbody></table>';
    if (!im.delGrupo) {
      /* Insumos editables */
      var s = sumPct(im.prod);
      html += '<div class="grid2" style="display:grid;grid-template-columns:1fr 1fr;gap:12px;margin-top:12px">';
      html += '<div class="sec" id="im-prod-box"><div class="sec-h">' + I('box') + '<h5>IM-2 \u00b7 Productos y servicios del grupo</h5><span class="sp"></span>' + (im.prod.length ? pill(s >= 99.5 ? 't-green' : 't-amber', 'Suman ' + M.num(s) + ' %', 'im-prod-sum') : '') + '</div>';
      html += '<div class="muted" style="margin-bottom:6px">Los 5 principales y todos los que superen el 5 % de la facturaci\u00f3n del grupo.</div>';
      if (im.prod.length) { html += '<table class="dt rg-tbl" id="im-prod"><thead><tr><th>Producto o servicio</th><th>% facturaci\u00f3n</th></tr></thead><tbody>' + im.prod.map(function (p, i) { return '<tr><td><input class="in" data-on="change:imProd" data-i="' + i + '" data-f="nombre" value="' + esc(p.nombre) + '"></td><td><input class="in" style="width:80px" data-on="change:imProd" data-i="' + i + '" data-f="pct" value="' + esc(p.pct) + '"></td></tr>'; }).join('') + '</tbody></table>'; }
      html += '<button class="btn btn-sm" id="im-prod-mat" data-act="imProdMat" style="margin-top:6px">' + I('sheet') + 'Traer de la MAT (ventas por producto)</button></div>';
      html += '<div class="sec" id="im-int-box"><div class="sec-h">' + I('bookmark') + '<h5>IM-3 \u00b7 Intangibles importantes</h5></div>';
      html += im.intang.length ? '<ul id="im-int-list" style="margin:0 0 6px 16px">' + im.intang.map(function (x) { return '<li>' + esc(x.nombre) + ' \u00b7 <span class="muted">' + esc(x.prop) + '</span></li>'; }).join('') + '</ul>' : '';
      html += '<label class="chk" style="display:flex;gap:6px;align-items:center"><input type="checkbox" id="im-sinint" data-on="change:imSinInt"' + (im.sinIntang ? ' checked' : '') + '> El grupo no tiene intangibles importantes</label>';
      if (im.sinIntang) { html += '<input class="in" id="im-sinint-mot" data-on="change:imSinIntMot" placeholder="Motivo" value="' + esc(im.sinIntangMotivo || '') + '" style="margin-top:6px;width:100%">'; }
      else { html += '<button class="btn btn-sm" id="im-int-add" data-act="imIntAdd" style="margin-top:6px">' + I('plus') + 'Agregar intangible</button>'; }
      html += '</div>';
      html += '<div class="sec" id="im-fin-box"><div class="sec-h">' + I('dollar') + '<h5>IM-4 \u00b7 Financiaci\u00f3n del grupo</h5></div>';
      html += '<div class="fld"><label>Entidad con la funci\u00f3n central de financiaci\u00f3n</label><input class="in" id="im-fin-ent" data-on="change:imFin" data-f="finEnt" value="' + esc(im.finEnt || '') + '"></div>';
      html += '<div class="fld"><label>Pa\u00eds</label><input class="in" id="im-fin-pais" data-on="change:imFin" data-f="finPais" value="' + esc(im.finPais || '') + '"></div></div>';
      html += '<div class="sec" id="im-eeff-box"><div class="sec-h">' + I('file') + '<h5>IM-5 \u00b7 Posici\u00f3n financiera y fiscal</h5><span class="sp"></span>' + (im.eeff ? pill('t-green', 'EEFF consolidados ' + im.eeff, 'im-eeff-est') : '') + '</div>';
      if (!im.eeff) { html += '<button class="btn btn-sm" id="im-eeff" data-act="imEeff">' + I('upload') + 'Adjuntar EEFF consolidados del grupo</button>'; }
      html += '<div class="fld" style="margin-top:6px"><label>APA unilaterales y otras resoluciones fiscales</label><input class="in" id="im-apa" data-on="change:imApa" placeholder="Lista, o No hay" value="' + esc(im.apa || '') + '"></div></div>';
      html += '</div>';
    }
    return secHtml('im', 'layers', 'Informe maestro (IM-1 a IM-5)', html, pill(okAll ? 't-green' : 't-amber', est, 'im-est'));
  }

  /* =================== Pais por pais (CbC) =================== */
  var ROLES = [['notifica', 'Integrante del grupo: otra entidad presenta, esta notifica'], ['matriz', 'Matriz \u00faltima residente en Colombia (num. 1)'], ['sustituta', 'Designada como sustituta por la matriz extranjera (num. 2)'], ['falla', 'Matriz extranjera no obligada, sin intercambio o con incumplimiento sist\u00e9mico (num. 3)']];
  var MOT = { matriz: 'Matriz \u00faltima residente en Colombia (num. 1)', sustituta: 'Entidad designada como sustituta por la matriz extranjera (num. 2)', falla: 'Matriz extranjera no obligada, sin acuerdo de intercambio o con incumplimiento sist\u00e9mico (num. 3) [Verificar con asesor: el numeral exige adem\u00e1s la participaci\u00f3n conjunta del 20 % o m\u00e1s y tiene excepciones]' };
  function cbcDe(e) { var x = e.cbc = e.cbc || {}; if (!x.rol) { x.rol = e.matrizColombiana ? 'matriz' : 'notifica'; } x.jur = x.jur || []; x.notif = x.notif || {}; return x; }
  M.cbcDe = cbcDe;
  var sujOrig = L.sujecion;
  L.sujecion = function (enc) {
    var out = sujOrig.apply(this, arguments), o = out && out.obligaciones && out.obligaciones.CBC;
    if (!o || !enc.grupoMultinacional) { return out; }
    var rol = (enc.cbc && enc.cbc.rol) || (enc.matrizColombiana ? 'matriz' : 'notifica'), p = L.param(enc.ag), u = L.uvt(enc.ingresosConsolidados || 0, enc.ag), sobre = !!p && u >= p.topeCbc;
    if (rol === 'notifica') { o.modo = 'Notifica'; o.motivo = 'Integrante de grupo: otra entidad presenta el informe; esta notifica qui\u00e9n (F120 casillas 37-44)'; }
    else if (sobre) { o.modo = 'Presenta'; o.motivo = MOT[rol] + ' con ingresos consolidados del a\u00f1o anterior de ' + M.num(Math.round(u)) + ' UVT (umbral 81.000.000): presenta el informe'; }
    else { o.modo = 'Notifica'; o.motivo = MOT[rol] + ', pero los ingresos consolidados del a\u00f1o anterior (' + M.num(Math.round(u)) + ' UVT) no llegan al umbral de 81.000.000 UVT: no hay informe; notifica'; }
    o.rol = rol; return out;
  };
  var CAMPOS = [['ingNV', 'Ingresos no vinculados'], ['ingV', 'Ingresos vinculados'], ['uai', 'Utilidad antes de impuestos'], ['impPag', 'Impuesto pagado'], ['impCau', 'Impuesto causado'], ['capital', 'Capital'], ['utilAcum', 'Utilidades acumuladas'], ['empleados', 'Empleados'], ['activos', 'Activos tangibles']];
  function norm(x) { return String(x == null ? '' : x).normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().trim(); }
  function matrizPais(e) { var m = /\(([^)]+)\)\s*$/.exec((e.grupoDoc && e.grupoDoc.ultima) || e.matriz || ''); return m ? m[1] : ''; }
  function propia(e) { var cl = M.cliente(e.clienteId); return { ent: cl.nombre, pais: 'Colombia', tin: cl.nit + (cl.dv != null ? '-' + cl.dv : '') }; }
  function presenta(e) { var o = e.suj && e.suj.obligaciones && e.suj.obligaciones.CBC; return !!o && o.modo === 'Presenta'; }
  function jurVal(e) {
    var c = cbcDe(e), out = [], tot = c.jur.reduce(function (a, j) { return a + (+j.ingNV || 0) + (+j.ingV || 0); }, 0), cons = e.ingresosConsolidados || 0;
    if (!c.jur.length) { out.push(['A', 'La tabla no tiene jurisdicciones']); return out; }
    if (!c.jur.some(function (j) { return /^Colombia/.test(j.pais); })) { out.push(['A', 'Falta la jurisdicci\u00f3n Colombia']); }
    var mp = matrizPais(e);
    if ((c.rol === 'sustituta' || c.rol === 'falla') && mp && !c.jur.some(function (j) { return norm(j.pais) === norm(mp); })) { out.push(['A', 'Falta la jurisdicci\u00f3n de la matriz \u00faltima (' + mp + ')']); }
    if (c.jur.length === 1) { out.push(['A', 'Un grupo multinacional opera en m\u00e1s de un pa\u00eds: la tabla trae una sola jurisdicci\u00f3n']); }
    c.jur.forEach(function (j) { if (!(j.entidades || '').trim()) { out.push(['A', j.pais + ': falta la lista de entidades con su actividad principal']); } });
    if (cons && Math.abs(tot - cons) / cons > 0.01) { out.push(['B', 'Los ingresos de la tabla (' + M.money(tot) + ') no cuadran con los consolidados del grupo (' + M.money(cons) + ')']); }
    return out;
  }
  M.cbcVal = jurVal;
  ON.cbcRol = function (el) {
    var e = F.e, c = cbcDe(e);
    if (!rolOk(R_GES, 'El rol del grupo en el pa\u00eds por pa\u00eds lo define el gerente o la socia. Usuario actual: ' + M.ME.rolTxt)) { M.refreshFicha(); return false; }
    c.rol = el.value; M.recalc(e); var o = e.suj.obligaciones.CBC;
    M.log(e, 'Pa\u00eds por pa\u00eds: rol "' + el.value + '" por ' + M.ME.nombre + ' -> ' + o.modo + '. ' + o.motivo + ' (RN-PT-15)');
    M.refreshFicha(); M.toast('CbC: ' + o.modo); return true;
  };
  ON.cbcIng = function (el) {
    var e = F.e;
    if (!rolOk(R_GES)) { M.refreshFicha(); return false; }
    e.ingresosConsolidados = pn(el.value) * MM; M.recalc(e); var o = e.suj.obligaciones.CBC;
    M.log(e, 'Ingresos consolidados del grupo: ' + M.money(e.ingresosConsolidados) + ' -> CbC ' + o.modo);
    M.refreshFicha(); M.toast('CbC: ' + o.modo); return true;
  };
  ACT.cbcAdd = function () {
    var e = F.e;
    if (!rolOk(R_DOC)) { return false; }
    M.promptModal('Jurisdicci\u00f3n', 'Pa\u00eds o jurisdicci\u00f3n fiscal', '', function (v) {
      v = String(v).trim(); if (!v) { return; } var c = cbcDe(e);
      if (c.jur.some(function (j) { return j.pais === v; })) { M.toast('Esa jurisdicci\u00f3n ya est\u00e1'); return; }
      c.jur.push({ pais: v, entidades: '' }); c.xml = null; M.refreshFicha();
    });
    return true;
  };
  ON.cbcJ = function (el) {
    var e = F.e, c = cbcDe(e), i = +el.getAttribute('data-i'), f = el.getAttribute('data-f');
    if (!rolOk(R_DOC)) { M.refreshFicha(); return false; }
    if (!c.jur[i]) { return false; }
    c.jur[i][f] = f === 'entidades' ? el.value : f === 'empleados' ? pn(el.value) : pn(el.value) * MM; c.xml = null; M.refreshFicha(); return true;
  };
  ACT.cbcXml = function () {
    var e = F.e, c = cbcDe(e), v = jurVal(e).filter(function (x) { return x[0] === 'A'; });
    if (!rolOk(R_DOC)) { return false; }
    if (v.length) { M.log(e, 'XML del pa\u00eds por pa\u00eds no generado: ' + v.map(function (x) { return x[1]; }).join('; ')); M.toast('No se genera el XML: ' + v[0][1]); M.refreshFicha(); return false; }
    c.xml = { f: hoy(), n: c.jur.length }; M.log(e, 'XML del pa\u00eds por pa\u00eds generado (ilustrativo): ' + c.jur.length + ' jurisdicciones');
    M.refreshFicha(); M.toast('XML ilustrativo generado'); return true;
  };
  /* Quien presenta y lo que dice la notificacion deben coincidir */
  function notifIncoh(e) {
    var c = cbcDe(e), n = c.notif;
    if (!(n.ent || '').trim()) { return ''; }
    var esMia = norm(n.ent) === norm(propia(e).ent);
    if (presenta(e)) {
      if (!esMia) { return 'esta entidad presenta el informe, pero la notificaci\u00f3n nombra a ' + n.ent; }
      return (n.rol || 'otra') !== (c.rol === 'falla' ? 'otra' : c.rol) ? 'el rol de quien presenta no es el rol de la entidad en el grupo' : '';
    }
    return c.rol === 'notifica' && esMia ? 'otra entidad presenta el informe, pero la notificaci\u00f3n nombra a esta' : '';
  }
  M.cbcNotifIncoh = notifIncoh;
  ACT.cbcF6 = function () {
    var e = F.e, c = cbcDe(e), f6 = e.forms && e.forms.F6, d = (f6 && f6.datos) || {};
    if (!rolOk(R_DOC)) { return false; }
    if (presenta(e)) {
      var pr = propia(e);
      c.notif = { rol: c.rol === 'falla' ? 'otra' : c.rol, ent: pr.ent, pais: pr.pais, tin: pr.tin, fecha: e.ag + '-12-31' };
      M.log(e, 'Notificaci\u00f3n pa\u00eds por pa\u00eds: presenta esta entidad (' + pr.ent + ', NIT ' + pr.tin + ')');
      M.refreshFicha(); M.toast('Notificaci\u00f3n con los datos de esta entidad, que es la que presenta'); return true;
    }
    if (!f6 || f6.estado !== 'Aceptado') { M.toast('El F6 del grupo no est\u00e1 aceptado (' + (f6 ? f6.estado.toLowerCase() : 'sin enviar') + '): todav\u00eda no hay de d\u00f3nde traer qui\u00e9n presenta'); return false; }
    var ent = d.cbc || e.matriz || '', m = /\(([^)]+)\)/.exec(ent);
    c.notif = { rol: c.rol === 'notifica' ? 'otra' : c.rol, ent: ent.replace(/\s*\([^)]*\)\s*$/, ''), pais: m ? m[1] : (d.paisMatriz || ''), tin: c.notif.tin || '', fecha: (e.ag) + '-12-31' };
    M.log(e, 'Notificaci\u00f3n pa\u00eds por pa\u00eds: datos tra\u00eddos del F6');
    M.refreshFicha(); M.toast('Datos del F6 en las casillas'); return true;
  };
  ON.cbcN = function (el) { var e = F.e, c = cbcDe(e); if (!rolOk(R_DOC)) { M.refreshFicha(); return false; } c.notif[el.getAttribute('data-f')] = el.value; M.refreshFicha(); return true; };
  function notifFalta(c) { return [['ent', 'entidad que presenta'], ['pais', 'pa\u00eds'], ['tin', 'NIT o TIN'], ['fecha', 'fecha de cierre']].filter(function (x) { return !(c.notif[x[0]] || '').trim(); }).map(function (x) { return x[1]; }); }
  M.cbcNotifFalta = function (e) { return notifFalta(cbcDe(e)); };
  M.cbcPendiente = function (e) {
    var c = cbcDe(e), o = e.suj && e.suj.obligaciones && e.suj.obligaciones.CBC, fal = notifFalta(c);
    if (o && o.modo === 'Presenta') { var a = jurVal(e).filter(function (x) { return x[0] === 'A'; }); if (a.length) { return 'la tabla por jurisdicci\u00f3n tiene ' + a.length + ' error(es)'; } }
    var inc = notifIncoh(e);
    if (inc) { return 'la notificaci\u00f3n no coincide: ' + inc; }
    return fal.length ? 'notificaci\u00f3n incompleta, falta ' + fal.join(', ') : '';
  };
  M.cbcHuella = function (e) { var c = e.cbc || {}, n = c.notif || {}; return [c.rol || '', n.rol || '', n.ent || '', n.pais || '', n.tin || '', n.fecha || '', (c.jur || []).length].join('|'); };
  ACT.cbcCorreo = function () {
    var e = F.e, c = cbcDe(e), fal = notifFalta(c);
    if (!rolOk(R_DOC)) { return false; }
    if (fal.length) { M.toast('Complete antes: ' + fal.join(', ')); return false; }
    c.correo = { f: hoy() }; M.log(e, 'Notificaci\u00f3n pa\u00eds por pa\u00eds por correo a preciostransferencia@dian.gov.co: borrador listo (simulado, no se env\u00eda; Res. 5744/2024)');
    M.refreshFicha(); M.toast('Borrador del correo listo (simulado, no se env\u00eda)'); return true;
  };

  function cbcHtml(e) {
    var c = cbcDe(e), o = e.suj.obligaciones.CBC, p = L.param(e.ag), u = L.uvt(e.ingresosConsolidados || 0, e.ag), pres = o.modo === 'Presenta';
    var html = '<div style="display:flex;gap:16px;flex-wrap:wrap;align-items:flex-end">';
    html += '<div class="fld" style="min-width:420px"><label>Rol de la entidad en el grupo</label><select class="in" id="cbc-rol" data-on="change:cbcRol">' + ROLES.map(function (r) { return '<option value="' + r[0] + '"' + (c.rol === r[0] ? ' selected' : '') + '>' + r[1] + '</option>'; }).join('') + '</select></div>';
    html += '<div class="fld"><label>Ingresos consolidados del grupo, a\u00f1o anterior (millones)</label><input class="in" id="cbc-ing" data-on="change:cbcIng" value="' + M.num(Math.round((e.ingresosConsolidados || 0) / MM)) + '"></div>';
    html += '<div class="muted" id="cbc-uvt">' + M.num(Math.round(u)) + ' UVT frente al umbral de ' + M.num(p ? p.topeCbc : 81000000) + ' <span class="src" title="La norma mira el a\u00f1o inmediatamente anterior; con cu\u00e1l UVT se convierte est\u00e1 por confirmar con el asesor">UVT de conversi\u00f3n [Verificar]</span></div></div>';
    html += '<div class="note ' + (pres ? 'blue' : 'amber') + '" id="cbc-motivo" style="margin-top:8px">' + I('alert') + '<div><b>' + o.modo + '.</b> ' + esc(o.motivo) + ' <span class="muted">' + esc(o.fuente || '') + '</span></div></div>';
    if (!pres) { html += '<div class="src-box" id="cbc-vence" style="margin-top:8px">Se notifica ' + (e.alcance.DI ? 'dentro de la declaraci\u00f3n informativa (casillas 37 a 44 del Formulario 120), sin acuse aparte' : 'por correo a la DIAN, porque esta entidad no presenta declaraci\u00f3n informativa') + ': vence el <b>' + M.fd(e.vence) + '</b>, la fecha de septiembre por d\u00edgito del NIT (Res. 227 art. 1.6.4.5 par. 1 y 2). El d\u00e9cimo d\u00eda h\u00e1bil de diciembre es solo para quien presenta el informe.</div>'; }
    if (pres) {
      html += '<div class="src-box" id="cbc-vence" style="margin-top:8px">Vence el <b>' + M.fd(L.vencimientoCbc(e.ag).fecha) + '</b>: d\u00e9cimo d\u00eda h\u00e1bil de diciembre de ' + (e.ag + 1) + ' (art. 1.6.1.13.2.29 num. 2). <span id="cbc-651">Si no se presenta, la sanci\u00f3n es la del <b>art. 651 ET</b> (no enviar informaci\u00f3n), no la del 260-11.</span></div>';
      var v = jurVal(e), errA = v.filter(function (x) { return x[0] === 'A'; });
      html += '<table class="dt rg-tbl" id="cbc-tab" style="margin-top:10px"><thead><tr><th>Jurisdicci\u00f3n</th>' + CAMPOS.map(function (k) { return '<th>' + k[1] + (k[0] === 'empleados' ? '' : ' (MM)') + '</th>'; }).join('') + '<th>Entidades y actividad principal</th></tr></thead><tbody>';
      html += c.jur.map(function (j, i) {
        return '<tr data-jur="' + esc(j.pais) + '"><td class="ro"><b>' + esc(j.pais) + '</b></td>' + CAMPOS.map(function (k) { var val = j[k[0]] || 0; return '<td><input class="in" style="width:86px" data-on="change:cbcJ" data-i="' + i + '" data-f="' + k[0] + '" value="' + M.num(k[0] === 'empleados' ? val : Math.round(val / MM)) + '"></td>'; }).join('') +
          '<td><input class="in" style="min-width:220px" data-on="change:cbcJ" data-i="' + i + '" data-f="entidades" placeholder="Entidad: actividad" value="' + esc(j.entidades || '') + '"></td></tr>';
      }).join('') + '</tbody></table>';
      html += '<div style="display:flex;gap:8px;margin-top:6px;align-items:center"><button class="btn btn-sm" id="cbc-add" data-act="cbcAdd">' + I('plus') + 'Jurisdicci\u00f3n</button>' +
        (c.xml ? pill('t-green', 'XML ilustrativo generado el ' + fdIso(c.xml.f), 'cbc-xml-est') : '<button class="btn btn-sm" id="cbc-xml" data-act="cbcXml">' + I('download') + 'Generar XML (ilustrativo)</button>') + '<span class="sp"></span>' +
        pill(errA.length ? 't-rose' : v.length ? 't-amber' : 't-green', errA.length ? errA.length + ' error(es)' : v.length ? 'Con alertas' : 'Sin errores', 'cbc-val-est') + '</div>';
      if (v.length) { html += '<ul id="cbc-val" style="margin:6px 0 0 16px">' + v.map(function (x) { return '<li class="' + (x[0] === 'A' ? 'err' : '') + '"><b>' + x[0] + '</b> ' + esc(x[1]) + '</li>'; }).join('') + '</ul>'; }
      html += '<div class="muted" style="margin-top:4px">Contenido de OCDE Acci\u00f3n 13. El formato y el XML los fija la DIAN: estructura por verificar.</div>';
    }
    /* Notificacion */
    var fal = notifFalta(c), di = !!e.alcance.DI, inc = notifIncoh(e);
    var nh = '<div class="muted" style="margin-bottom:6px">' + (di ? 'La entidad est\u00e1 obligada a la declaraci\u00f3n informativa: notifica en las <b>casillas 37 a 44 del formulario 120</b> (Res. 227, art. 1.6.4.5 y 1.6.4.6). Contenido exacto de cada casilla: [Verificar] contra el F120 vigente.' : 'La entidad no est\u00e1 obligada a la declaraci\u00f3n informativa: notifica con el formato por correo a <b>preciostransferencia@dian.gov.co</b> (par. 2 del 1.6.4.5, Res. 5744/2024).') + '</div>';
    nh += '<div style="display:grid;grid-template-columns:repeat(5,1fr);gap:8px">';
    nh += '<div class="fld"><label>Rol de quien presenta</label><select class="in" id="cbc-n-rol" data-on="change:cbcN" data-f="rol">' + [['matriz', 'Matriz'], ['sustituta', 'Sustituta'], ['otra', 'Otra entidad del grupo']].map(function (r) { return '<option value="' + r[0] + '"' + ((c.notif.rol || 'otra') === r[0] ? ' selected' : '') + '>' + r[1] + '</option>'; }).join('') + '</select></div>';
    [['ent', 'Entidad que presenta'], ['pais', 'Pa\u00eds de residencia'], ['tin', 'NIT o TIN'], ['fecha', 'Cierre del per\u00edodo']].forEach(function (x) { nh += '<div class="fld"><label>' + x[1] + '</label><input class="in" id="cbc-n-' + x[0] + '" data-on="change:cbcN" data-f="' + x[0] + '" value="' + esc(c.notif[x[0]] || '') + '"></div>'; });
    nh += '</div><div style="display:flex;gap:8px;margin-top:6px;align-items:center"><button class="btn btn-sm" id="cbc-f6" data-act="cbcF6">' + I('form') + (pres ? 'Usar los datos de esta entidad' : 'Traer del F6') + '</button>';
    if (!di) { nh += c.correo ? pill('t-green', 'Borrador del correo listo el ' + fdIso(c.correo.f) + ' (simulado)', 'cbc-correo-est') : '<button class="btn btn-sm" id="cbc-correo" data-act="cbcCorreo">' + I('mail') + 'Preparar correo a la DIAN</button>'; }
    nh += '<span class="sp"></span>' + pill(inc ? 't-rose' : fal.length ? 't-amber' : 't-green', inc ? 'No coincide' : fal.length ? 'Falta: ' + fal.join(', ') : 'Notificaci\u00f3n completa', 'cbc-n-est') + '</div>';
    if (inc) { nh += '<div class="note amber" id="cbc-n-inc" style="margin-top:6px">' + I('alert') + '<div>La notificaci\u00f3n no coincide con el rol de arriba: ' + esc(inc) + '. Corr\u00edjala antes de emitir.</div></div>'; }
    if (c.correo) { nh += '<div class="src-box" id="cbc-correo-txt" style="margin-top:6px">Para: preciostransferencia@dian.gov.co \u00b7 Asunto: Notificaci\u00f3n informe pa\u00eds por pa\u00eds AG ' + e.ag + ' \u00b7 ' + esc(M.cliente(e.clienteId).nombre) + '. Presenta: ' + esc(c.notif.ent) + ' (' + esc(c.notif.pais) + ', ' + esc(c.notif.tin) + '), cierre ' + esc(c.notif.fecha) + '. Simulado: la maqueta no env\u00eda correos.</div>'; }
    html += '<div class="sec" id="cbc-notif" style="margin-top:12px"><div class="sec-h">' + I('send') + '<h5>Notificaci\u00f3n del pa\u00eds por pa\u00eds</h5></div>' + nh + '</div>';
    return secHtml('cbc', 'globe', 'Informe pa\u00eds por pa\u00eds (CbC)', html, pill(pres ? 't-violet' : 't-slate', o.modo, 'cbc-modo'));
  }

  M.tMaestro = function (e) {
    if (M.ME.cara !== 'firma') { return '<div class="note">Esta pesta\u00f1a es de la firma.</div>'; }
    var html = '<div class="note blue">' + I('layers') + '<div>Obligaciones del grupo: el <b>informe maestro</b> (si hace informe local y pertenece a un grupo, DUR 1.2.2.1.2 par. 4) y el <b>pa\u00eds por pa\u00eds</b> (presentaci\u00f3n o notificaci\u00f3n, 260-5 num. 2).</div></div>';
    if (e.alcance.IM) { html += (M.camHtml ? M.camHtml(e) : '') + imHtml(e); } else { html += '<div class="note" id="im-na" style="margin-top:12px">' + I('minus') + '<div>Informe maestro: no aplica (' + esc(e.suj.obligaciones.IM.motivo) + ').</div></div>'; }
    if (e.alcance.CBC || e.grupoMultinacional) { html += cbcHtml(e); }
    return html;
  };
  M.tieneMaestro = function (e) { return !!(e && (e.alcance && (e.alcance.IM || e.alcance.CBC) || e.grupoMultinacional)); };

  /* =================== Semillas =================== */
  function seed() {
    var e8 = M.enc('enc-8');
    if (e8 && !e8.im) {
      var im = imDe(e8);
      im.prod = [{ nombre: 'Medicamentos de prescripci\u00f3n', pct: 48 }, { nombre: 'Medicamentos de venta libre', pct: 27 }, { nombre: 'Dispositivos m\u00e9dicos', pct: 14 }, { nombre: 'Servicios de maquila', pct: 7 }, { nombre: 'Otros', pct: 4 }];
      var fd8 = propia(e8).ent; im.intang = [{ nombre: 'Registros sanitarios INVIMA', prop: fd8 + ' (Colombia)' }, { nombre: 'Marca FARMADEMO', prop: fd8 + ' (Colombia)' }];
      im.finEnt = fd8; im.finPais = 'Colombia'; im.eeff = 'RI-90'; im.apa = 'No hay';
      BLOQ.forEach(function (b) { im.nodos[b[0]] = { estado: 'Aprobado', texto: 'Bloque ' + b[0] + ' aprobado y publicado con el informe maestro del AG ' + e8.ag + '.', aprPor: 'u-doc', aprF: '2026-06-20' }; });
      var c = cbcDe(e8); c.rol = 'matriz';
      c.jur = [
        { pais: 'Colombia', ingNV: 1520000 * MM, ingV: 380000 * MM, uai: 210000 * MM, impPag: 68000 * MM, impCau: 73500 * MM, capital: 420000 * MM, utilAcum: 610000 * MM, empleados: 2140, activos: 980000 * MM, entidades: fd8 + ': manufactura y distribuci\u00f3n' },
        { pais: 'M\u00e9xico', ingNV: 770000 * MM, ingV: 95000 * MM, uai: 82000 * MM, impPag: 24000 * MM, impCau: 26500 * MM, capital: 170000 * MM, utilAcum: 230000 * MM, empleados: 1040, activos: 380000 * MM, entidades: 'Farma Demo M\u00e9xico S.A. de C.V.: distribuci\u00f3n' },
        { pais: 'Per\u00fa', ingNV: 990000 * MM, ingV: 60000 * MM, uai: 82000 * MM, impPag: 24000 * MM, impCau: 24200 * MM, capital: 150000 * MM, utilAcum: 190000 * MM, empleados: 640, activos: 310000 * MM, entidades: 'Farma Demo Per\u00fa S.A.C.: distribuci\u00f3n' },
        { pais: 'Espa\u00f1a', ingNV: 540000 * MM, ingV: 45000 * MM, uai: 38000 * MM, impPag: 9000 * MM, impCau: 9500 * MM, capital: 90000 * MM, utilAcum: 70000 * MM, empleados: 180, activos: 160000 * MM, entidades: 'Farma Demo Espa\u00f1a S.L.: servicios al grupo' }
      ];
      c.xml = { f: '2026-07-03', n: 4 };
      c.notif = { rol: 'matriz', ent: fd8, pais: 'Colombia', tin: propia(e8).tin, fecha: '2025-12-31' };
    }
    /* El informe maestro del 2024 de EMPRESA DEMO se present\u00f3 en ingl\u00e9s: la DIAN puede pedir su traducci\u00f3n */
    var e11 = M.enc('enc-11');
    if (e11 && !(e11.im && e11.im.idiomaSem)) { var i11 = imDe(e11); i11.idioma = 'en'; i11.idiomaSem = 1; }
  }
  seed();
  var rmOrig = M.resetMem; M.resetMem = function () { rmOrig(); seed(); };
})();
