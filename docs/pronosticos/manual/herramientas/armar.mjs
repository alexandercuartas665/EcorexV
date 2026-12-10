// Arma index.html, simulador.html, js/historias.js y ../RESULTADOS-CASOS.md a partir de contenido.mjs.
// Uso: node armar.mjs
import { AVISO, OLAS, SECCIONES, CASOS, VACIOS, HISTORIAS } from './contenido.mjs';
import { CAP } from './definicion.mjs';
import { writeFileSync, mkdirSync } from 'node:fs';
import { dirname, join } from 'node:path';
import { fileURLToPath } from 'node:url';

const MAN = join(dirname(fileURLToPath(import.meta.url)), '..');
mkdirSync(join(MAN, 'js'), { recursive: true });
const ent = t => t.replace(/[^\x00-\x7F]/gu, c => '&#' + c.codePointAt(0) + ';');
const escJs = t => t.replace(/[^\x00-\x7F]/g, c => '\\u' + c.charCodeAt(0).toString(16).padStart(4, '0'));
const plano = t => t.replace(/a\u00f1o/g, 'anio').replace(/A\u00f1o/g, 'Anio').normalize('NFD').replace(/[\u0300-\u036f]/g, '').replace(/[\u00bf\u00a1]/g, '').replace(/<\/?[bk]>/g, '').replace(/[^\x00-\x7F]/g, '');
const x = t => t.replace(/<k>/g, '<span class="k">').replace(/<\/k>/g, '</span>').replace(/\[PROPUESTA\]/g, '<b>[PROPUESTA]</b>');
const n2 = n => String(n).padStart(2, '0');
const PERFIL = { configuracion: 'Configuraci\u00f3n', operacion: 'Operaci\u00f3n', consulta: 'Consulta' };
const EST = { MAQUETA: 'ok', AMPLIADA: 'blue', 'SOLO TEXTO': 'gray' };
const cuenta = (f) => CASOS.filter(f).length;
const cE = e => cuenta(c => c.est === e);

// ---- revisiones: nada puede quedar suelto
const mal = [];
CASOS.forEach(c => c.p.forEach(([, cap, leg]) => { if (!CAP[cap]) { mal.push('CU-' + c.n + ' sin captura ' + cap); } else { Object.keys(leg).forEach(k => { if (+k > CAP[cap][2].length) { mal.push('CU-' + c.n + ' marca ' + k + ' de ' + cap); } }); } }));
HISTORIAS.forEach(h => h.pasos.forEach(([cap, , t, , a]) => { if (!CAP[cap]) { mal.push(h.id + ' sin captura ' + cap); } else { a.forEach(([, k]) => { if (k > CAP[cap][2].length) { mal.push(h.id + ' ' + t + ': marca ' + k); } }); } }));
CASOS.forEach(c => c.e.forEach(e => { if (!VACIOS.some(v => v[0] === e)) { mal.push('CU-' + c.n + ' vacio ' + e); } }));
const usadas = new Set(['s01-modelos', 's02-tabla', 's03-metodos', 's04-historicos', 's63-importancia', 's45-programar', 's19-programar-carga']); CASOS.forEach(c => c.p.forEach(p => usadas.add(p[1]))); HISTORIAS.forEach(h => h.pasos.forEach(p => usadas.add(p[0])));
Object.keys(CAP).forEach(k => { if (!usadas.has(k)) { mal.push('captura que nadie usa: ' + k); } });
if (mal.length) { console.log(mal.join('\n')); }

// ---- enlaces al simulador: el primer paso de cada tramo seguido de un caso
const SIM = {};
HISTORIAS.forEach(h => h.pasos.forEach((p, i) => { if (!i || h.pasos[i - 1][5] !== p[5]) { (SIM[p[5]] = SIM[p[5]] || []).push([h.id, i + 1]); } }));

const fig = (cap, leg) => `<figure class="cap" data-cap="${cap}" data-marks="${Object.keys(leg).join(',')}"><ul class="leg">${Object.entries(leg).map(([k, t]) => `<li data-n="${k}">${x(t)}</li>`).join('')}</ul></figure>`;
const eLink = l => l.map(e => `<a href="#vacio-${e.toLowerCase()}">${e}</a>`).join(', ');
const caso = c => `
  <article class="cu" id="cu-${n2(c.n)}" data-perfil="${c.perfil}" data-ola="${c.ola}">
    <div class="cu-head"><span class="cu-id">CU-${n2(c.n)}</span><div><h3>${x(c.t)}${c.prop === 'todo el caso' ? ' <span class="pill warn">[PROPUESTA]</span>' : ''}</h3>
      <div class="cu-meta"><span class="pill ${EST[c.est]}">${c.est}</span><span class="pill gray">Ola ${c.ola}</span><span class="pill gray">${c.actor}</span><span class="pill violet">${PERFIL[c.perfil]}</span></div></div></div>
    <div class="cu-goal"><b>Resultado:</b> ${x(c.r)}</div>${SIM[c.n] ? `
    <div class="cu-sim"><span>&#9654; Ver simulaci\u00f3n</span>${SIM[c.n].map(([h, i]) => `<a href="simulador.html#${h}/${i}">${h.toUpperCase()} &middot; paso ${i}</a>`).join('')}</div>` : ''}${c.prop ? `
    <div class="note"><b>[PROPUESTA]</b> ${c.prop === 'todo el caso' ? 'Todo este caso es una idea por aprobar.' : 'Es una idea por aprobar: ' + c.prop + '.'}</div>` : ''}${c.ej ? `
    <div class="note blue"><b>Regla de ejemplo.</b> ${c.ej} todav\u00eda no se ${/^(Los|Las)/.test(c.ej) ? 'han' : 'ha'} decidido.</div>` : ''}
    <ol class="steps">${c.p.map(([t, cap, leg]) => `
      <li><p>${x(t)}</p>${fig(cap, leg)}</li>`).join('')}
    </ol>${c.e.length ? `
    <p class="cu-e">Por definir: ${eLink(c.e)}</p>` : ''}
  </article>`;

const nav = `
<nav class="nav" aria-label="\u00cdndice del manual">
  <div class="nav-brand"><span class="logo">P</span><span>Pron\u00f3sticos<small>Manual simulado &middot; ECOREX</small></span></div>
  <input id="q" class="nav-search" type="search" placeholder="Buscar en los casos..." aria-label="Buscar en los casos">
  <div class="nav-filters" role="group" aria-label="Filtrar por perfil"><button type="button" class="on" data-perfil="">Todos</button>${Object.entries(PERFIL).map(([k, t]) => `<button type="button" data-perfil="${k}">${t}</button>`).join('')}</div>
  <div class="nav-filters" role="group" aria-label="Filtrar por ola"><button type="button" class="on" data-ola="">Todas las olas</button>${OLAS.map(o => `<button type="button" data-ola="${o[0]}" title="Ola ${o[0]}: ${o[1]}">${o[0]}</button>`).join('')}</div>
  <p class="nav-cuenta" id="cuenta" aria-live="polite"></p>
  <a class="nav-sim" href="simulador.html">&#9654; Simulador de historias de usuario</a>
  <h4>Empezar</h4>
  <a href="#inicio"><span class="n">&middot;</span>Qu\u00e9 es el m\u00f3dulo</a>
  <a href="#conceptos"><span class="n">&middot;</span>Conceptos clave</a>
  <a href="#pantalla"><span class="n">&middot;</span>Recorrido de la pantalla</a>
  <a href="#configuracion"><span class="n">&middot;</span>Configuraci\u00f3n inicial</a>${SECCIONES.map(([k, o, t]) => `
  <h4 data-sec="seccion-${k}">${t}</h4>${CASOS.filter(c => c.ola === o).map(c => `
  <a href="#cu-${n2(c.n)}"><span class="n">${n2(c.n)}</span>${c.c}</a>`).join('')}`).join('')}
  <h4>Cierre</h4>
  <a href="#matriz"><span class="n">&middot;</span>Matriz de casos</a>
  <a href="#vacios"><span class="n">&middot;</span>Lo que falta definir</a>
</nav>`;

const matriz = `
<section class="block" id="matriz">
  <h2>Matriz de casos</h2>
  <p class="lead"><b>MAQUETA</b>: la pantalla ya exist\u00eda y el caso se recorre completo. <b>AMPLIADA</b>: hubo que agregar una pantalla o un control. <b>SOLO TEXTO</b>: no hay pantalla.</p>
  <table class="mx mx-olas"><thead><tr><th>Ola</th><th>Casos</th><th>MAQUETA</th><th>AMPLIADA</th><th>SOLO TEXTO</th></tr></thead><tbody>${OLAS.map(o => `
    <tr><td><a href="#${o[3]}">${o[0]}. ${o[1]}</a></td><td>${cuenta(c => c.ola === o[0])}</td>${['MAQUETA', 'AMPLIADA', 'SOLO TEXTO'].map(e => `<td>${cuenta(c => c.ola === o[0] && c.est === e)}</td>`).join('')}</tr>`).join('')}
    <tr class="tot"><td>Total</td><td>${CASOS.length}</td>${['MAQUETA', 'AMPLIADA', 'SOLO TEXTO'].map(e => `<td>${cE(e)}</td>`).join('')}</tr></tbody></table>
  <table class="mx" style="margin-top:16px"><thead><tr><th>CU</th><th>Caso</th><th>Ola</th><th>Perfil</th><th>Estado</th><th>Por definir</th></tr></thead><tbody>${CASOS.map(c => `
    <tr><td><a href="#cu-${n2(c.n)}">${n2(c.n)}</a></td><td>${x(c.t)}${c.prop ? ' <b>[PROPUESTA]</b>' : ''}</td><td>${c.ola}</td><td>${PERFIL[c.perfil]}</td><td><span class="pill ${EST[c.est]}">${c.est}</span></td><td>${eLink(c.e) || '-'}</td></tr>`).join('')}</tbody></table>
</section>
<section class="block" id="vacios">
  <h2>Lo que falta definir</h2>
  <p class="lead">Preguntas que la especificaci\u00f3n todav\u00eda no responde. Mientras tanto, la maqueta usa lo que dice la cuarta columna.</p>
  <table class="mx"><thead><tr><th>C\u00f3digo</th><th>Tema</th><th>Pregunta</th><th>Qu\u00e9 hace hoy la maqueta</th><th>Decisi\u00f3n</th></tr></thead><tbody>${VACIOS.map(v => `
    <tr id="vacio-${v[0].toLowerCase()}"><td><b>${v[0]}</b></td><td>${v[1]}</td><td>${v[2]}</td><td>${v[4]}</td><td><span class="pill ${v[5] === 'Regla de ejemplo' ? 'blue' : v[5] === 'Pendiente' ? 'warn' : 'gray'}">${v[5]}</span></td></tr>`).join('')}</tbody></table>
</section>`;

const index = `<!DOCTYPE html>
<html lang="es">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Manual simulado - Pron\u00f3sticos | ECOREX</title>
<link rel="stylesheet" href="css/manual.css">
</head>
<body>
<!-- SIMULACION. Generado con herramientas/armar.mjs; las capturas son la maqueta congelada, no una aplicacion. -->
<div class="aviso" role="note">${AVISO}</div>
<div class="layout">${nav}

<main class="main">
<section class="block" id="inicio" style="margin-top:0">
  <div class="hero">
    <div class="eyebrow">ECOREX &middot; Sistema de Tareas &middot; M\u00f3dulo Pron\u00f3sticos</div>
    <h1>Manual de usuario simulado: Pron\u00f3sticos</h1>
    <p>El m\u00f3dulo mira lo que pas\u00f3 en los \u00faltimos a\u00f1os y calcula lo que podr\u00eda venir: cu\u00e1nto se va a vender, qu\u00e9 comprar, cu\u00e1nto y cu\u00e1ndo. Prueba varios m\u00e9todos, muestra cu\u00e1l se equivoc\u00f3 menos y deja que una persona decida.</p>
    <p><b>Este m\u00f3dulo no est\u00e1 construido.</b> Las pantallas son una maqueta y todos los datos son inventados. El manual muestra c\u00f3mo funcionar\u00eda, para revisarlo antes de desarrollarlo.</p>
    <p>Los n\u00fameros rojos <span class="m">1</span> se\u00f1alan los controles de cada paso. Pase el cursor por la leyenda para resaltarlos y pulse una pantalla para verla en grande.</p>
    <div class="stats">
      <div class="stat"><b>${CASOS.length}</b><span>casos de uso simulados</span></div>
      <div class="stat ok"><b>${cE('MAQUETA')}</b><span>MAQUETA: la pantalla ya exist\u00eda</span></div>
      <div class="stat azul"><b>${cE('AMPLIADA')}</b><span>AMPLIADA: se agreg\u00f3 la pantalla</span></div>
      <div class="stat bad"><b>${cE('SOLO TEXTO')}</b><span>SOLO TEXTO: sin pantalla</span></div>
    </div>
  </div>
  <h3 class="sub">Qu\u00e9 se gana en cada ola</h3>
  <table class="mx"><thead><tr><th>Ola</th><th>Qu\u00e9 trae</th><th>Qu\u00e9 gana usted</th><th>Casos</th></tr></thead><tbody>${OLAS.map(o => `
    <tr><td><b>${o[0]}</b></td><td><a href="#${o[3]}">${o[1]}</a></td><td>${o[2]}</td><td>${cuenta(c => c.ola === o[0])}</td></tr>`).join('')}</tbody></table>
  <p class="cu-e">Con las olas 1 a 5 ya se puede hacer el piloto, con 50 a 200 art\u00edculos.</p>
</section>

<section class="block" id="conceptos">
  <h2>Conceptos clave</h2>
  <p class="lead">Cinco ideas bastan para entender el m\u00f3dulo.</p>
  <div class="grid2">
    <div class="card"><h3>Modelo y m\u00e9todo no son lo mismo</h3><p>El <b>modelo</b> es lo que usted configura: inventario de repuestos, presupuesto, ropa. El <b>m\u00e9todo</b> es la matem\u00e1tica que hace la cuenta, como el promedio m\u00f3vil o Holt-Winters. Un modelo usa varios m\u00e9todos.</p></div>
    <div class="card"><h3>Simulaci\u00f3n a ciegas</h3><p>Se esconde el \u00faltimo a\u00f1o, los m\u00e9todos lo adivinan y despu\u00e9s se compara con lo que pas\u00f3 de verdad. As\u00ed se sabe a cu\u00e1l creerle.</p></div>
    <div class="card"><h3>Tres piezas</h3><ul><li><b>Estudio de modelos</b>: donde se arma cada modelo.</li><li><b>Motor</b>: hace las cuentas, en segundo plano.</li><li><b>Centro de an\u00e1lisis</b>: tablas, gr\u00e1ficas y resultados.</li></ul></div>
    <div class="card"><h3>El sistema sugiere, una persona aprueba</h3><div class="flowline"><span>Pron\u00f3stico</span><i>&rarr;</i><span>Compra sugerida</span><i>&rarr;</i><span>Una persona aprueba</span><i>&rarr;</i><span>Requerimientos y Compras</span></div><p>Nada se compra solo.</p></div>
  </div>
  <div class="card" style="margin-top:14px"><h3>Cinco cosas que se guardan por separado</h3>
    <div class="flowline"><span>Definici\u00f3n</span><i>&rarr;</i><span>Ejecuci\u00f3n</span><i>&rarr;</i><span>Resultado</span><i>&rarr;</i><span>Evaluaci\u00f3n</span><i>&rarr;</i><span>Presentaci\u00f3n</span></div>
    <p>Qu\u00e9 se quiere predecir, cu\u00e1ndo se calcul\u00f3, qu\u00e9 dio, qu\u00e9 tanto acert\u00f3 y c\u00f3mo se muestra. Por eso un c\u00e1lculo que falla nunca se cambia por ceros ni borra el anterior.</p></div>
  <div class="card" style="margin-top:14px"><h3>Qui\u00e9n hace qu\u00e9</h3>
    <ul>
      <li><b>Administrador</b>: crea los Contenedores, carga los datos y programa los c\u00e1lculos.</li>
      <li><b>Analista</b>: crea los modelos, elige los m\u00e9todos y los pone a prueba.</li>
      <li><b>Comprador</b>: ve qu\u00e9 comprar y aprueba.</li>
      <li><b>Gerencia</b>: revisa los resultados, el presupuesto y la cartera.</li>
      <li><b>Sistema</b>: carga, calcula y avisa.</li>
    </ul></div>
</section>

<section class="block" id="pantalla">
  <h2>Recorrido de la pantalla</h2>
  <p class="lead">Entre por el men\u00fa <b>Pron\u00f3sticos</b>. Lo primero que se ve son los modelos.</p>
  ${fig('s01-modelos', { 1: 'El men\u00fa: Modelos, Corridas, Hist\u00f3ricos y M\u00e9todos', 2: 'Las mismas cuatro partes, en pesta\u00f1as', 3: 'Lo urgente de todos los modelos', 4: 'Una tarjeta por modelo', 5: 'Crear un modelo', 6: 'Armarlo con la IA <b>[PROPUESTA]</b>', 7: 'Cu\u00e1ntos hay, cu\u00e1nto se equivoca y cu\u00e1ntos piden atenci\u00f3n' })}
  <p class="lead" style="margin-top:22px">Al abrir un modelo aparece su tabla, con un rengl\u00f3n por art\u00edculo.</p>
  ${fig('s02-tabla', { 1: 'Calcular, configurar, importancia y m\u00e1s', 2: 'Las partes del modelo', 3: 'Sem\u00e1foros: pulse uno para filtrar', 4: 'Avisos', 5: 'Filtrar, buscar y cambiar la vista', 6: 'Ordenar, agrupar, columnas y campos', 7: 'T\u00edtulos: pulse para ordenar, arrastre para mover' })}
  <p class="lead" style="margin-top:22px">En <b>M\u00e9todos</b> est\u00e1 explicada cada forma de hacer la cuenta.</p>
  ${fig('s03-metodos', { 1: 'M\u00e9todos' })}
</section>

<section class="block" id="configuracion">
  <h2>Configuraci\u00f3n inicial</h2>
  <p class="lead">Tres cosas se dejan listas una sola vez.</p>
  <h3 class="sub">1. Los Contenedores de datos</h3>
  <p>Uno de tipo <b>Hist\u00f3rico</b> guarda las ventas y otro de tipo <b>Normal</b> guarda las existencias y lo que viene en camino. Vea <a href="#cu-01">CU-01</a>, <a href="#cu-02">CU-02</a> y <a href="#cu-08">CU-08</a>.</p>
  ${fig('s04-historicos', { 1: 'Nuevo Contenedor', 2: 'Un Contenedor', 3: 'Espacio que ocupa', 4: 'Cu\u00e1nto hay y de cu\u00e1ndo es', 5: 'Cargar y ver' })}
  <h3 class="sub">2. La importancia de los art\u00edculos</h3>
  <p>Dice cu\u00e1nta reserva guardar de cada uno. Los n\u00fameros son una regla de ejemplo. Vea <a href="#cu-25">CU-25</a>.</p>
  ${fig('s63-importancia', { 1: 'Los tres niveles', 3: 'Cambiar un art\u00edculo', 4: 'Guardar' })}
  <h3 class="sub">3. Las programaciones</h3>
  <p>La carga trae los datos cada d\u00eda y el c\u00e1lculo se hace despu\u00e9s. Vea <a href="#cu-04">CU-04</a> y <a href="#cu-15">CU-15</a>.</p>
  ${fig('s45-programar', { 1: 'Qu\u00e9 d\u00eda', 2: 'A qu\u00e9 hora', 3: 'A qui\u00e9n avisar', 5: 'Guardar' })}
</section>
${SECCIONES.map(([k, o, t, d]) => `
<section class="block casos" id="seccion-${k}">
  <h2>${t}</h2>
  <p class="lead">Ola ${o}. ${d}</p>${CASOS.filter(c => c.ola === o).map(caso).join('')}
</section>`).join('')}
<p class="nada" id="nada" hidden>Ning\u00fan caso coincide con lo que busca.</p>
${matriz}

<div class="foot">ECOREX &middot; Sistema de Tareas &middot; M\u00f3dulo Pron\u00f3sticos. ${AVISO}. Datos inventados: EMPRESA DEMO.</div>
</main>
</div>
<script src="capturas.js"></script>
<script src="js/manual.js"></script>
</body>
</html>
`;
writeFileSync(join(MAN, 'index.html'), ent(index));

const sim = `<!DOCTYPE html>
<html lang="es">
<head>
<meta charset="utf-8">
<meta name="viewport" content="width=device-width, initial-scale=1">
<title>Simulador de historias - Pron\u00f3sticos | ECOREX</title>
<link rel="stylesheet" href="css/simulador.css">
</head>
<body>
<div class="aviso" role="note">${AVISO}</div>
<div class="sim">
  <aside class="side">
    <div class="side-head">
      <div class="brand"><span class="logo">P</span><span>Simulador de Pron\u00f3sticos<small>Historias de usuario sobre la maqueta</small></span></div>
      <div class="brand-links"><a href="index.html">&#8592; Manual</a><span class="kbd"><kbd>&#8592;</kbd> <kbd>&#8594;</kbd> paso &middot; <kbd>espacio</kbd> reproducir</span></div>
    </div>
    <div class="stories" id="stories" aria-label="Historias"></div>
    <div class="story-info" id="story-info"></div>
    <ol class="steps" id="steps" aria-label="Pasos de la historia"></ol>
  </aside>
  <main class="main">
    <div class="narr"><span class="actor" id="actor"></span><div class="narr-body"><h1 class="step-t" id="step-t"></h1><p class="step-x" id="step-x"></p></div></div>
    <div class="viewport" id="viewport"><div class="frame" id="frame"><div class="stage" id="stage"></div><div class="ov" id="ov"></div><div class="done-badge" id="done-badge">&#10003; Historia completa</div></div></div>
    <div class="ctrl">
      <button class="btn" id="prev" type="button" title="Paso anterior (flecha izquierda)">&#8592;</button>
      <button class="btn play" id="play" type="button" title="Reproducir / pausar (espacio)">&#9654; Reproducir</button>
      <button class="btn" id="next" type="button" title="Paso siguiente (flecha derecha)">&#8594;</button>
      <button class="btn" id="replay" type="button" title="Repetir este paso">&#8635;</button>
      <div class="prog" id="prog" aria-label="Avance de la historia"></div>
      <label class="speed">Cada paso <input type="range" id="speed" min="1" max="10" step="1" value="3" aria-label="Segundos por paso"> <b id="speed-v">3 s</b></label>
    </div>
  </main>
</div>
<script src="capturas.js"></script>
<script src="js/historias.js"></script>
<script src="js/simulador.js"></script>
</body>
</html>
`;
writeFileSync(join(MAN, 'simulador.html'), ent(sim));

const his = HISTORIAS.map(h => ({ id: h.id, titulo: h.titulo, perfil: h.perfil, olas: h.olas, resumen: h.resumen, ficha: h.ficha, pasos: h.pasos.map(([cap, actor, titulo, texto, a, cu]) => ({ cap, actor, titulo, texto, a, cu: 'cu-' + n2(cu) })) }));
writeFileSync(join(MAN, 'js', 'historias.js'), '/* Historias del simulador. Generado con herramientas/armar.mjs */\nwindow.HISTORIAS = ' + escJs(JSON.stringify(his, null, 1)) + ';\n');

const md = `# Modulo Pronosticos - Resultados de los casos de uso

> SIMULACION - modulo en diseno, no construido. Las pantallas son una maqueta.
> Generado con \`manual/herramientas/armar.mjs\`: no editar a mano.

## 1. Como se recorrieron

Los ${CASOS.length} casos de \`CASOS-DE-USO.md\` se recorrieron en \`maqueta/maqueta-pronosticos.html\`, abierta como
archivo en Chrome a 1440x900. Sin servidor, sin base de datos y sin la aplicacion. Datos inventados (EMPRESA DEMO).

- **MAQUETA**: la pantalla ya existia y el caso se recorre completo.
- **AMPLIADA**: se agrego una pantalla o un control.
- **SOLO TEXTO**: no tiene pantalla.

## 2. Conteo por ola

| Ola | Casos | MAQUETA | AMPLIADA | SOLO TEXTO |
|---|---|---|---|---|
${OLAS.map(o => `| ${o[0]}. ${o[1]} | ${cuenta(c => c.ola === o[0])} | ${['MAQUETA', 'AMPLIADA', 'SOLO TEXTO'].map(e => cuenta(c => c.ola === o[0] && c.est === e)).join(' | ')} |`).join('\n')}
| **Total** | **${CASOS.length}** | **${cE('MAQUETA')}** | **${cE('AMPLIADA')}** | **${cE('SOLO TEXTO')}** |

## 3. Caso por caso

| CU | Caso | Ola | Actor | Estado | Que se agrego | Marcas | Vacios |
|---|---|---|---|---|---|---|---|
${CASOS.map(c => `| ${n2(c.n)} | ${c.t} | ${c.ola} | ${c.actor} | ${c.est} | ${c.mas || '-'} | ${[c.prop && '[PROPUESTA] ' + c.prop, c.ej && 'Regla de ejemplo: ' + c.ej.charAt(0).toLowerCase() + c.ej.slice(1)].filter(Boolean).join('. ') || '-'} | ${c.e.join(', ') || '-'} |`).join('\n')}

## 4. Vacios de la especificacion

"Pendiente": lo decide el usuario. "Regla de ejemplo": la maqueta usa esa y el usuario la cambia cuando quiera.
"Pasa a desarrollo": la responde el equipo al construir. El usuario prefirio no fijar ninguna regla por ahora.

| Codigo | Tema | Pregunta | Para | Que hace la maqueta | Decision |
|---|---|---|---|---|---|
${VACIOS.map(v => `| ${v.join(' | ')} |`).join('\n')}

## 5. Pantallas agregadas a la maqueta

${OLAS.map(o => [o, CASOS.filter(c => c.ola === o[0] && c.mas)]).filter(q => q[1].length).map(([o, l]) => `- **Ola ${o[0]}**: ${l.map(c => c.mas.charAt(0).toLowerCase() + c.mas.slice(1) + ' (CU-' + n2(c.n) + ')').join('; ')}.`).join('\n')}

## 6. Historias del simulador

| Historia | Titulo | Perfil | Olas | Pasos | Casos |
|---|---|---|---|---|---|
${HISTORIAS.map(h => `| ${h.id.toUpperCase()} | ${h.titulo} | ${PERFIL[h.perfil]} | ${h.olas} | ${h.pasos.length} | ${[...new Set(h.pasos.map(p => 'CU-' + n2(p[5])))].join(', ')} |`).join('\n')}
`;
writeFileSync(join(MAN, '..', 'RESULTADOS-CASOS.md'), plano(md));
console.log(CASOS.length + ' casos, ' + HISTORIAS.length + ' historias, ' + HISTORIAS.reduce((s, h) => s + h.pasos.length, 0) + ' pasos, ' + VACIOS.length + ' vacios. ' + ['MAQUETA', 'AMPLIADA', 'SOLO TEXTO'].map(e => e + ' ' + cE(e)).join(', '));
