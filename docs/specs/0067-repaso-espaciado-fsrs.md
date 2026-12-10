# 0067 — Repaso espaciado con FSRS

- **Issue:** #197
- **Milestone:** v0.12.0
- **Estado:** implementada

## Objetivo
Sustituir las cajas de Leitner de la spec 0034 por FSRS, el algoritmo actual de Anki: cada pregunta guarda su estabilidad y su dificultad, y la próxima fecha se calcula para que la probabilidad de recordarla sea la retención objetivo del usuario (90 % por defecto, configurable en Ajustes). Se consigue la misma retención con menos repasos. Para el usuario no cambia nada más: «Repaso de hoy», «Estudiar hoy» y el modo sin conexión funcionan igual que ahora.

## Decisiones
- **Implementación propia en Domain**, sin paquete: son unas pocas fórmulas puras y Domain no tiene dependencias. Se sigue **FSRS-6** tal como lo implementa la referencia [py-fsrs](https://github.com/open-spaced-repetition/py-fsrs) (licencia MIT) con los **21 parámetros por defecto**, sin pasos de aprendizaje (`learning_steps=()`, `relearning_steps=()`) y **sin fuzz** (intervalos deterministas y testeables). No se optimizan los parámetros por usuario.
- **Valoración (`ReviewRating`) a partir de la respuesta**, porque la app no pide «Otra vez / Difícil / Bien / Fácil»:
  - Fallo → `Again`.
  - Acierto con confianza `Unsure` («Dudo») → `Hard`.
  - Acierto sin confianza o con `Sure` → `Good`.
  - `Easy` no se usa todavía (queda para el modo tarjeta, #196).
- **Granularidad en días** (en la zona horaria del usuario), como hasta ahora: los días transcurridos son `día de la respuesta − LastReviewedOn` (mínimo 0). Con 0 días se usa la fórmula de estabilidad a corto plazo de FSRS-6, como la referencia.
- **Desaparece la regla «acierto antes de su fecha no cambia nada»**: FSRS ya trata los repasos adelantados (con la retrievabilidad alta, la estabilidad apenas sube). Se mantiene la regla de la respuesta más antigua que `LastAnsweredAt` (sincronización tardía): no cambia nada.
- **Intervalo**: `round(S / FACTOR · (r^(1/DECAY) − 1))` con redondeo al par (`MidpointRounding.ToEven`, igual que `round` de Python), acotado a `[1, 365]` días. El tope de 365 (la referencia usa 36500) es porque una oposición no dura décadas.
- **Retención objetivo por usuario**, en porcentaje entero (`DesiredRetentionPercent`, 90 por defecto; el servidor acepta 70–97; la app ofrece 80, 85, 90 y 95). Cambiarla **solo afecta a las respuestas siguientes**: no se reprograman las fechas ya calculadas.
- **Migración sin perder repasos**: se conservan todas las filas y su `DueOn`. La estabilidad inicial es el intervalo de su caja (`2^Box` días): con retención 0,9 FSRS da un intervalo igual a la estabilidad, así que la programación sigue siendo coherente. Ver *Datos*.

## Alcance
**Incluye:**
- Dominio: `Fsrs` (fórmulas y parámetros), `ReviewRating` y `ReviewSchedule` reescrita con estabilidad y dificultad; `User.DesiredRetentionPercent`.
- Datos: columnas nuevas en `review_schedules` y `users`, relleno desde las cajas y borrado de `box`.
- API: `ProgressRecorder` con la confianza; `PUT /me/desired-retention`; `UserProfileResponse` con la retención.
- App: fila «Retención objetivo» en Ajustes.
- Docs: glosario, CHANGELOG, roadmap del README y nota en la spec 0034.

**No incluye:**
- Optimizar los parámetros FSRS con el historial del usuario.
- Reprogramar las fechas existentes al cambiar la retención.
- Valoración manual de cuatro botones, `Easy` o tiempo de respuesta como señal (quedan para #196).
- Cambios en `GET /reviews/due`, `CreateQuizRequest.DueOnly`, `DailySessionQueries` ni la tarjeta «Repaso de hoy»: solo leen `DueOn`, que sigue existiendo.
- Estadísticas de estabilidad, dificultad o retención.

## Diseño
### Glosario
En `docs/adr/0001-stack-y-arquitectura.md`, sustituye «Caja (de Leitner) → `Box`» por: Estabilidad → `Stability`; Dificultad (de una pregunta) → `Difficulty`; Retención objetivo → `DesiredRetention`; Valoración del repaso → `ReviewRating` (`Again`, `Hard`, `Good`, `Easy`); Retrievabilidad → `Retrievability`.

### Dominio
**`Quizzes/ReviewRating`** (enum): `Again = 1`, `Hard = 2`, `Good = 3`, `Easy = 4` (los valores numéricos entran en las fórmulas).
- `static ReviewRating ReviewRatings.From(bool isCorrect, AnswerConfidence? confidence)` con la tabla de *Decisiones*.

**`Quizzes/Fsrs`** (clase estática pura, comentario XML que cite FSRS-6 y py-fsrs, MIT):
- `Parameters`: los 21 pesos por defecto de FSRS-6 copiados de la versión de py-fsrs que se use para los tests (anota la versión en el comentario). `Decay = −w20`, `Factor = 0.9^(1/Decay) − 1`.
- `const int MaxIntervalDays = 365`; `const double MinStability = 0.001`; dificultad acotada a `[1, 10]`.
- `InitialStability(rating) = w[rating−1]`; `InitialDifficulty(rating) = w4 − e^(w5·(rating−1)) + 1` (acotada).
- `Retrievability(elapsedDays, stability) = (1 + Factor · t / S)^Decay`.
- `NextInterval(stability, desiredRetention)` como en *Decisiones*.
- `NextDifficulty(d, rating)`: `ΔD = −w6·(rating−3)`; `D' = D + ΔD·(10−D)/9`; reversión a la media `w7·InitialDifficulty(Easy, sin acotar) + (1−w7)·D'`; acotada.
- `NextStability(d, s, r, rating, elapsedDays)`:
  - `elapsedDays == 0` → corto plazo: `S · e^(w17·(rating−3+w18)) · S^(−w19)`, con ese factor llevado a ≥ 1 si `rating ≥ Hard`.
  - `Again` → `min(w11 · D^(−w12) · ((S+1)^w13 − 1) · e^(w14·(1−R)), S / e^(w17·w18))`.
  - Resto → `S · (1 + e^w8 · (11−D) · S^(−w9) · (e^(w10·(1−R)) − 1) · (w15 si Hard) · (w16 si Easy))`.
  - Siempre ≥ `MinStability`.
  - Orden como la referencia: R con la S anterior; la estabilidad nueva con la dificultad anterior; después la dificultad.
- Si alguna fórmula de esta lista no coincide con la de py-fsrs, **manda py-fsrs**: los tests lo detectarán.

**`Quizzes/ReviewSchedule`** (reescrita; misma clave `UserId` + `QuestionId`):
- Propiedades: `UserId`, `QuestionId`, `Stability` (double), `Difficulty` (double), `LastReviewedOn` (`DateOnly`, día local de la respuesta que cambió la programación), `DueOn` (`DateOnly`), `LastAnsweredAt` (`DateTimeOffset`). Se quitan `Box`, `MaxBox` e `IntervalDays`.
- `static ReviewSchedule Start(Guid userId, Guid questionId, ReviewRating rating, DateOnly day, DateTimeOffset answeredAt, double desiredRetention)`: S y D iniciales; `DueOn = day + NextInterval(S, retention)`.
- `bool Register(ReviewRating rating, DateOnly day, DateTimeOffset answeredAt, double desiredRetention)`: si `answeredAt < LastAnsweredAt` devuelve `false` sin cambios; si no, aplica `Fsrs` con `elapsed = max(0, day − LastReviewedOn)`, actualiza `LastReviewedOn = day`, `DueOn` y `LastAnsweredAt`, y devuelve `true`.
- `bool IsDueOn(DateOnly today)` sin cambios. `desiredRetention` fuera de `(0, 1)` → `ArgumentOutOfRangeException`.

**`Users/User`**: `DesiredRetentionPercent` (int, por defecto `Limits.DefaultDesiredRetentionPercent = 90`); `SetDesiredRetention(int percent)` con `Limits.MinDesiredRetentionPercent = 70` y `Limits.MaxDesiredRetentionPercent = 97`; fuera de rango → `DomainRuleException("user.invalid_desired_retention", "La retención objetivo debe estar entre 70 % y 97 %.")`. Propiedad calculada `double DesiredRetention => DesiredRetentionPercent / 100.0`.

### API
**`ProgressRecorder.RecordAnswerAsync`** gana `AnswerConfidence? confidence` (antes de `cancellationToken`) y llama a `Start`/`Register` con `ReviewRatings.From(isCorrect, confidence)` y `user.DesiredRetention`. Actualiza los llamadores con la confianza que ya reciben (spec 0064): `SubmitAnswer` y `SyncQuiz` (`QuizzesEndpoints`), entrega de simulacros (`MockExamsEndpoints`) y examen oficial (`OfficialExamsEndpoints`, que sigue con `scheduleReview: false`). Lo demás de `RecordAnswerAsync` no cambia.

| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| PUT | `/me/desired-retention` | Usuario | `UpdateDesiredRetentionRequest(int DesiredRetentionPercent)` → `204` · `400` |
| GET | `/me` | Usuario | → `UserProfileResponse` + `int DesiredRetentionPercent` (último parámetro) |

- `PUT /me/desired-retention` en `ProgressEndpoints` junto a `daily-goal` y `time-zone` (`WithName("UpdateDesiredRetention")`, tag `Progress`, `ProducesValidationProblem`). Fuera de 70–97 → `400` en `desiredRetentionPercent` con el mismo texto que el dominio.
- Contrato en `Contracts/Progress/UpdateDesiredRetentionRequest.cs`; regístralo en `ApiJsonContext` y añade `UpdateDesiredRetentionAsync` al cliente Refit.

### Datos
Skill `new-ef-migration`, migración `ReplaceLeitnerWithFsrs`.
- `users`: `desired_retention_percent int not null default 90`.
- `review_schedules`: añade `stability double precision`, `difficulty double precision`, `last_reviewed_on date` (nullables), los rellena y los pasa a `not null`; borra `box`. Sin índices nuevos.
- Relleno (SQL en la migración, valores literales con un comentario que diga de dónde salen; la migración no debe llamar a `Fsrs`, porque cambiaría si cambian los parámetros):
  - `stability = power(2, box)`.
  - `difficulty` = `InitialDifficulty(Again)` si `box = 0`; `InitialDifficulty(Good)` si `box ≥ 1`, redondeadas a 4 decimales.
  - `last_reviewed_on = due_on − power(2, box)::int` (así `due_on − last_reviewed_on` es exactamente la estabilidad, aunque el usuario haya cambiado de zona horaria).
  - `due_on` y `last_answered_at` no se tocan.
- `Down`: recrea `box = least(6, greatest(0, round(log(2, stability::numeric))))` y borra las columnas nuevas.

### App
Skill `maui-ui` (claro y oscuro, capturas en el emulador).

**`SettingsViewModel` / `SettingsPage`**: fila «Retención objetivo» junto a «Objetivo diario», con el mismo patrón:
- Se carga desde `GetMeAsync` (ya se llama para «Miembro desde»: aprovecha la misma llamada). Texto «Retención objetivo: 90 %»; descripción «Más alta: repasos más frecuentes y recuerdas más.». Si falla la carga, la fila no aparece.
- Al tocar, `ChooseAsync("Retención objetivo", "Cancelar", ["80 %", "85 %", "90 % (recomendada)", "95 %"])`; llama a `UpdateDesiredRetentionAsync` y actualiza el texto. Error → `ErrorMessage` con `ApiErrorMessages.From`, como el objetivo diario. Deshabilitada mientras `IsBusy`.
- Opciones y textos en Mobile.Core (p. ej. `DesiredRetentionChoices`), como `DailyGoalChoices`.

Nada más cambia en la app: el modo sin conexión ya envía la confianza al sincronizar.

### Docs
- `CHANGELOG.md` (sección sin publicar) y roadmap del README.
- Spec 0034: nota bajo el estado: «Las cajas de Leitner se sustituyeron por FSRS en la spec 0067.»

## Seguridad
- El usuario sale del token (`CurrentUserService`); la retención solo cambia la del propio usuario. Sin ids en ruta ni cuerpo.
- Validación de rango en el endpoint y en el dominio.
- Sin secretos nuevos ni dependencias nuevas.

## Criterios de aceptación
- [x] Cada respuesta actualiza estabilidad, dificultad y fecha con FSRS-6: fallo → `Again`, acierto con «Dudo» → `Hard`, resto de aciertos → `Good`; una respuesta más antigua que la última no cambia nada.
- [x] Los tests de dominio reproducen casos de py-fsrs (misma versión de parámetros, sin pasos ni fuzz) con tolerancia `1e-4` en S y D e intervalos idénticos.
- [x] Cambiar la retención objetivo cambia los intervalos de las respuestas siguientes (más alta → más cortos) y no toca las fechas ya programadas.
- [x] La migración conserva todas las filas de `review_schedules` con su `DueOn`, con `stability = 2^box` y `due_on − last_reviewed_on = stability`; `Model_HasNoPendingChangesToMigrate` sigue en verde.
- [x] `GET /reviews/due`, `DueOnly` y «Estudiar hoy» funcionan igual (sus tests siguen en verde sin cambios de comportamiento).
- [x] Ajustes muestra y cambia la retención (verificado en el emulador, claro, oscuro y fuente al 200 %; la migración sobre datos locales conserva la cuenta de «Repaso de hoy»). Build sin warnings (backend y `net10.0-android`).
- [x] Glosario, CHANGELOG, roadmap del README y nota en la spec 0034 actualizados.

## Plan de tests
- **Casos de referencia:** genera los valores esperados con py-fsrs en un entorno virtual del scratchpad (`pip install fsrs==6.*`, `Scheduler(learning_steps=(), relearning_steps=(), enable_fuzzing=False, maximum_interval=365, desired_retention=…)`), con revisiones a medianoche UTC para que los días cuadren. El script no se versiona; los tests llevan los valores literales y un comentario con la versión de py-fsrs.
- **Unitarios Domain:**
  - `Fsrs`: estabilidad y dificultad iniciales de las cuatro valoraciones; `Retrievability` (t = S → 0,9); `NextInterval` con 0,9 (= S redondeada), 0,8 y 0,95, tope 365 y mínimo 1.
  - Secuencias contra py-fsrs: Good×5 cada vez en su fecha; Again tras varios Good; Hard; repaso adelantado; dos repasos el mismo día (corto plazo); retención 0,8 frente a 0,95 con la misma secuencia.
  - `ReviewRatings.From`: las cuatro combinaciones de acierto y confianza.
  - `ReviewSchedule`: `Start`; `Register` con respuesta antigua (sin cambios, `false`); días transcurridos negativos (cambio de zona horaria) tratados como 0; retención fuera de `(0, 1)`.
  - `User.SetDesiredRetention`: límites 70 y 97, 69 y 98 lanzan.
- **Integración:**
  - Responder crea la programación con `DueOn` de FSRS; acertar con `Confidence = "Unsure"` da un intervalo más corto que sin confianza; fallar acorta.
  - `PUT /me/desired-retention`: 204 y `GET /me` la devuelve; 400 fuera de rango; con 95 % la siguiente respuesta programa antes que con 80 %.
  - Sincronización tardía y simulacros: siguen programando (en blanco no); examen oficial no.
  - Migración: con Testcontainers, migra hasta la migración anterior, inserta usuarios y filas con `box` 0, 3 y 6 por SQL, migra hasta la última y comprueba filas, `due_on`, `stability` y `last_reviewed_on`.
  - Actualiza los tests existentes que usaban `Box`.
- **Unitarios Mobile.Core:** `SettingsViewModel`: carga del texto, elegir 95 % llama al API y actualiza, cancelar no hace nada, error muestra el mensaje, fallo de carga oculta la fila. Serialización de `UpdateDesiredRetentionRequest` y `UserProfileResponse` en `ApiJsonContext`.
- **Manual (AppHost + emulador):** con datos existentes, aplicar la migración y comprobar que «Repaso de hoy» da la misma cuenta que antes; responder, cambiar la retención y ver que la cuenta de los días siguientes se mueve; capturas de Ajustes en claro y oscuro.
