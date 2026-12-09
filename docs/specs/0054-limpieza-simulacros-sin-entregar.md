# 0054 — Limpieza de los simulacros sin entregar

- **Issue:** #106
- **Milestone:** v0.9.0
- **Estado:** implementada

## Objetivo
Un simulacro que se empieza y no se entrega (la app se cierra o el usuario sale) se queda en `quiz_attempts` sin terminar para siempre, con 55 a 75 filas en `quiz_answers`. La app no guarda el simulacro en curso, así que, cerrada la pantalla, ese intento ya no se puede retomar ni entregar: son filas muertas. El Worker los borra periódicamente cuando su plazo ha vencido hace más de 24 horas.

## Alcance
**Incluye:**
- Un trabajo periódico en el Worker que borra los simulacros sin entregar cuyo `DeadlineAt` (`StartedAt + Duration`) es anterior a `ahora − 24 h`. Sus `quiz_answers` se borran en cascada.
- Opciones configurables (sección `MockExamCleanup`): retención e intervalo, con validación al arrancar.
- Log con el número de simulacros borrados.

**No incluye:**
- Limitar a un simulacro sin entregar por usuario. Se descarta: obligaría a tocar la creación y no aporta nada más; con la limpieza el crecimiento ya está acotado.
- Borrar al crear un simulacro nuevo. Se descarta: añade latencia y escrituras a una petición de usuario.
- Limpiar tests normales (por tema, aleatorios, repaso, supuesto) sin terminar. Esos sí se pueden retomar y sus respuestas cuentan para XP, estadísticas y repaso.
- Índices nuevos: la tabla es pequeña y la consulta corre una vez por hora.

## Diseño
### Dominio
Sin cambios. «Simulacro sin entregar» es un `QuizAttempt` con `Mode = MockExam` y `FinishedAt = null`; no hace falta término nuevo en el glosario.

### API
Sin cambios. Si alguien entrega un simulacro ya borrado (más de 24 h después de su plazo), recibe el 404 `mock_exam.not_found` que ya existe. Una entrega concurrente con el borrado acaba en el 409 de concurrencia que ya existe.

### Datos
Sin migración. El FK `quiz_answers.quiz_attempt_id` ya es `ON DELETE CASCADE`.

Condición de borrado (todas):
- `Mode == QuizMode.MockExam`
- `FinishedAt == null`
- `StartedAt + MockExam.Duration < now − Retention`

Se borra con `ExecuteDeleteAsync` (una sola sentencia, sin cargar entidades). Si Npgsql no traduce la suma `StartedAt + MockExam.Duration` de la propiedad compleja, la alternativa es `StartedAt < now − Retention − Limits.MaxMockExamMinutes` (un simulacro nunca dura más), anotándolo en «Decisiones de implementación».

### Infraestructura (`src/OpoStudy.Infrastructure/MockExams/`)
- `MockExamCleanupOptions` (sección `MockExamCleanup`):
  - `Retention`: `TimeSpan`, por defecto 24 h. Margen tras el plazo antes de borrar.
  - `Interval`: `TimeSpan`, por defecto 1 h. Cada cuánto se ejecuta.
- `MockExamCleanupOptionsValidator` (`IValidateOptions`, `ValidateOnStart`): `Retention` ≥ `Limits.MockExamSubmissionGrace` y `Interval` entre 0 (excluido) y 1 día. Falla el arranque si no.
- `AbandonedMockExamCleaner` (scoped, recibe `OpoStudyDbContext`, `TimeProvider` e `IOptions<MockExamCleanupOptions>`): `Task<int> DeleteExpiredAsync(CancellationToken)` devuelve las filas de `quiz_attempts` borradas.
- `services.AddMockExamCleanup(IConfiguration)`: registra opciones, validador y limpiador, igual que `AddGrading`.

### Worker
- `MockExamCleanupWorker : BackgroundService`: ejecuta la limpieza al arrancar y luego cada `Interval` (`PeriodicTimer`). Un scope por ejecución. Igual que `GradingWorker`: cualquier excepción inesperada se registra y la siguiente ejecución reintenta; la cancelación sale del bucle.
- Logs con `[LoggerMessage]`: arranque, simulacros borrados (Information, solo si > 0) y error inesperado.
- `Program.cs`: `AddMockExamCleanup` y `AddHostedService<MockExamCleanupWorker>()`.
- `appsettings.json` sin cambios (valen los valores por defecto).

### App
Sin cambios.

## Seguridad
- No hay secretos nuevos ni rutas nuevas.
- Solo se borran simulacros sin entregar, que no cuentan para XP, estadísticas ni repaso: no se pierde nada del usuario. Los simulacros entregados y los demás tests nunca se tocan.

## Criterios de aceptación
- [x] Un simulacro sin entregar cuyo plazo venció hace más de 24 h desaparece, junto con sus `quiz_answers`, en la siguiente ejecución del Worker.
- [x] Un simulacro sin entregar dentro del plazo, o vencido hace menos de 24 h, no se borra.
- [x] Un simulacro entregado no se borra, por antiguo que sea.
- [x] Un test que no es simulacro sin terminar no se borra, por antiguo que sea.
- [x] Una configuración inválida (`Interval` ≤ 0 o > 1 día, o `Retention` < gracia de entrega) impide arrancar el Worker.

## Plan de tests
- **Infraestructura (Infrastructure.Tests, Postgres real con `PostgresFixture`, `FakeTimeProvider`):**
  - `DeleteExpiredAsync_UnsubmittedMockExamPastRetention_DeletesAttemptAndAnswers`
  - `DeleteExpiredAsync_UnsubmittedMockExamWithinRetention_KeepsIt` (incluye el borde: vencido hace exactamente 24 h no se borra)
  - `DeleteExpiredAsync_SubmittedMockExam_KeepsIt`
  - `DeleteExpiredAsync_UnfinishedRegularQuiz_KeepsIt`
  - `DeleteExpiredAsync_SeveralUsers_ReturnsDeletedCount`
- **Unitarios (Infrastructure.Tests):** `MockExamCleanupOptionsValidator` acepta los valores por defecto y rechaza `Interval` ≤ 0, `Interval` > 1 día y `Retention` < gracia; los tests construyen un host y comprueban que `StartAsync` lanza `OptionsValidationException`.
- **Arquitectura:** los tests existentes deben seguir pasando.
- **Manual:** AppHost arriba, el log del Worker muestra el arranque de la limpieza sin errores.

## Decisiones de implementación
- Npgsql traduce `StartedAt + MockExam.Duration < límite` dentro de `ExecuteDeleteAsync`, así que no hizo falta la alternativa con `Limits.MaxMockExamMinutes`.
- `AddMockExamCleanup` registra también `TimeProvider.System` con `TryAddSingleton`, como `AddGrading`.
- El validador es `internal`: sus tests lo ejercitan a través de `AddMockExamCleanup` y el arranque de un host (`OptionsValidationException`), sin `InternalsVisibleTo`.
- Los tests de Postgres usan un reloj falso en el pasado (marzo de 2026) para no borrar simulacros de otras clases de test, que se crean con el reloj real.
- `Interval` tiene un máximo de 1 día: `PeriodicTimer` lanza una excepción con periodos enormes, lo que tumbaría el host después de arrancar en lugar de fallar en `ValidateOnStart`.
