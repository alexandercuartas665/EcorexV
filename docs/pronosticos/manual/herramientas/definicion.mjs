// Que pantalla se captura, que se hace antes y que controles se marcan.
// pasos: JS que corre dentro de la maqueta. c(sel) pulsa, v(sel, valor) escribe, w(ms) espera, hasta(fn) espera a que pase algo,
// sube(sel) lleva la pantalla hasta ese control. Un selector puede terminar en |texto (el que contiene ese texto) o en ::n (el n-esimo).
// marcas: en orden, 1, 2, 3... Un "++" une dos controles en una sola marca.
const NUEVO = (nom, exist) => `await c('.head-actions [data-act=contNuevo]');${exist ? "await v('#cn-pla','exist');" : ''}await v('#cn-nom','${nom}');`;
const CREA = "await c('[data-act=cnCrea]');";
const VENTAS = NUEVO('Ventas de repuestos') + CREA;
const CARGA = "await c('[data-act=cargar]');";
const CARGADO = CARGA + "await c('[data-act=cgVa]');await hasta(()=>$('.cuadre'));";
const CARGADA = VENTAS + CARGADO + "await c('.modal-foot [data-act=closeModal]');await w(400);";
const EXIST = CARGADA + NUEVO('Existencias y compras en camino', true);
const SIG = "await c('[data-act=wzSig]');";
const WZ = "await c('.head-actions [data-act=nuevo]');await v('#wz-nom','Repuestos de la bodega norte');";
const CALC = WZ + SIG + SIG + SIG + SIG + "await c('[data-act=wzFin]');";
const CAMPO = "await c('[data-act=tCampos]');await c('[data-act=cpN]');await c('[data-act=cpModo][data-v=cond]');await v('#cp-nom','Urgencia');await v('.cn-q .cn-v input','100');await v('.cn-c:not(.fin) .cn-r input','Revisar hoy');await c('.cn-c:not(.fin) [data-act=cnTono]::1');await v('.cn-c.fin input','Normal');await c('.cn-c.fin [data-act=cnTono]::3');";
const REVELA = "await w(300);await c('#ci-play');await w(400);";
const HOY = "await c('[data-act=fSem][data-s=\"Comprar ya\"]');";
const MARCA = HOY + "e1('td.ck input:not([disabled])::0').closest('td').click();await w(250);e1('td.ck input:not([disabled])::1').closest('td').click();await w(250);";
const APRUEBA = MARCA + "await c('[data-act=aprobar]');await v('.ap-q::0','150');";
const ESCEN = "await v('[data-on=\"input:esV\"]','20');await v('[data-on=\"input:esL\"]','10');await v('#es-nom','Crecemos y el proveedor se demora');";
const IA = "await w(3500);M.render();await w(200);await c('[data-act=iaArma]');await v('#ia-t','Quiero saber qu\u00e9 repuestos comprar cada lunes');";

export const CAP = {
  // recorrido
  's01-modelos': ['', "await w(3500);M.render();", ['.nav-sub', '#vista .mod-tabs', '#vista .kpis', '.pm[data-id=inv]', '.head-actions [data-act=nuevo]', '[data-act=iaArma]', '.pm[data-id=inv] .pm-k', '.kpis .kpi::0']],
  's02-tabla': ['#inv/datos', '', ['.head-actions', '#vista .mod-tabs', '#t-k', '#n-viejo', '#t-b1', '#t-b2', '.cd-grid thead']],
  's03-metodos': ['#metodos', "await w(3500);M.render();", ['#vista .mod-tabs']],
  's04-historicos': ['#historicos', '', ['.head-actions [data-act=contNuevo]', '.hist-c::0', '.hist-c::0 .tope', '.hist-c::0 .hist-r', '.hist-c::0 .hist-b']],
  // ola 1
  's10-empresa-nueva': ['#nueva', '', ['.head-actions [data-act=contNuevo]', '.vacio-g']],
  's11-contenedor-nuevo': ['#nueva', NUEVO('Ventas de repuestos'), ['#cn-nom', '#cn-pla', '.tipo.on', '.modal .cd-grid', '[data-act=cnCrea]']],
  's12-contenedor-creado': ['#nueva', VENTAS + 'await w(400);', ['[data-act=cargar]', '.hist-c::0']],
  's13-cargar-archivo': ['#nueva', VENTAS + CARGA, ['#cg-f', '.cg-t', '.tope.gr', '[data-act=cgVa]']],
  's14-carga-partes': ['#nueva', VENTAS + CARGA + "await c('[data-act=cgVa]');await hasta(()=>/fall\u00f3/.test($('#cg-e').textContent));", ['.partes', '.carga-n']],
  's15-carga-cuadra': ['#nueva', VENTAS + CARGADO, ['.modal .cuadre', '.modal-foot .btn-primary']],
  's16-no-cabe': ['#historicos', CARGA + "await v('#cg-f','1');", ['#cg-f', '.cg-t .al', '.cg-no', '.cg-op', '[data-act=cgVa]']],
  's17-carga-recorte': ['#historicos', CARGA + "await v('#cg-f','1');await c('[data-act=cgRecorta]');", ['.cg-t', '.modal .note.blue', '[data-act=cgVa]']],
  's18-historico': ['#historicos', "await c('[data-act=histVer]');", ['[data-act=hiProg]', '[data-act=hiCorr]', '.head-actions [data-act=cargar]', '#hi-por', '#hi-art', 'svg.res', '.cuadre', '.hi-g > section:nth-child(2)']],
  's19-programar-carga': ['#historicos', "await c('[data-act=histVer]');await c('[data-act=hiProg]');", ['.modal .fld select::0', '#hp-c', '#hp-h', '.modal .fld select::2', '.hp-av', '[data-act=hpGuarda]']],
  's20-carga-diaria': ['#historicos', "await c('[data-act=histVer][data-k=\"1\"]');", ['.chip|Cada d\u00eda', 'table.hi-c']],
  's21-corregir-periodo': ['#historicos', "await c('[data-act=histVer]');await c('[data-act=hiCorr]');", ['#hc-a', '#hc-b', '[data-act=hcVa]']],
  's22-periodo-corregido': ['#historicos', "await c('[data-act=histVer]');await c('[data-act=hiCorr]');await c('[data-act=hcVa]');", ['#hc-r table', '#hc-r .cuadre']],
  // ola 2
  's24-resumen-dia': ['#historicos', "await c('[data-act=histVer]');await c('[data-x=dia]');", ['#hi-por', 'svg.res', '.cuadre']],
  's25-mes-en-cero': ['#inv/datos', '', ['[data-act=dudas]', '.note.avis|mes en cero']],
  's26-confirmar-mes': ['#inv/datos', "await c('[data-act=dudas]');", ['.duda', '.duda button::0', '.duda button::1']],
  's27-mes-confirmado': ['#inv/datos', "await c('[data-act=dudas]');const so=window.setTimeout;window.setTimeout=(f,m)=>m>400?0:so(f,m);await c('.duda button::1');await hasta(()=>$('.duda .pill'));", ['.duda .pill']],
  's28-existencias-nuevo': ['#nueva', EXIST, ['#cn-nom', '#cn-pla', '.modal tr|Fecha del dato', '[data-act=cnCrea]']],
  's29-existencias-vacio': ['#nueva', EXIST + CREA + 'await w(400);', ['[data-act=exLlena]', '.hist-c::1']],
  's30-existencias': ['#exist', '', ['.chip.al', '.note.avis', '#ex-d', '.cd-grid .pill.t-amber::0', '[data-act=exHoy]']],
  // ola 3
  's32-sin-modelos': ['#nueva/modelos', '', ['.head-actions [data-act=nuevo]']],
  's33-asistente-tipo': ['#nueva/modelos', WZ + "e1('#wz-nom').scrollIntoView({block:'nearest'});await w(80);", ['.gtile.on', '#wz-nom', '[data-act=wzSig]']],
  's34-asistente-datos': ['#nueva/modelos', WZ + SIG, ['.cli.on', '.mapa', '[data-act=wzSig]']],
  's35-asistente-metodos': ['#nueva/modelos', WZ + SIG + SIG, ['.wz-fb', '.wm.on::0', '[data-act=wzSig]']],
  's36-asistente-ciegas': ['#nueva/modelos', WZ + SIG + SIG + SIG, ['.linea', '[data-on="input:wzAn"]', '[data-on="input:wzOc"]', '[data-act=wzSig]']],
  's37-asistente-avisos': ['#nueva/modelos', WZ + SIG + SIG + SIG + SIG, ['.regs', '.wz-main select::0', '[data-act=wzFin]']],
  's38-elegir-metodos': ['#inv/datos', "await c('[data-act=configurar]');await c('[data-act=wzPocos]');", ['[data-act=wzPocos]', '.wm.on::0', '.wm:not(.on)::0', '[data-act=wzFin]']],
  's39-calculando': ['#nueva/modelos', CALC + 'await w(9000);', ['.sala-top .aro', '#carrera', '[data-act=reFondo]']],
  's40-segundo-plano': ['#nueva/modelos', CALC + "await w(5000);await c('[data-act=reFondo]');await w(1500);", ['#pastilla button', '.pm[data-id=inv]', '.nav-sub [data-v=corridas]']],
  's41-corrida-viva': ['#nueva/modelos', CALC + "await w(5000);await c('[data-act=reFondo]');await w(600);await c('.nav-sub [data-v=corridas]');await w(500);", ['tr.row::0']],
  's42-corridas': ['#corridas', '', ['tr[data-c=C-0144]', 'tr[data-c=C-0147]']],
  's43-corrida-fallida': ['#corridas', "await c('tr[data-c=C-0144]');", ['.cr-p .er', '#cr-nota', '[data-act=crRep]', '[data-act=crVer]']],
  's44-corrida-avisos': ['#corridas', "await c('tr[data-c=C-0147]');", ['.cr-p .av', '.cr-av::0 ++ .cr-av::1']],
  's45-programar': ['#inv/datos', "await c('[data-act=programar]');", ['#pg-c', '#pg-h', '.modal select::1', '.hp-av::0 ++ .hp-av::1', '[data-act=pgGuarda]']],
  's46-agrupar': ['#inv/datos', "await c('[data-act=tMenu][data-k=group]');", ['[data-act=tMenu][data-k=group]', '.dd-panel']],
  's47-menu-columna': ['#inv/datos', "await c('[data-act=tColMenu]');", ['.dd-panel, .ctx']],
  's48-tarjetas': ['#inv/datos', "await c('[data-act=vw]::1');", ['[data-act=vw]::0 ++ [data-act=vw]::2']],
  's49-campos': ['#inv/datos', "await c('[data-act=tCampos]');", ['[data-act=cpN]', '#cp-l', '#cp-f']],
  's50-campo-condicion': ['#inv/datos', CAMPO, ['#cp-nom', '.cn-q', '.cn-c:not(.fin) .cn-r', '.cn-c.fin', '[data-act=cpGuarda]']],
  's51-campo-columna': ['#inv/datos', CAMPO + "await c('[data-act=cpGuarda]');await w(400);verCol('Urgencia');", ['th|Urgencia', 'td .pill|Revisar hoy']],
  // ola 4
  's52-ciegas': ['#inv/ciegas', 'await w(400);', ['.ci-f::0', '.ci-f::1', '.ci-f::2', '#ci-mango', '#ci-play']],
  's53-revelado': ['#inv/ciegas', REVELA + "sube('.ci-g');await w(100);", ['#podio', '#ci-vere', '#ci-ch']],
  's54-cortina': ['#inv/ciegas', "await w(400);const g=$('#ci-mango');g.setPointerCapture=()=>{};const r=g.getBoundingClientRect(),q=$('#ci-host').getBoundingClientRect(),ev=(t,x)=>g.dispatchEvent(new PointerEvent(t,{clientX:x,clientY:r.top+60,pointerId:1,bubbles:true,cancelable:true}));ev('pointerdown',r.left+8);ev('pointermove',r.left-q.width*0.08);await w(200);ev('pointerup',r.left-q.width*0.08);await w(500);", ['#ci-mango', '#ci-cart', '#podio']],
  's55-metodo-por-metodo': ['#inv/ciegas', REVELA + "sube('.ci .sub-h');await w(100);", ['.pq::0', '[data-act=ciTabla]', '.pq::5']],
  's56-mes-a-mes': ['#inv/ciegas', REVELA + "await c('[data-act=ciTabla]');sube('.ci .sub-h');await w(100);", ['#ci-tab table', 'td.cerca::0']],
  's57-sala': ['#inv/calculo', 'await w(1500);', ['#carrera', '.sala-g .col section', '.ex-p']],
  's58-sala-articulos': ['#inv/calculo', "await w(1500);sube('.sala-g2');await w(100);", ['.mosaico', '.bita']],
  's59-mezcla': ['#inv/datos', "await c('tr.row::0');await w(500);", ['.fm-i.on', '.fm-i::1', '#fi-g']],
  's60-un-metodo': ['#inv/datos', "await c('tr.row::0');await w(400);await c('.fm-i::1');await w(400);", ['.fm-i.on', '.meter.wide', '.fm-i|Recomendado']],
  // ola 5
  's61-comprar-ya': ['#inv/datos', HOY, ['[data-act=fSem][data-s="Comprar ya"]', 'th|Compra sugerida', 'th|Qu\u00e9 hacer', 'tr.row::0']],
  's62-como-se-calculo': ['#inv/datos', HOY + "await c('tr.row::0');await c('[data-act=fiTab][data-t=calc]');await w(900);", ['.paso::1', '.paso::2', '.paso::3', '.paso::5', '.quepasa']],
  's63-importancia': ['#inv/datos', "await c('[data-act=importancia]');", ['.niv', '.modal .pill.t-slate', '.modal .hi-c select::0', '[data-act=imGuarda]']],
  's65-proxima-venta': ['#inv/datos', "await c('tr.row|Terminal de bater\u00eda');await c('[data-act=fiTab][data-t=prox]');await w(300);", ['[data-t=prox]', '.pv-t', '.pv > h5 + *']],
  's66-marcar-compra': ['#inv/datos', MARCA, ['td.ck input:not([disabled])::0 ++ td.ck input:not([disabled])::1', '[data-act=aprobar]']],
  's67-aprobar-compra': ['#inv/datos', APRUEBA, ['.ap-q::0', '#ap-t', '.modal .fld select', '.modal input[type=date]', '[data-act=apVa]']],
  's68-compra-enviada': ['#inv/datos', APRUEBA + "await c('[data-act=apVa]');await w(300);", ['.modal .cuadre', '.modal table', '.modal-foot .btn-primary']],
  's69-tabla-enviados': ['#inv/datos', APRUEBA + "await c('[data-act=apVa]');await w(300);await c('.modal-foot .btn-primary');await w(400);", ['.cd-grid .pill|Enviado']],
  's70-resultados': ['#inv/resultados', 'await w(500);', ['.an-tabs', '.aw::0', '#lb-g', '[data-act=hoja]|Predicho y real']],
  's71-predicho-real': ['#inv/resultados', "await c('[data-act=hoja]|Predicho y real');await w(400);", ['.aw::0 ++ .aw::1', '#lb-vs', 'table.hi-c', '[data-act=hoja]|Probar']],
  's72-probar-pasado': ['#inv/resultados', "await c('[data-act=hoja]|Probar');await w(400);", ['.ex-r', '.ap-f::0', '.ap-f::2', '#cuerpo table']],
  // ola 6
  's73-presupuesto': ['#pre/datos', '', ['[data-act=fSem][data-s="Se pasa"]', 'tr.row::0']],
  's74-presupuesto-pasa': ['#pre/datos', "await c('[data-act=fSem][data-s=\"Se pasa\"]');", ['[data-act=fSem][data-s="Se pasa"]', 'tr.row::0', 'th|Qu\u00e9 hacer']],
  's75-rubro': ['#pre/datos', "await c('[data-act=fSem][data-s=\"Se pasa\"]');await c('tr.row::0');await c('[data-act=fiTab][data-t=calc]');await w(700);", ['.paso::1', '.paso::2', '.paso.fin']],
  's76-rubro-pronostico': ['#pre/datos', "await c('[data-act=fSem][data-s=\"Se pasa\"]');await c('tr.row::0');await w(500);", ['#fi-g', '[data-act=fiTab][data-t=calc]']],
  's77-presupuesto-real': ['#pre/resultados', "await c('[data-act=hoja]|Predicho y real');await w(400);", ['.aw::0 ++ .aw::1', '#lb-vs']],
  's78-redes': ['#red/datos', '', ['#t-k', 'th|Qu\u00e9 hacer', 'th|Pr\u00f3ximos 12 meses']],
  's79-produccion': ['#pro/datos', '', ['#t-k', 'th|Qu\u00e9 hacer', 'tr.row::0']],
  's80-ropa': ['#rop/datos', '', ['#t-k', 'tr.row::0']],
  's81-tallas': ['#rop/datos', "await c('tr.row|Blusa de lino');await c('[data-act=fiTab][data-t=tallas]');await w(300);", ['[data-t=tallas]', '.f-body .subt', '.meter|Tallas']],
  's82-ferreteria': ['#fer/datos', '', ['[data-act=fSem][data-s="Sin movimiento"]', 'tr.row|Cemento']],
  's83-empaque': ['#fer/datos', "await c('tr.row|Cemento');await c('[data-act=fiTab][data-t=calc]');await w(900);", ['.paso::5', '.paso.fin', '.meter|Dinero']],
  's84-medicamentos': ['#med/datos', '', ['[data-act=fSem][data-s="Por vencer"]', 'tr.row|Dipirona']],
  's85-lotes': ['#med/datos', "await c('tr.row|Dipirona');await c('[data-act=fiTab][data-t=lotes]');await w(300);", ['[data-t=lotes]', '.f-body .subt', '.meter|Se vencer']],
  // ola 7
  's86-escenario': ['#inv/escenarios', ESCEN, ['.es-l::0', '.es-l::1', '#es-n', '#es-r', '#es-nom', '[data-act=esG]']],
  's87-escenario-guardado': ['#inv/escenarios', ESCEN + "await c('[data-act=esG]');await w(300);", ['.es-n', '#es-t table']],
  's88-modelo-propio': ['#inv/propio', 'await w(800);', ['#cuerpo .seg::0', 'section|C\u00f3mo aprende', 'section|En qu\u00e9 se fija']],
  's89-propio-compara': ['#inv/propio', "await w(800);sube('section|Le gana a los dem\u00e1s');await w(100);", ['section|Le gana a los dem\u00e1s', 'section|D\u00f3nde acierta m\u00e1s']],
  's90-ia-pregunta': ['#nada', IA, ['#ia-t', '[data-act=iaVa]', '.ia-s']],
  's91-ia-propone': ['#nada', IA + "await c('[data-act=iaVa]');await w(1200);", ['.ia-m.yo', '.ia-p', '.ia-p .av', '[data-act=iaUsa]']],
  's92-ia-revisar': ['#nada', IA + "await c('[data-act=iaVa]');await w(1200);await c('[data-act=iaUsa]');await w(300);", ['.wz-main .note', '.wz-aside', '[data-act=wzSig]']],
  's93-cartera': ['#cartera', '', ['#ca-n', '.an-grid', '#vista svg.gr', '#ca-g']],
  's94-factura': ['#cartera', "await c('[data-act=caVer]');await w(300);", ['.pv-t', '.pv > h5 + *']],
  // solo para el simulador
  'h1-07': ['#nueva', CARGADA, ['.head-actions [data-act=contNuevo]', '.hist-c::0']],
  'h1-10': ['#nueva', EXIST + CREA + "await w(300);await c('[data-act=exLlena]');await w(400);", ['.hist-c::0', '.hist-c::1']],
  'h2-04': ['#inv/datos', "await c('[data-act=dudas]');await c('.duda button::1');await w(1800);", ['#t-k', '.cd-grid thead']],
  'h3-10': ['#nueva/modelos', CALC + "await c('[data-act=reVel][data-x=\"3\"]');await hasta(()=>M.RUN.fin);await w(2900);", ['.sala-top', '[data-act=mtab][data-t=datos]']],
  'h3-11': ['#nueva/modelos', CALC + "await c('[data-act=reVel][data-x=\"3\"]');await hasta(()=>M.RUN.fin);await w(1500);await c('[data-act=mtab][data-t=datos]');await w(400);", ['#t-k', '.cd-grid thead']],
  'h4-03': ['#inv/ciegas', "await w(300);await c('[data-act=ciOc][data-a=\"12\"]');await w(400);", ['.ci-f::2', '#ci-play']]
};
