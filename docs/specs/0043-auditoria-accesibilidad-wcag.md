# 0043 — Auditoría de accesibilidad WCAG 2.2 AA en toda la app

- **Issue:** #102
- **Milestone:** v0.7.0
- **Estado:** lista

## Objetivo
Durante el rediseño (spec 0042, sub-issues #132–#140) cada pantalla se revisó en claro, oscuro y al 200 %, y se auditó con `AuditUiDump.cs`, pero casi siempre solo en su estado de éxito y sin TalkBack. Esta spec cierra los huecos: recorre la app entera con TalkBack y con teclado, audita los estados que no se vieron (carga, vacío, error, simulacro en marcha…) y repite contraste, 200 %, «Quitar animaciones», escala de grises y apaisado en toda la app. Lo que se encuentre se corrige aquí. El resultado queda en una tabla de registro al final de esta spec.

## Alcance
**Incluye:**
- Las 16 pantallas de producción (todas las de `Views` salvo `StyleGuidePage`), la barra de pestañas, los diálogos del sistema (`DialogService`) y las notificaciones de recordatorio.
- Todos los estados de la tabla «Inventario» (§ App).
- Corregir los hallazgos y los huecos conocidos de la tabla «Huecos conocidos».
- Avisos al lector (`IScreenReaderAnnouncer`) en los ViewModels que todavía no los tienen.
- Una opción `--reading-order` en `tools/a11y/AuditUiDump.cs`.
- Ampliar la tabla de accesibilidad de `docs/diseno/sistema-diseno.md` con los criterios de WCAG 2.2 que hoy no recoge.

**No incluye:**
- iOS.
- Cambios visuales que no vengan de un hallazgo. El rediseño está cerrado.
- `StyleGuidePage`, que solo existe en Debug.
- La redacción de preguntas y supuestos. El contenido es texto plano y la app solo lo muestra.
- Los criterios AAA.
- El mensaje genérico de Ajustes sin conexión («Ha ocurrido un error inesperado»). Es texto y se lee bien; se mejorará en otra issue si hace falta.

## Diseño
### Dominio, API y datos
No aplica.

### App

#### Inventario: pantallas y estados
Cada fila se revisa con las comprobaciones de la tabla siguiente. «Ya visto» indica lo que se auditó en el rediseño; no hace falta repetirlo salvo que algo cambie.

| Pantalla | Estados que faltan | Ya visto |
|---|---|---|
| `StartupPage` | carga, error al arrancar sin red | — |
| `LoginPage`, `RegisterPage`, `ForgotPasswordPage` | error de validación, error de red, confirmación de envío | éxito (#140) |
| `HomePage` | carga, error, sin examen elegido, objetivo cumplido, racha en riesgo | éxito (#133, incluido TalkBack en `ListRow`) |
| `ExamsPage`, `TopicsPage` | carga, error, vacío | éxito (#134) |
| `QuizPage` | respuesta correcta e incorrecta, resumen final, error al enviar, diálogo de salir, diálogo de reportar, test de supuesto práctico | éxito (#134) |
| `MockExamsPage` | carga, error, vacío | éxito (#135) |
| `MockExamPage` | en marcha (pregunta e índice), aviso de 10/5/1 min, tiempo agotado y entrega automática, diálogo de salir, error al entregar | lista, resultado, poco tiempo (#135) |
| `PracticalCasesPage`, `PracticalCasePage` | carga, error, vacío, cuota agotada, envío a corrección, error al enviar | éxito (#136) |
| `GradingsPage`, `GradingPage` | corrección pendiente, en curso, fallida, marca `Partial`, fila pendiente en «Mis correcciones» | completada (#136) |
| `StatsPage` | carga, error, sin respuestas, error del calendario, mes sin actividad, día protegido | éxito (#137) |
| `SettingsPage` | carga inicial, sin exámenes, error al guardar, selector de hora, selector de objetivo | éxito y error sin red (#138) |
| Barra de pestañas | pestaña activa, atrás de Android | navegación (#139) |
| Notificaciones | recordatorio de objetivo y de racha en riesgo | — |

Cómo forzar cada estado (emulador y entorno local de Aspire, nunca producción):
- **Carga:** red lenta con `adb emu network delay gprs` y `adb emu network speed gsm` (se vuelve con `none` y `full`).
- **Error de red:** modo avión (`adb shell cmd connectivity airplane-mode enable`) o parar el recurso `api` en el panel de Aspire.
- **Vacío y «sin respuestas»:** un usuario de prueba nuevo, registrado con email.
- **Estados de corrección y cuota agotada:** `psql` sobre la BD local de Aspire (`docker exec <contenedor> sh -c 'PGPASSWORD="$POSTGRES_PASSWORD" psql -U postgres -d opostudy'`), cambiando el estado de una corrección de prueba o añadiendo correcciones del día; o parando el Worker para ver «en curso».
- **Avisos de tiempo del simulacro:** adelantar el reloj del emulador (`adb shell settings put global auto_time 0` y `adb shell cmd alarm set-time <ms>`).
- **Sin exámenes (Ajustes):** si no se puede forzar sin tocar el contenido, basta con el test unitario del ViewModel y la fila queda como «no visto» en el registro, con el motivo.

#### Comprobaciones por estado
| Comprobación | Criterio WCAG | Cómo |
|---|---|---|
| Sin hallazgos de `AuditUiDump.cs` | 2.5.8, 4.1.2 | Volcado de `uiautomator` en cada estado. Los hallazgos que no se corrijan se justifican en el registro. |
| 200 % sin cortes ni solapes | 1.4.4, 1.4.10 | `font_scale 2.0`, captura en claro. |
| Estado sin depender del color | 1.4.1 | Captura convertida a escala de grises (la captura de `screencap` ignora el filtro del daltonizador: se convierte a luminancia con un script fuera del repo) en los estados con color de estado. |
| Apaisado | 1.3.4, 1.4.10 | La app no bloquea la orientación: una captura apaisada por pantalla, en su estado de éxito. |
| Teclado | 2.1.1, 2.1.2, 2.4.3, 2.4.7, 2.4.11 | Con `adb shell input keyevent KEYCODE_TAB`, `KEYCODE_DPAD_*` y `KEYCODE_ENTER`: todos los controles se alcanzan y se activan, el foco se ve, no queda atrapado y no lo tapan la cabecera ni el pie fijos. |
| TalkBack | 1.3.1, 2.4.3, 4.1.2, 4.1.3 | Ver «Recorridos con TalkBack». |

Se hace una vez para toda la app, no por estado:
- **«Quitar animaciones»** (2.3.3): `animator_duration_scale 0` y `transition_animation_scale 0`; recorrido Inicio → test → resumen → Progreso, y simulacro. Nada se anima y no se pierde información.
- **Contraste** (1.4.3, 1.4.11): `ContrastCheck.cs` con código 0, y comprobar que ninguna vista usa un par de colores que no esté en sus tablas (los textos sobre `*Container`, los bordes de `CalendarDayBorder` y el foco de teclado incluidos).

#### Recorridos con TalkBack
Un `adb` no mueve el foco de TalkBack, así que los recorridos los hace una persona con el móvil o el emulador. Para que sea rápido, antes se prepara para cada pantalla la lista esperada con `AuditUiDump.cs --reading-order`, y la persona solo marca lo que no coincide.

Recorridos completos, de principio a fin:
1. Arranque → acceso con email → Inicio.
2. Inicio → Hacer un test → tema → responder (correcta e incorrecta) → resumen → volver a Inicio.
3. Simulacro: empezar → responder → índice → ir a una pregunta → entregar → resultado. Y salir a mitad con el diálogo.
4. Supuestos: lista → supuesto → enviar a corrección → «Mis correcciones» → corrección.
5. Pestañas: Progreso (calendario, cambio de mes, día) y Ajustes (examen, objetivo, recordatorio con selector de hora).
6. Reportar una pregunta y marcarla.
7. Cerrar sesión y recuperar contraseña.

En cada pantalla se comprueba:
- Al entrar se lee el título, y se anuncia como encabezado. Las secciones se navegan por encabezados.
- Cada control dice nombre, rol y estado: botón, pestaña seleccionada, opción elegida, interruptor activado, celda del calendario con su estado.
- El orden de lectura sigue el orden visual. No hay elementos leídos dos veces (p. ej. un `ProgressBar` y su texto), ni iconos decorativos.
- Los resultados y errores que aparecen sin navegar se anuncian (tabla «Avisos»).
- El contador del simulacro no se lee cada segundo; solo se anuncian los avisos de 10, 5 y 1 minutos y el tiempo agotado.

#### Avisos al lector (4.1.3)
Regla: todo mensaje que aparece sin cambiar de pantalla se anuncia una vez con `IScreenReaderAnnouncer`. Esto incluye el error o el vacío que sustituyen al indicador de carga. Ya lo hacen `Login`, `Register`, `ForgotPassword`, `Quiz` y `MockExam`. Faltan, al menos:

| ViewModel | Qué se anuncia |
|---|---|
| `HomeViewModel`, `ExamsViewModel`, `TopicsViewModel`, `MockExamsViewModel`, `PracticalCasesViewModel`, `GradingsViewModel`, `StatsViewModel`, `SettingsViewModel`, `StartupViewModel` | El error de carga. Si la lista queda vacía, el texto del estado vacío. |
| `StatsViewModel` | El error del calendario al cambiar de mes. |
| `SettingsViewModel` | Error al guardar el objetivo o el recordatorio. |
| `PracticalCaseViewModel` | Envío a corrección aceptado, cuota agotada y error al enviar. |
| `GradingViewModel` | Cambio de estado al refrescar: corrección terminada o fallida. |

El implementador repasa los 17 ViewModels por si hay más. Si la misma lógica se repite, se centraliza (p. ej., un método protegido en `ViewModelBase` que fija `ErrorMessage` y anuncia), siempre que no obligue a cambiar más de lo necesario.

#### Huecos conocidos
| Hueco | Origen | Qué hacer |
|---|---|---|
| La letra de `AnswerOption` se sale de su círculo de 28 dp al 200 % | #134, #135 | El círculo crece con la letra: `MinimumWidthRequest`/`MinimumHeightRequest` en vez de un tamaño fijo. |
| El simulacro en marcha no se puede volcar: `uiautomator` no llega a «idle» porque el contador cambia cada segundo | #135 | Reintentar el volcado en bucle hasta conseguir uno. Si no se consigue, se justifica en el registro y se cubre con teclado y TalkBack. |
| Celdas del índice del simulacro cortadas por el scroll (`small-target`) | #135 | Ya justificado; confirmarlo y anotarlo en el registro. |
| Celdas del calendario: zona táctil de 44 dp y los días con actividad fallida se leen «sin actividad» | #96 | Comprobar tras #137 y corregir si sigue: 48 dp y la descripción con el estado real. |
| `ProgressBar` leído dos veces | #90 | Comprobar en Inicio, test y simulacro; si se repite, ocultar del lector el elemento redundante. |
| La cabecera plegable de `GradingPage` no se ajustaba al 200 % | #99 | Comprobar que `CollapsibleHeader` (#136) lo resolvió. |
| Las notificaciones empiezan por emoji («🎯 Objetivo diario», «🔥 Tu racha…»): TalkBack lee «diana» y «fuego» | `ReminderMessages` | Quitar los emojis del texto y actualizar sus tests. |
| `RefreshView` solo se recarga arrastrando | 2.5.7 | Comprobar que cada pantalla con `RefreshView` (Inicio, Exámenes, Temas, Simulacros, Supuestos, Correcciones, Progreso, Ajustes) recarga también al volver a ella y ofrece «Reintentar» en el error. Si alguna no, se corrige. |
| Acceso con contraseña | 3.3.8 | Comprobar que se puede pegar en los campos de email y contraseña, y que el autorrelleno de Android ofrece las credenciales guardadas. |

#### `AuditUiDump.cs --reading-order`
Opción nueva. Además de los hallazgos, escribe en la salida estándar la lista de lo que TalkBack debería leer, en el orden del árbol: los nodos interactivos (con su nombre, el de sus descendientes si no tienen uno propio) y los nodos con `text` o `content-desc` que no están dentro de un nodo interactivo. Una línea por nodo: posición, `clickable` o `text`, nombre y límites en dp. No cambia el código de salida. Se documenta en `sistema-diseno.md`, junto al resto de la auditoría.

#### Documentación
En la tabla de accesibilidad de `docs/diseno/sistema-diseno.md` se añaden filas para: teclado y foco visible (2.1.1, 2.1.2, 2.4.7, 2.4.11), orientación (1.3.4), alternativa al arrastre (2.5.7), acceso sin pruebas cognitivas (3.3.8), y la regla ampliada de avisos al lector (incluye errores de carga y vacíos).

#### Registro de la auditoría
Al implementar, se añade al final de esta spec una sección «Registro» con una fila por pantalla y estado: 200 %, auditoría, grises, apaisado, teclado, TalkBack y notas (hallazgo, corrección o justificación). Los volcados y las capturas pueden contener datos del usuario de prueba y se guardan fuera del repo.

## Seguridad
Sin cambios de API ni de datos. Los volcados, capturas y logs de TalkBack se quedan fuera del repo. Las manipulaciones de BD solo en la BD local de Aspire.

## Criterios de aceptación
- [ ] Todas las filas del inventario tienen su fila en el registro, con cada comprobación hecha o con el motivo por el que no se pudo.
- [ ] Los 7 recorridos con TalkBack se completan sin bloqueos: título como encabezado, nombre, rol y estado de cada control, orden lógico, sin lecturas duplicadas.
- [ ] Todos los controles se alcanzan y se activan con teclado, el foco se ve y nada lo tapa.
- [ ] `AuditUiDump.cs` no da hallazgos sin justificar en ningún estado auditado.
- [ ] Al 200 % y en apaisado no hay cortes ni solapes; la letra de `AnswerOption` cabe en su círculo.
- [ ] Con «Quitar animaciones» nada se anima y no se pierde información; en escala de grises todo estado se distingue.
- [ ] `ContrastCheck.cs` termina con código 0 y ninguna vista usa un par fuera de sus tablas.
- [ ] Los ViewModels de la tabla «Avisos» anuncian sus mensajes, con tests.
- [ ] Las notificaciones de recordatorio no llevan emojis.
- [ ] Todos los huecos conocidos están corregidos o justificados en el registro.
- [ ] `AuditUiDump.cs --reading-order` funciona y está documentado; `sistema-diseno.md` recoge los criterios nuevos.
- [ ] `dotnet build OpoStudy.Backend.slnf` y `dotnet build src/OpoStudy.Mobile -f net10.0-android` (con `--no-incremental`) compilan sin warnings, y los tests siguen en verde.

## Plan de tests
- **Unitarios (Core, xUnit + Shouldly, con el fake de `IScreenReaderAnnouncer`):**
  - Cada ViewModel de la tabla «Avisos»: el error de carga, el vacío y los mensajes de acción se anuncian una sola vez, y no se anuncia nada en el éxito normal.
  - `GradingViewModel`: anuncia el cambio a terminada o fallida, y no repite el anuncio si el estado no cambia.
  - `ReminderMessages`: los títulos y textos no contienen emojis.
- **Integración:** no aplica.
- **Manual (emulador):** inventario completo con las comprobaciones por estado, «Quitar animaciones» y contraste una vez, y los 7 recorridos con TalkBack (persona). Resultado en el registro.
- **Herramienta:** `AuditUiDump.cs --reading-order` sobre un volcado de Inicio y de Ajustes; la lista coincide con lo que lee TalkBack en esas pantallas.

## Registro
Emulador Pixel (1080x2340, 440 dpi, API 35), entorno local de Aspire, 4 de diciembre de 2026. Volcados con `uiautomator dump --compressed` y `AuditUiDump.cs --reading-order`. Leyenda: ✔ hecho sin hallazgos pendientes; ⚠ hallazgo corregido en esta rama; ✱ excepción justificada; — no aplica; ⏳ pendiente (motivo en notas).

| Pantalla | Estado | 200 % | Auditoría | Grises | Apaisado | Teclado | TalkBack | Notas |
|---|---|---|---|---|---|---|---|---|
| Inicio | éxito, objetivo cumplido, sin conexión | ✔ | ⚠ | ✔ | ✔ | — | ⏳ | Los días de la racha se leían «X: …» (TalkBack dice «equis») y repetían la letra: ahora nombre completo del día y la letra, oculta al lector. Barra de nivel leída dos veces: oculta (la etiqueta ya lo dice). |
| Inicio | carga | — | — | — | — | — | — | No se pudo ver: con red GPRS (`adb emu network delay gprs`) la API local responde al instante y la app muestra lo guardado. Cubierto por los tests de los avisos. |
| Exámenes, Temas | éxito, sin conexión | ✔ | ⚠ | — | ✔ | ⚠ | ⏳ | Cada fila de `CollectionView` tenía dos paradas de foco (contenedor sin nombre + `ListRow`): corregido de forma global con `CollectionItemFocus`. Etiquetas de «Preguntas por test» y de los interruptores leídas dos veces: ocultas. ✱ La última fila sale `small-target` porque la corta el scroll. |
| Test | pregunta, incorrecta, correcta, resumen | ✔ | ⚠ | ✔ | ✔ | ✔ | ⏳ | «Reportar error en la pregunta» se anunciaba «Reportar un error…» (2.5.3): se quita la descripción. Barra de progreso leída dos veces («Pregunta N de M»): oculta. Círculo de la letra al 200 % y al volver al 100 %: ahora se mide sin restricciones y queda redondo. ✱ El título del tema se trunca a dos líneas en la cabecera; TalkBack lo lee entero y está completo en Temas. |
| Simulacros | lista, sin conexión | — | ⚠ | — | — | — | ⏳ | La tarjeta del ejercicio leía su descripción y luego cada etiqueta: se quita la descripción (el título sigue siendo encabezado). |
| Simulacro | en marcha, opción elegida, diálogo de salir | — | ✔ | ✔ | — | — | ⏳ | El volcado comprimido sí funciona con el contador en marcha. ✱ «Dejar en blanco» sale `small-target` porque la corta el scroll. Avisos de 10/5/1 min y entrega: ya en #135 y en tests. |
| Supuestos | lista, sin conexión, supuesto, campos | — | ✔ | — | — | ✔ | ⏳ | «Enviar a corregir» desactivado sin respuestas: el teclado lo salta, correcto. ✱ Campo cortado por el scroll. |
| Correcciones | lista, completada, fallida, en curso | — | ⚠ | — | — | — | ⏳ | Estados fallida y en curso forzados con `psql` y restaurados. Cada criterio de la rúbrica se leía tres veces (descripción del bloque + etiquetas): se quita la descripción del bloque. |
| Progreso | éxito, sin conexión, calendario, día elegido | — | ⚠ | ✔ | ✔ | ⚠ | ⏳ | Mosaicos y tarjetas de tema repetían cada texto: etiquetas internas ocultas. Cabecera L-M-X… oculta (cada día ya dice su fecha). Los días solo respondían al toque: ahora `TapButtonBehavior` los hace botón (TalkBack y Intro). ✱ Días de unos 43x45 dp (2.5.8 se cumple; 48 dp no caben en 7 columnas). |
| Ajustes | éxito, error sin conexión | ✔ | ⚠ | — | ✔ | — | ⏳ | «Oposición», «Avisarme cada día» y «Hora del aviso» se leían dos veces: la etiqueta se oculta (y la del selector de hora ahora coincide). ✱ «Cerrar sesión» cortado por el scroll. |
| Aviso «Sin conexión» (`OfflineBanner`) | todas las pantallas | — | ⚠ | — | — | — | ⏳ | Se leía dos veces (descripción del borde + etiqueta): se quita la descripción. |
| Barra de pestañas | pestaña activa | — | ✔ | — | ✔ | — | ⏳ | La pestaña activa no es pulsable y lee su nombre. |
| Acceso: entrar, crear cuenta, recuperar contraseña | vacío, errores de validación, registro | — | ⚠ | — | — | ✔ | ⏳ | **Seguridad:** MAUI construía el texto de accesibilidad de un `Entry` con descripción como «descripción, texto», así que en los campos de contraseña la contraseña quedaba en claro en el árbol de accesibilidad. Corregido con `PasswordEntrySemantics` (texto oculto como en Android; la descripción va como pista). Los errores aparecen y se anuncian (#140). Al crear la cuenta, Android ofrece guardar la contraseña (3.3.8). ✱ Con el teclado abierto, la página se desplaza hacia arriba y oculta la barra de navegación (`AdjustPan` de MAUI); el campo con el foco sigue visible y el botón atrás del sistema funciona. |
| Usuario nuevo | Inicio sin racha, Progreso sin respuestas, «Mis correcciones» vacía, Ajustes | — | ✔ | — | — | — | ⏳ | Usuario de prueba con correo `@example.com` en el proyecto de Firebase de desarrollo. Con una sola oposición, «Hacer un test» va directo a Temas, así que el selector de Exámenes vacío no se ve (cubierto por tests). ✱ Días del calendario, como arriba. |
| Notificaciones | recordatorio, racha en riesgo | — | — | — | — | — | — | Sin emojis (tests de `ReminderMessages`). |

Una vez para toda la app:
- **«Quitar animaciones»:** Inicio, Progreso y test con `animator_duration_scale 0`: el anillo y las barras aparecen ya con su valor; no se pierde información. ✔
- **Contraste:** `ContrastCheck.cs` termina con código 0. ✔
- **Foco de teclado:** visible (resaltado gris del sistema sobre filas, opciones y días), sin trampas. ✔

Decisión: el título de cada página apilada se lee dos veces (barra de navegación y encabezado de la página). No incumple WCAG y se deja así para no cambiar el diseño.
