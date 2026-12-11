# Changelog

Todos los cambios relevantes de este proyecto se documentan en este fichero.

El formato sigue [Keep a Changelog](https://keepachangelog.com/es-ES/1.1.0/) y el proyecto usa [Versionado Semántico](https://semver.org/lang/es/).

## [Unreleased]

## [0.13.0] - 2026-12-11

Supuestos y extras: cuenta atrás y segundo intento en los supuestos prácticos, widget de Android y fichas de repaso del Bloque I.

### Añadido

- Widget de Android «OpoStudy: estudiar hoy»: muestra en la pantalla de inicio tu racha, el objetivo de hoy (`3/10` o «Cumplido») y los repasos pendientes del examen seleccionado, con tema claro y oscuro y descripción para TalkBack. Se actualiza al responder, al terminar un test, al volver a Inicio y cada 3 horas, y solo lee datos del dispositivo (sin red). Al tocarlo abre «Estudiar hoy» (con un test abierto solo trae la app al frente); al cerrar sesión pasa a «Abre OpoStudy para empezar».
- Cuenta atrás en los supuestos prácticos: al abrir un supuesto de desarrollo o de tipo test, un interruptor «Cuenta atrás» (que recuerda tu última elección) muestra un reloj con los minutos del supuesto. La app avisa en pantalla y con TalkBack a los 5 minutos y al acabarse el tiempo, sin bloquear nada: el reloj sigue contando el tiempo de más. El tiempo empleado se mide siempre, sin contar la app en segundo plano, y se conserva al salir y volver (también tras cerrar la app). «Reiniciar tiempo» lo pone a cero. La corrección de un supuesto de desarrollo muestra el tiempo empleado frente a sus minutos, y el resultado del tipo test también (#200).
- Segundo intento en los supuestos: en una corrección completada, «Reintentar» abre el editor con las respuestas de esa corrección (y el reloj a cero) para mejorarlas y volver a enviarlas; «Repetir supuesto» pasa a llamarse «Empezar de cero». El resultado compara el intento nuevo con el anterior: la nota total, la nota de cada apartado y los puntos de cada criterio, con icono, signo y texto para TalkBack. Enviar las mismas respuestas que una corrección anterior de ese supuesto se rechaza sin gastar cuota ni llamar al corrector. El XP de la nota solo premia superar tu mejor nota en ese supuesto (el objetivo diario, la racha y su bonus siguen igual) (#201).
- Fichas de repaso: tablas de consulta rápida con plazos, órganos, mayorías y cifras del Bloque I, y cada fila cita su artículo. En Temas, «Fichas de repaso» lista las fichas agrupadas por tema y cada ficha muestra sus tablas como tarjetas (la primera celda como título y «columna: valor» debajo) con la fecha de comprobación contra el BOE y enlaces «Ver en el BOE». Viajan con el contenido sin conexión (`offline-content` las incluye y su ETag cambia al cambiar una ficha), así que se leen sin red una vez descargadas. El formato es `content/exams/<exam>/review-sheets/<slug>.json` con su JSON Schema; el importador lo valida (fuentes del BOE, tema existente, celdas que cuadran con las columnas) y lo importa a la tabla `review_sheets`. Contenido inicial: plazos de la LPAC (actividad, acto y procedimiento) y mayorías del régimen local (#203).

### Cambiado

- Tarjetas y notas más robustas: los endpoints de tarjetas exigen autorización explícita, el mazo se calcula en la base de datos por lotes (sin quedarse vacío si los primeros candidatos no son elegibles), solo la primera valoración diaria de una tarjeta suma XP y cuenta para el objetivo diario, y el límite de notas por usuario se respeta también con peticiones simultáneas (#231).

## [0.12.0] - 2026-12-11

Estudio más eficaz: tiempo por pregunta y ritmo, repetir tests y configuraciones guardadas, repaso espaciado con FSRS, modo tarjeta, notas personales y buscador de preguntas.

### Añadido

- Tiempo por pregunta y ritmo de examen: la app mide sola cuánto tardas en cada pregunta del test (también sin conexión), del simulacro y del examen oficial, sin contar el tiempo con la app en segundo plano ni los tiempos de más de 5 minutos. Estadísticas tiene una tarjeta «Ritmo» con tu tiempo medio por pregunta frente al del examen, un veredicto a partir de 20 respuestas, el ritmo por tema y la evolución de las últimas 8 semanas. El resultado del simulacro compara tu ritmo con el del examen, proyecta cuánto tardarías en hacerlo entero, señala las 3 preguntas en las que más tardaste y muestra el tiempo de cada una en la corrección (#194).
- Repetir test y configuraciones guardadas: el resumen de un test (al terminarlo o desde el historial) tiene «Repetir test», que crea uno nuevo con las mismas preguntas en otro orden sin tocar el original. En Test personalizado puedes guardar con nombre la combinación de temas, filtro y número de preguntas, y lanzarla, renombrarla o borrarla después. Ambas cosas funcionan sin conexión; las configuraciones se guardan en el móvil (#195).
- Repaso espaciado con FSRS: las cajas de Leitner se sustituyen por el algoritmo FSRS-6, que guarda la estabilidad y la dificultad de cada pregunta y calcula la próxima fecha para que la probabilidad de recordarla sea tu retención objetivo, con menos repasos para la misma retención. Un fallo cuenta como «Otra vez» y un acierto con «Dudo» como «Difícil». En Ajustes eliges la retención objetivo (80, 85, 90 o 95 %; 90 % por defecto) y solo afecta a las respuestas siguientes. Tus repasos pendientes se conservan con sus fechas (#197).
- Modo tarjeta: repasa sin opciones. La tarjeta muestra el enunciado, la giras para ver la respuesta, la explicación, la referencia y el enlace a la fuente, y dices si la sabías. Se abre desde Temas (interruptor «Modo tarjeta», por tema, todo el temario o solo marcadas) y desde «Estudiar hoy» con los repasos pendientes. Cada tarjeta cuenta como una respuesta para el objetivo diario y la racha, da 2 XP fijos y actualiza el repaso espaciado (FSRS) como acierto o fallo, pero no crea tests ni toca falladas ni estadísticas. Las preguntas que dependen de las opciones («todas las anteriores», «la falsa»…) no salen como tarjeta. Necesita conexión (#196).
- Notas personales: tras responder una pregunta puedes apuntar un truco, una regla o una duda (hasta 1000 caracteres, máximo 2000 notas) con «Añadir nota» / «Editar nota». La nota aparece siempre después de responder: con el feedback en el test, en todas las preguntas del resumen y del historial, y al girar la tarjeta en el modo tarjeta. «Mis notas», accesible desde Temas, lista las de la oposición y permite hacer un test con sus preguntas (modo «Preguntas con nota», que cuenta para el objetivo diario, la racha y el XP). Las notas se crean y editan también sin conexión y se sincronizan al volver la conexión (gana la última edición); tras reinstalar vuelven del servidor, y al borrar la cuenta se borran (#198).
- Buscador de preguntas: «Buscar preguntas», en Temas, encuentra las preguntas de la oposición por un concepto («silencio administrativo», «RAID 5»…) buscando en los enunciados, las respuestas, las aclaraciones y tus notas, sin distinguir mayúsculas ni acentos. Los resultados salen agrupados por tema y cada uno se despliega en el sitio con la respuesta correcta, la aclaración, la referencia legal y tu nota. Con «Hacer test con estos resultados» creas un test (modo «Resultados de búsqueda», que cuenta para el objetivo diario, la racha y el XP). Con conexión busca el servidor (con variantes como singular y plural, frases entre comillas y «-palabra» para excluir); sin conexión, o si falla, busca en la copia descargada, que exige que cada palabra empiece como alguna de la pregunta. Muestra las 50 más relevantes (#199).

### Cambiado

- Icono propio de la app y pantalla de inicio animada en Android 12 o posterior (#226).

## [0.11.0] - 2026-12-10

Escaparate y entrenador diario: README renovado, exámenes oficiales, sesión «Estudiar hoy», enlaces al BOE, avisos de cambios normativos y estrategia con penalización.

### Añadido

- Exámenes oficiales de convocatorias anteriores en Simulacros, con las preguntas, el orden, el tiempo y la penalización del examen real, la plantilla definitiva (anuladas y reservas incluidas) y una nota por partes. Cada pregunta trae su aclaración y su fuente, y un aviso si la norma ha cambiado desde el examen. Primer examen: Ayudantes Técnicos, opción Informática (C1.2003) de la Junta de Andalucía, 22-02-2025 (#189).
- Enlace «Ver en el BOE» / «Ver en EUR-Lex» en la corrección de cada pregunta (test, resumen, historial, simulacros y exámenes oficiales): abre en el navegador el artículo exacto del texto consolidado. Las preguntas de normas del BOE y de reglamentos de la UE ya llevan su enlace (573); las de fuentes técnicas no lo muestran (#191).
- Aviso de cambios normativos: cada día el Worker consulta la API de datos abiertos del BOE y marca las preguntas cuyo artículo se ha modificado. La app muestra «Esta norma se modificó el dd/mm/aaaa y la pregunta está en revisión» bajo el enunciado, en el resumen y en los resultados de simulacros y exámenes oficiales, y los simulacros evitan esas preguntas si hay otras suficientes. La marca desaparece al importar la pregunta revisada con `sourceVerifiedOn` (#192).
- Sesión «Estudiar hoy» en Inicio: un botón arma la sesión del día con los repasos pendientes, después las falladas y, por último, preguntas nuevas de los temas más flojos (o de refuerzo si ya lo has visto todo). Muestra el desglose antes de empezar («12 repasos · 5 falladas · 8 nuevas»). Su tamaño es el objetivo diario, o el sugerido por la fecha del examen si es mayor, así que terminarla cumple el objetivo. Funciona sin conexión con la última sesión preparada y el contenido en caché (#190).
- Confianza al responder y estrategia con penalización: en el test, el simulacro y el examen oficial puedes marcar, si quieres, «Seguro» o «Dudo» (también sin conexión). Estadísticas compara tu acierto cuando estás seguro y cuando dudas, calcula el punto de equilibrio según la penalización de la oposición (con −1/3 por fallo, arriesgar compensa si aciertas más del 25 %) y, a partir de 20 dudosas, te recomienda responderlas o dejarlas en blanco. El resultado del simulacro muestra los puntos que ganaste o perdiste por arriesgar en las dudosas, y su índice marca las dudosas para repasarlas antes de entregar (#193).

### Cambiado

- La tarjeta «Repaso de hoy» de Inicio deja paso a «Estudiar hoy», que empieza por esos repasos. El repaso espaciado suelto sigue en Test personalizado → «Pendientes de repaso» (#190).
- README renovado con capturas y GIF de la app; licencia MIT para el código y CC BY-NC 4.0 para el contenido (#188).

### Mantenimiento

- Microsoft.Bcl.Cryptography fijado en 10.0.16 por la CVE-2026-128145, que arrastraba Microsoft.IdentityModel.Tokens (#214).
- Dependencias actualizadas: paquetes de Microsoft 10.0.16, Aspire 17.0.1, Scalar.AspNetCore 3.4.4 y xunit.v3.mtp-v2 4.0.4 (#206, #207, #209, #210).

## [0.10.0] - 2026-12-09

Repaso y pulido de la app: historial de tests con el detalle de cada respuesta y selectores con el aspecto del sistema de diseño.

### Añadido

- Historial de tests en Estadísticas («Ver historial de tests»): lista los tests empezados y permite abrir su resumen o retomarlos (#184).

### Cambiado

- El resumen de un test muestra tu respuesta y la respuesta correcta de cada pregunta, y marca como «Sin responder» las que quedaron en blanco (#184).
- Selectores rediseñados (oposición, preguntas por test, hora del aviso y fecha del examen): marco de campo con icono de despliegue y diálogos con los colores de la app en tema claro y oscuro (#181).

### Mantenimiento

- Refit.HttpClientFactory alineado con Refit 17.1.0 (#168).

## [0.9.0] - 2026-12-09

Mejoras previas al despliegue: la app avisa de versiones nuevas, informa de sus fallos, permite tests a medida y planifica el estudio hasta la fecha del examen.

### Añadido

- Aviso de versión nueva y versión mínima de la app, que bloquea las versiones no compatibles (#174).
- Informes de fallos de la app con Firebase Crashlytics, sin datos personales y con la opción de desactivarlos en Ajustes (#175).
- Tests personalizados con varios temas a la vez y la opción de incluir solo preguntas no vistas (#177).
- Fecha del examen con cuenta atrás y plan de estudio (#178).

### Cambiado

- La app exige Android 7.0 (API 24) o superior, antes Android 5.0 (API 21), porque las dependencias de Crashlytics lo requieren. Los móviles con Android 5.0 a 6.0 ya no pueden instalarla (#175).

### Mantenimiento

- Limpieza de los simulacros que se empezaron y no se entregaron (#176).
- Hoja de ruta: v0.9.0 trae las mejoras previas al despliegue y el despliegue en VPS pasa a v0.10.0 (#173).

## [0.8.0] - 2026-12-05

Segunda ronda de preguntas completa: las tandas 3 a 10 añaden 480 preguntas y los 40 temas pasan a tener 25 cada uno, 1000 en total.

### Añadido

- Tanda 3: notificaciones, sede y Carpeta Ciudadana, registro y expediente electrónico (#158).
- Tanda 4: SIA y DIR3, firma electrónica, Cl@ve y factura electrónica (#159).
- Tanda 5: protección de datos, Facturae, transparencia, prevención de riesgos e igualdad (#160).
- Tanda 6: redes SARA y NEREA, ENS, auditoría informática y protección del software (#161).
- Tanda 7: Linux y nube, bases de datos y SQL, BPMN y SOA (#162).
- Tanda 8: accesibilidad y usabilidad, normalización, HTML/CSS/JavaScript y servidores web (#163).
- Tanda 10: metodologías ágiles y Métrica, Gantt y PERT, control de versiones y pruebas (#164).
- Tanda 9: Java, .NET, PHP y arquitectura MVC (#165).

### Mantenimiento

- Referencias de preguntas ya publicadas actualizadas a las versiones vigentes de sus fuentes (man-pages 6.20, coreutils 9.12, estándar HTML del 05-12-2026 y Ansible core 2.22), tras comprobar que siguen respaldando la respuesta correcta (#162-#164).
- Dependencias actualizadas: JsonSchema.Net 9.7.1, Refit 17.1.0 y Scalar.AspNetCore 3.4.1 (#150-#152).

## [0.7.0] - 2026-12-04

Rediseño visual y accesible de toda la app: paleta, tipografía e iconos propios, navegación con pestañas y las 17 pantallas migradas. Además, una auditoría WCAG 2.2 AA completa en el emulador.

### Añadido

- Fundamentos del rediseño: paleta clara y oscura con contraste comprobado, fuentes, iconos y componentes compartidos (#142).
- Inicio rediseñado con anillo del objetivo diario, chip de racha y filas de estudio (#143).
- Exámenes, temas y pregunta del test rediseñados (#144).
- Simulacro rediseñado, con índice de preguntas (#145).
- Supuestos prácticos y correcciones rediseñados (#146).
- Estadísticas rediseñadas (#147).
- Ajustes rediseñados (#148).
- Navegación con pestañas (#149).
- Pantallas de acceso rediseñadas (#153).
- TalkBack anuncia los errores, las listas vacías y el aviso de que hace falta conexión (#155).

### Corregido

- La contraseña ya no aparece en claro en el árbol de accesibilidad (#155).
- Cada fila de una lista es una sola parada de foco, sin el contenedor vacío (#155).
- Los días del calendario de Progreso funcionan con TalkBack y con el teclado (#155).
- Cada texto se lee una sola vez y el nombre accesible incluye el texto visible (#155).
- La letra de cada opción de respuesta queda en un círculo con la fuente al 200 % (#155).
- Las notificaciones de recordatorio ya no llevan emojis (#155).

### Mantenimiento

- Specs 0042 (rediseño visual) y 0043 (auditoría de accesibilidad) cerradas; el sistema de diseño documenta los criterios WCAG y sus excepciones (#141, #154, #155).
- La herramienta `AuditUiDump` lista el orden de lectura y comprueba que el nombre accesible incluya el texto visible (#155).

## [0.6.0] - 2026-12-01

Más material para practicar: supuestos prácticos tipo test corregidos sin LLM, seis supuestos nuevos y las dos primeras tandas de la segunda ronda de preguntas. El Bloque I ya tiene 25 preguntas por tema.

### Añadido

- Supuestos prácticos tipo test: enunciado común plegable y preguntas de test corregidas al momento, sin LLM ni cuota (#99).
- Seis supuestos prácticos nuevos (de 7 a 13), dos por bloque, que cubren 12 temas del Bloque II sin supuesto hasta ahora (#98).
- Segunda ronda de preguntas, tanda 1: 50 preguntas más de la Constitución y la Ley 39/2015 (#97).
- Segunda ronda de preguntas, tanda 2: 60 preguntas más de régimen local, personal, presupuesto y contratos de las entidades locales (#120).

### Corregido

- El título del enunciado se ajusta con letra grande y la duración de los supuestos tipo test se muestra como aproximada (#99).
- Las preguntas de Gantt y PERT citan la revisión vigente del manual de la NASA (#97).

### Mantenimiento

- Hoja de ruta reordenada: v0.7.0 es el rediseño accesible, v0.8.0 el resto de la segunda ronda de preguntas, v0.9.0 el despliegue en VPS, v1.0.0 la publicación en Play Store y v1.1.0 iOS.

## [0.5.0] - 2026-11-30

Más formas de estudiar: simulacro de examen, repaso espaciado, preguntas marcadas, repaso de falladas sin conexión y pantalla de ajustes, con el sistema de diseño revisado para accesibilidad.

### Añadido

- Simulacro de examen con temporizador, penalización por error y nota (#91).
- Repaso espaciado con cajas de Leitner y tarjeta «Repaso de hoy» en el inicio (#92).
- Marcar preguntas, test solo con las marcadas y reportar una pregunta con motivo y comentario (#93).
- Pantalla de ajustes: recordatorio a cualquier hora, objetivo diario, cuenta y versión; la app recuerda la oposición elegida (#94).
- Repaso de falladas sin conexión con copia local en el dispositivo (#95).

### Corregido

- La app ya no se cierra al volver atrás tras cambiar la escala de letra (#105).
- La barra de estado sigue al tema también en las pantallas apiladas (#112).

### Mantenimiento

- Sistema de diseño accesible (WCAG 2.2 AA), botones de 48 dp y checklist visual (#103).
- Workflow de release endurecido: el tag debe apuntar a la punta de `main`, actions fijadas por SHA y gitleaks verificado con un SHA256 fijado (#21).
- Dependencias actualizadas: paquetes de Microsoft, Npgsql.EntityFrameworkCore.PostgreSQL 10.0.4 y Scalar.AspNetCore 3.2.1 (#87-#89).
## [0.4.0] - 2026-11-25

Temario completo y estadísticas: los 40 temas tienen preguntas (410 en total) y la app muestra el progreso por tema, la actividad y la evolución de los supuestos.

### Añadido

- 360 preguntas nuevas, 10 por cada uno de los temas 5 a 40:
  - Régimen local, personal, presupuesto y contratos: temas 5-8 (#67).
  - Protección de datos, propiedad intelectual y protección jurídica del software, transparencia, prevención de riesgos laborales e igualdad: temas 15, 16, 39 y 40 (#68).
  - Notificaciones, sede electrónica, registro y expediente electrónico: temas 31-34 (#69).
  - SIA y DIR3, firma electrónica, Cl@ve y factura electrónica: temas 30 y 35-38 (#70).
  - Redes, Esquema Nacional de Seguridad, auditoría, accesibilidad y normalización: temas 11, 12, 14, 17 y 18 (#71).
  - Linux y nube, bases de datos y SQL, BPMN y SOA: temas 9, 10, 13 y 24 (#72).
  - Java, .NET, HTML/CSS/JavaScript, PHP y servidores web: temas 19-22 y 25 (#73).
  - MVC, métodos ágiles, Gantt y PERT, control de versiones, pruebas e integración y despliegue: temas 23 y 26-29 (#74).
- API: estadísticas y actividad del usuario (#75).
- App: pantalla de estadísticas con temas, calendario y supuestos (#75).

### Corregido

- Preguntas y aclaraciones ajustadas tras la revisión de las tandas 1 y 3-8 (#67, #69-#74).

### Mantenimiento

- Criterio de fuentes para los temas técnicos sin norma en el BOE (#65).

## [0.3.0] - 2026-11-23

Supuestos prácticos: contenido real por bloque, redacción en la app y corrección automática con Gemini, con resultado detallado, historial y XP.

### Añadido

- Supuestos prácticos: entidades, formato JSON con su esquema, importación y endpoints de lectura (#51).
- Bloque opcional en los supuestos y seis supuestos de 25 puntos, dos por bloque II-A, II-B y II-C (#53).
- Envío de respuestas y cola de corrección en el Worker (#55).
- Corrección con Gemini detrás de `ILlmCorrector` (#57).
- App: lista de supuestos, editor con borrador y envío a corrección (#59).
- App: resultado detallado e historial de correcciones; XP y objetivo diario al completar una corrección (#61).

### Corregido

- Correcciones atascadas y validaciones del envío (#55).
- Apartado nulo en la salida de Gemini (#57).
- Polling de la corrección ante errores 4xx y cuota agotada, y orden del borrador tras la revisión (#59).
- Reintento ante la creación simultánea de la actividad del día al completar una corrección (#61).

## [0.2.0] - 2026-11-23

Hábito de estudio: objetivo diario, rachas, XP y niveles, repaso de falladas, recordatorios y modo offline.

### Añadido

- Objetivo diario y rachas, con zona horaria del usuario (#37).
- XP y niveles, con tarjeta de nivel en inicio y en el test (#38).
- Repaso de preguntas falladas, confirmación al salir del test y tarjeta de test a medias (#39).
- Recordatorio diario con notificaciones locales (#40).
- Modo offline: contenido en caché, cola de sincronización de tests y banner sin conexión (#41).
- Protectores de racha pagados con XP (#43).

### Corregido

- Recarga de la racha al volver a la pantalla de inicio (#37).
- XP del test oculto en el resumen si no se ha ganado nada (#38).
- Confirmación al salir con la flecha de la barra en la pantalla de test (#39).
- Ventana de 15 minutos para la alarma del recordatorio y cancelación al caducar la sesión (#40).
- 409 si dos sincronizaciones crean el mismo test a la vez y recarga del inicio al recuperar la conexión (#41).

## [0.1.0] - 2026-11-20

Primera versión: test de la oposición de Programador/a C1 (Diputación de Málaga) con aclaración de cada respuesta.

### Añadido

- Modelo de dominio y persistencia con EF Core (#22).
- Formato JSON del contenido e importador idempotente (#23).
- Temario de Programador/a C1 y primeras 50 preguntas (#24).
- Autenticación con Firebase en la API (#25).
- Endpoints de oposiciones, temas y tests con aclaración (#26).
- Base de la app y sistema de diseño (#27).
- Login en la app con Google y correo (#28).
- Selección de oposición y pantalla de test con aclaración (#29).

### Corregido

- Ajustes de la revisión de la pantalla de test (#32).
- Mensaje cuando el login con Google falla por un error de Google (#33).

### Mantenimiento

- Setup del repositorio, solución y CI (#2).
- Una sola aprobación por release, tests de Scalar y Dependabot sin majors de Microsoft (#10).
- Versionado SemVer sin sufijo `-alpha` (#34).
- Actualización de dependencias: GitHub Actions (`actions/checkout`, `actions/setup-dotnet`, `actions/setup-java`, `github/codeql-action`) y paquetes de Microsoft y OpenTelemetry (#3, #4, #5, #6, #8, #11).

[Unreleased]: https://github.com/jb-coder/opostudy/compare/v0.13.0...HEAD
[0.13.0]: https://github.com/jb-coder/opostudy/compare/v0.12.0...v0.13.0
[0.12.0]: https://github.com/jb-coder/opostudy/compare/v0.11.0...v0.12.0
[0.11.0]: https://github.com/jb-coder/opostudy/compare/v0.10.0...v0.11.0
[0.10.0]: https://github.com/jb-coder/opostudy/compare/v0.9.0...v0.10.0
[0.9.0]: https://github.com/jb-coder/opostudy/compare/v0.8.0...v0.9.0
[0.8.0]: https://github.com/jb-coder/opostudy/compare/v0.7.0...v0.8.0
[0.7.0]: https://github.com/jb-coder/opostudy/compare/v0.6.0...v0.7.0
[0.6.0]: https://github.com/jb-coder/opostudy/compare/v0.5.0...v0.6.0
[0.5.0]: https://github.com/jb-coder/opostudy/compare/v0.4.0...v0.5.0
[0.4.0]: https://github.com/jb-coder/opostudy/compare/v0.3.0...v0.4.0
[0.3.0]: https://github.com/jb-coder/opostudy/compare/v0.2.0...v0.3.0
[0.2.0]: https://github.com/jb-coder/opostudy/compare/v0.1.0...v0.2.0
[0.1.0]: https://github.com/jb-coder/opostudy/releases/tag/v0.1.0
