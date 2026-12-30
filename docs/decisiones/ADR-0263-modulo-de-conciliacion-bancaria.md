# ADR-0263: Modulo de Conciliacion bancaria

- Estado: Aceptado (olas 1 y 2 en la rama `feat/conciliacion-bancaria`, sin integrar)
- Fecha: 2026-12-25
- Relacionados: ADR-0225 (Mantenimientos: patron de modulo, estilos y runner), motor de tabla `EcxGrid` (ADR-0207),
  manual simulado `conciliacion-bancaria` en PROYECTOS (65 casos auditados, aprobado por el usuario para desarrollar)

## Contexto

Cada mes el auxiliar contable compara el extracto del banco con el auxiliar de su programa contable, en Excel. El
usuario pidio un modulo con la misma parrilla de Mantenimientos y Conciliar DIAN, y antes una simulacion con los casos
que pasan de verdad. Esa simulacion es la especificacion: el motor en .NET debe dar los mismos resultados.

## Decision

1. **Motor puro** (`CbanMotor`): trabaja sobre las entidades en memoria, sin base de datos. El servicio carga el agregado,
   llama al motor y guarda en una transaccion. Asi se compara renglon por renglon con la maqueta.
2. **Reglas y busquedas son calculos fijos del sistema**, no reglas libres ni IA. Se prenden, se apagan y se ajustan dentro
   de limites. Una busqueda avanzada solo propone; el servidor vuelve a calcular lo que la persona confirma.
3. **Nada se adivina.** Dos pagos iguales el mismo dia, dos candidatos o un cheque con otro numero quedan para una persona.
4. **Toda diferencia termina en un comprobante**, tambien los centavos (539581 / 429581). No se envia con algo por explicar.
5. **Separacion de funciones**: quien la trabaja queda anotado y no la puede revisar. El contador revisa y el representante
   aprueba; la firma se puede apagar por cuenta.
6. **El cierre exige lo que hay en el programa contable**: se exporta a Excel, se vuelve a cargar el auxiliar y cada
   comprobante se reconoce por fecha y valor (el numero lo pone el otro programa).
7. **Reabrir conserva el mes siguiente**: queda en pausa y se actualiza al cerrar otra vez.
8. **Concurrencia**: la version que ve la persona viaja en cada llamada; si cambio, no se aplica.
9. Las conciliaciones se anulan, no se borran. La bitacora solo agrega.

Modelo: 14 tablas `cban_*` (migracion dual `AddConciliacionBancaria`, solo agrega). Rutas `conciliacion-bancaria` y
`conciliacion-bancaria-config`, con permisos por menu.

## Diferencias con la maqueta (a proposito)

- El archivo se reconoce por su contenido (SHA-256), no por su nombre.
- Si el archivo trae movimientos de otro mes se rechaza, aunque sean pocos.
- Si el extracto no trae un saldo que vaya corriendo renglon por renglon, la persona escribe el saldo final.
- Un archivo nuevo al que le faltan movimientos ya cargados se rechaza en vez de mezclarse.
- Un mes solo se crea si el anterior esta cerrado y es el que sigue.
- El recaudo de un cliente pide el nombre: sin tercero, cartera no cuadra.
- En la comprobacion con el programa contable, solo se avisa "otro valor" si difiere hasta el 20 %.

## Ola 3 (2026-12-26)

- **Rechazar un comprobante en revision**: lo hace el contador con motivo. Su renglon vuelve a quedar por resolver, no se
  puede aprobar y hay que devolver. Rechazar es revisar: no convierte al contador en autor.
- **Tareas en el tablero** (`cban_tareas`, `CbanTareasService`): son tareas normales del concepto que se elija en
  Configuracion (con tablero y sin flujo; sin concepto no se crean). Salen al preguntar algo de un renglon, al enviar, al
  devolver, al pasar a firma y cuando una consignacion sin dueno cumple su plazo (barrido cada hora, avisa una vez). El
  modulo cierra las suyas al avanzar el paso y las pasa a la columna final; si el tablero exige concepto de cierre
  (ADR-0123), usa "Resuelto" o, si no lo tiene, el primero de su lista. La conciliacion guarda primero y despues crea la tarea: si el tablero falla,
  el paso queda hecho y el aviso lo dice. No van en una sola transaccion a proposito.
- **Extracto en PDF** (`CbanPdfService`): lo lee el agente que se elija (Gemini o Claude reciben el PDF; los demas,
  imagenes de hasta 12 paginas) y el consumo queda en `AiUsageLog`. El PDF sale hacia el proveedor de ese agente. La IA
  solo transcribe: el sistema marca los renglones cuyo valor no sale con el saldo impreso, la persona corrige y confirma, y
  no se carga si no cuadra saldo inicial + movimientos = saldo final. La bitacora dice quien confirmo y cuanto corrigio.
  El auxiliar contable sigue solo en Excel o CSV.
- Migracion dual `CbanTareas`: una tabla y dos columnas en `cban_ajustes`. Solo agrega.

## Cheque devuelto de un cliente (2026-12-26)

- Clase sembrada `cheque_devuelto`: solo para dinero que el banco saco y no esta en libros. Vuelve a cargar la cartera
  (130505, se cambia en Configuracion) a nombre del cliente. Sin nombre del cliente no se puede usar; el NIT se pide pero
  puede ir vacio, igual que en el recaudo. Las empresas que ya usaban el modulo la reciben sola, sin migracion.
- No se clasifica sola por la descripcion: el extracto no dice quien giro el cheque.
- Al conciliar varios renglones con una diferencia, la pantalla pedia cliente y NIT pero no los guardaba. Ya se guardan, y
  ahi tambien es obligatorio el cliente.
- El caso no esta entre los 65 del manual: salio de la prueba con un PDF escaneado.

## NIT del banco (2026-12-27)

- Decidido por el usuario: **solo avisar**. La pestana Ajustes dice que la cuenta no tiene el NIT antes de proponer, y
  despues nombra los comprobantes propuestos que salieron a nombre del banco sin NIT. Deja enviar; el contador decide.
- Escribir el NIT en la cuenta no cambia los comprobantes que ya salieron: hay que rechazarlos y proponerlos otra vez.
  Los renglones conservan su clasificacion, asi que no se repite ese trabajo.

## Corregir un reparto (2026-12-27)

- Los valores repartidos (cuota de credito y datafono) se pueden cambiar mientras el renglon no tenga comprobante. Si se
  rechaza el comprobante, el renglon vuelve con lo que se habia escrito y se corrige con "Corregir reparto".
- Un 0 en intereses se acepta: el sistema no sabe si la cuota los trae. Lo ve el contador al revisar.

## Pendiente

- Plan de cuotas de la tarjeta; unidades de la fiducia.
- Decidido por el usuario el 2026-12-25: la retencion de la fiducia va a 135515; el error en libros, a la cuenta puente
  138095; el datafono lleva un comprobante por cada abono del banco, aunque cubra ventas de varios dias; las demas
  cuentas de ejemplo se quedan y cada empresa las cambia. El contador todavia no las ha validado.
- Todas las cuentas se cambian en Configuracion: las de clase en la clase, y las
  otras 11 (reparto, centavos, diferencia en cambio y consignaciones decididas) en `cban_ajustes.cuentas_json`, que
  solo guarda las que la empresa cambio (migracion `CbanCuentasDeAsiento`).
