/* =====================================================================
   MAQUETA Precios de Transferencia - INFORME MAESTRO Y PAIS POR PAIS (ola C).
   Pestana "Maestro y pais por pais" de la ficha (firma):
   - Informe maestro IM-1 a IM-5 (DUR 1.2.2.2.2.1 a 1.2.2.2.2.5): insumos por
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
    ['IM-1', 'Estructura organizativa', 'DUR 1.2.2.2.2.1', 'Organigrama legal y de propiedad del grupo con la ubicaci\u00f3n geogr\u00e1fica de cada entidad.'],
    ['IM-2', 'Descripci\u00f3n del negocio', 'DUR 1.2.2.2.2.2', 'Factores clave de beneficio; cadena de suministro de los 5 principales productos o servicios y de los que superen el 5 % de la facturaci\u00f3n del grupo; mercados; contribuciones a la creaci\u00f3n de valor; reestructuraciones del a\u00f1o.'],
    ['IM-3', 'Intangibles del grupo', 'DUR 1.2.2.2.2.3', 'Estrategia y centros de I+D; lista de intangibles importantes con su entidad propietaria; acuerdos; pol\u00edticas de PT; transferencias del a\u00f1o.'],
    ['IM-4', 'Actividad financiera del grupo', 'DUR 1.2.2.2.2.4', 'Forma de financiaci\u00f3n del grupo; entidad con la funci\u00f3n central de financiaci\u00f3n y su pa\u00eds; pol\u00edtica de PT en financiamiento.'],
    ['IM-5', 'Posici\u00f3n financiera y fiscal', 'DUR 1.2.2.2.2.5', 'Estados financieros consolidados anuales; lista de APA unilaterales y otras resoluciones fiscales sobre asignaci\u00f3n de ingresos entre pa\u00edses.']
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
    if (!rolOk(R_GES, 'El idioma del informe maestro lo decide el gerente o el socio. Usuario actual: ' + M.ME.rolTxt)) { M.refreshFicha(); return false; }
    im.idioma = el.value; M.log(e, 'Informe maestro en ' + (el.value === 'en' ? 'ingl\u00e9s: la DIAN puede pedir la traducci\u00f3n oficial (' + diasTrad(e) + ' d\u00edas h\u00e1biles)' : 'espa\u00f1ol'));
    M.refreshFicha(); return true;
  };
  function diasTrad(e) { return +M.opcion(e.ag, 'DiasTraduccion') || 20; }
  ACT.imTrad = function () {
    var e = F.e, im = imDe(e), v = ((M.$('#im-trad-f') || {}).value || '').trim(), n = diasTrad(e);
    if (!rolOk(R_GES, 'El requerimiento de traducci\u00f3n lo registra el gerente o el socio. Usuario actual: ' + (M.ROL_TXT[M.ME.rol] || M.ME.rolTxt))) { return false; }
    if (im.idioma !== 'en') { M.toast('El informe maestro est\u00e1 en espa\u00f1ol: no lleva traducci\u00f3n'); return false; }
    var d = v ? M.parseIso(v) : null; if (!d || isNaN(d.getTime())) { M.toast('Escriba la fecha en que la DIAN pidi\u00f3 la traducci\u00f3n'); return false; }
    if (+d > +M.TODAY) { M.log(e, 'Intento bloqueado: requerimiento de traducci\u00f3n con fecha futura (' + M.fd(d) + ')'); M.persist(); M.toast('La fecha del requerimiento no puede ser posterior a hoy (' + M.fd(M.TODAY) + '): se registra cuando la DIAN ya lo pidi\u00f3'); return false; }
    if (d.getFullYear() <= e.ag) { M.toast('El informe maestro del ' + e.ag + ' se presenta despu\u00e9s de ese a\u00f1o: revise la fecha'); return false; }
    im.trad = { req: M.iso(d), vence: M.iso(L.sumarHabiles(d, n)), dias: n };
    M.log(e, 'La DIAN pidi\u00f3 la traducci\u00f3n oficial del informe maestro el ' + fdIso(im.trad.req) + ': vence el ' + fdIso(im.trad.vence) + ' (' + n + ' d\u00edas h\u00e1biles, DUR 1.2.2.2.2.1, par\u00e1grafo)');
    M.log(e, 'Aviso a ' + [e.gerenteId, e.docId, e.socioId].filter(function (u, i, a) { return u && a.indexOf(u) === i; }).map(function (u) { return M.user(u).nombre; }).join(', ') + ': ' + e.codigo + ': traducci\u00f3n oficial del informe maestro. La DIAN la pidi\u00f3 el ' + fdIso(im.trad.req) + '. Vence el ' + fdIso(im.trad.vence) + '.');
    M.refreshFicha(); M.toast('La DIAN pidi\u00f3 la traducci\u00f3n oficial del informe maestro el ' + fdIso(im.trad.req) + ': vence el ' + fdIso(im.trad.vence)); return true;
  };
  ON.imGrupo = function (el) {
    var e = F.e, im = imDe(e);
    if (!rolOk(R_GES, 'Lo decide el gerente o el socio. Usuario actual: ' + M.ME.rolTxt)) { M.refreshFicha(); return false; }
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
    if (!im.delGrupo && !arrG.ok) { html += '<div class="note amber" id="im-arr" style="margin-bottom:8px">' + I('alert') + '<div>El informe maestro se redacta cuando los formularios del cliente est\u00e9n aceptados y el socio apruebe el arranque (C-ARR). Hoy: ' + esc(arrG.motivo) + '.</div></div>'; }
    html += '<div class="frow" style="display:flex;gap:16px;flex-wrap:wrap;align-items:flex-end">';
    html += '<div class="fld"><label>Idioma del informe</label><select class="in" id="im-idioma" data-on="change:imIdioma"><option value="es"' + (im.idioma === 'es' ? ' selected' : '') + '>Espa\u00f1ol</option><option value="en"' + (im.idioma === 'en' ? ' selected' : '') + '>Ingl\u00e9s</option></select></div>';
    html += '<label class="chk" style="display:flex;gap:6px;align-items:center"><input type="checkbox" id="im-grupo" data-on="change:imGrupo"' + (im.delGrupo ? ' checked' : '') + '> Un solo informe maestro del grupo (lo prepara la matriz)</label>';
    if (im.delGrupo) { html += im.delGrupoDoc ? pill('t-green', 'Informe del grupo ' + im.delGrupoDoc, 'im-grupo-est') : '<button class="btn btn-sm" id="im-grupo-doc" data-act="imGrupoDoc">' + I('upload') + 'Adjuntar el informe del grupo</button>'; }
    html += '</div>';
    if (im.idioma === 'en') {
      html += '<div class="note amber" id="im-trad-note" style="margin-top:8px">' + I('globe') + '<div>El informe maestro puede ir en ingl\u00e9s. La DIAN puede pedir la traducci\u00f3n oficial, que se entrega en <b>' + diasTrad(e) + ' d\u00edas h\u00e1biles</b> (DUR 1.2.2.2.2.1, par\u00e1grafo).' +
        (im.trad ? '<div style="margin-top:6px">' + pill('t-amber', 'Pedida el ' + fdIso(im.trad.req) + ' \u00b7 vence el ' + fdIso(im.trad.vence), 'im-trad-vence') + '</div>' : '') +
        (R_GES.indexOf(M.ME.rol) >= 0 && !e.borrador && !(M.encSoloLectura && M.encSoloLectura(e)) ? '<div style="display:flex;gap:8px;align-items:end;margin-top:8px;flex-wrap:wrap"><div class="fld"><label for="im-trad-f">Fecha en que la DIAN la pidi\u00f3</label><input class="in" type="date" id="im-trad-f"></div><button class="btn btn-sm" id="im-trad" data-act="imTrad">' + (im.trad ? 'Corregir la fecha' : 'Registrar requerimiento de traducci\u00f3n') + '</button></div>' : '') + '</div></div>';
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
  var CAMPOS = [['ingNV', 'Ingresos con no vinculados'], ['ingV', 'Ingresos con vinculados'], ['uai', 'Utilidad antes de impuestos'], ['impPag', 'Impuesto de renta pagado'], ['impCau', 'Impuesto de renta causado'], ['capital', 'Capital declarado'], ['utilAcum', 'Utilidades acumuladas'], ['empleados', 'Empleados'], ['activos', 'Activos tangibles']];
  var NO_NEG = { ingNV: 1, ingV: 1, empleados: 1, activos: 1 };
  var ACTIV = ['Investigaci\u00f3n y desarrollo', 'Propiedad intelectual', 'Compras o suministros', 'Manufactura o producci\u00f3n', 'Ventas, mercadeo o distribuci\u00f3n', 'Administraci\u00f3n o servicios de apoyo', 'Servicios a no vinculados', 'Finanzas internas del grupo', 'Servicios financieros regulados', 'Seguros', 'Tenencia de acciones', 'Sin actividad', 'Otra'];
  M.CBC_ACTIV = ACTIV;
  function norm(x) { return String(x == null ? '' : x).normalize('NFD').replace(/[\u0300-\u036f]/g, '').toLowerCase().trim(); }
  function matrizPais(e) { var m = /\(([^)]+)\)\s*$/.exec((e.grupoDoc && e.grupoDoc.ultima) || e.matriz || ''); return m ? m[1] : ''; }
  function propia(e) { var cl = M.cliente(e.clienteId); return { ent: cl.nombre, pais: 'Colombia', tin: cl.nit + (cl.dv != null ? '-' + cl.dv : '') }; }
  function presenta(e) { var o = e.suj && e.suj.obligaciones && e.suj.obligaciones.CBC; return !!o && o.modo === 'Presenta'; }
  function vacio(v) { return v == null || v === ''; }
  function entsDe(j) { j.ents = j.ents || []; return j.ents; }
  /* Lo que falta en las dos tablas (PtCbc.Faltas del real): vacio es un dato que falta, cero es un dato valido */
  function jurVal(e) {
    var c = cbcDe(e), out = [];
    if (!c.jur.length) { return ['al menos una jurisdicci\u00f3n']; }
    c.jur.slice().sort(function (a, b) { return a.pais < b.pais ? -1 : a.pais > b.pais ? 1 : 0; }).forEach(function (j) {
      var n = CAMPOS.filter(function (k) { return vacio(j[k[0]]); }).length, es = entsDe(j);
      if (n) { out.push(n + ' cifra(s) de ' + j.pais); }
      if (!es.length) { out.push('las entidades de ' + j.pais); }
      else if (es.some(function (x) { return !(x.acts || []).length; })) { out.push('la actividad de las entidades de ' + j.pais); }
    });
    return out;
  }
  M.cbcVal = jurVal;
  ON.cbcRol = function (el) {
    var e = F.e, c = cbcDe(e);
    if (!rolOk(R_GES, 'El rol del grupo en el pa\u00eds por pa\u00eds lo define el gerente o el socio. Usuario actual: ' + M.ME.rolTxt)) { M.refreshFicha(); return false; }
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
  function cbcCaptura(e) {
    if (R_DOC.indexOf(M.ME.rol) < 0) { M.toast('Solo el documentador o el gerente llenan el informe pa\u00eds por pa\u00eds'); return false; }
    if (!presenta(e)) { M.toast('Este encargo solo notifica: el informe lo presenta otra entidad del grupo'); return false; }
    return true;
  }
  function cbcN(n) { return vacio(n) ? 'sin dato' : M.num(n, 0); }
  ACT.cbcAdd = function () {
    var e = F.e, c = cbcDe(e), p = ((M.$('#cbc-nueva') || {}).value || '').trim();
    if (!cbcCaptura(e)) { return false; }
    if (!p) { M.toast('Elija el pa\u00eds de la jurisdicci\u00f3n'); return false; }
    if (c.jur.some(function (j) { return j.pais === p; })) { M.toast(p + ' ya est\u00e1 en la tabla'); return false; }
    c.jur.push({ pais: p, ents: [] }); c.xml = null; M.log(e, 'Pa\u00eds por pa\u00eds: se agrega ' + p);
    M.refreshFicha(); M.toast('Pa\u00eds por pa\u00eds: se agrega ' + p); return true;
  };
  ACT.cbcQuitar = function (el) {
    var e = F.e, c = cbcDe(e), i = +el.getAttribute('data-i'), j = c.jur[i];
    if (!cbcCaptura(e) || !j) { return false; }
    if (entsDe(j).length) { M.toast(j.pais + ' tiene ' + j.ents.length + ' entidad(es): qu\u00edtelas primero'); return false; }
    var tenia = CAMPOS.filter(function (k) { return !vacio(j[k[0]]); }).map(function (k) { return k[1] + ' ' + M.num(j[k[0]], 0); }).join(', ') || 'la fila vac\u00eda';
    c.jur.splice(i, 1); c.xml = null; M.log(e, 'Pa\u00eds por pa\u00eds: se quita ' + j.pais + '. Ten\u00eda ' + tenia);
    M.refreshFicha(); M.toast('Pa\u00eds por pa\u00eds: se quita ' + j.pais); return true;
  };
  ON.cbcJ = function (el) {
    var e = F.e, c = cbcDe(e), i = +el.getAttribute('data-i'), f = el.getAttribute('data-f'), j = c.jur[i], k = CAMPOS.filter(function (x) { return x[0] === f; })[0];
    if (!cbcCaptura(e)) { M.refreshFicha(); return false; }
    if (!j || !k) { return false; }
    var t = String(el.value == null ? '' : el.value).trim(), n = null;
    if (t) {
      var menos = t.charAt(0) === '-' || (t.charAt(0) === '(' && t.slice(-1) === ')'), d = t.replace(/^[-(]+|\)+$/g, '').replace(/\$/g, '').replace(/\s/g, '').replace(/\./g, '');
      if (!/^\d+$/.test(d)) { M.refreshFicha(); M.toast('Escriba un n\u00famero sin decimales; una p\u00e9rdida, con signo menos'); return false; }
      if (menos && NO_NEG[f] && +d !== 0) { M.refreshFicha(); M.toast(k[1] + ': no puede ser negativo'); return false; }
      if (f === 'empleados' && +d > 10000000) { M.refreshFicha(); M.toast('Revise el n\u00famero de empleados'); return false; }
      n = menos ? -(+d) : +d;
    }
    var antes = vacio(j[f]) ? null : j[f];
    if (antes === n) { return true; }
    j[f] = n; c.xml = null; M.log(e, 'Pa\u00eds por pa\u00eds, ' + j.pais + ': ' + k[1] + ' ' + cbcN(antes) + ' -> ' + cbcN(n));
    M.refreshFicha(); return true;
  };
  ON.cbcMoneda = function (el) {
    var e = F.e, c = cbcDe(e), v = String(el.value || '').trim().toUpperCase().slice(0, 10) || 'COP';
    if (!cbcCaptura(e)) { M.refreshFicha(); return false; }
    if ((c.moneda || 'COP') === v) { M.refreshFicha(); return true; }
    M.log(e, 'Moneda del informe pa\u00eds por pa\u00eds: ' + (c.moneda || 'COP') + ' -> ' + v); c.moneda = v; c.xml = null; M.refreshFicha(); return true;
  };
  /* Tabla 2: entidades de cada jurisdiccion con sus actividades principales */
  ACT.cbcEnt = function (el) {
    var e = F.e, c = cbcDe(e), ji = el.getAttribute('data-j'), xi = el.getAttribute('data-x'), j0 = ji != null ? c.jur[+ji] : null, x = j0 && xi != null ? entsDe(j0)[+xi] : null;
    if (!cbcCaptura(e)) { return false; }
    M.modal('<div class="modal-head"><h3>Entidad del pa\u00eds por pa\u00eds</h3><button class="modal-x" data-act="closeModal">' + I('x') + '</button></div><div class="modal-body">' +
      '<div class="fld"><label for="ce-pais">Jurisdicci\u00f3n <span class="req">*</span></label><select class="in" id="ce-pais"><option value="">Elija\u2026</option>' + c.jur.map(function (j) { return '<option value="' + esc(j.pais) + '"' + (j === j0 ? ' selected' : '') + '>' + esc(j.pais) + '</option>'; }).join('') + '</select></div>' +
      '<div class="fld" style="margin-top:8px"><label for="ce-nombre">Nombre <span class="req">*</span></label><input class="in" id="ce-nombre" maxlength="200" value="' + esc(x ? x.nombre : '') + '"></div>' +
      '<div class="fld" style="margin-top:8px"><label for="ce-tin">Identificaci\u00f3n fiscal</label><input class="in" id="ce-tin" maxlength="40" value="' + esc(x ? x.tin || '' : '') + '"></div>' +
      '<div class="fld" style="margin-top:8px"><label>Actividades principales <span class="req">*</span></label><div id="ce-acts" style="display:grid;grid-template-columns:1fr 1fr;gap:4px 12px">' + ACTIV.map(function (a, k) { return '<label style="display:flex;gap:6px;align-items:center;font-size:12.5px;text-transform:none;letter-spacing:0"><input type="checkbox" id="ce-act-' + (k + 1) + '"' + (x && (x.acts || []).indexOf(k + 1) >= 0 ? ' checked' : '') + '>' + a + '</label>'; }).join('') + '</div></div>' +
      '<div class="note red" id="ce-error" style="display:none;margin-top:8px"></div></div>' +
      '<div class="modal-foot"><span class="sp"></span><button class="btn" data-act="closeModal">Cancelar</button><button class="btn btn-primary" data-act="cbcEntOk" id="ce-ok"' + (x ? ' data-j="' + ji + '" data-x="' + xi + '"' : '') + '>Guardar</button></div>', 'md');
    return true;
  };
  function ceErr(t) { var el = M.$('#ce-error'); if (el) { el.textContent = t; el.style.display = ''; } M.toast(t); return false; }
  ACT.cbcEntOk = function (el) {
    var e = F.e, c = cbcDe(e), ji = el.getAttribute('data-j'), xi = el.getAttribute('data-x');
    if (!cbcCaptura(e)) { M.closeModal(); return false; }
    var n = (M.$('#ce-nombre').value || '').trim(), p = M.$('#ce-pais').value, tin = (M.$('#ce-tin').value || '').trim(), acts = ACTIV.map(function (a, k) { return M.$('#ce-act-' + (k + 1)).checked ? k + 1 : 0; }).filter(Boolean);
    var j = c.jur.filter(function (y) { return y.pais === p; })[0];
    if (!n) { return ceErr('Escriba el nombre de la entidad'); }
    if (!j) { return ceErr('Elija una jurisdicci\u00f3n de la tabla'); }
    if (!acts.length) { return ceErr('Marque al menos una actividad de la entidad'); }
    var nueva = ji == null;
    if (!nueva) { entsDe(c.jur[+ji]).splice(+xi, 1); }
    entsDe(j).push({ nombre: n, tin: tin, acts: acts }); c.xml = null;
    M.log(e, 'Pa\u00eds por pa\u00eds, ' + p + ': ' + (nueva ? 'se agrega' : 'cambia') + ' la entidad ' + n);
    M.closeModal(); M.refreshFicha(); M.toast('Pa\u00eds por pa\u00eds, ' + p + ': ' + (nueva ? 'se agrega' : 'cambia') + ' la entidad ' + n); return true;
  };
  ACT.cbcEntQuitar = function (el) {
    var e = F.e, c = cbcDe(e), j = c.jur[+el.getAttribute('data-j')], xi = +el.getAttribute('data-x');
    if (!cbcCaptura(e) || !j || !entsDe(j)[xi]) { return false; }
    var x = j.ents.splice(xi, 1)[0]; c.xml = null; M.log(e, 'Pa\u00eds por pa\u00eds, ' + j.pais + ': se quita la entidad ' + x.nombre);
    M.refreshFicha(); return true;
  };
  /* Excel con las dos tablas: siempre es un borrador de trabajo. El XML solo se ofrece si los parametros del ano lo piden */
  ACT.cbcXls = function () {
    var e = F.e, n = 'Pais por pais ' + e.codigo + ' BORRADOR.xlsx';
    M.log(e, 'Excel del pa\u00eds por pa\u00eds descargado (borrador): ' + n + '. Lo pidi\u00f3 ' + M.ME.nombre); M.persist(); M.toast('Descargado (simulado): ' + n); return true;
  };
  ACT.cbcXml = function () {
    var e = F.e, c = cbcDe(e), v = jurVal(e);
    if (!M.opcion(e.ag, 'XmlCbc')) { M.toast('Los par\u00e1metros del AG ' + e.ag + ' no ofrecen el XML ilustrativo del pa\u00eds por pa\u00eds'); return false; }
    if (!presenta(e)) { M.toast('Este encargo solo notifica: el informe lo presenta otra entidad del grupo'); return false; }
    if (v.length) { M.toast('Falta ' + v.join('; ')); return false; }
    c.xml = { f: hoy(), n: c.jur.length }; M.log(e, 'XML del pa\u00eds por pa\u00eds generado (ilustrativo, estructura por verificar): ' + c.jur.length + ' jurisdicciones');
    M.persist(); M.refreshFicha(); M.toast('Descargado (simulado): Pais por pais ' + e.codigo + ' ILUSTRATIVO.xml'); return true;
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
  function notifFalta(c) { return [['ent', 'la entidad que presenta'], ['pais', 'su pa\u00eds'], ['tin', 'su identificaci\u00f3n fiscal'], ['fecha', 'la fecha de cierre']].filter(function (x) { return !(c.notif[x[0]] || '').trim(); }).map(function (x) { return x[1]; }); }
  M.cbcNotifFalta = function (e) { return notifFalta(cbcDe(e)); };
  M.cbcPendiente = function (e) {
    var c = cbcDe(e), o = e.suj && e.suj.obligaciones && e.suj.obligaciones.CBC, fal = notifFalta(c);
    if (o && o.modo === 'Presenta') { var a = jurVal(e); if (a.length) { return a.join('; '); } }
    var inc = notifIncoh(e);
    if (inc) { return 'que la notificaci\u00f3n coincida: ' + inc; }
    return fal.length ? fal.join('; ') : '';
  };
  M.cbcHuella = function (e) { var c = e.cbc || {}, n = c.notif || {}; return [c.rol || '', n.rol || '', n.ent || '', n.pais || '', n.tin || '', n.fecha || '', c.moneda || '', (c.jur || []).map(function (j) { return j.pais + ':' + CAMPOS.map(function (k) { return j[k[0]] == null ? '' : j[k[0]]; }).join(',') + ':' + (j.ents || []).map(function (x) { return x.nombre + '/' + (x.tin || '') + '/' + (x.acts || []).join('.'); }).join(','); }).join(';')].join('|'); };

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
      var fl = jurVal(e), cap = R_DOC.indexOf(M.ME.rol) >= 0 && !(M.encSoloLectura && M.encSoloLectura(e)), dis = cap ? '' : ' disabled';
      var pa = ['Colombia'].concat(L.PAISES.filter(function (p) { return p !== 'Colombia'; })).filter(function (p) { return !c.jur.some(function (j) { return j.pais === p; }); });
      html += '<div class="sec" id="cbc-datos" style="margin-top:12px"><div class="sec-h">' + I('sheet') + '<h5>Tablas del pa\u00eds por pa\u00eds</h5>' + pill(fl.length ? 't-amber' : 't-green', fl.length ? 'Incompleto' : 'Completo', 'cbc-estado') + '<span class="sp"></span>' +
        (c.jur.length ? '<button class="btn btn-sm" id="cbc-excel" data-act="cbcXls">' + I('download') + 'Excel (borrador)</button>' : '') +
        (M.opcion(e.ag, 'XmlCbc') && !fl.length ? '<button class="btn btn-sm" id="cbc-xml" data-act="cbcXml" title="Ilustrativo: estructura por verificar. No sirve para presentar.">' + I('download') + 'XML (ilustrativo, estructura por verificar)</button>' : '') + '</div>';
      if (fl.length) { html += '<div class="note amber" id="cbc-faltas" style="margin-bottom:10px">' + I('alert') + '<div>Falta ' + esc(fl.join('; ')) + '.</div></div>'; }
      html += '<div class="fx" style="margin-bottom:8px"><div class="fld w2"><label for="cbc-moneda">Moneda del informe</label><input class="in" id="cbc-moneda" maxlength="10" data-on="change:cbcMoneda" value="' + esc(c.moneda || 'COP') + '"' + dis + '></div></div>';
      html += '<div style="overflow-x:auto"><table class="dt mtx" id="cbc-tab"><thead><tr><th>Jurisdicci\u00f3n</th>' + CAMPOS.map(function (k) { return '<th>' + k[1] + '</th>'; }).join('') + '<th></th></tr></thead><tbody>';
      html += c.jur.map(function (j, i) {
        return '<tr data-jur="' + esc(j.pais) + '" data-pais="' + esc(j.pais) + '"><td class="ro"><b>' + esc(j.pais) + '</b></td>' + CAMPOS.map(function (k) { var val = j[k[0]]; return '<td' + (vacio(val) ? ' class="cell-bad"' : '') + '><input class="in num" style="min-width:104px" data-on="change:cbcJ" data-i="' + i + '" data-f="' + k[0] + '" aria-label="' + esc(k[1] + ', ' + j.pais) + '" value="' + (vacio(val) ? '' : M.num(val, 0)) + '"' + dis + '></td>'; }).join('') +
          '<td class="ro">' + (cap ? '<button class="btn btn-sm btn-ghost" data-act="cbcQuitar" data-i="' + i + '" title="Quitar ' + esc(j.pais) + '">&times;</button>' : '') + '</td></tr>';
      }).join('') + '</tbody></table></div>';
      if (cap) {
        html += '<div style="display:flex;gap:8px;align-items:end;margin:8px 0 14px"><div class="fld" style="min-width:220px"><label for="cbc-nueva">Agregar jurisdicci\u00f3n</label><select class="in" id="cbc-nueva"><option value="">Elija\u2026</option>' + pa.map(function (p) { return '<option value="' + esc(p) + '">' + esc(p) + '</option>'; }).join('') + '</select></div><button class="btn btn-sm" id="cbc-agregar" data-act="cbcAdd">Agregar</button></div>';
      }
      html += '<div class="sec-h"><h5>Entidades por jurisdicci\u00f3n</h5><span class="sp"></span>' + (cap && c.jur.length ? '<button class="btn btn-sm" id="cbc-entidad" data-act="cbcEnt">' + I('plus') + 'Entidad</button>' : '') + '</div>';
      c.jur.forEach(function (j, ji) {
        entsDe(j).forEach(function (x, xi) {
          html += '<div class="obl-row" data-entidad="' + esc(x.nombre) + '" style="flex-wrap:wrap"><span class="k" style="width:auto;min-width:34px">' + esc(j.pais) + '</span><span><b>' + esc(x.nombre) + '</b> ' + esc(x.tin || '') + '</span><span class="src">' + esc((x.acts || []).map(function (a) { return ACTIV[a - 1]; }).join('; ')) + '</span><span class="sp"></span>' +
            (cap ? '<button class="btn btn-sm" data-act="cbcEnt" data-j="' + ji + '" data-x="' + xi + '">Editar</button> <button class="btn btn-sm btn-ghost" data-act="cbcEntQuitar" data-j="' + ji + '" data-x="' + xi + '" title="Quitar ' + esc(x.nombre) + '">&times;</button>' : '') + '</div>';
        });
      });
      html += '<div class="src-box">Una p\u00e9rdida se escribe con signo menos. Cero es un dato v\u00e1lido; vac\u00edo es un dato que falta.</div></div>';
    }
    /* Notificacion */
    var fal = notifFalta(c), di = !!e.alcance.DI, inc = notifIncoh(e);
    var nh = '<div class="muted" style="margin-bottom:6px">' + (di ? 'La entidad est\u00e1 obligada a la declaraci\u00f3n informativa: notifica en las <b>casillas 37 a 44 del formulario 120</b> (Res. 227, art. 1.6.4.5 y 1.6.4.6). Contenido exacto de cada casilla: [Verificar] contra el F120 vigente.' : 'La entidad no est\u00e1 obligada a la declaraci\u00f3n informativa: notifica con el formato por correo a <b>preciostransferencia@dian.gov.co</b> (par. 2 del 1.6.4.5, Res. 5744/2024).') + '</div>';
    nh += '<div style="display:grid;grid-template-columns:repeat(5,1fr);gap:8px">';
    nh += '<div class="fld"><label>Rol de quien presenta</label><select class="in" id="cbc-n-rol" data-on="change:cbcN" data-f="rol">' + [['matriz', 'Matriz'], ['sustituta', 'Sustituta'], ['otra', 'Otra entidad del grupo']].map(function (r) { return '<option value="' + r[0] + '"' + ((c.notif.rol || 'otra') === r[0] ? ' selected' : '') + '>' + r[1] + '</option>'; }).join('') + '</select></div>';
    [['ent', 'Entidad del grupo que presenta'], ['pais', 'Pa\u00eds'], ['tin', 'Identificaci\u00f3n fiscal'], ['fecha', 'Cierre del per\u00edodo']].forEach(function (x) { nh += '<div class="fld"><label>' + x[1] + '</label><input class="in" id="cbc-n-' + x[0] + '" data-on="change:cbcN" data-f="' + x[0] + '" value="' + esc(c.notif[x[0]] || '') + '"></div>'; });
    nh += '</div><div style="display:flex;gap:8px;margin-top:6px;align-items:center"><button class="btn btn-sm" id="cbc-f6" data-act="cbcF6">' + I('form') + (pres ? 'Usar los datos de esta entidad' : 'Traer del F6') + '</button>';
    nh += '<span class="sp"></span>' + pill(inc ? 't-rose' : fal.length ? 't-amber' : 't-green', inc ? 'No coincide' : fal.length ? 'Falta: ' + fal.join(', ') : 'Notificaci\u00f3n completa', 'cbc-n-est') + '</div>';
    if (inc) { nh += '<div class="note amber" id="cbc-n-inc" style="margin-top:6px">' + I('alert') + '<div>La notificaci\u00f3n no coincide con el rol de arriba: ' + esc(inc) + '. Corr\u00edjala antes de emitir.</div></div>'; }
    html += '<div class="sec" id="cbc-notif" style="margin-top:12px"><div class="sec-h">' + I('send') + '<h5>Notificaci\u00f3n del pa\u00eds por pa\u00eds</h5></div>' + nh + '</div>';
    return secHtml('cbc', 'globe', 'Informe pa\u00eds por pa\u00eds (CbC)', html, pill(pres ? 't-violet' : 't-slate', o.modo, 'cbc-modo'));
  }

  M.tMaestro = function (e) {
    if (M.ME.cara !== 'firma') { return '<div class="note">Esta pesta\u00f1a es de la firma.</div>'; }
    var html = '<div class="note blue">' + I('layers') + '<div>Obligaciones del grupo: el <b>informe maestro</b> (si hace informe local y pertenece a un grupo, DUR 1.2.2.1.2 par. 4) y el <b>pa\u00eds por pa\u00eds</b> (presentaci\u00f3n o notificaci\u00f3n, 260-5 num. 2).</div></div>';
    if (e.alcance.IM) { html += (M.camHtml ? M.camHtml(e) : '') + imHtml(e); } else { html += '<div class="note" id="im-na" style="margin-top:12px">' + I('minus') + '<div>Informe maestro: no aplica (' + esc(e.suj.obligaciones.IM.motivo) + ').</div></div>'; }
    if (e.alcance.CBC || e.grupoMultinacional) { html += cbcHtml(e); }
    else { html += '<div class="sec" id="cbc-sec" style="margin-top:12px"><div class="sec-h">' + I('globe') + '<h5>Pa\u00eds por pa\u00eds</h5><span class="pill t-slate" id="cbc-modo">No aplica</span></div><div class="note" id="cbc-motivo">' + I('minus') + '<div>' + esc(((e.suj.obligaciones.CBC || {}).motivo) || 'No pertenece a un grupo multinacional') + '</div></div></div>'; }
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
      c.moneda = 'COP';
      c.jur = [
        { pais: 'Colombia', ingNV: 1520000 * MM, ingV: 380000 * MM, uai: 210000 * MM, impPag: 68000 * MM, impCau: 73500 * MM, capital: 420000 * MM, utilAcum: 610000 * MM, empleados: 2140, activos: 980000 * MM, ents: [{ nombre: fd8, tin: propia(e8).tin, acts: [4, 5] }] },
        { pais: 'M\u00e9xico', ingNV: 770000 * MM, ingV: 95000 * MM, uai: 82000 * MM, impPag: 24000 * MM, impCau: 26500 * MM, capital: 170000 * MM, utilAcum: 230000 * MM, empleados: 1040, activos: 380000 * MM, ents: [{ nombre: 'Farma Demo M\u00e9xico S.A. de C.V.', tin: 'FDM-000-DEMO', acts: [5] }] },
        { pais: 'Per\u00fa', ingNV: 990000 * MM, ingV: 60000 * MM, uai: 82000 * MM, impPag: 24000 * MM, impCau: 24200 * MM, capital: 150000 * MM, utilAcum: 190000 * MM, empleados: 640, activos: 310000 * MM, ents: [{ nombre: 'Farma Demo Per\u00fa S.A.C.', tin: 'FDP-000-DEMO', acts: [5] }] },
        { pais: 'Espa\u00f1a', ingNV: 540000 * MM, ingV: 45000 * MM, uai: 38000 * MM, impPag: 9000 * MM, impCau: 9500 * MM, capital: 90000 * MM, utilAcum: 70000 * MM, empleados: 180, activos: 160000 * MM, ents: [{ nombre: 'Farma Demo Espa\u00f1a S.L.', tin: 'FDE-000-DEMO', acts: [6] }] }
      ];
      c.notif = { rol: 'matriz', ent: fd8, pais: 'Colombia', tin: propia(e8).tin, fecha: '2025-12-31' };
    }
    /* El informe maestro del 2024 de EMPRESA DEMO se present\u00f3 en ingl\u00e9s: la DIAN puede pedir su traducci\u00f3n */
    var e11 = M.enc('enc-11');
    if (e11 && !(e11.im && e11.im.idiomaSem)) { var i11 = imDe(e11); i11.idioma = 'en'; i11.idiomaSem = 1; }
  }
  seed();
  var rmOrig = M.resetMem; M.resetMem = function () { rmOrig(); seed(); };
})();
