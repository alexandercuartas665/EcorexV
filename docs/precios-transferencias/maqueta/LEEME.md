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
| Tareas | El tablero de tareas DEL SISTEMA (Administrar actividades, PRY-0071): filtros por chips, alcances equipo/mias/no asignadas, vistas tablero/lista/calendario/Gantt. Cada tarjeta es una tarea que abre con su flujo BPMN (etapa actual y compuertas) y sus formularios vinculados; moverla respeta C-ARR, C-AM, C-EXT, C-EMI. |
| Flujos | Los flujos FLW-PT en el disenador de flujos del sistema (modulo 000291): nodos, cargo, SLA, formularios y reglas de salida; las compuertas salen por Aprobado o Devuelto. |
| Formularios | F1 a F4 y F-C3 en el constructor de formularios del sistema (motor EAV, modulo 000131): estructura, vista navegador/tableta/movil y reglas por campo. |
| Calendario | Vencimientos por ultimo digito del NIT, CbC y fechas de disparo. |
| Cartera | Encargos activos por color y etapa, vencimientos de las proximas 6 semanas por semana y encargos en rojo con su motivo. |
| Parametros | UVT, topes y plazos por ano gravable con fuente; solo la socia aprueba (segregacion). |
| Biblioteca | Arbol del informe local por version, subtitulos nuevos (solo metodologia), encargos anclados y mejora continua por hallazgos repetidos. |
| Simulador de casos | 108 casos paso a paso (60 + 48 novedades) con cursor simulado; "Correr todos" verifica cada resultado. |

Ficha del encargo: resumen con obligaciones y fuente, vinculados, matriz de operaciones
(validaciones V1/V2/R1125/RN-PT-51), formularios F1-F4 (portal del cliente, con observaciones por campo,
brechas, plantilla del F2, veracidad y expediente con huella), analisis economico (rango
intercuartil del DUR, ajuste a la mediana, casilla 86 y F-C3), documento del informe local
(arbol de la biblioteca, borradores IA simulados, verificacion cruzada, residuos y publicacion),
flujos y tareas (diagrama BPMN), calculadora de sanciones (ET 260-11, dias calendario o habiles) y bitacora.
El encargo nace en Borrador y lo activa la socia; el cliente entra con doble factor y descarga
con enlaces de 15 minutos. Un encargo de cliente nuevo se puede llevar de punta a punta: el asistente
registra al administrador del portal (se invita al activar), el analisis importa comparables de la base
con fuente y fecha (simulado) y el F3 enviado calcula el indicador de la parte analizada.

Vida visual (como Mantenimientos): el resumen trae el "pulso del encargo" (anillos de vencimiento y avance,
reloj en vivo, horas del equipo que se actualizan solas y etapas animadas), el analisis economico anima el rango
intercuartil y un medidor de donde cae la parte analizada, y el portal del cliente llena sus anillos de avance.

Selector superior: **Firma** (gestiona varios clientes) o **Mi empresa** (autogestion).
Cambiar de usuario (abajo a la izquierda) muestra lo que ve cada rol, incluida la cara del cliente.

Casos automaticos del simulador interno: `../CASOS-SIMULADOR-MAQUETA.md`. Manual simulado (48 casos; simulador con la temporada completa, 12 historias y los 108 casos con veredicto, 48 de ellos novedades con su seccion en el manual): `../manual/` y `../CASOS-DE-USO.md`.
