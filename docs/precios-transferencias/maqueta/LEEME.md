# Maqueta - Modulo Precios de Transferencia (Capa 12)

SIMULACION: modulo en diseno, no construido. Datos ficticios; nada se guarda en un servidor
(el estado vive en el localStorage del navegador con prefijo `pt.`).

## Como abrirla

Abrir `index.html` en el navegador (doble clic) o servir la carpeta:

```powershell
python -m http.server 8775
```

y entrar a http://127.0.0.1:8775/index.html

## Que contiene

| Pestana | Que se puede hacer |
|---|---|
| Encargos | Grilla completa: filtros Y/O, guardados, agrupar con subtotales, ordenar multi, columnas fijas, tarjetas, CSV, marcar fila, KPIs clicables. Clic abre la ficha del encargo. |
| Clientes | Directorio de clientes de la firma (o entidades del grupo en modo Mi empresa). |
| Programador | Una programacion por obligacion (DI, IL, IM, CbC): dias antes del vencimiento, responsable, pausar, disparar ahora. |
| Tablero PT | Kanban de las tareas disparadas; arrastrar respeta compuertas C-ARR, C-AM, C-EXT, C-EMI. |
| Calendario | Vencimientos por ultimo digito del NIT, CbC y fechas de disparo. |
| Parametros | UVT, topes y plazos por ano gravable con fuente; solo la socia aprueba (segregacion). |
| Simulador de casos | 28 casos paso a paso con cursor simulado; "Correr todos" verifica cada resultado. |

Ficha del encargo: resumen con obligaciones y fuente, vinculados, matriz de operaciones
(validaciones V1/V2/R1125/RN-PT-51), formularios F1-F4 (portal del cliente), analisis
economico (rango intercuartil del DUR y ajuste a la mediana), flujos y tareas, calculadora
de sanciones (ET 260-11) y bitacora.

Selector superior: **Firma** (gestiona varios clientes) o **Mi empresa** (autogestion).
Cambiar de usuario (abajo a la izquierda) muestra lo que ve cada rol, incluida la cara del cliente.

Casos automaticos del simulador interno: `../CASOS-SIMULADOR-MAQUETA.md`. Manual simulado (48 casos, 8 historias): `../manual/` y `../CASOS-DE-USO.md`.
