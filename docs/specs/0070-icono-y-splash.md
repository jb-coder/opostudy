# 0070 — Icono de la app y pantalla de inicio animada

- **Issue:** #226
- **Milestone:** v0.13.0
- **Estado:** implementada

## Objetivo
La app sigue con el icono y el splash de la plantilla de MAUI (el logotipo «.NET» sobre `#1E5AA8`, un azul que ni siquiera es el `Primary` del sistema de diseño). Se diseña una marca propia de OpoStudy, se usa en el icono del lanzador y en el splash, y el splash de Android 12+ se anima con una animación corta que respeta «Quitar animaciones».

## Alcance
**Incluye:**
- Marca: un símbolo vectorial (SVG) original, sin texto, legible a 48 dp.
- Icono adaptativo de Android (fondo + primer plano) y, si MAUI lo permite sin trucos frágiles, capa monocroma para los iconos temáticos de Android 13+.
- Splash estático para Android 7-11 (el de MAUI, `MauiSplashScreen`) con la nueva marca.
- Splash animado en Android 12+ (API de SplashScreen del sistema): `AnimatedVectorDrawable` de ≤ 1000 ms y animación de salida corta.
- Tema oscuro en el splash de Android 12+.
- Documentar la marca en `docs/diseno/sistema-diseno.md` (sección «Marca»).

**No incluye:**
- Recursos para la ficha de Google Play (icono 512 px, gráfico de funciones): se harán al publicar.
- iOS, Windows y Mac Catalyst (la app es Android primero; los `MauiIcon`/`MauiSplashScreen` comunes les servirán sin trabajo extra).
- Pantallas de introducción u onboarding después del splash.
- Lottie u otras dependencias nuevas: todo con recursos nativos de Android.

## Diseño
### Dominio
Sin cambios.

### API
Sin cambios.

### Datos
Sin cambios.

### App
**Concepto de la marca.** Una «O» con forma de anillo de progreso (el mismo lenguaje que el control `ProgressRing` de la app) abierto en la parte superior derecha, con una marca de verificación (✓) dentro. Se lee como «O» de OpoStudy, como progreso y como respuesta correcta. Trazos gruesos con extremos redondeados y geometría simple: nada de detalles finos que desaparezcan a 48 dp. Quien implementa puede ajustar proporciones, grosor y la apertura del anillo, pero no el concepto.

**Colores** (tokens existentes, nada de colores nuevos):
| Uso | Claro | Oscuro |
|---|---|---|
| Fondo del icono | `Primary` `#2447C9` | igual (el icono del lanzador no cambia con el tema) |
| Símbolo del icono | `OnPrimary` `#FFFFFF` | igual |
| Fondo del splash (12+) | `Primary` `#2447C9` | `Background` oscuro `#0E1014` |
| Símbolo del splash (12+) | `#FFFFFF` | `Primary` oscuro `#A8BBFF` |
| Splash 7-11 (`MauiSplashScreen`) | fondo `#2447C9`, símbolo blanco | igual (MAUI solo admite un color) |

**Ficheros:**
- `Resources/AppIcon/appicon.svg` (fondo `Primary` liso) y `appiconfg.svg` (símbolo blanco). El símbolo dentro de la zona segura del icono adaptativo: el círculo central de 66/108 del lienzo (con `MauiIcon` el primer plano se escala; comprueba el resultado con la máscara circular y la de «squircle»). `MauiIcon` pasa a `Color="#2447C9"`.
- `Resources/Splash/splash.svg`: el símbolo blanco; `MauiSplashScreen Color="#2447C9"`.
- Icono monocromo (Android 13+): si MAUI genera `mipmap-anydpi-v26/appicon.xml` sin `<monochrome>` y no hay forma soportada de añadirlo (propiedad de `MauiIcon` o recurso que no choque con el generado), se deja fuera y se anota en esta spec; no se parchean ficheros de `obj/`.
  **Resultado:** no hace falta nada. El Resizetizer de MAUI 10 (`Microsoft.Maui.Resizetizer` 10.0.20) ya escribe `<monochrome android:drawable="@mipmap/appicon_foreground" />` en `appicon.xml` y `appicon_round.xml` (comprobado con `aapt2 dump xmltree` sobre el APK). Como `appiconfg.svg` es un símbolo de un solo color sobre transparente, el sistema lo usa como máscara y el icono temático sale bien (comprobado en el lanzador de Pixel con los iconos temáticos activos).
- Android 12+: `Platforms/Android/Resources/drawable/splash_animated.xml` (`animated-vector` con el símbolo como `vector`, colores por `@color/` para que el tema oscuro use `values-night`) y sus animadores. Los colores en `values/colors.xml` y `values-night/colors.xml` (nombres en inglés, p. ej. `splashBackground`, `splashMark`).
- Tema: `values-v31/styles.xml` (y lo necesario en `values-night-v31` si los colores no bastan) redefine `Maui.SplashTheme` para API 31+ con `android:windowSplashScreenBackground`, `android:windowSplashScreenAnimatedIcon`, `android:windowSplashScreenAnimationDuration` y `android:windowSplashScreenIconBackgroundColor` transparente o igual al fondo, conservando el resto del tema de MAUI (mismo patrón que `values/styles.xml` con `Maui.MainTheme.NoActionBar`: antes de redefinir, mira qué define MAUI en ese estilo y mantenlo). El icono animado del splash ocupa como máximo el círculo de 160 dp de un lienzo de 240 dp: el símbolo va dentro, con margen.

**Animación de entrada (Android 12+, ≤ 1000 ms):**
1. El anillo se dibuja de 0 a su longitud final (`trimPathEnd`), ~500 ms, `fast_out_slow_in`.
2. La ✓ se dibuja después (`trimPathEnd`), ~300 ms, con un leve rebote de escala (1,0 → 1,08 → 1,0) al terminar.
El último fotograma y los valores estáticos del vector son la marca completa: con «Quitar animaciones» activo (o si la animación no llega a arrancar) se ve la marca entera. Si la app está lista antes de que acabe, el splash se retira en el fotograma en que esté: no se alarga para completarla.

**Animación de salida (Android 12+):** en `MainActivity`, `SplashScreen.SetOnExitAnimationListener` (API 31+, sin AndroidX core-splashscreen) desvanece la vista del splash (alfa 1 → 0, ~200 ms) y la quita al terminar. Si `Motion.AnimationsEnabled` es falso, se quita sin animar. La duración, como constante en `Motion` (`SplashExitMilliseconds`). El splash no se alarga artificialmente: se va en cuanto la app está lista.

**Accesibilidad:** el splash es decorativo y no lleva información; la animación es corta (< 5 s) y no parpadea (WCAG 2.3.1, 2.2.2). El nombre accesible del lanzador sigue siendo «OpoStudy» (`ApplicationTitle`).

## Seguridad
Sin datos ni secretos. Los SVG y XML son originales; nada de recursos de terceros con licencia.

## Criterios de aceptación
- [x] El lanzador muestra el nuevo icono con máscara circular y «squircle», sin recortar el símbolo y legible a tamaño de lanzador.
- [x] Android 12+ (emulador API 35): el splash muestra la marca animada (anillo y luego ✓) sobre `Primary` en claro y sobre `Background` oscuro con símbolo `#A8BBFF` en oscuro; la entrada dura ≤ 1000 ms y la salida es un fundido corto.
- [x] Con «Quitar animaciones» activo, el splash muestra la marca completa y se va sin fundido.
- [ ] Android 7-11 (si hay imagen de emulador disponible; si no, se indica): splash estático con la nueva marca sobre `#2447C9`. *No hay imagen de emulador anterior a la API 35 instalada: solo se ha comprobado que el APK lleva `drawable-*/splash.png` con la nueva marca y `maui_splash_color` = `#2447C9`.*
- [x] Icono temático monocromo en Android 13+, o la spec explica por qué se ha dejado fuera.
- [x] No queda rastro del logotipo de plantilla ni de `#1E5AA8` (en código, recursos y README; la spec 0007 lo sigue citando como historia).
- [x] `sistema-diseno.md` tiene la sección «Marca» (concepto, colores, ficheros, tamaños, animación).
- [x] `dotnet build src/OpoStudy.Mobile -f net10.0-android` sin warnings; tests de `OpoStudy.Mobile.Core.Tests` en verde.

## Plan de tests
- Unitarios: ninguno nuevo (no hay lógica en Core); la suite existente sigue en verde.
- Integración: ninguno.
- Manual (emulador `jaba_survivol_api35`, capturas en el scratchpad): lanzador; splash en claro y oscuro (varias capturas seguidas con `adb exec-out screencap` justo tras `adb shell am start -W`, o `adb shell screenrecord` corto); «Quitar animaciones» (`adb shell settings put global animator_duration_scale 0`, y restaurar a 1); iconos temáticos si se implementan.
