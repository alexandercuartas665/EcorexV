// Textos del manual y del simulador. <b>, <k>boton</k> y [CU-07] se convierten solos.
export const AVISO = 'SIMULACI\u00d3N - m\u00f3dulo en dise\u00f1o, no construido. Las pantallas son una maqueta';

export const OLAS = [
  [1, 'Hist\u00f3rico de gran volumen', 'Cargar millones de ventas sin perder ninguna', 'seccion-a'],
  [2, 'Res\u00famenes y calidad de los datos', 'Una historia limpia, en la que se puede confiar', 'seccion-b'],
  [3, 'Crear un modelo y calcularlo', 'El primer pron\u00f3stico', 'seccion-c'],
  [4, 'Simulaci\u00f3n a ciegas y sala de c\u00e1lculo', 'Saber cu\u00e1l m\u00e9todo acierta, antes de creerle', 'seccion-d'],
  [5, 'Inventarios completo', 'Qu\u00e9 comprar, cu\u00e1nto y cu\u00e1ndo', 'seccion-e'],
  [6, 'Presupuesto, redes, producci\u00f3n y otros inventarios', 'El mismo motor en otras \u00e1reas', 'seccion-f'],
  [7, 'Escenarios, modelo propio, IA y cartera', 'Preguntar "qu\u00e9 pasa si" y aprender de los datos propios', 'seccion-g']
];
export const SECCIONES = [
  ['a', 1, 'A. Hist\u00f3rico de gran volumen', 'Guardar a\u00f1os de ventas en un Contenedor y traer lo nuevo cada d\u00eda.'],
  ['b', 2, 'B. Res\u00famenes y calidad de los datos', 'Revisar que la historia cuadre antes de pronosticar.'],
  ['c', 3, 'C. Crear un modelo y calcularlo', 'Del asistente a la tabla, sin escribir c\u00f3digo.'],
  ['d', 4, 'D. Simulaci\u00f3n a ciegas y sala de c\u00e1lculo', 'Poner a prueba los m\u00e9todos con un a\u00f1o que ninguno conoc\u00eda.'],
  ['e', 5, 'E. Inventarios completo', 'De la sugerencia a la compra aprobada.'],
  ['f', 6, 'F. Otras \u00e1reas', 'Las mismas pantallas, con otros datos.'],
  ['g', 7, 'G. Escenarios, modelo propio, IA y cartera', 'Lo que viene despu\u00e9s del piloto.']
];

// paso: [texto, captura, {marca: leyenda}]
export const CASOS = [
  { n: 1, t: 'Crear un Contenedor de tipo Hist\u00f3rico', c: 'Crear un Hist\u00f3rico', actor: 'Administrador', perfil: 'configuracion', ola: 1, est: 'AMPLIADA', mas: 'Pantalla "Nuevo Contenedor" con el tipo Hist\u00f3rico',
    r: 'queda un Contenedor con sus columnas, listo para recibir millones de registros.', sim: ['h1/1'], e: ['E9'], p: [
      ['Entre a <b>Pron\u00f3sticos</b>, <b>Hist\u00f3ricos</b> y pulse <k>Nuevo Contenedor</k>.', 's10-empresa-nueva', { 1: 'Crear el primero', 2: 'Todav\u00eda no hay datos' }],
      ['Escriba el nombre, elija las columnas de <b>Ventas</b> y deje marcado <b>Hist\u00f3rico</b>. Pulse <k>Crear Contenedor</k>.', 's11-contenedor-nuevo', { 1: 'Nombre', 2: 'Columnas ya preparadas', 3: 'Tipo Hist\u00f3rico: aguanta millones', 4: 'Columnas que quedar\u00e1n', 5: 'Crear' }]] },
  { n: 2, t: 'Cargar cinco a\u00f1os de ventas por partes', c: 'Cargar cinco a\u00f1os', actor: 'Administrador', perfil: 'configuracion', ola: 1, est: 'AMPLIADA', mas: 'Elegir el archivo, ver cu\u00e1nto entra y comprobar que el total coincide',
    r: 'entra todo el archivo y el total coincide.', sim: ['h1/4'], e: [], p: [
      ['En el Contenedor, pulse <k>Cargar datos</k> y elija el archivo. Antes de empezar se ve cu\u00e1nto hay, cu\u00e1nto entra y cu\u00e1nto cabe.', 's13-cargar-archivo', { 1: 'Archivo', 2: 'Cuentas antes de cargar', 3: 'Espacio que ocupar\u00eda', 4: 'Empezar' }],
      ['El archivo entra en 24 partes. Si una falla, se repite sola y las dem\u00e1s siguen.', 's14-carga-partes', { 1: 'En rojo, la parte que fall\u00f3', 2: 'Avance' }],
      ['Al final, compruebe que el total del archivo y el cargado son iguales.', 's15-carga-cuadra', { 1: 'Los dos totales coinciden', 2: 'Cerrar' }]] },
  { n: 3, t: 'Saber que una carga no cabe, antes de perder datos', c: 'Aviso de que no cabe', actor: 'Administrador', perfil: 'configuracion', ola: 1, est: 'AMPLIADA', mas: 'Aviso de espacio con sus dos salidas', ej: 'El tope de 12 millones',
    r: 'el sistema avisa cu\u00e1nto sobra y no carga nada a medias.', sim: [], e: ['E9'], p: [
      ['Elija un archivo muy grande. El bot\u00f3n de cargar se apaga y el aviso dice cu\u00e1ntos registros sobran.', 's16-no-cabe', { 1: 'Archivo muy grande', 2: 'Pasar\u00eda del tope', 3: 'Cu\u00e1ntos no caben', 4: 'Dos salidas', 5: 'No deja empezar' }],
      ['Con <k>Cargar solo los a\u00f1os m\u00e1s recientes</k> entra lo que cabe. Con <k>Pedir m\u00e1s espacio</k> se avisa al administrador de la plataforma.', 's17-carga-recorte', { 1: 'Ahora s\u00ed cabe', 2: 'Qu\u00e9 se deja por fuera', 3: 'Ya se puede cargar' }]] },
  { n: 4, t: 'Programar la carga diaria', c: 'Programar la carga', actor: 'Administrador', perfil: 'configuracion', ola: 1, est: 'AMPLIADA', mas: 'Pantalla del Hist\u00f3rico y ventana para programar la carga',
    r: 'lo nuevo entra cada d\u00eda y lo repetido no se duplica.', sim: [], e: ['E10'], p: [
      ['En el Hist\u00f3rico, pulse <k>Ver res\u00famenes</k> y luego <k>Programar la carga</k>.', 's18-historico', { 1: 'Programar la carga' }],
      ['Elija de d\u00f3nde traer los datos, cada cu\u00e1nto y a qu\u00e9 hora. Pulse <k>Guardar</k>.', 's19-programar-carga', { 1: 'De d\u00f3nde', 2: 'Cada cu\u00e1nto', 3: 'A qu\u00e9 hora', 4: 'Qu\u00e9 hacer con lo repetido', 5: 'Avisar si algo falla', 6: 'Guardar' }],
      ['Cada carga queda en la lista, con lo que se ley\u00f3, lo nuevo y lo repetido.', 's20-carga-diaria', { 1: 'Horario de la carga', 2: 'Una fila por carga' }]] },
  { n: 5, t: 'Corregir un periodo ya cargado', c: 'Corregir un periodo', actor: 'Administrador', perfil: 'operacion', ola: 1, est: 'AMPLIADA', mas: 'Ventana "Corregir un periodo"',
    r: 'los meses elegidos se vuelven a traer y solo cambia lo que estaba mal.', sim: [], e: ['E10'], p: [
      ['En el Hist\u00f3rico, pulse <k>Corregir un periodo</k>. Elija desde qu\u00e9 mes y hasta cu\u00e1l, y pulse <k>Traer de nuevo</k>.', 's21-corregir-periodo', { 1: 'Desde', 2: 'Hasta', 3: 'Traer otra vez esos meses' }],
      ['Revise cu\u00e1ntos registros cambiaron. Los dem\u00e1s meses no se tocan.', 's22-periodo-corregido', { 1: 'Corregidos, mes por mes', 2: 'Los res\u00famenes ya est\u00e1n al d\u00eda' }]] },

  { n: 6, t: 'Ver las ventas por d\u00eda, semana o mes', c: 'Ver los res\u00famenes', actor: 'Analista', perfil: 'consulta', ola: 2, est: 'AMPLIADA', mas: 'Resumen por d\u00eda, semana y mes dentro del Hist\u00f3rico',
    r: 'el resumen aparece de inmediato y suma igual que las ventas.', sim: [], e: [], p: [
      ['Abra el Hist\u00f3rico con <k>Ver res\u00famenes</k>. Elija un art\u00edculo, o todos.', 's18-historico', { 4: 'Por d\u00eda, semana o mes', 5: 'Un art\u00edculo o todos', 6: 'Pase el cursor para ver el valor', 7: 'La suma coincide' }],
      ['Cambie a <k>Por d\u00eda</k> para ver el \u00faltimo mes en detalle.', 's24-resumen-dia', { 1: 'Por d\u00eda', 2: 'Los d\u00edas sin barra no se vendi\u00f3', 3: 'El total del mes' }]] },
  { n: 7, t: 'Confirmar un mes en cero sospechoso', c: 'Confirmar un mes en cero', actor: 'Analista', perfil: 'operacion', ola: 2, est: 'MAQUETA',
    r: 'queda claro si no hubo ventas o estaba agotado, y el pron\u00f3stico se corrige.', sim: ['h2/1'], e: ['E11'], p: [
      ['En la tabla del modelo aparece un aviso. Pulse <k>Revisar</k>.', 's25-mes-en-cero', { 1: 'Revisar', 2: 'Un mes en cero que no parece normal' }],
      ['Elija <k>Estaba agotado</k> si no hab\u00eda para vender, o <k>No hubo ventas</k> si nadie pidi\u00f3.', 's26-confirmar-mes', { 1: 'El art\u00edculo y su mes', 2: 'El cero es de verdad', 3: 'El cero no cuenta' }],
      ['Si estaba agotado, ese mes se rellena y el art\u00edculo se vuelve a calcular.', 's27-mes-confirmado', { 1: 'Confirmado' }]] },
  { n: 8, t: 'Crear el Contenedor de existencias y compras en camino', c: 'Existencias y en camino', actor: 'Administrador', perfil: 'configuracion', ola: 2, est: 'AMPLIADA', mas: 'Columnas listas de existencias y tarjeta del Contenedor',
    r: 'el modelo sabe cu\u00e1nto hay y cu\u00e1nto viene en camino.', sim: ['h1/7'], e: ['E2', 'E7', 'E8'], p: [
      ['Pulse <k>Nuevo Contenedor</k> y elija las columnas de <b>Existencias y compras en camino</b>. Este queda de tipo Normal.', 's28-existencias-nuevo', { 1: 'Nombre', 2: 'Columnas de existencias', 3: 'Dice de cu\u00e1ndo es cada dato', 4: 'Crear' }],
      ['Pulse <k>Cargar datos</k> en la tarjeta nueva.', 's29-existencias-vacio', { 1: 'Cargar', 2: 'Todav\u00eda sin datos' }]] },
  { n: 9, t: 'Saber que un dato est\u00e1 viejo', c: 'Aviso de dato viejo', actor: 'Analista', perfil: 'consulta', ola: 2, est: 'AMPLIADA', mas: 'Pantalla de existencias con la fecha de cada dato', ej: 'Los 3 d\u00edas',
    r: 'el sistema dice qu\u00e9 dato, de cu\u00e1ndo es y a cu\u00e1ntos art\u00edculos afecta.', sim: [], e: ['E2', 'E12'], p: [
      ['En la tabla del modelo, el aviso dice qu\u00e9 bodega no se actualiza. Pulse <k>Ver las existencias</k>.', 's02-tabla', { 4: 'Aviso de dato viejo' }],
      ['Vea la fecha de cada dato. <k>Actualizar ahora</k> los pone al d\u00eda.', 's30-existencias', { 1: 'La bodega atrasada', 2: 'A cu\u00e1ntos art\u00edculos afecta', 3: 'Desde cu\u00e1ntos d\u00edas avisa', 4: 'Fecha del dato', 5: 'Actualizar' }]] },

  { n: 10, t: 'Ver todos los modelos de un vistazo', c: 'Ver los modelos', actor: 'Analista', perfil: 'consulta', ola: 3, est: 'MAQUETA',
    r: 'cada tarjeta muestra qu\u00e9 predice, su error y cu\u00e1ntos piden atenci\u00f3n.', sim: ['h6/1'], e: [], p: [
      ['Entre a <b>Pron\u00f3sticos</b>, <b>Modelos</b>. Pulse una tarjeta para abrirla.', 's01-modelos', { 3: 'Lo urgente de cada modelo', 4: 'Un modelo por tarjeta', 7: 'Cu\u00e1ntos, error y cu\u00e1ntos piden atenci\u00f3n' }]] },
  { n: 11, t: 'Crear un modelo con el asistente', c: 'Crear un modelo', actor: 'Analista', perfil: 'operacion', ola: 3, est: 'MAQUETA',
    r: 'el modelo queda creado en cinco pasos, sin programar.', sim: ['h3/1'], e: ['E3', 'E6'], p: [
      ['Pulse <k>Nuevo modelo</k>, elija qu\u00e9 quiere predecir y p\u00f3ngale nombre.', 's33-asistente-tipo', { 1: 'Qu\u00e9 predecir', 2: 'Nombre', 3: 'Siguiente' }],
      ['Elija el Hist\u00f3rico con los datos. El sistema reconoce cada columna; corrija la que no sea.', 's34-asistente-datos', { 1: 'De d\u00f3nde salen los datos', 2: 'Qu\u00e9 es cada columna', 3: 'Siguiente' }],
      ['Deje los m\u00e9todos marcados y siga a la simulaci\u00f3n a ciegas. Decida con cu\u00e1ntos a\u00f1os aprende y cu\u00e1ntos meses se esconden.', 's36-asistente-ciegas', { 1: 'Aprende con esto y esconde esto', 2: 'A\u00f1os para aprender', 3: 'Meses escondidos', 4: 'Siguiente' }],
      ['Revise cu\u00e1ndo avisa y cada cu\u00e1nto se calcula. Pulse <k>Crear y calcular</k>.', 's37-asistente-avisos', { 1: 'Avisos, regla de ejemplo', 2: 'Cada cu\u00e1nto', 3: 'Crear y calcular' }]] },
  { n: 12, t: 'Elegir los m\u00e9todos de un modelo', c: 'Elegir los m\u00e9todos', actor: 'Analista', perfil: 'configuracion', ola: 3, est: 'MAQUETA',
    r: 'el modelo calcula solo con los m\u00e9todos marcados.', sim: ['h3/4'], e: [], p: [
      ['En un modelo que ya existe, pulse <k>Configurar</k>. Pulse un m\u00e9todo para marcarlo o quitarlo, y luego <k>Guardar y calcular</k>.', 's38-elegir-metodos', { 1: 'Solo los 5 que m\u00e1s se usan', 2: 'Marcado', 3: 'Sin marcar', 4: 'Guardar y calcular' }]] },
  { n: 13, t: 'Calcular en segundo plano', c: 'Calcular en segundo plano', actor: 'Analista', perfil: 'operacion', ola: 3, est: 'MAQUETA',
    r: 'el c\u00e1lculo sigue mientras usted trabaja en otra cosa y queda en la bit\u00e1cora.', sim: ['h3/7'], e: ['E16'], p: [
      ['Pulse <k>Calcular</k>. Si no quiere esperar, pulse el bot\u00f3n de segundo plano.', 's39-calculando', { 1: 'Avance', 2: 'Los m\u00e9todos compiten', 3: 'Seguir en segundo plano' }],
      ['Siga trabajando. La pastilla de abajo muestra el avance y sirve para volver.', 's40-segundo-plano', { 1: 'Avance, en cualquier pantalla', 2: 'El modelo que se calcula' }],
      ['En <b>Corridas</b> queda cada c\u00e1lculo, con lo que tard\u00f3.', 's41-corrida-viva', { 1: 'El c\u00e1lculo de ahora' }]] },
  { n: 14, t: 'Ver por qu\u00e9 fall\u00f3 un c\u00e1lculo y repetirlo', c: 'Un c\u00e1lculo que fall\u00f3', actor: 'Analista', perfil: 'operacion', ola: 3, est: 'AMPLIADA', mas: 'Detalle de una corrida, paso por paso', prop: 'que los dem\u00e1s m\u00e9todos sigan si uno falla',
    r: 'se ve el motivo, siguen los resultados anteriores y se repite con un bot\u00f3n.', sim: [], e: ['E15'], p: [
      ['En <b>Corridas</b>, pulse la que fall\u00f3.', 's42-corridas', { 1: 'Fall\u00f3', 2: 'Termin\u00f3 con avisos' }],
      ['Lea en qu\u00e9 paso se detuvo y pulse <k>Repetir</k>. La tabla sigue con la \u00faltima corrida buena.', 's43-corrida-fallida', { 1: 'Qu\u00e9 pas\u00f3', 2: 'Nada se cambi\u00f3 por ceros', 3: 'Repetir', 4: 'Ver los resultados anteriores' }],
      ['Si solo fall\u00f3 un m\u00e9todo, la corrida termina con advertencias y dice cu\u00e1l fue.', 's44-corrida-avisos', { 1: 'El paso con avisos', 2: 'Qu\u00e9 m\u00e9todo no aplic\u00f3 y por qu\u00e9' }]] },
  { n: 15, t: 'Programar el c\u00e1lculo', c: 'Programar el c\u00e1lculo', actor: 'Administrador', perfil: 'configuracion', ola: 3, est: 'AMPLIADA', mas: 'Ventana "Programar el c\u00e1lculo"',
    r: 'el modelo se calcula solo, el d\u00eda y a la hora elegidos.', sim: [], e: [], p: [
      ['En el modelo, pulse el horario que aparece bajo el t\u00edtulo. Elija el d\u00eda y la hora, y pulse <k>Guardar</k>.', 's45-programar', { 1: 'Qu\u00e9 d\u00eda', 2: 'A qu\u00e9 hora', 3: 'A qui\u00e9n avisar', 4: 'Esperar los datos y cuidar lo anterior', 5: 'Guardar' }]] },
  { n: 16, t: 'Ordenar, agrupar y acomodar la tabla', c: 'Acomodar la tabla', actor: 'Analista', perfil: 'consulta', ola: 3, est: 'MAQUETA',
    r: 'la tabla queda como usted la quiere, y la pr\u00f3xima vez la encuentra igual.', sim: [], e: [], p: [
      ['Pulse <k>Agrupar</k> y elija por qu\u00e9 columna. Se pueden usar varias.', 's46-agrupar', { 1: 'Agrupar', 2: 'Por qu\u00e9 columna' }],
      ['La flecha de cada columna ordena, fija, oculta o cambia el t\u00edtulo. Para moverla, arr\u00e1strela.', 's47-menu-columna', { 1: 'Opciones de la columna' }],
      ['Tambi\u00e9n puede verla como <b>Tarjetas</b> o <b>Registros</b>.', 's48-tarjetas', { 1: 'Tres formas de verla' }]] },
  { n: 17, t: 'Crear un campo calculado con condiciones', c: 'Campo calculado', actor: 'Analista', perfil: 'configuracion', ola: 3, est: 'MAQUETA',
    r: 'aparece una columna nueva que se llena sola seg\u00fan las reglas.', sim: [], e: [], p: [
      ['Pulse <k>Campos</k> y luego <k>Campo nuevo</k>.', 's49-campos', { 1: 'Campo nuevo', 2: 'Campos que ya hay', 3: 'Tambi\u00e9n se puede escribir la f\u00f3rmula' }],
      ['Pulse <k>Armar con condiciones</k> y diga qu\u00e9 mostrar en cada caso. Pulse <k>Guardar</k>.', 's50-campo-condicion', { 1: 'Nombre de la columna', 2: 'La condici\u00f3n', 3: 'Qu\u00e9 mostrar si se cumple', 4: 'Qu\u00e9 mostrar si no', 5: 'Guardar' }],
      ['La columna queda en la tabla. Sirve para ordenar, agrupar y filtrar.', 's51-campo-columna', { 1: 'La columna nueva', 2: 'Se llena sola' }]] },

  { n: 18, t: 'Simular a ciegas', c: 'Simular a ciegas', actor: 'Analista', perfil: 'operacion', ola: 4, est: 'MAQUETA',
    r: 'se ve qui\u00e9n acert\u00f3 m\u00e1s en un tramo que ning\u00fan m\u00e9todo conoc\u00eda.', sim: ['h4/1'], e: ['E23'], p: [
      ['Abra la pesta\u00f1a <b>Simulaci\u00f3n a ciegas</b>. Elija qu\u00e9 ver, con cu\u00e1ntos a\u00f1os aprende y cu\u00e1nto se esconde.', 's52-ciegas', { 1: 'Un art\u00edculo o todos', 2: 'Con cu\u00e1nto aprende', 3: 'Cu\u00e1nto se esconde', 4: 'La cortina', 5: 'Revelar' }],
      ['Pulse <k>Revelar lo que pas\u00f3</k>. Los m\u00e9todos se ordenan solos, del que menos fall\u00f3 al que m\u00e1s.', 's53-revelado', { 1: 'El orden de llegada', 2: 'Qui\u00e9n gan\u00f3 y por cu\u00e1nto', 3: 'Lo que pas\u00f3, contra lo que dijeron' }]] },
  { n: 19, t: 'Arrastrar la cortina', c: 'Arrastrar la cortina', actor: 'Analista', perfil: 'operacion', ola: 4, est: 'MAQUETA',
    r: 'se esconden m\u00e1s o menos meses y los errores se recalculan.', sim: ['h4/2'], e: [], p: [
      ['Arrastre la cortina hacia la izquierda para esconder m\u00e1s meses, o hacia la derecha para esconder menos.', 's54-cortina', { 1: 'La cortina', 2: 'Los m\u00e9todos empiezan de nuevo' }]] },
  { n: 20, t: 'Comparar los m\u00e9todos uno por uno', c: 'Comparar los m\u00e9todos', actor: 'Analista', perfil: 'consulta', ola: 4, est: 'MAQUETA',
    r: 'cada m\u00e9todo tiene su gr\u00e1fica y la tabla dice qui\u00e9n se acerc\u00f3 m\u00e1s cada mes.', sim: ['h4/5'], e: [], p: [
      ['Baje a <b>M\u00e9todo por m\u00e9todo</b>. Pulse una gr\u00e1fica para resaltarla.', 's55-metodo-por-metodo', { 1: 'El m\u00e9todo y su error', 2: 'Ver la tabla', 3: 'Una gr\u00e1fica por m\u00e9todo' }],
      ['Con <k>Ver mes a mes</k> aparecen los n\u00fameros.', 's56-mes-a-mes', { 1: 'Mes por mes', 2: 'En verde, el m\u00e1s cercano' }]] },
  { n: 21, t: 'Ver la sala de c\u00e1lculo', c: 'Sala de c\u00e1lculo', actor: 'Analista', perfil: 'consulta', ola: 4, est: 'MAQUETA',
    r: 'se ve la carrera de los m\u00e9todos y c\u00f3mo piensa cada uno.', sim: ['h4/6'], e: [], p: [
      ['Abra la pesta\u00f1a <b>C\u00e1lculo</b>. Pulse un m\u00e9todo para ver, animado, c\u00f3mo piensa.', 's57-sala', { 1: 'La carrera', 2: 'C\u00f3mo piensa el m\u00e9todo', 3: 'Cambiar de m\u00e9todo' }],
      ['M\u00e1s abajo est\u00e1 cada art\u00edculo con sus mejores m\u00e9todos, y la bit\u00e1cora.', 's58-sala-articulos', { 1: 'Un cuadro por art\u00edculo', 2: 'Bit\u00e1cora' }]] },
  { n: 22, t: 'Usar la mezcla de los tres mejores, o dejar uno solo', c: 'Mezcla o uno solo', actor: 'Analista', perfil: 'operacion', ola: 4, est: 'MAQUETA',
    r: 'cada art\u00edculo usa la mezcla, salvo que una persona elija un m\u00e9todo.', sim: ['h4/7'], e: [], p: [
      ['Pulse un art\u00edculo en la tabla. Se usa la mezcla de los 3 m\u00e9todos que menos fallaron en ese art\u00edculo.', 's59-mezcla', { 1: 'La mezcla, recomendada', 2: 'Un m\u00e9todo suelto', 3: 'El pron\u00f3stico' }],
      ['Para usar solo un m\u00e9todo, p\u00falselo. Para volver, pulse <b>Mezcla</b>.', 's60-un-metodo', { 1: 'El que se usa ahora', 2: 'Su acierto', 3: 'Volver a la mezcla' }]] },

  { n: 23, t: 'Saber qu\u00e9 comprar hoy', c: 'Qu\u00e9 comprar hoy', actor: 'Comprador', perfil: 'operacion', ola: 5, est: 'MAQUETA', ej: 'La regla del sem\u00e1foro',
    r: 'los sem\u00e1foros ponen primero lo urgente, con la cantidad sugerida.', sim: ['h5/1'], e: ['E3', 'E8'], p: [
      ['Abra el modelo de inventario y pulse <b>Comprar ya</b>.', 's61-comprar-ya', { 1: 'Solo lo urgente', 2: 'Cu\u00e1nto comprar', 3: 'Qu\u00e9 hacer', 4: 'El primero de la lista' }]] },
  { n: 24, t: 'Entender de d\u00f3nde sale una compra sugerida', c: 'De d\u00f3nde sale', actor: 'Comprador', perfil: 'consulta', ola: 5, est: 'MAQUETA',
    r: 'la ficha muestra el punto de pedido, la reserva y la cantidad, paso a paso.', sim: ['h5/3'], e: ['E8'], p: [
      ['Pulse el art\u00edculo y abra <b>C\u00f3mo se calcul\u00f3</b>.', 's62-como-se-calculo', { 1: 'Lo que se vender\u00eda mientras llega', 2: 'La reserva', 3: 'El punto de pedido', 4: 'La compra sugerida', 5: 'Probar con otros n\u00fameros' }]] },
  { n: 25, t: 'Fijar la importancia de los art\u00edculos', c: 'Importancia', actor: 'Administrador', perfil: 'configuracion', ola: 5, est: 'AMPLIADA', mas: 'Ventana "Importancia de los art\u00edculos"', ej: 'Los porcentajes de cada nivel',
    r: 'lo m\u00e1s importante queda con m\u00e1s reserva.', sim: [], e: ['E4', 'E6'], p: [
      ['En el modelo, pulse <k>Importancia</k>. Elija qu\u00e9 tan seguido puede agotarse cada nivel y cambie el art\u00edculo que quiera.', 's63-importancia', { 1: 'Los tres niveles', 2: 'N\u00fameros de ejemplo', 3: 'Cambiar un art\u00edculo', 4: 'Guardar' }]] },
  { n: 26, t: 'Ver cu\u00e1ndo ser\u00eda la pr\u00f3xima venta', c: 'Pr\u00f3xima venta', actor: 'Comprador', perfil: 'consulta', ola: 5, est: 'AMPLIADA', mas: 'Pesta\u00f1a "Pr\u00f3xima venta" en la ficha',
    r: 'el art\u00edculo muestra un rango de d\u00edas con su probabilidad.', sim: [], e: [], p: [
      ['Pulse el art\u00edculo y abra <b>Pr\u00f3xima venta</b>.', 's65-proxima-venta', { 1: 'Pr\u00f3xima venta', 2: 'Entre qu\u00e9 d\u00edas', 3: 'Qu\u00e9 tan probable es' }]] },
  { n: 27, t: 'Aprobar la compra', c: 'Aprobar la compra', actor: 'Comprador', perfil: 'operacion', ola: 5, est: 'AMPLIADA', mas: 'Ventana para ajustar cantidades y aprobar',
    r: 'una persona ajusta cantidades, aprueba, y las necesidades llegan a Requerimientos y Compras.', sim: ['h5/4'], e: ['E6', 'E13', 'E14'], p: [
      ['Marque los art\u00edculos y pulse <k>Aprobar y enviar a compras</k>.', 's66-marcar-compra', { 1: 'Los que se van a comprar', 2: 'Aprobar' }],
      ['Cambie la cantidad si hace falta y pulse <k>Aprobar y enviar</k>. Nada se compra hasta este momento.', 's67-aprobar-compra', { 1: 'Cantidad', 2: 'Cu\u00e1nto cuesta', 3: 'Origen', 4: 'Para cu\u00e1ndo', 5: 'Aprobar y enviar' }],
      ['Cada art\u00edculo queda como una necesidad en <b>Requerimientos y Compras</b>. Desde ah\u00ed sigue el proceso de siempre.', 's68-compra-enviada', { 1: 'Qued\u00f3 enviado', 2: 'Las necesidades, en estado Recibido', 3: 'Cerrar' }]] },
  { n: 28, t: 'Comparar lo que se predijo con lo que se vendi\u00f3', c: 'Predicho y vendido', actor: 'Gerencia', perfil: 'consulta', ola: 5, est: 'AMPLIADA', mas: 'Hoja "Predicho y real" en Resultados',
    r: 'el libro de resultados muestra la diferencia mes a mes.', sim: ['h6/2'], e: ['E16'], p: [
      ['Abra <b>Resultados</b> y la hoja <b>Predicho y real</b>.', 's71-predicho-real', { 1: 'Se predijo y pas\u00f3', 2: 'Las dos l\u00edneas', 3: 'La diferencia, mes a mes' }]] },
  { n: 29, t: 'Probar con el a\u00f1o pasado', c: 'Probar con el a\u00f1o pasado', actor: 'Gerencia', perfil: 'consulta', ola: 5, est: 'AMPLIADA', mas: 'Hoja "Probar con el a\u00f1o pasado" en Resultados', prop: 'todo el caso', ej: 'Con qu\u00e9 se compara',
    r: 'se ve qu\u00e9 habr\u00eda pasado con las existencias si se hubiera seguido la sugerencia.', sim: ['h6/4'], e: ['E19'], p: [
      ['En <b>Resultados</b>, abra <b>Probar con el a\u00f1o pasado</b>.', 's72-probar-pasado', { 1: 'Es una propuesta, con una regla de ejemplo', 2: 'D\u00edas en que no habr\u00eda habido', 3: 'Dinero quieto en bodega', 4: 'Mes a mes' }]] },

  { n: 30, t: 'Revisar el presupuesto', c: 'Presupuesto', actor: 'Gerencia', perfil: 'operacion', ola: 6, est: 'MAQUETA', ej: 'Los porcentajes de los avisos',
    r: 'se ven los rubros que se pasar\u00edan de lo aprobado.', sim: ['h7/1'], e: ['E17'], p: [
      ['Abra el modelo de presupuesto y pulse <b>Se pasa</b>.', 's74-presupuesto-pasa', { 1: 'Solo los que se pasan', 2: 'El rubro', 3: 'Qu\u00e9 hacer' }],
      ['Pulse un rubro para ver cu\u00e1nto se pasar\u00eda y por qu\u00e9.', 's75-rubro', { 1: 'Lo que se gastar\u00eda', 2: 'Lo aprobado', 3: 'La diferencia' }]] },
  { n: 31, t: 'Saber qu\u00e9 publicar en redes', c: 'Redes sociales', actor: 'Analista', perfil: 'consulta', ola: 6, est: 'MAQUETA', ej: 'Los porcentajes de los avisos',
    r: 'se ve qu\u00e9 formato crece y cu\u00e1l pierde alcance.', sim: [], e: ['E17'], p: [
      ['Abra el modelo de redes sociales. Cada fila es un formato de una red.', 's78-redes', { 1: 'Cu\u00e1ntos crecen y cu\u00e1ntos caen', 2: 'Qu\u00e9 hacer', 3: 'A cu\u00e1nta gente llegar\u00eda' }]] },
  { n: 32, t: 'Saber si la planta alcanza', c: 'Producci\u00f3n', actor: 'Analista', perfil: 'consulta', ola: 6, est: 'MAQUETA', ej: 'El 85% de capacidad',
    r: 'se ven los productos que no caben en la capacidad del mes.', sim: [], e: ['E17'], p: [
      ['Abra el modelo de producci\u00f3n.', 's79-produccion', { 1: 'Cu\u00e1ntos no alcanzan', 2: 'Qu\u00e9 hacer', 3: 'El m\u00e1s urgente' }]] },
  { n: 33, t: 'Comprar ropa por tallas', c: 'Ropa por tallas', actor: 'Comprador', perfil: 'operacion', ola: 6, est: 'MAQUETA', prop: 'las tallas y las rebajas',
    r: 'se ve qu\u00e9 tallas faltan y qu\u00e9 conviene rebajar.', sim: [], e: ['E18', 'E21'], p: [
      ['Abra el modelo de ropa. Los avisos dicen qu\u00e9 reponer, qu\u00e9 tallas faltan y qu\u00e9 rebajar.', 's80-ropa', { 1: 'Los avisos de ropa', 2: 'Una prenda' }],
      ['Pulse la prenda y abra <b>Tallas</b>.', 's81-tallas', { 1: 'Tallas', 2: 'Lo que hay y lo que falta', 3: 'Las que se agotan' }]] },
  { n: 34, t: 'Comprar ferreter\u00eda por empaque', c: 'Ferreter\u00eda por empaque', actor: 'Comprador', perfil: 'operacion', ola: 6, est: 'MAQUETA', prop: 'los empaques y el dinero quieto',
    r: 'la compra se redondea al empaque y se ve el dinero quieto.', sim: [], e: ['E21'], p: [
      ['Abra el modelo de ferreter\u00eda. <b>Sin movimiento</b> muestra el dinero quieto.', 's82-ferreteria', { 1: 'Lo que no se vende', 2: 'Un producto que se compra por estiba' }],
      ['Pulse el producto y abra <b>C\u00f3mo se calcul\u00f3</b>. El \u00faltimo paso redondea al empaque.', 's83-empaque', { 1: 'Lo que har\u00eda falta', 2: 'Redondeado a estibas', 3: 'Dinero en bodega' }]] },
  { n: 35, t: 'Comprar medicamentos sin que se venzan', c: 'Medicamentos', actor: 'Comprador', perfil: 'operacion', ola: 6, est: 'MAQUETA', prop: 'los vencimientos',
    r: 'se descuenta lo que se vencer\u00eda antes de venderse.', sim: [], e: ['E4', 'E21'], p: [
      ['Abra el modelo de medicamentos y mire los que est\u00e1n <b>Por vencer</b>.', 's84-medicamentos', { 1: 'Por vencer', 2: 'Un medicamento' }],
      ['Pulse el medicamento y abra <b>Lotes</b>.', 's85-lotes', { 1: 'Lotes', 2: 'Cu\u00e1ndo vence cada uno', 3: 'Lo que se perder\u00eda' }]] },

  { n: 36, t: 'Guardar un escenario "qu\u00e9 pasa si"', c: 'Qu\u00e9 pasa si', actor: 'Analista', perfil: 'operacion', ola: 7, est: 'AMPLIADA', mas: 'Pesta\u00f1a "Escenarios"', prop: 'todo el caso',
    r: 'se comparan varios futuros sin tocar el pron\u00f3stico real.', sim: ['h8/1'], e: ['E22'], p: [
      ['Abra la pesta\u00f1a <b>Escenarios</b> y mueva lo que quiera probar. El resultado cambia al instante.', 's86-escenario', { 1: 'Si se vende m\u00e1s o menos', 2: 'Si el proveedor se demora', 3: 'Demanda baja, esperada o alta', 4: 'Qu\u00e9 cambiar\u00eda', 5: 'Nombre', 6: 'Guardar' }],
      ['Al guardarlo, queda junto a los dem\u00e1s para compararlos.', 's87-escenario-guardado', { 1: 'El que acaba de guardar', 2: 'Todos, contra lo de hoy' }]] },
  { n: 37, t: 'Entrenar el modelo propio', c: 'Modelo propio', actor: 'Analista', perfil: 'operacion', ola: 7, est: 'MAQUETA',
    r: 'el sistema aprende con los datos de la empresa y dice si le gana a los dem\u00e1s.', sim: ['h8/3'], e: ['E23'], p: [
      ['Abra la pesta\u00f1a <b>Modelo propio</b>. Elija si compite, si solo observa o si queda apagado.', 's88-modelo-propio', { 1: 'Compite, observa o apagado', 2: 'C\u00f3mo aprende', 3: 'En qu\u00e9 se fija' }],
      ['M\u00e1s abajo dice, sin adornos, si le gana a los dem\u00e1s m\u00e9todos.', 's89-propio-compara', { 1: '\u00bfLe gana a los dem\u00e1s?', 2: 'D\u00f3nde acierta m\u00e1s' }]] },
  { n: 38, t: 'Armar un modelo con ayuda de la IA', c: 'Armar con la IA', actor: 'Analista', perfil: 'configuracion', ola: 7, est: 'AMPLIADA', mas: 'Conversaci\u00f3n con la IA, que termina en el asistente', prop: 'todo el caso',
    r: 'la IA propone, la persona revisa y aprueba.', sim: [], e: ['E5'], p: [
      ['En <b>Modelos</b>, pulse <k>Armar con la IA</k> y cuente qu\u00e9 quiere saber.', 's90-ia-pregunta', { 1: 'Escr\u00edbalo con sus palabras', 2: 'Pedir la propuesta', 3: 'O use un ejemplo' }],
      ['La IA propone el modelo completo y dice qu\u00e9 le falta.', 's91-ia-propone', { 1: 'Lo que pidi\u00f3', 2: 'La propuesta', 3: 'Lo que la IA no sabe', 4: 'Revisar' }],
      ['Pulse <k>Revisar en el asistente</k>. Nada se crea hasta que usted lo apruebe.', 's92-ia-revisar', { 1: 'Aviso: lo llen\u00f3 la IA', 2: 'Los cinco pasos', 3: 'Revisar el siguiente' }]] },
  { n: 39, t: 'Predecir cu\u00e1ndo pagar\u00eda cada cliente', c: 'Cartera', actor: 'Gerencia', perfil: 'consulta', ola: 7, est: 'AMPLIADA', mas: 'Modelo de Cartera', prop: 'todo el caso',
    r: 'se ve la fecha probable de pago. Una predicci\u00f3n nunca modifica la contabilidad.', sim: [], e: ['E20'], p: [
      ['En <b>Modelos</b>, abra <b>Cartera</b>.', 's93-cartera', { 1: 'No toca la contabilidad', 2: 'Lo que vence y lo que entrar\u00eda', 3: 'Cu\u00e1ndo vence, contra cu\u00e1ndo pagar\u00eda', 4: 'Factura por factura' }],
      ['Pulse una factura para ver cu\u00e1nto suele tardar ese cliente.', 's94-factura', { 1: 'La fecha probable', 2: 'Cu\u00e1nto tard\u00f3 antes' }]] }
];

// [codigo, tema, pregunta, para quien, como se resolvio en la maqueta, decision]
export const VACIOS = [
  ['E1', 'Cliente piloto', '\u00bfCon qu\u00e9 cliente y qu\u00e9 50 a 200 art\u00edculos se hace el piloto?', 'Usuario', 'EMPRESA DEMO, 48 art\u00edculos inventados', 'Pendiente'],
  ['E2', 'Qui\u00e9n actualiza las existencias', '\u00bfLas sube una persona, las trae una conexi\u00f3n o llegan del sistema contable?', 'Usuario', 'Un Contenedor con fecha por dato y un bot\u00f3n para actualizar', 'Pendiente'],
  ['E3', 'Regla del sem\u00e1foro', '\u00bfCu\u00e1ndo es "Comprar ya", "Pedir pronto" y "Sobra"?', 'Usuario', 'Rojo si no alcanza hasta que llegue el pedido, amarillo si baja del punto de pedido, azul si hay para m\u00e1s de 180 d\u00edas', 'Regla de ejemplo'],
  ['E4', 'Niveles por importancia', '\u00bfQu\u00e9 porcentaje lleva cada nivel y qui\u00e9n marca un art\u00edculo cr\u00edtico?', 'Usuario', 'A 98%, B 95%, C 90%. Medicamentos: 99%, 95% y 90%', 'Regla de ejemplo'],
  ['E5', 'IA para armar modelos', '\u00bfQu\u00e9 IA responde, con qu\u00e9 tope, y c\u00f3mo se relaciona con ORION?', 'Usuario', 'Un guion fijo. No se nombra a ORION', 'Pendiente'],
  ['E6', 'Permisos', '\u00bfQui\u00e9n puede crear modelos, cambiar la importancia y aprobar compras?', 'Usuario y desarrollo', 'Cinco papeles de ejemplo, sin bloquear nada', 'Pasa a desarrollo'],
  ['E7', 'Art\u00edculo o art\u00edculo y bodega', '\u00bfSe pronostica por art\u00edculo, o por art\u00edculo en cada bodega?', 'Usuario', 'Cada art\u00edculo est\u00e1 en una sola bodega', 'Pendiente'],
  ['E8', 'Qu\u00e9 cuenta como venta y como disponible', '\u00bfSe restan devoluciones? \u00bfLo reservado cuenta como disponible?', 'Usuario y desarrollo', 'Venta es la cantidad facturada. Disponible es lo de bodega m\u00e1s lo que viene', 'Pasa a desarrollo'],
  ['E9', 'Tope del Hist\u00f3rico', '\u00bfCu\u00e1ntos registros caben y qui\u00e9n autoriza ampliar?', 'Desarrollo', '12 millones por Contenedor', 'Regla de ejemplo'],
  ['E10', 'Qu\u00e9 hace \u00fanico a un registro', '\u00bfFactura y l\u00ednea bastan en todas las fuentes? \u00bfY si el origen borra una factura?', 'Desarrollo', 'Factura y l\u00ednea. No se simula el borrado', 'Pasa a desarrollo'],
  ['E11', 'Cu\u00e1ndo sospechar de un mes en cero', '\u00bfQu\u00e9 tan raro debe ser? \u00bfLa correcci\u00f3n cambia la historia o solo el c\u00e1lculo?', 'Usuario', 'Un cero entre dos meses con ventas. Se rellena con el promedio de los dos', 'Regla de ejemplo'],
  ['E12', 'Cu\u00e1ndo un dato est\u00e1 viejo', '\u00bfDesde cu\u00e1ntos d\u00edas se avisa?', 'Usuario', '3 d\u00edas', 'Regla de ejemplo'],
  ['E13', 'Lo que ya se envi\u00f3 a compras', '\u00bfSe descuenta de la pr\u00f3xima sugerencia desde que se env\u00eda, o cuando haya orden de compra?', 'Usuario', 'Queda marcado y no se puede enviar otra vez, pero la sugerencia no baja', 'Pendiente'],
  ['E14', 'C\u00f3mo llega a Requerimientos', '\u00bfUna necesidad por art\u00edculo, o una sola con todos? \u00bfQui\u00e9n queda como solicitante?', 'Desarrollo', 'Una por art\u00edculo, origen Reabastecimiento, estado Recibido', 'Pasa a desarrollo'],
  ['E15', 'Si un m\u00e9todo falla', '\u00bfLos dem\u00e1s siguen y la corrida queda con advertencias?', 'Usuario', 'S\u00ed, marcado como propuesta', 'Pendiente'],
  ['E16', 'Cu\u00e1nto se guarda de cada corrida', '\u00bfCu\u00e1ntos meses se conserva lo que se predijo, para compararlo despu\u00e9s?', 'Usuario y desarrollo', 'Un a\u00f1o', 'Pendiente'],
  ['E17', 'Avisos de las otras \u00e1reas', '\u00bfCon qu\u00e9 porcentajes avisan presupuesto, redes y producci\u00f3n?', 'Usuario', 'Presupuesto 3% y 8%, redes 5% y 8%, capacidad 85%', 'Regla de ejemplo'],
  ['E18', 'Art\u00edculos nuevos', '\u00bfC\u00f3mo se pronostica una colecci\u00f3n que todav\u00eda no tiene historia?', 'Usuario', 'No se simula', 'Pendiente'],
  ['E19', 'Contra qu\u00e9 se prueba el a\u00f1o pasado', '\u00bfC\u00f3mo se compraba antes? Sin eso la comparaci\u00f3n no dice nada', 'Usuario', 'Pedir lo mismo que se vendi\u00f3 el mes anterior, sin reserva', 'Regla de ejemplo'],
  ['E20', 'Cartera', '\u00bfDe d\u00f3nde salen las facturas y qui\u00e9n puede ver el riesgo de un cliente?', 'Usuario y desarrollo', 'Seis clientes y 14 facturas inventadas', 'Pasa a desarrollo'],
  ['E21', 'Tallas, empaques y lotes', '\u00bfEn qu\u00e9 Contenedor viven y qui\u00e9n los mantiene?', 'Desarrollo', 'Vienen con el art\u00edculo', 'Pasa a desarrollo'],
  ['E22', 'Escenarios', '\u00bfLos ve toda la empresa o solo quien los guard\u00f3?', 'Usuario', 'Los ve quien abre el modelo', 'Pendiente'],
  ['E23', 'Con cu\u00e1l error se escoge', '\u00bfGana el que acierta en el total o el que acierta art\u00edculo por art\u00edculo? En la maqueta no es el mismo', 'Usuario', 'La simulaci\u00f3n a ciegas muestra el total. La mezcla se escoge por art\u00edculo', 'Pendiente']
];

// [captura, actor, titulo, texto, acciones, caso]
export const HISTORIAS = [
  { id: 'h1', titulo: 'Empresa nueva: de cero a cinco a\u00f1os de ventas', perfil: 'configuracion', olas: 'Olas 1 y 2', resumen: 'El administrador crea los dos Contenedores y carga la historia.', ficha: 'EMPRESA DEMO, 4,8 millones de ventas', pasos: [
    ['s10-empresa-nueva', 'Administrador', 'Empezar desde cero', 'No hay datos. Pulsa Nuevo Contenedor.', [['look', 2], ['click', 1]], 1],
    ['s11-contenedor-nuevo', 'Administrador', 'Crear el Hist\u00f3rico', 'Escribe el nombre y deja el tipo Hist\u00f3rico, que guarda millones de ventas.', [['fill', 1], ['look', 2], ['check', 3], ['click', 5]], 1],
    ['s12-contenedor-creado', 'Administrador', 'Abrir la carga', 'El Contenedor qued\u00f3 creado y vac\u00edo. Pulsa Cargar datos.', [['look', 2], ['click', 1]], 2],
    ['s13-cargar-archivo', 'Administrador', 'Elegir el archivo', 'Antes de empezar revisa cu\u00e1nto entra y cu\u00e1nto cabe.', [['pick', 1], ['look', 2], ['click', 4]], 2],
    ['s14-carga-partes', 'Sistema', 'Cargar por partes', 'Una parte falla y se repite sola. Las dem\u00e1s siguen.', [['look', 1], ['look', 2]], 2],
    ['s15-carga-cuadra', 'Sistema', 'Comprobar el total', 'Lo del archivo y lo cargado suman igual.', [['look', 1], ['click', 2]], 2],
    ['h1-07', 'Administrador', 'Crear el segundo Contenedor', 'Las ventas ya est\u00e1n. Falta saber cu\u00e1nto hay en bodega.', [['look', 2], ['click', 1]], 8],
    ['s28-existencias-nuevo', 'Administrador', 'Preparar las existencias', 'Elige las columnas de existencias. Cada dato lleva su fecha.', [['pick', 2], ['fill', 1], ['look', 3], ['click', 4]], 8],
    ['s29-existencias-vacio', 'Administrador', 'Cargar las existencias', 'Pulsa Cargar datos en la tarjeta nueva.', [['click', 1]], 8],
    ['h1-10', 'Sistema', 'Todo listo para pronosticar', 'Ya est\u00e1n las ventas y las existencias.', [['look', 1], ['look', 2]], 8]] },
  { id: 'h2', titulo: 'Un mes en cero que no cuadra', perfil: 'operacion', olas: 'Ola 2', resumen: 'El analista confirma si no hubo ventas o si el art\u00edculo estaba agotado.', ficha: 'Repuestos, un mes por confirmar', pasos: [
    ['s25-mes-en-cero', 'Sistema', 'Avisar', 'Encontr\u00f3 un mes en cero que no parece normal, y pregunta.', [['look', 2], ['click', 1]], 7],
    ['s26-confirmar-mes', 'Analista', 'Responder', 'Ese mes el art\u00edculo estaba agotado. Lo confirma.', [['look', 1], ['click', 3]], 7],
    ['s27-mes-confirmado', 'Sistema', 'Corregir el pron\u00f3stico', 'El mes deja de contar como falta de ventas.', [['look', 1]], 7],
    ['h2-04', 'Analista', 'Ver la tabla al d\u00eda', 'El aviso ya no est\u00e1 y los n\u00fameros se recalcularon.', [['look', 1], ['look', 2]], 7]] },
  { id: 'h3', titulo: 'El primer modelo', perfil: 'operacion', olas: 'Ola 3', resumen: 'El analista crea un modelo con el asistente y lo calcula mientras hace otra cosa.', ficha: 'Repuestos de la bodega norte, 48 art\u00edculos', pasos: [
    ['s32-sin-modelos', 'Analista', 'Crear un modelo', 'Ya hay datos. Pulsa Nuevo modelo.', [['click', 1]], 11],
    ['s33-asistente-tipo', 'Analista', 'Decir qu\u00e9 predecir', 'Elige inventario de repuestos y le pone nombre.', [['look', 1], ['fill', 2], ['click', 3]], 11],
    ['s34-asistente-datos', 'Analista', 'Elegir los datos', 'Usa el Hist\u00f3rico de ventas. El sistema reconoce las columnas.', [['click', 1], ['look', 2], ['click', 3]], 11],
    ['s35-asistente-metodos', 'Analista', 'Elegir los m\u00e9todos', 'Deja los 17. Cada art\u00edculo mezclar\u00e1 sus 3 mejores.', [['look', 1], ['look', 2], ['click', 3]], 12],
    ['s36-asistente-ciegas', 'Analista', 'Ponerlos a prueba', 'Aprenden con 5 a\u00f1os y se les esconde el \u00faltimo.', [['look', 1], ['look', 2], ['look', 3], ['click', 4]], 11],
    ['s37-asistente-avisos', 'Analista', 'Decidir cu\u00e1ndo avisar', 'Revisa los avisos y pulsa Crear y calcular.', [['look', 1], ['pick', 2], ['click', 3]], 11],
    ['s39-calculando', 'Sistema', 'Calcular', 'Los m\u00e9todos compiten. El analista no quiere esperar.', [['look', 1], ['look', 2], ['click', 3]], 13],
    ['s40-segundo-plano', 'Analista', 'Seguir trabajando', 'El c\u00e1lculo sigue abajo. Va a mirar las corridas.', [['look', 1], ['look', 2], ['click', 3]], 13],
    ['s41-corrida-viva', 'Sistema', 'Anotar la corrida', 'El c\u00e1lculo de ahora aparece de primero en la lista.', [['look', 1]], 13],
    ['h3-10', 'Sistema', 'Terminar', 'Listo. Dice qu\u00e9 m\u00e9todo ayud\u00f3 m\u00e1s.', [['look', 1], ['click', 2]], 13],
    ['h3-11', 'Analista', 'Ver el primer pron\u00f3stico', 'Cada art\u00edculo tiene su color y su compra sugerida.', [['look', 1], ['look', 2]], 13]] },
  { id: 'h4', titulo: '\u00bfCu\u00e1l m\u00e9todo acierta?', perfil: 'operacion', olas: 'Ola 4', resumen: 'El analista esconde un a\u00f1o, deja que los m\u00e9todos lo adivinen y luego lo revela.', ficha: 'Repuestos, 17 m\u00e9todos a prueba', pasos: [
    ['s52-ciegas', 'Analista', 'Esconder un a\u00f1o', 'Los m\u00e9todos aprenden con 5 a\u00f1os. El \u00faltimo queda tapado.', [['look', 2], ['look', 3], ['look', 4]], 18],
    ['s54-cortina', 'Analista', 'Mover la cortina', 'La arrastra para esconder m\u00e1s meses. Todo empieza de nuevo.', [['click', 1], ['look', 2]], 19],
    ['h4-03', 'Analista', 'Volver a un a\u00f1o', 'Lo deja en 1 a\u00f1o y pulsa Revelar lo que pas\u00f3.', [['click', 1], ['click', 2]], 18],
    ['s53-revelado', 'Sistema', 'Decir qui\u00e9n gan\u00f3', 'Los m\u00e9todos se ordenan seg\u00fan lo que fallaron.', [['look', 1], ['look', 3], ['look', 2]], 18],
    ['s55-metodo-por-metodo', 'Analista', 'Comparar uno por uno', 'Cada m\u00e9todo tiene su gr\u00e1fica y su error.', [['look', 1], ['look', 3]], 20],
    ['s57-sala', 'Analista', 'Entender c\u00f3mo piensan', 'Pulsa un m\u00e9todo y ve, animado, c\u00f3mo razona.', [['look', 1], ['look', 2], ['look', 3]], 21],
    ['s59-mezcla', 'Analista', 'Usar la mezcla', 'Cada art\u00edculo usa sus 3 mejores. Prueba uno solo.', [['look', 1], ['look', 3], ['click', 2]], 22],
    ['s60-un-metodo', 'Analista', 'Volver a la mezcla', 'El m\u00e9todo suelto es una opci\u00f3n, pero vuelve a la mezcla.', [['look', 1], ['look', 2], ['click', 3]], 22]] },
  { id: 'h5', titulo: 'El lunes del comprador', perfil: 'operacion', olas: 'Ola 5', resumen: 'Ve lo urgente, entiende por qu\u00e9 y aprueba la compra.', ficha: 'Repuestos, 12 art\u00edculos por comprar ya', pasos: [
    ['s01-modelos', 'Comprador', 'Abrir el d\u00eda', 'Lo urgente est\u00e1 arriba. Abre los art\u00edculos por comprar ya.', [['look', 3], ['click', 8]], 23],
    ['s61-comprar-ya', 'Comprador', 'Ver qu\u00e9 comprar', 'La tabla muestra cu\u00e1nto comprar y qu\u00e9 hacer. Abre el primero.', [['look', 1], ['look', 2], ['look', 3], ['click', 4]], 23],
    ['s62-como-se-calculo', 'Comprador', 'Entender la cantidad', 'Ve lo que se vender\u00eda, la reserva y la compra sugerida.', [['look', 1], ['look', 2], ['look', 3], ['look', 4]], 24],
    ['s66-marcar-compra', 'Comprador', 'Marcar los art\u00edculos', 'Elige dos y pulsa aprobar.', [['check', 1], ['click', 2]], 27],
    ['s67-aprobar-compra', 'Comprador', 'Ajustar y aprobar', 'Cambia una cantidad, revisa el costo y aprueba.', [['fill', 1], ['look', 2], ['look', 4], ['click', 5]], 27],
    ['s68-compra-enviada', 'Sistema', 'Enviar a Requerimientos y Compras', 'Cada art\u00edculo queda como una necesidad en estado Recibido.', [['look', 1], ['look', 2], ['click', 3]], 27],
    ['s69-tabla-enviados', 'Comprador', 'Seguir con lo dem\u00e1s', 'Lo enviado queda marcado y no se puede enviar otra vez.', [['look', 1]], 27]] },
  { id: 'h6', titulo: 'Gerencia revisa si acert\u00f3', perfil: 'consulta', olas: 'Ola 5', resumen: 'Compara lo que se predijo con lo que se vendi\u00f3.', ficha: 'Repuestos, el \u00faltimo a\u00f1o', pasos: [
    ['s01-modelos', 'Gerencia', 'Mirar los modelos', 'Cada tarjeta dice cu\u00e1nto se equivoca. Abre la primera.', [['look', 7], ['click', 4]], 10],
    ['s70-resultados', 'Gerencia', 'Abrir los resultados', 'Ve el resumen y pasa a Predicho y real.', [['look', 2], ['look', 3], ['click', 4]], 28],
    ['s71-predicho-real', 'Gerencia', 'Comparar', 'Las dos l\u00edneas van casi juntas. La tabla da la diferencia.', [['look', 1], ['look', 2], ['look', 3], ['click', 4]], 28],
    ['s72-probar-pasado', 'Gerencia', 'Probar con el a\u00f1o pasado', '[PROPUESTA] Con el pron\u00f3stico habr\u00eda menos d\u00edas sin existencias y m\u00e1s dinero en bodega.', [['look', 1], ['look', 2], ['look', 3]], 29]] },
  { id: 'h7', titulo: '\u00bfNos pasamos del presupuesto?', perfil: 'operacion', olas: 'Ola 6', resumen: 'Gerencia encuentra el rubro que se pasar\u00eda y por qu\u00e9.', ficha: 'Presupuesto 2027, 14 rubros', pasos: [
    ['s73-presupuesto', 'Gerencia', 'Abrir el presupuesto', 'Pulsa Se pasa para ver solo lo grave.', [['click', 1]], 30],
    ['s74-presupuesto-pasa', 'Gerencia', 'Ver los que se pasan', 'Dos rubros. Abre el primero.', [['look', 1], ['look', 3], ['click', 2]], 30],
    ['s76-rubro-pronostico', 'Gerencia', 'Ver hacia d\u00f3nde va', 'La l\u00ednea sube. Pasa a ver la cuenta.', [['look', 1], ['click', 2]], 30],
    ['s75-rubro', 'Gerencia', 'Entender la diferencia', 'Compara lo que se gastar\u00eda con lo aprobado.', [['look', 1], ['look', 2], ['look', 3]], 30],
    ['s77-presupuesto-real', 'Gerencia', 'Saber si creerle', 'Mira qu\u00e9 tanto acert\u00f3 el a\u00f1o pasado.', [['look', 1], ['look', 2]], 30]] },
  { id: 'h8', titulo: '\u00bfY si vendemos m\u00e1s?', perfil: 'operacion', olas: 'Ola 7', resumen: 'El analista prueba un futuro distinto y deja que el sistema aprenda de sus datos.', ficha: 'Repuestos. Los escenarios son [PROPUESTA]', pasos: [
    ['s86-escenario', 'Analista', 'Imaginar un futuro', '[PROPUESTA] Vende 20% m\u00e1s y el proveedor se demora 10 d\u00edas. Lo guarda.', [['look', 1], ['look', 2], ['look', 4], ['fill', 5], ['click', 6]], 36],
    ['s87-escenario-guardado', 'Analista', 'Comparar', '[PROPUESTA] El escenario queda junto a los dem\u00e1s. El pron\u00f3stico real no cambi\u00f3.', [['look', 1], ['look', 2]], 36],
    ['s88-modelo-propio', 'Analista', 'Entrenar el modelo propio', 'El sistema aprende solo con los datos de la empresa.', [['look', 1], ['look', 2], ['look', 3]], 37],
    ['s89-propio-compara', 'Sistema', 'Decir si le gana', 'Art\u00edculo por art\u00edculo, todav\u00eda no le gana a la mezcla. Se usa solo donde acierta m\u00e1s.', [['look', 1], ['look', 2]], 37]] }
];
