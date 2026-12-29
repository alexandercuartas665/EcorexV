/* =====================================================================
   MAQUETA Precios de Transferencia - MOTOR LEGAL (calcula de verdad).
   Fuentes: notas 02-07 y 13 de la Capa 12 del vault. Todo valor legal es
   PARAMETRO del ano (M.PARAMS), nunca codigo fijo.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M;
  var L = M.L = {};

  /* ---------------- Parametros por ano gravable (RF-ADM-04) ---------------- */
  var FEST = {
    2025: ['2025-01-01','2025-01-06','2025-03-24','2025-04-17','2025-04-18','2025-05-01','2025-06-02','2025-06-23','2025-06-30','2025-07-20','2025-08-07','2025-08-18','2025-10-13','2025-11-03','2025-11-17','2025-12-08','2025-12-25'],
    2026: ['2026-01-01','2026-01-12','2026-03-23','2026-04-02','2026-04-03','2026-05-01','2026-05-18','2026-06-08','2026-06-15','2026-06-29','2026-07-20','2026-08-07','2026-08-17','2026-10-12','2026-11-02','2026-11-16','2026-12-08','2026-12-25'],
    2027: ['2027-01-01','2027-01-11','2027-03-22','2027-03-25','2027-03-26','2027-05-01','2027-05-10','2027-05-31','2027-06-07','2027-07-05','2027-07-20','2027-08-07','2027-08-16','2027-10-18','2027-11-01','2027-11-15','2027-12-08','2027-12-25']
  };
  M.PARAMS_DEF = function () { return completar({
    2024: { ag: 2024, estado: 'Aprobado', aprobadoPor: 'Socio Demo', aprobadoEl: '2025-02-04', uvt: 47065, uvtSancion: 49799,
      topePatrimonio: 100000, topeIngresos: 61000, topeTipo: 45000, topeJnc: 10000, topeCbc: 81000000, topeOmision: 80000, sancionMin: 10,
      version1125: 'v13 (Res. 1210 de 2022)', diaInicio: 7, mesVence: 9, cbcDia: 10, jnc: L.JNC.concat(L.JNC_2024),
      fuentes: { uvt: 'Res. DIAN de UVT 2024 [Verificar]', topes: 'ET 260-9; DUR 1.2.2.1.2', plazos: 'D. 2229 de 2023 art. 1.6.1.13.2.28-29', jnc: 'Decretos 1966 y 2095 de 2014 (lista vigente hasta 2024: 37 jurisdicciones) [Verificar]', formato: 'Res. DIAN 1210 de 2022 (formato 1125 v13)' } },
    2025: { ag: 2025, estado: 'Aprobado', aprobadoPor: 'Socio Demo', aprobadoEl: '2026-02-03', uvt: 49799, uvtSancion: 52374,
      topePatrimonio: 100000, topeIngresos: 61000, topeTipo: 45000, topeJnc: 10000, topeCbc: 81000000, topeOmision: 80000, sancionMin: 10,
      version1125: 'v13 (Anexo T6.3, Res. 227/2025)', diaInicio: 7, mesVence: 9, cbcDia: 10,
      fuentes: { uvt: 'Res. DIAN 193 de 2024 [Verificar]', topes: 'ET 260-9; DUR 1.2.2.1.2', plazos: 'D. 2229 de 2023 art. 1.6.1.13.2.28-29', jnc: 'DUR 1.2.2.5.1 (D. 1496/2024)', formato: 'Res. DIAN 227/2025 art. 1.6.4.4' } },
    2026: { ag: 2026, estado: 'Borrador', aprobadoPor: '', aprobadoEl: '', uvt: 52374, uvtSancion: 52374,
      topePatrimonio: 100000, topeIngresos: 61000, topeTipo: 45000, topeJnc: 10000, topeCbc: 81000000, topeOmision: 80000, sancionMin: 10,
      version1125: 'v13 [Verificar si sale v14]', diaInicio: 7, mesVence: 9, cbcDia: 10,
      fuentes: { uvt: 'Res. DIAN de UVT 2026 [Verificar]', topes: 'ET 260-9; DUR 1.2.2.1.2', plazos: 'D. 2229 de 2023 [Verificar decreto de plazos nuevo]', jnc: 'DUR 1.2.2.5.1 (D. 1496/2024)', formato: 'Res. DIAN 227/2025' } }
 
  }); };
  /* Hasta el 2024 regia la lista anterior, con 12 jurisdicciones mas; el Decreto 1496 de 2024 las retiro desde 2025 */
  L.JNC_2024 = ['Antigua y Barbuda', 'Brun\u00e9i', 'Granada', 'Hong Kong', 'Islas Cook', 'Dominica', 'Mauricio', 'Seychelles', 'L\u00edbano', 'San Crist\u00f3bal y Nieves', 'San Vicente y las Granadinas', 'Santa Luc\u00eda'];
  L.saveParams = function () { M.save('params', M.PARAMS); };
  L.param = function (ag) { return M.PARAMS[ag]; };
  L.aprobado = function (ag) { var p = M.PARAMS[ag]; return !!p && p.estado === 'Aprobado'; };

  L.JNC = ['Archipi\u00e9lago de Svalbard','San Pedro y Miquel\u00f3n','Kuwait','Qatar','Samoa Occidental','Isla Queshm','Islas Pitcairn','Islas Salom\u00f3n','Labu\u00e1n','Macao','Bahamas','Bahr\u00e9in','Jordania','Guyana','Angola','Cabo Verde','Islas Marshall','Liberia','Maldivas','Nauru','Trinidad y Tobago','Vanuatu','Yemen','Santa Elena','Om\u00e1n'];
  L.PAISES = ['Estados Unidos','Espa\u00f1a','M\u00e9xico','Chile','Panam\u00e1','Pa\u00edses Bajos','Suiza','Reino Unido','Alemania','Brasil','Per\u00fa','Bahamas','Qatar','Hong Kong','Mauricio','Colombia (zona franca)'];
  L.CDI = ['Espa\u00f1a','M\u00e9xico','Chile','Suiza','Reino Unido','Canad\u00e1','Portugal','Italia','Francia','Jap\u00f3n','Corea','India','Rep\u00fablica Checa'];
  /* Convenios de renta en vigor segun fuentes publicas consultadas el 2026-12-22. La lista es de referencia: [Verificar con asesor] */
  /* E1 (decidido por el usuario): festivos, lista JNC y tarifas de sanci\u00f3n son par\u00e1metros del a\u00f1o con su fuente; los aprueba la socia */
  var TARDEF = { b1Corta: 0.02, b1CortaTope: 313, b1Larga: 0.1, b1LargaTope: 1250, b1LargaTotal: 15000, a1Corta: 0.05, a1CortaTope: 417, a1Larga: 0.2, a1LargaTope: 1667, a1LargaTotal: 20000, b3: 1.3, b3Jnc: 2.6, b3TopeMenor: 1000, b3TopeMayor: 3000, b3TopeJnc: 6000, b5: 4, b5Tope: 20000 };
  L.TARDEF = TARDEF;
  function completar(ps) {
    Object.keys(ps).forEach(function (ag) {
      var p = ps[ag];
      if (!p.festAnio) { p.festAnio = +ag + 1; }
      if (!p.festivos) { p.festivos = (FEST[p.festAnio] || []).slice(); }
      if (!p.jnc) { p.jnc = L.JNC.slice(); }
      if (!p.tarifas) { p.tarifas = JSON.parse(JSON.stringify(TARDEF)); }
      p.fuentes.festivos = p.fuentes.festivos || 'Ley 51 de 1983 y decreto de festivos ' + p.festAnio + ' [Verificar]';
      p.fuentes.tarifas = p.fuentes.tarifas || 'ET 260-11 y ET 639 [Verificar con asesor]';
      p.cambios = p.cambios || [];
      /* Umbrales del semaforo y plazos de los insumos del cliente (RF-RPT-05): valores de ejemplo, los fija la firma */
      if (p.plazoInsumos == null) { p.plazoInsumos = 30; }
      if (p.plazoCorr == null) { p.plazoCorr = 5; }
      if (p.atrasoRojo == null) { p.atrasoRojo = 5; }
      if (p.holguraAmarilla == null) { p.holguraAmarilla = 5; }
      /* Dias que la firma reserva para elaborar y dos reglas que dependen de como lea la norma: se fijan por ano */
      if (p.diasElab == null) { p.diasElab = 40; }
      if (p.jncSoloTopeJnc == null) { p.jncSoloTopeJnc = false; }
      if (p.noReflJncObligan == null) { p.noReflJncObligan = false; }
    });
    return ps;
  }
  M.PARAMS = completar(M.load('params', null) || M.PARAMS_DEF());
  L.isJnc = function (pais, ag) { var p = ag ? L.param(ag) : null; return ((p && p.jnc) || L.JNC).indexOf(pais) >= 0; };
  L.VINC = { 1: 'Subordinada (filial)', 2: 'Sucursal', 3: 'Agencia', 4: 'Establecimiento permanente', 5: 'Otra vinculaci\u00f3n econ\u00f3mica', 6: 'Vinculado en zona franca', 7: 'Operaci\u00f3n con JNC (sin vinculaci\u00f3n)', 8: 'R\u00e9gimen tributario preferencial' };

  /* Catalogo de tipos de operacion del formato 1125 (casilla 61): los 63 conceptos de la tabla 4 del Instructivo.
     Clase: I ingreso (01-29), E egreso (30-58), O otras operaciones (59-60), X informacion adicional (61-63). */
  L.TIPOS = {
    '01': ['Netos por venta de inventarios producidos', 'I'], '02': ['Netos por venta de inventarios no producidos', 'I'], '03': ['Servicios intermedios de la producci\u00f3n - maquila', 'I'],
    '04': ['Servicios administrativos', 'I'], '05': ['Asistencia t\u00e9cnica', 'I'], '06': ['Servicios t\u00e9cnicos', 'I'],
    '07': ['Otros servicios', 'I'], '08': ['Honorarios', 'I'], '09': ['Comisiones', 'I'],
    '10': ['Publicidad', 'I'], '11': ['Seguros y reaseguros', 'I'], '12': ['Ingresos por derivados financieros', 'I'],
    '13': ['Intereses sobre pr\u00e9stamos', 'I'], '14': ['Arrendamientos', 'I'], '15': ['Arrendamientos financieros', 'I'],
    '16': ['Prestaci\u00f3n de otros servicios financieros', 'I'], '17': ['Garant\u00edas', 'I'], '18': ['Enajenaci\u00f3n de acciones (inventario)', 'I'],
    '19': ['Enajenaci\u00f3n de acciones y aportes (activo fijo)', 'I'], '20': ['Venta de cartera', 'I'], '21': ['Venta de activos fijos no depreciables', 'I'],
    '22': ['Venta de activos fijos depreciables, amortizables y agotables', 'I'], '23': ['Venta de intangibles o derechos', 'I'], '24': ['Cesi\u00f3n de intangibles, derechos u obligaciones', 'I'],
    '25': ['Licenciamientos o franquicias', 'I'], '26': ['Regal\u00edas', 'I'], '27': ['Otras inversiones', 'I'],
    '28': ['Otros activos', 'I'], '29': ['Otros ingresos', 'I'], '30': ['Compra neta de inventarios para producci\u00f3n', 'E'],
    '31': ['Compra neta de inventarios para distribuci\u00f3n', 'E'], '32': ['Servicios intermedios de la producci\u00f3n - maquila', 'E'], '33': ['Servicios administrativos', 'E'],
    '34': ['Asistencia t\u00e9cnica', 'E'], '35': ['Servicios t\u00e9cnicos', 'E'], '36': ['Otros servicios', 'E'],
    '37': ['Honorarios', 'E'], '38': ['Comisiones', 'E'], '39': ['Publicidad', 'E'],
    '40': ['Seguros y reaseguros', 'E'], '41': ['Egresos por derivados financieros', 'E'], '42': ['Intereses sobre pr\u00e9stamos', 'E'],
    '43': ['Arrendamientos', 'E'], '44': ['Arrendamientos financieros', 'E'], '45': ['Prestaci\u00f3n de otros servicios financieros', 'E'],
    '46': ['Garant\u00edas', 'E'], '47': ['Compra de acciones (inventario)', 'E'], '48': ['Compra de acciones y aportes (activo fijo)', 'E'],
    '49': ['Compra de cartera', 'E'], '50': ['Compra de activos fijos no depreciables', 'E'], '51': ['Compra de activos fijos depreciables, amortizables y agotables', 'E'],
    '52': ['Compra de intangibles o derechos', 'E'], '53': ['Cesi\u00f3n de intangibles, derechos u obligaciones', 'E'], '54': ['Licenciamientos o franquicias', 'E'],
    '55': ['Regal\u00edas', 'E'], '56': ['Otras inversiones', 'E'], '57': ['Otros activos', 'E'],
    '58': ['Otros egresos', 'E'], '59': ['Aportes en especie o en industria a entidades extranjeras', 'O'], '60': ['Aportes de intangibles a entidades extranjeras', 'O'],
    '61': ['Pr\u00e9stamos no reflejados en resultados', 'X'], '62': ['Reintegros o reembolsos de gastos no reflejados en resultados', 'X'], '63': ['Operaciones a nombre de vinculados no reflejadas en resultados', 'X']
  };
  L.tipoTxt = function (t) { return t + ' ' + (L.TIPOS[t] ? L.TIPOS[t][0] : ''); };
  L.esPrestamo = function (t) { return t === '13' || t === '42'; };
  L.METODOS = { PC: 'Precio comparable no controlado', PR: 'Precio de reventa', CA: 'Costo adicionado', PU: 'Partici\u00f3n de utilidades', TU: 'M\u00e1rgenes transaccionales de utilidad de operaci\u00f3n' };
  L.PLI = { MB: 'Margen bruto sobre ventas', MB2: 'Margen bruto sobre costo de ventas', MO: 'Margen operacional', MCG: 'Margen sobre costos y gastos totales', ROA: 'Rendimiento sobre activos', Otros: 'Otro indicador' };

  /* ---------------- Fechas, dias habiles y vencimientos ---------------- */
  function iso(d) { return M.iso(d); }
  L.festivos = function (y) { var ks = Object.keys(M.PARAMS || {}); for (var i = 0; i < ks.length; i++) { var p = M.PARAMS[ks[i]]; if (p.festAnio === y && p.festivos) { return p.festivos; } } return FEST[y] || []; };
  L.esFestivo = function (d) { return L.festivos(d.getFullYear()).indexOf(iso(d)) >= 0; };
  L.esHabil = function (d) { var w = d.getDay(); return w !== 0 && w !== 6 && !L.esFestivo(d); };
  L.nHabil = function (anio, mes, n) { // n-esimo dia habil del mes (mes 1-12)
    var d = new Date(anio, mes - 1, 1), k = 0;
    while (true) { if (L.esHabil(d)) { k++; if (k === n) { return d; } } d = M.addDays(d, 1); }
  };
  L.habilesEntre = function (a, b) { // dias habiles despues de a hasta b (inclusive)
    var n = 0, d = M.addDays(a, 1);
    while (d <= b) { if (L.esHabil(d)) { n++; } d = M.addDays(d, 1); }
    return n;
  };
  L.sumarHabiles = function (d, n) { var x = new Date(d.getTime()), k = 0; while (k < n) { x = M.addDays(x, 1); if (L.esHabil(x)) { k++; } } return x; };
  L.ultimoDigito = function (nit) { var s = String(nit).replace(/\D/g, ''); return +s.charAt(s.length - 1); };
  /* RN-PT-20: digito 1 -> 7.o dia habil ... digito 0 -> 16.o (D. 2229/2023) */
  L.ordinalPorDigito = function (dig, p) { return (p ? p.diaInicio : 7) + ((dig + 9) % 10); };
  L.vencimiento = function (nit, ag) {
    var p = L.param(ag); var n = L.ordinalPorDigito(L.ultimoDigito(nit), p);
    return { fecha: L.nHabil(ag + 1, p ? p.mesVence : 9, n), ordinal: n, fuente: 'D. 2229/2023 art. 1.6.1.13.2.28 (RN-PT-20)' };
  };
  L.vencimientoCbc = function (ag) { var p = L.param(ag); return { fecha: L.nHabil(ag + 1, 12, p ? p.cbcDia : 10), fuente: 'D. 2229/2023 art. 1.6.1.13.2.29 num. 2 (RN-PT-21)' }; };

  /* ---------------- NIT: digito de verificacion (modulo 11 DIAN, RN-PT-30) ---------------- */
  var PES = [3, 7, 13, 17, 19, 23, 29, 37, 41, 43, 47, 53, 59, 67, 71];
  L.dv = function (nit) {
    var s = String(nit).replace(/\D/g, ''), sum = 0;
    for (var i = 0; i < s.length; i++) { sum += (+s.charAt(s.length - 1 - i)) * PES[i]; }
    var r = sum % 11; return r > 1 ? 11 - r : r;
  };
  L.nitFmt = function (nit) { var s = String(nit).replace(/\D/g, ''); return s.replace(/\B(?=(\d{3})+(?!\d))/g, '.') + '-' + L.dv(s); };
  L.nitValido = function (nit, dv) { var s = String(nit).replace(/\D/g, ''); return s.length >= 6 && String(L.dv(s)) === String(dv); };

  /* ---------------- Sujecion (nota 02, RN-PT-10 a 18) ---------------- */
  L.uvt = function (pesos, ag) { var p = L.param(ag); return p ? pesos / p.uvt : 0; };
  L.pesos = function (uvt, ag) { var p = L.param(ag); return p ? uvt * p.uvt : 0; };
  L.montoBase = function (op) { return L.esPrestamo(op.tipo) ? (op.principal || 0) : (op.monto || 0); }; // RN-PT-12
  /* Reglas del ano que usa un encargo. Uno ya activado conserva la regla con la que se activo (reglasPt);
     los activados antes de que existiera la opcion quedaron con la regla de siempre. Un borrador toma la del ano. */
  L.reglasDe = function (enc, p) { var r = enc.reglasPt || (enc.borrador ? null : { solo: false, obl: false }); return { solo: r ? !!r.solo : !!(p && p.jncSoloTopeJnc), obl: r ? !!r.obl : !!(p && p.noReflJncObligan) }; };
  L.sujecion = function (enc) {
    var ag = enc.ag, p = L.param(ag), out = { ag: ag, reglas: [], tipos: [], obligaciones: {} };
    if (!p) { out.error = 'No hay par\u00e1metros para el AG ' + ag; return out; }
    var vincs = enc.vinculados || [], ops = (enc.operaciones || []).filter(function (o) { return L.TIPOS[o.tipo] && L.TIPOS[o.tipo][1] !== 'X'; });
    var hayVinc = ops.length > 0;
    var jncOps = ops.filter(function (o) { var v = vincs.filter(function (x) { return x.id === o.vinculadoId; })[0]; return v && L.isJnc(v.pais, ag); });
    var patU = L.uvt(enc.patrimonio || 0, ag), ingU = L.uvt(enc.ingresos || 0, ag);
    var porTamano = patU >= p.topePatrimonio || ingU >= p.topeIngresos;
    /* Tipos 61 a 63 (no pasan por resultados) con jurisdiccion no cooperante: obligan a declarar solo si la firma lo fijo asi */
    var rg = L.reglasDe(enc, p), xJnc = (enc.operaciones || []).filter(function (o) { var v = vincs.filter(function (x) { return x.id === o.vinculadoId; })[0]; return L.TIPOS[o.tipo] && L.TIPOS[o.tipo][1] === 'X' && v && L.isJnc(v.pais, ag); });
    var porX = rg.obl && xJnc.length > 0, soloJnc = !porTamano && (jncOps.length > 0 || porX);
    var di = (porTamano && hayVinc) || jncOps.length > 0 || porX;
    out.reglasPt = rg; out.soloJnc = soloJnc;
    out.reglas.push({ id: 'RN-PT-10', txt: 'Patrimonio ' + M.num(patU) + ' UVT (tope ' + M.num(p.topePatrimonio) + ') / ingresos ' + M.num(ingU) + ' UVT (tope ' + M.num(p.topeIngresos) + ')' + (jncOps.length ? ' / ' + jncOps.length + ' operaci\u00f3n(es) con JNC' : '') + (porX ? ' / ' + xJnc.length + ' operaci\u00f3n(es) tipo 61 a 63 con JNC, que este a\u00f1o obligan a declarar' : ''), ok: di, fuente: 'ET 260-9; ET 260-7' });
    out.obligaciones.DI = { aplica: di, motivo: di ? (porTamano ? 'Supera tope de patrimonio o ingresos y tiene operaciones con vinculados' : 'Operaciones con jurisdicci\u00f3n no cooperante') : 'No supera topes ni opera con JNC', fuente: 'ET 260-9' };
    // por tipo de operacion
    var map = {};
    ops.forEach(function (o) {
      var k = o.tipo; if (!map[k]) { map[k] = { tipo: k, total: 0, jnc: 0, n: 0 }; }
      var v = vincs.filter(function (x) { return x.id === o.vinculadoId; })[0];
      var b = L.montoBase(o); map[k].total += b; map[k].n++; if (v && L.isJnc(v.pais, ag)) { map[k].jnc += b; }
      if (L.esPrestamo(o.tipo) && !(o.principal > 0)) { map[k].sinPrincipal = (map[k].sinPrincipal || 0) + 1; }
    });
    var ilTipos = [], incompletos = [];
    Object.keys(map).sort().forEach(function (k) {
      var t = map[k], tu = L.uvt(t.total, ag), ju = L.uvt(t.jnc, ag);
      /* Quien declara solo por jurisdicciones no cooperantes: los dos topes, o solo el de la parte con esas jurisdicciones (regla del ano) */
      var soloJ = rg.solo && soloJnc;
      t.uvt = tu; t.jncUvt = ju; t.documenta = di && ((!soloJ && tu > p.topeTipo) || ju > p.topeJnc);
      t.motivo = tu > p.topeTipo && !soloJ ? 'Acumulado ' + M.num(tu) + ' UVT > ' + M.num(p.topeTipo) : ju > p.topeJnc ? 'Parte JNC ' + M.num(ju) + ' UVT > ' + M.num(p.topeJnc) : soloJ && tu > p.topeTipo ? 'Declara solo por jurisdicciones no cooperantes: este a\u00f1o la firma aplica \u00fanicamente el tope de ' + M.num(p.topeJnc) + ' UVT' : 'Bajo topes: se declara sin documentar';
      /* RN-PT-12: un prestamo sin principal no permite concluir; no es lo mismo que un prestamo pequeno */
      t.incompleta = !t.documenta && t.sinPrincipal > 0;
      if (t.incompleta) { t.motivo = 'Falta el principal de ' + t.sinPrincipal + ' pr\u00e9stamo(s): con ese dato en blanco no se puede concluir (RN-PT-12)'; incompletos.push(k); }
      if (t.documenta) { ilTipos.push(k); }
      out.tipos.push(t);
    });
    out.incompleta = incompletos;
    out.obligaciones.IL = { aplica: ilTipos.length > 0, tipos: ilTipos, incompleta: incompletos.length > 0, motivo: incompletos.length && !ilTipos.length ? 'Sin concluir: falta el principal del pr\u00e9stamo (tipo ' + incompletos.join(', ') + ')' : ilTipos.length ? ilTipos.length + ' tipo(s) superan el tope: ' + ilTipos.join(', ') : 'Ning\u00fan tipo supera 45.000 UVT ni 10.000 UVT JNC', fuente: 'DUR 1.2.2.1.2 par. 2 (RN-PT-11, 12)' };
    var im = ilTipos.length > 0 && !!enc.grupoMultinacional;
    out.obligaciones.IM = { aplica: im, motivo: im ? 'Obligado a IL y pertenece a grupo multinacional' : (enc.grupoMultinacional ? 'No est\u00e1 obligado a IL' : 'No pertenece a grupo multinacional'), fuente: 'DUR 1.2.2.1.2 par. 4 (RN-PT-14)' };
    var cbcPres = !!enc.grupoMultinacional && !!enc.matrizColombiana && L.uvt(enc.ingresosConsolidados || 0, ag) >= p.topeCbc;
    out.obligaciones.CBC = { aplica: !!enc.grupoMultinacional, modo: cbcPres ? 'Presenta' : 'Notifica', motivo: !enc.grupoMultinacional ? 'No pertenece a grupo multinacional' : cbcPres ? 'Matriz colombiana con ingresos consolidados >= 81.000.000 UVT: presenta el informe' : 'Integrante de grupo: notifica qui\u00e9n presenta (F120 casillas 37-44)', fuente: 'DUR 1.2.2.2.3.3-4; Res. 227 art. 1.6.4.5 (RN-PT-15)' };
    return out;
  };

  /* ---------------- Rango intercuartil literal del DUR 1.2.2.2.4.5 (RN-PT-67) ---------------- */
  L.rango = function (vals) {
    var v = vals.slice().map(Number).filter(function (x) { return !isNaN(x); }).sort(function (a, b) { return a - b; });
    var n = v.length; if (n < 2) { return null; }
    function at(pos) { var i = Math.floor(pos), f = pos - i; if (i >= n) { return v[n - 1]; } return f ? v[i - 1] + f * (v[i] - v[i - 1]) : v[i - 1]; }
    var m = (n + 1) / 2, p25 = (m + 1) / 2, p75 = (m - 1) + p25;
    return { n: n, ordenados: v, posMed: m, posQ1: p25, posQ3: p75, min: v[0], q1: at(p25), med: at(m), q3: at(p75), max: v[n - 1],
      pasos: [
        'Ordenar ' + n + ' valores de menor a mayor y numerarlos 1 a ' + n + '.',
        'Posici\u00f3n de la mediana m = (' + n + ' + 1) / 2 = ' + M.num(m, 2) + ' -> ' + M.num(at(m), 2),
        'Percentil 25: (m + 1) / 2 = ' + M.num(p25, 2) + ' -> ' + M.num(at(p25), 2),
        'Percentil 75: (m - 1) + p25 = ' + M.num(p75, 2) + ' -> ' + M.num(at(p75), 2),
        'Si la posici\u00f3n tiene decimales: valor del entero + decimales x (siguiente - valor del entero).'
      ] };
  };
  /* El ajuste a la mediana (RN-PT-68 y 69) se propone por indicador y lo confirma una persona: decl.js (M.ajusteDe). */

  /* ---------------- Sanciones (nota 07, calculadora de exposicion) ---------------- */
  L.CONDUCTAS = {
    'B1': { obl: 'DI', txt: 'Declaraci\u00f3n informativa extempor\u00e1nea', fuente: 'ET 260-11 lit. B num. 1' },
    'A1': { obl: 'IL', txt: 'Documentaci\u00f3n extempor\u00e1nea (por cada informe)', fuente: 'ET 260-11 lit. A num. 1' },
    'B3': { obl: 'DI', txt: 'Omisi\u00f3n de operaciones en la DI', fuente: 'ET 260-11 lit. B num. 3 y 4' },
    'B5': { obl: 'DI', txt: 'No presentar la DI', fuente: 'ET 260-11 lit. B num. 5' }
  };
  /* Lo que la calculadora NO cubre: se dice en pantalla (nota 07) */
  L.SANC_FUERA = 'No calcula las inconsistencias (A2 y B2), la omisi\u00f3n en la documentaci\u00f3n (A4 y A5), el no presentar la documentaci\u00f3n ni el 30 % adicional cuando la DIAN liquida lo que no se autoliquid\u00f3. El informe local y el maestro se sancionan cada uno por separado.';
  /* Reducciones: cada una solo en la conducta que la norma cubre, y nunca se combinan */
  L.RED = {
    '640-50': { f: 0.5, corto: 'Art. 640: se paga el 50 %', txt: 'ET 640: se paga el 50 % si en los 2 a\u00f1os anteriores no se cometi\u00f3 la misma conducta y la DIAN no ha notificado pliego de cargos, requerimiento ni emplazamiento.' },
    '640-75': { f: 0.75, corto: 'Art. 640: se paga el 75 %', txt: 'ET 640: se paga el 75 % si en el a\u00f1o anterior no se cometi\u00f3 la misma conducta y la DIAN no ha notificado pliego de cargos, requerimiento ni emplazamiento.' },
    'B6': { f: 0.5, solo: ['B3'], corto: '260-11 B6: se paga el 50 %', txt: 'ET 260-11 lit. B num. 6: se paga el 50 % si la omisi\u00f3n se corrige antes del pliego de cargos o del requerimiento especial.' }
  };
  L.redOpciones = function (conducta) { return Object.keys(L.RED).filter(function (k) { var r = L.RED[k]; return !r.solo || r.solo.indexOf(conducta) >= 0; }); };
  L.sancion = function (o) { // {conducta, base, baseJnc, vence, presenta, opsTotal, ag, red}
    var p = L.param(o.ag) || L.param(2025), U = p.uvtSancion, res = { pasos: [] }, s = 0, topeTxt = '', tf = p.tarifas || TARDEF;
    var red = o.red || (o.reduccion === true ? '640-50' : ''); if (red && L.redOpciones(o.conducta).indexOf(red) < 0) { red = ''; }
    if (o.conducta === 'B1' || o.conducta === 'A1') {
      var dh = L.habilesEntre(o.vence, o.presenta), corto = dh <= 5;
      var t = o.conducta === 'B1' ? (corto ? [tf.b1Corta / 100, tf.b1CortaTope] : [tf.b1Larga / 100, tf.b1LargaTope, tf.b1LargaTotal]) : (corto ? [tf.a1Corta / 100, tf.a1CortaTope] : [tf.a1Larga / 100, tf.a1LargaTope, tf.a1LargaTotal]);
      res.pasos.push('Retardo: ' + dh + ' d\u00edas h\u00e1biles (' + (corto ? 'dentro de 5' : 'm\u00e1s de 5') + ').');
      if (corto) { s = Math.min(o.base * t[0], t[1] * U); topeTxt = s === t[1] * U ? 'tope ' + M.num(t[1]) + ' UVT' : 'sin tope'; res.pasos.push('Tarifa ' + M.num(t[0] * 100, 2) + ' % sobre ' + M.money(o.base) + '; tope ' + M.num(t[1]) + ' UVT.'); }
      else {
        var meses = 0, d = new Date(o.vence.getTime()); while (d < o.presenta) { meses++; d = new Date(o.vence.getFullYear(), o.vence.getMonth() + meses, o.vence.getDate()); }
        var bruto = o.base * t[0] * meses, porMes = t[1] * U * meses, total = t[2] * U;
        s = Math.min(bruto, porMes, total); topeTxt = s === bruto ? 'sin tope' : s === porMes ? 'tope mensual ' + M.num(t[1]) + ' UVT x ' + meses : 'tope total ' + M.num(t[2]) + ' UVT';
        res.pasos.push(meses + ' mes(es) o fracci\u00f3n x ' + M.num(t[0] * 100, 1) + ' % sobre ' + M.money(o.base) + ' = ' + M.money(bruto) + '.');
      }
    } else if (o.conducta === 'B3') {
      var bn = o.base || 0, bj = o.baseJnc || 0;
      if (!(bn + bj > 0)) { res.sinBase = true; res.pasos.push('Escriba el valor de las operaciones omitidas: la sanci\u00f3n se calcula sobre lo omitido, no sobre un porcentaje supuesto.'); }
      else {
        var top = L.uvt(o.opsTotal, o.ag) < p.topeOmision ? tf.b3TopeMenor : tf.b3TopeMayor, sn = Math.min(bn * tf.b3 / 100, top * U), sj = Math.min(bj * tf.b3Jnc / 100, tf.b3TopeJnc * U), ts = [];
        if (bn > 0) { res.pasos.push('Omitido sin jurisdicci\u00f3n no cooperante: ' + M.num(tf.b3, 1) + ' % de ' + M.money(bn) + ' = ' + M.money(bn * tf.b3 / 100) + '; tope ' + M.num(top) + ' UVT (num. 3).'); if (sn === top * U) { ts.push('tope ' + M.num(top) + ' UVT'); } }
        if (bj > 0) { res.pasos.push('Omitido con jurisdicci\u00f3n no cooperante: ' + M.num(tf.b3Jnc, 1) + ' % de ' + M.money(bj) + ' = ' + M.money(bj * tf.b3Jnc / 100) + '; tope ' + M.num(tf.b3TopeJnc) + ' UVT (num. 4).'); if (sj === tf.b3TopeJnc * U) { ts.push('tope ' + M.num(tf.b3TopeJnc) + ' UVT'); } }
        s = sn + sj; topeTxt = ts.length ? ts.join(' y ') : 'sin tope';
      }
    } else if (o.conducta === 'B5') {
      s = Math.min(o.base * tf.b5 / 100, tf.b5Tope * U); topeTxt = s === tf.b5Tope * U ? 'tope ' + M.num(tf.b5Tope) + ' UVT' : 'sin tope';
      res.pasos.push('Tras emplazamiento: ' + M.num(tf.b5, 1) + ' % de las operaciones ' + M.money(o.base) + '; tope ' + M.num(tf.b5Tope) + ' UVT.');
    }
    res.plena = s;
    if (red && !res.sinBase) { s = s * L.RED[red].f; res.pasos.push(L.RED[red].txt + ' Queda en ' + M.money(Math.round(s)) + ' [Verificar con asesor].'); }
    /* El minimo va al final: el art. 639 lo fija tambien para las sanciones reducidas */
    var min = p.sancionMin * U; if (!res.sinBase && s < min) { res.pasos.push('Se aplica la sanci\u00f3n m\u00ednima de ' + p.sancionMin + ' UVT = ' + M.money(min) + ' (ET 639: rige tambi\u00e9n para las sanciones reducidas).'); s = min; topeTxt = 'm\u00ednimo ' + p.sancionMin + ' UVT'; }
    res.valor = res.sinBase ? 0 : Math.round(s / 1000) * 1000; res.tope = topeTxt || 'sin tope'; res.uvt = U; res.red = red; res.fuente = (L.CONDUCTAS[o.conducta] || {}).fuente;
    res.pasos.push('Tarifas y topes de Par\u00e1metros del AG ' + p.ag + ' (' + p.estado + '; ' + p.fuentes.tarifas + ').');
    res.pasos.push('UVT de la sanci\u00f3n: ' + M.money(U) + ' [Verificar con asesor].');
    return res;
  };

  /* ---------------- Validaciones de la matriz (V1-V3, R1125, RN-PT-51) ---------------- */
  L.validarMatriz = function (enc) {
    var out = [], vincs = enc.vinculados || [], seen = {};
    (enc.operaciones || []).forEach(function (o, i) {
      var fila = 'F' + (i + 2), v = vincs.filter(function (x) { return x.id === o.vinculadoId; })[0];
      if (!L.TIPOS[o.tipo]) { out.push({ sev: 'A', cod: 'V1', celda: 'B' + (i + 2), txt: 'Tipo de operaci\u00f3n inv\u00e1lido (' + o.tipo + ').' }); }
      if (!v) { out.push({ sev: 'A', cod: 'V1', celda: 'C' + (i + 2), txt: 'Vinculado inexistente.' }); }
      else if (!v.taxId) { out.push({ sev: 'A', cod: 'RN-PT-31', celda: 'C' + (i + 2), txt: 'Vinculado ' + v.nombre + ' sin Tax ID.' }); }
      if (!(o.monto > 0)) { out.push({ sev: 'A', cod: 'V1', celda: 'D' + (i + 2), txt: 'Monto debe ser mayor que cero.' }); }
      var key = o.vinculadoId + '|' + o.tipo; if (seen[key]) { out.push({ sev: 'B', cod: 'V1', celda: fila, txt: 'Duplicado vinculado + tipo.' }); } seen[key] = 1;
      if (L.esPrestamo(o.tipo)) {
        if (!o.principal) { out.push({ sev: 'A', cod: 'R1125-05', celda: 'E' + (i + 2), txt: 'Pr\u00e9stamo sin principal (casilla 67).' }); }
        if (o.tasa != null && (o.tasa > 100 || o.tasa < 0.001)) { out.push({ sev: 'B', cod: 'RN-PT-51', celda: 'F' + (i + 2), txt: 'Tasa ' + o.tasa + ' %: posible error de escala x1.000.' }); }
      }
      if (o.metodo === 'PC' && o.pli) { out.push({ sev: 'A', cod: 'R1125-06', celda: 'G' + (i + 2), txt: 'Con PC el indicador (PLI) debe quedar vac\u00edo.' }); }
      if (o.metodo && o.metodo !== 'PC' && o.metodo !== 'PU' && !o.pli) { out.push({ sev: 'A', cod: 'R1125-07', celda: 'G' + (i + 2), txt: 'Con ' + o.metodo + ' falta el indicador (PLI).' }); }
    });
    // V2: totales vs EEFF
    var compras = (enc.operaciones || []).filter(function (o) { return L.TIPOS[o.tipo] && L.TIPOS[o.tipo][1] === 'E'; }).reduce(function (a, o) { return a + (o.monto || 0); }, 0);
    if (enc.eeff && enc.eeff.egresosVinc && Math.abs(compras - enc.eeff.egresosVinc) > enc.eeff.egresosVinc * 0.01) {
      out.push({ sev: 'B', cod: 'V2', celda: 'Total egresos', txt: 'Egresos con vinculados de la matriz (' + M.money(compras) + ') difieren de los EEFF (' + M.money(enc.eeff.egresosVinc) + ').' });
    }
    // V3: matriz contra lo declarado en los formularios (RN-PT-49)
    var f2 = enc.forms && enc.forms.F1 && enc.forms.F1.datos;
    if (f2 && f2.nVinc && +f2.nVinc !== vincs.length) { out.push({ sev: 'B', cod: 'V3', celda: 'F1 2.12 n\u00famero de vinculados', txt: 'El F1 declara ' + f2.nVinc + ' vinculado(s) y la matriz tiene ' + vincs.length + '.' }); }
    if (f2 && f2.nOps && +f2.nOps !== (enc.operaciones || []).length) { out.push({ sev: 'B', cod: 'V3', celda: 'F1 2.12 n\u00famero de operaciones', txt: 'El F1 declara ' + f2.nOps + ' operaci\u00f3n(es) y la matriz tiene ' + (enc.operaciones || []).length + '.' }); }
    return out;
  };

  /* ---------------- Semaforo (nota 13 sec. 9, RN-PT-92) ---------------- */
  /* Semaforo del encargo (nota 13, seccion 9; RF-RPT-05).
     ROJO: holgura negativa, hallazgo A sin resolver o un pendiente del cliente con mas dias de atraso que el umbral.
     AMARILLO: holgura bajo el umbral, hallazgo B sin resolver (agregado de la maqueta) o algun pendiente vencido. */
  L.semaforo = function (enc) {
    var v = enc.vence ? M.diffDays(enc.vence, M.TODAY) : 999, rest = enc.diasRestantes == null ? 20 : enc.diasRestantes;
    var holgura = v - rest, sinRes = function (x) { return x.estado === 'Abierto' || x.estado === 'Parcial'; }, hallA = (enc.hallazgos || []).some(function (x) { return x.sev === 'A' && sinRes(x); });
    var hallB = (enc.hallazgos || []).some(function (x) { return x.sev === 'B' && sinRes(x); });
    if (enc.etapa === 'Presentado') { return { c: 'verde', txt: 'Presentado' }; }
    var U = M.semUmbral ? M.semUmbral(enc.ag) : { atraso: 5, amarilla: 5 };
    var venc = (M.pendCliente ? M.pendCliente(enc) : []).filter(function (x) { return x.atraso > 0; }), mx = venc.reduce(function (a, x) { return Math.max(a, x.atraso); }, 0);
    var graves = venc.filter(function (x) { return x.atraso > U.atraso; }), rojo = [], am = [];
    if (hallA) { rojo.push('Hallazgo A abierto'); }
    if (holgura < 0) { rojo.push('Holgura negativa (' + holgura + ' d)'); }
    if (graves.length) { rojo.push(graves.length + (graves.length === 1 ? ' pendiente del cliente' : ' pendientes del cliente') + ' con m\u00e1s de ' + U.atraso + ' d\u00edas de atraso (' + mx + ' d)'); }
    if (rojo.length) { return { c: 'rojo', txt: rojo.join(' \u00b7 '), venc: venc.length }; }
    if (hallB) { am.push('Hallazgo B abierto'); }
    if (holgura < U.amarilla) { am.push('Holgura de ' + holgura + ' d'); }
    if (venc.length) { am.push(venc.length + (venc.length === 1 ? ' pendiente del cliente vencido' : ' pendientes del cliente vencidos') + ' (' + mx + ' d de atraso)'); }
    if (am.length) { return { c: 'amarillo', txt: am.join(' \u00b7 '), venc: venc.length }; }
    return { c: 'verde', txt: 'Holgura de ' + holgura + ' d', venc: 0 };
  };
  L.semHtml = function (s) { var t = { rojo: 't-rose', amarillo: 't-amber', verde: 't-green' }[s.c]; return '<span class="pill ' + t + '" title="' + M.h(s.txt) + '"><i class="d"></i>' + s.c.charAt(0).toUpperCase() + s.c.slice(1) + '</span>'; };
})();
