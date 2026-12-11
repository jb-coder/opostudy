# 0071 — Buscador de preguntas

- **Issue:** #199
- **Milestone:** v0.12.0
- **Estado:** implementada

## Objetivo
El usuario encuentra rápido las preguntas sobre un concepto («silencio administrativo», «RAID 5») para repasarlo: ve los resultados agrupados por tema, abre uno para ver la respuesta correcta y la aclaración, y puede hacer un test con esos resultados. Funciona con y sin conexión.

## Decisiones
- **Solo preguntas de temas** de la oposición actual, activas. No entran las de supuestos ni las de exámenes oficiales: la copia offline solo tiene los temas, y así la búsqueda devuelve lo mismo con y sin conexión y todos los resultados pueden entrar en el test.
- **Se busca en el enunciado, las opciones, la aclaración y la nota personal del usuario** (la 0069 dejó la búsqueda en notas para este buscador). Sin distinguir acentos ni mayúsculas.
- **Con conexión, búsqueda de texto completo de PostgreSQL** con una configuración propia `es_unaccent` (copia de `spanish` con `unaccent` antes del stemmer). Así «silencio» encuentra «silencios» y «Silencio» y «análisis» se encuentra escribiendo «analisis». La consulta usa `websearch_to_tsquery`, que acepta frases entre comillas y `-palabra`.
- **Sin conexión, búsqueda en memoria sobre la copia offline** (el JSON de `offline_content`), sin FTS5: normaliza (sin acentos, minúsculas) y exige que cada palabra buscada sea **prefijo** de alguna palabra de la pregunta. No hay stemming: «silencio» encuentra «silencios», pero «silencios» no encuentra «silencio». Es una diferencia aceptada; el número de preguntas por oposición (miles) no justifica un índice local.
- **Si la búsqueda en línea falla por conectividad, se busca en local** y la pantalla lo indica.
- **Buscar al pulsar «Buscar»** en el teclado, no al escribir: cada búsqueda en línea es una petición.
- **Hasta 50 resultados** (`Limits.MaxSearchResults`), por relevancia. Si hay más, se avisa de que se muestran los 50 primeros.
- **La respuesta incluye la opción correcta y la aclaración.** Es una herramienta de estudio que el usuario pide expresamente; la app ya tiene esos datos en la copia offline. Los tests en línea siguen sin enviar la correcta antes de responder.
- **Test con los resultados: modo nuevo `QuizMode.Search`**, como `Notes`: tema opcional, cuenta para objetivo diario, racha y XP. Con conexión lo crea el servidor con la lista de ids (`CreateQuizRequest.QuestionIds`); sin conexión, la app en local, y se sincroniza por `POST /quizzes/sync`, que acepta `Search`.

## Alcance
**Incluye:**
- Dominio: `QuizMode.Search`, `Limits.MaxSearchResults`, `Limits.MinSearchLength`/`MaxSearchLength`.
- Datos: extensión `unaccent`, configuración `es_unaccent`, columnas `tsvector` generadas e índices GIN en `questions` y `answer_options`.
- API: `GET /exams/{examId}/questions/search`, `CreateQuizRequest.QuestionIds` y `Search` en `POST /quizzes/sync`.
- App: pantalla «Buscar preguntas» con búsqueda en línea y local, detalle desplegable y test con los resultados; fila de acceso en Temas.
- Docs: glosario, CHANGELOG y roadmap del README.

**No incluye:**
- Preguntas de supuestos y de exámenes oficiales.
- Búsqueda mientras se escribe, sugerencias, historial de búsquedas o resaltado del término.
- Buscar en todas las oposiciones a la vez.
- Stemming en la búsqueda sin conexión.
- Filtros (por tema, falladas, marcadas) dentro del buscador.

## Diseño
### Glosario
En `docs/adr/0001-stack-y-arquitectura.md`: Búsqueda de preguntas → `QuestionSearch`; Test con resultados de búsqueda → modo `Search`.

### Dominio
- **`Quizzes/QuizMode.Search`** (valor nuevo al final, comentario XML «Quiz over the results of a question search; the topic is optional.»). En `QuizAttempt.Create` se comporta como `Notes`.
- **`Limits`**: `MaxSearchResults = 50`, `MinSearchLength = 2`, `MaxSearchLength = 100`.

### Datos
Skill `new-ef-migration`, migración `AddQuestionSearch`. Nombres de índices en `DbConstraintNames`.
- En la migración, con `migrationBuilder.Sql` y antes de las columnas:
  ```sql
  CREATE EXTENSION IF NOT EXISTS unaccent;
  CREATE TEXT SEARCH CONFIGURATION es_unaccent (COPY = spanish);
  ALTER TEXT SEARCH CONFIGURATION es_unaccent
      ALTER MAPPING FOR hword, hword_part, word WITH unaccent, spanish_stem;
  ```
  y su `Down` (`DROP TEXT SEARCH CONFIGURATION IF EXISTS es_unaccent;`, sin borrar la extensión). `unaccent` es una extensión *trusted* desde PostgreSQL 13: la puede crear el dueño de la base sin superusuario. Declárala también con `HasPostgresExtension("unaccent")` en el modelo para que `Model_HasNoPendingChangesToMigrate` siga en verde.
- `questions.search_vector`: `tsvector` generada almacenada, `setweight(to_tsvector('es_unaccent', statement), 'A') || setweight(to_tsvector('es_unaccent', coalesce(explanation, '')), 'C')`. Índice GIN `ix_questions_search_vector`.
- `answer_options.search_vector`: `tsvector` generada almacenada, `to_tsvector('es_unaccent', text)`. Índice GIN `ix_answer_options_search_vector`.
- Son **propiedades sombra** de tipo `NpgsqlTsVector` configuradas en Infrastructure (`HasComputedColumnSql(..., stored: true)`): el dominio no depende de Npgsql.
- La nota (`question_notes.text`) no tiene columna ni índice: se calcula `to_tsvector` al vuelo, acotado por las 2000 notas del usuario.
- El ContentImporter no cambia: las columnas generadas se recalculan solas.

### API
Ruta en la feature existente `Features/Questions/QuestionsEndpoints.cs` (skill `new-endpoint`), bajo `/api/v1`, con usuario autenticado y la política `per-user` del grupo. Contratos en `Contracts/Questions/`, registrados en `ApiJsonContext` y en el cliente Refit (`SearchQuestionsAsync`).

| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| GET | `/exams/{examId}/questions/search?q=` | Usuario | → `200 QuestionSearchResponse` · `400` · `404 exam.not_found` |
| POST | `/quizzes` | Usuario | `CreateQuizRequest` (+ `QuestionIds`) → `201 QuizResponse` · `400` · `422 quiz.no_questions_available` |
| POST | `/quizzes/sync` | Usuario | sin cambios de contrato; acepta `Mode = "Search"` |

**Contratos:**
- `QuestionSearchResponse(IReadOnlyList<QuestionSearchResultResponse> Results, bool HasMore)`.
- `QuestionSearchResultResponse(Guid QuestionId, Guid TopicId, int TopicNumber, string TopicTitle, string Statement, IReadOnlyList<QuestionSearchOptionResponse> Options, string? Explanation, string? LegalReference, string? SourceUrl)`.
- `QuestionSearchOptionResponse(Guid Id, string Text, bool IsCorrect)`, por `Order`.

**`GET /exams/{examId}/questions/search`** (`WithName("SearchQuestions")`, `ProducesValidationProblem`):
- Validación (`ValidationProblem`, clave `q`): `q` recortado con menos de 2 o más de 100 caracteres → «Escribe entre 2 y 100 caracteres para buscar.».
- El examen debe existir y estar activo; si no → `404 exam.not_found`.
- `query = websearch_to_tsquery('es_unaccent', q)` (`EF.Functions.WebSearchToTsQuery("es_unaccent", q)`). Si la consulta queda vacía (solo palabras vacías como «de la»), responde `200` sin resultados.
- Candidatas: preguntas activas con `TopicId` de un tema del examen, que cumplan alguna de:
  - `questions.search_vector @@ query`;
  - `EXISTS` una opción con `answer_options.search_vector @@ query`;
  - `EXISTS` una nota del usuario actual con `to_tsvector('es_unaccent', text) @@ query`.
- Orden: `ts_rank(questions.search_vector, query)` descendente, con un plus fijo si coincide una opción o la nota (p. ej. `+ 0.1` cada una), y `Key` como desempate estable. Toma 51 para calcular `HasMore` y devuelve 50.
- Una sola consulta proyectada (`AsNoTracking`) para los ids y el orden, y otra para el detalle (opciones y tema) de esos 50 como mucho. Sin N+1.
- Agrupar por tema es cosa de la app: el servidor devuelve la lista por relevancia con `TopicNumber` y `TopicTitle`.

**`POST /quizzes`**: `CreateQuizRequest` gana un último parámetro `IReadOnlyList<Guid>? QuestionIds = null` (actualiza el comentario XML):
- Excluyente con `MistakesOnly`, `DueOnly`, `BookmarkedOnly`, `UnseenOnly`, `NotedOnly`, `TopicId` y `TopicIds` (mismo 400 y mismo patrón que `NotedOnly`).
- Validación (400): lista vacía, con duplicados, con `Guid.Empty` o de más de `Limits.MaxQuestionsPerQuiz` ids.
- Candidatas: de esos ids, las preguntas activas de temas del examen (las demás se ignoran sin error), al azar, hasta `QuestionCount`. Modo `Search`, sin tema. Sin ninguna → `422 quiz.no_questions_available` (código existente).
- `QuizResponse.Mode` y `QuizSummaryResponse.Mode` pueden valer `"Search"`: actualiza sus comentarios XML.

**`POST /quizzes/sync`**: acepta `Search` al crear un test nuevo, con tema opcional, como `Notes`. Actualiza el mensaje del `ValidationProblem` de `mode`.

### App
Skill `maui-ui`: claro y oscuro, fuente al 200 %, TalkBack, capturas en el emulador.

**`Mobile.Core/Search`** (interfaces para testear, singletons en DI):
- `IOfflineQuestionSearch.SearchAsync(Guid examId, string text, CancellationToken)` → `QuestionSearchResponse` (mismo contrato que la API) o `null` si no hay copia offline del examen.
  - Normalización (`SearchTextNormalizer`, pública y testeada): `FormD`, quitar `NonSpacingMark`, `ToLowerInvariant`, separar por lo que no sea letra o dígito.
  - Palabras de la consulta: las normalizadas de 2 o más caracteres, y los números de cualquier longitud (el «5» de «RAID 5»), salvo una lista corta de palabras vacías en español (`de, la, el, los, las, y, o, en, a, un, una, del, al, por, para, con, que, se`). Si no queda ninguna, sin resultados.
  - Una pregunta coincide si **cada** palabra de la consulta es prefijo de alguna palabra (un número debe coincidir entero: «5» no encuentra «50») de su enunciado, opciones, aclaración o nota local del usuario (`IQuestionNoteStore`).
  - Puntuación: número de palabras de la consulta que aparecen en el enunciado; desempate por número de tema y orden en la copia. Hasta 50 y `HasMore`.
  - Cachea en memoria el índice normalizado por examen y versión de la copia; lo rehace si cambia la versión.
- `IQuestionSearchService.SearchAsync(examId, text, ct)` → `QuestionSearchResult(QuestionSearchResponse Response, bool IsOffline)`:
  - Sin conexión → local.
  - Con conexión: `IQuestionNoteSync.FlushAsync` (sin esperar errores, para que la nota recién escrita cuente) y `SearchQuestionsAsync`. Si falla por conectividad → local. Un 400 o 404 se muestra como el resto de errores de la API.
  - Si local devuelve `null` → error «Sin conexión y sin copia descargada de esta oposición.».

**Pantalla «Buscar preguntas» (`QuestionSearchPage` / `QuestionSearchViewModel`):**
- `Routes.QuestionSearch = "question-search"`, con `QueryKeys.ExamId` y `ExamName`. Título «Buscar preguntas».
- `SearchBar` con placeholder «Busca un concepto: silencio administrativo, RAID 5…» y `SemanticProperties.Description` «Buscar preguntas». Busca con `SearchCommand` (botón del teclado). Con menos de 2 caracteres no busca y muestra «Escribe al menos 2 caracteres.». Una búsqueda nueva cancela la anterior.
- Estados: inicial (texto de ayuda «Busca en los enunciados, las respuestas, las aclaraciones y tus notas.»), cargando, sin resultados («No hay preguntas con «{texto}».»), error y resultados.
- Resultados en un `CollectionView` agrupado por tema, con los grupos por número de tema y, dentro, por relevancia. Cabecera de grupo con el título del tema tal cual (el contenido ya empieza por «Tema N.»; la numeración del título es por bloque y no coincide con `Number`) y el número de resultados.
- Cada resultado muestra el enunciado (como mucho 3 líneas). Al tocarlo se despliega en el sitio (`IsExpanded`): las opciones con la correcta marcada con icono y el texto «Correcta» (no solo color), la aclaración, la referencia legal y, si tiene, «Tu nota». Volver a tocar lo pliega. Descripción para TalkBack con el estado («desplegado» / «plegado»). Objetivos táctiles ≥ `MinTouchTarget`.
- Encima de la lista: «{n} preguntas» y, si `HasMore`, «Se muestran las 50 más relevantes. Afina la búsqueda para ver otras.». Si `IsOffline`, «Resultados de la copia sin conexión.».
- Botón «Hacer test con estos resultados» (visible con al menos un resultado):
  - Con conexión: `CreateQuizAsync(new CreateQuizRequest(examId, null, ids.Count, QuestionIds: ids))`.
  - Sin conexión o si la creación falla por conectividad: `IOfflineQuizService.CreateSearchAsync(examId, ids)`, que reutiliza la lógica de `CreateNotesAsync` (extrae un método común con el modo y el título como parámetros). Modo `Search`, sincronizable.
  - Navega al test con el título «Resultados de búsqueda» (`QuizTitles` gana `SearchMode = "Search"` y `Search`). El 422 se muestra como el resto de errores de creación.
- Textos en Mobile.Core (`QuestionSearchTexts`). Muestra el banner sin conexión como las demás pantallas.

**Temas (`TopicsPage`):** una fila «Buscar preguntas» (detalle «Por concepto, en todos los temas»), encima de «Mis notas», que abre la pantalla anterior. Funciona sin conexión.

### Docs
CHANGELOG (sección sin publicar), roadmap del README (buscador hecho) y glosario.

## Seguridad
- El usuario sale del token; las notas que se buscan son solo las suyas (`user_id` del token). La respuesta no incluye el texto de la nota: la app la lee de su SQLite.
- Solo se devuelven preguntas activas de temas de un examen activo. El texto buscado va como parámetro de `websearch_to_tsquery` (sin SQL concatenado; `websearch_to_tsquery` no lanza errores de sintaxis). Longitud acotada a 100 caracteres y 50 resultados; rate limiting `per-user` existente.
- La respuesta da la opción correcta, decisión aceptada (ver Decisiones): son datos que la app ya descarga en la copia offline.
- `QuestionIds` solo restringe las candidatas a preguntas activas del examen; ids ajenos o inexistentes se ignoran. Máximo de 100 ids.
- No se escribe el texto buscado en los logs. Sin secretos ni dependencias nuevas (la extensión `unaccent` viene con PostgreSQL).

## Criterios de aceptación
- [x] Buscar «silencio» (y «SILENCIO») encuentra las preguntas de silencio administrativo; buscar «analisis» encuentra las que dicen «análisis», con y sin conexión.
- [x] La búsqueda en línea encuentra coincidencias en el enunciado, en una opción, en la aclaración y en la nota del usuario (y no en la nota de otro usuario); excluye preguntas inactivas, de supuestos, de exámenes oficiales y de otras oposiciones.
- [x] `q` de menos de 2 o más de 100 caracteres → 400; examen inexistente → 404; más de 50 coincidencias → 50 y `HasMore`.
- [x] Sin conexión devuelve resultados de la copia offline y lo indica.
- [x] Los resultados se agrupan por tema y al desplegar uno se ven la respuesta correcta (con texto, no solo color) y la aclaración.
- [x] Se puede hacer un test con los resultados, con y sin conexión; `POST /quizzes` con `QuestionIds` crea un test `Search`, ignora ids ajenos y valida combinaciones y límites; `POST /quizzes/sync` acepta `Search`.
- [x] `Model_HasNoPendingChangesToMigrate` en verde. Build sin warnings (backend y `net10.0-android`). Tema claro y oscuro, fuente al 200 % y modo avión verificados en el emulador; auditoría de accesibilidad con un hallazgo aceptado (ver «Notas de implementación»).
- [ ] TalkBack verificado en la pantalla de búsqueda.
- [x] Roadmap, CHANGELOG y glosario actualizados.

## Plan de tests
- **Unitarios Domain:** `QuizAttempt.Create` con `Search` con y sin tema.
- **Integración** (Testcontainers, `postgres:17-alpine`):
  - Humo de la migración: `es_unaccent` existe y `to_tsvector('es_unaccent', 'Análisis')` coincide con `websearch_to_tsquery('es_unaccent', 'analisis')`.
  - Búsqueda: acentos y mayúsculas; plural/singular («silencios» → «silencio»); coincidencia por enunciado, opción, aclaración y nota propia; nota ajena no coincide; excluye inactivas, de supuestos, de exámenes oficiales y de otro examen; orden (enunciado antes que solo aclaración); `HasMore` con 51 coincidencias; consulta de solo palabras vacías → 200 vacío; 400 con 1 y 101 caracteres; 404 examen inexistente o inactivo; sin token → 401; la respuesta lleva opciones por orden con la correcta.
  - `QuestionIds`: crea un test `Search` solo con las preguntas válidas; ignora ids de otro examen o inactivos; todos inválidos → 422; 400 con lista vacía, duplicados, 101 ids o combinado con `NotedOnly`/`TopicId`; `Mode = "Search"` en `QuizResponse` y `GET /quizzes`.
  - `POST /quizzes/sync` crea un test `Search` nuevo sin tema.
- **Unitarios Mobile.Core:**
  - `SearchTextNormalizer`: acentos, mayúsculas, `ñ` (se conserva como `n`), separadores.
  - `OfflineQuestionSearch`: prefijo, todas las palabras obligatorias, palabras vacías, coincidencia en opción/aclaración/nota local, límite y `HasMore`, sin copia → `null`, caché invalidada al cambiar la versión.
  - `QuestionSearchService`: en línea; sin conexión → local; fallo de conectividad → local con `IsOffline`; envía notas pendientes antes.
  - `QuestionSearchViewModel`: mínimo de 2 caracteres, estados, agrupación y orden de grupos, desplegar/plegar, aviso de `HasMore` y de offline, test en línea con `QuestionIds`, test local sin conexión o tras fallo de conectividad.
  - `OfflineQuizService.CreateSearchAsync`; `QuizTitles` con `"Search"`; serialización de los contratos nuevos en `ApiJsonContext`.
- **Manual (AppHost + emulador):** buscar «silencio» y «raid 5», desplegar un resultado, hacer el test; en modo avión repetir la búsqueda y el test, volver a tener conexión y comprobar que el test se sincroniza. Capturas en claro y oscuro, fuente al 200 % y TalkBack en la pantalla de búsqueda.

## Notas de implementación
- El `SearchBar` de Android (`SearchView` nativa) mide 48 dp, pero su campo de texto se queda en unos 47 dp porque la placa reserva unos píxeles para el subrayado. La auditoría lo marca como `small-target`; se acepta porque el control entero cumple los 48 dp. El botón de borrar, que medía 44 dp de ancho, sube a 48 dp con `Platforms/Android/SearchBarTouchTargets.cs`.
- El `SearchBar` no lleva `SemanticProperties.Description`: tapaba el texto escrito (hallazgo label-in-name). TalkBack lee el marcador como pista.
- El icono de la fila de Temas es `Icons.Search` (`search`, U+EF7A), añadido a la fuente de iconos.
- Al desplegar un resultado, el enunciado usa `MaxLines = int.MaxValue`: con `-1` y truncado al final, Android lo dejaba en una sola línea.
