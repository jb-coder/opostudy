# 0063 — Sesión «Estudiar hoy»

- **Issue:** #190
- **Milestone:** v0.11.0
- **Estado:** implementada

## Objetivo
Hoy el repaso espaciado, las falladas y las preguntas nuevas son entradas separadas, y el usuario tiene que decidir qué hacer cada día. Un solo botón en Inicio arma la sesión del día con lo que más rinde (repasos pendientes, después falladas y, por último, preguntas nuevas de los temas más flojos), del tamaño del objetivo diario y con su desglose visible antes de empezar. Funciona sin conexión con la última sesión preparada y el contenido en caché.

## Alcance
**Incluye:**
- Reglas puras de composición en el dominio (`DailySessionPlanner`).
- Modo de test nuevo `QuizMode.DailySession`, aceptado también en la sincronización offline.
- API: vista previa de la sesión (tamaño, desglose e ids) y creación del test.
- App: tarjeta «Estudiar hoy» en Inicio, que **sustituye** a la tarjeta «Repaso de hoy» (spec 0034); copia local de la última sesión preparada para crearla sin conexión.

**No incluye:**
- Preguntas marcadas en la sesión: siguen en su propio repaso.
- Supuestos prácticos, simulacros o exámenes oficiales en la sesión.
- Notificación o recordatorio específico de la sesión (el recordatorio diario de la 0013 no cambia).
- Cambiar el objetivo diario: el sugerido sigue siendo solo una sugerencia (spec 0056).
- Quitar `GET /reviews/due` ni el filtro «Pendientes de repaso» del test personalizado: siguen existiendo.

## Decisiones
- **Prioridad**: repasos espaciados pendientes hoy → falladas → preguntas no vistas de los temas más flojos → refuerzo. Una pregunta solo entra una vez, en la primera categoría en que aparece (una fallada de ayer suele estar también pendiente hoy: cuenta como repaso).
- **Tamaño** `N = min(max(DailyGoal, SuggestedDailyGoal ?? 0), Limits.MaxQuestionsPerQuiz)`. Nunca es menor que el objetivo diario, así que terminar la sesión siempre lo cumple. Si la oposición tiene menos preguntas activas que `N`, la sesión tiene todas.
- **Refuerzo** (decisión del usuario): si no hay bastantes repasos, falladas y no vistas, la sesión se completa con preguntas ya vistas de los temas más flojos, que salen en el desglose como «de refuerzo».
- **Orden dentro del test** (decisión del usuario): por prioridad, no barajado. Repasos de más atrasado a menos (y al azar dentro del mismo `DueOn`), después falladas al azar, después nuevas y por último refuerzo. Si se deja a medias, ya se ha hecho lo que más rinde.
- **Temas más flojos** = temas activos con preguntas disponibles ordenados por `ReadinessPercent` ascendente, luego `CoveragePercent` ascendente y luego `Number` (los mismos datos que el plan de estudio de la 0056). Las nuevas y el refuerzo se reparten **por turnos entre los 3 primeros temas de esa lista que aún tienen candidatas**; cuando uno se agota, entra el siguiente de la lista (decisión del usuario). Dentro de cada tema, al azar.
- **Cuenta como cualquier test**: objetivo diario, racha, XP, repaso espaciado y falladas se actualizan por el `ProgressRecorder` de siempre. Sin XP extra.
- **Sin conexión**, la app no reconstruye la lógica: guarda la última sesión que le preparó el servidor (los ids por categoría) y, sin conexión, crea el test con las preguntas de esa copia que aún no se han respondido, completando hasta `N` con refuerzo de la caché de contenido. Ver *App → Offline*.

## Diseño
### Glosario
Ya actualizado en `docs/adr/0001-stack-y-arquitectura.md`: `DailySession`, `DailySessionSource` (`Due`, `Mistake`, `Unseen`, `Practice`) y `Practice` (refuerzo).

### Dominio
Carpeta nueva `src/OpoStudy.Domain/DailySessions/`:

**`DailySessionSource`** (enum): `Due`, `Mistake`, `Unseen`, `Practice` (en ese orden, que es la prioridad).

**`DailySessionPlanner`** (clase `static`, funciones puras, con tests unitarios):
- `const int FocusTopics = 3`.
- `int Size(int dailyGoal, int? suggestedDailyGoal)` = `min(max(dailyGoal, suggestedDailyGoal ?? 0), Limits.MaxQuestionsPerQuiz)`.
- `DailySessionPlan Compose(int size, DailySessionCandidates candidates, Random random)`:
  - `DailySessionCandidates(IReadOnlyList<DueCandidate> Due, IReadOnlyList<Guid> Mistakes, IReadOnlyList<TopicCandidates> Unseen, IReadOnlyList<TopicCandidates> Practice)`; `DueCandidate(Guid QuestionId, DateOnly DueOn)`; `TopicCandidates(Guid TopicId, IReadOnlyList<Guid> QuestionIds)`, con las listas de temas **ya ordenadas** de más flojo a menos.
  - Llena por prioridad hasta `size`, saltando ids ya elegidos: `Due` ordenadas por `DueOn` y al azar dentro del mismo día; `Mistakes` barajadas; `Unseen` y `Practice` por turnos entre los `FocusTopics` primeros temas con candidatas pendientes (preguntas barajadas dentro de cada tema), entrando el siguiente tema cuando uno se agota.
  - `size <= 0` → plan vacío. `candidates` y `random` no nulos (`ArgumentNullException.ThrowIfNull`).
- `DailySessionPlan(IReadOnlyList<DailySessionItem> Items)` con `DailySessionItem(Guid QuestionId, DailySessionSource Source)` y helpers `Count(DailySessionSource)`. El orden de `Items` es el orden del test.

**`QuizMode.DailySession`** (al final del enum; se guarda como texto, cabe en 20; sin migración): en `QuizAttempt.Create` se comporta como `Custom` (tema opcional; siempre `null`). Revisa los `switch` sobre `QuizMode` (títulos, historial, estadísticas, validaciones) para que el modo nuevo se trate como `Custom`.

### API
Feature nueva `src/OpoStudy.Api/Features/DailySessions/DailySessionsEndpoints.cs` (`MapDailySessionsEndpoints`, tag `DailySessions`, skill `new-endpoint`), registrada en `Program.cs`. DTOs en `src/OpoStudy.Contracts/DailySessions/`.

| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| GET | `/api/v1/me/exams/{examId}/daily-session` | usuario | → `200 DailySessionResponse` |
| POST | `/api/v1/me/exams/{examId}/daily-session` | usuario | — → `201 QuizResponse` · `422 daily_session.no_questions` |
| POST | `/api/v1/quizzes/sync` | usuario | acepta `Mode = "DailySession"` (sin tema) |

En las dos primeras: oposición inexistente o inactiva → 404 `DomainErrors.ExamNotFound`. «Hoy» = `user.TodayAt(timeProvider.GetUtcNow())`.

**Composición** (clase `DailySessionQueries` en la feature, compartida por GET y POST):
1. `SuggestedDailyGoal` como en `GET study-plan` (fecha del examen del usuario y preguntas pendientes) y `size = DailySessionPlanner.Size(user.DailyGoal, suggested)`.
2. Candidatas, todas de preguntas activas con tema activo de la oposición y del usuario actual:
   - `Due`: programaciones con `DueOn <= hoy` (como `DueOnly` en `POST /quizzes`).
   - `Mistakes`: `MistakeQueries.PendingMistakes`.
   - Orden de temas: preparación por tema de `StudyPlanQueries` (reutilízala; no dupliques las agregaciones), ordenada como en *Decisiones*.
   - `Unseen`: preguntas no vistas (`AnsweredQuestionQueries`) agrupadas por tema en ese orden.
   - `Practice`: solo si `Due + Mistakes + Unseen` no llega a `size`; preguntas vistas de esos temas, agrupadas igual.
3. `DailySessionPlanner.Compose(size, candidates, Random.Shared)`.

Sin cargar respuestas en memoria: consultas de ids agregadas. Como orientación, la oposición tiene unas 1 500 preguntas, así que cargar ids de preguntas por tema es aceptable.

**`GET`** → 
```csharp
public sealed record DailySessionResponse(
    Guid ExamId,
    DateOnly Today,
    int Size,                    // N
    int QuestionCount,           // preguntas del plan (≤ Size; 0 si no hay preguntas activas)
    int DueCount,
    int MistakeCount,
    int UnseenCount,
    int PracticeCount,
    int DailyGoal,
    int AnsweredToday,
    bool GoalMetToday,
    IReadOnlyList<DailySessionItemResponse> Items);  // en el orden del test, para la copia offline

public sealed record DailySessionItemResponse(Guid QuestionId, Guid TopicId, string Source);  // nombre del enum
```
`AnsweredToday` y `GoalMetToday` como en `StreakResponse` (actividad diaria de hoy).

**`POST`**: vuelve a componer (no reutiliza la vista previa: el estado es el mismo y las cuentas coinciden) y crea un `QuizAttempt` `DailySession` con `TopicId = null` y las preguntas en el orden del plan, igual que `POST /quizzes` crea los demás (reutiliza el código de creación y la respuesta `QuizResponse`; la `Location` apunta a `/api/v1/quizzes/{id}` como allí). Plan vacío → 422 `DomainErrors.DailySessionNoQuestions` = `daily_session.no_questions`, «No hay preguntas disponibles para estudiar hoy.».

**Sync** (`SyncQuiz`/`ValidateSync`): `DailySession` válido sin tema (con tema → el 400 de `mode`/`topicId` que corresponda). Actualiza el mensaje de modo no válido y el `<param name="Mode">` de `SyncQuizRequest`. El servidor no comprueba la composición: basta con que las preguntas sean de la oposición, como en `Custom`.

Registra los DTOs en `ApiJsonContext` de la app y añade a `IOpoStudyApi` (Refit) `GetDailySessionAsync(Guid examId)` y `CreateDailySessionAsync(Guid examId)`.

### Datos
Servidor: sin cambios de esquema.

App (SQLite, `OfflineDatabase`): `CurrentVersion = 4`. La migración v3 → v4 solo crea las tablas nuevas:
```sql
CREATE TABLE IF NOT EXISTS daily_session_snapshots (
    user_id TEXT NOT NULL,
    exam_id TEXT NOT NULL,
    size INTEGER NOT NULL,
    fetched_at TEXT NOT NULL,
    PRIMARY KEY (user_id, exam_id));
CREATE TABLE IF NOT EXISTS daily_session_items (
    user_id TEXT NOT NULL,
    exam_id TEXT NOT NULL,
    position INTEGER NOT NULL,
    question_id TEXT NOT NULL,
    topic_id TEXT NOT NULL,
    source TEXT NOT NULL,
    PRIMARY KEY (user_id, exam_id, question_id));
```

### App
Skill `maui-ui` (claro, oscuro, 200 %, auditoría y TalkBack).

**Inicio** (`HomeViewModel` + `HomePage`):
- La tarjeta «Repaso de hoy» (`DueReviewCard`, `GetDueReviewsAsync` en Inicio) **se elimina**, con sus tests. `QuizTitles` conserva `"SpacedReview"` → «Repaso de hoy» (historial y «Test a medias»).
- Tarjeta nueva «Estudiar hoy», la primera tras la cabecera (antes de «Test a medias» y del objetivo diario): es la acción principal de Inicio. Se carga con `GetDailySessionAsync` de la oposición seleccionada (`ISelectedExamStore`), en el mismo refresco que el resto y también en `OnAppearingAsync` (cambia al volver de un test). Versionada como las demás cargas.
- Textos en `DailySessionTexts` (`Mobile.Core`, con tests), como `StudyPlanTexts`:
  - Título «Estudiar hoy». Línea principal «{QuestionCount} preguntas» («1 pregunta»).
  - Desglose con las categorías > 0, separadas por « · »: «12 repasos» / «1 repaso», «5 falladas» / «1 fallada», «8 nuevas» / «1 nueva», «3 de refuerzo». Para TalkBack, la tarjeta expone una descripción en frase: «Estudiar hoy: 28 preguntas. 12 repasos, 5 falladas, 8 nuevas y 3 de refuerzo.».
  - Con `GoalMetToday`: línea extra «Objetivo de hoy cumplido. Puedes hacer otra sesión.».
  - Botón «Empezar». Con `QuestionCount == 0` la tarjeta no aparece.
- «Empezar»: `CreateDailySessionAsync` y navega a `Routes.Quiz` con `QuizId` y `QuizTitle` = «Estudiar hoy» (`QuizTitles.DailySession`; `QuizTitles` gana `"DailySession"` → «Estudiar hoy»). Botón deshabilitado mientras crea. Error → `ErrorMessage` de la tarjeta con `ApiErrorMessages.From`; un 422 además recarga la tarjeta. Si falla por conectividad, cae al camino offline (como `TopicsViewModel` con los repasos).
- Con éxito en línea, la vista previa se guarda como copia local (`SaveDailySessionAsync`); un fallo al guardar se registra en el log y no se propaga.

**Offline** (`IOfflineQuizService` / `OfflineQuizService`, store nuevo `DailySessionStore` en `Mobile.Core/Offline/` sobre `OfflineDatabase`, como `KnownMistakeStore`):
- `SaveDailySessionAsync(Guid examId, DailySessionResponse response)`: sustituye la copia (snapshot + items) en una transacción.
- `RecordAnswerAsync` (ya lo llaman la respuesta offline y `QuizViewModel` tras una respuesta en línea) borra además la pregunta de `daily_session_items` de ese usuario y oposición: lo ya respondido no se repite.
- `GetDailySessionAsync(Guid examId)` → `DailySessionResponse?`: `null` sin snapshot o sin contenido descargado. Con snapshot: los items restantes que están en la caché de contenido, en su orden, más refuerzo hasta `size` con preguntas de la caché que no están en la copia, por turnos entre los temas de los items de la copia en su orden de aparición (y si no basta, el resto de temas por `Number`), al azar dentro de cada tema (`_random`). Cuentas por categoría recalculadas. `Today` = hoy del dispositivo; `DailyGoal`, `AnsweredToday` y `GoalMetToday` = los del snapshot (no hay racha offline fiable).
- `CreateDailySessionAsync(Guid examId)` → `QuizResponse` local con `Guid.CreateVersion7()` y modo `"DailySession"`, con las preguntas de `GetDailySessionAsync` en su orden. Sin contenido → `OfflineQuizException(NoContentDownloaded)`. Sin snapshot → nueva `OfflineQuizException(DailySessionNeedsConnection)` «Para estudiar hoy sin conexión, abre antes Inicio con conexión.». Sin preguntas → `NoQuestionsAvailable`.
- `DeleteUserDataAsync` borra también la copia. Cerrar sesión no.
- `QuizSyncService` ya envía `quiz.Mode`: con el servidor aceptando `DailySession` no cambia nada más.
- Inicio sin conexión (o si falla la carga por conectividad): la tarjeta se alimenta de `GetDailySessionAsync` offline; con `null`, no aparece. «Empezar» usa `CreateDailySessionAsync` offline.

## Seguridad
- El usuario sale siempre del token; la composición solo lee programaciones, falladas, respuestas y fecha del examen del usuario actual. `examId` es la única entrada y se valida contra las oposiciones activas (404 sin revelar nada).
- La vista previa no incluye la respuesta correcta: solo ids, tema y categoría.
- La sincronización mantiene sus validaciones (preguntas de la oposición, test existente de otro usuario → 409).
- La copia local está en la SQLite privada de la app, separada por uid; borrar la cuenta la elimina.
- No hacen falta secretos.

## Criterios de aceptación
- [x] `DailySessionPlanner` compone por prioridad (repasos más atrasados → falladas → nuevas de los 3 temas más flojos por turnos → refuerzo), sin repetir preguntas y sin pasar de `size`; `Size` respeta el objetivo diario, el sugerido y el máximo por test.
- [x] `GET daily-session` devuelve el tamaño, el desglose y los items de la sesión del usuario actual; con fecha de examen y un sugerido mayor que el objetivo, el tamaño es el sugerido.
- [x] Si no hay repasos ni falladas, la sesión se completa con preguntas nuevas de los temas más flojos; si todo está visto, con refuerzo.
- [x] `POST daily-session` crea un test `DailySession` con las preguntas en el orden del plan; terminarlo cumple el objetivo diario y actualiza racha, XP, repaso espaciado y falladas como cualquier test.
- [x] Oposición inexistente → 404; sin preguntas → 422 `daily_session.no_questions`. Los datos de otro usuario no influyen en la sesión.
- [x] La sincronización acepta tests `DailySession` sin tema.
- [x] Inicio muestra «Estudiar hoy» con el número de preguntas y su desglose, y ya no muestra «Repaso de hoy».
- [x] Sin conexión, la sesión se arma con la última copia y el contenido en caché, sin repetir lo ya respondido, y se sincroniza al volver la conexión.
- [x] TalkBack, tema claro y oscuro y fuente al 200 % verificados (claro, oscuro, 200 % y auditoría en el emulador; TalkBack verificado por el usuario).
- [x] Glosario, roadmap (README y ADR) y CHANGELOG actualizados.

## Plan de tests
- Unitarios Domain (`DailySessionPlannerTests`, `Random` con semilla): `Size` (objetivo, sugerido mayor, sugerido menor, `null`, tope 100); prioridad completa; duplicado due+fallada cuenta como `Due`; orden por `DueOn`; reparto por turnos entre 3 temas y entrada del cuarto cuando uno se agota; refuerzo solo cuando falta; menos candidatas que `size`; `size` 0. `QuizAttempt.Create` con `DailySession`.
- Integración (`DailySessionsEndpointsTests`, `FakeTimeProvider`): usuario nuevo (todo nuevas, de los temas más flojos); con pendientes y falladas (prioridad y cuentas); con fecha de examen (tamaño sugerido); todo visto (refuerzo); 404; 422 con oposición sin preguntas activas; aislamiento entre usuarios; `POST` crea el test en orden y responder `N` preguntas cumple el objetivo; sync de `DailySession` sin tema (y con tema → 400).
- Unitarios Mobile.Core: `DailySessionTextsTests` (singular/plural, categorías a 0 omitidas, frase de TalkBack, objetivo cumplido); `HomeViewModelTests` (tarjeta con desglose, oculta con 0 preguntas o si falla la carga, «Empezar» crea y navega, 422 recarga, fallo de red cae a offline, ya no carga `GetDueReviewsAsync`); `DailySessionStore`/`OfflineQuizService` (guardar y sustituir copia, responder quita el item, refuerzo hasta `size`, sin snapshot → excepción, sin contenido → excepción, `DeleteUserDataAsync`); migración SQLite v3 → v4 sin perder datos; serialización de los DTOs en `ApiJsonContext`.
- Manual (AppHost + emulador): tarjeta en claro, oscuro y 200 %, auditoría y TalkBack; hacer la sesión y ver el objetivo cumplido; abrir Inicio con conexión, pasar a modo avión, hacer la sesión y sincronizar al volver.

## Decisiones de implementación
- La sincronización rechaza un test `DailySession` con tema con el 400 de `mode` y el mensaje de modo no válido; `QuizAttempt.Create` no lo rechaza (se comporta como `Custom`).
- La categoría de cada pregunta la decide `Compose`, no la consulta: una pregunta pendiente y fallada a la vez cuenta como `Due`.
- Las candidatas de refuerzo solo se consultan si repasos, falladas y nuevas no llegan al tamaño.
- El orden de los temas sale de `StudyPlanQueries.GetAsync`, que ya excluye los temas sin preguntas activas.
- `GET` y `POST` componen con `Random.Shared`: el orden dentro de una categoría puede cambiar entre la vista previa y el test creado, pero las cuentas coinciden.
- Sin conexión, `DailyGoal`, `AnsweredToday` y `GoalMetToday` valen 0, 0 y `false` (la copia no los guarda): la línea de objetivo cumplido no se muestra sin conexión.
- Con `OfflineState.IsOffline`, la tarjeta y «Empezar» van directamente a la copia local; si una carga en línea falla por conectividad, también. Cualquier 422 al crear recarga la tarjeta.
- El refuerzo sin conexión puede incluir preguntas respondidas hoy: al responder salen de la copia y pasan a ser candidatas de refuerzo.
- Para TalkBack, el título, la cuenta, el desglose y la línea de objetivo van en un solo bloque con una `SemanticProperties.Description`; el botón va aparte y siempre visible.
- Revisión en el emulador (AppHost local): tarjeta en claro, oscuro y 200 % sin cortes, `AuditUiDump` sin hallazgos; «Empezar» abre «Estudiar hoy» en línea y en modo avión, y el test hecho sin conexión se sincroniza con sus respuestas al volver la conexión.
- Para decidir si hace falta refuerzo se cuentan las preguntas distintas: una pendiente que además es fallada cuenta una vez (revisión del PR #216).
- Limitaciones aceptadas (revisión del PR #216): la copia offline no caduca (una copia de hace días sigue sirviendo sus repasos, que siguen siendo útiles; se renueva cada vez que Inicio carga con conexión), y si el `POST` llega al servidor pero la respuesta se pierde, la app crea la sesión sin conexión y queda en el servidor un test sin empezar.
