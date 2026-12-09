# 0055 — Tests personalizados: varios temas y solo preguntas no vistas

- **Issue:** #171
- **Milestone:** v0.9.0
- **Estado:** implementada

## Objetivo
Hoy un test se crea para un tema o para toda la oposición (`CreateQuizRequest` admite un solo `TopicId`). Para preparar el examen hace falta combinar temas (o un bloque entero) y centrarse en lo que aún no se ha visto. Se añade una pantalla de configuración del test que elige temas, filtro y número de preguntas, y que funciona sin conexión con el contenido en caché.

## Alcance
**Incluye:**
- `CreateQuizRequest` acepta varios temas (`TopicIds`) y el filtro nuevo `UnseenOnly`.
- Modo nuevo `QuizMode.Custom`.
- Endpoint con las preguntas ya respondidas de una oposición, para el filtro offline.
- Pantalla «Test personalizado» en la app (temas agrupados por bloque, filtro y número de preguntas), con versión offline.
- Sincronización de los tests `Custom` hechos sin conexión.

**No incluye:**
- Guardar en el intento la lista de temas elegidos: un test de varios temas tiene `TopicId = null`.
- Combinar entre sí los filtros (por ejemplo, falladas + marcadas): siguen siendo excluyentes.
- Repaso espaciado y marcadas sin conexión: siguen necesitando el servidor, como hoy.
- Cambios en la pantalla de temas, salvo el acceso a la pantalla nueva.

## Diseño
### Dominio
- `QuizMode.Custom` (al final del enum; se guarda como texto, así que no hace falta migración): test de varios temas o con solo preguntas no vistas. Su `TopicId` es opcional.
- **Pregunta vista** (respondida): pregunta activa con tema con al menos un `QuizAnswer` del usuario con `IsCorrect != null`, en cualquier test (simulacros incluidos). Una pregunta en blanco de un simulacro no cuenta como vista.
- Glosario ya actualizado en `docs/adr/0001-stack-y-arquitectura.md` (`Section`, `Custom`, `AnsweredQuestion`, `UnseenQuestion`).

### API
| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| POST | `/api/v1/quizzes` | usuario | `CreateQuizRequest` (ampliado) → `201 QuizResponse` |
| GET | `/api/v1/exams/{examId}/answered-questions` | usuario | → `200 AnsweredQuestionsResponse` |
| POST | `/api/v1/quizzes/sync` | usuario | acepta `Mode = "Custom"` |

**`CreateQuizRequest`** (`src/OpoStudy.Contracts/Quizzes/CreateQuizRequest.cs`): se añaden al final, con valor por defecto para no romper la app instalada, `IReadOnlyList<Guid>? TopicIds = null` y `bool UnseenOnly = false`. Actualiza el `<summary>`.

Validación (400, `ValidationProblem`):
- `TopicId` y `TopicIds` (no vacío) a la vez → `topicIds`: «Elige un tema o varios, no los dos.»
- `TopicIds` con `Guid.Empty` o con más de `Limits.MaxTopicsPerQuiz` (nuevo, 200) elementos → `topicIds`. Los duplicados se ignoran (`Distinct`). Una lista vacía equivale a `null`.
- Más de un filtro de `MistakesOnly`, `DueOnly`, `BookmarkedOnly` y `UnseenOnly` → «Elige solo un tipo de repaso.» bajo la clave del último flag. Sustituye las dos comprobaciones actuales por una que cuente los flags; mantén las claves existentes (`dueOnly`, `bookmarkedOnly`) en los casos que ya cubren los tests actuales y usa `unseenOnly` cuando intervenga `UnseenOnly`.

Reglas:
- **Ámbito**: `TopicId` → ese tema; `TopicIds` → esos temas; ninguno → toda la oposición. Cualquier tema que no sea de la oposición → 404 `DomainErrors.TopicNotFound` (comprobación con un solo `CountAsync` sobre los ids distintos).
- **Modo**: `MistakesOnly` → `Review`; `DueOnly` → `SpacedReview`; `BookmarkedOnly` → `Bookmarks`; `UnseenOnly` → `Custom`. Sin filtro: un único tema → `ByTopic`; toda la oposición → `Random`; varios temas → `Custom`.
- **`TopicId` del intento**: el tema si el ámbito tiene exactamente uno; si no, `null`. Así `TopicIds = [x]` sin filtro se comporta igual que `TopicId = x`.
- **No vistas**: preguntas activas del ámbito sin respuesta del usuario (`IsCorrect != null`). En orden aleatorio, como `Random`. Sin preguntas → 422 `DomainErrors.QuizNoUnseenQuestions` = `quiz.no_unseen_questions`, «Ya has respondido todas las preguntas de los temas elegidos.»
- Las ramas de falladas, repaso espaciado y marcadas filtran por el ámbito en lugar de por `request.TopicId`. Refactor sugerido: calcular una vez `IQueryable<Question> scoped` (activas, con tema del ámbito) y reutilizarla en todas las ramas.
- Pon la consulta de preguntas vistas en una clase `AnsweredQuestionQueries` junto a `MistakeQueries` (`Features/Quizzes/`) para usarla en el `POST` y en el `GET` nuevo.

**`GET /exams/{examId}/answered-questions`** (en `ExamsEndpoints`, como `GetMistakes`): `AnsweredQuestionsResponse(IReadOnlyList<Guid> QuestionIds)` en `src/OpoStudy.Contracts/Quizzes/` con los ids de las preguntas vistas por el usuario actual en esa oposición. Oposición inexistente o inactiva → 404 `ExamNotFound`. Registra el DTO en `ApiJsonContext` de la app.

**Sync** (`SyncQuiz` y `ValidateSync`): admite `Custom` con `TopicId` opcional. La comprobación de que las preguntas son de la oposición (y del tema si viene) ya existe. Actualiza el `<param name="Mode">` de `SyncQuizRequest`.

### Datos
Sin cambios de esquema: `Mode` se guarda como texto (`HasMaxLength(20)`) y el intento no guarda la lista de temas.

### App
**Acceso:** en la pantalla de temas, una tarjeta o botón «Test personalizado» bajo la tarjeta del test aleatorio. Navega a `Routes.CustomQuiz` con `ExamId` y `ExamName`.

**`CustomQuizViewModel`** (`Mobile.Core/ViewModels`, hereda de `OfflineAwareViewModel` como `TopicsViewModel`) + `CustomQuizPage` (usa la skill `maui-ui`):
- Carga los temas como `TopicsViewModel` (API o, sin conexión, la copia offline) y los agrupa por `Section` en el orden de `Number`. Los temas sin bloque van al final, en el grupo «Otros temas».
- Cada grupo tiene una casilla «Todo el bloque» que marca o desmarca todos sus temas y refleja si están todos marcados. Arriba, «Todos» y «Ninguno».
- Filtro de elección única: Todas · Solo no vistas · Solo falladas · Pendientes de repaso · Marcadas. Sin conexión, «Pendientes de repaso» y «Marcadas» se desactivan con el aviso de que necesitan conexión.
- Número de preguntas: 10, 20, 30 o 50.
- Resumen: «N temas elegidos». Con el filtro «Todas», también «M preguntas disponibles» (suma de `QuestionCount` de los temas elegidos).
- «Empezar» se habilita con al menos un tema elegido y sin `IsBusy`. Si están todos los temas elegidos, envía `TopicIds = null` (toda la oposición).
- Título del test: `QuizTitles.Custom` = «Test personalizado». En `QuizTitles`, el modo `Custom` usa ese título (lista de tests y reanudar).
- Errores 422 (`quiz.no_unseen_questions`, `quiz.no_mistakes`…) en `ErrorMessage` con `ApiErrorMessages.From`.
- Con conexión, al cargar la pantalla descarga `answered-questions` y lo guarda como copia local (fallo silencioso con log, como la copia de falladas).

**Offline** (`IOfflineQuizService` / `OfflineQuizService`):
- `CreateCustomAsync(Guid examId, IReadOnlyCollection<Guid>? topicIds, int questionCount, CustomQuizFilter filter, CancellationToken)`, con `CustomQuizFilter { All, Unseen, Mistakes }`. `null` = toda la oposición. Reutiliza la lógica de `CreateAsync`/`CreateReviewAsync`. Modo local: `Review` con `Mistakes`; con `All` y un tema, `ByTopic`; con `All` y toda la oposición, `Random`; en el resto, `Custom`. `TopicId` solo si hay un tema.
- `SaveAnsweredAsync(Guid examId, AnsweredQuestionsResponse response, CancellationToken)`: guarda la copia de preguntas vistas, con el mismo patrón y almacenamiento que la copia de falladas (`KnownMistakeStore`). Esquema SQLite local v3: tablas `known_answered_snapshots` y `known_answered` (la copia local, no la BD del servidor), gestionadas por `KnownMistakeStore`. `DeleteUserDataAsync` también la borra.
- Vistas sin conexión = copia del servidor ∪ preguntas respondidas en los tests locales del usuario ∪ respuestas online registradas con `RecordAnswerAsync` (añádelas también a la copia). Sin copia → `OfflineQuizException` «Para elegir solo preguntas no vistas sin conexión, abre antes esta pantalla con conexión.» Sin preguntas → «Ya has respondido todas las preguntas de los temas elegidos.»
- `QuizSyncService` ya envía `quiz.Mode`: con el servidor aceptando `Custom` no cambia nada más.

## Seguridad
- Todas las rutas exigen usuario; el id sale siempre del token. Las preguntas vistas son siempre del usuario actual, nunca de otro.
- `TopicIds` acotado a 200 y validado contra la oposición: un tema ajeno da 404 sin revelar nada.
- No hacen falta secretos.

## Criterios de aceptación
- [ ] `POST /quizzes` con `TopicIds` de 2 temas crea un test `Custom` con `TopicId = null` y solo preguntas de esos temas, con el número de preguntas pedido.
- [ ] `TopicIds = [x]` sin filtro equivale a `TopicId = x` (`ByTopic`, `TopicId = x`).
- [ ] `UnseenOnly` excluye cualquier pregunta que el usuario ya haya respondido en cualquier test, y no excluye las que solo ha respondido otro usuario.
- [ ] `UnseenOnly` con todo respondido → 422 `quiz.no_unseen_questions`.
- [ ] Dos filtros a la vez → 400. `TopicId` + `TopicIds` → 400. Un tema de otra oposición → 404.
- [ ] `TopicIds` combinado con `MistakesOnly`, `DueOnly` o `BookmarkedOnly` limita al ámbito y conserva el modo de cada filtro.
- [ ] `GET /exams/{id}/answered-questions` devuelve solo las preguntas vistas del usuario en esa oposición; 404 si la oposición no existe.
- [ ] La sincronización acepta tests `Custom`.
- [ ] Los tests existentes de un tema, aleatorio, falladas, repaso espaciado y marcadas pasan sin cambios.
- [ ] La pantalla permite elegir temas sueltos o un bloque entero, filtro y número de preguntas, y crea el test con y sin conexión.

## Plan de tests
- Unitarios (`OpoStudy.Mobile.Core.Tests`):
  - `CustomQuizViewModelTests`: marcar un bloque elige todos sus temas y desmarcar uno desmarca el bloque; sin temas elegidos no se puede empezar; con todos elegidos envía `TopicIds = null`; con algunos envía sus ids y el filtro; sin conexión crea el test con `CreateCustomAsync` y desactiva repaso espaciado y marcadas; un 422 se muestra en `ErrorMessage`.
  - `OfflineQuizService`: `Unseen` excluye la copia del servidor y lo respondido en local; sin copia lanza la excepción; el modo y el `TopicId` según el número de temas; `All` con varios temas solo usa preguntas de esos temas.
- Integración (`QuizzesEndpointsTests`, `QuizSyncEndpointsTests` y un `AnsweredQuestions…Tests` nuevo o dentro de los de exámenes): un caso por criterio de aceptación de la API.
- Manual: en el emulador, crear un test de un bloque con «Solo no vistas»; repetirlo en modo avión tras haber abierto la pantalla con conexión; sincronizar al volver la conexión.
