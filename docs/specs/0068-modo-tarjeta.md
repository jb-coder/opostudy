# 0068 — Modo tarjeta

- **Issue:** #196
- **Milestone:** v0.12.0
- **Estado:** implementada

## Objetivo
Repasar sin opciones: la tarjeta muestra el enunciado, el usuario intenta recordar la respuesta, la gira y dice si la sabía. Obliga a recordar en lugar de reconocer, que es lo que mejor funciona con plazos, cifras y artículos. Reutiliza las preguntas existentes (sin contenido nuevo) y alimenta el repaso espaciado (FSRS, spec 0067).

## Decisiones
- **Valoración:** «Lo sabía» → `ReviewRating.Good`; «No lo sabía» → `ReviewRating.Again`. Sin `Easy` ni `Hard`: dos botones, como pide la issue. Se obtiene con `ReviewRatings.From(isCorrect: knew, confidence: null)`, que ya da esa tabla.
- **Objetivo diario, racha y XP** (decidido con el usuario): cada tarjeta valorada **cuenta como una respuesta** para el objetivo diario y la racha, y actualiza FSRS. El **XP es fijo**: `XpRules.Flashcard = 2` por tarjeta, la sepa o no, porque la autoevaluación no es verificable y no debe poder inflarse. El bonus de objetivo cumplido sí se da, como en un test.
- **No es un test:** no crea `QuizAttempt` ni respuestas de test. Por eso **no** cambia las estadísticas de acierto, las falladas (`/mistakes`), las respondidas ni el historial de tests. «No lo sabía» no añade la pregunta a falladas.
- **Sin estado en el servidor:** el mazo se pide con un `GET` y cada valoración se envía al momento. No hay tabla nueva ni migración.
- **Solo con conexión.** Sin conexión, la app avisa «El modo tarjeta necesita conexión.». El repaso espaciado y las marcadas ya no existen sin conexión. Una cola local de valoraciones queda fuera.
- **Preguntas no aptas:** se excluyen con una regla pura en Domain (`FlashcardEligibility`), calculada en memoria al montar el mazo. No hace falta columna: un mazo sale de, como mucho, unos cientos de candidatas. Ver *Dominio*.
- **Origen del mazo** (`FlashcardSource`): `All` (todas las preguntas del tema o del examen, en orden aleatorio), `Due` (pendientes de repaso hoy, la más atrasada primero, como `DueOnly`) y `Bookmarked` (marcadas, en orden aleatorio). Todas se pueden filtrar por tema. Las falladas quedan fuera: el modo tarjeta no las cambia.

## Alcance
**Incluye:**
- Domain: `FlashcardEligibility`, `XpRules.Flashcard`.
- API: `GET /exams/{examId}/flashcards` y `POST /flashcards/reviews`; `ProgressRecorder` con XP de tarjeta.
- App: pantalla de tarjetas (`FlashcardsPage`/`FlashcardsViewModel`), interruptor «Modo tarjeta» en Temas y botón de tarjetas para los pendientes en la tarjeta «Estudiar hoy» de Inicio.
- Docs: glosario, CHANGELOG y roadmap del README.

**No incluye:**
- Modo sin conexión (cola de valoraciones).
- Tarjetas de falladas, de supuestos prácticos o de exámenes oficiales (solo preguntas de temas).
- Cuatro botones (Otra vez/Difícil/Bien/Fácil) o tiempo de respuesta como señal.
- Marcar o desmarcar la pregunta desde la tarjeta (posible mejora).
- Historial o estadísticas de las sesiones de tarjetas.

## Diseño
### Glosario
En `docs/adr/0001-stack-y-arquitectura.md`: Tarjeta (modo tarjeta) → `Flashcard`; Valoración de una tarjeta → `FlashcardReview`; Origen del mazo → `FlashcardSource` (`All`, `Due`, `Bookmarked`); Apta como tarjeta → `FlashcardEligibility`.

### Dominio
**`Questions/FlashcardEligibility`** (clase estática pura):
`static bool IsEligible(string statement, string correctOptionText)`. Devuelve `false` si se cumple alguna de estas condiciones:
1. **La respuesta correcta remite a las demás opciones.** Se normaliza el texto: minúsculas, sin tildes ni diéresis, espacios colapsados, sin espacios ni `.`, `:` o `;` al final. Es no apta si:
   - coincide **exactamente** con una de estas: «todas las anteriores», «todas son correctas», «todas las respuestas son correctas», «todas las opciones son correctas», «todas las anteriores son correctas», «ninguna de las anteriores», «ninguna es correcta», «ninguna de las respuestas es correcta», «ninguna de las anteriores es correcta», «ambas son correctas», «las dos son correctas», «las dos anteriores son correctas», «ninguna»;
   - o solo combina letras de opción: regex `^(las (respuestas|opciones) )?(ni )?[a-d]\)?(, [a-d]\)?)* (y|e|ni|o) [a-d]\)?( son (correctas|incorrectas|ciertas|falsas))?$` (p. ej. «a y b», «Ni A ni B son correctas», «Las respuestas a) y c) son correctas»).
   - Deben **seguir siendo aptas** (hay preguntas reales así): «Todas las normas nacionales anteriores sobre esa materia», «Las actividades A y B», «a y b son NULL, porque cualquier comparación…», «Tres años inmediatamente anteriores».
2. **El enunciado pide la opción falsa o la excepción**, porque la respuesta sola sería una afirmación falsa:
   - con mayúsculas sobre el texto original, contiene como palabra completa `EXCEPTO`, `SALVO`, `INCORRECTA`, `INCORRECTO`, `FALSA` o `FALSO`;
   - o, sin distinguir mayúsculas ni tildes, contiene «es falsa», «es incorrecta», «son falsas», «son incorrectas», «respuesta incorrecta», «afirmacion incorrecta» u «opcion incorrecta»;
   - o elige entre opciones («de/entre los/las siguientes») y además contiene como palabra completa «no», «excepto», «salvo», «incorrecta/o» o «falsa/o» («¿Cuál de los siguientes NO es…?»).
   - Deben **seguir siendo aptas**:
     - un enunciado con «no» en minúsculas («…para el texto que no es de gran tamaño?») y uno con «salvo» en minúsculas («salvo acuerdo en contrario de las partes…»);
     - un «NO» enfático fuera de una elección entre opciones, porque su respuesta es cierta: «NO podrán ser objeto de los contratos de servicios:»;
     - un «NO» dentro de un literal: «FAVORABLE CON NO CONFORMIDADES» o `WITH NO DATA`.

Contrastada con el contenido actual: excluye 3 de las 1.000 preguntas de temas. Ninguna respuesta de temas es del tipo «todas/ninguna», que sí aparecen en los exámenes oficiales (fuera del modo tarjeta). La primera versión, con `NO` en mayúsculas a secas, excluía 12, la mayoría por error. Comentario XML: es una heurística; si una pregunta concreta falla, se corrige el contenido o la regla, con su test.

**`Users/XpRules`**: `public const int Flashcard = 2;` con comentario «fijo: la autoevaluación no es verificable».

### API
Feature nueva `Features/Flashcards/FlashcardsEndpoints.cs` (`MapFlashcardsEndpoints`, tag `Flashcards`), skill `new-endpoint`. Contratos en `Contracts/Flashcards/`, registrados en `ApiJsonContext` y en el cliente Refit (`GetFlashcardsAsync`, `ReviewFlashcardAsync`).

| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| GET | `/exams/{examId}/flashcards?source=All&topicId=&count=20` | Usuario | → `FlashcardDeckResponse` · `400` · `404` |
| POST | `/flashcards/reviews` | Usuario | `FlashcardReviewRequest` → `FlashcardReviewResponse` · `400` · `404` |

**Contratos:**
- `enum FlashcardSource { All, Due, Bookmarked }` (serializado como texto, igual que los demás enums de Contracts).
- `FlashcardDeckResponse(IReadOnlyList<FlashcardResponse> Cards, int ExcludedCount)`: `ExcludedCount` son las preguntas del filtro que se descartaron por no aptas, antes de recortar a `count`.
- `FlashcardResponse(Guid QuestionId, Guid TopicId, string TopicName, string Statement, string Answer, string? Explanation, string? LegalReference, string? SourceUrl)`. `Answer` es el texto de la opción correcta. Los campos opcionales copian lo que ya devuelve `AnswerFeedback`, con la misma fuente.
- `FlashcardReviewRequest(Guid QuestionId, bool Knew)`.
- `FlashcardReviewResponse(DailyProgressResponse Daily, XpGainResponse Xp)`.

**`GET /exams/{examId}/flashcards`** (`WithName("GetFlashcards")`):
- El acceso al examen y la definición de pregunta activa son los mismos que en `POST /quizzes`. Reutiliza sus consultas o helpers, no los dupliques. Examen inexistente o sin acceso → `404`. Si se pasa `topicId`, tiene que ser un tema de ese examen; si no, `404`.
- `count` entre 1 y `Limits.MaxQuestionsPerQuiz` (por defecto 20). Fuera de rango → `400` en `count`.
- Candidatas: preguntas activas de los temas del examen (o del tema). `Due` añade la condición de `ReviewSchedule.DueOn <= hoy del usuario`, con el mismo criterio y el mismo orden que `DueOnly`. `Bookmarked` se queda con las marcadas por el usuario.
- Se cargan en memoria las candidatas con su enunciado y su opción correcta. Se descartan las no aptas con `FlashcardEligibility` y se cuentan en `ExcludedCount`. Después se ordenan (`Due`: la más atrasada primero; resto: aleatorio) y se recorta a `count`.
- Mazo vacío → `200` con `Cards = []` (la app muestra el estado vacío).

**`POST /flashcards/reviews`** (`WithName("ReviewFlashcard")`, `ProducesValidationProblem`):
- La pregunta tiene que existir, estar activa y pertenecer a un tema de un examen al que el usuario tiene acceso. Si no, `404`. Si no es apta → `400` con código `flashcard.not_eligible` y el texto «Esta pregunta no se puede repasar como tarjeta.».
- `ProgressRecorder.RecordAnswerAsync(user, questionId, isCorrect: request.Knew, now, confidence: null, ct, xpOverride: XpRules.Flashcard)` y `SaveChanges`. El manejo de concurrencia es el mismo que en `SubmitAnswer`.
- **`ProgressRecorder.RecordAnswerAsync`** gana un último parámetro opcional `int? xpOverride = null`. Si viene, sustituye a `XpRules.ForAnswer(isCorrect)`; el bonus de objetivo se suma igual. Los llamadores actuales no cambian.

### Datos
Sin cambios de esquema ni migración.

### App
Skill `maui-ui`: claro y oscuro, fuente al 200 %, TalkBack y «Quitar animaciones» del sistema, con capturas en el emulador.

**Navegación:** `Routes.Flashcards = "flashcards"`. Parámetros: `QueryKeys.ExamId`, `QueryKeys.TopicId` (nuevo, opcional), `QueryKeys.FlashcardSource` (nuevo), `QueryKeys.FlashcardCount` (nuevo) y `QueryKeys.QuizTitle` para el título. Registra la página y el ViewModel en DI y en la Shell, como `Quiz`.

**Textos** en Mobile.Core (`FlashcardTexts`), por ejemplo los títulos «Tarjetas: {tema}», «Tarjetas: todo el temario», «Tarjetas: preguntas marcadas» y «Tarjetas: repaso de hoy».

**`FlashcardsViewModel`** (Mobile.Core), con los estados siguientes:
- *Cargando* → `GetFlashcardsAsync`. Si falla, `ErrorMessage` con `ApiErrorMessages.From` y «Reintentar». Si el fallo es de conectividad, «El modo tarjeta necesita conexión.».
- *Vacío*: «No hay tarjetas para repasar aquí.». Si `ExcludedCount > 0`, añade «{n} preguntas de este filtro no sirven como tarjeta porque dependen de las opciones.» (en singular cuando es 1).
- *Tarjeta*: `ProgressText` «Tarjeta 3 de 20», `TopicName` y `Statement`. Con `IsAnswerShown = false` se ve el botón «Mostrar respuesta» (`ShowAnswerCommand`, que también se lanza al tocar el enunciado; no toda la tarjeta: si fuera tocable, TalkBack leería el dorso como un único nodo y el foco no podría ir a «Respuesta»). Con `IsAnswerShown = true` el enunciado se mantiene, en texto secundario, y debajo aparecen el encabezado «Respuesta», `Answer` en negrita, la explicación, la referencia legal y el enlace «Ver fuente» si hay `SourceUrl` (reutiliza lo que use la pantalla de test). Se ven dos botones: «No lo sabía» (secundario) y «Lo sabía» (principal).
- `RateCommand(bool knew)` llama a `ReviewFlashcardAsync`, desactiva los botones mientras envía, suma al resumen y pasa a la siguiente tarjeta por la cara del enunciado. Si falla, `ErrorMessage` («Sin conexión: no se ha guardado. Vuelve a intentarlo.» si es de conectividad), se queda en la misma tarjeta y se puede reintentar. Guarda la última `DailyProgressResponse`.
- *Resumen* (tras la última tarjeta): «Lo sabías {k} de {n}». Si alguna respuesta devolvió `GoalMet = true`, añade «¡Objetivo diario cumplido!». Botón «Terminar», que vuelve atrás.
- Salir a mitad no pide confirmación, porque cada valoración ya está guardada.

**`FlashcardsPage`:**
- La tarjeta es un `Border` con estilo `CardBorder`. El giro es cosmético y el estado lo manda el ViewModel. Cuando `IsAnswerShown` cambia, si `Motion.AnimationsEnabled` la página pone `RotationY = -90` y anima a 0 en `Motion.FlipMilliseconds` (nueva constante, 200). Si están desactivadas, el cambio es instantáneo. Ninguna información depende de la animación.
- Accesibilidad:
  - El enunciado y la respuesta son `Label` accesibles.
  - Al mostrar la respuesta, el foco semántico va al encabezado «Respuesta» (`SetSemanticFocus`). TalkBack lee entonces la respuesta y, al deslizar, la explicación. El enunciado sigue visible y accesible encima, así que se leen las dos caras.
  - Los botones tienen `SemanticProperties.Hint`, por ejemplo «Cuenta como acierto en el repaso espaciado» y «Cuenta como fallo en el repaso espaciado». Objetivos táctiles ≥ `MinTouchTarget`.

**Temas (`TopicsViewModel` / `TopicsPage`):**
- Interruptor nuevo «Modo tarjeta» bajo «Solo preguntas marcadas», con el mismo patrón y el pie «Sin opciones: recuerda la respuesta y di si la sabías.».
- Con el modo tarjeta activo:
  - «Solo preguntas falladas» se apaga y se desactiva.
  - Tocar un tema abre las tarjetas de ese tema (`Source = BookmarkedOnly ? Bookmarked : All`, `count = SelectedQuestionCount`).
  - La fila aleatoria abre las de todo el examen y sus textos cambian a «Tarjetas de todo el temario» (o «Tarjetas de preguntas marcadas»).
  - Sin conexión, `ErrorMessage` «El modo tarjeta necesita conexión.» y no se navega.
- No se persiste: al volver a entrar está apagado, como los otros interruptores (si alguno se persiste, haz lo mismo).

**Inicio (`HomeViewModel` / `HomePage`):** en la tarjeta «Estudiar hoy», debajo del botón principal, va un botón secundario «Repasar {n} pendientes con tarjetas».
- Solo es visible con `DueCount > 0` y con conexión.
- Abre las tarjetas con `Source = Due`, sin tema, con `count = min(DueCount, Limits.MaxQuestionsPerQuiz)` y el título «Tarjetas: repaso de hoy».
- Al volver a Inicio se recarga la sesión, como ya ocurre.

### Docs
CHANGELOG (sección sin publicar), roadmap del README (modo tarjeta hecho) y glosario.

## Seguridad
- El usuario sale del token. El mazo y las valoraciones solo usan sus marcadas y su programación. El acceso al examen y a la pregunta se comprueba como en los tests, y si no hay acceso se responde `404`, sin revelar que existen.
- El mazo incluye la respuesta correcta, igual que el contenido sin conexión que ya se descarga (`offline-content`): no es información nueva.
- Validación de `count` y de `source`. Sin secretos ni dependencias nuevas.

## Criterios de aceptación
- [x] El modo tarjeta se abre desde Temas (por tema, todo el temario y marcadas) y desde «Estudiar hoy» para los pendientes de repaso.
- [x] La tarjeta muestra el enunciado. Al girarla aparecen la respuesta correcta, la explicación, la referencia y la fuente.
- [x] «Lo sabía» y «No lo sabía» actualizan FSRS como acierto (`Good`) y fallo (`Again`), suman una respuesta al objetivo diario y dan 2 XP (más el bonus si se cumple el objetivo). No crean tests ni tocan las falladas ni las estadísticas de acierto.
- [x] Las preguntas no aptas (respuestas «todas/ninguna de las anteriores», combinaciones de letras, enunciados que piden la falsa o la excepción) no aparecen. La valoración de una no apta devuelve `400`.
- [x] El giro respeta «Quitar animaciones» y TalkBack lee el enunciado y la respuesta (verificado en el emulador, claro, oscuro y fuente al 200 %).
- [x] Build sin warnings (backend y `net10.0-android`). Roadmap, CHANGELOG y glosario actualizados.

## Plan de tests
- **Unitarios Domain:** `FlashcardEligibility` con casos `[Theory]`:
  - no aptas por la respuesta: «Todas las anteriores.», «NINGUNA ES CORRECTA», «Ni A ni B son correctas», «Las respuestas a) y c) son correctas», «a, b y c», «Ambas son correctas»;
  - aptas aunque se parezcan: los cuatro ejemplos de *Dominio*;
  - no aptas por el enunciado: «¿cuál … NO permite…?», «¿Cuál de los siguientes términos no corresponde…?», «EXCEPTO», «¿Cuál … es falsa?:», «señale la respuesta incorrecta»;
  - aptas: «no» y «salvo» en minúsculas en un enunciado normal, «NO podrán ser objeto de…», «CON NO CONFORMIDADES» y `WITH NO DATA`.
  - `XpRules.Flashcard == 2`.
- **Integración:**
  - `GET` con `All` por tema y por examen: solo preguntas del filtro, aptas, sin repetir, como mucho `count`. Una pregunta no apta sembrada no aparece y suma en `ExcludedCount`.
  - `Due`: solo las pendientes, la más atrasada primero. `Bookmarked`: solo las marcadas del propio usuario (las de otro no salen).
  - `count` 0 o 101 → `400`; examen o tema inexistente o de otro examen → `404`; sin token → `401`; mazo vacío → `200` con `[]`.
  - `POST /flashcards/reviews` con `Knew = true` crea o actualiza `ReviewSchedule` como un acierto sin confianza (mismo `DueOn` que `SubmitAnswer` en un acierto equivalente). Con `false`, como un fallo. Las dos suman 1 a la actividad del día y 2 XP. Cumplir el objetivo con una tarjeta da el bonus. No crea `QuizAttempt` ni cambia `/mistakes`.
  - Pregunta no apta → `400` `flashcard.not_eligible`; inexistente → `404`.
- **Unitarios Mobile.Core:**
  - `FlashcardsViewModel`: carga, vacío con y sin `ExcludedCount`, mostrar respuesta, valorar (llama al API y avanza), error al valorar (no avanza), resumen con la cuenta y el objetivo cumplido, error de conectividad al cargar.
  - `TopicsViewModel`: con el modo tarjeta navega a `flashcards` con el origen, el tema y el número correctos; apaga y desactiva «Solo falladas»; sin conexión muestra el aviso.
  - `HomeViewModel`: el botón de tarjetas es visible solo con `DueCount > 0` y conexión, y navega con `Due`.
  - Serialización de los contratos nuevos en `ApiJsonContext`.
- **Manual (AppHost + emulador):**
  - Recorrer un mazo por tema y otro desde «Estudiar hoy», y ver que la cuenta de pendientes baja.
  - Comprobar el objetivo diario y el XP en Inicio.
  - Activar «Quitar animaciones» (sin giro) y TalkBack.
  - Capturas en claro y oscuro.
