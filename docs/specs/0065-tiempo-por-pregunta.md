# 0065 — Tiempo por pregunta y ritmo de examen

- **Issue:** #194
- **Milestone:** v0.12.0
- **Estado:** lista

## Objetivo
Saber si llegas a tiempo al examen. La app mide cuánto tardas en cada pregunta, también sin conexión, y lo envía con la respuesta. Estadísticas muestra tu ritmo medio, por tema y su evolución semanal. El resultado del simulacro compara tu ritmo con el del examen real y señala las preguntas en las que más tardaste.

## Alcance
**Incluye:**
- Tiempo de respuesta opcional (`TimeSpentMs`) en cada respuesta de test (en línea y sin conexión), de simulacro y de examen oficial. Se guarda en `QuizAnswer`.
- Medición en la app: el tiempo con la app en segundo plano o en otra pantalla no cuenta.
- Tope: un tiempo mayor de 5 minutos se descarta (se guarda `null`).
- Estadísticas: segundos por pregunta de media, frente al ritmo del examen, por tema y por semana (últimas 8).
- Resultado del simulacro: tu ritmo frente al del examen, proyección a todo el examen, las 3 preguntas en las que más tardaste y el tiempo de cada pregunta en la corrección.

**No incluye:**
- El ritmo en el resultado del **examen oficial**. El tiempo sí se guarda y cuenta en Estadísticas.
- Guardar los tiempos de un simulacro a medias: viven en memoria. Si se cierra la app y se reanuda, las preguntas siguen contando desde cero.
- Estadísticas sin conexión: siguen como hoy.
- Supuestos prácticos de desarrollo (los de tipo test sí miden, porque usan el test).
- Avisos de ritmo mientras se hace el simulacro.

## Decisiones
- **Nunca se pide nada al usuario**: se mide solo. Los clientes antiguos que no envían el tiempo siguen funcionando (`null`).
- **Unidad**: milisegundos enteros (`int`). Se muestran en segundos enteros: «48 s» o, desde 60 s, «1 min 12 s».
- **Tope** (`AnswerTiming.MaxTimeSpent` = 5 min): un tiempo mayor se considera una pausa y se guarda `null`, sin error. Así no cuenta en ninguna media. Un tiempo negativo → 400.
- **Qué se mide en el test**: desde que se muestra la pregunta hasta que se toca una opción. Volver a una pregunta ya respondida no mide nada.
- **Qué se mide en el simulacro y el examen oficial**: el tiempo acumulado mientras esa pregunta es la actual, sumando todas las visitas, hasta entregar. Solo se envía el de las preguntas respondidas. «Borrar respuesta» no borra el tiempo acumulado.
- **Pausa**: el cronómetro de la pregunta se para cuando la app pasa a segundo plano (`Window.Stopped`) o la página desaparece (`OnDisappearing`, por ejemplo al abrir un diálogo de otra página o el BOE en el navegador), y sigue al volver. El reloj del simulacro (`DeadlineAt`) no cambia: sigue corriendo como hoy.
- **Ritmo del examen** = `Duration / QuestionCount` en segundos. En Estadísticas se usa el ejercicio de menor `Number` de la oposición, como la penalización en la 0064. Sin ejercicios → `null`.
- **Datos de Estadísticas**: todas las respuestas del usuario en la oposición con tiempo (tests de cualquier modo, simulacros y exámenes oficiales), con el mismo filtro que `GetQuizStatsAsync`.
- **Muestra mínima**: el veredicto («vas bien» / «vas lento») y la proyección necesitan **20 respuestas con tiempo** (`AnswerTiming.MinTimedAnswers`). Por debajo se muestra la media, pero sin veredicto.
- **Evolución**: media por semana (lunes a domingo) de las últimas 8 semanas, incluida la actual, en la zona horaria del usuario que ya usa `GetActivityAsync` para calcular `Today`. Las semanas sin datos salen vacías.
- **Proyección** = media × número de preguntas del examen, frente a su duración: «A este ritmo harías las 100 preguntas en 80 min (tienes 100).».

## Diseño
### Glosario
Añade al glosario de `docs/adr/0001-stack-y-arquitectura.md`, junto a `AnswerConfidence`: tiempo de respuesta → `TimeSpent` (`TimeSpentMs` en DTOs y columnas); ritmo → `Pace`; ritmo del examen → `ExamPace`.

### Dominio
`src/OpoStudy.Domain/Quizzes/`:
- **`QuizAnswer.TimeSpentMs`** (`int?`). `Record(optionId, isCorrect, now, confidence, timeSpentMs)` la guarda ya normalizada.
- **`QuizAttempt.Answer(question, optionId, now, confidence = null, int? timeSpentMs = null)`**: nuevo parámetro final opcional que pasa a `Record`.
- **`Submit` y `SubmitOfficialExam`** (y `RecordSubmission`): nuevo parámetro final `IReadOnlyDictionary<Guid, int>? timesSpentMs = null`. Se aplica solo a las preguntas de `selections`, igual que la confianza.
- **`AnswerTiming`** (clase `static` pura, con tests):
  - `static readonly TimeSpan MaxTimeSpent = TimeSpan.FromMinutes(5)`; `const int MinTimedAnswers = 20`.
  - `int? Normalize(int? timeSpentMs)`: `null` → `null`; negativo → `ArgumentOutOfRangeException`; mayor que `MaxTimeSpent` → `null`; si no, el valor.
  - `decimal ExamSecondsPerQuestion(TimeSpan duration, int questionCount)` = segundos / preguntas, redondeado a 1 decimal (`AwayFromZero`). `questionCount <= 0` → `ArgumentOutOfRangeException`.
  - `decimal ProjectedMinutes(decimal averageSeconds, int questionCount)` = `averageSeconds × questionCount / 60`, redondeado a 1 decimal.

### API
Los DTOs de entrada ganan al final `int? TimeSpentMs = null`. Negativo → 400 de validación en `timeSpentMs` con el mensaje «El tiempo de respuesta no puede ser negativo.». La validación va en un helper compartido (como `ConfidenceParser`), por ejemplo `Features/Quizzes/TimeSpentValidator.cs`. El endpoint llama a `AnswerTiming.Normalize` (o el dominio lo hace en `Record`; que se haga en un solo sitio). Documenta el parámetro con `<param>`.

| Método | Ruta | Auth | Cambio |
|---|---|---|---|
| POST | `/api/v1/quizzes/{quizId}/answers` | usuario | `SubmitAnswerRequest(QuestionId, OptionId, Confidence?, TimeSpentMs?)` |
| POST | `/api/v1/quizzes/sync` | usuario | `SyncAnswerRequest(QuestionId, OptionId, AnsweredAt, Confidence?, TimeSpentMs?)` |
| POST | `/api/v1/mock-exams/{id}/submission` | usuario | `MockExamAnswer(QuestionId, OptionId, Confidence?, TimeSpentMs?)` |
| POST | envío del examen oficial (reutiliza `SubmitMockExamRequest`) | usuario | ídem |
| GET | `/api/v1/mock-exams/{id}/result` | usuario | → `MockExamResultResponse` + ritmo; `MockExamResultItem` + `TimeSpentMs` |
| GET | `/api/v1/me/stats?examId=` | usuario | → `StatsResponse` + `Pace`; `TopicStatsResponse` + `AverageSeconds` |

**Resultado del simulacro** (`BuildResult`, `MockExamsEndpoints.cs`):
- `MockExamResultItem` gana al final `int? TimeSpentMs = null`.
- `MockExamResultResponse` gana al final `int TimedAnswerCount = 0`, `decimal? AverageSeconds = null` (media de las respondidas con tiempo, 1 decimal; `null` sin ninguna) y `decimal ExamSecondsPerQuestion = 0` (de `MockExamRules.Duration` y `QuestionCount`).

**Estadísticas** (`StatsQueries`):
- `TopicStatsResponse` gana al final `decimal? AverageSeconds = null`, calculado en la misma consulta agrupada por tema de `GetQuizStatsAsync` (`Average` de `TimeSpentMs` no nulos / 1000).
- `StatsResponse` gana al final `PaceStatsResponse Pace`:
```csharp
/// Average time per answered question compared with the real exam pace.
public sealed record PaceStatsResponse(
    int TimedAnswerCount,
    decimal? AverageSeconds,            // null without timed answers; 1 decimal
    decimal? ExamSecondsPerQuestion,    // null: the exam has no exercises
    int? ExamQuestionCount,             // of the same exercise; null without exercises
    int? ExamDurationMinutes,
    IReadOnlyList<PaceWeekResponse> Weeks); // last 8 weeks, oldest first

public sealed record PaceWeekResponse(DateOnly WeekStart, int TimedAnswerCount, decimal? AverageSeconds);
```
- Consultas agregadas en la BD (sin cargar respuestas en memoria): una para el total y otra para las semanas, filtrando `AnsweredAt >= inicio de la semana más antigua` y agrupando por semana. Si agrupar por semana en la zona del usuario no se traduce bien a SQL, se agrupa por día (en esa zona) en la BD y se suman las semanas en memoria (como mucho 56 filas), ponderando por número de respuestas.

### Datos
**Servidor**: columna `time_spent_ms` (`integer`, nullable) en `quiz_answers`, sin índice. Migración `AddAnswerTimeSpent` con la skill `new-ef-migration`. Las filas existentes quedan a `null`.

**App** (SQLite, `OfflineDatabase`): `CurrentVersion = 6`. La migración v5 → v6 ejecuta `ALTER TABLE pending_answers ADD COLUMN time_spent_ms INTEGER NULL;` (solo en la migración, como la v5). `LocalAnswer` gana al final `int? TimeSpentMs = null`. `OfflineQuizService.AnswerAsync` recibe el tiempo, `LocalQuizStore` lo lee y lo escribe, y `QuizSyncService` lo envía en `SyncAnswerRequest`.

### App
Skill `maui-ui`: claro, oscuro, 200 %, auditoría y TalkBack.

**Cronómetro** (`Mobile.Core`):
- `QuestionStopwatch` (clase pura con `TimeProvider`, usando `GetTimestamp`/`GetElapsedTime`): `Start()`, `Pause()`, `Resume()`, `Reset()`, `TimeSpan Elapsed`. Pausar dos veces o reanudar sin pausar no hace nada.
- `IAppLifecycle` (Core) con eventos `Stopped` y `Resumed`. La implementación en `OpoStudy.Mobile` se engancha a `Window.Stopped` / `Window.Resumed` de la ventana de la app y se registra como singleton. Para tests, un fake en Core.Tests.
- Al enviar: `int? TimeSpentMs = (int)Math.Round(Elapsed.TotalMilliseconds)`, acotado a `int.MaxValue`. El tope de 5 min lo aplica el servidor, no la app.

**Test** (`QuizViewModel`):
- `ShowQuestion` reinicia y arranca el cronómetro si la pregunta no está respondida.
- `AnswerAsync` lo para y manda el tiempo en `SubmitAnswerRequest`; en el camino offline lo pasa a `AnswerOfflineAsync` → `OfflineQuizService.AnswerAsync`.
- Se suscribe a `IAppLifecycle` en `OnAppearingAsync` y se desuscribe en `OnDisappearing`. `OnDisappearing` y `Stopped` pausan; `OnAppearingAsync` y `Resumed` reanudan si había una pregunta en curso.

**Simulacro y examen oficial** (`MockExamViewModel`):
- `MockExamQuestionItem` acumula su tiempo (`TimeSpan TimeSpent`). Un solo `QuestionStopwatch` mide la pregunta actual: al cambiar de pregunta (`GoTo`), se suma lo medido a la anterior y se reinicia para la nueva.
- Pausa y reanudación como en el test. Al entregar se suma lo de la actual y se para.
- Envío: `MockExamAnswer(q.Id, q.SelectedOptionId!.Value, q.Confidence, ms(q.TimeSpent))`.
- Resultado (solo simulacro, igual que el riesgo de la 0064). Textos en `MockExamTexts`, con tests. Con `AverageSeconds` no nulo, un bloque «Ritmo» en el desglose:
  - «Tu ritmo: 48 s por pregunta. Examen: 1 min por pregunta (100 preguntas en 100 min).». Los segundos van sin decimales.
  - Con al menos `MinTimedAnswers` respuestas con tiempo: «A este ritmo harías las 100 preguntas en 80 min: te sobrarían 20 min.» o «… en 115 min: te faltarían 15 min.». Si coincide al minuto: «… justo a tiempo.».
  - «Donde más tardaste: pregunta 12 (2 min 10 s), 40 (1 min 55 s) y 7 (1 min 30 s).», con las 3 respondidas de más tiempo (menos si hay menos). El orden empata por número de pregunta.
  - En la corrección pregunta a pregunta, cada respondida con tiempo añade «Tiempo: 1 min 10 s».
  - `ExamResult` (`ToResult`) lleva los campos; en el oficial van vacíos y nada sale.

**Estadísticas** (`StatsViewModel` + `StatsPage`):
- Tarjeta «Ritmo» tras la de confianza. Textos en `StatsTexts`, con tests:
  - Sin respuestas con tiempo: «Responde unas cuantas preguntas y aquí verás cuánto tardas en cada una.».
  - «Tardas 48 s por pregunta de media (320 respuestas).» y, con ritmo de examen, «En el examen tienes 1 min por pregunta.».
  - Con al menos 20 respuestas y ritmo de examen: «Vas bien de tiempo: harías el examen en 80 min de 100.» o «Vas justo de tiempo: necesitarías 115 min y tienes 100.».
  - Evolución: 8 barras horizontales, una por semana, al estilo de `ScoreBars`: «Semana del 1 dic: 52 s» (sin datos: «sin datos», sin barra). La barra se escala a la semana más lenta. TalkBack: cada semana es un elemento con su frase.
- Filas de tema (`TopicStatItem.DetailText`): con `AverageSeconds`, se añade « · 45 s por pregunta».
- TalkBack: la cabecera de la tarjeta es un bloque con una descripción en frase.

Registra en `IOpoStudyApi`/`ApiJsonContext` lo que cambie (los DTOs anidados entran solos al ir dentro de `StatsResponse`).

## Seguridad
- Única entrada nueva: un entero de milisegundos, validado (no negativo) y normalizado con el tope. No hay datos sensibles.
- La autorización por recurso no cambia: test, simulacro y estadísticas salen del usuario del token.
- La columna local va en la SQLite privada de la app, que ya se borra con la cuenta.
- No hacen falta secretos.

## Criterios de aceptación
- [x] El tiempo de cada respuesta se guarda en test (en línea y sin conexión, sincronizado con la respuesta), simulacro y examen oficial. El tiempo en segundo plano no cuenta.
- [x] Un tiempo mayor de 5 minutos se guarda como `null`; uno negativo → 400. Clientes que no envían el tiempo siguen funcionando.
- [x] Estadísticas muestra el ritmo medio frente al del examen, el ritmo por tema y la evolución de las últimas 8 semanas.
- [x] El resultado del simulacro compara tu ritmo con el del examen, proyecta el tiempo total y muestra las 3 preguntas en las que más tardaste y el tiempo de cada una en la corrección.
- [ ] TalkBack, tema claro y oscuro y fuente al 200 % verificados.
- [x] Glosario, roadmap (README y ADR) y CHANGELOG actualizados.

## Plan de tests
- **Unitarios Domain**:
  - `AnswerTimingTests`: `Normalize` con `null`, 0, el tope exacto (se guarda), tope + 1 (→ `null`) y negativo; `ExamSecondsPerQuestion` y `ProjectedMinutes` con redondeo; `questionCount` 0.
  - `QuizAttempt`: `Answer` guarda el tiempo normalizado; `Submit`/`SubmitOfficialExam` lo guardan solo en las respondidas.
- **Integración**:
  - `POST answers` con tiempo, sin tiempo, por encima del tope (→ `null`) y negativo (400).
  - Sync con tiempo.
  - Simulacro: envío con tiempos → `TimeSpentMs` por ítem, `AverageSeconds`, `TimedAnswerCount` y `ExamSecondsPerQuestion`; sin tiempos → `AverageSeconds` `null`.
  - Examen oficial: guarda el tiempo.
  - `GET /me/stats`: media global y por tema, semanas (8, la más antigua primero, una vacía), aislamiento entre usuarios, oposición sin ejercicios → `ExamSecondsPerQuestion` `null`.
- **Unitarios Mobile.Core**:
  - `QuestionStopwatch` con `FakeTimeProvider`: arrancar, pausar, reanudar, dobles llamadas y reinicio.
  - `QuizViewModel`: envía el tiempo medido; `Stopped`/`OnDisappearing` no cuentan; offline guarda el tiempo.
  - `MockExamViewModel`: acumula entre visitas, la pausa no cuenta, el envío incluye los tiempos y «Borrar respuesta» no borra el tiempo.
  - `MockExamTexts`/`StatsTexts`: formato «48 s» / «1 min 12 s», veredictos, «justo a tiempo», las 3 más lentas con menos de 3 y empates, semana sin datos.
  - `LocalQuizStore`/`QuizSyncService`: el tiempo viaja. Migración SQLite v5 → v6 sin perder datos. Serialización de los DTOs.
- **Manual** (AppHost + emulador):
  - Test en línea y en modo avión: el tiempo llega a la BD; mandar la app a segundo plano unos segundos no suma.
  - Simulacro con varias visitas a una pregunta y su resultado.
  - Tarjeta «Ritmo» en claro, oscuro y 200 %, auditoría y TalkBack.

## Decisiones de implementación
- `AnswerTiming.Normalize` se aplica en un solo sitio, `QuizAnswer.Record` (el dominio). La API solo valida que no sea negativo (`Features/Quizzes/TimeSpentValidator.cs`, compartido por test, sincronización, simulacro y examen oficial), así que el dominio nunca recibe un negativo desde un endpoint.
- Los parámetros nuevos de `QuizAttempt.Answer`, `Submit` y `SubmitOfficialExam` son opcionales (`= null`), como en la 0064. `StatsResponse.Pace` sí es obligatorio en el contrato; la app tolera una API antigua que no lo envíe (`Pace` nulo → tarjeta vacía).
- Estadísticas (`StatsQueries.GetPaceStatsAsync`): el total y las semanas son dos consultas agrupadas en la BD. Las semanas se agrupan en SQL con un `CASE` sobre los 8 instantes de inicio de semana (lunes 00:00 en la zona del usuario, pasados a UTC), sin pasar por el agrupado por día. Si el lunes 00:00 no existe por un cambio de hora, la semana empieza en el primer instante válido.
- Para la media se acumulan `Sum` (long, en ms) y `Count` en la BD y se divide en memoria, redondeando a 1 decimal; evita el desbordamiento de `int` con muchas respuestas.
- `AverageSeconds` por tema se calcula sobre el mismo filtro del tema (respuestas con corrección y tema). El total del ritmo usa ese mismo filtro, así que coincide con la suma por temas.
- La app no referencia el dominio: `PaceFormat` (Mobile.Core/Stats) repite `MinTimedAnswers = 20` y el redondeo de `ProjectedMinutes` (1 decimal y luego entero). El veredicto «vas bien» incluye el caso en que coincide al minuto con la duración.
- `TopicStatItem` no tiene `DetailText`: el ritmo se añade a `SummaryText` y a `AccessibilityText`.
- `QuestionStopwatch.ToMilliseconds` redondea con `AwayFromZero`. `IAppLifecycle` vive en `Mobile.Core/Services`; `MauiAppLifecycle` lo implementa con `Window.Stopped`/`Resumed` y `App.CreateWindow` lo engancha a la ventana.
- Los VM asumen la página visible al crearse (`_pageVisible = true`) y la marcan oculta en `OnDisappearing`; en `QuizViewModel` el cronómetro de una pregunta fallida (error al enviar) se reanuda y sigue contando.
- La evolución semanal de Estadísticas usa la `ProgressBar` del sistema de diseño, una por semana y escalada a la semana más lenta, en lugar de un componente de barras nuevo. Cada semana es un elemento de TalkBack con su frase.
- Tras la revisión en el emulador: la evolución semanal empieza en la primera semana con datos (las vacías posteriores se mantienen) y se oculta si solo queda una semana (`HasPaceWeeks`); el número y la unidad de los textos de ritmo van unidos con un espacio de no separación (`PaceFormat.Duration` y `PaceFormat.Minutes`) para que al 200 % no se partan en dos líneas.
- Roadmap: el README y el ADR ya listan «tiempo por pregunta» en la v0.12.0 (el roadmap va por versiones, no por feature), así que no cambian. El criterio de TalkBack, claro/oscuro y 200 % queda sin marcar hasta la revisión en el emulador.
