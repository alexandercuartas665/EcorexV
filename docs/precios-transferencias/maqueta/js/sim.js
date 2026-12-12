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
      M.F.bg = null; M.F.e = null; M.W = null; M.formReset(); M.F.sanc = { conducta: 'B1', dias: 12, reduccion: false };
      M.resetMem(); M.MODO = modo || 'firma'; M.ME = M.user(user || 'u-ger');
      Object.keys(M.GRIDS).forEach(function (k) { var S = M.GRIDS[k].S; S.quick = {}; S.tree = null; S.kpi = null; S.search = ''; S.activeSaved = null; S.menu = null; S.groups = (M.GRIDS[k].cfg.groups || []).slice(); S.collapsed = {}; S.marks = {}; M.GRIDS[k].persist(); });
      M.persist(); M.calGo(2026, 8); M.setModo(M.MODO); M.setUser(M.ME.id);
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

  caso({ id: 'C01', g: 'Formularios del cliente', t: 'El cliente diligencia F1 y lo env\u00eda', actor: 'c-adm', d: 'Mario (cliente) entra a su portal, abre F1, digita un DV equivocado, lo corrige, adjunta el organigrama y env\u00eda.', esperado: 'F1 queda Enviado; el DV err\u00f3neo se se\u00f1al\u00f3 en vivo.',
    pasos: [
      ['El cliente ve su portal "Le faltan..."', '#tab-portal .portal-hero', null],
      ['Abrir F1', '#tab-portal [data-form="F1"]', function () { X.click('#tab-portal [data-form="F1"]'); }],
      ['Digitar DV 9 (incorrecto)', '[data-fk="dv"]', function () { X.type('[data-k="dv"]', '9'); }],
      ['Corregir el DV', '[data-fk="dv"]', function () { X.type('[data-k="dv"]', String(L.dv('999000001'))); }],
      ['Adjuntar el organigrama (simulado)', '[data-fk="organigrama"]', function () { X.click('[data-act="fileUp"][data-k="organigrama"]'); }],
      ['Enviar a la firma', '[data-act="formSubmit"]', function () { X.click('[data-act="formSubmit"]'); }]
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
      ['Adjuntar matriz y contratos', '[data-fk="matrizXls"]', function () { X.click('[data-act="fileUp"][data-k="matrizXls"]'); X.click('[data-act="fileUp"][data-k="contratos"]'); }],
      ['Escribir la tasa 6800', '[data-fk="tasaRef"]', function () { X.type('[data-k="tasaRef"]', '6800'); }],
      ['Intentar enviar: bloqueado', '[data-act="formSubmit"]', function () { X.click('[data-act="formSubmit"]'); }],
      ['Corregir a 6,8 y enviar', '[data-fk="tasaRef"]', function () { X.type('[data-k="tasaRef"]', '6,8'); X.click('[data-act="formSubmit"]'); }]
    ],
    check: function () { var f = M.enc('enc-1').forms.F2; return [f.estado === 'Enviado' && f.datos.tasaRef === '6,8', 'F2: ' + f.estado + ' \u00b7 tasa ' + f.datos.tasaRef]; } });

  caso({ id: 'C04', g: 'Formularios del cliente', t: 'La firma acepta los 4 formularios: pasa la compuerta C-ARR', actor: 'u-ger', d: 'El cliente envi\u00f3 todo; el gerente acepta F1 a F4.', esperado: 'C-ARR en verde y el encargo pasa a Validaci\u00f3n (C-ARR).',
    pre: function () { var e = M.enc('enc-1'); ['F1', 'F2', 'F3', 'F4'].forEach(function (k) { M.fillForm(e, k); e.forms[k].estado = 'Enviado'; }); M.persist(); },
    pasos: [
      ['Abrir EMPRESA DEMO \u00b7 Formularios', '.f-tab[data-t="formularios"]', function () { X.open('enc-1', 'formularios'); }],
      ['Aceptar F1', '[data-form="F1"]', function () { X.click('[data-form="F1"]'); X.click('[data-act="formAceptar"]'); }],
      ['Aceptar F2', '[data-form="F2"]', function () { X.click('[data-form="F2"]'); X.click('[data-act="formAceptar"]'); }],
      ['Aceptar F3', '[data-form="F3"]', function () { X.click('[data-form="F3"]'); X.click('[data-act="formAceptar"]'); }],
      ['Aceptar F4 y ver la compuerta', '[data-gate="C-ARR"]', function () { X.click('[data-form="F4"]'); X.click('[data-act="formAceptar"]'); }]
    ],
    check: function () { var e = M.enc('enc-1'); return [M.gate(e, 'C-ARR').ok && e.etapa === M.COLUMNAS[2], 'C-ARR ' + (M.gate(e, 'C-ARR').ok ? 'OK' : 'NO') + ' \u00b7 etapa ' + e.etapa]; } });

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
      ['Ir al tablero PT', '#kb', function () { X.go('tablero'); }],
      ['Arrastrar la tarjeta IL de EMPRESA DEMO a An\u00e1lisis', function () { var t = M.TAREAS.filter(function (x) { return x.encId === 'enc-1' && x.obl === 'IL'; })[0]; return M.$('[data-tid="' + t.id + '"]'); }, function () { var t = M.TAREAS.filter(function (x) { return x.encId === 'enc-1' && x.obl === 'IL'; })[0]; M.moverTarea(t, 3); M.refreshAll(); }]
    ],
    check: function () { var t = M.TAREAS.filter(function (x) { return x.encId === 'enc-1' && x.obl === 'IL'; })[0], b = M.enc('enc-1').bitacora[0].t; return [M.colDe(t) === 1 && /bloqueado/.test(b), 'Columna ' + M.COLUMNAS[M.colDe(t)] + ' \u00b7 ' + b]; } });

  caso({ id: 'G01', g: 'Calidad y emisi\u00f3n', t: 'Hallazgo sin RI-nn no se guarda; con RI pone el sem\u00e1foro en rojo', actor: 'u-qa', d: 'La revisora de calidad registra un hallazgo A sobre INDUSTRIAS MUESTRA.', esperado: 'Sin RI-nn se rechaza (RN-PT-91); con RI-07 se guarda y el sem\u00e1foro pasa a rojo (RN-PT-92).',
    pasos: [
      ['Abrir INDUSTRIAS MUESTRA', '#f-side', function () { X.open('enc-3', 'resumen'); }],
      ['Nuevo hallazgo', '[data-act="newHallazgo"]', function () { X.click('[data-act="newHallazgo"]'); }],
      ['Escribir la descripci\u00f3n sin RI y guardar: rechazado', '#hz-save', function () { M.$('#hz-txt').value = 'Metodo del IL distinto al declarado en la DI'; X.click('#hz-save'); }],
      ['Elegir RI-07 y guardar', '#hz-ri', function () { M.$('#hz-ri').value = 'RI-07'; X.click('#hz-save'); }]
    ],
    check: function () { var e = M.enc('enc-3'); return [e.sem.c === 'rojo' && e.hallazgos.some(function (x) { return x.ri === 'RI-07'; }), 'Sem\u00e1foro ' + e.sem.c + ' \u00b7 ' + e.hallazgos.length + ' hallazgos']; } });

  caso({ id: 'G02', g: 'Calidad y emisi\u00f3n', t: 'C-EMI: solo el socio aprueba y nunca con hallazgo A abierto', actor: 'u-doc', d: 'SERVICIOS PRUEBA tiene un hallazgo A abierto. El documentador intenta aprobar; luego la socia.', esperado: 'Documentador rechazado; socia bloqueada por el hallazgo; tras cerrarlo y justificar el m\u00e9todo, aprueba.',
    pasos: [
      ['Abrir SERVICIOS PRUEBA como documentador', '#f-side', function () { X.open('enc-4', 'resumen'); }],
      ['Intentar aprobar la emisi\u00f3n', '[data-act="fAprobar"]', function () { X.click('[data-act="fAprobar"]'); }],
      ['Entrar como la socia e intentar aprobar', '[data-act="fAprobar"]', function () { X.user('u-soc'); X.open('enc-4', 'resumen'); X.click('[data-act="fAprobar"]'); }],
      ['Cerrar el hallazgo A', '[data-act="closeHallazgo"]', function () { X.click('[data-act="closeHallazgo"]'); }],
      ['Justificar el m\u00e9todo (C-EXT)', '#just', function () { X.tab('analisis'); X.set('#just', 'CA con MCG: proveedor de servicios de bajo riesgo; 4 criterios cumplidos.'); }],
      ['Aprobar la emisi\u00f3n', '[data-act="fAprobar"]', function () { X.click('[data-act="fAprobar"]'); }]
    ],
    check: function () { var e = M.enc('enc-4'); return [e.aprobadoPor === 'u-soc', 'Aprobado por: ' + (e.aprobadoPor ? M.user(e.aprobadoPor).nombre : 'nadie') + ' \u00b7 etapa ' + e.etapa]; } });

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
    pre: function () { var e = M.enc('enc-2'); ['F1', 'F2', 'F3', 'F4'].forEach(function (k) { e.forms[k].estado = 'Aceptado'; }); e.comparables = M.enc('enc-3').comparables.slice(); e.justMetodo = 'PR con MB'; M.TODAY = new Date(2026, 8, 25); M.persist(); M.refreshAll(); },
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
