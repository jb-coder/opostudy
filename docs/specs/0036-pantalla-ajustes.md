# 0036 — Pantalla de ajustes

- **Issue:** #94
- **Milestone:** v0.5.0
- **Estado:** implementada

## Objetivo
Reunir en una pantalla de ajustes lo que hoy está repartido por el inicio (recordatorio, objetivo diario, cuenta y catálogo de estilos), dejar elegir cualquier hora para el recordatorio y recordar la oposición elegida entre sesiones para no pasar cada vez por la lista de oposiciones. Aplazado en la spec 0013.

## Alcance
**Incluye:**
- `SettingsPage` + `SettingsViewModel`, a la que se llega desde un botón «Ajustes» de la barra del inicio.
- Recordatorio diario con hora libre (`TimePicker`, horas y minutos). Desaparece la lista fija `AllowedTimes`.
- Objetivo diario: el cambio se hace en ajustes (mismo endpoint); la tarjeta del inicio solo muestra el progreso.
- Oposición elegida, guardada en el dispositivo y asociada al usuario.
- Cuenta: email, cerrar sesión y borrar cuenta (mismo comportamiento que hoy).
- Versión de la app.
- Catálogo de estilos (solo DEBUG) movido a ajustes.

**No incluye:**
- Elegir tema claro/oscuro a mano (sigue al sistema).
- Sincronizar ajustes entre dispositivos; ningún cambio en la API ni en la BD.
- Cambiar la zona horaria a mano.

## Diseño
### Dominio
Sin cambios en `OpoStudy.Domain`. Glosario del ADR 0001: Ajustes → `Settings`; Oposición elegida → `SelectedExam`.

### API
Sin endpoints nuevos. Se usan los existentes: `GET /exams`, `GET /me/streak` (objetivo actual en `StreakResponse`), `PUT /me/daily-goal`, `DELETE /me`.

### Datos
Sin cambios en BD. Preferencias locales (`IPreferencesStore`):
- Recordatorio: las claves de `PreferencesReminderStore` no cambian. Cualquier `TimeOnly` guardado es válido (las horas antiguas siguen valiendo); se guarda sin segundos.
- Oposición elegida: clave nueva `exam.selected` con JSON `{ "userId", "examId", "examName" }` (serializado con source generation, como el resto de la app, por el trimming).

### App
**Mobile.Core**
- `Reminders/ReminderSettings.cs`: quitar `AllowedTimes`. `ReminderService.ChangeTime` acepta cualquier hora y la trunca a minutos. Ajustar los tests que usaban `AllowedTimes`.
- `Exams/ISelectedExamStore` + `PreferencesSelectedExamStore` (registro singleton):
  - `SelectedExam? Find(string userId)`: `null` si no hay, si el JSON no se lee o si es de otro usuario.
  - `void Save(string userId, Guid examId, string examName)`.
  - `void Clear()`. (`Find`/`Save` y no `Get`/`Set`: CA1716.)
  - `public sealed record SelectedExam(Guid ExamId, string ExamName)`.
- `Services/IAppInfoProvider` con `string Version` y `string Build`; implementación MAUI en `OpoStudy.Mobile/Services` con `AppInfo.Current.VersionString` / `BuildString`.
- `ViewModels/DailyGoalChoices` (static): mueve `GoalChoices = [10, 20, 30, 50]` desde `HomeViewModel`.
- `SettingsViewModel` (hereda la base que usan las demás pantallas, con `IsBusy`/`ErrorMessage`). Al aparecer carga en paralelo `GET /exams` y `GET /me/streak`; sin conexión muestra lo local (recordatorio, cuenta, versión) y el mensaje de error habitual en las secciones que necesitan red.
  - **Estudio**
    - `Exams` (`ObservableCollection<ExamItem>`) + `SelectedExam`. Al cambiarla el usuario → `Save`. Si la guardada no está en la lista → se queda sin selección y se hace `Clear`. Cambios desde código no disparan el guardado (patrón `_suppress…` de `StatsViewModel`).
    - `DailyGoalText` («10 preguntas al día») + `ChangeDailyGoalCommand` (mismo diálogo `ChooseAsync` y `PUT /me/daily-goal` que hoy).
  - **Recordatorio** (visible solo si `reminders.IsSupported`): `ReminderEnabled` + `ToggleReminderCommand` + `ReminderNotice` (lógica idéntica a la actual de `HomeViewModel`, incluido el permiso denegado). `ReminderTime` (`TimeSpan`, para el `TimePicker`): al cambiarlo el usuario → `reminders.ChangeTime`; cambiarlo con el recordatorio desactivado solo guarda la hora. Texto de ayuda: «Te avisaremos a esa hora si no has cumplido el objetivo».
  - **Cuenta**: `Email` (de `IAuthService`), `SignOutCommand` y `DeleteAccountCommand`, movidos tal cual desde `HomeViewModel` (confirmación, orden API → Firebase → datos locales, `reminders.OnSignedOut()`, caso `CREDENTIAL_TOO_OLD_LOGIN_AGAIN`). Además, los dos hacen `selectedExams.Clear()`.
  - **Acerca de**: `VersionText` = `$"Versión {Version} ({Build})"`.
  - `OpenStyleGuideCommand` (la vista solo lo muestra en DEBUG, como hoy).
- `HomeViewModel`: se quitan el recordatorio, `ChangeDailyGoal`, `SignOut`, `DeleteAccount` y `OpenStyleGuide` (y las dependencias que dejen de usarse). Se añade `OpenSettingsCommand` → `Routes.Settings`. `StartQuizCommand`: si hay oposición elegida para `auth.UserId` → `Routes.Topics` con `QueryKeys.ExamId`/`ExamName`; si no → `Routes.Exams`. Al volver de ajustes, `OnAppearingAsync` ya recarga la racha (comprobar que el objetivo nuevo se ve).
- `ExamsViewModel.SelectExamAsync`: antes de navegar guarda la elección (`Save` con `auth.UserId`; si es `null`, no guarda).
- `TopicsViewModel`: si la carga de temas devuelve 404 (la oposición ya no existe), hace `Clear` de la oposición elegida y muestra «Esta oposición ya no está disponible. Elige otra en Ajustes o en la lista de oposiciones.»; la próxima vez «Hacer un test» abre la lista.
- `StatsViewModel.EnsureExamsAsync`: elige la oposición guardada si está en la lista; si no, la primera, como hoy. No guarda nada.
- `Navigation/Routes`: `Settings = "settings"`.

**Mobile**
- `Views/SettingsPage.xaml` (+ code-behind igual que las demás páginas), registrada en `AppShell.xaml.cs` y en DI (`MauiProgram`). Título «Ajustes». `ScrollView` con secciones con encabezado (estilos del sistema de diseño, spec 0032): Estudio (`Picker` «Oposición», fila objetivo + botón «Cambiar»), Recordatorio (`Switch` con `SemanticProperties.Description`, `TimePicker` con descripción «Hora del recordatorio», aviso), Cuenta (email, «Cerrar sesión», «Borrar cuenta» con el estilo destructivo existente), Desarrollo (solo `#if DEBUG`/`OnPlatform` como hoy: «Catálogo de estilos») y la versión al final en texto secundario.
- `HomePage.xaml`: `ToolbarItem` «Ajustes» (texto, sin icono) → `OpenSettingsCommand`. Se quitan la tarjeta del recordatorio, el botón «Cambiar objetivo», la sección de cuenta y el botón del catálogo de estilos.
- `Services/MauiAppInfoProvider` y registro de `IAppInfoProvider` y `ISelectedExamStore`.

## Seguridad
- Sin rutas nuevas en la API; las existentes ya autorizan por usuario.
- La oposición elegida no es sensible; se guarda con el `userId` y se ignora si es de otro usuario, y se borra al cerrar sesión o borrar la cuenta.
- Borrar la cuenta mantiene la confirmación y el orden actual (API antes que Firebase).

## Criterios de aceptación
- [x] Desde el inicio, «Ajustes» abre la pantalla; el inicio ya no tiene recordatorio, cambio de objetivo, cuenta ni catálogo de estilos.
- [x] El recordatorio se activa, desactiva y programa a cualquier hora y minuto desde ajustes; la hora se recuerda al volver a abrir la app; con el permiso denegado se ve el aviso.
- [x] El objetivo diario se cambia desde ajustes y el inicio lo refleja al volver.
- [x] La oposición elegida (en ajustes o en la lista de oposiciones) se recuerda entre sesiones: «Empezar test» va directo a sus temas y Estadísticas la muestra por defecto; si no hay ninguna, se abre la lista de oposiciones.
- [x] Cerrar sesión y borrar la cuenta están en ajustes, funcionan como antes y olvidan la oposición elegida.
- [x] Ajustes muestra la versión y el build de la app.
- [x] Revisión visual con capturas en claro y oscuro de ajustes (con el recordatorio activado) y del inicio, con auditoría de accesibilidad. Build sin warnings (backend y `net10.0-android`).

## Plan de tests
- Unitarios (`OpoStudy.Mobile.Core.Tests`):
  - `PreferencesSelectedExamStoreTests`: guarda y lee; otro usuario → `null`; JSON corrupto → `null`; `Clear`.
  - `SettingsViewModelTests`: carga oposiciones y marca la guardada; la guardada que ya no existe se olvida; elegir guarda; el objetivo se cambia con la API y actualiza la instantánea del recordatorio; hora del recordatorio libre (p. ej. 07:45) llega al servicio; toggle con permiso denegado muestra aviso; cerrar sesión y borrar cuenta (los tests que hoy están en `HomeViewModelTests`, movidos) y olvidan la oposición; texto de la versión; sin conexión muestra lo local.
  - `HomeViewModelTests`: «Empezar test» con oposición guardada → temas; sin ella o de otro usuario → lista; «Ajustes» navega.
  - `ExamsViewModel`: elegir guarda la oposición. `StatsViewModel`: usa la guardada. `TopicsViewModel`: 404 olvida la oposición elegida y muestra el aviso.
  - `ReminderService`: `ChangeTime` acepta cualquier hora y trunca los segundos.
- Integración: no aplica (sin cambios en la API).
- Manual: skill `maui-ui` en el emulador, claro y oscuro: ajustes, el `TimePicker`, el inicio sin las secciones movidas, «Empezar test» directo a temas, y auditoría a11y.
