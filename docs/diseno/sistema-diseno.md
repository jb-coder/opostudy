# Sistema de diseño de OpoStudy

Referencia de los tokens y estilos de la app (`src/OpoStudy.Mobile/Resources/Styles/`). Spec: `docs/specs/0007-base-app-diseno.md`.

La app sigue el tema del sistema (claro/oscuro). No hay selector manual de tema. Los nombres de recurso van en inglés.

## Colores

Cada token es un par claro/oscuro definido en `Colors.xaml` como `<Token>Light` y `<Token>Dark`. Los estilos los combinan con `AppThemeBinding`:

```xml
<Setter Property="TextColor"
        Value="{AppThemeBinding Light={StaticResource OnSurfaceLight}, Dark={StaticResource OnSurfaceDark}}" />
```

| Token | Claro | Oscuro | Uso |
|---|---|---|---|
| `Primary` | `#2447C9` | `#A8BBFF` | Acción principal, enlaces, foco, progreso |
| `OnPrimary` | `#FFFFFF` | `#0E1F66` | Texto e icono sobre `Primary` |
| `PrimaryContainer` | `#E3E8FF` | `#22306B` | Tarjeta destacada, chip, fondo de icono de `ListRow`, pestaña activa |
| `OnPrimaryContainer` | `#0E1F66` | `#DDE3FF` | Texto e icono sobre `PrimaryContainer` |
| `Background` | `#F5F6FA` | `#0E1014` | Fondo de página |
| `Surface` | `#FFFFFF` | `#191C23` | Tarjetas, barra de pestañas |
| `OnSurface` | `#151922` | `#E6E8EE` | Texto principal |
| `OnSurfaceVariant` | `#4A5163` | `#AEB4C2` | Texto secundario, iconos inactivos |
| `Outline` | `#D5DAE4` | `#343946` | Bordes y separadores (decorativo) |
| `Success` | `#17793F` | `#7DD89D` | Correcto, objetivo cumplido |
| `SuccessContainer` | `#E4F4EA` | `#15301F` | Fondo de la opción correcta |
| `Error` | `#BA3127` | `#FFB3AC` | Incorrecto, errores |
| `ErrorContainer` | `#FCE8E6` | `#3A1C1A` | Fondo de la opción incorrecta |
| `Warning` | `#8A5300` | `#FFC870` | Avisos |

### Contraste (WCAG 2.2 AA)

Ratios calculados con `dotnet run tools/a11y/ContrastCheck.cs` (fórmula de luminancia relativa de WCAG sobre `Colors.xaml`). Las tablas se pegan tal cual; si se cambia un color, se repite el script y se actualizan. El script termina con código 1 si algún par falla.

**Texto (4,5:1)**, criterio 1.4.3:

| Par (primer plano sobre fondo) | Mínimo | Claro | Oscuro | Resultado |
|---|---|---|---|---|
| `OnPrimary` sobre `Primary` | 4,5:1 | 7,45:1 | 7,98:1 | OK |
| `OnSurface` sobre `Background` | 4,5:1 | 16,29:1 | 15,54:1 | OK |
| `OnSurface` sobre `Surface` | 4,5:1 | 17,59:1 | 13,92:1 | OK |
| `OnSurfaceVariant` sobre `Background` | 4,5:1 | 7,34:1 | 9,16:1 | OK |
| `OnSurfaceVariant` sobre `Surface` | 4,5:1 | 7,93:1 | 8,21:1 | OK |
| `Primary` sobre `Background` | 4,5:1 | 6,90:1 | 10,17:1 | OK |
| `Primary` sobre `Surface` | 4,5:1 | 7,45:1 | 9,11:1 | OK |
| `Success` sobre `Background` | 4,5:1 | 5,06:1 | 11,04:1 | OK |
| `Success` sobre `Surface` | 4,5:1 | 5,46:1 | 9,89:1 | OK |
| `Error` sobre `Background` | 4,5:1 | 5,47:1 | 11,15:1 | OK |
| `Error` sobre `Surface` | 4,5:1 | 5,90:1 | 9,98:1 | OK |
| `Warning` sobre `Background` | 4,5:1 | 5,86:1 | 12,47:1 | OK |
| `Warning` sobre `Surface` | 4,5:1 | 6,33:1 | 11,16:1 | OK |
| `OnPrimaryContainer` sobre `PrimaryContainer` | 4,5:1 | 12,27:1 | 9,69:1 | OK |
| `Primary` sobre `PrimaryContainer` | 4,5:1 | 6,12:1 | 6,59:1 | OK |
| `OnSurface` sobre `PrimaryContainer` | 4,5:1 | 14,45:1 | 10,07:1 | OK |
| `OnSurface` sobre `SuccessContainer` | 4,5:1 | 15,43:1 | 11,63:1 | OK |
| `OnSurface` sobre `ErrorContainer` | 4,5:1 | 14,93:1 | 12,60:1 | OK |
| `Success` sobre `SuccessContainer` | 4,5:1 | 4,79:1 | 8,26:1 | OK |
| `Error` sobre `ErrorContainer` | 4,5:1 | 5,01:1 | 9,03:1 | OK |

**Elementos gráficos y bordes de componentes (3:1)**, criterio 1.4.11:

| Par (primer plano sobre fondo) | Mínimo | Claro | Oscuro | Resultado |
|---|---|---|---|---|
| `Primary` sobre `Background` | 3:1 | 6,90:1 | 10,17:1 | OK |
| `Primary` sobre `Surface` | 3:1 | 7,45:1 | 9,11:1 | OK |
| `Success` sobre `Background` | 3:1 | 5,06:1 | 11,04:1 | OK |
| `Success` sobre `Surface` | 3:1 | 5,46:1 | 9,89:1 | OK |
| `Error` sobre `Background` | 3:1 | 5,47:1 | 11,15:1 | OK |
| `Error` sobre `Surface` | 3:1 | 5,90:1 | 9,98:1 | OK |
| `Warning` sobre `Background` | 3:1 | 5,86:1 | 12,47:1 | OK |
| `Warning` sobre `Surface` | 3:1 | 6,33:1 | 11,16:1 | OK |
| `Primary` sobre `PrimaryContainer` | 3:1 | 6,12:1 | 6,59:1 | OK |
| `Success` sobre `SuccessContainer` | 3:1 | 4,79:1 | 8,26:1 | OK |
| `Error` sobre `ErrorContainer` | 3:1 | 5,01:1 | 9,03:1 | OK |

Usos de `Outline` fuera de las tarjetas, clasificados:

| Uso | Clasificación |
|---|---|
| `Styles.xaml`: fondo del botón deshabilitado | Exento (WCAG no exige contraste a controles deshabilitados); el texto sigue legible |
| `Styles.xaml`: trazo de `CardBorder` | Decorativo: la tarjeta no es un control |
| `ProgressBarTrack.cs`: pista de `ProgressBar` | Decorativo: el valor siempre va en texto junto a la barra y en `SemanticProperties.Description` |
| `StatsPage.xaml`: `BoxView` de la gráfica de notas | Decorativo: el porcentaje está en texto sobre la barra y en `SemanticProperties.Description`; la barra de relleno usa `Primary` (3:1) |
| `StyleGuidePage.xaml`: muestra del color en el catálogo | Decorativo (solo muestra el token) |
| `ProgressRing`: pista del anillo (`Surface` sobre `PrimaryContainer`) | Decorativo: el valor siempre va en texto dentro del anillo y en `SemanticProperties.Description`; el relleno usa `Primary` (3:1 sobre `PrimaryContainer`) |

Ninguno transmite información únicamente con `Outline` (≈1,4:1 sobre `Surface` en claro), así que no hay que cambiar ningún uso. `Outline` es **solo decorativo**: nunca el único indicador de un control interactivo. Los controles con borde usan un trazo de 3:1 o más (`Primary`, `OnSurfaceVariant`, `Success` o `Error`), o se reconocen por otra marca que pase 3:1, como el chevron de `ListRow`.

Notas:
- Los controles que necesitan borde visible, como `SecondaryButton`, usan `Primary`; las opciones de respuesta, `OnSurfaceVariant`.
- Los pares con `*Container` solo valen para el texto y el trazo de su propio contenedor.
- Para recalcular a mano: luminancia relativa `L = 0,2126 R + 0,7152 G + 0,0722 B` (con canales sRGB linealizados: `c <= 0,04045 ? c/12,92 : ((c+0,055)/1,055)^2,4`) y ratio `(L1 + 0,05) / (L2 + 0,05)`, con `L1` la mayor.

## Marca

Spec: `docs/specs/0070-icono-y-splash.md`.

**Concepto.** Una «O» con forma de anillo de progreso (el mismo lenguaje que `ProgressRing`: trazo grueso con extremos redondeados), abierta arriba a la derecha, con una ✓ dentro. Se lee como la «O» de OpoStudy, como progreso y como respuesta correcta. Sin texto y sin detalles finos: se reconoce a 36 dp.

**Geometría** (lienzo de 108 × 108, el del icono adaptativo; centro en 54,54):
- Anillo: radio 20 y trazo de 8,5 (diámetro exterior 48,5). Hueco entre los 18° y los 72° medidos en el sentido de las agujas del reloj desde las 12; el anillo se dibuja en ese sentido, desde los 72° hasta los 18°.
- ✓: `M46.5,55 L51.5,60 L61.5,49`, mismo trazo de 8,5 con extremos y unión redondeados. El brazo largo apunta al hueco.
- El símbolo ocupa el 45 % del lienzo: queda dentro de la zona segura (círculo de 66) con 8,75 de margen, así que ninguna máscara del lanzador (círculo, «squircle», cuadrado redondeado, gota) lo recorta.

**Colores** (solo tokens existentes y pares ya validados en «Contraste»: `OnPrimary` sobre `Primary`, 7,45:1 en claro; `Primary` sobre `Background`, 10,17:1 en oscuro):

| Uso | Claro | Oscuro |
|---|---|---|
| Icono del lanzador | símbolo `OnPrimary` `#FFFFFF` sobre `Primary` `#2447C9` | igual (el icono no cambia con el tema) |
| Splash de Android 12+ | `#FFFFFF` sobre `Primary` `#2447C9` | `Primary` oscuro `#A8BBFF` sobre `Background` oscuro `#0E1014` |
| Splash de Android 7-11 | `#FFFFFF` sobre `#2447C9` | igual (`MauiSplashScreen` solo admite un color) |
| Icono temático (Android 13+) | el sistema tiñe el primer plano con los colores del fondo de pantalla | |

**Ficheros:**
- `src/OpoStudy.Mobile/Resources/AppIcon/appicon.svg` (fondo liso) y `appiconfg.svg` (símbolo), en el `MauiIcon` con `Color="#2447C9"`. MAUI genera el icono adaptativo y reutiliza el primer plano como capa `<monochrome>`, así que el icono temático de Android 13+ sale sin trabajo extra; por eso el primer plano tiene que ser de un solo color sobre transparente.
- `src/OpoStudy.Mobile/Resources/Splash/splash.svg`: el símbolo en un lienzo de 60 × 60 (`MauiSplashScreen` con `Color="#2447C9"` y `BaseSize="128,128"`: unos 104 dp de ancho).
- Android 12+: `Platforms/Android/Resources/drawable/splash_mark.xml` (el símbolo como `vector` de 240 dp con el mismo lienzo de 108: unos 108 dp de ancho dentro del círculo de 160 dp), `drawable/splash_animated.xml` (`animated-vector`), `animator/splash_*.xml`, colores `splashBackground` y `splashMark` en `values/colors.xml` y `values-night/colors.xml`, y `values-v31/styles.xml`, que redefine `Maui.SplashTheme` con el icono animado (fondo del icono = fondo del splash).
- README: `docs/assets/readme/icon.svg` (la parte visible del icono, 72 de 108, con esquinas redondeadas).

**Animación del splash (Android 12+).** Entrada de 1000 ms: el anillo se dibuja en 500 ms (`trimPathEnd`, `fast_out_slow_in`), después la ✓ en 300 ms y, al terminar, un rebote leve de escala (1 → 1,08 → 1, 200 ms). Los valores estáticos del vector son la marca completa: con «Quitar animaciones» (o si la animación no llega a arrancar) se ve entera desde el primer fotograma; si el splash se retira mientras se dibuja, desaparece con el fundido de salida en el fotograma en que estaba. Salida: `MainActivity` desvanece el splash en `Motion.SplashExitMilliseconds` (200 ms) en cuanto la app dibuja su primer fotograma (no se alarga), o lo quita sin animar si `Motion.AnimationsEnabled` es falso. Es decorativo, dura menos de 5 s y no parpadea.

**Uso.** Sin texto al lado ni dentro, sin cambiar proporciones ni colores fuera de la tabla, y sin rotarlo (el hueco va siempre arriba a la derecha). No se usa como icono dentro de la app: los iconos de la interfaz salen de la fuente `Icons`.

## Tipografía

Fuente Atkinson Hyperlegible Next (Regular y Bold), alias `AppRegular` y `AppBold`; licencia OFL (ver `src/OpoStudy.Mobile/Resources/Fonts/LICENSES.md`). El escalado de fuente del sistema está activo: no desactives `FontAutoScalingEnabled`.

| Estilo | Tamaño | Peso | Color | Uso |
|---|---|---|---|---|
| `DisplayLabel` | 28 | Bold | `OnSurface` | Título de la app / pantalla principal |
| `TitleLabel` | 22 | Bold | `OnSurface` | Títulos de sección |
| `SubtitleLabel` | 18 | Bold | `OnSurface` | Títulos de tarjeta |
| `BodyLabel` (implícito en `Label`) | 16 | Regular | `OnSurface` | Texto general |
| `CaptionLabel` | 14 | Regular | `OnSurfaceVariant` | Notas, texto secundario |

Los botones con texto van en Bold. Los tamaños son recursos `x:Double` (`FontSizeDisplay`, `FontSizeTitle`, `FontSizeSubtitle`, `FontSizeBody`, `FontSizeCaption`) y, para iconos, `FontSizeIcon` (24) y `FontSizeIconSmall` (18, dentro de un chip).

## Iconos

Fuente Material Symbols Rounded (licencia Apache 2.0, alias `Icons`), reducida a una instancia estática con solo los glifos que se usan (unos 5 KB, límite 100 KB). En XAML: `{x:Static res:Icons.Home}` con `xmlns:res="clr-namespace:OpoStudy.Mobile.Resources"`. Constantes en `src/OpoStudy.Mobile/Resources/Icons.cs`; un icono significa siempre lo mismo.

| Constante | Icono Material | Codepoint | Significado |
|---|---|---|---|
| `Home` | `home` | `U+E9B2` | Pestaña Inicio |
| `Progress` | `bar_chart` | `U+E26B` | Pestaña Progreso |
| `Settings` | `settings` | `U+E8B8` | Pestaña Ajustes |
| `Quiz` | `menu_book` | `U+EA19` | Test por tema |
| `MockExam` | `timer` | `U+E425` | Simulacro |
| `Review` | `autorenew` | `U+E863` | Repaso espaciado |
| `PracticalCase` | `description` | `U+E873` | Supuestos prácticos |
| `Streak` | `local_fire_department` | `U+EF55` | Racha (sustituye a 🔥) |
| `Freeze` | `shield` | `U+E9E0` | Protector de racha (sustituye a 🛡️) |
| `Correct` | `check` | `U+E668` | Correcto o cumplido (sustituye a ✓) |
| `Wrong` | `close` | `U+E5CD` | Incorrecto (sustituye a ✗) |
| `Close` | `close` | `U+E5CD` | Salir o cerrar (siempre con `SemanticProperties.Description`) |
| `Bookmark` | `bookmark` | `U+E8E7` | Pregunta marcada |
| `Explanation` | `lightbulb` | `U+E90F` | Explicación |
| `Next` | `arrow_forward` | `U+E5C8` | Continuar o siguiente; mes siguiente en el calendario |
| `Chevron` | `chevron_right` | `U+E5CC` | Fila navegable |
| `Back` | `arrow_back` | `U+E5C4` | Volver; mes anterior en el calendario |
| `Level` | `emoji_events` | `U+EA23` | Nivel y experiencia |
| `Offline` | `wifi_off` | `U+E648` | Sin conexión |
| `Warning` | `warning` | `U+F083` | Aviso |
| `Partial` | `contrast` | `U+EB37` | Criterio cumplido en parte (sustituye a ◐) |
| `ExpandMore` | `expand_more` | `U+E5CF` | Selector de lista (`Picker`) |
| `Calendar` | `calendar_today` | `U+E935` | Selector de fecha (`DatePicker`) |
| `Clock` | `schedule` | `U+EFD6` | Selector de hora (`TimePicker`) |
| `MoreOptions` | `more_vert` | `U+E5D4` | Más opciones de una fila (siempre con `SemanticProperties.Description`) |
| `Search` | `search` | `U+EF7A` | Buscar preguntas |

`Wrong` y `Close` comparten glifo (`close`), por eso `icons.txt` tiene una sola línea para ambos.

Estilos:
- `IconLabel` (`SuccessIconLabel`, `WarningIconLabel`, `ErrorIconLabel`): `Label` con la fuente `Icons` a 24 dp. Oculto al lector por defecto (`AutomationProperties.IsInAccessibleTree="False"`): si el icono es lo único que dice algo, hay que poner `SemanticProperties.Description` y `IsInAccessibleTree="True"`.
- `CalendarMarkIcon`: `IconLabel` a `FontSizeIconSmall` (18 dp) para la marca de un día del calendario de Estadísticas (`Correct` objetivo cumplido, `Freeze` protegido) y su leyenda; la actividad sin objetivo es el punto de texto «•».
- `IconButton`: botón de icono de 48×48 dp mínimo, sin fondo, `OnSurfaceVariant`. Exige `SemanticProperties.Description`.

### Cómo añadir un icono y regenerar la fuente

1. Descarga `MaterialSymbolsRounded[FILL,GRAD,opsz,wght].ttf` y su `.codepoints` de `google/material-design-icons` (carpeta `variablefont/`) a una carpeta temporal fuera del repo (`$SCRATCH`).
2. Busca el icono en el `.codepoints` (formato `nombre codepoint`) y añade una línea a `tools/fonts/icons.txt` con el formato `U+XXXX  # nombre`. Nunca escribas un codepoint de memoria.
3. Añade la constante a `Icons.cs` (`"\uXXXX"`) y la fila a la tabla de arriba.
4. Regenera la fuente (en Windows, `python -X utf8`):

```bash
pip install fonttools
python -X utf8 -m fontTools varLib.instancer "$SCRATCH/MaterialSymbolsRounded[FILL,GRAD,opsz,wght].ttf" FILL=0 GRAD=0 opsz=24 wght=400 -o "$SCRATCH/rounded.ttf"
python -X utf8 -m fontTools.subset "$SCRATCH/rounded.ttf" --unicodes-file=tools/fonts/icons.txt --layout-features='' --output-file=src/OpoStudy.Mobile/Resources/Fonts/MaterialSymbolsRounded.ttf
```

5. Comprueba que pesa menos de 100 KB y que su `cmap` tiene exactamente los codepoints de `icons.txt` (más `.notdef`).

## Espaciado

Escala de 4 (`Spacing.xaml`):

| Recurso | Valor |
|---|---|
| `SpaceXs` | 4 |
| `SpaceS` | 8 |
| `SpaceM` | 12 |
| `SpaceL` | 16 |
| `SpaceXl` | 24 |
| `SpaceXxl` | 32 |
| `PagePadding` (`Thickness`) | 16 |
| `CardPadding` (`Thickness`) | 16 |
| `CornerRadius` | 12 |
| `CornerRadiusLarge` | 20 (tarjeta destacada) |
| `CornerRadiusPill` | 999 (chips; indicador de la pestaña activa) |
| `CornerRadiusLargeShape`, `CornerRadiusPillShape` (`CornerRadius`) | Los mismos radios para `RoundRectangle`, que no acepta un `x:Double` |
| `MinTouchTarget` | 48 |
| `ListRowMinHeight` | 64 |
| `IconContainerSize` | 40 (fondo del icono de `ListRow`; el objetivo táctil es la fila entera) |
| `ListRowPadding`, `ChipPadding` (`Thickness`) | 12 y 12,4 |
| `ProgressRingSize`, `ProgressRingThickness` | 96 y 10 |
| `AnswerOptionStroke`, `AnswerOptionStateStroke` | 1 (opción neutra) y 2 (seleccionada, correcta o incorrecta; también el marco de la pregunta actual del índice del simulacro) |
| `HeaderPadding`, `ProgressBarMargin` (`Thickness`) | 8,8,8,0 y 16,0 (cabecera propia con botones de icono de 48 dp y la barra de progreso de debajo, en el test) |
| `AnswerLetterSize` | 28 (círculo con la letra de una opción de respuesta; crece con la fuente) |
| `StatementLineHeight` (`Typography.xaml`) | 1,05 (enunciado de una pregunta; Android lo multiplica sobre el interlineado propio de la fuente, ≈1,3, y queda en ≈1,35) |
| `IconCatalogCellWidth` | 88 (celda del catálogo de iconos de `StyleGuidePage`) |
| `DimmedOpacity` | 0,6 (elementos atenuados o no disponibles; nunca como único indicador de estado) |
| `GroupHeaderPadding` (`Thickness`) | 0,12,0,4 (cabecera de grupo en una lista agrupada) |
| `AnswerEditorMinHeight` | 160 (alto mínimo del editor de respuestas de los supuestos) |
| `ListHeaderPadding`, `ListFooterPadding` (`Thickness`) | 0,0,0,12 y 0,12,0,0 (separación de la cabecera y del pie de una lista con `CollectionView`) |
| `CalendarCornerRadius` (`CornerRadius`) | 8 (esquinas de cada día del calendario) |
| `CalendarCellGap` (`Thickness`) | 2 (margen de cada día del calendario; 4 dp entre celdas) |
| `IndexCellMargin` (`Thickness`) | 4 (margen de cada número del índice de preguntas del simulacro; celdas de 48 dp) |
| `IndexFrameCornerRadius` (`CornerRadius`) | 16 (marco de la pregunta actual del índice: `CornerRadius` + `IndexCellMargin`, concéntrico con la celda) |
| `CalendarTodayStroke` | 2 (grosor del borde del día de hoy en el calendario) |
| `ChartBarAreaHeight` | 96 (alto de las barras de la gráfica de notas de supuestos) |
| `ChartBarWidth` | 32 (ancho de una barra de la gráfica) |
| `ChartBarSlotWidth` | 56 (ancho mínimo de la columna de una barra: porcentaje, barra y fecha) |
| `DividerThickness` | 1 (grosor de `DividerLine`) |

## Estilos

Implícitos (se aplican solos): `ContentPage` (fondo), `Shell`, `Label` (Body + `OnSurface`), `Button` (principal), `Border` (tarjeta), `Entry` (campo de texto: fondo `Surface`, texto `OnSurface`, marcador `OnSurfaceVariant`, alto mínimo 48), `SearchBar` (igual que `Entry`, con el botón de borrar en `OnSurfaceVariant`), `ProgressBar` (progreso en `Primary`; la pista `Outline` se aplica en Android con `Platforms/Android/ProgressBarTrack.cs`, porque MAUI no tiene propiedad para ella), `Picker` (selector de lista: texto `OnSurface`, título `OnSurfaceVariant`, fondo transparente y alto mínimo 48; siempre dentro de un `SelectField`), `TimePicker` y `DatePicker` (igual, sin título; siempre dentro de un `SelectField`), `ActivityIndicator`, `RefreshView`, `CollectionView`.

Con clave:

| Clave | Para |
|---|---|
| `PrimaryButton` | Botón principal (base del `Button` implícito): alto mínimo real de 48 dp (en Android `ButtonInsets` quita los 6 dp de margen de MaterialButton) y texto con `WordWrap`, para que crezca al ampliar la fuente |
| `SecondaryButton` | Botón de contorno (borde `Primary`) |
| `TextButton` | Botón de texto, sin fondo; deshabilitado: sin fondo, texto `OnSurfaceVariant` y `DimmedOpacity` |
| `CardBorder` | Tarjeta (`Surface` + trazo `Outline`, base del `Border` implícito) |
| `DayDotBorder` | Punto de día (círculo de 32 dp): contorno si no se cumplió, relleno con `Success` si sí |
| `CalendarCell`, `CalendarWeekdayCell` | `Grid` de una celda del calendario mensual (`FlexLayout.Basis` de un séptimo del ancho; 48 dp de alto en `CalendarCell`) |
| `CalendarDayBorder` | Día del calendario: borde redondeado de 8 dp, sin relleno; los triggers pintan el estado (objetivo cumplido, actividad, hoy), siempre junto a una marca (`CalendarMarkIcon` con `Correct` o `Freeze`, o el punto de texto «•») |
| `ErrorLabel`, `SuccessLabel`, `WarningLabel` | Mensajes de estado (`WarningLabel` también para avisos de límite, borrador o conexión: siempre acompañado de texto) |
| `AnswerEditorStyle` | `Editor` multilínea de respuesta (supuestos): fondo `Surface`, texto `OnSurface`, alto mínimo `AnswerEditorMinHeight` (160 dp, ~6 líneas); se envuelve en un `Border` y crece con `AutoSize="TextChanges"` |
| `AnswerEditorBorder` | Marco del `Editor` de respuesta: tarjeta con trazo de 1 dp en `OnSurfaceVariant` (3:1, es un control; nunca `Outline`) y relleno `SpaceM` |
| `SelectFieldBorder` | Marco de un `SelectField`: tarjeta con trazo de 1 dp en `OnSurfaceVariant` (3:1, es un control; nunca `Outline`), esquinas de 12 dp, relleno horizontal `SelectFieldPadding` (12,0) y alto mínimo `MinTouchTarget`; la altura la pone el control nativo |
| `FieldLabel` | Etiqueta visible en negrita encima de un campo de formulario; oculta al lector porque el campo lleva el mismo texto en `SemanticProperties.Description` |
| `DividerLine` | Línea horizontal decorativa de `BoxView` (`Outline`, oculta al lector), p. ej. a los lados del separador «o» del inicio de sesión |
| `DisplayLabel`, `TitleLabel`, `SubtitleLabel`, `BodyLabel`, `CaptionLabel` | Tipografía |
| `IconLabel`, `SuccessIconLabel`, `WarningIconLabel`, `ErrorIconLabel` | Icono de la fuente `Icons` (ver «Iconos») |
| `IconButton` | Botón de icono de 48×48 dp, sin fondo, con `SemanticProperties.Description` obligatoria |
| `HeroCard`, `HeroLabel`, `HeroIcon` | Tarjeta destacada (`PrimaryContainer`, `CornerRadiusLarge`, sin trazo), su texto y su icono de estado (`OnPrimaryContainer`; los pares `Success`/`Error` sobre `PrimaryContainer` no están validados, así que el estado lo dice el texto al lado) |
| `Chip`, `ChipIcon`, `ChipLabel` | Chip en píldora sobre `PrimaryContainer`, con icono y texto en Bold |
| `AnswerOptionBorder`, `AnswerOptionSelected`, `AnswerOptionCorrect`, `AnswerOptionWrong` | Opción de respuesta: neutra (trazo de 1 dp en `OnSurfaceVariant`), seleccionada en el simulacro, aún sin corregir (`PrimaryContainer`, trazo de 2 dp en `Primary`, etiqueta «Seleccionada» en negrita con `AnswerSelectedLabel`, sin icono: no hay icono de «seleccionada»), correcta (`SuccessContainer`, trazo de 2 dp en `Success`) e incorrecta (`ErrorContainer`, trazo de 2 dp en `Error`). Cada estado lleva icono (`Correct` / `Wrong`) y etiqueta de texto («Correcta» / «Tu respuesta», con `AnswerCorrectLabel` / `AnswerWrongLabel`) |

En modo `Debug`, Ajustes tiene un botón "Catálogo de estilos" (ruta `styleguide`) para revisar todo en claro y oscuro (`adb shell cmd uimode night yes|no`).

## Componentes

Controles en `src/OpoStudy.Mobile/Views/Controls/` (namespace `OpoStudy.Mobile.Views.Controls`); su lógica pura de texto está en `OpoStudy.Mobile.Core.Controls`, con tests.

- **`ProgressRing`**: anillo de progreso de 96 dp (`GraphicsView` con `IDrawable`). Propiedades: `Progress` (0 a 1, se recorta), `TrackColor` (por defecto `Surface`), `ProgressColor` (`Primary`), `Thickness` y `Label` (nombre de lo que mide). Muestra el porcentaje centrado y expone `SemanticProperties.Description` («Label: 40 %»). La pista es decorativa. Anima el cambio en 200 ms solo si `Motion.AnimationsEnabled`.
- **`ListRow`**: fila navegable. Propiedades: `Icon`, `Title`, `Detail`, `Command` y `CommandParameter`; opcionales `Context` (línea pequeña sobre el título, una sola línea, que el lector oye primero), `TitleMaxLines` y `DetailMaxLines` (por defecto sin límite). Icono sobre `PrimaryContainer`, título en Bold, detalle en `CaptionLabel` y chevron en `OnSurfaceVariant`; `Surface` con trazo `Outline`. La fila entera es el objetivo táctil (alto mínimo 64) y el lector oye un solo elemento, «Title. Detail».
- **`SelectField`**: marco de un selector nativo (`Picker`, `DatePicker` o `TimePicker`, que se pone como contenido) con un icono de despliegue a la derecha. Propiedad `Icon` (por defecto `ExpandMore`; `Calendar` en fecha y `Clock` en hora). El icono es decorativo (oculto al lector) y no recibe el toque. Un toque en el icono o en el relleno abre el control (`IsOpen`), así que el campo entero es la zona táctil (48 dp mínimo); el marco queda fuera del árbol de accesibilidad y el único nodo es el control nativo. El texto se detiene donde empieza el icono, también con letra grande. El nombre accesible lo lleva el control nativo con su `SemanticProperties.Description`; si el control está deshabilitado, el campo entero se atenúa (`DimmedOpacity`). Una etiqueta visible encima es un `FieldLabel`. En Android, `SelectFieldPlatform` quita el fondo (subrayado) nativo de los tres controles y deja que el valor haga salto de línea. `IsVisible` va en el `SelectField`, no en el control.
- **Diálogos nativos de los selectores** (lista del `Picker`, calendario y reloj): usan los colores del sistema de diseño en claro y oscuro. Los recursos están en `Platforms/Android/Resources/values*/colors.xml` (`dialogSurface`, `dialogOnSurface`, `dialogAccent`, `dialogOnAccent`, que reflejan `Surface`, `OnSurface`, `Primary` y `OnPrimary`) y en `values/styles.xml`, que redefine `Maui.MainTheme.NoActionBar` (mismo padre que en MAUI, `Maui.MainTheme`, y los mismos atributos) para añadir `alertDialogTheme`, `materialAlertDialogTheme`, `android:datePickerDialogTheme` y `android:timePickerDialogTheme`. El calendario y el reloj tienen además estilo propio (`OpoStudy.DatePicker` y `OpoStudy.TimePicker`): la cabecera usa `dialogHeader` (`Primary` en claro y `PrimaryContainer` en oscuro, donde el sistema mantiene claro el texto de la cabecera) y el número elegido del reloj va en `OnPrimary` sobre `Primary` (`Resources/color/dialog_clock_numbers.xml`). Si cambian los tokens, hay que actualizar esos colores. La fuente de los diálogos sigue siendo la del sistema. Limitación conocida: si el tema del sistema cambia con la app abierta, los diálogos mantienen el tema con el que se abrió la app hasta reiniciarla.
- **`CollapsibleHeader`**: cabecera de un bloque plegable (`GradingPage`). Propiedades: `Title`, `IsExpanded`, `Description` (título y estado, p. ej. «Respuesta modelo, plegado») y `Command`. Chevron (`Chevron`) con rotación 0 (plegado) o 90 (desplegado), sin animación, y título que hace wrap en `Grid` `Auto,*`. Alto mínimo `MinTouchTarget`. Como `ListRow`, usa `NativeButton`: TalkBack oye un solo botón con su estado.
- **`AnswerOption`**: opción de respuesta del test (se usa en `QuizPage`, una por cada `QuizOptionItem`, y en `MockExamPage`). Propiedades: `Letter`, `Text`, `State` (`OptionState`: `Neutral`, `Selected`, `Correct`, `Incorrect`, `Dimmed`), `StateText` («Correcta», «Tu respuesta»), `Description` (lo que dice el lector: letra, texto y estado, lo pone quien la usa), `Command` y `CommandParameter`. Letra en círculo, texto y, tras corregir, icono más etiqueta. `Selected` (estilo `AnswerOptionSelected`, etiqueta «Seleccionada», sin icono) y `Correct` / `Incorrect` cambian el estilo del borde; `Dimmed` atenúa solo las opciones que no son ni la correcta ni la elegida. A diferencia de `ListRow`, cuando `Command` no puede ejecutarse la opción **no** se deshabilita ni se atenúa: conserva el contraste completo de sus estados, pero deja de ser pulsable. El lector oye un solo elemento, p. ej. «Opción C: …. Correcta», sin «desactivado»; antes de responder es un botón y después un elemento de texto sin acción de clic. Internamente usa `NativeButton` con `canClick`, que refresca el nodo de accesibilidad al cambiar el estado o la descripción.
- **Celda del índice del simulacro** (`IndexCellButton` en `Styles.xaml`, usada en `MockExamPage`): botón de 48 dp mínimo (crece con la escala de fuente) con el número de pregunta. En blanco: fondo `Surface`, borde de 1 dp en `OnSurfaceVariant`, texto `OnSurface`. Respondida: relleno y borde `Primary` con texto `OnPrimary` (DataTrigger en la vista). Pregunta actual: marco de 2 dp en `OnSurface` (un `Border` transparente detrás del botón, fuera del árbol accesible). Respondida y actual se distinguen en escala de grises por luminancia (relleno) y forma (marco), y el lector oye el estado como texto: «Pregunta 3, respondida, actual». La leyenda visible dice «Rellena: respondida. Con marco: pregunta actual.».
- **`HeroCard`, `Chip`, `IconButton`, bordes de opción de respuesta**: estilos de `Styles.xaml` (ver la tabla de estilos).

`StyleGuidePage` (Ajustes, solo en Debug) muestra todos los tokens y componentes. Incluye la opción de respuesta seleccionada, los iconos de estado (`SuccessIconLabel`, `ErrorIconLabel`, `WarningIconLabel`) y una muestra del índice del simulacro (celda en blanco, respondida y actual) y un `SelectField` de cada tipo (lista, fecha y hora).

## Forma

Esquinas de 12 dp en tarjetas y botones, 20 dp en la tarjeta destacada y píldora (999) en chips. Los trazos son de 1 dp; las opciones correcta e incorrecta usan 2 dp.

## Movimiento

`Motion` (`src/OpoStudy.Mobile/Motion.cs`):
- `AnimationsEnabled`: en Android, `ValueAnimator.AreAnimatorsEnabled()` (API 26 o superior; antes, `true`); en el resto, `true`.
- `FadeInAsync(VisualElement)`: fundido de 150 ms, o instantáneo con las animaciones desactivadas.
- `SplashExitMilliseconds`: fundido de salida del splash de Android 12+ (200 ms; ver «Marca»).
- Usos permitidos: fundido del contenido al pasar de cargando a éxito, avance de `ProgressRing` y `ProgressBar` (200 ms) y la entrada y salida del splash de Android 12+ (ver «Marca»). Nada más: ni celebraciones ni movimiento decorativo. Toda la información también está en texto (2.3.3).

## Accesibilidad

Objetivo: WCAG 2.2 AA en todas las pantallas. Cada requisito indica cómo se cumple en MAUI y cómo se comprueba.

| Requisito | Criterio WCAG | Cómo se cumple | Cómo se comprueba |
|---|---|---|---|
| Contraste de texto ≥ 4,5:1 | 1.4.3 | Solo pares de la tabla de texto | `ContrastCheck.cs` |
| Contraste de elementos gráficos y bordes de controles ≥ 3:1 | 1.4.11 | Tabla de elementos gráficos; `Outline` solo decorativo | `ContrastCheck.cs` |
| Zona táctil ≥ 48x48 dp | 2.5.8 (24 px; el proyecto exige 48 dp, como Android) | `MinTouchTarget` en estilos; iconos dentro de un contenedor de 48 dp. Excepción: los días del calendario de Progreso (unos 43x45 dp; siete columnas no caben a 48 dp en 360 dp de ancho), que cumplen 2.5.8 | `AuditUiDump.cs` |
| Texto ampliable al 200 % sin cortes ni solapes | 1.4.4 | `FontAutoScalingEnabled` activo; sin alturas fijas en contenedores de texto; `LineBreakMode="WordWrap"`; pantallas dentro de un `ScrollView` | `adb shell settings put system font_scale 2.0` y captura |
| Movimiento reducido | 2.3.3 | Si se añade una animación, no se reproduce cuando Android tiene las animaciones desactivadas (`ValueAnimator.AreAnimatorsEnabled()` en Android); la información nunca depende de la animación | Activar "Quitar animaciones" y repetir el flujo |
| El estado nunca se comunica solo con color | 1.4.1 | Texto o marca (icono `Correct`, `Wrong`, •) junto al color | Captura en escala de grises (`adb shell settings put secure accessibility_display_daltonizer_enabled 1` y `accessibility_display_daltonizer 0`) |
| Controles con nombre accesible | 4.1.2, 2.5.3 | Texto visible o `SemanticProperties.Description`; en controles con texto, el nombre contiene ese texto (mejor si empieza por él) | `AuditUiDump.cs` (`unlabeled`, `label-in-name`) y TalkBack |
| Cada texto se lee una vez | 1.3.1 | Si un contenedor lleva `SemanticProperties.Description`, sus etiquetas internas llevan `AutomationProperties.IsInAccessibleTree="False"`; si sus etiquetas ya se leen solas, el contenedor no lleva descripción. La etiqueta visible de un control cuya descripción la repite también se oculta | `--reading-order`: ningún texto repetido seguido |
| Acciones táctiles | 2.1.1, 4.1.2 | Un `TapGestureRecognizer` no lo ven ni TalkBack ni el teclado: la vista lleva además `TapButtonBehavior`, que la convierte en botón con la misma acción. Las listas `CollectionView` sin selección sacan su contenedor de cada elemento del foco (`CollectionItemFocus`, global en Android) | Teclado (`KEYCODE_TAB`) y `--reading-order` |
| Encabezados | 1.3.1 | `SemanticProperties.HeadingLevel`: `Level1` en el título de página y `Level2` en las secciones | TalkBack, navegación por encabezados |
| Avisos dinámicos | 4.1.3 | Los resultados y errores que aparecen sin cambiar de pantalla (corrección de una respuesta, error al enviar, tiempo agotado, error de carga y estado vacío que sustituyen al indicador de carga) se anuncian una vez con `IScreenReaderAnnouncer` | TalkBack |
| Orden de foco lógico | 2.4.3 | El orden del XAML sigue el orden visual; no se usa `TabIndex` salvo justificación | TalkBack, deslizar por la pantalla |
| Teclado y foco visible | 2.1.1, 2.1.2, 2.4.7, 2.4.11 | Todos los controles se alcanzan y se activan con teclado; el foco no queda atrapado, se ve y no lo tapan la cabecera ni el pie fijos | `adb shell input keyevent KEYCODE_TAB`, `KEYCODE_DPAD_*` y `KEYCODE_ENTER` |
| Orientación | 1.3.4 | La app no bloquea la orientación; el contenido se adapta al apaisado | Captura apaisada de cada pantalla |
| Alternativa al arrastre | 2.5.7 | Toda pantalla con `RefreshView` también recarga al volver a ella y ofrece «Reintentar» si hay error | Entrar de nuevo en la pantalla y forzar un error de red |
| Acceso sin pruebas cognitivas | 3.3.8 | En email y contraseña se puede pegar y el autorrelleno de Android ofrece las credenciales guardadas | Pegar en los campos y comprobar el autorrelleno |

### Auditoría del volcado de `uiautomator`

```bash
adb shell uiautomator dump --compressed /sdcard/ui.xml && adb pull /sdcard/ui.xml "$SCRATCH/ui.xml"
dotnet run tools/a11y/AuditUiDump.cs -- "$SCRATCH/ui.xml" --density <dpi> [--package <applicationId>] [--reading-order]
```

- `<dpi>` sale de `adb shell wm density`. `--package` vale por defecto el `ApplicationId` de la app; los nodos de otros paquetes (p. ej. `com.android.systemui`) se ignoran.
- `--compressed` deja solo los nodos importantes para la accesibilidad (lo más parecido a lo que recorre TalkBack) y consigue volcar pantallas que cambian cada segundo, como el simulacro en marcha; si falla con «could not get idle state», se repite.
- Reglas: `unlabeled` (control interactivo sin `text` ni `content-desc` en él ni en sus descendientes), `small-target` (ancho o alto menor de 48 dp, con 0,5 dp de tolerancia) y `label-in-name` (control con texto visible cuyo `content-desc` no lo contiene; 2.5.3). Los nodos cortados por el borde de la pantalla o de un scroll también salen; el PR justifica cada excepción.
- `--reading-order` añade, tras los hallazgos, la lista de lo que TalkBack debería leer, en el orden del árbol: los nodos interactivos (`clickable`; su nombre es su `content-desc` o, si no tiene, su `text` y, si no tiene, el de sus descendientes) y los textos que no están dentro de uno (`text`). Una línea por nodo: posición, tipo, nombre, límites y tamaño en dp. Sirve de lista esperada para recorrer la pantalla con TalkBack y marcar lo que no coincide.
- Código de salida: `0` sin hallazgos, `1` con hallazgos, `2` si el fichero no es válido.
- Los volcados y las capturas pueden contener datos del usuario de prueba: se guardan fuera del repo.

## Checklist de revisión visual

Se repasa en cada pantalla nueva o modificada; el PR la incluye marcada.

- **Jerarquía:** un solo `DisplayLabel` o `TitleLabel` por pantalla; una sola acción principal (`PrimaryButton`) visible a la vez; lo secundario con `SecondaryButton` o `TextButton`; la información más importante, arriba.
- **Espaciado:** solo tokens de `Spacing.xaml`, sin números sueltos; `SpaceM` dentro de tarjetas, `SpaceL` entre tarjetas.
- **Tipografía:** solo los estilos de la tabla; sin `FontSize` sueltos; como máximo tres tamaños por pantalla.
- **Color:** solo tokens; sin hex en las vistas; el color de estado siempre acompañado de texto o marca.
- **Iconografía:** iconos solo de la fuente `Icons`, sin emojis; siempre con una etiqueta visible o `SemanticProperties.Description`; un mismo icono significa siempre lo mismo (`Correct` correcto o cumplido, `Wrong` incorrecto, `Freeze` protector, `Streak` racha); los decorativos, ocultos al lector (`AutomationProperties.IsInAccessibleTree="False"`, que ya hace `IconLabel`).
- **Movimiento:** sin animaciones decorativas; si hay transición, menos de 300 ms y respetando "Quitar animaciones".
- **Estados:** cada pantalla con datos define cargando, vacío, error y éxito.
- **Estados vacíos:** el texto dice qué falta y qué hacer, y hay un botón a la acción (por ejemplo, "Aún no has hecho ningún test" + "Empezar un test"); nunca una lista en blanco.
- **Claro, oscuro y 200 %:** capturas en los tres casos, sin cortes ni solapes.
- **Auditoría:** `AuditUiDump.cs` sin hallazgos (o cada hallazgo, justificado en el PR).

## Patrones de pantalla

1. **Vista + ViewModel.** La página XAML hereda de `ViewModelPage`, recibe el ViewModel por constructor y declara `x:DataType` en la raíz y en cada `DataTemplate` (bindings compilados). El code-behind solo llama al constructor base: sin lógica.
2. **ViewModel sin MAUI.** Vive en `OpoStudy.Mobile.Core`, hereda de `ViewModelBase` (`IsBusy`, `ErrorMessage`, `HasError`), usa `[ObservableProperty]` (propiedades parciales) y `[RelayCommand]`. Nunca `async void`. Se prueba con xUnit sin emulador.
3. **Carga de datos.** `OnAppearingAsync` carga la primera vez; un `RefreshCommand` recarga y se enlaza a `RefreshView`. Estados: cargando (indicador + texto), éxito, error (mensaje en `ErrorLabel` + botón "Reintentar").
4. **Tarjeta.** `Border` con `CardBorder` y un `VerticalStackLayout` con `Spacing="{StaticResource SpaceM}"`; título con `SubtitleLabel`.
5. **Mensajes de error.** Siempre en español y sin detalles internos: salen de `ApiErrorMessages.From(exception)`.
6. **Navegación.** Rutas en `Routes` (Core) y navegación mediante `INavigationService`; los ViewModels no conocen `Shell`.
7. **Pantallas nuevas.** Registra ViewModel y página como `Transient` en `MauiProgram` y la ruta en `AppShell`.
8. **Avisos al lector de pantalla.** Los ViewModels reciben `IScreenReaderAnnouncer` (Core) por constructor y anuncian los resultados y errores que aparecen sin navegar (corrección de una respuesta, error al enviar, tiempo agotado) y también el error de carga o el estado vacío que sustituyen al indicador de carga. `ViewModelBase` anuncia cada `ErrorMessage` nuevo si recibe el anunciador; los demás avisos se anuncian con `Announce`. La implementación MAUI llama a `SemanticScreenReader.Default.Announce` y no hace nada con un mensaje vacío; está registrada como `Singleton`. En los tests se sustituye por un fake.
