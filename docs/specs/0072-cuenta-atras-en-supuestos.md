# 0072 — Cuenta atrás en los supuestos prácticos

- **Issue:** #200
- **Milestone:** v0.13.0
- **Estado:** lista

## Objetivo
Entrenar los supuestos con el tiempo del examen real. Al empezar un supuesto (de desarrollo o tipo test) se puede activar una cuenta atrás con sus minutos (`EstimatedMinutes`). La app avisa cuando quedan 5 minutos y cuando se acaba, sin bloquear nada. El tiempo empleado se mide siempre, se conserva al salir y volver, y se muestra en la corrección.

## Alcance
**Incluye:**
- Interruptor «Cuenta atrás» en el supuesto de desarrollo y en el test de un supuesto tipo test. Recuerda la última elección.
- Reloj visible mientras está activa; al acabarse, sigue contando el tiempo de más.
- Avisos (pantalla y TalkBack) a 5 minutos y al acabarse.
- Medición del tiempo empleado en pantalla y con la app en primer plano, se active o no la cuenta atrás. Se conserva en el dispositivo al salir y volver.
- Desarrollo: el tiempo viaja con el envío, se guarda en `Grading` y la pantalla de corrección lo muestra.
- Tipo test: el resultado del test muestra el tiempo empleado (no se guarda en el servidor como total; cada respuesta ya guarda el suyo, spec 0065).
- «Reiniciar tiempo», con confirmación.

**No incluye:**
- **Modo estricto** que envíe la respuesta al acabarse el tiempo. Decisión: no se hace. Enviar un supuesto de desarrollo gasta cuota mensual y una llamada al LLM, y mandar una respuesta a medias de forma automática la desperdicia. En el tipo test entregaría preguntas sin responder. El aviso basta: el usuario decide si envía.
- Tiempo en el historial de correcciones ni en Estadísticas.
- Sincronizar el tiempo entre dispositivos: vive en el dispositivo hasta el envío.
- Conservar el tiempo tras «Recuperar mis respuestas» de una corrección fallida: el supuesto vuelve a empezar de cero en tiempo.

## Decisiones
- **Qué se mide**: el tiempo con la pantalla del supuesto (o del test del supuesto) visible y la app en primer plano, desde que se carga el contenido. Se pausa en `OnDisappearing` y `IAppLifecycle.Stopped`, y sigue en `OnAppearingAsync` y `Resumed`, como en la 0065. Se reutiliza `QuestionStopwatch`.
- **Cuenta atrás** = `EstimatedMinutes − tiempo empleado`. Activarla a mitad no reinicia nada: si ya llevas 10 min, quedan `minutos − 10`. Desactivarla solo oculta el reloj; la medición sigue.
- **Avisos**: a los 5 min, solo si el supuesto dura más de 5 min y al activar quedaban más de 5; y al llegar a 0. Cada uno una vez por sesión de pantalla, y no se repiten al volver si ya se habían cruzado (se marcan según el tiempo ya consumido al cargar).
- **Tiempo de más**: a partir de 0 el reloj muestra «+mm:ss» (o «+h:mm:ss») con el estilo de tiempo bajo, y nada se bloquea.
- **Formato del reloj**: `h:mm:ss` desde 1 h, `mm:ss` por debajo. Reutiliza `MockExamTexts.Clock` si encaja; si no, uno propio en `PracticalCaseTexts`.
- **TalkBack**: el reloj no es una región viva. Su descripción («Quedan 42 minutos») cambia solo al cambiar de minuto. Solo se anuncian los dos avisos, con `IScreenReaderAnnouncer`.
- **Cuándo se guarda el tiempo en el dispositivo**: en `OnDisappearing`, en `Stopped` y con cada guardado del borrador. Solo si la cuenta atrás está activa o hay algo escrito (desarrollo) / alguna pregunta respondida (test). Si no, se borra, para que abrir un supuesto solo para leerlo no sume tiempo.
- **Unidad**: segundos enteros (`int`), redondeados hacia abajo.
- **Tope en el servidor**: un tiempo mayor de 24 h se guarda como `null` (se considera un error de medida); negativo → 400.

## Diseño
### Glosario
Añade al glosario de `docs/adr/0001-stack-y-arquitectura.md`: cuenta atrás → `Countdown`; tiempo empleado en un supuesto → `TimeSpent` (`TimeSpentSeconds` en DTOs y columnas), junto a la fila de `TimeSpent` de la 0065.

### Dominio
`src/OpoStudy.Domain/Gradings/`:
- **`Grading.TimeSpentSeconds`** (`int?`). `Grading.Submit(userId, practicalCase, answers, now, int? timeSpentSeconds = null)` lo guarda normalizado.
- **`GradingTiming`** (clase `static` pura, con tests): `static readonly TimeSpan MaxTimeSpent = TimeSpan.FromHours(24)`; `int? Normalize(int? seconds)`: `null` → `null`; negativo → `ArgumentOutOfRangeException`; mayor que el tope → `null`; si no, el valor. Se aplica solo en `Grading.Submit`.

### API
| Método | Ruta | Auth | Cambio |
|---|---|---|---|
| POST | `/api/v1/practical-cases/{id}/gradings` | usuario | `SubmitGradingRequest(Answers, int? TimeSpentSeconds = null)` |
| GET | `/api/v1/gradings/{id}` (y la respuesta 202 del POST) | usuario | `GradingResponse` + `int? TimeSpentSeconds = null`, `int EstimatedMinutes = 0` |
| POST | `/api/v1/practical-cases/{id}/quizzes` y `GET /api/v1/quizzes/{id}` | usuario | `QuizPracticalCaseResponse` + `int EstimatedMinutes = 0` |

- `TimeSpentSeconds` negativo → 400 de validación en `timeSpentSeconds`: «El tiempo empleado no puede ser negativo.». Documenta el parámetro con `<param>`.
- `GradingResponse.EstimatedMinutes` sale del supuesto (ya se carga para el título). Campos nuevos al final y con valor por defecto, para no romper clientes.
- `QuizPracticalCaseResponse` se construye en `PracticalCasesEndpoints` y donde `QuizzesEndpoints` lo arme al leer un test de supuesto: añade los minutos en todos los sitios.

### Datos
**Servidor**: columna `time_spent_seconds` (`integer`, nullable) en `gradings`. Migración `AddGradingTimeSpent` con la skill `new-ef-migration`. Las filas existentes quedan a `null`.

**Dispositivo** (`Mobile.Core/PracticalCases/`, en `IPreferencesStore`, como el borrador):
- `sealed record PracticalCaseClock(int ElapsedSeconds, bool CountdownEnabled, DateTimeOffset SavedAt)`.
- `IPracticalCaseClockStore`: `Find(Guid id)`, `Save(Guid id, PracticalCaseClock clock)`, `Delete(Guid id)`. El `id` es el `PracticalCaseId` en desarrollo y el `QuizId` en tipo test.
- `PreferencesPracticalCaseClockStore`: clave `practical-case-clock:{uid}:{id}`; sin sesión no guarda ni lee; JSON corrupto → `null` y borra la clave. Serializa con el `PracticalCaseDraftJsonContext` (añade el tipo) o uno propio.
- Última elección del interruptor: clave `practical-case-countdown-default:{uid}` (`bool`, por defecto `false`), en el mismo store (`bool GetCountdownDefault()` / `SetCountdownDefault(bool)`).
- El borrador (`PracticalCaseDraft`) no cambia.

### App
Skill `maui-ui`: claro, oscuro, 200 %, auditoría y TalkBack.

**`PracticalCaseCountdown`** (`Mobile.Core/PracticalCases/`, clase pura con `TimeProvider`; no conoce `IAppLifecycle`: el VM decide cuándo pausar). Envuelve un `QuestionStopwatch` más el tiempo previo:
- `Start(TimeSpan alreadySpent, int estimatedMinutes)`, `Pause()`, `Resume()`, `Reset()`, `TimeSpan Elapsed` (previo + medido), `TimeSpan Remaining` (puede ser negativo), `bool IsOvertime`.
- `string? CheckAnnouncement()`: devuelve el texto del aviso de 5 min o de fin la primera vez que se cruza, según las reglas de *Decisiones*; si no, `null`. Puro y testeable con `FakeTimeProvider`.
- Lo usan los dos VM. El tic de 1 s es un `ITimer` de `timeProvider.CreateTimer` que publica en el `SynchronizationContext`, como `MockExamViewModel.StartTimer`; solo corre con la cuenta atrás activa y la página visible.

**Supuesto de desarrollo** (`PracticalCaseViewModel` + `PracticalCasePage`):
- Constructor gana `IPracticalCaseClockStore` e `IAppLifecycle`.
- Al mostrar el supuesto (`ShowCase`): lee el reloj guardado (o tiempo 0 y el interruptor con la última elección) y arranca la medición.
- Propiedades: `IsCountdownEnabled` (interruptor, guarda la última elección), `CountdownLabel` («Cuenta atrás de 90 min»), `ClockText`, `ClockDescription`, `IsTimeLow` (≤ 5 min o tiempo de más), `TimeUpNotice` (aviso visible «Se acabó el tiempo. Puedes seguir escribiendo y enviar cuando quieras.»).
- Comando `ResetTimeCommand` («Reiniciar tiempo», `ConfirmAsync`): pone el tiempo a 0, limpia los avisos y guarda.
- Envío: `SubmitGradingRequest(answers, (int)Elapsed.TotalSeconds)`. Tras un 202 (donde hoy se borra el borrador) se borra también el reloj. Con 409/422/error, el reloj se conserva y sigue contando.
- Página: bajo la cabecera, una tarjeta con el `Switch` y su etiqueta; con la cuenta atrás activa, el reloj grande y «Reiniciar tiempo». El reloj sigue el estilo del de `MockExamPage` (tiempo bajo incluido).

**Supuesto tipo test** (`QuizViewModel` + `QuizPage`, solo con `IsPracticalCase` y `EstimatedMinutes > 0`):
- La misma tarjeta (interruptor, reloj, reiniciar) junto al bloque del enunciado. Id del reloj = `QuizId`.
- La medición es la del test entero (independiente del cronómetro por pregunta de la 0065, que no cambia).
- Al terminar el test: el resumen añade «Tiempo empleado: 48 min de 60» (o «… 1 h 12 min de 60 min: 12 min de más») y se borra el reloj. Si el test ya estaba terminado al abrirlo, no se muestra tiempo.

**Corrección** (`GradingViewModel` + `GradingPage`): con `TimeSpentSeconds` no nulo, una línea bajo la nota: «Tiempo empleado: 1 h 12 min de 90 min» o, si se pasó, «… de 90 min (22 min de más)». Sin `EstimatedMinutes` (> 0), solo «Tiempo empleado: 1 h 12 min». Menos de 1 min → «menos de 1 min».

**Textos** en `PracticalCaseTexts`, con tests: etiqueta del interruptor, reloj y tiempo de más, descripción accesible por minutos («Quedan 42 minutos», «Queda 1 minuto», «Llevas 3 minutos de más»), avisos («Quedan 5 minutos.», «Se acabó el tiempo.»), tiempo empleado y su comparación. El número y la unidad unidos con espacio de no separación (como `PaceFormat`).

Registra en `IOpoStudyApi`/`ApiJsonContext` lo que cambie y añade el store al contenedor de `MauiProgram`.

## Seguridad
- Única entrada nueva en la API: un entero de segundos, validado (no negativo) y normalizado con el tope.
- La autorización por recurso no cambia: el envío y la corrección ya se limitan al usuario del token.
- El reloj vive en las `Preferences` privadas de la app, con clave por uid: otro usuario del dispositivo no lo ve.
- No hacen falta secretos.

## Criterios de aceptación
- [x] La cuenta atrás se puede activar o no al empezar el supuesto (desarrollo y tipo test) y recuerda la última elección.
- [x] El reloj avisa (en pantalla y TalkBack) a los 5 minutos y al acabarse, una sola vez cada aviso; al acabarse no se bloquea nada y cuenta el tiempo de más.
- [x] El tiempo consumido se conserva al salir y volver (también tras cerrar la app); el tiempo en segundo plano no cuenta.
- [x] La corrección de un supuesto de desarrollo muestra el tiempo empleado frente a sus minutos; el resultado del tipo test, también.
- [x] El tiempo se guarda en `Grading.TimeSpentSeconds`; negativo → 400; más de 24 h → `null`; clientes que no lo envían siguen funcionando.
- [ ] TalkBack anuncia los avisos de tiempo sin interrumpir la escritura (el reloj no se lee en cada segundo).
- [ ] Tema claro y oscuro y fuente al 200 % verificados.
- [x] Glosario, roadmap (README y ADR) y CHANGELOG actualizados.

## Plan de tests
- **Unitarios Domain**: `GradingTimingTests` (`null`, 0, tope exacto, tope + 1 → `null`, negativo); `Grading.Submit` guarda el tiempo normalizado.
- **Integración**:
  - `POST gradings` con tiempo (se guarda y vuelve en el 202 y en `GET`), sin tiempo (`null`), por encima del tope (`null`) y negativo (400 en `timeSpentSeconds`).
  - `GradingResponse.EstimatedMinutes` igual al del supuesto.
  - `POST practical-cases/{id}/quizzes` y `GET quizzes/{id}` devuelven `EstimatedMinutes`.
- **Unitarios Mobile.Core**:
  - `PracticalCaseCountdown` con `FakeTimeProvider`: tiempo previo, pausa y reanudación, `Remaining` negativo, aviso de 5 min una vez, sin aviso de 5 min si el supuesto dura 5 o menos o si ya se había cruzado, aviso de fin una vez, reinicio.
  - `PreferencesPracticalCaseClockStore`: guarda y lee, clave por uid, sin sesión no guarda, JSON corrupto → `null` y borra, última elección.
  - `PracticalCaseViewModel`: restaura tiempo e interruptor; `OnDisappearing`/`Stopped` pausan y guardan; sin texto y sin cuenta atrás borra el reloj; el envío lleva los segundos; 202 borra el reloj y 409 lo conserva; anuncios; reinicio con confirmación.
  - `QuizViewModel` (supuesto tipo test): muestra la tarjeta solo en supuestos; mide el test entero; al terminar muestra el tiempo y borra el reloj.
  - `GradingViewModel`: línea de tiempo con y sin `EstimatedMinutes`, tiempo de más, menos de 1 min, sin tiempo.
  - `PracticalCaseTexts`: formatos de reloj, descripciones en singular y plural, tiempo de más.
  - Serialización de los DTOs cambiados.
- **Manual** (AppHost + emulador):
  - Supuesto de desarrollo con cuenta atrás: escribir, salir, cerrar la app, volver (el tiempo sigue donde estaba), mandar la app a segundo plano (no suma), enviar y ver el tiempo en la corrección.
  - Supuesto tipo test con cuenta atrás y su resultado.
  - Con un supuesto de pocos minutos (o el reloj manipulado en un build de depuración), ver el aviso de 5 min, el de fin y el tiempo de más.
  - Claro, oscuro, 200 %, auditoría y TalkBack (los avisos se oyen y el reloj no interrumpe).

## Decisiones de implementación
- El reloj es un VM reutilizable, `PracticalCaseClockViewModel` (Mobile.Core/ViewModels), que expone cada VM como `Clock` (no como propiedades sueltas de `PracticalCaseViewModel` y `QuizViewModel`). Une `PracticalCaseCountdown`, el `ITimer` de 1 s, el store, los avisos y `ResetTimeCommand`. Los VM solo deciden cuándo pausar y reanudar (`OnAppearingAsync`/`OnDisappearing`/`Stopped`/`Resumed`) y qué cuenta como progreso. En XAML lo muestra el control `PracticalCaseClockCard` (`Views/Controls`), con `BindingContext="{Binding Clock}"`, en las dos pantallas.
- El panel recibe el anunciador como callback en `Start` y no por constructor, para no capturar `announcer` dos veces en los VM (CS9107, error por `TreatWarningsAsErrors`).
- `PracticalCaseCountdown.AcknowledgeCrossed()` (no estaba en la spec) marca como hechos los avisos cuyo momento ya pasó. Se llama al cargar, al activar el interruptor a mitad y al reiniciar, así que activar la cuenta atrás con menos de 5 minutos no dice «Quedan 5 minutos» tarde.
- `IsOvertime` es `Remaining < 0`; el aviso de fin salta con `Remaining <= 0`. Si se salta de golpe por encima de las dos marcas, solo se dice el fin.
- La línea de tiempo usa el mismo formato en la corrección y en el resultado del test: «Tiempo empleado: 48 min de 60 min» y «… (12 min de más)», con `PracticalCaseTexts.TimeSpentLine`. La spec tenía dos variantes distintas para el test; se unifican. El «de más» solo sale si se pasa al menos 1 min.
- `PracticalCaseClockViewModel.Close()` borra el reloj, deja de medir y pone `IsAvailable = false` (la tarjeta desaparece al terminar el test). `Save()` no hace nada tras `Close()`.
- El texto del aviso visible de tiempo agotado en el test es «Se acabó el tiempo. Puedes seguir respondiendo cuando quieras.» (`TimeUpNoticeTest`); en el supuesto de desarrollo, el de la spec.
- Un fallo al guardar el reloj no se registra ni se propaga (`Save()` traga la excepción): es una comodidad y nunca debe estorbar al supuesto.
- La API valida el negativo en `SubmitGrading` con un mensaje propio («El tiempo empleado no puede ser negativo.»); no reutiliza `TimeSpentValidator`, que habla del tiempo de respuesta en milisegundos.
- `PracticalCasesEndpoints` ahora proyecta también `EstimatedMinutes` al crear el test de un supuesto.
- `ApiJsonContext` no cambia: los DTOs ya estaban registrados y solo ganan campos.
- Roadmap: el README y el ADR ya listan «cuenta atrás» en la v0.13.0, así que no cambian. Los criterios de TalkBack, claro/oscuro y 200 % quedan sin marcar hasta la revisión en el emulador.
