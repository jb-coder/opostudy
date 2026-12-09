# 0060 — Exámenes oficiales anteriores como simulacros

- **Issue:** #189
- **Milestone:** v0.11.0
- **Estado:** lista

## Objetivo
Practicar con exámenes tipo test de convocatorias anteriores tal como se pusieron: las mismas preguntas en el mismo orden, el mismo tiempo, la misma penalización y la plantilla definitiva (anuladas y reservas incluidas). Cada pregunta lleva nuestra aclaración y su fuente, y avisa si la norma ha cambiado desde el examen. Reutiliza el simulacro de la spec 0033.

## Decisiones previas
- **La Diputación de Málaga aún no ha examinado Programador C1.** Su convocatoria (bases en el BOP de Málaga n.º 234, de 11-12-2023) salió en el BOE de 5-10-2026. La web de RR. HH. de la Diputación rechaza las descargas automáticas. El «material orientativo» de 2016 de la OEP 2006 es un banco de preguntas, no un examen: queda fuera.
- **Primer examen (decisión del usuario): Junta de Andalucía, Cuerpo de Ayudantes Técnicos, opción Informática (C1.2003), acceso libre, OEP 2022-2023**, celebrado el 22-02-2025. Es el examen andaluz oficial más parecido (C1 de informática). Cuestionario, plantillas y bases están publicados en la web del IAAP y en el BOJA.
- Todo en una issue y un PR (decisión del usuario). El contenido lo redactan subagentes Sonnet por bloques, como mucho 2 a la vez.
- Los enunciados y las opciones se copian literalmente del cuestionario oficial (incluidas sus erratas). Lo nuestro son la aclaración, la fuente y el aviso de cambio normativo.

### El examen elegido (datos verificados)
| Dato | Valor | Fuente |
|---|---|---|
| Bases | Resolución de 25-09-2024 de la DG de RR. HH. y Función Pública, base séptima | [BOJA n.º 191, 1-10-2024](https://www.juntadeandalucia.es/eboja/2024/191/BOJA24-191-00031-51272-01_00308221.pdf) |
| Tiempo | 180 minutos | bases 7.2 y carátula |
| Parte 1 (teórica) | 75 ordinarias (1-75) + 4 de reserva (151-154), 4 opciones, sobre 90, mínimo 36 | bases 7.2.1 |
| Parte 2 (práctica) | 25 ordinarias (76-100) + 3 de reserva (155-157), 4 opciones, sobre 30, mínimo 12; supuestos A, B y C | bases 7.2.2 |
| Nota | `V × (A − E/3)` por parte; acierto = 1,2 puntos; aprobar = 48 de 120 **y** el mínimo de cada parte | bases 7.2 y 7.2.3 |
| Anuladas | Una ordinaria anulada se sustituye por la siguiente reserva de su parte, por orden. Si no llegan las reservas, se adapta el valor del acierto | bases 7.2.4 y 7.2.5 |
| Cuestionario | `L2C12003_CaratulaYCuestionario.pdf` | [IAAP](https://www.juntadeandalucia.es/sites/default/files/2025-03/L2C12003_CaratulaYCuestionario.pdf) |
| Plantilla provisional | 22-02-2025 | [IAAP](https://www.juntadeandalucia.es/sites/default/files/2025-02/Plantilla%20C12003_F_%28F%29.pdf) |
| Plantilla definitiva | Acuerdo de 18-03-2025: la 26 pasa a **B**; se anulan la **77**, la **82** y la **155**; cuentan la 156 y la 157 | [IAAP](https://www.juntadeandalucia.es/sites/default/files/2025-04/L2C12003%20Ac%20Comision%20Modif%20Plantilla%20Prov_%20_003__F_%20_1_%28F%29.pdf) |
| Página del proceso | C1.2003 Informática, OEP 2023, libre | [IAAP](https://www.juntadeandalucia.es/organismos/iaap/areas/empleo-publico/procesos-selectivos/detalle/514627.html) |

Hay copias de los PDF y de su texto (`pdftotext -layout`) en el scratchpad de la sesión que escribió esta spec (`src/ja/`). Si ya no están, se descargan de las URL de la tabla.

## Alcance
**Incluye:**
- Formato de contenido `content/exams/<exam>/official-exams/<slug>.json` con su JSON Schema, el importador y las tablas.
- El examen C1.2003 de 2025 completo: 107 preguntas con aclaración y fuente, la plantilla definitiva, los 3 supuestos y los avisos de cambio normativo.
- Endpoints para listar los exámenes oficiales con el mejor intento, empezar un intento, entregarlo y leer el resultado.
- App: apartado «Exámenes oficiales» en la pantalla de simulacros, el examen con el temporizador del simulacro y un resultado por partes.
- Nota en `content/LICENSE` sobre los textos oficiales, glosario, CHANGELOG y roadmap.

**No incluye:**
- Otros exámenes. Los de la Diputación se añadirán cuando haya uno de Programador C1 o el usuario aporte los PDF.
- Repasar las falladas de un examen oficial en el repaso o el repaso espaciado, marcarlas, usarlas sin conexión o contarlas en las estadísticas por tema. Las preguntas no tienen tema, igual que las de supuesto (spec 0038).
- El aviso de cambio normativo genérico para preguntas de tema (#192). Aquí solo existe el campo del examen oficial; #192 podrá generalizarlo.
- Retomar un intento tras salir: igual que el simulacro, queda sin entregar y lo borra el limpiador (spec 0054).
- Barajar preguntas u opciones: el orden es el del original. Hay opciones del tipo «A y B son correctas».

## Diseño
### Glosario (añadir al ADR 0001 antes de usarlo)
| Español | Código |
|---|---|
| Examen oficial (de una convocatoria anterior) | `OfficialExam` |
| Parte (de un examen oficial) | `OfficialExamPart` |
| Supuesto (de un examen oficial) | `OfficialExamCase` |
| Fuente (del examen oficial) | `OfficialExamSource` |
| Pregunta de reserva | `IsReserve` |
| Pregunta anulada | `IsAnnulled` |
| Pregunta evaluable | `Evaluable` |
| Reserva no usada | `UnusedReserve` |
| Aviso de cambio normativo | `OutdatedNote` |
| Intento de examen oficial | `QuizAttempt` con `Mode = OfficialExam` |
| Mejor intento | `BestAttempt` |

### Contenido (`content/`)
Fichero `content/exams/malaga-programador-c1/official-exams/junta-andalucia-c12003-libre-2025.json`, con el schema nuevo `content/schema/official-exam.schema.json`:
```json
{
  "$schema": "../../../schema/official-exam.schema.json",
  "slug": "junta-andalucia-c12003-libre-2025",
  "title": "Ayudantes Técnicos, opción Informática (C1.2003) · Junta de Andalucía",
  "organization": "Junta de Andalucía · Instituto Andaluz de Administración Pública",
  "callReference": "Acceso libre, OEP 2022 y 2023. Resolución de 25 de septiembre de 2024 (BOJA n.º 191, de 1 de octubre de 2024)",
  "heldOn": "2025-02-22",
  "durationMinutes": 180,
  "passScore": 48,
  "sources": [
    { "label": "Cuestionario", "url": "https://…" },
    { "label": "Plantilla provisional", "url": "https://…" },
    { "label": "Plantilla definitiva (acuerdo de 18-03-2025)", "url": "https://…" },
    { "label": "Bases de la convocatoria (BOJA)", "url": "https://…" }
  ],
  "parts": [
    { "number": 1, "title": "Primera parte (teórica)", "ordinaryCount": 75, "maxScore": 90, "passScore": 36, "penaltyDivisor": 3 },
    { "number": 2, "title": "Segunda parte (práctica)", "ordinaryCount": 25, "maxScore": 30, "passScore": 12, "penaltyDivisor": 3 }
  ],
  "cases": [
    { "code": "A", "title": "Supuesto A", "statement": "Un funcionario tiene que presentar…" }
  ],
  "questions": [
    {
      "number": 84, "part": 2, "reserve": false, "annulled": false, "case": "A",
      "statement": "Para presentar la documentación, la herramienta es:",
      "options": [ { "text": "GIRO", "isCorrect": false }, … ],
      "explanation": "…", "legalReference": "…",
      "outdatedNote": null
    }
  ]
}
```
- **Schema:** `slug` como los demás; `title`, `organization` 1-300; `callReference` 1-500; `heldOn` con formato `date`; `durationMinutes` 1-240; `passScore` > 0 (`multipleOf` 0.01); `sources` 1-10 con `label` 1-100 y `url` que empiece por `https://` (máx. 500); `parts` 1-5 con `number` ≥ 1, `title` 1-100, `ordinaryCount` 1-200, `maxScore` > 0 y ≤ 1000, `passScore` opcional, `penaltyDivisor` entero 0-10 (0 = los fallos no restan; *n* = cada fallo resta 1/*n* de un acierto); `cases` opcional con `code` `^[A-Z0-9]{1,5}$`, `title` 1-100 y `statement` 1-8000 (`Limits.CaseStatement`); `questions` 1-200 con `number` 1-999, `part`, `reserve`, `annulled`, `case` opcional, `outdatedNote` opcional (1-1000 o `null`) y `statement`, `options`, `explanation` y `legalReference` como en `topic.schema.json`. Todo con `additionalProperties: false`.
- **Validaciones del importador** (además del schema): números de pregunta y códigos de supuesto únicos; cada `part` y cada `case` existen; en cada parte hay exactamente `ordinaryCount` preguntas no reserva; `passScore` de la parte ≤ su `maxScore`; `passScore` del examen ≤ la suma de los `maxScore`; cada parte tiene al menos una pregunta evaluable.
- **Key de cada pregunta:** no va en el fichero. La forma el importador con `official/{slug}/{number:D3}` (p. ej. `official/junta-andalucia-c12003-libre-2025/084`).
- **Importación:** como los supuestos (`ContentReader`, `FileModels`, `ContentImporter`). Hace upsert del examen por `(exam_id, slug)` y de las preguntas por key. Un examen que desaparece del fichero o una pregunta que se quita se **desactivan** (`IsActive = false`), no se borran, porque los intentos los referencian. Revisa la desactivación de preguntas que no están en los ficheros (`ContentImporter.cs:97`) para que cubra también las de los exámenes oficiales.
- **Supuestos:** el texto común del supuesto va en `cases[].statement`. El `statement` de cada pregunta es solo la pregunta, sin «(SUPUESTO A)». En el original, el texto del supuesto va en la primera pregunta (84, 89 y 96): se separa así para no repetirlo en cada pregunta.
- **Orden del examen:** el del cuestionario. Por parte, primero las ordinarias y después sus reservas, cada grupo por número: 1-75, 151-154, 76-100 y 155-157.
- **`content/LICENSE`:** se añade un párrafo. Los enunciados y opciones de `official-exams/` reproducen documentos públicos de su organismo, citado en `sources`, y no están cubiertos por la licencia CC BY-NC 4.0 del proyecto. Las aclaraciones, las fuentes y los avisos sí lo están.

### Dominio
**`Exams/OfficialExam`** (entidad):
- Campos: `Id`, `ExamId`, `Slug`, `Title`, `Organization`, `CallReference`, `HeldOn` (`DateOnly`), `DurationMinutes`, `PassScore` (`decimal`), `IsActive`, `Sources` (`OfficialExamSource(Label, Url)`), `Parts` (`OfficialExamPart(Number, Title, OrdinaryCount, MaxScore, PassScore?, PenaltyDivisor)`), `Cases` (`OfficialExamCase(Code, Title, Statement)`) y `Questions` (`OfficialExamQuestion(QuestionId, Number, PartNumber, IsReserve, IsAnnulled, CaseCode?, OutdatedNote?)`).
- `MaxScore` = suma de las partes.
- `Create`/`Update` validan lo mismo que el importador con `Guard`/`DomainRuleException`. Códigos: `official_exam.invalid_*`.
- `OrderedQuestions` = orden del examen (ver *Contenido*).
- `EvaluableQuestionIds(partNumber)` = ordinarias no anuladas de la parte + las primeras *k* reservas no anuladas de la parte por número, con *k* = ordinarias anuladas de la parte.

**`Quizzes/OfficialExamScoring`** (estático, puro):
- `Calculate(OfficialExam exam, IReadOnlyDictionary<Guid, bool> outcomes)`. `outcomes` = `questionId → isCorrect` de las respondidas; las que no están, en blanco.
- Devuelve `OfficialExamScore(IReadOnlyList<OfficialExamPartScore> Parts, decimal Total, bool Passed)`.
- Por parte, solo con las evaluables: `V = MaxScore / evaluables`, sin redondear (así se adapta solo si faltan reservas, base 7.2.5). Nota = `max(0, V × A − V × E / PenaltyDivisor)` (con divisor 0 no se resta nada), redondeada a 2 decimales `AwayFromZero`.
- `Total` = suma de las notas redondeadas de las partes. `Passed` = `Total ≥ PassScore` y cada parte ≥ su `PassScore`, si lo tiene.
- `OfficialExamPartScore(Number, Title, EvaluableCount, Correct, Incorrect, Blank, ValuePerCorrect, PenaltyDivisor, Score, MaxScore, PassScore?, Passed)`.
- Ejemplos para los tests (examen C1.2003): parte 1 con 50 aciertos, 15 fallos y 10 en blanco → 1,2 × (50 − 5) = **54,00**; parte 2 con 15 aciertos y 6 fallos → 1,2 × (15 − 2) = **15,60**; total **69,60**, apto. Con la parte 2 en 10 aciertos y 6 fallos → **9,60** < 12 → **no apto** aunque el total pase de 48. Responder bien la 77 (anulada) no suma nada; la 156 y la 157 sí cuentan; la 155 (anulada) no.

**`QuizMode.OfficialExam`** (nuevo) y cambios en **`QuizAttempt`**:
- Propiedades nuevas: `Guid? OfficialExamId`, `TimeSpan? OfficialExamDuration` (copia de la duración al empezar) y `bool? OfficialExamPassed`. `DeadlineAt` usa `MockExam?.Duration ?? OfficialExamDuration`. `Score` sirve para los dos modos.
- `BlankCount` e `IsSubmittedLate` valen también para este modo.
- `static CreateOfficialExam(Guid userId, OfficialExam exam, DateTimeOffset now)`: `ExamId = exam.ExamId`, sin tema y con las preguntas de `exam.OrderedQuestions`. El límite es `Limits.MaxOfficialExamQuestions = 200`, no `MaxQuestionsPerQuiz`: `Build` recibe el máximo.
- `Create(...)` rechaza `Mode = OfficialExam` (`quiz.invalid_mode`). `Answer(...)` lo rechaza con `mock_exam.answer_requires_submission`, el mismo que el simulacro.
- `SubmitOfficialExam(OfficialExam exam, IReadOnlyCollection<Question> questions, IReadOnlyDictionary<Guid, Guid> selections, DateTimeOffset now)`:
  - Mismas validaciones que `Submit` (comparte con él un método privado para validar y registrar las respuestas).
  - No es de este modo o es de otro examen → `quiz.not_official_exam`.
  - Fija `Score = score.Total` y `OfficialExamPassed = score.Passed`, y devuelve las `SubmittedAnswer` de las respondidas **evaluables**: solo esas dan progreso.

### API
Feature nueva `src/OpoStudy.Api/Features/OfficialExams/OfficialExamsEndpoints.cs` (`MapOfficialExamsEndpoints`, tag `OfficialExams`), con el mismo patrón que `MockExamsEndpoints`. Usa la skill `new-endpoint`.

| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| GET | `/api/v1/exams/{examId:guid}/official-exams` | Usuario | — → `200 IReadOnlyList<OfficialExamSummaryResponse>` · `404` |
| POST | `/api/v1/official-exams/{officialExamId:guid}/attempts` | Usuario | — → `201 OfficialExamAttemptResponse` + `Location` · `404` |
| POST | `/api/v1/official-exam-attempts/{attemptId:guid}/submission` | Usuario (dueño) | `SubmitMockExamRequest` → `200 SubmitOfficialExamResponse` · `400` · `404` · `409` · `422` |
| GET | `/api/v1/official-exam-attempts/{attemptId:guid}/result` | Usuario (dueño) | — → `200 OfficialExamResultResponse` · `404` · `409` |

- **Listar:** oposición activa (si no, 404 `exam.not_found`). Exámenes activos ordenados por `HeldOn` descendente. `BestAttempt` = el intento entregado del usuario con más `Score`; si empatan, el más reciente. `SubmittedAttempts` = intentos entregados.
- **Empezar:** examen activo (si no, 404 `official_exam.not_found`, «El examen oficial no existe.»). Si alguna pregunta del examen está inactiva → 422 `official_exam.unavailable` («Este examen no está disponible ahora mismo.»). `Location: /api/v1/official-exam-attempts/{id}/result`. La respuesta no lleva respuestas correctas, aclaraciones, fuentes de pregunta, anuladas ni avisos.
- **Entregar:**
  - Valida como la entrega del simulacro, con un máximo de `Limits.MaxOfficialExamQuestions` respuestas.
  - El intento tiene que ser del usuario y de `Mode == OfficialExam`, en la misma consulta (si no, 404 `official_exam_attempt.not_found`, «El intento no existe.»).
  - Carga el examen y las preguntas con sus opciones y llama a `SubmitOfficialExam`. Registra el progreso (`RecordAnswerAsync`, con `scheduleReview: false`) de las evaluables respondidas y devuelve el resultado y la XP.
  - Ya entregado → 409. Fuera de plazo → se guarda con `SubmittedLate = true`, como el simulacro.
- **Resultado:** sin entregar → 409 `official_exam_attempt.not_submitted`. Se **recalcula** con el examen actual, para que una anulación corregida después se vea. La lista usa la `Score` guardada al entregar.
- `GET /quizzes` (historial e inicio) excluye `OfficialExam`, igual que `MockExam` (`QuizzesEndpoints.cs:234`).
- `AbandonedMockExamCleaner` limpia también los intentos de examen oficial sin entregar, con el mismo criterio sobre `DeadlineAt`.
- Errores nuevos en `DomainErrors` (los de la tabla anterior y `quiz.not_official_exam` 422, «Este test no es un examen oficial.»).

### Contracts (`src/OpoStudy.Contracts/OfficialExams/`)
- `OfficialExamSummaryResponse(Guid Id, string Title, string Organization, string CallReference, DateOnly HeldOn, int QuestionCount, int ReserveCount, int DurationMinutes, decimal MaxScore, decimal PassScore, IReadOnlyList<OfficialExamPartResponse> Parts, IReadOnlyList<OfficialExamSourceResponse> Sources, OfficialExamBestAttemptResponse? BestAttempt, int SubmittedAttempts)`. `QuestionCount` = ordinarias.
- `OfficialExamPartResponse(int Number, string Title, int OrdinaryCount, decimal MaxScore, decimal? PassScore, int PenaltyDivisor)`, `OfficialExamSourceResponse(string Label, string Url)`, `OfficialExamCaseResponse(string Code, string Title, string Statement)`, `OfficialExamBestAttemptResponse(Guid AttemptId, decimal Score, bool Passed, DateTimeOffset FinishedAt)`.
- `OfficialExamAttemptResponse(Guid Id, Guid OfficialExamId, string Title, DateTimeOffset StartedAt, DateTimeOffset DeadlineAt, int DurationMinutes, decimal MaxScore, decimal PassScore, IReadOnlyList<OfficialExamPartResponse> Parts, IReadOnlyList<OfficialExamCaseResponse> Cases, IReadOnlyList<OfficialExamQuestionResponse> Questions)`.
- `OfficialExamQuestionResponse(Guid QuestionId, int Order, int Number, int Part, bool IsReserve, string? CaseCode, string Statement, IReadOnlyList<QuizOptionResponse> Options)`.
- `OfficialExamResultResponse(Guid Id, Guid OfficialExamId, string Title, DateTimeOffset StartedAt, DateTimeOffset FinishedAt, bool SubmittedLate, decimal Score, decimal MaxScore, decimal PassScore, bool Passed, IReadOnlyList<OfficialExamPartResultResponse> Parts, IReadOnlyList<OfficialExamCaseResponse> Cases, IReadOnlyList<OfficialExamSourceResponse> Sources, IReadOnlyList<OfficialExamResultItem> Items)`.
- `OfficialExamPartResultResponse(int Number, string Title, int EvaluableCount, int CorrectCount, int IncorrectCount, int BlankCount, decimal ValuePerCorrect, int PenaltyDivisor, decimal Score, decimal MaxScore, decimal? PassScore, bool Passed)`.
- `OfficialExamResultItem(Guid QuestionId, int Order, int Number, int Part, bool IsReserve, string? CaseCode, string Statement, IReadOnlyList<QuizOptionResponse> Options, Guid? SelectedOptionId, Guid CorrectOptionId, string Outcome, string Explanation, string LegalReference, string? OutdatedNote)`. `Outcome` = `"Correct" | "Incorrect" | "Blank" | "Annulled" | "UnusedReserve"`. Los dos últimos no cuentan, se respondan o no.
- `SubmitOfficialExamResponse(OfficialExamResultResponse Result, int XpGained)`.

### Datos
Usa la skill `new-ef-migration` (migración `AddOfficialExams`).
- `official_exams`: `id` PK, `exam_id` FK → `exams`, `slug` varchar(100) (único con `exam_id`), `title` y `organization` varchar(300), `call_reference` varchar(500), `held_on` date, `duration_minutes`, `pass_score` numeric(6,2), `is_active`. `sources`, `parts` y `cases` como `jsonb` (colecciones complejas de EF Core 10 con `ToJson`).
- `official_exam_questions`: PK (`official_exam_id`, `question_id`), FK a `official_exams` (cascade) y a `questions`, `number` (único con `official_exam_id`), `part_number`, `is_reserve`, `is_annulled`, `case_code` varchar(5) nullable, `outdated_note` varchar(1000) nullable.
- `questions.official_exam_id` nullable FK. Una pregunta tiene como mucho un dueño (tema, supuesto o examen oficial): adapta las fábricas de `Question` (`CreateForOfficialExam`, `UpdateForOfficialExam` y `question.owner_kind_changed`) y el check constraint, si lo hay.
- `quiz_attempts`: `official_exam_id` nullable FK (restrict), `official_exam_duration` interval y `official_exam_passed` bool, ambos nullable.

### App
Usa la skill `maui-ui`.

**Cliente:** `IOpoStudyApi` añade `GetOfficialExamsAsync(Guid examId)`, `StartOfficialExamAsync(Guid officialExamId)`, `SubmitOfficialExamAsync(Guid attemptId, SubmitMockExamRequest)` y `GetOfficialExamResultAsync(Guid attemptId)`. Sus tipos van en `ApiJsonContext`.

**`MockExamsPage` / `MockExamsViewModel`** («Simulacro de examen»), debajo de los ejercicios:
- Encabezado «Exámenes oficiales» y el texto «Las preguntas, el orden, el tiempo y la penalización del examen real.». Las dos listas se cargan a la vez. Si falla la de oficiales, el error y «Reintentar» salen solo en su apartado. Si no hay ninguno, el apartado no se muestra.
- Una tarjeta por examen:
  - `Title`, y debajo «{Organization} · {HeldOn, «22 de febrero de 2025»}».
  - «{QuestionCount} preguntas + {ReserveCount} de reserva · {DurationMinutes} minutos · sobre {MaxScore}».
  - La penalización. Si todas las partes tienen el mismo divisor, una línea: 3 → «Cada fallo resta un tercio de un acierto», 2 → «…la mitad…», 4 → «…un cuarto…», 0 → «Los fallos no restan», y si no, «…1/{n}…». Si los divisores difieren, una línea por parte.
  - «Para aprobar: {PassScore} y el mínimo de cada parte».
  - El mejor intento («Mejor nota: 69,60 / 120 · Apto») o «Aún no lo has hecho».
  - «Empezar».
- La nota para aprobar **no** se puede cambiar: es la de la convocatoria.
- «Empezar»: confirma con «Tendrás {n} minutos para {q} preguntas y {r} de reserva. Al acabar el tiempo se entrega solo.» y navega a `mock-exam` con `QueryKeys.OfficialExamId`.
- Al volver de un resultado, la lista se recarga para mostrar el mejor intento.

**`MockExamViewModel` / `MockExamPage`:** la misma pantalla para los dos modos. Si llega `OfficialExamId`, crea el intento con `StartOfficialExamAsync` y entrega con `SubmitOfficialExamAsync`. Por dentro, las dos respuestas se pasan a un modelo común (pregunta con etiqueta y resultado con partes opcionales), para no duplicar el temporizador, el índice, la entrega automática ni la salida con confirmación. En modo oficial:
- Cabecera de la pregunta: «Pregunta {Number}», con «· Reserva» si lo es. Encima, el título de la parte cuando cambia («Segunda parte (práctica)»). El índice muestra los números originales y una separación por parte.
- Si la pregunta tiene `CaseCode`, el texto del supuesto va encima del enunciado, plegable (control `CollapsibleHeader`) y desplegado la primera vez que aparece cada supuesto.
- Texto de progreso: «{respondidas} de {total} respondidas».
- **Resultado:**
  - Nota «69,60 / 120».
  - «Apto» o «No apto». Si no es apto por el mínimo de una parte, se dice: «No llegas al mínimo de la segunda parte (12)».
  - Una fila por parte: «Primera parte: 54,00 / 90 (mínimo 36) · 50 aciertos · 15 fallos · 10 en blanco», con la cuenta «1,2 × (50 − 15 / 3) = 54,00».
  - La lista de preguntas con su resultado en texto: «Acertada», «Fallada», «En blanco», «Anulada · no cuenta» y «Reserva no usada · no cuenta».
  - Si hay `OutdatedNote`, un bloque con el icono `Warning` y el texto «La norma ha cambiado desde este examen. {OutdatedNote}». El aviso no depende solo del color.
  - Al final, «Fuente del examen» con los enlaces de `Sources`, que se abren en el navegador con la abstracción que ya use la app para abrir URL (si no hay, se crea en Core).
- Formatos es-ES; los textos, en `MockExamTexts` o en un `OfficialExamTexts` nuevo.

## Contenido: procedimiento
Sigue la skill `content-author` (fuentes primarias, nada inventado) con estas reglas propias:
1. **Transcripción literal** del cuestionario: enunciado y opciones tal cual, en el orden A-D, con sus erratas (la 77 se anuló precisamente por una). Solo se arreglan los artefactos de la extracción: guiones de corte, saltos de línea y codificación. Para comprobarlo, se coteja cada pregunta con el PDF.
2. **Respuesta correcta = plantilla definitiva** (provisional + acuerdo de 18-03-2025). Las anuladas conservan la respuesta de la provisional como `isCorrect`, porque el dominio exige una, y su `explanation` empieza por «Pregunta anulada por la comisión de selección (acuerdo de 18-03-2025).» y explica el motivo si se ve en el enunciado.
3. **Aclaración y fuente** de cada pregunta, verificadas en la fuente primaria: norma consolidada en BOE o BOJA, documentación oficial del producto o estándar. Las herramientas corporativas de la Junta (GIRO, SUR, PORTAFIRMAS, ARIES…) se citan con su página oficial en juntadeandalucia.es. Si no se encuentra ninguna fuente pública, `legalReference` = «Plantilla definitiva del IAAP (acuerdo de 18-03-2025)» y la aclaración no afirma nada que no se pueda comprobar.
4. **Discrepancias:** si una respuesta oficial no anulada no cuadra con la fuente, **no se cambia**. Se anota en una tabla «Discrepancias con la plantilla» al final de esta spec para que el usuario decida.
5. **Avisos de cambio normativo:** si la norma que sustenta la pregunta ha cambiado después del 22-02-2025 y la respuesta oficial ya no es correcta, o cambia su premisa, `outdatedNote` explica en 1-3 frases qué cambió (norma, artículo y fecha) y qué se respondería hoy. La pregunta sigue puntuando con la respuesta oficial. Se comprueba con la versión vigente a fecha de la implementación.
6. **Reparto:** 4 bloques (1-38; 39-75 + 151-154; 76-100 + 155-157; supuestos y repaso transversal), como mucho 2 subagentes Sonnet a la vez, con un brief común. El hilo principal hace una segunda pasada sobre todo el fichero.

## Seguridad
- Autorización por recurso: la entrega y el resultado filtran por `UserId` del token y `Mode == OfficialExam` en la consulta; el de otro usuario → 404.
- Al empezar no se revelan respuestas, aclaraciones, fuentes de pregunta, anuladas ni avisos. Hay que comprobarlo sobre el JSON bruto.
- Validación de entrada como en la spec 0033; el número de respuestas está limitado.
- Las URL de las fuentes vienen del contenido versionado (schema `https://`) y la app las abre en el navegador del sistema.
- Ningún secreto nuevo.

## Criterios de aceptación
- [ ] El examen C1.2003 de 2025 está importado completo: 100 ordinarias + 7 de reserva, 3 supuestos, la plantilla definitiva (26 = B; anuladas 77, 82 y 155) y las 4 fuentes. `--validate-only` pasa y la reimportación es idempotente.
- [ ] El intento muestra las preguntas en el orden y con la numeración del original, con 180 minutos y la entrega automática del simulacro.
- [ ] La nota aplica la fórmula de las bases por parte (1,2 por acierto, −1/3 por fallo), las anuladas y las reservas no usadas no cuentan, la 156 y la 157 sí, y el apto exige 48 y el mínimo de cada parte (tests con los ejemplos de esta spec).
- [ ] El resultado muestra el aviso de cambio normativo en las preguntas que lo tienen, y cada examen cita sus fuentes oficiales (cuestionario, plantillas y BOJA) en la lista y en el resultado.
- [ ] «Exámenes oficiales» en Simulacros muestra la nota del mejor intento.
- [ ] Al empezar no se revelan respuestas; responder pregunta a pregunta → 422; entregar dos veces → 409; el intento de otro usuario → 404; los intentos oficiales no salen en el historial de tests.
- [ ] Revisión visual en claro, oscuro y al 200 %: la lista con los exámenes oficiales, una pregunta de supuesto con su texto, una reserva y el resultado con partes, una anulada y un aviso. Build sin warnings (backend y `net10.0-android`).
- [ ] Glosario del ADR 0001, nota en `content/LICENSE`, CHANGELOG (`[Unreleased]`) y roadmap actualizados.

## Plan de tests
- **Unitarios Domain:**
  - `OfficialExamScoring`: los ejemplos de la spec; netas negativas → 0; divisor 0; una anulada sin reserva → `V` adaptado (p. ej. 30/24 = 1,25); redondeo.
  - `OfficialExam`: validaciones; `EvaluableQuestionIds` con reservas anuladas (la 155 se salta y entran la 156 y la 157); `OrderedQuestions`.
  - `QuizAttempt.CreateOfficialExam` (107 preguntas se aceptan; más de 200 no).
  - `SubmitOfficialExam`: blancos, `Score`, `OfficialExamPassed`, solo devuelve evaluables, ajenas → error sin registrar nada y doble entrega.
  - `Create` y `Answer` en modo oficial → error.
  - `Question` con examen oficial (cambio de dueño → error).
- **Importador:** examen válido importado; número repetido, parte o supuesto inexistente, ordinarias ≠ `ordinaryCount` y `passScore` > máximo → error; reimportación idempotente; quitar una pregunta o el examen → desactivados.
- **Integración** (`OfficialExamsEndpointsTests`, con un examen pequeño en el `ContentSeeder`: 2 partes, reservas, una anulada y un supuesto):
  - Sin token → 401.
  - Listar con y sin intentos (mejor intento y desempate).
  - Empezar → 201, `Location`, orden y numeración, JSON sin `isCorrect`, `explanation`, `legalReference`, `outdatedNote` ni anuladas.
  - Entregar con aciertos, fallos, blancos, anulada respondida y reserva usada y no usada → notas por parte, `outcome` y `xpGained` (solo evaluables).
  - Doble entrega → 409; resultado antes (409) y después (200); usuario B → 404.
  - `POST /quizzes/{id}/answers` sobre el intento → 422; `GET /quizzes` no lo lista; entrega tarde → `submittedLate`.
  - El limpiador borra un intento abandonado.
- **Unitarios app** (`MockExamsViewModel` y `MockExamViewModel` en modo oficial, con NSubstitute y `FakeTimeProvider`):
  - Lista: textos de penalización y mejor intento, error solo del apartado y navegación con `OfficialExamId`.
  - Examen: cabecera con número y «Reserva», título de parte, texto del supuesto y entrega.
  - Resultado: notas por parte con formato es-ES, motivo de no apto, resultados en texto y aviso.
- **Contenido:** `dotnet run --project src/OpoStudy.ContentImporter -- --validate-only` y un test que comprueba en el fichero real los 107 números, las 3 anuladas y la 26 = B.
- **Manual:** AppHost + emulador: hacer el examen entero dejando blancos y respondiendo una anulada; dejar que se agote el tiempo con una copia local del fichero de 1 minuto, sin versionar; TalkBack en la cabecera de la pregunta y el aviso; capturas en claro, oscuro y al 200 %.

## Discrepancias con la plantilla
Ninguna respuesta oficial no anulada contradice la fuente consultada, así que no hay nada que decidir. Hay matices que la aclaración explica sin cambiar la respuesta:

| Nº | Oficial | Matiz |
|---|---|---|
| 26 | B (TAR) | TAR agrupa sin comprimir, pero «ZAR» tampoco es un formato de compresión conocido. |
| 40 | D | El enunciado llama «punto de corte» al *join point*; en AOP, *pointcut* es el predicado que selecciona los *join points*. |
| 44 | B (2-4 semanas) | La Guía Scrum solo fija el máximo («un mes o menos»), no una duración típica. |
| 84 | D (BandeJA) | No hay documentación pública del circuito de solicitud de permisos; la aclaración se limita a lo comprobable. |
| 90 | C (`tracert`) | Válida sin cortafuegos, aunque lo habitual sería `ping`. |

Avisos de cambio normativo: solo la **11**. El Decreto 203/2026 (BOJA extraordinario n.º 15, de 31-07-2026) cambia el art. 11.2 de los Estatutos de la Agencia Digital de Andalucía. WSUS (92) está obsoleto, pero sigue soportado: se menciona en la aclaración, sin aviso.
