/* Generado: historias de usuario del simulador de Precios de Transferencia (pasos, capturas, acciones y caso de uso). */
window.HISTORIAS = [
 {
  "id": "h1",
  "titulo": "Nueva temporada: par\xe1metros del a\xf1o gravable",
  "perfil": "config",
  "resumen": "Antes de la temporada, Metodolog\xeda carga la UVT 2026 con su fuente. El sistema no deja trabajar un a\xf1o en borrador; la Socia lo aprueba y desde ah\xed se calculan los vencimientos.",
  "ficha": "FIRMA DEMO PT \xb7 Par\xe1metros AG 2026 \xb7 UVT $ 52.374 [Verificar]",
  "pasos": [
   {
    "cap": "h1-01",
    "actor": "Metodolog\xeda",
    "titulo": "Edita la UVT del a\xf1o",
    "texto": "En Par\xe1metros del a\xf1o, Laura (metodolog\xeda) revisa el AG 2026, que est\xe1 en Borrador, y escribe la UVT. Cada cifra muestra su fuente legal.",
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
      3
     ]
    ],
    "cu": "cu-01"
   },
   {
    "cap": "h1-02",
    "actor": "Metodolog\xeda",
    "titulo": "Intenta aprobar",
    "texto": "Pulsa \xabAprobar par\xe1metros\xbb. El sistema no lo permite: quien prepara las cifras no las aprueba (segregaci\xf3n de funciones).",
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
    "cu": "cu-02"
   },
   {
    "cap": "h1-03",
    "actor": "Gerente",
    "titulo": "Un encargo del AG 2026",
    "texto": "Andr\xe9s (gerente) abre \xabNuevo encargo\xbb, elige COMERCIAL EJEMPLO S.A.S. y el a\xf1o gravable 2026.",
    "a": [
     [
      "pick",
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
    "cu": "cu-03"
   },
   {
    "cap": "h1-04",
    "actor": "Sistema",
    "titulo": "Bloqueado: a\xf1o en borrador",
    "texto": "Al llegar a las cifras del a\xf1o el asistente se detiene: los par\xe1metros 2026 siguen en borrador (RN-PT-01).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-03"
   },
   {
    "cap": "h1-05",
    "actor": "Socia",
    "titulo": "La socia revisa y aprueba",
    "texto": "Sof\xeda (socia) entra a Par\xe1metros del a\xf1o, revisa las cifras y sus fuentes y pulsa \xabAprobar par\xe1metros\xbb.",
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
    "cap": "h1-06",
    "actor": "Sistema",
    "titulo": "A\xf1o aprobado",
    "texto": "El AG 2026 queda Aprobado, con qui\xe9n y cu\xe1ndo. Desde ahora se pueden crear encargos de ese a\xf1o.",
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
    "cap": "h1-07",
    "actor": "Sistema",
    "titulo": "Calendario de vencimientos",
    "texto": "Con los par\xe1metros aprobados, el calendario calcula el d\xeda h\xe1bil de vencimiento por el \xfaltimo d\xedgito del NIT y la fecha del informe pa\xeds por pa\xeds.",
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
    "cu": "cu-05"
   }
  ]
 },
 {
  "id": "h2",
  "titulo": "Encargo nuevo: de la biblioteca a la activaci\xf3n por la socia",
  "perfil": "firma",
  "resumen": "Metodolog\xeda publica la versi\xf3n 4 de la biblioteca con un subt\xedtulo nuevo. El gerente registra un cliente nuevo; el encargo nace en Borrador con el \xe1rbol vigente (que ya trae el subt\xedtulo nuevo) y la lista de insumos. La socia lo revisa y lo activa: se ancla la biblioteca, sale el aviso al cliente sin cifras y las tarjetas llegan al tablero.",
  "ficha": "Biblioteca v4 \xb7 NUEVA DEMO EXPORT S.A.S. \xb7 NIT 999.000.011 \xb7 AG 2025",
  "pasos": [
   {
    "cap": "h2-01",
    "actor": "Metodolog\xeda",
    "titulo": "La biblioteca vigente",
    "texto": "Laura (metodolog\xeda) abre la Biblioteca: el \xe1rbol del informe local, el historial de versiones y cu\xe1ntos encargos est\xe1n anclados a cada versi\xf3n. Pulsa \xabNuevo subt\xedtulo\xbb.",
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
    "cu": "cu-33"
   },
   {
    "cap": "h2-02",
    "actor": "Metodolog\xeda",
    "titulo": "Subt\xedtulo 2.9",
    "texto": "Crea el 2.9 \xabReestructuraciones empresariales del a\xf1o\xbb, con su insumo (F4), su protocolo y su plantilla. Pulsa \xabPublicar v4\xbb.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "fill",
      2
     ],
     [
      "fill",
      3
     ],
     [
      "fill",
      4
     ],
     [
      "click",
      5
     ]
    ],
    "cu": "cu-33"
   },
   {
    "cap": "h2-03",
    "actor": "Sistema",
    "titulo": "Versi\xf3n 4 publicada",
    "texto": "La v4 queda en el historial. Los 10 encargos activos siguen anclados a la v3: el 2.9 solo llegar\xe1 a los encargos nuevos (RN-PT-04).",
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
    "cu": "cu-33"
   },
   {
    "cap": "h2-04",
    "actor": "Gerente",
    "titulo": "Nuevo encargo",
    "texto": "En la grilla de encargos, Andr\xe9s (gerente) pulsa \xabNuevo encargo\xbb.",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-08"
   },
   {
    "cap": "h2-05",
    "actor": "Gerente",
    "titulo": "Cliente y NIT",
    "texto": "Escribe la raz\xf3n social y el NIT 999.000.011: el d\xedgito de verificaci\xf3n se calcula solo. Por error digita 0 como DV y pulsa \xabSiguiente\xbb.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "fill",
      2
     ],
     [
      "look",
      3
     ],
     [
      "fill",
      4
     ],
     [
      "click",
      5
     ]
    ],
    "cu": "cu-06"
   },
   {
    "cap": "h2-06",
    "actor": "Sistema",
    "titulo": "DV inv\xe1lido",
    "texto": "El asistente no deja seguir: el DV no corresponde al m\xf3dulo 11 de la DIAN y lo dice junto al campo.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-06"
   },
   {
    "cap": "h2-07",
    "actor": "Gerente",
    "titulo": "Corrige el DV",
    "texto": "Escribe el DV correcto y pasa a los vinculados.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-06"
   },
   {
    "cap": "h2-08",
    "actor": "Gerente",
    "titulo": "Vinculado del exterior",
    "texto": "Agrega Nueva Demo Inc., domiciliada en Bahamas (jurisdicci\xf3n no cooperante), con su Tax ID.",
    "a": [
     [
      "click",
      1
     ],
     [
      "fill",
      2
     ],
     [
      "pick",
      3
     ],
     [
      "fill",
      4
     ],
     [
      "click",
      5
     ]
    ],
    "cu": "cu-07"
   },
   {
    "cap": "h2-09",
    "actor": "Gerente",
    "titulo": "Cifras del a\xf1o",
    "texto": "Escribe el patrimonio ($ 6.000 millones) y los ingresos ($ 4.000 millones). El sistema los convierte a UVT con el valor aprobado del a\xf1o.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "fill",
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
    "cu": "cu-04"
   },
   {
    "cap": "h2-10",
    "actor": "Gerente",
    "titulo": "Operaciones con vinculados",
    "texto": "Registra la compra de inventarios a Nueva Demo Inc. por $ 2.500 millones. Debajo, el sistema mide cada tipo de operaci\xf3n contra los topes del informe local.",
    "a": [
     [
      "click",
      1
     ],
     [
      "pick",
      2
     ],
     [
      "fill",
      3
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
    "cu": "cu-04"
   },
   {
    "cap": "h2-11",
    "actor": "Sistema",
    "titulo": "Obligaciones con su porqu\xe9",
    "texto": "El sistema muestra qu\xe9 obligaciones tiene el cliente y por qu\xe9: la regla, la cifra que la activ\xf3 y la fuente legal. Por la operaci\xf3n con Bahamas declara aunque no supere los topes.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-04"
   },
   {
    "cap": "h2-12",
    "actor": "Gerente",
    "titulo": "Flujos programados",
    "texto": "Revisa cu\xe1ntos d\xedas antes del vencimiento se dispara cada flujo y qui\xe9n responde. Pulsa \xabCrear encargo\xbb.",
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
    "cu": "cu-48"
   },
   {
    "cap": "h2-13",
    "actor": "Sistema",
    "titulo": "Encargo creado en Borrador",
    "texto": "ENC-25-011 aparece en la grilla con sus obligaciones, su vencimiento y su sem\xe1foro. Nace en Borrador: ning\xfan flujo se dispara hasta que la socia lo active.",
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
   },
   {
    "cap": "h2-14",
    "actor": "Gerente",
    "titulo": "\xc1rbol e insumos del encargo",
    "texto": "En la pesta\xf1a Documento del encargo nuevo ve el \xe1rbol provisional de la biblioteca vigente (v4, ya con el 2.9), todas las secciones Pendientes, y la lista de insumos que el \xe1rbol le pedir\xe1 al cliente.",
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
    "cu": "cu-08"
   },
   {
    "cap": "h2-15",
    "actor": "Socia",
    "titulo": "La socia revisa",
    "texto": "Sof\xeda (socia) abre el encargo en Borrador y pulsa \xabActivar encargo\xbb.",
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
    "cu": "cu-09"
   },
   {
    "cap": "h2-16",
    "actor": "Socia",
    "titulo": "El aviso al cliente",
    "texto": "Antes de confirmar ve la versi\xf3n de la biblioteca que se anclar\xe1, los flujos que se disparan y el aviso que recibe el cliente: sin cifras, sin vinculados y sin adjuntos (RN-PT-96). Pulsa \xabActivar y enviar aviso\xbb.",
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
    "cu": "cu-09"
   },
   {
    "cap": "h2-17",
    "actor": "Sistema",
    "titulo": "Encargo activo",
    "texto": "El encargo queda activo con la biblioteca v4 anclada; la bit\xe1cora registra qui\xe9n lo activ\xf3 y el aviso enviado (correo simulado).",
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
    "cu": "cu-09"
   },
   {
    "cap": "h2-18",
    "actor": "Sistema",
    "titulo": "Tarjetas en el tablero",
    "texto": "Los flujos cuya fecha de disparo ya pas\xf3 crean sus tarjetas en el Tablero PT.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-09"
   }
  ]
 },
 {
  "id": "h3",
  "titulo": "Primer d\xeda del cliente en el portal",
  "perfil": "cliente",
  "resumen": "Mario, administrador de EMPRESA DEMO S.A.S., entra al portal, ve lo que le falta, diligencia el F1 con una correcci\xf3n, adjunta el organigrama (queda en el expediente con RI-nn y huella) y lo env\xeda con la declaraci\xf3n de veracidad. Su vista no muestra borradores ni compuertas de la firma.",
  "ficha": "EMPRESA DEMO S.A.S. \xb7 ENC-25-001 \xb7 AG 2025",
  "pasos": [
   {
    "cap": "h3-01",
    "actor": "Cliente",
    "titulo": "Qu\xe9 me falta",
    "texto": "Al entrar, Mario ve cu\xe1ntos formularios le faltan, el vencimiento y el avance de cada uno. Abre el F1.",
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
    "cu": "cu-10"
   },
   {
    "cap": "h3-02",
    "actor": "Cliente",
    "titulo": "Un DV equivocado",
    "texto": "En el F1 escribe el DV 9: el campo se marca en rojo al instante y dice por qu\xe9. Cada cambio se guarda solo y el avance sube.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "look",
      2
     ]
    ],
    "cu": "cu-15"
   },
   {
    "cap": "h3-03",
    "actor": "Cliente",
    "titulo": "Corrige y adjunta",
    "texto": "Corrige el DV y adjunta el organigrama del grupo (carga simulada): queda en el expediente con su RI-nn, su versi\xf3n y su huella SHA-256. Pulsa \xabEnviar a la firma\xbb.",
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
      "click",
      3
     ]
    ],
    "cu": "cu-15"
   },
   {
    "cap": "h3-04",
    "actor": "Cliente",
    "titulo": "Declaraci\xf3n de veracidad",
    "texto": "Antes de enviar, el sistema pide la declaraci\xf3n de veracidad. Mario la marca y confirma.",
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
    "cu": "cu-15"
   },
   {
    "cap": "h3-05",
    "actor": "Sistema",
    "titulo": "F1 enviado",
    "texto": "El F1 queda Enviado (con qui\xe9n lo declar\xf3 y cu\xe1ndo) y el portal actualiza lo que falta.",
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
    "cu": "cu-15"
   },
   {
    "cap": "h3-06",
    "actor": "Cliente",
    "titulo": "Su encargo, sin borradores",
    "texto": "Mario abre su encargo: solo ve Resumen, Formularios y Flujos, sus obligaciones y la zona de entregables (vac\xeda hasta que la firma publique). Las compuertas, los hallazgos y los borradores de la firma no se muestran (RN-PT-95).",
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
    "cu": "cu-12"
   }
  ]
 },
 {
  "id": "h4",
  "titulo": "Primer ingreso seguro, equipo del cliente y permisos",
  "perfil": "cliente",
  "resumen": "Elena (COMERCIAL EJEMPLO) entra por primera vez: invitaci\xf3n de 72 horas, doble factor y autorizaci\xf3n de datos. Mario invita a un asesor externo solo para el F2 (sin fecha de vencimiento no se puede). Paula solo diligencia sus secciones y, si pega la URL de un archivo de otro cliente, el sistema la rechaza y lo registra.",
  "ficha": "COMERCIAL EJEMPLO S.A.S. y EMPRESA DEMO S.A.S. \xb7 portal del cliente",
  "pasos": [
   {
    "cap": "h4-01",
    "actor": "Cliente",
    "titulo": "Invitaci\xf3n y doble factor",
    "texto": "Elena fue invitada el 14/07 (la invitaci\xf3n vale 72 horas). Al entrar, el portal le pide el c\xf3digo de 6 d\xedgitos que lleg\xf3 a su correo.",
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
    "cu": "cu-10"
   },
   {
    "cap": "h4-02",
    "actor": "Sistema",
    "titulo": "C\xf3digo equivocado",
    "texto": "Con un c\xf3digo equivocado no entra.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "look",
      2
     ]
    ],
    "cu": "cu-10"
   },
   {
    "cap": "h4-03",
    "actor": "Cliente",
    "titulo": "Autoriza el tratamiento de datos",
    "texto": "Con el c\xf3digo correcto pasa al segundo paso: autoriza el tratamiento de sus datos personales (Ley 1581 de 2012) y pulsa \xabEntrar al portal\xbb.",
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
    "cu": "cu-10"
   },
   {
    "cap": "h4-04",
    "actor": "Sistema",
    "titulo": "Qu\xe9 le falta",
    "texto": "Entra a su portal y ve lo que le falta. El primer ingreso queda en la bit\xe1cora de sus encargos.",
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
    "cu": "cu-10"
   },
   {
    "cap": "h4-05",
    "actor": "Cliente",
    "titulo": "Mario invita a su equipo",
    "texto": "Mario (EMPRESA DEMO) pulsa \xabInvitar\xbb en Equipo de su empresa: invita a un asesor externo solo para el F2 y olvida la fecha de vencimiento.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "pick",
      2
     ],
     [
      "check",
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
    "cap": "h4-06",
    "actor": "Sistema",
    "titulo": "Externo sin fecha: no",
    "texto": "Un invitado externo necesita fecha de vencimiento del acceso (RN-PT-98): la invitaci\xf3n no se env\xeda.",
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
    "cu": "cu-11"
   },
   {
    "cap": "h4-07",
    "actor": "Cliente",
    "titulo": "Con fecha s\xed",
    "texto": "Pone el vencimiento 30/09/2026 y env\xeda: la invitaci\xf3n vale 72 horas y el correo no lleva cifras ni adjuntos (simulado).",
    "a": [
     [
      "fill",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-11"
   },
   {
    "cap": "h4-08",
    "actor": "Sistema",
    "titulo": "Equipo con su secci\xf3n",
    "texto": "Tom\xe1s queda invitado con la secci\xf3n F2 y acceso hasta el 30/09/2026.",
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
    "cu": "cu-11"
   },
   {
    "cap": "h4-09",
    "actor": "Gerente",
    "titulo": "La firma ve los accesos",
    "texto": "En la ficha del encargo, pesta\xf1a Formularios, Andr\xe9s ve los accesos del cliente: qui\xe9n est\xe1 activo, qu\xe9 secciones tiene y las invitaciones pendientes.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-11"
   },
   {
    "cap": "h4-10",
    "actor": "Colaboradora",
    "titulo": "Solo sus secciones",
    "texto": "Paula (colaboradora) tiene asignados el F2 y el F3: el F1 y el F4 aparecen como asignados a otro usuario y no se abren.",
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
    "cu": "cu-12"
   },
   {
    "cap": "h4-11",
    "actor": "Colaboradora",
    "titulo": "Una URL ajena",
    "texto": "Pega en el navegador la direcci\xf3n de un archivo de otro cliente (COMERCIAL EJEMPLO) y pulsa \xabAbrir\xbb.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-12"
   },
   {
    "cap": "h4-12",
    "actor": "Sistema",
    "titulo": "Acceso denegado",
    "texto": "El servidor revisa que el archivo sea de su empresa: responde 403 y registra el intento con usuario, hora e IP.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-12"
   },
   {
    "cap": "h4-13",
    "actor": "Gerente",
    "titulo": "El intento en la bit\xe1cora",
    "texto": "El intento queda en la bit\xe1cora del encargo de COMERCIAL EJEMPLO, donde la firma lo ve.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-12"
   }
  ]
 },
 {
  "id": "h5",
  "titulo": "Insumos con problemas hasta pasar la compuerta C-ARR",
  "perfil": "firma cliente",
  "resumen": "La firma observa un campo del F2 y lo devuelve; el cliente responde y escribe una tasa con error de escala. El tablero no deja adelantar el trabajo sin insumos. La socia no aprueba el arranque mientras falte el F4; cuando todo est\xe1 aceptado, aprueba C-ARR y el encargo pasa a An\xe1lisis. Al final se invita a un auditor externo con vencimiento.",
  "ficha": "EMPRESA DEMO S.A.S. \xb7 ENC-25-001 \xb7 formularios F1 a F4",
  "pasos": [
   {
    "cap": "h5-01",
    "actor": "Gerente",
    "titulo": "Revisa el F2",
    "texto": "En la ficha de EMPRESA DEMO, pesta\xf1a Formularios, Andr\xe9s ve el estado de cada formulario y abre el F2 que envi\xf3 el cliente.",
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
    "cu": "cu-19"
   },
   {
    "cap": "h5-02",
    "actor": "Gerente",
    "titulo": "Observa un campo",
    "texto": "Junto al campo Contratos pulsa \xabObservar\xbb y escribe qu\xe9 falta: la versi\xf3n firmada por las dos partes.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-19"
   },
   {
    "cap": "h5-03",
    "actor": "Gerente",
    "titulo": "Devuelve con la observaci\xf3n",
    "texto": "La observaci\xf3n queda Abierta en el campo. Pulsa \xabDevolver\xbb: el F2 vuelve al cliente con esa observaci\xf3n.",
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
    "cu": "cu-19"
   },
   {
    "cap": "h5-04",
    "actor": "Cliente",
    "titulo": "El cliente ve la observaci\xf3n",
    "texto": "En su portal, Mario abre el F2 Devuelto y ve la observaci\xf3n en el mismo campo. Pulsa \xabResponder\xbb.",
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
    "cu": "cu-19"
   },
   {
    "cap": "h5-05",
    "actor": "Cliente",
    "titulo": "Responde",
    "texto": "Escribe su respuesta: se adjunt\xf3 la versi\xf3n firmada.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-19"
   },
   {
    "cap": "h5-06",
    "actor": "Cliente",
    "titulo": "Tasa con error de escala",
    "texto": "La observaci\xf3n queda Respondida. Mario escribe la tasa del pr\xe9stamo: 6800 (quer\xeda 6,8 %). El campo se marca: parece un error de escala x1.000 (RN-PT-51).",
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
      "look",
      3
     ]
    ],
    "cu": "cu-20"
   },
   {
    "cap": "h5-07",
    "actor": "Cliente",
    "titulo": "Corrige y env\xeda",
    "texto": "Corrige la tasa a 6,8 y pulsa \xabEnviar a la firma\xbb.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-20"
   },
   {
    "cap": "h5-08",
    "actor": "Cliente",
    "titulo": "Con veracidad",
    "texto": "Marca la declaraci\xf3n de veracidad y confirma el env\xedo.",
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
    "cu": "cu-20"
   },
   {
    "cap": "h5-09",
    "actor": "Gerente",
    "titulo": "El tablero no deja adelantar",
    "texto": "En el Tablero PT, Andr\xe9s intenta llevar la tarjeta IL de EMPRESA DEMO a An\xe1lisis. El tablero lo impide: faltan insumos del cliente (RN-PT-40) y queda en la bit\xe1cora.",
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
      "look",
      3
     ]
    ],
    "cu": "cu-21"
   },
   {
    "cap": "h5-10",
    "actor": "Gerente",
    "titulo": "Cierra la observaci\xf3n y acepta",
    "texto": "Andr\xe9s abre el F2 reenviado, lee la respuesta, pulsa \xabCerrar observaci\xf3n\xbb y luego \xabAceptar\xbb. Con una observaci\xf3n sin cerrar no podr\xeda aceptarlo.",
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
    "cu": "cu-19"
   },
   {
    "cap": "h5-11",
    "actor": "Socia",
    "titulo": "C-ARR bloqueada: falta el F4",
    "texto": "Mientras tanto Mario envi\xf3 el F1 y el F3 y Andr\xe9s los acept\xf3 (no se muestra). El F4 sigue sin diligenciar. Sof\xeda (socia) pulsa \xabAprobar insumos (C-ARR)\xbb: no puede, sin los cuatro formularios aceptados no hay arranque (RN-PT-40).",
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
      "look",
      3
     ]
    ],
    "cu": "cu-22"
   },
   {
    "cap": "h5-12",
    "actor": "Cliente",
    "titulo": "Mario completa el F4",
    "texto": "Mario diligencia el cuestionario F4 (aqu\xed con \xabLlenar con ejemplo\xbb) y pulsa \xabEnviar a la firma\xbb, con la declaraci\xf3n de veracidad.",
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
    "cu": "cu-22"
   },
   {
    "cap": "h5-13",
    "actor": "Gerente",
    "titulo": "Acepta el F4",
    "texto": "Andr\xe9s abre el F4 enviado y pulsa \xabAceptar\xbb. Con los cuatro aceptados el encargo pasa a Validaci\xf3n (C-ARR).",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-22"
   },
   {
    "cap": "h5-14",
    "actor": "Socia",
    "titulo": "La socia aprueba C-ARR",
    "texto": "Sof\xeda abre el encargo y pulsa \xabAprobar insumos (C-ARR)\xbb.",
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
    "cu": "cu-22"
   },
   {
    "cap": "h5-15",
    "actor": "Sistema",
    "titulo": "C-ARR en verde",
    "texto": "La compuerta queda aprobada por la socia y el encargo pasa a An\xe1lisis.",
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
    "cu": "cu-22"
   },
   {
    "cap": "h5-16",
    "actor": "Gerente",
    "titulo": "Invita a un auditor externo",
    "texto": "Desde Formularios Andr\xe9s invita a un auditor externo. Sin fecha de vencimiento la invitaci\xf3n no se guarda (RN-PT-98).",
    "a": [
     [
      "fill",
      1
     ],
     [
      "click",
      2
     ],
     [
      "look",
      3
     ]
    ],
    "cu": "cu-11"
   },
   {
    "cap": "h5-17",
    "actor": "Gerente",
    "titulo": "Con vencimiento s\xed",
    "texto": "Pone el vencimiento 30/09/2026 y guarda: la invitaci\xf3n se env\xeda (simulado) y queda en la bit\xe1cora.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-11"
   }
  ]
 },
 {
  "id": "h6",
  "titulo": "Insumos dif\xedciles: plantilla del F2, archivos grandes y brecha",
  "perfil": "firma cliente",
  "resumen": "La firma pide la matriz en la plantilla oficial. Paula la descarga, la diligencia fuera de l\xednea y la carga: antes de guardar ve un resumen de lo le\xeddo. Luego carga estados financieros de 60 MB y un Excel de anexos que trae una hoja de otro cliente: el sistema lo alerta. Mario declara una brecha porque el grupo no tiene organigrama.",
  "ficha": "EMPRESA DEMO S.A.S. \xb7 ENC-25-001 \xb7 F1, F2 y F3",
  "pasos": [
   {
    "cap": "h6-01",
    "actor": "Gerente",
    "titulo": "Pide la plantilla oficial",
    "texto": "Andr\xe9s observa el campo Matriz del F2: la quiere en la plantilla oficial.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-16"
   },
   {
    "cap": "h6-02",
    "actor": "Gerente",
    "titulo": "Devuelve el F2",
    "texto": "Con la observaci\xf3n abierta pulsa \xabDevolver\xbb.",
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
    "cu": "cu-16"
   },
   {
    "cap": "h6-03",
    "actor": "Colaboradora",
    "titulo": "Quita la matriz anterior",
    "texto": "Paula (colaboradora, tiene el F2 y el F3) abre el F2 devuelto, ve la observaci\xf3n y quita la matriz anterior.",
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
    "cu": "cu-16"
   },
   {
    "cap": "h6-04",
    "actor": "Colaboradora",
    "titulo": "Descarga y carga la plantilla",
    "texto": "Pulsa \xabDescargar plantilla\xbb (hojas Vinculados y Operaciones), la diligencia fuera de l\xednea y pulsa \xabCargar plantilla diligenciada\xbb.",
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
    "cu": "cu-16"
   },
   {
    "cap": "h6-05",
    "actor": "Sistema",
    "titulo": "Resumen antes de confirmar",
    "texto": "Antes de guardar, el sistema muestra lo que ley\xf3: vinculados, operaciones, totales de ingresos y egresos, cada fila y las alertas de validaci\xf3n. Nada se guarda hasta que confirme.",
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
    "cu": "cu-16"
   },
   {
    "cap": "h6-06",
    "actor": "Sistema",
    "titulo": "Plantilla en el expediente",
    "texto": "Al confirmar, la plantilla queda adjunta con su RI-nn y su huella.",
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
    "cu": "cu-16"
   },
   {
    "cap": "h6-07",
    "actor": "Colaboradora",
    "titulo": "Estados financieros de 60 MB",
    "texto": "En el F3 adjunta los estados financieros firmados (60 MB): se suben por partes, pasan el antimalware y reciben RI-nn y huella SHA-256.",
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
    "cu": "cu-17"
   },
   {
    "cap": "h6-08",
    "actor": "Sistema",
    "titulo": "Excel con residuos",
    "texto": "Adjunta el Excel de anexos. El sistema lo revisa y alerta: trae una hoja con el nombre de otro cliente de la firma y dos v\xednculos a otros libros (RN-PT-44).",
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
    "cu": "cu-17"
   },
   {
    "cap": "h6-09",
    "actor": "Cliente",
    "titulo": "El organigrama no existe",
    "texto": "Mario abre el F1. El grupo no tiene organigrama formal: pulsa \xabNo existe: declarar brecha\xbb y escribe el motivo.",
    "a": [
     [
      "fill",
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
    "cap": "h6-10",
    "actor": "Sistema",
    "titulo": "Brecha declarada",
    "texto": "El campo queda como Brecha declarada con su motivo: cuenta como respondido para enviar el formulario y la socia la ver\xe1 al aprobar C-ARR.",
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
    "cu": "cu-18"
   },
   {
    "cap": "h6-11",
    "actor": "Cliente",
    "titulo": "Su expediente",
    "texto": "En su encargo, pesta\xf1a Formularios, Mario ve el expediente con los archivos que subi\xf3 su empresa, cada uno con RI-nn, versi\xf3n, tama\xf1o y huella. Los papeles de trabajo de la firma no aparecen.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-17"
   }
  ]
 },
 {
  "id": "h7",
  "titulo": "Matriz de operaciones y paquete del formato 1125",
  "perfil": "firma",
  "resumen": "El documentador revisa la matriz de EMPRESA DEMO con cada validaci\xf3n ubicada en su celda, importa un Excel con una tasa mal escalada, corrige el principal de un pr\xe9stamo y no puede generar el paquete 1125 hasta completar el Tax ID de un vinculado. Luego ve los totales de las casillas 27 a 33 y el XML de ejemplo.",
  "ficha": "EMPRESA DEMO S.A.S. \xb7 matriz de operaciones \xb7 formato 1125 v13",
  "pasos": [
   {
    "cap": "h7-01",
    "actor": "Documentador",
    "titulo": "Validaciones de la matriz",
    "texto": "En Matriz de operaciones, Diego ve las validaciones con su regla y su celda (Hoja Operaciones, columna y fila): un vinculado sin Tax ID y un descuadre contra los estados financieros. Pulsa \xabIr\xbb en la primera.",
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
    "cu": "cu-23"
   },
   {
    "cap": "h7-02",
    "actor": "Sistema",
    "titulo": "La celda se\xf1alada",
    "texto": "El cursor salta a la celda se\xf1alada (aqu\xed, el vinculado de la fila 4) para corregirla. Luego Diego pulsa \xabImportar Excel\xbb.",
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
    "cu": "cu-23"
   },
   {
    "cap": "h7-03",
    "actor": "Sistema",
    "titulo": "Tasa x1.000",
    "texto": "Llega un pr\xe9stamo con tasa 720 %: la validaci\xf3n lo se\xf1ala como error de escala (RN-PT-51).",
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
    "cu": "cu-24"
   },
   {
    "cap": "h7-04",
    "actor": "Documentador",
    "titulo": "Corrige la tasa",
    "texto": "Corrige la tasa a 7,2 y la alerta desaparece.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "look",
      2
     ]
    ],
    "cu": "cu-24"
   },
   {
    "cap": "h7-05",
    "actor": "Documentador",
    "titulo": "El pr\xe9stamo por su principal",
    "texto": "Ajusta el principal del pr\xe9stamo a $ 2.500 millones: en pr\xe9stamos el tope se mide por el principal, no por los intereses.",
    "a": [
     [
      "fill",
      1
     ]
    ],
    "cu": "cu-25"
   },
   {
    "cap": "h7-06",
    "actor": "Sistema",
    "titulo": "Sujeci\xf3n por tipo",
    "texto": "En el Resumen, el tipo 42 pasa a documentarse en el informe local: la suma de los principales supera el tope de 45.000 UVT.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-25"
   },
   {
    "cap": "h7-07",
    "actor": "Documentador",
    "titulo": "Paquete 1125 bloqueado",
    "texto": "Pulsa \xabPaquete 1125\xbb: no se genera mientras un vinculado no tenga Tax ID.",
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
    "cu": "cu-26"
   },
   {
    "cap": "h7-08",
    "actor": "Documentador",
    "titulo": "Completa el Tax ID",
    "texto": "En Vinculados escribe el Tax ID de Demo Envases M\xe9xico y vuelve a pulsar \xabPaquete 1125\xbb.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-26"
   },
   {
    "cap": "h7-09",
    "actor": "Sistema",
    "titulo": "Paquete y totales 27 a 33",
    "texto": "El paquete queda Generado (simulado). En la matriz aparecen los totales de las casillas 27 a 33, que cuadran con la hoja 2 (regla R1125-14). ECOREX no presenta nada ante la DIAN.",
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
    "cu": "cu-26"
   },
   {
    "cap": "h7-10",
    "actor": "Gerente",
    "titulo": "XML de ejemplo",
    "texto": "Pulsa \xabXML 1125 de ejemplo\xbb: ve el nombre del archivo (Dmuisca_\u2026), la cabecera y una l\xednea por operaci\xf3n. Est\xe1 marcado SIMULACI\xd3N: no se presenta y su estructura est\xe1 por verificar contra el Anexo T6.3.",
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
    "cu": "cu-27"
   },
   {
    "cap": "h7-11",
    "actor": "Sistema",
    "titulo": "Descarga registrada",
    "texto": "La descarga (simulada) queda en la bit\xe1cora con el nombre del archivo.",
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
  "id": "h8",
  "titulo": "An\xe1lisis econ\xf3mico: rango, ajuste, F-C3 y compuerta C-EXT",
  "perfil": "firma",
  "resumen": "El documentador revisa los comparables y el rango intercuartil calculado como dice el DUR, ve el ajuste a la mediana (casilla 86), rechaza un comparable con motivo y guarda el F-C3: sin descartar los dem\xe1s m\xe9todos no se guarda.",
  "ficha": "EMPRESA DEMO S.A.S. e INDUSTRIAS MUESTRA S.A. \xb7 m\xe9todo TU / MCG",
  "pasos": [
   {
    "cap": "h8-01",
    "actor": "Documentador",
    "titulo": "Comparables con fuente",
    "texto": "En An\xe1lisis econ\xf3mico de EMPRESA DEMO, Diego ve los comparables aceptados y rechazados, cada uno con su fuente y fecha de consulta.",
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
    "cu": "cu-29"
   },
   {
    "cap": "h8-02",
    "actor": "Sistema",
    "titulo": "Rango y ajuste",
    "texto": "El rango se calcula paso a paso (Q1 4,30; mediana 7,15; Q3 9,45). La parte analizada (3,00 %) queda fuera y el sistema calcula el ajuste a la mediana, que va a la casilla 86 del formato 1125.",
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
    "cap": "h8-03",
    "actor": "Documentador",
    "titulo": "Rechaza un comparable",
    "texto": "Rechaza Comparable Diez Inc. y escribe el motivo: funciones distintas.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-29"
   },
   {
    "cap": "h8-04",
    "actor": "Sistema",
    "titulo": "Rango recalculado",
    "texto": "Con 9 comparables la mediana pasa a 6,80 y el ajuste se recalcula. El motivo queda en la bit\xe1cora.",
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
    "cu": "cu-31"
   },
   {
    "cap": "h8-05",
    "actor": "Documentador",
    "titulo": "F-C3 sin descarte: no",
    "texto": "En INDUSTRIAS MUESTRA escribe la justificaci\xf3n del m\xe9todo con los cuatro criterios y pulsa \xabGuardar F-C3\xbb sin descartar los dem\xe1s m\xe9todos: no se guarda (RN-PT-61).",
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
      3
     ]
    ],
    "cu": "cu-28"
   },
   {
    "cap": "h8-06",
    "actor": "Documentador",
    "titulo": "Motivos tipo y guarda",
    "texto": "Pulsa \xabMotivos tipo de la biblioteca\xbb: llena el porqu\xe9 de cada m\xe9todo descartado. Los revisa y pulsa \xabGuardar F-C3\xbb.",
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
    "cu": "cu-28"
   },
   {
    "cap": "h8-07",
    "actor": "Sistema",
    "titulo": "F-C3 guardado",
    "texto": "El F-C3 queda Guardado y la compuerta C-EXT pasa a verde.",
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
    "cu": "cu-28"
   },
   {
    "cap": "h8-08",
    "actor": "Sistema",
    "titulo": "Comparable sin fuente",
    "texto": "Si agrega un comparable sin fuente ni fecha, C-EXT vuelve a bloquear (RN-PT-65).",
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
    "cu": "cu-29"
   }
  ]
 },
 {
  "id": "h9",
  "titulo": "Documento del informe local: de la plantilla a Candidato",
  "perfil": "firma",
  "resumen": "Diego construye el informe local de INDUSTRIAS MUESTRA secci\xf3n por secci\xf3n: sin insumo no se redacta, el borrador de IA marca la cifra sin fuente, una secci\xf3n con marca no se aprueba y el avance sube por peso. La verificaci\xf3n encuentra un residuo que tambi\xe9n bloquea a la socia; quitado, el documento pasa a Candidato. Al cambiar el rango, las secciones y el paquete que lo usan quedan Desactualizados.",
  "ficha": "INDUSTRIAS MUESTRA S.A. \xb7 ENC-25-003 \xb7 biblioteca v3 anclada",
  "pasos": [
   {
    "cap": "h9-01",
    "actor": "Documentador",
    "titulo": "El \xe1rbol y el panel",
    "texto": "En la pesta\xf1a Documento, Diego ve el \xe1rbol de la biblioteca anclada (v3) y el panel de la secci\xf3n elegida: protocolo, normas, insumos con su estado y plantilla.",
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
    "cu": "cu-34"
   },
   {
    "cap": "h9-02",
    "actor": "Sistema",
    "titulo": "Sin insumo no se redacta",
    "texto": "Pulsa \xabRedactar con IA\xbb en el resumen ejecutivo: el F-C3 no est\xe1 guardado y la secci\xf3n no se redacta (RN-PT-85).",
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
    "cu": "cu-34"
   },
   {
    "cap": "h9-03",
    "actor": "Documentador",
    "titulo": "Guarda el F-C3",
    "texto": "En An\xe1lisis econ\xf3mico escribe la justificaci\xf3n, carga los motivos tipo del descarte y pulsa \xabGuardar F-C3\xbb.",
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
      "click",
      3
     ]
    ],
    "cu": "cu-28"
   },
   {
    "cap": "h9-04",
    "actor": "Documentador",
    "titulo": "Borrador de IA del 2.2",
    "texto": "De vuelta en Documento elige el 2.2 y pulsa \xabRedactar con IA\xbb (simulado). El borrador marca en amarillo la cifra que no tiene fuente: [[validaci\xf3n]].",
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
    "cu": "cu-35"
   },
   {
    "cap": "h9-05",
    "actor": "Sistema",
    "titulo": "Con marca no se aprueba",
    "texto": "Acepta el borrador para revisi\xf3n (nadie lo hab\xeda aceptado: RN-PT-84) e intenta aprobar: la marca lo impide (RN-PT-82).",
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
    "cu": "cu-36"
   },
   {
    "cap": "h9-06",
    "actor": "Documentador",
    "titulo": "Valida con la fuente",
    "texto": "Pulsa \xabValidar con fuente\xbb: escribe la cifra con su fuente del expediente (8 % seg\xfan los estados financieros, RI-04).",
    "a": [
     [
      "fill",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-35"
   },
   {
    "cap": "h9-07",
    "actor": "Sistema",
    "titulo": "Secci\xf3n aprobada",
    "texto": "Sin marcas, aprueba la secci\xf3n: queda Aprobada y el avance del documento sube seg\xfan su peso (8 %).",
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
    "cap": "h9-08",
    "actor": "Documentador",
    "titulo": "Redacta las dem\xe1s",
    "texto": "Pulsa \xabRedactar pendientes\xbb: las dem\xe1s secciones salen como Borrador IA.",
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
    "cu": "cu-35"
   },
   {
    "cap": "h9-09",
    "actor": "Documentador",
    "titulo": "Revisa y aprueba cada una",
    "texto": "Repite los pasos 5 a 7 en cada secci\xf3n (no se muestra cada una): acepta el borrador, valida la marca del 2.8 con el F4 y aprueba. El avance llega a 100 % y el documento queda Listo para verificar.",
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
    "cap": "h9-10",
    "actor": "Sistema",
    "titulo": "Verificaci\xf3n: un residuo",
    "texto": "Pulsa \xabVerificaci\xf3n cruzada\xbb. El cotejo con la DI no encuentra diferencias, pero el 2.5 trae \xab(respuesta F3.1 del cuestionario)\xbb, un c\xf3digo interno olvidado (RN-PT-88).",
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
      "look",
      3
     ]
    ],
    "cu": "cu-38"
   },
   {
    "cap": "h9-11",
    "actor": "Socia",
    "titulo": "C-EMI bloqueada por el residuo",
    "texto": "Sof\xeda intenta aprobar la emisi\xf3n: el residuo la bloquea.",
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
      "look",
      3
     ]
    ],
    "cu": "cu-38"
   },
   {
    "cap": "h9-12",
    "actor": "Documentador",
    "titulo": "Quita el residuo",
    "texto": "Diego pulsa \xabQuitar residuos\xbb.",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-38"
   },
   {
    "cap": "h9-13",
    "actor": "Sistema",
    "titulo": "Candidato",
    "texto": "Vuelve a verificar: cotejo con la DI, marcas y residuos en cero. El documento queda en Candidato y puede ir a la firma del socio (RN-PT-86).",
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
   },
   {
    "cap": "h9-14",
    "actor": "Documentador",
    "titulo": "Genera el paquete 1125",
    "texto": "En la matriz genera el paquete 1125.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-26"
   },
   {
    "cap": "h9-15",
    "actor": "Documentador",
    "titulo": "Cambia el rango",
    "texto": "En An\xe1lisis rechaza Comparable Diez Inc. con su motivo: el rango cambia.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "click",
      2
     ]
    ],
    "cu": "cu-32"
   },
   {
    "cap": "h9-16",
    "actor": "Sistema",
    "titulo": "Secciones desactualizadas",
    "texto": "El resumen ejecutivo, el 3.10 y el 4 usan el rango: quedan Desactualizados y el documento sale de Candidato (RN-PT-81). Hay que redactarlos y aprobarlos otra vez.",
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
    "cu": "cu-32"
   },
   {
    "cap": "h9-17",
    "actor": "Sistema",
    "titulo": "Paquete desactualizado",
    "texto": "El paquete 1125 tambi\xe9n lleva el rango: queda Desactualizado y hay que generarlo de nuevo.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-32"
   }
  ]
 },
 {
  "id": "h10",
  "titulo": "De la revisi\xf3n de calidad a la emisi\xf3n",
  "perfil": "firma",
  "resumen": "Calidad registra un hallazgo (sin evidencia no se guarda) y el sem\xe1foro pasa a rojo. En SERVICIOS PRUEBA la socia no puede aprobar con un hallazgo A abierto. El documentador verifica: el cotejo encuentra un m\xe9todo distinto en la DI; lo corrige y el documento pasa a Candidato. Calidad cierra el hallazgo con evidencia y la socia, con el F-C3 guardado, aprueba la emisi\xf3n.",
  "ficha": "INDUSTRIAS MUESTRA S.A. y SERVICIOS PRUEBA LTDA \xb7 compuerta C-EMI",
  "pasos": [
   {
    "cap": "h10-01",
    "actor": "Calidad",
    "titulo": "Nuevo hallazgo",
    "texto": "Carla (calidad) abre INDUSTRIAS MUESTRA (amarillo por un hallazgo B abierto) y pulsa \xabHallazgo\xbb.",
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
    "cu": "cu-39"
   },
   {
    "cap": "h10-02",
    "actor": "Calidad",
    "titulo": "Sin evidencia no se guarda",
    "texto": "Describe el hallazgo y pulsa \xabGuardar\xbb sin elegir la evidencia RI-nn: el sistema lo rechaza (RN-PT-91).",
    "a": [
     [
      "fill",
      1
     ],
     [
      "click",
      2
     ],
     [
      "look",
      3
     ]
    ],
    "cu": "cu-39"
   },
   {
    "cap": "h10-03",
    "actor": "Calidad",
    "titulo": "Tipo y evidencia",
    "texto": "Elige la severidad A, el tipo (cotejo AL-DI) y la evidencia del expediente RI-07, y guarda.",
    "a": [
     [
      "pick",
      1
     ],
     [
      "pick",
      2
     ],
     [
      "pick",
      3
     ],
     [
      "click",
      4
     ]
    ],
    "cu": "cu-39"
   },
   {
    "cap": "h10-04",
    "actor": "Sistema",
    "titulo": "Sem\xe1foro en rojo",
    "texto": "Un hallazgo A abierto pone el sem\xe1foro en rojo (RN-PT-92). Uno B lo deja en amarillo; uno C no lo cambia.",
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
    "cu": "cu-40"
   },
   {
    "cap": "h10-05",
    "actor": "Documentador",
    "titulo": "El documentador no aprueba",
    "texto": "En SERVICIOS PRUEBA, Diego pulsa \xabAprobar emisi\xf3n\xbb: solo el socio puede hacerlo (segregaci\xf3n).",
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
    "cu": "cu-41"
   },
   {
    "cap": "h10-06",
    "actor": "Socia",
    "titulo": "Bloqueada por el hallazgo",
    "texto": "Sof\xeda intenta aprobar. SERVICIOS PRUEBA tiene su propio hallazgo A abierto (cotejo AL-DI, registrado por Calidad el 10/07): la compuerta C-EMI lo impide.",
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
      "look",
      3
     ]
    ],
    "cu": "cu-42"
   },
   {
    "cap": "h10-07",
    "actor": "Socia",
    "titulo": "Solo Calidad cierra",
    "texto": "Sof\xeda pulsa \xabCerrar\xbb en el hallazgo: no puede. Solo Calidad lo cierra, y con evidencia de la correcci\xf3n.",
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
    "cu": "cu-40"
   },
   {
    "cap": "h10-08",
    "actor": "Documentador",
    "titulo": "El cotejo encuentra la diferencia",
    "texto": "Diego corre la \xabVerificaci\xf3n cruzada\xbb del documento: la DI declara TU en la fila 2 y el informe local analiza CA. El reporte va al expediente y el documento no pasa a Candidato (RN-PT-87).",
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
      "look",
      3
     ]
    ],
    "cu": "cu-37"
   },
   {
    "cap": "h10-09",
    "actor": "Documentador",
    "titulo": "Corrige la DI",
    "texto": "El m\xe9todo correcto es el del informe (CA): en la matriz cambia el m\xe9todo de la fila 2 a CA.",
    "a": [
     [
      "pick",
      1
     ]
    ],
    "cu": "cu-37"
   },
   {
    "cap": "h10-10",
    "actor": "Sistema",
    "titulo": "Candidato",
    "texto": "Vuelve a verificar: sin diferencias, el documento pasa a Candidato.",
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
   },
   {
    "cap": "h10-11",
    "actor": "Calidad",
    "titulo": "Cierra con evidencia",
    "texto": "Carla pulsa \xabCerrar\xbb, escribe la evidencia de la correcci\xf3n y elige el soporte del expediente. Sin evidencia no se cierra.",
    "a": [
     [
      "fill",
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
    "cu": "cu-40"
   },
   {
    "cap": "h10-12",
    "actor": "Sistema",
    "titulo": "Hallazgo cerrado",
    "texto": "El hallazgo queda Cerrado con su evidencia y el sem\xe1foro vuelve a verde.",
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
    "cu": "cu-40"
   },
   {
    "cap": "h10-13",
    "actor": "Socia",
    "titulo": "Guarda el F-C3",
    "texto": "Sof\xeda completa el F-C3 en An\xe1lisis econ\xf3mico: la justificaci\xf3n con los cuatro criterios y el descarte de los dem\xe1s m\xe9todos.",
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
      "click",
      3
     ]
    ],
    "cu": "cu-28"
   },
   {
    "cap": "h10-14",
    "actor": "Socia",
    "titulo": "Aprueba la emisi\xf3n",
    "texto": "C-EXT queda en verde. Pulsa \xabAprobar emisi\xf3n (C-EMI)\xbb.",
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
    "cu": "cu-42"
   },
   {
    "cap": "h10-15",
    "actor": "Sistema",
    "titulo": "Emisi\xf3n aprobada",
    "texto": "La emisi\xf3n queda aprobada por la socia, con fecha, y el encargo pasa a Aprobaci\xf3n (C-EMI).",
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
    "cu": "cu-42"
   }
  ]
 },
 {
  "id": "h11",
  "titulo": "Publicar, descargar, cargar acuses y vigilar la cartera",
  "perfil": "firma cliente",
  "resumen": "La socia aprueba TECNOLOG\xcdA SIMULADA y el gerente publica una versi\xf3n inmutable. La cliente descarga con enlaces de 15 minutos y carga los acuses: el encargo queda Presentado. El gerente corre el worker de los flujos; la socia mide la exposici\xf3n por presentar tarde y revisa la cartera antes y despu\xe9s de 40 d\xedas.",
  "ficha": "TECNOLOG\xcdA SIMULADA S.A.S., COMERCIAL EJEMPLO S.A.S. y la cartera de FIRMA DEMO PT",
  "pasos": [
   {
    "cap": "h11-01",
    "actor": "Socia",
    "titulo": "Aprueba TECNOLOG\xcdA SIMULADA",
    "texto": "El documento de TECNOLOG\xcdA SIMULADA est\xe1 en Candidato. Sof\xeda pulsa \xabAprobar emisi\xf3n (C-EMI)\xbb.",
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
    "cu": "cu-42"
   },
   {
    "cap": "h11-02",
    "actor": "Gerente",
    "titulo": "Publica la versi\xf3n",
    "texto": "Andr\xe9s (gerente) abre la pesta\xf1a Documento y pulsa \xabPublicar versi\xf3n\xbb.",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-43"
   },
   {
    "cap": "h11-03",
    "actor": "Sistema",
    "titulo": "Versi\xf3n inmutable",
    "texto": "La versi\xf3n 1 queda publicada e inmutable, con huella SHA-256 por archivo. Un segundo \xabPublicar\xbb no la sobrescribe.",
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
    "cu": "cu-43"
   },
   {
    "cap": "h11-04",
    "actor": "Cliente",
    "titulo": "Entregables",
    "texto": "Tatiana (administradora de TECNOLOG\xcdA SIMULADA) abre su encargo: ve los archivos publicados. Pulsa \xabGenerar enlace\xbb en el informe.",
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
    "cu": "cu-43"
   },
   {
    "cap": "h11-05",
    "actor": "Cliente",
    "titulo": "Enlace de 15 minutos",
    "texto": "El enlace vence en 15 minutos. Pulsa \xabDescargar\xbb: la descarga queda en la bit\xe1cora con su usuario e IP (RN-PT-97).",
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
    "cu": "cu-43"
   },
   {
    "cap": "h11-06",
    "actor": "Sistema",
    "titulo": "El enlace vence",
    "texto": "Pasan 16 minutos (reloj simulado). Al pulsar \xabDescargar\xbb otra vez, el enlace ya venci\xf3: hay que generar uno nuevo.",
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
    "cu": "cu-43"
   },
   {
    "cap": "h11-07",
    "actor": "Gerente",
    "titulo": "Descargas en la bit\xe1cora",
    "texto": "En la bit\xe1cora del encargo la firma ve cada descarga y el intento con el enlace vencido.",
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
    "cu": "cu-43"
   },
   {
    "cap": "h11-08",
    "actor": "Cliente",
    "titulo": "Estado por obligaci\xf3n",
    "texto": "Tatiana present\xf3 ante la DIAN por su cuenta. En su encargo ve cada obligaci\xf3n con su estado y escribe el n\xfamero del acuse de la DI; por error, solo 5 d\xedgitos.",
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
    "cu": "cu-44"
   },
   {
    "cap": "h11-09",
    "actor": "Sistema",
    "titulo": "N\xfamero inv\xe1lido",
    "texto": "El n\xfamero del acuse tiene de 9 a 14 d\xedgitos: se rechaza.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-44"
   },
   {
    "cap": "h11-10",
    "actor": "Cliente",
    "titulo": "Carga los acuses",
    "texto": "Escribe los acuses completos de cada obligaci\xf3n. Con todos cargados, el encargo pasa a Presentado.",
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
    "cu": "cu-44"
   },
   {
    "cap": "h11-11",
    "actor": "Gerente",
    "titulo": "El programador",
    "texto": "En el Programador, Andr\xe9s ve cada flujo con sus d\xedas antes y su fecha de disparo. Pulsa \xabCorrer worker\xbb para simular diez d\xedas.",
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
    "cu": "cu-48"
   },
   {
    "cap": "h11-12",
    "actor": "Sistema",
    "titulo": "Flujos disparados",
    "texto": "El worker dispara los flujos que llegaron a su fecha: crea sus tareas en el Tablero PT, los encargos que estaban en \xabPor iniciar\xbb pasan a \xabInsumos del cliente\xbb y se env\xedan los formularios al cliente (correo simulado).",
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
    "cu": "cu-48"
   },
   {
    "cap": "h11-13",
    "actor": "Socia",
    "titulo": "Exposici\xf3n a sanci\xf3n",
    "texto": "Sof\xeda mide cu\xe1nto costar\xeda que COMERCIAL EJEMPLO presentara la declaraci\xf3n 12 d\xedas h\xe1biles tarde. En Sanciones elige d\xedas h\xe1biles, escribe 12 y activa la reducci\xf3n del 50 %: ve las fechas, la base, la tarifa, el tope y la norma.",
    "a": [
     [
      "pick",
      1
     ],
     [
      "fill",
      2
     ],
     [
      "check",
      3
     ],
     [
      "look",
      4
     ]
    ],
    "cu": "cu-45"
   },
   {
    "cap": "h11-14",
    "actor": "Socia",
    "titulo": "Cartera",
    "texto": "En Cartera, Sof\xeda ve los encargos activos, cu\xe1ntos est\xe1n en rojo y en amarillo, las barras por etapa, cu\xe1ntos vencen en las pr\xf3ximas 6 semanas (hoy ninguno) y los encargos en rojo con su motivo: solo SERVICIOS PRUEBA, por su hallazgo A.",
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
    "cu": "cu-46"
   },
   {
    "cap": "h11-15",
    "actor": "Sistema",
    "titulo": "Cuarenta d\xedas despu\xe9s",
    "texto": "El reloj simulado avanza 40 d\xedas (como correr el worker cuatro veces). Los siete encargos activos vencen ahora en las pr\xf3ximas 6 semanas, y tres m\xe1s pasan a rojo por holgura negativa: el trabajo que falta ya no cabe antes del vencimiento.",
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
    "cu": "cu-46"
   },
   {
    "cap": "h11-16",
    "actor": "Socia",
    "titulo": "Sem\xe1foro rojo en la grilla",
    "texto": "Hoy, en la grilla de encargos, el indicador \xabSem\xe1foro rojo\xbb deja solo los encargos en riesgo: SERVICIOS PRUEBA, por un hallazgo A abierto.",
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
    "cu": "cu-46"
   }
  ]
 },
 {
  "id": "h12",
  "titulo": "Mejora continua: el mismo hallazgo en tres encargos",
  "perfil": "config",
  "resumen": "Calidad registra en INDUSTRIAS MUESTRA un hallazgo de cotejo AL-DI que ya apareci\xf3 en SERVICIOS PRUEBA y FARMA DEMOSTRATIVA. La biblioteca lo detecta y propone ajustar el protocolo; metodolog\xeda acepta y sube la versi\xf3n.",
  "ficha": "FIRMA DEMO PT \xb7 biblioteca metodol\xf3gica \xb7 hallazgos AL-DI",
  "pasos": [
   {
    "cap": "h12-01",
    "actor": "Calidad",
    "titulo": "Un hallazgo AL-DI m\xe1s",
    "texto": "Carla registra en INDUSTRIAS MUESTRA un hallazgo A de tipo cotejo AL-DI con su evidencia RI-07.",
    "a": [
     [
      "pick",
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
    "cu": "cu-39"
   },
   {
    "cap": "h12-02",
    "actor": "Calidad",
    "titulo": "La alerta",
    "texto": "En Biblioteca, Mejora continua cuenta los hallazgos por tipo: el cotejo AL-DI ya aparece en 3 encargos y se alerta. Carla pulsa \xabProponer cambio en 3.2\xbb.",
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
    "cu": "cu-47"
   },
   {
    "cap": "h12-03",
    "actor": "Sistema",
    "titulo": "Propuesta a metodolog\xeda",
    "texto": "La propuesta queda pendiente de metodolog\xeda.",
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
    "cu": "cu-47"
   },
   {
    "cap": "h12-04",
    "actor": "Metodolog\xeda",
    "titulo": "Laura acepta",
    "texto": "Laura (metodolog\xeda) revisa la propuesta y pulsa \xabAceptar\xbb.",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-47"
   },
   {
    "cap": "h12-05",
    "actor": "Sistema",
    "titulo": "Protocolo ajustado",
    "texto": "La biblioteca sube de versi\xf3n: el 3.2 trae el control nuevo en su protocolo. Los encargos nuevos lo heredan.",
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
    "cu": "cu-47"
   }
  ]
 }
];
