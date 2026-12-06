# 0052 — Aviso de versión nueva y versión mínima de la app

- **Issue:** #169
- **Milestone:** v0.9.0
- **Estado:** lista

## Objetivo
El APK se instala desde GitHub Releases y no se actualiza solo. Si la API cambia un contrato, las instalaciones antiguas fallan sin explicación. La API publica por configuración la versión mínima admitida y la última versión de la app; al arrancar, la app bloquea si está por debajo de la mínima y avisa (descartable) si está por debajo de la última. Sin red, nunca bloquea.

## Alcance
**Incluye:**
- Endpoint anónimo `GET /api/v1/app-version` que devuelve versión mínima, última versión y enlace de descarga, leídos de configuración (`AppVersion`), validados al arrancar.
- Comprobación en el arranque de la app (`StartupViewModel`), con tiempo de espera corto.
- Pantalla de bloqueo «Actualización necesaria» con botón que abre el enlace de descarga.
- Aviso descartable en Inicio («Hay una versión nueva»), que no vuelve a salir para esa misma versión una vez descartado.
- Abstracción para abrir enlaces externos en `Mobile.Core`.

**No incluye:**
- Descarga o instalación automática del APK (ni `REQUEST_INSTALL_PACKAGES`).
- Comprobación al volver del segundo plano: solo al arrancar.
- Versiones distintas por plataforma (de momento solo Android; el contrato no lleva plataforma).
- Rellenar los valores en el VPS: lo hará el despliegue (#100) con variables de entorno `AppVersion__*`.
- Cambiar `GET /api/v1/version` (sigue devolviendo la versión de la API).

## Diseño
### Dominio
Comparación de versiones en `Mobile.Core` (pura, sin MAUI), p. ej. `Mobile.Core/Updates/AppVersionPolicy.cs`:

```csharp
public enum UpdateRequirement { None, Recommended, Required }

public static UpdateRequirement Evaluate(string currentVersion, string minimumVersion, string latestVersion);
```

Reglas:
- Se compara `Major.Minor.Patch` con `System.Version`. Antes de parsear se descarta todo lo que vaya desde el primer `-` o `+` (`0.9.0-rc.1` → `0.9.0`). Los componentes que falten cuentan como 0 (`1.2` = `1.2.0`).
- `current < minimum` → `Required`; si no, `current < latest` → `Recommended`; si no, `None`.
- Si alguna de las tres no se puede parsear → `None` (nunca bloquear por un dato raro).

### API
| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| GET | `/api/v1/app-version` | Anónima | — → `AppVersionResponse` |

- DTO en `OpoStudy.Contracts/SystemInfo/AppVersionResponse.cs`: `public sealed record AppVersionResponse(string MinimumVersion, string LatestVersion, Uri DownloadUrl);`. Añádelo a `ApiJsonContext` de la app.
- Endpoint en `Features/SystemInfo/SystemInfoEndpoints.cs` (junto a `/version`): `.WithName("GetAppVersion")`, `.WithTags("SystemInfo")`, `.AllowAnonymous()`. Devuelve los valores de `IOptionsMonitor<AppVersionOptions>.CurrentValue` (un cambio en `appsettings.json` se recoge sin reiniciar; las variables de entorno `AppVersion__*` del VPS solo se leen al arrancar, así que cambiarlas exige recrear el contenedor, sin desplegar código nuevo). Anónimo porque una app bloqueada puede no ser capaz ya de iniciar sesión.
- Opciones `AppVersionOptions` (sección `AppVersion`) en `src/OpoStudy.Api/Features/SystemInfo/`, registradas con `AddOptions<>().Bind(...).ValidateOnStart()` y un `IValidateOptions<AppVersionOptions>` (mismo patrón que `GradingOptions`):
  - `MinimumVersion` y `LatestVersion`: obligatorias, formato `X.Y.Z` (enteros no negativos, sin sufijos), y `MinimumVersion <= LatestVersion`.
  - `DownloadUrl`: obligatoria, URL absoluta `https`.
- Valores por defecto en `src/OpoStudy.Api/appsettings.json`:
  ```json
  "AppVersion": {
    "MinimumVersion": "0.0.0",
    "LatestVersion": "0.0.0",
    "DownloadUrl": "https://github.com/jb-coder/opostudy/releases"
  }
  ```
  `0.0.0` = sin bloqueo ni aviso. El enlace va a la lista de releases y no a `/releases/latest`, porque las 0.x se publican como pre-release y `latest` no las incluye.

### Datos
Sin cambios en la base de datos.

### App
**Refit:** en `IOpoStudyApi`, `[Get("/api/v1/app-version")] Task<AppVersionResponse> GetAppVersionAsync(CancellationToken cancellationToken);`.

**Servicio de comprobación** (`Mobile.Core/Updates/`):
- `IAppUpdateService` (singleton) con:
  - `Task<UpdateRequirement> CheckAsync(CancellationToken)`: llama a `GetAppVersionAsync` con un tiempo máximo de **5 s** (CTS enlazado), evalúa contra `IAppInfoProvider.Version` y guarda el resultado. Cualquier excepción (sin red, timeout, 5xx, JSON inválido) se registra con `LoggerMessage` y devuelve `None`. Si cancela el token del llamante, propaga la cancelación.
  - Propiedades con el último resultado: `Requirement`, `LatestVersion`, `DownloadUrl`.
  - `bool ShouldShowUpdateNotice`: `Requirement == Recommended` y `LatestVersion` distinta de la versión descartada.
  - `void DismissUpdateNotice()`: guarda `LatestVersion` en preferencias (clave `update.dismissedVersion`) usando la abstracción de preferencias que ya use la app (la de `ISelectedExamStore` o equivalente).
- `IExternalLinkOpener` en `Mobile.Core/Services/` con `Task OpenAsync(Uri uri)`; implementación MAUI en `src/OpoStudy.Mobile/Services/` con `Browser.Default.OpenAsync(uri, BrowserLaunchMode.External)`. Si falla, el ViewModel muestra «No se ha podido abrir el enlace de descarga.» en `ErrorMessage`.

**Arranque (`StartupViewModel`):** primero `CheckAsync`; si es `Required`, navega a `Routes.Root(Routes.UpdateRequired)` sin restaurar sesión; si no, sigue como hoy (restaurar sesión → Home o Login).

**Pantalla `UpdateRequiredPage` + `UpdateRequiredViewModel`** (ruta `update-required`, raíz de Shell, sin barra de navegación ni botón atrás; atrás en Android sale de la app como en cualquier raíz):
- Título (Heading nivel 1): «Actualización necesaria».
- Texto: «Esta versión de OpoStudy ({actual}) ya no es compatible. Descarga la versión {última} para seguir estudiando.»
- Botón principal «Descargar actualización» → `IExternalLinkOpener.OpenAsync(DownloadUrl)`.
- Sigue el sistema de diseño (skill `maui-ui`): tokens y estilos existentes, sin emojis ni colores sueltos, legible a 200 % y con TalkBack.

**Aviso en Inicio (`HomeViewModel` + `HomePage.xaml`):**
- `ShowUpdateNotice` (de `IAppUpdateService.ShouldShowUpdateNotice`, leído en `OnAppearingAsync`) y `UpdateNoticeText` = «Hay una versión nueva de OpoStudy ({última}).».
- Comandos `DownloadUpdateCommand` (abre el enlace) y `DismissUpdateNoticeCommand` (llama a `DismissUpdateNotice` y oculta el aviso).
- Ubicación: arriba, junto a los otros avisos (`OfflineBanner`). Hace falta un aviso con dos acciones («Descargar» y «Cerrar»): crea un control reutilizable si no encaja en `OfflineBanner` (p. ej. `Views/Controls/UpdateNotice.xaml`), con objetivos táctiles de 48 dp y `SemanticProperties.Description` en «Cerrar» = «Cerrar aviso de versión nueva».

## Seguridad
- Endpoint anónimo y de solo lectura: no expone datos de usuario ni secretos; los valores son públicos (versión y enlace a GitHub).
- `DownloadUrl` validada como `https` absoluta al arrancar la API, y la app descarta cualquier enlace que no lo sea: nunca abre esquemas arbitrarios.
- Sin secretos nuevos. En el VPS se configuran con `AppVersion__MinimumVersion`, `AppVersion__LatestVersion` y `AppVersion__DownloadUrl`.

## Criterios de aceptación
- [ ] `GET /api/v1/app-version` sin token devuelve 200 con los valores configurados.
- [ ] La API no arranca con `MinimumVersion > LatestVersion`, versiones mal formadas o `DownloadUrl` que no sea `https` absoluta.
- [ ] Con una versión de la app inferior a la mínima configurada, la app muestra «Actualización necesaria» y no deja continuar; el botón abre el enlace de descarga.
- [ ] Con una versión inferior a la última (y no inferior a la mínima), Inicio muestra el aviso; al cerrarlo desaparece y no vuelve en el siguiente arranque mientras la última versión no cambie.
- [ ] Sin conexión (o si la API no responde en 5 s), la app arranca con normalidad y no muestra ni bloqueo ni aviso.
- [ ] Tests de integración del endpoint y tests del ViewModel/servicio.

## Plan de tests
- Unitarios (`OpoStudy.Mobile.Core.Tests`):
  - `AppVersionPolicy.Evaluate`: menor que la mínima → `Required`; entre mínima y última → `Recommended`; igual o mayor que la última → `None`; sufijo `-rc.1` y versiones de 2 componentes; valores no parseables → `None`.
  - `AppUpdateService`: excepción de red, timeout y error HTTP → `None`; cancelación del llamante se propaga; `ShouldShowUpdateNotice` respeta la versión descartada y vuelve a mostrarse con una última versión nueva.
  - `StartupViewModel`: `Required` → navega a `update-required` y no restaura sesión; `None`/`Recommended` → flujo actual.
  - `UpdateRequiredViewModel`: textos con versiones; el comando abre el enlace; fallo al abrir → `ErrorMessage`.
  - `HomeViewModel`: aviso visible/oculto según el servicio; descartar lo oculta y llama a `DismissUpdateNotice`.
- Integración (`OpoStudy.Api.IntegrationTests`, en `SystemInfoEndpointsTests`): respuesta anónima con valores por defecto y con valores sobrescritos por configuración; validación de opciones (unitaria del validador o arranque fallido de la factory) con mínima > última, formato inválido y URL `http`.
- Cliente: test en `OpoStudyApiTests` para `GetAppVersionAsync` (ruta y deserialización con `ApiJsonContext`).
- Manual (emulador): API local con `AppVersion__MinimumVersion=99.0.0` → pantalla de bloqueo y enlace abre el navegador; con `AppVersion__LatestVersion=99.0.0` → aviso en Inicio, cerrar y relanzar → no reaparece; API parada → arranque normal. Tema claro/oscuro, 200 % y TalkBack en la pantalla de bloqueo y el aviso.
