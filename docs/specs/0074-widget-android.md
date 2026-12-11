# 0074 — Widget de Android con racha y repasos pendientes

- **Issue:** #202
- **Milestone:** v0.13.0
- **Estado:** implementada

## Objetivo
Ver de un vistazo, sin abrir la app, la racha, si el objetivo de hoy está cumplido y cuántos repasos tocan. Al tocar el widget se abre la sesión «Estudiar hoy» (spec 0063). El widget solo lee datos locales: no hace llamadas de red ni usa el token.

## Alcance
**Incluye:**
- Widget nativo (`AppWidgetProvider`) de 3×1 celdas, redimensionable en horizontal.
- Racha, estado del objetivo (`3/10` o «cumplido») y repasos pendientes del examen seleccionado.
- Actualización al responder (ya se guarda la copia local del progreso), al terminar un test, al volver a Inicio y cada 3 h para reflejar el cambio de día.
- Tocarlo abre «Estudiar hoy». Sin sesión iniciada abre la app normal.
- Tema claro y oscuro del sistema y descripción accesible.

**No incluye:**
- Widgets de varios tamaños o configurables, ni Material You (colores dinámicos).
- Sincronización en segundo plano (WorkManager) ni llamadas de red desde el widget.
- iOS y Windows: usan una implementación nula.

## Diseño
### Dominio
Sin cambios en `OpoStudy.Domain`. Glosario del ADR: añadir «Widget de estudio → `StudyWidget`».

Fuentes locales (ya existen o se añaden en Mobile.Core):
- **Progreso:** `ReminderSnapshot(Date, AnsweredToday, DailyGoal, GoalMetToday, CurrentStreak)`, que guarda `ReminderService` (`UpdateFromStreak` en Inicio y Ajustes, `UpdateFromProgress` tras cada respuesta en `QuizViewModel` y `FlashcardsViewModel`) y que borra `OnSignedOut`. Se reutiliza tal cual.
- **Repasos:** nuevo `DueReviewsSnapshot(DateOnly Date, int Count, Guid ExamId)`, JSON en `IPreferencesStore` con la clave `widget.due-reviews` (con contexto `JsonSerializerContext` propio, igual que `ReminderJsonContext`).

Reglas de `StudyWidgetContent.For(ReminderSnapshot? progress, DueReviewsSnapshot? due, DateOnly today)` (función pura en `Mobile.Core/Widgets/`). Devuelve `StudyWidgetContent(bool SignedIn, string Streak, string Goal, bool GoalMet, string Reviews, string ReviewsLabel, string Description)`:

| Caso | Racha | Objetivo | Repasos |
|---|---|---|---|
| `progress` nulo (sin sesión o sin datos) | `SignedIn=false`: el widget muestra «Abre OpoStudy para empezar» | — | — |
| `progress.Date == today` | `CurrentStreak` | `GoalMetToday` → «Hecho» o `AnsweredToday/DailyGoal` | ver abajo |
| `progress.Date == today-1`, `GoalMetToday` y racha > 0 | `CurrentStreak` (sigue viva hoy) | `0/DailyGoal`, no cumplido | ver abajo |
| Otro caso (más antiguo o ayer sin cumplir) | `0` | `0/DailyGoal`, no cumplido | ver abajo |

- Repasos: valor `N` si `due` no es nulo y `due.Date == today` (etiqueta «repaso» con 1 y «repasos» en el resto). En otro caso, «—». No se estima.
- Racha: valor «N días» («1 día»). Etiquetas fijas «racha» y «hoy» en `strings.xml`; cada columna es valor en una línea (autosize 12-20sp) y etiqueta corta.
- `Description` (TalkBack), en una frase: «Racha de 12 días. Objetivo de hoy: 3 de 10 preguntas. 7 repasos pendientes. Toca para estudiar hoy.» Con el objetivo cumplido: «Objetivo de hoy cumplido.» Sin sesión: «OpoStudy. Toca para abrir la app.»
- Números con `CultureInfo.InvariantCulture`, como en `ReminderMessages`.

### API
Sin endpoints nuevos. Se reutiliza `GET /api/v1/reviews/due` (`DueReviewSummaryResponse`) al terminar un test.

### Datos
Sin cambios en la BD. Solo la clave local `widget.due-reviews`.

### App
**Mobile.Core (`Widgets/`):**
- `IStudyWidgetUpdater { void RequestUpdate(); }`: pide al sistema que repinte el widget. Implementación nula para otras plataformas y para tests.
- `StudyWidgetService(IReminderStore, IPreferencesStore, IStudyWidgetUpdater, TimeProvider)`, singleton:
  - `SaveDueReviews(Guid examId, int count)`: guarda `DueReviewsSnapshot(today, count, examId)` y llama a `RequestUpdate()`.
  - `Refresh()`: solo `RequestUpdate()`.
  - `OnSignedOut()`: borra `widget.due-reviews` y llama a `RequestUpdate()`.
  - `GetContent()`: `StudyWidgetContent.For(store.GetSnapshot(), due, today)`. El «hoy» se calcula como en `ReminderService` (zona local).
- `ReminderService` recibe `StudyWidgetService` y llama a `widget.Refresh()` después de cada `SaveSnapshot` (`UpdateFromStreak`, `UpdateFromProgress`) y a `widget.OnSignedOut()` en `OnSignedOut`. Así todos los cierres de sesión existentes (Ajustes, `SessionExpiredHandler`) limpian el widget sin tocarlos.
- `HomeViewModel.ApplyDailySession`: si hay sesión, `widget.SaveDueReviews(session.ExamId, session.DueCount)`. Vale para la ruta online y la offline (`DailySessionStore`).
- `QuizViewModel`: al pasar a `IsFinished = true`, sin esperar y sin bloquear la UI, `GetDueReviewsAsync` y `widget.UpdateDueReviews(summary)`. El servicio no hace nada si no hay snapshot de progreso (sesión cerrada) o de repasos con examen; si no, guarda el `Count` del `ExamId` del snapshot (0 si no aparece en `Exams`), así que nunca se usa un examen distinto del que muestra el widget. Cualquier excepción (sin red, 401…) se ignora y se registra con `LoggerMessage`.
- **Acción de arranque:** `LaunchActionQueue` (singleton en `Navigation/`), con `enum LaunchAction { DailySession }`, `Request(LaunchAction)` y `TryTake(out LaunchAction)`. Guarda la hora con `TimeProvider`, y `TryTake` descarta una acción con más de 30 s.
- `HomeViewModel.OnAppearingAsync`: después de la carga normal, si `TryTake` devuelve `DailySession`, hay sesión y hay examen seleccionado, llama a `StartDailySessionAsync`. Si no, la acción se descarta y se queda en Inicio.

**Mobile (Android, `Platforms/Android/Widgets/`):**
- `StudyWidgetProvider : AppWidgetProvider` con `[BroadcastReceiver(Exported = true, Label = "@string/study_widget_label")]`, `[IntentFilter([AppWidgetManager.ActionAppwidgetUpdate])]` y `[MetaData(AppWidgetManager.MetaDataAppwidgetProvider, Resource = "@xml/study_widget_info")]`. `OnUpdate` obtiene `StudyWidgetService` de `IPlatformApplication.Current.Services`, igual que `ReminderReceiver`, y pinta `RemoteViews` para cada id:
  - Textos con `SetTextViewText`. El icono de objetivo cumplido o pendiente se cambia con `SetViewVisibility`.
  - `SetContentDescription` en la raíz con `Description`.
  - Clic en la raíz: `PendingIntent.GetActivity` a `MainActivity` con el extra `opostudy.launch = "daily-session"` (solo si `SignedIn`), flags `NewTask | ClearTop` y `Immutable | UpdateCurrent`.
- `AndroidStudyWidgetUpdater : IStudyWidgetUpdater`: obtiene los ids con `AppWidgetManager.GetAppWidgetIds(new ComponentName(context, Java.Lang.Class.FromType(typeof(StudyWidgetProvider))))` y, si hay alguno, envía `ActionAppwidgetUpdate` con `ExtraAppwidgetIds`. Si no hay widgets, no hace nada. Se registra en `MauiProgram` con `#if ANDROID`, igual que `IReminderScheduler`.
- `MainActivity`: en `OnCreate` y `OnNewIntent` lee el extra, lo quita del intent y llama a `LaunchActionQueue.Request(DailySession)`.
  - En `OnNewIntent` (app ya abierta), si `Shell.Current` existe y su `Navigation.NavigationStack.Count <= 1` (no hay un test ni otra página apilada), navega a `Routes.Root(Routes.Home)` en el hilo principal. Si hay una página apilada, descarta la acción con `TryTake` y solo trae la app al frente, para no abandonar un test a medias.
  - En arranque en frío, el flujo normal (`Startup` → `Home`) consume la acción.
- Recursos:
  - `Resources/xml/study_widget_info.xml`: `minWidth="180dp"`, `minHeight="40dp"`, `targetCellWidth="3"`, `targetCellHeight="1"`, `resizeMode="horizontal"`, `updatePeriodMillis="10800000"` (3 h, solo lee local), `widgetCategory="home_screen"`, `initialLayout` y `previewLayout="@layout/study_widget"`, `description="@string/study_widget_description"`.
  - `Resources/layout/study_widget.xml`: `LinearLayout` horizontal con tres bloques (racha, objetivo, repasos). Número grande (20sp, negrita) y etiqueta debajo (12sp). Fondo `@drawable/study_widget_background` (forma con esquinas de 16dp) y padding de 12dp. Usa solo vistas admitidas por `RemoteViews` (`LinearLayout`, `TextView`, `ImageView`).
  - Colores en `values/colors.xml` y `values-night/colors.xml`: `widget_surface` (#FFFFFF / #191C23), `widget_on_surface` (#151922 / #E6E8EE), `widget_on_surface_variant` (#4A5163 / #AEB4C2), `widget_primary` (#2447C9 / #A8BBFF) y `widget_success` (#17793F / #7DD89D). El launcher resuelve `values-night` con el tema del sistema.
  - `values/strings.xml` (nuevo si no existe): `study_widget_label` = «OpoStudy: estudiar hoy» y `study_widget_description` = «Racha, objetivo de hoy y repasos pendientes».

## Seguridad
- El widget no tiene token ni hace llamadas de red. Solo muestra contadores, sin preguntas, correo ni nombre.
- Al cerrar sesión, expirar la sesión o borrar la cuenta se limpian los dos snapshots y el widget pasa a «Abre OpoStudy para empezar».
- El provider se exporta porque lo exige el launcher. El `PendingIntent` es inmutable y explícito (`MainActivity`). `MainActivity` solo acepta el valor `daily-session` del extra e ignora el resto.
- No hacen falta secretos.

## Criterios de aceptación
- [ ] El widget aparece en el selector con nombre, descripción y vista previa, y muestra racha, objetivo (`n/m` o «Hecho») y repasos pendientes del examen seleccionado.
- [ ] Al responder una pregunta el objetivo y la racha se actualizan en el widget sin abrir Inicio.
- [ ] Al terminar un test se actualiza el número de repasos (con red). Sin red se mantiene el último valor del día.
- [ ] Al cambiar de día, en 3 h como mucho, el objetivo vuelve a `0/m`, la racha sigue la regla de la tabla y los repasos muestran «—» hasta abrir la app.
- [ ] Al tocarlo con sesión se abre la sesión «Estudiar hoy». Con un test abierto solo se trae la app al frente. Sin sesión se abre la app.
- [ ] Al cerrar sesión el widget muestra «Abre OpoStudy para empezar».
- [ ] TalkBack lee la descripción completa y se ve bien en claro y oscuro.
- [ ] Glosario, CHANGELOG y roadmap actualizados.

## Plan de tests
- Unitarios (`OpoStudy.Mobile.Core.Tests`):
  - `StudyWidgetContentTests`: sin snapshot, hoy cumplido, hoy pendiente, ayer cumplido (racha viva), ayer sin cumplir (racha 0), snapshot antiguo, repasos de hoy (0, 1 y n), repasos de otro día («—») y textos de `Description`.
  - `StudyWidgetServiceTests`: `UpdateDueReviews` (sin progreso, sin snapshot de repasos, examen ausente y presente); `SaveDueReviews` guarda con la fecha de hoy y pide repintar, y `OnSignedOut` borra y pide repintar (con un `IStudyWidgetUpdater` falso que cuenta las llamadas).
  - `ReminderServiceTests`: `UpdateFromStreak`, `UpdateFromProgress` y `OnSignedOut` piden repintar el widget.
  - `LaunchActionQueueTests`: `TryTake` devuelve la acción una sola vez y descarta las de más de 30 s (`FakeTimeProvider`).
  - `HomeViewModelTests`: con la acción pendiente y examen seleccionado inicia la sesión diaria. Sin examen no la inicia y la consume. `ApplyDailySession` guarda los repasos.
  - `QuizViewModelTests`: al terminar guarda el `Count` del examen. Si `GetDueReviewsAsync` falla no rompe el final del test.
- Integración: no aplica (sin API nueva).
- Manual (emulador, skill `maui-ui`): añadir el widget, responder, terminar un test, tocar el widget (app cerrada, en Inicio y con un test abierto), cerrar sesión, tema claro y oscuro, tamaño de fuente al 200 % y TalkBack. Capturas por adb.
