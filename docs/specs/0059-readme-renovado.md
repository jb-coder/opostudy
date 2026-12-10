# 0059 — README renovado

- **Issue:** #188
- **Milestone:** v0.11.0
- **Estado:** implementada

## Objetivo
Convertir el README en el escaparate del proyecto: en 10 segundos tiene que quedar claro qué hace la app, cómo se ve y con qué está hecha. La configuración local, que hoy ocupa la mitad del README, pasa a `docs/desarrollo.md`. Se añade la doble licencia (MIT para el código, CC BY-NC 4.0 para el contenido).

## Alcance
**Incluye:**
- Cabecera con icono, nombre, lema de una línea y fila de badges.
- Capturas reales en tema claro y oscuro (Inicio, test con aclaración, simulacro y estadísticas) y un GIF corto de un test, en `docs/assets/readme/`.
- Funcionalidades en bloques con emoji.
- Cifras del contenido (temas, preguntas y supuestos), comprobadas por un test contra `content/`.
- Diagrama de arquitectura en Mermaid.
- Roadmap visual (hecho / en curso / siguiente) enlazado a los milestones.
- `docs/desarrollo.md` con toda la configuración local que sale del README; el README conserva un apartado «Arrancar en local» breve.
- `LICENSE` (MIT) en la raíz y `content/LICENSE` (CC BY-NC 4.0).
- Descripción y topics del repositorio en GitHub.

**No incluye:**
- **Ninguna mención a la oposición concreta del contenido actual** (ni su nombre, ni el organismo, ni el grupo, ni la provincia) en el README, en `docs/desarrollo.md`, en las capturas ni en los metadatos de GitHub. El README habla de «oposiciones» en genérico. Tampoco hay cifra de «oposiciones» ni lista de tipos de oposición.
- Cambios en `content/`, en otros docs (ADR, specs) ni en el código de la app o la API.
- Una web del proyecto o GitHub Pages.
- Captura del supuesto corregido: en local no hay proveedor LLM configurado y las correcciones guardadas son del corrector de prueba. Se añadirá cuando haya una corrección real por IA.

## Diseño
### Estructura del README
En este orden:

1. **Cabecera** centrada (`<p align="center">`):
   - Icono: `docs/assets/readme/icon.svg`, generado combinando `src/OpoStudy.Mobile/Resources/AppIcon/appicon.svg` (fondo) y `appiconfg.svg` (primer plano) en un solo SVG de 128×128 con esquinas redondeadas. Se ve bien sobre fondo claro y oscuro.
   - `# OpoStudy` y el lema: «Prepara tus oposiciones con tests explicados, simulacros reales y supuestos prácticos corregidos por IA.»
   - Badges de shields.io, en una fila: CI (`ci.yml`), CodeQL (`codeql.yml`), última release (`github/v/release/jb-coder/opostudy`), .NET 10, .NET MAUI, Android, licencia MIT y contenido CC BY-NC 4.0. Cada uno enlaza a su destino (workflow, releases, `LICENSE`, `content/LICENSE`).
   - Una línea de estado: «Proyecto personal en desarrollo (0.x)».
2. **Capturas**: una tabla de 3 columnas con Inicio, test con aclaración y simulacro, y debajo otra de 2 con estadísticas y el GIF. Cada captura va en un `<picture>` con `<source media="(prefers-color-scheme: dark)" srcset="...-dark.png">` y `<img src="...-light.png" alt="..." width="250">`. El `alt` describe la pantalla en español.
   - Ficheros: `docs/assets/readme/{home,quiz,mock-exam,stats}-{light,dark}.png` y `docs/assets/readme/quiz.gif`.
3. **Funcionalidades**: una tabla de 2 columnas con bloques «emoji + título en negrita + una frase»:
   - 📝 Tests con aclaración y fuente legal de cada respuesta.
   - ⏱️ Simulacros con tiempo y penalización por error, como en el examen.
   - 🔁 Repaso espaciado de las preguntas falladas.
   - 🤖 Supuestos prácticos corregidos por IA con rúbrica.
   - 🔥 Racha, XP y protectores de racha.
   - 📶 Modo sin conexión: tests offline que se sincronizan después.
   - ♿ Accesibilidad WCAG 2.2 AA, tema claro y oscuro.
4. **El contenido en cifras**: bloque entre marcadores (ver «Cifras»).
5. **Arquitectura**: diagrama Mermaid `flowchart LR`:
   - `App MAUI (Android)` → `API ASP.NET Core 10` → `PostgreSQL 17`
   - `Worker` → `PostgreSQL 17` y `Worker` → `LLM (Gemini / Claude)`
   - `App MAUI` → `Firebase Auth`; `API` valida tokens de `Firebase Auth`
   - `content/*.json` → `ContentImporter` → `PostgreSQL 17`
   Debajo, la lista breve del stack que ya existe (MAUI, Minimal APIs + Aspire, EF Core 10, Firebase Auth, OpenTelemetry, Docker Compose en VPS).
6. **Roadmap**: tabla `Estado | Versión | Qué trae`, con enlaces a `https://github.com/jb-coder/opostudy/milestone/<n>`:
   - ✅ Hecho: `v0.10.0` (milestone 10) — selectores rediseñados e historial de tests. Una sola fila para lo publicado; enlaza también a Releases.
   - 🚧 En curso: `v0.11.0` (14) — README renovado, exámenes oficiales, sesión «Estudiar hoy», enlaces al BOE, avisos de cambios normativos y estrategia con penalización.
   - ⏭️ Siguiente: `v0.12.0` (15) — tiempo por pregunta, rehacer tests, modo tarjeta, FSRS, notas y buscador.
   - ⏭️ Siguiente: `v0.13.0` (16) — cuenta atrás y segundo intento en supuestos, widget de Android, fichas del Bloque I.
   - 🎯 Meta: `v1.0.0` (7) — publicación en Google Play.
7. **Arrancar en local**: requisitos (SDK .NET 10, Docker Desktop, workload `maui-android` para la app), activar el hook anti-secretos (`git config core.hooksPath .githooks`, requiere gitleaks), `dotnet run --project src/OpoStudy.AppHost` y un enlace a `docs/desarrollo.md` para Firebase, user-secrets y la URL de la API.
8. **Contribuir y flujo de trabajo**: Gitflow y PR con CI en verde (2 líneas, como hoy). Recordatorio de que el repo es público y no se commitean secretos (2 líneas, con enlace a `docs/desarrollo.md#secretos`).
9. **Licencia**: código MIT (`LICENSE`); contenido de `content/` (preguntas, aclaraciones, supuestos) CC BY-NC 4.0 (`content/LICENSE`): se puede compartir y adaptar citando la fuente, sin uso comercial. Los textos legales citados (BOE) son de dominio público.

### Cifras
Bloque en el README:

```markdown
<!-- content-stats:start -->
| 📚 Temas | ❓ Preguntas | 🧩 Supuestos prácticos |
|:---:|:---:|:---:|
| **{temas}** | **{preguntas}** | **{supuestos}** |
<!-- content-stats:end -->
```

- `temas`: número de ficheros `content/exams/*/topics/*.json`.
- `preguntas`: suma de `questions.Length` en esos ficheros.
- `supuestos`: número de ficheros `content/exams/*/practical-cases/*.json`.

Test nuevo en `tests/OpoStudy.Infrastructure.Tests/Content/ReadmeContentStatsTests.cs` (reutiliza la búsqueda de la raíz del repo de `RepositoryContentTests`, extrayéndola a un helper si hace falta): calcula las tres cifras, genera el bloque exacto de arriba y comprueba con Shouldly que coincide con el texto entre los marcadores del README (normalizando finales de línea). Nombre: `Readme_ContentStatsBlock_MatchesContentFolder`. Si falla, el mensaje muestra el bloque esperado para copiarlo.

### docs/desarrollo.md
Nuevo, en español. Contiene **literalmente** todo lo que sale del README, sin perder nada:
- `## Secretos` (repo público, user-secrets / GitHub secrets / Docker secrets, hook de gitleaks).
- `## Configuración local` (Firebase `ProjectId` con y sin AppHost).
- `### App Android: Firebase (google-services.json)` con los 4 pasos, el comportamiento en Debug/Release y el secret `GOOGLE_SERVICES_JSON_BASE64`.
- `### App Android: URL de la API` (emulador, dispositivo USB, Release y HTTP en claro).
- Añade al principio los comandos de la sección «Comandos» habituales: build del backend (`dotnet build OpoStudy.Backend.slnf`), tests (`dotnet test --solution OpoStudy.Backend.slnf`, requiere Docker) y build de la app Android.

### Licencias
- `LICENSE`: texto MIT estándar, `Copyright (c) 2026 jb-coder`. Tiene que ser el texto canónico para que GitHub lo detecte.
- `content/LICENSE`: aviso corto de CC BY-NC 4.0 (título, copyright, ámbito «todo el contenido de este directorio», enlace a `https://creativecommons.org/licenses/by-nc/4.0/` y al legalcode). Aclara que los textos normativos citados no están sujetos a esta licencia.

### Capturas y GIF
Se hacen en la sesión principal con el usuario (requieren el AppHost, el emulador y una cuenta de prueba), no en el subagente:
- Cuenta de prueba sin datos personales (nombre y correo genéricos).
- Emulador Android, `adb exec-out screencap -p`, mismas pantallas en tema claro y oscuro.
- **El nombre de la oposición no debe verse**: se eligen encuadres y pantallas donde no aparezca y, si no es posible, se recorta o tapa esa zona.
- PNG optimizados (ancho ~1080 px reducido a la mitad, objetivo < 300 KB cada uno). GIF de un test: `adb shell screenrecord` → GIF de ≤ 10 s, ≤ 3 MB.

### GitHub
Con confirmación del usuario antes de aplicarlo:
- Descripción: «App para preparar oposiciones con tests explicados, simulacros y supuestos prácticos corregidos por IA (.NET MAUI + ASP.NET Core)».
- Topics: `dotnet`, `maui`, `dotnet-maui`, `android`, `aspnet-core`, `minimal-api`, `aspire`, `postgresql`, `ef-core`, `firebase-auth`, `oposiciones`, `quiz-app`, `spaced-repetition`, `study-app`.

## Seguridad
- Sin secretos: el README y `docs/desarrollo.md` solo usan marcadores (`<id>`). El id de proyecto de Firebase no aparece.
- Las capturas no muestran correos, nombres reales, tokens ni URLs internas.
- Gitleaks en CI pasa.

## Criterios de aceptación
- [x] El README sigue la estructura de arriba y se ve bien en GitHub en modo claro y oscuro (`<picture>` en las capturas; icono legible en ambos).
- [x] Ni el README, ni `docs/desarrollo.md`, ni las capturas, ni la descripción ni los topics mencionan la oposición concreta: `grep -niE "málaga|malaga|diputaci|programador|C1\b" README.md docs/desarrollo.md` no devuelve nada.
- [x] Las capturas usan una cuenta de prueba, sin datos personales.
- [x] Todos los enlaces relativos del README y de `docs/desarrollo.md` apuntan a ficheros que existen.
- [x] `docs/desarrollo.md` conserva completa la configuración que sale del README.
- [x] `Readme_ContentStatsBlock_MatchesContentFolder` pasa.
- [x] `LICENSE` (MIT) y `content/LICENSE` (CC BY-NC 4.0) añadidos; tras el merge, GitHub detecta MIT.
- [x] Descripción y topics del repositorio actualizados.

## Plan de tests
- Unitarios: `Readme_ContentStatsBlock_MatchesContentFolder` (Infrastructure.Tests).
- Integración: ninguno.
- Manual: vista previa del README en GitHub (rama) en tema claro y oscuro; comprobar enlaces, badges, diagrama Mermaid y capturas; `grep` de menciones a la oposición.
