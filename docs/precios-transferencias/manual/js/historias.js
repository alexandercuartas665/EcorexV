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
  "titulo": "Encargo nuevo: de los datos del cliente a los flujos programados",
  "perfil": "firma",
  "resumen": "El gerente registra un cliente nuevo con su NIT, un vinculado en una jurisdicci\xf3n no cooperante, las cifras del a\xf1o y una operaci\xf3n. El sistema calcula las obligaciones con su fuente y deja programados los flujos.",
  "ficha": "NUEVA DEMO EXPORT S.A.S. \xb7 NIT 999.000.011 \xb7 AG 2025",
  "pasos": [
   {
    "cap": "h2-01",
    "actor": "Gerente",
    "titulo": "Nuevo encargo",
    "texto": "En la grilla de encargos, Andr\xe9s pulsa \xabNuevo encargo\xbb.",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-08"
   },
   {
    "cap": "h2-02",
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
    "cap": "h2-03",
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
    "cap": "h2-04",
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
    "cap": "h2-05",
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
    "cap": "h2-06",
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
    "cap": "h2-07",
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
    "cap": "h2-08",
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
    "cap": "h2-09",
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
    "cap": "h2-10",
    "actor": "Sistema",
    "titulo": "Encargo creado",
    "texto": "ENC-25-011 aparece en la grilla con sus obligaciones, su vencimiento y su sem\xe1foro. Los flujos quedan en el programador.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-08"
   }
  ]
 },
 {
  "id": "h3",
  "titulo": "Primer d\xeda del cliente en el portal",
  "perfil": "cliente",
  "resumen": "Mario, administrador de EMPRESA DEMO S.A.S., entra al portal, ve lo que le falta, diligencia el F1 con una correcci\xf3n y lo env\xeda. Su vista no muestra borradores ni compuertas de la firma.",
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
    "texto": "En el F1 escribe el DV 9: el campo se marca en rojo al instante y dice por qu\xe9.",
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
    "titulo": "Corrige, adjunta y env\xeda",
    "texto": "Corrige el DV, adjunta el organigrama del grupo (carga simulada) y pulsa \xabEnviar a la firma\xbb.",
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
    "actor": "Sistema",
    "titulo": "F1 enviado",
    "texto": "El F1 queda Enviado y el portal actualiza lo que falta.",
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
    "cap": "h3-05",
    "actor": "Cliente",
    "titulo": "Su encargo, sin borradores",
    "texto": "Mario abre su encargo: solo ve Resumen, Formularios y Flujos. Las compuertas y los borradores de la firma no se muestran (RN-PT-95).",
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
   }
  ]
 },
 {
  "id": "h4",
  "titulo": "Insumos con problemas hasta pasar la compuerta C-ARR",
  "perfil": "firma cliente",
  "resumen": "La firma devuelve el F2 con una observaci\xf3n; el cliente lo corrige pero escribe una tasa con error de escala. El tablero no deja adelantar el trabajo sin insumos. Al final se aceptan los cuatro formularios y se invita a un auditor externo con vencimiento.",
  "ficha": "EMPRESA DEMO S.A.S. \xb7 ENC-25-001 \xb7 formularios F1 a F4",
  "pasos": [
   {
    "cap": "h4-01",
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
    "cap": "h4-02",
    "actor": "Gerente",
    "titulo": "Lo devuelve con observaci\xf3n",
    "texto": "Pulsa \xabDevolver\xbb y escribe qu\xe9 falta: el contrato del pr\xe9stamo con Grupo Demo Holdings.",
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
    "cap": "h4-03",
    "actor": "Cliente",
    "titulo": "El cliente ve la devoluci\xf3n",
    "texto": "En su portal, Mario ve el F2 Devuelto con la observaci\xf3n de la firma y lo abre.",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-19"
   },
   {
    "cap": "h4-04",
    "actor": "Cliente",
    "titulo": "Tasa con error de escala",
    "texto": "Adjunta la matriz y los contratos y escribe la tasa 6800 (quer\xeda 6,8 %). El campo se marca: parece un error de escala x1.000 (RN-PT-51).",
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
    "cap": "h4-05",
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
    "cap": "h4-06",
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
    "cap": "h4-07",
    "actor": "Gerente",
    "titulo": "Acepta los formularios",
    "texto": "D\xedas despu\xe9s (no se muestra) el cliente env\xeda F1, F3 y F4 y Andr\xe9s acepta F1 a F3. Falta el F4: lo abre y pulsa \xabAceptar\xbb.",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-22"
   },
   {
    "cap": "h4-08",
    "actor": "Sistema",
    "titulo": "C-ARR en verde",
    "texto": "La compuerta de insumos completos (C-ARR) queda en verde y el encargo pasa a Validaci\xf3n.",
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
    "cap": "h4-09",
    "actor": "Gerente",
    "titulo": "Invita a un auditor externo",
    "texto": "Desde Formularios invita a un auditor externo. Sin fecha de vencimiento la invitaci\xf3n no se guarda (RN-PT-98).",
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
    "cap": "h4-10",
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
  "id": "h5",
  "titulo": "Matriz de operaciones y paquete del formato 1125",
  "perfil": "firma",
  "resumen": "El documentador revisa la matriz de EMPRESA DEMO, importa un Excel con una tasa mal escalada, corrige el principal de un pr\xe9stamo y no puede generar el paquete 1125 hasta completar el Tax ID de un vinculado.",
  "ficha": "EMPRESA DEMO S.A.S. \xb7 matriz de operaciones \xb7 formato 1125 v13",
  "pasos": [
   {
    "cap": "h5-01",
    "actor": "Documentador",
    "titulo": "Validaciones de la matriz",
    "texto": "En Matriz de operaciones, Diego ve las validaciones con su regla: un vinculado sin Tax ID y un descuadre contra los estados financieros. Pulsa \xabImportar Excel\xbb.",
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
    "cap": "h5-02",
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
    "cap": "h5-03",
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
    "cap": "h5-04",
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
    "cap": "h5-05",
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
    "cap": "h5-06",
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
    "cap": "h5-07",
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
    "cap": "h5-08",
    "actor": "Sistema",
    "titulo": "Paquete generado (simulado)",
    "texto": "La bit\xe1cora registra el paquete 1125 generado. Es una simulaci\xf3n: ECOREX no presenta nada ante la DIAN.",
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
   }
  ]
 },
 {
  "id": "h6",
  "titulo": "An\xe1lisis econ\xf3mico: rango, ajuste y compuerta C-EXT",
  "perfil": "firma",
  "resumen": "El documentador revisa los comparables y el rango intercuartil calculado como dice el DUR, ve el ajuste a la mediana, rechaza un comparable con motivo y justifica el m\xe9todo para pasar la compuerta C-EXT.",
  "ficha": "EMPRESA DEMO S.A.S. e INDUSTRIAS MUESTRA S.A.S. \xb7 m\xe9todo TU / MCG",
  "pasos": [
   {
    "cap": "h6-01",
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
    "cap": "h6-02",
    "actor": "Sistema",
    "titulo": "Rango y ajuste",
    "texto": "El rango se calcula paso a paso (Q1 4,30; mediana 7,15; Q3 9,45). La parte analizada (3,00 %) queda fuera y el sistema calcula el ajuste a la mediana.",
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
   },
   {
    "cap": "h6-03",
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
    "cap": "h6-04",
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
    "cap": "h6-05",
    "actor": "Documentador",
    "titulo": "Justifica el m\xe9todo",
    "texto": "En INDUSTRIAS MUESTRA escribe la justificaci\xf3n del m\xe9todo con los cuatro criterios (RN-PT-61). La compuerta C-EXT pasa a verde.",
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
    "cu": "cu-28"
   },
   {
    "cap": "h6-06",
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
  "id": "h7",
  "titulo": "De la revisi\xf3n de calidad a la emisi\xf3n",
  "perfil": "firma",
  "resumen": "Calidad registra un hallazgo (sin evidencia no se guarda) y el sem\xe1foro pasa a rojo. En otro encargo, el documentador no puede aprobar la emisi\xf3n y la socia tampoco mientras haya un hallazgo A abierto.",
  "ficha": "INDUSTRIAS MUESTRA S.A.S. y SERVICIOS PRUEBA LTDA \xb7 compuerta C-EMI",
  "pasos": [
   {
    "cap": "h7-01",
    "actor": "Calidad",
    "titulo": "Nuevo hallazgo",
    "texto": "Carla (calidad) abre INDUSTRIAS MUESTRA y pulsa \xabNuevo hallazgo\xbb.",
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
    "cap": "h7-02",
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
    "cap": "h7-03",
    "actor": "Calidad",
    "titulo": "Con evidencia RI-07",
    "texto": "Elige la severidad y la evidencia RI-07 y guarda.",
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
    "cap": "h7-04",
    "actor": "Sistema",
    "titulo": "Sem\xe1foro en rojo",
    "texto": "Un hallazgo de severidad A abierto pone el sem\xe1foro del encargo en rojo (RN-PT-92).",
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
    "cu": "cu-40"
   },
   {
    "cap": "h7-05",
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
    "cap": "h7-06",
    "actor": "Socia",
    "titulo": "Bloqueada por el hallazgo",
    "texto": "Sof\xeda intenta aprobar. SERVICIOS PRUEBA ya ten\xeda su propio hallazgo A abierto (no es el que Carla registr\xf3 en INDUSTRIAS MUESTRA): la compuerta C-EMI lo impide y lo dice.",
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
    "cap": "h7-07",
    "actor": "Socia",
    "titulo": "Cierra el hallazgo y justifica",
    "texto": "El equipo corrige lo se\xf1alado (no se muestra). Sof\xeda cierra el hallazgo y completa la justificaci\xf3n del m\xe9todo en An\xe1lisis econ\xf3mico.",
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
    "cu": "cu-42"
   },
   {
    "cap": "h7-08",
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
  "id": "h8",
  "titulo": "Presentar, vigilar los flujos y medir la exposici\xf3n",
  "perfil": "firma",
  "resumen": "La socia registra la presentaci\xf3n (simulada) con sus acuses; el gerente corre el worker que dispara los flujos programados; la socia calcula la sanci\xf3n de un encargo presentado tarde y revisa la cartera en rojo.",
  "ficha": "TECNOLOG\xcdA SIMULADA S.A.S., COMERCIAL EJEMPLO S.A.S. y la cartera de FIRMA DEMO PT",
  "pasos": [
   {
    "cap": "h8-01",
    "actor": "Socia",
    "titulo": "Presenta (simulado)",
    "texto": "En TECNOLOG\xcdA SIMULADA, ya aprobada, Sof\xeda pulsa \xabPresentar (simulado)\xbb. ECOREX no presenta ante la DIAN: registra lo presentado y su acuse.",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-44"
   },
   {
    "cap": "h8-02",
    "actor": "Sistema",
    "titulo": "Acuse por obligaci\xf3n",
    "texto": "DI, IL e IM quedan Presentadas y el pa\xeds por pa\xeds Notificado, cada uno con su acuse (simulado).",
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
    "cu": "cu-44"
   },
   {
    "cap": "h8-03",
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
    "cap": "h8-04",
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
    "cap": "h8-05",
    "actor": "Socia",
    "titulo": "Exposici\xf3n a sanci\xf3n",
    "texto": "Antes de decidir, Sof\xeda mide cu\xe1nto costar\xeda que COMERCIAL EJEMPLO presentara la declaraci\xf3n informativa 15 d\xedas tarde. En Sanciones indica los d\xedas y activa la reducci\xf3n del 50 %: ve la base, la tarifa, el tope y la norma.",
    "a": [
     [
      "fill",
      1
     ],
     [
      "check",
      2
     ],
     [
      "look",
      3
     ]
    ],
    "cu": "cu-45"
   },
   {
    "cap": "h8-06",
    "actor": "Socia",
    "titulo": "Cartera en rojo",
    "texto": "En la grilla, el indicador \xabSem\xe1foro rojo\xbb deja solo los encargos en riesgo: SERVICIOS PRUEBA, por un hallazgo A abierto.",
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
 }
];
