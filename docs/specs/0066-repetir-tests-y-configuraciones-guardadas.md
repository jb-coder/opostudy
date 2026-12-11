# 0066 — Repetir tests y configuraciones guardadas

- **Issue:** #195
- **Milestone:** v0.12.0
- **Estado:** implementada

## Objetivo
Desde el resumen de un test (spec 0058) se puede repasar, pero no repetir. Hay dos formas de ahorrar pasos. La primera es rehacer un test con las mismas preguntas en otro orden. La segunda es guardar con nombre una configuración habitual del test personalizado (spec 0055) y lanzarla con un toque. Las dos funcionan sin conexión.

## Alcance
**Incluye:**
- Modo nuevo `QuizMode.Retake` y endpoint `POST /api/v1/quizzes/{quizId}/retake`.
- Repetir sin conexión con el contenido en caché, y sincronizar los tests `Retake`.
- Botón «Repetir test» en el resumen de `QuizPage`, tanto al terminar un test como al abrirlo desde el historial.
- Configuraciones guardadas (`SavedQuizSetup`) en la pantalla Test personalizado: guardar, lanzar, renombrar y borrar.

**No incluye:**
- Repetir simulacros, exámenes oficiales y supuestos prácticos.
- Guardar en el servidor las configuraciones o sincronizarlas entre dispositivos: viven solo en el móvil (SQLite local), por coste y para que funcionen sin conexión.
- Guardar en el test repetido qué test lo originó: el original no cambia y no hay migración.
- Cambiar el orden de las opciones respecto a lo que ya hace hoy la creación de un test.

## Diseño
### Dominio
- `QuizMode.Retake` va al final del enum. Es un test con las preguntas activas de otro test del usuario, en orden aleatorio, y conserva el `TopicId` del original. `Mode` se guarda como texto (`HasMaxLength(20)`), así que no hay migración.
- Se puede repetir un test de cualquier modo salvo `MockExam`, `OfficialExam` y `PracticalCase`. También un `Retake`, y también un test sin terminar.
- Las respuestas de un `Retake` cuentan como cualquier otra: estadísticas, falladas y repaso espaciado (`scheduleReview: true`).
- Glosario ya actualizado en `docs/adr/0001-stack-y-arquitectura.md` (`Retake`, `SavedQuizSetup`).

### API
| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| POST | `/api/v1/quizzes/{quizId}/retake` | usuario (dueño del test) | sin body → `201 QuizResponse` (`Location` = `/api/v1/quizzes/{id}`) |
| POST | `/api/v1/quizzes/sync` | usuario | acepta `Mode = "Retake"` |

**`RetakeQuiz`** (en `QuizzesEndpoints`, junto a `CreateQuiz`):
- Si el test no existe o es de otro usuario → 404 `DomainErrors.QuizNotFound`, igual que `GetQuiz`.
- Si el modo es `MockExam`, `OfficialExam` o `PracticalCase` → 422 `DomainErrors.QuizRetakeNotAllowed` = `quiz.retake_not_allowed`, «Este test no se puede repetir.».
- Toma los `QuestionId` de las `QuizAnswer` del original cuya pregunta siga activa, con tema y de la misma oposición. Los baraja (`EF.Functions.Random()` u `Random.Shared.Shuffle` en memoria; son pocas) y crea el intento. Para eso reutiliza el código con el que `CreateQuiz` monta el `QuizAttempt` y la respuesta; extráelo a un método privado si hace falta.
- Si no queda ninguna pregunta activa → 422 `DomainErrors.QuizNoQuestionsAvailable`, que ya existe.
- `ExamId` y `TopicId` se copian del original y `Mode = Retake`. El original no se modifica.
- Añade `RetakeQuizAsync(Guid quizId, CancellationToken)` a `IOpoStudyApi`.

**Sync** (`SyncQuiz` y `ValidateSync`): admite `Retake` con `TopicId` opcional. La comprobación de que las preguntas son de la oposición (y del tema, si viene) ya existe. Actualiza el `<param name="Mode">` de `SyncQuizRequest` y el `<summary>` de `QuizResponse`.

### Datos
**Servidor:** sin cambios de esquema.

**SQLite local** (`OfflineDatabase`): `CurrentVersion = 7` y `SchemaV7`:
```sql
CREATE TABLE IF NOT EXISTS saved_quiz_setups (
    id TEXT PRIMARY KEY,
    user_id TEXT NOT NULL,
    exam_id TEXT NOT NULL,
    name TEXT NOT NULL,
    topic_ids TEXT NULL,          -- JSON array of Guid; NULL = whole exam
    filter TEXT NOT NULL,         -- CustomQuizFilterChoice name
    question_count INTEGER NOT NULL,
    created_at TEXT NOT NULL,
    last_used_at TEXT NULL);
CREATE INDEX IF NOT EXISTS ix_saved_quiz_setups_user_exam ON saved_quiz_setups (user_id, exam_id);
```

### App
**Repetir test (`QuizViewModel` + `QuizPage`):**
- En el resumen, un botón secundario «Repetir test» (`RetakeCommand`) sobre «Otro test» e «Inicio». Solo es visible si `CanRetake`: el modo no es `MockExam`, `OfficialExam` ni `PracticalCase` y el test tiene alguna pregunta.
- Si el test se abrió en local (`IsOffline`, porque el servidor puede no conocerlo), se repite directamente sin conexión.
- En otro caso se llama a `api.RetakeQuizAsync(_quizId)`. Si da un error de conectividad (`ConnectivityErrors.IsConnectivityError`), se usa la vía sin conexión y se llama a `OfflineState.ReportConnectivityFailure()`.
- La vía sin conexión es `offlineQuizzes.CreateRetakeAsync(_examId, _topicId, ids de _quiz.Questions)`.
- El test nuevo se abre con `navigation.GoToAsync(Routes.Quiz, { QuizId, QuizTitle = QuizTitles.Retake })`, como `CustomQuizViewModel.OpenQuizAsync`. Si `QuizPage` es la misma ruta, comprueba que la navegación crea una página nueva y no reutiliza el estado del test terminado. Si no la crea, sustituye la página actual (por ejemplo `"../" + Routes.Quiz`).
- Un 422 o una `OfflineQuizException` se muestran en `ErrorMessage` (`ApiErrorMessages.From`). Usa `IsBusy` para que un doble toque no cree dos tests.
- `QuizTitles`: `RetakeMode = "Retake"`, `Retake = "Test repetido"`. `QuizTitles.For` usa ese título para el modo `Retake`, así que aparece igual en el historial, en Inicio y al reanudar.

**Sin conexión (`IOfflineQuizService` / `OfflineQuizService`):**
- `Task<QuizResponse> CreateRetakeAsync(Guid examId, Guid? topicId, IReadOnlyList<Guid> questionIds, CancellationToken)`.
  - Crea un test local `Retake` con las preguntas de `questionIds` que estén en la caché de la oposición, sin duplicados y barajadas. Guarda el `TopicId` recibido y el título `QuizTitles.Retake`.
  - Sin contenido descargado o sin ninguna pregunta en la caché → `OfflineQuizException` «Las preguntas de este test no están en el contenido descargado.».
  - Reutiliza cómo `CreateAsync` guarda un test local (`LocalQuizStore`).
- `QuizSyncService` ya envía `quiz.Mode`, así que no cambia nada más.

**Configuraciones guardadas:**
- **`SavedQuizSetup`** (record en `Mobile.Core/Offline`): `Id`, `ExamId`, `Name`, `IReadOnlyList<Guid>? TopicIds` (`null` = toda la oposición), `CustomQuizFilterChoice Filter`, `QuestionCount`, `CreatedAt`, `LastUsedAt`. Mueve `CustomQuizFilterChoice` a su propio fichero si hace falta referenciarlo desde `Offline`.
- **`ISavedQuizSetupStore` / `SavedQuizSetupStore`** (`Mobile.Core/Offline`, sobre `OfflineDatabase` como `KnownMistakeStore`, siempre del usuario actual con `IAuthService.UserId`; sin sesión no lee nada):
  - `ListAsync(examId)` ordena por `last_used_at` descendente (las nunca usadas al final) y después por nombre.
  - Además: `AddAsync(setup)`, `RenameAsync(id, name)`, `DeleteAsync(id)` y `MarkUsedAsync(id)`. Registra el store en DI.
  - `DeleteUserDataAsync` del servicio offline también borra las configuraciones del usuario.
  - Un `topic_ids` o un `filter` que no se puedan leer descartan esa fila (con log), sin romper la lista.
- **Reglas** (en el store, con `SavedQuizSetupException` y mensaje para el usuario):
  - El nombre se recorta (`Trim`) y tiene de 1 a 40 caracteres.
  - Nombre repetido en la misma oposición, sin distinguir mayúsculas → «Ya tienes una configuración con ese nombre.».
  - Como mucho 20 por oposición → «Puedes guardar hasta 20 configuraciones. Borra alguna para guardar otra.».
- **`CustomQuizViewModel` + `CustomQuizPage`** (skill `maui-ui`):
  - Sección «Configuraciones guardadas» arriba, oculta si no hay ninguna. Cada fila tiene el nombre y un detalle como «3 temas · Solo no vistas · 20 preguntas» («Toda la oposición» si `TopicIds` es `null`), con los mismos textos de filtro que la pantalla.
  - TalkBack lee la fila como una unidad («Nombre. Detalle»). El botón «Más opciones» de cada fila tiene `SemanticProperties.Description` «Más opciones de {nombre}».
  - **Guardar:** botón secundario «Guardar configuración», con el mismo `CanExecute` que «Empezar» (al menos un tema y sin `IsBusy`). Pide el nombre con `IDialogService.PromptAsync` (máximo 40, con placeholder «Ej.: Bloque II sin ver»). Cancelar no hace nada. Si la configuración elige todos los temas, se guarda `TopicIds = null`. Un error de las reglas va a `ErrorMessage`, y al guardar se anuncia «Configuración guardada».
  - **Lanzar (tocar la fila):**
    - Aplica la configuración al formulario: temas, filtro y número de preguntas. Los temas que ya no existen se ignoran; si no queda ninguno → «Los temas de esta configuración ya no existen.».
    - Ejecuta la misma lógica que «Empezar», así que hereda el comportamiento sin conexión. Un filtro que necesita servidor da sin conexión el aviso `NeedsConnectionHint` que ya existe.
    - Si el test se crea, `MarkUsedAsync`.
  - **Más opciones:** `ChooseAsync` con «Renombrar» y «Borrar».
    - Renombrar usa `PromptAsync`, con el nombre actual como valor inicial si el diálogo lo permite (si no, como placeholder).
    - Borrar pide confirmación con `ConfirmAsync` («¿Borrar «{nombre}»?», «Borrar», «Cancelar»).
    - La lista se recarga después de cada cambio.
  - La lista se carga desde el store en `RefreshAsync`, también sin conexión.
- Textos de usuario en una clase `SavedQuizSetupTexts` (o junto a los de la pantalla, si ya hay una clase de textos).

## Seguridad
- `POST /quizzes/{id}/retake` exige usuario, y el test se busca siempre con el `UserId` del token. Un test ajeno da 404 sin revelar que existe. Solo se usan preguntas activas de la oposición del original.
- El ruteo valida `quizId` (`{quizId:guid}`). No hay body.
- Las configuraciones guardadas son locales y van separadas por `user_id`, y se borran con los datos del usuario. Los nombres se acotan a 40 caracteres y se guardan con parámetros SQL, nunca concatenados.
- No hacen falta secretos.

## Criterios de aceptación
- [x] `POST /quizzes/{id}/retake` crea un test `Retake` nuevo, con las mismas preguntas activas del original y el mismo `ExamId` y `TopicId`, y no modifica el original (ni sus respuestas ni `FinishedAt`).
- [x] Repetir un test ajeno o inexistente → 404. Repetir un simulacro, un examen oficial o un supuesto → 422 `quiz.retake_not_allowed`. Si ninguna pregunta sigue activa → 422 `quiz.no_questions_available`.
- [x] La sincronización acepta tests `Retake`, con tema y sin tema.
- [x] «Repetir test» aparece en el resumen al terminar un test y al abrirlo desde el historial, y abre el test nuevo con el título «Test repetido».
- [x] Sin conexión, repetir un test crea un test local con las preguntas en caché, que se sincroniza al volver la conexión.
- [x] Las configuraciones guardadas se pueden guardar, lanzar, renombrar y borrar, con y sin conexión, y respetan los límites de nombre y número.
- [x] Lanzar una configuración crea el mismo test que crearía «Empezar» con esos valores.
- [ ] TalkBack, tema claro, tema oscuro y fuente al 200 % verificados en el resumen y en Test personalizado. (Claro, oscuro, 200 % y auditoría `AuditUiDump` hechos en el emulador; falta TalkBack.)
- [x] Roadmap del ADR y CHANGELOG (`[Unreleased]`) actualizados.

## Plan de tests
- **Integración** (`QuizzesEndpointsTests` o un `QuizRetakeEndpointsTests` nuevo, y `QuizSyncEndpointsTests`):
  - `RetakeQuiz_OwnFinishedQuiz_CreatesRetakeWithSameQuestions`
  - `RetakeQuiz_OwnQuiz_LeavesOriginalUnchanged`
  - `RetakeQuiz_DeactivatedQuestion_IsSkipped`
  - `RetakeQuiz_AllQuestionsDeactivated_Returns422`
  - `RetakeQuiz_OtherUsersQuiz_Returns404`
  - `RetakeQuiz_MockExam_Returns422` (y `PracticalCase`)
  - `SyncQuiz_RetakeMode_IsAccepted`
- **Unitarios** (`OpoStudy.Mobile.Core.Tests`):
  - `OfflineQuizService.CreateRetakeAsync`: usa solo preguntas en caché, sin duplicados, en modo `Retake`, con el `TopicId` recibido; sin preguntas lanza la excepción.
  - `SavedQuizSetupStore`: guarda y lista en orden, renombra, borra, marca como usada, rechaza nombre vacío, largo o repetido y la configuración nº 21, aísla por usuario y oposición, y se borra con `DeleteUserDataAsync`.
  - `QuizViewModel`: `RetakeCommand` online llama a la API y navega; un error de conectividad pasa a la vía sin conexión; un test local va directo a la vía sin conexión; un 422 va a `ErrorMessage`; `CanRetake` es falso en simulacros y supuestos.
  - `CustomQuizViewModel`: guardar con todos los temas guarda `TopicIds = null`; lanzar aplica la configuración, crea el test y marca como usada; temas inexistentes ignorados y, sin ninguno, error; renombrar y borrar (con confirmación cancelada no borra).
  - `QuizTitles.For` con `Retake`.
- **Manual** (emulador, skill `maui-ui`): repetir un test desde el historial y al terminar uno; repetir en modo avión y sincronizar; guardar, lanzar, renombrar y borrar configuraciones en modo avión; capturas en claro, oscuro y 200 %; TalkBack en las filas de configuraciones y en el botón del resumen.

## Decisiones de implementación
- **Navegación al repetir:** primero `..` y después `quiz` (dos llamadas). Con `../quiz` desde una página de test, Shell ve la misma pila de rutas, reutiliza la página y solo le aplica la query nueva: se veía el título «Test repetido» con el resumen anterior.
- **Botones de la tarjeta fija:** «Guardar» va al lado de «Empezar» (TalkBack lo lee como «Guardar configuración»). Con un botón más debajo, la tarjeta ocupaba media pantalla al 200 % y tapaba la lista.
- **Más opciones de una configuración:** `IconButton` con el icono nuevo `MoreOptions` (`more_vert`, `U+E5D4`), añadido a la fuente y al sistema de diseño. El botón de texto «Más» quitaba sitio al nombre al 200 %.
- **Renombrar:** `IDialogService.PromptAsync` gana `initialValue` (opcional), así que el campo empieza con el nombre actual.
- **Unicidad del nombre:** se comprueba en C# con `OrdinalIgnoreCase` dentro de la transacción, porque el `lower()` de SQLite solo cubre ASCII.
