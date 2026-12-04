# 0042 — Rediseño visual de la app

- **Issue:** #101 (sub-issues #132–#140)
- **Milestone:** v0.7.0
- **Estado:** implementada

## Objetivo
Dar a la app una identidad visual propia y coherente, y que cada pantalla rediseñada cumpla ya WCAG 2.2 AA. Se adopta la dirección **A · Claridad**, que es sobria y muy legible y apenas cambia los tokens actuales, y se le añade el **Inicio de la dirección B**, con el anillo del objetivo diario y el chip de racha. El trabajo se reparte en sub-issues: una de fundamentos y después una por grupo de pantallas, como las tandas de contenido.

Las maquetas de las tres direcciones que se compararon están en un lienzo de diseño privado, fuera del repo. Esta spec contiene todos los valores, así que no hace falta abrirlo.

## Alcance
**Incluye:**
- Paleta nueva con cuatro tokens de contenedor, tipografía Atkinson Hyperlegible Next, iconos Material Symbols Rounded en una fuente reducida, y reglas de movimiento.
- Componentes nuevos: `ProgressRing`, `ListRow`, chip, tarjeta destacada, botón de icono y estilos de opción de respuesta.
- Barra de pestañas inferior: Inicio, Progreso y Ajustes.
- Migración de todas las pantallas (17 `*Page.xaml`), por grupos.
- `docs/diseno/sistema-diseno.md`, `ContrastCheck.cs` y `StyleGuidePage` actualizados.

**No incluye:**
- Cambios de API, datos ni dominio.
- Funcionalidad nueva. Si una pantalla necesita un dato que su ViewModel no expone, se calcula en el ViewModel a partir de lo que ya tiene. No se añaden llamadas a la API.
- Selector manual de tema: la app sigue el tema del sistema.
- La auditoría transversal de la app entera, que queda para #102: recorrido completo con TalkBack, orden de foco entre pantallas y escala de grises de flujos completos. Cada sub-issue cumple AA en sus pantallas; #102 lo comprueba de punta a punta.
- iOS, Windows y tablet.

## Diseño
### Dominio
Nada nuevo. No hace falta tocar el glosario.

### API
Sin cambios.

### Datos
Sin cambios.

### App

#### 1. Paleta (`Colors.xaml`)
Los nombres de los tokens existentes se mantienen y solo cambian sus valores. Se añaden los cuatro `*Container`.

| Token | Claro | Oscuro | Uso |
|---|---|---|---|
| `Primary` | `#2447C9` | `#A8BBFF` | Acción principal, enlaces, foco, progreso |
| `OnPrimary` | `#FFFFFF` | `#0E1F66` | Texto e icono sobre `Primary` |
| `PrimaryContainer` *(nuevo)* | `#E3E8FF` | `#22306B` | Tarjeta destacada, chip, fondo de icono de `ListRow`, pestaña activa |
| `OnPrimaryContainer` *(nuevo)* | `#0E1F66` | `#DDE3FF` | Texto e icono sobre `PrimaryContainer` |
| `Background` | `#F5F6FA` | `#0E1014` | Fondo de página |
| `Surface` | `#FFFFFF` | `#191C23` | Tarjetas, barra de pestañas |
| `OnSurface` | `#151922` | `#E6E8EE` | Texto principal |
| `OnSurfaceVariant` | `#4A5163` | `#AEB4C2` | Texto secundario, iconos inactivos |
| `Outline` | `#D5DAE4` | `#343946` | Bordes y separadores (decorativo) |
| `Success` | `#17793F` | `#7DD89D` | Correcto, objetivo cumplido |
| `SuccessContainer` *(nuevo)* | `#E4F4EA` | `#15301F` | Fondo de la opción correcta |
| `Error` | `#BA3127` | `#FFB3AC` | Incorrecto, errores |
| `ErrorContainer` *(nuevo)* | `#FCE8E6` | `#3A1C1A` | Fondo de la opción incorrecta |
| `Warning` | `#8A5300` | `#FFC870` | Avisos (sin cambios) |

`ContrastCheck.cs` incorpora estos pares nuevos:
- **Texto (4,5:1):**
  - `OnPrimaryContainer` sobre `PrimaryContainer`.
  - `Primary` sobre `PrimaryContainer`.
  - `OnSurface` sobre `SuccessContainer` y sobre `ErrorContainer`.
  - `Success` sobre `SuccessContainer`.
  - `Error` sobre `ErrorContainer`.
- **Elementos gráficos (3:1):**
  - `Primary` sobre `PrimaryContainer`: relleno del anillo.
  - `Success` sobre `SuccessContainer` y `Error` sobre `ErrorContainer`: borde de la opción.

En el cálculo previo pasan todos los pares. Los ratios que valen son los que da el script, y con ellos se regeneran las tablas de `sistema-diseno.md`.

La pista del anillo usa `Surface` sobre `PrimaryContainer` y es decorativa: el valor siempre va en texto. Hay que clasificarla en la tabla de usos decorativos.

`Outline` baja de contraste (≈1,4:1 sobre `Surface` en claro) y sigue siendo **solo decorativo**, como dice la regla vigente de `sistema-diseno.md`: nunca puede ser el único indicador de un control interactivo. Los controles con borde usan un trazo de 3:1 o más (`Primary`, `OnSurfaceVariant`, `Success` o `Error`), o se reconocen por otra marca que pase 3:1, como el chevron de `ListRow`.

#### 2. Tipografía (`Typography.xaml`, `MauiProgram`)
- Atkinson Hyperlegible Next, en Regular y Bold, sustituye a OpenSans.
  - Los `.ttf` salen del repositorio oficial `googlefonts/atkinson-hyperlegible-next`, con licencia OFL.
  - Alias: `AppRegular` y `AppBold`.
  - Se borran `OpenSans-*.ttf` y todas sus referencias: `MauiProgram`, `Styles.xaml`, `Typography.xaml` y `StatsPage.xaml`.
- Escala, con el escalado del sistema siempre activo:

| Estilo | Tamaño | Peso |
|---|---|---|
| `DisplayLabel` | 28 | Bold |
| `TitleLabel` | 22 | Bold |
| `SubtitleLabel` | 18 | Bold |
| `BodyLabel` | 16 | Regular |
| `CaptionLabel` | 14 (antes 13) | Regular |

- Botones con texto en Bold.

#### 3. Iconos
- **Fuente:** Material Symbols Rounded, con licencia Apache 2.0. El fichero variable se reduce a una fuente estática con solo los glifos que se usan, para no inflar el APK. Es un paso local y el resultado se versiona:
  ```bash
  pip install fonttools
  fonttools varLib.instancer "MaterialSymbolsRounded[FILL,GRAD,opsz,wght].ttf" FILL=0 GRAD=0 opsz=24 wght=400 -o "$SCRATCH/rounded.ttf"
  pyftsubset "$SCRATCH/rounded.ttf" --unicodes-file=tools/fonts/icons.txt --layout-features='' --output-file=src/OpoStudy.Mobile/Resources/Fonts/MaterialSymbolsRounded.ttf
  ```
  - `tools/fonts/icons.txt` tiene un codepoint por línea, con un comentario que da el nombre del icono.
  - Alias de la fuente: `Icons`.
  - El fichero resultante debe pesar menos de 100 KB.
- **Licencias:** `src/OpoStudy.Mobile/Resources/Fonts/LICENSES.md` enumera cada fuente con su licencia y su origen. Junto a él van los textos `OFL.txt` y `Apache-2.0.txt`.
- **Constantes:** `src/OpoStudy.Mobile/Resources/Icons.cs`, una clase `static` con una constante `string` por icono. En XAML se usan con `{x:Static res:Icons.Home}`. Iconos iniciales:

| Constante | Icono Material | Significado (siempre el mismo) |
|---|---|---|
| `Home` | `home` | Pestaña Inicio |
| `Progress` | `bar_chart` | Pestaña Progreso |
| `Settings` | `settings` | Pestaña Ajustes |
| `Quiz` | `menu_book` | Test por tema |
| `MockExam` | `timer` | Simulacro |
| `Review` | `autorenew` | Repaso espaciado |
| `PracticalCase` | `description` | Supuestos prácticos |
| `Streak` | `local_fire_department` | Racha (sustituye a 🔥) |
| `Freeze` | `shield` | Protector de racha (sustituye a 🛡️) |
| `Correct` | `check` | Correcto o cumplido (sustituye a ✓) |
| `Wrong` | `close` | Incorrecto (sustituye a ✗) |
| `Close` | `close` | Salir o cerrar (siempre con `SemanticProperties.Description`) |
| `Bookmark` | `bookmark` | Pregunta marcada |
| `Explanation` | `lightbulb` | Explicación |
| `Next` | `arrow_forward` | Continuar o siguiente; mes siguiente en el calendario |
| `Chevron` | `chevron_right` | Fila navegable |
| `Back` | `arrow_back` | Volver; mes anterior en el calendario |
| `Level` | `emoji_events` | Nivel y experiencia |
| `Offline` | `wifi_off` | Sin conexión |
| `Warning` | `warning` | Aviso |

  - Los codepoints se toman del fichero `.codepoints` que acompaña a la fuente en `google/material-design-icons`; no se escriben de memoria.
  - Si un grupo de pantallas necesita un icono nuevo, se añade a la tabla, a `icons.txt` y a `Icons.cs`, y se regenera la fuente.
- **Estilos:**
  - `IconLabel`: fuente `Icons`, 24 dp, oculto al lector por defecto (`AutomationProperties.IsInAccessibleTree="False"`).
  - `IconButton`: botón de icono de 48×48, sin fondo, con `OnSurfaceVariant`. Exige `SemanticProperties.Description`.
- La marca • del calendario sigue siendo texto.

#### 4. Forma y espaciado (`Spacing.xaml`)
- Se mantienen la escala de 4 y `CornerRadius` 12 en tarjetas y botones.
- `CornerRadiusLarge` = 20 (nuevo): tarjeta destacada.
- `CornerRadiusPill` = 999 (nuevo): chips e indicador de la pestaña activa.
- `ListRowMinHeight` = 64 (nuevo).
- `IconContainerSize` = 40 (nuevo): fondo del icono de `ListRow`. El objetivo táctil es la fila entera, no el icono.

#### 5. Componentes nuevos
Van en `src/OpoStudy.Mobile/Controls/` o como estilos en `Styles.xaml`, y se documentan en `sistema-diseno.md` y en `StyleGuidePage`.
- **`ProgressRing`** (control):
  - Un `GraphicsView` con un `IDrawable` de `Microsoft.Maui.Graphics`.
  - Propiedades enlazables: `Progress` (0–1), `TrackColor`, `ProgressColor` y `Thickness`.
  - Un `Label` centrado muestra el porcentaje, y el control expone `SemanticProperties.Description`.
  - Tamaño por defecto: 96 dp.
  - Anima el cambio de valor en 200 ms solo si las animaciones están activas (§6).
- **`ListRow`** (`ContentView`):
  - Propiedades: `Icon`, `Title`, `Detail`, `Command` y `CommandParameter`.
  - Contenido: icono sobre `PrimaryContainer`, título en Bold, detalle en `CaptionLabel` y chevron.
  - La fila entera es el objetivo táctil (`TapGestureRecognizer`), con alto mínimo de 64.
  - `SemanticProperties.Description` = "`Title`. `Detail`".
  - El icono y el chevron quedan ocultos al lector.
  - Fondo `Surface` con trazo `Outline` (decorativo). Lo que indica que la fila es interactiva es el chevron, en `OnSurfaceVariant` (≥ 3:1).
- **`HeroCard`** (estilo de `Border`): `PrimaryContainer`, `CornerRadiusLarge`, sin trazo; el texto, con `OnPrimaryContainer`.
- **`Chip`** (estilo de `Border` y de `Label`): `PrimaryContainer` con forma de píldora, icono y texto en Bold.
- **Opción de respuesta:**
  - Estilos `AnswerOptionBorder` (neutra: `Surface` con trazo de 1 dp en `OnSurfaceVariant`, que pasa 3:1 porque la opción es un control interactivo; nunca `Outline`), `AnswerOptionCorrect` (`SuccessContainer` con trazo de 2 dp en `Success`) y `AnswerOptionWrong` (`ErrorContainer` con trazo de 2 dp en `Error`).
  - Cada estado lleva su marca de icono (`Correct` o `Wrong`) y una etiqueta de texto: «Correcta» y «Tu respuesta».
  - Se usan en test, simulacro y supuestos tipo test.

#### 6. Movimiento
- **`Motion`**, clase estática en Mobile:
  - `AnimationsEnabled`: en Android devuelve `ValueAnimator.AreAnimatorsEnabled()`; en las demás plataformas, `true`.
  - `FadeInAsync(VisualElement)`: 150 ms, o instantáneo si las animaciones están desactivadas.
- **Usos permitidos:**
  - Fundido del contenido al pasar de cargando a éxito.
  - Avance del `ProgressRing` y de `ProgressBar` (200 ms).
  - Nada más: no hay celebraciones ni movimiento decorativo.
- Toda la información está también en texto, sin depender de la animación (2.3.3).

#### 7. Navegación con pestañas
- `AppShell` añade una `TabBar` con tres pestañas: Inicio (`home`), Progreso (`StatsPage`) y Ajustes (`SettingsPage`). Iconos `Home`, `Progress` y `Settings` como `FontImageSource`.
  - `Shell.TabBarIsVisible` vale `True` solo en esas tres páginas.
  - En el resto vale `False`: acceso, test, simulacro y supuestos.
- `startup` y `login` siguen fuera de la `TabBar`, con navegación absoluta. Tras el login, la app va a `//home`.
- Las rutas de `stats` y `settings` pasan a ser pestañas:
  - Se actualizan `Routes` (Core) y las llamadas de `INavigationService`.
  - Inicio deja de tener el botón «Ajustes» en la barra superior y la fila «Estadísticas». Se quitan en esta sub-issue, no antes, para que las dos pantallas sigan siendo accesibles mientras no haya pestañas.
- **Botón atrás de Android.** Por defecto, `Shell` cierra la app al pulsar atrás en la raíz de cualquier pestaña. Hay que cambiarlo:
  - La decisión es una función pura en Core: `TabBackNavigation.ShouldGoHome(string currentTabRoute, int stackDepth)`. Devuelve `true` si la pestaña actual no es Inicio y está en su raíz (`stackDepth == 1`).
  - `AppShell.OnBackButtonPressed` la llama. Si devuelve `true`, navega a `//home` con `INavigationService` y consume el evento. Si no, delega en `base`: con páginas apiladas vuelve atrás, y en la raíz de Inicio sale de la app.
- La barra de pestañas usa `Surface` con trazo superior `Outline`. La pestaña activa lleva el icono y el texto en `OnSurface`, y la inactiva en `OnSurfaceVariant`.
  - El color de la barra se aplica con las propiedades de `Shell` (`Shell.TabBarBackgroundColor`, `TabBarForegroundColor` y `TabBarUnselectedColor`).
  - El indicador en píldora de la maqueta solo se intenta si `Shell` lo permite sin un renderer propio. Si no, se omite y se dice en el PR.

#### 8. Inicio (`HomePage`)
Usa el patrón de la dirección B. Se reutilizan las propiedades actuales de `HomeViewModel`; solo se añaden propiedades calculadas si hacen falta. De arriba abajo:
1. Los avisos `OfflineBanner` actuales, sin cambios de lógica.
2. Cabecera:
   - `CaptionLabel` con la oposición y `DisplayLabel` con «Hoy».
   - A la derecha, un `Chip` de racha (`Streak` + días, a partir de `StreakText`), con la descripción completa para el lector.
3. `HeroCard`:
   - `ProgressRing` con `GoalProgress`, más «Objetivo diario» y `GoalProgressText`.
   - Debajo, el `PrimaryButton`: «Continuar test» si `HasUnfinishedQuiz`; si no, «Hacer un test».
4. Tarjeta «Racha»:
   - Los puntos de la semana (`Dots`) con `Freeze` en lugar de 🛡️.
   - `LongestStreakText`, `KeepStreakText`, los protectores y la compra de protector (`TextButton`), con sus errores.
5. Tarjeta «Experiencia», con el icono `Level`: el contenido actual, compactado.
6. Sección «Estudiar» (`TitleLabel`):
   - Una `ListRow` por cada acceso que tiene hoy Inicio: test, repaso de hoy, simulacro, supuestos, falladas…
   - Cada fila usa el mismo comando de ahora. El detalle lleva el recuento si el ViewModel lo tiene (p. ej., «8 preguntas para hoy»).
   - Hasta que llegue P (§7), se mantienen la fila «Estadísticas» y el botón «Ajustes» de la barra superior.
7. El estado del servidor deja de ser una tarjeta fija: solo aparece si hay error, con `ErrorLabel` y «Reintentar».

#### 9. Pregunta corregida (`QuizPage` y equivalentes)
- **Cabecera:**
  - `IconButton` `Close` («Salir del test»).
  - En el centro, el tema en Bold y «Pregunta N de M» en `CaptionLabel`.
  - `IconButton` `Bookmark` («Marcar pregunta»).
- Debajo, `ProgressBar`.
- **Enunciado:** `SubtitleLabel` (18), con interlineado de 1,35.
- **Opciones:** estilos del §5, con la letra en un círculo de 28 dp.
- **Explicación:** tarjeta con el icono `Explanation`, el texto y la cita (p. ej., «Ley 39/2015, art. 21.3») en `CaptionLabel`.
- **Acción:** un único `PrimaryButton` al pie: «Siguiente pregunta» o «Corregir».
- El resultado se anuncia con `IScreenReaderAnnouncer`, como ya exige el sistema de diseño.

#### 10. Resto de pantallas
- Aplican los tokens, los componentes y el checklist de `sistema-diseno.md`, sin cambios funcionales:
  - Listas → `ListRow`.
  - Resúmenes de progreso → `HeroCard` y `ProgressRing`.
  - Emojis → iconos de la tabla.
- Cada pantalla define los estados de carga, vacío, error y éxito.

#### 11. Documentación
- `sistema-diseno.md`:
  - Colores, contraste (tablas regeneradas), tipografía, nueva sección «Iconos» (fuente, tabla, cómo regenerarla), componentes, forma y movimiento.
  - Al checklist se le añade: «Iconos solo de la fuente `Icons`, sin emojis».
- Spec 0007: sin cambios. `sistema-diseno.md` es la referencia vigente.

### Propuesta de sub-issues
Orden acordado: F → I → G2 → G3 → G4 → G5 → G6 → P → G1. Se puede reordenar con dos condiciones: F va siempre primero, porque todas las demás dependen de ella, y P va después de I y de G6. Cada una:
- Sale de `develop` con su propia rama y PR.
- Se implementa con la skill `maui-ui`.
- Cierra con capturas en claro, en oscuro y con `font_scale 2.0`, `AuditUiDump.cs` sin hallazgos (o cada uno justificado) y el checklist marcado en el PR.

| Id | Issue | Sub-issue | Pantallas o piezas | Tamaño |
|---|---|---|---|---|
| F | #132 | Fundamentos del rediseño | §1–§6 y §11: tokens, fuentes, iconos, `Spacing`, componentes, `Motion`, `StyleGuidePage`, `ContrastCheck.cs` y documentación. Ninguna pantalla cambia de estructura, solo hereda los estilos. | M |
| I | #133 | Inicio | `HomePage` (§8) | M |
| G1 | #140 | Acceso | `StartupPage`, `LoginPage`, `RegisterPage`, `ForgotPasswordPage` | S |
| G2 | #134 | Test | `ExamsPage`, `TopicsPage`, `QuizPage` (§9) | M |
| G3 | #135 | Simulacro | `MockExamsPage`, `MockExamPage` (índice de preguntas incluido) | M |
| G4 | #136 | Supuestos prácticos | `PracticalCasesPage`, `PracticalCasePage`, `GradingsPage`, `GradingPage` | M |
| G5 | #137 | Progreso | `StatsPage` (calendario, gráfica, temas flojos) | M |
| G6 | #138 | Ajustes | `SettingsPage` | S |
| P | #139 | Navegación con pestañas | `AppShell` y `Routes` (§7). Se quitan de Inicio los accesos a Ajustes y Estadísticas. | S |

Si un grupo se queda grande, se puede partir. Por ejemplo, G4 en «Supuestos» y «Correcciones».

## Seguridad
- Sin superficie nueva: no hay red, datos ni secretos.
- Fuentes de terceros con licencias libres (OFL y Apache 2.0), con su texto en el repo.
- Las capturas y los volcados de `uiautomator` pueden contener datos del usuario de prueba. Se guardan en el scratchpad y **nunca en el repo**.

## Criterios de aceptación
- [x] `ContrastCheck.cs` termina con código 0 con la paleta nueva y los pares nuevos, y sus tablas están pegadas en `sistema-diseno.md`.
- [x] La app solo usa Atkinson Hyperlegible Next e `Icons`, y no queda ninguna referencia a OpenSans.
- [x] `MaterialSymbolsRounded.ttf` pesa menos de 100 KB y contiene los glifos de `tools/fonts/icons.txt` y ninguno más, salvo `.notdef`.
- [x] `LICENSES.md`, `OFL.txt` y `Apache-2.0.txt` están en `Resources/Fonts`.
- [x] En las vistas no quedan emojis de estado (✓ ✗ 🔥 🛡️), hex sueltos ni `FontSize` sueltos.
- [x] `StyleGuidePage` muestra los tokens y componentes nuevos en claro y oscuro.
- [x] Las 17 pantallas están migradas. Cada sub-issue cierra con capturas en claro, en oscuro y al 200 %, sin cortes ni solapes, y con `AuditUiDump.cs` sin hallazgos no justificados.
- [x] Con «Quitar animaciones» activo, nada se anima y no se pierde información.
- [x] La barra de pestañas navega entre Inicio, Progreso y Ajustes. El botón atrás de Android, en una pestaña que no sea Inicio, vuelve a Inicio, y desde Inicio sale de la app.
- [x] `dotnet build OpoStudy.Backend.slnf` y `dotnet build src/OpoStudy.Mobile -f net10.0-android` compilan sin warnings, y los tests siguen en verde.

## Plan de tests
- **Unitarios (Core):**
  - Las propiedades calculadas que se añadan a los ViewModels (p. ej., la etiqueta del chip de racha o el texto del botón principal de Inicio), con xUnit y Shouldly.
  - Si cambia `Routes` o la navegación, se actualizan los tests de los ViewModels que navegan a `stats` o a `settings`.
  - `TabBackNavigation.ShouldGoHome` (P): Progreso o Ajustes en su raíz → `true`; Inicio en su raíz → `false`; cualquier pestaña con páginas apiladas → `false`.
- **Integración:** no aplica (sin cambios de API).
- **Manual, en cada sub-issue y con la skill `maui-ui`:**
  - Capturas en claro, en oscuro y con `font_scale 2.0`.
  - `AuditUiDump.cs`.
  - Captura en escala de grises de los estados de correcto/incorrecto y del calendario.
  - TalkBack en la pantalla principal del grupo.
  - «Quitar animaciones» en las pantallas que usan `Motion` o `ProgressRing`.
- **F:**
  - Repaso de `StyleGuidePage` en claro y oscuro.
  - `ContrastCheck.cs` falla con código 1 si se cambia temporalmente `PrimaryContainerLight` a `#2447C9`.
