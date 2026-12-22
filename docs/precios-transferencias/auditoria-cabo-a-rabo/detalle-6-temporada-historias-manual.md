# Auditoria 6 - Manual simulado de Precios de Transferencia: el manual es la simulacion?

Fecha de la auditoria: 2026-12-21. Solo lectura sobre el repo y el vault; sin git y sin navegador.

**Que se reviso.** La temporada `t1` (124 pasos), las historias `h1` a `h16` (220 pasos), sus frases de `porque.js`, las secciones generales de `manual/index.html` (inicio, que son, conceptos, glosario, el ano y roles, recorrido, preguntas frecuentes, reglas, cobertura, matriz de resultados, pendientes) y la cobertura frente a la nota 10 del vault.

**Contra que.** El texto de cada paso (`manual/js/historias.js`), la pantalla congelada de ese paso (`manual/capturas/*.html`, pasada a texto; cabecera "Hoy: dd/mm/aaaa - Viendo como: ..."), la bitacora del encargo en `t1-120`, el codigo de la maqueta (`maqueta/js/*.js`) y las notas 06, 09, 10, 13 y 15 del vault.

**Convenciones.** `t1[66]` = paso 66 de la temporada; `t1-066` = su captura. "PQ" = frase de `porque.js` del paso. En las capturas de pasos que "llenan" algo, la pantalla es la de antes de la accion; el resultado se ve en la captura siguiente. Las citas del vault sustituyen el nombre de la firma por "la firma".

**Reconocido antes.** `AUDITORIA-SIMULACIONES.md` solo dice, como "pendiente menor", que la temporada y las historias del manual "no pasan por este auditor". Ningun hallazgo de abajo figura alli, salvo S6-08 (el mismo defecto se declara corregido en el caso G02, pero sigue vivo en la historia h10). Ese mismo documento enumera mal las compuertas (act. 9: "C-ADM, C-ARR, C-COL, C-EMI, C-EXT"; la nota 10 tiene C-ARR, C-AM, C-EXT y C-EMI).

---

## 1. Linea de tiempo de la temporada t1 (ENC-25-014 - EXPORTADORA DEMO S.A.S. - NIT 999.000.022-7 - vence 10/09/2026)

| Etapa | Pasos | Fecha simulada (hora de la bitacora) | Actor | Estado del encargo al cerrar la etapa |
|---|---|---|---|---|
| Parametros y biblioteca | 1-2 | 15/07/2026 (miercoles) | Socia, Metodologia | Sin encargo; AG 2025 aprobado, biblioteca v3 |
| Alta de cliente y encargo | 3-14 | 15/07/2026 08:00 | Gerente | Borrador; obligaciones DI, IL, IM, CbC; disparos programados 12/06, 27/06, 12/07 (ya pasados) y 15/11 |
| Activacion y tablero | 15-21 | 15/07/2026 08:03-08:15 | Socia, Gerente | Activo; 3 flujos disparados al activar (DI, IL, IM); invitacion de 72 h |
| Programacion y worker | 22-23 | 15/07 -> 25/07/2026 (+10 dias) | Gerente, Sistema | Sin cambio para este encargo (el flujo CbC sigue programado para el 15/11) |
| Primer ingreso del cliente | 24-34 | 25/07/2026 (sabado) 08:00-08:09 | Cliente, Gerente | Insumos del cliente; invitacion reenviada, MFA, colaboradora invitada |
| Formularios del cliente | 35-54 | 25/07/2026 08:12-08:54 | Cliente | F1, F6, MAT, F4, F2, F3 enviados (F5 No aplica) |
| Revision y arranque | 55-65 | 25/07/2026 08:57-09:42 | Gerente, Cliente, Socia | C-ARR aprobada "con 1 brecha(s) declarada(s)"; pasa a Analisis |
| Grupo, matriz y 1125 | 66-76 | 25/07/2026 09:45-10:24 | Documentador | "C-AM" en verde sola; paquete 1125 generado 10:21 |
| Comparables, rango, F-C3, JNC | 77-85 | 25/07/2026 10:27-10:54 | Documentador | "C-EXT" en verde sola; paquete Desactualizado desde las 10:27 |
| Documento | 86-95 | 25/07/2026 10:57-11:15 | Documentador | Candidato (11:15) |
| Calidad y correccion | 96-109 | 25/07/2026 11:21-12:06 | Calidad, Socia, Documentador | Hallazgo A abierto y cerrado; Candidato otra vez (11:57); paquete regenerado (12:03) |
| Emision y publicacion | 110-113 | 25/07/2026 12:09-12:12 | Socia, Gerente | C-EMI aprobada; version 1 publicada (4 archivos) |
| Descarga y acuses | 114-119 | 25/07/2026 12:15-12:52 | Cliente | Acuses de DI, IL, IM y CbC; encargo Presentado |
| Cierre de la historia | 120-124 | 25/07/2026 | Gerente, Socia, Calidad | Presentado, 47 dias antes del vencimiento |

De los 124 pasos, 22 ocurren el 15/07/2026 y 102 el 25/07/2026. La bitacora tiene 98 eventos; los del 25/07 van de las 08:00 a las 12:52 con 3 minutos entre uno y otro.

---

## 2. Hallazgos

### 2.1 Indice

| ID | Clase | Sev. | Titulo | Donde |
|---|---|---|---|---|
| S6-01 | H2 | A | Toda la temporada despues del paso 23 ocurre un sabado, en menos de cinco horas | t1[24-124] |
| S6-02 | H2 | A | El informe maestro queda "Presentado" sin haberse elaborado ni publicado | t1[11], t1[113], t1[119] |
| S6-03 | H2/H3 | A | Pais por pais: una entidad que solo notifica tiene vencimiento, flujo y acuse propios, cargado cinco meses antes | t1[41], t1[22], t1[119] |
| S6-04 | H1/H2 | A | Las compuertas C-AM y C-EXT no son las de la nota 10 y nadie las aprueba; los "por que" afirman lo contrario | t1[66-67], t1[74], t1[77-83], h8, h10[14] |
| S6-05 | H2 | A | El organigrama que el cliente declaro inexistente aparece "por correo" y lo sube la firma | t1[39-40], t1[65], t1[67] |
| S6-06 | H2/H3 | A | El prestamo: prestamista distinto en el F4 y en la matriz, sujecion que cambia sin decirlo y operacion que nadie analiza | t1[43], t1[48], t1[70-72], t1[82] |
| S6-07 | H2 | A | h10: la socia llena el F-C3 del encargo y enseguida aprueba la emision; el documento ya era Candidato sin F-C3 | h10[10], h10[13-15] |
| S6-08 | H2/H3 | A | h11: el reloj retrocede, la cartera pierde el encargo recien presentado y el texto no coincide con la pantalla | h11[10-16] |
| S6-09 | H2 | B | El encargo nace despues de las fechas de disparo de la propia firma y el worker de "10 dias" no dispara nada suyo | t1[12], t1[22-23] |
| S6-10 | H2 | B | El hallazgo A de calidad se evidencia con un soporte que no tiene que ver | t1[96-98] |
| S6-11 | H2 | B | El documento llega a Candidato dos veces con el paquete de la declaracion Desactualizado | t1[78], t1[95], t1[106-107] |
| S6-12 | H1 | B | Diez secciones "aprobadas una por una" que la bitacora no registra | t1[92], t1-120 |
| S6-13 | H3 | B | "Cuatro formularios" en el texto, seis en la pantalla, "6 de 4" en el pulso | t1 resumen, t1[62], t1[65] |
| S6-14 | H1 | B | Reglas citadas con el numero equivocado, en pasos y en la tabla de reglas del manual | t1[41], t1[50], t1[55], t1[88], manual sec. Reglas |
| S6-15 | H1/H3 | B | h2: codigo de encargo, conteos, codigos de formulario, motivo de la sujecion y actor no coinciden con la pantalla | h2[3], [11], [13], [19-20] |
| S6-16 | H2 | B | h5: el gerente cierra la observacion y acepta la MAT aunque el dato no cambio | h5[13] |
| S6-17 | H2 | B | h6: el estado inicial (MAT "Enviado" con un obligatorio vacio) no se puede alcanzar | h6[1] |
| S6-18 | H2 | B | Metodologia publica sola una version de la biblioteca; la nota 10 exige aprobacion del socio | h2[2-3], h12[4-5] |
| S6-19 | H2/H3 | B | h15: informe maestro redactado y aprobado sin arranque, y una notificacion que contradice quien presenta | h15[1-3], h15[9-13] |
| S6-20 | H2 | B | El resultado queda fuera del rango con un ajuste de $ 126 millones y nadie lo decide ni se lo dice al cliente | t1[80], t1[102-113] |
| S6-21 | H1/H3 | B | Manual general: calendario, actores, severidades y lista por rol que no cuadran con el vault ni con la simulacion | manual sec. Conceptos, sec. Glosario, sec. El ano, sec. Reglas |
| S6-22 | H3 | C | Menores: "null.o habil", orden de la bitacora, F5 "enviado", narraciones duplicadas, README desfasado | varios |

### 2.2 Detalle

#### S6-01 - H2 - A - Toda la temporada despues del paso 23 ocurre un sabado, en menos de cinco horas

- **Evidencia (pantalla).** Cabecera de las capturas `t1-023` a `t1-124`: "Hoy: 25/07/2026" (sabado). Bitacora en `t1-120`: "25/07/2026 - 08:15 ... F1 - Analisis funcional enviado", "09:42 ... Compuerta C-ARR aprobada", "11:15 ... Documento en Candidato", "12:09 ... Emision aprobada por Sofia Socia (C-EMI)", "12:52 ... Todas las obligaciones con acuse: el encargo pasa a Presentado".
- **Evidencia (manual y vault).** `manual/index.html`, seccion "El ano de un encargo": "Junio a julio | ... El cliente llena los formularios", "Julio a agosto | Matriz de operaciones, analisis economico", "Agosto | Calidad revisa", "Septiembre de 2026 | Vencen DI, IL e IM ... Se presenta". Nota 06 sec. 6 del vault: recoleccion abril a junio, elaboracion julio a agosto, presentacion del 9 al 22 de septiembre.
- **Por que es un hueco.** Ningun paso avanza el reloj despues del 23. El cliente diligencia seis formularios, la firma los revisa, analiza, redacta, corrige un hallazgo, emite, publica y el cliente presenta ante la DIAN y carga cuatro acuses en la misma manana de un dia no habil. Los recordatorios 7/3/1 y el hito RUT/IFE nunca llegan a ocurrir. Quien lea la temporada como "el ano de un encargo" recibe una duracion falsa, y la propia tabla del manual la desmiente.
- **Arreglo.** Insertar avances de reloj entre etapas (insumos, arranque, elaboracion, calidad, entrega, presentacion) y dejar la presentacion en la ventana de septiembre; o, si se mantiene comprimida, decirlo en el resumen de `t1` y en la seccion de cobertura.

#### S6-02 - H2 - A - El informe maestro queda "Presentado" sin haberse elaborado ni publicado

- **Evidencia (obligacion).** `t1-014`: tarjeta "IM - Informe maestro - Obligado a IL y pertenece a grupo multinacional"; bitacora 15/07 08:09: "Programador disparo FLW-PT-IM: tarea T-PT-0030".
- **Evidencia (lo que se entrega).** Bitacora 12:12: "Version 1 publicada por Andres Gerente: 4 archivo(s)". `t1-114` lista los cuatro: "Informe local ENC-25-014 (Word)", "(PDF)", "Matriz y rango ENC-25-014 (Excel)", "Paquete DI 1125 ENC-25-014". `maqueta/js/doc.js:249-252` (`pubDe`) nunca publica un informe maestro. Ningun paso de `t1` abre la pestana "Maestro y CbC".
- **Evidencia (el cierre).** Bitacora 12:46: "Acuse de IM cargado por Nicolas Exportador: 9100123458". `t1[119]`: "Registra los acuses del informe local y de las demas obligaciones. Con todos los acuses, el encargo queda Presentado."
- **Por que es un hueco.** El cliente carga el acuse de un documento que la firma nunca redacto, aprobo ni le entrego. Falta el tramo completo sin el cual el acuse es imposible, y el sistema lo deja pasar: ni C-EMI ni la publicacion ni la carga del acuse comprueban que el informe maestro exista.
- **Arreglo.** Llevar el informe maestro por la temporada (los cinco bloques de h15, su aprobacion y su publicacion) y condicionar el acuse de cada obligacion a que su entregable este publicado.

#### S6-03 - H2/H3 - A - Pais por pais: una entidad que solo notifica tiene vencimiento, flujo y acuse propios, cargado cinco meses antes

- **Evidencia (solo notifica).** `t1[41]`: "quedan por debajo, asi que solo hay notificacion si el grupo presenta en otro pais". Pantalla del F6 (`t1-039`): "Para la notificacion (F120 casillas 37-44; RN-PT-15)". h15-01: "notifica en las casillas 37 a 44 del formulario 120".
- **Evidencia (se trata como obligacion aparte).** `t1-022`: "CbC Pais por pais | FLW-PT-CBC | 15/12/2026 | 30 | 15/11/2026 en 123 d | Programada". `t1-014`: "[x] CbC exigido por ley". Bitacora 25/07 12:49: "Acuse de CbC cargado por Nicolas Exportador: 9100123459"; `t1-119`: "CbC - Acuse DIAN 9100123459 ... Notificada".
- **Evidencia (vault).** Nota 10 sec. 6: "CbC (si es matriz/sustituta) | 10.o dia habil de diciembre | Tarea aparte". Nota 06: la notificacion va con la declaracion informativa (casillas 37 a 44).
- **Por que es un hueco.** La notificacion viaja dentro del formulario 120: no tiene vencimiento en diciembre ni acuse distinto del de la DI. La maqueta le inventa una fecha (15/12/2026), un flujo que aun no se ha disparado (15/11/2026) y un numero de acuse cargado el 25/07/2026. El manual repite el error en "El ano de un encargo": "Diciembre de 2026 | Vence el pais por pais (CbC): informe o notificacion".
- **Arreglo.** Para la entidad que notifica, no crear obligacion con vencimiento propio: mostrar "notificada con la DI" al cargar el acuse de la declaracion. Reservar vencimiento de diciembre, flujo y acuse para matriz o sustituta que presenta.

#### S6-04 - H1/H2 - A - Las compuertas C-AM y C-EXT no son las de la nota 10 y nadie las aprueba; los "por que" afirman lo contrario

- **Evidencia (vault).** Nota 15: "C-ARR, C-AM, C-EXT, C-EMI | Compuertas del proceso [de la firma]: arranque, archivo maestro, consultas externas, emision". Nota 10: "<<C-AM si alcance incluye IM: insumos del grupo suficientes>>" y "<<C-EXT si se requieren consultas externas: socio o gerente autoriza>>".
- **Evidencia (maqueta).** `maqueta/js/ficha.js:12-23`: "C-AM - Matriz y sujecion ... 'Matriz sin errores bloqueantes'" y "C-EXT - Analisis economico", las dos calculadas solas, sin aprobador. `t1-074`: C-AM en verde al asignar el indicador. `t1-083`: "F-C3 guardado: C-EXT en verde".
- **Evidencia (texto).** PQ `t1[83]`: "eso es lo que la nota 10 pide para autorizar el analisis externo". `t1[66]`: "La compuerta C-AM no abrira hasta tenerlas (RN-PT-33)". PQ `h10[14]`: "sin C-EXT no hay C-EMI". Manual, glosario: "Las cuatro compuertas: arranque (insumos completos), matriz sin errores, analisis economico justificado y emision aprobada por el socio".
- **Evidencia (pantalla del paso).** En `t1-066` y `t1-067` el motivo que la pantalla da para C-AM es "1 error(es) A en la matriz (V1/R1125)", no la RN-PT-33 que cita el texto; pasa a "Matriz sin errores bloqueantes" en `t1-074` sin que nadie la apruebe.
- **Evidencia (orden).** `t1[77-78]`: Diego importa "10 comparables ... de la base comercial" a las 10:30 con "la compuerta C-EXT ... pendiente"; C-EXT pasa a verde a las 10:36. La consulta externa ocurre antes de la compuerta que debia autorizarla, y nadie la autoriza.
- **Por que es un hueco.** Dos de las cuatro compuertas llevan el nombre de la nota 10 y hacen otra cosa. Desaparecen dos decisiones humanas (la del socio sobre los insumos del grupo y la de socio o gerente sobre las consultas externas) y el "por que" le atribuye a la nota 10 una definicion que la nota no trae. La PQ de `t1` declara que la temporada sigue las "compuertas C-ARR, C-AM, C-EXT y C-EMI" de la nota 10.
- **Arreglo.** Decidir cual manda. Si manda el vault: C-AM la aprueba el socio cuando el alcance incluye informe maestro y C-EXT es una autorizacion previa a importar comparables. Si manda la maqueta: renombrar las dos comprobaciones automaticas, corregir glosario, conceptos y las tres PQ, y registrar la decision en el vault.

#### S6-05 - H2 - A - El organigrama que el cliente declaro inexistente aparece "por correo" y lo sube la firma

- **Evidencia.** `t1[39]`: "El grupo no tiene un organigrama formal: en vez de adjuntar, pulsa "No existe: declarar brecha"". Bitacora 09:42: "Compuerta C-ARR aprobada por Sofia Socia con 1 brecha(s) declarada(s)". `t1[67]`: "adjunta el organigrama que el cliente entrego por correo para cerrar la brecha del F6". Bitacora 09:51: "Archivo organigrama-grupo.pdf cargado por Diego Documentador: RI-06".
- **Por que es un hueco.** Nueve minutos despues de aprobar el arranque con la brecha "no existe", el documento existe. Llega por correo, que es justo lo que el portal viene a sustituir (nota 09 sec. 1), y lo carga la firma en nombre del cliente, sin declaracion de veracidad ni cierre de la brecha en el F6. La compuerta se desbloquea con un archivo que contradice lo que el cliente firmo.
- **Arreglo.** O el cliente no declara brecha y adjunta el organigrama en el F6; o la brecha se mantiene y el grupo se soporta con otro documento (certificado de composicion accionaria) que el cliente carga en el portal al reabrirle el campo.

#### S6-06 - H2/H3 - A - El prestamo: prestamista distinto en el F4 y en la matriz, sujecion que cambia sin decirlo y operacion que nadie analiza

- **Evidencia (dos prestamistas).** F4 del cliente, `t1-048`: "Vinculado prestamista * [Exportadora Demo Inc.]", "Principal del prestamo * [4400000000]". Plantilla MAT del mismo cliente, `t1-043`: "42 Intereses sobre prestamos | Exportadora Demo Holdings Ltd. | $ 300.000.000" (Bahamas, JNC). El gerente acepta los dos formularios (09:21 y 09:33) sin observacion; la validacion V3 (matriz contra formularios, nota 10 P-08) no aparece.
- **Evidencia (error A aceptado).** Resumen de la plantilla en `t1-043`: "A R1125-05 E4 Prestamo sin principal (casilla 67)". El gerente acepta la MAT asi; el dato lo completa despues el documentador (bitacora 10:12: "Matriz: fila 4 principal = 4400000000"), no el cliente.
- **Evidencia (sujecion que cambia).** `t1-014` y `t1-065`: "42 Intereses sobre prestamos principal | $ 0 | 0 | 0 | Solo se declara" e "IL - 2 tipo(s) superan el tope: 01, 30". `t1-096`: "42 ... | $ 4.400.000.000 | 88.355 | 88.355 | Documenta en IL" e "IL - 3 tipo(s) superan el tope: 01, 30, 42". Ningun paso lo narra; `t1[72]` solo dice "escribe el principal del prestamo".
- **Evidencia (no se analiza).** `t1[70]`: "precio comparable (PC) para los intereses del prestamo". Bitacora 10:36: "F-C3 guardado por Diego Documentador: TU con MCG; descartados PC, PR, CA, PU". La pestana Analisis no tiene comparables ni rango de tasas.
- **Por que es un hueco.** El mismo prestamo tiene dos acreedores (uno en Estados Unidos, otro en una jurisdiccion no cooperante) y de eso depende todo el tramo JNC. La obligacion de documentar el tipo 42 nace a mitad de la temporada sin que nadie la vea, y la operacion que mas riesgo tiene (88.355 UVT con una JNC) sale en el informe con un metodo, PC, que el F-C3 del encargo declara descartado.
- **Arreglo.** Un solo prestamista en F4 y MAT. Devolver la MAT por la R1125-05 para que el cliente de el principal. Narrar el recalculo de la sujecion en `t1[72]`. Agregar el analisis del prestamo (comparables de tasa, F-C3 por operacion).

#### S6-07 - H2 - A - h10: la socia llena el F-C3 del encargo y enseguida aprueba la emision; el documento ya era Candidato sin F-C3

- **Evidencia.** `h10[13]` (actor Socia): "Sofia completa el F-C3 en Analisis economico: la justificacion con los cuatro criterios y el descarte de los demas metodos." `h10[14]`: "C-EXT queda en verde. Pulsa "Aprobar emision (C-EMI)"." Captura `h10-14` (viendo como Sofia Socia): "F-C3 guardado: C-EXT en verde". Captura `h10-10`: documento Candidato con "C-EXT - Analisis economico - F-C3 sin guardar".
- **Evidencia (reglas).** Nota 10: "[Analista diligencia F-C3 (interno)]". RN-PT-93: "C-EMI la aprueba un socio distinto del documentador". RN-PT-85 y `h9[2]`: "el F-C3 no esta guardado y la seccion no se redacta (RN-PT-85)". `maqueta/js/ficha.js:312-321` (`fc3Save`) no comprueba el rol.
- **Por que es un hueco.** La persona que aprueba la emision es la que acaba de decidir el metodo, que es trabajo del analista: la segregacion que la historia dice demostrar se rompe en el paso anterior. Ademas el documento llego a Candidato con todas las secciones aprobadas sin el insumo que, segun h9, impide redactarlas.
- **Reconocido.** `AUDITORIA-SIMULACIONES.md` (act. 7) dice que este defecto se corrigio en el caso G02 ("la socia llenaba el F-C3: ahora lo guarda el documentador"). En h10 sigue igual.
- **Arreglo.** Que el F-C3 lo guarde Diego antes de redactar; limitar `fc3Save` a T-DOC; hacer que Candidato exija C-EXT.

#### S6-08 - H2/H3 - A - h11: el reloj retrocede, la cartera pierde el encargo recien presentado y el texto no coincide con la pantalla

- **Evidencia (fechas).** Cabeceras: `h11-01` a `h11-11` "Hoy: 15/07/2026"; `h11-12` "25/07/2026"; `h11-13` y `h11-14` "15/07/2026"; `h11-15` "24/08/2026"; `h11-16` "15/07/2026".
- **Evidencia (estado).** `h11[10]`: "Con todos cargados, el encargo pasa a Presentado" (TECNOLOGIA SIMULADA). Cartera en `h11-14`: "Presentados 2" y "Aprobacion (C-EMI) 1"; `h11-15` lo lista como pendiente: "ENC-25-006 - TECNOLOGIA SIMULADA 16/09/2026 en 23 d".
- **Evidencia (texto contra pantalla).** `h11[14]`: "cuantos vencen en las proximas 6 semanas (hoy ninguno)"; pantalla: "Vencen en 6 semanas 1 - ENC-24-012 - EMPRESA DEMO 14/08/2026 en 30 d". `h11[15]`: "Los siete encargos activos ... tres mas pasan a rojo"; pantalla: "Encargos activos 9 - En rojo 6 - Vencen en 6 semanas 8".
- **Por que es un hueco.** La historia se llama de seguimiento y su cierre contradice su propio resultado: el encargo que el cliente acaba de presentar vuelve a aparecer sin presentar, las fechas van y vienen y los tres conteos del texto son otros en la pantalla.
- **Arreglo.** Recapturar los pasos 12 a 16 sobre el estado que dejan los pasos 1 a 11, con el reloj solo hacia adelante, y reescribir los conteos leyendo la pantalla.

#### S6-09 - H2 - B - El encargo nace despues de las fechas de disparo de la propia firma y el worker de "10 dias" no dispara nada suyo

- **Evidencia.** `t1-012`: "FLW-PT-IL | 90 | 12/06/2026 se dispara al crear", "FLW-PT-IM | 75 | 27/06/2026 se dispara al crear", "FLW-PT-DI | 60 | 12/07/2026 se dispara al crear". `t1[12]` solo dice: "cuantos dias antes de cada vencimiento se dispara cada flujo y quien responde". Bitacora 15/07 08:03-08:09: los tres flujos se disparan al activar. `t1[23]`: "el programador dispara solo los flujos cuya fecha llego y crea sus tarjetas".
- **Por que es un hueco.** La temporada empieza con un mes de retraso frente al plan de 90 dias y no lo dice. El paso 23 presenta como demostracion del programador una corrida que, para este encargo, no dispara nada: sus tres tarjetas existen desde el 15/07 y la cuarta (CbC) es del 15/11. El manual, en cambio, ubica el alta en "Marzo a abril".
- **Arreglo.** Crear el encargo antes del 12/06/2026 para que el worker dispare de verdad IL, IM y DI en sus fechas; o narrar el retraso y su semaforo.

#### S6-10 - H2 - B - El hallazgo A de calidad se evidencia con un soporte que no tiene que ver

- **Evidencia.** `t1[96]`: hallazgo "de tipo rango: "Comparable Nueve S.A." es un comercializador sin planta". Bitacora 11:21: "Hallazgo A registrado (RI-07)". Bitacora 10:54: "Detalle de costos de Exportadora Demo Holdings Ltd. (JNC) cargado: RI-07 (RN-PT-74)".
- **Por que es un hueco.** RN-PT-91 pide que el hallazgo cite la evidencia que lo prueba. La pantalla acepta cualquier RI del expediente y la temporada elige el detalle de costos de la contraparte JNC para probar que un comparable no es comparable. El expediente no tiene ningun soporte de comparables. La PQ de `t1[97]` ("un hallazgo sin soporte no es verificable ni defendible") queda cumplida solo en la forma.
- **Arreglo.** Cargar al expediente la ficha del comparable (consulta de la base con fecha) y citar ese RI.

#### S6-11 - H2 - B - El documento llega a Candidato dos veces con el paquete de la declaracion Desactualizado

- **Evidencia.** Bitacora: 10:21 "Paquete 1125 generado"; 10:27 "el paquete DI quedan Desactualizados"; 11:15 "Verificacion cruzada sin diferencias ... cotejo AL-DI ... Documento en Candidato (RN-PT-86)"; 11:57 otra vez Candidato; 12:03 "Paquete 1125 generado". `t1[107]` (despues de `t1[106]`): "el paquete del 1125 sigue Desactualizado por los cambios del rango". `maqueta/js/doc.js:229-246` (`docVerif`) no mira el estado del paquete.
- **Por que es un hueco.** El cotejo entre informe local y declaracion se da por limpio contra una declaracion que el propio sistema marca como vieja. La nota 10 pone el paquete de soporte de la DI dentro de "Ensamblar y verificar", antes de Candidato.
- **Arreglo.** Que la verificacion cruzada falle si el paquete esta Desactualizado e invertir los pasos 106 y 107.

#### S6-12 - H1 - B - Diez secciones "aprobadas una por una" que la bitacora no registra

- **Evidencia.** `t1[92]`: "Diego valida cada cifra con su fuente del expediente y aprueba los subtitulos uno por uno hasta el 100 %." Bitacora entre las 11:06 y las 11:15: "Seccion 2.2 aprobada ... 8 %", "10 seccion(es) redactadas como Borrador IA", "Residuos retirados", "Documento en Candidato". No hay ninguna aprobacion de RE, 1, 2.1, 2.5, 2.8, 3.1, 3.2, 3.10, 4 ni A. En la segunda vuelta si quedan (11:36, 11:45, 11:54).
- **Por que es un hueco.** El texto afirma diez validaciones de cifras y diez aprobaciones que el registro "que no se borra" no muestra. El paso tampoco avisa con "no se muestra", como si hace `h9[9]`.
- **Arreglo.** Registrar cada aprobacion en la bitacora o cambiar el texto para que diga que el tramo se abrevia.

#### S6-13 - H3 - B - "Cuatro formularios" en el texto, seis en la pantalla, "6 de 4" en el pulso

- **Evidencia.** Resumen de `t1`: "los cuatro formularios". `t1[65]`: "los cuatro formularios estan aceptados". `t1[62]`: "acepta la MAT y luego acepta el F1, el F2, el F3, el F4 y el F6". Pantalla `t1-065`: "6 de 4 formularios aceptados"; `t1-014`: "0 de 4 formularios aceptados".
- **Por que es un hueco.** El mismo conteo tiene tres valores. Viene de cuando la maqueta tenia cuatro formularios genericos (`AUDITORIA-SIMULACIONES.md`, act. 10) y no se actualizo.
- **Arreglo.** Contar los formularios que aplican al encargo (6) en el pulso, el resumen y el paso 65.

#### S6-14 - H1 - B - Reglas citadas con el numero equivocado, en pasos y en la tabla de reglas del manual

Lo que dice la nota 13 frente a lo que se le atribuye:

| Donde | Cita | Lo que dice la nota 13 |
|---|---|---|
| `t1[88]`, texto | "no se puede con marcas pendientes (RN-PT-85)" | RN-PT-85: "Nodo no se redacta si su formulario fuente esta vacio o sin C-ARR". La maqueta avisa con RN-PT-82 (`doc.js:213`) y la PQ del mismo paso cita 82 y 84 |
| `t1[55]`, texto y PQ; manual sec. Reglas y sec. FAQ | "enviados pero no aceptados (RN-PT-40)" | RN-PT-40: "Formulario obligatorio enviado vacio (solo encabezado) no puede quedar Aceptado" |
| `t1[41]`, PQ; `h13[11]` | "RN-PT-15 y la Res. 5744/2024 fijan ese umbral" | RN-PT-15: "Notificacion CbC para todo integrante de grupo multinacional" (no es el umbral de 81.000.000 UVT) |
| `t1[50]`, PQ; `h13[4]` | "limita la deduccion de intereses sobre 2 a 1 (RN-PT-73)" | RN-PT-73: "Financiamiento sin comparabilidad -> tratar como aporte y dividendo (alerta) + art. 118-1" |
| Manual sec. Reglas | "RN-PT-31 | La matriz ... se valida contra el formato 1125; los errores A bloquean C-AM" | RN-PT-31: "Vinculado del exterior con Tax ID, pais (codigo DIAN) y ciudad" |
| Manual sec. Reglas | "RN-PT-97 | Cada version publicada es inmutable" | La inmutabilidad es RN-PT-89; RN-PT-97 es la auditoria de descargas y los enlaces de 15 minutos |
| Manual sec. Glosario | "RN-PT-nn ... Estan todas en Reglas del modulo" | La tabla trae 21 reglas; la nota 13 tiene 71 y el manual cita muchas que no estan (02, 03, 15, 33, 46, 73, 93...) |

- **Por que es un hueco.** El recuadro morado promete "la regla o norma que lo manda". Quien vaya a la nota 13 con el numero encuentra otra regla.
- **Arreglo.** Corregir los numeros; completar la tabla de reglas o quitar "estan todas".

#### S6-15 - H1/H3 - B - h2: codigo de encargo, conteos, codigos de formulario, motivo de la sujecion y actor no coinciden con la pantalla

- **Evidencia.** `h2[13]`: "ENC-25-011 aparece en la grilla"; pantalla: "Encargo ENC-25-014 creado en Borrador". `h2[3]`: "Los 10 encargos activos siguen anclados a la v3"; pantalla: "Encargos anclados a v3 - 13". `h2[20]`: "F1 a F6 y la MAT (FORX-201 a FORX-204)"; `t1[21]` y pantalla FORX-201 a 207, y `h13[14]` "FORX-201 a FORX-208". `h2[11]`: "Por la operacion con Bahamas declara aunque no supere los topes"; pantalla: "Supera tope de patrimonio o ingresos" (120.484 UVT frente a 100.000). `h2[19]` y `h2[20]` narran a Andres; la captura dice "Viendo como: Sofia Socia".
- **Por que es un hueco.** Cinco afirmaciones del texto que la pantalla del mismo paso desmiente. La de la sujecion ademas explica mal por que el cliente declara.
- **Arreglo.** Reescribir los cinco pasos leyendo la captura; recapturar 19 y 20 como gerente.

#### S6-16 - H2 - B - h5: el gerente cierra la observacion y acepta la MAT aunque el dato no cambio

- **Evidencia.** `h5[13]`: "Andres abre la MAT reenviada, lee la respuesta, pulsa "Cerrar observacion" y luego "Aceptar"." Pantalla `h5-10`: "El dato no cambio con la respuesta". La observacion pedia la version firmada; el cliente solo escribio que la adjunto. En `t1[60]` si se carga una v2 del archivo.
- **Por que es un hueco.** El problema se resuelve solo: la firma da por bueno un soporte que no llego, con el aviso del sistema a la vista.
- **Arreglo.** Que el cliente adjunte la version nueva en h5, como en la temporada, o que el gerente vuelva a devolver.

#### S6-17 - H2 - B - h6: el estado inicial (MAT "Enviado" con un obligatorio vacio) no se puede alcanzar

- **Evidencia.** `h6-01`: MAT de ENC-25-001 en "Enviado" con "Estados financieros firmados (adjunto) *" vacio. `maqueta/js/forms.js:364-383` (`formSubmit`) no deja enviar con obligatorios sin llenar ("No se puede enviar: N campo(s) con error"). En h5 la misma MAT del mismo encargo trae "eeff-2025-firmados.pdf".
- **Por que es un hueco.** La historia arranca de un estado que el propio sistema impide, y es distinto del que h5 muestra para el mismo encargo. La observacion de la firma en h6 solo habla del formato de la matriz y pasa por alto el adjunto que falta.
- **Arreglo.** Una sola semilla para la MAT de ENC-25-001, con los estados financieros cargados.

#### S6-18 - H2 - B - Metodologia publica sola una version de la biblioteca; la nota 10 exige aprobacion del socio

- **Evidencia.** `h2[2]` (viendo como Laura Metodologia): "Pulsa "Publicar v4""; `h2-03`: "Biblioteca v4 publicada". `h12[4-5]`: "Laura ... pulsa "Aceptar"" y "La biblioteca sube de version". Nota 10, P-02: "solo T-MET publica; socio aprueba cambios". Manual, glosario: "Solo Metodologia la cambia".
- **Por que es un hueco.** El control del socio sobre el conocimiento de la firma no aparece en ninguna simulacion; en los parametros del ano si (h1).
- **Arreglo.** Publicar en dos pasos, como los parametros: Metodologia prepara, el socio aprueba.

#### S6-19 - H2/H3 - B - h15: informe maestro redactado y aprobado sin arranque, y una notificacion que contradice quien presenta

- **Evidencia (sin arranque).** `h15-13`: "C-ARR - Insumos completos - Faltan aceptar: F1, F2, F3, F4, F5, F6, MAT". `h15[2-3]`: Diego redacta y aprueba el IM-1, cuyo texto cita "organigrama-grupo.pdf (F6)". RN-PT-85: el nodo no se redacta "sin C-ARR".
- **Evidencia (quien presenta).** `h15-12`: "Presenta. Entidad designada como sustituta por la matriz extranjera (num. 2)" (EMPRESA DEMO). `h15-13`, en la misma pantalla, notificacion traida del F6: rol de quien presenta "Sustituta", "Entidad que presenta [Grupo Demo Holdings]", "Pais de residencia [Panama]".
- **Evidencia (tabla).** `h15-12`: unica jurisdiccion "Colombia | 5.000.000" con "Empresa Demo S.A.S." y "Sin errores", para un grupo cuya matriz esta en Panama.
- **Evidencia (fecha).** `h15[6]`: "Meses despues la DIAN la pide"; pantalla con "Hoy: 15/07/2026" y "Pedida el 01/10/2026".
- **Por que es un hueco.** El informe maestro se construye sobre formularios sin aceptar. La entidad presenta como sustituta y a la vez notifica que la sustituta es otra. La validacion acepta un informe pais por pais que deja fuera al pais de la matriz y le atribuye a una filial todos los ingresos del grupo. Se registra un requerimiento con fecha futura.
- **Arreglo.** Partir de un encargo con C-ARR aprobada; al elegir "sustituta", llenar la notificacion con la propia entidad; exigir la jurisdiccion de la matriz; avanzar el reloj antes del paso 6.

#### S6-20 - H2 - B - El resultado queda fuera del rango con un ajuste de $ 126 millones y nadie lo decide ni se lo dice al cliente

- **Evidencia.** Texto publicado del capitulo 4: "El resultado de EXPORTADORA DEMO S.A.S. esta fuera de el rango; se ajusta a la mediana por $ 126.415.094 (casilla 86)". El ajuste pasa de $ 166.915.539 (10 comparables) a $ 154.681.648 (9) y a $ 126.415.094 (8) al rechazar dos comparables; la narracion no da ninguna de las tres cifras.
- **Por que es un hueco.** Es la conclusion que mas le importa a quien decide: el cliente tendra que ajustar su renta. La temporada la deja pasar como un dato mas: ni el gerente ni la socia la comentan, el aviso al cliente va sin cifras y el presenta la declaracion ese mismo dia. Ademas el monto baja $ 40 millones por dos rechazos de comparables hechos por la misma persona que redacta, uno de ellos pedido por Calidad.
- **Arreglo.** Un paso en que la socia ve el ajuste antes de C-EMI y otro en que el cliente lo recibe; narrar las tres cifras. Corregir "de el rango" en la plantilla.

#### S6-21 - H1/H3 - B - Manual general: calendario, actores, severidades y lista por rol que no cuadran con el vault ni con la simulacion

- **Quien presenta.** sec. Conceptos: "Socio (T-SOC): ... registra la presentacion". sec. El ano: "Septiembre ... Se presenta (simulado) y se carga el acuse | Socio, gerente". sec. Decisiones, E12: "Los acuses los carga el cliente". En `t1[116-119]` el actor es el Cliente y la PQ dice "ECOREX no presenta, solo registra".
- **Severidades.** sec. Glosario: "Severidad A (grave, bloquea la emision), B o C". Nota 10: "severidad A-D"; RN-PT-92: "verde si solo C/D".
- **Que leer segun su rol.** Al Documentador le dice "Empiece por ... CU-30 (rango)", pero CU-30 no esta en "Sus casos". Nueve casos de uso no aparecen en la lista de ningun rol: 04, 05, 24, 25, 30, 31, 35, 37 y 38 (entre ellos el borrador con IA y la verificacion cruzada).
- **Presente de cosas en diseno.** sec. Inicio: "Compuertas, hallazgos y semaforos impiden avanzar o emitir si falta algo". La simulacion muestra tres casos en que no lo impiden (S6-02, S6-07, S6-11).
- **Etapas.** La PQ de `t1` dice que recorre "etapas E0 a E11"; el flujo del manual termina en "Presentado" y no tiene Entregado, Cerrado ni Archivado (nota 10 sec. 5 y sec. 7).
- **Conteos.** sec. Inicio: "2822 pasos capturados"; hay 2.822 pasos y 1.788 capturas distintas. `manual/README.md` sigue con cifras anteriores (48 casos de uso, 12 historias, 108 casos).
- **Arreglo.** Unificar quien carga los acuses; llevar las severidades a A-D o registrar en el vault que la maqueta usa tres; completar las listas por rol; matizar la frase del inicio; actualizar README.

#### S6-22 - H3 - C - Menores

- La grilla muestra "ENC-24-012 ... 14/08/2026 en 30 d null.o habil" en todas las capturas con grilla.
- Bitacora del 15/07: los flujos se disparan (08:03-08:09) y la invitacion sale (08:12) antes de "Encargo activado" (08:15). El mismo registro dice "formularios F1, F2, F3, F4, F5, F6, MAT enviados al cliente" con el F5 en No aplica.
- Narracion repetida entre pasos seguidos: `t1[41]`/`[42]` ("Envia el F6"), `[50]`/`[51]`, `[52]`/`[53]`, `[61]`/`[62]`.
- `h7[10]`: actor "Gerente", captura "Viendo como: Diego Documentador".
- `t1[124]`: "sale de los vencimientos pendientes"; el encargo vencia en 47 dias y nunca estuvo en la lista de seis semanas.
- `h14[2]` deja el AG 2026 sin poder aprobarse (falta una fecha de consulta) y `h14[21]` empieza "Con el AG 2026 aprobado" sin que nadie lo haya corregido y aprobado.
- La etapa se queda en "Aprobacion (C-EMI)" despues de publicar; durante la correccion de calidad muestra "Analisis".

---

## 3. Dudas (sospechas sin confirmar)

1. **"Llenar con ejemplo" en la temporada.** `maqueta/js/forms.js:362` (`fillForm`) sobrescribe todas las claves del ejemplo generico (`forms.js:141-150`: prestamista "Grupo Demo Holdings", principal 1.800.000.000, pais de la matriz "Panama"). Si se ejecuto asi en `t1[41]` y `t1[50]`, el F4 y el F6 del cliente quedaron con datos de otro grupo. Ninguna captura muestra esos formularios despues del relleno. La relacion "0,6 a 1" de `t1[50]` coincide con el ejemplo (1.800 / 3.000) y no con el prestamo de 4.400 millones.
2. **Presentar en julio.** No se comprobo si la DIAN recibe el formulario 120 del AG 2025 antes de la ventana de septiembre; la temporada lo presenta el 25/07/2026.
3. **Formula del ajuste.** El ajuste se calcula bajando costos aunque la pantalla dice que la operacion principal es un ingreso. No se verifico contra la nota 03.
4. **Quien aprueba las secciones.** Diego redacta y aprueba todas (`t1[90]`, `t1[105]`, `h9[9]`); la PQ de `h15[3]` dice "el documentador o el gerente". La nota 10 trae "En edicion (documentador) -> En revision -> Aprobado" sin decir quien aprueba.
5. **Parametros con fuente "[Verificar]".** En `h1-06` el AG 2026 queda "Aprobado por Sofia Socia el 2026-07-15" con "UVT | Res. DIAN de UVT 2026 [Verificar]". No se sabe si la marca es un artefacto de la maqueta o un dato que deberia impedir la aprobacion.
6. **Alertas que nadie atiende.** En `t1-078` quedan una alerta RN-PT-66 (comparables plurianuales sin justificacion) y la conducta "Sin revisar"; no se comprobo si deberian bloquear C-EMI.
7. **Trabajo antes del arranque.** En h7 y h8 el documentador trabaja la matriz y el analisis de ENC-25-001 con C-ARR sin aprobar; no se verifico si la nota 10 lo prohibe expresamente.
8. **Auditor externo invitado por el gerente** (`h5[19-20]`): la decision E4 del manual dice que los externos los invita el administrador del cliente.
9. **Soportes RI-07 y RI-04 de INDUSTRIAS MUESTRA** citados en `h9[6]`, `h10[3]` y `h12[1]`: no se comprobo que archivos son.
10. **Vinculacion de la matriz.** Exportadora Demo Inc. figura como "5 - Otra vinculacion economica" siendo la controlante.

---

## 4. Revisado y sin hueco

- **Identidad del encargo en t1.** Codigo ENC-25-014, razon social, NIT 999.000.022-7 y DV iguales en todas las pantallas.
- **Cifras de t1.** Patrimonio 6.000 millones (120.484 UVT), ingresos 4.000 millones (80.323 UVT), operaciones 3.000 + 2.500 + 300 = 5.800 millones, hoja 10 de la MAT (costos 3.900, egresos con vinculados 2.800 = 2.500 + 300), MCG 2,56 %, casillas 27 a 33, ingresos consolidados 900.000 millones = 18.072.652 UVT: todas cuadran entre pasos.
- **Rango.** El calculo sigue el algoritmo del DUR para 10, 9 y 8 comparables; los tres ajustes salen de la formula.
- **Fechas legales.** Vencimiento 10/09/2026 (digito 2, octavo dia habil), 32 dias habiles desde el 25/07, sancion calculada a 12 dias habiles (28/09/2026), pais por pais el 15/12/2026 como decimo dia habil de diciembre (con el festivo del 8), traduccion a 20 dias habiles del 01/10 al 30/10/2026 (con el festivo del 12).
- **Controles de acceso.** Invitacion de 72 horas vencida a los 10 dias, enlace de 15 minutos, acuse de 9 a 14 digitos, 403 al abrir un archivo ajeno.
- **Actor contra captura.** El actor declarado coincide con "Viendo como" en todos los pasos de t1 y en las 16 historias, salvo `h2[19]`, `h2[20]` y `h7[10]`.
- **Citas correctas en t1.** RN-PT-30, 33, 42, 44, 46, 51, 61, 65, 67, 68, 74, 81, 86, 88, 91, 92, 93, 96, 97 y 98 dicen lo que la nota 13 dice.
- **h1.** Los cambios de prueba (jurisdiccion de demostracion, festivo 01/09, tarifa 0,12) se deshacen antes de aprobar: la pantalla aprobada vuelve a 25 jurisdicciones, 18 festivos y 0,1.
- **h4.** Invitacion del 14/07 dentro de las 72 horas el 15/07.
- **h8.** 3,00 % = (4.700 - 4.563) / 4.563.
- **h13.** Inherente 20 y residual 12; 7.500 / 3.000 = 2,5 a 1; 5 billones superan 81.000.000 UVT; la MAT esta "Devuelto: Use la plantilla de 10 hojas", como dice el texto.
- **h14.** Los 22 pasos en 15/07/2026; cuarentena con el archivo en el expediente y el campo vacio; copia al AG 2026 con vencimiento 09/09/2027 y matriz sin montos.
- **h15.** 5 billones = 100.403.623 UVT; FARMA DEMOSTRATIVA con rol de matriz colombiana y tres jurisdicciones.
- **h16.** 15 chequeos en la tabla; los tres que incumplen son los que el texto nombra; 13:45 UTC = 08:45 hora Colombia; la suplencia y el enlace al suplente son coherentes con la bitacora.
- **`porque.js`.** El del manual y el de la maqueta son identicos byte a byte.
- **Estados iniciales.** Salvo h6 (S6-17), las historias parten de la semilla y no dependen de otra; el manual lo advierte en el inicio.

---

## 5. Cobertura

### 5.1 Etapas y entregables de la nota 10 que ninguna simulacion recorre de verdad

| Nota 10 | Que pide | Que hay en t1 y h1-h16 |
|---|---|---|
| P-02 | Biblioteca aprobada: Metodologia publica, socio aprueba | Metodologia publica sola (S6-18) |
| P-07 | Recordatorios 7/3/1 al cliente | Solo se dibujan en el calendario (`h14[5]`, `h1[7]`); nunca se disparan en una historia |
| P-07 | Colaborador del cliente diligencia sus secciones | En t1 se invita a la contadora y nunca entra; h4 lo cubre con otro encargo |
| P-08 | V3: matriz contra formularios | No aparece; habria detectado el prestamista distinto (S6-06) |
| C-AM | Socio aprueba insumos del grupo si hay informe maestro | No existe como aprobacion (S6-04) |
| C-EXT | Socio o gerente autoriza consultas externas | No existe como autorizacion (S6-04) |
| P-10 | Informe maestro del encargo | Solo h15, sobre un encargo sin arranque; t1 no lo elabora y lo da por presentado (S6-02) |
| P-11 | Unidad de entidad en la verificacion cruzada (RN-PT-34) | No aparece en t1; una mencion en historias |
| P-14 | Estado "Entregado" | La etapa se queda en "Aprobacion (C-EMI)" |
| sec. 6 | Hito RUT e IFE tres dias habiles antes | Solo en el calendario; nadie lo marca |
| sec. 6 | XML 1125 hasta "EXITOSO" | h16 chequea el archivo; ningun paso lo envia ni registra el resultado |
| sec. 6 | Formulario 120 presentado, IL (1729) e IM (5231) en PDF | El cliente solo digita numeros de acuse |
| sec. 6 | Pais por pais como tarea aparte de matriz o sustituta | h15 arma la tabla y el XML; nadie lo presenta. En t1 se "presenta" una notificacion (S6-03) |
| Cierre | Cerrado, Archivado, retencion | No existe en la maqueta ni en el manual |

### 5.2 Casos de uso sin simulacion real que los respalde

- **CU-13 (autogestion).** Ningun paso de la temporada ni de las historias; solo el caso automatico A04.
- **CU-44 (estado por obligacion y acuses).** Lo respalda t1, donde se cargan acuses de un informe maestro no entregado y de un pais por pais que solo se notifica.
- **CU-48 (programar los flujos y dejarlos correr).** En t1 el worker no dispara nada del encargo (S6-09).
- **CU-37 (verificacion cruzada).** La simulacion que lo respalda deja pasar un paquete Desactualizado (S6-11).
- **CU-65 y CU-66 (informe maestro).** Solo h15, antes del arranque y sin llegar a publicarlo.
- **CU-58 (calendario).** Un solo paso (`h14[5]`), de lectura.
- **Solo en historias, nunca en la temporada** que el manual llama "de punta a punta": CU-01, 03, 52, 54 a 58, 60, 61 y 63 a 72.

La seccion "Cobertura del simulador" del manual marca los 72 casos de uso como "Cubierto" y dice que la temporada pasa "por todos los roles"; Metodologia tiene un paso de 124, de solo lectura.
