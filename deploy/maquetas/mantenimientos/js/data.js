/* =====================================================================
   MAQUETA Mantenimientos - datos demo (deterministas).
   Modelo propuesto:
     Cliente (Directorio) 1-N Equipo
     Equipo N-1 Estructura (grupo de equipo: Motores, Compresores...)
     Estructura = secciones: [campos propios] | [tabla propia] | [bloque de la biblioteca (vinculado)]
     Equipo: valores EAV por campo + filas por tabla + historial + programaciones
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M;

  M.TIPOS = [
    { k: 'text', l: 'Texto', i: 'txt' },
    { k: 'number', l: 'N\u00famero', i: 'hash' },
    { k: 'date', l: 'Fecha', i: 'calendar' },
    { k: 'bool', l: 'S\u00ed / No', i: 'toggle' },
    { k: 'select', l: 'Lista', i: 'listc' },
    { k: 'multi', l: 'Lista m\u00faltiple', i: 'multi' },
    { k: 'lookup', l: 'Lista del Contenedor', i: 'db' },
    { k: 'url', l: 'Enlace (URL)', i: 'globe' },
    { k: 'calc', l: 'Calculado', i: 'calc' },
    { k: 'readonly', l: 'Solo lectura', i: 'lock' },
    { k: 'file', l: 'Archivo / foto', i: 'image' },
    { k: 'user', l: 'Usuario', i: 'user' }
  ];
  M.tipoLabel = function (k) { var t = M.TIPOS.filter(function (x) { return x.k === k; })[0]; return t ? t.l : k; };

  M.CLIENTES = [
    { id: 'c0', nombre: 'BITCODE', sub: 'Equipos propios', propio: true, nit: '901.234.567-1', ciudad: 'Cali', color: '#1B1B1E', sedes: ['Oficina Cali', 'Data center', 'Bodega'] },
    { id: 'c1', nombre: 'Agrometalicas S.A.S.', nit: '800.456.789-2', ciudad: 'Palmira', color: '#16A34A', sedes: ['Planta Palmira', 'Bodega Yumbo', 'Taller de soldadura'] },
    { id: 'c2', nombre: 'Soldarco S.A.S.', nit: '860.112.334-5', ciudad: 'Bogot\u00e1', color: '#2563EB', sedes: ['Planta Bogot\u00e1', 'Centro de distribuci\u00f3n'] },
    { id: 'c3', nombre: 'Cl\u00ednica Visal', nit: '805.998.221-0', ciudad: 'Cali', color: '#E11D48', sedes: ['Sede Norte', 'Sede Sur', 'Urgencias'] },
    { id: 'c4', nombre: 'Ingenio La Esperanza', nit: '891.300.765-8', ciudad: 'Candelaria', color: '#C77A06', sedes: ['F\u00e1brica', 'Calderas', 'Campo'] },
    { id: 'c5', nombre: 'Hotel Mirador del Valle', nit: '900.765.432-1', ciudad: 'Jamund\u00ed', color: '#7C3AED', sedes: ['Torre A', 'Cocina central', 'Piscina y spa'] },
    { id: 'c6', nombre: 'Epring Ingenier\u00eda', nit: '900.111.222-3', ciudad: 'Yumbo', color: '#64748B', sedes: ['Taller', 'Obra Yumbo'] }
  ];
  M.cliente = function (id) { return M.CLIENTES.filter(function (c) { return c.id === id; })[0]; };

  M.USERS = [
    { id: 'u1', nombre: 'H\u00e9ctor Ram\u00edrez', rol: 'T\u00e9cnico mec\u00e1nico', color: '#2563EB' },
    { id: 'u2', nombre: 'Laura G\u00f3mez', rol: 'T\u00e9cnica electricista', color: '#E11D48' },
    { id: 'u3', nombre: 'Andr\u00e9s Mu\u00f1oz', rol: 'T\u00e9cnico refrigeraci\u00f3n', color: '#16A34A' },
    { id: 'u4', nombre: 'Carolina Rojas', rol: 'Coordinadora de mantenimiento', color: '#C77A06' },
    { id: 'u5', nombre: 'Juli\u00e1n Ortiz', rol: 'T\u00e9cnico TI', color: '#7C3AED' }
  ];
  M.user = function (id) { return M.USERS.filter(function (u) { return u.id === id; })[0]; };

  M.FLUJOS = [
    { id: 'f1', nombre: 'MTTO PREVENTIVO', pasos: 5, tablero: 'Mantenimientos \u00b7 T\u00e9cnicos' },
    { id: 'f2', nombre: 'MTTO CORRECTIVO', pasos: 6, tablero: 'Mantenimientos \u00b7 Coordinaci\u00f3n' },
    { id: 'f3', nombre: 'INSPECCI\u00d3N RUTINARIA', pasos: 3, tablero: 'Mantenimientos \u00b7 T\u00e9cnicos' },
    { id: 'f4', nombre: 'CALIBRACI\u00d3N DE EQUIPOS', pasos: 4, tablero: 'Taller interno' }
  ];
  M.TABLEROS = ['Mantenimientos \u00b7 T\u00e9cnicos', 'Mantenimientos \u00b7 Coordinaci\u00f3n', 'Soporte en sitio', 'Taller interno'];

  function f(key, label, type, x) { var o = { key: key, label: label, type: type }; if (x) { for (var k in x) { o[k] = x[k]; } } return o; }

  /* ---------------- Biblioteca de bloques reutilizables ---------------- */
  M.BLOQUES = [
    { id: 'blk-placa', nombre: 'Placa el\u00e9ctrica', tipo: 'campos', icon: 'zap', desc: 'Datos de placa: tensi\u00f3n, corriente, potencia, frecuencia', campos: [
      f('voltaje', 'Voltaje', 'number', { unit: 'V' }), f('corriente', 'Corriente', 'number', { unit: 'A' }), f('potencia', 'Potencia', 'number', { unit: 'kW', grid: true }),
      f('frecuencia', 'Frecuencia', 'select', { options: ['60 Hz', '50 Hz'] }), f('fases', 'Fases', 'select', { options: ['Trif\u00e1sico', 'Monof\u00e1sico', 'Bif\u00e1sico'] }),
      f('ip', 'Protecci\u00f3n IP', 'select', { options: ['IP44', 'IP54', 'IP55', 'IP65'] })] },
    { id: 'blk-compra', nombre: 'Compra y garant\u00eda', tipo: 'campos', icon: 'dollar', desc: 'Proveedor, fecha, valor y vencimiento de garant\u00eda', campos: [
      f('proveedor', 'Proveedor', 'lookup', { source: 'Directorio \u00b7 Proveedores', w: 3 }), f('fecha_compra', 'Fecha de compra', 'date'),
      f('valor_compra', 'Valor de compra', 'number', { unit: '$' }), f('garantia', 'Garant\u00eda hasta', 'date'), f('factura', 'Factura', 'text')] },
    { id: 'blk-ubic', nombre: 'Ubicaci\u00f3n f\u00edsica', tipo: 'campos', icon: 'mappin', desc: '\u00c1rea, piso, referencia y foto del sitio', campos: [
      f('area', '\u00c1rea', 'select', { options: ['Producci\u00f3n', 'Servicios generales', 'Administraci\u00f3n', 'Exterior'] }), f('piso', 'Piso / nivel', 'text'),
      f('referencia', 'Referencia de ubicaci\u00f3n', 'text', { w: 3 }), f('foto_sitio', 'Foto del sitio', 'file')] },
    { id: 'tbl-comp', nombre: 'Componentes y repuestos', tipo: 'tabla', icon: 'box', desc: 'Piezas con vida \u00fatil y \u00faltimo cambio', columnas: [
      f('componente', 'Componente', 'text'), f('referencia', 'Referencia', 'text'), f('cantidad', 'Cant.', 'number'),
      f('vida', 'Vida \u00fatil', 'number', { unit: 'h' }), f('uso', 'Uso actual', 'number', { unit: 'h' }), f('cambio', '\u00daltimo cambio', 'date')] },
    { id: 'tbl-lect', nombre: 'Lecturas de medici\u00f3n', tipo: 'tabla', icon: 'activity', desc: 'Mediciones peri\u00f3dicas: temperatura, vibraci\u00f3n, presi\u00f3n', columnas: [
      f('fecha', 'Fecha', 'date'), f('variable', 'Variable', 'select', { options: ['Temperatura', 'Vibraci\u00f3n', 'Presi\u00f3n', 'Corriente', 'Voltaje'] }),
      f('valor', 'Valor', 'number'), f('unidad', 'Unidad', 'text'), f('tecnico', 'T\u00e9cnico', 'user')] },
    { id: 'tbl-lub', nombre: 'Plan de lubricaci\u00f3n', tipo: 'tabla', icon: 'repeat', desc: 'Puntos, lubricante, cantidad y frecuencia', columnas: [
      f('punto', 'Punto', 'text'), f('lubricante', 'Lubricante', 'text'), f('cantidad', 'Cantidad', 'text'), f('frec', 'Frecuencia', 'select', { options: ['Semanal', 'Mensual', 'Trimestral', 'Cada 500 h'] })] },
    { id: 'tbl-check', nombre: 'Checklist de inspecci\u00f3n', tipo: 'tabla', icon: 'clipboard', desc: '\u00cdtems a revisar en cada visita con su resultado', columnas: [
      f('item', '\u00cdtem', 'text'), f('criterio', 'Criterio de aceptaci\u00f3n', 'text'), f('resultado', 'Resultado', 'select', { options: ['OK', 'Observaci\u00f3n', 'Falla'] })] }
  ];
  M.bloque = function (id) { return M.BLOQUES.filter(function (b) { return b.id === id; })[0]; };

  /* ---------------- Estructuras (grupos de equipo) ---------------- */
  function sec(nombre, campos) { return { id: M.uid('sec'), tipo: 'campos', nombre: nombre, campos: campos }; }
  function ref(id) { return { id: M.uid('ref'), tipo: 'ref', ref: id }; }
  function tab(nombre, columnas) { return { id: M.uid('tab'), tipo: 'tabla', nombre: nombre, columnas: columnas }; }

  M.GRUPOS = [
    { id: 'g-motor', nombre: 'Motores el\u00e9ctricos', ill: 'motor', tone: 'violet', freq: 30,
      marcas: { 'Siemens': ['1LE1 100L', '1LE1 132M', 'Simotics GP 160'], 'WEG': ['W22 IE3 90L', 'W22 132S', 'W21 112M'], 'ABB': ['M3BP 160', 'M2BAX 100'] },
      nombres: ['Motor banda transportadora', 'Motor molino', 'Motor ventilador extractor', 'Motor agitador', 'Motor reductor l\u00ednea'],
      secciones: [sec('Datos del motor', [f('carcasa', 'Carcasa (frame)', 'text'), f('eficiencia', 'Eficiencia', 'select', { options: ['IE1', 'IE2', 'IE3', 'IE4'] }), f('rpm', 'Velocidad', 'number', { unit: 'rpm' }),
        f('rod_la', 'Rodamiento lado acople', 'text'), f('rod_loa', 'Rodamiento lado opuesto', 'text'), f('aislamiento', 'Clase de aislamiento', 'select', { options: ['B', 'F', 'H'] })]),
        ref('blk-placa'), ref('tbl-comp'), ref('tbl-lect')] },
    { id: 'g-comp', nombre: 'Compresores', ill: 'compresor', tone: 'slate', freq: 60,
      marcas: { 'Atlas Copco': ['GA 30', 'GX 11', 'LE 7'], 'Kaeser': ['SK 25', 'ASD 40'], 'Ingersoll Rand': ['R37i', 'SS3L3'] },
      nombres: ['Compresor de aire principal', 'Compresor de respaldo', 'Compresor l\u00ednea de pintura'],
      secciones: [sec('Datos del compresor', [f('tipo', 'Tipo', 'select', { options: ['Tornillo', 'Pist\u00f3n', 'Scroll'] }), f('presion', 'Presi\u00f3n m\u00e1xima', 'number', { unit: 'psi' }),
        f('caudal', 'Caudal', 'number', { unit: 'CFM' }), f('tanque', 'Tanque', 'number', { unit: 'L' }), f('aceite', 'Aceite', 'text'), f('secador', 'Tiene secador', 'bool')]),
        ref('blk-placa'), ref('tbl-lub'), ref('tbl-comp')] },
    { id: 'g-planta', nombre: 'Plantas el\u00e9ctricas', ill: 'planta', tone: 'amber', freq: 30,
      marcas: { 'Cummins': ['C150D6', 'C275D5'], 'Caterpillar': ['DE110E2', 'GEP165'], 'Perkins': ['1104A-44TG', '1106D-E70'] },
      nombres: ['Planta de emergencia', 'Planta el\u00e9ctrica principal', 'Planta torre de enfriamiento'],
      secciones: [sec('Datos de la planta', [f('kva', 'Capacidad', 'number', { unit: 'kVA' }), f('combustible', 'Combustible', 'select', { options: ['Di\u00e9sel', 'Gas natural'] }),
        f('tanque_l', 'Tanque', 'number', { unit: 'L' }), f('ats', 'Transferencia autom\u00e1tica (ATS)', 'bool'), f('arranques', 'Arranques registrados', 'readonly'), f('consumo', 'Consumo a plena carga', 'calc', { formula: '{kva} * 0.22', unit: 'L/h' })]),
        ref('blk-placa'), ref('tbl-lect'), ref('tbl-check')] },
    { id: 'g-aire', nombre: 'Aires acondicionados', ill: 'aire', tone: 'blue', freq: 90,
      marcas: { 'Carrier': ['XPower 24K', '38KCX'], 'LG': ['Dual Inverter 18K', 'Multi V 5'], 'Daikin': ['FTKC 12', 'VRV IV'] },
      nombres: ['Aire acondicionado consultorio', 'Aire sala de juntas', 'Chiller central', 'Aire habitaci\u00f3n', 'Aire cuarto t\u00e9cnico'],
      secciones: [sec('Datos del equipo de clima', [f('btu', 'Capacidad', 'number', { unit: 'BTU' }), f('refrigerante', 'Refrigerante', 'select', { options: ['R410A', 'R32', 'R22'] }),
        f('tipo_aire', 'Tipo', 'select', { options: ['Mini split', 'Cassette', 'Piso techo', 'Chiller'] }), f('seer', 'SEER', 'number'), f('ficha_url', 'Manual del fabricante', 'url', { w: 3 })]),
        ref('blk-placa'), ref('tbl-check')] },
    { id: 'g-bomba', nombre: 'Bombas', ill: 'bomba', tone: 'green', freq: 60,
      marcas: { 'Grundfos': ['CR 10-6', 'NB 50-160'], 'Pedrollo': ['CPm 620', 'F 50/200'], 'Barnes': ['IP 2x2', 'SE 1-30'] },
      nombres: ['Bomba de agua potable', 'Bomba contra incendio', 'Bomba de riego', 'Bomba piscina'],
      secciones: [sec('Datos de la bomba', [f('tipo_b', 'Tipo', 'select', { options: ['Centr\u00edfuga', 'Sumergible', 'Perif\u00e9rica'] }), f('gpm', 'Caudal', 'number', { unit: 'GPM' }),
        f('altura', 'Altura din\u00e1mica', 'number', { unit: 'm' }), f('succion', 'Di\u00e1metro succi\u00f3n', 'text'), f('sello', 'Sello mec\u00e1nico', 'text')]),
        ref('blk-placa'), ref('tbl-comp')] },
    { id: 'g-monta', nombre: 'Montacargas', ill: 'montacargas', tone: 'rose', freq: 30,
      marcas: { 'Toyota': ['8FGU25', '8FBE18'], 'Hyster': ['H50FT', 'E45XN'], 'Yale': ['GLP050', 'ERP040'] },
      nombres: ['Montacargas bodega', 'Montacargas patio', 'Montacargas el\u00e9ctrico'],
      secciones: [sec('Datos del montacargas', [f('cap_kg', 'Capacidad', 'number', { unit: 'kg' }), f('elev', 'Altura de elevaci\u00f3n', 'number', { unit: 'm' }),
        f('comb_m', 'Energ\u00eda', 'select', { options: ['El\u00e9ctrico', 'GLP', 'Di\u00e9sel'] }), f('llantas', 'Llantas', 'select', { options: ['Neum\u00e1ticas', 'Macizas'] }), f('operador', 'Operador asignado', 'text')]),
        ref('tbl-check'), ref('tbl-comp'), ref('blk-compra')] },
    { id: 'g-serv', nombre: 'Servidores y TI', ill: 'servidor', tone: 'violet', freq: 90,
      marcas: { 'Dell': ['PowerEdge R650', 'PowerEdge T350'], 'HPE': ['ProLiant DL380', 'ProLiant ML110'], 'Lenovo': ['ThinkSystem SR630'] },
      nombres: ['Servidor de aplicaciones', 'Servidor de archivos', 'Servidor de respaldo'],
      secciones: [sec('Hardware', [f('cpu', 'Procesador', 'text', { w: 3 }), f('ram', 'Memoria', 'number', { unit: 'GB' }), f('disco', 'Almacenamiento', 'text'),
        f('so', 'Sistema operativo', 'select', { options: ['Windows Server 2022', 'Ubuntu 24.04', 'VMware ESXi 8'] }), f('ip_addr', 'Direcci\u00f3n IP', 'text'), f('roles', 'Roles', 'multi', { options: ['Base de datos', 'Archivos', 'Backups', 'Dominio', 'Web'] })]),
        ref('blk-compra'), ref('tbl-comp')] },
    { id: 'g-veh', nombre: 'Veh\u00edculos', ill: 'vehiculo', tone: 'amber', freq: 60,
      marcas: { 'Chevrolet': ['NHR', 'NPR Reward'], 'Toyota': ['Hilux', 'Hiace'], 'Renault': ['Kangoo', 'Master'] },
      nombres: ['Camioneta de servicio', 'Furg\u00f3n de reparto', 'Cami\u00f3n liviano'],
      secciones: [sec('Datos del veh\u00edculo', [f('placa', 'Placa', 'text'), f('km', 'Kilometraje', 'number', { unit: 'km' }), f('soat', 'SOAT vence', 'date'),
        f('tecno', 'Tecnomec\u00e1nica vence', 'date'), f('conductor', 'Conductor', 'user')]), ref('tbl-check')] }
  ];
  M.grupo = function (id) { return M.GRUPOS.filter(function (g) { return g.id === id; })[0]; };
  // Secciones "resueltas" (las referencias a la biblioteca se expanden; un cambio en el bloque se ve en todas)
  M.secciones = function (g) {
    return (g ? g.secciones : []).map(function (s) {
      if (s.tipo !== 'ref') { return s; }
      var b = M.bloque(s.ref);
      if (!b) { return null; }
      return b.tipo === 'tabla'
        ? { id: s.id, tipo: 'tabla', nombre: b.nombre, columnas: b.columnas, linked: b.id, icon: b.icon }
        : { id: s.id, tipo: 'campos', nombre: b.nombre, campos: b.campos, linked: b.id, icon: b.icon };
    }).filter(Boolean);
  };

  /* ---------------- Campos de la GRILLA (a medida, para todos los equipos) ---------------- */
  M.GRID_FIELDS = [
    f('contrato', 'Contrato', 'select', { options: ['Mensual', 'Por evento', 'Garant\u00eda', 'Sin contrato'] }),
    f('valor_activo', 'Valor del activo', 'number', { unit: '$' }),
    f('garantia_g', 'Garant\u00eda hasta', 'date')
  ];

  /* ---------------- Generacion de equipos ---------------- */
  var ESTADOS = [['Operativo', 60], ['En observaci\u00f3n', 14], ['En mantenimiento', 16], ['Fuera de servicio', 10]];
  var WG = [['g-motor', 8], ['g-comp', 4], ['g-planta', 4], ['g-aire', 8], ['g-bomba', 5], ['g-monta', 3], ['g-serv', 3], ['g-veh', 3]];
  var WC = [['c0', 4], ['c1', 8], ['c2', 5], ['c3', 7], ['c4', 6], ['c5', 5], ['c6', 3]];
  var ABC = 'ABCDEFGHJKLMNPRSTUVWXYZ0123456789';
  function serial() { var s = ''; for (var i = 0; i < 9; i++) { s += ABC[M.ri(0, ABC.length - 1)]; } return s; }

  function valFor(fl, eq) {
    switch (fl.type) {
      case 'number':
        if (fl.unit === 'V') { return M.pick([220, 440, 460, 208]); }
        if (fl.unit === 'A') { return M.ri(4, 120); }
        if (fl.unit === 'kW') { return M.ri(2, 90); }
        if (fl.unit === 'rpm') { return M.pick([1750, 3500, 1160, 875]); }
        if (fl.unit === '$') { return M.ri(30, 900) * 100000; }
        if (fl.unit === 'BTU') { return M.pick([12000, 18000, 24000, 36000, 60000]); }
        if (fl.unit === 'kVA') { return M.pick([60, 100, 150, 275]); }
        return M.ri(5, 400);
      case 'select': return M.pick(fl.options || ['-']);
      case 'multi': return [M.pick(fl.options), M.pick(fl.options)].filter(function (v, i, a) { return a.indexOf(v) === i; });
      case 'bool': return M.rnd() > 0.4;
      case 'date': return M.iso(M.addDays(M.TODAY, M.ri(-700, 500)));
      case 'lookup': return M.pick(['Distribuciones El\u00e9ctricas del Valle', 'Ferreter\u00eda Industrial Cali', 'Repuestos & Motores S.A.S.', 'Climatizaci\u00f3n Total']);
      case 'url': return 'https://fabricante.example/manual/' + eq.modelo.replace(/\s+/g, '-').toLowerCase();
      case 'readonly': return String(M.ri(40, 900));
      case 'user': return M.pick(M.USERS).nombre;
      case 'file': return M.rnd() > 0.5 ? 'foto-' + eq.codigo.toLowerCase() + '.jpg' : '';
      case 'calc': return '';
      default:
        if (fl.key === 'carcasa') { return M.pick(['90L', '112M', '132S', '160M']); }
        if (fl.key.indexOf('rod') === 0) { return M.pick(['6205-2Z', '6306-ZZ', '6309-C3', '6208-2RS']); }
        if (fl.key === 'cpu') { return M.pick(['Intel Xeon Silver 4314', 'AMD EPYC 7313P', 'Intel Xeon E-2336']); }
        if (fl.key === 'placa') { return M.pick(['KLM', 'GTR', 'HYU', 'WPX']) + M.ri(100, 999); }
        if (fl.key === 'ip_addr') { return '10.0.' + M.ri(0, 20) + '.' + M.ri(2, 250); }
        if (fl.key === 'aceite') { return M.pick(['Roto-Inject Fluid', 'Mobil Rarus 425', 'Shell Corena S4']); }
        if (fl.key === 'factura') { return 'FE-' + M.ri(10000, 99999); }
        return M.pick(['Ver placa', 'Seg\u00fan manual', 'N/A', 'Est\u00e1ndar']);
    }
  }
  var COMP = ['Rodamiento 6205', 'Correa en V A-42', 'Filtro de aire', 'Filtro de aceite', 'Capacitor 45uF', 'Sello mec\u00e1nico', 'Contactor 32A', 'Ventilador', 'Bater\u00eda 12V', 'Sensor de temperatura'];
  function rowsFor(cols, eq) {
    var n = M.ri(2, 5), rows = [];
    for (var i = 0; i < n; i++) {
      var r = {};
      cols.forEach(function (c) {
        if (c.key === 'componente') { r[c.key] = COMP[(i * 3 + eq.n) % COMP.length]; }
        else if (c.key === 'vida') { r[c.key] = M.pick([2000, 4000, 8000, 12000]); }
        else if (c.key === 'uso') { r[c.key] = 0; }
        else if (c.key === 'fecha' || c.key === 'cambio') { r[c.key] = M.iso(M.addDays(M.TODAY, -M.ri(3, 200))); }
        else if (c.key === 'variable') { r[c.key] = M.pick(c.options); }
        else if (c.key === 'valor') { r[c.key] = M.ri(20, 95); }
        else if (c.key === 'unidad') { r[c.key] = M.pick(['\u00b0C', 'mm/s', 'psi', 'A']); }
        else if (c.key === 'item') { r[c.key] = M.pick(['Ruido anormal', 'Fugas', 'Conexiones el\u00e9ctricas', 'Limpieza general', 'Nivel de aceite', 'Frenos', 'Luces']); }
        else if (c.key === 'criterio') { r[c.key] = M.pick(['Sin hallazgos', 'Dentro de rango', 'Ajustado al torque']); }
        else if (c.key === 'resultado') { r[c.key] = M.wpick([['OK', 7], ['Observaci\u00f3n', 2], ['Falla', 1]]); }
        else if (c.key === 'punto') { r[c.key] = M.pick(['Rodamiento motor', 'Cadena', 'C\u00e1rter', 'Cojinete bomba']); }
        else if (c.key === 'lubricante') { r[c.key] = M.pick(['Grasa EP2', 'Aceite ISO 68', 'Aceite ISO 100']); }
        else if (c.key === 'cantidad') { r[c.key] = c.type === 'number' ? M.ri(1, 4) : M.pick(['15 g', '0,5 L', '2 L']); }
        else { r[c.key] = valFor(c, eq); }
      });
      if (r.vida) { r.uso = Math.round(r.vida * (0.15 + M.rnd() * 0.9)); }
      rows.push(r);
    }
    return rows;
  }

  var HTIPOS = [['Preventivo', 6], ['Correctivo', 2], ['Inspecci\u00f3n', 3], ['Calibraci\u00f3n', 1]];
  var HDESC = {
    'Preventivo': ['Cambio de rodamientos y lubricaci\u00f3n general. Se midieron vibraciones dentro de rango.', 'Limpieza de serpentines, revisi\u00f3n de presiones y apriete de borneras.', 'Cambio de filtros y aceite. Prueba de funcionamiento a plena carga.', 'Revisi\u00f3n de correas y alineaci\u00f3n. Se ajust\u00f3 tensi\u00f3n.'],
    'Correctivo': ['Falla por sobrecalentamiento: se reemplaz\u00f3 el capacitor y se verific\u00f3 el consumo.', 'Ruido anormal en rodamiento lado acople: cambio inmediato.', 'No arranca: contactor quemado, se reemplaz\u00f3 y se ajustaron protecciones.'],
    'Inspecci\u00f3n': ['Inspecci\u00f3n visual y termogr\u00e1fica sin hallazgos cr\u00edticos.', 'Checklist mensual completo: 1 observaci\u00f3n menor (limpieza).'],
    'Calibraci\u00f3n': ['Calibraci\u00f3n de man\u00f3metro y sensor de temperatura con certificado.']
  };
  var taskN = 812;

  M.EQUIPOS = [];
  for (var n = 1; n <= 38; n++) {
    var gid = M.wpick(WG), g = M.grupo(gid);
    var cid = M.wpick(WC), cli = M.cliente(cid);
    var marca = M.pick(Object.keys(g.marcas));
    var eq = {
      n: n, id: 'eq' + n, codigo: 'EQ-' + ('000' + n).slice(-4), grupoId: gid, clienteId: cid,
      nombre: M.pick(g.nombres) + ' ' + M.ri(1, 6), marca: marca, modelo: M.pick(g.marcas[marca]), serial: serial(),
      sede: M.pick(cli.sedes), estado: M.wpick(ESTADOS), criticidad: M.wpick([[3, 3], [2, 5], [1, 4]]),
      horometro: M.ri(180, 18500), responsableId: M.wpick([['u1', 3], ['u2', 3], ['u3', 3], ['u5', 1], [null, 2]]),
      instalado: M.addDays(M.TODAY, -M.ri(200, 2400)), valores: {}, tablas: {}, historial: [], planes: [], dyn: {}, marca_color: null
    };
    if (gid === 'g-serv') { eq.responsableId = 'u5'; }
    var ult = M.addDays(M.TODAY, -M.ri(2, 110));
    eq.ultimo = ult;
    eq.proximo = M.addDays(ult, g.freq);
    if (eq.estado === 'Fuera de servicio' && M.rnd() > 0.5) { eq.proximo = null; }
    // valores de la estructura
    M.secciones(g).forEach(function (s) {
      if (s.tipo === 'campos') { s.campos.forEach(function (fl) { eq.valores[fl.key] = valFor(fl, eq); }); }
      else { eq.tablas[s.id] = rowsFor(s.columnas, eq); }
    });
    // campos de grilla
    eq.dyn.contrato = cli.propio ? 'Sin contrato' : M.wpick([['Mensual', 5], ['Por evento', 2], ['Garant\u00eda', 2]]);
    eq.dyn.valor_activo = M.ri(8, 320) * 500000;
    eq.dyn.garantia_g = M.iso(M.addDays(eq.instalado, M.pick([365, 730, 1095])));
    // historial
    var hn = M.ri(3, 8), d = eq.instalado;
    eq.historial.push({ id: M.uid('h'), tipo: 'Instalaci\u00f3n', fecha: d, titulo: 'Instalaci\u00f3n y puesta en marcha', desc: 'Equipo recibido, instalado y probado. Se cre\u00f3 la hoja de vida y la etiqueta QR.', tecnico: 'u4', tarea: null, horas: M.ri(3, 8), costo: 0, estado: 'Cerrada' });
    var span = M.diffDays(ult, eq.instalado);
    for (var k = 1; k <= hn; k++) {
      var tp = k === hn ? 'Preventivo' : M.wpick(HTIPOS);
      var fecha = k === hn ? ult : M.addDays(eq.instalado, Math.round(span * k / hn) - M.ri(0, 12));
      eq.historial.push({ id: M.uid('h'), tipo: tp, fecha: fecha, titulo: tp + ' \u00b7 ' + M.pick(['rutina', 'programado', 'visita']) + (tp === 'Correctivo' ? ' urgente' : ''),
        desc: M.pick(HDESC[tp]), tecnico: M.pick(['u1', 'u2', 'u3', 'u5']), tarea: 'T' + ('0000' + (taskN++)).slice(-5), horas: M.ri(1, 9),
        costo: tp === 'Correctivo' ? M.ri(4, 40) * 50000 : M.ri(2, 12) * 40000, estado: 'Cerrada' });
    }
    if (eq.estado === 'En mantenimiento') {
      eq.historial.push({ id: M.uid('h'), tipo: 'Correctivo', fecha: M.addDays(M.TODAY, -M.ri(0, 3)), titulo: 'Correctivo \u00b7 en curso', desc: 'Atenci\u00f3n en sitio por alarma de temperatura. Pendiente repuesto.', tecnico: eq.responsableId || 'u1', tarea: 'T' + ('0000' + (taskN++)).slice(-5), horas: 2, costo: 0, estado: 'En curso' });
    }
    eq.historial.sort(function (a, b) { return b.fecha - a.fecha; });
    // programaciones
    if (eq.proximo) {
      eq.planes.push({ id: M.uid('p'), nombre: 'Preventivo ' + (g.freq === 30 ? 'mensual' : g.freq === 60 ? 'bimestral' : 'trimestral'), tipo: 'Preventivo', cada: g.freq === 90 ? 3 : g.freq / 30, unidad: 'meses',
        proxima: eq.proximo, anticipa: 3, flujo: 'f1', tablero: M.FLUJOS[0].tablero, modo: eq.responsableId ? 'fijo' : 'coordinador', userId: eq.responsableId, activa: true });
      if (M.rnd() > 0.55) {
        eq.planes.push({ id: M.uid('p'), nombre: 'Inspecci\u00f3n por horas de uso', tipo: 'Inspecci\u00f3n', cada: 250, unidad: 'horas', proxima: M.addDays(M.TODAY, M.ri(2, 40)), anticipa: 1, flujo: 'f3', tablero: M.FLUJOS[2].tablero, modo: 'coordinador', userId: null, activa: true });
      }
    }
    M.EQUIPOS.push(eq);
  }
  M.nextN = 39;

  /* ---------------- Filtros guardados (semilla) ---------------- */
  M.SAVED_SEED = [
    { id: 'sf1', nombre: 'Vencidos de Agrometalicas', autor: 'Carolina Rojas', quick: { cliente: ['Agrometalicas S.A.S.'], proximo: ['Vencido'] }, tree: null },
    { id: 'sf2', nombre: 'Cr\u00edticos fuera de servicio', autor: 'Carolina Rojas', quick: { estado: ['Fuera de servicio'] }, tree: { op: 'and', items: [{ f: 'criticidad', o: 'eq', v: 'Alta' }] } },
    { id: 'sf3', nombre: 'Motores con m\u00e1s de 5.000 h', autor: 'H\u00e9ctor Ram\u00edrez', quick: { grupo: ['Motores el\u00e9ctricos'] }, tree: { op: 'and', items: [{ f: 'horometro', o: 'gt', v: '5000' }] } }
  ];
})();
