# 0038 — Supuestos tipo test

- **Issue:** #99
- **Milestone:** v0.6.0
- **Estado:** implementada

> Amplía las specs 0016 (supuestos: dominio y contenido), 0017 (supuestos reales), 0018 (correcciones) y 0020 (app de supuestos). Términos del glosario del ADR 0001: `PracticalCaseFormat`, supuesto tipo test, test de un supuesto.

## Objetivo
Según las bases (BOP 145/2026, base octava), el tribunal elige el formato del tercer ejercicio, y uno de los posibles es el «test multirrespuesta». Hoy solo hay supuestos de desarrollo, que corrige un LLM. Un **supuesto tipo test** tiene un enunciado común y una serie de preguntas de test que se corrigen sin LLM, igual que un test por tema y sin gastar cuota. Mientras se responde, el enunciado está siempre a mano.

## Alcance
**Incluye:**
- Formato `Test` en el contenido de supuestos (`practical-cases/*.json`): enunciado común y `questions` en lugar de `parts`.
- Las preguntas de un supuesto tipo test son `Question` con `PracticalCaseId` y sin `TopicId`. Migración `AddPracticalCaseTestFormat`.
- Importador: alta, actualización, desactivación y reactivación de supuestos tipo test y de sus preguntas.
- API: `POST /practical-cases/{id}/quizzes` crea un test con todas las preguntas del supuesto (`QuizMode.PracticalCase`). Responder usa la ruta de siempre (`POST /quizzes/{id}/answers`).
- Las preguntas de supuesto quedan **fuera** de todo lo que funciona por tema: tests por tema y aleatorios, simulacros, repaso de falladas, repaso espaciado, marcadas, estadísticas por tema y contenido offline.
- App: el listado de supuestos distingue los tipo test; al tocar uno se crea el test y se abre `QuizPage`, que muestra el enunciado en un bloque plegable.
- Un supuesto tipo test real en el contenido del repo (verificado ejecutando SQL).

**No incluye:**
- Nota sobre 25 ni penalización por fallo. El resumen es el de cualquier test: aciertos y fallos. Las bases no fijan la penalización del ejercicio práctico.
- Modo «entrega al final» con tiempo, como el simulacro. La corrección es inmediata, pregunta a pregunta.
- Supuestos mixtos (unos apartados de desarrollo y otros tipo test).
- Supuestos tipo test sin conexión: necesitan servidor, igual que los de desarrollo.
- Estadísticas propias de los supuestos tipo test. Las respuestas cuentan para la actividad diaria, el objetivo y la XP, pero no para la precisión por tema.
- Más supuestos tipo test: se añaden en #98.

## Diseño

### Contenido
Mismo directorio y mismo `content/schema/practical-case.schema.json`. Un supuesto tiene `parts` (de desarrollo) **o** `questions` (tipo test), nunca los dos. El esquema lo expresa con `oneOf`, y el formato se deduce de cuál de los dos aparece: no hay propiedad `format`.

```json
{
  "$schema": "../../../schema/practical-case.schema.json",
  "key": "malaga-programador-c1/practical-cases/0007",
  "title": "Consultas sobre el padrón de un ayuntamiento",
  "section": "Bloque II-A. Materias específicas",
  "statement": "El ayuntamiento guarda el padrón en estas tablas…\n\nCREATE TABLE …",
  "estimatedMinutes": 30,
  "questions": [
    {
      "key": "malaga-programador-c1/practical-cases/0007/01",
      "statement": "¿Cuántas filas devuelve esta consulta?…",
      "options": [ { "text": "3", "isCorrect": true }, { "text": "4", "isCorrect": false } ],
      "explanation": "…",
      "legalReference": "PostgreSQL 17, §7.2.4 …"
    }
  ]
}
```
- Cada pregunta tiene la forma de una pregunta de tema (`topic.schema.json`: mismas propiedades, límites y una sola opción correcta). Conviene sacar la definición de pregunta a un `$defs` compartido o copiarla tal cual. Lo que el editor admita sin problemas.
- Entre **5 y 40** preguntas (`Limits.MinCaseQuestions`, `Limits.MaxCaseQuestions`).
- Cada `key` de pregunta empieza por la `key` del supuesto seguida de `/` (`practical_case.invalid_question_key`), y las keys van en **orden ordinal estrictamente creciente** dentro del fichero (`practical_case.questions_out_of_order`). El orden del test es el orden por `Key`, así que coincide con el del fichero.
- Las keys de preguntas son únicas en **todo** el contenido, también frente a las de los temas: comparten la tabla `questions` y su índice único.

### Dominio
- **`PracticalCaseFormat`** (`OpoStudy.Domain/PracticalCases/`): `Developed = 0`, `Test = 1`.
- **`PracticalCase`**:
  - Nueva propiedad `Format`. `Create(...)` sigue creando supuestos de desarrollo (con `parts`, 1..10).
  - Nuevo `CreateTest(examId, key, title, section, statement, estimatedMinutes)`, sin apartados (`Parts` vacío, `MaxPoints` 0). Las preguntas son agregados aparte, como las de un tema.
  - `Update(...)` (desarrollo) lanza `practical_case.format_changed` si el supuesto es tipo test. Nuevo `UpdateTest(examId, title, section, statement, estimatedMinutes)`, que lanza el mismo error si el supuesto es de desarrollo. Mensaje: «No se puede cambiar el formato de un supuesto existente; crea otro con una key nueva y desactiva este.»
- **`Question`**:
  - `TopicId` pasa a `Guid?` y se añade `PracticalCaseId` (`Guid?`). Invariante: exactamente uno de los dos tiene valor.
  - `Create(topicId, …)` no cambia. Nuevo `CreateForPracticalCase(practicalCaseId, key, statement, explanation, legalReference, options)`.
  - `Update(topicId, …)` lanza `question.owner_kind_changed` si la pregunta es de un supuesto. Nuevo `UpdateForPracticalCase(practicalCaseId, …)`, con el error simétrico. Así una key no puede pasar de un tema a un supuesto ni al revés.
  - Nueva propiedad `bool IsPracticalCaseQuestion => PracticalCaseId is not null`.
- **`QuizMode.PracticalCase`** (al final del enum). `QuizAttempt` gana `PracticalCaseId` (`Guid?`).
  - Nuevo `QuizAttempt.CreateForPracticalCase(userId, examId, practicalCaseId, questionIds, now)`. `TopicId` es `null` y valen las mismas validaciones de número (1..`MaxQuestionsPerQuiz`) y de duplicados.
  - `Create(...)` rechaza `QuizMode.PracticalCase` con `quiz.invalid_mode`, igual que hace con `MockExam`.
  - `Answer(...)` funciona igual que en un test por tema: corrección inmediata, y el test termina al responder la última pregunta.
- Límites en `Limits`: `MinCaseQuestions = 5`, `MaxCaseQuestions = 40` (≤ `MaxQuestionsPerQuiz`).

### Datos (migración `AddPracticalCaseTestFormat`)
- `practical_cases.format` int not null default 0.
- `questions.topic_id` pasa a nullable. Nueva columna `questions.practical_case_id` uuid nullable, con FK → `practical_cases` (Restrict) e índice. Check constraint `ck_questions_owner`: `(topic_id IS NULL) <> (practical_case_id IS NULL)`.
- `quiz_attempts.practical_case_id` uuid nullable, con FK → `practical_cases` (Restrict) e índice.
- Las filas existentes no cambian: todas tienen `topic_id`.

### Lector e importador (`OpoStudy.Infrastructure/Content`)
- `ContentReader` lee los dos formatos y valida cada pregunta con las mismas reglas y rutas JSON que las de tema (`$.questions[i].options[j].text`…), más las reglas de key y orden de arriba. Un fichero con `parts` y `questions` a la vez, o sin ninguno de los dos, da error en `$`.
- Una key repetida entre preguntas de temas y de supuestos es un error (se informa en el segundo fichero, en orden alfabético de ruta).
- `ExamContent` lleva los supuestos tipo test con sus preguntas. La forma concreta la elige quien implemente; por ejemplo, `PracticalCaseContent` con `Format` y `Questions`.
- `ContentImporter`, en la misma transacción de siempre:
  - Supuestos: upsert por `key` con `Create`/`CreateTest` o `Update`/`UpdateTest`. Si un supuesto cambia de formato, `practical_case.format_changed` aborta la importación sin cambios parciales (`ContentImportException`, código de salida 2), igual que `part_count_changed`.
  - Preguntas de supuesto: upsert por `key`. Se desactivan las de los supuestos importados que ya no están en el fichero y se reactivan las que vuelven. Si se desactiva un supuesto, también se desactivan sus preguntas.
  - Si una pregunta pasa de un tema a un supuesto, o al revés, `question.owner_kind_changed` aborta la importación de la misma forma.
  - Ojo con la desactivación de preguntas de tema: hoy filtra por `examTopicIds.Contains(q.TopicId)`. Con `TopicId` nullable tiene que seguir sin tocar las preguntas de supuesto.
- `ImportReport`: las preguntas de supuesto se suman a los contadores de preguntas que ya existen. No hace falta un contador nuevo.

### Exclusión de las preguntas de supuesto en el resto de la API
El compilador marcará cada uso de `q.TopicId` por el cambio a `Guid?`. Hay que revisarlos todos. Las consultas que unen con `Topics` (`t.Id == q.TopicId`) ya las excluyen solas. Hay que cambiar estas:
- `Features/Quizzes/MistakeQueries.cs` (`db.Questions.Where(q => q.IsActive)`): añadir `q.TopicId != null`. Las falladas de un supuesto **no** entran en el repaso.
- `Features/Stats/StatsQueries.cs` (agrupa por `q.TopicId`): excluir `TopicId == null`.
- `Features/Progress/ProgressRecorder.cs`: no crear ni actualizar `ReviewSchedule` en las respuestas de un test `PracticalCase`. XP, objetivo diario y racha sí cuentan, como en cualquier test.
- `Features/Questions/QuestionsEndpoints.cs`:
  - `IsAvailableAsync` (reportar) acepta también las preguntas activas de un supuesto activo de una oposición activa.
  - **Marcar** (`PUT /questions/{id}/bookmark`) sigue aceptando solo preguntas de tema: con una de supuesto devuelve `404 question.not_found`, porque sin el enunciado común la pregunta no se entiende.
- `POST /practical-cases/{id}/gradings` con un supuesto tipo test → `422 practical_case.not_gradable` («Este supuesto es tipo test: se hace como un test, sin corrección.»).
- `GET /quizzes/{id}` y `POST /quizzes/{id}/answers` ya cargan las preguntas por id. Hay que comprobar que no dependen del tema; si dependen, se corrigen.
- `POST /quizzes/sync` sigue aceptando solo los modos que acepta hoy. `PracticalCase` se rechaza con el 400 o 422 que ya devuelve para un modo no válido.

### API
| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| GET | `/api/v1/exams/{examId}/practical-cases` | Usuario | → `200 IReadOnlyList<PracticalCaseSummaryResponse>`, con `Format` y `QuestionCount` |
| GET | `/api/v1/practical-cases/{id}` | Usuario | → `200 PracticalCaseResponse`, con `Format` y `QuestionCount`; los tipo test, con `Parts` vacío |
| POST | `/api/v1/practical-cases/{id}/quizzes` | Usuario | sin cuerpo → `201 QuizResponse` (`Location: /api/v1/quizzes/{quizId}`); `404 practical_case.not_found`; `422 practical_case.not_test` si es de desarrollo; `422 practical_case.no_questions` si no tiene preguntas activas |
| GET | `/api/v1/quizzes/{id}` | Dueño | → `QuizResponse` con `PracticalCase` relleno cuando `Mode = "PracticalCase"` |
| GET | `/api/v1/quizzes` | Usuario | incluye los tests de supuesto, con `PracticalCaseTitle` |

Contratos. Los parámetros nuevos van **al final** y con valor por defecto, para no romper la app instalada:
```csharp
public sealed record PracticalCaseSummaryResponse(Guid Id, string Title, string? Section, int PartCount, int MaxPoints, int EstimatedMinutes, string Format = "Developed", int QuestionCount = 0);
public sealed record PracticalCaseResponse(/* …actuales… */, string Format = "Developed", int QuestionCount = 0);
public sealed record QuizPracticalCaseResponse(Guid Id, string Title, string Statement);
public sealed record QuizResponse(/* …actuales… */, QuizPracticalCaseResponse? PracticalCase = null);
public sealed record QuizSummaryResponse(/* …actuales… */, string? PracticalCaseTitle = null);
```
- `Format` es `"Developed"` o `"Test"`. Hay que actualizar los comentarios de `Mode` en `QuizResponse` y `QuizSummaryResponse`.
- El test usa **todas** las preguntas activas del supuesto, ordenadas por `Key` (ordinal). Se crea uno nuevo en cada `POST`, igual que los tests por tema.
- `QuizQuestionResponse.IsBookmarked` siempre es `false` en un test de supuesto.
- Códigos nuevos en `Api/Errors/DomainErrors`: `practical_case.not_test` («Este supuesto no es tipo test.»), `practical_case.no_questions` («Este supuesto no tiene preguntas.») y `practical_case.not_gradable`.
- Nuevos tipos en `ApiJsonContext` de Mobile.Core: `QuizPracticalCaseResponse`, y cualquier otro que haga falta.

### App
- **`PracticalCasesPage`**: en los tipo test, el elemento muestra «Tipo test · N preguntas · M min» en lugar de apartados y puntos. Al tocarlo se llama a `POST /practical-cases/{id}/quizzes` y se navega a `Routes.Quiz` con el `quizId` y el título del supuesto. No pasa por `PracticalCasePage` y no gasta cuota: el texto de la cuota sigue siendo solo de los de desarrollo. Si falla la creación, se muestra el error en la página con el patrón de siempre (`ApiErrorMessages`).
- **`QuizPage` / `QuizViewModel`**, cuando `PracticalCase` no es `null`:
  - Bloque plegable «Enunciado del supuesto» encima de la pregunta, con el texto seleccionable y los saltos de línea conservados (puede llevar SQL o código). Reutiliza el patrón plegable de `GradingPage` (estado anunciado a TalkBack). Está **desplegado** mientras no hay ninguna respuesta y **plegado** en cuanto se responde la primera. El usuario puede abrirlo y cerrarlo cuando quiera, también en el resumen final.
  - Se oculta el botón «Marcar». «Reportar» se mantiene.
  - Funciona solo con conexión. Un error de conectividad al responder **no** adopta el test en local (`AdoptCurrentQuizAsync`): muestra el error y se puede reintentar. Tampoco se llama a `RecordMistakeAnswerAsync`.
  - El título es el del supuesto.
- **`QuizTitles`**: constante `PracticalCaseMode = "PracticalCase"`. `For(summary)` devuelve `PracticalCaseTitle`, que es lo que usan el historial y la tarjeta «Test a medias» de Home.
- Retomar desde «Test a medias» funciona sin hacer nada más, porque `GET /quizzes/{id}` trae el enunciado.
- Pantallas con la skill `maui-ui`: tema claro y oscuro, fuente al 200 % y TalkBack en el bloque plegable.

### Supuesto del repo
`0007-consultas-sql-padron.json` (o un nombre parecido), sección «Bloque II-A. Materias específicas»:
- El enunciado define 2-3 tablas pequeñas con datos (`CREATE TABLE` + `INSERT`) de un caso municipal plausible.
- **10 preguntas** sobre el resultado de consultas: `JOIN`, `LEFT JOIN` con `NULL`, `GROUP BY`/`HAVING`, `COUNT(*)` frente a `COUNT(col)`, `DISTINCT`, subconsulta, `NULL` en comparaciones y orden.
- Todas las respuestas se comprueban **ejecutando** el SQL en `postgres:17-alpine` y en `postgres:19`. Solo se pregunta lo que dé lo mismo en las dos.
- `legalReference` cita la sección del manual de PostgreSQL (o del estándar, si el comportamiento es SQL estándar).
- Se redacta en el hilo principal con la skill `content-author` y siguiendo las lecciones de las tandas anteriores: la correcta no es la más larga y los distractores son plausibles.

## Seguridad
- `POST /practical-cases/{id}/quizzes` está bajo la política por defecto. El test pertenece a quien lo crea, y `GET`/`answers` siguen comprobando el dueño como hoy.
- El supuesto se resuelve solo entre los activos de oposiciones activas: un id ajeno o inactivo devuelve 404.
- No hay secretos ni datos personales nuevos. El enunciado ya es público (`GET /practical-cases/{id}`).

## Criterios de aceptación
- [x] El esquema JSON valida el supuesto nuevo y los 6 existentes. Un fichero con `parts` y `questions` a la vez, o sin ninguno de los dos, no valida.
- [x] `RepositoryContentTests` falla con fichero, ruta JSON y motivo si: una pregunta de supuesto tiene la key con un prefijo distinto o fuera de orden, hay menos de 5 preguntas, o una key se repite entre un tema y un supuesto.
- [x] Importar dos veces no cambia filas. Si se quita una pregunta del supuesto, se desactiva; si se quita el supuesto, se desactivan él y sus preguntas; si vuelven, se reactivan.
- [x] Cambiar el formato de un supuesto, o mover una pregunta entre un tema y un supuesto, aborta la importación sin cambios parciales.
- [x] `POST /practical-cases/{id}/quizzes` crea un test con todas las preguntas activas en orden de `Key`. Responder da corrección inmediata, XP y objetivo diario.
- [x] Las preguntas de supuesto no aparecen en tests por tema ni aleatorios, simulacros, repaso de falladas, repaso espaciado, marcadas, estadísticas por tema, recuentos de preguntas por tema ni en `/offline-content`. Responderlas no crea `review_schedules`.
- [x] Los errores devuelven ProblemDetails con `code`: anónimo → 401; supuesto inexistente o inactivo → 404; supuesto de desarrollo en `/quizzes` → 422 `practical_case.not_test`; supuesto tipo test en `/gradings` → 422 `practical_case.not_gradable`; marcar una pregunta de supuesto → 404.
- [x] Reportar una pregunta de supuesto funciona.
- [x] La app lista el supuesto tipo test, crea el test, muestra el enunciado plegable (desplegado al empezar y plegado tras la primera respuesta) y oculta «Marcar». Sin conexión, muestra el error sin pasarse a modo offline. Se comprueba en el emulador con tema claro y oscuro y con la fuente al 200 %.
- [x] El historial y «Test a medias» muestran el título del supuesto y permiten retomarlo.
- [x] El glosario del ADR está actualizado: ya está escrito y se commitea en la rama.

## Plan de tests
- **Dominio:** `CreateTest`; cambiar de formato con `Update` o `UpdateTest` → `format_changed`, sin tocar nada; `Question.CreateForPracticalCase`; `owner_kind_changed` en los dos sentidos; `QuizAttempt.CreateForPracticalCase`; `Create` con `PracticalCase` → `invalid_mode`; `Answer` en modo `PracticalCase` termina el test.
- **`ContentReaderTests`:** supuesto tipo test válido; `parts` y `questions` a la vez; ninguno de los dos; prefijo de key incorrecto; keys fuera de orden; menos de 5 preguntas; pregunta con dos correctas (ruta `$.questions[i].options`); key repetida con un tema.
- **`ContentImporterTests` (Testcontainers):** alta; reimportación sin cambios; desactivar y reactivar una pregunta y el supuesto entero; `format_changed` y `owner_kind_changed` sin cambios parciales.
- **Integración API:**
  - `PracticalCaseQuizzesEndpointsTests`: 201 con el orden correcto, 404, 422 `not_test` y `no_questions`, 401; responder → XP y sin `review_schedules`.
  - Gradings: 422 `not_gradable`.
  - Bookmark: 404 con una pregunta de supuesto. Report: 204.
  - Regresión de exclusión con un supuesto tipo test sembrado (`ContentSeeder` ampliado): test aleatorio, recuento de preguntas por tema, `/offline-content`, `/me/mistakes`, stats por tema y candidatos de simulacro.
  - `GET /quizzes` y `GET /quizzes/{id}` con `PracticalCaseTitle` y `PracticalCase`.
- **Mobile.Core:**
  - `PracticalCasesViewModel`: un tipo test crea el test y navega a `Quiz`; un error de creación se muestra.
  - `QuizViewModel` con `PracticalCase`: enunciado desplegado y plegado tras la primera respuesta; `CanBookmark` falso; un error de conectividad no adopta el test en local.
  - `QuizTitles.For` con `PracticalCaseTitle`.
- **Arquitectura:** los tests existentes siguen en verde.
- **Manual:** AppHost + emulador. Importar, listar, hacer el supuesto entero, retomarlo desde «Test a medias», tema claro y oscuro, fuente al 200 %, TalkBack en el plegable y modo avión al responder.
