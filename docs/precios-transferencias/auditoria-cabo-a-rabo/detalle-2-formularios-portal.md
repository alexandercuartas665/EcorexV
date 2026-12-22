# Auditoria 2 - Formularios del cliente, portal, brechas y compuerta C-ARR

Dominio: formularios F1 a F6 y MAT, portal del cliente y sus roles (C-ADM, C-COL, externos), invitaciones y doble factor, cargas de archivos, brechas, devoluciones con observacion, aceptacion de insumos y compuerta C-ARR, aislamiento entre clientes.

**Como se verifico.** Solo lectura. Se leyo el codigo de la maqueta (`maqueta/js/forms.js`, `data.js`, `ficha.js`, `doc.js`, `wizard.js`, `cliente.js`, partes de `reglas.js`, `novedades.js`, `sim.js`), `CATALOGO-FORMULARIOS.md`, `CASOS-DE-USO.md`, `REGLAS-NOTA13.md`, `AUDITORIA-SIMULACIONES.md`, los casos C, H y NV-D07 de `CASOS-SIMULADOR-MAQUETA.md`, los CU 10-12, 15-22, 49-54 y 60 de `manual/index.html`, la temporada de `manual/js/historias.js` y las notas 09, 10, 11, 12 y 13 del vault. Ademas se ejecuto la logica de la maqueta sin navegador (node, cargando los mismos .js en el mismo orden que `index.html`) para confirmar los comportamientos; los scripts estan en esta misma carpeta (`harness.js`, `t1.js`, `t2.js`). Donde dice "ejecutado" el resultado salio de esa corrida, no de una lectura.

Rutas: las de la maqueta y el manual son relativas a `docs/precios-transferencias/`. "nota NN" es la nota del vault (Capa 12). Los numeros de linea de `manual/index.html` son del archivo HTML.

Severidad: **A** engana a quien decide o contradice el requerimiento - **B** incoherencia que confunde - **C** menor.
Clase: **H1** el manual no es la simulacion - **H2** la simulacion inventa - **H3** incoherencia interna.

## Tabla de hallazgos

| ID | Clase | Sev. | Hallazgo |
|---|---|---|---|
| S2-01 | H2 | A | RN-PT-40 ("formulario vacio no se acepta") solo funciona con F2 y F3: un F4 con solo el encabezado se acepta y pasa C-ARR |
| S2-02 | H2 | A | El cliente puede declarar "brecha" sobre cualquier adjunto, incluida la propia matriz, los EEFF firmados y las pruebas que la maqueta dice exigir |
| S2-03 | H2 | A | Origen del dato invertido: la firma teclea vinculados y operaciones al crear el encargo; la "lectura" de la plantilla del cliente repite esos datos y no guarda nada |
| S2-04 | H2 | A | La alerta RN-PT-44 le muestra al cliente el nombre de otro cliente de la firma |
| S2-05 | H2 | A | La firma invita a un "colaborador externo" a ver los 7 formularios del cliente; la invitacion no queda en ninguna parte ni se hace cumplir |
| S2-06 | H3 | B | La semilla trae F2 y F3 "Aceptados" vacios (0 %) con C-ARR aprobada en 6 encargos; la documentacion afirma lo contrario |
| S2-07 | H2 | B | El "doble factor" es un codigo que llega al mismo correo de la invitacion, una sola vez y sin contrasena |
| S2-08 | H1 | B | "La socia ve la brecha al aprobar C-ARR": la aprobacion no muestra nada antes; la brecha tampoco tiene efecto aguas abajo |
| S2-09 | H1 | B | "La devolucion abre solo el campo observado": al devolver queda editable todo el formulario |
| S2-10 | H2 | B | Aceptar y devolver formularios no tiene control de rol: calidad y metodologia tambien aceptan |
| S2-11 | H2 | B | Las secciones del colaborador son por usuario y no por encargo: valen en los 4 encargos, incluido el de otra sociedad del grupo |
| S2-12 | H1 | B | CU-12 dice "un encargo visible"; la colaboradora ve 4 |
| S2-13 | H1 | B | Bloques "Por que el sistema hace esto" de CU-10 y CU-11 pegados de otro caso |
| S2-14 | H2 | B | Al enviar la MAT el sistema calcula solo el indicador de la parte analizada (MCG), sin que nadie haya elegido metodo ni indicador |
| S2-15 | H3 | C | Residuos: "los cuatro formularios", "F1-F4", quien registra la presentacion, externo con correo de la empresa, organigrama "por correo" |

---

## Detalle

### S2-01 - H2 - A - RN-PT-40 solo atrapa F2 y F3; el F4 con solo encabezado se acepta

**Evidencia, maqueta.**
- `maqueta/js/forms.js:389`: `if (avance(e, k) === 0) { M.toast('RN-PT-40: un formulario enviado vacio no puede quedar Aceptado'); return false; }`. "Vacio" es avance exactamente 0 %.
- `maqueta/js/forms.js:186`: el avance cuenta como llenos los campos que el sistema prellena (`pre`). Prellenados: F1 razon social, NIT, DV, actividad, contacto, nVinc, nOps (`forms.js:47-61`); F4 bloque 1 "hay prestamos?"; F5 servicios e intangibles (`forms.js:104`); F6 grupo; MAT ingresos y patrimonio (`forms.js:126,128`).
- Ejecutado: sin que el cliente escriba nada el avance ya es F1 54 %, F4 9 %, F5 22-33 %, F6 33-50 %, MAT 29 %. Solo F2 y F3 arrancan en 0 %.
- Ejecutado (`t1.js`): F4 de EMPRESA DEMO con datos `{prestamos:'Si'}` (solo el encabezado prellenado), estado Enviado, aceptar como gerente: **"F4 aceptado"**. F1 con solo lo prellenado: aceptado. F2 vacio: bloqueado con el mensaje de RN-PT-40.
- La compuerta no revisa contenido: `maqueta/js/ficha.js:21` y `:177` solo miran que el estado sea Aceptado.
- El estado inicial del caso C10 no se alcanza por el portal: un F2 vacio no se puede enviar (ejecutado: `formValidar` devuelve "Califique al menos un riesgo que aplique"). Lo fabrica el `pre` del caso (`maqueta/js/sim.js:573`: `e.forms.F2.estado = 'Enviado'; e.forms.F2.datos = {}`).

**Evidencia, requerimiento y manual.**
- nota 09:293 (criterio de aceptacion 3): "F4 con solo encabezado **bloquea C-ARR**". nota 09:31: el dolor de origen es "F4 (financiamiento) entregado vacio".
- nota 13:62: "RN-PT-40 | Formulario obligatorio enviado vacio (solo encabezado) no puede quedar Aceptado".
- `CASOS-SIMULADOR-MAQUETA.md:1105-1112` (C10): cita "criterio de aceptacion 3 del requerimiento (un formulario con solo encabezado bloquea la compuerta)" pero lo demuestra con el F2.
- `manual/index.html:1255-1259` (CU-22): "Sin el F2 no hay arranque".

**Por que es un hueco.** El criterio de aceptacion del requerimiento habla del F4 con solo encabezado y la maqueta lo deja pasar. El caso automatico usa el unico formulario (junto con el F3) donde la regla si funciona, de modo que el "CUMPLE" de C10 hace creer que la regla esta cubierta. Ademas parte de un estado que el propio portal impide.

**Correccion sugerida.** Definir "vacio" como "ningun campo obligatorio diligenciado por el cliente" (excluir los prellenados) o, mejor, impedir aceptar por debajo de 100 % de obligatorios salvo brecha admitida. Hacer que C-ARR revise lo mismo. Cambiar C10 a un F4 con solo el bloque 1 y explicar en el caso que el estado "llego vacio" solo es posible por migracion o carga de plantilla.

Reconocido en `AUDITORIA-SIMULACIONES.md`: no.

### S2-02 - H2 - A - Brecha sobre cualquier adjunto, incluso la matriz y los EEFF

**Evidencia, maqueta.**
- `maqueta/js/forms.js:257`: todo campo de tipo archivo pinta el boton "No existe: declarar brecha", sin lista de excepciones. Incluye `matrizXls` (la matriz misma), `eeff`, `certExist`, `cert118`, `pruebaPrestacion`, `licencia`, `organigrama`.
- `maqueta/js/forms.js:165`: `if (req(c, d, e) && vacio(v) && !br[c.k]) { err[c.k] = 'Obligatorio'; return; }`. La brecha apaga la obligatoriedad. `forms.js:157`: ademas cuenta como campo lleno para el avance.
- Ejecutado (`t1.js`): MAT con brecha en matriz, EEFF y contratos: cero errores y avance 100 %; se puede enviar una "matriz de operaciones" sin matriz ni estados financieros. F5 con servicios = Si y brecha en la prueba de prestacion: cero errores. F4 con relacion deuda / patrimonio mayor que 2 y brecha en la certificacion 118-1: cero errores.
- La brecha la declara el cliente solo (`forms.js:320-323`); la firma no tiene boton para admitirla o rechazarla (unica salida: devolver el formulario entero).

**Evidencia, requerimiento y manual.**
- La propia maqueta dice lo contrario en la ayuda del campo: `forms.js:100` "RN-PT-72 ... Sin ella el F5 no se envia"; `forms.js:95` "Obligatoria cuando la relacion deuda / patrimonio pasa de 2 a 1".
- `manual/index.html:1358` (CU-51): "Sin la certificacion el envio se bloquea ... es la prueba legal del art. 118-1". Caso P02: "servicios del grupo sin prueba de prestacion no se envian (RN-PT-72)".
- nota 09:135: "Brecha declarada" es un estado de la **solicitud de anexo**. nota 10:45-48: aparece como resultado de "P-08 Analista valida" (`-> Aceptado | Devuelto | No aplica | Brecha declarada`), no como accion unilateral del cliente.
- nota 09:145: la MAT es la "Fuente unica de las operaciones".

**Por que es un hueco.** Un control que se anula con un clic del controlado. Los casos N01 y P02 muestran el bloqueo y quedan "CUMPLE", pero el mismo cliente puede saltarlo declarando brecha en ese campo. En la vida real ninguna firma arranca un estudio sin la matriz ni los estados financieros.

**Correccion sugerida.** Marcar en el catalogo que anexos admiten brecha (contratos, organigrama, politicas) y cuales nunca (matriz, EEFF, certificado de existencia, certificacion 118-1, prueba de prestacion). Que la brecha quede "propuesta por el cliente" y la firma la admita o la rechace con motivo, como dice la nota 10.

Reconocido en `AUDITORIA-SIMULACIONES.md`: no (CU-18 solo dice que el estado Brecha declarada fue "agregado", `manual/index.html:1133`).

### S2-03 - H2 - A - Origen del dato invertido: la firma teclea las operaciones y la plantilla del cliente no carga nada

**Evidencia, maqueta.**
- `maqueta/js/wizard.js:144-147`: para crear el encargo el gerente debe registrar los vinculados con Tax ID ("Todos los vinculados requieren Tax ID (RN-PT-31)"), patrimonio, ingresos y cada operacion con "monto mayor que cero". La sujecion se calcula ahi, antes de que el cliente entregue algo.
- `maqueta/js/forms.js:338-342` (`f2Recargar`): el resumen "Esto se leyo de plantilla-MAT-...-diligenciada.xlsx" se arma con `e.vinculados` y `e.operaciones`, es decir, con lo que tecleo el gerente. `forms.js:345-347` (`f2Conf`): confirmar solo guarda el nombre del archivo y marca "10 hojas leidas"; no escribe ninguna operacion.
- `maqueta/js/forms.js:60-61`: los campos 2.12 del F1 (numero de vinculados y de operaciones) vienen prellenados de esos mismos datos con la ayuda "V3 lo compara con la matriz (RN-PT-49)": V3 compara el dato de la firma consigo mismo.

**Evidencia, requerimiento y manual.**
- nota 10:38: "P-04 Gerente crea encargo -- (entidad, AG, alcance: DI / IL / IM / CbC-notif)"; no captura operaciones. nota 10:59: la sujecion "corre sobre la matriz validada". nota 09:145: MAT "Fuente unica de las operaciones".
- `manual/index.html:1029` (CU-16): "al recargarla relee los ids, corre V1, las reglas R1125 y la escala de tasas, muestra vinculados, operaciones, totales y alertas". `:1060`: "nada se guarda sin que el cliente vea lo leido".
- `manual/js/historias.js:829` (temporada, paso 43): "el sistema muestra lo que leyo: vinculados, operaciones, ingresos y egresos con vinculados".

**Por que es un hueco.** El manual presenta como lectura del Excel del cliente algo que es un eco de lo que la firma ya habia digitado. Quien decide concluye que el cliente entrega la matriz y el sistema la carga; en la maqueta el cliente no aporta ni una operacion, y el cruce V3 nunca puede fallar por un dato del cliente. Tambien esconde una pregunta de producto sin resolver: de donde sale la sujecion inicial si la matriz llega despues.

**Correccion sugerida.** O bien el asistente captura solo entidad, ano y alcance contratado (con una "estimacion preliminar" rotulada) y las operaciones entran al confirmar la plantilla del cliente; o bien se deja como esta pero el "Alcance de la maqueta" de CU-08, CU-16 y CU-54 lo dice con todas las letras. Quitar el prellenado de 2.12 del F1.

Reconocido en `AUDITORIA-SIMULACIONES.md`: solo en parte. La linea 326 dice que el Excel y "la lectura de celdas" son simulados; no dice que el contenido leido es el que digito la firma ni que el orden esta invertido.

### S2-04 - H2 - A - La alerta de residuos le revela al cliente el nombre de otro cliente de la firma

**Evidencia, maqueta.**
- `maqueta/js/doc.js:293`: `otro` = el primer cliente de la firma distinto del que carga. `doc.js:296`: `'Alerta RN-PT-44: la hoja "' + otro.nombre + '" es de otro cliente de la firma'`.
- Esa alerta se pinta al cliente en el campo del formulario (`forms.js:256`) y en "Archivos que usted ha enviado" (`doc.js:305`). En la corrida base, a EMPRESA DEMO se le muestra el nombre COMERCIAL EJEMPLO S.A.S.

**Evidencia, requerimiento y manual.**
- nota 09:274-275: "reserva profesional (Ley 43/1990 art. 63); **nunca usar informacion de un cliente para otro**". nota 09:291 (criterio 2): "Otra organizacion no ve ni descarga nada, ni conociendo la URL".
- `manual/index.html:1094` (CU-17): "Trae una hoja con el nombre de otro cliente de la firma ... el sistema lo alerta". `manual/js/historias.js` paso 46 de la temporada lo repite con el actor Cliente.
- nota 13:66 y nota 09:294 solo piden que el Excel "alerte"; no dicen a quien.

**Por que es un hueco.** Para proteger la confidencialidad el sistema le confirma al cliente A que la empresa B es cliente de la firma. La regla (diccionario de residuos) es legitima; el destinatario del detalle esta mal.

**Correccion sugerida.** Al cliente, un aviso neutro ("el libro tiene hojas o vinculos que no parecen de su empresa; reviselo antes de enviarlo"). El detalle con el nombre, solo en el expediente que ve la firma. Ajustar CU-17, C09 y el paso 46.

Reconocido en `AUDITORIA-SIMULACIONES.md`: no.

### S2-05 - H2 - A - La firma invita a un tercero a ver los formularios del cliente, y la invitacion no existe en el sistema

**Evidencia, maqueta.**
- `maqueta/js/forms.js:204`: boton "Invitar colaborador externo" en la pestana Formularios de la firma, sin control de rol en `ACT.invitarExterno` ni en `ACT.saveInvitado` (`forms.js:400-408`).
- `forms.js:401`: el modal ofrece "Formularios que puede ver" con los 7 formularios del cliente; correo por defecto `auditor@externo.test`.
- `forms.js:407`: guardar solo hace `M.log(... 'Invitado externo ... hasta ' + v)` y un aviso. No entra a `M.INVIT`, no aparece en los accesos del cliente (`doc.js:320`), el cliente no se entera y la fecha nunca se evalua.

**Evidencia, requerimiento y manual.**
- nota 09:53: "C-ADM | Administrador del cliente (invita usuarios de su organizacion)". nota 09:56: C-INV es un rol del lado Cliente. nota 09:311 (D7): "El C-ADM invita sin aprobacion de la firma? | Si, con aviso y vencimiento para externos". En ninguna parte la firma invita terceros a datos del cliente.
- `manual/index.html:810` (CU-11): "La firma tambien puede invitar a un externo con Invitar colaborador externo". `:771` y `CASOS-SIMULADOR-MAQUETA.md:482` (C05): "Que el gerente de permiso de consulta a un auditor externo ... registra la invitacion (correo simulado) con el acceso limitado hasta la fecha indicada".

**Por que es un hueco.** Funcion inventada que va contra el modelo de roles y contra la reserva profesional: quien decide a quien se le abre la informacion del cliente es el cliente. Ademas el manual afirma un "acceso limitado hasta la fecha" que en la maqueta es solo una linea de bitacora.

**Correccion sugerida.** Quitar el boton del lado de la firma y dejar C05 como variante de H05 (invita el C-ADM). Si la firma necesita proponer un tercero, que sea una solicitud que el C-ADM aprueba. En todo caso, que la invitacion quede en la lista de accesos y que el vencimiento se evalue.

Reconocido en `AUDITORIA-SIMULACIONES.md`: no.

### S2-06 - H3 - B - La semilla trae formularios "Aceptados" vacios con C-ARR aprobada, y la documentacion dice que no

**Evidencia, maqueta.**
- Ejecutado (`t2.js`), estado base: `ENC-25-003`, `-004`, `-006`, `-008` y `ENC-24-011` tienen F2 Aceptado con avance 0 % (ningun riesgo calificado), F3 Aceptado 0 % y F1 Aceptado 54 %, con C-ARR "Aprobada por Sofia Socia". `ENC-24-011` es el ano 2024 ya presentado que ve Mario.
- Causa: `maqueta/js/data.js:69-71` escribe claves del catalogo viejo (`add('F2', 'matrizXls', ...)`, `add('F3', 'eeff', ...)`, `add('F1', 'organigrama', ...)`) antes de `M.seedForms`, cuya guarda (`maqueta/js/forms.js:361`) solo rellena si el formulario no tiene ninguna otra clave; por eso se los salta.
- `maqueta/js/data.js:179`: `if (['F1','F2','F3','F4'].every(...'Aceptado')) { e.arrPor = 'u-soc'; }`: regla vieja de cuatro formularios. Resultado ejecutado: `ENC-24-012` tiene C-ARR aprobada por la socia con la MAT en Pendiente (la compuerta la reporta "Faltan aceptar: MAT").
- `maqueta/js/doc.js:134`: el insumo de un nodo se da por listo con `st === 'Aceptado' && !!e.arrPor`; con esta semilla el nodo 2.5 (riesgos) se puede redactar sobre un F2 sin calificaciones.

**Evidencia, documentacion.**
- `CATALOGO-FORMULARIOS.md:186-188`: "todo formulario que la maqueta trae Enviado o Aceptado viene diligenciado (`M.seedForms`)".
- `AUDITORIA-SIMULACIONES.md:320-323`: "Corregido con `M.seedForms`: lo que la maqueta trae Enviado o Aceptado viene diligenciado".

**Por que es un hueco.** La maqueta arranca violando su propia RN-PT-40 en la mitad de la cartera, y dos documentos afirman que eso esta corregido. Quien abra cualquiera de esos encargos en una demostracion ve un F2 aceptado en blanco.

**Correccion sugerida.** Quitar las claves viejas de `expSeed` (o mover los archivos a MAT/F6, donde hoy viven esos campos), rellenar siempre F1, F2 y F3 sembrados, reemplazar la regla de `data.js:179` por "todos los que aplican" y corregir las dos frases.

Reconocido en `AUDITORIA-SIMULACIONES.md`: lo declara corregido; no lo esta para F1, F2 y F3.

### S2-07 - H2 - B - El doble factor es un codigo al mismo correo, una vez, sin contrasena

**Evidencia, maqueta.**
- `maqueta/js/doc.js:335`: "Primer ingreso - paso 1 de 2: verificacion en dos pasos ... Escriba el codigo enviado a m***@..." con "Codigo de 6 digitos" (fijo, 482913, rotulado simulado).
- `maqueta/js/doc.js:328-349`: la compuerta del portal solo aparece mientras el acceso esta en estado Invitado. No hay contrasena, ni registro de TOTP o passkey, ni se vuelve a pedir en ingresos posteriores (tampoco tras el vencimiento de sesion del caso NV-D07).

**Evidencia, requerimiento y manual.**
- nota 09:69-72: "**MFA obligatorio** para el cliente (TOTP o passkey) ... contrasenas NIST 800-63B (minimo 12 caracteres); sesion expira a 15 min de inactividad y 12 h maximo".
- `manual/index.html:735` (CU-10): "el portal pide el codigo de 6 digitos que llego al correo ... la invitacion por correo no prueba por si sola quien esta entrando".

**Por que es un hueco.** El codigo llega al mismo buzon que la invitacion: quien tenga ese correo tiene los dos "factores". El manual lo justifica con un argumento que el mecanismo mostrado no cumple, y el requerimiento pide otra cosa.

**Correccion sugerida.** En el primer ingreso mostrar "cree su contrasena" y "registre su aplicacion de autenticacion o passkey" (simulados), y pedir el segundo factor en cada ingreso. O declarar en el "Alcance de la maqueta" de CU-10 que el mecanismo real sera TOTP o passkey.

Reconocido en `AUDITORIA-SIMULACIONES.md`: no (reconoce correos simulados, no el mecanismo).

### S2-08 - H1 - B - "La socia ve la brecha al aprobar C-ARR": no la ve

**Evidencia, maqueta.**
- `maqueta/js/ficha.js:172-181` (`fArr`): aprueba de inmediato, sin modal ni resumen. `ficha.js:21`: antes de aprobar el motivo de la compuerta es "Formularios aceptados: falta la aprobacion del socio"; el conteo de brechas solo aparece **despues**: "Aprobada por ... - N brecha(s) declarada(s)" y en la bitacora (`ficha.js:179`).
- La lista de formularios de la firma no marca cuales tienen brecha (solo se ve abriendo cada formulario, `forms.js:255`), y ningun otro modulo lee `brechas` (busqueda en `doc.js`, `reglas.js`, `maestro.js`, `operacion.js`, `vida.js`: cero usos): el nodo del documento que consume el insumo no se entera.

**Evidencia, manual.**
- `CASOS-DE-USO.md:56` (CU-18): "cuenta como respondido y la socia la ve al aprobar C-ARR".
- `manual/index.html:1115`: "se lo muestra a la socia al aprobar la compuerta para que decida con esa limitacion a la vista". `:1125`: "la socia la ve antes de aprobar el arranque". `manual/js/historias.js:766`: "el socio, al aprobar el arranque".

**Por que es un hueco.** El manual promete una decision informada que la pantalla no ofrece: la socia aprueba a ciegas y se entera del numero despues.

**Correccion sugerida.** Que "Aprobar insumos (C-ARR)" abra un resumen con las brechas (formulario, campo, motivo) y los No aplica, y pida confirmar. Llevar la brecha al nodo que usa ese insumo.

Incoherencia menor asociada (H3, C): en el mismo CU-18 el bloque "por que" habla del campo Contratos de la MAT (`manual/index.html:1115`) y el paso muestra "el organigrama del grupo, en el F6" (`:1118`).

### S2-09 - H1 - B - "La devolucion abre solo lo observado": se abre todo el formulario

**Evidencia, maqueta.** `maqueta/js/forms.js:265`: `var ro = cl ? (f.estado === 'Enviado' || f.estado === 'Aceptado' || !M.puedeSeccion(k)) : true;`. En estado Devuelto ningun campo queda de solo lectura; cualquier edicion lo pasa a "En diligenciamiento" (`forms.js:292-296`).

**Evidencia, manual.** `manual/index.html:1039`: "Devolver con la observacion abierta reabre la MAT solo para ese campo (P-08)". `:1164`: "la devolucion abre solo lo observado; asi se evita rehacer un formulario ya revisado".

**Por que es un hueco.** El manual describe un control (edicion acotada al campo observado) que no existe: el cliente puede cambiar cualquier dato ya revisado y la firma no ve que mas cambio.

**Correccion sugerida.** Bloquear los campos sin observacion abierta al devolver, o mantenerlo abierto pero mostrar a la firma la diferencia entre versiones (el requerimiento la pide: nota 09, FRM, "diferencia entre versiones") y corregir las dos frases.

### S2-10 - H2 - B - Aceptar o devolver formularios no valida el rol

**Evidencia, maqueta.**
- `maqueta/js/forms.js:386-395`: `formAceptar` y `formDevolver` no consultan `M.ME.rol` (comparese con `ficha.js:174`, que si lo hace para C-ARR).
- Ejecutado (`t1.js`): una MAT enviada la aceptaron Calidad (T-QA), Metodologia (T-MET) y el Documentador (T-DOC).
- `maqueta/js/sim.js:2376`: la tabla del auditor de roles permite `formAceptar formDevolver` a `['T-DOC','T-GER','T-SOC']`; es una tabla del simulador, no un control de la aplicacion.

**Evidencia, requerimiento y manual.** `CASOS-DE-USO.md:12`: "T-GER ... revisa y devuelve formularios"; `:60` (CU-22): "el gerente acepta todos los formularios que aplican". nota 10:45: "P-08 Analista valida".

**Por que es un hueco.** Tres fuentes dan tres respuestas a "quien acepta los insumos" (gerente; documentador, gerente o socio; analista) y el codigo acepta a cualquiera, incluido el rol de calidad, que por segregacion no deberia validar insumos.

**Correccion sugerida.** Decidir el rol (y escribirlo en la nota 10), validarlo en `formAceptar`, `formDevolver`, `obsCampo` y `obsCerrar` con el mismo patron de `fArr`, y agregar un caso de bloqueo.

### S2-11 - H2 - B - Secciones del colaborador por usuario, no por encargo

**Evidencia, maqueta.**
- `maqueta/js/doc.js:311`: `'c-col': { estado: 'Activo', secs: ['MAT', 'F4'] }`; `doc.js:316` (`puedeSeccion`) no recibe el encargo.
- Ejecutado (`t2.js`): Paula puede editar MAT y F4 en `ENC-25-001`, `ENC-24-011`, `ENC-24-012` y `ENC-25-013` (DEMO ENVASES ANDINA S.A.S., otra sociedad del grupo).
- El modal "Invitar a su equipo" (`doc.js:368-390`) no pregunta para que encargo; los invitados quedan en `M.INVIT` (`doc.js:387`) y nunca se vuelven usuarios: en la temporada Olga es invitada al F2 y al F3 (paso 33) y los diligencia Nicolas (pasos 51-54).

**Evidencia, requerimiento.** nota 09:65: "acceso **por encargo** (RBAC + ABAC)". nota 09:54: C-COL "diligencia secciones y carga anexos asignados". La nota 12 modela la asignacion bajo el encargo.

**Por que es un hueco.** Asignar "la MAT" a una persona le da la matriz de todas las sociedades y anos del grupo. En un grupo real el contador de una sociedad no es el de la otra.

**Correccion sugerida.** Asignacion por encargo y seccion (el modal debe pedir el encargo) y, en la portada del cliente, mostrar las secciones propias por encargo.

### S2-12 - H1 - B - CU-12: "un encargo visible" y son 4

**Evidencia.** `CASOS-DE-USO.md:43` y `manual/index.html:831`: "un encargo visible, tres pestanas, solo sus secciones". Ejecutado: la colaboradora (actor de CU-12) ve 4 encargos. El caso H01 ya dice 4 (`CASOS-SIMULADOR-MAQUETA.md:836`: "encargos de su empresa y de su grupo (4)").

**Por que es un hueco.** Cifra vieja en el caso de uso que justamente demuestra el aislamiento. `AUDITORIA-SIMULACIONES.md` actualizo otros conteos tras ampliar la semilla; este quedo.

**Correccion sugerida.** "Solo los encargos de su empresa y de su grupo (4 en la maqueta)".

### S2-13 - H1 - B - Bloques "Por que el sistema hace esto" que no corresponden al caso de uso

**Evidencia.**
- CU-10 (primer ingreso, doble factor): `manual/index.html:732` es, palabra por palabra, el bloque de CU-15 (`:990`): "Que Mario ... entregue a la firma el analisis funcional (F1) completo ... RN-PT-30 (DV valido con el modulo 11 de la DIAN)". No menciona invitacion, 72 horas, doble factor ni Ley 1581.
- CU-11: resultado esperado "el administrador del cliente invita por secciones" (`:770`); el bloque (`:771`) dice "Que el gerente de permiso de consulta a un auditor externo" (es el texto del caso C05).

**Por que es un hueco.** El bloque se arma con el primer caso automatico ligado al CU (C01 para CU-10, C05 para CU-11), no con el caso que lo demuestra (H03, H05). El lector de CU-10 recibe la explicacion de otro formulario.

**Correccion sugerida.** Tomar el bloque de H03 para CU-10 y de H05 para CU-11, o elegir por CU el caso "principal" en vez del primero.

### S2-14 - H2 - B - El indicador de la parte analizada se calcula solo al enviar la MAT

**Evidencia, maqueta.** `maqueta/js/forms.js:379`: al enviar la MAT, si `e.pliParte == null`, el sistema fija `pliParte = (ingresos - costos) / costos` y lo registra como "MCG". Los ingresos vienen prellenados del dato de la firma (`forms.js:126`); el cliente solo escribe los costos.

**Evidencia, requerimiento y manual.** nota 13:80: "RN-PT-60 | Metodo, parte analizada y PLI los decide **una persona** (F-C3); la IA no". `maqueta/js/reglas.js:386` registra esa decision al guardar el F-C3. `manual/index.html:1437` (CU-54): la hoja 10 alimenta "el indicador de la parte analizada"; `manual/js/historias.js:913` (paso 47): "se calcula el indicador de la parte analizada".

**Por que es un hueco.** El sistema elige un indicador (margen sobre costos y gastos) antes de que alguien haya decidido metodo, parte analizada e indicador, y con un dato financiero que no pasa por la firma. No es IA, pero es la misma decision automatica que RN-PT-60 quiere evitar. Queda en el borde de mi dominio (lo dispara el envio del formulario del cliente).

**Correccion sugerida.** Al enviar la MAT guardar solo ingresos y costos; calcular el indicador cuando el documentador lo elija en el F-C3.

### S2-15 - H3 - C - Residuos menores

- **"Los cuatro formularios".** `manual/js/historias.js:8` (resumen de la temporada) y `:1263` (paso 65: "los cuatro formularios estan aceptados") frente a los 6 que el paso 62 acepta (MAT, F1, F2, F3, F4, F6). `maqueta/js/wizard.js:107`: "envia los formularios F1-F4 al cliente". Nota 11 del vault, lineas 112 y 132: "formularios F1-F4". Todos son restos del catalogo anterior.
- **Quien registra la presentacion.** `CASOS-DE-USO.md:13`: T-SOC "registra la presentacion"; `maqueta/js/data.js:240`: paso "Presentar (simulado) y cargar acuse" con rol T-GER; caso H08 y CU-44: los acuses los carga la cliente; `maqueta/js/ficha.js:195` (`fPresentar`) no valida rol y genera los acuses solo.
- **Externo con correo de la empresa.** En H05 y CU-11 el "asesor externo" es "Tomas Tesoreria" con correo `tomas@empresademo.test` (el dominio del cliente), invitado como Externo con la seccion F2 (`manual/index.html:774-797`). Un nombre y un correo de tercero harian creible el ejemplo.
- **Organigrama "por correo".** `manual/js/historias.js:1297` (paso 67): el documentador "adjunta el organigrama que el cliente entrego por correo para cerrar la brecha del F6". El dolor que el requerimiento quiere eliminar es justamente que la firma "recoge los insumos por correo" (nota 09:22). Mejor que el cliente lo cargue por el portal y la brecha se cierre ahi.
- **Paso duplicado.** Pasos 61 y 62 de la temporada repiten "cierra la observacion y acepta la MAT".

---

## Dudas (no confirmadas; no cuentan como hallazgo)

1. **Quien declara la brecha.** La nota 10 la pone como salida de "Analista valida"; la nota 09 la lista como estado de la solicitud de anexo sin decir quien la mueve. La maqueta la da al cliente. Falta decision de negocio (S2-02 propone "cliente propone, firma admite").
2. **RN-PT-41 (marcas de borrador).** La nota 13 dice "Alerta / Devuelve"; la maqueta bloquea el envio (`reglas.js:437-451`) y el manual lo presenta como bloqueo (CU-60). Puede leerse como "devuelve al cliente"; no lo conte como contradiccion.
3. **Estado "En revision" del formulario.** `CATALOGO-FORMULARIOS.md` lo lista (Anexo B); el codigo solo tiene Pendiente, En diligenciamiento, Enviado, Devuelto, Aceptado y No aplica. No encontre que el manual afirme ese estado para formularios; no lei el Anexo B original.
4. **Cierre de la brecha del F6** cuando el documentador adjunta el organigrama en Vinculados (paso 67 de la temporada): no verifique si el campo del F6 deja de estar en brecha.
5. **Rol C-LEC (lector del cliente)** y **precarga del ano anterior** (nota 09:55, :104, :129): no existen en la maqueta; el manual tampoco los promete. Es cobertura faltante, no contradiccion. Los prellenados que hay salen del encargo en curso, no del ano anterior.
6. **Reingreso tras vencer la sesion** (NV-D07): el caso recupera el borrador; no verifique si pide de nuevo el segundo factor (por S2-07 lo esperable es que no).
7. **No leidos completos:** nota 22 del vault, casos NV-C y NV-D (salvo NV-D07), y los casos R, M, N, P, Q, T (solo su reflejo en CU-49 a CU-54 del manual).

## Revisado y sin hueco

- Campos de F1 a F6 y MAT en `forms.js:46-133` frente a la seccion 2 de `CATALOGO-FORMULARIOS.md` y al catalogo de la nota 09:114-118 (F2 con 40 riesgos en 7 familias, F4 en 10 bloques, MAT de 10 hojas con "Reporte Operaciones" prioritaria): coinciden.
- El F5 esta rotulado PROPUESTA en pantalla y en el manual; los factores de control del F2 (1 / 0,6 / 0,3) estan declarados como propuesta de la maqueta (ya reconocido en `AUDITORIA-SIMULACIONES.md`).
- "No aplica" solo lo marcan gerente o socio, con motivo, y queda fuera de C-ARR (`forms.js:325-334`); el marcado automatico de F5 y F6 al crear el encargo coincide con CU-52.
- C-ARR la aprueba solo el socio (`ficha.js:174`) y exige todos los formularios que aplican en Aceptado (`ficha.js:177`); el gerente recibe el rechazo, como dice el paso 64 de la temporada.
- La declaracion de veracidad es obligatoria para enviar y queda a nombre de quien envia (H13).
- Un colaborador no puede enviar un formulario asignado a otro; el intento queda en la bitacora (H15); "Mi equipo" solo lo ve el C-ADM.
- Ciclo de la observacion Abierta, Respondida, Cerrada, y no se acepta con una observacion sin cerrar (`forms.js:387-388`), como dice CU-19.
- Archivo de otro cliente por URL directa: 403 con usuario e IP en la bitacora del encargo dueno (H06, CU-12); el cliente solo ve sus propios archivos, tres pestanas y ningun codigo interno.
- Invitacion de 72 horas: vencida no deja entrar y la firma la reenvia (H04); un externo sin fecha de vencimiento se rechaza en las dos rutas (RN-PT-98).
- Autorizacion de datos (Ley 1581) obligatoria para entrar la primera vez (H03).
- Avisos que no bloquean: segmentos que no suman 100 % (RN-PT-46) y umbral del pais por pais en el F6: codigo y manual coinciden. El bloqueo de RN-PT-51 en el portal (mas estricto que la nota 13) ya esta reconocido en el texto de CU-20.
- Acuses: los carga la cliente, con C-EMI aprobada, de 9 a 14 digitos; con el ultimo el encargo pasa a Presentado (H08). El manual declara que el largo es regla de la maqueta.
- Enlaces de descarga de 15 minutos con registro de cada descarga (H07).
- Tamanos, antimalware, SHA-256 y carga por partes: simulados y reconocidos como tales en `AUDITORIA-SIMULACIONES.md` y en el "Alcance de la maqueta" de CU-17. Detalle: en la lista de archivos del cliente la huella aparece sin la palabra "simulado" (`doc.js:305`).
- NV-D07 (sesion vencida a los 40 minutos sin actividad): compatible con el tope de 15 minutos del requerimiento.
