# 0037 — Repaso de falladas sin conexión

- **Issue:** #95
- **Milestone:** v0.5.0
- **Estado:** implementada

## Objetivo
Sin conexión, el usuario puede ver cuántas falladas tiene y repasarlas, igual que en línea. La app guarda una copia de las falladas cada vez que las carga con conexión y la actualiza con lo que responde. Los repasos hechos sin conexión se sincronizan como el resto de tests offline. Es lo que la spec 0014 dejó fuera.

## Decisiones
- **El contador es el de la pantalla de temas**: el total del interruptor «Solo preguntas falladas» y la cuenta por tema (spec 0012). El inicio no tiene contador de falladas y no se le añade.
- **La API devuelve también los ids.** `TopicMistakeCountResponse` gana `QuestionIds`, en el mismo endpoint de falladas. No hay endpoint nuevo.
- **Falladas conocidas** = la última copia del servidor, guardada en SQLite por usuario y oposición, a la que se aplican las respuestas posteriores de la app, con y sin conexión. Una respuesta correcta saca la pregunta de la copia y una incorrecta la mete. Solo cuentan las preguntas que están en la caché de contenido de la oposición.
- **Sin copia no hay repaso sin conexión.** Si las falladas de esa oposición no se han cargado nunca en línea, se mantiene el comportamiento actual: el interruptor desactivado y «El repaso de falladas necesita conexión.».
- **El repaso sin conexión es un `QuizMode.Review` local.** Se crea con `Guid.CreateVersion7()`, como los tests offline de la 0014, y se sincroniza por `POST /quizzes/sync`, que pasa a aceptar `Review`, con tema opcional. El servidor no comprueba que las preguntas sigan siendo falladas: lo eran en la copia de la app, y responder una pregunta que ya no es fallada no hace daño.
- **«Quedan N falladas»** al terminar un repaso sin conexión se calcula con la copia local.
- **La copia es por usuario**, como la cola de la 0014: cerrar sesión no la borra y borrar la cuenta sí.
- **Limitación aceptada:** las respuestas del simulacro (0033) no actualizan la copia. Se corrige en la siguiente carga en línea de la pantalla de temas.

## Alcance
**Incluye:**
- Contracts y API: `QuestionIds` en `TopicMistakeCountResponse`; `Review` aceptado en `POST /quizzes/sync`.
- App: tabla SQLite `known_mistakes` (esquema v2), guardar la copia, aplicar las respuestas, contador y repaso sin conexión en la pantalla de temas, paso a offline si falla la red al crear un repaso y «Quedan N falladas» sin conexión.

**No incluye:**
- Repaso espaciado (`SpacedReview`), marcadas (`Bookmarks`) o simulacro sin conexión.
- Contador de falladas en el inicio.
- Aplicar a la copia las respuestas del simulacro.

## Diseño
### Dominio
Sin cambios. `QuizAttempt.Create` ya acepta `Review` con `topicId` opcional (spec 0012).

### API
| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| GET | `/api/v1/exams/{examId}/mistakes` (la de la 0012, sin cambiar la ruta) | usuario | → `MistakeSummaryResponse` con `QuestionIds` por tema |
| POST | `/api/v1/quizzes/sync` | usuario | `SyncQuizRequest` (sin cambios) → `SyncQuizResponse`; ahora también con `Mode = "Review"` |

- `TopicMistakeCountResponse(Guid TopicId, int Count, IReadOnlyList<Guid> QuestionIds)`: `QuestionIds` son las falladas del tema ordenadas por `QuestionId`, y `Count == QuestionIds.Count`. Sale de la misma consulta (`MistakeQueries.PendingMistakes`), sin una segunda ida a la BD.
- `SyncQuiz`, al crear un test que no existe:
  - Modos válidos: `ByTopic` (con tema), `Random` (sin tema) y `Review` (con o sin tema).
  - Cualquier otro modo → el `ValidationProblem` de `mode` de siempre, con el mensaje «El modo del test no es válido: solo se crean sin conexión tests por tema, aleatorios o repasos de falladas.».
  - El resto de validaciones no cambia: oposición activa, tema de la oposición y preguntas de la oposición.

### Datos
Servidor: sin migración.

App (SQLite, `OfflineDatabase`): `CurrentVersion = 2`. La migración v1 → v2 solo crea las tablas nuevas, y las instalaciones nuevas aplican v1 y luego v2:
```sql
CREATE TABLE IF NOT EXISTS known_mistake_snapshots (
    user_id TEXT NOT NULL,
    exam_id TEXT NOT NULL,
    fetched_at TEXT NOT NULL,
    PRIMARY KEY (user_id, exam_id));
CREATE TABLE IF NOT EXISTS known_mistakes (
    user_id TEXT NOT NULL,
    exam_id TEXT NOT NULL,
    question_id TEXT NOT NULL,
    topic_id TEXT NOT NULL,
    PRIMARY KEY (user_id, exam_id, question_id));
```
Una fila en `known_mistake_snapshots` significa que hay copia, aunque tenga 0 falladas. Si no hay fila, no hay copia.

### App
**`KnownMistakeStore`** (`Mobile.Core/Offline/`, `sealed`, sobre `OfflineDatabase`, igual que `LocalQuizStore`):
- `ReplaceAsync(userId, examId, MistakeSummaryResponse summary, DateTimeOffset fetchedAt)`, en una transacción:
  1. Borra la copia anterior y escribe la fila de snapshot y una fila por id.
  2. Reaplica en orden de `answered_at` las respuestas **no sincronizadas** (`pending_answers.synced = 0`) de los tests locales de ese usuario y oposición. Así, una copia del servidor que aún no tiene las respuestas offline no las pierde.
- `GetAsync(userId, examId)` → `KnownMistakes?`: `null` si no hay snapshot. `record KnownMistakes(DateTimeOffset FetchedAt, IReadOnlyDictionary<Guid, Guid> TopicByQuestion)`.
- `ApplyAnswerAsync(userId, examId, questionId, Guid? topicId, bool isCorrect)`. Si no hay snapshot, no hace nada. Si es correcta, borra la fila. Si es incorrecta y hay `topicId`, hace `INSERT OR IGNORE`.
- `DeleteUserDataAsync(userId)`: borra las dos tablas de ese usuario.

**`IOfflineQuizService` / `OfflineQuizService`** (usan el usuario de `IAuthService`):
- `SaveMistakesAsync(Guid examId, MistakeSummaryResponse summary)` → `ReplaceAsync` con `time.GetUtcNow()`.
- `GetKnownMistakesAsync(Guid examId)` → `MistakeSummaryResponse?`. Devuelve `null` sin snapshot. Con snapshot, cruza la copia con la caché de contenido: descarta los ids que no están, cuenta y agrupa por tema (solo los temas con `Count > 0`, ordenados por `Topic.Number`) y saca el `Total`. Sin contenido descargado devuelve `null`.
- `RecordAnswerAsync(Guid examId, Guid questionId, bool isCorrect)`: busca el tema de la pregunta en la caché de contenido (si no está, `topicId = null`) y llama a `ApplyAnswerAsync`.
- `AnswerAsync` (la respuesta offline de siempre) llama también a `RecordAnswerAsync` después de guardar la respuesta.
- `CreateReviewAsync(Guid examId, Guid? topicId, int questionCount)` → `QuizResponse`:
  - El pool son las falladas conocidas que están en la caché de contenido, filtradas por tema si llega.
  - Se barajan con `_random` y se cogen `questionCount`. Modo `"Review"`. Título `QuizTitles.ForTopic(topic.Title, mistakesOnly: true)` o el de «Repaso de falladas» que ya usa la app.
  - Sin contenido → `OfflineQuizException(NoContentDownloaded)`. Sin snapshot → nueva `OfflineQuizException(MistakesNeedConnection)` («El repaso de falladas necesita conexión.»). Pool vacío → `NoQuestionsAvailable`.
- `DeleteUserDataAsync` borra también la copia de falladas.
- `QuizSyncService` envía el `Mode` del test local, así que no cambia.

**`TopicsViewModel`:**
- `LoadMistakesAsync`:
  - Con éxito en línea: llama a `SaveMistakesAsync` (un fallo se registra en el log y no se propaga) y usa la respuesta como ahora.
  - Si falla por conectividad, o si la pantalla carga desde la caché offline (el bloque «Reviews need the server's history»): usa `GetKnownMistakesAsync`. Con resultado, rellena `_mistakesByTopic` y `MistakeTotal` con `MistakesNeedConnection = false`. Con `null`, se queda como ahora (`MistakesNeedConnection = true`).
- `StartQuizAsync`: `NeedsServer` pasa a ser solo `BookmarkedOnly`.
  - Con `MistakesOnly` sin conexión, o si falla la red al crear el repaso, se llama a `CreateReviewAsync` en lugar de `CreateAsync`.
  - Los errores de `OfflineQuizException` se muestran como ahora.

**`QuizViewModel`:**
- Tras una respuesta en línea con éxito (`SubmitAnswerAsync`), llama a `offlineQuizzes.RecordAnswerAsync(_examId, questionId, feedback.IsCorrect)`. Un fallo se registra en el log y nunca interrumpe el test.
- `LoadMistakesLeftAsync` sin conexión (`IsOffline`) o si falla por conectividad: calcula `left` con `GetKnownMistakesAsync` (tema o total). Si devuelve `null`, la línea se omite, como hoy.

No hay cambios de XAML: el interruptor, las cuentas y la tarjeta «Repasar todas las falladas» ya existen y se alimentan de las mismas propiedades.

## Seguridad
- `GET …/mistakes` sigue devolviendo solo las falladas del usuario autenticado. Los ids de pregunta no son sensibles: el contenido es público para cualquier usuario de la oposición.
- `POST /quizzes/sync` mantiene la autorización por recurso: un test existente de otro usuario → 409 sin revelar nada, y las preguntas tienen que ser de la oposición. Aceptar `Review` no da acceso a nada nuevo: el usuario solo puede crear tests con preguntas de la oposición, igual que con `Random`.
- La copia local está en la SQLite privada de la app, separada por uid. Borrar la cuenta la elimina.
- No hacen falta secretos.

## Criterios de aceptación
- [x] `GET …/mistakes` devuelve los `QuestionIds` de cada tema, con `Count` igual a su número.
- [x] `POST /quizzes/sync` crea un test `Review` sin tema y con tema, y sigue rechazando `MockExam`, `SpacedReview` y `Bookmarks` con 400.
- [x] Sin conexión, la pantalla de temas muestra el total y la cuenta por tema de las falladas conocidas, y el interruptor «Solo preguntas falladas» funciona si antes se cargaron en línea. Sin esa carga previa se ve «El repaso de falladas necesita conexión.».
- [x] Sin conexión se puede hacer un repaso de falladas por tema y de toda la oposición. Al acertar una fallada baja el contador y al fallar otra pregunta sube, sin conexión.
- [x] Al terminar un repaso sin conexión se ve «Quedan N falladas» con la cuenta local.
- [x] Al recuperar la conexión, el repaso se sincroniza como el resto de tests offline y el contador en línea coincide con el local.
- [x] Si se carga una copia del servidor antes de sincronizar, no se pierden las respuestas offline pendientes en el contador.
- [x] Borrar la cuenta borra la copia de falladas; cerrar sesión no.
- [x] Revisión visual de la pantalla de temas sin conexión con el interruptor activo y de un repaso sin conexión, en claro y oscuro, con auditoría de accesibilidad. Build sin warnings (backend y `net10.0-android`).

## Plan de tests
- Unitarios (Mobile.Core, SQLite en fichero temporal como los de `LocalQuizStore`, `FakeTimeProvider` y `Random` con semilla):
  - `KnownMistakeStore`: `ReplaceAsync` sustituye la copia; `GetAsync` devuelve `null` sin snapshot y un diccionario vacío con snapshot de 0; `ApplyAnswerAsync` añade con fallo, quita con acierto y no hace nada sin snapshot; `ReplaceAsync` reaplica las respuestas no sincronizadas en orden y no las sincronizadas; `DeleteUserDataAsync` solo borra las del usuario.
  - Migración del esquema: una BD v1 con datos pasa a v2 sin perderlos.
  - `OfflineQuizService`: `GetKnownMistakesAsync` descarta ids que no están en la caché y agrupa por tema en orden; `CreateReviewAsync` con tema, sin tema, sin snapshot y con pool vacío; `AnswerAsync` actualiza la copia.
  - `TopicsViewModel`: sin conexión con copia → contador e interruptor activos; sin copia → `MistakesNeedConnection`; el repaso offline usa `CreateReviewAsync`; un fallo de red al crear un repaso cae a offline; la copia se guarda al cargar en línea.
  - `QuizViewModel`: una respuesta en línea llama a `RecordAnswerAsync` y su fallo no rompe el test; «Quedan N» sin conexión con la copia local.
- Integración (API, Testcontainers):
  - `GetMistakes`: `QuestionIds` correctos por tema y `Count` coherente.
  - `SyncQuiz`: crea `Review` con y sin tema, cuenta para el progreso y cambia las falladas (un acierto saca la pregunta); `SpacedReview`, `Bookmarks` y `MockExam` → 400.
- Manual: con el emulador en modo avión, cargar falladas en línea, pasar a offline, repasar, ver el contador, volver a tener conexión y comprobar el contador en línea.
