# 0057 — Rediseño de los selectores

- **Issue:** #181
- **Milestone:** v0.10.0
- **Estado:** implementada

## Objetivo
Los selectores (`Picker`, `DatePicker`, `TimePicker`) se ven como el control nativo de Android: texto con subrayado y sin marca de que se despliegan. No encajan con el rediseño de la v0.7.0 (spec 0042). Hay que darles un aspecto propio del sistema de diseño con un componente compartido, sin perder la accesibilidad del control nativo.

## Alcance
**Incluye:**
- Un componente compartido `SelectField`: marco de campo con icono de despliegue a la derecha y el control nativo dentro.
- Quitar el subrayado y el fondo nativos de los tres controles en Android.
- Dar a los diálogos nativos (lista del `Picker`, calendario y reloj) los colores del sistema de diseño en tema claro y oscuro.
- Migrar los 6 selectores actuales:

| Página | Control | Etiqueta |
|---|---|---|
| `SettingsPage.xaml` | `Picker` | Oposición |
| `SettingsPage.xaml` | `TimePicker` | Hora del aviso |
| `StatsPage.xaml` | `Picker` | Oposición (`StatsTexts.ExamLabel`) |
| `TopicsPage.xaml` | `Picker` | Preguntas por test |
| `CustomQuizPage.xaml` | `Picker` | Preguntas por test |
| `ExamDatePage.xaml` | `DatePicker` | `StudyPlanTexts.DatePickerLabel` |

- Ejemplos en `StyleGuidePage` y documentación en `docs/diseno/sistema-diseno.md`.

**No incluye:**
- Una lista de opciones propia (hoja inferior o página modal): se mantiene el diálogo nativo, que ya es accesible, y solo se le cambian los colores.
- La fuente de la app dentro de los diálogos nativos: siguen con la del sistema.
- Cambios en los ViewModels, en la API o en los datos.
- iOS y Windows: los cambios de plataforma son solo de Android. En las demás plataformas basta con que compile y se vea el marco.

## Diseño
### Dominio
Sin cambios.

### API
Sin cambios.

### Datos
Sin cambios.

### App

**1. Componente `SelectField`** (`src/OpoStudy.Mobile/Views/Controls/SelectField.xaml` + `.xaml.cs`, junto a `ListRow` y los demás):
- `ContentView` con una propiedad enlazable `Icon` (`string`, por defecto `Icons.ExpandMore`). El control nativo se pone como contenido:
  ```xml
  <controls:SelectField Icon="{x:Static res:Icons.Calendar}">
      <DatePicker ... SemanticProperties.Description="..." />
  </controls:SelectField>
  ```
- Aspecto, con un estilo con clave `SelectFieldBorder` en `Styles.xaml`:
  - `Border` con fondo `Surface` y trazo de 1 dp en `OnSurfaceVariant`. Es un control, así que necesita un trazo de 3:1 y nunca `Outline` (ver «Contraste» del sistema de diseño).
  - `CornerRadius` 12 y relleno horizontal `SpaceM` sin relleno vertical: la altura la pone el control, con un mínimo de `MinTouchTarget`.
- Dentro, un `Grid` de una sola celda:
  - el control nativo ocupa todo el ancho, con un margen derecho igual al ancho del icono más `SpaceS`, para que el texto no quede debajo del icono;
  - el icono es un `IconLabel` en `OnSurfaceVariant`, alineado a la derecha y centrado en vertical, con `InputTransparent="True"`; el toque llega al control y la zona táctil es el campo entero.
- El icono es decorativo: queda fuera del árbol de accesibilidad, como ya hace `IconLabel`. El `Border` no recibe foco. El nombre accesible lo lleva el control nativo, con su `SemanticProperties.Description`.
- `IsEnabled="False"` en el control → el campo entero con `DimmedOpacity`, como ya se hace con el `TextButton` deshabilitado. Ahora no se usa en ninguna pantalla, pero hay que dejarlo resuelto.
- La etiqueta visible se queda fuera del componente. Si una pantalla tiene etiqueta encima, es un `FieldLabel` (oculto al lector, porque el control ya tiene la descripción).

**2. Iconos nuevos** (seguir «Cómo añadir un icono y regenerar la fuente» del sistema de diseño; codepoints sacados del `.codepoints`, nunca de memoria):

| Constante | Icono Material | Uso |
|---|---|---|
| `ExpandMore` | `expand_more` | Selector de lista (`Picker`) |
| `Calendar` | `calendar_today` | Selector de fecha |
| `Clock` | `schedule` | Selector de hora |

**3. Controles nativos sin subrayado** (`Platforms/Android/SelectFieldPlatform.cs`, registrado en `MauiProgram` como `ButtonInsets` y los demás):
- `AppendToMapping` en `PickerHandler`, `DatePickerHandler` y `TimePickerHandler` para poner el fondo nativo a `null`. Así desaparecen el subrayado y el tinte del `EditText` (`MauiPicker`, `MauiDatePicker`, `MauiTimePicker`).
- Se aplica a todos: después de esta issue, todos los selectores van dentro de un `SelectField`.
- Si el nativo deja relleno interno, se quita aquí y no con márgenes negativos en XAML.

**4. Estilos implícitos** (`Styles.xaml`):
- `Picker`, `TimePicker` y un `DatePicker` nuevo (ahora no tiene estilo implícito) con `BackgroundColor="Transparent"`. Lo demás sigue igual: fuente, tamaño `FontSizeBody`, texto `OnSurface`, título `OnSurfaceVariant` y alto mínimo `MinTouchTarget`.
- Se quitan los `MinimumHeightRequest` repetidos en las vistas, porque ya los pone el estilo.

**5. Diálogos con los colores del sistema de diseño** (recursos de Android en `Platforms/Android/Resources/values/` y `values-night/`):
- Colores nuevos en `colors.xml`, que reflejan los tokens de `Colors.xaml` con un comentario como los que ya hay:
  - `dialogSurface` = `Surface`
  - `dialogOnSurface` = `OnSurface`
  - `dialogAccent` = `Primary`
  - `dialogOnAccent` = `OnPrimary`
- Un `styles.xml` que redefine `Maui.MainTheme.NoActionBar`, el tema que MAUI aplica a la actividad tras el splash. Se redefine con el mismo padre que tiene en MAUI y estos atributos:
  - `alertDialogTheme` y `materialAlertDialogTheme`: overlay de diálogo Material con `colorSurface`, `colorOnSurface` y `colorPrimary`/`colorAccent` de los colores de arriba, y esquinas de 12 dp (`shapeAppearanceOverlay`);
  - `android:datePickerDialogTheme` y `android:timePickerDialogTheme`: overlay con `colorAccent` = `dialogAccent` (cabecera y día o hora seleccionados), fondo `dialogSurface` y texto `dialogOnSurface`.
  - No se cambian `colorPrimary` ni `colorPrimaryDark` del tema principal, porque pintan la barra de estado.
- Antes de redefinirlo, comprueba el padre real de `Maui.MainTheme.NoActionBar` en el paquete de MAUI (en `obj/`, solo para mirar, no se versiona). Si redefinirlo no funciona, la alternativa es un tema propio `OpoStudy.MainTheme` aplicado en `MainActivity.OnCreate` antes de `base.OnCreate`. Explica en el PR cuál se ha usado.
- Contraste en los dos temas:
  - el `Primary` del día seleccionado sobre `Surface` y el `OnPrimary` sobre `Primary` ya están validados en el sistema de diseño;
  - si sale un par nuevo, se añade a `tools/a11y/ContrastCheck.cs` y tiene que pasar.

**6. Migrar las 6 pantallas** de la tabla de alcance:
- Cada control va dentro de un `SelectField` y conserva sus bindings y su `SemanticProperties.Description`.
- Icono: `ExpandMore` en los `Picker`, `Calendar` en el `DatePicker` y `Clock` en el `TimePicker`.
- `IsVisible` (`ShowExamPicker` en Ajustes y Estadísticas) pasa del `Picker` al `SelectField`, para que el marco no se quede vacío.

**7. Lector de pantalla:**
- MAUI anuncia un `Entry` con descripción como «descripción, texto» (ver `PasswordEntrySemantics.cs`), y los selectores son `EditText`, así que TalkBack debería decir «Oposición, Programador C1». Hay que comprobarlo en el emulador con los 3 tipos de control.
- Si alguno anuncia solo la etiqueta o solo el valor, se corrige en `SelectFieldPlatform.cs` con un `AccessibilityDelegateCompat`, como hace `PasswordEntrySemantics`: la descripción va como `HintText` y el valor como texto.
- El control se tiene que anunciar como algo que se activa («toca dos veces para activar»).

**8. Letra al 200 %:**
- El campo crece en alto; no se fija ningún `HeightRequest`.
- El valor no se puede cortar sin aviso. Si el nombre de la oposición no cabe en una línea, se permite el salto de línea y, si hace falta, se quita el modo de una sola línea en `SelectFieldPlatform.cs`.
- El icono no se monta encima del texto.

**9. Documentación** (`docs/diseno/sistema-diseno.md`):
- Fila de `SelectField` y `SelectFieldBorder` en «Estilos».
- En los estilos implícitos de `Picker`/`TimePicker`/`DatePicker`, el texto «siempre dentro de un `SelectField`».
- Los 3 iconos nuevos en la tabla de iconos.
- Una nota sobre los colores de los diálogos nativos: dónde están los recursos y que reflejan los tokens.
- `StyleGuidePage` con un ejemplo de cada tipo: lista, fecha y hora.

### Decisiones de implementación
- El tema de la actividad se cambia redefiniendo `Maui.MainTheme.NoActionBar`, con su padre real `Maui.MainTheme`. No hace falta tocar `MainActivity`.
- Al revisarlo en el emulador hubo que añadir estilos propios para el calendario y el reloj: `OpoStudy.DatePicker` y `OpoStudy.TimePicker`. En tema oscuro, la cabecera nativa salía gris y el número elegido del reloj quedaba claro sobre `Primary`. Ahora:
  - la cabecera usa `dialogHeader`, que es `Primary` en claro y `PrimaryContainer` en oscuro, porque el sistema mantiene claro el texto de la cabecera;
  - el número elegido del reloj va en `OnPrimary` sobre `Primary`.
- Solo el `EditText` recibía el toque. Ahora el marco abre el control con `IsOpen` cuando se toca el icono o el relleno, y queda fuera del árbol de accesibilidad.
- Limitación conocida: si el tema del sistema cambia con la app abierta, los diálogos nativos mantienen el tema con el que se abrió la app hasta reiniciarla. La actividad gestiona `UiMode` por sí misma.

## Seguridad
No toca autorización, datos ni secretos. No hay que configurar nada.

## Criterios de aceptación
- [x] `SelectField` existe en `Views/Controls`:
  - marco `Surface` con trazo de 1 dp en `OnSurfaceVariant` y esquinas de 12 dp;
  - icono a la derecha que no recibe el toque ni el foco;
  - campo entero tocable, de al menos 48 dp de alto.
- [x] Los 6 selectores de la tabla usan `SelectField` con su icono (`ExpandMore`, `Calendar` o `Clock`), y ninguno muestra el subrayado nativo de Android.
- [x] Al abrirlos, la lista del `Picker`, el calendario y el reloj usan `Surface`, `OnSurface` y `Primary` en tema claro y oscuro. La barra de estado no cambia.
- [x] TalkBack anuncia la etiqueta y el valor actual de los 6 controles y dice que se pueden activar. El icono no recibe foco.
- [x] Con letra al 200 % no se corta ni se solapa nada en las 4 pantallas afectadas ni en la guía de estilo.
- [x] `AuditUiDump` no da hallazgos (`unlabeled`, `small-target`) en las 4 pantallas, y `ContrastCheck` termina con código 0.
- [x] `sistema-diseno.md` y `StyleGuidePage` documentan el componente, los iconos y los diálogos.
- [x] `dotnet build OpoStudy.Backend.slnf -v q` y `dotnet build src/OpoStudy.Mobile -f net10.0-android` sin warnings, y los tests existentes en verde.

## Plan de tests
- Unitarios: no hay lógica nueva en `Mobile.Core`. Los tests de los ViewModels afectados (`SettingsViewModel`, `StatsViewModel`, `TopicsViewModel`, `CustomQuizViewModel`, `ExamDateViewModel`) siguen en verde sin cambios.
- Integración: no aplica.
- Manual (skill `maui-ui`, capturas en el scratchpad y nunca en el repo):
  - capturas en tema claro y oscuro de Ajustes, Estadísticas, Temas, Test personalizado, Fecha del examen y la guía de estilo, con los campos cerrados y con cada diálogo abierto;
  - letra al 200 %;
  - escala de grises;
  - TalkBack en los 6 controles;
  - volcado de `AuditUiDump`;
  - el «Checklist de revisión visual» marcado en el PR.
