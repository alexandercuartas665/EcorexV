# Anexos de la auditoria de cabo a rabo (2026-12-21)

Informe principal: `../AUDITORIA-CABO-A-RABO.md`.

Cada anexo es el informe completo de un auditor: tabla de hallazgos, detalle con evidencia
(archivo y linea de la maqueta o del manual, y nota o norma del otro lado), correccion
sugerida, dudas sin confirmar y lo revisado sin hueco.

| Anexo | Dominio | Hallazgos |
|---|---|---|
| `detalle-1-sujecion-plazos-sanciones.md` | Parametros, sujecion, vencimientos, sanciones, alta | S1-01 a S1-18 |
| `detalle-2-formularios-portal.md` | Formularios F1 a F6 y MAT, portal del cliente, C-ARR | S2-01 a S2-15 |
| `detalle-3-matriz-1125-analisis.md` | Matriz, F120 / formato 1125, analisis economico | S3-01 a S3-17 |
| `detalle-4-documento-calidad-emision.md` | Documento, calidad, compuertas, emision, maestro, pais por pais | S4-01 a S4-23 |
| `detalle-5-operacion-roles-novedades.md` | Operacion, segregacion, novedades NV, atajos | S5-01 a S5-21 |
| `detalle-6-temporada-historias-manual.md` | Temporada t1, historias h1 a h16, manual general, cobertura | S6-01 a S6-22 |
| `detalle-7-contraste-legal.md` | 59 afirmaciones legales contra fuentes publicas | S7-01 a S7-59 |

Notas:

- Las rutas son relativas a `docs/precios-transferencias/`. "nota NN" es la nota de la
  Capa 12 del vault (no esta en este repositorio).
- Los anexos mencionan guiones temporales (`harness.js`, `t1.js`, `t2.js`, `calc3.js`) con
  los que se ejecuto la logica de la maqueta sin navegador. No se guardaron: cargan los
  mismos .js de `maqueta/js/` en el orden de `maqueta/index.html`.
- Las citas del vault sustituyen el nombre de la firma por "la firma".
- Ningun hallazgo esta corregido. La maqueta, el manual y el vault quedaron como estaban.
