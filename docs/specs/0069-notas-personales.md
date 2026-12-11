# 0069 — Notas personales en las preguntas

- **Issue:** #198
- **Milestone:** v0.12.0
- **Estado:** implementada

## Objetivo
El usuario apunta en una pregunta un truco, una regla mnemotécnica o una duda, y la ve cada vez que esa pregunta sale, siempre después de responderla. Puede consultar todas sus notas en «Mis notas» y hacer un test con esas preguntas. Las notas se crean y editan también sin conexión y se sincronizan al volver la conexión.

## Decisiones
- **Una nota de texto por usuario y pregunta**, de hasta 1000 caracteres, en la tabla `question_notes`. Guardar una nota vacía la borra. No hay historial de versiones.
- **La app es offline-first para las notas.** La app lee siempre las notas de su SQLite local, con o sin conexión. Cada cambio se guarda en local como pendiente y después se envía. El servidor es la copia de seguridad y la fuente para una instalación nueva. Por eso las respuestas de test **no** llevan la nota: la API solo expone la lista de notas y el guardado.
- **Gana la última escritura**, por la hora en que el usuario editó la nota (`UpdatedAt` del cliente, sin pasar de la hora del servidor). Si el servidor tiene una versión más reciente, la conserva y la devuelve, y la app la adopta. No hay resolución de conflictos entre dispositivos más allá de esto (como en la 0014).
- **La nota se ve después de responder, nunca antes.** En el test aparece con el feedback de la pregunta. En el resumen de un test terminado (que es también lo que abre el historial) se ve en todas las preguntas, porque el test ya no se puede responder. En el modo tarjeta se ve al girar la tarjeta, sin editarla.
- **Test de notas: `QuizMode.Notes`**, como `Bookmarks`: tema opcional, cuenta para objetivo diario, racha y XP, y el resumen es el normal. Solo entran preguntas de temas (no de supuestos ni de exámenes oficiales), como en el resto de repasos. Con conexión lo crea el servidor (`NotedOnly`), después de enviar las notas pendientes. Sin conexión, o si las notas pendientes no se han podido enviar, la app lo crea en local con la copia offline y se sincroniza por `POST /quizzes/sync`, que pasa a aceptar `Notes`. El servidor no comprueba que las preguntas sigan teniendo nota.
- **Máximo de 2000 notas por usuario** (`Limits.MaxQuestionNotesPerUser`), para acotar el tamaño de la lista. La app lo comprueba antes de guardar en local.
- **Borrar la cuenta borra las notas** (cascade en el servidor y borrado local de las del usuario, como su cola de tests).

## Alcance
**Incluye:**
- Dominio: entidad `QuestionNote`, modo `QuizMode.Notes`, `Limits.MaxQuestionNotesPerUser`.
- Datos: tabla `question_notes` con migración.
- API: `GET /question-notes`, `PUT /questions/{questionId}/note`, `CreateQuizRequest.NotedOnly` y `Notes` en `POST /quizzes/sync`.
- App: tabla local, almacén y sincronización de notas; editor de notas; la nota en el test, el resumen y el modo tarjeta; pantalla «Mis notas» con su test, accesible desde Temas.
- Docs: glosario, CHANGELOG y roadmap del README.

**No incluye:**
- Notas en el simulacro ni en los exámenes oficiales (`MockExamPage`).
- Editar la nota desde el modo tarjeta (solo se ve).
- Formato (negrita, listas), imágenes o adjuntos en la nota.
- Buscar dentro de las notas (lo cubrirá el buscador, #199).
- Interruptor «Solo con nota» en Temas o test de notas por tema.
- Compartir notas entre usuarios.

## Diseño
### Glosario
En `docs/adr/0001-stack-y-arquitectura.md`: Nota personal → `QuestionNote`; Test de preguntas con nota → modo `Notes`.

### Dominio
**`Questions/QuestionNote`** (clave compuesta `UserId` + `QuestionId`), con `Guard` como el resto:
- `UserId`, `QuestionId`, `Text` (`string`), `UpdatedAt` (`DateTimeOffset`).
- `const int MaxTextLength = 1000`.
- `static QuestionNote Create(Guid userId, Guid questionId, string text, DateTimeOffset updatedAt)` y `void Update(string text, DateTimeOffset updatedAt)`. Recortan el texto (`Trim`); vacío o de más de 1000 caracteres → `DomainRuleException`.

**`Quizzes/QuizMode.Notes`** (valor nuevo al final, comentario XML «Review of the questions the user has a note on; the topic is optional.»). En `QuizAttempt.Create` se comporta como `Bookmarks`.

**`Limits.MaxQuestionNotesPerUser = 2000`**.

### API
Rutas bajo `/api/v1`, con usuario autenticado y la política `per-user` del grupo. En la feature existente `Features/Questions/QuestionsEndpoints.cs` (skill `new-endpoint`). Contratos en `Contracts/Questions/`, registrados en `ApiJsonContext` y en el cliente Refit (`GetQuestionNotesAsync`, `SaveQuestionNoteAsync`).

| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| GET | `/question-notes` | Usuario | → `200 IReadOnlyList<QuestionNoteResponse>` |
| PUT | `/questions/{questionId}/note` | Usuario | `SaveQuestionNoteRequest` → `200 QuestionNoteResponse` · `204` · `400` · `404 question.not_found` · `422 question_note.limit_reached` |
| POST | `/quizzes` | Usuario | `CreateQuizRequest` (+ `NotedOnly`) → `201 QuizResponse` · `400` · `422 quiz.no_notes` |
| POST | `/quizzes/sync` | Usuario | sin cambios de contrato; acepta `Mode = "Notes"` |

**Contratos:**
- `SaveQuestionNoteRequest(string? Text, DateTimeOffset UpdatedAt)`: `Text` vacío, solo espacios o `null` = borrar.
- `QuestionNoteResponse(Guid QuestionId, Guid ExamId, Guid? TopicId, string? ContextTitle, string Statement, string Text, DateTimeOffset UpdatedAt)`. `ContextTitle` es el título del tema, del supuesto o del examen oficial al que pertenece la pregunta (dato de contenido, no texto de UI). `TopicId` solo en preguntas de temas.

**`GET /question-notes`** (`WithName("GetQuestionNotes")`): todas las notas del usuario cuyas preguntas siguen activas y pertenecen a una oposición activa, por `UpdatedAt` descendente, con una sola consulta proyectada (`AsNoTracking`). Sin paginación: está acotado por el máximo de 2000.

**`PUT /questions/{questionId}/note`** (`WithName("SaveQuestionNote")`, `ProducesValidationProblem`):
- Validación (`ValidationProblem`): `UpdatedAt` no puede ser `default` (`updatedAt`: «Falta la fecha de la nota.»); texto recortado de más de 1000 caracteres (`text`: «La nota no puede superar los 1000 caracteres.»).
- La pregunta debe existir, estar activa y pertenecer a una oposición activa (`IsAvailableAsync`, incluyendo supuestos y exámenes oficiales, para que el `PUT` acepte lo mismo que devuelve el `GET`). Si no → `404 question.not_found`. Aplica también al borrar.
- `at = min(request.UpdatedAt, now)`.
- **Texto no vacío:**
  - Sin nota previa: si el usuario ya tiene 2000 → `422 question_note.limit_reached`, «Has llegado al máximo de 2000 notas.». Si no, `QuestionNote.Create`.
  - Con nota previa: si `nota.UpdatedAt > at`, no cambia nada. Si no, `Update(text, at)`.
  - Responde `200` con la nota que queda guardada.
- **Texto vacío:** si hay nota y `nota.UpdatedAt > at`, no se borra y responde `200` con ella. Si no, la borra (o no hay ninguna) y responde `204`.
- Dos `PUT` simultáneos que crean la misma nota chocan en la clave primaria: captura la violación (`23505` con `QuestionNotesPrimaryKey`) y responde como si ya existiera, igual que el marcado.

**`POST /quizzes`**: `CreateQuizRequest` gana un último parámetro `bool NotedOnly = false`, excluyente con `MistakesOnly`, `DueOnly`, `BookmarkedOnly` y `UnseenOnly` (mismo 400 y mismo patrón que `BookmarkedOnly`; actualiza el comentario XML). Candidatas: preguntas activas de temas de la oposición (o del tema, o de `TopicIds`) con nota del usuario, al azar, hasta `QuestionCount`. Modo `Notes`. Sin ninguna → `422 quiz.no_notes`, «No tienes preguntas con nota aquí.». `QuizResponse.Mode` y `QuizSummaryResponse.Mode` pueden valer `"Notes"`: actualiza sus comentarios XML.

**`POST /quizzes/sync`**: acepta `Notes` al crear un test nuevo, con tema opcional, como `Review`. Actualiza el mensaje del `ValidationProblem` de `mode` para incluirlo.

Códigos nuevos en `DomainErrors`: `question_note.limit_reached` (422) y `quiz.no_notes` (422). `question.not_found` ya existe.

### Datos
Skill `new-ef-migration`, migración `AddQuestionNotes`. Nombres de restricciones en `DbConstraintNames`.
- `question_notes`: `user_id` FK → `users` (cascade), `question_id` FK → `questions` (cascade), PK `(user_id, question_id)` (`QuestionNotesPrimaryKey`), `text` varchar(1000) not null, `updated_at` timestamptz not null.

### App
Skill `maui-ui`: claro y oscuro, fuente al 200 %, TalkBack, capturas en el emulador.

**SQLite local (`OfflineDatabase`, versión 8):**
```sql
CREATE TABLE IF NOT EXISTS question_notes (
    user_id TEXT NOT NULL,
    question_id TEXT NOT NULL,
    exam_id TEXT NOT NULL,
    topic_id TEXT NULL,
    context_title TEXT NULL,
    statement TEXT NOT NULL,
    text TEXT NULL,               -- NULL = deletion pending to be sent
    updated_at TEXT NOT NULL,
    dirty INTEGER NOT NULL DEFAULT 0,
    PRIMARY KEY (user_id, question_id));
CREATE INDEX IF NOT EXISTS ix_question_notes_user_exam ON question_notes (user_id, exam_id);
```
Sube `CurrentVersion` a 8 y aplica `SchemaV8` como `SchemaV7` (idempotente).

**`Mobile.Core/Notes`** (interfaces para poder testearlas, singletons en DI):
- `IQuestionNoteStore`, siempre del usuario actual (`IAuthService.UserId`; sin sesión, vacío y sin escribir):
  - `GetAsync(questionId)` → `string?` y `GetManyAsync(questionIds)` → diccionario `questionId → texto`. Las filas con `text` `NULL` no existen para la lectura.
  - `ListAsync(examId)` → `IReadOnlyList<LocalQuestionNote>` (`QuestionId`, `TopicId`, `ContextTitle`, `Statement`, `Text`, `UpdatedAt`), por `updated_at` descendente.
  - `SaveAsync(QuestionNoteDraft draft, string? text)`. `QuestionNoteDraft(Guid QuestionId, Guid ExamId, Guid? TopicId, string? ContextTitle, string Statement)`. Recorta el texto; vacío = borrar (la fila queda con `text = NULL` hasta que el envío la elimina). Guarda con `updated_at` del `TimeProvider` y `dirty = 1`. Si es una nota nueva y el usuario ya tiene 2000, lanza una excepción con el texto «Has llegado al máximo de 2000 notas.». Si `TopicId`/`ContextTitle` vienen `null`, intenta completarlos con la copia offline del examen (`IOfflineContentStore`). Al terminar, lanza el evento `Changed(questionId)` y pide un envío en segundo plano (`IQuestionNoteSync.FlushAsync`, sin esperar ni mostrar errores).
  - `CountAsync(examId)` (para la fila de Temas), `PendingCountAsync()` y `DeleteUserDataAsync(userId)` (lo llama el borrado de cuenta, junto al de los tests locales; recibe el id porque la sesión ya no existe).
- `IQuestionNoteSync`, con un `SemaphoreSlim` (uno a la vez):
  - `FlushAsync(ct)`: envía cada fila `dirty = 1` del usuario, por `updated_at`, con `SaveQuestionNoteAsync`.
    - `200` → guarda en la fila lo que devuelve el servidor (texto, fecha, tema, título, enunciado) y `dirty = 0`.
    - `204` → borra la fila.
    - Solo se descarta la fila (con aviso en el log, sin ids de usuario) con un 400, con un 404 cuyo ProblemDetails tenga el código `question.not_found` y con un 422 con el código `question_note.limit_reached`. Cualquier otro 4xx (un 404 o 405 de ruta, p. ej. la app desplegada antes que la API, 401, 408, 429…) o 5xx, y los errores de conectividad, dejan la nota pendiente y paran el bucle.
    - Error de conectividad, 401, 408, 429 o 5xx → la deja pendiente y para el bucle.
    - Si durante el envío la fila ha cambiado (otro `SaveAsync`), no la sobrescribe: compara `updated_at` antes de aplicar la respuesta.
    - Devuelve si quedan pendientes.
  - `PullAsync(ct)`: `GetQuestionNotesAsync` y, en una transacción, borra las filas del usuario con `dirty = 0` e inserta las del servidor salvo las que tienen una fila local `dirty = 1`. Los errores de conectividad se ignoran.
- `OfflineSynchronizer` llama a `FlushAsync` y después a `PullAsync` donde hoy sincroniza los tests (al volver la conexión y al aparecer Inicio, antes de cargar).

**Editor de notas (`NoteEditorPage` / `NoteEditorViewModel`):**
- `Routes.NoteEditor = "note-editor"`, página modal registrada en DI y en la Shell. Recibe el `QuestionNoteDraft` con el patrón de navegación existente.
- Muestra el enunciado (texto secundario, como mucho 3 líneas) y un `Editor` multilínea con `MaxLength = 1000`, el texto actual y el contador «{n}/1000». `SemanticProperties.Description` «Tu nota» y pista «Un truco, una regla o una duda sobre esta pregunta».
- Botones: «Guardar» (principal), «Borrar nota» (solo si ya había nota; pide confirmación «¿Borrar la nota?») y «Cancelar» (si hay cambios sin guardar, pide confirmación «¿Descartar los cambios?»). Objetivos táctiles ≥ `MinTouchTarget`.
- Guardar o borrar llama a `SaveAsync` y cierra. El error del límite se muestra en `ErrorMessage` sin cerrar. Funciona igual sin conexión.
- Textos en Mobile.Core (`QuestionNoteTexts`).

**Test (`QuizViewModel` / `QuizPage`):**
- Al cargar el test (en línea o local), lee las notas de sus preguntas con `GetManyAsync` y las guarda por pregunta. Se suscribe a `Changed` para actualizar la de la pregunta afectada (y se desuscribe al salir).
- Con la pregunta actual respondida (tiene feedback), debajo de la aclaración aparece una tarjeta «Tu nota» con el texto y el botón «Editar nota». Si no hay nota, solo el botón «Añadir nota». Antes de responder no se ve nada de esto, ni siquiera el botón.
- El borrador usa `ExamId` del test, `TopicId` del test si lo tiene, el título del test como `ContextTitle` si es por tema (si no, `null`) y el enunciado.
- **Resumen** (`SummaryItem`): cada pregunta muestra su nota, si tiene, y el botón «Añadir nota» / «Editar nota», respondida o no.

**Modo tarjeta (`FlashcardsViewModel` / `FlashcardsPage`):** con la respuesta mostrada, si la pregunta tiene nota se ve «Tu nota» con el texto, debajo de la explicación. Solo lectura.

**«Mis notas» (`QuestionNotesPage` / `QuestionNotesViewModel`):**
- `Routes.QuestionNotes = "question-notes"`, con `QueryKeys.ExamId`. Título «Mis notas».
- Lista de `ListAsync(examId)`: `ContextTitle` (si hay), enunciado (como mucho 3 líneas) y la nota. Tocar un elemento abre el editor. Se recarga al volver del editor (o con `Changed`).
- Vacío: «Todavía no tienes notas. Añade una al responder una pregunta.».
- Botón «Hacer un test con mis notas» (visible si alguna nota tiene `TopicId`). Pie: «{n} preguntas» y, si hay notas sin tema, «Las notas de supuestos y exámenes oficiales no entran en el test.».
  - Con conexión: `FlushAsync`; si no quedan pendientes, `CreateQuizAsync(new CreateQuizRequest(examId, null, min(n, Limits.MaxQuestionsPerQuiz), NotedOnly: true))`.
  - Sin conexión, si quedan pendientes o si la creación falla por conectividad: `IOfflineQuizService.CreateNotesAsync(examId, questionIds)` con las preguntas con nota y tema (al azar, hasta `Limits.MaxQuestionsPerQuiz`, solo las que están en la copia offline; si no hay ninguna, el mensaje de `quiz.no_notes`). Modo `Notes`, sincronizable.
  - Navega al test con el título «Preguntas con nota» (`QuizTitles` gana `"Notes"`). El 422 se muestra como el resto de errores de creación.
- Funciona sin conexión (lee de local) y muestra el banner sin conexión como las demás pantallas.

**Temas (`TopicsPage`):** una fila «Mis notas» con el número de notas del examen («3 notas»; «Ninguna todavía» con 0), que abre la pantalla anterior. Funciona sin conexión.

### Docs
CHANGELOG (sección sin publicar), roadmap del README (notas personales hecho) y glosario.

## Seguridad
- El usuario sale siempre del token (`CurrentUserService`). Las notas se leen y escriben solo con su `UserId`; no hay ids de usuario en ruta ni cuerpo. Otro usuario no puede leer ni modificar una nota ajena: su `PUT` crea o cambia la suya.
- El `questionId` solo se acepta si la pregunta está activa (404 igual que si no existe). La lista solo devuelve enunciados de preguntas activas, que el usuario ya puede ver.
- Texto limitado a 1000 caracteres y máximo de 2000 notas por usuario; se guarda como texto plano y se muestra en `Label`/`Editor` (sin HTML). Rate limiting `per-user` existente.
- La hora del cliente no puede pasar de la del servidor, así que una nota no puede «blindarse» con una fecha futura.
- La SQLite local guarda las notas en el almacenamiento privado de la app, por usuario. No se escribe su texto en los logs. Borrar la cuenta borra las notas en el servidor (cascade) y en local.
- `NotedOnly` solo restringe las candidatas; la app sigue sin recibir la opción correcta antes de responder en los tests en línea. Sin secretos ni dependencias nuevas.

## Criterios de aceptación
- [x] `PUT /questions/{id}/note` crea, actualiza y borra (texto vacío) la nota del usuario; una fecha anterior a la guardada no la cambia y devuelve la del servidor; pregunta inexistente o inactiva → 404; texto largo → 400; la nota 2001 → 422.
- [x] `GET /question-notes` devuelve solo las notas del usuario, de preguntas activas, con examen, tema, título y enunciado.
- [x] `POST /quizzes` con `NotedOnly` crea un test `Notes` solo con preguntas de temas con nota; sin ninguna → 422 `quiz.no_notes`; combinado con otro filtro → 400. `POST /quizzes/sync` acepta `Notes`.
- [x] En la app, la nota se ve después de responder la pregunta, nunca antes; se edita desde el test, el resumen (y el historial) y «Mis notas»; se ve al girar una tarjeta.
- [x] «Mis notas» lista las notas del examen y permite hacer un test con ellas, con y sin conexión.
- [x] Una nota creada o editada sin conexión se ve al momento y se sincroniza al volver la conexión; tras reinstalar, las notas vuelven del servidor (esto último, cubierto por tests de `PullAsync`; no probado a mano).
- [x] Cada usuario solo puede leer y editar sus notas (servidor y SQLite local). Borrar la cuenta las borra.
- [x] `Model_HasNoPendingChangesToMigrate` en verde. Build sin warnings (backend y `net10.0-android`). Verificado en el emulador (claro, oscuro, fuente al 200 %, modo avión y auditoría de accesibilidad sin hallazgos; TalkBack solo en «Mis notas»). Roadmap, CHANGELOG y glosario actualizados.

## Plan de tests
- **Unitarios Domain:** `QuestionNote.Create`/`Update`: recorta, vacío lanza, más de 1000 lanza, ids vacíos lanzan; `QuizAttempt.Create` con `Notes` con y sin tema.
- **Integración:**
  - `PUT`: crear → 200 y fila; actualizar con fecha posterior → cambia; con fecha anterior → 200 con la del servidor y sin cambios; misma petición dos veces → mismo resultado; fecha futura → se guarda con la del servidor; texto vacío → 204 y sin fila; borrar con fecha anterior a la guardada → 200 y no borra; borrar sin nota → 204; 404 inexistente e inactiva; 400 con texto de 1001 y sin fecha; 422 al superar el máximo (siembra 2000 por BD); sin token → 401.
  - `GET`: solo las del usuario (la de otro no sale), excluye preguntas inactivas, `TopicId`/`ContextTitle` de una pregunta de tema y de una de supuesto, orden por fecha.
  - `NotedOnly`: por oposición y por tema, solo preguntas de temas con nota, `QuestionCount`, 422 sin notas, 400 combinado con `BookmarkedOnly`, `Mode = "Notes"` en `QuizResponse` y `GET /quizzes`.
  - `POST /quizzes/sync` crea un test `Notes` nuevo sin tema.
  - Borrar la cuenta borra las notas.
- **Unitarios Mobile.Core** (SQLite en fichero temporal, `FakeTimeProvider`):
  - `OfflineDatabase`: migra de la versión 7 a la 8 conservando los datos y es idempotente.
  - `QuestionNoteStore`: guardar, editar, borrar (deja de leerse), `dirty`, separación por usuario, límite de 2000, completa el tema desde la copia offline, lanza `Changed`.
  - `QuestionNoteSync`: 200 aplica y limpia `dirty`; 204 borra; 404/422 descartan; conectividad y 5xx conservan y paran; no pisa una fila editada durante el envío; `PullAsync` reemplaza las limpias y respeta las pendientes.
  - `NoteEditorViewModel`: guardar, borrar con confirmación, cancelar con cambios pide confirmación, contador, error del límite.
  - `QuizViewModel`: nota oculta antes de responder y visible después; botón «Añadir nota» solo tras responder; actualización con `Changed`; notas en el resumen.
  - `FlashcardsViewModel`: nota visible solo con la respuesta mostrada.
  - `QuestionNotesViewModel`: lista, vacío, test en línea con `NotedOnly` tras enviar pendientes, test local sin conexión o con pendientes sin enviar, aviso de notas sin tema.
  - `QuizTitles` con `"Notes"`; serialización de los contratos nuevos en `ApiJsonContext`.
- **Manual (AppHost + emulador):** añadir una nota tras responder, verla en el resumen y en el historial; en modo avión editar otra y crear una tercera, verlas en «Mis notas», hacer el test de notas sin conexión; volver a tener conexión y comprobar en la BD que están; borrar los datos de la app, entrar y ver que vuelven. Capturas en claro y oscuro, fuente al 200 % y TalkBack en el editor.
