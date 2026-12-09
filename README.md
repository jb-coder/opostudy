<p align="center">
  <img src="docs/assets/readme/icon.svg" alt="Icono de OpoStudy" width="96" height="96">
</p>

<h1 align="center">OpoStudy</h1>

<p align="center">
  Prepara tus oposiciones con tests explicados, simulacros reales y supuestos prácticos corregidos por IA.
</p>

<p align="center">
  <a href="https://github.com/jb-coder/opostudy/actions/workflows/ci.yml"><img src="https://img.shields.io/github/actions/workflow/status/jb-coder/opostudy/ci.yml?branch=develop&label=CI" alt="CI"></a>
  <a href="https://github.com/jb-coder/opostudy/actions/workflows/codeql.yml"><img src="https://img.shields.io/github/actions/workflow/status/jb-coder/opostudy/codeql.yml?branch=develop&label=CodeQL" alt="CodeQL"></a>
  <a href="https://github.com/jb-coder/opostudy/releases"><img src="https://img.shields.io/github/v/release/jb-coder/opostudy" alt="Última release"></a>
  <img src="https://img.shields.io/badge/.NET-10-512BD4" alt=".NET 10">
  <img src="https://img.shields.io/badge/.NET%20MAUI-512BD4" alt=".NET MAUI">
  <img src="https://img.shields.io/badge/Android-3DDC84?logo=android&logoColor=white" alt="Android">
  <a href="LICENSE"><img src="https://img.shields.io/badge/c%C3%B3digo-MIT-blue" alt="Licencia MIT"></a>
  <a href="content/LICENSE"><img src="https://img.shields.io/badge/contenido-CC%20BY--NC%204.0-lightgrey" alt="Contenido CC BY-NC 4.0"></a>
</p>

<p align="center"><em>Proyecto personal en desarrollo (0.x)</em></p>

## Capturas

| Inicio | Test con aclaración | Simulacro |
|:---:|:---:|:---:|
| <picture><source media="(prefers-color-scheme: dark)" srcset="docs/assets/readme/home-dark.png"><img src="docs/assets/readme/home-light.png" alt="Pantalla de inicio con el resumen de estudio" width="250"></picture> | <picture><source media="(prefers-color-scheme: dark)" srcset="docs/assets/readme/quiz-dark.png"><img src="docs/assets/readme/quiz-light.png" alt="Test con la aclaración de una respuesta" width="250"></picture> | <picture><source media="(prefers-color-scheme: dark)" srcset="docs/assets/readme/mock-exam-dark.png"><img src="docs/assets/readme/mock-exam-light.png" alt="Simulacro con tiempo y penalización" width="250"></picture> |

| Supuesto corregido | Estadísticas | Un test en acción |
|:---:|:---:|:---:|
| <picture><source media="(prefers-color-scheme: dark)" srcset="docs/assets/readme/practical-case-dark.png"><img src="docs/assets/readme/practical-case-light.png" alt="Supuesto práctico corregido con su rúbrica" width="250"></picture> | <picture><source media="(prefers-color-scheme: dark)" srcset="docs/assets/readme/stats-dark.png"><img src="docs/assets/readme/stats-light.png" alt="Estadísticas de estudio y racha" width="250"></picture> | <img src="docs/assets/readme/quiz.gif" alt="Animación de la resolución de un test" width="250"> |

## Funcionalidades

| | |
|---|---|
| 📝 **Tests con aclaración**<br>Cada respuesta incluye su explicación y la fuente legal. | ⏱️ **Simulacros**<br>Con tiempo y penalización por error, como en el examen. |
| 🔁 **Repaso espaciado**<br>Vuelven las preguntas que has fallado. | 🤖 **Supuestos con IA**<br>Supuestos prácticos corregidos por IA con rúbrica. |
| 🔥 **Racha y XP**<br>Racha, XP y protectores de racha. | 📶 **Modo sin conexión**<br>Tests offline que se sincronizan después. |
| ♿ **Accesible**<br>WCAG 2.2 AA, tema claro y oscuro. | |

## El contenido en cifras

<!-- content-stats:start -->
| 📚 Temas | ❓ Preguntas | 🧩 Supuestos prácticos |
|:---:|:---:|:---:|
| **40** | **1000** | **13** |
<!-- content-stats:end -->

## Arquitectura

```mermaid
flowchart LR
    App["App MAUI (Android)"] --> Api["API ASP.NET Core 10"]
    Api --> Db[("PostgreSQL 17")]
    Worker --> Db
    Worker --> Llm["LLM (Gemini / Claude)"]
    App --> Auth["Firebase Auth"]
    Api -. valida tokens .-> Auth
    Content["content/*.json"] --> Importer["ContentImporter"]
    Importer --> Db
```

- App: .NET 10 MAUI (Android primero, iOS después)
- API: ASP.NET Core 10 (Minimal APIs) + Worker, orquestado en local con .NET Aspire
- Datos: PostgreSQL 17 + EF Core 10
- Auth: Firebase Authentication (Google, Facebook, correo)
- IA (solo supuestos prácticos): proveedor configurable (Gemini / Claude)
- Observabilidad: OpenTelemetry + Aspire Dashboard
- Despliegue: Docker Compose en VPS

Decisiones y glosario en [`docs/adr/0001-stack-y-arquitectura.md`](docs/adr/0001-stack-y-arquitectura.md).

## Roadmap

| Estado | Versión | Qué trae |
|---|---|---|
| ✅ Hecho | [`v0.10.0`](https://github.com/jb-coder/opostudy/milestone/10?closed=1) ([releases](https://github.com/jb-coder/opostudy/releases)) | Selectores rediseñados e historial de tests |
| 🚧 En curso | [`v0.11.0`](https://github.com/jb-coder/opostudy/milestone/14) | README renovado, exámenes oficiales, sesión «Estudiar hoy», enlaces al BOE, avisos de cambios normativos y estrategia con penalización |
| ⏭️ Siguiente | [`v0.12.0`](https://github.com/jb-coder/opostudy/milestone/15) | Tiempo por pregunta, rehacer tests, modo tarjeta, FSRS, notas y buscador |
| ⏭️ Siguiente | [`v0.13.0`](https://github.com/jb-coder/opostudy/milestone/16) | Cuenta atrás y segundo intento en supuestos, widget de Android, fichas del Bloque I |
| 🎯 Meta | [`v1.0.0`](https://github.com/jb-coder/opostudy/milestone/7) | Publicación en Google Play |

## Arrancar en local

Requisitos: SDK de .NET 10, Docker Desktop y, para la app, el workload `maui-android`.

```bash
git config core.hooksPath .githooks   # hook anti-secretos (requiere gitleaks)
dotnet run --project src/OpoStudy.AppHost
```

Firebase, user-secrets y la URL de la API para la app están en [`docs/desarrollo.md`](docs/desarrollo.md).

## Contribuir y flujo de trabajo

Gitflow (`main`, `develop`, `feature/*`, `release/*`, `hotfix/*`). Todo cambio entra por Pull Request con CI en verde.

El repositorio es **público**: nunca se commitean secretos (ver [Secretos](docs/desarrollo.md#secretos)).

## Licencia

- Código: [MIT](LICENSE).
- Contenido de `content/` (preguntas, aclaraciones y supuestos): [CC BY-NC 4.0](content/LICENSE). Se puede compartir y adaptar citando la fuente, sin uso comercial.
- Los textos legales citados (BOE) son de dominio público.
