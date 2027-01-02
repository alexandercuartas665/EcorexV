# Entregables y operacion en la maqueta (ola D)

> Cuarta ola de la lista "que le faltaria a un auditor" (2026-12-20). Codigo:
> `maqueta/js/operacion.js`. Casos del simulador: OP01 a OP10 (grupo
> "Entregables y operacion"). Todo es simulado: no hay DIAN, correo, push ni
> biometria reales.

Lo que ya existia y no se repite aqui: marca de agua BORRADOR y version publicada
inmutable (ola B, caso S23; caso G09), la lista de reglas R1125 sobre la matriz
(ola B, RN-PT-50) y la edicion simultanea de una seccion con conflicto visible
(novedad NV-D02, regla 8 de ECOREX: concurrencia optimista).

## 1. Chequeo del XML 1125 (RN-PT-50 sobre el archivo)

> Reescrito el 2026-12-22 (paso 5 de `AUDITORIA-CABO-A-RABO.md`): el XML se arma con la
> estructura del Anexo T6.3 y el chequeo revisa contra esa estructura. Codigo:
> `maqueta/js/decl.js`.

La lista R1125 revisa la **matriz**. Este chequeo revisa el **archivo**, que es lo que
presenta el cliente: el que descargo la firma o uno armado en otro sistema.

| Chequeo | Que revisa |
|---|---|
| X01 | XML bien formado |
| X02 | Codificacion ISO-8859-1 declarada |
| X03 | Nombre `Dmuisca_` con formato 01125 version 13 |
| X04 | Encabezado: formato 1125, version 13, ano y periodo |
| X05 | Registros en el elemento `item`, maximo 5.000 |
| X06 | Tipo y numero de documento, vinculacion y tipo de operacion en cada registro |
| R1125-01 / 02 | Naturaleza (1 o 2) solo en los tipos 61 a 63, y esos tipos sin casillas 66 a 86 |
| R1125-03 / 04 | Egresos (30 a 58) con costo o deduccion SI o NO; el no deducible sin casillas 67 a 86 |
| R1125-05 | Prestamos (13 y 42) con principal, saldo y tasa |
| R1125-06 / 07 | Indicador vacio con PC; obligatorio con PR, CA y TU |
| R1125-08 / 09 | Margen ajustado y valor del comparable (solo si el archivo los trae) |
| R1125-10 | Resultado por debajo del rango con ajuste |
| R1125-11 | Documento 43 solo con la serie 444444001; documento 42 con el ID real |
| R1125-12 | Zona franca (vinculacion 6) con NIT colombiano (31) y pais 170 |
| R1125-14 | CantReg y ValorTotal del encabezado = registros y suma |
| X16 | Porcentajes sin signo y con 3 decimales; enumeraciones del anexo |
| X15 | Coincide con la matriz vigente (numero de registros, suma y ano) |

Son 21 chequeos. Uno sin registros a los que aplicar dice "No aplica" y por que. El resumen
es "N chequeos sin errores" o "n de N chequeos incumplen".

- **Archivo descargado** (OP01): Matriz > XML 1125 > Descargar > "Chequear este XML".
  Tambien en la seccion "Chequeo del XML 1125" de la pestana Matriz.
- **Desactualizado** (OP02): si la matriz cambia despues de descargar, X15 incumple y
  aparece "Regenerar y descargar desde la matriz".
- **Traido de otro sistema** (OP03): "Cargar un XML para chequear" (selector simulado).
  El ejemplo trae cuatro errores: declara UTF-8, pone un monto en la casilla 66 (solo
  admite SI o NO), pone documento 43 a un vinculado que si tiene identificacion fiscal y
  CantReg no cuadra.

Tipo de documento: 42 para el vinculado del exterior con identificacion fiscal, 31 para el
NIT colombiano (zona franca o nacional) y 43 con la serie 444444001+ solo para quien no
tiene identificacion. Ese ultimo caso lo declara el gerente o la socia, con motivo (caso
D05). La version anterior de esta nota lo decia al reves.

[Verificar] Para un archivo real faltan la tabla de paises de la DIAN (los codigos de la
maqueta son ilustrativos) y pasar el archivo por el prevalidador. La firma no presenta: el
XML lo presenta el cliente.

## 2. Hora Colombia y UTC (regla 9 de ECOREX; nota 12 del requerimiento)

- Cada evento de la bitacora guarda fecha y hora. Se muestran en **hora Colombia
  (UTC-5, sin horario de verano)**; el selector "Ver las horas en" cambia a **UTC**.
- El **vencimiento legal es una fecha** del calendario colombiano, sin hora. Presentar a
  las 23:40 del dia del vencimiento es **en plazo** aunque en UTC ya sea el dia
  siguiente (OP05).
- El reloj de la maqueta tiene, ademas de los dias, la **hora del dia**. En la maqueta
  la hora avanza 3 minutos por evento; adelantar dias la deja en 08:00. El proceso diario
  corre a las 05:00 de cada dia del salto: un flujo o un recordatorio que tocaba un dia
  intermedio queda en la bitacora con la fecha de ese dia, no con la del dia de llegada.

## 3. Suplencias de la aprobacion del socio (C-EMI)

Pantalla nueva "Equipo y suplencias" (menu Precios de Transferencia): quien es socio,
gerente y documentador de cada encargo, y las suplencias.

- Solo un socio delega, y en **otro socio** (Ricardo Socio, usuario nuevo de la semilla).
  [PROPUESTA] Un gerente no es suplente: la C-EMI es la revision independiente del socio.
- Por fechas (maximo 60 dias), con motivo; vence sola; quien delego la puede revocar;
  no se cruzan dos suplencias en las mismas fechas.
- La aprobacion de la emision queda reservada al **socio del encargo o a su suplente
  vigente** (antes cualquier socio podia). Sigue vigente RN-PT-93: quien aprueba no puede
  ser el documentador.
- La bitacora dice "aprobada por Ricardo Socio en suplencia de Sofia Socia (del ... al
  ...)" (OP07). Vencida la suplencia, Ricardo queda bloqueado con el motivo (OP08).

## 4. Aprobacion desde el celular

- El gerente pulsa "Pedir aprobacion al celular": se envia un **enlace personal** al
  socio del encargo (o a su suplente vigente), vence en 24 horas (simulado).
- El socio lo abre en el telefono ("Pegar un enlace" del inicio de la simulacion, ahora
  habilitado tambien para la firma): pagina para pantalla de celular con el encargo,
  vencimiento, estado del documento, compuertas, hallazgos A y residuos.
- "Aprobar la emision" pide **confirmar en un segundo paso**, en la misma
  pantalla, y corre las mismas validaciones de la C-EMI. La bitacora dice "desde el
  celular" con la hora (OP09). "Devolver con comentario" deja el comentario y anula el
  enlace.
- El enlace es **personal**: otro usuario recibe acceso denegado y el intento queda en
  la bitacora (OP10). Usado o devuelto, ya no sirve.

## Lo que sigue simulado

Envio del enlace (llega como aviso dentro del sistema), presentacion ante la DIAN, tabla de paises
de la DIAN y prevalidador del XML. Los numeros de reglas nuevas no se asignan: los decide el requerimiento.
