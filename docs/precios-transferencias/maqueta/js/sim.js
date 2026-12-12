/* =====================================================================
   MAQUETA Precios de Transferencia - SIMULADOR DE CASOS DE USO
   Cada caso parte del estado base, mueve la interfaz real (cursor
   simulado, resaltado, clics y tecleo) y verifica el resultado esperado.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I, ACT = M.ACT;
  var MM = 1000000;

  /* ---------------- Primitivas que usan los pasos ---------------- */
  function $(s) { return typeof s === 'function' ? s() : document.querySelector(s); }
  function fire(el, type) { el.dispatchEvent(new Event(type, { bubbles: true })); }
  var X = M.SIMX = {
    reset: function (user, modo) {
      M.$$('.modal-bg').forEach(function (b) { if (b.id !== 'simdock') { b._onClose = null; b.remove(); } });
      M.F.bg = null; M.F.e = null; M.W = null; M.formReset(); M.F.sanc = { conducta: 'B1', dias: 12, reduccion: false }; M.F.simB = null; M.F.simC = null; M.F.docSel = null;
      M.resetMem(); M.MODO = modo || 'firma'; M.ME = M.user(user || 'u-ger');
      Object.keys(M.GRIDS).forEach(function (k) { var S = M.GRIDS[k].S; S.quick = {}; S.tree = null; S.kpi = null; S.search = ''; S.activeSaved = null; S.menu = null; S.groups = (M.GRIDS[k].cfg.groups || []).slice(); S.collapsed = {}; S.marks = {}; M.GRIDS[k].persist(); });
      if (M.sysReset) { M.sysReset(); } M.persist(); M.calGo(2026, 8); M.setModo(M.MODO); M.setUser(M.ME.id);
    },
    go: function (t) { M.showTab(t); },
    user: function (id) { M.setUser(id); },
    click: function (s) { var el = $(s); if (!el) { throw new Error('No encuentro ' + s); } el.click(); },
    set: function (s, v, ev) { var el = $(s); if (!el) { throw new Error('No encuentro ' + s); } if (el.type === 'checkbox') { el.checked = !!v; } else { el.value = v; } fire(el, ev || (el.tagName === 'SELECT' || el.type === 'checkbox' ? 'change' : 'change')); },
    type: function (s, v) { var el = $(s); el.value = v; fire(el, 'input'); },
    enc: function (id) { return M.enc(id); },
    open: function (id, tab) { M.openEnc(id, tab); },
    tab: function (t) { X.click('.f-tab[data-t="' + t + '"]'); },
    prompt: function (v) { var i = M.$('#pm-in'); i.value = v; M.$('#pm-ok').click(); },
    veraz: function () { var c = M.$('#ver-chk'); if (c) { c.checked = true; } X.click('#ver-ok'); },
    row: function (encId) { return M.$('#e-gridbox tr[data-id="' + encId + '"]'); }
  };

  /* ---------------- Casos (basados en el kit A01-H04 de la nota 17) ---------------- */
  var C = M.CASOS = [];
  function caso(o) { C.push(o); }

  caso({ id: 'A01', g: 'Alta y configuraci\u00f3n', t: 'Crear un encargo para un cliente nuevo', actor: 'u-ger', d: 'El gerente registra un cliente con NIT y DV, sus vinculados, cifras y operaciones; el sistema calcula las obligaciones y programa los flujos.', esperado: 'Encargo creado con DI, IL, IM y CbC (notifica) y 4 programaciones; DV err\u00f3neo bloqueado.',
    pasos: [
      ['Abrir el asistente Nuevo encargo', '[data-act="newEncargo"]', function () { X.click('#head-actions [data-act="newEncargo"]'); }],
      ['Escribir la raz\u00f3n social', '#wz-nombre', function () { X.set('#wz-nombre', 'NUEVA DEMO EXPORT S.A.S.'); }],
      ['Escribir el NIT 999000011: el DV se calcula solo', '#wz-nit', function () { X.type('#wz-nit', '999000011'); }],
      ['Digitar un DV equivocado (0) y pulsar Siguiente: se bloquea', '#wz-next', function () { X.set('#wz-dv', '0'); X.click('#wz-next'); }],
      ['Corregir el DV con el valor del m\u00f3dulo 11', '#wz-dv', function () { X.set('#wz-dv', String(L.dv('999000011'))); X.click('#wz-next'); }],
      ['Agregar un vinculado en Estados Unidos con Tax ID', '#wz-addvinc', function () { X.click('#wz-addvinc'); X.set('[data-on="change:wzV"][data-f="nombre"]', 'Nueva Demo Inc.'); X.set('[data-on="change:wzV"][data-f="taxId"]', 'US-77-1234'); }],
      ['Pasar a cifras del a\u00f1o', '#wz-next', function () { X.click('#wz-next'); }],
      ['Patrimonio $ 6.000 millones e ingresos $ 4.000 millones: se convierten a UVT', '#wz-uvt', function () { X.set('#wz-pat', String(6000 * MM)); X.set('#wz-ing', String(4000 * MM)); }],
      ['Siguiente y registrar compra de inventarios por $ 2.500 millones', '#wz-addop', function () { X.click('#wz-next'); X.click('#wz-addop'); X.set('[data-on="change:wzO"][data-f="monto"]', String(2500 * MM)); }],
      ['Ver las obligaciones calculadas con su fuente', '#wz-obl', function () { X.click('#wz-next'); }],
      ['Ver la programaci\u00f3n de flujos (d\u00edas antes y responsables)', '#wz-progs', function () { X.click('#wz-next'); }],
      ['Crear el encargo', '#wz-create', function () { X.click('#wz-create'); }]
    ],
    check: function () { var e = M.lastCreated; if (!e) { return [false, 'No se cre\u00f3']; } var ob = ['DI', 'IL', 'IM', 'CBC'].filter(function (k) { return e.alcance[k]; }).join(','), np = M.PROGS.filter(function (p) { return p.encId === e.id; }).length; return [ob === 'DI,IL,IM,CBC' && np === 4, e.codigo + ': ' + ob + ' \u00b7 ' + np + ' programaciones \u00b7 vence ' + M.fd(e.vence)]; } });

  caso({ id: 'A02', g: 'Alta y configuraci\u00f3n', t: 'Bloqueo por par\u00e1metros del a\u00f1o sin aprobar (RN-PT-01)', actor: 'u-ger', d: 'Se intenta crear un encargo del AG 2026 cuyos par\u00e1metros est\u00e1n en borrador.', esperado: 'El asistente se detiene en el paso 3 con el aviso RN-PT-01.',
    pasos: [
      ['Abrir el asistente', '[data-act="newEncargo"]', function () { X.click('#head-actions [data-act="newEncargo"]'); }],
      ['Elegir el cliente COMERCIAL EJEMPLO', '#wz-cli', function () { X.set('#wz-cli', 'cl-2'); }],
      ['Cambiar el a\u00f1o gravable a 2026 (borrador)', '#wz-ag', function () { X.set('#wz-ag', '2026'); }],
      ['Siguiente: vinculados', '#wz-next', function () { X.click('#wz-next'); X.click('#wz-addvinc'); X.set('[data-on="change:wzV"][data-f="taxId"]', 'US-45-0099'); X.click('#wz-next'); }],
      ['El paso 3 muestra el bloqueo', '#wz-block', null],
      ['Intentar seguir', '#wz-next', function () { X.click('#wz-next'); }]
    ],
    check: function () { return [!!M.W && M.W.step === 2 && !!M.$('#wz-block'), 'Paso actual: ' + (M.W ? M.W.step + 1 : '-') + ' \u00b7 bloqueo visible: ' + !!M.$('#wz-block')]; } });

  caso({ id: 'A03', g: 'Alta y configuraci\u00f3n', t: 'Aprobar par\u00e1metros AG 2026 con segregaci\u00f3n', actor: 'u-met', d: 'La responsable de metodolog\u00eda ajusta la UVT 2026 e intenta aprobar; solo el socio puede hacerlo.', esperado: 'Metodolog\u00eda no aprueba; la socia aprueba y el a\u00f1o queda Aprobado.',
    pasos: [
      ['Ir a Par\u00e1metros del a\u00f1o', '.mod-tab[data-t="params"]', function () { X.go('params'); }],
      ['Editar la UVT 2026', '[data-on="change:param"][data-ag="2026"][data-k="uvt"]', function () { X.set('[data-on="change:param"][data-ag="2026"][data-k="uvt"]', '52374'); }],
      ['Intentar aprobar como metodolog\u00eda: bloqueado', '#par-apr-2026', function () { X.click('#par-apr-2026'); }],
      ['Entrar como la socia (T-SOC)', '#top-user', function () { X.user('u-soc'); X.go('params'); }],
      ['Aprobar los par\u00e1metros', '#par-apr-2026', function () { X.click('#par-apr-2026'); }]
    ],
    check: function () { return [M.PARAMS[2026].estado === 'Aprobado', 'AG 2026: ' + M.PARAMS[2026].estado + ' por ' + M.PARAMS[2026].aprobadoPor]; } });

  caso({ id: 'A04', g: 'Alta y configuraci\u00f3n', t: 'Autogesti\u00f3n: la empresa se gestiona a s\u00ed misma', actor: 'u-ger', d: 'Se cambia del modo firma (varios clientes) al modo empresa: solo se ven las entidades propias.', esperado: 'En autogesti\u00f3n la grilla muestra 3 encargos (EMPRESA DEMO y dos entidades del grupo).',
    pasos: [
      ['Modo firma: la grilla muestra todos los clientes', '#e-gridbox', null],
      ['Cambiar a Mi empresa \u00b7 autogesti\u00f3n', '#mode-propia', function () { X.click('#mode-propia'); }],
      ['Ver las entidades del grupo', '.mod-tab[data-t="clientes"]', function () { X.go('clientes'); }],
      ['Volver a encargos', '.mod-tab[data-t="encargos"]', function () { X.go('encargos'); }]
    ],
    check: function () { var n = M.GRIDS.enc.rows().length; return [M.MODO === 'propia' && n === 3, 'Modo ' + M.MODO + ' \u00b7 ' + n + ' encargos visibles']; } });

  caso({ id: 'A05', g: 'Grilla', t: 'Todo el poder de la grilla: filtro guardado, agrupar, ordenar y marcar', actor: 'u-soc', d: 'La socia aplica el filtro guardado "Rojos y amarillos", agrupa por etapa y marca una fila.', esperado: 'Quedan solo los encargos en rojo o amarillo agrupados por etapa; la fila marcada conserva su color.',
    pasos: [
      ['Abrir el men\u00fa de filtros guardados', '#e-bar1 [data-k="saved"]', function () { X.click('#e-bar1 [data-k="saved"]'); }],
      ['Aplicar "Rojos y amarillos" (condici\u00f3n O)', '[data-act="applySaved"][data-id="sv-1"]', function () { X.click('[data-act="applySaved"][data-id="sv-1"]'); }],
      ['Agrupar por etapa', '#e-bar2 [data-k="group"]', function () { M.GRIDS.enc.setGroups(['etapa']); }],
      ['Marcar en rojo la fila de SERVICIOS PRUEBA', function () { return X.row('enc-4'); }, function () { M.GRIDS.enc.S.marks['enc-4'] = '#E11D48'; M.GRIDS.enc.render(); }],
      ['Ver el conteo y subtotales del grupo', '#e-gcount', null]
    ],
    check: function () { var r = M.GRIDS.enc.rows(); var ok = r.length > 0 && r.every(function (e) { return e.sem.c !== 'verde'; }); return [ok && M.GRIDS.enc.S.groups[0] === 'etapa', r.length + ' encargos (' + r.map(function (e) { return e.codigo + ' ' + e.sem.c; }).join(', ') + ')']; } });

  caso({ id: 'B01', g: 'Sujeci\u00f3n y obligaciones', t: 'Una empresa peque\u00f1a con operaci\u00f3n JNC queda obligada a declarar', actor: 'u-met', d: 'AGRO FICTICIO no supera topes. Se cambia el pa\u00eds del vinculado a Bahamas (lista JNC).', esperado: 'Pasa a estar obligada a DI por ET 260-7, aunque no supere 100.000 / 61.000 UVT.',
    pasos: [
      ['Abrir el encargo de AGRO FICTICIO', function () { return X.row('enc-5'); }, function () { X.open('enc-5', 'resumen'); }],
      ['Ver que hoy no tiene obligaciones', '#obl-grid', null],
      ['Ir a Vinculados', '.f-tab[data-t="vinculados"]', function () { X.tab('vinculados'); }],
      ['Cambiar el pa\u00eds a Bahamas', '[data-on="change:vinc"][data-f="pais"]', function () { X.set('[data-on="change:vinc"][data-f="pais"]', 'Bahamas'); }],
      ['Volver al resumen: DI obligatoria por JNC', '#obl-grid', function () { X.tab('resumen'); }]
    ],
    check: function () { var e = M.enc('enc-5'); return [e.alcance.DI === true, 'DI: ' + e.alcance.DI + ' \u00b7 ' + e.suj.obligaciones.DI.motivo]; } });

  caso({ id: 'B02', g: 'Sujeci\u00f3n y obligaciones', t: 'El pr\u00e9stamo se mide por el principal, no por los intereses', actor: 'u-doc', d: 'EMPRESA DEMO paga intereses por $ 95 millones sobre un principal de $ 1.800 millones (36.145 UVT). Se corrige el principal a $ 2.500 millones.', esperado: 'El tipo 42 pasa de "Solo se declara" a "Documenta en IL" (50.202 UVT > 45.000).',
    pasos: [
      ['Abrir EMPRESA DEMO \u00b7 Resumen', '#obl-grid', function () { X.open('enc-1', 'resumen'); }],
      ['Ir a la matriz de operaciones', '.f-tab[data-t="matriz"]', function () { X.tab('matriz'); }],
      ['Cambiar el principal del pr\u00e9stamo a $ 2.500 millones', '[data-on="change:op"][data-f="principal"]', function () { X.set('[data-on="change:op"][data-f="principal"]', String(2500 * MM)); }],
      ['Ver la sujeci\u00f3n por tipo en el resumen', '.f-tab[data-t="resumen"]', function () { X.tab('resumen'); }]
    ],
    check: function () { var t = M.enc('enc-1').suj.tipos.filter(function (x) { return x.tipo === '42'; })[0]; return [!!t && t.documenta, 'Tipo 42: ' + M.num(t.uvt) + ' UVT \u00b7 ' + (t.documenta ? 'documenta' : 'solo declara')]; } });

  caso({ id: 'B03', g: 'Sujeci\u00f3n y obligaciones', t: 'Vencimiento por \u00faltimo d\u00edgito del NIT', actor: 'u-ger', d: 'El calendario calcula el d\u00eda h\u00e1bil de septiembre de 2026 seg\u00fan el \u00faltimo d\u00edgito (1 = 7.\u00ba h\u00e1bil ... 0 = 16.\u00ba).', esperado: 'NIT terminado en 4 vence el 14/09/2026; en 1 el 09/09/2026; en 0 el 22/09/2026; CbC el 15/12/2026.',
    pasos: [
      ['Abrir el calendario', '.mod-tab[data-t="plan"]', function () { X.go('plan'); M.calGo(2026, 8); }],
      ['Ver la tabla de plazos por d\u00edgito', '#tab-plan .sec', null],
      ['Saltar a diciembre: pa\u00eds por pa\u00eds', '#tab-plan .cal', function () { M.calGo(2026, 11); }]
    ],
    check: function () { var a = M.fd(L.vencimiento('999000004', 2025).fecha), b = M.fd(L.vencimiento('999000001', 2025).fecha), c = M.fd(L.vencimiento('999000010', 2025).fecha), d = M.fd(L.vencimientoCbc(2025).fecha); return [a === '14/09/2026' && b === '09/09/2026' && c === '22/09/2026' && d === '15/12/2026', 'd\u00edgito 4: ' + a + ' \u00b7 1: ' + b + ' \u00b7 0: ' + c + ' \u00b7 CbC: ' + d]; } });

  caso({ id: 'B04', g: 'Sujeci\u00f3n y obligaciones', t: 'Matriz colombiana grande: presenta el informe pa\u00eds por pa\u00eds', actor: 'u-met', d: 'FARMA DEMOSTRATIVA es matriz colombiana con ingresos consolidados de $ 4,4 billones (> 81.000.000 UVT).', esperado: 'CbC en modo Presenta (no solo notifica) e IM obligatorio.',
    pasos: [
      ['Abrir FARMA DEMOSTRATIVA', function () { return X.row('enc-8'); }, function () { X.open('enc-8', 'resumen'); }],
      ['Leer la tarjeta CbC y su fuente', '.oblcard[data-obl="CBC"]', null]
    ],
    check: function () { var o = M.enc('enc-8').suj.obligaciones; return [o.CBC.modo === 'Presenta' && o.IM.aplica, 'CbC: ' + o.CBC.modo + ' \u00b7 IM: ' + o.IM.aplica]; } });

  caso({ id: 'C01', g: 'Formularios del cliente', t: 'El cliente diligencia F1 y lo env\u00eda', actor: 'c-adm', d: 'Mario (cliente) entra a su portal, abre F1, digita un DV equivocado, lo corrige, adjunta el organigrama y env\u00eda.', esperado: 'F1 queda Enviado con la declaraci\u00f3n de veracidad; el organigrama recibe RI-nn y huella; el DV err\u00f3neo se se\u00f1al\u00f3 en vivo.',
    pasos: [
      ['El cliente ve su portal "Le faltan..."', '#tab-portal .portal-hero', null],
      ['Abrir F1', '#tab-portal [data-form="F1"]', function () { X.click('#tab-portal [data-form="F1"]'); }],
      ['Digitar DV 9 (incorrecto)', '[data-fk="dv"]', function () { X.type('[data-k="dv"]', '9'); }],
      ['Corregir el DV', '[data-fk="dv"]', function () { X.type('[data-k="dv"]', String(L.dv('999000001'))); }],
      ['Adjuntar el organigrama (simulado)', '[data-fk="organigrama"]', function () { X.click('[data-act="fileUp"][data-k="organigrama"]'); }],
      ['Enviar a la firma', '[data-act="formSubmit"]', function () { X.click('[data-act="formSubmit"]'); }],
      ['Marcar la declaraci\u00f3n de veracidad y confirmar', '#ver-lbl', function () { X.veraz(); }]
    ],
    check: function () { var f = M.enc('enc-1').forms.F1; return [f.estado === 'Enviado', 'F1: ' + f.estado]; } });

  caso({ id: 'C02', g: 'Formularios del cliente', t: 'La firma devuelve F2 con observaci\u00f3n', actor: 'u-ger', d: 'El gerente revisa F2 enviado y lo devuelve; el cliente ve la observaci\u00f3n en su portal.', esperado: 'F2 Devuelto con la observaci\u00f3n visible para el cliente.',
    pasos: [
      ['Abrir EMPRESA DEMO \u00b7 Formularios', '.f-tab[data-t="formularios"]', function () { X.open('enc-1', 'formularios'); }],
      ['Abrir F2 (Enviado)', '[data-form="F2"]', function () { X.click('[data-form="F2"]'); }],
      ['Devolver con observaci\u00f3n', '[data-act="formDevolver"]', function () { X.click('[data-act="formDevolver"]'); }],
      ['Escribir la observaci\u00f3n y guardar', '#pm-in', function () { X.prompt('Falta el contrato del pr\u00e9stamo con Grupo Demo Holdings'); }],
      ['Entrar como el cliente y ver su portal', '#tab-portal [data-form="F2"]', function () { X.user('c-adm'); }]
    ],
    check: function () { var f = M.enc('enc-1').forms.F2; return [f.estado === 'Devuelto' && f.obs.length === 1, 'F2: ' + f.estado + ' \u00b7 ' + f.obs.join(' ')]; } });

  caso({ id: 'C03', g: 'Formularios del cliente', t: 'Tasa del pr\u00e9stamo con error de escala x1.000 (RN-PT-51)', actor: 'c-adm', d: 'Con F2 devuelto, el cliente escribe la tasa 6800 (quiso decir 6,8 %).', esperado: 'El campo se marca en rojo y no deja enviar; con 6,8 se env\u00eda.',
    pre: function () { var f = M.enc('enc-1').forms.F2; f.estado = 'Devuelto'; f.obs = ['Revise la tasa del pr\u00e9stamo']; M.persist(); M.setUser('c-adm'); },
    pasos: [
      ['Abrir F2 devuelto', '#tab-portal [data-form="F2"]', function () { X.click('#tab-portal [data-form="F2"]'); }],
      ['La matriz y los contratos ya est\u00e1n en el expediente (RI-nn y huella)', '[data-file="matrizXls"]', null],
      ['Escribir la tasa 6800', '[data-fk="tasaRef"]', function () { X.type('[data-k="tasaRef"]', '6800'); }],
      ['Intentar enviar: bloqueado', '[data-act="formSubmit"]', function () { X.click('[data-act="formSubmit"]'); }],
      ['Corregir a 6,8 y enviar', '[data-fk="tasaRef"]', function () { X.type('[data-k="tasaRef"]', '6,8'); X.click('[data-act="formSubmit"]'); }],
      ['Confirmar con la declaraci\u00f3n de veracidad', '#ver-lbl', function () { X.veraz(); }]
    ],
    check: function () { var f = M.enc('enc-1').forms.F2; return [f.estado === 'Enviado' && f.datos.tasaRef === '6,8', 'F2: ' + f.estado + ' \u00b7 tasa ' + f.datos.tasaRef]; } });

  caso({ id: 'C04', g: 'Formularios del cliente', t: 'La firma acepta los 4 formularios: pasa la compuerta C-ARR', actor: 'u-ger', d: 'El cliente envi\u00f3 todo; el gerente acepta F1 a F4.', esperado: 'Con los 4 aceptados el encargo pasa a Validaci\u00f3n (C-ARR); la socia aprueba la compuerta y pasa a An\u00e1lisis.',
    pre: function () { var e = M.enc('enc-1'); ['F1', 'F2', 'F3', 'F4'].forEach(function (k) { M.fillForm(e, k); e.forms[k].estado = 'Enviado'; }); M.persist(); },
    pasos: [
      ['Abrir EMPRESA DEMO \u00b7 Formularios', '.f-tab[data-t="formularios"]', function () { X.open('enc-1', 'formularios'); }],
      ['Aceptar F1', '[data-form="F1"]', function () { X.click('[data-form="F1"]'); X.click('[data-act="formAceptar"]'); }],
      ['Aceptar F2', '[data-form="F2"]', function () { X.click('[data-form="F2"]'); X.click('[data-act="formAceptar"]'); }],
      ['Aceptar F3', '[data-form="F3"]', function () { X.click('[data-form="F3"]'); X.click('[data-act="formAceptar"]'); }],
      ['Aceptar F4 y ver la compuerta', '[data-gate="C-ARR"]', function () { X.click('[data-form="F4"]'); X.click('[data-act="formAceptar"]'); M.F.simB = M.enc('enc-1').etapa; }],
      ['La socia aprueba C-ARR', '#f-arr', function () { X.user('u-soc'); X.open('enc-1', 'resumen'); X.click('#f-arr'); }]
    ],
    check: function () { var e = M.enc('enc-1'); return [M.F.simB === M.COLUMNAS[2] && M.gate(e, 'C-ARR').ok && e.etapa === M.COLUMNAS[3], 'C-ARR ' + (M.gate(e, 'C-ARR').ok ? 'OK' : 'NO') + ' \u00b7 etapa ' + e.etapa]; } });

  caso({ id: 'C05', g: 'Formularios del cliente', t: 'Invitado externo sin vencimiento no se crea (RN-PT-98)', actor: 'u-ger', d: 'Se invita a un auditor externo a ver los formularios.', esperado: 'Sin fecha de vencimiento se bloquea; con fecha se env\u00eda la invitaci\u00f3n (simulada).',
    pasos: [
      ['Abrir EMPRESA DEMO \u00b7 Formularios', '.f-tab[data-t="formularios"]', function () { X.open('enc-1', 'formularios'); }],
      ['Invitar colaborador externo', '[data-act="invitarExterno"]', function () { X.click('[data-act="invitarExterno"]'); }],
      ['Guardar sin fecha: bloqueado', '#inv-save', function () { X.click('#inv-save'); }],
      ['Poner vencimiento 30/09/2026 y guardar', '#inv-vence', function () { M.$('#inv-vence').value = '2026-09-30'; X.click('#inv-save'); }]
    ],
    check: function () { var b = M.enc('enc-1').bitacora[0].t; return [/Invitado externo/.test(b), b]; } });

  caso({ id: 'D01', g: 'Matriz de operaciones', t: 'Importar Excel con tasa x1.000 y corregirla', actor: 'u-doc', d: 'Se importa la matriz desde Excel; trae un pr\u00e9stamo con tasa 720 %.', esperado: 'Aparece la alerta RN-PT-51 en la celda de tasa; corregida a 7,2 desaparece.',
    pasos: [
      ['Abrir EMPRESA DEMO \u00b7 Matriz', '.f-tab[data-t="matriz"]', function () { X.open('enc-1', 'matriz'); }],
      ['Importar Excel (simulado)', '[data-act="importMatriz"]', function () { X.click('[data-act="importMatriz"]'); }],
      ['Ver la validaci\u00f3n RN-PT-51', '#mtx-val', null],
      ['Corregir la tasa a 7,2', function () { var a = M.$$('[data-on="change:op"][data-f="tasa"]'); return a[a.length - 1]; }, function () { var a = M.$$('[data-on="change:op"][data-f="tasa"]'); var el = a[a.length - 1]; el.value = '7,2'; fire(el, 'change'); }]
    ],
    check: function () { var v = L.validarMatriz(M.enc('enc-1')).filter(function (x) { return x.cod === 'RN-PT-51'; }); return [v.length === 0, v.length ? 'Persiste RN-PT-51' : 'Sin alertas de escala']; } });

  caso({ id: 'D02', g: 'Matriz de operaciones', t: 'Vinculado sin Tax ID bloquea el paquete 1125', actor: 'u-doc', d: 'Demo Envases M\u00e9xico no tiene Tax ID: es error A de la matriz.', esperado: 'El paquete 1125 no se genera; con el Tax ID se genera (simulado).',
    pasos: [
      ['Abrir EMPRESA DEMO \u00b7 Matriz', '#mtx-val', function () { X.open('enc-1', 'matriz'); }],
      ['Intentar generar el paquete 1125', '[data-act="fPaquete"]', function () { X.click('[data-act="fPaquete"]'); }],
      ['Ir a Vinculados y escribir el Tax ID', '.f-tab[data-t="vinculados"]', function () { X.tab('vinculados'); var el = M.$$('[data-on="change:vinc"][data-f="taxId"]').filter(function (x) { return !x.value; })[0]; el.value = 'MX-DEM-990101'; fire(el, 'change'); }],
      ['Generar el paquete 1125', '[data-act="fPaquete"]', function () { X.click('[data-act="fPaquete"]'); }]
    ],
    check: function () { var b = M.enc('enc-1').bitacora[0].t; return [/Paquete 1125 generado/.test(b), b]; } });

  caso({ id: 'E01', g: 'An\u00e1lisis econ\u00f3mico', t: 'Rango intercuartil literal y ajuste a la mediana', actor: 'u-doc', d: '10 comparables aceptados (uno rechazado). La parte analizada obtuvo 3,00 %.', esperado: 'Q1 4,30 \u00b7 mediana 7,15 \u00b7 Q3 9,45; fuera del rango: ajuste a la mediana (casilla 86).',
    pasos: [
      ['Abrir EMPRESA DEMO \u00b7 An\u00e1lisis econ\u00f3mico', '.f-tab[data-t="analisis"]', function () { X.open('enc-1', 'analisis'); }],
      ['Ver el rango con los pasos del DUR', '#rango', null],
      ['Ver el ajuste calculado', '#ajuste', null]
    ],
    check: function () { var r = L.rango(M.enc('enc-1').comparables.filter(function (c) { return c.estado === 'Aceptado'; }).map(function (c) { return c.valor; })); return [Math.abs(r.q1 - 4.3) < 1e-9 && Math.abs(r.med - 7.15) < 1e-9 && Math.abs(r.q3 - 9.45) < 1e-9 && !!M.$('#ajuste'), 'Q1 ' + M.num(r.q1, 2) + ' \u00b7 Med ' + M.num(r.med, 2) + ' \u00b7 Q3 ' + M.num(r.q3, 2)]; } });

  caso({ id: 'E02', g: 'An\u00e1lisis econ\u00f3mico', t: 'Rechazar un comparable con motivo recalcula el rango', actor: 'u-doc', d: 'Se rechaza "Comparable Diez Inc." (14,00 %) por funciones distintas.', esperado: 'Con 9 valores la mediana pasa a 6,80 y el motivo queda en la bit\u00e1cora.',
    pasos: [
      ['Abrir el an\u00e1lisis econ\u00f3mico', '.f-tab[data-t="analisis"]', function () { X.open('enc-1', 'analisis'); }],
      ['Rechazar Comparable Diez Inc.', '[data-act="toggleComp"][data-id="cp-9"]', function () { X.click('[data-act="toggleComp"][data-id="cp-9"]'); }],
      ['Escribir el motivo', '#pm-in', function () { X.prompt('Funciones distintas: distribuidor sin inventario'); }]
    ],
    check: function () { var r = L.rango(M.enc('enc-1').comparables.filter(function (c) { return c.estado === 'Aceptado'; }).map(function (c) { return c.valor; })); return [r.n === 9 && Math.abs(r.med - 6.8) < 1e-9, r.n + ' comparables \u00b7 mediana ' + M.num(r.med, 2)]; } });

  caso({ id: 'E03', g: 'An\u00e1lisis econ\u00f3mico', t: 'Compuerta C-EXT: justificaci\u00f3n del m\u00e9todo y fuente de comparables', actor: 'u-doc', d: 'INDUSTRIAS MUESTRA tiene comparables pero falta justificar el m\u00e9todo (RN-PT-61).', esperado: 'Con la justificaci\u00f3n C-EXT pasa; un comparable sin fuente la vuelve a bloquear (RN-PT-65).',
    pasos: [
      ['Abrir INDUSTRIAS MUESTRA \u00b7 An\u00e1lisis', '[data-gate="C-EXT"]', function () { X.open('enc-3', 'analisis'); }],
      ['Escribir la justificaci\u00f3n con los 4 criterios', '#just', function () { X.set('#just', 'TU con MCG: hechos y circunstancias (fabricante de riesgo limitado), informacion disponible de comparables, comparabilidad funcional y ajustes confiables.'); }],
      ['Descartar los dem\u00e1s m\u00e9todos (motivos tipo) y guardar el F-C3', '#fc3-save', function () { X.click('#fc3-sug'); X.click('#fc3-save'); }],
      ['C-EXT en verde', '[data-gate="C-EXT"]', null],
      ['Agregar un comparable sin fuente', '[data-act="addComp"]', function () { X.click('[data-act="addComp"]'); }]
    ],
    check: function () { var g = M.gate(M.enc('enc-3'), 'C-EXT'); return [!g.ok && /RN-PT-65/.test(g.motivo), 'C-EXT: ' + g.motivo]; } });

  caso({ id: 'F01', g: 'Programador y tablero', t: 'El worker dispara los flujos al llegar la fecha', actor: 'u-ger', d: 'Se adelanta el reloj simulado 10 d\u00edas: las programaciones de DI que vencen en septiembre se disparan 60 d\u00edas antes.', esperado: 'Se crean tareas nuevas en el tablero y las programaciones pasan a Disparada.',
    pasos: [
      ['Ir al programador', '.mod-tab[data-t="prog"]', function () { X.go('prog'); }],
      ['Ver las que esperan disparo', '#p-kpis', function () { M.GRIDS.prg.S.kpi = 'prog'; M.GRIDS.prg.render(); }],
      ['Adelantar el reloj 10 d\u00edas (worker diario)', '.hoy-chip', function () { M.F.simDisp = M.avanzarDias(10); }],
      ['Ver las tarjetas nuevas en el tablero', '#kb', function () { X.go('tablero'); }]
    ],
    check: function () { var d = M.F.simDisp || []; return [d.length > 0 && d.every(function (p) { return p.estado === 'Disparada' && p.tareaId; }), d.length + ' flujo(s) disparado(s): ' + d.map(function (p) { return p.flujo + ' ' + M.enc(p.encId).codigo; }).join(', ')]; } });

  caso({ id: 'F02', g: 'Programador y tablero', t: 'Cambiar los d\u00edas antes, pausar y disparar ahora', actor: 'u-ger', d: 'La programaci\u00f3n CbC de EMPRESA DEMO dispara 30 d\u00edas antes; se cambia a 150 y se dispara manualmente.', esperado: 'Nueva fecha de disparo; al disparar se crea la tarea CbC.',
    pasos: [
      ['Abrir la programaci\u00f3n CbC de EMPRESA DEMO', '#tab-prog', function () { X.go('prog'); M.ACT.openProg({ getAttribute: function () { return 'pg-enc-1-CBC'; } }); }],
      ['Cambiar a 150 d\u00edas antes y guardar', '#pg-dias', function () { M.$('#pg-dias').value = '150'; X.click('[data-act="saveProg"]'); }],
      ['Disparar ahora desde el men\u00fa contextual', function () { return M.$('#p-gridbox tr[data-id="pg-enc-1-CBC"]'); }, function () { M.ACT.dispararProg({ getAttribute: function () { return 'pg-enc-1-CBC'; } }); }]
    ],
    check: function () { var p = M.PROGS.filter(function (x) { return x.id === 'pg-enc-1-CBC'; })[0]; return [p.diasAntes === 150 && p.estado === 'Disparada', 'D\u00edas antes ' + p.diasAntes + ' \u00b7 ' + p.estado + ' \u00b7 tarea ' + (p.tareaId ? M.tarea(p.tareaId).codigo : '-')]; } });

  caso({ id: 'F03', g: 'Programador y tablero', t: 'El tablero bloquea avanzar sin compuerta', actor: 'u-ger', d: 'Se intenta arrastrar la tarea IL de EMPRESA DEMO de "Insumos del cliente" a "An\u00e1lisis" sin que el cliente haya enviado todo.', esperado: 'Movimiento rechazado con el motivo (RN-PT-40 / C-ARR) y registrado en la bit\u00e1cora.',
    pasos: [
      ['Ir al tablero de tareas', '#kb', function () { X.go('tablero'); }],
      ['Arrastrar la tarjeta IL de EMPRESA DEMO a An\u00e1lisis', function () { var t = M.TAREAS.filter(function (x) { return x.encId === 'enc-1' && x.obl === 'IL'; })[0]; return M.$('[data-tid="' + t.id + '"]'); }, function () { var t = M.TAREAS.filter(function (x) { return x.encId === 'enc-1' && x.obl === 'IL'; })[0]; M.moverTarea(t, 3); M.refreshAll(); }]
    ],
    check: function () { var t = M.TAREAS.filter(function (x) { return x.encId === 'enc-1' && x.obl === 'IL'; })[0], b = M.enc('enc-1').bitacora[0].t; return [M.colDe(t) === 1 && /bloqueado/.test(b), 'Columna ' + M.COLUMNAS[M.colDe(t)] + ' \u00b7 ' + b]; } });

  caso({ id: 'F04', g: 'Programador y tablero', t: 'El flujo crea la tarea en el tablero del sistema y se abre con su flujo', actor: 'u-ger', d: 'Se dispara la programaci\u00f3n CbC de EMPRESA DEMO. La tarea cae en el tablero del sistema (Administrar actividades) y se abre en el modal de tarea con el diagrama BPMN y sus formularios vinculados.', esperado: 'Tarjeta nueva en el tablero PRY-0071; la tarea muestra el flujo FLW-PT-CBC con la etapa actual y el formulario F1 (FORX-201) del constructor.',
    pasos: [
      ['Disparar la programaci\u00f3n CbC de EMPRESA DEMO', '#tab-prog', function () { X.go('prog'); M.ACT.dispararProg({ getAttribute: function () { return 'pg-enc-1-CBC'; } }); }],
      ['Ver la tarjeta nueva en el tablero del sistema', function () { var p = M.PROGS.filter(function (x) { return x.id === 'pg-enc-1-CBC'; })[0]; return M.$('#kb [data-tid="' + p.tareaId + '"]'); }, function () { X.go('tablero'); }],
      ['Abrir la tarea: diagrama del flujo con la etapa actual', '#sys-tm', function () { var p = M.PROGS.filter(function (x) { return x.id === 'pg-enc-1-CBC'; })[0]; M.openTarea(p.tareaId); }],
      ['Pesta\u00f1a Aplicaciones: formularios vinculados del constructor', '.sys-fcards', function () { X.click('[data-act="tmTab"][data-t="app"]'); }]
    ],
    check: function () { var p = M.PROGS.filter(function (x) { return x.id === 'pg-enc-1-CBC'; })[0], t = p.tareaId && M.tarea(p.tareaId), fc = M.$('#sys-tm .sys-fcards'); return [!!t && !!fc && /FORX-201/.test(fc.textContent), (t ? t.codigo + ' en ' + M.TABLERO.codigo : 'sin tarea') + ' \u00b7 formularios vinculados: ' + M.$$('#sys-tm .sys-fcard small').map(function (x) { return x.textContent; }).join(', ')]; } });

  caso({ id: 'F05', g: 'Programador y tablero', t: 'El avance de la tarea respeta la compuerta del flujo', actor: 'u-ger', d: 'Desde el modal de la tarea IL de EMPRESA DEMO se intenta poner el Avance en "An\u00e1lisis" sin que el cliente haya enviado todo.', esperado: 'El sistema rechaza el cambio con el motivo de la compuerta (RN-PT-40 / C-ARR), la tarjeta no se mueve y queda en la bit\u00e1cora.',
    pasos: [
      ['Abrir la tarea IL de EMPRESA DEMO', '#sys-tm', function () { X.go('tablero'); var t = M.TAREAS.filter(function (x) { return x.encId === 'enc-1' && x.obl === 'IL'; })[0]; M.openTarea(t.id); }],
      ['Cambiar el Avance a An\u00e1lisis', '#tm-col', function () { X.set('#tm-col', '3', 'change'); }]
    ],
    check: function () { var t = M.TAREAS.filter(function (x) { return x.encId === 'enc-1' && x.obl === 'IL'; })[0], b = M.enc('enc-1').bitacora[0].t; return [M.colDe(t) === 1 && /bloqueado/.test(b), 'Columna ' + M.COLUMNAS[M.colDe(t)] + ' \u00b7 ' + b]; } });

  caso({ id: 'F06', g: 'Programador y tablero', t: 'Dise\u00f1ador de flujos: la compuerta C-ARR sale por Aprobado o Devuelto', actor: 'u-ger', d: 'Se abre el flujo FLW-PT-IL en el dise\u00f1ador BPMN del sistema (m\u00f3dulo 000291) y se toca el nodo de la compuerta C-ARR.', esperado: 'El panel Detalle de actividad muestra tipo Aprobaci\u00f3n (gateway), cargo T-SOC y las dos reglas de salida: Aprobado hacia el an\u00e1lisis y Devuelto hacia Solicitar insumos.',
    pasos: [
      ['Ir a Flujos del proceso', '#fl-list', function () { X.go('flujos'); }],
      ['Abrir FLW-PT-IL en el dise\u00f1ador', '#fl-des', function () { X.click('#fl-list [data-f="FLW-PT-IL"]'); }],
      ['Tocar la compuerta C-ARR', '#fl-side', function () { M.ACT.flNodo({ getAttribute: function (a) { return a === 'data-f' ? 'FLW-PT-IL' : '1'; } }); }]
    ],
    check: function () { var s = M.$('#fl-side'), tx = s ? s.textContent : ''; return [/Aprobado/.test(tx) && /Devuelto/.test(tx) && /T-SOC/.test(tx), s ? 'Nodo: ' + M.$('#fl-side h4').textContent + ' \u00b7 salidas Aprobado / Devuelto' : 'sin panel']; } });

  caso({ id: 'F07', g: 'Programador y tablero', t: 'Constructor de formularios: el F2 trae la regla de la tasa', actor: 'u-ger', d: 'Se abre el F2 en el constructor de formularios del sistema (motor EAV, m\u00f3dulo 000131) y se revisan las reglas del campo de la tasa del pr\u00e9stamo.', esperado: 'El campo es condicional (visible si hay pr\u00e9stamos) y valida el rango de la tasa (RN-PT-51).',
    pasos: [
      ['Ir a Formularios', '#fx-list', function () { X.go('formularios'); }],
      ['Abrir F2 en el constructor', '#fx-des', function () { X.click('#fx-list [data-k="F2"]'); }],
      ['Seleccionar el campo Tasa pactada', '.sys-fx-f.on', function () { X.click('.sys-paper [data-k="tasaRef"]'); }],
      ['Ver la pesta\u00f1a Reglas', '#fx-side', function () { X.click('[data-act="fbTab"][data-t="reg"]'); }]
    ],
    check: function () { var tx = (M.$('#fx-side') || {}).textContent || ''; return [/Visible si/.test(tx) && /RN-PT-51/.test(tx), 'Tasa pactada: visible si hay pr\u00e9stamos con vinculados \u00b7 validaci\u00f3n RN-PT-51 (alerta si es mayor que 100 o menor que 0,001)']; } });

  caso({ id: 'G01', g: 'Calidad y emisi\u00f3n', t: 'Hallazgo sin RI-nn no se guarda; con RI pone el sem\u00e1foro en rojo', actor: 'u-qa', d: 'La revisora de calidad registra un hallazgo A sobre INDUSTRIAS MUESTRA.', esperado: 'Sin RI-nn se rechaza (RN-PT-91); con RI-07 se guarda y el sem\u00e1foro pasa a rojo (RN-PT-92).',
    pasos: [
      ['Abrir INDUSTRIAS MUESTRA', '#f-side', function () { X.open('enc-3', 'resumen'); }],
      ['Nuevo hallazgo', '[data-act="newHallazgo"]', function () { X.click('[data-act="newHallazgo"]'); }],
      ['Escribir la descripci\u00f3n sin RI y guardar: rechazado', '#hz-save', function () { M.$('#hz-txt').value = 'Metodo del IL distinto al declarado en la DI'; X.click('#hz-save'); }],
      ['Elegir el tipo AL-DI y la evidencia RI-07, y guardar', '#hz-ri', function () { M.$('#hz-tipo').value = 'AL-DI'; M.$('#hz-ri').value = 'RI-07'; X.click('#hz-save'); }]
    ],
    check: function () { var e = M.enc('enc-3'); return [e.sem.c === 'rojo' && e.hallazgos.some(function (x) { return x.ri === 'RI-07'; }), 'Sem\u00e1foro ' + e.sem.c + ' \u00b7 ' + e.hallazgos.length + ' hallazgos']; } });

  caso({ id: 'G02', g: 'Calidad y emisi\u00f3n', t: 'C-EMI: solo el socio aprueba y nunca con hallazgo A abierto', actor: 'u-doc', d: 'SERVICIOS PRUEBA tiene un hallazgo A abierto. El documentador intenta aprobar; luego la socia.', esperado: 'Documentador rechazado; socia bloqueada por el hallazgo; Diego corrige la DI y verifica (Candidato); Calidad cierra con evidencia; con el F-C3 guardado la socia aprueba.',
    pasos: [
      ['Abrir SERVICIOS PRUEBA como documentador', '#f-side', function () { X.open('enc-4', 'resumen'); }],
      ['Intentar aprobar la emisi\u00f3n', '[data-act="fAprobar"]', function () { X.click('[data-act="fAprobar"]'); }],
      ['Entrar como la socia e intentar aprobar', '[data-act="fAprobar"]', function () { X.user('u-soc'); X.open('enc-4', 'resumen'); X.click('[data-act="fAprobar"]'); }],
      ['La socia intenta cerrar el hallazgo: solo Calidad', '[data-act="closeHallazgo"]', function () { X.click('[data-act="closeHallazgo"]'); }],
      ['Diego corrige la fila 2 de la matriz a CA', '#f-body table.mtx', function () { X.user('u-doc'); X.open('enc-4', 'matriz'); X.set(function () { return M.$$('#f-body table.mtx tbody tr')[0].querySelector('[data-f="metodo"]'); }, 'CA'); }],
      ['Verificaci\u00f3n cruzada: documento en Candidato', '#doc-verif', function () { X.tab('documento'); X.click('#doc-verif'); }],
      ['Carla (Calidad) cierra el hallazgo con evidencia', '#hc-ev', function () { X.user('u-qa'); X.open('enc-4', 'resumen'); X.click('[data-act="closeHallazgo"]'); M.$('#hc-ev').value = 'Fila 2 de la matriz de la DI corregida a CA; cotejo AL-DI sin diferencias'; M.$('#hc-ri').value = 'RI-02'; X.click('#hc-ok'); }],
      ['La socia guarda el F-C3 (justificaci\u00f3n y descarte)', '#fc3-save', function () { X.user('u-soc'); X.open('enc-4', 'analisis'); X.set('#just', 'CA con MCG: proveedor de servicios de bajo riesgo; 4 criterios cumplidos.'); X.click('#fc3-sug'); X.click('#fc3-save'); }],
      ['Aprobar la emisi\u00f3n', '[data-act="fAprobar"]', function () { X.click('[data-act="fAprobar"]'); }]
    ],
    check: function () { var e = M.enc('enc-4'), x = e.hallazgos[0]; return [e.aprobadoPor === 'u-soc' && x.cerradoPor === 'u-qa' && !!x.evidencia && M.docEstado(e) === 'Candidato', 'Aprobado por: ' + (e.aprobadoPor ? M.user(e.aprobadoPor).nombre : 'nadie') + ' \u00b7 etapa ' + e.etapa]; } });

  caso({ id: 'G03', g: 'Calidad y emisi\u00f3n', t: 'Presentar ante la DIAN (simulado) y cargar acuses', actor: 'u-soc', d: 'TECNOLOG\u00cdA SIMULADA est\u00e1 lista: la socia aprueba y presenta.', esperado: 'DI, IL e IM Presentadas y CbC Notificada con acuse simulado; tareas en Presentado.',
    pre: function () { M.enc('enc-6').justMetodo = 'PR con MB: distribuidor; 4 criterios.'; M.persist(); },
    pasos: [
      ['Abrir TECNOLOG\u00cdA SIMULADA', '#f-side', function () { X.open('enc-6', 'resumen'); }],
      ['Aprobar la emisi\u00f3n (C-EMI)', '[data-act="fAprobar"]', function () { X.click('[data-act="fAprobar"]'); }],
      ['Presentar (simulado)', '[data-act="fPresentar"]', function () { X.click('[data-act="fPresentar"]'); }],
      ['Ver los acuses en el panel lateral', '#f-side', null]
    ],
    check: function () { var e = M.enc('enc-6'); return [e.oblEstado.DI.estado === 'Presentada' && e.oblEstado.CBC.estado === 'Notificada' && e.etapa === 'Presentado', 'DI ' + e.oblEstado.DI.estado + ' \u00b7 ' + e.oblEstado.DI.acuse]; } });

  caso({ id: 'G04', g: 'Calidad y emisi\u00f3n', t: 'Presentaci\u00f3n extempor\u00e1nea y exposici\u00f3n a sanci\u00f3n', actor: 'u-soc', d: 'El reloj llega al 25/09/2026 y COMERCIAL EJEMPLO (vence 10/09) se presenta tarde.', esperado: 'La bit\u00e1cora marca EXTEMPOR\u00c1NEA y la calculadora B1 muestra la exposici\u00f3n con su tope y fuente.',
    pre: function () { var e = M.enc('enc-2'); ['F1', 'F2', 'F3', 'F4'].forEach(function (k) { e.forms[k].estado = 'Aceptado'; }); e.comparables = M.enc('enc-3').comparables.slice(); e.justMetodo = 'PR con MB'; e.metodoIL = 'PR'; e.pliIL = 'MB'; fc3Listo(e); e.arrPor = 'u-soc'; docListo(e); e.doc.verificado = true; M.TODAY = new Date(2026, 8, 25); M.persist(); M.refreshAll(); },
    pasos: [
      ['Abrir COMERCIAL EJEMPLO (vencido)', '#f-side', function () { X.open('enc-2', 'resumen'); }],
      ['Aprobar y presentar tarde (simulado)', '[data-act="fPresentar"]', function () { X.click('[data-act="fAprobar"]'); X.click('[data-act="fPresentar"]'); }],
      ['Ir a Sanciones: B1 con 15 d\u00edas de retraso', '.f-tab[data-t="sanciones"]', function () { X.tab('sanciones'); X.set('#sanc-dias', '15'); }],
      ['Activar la reducci\u00f3n del 50 %', '#sanc-red', function () { X.set('#sanc-red', true); }]
    ],
    check: function () { var r = M.F.lastSancion; return [!!r && r.valor > 0 && /EXTEMPOR/.test(M.enc('enc-2').bitacora[0].t), 'Exposici\u00f3n ' + M.money(r && r.valor) + ' (' + (r && r.tope) + ')']; } });

  caso({ id: 'H01', g: 'Roles y portal', t: 'El cliente solo ve lo suyo y no ve borradores ni compuertas', actor: 'c-adm', d: 'Mario (cliente de EMPRESA DEMO) entra: portal con su encargo; la ficha muestra solo Resumen, Formularios y Flujos.', esperado: '1 encargo visible, 3 pesta\u00f1as, sin compuertas; no puede crear encargos (RN-PT-95).',
    pasos: [
      ['Portal del cliente', '#tab-portal', null],
      ['Abrir el encargo', '#tab-portal [data-form="F3"]', function () { X.open('enc-1', 'resumen'); }],
      ['Ver pesta\u00f1as disponibles', '.f-tabs', null],
      ['Intentar crear un encargo', '#f-head', function () { M.ACT.newEncargo(null); }]
    ],
    check: function () { var n = M.encVisibles().length, tabs = M.$$('.f-tab').length, gates = M.$$('[data-gate]').length; return [n === 1 && tabs === 3 && gates === 0 && !M.W, n + ' encargo \u00b7 ' + tabs + ' pesta\u00f1as \u00b7 ' + gates + ' compuertas visibles']; } });

  caso({ id: 'H02', g: 'Roles y portal', t: 'KPIs y sem\u00e1foro de la cartera', actor: 'u-soc', d: 'La socia revisa la cartera: clic en el KPI "Sem\u00e1foro rojo".', esperado: 'Solo queda SERVICIOS PRUEBA (hallazgo A abierto).',
    pasos: [
      ['Ver los KPIs de la cartera', '#e-kpis', null],
      ['Clic en Sem\u00e1foro rojo', '#e-kpis [data-k="rojo"]', function () { X.click('#e-kpis [data-k="rojo"]'); }],
      ['Abrir el encargo en rojo', function () { return X.row('enc-4'); }, function () { X.open('enc-4', 'resumen'); }]
    ],
    check: function () { var r = M.GRIDS.enc.rows(); return [r.length === 1 && r[0].id === 'enc-4', r.map(function (e) { return e.codigo + ' ' + M.cliente(e.clienteId).nombre; }).join(', ')]; } });

  /* ---------------- Casos que completan la ficha 17 (sin huecos) ---------------- */
  function correrPasos(id) { C.filter(function (x) { return x.id === id; })[0].pasos.forEach(function (p) { if (p[2]) { p[2](); } }); }
  function docListo(e, salvo) { M.docSync(e); M.docNodos(e).forEach(function (n) { if (n.c !== salvo) { e.doc.nodos[n.c] = { estado: 'Aprobado', texto: 'Texto aprobado de la secci\u00f3n ' + n.c + ' (simulado).', por: 'u-ger', f: '2026-07-10', met: M.metodoIL(e), pli: M.pliIL(e) }; } }); }
  function fc3Listo(e) { e.metodoIL = M.metodoIL(e); e.pliIL = M.pliIL(e); e.justMetodo = e.metodoIL + ' con ' + e.pliIL + ': hechos, informaci\u00f3n, comparabilidad y ajustes revisados.'; e.descarte = {}; Object.keys(L.METODOS).forEach(function (k) { if (k !== e.metodoIL) { e.descarte[k] = M.DESCARTE_STD[k]; } }); }

  caso({ id: 'A06', g: 'Alta y configuraci\u00f3n', t: 'El encargo nuevo nace en Borrador con su \u00e1rbol de secciones e insumos', actor: 'u-ger', d: 'El gerente crea un encargo con el asistente (como en A01) y abre la pesta\u00f1a Documento.', esperado: 'Encargo en Borrador, sin flujos disparados, con el \u00e1rbol de la biblioteca vigente (provisional) y la lista de insumos que pide.',
    pre: function () { correrPasos('A01'); },
    pasos: [
      ['Abrir el encargo reci\u00e9n creado', '#f-borrador', function () { X.open(M.lastCreated.id, 'resumen'); }],
      ['Ir a Documento: \u00e1rbol provisional y secciones Pendientes', '#doc-tree', function () { X.tab('documento'); }],
      ['Ver los insumos que pide el \u00e1rbol', '#doc-ins', null]
    ],
    check: function () { var e = M.lastCreated, ns = M.docNodos(e), pend = ns.filter(function (n) { return e.doc.nodos[n.c].estado === 'Pendiente'; }).length, t = M.TAREAS.filter(function (x) { return x.encId === e.id; }).length; return [e.borrador && ns.length === pend && pend >= 10 && t === 0 && !!M.$('#doc-ins'), e.codigo + ' en Borrador \u00b7 ' + ns.length + ' secciones Pendientes \u00b7 ' + t + ' tareas']; } });

  caso({ id: 'A07', g: 'Alta y configuraci\u00f3n', t: 'La socia activa el encargo: aviso sin cifras y tarjetas en el tablero', actor: 'u-soc', d: 'El gerente cre\u00f3 el encargo en Borrador; la socia lo revisa y lo activa.', esperado: 'Biblioteca anclada (RN-PT-04), aviso al cliente sin cifras ni vinculados (RN-PT-96) y los flujos vencidos en el tablero.',
    pre: function () { X.user('u-ger'); correrPasos('A01'); X.user('u-soc'); },
    pasos: [
      ['Abrir el encargo en Borrador', '#f-activar', function () { X.open(M.lastCreated.id, 'resumen'); }],
      ['Activar: ver el aviso que recibe el cliente', '#act-aviso', function () { X.click('#f-activar'); }],
      ['Confirmar la activaci\u00f3n', '#act-ok', function () { M.F.simB = M.$('#act-aviso').innerText; X.click('#act-ok'); }],
      ['Ver las tarjetas en el tablero', '#kb', function () { X.go('tablero'); }]
    ],
    check: function () { var e = M.lastCreated, t = M.TAREAS.filter(function (x) { return x.encId === e.id; }).length, av = M.F.simB || ''; return [!e.borrador && e.bibVer === M.BIB.version && t > 0 && !/\$|\d{3}\.\d{3}/.test(av) && av.indexOf('Nueva Demo Inc.') < 0, 'Biblioteca v' + e.bibVer + ' \u00b7 ' + t + ' tarjeta(s) \u00b7 aviso sin cifras: ' + !/\$/.test(av)]; } });

  caso({ id: 'A08', g: 'Alta y configuraci\u00f3n', t: 'Biblioteca v4: el subt\u00edtulo nuevo solo llega a los encargos nuevos', actor: 'u-met', d: 'Laura (metodolog\u00eda) agrega el subt\u00edtulo 2.9 Reestructuraciones. Despu\u00e9s el gerente crea un encargo.', esperado: 'Los encargos activos siguen con la v3 (sin 2.9); el encargo nuevo trae el 2.9 (RN-PT-04).',
    pasos: [
      ['Ir a la Biblioteca', '#bib-tree', function () { X.go('bib'); }],
      ['Nuevo subt\u00edtulo 2.9', '#bib-new', function () { X.click('#bib-new'); }],
      ['Publicar la v4', '#bib-save', function () { X.click('#bib-save'); }],
      ['INDUSTRIAS MUESTRA (anclado a v3) no cambia', '#doc-tree', function () { X.user('u-ger'); X.open('enc-3', 'documento'); }],
      ['El gerente crea un encargo nuevo y abre su \u00e1rbol', '#doc-tree', function () { correrPasos('A01'); X.open(M.lastCreated.id, 'documento'); }]
    ],
    check: function () { var a = M.docNodos(M.enc('enc-3')).some(function (n) { return n.c === '2.9'; }), b = M.docNodos(M.lastCreated).some(function (n) { return n.c === '2.9'; }); return [M.BIB.version === 4 && !a && b, 'Biblioteca v' + M.BIB.version + ' \u00b7 activo con 2.9: ' + a + ' \u00b7 nuevo con 2.9: ' + b]; } });

  caso({ id: 'A09', g: 'Alta y configuraci\u00f3n', t: 'Festivos, JNC y tarifas de sanci\u00f3n por a\u00f1o (E1)', actor: 'u-met', d: 'Laura (metodolog\u00eda) prepara el AG 2026 en Borrador: agrega un festivo de septiembre de 2027 (simulado), una jurisdicci\u00f3n a la lista JNC y ajusta una tarifa de sanci\u00f3n. El sistema rechaza lo que no cuadra y solo la socia aprueba.', esperado: 'Festivo de otro a\u00f1o, festivo en fin de semana y JNC repetida se rechazan; metodolog\u00eda no aprueba; la socia aprueba y el AG 2026 usa el festivo (el vencimiento se corre un d\u00eda h\u00e1bil), la JNC nueva y la tarifa nueva; el AG 2025 aprobado no cambia.',
    pre: function () { M.__vA09 = L.vencimiento('999000011', 2026).fecha; },
    pasos: [
      ['Ir a Par\u00e1metros del a\u00f1o: AG 2026 en Borrador', '#par-fest-2026', function () { X.go('params'); }],
      ['Agregar un festivo de 2026 al AG 2026: rechazado (sus festivos son de 2027)', '#par-fest-add-2026', function () { X.set('#par-fest-new-2026', '2026-12-31', 'input'); X.click('#par-fest-add-2026'); }],
      ['Agregar el s\u00e1bado 04/09/2027: rechazado (fin de semana)', '#par-fest-add-2026', function () { X.set('#par-fest-new-2026', '2027-09-04', 'input'); X.click('#par-fest-add-2026'); }],
      ['Agregar el mi\u00e9rcoles 01/09/2027 como festivo (simulado)', '#par-fest-2026', function () { X.set('#par-fest-new-2026', '2027-09-01', 'input'); X.click('#par-fest-add-2026'); }],
      ['Agregar \u00abJurisdicci\u00f3n Demo\u00bb a la lista JNC', '#par-jnc-2026', function () { X.set('#par-jnc-new-2026', 'Jurisdicci\u00f3n Demo', 'input'); X.click('#par-jnc-add-2026'); }],
      ['Agregarla otra vez: rechazado (ya est\u00e1)', '#par-jnc-add-2026', function () { X.set('#par-jnc-new-2026', 'jurisdicci\u00f3n demo', 'input'); X.click('#par-jnc-add-2026'); }],
      ['Ajustar la tarifa B1 por mes de 0,1 % a 0,12 % (simulado)', '[data-on="change:parTar"][data-ag="2026"][data-k="b1Larga"]', function () { X.set('[data-on="change:parTar"][data-ag="2026"][data-k="b1Larga"]', '0,12', 'change'); }],
      ['Intentar aprobar como metodolog\u00eda: bloqueado (segregaci\u00f3n)', '#par-apr-2026', function () { X.click('#par-apr-2026'); }],
      ['Entrar como la socia y revisar los cambios del borrador', '#par-cambios-2026', function () { X.user('u-soc'); X.go('params'); }],
      ['Aprobar los par\u00e1metros del AG 2026', '#par-apr-2026', function () { X.click('#par-apr-2026'); }]
    ],
    check: function () {
      var p = M.PARAMS[2026], v = L.vencimiento('999000011', 2026).fecha, corre = L.habilesEntre(M.__vA09, v) === 1 && v > M.__vA09;
      var jnc = L.isJnc('Jurisdicci\u00f3n Demo', 2026) && !L.isJnc('Jurisdicci\u00f3n Demo', 2025);
      var ok = p.estado === 'Aprobado' && p.aprobadoPor === 'Sof\u00eda Socia' && p.festivos.indexOf('2027-09-01') >= 0 && p.festivos.indexOf('2026-12-31') < 0 && p.festivos.indexOf('2027-09-04') < 0 && corre && jnc && p.jnc.length === M.PARAMS[2025].jnc.length + 1 && p.tarifas.b1Larga === 0.12 && M.PARAMS[2025].tarifas.b1Larga === 0.1 && p.cambios.length === 3;
      return [ok, 'AG 2026 ' + p.estado + ' por ' + p.aprobadoPor + ' \u00b7 ' + p.cambios.length + ' cambios \u00b7 vencimiento d\u00edgito 1: ' + M.fd(M.__vA09) + ' -> ' + M.fd(v) + ' \u00b7 JNC nueva solo en 2026: ' + jnc + ' \u00b7 tarifa B1/mes ' + String(p.tarifas.b1Larga).replace('.', ',') + ' %']; } });

  caso({ id: 'C06', g: 'Formularios del cliente', t: 'Brecha declarada: el documento no existe y se dice por qu\u00e9', actor: 'c-adm', d: 'El F2 fue devuelto y no hay contratos escritos con el vinculado. Mario declara la brecha con su motivo.', esperado: 'El campo queda como Brecha declarada, cuenta para enviar y la socia la ve al aprobar C-ARR.',
    pre: function () { M.fillForm(M.enc('enc-1'), 'F2'); var f = M.enc('enc-1').forms.F2; f.estado = 'Devuelto'; f.obs = ['Falta el contrato del pr\u00e9stamo']; f.datos.contratos = ''; M.persist(); M.setUser('c-adm'); },
    pasos: [
      ['Abrir el F2 devuelto', '#tab-portal [data-form="F2"]', function () { X.click('#tab-portal [data-form="F2"]'); }],
      ['No existe: declarar brecha en Contratos', '[data-act="brecha"][data-k="contratos"]', function () { X.click('[data-act="brecha"][data-k="contratos"]'); }],
      ['Escribir el motivo', '#pm-in', function () { X.prompt('La compa\u00f1\u00eda no tiene contratos escritos con este vinculado'); }],
      ['Enviar con la declaraci\u00f3n de veracidad', '[data-act="formSubmit"]', function () { X.click('[data-act="formSubmit"]'); X.veraz(); }]
    ],
    check: function () { var f = M.enc('enc-1').forms.F2; return [f.estado === 'Enviado' && !!(f.brechas && f.brechas.contratos) && M.nBrechas(M.enc('enc-1')) === 1, 'F2 ' + f.estado + ' \u00b7 brecha: ' + (f.brechas && f.brechas.contratos)]; } });

  caso({ id: 'C07', g: 'Formularios del cliente', t: 'Observaci\u00f3n por campo: abierta, respondida y cerrada', actor: 'u-ger', d: 'El gerente observa el campo Contratos del F2; Mario responde y reenv\u00eda; el gerente cierra y acepta.', esperado: 'La observaci\u00f3n pasa Abierta, Respondida y Cerrada; el F2 queda Aceptado solo despu\u00e9s de cerrarla.',
    pre: function () { M.fillForm(M.enc('enc-1'), 'F2'); M.persist(); },
    pasos: [
      ['Abrir EMPRESA DEMO \u00b7 F2 enviado', '#f-body [data-form="F2"]', function () { X.open('enc-1', 'formularios'); X.click('#f-body [data-form="F2"]'); }],
      ['Observar el campo Contratos', '#obs-contratos', function () { X.click('#obs-contratos'); X.prompt('Adjunte la versi\u00f3n firmada por las dos partes'); }],
      ['Devolver: viaja la observaci\u00f3n del campo', '[data-act="formDevolver"]', function () { X.click('[data-act="formDevolver"]'); }],
      ['Mario responde en su portal', '#obs-resp-contratos', function () { X.user('c-adm'); X.click('#tab-portal [data-form="F2"]'); X.click('#obs-resp-contratos'); X.prompt('Se adjunt\u00f3 la versi\u00f3n firmada'); }],
      ['Mario reenv\u00eda con veracidad', '[data-act="formSubmit"]', function () { X.click('[data-act="formSubmit"]'); X.veraz(); }],
      ['El gerente intenta aceptar con la observaci\u00f3n sin cerrar: bloqueado', '[data-act="formAceptar"]', function () { X.user('u-ger'); X.open('enc-1', 'formularios'); X.click('#f-body [data-form="F2"]'); X.click('[data-act="formAceptar"]'); M.F.simB = M.enc('enc-1').forms.F2.estado; }],
      ['Cerrar la observaci\u00f3n y aceptar', '#obs-cerrar-contratos', function () { X.click('#obs-cerrar-contratos'); X.click('[data-act="formAceptar"]'); }]
    ],
    check: function () { var f = M.enc('enc-1').forms.F2, o = f.obsCampo && f.obsCampo.contratos; return [M.F.simB === 'Enviado' && f.estado === 'Aceptado' && o && o.estado === 'Cerrada' && !!o.resp, 'Antes de cerrar: ' + M.F.simB + ' \u00b7 ahora ' + f.estado + ' \u00b7 observaci\u00f3n ' + (o && o.estado)]; } });

  caso({ id: 'C08', g: 'Formularios del cliente', t: 'F2 por plantilla Excel: resumen de lo le\u00eddo antes de confirmar', actor: 'c-adm', d: 'Mario descarga la plantilla del F2, la diligencia fuera de l\u00ednea y la carga.', esperado: 'Antes de guardar ve vinculados, operaciones, totales y alertas; al confirmar queda en el expediente con RI-nn.',
    pre: function () { M.fillForm(M.enc('enc-1'), 'F2'); var f = M.enc('enc-1').forms.F2; f.estado = 'Devuelto'; f.obs = ['Use la plantilla']; f.datos.matrizXls = ''; M.persist(); M.setUser('c-adm'); },
    pasos: [
      ['Abrir el F2', '#tab-portal [data-form="F2"]', function () { X.click('#tab-portal [data-form="F2"]'); }],
      ['Descargar la plantilla', '#f2-plant', function () { X.click('#f2-plant'); }],
      ['Cargar la plantilla diligenciada: resumen', '#f2-kv', function () { X.click('#f2-recargar'); }],
      ['Confirmar la carga', '#f2-conf', function () { X.click('#f2-conf'); }]
    ],
    check: function () { var e = M.enc('enc-1'), d = e.forms.F2.datos, x = M.expDe(e, d.matrizXls || '-'); return [/plantilla-F2/.test(d.matrizXls) && +d.nVinc === e.vinculados.length && !!x, (d.matrizXls || '-') + ' \u00b7 ' + (x ? x.ri : 'sin RI') + ' \u00b7 ' + d.nVinc + ' vinculados']; } });

  caso({ id: 'C09', g: 'Formularios del cliente', t: 'EEFF de 60 MB y anexos con hoja de otro cliente: RI-nn, SHA-256 y alerta', actor: 'c-adm', d: 'Mario carga los estados financieros (60 MB) y un Excel de anexos que trae una hoja de otra empresa y v\u00ednculos externos.', esperado: 'Cada archivo recibe RI-nn y huella; el Excel muestra las alertas RN-PT-44.',
    pasos: [
      ['Abrir el F3', '#tab-portal [data-form="F3"]', function () { X.click('#tab-portal [data-form="F3"]'); }],
      ['Adjuntar los estados financieros (60 MB)', '[data-fk="eeff"]', function () { X.click('[data-act="fileUp"][data-k="eeff"]'); }],
      ['Adjuntar los anexos en Excel', '[data-fk="anexos"]', function () { X.click('[data-act="fileUp"][data-k="anexos"]'); }],
      ['Ver las alertas y el expediente', '#exp-sec', null]
    ],
    check: function () { var e = M.enc('enc-1'), a = M.expDe(e, 'eeff-2025-firmados.pdf'), b = M.expDe(e, 'anexos-eeff-2025.xlsx'); return [!!a && a.tam === '60 MB' && a.sha.length === 64 && !!b && b.alertas.length === 2, (a ? a.ri + ' ' + a.tam : '-') + ' \u00b7 ' + (b ? b.ri + ' con ' + b.alertas.length + ' alertas' : '-')]; } });

  caso({ id: 'C10', g: 'Formularios del cliente', t: 'C-ARR: la socia no aprueba con un F4 vac\u00edo; con todo aceptado s\u00ed', actor: 'u-soc', d: 'EMPRESA DEMO tiene F1 a F3 aceptados y un F4 que lleg\u00f3 vac\u00edo.', esperado: 'Bloqueada (RN-PT-40); el gerente no puede aceptar un F4 vac\u00edo; tras completarlo, la socia aprueba y el encargo pasa a An\u00e1lisis.',
    pre: function () { var e = M.enc('enc-1'); ['F1', 'F2', 'F3'].forEach(function (k) { M.fillForm(e, k); e.forms[k].estado = 'Aceptado'; }); e.forms.F4.estado = 'Enviado'; e.forms.F4.datos = {}; M.persist(); },
    pasos: [
      ['Abrir EMPRESA DEMO e intentar aprobar C-ARR: bloqueada', '#f-arr', function () { X.open('enc-1', 'resumen'); X.click('#f-arr'); M.F.simB = M.enc('enc-1').arrPor || 'nadie'; }],
      ['El gerente intenta aceptar el F4 vac\u00edo: bloqueado', '[data-act="formAceptar"]', function () { X.user('u-ger'); X.open('enc-1', 'formularios'); X.click('#f-body [data-form="F4"]'); X.click('[data-act="formAceptar"]'); }],
      ['Lo devuelve al cliente', '[data-act="formDevolver"]', function () { X.click('[data-act="formDevolver"]'); X.prompt('El cuestionario lleg\u00f3 vac\u00edo'); }],
      ['Mario lo completa y lo env\u00eda', '#tab-portal [data-form="F4"]', function () { X.user('c-adm'); X.click('#tab-portal [data-form="F4"]'); X.click('[data-act="fillEjemplo"]'); X.click('[data-act="formSubmit"]'); X.veraz(); }],
      ['El gerente acepta el F4', '[data-act="formAceptar"]', function () { X.user('u-ger'); X.open('enc-1', 'formularios'); X.click('#f-body [data-form="F4"]'); X.click('[data-act="formAceptar"]'); }],
      ['La socia aprueba C-ARR', '#f-arr', function () { X.user('u-soc'); X.open('enc-1', 'resumen'); X.click('#f-arr'); }]
    ],
    check: function () { var e = M.enc('enc-1'); return [M.F.simB === 'nadie' && e.arrPor === 'u-soc' && e.etapa === M.COLUMNAS[3], 'Primer intento: ' + M.F.simB + ' \u00b7 C-ARR por ' + (e.arrPor ? M.user(e.arrPor).nombre : '-') + ' \u00b7 etapa ' + e.etapa]; } });

  caso({ id: 'D03', g: 'Matriz de operaciones', t: 'Validaciones V1 a V3 con la celda exacta', actor: 'u-doc', d: 'La matriz de EMPRESA DEMO trae un monto en cero y el F2 declara 3 vinculados cuando la matriz tiene 4.', esperado: 'V1 se\u00f1ala la Hoja Operaciones, celda D3, con bot\u00f3n Ir; V3 compara el F2 con la matriz.',
    pre: function () { var e = M.enc('enc-1'); e.operaciones[1].monto = 0; e.forms.F2.datos.nVinc = '3'; M.persist(); },
    pasos: [
      ['Abrir EMPRESA DEMO \u00b7 Matriz', '#mtx-val', function () { X.open('enc-1', 'matriz'); }],
      ['Ir a la celda D3', '[data-act="goCell"][data-c="D3"]', function () { X.click('[data-act="goCell"][data-c="D3"]'); }]
    ],
    check: function () { var v = L.validarMatriz(M.enc('enc-1')), a = document.activeElement; return [v.some(function (x) { return x.cod === 'V1' && x.celda === 'D3'; }) && v.some(function (x) { return x.cod === 'V3'; }) && a && a.getAttribute('data-f') === 'monto', v.map(function (x) { return x.cod + ' ' + x.celda; }).join(' \u00b7 ')]; } });

  caso({ id: 'D04', g: 'Matriz de operaciones', t: 'Paquete 1125: totales de las casillas 27 a 33 y XML de ejemplo', actor: 'u-doc', d: 'Se genera el paquete de INDUSTRIAS MUESTRA y se abre el XML ilustrativo.', esperado: 'Totales 27 a 33 cuadrados (R1125-14); XML con el nombre Dmuisca, marcado SIMULACI\u00d3N y "no se presenta".',
    pasos: [
      ['Abrir INDUSTRIAS MUESTRA \u00b7 Matriz', '#f120-tot', function () { X.open('enc-3', 'matriz'); }],
      ['Generar el paquete 1125 (simulado)', '[data-act="fPaquete"]', function () { X.click('[data-act="fPaquete"]'); }],
      ['Abrir el XML de ejemplo', '#xml-pre', function () { X.click('#xml-btn'); }],
      ['Descargar (simulado)', '#xml-dl', function () { X.click('#xml-dl'); }]
    ],
    check: function () { var e = M.enc('enc-3'), x = M.xml1125(e), t = M.totales1125(e); return [e.paquete && e.paquete.estado === 'Generado' && /<CantReg>3<\/CantReg>/.test(x) && t[27] === 3 && /^Dmuisca_0101125132026/.test(M.xmlNombre()) && /SIMULACI/.test(M.$('#xml-aviso').innerText), M.xmlNombre() + ' \u00b7 casilla 27 = ' + t[27] + ' \u00b7 casilla 29 = ' + M.money(t[29])]; } });

  caso({ id: 'E04', g: 'An\u00e1lisis econ\u00f3mico', t: 'F-C3 sin justificaci\u00f3n o sin descarte no se guarda', actor: 'u-doc', d: 'Diego intenta guardar el F-C3 de INDUSTRIAS MUESTRA vac\u00edo y luego sin descartar los otros m\u00e9todos.', esperado: 'Dos bloqueos (RN-PT-61); con los motivos tipo revisados se guarda y C-EXT pasa a verde.',
    pasos: [
      ['Abrir el an\u00e1lisis', '#fc3', function () { X.open('enc-3', 'analisis'); }],
      ['Guardar vac\u00edo: bloqueado', '#fc3-save', function () { X.click('#fc3-save'); M.F.simB = !M.enc('enc-3').justMetodo; }],
      ['Escribir la justificaci\u00f3n y guardar sin descarte: bloqueado', '#just', function () { X.set('#just', 'TU con MCG: fabricante de riesgo limitado; informaci\u00f3n de comparables suficiente; comparabilidad funcional y ajustes confiables.'); X.click('#fc3-save'); M.F.simB = M.F.simB && !M.enc('enc-3').justMetodo; }],
      ['Cargar los motivos tipo de la biblioteca', '#desc-l', function () { X.click('#fc3-sug'); }],
      ['Guardar el F-C3', '#fc3-save', function () { X.click('#fc3-save'); }]
    ],
    check: function () { var e = M.enc('enc-3'); return [M.F.simB === true && Object.keys(e.descarte || {}).length === 4 && M.gate(e, 'C-EXT').ok, 'Bloqueos previos: ' + M.F.simB + ' \u00b7 descartes ' + Object.keys(e.descarte || {}).join(',') + ' \u00b7 C-EXT ' + (M.gate(e, 'C-EXT').ok ? 'verde' : 'roja')]; } });

  caso({ id: 'E05', g: 'An\u00e1lisis econ\u00f3mico', t: 'El ajuste va a la casilla 86 del formato 1125', actor: 'u-doc', d: 'EMPRESA DEMO queda fuera del rango (3,00 %).', esperado: 'El c\u00e1lculo del ajuste dice que el valor va a la casilla 86 (R1125-10).',
    pasos: [
      ['Abrir el an\u00e1lisis econ\u00f3mico', '#ajuste', function () { X.open('enc-1', 'analisis'); }],
      ['Ver la casilla 86', '#cas86', null]
    ],
    check: function () { var c = M.$('#cas86'); return [!!c && /casilla 86/.test(c.innerText), c ? c.innerText : 'sin fila']; } });

  caso({ id: 'E06', g: 'An\u00e1lisis econ\u00f3mico', t: 'Cambia el rango: el 3.10, el 4, el resumen y el paquete DI quedan Desactualizados', actor: 'u-doc', d: 'SERVICIOS PRUEBA tiene el documento aprobado y el paquete generado. Diego rechaza un comparable.', esperado: 'RN-PT-81: las secciones que usan el rango y el paquete DI pasan a Desactualizado.',
    pasos: [
      ['Generar el paquete 1125', '[data-act="fPaquete"]', function () { X.open('enc-4', 'matriz'); X.click('[data-act="fPaquete"]'); }],
      ['Rechazar Comparable Diez Inc. con motivo', '[data-act="toggleComp"][data-id="cp-9"]', function () { X.tab('analisis'); X.click('[data-act="toggleComp"][data-id="cp-9"]'); X.prompt('Funciones distintas'); }],
      ['Ver el \u00e1rbol del documento', '#doc-tree', function () { X.tab('documento'); }]
    ],
    check: function () { var e = M.enc('enc-4'), d = ['RE', '3.10', '4'].map(function (c) { return e.doc.nodos[c].estado; }); return [d.every(function (s) { return s === 'Desactualizado'; }) && e.paquete.estado === 'Desactualizado' && e.doc.nodos['2.1'].estado === 'Aprobado', 'RE, 3.10, 4: ' + d.join(', ') + ' \u00b7 paquete ' + e.paquete.estado]; } });

  caso({ id: 'G05', g: 'Documento', t: 'Panel de la secci\u00f3n y borrador IA con una cifra sin fuente marcada', actor: 'u-doc', d: 'Diego trabaja INDUSTRIAS MUESTRA: el resumen ejecutivo no se redacta sin F-C3; el 2.2 sale con una marca [[validaci\u00f3n]].', esperado: 'RN-PT-85 bloquea sin insumo; RN-PT-82 bloquea aprobar con marca; con la fuente se aprueba y el avance sube por peso.',
    pasos: [
      ['Abrir Documento: el panel muestra protocolo, insumos, plantilla y normas', '#doc-panel', function () { X.open('enc-3', 'documento'); }],
      ['Redactar el resumen ejecutivo sin F-C3: bloqueado', '#nd-gen', function () { X.click('#nd-gen'); M.F.simB = M.enc('enc-3').doc.nodos.RE.estado; }],
      ['Guardar el F-C3', '#fc3-save', function () { X.tab('analisis'); X.set('#just', 'TU con MCG: los 4 criterios revisados.'); X.click('#fc3-sug'); X.click('#fc3-save'); X.tab('documento'); }],
      ['Elegir el 2.2 y redactarlo (IA simulada)', '#nd-gen', function () { X.click('[data-act="docSel"][data-node="2.2"]'); X.click('#nd-gen'); }],
      ['Aceptar el borrador e intentar aprobar: la marca lo impide', '#nd-apr', function () { X.click('#nd-acc'); X.click('#nd-apr'); }],
      ['Validar la cifra con su fuente', '#nd-fuente-0', function () { X.click('#nd-fuente-0'); X.prompt(M.$('#pm-in').value); }],
      ['Aprobar la secci\u00f3n', '#nd-apr', function () { X.click('#nd-apr'); }]
    ],
    check: function () { var e = M.enc('enc-3'), n = e.doc.nodos['2.2']; return [M.F.simB === 'Pendiente' && n.estado === 'Aprobado' && !/validacion/.test(n.texto) && /RI-\d+/.test(n.texto) && M.docAvance(e) === 8, 'RE sin F-C3: ' + M.F.simB + ' \u00b7 2.2 ' + n.estado + ' \u00b7 avance ' + M.docAvance(e) + ' %']; } });

  caso({ id: 'G06', g: 'Documento', t: 'Verificaci\u00f3n cruzada: el cotejo AL-DI encuentra otro m\u00e9todo en la DI', actor: 'u-doc', d: 'INDUSTRIAS MUESTRA tiene el documento aprobado con TU. En la matriz de la DI alguien dej\u00f3 CA en la fila 2.', esperado: 'RN-PT-87: reporte de cotejo en el expediente, hallazgo A autom\u00e1tico, sem\u00e1foro rojo y el documento no pasa a Candidato.',
    pre: function () { var e = M.enc('enc-3'); fc3Listo(e); e.arrPor = 'u-soc'; docListo(e); M.persist(); },
    pasos: [
      ['Matriz: la fila 2 cambia a CA', '#f-body table.mtx', function () { X.open('enc-3', 'matriz'); X.set(function () { return M.$$('#f-body table.mtx tbody tr')[0].querySelector('[data-f="metodo"]'); }, 'CA'); }],
      ['Documento: correr la verificaci\u00f3n cruzada', '#doc-verif', function () { X.tab('documento'); X.click('#doc-verif'); }],
      ['Ver el hallazgo en el resumen', '#hz-sec', function () { X.tab('resumen'); }]
    ],
    check: function () { var e = M.enc('enc-3'), hz = e.hallazgos.filter(function (x) { return x.auto && x.tipo === 'AL-DI' && x.sev === 'A'; })[0]; return [!!hz && !e.doc.verificado && e.sem.c === 'rojo' && !!M.expDe(e, 'reporte-cotejo-al-di-2026-07-15.pdf'), (hz ? hz.txt + ' (' + hz.ri + ')' : 'sin hallazgo') + ' \u00b7 ' + M.docEstado(e)]; } });

  caso({ id: 'G07', g: 'Documento', t: 'Un residuo "F3.1" bloquea C-EMI hasta quitarlo', actor: 'u-doc', d: 'Todo est\u00e1 aprobado menos el 2.5. Su borrador trae "(respuesta F3.1 del cuestionario)".', esperado: 'Aprobar el 2.5 sube el avance a 100 %; la verificaci\u00f3n y C-EMI se bloquean por el residuo (RN-PT-88); quitado, el documento pasa a Candidato.',
    pre: function () { var e = M.enc('enc-3'); fc3Listo(e); e.arrPor = 'u-soc'; docListo(e, '2.5'); e.hallazgos = []; M.persist(); },
    pasos: [
      ['Documento \u00b7 2.5: redactar, aceptar y aprobar', '#nd-apr', function () { X.open('enc-3', 'documento'); X.click('[data-act="docSel"][data-node="2.5"]'); X.click('#nd-gen'); X.click('#nd-acc'); X.click('#nd-apr'); }],
      ['Verificaci\u00f3n cruzada: residuo', '#doc-res', function () { X.click('#doc-verif'); }],
      ['La socia intenta aprobar la emisi\u00f3n: bloqueada', '[data-gate="C-EMI"]', function () { X.user('u-soc'); X.open('enc-3', 'resumen'); X.click('[data-act="fAprobar"]'); M.F.simB = M.gate(M.enc('enc-3'), 'C-EMI').motivo; }],
      ['Diego quita el residuo y verifica', '#nd-quitar', function () { X.user('u-doc'); X.open('enc-3', 'documento'); X.click('#nd-quitar'); X.click('#doc-verif'); }]
    ],
    check: function () { var e = M.enc('enc-3'); return [/RN-PT-88/.test(M.F.simB || '') && !e.aprobadoPor && M.docResiduos(e).length === 0 && M.docEstado(e) === 'Candidato', 'C-EMI dec\u00eda: ' + M.F.simB + ' \u00b7 ahora ' + M.docEstado(e)]; } });

  caso({ id: 'G08', g: 'Calidad y emisi\u00f3n', t: 'Solo Calidad cierra un hallazgo y con evidencia; sem\u00e1foro A rojo, B amarillo, C verde', actor: 'u-ger', d: 'INDUSTRIAS MUESTRA tiene un hallazgo B abierto (amarillo). El gerente intenta cerrarlo; luego Carla (Calidad).', esperado: 'Gerente rechazado; sin evidencia no cierra; con evidencia queda Cerrado y el sem\u00e1foro pasa a verde; un hallazgo C no lo cambia.',
    pasos: [
      ['Abrir INDUSTRIAS MUESTRA: sem\u00e1foro amarillo', '#hz-sec', function () { X.open('enc-3', 'resumen'); M.F.simB = M.enc('enc-3').sem.c; }],
      ['El gerente intenta cerrar el hallazgo: rechazado', '[data-act="closeHallazgo"]', function () { X.click('[data-act="closeHallazgo"]'); }],
      ['Carla abre el cierre y guarda sin evidencia: bloqueado', '#hc-ok', function () { X.user('u-qa'); X.open('enc-3', 'resumen'); X.click('[data-act="closeHallazgo"]'); X.click('#hc-ok'); }],
      ['Escribe la evidencia y cierra', '#hc-ev', function () { M.$('#hc-ev').value = 'Tabla de rango rotulada con Q1, mediana y Q3 en el 3.10'; M.$('#hc-ri').value = 'RI-06'; X.click('#hc-ok'); }],
      ['Registra un hallazgo C de formato', '#hz-save', function () { X.click('[data-act="newHallazgo"]'); M.$('#hz-sev').value = 'C'; M.$('#hz-tipo').value = 'FORMATO'; M.$('#hz-ri').value = 'RI-01'; M.$('#hz-txt').value = 'Pie de p\u00e1gina sin n\u00famero'; X.click('#hz-save'); }]
    ],
    check: function () { var e = M.enc('enc-3'), x = e.hallazgos.filter(function (y) { return y.id === 'h-1'; })[0]; return [M.F.simB === 'amarillo' && x.estado === 'Cerrado' && x.cerradoPor === 'u-qa' && /RI-06/.test(x.evidencia) && e.hallazgos.length === 2 && e.sem.c === 'verde', 'Antes ' + M.F.simB + ' \u00b7 cerrado por ' + M.user(x.cerradoPor || 'u-qa').nombre + ' \u00b7 ahora ' + e.sem.c]; } });

  caso({ id: 'G09', g: 'Calidad y emisi\u00f3n', t: 'La socia aprueba C-EMI y el gerente publica una versi\u00f3n inmutable', actor: 'u-soc', d: 'TECNOLOG\u00cdA SIMULADA tiene el documento en Candidato.', esperado: 'Versi\u00f3n 1 publicada con SHA-256 por archivo; un segundo intento no la sobrescribe.',
    pasos: [
      ['Aprobar la emisi\u00f3n', '[data-act="fAprobar"]', function () { X.open('enc-6', 'resumen'); X.click('[data-act="fAprobar"]'); }],
      ['La socia intenta publicar: solo el gerente', '#f-pub', function () { X.click('#f-pub'); M.F.simB = !M.enc('enc-6').doc.pub; }],
      ['El gerente publica', '#f-pub', function () { X.user('u-ger'); X.open('enc-6', 'documento'); X.click('#f-pub'); }],
      ['Publicar otra vez: no se sobrescribe', '#doc-pub', function () { M.F.simC = M.enc('enc-6').doc.pub.sha; X.click('#f-pub'); }]
    ],
    check: function () { var e = M.enc('enc-6'), p = e.doc.pub; return [M.F.simB === true && !!p && p.sha === M.F.simC && p.archivos.length >= 3 && p.archivos.every(function (a) { return a.sha.length === 64; }) && M.docEstado(e) === 'Publicado', p ? 'v' + p.v + ' \u00b7 ' + p.archivos.length + ' archivos \u00b7 SHA-256 ' + p.sha.slice(0, 12) + '\u2026' : 'sin publicar']; } });

  caso({ id: 'G10', g: 'Calidad y emisi\u00f3n', t: 'El mismo hallazgo en 3 encargos propone cambiar la plantilla', actor: 'u-qa', d: 'Ya hay hallazgos AL-DI en SERVICIOS PRUEBA y FARMA DEMOSTRATIVA. Carla registra uno en INDUSTRIAS MUESTRA.', esperado: 'La Biblioteca alerta 3 encargos y propone el cambio; metodolog\u00eda lo acepta y sube la versi\u00f3n.',
    pasos: [
      ['Registrar el hallazgo AL-DI', '#hz-save', function () { X.open('enc-3', 'resumen'); X.click('[data-act="newHallazgo"]'); M.$('#hz-tipo').value = 'AL-DI'; M.$('#hz-ri').value = 'RI-07'; M.$('#hz-txt').value = 'M\u00e9todo del IL distinto al de la DI'; X.click('#hz-save'); }],
      ['Ver la alerta en Biblioteca \u00b7 Mejora continua', '#mejora', function () { X.go('bib'); }],
      ['Proponer el cambio en el 3.2', '#prop-AL-DI', function () { X.click('#prop-AL-DI'); }],
      ['Laura (metodolog\u00eda) acepta la propuesta', '#prop-ok-AL-DI', function () { X.user('u-met'); X.go('bib'); X.click('#prop-ok-AL-DI'); }]
    ],
    check: function () { var n = M.BIB.nodos.filter(function (x) { return x.c === '3.2'; })[0]; return [M.BIB.version === 4 && n.cambios.length === 1 && M.BIB.propuestas[0].estado === 'Aceptada' && M.BIB.propuestas[0].n === 3, 'Biblioteca v' + M.BIB.version + ' \u00b7 ' + (M.BIB.propuestas[0] ? M.BIB.propuestas[0].n + ' encargos' : '-')]; } });

  caso({ id: 'H03', g: 'Roles y portal', t: 'Primer ingreso: invitaci\u00f3n de 72 h, MFA y autorizaci\u00f3n de datos', actor: 'c-adm2', d: 'Elena (COMERCIAL EJEMPLO) fue invitada el 14/07 y entra por primera vez.', esperado: 'C\u00f3digo errado rechazado; con el correcto y la autorizaci\u00f3n (Ley 1581 de 2012) ve "Qu\u00e9 me falta".',
    pasos: [
      ['Pantalla de primer ingreso', '#pi-mfa', null],
      ['C\u00f3digo equivocado', '#pi-err', function () { M.$('#pi-mfa').value = '111111'; X.click('#pi-ver'); }],
      ['C\u00f3digo correcto (simulado)', '#pi-ver', function () { M.$('#pi-mfa').value = '482913'; X.click('#pi-ver'); }],
      ['Entrar sin autorizar: bloqueado', '#pi-entrar', function () { X.click('#pi-entrar'); M.F.simB = M.ACC['c-adm2'].estado; }],
      ['Autorizar el tratamiento de datos y entrar', '#pi-datos', function () { M.$('#pi-datos').checked = true; X.click('#pi-entrar'); }]
    ],
    check: function () { return [M.F.simB === 'Invitado' && M.ACC['c-adm2'].estado === 'Activo' && !!M.$('#tab-portal .portal-hero'), 'Antes: ' + M.F.simB + ' \u00b7 ahora ' + M.ACC['c-adm2'].estado]; } });

  caso({ id: 'H04', g: 'Roles y portal', t: 'La invitaci\u00f3n vence a las 72 horas', actor: 'c-adm2', d: 'Elena no entr\u00f3 a tiempo: el reloj va en el 20/07.', esperado: 'El portal muestra Invitaci\u00f3n vencida; la firma ve el estado y puede reenviarla.',
    pre: function () { M.TODAY = new Date(2026, 6, 20); M.setUser('c-adm2'); },
    pasos: [
      ['Pantalla de invitaci\u00f3n vencida', '#pi-vencida', null],
      ['La firma ve el acceso vencido y la reenv\u00eda', '#acc-sec', function () { X.user('u-ger'); X.open('enc-2', 'formularios'); X.click('[data-act="reenviarInv"][data-u="c-adm2"]'); }]
    ],
    check: function () { var a = M.ACC['c-adm2']; return [a.inv === '2026-07-20' && /Invitaci\u00f3n reenviada/.test(M.enc('enc-2').bitacora[0].t), 'Invitaci\u00f3n del ' + a.inv]; } });

  caso({ id: 'H05', g: 'Roles y portal', t: 'La administradora invita a su equipo por secciones; un externo sin fecha se rechaza', actor: 'c-adm', d: 'Mario invita a un asesor externo para el F2.', esperado: 'Sin fecha de vencimiento se rechaza (RN-PT-98); con fecha queda invitado con la secci\u00f3n F2.',
    pasos: [
      ['Equipo de su empresa \u00b7 Invitar', '#eq-inv', function () { X.click('#eq-inv'); }],
      ['Externo con la secci\u00f3n F2 y sin fecha: rechazado', '#eq-save', function () { M.$('#eq-tipo').value = 'Externo'; M.$$('.eq-s').filter(function (c) { return c.value === 'F2'; })[0].checked = true; X.click('#eq-save'); M.F.simB = M.INVIT.length; }],
      ['Poner vencimiento 30/09/2026 y enviar', '#eq-vence', function () { M.$('#eq-vence').value = '2026-09-30'; X.click('#eq-save'); }]
    ],
    check: function () { var x = M.INVIT[0]; return [M.F.simB === 0 && !!x && x.vence === '2026-09-30' && x.secs.join() === 'F2', x ? x.nombre + ' \u00b7 ' + x.tipo + ' \u00b7 ' + x.secs.join(',') + ' \u00b7 hasta ' + x.vence : 'sin invitaci\u00f3n']; } });

  caso({ id: 'H06', g: 'Roles y portal', t: 'La colaboradora solo ve sus secciones y no abre archivos de otro cliente', actor: 'c-col', d: 'Paula tiene asignados F2 y F3. Pega la URL de un archivo de COMERCIAL EJEMPLO.', esperado: 'F1 y F4 aparecen como asignados a otro usuario; la URL ajena da 403 y queda en la bit\u00e1cora de ese encargo.',
    pasos: [
      ['Portal: F1 y F4 asignados a otro usuario', '#tab-portal [data-form="F1"]', null],
      ['Pegar la URL de un archivo de otro cliente', '#url-in', function () { M.$('#url-in').value = '/pt/archivo/ENC-25-002/RI-02'; }],
      ['Abrir: acceso denegado', '#deny-box', function () { X.click('#url-go'); }]
    ],
    check: function () { var b = M.enc('enc-2').bitacora[0].t; return [!M.puedeSeccion('F1') && M.puedeSeccion('F2') && /403/.test(b) && !!M.$('#deny-box'), b]; } });

  caso({ id: 'H07', g: 'Roles y portal', t: 'Entregables: enlace de 15 minutos y descarga en la bit\u00e1cora', actor: 'c-adm3', d: 'TECNOLOG\u00cdA SIMULADA ya tiene la versi\u00f3n 1 publicada. Tatiana descarga el informe.', esperado: 'Cada descarga queda en la bit\u00e1cora; a los 16 minutos el enlace venci\u00f3 y hay que generar otro (RN-PT-97).',
    pre: function () { X.user('u-soc'); X.open('enc-6', 'resumen'); X.click('[data-act="fAprobar"]'); X.user('u-ger'); X.open('enc-6', 'resumen'); X.click('#f-pub'); X.user('c-adm3'); },
    pasos: [
      ['Abrir el encargo: Entregables', '#entregables', function () { X.open('enc-6', 'resumen'); }],
      ['Generar el enlace y descargar', '#dl-0', function () { X.click('#gl-0'); X.click('#dl-0'); }],
      ['Esperar 16 minutos y volver a descargar: vencido', '#lk-wait', function () { X.click('#lk-wait'); X.click('#dl-0'); }],
      ['Generar uno nuevo y descargar', '#gl-0', function () { X.click('#gl-0'); X.click('#dl-0'); }]
    ],
    check: function () { var b = M.enc('enc-6').bitacora.map(function (x) { return x.t; }), d = b.filter(function (t) { return /^Descarga de/.test(t); }).length, v = b.filter(function (t) { return /enlace vencido/.test(t); }).length; return [d === 2 && v === 1, d + ' descargas y ' + v + ' intento con enlace vencido en la bit\u00e1cora']; } });

  caso({ id: 'H08', g: 'Roles y portal', t: 'El cliente ve el estado por obligaci\u00f3n y carga los acuses', actor: 'c-adm3', d: 'Con la emisi\u00f3n aprobada, Tatiana carga los n\u00fameros de acuse que le dio la DIAN.', esperado: 'Un n\u00famero corto se rechaza; con todos los acuses el encargo pasa a Presentado.',
    pre: function () { X.user('u-soc'); X.open('enc-6', 'resumen'); X.click('[data-act="fAprobar"]'); X.user('c-adm3'); },
    pasos: [
      ['Abrir el encargo: estado por obligaci\u00f3n', '#acuses', function () { X.open('enc-6', 'resumen'); }],
      ['Acuse con 5 d\u00edgitos: rechazado', '#ac-DI', function () { M.$('#ac-in-DI').value = '12345'; X.click('#ac-DI'); M.F.simB = M.enc('enc-6').oblEstado.DI.estado; }],
      ['Cargar los acuses de cada obligaci\u00f3n', '#acuses', function () { ['DI', 'IL', 'IM', 'CBC'].forEach(function (k, i) { if (M.$('#ac-' + k)) { M.$('#ac-in-' + k).value = '9100000' + (1234 + i); X.click('#ac-' + k); } }); }]
    ],
    check: function () { var e = M.enc('enc-6'); return [M.F.simB !== 'Presentada' && e.etapa === 'Presentado', 'Primer intento: ' + M.F.simB + ' \u00b7 etapa ' + e.etapa + ' \u00b7 DI ' + e.oblEstado.DI.acuse]; } });

  caso({ id: 'H09', g: 'Roles y portal', t: 'Cartera de la socia: etapas, vencimientos y rojo por holgura negativa', actor: 'u-soc', d: 'La socia mira la cartera y adelanta el reloj 40 d\u00edas.', esperado: 'Barras por etapa, vencimientos de 6 semanas por semana y encargos en rojo por holgura negativa.',
    pasos: [
      ['Ir a Cartera', '#ca-kpis', function () { X.go('cartera'); M.F.simB = M.$('#ca-rojo .v').innerText; }],
      ['Adelantar el reloj 40 d\u00edas', '.hoy-chip', function () { M.avanzarDias(40); X.go('cartera'); }],
      ['Ver los encargos en rojo', '#ca-rojos', null]
    ],
    check: function () { var r = M.ENCARGOS.filter(function (e) { return /Holgura negativa/.test(e.sem.txt); }); return [M.F.simB === '1' && r.length >= 1 && !!M.$('#ca-open-' + r[0].id) && M.$$('#ca-venc .obl-row').length > 0, 'Rojos antes: ' + M.F.simB + ' \u00b7 con holgura negativa: ' + r.map(function (e) { return e.codigo; }).join(', ')]; } });

  caso({ id: 'H10', g: 'Roles y portal', t: 'Exposici\u00f3n por presentar la DI 12 d\u00edas h\u00e1biles tarde', actor: 'u-ger', d: 'El gerente calcula la sanci\u00f3n B1 de COMERCIAL EJEMPLO contando d\u00edas h\u00e1biles.', esperado: 'La fecha de presentaci\u00f3n se cuenta en d\u00edas h\u00e1biles y la exposici\u00f3n sale con su fuente.',
    pasos: [
      ['Abrir Sanciones', '#sanc-res', function () { X.open('enc-2', 'sanciones'); }],
      ['Contar en d\u00edas h\u00e1biles, 12 d\u00edas', '#sanc-unidad', function () { X.set('#sanc-unidad', 'habiles'); X.set('#sanc-dias', '12'); }]
    ],
    check: function () { var e = M.enc('enc-2'), p = L.sumarHabiles(e.vence, 12), t = M.$('#sanc-res').innerText; return [!!M.F.lastSancion && M.F.lastSancion.valor > 0 && t.indexOf(M.fd(p)) >= 0 && L.habilesEntre(e.vence, p) === 12, 'Se presenta el ' + M.fd(p) + ' \u00b7 ' + M.money(M.F.lastSancion && M.F.lastSancion.valor)]; } });


  /* ---------------- Novedades (HISTORIAS-NOVEDADES.md, grupo A) ---------------- */
  function nvE() { return M.enc('enc-1'); }
  function nvBit(txt) { return (nvE().bitacora || []).some(function (b) { return b.t.indexOf(txt) >= 0; }); }
  caso({ id: 'NV-A01', g: 'Novedades', t: 'El cliente no paga: la socia suspende el encargo', actor: 'u-soc', d: 'EMPRESA DEMO tiene la factura vencida a 60 d\u00edas. La socia suspende el encargo sin perder lo hecho.', esperado: 'Sin motivo no se suspende; con motivo el encargo queda Suspendido, las programaciones pausadas, el worker no dispara nada, el tablero no deja avanzar y el cliente ve "Encargo suspendido". Nada se borra.',
    pre: function () { M.F.nvBloq = 0; M.F.simC = M.TAREAS.filter(function (t) { return t.encId === 'enc-1'; }).length; },
    pasos: [
      ['Abrir el encargo de EMPRESA DEMO', '#nv-susp', function () { X.open('enc-1', 'resumen'); }],
      ['Pulsar Suspender: ver el impacto', '#nv-impacto', function () { X.click('#nv-susp'); }],
      ['Confirmar sin motivo: bloqueado', '#nv-susp-ok', function () { X.click('#nv-susp-ok'); }],
      ['Escribir el motivo y confirmar', '#nv-motivo', function () { X.type('#nv-motivo', 'Cartera vencida 60 d\u00edas'); X.click('#nv-susp-ok'); }],
      ['Intentar avanzar una tarea del tablero: bloqueado', '#nv-pill', function () { var t = M.TAREAS.filter(function (x) { return x.encId === 'enc-1' && !x.hecho; })[0]; M.F.simB = t ? M.moverTarea(t, 6) : null; }],
      ['Correr el worker 20 d\u00edas: no dispara nada del encargo', '#nv-pill', function () { M.F.simD = M.avanzarDias(20).filter(function (p) { return p.encId === 'enc-1'; }).length; X.open('enc-1', 'resumen'); }],
      ['Entrar como el cliente: ve el encargo suspendido', '#nv-pill', function () { X.user('c-adm'); X.open('enc-1', 'resumen'); }]
    ],
    check: function () {
      var e = nvE(), act = M.PROGS.filter(function (p) { return p.encId === 'enc-1' && p.activa && p.estado === 'Programada'; }).length, n = M.TAREAS.filter(function (t) { return t.encId === 'enc-1'; }).length, pill = (M.$('#nv-pill') || {}).innerText || '';
      return [!!e.lateral && e.lateral.estado === 'Suspendido' && M.F.nvBloq >= 1 && M.F.simB === false && M.F.simD === 0 && act === 0 && n === M.F.simC && nvBit('SUSPENDIDO') && /suspendido/i.test(pill),
        'Estado: ' + (e.lateral ? e.lateral.estado : '-') + ' \u00b7 sin motivo bloqueado: ' + M.F.nvBloq + ' \u00b7 mover tarea: ' + M.F.simB + ' \u00b7 disparos del worker: ' + M.F.simD + ' \u00b7 programaciones activas: ' + act + ' \u00b7 tareas ' + n + ' de ' + M.F.simC + ' \u00b7 cliente ve: "' + pill + '"'];
    } });

  caso({ id: 'NV-A02', g: 'Novedades', t: 'El cliente paga y el encargo se reanuda sin r\u00e1faga', actor: 'u-soc', d: 'Tras NV-A01 pasan 40 d\u00edas m\u00e1s. El cliente paga y la socia reanuda.', esperado: 'Vuelve a la misma etapa; lo vencido durante la suspensi\u00f3n no se dispara solo: se decide una por una (disparar u omitir) y no se duplican tareas.',
    pre: function () { M.F.nvBloq = 0; correrPasos('NV-A01'); X.user('u-soc'); M.avanzarDias(130); M.F.simC = nvE().lateral.etapa; },
    pasos: [
      ['Abrir el encargo suspendido', '#nv-rean', function () { X.open('enc-1', 'resumen'); }],
      ['Reanudar', '#nv-rean', function () { X.click('#nv-rean'); M.F.simD = M.TAREAS.filter(function (t) { return t.encId === 'enc-1'; }).length; }],
      ['Ver las programaciones vencidas en la suspensi\u00f3n', '#nv-pend', function () { M.F.simE = M.$$('#nv-pend [data-act="novDisp"]').length; }],
      ['Disparar la primera', '#nv-pend', function () { var b = M.$('#nv-pend [data-act="novDisp"]'); if (b) { b.click(); } }],
      ['Omitir las dem\u00e1s', '#f-head', function () { var b; while ((b = M.$('#nv-pend [data-act="novOmit"]'))) { b.click(); } }]
    ],
    check: function () {
      var e = nvE(), ts = M.TAREAS.filter(function (t) { return t.encId === 'enc-1'; }), dup = {}, d = 0, pend = M.PROGS.filter(function (p) { return p.encId === 'enc-1' && p.nvPend; }).length, om = M.PROGS.filter(function (p) { return p.encId === 'enc-1' && p.estado === 'Omitida'; }).length;
      ts.forEach(function (t) { var k = t.obl + '|' + t.flujo; if (dup[k]) { d++; } dup[k] = 1; });
      return [!e.lateral && e.etapa === M.F.simC && d === 0 && pend === 0 && M.F.simE > 0 && ts.length === M.F.simD + 1 && ts.every(function (t) { return !t.congelada; }) && nvBit('REANUDADO'),
        'Etapa: ' + e.etapa + ' \u00b7 tareas: ' + ts.length + ' (antes de decidir ' + M.F.simD + ', duplicadas ' + d + ') \u00b7 omitidas: ' + om + ' \u00b7 vencidas en la suspensi\u00f3n: ' + M.F.simE + ' \u00b7 pendientes por decidir: ' + pend];
    } });

  caso({ id: 'NV-A03', g: 'Novedades', t: 'El cliente cancela la orden a mitad del trabajo', actor: 'u-soc', d: 'EMPRESA DEMO cancela el encargo con el trabajo en curso.', esperado: 'Antes de confirmar se ve el impacto y el avance para facturar; despu\u00e9s el encargo queda Cancelado, las tareas se cierran como Cancelada sin borrarse, las programaciones se detienen y las invitaciones se revocan.',
    pre: function () { M.F.nvBloq = 0; M.F.simC = M.TAREAS.filter(function (t) { return t.encId === 'enc-1'; }).length; },
    pasos: [
      ['Abrir el encargo', '#nv-canc', function () { X.open('enc-1', 'resumen'); }],
      ['Pulsar Cancelar encargo: ver lo que se afectar\u00e1', '#nv-impacto', function () { X.click('#nv-canc'); M.F.simB = M.$('#nv-impacto').innerText; }],
      ['Escribir el motivo y confirmar', '#nv-motivo', function () { X.type('#nv-motivo', 'El cliente cancela la orden'); X.click('#nv-canc-ok'); }],
      ['Ver el tablero: tarjetas en Cancelada', '#kb', function () { X.go('tablero'); }],
      ['Entrar como el cliente', '#nv-pill', function () { X.user('c-adm'); X.open('enc-1', 'resumen'); }]
    ],
    check: function () {
      var e = nvE(), ts = M.TAREAS.filter(function (t) { return t.encId === 'enc-1'; }), ab = ts.filter(function (t) { return !t.hecho && !t.cancelada; }).length, pr = M.PROGS.filter(function (p) { return p.encId === 'enc-1' && p.estado === 'Programada'; }).length, inv = M.INVIT.filter(function (x) { return x.clienteId === 'cl-1' && x.estado !== 'Revocada'; }).length;
      return [!!e.lateral && e.lateral.estado === 'Cancelado' && ts.length === M.F.simC && ab === 0 && pr === 0 && inv === 0 && /facturar/.test(M.F.simB || '') && nvBit('CANCELADO'),
        'Estado: ' + (e.lateral ? e.lateral.estado : '-') + ' \u00b7 tareas ' + ts.length + ' de ' + M.F.simC + ' (abiertas sin cancelar: ' + ab + ') \u00b7 programaciones vivas: ' + pr + ' \u00b7 invitaciones vigentes: ' + inv + ' \u00b7 impacto mostrado: ' + (/facturar/.test(M.F.simB || '') ? 's\u00ed' : 'no')];
    } });

  caso({ id: 'NV-A04', g: 'Novedades', t: 'Se cancel\u00f3 el encargo equivocado: deshacer dentro de 30 d\u00edas', actor: 'u-soc', d: 'Tras NV-A03 la socia nota que cancel\u00f3 el encargo equivocado y lo deshace. Luego se prueba el l\u00edmite de 30 d\u00edas.', esperado: 'Vuelve a la etapa previa, las tareas se reabren y las programaciones quedan pausadas para revisar; pasados 30 d\u00edas ya no se puede deshacer.',
    pre: function () { M.F.nvBloq = 0; correrPasos('NV-A03'); X.user('u-soc'); M.F.simC = nvE().lateral.etapa; },
    pasos: [
      ['Abrir el encargo cancelado', '#nv-desh', function () { X.open('enc-1', 'resumen'); }],
      ['Deshacer la cancelaci\u00f3n', '#nv-desh', function () { X.click('#nv-desh'); var e = nvE(); M.F.simB = { ok: !e.lateral && e.etapa === M.F.simC, ab: M.TAREAS.filter(function (t) { return t.encId === 'enc-1' && t.cancelada; }).length, pa: M.PROGS.filter(function (p) { return p.encId === 'enc-1' && p.nvRevisar && !p.activa; }).length }; }],
      ['Variante: cancelar otra vez', '#nv-canc', function () { X.click('#nv-canc'); X.type('#nv-motivo', 'Prueba del l\u00edmite'); X.click('#nv-canc-ok'); }],
      ['Pasan 31 d\u00edas e intentar deshacer: bloqueado', '#nv-desh', function () { M.TODAY = M.addDays(M.TODAY, 31); X.open('enc-1', 'resumen'); X.click('#nv-desh'); }]
    ],
    check: function () {
      var b = M.F.simB || {}, e = nvE();
      return [b.ok && b.ab === 0 && b.pa > 0 && !!e.lateral && e.lateral.estado === 'Cancelado' && M.F.nvBloq >= 1 && nvBit('DESHECHA'),
        'Deshecha: ' + (b.ok ? 's\u00ed' : 'no') + ' \u00b7 tareas a\u00fan canceladas: ' + b.ab + ' \u00b7 programaciones pausadas para revisar: ' + b.pa + ' \u00b7 a los 31 d\u00edas sigue ' + (e.lateral ? e.lateral.estado : '-') + ' (bloqueos: ' + M.F.nvBloq + ')'];
    } });

  caso({ id: 'NV-A05', g: 'Novedades', t: 'Se cancela una sola obligaci\u00f3n: el IM lo presenta la matriz', actor: 'u-ger', d: 'El cliente informa que el informe maestro lo presenta la casa matriz. El gerente lo marca No aplica con soporte, la socia aprueba y luego se revierte.', esperado: 'Sin soporte no se pide; con soporte y aprobaci\u00f3n de la socia el IM queda No aplica y su programaci\u00f3n y tareas se cancelan; DI e IL no cambian; al revertir vuelve a Pendiente con la programaci\u00f3n pausada para revisar.',
    pre: function () { M.F.nvBloq = 0; var e = nvE(); M.F.simC = { di: e.oblEstado.DI.estado, il: e.oblEstado.IL.estado }; },
    pasos: [
      ['Abrir el encargo y pulsar No aplica en el IM', '#nv-na-IM', function () { X.open('enc-1', 'resumen'); X.click('#nv-na-IM'); }],
      ['Pedir sin soporte: bloqueado', '#nv-na-ok', function () { X.type('#nv-motivo', 'Lo presenta la casa matriz'); X.click('#nv-na-ok'); }],
      ['Adjuntar la carta del grupo y pedir aprobaci\u00f3n', '#nv-soporte', function () { X.type('#nv-soporte', 'carta-grupo-im.pdf'); X.click('#nv-na-ok'); }],
      ['Entrar como la socia y aprobar', '#nv-naapr-IM', function () { X.user('u-soc'); X.open('enc-1', 'resumen'); X.click('#nv-naapr-IM'); var e = nvE(); M.F.simB = { im: e.oblEstado.IM.estado, di: e.oblEstado.DI.estado, il: e.oblEstado.IL.estado, pg: M.PROGS.filter(function (p) { return p.encId === 'enc-1' && p.obl === 'IM'; })[0].estado, ta: M.TAREAS.filter(function (t) { return t.encId === 'enc-1' && t.obl === 'IM' && !t.hecho && !t.cancelada; }).length }; }],
      ['Revertir a Pendiente', '#nv-narev-IM', function () { X.click('#nv-narev-IM'); }]
    ],
    check: function () {
      var e = nvE(), b = M.F.simB || {}, p = M.PROGS.filter(function (q) { return q.encId === 'enc-1' && q.obl === 'IM'; })[0];
      return [M.F.nvBloq >= 1 && b.im === 'No aplica' && b.pg === 'Cancelada' && b.ta === 0 && b.di === M.F.simC.di && b.il === M.F.simC.il && e.oblEstado.IM.estado === 'Pendiente' && !p.activa && p.nvRevisar && nvBit('RN-PT-108'),
        'Sin soporte bloqueado: ' + M.F.nvBloq + ' \u00b7 aprobado: IM ' + b.im + ', programaci\u00f3n ' + b.pg + ', tareas IM abiertas ' + b.ta + ' \u00b7 DI ' + b.di + ' e IL ' + b.il + ' sin cambio \u00b7 tras revertir: IM ' + e.oblEstado.IM.estado + ', programaci\u00f3n ' + (p.activa ? 'activa' : 'pausada para revisar')];
    } });

  caso({ id: 'NV-A06', g: 'Novedades', t: 'El cliente se va a otra firma: cerrar y entregar el expediente', actor: 'u-soc', d: 'Un cliente con todo presentado cambia de firma. La socia cierra el encargo, genera el paquete y fija el fin del acceso al portal.', esperado: 'El paquete lleva entregables, acuses y bit\u00e1cora de descargas, no los papeles internos; el encargo queda Cerrado sin botones de reapertura y el acceso del cliente vence en la fecha fijada.',
    pre: function () { M.F.nvBloq = 0; },
    pasos: [
      ['Abrir el encargo presentado', '#nv-cerrar', function () { X.open('enc-8', 'resumen'); }],
      ['Pulsar Cerrar y entregar: ver el contenido del paquete', '#nv-paquete', function () { X.click('#nv-cerrar'); M.F.simB = M.$('#nv-paquete').innerText; }],
      ['Confirmar con el fin de acceso a 30 d\u00edas', '#nv-cerrar-ok', function () { X.click('#nv-cerrar-ok'); }],
      ['Pasan 31 d\u00edas: el acceso del cliente venci\u00f3', '#nv-pill', function () { M.F.simD = M.novAccesoCliente(M.enc('enc-8')); M.TODAY = M.addDays(M.TODAY, 31); M.F.simE = M.novAccesoCliente(M.enc('enc-8')); X.open('enc-8', 'resumen'); }]
    ],
    check: function () {
      var e = M.enc('enc-8'), t = M.F.simB || '', btn = !!M.$('#nv-susp') || !!M.$('#nv-canc') || !!M.$('#nv-desh') || !!M.$('#nv-cerrar');
      return [!!e.lateral && e.lateral.estado === 'Cerrado' && /Acuses/.test(t) && /No lleva/.test(t) && !btn && M.F.simD === true && M.F.simE === false,
        'Estado: ' + (e.lateral ? e.lateral.estado : '-') + ' \u00b7 paquete con acuses y sin papeles internos: ' + (/No lleva/.test(t) ? 's\u00ed' : 'no') + ' \u00b7 botones de reapertura: ' + (btn ? 's\u00ed' : 'no') + ' \u00b7 acceso del cliente: ' + M.F.simD + ' hoy, ' + M.F.simE + ' a los 31 d\u00edas'];
    } });

  function nvCol(t) { if (t.hecho) { return 6; } var fl = M.FLUJOS[t.flujo]; return fl.pasos[Math.min(t.paso, fl.pasos.length - 1)].col; }
  caso({ id: 'NV-B02', g: 'Novedades', t: 'La socia aprob\u00f3 C-ARR por error y la revierte', actor: 'u-soc', d: 'COMERCIAL AN\u00c1LISIS tiene C-ARR aprobada y est\u00e1 en An\u00e1lisis. La socia nota que aprob\u00f3 el encargo equivocado y revierte la compuerta.', esperado: 'Sin motivo no revierte; con motivo C-ARR vuelve a Pendiente, la aprobaci\u00f3n original queda en el historial, las tareas salen por Devuelto a "Validaci\u00f3n (C-ARR)" y quedan marcadas.',
    pre: function () { M.F.nvBloq = 0; },
    pasos: [
      ['Abrir el encargo en An\u00e1lisis', '#nv-arrrev', function () { X.open('enc-3', 'resumen'); }],
      ['Pulsar Revertir C-ARR: ver el impacto', '#nv-impacto', function () { X.click('#nv-arrrev'); }],
      ['Confirmar sin motivo: bloqueado', '#nv-arrrev-ok', function () { X.click('#nv-arrrev-ok'); }],
      ['Escribir el motivo y revertir', '#nv-motivo', function () { X.type('#nv-motivo', 'Aprob\u00e9 el encargo equivocado'); X.click('#nv-arrrev-ok'); }],
      ['Ver la compuerta en Pendiente', '[data-gate="C-ARR"]', null]
    ],
    check: function () {
      var e = M.enc('enc-3'), g = M.gate(e, 'C-ARR'), ts = M.TAREAS.filter(function (t) { return t.encId === 'enc-3' && !t.hecho; }), h0 = (e.arrHist || [])[0] || {};
      return [M.F.nvBloq >= 1 && !g.ok && h0.aprobo === 'u-soc' && e.etapa === M.COLUMNAS[2] && ts.every(function (t) { return nvCol(t) <= 2 && t.devuelta; }) && (e.bitacora || []).some(function (b) { return b.t.indexOf('REVERTIDA') >= 0; }),
        'Sin motivo bloqueado: ' + M.F.nvBloq + ' \u00b7 C-ARR: ' + (g.ok ? 'aprobada' : 'pendiente') + ' \u00b7 historial: aprob\u00f3 ' + (h0.aprobo ? M.user(h0.aprobo).nombre : '-') + ', revirti\u00f3 ' + (h0.revirtio ? M.user(h0.revirtio).nombre : '-') + ' \u00b7 etapa: ' + e.etapa + ' \u00b7 tareas devueltas: ' + ts.filter(function (t) { return t.devuelta; }).length + ' de ' + ts.length];
    } });

  caso({ id: 'NV-B08', g: 'Novedades', t: 'Devolver una tarjeta a la etapa anterior exige motivo', actor: 'u-ger', d: 'El borrador de una tarea de COMERCIAL AN\u00c1LISIS se hizo con el rango viejo. El gerente la devuelve una columna.', esperado: 'Al retroceder se pide motivo; sin motivo no se mueve; con motivo la tarea vuelve, el flujo sale por Devuelto y se avisa al responsable. El cliente no puede retroceder tarjetas.',
    pre: function () { M.F.nvBloq = 0; },
    pasos: [
      ['Ir al tablero', '#kb', function () { X.go('tablero'); }],
      ['Arrastrar la tarjeta a la columna anterior: pide motivo', '#nv-ret-ok', function () { var t = M.TAREAS.filter(function (x) { return x.encId === 'enc-3' && !x.hecho; })[0]; M.F.simC = { id: t.id, de: nvCol(t) }; M.moverTarea(t, nvCol(t) - 1); M.F.simB = !!M.$('#nv-ret-ok'); }],
      ['Devolver sin motivo: bloqueado', '#nv-ret-ok', function () { X.click('#nv-ret-ok'); M.F.simD = nvCol(M.tarea(M.F.simC.id)); }],
      ['Escribir el motivo y devolver', '#nv-motivo', function () { X.type('#nv-motivo', 'El borrador usa el rango viejo'); X.click('#nv-ret-ok'); }],
      ['El cliente intenta retroceder: no puede', '#kb', function () { X.user('c-adm'); M.F.simE = M.moverTarea(M.tarea(M.F.simC.id), 0); }]
    ],
    check: function () {
      var t = M.tarea(M.F.simC.id), c = nvCol(t);
      return [M.F.simB === true && M.F.simD === M.F.simC.de && M.F.nvBloq >= 1 && c === M.F.simC.de - 1 && !!t.devuelta && M.F.simE === false && (M.enc('enc-3').bitacora || []).some(function (b) { return b.t.indexOf('DEVUELTA') >= 0; }),
        t.codigo + ': pidi\u00f3 motivo ' + (M.F.simB ? 's\u00ed' : 'no') + ' \u00b7 sin motivo qued\u00f3 en ' + M.COLUMNAS[M.F.simD] + ' \u00b7 con motivo pas\u00f3 de ' + M.COLUMNAS[M.F.simC.de] + ' a ' + M.COLUMNAS[c] + ' \u00b7 cliente pudo retroceder: ' + M.F.simE];
    } });

  caso({ id: 'NV-B07', g: 'Novedades', t: 'Se rechaza un comparable por error y se restaura con motivo', actor: 'u-doc', d: 'Diego rechaza "Comparable Diez Inc." y luego ve que el motivo era equivocado.', esperado: 'Restaurar pide motivo; el rango vuelve al valor original; el comparable guarda los dos movimientos en su historial.',
    pre: function () { M.F.nvBloq = 0; M.F.simC = L.rango(M.enc('enc-1').comparables.filter(function (c) { return c.estado === 'Aceptado'; }).map(function (c) { return c.valor; })).med; },
    pasos: [
      ['Abrir el an\u00e1lisis econ\u00f3mico', '.f-tab[data-t="analisis"]', function () { X.open('enc-1', 'analisis'); }],
      ['Rechazar Comparable Diez Inc.', '[data-act="toggleComp"][data-id="cp-9"]', function () { X.click('[data-act="toggleComp"][data-id="cp-9"]'); X.prompt('Funciones distintas'); M.F.simB = L.rango(M.enc('enc-1').comparables.filter(function (c) { return c.estado === 'Aceptado'; }).map(function (c) { return c.valor; })).med; }],
      ['Restaurar sin motivo: bloqueado', '[data-act="toggleComp"][data-id="cp-9"]', function () { X.click('[data-act="toggleComp"][data-id="cp-9"]'); X.prompt(''); M.closeModal(); M.F.simD = M.enc('enc-1').comparables.filter(function (x) { return x.id === 'cp-9'; })[0].estado; }],
      ['Restaurar con motivo', '#pm-in', function () { X.click('[data-act="toggleComp"][data-id="cp-9"]'); X.prompt('El rechazo era por otro comparable'); }]
    ],
    check: function () {
      var e = M.enc('enc-1'), c = e.comparables.filter(function (x) { return x.id === 'cp-9'; })[0], med = L.rango(e.comparables.filter(function (x) { return x.estado === 'Aceptado'; }).map(function (x) { return x.valor; })).med, hs = (c.hist || []).map(function (x) { return x.a; }).join(' > ');
      return [c.estado === 'Aceptado' && M.F.simD === 'Rechazado' && Math.abs(med - M.F.simC) < 1e-9 && Math.abs(M.F.simB - M.F.simC) > 1e-9 && hs === 'Rechazado > Restaurado',
        'Mediana: ' + M.num(M.F.simC, 2) + ' > ' + M.num(M.F.simB, 2) + ' al rechazar > ' + M.num(med, 2) + ' al restaurar \u00b7 sin motivo sigue: ' + M.F.simD + ' \u00b7 historial: ' + hs];
    } });

  caso({ id: 'NV-B04', g: 'Novedades', t: 'La versi\u00f3n publicada tiene un error: nace la versi\u00f3n 2', actor: 'u-ger', d: 'Tras publicar la versi\u00f3n 1 de TECNOLOG\u00cdA SIMULADA, el cliente detecta un error de digitaci\u00f3n.', esperado: 'La versi\u00f3n 1 no se edita ni se sobrescribe; se abre la 2 con motivo; vuelve a necesitar C-EMI; el cliente ve la 2 vigente y la 1 Reemplazada y descargable.',
    pre: function () { M.F.nvBloq = 0; X.user('u-soc'); correrPasos('G09'); X.user('u-ger'); M.F.simC = M.enc('enc-6').doc.pub.sha; },
    pasos: [
      ['Abrir el encargo publicado', '#nv-ver', function () { X.open('enc-6', 'documento'); }],
      ['Pulsar Nueva versi\u00f3n sin motivo: bloqueado', '#nv-ver-ok', function () { X.click('#nv-ver'); X.click('#nv-ver-ok'); }],
      ['Escribir el motivo y abrir la versi\u00f3n 2', '#nv-motivo', function () { X.type('#nv-motivo', 'Error de digitaci\u00f3n en la tabla 3.2'); X.click('#nv-ver-ok'); }],
      ['Publicar sin C-EMI: bloqueado', '#f-pub', function () { X.click('#f-pub'); M.F.simB = !M.enc('enc-6').doc.pub; }],
      ['La socia aprueba de nuevo la emisi\u00f3n', '[data-act="fAprobar"]', function () { X.user('u-soc'); X.open('enc-6', 'resumen'); X.click('[data-act="fAprobar"]'); }],
      ['El gerente publica la versi\u00f3n 2', '#f-pub', function () { X.user('u-ger'); X.open('enc-6', 'documento'); X.click('#f-pub'); }],
      ['Ver los entregables que ve el cliente', '#f-head', function () { M.F.simE = M.entregablesHtml(M.enc('enc-6')); }]
    ],
    check: function () {
      var e = M.enc('enc-6'), p = e.doc.pub, h1 = (e.doc.hist || [])[0] || {}, t = M.F.simE || '';
      return [!!p && p.v === 2 && h1.v === 1 && h1.sha === M.F.simC && h1.estado === 'Reemplazada' && M.F.simB === true && M.F.nvBloq >= 1 && /Reemplazada/.test(t),
        'Vigente: v' + (p ? p.v : '-') + ' \u00b7 v1 ' + (h1.estado || '-') + ' con su huella intacta: ' + (h1.sha === M.F.simC ? 's\u00ed' : 'no') + ' \u00b7 publicar sin C-EMI bloqueado: ' + M.F.simB + ' \u00b7 sin motivo bloqueado: ' + M.F.nvBloq + ' \u00b7 entregables muestran la v1 Reemplazada: ' + (/Reemplazada/.test(t) ? 's\u00ed' : 'no')];
    } });

  function nvBitE(e, txt) { return (e.bitacora || []).some(function (b) { return b.t.indexOf(txt) >= 0; }); }
  caso({ id: 'NV-B01', g: 'Novedades', t: 'El cliente necesita corregir un formulario ya aceptado', actor: 'u-ger', d: 'En INDUSTRIAS MUESTRA el contrato del pr\u00e9stamo cambi\u00f3 despu\u00e9s de aceptado el F2. El gerente lo reabre a pedido del cliente.', esperado: 'Sin motivo no se reabre; con motivo el F2 vuelve a Devuelto, la versi\u00f3n aceptada queda en el historial, lo que depende de \u00e9l queda Desactualizado y C-ARR requiere re-aprobaci\u00f3n.',
    pre: function () { M.F.nvBloq = 0; },
    pasos: [
      ['Abrir los formularios', '#nv-reab', function () { X.open('enc-3', 'formularios'); }],
      ['Reabrir el F2: ver el impacto', '#nv-impacto', function () { X.click('#nv-reab-F2'); }],
      ['Confirmar sin motivo: bloqueado', '#nv-reab-ok', function () { X.click('#nv-reab-ok'); }],
      ['Escribir el motivo y reabrir', '#nv-motivo', function () { X.type('#nv-motivo', 'El contrato del pr\u00e9stamo cambi\u00f3: tasa real 7,2 %'); X.click('#nv-reab-ok'); }]
    ],
    check: function () {
      var e = M.enc('enc-3'), f = e.forms.F2, g = M.gate(e, 'C-ARR');
      return [M.F.nvBloq >= 1 && f.estado === 'Devuelto' && (f.versiones || []).length === 1 && !g.ok && e.arrReq && nvBitE(e, 'REABIERTO'),
        'Sin motivo bloqueado: ' + M.F.nvBloq + ' \u00b7 F2: ' + f.estado + ' \u00b7 versiones guardadas: ' + (f.versiones || []).length + ' \u00b7 C-ARR: ' + (g.ok ? 'aprobada' : 'requiere re-aprobaci\u00f3n')];
    } });

  caso({ id: 'NV-B03', g: 'Novedades', t: 'Aparece un hallazgo A despu\u00e9s de aprobada la emisi\u00f3n', actor: 'u-qa', d: 'La socia aprob\u00f3 C-EMI de TECNOLOG\u00cdA SIMULADA; antes de publicar, Calidad encuentra un error de c\u00e1lculo.', esperado: 'Al registrar el hallazgo A, C-EMI vuelve sola a Pendiente con su motivo y queda en el historial; publicar queda bloqueado.',
    pre: function () { X.user('u-soc'); X.open('enc-6', 'resumen'); X.click('[data-act="fAprobar"]'); X.user('u-qa'); M.F.simC = !!M.enc('enc-6').aprobadoPor; },
    pasos: [
      ['Abrir el encargo con la emisi\u00f3n aprobada', '[data-act="newHallazgo"]', function () { X.open('enc-6', 'resumen'); }],
      ['Registrar el hallazgo A', '#hz-save', function () { X.click('[data-act="newHallazgo"]'); M.$('#hz-sev').value = 'A'; M.$('#hz-tipo').value = 'AL-DI'; M.$('#hz-ri').value = 'RI-07'; M.$('#hz-txt').value = 'Error de c\u00e1lculo en la mediana'; X.click('#hz-save'); }],
      ['El gerente intenta publicar: bloqueado', '#f-pub', function () { X.user('u-ger'); X.open('enc-6', 'documento'); X.click('#f-pub'); }]
    ],
    check: function () {
      var e = M.enc('enc-6');
      return [M.F.simC === true && !e.aprobadoPor && (e.emiHist || []).length === 1 && !(e.doc && e.doc.pub) && nvBitE(e, 'C-EMI vuelve a Pendiente'),
        'Antes: C-EMI ' + (M.F.simC ? 'aprobada' : '-') + ' \u00b7 despu\u00e9s del hallazgo: ' + (e.aprobadoPor ? 'aprobada' : 'pendiente') + ' \u00b7 historial: ' + (e.emiHist || []).length + ' \u00b7 publicado: ' + (e.doc && e.doc.pub ? 's\u00ed' : 'no')];
    } });

  caso({ id: 'NV-B05', g: 'Novedades', t: 'Ya presentada, se descubre un error en la declaraci\u00f3n informativa', actor: 'u-soc', d: 'En un encargo presentado se omiti\u00f3 una operaci\u00f3n. La socia corrige la DI.', esperado: 'Se crea un encargo de correcci\u00f3n enlazado con la sanci\u00f3n reducida al 50 %; lo presentado queda intacto; al cargar el acuse, la DI original queda Corregida.',
    pre: function () { M.F.nvBloq = 0; M.F.simC = M.enc('enc-8').operaciones.length; },
    pasos: [
      ['Abrir el encargo presentado', '#nv-corr-DI', function () { X.open('enc-8', 'resumen'); }],
      ['Pulsar Corregir en la DI: ver la sanci\u00f3n', '#nv-sanc', function () { X.click('#nv-corr-DI'); M.F.simB = M.$('#nv-sanc').innerText; }],
      ['Crear el encargo de correcci\u00f3n', '#nv-corr-ok', function () { X.click('#nv-corr-ok'); M.F.simD = M.enc('enc-8').oblEstado.DI.estado; }],
      ['Agregar la operaci\u00f3n omitida en la correcci\u00f3n', '#f-head', function () { M.lastCorr.operaciones.push(JSON.parse(JSON.stringify(M.lastCorr.operaciones[0]))); X.open(M.lastCorr.id, 'resumen'); }],
      ['Cargar el acuse de la correcci\u00f3n', '#nv-acuse-corr', function () { X.click('#nv-acuse-corr'); }]
    ],
    check: function () {
      var o = M.enc('enc-8'), n = M.lastCorr || {};
      return [n.corrigeDe === 'enc-8' && /50 %/.test(M.F.simB || '') && M.F.simD === 'Presentada' && o.operaciones.length === M.F.simC && o.oblEstado.DI.estado === 'Corregida' && n.oblEstado.DI.estado === 'Presentada',
        'Correcci\u00f3n ' + (n.codigo || '-') + ' enlazada \u00b7 sanci\u00f3n reducida al 50 %: ' + (/50 %/.test(M.F.simB || '') ? 's\u00ed' : 'no') + ' \u00b7 original al crear: ' + M.F.simD + ' \u00b7 operaciones del original ' + o.operaciones.length + ' de ' + M.F.simC + ' \u00b7 al cargar el acuse: ' + o.oblEstado.DI.estado];
    } });

  caso({ id: 'NV-B06', g: 'Novedades', t: 'Corregir el informe local presentado: cu\u00e1nto cuesta y cu\u00e1ndo ya no se puede', actor: 'u-soc', d: 'Hay que cambiar el m\u00e9todo de una operaci\u00f3n del IL presentado.', esperado: 'Voluntaria: 1 % con tope 5.000 UVT; tras requerimiento: 4 % con tope 20.000 UVT; tras liquidaci\u00f3n oficial: bloqueado.',
    pre: function () { M.F.nvBloq = 0; },
    pasos: [
      ['Abrir el encargo y pulsar Corregir en el IL', '#nv-sanc', function () { X.open('enc-8', 'resumen'); X.click('#nv-corr-IL'); M.F.simB = M.$('#nv-sanc').innerText; }],
      ['Cambiar a "despu\u00e9s de requerimiento"', '#nv-sit', function () { X.set('#nv-sit', 'req'); M.F.simC = M.$('#nv-sanc').innerText; }],
      ['Cambiar a "despu\u00e9s de liquidaci\u00f3n oficial" e intentar: bloqueado', '#nv-corr-ok', function () { X.set('#nv-sit', 'liq'); X.click('#nv-corr-ok'); }]
    ],
    check: function () {
      var b = M.F.simB || '', c = M.F.simC || '', o = M.enc('enc-8');
      return [/1 %/.test(b) && /5\.000 UVT/.test(b) && /4 %/.test(c) && /20\.000 UVT/.test(c) && M.F.nvBloq >= 1 && !(o.correcciones || []).length,
        'Voluntaria: ' + (b.match(/= [^(]+/) || ['-'])[0] + ' \u00b7 tras requerimiento: ' + (c.match(/= [^(]+/) || ['-'])[0] + ' \u00b7 tras liquidaci\u00f3n oficial: bloqueado (' + M.F.nvBloq + ') \u00b7 correcciones creadas: ' + (o.correcciones || []).length];
    } });

  function kdm(k) { X.click('#nv-' + k.toLowerCase()); }
  function ultIng() { var a = nvE().ingestas || []; return a[a.length - 1] || {}; }
  function abrirLab() { X.open('enc-1', 'formularios'); }
  caso({ id: 'NV-C01', g: 'Novedades', t: 'Matriz con las columnas en otro orden y sin Tax ID', actor: 'u-doc', d: 'El cliente cambi\u00f3 el orden de las columnas y borr\u00f3 la de Tax ID (KDM-01).', esperado: 'Se propone el mapeo por encabezado; por faltar una columna obligatoria se rechaza el archivo completo; ninguna fila queda a medio cargar.',
    pre: function () { M.F.simC = nvE().operaciones.length; },
    pasos: [['Abrir el laboratorio de datos', '#nv-kdm', abrirLab], ['Importar KDM-01', '#nv-kdm-res', function () { kdm('KDM-01'); M.F.simB = !!M.$('#nv-kdm-falta'); }]],
    check: function () { var n = nvE().operaciones.length; return [M.F.simB && n === M.F.simC && ultIng().res === 'Rechazado completo', 'Mapeo propuesto y falta Tax ID: ' + (M.F.simB ? 's\u00ed' : 'no') + ' \u00b7 filas ' + n + ' de ' + M.F.simC + ' \u00b7 resultado: ' + ultIng().res]; } });

  caso({ id: 'NV-C02', g: 'Novedades', t: 'N\u00fameros con formato de otro pa\u00eds', actor: 'u-doc', d: 'La matriz viene con separadores de EE. UU. (KDM-02).', esperado: 'Se muestra c\u00f3mo se ley\u00f3 cada valor y nada se carga hasta confirmar; al confirmar, 1,234,567.89 entra como 1.234.567,89.',
    pre: function () { M.F.simC = nvE().operaciones.length; },
    pasos: [['Abrir el laboratorio', '#nv-kdm', abrirLab], ['Importar KDM-02: vista previa', '#nv-prev', function () { kdm('KDM-02'); M.F.simB = M.$('#nv-prev').innerText; }],
      ['Cerrar sin confirmar: no se carga nada', '#nv-kdm', function () { M.closeModal(); M.F.simD = nvE().operaciones.length; }],
      ['Importar otra vez y confirmar el formato', '#nv-kdm-conf', function () { kdm('KDM-02'); X.click('#nv-kdm-conf'); }]],
    check: function () { var o = nvE().operaciones.filter(function (x) { return x.nvUS === '1,234,567.89'; })[0]; return [/1\.234\.567,89/.test(M.F.simB || '') && M.F.simD === M.F.simC && !!o && Math.abs(o.monto - 1234567.89) < 1e-6, 'Vista previa correcta: ' + (/1\.234\.567,89/.test(M.F.simB || '') ? 's\u00ed' : 'no') + ' \u00b7 sin confirmar: ' + (M.F.simD - M.F.simC) + ' filas \u00b7 1,234,567.89 entr\u00f3 como ' + (o ? M.num(o.monto, 2) : '-')]; } });

  caso({ id: 'NV-C03', g: 'Novedades', t: 'Archivo vac\u00edo, protegido o con virus', actor: 'u-ger', d: 'Se cargan KDM-03 (protegido), KDM-04 (EICAR) y KDM-05 (0 bytes).', esperado: 'Los tres quedan rechazados o en cuarentena con su motivo; ninguno entra al expediente; se avisa al cliente y al gerente.',
    pasos: [['Abrir el laboratorio', '#nv-kdm', abrirLab], ['Cargar el PDF protegido', '#nv-kdm-res', function () { kdm('KDM-03'); M.closeModal(); }], ['Cargar el archivo con EICAR', '#nv-kdm-res', function () { kdm('KDM-04'); M.closeModal(); }], ['Cargar el archivo vac\u00edo', '#nv-kdm-res', function () { kdm('KDM-05'); }]],
    check: function () { var e = nvE(), q = e.cuarentena || [], nom = q.map(function (x) { return x.n; }), dentro = (e.expediente || []).filter(function (r) { return nom.indexOf(r.nombre) >= 0; }).length; return [q.length === 3 && dentro === 0 && q.some(function (x) { return x.estado === 'En cuarentena'; }), q.map(function (x) { return x.estado + ': ' + x.motivo; }).join(' \u00b7 ') + ' \u00b7 en el expediente: ' + dentro]; } });

  caso({ id: 'NV-C04', g: 'Novedades', t: 'El mismo archivo dos veces y una versi\u00f3n nueva', actor: 'c-adm', d: 'Se suben los EEFF dos veces (KDM-06) y luego una versi\u00f3n corregida (KDM-06b).', esperado: 'El duplicado se detecta por la huella y no se agrega; la versi\u00f3n nueva deja la anterior en Reemplazado y lo que depende de los EEFF queda Desactualizado.',
    pre: function () { X.user('u-ger'); },
    pasos: [['Abrir el laboratorio', '#nv-kdm', abrirLab], ['Subir los EEFF', '#nv-kdm-res', function () { kdm('KDM-06'); M.closeModal(); }], ['Subirlos otra vez', '#nv-kdm-res', function () { kdm('KDM-06'); M.closeModal(); }], ['Subir la versi\u00f3n corregida', '#nv-kdm-res', function () { kdm('KDM-06b'); }]],
    check: function () { var e = nvE(), x = (e.expediente || []).filter(function (r) { return r.nombre === 'eeff-2025-firmados.pdf'; }), vivos = x.filter(function (r) { return r.estado !== 'Reemplazado'; }).length, rem = x.filter(function (r) { return r.estado === 'Reemplazado'; }).length, dup = (e.ingestas || []).some(function (i) { return i.res === 'Duplicado'; }); return [dup && vivos === 1 && rem >= 1 && e.eeffDesact, 'Duplicado detectado: ' + (dup ? 's\u00ed' : 'no') + ' \u00b7 versiones: ' + x.length + ' (vigente ' + vivos + ', reemplazadas ' + rem + ') \u00b7 dependientes desactualizados: ' + (e.eeffDesact ? 's\u00ed' : 'no')]; } });

  caso({ id: 'NV-C05', g: 'Novedades', t: 'EEFF de otro a\u00f1o', actor: 'u-ger', d: 'Llegan los EEFF de 2024 para el AG 2025 (KDM-07).', esperado: 'Alerta de periodo; no se aceptan sin observaci\u00f3n firmada; con ella quedan aceptados y trazados.',
    pre: function () { M.F.nvBloq = 0; },
    pasos: [['Abrir el laboratorio', '#nv-kdm', abrirLab], ['Cargar KDM-07', '#nv-kdm-res', function () { kdm('KDM-07'); }], ['Aceptar sin observaci\u00f3n: bloqueado', '#nv-eeff-acep', function () { X.click('#nv-eeff-acep'); }], ['Aceptar con observaci\u00f3n firmada', '#nv-obs', function () { X.type('#nv-obs', 'El cliente confirma que son los definitivos; el 2025 llega en agosto'); X.click('#nv-eeff-acep'); }]],
    check: function () { var a = nvE().eeffAlerta || {}; return [M.F.nvBloq >= 1 && a.periodo === 2024 && a.estado === 'Aceptado con observaci\u00f3n', 'Periodo detectado: ' + a.periodo + ' \u00b7 sin observaci\u00f3n bloqueado: ' + M.F.nvBloq + ' \u00b7 estado: ' + a.estado]; } });

  caso({ id: 'NV-C06', g: 'Novedades', t: 'Montos en otra moneda', actor: 'u-doc', d: 'La matriz viene en USD marcada como COP (KDM-08).', esperado: 'Alerta por orden de magnitud frente a los EEFF; se convierte con la TRM de los par\u00e1metros y la conversi\u00f3n queda trazada en cada fila.',
    pasos: [['Abrir el laboratorio', '#nv-kdm', abrirLab], ['Importar KDM-08: alerta', '#nv-kdm-mot', function () { kdm('KDM-08'); M.F.simB = M.$('#nv-kdm-mot').innerText; }], ['Convertir con la TRM', '#nv-usd', function () { X.click('#nv-usd'); }]],
    check: function () { var o = nvE().operaciones.filter(function (x) { return x.conv; }); return [/USD/.test(M.F.simB || '') && o.length === 2 && o[0].monto === 650000 * 4000, 'Alerta de moneda: ' + (/USD/.test(M.F.simB || '') ? 's\u00ed' : 'no') + ' \u00b7 filas convertidas: ' + o.length + ' \u00b7 ' + (o[0] ? o[0].conv + ' = ' + M.money(o[0].monto) : '-')]; } });

  caso({ id: 'NV-C07', g: 'Novedades', t: 'La matriz no cuadra con los EEFF', actor: 'u-doc', d: 'Las operaciones con vinculados superan en 12 % los ingresos de los EEFF (KDM-10).', esperado: 'La carga se permite con una observaci\u00f3n; C-AM queda bloqueada hasta cerrarla con explicaci\u00f3n.',
    pre: function () { M.F.nvBloq = 0; },
    pasos: [['Abrir el laboratorio', '#nv-kdm', abrirLab], ['Importar KDM-10', '#nv-kdm-res', function () { kdm('KDM-10'); M.F.simB = M.gate(nvE(), 'C-AM').motivo; }], ['Cerrar sin explicaci\u00f3n: bloqueado', '#nv-cuadre-ok', function () { X.click('#nv-cuadre-ok'); }], ['Cerrar con explicaci\u00f3n', '#nv-obs', function () { X.type('#nv-obs', 'Incluye reembolsos de gastos que no son ingreso'); X.click('#nv-cuadre-ok'); }]],
    check: function () { var g = M.gate(nvE(), 'C-AM'); return [/cuadre/.test(M.F.simB || '') && M.F.nvBloq >= 1 && nvE().obsCuadre.estado === 'Cerrada' && !/cuadre/.test(g.motivo), 'C-AM con la observaci\u00f3n abierta: "' + M.F.simB + '" \u00b7 sin explicaci\u00f3n bloqueado: ' + M.F.nvBloq + ' \u00b7 despu\u00e9s: ' + g.motivo]; } });

  caso({ id: 'NV-C08', g: 'Novedades', t: 'Vinculado duplicado y DV errado', actor: 'u-ger', d: 'Llegan dos vinculados con el mismo Tax ID y un NIT con DV errado (KDM-09).', esperado: 'Se propone unir por Tax ID, no por nombre; al unir, las operaciones pasan al que queda y el registro original se conserva; el DV errado no se acepta.',
    pasos: [['Abrir el laboratorio', '#nv-kdm', abrirLab], ['Importar KDM-09', '#nv-kdm-mot', function () { kdm('KDM-09'); M.F.simB = M.$('#nv-kdm-res').innerText; }], ['Unir los vinculados', '#nv-unir', function () { X.click('#nv-unir'); }]],
    check: function () { var e = nvE(), dup = e.vinculados.some(function (v) { return v.id === 'v-dup'; }), opsDup = e.operaciones.filter(function (o) { return o.vinculadoId === 'v-dup'; }).length, un = (e.vinculadosUnidos || []).length; return [/Tax ID/.test(M.F.simB || '') && /DV errado/.test(M.F.simB || '') && !dup && opsDup === 0 && un === 1, 'Propuesta por Tax ID y DV rechazado: ' + (/DV errado/.test(M.F.simB || '') ? 's\u00ed' : 'no') + ' \u00b7 duplicado activo: ' + dup + ' \u00b7 operaciones sin reasignar: ' + opsDup + ' \u00b7 registro conservado: ' + un]; } });

  caso({ id: 'NV-C09', g: 'Novedades', t: 'Operaci\u00f3n fuera del a\u00f1o y monto negativo', actor: 'u-doc', d: 'La matriz trae una operaci\u00f3n de 2026 y un monto negativo (KDM-11).', esperado: 'Ambas aparecen como error A en la celda exacta.',
    pasos: [['Abrir el laboratorio', '#nv-kdm', abrirLab], ['Importar KDM-11', '#nv-kdm-res', function () { kdm('KDM-11'); }], ['Ver la validaci\u00f3n de la matriz', '#f-head', function () { M.closeModal(); X.open('enc-1', 'matriz'); }]],
    check: function () { var v = M.L.validarMatriz(nvE()).filter(function (x) { return /fuera del AG|Monto negativo/.test(x.txt); }); return [v.length === 2 && v.every(function (x) { return x.sev === 'A' && x.celda; }), v.map(function (x) { return x.sev + ' ' + x.celda + ': ' + x.txt; }).join(' \u00b7 ')]; } });

  caso({ id: 'NV-C10', g: 'Novedades', t: 'Plantilla vieja', actor: 'c-adm', d: 'El cliente usa la plantilla F2 de la versi\u00f3n anterior (KDM-14).', esperado: 'Se detecta la versi\u00f3n, se rechaza con el enlace a la vigente y no se lee ninguna fila.',
    pre: function () { X.user('u-ger'); M.F.simC = nvE().operaciones.length; },
    pasos: [['Abrir el laboratorio', '#nv-kdm', abrirLab], ['Cargar KDM-14', '#nv-kdm-mot', function () { kdm('KDM-14'); M.F.simB = M.$('#nv-kdm-mot').innerText; }]],
    check: function () { return [/versi\u00f3n 2/.test(M.F.simB || '') && nvE().operaciones.length === M.F.simC && ultIng().res === 'Rechazado', 'Rechazo con enlace a la vigente: ' + (/versi\u00f3n 2/.test(M.F.simB || '') ? 's\u00ed' : 'no') + ' \u00b7 filas le\u00eddas: ' + (nvE().operaciones.length - M.F.simC)]; } });

  caso({ id: 'NV-C11', g: 'Novedades', t: 'Un insumo cargado en la entidad equivocada del grupo', actor: 'u-ger', d: 'Un archivo de EMPRESA DEMO era de otra entidad del grupo.', esperado: 'Se mueve con su RI-nn y su huella; en el origen queda como Movido, no borrado; no se puede mover a otro cliente.',
    pre: function () { M.F.nvBloq = 0; abrirLab(); kdm('KDM-06b'); M.closeModal(); },
    pasos: [['Abrir los formularios', '#nv-mover', abrirLab], ['Intentar moverlo a otro cliente: bloqueado', '#nv-mover-ok', function () { X.set('#nv-mover-dest', 'enc-3'); X.click('#nv-mover-ok'); }], ['Moverlo a la entidad del grupo', '#nv-mover-ok', function () { X.set('#nv-mover-dest', 'enc-10'); M.F.simB = M.$('#nv-mover-ok').getAttribute('data-ri'); X.click('#nv-mover-ok'); }]],
    check: function () { var e = nvE(), o = (e.expediente || []).filter(function (r) { return r.ri === M.F.simB; }), d = (M.enc('enc-10').expediente || []).filter(function (r) { return r.movidoDe === e.codigo; })[0]; return [M.F.nvBloq >= 1 && o.some(function (r) { return r.estado === 'Movido'; }) && !!d && d.sha === o.filter(function (r) { return r.estado === 'Movido'; })[0].sha, 'A otro cliente: bloqueado (' + M.F.nvBloq + ') \u00b7 origen: ' + o.map(function (r) { return r.estado || 'Disponible'; }).join(', ') + ' \u00b7 destino con la misma huella: ' + (d ? 's\u00ed' : 'no')]; } });

  caso({ id: 'NV-D01', g: 'Novedades', t: 'Doble clic en Enviar y en Aprobar', actor: 'u-soc', d: 'Con la red lenta llega dos veces el clic de Enviar del F3 y dos veces el de Aprobar C-ARR.', esperado: 'Una sola acci\u00f3n, una sola entrada en la bit\u00e1cora; el segundo env\u00edo se ignora sin error.',
    pre: function () { var e = M.enc('enc-2'); ['F1', 'F2', 'F3', 'F4'].forEach(function (k) { e.forms[k].estado = 'Aceptado'; }); e.arrPor = null; M.fillForm(M.enc('enc-1'), 'F3'); M.F.nvIgn = 0; M.persist(); },
    pasos: [
      ['Mario env\u00eda el F3 con doble clic', '#tab-portal [data-form="F3"]', function () { X.user('c-adm'); X.click('#tab-portal [data-form="F3"]'); X.click('[data-act="formSubmit"]'); M.$('#ver-chk').checked = true; var b = M.$('#ver-ok'); M.ACT.formEnviarOk(b); M.ACT.formEnviarOk(b); }],
      ['La socia aprueba C-ARR con doble clic', '#f-arr', function () { X.user('u-soc'); X.open('enc-2', 'resumen'); M.ACT.fArr(); M.ACT.fArr(); }]
    ],
    check: function () { var n = M.enc('enc-2').bitacora.filter(function (b) { return b.t.indexOf('C-ARR aprobada') >= 0; }).length, f3 = M.enc('enc-1').forms.F3.estado; return [n === 1 && f3 === 'Enviado' && M.F.nvIgn === 1, 'F3: ' + f3 + ' (segundo env\u00edo ignorado: ' + M.F.nvIgn + ') \u00b7 entradas "C-ARR aprobada": ' + n]; } });

  caso({ id: 'NV-D02', g: 'Novedades', t: 'Dos personas editan la misma secci\u00f3n a la vez', actor: 'u-doc', d: 'Diego abre una secci\u00f3n del documento; mientras la edita, Andr\u00e9s guarda la suya.', esperado: 'Al guardar, Diego ve el conflicto con las dos versiones para comparar; lo de Andr\u00e9s no se pisa.',
    pre: function () { var e = M.enc('enc-4'); M.F.simC = M.docNodos(e).filter(function (n) { return e.doc.nodos[n.c] && e.doc.nodos[n.c].texto; })[0].c; },
    pasos: [
      ['Abrir la secci\u00f3n en el documento', '[data-act="novEditNodo"]', function () { X.open('enc-4', 'documento'); X.click('[data-act="docSel"][data-node="' + M.F.simC + '"]'); }],
      ['Diego abre el editor', '#nv-nodo-txt', function () { X.click('[data-act="novEditNodo"]'); }],
      ['Mientras tanto Andr\u00e9s guarda su versi\u00f3n', '#nv-nodo-txt', function () { var e = M.enc('enc-4'); M.novGuardarNodo(e, M.F.simC, 'Texto de Andr\u00e9s', e.doc.nodos[M.F.simC].ver || 0, 'u-ger'); }],
      ['Diego guarda: conflicto', '#nv-conf', function () { M.$('#nv-nodo-txt').value = 'Texto de Diego'; X.click('#nv-edit-save'); }]
    ],
    check: function () { var s = M.enc('enc-4').doc.nodos[M.F.simC], c = !!M.$('#nv-conf'), suyo = (M.$('#nv-conf-suyo') || {}).innerText; return [c && s.texto === 'Texto de Andr\u00e9s' && suyo === 'Texto de Diego' && nvBitE(M.enc('enc-4'), 'Conflicto'), 'Conflicto mostrado: ' + c + ' \u00b7 guardado: "' + s.texto + '" \u00b7 lo de Diego para comparar: "' + suyo + '"']; } });

  caso({ id: 'NV-D03', g: 'Novedades', t: 'El documentador se va con tareas abiertas', actor: 'u-soc', d: 'Diego se retira de la firma con tareas y encargos a su cargo.', esperado: 'No se desactiva sin reasignar; al reasignar, tareas y encargos pasan completos y Diego pierde el acceso.',
    pre: function () { M.F.nvBloq = 0; M.F.simC = M.TAREAS.filter(function (t) { return t.responsableId === 'u-doc' && !t.hecho; }).length; },
    pasos: [
      ['Abrir un encargo y pulsar Retiro', '#nv-retiro', function () { X.open('enc-1', 'resumen'); X.click('#nv-retiro'); }],
      ['Desactivar sin reasignar: bloqueado', '#nv-retiro-ok', function () { X.click('#nv-retiro-ok'); }],
      ['Reasignar al gerente y desactivar', '#nv-reasig', function () { X.set('#nv-reasig', 'u-ger'); X.click('#nv-retiro-ok'); }]
    ],
    check: function () { var t = M.TAREAS.filter(function (x) { return x.responsableId === 'u-doc' && !x.hecho && !x.cancelada; }).length, en = M.ENCARGOS.filter(function (x) { return x.docId === 'u-doc'; }).length; return [M.F.nvBloq >= 1 && t === 0 && en === 0 && !M.novPuedeEntrar('u-doc'), 'Sin reasignar bloqueado: ' + M.F.nvBloq + ' \u00b7 tareas de Diego: ' + M.F.simC + ' > ' + t + ' \u00b7 encargos a su nombre: ' + en + ' \u00b7 puede entrar: ' + M.novPuedeEntrar('u-doc')]; } });

  caso({ id: 'NV-D04', g: 'Novedades', t: 'Cambia la administradora del cliente', actor: 'u-ger', d: 'Mario (C-ADM de EMPRESA DEMO) renuncia; Paula toma el rol.', esperado: 'No se revoca a Mario sin transferir antes; al transferir, Paula es C-ADM, Mario pierde el acceso, sus invitaciones siguen vigentes y nunca falta administrador.',
    pre: function () { M.F.nvBloq = 0; M.INVIT.push({ id: 'inv-nvd04', nombre: 'Invitada Prueba', correo: 'invitada@empresademo.test', tipo: 'Colaborador', secs: ['F1'], vence: '', clienteId: 'cl-1', inv: M.iso(M.TODAY), estado: 'Invitado' }); M.F.simC = nvE().bitacora.filter(function (b) { return b.u === 'c-adm'; }).length; },
    pasos: [
      ['Abrir los accesos del cliente', '#nv-adm', function () { X.open('enc-1', 'formularios'); }],
      ['Revocar a Mario primero: bloqueado', '#nv-rev-adm', function () { X.click('#nv-rev-adm'); }],
      ['Transferir el rol a Paula', '#nv-transf-c-col', function () { X.click('#nv-transf-c-col'); }]
    ],
    check: function () { var p = M.user('c-col'), m = M.user('c-adm'), inv = M.INVIT.filter(function (x) { return x.id === 'inv-nvd04'; })[0], adms = M.USERS.filter(function (u) { return u.clienteId === 'cl-1' && u.rol === 'C-ADM' && u.activo !== false; }).length, bm = nvE().bitacora.filter(function (b) { return b.u === 'c-adm'; }).length; M.INVIT = M.INVIT.filter(function (x) { return x.id !== 'inv-nvd04'; }); return [M.F.nvBloq >= 1 && p.rol === 'C-ADM' && m.activo === false && inv.estado === 'Invitado' && inv.invitadoPor === 'c-adm' && adms === 1 && bm === M.F.simC, 'Revocar primero: bloqueado (' + M.F.nvBloq + ') \u00b7 Paula: ' + p.rol + ' \u00b7 Mario activo: ' + (m.activo !== false) + ' \u00b7 invitaci\u00f3n de Mario: ' + inv.estado + ' \u00b7 administradores activos: ' + adms + ' \u00b7 entradas de Mario en la bit\u00e1cora intactas: ' + bm]; } });

  caso({ id: 'NV-D05', g: 'Novedades', t: 'Saltarse el orden de los pasos', actor: 'c-adm', d: 'Mario carga el acuse de la DI antes de que la firma emita; el gerente intenta presentar sin C-EMI.', esperado: 'Ambas acciones se bloquean con un mensaje que dice qu\u00e9 falta y qui\u00e9n lo tiene.',
    pasos: [
      ['El portal de Mario no ofrece cargar acuses antes de la emisi\u00f3n', '#f-head', function () { X.open('enc-1', 'resumen'); M.F.simD = !M.$('#ac-in-DI'); }],
      ['Aunque la petici\u00f3n llegue igual, se bloquea', '#f-head', function () { var i = document.createElement('input'); i.id = 'ac-in-DI'; i.value = '912345678'; document.body.appendChild(i); M.ACT.cargarAcuse({ getAttribute: function () { return 'DI'; } }); i.remove(); }],
      ['El gerente intenta presentar sin C-EMI', '#f-head', function () { X.user('u-ger'); X.open('enc-1', 'resumen'); M.F.simB = M.ACT.fPresentar(); }]
    ],
    check: function () { var e = nvE(); return [M.F.simD === true && e.oblEstado.DI.estado === 'Pendiente' && /socia/.test(M.F.nvMsg || '') && M.F.simB === false && !e.presentado, 'Portal sin opci\u00f3n de acuse: ' + M.F.simD + ' \u00b7 petici\u00f3n forzada: bloqueada ("' + (M.F.nvMsg || '-') + '") \u00b7 DI: ' + e.oblEstado.DI.estado + ' \u00b7 presentar sin C-EMI: ' + (M.F.simB === false ? 'bloqueado' : 'permitido')]; } });

  caso({ id: 'NV-D06', g: 'Novedades', t: 'Aprobar el propio trabajo', actor: 'u-doc', d: 'Diego tambi\u00e9n tiene rol de Calidad e intenta cerrar un hallazgo sobre su propio encargo.', esperado: 'Se bloquea por segregaci\u00f3n; el hallazgo sigue Abierto y el intento queda registrado.',
    pre: function () { M.F.nvBloq = 0; var u = M.user('u-doc'); u.rol = 'T-QA'; X.user('u-doc'); },
    pasos: [['Abrir el encargo con el hallazgo', '[data-act="closeHallazgo"]', function () { X.open('enc-4', 'resumen'); }], ['Intentar cerrarlo', '[data-act="closeHallazgo"]', function () { X.click('[data-act="closeHallazgo"]'); }]],
    check: function () { var e = M.enc('enc-4'), x = e.hallazgos[0]; return [M.F.nvBloq >= 1 && x.estado === 'Abierto' && nvBitE(e, 'segregaci'), 'Hallazgo: ' + x.estado + ' \u00b7 intento registrado: ' + (nvBitE(e, 'segregaci') ? 's\u00ed' : 'no')]; } });

  caso({ id: 'NV-D07', g: 'Novedades', t: 'La sesi\u00f3n vence mientras se diligencia', actor: 'c-adm', d: 'Mario escribe parte del F3 y se va 40 minutos; la sesi\u00f3n vence.', esperado: 'Lo escrito queda guardado y se recupera al volver; el formulario no se env\u00eda incompleto.',
    pasos: [
      ['Abrir el F3 y escribir un dato', '#tab-portal [data-form="F3"]', function () { X.click('#tab-portal [data-form="F3"]'); var inp = M.$$('input.in[data-on]').filter(function (i) { return i.type === 'text' && !i.readOnly && !i.disabled; })[0]; M.F.simC = inp.getAttribute('data-k') || inp.getAttribute('data-f'); inp.value = 'Dato a medio llenar'; inp.dispatchEvent(new Event('change', { bubbles: true })); inp.dispatchEvent(new Event('input', { bubbles: true })); }],
      ['Pasan 40 minutos: la sesi\u00f3n vence', '#f-head', function () { M.novExpirar(); }],
      ['Volver a entrar y abrir el F3', '#tab-portal [data-form="F3"]', function () { X.user('c-adm'); X.click('#tab-portal [data-form="F3"]'); }]
    ],
    check: function () { var f = nvE().forms.F3, s = JSON.stringify(f.datos || {}); return [M.F.nvRecupOk === true && s.indexOf('Dato a medio llenar') >= 0 && f.estado !== 'Enviado', 'Recuperado: ' + (M.F.nvRecupOk ? 's\u00ed' : 'no') + ' \u00b7 dato guardado: ' + (s.indexOf('Dato a medio llenar') >= 0 ? 's\u00ed' : 'no') + ' \u00b7 F3: ' + f.estado]; } });

  caso({ id: 'NV-D08', g: 'Novedades', t: 'Responder la observaci\u00f3n sin corregir el dato', actor: 'u-ger', d: 'El gerente observa el campo Contratos del F2; Mario responde "ya est\u00e1" sin cambiar nada.', esperado: 'La observaci\u00f3n queda Respondida (no Cerrada), el sistema marca que el dato no cambi\u00f3 y el gerente la reabre.',
    pre: function () { M.fillForm(M.enc('enc-1'), 'F2'); M.persist(); },
    pasos: [
      ['Observar el campo Contratos y devolver', '#obs-contratos', function () { X.open('enc-1', 'formularios'); X.click('#f-body [data-form="F2"]'); X.click('#obs-contratos'); X.prompt('Adjunte la versi\u00f3n firmada'); X.click('[data-act="formDevolver"]'); }],
      ['Mario responde sin cambiar el dato', '#obs-resp-contratos', function () { X.user('c-adm'); X.click('#tab-portal [data-form="F2"]'); X.click('#obs-resp-contratos'); X.prompt('Ya est\u00e1'); }],
      ['El gerente ve la marca y reabre', '#obs-reab-contratos', function () { X.user('u-ger'); X.open('enc-1', 'formularios'); X.click('#f-body [data-form="F2"]'); M.F.simB = !!M.$('#obs-sincambio-contratos'); X.click('#obs-reab-contratos'); }]
    ],
    check: function () { var oc = nvE().forms.F2.obsCampo.contratos; return [M.F.simB && oc.sinCambio && oc.estado === 'Abierta' && oc.reabierta === 1, 'Marca "el dato no cambi\u00f3": ' + (M.F.simB ? 's\u00ed' : 'no') + ' \u00b7 estado tras reabrir: ' + oc.estado]; } });

  function parIn(k) { return '#tab-params input[data-ag="2025"][data-k="' + k + '"]'; }
  function reabrir2025(mot) {
    X.user('u-met'); X.go('params'); X.click('#nv-par-reab-2025'); X.type('#nv-motivo', mot); X.click('#nv-par-reab-ok');
    X.user('u-soc'); X.go('params'); X.click('#nv-par-reabapr-2025'); X.user('u-met'); X.go('params');
  }
  function aprobar2025(fuente) {
    X.set('#nv-par-fuente-2025', fuente); X.click('#nv-par-imp-2025'); M.F.simB = M.$('#nv-imp-res').innerText; M.closeModal();
    X.user('u-soc'); X.go('params'); X.click('[data-act="aprobarParams"][data-ag="2025"]');
  }
  caso({ id: 'NV-E01', g: 'Novedades', t: 'Los par\u00e1metros del a\u00f1o estaban mal y hay que reabrirlos', actor: 'u-met', d: 'La UVT 2025 se aprob\u00f3 mal digitada; Laura pide la reapertura y la corrige.', esperado: 'La lista de impacto aparece antes de aprobar; se marcan los encargos que ganan o pierden una obligaci\u00f3n; los presentados no se tocan y solo reciben una alerta; todo queda trazado.',
    pre: function () { M.F.nvBloq = 0; M.F.simC = JSON.stringify(M.enc('enc-8').oblEstado); },
    pasos: [
      ['Laura pide la reapertura y la socia la aprueba', '#nv-par-abierta-2025', function () { reabrir2025('La UVT 2025 qued\u00f3 mal digitada'); }],
      ['Laura corrige la UVT', parIn('uvt'), function () { X.set(parIn('uvt'), '55000'); }],
      ['La socia aprueba sin ver el impacto: bloqueado', '[data-act="aprobarParams"][data-ag="2025"]', function () { X.user('u-soc'); X.go('params'); X.set('#nv-par-fuente-2025', 'Res. DIAN de UVT [ficticia para la prueba]'); X.click('[data-act="aprobarParams"][data-ag="2025"]'); M.F.simD = M.PARAMS[2025].estado; }],
      ['Ver el impacto y aprobar', '#nv-par-imp-2025', function () { aprobar2025('Res. DIAN de UVT [ficticia para la prueba]'); }]
    ],
    check: function () { var e10 = M.enc('enc-10'), e8 = M.enc('enc-8'), oc = e10.oblCambio || { pierde: [] }; return [M.F.nvBloq >= 1 && M.F.simD === 'Borrador' && /10 encargo/.test(M.F.simB || '') && M.PARAMS[2025].estado === 'Aprobado' && oc.pierde.indexOf('DI') >= 0 && !!e8.alertaParams && JSON.stringify(e8.oblEstado) === M.F.simC && nvBitE(e10, 'Recalculo por par'), 'Sin ver impacto: bloqueado (' + M.F.nvBloq + ') \u00b7 ' + (M.F.simB || '-') + ' \u00b7 DEMO LOG\u00cdSTICA pierde: ' + oc.pierde.join(', ') + ' \u00b7 presentado con alerta y sin cambios: ' + (!!e8.alertaParams && JSON.stringify(e8.oblEstado) === M.F.simC)]; } });

  caso({ id: 'NV-E02', g: 'Novedades', t: 'Un decreto corre el vencimiento de la DI', actor: 'u-met', d: 'Un decreto [ficticio para la prueba] corre una semana el vencimiento de la DI.', esperado: 'Los vencimientos se mueven; programaciones y tareas cambian de fecha sin duplicarse; se avisa a los gerentes.',
    pre: function () { M.F.simC = M.TAREAS.length; M.F.simE = M.iso(M.enc('enc-1').vence); M.F.nvAvisos = []; },
    pasos: [
      ['Reabrir el AG 2025', '#nv-par-abierta-2025', function () { reabrir2025('Decreto que corre los plazos'); }],
      ['Cargar el nuevo calendario (primer d\u00eda h\u00e1bil 12)', parIn('diaInicio'), function () { X.set(parIn('diaInicio'), '12'); }],
      ['Ver el impacto y aprobar', '#nv-par-imp-2025', function () { aprobar2025('Decreto 9999 de 2026 [ficticio para la prueba]'); }]
    ],
    check: function () { var e = M.enc('enc-1'), v = M.iso(e.vence), ts = M.TAREAS.filter(function (t) { return t.encId === 'enc-1' && !t.hecho && t.obl !== 'CBC'; }), ps = M.PROGS.filter(function (p) { return p.encId === 'enc-1' && p.obl === 'DI'; })[0]; return [v > M.F.simE && M.TAREAS.length === M.F.simC && ts.every(function (t) { return t.vence === v; }) && ps.vence === v && M.F.nvAvisos.length >= 5 && M.iso(M.enc('enc-8').vence) === '2026-09-18', 'EMPRESA DEMO: ' + M.F.simE + ' > ' + v + ' \u00b7 tareas ' + M.F.simC + ' > ' + M.TAREAS.length + ' (sin duplicar) \u00b7 programaci\u00f3n DI: ' + ps.vence + ' \u00b7 avisos a gerentes: ' + M.F.nvAvisos.length + ' \u00b7 presentado sin mover: ' + M.iso(M.enc('enc-8').vence)]; } });

  caso({ id: 'NV-E03', g: 'Novedades', t: 'El cliente deja de estar obligado', actor: 'u-ger', d: 'Con los EEFF corregidos, COMERCIAL EJEMPLO queda por debajo del tope; EMPRESA DEMO tambi\u00e9n, pero opera con una JNC.', esperado: 'Las obligaciones afectadas pasan a No aplica con soporte; el trabajo hecho se conserva; la socia decide; la operaci\u00f3n JNC sigue obligando a la DI.',
    pre: function () { var e = M.enc('enc-2'); X.open('enc-2', 'formularios'); M.F.simC = ['F1','F2','F3','F4'].map(function (k) { return e.forms[k].estado + JSON.stringify(e.forms[k].datos || {}); }).join('|'); },
    pasos: [
      ['Cargar los EEFF corregidos de COMERCIAL EJEMPLO', '#nv-eeffc', function () { X.open('enc-2', 'formularios'); X.click('#nv-eeffc'); X.set('#nv-pat', '1000000000'); X.set('#nv-ingr', '1000000000'); X.click('#nv-eeffc-ok'); M.F.simD = (M.F.nvSale || []).slice(); }],
      ['La socia reduce el alcance', '#nv-reducir', function () { X.user('u-soc'); X.open('enc-2', 'formularios'); X.click('#nv-reducir'); }],
      ['Lo mismo en EMPRESA DEMO, que opera con JNC', '#nv-eeffc', function () { X.user('u-ger'); X.open('enc-1', 'formularios'); X.click('#nv-eeffc'); X.set('#nv-pat', '1000000000'); X.set('#nv-ingr', '1000000000'); X.click('#nv-eeffc-ok'); M.F.simE = (M.F.nvSale || []).slice(); }]
    ],
    check: function () { var e = M.enc('enc-2'), na = M.F.simD.every(function (k) { return e.oblEstado[k].estado === 'No aplica' && e.noAplica[k].ok && /EEFF/.test(e.noAplica[k].soporte); }); return [M.F.simD.indexOf('DI') >= 0 && na && (['F1','F2','F3','F4'].map(function (k) { return e.forms[k].estado + JSON.stringify(e.forms[k].datos || {}); }).join('|')) === M.F.simC && M.F.simE.indexOf('DI') < 0, 'COMERCIAL EJEMPLO a No aplica: ' + M.F.simD.join(', ') + ' (con soporte: ' + na + ') \u00b7 formularios intactos: ' + ((['F1','F2','F3','F4'].map(function (k) { return e.forms[k].estado + JSON.stringify(e.forms[k].datos || {}); }).join('|')) === M.F.simC) + ' \u00b7 EMPRESA DEMO sale de: ' + (M.F.simE.join(', ') || 'nada') + ' (la DI sigue por la JNC)']; } });

  caso({ id: 'NV-E04', g: 'Novedades', t: 'Aparece tarde un vinculado no informado', actor: 'u-ger', d: 'Se descubre un pr\u00e9stamo con una vinculada en Qatar (JNC) despu\u00e9s del arranque.', esperado: 'Matriz, rango, nodos y paquete DI quedan Desactualizado y C-ARR requiere re-aprobaci\u00f3n; si nace una obligaci\u00f3n nueva, aparece con su programaci\u00f3n.',
    pasos: [
      ['Agregar el vinculado en INDUSTRIAS MUESTRA', '#nv-vt', function () { X.open('enc-3', 'formularios'); X.click('#nv-vt'); X.set('#nv-vt-nombre', 'Prestamista Ficticio LLC'); X.set('#nv-vt-pais', 'Qatar'); X.set('#nv-vt-monto', '600000000'); X.click('#nv-vt-ok'); }],
      ['Lo mismo en DEMO LOG\u00cdSTICA, que no ten\u00eda IL', '#nv-vt', function () { X.open('enc-10', 'formularios'); X.click('#nv-vt'); X.set('#nv-vt-nombre', 'Prestamista Ficticio LLC'); X.set('#nv-vt-pais', 'Qatar'); X.set('#nv-vt-monto', '600000000'); X.click('#nv-vt-ok'); }]
    ],
    check: function () { var e = M.enc('enc-3'), e10 = M.enc('enc-10'), pg = M.PROGS.filter(function (p) { return p.encId === 'enc-10' && p.obl === 'IL'; })[0]; return [e.matrizEstado === 'Desactualizado' && e.rangoEstado === 'Desactualizado' && !e.arrPor && e.arrReq && e10.alcance.IL && !!pg && pg.estado === 'Programada', 'INDUSTRIAS MUESTRA: matriz ' + e.matrizEstado + ', rango ' + e.rangoEstado + ', C-ARR ' + (e.arrReq ? 'requiere re-aprobaci\u00f3n' : 'vigente') + ' \u00b7 DEMO LOG\u00cdSTICA gana: ' + (M.F.nvNuevas || []).join(', ') + ' con programaci\u00f3n ' + (pg ? pg.estado : '-')]; } });

  caso({ id: 'NV-E05', g: 'Novedades', t: 'El cliente cambia de raz\u00f3n social', actor: 'u-ger', d: 'TECNOLOG\u00cdA SIMULADA S.A.S. pasa a llamarse TECNOLOG\u00cdA SIMULADA HOLDING S.A.S. con el mismo NIT, despu\u00e9s de publicar la versi\u00f3n 1.', esperado: 'Lo publicado conserva el nombre de su fecha; lo nuevo usa el nombre nuevo; el historial muestra el cambio.',
    pre: function () { X.user('u-soc'); correrPasos('G09'); X.user('u-ger'); },
    pasos: [
      ['Cambiar la raz\u00f3n social', '#nv-rz', function () { X.open('enc-6', 'formularios'); X.click('#nv-rz'); X.set('#nv-rz-nombre', 'TECNOLOG\u00cdA SIMULADA HOLDING S.A.S.'); X.click('#nv-rz-ok'); M.F.simB = M.enc('enc-6').doc.pub.cliente; }],
      ['Abrir la versi\u00f3n 2', '#nv-ver', function () { X.open('enc-6', 'documento'); X.click('#nv-ver'); X.type('#nv-motivo', 'Actualizar la raz\u00f3n social'); X.click('#nv-ver-ok'); }],
      ['La socia aprueba y el gerente publica', '#f-pub', function () { X.user('u-soc'); X.open('enc-6', 'resumen'); X.click('[data-act="fAprobar"]'); X.user('u-ger'); X.open('enc-6', 'documento'); X.click('#f-pub'); }]
    ],
    check: function () { var e = M.enc('enc-6'), v1 = (e.doc.hist || [])[0] || {}, cl = M.cliente('cl-6'); return [M.F.simB === 'TECNOLOG\u00cdA SIMULADA S.A.S.' && v1.cliente === 'TECNOLOG\u00cdA SIMULADA S.A.S.' && e.doc.pub.v === 2 && e.doc.pub.cliente === cl.nombre && (cl.nombres || []).length === 1, 'Versi\u00f3n 1 a nombre de: ' + v1.cliente + ' \u00b7 versi\u00f3n ' + e.doc.pub.v + ' a nombre de: ' + e.doc.pub.cliente + ' \u00b7 nombres anteriores: ' + (cl.nombres || []).length]; } });

  caso({ id: 'NV-E06', g: 'Novedades', t: 'Un festivo nuevo mueve un vencimiento', actor: 'u-met', d: 'Se declara d\u00eda c\u00edvico el 15 de septiembre de 2026 [ficticio para la prueba].', esperado: 'Los vencimientos que contaban ese d\u00eda se corren un d\u00eda h\u00e1bil y la holgura se recalcula; los anteriores no cambian.',
    pre: function () { M.F.simC = M.iso(M.enc('enc-1').vence); M.F.simD = M.iso(M.enc('enc-6').vence); M.F.simE = M.enc('enc-6').diasRestantes; },
    pasos: [
      ['Reabrir el AG 2025', '#nv-par-abierta-2025', function () { reabrir2025('D\u00eda c\u00edvico decretado tarde'); }],
      ['Agregar el festivo', '#par-fest-new-2025', function () { X.set('#par-fest-new-2025', '2026-09-15'); X.click('[data-act="parAdd"][data-ag="2025"][data-k="festivos"]'); }],
      ['Ver el impacto y aprobar', '#nv-par-imp-2025', function () { aprobar2025('Decreto de d\u00eda c\u00edvico [ficticio para la prueba]'); }]
    ],
    check: function () { var a = M.iso(M.enc('enc-1').vence), b = M.iso(M.enc('enc-6').vence), d = M.enc('enc-6').diasRestantes; return [a === M.F.simC && b === '2026-09-17' && M.F.simD === '2026-09-16' && d === M.F.simE + 1, 'EMPRESA DEMO (9 sep): ' + M.F.simC + ' > ' + a + ' \u00b7 TECNOLOG\u00cdA SIMULADA: ' + M.F.simD + ' > ' + b + ' \u00b7 holgura ' + M.F.simE + ' > ' + d]; } });

  function eeffN(e) { return (e.expediente || []).filter(function (r) { return r.nombre === 'eeff-2025-firmados.pdf'; }).length; }
  caso({ id: 'NV-F01', g: 'Novedades', t: 'La DIAN rechaza el XML 1125', actor: 'u-doc', d: 'A cuatro d\u00edas h\u00e1biles del vencimiento, la DIAN rechaza el XML de TECNOLOG\u00cdA SIMULADA (KDM-12).', esperado: 'La DI no pasa a Presentada; los errores salen por casilla con enlace a la celda; se cuentan los intentos y cada XML queda con su respuesta; el sem\u00e1foro pasa a rojo.',
    pre: function () { M.TODAY = new Date(2026, 8, 10); X.user('u-doc'); },
    pasos: [
      ['Cargar la respuesta RECHAZADO', '#nv-dian-res', function () { X.open('enc-6', 'formularios'); X.click('#nv-dian-rech'); M.F.simB = M.$('#nv-dian-res').innerText; M.F.simD = M.enc('enc-6').sem.c; }],
      ['Ir a la celda del primer error', '#f-head', function () { X.click('#nv-dian-celda-0'); }],
      ['Corregir, regenerar y reintentar', '#nv-dian-ok', function () { X.open('enc-6', 'formularios'); X.click('#nv-dian-ok'); }]
    ],
    check: function () { var e = M.enc('enc-6'), it = e.xml.intentos; return [/Casilla 42/.test(M.F.simB || '') && M.F.nvCelda === 'D2' && M.F.simD === 'rojo' && it.length === 2 && it[0].resp === 'RECHAZADO' && it[1].resp === 'EXITOSO' && e.oblEstado.DI.estado === 'Pendiente', 'Errores por casilla: ' + (/Casilla 42/.test(M.F.simB || '') ? 's\u00ed' : 'no') + ' \u00b7 enlace a la celda ' + M.F.nvCelda + ' \u00b7 sem\u00e1foro tras el rechazo: ' + M.F.simD + ' \u00b7 intentos: ' + it.map(function (i) { return i.resp; }).join(', ') + ' \u00b7 DI: ' + e.oblEstado.DI.estado]; } });

  caso({ id: 'NV-F02', g: 'Novedades', t: 'La firma electr\u00f3nica del cliente est\u00e1 vencida', actor: 'u-ger', d: 'El worker corre tres d\u00edas h\u00e1biles antes del vencimiento de EMPRESA DEMO; Mario no marca la tarea.', esperado: 'La tarea "Verificar RUT e IFE" se crea 3 d\u00edas h\u00e1biles antes; si no se marca, escala a la socia y la exposici\u00f3n se ve en la cartera.',
    pre: function () { M.TODAY = M.addDays(M.novIfeFecha(nvE()), -1); },
    pasos: [
      ['Correr el worker el d\u00eda de la tarea', '#f-head', function () { M.avanzarDias(1); M.closeModal(); M.F.simB = nvE().ifeTarea ? nvE().ifeTarea.creada : '-'; }],
      ['Nadie la marca: avanza un d\u00eda', '#f-head', function () { M.avanzarDias(1); M.closeModal(); }],
      ['Ver la cartera', '#nv-expo', function () { X.go('cartera'); }]
    ],
    check: function () { var t = nvE().ifeTarea || {}, ex = M.$('#nv-expo'); return [M.F.simB === M.iso(M.novIfeFecha(nvE())) && t.escalada === 'u-soc' && !!ex && /EMPRESA DEMO/.test(ex.innerText), 'Tarea creada el ' + M.F.simB + ' (3 d\u00edas h\u00e1biles antes del ' + M.iso(nvE().vence) + ') \u00b7 escalada a: ' + (t.escalada ? M.user(t.escalada).nombre : '-') + ' \u00b7 exposici\u00f3n en la cartera: ' + (ex ? 's\u00ed' : 'no')]; } });

  caso({ id: 'NV-F03', g: 'Novedades', t: 'Acuse que no corresponde', actor: 'c-adm', d: 'Mario carga como acuse del F120 un archivo de otro NIT, otro a\u00f1o y otro formulario (KDM-13).', esperado: 'Se comparan NIT, a\u00f1o y formulario con la obligaci\u00f3n; se rechaza con el motivo y la DI no cambia de estado.',
    pasos: [['Abrir el encargo', '#nv-kdm-13', function () { X.open('enc-1', 'resumen'); }], ['Cargar el archivo de acuse', '#nv-kdm-13', function () { X.click('#nv-kdm-13'); }]],
    check: function () { var e = nvE(), r = (e.acusesRech || [])[0] || {}; return [/NIT/.test(r.motivo || '') && /a\u00f1o/.test(r.motivo || '') && /formulario/.test(r.motivo || '') && e.oblEstado.DI.estado === 'Pendiente', 'Motivo: ' + (r.motivo || '-') + ' \u00b7 DI: ' + e.oblEstado.DI.estado]; } });

  caso({ id: 'NV-F04', g: 'Novedades', t: 'Llega un requerimiento de la DIAN despu\u00e9s de presentado', actor: 'u-soc', d: 'La DIAN notifica a FARMA DEMOSTRATIVA un requerimiento ordinario sobre el IL ya presentado.', esperado: 'Nace un encargo de atenci\u00f3n con plazo y tarea; el expediente original queda congelado; la correcci\u00f3n usa la tarifa posterior al requerimiento.',
    pre: function () { X.user('u-soc'); M.F.nvBloq = 0; M.F.simC = (M.enc('enc-8').expediente || []).length; },
    pasos: [
      ['Registrar el requerimiento sobre el IL', '#nv-req', function () { X.open('enc-8', 'resumen'); X.click('#nv-req'); X.set('#nv-req-obl', 'IL'); X.click('#nv-req-ok'); }],
      ['Intentar cambiar el expediente: bloqueado', '#f-head', function () { M.subir(M.enc('enc-8'), 'F3', 'eeff'); }],
      ['Abrir la correcci\u00f3n del IL', '#nv-corr-IL', function () { X.open('enc-8', 'resumen'); X.click('#nv-corr-IL'); M.F.simB = M.$('#nv-sit').value; M.F.simD = M.$('#nv-sit option[value="vol"]').disabled; M.closeModal(); }]
    ],
    check: function () { var e = M.enc('enc-8'), a = M.enc('enc-8-r1'), t = M.TAREAS.filter(function (x) { return x.encId === 'enc-8-r1'; }).length; return [!!a && !!a.atiendeReq.plazo && t === 1 && e.congelado && M.F.nvBloq >= 1 && (e.expediente || []).length === M.F.simC && M.F.simB === 'req' && M.F.simD === true, 'Encargo de atenci\u00f3n: ' + (a ? a.codigo + ' con plazo ' + a.atiendeReq.plazo + ' y ' + t + ' tarea' : '-') + ' \u00b7 expediente congelado (cambio bloqueado: ' + M.F.nvBloq + ') \u00b7 correcci\u00f3n con tarifa: ' + M.F.simB + ' (voluntaria deshabilitada: ' + M.F.simD + ')']; } });

  caso({ id: 'NV-G01', g: 'Novedades', t: 'El worker estuvo ca\u00eddo diez d\u00edas', actor: 'u-ger', d: 'El worker no corri\u00f3 del 15 al 25 de julio; al volver, varias programaciones est\u00e1n vencidas.', esperado: 'Cada disparo vencido sale una sola vez, marcado tard\u00edo con su fecha; lo que ya no tiene sentido (la etapa pas\u00f3) se ofrece para omitir; correrlo otra vez no duplica.',
    pre: function () { M.TODAY = new Date(2026, 6, 25); M.F.simC = M.TAREAS.length; },
    pasos: [
      ['Correr el worker al volver', '#nv-tard', function () { M.F.simDisp = M.avanzarDias(0); }],
      ['Omitir el disparo que ya no aplica', '#nv-tard-omit-pg-enc-4-DI', function () { X.click('#nv-tard-omit-pg-enc-4-DI'); M.closeModal(); }],
      ['Correr el worker otra vez', '#f-head', function () { M.F.simB = M.TAREAS.length; M.avanzarDias(0); M.closeModal(); }]
    ],
    check: function () { var d = M.F.simDisp || [], ts = d.map(function (p) { return M.tarea(p.tareaId); }), tard = ts.filter(function (t) { return t.tardio; }).length, p4 = M.PROGS.filter(function (p) { return p.id === 'pg-enc-4-DI'; })[0], p6 = M.PROGS.filter(function (p) { return p.id === 'pg-enc-6-DI'; })[0]; return [d.length === 3 && tard === 3 && p4.estado === 'Omitida' && p6.estado === 'Por revisar' && M.TAREAS.length === M.F.simB && M.F.simB === M.F.simC + 3, 'Disparos tard\u00edos: ' + tard + ' de ' + d.length + ' (' + ts.map(function (t) { return t.codigo + ' le tocaba ' + t.tardio; }).join(', ') + ') \u00b7 omitido: ' + p4.estado + ' \u00b7 ofrecido: ' + p6.estado + ' \u00b7 segunda corrida: ' + (M.TAREAS.length - M.F.simB) + ' tareas nuevas']; } });

  caso({ id: 'NV-G02', g: 'Novedades', t: 'Un flujo se dispara dos veces', actor: 'u-ger', d: 'Tras un error de red, el disparo del flujo de DEMO ZONA FRANCA se reintenta sin saber que el primero s\u00ed lleg\u00f3.', esperado: 'Sale una sola tarea; la llave es encargo + obligaci\u00f3n + programaci\u00f3n.',
    pre: function () { M.F.nvIdem = 0; },
    pasos: [
      ['Disparar la programaci\u00f3n', '#f-head', function () { M.ACT.dispararProg({ getAttribute: function () { return 'pg-enc-9-DI'; } }); M.F.simB = M.PROGS.filter(function (p) { return p.id === 'pg-enc-9-DI'; })[0].tareaId; }],
      ['Se pierde la respuesta y el disparo se reintenta', '#f-head', function () { var p = M.PROGS.filter(function (q) { return q.id === 'pg-enc-9-DI'; })[0]; p.tareaId = null; p.estado = 'Programada'; M.disparar(p, true); }]
    ],
    check: function () { var n = M.TAREAS.filter(function (t) { return t.encId === 'enc-9' && t.obl === 'DI' && !t.cancelada; }).length, p = M.PROGS.filter(function (q) { return q.id === 'pg-enc-9-DI'; })[0]; return [n === 1 && M.F.nvIdem === 1 && p.tareaId === M.F.simB, 'Tareas de la DI: ' + n + ' \u00b7 reintentos absorbidos: ' + M.F.nvIdem + ' \u00b7 llave: ' + M.novLlave(p)]; } });

  caso({ id: 'NV-G03', g: 'Novedades', t: 'Alguien archiva la tarea que cre\u00f3 el flujo', actor: 'u-ger', d: 'Un usuario archiva en el tablero la tarjeta de EMPRESA DEMO.', esperado: 'El encargo muestra la alerta de tarea archivada; restaurar la devuelve con su historial; nunca se borra.',
    pre: function () { M.F.simC = M.TAREAS.filter(function (t) { return t.encId === 'enc-1' && !t.hecho; })[0].id; },
    pasos: [
      ['Abrir la tarea en el tablero y archivarla', '#nv-arch', function () { X.go('tablero'); M.openTarea(M.F.simC); X.click('#nv-arch'); M.F.simB = !!M.$('#kb [data-tid="' + M.F.simC + '"]'); }],
      ['Abrir el encargo: alerta', '#nv-arch-alert', function () { X.open('enc-1', 'resumen'); }],
      ['Restaurarla', '[data-act="novArchRest"]', function () { X.click('[data-act="novArchRest"]'); X.go('tablero'); }]
    ],
    check: function () { var t = M.tarea(M.F.simC); return [M.F.simB === false && !!t && !t.archivada && (t.archHist || []).length === 1 && !!M.$('#kb [data-tid="' + M.F.simC + '"]') && nvBit('archivada por'), 'En el tablero tras archivar: ' + M.F.simB + ' \u00b7 la tarea sigue existiendo: ' + !!t + ' \u00b7 restaurada con historial: ' + ((t.archHist || []).length === 1) + ' \u00b7 de vuelta en el tablero: ' + !!M.$('#kb [data-tid="' + M.F.simC + '"]')]; } });

  caso({ id: 'NV-G04', g: 'Novedades', t: 'La IA no responde o inventa una cifra', actor: 'u-doc', d: 'El proveedor de IA agota el tiempo; en el segundo intento el borrador del 2.2 trae una cifra sin fuente.', esperado: 'El error no deja el nodo a medias; la cifra queda marcada y bloquea aprobar; cada intento queda en AiUsageLog.',
    pre: function () { X.user('u-doc'); },
    pasos: [
      ['Guardar el F-C3', '#fc3-save', function () { X.open('enc-3', 'analisis'); X.set('#just', 'TU con MCG: los 4 criterios revisados.'); X.click('#fc3-sug'); X.click('#fc3-save'); }],
      ['El proveedor de IA va a fallar', '#nv-ia-fallo', function () { X.open('enc-3', 'formularios'); X.click('#nv-ia-fallo'); }],
      ['Pedir el borrador del 2.2: error', '#nd-gen', function () { X.open('enc-3', 'documento'); X.click('[data-act="docSel"][data-node="2.2"]'); var s = M.enc('enc-3').doc.nodos['2.2']; M.F.simC = s.estado + '|' + (s.texto || ''); X.click('#nd-gen'); var s2 = M.enc('enc-3').doc.nodos['2.2']; M.F.simB = s2.estado + '|' + (s2.texto || ''); }],
      ['Reintentar, aceptar e intentar aprobar', '#nd-apr', function () { X.click('#nd-gen'); X.click('#nd-acc'); X.click('#nd-apr'); }]
    ],
    check: function () { var e = M.enc('enc-3'), n = e.doc.nodos['2.2'], lg = e.aiUsageLog || []; return [M.F.simB === M.F.simC && lg.length === 2 && lg[0].res === 'Tiempo agotado' && /cifra sin fuente/.test(lg[1].res) && n.estado !== 'Aprobado' && /validacion/.test(n.texto), 'Tras el error el nodo qued\u00f3 igual: ' + (M.F.simB === M.F.simC) + ' \u00b7 AiUsageLog: ' + lg.map(function (x) { return x.res; }).join(', ') + ' \u00b7 2.2 ' + n.estado + ' (aprobar bloqueado por la marca)']; } });

  caso({ id: 'NV-G05', g: 'Novedades', t: 'Una subida grande falla a la mitad', actor: 'c-adm', d: 'La conexi\u00f3n se cae al 50 % de los EEFF de 60 MB.', esperado: 'No queda un archivo incompleto cargado; la subida se reanuda y la huella se verifica al final.',
    pre: function () { X.user('u-ger'); M.F.simC = eeffN(nvE()); },
    pasos: [
      ['Subir el archivo y cortar la conexi\u00f3n', '#nv-up-corte', function () { X.open('enc-1', 'formularios'); X.click('#nv-up-corte'); M.F.simB = eeffN(nvE()) + '|' + ((nvE().forms.F3.datos || {}).eeff || ''); }],
      ['Reanudar', '#nv-up-rean', function () { X.click('#nv-up-rean'); }]
    ],
    check: function () { var s = nvE().subida; return [M.F.simB === M.F.simC + '|' && eeffN(nvE()) === M.F.simC + 1 && s.reanudadaDesde === 30 && s.shaOk && !!nvE().forms.F3.datos.eeff, 'Con el corte: archivos ' + M.F.simB.split('|')[0] + ', campo vac\u00edo \u00b7 reanudada desde ' + s.reanudadaDesde + ' MB \u00b7 huella verificada: ' + s.shaOk + ' \u00b7 archivos al final: ' + eeffN(nvE())]; } });

  /* ---------------- Ejecucion ---------------- */
  var RUN = { c: null, i: 0, auto: false, speed: 900, res: M.load('simres', {}), timer: null, queue: null };
  function cursorTo(el) {
    var cur = M.$('#simcursor'); M.$$('.hl').forEach(function (x) { x.classList.remove('hl'); });
    if (!el) { return; }
    try { el.scrollIntoView({ block: 'center', inline: 'nearest' }); } catch (x) { /* */ }
    el.classList.add('hl');
    var r = el.getBoundingClientRect(); cur.style.left = (r.left + Math.min(r.width / 2, 60)) + 'px'; cur.style.top = (r.top + Math.min(r.height / 2, 18)) + 'px';
    cur.classList.remove('click'); void cur.offsetWidth; cur.classList.add('click');
  }
  function dock() {
    var c = RUN.c, d = M.$('#simdock'); if (!c) { d.style.display = 'none'; return; }
    d.style.display = '';
    var res = RUN.res[c.id];
    d.innerHTML = '<div class="dh"><div class="id">' + c.id + ' \u00b7 ' + h(c.g) + ' \u00b7 actor ' + h(M.user(c.actor).nombre) + '</div><div class="tt">' + h(c.t) + '</div></div><div class="db"><div class="muted" style="font-size:12px;margin-bottom:6px">' + h(c.d) + '</div>' + c.pasos.map(function (p, i) { return '<div class="st ' + (i < RUN.i ? 'done' : i === RUN.i ? 'on' : '') + '"><span class="n">' + (i < RUN.i ? '\u2713' : i + 1) + '</span><div>' + h(p[0]) + (p.err ? '<span class="r bad">' + h(p.err) + '</span>' : '') + '</div></div>'; }).join('') + '<div class="st ' + (RUN.i >= c.pasos.length ? 'on' : '') + '"><span class="n">\u2605</span><div><b>Esperado:</b> ' + h(c.esperado) + (res && RUN.i >= c.pasos.length ? '<span class="r ' + (res.ok ? '' : 'bad') + '">' + (res.ok ? 'CUMPLE' : 'NO CUMPLE') + ' \u00b7 ' + h(res.txt) + '</span>' : '') + '</div></div></div>' +
      '<div class="df"><button class="btn btn-sm" data-act="simStop">' + I('x') + 'Cerrar</button><span class="sp"></span><button class="btn btn-sm" data-act="simAuto">' + I(RUN.auto ? 'pause' : 'play') + (RUN.auto ? 'Pausar' : 'Auto') + '</button>' + (RUN.i < c.pasos.length ? '<button class="btn btn-sm btn-primary" data-act="simNext" id="sim-next">Siguiente paso' + I('chevr') + '</button>' : '<button class="btn btn-sm btn-primary" data-act="simNextCase">Siguiente caso' + I('chevr') + '</button>') + '</div>';
    var on = d.querySelector('.st.on'); if (on) { on.scrollIntoView({ block: 'nearest' }); }
  }
  M.runCaso = function (id, auto) {
    var c = C.filter(function (x) { return x.id === id; })[0]; if (!c) { return; }
    clearTimeout(RUN.timer); c.pasos.forEach(function (p) { p.err = null; });
    RUN.c = c; RUN.i = 0; RUN.auto = !!auto;
    X.reset(c.actor, 'firma'); M.lastCreated = null; M.F.simDisp = null; M.F.lastSancion = null;
    if (c.pre) { c.pre(); }
    M.showTab(M.ME.cara === 'cliente' ? 'portal' : 'encargos');
    dock(); setTimeout(function () { var s = c.pasos[0][1]; cursorTo($(s)); }, 50);
    if (RUN.auto) { RUN.timer = setTimeout(step, RUN.speed); }
  };
  function step() {
    var c = RUN.c; if (!c) { return; }
    if (RUN.i >= c.pasos.length) { return; }
    var p = c.pasos[RUN.i];
    try { cursorTo($(p[1])); if (p[2]) { p[2](); } } catch (x) { p.err = 'Error: ' + x.message; }
    RUN.i++;
    setTimeout(function () {
      if (RUN.i < c.pasos.length) { cursorTo($(c.pasos[RUN.i][1])); }
      else { finish(); }
      dock();
      if (RUN.auto && RUN.i <= c.pasos.length) { RUN.timer = setTimeout(RUN.i < c.pasos.length ? step : nextQueued, RUN.speed); }
    }, 250);
  }
  function finish() {
    var c = RUN.c, r;
    try { r = c.check(); } catch (x) { r = [false, 'Error en verificaci\u00f3n: ' + x.message]; }
    RUN.res[c.id] = { ok: !!r[0], txt: r[1], f: M.iso(new Date()) }; M.save('simres', RUN.res);
    M.$$('.hl').forEach(function (x) { x.classList.remove('hl'); });
    M.toast(c.id + ': ' + (r[0] ? 'CUMPLE' : 'NO CUMPLE') + ' \u00b7 ' + r[1]);
  }
  function nextQueued() {
    if (RUN.queue && RUN.queue.length) { var n = RUN.queue.shift(); M.runCaso(n, true); return; }
    if (RUN.queue) { RUN.queue = null; RUN.auto = false; RUN.c = null; dock(); M.$('#simcursor').style.left = '-50px'; M.$$('.modal-bg').forEach(function (b) { b._onClose = null; b.remove(); }); M.F.bg = null; M.F.e = null; X.reset('u-ger', 'firma'); M.showTab('sim'); var ok = C.filter(function (c) { return RUN.res[c.id] && RUN.res[c.id].ok; }).length; M.toast('Corrida completa: ' + ok + ' de ' + C.length + ' casos cumplen'); }
  }
  ACT.simRun = function (el) { M.runCaso(el.getAttribute('data-id'), false); };
  ACT.simPlay = function (el) { M.runCaso(el.getAttribute('data-id'), true); };
  ACT.simNext = function () { step(); };
  ACT.simAuto = function () { RUN.auto = !RUN.auto; dock(); if (RUN.auto) { RUN.timer = setTimeout(RUN.i < RUN.c.pasos.length ? step : nextQueued, 300); } else { clearTimeout(RUN.timer); } };
  ACT.simStop = function () { clearTimeout(RUN.timer); RUN.c = null; RUN.queue = null; RUN.auto = false; dock(); M.$$('.hl').forEach(function (x) { x.classList.remove('hl'); }); M.$('#simcursor').style.left = '-50px'; };
  ACT.simNextCase = function () { var i = C.indexOf(RUN.c); if (i < C.length - 1) { M.runCaso(C[i + 1].id, RUN.auto); } else { ACT.simStop(); } };
  ACT.simAll = function () { RUN.res = {}; RUN.queue = C.map(function (c) { return c.id; }); RUN.speed = 260; var f = RUN.queue.shift(); M.runCaso(f, true); };
  ACT.simSpeed = function (el) { RUN.speed = +el.getAttribute('data-s'); M.renderSim(); };
  ACT.simReset = function () { X.reset('u-ger', 'firma'); M.showTab('sim'); M.toast('Datos de la maqueta restaurados al estado base'); };
  /* Corrida sin interfaz (para pruebas): ejecuta todos los pasos de golpe */
  M.runCasoSync = function (id) {
    var c = C.filter(function (x) { return x.id === id; })[0];
    X.reset(c.actor, 'firma'); M.lastCreated = null; M.F.simDisp = null; M.F.lastSancion = null; if (c.pre) { c.pre(); }
    M.showTab(M.ME.cara === 'cliente' ? 'portal' : 'encargos');
    var errs = [];
    c.pasos.forEach(function (p, i) { try { if (p[2]) { p[2](); } } catch (x) { errs.push((i + 1) + ': ' + x.message); } });
    var r; try { r = c.check(); } catch (x) { r = [false, x.message]; }
    return { id: id, ok: !!r[0] && !errs.length, txt: r[1], errs: errs };
  };

  M.renderSim = function () {
    var ok = C.filter(function (c) { return RUN.res[c.id] && RUN.res[c.id].ok; }).length, run = C.filter(function (c) { return RUN.res[c.id]; }).length;
    var html = '<div class="portal-hero"><span class="prog-ring" style="--p:' + Math.round(ok / C.length * 100) + ';width:64px;height:64px"><b style="width:50px;height:50px">' + ok + '/' + C.length + '</b></span><div style="flex:1"><div style="font-weight:900;font-size:18px">' + C.length + ' casos de uso simulados</div><div class="muted">' + run + ' ejecutados \u00b7 ' + ok + ' cumplen. Cada caso restaura el estado base, mueve la interfaz con un cursor simulado y verifica el resultado esperado.</div></div><div style="display:flex;gap:6px;flex-direction:column"><button class="btn btn-primary" data-act="simAll" id="sim-all">' + I('play') + 'Correr todos</button><button class="btn btn-sm" data-act="simReset">' + I('repeat') + 'Restaurar datos</button></div></div>';
    html += '<div style="display:flex;gap:6px;align-items:center;margin-bottom:12px;font-size:12px"><span class="muted">Velocidad del modo Auto:</span>' + [[1500, 'Lenta'], [900, 'Normal'], [400, 'R\u00e1pida']].map(function (s) { return '<button class="btn btn-sm ' + (RUN.speed === s[0] ? 'btn-primary' : '') + '" data-act="simSpeed" data-s="' + s[0] + '">' + s[1] + '</button>'; }).join('') + '<span style="flex:1"></span><span class="muted">Enlace directo: <span class="code">index.html#caso=A01</span></span></div>';
    var grupos = []; C.forEach(function (c) { if (grupos.indexOf(c.g) < 0) { grupos.push(c.g); } });
    grupos.forEach(function (g) {
      html += '<h5 style="margin:16px 0 8px;font-size:13px">' + h(g) + '</h5><div class="sim-grid">';
      C.filter(function (c) { return c.g === g; }).forEach(function (c) {
        var r = RUN.res[c.id];
        html += '<div class="sim-card ' + (r ? (r.ok ? 'ok' : 'bad') : '') + '" data-caso="' + c.id + '"><div class="h"><span class="id">' + c.id + '</span><span class="tt">' + h(c.t) + '</span></div><div class="d">' + h(c.d) + '</div><div class="d"><b>Actor:</b> ' + h(M.user(c.actor).nombre) + ' (' + M.user(c.actor).rol + ') \u00b7 <b>' + c.pasos.length + ' pasos</b></div><div class="d"><b>Esperado:</b> ' + h(c.esperado) + '</div>' + (r ? '<div class="d" style="color:' + (r.ok ? 'var(--t-green)' : 'var(--t-rose)') + ';font-weight:700">' + (r.ok ? 'CUMPLE' : 'NO CUMPLE') + ' \u00b7 ' + h(r.txt) + '</div>' : '') + '<div class="f"><button class="btn btn-sm" data-act="simRun" data-id="' + c.id + '">' + I('mouse') + 'Paso a paso</button><span class="sp"></span><button class="btn btn-sm btn-primary" data-act="simPlay" data-id="' + c.id + '">' + I('play') + 'Reproducir</button></div></div>';
      });
      html += '</div>';
    });
    M.$('#tab-sim').innerHTML = html;
  };
})();
