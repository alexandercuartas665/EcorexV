# Plan de ajustes del modulo de Compras (revision como jefe de compras)

Fecha: 2026-12-22. Decisiones tomadas una a una con el usuario.
Entrega: una ola a la vez. Cada una se prueba y se revisa en localhost antes de seguir.
Ninguna se despliega a produccion sin OK explicito del usuario.

## Ola 1 - Caja (grafica de pagos a proveedores)

Decisiones:
- Lo recibido a credito sigue como deuda y sale solo al llegar su fecha de pago. Sin boton de pagado.
- La fecha de pago sigue siendo fecha planeada + dias de credito. No cambia.
- Lo planificado sin orden y con fecha de compra pasada sale de las barras y del total, y pasa a un aviso.

Ajustes:
- Incluir las compras recibidas (Cerrado) mientras su fecha de pago sea hoy o futura.
- Quitar la barra "Atrasado". Con orden: sale al pasar su fecha de pago.
- Aviso arriba: "N compras planificadas con fecha vencida por X", con lista para reprogramar.
- Sumar el flete de la oferta, igual que en la orden de compra.
- Separar en los totales lo planificado de lo que ya tiene orden.

Limite aceptado: el sistema supone que se paga a tiempo; no mostrara facturas vencidas sin pagar.

Listo cuando: una compra recibida a credito sigue en su semana de pago, una vencida sin orden solo
aparece en el aviso, y el total de una linea coincide con el de su orden de compra.

## Ola 2 - Frenos antes de ordenar

Decisiones:
- Sin precio se puede guardar el plan, pero no generar la orden.
- Con fecha de compra pasada se avisa y se puede seguir.
- Proveedor sin contacto: bloquea la orden.

Ajustes:
- Validar en el servicio (al enviar a orden y al emitir), no solo en la pantalla.
- Decir que linea falla y por que. Boton para cargar el contacto en el mismo aviso.
- Contacto valido = al menos un telefono o un correo.
- Mensajes de error arriba, junto a la tabla, y sin las palabras "padre" e "hijos".

Listo cuando: precio 0 o proveedor sin contacto no generan orden por ningun camino.

## Ola 3 - Comparador

Decisiones:
- Canasta ordenada por cobertura; en empate, por menor sobreprecio frente al mejor precio de cada articulo.
- Con una sola oferta: "Unica oferta" y acceso para pedir mas cotizaciones. No frena la compra.

Ajustes:
- El mismo orden en Resumen, Graficas y Datos.
- "Mejor precio" y "Mejor con flete" solo con dos o mas proveedores.
- No mostrar la canasta general como si fuera del producto cuando este no tiene ofertas.

Listo cuando: con los datos locales Aceros Mapa (7/27) sale primero y Sodimac (3/27) despues de los de 6/27.

## Ola 4 - Dia a dia

Decisiones:
- La lista abre por fecha de necesidad, lo vencido en rojo y la fecha junto al producto. Sin fecha, al final.
- Al crear a mano son obligatorios fecha, unidad y area.

Ajustes:
- Respetar el orden que cada usuario ya tenga guardado.
- Las necesidades que llegan de una requisicion no se rechazan si les falta un dato: se marcan incompletas.
- Cada total dice si incluye IVA.
- Aclarar los contadores "Planificado" y "Con proveedor".
- Ocultar "Eliminar" donde no se puede; el borrado pasa a ser recuperable (soft-delete).

Requiere migracion en PostgreSQL y SQL Server (solo agrega columnas).

Listo cuando: lo mas urgente sale arriba y una necesidad eliminada se puede recuperar en la base de datos.

## Ola 5 - Productos

Decisiones:
- Al escribir un producto, sugerir los parecidos ya usados. Si es nuevo, se crea igual.
- Mismo producto con unidades distintas: se agrupa y se avisa, con acceso para corregirlas.

Ajustes:
- Comparar sin mayusculas, tildes ni espacios de mas, y con abreviaturas comunes (pulg/pulgadas, cal/calibre).
- No se cambian ni se unen los productos que ya existen.

Listo cuando: al escribir "disco de corte 7 pulgadas" se sugiere "DISCO DE CORTE 7 PULG".

## Fuera de este plan

- Aprobacion de ordenes por monto (el usuario decidio que por ahora no).
- Registro de pagos y abonos.
- Union de productos duplicados y carga del catalogo de inventario.

## Verificacion de cada ola

- Pruebas unitarias de las reglas e integracion en PostgreSQL (SQL Server corre en CI).
- Recorrido en localhost como jefe de compras, sin escribir a proveedores reales.
- Entrada en PROGRESO.md, commit y push a la rama de la ola, creada desde el tronco actualizado.
