# ADR-0244 - Recorrido de la actividad en el lector movil (viene de / esta en / pasa a)

- Estado: aceptado
- Fecha: 2026-12-15

## Contexto

El lector del tablero movil mostraba la tarjeta leida, pero con flujo no decia a que estado iba a pasar ni de cual
venia. Ademas, con flujo manda el paso vigente y no la columna: si la tarjeta se movio a mano mas adelante que su
flujo, avanzar la DEVUELVE de columna sin aviso. Y solo el asignado del paso podia avanzar, asi que un paso sin
asignar no lo movia nadie desde el celular.

## Decision

1. El lector muestra tres estados: viene de, esta en, pasa a (una fila por ruta cuando hay decision).
2. Con flujo sigue mandando el flujo. Si al avanzar la tarjeta retrocede, se advierte en rojo antes de confirmar.
3. Avanza cualquiera que vea el tablero (habilitado para movil) y queda en la bitacora de la tarea. Los pasos con
   formulario o con decision siguen siendo de su responsable; si el paso no tiene ninguno configurado, de quien vea
   el tablero. Los pasos de un agente de IA o que esperan el enlace del cliente no se avanzan desde aqui.
4. La regla de rutas vive en un solo sitio (`FlowRoutePreview`) y la usan el motor y la vista previa.
5. `TaskItem.PreviousColumnId` se sella en el interceptor de guardado, no en cada sitio que mueve la tarjeta. Para
   las tareas anteriores se reconstruye con la bitacora y los pasos del flujo; si no cuadra, no se muestra.

## Consecuencias

- Lo anunciado es el destino del flujo. Una regla autonoma puede avanzar mas: la franja lo dice y el aviso final lee
  el estado real.
- Un `ExecuteUpdate` sobre `ColumnId` no pasa por el interceptor y no sella la columna previa.
- `GetTaskCurrentStepAsync` y `CloseTaskStepAsync` de formularios se retiran: los reemplaza `ITaskStageService`.
- Migracion dual `AddTaskPreviousColumn`: una columna nula, sin FK ni relleno.

## Alternativas

- Que mande la columna y el flujo se ponga al dia: descartada por el usuario (salta pasos y sus responsables).
- Mostrar solo el estado nuevo: no deja ver que la tarjeta se devuelve.
