# Auditoria de las simulaciones (maqueta Precios de Transferencia)

> **Aviso (2026-12-21).** Esta auditoria midio la forma de cada paso (una accion visible,
> cursor, actor). La auditoria de fondo, que contrasta manual, simulacion y requerimiento,
> esta en `AUDITORIA-CABO-A-RABO.md` y corrige varias afirmaciones de este documento (ver su
> seccion 5): las compuertas, el tipo de documento del XML, la semilla de formularios, el
> F-C3 de la historia h10 y el auditor de roles.

Fecha: 2026-12-14. Alcance: los 108 casos del "Simulador de casos" (`maqueta/js/sim.js`,
60 casos + 48 novedades, 426 pasos). Los mismos pasos alimentan las capturas del manual,
asi que cada falla tambien esta en `manual/simulador.html`.

## Premisa (criterio del usuario)

Una simulacion es valida solo si:

1. **Un paso = una accion visible de una persona** (clic, escribir, elegir o mirar).
2. **El cursor senala donde ocurre** la accion, en la pantalla que se esta viendo.
3. **El evento del titulo ocurre en pantalla** y su resultado se ve en un paso "Ver ...".
4. **Nada por detras**: ni funciones internas ni reloj adelantado sin un control visible.
5. **El punto de partida se declara y se muestra** (si viene de otro caso, se dice).
6. **Cada cambio de persona es su propio paso.**

## Como se midio

- Lectura automatica del codigo de cada paso (llamadas internas, cantidad de acciones,
  cambios de persona, lo que hace el `pre`).
- Corrida real paso a paso: antes de cada paso se comprobo si el elemento que senala el
  cursor existe y es visible.
- Comprobacion a ojo de NV-A01 en la maqueta.

## Resultado

| Nivel | Casos | Que significa |
|---|---|---|
| ROJO | 18 | El evento del caso (o parte de el) se hace por detras: no se ve en pantalla |
| AMARILLO | 37 | El evento se ve, pero hay saltos: pasos con 4+ acciones, dos personas en un paso, punto de partida oculto o atajo de "laboratorio" |
| VERDE | 53 | Pasos justos; solo les afecta la falla general |

**Falla general (afecta 93 de 108 casos, 170 de 426 pasos):** en el momento de ejecutar
el paso el cursor senala un elemento que todavia no esta en pantalla (por ejemplo, el
resultado que aparecera despues). Quien mira ve cambiar la pantalla sin ver donde se hizo
clic, y el resultado de ese paso nunca queda resaltado. Ademas, el `pre` (punto de partida)
no se muestra en ningun lado.

### ROJO: evento hecho por detras (18)

| Caso | Paso | Que pasa en realidad |
|---|---|---|
| NV-A01 Suspender | 5, 6 | "Intentar avanzar una tarea del tablero": nunca abre el tablero; mueve la tarea por funcion interna y solo sale un aviso. "Correr el worker 20 dias": reloj adelantado por codigo, sin control visible |
| NV-A04 Deshacer cancelacion | 4 | "Pasan 31 dias": cambia la fecha por codigo. Ademas arranca corriendo NV-A03 en silencio |
| NV-A06 Cerrar y entregar | 4 | "Pasan 31 dias": fecha cambiada por codigo |
| NV-B08 Devolver tarjeta | 2, 5 | "Arrastrar la tarjeta": no hay arrastre; funcion interna. El intento del cliente tambien |
| NV-D01 Doble clic | 1, 2 | El doble clic no se ve: se llama la funcion dos veces |
| NV-D05 Saltarse el orden | 2, 3 | Las peticiones se inyectan por codigo (valido como prueba de seguridad, pero debe decirse "peticion forzada" y mostrarse) |
| NV-E05 Razon social | 3 | "La socia aprueba y el gerente publica": dos personas y dos eventos en un paso. Arranca corriendo G09 en silencio |
| NV-F02 Firma electronica vencida | 1, 2 | Worker y paso de un dia por codigo; el cursor senala una cabecera que no esta en pantalla |
| NV-G01 Worker caido 10 dias | 1, 3 | Worker por codigo |
| NV-G02 Flujo disparado dos veces | 1, 2 | Caso banal: 2 pasos, todo por codigo, nada visible (el reintento se fabrica borrando el id de la tarea) |
| F01 Worker dispara flujos | 3 | Reloj adelantado por codigo |
| F02 Programacion | 1, 3 | "Disparar desde el menu contextual": el menu nunca se abre |
| F03 Tablero bloquea avanzar | 2 | "Arrastrar la tarjeta": funcion interna |
| F04 Flujo crea la tarea | 1 | Disparo por codigo |
| F06 Disenador de flujos | 3 | "Tocar la compuerta": funcion interna |
| H01 Cliente solo ve lo suyo | 4 | "Intentar crear un encargo": se llama la accion sin boton visible |
| H09 Cartera | 2 | "Adelantar el reloj 40 dias": por codigo |
| A08 Biblioteca v4 | 5 | "El gerente crea un encargo nuevo": corre los 12 pasos de A01 dentro de uno solo |

### AMARILLO: saltos (37)

- **Punto de partida oculto o inyectado** (sin mostrarse): C03, C04, C06, C07, C08, C10,
  D03, G03, G04, G06, G07, H04, H07, H08, A06, A07, NV-A02 (corre NV-A01 y adelanta
  **130** dias aunque el texto dice 40), NV-B03, NV-B04, NV-D04, NV-D06, NV-D08, NV-F01.
- **Pasos con 4 o mas acciones o en bucle:** A02 p4, C10 p4, G05 p3, G07 p1, H08 p3,
  NV-A02 p5, NV-D08 p1, NV-E03 p1 y p3, NV-E04 p1 y p2 (5 acciones cada uno).
- **Atajo de "laboratorio"** (NV-C01 a NV-C10): el archivo malo se "importa" con un boton
  de prueba (KDM-01...) en vez de subirlo en el formulario real del cliente. El resultado
  se ve, pero la novedad no ocurre en el flujo real.

## Correccion aplicada (2026-12-14)

Se aplico la correccion completa. Resultado: **108 de 108 casos cumplen la premisa y su
resultado esperado; 733 pasos, 0 fallas** en el auditor estricto (antes: 94 casos con 325
fallas). El auditor queda dentro de la maqueta (`M.auditarCaso`, `M.auditarTodo` en
`maqueta/js/sim.js`) para que nadie vuelva a meter pasos falsos.

### Que revisa el auditor en cada paso

| Regla | Como se comprueba |
|---|---|
| Una accion por paso | Cuenta los verbos (clic, clic derecho, escribir, elegir, ir a, abrir, cambiar de persona, arrastrar, reloj, cerrar). Solo se permite "escribir/elegir y confirmar" en un mismo paso |
| Cambio de persona aparte | "Entrar como..." no puede ir con otra accion |
| Nada por detras | Rechaza llamadas a funciones internas, acciones sin boton, valores puestos en campos sin teclear y fechas cambiadas por codigo |
| El cursor senala algo real | Antes de ejecutar, el control que se toca debe estar visible en la pantalla |
| El resultado se ve | Despues de ejecutar, el resultado del paso (o el aviso del sistema) debe estar visible |
| Punto de partida declarado | Si el caso arranca de un estado distinto al base, debe decirlo en su paso 0 "Asi arranca" |
| Veredicto | El caso debe terminar en CUMPLE contra su resultado esperado |

### Cambios en el simulador

1. **Paso 0 "Asi arranca"**: cada caso muestra su punto de partida (30 casos lo declaran;
   los demas arrancan del estado base y lo dicen).
2. **Dos tiempos por paso**: el cursor va al control que se toca, se ve el clic, y despues
   queda sobre el resultado o el aviso del sistema hasta el paso siguiente.
3. **Controles visibles nuevos**:
   - **Reloj de la maqueta** (chip de la fecha en la cabecera): adelanta N dias (o 0 para
     correr el worker hoy) y muestra lo que disparo el worker.
   - **Arrastrar tarjetas** en el tablero con eventos reales de arrastre (F03, NV-A01, NV-B08).
   - **Menu contextual** real con clic derecho (A05).
   - **"Cargar archivo"** en "Archivos recibidos del cliente" (reemplaza el laboratorio de
     botones KDM): se elige el archivo por su nombre en un selector.
4. **Prueba tecnica visible**: lo que en la vida real llega sin pasar por un boton (doble
   envio por red lenta, peticion forzada por URL, otra sesion que guarda al mismo tiempo,
   reintento de un disparo, sesion vencida) se muestra en una consola "Prueba tecnica:
   peticion directa" con la peticion y la respuesta del sistema. Se usa en NV-B08, NV-D01,
   NV-D02, NV-D05, NV-D07, NV-F04, NV-G02 y H01.

### Como quedaron los ROJOS

| Caso | Ahora |
|---|---|
| NV-A01 | Se cierra la ficha, se va al tablero y se arrastra la tarjeta (el tablero la rechaza); el reloj avanza 20 dias a la vista; el cliente entra en su propio paso |
| NV-A04, NV-A06 | "Pasan 31 dias" con el reloj; el arranque desde NV-A03 se declara |
| NV-B08 | Arrastre real de la tarjeta; el intento del cliente es una prueba tecnica visible |
| NV-D01, NV-D05 | Doble envio y peticion forzada en la consola tecnica |
| NV-E05 | 12 pasos, una persona y un evento por paso; arranque desde G09 declarado |
| NV-F02, NV-G01 | Reloj visible (1 dia, 0 dias = correr el worker hoy) |
| NV-G02 | Se cambia a "Mi empresa", se abre la programacion y se dispara; el reintento es una prueba tecnica; se mira el tablero (una sola tarjeta) |
| F01, F02, F03, F04, F06, H01, H09, A08 | F01 y H09 con el reloj; F02 y F04 abren la programacion en el Programador y pulsan "Disparar ahora"; F03 arrastra la tarjeta; F06 hace clic en la compuerta del disenador; H01 entra por el portal del cliente y el intento de crear un encargo es una prueba tecnica; A08 repite a la vista los pasos de A01 |

NV-A02 ahora dice 130 dias, igual a lo que hace. Con ese reloj solo una programacion
(CbC) vence durante la suspension; el caso muestra esa lista y la decision, sin el paso
falso de "omitir las demas".

### Manual

El simulador del manual (`manual/simulador.html`) se recapturo completo: cada paso de un
caso tiene su captura "donde se actua" (marca en el control) y "que paso" (marca en el
resultado, con el texto del aviso del sistema cuando lo hay), mas el paso 0 y el veredicto.

### Pendiente menor

Las historias de usuario y la temporada completa del manual (no los casos) se arman con su
propio guion de capturas. Cada captura recrea su pantalla y algunas usan atajos internos
para llegar a ella (por ejemplo, abrir una programacion). No muestran saltos de evento,
pero no pasan por este auditor.

## Actualizacion 2026-12-18: menu del sistema y portal del cliente

Tras mover Tablero, Programacion, Flujos y Formularios a su lugar del menu de ECOREX y
convertir el portal del cliente en una pagina propia de 3 pasos, los casos del cliente
entran por los botones de los pasos (ya no abren la ficha por atajo). Auditor estricto:
**108 de 108 casos, 734 pasos, 0 fallas**; ningun caso del cliente abre la ficha por
detras. Manual recapturado: 1228 capturas, 0 faltantes, 0 huerfanas.

## Actualizacion 2026-12-18 (2): inicio de la simulacion

La maqueta abre en una pantalla propia, el **Inicio de la simulacion**, que no es parte de
ECOREX. Alli se elige como entrar (la firma por rol o el cliente) y estan las herramientas de
la maqueta (tipo de empresa Firma o Mi empresa, reloj, pegar un enlace y simulador de casos).
En los casos, cambiar de persona, de tipo de empresa o pegar un enlace pasa por el boton
**Inicio de la simulacion** de la barra amarilla y la opcion elegida (verbos `X.user`,
`X.modo` y `X.enlace`, un paso cada uno). Auditor estricto: **108 de 108, 734 pasos, 0 fallas**.
Manual recapturado: 1229 capturas (nueva `s00-inicio`), 0 faltantes, 0 huerfanas.

## Actualizacion 2026-12-19: el cliente dentro de ECOREX con menu reducido

El cliente ya no cae en una pagina suelta: entra al entorno de ECOREX (riel, menu lateral y barra
superior) con un menu reducido a lo suyo: Mis encargos, Entregables y Calendario de vencimientos.
H01 ahora verifica que el menu de la firma no se vea y que el del cliente tenga 3 opciones; el
caso nuevo **H11** recorre Entregables y Calendario y verifica que no aparezca nada de otros
clientes. Auditor estricto: **109 de 109, 738 pasos, 0 fallas**. Manual recapturado: 1236
capturas (nueva `s14-cliente`), 0 faltantes, 0 huerfanas.

## Actualizacion 2026-12-19 (2): calendario del cliente con vistas

El Calendario de vencimientos del cliente pasa de tabla a calendario con vistas **Mes, Semana,
Dia y Lista** (anterior, siguiente, Hoy; festivos marcados; clic en un dia o evento abre la vista
Dia con el detalle y "Abrir el encargo"). Eventos: cada obligacion con su fecha ante la DIAN y el
inicio del proceso ("La firma le pide su informacion"). H11 recorre las cuatro vistas, un paso por
accion visible. Auditor estricto: **109 de 109, 742 pasos, 0 fallas**. Manual recapturado: 1240
capturas, 0 faltantes, 0 huerfanas.

## Actualizacion 2026-12-19 (3): un cliente con varios encargos

Un encargo es un cliente y un ano gravable; un cliente tiene varios con el tiempo. EMPRESA DEMO
ahora tiene el ano 2025 en curso, el 2024 presentado, una correccion voluntaria del 2024 (fecha
acordada con la firma) y una empresa de su grupo (DEMO ENVASES ANDINA S.A.S., NIT propio y fecha
propia). Su inicio es mixto: arriba la franja **Proximos vencimientos** (cada fecha abre su
encargo) y abajo **En curso** y **Anos anteriores**. Los casos del cliente apuntan a su encargo
2025 por id; A04, H01, H11 y NV-E01 ajustan sus conteos; caso nuevo **H12** (franja, correccion y
2024 presentado). Auditor estricto: **110 de 110, 746 pasos, 0 fallas**. Manual recapturado: 1246
capturas, 0 faltantes, 0 huerfanas.

## Actualizacion 2026-12-19 (4): revision visual de cada rol de cliente

Se reviso con capturas reales de navegador la vista de Mario (C-ADM), Paula (C-COL), Elena
(C-ADM, primer ingreso) y Tatiana (C-ADM, todo aceptado) en Mis encargos, Entregables y
Calendario. Corregido: iconos de archivo gigantes en Entregables; formularios de otra persona sin
atenuar (la animacion de entrada pisaba la opacidad); chip fijo "AG 2025" en el encabezado del
cliente; botones de los pasos 2 y 3 que parecian activos antes de tiempo (ahora "Ver el paso");
la fecha acordada de la correccion se describia como fecha de la DIAN; plurales "(s)"; codigos
internos en los nombres de archivo; orden de Entregables igual al inicio. Auditor estricto:
**110 de 110, 0 fallas**. Manual recapturado: 1246 capturas, 0 faltantes, 0 huerfanas.

## Actualizacion 2026-12-19 (5): la maqueta en el celular

En pantallas angostas la pantalla de inicio cortaba la columna de clientes, la barra de
simulacion escondia el boton "Inicio de la simulacion" y el menu del cliente desaparecia
(el sidebar se oculta bajo 1100 px). Ahora: inicio en una columna, barra compacta con el boton
siempre visible, menu del cliente como pestanas (Mis encargos, Entregables, Calendario) y
contenido ajustado al ancho. En el primer ingreso de Elena se ve el encargo que la espera.
Los cuatro clientes medidos a 375 px: nada se sale de la pantalla. Auditor estricto:
**110 de 110, 0 fallas**.

## Actualizacion 2026-12-19 (6): perfiles de cliente en blanco en el celular

El viewport fijo de 1280 px impedia el ajuste de celular y el navegador del telefono mezclaba
archivos en cache de versiones distintas. Ahora cada css/js lleva version, el inicio y el
cliente usan el ancho del telefono, los datos guardados viejos se borran una vez y un error
se muestra con un boton para reiniciar. Auditor estricto: **110 de 110, 0 fallas**.

## Actualizacion 2026-12-19 (7): simulaciones alineadas a la division de roles

Regla nueva del auditor: cada accion se registra con el rol de quien la hace. Si la accion es de
otro carril (metodologia, gestion del encargo, elaboracion, calidad, cliente; nota 10 del vault)
y el sistema no la bloquea a la vista, el paso falla con "rol: ...". Las pruebas de bloqueo y las
peticiones directas (X.forzar) siguen valiendo. Hallazgos corregidos: B01 (la metodologa editaba
un vinculado: ahora es el documentador) y G02 (la socia llenaba el F-C3: ahora lo guarda el
documentador antes de la verificacion). Cada cambio de persona se nombra igual en todos los casos:
"Ahora entra <nombre> (<rol>)". Casos nuevos: H13, H14 y H15 (colaboradora del cliente) y G11 y
G12 (calidad); la colaboradora queda con 4 casos y calidad con 5 propios. Auditor estricto:
**115 de 115, 0 fallas de pasos y 0 de roles**.

## Actualizacion 2026-12-19 (8): cruce del manual contra sus pantallas

Pregunta del usuario: si las simulaciones rellenan pasos con pantallas que no son la verdad de lo
que relata el manual. Cruce por programa (solo lectura, scripts locales): (1) cada control o estado
que el texto de un paso nombra debe estar en la pantalla capturada de ese paso; (2) cada leyenda
debe corresponder, en orden, a la marca que el driver dibujo (su selector) y, si es una etiqueta,
al texto real del elemento; (3) en las 2008 pantallas de las simulaciones, las marcas de cada
captura deben ser las acciones de sus pasos. Hallazgos y correccion en el manual: 7 leyendas
"Aceptar" donde el boton dice "Guardar" (h6-01, h6-09, h5-02, h5-05, h8-03, h9-15, h9-06); 2
"Guardar" donde dice "Invitar" (h5-16, h5-17); "Agregar vinculado" por el boton real "+ Vinculado"
(h2-08); CU-19 paso 5 afirmaba el estado Respondida con la pantalla previa a guardar: ahora pulsa
Guardar y un paso nuevo (h5-06) muestra la observacion Respondida; CU-35 paso 1 y CU-13 paso 1
describen lo que la pantalla muestra (el resultado del clic o de la eleccion); CU-48 usa los
nombres del menu. Resultado: 154 pasos, 102 terminos, 0 falsedades; 6 avisos de notacion
(ruta "Mis procesos > X" escrita con ">" y en pantalla con "/"; "Le falta(n) N"; plural de
Desactualizado). El paso 2 de CU-07 no tiene captura propia: remite al caso automatico B01.

## Actualizacion 2026-12-20 (13): ola D, entregables y operacion

- XML 1125: la lista R1125 revisaba la matriz, no el archivo. Ahora el archivo descargado (o
  traido de otro sistema) pasa 15 chequeos (`OPERACION.md`). Al construirlo aparecio un error
  del propio generador de la maqueta: documento 43 e ID tributario para todos los vinculados,
  incluida la zona franca colombiana. Corregido en `doc.js`; los 13 encargos de la semilla
  pasan los 15 chequeos.
- Hora: la bitacora solo guardaba la fecha. Ahora guarda la hora y se ve en hora Colombia o
  UTC; el caso OP05 prueba que el plazo se cuenta con la fecha colombiana.
- Suplencias: antes cualquier usuario con rol de socio aprobaba cualquier emision. Ahora solo
  el socio del encargo o su suplente vigente; la semilla trae un segundo socio.
- Celular: aprobacion con enlace personal, confirmacion simulada y bitacora.
- Edicion simultanea: ya estaba (NV-D02); no se duplico.
- Casos: 10 nuevos (OP01-OP10). Total 174. Auditor de pasos y roles: 0 fallas.

## Actualizacion 2026-12-20 (12): ola C, informe maestro y pais por pais con contenido

Brecha que el usuario pidio cerrar: el informe maestro y el pais por pais eran solo una tarjeta de
obligacion y un flujo. Ahora tienen pestana propia en la ficha (`maqueta/js/maestro.js`).

- Informe maestro: bloques IM-1 a IM-5 con el insumo que exige cada uno; sin insumo no se redacta.
  Idioma ingles con traduccion oficial a 20 dias habiles; un solo informe del grupo.
- Pais por pais: rol de la entidad (num. 1, 2 o 3 del DUR) frente al umbral; tabla por jurisdiccion
  validada antes del XML; notificacion en el F120 o por correo. Diseno en `MAESTRO-CBC.md`.
- Casos: 10 nuevos (IM01-IM05, CB01-CB05). Total 164. Auditor de pasos y roles: 0 fallas.
- Hallazgo del cruce (ola B): en los casos, la captura despues de un paso tambien marcaba el control
  del paso siguiente aunque ese paso fuera de solo mirar, y esa marca no tenia accion que la
  explicara (51 avisos "acciones vs marcas", 41 de ellos en casos anteriores a la ola B). Corregido
  en el driver de capturas: la marca del siguiente control solo se dibuja si ese paso actua. Quedan
  11 avisos, todos en la captura inicial (-00) de casos cuyo primer paso es de solo mirar: la
  captura senala lo que ese paso dice que hay que mirar. No es un error del manual.
- Cliente multinacional complejo: se uso FARMA DEMOSTRATIVA (matriz colombiana, tres
  jurisdicciones, informe maestro completo) en lugar de crear un encargo nuevo, para no mover los
  conteos de la grilla que verifican otros casos.
- Sigue simulado: lectura de la MAT para los productos, redaccion con IA, XML y correo. El contenido
  exacto de las casillas 37 a 44 y la estructura del XML quedan [Verificar].

## Actualizacion 2026-12-20 (11): ola B, las reglas de la nota 13 se cumplen en pantalla

Brecha que el usuario pidio cerrar: la nota 13 del requerimiento tiene reglas que la maqueta no
citaba ni hacia cumplir. Se implementaron 31 en un modulo aparte (`maqueta/js/reglas.js`) que
extiende parametros, ficha, matriz, analisis, documento, portal y calendario.

- Cada regla vive donde el usuario la encuentra y cita su codigo RN-PT-nn en la pantalla, el
  aviso o la bitacora. Tabla regla -> pantalla -> caso en `REGLAS-NOTA13.md`.
- Casos: 25 nuevos S01-S25. Total 154. Auditor de pasos y de roles: 0 fallas a 1440x900.
- Hallazgos al probar: (1) marcar un alcance contratado de mas no quedaba, porque el recalculo
  solo conserva lo manual si ya estaba en el alcance; corregido. (2) La R1125-15 bloqueaba el
  paquete de SERVICIOS PRUEBA y rompia el caso E06 (cambio de rango); queda como Revisar, no
  bloquea, y la resuelve la verificacion cruzada (RN-PT-81). (3) La copia a otro ano dejaba la
  grilla sin la fila nueva a la vista; ahora abre la ficha del encargo copiado.
  (4) La temporada completa ya no llegaba a publicar: su encargo es de un grupo sin matriz
  documentada (RN-PT-33) y paga a un vinculado en Bahamas (JNC) sin documentar (RN-PT-74). Es
  lo que la norma exige, asi que la temporada gano 4 pasos en que Diego documenta el grupo y la
  contraparte; vuelve a llegar a Presentado.
- Manual: historia H14 (22 pasos) y CU-56 a CU-64; recaptura completa.
- Sigue siendo simulado y la pantalla lo dice: la lectura OCR (cifras y confianza), el
  antimalware (archivo de prueba) y la sugerencia de la IA.

## Actualizacion 2026-12-19 (10): ola A, los formularios del cliente son los del requerimiento

Brecha que el usuario pidio cerrar (de la lista "que le faltaria a un auditor"): la maqueta traia
4 formularios genericos (F1 datos y grupo, F2 vinculados y operaciones, F3 estados financieros,
F4 funcional) que no eran el catalogo de la nota 09 (F1 analisis funcional 2.1-2.12, F2 riesgos
2.13 con 40 riesgos en 7 familias, F3 competencia y mercado, F4 financiamiento en 10 bloques del
art. 118-1, F5 sin definir, F6 grupo / maestro, MAT de 10 hojas, F-C3 interno).

- Hecho: `forms.js` reescrito al catalogo; cada campo con clave estable formulario.seccion.campo
  y destino en el documento; F5 marcado PROPUESTA en pantalla (decision D1 del requerimiento
  sigue abierta); F5 y F6 No aplica automaticos con reactivacion por gerente o socio y motivo;
  C-ARR exige solo los que aplican. Ver `CATALOGO-FORMULARIOS.md`.
- Casos: 20 remapeados (C01-C04, C06-C10, D03, F04, F07, G04, H06, H13-H15, NV-D01, NV-D08,
  NV-G05) y 14 nuevos (R01-R03, M01-M02, N01-N03, P01-P02, Q01-Q02, T01, U01). Total 129.
  Auditor de pasos (1 paso = 1 accion visible, cursor con sitio, resultado visible) y de roles
  (cada accion la hace quien puede): 0 fallas a 1440x900.
- Hallazgo propio al remapear: la MAT de EMPRESA DEMO estaba "Enviada" con datos vacios (la
  semilla vieja solo tenia estado). Corregido con `M.seedForms`: lo que la maqueta trae Enviado
  o Aceptado viene diligenciado con los datos de ejemplo.
- Manual: historias H3-H6 y temporada reescritas; H13 nueva (16 pasos) y CU-49 a CU-55; se
  recapturo todo y se volvio a correr el cruce manual <-> pantallas.
- Sigue siendo simulado y la pantalla lo dice: el Excel de la plantilla (10 hojas) y la lectura
  de celdas; los factores de control del F2 (1 / 0,6 / 0,3) son propuesta de la maqueta.

## Actualizacion 2026-12-19 (9): trazabilidad contra el requerimiento (que es real y que es simulado)

Pregunta del usuario: si la maqueta cumple el objetivo o si se inventaron modulos, modales y reglas.
Cruce contra las notas de la Capa 12 del vault:

- Reglas: maqueta y manual citan 46 RN-PT; las 46 existen en el vault. 34 vienen de la nota 13
  (requerimiento) y 12 (RN-PT-100 a 111) las propuso este proyecto en la nota 22 para las novedades
  (transiciones de estado: suspender, cancelar, reabrir, corregir, No aplica, revertir compuerta).
  Reglas inventadas sin respaldo: 0. Reglas de la nota 13 sin citar por codigo: 37; de ellas estan
  implementadas sin cita V1/V2 de la matriz, JNC, dias habiles y festivos, tabla de rango de 5 filas,
  fuente y fecha de los parametros y "mismo hallazgo en 3 encargos"; no se simulan antimalware real,
  OCR con confianza, marca de agua BORRADOR, unidad de entidad, commodities ni servicios intragrupo.
- Proceso: las 5 compuertas de la nota 10 (C-ADM, C-ARR, C-COL, C-EMI, C-EXT) y las 3 fases
  (puesta en marcha, recoleccion, elaboracion-calidad-emision) estan en los 48 casos de uso; los
  estados del Anexo B del ERS se usan en formularios, observaciones, nodos, entregables, hallazgos y
  compuertas; el encargo usa 7 columnas de tablero mas Suspendido y Cancelado.
- Piezas: las 10 "piezas claramente nuevas" de la nota 11 (sujecion, calendario por NIT, rango,
  HDC y desactualizacion, biblioteca, V1-V3 y 1125, calidad PRO-RAL-01, cotejo AL-DI y residuos,
  expediente RI-nn, calculadora de exposicion, portal del cliente) tienen pantalla y caso.
- Modulos del sistema: 000131 (formularios), 000291 (flujos) y 000636 (administrar actividades)
  existen en el inventario. PRY-0071, PRY-0042 y PRY-0060 son codigos de ejemplo del prototipo
  (PRY-0071 alli es "Portal de proveedores"): identificadores de muestra, no modulos.
- Modales: 36, todos de piezas de la nota 11 o herramientas de la maqueta rotuladas como tales
  ("Prueba tecnica", "Reloj de la maqueta", "Pegar un enlace").
- Que es simulado y lo dice la pantalla: DIAN, correos, IA, antivirus, archivos y SHA-256. La logica
  (sujecion, vencimientos, rango, validaciones, compuertas, segregacion de roles) corre de verdad en
  el navegador y los 115 casos la verifican por el estado de los datos, no por la imagen.

## (14) 2026-12-22 - Controles de la emision

- Motivo: paso 2 de `AUDITORIA-CABO-A-RABO.md` (temas 3.1 a 3.4 y 3.13).
- Casos reescritos (18): E03, E04, S20, NV-C07, G02, G03, G04, G05, G07, H08, NV-D05,
  NV-F03, NV-D03, S10, IM01, IM02, IM04, OP05.
- Casos nuevos (7): CE01 a CE07 (C-AM aprobada y rechazada, C-EXT autorizada y rechazada,
  C-EMI que vuelve a Pendiente, bloqueo por rol en pantalla, enlace vencido). Total 181.
- La tabla de roles del auditor ahora es la misma que aplica la maqueta (`controles.js`).
- Auditor de pasos y roles: 181 casos, 0 observaciones. Corrida: 181 de 181 cumplen.
- El manual no se recapturo en esta ronda (aviso de vigencia en `manual/index.html`).

## (15) 2026-12-22 - Bloque de norma

- Motivo: paso 3 de `AUDITORIA-CABO-A-RABO.md` (temas 3.5 a 3.7 y 3.10).
- Casos nuevos (10): NR01 a NR10 (plazo y forma de la notificacion del pais por pais, base y
  minimo de la sancion, reducciones por conducta, prestamo sin principal, sujecion
  preliminar, plantilla del cliente con diferencias, lista de jurisdicciones 2024). Total 191.
- Casos ajustados: H08 (el pais por pais queda notificado con el acuse de la DI), F02 (la
  programacion de la notificacion parte de 45 dias antes de la declaracion), G04 (la
  reduccion es la del art. 640), B03 y textos de S03, S16, N01 y NV-G02.
- Auditor de pasos y roles: 191 casos, 0 observaciones. Corrida: 191 de 191 cumplen.
- El manual no se recapturo en esta ronda.

## (16) 2026-12-22 - Bloque del portal del cliente

- Motivo: paso 4 de `AUDITORIA-CABO-A-RABO.md` (tema 3.8, hallazgos S2-01 a S2-12).
- Casos nuevos (7): PC01 a PC07 (F4 con solo encabezado, C-ARR con un aceptado sin
  contenido, brecha solo donde cabe, brecha admitida a la vista de la socia, brecha no
  admitida con devolucion acotada, colaboradora por encargo, cifras que escribe el cliente).
  Total 198.
- Casos ajustados: C05 (la firma ya no invita terceros; el acceso del externo vence), C06 (la
  brecha queda propuesta), C09 (el cliente no ve el nombre de otro cliente; la firma si),
  H03 (contrasena y segundo factor propio), H05 (invitacion por encargo), NR08 (las cifras
  salen de la matriz, no del F1) y NV-D01 (su estado inicial tenia aceptados sin contenido).
- Semilla: ya no trae formularios Aceptados sin contenido; se comprobo encargo por encargo.
- Auditor de pasos y roles: 198 casos, 0 observaciones. Corrida: 198 de 198 cumplen.
- Tropiezo de la ronda: un parche borro por error un tramo de `sim.js` (marcador de fin
  equivocado); se detecto al cargar, se restauro del ultimo commit y se reaplico. No llego
  a ningun commit.
- El manual no se recapturo en esta ronda.

## (17) 2026-12-22 - Regeneracion del manual

- Motivo: el usuario pidio parar las correcciones y regenerar el manual con lo corregido
  en los pasos 2, 3 y 4 de `AUDITORIA-CABO-A-RABO.md`.
- Guiones fuera del repo actualizados: temporada (124 a 136 pasos) e historias h2, h4, h5,
  h6, h8, h9, h10, h11, h14 y h15. Antes de capturar se corrieron en seco hasta que las 17
  simulaciones llegaron al final, y se leyeron los avisos del sistema paso a paso para
  descartar bloqueos silenciosos.
- Bloqueos silenciosos que aparecieron y se corrigieron en el guion: h10 decia "emision
  aprobada" pero el sistema respondia "C-EMI bloqueada" (la socia no puede guardar el F-C3
  y el paquete estaba desactualizado); h9 atribuia el bloqueo solo al residuo cuando la
  compuerta lista seis pendientes; h6 pedia quitar un anexo que no existia.
- Recaptura: temporada 136 de 136, historias 224 de 224, 198 de 198 casos cumplen; 2.075
  capturas.
- "Por que": 215 entradas; se renumeraron y reescribieron las de t1 y 10 historias.
- Cruce leyendas contra marcas: 0 desajustes de cantidad en los 72 casos de uso.

## (18) 2026-12-22 - Bloque de novedades

- Motivo: el usuario eligio "Novedades" (paso 6 de `AUDITORIA-CABO-A-RABO.md`, tema 3.12):
  que cada novedad muestre a la persona correcta resolviendo el problema.
- Casos reescritos: NV-A05, NV-B04, NV-B05, NV-C03, NV-C04, NV-C05, NV-C06, NV-C10,
  NV-E03, NV-F01 y NV-G05. Ajustados: NV-A02, NV-A03, NV-C11, NV-D07, NV-E05 y los que
  importan la matriz (NV-C01, C02, C07, C08, C09).
- Cambio de actor: las cargas las hace el cliente desde su portal; la firma importa y
  decide. La respuesta de la DIAN y el acuse de la correccion los carga el cliente.
- Pasos nuevos que antes no existian: corregir de verdad antes de volver a emitir (celda,
  seccion u operacion), revision de calidad de la version nueva, C-EMI y publicacion de la
  correccion de la DI, decision escrita de la socia al reanudar.
- Un error propio durante el bloque: un parche borro un tramo de `novedades.js`. Se
  reconstruyo rehaciendo todos los parches desde git en memoria y comparando archivo por
  archivo; despues se corrieron los 198 casos.
- Resultado: 198 de 198 cumplen; auditor de pasos y roles, 0 fallas (a 1440x900; a 1024
  el menu lateral se oculta y varios casos fallan por eso, no por la maqueta).
- Recaptura completa: temporada 136, historias 224, casos 3.106 pasos; 2.160 capturas. Un
  caso (S17) se repitio por un corte del servidor local.
- "Por que": 215 entradas; 14 reescritas paso a paso y 10 ajustadas.
- Cruce leyendas contra marcas: 0 desajustes en los 72 casos de uso.

## (19) 2026-12-22 - Bloque de declaracion y analisis

- Motivo: el usuario eligio "Declaracion y analisis" (paso 5 de `AUDITORIA-CABO-A-RABO.md`,
  tema 3.9), con dos decisiones: el XML 1125 entra al sistema alineado al anexo tecnico, y
  el ajuste a la mediana es una propuesta por indicador que una persona confirma.
- Casos nuevos (8): D05, D06, D07, D08, E07, E08, E09 y G13. Reescritos: D02, D04, E01,
  E05 y OP03. Ajustados: S14, OP01, OP02 y NV-B05 (un paso mas: la casilla 66 del egreso o
  el NIT del vinculado de zona franca).
- Pasos nuevos que antes no existian: responder la casilla 88, abrir la tabla del formato
  casilla por casilla, confirmar el ajuste (y volver a confirmarlo cuando cambia el rango),
  declarar con motivo que un vinculado no tiene identificacion fiscal.
- Lo que dejo de ser cierto y se quito: "15 de 15 chequeos sin errores" sobre una
  estructura propia; el ID tributario real mostrado como error; el ajuste con una sola
  formula; "no es el CUARTIL de Excel".
- Temporada: de 136 a 143 pasos. Historias: H7 de 11 a 15 pasos, H8 de 8 a 10, H16 con los
  textos y marcas del chequeo nuevo (230 pasos en las 16).
- Resultado: 206 de 206 cumplen; auditor de pasos y roles, 0 fallas (a 1440x900).
- Recaptura completa: temporada 143, historias 230, casos 3.226 pasos; 2.245 capturas.
- "Por que": 223 entradas; reescritas la temporada (pasos 78 a 91 y 119 a 126), H7, H8 y
  H16, y 13 casos; 8 entradas nuevas.
- Cruce leyendas contra marcas: 0 desajustes en los 72 casos de uso.
- De paso: la tabla de la matriz y la de vinculados desbordaban la ficha con las columnas
  nuevas; se ajustaron los anchos y se comprobo pestana por pestana en los 13 encargos.

## (20) 2026-12-22 - Bloque de la temporada

- Motivo: el usuario eligio "Temporada" (paso 7 de `AUDITORIA-CABO-A-RABO.md`, tema 3.14),
  con dos decisiones: el calendario de un ano normal (marzo a septiembre) y el ajuste a la
  mediana a la vista de la socia y del cliente en su portal.
- Temporada: de 143 a 166 pasos. El reloj avanza con 18 saltos (del 2 de marzo al 8 de
  septiembre) y cada uno muestra lo que hizo el proceso diario. Ya no hay "pasan 10 dias".
- Pasos nuevos que antes no existian: la tarjeta que aparece cuando el flujo llega a su
  fecha, el soporte del grupo tomado del expediente, el paquete del 1125 con el ajuste, la
  verificacion detenida por paquete desactualizado, la socia viendo el ajuste, el cliente
  viendo el resultado y dejando constancia, la tarea de RUT y firma electronica.
- Lo que dejo de ser cierto y se quito: todo el trabajo en un solo sabado; los flujos
  disparados al activar; el organigrama "por correo"; el hallazgo que citaba el informe
  maestro; los capitulos aprobados por dentro en un solo paso; dos prestamistas distintos.
- Historias: h2, h5, h11 y h14 ajustadas (230 pasos en las 16). En h11 el reloj ya no
  retrocede y el encargo presentado no reaparece.
- Casos nuevos (4): TP01, TP02, TP03 y TP04.
- Resultado: 210 de 210 cumplen; auditor de pasos y roles, 0 fallas (a 1440x900).
- Recaptura completa: temporada 166, historias 230, casos 3.277 pasos; 2.298 capturas.
- "Por que": 227 entradas; la temporada reubicada por titulo (122 pasos explicados de
  166), 27 explicaciones nuevas o reescritas, 4 entradas nuevas de casos y las de h2, h5 y
  h11 corregidas.
- Cruce leyendas contra marcas: 0 desajustes en los 72 casos de uso.
- Revision visual: se recorrieron las 2.298 capturas buscando iconos fuera de tamano; habia
  tres sitios (reloj, entregables del portal, soporte del grupo) y se corrigieron antes de
  la recaptura final.
- Pendiente: historia h15 (maestro y pais por pais), biblioteca sin aprobacion del socio y
  recuadro "por que" de cuatro casos de uso.

## (21) 2026-12-22 - Bloque del informe maestro, el pais por pais y la biblioteca

- Motivo: el usuario eligio "Maestro y pais por pais" (hallazgos S6-19 y S6-18 de
  `AUDITORIA-CABO-A-RABO.md`).
- Historia h15: de 16 a 30 pasos, sobre INDUSTRIAS MUESTRA. Lo que dejo de ser cierto y se
  quito: redactar el IM-1 con el F6 del cliente sin enviar; la notificacion de una
  sustituta que presenta, llenada con el nombre de su matriz; la tabla con un solo pais; el
  requerimiento de traduccion con fecha de octubre cuando la maqueta esta en julio; los
  pasos que hacian tres cosas a la vez.
- Historias h2 y h12: la version de la biblioteca queda en aprobacion y la publica la
  socia. 248 pasos en las 16 historias (antes 230).
- Temporada: 166 pasos, sin cambios. Corregido el guion del F6 (conserva la entidad que el
  cliente escribio).
- Casos: 11 ajustados y 8 nuevos (BB01, BB02, IM06, MC01 a MC05). Total 218.
- Resultado: 218 de 218 cumplen; auditor de pasos y roles, 0 fallas (a 1440x900).
- Recaptura completa: temporada 166, historias 248, casos 3.380 pasos; 2.376 capturas.
  Se retiraron 3 capturas que ya no se usan.
- "Por que": 235 entradas; h15 completa, h2 y h12 reubicadas, 8 entradas nuevas y las de
  A08, G10, IM01, IM03, IM04, CB02, CB04 y CB05 corregidas.
- Cruce leyendas contra marcas: 0 desajustes en los 72 casos de uso.
- Revision visual: 2.376 capturas recorridas, 0 iconos fuera de tamano.
- Pendiente: recuadro "por que" de cuatro casos de uso, severidad D y etapas posteriores a
  Presentado; tema 3.11.

## (22) 2026-12-22 - Bloque de calidad, estados y roles

- Motivo: el usuario eligio "Calidad, estados y roles" (tema 3.11 de
  `AUDITORIA-CABO-A-RABO.md`), con tres decisiones: la capa del hallazgo solo como codigo,
  el cierre lo firma la socia y los cuatro roles que faltaban.
- Temporada: de 166 a 171 pasos. Pasos nuevos: informe de revision 1 (con el hallazgo
  abierto), informe de revision 2 (ya cerrado), "Entregado y con todos los acuses", "Cerrar
  el encargo" y "Encargo cerrado". Lo que dejo de ser cierto y se quito: la temporada
  terminaba en "Presentado" sin que nadie cerrara el encargo.
- Historia h10: 17 pasos. Se reordeno porque pasaba el ensayo sin que la emision quedara
  aprobada: la verificacion se detenia con el paquete de la declaracion desactualizado.
  Ahora guarda el analisis y regenera el paquete antes de verificar, Calidad emite el
  informe y la socia aprueba.
- Historia h11: 19 pasos; la socia cierra el encargo al final. 252 pasos en las 16.
- Casos: 7 ajustados (G01, G02, G08, G10, H08, NV-B03, NV-B04) y 21 nuevos (CA-01 a CA-05,
  ES-01 a ES-04, RL-01 a RL-12; tres por cada rol nuevo). Total 239.
- Resultado: 239 de 239 cumplen; auditor de pasos y roles, 0 fallas (a 1440x900).
- Recaptura completa: temporada 171, historias 252, casos 3.686 pasos; 2.567 capturas.
- "Por que": 256 entradas; 21 nuevas, la temporada y las historias h10 y h11 reubicadas.
- Cruce leyendas contra marcas: 0 desajustes en los 79 casos de uso.
- Revision visual: las 2.567 capturas de la pasada final recorridas, 0 iconos fuera de
  tamano.
  En los pasos del informe de revision la pantalla se desplaza hasta la seccion de hallazgos.
- De paso: el simulador del manual no abria por enlace los casos con codigo de guion y
  numero (CA-01, ES-02, RL-10); corregido en `manual/js/simulador.js`.
- Pendiente: recuadro "por que" de cuatro casos de uso.

## (23) 2026-12-22 - Restos del manual: recuadros "por que" y analisis del prestamo

- Motivo: el usuario eligio "Restos del manual" y decidio que, con la tasa del prestamo
  fuera del rango, el sistema solo avise (sin ajuste calculado).
- Temporada: de 171 a 175 pasos. Pasos nuevos, despues del F-C3: el bloque del prestamo y
  sus factores, calificacion y solvencia del deudor, tasas comparables y rango, y analisis
  confirmado. Lo que dejo de ser cierto y se quito: el paso del F-C3 decia que el analisis
  propio del prestamo no estaba en la maqueta.
- Historias: sin cambios (252 pasos en las 16).
- Casos: 6 nuevos (PR-01 a PR-06). Total 245.
- Resultado: 245 de 245 cumplen; auditor de pasos y roles, 0 fallas (a 1440x900).
- Recaptura completa: temporada 175, historias 252, casos 3.776 pasos; 2.625 capturas.
- "Por que": 262 entradas; 6 nuevas y la temporada reubicada (4 pasos nuevos).
- Recuadro "por que" del manual: CU-23 toma ahora el caso D03 y CU-62 tiene recuadro propio;
  CU-10 y CU-11 ya estaban bien.
- Cruce leyendas contra marcas: 0 desajustes en los 80 casos de uso.
- Revision visual: las 2.625 capturas recorridas, 0 iconos fuera de tamano.
- Pendiente: nada del manual; quedan menores y lo que hay que validar con la firma.

## (24) 2026-12-22 - Menores de la auditoria

- Motivo: el usuario eligio "Seguir con los menores".
- Temporada: sin cambios (175 pasos).
- Historia h1: un paso nuevo, "La fuente de la tarifa nueva": al cambiar una tarifa el
  sistema pide la norma que la respalda. Historia h4: el invitado externo es una asesora
  con correo de tercero. 253 pasos en las 16.
- Casos: A09 con un paso nuevo (escribir la fuente de la tarifa); NV-D06 y NV-B01 con el
  texto corregido. Total 245.
- Resultado: 245 de 245 cumplen; auditor de pasos y roles, 0 fallas (a 1440x900).
- Recaptura completa: temporada 175, historias 253, casos 3.778 pasos; 2.627 capturas.
- "Por que": 262 entradas; A09 y h1 reubicados por el paso nuevo; corregidos los textos del
  semaforo, de RN-PT-31, de las tarifas, de NV-D06 y del invitado externo.
- Cruce leyendas contra marcas: 0 desajustes en los 80 casos de uso.
- Revision visual: las 2.627 capturas recorridas, 0 iconos fuera de tamano.
- Pendiente: nada de las simulaciones; quedan las diferencias declaradas frente al
  requerimiento (semaforo, RN-PT-31, informe local por JNC).

## (25) 2026-12-22 - Semaforo completo: pendientes vencidos del cliente

- Motivo: el usuario eligio "Hacer el semaforo completo" y "Una fecha por encargo".
- Temporada: mismos 175 pasos. La activacion muestra la fecha limite propuesta (29 de
  julio); los saltos al 3 y al 10 de agosto dicen que el reloj aviso el vencimiento de la
  fecha de otros encargos de ejemplo; la cartera final dice por que casi todos estan en
  rojo.
- Historias: h2 (la activacion trae la fecha), h3 (el cliente la ve en su portal) y h11
  (cartera: un rojo y dos amarillos al 25 de julio; los ocho en rojo al 3 de septiembre,
  cada uno con su motivo). 253 pasos en las 16.
- Casos nuevos: IN-01 a IN-09 (43 pasos): propuesta al activar, tope del vencimiento legal,
  amarillo, rojo, portal del cliente, cambio con motivo, bloqueo por rol, formulario
  devuelto y parametros. H09 con titulo y esperado ajustados. Total 254.
- Resultado: 254 de 254 cumplen; auditor de pasos y roles, 0 fallas (a 1440x900).
- Recaptura completa: temporada 175, historias 253, casos 3.877 pasos; 2.688 capturas.
- "Por que": 271 entradas (9 nuevas); corregidos los textos del semaforo en h2, h3, h11,
  t1, H02 y H09.
- Cruce leyendas contra marcas: 0 desajustes en los 81 casos de uso.
- Revision visual: las 2.688 capturas recorridas, 0 iconos fuera de tamano.
- Pendiente: nada de las simulaciones; los plazos y umbrales quedan por validar con la
  firma.
