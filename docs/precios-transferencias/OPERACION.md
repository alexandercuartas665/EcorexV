# Entregables y operacion en la maqueta (ola D)

> Cuarta ola de la lista "que le faltaria a un auditor" (2026-12-20). Codigo:
> `maqueta/js/operacion.js`. Casos del simulador: OP01 a OP10 (grupo
> "Entregables y operacion"). Todo es simulado: no hay DIAN, correo, push ni
> biometria reales.

Lo que ya existia y no se repite aqui: marca de agua BORRADOR y version publicada
inmutable (ola B, caso S23; caso G09), la lista R1125-01 a 15 sobre la matriz
(ola B, RN-PT-50) y la edicion simultanea de una seccion con conflicto visible
(novedad NV-D02, regla 8 de ECOREX: concurrencia optimista).

## 1. Chequeo del XML 1125 (RN-PT-50 sobre el archivo)

La lista R1125 de la ola B revisa la **matriz**. Este chequeo revisa el **archivo**,
que es lo que se presenta: el que descargo la firma o uno armado en otro sistema.

| Chequeo | Que revisa |
|---|---|
| X01 | XML bien formado |
| X02 | Codificacion ISO-8859-1 declarada |
| X03 | Nombre `Dmuisca_` con formato 01125 version 13 |
| X04 | Encabezado: formato 1125, version 13, ano y periodo |
| R1125-01 / 02 | Naturaleza de la operacion solo en los tipos 61 a 63 |
| R1125-03 | Tipos 30 a 58 con costo o deduccion |
| R1125-05 | Prestamos (13 y 42) con principal y saldo |
| R1125-06 / 07 | Indicador vacio con PC; obligatorio con PR, CA y TU |
| R1125-10 | Resultado fuera del rango con ajuste |
| R1125-11 | Extranjeros (documento 43) con NIT de la serie 444444001 |
| R1125-12 | Zona franca (vinculacion 6) con NIT colombiano (31) y pais 170 |
| R1125-14 | CantReg y ValorTotal del encabezado = registros y suma |
| X15 | Coincide con la matriz vigente (numero de operaciones, suma y ano) |

Un chequeo sin registros a los que aplicar dice "No aplica" y por que. El resumen es
"15 de 15 sin errores" o "n de 15 incumplen".

- **Archivo descargado** (OP01): Matriz > Ver XML > Descargar > "Chequear este XML".
  Tambien en la seccion "Chequeo del XML 1125" de la pestana Matriz.
- **Desactualizado** (OP02): si la matriz cambia despues de descargar, X15 incumple y
  aparece "Regenerar y descargar desde la matriz".
- **Traido de otro sistema** (OP03): "Cargar un XML para chequear" (selector simulado).
  El ejemplo trae tres errores tipicos: UTF-8, un extranjero con su ID tributario en vez
  de la serie 444444001 y CantReg que no cuadra.

Hallazgo de la ola: el XML de ejemplo de la maqueta ponia documento 43 y el ID
tributario a todos los vinculados, incluida la zona franca colombiana. Se corrigio el
generador (`doc.js`): documento 31 con el NIT para la vinculacion 6, serie 444444001+
para los extranjeros (un numero por vinculado, estable en el encargo) y el atributo de
naturaleza de la operacion para los tipos 61 a 63.

[Verificar] La serie 444444001 y los atributos exactos contra el Anexo T6.3 de la
Res. DIAN 227 de 2025; el XML sigue marcado "no se presenta".

## 2. Hora Colombia y UTC (regla 9 de ECOREX; nota 12 del requerimiento)

- Cada evento de la bitacora guarda fecha y hora. Se muestran en **hora Colombia
  (UTC-5, sin horario de verano)**; el selector "Ver las horas en" cambia a **UTC**.
- El **vencimiento legal es una fecha** del calendario colombiano, sin hora. Presentar a
  las 23:40 del dia del vencimiento es **en plazo** aunque en UTC ya sea el dia
  siguiente (OP05).
- El reloj de la maqueta tiene, ademas de los dias, la **hora del dia**. En la maqueta
  la hora avanza 3 minutos por evento; adelantar dias la deja en 08:00.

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
- "Aprobar la emision" pide **confirmar con la huella o el PIN del telefono**
  (simulado) y corre las mismas validaciones de la C-EMI. La bitacora dice "desde el
  celular" con la hora (OP09). "Devolver con comentario" deja el comentario y anula el
  enlace.
- El enlace es **personal**: otro usuario recibe acceso denegado y el intento queda en
  la bitacora (OP10). Usado o devuelto, ya no sirve.

## Lo que sigue simulado

Envio del enlace (push o correo), biometria, presentacion ante la DIAN y estructura
exacta del XML. Los numeros de reglas nuevas no se asignan: los decide el requerimiento.
