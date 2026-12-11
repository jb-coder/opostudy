# 0075 — Fichas de repaso del Bloque I

- **Issue:** #203
- **Milestone:** v0.13.0
- **Estado:** lista

## Objetivo
Tablas de consulta rápida con plazos, órganos, mayorías y cifras del Bloque I. Son los datos que más se olvidan y de los que más se pregunta. Cada fila cita su artículo y se comprueba contra el texto consolidado del BOE. Las fichas viajan con el contenido sin conexión, así que se leen sin red. Esta issue crea el formato, la pantalla y las primeras fichas: plazos de la LPAC y mayorías del régimen local.

## Alcance
**Incluye:**
- Formato `content/exams/<exam>/review-sheets/<slug>.json` con su JSON Schema. El importador lo valida y lo importa.
- Tabla `review_sheets` y su migración.
- Las fichas dentro de `GET /exams/{examId}/offline-content`, que ya tiene ETag. No hay endpoint nuevo.
- En Temas, una tarjeta «Fichas de repaso» que abre la lista de fichas y, desde ella, cada ficha. Funciona sin conexión.
- Contenido inicial: 4 fichas (ver «Contenido inicial»).
- Glosario del ADR, roadmap y CHANGELOG.

**No incluye:**
- Fichas de los temas 1 y 6-8 (Constitución, personal, presupuesto y contratos). Van en una issue de seguimiento para un milestone posterior.
- Edición de fichas, notas o favoritos sobre ellas, búsqueda dentro de las fichas y preguntas generadas a partir de ellas.
- Tablas con celdas combinadas o texto enriquecido (negritas, enlaces dentro de una celda).

## Diseño
### Dominio
Glosario del ADR (se añade antes de escribir código): «Ficha de repaso → `ReviewSheet`», «Sección de ficha → `ReviewSheetSection`», «Fila de ficha → `ReviewSheetRow`».

`OpoStudy.Domain/Exams/ReviewSheet.cs`, una entidad con `Guard` y códigos de error `review_sheet.*`, igual que `Topic` y `PracticalCase`:
- `ReviewSheet`: `Id`, `ExamId`, `TopicId`, `Slug`, `Title`, `Sources` (lista de URL), `SourceVerifiedOn` (`DateOnly`) y `Sections`. Métodos `Create(...)` y `Update(...)`.
- `ReviewSheetSection(string Title, IReadOnlyList<string> Columns, IReadOnlyList<ReviewSheetRow> Rows, string? Note)`.
- `ReviewSheetRow(IReadOnlyList<string> Cells, string Reference)`.

Invariantes (cada uno con su código):

| Regla | Código |
|---|---|
| `Slug` en kebab-case (`^[a-z0-9]+(-[a-z0-9]+)*$`), de 3 a 80 caracteres | `review_sheet.invalid_slug` |
| `Title` no vacío, de 120 caracteres como máximo | `review_sheet.invalid_title` |
| `Sources`: entre 1 y 5, todas `https://www.boe.es/`, sin repetir | `review_sheet.invalid_sources` |
| Entre 1 y 10 secciones | `review_sheet.invalid_sections` |
| Título de sección no vacío, de 120 caracteres como máximo | `review_sheet.invalid_section_title` |
| Entre 2 y 4 columnas, no vacías, de 40 caracteres como máximo y únicas dentro de la sección | `review_sheet.invalid_columns` |
| Entre 1 y 40 filas por sección | `review_sheet.invalid_rows` |
| Cada fila tiene tantas celdas como columnas tiene la sección. Ninguna celda está vacía y ninguna pasa de 300 caracteres | `review_sheet.invalid_cells` |
| `Reference` no vacía, de 120 caracteres como máximo (p. ej. «Art. 21.3 LPAC») | `review_sheet.invalid_reference` |
| `Note`, si existe, de 500 caracteres como máximo | `review_sheet.invalid_note` |

Los textos se guardan tal cual, sin `Trim` silencioso: un espacio al principio o al final es un error de contenido (`invalid_*`).

### Formato de contenido
`content/exams/malaga-programador-c1/review-sheets/<slug>.json`, con el esquema `content/schema/review-sheet.schema.json`:

```json
{
  "$schema": "../../../schema/review-sheet.schema.json",
  "slug": "lpac-plazos-procedimiento",
  "topic": "lpac-fases-procedimiento",
  "title": "Plazos del procedimiento",
  "sources": ["https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565"],
  "sourceVerifiedOn": "2026-12-11",
  "sections": [
    {
      "title": "Iniciación",
      "columns": ["Trámite", "Plazo", "Cómputo"],
      "rows": [
        { "cells": ["Subsanar la solicitud", "10 días", "Hábiles"], "reference": "Art. 68.1 LPAC" }
      ],
      "note": "Texto opcional bajo la tabla."
    }
  ]
}
```

- La primera columna nombra la fila (el trámite, el órgano o el acuerdo). Las demás son sus datos.
- `slug` es igual al nombre del fichero. `topic` existe en `exam.json`. Los slugs son únicos dentro de la oposición.
- `sourceVerifiedOn` no puede ser una fecha futura (la misma regla que en las preguntas).

### Importador
- `ContentReader.CheckStructure` admite la carpeta `review-sheets/`, que lee igual que `practical-cases/`: symlinks ignorados y límite de 5 MB. JSON con `UnmappedMemberHandling.Disallow`.
- Los códigos `review_sheet.*` se añaden a `CodeProperties` para que el error apunte a la propiedad JSON (`$.sections[1].rows[3].cells`).
- `ContentImporter.UpsertReviewSheets` sigue el patrón de `UpsertExercises`: upsert por `(ExamId, Slug)`, actualiza si algo cambió y borra las fichas que ya no están en el contenido. Ningún dato de usuario apunta a una ficha, así que el borrado es seguro. Los contadores salen en el informe de consola; las fichas borradas cuentan como `Deactivated`, igual que en los ejercicios.

### Datos
Migración `AddReviewSheets`, tabla `review_sheets`:
- `id`, `exam_id` (FK `exams`), `topic_id` (FK `topics`), `slug`, `title`, `source_verified_on` (`date`).
- `sources` como `text[]` o `jsonb`.
- `sections` como columna `jsonb`, con EF Core `ComplexCollection(...).ToJson()` o `OwnsMany(...).ToJson()`, lo que admita EF 10 con Npgsql sin warnings.
- Índice único `(exam_id, slug)` e índice por `topic_id`.

Usa la skill `new-ef-migration`.

### API
| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| GET | `/api/v1/exams/{examId}/offline-content` (existe) | La de hoy | → `OfflineContentResponse` con `ReviewSheets` |

En Contracts (`Offline/`):
- `OfflineContentResponse` gana un último parámetro: `IReadOnlyList<ReviewSheetResponse>? ReviewSheets`. Es anulable porque las copias guardadas por versiones anteriores de la app no lo tienen. La app trata `null` como una copia sin descargar todavía. Hay que actualizar el comentario de `Version`: el hash cubre temas y fichas.
- `ReviewSheetResponse(Guid Id, Guid TopicId, int TopicNumber, string Slug, string Title, IReadOnlyList<string> Sources, DateOnly SourceVerifiedOn, IReadOnlyList<ReviewSheetSectionResponse> Sections)`.
- `ReviewSheetSectionResponse(string Title, IReadOnlyList<string> Columns, IReadOnlyList<ReviewSheetRowResponse> Rows, string? Note)`.
- `ReviewSheetRowResponse(IReadOnlyList<string> Cells, string Reference)`.

El orden es por `TopicNumber` y luego por `Title` (ordinal). Como el payload entra en el hash, cualquier cambio de una ficha cambia el ETag y la app la vuelve a descargar.

### App
**Mobile.Core**
- Si la copia local se guarda con un `JsonSerializerContext` generado, los tipos nuevos se añaden a ese contexto.
- `ReviewSheetsViewModel` (`OfflineAwareViewModel`, `IQueryReceiver` con `QueryKeys.ExamId`). Al aparecer:
  1. Si hay conexión, llama a `IOfflineContentStore.RefreshAsync(examId)`. Si la copia no cambió, la respuesta es un 304 barato, y los errores ya se ignoran.
  2. Lee `GetAsync(examId)` y agrupa las fichas por tema: cabecera «Tema N» y una fila por ficha con su título y su número de secciones.
  3. Sin copia local, o con una copia anterior sin `ReviewSheets`, y sin conexión, muestra «Conéctate una vez para descargar las fichas y poder verlas sin conexión».
  4. Con copia pero sin fichas, muestra «Todavía no hay fichas para esta oposición».
  5. Al tocar una ficha, navega a `Routes.ReviewSheet` con `ExamId` y `ReviewSheetId`.
- `ReviewSheetViewModel`: lee la ficha de la copia local, nunca de la red, y expone:
  - `Title`.
  - `VerifiedText`: «Comprobada con el BOE el 11/12/2026».
  - `Sources`, con el mecanismo que ya usan las preguntas para abrir `SourceUrl`.
  - `Sections`: lista de `ReviewSheetSectionItem(Title, Note, Rows)`.
  - Si la ficha no existe (porque se borró en la última descarga), muestra un mensaje y un botón para volver.
- `ReviewSheetRowItem`, construido en una función pura y testeable:
  - `Heading` = primera celda.
  - `Details` = pares `(Column, Value)` del resto de columnas.
  - `Reference`.
  - `Description` para TalkBack: «{col1}: {celda1}. {col2}: {celda2}. … Fuente: {reference}.»
- `Routes.ReviewSheets = "review-sheets"`, `Routes.ReviewSheet = "review-sheet"` y `QueryKeys.ReviewSheetId`.
- `TopicsViewModel.OpenReviewSheetsCommand` navega con el `ExamId` actual. También funciona sin conexión.

**Mobile (vistas, skill `maui-ui`)**
- `TopicsPage.xaml`: tarjeta «Fichas de repaso» junto a «Supuestos prácticos», con el mismo estilo e icono del sistema de diseño.
- `ReviewSheetsPage.xaml`: `CollectionView` agrupado por tema. La cabecera de grupo usa `SemanticProperties.HeadingLevel="Level2"` y cada fila es un `ListRow`.
- `ReviewSheetPage.xaml`: título (`Level1`), fecha de comprobación y fuentes, y por cada sección un título (`Level2`). Cada fila de la tabla se pinta como una tarjeta, no como una rejilla: la primera celda en negrita y debajo «Columna: valor» por cada dato, con la referencia en texto secundario. Así cabe en un móvil y sigue leyéndose con la fuente al 200 %.
- Accesibilidad: cada tarjeta es un único nodo con `SemanticProperties.Description` = `Description`, y los hijos quedan fuera del árbol (`AutomationProperties.IsInAccessibleTree="False"`, como en `TopicsPage`). TalkBack lee la cabecera con cada valor, que es el equivalente de «tabla con cabeceras». El texto se puede seleccionar con `SelectableLabel` solo en la nota, que no forma parte de ninguna tarjeta.
- Tema claro y oscuro con los recursos existentes. Sin colores fijos.

### Contenido inicial
Lo redacta la skill `content-author` desde el texto consolidado del BOE. Las fuentes se descargan al scratchpad, nunca al repo. Cada fila cita su artículo. Se mantiene la regla de no inventar: un dato que no esté en la fuente no entra.

| Fichero | Tema | Secciones previstas | Fuentes |
|---|---|---|---|
| `lpac-plazos-actividad` | 2 | Obligación de resolver (arts. 21-23), silencio administrativo (arts. 24-25), cómputo de plazos (arts. 29-33: hábiles, naturales, meses, ampliación y urgencia) | LPAC (BOE-A-2015-10565) |
| `lpac-plazos-acto` | 3 | Eficacia y notificación (arts. 39-46: plazo para cursar, intentos y rechazo de la electrónica, publicación) | LPAC |
| `lpac-plazos-procedimiento` | 4 | Iniciación (subsanación, medidas provisionales), instrucción (alegaciones, prueba, informes, información pública, audiencia), finalización (caducidad, desistimiento) y ejecución (multas coercitivas, apercibimiento) | LPAC |
| `regimen-local-mayorias` | 5 | Mayorías del Pleno (art. 47 LBRL), sesiones y quórum (art. 46 LBRL), umbrales de población de órganos y servicios (arts. 20 y 26 LBRL), moción de censura y cuestión de confianza (arts. 197 y 197 bis LOREG) | LBRL (BOE-A-1985-5392), LOREG (BOE-A-1985-11672) |

El flujo del contenido es el de las tandas anteriores:
1. Fuentes al scratchpad, con la versión consolidada anotada.
2. Borrador con `content-author`.
3. Segunda pasada propia contra la fuente: cada cifra, cada cómputo (hábiles o naturales) y cada artículo citado.
4. `--validate-only --content content`.

## Seguridad
- Sin datos de usuario ni secretos. Las fichas son contenido público de la oposición y se sirven con la misma autorización que `offline-content`, sin cambiar sus reglas.
- El importador rechaza las URL que no sean `https://www.boe.es/`, y la app solo abre esas URL con el lanzador del sistema.
- Límites de tamaño en el dominio (tabla de invariantes) y en el lector (5 MB por fichero).

## Criterios de aceptación
- [ ] `--validate-only` acepta las 4 fichas. Rechaza, con fichero y ruta JSON, una ficha con celdas de menos, con un tema que no existe, con una fuente que no es del BOE, con un slug distinto del nombre del fichero o con un slug repetido.
- [ ] Reimportar el mismo contenido no cambia nada. Cambiar una celda actualiza la ficha y quitar un fichero la borra, y el informe lo refleja.
- [ ] `offline-content` incluye las fichas en orden, y cambiar una ficha cambia el ETag.
- [ ] Desde Temas se abre la lista de fichas y cada ficha. Las dos pantallas funcionan en modo avión con la copia descargada.
- [ ] Una copia local guardada antes de esta versión (sin `ReviewSheets`) no rompe la app: muestra el aviso de conectarse hasta la siguiente descarga.
- [ ] Cada fila de las 4 fichas cita su artículo y se ha comprobado contra el BOE (segunda pasada documentada en el PR).
- [ ] TalkBack lee el título de sección como encabezado y cada fila como «columna: valor» con su fuente.
- [ ] Tema claro y oscuro y fuente al 200 % sin texto cortado.
- [ ] Glosario del ADR, roadmap (v0.13.0) y CHANGELOG actualizados.

## Plan de tests
- Unitarios (Domain): `ReviewSheet.Create` con cada invariante de la tabla (casos válidos y en el límite).
- Unitarios (Infrastructure/ContentReader): fichero válido; celdas que no cuadran (con la ruta JSON en el error); tema que no existe; slug distinto del fichero; slug duplicado; fuente que no es del BOE; fecha futura; carpeta `review-sheets` aceptada por `CheckStructure`.
- Integración (importador, Testcontainers): crear, reimportar sin cambios, actualizar y borrar, con sus contadores.
- Integración (API): `offline-content` devuelve las fichas con secciones y filas en orden; el ETag cambia al cambiar una ficha; 304 si no cambia.
- Unitarios (Mobile.Core):
  - `ReviewSheetsViewModel`: con conexión refresca y lista; sin conexión lee la copia; sin copia muestra el mensaje; con `ReviewSheets` nulo muestra el aviso de conectarse.
  - `ReviewSheetViewModel`: ficha encontrada y no encontrada.
  - Construcción de `ReviewSheetRowItem` y de su `Description`.
  - `TopicsViewModel.OpenReviewSheetsCommand` con y sin conexión.
- Contenido: el test que valida la carpeta `content/` real pasa con las 4 fichas.
- Manual: emulador en tema claro y oscuro y con fuente al 200 %, en modo avión, y TalkBack (lo hace el usuario).
