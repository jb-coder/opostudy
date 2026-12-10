# 0064 — Confianza al responder y estrategia con penalización

- **Issue:** #193
- **Milestone:** v0.11.0
- **Estado:** implementada

## Objetivo
En el examen cada fallo resta, así que la nota depende de saber cuándo arriesgar. Al responder, el usuario puede marcar si está seguro o duda. Con esos datos, Estadísticas le dice si le compensa responder las dudosas o dejarlas en blanco según la penalización de su oposición. El resultado del simulacro le enseña cuántos puntos ganó o perdió por arriesgar en las dudosas.

## Alcance
**Incluye:**
- Confianza opcional (`Sure` / `Unsure`) en cada respuesta de test (en línea y sin conexión), de simulacro y de examen oficial. Se guarda en `QuizAnswer`.
- Reglas puras en el dominio: punto de equilibrio, recomendación y efecto de arriesgar en un simulacro.
- Estadísticas: acierto «seguro» frente a «dudo», punto de equilibrio y recomendación.
- Resultado del simulacro: puntos ganados o perdidos por responder las dudosas.
- Índice del simulacro: las respondidas con «Dudo» salen como «dudosa», para repasarlas antes de entregar.

**No incluye:**
- El efecto de arriesgar en el resultado del **examen oficial**: tiene otra puntuación (partes, anuladas y reservas). La confianza sí se guarda y cuenta en Estadísticas.
- Marcar la confianza después de ver la corrección de un test, o cambiarla después.
- Marca de confianza en la corrección pregunta a pregunta del simulacro o en el historial.
- Estadísticas sin conexión: siguen como hoy.
- Supuestos prácticos.

## Decisiones
- **Nunca obligatoria**: por defecto no se marca nada (`null`) y responder cuesta los mismos toques que hoy. Las respuestas sin marcar no cuentan en las estadísticas de confianza.
- **Punto de equilibrio**: con penalización `p` (fracción de un acierto que resta cada fallo, `ExamExercise.PenaltyRatio`), responder una dudosa compensa si la probabilidad de acertarla supera `p / (1 + p)`. Con `p = 1/3` es el 25 %, con `p = 0,25` el 20 % y con `p = 0` siempre compensa. No depende del número de opciones, que varía de 2 a 6 por pregunta.
  - La BD guarda `p` con 2 decimales (`0,33` → 24,8 %), así que el porcentaje se muestra redondeado a entero («25 %»).
- **Penalización de la oposición**: la `PenaltyRatio` del ejercicio de menor `Number` de la oposición. Sin ejercicios → `null`: hay estadísticas, pero no recomendación.
- **Datos**: todas las respuestas del usuario en la oposición con confianza marcada (tests de cualquier modo, simulacros y exámenes oficiales), sin ventana temporal.
- **Muestra mínima**: hasta tener **20 respuestas «Dudo»** no se recomienda nada (`NotEnoughData`). Así una racha corta no decide la estrategia.
- **Recomendación** (`GuessingAdvice`): `NoPenalty` (p = 0: responde siempre), `NotEnoughData`, `Answer` (acierto en dudosas > equilibrio) y `LeaveBlank` (≤ equilibrio). La comparación es exacta, en fracciones, sin redondeos.
- **Ganancia esperada**: «de cada 10 dudosas que respondes, ganas/pierdes X aciertos netos» = `10 × (a − (1 − a) × p)`, con `a` el acierto en dudosas. Es más fácil de entender que un porcentaje suelto.
- **Efecto en el simulacro** = `Score` real − la nota que habría tenido dejando en blanco las respondidas con «Dudo» (`MockExamScoring.Calculate` en los dos casos, así que respeta el mínimo de 0 y el redondeo). `null` si no respondió ninguna dudosa.
- **En el test** el selector va antes de responder: tocar una opción envía la respuesta en el acto, así que la confianza se elige (o no) antes. Una vez respondida la pregunta, el selector desaparece.
- **En el simulacro y el examen oficial** la confianza se puede marcar antes o después de elegir opción, hasta entregar. «Borrar respuesta» la borra también. Solo se envía la de las preguntas respondidas.
- **Compatibilidad**: el campo es opcional en todos los DTOs de entrada. Las versiones instaladas de la app siguen funcionando sin enviarlo.

## Diseño
### Glosario
Añade al glosario de `docs/adr/0001-stack-y-arquitectura.md`, junto a `QuizAnswer`: confianza → `AnswerConfidence` (`Sure` «Seguro», `Unsure` «Dudo»); punto de equilibrio → `BreakEven`; recomendación de estrategia → `GuessingAdvice` (`NoPenalty`, `NotEnoughData`, `Answer`, `LeaveBlank`); efecto de arriesgar → `RiskEffect`.

### Dominio
`src/OpoStudy.Domain/Quizzes/`:
- **`AnswerConfidence`** (enum): `Sure`, `Unsure`.
- **`QuizAnswer.Confidence`** (`AnswerConfidence?`). `Record(optionId, isCorrect, now, confidence)` la guarda.
- **`QuizAttempt.Answer(question, optionId, now, AnswerConfidence? confidence)`**: nuevo parámetro final que pasa a `Record`. Revisa todos los llamadores, también la sincronización.
- **`Submit` y `SubmitOfficialExam`** (y `RecordSubmission`): nuevo parámetro final `IReadOnlyDictionary<Guid, AnswerConfidence>? confidences`. Se aplica a las preguntas de `selections`; las ids que no están en `selections` se ignoran, porque una en blanco no tiene confianza.
- **`GuessingStrategy`** (clase `static` pura, con tests):
  - `const int MinUnsureAnswers = 20`.
  - `decimal BreakEven(decimal penaltyRatio)` = `p / (1 + p)`. `p` fuera de [0, 1] → `ArgumentOutOfRangeException`.
  - `GuessingAdvice Advise(int unsureAnswered, int unsureCorrect, decimal? penaltyRatio)`: si `penaltyRatio` es `null`, `NotEnoughData`; con `0`, `NoPenalty`; con menos de `MinUnsureAnswers`, `NotEnoughData`; si no, `Answer` cuando `unsureCorrect × (1 + p) > unsureAnswered × p`, y si no `LeaveBlank`.
  - `decimal NetPerTen(int unsureAnswered, int unsureCorrect, decimal penaltyRatio)` = `10 × (c − (n − c) × p) / n`, redondeado a 1 decimal (`AwayFromZero`). `n = 0` → `0`.
- **`MockExamScoring.RiskEffect(int correct, int incorrect, int unsureCorrect, int unsureIncorrect, int questionCount, decimal maxScore, decimal penaltyRatio)`** = `Calculate(correct, incorrect, …) − Calculate(correct − unsureCorrect, incorrect − unsureIncorrect, …)`. Las dudosas ya están incluidas en `correct` e `incorrect`.

### API
Los DTOs ganan un campo opcional al final, `string? Confidence = null`, con el nombre del enum (`"Sure"` / `"Unsure"`, sin distinguir mayúsculas). Un valor no válido → 400 de validación en `confidence` con el mensaje «La confianza debe ser «Sure» o «Unsure».». Documenta el parámetro con `<param>`.

| Método | Ruta | Auth | Cambio |
|---|---|---|---|
| POST | `/api/v1/quizzes/{quizId}/answers` | usuario | `SubmitAnswerRequest(QuestionId, OptionId, Confidence?)` |
| POST | `/api/v1/quizzes/sync` | usuario | `SyncAnswerRequest(QuestionId, OptionId, AnsweredAt, Confidence?)` |
| POST | `/api/v1/mock-exams/{id}/submission` | usuario | `MockExamAnswer(QuestionId, OptionId, Confidence?)` |
| POST | (envío del examen oficial, que reutiliza `SubmitMockExamRequest`) | usuario | ídem |
| GET | `/api/v1/mock-exams/{id}/result` | usuario | → `MockExamResultResponse` + campos de riesgo |
| GET | `/api/v1/me/stats?examId=` (la ruta actual) | usuario | → `StatsResponse` + `Confidence` |

**Resultado del simulacro** (`BuildResult`): `MockExamResultResponse` gana al final `int UnsureCorrectCount`, `int UnsureIncorrectCount` y `decimal? RiskEffect` (de `MockExamScoring.RiskEffect` con las reglas guardadas en el intento; `null` si `UnsureCorrectCount + UnsureIncorrectCount == 0`).

**Estadísticas** (`StatsQueries`): `StatsResponse` gana `ConfidenceStatsResponse Confidence`:
```csharp
/// Accuracy by declared confidence and whether answering unsure questions pays off.
public sealed record ConfidenceStatsResponse(
    int SureAnsweredCount,
    int SureCorrectCount,
    int UnsureAnsweredCount,
    int UnsureCorrectCount,
    decimal? PenaltyRatio,        // null: the exam has no exercises
    decimal? BreakEvenPercent,    // 0-100, 1 decimal; null with PenaltyRatio null
    decimal? NetPerTen,           // null below MinUnsureAnswers or without PenaltyRatio
    string Advice);               // GuessingAdvice name
```
Se calcula con una sola consulta agregada (`group by Confidence`) sobre `QuizAnswer` + `QuizAttempt` del usuario y la oposición, con `IsCorrect != null && Confidence != null`. Usa el mismo filtro de usuario y oposición que `GetQuizStatsAsync`. Las respuestas no se cargan en memoria.

Registra `ConfidenceStatsResponse` en el `ApiJsonContext` de la app, si los DTOs anidados se registran allí.

### Datos
**Servidor**: columna `confidence` nullable en `quiz_answers`, guardada como texto (`HasConversion<string>()`, `HasMaxLength(10)`), sin índice. Migración `AddAnswerConfidence` con la skill `new-ef-migration`. Las filas existentes quedan a `null`.

**App** (SQLite, `OfflineDatabase`): `CurrentVersion = 5`. La migración v4 → v5 ejecuta `ALTER TABLE pending_answers ADD COLUMN confidence TEXT NULL;`. Añádela también al `CREATE TABLE` de las instalaciones nuevas. `LocalAnswer` gana `string? Confidence`. `LocalQuizStore` la lee y la escribe, y `QuizSyncService` la envía en `SyncAnswerRequest`.

### App
Skill `maui-ui`: claro, oscuro, 200 %, auditoría y TalkBack.

**Selector de confianza** (componente reutilizable en `OpoStudy.Mobile`, por ejemplo `ConfidencePicker`): dos botones conmutables «Seguro» y «Dudo». Tocar uno lo marca y desmarca el otro; tocar el marcado lo desmarca. Por defecto ninguno. Tamaño táctil mínimo de 48 dp. TalkBack: «Seguro, marcado» / «Dudo, no marcado». Lo envuelve un bloque con la descripción «Confianza en la respuesta (opcional)».

**Test** (`QuizViewModel` + página): propiedad `Confidence` (`AnswerConfidence?` o el texto, como prefiera el patrón de Mobile.Core), con su comando de alternar. El selector va entre el enunciado y las opciones, y solo es visible mientras la pregunta no está respondida. `AnswerAsync` la manda en `SubmitAnswerRequest`. En el camino offline, `AnswerOfflineAsync`/`RecordAnswerAsync` la guardan en `pending_answers`. Se reinicia a `null` al pasar de pregunta.

**Simulacro y examen oficial** (`MockExamViewModel` + `MockExamPage`):
- `MockExamQuestionItem.Confidence`, con su comando de alternar. `Clear()` la borra. El selector va bajo las opciones de la pregunta actual.
- Envío: `MockExamAnswer(q.Id, q.SelectedOptionId!.Value, q.Confidence?.ToString())`.
- Índice: `StatusText` = «dudosa» si está respondida con `Unsure`, y si no, «respondida» o «en blanco». La descripción para TalkBack lo hereda.
- Resultado (solo simulacro, `ShowMockBreakdown`): con `RiskEffect` no nulo, una línea en el desglose con los textos de `MockExamTexts`:
  - «Dudosas respondidas: 6 (4 bien, 2 mal)», en singular si toca («1 (1 bien, 0 mal)»).
  - «Arriesgar en las dudosas te dio +1,23 puntos» / «… te quitó 0,40 puntos» / «… no cambió tu nota» (con 0). El número va en formato `es-ES` con 2 decimales.
  - El `ExamResult` común de `ToResult` lleva los tres campos; en el examen oficial van a `null` o 0 y la línea no sale.

**Estadísticas** (`StatsViewModel` + `StatsPage`): tarjeta «Arriesgar o dejar en blanco» tras el resumen de tests. Textos en `StatsTexts` (con tests):
- Sin respuestas con confianza: «Marca «Seguro» o «Dudo» al responder y aquí verás si te compensa arriesgar.».
- Filas «Cuando estás seguro: 86 % de acierto (120)» y «Cuando dudas: 41 % de acierto (35)». Una fila con 0 respuestas dice «sin datos».
- Con `PenaltyRatio > 0`: «Cada fallo resta 0,33 aciertos: arriesgar compensa si aciertas más del 25 %.». Con `0`: «Los fallos no restan: responde siempre.».
- Recomendación según `Advice`:
  - `Answer`: «Te compensa responder las dudosas: de cada 10, ganas 2,1 aciertos netos.».
  - `LeaveBlank`: «Te compensa dejar en blanco las dudosas: de cada 10 que respondes, pierdes 0,6 aciertos netos.».
  - `NotEnoughData`: «Necesitas al menos 20 respuestas marcadas con «Dudo» para recomendarte algo (llevas 7).».
  - `NoPenalty`: sin línea extra.
- Porcentajes redondeados a entero. TalkBack: la tarjeta es un solo bloque con una descripción en frase.

Registra en `IOpoStudyApi`/`ApiJsonContext` lo que cambie (los DTOs ya existen; solo ganan campos).

## Seguridad
- Sin entradas nuevas salvo el valor de confianza, validado contra el enum (400 si no es válido).
- La autorización por recurso no cambia: el test, el simulacro y las estadísticas siguen saliendo del usuario del token.
- La columna local está en la SQLite privada de la app, que ya se borra con la cuenta.
- No hacen falta secretos.

## Criterios de aceptación
- [x] Marcar la confianza no añade ningún toque obligatorio: por defecto no se marca y las respuestas sin marcar se guardan con `null`.
- [x] La confianza se guarda en las respuestas de test (en línea y sin conexión, sincronizada con la respuesta), simulacro y examen oficial. Un valor no válido → 400.
- [x] Clientes que no envían `Confidence` siguen funcionando igual.
- [x] Estadísticas muestra el acierto «seguro» y «dudo», el punto de equilibrio según la penalización de la oposición y la recomendación (con al menos 20 dudosas).
- [x] El resultado del simulacro muestra las dudosas respondidas y los puntos ganados o perdidos por arriesgar en ellas.
- [x] El índice del simulacro marca las respondidas con «Dudo».
- [ ] TalkBack, tema claro y oscuro y fuente al 200 % verificados (claro, oscuro, 200 % y auditoría en el emulador; falta que el usuario verifique TalkBack).
- [x] Glosario, roadmap (README y ADR) y CHANGELOG actualizados.

## Plan de tests
- **Unitarios Domain**:
  - `GuessingStrategyTests`: `BreakEven` con 0, 0,25, 1/3, 0,33 y 1, y fuera de rango; `Advise` en cada rama, incluido el empate exacto en el equilibrio → `LeaveBlank` y 19 frente a 20 dudosas; `NetPerTen` positivo, negativo y con `n = 0`.
  - `MockExamScoringTests.RiskEffect`: ganancia, pérdida, sin dudosas → 0 y el mínimo de 0.
  - `QuizAttempt`: `Answer` guarda la confianza; `Submit`/`SubmitOfficialExam` la guardan solo en las respondidas e ignoran la de las que están en blanco.
- **Integración**:
  - `POST answers` con `Sure`, `Unsure`, sin valor y con un valor no válido (400).
  - Sync con confianza.
  - Simulacro: envío con dudosas → `RiskEffect` y cuentas correctas; sin dudosas → `null`.
  - Examen oficial: guarda la confianza.
  - `GET /me/stats`: cuentas por confianza, `BreakEvenPercent` y `Advice` con menos y más de 20 dudosas; aislamiento entre usuarios; oposición sin ejercicios → `PenaltyRatio` `null`.
- **Unitarios Mobile.Core**:
  - `QuizViewModel`: envía la confianza, se reinicia al pasar de pregunta y se guarda sin conexión.
  - `MockExamViewModel`: alternar, `Clear` borra la confianza, el envío la incluye, `StatusText` «dudosa» y la línea de riesgo con signo.
  - `StatsTexts`/`StatsViewModel`: cada `Advice`, singular y plural, «sin datos».
  - `LocalQuizStore`/`QuizSyncService`: la confianza viaja.
  - Migración SQLite v4 → v5 sin perder datos.
  - Serialización de los DTOs.
- **Manual** (AppHost + emulador):
  - Test con «Dudo» en línea y en modo avión, y sincronización.
  - Simulacro con dudosas y su resultado.
  - Tarjeta de Estadísticas en claro, oscuro y 200 %, auditoría y TalkBack.

## Decisiones de implementación
- Los parámetros nuevos de confianza en `QuizAttempt.Answer`, `Submit` y `SubmitOfficialExam` son opcionales (`= null`), igual que los campos nuevos de `MockExamResultResponse` (`0`, `0`, `null`). Los llamadores antiguos compilan sin cambios, y la API pasa siempre la confianza.
- La validación de la confianza está en `Features/Quizzes/ConfidenceParser.cs` y la comparten test, sincronización, simulacro y examen oficial.
- En la app, la confianza es un `string?` (`"Sure"` / `"Unsure"`, constantes en `ConfidenceChoice`). `Mobile.Core` no referencia el dominio.
- SQLite: la columna `confidence` la añade solo la migración v5. Una instalación nueva ejecuta v1 y luego las migraciones, así que ponerla también en el `CREATE TABLE` la duplicaría.
- `ConfidenceStatsResponse` no se registra aparte en `ApiJsonContext`: el generador la incluye al ir anidada en `StatsResponse`.
- El selector marca la opción elegida con estilo primario (relleno) y deja la otra con borde, así que el estado se distingue también en escala de grises. No lleva «✓» en el texto: rompía label-in-name (WCAG 2.5.3) frente a la descripción «Dudo, marcado», según la auditoría en el emulador.
- Revisión en el emulador (AppHost local), que confirmó:
  - Test con «Dudo» en línea (se guarda `Unsure`) y en modo avión (se sincroniza con `Unsure` al volver la conexión).
  - Simulacro con dos dudosas acertadas: «Dudosas respondidas: 2 (2 bien, 0 mal)» y «+0,73 puntos» (2 × 20/55).
  - Tarjeta de Estadísticas en claro, oscuro y 200 %, con `AuditUiDump` sin hallazgos.
- Tras la revisión, el selector lleva encima el texto visible «¿Cómo de seguro estás? (opcional)», que TalkBack no lee (ya tiene la descripción del bloque). Sin él, los botones se confundían con «Anterior»/«Siguiente».
- Índice del simulacro: una pregunta respondida con «Dudo» muestra «12?» (`MockExamQuestionItem.IndexLabel`) y la leyenda pasa a ser «Rellena: respondida. Con «?»: dudosa. Con marco: pregunta actual.». La descripción de TalkBack sigue siendo «Pregunta 12, dudosa». Contiene el número, que es lo que se dice para elegirla, pero no el «?», así que label-in-name lo marcaría. Se acepta porque poner «12?» en la descripción haría que TalkBack leyera el signo.
- Con una sola dudosa respondida, la línea del resultado va en singular: «Dudosa respondida: 1 (…)».
