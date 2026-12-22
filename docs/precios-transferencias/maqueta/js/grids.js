/* =====================================================================
   MAQUETA Precios de Transferencia - configuracion de las 3 grillas
   (Encargos, Clientes, Programador) sobre el motor M.makeGrid.
   ===================================================================== */
(function () {
  'use strict';
  var M = window.M, L = M.L, h = M.h, I = M.I;

  M.oblHtml = function (e) {
    return '<span class="obl">' + ['DI', 'IL', 'IM', 'CBC'].map(function (k) {
      var on = e.alcance[k], st = e.oblEstado[k] && e.oblEstado[k].estado;
      return '<span class="' + (st === 'Presentada' || st === 'Notificada' ? 'ok' : on ? 'on' : '') + '" title="' + M.OBL_TXT[k] + ': ' + (on ? (M.oblEst ? M.oblEst(e, k) : st) : 'No aplica') + '">' + M.OBL_CORTO[k] + '</span>';
    }).join('') + '</span>';
  };
  M.barHtml = function (p) { return '<span class="bar-p"><i><b style="width:' + p + '%"></b></i><em>' + p + '%</em></span>'; };
  M.etapaPill = function (et) {
    var t = { 'Por iniciar': 't-slate', 'Insumos del cliente': 't-amber', 'Validaci\u00f3n (C-ARR)': 't-violet', 'An\u00e1lisis': 't-blue', 'Documento y QA': 't-blue', 'Aprobaci\u00f3n (C-EMI)': 't-violet', 'Presentado': 't-green' }[et] || 't-slate';
    return '<span class="pill ' + t + '"><i class="d"></i>' + h(et) + '</span>';
  };
  function cli(e) { return M.cliente(e.clienteId); }
  function opsTotal(e) { return (e.operaciones || []).reduce(function (a, o) { return a + (o.monto || 0); }, 0); }
  M.opsTotal = opsTotal;
  /* Base de sancion: en los prestamos (tipos 13 y 42) cuenta el principal y no los intereses (ET 260-11 par. 2) */
  M.opsBase = function (e, soloTipos) { return (e.operaciones || []).filter(function (o) { return M.L.TIPOS[o.tipo] && M.L.TIPOS[o.tipo][1] !== 'X' && (!soloTipos || soloTipos.indexOf(o.tipo) >= 0); }).reduce(function (a, o) { return a + M.L.montoBase(o); }, 0); };
  function hasJnc(e) { return (e.vinculados || []).some(function (v) { return L.isJnc(v.pais, e.ag); }); }
  function bucket(d) { if (!d) { return 'Sin fecha'; } var n = M.diffDays(d, M.TODAY); return n < 0 ? 'Vencido' : n <= 30 ? 'Pr\u00f3ximos 30 d\u00edas' : n <= 60 ? '31 a 60 d\u00edas' : 'M\u00e1s adelante'; }
  var BUCKETS = ['Vencido', 'Pr\u00f3ximos 30 d\u00edas', '31 a 60 d\u00edas', 'M\u00e1s adelante', 'Sin fecha'];

  /* ---------------- Encargos ---------------- */
  M.makeGrid({
    key: 'enc', P: 'e-', noun: ['encargo', 'encargos'], open: 'openEnc', file: 'encargos-precios-transferencia', defaultField: 'etapa',
    data: function () { return M.encVisibles(); },
    pinned: ['cliente', 'etapa', 'semaforo', 'vence'], hidden: ['patrimonio', 'ingresos', 'socio', 'vinculados', 'modalidad'],
    sorts: [{ k: 'vence', d: 1 }], groups: [], frozen: 2,
    groupable: ['cliente', 'etapa', 'semaforo', 'vence', 'gerente', 'modalidad', 'jnc', 'ag'],
    saved: [
      { id: 'sv-1', nombre: 'Rojos y amarillos', autor: 'Sof\u00eda Socia', tree: { op: 'or', items: [{ f: 'semaforo', o: 'eq', v: 'Rojo' }, { f: 'semaforo', o: 'eq', v: 'Amarillo' }] } },
      { id: 'sv-2', nombre: 'Con JNC y obligados a IL', autor: 'Laura Metodolog\u00eda', tree: { op: 'and', items: [{ f: 'jnc', o: 'eq', v: 'S\u00ed' }, { f: 'obligaciones', o: 'has', v: 'IL' }] } }
    ],
    kpis: [
      { k: 'all', l: 'Encargos', f: function () { return true; } },
      { k: 'act', l: 'Activos', dot: '#2563EB', f: function (e) { return e.etapa !== 'Presentado'; } },
      { k: 'v30', l: 'Vencen en 30 d\u00edas', dot: '#C77A06', f: function (e) { var n = M.diffDays(e.vence, M.TODAY); return e.etapa !== 'Presentado' && n >= 0 && n <= 30; } },
      { k: 'venc', l: 'Vencidos sin presentar', dot: '#E11D48', f: function (e) { return e.etapa !== 'Presentado' && M.diffDays(e.vence, M.TODAY) < 0; } },
      { k: 'jnc', l: 'Con JNC', dot: '#7C3AED', f: hasJnc },
      { k: 'rojo', l: 'Sem\u00e1foro rojo', dot: '#E11D48', f: function (e) { return e.sem.c === 'rojo'; } }
    ],
    kpiExtra: function (base) { var t = base.reduce(function (a, e) { return a + opsTotal(e); }, 0); return '<div class="kpi accent" title="Suma de operaciones con vinculados de los encargos visibles"><span class="l">' + I('dollar', 11) + ' Operaciones con vinculados</span><span class="v">' + M.money(t) + '</span></div>'; },
    groupSummary: function (list) { var r = list.filter(function (e) { return e.sem.c === 'rojo'; }).length; return '<span class="grp-meta">' + M.money(list.reduce(function (a, e) { return a + opsTotal(e); }, 0)) + (r ? ' \u00b7 ' + r + ' en rojo' : '') + '</span>'; },
    grand: function (r) { return ' \u00b7 ' + r.filter(function (e) { return e.etapa === 'Presentado'; }).length + ' presentados \u00b7 operaciones ' + M.money(r.reduce(function (a, e) { return a + opsTotal(e); }, 0)); },
    ctxItems: function (id) { return '<button class="dd-item" data-act="openEnc" data-id="' + id + '">' + I('eye') + 'Abrir encargo</button><button class="dd-item" data-act="openEnc" data-id="' + id + '" data-tab="matriz">' + I('sheet') + 'Matriz de operaciones</button><button class="dd-item" data-act="openEnc" data-id="' + id + '" data-tab="sanciones">' + I('scale') + 'Calcular exposici\u00f3n</button>'; },
    card: function (e) {
      var c = cli(e);
      return '<div class="card" data-act="openEnc" data-id="' + e.id + '" style="cursor:pointer;border:1px solid var(--line-2);border-radius:16px;padding:14px;background:var(--surface)">' +
        '<div style="display:flex;gap:8px;align-items:center"><span class="code">' + e.codigo + '</span><span style="flex:1"></span>' + L.semHtml(e.sem) + '</div>' +
        '<div style="font-weight:800;margin:8px 0 2px"><i style="display:inline-block;width:8px;height:8px;border-radius:50%;background:' + c.color + ';margin-right:6px"></i>' + h(c.nombre) + '</div>' +
        '<div class="muted" style="font-size:12px">NIT ' + L.nitFmt(c.nit) + ' \u00b7 AG ' + e.ag + '</div>' +
        '<div style="display:flex;gap:6px;align-items:center;margin:10px 0">' + M.oblHtml(e) + '<span style="flex:1"></span>' + (M.dueEnc ? M.dueEnc(e) : M.dueHtml(e.vence)) + '</div>' +
        '<div style="display:flex;gap:8px;align-items:center">' + M.estadoPill(e) + '<span style="flex:1"></span>' + M.barHtml(e.avance) + '</div></div>';
    },
    cols: function () {
      return [
        { k: 'codigo', l: 'Encargo', t: 'text', get: function (e) { return e.codigo; }, cell: function (e) { return '<span class="code">' + e.codigo + '</span>'; } },
        { k: 'cliente', l: 'Cliente', t: 'text', get: function (e) { return cli(e).nombre; }, cell: function (e) { var c = cli(e); return '<span style="display:inline-flex;align-items:center;gap:7px"><i style="width:8px;height:8px;border-radius:50%;background:' + c.color + '"></i><b>' + h(c.nombre) + '</b>' + (e.tenant !== 'firma' ? ' <span class="tag-dyn" style="background:var(--ink);color:var(--surface)">PROPIO</span>' : '') + (hasJnc(e) ? '<span class="flag-jnc">JNC</span>' : '') + '</span>'; } },
        { k: 'nit', l: 'NIT', t: 'text', get: function (e) { return L.nitFmt(cli(e).nit); }, cell: function (e) { return '<span class="code">' + L.nitFmt(cli(e).nit) + '</span>'; } },
        { k: 'ag', l: 'AG', t: 'text', get: function (e) { return String(e.ag); } },
        { k: 'modalidad', l: 'Modalidad', t: 'text', get: function (e) { return e.tenant === 'firma' ? 'Firma asesora' : e.tenant === 'propia' ? 'Autogesti\u00f3n' : 'Firma + autogesti\u00f3n'; } },
        { k: 'obligaciones', l: 'Obligaciones', t: 'text', get: function (e) { return ['DI', 'IL', 'IM', 'CBC'].filter(function (k) { return e.alcance[k]; }).map(function (k) { return M.OBL_CORTO[k]; }); }, cell: M.oblHtml },
        { k: 'vence', l: 'Vence DI/IL', t: 'date', get: function (e) { return e.vence; }, gv: function (e) { return bucket(e.vence); }, order: BUCKETS, cell: function (e) { return (M.dueEnc ? M.dueEnc(e) : M.dueHtml(e.vence)) + (e.venceOrd ? ' <span class="src" title="D\u00eda h\u00e1bil ' + e.venceOrd + ' de septiembre por \u00faltimo d\u00edgito del NIT (D. 2229/2023)">' + e.venceOrd + '.\u00ba h\u00e1bil</span>' : ''); } },
        { k: 'etapa', l: 'Estado', t: 'text', get: function (e) { return M.encEstado ? M.encEstado(e) : e.etapa; }, order: M.ESTADOS.concat(M.ESTADOS_LAT), cell: function (e) { return M.estadoPill(e); } },
        { k: 'avance', l: 'Avance', t: 'num', get: function (e) { return e.avance; }, cell: function (e) { return M.barHtml(e.avance); } },
        { k: 'semaforo', l: 'Sem\u00e1foro', t: 'text', get: function (e) { return e.sem.c.charAt(0).toUpperCase() + e.sem.c.slice(1); }, order: ['Rojo', 'Amarillo', 'Verde'], sk: function (e) { return { rojo: 0, amarillo: 1, verde: 2 }[e.sem.c]; }, cell: function (e) { return L.semHtml(e.sem); } },
        { k: 'opsTotal', l: 'Operaciones', t: 'num', get: opsTotal, cell: function (e) { return M.money(opsTotal(e)); } },
        { k: 'vinculados', l: 'Vinculados', t: 'num', get: function (e) { return (e.vinculados || []).length; } },
        { k: 'jnc', l: 'JNC', t: 'text', get: function (e) { return hasJnc(e) ? 'S\u00ed' : 'No'; } },
        { k: 'patrimonio', l: 'Patrimonio (UVT)', t: 'num', get: function (e) { return Math.round(L.uvt(e.patrimonio, e.ag)); }, cell: function (e) { return M.num(L.uvt(e.patrimonio, e.ag)); } },
        { k: 'ingresos', l: 'Ingresos (UVT)', t: 'num', get: function (e) { return Math.round(L.uvt(e.ingresos, e.ag)); }, cell: function (e) { return M.num(L.uvt(e.ingresos, e.ag)); } },
        { k: 'gerente', l: 'Gerente', t: 'text', get: function (e) { return M.user(e.gerenteId).nombre; }, cell: function (e) { return M.avatar(M.user(e.gerenteId)); } },
        { k: 'socio', l: 'Socio', t: 'text', get: function (e) { return M.user(e.socioId).nombre; }, cell: function (e) { return M.avatar(M.user(e.socioId)); } },
        { k: 'hallazgos', l: 'Hallazgos abiertos', t: 'num', get: function (e) { return (e.hallazgos || []).filter(function (x) { return M.hzAbierto(x); }).length; }, cell: function (e) { var a = (e.hallazgos || []).filter(function (x) { return M.hzAbierto(x); }); return a.length ? a.map(function (x) { return '<span class="pill ' + (x.sev === 'A' ? 't-rose' : x.sev === 'B' ? 't-amber' : x.sev === 'D' ? 't-blue' : 't-slate') + '">' + x.sev + '</span>'; }).join(' ') : '<span class="muted">\u2014</span>'; } }
      ];
    }
  });

  /* ---------------- Clientes ---------------- */
  function encsDe(c) { return M.ENCARGOS.filter(function (e) { return e.clienteId === c.id; }); }
  M.makeGrid({
    key: 'cli', P: 'c-', noun: ['cliente', 'clientes'], open: 'openCliente', file: 'clientes-pt', defaultField: 'ciudad',
    data: function () { return M.CLIENTES.filter(function (c) { return c.modos.indexOf(M.MODO) >= 0; }); },
    pinned: ['ciudad', 'estadoPt'], hidden: [], sorts: [{ k: 'nombre', d: 1 }], frozen: 1,
    kpis: [
      { k: 'all', l: 'Clientes', f: function () { return true; } },
      { k: 'con', l: 'Con encargo AG 2025', dot: '#2563EB', f: function (c) { return encsDe(c).some(function (e) { return e.ag === 2025; }); } },
      { k: 'sin', l: 'Sin encargo', dot: '#A2A2AC', f: function (c) { return !encsDe(c).length; } }
    ],
    cols: function () {
      return [
        { k: 'nombre', l: 'Raz\u00f3n social', t: 'text', get: function (c) { return c.nombre; }, cell: function (c) { return '<span style="display:inline-flex;align-items:center;gap:7px"><i style="width:8px;height:8px;border-radius:50%;background:' + c.color + '"></i><b>' + h(c.nombre) + '</b></span>'; } },
        { k: 'nit', l: 'NIT', t: 'text', get: function (c) { return L.nitFmt(c.nit); }, cell: function (c) { return '<span class="code">' + L.nitFmt(c.nit) + '</span>'; } },
        { k: 'actividad', l: 'Actividad', t: 'text', get: function (c) { return c.actividad; } },
        { k: 'ciudad', l: 'Ciudad', t: 'text', get: function (c) { return c.ciudad; } },
        { k: 'encargos', l: 'Encargos', t: 'num', get: function (c) { return encsDe(c).length; } },
        { k: 'estadoPt', l: 'Estado AG 2025', t: 'text', get: function (c) { var e = encsDe(c).filter(function (x) { return x.ag === 2025; })[0]; return e ? M.encEstado(e) : 'Sin encargo'; }, cell: function (c) { var e = encsDe(c).filter(function (x) { return x.ag === 2025; })[0]; return e ? M.estadoPill(e) : '<span class="pill t-slate">Sin encargo</span>'; } },
        { k: 'digito', l: '\u00daltimo d\u00edgito NIT', t: 'text', get: function (c) { return String(L.ultimoDigito(c.nit)); } },
        { k: 'contacto', l: 'Contacto', t: 'text', get: function (c) { return c.contacto; } }
      ];
    }
  });

  /* ---------------- Programador ---------------- */
  M.makeGrid({
    key: 'prg', P: 'p-', noun: ['programaci\u00f3n', 'programaciones'], open: 'openProg', file: 'programador-pt', defaultField: 'estado',
    data: function () { var ids = M.encVisibles().map(function (e) { return e.id; }); return M.PROGS.filter(function (p) { return ids.indexOf(p.encId) >= 0; }); },
    pinned: ['estado', 'obl', 'disparo'], hidden: ['tablero'], sorts: [{ k: 'disparo', d: 1 }], groups: ['cliente'], frozen: 2,
    kpis: [
      { k: 'all', l: 'Programaciones', f: function () { return true; } },
      { k: 'prog', l: 'Esperando disparo', dot: '#7C3AED', f: function (p) { return p.estado === 'Programada'; } },
      { k: 'disp', l: 'Disparadas', dot: '#2563EB', f: function (p) { return p.estado === 'Disparada'; } },
      { k: 'pau', l: 'Pausadas', dot: '#A2A2AC', f: function (p) { return !p.activa; } },
      { k: 'sem', l: 'Disparan en 15 d\u00edas', dot: '#C77A06', f: function (p) { var n = M.diffDays(M.addDays(M.parseIso(p.vence), -p.diasAntes), M.TODAY); return p.estado === 'Programada' && n >= 0 && n <= 15; } }
    ],
    ctxItems: function (id) { return '<button class="dd-item" data-act="dispararProg" data-id="' + id + '">' + I('zap') + 'Disparar ahora</button><button class="dd-item" data-act="toggleProg" data-id="' + id + '">' + I('pause') + 'Pausar / reanudar</button>'; },
    cols: function () {
      function disp(p) { return M.addDays(M.parseIso(p.vence), -p.diasAntes); }
      return [
        { k: 'cliente', l: 'Cliente', t: 'text', get: function (p) { return M.cliente(M.enc(p.encId).clienteId).nombre; } },
        { k: 'encargo', l: 'Encargo', t: 'text', get: function (p) { return M.enc(p.encId).codigo; }, cell: function (p) { return '<span class="code">' + M.enc(p.encId).codigo + '</span>'; } },
        { k: 'obl', l: 'Obligaci\u00f3n', t: 'text', get: function (p) { return M.OBL_TXT[p.obl]; }, cell: function (p) { return '<span class="pill t-blue">' + M.OBL_CORTO[p.obl] + '</span> ' + h(M.OBL_TXT[p.obl]); } },
        { k: 'flujo', l: 'Flujo', t: 'text', get: function (p) { return p.flujo; }, cell: function (p) { return '<span class="code">' + p.flujo + '</span>'; } },
        { k: 'vence', l: 'Vence', t: 'date', get: function (p) { return M.parseIso(p.vence); }, cell: function (p) { return M.fd(M.parseIso(p.vence)); } },
        { k: 'diasAntes', l: 'D\u00edas antes', t: 'num', get: function (p) { return p.diasAntes; } },
        { k: 'disparo', l: 'Dispara', t: 'date', get: disp, gv: function (p) { return bucket(disp(p)); }, cell: function (p) { return p.estado === 'Programada' ? M.dueHtml(disp(p)) : '<span class="muted">' + M.fd(disp(p)) + '</span>'; } },
        { k: 'estado', l: 'Estado', t: 'text', get: function (p) { return p.activa ? p.estado : 'Pausada'; }, cell: function (p) { var s = p.activa ? p.estado : 'Pausada'; var t = { Programada: 't-violet', Disparada: 't-blue', Cumplida: 't-green', Pausada: 't-slate' }[s]; return '<span class="pill ' + t + '"><i class="d"></i>' + s + '</span>'; } },
        { k: 'resp', l: 'Responsable', t: 'text', get: function (p) { return M.user(p.responsableId).nombre; }, cell: function (p) { return M.avatar(M.user(p.responsableId)); } },
        { k: 'tablero', l: 'Tablero', t: 'text', get: function (p) { return p.tablero; } },
        { k: 'tarea', l: 'Tarea creada', t: 'text', get: function (p) { var t = p.tareaId && M.tarea(p.tareaId); return t ? t.codigo : ''; }, cell: function (p) { var t = p.tareaId && M.tarea(p.tareaId); return t ? '<span class="code">' + t.codigo + '</span>' : '<span class="muted">\u2014</span>'; } },
        { k: 'activa', l: 'Activa', t: 'text', get: function (p) { return p.activa ? 'S\u00ed' : 'No'; }, cell: function (p) { return '<label class="switch" data-act="toggleProg" data-id="' + p.id + '" onclick="event.stopPropagation()"><input type="checkbox" ' + (p.activa ? 'checked' : '') + ' onclick="return false"><span></span></label>'; } }
      ];
    }
  });
})();
