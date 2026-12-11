# 0073 — Segundo intento de un supuesto tras la corrección

- **Issue:** #201
- **Milestone:** v0.13.0
- **Estado:** implementada

## Objetivo
Después de leer la corrección y la respuesta modelo de un supuesto de desarrollo, poder reescribir la respuesta partiendo de la anterior y volver a enviarla. El resultado compara el intento nuevo con el anterior, criterio a criterio, para ver qué se ha aprendido. El XP de la nota solo premia superar la mejor nota que ya se tenía en ese supuesto, para que reenviar no sea una forma de sumar XP.

## Alcance
**Incluye:**
- Botón «Reintentar» en una corrección completada. Rellena el borrador con las respuestas de esa corrección y abre el editor del supuesto.
- Enlace de cada corrección con la anterior completada del mismo supuesto (`PreviousGradingId`). Lo pone el servidor al enviar; el cliente no lo elige.
- Rechazo, sin gastar cuota ni llamar al LLM, de un envío con las mismas respuestas que una corrección completada de ese supuesto.
- Comparación en el resultado: nota total, nota por apartado y puntos por criterio, frente a la corrección anterior.
- Regla de XP por mejora, que se aplica a **cualquier** corrección de un supuesto ya corregido, se pulse o no «Reintentar».

**No incluye:**
- Dar al LLM el intento anterior. Cada corrección se hace sin ver las demás, para que la nota no dependa de la anterior y no suba el coste en tokens.
- Un límite de reintentos propio: el límite es la cuota mensual, que el reintento gasta como cualquier envío.
- Comparar con intentos anteriores al último completado, o mostrar la evolución de todos los intentos de un caso.
- Filtrar el historial de correcciones por supuesto.
- Los supuestos tipo test, que no tienen corrección (`Grading`).

## Decisiones
- **Qué es el «intento anterior»**: la corrección **completada** más reciente del mismo usuario y del mismo supuesto en el momento de enviar. Las fallidas no cuentan. No puede haber otra pendiente a la vez (ya lo impide el índice único parcial). Se guarda al enviar y no cambia aunque luego haya más correcciones.
- **Lo calcula el servidor**: `SubmitGradingRequest` no cambia. Al no aceptar un id del cliente, no hay que validar a quién pertenece.
- **Respuestas sin cambios** (decisión del usuario): si las respuestas, apartado a apartado, son iguales a las de **alguna** corrección completada de ese supuesto, la API responde 422 `grading.answers_unchanged`. No se crea la corrección, no gasta cuota y no se llama al LLM. Para comparar, a cada texto se le quitan los espacios del principio y del final y los `\r\n` pasan a `\n`; después la comparación es ordinal. Se compara con todas las completadas, no solo con la última, para que alternar dos textos tampoco sirva.
  - Orden de comprobaciones en `POST`: las que ya hay de formato y de corrección pendiente, después respuestas sin cambios y por último la cuota.
- **XP por mejora** (decisión del usuario): `XP de la nota = max(0, XpRules.ForPracticalCase(nueva) − XpRules.ForPracticalCase(mejor anterior))`.
  - La «mejor anterior» es la nota más alta en XP entre las otras correcciones completadas de ese usuario y de ese supuesto.
  - Se compara en XP, que va de 0 a 100 en proporción a la nota, y no en puntos, porque `MaxPoints` puede cambiar si la rúbrica cambia.
  - Sin correcciones completadas anteriores, el cálculo es el de siempre.
  - Se calcula al completar, en `ProgressTracker.RecordPracticalCaseAsync`.
- **Objetivo diario y racha** (decisión del usuario): una corrección completada cuenta como actividad igual que ahora, aunque no mejore la nota. El bonus del objetivo se mantiene. `XpEarned` sigue siendo XP de la nota + bonus.
- **Comparación por criterio**:
  - Los apartados se emparejan por `Order`.
  - Los criterios de un apartado se emparejan por posición, y solo si coinciden `Description` y `Points`. Si la rúbrica cambió entre los dos intentos, ese criterio queda sin comparación (`null`).
  - La diferencia de la nota total y por apartado solo se muestra si `MaxPoints` coincide.
  - La comparación solo se rellena cuando las dos correcciones están completadas.
- **Tiempo empleado**: «Reintentar» empieza el reloj de cero, igual que «Recuperar mis respuestas» (spec 0072).
- **Borrador existente**: si ya hay un borrador con texto de ese supuesto y es distinto de las respuestas de la corrección, se pide confirmación antes de sustituirlo: «Ya tienes un borrador de este supuesto. ¿Sustituirlo por las respuestas de esta corrección?».

## Diseño
### Glosario
Añadir al glosario de `docs/adr/0001-stack-y-arquitectura.md`, junto a «Corrección»:
- Reintento (de un supuesto): `Grading` con `PreviousGradingId`.
- Corrección anterior: `PreviousGrading`.
- XP por mejora: `XpRules.ForPracticalCaseImprovement`.

### Dominio
- `Grading.PreviousGradingId` (`Guid?`). `Grading.Submit` recibe un nuevo parámetro opcional `previousGradingId`.
- `GradingAnswers.AreSame(IReadOnlyList<string> a, IReadOnlyList<string> b)` (o un nombre equivalente): la normalización y la comparación de arriba. Mismo número de apartados y todos iguales.
- `XpRules.ForPracticalCaseImprovement(decimal score, int maxPoints, decimal? bestPreviousScore, int bestPreviousMaxPoints)`: `max(0, ForPracticalCase(score, maxPoints) − ForPracticalCase(best…))`. Si no hay anterior, es igual a `ForPracticalCase`.
- Comparación, también en Domain y pura: `GradingComparison` (o similar) que, dadas dos correcciones completadas, devuelve por apartado la nota anterior y, por criterio, los puntos anteriores, con las reglas de emparejamiento de arriba.
- Error nuevo `DomainErrors.GradingAnswersUnchanged` → `grading.answers_unchanged`. Mensaje para ProblemDetails: «No has cambiado nada respecto a una corrección anterior de este supuesto. Modifica tu respuesta antes de volver a enviarla.».

### API
| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| POST | `/api/v1/practical-cases/{id}/gradings` | usuario | `SubmitGradingRequest` (sin cambios) → 202 `GradingResponse`; 422 `grading.answers_unchanged` (nuevo) |
| GET | `/api/v1/gradings/{id}` | dueño | → `GradingResponse` con la comparación |

Contratos (los campos nuevos van al final y con valor por defecto, para que una app antigua siga funcionando):
- `GradingResponse` + `PreviousGradingResponse? Previous = null`.
  - `PreviousGradingResponse(Guid Id, DateTimeOffset SubmittedAt, int MaxPoints, decimal? Score)`.
  - `Previous` es `null` si no hay corrección anterior, o si esa ya no existe porque la FK la dejó a `null`.
- `GradingAnswerResponse` + `decimal? PreviousScore = null`.
- `CriterionScoreResponse` + `decimal? PreviousAwarded = null`.
- En `POST /gradings`, la respuesta 202 incluye `Previous` con su nota. La comparación por criterio llega cuando la corrección nueva está completada.
- `GET /gradings` (historial) no cambia.

Al enviar, `PreviousGradingId` se busca así: la corrección `Completed` del usuario y del caso con `CompletedAt` más reciente.

### Worker / progreso
- `GradingProcessor.SaveCompletedAsync` busca la mejor corrección anterior: la `Completed` del mismo usuario y del mismo caso, distinta de esta, con más XP según `ForPracticalCase`. Calcularlo en memoria sobre esas filas (son pocas, la cuota es mensual).
- Se la pasa a `ProgressTracker.RecordPracticalCaseAsync`, que usa `ForPracticalCaseImprovement` en lugar de `ForPracticalCase`. El objetivo, la racha y el bonus no cambian.

### Datos
- Migración `AddGradingPreviousGrading`.
  - Columna `previous_grading_id uuid NULL` en `gradings`, con FK a `gradings(id)` `ON DELETE SET NULL` e índice.
  - Índice `(user_id, practical_case_id)` en `gradings` si no existe ya uno que lo cubra, para las búsquedas por usuario y caso.
- Sin relleno de datos antiguos: las correcciones que ya existen quedan sin anterior, pero sí cuentan como «mejor anterior» para el XP y para el rechazo de respuestas sin cambios.

### App
- `GradingViewModel`:
  - Comando `RetryCommand`, visible y habilitado solo si la corrección está completada y tiene respuestas.
  - Reutiliza la lógica de `RecoverAnswersAsync`: guarda el borrador, borra el tiempo guardado de ese caso y navega a `../practical-case`. Antes pide confirmación si hay un borrador distinto con texto.
  - «Recuperar mis respuestas» sigue solo para las fallidas.
- `GradingPage`, en una corrección completada:
  - Botón secundario «Reintentar» junto a las acciones que ya hay. Si «Repetir el supuesto» abre el mismo editor sin rellenar, se cambia su texto o se quita, para que no haya dos acciones confusas. El implementador decide y lo deja anotado en la spec.
  - Si hay `Previous`, una línea bajo la nota: «Antes: 14,5 / 25 · Ahora: 18 / 25 (+3,5)». Con `MaxPoints` distinto, sin la diferencia.
  - Por apartado, la diferencia junto a la nota.
  - Por criterio, la diferencia con signo y un icono (sube, baja o igual), no solo con color.
  - Descripción para TalkBack con palabras: «sube 1 punto», «baja 0,5 puntos», «igual».
  - Si el XP de la nota es 0 porque no mejora: «Sin XP por la nota: el XP solo premia superar tu mejor nota en este supuesto». Si hay bonus del objetivo, se muestra como hasta ahora.
- `PracticalCaseViewModel.SubmitAsync` muestra el detalle de ProblemDetails para `grading.answers_unchanged` en el aviso de error de siempre. No navega y conserva el borrador.
- Textos en `PracticalCaseTexts`; formato de decimales en español (`14,5`), con NBSP entre el número y la unidad como en la 0065.
- Sistema de diseño de la skill `maui-ui`, sin colores ni tamaños sueltos.

## Seguridad
- `PreviousGradingId` lo calcula el servidor a partir de las correcciones del propio usuario: el cliente no puede enlazar la corrección de otro.
- `GET /gradings/{id}` solo carga la corrección anterior si es del mismo usuario (lo es siempre por cómo se calcula; el filtro por `UserId` se mantiene igualmente).
- El rechazo de respuestas sin cambios evita gastar el presupuesto de LLM en envíos repetidos.
- No hacen falta secretos nuevos.

## Criterios de aceptación
- [x] En una corrección completada, «Reintentar» abre el editor con el borrador relleno con sus respuestas y el reloj en cero. Si hay otro borrador con texto, pide confirmación.
- [x] Una corrección nueva de un supuesto ya corregido queda enlazada a la última completada (`PreviousGradingId`).
- [x] El resultado muestra la nota anterior y la nueva, y la diferencia por apartado y por criterio (con texto para TalkBack). Si la rúbrica cambió, la parte afectada sale sin diferencia.
- [x] Enviar las mismas respuestas que una corrección completada de ese caso → 422 `grading.answers_unchanged`, sin gastar cuota y sin crear la corrección.
- [x] El XP de la nota es `max(0, XP(nueva) − XP(mejor anterior))`; sin mejora, 0. El objetivo diario, la racha y su bonus funcionan como antes.
- [x] Glosario, roadmap (ADR, README si lo menciona) y CHANGELOG actualizados.
- [x] Tema claro y oscuro y texto al 200 % revisados en el emulador; auditoría de accesibilidad sin hallazgos nuevos.

## Plan de tests
- Unitarios (Domain):
  - `ForPracticalCaseImprovement`: sin anterior, con mejora, sin mejora, nota peor y `MaxPoints` distinto.
  - Comparación de respuestas: espacios, `\r\n` y distinto número de apartados.
  - Emparejamiento de criterios: misma rúbrica, rúbrica cambiada y apartado nuevo.
- Unitarios (Mobile.Core):
  - `RetryCommand`: borrador guardado, tiempo borrado, confirmación con borrador distinto, navegación, y que solo esté habilitado si la corrección está completada.
  - Textos de la comparación y descripciones de TalkBack.
  - XP 0 por no mejorar.
  - Error `answers_unchanged` al enviar.
- Integración (API):
  - `POST` con un caso ya corregido: `PreviousGradingId` es la última completada.
  - `POST` con respuestas iguales: 422 y la cuota sin gastar.
  - `GET` de una corrección completada con anterior: `Previous`, `PreviousScore` y `PreviousAwarded`.
  - El worker o processor da 0 XP de nota sin mejora, la diferencia con mejora y mantiene el bonus del objetivo.
  - La corrección anterior de otro usuario nunca se enlaza.
- Manual: emulador en tema claro y oscuro y al 200 %, con un reintento completado (corrector falso) que mejora la nota y otro que no la mejora. TalkBack sobre la comparación de criterios, a cargo del usuario.

## Decisiones de implementación
- **«Repetir supuesto»** pasa a llamarse «Empezar de cero» y queda como botón secundario; «Reintentar» es el principal. Se conserva el comando `RepeatCaseCommand`, que ahora borra el borrador y el tiempo guardados antes de abrir el editor, para que el nombre sea cierto. Si el borrador tiene texto (por ejemplo, un «Reintentar» sin enviar), pide confirmación: «¿Empezar de cero?».
- **Comparación**: `GradingAnswers.AreSame` y `GradingComparison.Compare` (Domain). `PartComparison.PreviousScore` es `null` si el máximo del apartado cambió; los criterios se emparejan por posición con descripción y puntos iguales. `GradingResponse.Previous` sale también en el 202 y mientras la corrección está pendiente, con la nota de la anterior; `PreviousScore` y `PreviousAwarded` solo con las dos completadas (solo en `GET`).
- **Comprobación de «sin cambios»** en la API: se cargan las correcciones completadas del usuario y del caso (pocas) y se comparan en memoria, tras el aviso de corrección pendiente y antes de la cuota.
- **XP**: `ProgressTracker.RecordPracticalCaseAsync` recibe `bestPrevious` (nota y máximo); `GradingProcessor` la calcula en memoria entre las completadas distintas de la actual.
- **Texto «Sin XP por la nota…»**: el cliente no conoce el bonus por separado, así que sale cuando hay `Previous` y `XpEarned == 0`. Con bonus se muestra el «+N XP» de siempre.
- **Iconos de subida y bajada**: no se añade ningún glifo nuevo a la fuente; se reutiliza `Icons.Next` (flecha) girada -90° (sube) o 90° (baja). «Igual» lleva el signo `=` en el hueco del icono y el texto «Igual». El texto va con el signo (`+1`, `−0,5`) y la descripción hablada en el texto. La coletilla «frente al intento anterior» solo aparece en la fila del apartado, no en cada criterio.
- **Borrador distinto**: la comparación con el borrador guardado en la app replica la normalización del servidor (Mobile.Core no referencia Domain). Un borrador solo con espacios no pide confirmación.
- **Índices**: `(user_id, practical_case_id)` nuevo y el índice de la FK `previous_grading_id` (creado por EF).
- `SubmitAsync` no cambia: el detalle de ProblemDetails de `grading.answers_unchanged` ya salía por la rama genérica sin navegar y conservando el borrador (test añadido).
