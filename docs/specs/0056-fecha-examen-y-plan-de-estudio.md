# 0056 — Fecha del examen, cuenta atrás y plan de estudio

- **Issue:** #172
- **Milestone:** v0.9.0
- **Estado:** implementada

## Objetivo
El usuario no puede indicar cuándo es su examen y la app no le dice si va bien o mal de tiempo. Se guarda una fecha del examen por usuario y oposición, Inicio muestra la cuenta atrás y un objetivo diario sugerido, y Estadísticas muestra la cobertura (preguntas vistas / disponibles) y la preparación por tema.

## Alcance
**Incluye:**
- Entidad `ExamDate` (usuario + oposición), opcional y editable: guardar, cambiar y borrar.
- Endpoint de plan de estudio: fecha, días que faltan, cobertura, preparación global y por tema, y objetivo diario sugerido.
- Reglas puras en el dominio (`StudyPlan`), con tests unitarios.
- Inicio: tarjeta con la cuenta atrás y el objetivo sugerido, o una invitación a poner la fecha.
- Pantalla para elegir, cambiar o quitar la fecha.
- Estadísticas: sección «Preparación» con la cobertura y la preparación global y por tema.

**No incluye:**
- Cambiar el objetivo diario automáticamente: solo se sugiere (se sigue cambiando en Ajustes).
- Notificaciones o recordatorios ligados a la fecha.
- Fecha oficial de la convocatoria a nivel de oposición (`Exam`): la pone cada usuario.
- Datos del plan sin conexión: sin conexión, la tarjeta y la sección no se muestran.
- Supuestos prácticos en la cobertura y la preparación: solo cuentan las preguntas de test.

## Diseño
### Dominio
Glosario ya actualizado en `docs/adr/0001-stack-y-arquitectura.md` (`ExamDate`, `DaysLeft`, `StudyPlan`, `SuggestedDailyGoal`, `Coverage`, `Readiness`). Todo en la carpeta nueva `src/OpoStudy.Domain/StudyPlans/`.

**`ExamDate`** (entidad):
- `Guid UserId`, `Guid ExamId`, `DateOnly Date`, `DateTimeOffset UpdatedAt`. Clave: (`UserId`, `ExamId`).
- `static ExamDate Create(Guid userId, Guid examId, DateOnly date, DateOnly today, DateTimeOffset now)` y `void Reschedule(DateOnly date, DateOnly today, DateTimeOffset now)`.
- Invariante (en ambos): `today <= date <= today.AddDays(Limits.MaxExamDateDaysAhead)`. Si no, `DomainRuleException("exam_date.invalid", "La fecha del examen debe estar entre hoy y dentro de 3 años.")`. `Limits.MaxExamDateDaysAhead = 1095` (nuevo).
- Una fecha guardada puede quedar en el pasado con el tiempo: es válido y no se borra sola.

**`StudyPlan`** (clase `static`, funciones puras):
- `int DaysLeft(DateOnly examDate, DateOnly today)` = `examDate.DayNumber - today.DayNumber` (0 = hoy; negativo = ya pasó).
- `int? SuggestedDailyGoal(int pendingQuestions, int daysLeft)`:
  - `daysLeft <= 0` → `null` (hoy es el examen o ya pasó).
  - `pendingQuestions <= 0` → `0` (todo visto).
  - Si no → `ceil(pendingQuestions / daysLeft)`. Los días de estudio son de hoy al día anterior al examen, ambos incluidos, y coinciden con `daysLeft`.
- `int CoveragePercent(int seen, int available)`: `available == 0` → 0; si no, `round(100 × seen / available)` (redondeo `MidpointRounding.AwayFromZero`), acotado a 0..100.
- `int ReadinessPercent(int seen, int available, int correct, int answered)`: `available == 0` o `answered == 0` → 0; si no, `round(100 × (seen / available) × (correct / answered))`, acotado a 0..100.
- `Readiness ReadinessFor(int seen, int readinessPercent)`: `seen == 0` → `NotStarted`; `< 40` → `Low`; `< 70` → `Medium`; si no, `High`. Umbrales como constantes con nombre en `StudyPlan`.

**`Readiness`** (enum): `NotStarted`, `Low`, `Medium`, `High`.

Definiciones (mismo criterio que hoy):
- **Disponibles**: preguntas activas con tema activo de la oposición (como `AvailableQuestionCount` en `StatsQueries`).
- **Vistas**: preguntas disponibles con al menos un `QuizAnswer` del usuario con `IsCorrect != null` (`AnsweredQuestionQueries.AnsweredQuestionIds`).
- **Pendientes** = disponibles − vistas.
- **Respondidas / acertadas**: número de respuestas con `IsCorrect != null` / con `IsCorrect == true`, como en `StatsQueries.GetQuizStatsAsync`.

### API
Nueva feature `src/OpoStudy.Api/Features/StudyPlans/StudyPlansEndpoints.cs` (`MapStudyPlansEndpoints`, tag `StudyPlans`), registrada en `Program.cs`. DTOs en `src/OpoStudy.Contracts/StudyPlans/`.

| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| GET | `/api/v1/me/exams/{examId}/study-plan` | usuario | → `200 StudyPlanResponse` |
| PUT | `/api/v1/me/exams/{examId}/exam-date` | usuario | `UpdateExamDateRequest` → `200 StudyPlanResponse` |
| DELETE | `/api/v1/me/exams/{examId}/exam-date` | usuario | → `204` (también si no había fecha) |

En las tres: oposición inexistente o inactiva → 404 `DomainErrors.ExamNotFound` (como `GET /me/stats`). «Hoy» = `user.TodayAt(timeProvider.GetUtcNow())`.

**DTOs:**
```csharp
public sealed record UpdateExamDateRequest(DateOnly Date);

public sealed record StudyPlanResponse(
    Guid ExamId,
    DateOnly Today,
    DateOnly? ExamDate,
    int? DaysLeft,               // null sin fecha
    int? SuggestedDailyGoal,     // null sin fecha o con DaysLeft <= 0
    int DailyGoal,               // objetivo actual del usuario, para compararlo
    int AvailableQuestionCount,
    int SeenQuestionCount,
    int PendingQuestionCount,
    int CoveragePercent,
    int ReadinessPercent,
    string Readiness,            // nombre del enum
    IReadOnlyList<TopicReadinessResponse> Topics);

public sealed record TopicReadinessResponse(
    Guid TopicId, int Number, string Title, string? Section,
    int AvailableQuestionCount, int SeenQuestionCount,
    int AnsweredCount, int CorrectCount,
    int CoveragePercent, int ReadinessPercent, string Readiness);
```
- `Topics`: todos los temas activos de la oposición con al menos una pregunta disponible (también los no empezados), ordenados por `Number`.
- La preparación global usa los totales de la oposición (no la media de los temas).
- Consultas en `Features/StudyPlans/StudyPlanQueries.cs`: como mucho tres consultas agregadas (disponibles por tema, vistas por tema, respondidas/acertadas por tema), sin cargar respuestas en memoria. Reutiliza `AnsweredQuestionQueries.AnsweredQuestionIds`.

**PUT:** validación (400, `ValidationProblem`, clave `date`): fuera de `[today, today + MaxExamDateDaysAhead]` → «La fecha del examen debe estar entre hoy y dentro de 3 años.». Hace upsert: `Create` si no existe, `Reschedule` si existe. Si dos peticiones insertan a la vez y salta la clave primaria → 409 (como `UpdateDailyGoal`).

Registra los DTOs nuevos en `ApiJsonContext` de la app y añade los métodos a `IOpoStudyApi` (Refit).

### Datos
- Tabla `exam_dates`: `user_id` (FK `users`, `Cascade`), `exam_id` (FK `exams`, `Cascade`), `date` (`date`), `updated_at`. PK (`user_id`, `exam_id`). Configuración en `Persistence/Configurations/ExamDateConfiguration.cs`, `DbSet<ExamDate> ExamDates`.
- Migración `AddExamDates` (skill `new-ef-migration`).
- `DELETE /me` borra también la fecha (por cascada; compruébalo con un test).

### App
**Inicio** (`HomeViewModel` + `HomePage`, skill `maui-ui`): tarjeta «Tu examen» bajo la del objetivo diario, cargada con `GET study-plan` de la oposición seleccionada (`ISelectedExamStore`), en paralelo con lo que ya carga. Un fallo o la falta de conexión ocultan la tarjeta (log, sin error visible).
- Sin fecha: «¿Cuándo es tu examen? Ponle fecha y te diremos cuánto estudiar cada día.» + botón «Poner fecha».
- `DaysLeft > 1`: «Faltan N días» · `== 1`: «El examen es mañana» · `== 0`: «¡Hoy es el examen! Mucha suerte.» · `< 0`: «Tu examen ya pasó. ¿Tienes nueva fecha?» + «Cambiar fecha».
- Con `SuggestedDailyGoal > 0`: «Para ver las P preguntas pendientes a tiempo: unas S al día.» Si `S > DailyGoal`, añade «Tu objetivo actual es D: puedes subirlo en Ajustes.». Con `0`: «Ya has visto todas las preguntas: dedica los días que quedan a repasar las falladas.»
- Con fecha, el botón de la tarjeta es «Cambiar fecha» y abre la pantalla de la fecha.
- Textos en una clase `StudyPlanTexts` (`Mobile.Core`), con tests, como `StatsTexts`.

**Pantalla de la fecha** (`ExamDateViewModel` + `ExamDatePage`, `Routes.ExamDate` con `ExamId`, `ExamName` y la fecha actual opcional):
- `DatePicker` con mínimo hoy y máximo hoy + 1095 días; por defecto la fecha guardada o hoy + 90 días.
- «Guardar» → `PUT`; «Quitar fecha» (solo si hay fecha, con confirmación de `IDialogService`) → `DELETE`. Al terminar, vuelve atrás e Inicio recarga el plan.
- Errores con `ApiErrorMessages.From` en `ErrorMessage`. Sin conexión, los botones se desactivan con el aviso de `OfflineAwareViewModel`.

**Estadísticas** (`StatsViewModel` + `StatsPage`): sección «Preparación» antes de la lista de temas actual, con `GET study-plan` en paralelo con `GET /me/stats`.
- Resumen: «Cobertura: C % (V de A preguntas vistas)» con barra, y «Preparación: R %» con su nivel: Sin empezar · Baja · Media · Alta.
- Lista por tema: «Tema N · Título», barra de cobertura, «V/A vistas» y una etiqueta con el nivel (color según el sistema de diseño, nunca solo el color: el texto del nivel siempre visible). Muestra los 5 temas con menor preparación y un botón «Ver todos» que muestra todos por `Number` (mismo patrón que `VisibleTopics`).
- Si falla solo el plan, el resto de Estadísticas se muestra igual y la sección se oculta.

## Seguridad
- El usuario sale siempre del token; la fecha y el plan son solo del usuario actual. No hay forma de leer ni cambiar la fecha de otro: `examId` es la única entrada y se valida contra las oposiciones activas.
- La fecha del examen no es un dato sensible, pero se borra con la cuenta (cascada).
- No hacen falta secretos.

## Criterios de aceptación
- [x] `PUT exam-date` guarda la fecha; un segundo `PUT` la cambia; `DELETE` la borra y `GET study-plan` devuelve `ExamDate = null`.
- [x] `PUT` con una fecha pasada o a más de 1095 días → 400; con una oposición inexistente → 404.
- [x] Las fechas son por usuario y oposición: la de un usuario no aparece en el plan de otro ni en otra oposición.
- [x] `GET study-plan` devuelve `DaysLeft` y `SuggestedDailyGoal` según la fecha y las preguntas pendientes; sin fecha, ambos `null`.
- [x] Cobertura y preparación por tema incluyen los temas sin empezar (`NotStarted`, 0 %) y cuentan solo las preguntas del usuario actual.
- [x] `DELETE /me` borra la fecha del examen.
- [x] Inicio muestra los días que faltan, el objetivo sugerido o, sin fecha, la invitación a ponerla.
- [x] La pantalla de la fecha permite ponerla, cambiarla y quitarla.
- [x] Estadísticas muestra la cobertura y la preparación global y por tema.
- [x] `StudyPlan` y `ExamDate` tienen tests unitarios en el dominio.

## Plan de tests
- Unitarios:
  - `OpoStudy.Domain.Tests/StudyPlanTests.cs`: `DaysLeft` (futuro, hoy, pasado); `SuggestedDailyGoal` (redondeo hacia arriba, 0 pendientes → 0, `daysLeft` 0 o negativo → `null`, 1 día → todas las pendientes); `CoveragePercent` y `ReadinessPercent` (0 disponibles, 0 respondidas, redondeo, tope 100); `ReadinessFor` en cada umbral (39/40, 69/70) y con 0 vistas.
  - `ExamDateTests.cs`: `Create`/`Reschedule` aceptan hoy y hoy + 1095, rechazan ayer y hoy + 1096.
  - `OpoStudy.Mobile.Core.Tests`: `StudyPlanTextsTests` (cada caso de días y de objetivo); `HomeViewModelTests` (tarjeta sin fecha, con fecha, plan que falla → oculta); `ExamDateViewModelTests` (guardar, quitar con confirmación, cancelar la confirmación no borra, error en `ErrorMessage`); `StatsViewModelTests` (sección con 5 temas y «Ver todos», plan que falla → resto visible).
- Integración (`tests/OpoStudy.Api.IntegrationTests/StudyPlansEndpointsTests.cs`): un caso por criterio de aceptación de la API, con dos usuarios y dos oposiciones; `DELETE /me` en `UsersEndpointsTests` o aquí.
- Manual: en el emulador, poner la fecha desde Inicio, ver la cuenta atrás y el objetivo; cambiarla y quitarla; revisar la sección de Estadísticas en tema claro y oscuro.

## Decisiones de implementación
- `ExamDate.IsValid(date, today)` (estático) comparte la regla entre el dominio y la validación 400 del endpoint, con aritmética de `DayNumber` para no desbordar `AddDays`.
- Constraint `pk_exam_dates` en `DbConstraintNames`, mapeada a 409 `concurrency.conflict` en el manejador de excepciones.
- La preparación global suma solo los temas listados (con preguntas disponibles); las respuestas de preguntas inactivas de esos temas sí cuentan en respondidas/acertadas, como en `GET /me/stats`.
- La lista de preparación en Estadísticas usa `BindableLayout` dentro de la cabecera (como mucho una fila por tema) en vez de un segundo `CollectionView`, porque la página ya es un `CollectionView` de temas.
- La fecha viaja a la pantalla como texto `yyyy-MM-dd` (`QueryKeys.ExamDate`); si la fecha guardada ya pasó, el selector arranca en hoy.
- El selector usa el «hoy» del servidor (`StudyPlanResponse.Today`, zona horaria del usuario, `QueryKeys.Today`) para el mínimo, el máximo y la fecha por defecto; solo si falta o no es válido cae a la fecha del dispositivo.
- Los 5 temas de menor preparación se ordenan por preparación, cobertura y número.
- Revisión en emulador (claro, oscuro, 200 %, `AuditUiDump` sin hallazgos; poner, cambiar y quitar la fecha):
  - La tarjeta de Inicio deja de abrirse al tocarla entera (un `Border` con `TapGestureRecognizer` no se expone como pulsable a TalkBack y anidaba el botón): el botón se muestra siempre, «Poner fecha» o «Cambiar fecha».
  - Estadísticas: la barra de cobertura y «V/A vistas» de cada tema van en la misma fila, con más separación entre temas y un divisor antes de la lista, para que el recuento no parezca del tema siguiente.
  - La etiqueta del selector pasa a «Día del examen» para no repetir el título de la pantalla.
