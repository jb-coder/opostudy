# ADR 0001 — Stack y arquitectura inicial

- **Estado:** aceptado
- **Fecha:** 2026-11-18

## Contexto
OpoStudy es una app móvil para repasar oposiciones. Arranca con una sola: Programador Informático C1 de la Diputación de Málaga. Es un proyecto personal y didáctico con un requisito clave: **el coste mínimo**, es decir, un VPS y poco más. Solo pasará a producción si el producto lo merece. El repositorio es **público**.

## Decisiones

### Arquitectura
- **Monolito modular**: una API (ASP.NET Core 10, Minimal APIs organizadas por features), un Worker y PostgreSQL 17. No hay microservicios ni brokers de mensajes.
- **Capas**:
  - `Domain` no depende de nada.
  - `Infrastructure` contiene EF Core y los proveedores externos.
  - `Contracts` guarda los DTOs que comparten la API y la app.
  - Los tests de arquitectura (NetArchTest) hacen cumplir estas reglas.
- **.NET Aspire** orquesta el entorno local y aporta OpenTelemetry y los health checks (`ServiceDefaults`).

### Datos y contenido
- **PostgreSQL + EF Core** (migraciones *code-first*).
- **Contenido como datos versionados**: preguntas, opciones, aclaraciones y supuestos viven en JSON dentro de `content/`. Un importador los carga en la base de datos de forma idempotente.
- **Las aclaraciones de los tests se redactan de antemano y se sirven desde la base de datos.** No se usa ningún LLM para los tests.

### IA
- Se usa **solo para corregir supuestos prácticos**.
- El proveedor se configura detrás de `ILlmCorrector`. Al principio es Gemini (free tier); Claude u otros quedan como alternativa, y cambiar es solo cuestión de configuración.
- Las API keys viven únicamente en el backend.
- Las correcciones son asíncronas: una tabla hace de cola y el Worker la procesa con `FOR UPDATE SKIP LOCKED`.
- El Worker consulta cada día la API de datos abiertos del BOE (única llamada saliente a la legislación) y marca las preguntas cuyo artículo ha cambiado (spec 0062).
- Cada usuario tiene una cuota mensual.

### Autenticación
- **Firebase Authentication** (Google, Facebook, correo), plan gratuito. La API solo valida el JWT de Firebase.

### App móvil
- **.NET MAUI**, Android primero e iOS en la última fase.
- MVVM con CommunityToolkit.Mvvm.
- Caché offline con SQLite.
- Las notificaciones de racha son locales.

### Infraestructura y coste
- **Versiones 0.x**:
  - VPS low-cost con Docker Compose y Caddy.
  - La API solo es accesible por **Tailscale**: no se expone a Internet.
  - Backups con `pg_dump` y restic cifrado a Cloudflare R2 (free tier).
- **Producción (desde 1.0.0)**: dominio con Cloudflare, Firebase App Check, LLM de pago, anuncios y suscripción.

### Repositorio público y secretos
- Nunca se versionan secretos:
  - En local: `dotnet user-secrets`.
  - En CI: GitHub Actions secrets.
  - En el VPS: Docker secrets.
- Hay varias defensas:
  - `.gitignore` estricto.
  - Hook `pre-commit` con gitleaks.
  - gitleaks en CI.
  - GitHub Secret Scanning y Push Protection.
- El harness local de agentes (`.claude/`, `CLAUDE.md`) no se publica.

### Flujo de trabajo
- **Gitflow** (`main`, `develop`, `feature/*`, `release/*`, `hotfix/*`).
- Todo cambio entra por PR, con CI obligatorio y revisión de un agente local antes del merge.
- **Milestones de GitHub = releases.** El APK se publica en GitHub Releases.
- **Versionado SemVer sin sufijos de fase**: `vMAJOR.MINOR.PATCH`.
  - Las versiones `0.x` ya indican que el proyecto está en desarrollo y puede cambiar sin aviso, así que no se usa `-alpha` ni `-beta`. En GitHub Releases se marcan como *pre-release*.
  - Cada milestone sube el MINOR (`v0.1.0`, `v0.2.0`…). Los hotfix suben el PATCH (`v0.1.1`).
  - `v0.7.0` es el rediseño accesible de la app (WCAG 2.2 AA en todas las pantallas, según `docs/diseno/sistema-diseno.md`).
  - `v1.0.0` es la primera versión estable: la publicación en tienda (Google Play).
  - Si hace falta probar un APK antes de cerrar una versión, se etiqueta como candidata: `v0.2.0-rc.1`.
  - Todos los tags (`vX.Y.Z` y `-rc.N`) se crean sobre la punta de `main`; `release.yml` rechaza cualquier otro commit. La candidata se etiqueta tras fusionar `release/*` en `main` y, si es buena, la versión final va sobre el mismo commit.

### Roadmap
Milestones de GitHub (título y descripción tal como figuran allí):

| Milestone | Contenido |
|---|---|
| `v0.5.0` | Entrenador de examen: simulacro con tiempo y penalización, repaso espaciado, marcar y reportar preguntas, ajustes y endurecer la release |
| `v0.6.0` | Contenido 2.ª ronda (1.ª parte): supuestos tipo test, más supuestos prácticos y tandas 1 y 2 de preguntas |
| `v0.7.0` | Rediseño visual de la app MAUI y accesibilidad WCAG 2.2 AA |
| `v0.8.0` | Contenido 2.ª ronda (2.ª parte): tandas 3 a 10 de preguntas por tema |
| `v0.9.0` | Mejoras antes del despliegue: aviso de versión, informes de fallos, tests personalizados, fecha del examen y limpieza de simulacros |
| `v0.10.0` | Mejoras de la app: selectores rediseñados, historial de tests y dependencias |
| `v0.11.0` | Escaparate y entrenador diario: README renovado, exámenes oficiales, sesión «Estudiar hoy», enlaces al BOE, avisos de cambios normativos y estrategia con penalización |
| `v0.12.0` | Ritmo y repaso: tiempo por pregunta, rehacer tests y configuraciones guardadas, modo tarjeta, FSRS, notas personales y buscador |
| `v0.13.0` | Supuestos y extras: cuenta atrás y segundo intento en supuestos, widget de Android y fichas de repaso del Bloque I |
| Sin versión | Despliegue en VPS (Tailscale, Compose, backups, observabilidad) |
| `v1.0.0` | Producción y publicación en Play Store: dominio, App Check, anuncios y premium |
| `v1.1.0` | iOS |

### Idioma del código
- **El código se escribe en inglés**:
  - Identificadores, namespaces y comentarios.
  - Nombres de tests (`Method_Scenario_Result`).
  - Tablas y columnas, rutas de la API, nombres y tags de los endpoints, y códigos de error.
- **En español** queda lo que leen las personas: la interfaz de la app y los mensajes al usuario (también los de las excepciones que llegan a ProblemDetails), las specs, los ADR, el README, las issues, los PRs y los commits.
- **Glosario del dominio.** Un término nuevo se añade aquí antes de usarlo.

  | Español | Código |
  |---|---|
  | Oposición | `Exam` |
  | Tema | `Topic` |
  | Pregunta | `Question` |
  | Opción | `AnswerOption` |
  | Aclaración | `Explanation` |
  | Fuente (referencia legal o técnica) | `LegalReference` |
  | Enlace a la fuente | `SourceUrl` |
  | Norma vigilada | `LegalNorm` |
  | Bloque de la norma | `LegalNormBlock` |
  | Fecha de modificación de la fuente | `SourceChangedOn` |
  | Fecha de verificación de la fuente | `SourceVerifiedOn` |
  | Usuario | `User` |
  | Test realizado (intento) | `QuizAttempt` (`Quiz`, para no confundirlo con los tests de código) |
  | Respuesta del usuario | `QuizAnswer` |
  | Confianza en la respuesta (Seguro, Dudo) | `AnswerConfidence` (`Sure`, `Unsure`) |
  | Punto de equilibrio de la penalización | `BreakEven` |
  | Recomendación de estrategia (responder o dejar en blanco) | `GuessingAdvice` (`NoPenalty`, `NotEnoughData`, `Answer`, `LeaveBlank`) |
  | Efecto de arriesgar en un simulacro | `RiskEffect` |
  | Tiempo de respuesta de una pregunta | `TimeSpent` (`TimeSpentMs` en DTOs y columnas) |
  | Cuenta atrás de un supuesto | `Countdown` |
  | Tiempo empleado en un supuesto | `TimeSpent` (`TimeSpentSeconds` en DTOs y columnas) |
  | Ritmo (tiempo medio por pregunta) | `Pace` |
  | Ritmo del examen real (duración / preguntas) | `ExamPace` |
  | Racha | `Streak` |
  | Objetivo diario | `DailyGoal` |
  | Actividad diaria | `DailyActivity` |
  | Puntos de experiencia (XP) | `Xp` |
  | Tarjeta (modo tarjeta) | `Flashcard` |
  | Valoración de una tarjeta | `FlashcardReview` |
  | Origen del mazo (todas, pendientes, marcadas) | `FlashcardSource` (`All`, `Due`, `Bookmarked`) |
  | Apta como tarjeta | `FlashcardEligibility` |
  | Nivel | `Level` |
  | XP disponible (para gastar) | `SpendableXp` |
  | Protector de racha | `StreakFreeze` |
  | Recordatorio diario | `DailyReminder` |
  | Widget de estudio | `StudyWidget` |
  | Pregunta fallada (pendiente de repaso) | `Mistake` |
  | Repaso (de falladas) | `Review` |
  | Contenido offline (paquete descargado de una oposición) | `OfflineContent` |
  | Respuesta pendiente (de sincronizar) | `PendingAnswer` |
  | Sincronización (de un test hecho sin conexión) | `QuizSync` |
  | Supuesto práctico | `PracticalCase` |
  | Formato de un supuesto (de desarrollo o tipo test) | `PracticalCaseFormat` (`Developed`, `Test`) |
  | Fecha del examen (de un usuario en una oposición) | `ExamDate` |
  | Días que faltan (para el examen) | `DaysLeft` |
  | Plan de estudio | `StudyPlan` |
  | Objetivo diario sugerido | `SuggestedDailyGoal` |
  | Cobertura (preguntas vistas / disponibles) | `Coverage` |
  | Preparación (cobertura × acierto) | `Readiness` (`NotStarted`, `Low`, `Medium`, `High`) |
  | Supuesto tipo test | `PracticalCase` con `Format = Test`; sus preguntas son `Question` con `PracticalCaseId` |
  | Test de un supuesto | `QuizAttempt` con `Mode = PracticalCase` |
  | Apartado (de un supuesto) | `PracticalCasePart` |
  | Ficha de repaso | `ReviewSheet` |
  | Sección de ficha | `ReviewSheetSection` |
  | Fila de ficha | `ReviewSheetRow` |
  | Criterio de corrección (de la rúbrica de un apartado) | `GradingCriterion` |
  | Respuesta modelo (de un apartado) | `ModelAnswer` |
  | Borrador (de un supuesto) | `PracticalCaseDraft` |
  | Corrección (de un supuesto) | `Grading` |
  | Reintento (de un supuesto) | `Grading` con `PreviousGradingId` |
  | Corrección anterior | `PreviousGrading` (`PreviousGradingId`) |
  | XP por mejora (de un supuesto ya corregido) | `XpRules.ForPracticalCaseImprovement` |
  | Estado de una corrección | `GradingStatus` |
  | Respuesta a un apartado (dentro de una corrección) | `GradingAnswer` |
  | Puntuación de un criterio | `CriterionScore` |
  | Cuota mensual de correcciones | `GradingQuota` |
  | Corrector (proveedor LLM o falso) | `LlmCorrector` (`ILlmCorrector`) |
  | Estadísticas | `Stats` |
  | Porcentaje de aciertos | `Accuracy` |
  | Simulacro (de examen) | `MockExam` (un `QuizAttempt` con `Mode = MockExam`) |
  | Ejercicio (de la oposición, formato del simulacro) | `ExamExercise` |
  | Nota | `Score` |
  | Nota para aprobar | `PassScore` |
  | Penalización por fallo (fracción de un acierto) | `PenaltyRatio` |
  | En blanco | `Blank` |
  | Entrega (de un simulacro) | `Submission` |
  | Repaso espaciado | `SpacedReview` |
  | Pregunta marcada (para repasar después) | `QuestionBookmark` (modo de test `Bookmarks`) |
  | Nota personal (del usuario en una pregunta) | `QuestionNote` (modo de test `Notes`) |
  | Búsqueda de preguntas | `QuestionSearch` |
  | Test con resultados de búsqueda | modo de test `Search` |
  | Reporte (de una pregunta que el usuario cree errónea) | `QuestionReport` |
  | Motivo del reporte | `QuestionReportReason` |
  | Estado del reporte | `QuestionReportStatus` |
  | Programación de repaso (de una pregunta) | `ReviewSchedule` |
  | Estabilidad (días hasta que la probabilidad de recordar baja al 90 %) | `Stability` |
  | Dificultad (de una pregunta para el usuario) | `Difficulty` |
  | Retención objetivo (probabilidad de recordar al repasar) | `DesiredRetention` |
  | Valoración del repaso | `ReviewRating` (`Again`, `Hard`, `Good`, `Easy`) |
  | Retrievabilidad (probabilidad actual de recordar) | `Retrievability` |
  | Fecha de repaso | `DueOn` |
  | Ajustes | `Settings` |
  | Oposición elegida (la que se recuerda entre sesiones) | `SelectedExam` |
  | Bloque (agrupación de temas del temario) | `Section` |
  | Test personalizado (varios temas o solo no vistas) | `QuizAttempt` con `Mode = Custom` |
  | Pregunta vista (ya respondida alguna vez por el usuario) | `AnsweredQuestion` |
  | Pregunta no vista | `UnseenQuestion` (filtro `UnseenOnly`) |
  | Sesión «Estudiar hoy» (la del día, compuesta por prioridad) | `DailySession` (`QuizAttempt` con `Mode = DailySession`) |
  | Categoría (de una pregunta en la sesión) | `DailySessionSource` (`Due`, `Mistake`, `Unseen`, `Practice`) |
  | Refuerzo (pregunta ya vista de un tema flojo) | `Practice` |
  | Examen oficial (de una convocatoria anterior) | `OfficialExam` |
  | Parte (de un examen oficial) | `OfficialExamPart` |
  | Supuesto (de un examen oficial) | `OfficialExamCase` |
  | Fuente (del examen oficial) | `OfficialExamSource` |
  | Pregunta de reserva | `IsReserve` |
  | Pregunta anulada | `IsAnnulled` |
  | Pregunta evaluable | `Evaluable` |
  | Reserva no usada | `UnusedReserve` |
  | Aviso de cambio normativo | `OutdatedNote` |
  | Intento de examen oficial | `QuizAttempt` con `Mode = OfficialExam` |
  | Mejor intento | `BestAttempt` |
  | Test repetido (las mismas preguntas que otro test, en otro orden) | `Retake` (`QuizAttempt` con `Mode = Retake`) |
  | Configuración guardada (de un test personalizado, solo en el móvil) | `SavedQuizSetup` |

### Calidad
- **Tests**:
  - xUnit v3 (Microsoft Testing Platform), Shouldly y NSubstitute.
  - Testcontainers para los tests de integración contra PostgreSQL real.
  - NetArchTest para las reglas de arquitectura.
- **Build**:
  - `TreatWarningsAsErrors` y analizadores `latest-recommended`.
  - NuGet Audit bloquea los paquetes con vulnerabilidades.

## Consecuencias
- El coste fijo es casi nulo, a cambio de no tener alta disponibilidad, algo asumible en uso personal.
- Pasar a producción exige revisar la exposición de la API, `/health` incluido, la privacidad del proveedor de LLM y el RGPD.
- La compilación de iOS queda aplazada. El proyecto MAUI ya está preparado para añadir `net10.0-ios`.
