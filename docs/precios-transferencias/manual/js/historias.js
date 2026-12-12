/* Generado: temporada completa, historias de usuario y casos automatizados del simulador de Precios de Transferencia (pasos, capturas, acciones, caso de uso y veredicto). */
window.HISTORIAS = [
 {
  "id": "t1",
  "tipo": "temporada",
  "titulo": "Temporada completa: un encargo nuevo de punta a punta",
  "perfil": "config firma cliente",
  "resumen": "Un solo encargo, sin reinicios: par\xe1metros aprobados, alta del cliente nuevo, activaci\xf3n, primer ingreso del cliente con doble factor, los cuatro formularios, revisi\xf3n con observaci\xf3n y devoluci\xf3n, arranque, matriz y 1125, comparables y rango, F-C3, documento con validaci\xf3n de cifras, hallazgo de calidad cerrado con evidencia, emisi\xf3n, publicaci\xf3n, descarga y acuses hasta Presentado.",
  "ficha": "EXPORTADORA DEMO S.A.S. \xb7 NIT 999.000.022-7 \xb7 AG 2025 \xb7 todos los roles",
  "pasos": [
   {
    "cap": "t1-001",
    "actor": "Socia",
    "titulo": "Par\xe1metros del a\xf1o aprobados",
    "texto": "La temporada empieza en Par\xe1metros del a\xf1o: Sof\xeda (socia) confirma que el AG 2025 est\xe1 Aprobado, con la UVT, los topes, los festivos del a\xf1o de vencimientos, la lista JNC y las tarifas de sanci\xf3n, cada uno con su fuente legal. Sin esto no se crea ning\xfan encargo del a\xf1o.",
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
    "cap": "t1-002",
    "actor": "Metodolog\xeda",
    "titulo": "Biblioteca vigente",
    "texto": "Laura (metodolog\xeda) revisa la Biblioteca: el \xe1rbol del informe local, con protocolo, insumos y plantilla por subt\xedtulo, y el historial de versiones. El encargo que se cree hoy quedar\xe1 anclado a la versi\xf3n vigente.",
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
    "cu": "cu-33"
   },
   {
    "cap": "t1-003",
    "actor": "Gerente",
    "titulo": "Nuevo encargo",
    "texto": "Andr\xe9s (gerente) abre la grilla de encargos y pulsa \xabNuevo encargo\xbb.",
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
    "cu": "cu-08"
   },
   {
    "cap": "t1-004",
    "actor": "Gerente",
    "titulo": "Cliente nuevo y su administrador",
    "texto": "Registra EXPORTADORA DEMO S.A.S., NIT 999.000.022, su actividad y el administrador de su portal (Nicol\xe1s Exportador, nicolas@exportadorademo.test). Por error digita 0 como DV y pulsa \xabSiguiente\xbb.",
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
      "fill",
      5
     ],
     [
      "fill",
      6
     ],
     [
      "click",
      7
     ]
    ],
    "cu": "cu-06"
   },
   {
    "cap": "t1-005",
    "actor": "Sistema",
    "titulo": "DV inv\xe1lido",
    "texto": "El asistente no deja seguir: el DV no corresponde al m\xf3dulo 11 de la DIAN y lo dice junto al campo (RN-PT-30).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-06"
   },
   {
    "cap": "t1-006",
    "actor": "Gerente",
    "titulo": "Corrige el DV",
    "texto": "Andr\xe9s escribe el DV calculado (7) y pasa al paso del grupo y los vinculados.",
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
    "cap": "t1-007",
    "actor": "Gerente",
    "titulo": "Vinculado en jurisdicci\xf3n no cooperante",
    "texto": "Agrega un vinculado en Bahamas. El sistema avisa en el acto que Bahamas est\xe1 en la lista de jurisdicciones no cooperantes.",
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
      "look",
      3
     ]
    ],
    "cu": "cu-07"
   },
   {
    "cap": "t1-008",
    "actor": "Gerente",
    "titulo": "La casa matriz",
    "texto": "Agrega la casa matriz en Estados Unidos con su Tax ID y pulsa \xabSiguiente\xbb.",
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
      "fill",
      3
     ],
     [
      "click",
      4
     ]
    ],
    "cu": "cu-07"
   },
   {
    "cap": "t1-009",
    "actor": "Gerente",
    "titulo": "Cifras del a\xf1o en UVT",
    "texto": "Escribe el patrimonio bruto ($ 6.000 millones) y los ingresos ($ 4.000 millones): el asistente los pasa a UVT con la UVT aprobada del a\xf1o y los compara con los topes del art. 260-5 del ET.",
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
    "cap": "t1-010",
    "actor": "Gerente",
    "titulo": "Tres operaciones con vinculados",
    "texto": "Registra las operaciones del a\xf1o: venta de inventarios producidos a la casa matriz ($ 3.000 millones), compra de inventarios para producci\xf3n a la casa matriz ($ 2.500 millones) e intereses de un pr\xe9stamo de la vinculada de Bahamas ($ 300 millones).",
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
      "click",
      4
     ]
    ],
    "cu": "cu-04"
   },
   {
    "cap": "t1-011",
    "actor": "Sistema",
    "titulo": "Obligaciones calculadas con su fuente",
    "texto": "El asistente calcula qu\xe9 debe presentar el cliente, cada obligaci\xf3n con su motivo, su fuente legal y su vencimiento por el \xfaltimo d\xedgito del NIT: declaraci\xf3n informativa, informe local (la venta y la compra de inventarios superan el tope por tipo), informe maestro (grupo multinacional) y la notificaci\xf3n del informe pa\xeds por pa\xeds.",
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
    "cu": "cu-05"
   },
   {
    "cap": "t1-012",
    "actor": "Sistema",
    "titulo": "Flujos programados",
    "texto": "Antes de crear, el asistente muestra la programaci\xf3n de flujos: cu\xe1ntos d\xedas antes de cada vencimiento se dispara cada flujo y qui\xe9n responde.",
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
    "cap": "t1-013",
    "actor": "Sistema",
    "titulo": "Encargo creado en Borrador",
    "texto": "El encargo nace en Borrador, con su c\xf3digo, el \xe1rbol de la biblioteca vigente y la lista de insumos. A\xfan no avisa al cliente: lo activa la socia.",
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
    "cap": "t1-014",
    "actor": "Gerente",
    "titulo": "La ficha en Borrador",
    "texto": "Andr\xe9s abre la ficha: resumen, obligaciones con su vencimiento, entregables y las compuertas que faltan.",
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
    "cu": "cu-08"
   },
   {
    "cap": "t1-015",
    "actor": "Socia",
    "titulo": "La socia activa",
    "texto": "Sof\xeda (socia) revisa el encargo en Borrador y pulsa \xabActivar encargo\xbb.",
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
    "cap": "t1-016",
    "actor": "Socia",
    "titulo": "Aviso al cliente sin cifras",
    "texto": "Antes de activar ve el aviso que saldr\xe1 al cliente: sin cifras, sin nombres de vinculados ni adjuntos (RN-PT-96), y qu\xe9 flujos se disparan.",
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
    "cap": "t1-017",
    "actor": "Sistema",
    "titulo": "Activo e invitaci\xf3n enviada",
    "texto": "El encargo queda activo con la biblioteca anclada (RN-PT-04). Como el cliente es nuevo, sale la invitaci\xf3n al portal para su administrador: v\xe1lida 72 horas y con doble factor.",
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
    "cap": "t1-018",
    "actor": "Sistema",
    "titulo": "Todo queda en la bit\xe1cora",
    "texto": "En la bit\xe1cora quedan la activaci\xf3n y la invitaci\xf3n, con qui\xe9n y cu\xe1ndo (correo simulado).",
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
    "cap": "t1-019",
    "actor": "Gerente",
    "titulo": "Tarjetas en el tablero",
    "texto": "En el tablero de tareas del sistema (PRY-0071 \xb7 Precios de Transferencia) aparecen las tarjetas del encargo, una por flujo disparado, en la columna de insumos del cliente.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-09"
   },
   {
    "cap": "t1-020",
    "actor": "Gerente",
    "titulo": "La tarea abre con su flujo",
    "texto": "Andr\xe9s abre la tarjeta de la declaraci\xf3n informativa: es una tarea del sistema con el diagrama BPMN de FLW-PT-DI. La etapa actual va en violeta y la compuerta C-ARR (rombo) espera los insumos del cliente.",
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
    "cu": "cu-09"
   },
   {
    "cap": "t1-021",
    "actor": "Gerente",
    "titulo": "Formularios vinculados",
    "texto": "En la pesta\xf1a Aplicaciones est\xe1n los formularios del constructor que el flujo conect\xf3 a su primer nodo: F1 a F4 (FORX-201 a FORX-204). Son los mismos que el cliente ver\xe1 en su portal.",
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
    "cu": "cu-09"
   },
   {
    "cap": "t1-022",
    "actor": "Gerente",
    "titulo": "Programaci\xf3n del encargo",
    "texto": "En el Programador, Andr\xe9s ve las programaciones del encargo nuevo: obligaci\xf3n, flujo, d\xedas antes del vencimiento, fecha de disparo y responsable. Pulsa el worker diario (simulado), que adelanta el reloj 10 d\xedas.",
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
    "cap": "t1-023",
    "actor": "Sistema",
    "titulo": "Pasan 10 d\xedas",
    "texto": "Pasan 10 d\xedas en el reloj simulado: el programador dispara solo los flujos cuya fecha lleg\xf3 y crea sus tarjetas; los dem\xe1s esperan su fecha.",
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
    "cap": "t1-024",
    "actor": "Cliente",
    "titulo": "Invitaci\xf3n vencida",
    "texto": "Nicol\xe1s (administrador del cliente) abre la invitaci\xf3n diez d\xedas despu\xe9s: era v\xe1lida por 72 horas y ya venci\xf3. El portal no lo deja entrar y le indica pedir el reenv\xedo a la firma.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-10"
   },
   {
    "cap": "t1-025",
    "actor": "Gerente",
    "titulo": "Reenv\xeda la invitaci\xf3n",
    "texto": "Andr\xe9s abre Formularios de la ficha; en los accesos del cliente ve a Nicol\xe1s como Invitado y pulsa \xabReenviar invitaci\xf3n\xbb.",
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
    "cap": "t1-026",
    "actor": "Sistema",
    "titulo": "Invitaci\xf3n reenviada",
    "texto": "Sale una invitaci\xf3n nueva, v\xe1lida otras 72 horas, sin cifras ni adjuntos; el reenv\xedo queda en la bit\xe1cora.",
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
    "cap": "t1-027",
    "actor": "Cliente",
    "titulo": "Primer ingreso con doble factor",
    "texto": "Nicol\xe1s abre la invitaci\xf3n nueva. Antes de ver nada, el portal le pide el c\xf3digo del segundo factor. Escribe uno equivocado.",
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
    "cap": "t1-028",
    "actor": "Sistema",
    "titulo": "C\xf3digo rechazado",
    "texto": "El c\xf3digo no corresponde: el portal no deja pasar.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-10"
   },
   {
    "cap": "t1-029",
    "actor": "Cliente",
    "titulo": "C\xf3digo correcto y autorizaci\xf3n de datos",
    "texto": "Escribe el c\xf3digo correcto. El portal le pide autorizar el tratamiento de sus datos (Ley 1581 de 2012) antes de entrar.",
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
    "cap": "t1-030",
    "actor": "Cliente",
    "titulo": "Resumen de lo que falta",
    "texto": "Entra al portal: ve los 4 formularios pendientes de su encargo. Solo ve lo de su empresa; los borradores de la firma no se le muestran.",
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
    "cu": "cu-10"
   },
   {
    "cap": "t1-031",
    "actor": "Cliente",
    "titulo": "Intenta abrir un archivo ajeno",
    "texto": "Nicol\xe1s pega en la barra la direcci\xf3n de un archivo de otro encargo de la firma.",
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
    "cap": "t1-032",
    "actor": "Sistema",
    "titulo": "Acceso denegado (403)",
    "texto": "El portal responde 403: el cliente solo ve lo de su empresa. El intento queda en la bit\xe1cora.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-12"
   },
   {
    "cap": "t1-033",
    "actor": "Cliente",
    "titulo": "Invita a su contadora",
    "texto": "Pulsa \xabInvitar\xbb en su equipo y registra a Olga Contadora como colaboradora, solo con acceso al F2 y el F3.",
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
      "pick",
      3
     ],
     [
      "check",
      4
     ],
     [
      "click",
      5
     ]
    ],
    "cu": "cu-11"
   },
   {
    "cap": "t1-034",
    "actor": "Sistema",
    "titulo": "Invitaci\xf3n enviada",
    "texto": "La invitaci\xf3n sale sin cifras ni adjuntos y queda en el equipo del cliente como Invitada, con las secciones que puede ver.",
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
    "cap": "t1-035",
    "actor": "Cliente",
    "titulo": "F1 \xb7 Datos generales",
    "texto": "Nicol\xe1s abre el F1: la raz\xf3n social y el NIT vienen del encargo. Completa la informaci\xf3n del grupo y escribe por error el DV 9.",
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
     ],
     [
      "fill",
      4
     ]
    ],
    "cu": "cu-15"
   },
   {
    "cap": "t1-036",
    "actor": "Cliente",
    "titulo": "Corrige el DV y declara una brecha",
    "texto": "Corrige el DV. El grupo no tiene un organigrama formal: en vez de adjuntar, pulsa \xabNo existe: declarar brecha\xbb y explica por qu\xe9.",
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
      "click",
      3
     ]
    ],
    "cu": "cu-18"
   },
   {
    "cap": "t1-037",
    "actor": "Sistema",
    "titulo": "Brecha declarada",
    "texto": "La brecha queda registrada en el campo: la firma la ver\xe1 al revisar y el socio, al aprobar el arranque.",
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
    "cap": "t1-038",
    "actor": "Cliente",
    "titulo": "Enviar exige veracidad",
    "texto": "Pulsa \xabEnviar\xbb. Antes de enviar debe marcar la declaraci\xf3n de veracidad; sin marcarla, no sale.",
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
    "cap": "t1-039",
    "actor": "Cliente",
    "titulo": "F1 enviado",
    "texto": "Marca la declaraci\xf3n y env\xeda. El F1 queda Enviado y la firma recibe el aviso (simulado).",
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
    "cap": "t1-040",
    "actor": "Cliente",
    "titulo": "F2 \xb7 Plantilla de la matriz",
    "texto": "Abre el F2 y descarga la plantilla oficial de vinculados y operaciones, generada con los datos del encargo.",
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
    "cu": "cu-16"
   },
   {
    "cap": "t1-041",
    "actor": "Cliente",
    "titulo": "Carga la plantilla diligenciada",
    "texto": "Sube la plantilla diligenciada. Antes de guardar, el sistema muestra lo que ley\xf3: vinculados, operaciones, ingresos y egresos con vinculados, y las alertas por celda.",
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
    "cap": "t1-042",
    "actor": "Cliente",
    "titulo": "Tasa con error de escala",
    "texto": "Confirma la carga, adjunta los contratos intercompa\xf1\xeda e indica que hay pr\xe9stamos. Al escribir la tasa digita 6800 en vez de 6,8: el campo la marca como posible error de escala (RN-PT-51).",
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
      "pick",
      3
     ],
     [
      "fill",
      4
     ],
     [
      "look",
      5
     ]
    ],
    "cu": "cu-20"
   },
   {
    "cap": "t1-043",
    "actor": "Cliente",
    "titulo": "Corrige la tasa",
    "texto": "Corrige la tasa a 6,8 % y la alerta desaparece.",
    "a": [
     [
      "fill",
      1
     ]
    ],
    "cu": "cu-20"
   },
   {
    "cap": "t1-044",
    "actor": "Cliente",
    "titulo": "F2 enviado",
    "texto": "Env\xeda el F2 con la declaraci\xf3n de veracidad.",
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
    "cu": "cu-16"
   },
   {
    "cap": "t1-045",
    "actor": "Cliente",
    "titulo": "F3 \xb7 Estados financieros",
    "texto": "Abre el F3: los ingresos y el patrimonio vienen del encargo. Escribe los costos y gastos operacionales ($ 3.900 millones) y los egresos con vinculados seg\xfan los EEFF ($ 2.800 millones).",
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
     ],
     [
      "fill",
      4
     ]
    ],
    "cu": "cu-17"
   },
   {
    "cap": "t1-046",
    "actor": "Cliente",
    "titulo": "EEFF de 60 MB",
    "texto": "Adjunta los estados financieros firmados: 60 MB, que se suben por partes y quedan con su huella.",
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
    "cap": "t1-047",
    "actor": "Cliente",
    "titulo": "Anexos con alertas",
    "texto": "Adjunta los anexos. El sistema detecta que el libro trae una hoja de otro cliente de la firma y v\xednculos a libros externos (RN-PT-44) y lo avisa.",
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
    "cap": "t1-048",
    "actor": "Cliente",
    "titulo": "F3 enviado",
    "texto": "Env\xeda el F3 con la declaraci\xf3n de veracidad. Con los ingresos y costos del F3 se calcula el indicador de la parte analizada.",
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
    "cap": "t1-049",
    "actor": "Cliente",
    "titulo": "F4 \xb7 Funciones, activos y riesgos",
    "texto": "Abre el F4 y describe funciones, activos y riesgos que asume la compa\xf1\xeda, e indica que no hubo reestructuraciones.",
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
      "click",
      3
     ],
     [
      "pick",
      4
     ]
    ],
    "cu": "cu-15"
   },
   {
    "cap": "t1-050",
    "actor": "Cliente",
    "titulo": "Los 4 formularios enviados",
    "texto": "Env\xeda el F4. El portal muestra los cuatro formularios enviados: ahora la firma los revisa.",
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
    "cap": "t1-051",
    "actor": "Gerente",
    "titulo": "El tablero no deja avanzar",
    "texto": "Andr\xe9s intenta mover la tarjeta del informe local a An\xe1lisis. El tablero no lo deja: los formularios est\xe1n enviados pero no aceptados (RN-PT-40).",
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
    "cu": "cu-21"
   },
   {
    "cap": "t1-052",
    "actor": "Gerente",
    "titulo": "La firma revisa los formularios",
    "texto": "Andr\xe9s abre la pesta\xf1a Formularios de la ficha: los cuatro est\xe1n Enviados, con qui\xe9n y cu\xe1ndo declar\xf3 la veracidad.",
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
    "cap": "t1-053",
    "actor": "Gerente",
    "titulo": "Observaci\xf3n sobre un campo",
    "texto": "En el F2 deja una observaci\xf3n sobre los contratos: faltan las firmas de las dos partes.",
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
    "cap": "t1-054",
    "actor": "Gerente",
    "titulo": "Devuelve el F2",
    "texto": "La observaci\xf3n queda pegada al campo. Andr\xe9s devuelve el F2 al cliente.",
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
    "cap": "t1-055",
    "actor": "Cliente",
    "titulo": "El cliente responde",
    "texto": "Nicol\xe1s ve el F2 devuelto con la observaci\xf3n en el campo. Responde que adjunta la versi\xf3n firmada.",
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
    "cu": "cu-19"
   },
   {
    "cap": "t1-056",
    "actor": "Cliente",
    "titulo": "Adjunta y reenv\xeda",
    "texto": "Adjunta la nueva versi\xf3n de los contratos (queda como versi\xf3n 2, la anterior no se borra) y reenv\xeda el F2.",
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
    "cap": "t1-057",
    "actor": "Gerente",
    "titulo": "Cierra la observaci\xf3n y acepta",
    "texto": "Andr\xe9s cierra la observaci\xf3n del F2 y lo acepta.",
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
    "cap": "t1-058",
    "actor": "Gerente",
    "titulo": "Acepta F1, F3 y F4",
    "texto": "Cierra la observaci\xf3n, acepta el F2 y luego acepta el F1, el F3 y el F4. Los cuatro quedan Aceptados.",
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
    "cap": "t1-059",
    "actor": "Gerente",
    "titulo": "El expediente",
    "texto": "En el expediente quedan todos los archivos con su RI, versi\xf3n, tama\xf1o y huella SHA-256; las alertas RN-PT-44 de los anexos quedan a la vista.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-17"
   },
   {
    "cap": "t1-060",
    "actor": "Gerente",
    "titulo": "Gerente intenta el arranque",
    "texto": "Andr\xe9s pulsa \xabAprobar arranque\xbb (C-ARR). No puede: esa compuerta la aprueba el socio.",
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
    "cu": "cu-22"
   },
   {
    "cap": "t1-061",
    "actor": "Socia",
    "titulo": "La socia aprueba C-ARR",
    "texto": "Sof\xeda (socia) aprueba la compuerta C-ARR: los cuatro formularios est\xe1n aceptados. El encargo pasa a An\xe1lisis.",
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
    "cap": "t1-062",
    "actor": "Documentador",
    "titulo": "La matriz y sus validaciones",
    "texto": "Diego (documentador) abre la Matriz: las 3 operaciones del encargo con las validaciones V1 y V2 (cuadre con los egresos con vinculados de los EEFF) y las reglas del formato 1125.",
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
    "cu": "cu-23"
   },
   {
    "cap": "t1-063",
    "actor": "Documentador",
    "titulo": "Ir a la celda del error",
    "texto": "Pulsa una alerta: el cursor salta a la celda exacta que la produce.",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-23"
   },
   {
    "cap": "t1-064",
    "actor": "Documentador",
    "titulo": "M\xe9todo y PLI por operaci\xf3n",
    "texto": "Asigna el m\xe9todo a cada operaci\xf3n: m\xe1rgenes transaccionales de utilidad (TU) para la venta y la compra de inventarios, y precio comparable (PC) para los intereses del pr\xe9stamo.",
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
      "look",
      4
     ]
    ],
    "cu": "cu-23"
   },
   {
    "cap": "t1-065",
    "actor": "Sistema",
    "titulo": "Tasa con error de escala en la matriz",
    "texto": "Para el pr\xe9stamo, Diego digita la tasa como 6800. La validaci\xf3n la marca en el acto: posible error de escala x1.000 (RN-PT-51).",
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
    "cap": "t1-066",
    "actor": "Documentador",
    "titulo": "Tasa y principal del pr\xe9stamo",
    "texto": "Corrige la tasa a 6,8 % (la del F2) y escribe el principal del pr\xe9stamo: en los pr\xe9stamos la sujeci\xf3n se mide por el principal, no por los intereses.",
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
     ]
    ],
    "cu": "cu-25"
   },
   {
    "cap": "t1-067",
    "actor": "Documentador",
    "titulo": "Paquete bloqueado",
    "texto": "Pulsa \xabGenerar paquete\xbb. No se genera: con el m\xe9todo TU falta el indicador de rentabilidad (PLI) en dos operaciones (regla R1125-07, error A).",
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
    "cu": "cu-26"
   },
   {
    "cap": "t1-068",
    "actor": "Documentador",
    "titulo": "Indicador por operaci\xf3n",
    "texto": "Asigna el margen sobre costos y gastos (MCG) como indicador de las dos operaciones con TU. Las alertas A desaparecen.",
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
      "look",
      3
     ]
    ],
    "cu": "cu-23"
   },
   {
    "cap": "t1-069",
    "actor": "Documentador",
    "titulo": "Paquete del 1125",
    "texto": "Pulsa otra vez \xabGenerar paquete\xbb: el sistema arma el paquete del formato 1125 con el total del F120 y su estado.",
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
    "cu": "cu-26"
   },
   {
    "cap": "t1-070",
    "actor": "Documentador",
    "titulo": "XML ilustrativo",
    "texto": "Abre el XML 1125: es ilustrativo, no se presenta, y su estructura est\xe1 por verificar contra el Anexo T6.3. Lo descarga para revisi\xf3n.",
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
    "cap": "t1-071",
    "actor": "Documentador",
    "titulo": "An\xe1lisis sin comparables",
    "texto": "En An\xe1lisis, el encargo nuevo no tiene comparables: la compuerta C-EXT est\xe1 pendiente. Pulsa \xabImportar de la base (simulado)\xbb.",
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
    "cu": "cu-29"
   },
   {
    "cap": "t1-072",
    "actor": "Documentador",
    "titulo": "Comparables con fuente y fecha",
    "texto": "Se cargan 10 comparables, cada uno con su fuente y la fecha de consulta (RN-PT-65), y aparece el rango intercuartil con el c\xe1lculo literal del DUR 1.2.2.2.4.5. Como el rango cambi\xf3, el paquete del 1125 generado antes queda Desactualizado (RN-PT-81).",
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
    "cap": "t1-073",
    "actor": "Documentador",
    "titulo": "Rechaza un comparable",
    "texto": "Rechaza \xabComparable Diez Inc.\xbb y escribe el motivo: funciones distintas (distribuidor sin planta). El rango se recalcula.",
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
    "cap": "t1-074",
    "actor": "Sistema",
    "titulo": "Parte analizada fuera del rango",
    "texto": "El indicador de la parte analizada sale del F3: MCG = (ingresos \u2212 costos) / costos. Queda por debajo del Q1, as\xed que se calcula el ajuste a la mediana y se indica que va a la casilla 86 del 1125.",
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
    "cu": "cu-31"
   },
   {
    "cap": "t1-075",
    "actor": "Documentador",
    "titulo": "F-C3 sin justificar",
    "texto": "Intenta guardar el F-C3 sin justificaci\xf3n ni descarte de los dem\xe1s m\xe9todos: no se guarda (RN-PT-61).",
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
    "cu": "cu-28"
   },
   {
    "cap": "t1-076",
    "actor": "Documentador",
    "titulo": "Justifica y descarta",
    "texto": "Escribe la justificaci\xf3n con los cuatro criterios y carga los motivos tipo de la biblioteca para descartar los dem\xe1s m\xe9todos; los revisa.",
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
     ],
     [
      "click",
      4
     ]
    ],
    "cu": "cu-28"
   },
   {
    "cap": "t1-077",
    "actor": "Sistema",
    "titulo": "C-EXT cumplida",
    "texto": "El F-C3 queda Guardado y la compuerta C-EXT se cumple: hay al menos 3 comparables aceptados con fuente y el m\xe9todo est\xe1 justificado.",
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
    "cu": "cu-28"
   },
   {
    "cap": "t1-078",
    "actor": "Documentador",
    "titulo": "El \xe1rbol del documento",
    "texto": "En Documento, Diego ve el \xe1rbol del informe local anclado a la versi\xf3n de la biblioteca, con el protocolo y los insumos de cada subt\xedtulo.",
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
    "cap": "t1-079",
    "actor": "Documentador",
    "titulo": "Redacci\xf3n asistida",
    "texto": "En el subt\xedtulo 2.2 pulsa \xabGenerar\xbb: el borrador marca en amarillo cada cifra que debe validarse contra su fuente (marcas de validaci\xf3n).",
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
    "cap": "t1-080",
    "actor": "Documentador",
    "titulo": "No se aprueba con marcas",
    "texto": "Acepta el borrador e intenta aprobar el subt\xedtulo: no se puede con marcas pendientes (RN-PT-85).",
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
    "cap": "t1-081",
    "actor": "Documentador",
    "titulo": "Valida la cifra con su fuente",
    "texto": "Resuelve la marca indicando la fuente del expediente.",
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
    "cu": "cu-36"
   },
   {
    "cap": "t1-082",
    "actor": "Documentador",
    "titulo": "Subt\xedtulo aprobado",
    "texto": "Sin marcas pendientes, aprueba el subt\xedtulo. El avance del documento sube.",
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
    "cap": "t1-083",
    "actor": "Documentador",
    "titulo": "Genera el resto",
    "texto": "Pulsa \xabGenerar todo\xbb: el sistema redacta los dem\xe1s subt\xedtulos con los datos del encargo.",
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
    "cap": "t1-084",
    "actor": "Documentador",
    "titulo": "Revisa y aprueba cada subt\xedtulo",
    "texto": "Diego valida cada cifra con su fuente del expediente y aprueba los subt\xedtulos uno por uno hasta el 100 %.",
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
    "cap": "t1-085",
    "actor": "Documentador",
    "titulo": "Verificaci\xf3n cruzada: un residuo",
    "texto": "Pulsa \xabVerificar\xbb: el sistema cruza el documento con la matriz, el rango y la declaraci\xf3n (cotejo AL-DI) y busca residuos. Encuentra uno: el c\xf3digo de pregunta \xabF3.1\xbb qued\xf3 en el texto del 2.5 (RN-PT-88). El documento no pasa a Candidato.",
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
     ],
     [
      "look",
      4
     ]
    ],
    "cu": "cu-37"
   },
   {
    "cap": "t1-086",
    "actor": "Documentador",
    "titulo": "Quita el residuo",
    "texto": "Pulsa \xabQuitar residuos\xbb: se eliminan del texto los c\xf3digos de pregunta y cualquier nombre de otro cliente de la firma.",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-38"
   },
   {
    "cap": "t1-087",
    "actor": "Sistema",
    "titulo": "Documento Candidato",
    "texto": "Vuelve a verificar: sin residuos y con el cotejo AL-DI sin diferencias, el documento queda Candidato.",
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
    "cap": "t1-088",
    "actor": "Calidad",
    "titulo": "Calidad registra un hallazgo",
    "texto": "Carla (calidad) revisa el encargo y abre un hallazgo A de tipo rango: \xabComparable Nueve S.A.\xbb es un comercializador sin planta, no es comparable con un fabricante. Pulsa \xabGuardar\xbb sin elegir el soporte.",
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
      "fill",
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
    "cap": "t1-089",
    "actor": "Sistema",
    "titulo": "Sin soporte no se guarda",
    "texto": "El hallazgo no se guarda: debe citar el soporte del expediente (RI-nn) que lo evidencia (RN-PT-91).",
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
    "cu": "cu-39"
   },
   {
    "cap": "t1-090",
    "actor": "Calidad",
    "titulo": "Hallazgo abierto",
    "texto": "Elige el soporte del expediente y guarda. El hallazgo queda Abierto y el sem\xe1foro del encargo cambia.",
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
    "cap": "t1-091",
    "actor": "Socia",
    "titulo": "Emisi\xf3n bloqueada",
    "texto": "Sof\xeda (socia) intenta aprobar la emisi\xf3n: C-EMI no pasa con un hallazgo A abierto (RN-PT-92).",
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
    "cap": "t1-092",
    "actor": "Documentador",
    "titulo": "El documentador no aprueba la emisi\xf3n",
    "texto": "Diego intenta aprobar la emisi\xf3n \xe9l mismo: no puede, la emisi\xf3n la aprueba el socio y nunca quien document\xf3 (RN-PT-93).",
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
    "cap": "t1-093",
    "actor": "Documentador",
    "titulo": "Tampoco cierra el hallazgo",
    "texto": "Intenta cerrar el hallazgo: tampoco puede. Solo Calidad lo cierra, con evidencia de la correcci\xf3n.",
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
    "cap": "t1-094",
    "actor": "Documentador",
    "titulo": "Rechaza el comparable",
    "texto": "Diego corrige la causa: en An\xe1lisis rechaza \xabComparable Nueve S.A.\xbb con su motivo.",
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
    "cap": "t1-095",
    "actor": "Sistema",
    "titulo": "Secciones desactualizadas",
    "texto": "El rango cambi\xf3: las secciones que usan el rango (resumen ejecutivo, 3.10 y conclusi\xf3n) y el paquete de la declaraci\xf3n quedan Desactualizados, y el documento sale de Candidato (RN-PT-81).",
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
     ],
     [
      "look",
      5
     ]
    ],
    "cu": "cu-32"
   },
   {
    "cap": "t1-096",
    "actor": "Documentador",
    "titulo": "Rehace el 3.10",
    "texto": "Abre el 3.10 y pulsa \xabGenerar\xbb: el nuevo borrador trae el rango recalculado.",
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
    "cap": "t1-097",
    "actor": "Documentador",
    "titulo": "Aprueba las tres secciones",
    "texto": "Acepta y aprueba el 3.10, y hace lo mismo con el resumen ejecutivo y la conclusi\xf3n. El avance vuelve al 100 %.",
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
    "cu": "cu-36"
   },
   {
    "cap": "t1-098",
    "actor": "Documentador",
    "titulo": "Verifica de nuevo",
    "texto": "Vuelve a pulsar \xabVerificar\xbb: sin residuos y sin diferencias con la declaraci\xf3n, el documento queda otra vez Candidato.",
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
    "cap": "t1-099",
    "actor": "Documentador",
    "titulo": "Regenera el paquete",
    "texto": "En la Matriz, el paquete del 1125 sigue Desactualizado por los cambios del rango. Diego lo genera de nuevo con el rango vigente.",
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
    "cap": "t1-100",
    "actor": "Calidad",
    "titulo": "Cierre con evidencia",
    "texto": "Carla verifica la correcci\xf3n y cierra el hallazgo escribiendo la evidencia y el soporte del expediente.",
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
    "cap": "t1-101",
    "actor": "Sistema",
    "titulo": "Hallazgo cerrado",
    "texto": "El hallazgo queda Cerrado, con qui\xe9n, cu\xe1ndo y la evidencia; el sem\xe1foro se recalcula.",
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
    "cap": "t1-102",
    "actor": "Socia",
    "titulo": "La socia aprueba la emisi\xf3n",
    "texto": "Sof\xeda aprueba la emisi\xf3n: sin hallazgos A abiertos, sin residuos y con el documento en Candidato, la compuerta C-EMI pasa.",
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
   },
   {
    "cap": "t1-103",
    "actor": "Socia",
    "titulo": "Exposici\xf3n si se presenta tarde",
    "texto": "Antes de publicar, Sof\xeda calcula la exposici\xf3n del cliente si presentara 12 d\xedas h\xe1biles tarde, con la reducci\xf3n por aceptaci\xf3n: la sanci\xf3n sale con su fuente legal.",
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
    "cap": "t1-104",
    "actor": "Gerente",
    "titulo": "Publicar al cliente",
    "texto": "Andr\xe9s publica los entregables al portal del cliente desde la pesta\xf1a Documento.",
    "a": [
     [
      "click",
      1
     ]
    ],
    "cu": "cu-43"
   },
   {
    "cap": "t1-105",
    "actor": "Sistema",
    "titulo": "Entregables publicados",
    "texto": "Quedan publicados con su versi\xf3n y huella. Al cliente le llega un aviso sin adjuntos.",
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
    "cap": "t1-106",
    "actor": "Cliente",
    "titulo": "El cliente descarga",
    "texto": "Nicol\xe1s ve los entregables en su portal y genera el enlace de descarga: vence a los 15 minutos (RN-PT-97).",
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
    "cu": "cu-43"
   },
   {
    "cap": "t1-107",
    "actor": "Cliente",
    "titulo": "Enlace vencido",
    "texto": "Descarga el archivo. Pasan 16 minutos (reloj simulado) e intenta descargar de nuevo con el mismo enlace: ya venci\xf3 y queda en la bit\xe1cora.",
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
    "cap": "t1-108",
    "actor": "Cliente",
    "titulo": "Acuse de la declaraci\xf3n",
    "texto": "Tras presentar en el portal de la DIAN, registra el n\xfamero de acuse de la declaraci\xf3n informativa. Digita uno de 8 d\xedgitos.",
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
    "cap": "t1-109",
    "actor": "Sistema",
    "titulo": "Acuse inv\xe1lido",
    "texto": "El n\xfamero no se acepta: un acuse de la DIAN tiene de 9 a 14 d\xedgitos. La obligaci\xf3n sigue sin presentar.",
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
    "cap": "t1-110",
    "actor": "Cliente",
    "titulo": "Acuse correcto",
    "texto": "Corrige el n\xfamero (10 d\xedgitos) y lo registra: la declaraci\xf3n informativa queda Presentada.",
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
    "cu": "cu-44"
   },
   {
    "cap": "t1-111",
    "actor": "Cliente",
    "titulo": "Todas las obligaciones presentadas",
    "texto": "Registra los acuses del informe local y de las dem\xe1s obligaciones. Con todos los acuses, el encargo queda Presentado.",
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
    "cap": "t1-112",
    "actor": "Gerente",
    "titulo": "Bit\xe1cora completa",
    "texto": "Andr\xe9s abre la bit\xe1cora: cada paso de la temporada qued\xf3 registrado con qui\xe9n y cu\xe1ndo, desde la creaci\xf3n hasta el \xfaltimo acuse.",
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
    "cap": "t1-113",
    "actor": "Gerente",
    "titulo": "Tablero al final",
    "texto": "En el tablero de tareas las tarjetas del encargo quedaron en la columna Presentado.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-21"
   },
   {
    "cap": "t1-114",
    "actor": "Socia",
    "titulo": "La grilla de encargos",
    "texto": "Sof\xeda busca el encargo en la grilla de encargos: lo ve en etapa Presentado, con su avance, sem\xe1foro y operaciones con vinculados.",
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
    "cu": "cu-14"
   },
   {
    "cap": "t1-115",
    "actor": "Calidad",
    "titulo": "Mejora continua",
    "texto": "En la Biblioteca, Carla ve los hallazgos que se repiten entre encargos. El de rango del encargo nuevo ya suma 2 encargos; al llegar a 3 se enciende la alerta y se puede proponer la mejora a la biblioteca.",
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
    "cap": "t1-116",
    "actor": "Socia",
    "titulo": "Cartera de la firma",
    "texto": "Sof\xeda ve la cartera: el encargo nuevo suma en Presentados y sale de los vencimientos pendientes.",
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
   }
  ]
 },
 {
  "id": "h1",
  "tipo": "historia",
  "titulo": "Nueva temporada: par\xe1metros del a\xf1o gravable",
  "perfil": "config",
  "resumen": "Antes de la temporada, Metodolog\xeda carga la UVT 2026, los festivos, la lista JNC y las tarifas de sanci\xf3n, cada uno con su fuente. El sistema no deja trabajar un a\xf1o en borrador; la Socia lo aprueba y desde ah\xed se calculan los vencimientos.",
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
    "cap": "h1-01b",
    "actor": "Metodolog\xeda",
    "titulo": "Festivos y lista JNC del a\xf1o",
    "texto": "En el mismo borrador, Laura agrega el festivo del 01/09/2027 (simulado: los festivos del AG 2026 son los de 2027, cuando vencen sus obligaciones) y \xabJurisdicci\xf3n Demo\xbb a la lista de jurisdicciones no cooperantes. Cada lista muestra su fuente y cada cambio queda anotado.",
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
    "cu": "cu-01"
   },
   {
    "cap": "h1-01c",
    "actor": "Metodolog\xeda",
    "titulo": "Tarifas de sanci\xf3n del a\xf1o",
    "texto": "Ajusta la tarifa B1 por mes de 0,1 % a 0,12 % (simulado). Las tarifas y topes de sanci\xf3n del ET 260-11 tambi\xe9n son par\xe1metros del a\xf1o: la calculadora de sanciones usa las del a\xf1o gravable del encargo.",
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
  "tipo": "historia",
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
    "texto": "Los flujos cuya fecha de disparo ya pas\xf3 crean sus tareas en el tablero de tareas del sistema (PRY-0071 \xb7 Precios de Transferencia), el mismo que usan Comercial o Mantenimientos.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "cu": "cu-09"
   },
   {
    "cap": "h2-18b",
    "actor": "Gerente",
    "titulo": "La tarea abre con su flujo",
    "texto": "Andr\xe9s abre la tarjeta: es una tarea del sistema con el diagrama BPMN de su flujo. Los nodos cerrados van en verde, la etapa actual en violeta y las compuertas (rombos) deciden si la tarea avanza o se devuelve.",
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
    "cu": "cu-09"
   },
   {
    "cap": "h2-18c",
    "actor": "Gerente",
    "titulo": "Formularios vinculados",
    "texto": "En la pesta\xf1a Aplicaciones est\xe1n los formularios del constructor que el flujo conect\xf3 a su primer nodo: F1 a F4 (FORX-201 a FORX-204), con su estado. El cliente los diligencia en su portal con el mismo renderer.",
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
    "cu": "cu-09"
   }
  ]
 },
 {
  "id": "h3",
  "tipo": "historia",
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
  "tipo": "historia",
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
  "tipo": "historia",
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
    "texto": "En el tablero de tareas, Andr\xe9s intenta llevar la tarjeta IL de EMPRESA DEMO a An\xe1lisis. El tablero lo impide: faltan insumos del cliente (RN-PT-40) y queda en la bit\xe1cora.",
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
    "cap": "h5-09b",
    "actor": "Gerente",
    "titulo": "Desde la tarea, el mismo rechazo",
    "texto": "Andr\xe9s abre la tarea: el diagrama muestra que la espera la compuerta C-ARR. Si cambia el Avance a An\xe1lisis, el sistema da el mismo rechazo con su motivo.",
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
  "tipo": "historia",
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
  "tipo": "historia",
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
  "tipo": "historia",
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
  "tipo": "historia",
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
  "tipo": "historia",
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
  "tipo": "historia",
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
    "texto": "El worker dispara los flujos que llegaron a su fecha: crea sus tareas en el tablero de tareas, los encargos que estaban en \xabPor iniciar\xbb pasan a \xabInsumos del cliente\xbb y se env\xedan los formularios al cliente (correo simulado).",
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
  "tipo": "historia",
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
 },
 {
  "id": "cA01",
  "tipo": "caso",
  "grupo": "Alta y configuraci\xf3n",
  "titulo": "A01 \xb7 Crear un encargo para un cliente nuevo",
  "perfil": "firma",
  "resumen": "El gerente registra un cliente con NIT y DV, sus vinculados, cifras y operaciones; el sistema calcula las obligaciones y programa los flujos.",
  "ficha": "Caso automatizado A01 \xb7 Alta y configuraci\xf3n \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Encargo creado con DI, IL, IM y CbC (notifica) y 4 programaciones; DV err\xf3neo bloqueado.",
  "verif": {
   "ok": true,
   "txt": "ENC-25-011: DI,IL,IM,CBC \xb7 4 programaciones \xb7 vence 09/09/2026",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cA01-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir el asistente Nuevo encargo",
    "texto": "Abrir el asistente Nuevo encargo.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA01-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Escribir la raz\xf3n social",
    "texto": "Escribir la raz\xf3n social.",
    "a": [
     [
      "fill",
      1
     ]
    ]
   },
   {
    "cap": "cA01-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Escribir el NIT 999000011: el DV se calcula solo",
    "texto": "Escribir el NIT 999000011: el DV se calcula solo.",
    "a": [
     [
      "fill",
      1
     ]
    ]
   },
   {
    "cap": "cA01-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Digitar un DV equivocado (0) y pulsar Siguiente: se bloquea",
    "texto": "Digitar un DV equivocado (0) y pulsar Siguiente: se bloquea.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA01-05",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Corregir el DV con el valor del m\xf3dulo 11",
    "texto": "Corregir el DV con el valor del m\xf3dulo 11.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA01-06",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Agregar un vinculado en Estados Unidos con Tax ID",
    "texto": "Agregar un vinculado en Estados Unidos con Tax ID.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA01-07",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Pasar a cifras del a\xf1o",
    "texto": "Pasar a cifras del a\xf1o.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA01-08",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Patrimonio $ 6.000 millones e ingresos $ 4.000 millones: se convierten a UVT",
    "texto": "Patrimonio $ 6.000 millones e ingresos $ 4.000 millones: se convierten a UVT.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA01-09",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Siguiente y registrar compra de inventarios por $ 2.500 millones",
    "texto": "Siguiente y registrar compra de inventarios por $ 2.500 millones.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA01-10",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ver las obligaciones calculadas con su fuente",
    "texto": "Ver las obligaciones calculadas con su fuente.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA01-11",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ver la programaci\xf3n de flujos (d\xedas antes y responsables)",
    "texto": "Ver la programaci\xf3n de flujos (d\xedas antes y responsables).",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA01-12",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Crear el encargo",
    "texto": "Crear el encargo.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA01-13",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Encargo creado con DI, IL, IM y CbC (notifica) y 4 programaciones; DV err\xf3neo bloqueado. Resultado obtenido: ENC-25-011: DI,IL,IM,CBC \xb7 4 programaciones \xb7 vence 09/09/2026.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cA02",
  "tipo": "caso",
  "grupo": "Alta y configuraci\xf3n",
  "titulo": "A02 \xb7 Bloqueo por par\xe1metros del a\xf1o sin aprobar (RN-PT-01)",
  "perfil": "firma",
  "resumen": "Se intenta crear un encargo del AG 2026 cuyos par\xe1metros est\xe1n en borrador.",
  "ficha": "Caso automatizado A02 \xb7 Alta y configuraci\xf3n \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "El asistente se detiene en el paso 3 con el aviso RN-PT-01.",
  "verif": {
   "ok": true,
   "txt": "Paso actual: 3 \xb7 bloqueo visible: true",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cA02-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir el asistente",
    "texto": "Abrir el asistente.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA02-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Elegir el cliente COMERCIAL EJEMPLO",
    "texto": "Elegir el cliente COMERCIAL EJEMPLO.",
    "a": [
     [
      "pick",
      1
     ]
    ]
   },
   {
    "cap": "cA02-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Cambiar el a\xf1o gravable a 2026 (borrador)",
    "texto": "Cambiar el a\xf1o gravable a 2026 (borrador).",
    "a": [
     [
      "pick",
      1
     ]
    ]
   },
   {
    "cap": "cA02-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Siguiente: vinculados",
    "texto": "Siguiente: vinculados.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA02-05",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "El paso 3 muestra el bloqueo",
    "texto": "El paso 3 muestra el bloqueo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA02-06",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Intentar seguir",
    "texto": "Intentar seguir.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA02-07",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: El asistente se detiene en el paso 3 con el aviso RN-PT-01. Resultado obtenido: Paso actual: 3 \xb7 bloqueo visible: true.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cA03",
  "tipo": "caso",
  "grupo": "Alta y configuraci\xf3n",
  "titulo": "A03 \xb7 Aprobar par\xe1metros AG 2026 con segregaci\xf3n",
  "perfil": "firma",
  "resumen": "La responsable de metodolog\xeda ajusta la UVT 2026 e intenta aprobar; solo el socio puede hacerlo.",
  "ficha": "Caso automatizado A03 \xb7 Alta y configuraci\xf3n \xb7 empieza Laura (T-MET)",
  "esperado": "Metodolog\xeda no aprueba; la socia aprueba y el a\xf1o queda Aprobado.",
  "verif": {
   "ok": true,
   "txt": "AG 2026: Aprobado por Sof\xeda Socia",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cA03-01",
    "actor": "Laura (T-MET)",
    "titulo": "Ir a Par\xe1metros del a\xf1o",
    "texto": "Ir a Par\xe1metros del a\xf1o.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA03-02",
    "actor": "Laura (T-MET)",
    "titulo": "Editar la UVT 2026",
    "texto": "Editar la UVT 2026.",
    "a": [
     [
      "fill",
      1
     ]
    ]
   },
   {
    "cap": "cA03-03",
    "actor": "Laura (T-MET)",
    "titulo": "Intentar aprobar como metodolog\xeda: bloqueado",
    "texto": "Intentar aprobar como metodolog\xeda: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA03-04",
    "actor": "Laura (T-MET)",
    "titulo": "Entrar como la socia (T-SOC)",
    "texto": "Entrar como la socia (T-SOC).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA03-05",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Aprobar los par\xe1metros",
    "texto": "Aprobar los par\xe1metros.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA03-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Metodolog\xeda no aprueba; la socia aprueba y el a\xf1o queda Aprobado. Resultado obtenido: AG 2026: Aprobado por Sof\xeda Socia.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cA04",
  "tipo": "caso",
  "grupo": "Alta y configuraci\xf3n",
  "titulo": "A04 \xb7 Autogesti\xf3n: la empresa se gestiona a s\xed misma",
  "perfil": "firma",
  "resumen": "Se cambia del modo firma (varios clientes) al modo empresa: solo se ven las entidades propias.",
  "ficha": "Caso automatizado A04 \xb7 Alta y configuraci\xf3n \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "En autogesti\xf3n la grilla muestra 3 encargos (EMPRESA DEMO y dos entidades del grupo).",
  "verif": {
   "ok": true,
   "txt": "Modo propia \xb7 3 encargos visibles",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cA04-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Modo firma: la grilla muestra todos los clientes",
    "texto": "Modo firma: la grilla muestra todos los clientes.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA04-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Cambiar a Mi empresa \xb7 autogesti\xf3n",
    "texto": "Cambiar a Mi empresa \xb7 autogesti\xf3n.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA04-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ver las entidades del grupo",
    "texto": "Ver las entidades del grupo.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA04-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Volver a encargos",
    "texto": "Volver a encargos.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA04-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: En autogesti\xf3n la grilla muestra 3 encargos (EMPRESA DEMO y dos entidades del grupo). Resultado obtenido: Modo propia \xb7 3 encargos visibles.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cA05",
  "tipo": "caso",
  "grupo": "Grilla",
  "titulo": "A05 \xb7 Todo el poder de la grilla: filtro guardado, agrupar, ordenar y marcar",
  "perfil": "firma",
  "resumen": "La socia aplica el filtro guardado \"Rojos y amarillos\", agrupa por etapa y marca una fila.",
  "ficha": "Caso automatizado A05 \xb7 Grilla \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Quedan solo los encargos en rojo o amarillo agrupados por etapa; la fila marcada conserva su color.",
  "verif": {
   "ok": true,
   "txt": "2 encargos (ENC-25-003 amarillo, ENC-25-004 rojo)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cA05-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir el men\xfa de filtros guardados",
    "texto": "Abrir el men\xfa de filtros guardados.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA05-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Aplicar \"Rojos y amarillos\" (condici\xf3n O)",
    "texto": "Aplicar \"Rojos y amarillos\" (condici\xf3n O).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA05-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Agrupar por etapa",
    "texto": "Agrupar por etapa.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA05-04",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Marcar en rojo la fila de SERVICIOS PRUEBA",
    "texto": "Marcar en rojo la fila de SERVICIOS PRUEBA.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA05-05",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Ver el conteo y subtotales del grupo",
    "texto": "Ver el conteo y subtotales del grupo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA05-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Quedan solo los encargos en rojo o amarillo agrupados por etapa; la fila marcada conserva su color. Resultado obtenido: 2 encargos (ENC-25-003 amarillo, ENC-25-004 rojo).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cB01",
  "tipo": "caso",
  "grupo": "Sujeci\xf3n y obligaciones",
  "titulo": "B01 \xb7 Una empresa peque\xf1a con operaci\xf3n JNC queda obligada a declarar",
  "perfil": "firma",
  "resumen": "AGRO FICTICIO no supera topes. Se cambia el pa\xeds del vinculado a Bahamas (lista JNC).",
  "ficha": "Caso automatizado B01 \xb7 Sujeci\xf3n y obligaciones \xb7 empieza Laura (T-MET)",
  "esperado": "Pasa a estar obligada a DI por ET 260-7, aunque no supere 100.000 / 61.000 UVT.",
  "verif": {
   "ok": true,
   "txt": "DI: true \xb7 Operaciones con jurisdicci\xf3n no cooperante",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cB01-01",
    "actor": "Laura (T-MET)",
    "titulo": "Abrir el encargo de AGRO FICTICIO",
    "texto": "Abrir el encargo de AGRO FICTICIO.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cB01-02",
    "actor": "Laura (T-MET)",
    "titulo": "Ver que hoy no tiene obligaciones",
    "texto": "Ver que hoy no tiene obligaciones.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cB01-03",
    "actor": "Laura (T-MET)",
    "titulo": "Ir a Vinculados",
    "texto": "Ir a Vinculados.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cB01-04",
    "actor": "Laura (T-MET)",
    "titulo": "Cambiar el pa\xeds a Bahamas",
    "texto": "Cambiar el pa\xeds a Bahamas.",
    "a": [
     [
      "pick",
      1
     ]
    ]
   },
   {
    "cap": "cB01-05",
    "actor": "Laura (T-MET)",
    "titulo": "Volver al resumen: DI obligatoria por JNC",
    "texto": "Volver al resumen: DI obligatoria por JNC.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cB01-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Pasa a estar obligada a DI por ET 260-7, aunque no supere 100.000 / 61.000 UVT. Resultado obtenido: DI: true \xb7 Operaciones con jurisdicci\xf3n no cooperante.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cB02",
  "tipo": "caso",
  "grupo": "Sujeci\xf3n y obligaciones",
  "titulo": "B02 \xb7 El pr\xe9stamo se mide por el principal, no por los intereses",
  "perfil": "firma",
  "resumen": "EMPRESA DEMO paga intereses por $ 95 millones sobre un principal de $ 1.800 millones (36.145 UVT). Se corrige el principal a $ 2.500 millones.",
  "ficha": "Caso automatizado B02 \xb7 Sujeci\xf3n y obligaciones \xb7 empieza Diego (T-DOC)",
  "esperado": "El tipo 42 pasa de \"Solo se declara\" a \"Documenta en IL\" (50.202 UVT > 45.000).",
  "verif": {
   "ok": true,
   "txt": "Tipo 42: 50.202 UVT \xb7 documenta",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cB02-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir EMPRESA DEMO \xb7 Resumen",
    "texto": "Abrir EMPRESA DEMO \xb7 Resumen.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cB02-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Ir a la matriz de operaciones",
    "texto": "Ir a la matriz de operaciones.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cB02-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Cambiar el principal del pr\xe9stamo a $ 2.500 millones",
    "texto": "Cambiar el principal del pr\xe9stamo a $ 2.500 millones.",
    "a": [
     [
      "fill",
      1
     ]
    ]
   },
   {
    "cap": "cB02-04",
    "actor": "Diego (T-DOC)",
    "titulo": "Ver la sujeci\xf3n por tipo en el resumen",
    "texto": "Ver la sujeci\xf3n por tipo en el resumen.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cB02-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: El tipo 42 pasa de \"Solo se declara\" a \"Documenta en IL\" (50.202 UVT > 45.000). Resultado obtenido: Tipo 42: 50.202 UVT \xb7 documenta.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cB03",
  "tipo": "caso",
  "grupo": "Sujeci\xf3n y obligaciones",
  "titulo": "B03 \xb7 Vencimiento por \xfaltimo d\xedgito del NIT",
  "perfil": "firma",
  "resumen": "El calendario calcula el d\xeda h\xe1bil de septiembre de 2026 seg\xfan el \xfaltimo d\xedgito (1 = 7.\xba h\xe1bil ... 0 = 16.\xba).",
  "ficha": "Caso automatizado B03 \xb7 Sujeci\xf3n y obligaciones \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "NIT terminado en 4 vence el 14/09/2026; en 1 el 09/09/2026; en 0 el 22/09/2026; CbC el 15/12/2026.",
  "verif": {
   "ok": true,
   "txt": "d\xedgito 4: 14/09/2026 \xb7 1: 09/09/2026 \xb7 0: 22/09/2026 \xb7 CbC: 15/12/2026",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cB03-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir el calendario",
    "texto": "Abrir el calendario.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cB03-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ver la tabla de plazos por d\xedgito",
    "texto": "Ver la tabla de plazos por d\xedgito.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cB03-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Saltar a diciembre: pa\xeds por pa\xeds",
    "texto": "Saltar a diciembre: pa\xeds por pa\xeds.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cB03-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: NIT terminado en 4 vence el 14/09/2026; en 1 el 09/09/2026; en 0 el 22/09/2026; CbC el 15/12/2026. Resultado obtenido: d\xedgito 4: 14/09/2026 \xb7 1: 09/09/2026 \xb7 0: 22/09/2026 \xb7 CbC: 15/12/2026.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cB04",
  "tipo": "caso",
  "grupo": "Sujeci\xf3n y obligaciones",
  "titulo": "B04 \xb7 Matriz colombiana grande: presenta el informe pa\xeds por pa\xeds",
  "perfil": "firma",
  "resumen": "FARMA DEMOSTRATIVA es matriz colombiana con ingresos consolidados de $ 4,4 billones (> 81.000.000 UVT).",
  "ficha": "Caso automatizado B04 \xb7 Sujeci\xf3n y obligaciones \xb7 empieza Laura (T-MET)",
  "esperado": "CbC en modo Presenta (no solo notifica) e IM obligatorio.",
  "verif": {
   "ok": true,
   "txt": "CbC: Presenta \xb7 IM: true",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cB04-01",
    "actor": "Laura (T-MET)",
    "titulo": "Abrir FARMA DEMOSTRATIVA",
    "texto": "Abrir FARMA DEMOSTRATIVA.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cB04-02",
    "actor": "Laura (T-MET)",
    "titulo": "Leer la tarjeta CbC y su fuente",
    "texto": "Leer la tarjeta CbC y su fuente.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cB04-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: CbC en modo Presenta (no solo notifica) e IM obligatorio. Resultado obtenido: CbC: Presenta \xb7 IM: true.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cC01",
  "tipo": "caso",
  "grupo": "Formularios del cliente",
  "titulo": "C01 \xb7 El cliente diligencia F1 y lo env\xeda",
  "perfil": "cliente",
  "resumen": "Mario (cliente) entra a su portal, abre F1, digita un DV equivocado, lo corrige, adjunta el organigrama y env\xeda.",
  "ficha": "Caso automatizado C01 \xb7 Formularios del cliente \xb7 empieza Mario (C-ADM)",
  "esperado": "F1 queda Enviado con la declaraci\xf3n de veracidad; el organigrama recibe RI-nn y huella; el DV err\xf3neo se se\xf1al\xf3 en vivo.",
  "verif": {
   "ok": true,
   "txt": "F1: Enviado",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cC01-01",
    "actor": "Mario (C-ADM)",
    "titulo": "El cliente ve su portal \"Le faltan...\"",
    "texto": "El cliente ve su portal \"Le faltan...\".",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC01-02",
    "actor": "Mario (C-ADM)",
    "titulo": "Abrir F1",
    "texto": "Abrir F1.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC01-03",
    "actor": "Mario (C-ADM)",
    "titulo": "Digitar DV 9 (incorrecto)",
    "texto": "Digitar DV 9 (incorrecto).",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC01-04",
    "actor": "Mario (C-ADM)",
    "titulo": "Corregir el DV",
    "texto": "Corregir el DV.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC01-05",
    "actor": "Mario (C-ADM)",
    "titulo": "Adjuntar el organigrama (simulado)",
    "texto": "Adjuntar el organigrama (simulado).",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC01-06",
    "actor": "Mario (C-ADM)",
    "titulo": "Enviar a la firma",
    "texto": "Enviar a la firma.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC01-07",
    "actor": "Mario (C-ADM)",
    "titulo": "Marcar la declaraci\xf3n de veracidad y confirmar",
    "texto": "Marcar la declaraci\xf3n de veracidad y confirmar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC01-08",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: F1 queda Enviado con la declaraci\xf3n de veracidad; el organigrama recibe RI-nn y huella; el DV err\xf3neo se se\xf1al\xf3 en vivo. Resultado obtenido: F1: Enviado.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cC02",
  "tipo": "caso",
  "grupo": "Formularios del cliente",
  "titulo": "C02 \xb7 La firma devuelve F2 con observaci\xf3n",
  "perfil": "firma",
  "resumen": "El gerente revisa F2 enviado y lo devuelve; el cliente ve la observaci\xf3n en su portal.",
  "ficha": "Caso automatizado C02 \xb7 Formularios del cliente \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "F2 Devuelto con la observaci\xf3n visible para el cliente.",
  "verif": {
   "ok": true,
   "txt": "F2: Devuelto \xb7 Falta el contrato del pr\xe9stamo con Grupo Demo Holdings",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cC02-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir EMPRESA DEMO \xb7 Formularios",
    "texto": "Abrir EMPRESA DEMO \xb7 Formularios.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC02-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir F2 (Enviado)",
    "texto": "Abrir F2 (Enviado).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC02-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Devolver con observaci\xf3n",
    "texto": "Devolver con observaci\xf3n.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC02-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Escribir la observaci\xf3n y guardar",
    "texto": "Escribir la observaci\xf3n y guardar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC02-05",
    "actor": "Mario (C-ADM)",
    "titulo": "Entrar como el cliente y ver su portal",
    "texto": "Entrar como el cliente y ver su portal.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC02-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: F2 Devuelto con la observaci\xf3n visible para el cliente. Resultado obtenido: F2: Devuelto \xb7 Falta el contrato del pr\xe9stamo con Grupo Demo Holdings.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cC03",
  "tipo": "caso",
  "grupo": "Formularios del cliente",
  "titulo": "C03 \xb7 Tasa del pr\xe9stamo con error de escala x1.000 (RN-PT-51)",
  "perfil": "cliente",
  "resumen": "Con F2 devuelto, el cliente escribe la tasa 6800 (quiso decir 6,8 %).",
  "ficha": "Caso automatizado C03 \xb7 Formularios del cliente \xb7 empieza Mario (C-ADM)",
  "esperado": "El campo se marca en rojo y no deja enviar; con 6,8 se env\xeda.",
  "verif": {
   "ok": true,
   "txt": "F2: Enviado \xb7 tasa 6,8",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cC03-01",
    "actor": "Mario (C-ADM)",
    "titulo": "Abrir F2 devuelto",
    "texto": "Abrir F2 devuelto.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC03-02",
    "actor": "Mario (C-ADM)",
    "titulo": "La matriz y los contratos ya est\xe1n en el expediente (RI-nn y huella)",
    "texto": "La matriz y los contratos ya est\xe1n en el expediente (RI-nn y huella).",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC03-03",
    "actor": "Mario (C-ADM)",
    "titulo": "Escribir la tasa 6800",
    "texto": "Escribir la tasa 6800.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC03-04",
    "actor": "Mario (C-ADM)",
    "titulo": "Intentar enviar: bloqueado",
    "texto": "Intentar enviar: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC03-05",
    "actor": "Mario (C-ADM)",
    "titulo": "Corregir a 6,8 y enviar",
    "texto": "Corregir a 6,8 y enviar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC03-06",
    "actor": "Mario (C-ADM)",
    "titulo": "Confirmar con la declaraci\xf3n de veracidad",
    "texto": "Confirmar con la declaraci\xf3n de veracidad.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC03-07",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: El campo se marca en rojo y no deja enviar; con 6,8 se env\xeda. Resultado obtenido: F2: Enviado \xb7 tasa 6,8.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cC04",
  "tipo": "caso",
  "grupo": "Formularios del cliente",
  "titulo": "C04 \xb7 La firma acepta los 4 formularios: pasa la compuerta C-ARR",
  "perfil": "firma",
  "resumen": "El cliente envi\xf3 todo; el gerente acepta F1 a F4.",
  "ficha": "Caso automatizado C04 \xb7 Formularios del cliente \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Con los 4 aceptados el encargo pasa a Validaci\xf3n (C-ARR); la socia aprueba la compuerta y pasa a An\xe1lisis.",
  "verif": {
   "ok": true,
   "txt": "C-ARR OK \xb7 etapa An\xe1lisis",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cC04-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir EMPRESA DEMO \xb7 Formularios",
    "texto": "Abrir EMPRESA DEMO \xb7 Formularios.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC04-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Aceptar F1",
    "texto": "Aceptar F1.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC04-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Aceptar F2",
    "texto": "Aceptar F2.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC04-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Aceptar F3",
    "texto": "Aceptar F3.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC04-05",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Aceptar F4 y ver la compuerta",
    "texto": "Aceptar F4 y ver la compuerta.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC04-06",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "La socia aprueba C-ARR",
    "texto": "La socia aprueba C-ARR.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC04-07",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Con los 4 aceptados el encargo pasa a Validaci\xf3n (C-ARR); la socia aprueba la compuerta y pasa a An\xe1lisis. Resultado obtenido: C-ARR OK \xb7 etapa An\xe1lisis.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cC05",
  "tipo": "caso",
  "grupo": "Formularios del cliente",
  "titulo": "C05 \xb7 Invitado externo sin vencimiento no se crea (RN-PT-98)",
  "perfil": "firma",
  "resumen": "Se invita a un auditor externo a ver los formularios.",
  "ficha": "Caso automatizado C05 \xb7 Formularios del cliente \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Sin fecha de vencimiento se bloquea; con fecha se env\xeda la invitaci\xf3n (simulada).",
  "verif": {
   "ok": true,
   "txt": "Invitado externo auditor@externo.test hasta 2026-09-30",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cC05-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir EMPRESA DEMO \xb7 Formularios",
    "texto": "Abrir EMPRESA DEMO \xb7 Formularios.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC05-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Invitar colaborador externo",
    "texto": "Invitar colaborador externo.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC05-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Guardar sin fecha: bloqueado",
    "texto": "Guardar sin fecha: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC05-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Poner vencimiento 30/09/2026 y guardar",
    "texto": "Poner vencimiento 30/09/2026 y guardar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC05-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Sin fecha de vencimiento se bloquea; con fecha se env\xeda la invitaci\xf3n (simulada). Resultado obtenido: Invitado externo auditor@externo.test hasta 2026-09-30.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cD01",
  "tipo": "caso",
  "grupo": "Matriz de operaciones",
  "titulo": "D01 \xb7 Importar Excel con tasa x1.000 y corregirla",
  "perfil": "firma",
  "resumen": "Se importa la matriz desde Excel; trae un pr\xe9stamo con tasa 720 %.",
  "ficha": "Caso automatizado D01 \xb7 Matriz de operaciones \xb7 empieza Diego (T-DOC)",
  "esperado": "Aparece la alerta RN-PT-51 en la celda de tasa; corregida a 7,2 desaparece.",
  "verif": {
   "ok": true,
   "txt": "Sin alertas de escala",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cD01-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir EMPRESA DEMO \xb7 Matriz",
    "texto": "Abrir EMPRESA DEMO \xb7 Matriz.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cD01-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Importar Excel (simulado)",
    "texto": "Importar Excel (simulado).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cD01-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Ver la validaci\xf3n RN-PT-51",
    "texto": "Ver la validaci\xf3n RN-PT-51.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cD01-04",
    "actor": "Diego (T-DOC)",
    "titulo": "Corregir la tasa a 7,2",
    "texto": "Corregir la tasa a 7,2.",
    "a": [
     [
      "fill",
      1
     ]
    ]
   },
   {
    "cap": "cD01-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Aparece la alerta RN-PT-51 en la celda de tasa; corregida a 7,2 desaparece. Resultado obtenido: Sin alertas de escala.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cD02",
  "tipo": "caso",
  "grupo": "Matriz de operaciones",
  "titulo": "D02 \xb7 Vinculado sin Tax ID bloquea el paquete 1125",
  "perfil": "firma",
  "resumen": "Demo Envases M\xe9xico no tiene Tax ID: es error A de la matriz.",
  "ficha": "Caso automatizado D02 \xb7 Matriz de operaciones \xb7 empieza Diego (T-DOC)",
  "esperado": "El paquete 1125 no se genera; con el Tax ID se genera (simulado).",
  "verif": {
   "ok": true,
   "txt": "Paquete 1125 generado (simulado): 5 registros y totales 27-33",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cD02-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir EMPRESA DEMO \xb7 Matriz",
    "texto": "Abrir EMPRESA DEMO \xb7 Matriz.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cD02-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Intentar generar el paquete 1125",
    "texto": "Intentar generar el paquete 1125.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cD02-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Ir a Vinculados y escribir el Tax ID",
    "texto": "Ir a Vinculados y escribir el Tax ID.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cD02-04",
    "actor": "Diego (T-DOC)",
    "titulo": "Generar el paquete 1125",
    "texto": "Generar el paquete 1125.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cD02-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: El paquete 1125 no se genera; con el Tax ID se genera (simulado). Resultado obtenido: Paquete 1125 generado (simulado): 5 registros y totales 27-33.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cE01",
  "tipo": "caso",
  "grupo": "An\xe1lisis econ\xf3mico",
  "titulo": "E01 \xb7 Rango intercuartil literal y ajuste a la mediana",
  "perfil": "firma",
  "resumen": "10 comparables aceptados (uno rechazado). La parte analizada obtuvo 3,00 %.",
  "ficha": "Caso automatizado E01 \xb7 An\xe1lisis econ\xf3mico \xb7 empieza Diego (T-DOC)",
  "esperado": "Q1 4,30 \xb7 mediana 7,15 \xb7 Q3 9,45; fuera del rango: ajuste a la mediana (casilla 86).",
  "verif": {
   "ok": true,
   "txt": "Q1 4,30 \xb7 Med 7,15 \xb7 Q3 9,45",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cE01-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir EMPRESA DEMO \xb7 An\xe1lisis econ\xf3mico",
    "texto": "Abrir EMPRESA DEMO \xb7 An\xe1lisis econ\xf3mico.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cE01-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Ver el rango con los pasos del DUR",
    "texto": "Ver el rango con los pasos del DUR.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cE01-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Ver el ajuste calculado",
    "texto": "Ver el ajuste calculado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cE01-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Q1 4,30 \xb7 mediana 7,15 \xb7 Q3 9,45; fuera del rango: ajuste a la mediana (casilla 86). Resultado obtenido: Q1 4,30 \xb7 Med 7,15 \xb7 Q3 9,45.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cE02",
  "tipo": "caso",
  "grupo": "An\xe1lisis econ\xf3mico",
  "titulo": "E02 \xb7 Rechazar un comparable con motivo recalcula el rango",
  "perfil": "firma",
  "resumen": "Se rechaza \"Comparable Diez Inc.\" (14,00 %) por funciones distintas.",
  "ficha": "Caso automatizado E02 \xb7 An\xe1lisis econ\xf3mico \xb7 empieza Diego (T-DOC)",
  "esperado": "Con 9 valores la mediana pasa a 6,80 y el motivo queda en la bit\xe1cora.",
  "verif": {
   "ok": true,
   "txt": "9 comparables \xb7 mediana 6,80",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cE02-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir el an\xe1lisis econ\xf3mico",
    "texto": "Abrir el an\xe1lisis econ\xf3mico.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cE02-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Rechazar Comparable Diez Inc.",
    "texto": "Rechazar Comparable Diez Inc..",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cE02-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Escribir el motivo",
    "texto": "Escribir el motivo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cE02-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Con 9 valores la mediana pasa a 6,80 y el motivo queda en la bit\xe1cora. Resultado obtenido: 9 comparables \xb7 mediana 6,80.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cE03",
  "tipo": "caso",
  "grupo": "An\xe1lisis econ\xf3mico",
  "titulo": "E03 \xb7 Compuerta C-EXT: justificaci\xf3n del m\xe9todo y fuente de comparables",
  "perfil": "firma",
  "resumen": "INDUSTRIAS MUESTRA tiene comparables pero falta justificar el m\xe9todo (RN-PT-61).",
  "ficha": "Caso automatizado E03 \xb7 An\xe1lisis econ\xf3mico \xb7 empieza Diego (T-DOC)",
  "esperado": "Con la justificaci\xf3n C-EXT pasa; un comparable sin fuente la vuelve a bloquear (RN-PT-65).",
  "verif": {
   "ok": true,
   "txt": "C-EXT: Comparables sin fuente o fecha (RN-PT-65)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cE03-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir INDUSTRIAS MUESTRA \xb7 An\xe1lisis",
    "texto": "Abrir INDUSTRIAS MUESTRA \xb7 An\xe1lisis.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cE03-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Escribir la justificaci\xf3n con los 4 criterios",
    "texto": "Escribir la justificaci\xf3n con los 4 criterios.",
    "a": [
     [
      "fill",
      1
     ]
    ]
   },
   {
    "cap": "cE03-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Descartar los dem\xe1s m\xe9todos (motivos tipo) y guardar el F-C3",
    "texto": "Descartar los dem\xe1s m\xe9todos (motivos tipo) y guardar el F-C3.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cE03-04",
    "actor": "Diego (T-DOC)",
    "titulo": "C-EXT en verde",
    "texto": "C-EXT en verde.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cE03-05",
    "actor": "Diego (T-DOC)",
    "titulo": "Agregar un comparable sin fuente",
    "texto": "Agregar un comparable sin fuente.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cE03-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Con la justificaci\xf3n C-EXT pasa; un comparable sin fuente la vuelve a bloquear (RN-PT-65). Resultado obtenido: C-EXT: Comparables sin fuente o fecha (RN-PT-65).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cF01",
  "tipo": "caso",
  "grupo": "Programador y tablero",
  "titulo": "F01 \xb7 El worker dispara los flujos al llegar la fecha",
  "perfil": "firma",
  "resumen": "Se adelanta el reloj simulado 10 d\xedas: las programaciones de DI que vencen en septiembre se disparan 60 d\xedas antes.",
  "ficha": "Caso automatizado F01 \xb7 Programador y tablero \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Se crean tareas nuevas en el tablero y las programaciones pasan a Disparada.",
  "verif": {
   "ok": true,
   "txt": "5 flujo(s) disparado(s): FLW-PT-DI ENC-25-004, FLW-PT-DI ENC-25-006, FLW-PT-DI ENC-25-007, FLW-PT-DI ENC-25-009, FLW-PT-DI ENC-25-010",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cF01-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ir al programador",
    "texto": "Ir al programador.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cF01-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ver las que esperan disparo",
    "texto": "Ver las que esperan disparo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF01-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Adelantar el reloj 10 d\xedas (worker diario)",
    "texto": "Adelantar el reloj 10 d\xedas (worker diario).",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF01-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ver las tarjetas nuevas en el tablero",
    "texto": "Ver las tarjetas nuevas en el tablero.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF01-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Se crean tareas nuevas en el tablero y las programaciones pasan a Disparada. Resultado obtenido: 5 flujo(s) disparado(s): FLW-PT-DI ENC-25-004, FLW-PT-DI ENC-25-006, FLW-PT-DI ENC-25-007, FLW-PT-DI ENC-25-009, FLW-PT-DI ENC-25-010.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cF02",
  "tipo": "caso",
  "grupo": "Programador y tablero",
  "titulo": "F02 \xb7 Cambiar los d\xedas antes, pausar y disparar ahora",
  "perfil": "firma",
  "resumen": "La programaci\xf3n CbC de EMPRESA DEMO dispara 30 d\xedas antes; se cambia a 150 y se dispara manualmente.",
  "ficha": "Caso automatizado F02 \xb7 Programador y tablero \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Nueva fecha de disparo; al disparar se crea la tarea CbC.",
  "verif": {
   "ok": true,
   "txt": "D\xedas antes 150 \xb7 Disparada \xb7 tarea T-PT-0021",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cF02-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir la programaci\xf3n CbC de EMPRESA DEMO",
    "texto": "Abrir la programaci\xf3n CbC de EMPRESA DEMO.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF02-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Cambiar a 150 d\xedas antes y guardar",
    "texto": "Cambiar a 150 d\xedas antes y guardar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF02-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Disparar ahora desde el men\xfa contextual",
    "texto": "Disparar ahora desde el men\xfa contextual.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cF02-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Nueva fecha de disparo; al disparar se crea la tarea CbC. Resultado obtenido: D\xedas antes 150 \xb7 Disparada \xb7 tarea T-PT-0021.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cF03",
  "tipo": "caso",
  "grupo": "Programador y tablero",
  "titulo": "F03 \xb7 El tablero bloquea avanzar sin compuerta",
  "perfil": "firma",
  "resumen": "Se intenta arrastrar la tarea IL de EMPRESA DEMO de \"Insumos del cliente\" a \"An\xe1lisis\" sin que el cliente haya enviado todo.",
  "ficha": "Caso automatizado F03 \xb7 Programador y tablero \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Movimiento rechazado con el motivo (RN-PT-40 / C-ARR) y registrado en la bit\xe1cora.",
  "verif": {
   "ok": true,
   "txt": "Columna Insumos del cliente \xb7 Intento bloqueado de mover T-PT-0002 a An\xe1lisis: El cliente no ha enviado F1, F3, F4 (RN-PT-40)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cF03-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ir al tablero de tareas",
    "texto": "Ir al tablero de tareas.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF03-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Arrastrar la tarjeta IL de EMPRESA DEMO a An\xe1lisis",
    "texto": "Arrastrar la tarjeta IL de EMPRESA DEMO a An\xe1lisis.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cF03-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Movimiento rechazado con el motivo (RN-PT-40 / C-ARR) y registrado en la bit\xe1cora. Resultado obtenido: Columna Insumos del cliente \xb7 Intento bloqueado de mover T-PT-0002 a An\xe1lisis: El cliente no ha enviado F1, F3, F4 (RN-PT-40).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cF04",
  "tipo": "caso",
  "grupo": "Programador y tablero",
  "titulo": "F04 \xb7 El flujo crea la tarea en el tablero del sistema y se abre con su flujo",
  "perfil": "firma",
  "resumen": "Se dispara la programaci\xf3n CbC de EMPRESA DEMO. La tarea cae en el tablero del sistema (Administrar actividades) y se abre en el modal de tarea con el diagrama BPMN y sus formularios vinculados.",
  "ficha": "Caso automatizado F04 \xb7 Programador y tablero \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Tarjeta nueva en el tablero PRY-0071; la tarea muestra el flujo FLW-PT-CBC con la etapa actual y el formulario F1 (FORX-201) del constructor.",
  "verif": {
   "ok": true,
   "txt": "T-PT-0021 en PRY-0071 \xb7 formularios vinculados: FORX-201 \xb7 En diligenciamiento",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cF04-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Disparar la programaci\xf3n CbC de EMPRESA DEMO",
    "texto": "Disparar la programaci\xf3n CbC de EMPRESA DEMO.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF04-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ver la tarjeta nueva en el tablero del sistema",
    "texto": "Ver la tarjeta nueva en el tablero del sistema.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF04-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir la tarea: diagrama del flujo con la etapa actual",
    "texto": "Abrir la tarea: diagrama del flujo con la etapa actual.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF04-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Pesta\xf1a Aplicaciones: formularios vinculados del constructor",
    "texto": "Pesta\xf1a Aplicaciones: formularios vinculados del constructor.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF04-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Tarjeta nueva en el tablero PRY-0071; la tarea muestra el flujo FLW-PT-CBC con la etapa actual y el formulario F1 (FORX-201) del constructor. Resultado obtenido: T-PT-0021 en PRY-0071 \xb7 formularios vinculados: FORX-201 \xb7 En diligenciamiento.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cF05",
  "tipo": "caso",
  "grupo": "Programador y tablero",
  "titulo": "F05 \xb7 El avance de la tarea respeta la compuerta del flujo",
  "perfil": "firma",
  "resumen": "Desde el modal de la tarea IL de EMPRESA DEMO se intenta poner el Avance en \"An\xe1lisis\" sin que el cliente haya enviado todo.",
  "ficha": "Caso automatizado F05 \xb7 Programador y tablero \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "El sistema rechaza el cambio con el motivo de la compuerta (RN-PT-40 / C-ARR), la tarjeta no se mueve y queda en la bit\xe1cora.",
  "verif": {
   "ok": true,
   "txt": "Columna Insumos del cliente \xb7 Intento bloqueado de mover T-PT-0002 a An\xe1lisis: El cliente no ha enviado F1, F3, F4 (RN-PT-40)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cF05-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir la tarea IL de EMPRESA DEMO",
    "texto": "Abrir la tarea IL de EMPRESA DEMO.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF05-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Cambiar el Avance a An\xe1lisis",
    "texto": "Cambiar el Avance a An\xe1lisis.",
    "a": [
     [
      "pick",
      1
     ]
    ]
   },
   {
    "cap": "cF05-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: El sistema rechaza el cambio con el motivo de la compuerta (RN-PT-40 / C-ARR), la tarjeta no se mueve y queda en la bit\xe1cora. Resultado obtenido: Columna Insumos del cliente \xb7 Intento bloqueado de mover T-PT-0002 a An\xe1lisis: El cliente no ha enviado F1, F3, F4 (RN-PT-40).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cF06",
  "tipo": "caso",
  "grupo": "Programador y tablero",
  "titulo": "F06 \xb7 Dise\xf1ador de flujos: la compuerta C-ARR sale por Aprobado o Devuelto",
  "perfil": "firma",
  "resumen": "Se abre el flujo FLW-PT-IL en el dise\xf1ador BPMN del sistema (m\xf3dulo 000291) y se toca el nodo de la compuerta C-ARR.",
  "ficha": "Caso automatizado F06 \xb7 Programador y tablero \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "El panel Detalle de actividad muestra tipo Aprobaci\xf3n (gateway), cargo T-SOC y las dos reglas de salida: Aprobado hacia el an\xe1lisis y Devuelto hacia Solicitar insumos.",
  "verif": {
   "ok": true,
   "txt": "Nodo: Validar insumos (compuerta C-ARR) \xb7 salidas Aprobado / Devuelto",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cF06-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ir a Flujos del proceso",
    "texto": "Ir a Flujos del proceso.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF06-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir FLW-PT-IL en el dise\xf1ador",
    "texto": "Abrir FLW-PT-IL en el dise\xf1ador.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF06-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Tocar la compuerta C-ARR",
    "texto": "Tocar la compuerta C-ARR.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF06-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: El panel Detalle de actividad muestra tipo Aprobaci\xf3n (gateway), cargo T-SOC y las dos reglas de salida: Aprobado hacia el an\xe1lisis y Devuelto hacia Solicitar insumos. Resultado obtenido: Nodo: Validar insumos (compuerta C-ARR) \xb7 salidas Aprobado / Devuelto.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cF07",
  "tipo": "caso",
  "grupo": "Programador y tablero",
  "titulo": "F07 \xb7 Constructor de formularios: el F2 trae la regla de la tasa",
  "perfil": "firma",
  "resumen": "Se abre el F2 en el constructor de formularios del sistema (motor EAV, m\xf3dulo 000131) y se revisan las reglas del campo de la tasa del pr\xe9stamo.",
  "ficha": "Caso automatizado F07 \xb7 Programador y tablero \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "El campo es condicional (visible si hay pr\xe9stamos) y valida el rango de la tasa (RN-PT-51).",
  "verif": {
   "ok": true,
   "txt": "Tasa pactada: visible si hay pr\xe9stamos con vinculados \xb7 validaci\xf3n RN-PT-51 (alerta si es mayor que 100 o menor que 0,001)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cF07-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ir a Formularios",
    "texto": "Ir a Formularios.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF07-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir F2 en el constructor",
    "texto": "Abrir F2 en el constructor.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF07-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Seleccionar el campo Tasa pactada",
    "texto": "Seleccionar el campo Tasa pactada.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cF07-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ver la pesta\xf1a Reglas",
    "texto": "Ver la pesta\xf1a Reglas.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cF07-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: El campo es condicional (visible si hay pr\xe9stamos) y valida el rango de la tasa (RN-PT-51). Resultado obtenido: Tasa pactada: visible si hay pr\xe9stamos con vinculados \xb7 validaci\xf3n RN-PT-51 (alerta si es mayor que 100 o menor que 0,001).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cG01",
  "tipo": "caso",
  "grupo": "Calidad y emisi\xf3n",
  "titulo": "G01 \xb7 Hallazgo sin RI-nn no se guarda; con RI pone el sem\xe1foro en rojo",
  "perfil": "firma",
  "resumen": "La revisora de calidad registra un hallazgo A sobre INDUSTRIAS MUESTRA.",
  "ficha": "Caso automatizado G01 \xb7 Calidad y emisi\xf3n \xb7 empieza Carla (T-QA)",
  "esperado": "Sin RI-nn se rechaza (RN-PT-91); con RI-07 se guarda y el sem\xe1foro pasa a rojo (RN-PT-92).",
  "verif": {
   "ok": true,
   "txt": "Sem\xe1foro rojo \xb7 2 hallazgos",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cG01-01",
    "actor": "Carla (T-QA)",
    "titulo": "Abrir INDUSTRIAS MUESTRA",
    "texto": "Abrir INDUSTRIAS MUESTRA.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG01-02",
    "actor": "Carla (T-QA)",
    "titulo": "Nuevo hallazgo",
    "texto": "Nuevo hallazgo.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG01-03",
    "actor": "Carla (T-QA)",
    "titulo": "Escribir la descripci\xf3n sin RI y guardar: rechazado",
    "texto": "Escribir la descripci\xf3n sin RI y guardar: rechazado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG01-04",
    "actor": "Carla (T-QA)",
    "titulo": "Elegir el tipo AL-DI y la evidencia RI-07, y guardar",
    "texto": "Elegir el tipo AL-DI y la evidencia RI-07, y guardar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG01-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Sin RI-nn se rechaza (RN-PT-91); con RI-07 se guarda y el sem\xe1foro pasa a rojo (RN-PT-92). Resultado obtenido: Sem\xe1foro rojo \xb7 2 hallazgos.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cG02",
  "tipo": "caso",
  "grupo": "Calidad y emisi\xf3n",
  "titulo": "G02 \xb7 C-EMI: solo el socio aprueba y nunca con hallazgo A abierto",
  "perfil": "firma",
  "resumen": "SERVICIOS PRUEBA tiene un hallazgo A abierto. El documentador intenta aprobar; luego la socia.",
  "ficha": "Caso automatizado G02 \xb7 Calidad y emisi\xf3n \xb7 empieza Diego (T-DOC)",
  "esperado": "Documentador rechazado; socia bloqueada por el hallazgo; Diego corrige la DI y verifica (Candidato); Calidad cierra con evidencia; con el F-C3 guardado la socia aprueba.",
  "verif": {
   "ok": true,
   "txt": "Aprobado por: Sof\xeda Socia \xb7 etapa Aprobaci\xf3n (C-EMI)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cG02-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir SERVICIOS PRUEBA como documentador",
    "texto": "Abrir SERVICIOS PRUEBA como documentador.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG02-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Intentar aprobar la emisi\xf3n",
    "texto": "Intentar aprobar la emisi\xf3n.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG02-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Entrar como la socia e intentar aprobar",
    "texto": "Entrar como la socia e intentar aprobar.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG02-04",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "La socia intenta cerrar el hallazgo: solo Calidad",
    "texto": "La socia intenta cerrar el hallazgo: solo Calidad.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG02-05",
    "actor": "Diego (T-DOC)",
    "titulo": "Diego corrige la fila 2 de la matriz a CA",
    "texto": "Diego corrige la fila 2 de la matriz a CA.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG02-06",
    "actor": "Diego (T-DOC)",
    "titulo": "Verificaci\xf3n cruzada: documento en Candidato",
    "texto": "Verificaci\xf3n cruzada: documento en Candidato.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG02-07",
    "actor": "Carla (T-QA)",
    "titulo": "Carla (Calidad) cierra el hallazgo con evidencia",
    "texto": "Carla (Calidad) cierra el hallazgo con evidencia.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG02-08",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "La socia guarda el F-C3 (justificaci\xf3n y descarte)",
    "texto": "La socia guarda el F-C3 (justificaci\xf3n y descarte).",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG02-09",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Aprobar la emisi\xf3n",
    "texto": "Aprobar la emisi\xf3n.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG02-10",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Documentador rechazado; socia bloqueada por el hallazgo; Diego corrige la DI y verifica (Candidato); Calidad cierra con evidencia; con el F-C3 guardado la socia aprueba. Resultado obtenido: Aprobado por: Sof\xeda Socia \xb7 etapa Aprobaci\xf3n (C-EMI).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cG03",
  "tipo": "caso",
  "grupo": "Calidad y emisi\xf3n",
  "titulo": "G03 \xb7 Presentar ante la DIAN (simulado) y cargar acuses",
  "perfil": "firma",
  "resumen": "TECNOLOG\xcdA SIMULADA est\xe1 lista: la socia aprueba y presenta.",
  "ficha": "Caso automatizado G03 \xb7 Calidad y emisi\xf3n \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "DI, IL e IM Presentadas y CbC Notificada con acuse simulado; tareas en Presentado.",
  "verif": {
   "ok": true,
   "txt": "DI Presentada \xb7 Acuse DIAN 91175478 (simulado)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cG03-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir TECNOLOG\xcdA SIMULADA",
    "texto": "Abrir TECNOLOG\xcdA SIMULADA.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG03-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Aprobar la emisi\xf3n (C-EMI)",
    "texto": "Aprobar la emisi\xf3n (C-EMI).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG03-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Presentar (simulado)",
    "texto": "Presentar (simulado).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG03-04",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Ver los acuses en el panel lateral",
    "texto": "Ver los acuses en el panel lateral.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG03-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: DI, IL e IM Presentadas y CbC Notificada con acuse simulado; tareas en Presentado. Resultado obtenido: DI Presentada \xb7 Acuse DIAN 91175478 (simulado).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cG04",
  "tipo": "caso",
  "grupo": "Calidad y emisi\xf3n",
  "titulo": "G04 \xb7 Presentaci\xf3n extempor\xe1nea y exposici\xf3n a sanci\xf3n",
  "perfil": "firma",
  "resumen": "El reloj llega al 25/09/2026 y COMERCIAL EJEMPLO (vence 10/09) se presenta tarde.",
  "ficha": "Caso automatizado G04 \xb7 Calidad y emisi\xf3n \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "La bit\xe1cora marca EXTEMPOR\xc1NEA y la calculadora B1 muestra la exposici\xf3n con su tope y fuente.",
  "verif": {
   "ok": true,
   "txt": "Exposici\xf3n $ 1.505.000 (sin tope)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cG04-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir COMERCIAL EJEMPLO (vencido)",
    "texto": "Abrir COMERCIAL EJEMPLO (vencido).",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG04-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Aprobar y presentar tarde (simulado)",
    "texto": "Aprobar y presentar tarde (simulado).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG04-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Ir a Sanciones: B1 con 15 d\xedas de retraso",
    "texto": "Ir a Sanciones: B1 con 15 d\xedas de retraso.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG04-04",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Activar la reducci\xf3n del 50 %",
    "texto": "Activar la reducci\xf3n del 50 %.",
    "a": [
     [
      "check",
      1
     ]
    ]
   },
   {
    "cap": "cG04-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: La bit\xe1cora marca EXTEMPOR\xc1NEA y la calculadora B1 muestra la exposici\xf3n con su tope y fuente. Resultado obtenido: Exposici\xf3n $ 1.505.000 (sin tope).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cH01",
  "tipo": "caso",
  "grupo": "Roles y portal",
  "titulo": "H01 \xb7 El cliente solo ve lo suyo y no ve borradores ni compuertas",
  "perfil": "cliente",
  "resumen": "Mario (cliente de EMPRESA DEMO) entra: portal con su encargo; la ficha muestra solo Resumen, Formularios y Flujos.",
  "ficha": "Caso automatizado H01 \xb7 Roles y portal \xb7 empieza Mario (C-ADM)",
  "esperado": "1 encargo visible, 3 pesta\xf1as, sin compuertas; no puede crear encargos (RN-PT-95).",
  "verif": {
   "ok": true,
   "txt": "1 encargo \xb7 3 pesta\xf1as \xb7 0 compuertas visibles",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cH01-01",
    "actor": "Mario (C-ADM)",
    "titulo": "Portal del cliente",
    "texto": "Portal del cliente.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH01-02",
    "actor": "Mario (C-ADM)",
    "titulo": "Abrir el encargo",
    "texto": "Abrir el encargo.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cH01-03",
    "actor": "Mario (C-ADM)",
    "titulo": "Ver pesta\xf1as disponibles",
    "texto": "Ver pesta\xf1as disponibles.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH01-04",
    "actor": "Mario (C-ADM)",
    "titulo": "Intentar crear un encargo",
    "texto": "Intentar crear un encargo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH01-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: 1 encargo visible, 3 pesta\xf1as, sin compuertas; no puede crear encargos (RN-PT-95). Resultado obtenido: 1 encargo \xb7 3 pesta\xf1as \xb7 0 compuertas visibles.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cH02",
  "tipo": "caso",
  "grupo": "Roles y portal",
  "titulo": "H02 \xb7 KPIs y sem\xe1foro de la cartera",
  "perfil": "firma",
  "resumen": "La socia revisa la cartera: clic en el KPI \"Sem\xe1foro rojo\".",
  "ficha": "Caso automatizado H02 \xb7 Roles y portal \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Solo queda SERVICIOS PRUEBA (hallazgo A abierto).",
  "verif": {
   "ok": true,
   "txt": "ENC-25-004 SERVICIOS PRUEBA LTDA",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cH02-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Ver los KPIs de la cartera",
    "texto": "Ver los KPIs de la cartera.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH02-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Clic en Sem\xe1foro rojo",
    "texto": "Clic en Sem\xe1foro rojo.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cH02-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir el encargo en rojo",
    "texto": "Abrir el encargo en rojo.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cH02-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Solo queda SERVICIOS PRUEBA (hallazgo A abierto). Resultado obtenido: ENC-25-004 SERVICIOS PRUEBA LTDA.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cA06",
  "tipo": "caso",
  "grupo": "Alta y configuraci\xf3n",
  "titulo": "A06 \xb7 El encargo nuevo nace en Borrador con su \xe1rbol de secciones e insumos",
  "perfil": "firma",
  "resumen": "El gerente crea un encargo con el asistente (como en A01) y abre la pesta\xf1a Documento.",
  "ficha": "Caso automatizado A06 \xb7 Alta y configuraci\xf3n \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Encargo en Borrador, sin flujos disparados, con el \xe1rbol de la biblioteca vigente (provisional) y la lista de insumos que pide.",
  "verif": {
   "ok": true,
   "txt": "ENC-25-011 en Borrador \xb7 11 secciones Pendientes \xb7 0 tareas",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cA06-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir el encargo reci\xe9n creado",
    "texto": "Abrir el encargo reci\xe9n creado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA06-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ir a Documento: \xe1rbol provisional y secciones Pendientes",
    "texto": "Ir a Documento: \xe1rbol provisional y secciones Pendientes.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA06-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ver los insumos que pide el \xe1rbol",
    "texto": "Ver los insumos que pide el \xe1rbol.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA06-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Encargo en Borrador, sin flujos disparados, con el \xe1rbol de la biblioteca vigente (provisional) y la lista de insumos que pide. Resultado obtenido: ENC-25-011 en Borrador \xb7 11 secciones Pendientes \xb7 0 tareas.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cA07",
  "tipo": "caso",
  "grupo": "Alta y configuraci\xf3n",
  "titulo": "A07 \xb7 La socia activa el encargo: aviso sin cifras y tarjetas en el tablero",
  "perfil": "firma",
  "resumen": "El gerente cre\xf3 el encargo en Borrador; la socia lo revisa y lo activa.",
  "ficha": "Caso automatizado A07 \xb7 Alta y configuraci\xf3n \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Biblioteca anclada (RN-PT-04), aviso al cliente sin cifras ni vinculados (RN-PT-96) y los flujos vencidos en el tablero.",
  "verif": {
   "ok": true,
   "txt": "Biblioteca v3 \xb7 3 tarjeta(s) \xb7 aviso sin cifras: true",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cA07-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir el encargo en Borrador",
    "texto": "Abrir el encargo en Borrador.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA07-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Activar: ver el aviso que recibe el cliente",
    "texto": "Activar: ver el aviso que recibe el cliente.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA07-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Confirmar la activaci\xf3n",
    "texto": "Confirmar la activaci\xf3n.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA07-04",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Ver las tarjetas en el tablero",
    "texto": "Ver las tarjetas en el tablero.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA07-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Biblioteca anclada (RN-PT-04), aviso al cliente sin cifras ni vinculados (RN-PT-96) y los flujos vencidos en el tablero. Resultado obtenido: Biblioteca v3 \xb7 3 tarjeta(s) \xb7 aviso sin cifras: true.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cA08",
  "tipo": "caso",
  "grupo": "Alta y configuraci\xf3n",
  "titulo": "A08 \xb7 Biblioteca v4: el subt\xedtulo nuevo solo llega a los encargos nuevos",
  "perfil": "firma",
  "resumen": "Laura (metodolog\xeda) agrega el subt\xedtulo 2.9 Reestructuraciones. Despu\xe9s el gerente crea un encargo.",
  "ficha": "Caso automatizado A08 \xb7 Alta y configuraci\xf3n \xb7 empieza Laura (T-MET)",
  "esperado": "Los encargos activos siguen con la v3 (sin 2.9); el encargo nuevo trae el 2.9 (RN-PT-04).",
  "verif": {
   "ok": true,
   "txt": "Biblioteca v4 \xb7 activo con 2.9: false \xb7 nuevo con 2.9: true",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cA08-01",
    "actor": "Laura (T-MET)",
    "titulo": "Ir a la Biblioteca",
    "texto": "Ir a la Biblioteca.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA08-02",
    "actor": "Laura (T-MET)",
    "titulo": "Nuevo subt\xedtulo 2.9",
    "texto": "Nuevo subt\xedtulo 2.9.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA08-03",
    "actor": "Laura (T-MET)",
    "titulo": "Publicar la v4",
    "texto": "Publicar la v4.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA08-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "INDUSTRIAS MUESTRA (anclado a v3) no cambia",
    "texto": "INDUSTRIAS MUESTRA (anclado a v3) no cambia.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA08-05",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "El gerente crea un encargo nuevo y abre su \xe1rbol",
    "texto": "El gerente crea un encargo nuevo y abre su \xe1rbol.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA08-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Los encargos activos siguen con la v3 (sin 2.9); el encargo nuevo trae el 2.9 (RN-PT-04). Resultado obtenido: Biblioteca v4 \xb7 activo con 2.9: false \xb7 nuevo con 2.9: true.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cA09",
  "tipo": "caso",
  "grupo": "Alta y configuraci\xf3n",
  "titulo": "A09 \xb7 Festivos, JNC y tarifas de sanci\xf3n por a\xf1o (E1)",
  "perfil": "firma",
  "resumen": "Laura (metodolog\xeda) prepara el AG 2026 en Borrador: agrega un festivo de septiembre de 2027 (simulado), una jurisdicci\xf3n a la lista JNC y ajusta una tarifa de sanci\xf3n. El sistema rechaza lo que no cuadra y solo la socia aprueba.",
  "ficha": "Caso automatizado A09 \xb7 Alta y configuraci\xf3n \xb7 empieza Laura (T-MET)",
  "esperado": "Festivo de otro a\xf1o, festivo en fin de semana y JNC repetida se rechazan; metodolog\xeda no aprueba; la socia aprueba y el AG 2026 usa el festivo (el vencimiento se corre un d\xeda h\xe1bil), la JNC nueva y la tarifa nueva; el AG 2025 aprobado no cambia.",
  "verif": {
   "ok": true,
   "txt": "AG 2026 Aprobado por Sof\xeda Socia \xb7 3 cambios \xb7 vencimiento d\xedgito 1: 09/09/2027 -> 10/09/2027 \xb7 JNC nueva solo en 2026: true \xb7 tarifa B1/mes 0,12 %",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cA09-01",
    "actor": "Laura (T-MET)",
    "titulo": "Ir a Par\xe1metros del a\xf1o: AG 2026 en Borrador",
    "texto": "Ir a Par\xe1metros del a\xf1o: AG 2026 en Borrador.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA09-02",
    "actor": "Laura (T-MET)",
    "titulo": "Agregar un festivo de 2026 al AG 2026: rechazado (sus festivos son de 2027)",
    "texto": "Agregar un festivo de 2026 al AG 2026: rechazado (sus festivos son de 2027).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA09-03",
    "actor": "Laura (T-MET)",
    "titulo": "Agregar el s\xe1bado 04/09/2027: rechazado (fin de semana)",
    "texto": "Agregar el s\xe1bado 04/09/2027: rechazado (fin de semana).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA09-04",
    "actor": "Laura (T-MET)",
    "titulo": "Agregar el mi\xe9rcoles 01/09/2027 como festivo (simulado)",
    "texto": "Agregar el mi\xe9rcoles 01/09/2027 como festivo (simulado).",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA09-05",
    "actor": "Laura (T-MET)",
    "titulo": "Agregar \xabJurisdicci\xf3n Demo\xbb a la lista JNC",
    "texto": "Agregar \xabJurisdicci\xf3n Demo\xbb a la lista JNC.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA09-06",
    "actor": "Laura (T-MET)",
    "titulo": "Agregarla otra vez: rechazado (ya est\xe1)",
    "texto": "Agregarla otra vez: rechazado (ya est\xe1).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA09-07",
    "actor": "Laura (T-MET)",
    "titulo": "Ajustar la tarifa B1 por mes de 0,1 % a 0,12 % (simulado)",
    "texto": "Ajustar la tarifa B1 por mes de 0,1 % a 0,12 % (simulado).",
    "a": [
     [
      "fill",
      1
     ]
    ]
   },
   {
    "cap": "cA09-08",
    "actor": "Laura (T-MET)",
    "titulo": "Intentar aprobar como metodolog\xeda: bloqueado (segregaci\xf3n)",
    "texto": "Intentar aprobar como metodolog\xeda: bloqueado (segregaci\xf3n).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA09-09",
    "actor": "Laura (T-MET)",
    "titulo": "Entrar como la socia y revisar los cambios del borrador",
    "texto": "Entrar como la socia y revisar los cambios del borrador.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cA09-10",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Aprobar los par\xe1metros del AG 2026",
    "texto": "Aprobar los par\xe1metros del AG 2026.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cA09-11",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Festivo de otro a\xf1o, festivo en fin de semana y JNC repetida se rechazan; metodolog\xeda no aprueba; la socia aprueba y el AG 2026 usa el festivo (el vencimiento se corre un d\xeda h\xe1bil), la JNC nueva y la tarifa nueva; el AG 2025 aprobado no cambia. Resultado obtenido: AG 2026 Aprobado por Sof\xeda Socia \xb7 3 cambios \xb7 vencimiento d\xedgito 1: 09/09/2027 -> 10/09/2027 \xb7 JNC nueva solo en 2026: true \xb7 tarifa B1/mes 0,12 %.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cC06",
  "tipo": "caso",
  "grupo": "Formularios del cliente",
  "titulo": "C06 \xb7 Brecha declarada: el documento no existe y se dice por qu\xe9",
  "perfil": "cliente",
  "resumen": "El F2 fue devuelto y no hay contratos escritos con el vinculado. Mario declara la brecha con su motivo.",
  "ficha": "Caso automatizado C06 \xb7 Formularios del cliente \xb7 empieza Mario (C-ADM)",
  "esperado": "El campo queda como Brecha declarada, cuenta para enviar y la socia la ve al aprobar C-ARR.",
  "verif": {
   "ok": true,
   "txt": "F2 Enviado \xb7 brecha: La compa\xf1\xeda no tiene contratos escritos con este vinculado",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cC06-01",
    "actor": "Mario (C-ADM)",
    "titulo": "Abrir el F2 devuelto",
    "texto": "Abrir el F2 devuelto.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC06-02",
    "actor": "Mario (C-ADM)",
    "titulo": "No existe: declarar brecha en Contratos",
    "texto": "No existe: declarar brecha en Contratos.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC06-03",
    "actor": "Mario (C-ADM)",
    "titulo": "Escribir el motivo",
    "texto": "Escribir el motivo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC06-04",
    "actor": "Mario (C-ADM)",
    "titulo": "Enviar con la declaraci\xf3n de veracidad",
    "texto": "Enviar con la declaraci\xf3n de veracidad.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC06-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: El campo queda como Brecha declarada, cuenta para enviar y la socia la ve al aprobar C-ARR. Resultado obtenido: F2 Enviado \xb7 brecha: La compa\xf1\xeda no tiene contratos escritos con este vinculado.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cC07",
  "tipo": "caso",
  "grupo": "Formularios del cliente",
  "titulo": "C07 \xb7 Observaci\xf3n por campo: abierta, respondida y cerrada",
  "perfil": "firma",
  "resumen": "El gerente observa el campo Contratos del F2; Mario responde y reenv\xeda; el gerente cierra y acepta.",
  "ficha": "Caso automatizado C07 \xb7 Formularios del cliente \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "La observaci\xf3n pasa Abierta, Respondida y Cerrada; el F2 queda Aceptado solo despu\xe9s de cerrarla.",
  "verif": {
   "ok": true,
   "txt": "Antes de cerrar: Enviado \xb7 ahora Aceptado \xb7 observaci\xf3n Cerrada",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cC07-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir EMPRESA DEMO \xb7 F2 enviado",
    "texto": "Abrir EMPRESA DEMO \xb7 F2 enviado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC07-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Observar el campo Contratos",
    "texto": "Observar el campo Contratos.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC07-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Devolver: viaja la observaci\xf3n del campo",
    "texto": "Devolver: viaja la observaci\xf3n del campo.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC07-04",
    "actor": "Mario (C-ADM)",
    "titulo": "Mario responde en su portal",
    "texto": "Mario responde en su portal.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC07-05",
    "actor": "Mario (C-ADM)",
    "titulo": "Mario reenv\xeda con veracidad",
    "texto": "Mario reenv\xeda con veracidad.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC07-06",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "El gerente intenta aceptar con la observaci\xf3n sin cerrar: bloqueado",
    "texto": "El gerente intenta aceptar con la observaci\xf3n sin cerrar: bloqueado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC07-07",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Cerrar la observaci\xf3n y aceptar",
    "texto": "Cerrar la observaci\xf3n y aceptar.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC07-08",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: La observaci\xf3n pasa Abierta, Respondida y Cerrada; el F2 queda Aceptado solo despu\xe9s de cerrarla. Resultado obtenido: Antes de cerrar: Enviado \xb7 ahora Aceptado \xb7 observaci\xf3n Cerrada.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cC08",
  "tipo": "caso",
  "grupo": "Formularios del cliente",
  "titulo": "C08 \xb7 F2 por plantilla Excel: resumen de lo le\xeddo antes de confirmar",
  "perfil": "cliente",
  "resumen": "Mario descarga la plantilla del F2, la diligencia fuera de l\xednea y la carga.",
  "ficha": "Caso automatizado C08 \xb7 Formularios del cliente \xb7 empieza Mario (C-ADM)",
  "esperado": "Antes de guardar ve vinculados, operaciones, totales y alertas; al confirmar queda en el expediente con RI-nn.",
  "verif": {
   "ok": true,
   "txt": "plantilla-F2-ENC-25-001-diligenciada.xlsx \xb7 RI-03 \xb7 4 vinculados",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cC08-01",
    "actor": "Mario (C-ADM)",
    "titulo": "Abrir el F2",
    "texto": "Abrir el F2.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC08-02",
    "actor": "Mario (C-ADM)",
    "titulo": "Descargar la plantilla",
    "texto": "Descargar la plantilla.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC08-03",
    "actor": "Mario (C-ADM)",
    "titulo": "Cargar la plantilla diligenciada: resumen",
    "texto": "Cargar la plantilla diligenciada: resumen.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC08-04",
    "actor": "Mario (C-ADM)",
    "titulo": "Confirmar la carga",
    "texto": "Confirmar la carga.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC08-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Antes de guardar ve vinculados, operaciones, totales y alertas; al confirmar queda en el expediente con RI-nn. Resultado obtenido: plantilla-F2-ENC-25-001-diligenciada.xlsx \xb7 RI-03 \xb7 4 vinculados.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cC09",
  "tipo": "caso",
  "grupo": "Formularios del cliente",
  "titulo": "C09 \xb7 EEFF de 60 MB y anexos con hoja de otro cliente: RI-nn, SHA-256 y alerta",
  "perfil": "cliente",
  "resumen": "Mario carga los estados financieros (60 MB) y un Excel de anexos que trae una hoja de otra empresa y v\xednculos externos.",
  "ficha": "Caso automatizado C09 \xb7 Formularios del cliente \xb7 empieza Mario (C-ADM)",
  "esperado": "Cada archivo recibe RI-nn y huella; el Excel muestra las alertas RN-PT-44.",
  "verif": {
   "ok": true,
   "txt": "RI-03 60 MB \xb7 RI-04 con 2 alertas",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cC09-01",
    "actor": "Mario (C-ADM)",
    "titulo": "Abrir el F3",
    "texto": "Abrir el F3.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC09-02",
    "actor": "Mario (C-ADM)",
    "titulo": "Adjuntar los estados financieros (60 MB)",
    "texto": "Adjuntar los estados financieros (60 MB).",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC09-03",
    "actor": "Mario (C-ADM)",
    "titulo": "Adjuntar los anexos en Excel",
    "texto": "Adjuntar los anexos en Excel.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC09-04",
    "actor": "Mario (C-ADM)",
    "titulo": "Ver las alertas y el expediente",
    "texto": "Ver las alertas y el expediente.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC09-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Cada archivo recibe RI-nn y huella; el Excel muestra las alertas RN-PT-44. Resultado obtenido: RI-03 60 MB \xb7 RI-04 con 2 alertas.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cC10",
  "tipo": "caso",
  "grupo": "Formularios del cliente",
  "titulo": "C10 \xb7 C-ARR: la socia no aprueba con un F4 vac\xedo; con todo aceptado s\xed",
  "perfil": "firma",
  "resumen": "EMPRESA DEMO tiene F1 a F3 aceptados y un F4 que lleg\xf3 vac\xedo.",
  "ficha": "Caso automatizado C10 \xb7 Formularios del cliente \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Bloqueada (RN-PT-40); el gerente no puede aceptar un F4 vac\xedo; tras completarlo, la socia aprueba y el encargo pasa a An\xe1lisis.",
  "verif": {
   "ok": true,
   "txt": "Primer intento: nadie \xb7 C-ARR por Sof\xeda Socia \xb7 etapa An\xe1lisis",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cC10-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir EMPRESA DEMO e intentar aprobar C-ARR: bloqueada",
    "texto": "Abrir EMPRESA DEMO e intentar aprobar C-ARR: bloqueada.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC10-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "El gerente intenta aceptar el F4 vac\xedo: bloqueado",
    "texto": "El gerente intenta aceptar el F4 vac\xedo: bloqueado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC10-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Lo devuelve al cliente",
    "texto": "Lo devuelve al cliente.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC10-04",
    "actor": "Mario (C-ADM)",
    "titulo": "Mario lo completa y lo env\xeda",
    "texto": "Mario lo completa y lo env\xeda.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC10-05",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "El gerente acepta el F4",
    "texto": "El gerente acepta el F4.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cC10-06",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "La socia aprueba C-ARR",
    "texto": "La socia aprueba C-ARR.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cC10-07",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Bloqueada (RN-PT-40); el gerente no puede aceptar un F4 vac\xedo; tras completarlo, la socia aprueba y el encargo pasa a An\xe1lisis. Resultado obtenido: Primer intento: nadie \xb7 C-ARR por Sof\xeda Socia \xb7 etapa An\xe1lisis.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cD03",
  "tipo": "caso",
  "grupo": "Matriz de operaciones",
  "titulo": "D03 \xb7 Validaciones V1 a V3 con la celda exacta",
  "perfil": "firma",
  "resumen": "La matriz de EMPRESA DEMO trae un monto en cero y el F2 declara 3 vinculados cuando la matriz tiene 4.",
  "ficha": "Caso automatizado D03 \xb7 Matriz de operaciones \xb7 empieza Diego (T-DOC)",
  "esperado": "V1 se\xf1ala la Hoja Operaciones, celda D3, con bot\xf3n Ir; V3 compara el F2 con la matriz.",
  "verif": {
   "ok": true,
   "txt": "V1 D3 \xb7 RN-PT-31 C4 \xb7 V2 Total egresos \xb7 V3 F2 n\xfamero de vinculados",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cD03-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir EMPRESA DEMO \xb7 Matriz",
    "texto": "Abrir EMPRESA DEMO \xb7 Matriz.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cD03-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Ir a la celda D3",
    "texto": "Ir a la celda D3.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cD03-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: V1 se\xf1ala la Hoja Operaciones, celda D3, con bot\xf3n Ir; V3 compara el F2 con la matriz. Resultado obtenido: V1 D3 \xb7 RN-PT-31 C4 \xb7 V2 Total egresos \xb7 V3 F2 n\xfamero de vinculados.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cD04",
  "tipo": "caso",
  "grupo": "Matriz de operaciones",
  "titulo": "D04 \xb7 Paquete 1125: totales de las casillas 27 a 33 y XML de ejemplo",
  "perfil": "firma",
  "resumen": "Se genera el paquete de INDUSTRIAS MUESTRA y se abre el XML ilustrativo.",
  "ficha": "Caso automatizado D04 \xb7 Matriz de operaciones \xb7 empieza Diego (T-DOC)",
  "esperado": "Totales 27 a 33 cuadrados (R1125-14); XML con el nombre Dmuisca, marcado SIMULACI\xd3N y \"no se presenta\".",
  "verif": {
   "ok": true,
   "txt": "Dmuisca_010112513202600000001.xml \xb7 casilla 27 = 3 \xb7 casilla 29 = $ 6.300.000.000",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cD04-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir INDUSTRIAS MUESTRA \xb7 Matriz",
    "texto": "Abrir INDUSTRIAS MUESTRA \xb7 Matriz.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cD04-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Generar el paquete 1125 (simulado)",
    "texto": "Generar el paquete 1125 (simulado).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cD04-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir el XML de ejemplo",
    "texto": "Abrir el XML de ejemplo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cD04-04",
    "actor": "Diego (T-DOC)",
    "titulo": "Descargar (simulado)",
    "texto": "Descargar (simulado).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cD04-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Totales 27 a 33 cuadrados (R1125-14); XML con el nombre Dmuisca, marcado SIMULACI\xd3N y \"no se presenta\". Resultado obtenido: Dmuisca_010112513202600000001.xml \xb7 casilla 27 = 3 \xb7 casilla 29 = $ 6.300.000.000.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cE04",
  "tipo": "caso",
  "grupo": "An\xe1lisis econ\xf3mico",
  "titulo": "E04 \xb7 F-C3 sin justificaci\xf3n o sin descarte no se guarda",
  "perfil": "firma",
  "resumen": "Diego intenta guardar el F-C3 de INDUSTRIAS MUESTRA vac\xedo y luego sin descartar los otros m\xe9todos.",
  "ficha": "Caso automatizado E04 \xb7 An\xe1lisis econ\xf3mico \xb7 empieza Diego (T-DOC)",
  "esperado": "Dos bloqueos (RN-PT-61); con los motivos tipo revisados se guarda y C-EXT pasa a verde.",
  "verif": {
   "ok": true,
   "txt": "Bloqueos previos: true \xb7 descartes PC,PR,CA,PU \xb7 C-EXT verde",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cE04-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir el an\xe1lisis",
    "texto": "Abrir el an\xe1lisis.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cE04-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Guardar vac\xedo: bloqueado",
    "texto": "Guardar vac\xedo: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cE04-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Escribir la justificaci\xf3n y guardar sin descarte: bloqueado",
    "texto": "Escribir la justificaci\xf3n y guardar sin descarte: bloqueado.",
    "a": [
     [
      "fill",
      1
     ]
    ]
   },
   {
    "cap": "cE04-04",
    "actor": "Diego (T-DOC)",
    "titulo": "Cargar los motivos tipo de la biblioteca",
    "texto": "Cargar los motivos tipo de la biblioteca.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cE04-05",
    "actor": "Diego (T-DOC)",
    "titulo": "Guardar el F-C3",
    "texto": "Guardar el F-C3.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cE04-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Dos bloqueos (RN-PT-61); con los motivos tipo revisados se guarda y C-EXT pasa a verde. Resultado obtenido: Bloqueos previos: true \xb7 descartes PC,PR,CA,PU \xb7 C-EXT verde.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cE05",
  "tipo": "caso",
  "grupo": "An\xe1lisis econ\xf3mico",
  "titulo": "E05 \xb7 El ajuste va a la casilla 86 del formato 1125",
  "perfil": "firma",
  "resumen": "EMPRESA DEMO queda fuera del rango (3,00 %).",
  "ficha": "Caso automatizado E05 \xb7 An\xe1lisis econ\xf3mico \xb7 empieza Diego (T-DOC)",
  "esperado": "El c\xe1lculo del ajuste dice que el valor va a la casilla 86 (R1125-10).",
  "verif": {
   "ok": true,
   "txt": "Este ajuste va a la casilla 86 del formato 1125 (atributo ajuste; regla R1125-10)\nCasilla 86",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cE05-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir el an\xe1lisis econ\xf3mico",
    "texto": "Abrir el an\xe1lisis econ\xf3mico.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cE05-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Ver la casilla 86",
    "texto": "Ver la casilla 86.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cE05-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: El c\xe1lculo del ajuste dice que el valor va a la casilla 86 (R1125-10). Resultado obtenido: Este ajuste va a la casilla 86 del formato 1125 (atributo ajuste; regla R1125-10)\nCasilla 86.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cE06",
  "tipo": "caso",
  "grupo": "An\xe1lisis econ\xf3mico",
  "titulo": "E06 \xb7 Cambia el rango: el 3.10, el 4, el resumen y el paquete DI quedan Desactualizados",
  "perfil": "firma",
  "resumen": "SERVICIOS PRUEBA tiene el documento aprobado y el paquete generado. Diego rechaza un comparable.",
  "ficha": "Caso automatizado E06 \xb7 An\xe1lisis econ\xf3mico \xb7 empieza Diego (T-DOC)",
  "esperado": "RN-PT-81: las secciones que usan el rango y el paquete DI pasan a Desactualizado.",
  "verif": {
   "ok": true,
   "txt": "RE, 3.10, 4: Desactualizado, Desactualizado, Desactualizado \xb7 paquete Desactualizado",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cE06-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Generar el paquete 1125",
    "texto": "Generar el paquete 1125.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cE06-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Rechazar Comparable Diez Inc. con motivo",
    "texto": "Rechazar Comparable Diez Inc. con motivo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cE06-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Ver el \xe1rbol del documento",
    "texto": "Ver el \xe1rbol del documento.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cE06-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: RN-PT-81: las secciones que usan el rango y el paquete DI pasan a Desactualizado. Resultado obtenido: RE, 3.10, 4: Desactualizado, Desactualizado, Desactualizado \xb7 paquete Desactualizado.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cG05",
  "tipo": "caso",
  "grupo": "Documento",
  "titulo": "G05 \xb7 Panel de la secci\xf3n y borrador IA con una cifra sin fuente marcada",
  "perfil": "firma",
  "resumen": "Diego trabaja INDUSTRIAS MUESTRA: el resumen ejecutivo no se redacta sin F-C3; el 2.2 sale con una marca [[validaci\xf3n]].",
  "ficha": "Caso automatizado G05 \xb7 Documento \xb7 empieza Diego (T-DOC)",
  "esperado": "RN-PT-85 bloquea sin insumo; RN-PT-82 bloquea aprobar con marca; con la fuente se aprueba y el avance sube por peso.",
  "verif": {
   "ok": true,
   "txt": "RE sin F-C3: Pendiente \xb7 2.2 Aprobado \xb7 avance 8 %",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cG05-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir Documento: el panel muestra protocolo, insumos, plantilla y normas",
    "texto": "Abrir Documento: el panel muestra protocolo, insumos, plantilla y normas.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG05-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Redactar el resumen ejecutivo sin F-C3: bloqueado",
    "texto": "Redactar el resumen ejecutivo sin F-C3: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG05-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Guardar el F-C3",
    "texto": "Guardar el F-C3.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG05-04",
    "actor": "Diego (T-DOC)",
    "titulo": "Elegir el 2.2 y redactarlo (IA simulada)",
    "texto": "Elegir el 2.2 y redactarlo (IA simulada).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG05-05",
    "actor": "Diego (T-DOC)",
    "titulo": "Aceptar el borrador e intentar aprobar: la marca lo impide",
    "texto": "Aceptar el borrador e intentar aprobar: la marca lo impide.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG05-06",
    "actor": "Diego (T-DOC)",
    "titulo": "Validar la cifra con su fuente",
    "texto": "Validar la cifra con su fuente.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG05-07",
    "actor": "Diego (T-DOC)",
    "titulo": "Aprobar la secci\xf3n",
    "texto": "Aprobar la secci\xf3n.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG05-08",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: RN-PT-85 bloquea sin insumo; RN-PT-82 bloquea aprobar con marca; con la fuente se aprueba y el avance sube por peso. Resultado obtenido: RE sin F-C3: Pendiente \xb7 2.2 Aprobado \xb7 avance 8 %.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cG06",
  "tipo": "caso",
  "grupo": "Documento",
  "titulo": "G06 \xb7 Verificaci\xf3n cruzada: el cotejo AL-DI encuentra otro m\xe9todo en la DI",
  "perfil": "firma",
  "resumen": "INDUSTRIAS MUESTRA tiene el documento aprobado con TU. En la matriz de la DI alguien dej\xf3 CA en la fila 2.",
  "ficha": "Caso automatizado G06 \xb7 Documento \xb7 empieza Diego (T-DOC)",
  "esperado": "RN-PT-87: reporte de cotejo en el expediente, hallazgo A autom\xe1tico, sem\xe1foro rojo y el documento no pasa a Candidato.",
  "verif": {
   "ok": true,
   "txt": "Cotejo AL-DI autom\xe1tico: fila 2 m\xe9todo: la DI dice CA y el informe TU (RI-08) \xb7 Listo para verificar",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cG06-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Matriz: la fila 2 cambia a CA",
    "texto": "Matriz: la fila 2 cambia a CA.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG06-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Documento: correr la verificaci\xf3n cruzada",
    "texto": "Documento: correr la verificaci\xf3n cruzada.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG06-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Ver el hallazgo en el resumen",
    "texto": "Ver el hallazgo en el resumen.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG06-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: RN-PT-87: reporte de cotejo en el expediente, hallazgo A autom\xe1tico, sem\xe1foro rojo y el documento no pasa a Candidato. Resultado obtenido: Cotejo AL-DI autom\xe1tico: fila 2 m\xe9todo: la DI dice CA y el informe TU (RI-08) \xb7 Listo para verificar.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cG07",
  "tipo": "caso",
  "grupo": "Documento",
  "titulo": "G07 \xb7 Un residuo \"F3.1\" bloquea C-EMI hasta quitarlo",
  "perfil": "firma",
  "resumen": "Todo est\xe1 aprobado menos el 2.5. Su borrador trae \"(respuesta F3.1 del cuestionario)\".",
  "ficha": "Caso automatizado G07 \xb7 Documento \xb7 empieza Diego (T-DOC)",
  "esperado": "Aprobar el 2.5 sube el avance a 100 %; la verificaci\xf3n y C-EMI se bloquean por el residuo (RN-PT-88); quitado, el documento pasa a Candidato.",
  "verif": {
   "ok": true,
   "txt": "C-EMI dec\xeda: 1 residuo(s) en el documento (RN-PT-88) \xb7 ahora Candidato",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cG07-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Documento \xb7 2.5: redactar, aceptar y aprobar",
    "texto": "Documento \xb7 2.5: redactar, aceptar y aprobar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG07-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Verificaci\xf3n cruzada: residuo",
    "texto": "Verificaci\xf3n cruzada: residuo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG07-03",
    "actor": "Diego (T-DOC)",
    "titulo": "La socia intenta aprobar la emisi\xf3n: bloqueada",
    "texto": "La socia intenta aprobar la emisi\xf3n: bloqueada.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG07-04",
    "actor": "Diego (T-DOC)",
    "titulo": "Diego quita el residuo y verifica",
    "texto": "Diego quita el residuo y verifica.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG07-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Aprobar el 2.5 sube el avance a 100 %; la verificaci\xf3n y C-EMI se bloquean por el residuo (RN-PT-88); quitado, el documento pasa a Candidato. Resultado obtenido: C-EMI dec\xeda: 1 residuo(s) en el documento (RN-PT-88) \xb7 ahora Candidato.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cG08",
  "tipo": "caso",
  "grupo": "Calidad y emisi\xf3n",
  "titulo": "G08 \xb7 Solo Calidad cierra un hallazgo y con evidencia; sem\xe1foro A rojo, B amarillo, C verde",
  "perfil": "firma",
  "resumen": "INDUSTRIAS MUESTRA tiene un hallazgo B abierto (amarillo). El gerente intenta cerrarlo; luego Carla (Calidad).",
  "ficha": "Caso automatizado G08 \xb7 Calidad y emisi\xf3n \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Gerente rechazado; sin evidencia no cierra; con evidencia queda Cerrado y el sem\xe1foro pasa a verde; un hallazgo C no lo cambia.",
  "verif": {
   "ok": true,
   "txt": "Antes amarillo \xb7 cerrado por Carla Calidad \xb7 ahora verde",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cG08-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir INDUSTRIAS MUESTRA: sem\xe1foro amarillo",
    "texto": "Abrir INDUSTRIAS MUESTRA: sem\xe1foro amarillo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG08-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "El gerente intenta cerrar el hallazgo: rechazado",
    "texto": "El gerente intenta cerrar el hallazgo: rechazado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG08-03",
    "actor": "Carla (T-QA)",
    "titulo": "Carla abre el cierre y guarda sin evidencia: bloqueado",
    "texto": "Carla abre el cierre y guarda sin evidencia: bloqueado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG08-04",
    "actor": "Carla (T-QA)",
    "titulo": "Escribe la evidencia y cierra",
    "texto": "Escribe la evidencia y cierra.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG08-05",
    "actor": "Carla (T-QA)",
    "titulo": "Registra un hallazgo C de formato",
    "texto": "Registra un hallazgo C de formato.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG08-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Gerente rechazado; sin evidencia no cierra; con evidencia queda Cerrado y el sem\xe1foro pasa a verde; un hallazgo C no lo cambia. Resultado obtenido: Antes amarillo \xb7 cerrado por Carla Calidad \xb7 ahora verde.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cG09",
  "tipo": "caso",
  "grupo": "Calidad y emisi\xf3n",
  "titulo": "G09 \xb7 La socia aprueba C-EMI y el gerente publica una versi\xf3n inmutable",
  "perfil": "firma",
  "resumen": "TECNOLOG\xcdA SIMULADA tiene el documento en Candidato.",
  "ficha": "Caso automatizado G09 \xb7 Calidad y emisi\xf3n \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Versi\xf3n 1 publicada con SHA-256 por archivo; un segundo intento no la sobrescribe.",
  "verif": {
   "ok": true,
   "txt": "v1 \xb7 4 archivos \xb7 SHA-256 735d5162b044\u2026",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cG09-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Aprobar la emisi\xf3n",
    "texto": "Aprobar la emisi\xf3n.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG09-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "La socia intenta publicar: solo el gerente",
    "texto": "La socia intenta publicar: solo el gerente.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG09-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "El gerente publica",
    "texto": "El gerente publica.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG09-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Publicar otra vez: no se sobrescribe",
    "texto": "Publicar otra vez: no se sobrescribe.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG09-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Versi\xf3n 1 publicada con SHA-256 por archivo; un segundo intento no la sobrescribe. Resultado obtenido: v1 \xb7 4 archivos \xb7 SHA-256 735d5162b044\u2026.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cG10",
  "tipo": "caso",
  "grupo": "Calidad y emisi\xf3n",
  "titulo": "G10 \xb7 El mismo hallazgo en 3 encargos propone cambiar la plantilla",
  "perfil": "firma",
  "resumen": "Ya hay hallazgos AL-DI en SERVICIOS PRUEBA y FARMA DEMOSTRATIVA. Carla registra uno en INDUSTRIAS MUESTRA.",
  "ficha": "Caso automatizado G10 \xb7 Calidad y emisi\xf3n \xb7 empieza Carla (T-QA)",
  "esperado": "La Biblioteca alerta 3 encargos y propone el cambio; metodolog\xeda lo acepta y sube la versi\xf3n.",
  "verif": {
   "ok": true,
   "txt": "Biblioteca v4 \xb7 3 encargos",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cG10-01",
    "actor": "Carla (T-QA)",
    "titulo": "Registrar el hallazgo AL-DI",
    "texto": "Registrar el hallazgo AL-DI.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG10-02",
    "actor": "Carla (T-QA)",
    "titulo": "Ver la alerta en Biblioteca \xb7 Mejora continua",
    "texto": "Ver la alerta en Biblioteca \xb7 Mejora continua.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cG10-03",
    "actor": "Carla (T-QA)",
    "titulo": "Proponer el cambio en el 3.2",
    "texto": "Proponer el cambio en el 3.2.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG10-04",
    "actor": "Carla (T-QA)",
    "titulo": "Laura (metodolog\xeda) acepta la propuesta",
    "texto": "Laura (metodolog\xeda) acepta la propuesta.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cG10-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: La Biblioteca alerta 3 encargos y propone el cambio; metodolog\xeda lo acepta y sube la versi\xf3n. Resultado obtenido: Biblioteca v4 \xb7 3 encargos.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cH03",
  "tipo": "caso",
  "grupo": "Roles y portal",
  "titulo": "H03 \xb7 Primer ingreso: invitaci\xf3n de 72 h, MFA y autorizaci\xf3n de datos",
  "perfil": "cliente",
  "resumen": "Elena (COMERCIAL EJEMPLO) fue invitada el 14/07 y entra por primera vez.",
  "ficha": "Caso automatizado H03 \xb7 Roles y portal \xb7 empieza Elena (C-ADM)",
  "esperado": "C\xf3digo errado rechazado; con el correcto y la autorizaci\xf3n (Ley 1581 de 2012) ve \"Qu\xe9 me falta\".",
  "verif": {
   "ok": true,
   "txt": "Antes: Invitado \xb7 ahora Activo",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cH03-01",
    "actor": "Elena (C-ADM)",
    "titulo": "Pantalla de primer ingreso",
    "texto": "Pantalla de primer ingreso.",
    "a": [
     [
      "fill",
      1
     ]
    ]
   },
   {
    "cap": "cH03-02",
    "actor": "Elena (C-ADM)",
    "titulo": "C\xf3digo equivocado",
    "texto": "C\xf3digo equivocado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH03-03",
    "actor": "Elena (C-ADM)",
    "titulo": "C\xf3digo correcto (simulado)",
    "texto": "C\xf3digo correcto (simulado).",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cH03-04",
    "actor": "Elena (C-ADM)",
    "titulo": "Entrar sin autorizar: bloqueado",
    "texto": "Entrar sin autorizar: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cH03-05",
    "actor": "Elena (C-ADM)",
    "titulo": "Autorizar el tratamiento de datos y entrar",
    "texto": "Autorizar el tratamiento de datos y entrar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH03-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: C\xf3digo errado rechazado; con el correcto y la autorizaci\xf3n (Ley 1581 de 2012) ve \"Qu\xe9 me falta\". Resultado obtenido: Antes: Invitado \xb7 ahora Activo.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cH04",
  "tipo": "caso",
  "grupo": "Roles y portal",
  "titulo": "H04 \xb7 La invitaci\xf3n vence a las 72 horas",
  "perfil": "cliente",
  "resumen": "Elena no entr\xf3 a tiempo: el reloj va en el 20/07.",
  "ficha": "Caso automatizado H04 \xb7 Roles y portal \xb7 empieza Elena (C-ADM)",
  "esperado": "El portal muestra Invitaci\xf3n vencida; la firma ve el estado y puede reenviarla.",
  "verif": {
   "ok": true,
   "txt": "Invitaci\xf3n del 2026-07-20",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cH04-01",
    "actor": "Elena (C-ADM)",
    "titulo": "Pantalla de invitaci\xf3n vencida",
    "texto": "Pantalla de invitaci\xf3n vencida.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH04-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "La firma ve el acceso vencido y la reenv\xeda",
    "texto": "La firma ve el acceso vencido y la reenv\xeda.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH04-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: El portal muestra Invitaci\xf3n vencida; la firma ve el estado y puede reenviarla. Resultado obtenido: Invitaci\xf3n del 2026-07-20.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cH05",
  "tipo": "caso",
  "grupo": "Roles y portal",
  "titulo": "H05 \xb7 La administradora invita a su equipo por secciones; un externo sin fecha se rechaza",
  "perfil": "cliente",
  "resumen": "Mario invita a un asesor externo para el F2.",
  "ficha": "Caso automatizado H05 \xb7 Roles y portal \xb7 empieza Mario (C-ADM)",
  "esperado": "Sin fecha de vencimiento se rechaza (RN-PT-98); con fecha queda invitado con la secci\xf3n F2.",
  "verif": {
   "ok": true,
   "txt": "Tom\xe1s Tesorer\xeda \xb7 Invitado externo \xb7 F2 \xb7 hasta 2026-09-30",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cH05-01",
    "actor": "Mario (C-ADM)",
    "titulo": "Equipo de su empresa \xb7 Invitar",
    "texto": "Equipo de su empresa \xb7 Invitar.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cH05-02",
    "actor": "Mario (C-ADM)",
    "titulo": "Externo con la secci\xf3n F2 y sin fecha: rechazado",
    "texto": "Externo con la secci\xf3n F2 y sin fecha: rechazado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cH05-03",
    "actor": "Mario (C-ADM)",
    "titulo": "Poner vencimiento 30/09/2026 y enviar",
    "texto": "Poner vencimiento 30/09/2026 y enviar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH05-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Sin fecha de vencimiento se rechaza (RN-PT-98); con fecha queda invitado con la secci\xf3n F2. Resultado obtenido: Tom\xe1s Tesorer\xeda \xb7 Invitado externo \xb7 F2 \xb7 hasta 2026-09-30.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cH06",
  "tipo": "caso",
  "grupo": "Roles y portal",
  "titulo": "H06 \xb7 La colaboradora solo ve sus secciones y no abre archivos de otro cliente",
  "perfil": "cliente",
  "resumen": "Paula tiene asignados F2 y F3. Pega la URL de un archivo de COMERCIAL EJEMPLO.",
  "ficha": "Caso automatizado H06 \xb7 Roles y portal \xb7 empieza Paula (C-COL)",
  "esperado": "F1 y F4 aparecen como asignados a otro usuario; la URL ajena da 403 y queda en la bit\xe1cora de ese encargo.",
  "verif": {
   "ok": true,
   "txt": "Acceso denegado (403) a RI-02 para Paula Colaboradora (el archivo pertenece a otro cliente) desde IP 192.0.2.15 (simulada)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cH06-01",
    "actor": "Paula (C-COL)",
    "titulo": "Portal: F1 y F4 asignados a otro usuario",
    "texto": "Portal: F1 y F4 asignados a otro usuario.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH06-02",
    "actor": "Paula (C-COL)",
    "titulo": "Pegar la URL de un archivo de otro cliente",
    "texto": "Pegar la URL de un archivo de otro cliente.",
    "a": [
     [
      "fill",
      1
     ]
    ]
   },
   {
    "cap": "cH06-03",
    "actor": "Paula (C-COL)",
    "titulo": "Abrir: acceso denegado",
    "texto": "Abrir: acceso denegado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH06-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: F1 y F4 aparecen como asignados a otro usuario; la URL ajena da 403 y queda en la bit\xe1cora de ese encargo. Resultado obtenido: Acceso denegado (403) a RI-02 para Paula Colaboradora (el archivo pertenece a otro cliente) desde IP 192.0.2.15 (simulada).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cH07",
  "tipo": "caso",
  "grupo": "Roles y portal",
  "titulo": "H07 \xb7 Entregables: enlace de 15 minutos y descarga en la bit\xe1cora",
  "perfil": "cliente",
  "resumen": "TECNOLOG\xcdA SIMULADA ya tiene la versi\xf3n 1 publicada. Tatiana descarga el informe.",
  "ficha": "Caso automatizado H07 \xb7 Roles y portal \xb7 empieza Tatiana (C-ADM)",
  "esperado": "Cada descarga queda en la bit\xe1cora; a los 16 minutos el enlace venci\xf3 y hay que generar otro (RN-PT-97).",
  "verif": {
   "ok": true,
   "txt": "2 descargas y 1 intento con enlace vencido en la bit\xe1cora",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cH07-01",
    "actor": "Tatiana (C-ADM)",
    "titulo": "Abrir el encargo: Entregables",
    "texto": "Abrir el encargo: Entregables.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH07-02",
    "actor": "Tatiana (C-ADM)",
    "titulo": "Generar el enlace y descargar",
    "texto": "Generar el enlace y descargar.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cH07-03",
    "actor": "Tatiana (C-ADM)",
    "titulo": "Esperar 16 minutos y volver a descargar: vencido",
    "texto": "Esperar 16 minutos y volver a descargar: vencido.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cH07-04",
    "actor": "Tatiana (C-ADM)",
    "titulo": "Generar uno nuevo y descargar",
    "texto": "Generar uno nuevo y descargar.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cH07-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Cada descarga queda en la bit\xe1cora; a los 16 minutos el enlace venci\xf3 y hay que generar otro (RN-PT-97). Resultado obtenido: 2 descargas y 1 intento con enlace vencido en la bit\xe1cora.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cH08",
  "tipo": "caso",
  "grupo": "Roles y portal",
  "titulo": "H08 \xb7 El cliente ve el estado por obligaci\xf3n y carga los acuses",
  "perfil": "cliente",
  "resumen": "Con la emisi\xf3n aprobada, Tatiana carga los n\xfameros de acuse que le dio la DIAN.",
  "ficha": "Caso automatizado H08 \xb7 Roles y portal \xb7 empieza Tatiana (C-ADM)",
  "esperado": "Un n\xfamero corto se rechaza; con todos los acuses el encargo pasa a Presentado.",
  "verif": {
   "ok": true,
   "txt": "Primer intento: Pendiente \xb7 etapa Presentado \xb7 DI Acuse DIAN 91000001234 (cargado por Tatiana Cliente)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cH08-01",
    "actor": "Tatiana (C-ADM)",
    "titulo": "Abrir el encargo: estado por obligaci\xf3n",
    "texto": "Abrir el encargo: estado por obligaci\xf3n.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH08-02",
    "actor": "Tatiana (C-ADM)",
    "titulo": "Acuse con 5 d\xedgitos: rechazado",
    "texto": "Acuse con 5 d\xedgitos: rechazado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cH08-03",
    "actor": "Tatiana (C-ADM)",
    "titulo": "Cargar los acuses de cada obligaci\xf3n",
    "texto": "Cargar los acuses de cada obligaci\xf3n.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH08-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Un n\xfamero corto se rechaza; con todos los acuses el encargo pasa a Presentado. Resultado obtenido: Primer intento: Pendiente \xb7 etapa Presentado \xb7 DI Acuse DIAN 91000001234 (cargado por Tatiana Cliente).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cH09",
  "tipo": "caso",
  "grupo": "Roles y portal",
  "titulo": "H09 \xb7 Cartera de la socia: etapas, vencimientos y rojo por holgura negativa",
  "perfil": "firma",
  "resumen": "La socia mira la cartera y adelanta el reloj 40 d\xedas.",
  "ficha": "Caso automatizado H09 \xb7 Roles y portal \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Barras por etapa, vencimientos de 6 semanas por semana y encargos en rojo por holgura negativa.",
  "verif": {
   "ok": true,
   "txt": "Rojos antes: 1 \xb7 con holgura negativa: ENC-25-001, ENC-25-007, ENC-25-010",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cH09-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Ir a Cartera",
    "texto": "Ir a Cartera.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH09-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Adelantar el reloj 40 d\xedas",
    "texto": "Adelantar el reloj 40 d\xedas.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH09-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Ver los encargos en rojo",
    "texto": "Ver los encargos en rojo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH09-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Barras por etapa, vencimientos de 6 semanas por semana y encargos en rojo por holgura negativa. Resultado obtenido: Rojos antes: 1 \xb7 con holgura negativa: ENC-25-001, ENC-25-007, ENC-25-010.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cH10",
  "tipo": "caso",
  "grupo": "Roles y portal",
  "titulo": "H10 \xb7 Exposici\xf3n por presentar la DI 12 d\xedas h\xe1biles tarde",
  "perfil": "firma",
  "resumen": "El gerente calcula la sanci\xf3n B1 de COMERCIAL EJEMPLO contando d\xedas h\xe1biles.",
  "ficha": "Caso automatizado H10 \xb7 Roles y portal \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "La fecha de presentaci\xf3n se cuenta en d\xedas h\xe1biles y la exposici\xf3n sale con su fuente.",
  "verif": {
   "ok": true,
   "txt": "Se presenta el 28/09/2026 \xb7 $ 3.010.000",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cH10-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir Sanciones",
    "texto": "Abrir Sanciones.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cH10-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Contar en d\xedas h\xe1biles, 12 d\xedas",
    "texto": "Contar en d\xedas h\xe1biles, 12 d\xedas.",
    "a": [
     [
      "pick",
      1
     ]
    ]
   },
   {
    "cap": "cH10-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: La fecha de presentaci\xf3n se cuenta en d\xedas h\xe1biles y la exposici\xf3n sale con su fuente. Resultado obtenido: Se presenta el 28/09/2026 \xb7 $ 3.010.000.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-A01",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-A01 \xb7 El cliente no paga: la socia suspende el encargo",
  "perfil": "firma",
  "resumen": "EMPRESA DEMO tiene la factura vencida a 60 d\xedas. La socia suspende el encargo sin perder lo hecho.",
  "ficha": "Caso automatizado NV-A01 \xb7 Novedades \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Sin motivo no se suspende; con motivo el encargo queda Suspendido, las programaciones pausadas, el worker no dispara nada, el tablero no deja avanzar y el cliente ve \"Encargo suspendido\". Nada se borra.",
  "verif": {
   "ok": true,
   "txt": "Estado: Suspendido \xb7 sin motivo bloqueado: 1 \xb7 mover tarea: false \xb7 disparos del worker: 0 \xb7 programaciones activas: 0 \xb7 tareas 3 de 3 \xb7 cliente ve: \"Encargo suspendido: comun\xedquese con la firma\"",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-A01-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir el encargo de EMPRESA DEMO",
    "texto": "Abrir el encargo de EMPRESA DEMO.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A01-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Pulsar Suspender: ver el impacto",
    "texto": "Pulsar Suspender: ver el impacto.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A01-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Confirmar sin motivo: bloqueado",
    "texto": "Confirmar sin motivo: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A01-04",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Escribir el motivo y confirmar",
    "texto": "Escribir el motivo y confirmar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A01-05",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Intentar avanzar una tarea del tablero: bloqueado",
    "texto": "Intentar avanzar una tarea del tablero: bloqueado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A01-06",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Correr el worker 20 d\xedas: no dispara nada del encargo",
    "texto": "Correr el worker 20 d\xedas: no dispara nada del encargo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A01-07",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Entrar como el cliente: ve el encargo suspendido",
    "texto": "Entrar como el cliente: ve el encargo suspendido.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A01-08",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Sin motivo no se suspende; con motivo el encargo queda Suspendido, las programaciones pausadas, el worker no dispara nada, el tablero no deja avanzar y el cliente ve \"Encargo suspendido\". Nada se borra. Resultado obtenido: Estado: Suspendido \xb7 sin motivo bloqueado: 1 \xb7 mover tarea: false \xb7 disparos del worker: 0 \xb7 programaciones activas: 0 \xb7 tareas 3 de 3 \xb7 cliente ve: \"Encargo suspendido: comun\xedquese con la firma\".",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-A02",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-A02 \xb7 El cliente paga y el encargo se reanuda sin r\xe1faga",
  "perfil": "firma",
  "resumen": "Tras NV-A01 pasan 40 d\xedas m\xe1s. El cliente paga y la socia reanuda.",
  "ficha": "Caso automatizado NV-A02 \xb7 Novedades \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Vuelve a la misma etapa; lo vencido durante la suspensi\xf3n no se dispara solo: se decide una por una (disparar u omitir) y no se duplican tareas.",
  "verif": {
   "ok": true,
   "txt": "Etapa: Insumos del cliente \xb7 tareas: 4 (antes de decidir 3, duplicadas 0) \xb7 omitidas: 0 \xb7 vencidas en la suspensi\xf3n: 1 \xb7 pendientes por decidir: 0",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-A02-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir el encargo suspendido",
    "texto": "Abrir el encargo suspendido.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A02-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Reanudar",
    "texto": "Reanudar.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A02-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Ver las programaciones vencidas en la suspensi\xf3n",
    "texto": "Ver las programaciones vencidas en la suspensi\xf3n.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A02-04",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Disparar la primera",
    "texto": "Disparar la primera.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A02-05",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Omitir las dem\xe1s",
    "texto": "Omitir las dem\xe1s.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A02-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Vuelve a la misma etapa; lo vencido durante la suspensi\xf3n no se dispara solo: se decide una por una (disparar u omitir) y no se duplican tareas. Resultado obtenido: Etapa: Insumos del cliente \xb7 tareas: 4 (antes de decidir 3, duplicadas 0) \xb7 omitidas: 0 \xb7 vencidas en la suspensi\xf3n: 1 \xb7 pendientes por decidir: 0.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-A03",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-A03 \xb7 El cliente cancela la orden a mitad del trabajo",
  "perfil": "firma",
  "resumen": "EMPRESA DEMO cancela el encargo con el trabajo en curso.",
  "ficha": "Caso automatizado NV-A03 \xb7 Novedades \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Antes de confirmar se ve el impacto y el avance para facturar; despu\xe9s el encargo queda Cancelado, las tareas se cierran como Cancelada sin borrarse, las programaciones se detienen y las invitaciones se revocan.",
  "verif": {
   "ok": true,
   "txt": "Estado: Cancelado \xb7 tareas 3 de 3 (abiertas sin cancelar: 0) \xb7 programaciones vivas: 0 \xb7 invitaciones vigentes: 0 \xb7 impacto mostrado: s\xed",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-A03-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir el encargo",
    "texto": "Abrir el encargo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A03-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Pulsar Cancelar encargo: ver lo que se afectar\xe1",
    "texto": "Pulsar Cancelar encargo: ver lo que se afectar\xe1.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A03-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Escribir el motivo y confirmar",
    "texto": "Escribir el motivo y confirmar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A03-04",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Ver el tablero: tarjetas en Cancelada",
    "texto": "Ver el tablero: tarjetas en Cancelada.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A03-05",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Entrar como el cliente",
    "texto": "Entrar como el cliente.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A03-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Antes de confirmar se ve el impacto y el avance para facturar; despu\xe9s el encargo queda Cancelado, las tareas se cierran como Cancelada sin borrarse, las programaciones se detienen y las invitaciones se revocan. Resultado obtenido: Estado: Cancelado \xb7 tareas 3 de 3 (abiertas sin cancelar: 0) \xb7 programaciones vivas: 0 \xb7 invitaciones vigentes: 0 \xb7 impacto mostrado: s\xed.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-A04",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-A04 \xb7 Se cancel\xf3 el encargo equivocado: deshacer dentro de 30 d\xedas",
  "perfil": "firma",
  "resumen": "Tras NV-A03 la socia nota que cancel\xf3 el encargo equivocado y lo deshace. Luego se prueba el l\xedmite de 30 d\xedas.",
  "ficha": "Caso automatizado NV-A04 \xb7 Novedades \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Vuelve a la etapa previa, las tareas se reabren y las programaciones quedan pausadas para revisar; pasados 30 d\xedas ya no se puede deshacer.",
  "verif": {
   "ok": true,
   "txt": "Deshecha: s\xed \xb7 tareas a\xfan canceladas: 0 \xb7 programaciones pausadas para revisar: 1 \xb7 a los 31 d\xedas sigue Cancelado (bloqueos: 1)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-A04-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir el encargo cancelado",
    "texto": "Abrir el encargo cancelado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A04-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Deshacer la cancelaci\xf3n",
    "texto": "Deshacer la cancelaci\xf3n.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A04-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Variante: cancelar otra vez",
    "texto": "Variante: cancelar otra vez.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A04-04",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Pasan 31 d\xedas e intentar deshacer: bloqueado",
    "texto": "Pasan 31 d\xedas e intentar deshacer: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A04-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Vuelve a la etapa previa, las tareas se reabren y las programaciones quedan pausadas para revisar; pasados 30 d\xedas ya no se puede deshacer. Resultado obtenido: Deshecha: s\xed \xb7 tareas a\xfan canceladas: 0 \xb7 programaciones pausadas para revisar: 1 \xb7 a los 31 d\xedas sigue Cancelado (bloqueos: 1).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-A05",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-A05 \xb7 Se cancela una sola obligaci\xf3n: el IM lo presenta la matriz",
  "perfil": "firma",
  "resumen": "El cliente informa que el informe maestro lo presenta la casa matriz. El gerente lo marca No aplica con soporte, la socia aprueba y luego se revierte.",
  "ficha": "Caso automatizado NV-A05 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Sin soporte no se pide; con soporte y aprobaci\xf3n de la socia el IM queda No aplica y su programaci\xf3n y tareas se cancelan; DI e IL no cambian; al revertir vuelve a Pendiente con la programaci\xf3n pausada para revisar.",
  "verif": {
   "ok": true,
   "txt": "Sin soporte bloqueado: 1 \xb7 aprobado: IM No aplica, programaci\xf3n Cancelada, tareas IM abiertas 0 \xb7 DI Pendiente e IL Pendiente sin cambio \xb7 tras revertir: IM Pendiente, programaci\xf3n pausada para revisar",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-A05-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir el encargo y pulsar No aplica en el IM",
    "texto": "Abrir el encargo y pulsar No aplica en el IM.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A05-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Pedir sin soporte: bloqueado",
    "texto": "Pedir sin soporte: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A05-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Adjuntar la carta del grupo y pedir aprobaci\xf3n",
    "texto": "Adjuntar la carta del grupo y pedir aprobaci\xf3n.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A05-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Entrar como la socia y aprobar",
    "texto": "Entrar como la socia y aprobar.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A05-05",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Revertir a Pendiente",
    "texto": "Revertir a Pendiente.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A05-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Sin soporte no se pide; con soporte y aprobaci\xf3n de la socia el IM queda No aplica y su programaci\xf3n y tareas se cancelan; DI e IL no cambian; al revertir vuelve a Pendiente con la programaci\xf3n pausada para revisar. Resultado obtenido: Sin soporte bloqueado: 1 \xb7 aprobado: IM No aplica, programaci\xf3n Cancelada, tareas IM abiertas 0 \xb7 DI Pendiente e IL Pendiente sin cambio \xb7 tras revertir: IM Pendiente, programaci\xf3n pausada para revisar.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-A06",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-A06 \xb7 El cliente se va a otra firma: cerrar y entregar el expediente",
  "perfil": "firma",
  "resumen": "Un cliente con todo presentado cambia de firma. La socia cierra el encargo, genera el paquete y fija el fin del acceso al portal.",
  "ficha": "Caso automatizado NV-A06 \xb7 Novedades \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "El paquete lleva entregables, acuses y bit\xe1cora de descargas, no los papeles internos; el encargo queda Cerrado sin botones de reapertura y el acceso del cliente vence en la fecha fijada.",
  "verif": {
   "ok": true,
   "txt": "Estado: Cerrado \xb7 paquete con acuses y sin papeles internos: s\xed \xb7 botones de reapertura: no \xb7 acceso del cliente: true hoy, false a los 31 d\xedas",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-A06-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir el encargo presentado",
    "texto": "Abrir el encargo presentado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A06-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Pulsar Cerrar y entregar: ver el contenido del paquete",
    "texto": "Pulsar Cerrar y entregar: ver el contenido del paquete.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A06-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Confirmar con el fin de acceso a 30 d\xedas",
    "texto": "Confirmar con el fin de acceso a 30 d\xedas.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A06-04",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Pasan 31 d\xedas: el acceso del cliente venci\xf3",
    "texto": "Pasan 31 d\xedas: el acceso del cliente venci\xf3.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-A06-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: El paquete lleva entregables, acuses y bit\xe1cora de descargas, no los papeles internos; el encargo queda Cerrado sin botones de reapertura y el acceso del cliente vence en la fecha fijada. Resultado obtenido: Estado: Cerrado \xb7 paquete con acuses y sin papeles internos: s\xed \xb7 botones de reapertura: no \xb7 acceso del cliente: true hoy, false a los 31 d\xedas.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-B02",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-B02 \xb7 La socia aprob\xf3 C-ARR por error y la revierte",
  "perfil": "firma",
  "resumen": "COMERCIAL AN\xc1LISIS tiene C-ARR aprobada y est\xe1 en An\xe1lisis. La socia nota que aprob\xf3 el encargo equivocado y revierte la compuerta.",
  "ficha": "Caso automatizado NV-B02 \xb7 Novedades \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Sin motivo no revierte; con motivo C-ARR vuelve a Pendiente, la aprobaci\xf3n original queda en el historial, las tareas salen por Devuelto a \"Validaci\xf3n (C-ARR)\" y quedan marcadas.",
  "verif": {
   "ok": true,
   "txt": "Sin motivo bloqueado: 1 \xb7 C-ARR: pendiente \xb7 historial: aprob\xf3 Sof\xeda Socia, revirti\xf3 Sof\xeda Socia \xb7 etapa: Validaci\xf3n (C-ARR) \xb7 tareas devueltas: 3 de 3",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-B02-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir el encargo en An\xe1lisis",
    "texto": "Abrir el encargo en An\xe1lisis.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B02-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Pulsar Revertir C-ARR: ver el impacto",
    "texto": "Pulsar Revertir C-ARR: ver el impacto.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B02-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Confirmar sin motivo: bloqueado",
    "texto": "Confirmar sin motivo: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B02-04",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Escribir el motivo y revertir",
    "texto": "Escribir el motivo y revertir.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B02-05",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Ver la compuerta en Pendiente",
    "texto": "Ver la compuerta en Pendiente.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B02-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Sin motivo no revierte; con motivo C-ARR vuelve a Pendiente, la aprobaci\xf3n original queda en el historial, las tareas salen por Devuelto a \"Validaci\xf3n (C-ARR)\" y quedan marcadas. Resultado obtenido: Sin motivo bloqueado: 1 \xb7 C-ARR: pendiente \xb7 historial: aprob\xf3 Sof\xeda Socia, revirti\xf3 Sof\xeda Socia \xb7 etapa: Validaci\xf3n (C-ARR) \xb7 tareas devueltas: 3 de 3.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-B08",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-B08 \xb7 Devolver una tarjeta a la etapa anterior exige motivo",
  "perfil": "firma",
  "resumen": "El borrador de una tarea de COMERCIAL AN\xc1LISIS se hizo con el rango viejo. El gerente la devuelve una columna.",
  "ficha": "Caso automatizado NV-B08 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Al retroceder se pide motivo; sin motivo no se mueve; con motivo la tarea vuelve, el flujo sale por Devuelto y se avisa al responsable. El cliente no puede retroceder tarjetas.",
  "verif": {
   "ok": true,
   "txt": "T-PT-0007: pidi\xf3 motivo s\xed \xb7 sin motivo qued\xf3 en An\xe1lisis \xb7 con motivo pas\xf3 de An\xe1lisis a Validaci\xf3n (C-ARR) \xb7 cliente pudo retroceder: false",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-B08-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ir al tablero",
    "texto": "Ir al tablero.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B08-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Arrastrar la tarjeta a la columna anterior: pide motivo",
    "texto": "Arrastrar la tarjeta a la columna anterior: pide motivo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B08-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Devolver sin motivo: bloqueado",
    "texto": "Devolver sin motivo: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B08-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Escribir el motivo y devolver",
    "texto": "Escribir el motivo y devolver.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B08-05",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "El cliente intenta retroceder: no puede",
    "texto": "El cliente intenta retroceder: no puede.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B08-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Al retroceder se pide motivo; sin motivo no se mueve; con motivo la tarea vuelve, el flujo sale por Devuelto y se avisa al responsable. El cliente no puede retroceder tarjetas. Resultado obtenido: T-PT-0007: pidi\xf3 motivo s\xed \xb7 sin motivo qued\xf3 en An\xe1lisis \xb7 con motivo pas\xf3 de An\xe1lisis a Validaci\xf3n (C-ARR) \xb7 cliente pudo retroceder: false.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-B07",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-B07 \xb7 Se rechaza un comparable por error y se restaura con motivo",
  "perfil": "firma",
  "resumen": "Diego rechaza \"Comparable Diez Inc.\" y luego ve que el motivo era equivocado.",
  "ficha": "Caso automatizado NV-B07 \xb7 Novedades \xb7 empieza Diego (T-DOC)",
  "esperado": "Restaurar pide motivo; el rango vuelve al valor original; el comparable guarda los dos movimientos en su historial.",
  "verif": {
   "ok": true,
   "txt": "Mediana: 7,15 > 6,80 al rechazar > 7,15 al restaurar \xb7 sin motivo sigue: Rechazado \xb7 historial: Rechazado > Restaurado",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-B07-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir el an\xe1lisis econ\xf3mico",
    "texto": "Abrir el an\xe1lisis econ\xf3mico.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B07-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Rechazar Comparable Diez Inc.",
    "texto": "Rechazar Comparable Diez Inc..",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B07-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Restaurar sin motivo: bloqueado",
    "texto": "Restaurar sin motivo: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B07-04",
    "actor": "Diego (T-DOC)",
    "titulo": "Restaurar con motivo",
    "texto": "Restaurar con motivo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B07-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Restaurar pide motivo; el rango vuelve al valor original; el comparable guarda los dos movimientos en su historial. Resultado obtenido: Mediana: 7,15 > 6,80 al rechazar > 7,15 al restaurar \xb7 sin motivo sigue: Rechazado \xb7 historial: Rechazado > Restaurado.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-B04",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-B04 \xb7 La versi\xf3n publicada tiene un error: nace la versi\xf3n 2",
  "perfil": "firma",
  "resumen": "Tras publicar la versi\xf3n 1 de TECNOLOG\xcdA SIMULADA, el cliente detecta un error de digitaci\xf3n.",
  "ficha": "Caso automatizado NV-B04 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "La versi\xf3n 1 no se edita ni se sobrescribe; se abre la 2 con motivo; vuelve a necesitar C-EMI; el cliente ve la 2 vigente y la 1 Reemplazada y descargable.",
  "verif": {
   "ok": true,
   "txt": "Vigente: v2 \xb7 v1 Reemplazada con su huella intacta: s\xed \xb7 publicar sin C-EMI bloqueado: true \xb7 sin motivo bloqueado: 1 \xb7 entregables muestran la v1 Reemplazada: s\xed",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-B04-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir el encargo publicado",
    "texto": "Abrir el encargo publicado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B04-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Pulsar Nueva versi\xf3n sin motivo: bloqueado",
    "texto": "Pulsar Nueva versi\xf3n sin motivo: bloqueado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B04-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Escribir el motivo y abrir la versi\xf3n 2",
    "texto": "Escribir el motivo y abrir la versi\xf3n 2.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B04-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Publicar sin C-EMI: bloqueado",
    "texto": "Publicar sin C-EMI: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B04-05",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "La socia aprueba de nuevo la emisi\xf3n",
    "texto": "La socia aprueba de nuevo la emisi\xf3n.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B04-06",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "El gerente publica la versi\xf3n 2",
    "texto": "El gerente publica la versi\xf3n 2.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B04-07",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ver los entregables que ve el cliente",
    "texto": "Ver los entregables que ve el cliente.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B04-08",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: La versi\xf3n 1 no se edita ni se sobrescribe; se abre la 2 con motivo; vuelve a necesitar C-EMI; el cliente ve la 2 vigente y la 1 Reemplazada y descargable. Resultado obtenido: Vigente: v2 \xb7 v1 Reemplazada con su huella intacta: s\xed \xb7 publicar sin C-EMI bloqueado: true \xb7 sin motivo bloqueado: 1 \xb7 entregables muestran la v1 Reemplazada: s\xed.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-B01",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-B01 \xb7 El cliente necesita corregir un formulario ya aceptado",
  "perfil": "firma",
  "resumen": "En INDUSTRIAS MUESTRA el contrato del pr\xe9stamo cambi\xf3 despu\xe9s de aceptado el F2. El gerente lo reabre a pedido del cliente.",
  "ficha": "Caso automatizado NV-B01 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Sin motivo no se reabre; con motivo el F2 vuelve a Devuelto, la versi\xf3n aceptada queda en el historial, lo que depende de \xe9l queda Desactualizado y C-ARR requiere re-aprobaci\xf3n.",
  "verif": {
   "ok": true,
   "txt": "Sin motivo bloqueado: 1 \xb7 F2: Devuelto \xb7 versiones guardadas: 1 \xb7 C-ARR: requiere re-aprobaci\xf3n",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-B01-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir los formularios",
    "texto": "Abrir los formularios.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B01-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Reabrir el F2: ver el impacto",
    "texto": "Reabrir el F2: ver el impacto.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B01-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Confirmar sin motivo: bloqueado",
    "texto": "Confirmar sin motivo: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B01-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Escribir el motivo y reabrir",
    "texto": "Escribir el motivo y reabrir.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B01-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Sin motivo no se reabre; con motivo el F2 vuelve a Devuelto, la versi\xf3n aceptada queda en el historial, lo que depende de \xe9l queda Desactualizado y C-ARR requiere re-aprobaci\xf3n. Resultado obtenido: Sin motivo bloqueado: 1 \xb7 F2: Devuelto \xb7 versiones guardadas: 1 \xb7 C-ARR: requiere re-aprobaci\xf3n.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-B03",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-B03 \xb7 Aparece un hallazgo A despu\xe9s de aprobada la emisi\xf3n",
  "perfil": "firma",
  "resumen": "La socia aprob\xf3 C-EMI de TECNOLOG\xcdA SIMULADA; antes de publicar, Calidad encuentra un error de c\xe1lculo.",
  "ficha": "Caso automatizado NV-B03 \xb7 Novedades \xb7 empieza Carla (T-QA)",
  "esperado": "Al registrar el hallazgo A, C-EMI vuelve sola a Pendiente con su motivo y queda en el historial; publicar queda bloqueado.",
  "verif": {
   "ok": true,
   "txt": "Antes: C-EMI aprobada \xb7 despu\xe9s del hallazgo: pendiente \xb7 historial: 1 \xb7 publicado: no",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-B03-01",
    "actor": "Carla (T-QA)",
    "titulo": "Abrir el encargo con la emisi\xf3n aprobada",
    "texto": "Abrir el encargo con la emisi\xf3n aprobada.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B03-02",
    "actor": "Carla (T-QA)",
    "titulo": "Registrar el hallazgo A",
    "texto": "Registrar el hallazgo A.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B03-03",
    "actor": "Carla (T-QA)",
    "titulo": "El gerente intenta publicar: bloqueado",
    "texto": "El gerente intenta publicar: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B03-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Al registrar el hallazgo A, C-EMI vuelve sola a Pendiente con su motivo y queda en el historial; publicar queda bloqueado. Resultado obtenido: Antes: C-EMI aprobada \xb7 despu\xe9s del hallazgo: pendiente \xb7 historial: 1 \xb7 publicado: no.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-B05",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-B05 \xb7 Ya presentada, se descubre un error en la declaraci\xf3n informativa",
  "perfil": "firma",
  "resumen": "En un encargo presentado se omiti\xf3 una operaci\xf3n. La socia corrige la DI.",
  "ficha": "Caso automatizado NV-B05 \xb7 Novedades \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Se crea un encargo de correcci\xf3n enlazado con la sanci\xf3n reducida al 50 %; lo presentado queda intacto; al cargar el acuse, la DI original queda Corregida.",
  "verif": {
   "ok": true,
   "txt": "Correcci\xf3n ENC-25-008-C1 enlazada \xb7 sanci\xf3n reducida al 50 %: s\xed \xb7 original al crear: Presentada \xb7 operaciones del original 2 de 2 \xb7 al cargar el acuse: Corregida",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-B05-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir el encargo presentado",
    "texto": "Abrir el encargo presentado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B05-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Pulsar Corregir en la DI: ver la sanci\xf3n",
    "texto": "Pulsar Corregir en la DI: ver la sanci\xf3n.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B05-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Crear el encargo de correcci\xf3n",
    "texto": "Crear el encargo de correcci\xf3n.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B05-04",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Agregar la operaci\xf3n omitida en la correcci\xf3n",
    "texto": "Agregar la operaci\xf3n omitida en la correcci\xf3n.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B05-05",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Cargar el acuse de la correcci\xf3n",
    "texto": "Cargar el acuse de la correcci\xf3n.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B05-06",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Se crea un encargo de correcci\xf3n enlazado con la sanci\xf3n reducida al 50 %; lo presentado queda intacto; al cargar el acuse, la DI original queda Corregida. Resultado obtenido: Correcci\xf3n ENC-25-008-C1 enlazada \xb7 sanci\xf3n reducida al 50 %: s\xed \xb7 original al crear: Presentada \xb7 operaciones del original 2 de 2 \xb7 al cargar el acuse: Corregida.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-B06",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-B06 \xb7 Corregir el informe local presentado: cu\xe1nto cuesta y cu\xe1ndo ya no se puede",
  "perfil": "firma",
  "resumen": "Hay que cambiar el m\xe9todo de una operaci\xf3n del IL presentado.",
  "ficha": "Caso automatizado NV-B06 \xb7 Novedades \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Voluntaria: 1 % con tope 5.000 UVT; tras requerimiento: 4 % con tope 20.000 UVT; tras liquidaci\xf3n oficial: bloqueado.",
  "verif": {
   "ok": true,
   "txt": "Voluntaria: = $ 88.000.000  \xb7 tras requerimiento: = $ 352.000.000  \xb7 tras liquidaci\xf3n oficial: bloqueado (1) \xb7 correcciones creadas: 0",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-B06-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir el encargo y pulsar Corregir en el IL",
    "texto": "Abrir el encargo y pulsar Corregir en el IL.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B06-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Cambiar a \"despu\xe9s de requerimiento\"",
    "texto": "Cambiar a \"despu\xe9s de requerimiento\".",
    "a": [
     [
      "pick",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B06-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Cambiar a \"despu\xe9s de liquidaci\xf3n oficial\" e intentar: bloqueado",
    "texto": "Cambiar a \"despu\xe9s de liquidaci\xf3n oficial\" e intentar: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-B06-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Voluntaria: 1 % con tope 5.000 UVT; tras requerimiento: 4 % con tope 20.000 UVT; tras liquidaci\xf3n oficial: bloqueado. Resultado obtenido: Voluntaria: = $ 88.000.000  \xb7 tras requerimiento: = $ 352.000.000  \xb7 tras liquidaci\xf3n oficial: bloqueado (1) \xb7 correcciones creadas: 0.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-C01",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-C01 \xb7 Matriz con las columnas en otro orden y sin Tax ID",
  "perfil": "firma",
  "resumen": "El cliente cambi\xf3 el orden de las columnas y borr\xf3 la de Tax ID (KDM-01).",
  "ficha": "Caso automatizado NV-C01 \xb7 Novedades \xb7 empieza Diego (T-DOC)",
  "esperado": "Se propone el mapeo por encabezado; por faltar una columna obligatoria se rechaza el archivo completo; ninguna fila queda a medio cargar.",
  "verif": {
   "ok": true,
   "txt": "Mapeo propuesto y falta Tax ID: s\xed \xb7 filas 5 de 5 \xb7 resultado: Rechazado completo",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-C01-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir el laboratorio de datos",
    "texto": "Abrir el laboratorio de datos.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C01-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Importar KDM-01",
    "texto": "Importar KDM-01.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C01-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Se propone el mapeo por encabezado; por faltar una columna obligatoria se rechaza el archivo completo; ninguna fila queda a medio cargar. Resultado obtenido: Mapeo propuesto y falta Tax ID: s\xed \xb7 filas 5 de 5 \xb7 resultado: Rechazado completo.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-C02",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-C02 \xb7 N\xfameros con formato de otro pa\xeds",
  "perfil": "firma",
  "resumen": "La matriz viene con separadores de EE. UU. (KDM-02).",
  "ficha": "Caso automatizado NV-C02 \xb7 Novedades \xb7 empieza Diego (T-DOC)",
  "esperado": "Se muestra c\xf3mo se ley\xf3 cada valor y nada se carga hasta confirmar; al confirmar, 1,234,567.89 entra como 1.234.567,89.",
  "verif": {
   "ok": true,
   "txt": "Vista previa correcta: s\xed \xb7 sin confirmar: 0 filas \xb7 1,234,567.89 entr\xf3 como 1.234.567,89",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-C02-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir el laboratorio",
    "texto": "Abrir el laboratorio.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C02-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Importar KDM-02: vista previa",
    "texto": "Importar KDM-02: vista previa.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C02-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Cerrar sin confirmar: no se carga nada",
    "texto": "Cerrar sin confirmar: no se carga nada.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C02-04",
    "actor": "Diego (T-DOC)",
    "titulo": "Importar otra vez y confirmar el formato",
    "texto": "Importar otra vez y confirmar el formato.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C02-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Se muestra c\xf3mo se ley\xf3 cada valor y nada se carga hasta confirmar; al confirmar, 1,234,567.89 entra como 1.234.567,89. Resultado obtenido: Vista previa correcta: s\xed \xb7 sin confirmar: 0 filas \xb7 1,234,567.89 entr\xf3 como 1.234.567,89.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-C03",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-C03 \xb7 Archivo vac\xedo, protegido o con virus",
  "perfil": "firma",
  "resumen": "Se cargan KDM-03 (protegido), KDM-04 (EICAR) y KDM-05 (0 bytes).",
  "ficha": "Caso automatizado NV-C03 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Los tres quedan rechazados o en cuarentena con su motivo; ninguno entra al expediente; se avisa al cliente y al gerente.",
  "verif": {
   "ok": true,
   "txt": "Rechazado: protegido con clave: no se puede leer \xb7 En cuarentena: fall\xf3 el an\xe1lisis de seguridad (firma EICAR) \xb7 Rechazado: archivo vac\xedo (0 bytes) \xb7 en el expediente: 0",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-C03-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir el laboratorio",
    "texto": "Abrir el laboratorio.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C03-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Cargar el PDF protegido",
    "texto": "Cargar el PDF protegido.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C03-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Cargar el archivo con EICAR",
    "texto": "Cargar el archivo con EICAR.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C03-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Cargar el archivo vac\xedo",
    "texto": "Cargar el archivo vac\xedo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C03-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Los tres quedan rechazados o en cuarentena con su motivo; ninguno entra al expediente; se avisa al cliente y al gerente. Resultado obtenido: Rechazado: protegido con clave: no se puede leer \xb7 En cuarentena: fall\xf3 el an\xe1lisis de seguridad (firma EICAR) \xb7 Rechazado: archivo vac\xedo (0 bytes) \xb7 en el expediente: 0.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-C04",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-C04 \xb7 El mismo archivo dos veces y una versi\xf3n nueva",
  "perfil": "cliente",
  "resumen": "Se suben los EEFF dos veces (KDM-06) y luego una versi\xf3n corregida (KDM-06b).",
  "ficha": "Caso automatizado NV-C04 \xb7 Novedades \xb7 empieza Mario (C-ADM)",
  "esperado": "El duplicado se detecta por la huella y no se agrega; la versi\xf3n nueva deja la anterior en Reemplazado y lo que depende de los EEFF queda Desactualizado.",
  "verif": {
   "ok": true,
   "txt": "Duplicado detectado: s\xed \xb7 versiones: 2 (vigente 1, reemplazadas 1) \xb7 dependientes desactualizados: s\xed",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-C04-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir el laboratorio",
    "texto": "Abrir el laboratorio.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C04-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Subir los EEFF",
    "texto": "Subir los EEFF.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C04-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Subirlos otra vez",
    "texto": "Subirlos otra vez.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C04-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Subir la versi\xf3n corregida",
    "texto": "Subir la versi\xf3n corregida.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C04-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: El duplicado se detecta por la huella y no se agrega; la versi\xf3n nueva deja la anterior en Reemplazado y lo que depende de los EEFF queda Desactualizado. Resultado obtenido: Duplicado detectado: s\xed \xb7 versiones: 2 (vigente 1, reemplazadas 1) \xb7 dependientes desactualizados: s\xed.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-C05",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-C05 \xb7 EEFF de otro a\xf1o",
  "perfil": "firma",
  "resumen": "Llegan los EEFF de 2024 para el AG 2025 (KDM-07).",
  "ficha": "Caso automatizado NV-C05 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Alerta de periodo; no se aceptan sin observaci\xf3n firmada; con ella quedan aceptados y trazados.",
  "verif": {
   "ok": true,
   "txt": "Periodo detectado: 2024 \xb7 sin observaci\xf3n bloqueado: 1 \xb7 estado: Aceptado con observaci\xf3n",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-C05-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir el laboratorio",
    "texto": "Abrir el laboratorio.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C05-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Cargar KDM-07",
    "texto": "Cargar KDM-07.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C05-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Aceptar sin observaci\xf3n: bloqueado",
    "texto": "Aceptar sin observaci\xf3n: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C05-04",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Aceptar con observaci\xf3n firmada",
    "texto": "Aceptar con observaci\xf3n firmada.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C05-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Alerta de periodo; no se aceptan sin observaci\xf3n firmada; con ella quedan aceptados y trazados. Resultado obtenido: Periodo detectado: 2024 \xb7 sin observaci\xf3n bloqueado: 1 \xb7 estado: Aceptado con observaci\xf3n.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-C06",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-C06 \xb7 Montos en otra moneda",
  "perfil": "firma",
  "resumen": "La matriz viene en USD marcada como COP (KDM-08).",
  "ficha": "Caso automatizado NV-C06 \xb7 Novedades \xb7 empieza Diego (T-DOC)",
  "esperado": "Alerta por orden de magnitud frente a los EEFF; se convierte con la TRM de los par\xe1metros y la conversi\xf3n queda trazada en cada fila.",
  "verif": {
   "ok": true,
   "txt": "Alerta de moneda: s\xed \xb7 filas convertidas: 2 \xb7 USD 650.000 x TRM 4.000 = $ 2.600.000.000",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-C06-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir el laboratorio",
    "texto": "Abrir el laboratorio.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C06-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Importar KDM-08: alerta",
    "texto": "Importar KDM-08: alerta.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C06-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Convertir con la TRM",
    "texto": "Convertir con la TRM.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C06-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Alerta por orden de magnitud frente a los EEFF; se convierte con la TRM de los par\xe1metros y la conversi\xf3n queda trazada en cada fila. Resultado obtenido: Alerta de moneda: s\xed \xb7 filas convertidas: 2 \xb7 USD 650.000 x TRM 4.000 = $ 2.600.000.000.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-C07",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-C07 \xb7 La matriz no cuadra con los EEFF",
  "perfil": "firma",
  "resumen": "Las operaciones con vinculados superan en 12 % los ingresos de los EEFF (KDM-10).",
  "ficha": "Caso automatizado NV-C07 \xb7 Novedades \xb7 empieza Diego (T-DOC)",
  "esperado": "La carga se permite con una observaci\xf3n; C-AM queda bloqueada hasta cerrarla con explicaci\xf3n.",
  "verif": {
   "ok": true,
   "txt": "C-AM con la observaci\xf3n abierta: \"Observaci\xf3n de cuadre abierta: Las operaciones con vinculados superan en 12 % los ingresos de los EEFF (tolerancia 1 %)\" \xb7 sin explicaci\xf3n bloqueado: 1 \xb7 despu\xe9s: 1 error(es) A en la matriz (V1/R1125)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-C07-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir el laboratorio",
    "texto": "Abrir el laboratorio.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C07-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Importar KDM-10",
    "texto": "Importar KDM-10.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C07-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Cerrar sin explicaci\xf3n: bloqueado",
    "texto": "Cerrar sin explicaci\xf3n: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C07-04",
    "actor": "Diego (T-DOC)",
    "titulo": "Cerrar con explicaci\xf3n",
    "texto": "Cerrar con explicaci\xf3n.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C07-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: La carga se permite con una observaci\xf3n; C-AM queda bloqueada hasta cerrarla con explicaci\xf3n. Resultado obtenido: C-AM con la observaci\xf3n abierta: \"Observaci\xf3n de cuadre abierta: Las operaciones con vinculados superan en 12 % los ingresos de los EEFF (tolerancia 1 %)\" \xb7 sin explicaci\xf3n bloqueado: 1 \xb7 despu\xe9s: 1 error(es) A en la matriz (V1/R1125).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-C08",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-C08 \xb7 Vinculado duplicado y DV errado",
  "perfil": "firma",
  "resumen": "Llegan dos vinculados con el mismo Tax ID y un NIT con DV errado (KDM-09).",
  "ficha": "Caso automatizado NV-C08 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Se propone unir por Tax ID, no por nombre; al unir, las operaciones pasan al que queda y el registro original se conserva; el DV errado no se acepta.",
  "verif": {
   "ok": true,
   "txt": "Propuesta por Tax ID y DV rechazado: s\xed \xb7 duplicado activo: false \xb7 operaciones sin reasignar: 0 \xb7 registro conservado: 1",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-C08-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir el laboratorio",
    "texto": "Abrir el laboratorio.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C08-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Importar KDM-09",
    "texto": "Importar KDM-09.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C08-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Unir los vinculados",
    "texto": "Unir los vinculados.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C08-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Se propone unir por Tax ID, no por nombre; al unir, las operaciones pasan al que queda y el registro original se conserva; el DV errado no se acepta. Resultado obtenido: Propuesta por Tax ID y DV rechazado: s\xed \xb7 duplicado activo: false \xb7 operaciones sin reasignar: 0 \xb7 registro conservado: 1.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-C09",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-C09 \xb7 Operaci\xf3n fuera del a\xf1o y monto negativo",
  "perfil": "firma",
  "resumen": "La matriz trae una operaci\xf3n de 2026 y un monto negativo (KDM-11).",
  "ficha": "Caso automatizado NV-C09 \xb7 Novedades \xb7 empieza Diego (T-DOC)",
  "esperado": "Ambas aparecen como error A en la celda exacta.",
  "verif": {
   "ok": true,
   "txt": "A F7: Operaci\xf3n fechada 2026-02-15, fuera del AG 2025. \xb7 A D8: Monto negativo ($ -8.000.000).",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-C09-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir el laboratorio",
    "texto": "Abrir el laboratorio.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C09-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Importar KDM-11",
    "texto": "Importar KDM-11.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C09-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Ver la validaci\xf3n de la matriz",
    "texto": "Ver la validaci\xf3n de la matriz.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C09-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Ambas aparecen como error A en la celda exacta. Resultado obtenido: A F7: Operaci\xf3n fechada 2026-02-15, fuera del AG 2025. \xb7 A D8: Monto negativo ($ -8.000.000)..",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-C10",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-C10 \xb7 Plantilla vieja",
  "perfil": "cliente",
  "resumen": "El cliente usa la plantilla F2 de la versi\xf3n anterior (KDM-14).",
  "ficha": "Caso automatizado NV-C10 \xb7 Novedades \xb7 empieza Mario (C-ADM)",
  "esperado": "Se detecta la versi\xf3n, se rechaza con el enlace a la vigente y no se lee ninguna fila.",
  "verif": {
   "ok": true,
   "txt": "Rechazo con enlace a la vigente: s\xed \xb7 filas le\xeddas: 0",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-C10-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir el laboratorio",
    "texto": "Abrir el laboratorio.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C10-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Cargar KDM-14",
    "texto": "Cargar KDM-14.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C10-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Se detecta la versi\xf3n, se rechaza con el enlace a la vigente y no se lee ninguna fila. Resultado obtenido: Rechazo con enlace a la vigente: s\xed \xb7 filas le\xeddas: 0.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-C11",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-C11 \xb7 Un insumo cargado en la entidad equivocada del grupo",
  "perfil": "firma",
  "resumen": "Un archivo de EMPRESA DEMO era de otra entidad del grupo.",
  "ficha": "Caso automatizado NV-C11 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Se mueve con su RI-nn y su huella; en el origen queda como Movido, no borrado; no se puede mover a otro cliente.",
  "verif": {
   "ok": true,
   "txt": "A otro cliente: bloqueado (1) \xb7 origen: Movido \xb7 destino con la misma huella: s\xed",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-C11-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir los formularios",
    "texto": "Abrir los formularios.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C11-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Intentar moverlo a otro cliente: bloqueado",
    "texto": "Intentar moverlo a otro cliente: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C11-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Moverlo a la entidad del grupo",
    "texto": "Moverlo a la entidad del grupo.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-C11-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Se mueve con su RI-nn y su huella; en el origen queda como Movido, no borrado; no se puede mover a otro cliente. Resultado obtenido: A otro cliente: bloqueado (1) \xb7 origen: Movido \xb7 destino con la misma huella: s\xed.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-D01",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-D01 \xb7 Doble clic en Enviar y en Aprobar",
  "perfil": "firma",
  "resumen": "Con la red lenta llega dos veces el clic de Enviar del F3 y dos veces el de Aprobar C-ARR.",
  "ficha": "Caso automatizado NV-D01 \xb7 Novedades \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Una sola acci\xf3n, una sola entrada en la bit\xe1cora; el segundo env\xedo se ignora sin error.",
  "verif": {
   "ok": true,
   "txt": "F3: Enviado (segundo env\xedo ignorado: 1) \xb7 entradas \"C-ARR aprobada\": 1",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-D01-01",
    "actor": "Mario (C-ADM)",
    "titulo": "Mario env\xeda el F3 con doble clic",
    "texto": "Mario env\xeda el F3 con doble clic.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D01-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "La socia aprueba C-ARR con doble clic",
    "texto": "La socia aprueba C-ARR con doble clic.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D01-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Una sola acci\xf3n, una sola entrada en la bit\xe1cora; el segundo env\xedo se ignora sin error. Resultado obtenido: F3: Enviado (segundo env\xedo ignorado: 1) \xb7 entradas \"C-ARR aprobada\": 1.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-D02",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-D02 \xb7 Dos personas editan la misma secci\xf3n a la vez",
  "perfil": "firma",
  "resumen": "Diego abre una secci\xf3n del documento; mientras la edita, Andr\xe9s guarda la suya.",
  "ficha": "Caso automatizado NV-D02 \xb7 Novedades \xb7 empieza Diego (T-DOC)",
  "esperado": "Al guardar, Diego ve el conflicto con las dos versiones para comparar; lo de Andr\xe9s no se pisa.",
  "verif": {
   "ok": true,
   "txt": "Conflicto mostrado: true \xb7 guardado: \"Texto de Andr\xe9s\" \xb7 lo de Diego para comparar: \"Texto de Diego\"",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-D02-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Abrir la secci\xf3n en el documento",
    "texto": "Abrir la secci\xf3n en el documento.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D02-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Diego abre el editor",
    "texto": "Diego abre el editor.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D02-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Mientras tanto Andr\xe9s guarda su versi\xf3n",
    "texto": "Mientras tanto Andr\xe9s guarda su versi\xf3n.",
    "a": [
     [
      "fill",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D02-04",
    "actor": "Diego (T-DOC)",
    "titulo": "Diego guarda: conflicto",
    "texto": "Diego guarda: conflicto.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D02-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Al guardar, Diego ve el conflicto con las dos versiones para comparar; lo de Andr\xe9s no se pisa. Resultado obtenido: Conflicto mostrado: true \xb7 guardado: \"Texto de Andr\xe9s\" \xb7 lo de Diego para comparar: \"Texto de Diego\".",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-D03",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-D03 \xb7 El documentador se va con tareas abiertas",
  "perfil": "firma",
  "resumen": "Diego se retira de la firma con tareas y encargos a su cargo.",
  "ficha": "Caso automatizado NV-D03 \xb7 Novedades \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "No se desactiva sin reasignar; al reasignar, tareas y encargos pasan completos y Diego pierde el acceso.",
  "verif": {
   "ok": true,
   "txt": "Sin reasignar bloqueado: 1 \xb7 tareas de Diego: 13 > 0 \xb7 encargos a su nombre: 0 \xb7 puede entrar: false",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-D03-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir un encargo y pulsar Retiro",
    "texto": "Abrir un encargo y pulsar Retiro.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D03-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Desactivar sin reasignar: bloqueado",
    "texto": "Desactivar sin reasignar: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D03-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Reasignar al gerente y desactivar",
    "texto": "Reasignar al gerente y desactivar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D03-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: No se desactiva sin reasignar; al reasignar, tareas y encargos pasan completos y Diego pierde el acceso. Resultado obtenido: Sin reasignar bloqueado: 1 \xb7 tareas de Diego: 13 > 0 \xb7 encargos a su nombre: 0 \xb7 puede entrar: false.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-D04",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-D04 \xb7 Cambia la administradora del cliente",
  "perfil": "firma",
  "resumen": "Mario (C-ADM de EMPRESA DEMO) renuncia; Paula toma el rol.",
  "ficha": "Caso automatizado NV-D04 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "No se revoca a Mario sin transferir antes; al transferir, Paula es C-ADM, Mario pierde el acceso, sus invitaciones siguen vigentes y nunca falta administrador.",
  "verif": {
   "ok": true,
   "txt": "Revocar primero: bloqueado (1) \xb7 Paula: C-ADM \xb7 Mario activo: false \xb7 invitaci\xf3n de Mario: Invitado \xb7 administradores activos: 1 \xb7 entradas de Mario en la bit\xe1cora intactas: 0",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-D04-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir los accesos del cliente",
    "texto": "Abrir los accesos del cliente.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D04-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Revocar a Mario primero: bloqueado",
    "texto": "Revocar a Mario primero: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D04-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Transferir el rol a Paula",
    "texto": "Transferir el rol a Paula.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D04-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: No se revoca a Mario sin transferir antes; al transferir, Paula es C-ADM, Mario pierde el acceso, sus invitaciones siguen vigentes y nunca falta administrador. Resultado obtenido: Revocar primero: bloqueado (1) \xb7 Paula: C-ADM \xb7 Mario activo: false \xb7 invitaci\xf3n de Mario: Invitado \xb7 administradores activos: 1 \xb7 entradas de Mario en la bit\xe1cora intactas: 0.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-D05",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-D05 \xb7 Saltarse el orden de los pasos",
  "perfil": "cliente",
  "resumen": "Mario carga el acuse de la DI antes de que la firma emita; el gerente intenta presentar sin C-EMI.",
  "ficha": "Caso automatizado NV-D05 \xb7 Novedades \xb7 empieza Mario (C-ADM)",
  "esperado": "Ambas acciones se bloquean con un mensaje que dice qu\xe9 falta y qui\xe9n lo tiene.",
  "verif": {
   "ok": true,
   "txt": "Portal sin opci\xf3n de acuse: true \xb7 petici\xf3n forzada: bloqueada (\"A\xfan no hay emisi\xf3n aprobada (C-EMI): la tiene Sof\xeda Socia (socia). El acuse se carga despu\xe9s de presentar\") \xb7 DI: Pendiente \xb7 presentar sin C-EMI: bloqueado",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-D05-01",
    "actor": "Mario (C-ADM)",
    "titulo": "El portal de Mario no ofrece cargar acuses antes de la emisi\xf3n",
    "texto": "El portal de Mario no ofrece cargar acuses antes de la emisi\xf3n.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D05-02",
    "actor": "Mario (C-ADM)",
    "titulo": "Aunque la petici\xf3n llegue igual, se bloquea",
    "texto": "Aunque la petici\xf3n llegue igual, se bloquea.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D05-03",
    "actor": "Mario (C-ADM)",
    "titulo": "El gerente intenta presentar sin C-EMI",
    "texto": "El gerente intenta presentar sin C-EMI.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D05-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Ambas acciones se bloquean con un mensaje que dice qu\xe9 falta y qui\xe9n lo tiene. Resultado obtenido: Portal sin opci\xf3n de acuse: true \xb7 petici\xf3n forzada: bloqueada (\"A\xfan no hay emisi\xf3n aprobada (C-EMI): la tiene Sof\xeda Socia (socia). El acuse se carga despu\xe9s de presentar\") \xb7 DI: Pendiente \xb7 presentar sin C-EMI: bloqueado.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-D06",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-D06 \xb7 Aprobar el propio trabajo",
  "perfil": "firma",
  "resumen": "Diego tambi\xe9n tiene rol de Calidad e intenta cerrar un hallazgo sobre su propio encargo.",
  "ficha": "Caso automatizado NV-D06 \xb7 Novedades \xb7 empieza Diego (T-QA)",
  "esperado": "Se bloquea por segregaci\xf3n; el hallazgo sigue Abierto y el intento queda registrado.",
  "verif": {
   "ok": true,
   "txt": "Hallazgo: Abierto \xb7 intento registrado: s\xed",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-D06-01",
    "actor": "Diego (T-QA)",
    "titulo": "Abrir el encargo con el hallazgo",
    "texto": "Abrir el encargo con el hallazgo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D06-02",
    "actor": "Diego (T-QA)",
    "titulo": "Intentar cerrarlo",
    "texto": "Intentar cerrarlo.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D06-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Se bloquea por segregaci\xf3n; el hallazgo sigue Abierto y el intento queda registrado. Resultado obtenido: Hallazgo: Abierto \xb7 intento registrado: s\xed.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-D07",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-D07 \xb7 La sesi\xf3n vence mientras se diligencia",
  "perfil": "cliente",
  "resumen": "Mario escribe parte del F3 y se va 40 minutos; la sesi\xf3n vence.",
  "ficha": "Caso automatizado NV-D07 \xb7 Novedades \xb7 empieza Mario (C-ADM)",
  "esperado": "Lo escrito queda guardado y se recupera al volver; el formulario no se env\xeda incompleto.",
  "verif": {
   "ok": true,
   "txt": "Recuperado: s\xed \xb7 dato guardado: s\xed \xb7 F3: En diligenciamiento",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-D07-01",
    "actor": "Mario (C-ADM)",
    "titulo": "Abrir el F3 y escribir un dato",
    "texto": "Abrir el F3 y escribir un dato.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D07-02",
    "actor": "Mario (C-ADM)",
    "titulo": "Pasan 40 minutos: la sesi\xf3n vence",
    "texto": "Pasan 40 minutos: la sesi\xf3n vence.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D07-03",
    "actor": "Mario (C-ADM)",
    "titulo": "Volver a entrar y abrir el F3",
    "texto": "Volver a entrar y abrir el F3.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D07-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Lo escrito queda guardado y se recupera al volver; el formulario no se env\xeda incompleto. Resultado obtenido: Recuperado: s\xed \xb7 dato guardado: s\xed \xb7 F3: En diligenciamiento.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-D08",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-D08 \xb7 Responder la observaci\xf3n sin corregir el dato",
  "perfil": "firma",
  "resumen": "El gerente observa el campo Contratos del F2; Mario responde \"ya est\xe1\" sin cambiar nada.",
  "ficha": "Caso automatizado NV-D08 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "La observaci\xf3n queda Respondida (no Cerrada), el sistema marca que el dato no cambi\xf3 y el gerente la reabre.",
  "verif": {
   "ok": true,
   "txt": "Marca \"el dato no cambi\xf3\": s\xed \xb7 estado tras reabrir: Abierta",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-D08-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Observar el campo Contratos y devolver",
    "texto": "Observar el campo Contratos y devolver.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D08-02",
    "actor": "Mario (C-ADM)",
    "titulo": "Mario responde sin cambiar el dato",
    "texto": "Mario responde sin cambiar el dato.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D08-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "El gerente ve la marca y reabre",
    "texto": "El gerente ve la marca y reabre.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-D08-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: La observaci\xf3n queda Respondida (no Cerrada), el sistema marca que el dato no cambi\xf3 y el gerente la reabre. Resultado obtenido: Marca \"el dato no cambi\xf3\": s\xed \xb7 estado tras reabrir: Abierta.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-E01",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-E01 \xb7 Los par\xe1metros del a\xf1o estaban mal y hay que reabrirlos",
  "perfil": "firma",
  "resumen": "La UVT 2025 se aprob\xf3 mal digitada; Laura pide la reapertura y la corrige.",
  "ficha": "Caso automatizado NV-E01 \xb7 Novedades \xb7 empieza Laura (T-MET)",
  "esperado": "La lista de impacto aparece antes de aprobar; se marcan los encargos que ganan o pierden una obligaci\xf3n; los presentados no se tocan y solo reciben una alerta; todo queda trazado.",
  "verif": {
   "ok": true,
   "txt": "Sin ver impacto: bloqueado (1) \xb7 10 encargo(s) del AG; 2 cambian. \xb7 DEMO LOG\xcdSTICA pierde: DI \xb7 presentado con alerta y sin cambios: true",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-E01-01",
    "actor": "Laura (T-MET)",
    "titulo": "Laura pide la reapertura y la socia la aprueba",
    "texto": "Laura pide la reapertura y la socia la aprueba.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E01-02",
    "actor": "Laura (T-MET)",
    "titulo": "Laura corrige la UVT",
    "texto": "Laura corrige la UVT.",
    "a": [
     [
      "fill",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E01-03",
    "actor": "Laura (T-MET)",
    "titulo": "La socia aprueba sin ver el impacto: bloqueado",
    "texto": "La socia aprueba sin ver el impacto: bloqueado.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E01-04",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Ver el impacto y aprobar",
    "texto": "Ver el impacto y aprobar.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E01-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: La lista de impacto aparece antes de aprobar; se marcan los encargos que ganan o pierden una obligaci\xf3n; los presentados no se tocan y solo reciben una alerta; todo queda trazado. Resultado obtenido: Sin ver impacto: bloqueado (1) \xb7 10 encargo(s) del AG; 2 cambian. \xb7 DEMO LOG\xcdSTICA pierde: DI \xb7 presentado con alerta y sin cambios: true.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-E02",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-E02 \xb7 Un decreto corre el vencimiento de la DI",
  "perfil": "firma",
  "resumen": "Un decreto [ficticio para la prueba] corre una semana el vencimiento de la DI.",
  "ficha": "Caso automatizado NV-E02 \xb7 Novedades \xb7 empieza Laura (T-MET)",
  "esperado": "Los vencimientos se mueven; programaciones y tareas cambian de fecha sin duplicarse; se avisa a los gerentes.",
  "verif": {
   "ok": true,
   "txt": "EMPRESA DEMO: 2026-09-09 > 2026-09-16 \xb7 tareas 20 > 20 (sin duplicar) \xb7 programaci\xf3n DI: 2026-09-16 \xb7 avisos a gerentes: 9 \xb7 presentado sin mover: 2026-09-18",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-E02-01",
    "actor": "Laura (T-MET)",
    "titulo": "Reabrir el AG 2025",
    "texto": "Reabrir el AG 2025.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E02-02",
    "actor": "Laura (T-MET)",
    "titulo": "Cargar el nuevo calendario (primer d\xeda h\xe1bil 12)",
    "texto": "Cargar el nuevo calendario (primer d\xeda h\xe1bil 12).",
    "a": [
     [
      "fill",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E02-03",
    "actor": "Laura (T-MET)",
    "titulo": "Ver el impacto y aprobar",
    "texto": "Ver el impacto y aprobar.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E02-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Los vencimientos se mueven; programaciones y tareas cambian de fecha sin duplicarse; se avisa a los gerentes. Resultado obtenido: EMPRESA DEMO: 2026-09-09 > 2026-09-16 \xb7 tareas 20 > 20 (sin duplicar) \xb7 programaci\xf3n DI: 2026-09-16 \xb7 avisos a gerentes: 9 \xb7 presentado sin mover: 2026-09-18.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-E03",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-E03 \xb7 El cliente deja de estar obligado",
  "perfil": "firma",
  "resumen": "Con los EEFF corregidos, COMERCIAL EJEMPLO queda por debajo del tope; EMPRESA DEMO tambi\xe9n, pero opera con una JNC.",
  "ficha": "Caso automatizado NV-E03 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Las obligaciones afectadas pasan a No aplica con soporte; el trabajo hecho se conserva; la socia decide; la operaci\xf3n JNC sigue obligando a la DI.",
  "verif": {
   "ok": true,
   "txt": "COMERCIAL EJEMPLO a No aplica: DI, IL, IM (con soporte: true) \xb7 formularios intactos: true \xb7 EMPRESA DEMO sale de: nada (la DI sigue por la JNC)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-E03-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Cargar los EEFF corregidos de COMERCIAL EJEMPLO",
    "texto": "Cargar los EEFF corregidos de COMERCIAL EJEMPLO.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E03-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "La socia reduce el alcance",
    "texto": "La socia reduce el alcance.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E03-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Lo mismo en EMPRESA DEMO, que opera con JNC",
    "texto": "Lo mismo en EMPRESA DEMO, que opera con JNC.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E03-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Las obligaciones afectadas pasan a No aplica con soporte; el trabajo hecho se conserva; la socia decide; la operaci\xf3n JNC sigue obligando a la DI. Resultado obtenido: COMERCIAL EJEMPLO a No aplica: DI, IL, IM (con soporte: true) \xb7 formularios intactos: true \xb7 EMPRESA DEMO sale de: nada (la DI sigue por la JNC).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-E04",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-E04 \xb7 Aparece tarde un vinculado no informado",
  "perfil": "firma",
  "resumen": "Se descubre un pr\xe9stamo con una vinculada en Qatar (JNC) despu\xe9s del arranque.",
  "ficha": "Caso automatizado NV-E04 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Matriz, rango, nodos y paquete DI quedan Desactualizado y C-ARR requiere re-aprobaci\xf3n; si nace una obligaci\xf3n nueva, aparece con su programaci\xf3n.",
  "verif": {
   "ok": true,
   "txt": "INDUSTRIAS MUESTRA: matriz Desactualizado, rango Desactualizado, C-ARR requiere re-aprobaci\xf3n \xb7 DEMO LOG\xcdSTICA gana: IL, IM con programaci\xf3n Programada",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-E04-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Agregar el vinculado en INDUSTRIAS MUESTRA",
    "texto": "Agregar el vinculado en INDUSTRIAS MUESTRA.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E04-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Lo mismo en DEMO LOG\xcdSTICA, que no ten\xeda IL",
    "texto": "Lo mismo en DEMO LOG\xcdSTICA, que no ten\xeda IL.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E04-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Matriz, rango, nodos y paquete DI quedan Desactualizado y C-ARR requiere re-aprobaci\xf3n; si nace una obligaci\xf3n nueva, aparece con su programaci\xf3n. Resultado obtenido: INDUSTRIAS MUESTRA: matriz Desactualizado, rango Desactualizado, C-ARR requiere re-aprobaci\xf3n \xb7 DEMO LOG\xcdSTICA gana: IL, IM con programaci\xf3n Programada.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-E05",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-E05 \xb7 El cliente cambia de raz\xf3n social",
  "perfil": "firma",
  "resumen": "TECNOLOG\xcdA SIMULADA S.A.S. pasa a llamarse TECNOLOG\xcdA SIMULADA HOLDING S.A.S. con el mismo NIT, despu\xe9s de publicar la versi\xf3n 1.",
  "ficha": "Caso automatizado NV-E05 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Lo publicado conserva el nombre de su fecha; lo nuevo usa el nombre nuevo; el historial muestra el cambio.",
  "verif": {
   "ok": true,
   "txt": "Versi\xf3n 1 a nombre de: TECNOLOG\xcdA SIMULADA S.A.S. \xb7 versi\xf3n 2 a nombre de: TECNOLOG\xcdA SIMULADA HOLDING S.A.S. \xb7 nombres anteriores: 1",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-E05-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Cambiar la raz\xf3n social",
    "texto": "Cambiar la raz\xf3n social.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E05-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir la versi\xf3n 2",
    "texto": "Abrir la versi\xf3n 2.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E05-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "La socia aprueba y el gerente publica",
    "texto": "La socia aprueba y el gerente publica.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E05-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Lo publicado conserva el nombre de su fecha; lo nuevo usa el nombre nuevo; el historial muestra el cambio. Resultado obtenido: Versi\xf3n 1 a nombre de: TECNOLOG\xcdA SIMULADA S.A.S. \xb7 versi\xf3n 2 a nombre de: TECNOLOG\xcdA SIMULADA HOLDING S.A.S. \xb7 nombres anteriores: 1.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-E06",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-E06 \xb7 Un festivo nuevo mueve un vencimiento",
  "perfil": "firma",
  "resumen": "Se declara d\xeda c\xedvico el 15 de septiembre de 2026 [ficticio para la prueba].",
  "ficha": "Caso automatizado NV-E06 \xb7 Novedades \xb7 empieza Laura (T-MET)",
  "esperado": "Los vencimientos que contaban ese d\xeda se corren un d\xeda h\xe1bil y la holgura se recalcula; los anteriores no cambian.",
  "verif": {
   "ok": true,
   "txt": "EMPRESA DEMO (9 sep): 2026-09-09 > 2026-09-09 \xb7 TECNOLOG\xcdA SIMULADA: 2026-09-16 > 2026-09-17 \xb7 holgura 8 > 9",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-E06-01",
    "actor": "Laura (T-MET)",
    "titulo": "Reabrir el AG 2025",
    "texto": "Reabrir el AG 2025.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E06-02",
    "actor": "Laura (T-MET)",
    "titulo": "Agregar el festivo",
    "texto": "Agregar el festivo.",
    "a": [
     [
      "fill",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E06-03",
    "actor": "Laura (T-MET)",
    "titulo": "Ver el impacto y aprobar",
    "texto": "Ver el impacto y aprobar.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-E06-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Los vencimientos que contaban ese d\xeda se corren un d\xeda h\xe1bil y la holgura se recalcula; los anteriores no cambian. Resultado obtenido: EMPRESA DEMO (9 sep): 2026-09-09 > 2026-09-09 \xb7 TECNOLOG\xcdA SIMULADA: 2026-09-16 > 2026-09-17 \xb7 holgura 8 > 9.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-F01",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-F01 \xb7 La DIAN rechaza el XML 1125",
  "perfil": "firma",
  "resumen": "A cuatro d\xedas h\xe1biles del vencimiento, la DIAN rechaza el XML de TECNOLOG\xcdA SIMULADA (KDM-12).",
  "ficha": "Caso automatizado NV-F01 \xb7 Novedades \xb7 empieza Diego (T-DOC)",
  "esperado": "La DI no pasa a Presentada; los errores salen por casilla con enlace a la celda; se cuentan los intentos y cada XML queda con su respuesta; el sem\xe1foro pasa a rojo.",
  "verif": {
   "ok": true,
   "txt": "Errores por casilla: s\xed \xb7 enlace a la celda D2 \xb7 sem\xe1foro tras el rechazo: rojo \xb7 intentos: RECHAZADO, EXITOSO \xb7 DI: Pendiente",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-F01-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Cargar la respuesta RECHAZADO",
    "texto": "Cargar la respuesta RECHAZADO.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-F01-02",
    "actor": "Diego (T-DOC)",
    "titulo": "Ir a la celda del primer error",
    "texto": "Ir a la celda del primer error.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-F01-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Corregir, regenerar y reintentar",
    "texto": "Corregir, regenerar y reintentar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-F01-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: La DI no pasa a Presentada; los errores salen por casilla con enlace a la celda; se cuentan los intentos y cada XML queda con su respuesta; el sem\xe1foro pasa a rojo. Resultado obtenido: Errores por casilla: s\xed \xb7 enlace a la celda D2 \xb7 sem\xe1foro tras el rechazo: rojo \xb7 intentos: RECHAZADO, EXITOSO \xb7 DI: Pendiente.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-F02",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-F02 \xb7 La firma electr\xf3nica del cliente est\xe1 vencida",
  "perfil": "firma",
  "resumen": "El worker corre tres d\xedas h\xe1biles antes del vencimiento de EMPRESA DEMO; Mario no marca la tarea.",
  "ficha": "Caso automatizado NV-F02 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "La tarea \"Verificar RUT e IFE\" se crea 3 d\xedas h\xe1biles antes; si no se marca, escala a la socia y la exposici\xf3n se ve en la cartera.",
  "verif": {
   "ok": true,
   "txt": "Tarea creada el 2026-09-04 (3 d\xedas h\xe1biles antes del 2026-09-09) \xb7 escalada a: Sof\xeda Socia \xb7 exposici\xf3n en la cartera: s\xed",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-F02-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Correr el worker el d\xeda de la tarea",
    "texto": "Correr el worker el d\xeda de la tarea.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-F02-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Nadie la marca: avanza un d\xeda",
    "texto": "Nadie la marca: avanza un d\xeda.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-F02-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Ver la cartera",
    "texto": "Ver la cartera.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-F02-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: La tarea \"Verificar RUT e IFE\" se crea 3 d\xedas h\xe1biles antes; si no se marca, escala a la socia y la exposici\xf3n se ve en la cartera. Resultado obtenido: Tarea creada el 2026-09-04 (3 d\xedas h\xe1biles antes del 2026-09-09) \xb7 escalada a: Sof\xeda Socia \xb7 exposici\xf3n en la cartera: s\xed.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-F03",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-F03 \xb7 Acuse que no corresponde",
  "perfil": "cliente",
  "resumen": "Mario carga como acuse del F120 un archivo de otro NIT, otro a\xf1o y otro formulario (KDM-13).",
  "ficha": "Caso automatizado NV-F03 \xb7 Novedades \xb7 empieza Mario (C-ADM)",
  "esperado": "Se comparan NIT, a\xf1o y formulario con la obligaci\xf3n; se rechaza con el motivo y la DI no cambia de estado.",
  "verif": {
   "ok": true,
   "txt": "Motivo: NIT 999000077 (la obligaci\xf3n es del 999000001); a\xf1o 2024 (la obligaci\xf3n es del 2025); formulario 110 (se espera el 120) \xb7 DI: Pendiente",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-F03-01",
    "actor": "Mario (C-ADM)",
    "titulo": "Abrir el encargo",
    "texto": "Abrir el encargo.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-F03-02",
    "actor": "Mario (C-ADM)",
    "titulo": "Cargar el archivo de acuse",
    "texto": "Cargar el archivo de acuse.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-F03-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Se comparan NIT, a\xf1o y formulario con la obligaci\xf3n; se rechaza con el motivo y la DI no cambia de estado. Resultado obtenido: Motivo: NIT 999000077 (la obligaci\xf3n es del 999000001); a\xf1o 2024 (la obligaci\xf3n es del 2025); formulario 110 (se espera el 120) \xb7 DI: Pendiente.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-F04",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-F04 \xb7 Llega un requerimiento de la DIAN despu\xe9s de presentado",
  "perfil": "firma",
  "resumen": "La DIAN notifica a FARMA DEMOSTRATIVA un requerimiento ordinario sobre el IL ya presentado.",
  "ficha": "Caso automatizado NV-F04 \xb7 Novedades \xb7 empieza Sof\xeda (T-SOC)",
  "esperado": "Nace un encargo de atenci\xf3n con plazo y tarea; el expediente original queda congelado; la correcci\xf3n usa la tarifa posterior al requerimiento.",
  "verif": {
   "ok": true,
   "txt": "Encargo de atenci\xf3n: ENC-25-008-R1 con plazo 2026-10-15 y 1 tarea \xb7 expediente congelado (cambio bloqueado: 1) \xb7 correcci\xf3n con tarifa: req (voluntaria deshabilitada: true)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-F04-01",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Registrar el requerimiento sobre el IL",
    "texto": "Registrar el requerimiento sobre el IL.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-F04-02",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Intentar cambiar el expediente: bloqueado",
    "texto": "Intentar cambiar el expediente: bloqueado.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-F04-03",
    "actor": "Sof\xeda (T-SOC)",
    "titulo": "Abrir la correcci\xf3n del IL",
    "texto": "Abrir la correcci\xf3n del IL.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-F04-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Nace un encargo de atenci\xf3n con plazo y tarea; el expediente original queda congelado; la correcci\xf3n usa la tarifa posterior al requerimiento. Resultado obtenido: Encargo de atenci\xf3n: ENC-25-008-R1 con plazo 2026-10-15 y 1 tarea \xb7 expediente congelado (cambio bloqueado: 1) \xb7 correcci\xf3n con tarifa: req (voluntaria deshabilitada: true).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-G01",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-G01 \xb7 El worker estuvo ca\xeddo diez d\xedas",
  "perfil": "firma",
  "resumen": "El worker no corri\xf3 del 15 al 25 de julio; al volver, varias programaciones est\xe1n vencidas.",
  "ficha": "Caso automatizado NV-G01 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Cada disparo vencido sale una sola vez, marcado tard\xedo con su fecha; lo que ya no tiene sentido (la etapa pas\xf3) se ofrece para omitir; correrlo otra vez no duplica.",
  "verif": {
   "ok": true,
   "txt": "Disparos tard\xedos: 3 de 3 (T-PT-0021 le tocaba 2026-07-19, T-PT-0022 le tocaba 2026-07-23, T-PT-0023 le tocaba 2026-07-24) \xb7 omitido: Omitida \xb7 ofrecido: Por revisar \xb7 segunda corrida: 0 tareas nuevas",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-G01-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Correr el worker al volver",
    "texto": "Correr el worker al volver.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-G01-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Omitir el disparo que ya no aplica",
    "texto": "Omitir el disparo que ya no aplica.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-G01-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Correr el worker otra vez",
    "texto": "Correr el worker otra vez.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-G01-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Cada disparo vencido sale una sola vez, marcado tard\xedo con su fecha; lo que ya no tiene sentido (la etapa pas\xf3) se ofrece para omitir; correrlo otra vez no duplica. Resultado obtenido: Disparos tard\xedos: 3 de 3 (T-PT-0021 le tocaba 2026-07-19, T-PT-0022 le tocaba 2026-07-23, T-PT-0023 le tocaba 2026-07-24) \xb7 omitido: Omitida \xb7 ofrecido: Por revisar \xb7 segunda corrida: 0 tareas nuevas.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-G02",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-G02 \xb7 Un flujo se dispara dos veces",
  "perfil": "firma",
  "resumen": "Tras un error de red, el disparo del flujo de DEMO ZONA FRANCA se reintenta sin saber que el primero s\xed lleg\xf3.",
  "ficha": "Caso automatizado NV-G02 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "Sale una sola tarea; la llave es encargo + obligaci\xf3n + programaci\xf3n.",
  "verif": {
   "ok": true,
   "txt": "Tareas de la DI: 1 \xb7 reintentos absorbidos: 1 \xb7 llave: enc-9|DI|pg-enc-9-DI",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-G02-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Disparar la programaci\xf3n",
    "texto": "Disparar la programaci\xf3n.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-G02-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Se pierde la respuesta y el disparo se reintenta",
    "texto": "Se pierde la respuesta y el disparo se reintenta.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-G02-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: Sale una sola tarea; la llave es encargo + obligaci\xf3n + programaci\xf3n. Resultado obtenido: Tareas de la DI: 1 \xb7 reintentos absorbidos: 1 \xb7 llave: enc-9|DI|pg-enc-9-DI.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-G03",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-G03 \xb7 Alguien archiva la tarea que cre\xf3 el flujo",
  "perfil": "firma",
  "resumen": "Un usuario archiva en el tablero la tarjeta de EMPRESA DEMO.",
  "ficha": "Caso automatizado NV-G03 \xb7 Novedades \xb7 empieza Andr\xe9s (T-GER)",
  "esperado": "El encargo muestra la alerta de tarea archivada; restaurar la devuelve con su historial; nunca se borra.",
  "verif": {
   "ok": true,
   "txt": "En el tablero tras archivar: false \xb7 la tarea sigue existiendo: true \xb7 restaurada con historial: true \xb7 de vuelta en el tablero: true",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-G03-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir la tarea en el tablero y archivarla",
    "texto": "Abrir la tarea en el tablero y archivarla.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-G03-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Abrir el encargo: alerta",
    "texto": "Abrir el encargo: alerta.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-G03-03",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Restaurarla",
    "texto": "Restaurarla.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-G03-04",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: El encargo muestra la alerta de tarea archivada; restaurar la devuelve con su historial; nunca se borra. Resultado obtenido: En el tablero tras archivar: false \xb7 la tarea sigue existiendo: true \xb7 restaurada con historial: true \xb7 de vuelta en el tablero: true.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-G04",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-G04 \xb7 La IA no responde o inventa una cifra",
  "perfil": "firma",
  "resumen": "El proveedor de IA agota el tiempo; en el segundo intento el borrador del 2.2 trae una cifra sin fuente.",
  "ficha": "Caso automatizado NV-G04 \xb7 Novedades \xb7 empieza Diego (T-DOC)",
  "esperado": "El error no deja el nodo a medias; la cifra queda marcada y bloquea aprobar; cada intento queda en AiUsageLog.",
  "verif": {
   "ok": true,
   "txt": "Tras el error el nodo qued\xf3 igual: true \xb7 AiUsageLog: Tiempo agotado, Borrador con cifra sin fuente \xb7 2.2 En revisi\xf3n (aprobar bloqueado por la marca)",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-G04-01",
    "actor": "Diego (T-DOC)",
    "titulo": "Guardar el F-C3",
    "texto": "Guardar el F-C3.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-G04-02",
    "actor": "Diego (T-DOC)",
    "titulo": "El proveedor de IA va a fallar",
    "texto": "El proveedor de IA va a fallar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-G04-03",
    "actor": "Diego (T-DOC)",
    "titulo": "Pedir el borrador del 2.2: error",
    "texto": "Pedir el borrador del 2.2: error.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-G04-04",
    "actor": "Diego (T-DOC)",
    "titulo": "Reintentar, aceptar e intentar aprobar",
    "texto": "Reintentar, aceptar e intentar aprobar.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-G04-05",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: El error no deja el nodo a medias; la cifra queda marcada y bloquea aprobar; cada intento queda en AiUsageLog. Resultado obtenido: Tras el error el nodo qued\xf3 igual: true \xb7 AiUsageLog: Tiempo agotado, Borrador con cifra sin fuente \xb7 2.2 En revisi\xf3n (aprobar bloqueado por la marca).",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 },
 {
  "id": "cNV-G05",
  "tipo": "caso",
  "grupo": "Novedades",
  "titulo": "NV-G05 \xb7 Una subida grande falla a la mitad",
  "perfil": "cliente",
  "resumen": "La conexi\xf3n se cae al 50 % de los EEFF de 60 MB.",
  "ficha": "Caso automatizado NV-G05 \xb7 Novedades \xb7 empieza Mario (C-ADM)",
  "esperado": "No queda un archivo incompleto cargado; la subida se reanuda y la huella se verifica al final.",
  "verif": {
   "ok": true,
   "txt": "Con el corte: archivos 0, campo vac\xedo \xb7 reanudada desde 30 MB \xb7 huella verificada: true \xb7 archivos al final: 1",
   "errs": []
  },
  "pasos": [
   {
    "cap": "cNV-G05-01",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Subir el archivo y cortar la conexi\xf3n",
    "texto": "Subir el archivo y cortar la conexi\xf3n.",
    "a": [
     [
      "look",
      1
     ]
    ]
   },
   {
    "cap": "cNV-G05-02",
    "actor": "Andr\xe9s (T-GER)",
    "titulo": "Reanudar",
    "texto": "Reanudar.",
    "a": [
     [
      "click",
      1
     ]
    ]
   },
   {
    "cap": "cNV-G05-03",
    "actor": "Verificaci\xf3n",
    "titulo": "Veredicto: CUMPLE",
    "texto": "Resultado esperado: No queda un archivo incompleto cargado; la subida se reanuda y la huella se verifica al final. Resultado obtenido: Con el corte: archivos 0, campo vac\xedo \xb7 reanudada desde 30 MB \xb7 huella verificada: true \xb7 archivos al final: 1.",
    "a": [
     [
      "look",
      1
     ]
    ],
    "veredicto": "CUMPLE"
   }
  ]
 }
];
