/* Historias del simulador. Generado con herramientas/armar.mjs */
window.HISTORIAS = [
 {
  "id": "h1",
  "titulo": "Empresa nueva: de cero a cinco a\u00f1os de ventas",
  "perfil": "configuracion",
  "olas": "Olas 1 y 2",
  "resumen": "El administrador crea los dos Contenedores y carga la historia.",
  "ficha": "EMPRESA DEMO, 4,8 millones de ventas",
  "pasos": [
   {
    "cap": "s10-empresa-nueva",
    "actor": "Administrador",
    "titulo": "Empezar desde cero",
    "texto": "No hay datos. Pulsa Nuevo Contenedor.",
    "a": [
     [
      "look",
      2
     ],
     [
      "click",
      1
     ]
    ],
    "cu": "cu-01"
   },
   {
    "cap": "s11-contenedor-nuevo",
    "actor": "Administrador",
    "titulo": "Crear el Hist\u00f3rico",
    "texto": "Escribe el nombre y deja el tipo Hist\u00f3rico, que guarda millones de ventas.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "look",
      2
     ],
     [
      "check",
      3
     ],
     [
      "click",
      5
     ]
    ],
    "cu": "cu-01"
   },
   {
    "cap": "s12-contenedor-creado",
    "actor": "Administrador",
    "titulo": "Abrir la carga",
    "texto": "El Contenedor qued\u00f3 creado y vac\u00edo. Pulsa Cargar datos.",
    "a": [
     [
      "look",
      2
     ],
     [
      "click",
      1
     ]
    ],
    "cu": "cu-02"
   },
   {
    "cap": "s13-cargar-archivo",
    "actor": "Administrador",
    "titulo": "Elegir el archivo",
    "texto": "Antes de empezar revisa cu\u00e1nto entra y cu\u00e1nto cabe.",
    "a": [
     [
      "pick",
      1
     ],
     [
      "look",
      2
     ],
     [
      "click",
      4
     ]
    ],
    "cu": "cu-02"
   },
   {
    "cap": "s14-carga-partes",
    "actor": "Sistema",
    "titulo": "Cargar por partes",
    "texto": "Una parte falla y se repite sola. Las dem\u00e1s siguen.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ]
    ],
    "cu": "cu-02"
   },
   {
    "cap": "s15-carga-cuadra",
    "actor": "Sistema",
    "titulo": "Comprobar el total",
    "texto": "Lo del archivo y lo cargado suman igual.",
    "a": [
     [
      "look",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-02"
   },
   {
    "cap": "h1-07",
    "actor": "Administrador",
    "titulo": "Crear el segundo Contenedor",
    "texto": "Las ventas ya est\u00e1n. Falta saber cu\u00e1nto hay en bodega.",
    "a": [
     [
      "look",
      2
     ],
     [
      "click",
      1
     ]
    ],
    "cu": "cu-08"
   },
   {
    "cap": "s28-existencias-nuevo",
    "actor": "Administrador",
    "titulo": "Preparar las existencias",
    "texto": "Elige las columnas de existencias. Cada dato lleva su fecha.",
    "a": [
     [
      "pick",
      2
     ],
     [
      "fill",
      1
     ],
     [
      "look",
      3
     ],
     [
      "click",
      4
     ]
    ],
    "cu": "cu-08"
   },
   {
    "cap": "s29-existencias-vacio",
    "actor": "Administrador",
    "titulo": "Cargar las existencias",
    "texto": "Pulsa Cargar datos en la tarjeta nueva.",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-08"
   },
   {
    "cap": "h1-10",
    "actor": "Sistema",
    "titulo": "Todo listo para pronosticar",
    "texto": "Ya est\u00e1n las ventas y las existencias.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ]
    ],
    "cu": "cu-08"
   }
  ]
 },
 {
  "id": "h2",
  "titulo": "Un mes en cero que no cuadra",
  "perfil": "operacion",
  "olas": "Ola 2",
  "resumen": "El analista confirma si no hubo ventas o si el art\u00edculo estaba agotado.",
  "ficha": "Repuestos, un mes por confirmar",
  "pasos": [
   {
    "cap": "s25-mes-en-cero",
    "actor": "Sistema",
    "titulo": "Avisar",
    "texto": "Encontr\u00f3 un mes en cero que no parece normal, y pregunta.",
    "a": [
     [
      "look",
      2
     ],
     [
      "click",
      1
     ]
    ],
    "cu": "cu-07"
   },
   {
    "cap": "s26-confirmar-mes",
    "actor": "Analista",
    "titulo": "Responder",
    "texto": "Ese mes el art\u00edculo estaba agotado. Lo confirma.",
    "a": [
     [
      "look",
      1
     ],
     [
      "click",
      3
     ]
    ],
    "cu": "cu-07"
   },
   {
    "cap": "s27-mes-confirmado",
    "actor": "Sistema",
    "titulo": "Corregir el pron\u00f3stico",
    "texto": "El mes deja de contar como falta de ventas.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-07"
   },
   {
    "cap": "h2-04",
    "actor": "Analista",
    "titulo": "Ver la tabla al d\u00eda",
    "texto": "El aviso ya no est\u00e1 y los n\u00fameros se recalcularon.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ]
    ],
    "cu": "cu-07"
   }
  ]
 },
 {
  "id": "h3",
  "titulo": "El primer modelo",
  "perfil": "operacion",
  "olas": "Ola 3",
  "resumen": "El analista crea un modelo con el asistente y lo calcula mientras hace otra cosa.",
  "ficha": "Repuestos de la bodega norte, 48 art\u00edculos",
  "pasos": [
   {
    "cap": "s32-sin-modelos",
    "actor": "Analista",
    "titulo": "Crear un modelo",
    "texto": "Ya hay datos. Pulsa Nuevo modelo.",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-11"
   },
   {
    "cap": "s33-asistente-tipo",
    "actor": "Analista",
    "titulo": "Decir qu\u00e9 predecir",
    "texto": "Elige inventario de repuestos y le pone nombre.",
    "a": [
     [
      "look",
      1
     ],
     [
      "fill",
      2
     ],
     [
      "click",
      3
     ]
    ],
    "cu": "cu-11"
   },
   {
    "cap": "s34-asistente-datos",
    "actor": "Analista",
    "titulo": "Elegir los datos",
    "texto": "Usa el Hist\u00f3rico de ventas. El sistema reconoce las columnas.",
    "a": [
     [
      "click",
      1
     ],
     [
      "look",
      2
     ],
     [
      "click",
      3
     ]
    ],
    "cu": "cu-11"
   },
   {
    "cap": "s35-asistente-metodos",
    "actor": "Analista",
    "titulo": "Elegir los m\u00e9todos",
    "texto": "Deja los 17. Cada art\u00edculo mezclar\u00e1 sus 3 mejores.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ],
     [
      "click",
      3
     ]
    ],
    "cu": "cu-12"
   },
   {
    "cap": "s36-asistente-ciegas",
    "actor": "Analista",
    "titulo": "Ponerlos a prueba",
    "texto": "Aprenden con 5 a\u00f1os y se les esconde el \u00faltimo.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ],
     [
      "look",
      3
     ],
     [
      "click",
      4
     ]
    ],
    "cu": "cu-11"
   },
   {
    "cap": "s37-asistente-avisos",
    "actor": "Analista",
    "titulo": "Decidir cu\u00e1ndo avisar",
    "texto": "Revisa los avisos y pulsa Crear y calcular.",
    "a": [
     [
      "look",
      1
     ],
     [
      "pick",
      2
     ],
     [
      "click",
      3
     ]
    ],
    "cu": "cu-11"
   },
   {
    "cap": "s39-calculando",
    "actor": "Sistema",
    "titulo": "Calcular",
    "texto": "Los m\u00e9todos compiten. El analista no quiere esperar.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ],
     [
      "click",
      3
     ]
    ],
    "cu": "cu-13"
   },
   {
    "cap": "s40-segundo-plano",
    "actor": "Analista",
    "titulo": "Seguir trabajando",
    "texto": "El c\u00e1lculo sigue abajo. Va a mirar las corridas.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ],
     [
      "click",
      3
     ]
    ],
    "cu": "cu-13"
   },
   {
    "cap": "s41-corrida-viva",
    "actor": "Sistema",
    "titulo": "Anotar la corrida",
    "texto": "El c\u00e1lculo de ahora aparece de primero en la lista.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-13"
   },
   {
    "cap": "h3-10",
    "actor": "Sistema",
    "titulo": "Terminar",
    "texto": "Listo. Dice qu\u00e9 m\u00e9todo ayud\u00f3 m\u00e1s.",
    "a": [
     [
      "look",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-13"
   },
   {
    "cap": "h3-11",
    "actor": "Analista",
    "titulo": "Ver el primer pron\u00f3stico",
    "texto": "Cada art\u00edculo tiene su color y su compra sugerida.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ]
    ],
    "cu": "cu-13"
   }
  ]
 },
 {
  "id": "h4",
  "titulo": "\u00bfCu\u00e1l m\u00e9todo acierta?",
  "perfil": "operacion",
  "olas": "Ola 4",
  "resumen": "El analista esconde un a\u00f1o, deja que los m\u00e9todos lo adivinen y luego lo revela.",
  "ficha": "Repuestos, 17 m\u00e9todos a prueba",
  "pasos": [
   {
    "cap": "s52-ciegas",
    "actor": "Analista",
    "titulo": "Esconder un a\u00f1o",
    "texto": "Los m\u00e9todos aprenden con 5 a\u00f1os. El \u00faltimo queda tapado.",
    "a": [
     [
      "look",
      2
     ],
     [
      "look",
      3
     ],
     [
      "look",
      4
     ]
    ],
    "cu": "cu-18"
   },
   {
    "cap": "s54-cortina",
    "actor": "Analista",
    "titulo": "Mover la cortina",
    "texto": "La arrastra para esconder m\u00e1s meses. Todo empieza de nuevo.",
    "a": [
     [
      "click",
      1
     ],
     [
      "look",
      2
     ]
    ],
    "cu": "cu-19"
   },
   {
    "cap": "h4-03",
    "actor": "Analista",
    "titulo": "Volver a un a\u00f1o",
    "texto": "Lo deja en 1 a\u00f1o y pulsa Revelar lo que pas\u00f3.",
    "a": [
     [
      "click",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-18"
   },
   {
    "cap": "s53-revelado",
    "actor": "Sistema",
    "titulo": "Decir qui\u00e9n gan\u00f3",
    "texto": "Los m\u00e9todos se ordenan seg\u00fan lo que fallaron.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      3
     ],
     [
      "look",
      2
     ]
    ],
    "cu": "cu-18"
   },
   {
    "cap": "s55-metodo-por-metodo",
    "actor": "Analista",
    "titulo": "Comparar uno por uno",
    "texto": "Cada m\u00e9todo tiene su gr\u00e1fica y su error.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      3
     ]
    ],
    "cu": "cu-20"
   },
   {
    "cap": "s57-sala",
    "actor": "Analista",
    "titulo": "Entender c\u00f3mo piensan",
    "texto": "Pulsa un m\u00e9todo y ve, animado, c\u00f3mo razona.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ],
     [
      "look",
      3
     ]
    ],
    "cu": "cu-21"
   },
   {
    "cap": "s59-mezcla",
    "actor": "Analista",
    "titulo": "Usar la mezcla",
    "texto": "Cada art\u00edculo usa sus 3 mejores. Prueba uno solo.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      3
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-22"
   },
   {
    "cap": "s60-un-metodo",
    "actor": "Analista",
    "titulo": "Volver a la mezcla",
    "texto": "El m\u00e9todo suelto es una opci\u00f3n, pero vuelve a la mezcla.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ],
     [
      "click",
      3
     ]
    ],
    "cu": "cu-22"
   }
  ]
 },
 {
  "id": "h5",
  "titulo": "El lunes del comprador",
  "perfil": "operacion",
  "olas": "Ola 5",
  "resumen": "Ve lo urgente, entiende por qu\u00e9 y aprueba la compra.",
  "ficha": "Repuestos, 12 art\u00edculos por comprar ya",
  "pasos": [
   {
    "cap": "s01-modelos",
    "actor": "Comprador",
    "titulo": "Abrir el d\u00eda",
    "texto": "Lo urgente est\u00e1 arriba. Abre los art\u00edculos por comprar ya.",
    "a": [
     [
      "look",
      3
     ],
     [
      "click",
      8
     ]
    ],
    "cu": "cu-23"
   },
   {
    "cap": "s61-comprar-ya",
    "actor": "Comprador",
    "titulo": "Ver qu\u00e9 comprar",
    "texto": "La tabla muestra cu\u00e1nto comprar y qu\u00e9 hacer. Abre el primero.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ],
     [
      "look",
      3
     ],
     [
      "click",
      4
     ]
    ],
    "cu": "cu-23"
   },
   {
    "cap": "s62-como-se-calculo",
    "actor": "Comprador",
    "titulo": "Entender la cantidad",
    "texto": "Ve lo que se vender\u00eda, la reserva y la compra sugerida.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ],
     [
      "look",
      3
     ],
     [
      "look",
      4
     ]
    ],
    "cu": "cu-24"
   },
   {
    "cap": "s66-marcar-compra",
    "actor": "Comprador",
    "titulo": "Marcar los art\u00edculos",
    "texto": "Elige dos y pulsa aprobar.",
    "a": [
     [
      "check",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-27"
   },
   {
    "cap": "s67-aprobar-compra",
    "actor": "Comprador",
    "titulo": "Ajustar y aprobar",
    "texto": "Cambia una cantidad, revisa el costo y aprueba.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "look",
      2
     ],
     [
      "look",
      4
     ],
     [
      "click",
      5
     ]
    ],
    "cu": "cu-27"
   },
   {
    "cap": "s68-compra-enviada",
    "actor": "Sistema",
    "titulo": "Enviar a Requerimientos y Compras",
    "texto": "Cada art\u00edculo queda como una necesidad en estado Recibido.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ],
     [
      "click",
      3
     ]
    ],
    "cu": "cu-27"
   },
   {
    "cap": "s69-tabla-enviados",
    "actor": "Comprador",
    "titulo": "Seguir con lo dem\u00e1s",
    "texto": "Lo enviado queda marcado y no se puede enviar otra vez.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-27"
   }
  ]
 },
 {
  "id": "h6",
  "titulo": "Gerencia revisa si acert\u00f3",
  "perfil": "consulta",
  "olas": "Ola 5",
  "resumen": "Compara lo que se predijo con lo que se vendi\u00f3.",
  "ficha": "Repuestos, el \u00faltimo a\u00f1o",
  "pasos": [
   {
    "cap": "s01-modelos",
    "actor": "Gerencia",
    "titulo": "Mirar los modelos",
    "texto": "Cada tarjeta dice cu\u00e1nto se equivoca. Abre la primera.",
    "a": [
     [
      "look",
      7
     ],
     [
      "click",
      4
     ]
    ],
    "cu": "cu-10"
   },
   {
    "cap": "s70-resultados",
    "actor": "Gerencia",
    "titulo": "Abrir los resultados",
    "texto": "Ve el resumen y pasa a Predicho y real.",
    "a": [
     [
      "look",
      2
     ],
     [
      "look",
      3
     ],
     [
      "click",
      4
     ]
    ],
    "cu": "cu-28"
   },
   {
    "cap": "s71-predicho-real",
    "actor": "Gerencia",
    "titulo": "Comparar",
    "texto": "Las dos l\u00edneas van casi juntas. La tabla da la diferencia.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ],
     [
      "look",
      3
     ],
     [
      "click",
      4
     ]
    ],
    "cu": "cu-28"
   },
   {
    "cap": "s72-probar-pasado",
    "actor": "Gerencia",
    "titulo": "Probar con el a\u00f1o pasado",
    "texto": "[PROPUESTA] Con el pron\u00f3stico habr\u00eda menos d\u00edas sin existencias y m\u00e1s dinero en bodega.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ],
     [
      "look",
      3
     ]
    ],
    "cu": "cu-29"
   }
  ]
 },
 {
  "id": "h7",
  "titulo": "\u00bfNos pasamos del presupuesto?",
  "perfil": "operacion",
  "olas": "Ola 6",
  "resumen": "Gerencia encuentra el rubro que se pasar\u00eda y por qu\u00e9.",
  "ficha": "Presupuesto 2027, 14 rubros",
  "pasos": [
   {
    "cap": "s73-presupuesto",
    "actor": "Gerencia",
    "titulo": "Abrir el presupuesto",
    "texto": "Pulsa Se pasa para ver solo lo grave.",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-30"
   },
   {
    "cap": "s74-presupuesto-pasa",
    "actor": "Gerencia",
    "titulo": "Ver los que se pasan",
    "texto": "Dos rubros. Abre el primero.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      3
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-30"
   },
   {
    "cap": "s76-rubro-pronostico",
    "actor": "Gerencia",
    "titulo": "Ver hacia d\u00f3nde va",
    "texto": "La l\u00ednea sube. Pasa a ver la cuenta.",
    "a": [
     [
      "look",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-30"
   },
   {
    "cap": "s75-rubro",
    "actor": "Gerencia",
    "titulo": "Entender la diferencia",
    "texto": "Compara lo que se gastar\u00eda con lo aprobado.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ],
     [
      "look",
      3
     ]
    ],
    "cu": "cu-30"
   },
   {
    "cap": "s77-presupuesto-real",
    "actor": "Gerencia",
    "titulo": "Saber si creerle",
    "texto": "Mira qu\u00e9 tanto acert\u00f3 el a\u00f1o pasado.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ]
    ],
    "cu": "cu-30"
   }
  ]
 },
 {
  "id": "h8",
  "titulo": "\u00bfY si vendemos m\u00e1s?",
  "perfil": "operacion",
  "olas": "Ola 7",
  "resumen": "El analista prueba un futuro distinto y deja que el sistema aprenda de sus datos.",
  "ficha": "Repuestos. Los escenarios son [PROPUESTA]",
  "pasos": [
   {
    "cap": "s86-escenario",
    "actor": "Analista",
    "titulo": "Imaginar un futuro",
    "texto": "[PROPUESTA] Vende 20% m\u00e1s y el proveedor se demora 10 d\u00edas. Lo guarda.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ],
     [
      "look",
      4
     ],
     [
      "fill",
      5
     ],
     [
      "click",
      6
     ]
    ],
    "cu": "cu-36"
   },
   {
    "cap": "s87-escenario-guardado",
    "actor": "Analista",
    "titulo": "Comparar",
    "texto": "[PROPUESTA] El escenario queda junto a los dem\u00e1s. El pron\u00f3stico real no cambi\u00f3.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ]
    ],
    "cu": "cu-36"
   },
   {
    "cap": "s88-modelo-propio",
    "actor": "Analista",
    "titulo": "Entrenar el modelo propio",
    "texto": "El sistema aprende solo con los datos de la empresa.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ],
     [
      "look",
      3
     ]
    ],
    "cu": "cu-37"
   },
   {
    "cap": "s89-propio-compara",
    "actor": "Sistema",
    "titulo": "Decir si le gana",
    "texto": "Art\u00edculo por art\u00edculo, todav\u00eda no le gana a la mezcla. Se usa solo donde acierta m\u00e1s.",
    "a": [
     [
      "look",
      1
     ],
     [
      "look",
      2
     ]
    ],
    "cu": "cu-37"
   }
  ]
 }
];
