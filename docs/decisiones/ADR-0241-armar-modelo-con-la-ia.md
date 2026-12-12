# ADR-0241: Armar un modelo de pronostico con la IA (Pronosticos, ola 7)

- Estado: Aceptado (ola 7, parte 3)
- Fecha: 2026-12-11
- Modulo: Pronosticos
- Relacionados: ADR-0234 (modelos), ADR-0237 (tipos), caso CU-38, maqueta `futuro.js` (iaArma)

## Contexto

Crear un modelo pide elegir tipo, datos, metodos, prueba y avisos. Quien no conoce el modulo prefiere decir con sus
palabras que quiere saber ("que repuestos comprar cada lunes") y que alguien le arme el modelo.

## Decision

1. **La IA propone; la persona aprueba.** `IPronosticoIaService.ProponerAsync` manda a la IA el pedido y la lista de
   historicos y existencias de la empresa (solo nombres, registros y fechas; ninguna venta). La respuesta es un JSON
   con tipo, nombre, historico, existencias, cada cuanto y lo que falta confirmar. Se convierte en un
   `PronosticoModeloEdit` que abre el asistente de 5 pasos ya lleno. **No se crea nada hasta que la persona guarda.**
2. **Por el AI Gateway de la empresa**, igual que "Mejorar con IA" de formularios: primer agente activo, proveedor y
   llave del Super Admin, cupo del plan (el cliente aplica el guardian de cupos) y consumo en `AiUsageLog` con
   fuente `pronosticos-armar`. Sin agente o sin proveedor, se dice y se ofrece el asistente.
3. **Se lee con desconfianza.** Solo se aceptan historicos y existencias de la lista (por numero); un tipo que no
   existe queda en inventario, un historico que no existe queda en el primero, y cada cosa que se tuvo que suponer se
   muestra como "Me falta". El resto queda en lo de ejemplo **[REGLA DE EJEMPLO]**: los 16 metodos, aprende con 5 anos
   y esconde 12 meses, avisos de ejemplo del tipo, a las 5 a. m. si pidio un horario.
4. **Boton "Armar con la IA"** junto a "Nuevo modelo", con un dialogo tipo conversacion como la maqueta.

## Consecuencias

- La lectura de la respuesta es pura (`PronosticoIaService.Leer`) y tiene pruebas unitarias; la llamada a la IA no se
  prueba en CI.
- Un pedido tiene tope de 600 letras.
