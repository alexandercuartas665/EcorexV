# Informe maestro y pais por pais en la maqueta (ola C)

Brecha de la lista "que le faltaria a un auditor": la maqueta calculaba si habia informe maestro (IM)
y pais por pais (CbC), pero no tenia su contenido. Fuente: nota 04 del requerimiento, secciones 1, 3,
4 y 5 (DUR 1.2.2.2.1.1, 1.2.2.2.2.1 a 1.2.2.2.2.6, 260-5 num. 2, 1.2.2.2.3.x, Res. 227 art. 1.6.4.5
y 1.6.4.6, Res. 5744/2024).

Donde vive: pestana nueva **Maestro y CbC** de la ficha del encargo (solo la firma; aparece cuando el
encargo pertenece a un grupo o tiene IM o CbC en el alcance). Modulo `maqueta/js/maestro.js`.

## Informe maestro

| Bloque | Contenido minimo (nota 04) | Insumo que exige la maqueta | Caso |
|---|---|---|---|
| IM-1 Estructura organizativa | Organigrama legal y de propiedad con la ubicacion de cada entidad | Matriz ultima y organigrama del grupo (bloque RN-PT-33 de Vinculados) | IM01 |
| IM-2 Descripcion del negocio | Factores de beneficio; 5 principales productos y los que superen el 5 % de la facturacion; mercados; reestructuraciones | Lista de productos: 5 o mas, o los listados suman 100 % (se puede traer de la MAT, simulado) | IM02 |
| IM-3 Intangibles | Estrategia, lista con propietario, acuerdos, politicas, transferencias | Lista de intangibles con propietario, o "no hay" con motivo | IM04 |
| IM-4 Actividades financieras | Forma de financiacion, entidad con funcion central y pais, politica | F4 aceptado (o No aplica) y entidad con la funcion central de financiacion | IM04 |
| IM-5 Posicion financiera y fiscal | EEFF consolidados; APA unilaterales y resoluciones | EEFF consolidados adjuntos y lista de APA ("No hay" vale) | IM04 |

- Cada bloque se redacta con IA solo con su insumo completo y lo aprueba el documentador o el gerente.
- **Idioma**: espanol o ingles (lo decide el gerente o la socia). En ingles, aviso de que la DIAN puede
  pedir la traduccion oficial; al registrar el requerimiento se calcula el vencimiento a **20 dias
  habiles** con los festivos del parametro (IM03).
- **Un solo informe del grupo**: si lo prepara la matriz, se marca y se adjunta; los cinco bloques
  quedan "Cubierto por el informe del grupo" (IM05).

## Pais por pais

- **Rol de la entidad** (gerente o socia): integrante que notifica; matriz ultima residente (num. 1);
  sustituta designada (num. 2); matriz extranjera no obligada, sin intercambio o con incumplimiento
  sistemico (num. 3). Presenta solo si ademas los ingresos consolidados del ano anterior llegan a
  81.000.000 UVT; si no, notifica. Antes la maqueta solo contemplaba la matriz colombiana (CB01).
- Si presenta: vencimiento el 10.o dia habil de diciembre del ano siguiente y aviso de que la sancion
  es la del **art. 651 ET**, no la del 260-11 (CB01).
- **Tabla por jurisdiccion** (OCDE Accion 13): ingresos vinculados y no vinculados, utilidad antes de
  impuestos, impuesto pagado y causado, capital, utilidades acumuladas, empleados, activos tangibles y
  entidades con su actividad. Errores A: tabla vacia, falta Colombia, jurisdiccion sin entidades.
  Alerta B: los ingresos no cuadran (1 %) con los consolidados. El XML (ilustrativo) no se genera con
  errores A (CB02).
- **Notificacion**: con DI, casillas 37 a 44 del F120 (el contenido exacto de cada casilla queda
  [Verificar] contra el formulario vigente); sin DI, borrador de correo a preciostransferencia@dian.gov.co
  (simulado: la maqueta no envia correos). Los datos se traen del F6 (CB04, CB05).

## Semillas

FARMA DEMOSTRATIVA (matriz colombiana, presentado) trae el IM aprobado y el CbC con tres
jurisdicciones que cuadran con los consolidados, XML y notificacion completa (CB03).

## Sigue simulado

La lectura de la MAT para los productos, la redaccion con IA, el XML y el correo. La estructura del
XML y el contenido exacto de las casillas 37 a 44 estan por verificar contra la DIAN.
