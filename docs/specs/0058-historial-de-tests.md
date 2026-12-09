# 0058 — Historial de tests con repaso

- **Issue:** #184
- **Milestone:** v0.10.0
- **Estado:** implementada

## Objetivo
Hoy la app solo enseña el último test sin terminar (Inicio, `GET /quizzes?take=1`). No hay forma de volver a un test anterior para repasar qué se respondió y por qué se falló. Esta feature añade una pantalla **Historial de tests** con los tests realizados. Al pulsar uno se abre su resumen, con tu respuesta, la correcta, la aclaración y la fuente de cada pregunta.

## Alcance
**Incluye:**
- Parámetro opcional `startedOnly` en `GET /api/v1/quizzes` para excluir los tests sin ninguna respuesta.
- Pantalla `QuizHistoryPage` con una lista paginada (20 por página, botón «Cargar más») y estados de carga, vacío, error y sin conexión.
- Acceso desde la pestaña Estadísticas («Ver historial de tests»).
- Al pulsar un test: se abre `QuizPage` con el `quizId`. Un test terminado muestra su resumen (comportamiento actual). Uno sin terminar se retoma (comportamiento actual).
- En el resumen de `QuizPage` (`SummaryItem`), añadir «Tu respuesta» y «Respuesta correcta» con el texto de la opción. Aplica a cualquier test terminado, no solo a los abiertos desde el historial.

**No incluye:**
- Simulacros: ya tienen su historial (`MockExamsPage`) y `GET /quizzes` los excluye.
- Tests hechos sin conexión y aún sin sincronizar: el historial pide conexión, igual que Estadísticas y Correcciones.
- Filtros por oposición, modo o tema, búsqueda y borrado de tests.
- Cambios en el modelo de datos.

## Diseño
### Dominio
Sin cambios. Un test está «empezado» si tiene al menos una `QuizAnswer` con `IsCorrect != null`. `QuestionCount = Answers.Count` ya cuenta las preguntas, respondidas o no.

### API
| Método | Ruta | Auth | Request → Response |
|---|---|---|---|
| GET | `/api/v1/quizzes?skip&take&startedOnly` | Usuario (solo sus tests) | `startedOnly: bool = false` → `IReadOnlyList<QuizSummaryResponse>` (sin cambios en el contrato) |

- Con `startedOnly=true`, se añade `.Where(a => a.Answers.Any(x => x.IsCorrect != null))` **antes** de `Skip/Take`, para que la paginación sea correcta.
- Sin el parámetro, el comportamiento no cambia (Inicio sigue igual).
- Validaciones actuales de `skip` y `take` (1..50) sin cambios.
- `IOpoStudyApi.GetQuizzesAsync` gana `bool startedOnly = false` (query param de Refit).

### Datos
Sin cambios ni migración.

### App
- **`QuizHistoryViewModel`** (`Mobile.Core/ViewModels`): copia el patrón de `GradingsViewModel`:
  - `PageSize = 20`, `Items`, `IsEmpty`, `NeedsConnection`, `CanLoadMore`.
  - `RefreshCommand` y `LoadMoreCommand`, siempre con `startedOnly: true`. El `skip` cuenta los tests recibidos del servidor, no `Items.Count`: los ids repetidos entre páginas se descartan sin desplazar el offset. Sin conexión, «Cargar más» avisa y conserva lo cargado.
  - `OpenCommand(item)` → `navigation.GoToAsync(Routes.Quiz, { [QueryKeys.QuizId] = item.Id })`.
- **`QuizHistoryItem`** (record de presentación):
  - `Title` = `QuizTitles.For(summary)`.
  - `DateText`: fecha local de `StartedAt` en formato `d MMM yyyy`, cultura es-ES.
  - `ScoreText` = «X aciertos · Y fallos», reutilizando el formato de `QuizViewModel`; extráelo a `QuizTitles` si hace falta compartirlo.
  - `StatusText` = «Terminado» si `FinishedAt != null`; si no, «En curso · N de M respondidas».
  - `DetailText` une fecha, resultado y estado. La fila (`ListRow`) se lee en TalkBack como «Título. DetailText».
- **`QuizHistoryPage`** (`Mobile/Views`):
  - `CollectionView` con cabecera y estados, como `GradingsPage`, usando los estilos del sistema de diseño (`docs/diseno/sistema-diseno.md`).
  - Cada fila es una tarjeta pulsable con área táctil ≥ 48 dp.
  - Título de la página: «Historial de tests».
- **Ruta:** `Routes.QuizHistory = "quiz-history"`, registrada en `AppShell.xaml.cs`.
- **Estadísticas:** botón secundario «Ver historial de tests» bajo la tarjeta de tests (`QuizzesText`). Comando `OpenQuizHistoryCommand` en `StatsViewModel`. Solo visible cuando hay datos (no en `NoData`).
- **Resumen de `QuizPage`:**
  - `SummaryItem` gana `SelectedAnswer` y `CorrectAnswer` (texto de la opción). Se buscan en `QuestionState.Options` por `Feedback.SelectedOptionId` y `Feedback.CorrectOptionId`.
  - En una acertada se muestra solo «Tu respuesta: …». En una fallada se muestran las dos.
  - Una pregunta sin `Feedback` en un test terminado (puede pasar en los sincronizados) muestra «Sin responder».
- Textos de usuario en español, en una clase `QuizHistoryTexts`, como `StatsTexts`.

## Seguridad
- `GET /quizzes` ya filtra por `UserId` del usuario autenticado. El nuevo filtro no abre otros datos.
- `GET /quizzes/{id}` ya devuelve 404 si el test no es del usuario.
- `startedOnly` es un bool enlazado por Minimal APIs: un valor no válido da 400.
- No hacen falta secretos.

## Criterios de aceptación
- [x] `GET /quizzes?startedOnly=true` no devuelve tests sin respuestas y pagina bien (`skip/take` sobre los ya filtrados).
- [x] Sin `startedOnly`, la respuesta es idéntica a la actual (Inicio no cambia).
- [x] Estadísticas muestra «Ver historial de tests» cuando hay datos y abre la pantalla.
- [x] El historial lista los tests del más reciente al más antiguo, con título, fecha, aciertos/fallos y estado.
- [x] «Cargar más» añade la página siguiente y desaparece cuando no hay más.
- [x] Sin conexión se muestra el aviso de conexión con «Reintentar». Sin tests, un estado vacío con acción para hacer un test.
- [x] Al pulsar un test terminado se ve su resumen con tu respuesta, la correcta (si fallaste), la aclaración y la fuente. Al pulsar uno en curso, se retoma.
- [ ] TalkBack lee cada fila como una sola unidad con título, fecha, resultado y estado.
- [x] Tema claro, tema oscuro y fuente al 200 % sin cortes ni solapes.
- [x] Roadmap del ADR y CHANGELOG (`[Unreleased]`) actualizados.

## Plan de tests
- **Unitarios** (`OpoStudy.Mobile.Core.Tests`):
  - `QuizHistoryViewModel`: carga inicial, `LoadMore` con `skip` correcto, `CanLoadMore` falso con página incompleta, vacío, sin conexión, error y navegación con `QuizId`.
  - `QuizHistoryItem`: textos (terminado/en curso, singular/plural).
  - `QuizViewModel`: el resumen incluye `SelectedAnswer`/`CorrectAnswer` y «Sin responder».
  - `StatsViewModel`: `OpenQuizHistoryCommand` navega a `Routes.QuizHistory`.
- **Integración** (`OpoStudy.Api.IntegrationTests`):
  - `ListQuizzes_StartedOnly_ExcludesQuizzesWithoutAnswers`.
  - `ListQuizzes_StartedOnlyWithPaging_PagesOverFilteredQuizzes`.
  - `ListQuizzes_WithoutStartedOnly_IncludesQuizzesWithoutAnswers`.
- **Manual** (emulador, skill `maui-ui`):
  - Capturas en claro, oscuro y 200 %.
  - TalkBack en la lista y en el resumen.
  - Abrir un test terminado y uno en curso desde el historial.
