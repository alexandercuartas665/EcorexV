# ADR-0242: Cartera, cuando pagaria cada cliente (Pronosticos, ola 7)

- Estado: Aceptado (ola 7, parte 4)
- Fecha: 2026-12-11
- Modulo: Pronosticos
- Relacionados: ADR-0233 (existencias en un Contenedor), caso CU-39, maqueta `futuro.js` (cartera)

## Contexto

Las facturas vencen en una fecha, pero cada cliente paga a su manera. Tesoreria quiere saber cuanto dinero entraria
de verdad en las proximas semanas y que facturas casi seguro se van a atrasar.

## Decision

1. **Las facturas viven en un Contenedor de datos NORMAL**, como las existencias (ADR-0233). La tabla nueva
   `cartera_contenedores` solo guarda que columna es cada cosa: cliente, factura, valor, emitida, vence y pagada.
   Migracion aditiva en PostgreSQL y SQL Server. Se crea desde `/pronosticos/cartera` y se llena con un archivo
   (o una conexion del Contenedor). La carga actualiza por numero de factura, nunca borra, y es todo o nada.
2. **Prediccion por cliente, con lo que ha pagado.** De sus ultimas 8 facturas pagadas se mira cuantos dias se paso
   (pagada menos vence). La fecha probable es el vencimiento mas la mediana; el rango va del percentil 25 al 75. La
   probabilidad de atraso se suaviza con la de todos los clientes ((tarde + 2 x tasa) / (n + 2)). Con menos de 3
   facturas pagadas el cliente se parece a todos. Si la factura ya se vencio, solo cuentan los atrasos al menos asi de
   largos; si nunca se vio uno asi, se suponen 7 dias mas. Nunca se predice una fecha antes de hoy.
3. **Avisos**: mas de 70 % "Muy probable que se atrase", mas de 40 % "Puede atrasarse", vencida "Ya se vencio".
   Todo es **[REGLA DE EJEMPLO]**: los numeros los decide el usuario.
4. **Solo lee.** Una prediccion nunca registra un pago ni cambia una fecha; la pantalla lo dice.
5. Pantalla: 4 indicadores (por cobrar, vence en 30 dias, entraria en 30 dias, en riesgo), barras por semana de lo que
   vence contra lo que se pagaria, tabla por factura y detalle con los atrasos de sus ultimas facturas. Tarjeta
   "Cartera" en la lista de modelos.

## Consecuencias

- El calculo es puro (`CarteraCalculo`) y tiene pruebas unitarias; crear, cargar y leer tienen prueba de integracion.
- Permisos: ver con `pronosticos/modelos:View`; crear y cargar con `pronosticos/historicos:Edit`.
- No usa IA ni consume cupos.
