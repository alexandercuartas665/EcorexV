# ADR-0248: Informe de compra interactivo, en pantalla, HTML y Excel (Pronosticos)

- Estado: Aceptado
- Fecha: 2026-12-16
- Modulo: Pronosticos
- Relacionados: ADR-0234 (metodos), ADR-0236 (del pronostico a la compra), ADR-0237 (opciones por tipo), ADR-0245 (cada cuanto se compra)

## Contexto

La tabla del modelo dice cuanto comprar, pero no lo explica ni se puede llevar a otra parte. Un cliente respondia eso con un
Excel armado a mano: que comprar, por que, con que metodo y que pasa si cambian las ventas o la entrega. Se aprobo una maqueta
interactiva (`docs/pronosticos/maqueta/informe-compra.html`). Faltaban dos datos: el pedido minimo del proveedor y la fecha y
el documento de lo que viene en camino.

## Decision

1. **Una sola plantilla** (`informe-compra.html`, recurso embebido) para la pantalla y para el archivo que se descarga. Lleva
   los datos en un JSON y no pide nada a internet: se abre sin conexion y sin entrar a ECOREX.
2. **Las cuentas estan dos veces**: en C# (`InformeCompra`, sobre `PronosticoInventario`, `PronosticoSemaforo` y `PronosticoOtros`) para el
   Excel y las pruebas, y en JavaScript dentro de la plantilla para que "que pasa si" responda al instante y tambien en el
   archivo. Si cambia una, cambia la otra.
3. **En pantalla va en un marco aislado** (`sandbox` sin `allow-same-origin`): los nombres vienen de datos del cliente. Solo
   manda mensajes (aprobar, metodo, contra pedido, descargar) y el servidor revisa los permisos. Los textos se escapan al
   escribir el JSON y otra vez al pintarlos.
4. **El "que pasa si" y las cantidades escritas no cambian el modelo.** Si cambian el modelo: elegir otro metodo y "contra pedido".
   Aprobar abre la misma ventana de siempre, con las cantidades del informe. El archivo descargado es una copia para consultar.
5. **Pedido minimo** por articulo (`pronostico_articulos.minimo`). La sugerencia sube al minimo y luego al empaque completo, para todos los
   tipos de inventario. Si no hace falta comprar, el minimo no obliga.
6. **Documento** es un papel mas de los Contenedores de existencias ("Orden de compra"). Nace en los que ya existen cuando el archivo lo trae.
7. **Lo que no se vende hace 12 meses no se sugiere** y sale como "Sin venta".

## Consecuencias

- Migracion dual aditiva `PronosticosPedidoMinimo`: una columna nula.
- Cambia la sugerencia de modelos que ya existen en dos casos: articulos con empaque que no eran de ferreteria, y articulos sin ventas
  en 12 meses (pasan a cero).
- Con mas de 1.000 articulos, la comparacion de metodos solo va en los 1.000 mas urgentes, para que el archivo no pese demasiado.
- El archivo lleva costos y proveedores: quien lo recibe los ve.

## Por decidir

- Enviar el informe solo, por correo o WhatsApp, al terminar el calculo.
