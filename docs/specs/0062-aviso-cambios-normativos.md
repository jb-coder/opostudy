# 0062 — Aviso de cambios normativos en las preguntas

- **Issue:** #192
- **Milestone:** v0.11.0
- **Estado:** implementada

## Objetivo
Las preguntas citan normas que cambian. Cuando el BOE consolida una modificación del artículo que cita una pregunta, esa pregunta tiene que quedar «en revisión» antes de que alguien estudie algo desactualizado. El Worker consulta cada día la API de datos abiertos del BOE, marca las preguntas afectadas y la app muestra un aviso. Al importar el contenido revisado, la marca desaparece.

## Decisiones previas
- **Granularidad por artículo.** El índice del texto consolidado (`GET …/legislacion-consolidada/id/{id}/texto/indice`) trae `fecha_actualizacion` (AAAAMMDD) **por bloque**. Desde la #191 el `sourceUrl` lleva el id de la norma (`?id=BOE-A-…`) y, casi siempre, el bloque como ancla (`#a9`). Una pregunta con ancla solo se marca si cambia **su** bloque; sin ancla, si cambia cualquier bloque de la norma.
- **Solo BOE.** Las preguntas con enlace a EUR-Lex o sin enlace no se vigilan (EUR-Lex bloquea a los bots, #191).
- **La primera consulta de una norma es la línea base**: guarda las fechas sin marcar nada. Solo se marca lo que cambie después.
- **Una sola fuente de verdad: la marca vive en la pregunta** (`Question.SourceChangedOn`, fecha de la modificación). No se crea ningún `QuestionReport` (exigen usuario). La «cola de reportes» de la spec 0035 es una consulta SQL; se amplía para listar también estas preguntas (ver *Datos*).
- **Cómo se quita la marca:** el autor revisa el artículo, corrige la pregunta si hace falta y pone en el JSON `"sourceVerifiedOn": "AAAA-MM-DD"` (fecha en que la comprobó con el texto consolidado). Al importar, si `sourceVerifiedOn >= SourceChangedOn`, la marca se borra. Si el Worker detecta un cambio con fecha anterior o igual a `SourceVerifiedOn`, no marca.
- **Simulacros (decisión del usuario):** las preguntas en revisión **no entran** en los simulacros mientras haya bastantes sin marca; si no, se completan con ellas. En los tests normales, repasos, marcadas y offline siguen apareciendo, con el aviso. Los exámenes oficiales no cambian (son el examen real): el aviso sale en el resultado.
- **Límite de llamadas:** solo el Worker llama al BOE, como mucho una petición por segundo y un máximo por ejecución (`MaxRequestsPerRun`, 100 por defecto). Una norma consultada hace menos de 20 h no se vuelve a consultar, así que reiniciar el Worker no multiplica las llamadas. El índice solo se descarga si cambia la `fecha_actualizacion` de los metadatos.

## Alcance
**Incluye:**
- Dominio: `LegalNorm`, `LegalNormBlock`, `Question.SourceChangedOn`, `Question.SourceVerifiedOn` y sus reglas.
- Datos: tablas `legal_norms` y `legal_norm_blocks`, dos columnas en `questions`, migración.
- Contenido: propiedad opcional `sourceVerifiedOn` en los esquemas, el lector y el importador.
- Worker: comprobación diaria contra la API del BOE (cliente HTTP en Infrastructure).
- API: `SourceChangedOn` en los DTO de pregunta y de resultado; exclusión en simulacros.
- App: aviso «Esta norma se modificó el dd/mm/aaaa y la pregunta está en revisión».

**No incluye:**
- Vigilar EUR-Lex u otras fuentes técnicas.
- Panel de administración o avisos push.
- Añadir `sourceVerifiedOn` al contenido existente (se añade al revisar cada pregunta marcada).
- Detectar normas derogadas (`estatus_derogacion`): queda como mejora futura.

## Diseño
### Glosario (ADR 0001)
Añadir: Norma vigilada → `LegalNorm`; Bloque de la norma → `LegalNormBlock`; Fecha de modificación de la fuente → `SourceChangedOn`; Fecha de verificación de la fuente → `SourceVerifiedOn`.

### Dominio
En `OpoStudy.Domain/Questions/` (o `Domain/LegalNorms/`), con `Guard` como el resto:

**`SourceUrlPolicy.TryParseBoeSource(string? url, out string normId, out string? blockId)`**: `true` solo si el host es `www.boe.es`, el path es `/buscar/act.php` y el parámetro `id` cumple `^BOE-A-\d{4}-\d+$`. `blockId` = fragmento sin `#` (o `null` si no hay). Máximo 30 caracteres para `normId` y 50 para `blockId` (`Limits.LegalNormId`, `Limits.LegalNormBlockId`).

**`Question`**:
- `DateOnly? SourceVerifiedOn` (viene del contenido). Se añade como **último parámetro opcional** (`DateOnly? sourceVerifiedOn = null`) a los mismos `Create*`/`Update*` que `sourceUrl`. Al actualizar, si `SourceVerifiedOn >= SourceChangedOn`, pone `SourceChangedOn = null`.
- `DateOnly? SourceChangedOn` (solo lo escribe el Worker).
- `bool MarkSourceChanged(DateOnly changedOn)`: no hace nada (devuelve `false`) si `SourceVerifiedOn >= changedOn` o si `SourceChangedOn >= changedOn`; si no, `SourceChangedOn = changedOn` y devuelve `true`. Así una marca no retrocede y se queda con la fecha más reciente.

**`LegalNorm`** (clave `Id` = `BOE-A-…`): `UpdatedAt` (`DateTimeOffset?`, la `fecha_actualizacion` de los metadatos), `CheckedAt` (`DateTimeOffset?`), colección `Blocks`.
- `static LegalNorm Create(string id)`.
- `IReadOnlyList<LegalNormBlockChange> ApplyIndex(DateTimeOffset updatedAt, IEnumerable<(string BlockId, DateOnly UpdatedOn)> blocks, DateTimeOffset now)`: si la norma no tenía bloques (primera vez), los guarda y devuelve lista vacía. Si no, añade los bloques nuevos sin cambio, actualiza los que tienen fecha mayor y devuelve esos como cambios (`BlockId`, `UpdatedOn`). Las fechas menores o iguales no cuentan. Actualiza `UpdatedAt` y `CheckedAt`.
- `void MarkChecked(DateTimeOffset updatedAt, DateTimeOffset now)` cuando los metadatos no cambian.

**`LegalNormBlock`**: `NormId`, `BlockId`, `UpdatedOn` (`DateOnly`).

### Worker
`LegalChangesWorker` (`BackgroundService`, igual que `MockExamCleanupWorker`: `PeriodicTimer` + `TimeProvider`), con la lógica en Infrastructure (`Infrastructure/LegalChanges/LegalChangeChecker.cs`) para poder probarla sin el host.

Opciones `LegalChanges` (`LegalChangesOptions`, `ValidateOnStart`):
- `Enabled` (`true`; `false` en los tests de la API y donde no se quiera salir a Internet),
- `Interval` (24 h; positivo y ≤ 1 día),
- `MinRecheckAge` (20 h),
- `MaxRequestsPerRun` (100; entre 1 y 500),
- `RequestDelay` (1 s; ≥ 1 s).

Una ejecución:
1. Lee `(Id, SourceUrl)` de las preguntas activas con `SourceUrl` de `www.boe.es` y las agrupa por norma con `TryParseBoeSource`.
2. Recorre las normas citadas, primero las nunca consultadas y después por `CheckedAt` más antiguo, saltando las consultadas hace menos de `MinRecheckAge`. Para al llegar a `MaxRequestsPerRun` peticiones (las demás quedan para la siguiente ejecución).
3. Por norma: `GET …/id/{id}/metadatos`. Si `fecha_actualizacion` coincide con `UpdatedAt`, `MarkChecked`. Si cambia (o es la primera vez): `GET …/id/{id}/texto/indice` y `ApplyIndex`.
4. Por cada bloque cambiado: `MarkSourceChanged(UpdatedOn)` en las preguntas de esa norma con ese ancla. Si hay algún cambio, también en las preguntas de la norma **sin** ancla, con la fecha mayor. `SaveChanges` por norma.
5. Registra un log de información por norma con cambios (norma, bloques, preguntas marcadas) y un resumen final (normas consultadas, peticiones, preguntas marcadas).

Errores: una respuesta no 2xx, un JSON inesperado o un timeout de una norma se registra como `Warning` y se pasa a la siguiente sin tocar su `CheckedAt` (se reintenta en la próxima ejecución). Cuentan para el límite de peticiones. Un `429` o `503` detiene la ejecución.

### Cliente del BOE (Infrastructure)
`IBoeLegislationClient` con `GetMetadataAsync(normId)` → `DateTimeOffset` y `GetIndexAsync(normId)` → lista `(BlockId, DateOnly)`. Implementación con `HttpClient` tipado (`AddHttpClient`):
- `BaseAddress = https://www.boe.es/datosabiertos/api/legislacion-consolidada/`, `Accept: application/json`, `User-Agent: OpoStudy/<versión>` (genérico, sin datos personales), timeout 30 s.
- Formatos: metadatos `data[0].fecha_actualizacion` = `yyyyMMdd'T'HHmmss'Z'` (UTC); índice `data[0].bloque[]` con `id` y `fecha_actualizacion` = `yyyyMMdd`. Parseo con `CultureInfo.InvariantCulture`; un formato inesperado lanza una excepción propia que el checker trata como error de esa norma.
- La espera entre peticiones (`RequestDelay`) la hace el checker con `TimeProvider`, para que los tests no esperen.
- No necesita secretos: la API es pública.

### API
Sin rutas nuevas. Se añade `DateOnly? SourceChangedOn` como **último** parámetro posicional en:
- `QuizQuestionResponse` (todas las respuestas que construyen `QuizResponse`),
- `OfflineQuestionResponse` (`ExamsEndpoints`, paquete offline; el contenido offline se guarda como JSON, así que un paquete antiguo sin el campo se lee como `null` y no hace falta subir la versión del esquema SQLite),
- `MockExamResultItem`,
- `OfficialExamResultItem`.

`MockExamQuestionResponse` y `OfficialExamQuestionResponse` **no** lo llevan: durante el examen no se muestra el aviso.

**Simulacros** (`MockExamsEndpoints`, línea ~143): la selección ordena primero las preguntas sin marca y después al azar: `.OrderBy(q => q.SourceChangedOn != null).ThenBy(_ => EF.Functions.Random())`. Así solo entran preguntas en revisión si no hay bastantes sin marca. El error `MockExamNotEnoughQuestions` no cambia.

### Datos
Skill `new-ef-migration`, migración `AddLegalNormChanges`. Nombres de restricciones en `DbConstraintNames`.
- `legal_norms`: `id` varchar(30) PK, `updated_at` timestamptz NULL, `checked_at` timestamptz NULL.
- `legal_norm_blocks`: `norm_id` FK → `legal_norms` (cascade), `block_id` varchar(50), `updated_on` date; PK `(norm_id, block_id)`.
- `questions`: `source_verified_on` date NULL, `source_changed_on` date NULL; índice parcial sobre `source_changed_on` `WHERE source_changed_on IS NOT NULL`.

Contenido: esquemas `topic.schema.json`, `practical-case.schema.json` y `official-exam.schema.json` ganan `"sourceVerifiedOn": { "type": "string", "format": "date", "pattern": "^\\d{4}-\\d{2}-\\d{2}$" }`. `FileModels`: `DateOnly? SourceVerifiedOn` en los dos modelos de pregunta; `QuestionContent` lo lleva; `ContentReader` rechaza una fecha futura respecto a hoy (error con fichero y ruta). `ContentImporter` lo pasa al crear y actualizar y lo incluye en la comparación de «sin cambios».

Consulta de revisión (se añade a la de la spec 0035; no va en código):
```sql
SELECT q.key, q.legal_reference, q.source_url, q.source_changed_on
FROM questions q
WHERE q.is_active AND q.source_changed_on IS NOT NULL
ORDER BY q.source_changed_on, q.key;
```

### App
Skill `maui-ui` (claro y oscuro, 200 %, TalkBack).
- `Mobile.Core/Content/SourceChangeTexts.Notice(DateOnly changedOn)` → «Esta norma se modificó el {dd/MM/yyyy} y la pregunta está en revisión.» (cultura `es-ES`).
- `QuizViewModel`: `SourceChangeNotice` (`string?`) y `HasSourceChangeNotice` de la pregunta actual (en línea y offline, desde `QuizQuestionResponse` u `OfflineQuestionResponse`). Se muestra **bajo el enunciado, antes de responder**, como aviso discreto: icono `Warning` + texto secundario (estilo de los avisos existentes, sin color de error), no interactivo, leído por TalkBack junto al texto.
- `SummaryItem` (resumen e historial) y `MockExamResultLine` (resultados de simulacro y examen oficial) ganan `SourceChangeNotice`, junto a la fuente («Fuente: …» / «Ver en el BOE»). En el examen oficial convive con `OutdatedNote`: si hay ambos, se muestran los dos.
- Sin cambios de navegación ni de esquema SQLite.

## Seguridad
- Sin rutas nuevas ni datos de usuario: las fechas son de contenido público.
- El Worker solo llama a `https://www.boe.es`, con URL construida a partir de ids que cumplen `^BOE-A-\d{4}-\d+$` (nada del usuario llega a la URL). Respuestas leídas con límite de tamaño razonable del `HttpClient` (por defecto) y parseo estricto.
- Límite de peticiones por ejecución y espera entre peticiones para no abusar de un servicio público. User-Agent genérico, sin datos personales.
- Sin secretos nuevos.

## Criterios de aceptación
- [x] La primera consulta de una norma solo guarda la línea base. Un cambio posterior en la fecha de un bloque marca las preguntas que lo citan con ancla, y las de esa norma sin ancla, con la fecha del cambio.
- [x] Un cambio con fecha anterior o igual a `sourceVerifiedOn` no marca. Una marca no retrocede a una fecha anterior.
- [x] Solo el Worker llama a la API del BOE, como mucho `MaxRequestsPerRun` peticiones por ejecución, con `RequestDelay` entre ellas, sin repetir normas consultadas hace menos de `MinRecheckAge`. El índice solo se pide si cambian los metadatos.
- [x] Un error en una norma no corta la ejecución (salvo 429/503) y la norma se reintenta en la siguiente.
- [x] Al importar una pregunta con `sourceVerifiedOn >= SourceChangedOn`, la marca desaparece.
- [x] Los simulacros solo incluyen preguntas en revisión si no hay bastantes sin marca.
- [x] `SourceChangedOn` llega en las preguntas del test, el paquete offline y los resultados de simulacros y exámenes oficiales; en la app se ve el aviso con la fecha en esos sitios.
- [x] Test de integración con la API del BOE simulada.
- [x] Glosario, roadmap (README y ADR) y CHANGELOG actualizados.

## Plan de tests
- Unitarios (Domain): `TryParseBoeSource_WithAnchor_ReturnsNormAndBlock`, `TryParseBoeSource_WithoutAnchor_ReturnsNullBlock`, `TryParseBoeSource_WithEurLexUrl_ReturnsFalse`; `MarkSourceChanged_WithoutMark_SetsDate`, `MarkSourceChanged_WithOlderDate_KeepsNewest`, `MarkSourceChanged_VerifiedAfterChange_DoesNothing`; `Update_WithVerifiedOnAfterChange_ClearsMark`, `Update_WithVerifiedOnBeforeChange_KeepsMark`; `ApplyIndex_FirstTime_ReturnsNoChanges`, `ApplyIndex_NewerBlockDate_ReturnsChange`, `ApplyIndex_NewBlock_ReturnsNoChange`.
- Infrastructure: parseo del cliente con JSON reales de ejemplo (metadatos e índice, como los de `tools/source-links/.cache/`) y con formato inesperado. Lector: `sourceVerifiedOn` futura o mal formada rechazada; esquema. Importador: guarda `SourceVerifiedOn`, borra la marca si es posterior o igual, la mantiene si es anterior, y un cambio solo en la fecha cuenta como actualización.
- Integración (Worker/checker con Testcontainers y un `HttpMessageHandler` falso que simula la API del BOE, `FakeTimeProvider`): primera ejecución = línea base sin marcas; cambio de un bloque → marca la pregunta con ese ancla, no la de otro ancla, sí la de la norma sin ancla; metadatos sin cambio → no pide el índice; límite de peticiones respetado y el resto de normas en la siguiente ejecución; norma consultada hace menos de `MinRecheckAge` → no se llama; error 500 en una norma → sigue con las demás; 429 → para; EUR-Lex nunca se llama.
- Integración (API): el test y el paquete offline devuelven `SourceChangedOn` de una pregunta marcada y `null` en otra; el simulacro excluye las marcadas si hay bastantes y las usa si no; resultados de simulacro y examen oficial con `SourceChangedOn`.
- Mobile.Core: `SourceChangeTexts.Notice`; `QuizViewModel` muestra y oculta el aviso al navegar (en línea y offline); `SummaryItem` y `MockExamResultLine` con aviso.
- Manual: AppHost con el Worker y la base local; comprobar en el log la primera ejecución (línea base) y el número de peticiones. Simular un cambio con `UPDATE legal_norm_blocks SET updated_on = updated_on - 1 …` + `UPDATE legal_norms SET updated_at = NULL, checked_at = NULL …` y relanzar: las preguntas de ese artículo se marcan. En el emulador, el aviso bajo el enunciado, en el resumen y en el resultado del simulacro; claro y oscuro, 200 % y TalkBack. Añadir `sourceVerifiedOn` en el JSON, importar y ver que el aviso desaparece.
