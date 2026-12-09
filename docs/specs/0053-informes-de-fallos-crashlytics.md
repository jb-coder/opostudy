# 0053 — Informes de fallos de la app con Firebase Crashlytics

- **Issue:** #170
- **Milestone:** v0.9.0
- **Estado:** implementada

## Objetivo
Hoy un cierre inesperado de la app en el móvil no deja rastro: no hay manejador global de excepciones ni informes. Se integra Firebase Crashlytics en Android (gratuito) para recibir los fallos fatales y los errores inesperados ya gestionados, con traza legible y sin datos personales. El usuario puede desactivarlo en Ajustes.

## Alcance
**Incluye:**
- SDK nativo de Crashlytics en Android, activo solo en builds Release que llevan `google-services.json`.
- Fallos fatales: excepciones Java no controladas (las captura el SDK) y excepciones .NET no controladas, reenviadas al manejador de Java.
- No fatales: `TaskScheduler.UnobservedTaskException` y las excepciones que `ApiErrorMessages` no sabe clasificar (las que acaban en «Ha ocurrido un error inesperado»).
- Uid de Firebase como identificador de usuario. La versión la añade el SDK (`versionName` y `versionCode`).
- Interruptor «Enviar informes de fallos» en Ajustes, activado por defecto.
- Build de prueba local con un botón «Forzar fallo» (solo con `-p:CrashTest=true`).

**No incluye:**
- Google Analytics ni breadcrumbs (Crashlytics funciona sin Analytics y no se añade).
- Crashlytics NDK (fallos nativos de C/C++), iOS y subida de símbolos o mapping de R8.
- Logs personalizados (`Log`) ni claves personalizadas con contenido de la app.
- Política de privacidad y formulario de seguridad de datos de Play Store: van con v1.0.0. Esta spec deja anotado qué se recoge (ver Seguridad).

## Diseño
### Dominio
Sin cambios. «Informe de fallos» es un término técnico, no del dominio: no va al glosario.

### API
Sin cambios.

### Datos
Sin cambios en el backend. En la app, una preferencia nueva: clave `crash_reports.enabled` (bool, por defecto `true`) en `IPreferencesStore`.

### App
**Abstracción (Mobile.Core, `Diagnostics/`):**
```csharp
public interface ICrashReporter
{
    bool IsAvailable { get; }                // false en Debug o sin google-services.json
    void SetCollectionEnabled(bool enabled); // false también borra los informes pendientes
    void SetUserId(string? userId);          // null → "" (borra el id)
    void RecordNonFatal(Exception exception);
}
```
- `NullCrashReporter` (no hace nada, `IsAvailable = false`) para Debug, tests y plataformas sin implementación.
- `ICrashReportSettings` / `PreferencesCrashReportSettings` sobre `IPreferencesStore`: `bool Enabled { get; set; }`. Un valor corrupto se trata como `true`, igual que en `PreferencesReminderStore`.
- `CrashReportingService` (singleton) aplica la preferencia al arrancar (`SetCollectionEnabled(settings.Enabled)`) y al cambiarla desde Ajustes.

**No fatales desde `ApiErrorMessages`:** es estática y tiene 44 llamadas, así que no se le inyecta nada. Se añade un gancho estático:
```csharp
public static event Action<Exception>? UnexpectedErrorObserved;
```
Se lanza en `From(exception)` solo cuando la clasificación es `null` (resultado `Unexpected`) y la excepción no es `OperationCanceledException` (un usuario que sale de una pantalla no es un fallo). `MauiProgram` lo suscribe a `ICrashReporter.RecordNonFatal`. Los errores ya clasificados (sin red, timeout, 4xx/5xx, Firebase Auth) no se envían: o son esperables o ya los registra la API.

**Usuario:** `AuthService` recibe `ICrashReporter` por DI y llama a `SetUserId(uid)` cada vez que fija una sesión (inicio de sesión y sesión restaurada al arrancar) y a `SetUserId(null)` en `ClearSession` (cerrar sesión, sesión caducada y cuenta borrada). El uid sale de `IdTokenClaims.ReadUserId`. Nunca el correo ni el nombre.

**Implementación Android (`Platforms/Android/Diagnostics/`):**
- `AndroidCrashReporter : ICrashReporter` sobre `Firebase.Crashlytics.FirebaseCrashlytics.Instance`. `IsAvailable` = `FirebaseApp.GetApps(context).Count > 0`. Si no hay `FirebaseApp`, se comporta como el nulo y nunca toca `FirebaseCrashlytics.Instance`, que lanzaría `IllegalStateException`. `RecordNonFatal` usa `Java.Lang.Throwable.FromException(ex)`: desde .NET 8, `JavaProxyThrowable` traduce los frames gestionados a `StackTraceElement`, y por eso la traza es legible (tipo y método; sin números de línea en Release, es aceptable). Si la recolección está desactivada, no hace nada.
- Registro en `MauiProgram`: `#if ANDROID && !DEBUG` → `AndroidCrashReporter`; si no, `NullCrashReporter`.
- **Fatales .NET:** no hace falta código propio. El runtime de .NET para Android ya pasa las excepciones .NET no controladas al manejador de Java por defecto, que es el de Crashlytics, como `JavaProxyThrowable`; Crashlytics las guarda como fatales y encadena con el de Android, que cierra la app. En `MainApplication.OnCreate`, solo en Release y si `IsAvailable`, se suscribe únicamente `TaskScheduler.UnobservedTaskException` → `RecordNonFatal` (no cierra la app). No se toca `AndroidEnvironment.UnhandledExceptionRaiser`.

**Build (`OpoStudy.Mobile.csproj` y `Directory.Packages.props`):**
- Paquete `Xamarin.Firebase.Crashlytics` (121.0.1 o la última estable con `net10.0-android`), en el `ItemGroup` condicionado a Android. Versión en CPM.
- `<GoogleServicesJson Include="$(GoogleServicesFile)" />` solo si `'$(Configuration)' == 'Release'` y el fichero existe. Genera los recursos (`google_app_id`…) con los que `FirebaseInitProvider` inicializa `FirebaseApp`. El `EmbeddedResource` actual se queda como está (lo usa el cliente REST de Auth).
- Debug y la CI (`-c Debug`, sin secrets) no procesan `google-services.json` → no hay `FirebaseApp` → `NullCrashReporter`. La CI no cambia.
- `AndroidManifest.xml`: `<meta-data android:name="firebase_crashlytics_collection_enabled" android:value="false" />`. Así no se envía nada hasta que la app decida según la preferencia.
- **Build ID:** sin el plugin de Gradle, Crashlytics puede abortar al arrancar con «The Crashlytics build ID is missing». Si pasa, se añade el string resource `com.google.firebase.crashlytics.mapping_file_id` (valor fijo, p. ej. `none`; no se suben mappings) en `Platforms/Android/Resources/values/`. Se comprueba en la prueba manual en Release y se documenta en el PR lo que hizo falta.
- **Fallo de prueba:** con `-p:CrashTest=true` se define la constante `CRASH_TEST`. Con ella, Ajustes muestra un botón «Forzar fallo» que lanza `InvalidOperationException("Crash test")`. Los botones se añaden desde `SettingsPage.xaml.cs` bajo `#if CRASH_TEST` con manejadores de clic, porque la constante solo existe en el proyecto Mobile (Mobile.Core no la recibe). Sin la propiedad, ni el botón ni el código llegan al APK.

**Ajustes (`SettingsViewModel` + `SettingsPage`):**
- Sección «Privacidad», después de la de recordatorio y siguiendo el patrón de su fila con `Switch`: título «Enviar informes de fallos» y texto secundario «Si la app se cierra de forma inesperada, envía un informe técnico (qué ha fallado, la versión de la app y el modelo del móvil) para poder arreglarlo.»
- `CrashReportsEnabled` (bool) se inicializa desde `ICrashReportSettings`. Al cambiar: guarda la preferencia y llama a `CrashReportingService` para que lo aplique.
- Visible también en Debug (no hace nada) para poder revisar la pantalla en el emulador.

## Seguridad
- **Qué se envía:** traza de la excepción (tipos, métodos y mensaje), uid de Firebase, versión de la app, modelo y versión de Android, y el Firebase Installation ID. No se envían correo, nombre, token, respuestas, texto de supuestos ni logs.
- **Mensajes de excepción:** los no fatales solo salen de errores sin clasificar. Ninguno de los tipos clasificados (ProblemDetails, Firebase Auth con el correo en el contexto) se envía. Prohibido añadir `Log`/`SetCustomKey` con datos de la app.
- **Consentimiento:** activado por defecto, con opción de desactivarlo. Al desactivarlo, `SetCrashlyticsCollectionEnabled(false)` y `DeleteUnsentReports()`.
- **Secretos:** ninguno nuevo. `google-services.json` sigue sin versionarse (lo escribe `release.yml` desde `GOOGLE_SERVICES_JSON_BASE64`). La API key de Firebase no es secreta, pero sigue pendiente restringirla (#100).
- **Consola:** Crashlytics se habilita una vez en la consola de Firebase del proyecto (paso manual del usuario).

## Criterios de aceptación
- [x] Un fallo forzado (build Release local con `-p:CrashTest=true`) aparece en la consola de Crashlytics como fatal, con frames gestionados legibles (`SettingsViewModel…`), el uid como User ID y la versión correcta.
- [x] Un error inesperado gestionado aparece como no fatal. Los errores sin red o timeout no aparecen.
- [x] Con «Enviar informes de fallos» desactivado, un fallo forzado no llega a la consola, ni siquiera al reabrir la app.
- [x] Los informes no contienen correo, nombre ni contenido del usuario.
- [x] Debug y la CI compilan y arrancan sin `google-services.json`, y en Debug nunca se inicializa Crashlytics.
- [x] Una build Release normal (sin `CrashTest`) no contiene el botón «Forzar fallo».

## Plan de tests
- **Unitarios (Mobile.Core.Tests):**
  - `ApiErrorMessages`: `UnexpectedErrorObserved` se lanza con una excepción sin clasificar y no se lanza con `HttpRequestException`, `TaskCanceledException`, `OperationCanceledException`, `ApiException` ni `FirebaseAuthException`. Estos tests van en una colección no paralela porque el evento es estático, y se desuscriben siempre.
  - `PreferencesCrashReportSettings`: `true` por defecto, guarda `false`, un valor corrupto da `true`.
  - `CrashReportingService`: aplica la preferencia al arrancar y al cambiar.
  - `AuthService`: `SetUserId(uid)` al iniciar sesión y al restaurar la sesión, y `SetUserId(null)` al cerrar sesión o al caducar la sesión (fake de `ICrashReporter`).
  - `SettingsViewModel`: `CrashReportsEnabled` refleja la preferencia y, al cambiarlo, la guarda y la aplica.
- **Integración:** no aplica (no hay cambios en la API).
- **Manual:**
  - Build Release local con `google-services.json` y `-p:CrashTest=true` en el emulador: fatal, no fatal y desactivado, revisando la consola.
  - Build Debug: la app arranca y el logcat no muestra inicialización de Crashlytics.
  - Ajustes en tema claro y oscuro, al 200 % y con TalkBack en el interruptor.

## Decisiones de implementación
- **`minSdk` de 21 a 24 (Android 7.0).** Las dependencias de Crashlytics `androidx.tracing` (23) y `androidx.datastore` (24) lo exigen. Decisión del usuario (2026-12-06): los móviles con Android 5.0-6.0 dejan de poder instalar la app. Hay que indicarlo en el CHANGELOG de v0.9.0.
- **Versiones transitivas fijadas en `Directory.Packages.props`** (NU1608 al restaurar): `Xamarin.AndroidX.Collection.Ktx`, `Fragment.Ktx`, `Lifecycle.LiveData`, `Lifecycle.LiveData.Core.Ktx` y `Lifecycle.Process`.
- **El build ID (`com.google.firebase.crashlytics.mapping_file_id` = `none`) se añade desde el principio**, sin esperar a ver si la app aborta.
- **`AndroidCrashReporter` guarda el estado de activación en un campo estático**, porque `MainApplication` usa su propia instancia para `UnobservedTaskException` y la preferencia tiene que aplicarse a todo el proceso.
- **Sin reenvío desde `AppDomain.UnhandledException`.** La primera versión reenviaba las excepciones al manejador de Java y en el emulador cada fallo se registraba dos veces, porque el runtime ya lo hace. Se quitó.
- **API key de Firebase:** sus restricciones de API tienen que incluir **Firebase Installations API** y **Firebase Crashlytics API**, además de Identity Toolkit y Token Service. Sin ellas, Firebase Installations responde 403 y Crashlytics no envía nada. Configurado el 2026-12-09. Las restricciones por app Android siguen pendientes (#100), porque el login por REST no envía `X-Android-Package` ni `X-Android-Cert`.
- **La build `CrashTest` también tiene «Forzar error no fatal»**, que pasa una `InvalidOperationException` por `ApiErrorMessages.From`, el mismo camino que un error inesperado real.
