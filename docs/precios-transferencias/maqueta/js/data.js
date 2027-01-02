/* =====================================================================
   MAQUETA Precios de Transferencia - DATOS FICTICIOS.
   Firma "FIRMA DEMO PT", que gestiona varios clientes. NIT de la serie
   999.000.001-012.
   Nada es real: ni nombres, ni NIT, ni cifras.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L;

  M.TENANTS = {
    firma: { nombre: 'FIRMA DEMO PT', sub: 'Firma asesora', tile: 'F' }
  };

  M.USERS = [
    { id: 'u-met', nombre: 'Laura Metodolog\u00eda', rol: 'T-MET', rolTxt: 'Metodolog\u00eda', cara: 'firma', color: '#7C3AED', correo: 'laura@firmademo.test' },
    { id: 'u-ger', nombre: 'Andr\u00e9s Gerente', rol: 'T-GER', rolTxt: 'Gerente', cara: 'firma', color: '#2563EB', correo: 'andres@firmademo.test' },
    { id: 'u-soc', nombre: 'Sof\u00eda Socia', rol: 'T-SOC', rolTxt: 'Socio', cara: 'firma', color: '#1B1B1E', correo: 'sofia@firmademo.test' },
    { id: 'u-soc2', nombre: 'Ricardo Socio', rol: 'T-SOC', rolTxt: 'Socio', cara: 'firma', color: '#475569', correo: 'ricardo@firmademo.test' },
    { id: 'u-doc', nombre: 'Diego Documentador', rol: 'T-DOC', rolTxt: 'Documentador', cara: 'firma', color: '#16A34A', correo: 'diego@firmademo.test' },
    { id: 'u-qa', nombre: 'Carla Calidad', rol: 'T-QA', rolTxt: 'Calidad', cara: 'firma', color: '#C77A06', correo: 'carla@firmademo.test' },
    { id: 'u-adm', nombre: 'Pablo Plataforma', rol: 'T-ADM', rolTxt: 'Administrador de plataforma', cara: 'firma', color: '#0F766E', correo: 'pablo@firmademo.test', adminEmpresa: true },
    { id: 'u-sop', nombre: 'Sara Soporte', rol: 'T-SOP', rolTxt: 'Soporte', cara: 'firma', color: '#64748B', correo: 'sara@firmademo.test' },
    { id: 'c-adm', nombre: 'Mario Cliente', rol: 'C-ADM', rolTxt: 'Administrador del cliente', cara: 'cliente', clienteId: 'cl-1', color: '#E11D48', correo: 'mario@empresademo.test' },
    { id: 'c-col', nombre: 'Paula Colaboradora', rol: 'C-COL', rolTxt: 'Colaborador del cliente', cara: 'cliente', clienteId: 'cl-1', color: '#0891B2', correo: 'paula@empresademo.test' },
    { id: 'c-lec', nombre: 'Luis Lector', rol: 'C-LEC', rolTxt: 'Lector del cliente', cara: 'cliente', clienteId: 'cl-1', color: '#4F46E5', correo: 'luis@empresademo.test' },
    { id: 'c-inv', nombre: 'Helga Holding', rol: 'C-INV', rolTxt: 'Invitado externo', cara: 'cliente', clienteId: 'cl-1', color: '#BE185D', correo: 'helga@grupodemo.test' },
    { id: 'c-adm2', nombre: 'Elena Comercial', rol: 'C-ADM', rolTxt: 'Administrador del cliente', cara: 'cliente', clienteId: 'cl-2', color: '#9333EA', correo: 'elena@comercialejemplo.test' },
    { id: 'c-adm3', nombre: 'Tatiana Cliente', rol: 'C-ADM', rolTxt: 'Administrador del cliente', cara: 'cliente', clienteId: 'cl-6', color: '#0D9488', correo: 'tatiana@tecnologiasimulada.test' },
    { id: 'c-adm8', nombre: 'Rosa Farma', rol: 'C-ADM', rolTxt: 'Administrador del cliente', cara: 'cliente', clienteId: 'cl-8', color: '#B45309', correo: 'rosa@farmademostrativa.test' }
  ];
  M.user = function (id) { return M.USERS.filter(function (u) { return u.id === id; })[0]; };
  /* Roles del equipo: los cambia un administrador de la empresa en Parametros > Roles del equipo. Se guardan aparte y el reinicio vuelve a los de arranque. */
  var ROLES0 = {}; M.USERS.forEach(function (u) { ROLES0[u.id] = [u.rol, u.rolTxt]; });
  M.rolesGuardar = function () { var r = {}; M.USERS.forEach(function (u) { if (ROLES0[u.id] && u.rol !== ROLES0[u.id][0]) { r[u.id] = [u.rol, u.rolTxt]; } }); M.save('roles', Object.keys(r).length ? r : null); };
  M.rolesReiniciar = function () { M.USERS.forEach(function (u) { if (ROLES0[u.id]) { u.rol = ROLES0[u.id][0]; u.rolTxt = ROLES0[u.id][1]; } }); M.save('roles', null); };
  (function () { var r = M.load('roles', null) || {}; Object.keys(r).forEach(function (id) { var u = M.user(id); if (u) { u.rol = r[id][0]; u.rolTxt = r[id][1]; } }); })();
  M.ME = M.user(M.load('me', 'u-ger')) || M.user('u-ger');

  /* ---------------- Clientes (Directorio) ---------------- */
  /* El septimo dato es el grupo (misma matriz controlante): entre sus encargos se puede mover un archivo */
  var C = [
    ['cl-1', 'EMPRESA DEMO S.A.S.', '999000001', 'Manufactura de envases', 'Bogot\u00e1', '#2563EB', 'g-demo'],
    ['cl-2', 'COMERCIAL EJEMPLO S.A.S.', '999000002', 'Comercializaci\u00f3n de repuestos', 'Medell\u00edn', '#E11D48'],
    ['cl-3', 'INDUSTRIAS MUESTRA S.A.', '999000003', 'Qu\u00edmicos industriales', 'Cali', '#16A34A'],
    ['cl-4', 'SERVICIOS PRUEBA LTDA', '999000004', 'Servicios de software', 'Bogot\u00e1', '#C77A06'],
    ['cl-5', 'AGRO FICTICIO S.A.S.', '999000005', 'Exportaci\u00f3n de flores', 'Rionegro', '#7C3AED'],
    ['cl-6', 'TECNOLOG\u00cdA SIMULADA S.A.S.', '999000006', 'Equipos de c\u00f3mputo', 'Barranquilla', '#0891B2'],
    ['cl-7', 'LOG\u00cdSTICA EJEMPLAR S.A.S.', '999000007', 'Transporte de carga', 'Cartagena', '#64748B'],
    ['cl-8', 'FARMA DEMOSTRATIVA S.A.', '999000008', 'Farmac\u00e9utica', 'Bogot\u00e1', '#DB2777'],
    ['cl-9', 'DEMO ENSAMBLES S.A.S.', '999000009', 'Ensamble (territorio aduanero nacional)', 'Bogot\u00e1', '#0EA5E9', 'g-demo'],
    ['cl-10', 'DEMO LOG\u00cdSTICA S.A.S.', '999000010', 'Distribuci\u00f3n del grupo', 'Bogot\u00e1', '#84CC16', 'g-demo'],
    // empresa del mismo grupo de EMPRESA DEMO, cliente de la firma: su administrador la ve en su portal
    ['cl-11', 'DEMO ENVASES ANDINA S.A.S.', '999000012', 'Envases para el grupo', 'Bogot\u00e1', '#F97316', 'g-demo', 'cl-1']
  ];
  function seedClientes() { return C.map(function (c) { return { id: c[0], nombre: c[1], nit: c[2], dv: L.dv(c[2]), actividad: c[3], ciudad: c[4], color: c[5], grupo: c[6] || null, grupoDe: c[7] || null, contacto: 'contacto@' + c[0] + '.test' }; }); }
  M.CLIENTES = M.load('clientes', null) || seedClientes();
  M.cliente = function (id) { return M.CLIENTES.filter(function (c) { return c.id === id; })[0]; };

  /* ---------------- Encargos ---------------- */
  var MM = 1000000;
  /* Huella simulada de 64 hex (no es SHA-256 real: la maqueta no maneja archivos) */
  M.sha = function (s) { var h = 2166136261, out = ''; s = String(s); for (var r = 0; r < 8; r++) { for (var i = 0; i < s.length; i++) { h ^= s.charCodeAt(i) + r; h = Math.imul(h, 16777619) >>> 0; } out += ('0000000' + h.toString(16)).slice(-8); } return out; };
  /* Motivos tipo de la biblioteca para descartar metodos (RN-PT-61); el documentador los revisa */
  M.DESCARTE_STD = {
    PC: 'No hay precios de operaciones comparables no controladas con el mismo bien y las mismas condiciones.',
    PR: 'La compa\u00f1\u00eda no revende los bienes sin transformarlos; no aplica el margen de reventa.',
    CA: 'No hay informaci\u00f3n confiable de costos de los comparables para medir el margen sobre costos directos.',
    PU: 'Ninguna de las partes aporta intangibles \u00fanicos ni hay operaciones altamente integradas.',
    TU: 'Hay informaci\u00f3n de comparables m\u00e1s directa que el margen operacional a nivel de transacci\u00f3n.'
  };
  function desc(met) { var o = {}; Object.keys(M.DESCARTE_STD).forEach(function (k) { if (k !== met) { o[k] = M.DESCARTE_STD[k]; } }); return o; }
  var DESPUES = ['An\u00e1lisis', 'Documento y QA', 'Aprobaci\u00f3n (C-EMI)', 'Presentado'];
  /* Expediente semilla: los archivos de los formularios enviados o aceptados (RI-nn + huella) */
  function expSeed(e) {
    var x = [], st = function (k) { return ['Enviado', 'Aceptado'].indexOf(e.forms[k].estado) >= 0; };
    var add = function (fk, k, n, tam, por) { x.push({ ri: 'RI-' + ('0' + (x.length + 1)).slice(-2), nombre: n, tam: tam, v: 1, por: por, f: '2026-06-20', sha: M.sha(e.id + n), mal: 'OK', alertas: [] }); };
    if (st('F1')) { add('F1', 'organigrama', 'organigrama-grupo.pdf', '0,8 MB', 'cliente'); }
    if (st('F2')) { add('F2', 'matrizXls', 'matriz-operaciones-2025.xlsx', '0,3 MB', 'cliente'); add('F2', 'contratos', 'contratos-intercompania.zip', '4,1 MB', 'cliente'); }
    if (st('F3')) { add('F3', 'eeff', 'eeff-2025-firmados.pdf', '6,2 MB', 'cliente'); }
    if (DESPUES.indexOf(e.etapa) >= 0) { add(null, null, 'soporte-comparables-base-simulada.xlsx', '1,2 MB', 'u-doc'); add(null, null, 'papel-trabajo-rango.xlsx', '0,2 MB', 'u-doc'); add(null, null, 'papel-trabajo-cotejo-al-di.pdf', '0,4 MB', 'u-doc'); }
    return x;
  }
  function V(id, nombre, pais, tipo, taxId, ciudad) { return { id: id, nombre: nombre, pais: pais, tipoVinc: tipo, taxId: taxId, ciudad: ciudad }; }
  function O(tipo, vinc, monto, extra) { var o = { id: M.uid('op'), tipo: tipo, vinculadoId: vinc, monto: monto }; for (var k in extra || {}) { o[k] = extra[k]; }
    /* Datos que el cliente declara en su matriz: deducibilidad, saldo y tasa del prestamo, naturaleza */
    var t = +tipo; if (t >= 30 && t <= 58 && !o.ded) { o.ded = 'SI'; }
    if ((tipo === '13' || tipo === '42') && o.principal) { if (o.saldo == null) { o.saldo = o.principal; } if (o.tasa == null) { o.tasa = Math.round(monto / o.principal * 100000) / 1000; } }
    if (t >= 61 && t <= 63 && !o.nat) { o.nat = '1'; }
    return o; }
  var COMP10 = [['Comparable Uno S.A.', 2.10], ['Comparable Dos Ltd.', 3.40], ['Comparable Tres S.A.', 4.00], ['Comparable Cuatro Inc.', 5.20], ['Comparable Cinco S.A.', 6.80], ['Comparable Seis GmbH', 7.50], ['Comparable Siete S.A.', 8.10], ['Comparable Ocho Ltd.', 9.90], ['Comparable Nueve S.A.', 11.30], ['Comparable Diez Inc.', 14.00]];
  function comps(rech) {
    var r = COMP10.map(function (c, i) { return { id: 'cp-' + i, nombre: c[0], valor: c[1], fuente: 'Base comercial simulada', consulta: '2026-05-20', anios: '2023-2025', estado: 'Aceptado', motivo: '' }; });
    if (rech) { r.push({ id: 'cp-x1', nombre: 'Comparable Once S.A.', valor: 31.2, fuente: 'Base comercial simulada', consulta: '2026-05-20', anios: '2025', estado: 'Rechazado', motivo: 'Funciones no comparables (fabricante integrado)' }); }
    return r;
  }
  /* Catalogo oficial de formularios del cliente (nota 09): F1 funcional, F2 riesgos, F3 competencia,
     F4 financiamiento, F5 PROPUESTA intangibles y servicios, F6 grupo / maestro, MAT matriz de operaciones */
  M.FORM_KEYS = ['F1', 'F2', 'F3', 'F4', 'F5', 'F6', 'MAT'];
  M.ES_SERVICIO = function (t) { return ['04', '05', '33', '34', '36'].indexOf(t) >= 0; };
  M.ES_INTANGIBLE = function (t) { return ['25', '26', '54', '55'].indexOf(t) >= 0; };
  M.formsCliente = function (e) { return M.FORM_KEYS.filter(function (k) { return e.forms && e.forms[k] && e.forms[k].estado !== 'No aplica'; }); };
  /* ---- Insumos del cliente: fecha limite por encargo y pendientes vencidos (nota 13, seccion 9; RF-RPT-05) ---- */
  M.semUmbral = function (ag) {
    var p = (L.param && L.param(ag)) || {}, n = function (k, d) { return p[k] == null || isNaN(+p[k]) ? d : +p[k]; };
    return { plazo: n('plazoInsumos', 30), corr: n('plazoCorr', 5), atraso: n('atrasoRojo', 5), amarilla: n('holguraAmarilla', 5), elab: n('diasElab', 40) };
  };
  M.limDe = function (e) { return e && e.limInsumos ? M.parseIso(e.limInsumos) : null; };
  /* Formularios que siguen en manos del cliente. Todos los que aplican son obligatorios: la compuerta C-ARR los exige (RN-PT-40).
     Uno devuelto o reactivado por la firma recibe su propio plazo de correccion, para no nacer vencido. El atraso va en dias calendario. */
  M.pendCliente = function (e) {
    if (!e || e.borrador || e.etapa === 'Presentado' || !e.forms) { return []; }
    var gen = M.limDe(e), U = M.semUmbral(e.ag);
    return M.formsCliente(e).filter(function (k) { return ['Pendiente', 'En diligenciamiento', 'Devuelto'].indexOf(e.forms[k].estado) >= 0; }).map(function (k) {
      var f = e.forms[k], lim = gen;
      if (gen && f.desde) { var c = L.sumarHabiles(M.parseIso(f.desde), U.corr); if (c > lim) { lim = c; } }
      return { k: k, estado: f.estado, limite: lim, atraso: lim ? Math.max(0, M.diffDays(M.TODAY, lim)) : 0 };
    });
  };
  /* Dia en que se le piden los formularios al cliente: hoy si algun flujo ya llego a su fecha; si no, el dia en que sale el primero */
  M.limBase = function (e, hoy) {
    var min = null;
    (M.PROGS || []).forEach(function (p) { if (p.encId === e.id && p.activa !== false && p.vence) { var d = M.addDays(M.parseIso(p.vence), -p.diasAntes); if (!min || d < min) { min = d; } } });
    return min && min > hoy ? min : hoy;
  };
  /* Propuesta de fecha limite: dias habiles (parametro del ano) desde que se piden los formularios, sin pasar del ultimo dia
     habil que deja los dias estimados de elaboracion antes del vencimiento legal. Devuelve la fecha y por que salio esa. */
  M.limPropuestaDe = function (e, hoy, rest) {
    hoy = hoy || M.TODAY;
    var U = M.semUmbral(e.ag), base = M.limBase(e, hoy), p = L.sumarHabiles(base, U.plazo), r = +base === +hoy ? 'plazo' : 'flujo';
    if (e.vence) {
      /* La firma se reserva los dias del parametro del ano para elaborar (40 por defecto); la semilla conserva el estimado con que nacio */
      var tope = M.addDays(e.vence, -(rest != null ? rest : U.elab)); while (!L.esHabil(tope)) { tope = M.addDays(tope, -1); }
      if (p > tope) { var min = L.sumarHabiles(base, U.corr); if (tope > min) { p = tope; r = 'tope'; } else { p = min; r = 'tarde'; } }
      if (p >= e.vence) { var a = M.addDays(e.vence, -1); p = a >= hoy ? a : hoy; r = 'tarde'; }
    }
    return { f: p, r: r, U: U, base: base };
  };
  function formsBase(st) {
    var s = st === 'all' ? null : (st || {}), out = {};
    M.FORM_KEYS.forEach(function (k) { var x = s ? (s[k] || 'Pendiente') : 'Aceptado'; out[k] = { estado: x, avance: x === 'Aceptado' ? 100 : 0, datos: {}, obs: [] }; });
    return out;
  }
  M.formsBase = formsBase;
  /* No aplica (estado del Anexo B): F6 sin grupo multinacional; F5 sin operaciones de servicios ni intangibles */
  M.formAplica = function (e) {
    var ops = e.operaciones || [], f;
    f = e.forms.F6; if (f && f.estado === 'Pendiente' && !f.manual && !e.grupoMultinacional) { f.estado = 'No aplica'; f.motivoNa = 'La entidad no pertenece a un grupo multinacional'; }
    f = e.forms.F5; if (f && f.estado === 'Pendiente' && !f.manual && !ops.some(function (o) { return M.ES_SERVICIO(o.tipo) || M.ES_INTANGIBLE(o.tipo); })) { f.estado = 'No aplica'; f.motivoNa = 'No hay operaciones de servicios ni de intangibles con vinculados en el a\u00f1o'; }
    return e;
  };
  function seedEncargos() {
  var E = [
    { id: 'enc-1', clienteId: 'cl-1', ag: 2025, etapa: 'Insumos del cliente', patrimonio: 9000 * MM, ingresos: 4700 * MM, grupoMultinacional: true, matrizColombiana: false, ingresosConsolidados: 900000 * MM,
      matriz: 'Grupo Demo Holdings (Panam\u00e1)',
      vinculados: [V('v-1', 'Grupo Demo Holdings', 'Panam\u00e1', 1, 'PA-778812', 'Ciudad de Panam\u00e1'), V('v-2', 'Demo Trading Ltd.', 'Bahamas', 5, 'BS-55120', 'Nassau'), V('v-3', 'Demo Servicios Corporativos', 'Espa\u00f1a', 5, 'ES-B99887766', 'Madrid'), V('v-4', 'Demo Envases M\u00e9xico', 'M\u00e9xico', 5, '', 'Monterrey')],
      operaciones: [O('30', 'v-2', 2600 * MM, { metodo: 'TU', pli: 'MCG' }), O('33', 'v-3', 380 * MM, { metodo: 'TU', pli: 'MCG' }), O('01', 'v-4', 2450 * MM, { metodo: 'TU', pli: 'MCG' }), O('42', 'v-1', 95 * MM, { principal: 1800 * MM, tasa: 6.8, metodo: 'PC' }), O('55', 'v-1', 120 * MM, { metodo: 'TU', pli: 'MCG' })],
      eeff: { egresosVinc: 3100 * MM, ingresosNetos: 4700 * MM }, forms: formsBase({ F1: 'En diligenciamiento', MAT: 'Enviado' }), comparables: comps(true), pliParte: 3.0, ventasParte: 4700 * MM, costosParte: 4563 * MM,
      gerenteId: 'u-ger', socioId: 'u-soc', docId: 'u-doc', qaId: 'u-qa', diasRestantes: 35, hallazgos: [], avance: 22 },
    { id: 'enc-2', clienteId: 'cl-2', ag: 2025, etapa: 'Validaci\u00f3n (C-ARR)', patrimonio: 3200 * MM, ingresos: 3500 * MM, grupoMultinacional: true, matrizColombiana: false,
      matriz: 'Ejemplo Parts Inc. (Estados Unidos)',
      vinculados: [V('v-5', 'Ejemplo Parts Inc.', 'Estados Unidos', 1, 'US-45-0099', 'Miami'), V('v-6', 'Ejemplo Parts Chile SpA', 'Chile', 5, 'CL-76.111.222-3', 'Santiago')],
      operaciones: [O('31', 'v-5', 2700 * MM, { metodo: 'PR', pli: 'MB' }), O('02', 'v-6', 310 * MM, { metodo: 'TU', pli: 'MO' })],
      eeff: { egresosVinc: 2700 * MM }, forms: formsBase({ F1: 'Pendiente', F2: 'Aceptado', F3: 'Aceptado', F4: 'Aceptado', F6: 'Aceptado', MAT: 'Enviado' }), comparables: [], gerenteId: 'u-ger', socioId: 'u-soc', docId: 'u-doc', qaId: 'u-qa', diasRestantes: 30, hallazgos: [], avance: 40 },
    { id: 'enc-3', clienteId: 'cl-3', ag: 2025, etapa: 'An\u00e1lisis', patrimonio: 12000 * MM, ingresos: 8800 * MM, grupoMultinacional: true, matrizColombiana: false,
      matriz: 'Muestra Chemicals AG (Suiza)',
      vinculados: [V('v-7', 'Muestra Chemicals AG', 'Suiza', 1, 'CHE-101.202.303', 'Basilea'), V('v-8', 'Muestra Brasil Ltda.', 'Brasil', 5, 'BR-11222333000144', 'S\u00e3o Paulo')],
      operaciones: [O('30', 'v-7', 5400 * MM, { metodo: 'TU', pli: 'MCG' }), O('34', 'v-7', 900 * MM, { metodo: 'TU', pli: 'MCG' }), O('01', 'v-8', 1700 * MM, { metodo: 'TU', pli: 'MO' })],
      eeff: { egresosVinc: 6300 * MM }, forms: formsBase('all'), comparables: comps(false), pliParte: 6.1, ventasParte: 8800 * MM, costosParte: 8294 * MM,
      gerenteId: 'u-ger', socioId: 'u-soc', docId: 'u-doc', qaId: 'u-qa', diasRestantes: 28, hallazgos: [{ id: 'h-1', cod: 'C3-1', capa: 'C3', sev: 'B', tipo: 'RANGO', txt: 'Tabla de rango sin r\u00f3tulo de Q3', ri: 'RI-06', estado: 'Abierto' }], avance: 58 },
    { id: 'enc-4', clienteId: 'cl-4', ag: 2025, etapa: 'Documento y QA', patrimonio: 6100 * MM, ingresos: 5200 * MM, grupoMultinacional: true, matrizColombiana: false,
      matriz: 'Prueba Software LLC (Estados Unidos)',
      vinculados: [V('v-9', 'Prueba Software LLC', 'Estados Unidos', 1, 'US-88-7766', 'Austin')],
      operaciones: [O('04', 'v-9', 2900 * MM, { metodo: 'TU', pli: 'MCG' }), O('54', 'v-9', 640 * MM, { metodo: 'TU', pli: 'MO' })],
      eeff: { egresosVinc: 640 * MM }, forms: formsBase('all'), comparables: comps(false), pliParte: 8.4, ventasParte: 5200 * MM, costosParte: 4797 * MM,
      gerenteId: 'u-ger', socioId: 'u-soc', docId: 'u-doc', qaId: 'u-qa', diasRestantes: 20, hallazgos: [{ id: 'h-2', cod: 'C2-1', capa: 'C2', sev: 'A', tipo: 'AL-DI', txt: 'M\u00e9todo del IL distinto al de la DI (cotejo AL-DI)', ri: 'RI-07', estado: 'Abierto' }], avance: 76 },
    { id: 'enc-5', clienteId: 'cl-5', ag: 2025, etapa: 'Por iniciar', patrimonio: 1900 * MM, ingresos: 2100 * MM, grupoMultinacional: false, matrizColombiana: false,
      vinculados: [V('v-10', 'Flores Ficticias BV', 'Pa\u00edses Bajos', 5, 'NL-8899', '\u00c1msterdam')],
      operaciones: [O('01', 'v-10', 640 * MM, { metodo: 'PC' })], eeff: {}, forms: formsBase(), comparables: [], gerenteId: 'u-ger', socioId: 'u-soc', docId: 'u-doc', qaId: 'u-qa', diasRestantes: 5, hallazgos: [], avance: 0 },
    { id: 'enc-6', clienteId: 'cl-6', ag: 2025, etapa: 'Aprobaci\u00f3n (C-EMI)', patrimonio: 7300 * MM, ingresos: 6400 * MM, grupoMultinacional: true, matrizColombiana: false,
      matriz: 'Simulada Tech Corp (Estados Unidos)',
      vinculados: [V('v-11', 'Simulada Tech Corp', 'Estados Unidos', 1, 'US-12-3456', 'San Jos\u00e9'), V('v-12', 'Simulada Qatar LLC', 'Qatar', 5, 'QA-7781', 'Doha')],
      operaciones: [O('31', 'v-11', 3900 * MM, { metodo: 'PR', pli: 'MB' }), O('36', 'v-12', 560 * MM, { metodo: 'TU', pli: 'MCG' })],
      eeff: { egresosVinc: 4460 * MM }, forms: formsBase('all'), comparables: comps(false), pliParte: 7.9, ventasParte: 6400 * MM, costosParte: 5931 * MM, cvParte: 5894400000,
      gerenteId: 'u-ger', socioId: 'u-soc', docId: 'u-doc', qaId: 'u-qa', diasRestantes: 8, hallazgos: [{ id: 'h-3', cod: 'C5-1', capa: 'C5', sev: 'C', tipo: 'FORMATO', txt: 'Formato de miles inconsistente en anexo', ri: 'RI-02', estado: 'Cerrado' }], avance: 92 },
    { id: 'enc-7', clienteId: 'cl-7', ag: 2025, etapa: 'Insumos del cliente', patrimonio: 5300 * MM, ingresos: 3300 * MM, grupoMultinacional: false, matrizColombiana: false,
      vinculados: [V('v-13', 'Ejemplar Shipping Inc.', 'Panam\u00e1', 5, 'PA-6610', 'Col\u00f3n')],
      operaciones: [O('43', 'v-13', 2350 * MM, { metodo: 'PC' })], eeff: { egresosVinc: 2350 * MM }, forms: formsBase({ F1: 'Devuelto', MAT: 'Aceptado' }), comparables: [],
      gerenteId: 'u-ger', socioId: 'u-soc', docId: 'u-doc', qaId: 'u-qa', diasRestantes: 50, hallazgos: [], avance: 15 },
    { id: 'enc-8', clienteId: 'cl-8', ag: 2025, etapa: 'Presentado', patrimonio: 22000 * MM, ingresos: 15000 * MM, grupoMultinacional: true, matrizColombiana: true, ingresosConsolidados: 4400000 * MM,
      matriz: 'FARMA DEMOSTRATIVA S.A. (Colombia)',
      vinculados: [V('v-14', 'Farma Demo Per\u00fa S.A.C.', 'Per\u00fa', 1, 'PE-20555', 'Lima'), V('v-15', 'Farma Demo Espa\u00f1a S.L.', 'Espa\u00f1a', 1, 'ES-B11223344', 'Barcelona')],
      operaciones: [O('01', 'v-14', 6200 * MM, { metodo: 'TU', pli: 'MO' }), O('25', 'v-15', 2600 * MM, { metodo: 'TU', pli: 'MO' })],
      eeff: { egresosVinc: 0 }, forms: formsBase('all'), comparables: comps(false), pliParte: 7.0, ventasParte: 15000 * MM, costosParte: 13950 * MM,
      gerenteId: 'u-ger', socioId: 'u-soc', docId: 'u-doc', qaId: 'u-qa', diasRestantes: 0, hallazgos: [{ id: 'h-4', cod: 'C2-1', capa: 'C2', sev: 'A', tipo: 'AL-DI', txt: 'M\u00e9todo del IL distinto al de la DI en la operaci\u00f3n 25 (cotejo AL-DI)', ri: 'RI-07', estado: 'Cerrado', evidencia: 'Matriz de la DI corregida antes de presentar (RI-02)' }], avance: 100, presentado: true },
    // otras dos sociedades del grupo de EMPRESA DEMO: clientes de la firma, cada una con su encargo
    { id: 'enc-9', clienteId: 'cl-9', ag: 2025, etapa: 'Insumos del cliente', patrimonio: 2600 * MM, ingresos: 3400 * MM, grupoMultinacional: true, matrizColombiana: false,
      matriz: 'Grupo Demo Holdings (Panam\u00e1)',
      vinculados: [V('v-16', 'DEMO ZONA FRANCA S.A.S. (usuario industrial)', 'Colombia (zona franca)', 6, '999000019', 'Bogot\u00e1')],
      operaciones: [O('01', 'v-16', 2500 * MM, { metodo: 'CA', pli: 'MB2' })], eeff: {}, forms: formsBase({ F1: 'Enviado' }), comparables: [], gerenteId: 'u-ger', socioId: 'u-soc', docId: 'u-doc', qaId: 'u-qa', diasRestantes: 40, hallazgos: [], avance: 10 },
    { id: 'enc-10', clienteId: 'cl-10', ag: 2025, etapa: 'Por iniciar', patrimonio: 1200 * MM, ingresos: 3150 * MM, grupoMultinacional: true, matrizColombiana: false,
      matriz: 'Grupo Demo Holdings (Panam\u00e1)',
      vinculados: [V('v-17', 'Grupo Demo Holdings', 'Panam\u00e1', 1, 'PA-778812', 'Ciudad de Panam\u00e1')],
      operaciones: [O('33', 'v-17', 210 * MM, { metodo: 'TU', pli: 'MCG' })], eeff: {}, forms: formsBase(), comparables: [], gerenteId: 'u-ger', socioId: 'u-soc', docId: 'u-doc', qaId: 'u-qa', diasRestantes: 45, hallazgos: [], avance: 0 }
  ];
  /* Varios encargos de un mismo cliente: EMPRESA DEMO tiene el ano anterior presentado, una
     correccion de ese ano y una empresa del grupo (DEMO ENVASES ANDINA) con su propio encargo */
  E.push(
    { id: 'enc-11', clienteId: 'cl-1', ag: 2024, etapa: 'Presentado', patrimonio: 8400 * MM, ingresos: 4300 * MM, grupoMultinacional: true, matrizColombiana: false, ingresosConsolidados: 860000 * MM,
      matriz: 'Grupo Demo Holdings (Panam\u00e1)', alcance: { DI: true, IL: true, IM: true, CBC: true },
      vinculados: [V('v-31', 'Grupo Demo Holdings', 'Panam\u00e1', 1, 'PA-778812', 'Ciudad de Panam\u00e1'), V('v-32', 'Demo Trading Ltd.', 'Bahamas', 5, 'BS-55120', 'Nassau'), V('v-33', 'Demo Envases M\u00e9xico', 'M\u00e9xico', 5, 'MX-DEM-440912', 'Monterrey')],
      operaciones: [O('30', 'v-32', 2400 * MM, { metodo: 'TU', pli: 'MCG' }), O('01', 'v-33', 2250 * MM, { metodo: 'TU', pli: 'MCG' }), O('55', 'v-31', 110 * MM, { metodo: 'TU', pli: 'MCG' })],
      eeff: { egresosVinc: 2900 * MM, ingresosNetos: 4300 * MM }, forms: formsBase('all'), comparables: comps(false), pliParte: 6.2, ventasParte: 4300 * MM, costosParte: 4048964218,
      gerenteId: 'u-ger', socioId: 'u-soc', docId: 'u-doc', qaId: 'u-qa', diasRestantes: 0, hallazgos: [], avance: 100, presentado: true },
    { id: 'enc-12', clienteId: 'cl-1', ag: 2024, etapa: 'Insumos del cliente', patrimonio: 8400 * MM, ingresos: 4300 * MM, grupoMultinacional: true, matrizColombiana: false,
      matriz: 'Grupo Demo Holdings (Panam\u00e1)', alcance: { DI: true, IL: false, IM: false, CBC: false },
      correccion: { de: 'enc-11', tipo: 'Correcci\u00f3n voluntaria (art. 588 ET)', motivo: 'Ajustar el monto de la compra de inventario a Demo Trading Ltd. en la declaraci\u00f3n informativa', objetivo: '2026-08-14' },
      vinculados: [V('v-36', 'Demo Trading Ltd.', 'Bahamas', 5, 'BS-55120', 'Nassau')],
      operaciones: [O('30', 'v-36', 2550 * MM, { metodo: 'TU', pli: 'MCG' })],
      eeff: {}, forms: formsBase({ F1: 'Aceptado', F2: 'Aceptado', F3: 'Aceptado', F4: 'Aceptado', F6: 'Aceptado', MAT: 'Pendiente' }), comparables: [], gerenteId: 'u-ger', socioId: 'u-soc', docId: 'u-doc', qaId: 'u-qa', diasRestantes: 15, hallazgos: [], avance: 30 },
    { id: 'enc-13', clienteId: 'cl-11', ag: 2025, etapa: 'Insumos del cliente', patrimonio: 5400 * MM, ingresos: 3900 * MM, grupoMultinacional: true, matrizColombiana: false,
      matriz: 'Grupo Demo Holdings (Panam\u00e1)',
      vinculados: [V('v-34', 'Grupo Demo Holdings', 'Panam\u00e1', 1, 'PA-778812', 'Ciudad de Panam\u00e1'), V('v-35', 'Demo Envases M\u00e9xico', 'M\u00e9xico', 5, '', 'Monterrey')],
      operaciones: [O('01', 'v-35', 2300 * MM, { metodo: 'TU', pli: 'MO' }), O('33', 'v-34', 180 * MM, { metodo: 'TU', pli: 'MCG' })],
      eeff: {}, forms: formsBase(), comparables: [], gerenteId: 'u-ger', socioId: 'u-soc', docId: 'u-doc', qaId: 'u-qa', diasRestantes: 45, hallazgos: [], avance: 0 }
  );
  E.forEach(function (e, i) { e.reest = 'NO'; e.accost = 'NO'; e.codigo = 'ENC-' + String(e.ag).slice(2) + '-' + ('00' + (i + 1)).slice(-3); e.bitacora = [{ f: '2026-06-02', u: 'u-ger', t: 'Encargo creado desde el asistente' }, { f: '2026-06-03', u: 'u-soc', t: 'Encargo activado: biblioteca v3 anclada (RN-PT-04)' }].reverse(); });
  E.forEach(function (e) {
    if (['F1', 'F2', 'F3', 'F4'].every(function (k) { return e.forms[k].estado === 'Aceptado'; })) { e.arrPor = 'u-soc'; }
    e.bibVer = 3; e.expediente = expSeed(e);
  });
  E[3].metodoIL = 'CA'; E[3].pliIL = 'MCG';
  E[3].bitacora.unshift({ f: '2026-07-10', u: 'u-qa', t: 'Hallazgo A registrado: cotejo AL-DI, la DI declara TU y el informe local analiza CA (RI-07)' });
  E[5].metodoIL = 'PR'; E[5].pliIL = 'MB'; E[5].justMetodo = 'PR con MB: distribuidor de equipos sin transformaci\u00f3n; hechos, informaci\u00f3n, comparabilidad y ajustes revisados.'; E[5].descarte = desc('PR');
  E[7].metodoIL = 'TU'; E[7].pliIL = 'MO'; E[7].justMetodo = 'TU con MO: distribuidor de rutina; los 4 criterios revisados.'; E[7].descarte = desc('TU'); E[7].aprobadoPor = 'u-soc';
  /* El encargo del 2024 ya se entrego: su analisis quedo guardado y la socia aprobo la emision */
  E[10].metodoIL = 'TU'; E[10].pliIL = 'MCG'; E[10].justMetodo = 'TU con MCG: comercializadora de rutina; hechos, informaci\u00f3n, comparabilidad y ajustes revisados.'; E[10].descarte = desc('TU'); E[10].aprobadoPor = 'u-soc';
  return E;
  }
  try {
    M.ENCARGOS = M.load('encargos', null) || seedEncargos();
    M.ENCARGOS.forEach(M.formAplica); if (M.seedForms) { M.seedForms(); }
    M.ENCARGOS.forEach(function (e) { if (e.vence && typeof e.vence === 'string') { e.vence = M.parseIso(e.vence); } });
  } catch (x) { M.sanar(x); }

  /* Derivados: vencimiento, sujecion, alcance por defecto, estado por obligacion */
  M.derivar = function (e) {
    var cl = M.cliente(e.clienteId);
    var v = L.vencimiento(cl.nit, e.ag); e.vence = v.fecha; e.venceOrd = v.ordinal;
    e.venceCbc = L.vencimientoCbc(e.ag).fecha;
    // la correccion no tiene plazo DIAN propio: se trabaja con la fecha acordada con la firma
    if (e.correccion) { e.vence = M.parseIso(e.correccion.objetivo); e.venceOrd = null; }
    e.suj = L.sujecion(e);
    if (!e.alcance) { e.alcance = { DI: e.suj.obligaciones.DI.aplica, IL: e.suj.obligaciones.IL.aplica, IM: e.suj.obligaciones.IM.aplica, CBC: e.suj.obligaciones.CBC.aplica }; }
    if (!e.oblEstado) {
      e.oblEstado = {};
      ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) { var f120 = k === 'CBC' && e.alcance.CBC && e.alcance.DI && e.suj.obligaciones.CBC.modo !== 'Presenta';
        e.oblEstado[k] = { estado: !e.alcance[k] ? 'No aplica' : e.presentado ? (f120 ? 'Notificada' : 'Presentada') : 'Pendiente', acuse: !e.presentado || !e.alcance[k] ? '' : f120 ? 'Notificada en el Formulario 120, con el acuse de la declaraci\u00f3n informativa' : 'Acuse DIAN 9100' + Math.floor(10000 + Math.random() * 89999) + ' (simulado)' }; });
    }
    e.sem = L.semaforo(e);
    return e;
  };
  try { M.ENCARGOS.forEach(M.derivar); } catch (x) { M.sanar(x); }
  M.enc = function (id) { return M.ENCARGOS.filter(function (e) { return e.id === id; })[0]; };
  /* Empresas que ve el usuario del cliente: la suya y las de su grupo atendidas por la firma */
  M.misEmpresas = function () {
    if (M.ME.cara !== 'cliente') { return []; }
    return [M.ME.clienteId].concat(M.CLIENTES.filter(function (c) { return c.grupoDe === M.ME.clienteId; }).map(function (c) { return c.id; }));
  };
  /* Nombre del encargo para el cliente: ano, correccion y empresa (si tiene varias) */
  M.encTitulo = function (e) {
    var t = (e.correccion ? 'Correcci\u00f3n \u00b7 ' : 'Precios de transferencia \u00b7 ') + 'a\u00f1o gravable ' + e.ag;
    return t;
  };
  M.encEmpresa = function (e) { return M.cliente(e.clienteId).nombre; };
  M.encVisibles = function () {
    return M.ENCARGOS.filter(function (e) {
      if (M.ME.cara === 'cliente') { return M.misEmpresas().indexOf(e.clienteId) >= 0 && (!M.accEnc || M.accEnc(M.ACC && M.ACC[M.ME.id], e)); }
      return true;
    });
  };

  /* ---------------- Flujos de proceso (BPMN en ECOREX) ---------------- */
  /* Estados del encargo segun el requerimiento (nota 10, seccion 7). Las columnas de abajo son las del tablero de tareas. */
  M.ESTADOS = ['Borrador', 'Activo', 'En recolecci\u00f3n', 'En validaci\u00f3n', 'Arranque aprobado', 'En elaboraci\u00f3n', 'En revisi\u00f3n de calidad', 'Emisi\u00f3n aprobada', 'Entregado', 'Cerrado', 'Archivado'];
  M.ESTADOS_LAT = ['Suspendido', 'Cancelado'];
  M.COLUMNAS = ['Por iniciar', 'Insumos del cliente', 'Validaci\u00f3n (C-ARR)', 'An\u00e1lisis', 'Documento y QA', 'Aprobaci\u00f3n (C-EMI)', 'Presentado'];
  /* Los cuatro flujos que instala el sistema real (PtKitService): mismos pasos, nombres, columnas y cargos.
     Los pasos del cliente los cierra por ahora el gerente. "dev" es el paso al que vuelve la salida Devuelto de la compuerta. */
  M.FLUJOS = {
    'FLW-PT-DI': { nombre: 'PT - Declaraci\u00f3n informativa', obl: 'DI', pasos: [
      { id: 'Insumos', n: 'Solicitar insumos al cliente', col: 1, forms: ['F1', 'F2', 'F3', 'F4', 'F5', 'F6', 'MAT'], rol: 'T-GER' },
      { id: 'C_ARR', n: 'Validar insumos (C-ARR)', col: 2, gate: 'C-ARR', rol: 'T-SOC', dev: 'Insumos' },
      { id: 'Matriz', n: 'Validar la matriz y calcular la sujeci\u00f3n', col: 3, rol: 'T-GER' },
      { id: 'Formato', n: 'Preparar formato 1125 y F120', col: 4, rol: 'T-DOC' },
      { id: 'C_EMI', n: 'Aprobar emisi\u00f3n (C-EMI)', col: 5, gate: 'C-EMI', rol: 'T-SOC', dev: 'Formato' },
      { id: 'Presentar', n: 'El cliente presenta y carga el acuse', col: 6, rol: 'T-GER' }] },
    'FLW-PT-IL': { nombre: 'PT - Informe local', obl: 'IL', pasos: [
      { id: 'Insumos', n: 'Solicitar insumos al cliente', col: 1, forms: ['F1', 'F2', 'F3', 'F4', 'F5', 'F6', 'MAT'], rol: 'T-GER' },
      { id: 'C_ARR', n: 'Validar insumos (C-ARR)', col: 2, gate: 'C-ARR', rol: 'T-SOC', dev: 'Insumos' },
      { id: 'Analisis', n: 'An\u00e1lisis funcional y econ\u00f3mico', col: 3, forms: ['FC3'], rol: 'T-DOC' },
      { id: 'Documento', n: 'Redacci\u00f3n del documento y QA', col: 4, rol: 'T-DOC' },
      { id: 'C_EMI', n: 'Aprobar emisi\u00f3n (C-EMI)', col: 5, gate: 'C-EMI', rol: 'T-SOC', dev: 'Documento' },
      { id: 'Presentar', n: 'El cliente presenta y carga el acuse', col: 6, rol: 'T-GER' }] },
    'FLW-PT-IM': { nombre: 'PT - Informe maestro', obl: 'IM', pasos: [
      { id: 'Insumos', n: 'Solicitar informaci\u00f3n del grupo', col: 1, forms: ['F6'], rol: 'T-GER' },
      { id: 'C_AM', n: 'Validar la informaci\u00f3n del grupo (C-AM)', col: 3, gate: 'C-AM', rol: 'T-SOC', dev: 'Insumos' },
      { id: 'Documento', n: 'Redacci\u00f3n IM-1 a IM-5 y QA', col: 4, rol: 'T-DOC' },
      { id: 'C_EMI', n: 'Aprobar emisi\u00f3n (C-EMI)', col: 5, gate: 'C-EMI', rol: 'T-SOC', dev: 'Documento' },
      { id: 'Presentar', n: 'El cliente presenta y carga el acuse', col: 6, rol: 'T-GER' }] },
    'FLW-PT-CBC': { nombre: 'PT - Pa\u00eds por pa\u00eds', obl: 'CBC', pasos: [
      { id: 'Entidad', n: 'Confirmar la entidad que presenta', col: 1, forms: ['F6'], rol: 'T-GER' },
      { id: 'Notificacion', n: 'Preparar la notificaci\u00f3n', col: 4, rol: 'T-GER' },
      { id: 'Presentar', n: 'El cliente la presenta y carga el soporte', col: 6, rol: 'T-GER' }] }
  };
  /* Numero de tarea del sistema: el mismo consecutivo de todas las tareas de la empresa (T00032, T00033...) */
  M.tareaNum = function (n) { return 'T' + ('0000' + (31 + n)).slice(-5); };
  M.tareaSig = function () { return M.tareaNum(M.TAREAS.length + M.ENCARGOS.filter(function (e) { return e.ifeTarea; }).length + 1); };
  M.FLUJO_POR_OBL = { DI: 'FLW-PT-DI', IL: 'FLW-PT-IL', IM: 'FLW-PT-IM', CBC: 'FLW-PT-CBC' };
  M.OBL_TXT = { DI: 'Declaraci\u00f3n informativa', IL: 'Informe local', IM: 'Informe maestro', CBC: 'Pa\u00eds por pa\u00eds' };
  M.OBL_CORTO = { DI: 'DI', IL: 'IL', IM: 'IM', CBC: 'CbC' };

  /* ---------------- Programaciones (programador) y tareas (tablero) ---------------- */
  var DISPARO = { DI: 60, IL: 90, IM: 75, CBC: 30 }, DISPARO_NOTIF = 45; // la notificacion se prepara antes de la DI, en la que viaja
  M.DISPARO_DEF = DISPARO;
  /* Pais por pais: quien solo NOTIFICA lo hace con la declaracion informativa (casillas 37 a 44 del F120) o, si no
     declara, por correo en la misma fecha de septiembre por digito del NIT (Res. 227 art. 1.6.4.5 par. 1 y 2).
     El decimo dia habil de diciembre es solo para quien PRESENTA el informe (D. 2229/2023 art. 1.6.1.13.2.29 num. 2). */
  M.cbcModo = function (e) { var o = ((e.suj || M.L.sujecion(e)).obligaciones || {}).CBC; return o && o.modo === 'Presenta' ? 'Presenta' : 'Notifica'; };
  M.venceObl = function (e, k) { return k === 'CBC' && M.cbcModo(e) === 'Presenta' ? e.venceCbc : e.vence; };
  M.cbcEnF120 = function (e) { return !!(e.alcance && e.alcance.CBC && e.alcance.DI) && M.cbcModo(e) === 'Notifica'; };
  M.disparoDef = function (e, k) { return k === 'CBC' && M.cbcModo(e) !== 'Presenta' ? DISPARO_NOTIF : DISPARO[k]; };
  function seedProgs() {
    M.PROGS = []; M.TAREAS = []; var nT = 0;
    M.ENCARGOS.forEach(function (e) {
      ['DI', 'IL', 'IM', 'CBC'].forEach(function (k) {
        if (!e.alcance[k]) { return; }
        var vence = M.venceObl(e, k);
        var p = { id: 'pg-' + e.id + '-' + k, encId: e.id, obl: k, flujo: M.FLUJO_POR_OBL[k], diasAntes: M.disparoDef(e, k), vence: M.iso(vence), activa: true, responsableId: k === 'DI' || k === 'CBC' ? 'u-ger' : 'u-doc', estado: 'Programada', tareaId: null };
        var disparo = M.addDays(vence, -p.diasAntes);
        if ((disparo <= M.TODAY && e.etapa !== 'Por iniciar') || e.presentado) {
          nT++;
          var col = M.COLUMNAS.indexOf(e.etapa); var fl = M.FLUJOS[p.flujo];
          var paso = 0; fl.pasos.forEach(function (ps, i) { if (ps.col <= col) { paso = i; } });
          if (k === 'CBC' && col < 4) { paso = 0; }
          if (e.presentado) { paso = fl.pasos.length - 1; }
          var t = { id: 'tk-' + nT, codigo: M.tareaNum(nT), encId: e.id, obl: k, flujo: p.flujo, paso: paso, responsableId: p.responsableId, creada: M.iso(disparo), vence: p.vence, hecho: e.presentado };
          M.TAREAS.push(t); p.estado = e.presentado ? 'Cumplida' : 'Disparada'; p.tareaId = t.id;
        }
        M.PROGS.push(p);
      });
      if (!e.limInsumos && !e.presentado) {
        e.limInsumos = M.iso(M.limPropuestaDe(e, M.parseIso('2026-06-03'), e.diasRestantes == null ? 20 : e.diasRestantes).f);
        (e.bitacora || []).forEach(function (b) { if (b.t.indexOf('Encargo activado: biblioteca') === 0) { b.t += '; fecha l\u00edmite de insumos del cliente: ' + M.fd(M.parseIso(e.limInsumos)); } });
      }
    });
  }
  M.PROGS = M.load('progs', null);
  M.TAREAS = M.load('tareas', null);
  if (!M.PROGS) { seedProgs(); }
  M.resetMem = function () {
    M.TODAY = new Date(2026, 6, 15); M.save('today', null);
    M.rolesReiniciar(); M.F.parVer = null; M.F.parCamb = {};
    M.PARAMS = M.PARAMS_DEF(); M.CLIENTES = seedClientes(); M.ENCARGOS = seedEncargos(); M.ENCARGOS.forEach(M.formAplica); if (M.seedForms) { M.seedForms(); } M.ENCARGOS.forEach(M.derivar); seedProgs();
  };
  M.tarea = function (id) { return M.TAREAS.filter(function (t) { return t.id === id; })[0]; };
  M.persist = function () {
    M.save('encargos', M.ENCARGOS.map(function (e) { var c = {}; for (var k in e) { if (k !== 'suj' && k !== 'sem') { c[k] = e[k]; } } c.vence = M.iso(e.vence); c.venceCbc = M.iso(e.venceCbc); return c; }));
    M.save('clientes', M.CLIENTES); M.save('progs', M.PROGS); M.save('tareas', M.TAREAS); L.saveParams();
  };
  M.resetDemo = function () { ['encargos', 'clientes', 'progs', 'tareas', 'kit', 'params', 'bib', 'acc', 'invit', 'min', 'marks', 'saved', 'order', 'hidden', 'pinned', 'me', 'modo', 'today', 'roles'].forEach(function (k) { try { localStorage.removeItem('pt.' + k); } catch (x) { /* */ } }); location.reload(); };
  M.log = function (e, t) { e.bitacora = e.bitacora || []; e.bitacora.unshift({ f: M.iso(M.TODAY), u: M.ME.id, t: t }); };
})();
