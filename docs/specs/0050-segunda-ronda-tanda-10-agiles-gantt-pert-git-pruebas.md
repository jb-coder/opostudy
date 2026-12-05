# 0050 — Contenido, 2.ª ronda, tanda 10: metodologías ágiles y Métrica, Gantt y PERT, control de versiones, pruebas e integración (temas 26, 27, 28 y 29)

- **Issue:** #128 (sub-issue de #97)
- **Milestone:** v0.8.0
- **Estado:** lista

> Décima tanda de la segunda ronda de preguntas (plan completo en la spec 0040). Solo contenido: sin cambios de código, de esquema ni de modelo.
> Reglas canónicas: formato en la spec 0003, criterios de calidad y proceso en la spec 0004, fuentes técnicas en la spec 0022. Modelos: spec 0049 (tanda 8 de esta ronda), spec 0041 (decisión 1, longitudes) y spec 0031 (primera ronda de estos temas: fuentes admitidas, contradicciones, reparto de Métrica v3 entre temas, reparto de lo común y fronteras con el supuesto 0004, que siguen vigentes). Procedimiento: skill `content-author`.

## Objetivo
Llevar a 25 preguntas los temas 26, 27, 28 y 29 (60 preguntas nuevas), todas con fuente técnica (ninguno de estos temas tiene norma; spec 0031, decisión 7). Las órdenes de Git, las clases de JUnit, los Jenkinsfile, las guías de Ansible y los cálculos de planificación se ejecutan antes de entrar.

## Recuento actual (`topics/*.json`, 05-12-2026)
880 preguntas: 32 temas con 25 y 8 con 10. Los temas 26, 27, 28 y 29 tienen 10 cada uno (`0001`-`0010`). Tras esta tanda: 940. La tanda 9 (#127: temas 19, 20, 22 y 23) sigue abierta, así que esta tanda no cierra la #97.

## Alcance
**Incluye:**
- `topics/metodologias-agiles.json`, `topics/gantt-pert.json`, `topics/control-versiones.json` y `topics/pruebas-integracion-despliegue.json`: 15 preguntas nuevas cada uno (`0011`-`0025`).
- **Corrección de versión en `pruebas-integracion-despliegue` `0009`** (decisión 3): «Ansible, documentación (core 2.21)» pasa a «(core 2.22)», tras comprobar que «Handlers: running operations on change» y «Desired state and idempotency» siguen respaldando la correcta y la `explanation`. Ni la `key` ni el enunciado, las opciones o la `explanation` cambian.

**No incluye:**
- Preguntas de otros temas (la tanda 9 tiene su propia issue).
- Lo que la spec 0031 dejó fuera y sigue fuera: varianza, desviación típica y probabilidad de cumplir el plazo en PERT; XP, Lean, SAFe, DSDM, PMBOK, PRINCE2, PM² e ISO 21502; Subversion y Mercurial como herramientas; GitHub, GitLab, Docker, Kubernetes, Incus, LXD, Gradle, TestNG, Cucumber, AWX y Terraform.
- Cambios en `exam.json`, en el JSON Schema, en el importador o en la app.

## Diseño
### Ámbito (enunciado del BOP, `title` en `exam.json`)
- **Tema 26 (Tema 18 del Bloque II-B).** Metodologías ágiles. Dirección y gestión de proyectos TI. Métrica.
- **Tema 27 (Tema 19).** Metodologías predictivas para la gestión de proyectos: GANTT, PERT.
- **Tema 28 (Tema 20).** Herramientas de control de versiones. Estrategias. Repositorios locales y distribuidos. Soluciones de código abierto.
- **Tema 29 (Tema 21).** Pruebas con JUnit y Selenium. Integración con Nexus, Jenkins y SonarQube. Despliegue con Ansible y LXC.

### Fuentes técnicas (descargadas el 05-12-2026 al scratchpad, todas con respuesta 200)
Las admitidas por la spec 0031 (decisión 2), con la versión de hoy. No se añade ninguna fuente nueva.

| Fuente | Vigente (05-12-2026) | Se cita | `legalReference` | Temas |
|---|---|---|---|---|
| Manifiesto por el Desarrollo Ágil de Software y sus principios | 2001, traducción oficial al español | La misma | `Manifiesto Ágil, principios`; `Manifiesto Ágil, valores` | 26 |
| The Scrum Guide | Noviembre de 2020 (el historial de scrumguides.org no recoge ninguna posterior); traducción oficial (España) | La misma | `Guía de Scrum 2020, «Daily Scrum»` | 26 |
| The Kanban Guide | v2025.5 (mayo de 2025); también la v2020.12 | 05-2025; solo lo que es igual en la de 2020 | `The Kanban Guide (05-2025), «Flow Metrics»` | 26 |
| Métrica v3 | Versión 3 (14 PDF del PAe, descargados hoy) | La misma | `Métrica v3, Gestión de Proyectos, GPS 2`; `Métrica v3, Técnicas y prácticas, «Pruebas de Integración»` | 26 y 27 |
| NASA Schedule Management Handbook | NASA/SP-2010-3403 Rev. 2 (efectiva el 15-03-2024, sin caducidad; es la que enlaza hoy la página de guías de PP&C) | La misma | `NASA Schedule Management Handbook (SP-2010-3403 Rev. 2), §5.5.8.2` | 27 |
| DOE, Earned Value Management Tutorial, módulo 3: Project Scheduling | PDF de energy.gov (sin versión) | El mismo | `DOE, Earned Value Management Tutorial, módulo 3, «Schedule Formats»` | 27 |
| Pro Git | 2.ª ed. (edición en línea 2.1.450, 25-05-2026, sin cambios desde la primera ronda) | 2.ª ed. | `Pro Git (2.ª ed.), §4.1, «The Protocols»` | 28 |
| Git, referencia | 2.56.1 (sin cambios desde la primera ronda); páginas tomadas de `Documentation/` del código fuente | Git, sin versión menor | `Git, referencia, git-stash` | 28 |
| JUnit | 6.1.3 estable (la 6.2 sigue en M1); 5.14.5 | 6.1; igual en la 5.14 | `JUnit 6.1, User Guide, «Nested Tests»` | 29 |
| Selenium | 4.54.0 (23-11-2026) | Selenium 4 | `Selenium, documentación, «Locator strategies»` | 29 |
| Jenkins | LTS 2.580.3; el manual no tiene versión | Jenkins | `Jenkins, User Handbook, «Pipeline Syntax», «parallel»` | 29 |
| SonarQube | Server 2026.5 (sin 2026.6 publicada); Community Build | Server 2026.5; igual en Community Build | `SonarQube Server 2026.5, «Quality standards and new code»` | 29 |
| Sonatype Nexus Repository | 3.99.0; ayuda sin versión | 3.x | `Sonatype Nexus Repository 3, «Repository Management»` | 29 |
| Ansible | Documentación «latest» = Ansible 15 (core 2.22, la 2.22.1 en PyPI); Ansible 14 (core 2.21) acaba en diciembre de 2026 | Ansible (core 2.22); igual en la 2.21 | `Ansible, documentación (core 2.22), «Validating tasks: check mode and diff mode»` | 29 |
| LXC | 7.0 LTS; también 6.0 LTS | LXC, sin versión | `LXC, documentación, «Security»`; `lxc-usernet(5)` | 29 |

Notas:
- **Fuentes en inglés:** se citan traducidas y sin comillas angulares; el término original, entre paréntesis si hace falta. Los títulos de página y de apartado van en su idioma y exactos (se comprueban en el `.txt`).
- **Scrum:** términos ingleses habituales (Product Owner, Scrum Master, Developers, Daily Scrum), como en las publicadas y el supuesto 0004. La traducción manda en las citas en español; la inglesa, en caso de duda.
- **Kanban:** solo lo que dicen igual la v2020.12 y la v2025.5 (comparadas con script). Fuera: la SLE como parte del DoW, el nombre «Kanban Measures» y cómo se controla el WIP.
- **Métrica v3:** reparto entre temas de la spec 0031, sin cambios. Los pies de página de los PDF nombran un ministerio: no se copian.
- **Git:** los fragmentos fijan la rama inicial (`git init -b main`) y la identidad; nada depende de la configuración. Se ejecutan en tres versiones (tabla de código).
- **JUnit:** el enunciado dice «En JUnit (Jupiter)…»; anotaciones y paquetes iguales en la 5 y la 6.
- **Datos volátiles excluidos:** valores por defecto, límites, puertos, rutas de instalación, nombres de paquetes, ediciones y licencias de pago, opciones de línea de órdenes recientes y versiones.

### Contradicciones y textos que quedan fuera
Siguen todas las de la spec 0031. Además, por lo ya publicado (lo que es respuesta o distractor de una publicada no es respuesta de una nueva):

| Texto | Motivo |
|---|---|
| Manifiesto: el software funcionando como medida de progreso; documentación completa, plan inicial y horas como respuesta | `metodologias-agiles` `0001` |
| Scrum: cancelación del Sprint; los tres pilares como respuesta (transparencia, inspección, adaptación) y «autogestión» como pilar; selección de elementos, estimación y creación del Sprint Backlog como responsabilidad del Scrum Master | `metodologias-agiles` `0002`-`0004` |
| Scrum: artefactos y compromisos, gestión del Product Backlog, duración del Sprint, Definition of Done, Sprint Review frente a Sprint Retrospective | Supuesto 0004 (apartado 1) |
| Scrum: duración máxima de los eventos «para un Sprint de un mes» | Spec 0031: si entra, el enunciado dice la duración del Sprint |
| Kanban: Throughput como respuesta; Cycle Time, Work Item Age y WIP como respuesta de «recuento de terminados» | `metodologias-agiles` `0005`; una nueva de métricas pregunta otra cosa que el recuento |
| Métrica: procesos principales; perfil Analista (catálogo de requisitos); estrategia clásica; Comité de Seguimiento y cambios de requisitos (GPS 7 y 8); pruebas de regresión («efecto onda») | `metodologias-agiles` `0006`-`0010`; integración, aceptación y sistema son sus distractores: una nueva pregunta su definición por el objetivo propio de cada una, no por el «efecto onda» |
| Métrica: suceso PERT, matriz de encadenamientos, encadenamiento orgánico, patrón de límites (personas en pleno rendimiento), WBS | `gantt-pert` `0001`, `0002`, `0008`-`0010` |
| Métrica: hito, encadenamiento por ocupación de recursos y paralelismo de actividades | Supuesto 0010 (preguntas 08 y 09) |
| CPM: duración del proyecto, camino crítico, holgura total y libre, retrasos que consumen holgura, comienzo-comienzo con desfase, compresión de una actividad crítica | `gantt-pert` `0004`-`0007` y supuesto 0010 (preguntas 01-07 y 10). Una nueva de cálculo pregunta otro dato (índices de la NASA, histograma, extrapolación) |
| Fórmula de tres valores de PERT | `gantt-pert` `0003` y supuesto 0010 |
| Git: Mercurial como DVCS; `status -s` con `MM`; objeto tree; rebase; fusión a tres bandas; `reset --soft`; `revert`; `fetch` y `origin/main`; gestor de integración; `cherry-pick` | `control-versiones` `0001`-`0010` |
| Git: el flujo de dictador y tenientes y el rechazo del `push` por no ser avance rápido como respuesta | Distractores de `control-versiones` `0009` |
| Git: blob como «contenido sin nombre» y commit como «árbol raíz, padres, autoría y mensaje» como respuesta | Distractores de `control-versiones` `0003` |
| Git: Gitflow, ramas `feature`/`release`/`hotfix`, troncal, Pull Request y protección, `merge --no-ff`, `tag -a`, `push -u`, `switch -c`, `branch -d` | Supuesto 0004 (apartado 2) |
| JUnit: ciclo `PER_CLASS` y su salida; suposiciones; `assertThrows`, `@ParameterizedTest` con `@CsvSource` o `@ValueSource` | `pruebas-integracion-despliegue` `0001`-`0002` y supuesto 0004 (apartado 3). «11 11» o un ciclo por método como respuesta son distractores de `0001` |
| Selenium: espera implícita y `NoSuchElementException`/`TimeoutException`; Page Object | `pruebas-integracion-despliegue` `0003`-`0004` |
| Nexus: repositorio hosted, proxy (caché de uno remoto), group y política de limpieza como respuesta; repositorio de versiones o de snapshots, `mvn deploy` y credenciales | `pruebas-integracion-despliegue` `0005` (opciones) y supuesto 0004 (apartado 4) |
| Jenkins: condiciones de `post` (`failure`, `unstable`, `unsuccessful`) y ámbito de `environment` en un stage; `junit`, `withSonarQubeEnv`, `waitForQualityGate`, `when { branch }`, `withCredentials`, `timeout`, `disableConcurrentBuilds`, `agent { label }` | `pruebas-integracion-despliegue` `0006`-`0007` y supuesto 0004 |
| SonarQube: perfil de calidad como respuesta; quality gate (condiciones), código nuevo y exclusiones como respuesta de «qué es un perfil» | `pruebas-integracion-despliegue` `0008`: una nueva puede preguntar el código nuevo o el quality gate por su definición propia, no con opciones calcadas de `0008` |
| Ansible: handlers que se ejecutan una vez y solo si hay cambio | `pruebas-integracion-despliegue` `0009` |
| LXC: contenedor sin privilegios (asignación del uid 0); núcleo propio y cgroups como respuesta | `pruebas-integracion-despliegue` `0010` |

### Fronteras para no crear gemelas
**Con las preguntas publicadas de cada tema:** las `key` existentes no cambian (salvo la corrección de `0009`); ninguna pregunta nueva pregunta el mismo dato ni tiene por respuesta un distractor de las publicadas (tabla anterior).

**Con los temas publicados de otras tandas:**
- `bases-de-datos-sql` (Métrica: E-R y normalización), `bpmn` (Métrica: modelado de procesos) y `arquitectura-mvc` (Métrica: casos de uso): el 26 no pregunta esas técnicas (reparto de Métrica de la spec 0031).
- `linux-cloud` (procesos, permisos, órdenes, nube NIST 800-145): en LXC no se preguntan modelos de nube ni órdenes de Linux generales.
- `servidores-web` (HTTP): Jenkins, Nexus y SonarQube no se preguntan por códigos ni cabeceras HTTP.
- `auditoria-informatica`, `ens` y `normalizacion`: el 29 no pregunta medidas de seguridad de norma ni certificaciones; el 26 no pregunta normas ISO.
- `java` y `dotnet` (temas 19 y 20, tanda 9 pendiente): JUnit y Maven son del 29; en JUnit la pregunta no se responde con saber Java. La spec de la tanda 9 tendrá que respetar estas 60.

**Con los supuestos** (texto completo, no solo las citas):

| Supuesto | Toca la tanda | Frontera |
|---|---|---|
| 0004 Scrum e integración continua | Scrum (artefactos, compromisos, Product Owner, duración del Sprint, DoD, Review y Retrospective); Git (estrategia de ramas y órdenes del ciclo); JUnit 5 (`assertEquals`, `assertThrows`, parametrizadas); Jenkinsfile (etapas, `post { always { junit } }`, SonarQube, `when`, credenciales); Nexus (`deploy`, versiones y snapshots) | Nada de esto es respuesta, objeto ni ejemplo de una pregunta nueva. Ni su escenario (Portal de Ayuntamientos, subvenciones) ni sus clases |
| 0010 Planificación con PERT (tipo test) | Duración esperada, camino crítico, holgura total y libre, retrasos, comienzo-comienzo con desfase, recursos en el Gantt, hito, compresión | El 27 no pregunta ninguno de esos cálculos ni conceptos como respuesta (tabla de contradicciones) |
| 0001 Subvenciones (.NET) | Pruebas de integración con `WebApplicationFactory` | Sin efecto: el 29 no pregunta .NET |
| Resto | No | — |

**Entre los cuatro ficheros** (spec 0031, reparto de lo común, sin cambios):

| Materia | Va en | No va en |
|---|---|---|
| Tipos de prueba de Métrica, caja blanca y negra, estrategias de integración | 26 | 29 |
| Pruebas con una herramienta | 29 | 26 |
| PERT, Gantt, WBS, recursos, hitos | 27 | 26 |
| Seguimiento, incidencias, cambios y cierre del proyecto | 26 | 27 |
| Gestión de la configuración (Métrica) | 26 | 28 y 29 |
| Git | 28 | 29 (Jenkins y SonarQube sin órdenes de Git) |
| Ramas como código nuevo o de referencia | 29 (SonarQube) | 28 |
| Repositorio de código (Git) frente a repositorio de artefactos (Nexus) | 28 y 29, sin enunciados que se confundan | 26 |
| Límite de trabajo en curso | 26 (Kanban) | 27 |

### Reparto orientativo por apartados
Se puede mover 1 pregunta entre apartados de un mismo tema, sin salirse de su ámbito ni de las tablas anteriores. «(f)»: con fragmento ejecutado. «(c)»: con cálculo por script.

| Tema | Apartado | Fuente (sin lo ya preguntado ni lo excluido) | Nº |
|---|---|---|---|
| 26 | Valores del Manifiesto (lo que se valora más) y principios (entrega frecuente, cambios de requisitos, ritmo sostenible, simplicidad, reflexión a intervalos regulares, conversación cara a cara) | Manifiesto Ágil | 2 |
| 26 | Scrum: empirismo y pensamiento lean, valores, Scrum Team (sin subequipos ni jerarquías, multifuncional), responsabilidades de los Developers, servicio del Scrum Master a la organización, Sprint Planning (por qué, qué y cómo), Daily Scrum, refinamiento del Product Backlog, Incremento (varios por Sprint, entrega antes del final), Sprint Goal y alcance renegociado con el Product Owner | Guía de Scrum 2020 | 5 |
| 26 | Kanban: control del WIP y sistema de tirar (pull), Work Item Age frente a Cycle Time, las tres prácticas por definición de una | The Kanban Guide | 1 |
| 26 | Métrica, estructura y participantes: interfaces (definición de una), objetivo de un proceso (EVS, ASI, DSI, CSI, IAS, MSI; mantenimiento correctivo y evolutivo), perfiles (Directivo, Jefe de Proyecto, Consultor, Programador), Comité de Dirección | Métrica v3, Introducción, Participantes y procesos | 2 |
| 26 | Métrica, Gestión de Proyectos: estimación del esfuerzo y planificación (GPI), seguimiento, incidencias y su registro (GPS, sin cambios de requisitos), cierre (GPF); para qué desarrollo sirve cada técnica de estimación (Albrecht, MARK II, Staffing Size) | Métrica v3, Gestión de Proyectos; Técnicas, «Técnicas de Estimación» | 2 |
| 26 | Métrica, pruebas y prácticas: unitarias (caja blanca y negra), integración (incremental ascendente y descendente, no incremental), sistema (tipos), implantación, aceptación; revisión formal y técnica; sesiones de trabajo (JAD, JRP); gestión de la configuración (definición de un elemento) | Métrica v3, Técnicas y prácticas; Gestión de Configuración | 3 |
| 27 | PERT de Métrica: actividad ficticia, reglas de construcción del grafo, cuadro de prelaciones a partir de la matriz (c) | Métrica v3, Técnicas, PERT | 2 |
| 27 | Gantt de Métrica: representación (barras, escala de tiempo), encadenamiento funcional por definición de la dependencia, fases | Métrica v3, Técnicas, Gantt | 1 |
| 27 | Histograma de recursos (c) | Métrica v3, Técnicas, «Histograma de recursos» | 1 |
| 27 | Patrón de límites: arranque y finalización, deducciones (sin personas en pleno rendimiento) (c) | Métrica v3, Técnicas, «Patrón de límites» | 1 |
| 27 | Diagrama de extrapolación: para qué sirve y qué significa cortar la bisectriz | Métrica v3, Técnicas | 1 |
| 27 | Planificación frente a programación, PDM frente a ADM, tipos de dependencia (sin comienzo-comienzo), adelantos y retrasos (lead y lag), formatos de la programación (hitos, barras, red) | DOE, módulo 3 | 2 |
| 27 | Programación de la NASA: WBS frente a IMS y jerarquía de la programación, actividades de nivel de esfuerzo (LOE), hitos de duración cero, restricciones (blandas y duras) y por qué minimizarlas, por qué evitar adelantos y retrasos, margen frente a holgura, camino conductor (driving path) y casi crítico, línea base, índice de ejecución de la línea base (BEI) (c), índice de longitud del camino crítico (CPLI) (c), SV y SPI (c), comprobación de salud (lógica abierta, holgura alta) | NASA, §5.3, §5.5, §6.2 y §7.3 | 7 |
| 28 | Sistemas locales, centralizados y distribuidos (punto único de fallo); instantáneas frente a diferencias; integridad por suma de comprobación (sin el nombre del algoritmo); los tres estados | Pro Git, cap. 1 | 2 |
| 28 | Soluciones de código abierto en el servidor: protocolos (local, HTTP inteligente y tonto, SSH, Git sin autenticación), repositorio desnudo (bare), Git Daemon, GitWeb | Pro Git, cap. 4 | 2 |
| 28 | Objetos y referencias: HEAD como referencia simbólica, empaquetado (packfiles) | Pro Git, cap. 10 | 1 |
| 28 | Ramas: avance rápido, conflicto de fusión y su estado (f), HEAD separado (f), ramas de seguimiento y `@{u}` | Pro Git, cap. 3; referencia | 3 |
| 28 | Deshacer: `restore --staged` (f), `reset --mixed` o `--hard` (f), `commit --amend`, `reflog` | Pro Git, §2.4 y §7.7; referencia | 2 |
| 28 | Estrategias: flujo centralizado, ramas de larga duración frente a ramas de tema (sin Gitflow), parches por correo (`format-patch` y `am`) | Pro Git, §3.4, §5.1-5.3 | 2 |
| 28 | Herramientas: `stash` (f), `.gitignore` (f), `bisect`, `blame`, hooks del lado del cliente o del servidor, `clean` (f) | Pro Git, cap. 7 y 8; referencia | 3 |
| 29 | JUnit: aserciones agrupadas (`assertAll`) (f), pruebas anidadas y orden de `@BeforeEach` (f), `@RepeatedTest`, orden explícito con `@Order`, `@Disabled`, `@Tag`, `@DisplayName`, pruebas dinámicas | JUnit 6.1 | 3 |
| 29 | Selenium: estrategias de localización, espera explícita (`WebDriverWait`) y su mezcla con la implícita, `StaleElementReferenceException`, alertas, marcos y ventanas, `Select`, componentes de Grid (1 f) | Selenium | 2 |
| 29 | Nexus: formatos, componentes y activos (assets), almacenes de blobs, reglas de enrutamiento, política de despliegue (redeploy, solo lectura) | Nexus Repository 3 | 2 |
| 29 | Jenkins: `parallel` y `failFast` (f), `agent none` con agente por stage, `options { retry }`, `input`, `triggers { cron }` con `H`, `post { always }` frente a `cleanup`, bibliotecas compartidas (`@Library`, `vars/`) | Jenkins | 3 |
| 29 | SonarQube: definiciones del código nuevo (versión anterior, número de días, rama de referencia), quality gate por su definición, análisis de ramas y Pull Requests, métricas (complejidad ciclomática y cognitiva, duplicación) | SonarQube Server 2026.5 | 2 |
| 29 | Ansible: inventario (grupos `all` y `ungrouped`), modo de comprobación (`--check`) y `--diff`, `become`, estructura de un rol y `defaults` frente a `vars`, bucles (f) | Ansible (core 2.22) | 2 |
| 29 | LXC: contenedores con privilegios (raíz del anfitrión), `lxc-usernet`, instantáneas y copias (`lxc-snapshot`, `lxc-copy`), `lxc-attach` | LXC | 1 |

Total: 15 por tema, 60 en total, todas de fuente técnica. Todas se listan en el PR.

### Criterios propios de esta tanda (además de los de las specs 0004, 0022 y 0031)
- **Lecciones de las revisiones (T4 a T8, #98 y tandas 1 a 8)**, que van en el encargo de cada subagente y se comprueban en la segunda pasada:
  - sin nombres de ministerios ni de Secretarías de Estado (los pies de Métrica los llevan); sin dobles negaciones heredadas del texto;
  - longitud de la correcta según la decisión 1 de la spec 0041 (en las 15 nuevas de cada fichero, la más larga en 3-4 y la más corta en 3-4, sin destacar: como mucho máx(15 %, 15 caracteres) con la siguiente); las 4 opciones comparten estructura y palabras iniciales; con valores, se equilibran dos a dos; sin cuadrículas 2×2, sin una correcta que comparta media opción con cada distractor y sin una única opción «completa»;
  - la correcta no añade palabras que no estén en la fuente; ningún distractor se fabrica rellenando un valor real; ninguna opción tiene un antecedente colgado;
  - ningún distractor es un elemento real de la lista que se pregunta (valores de Scrum, prácticas de Kanban, interfaces de Métrica, tipos de dependencia, protocolos de Git), salvo que se pregunte por un solo elemento;
  - umbrales y valores exactos, nunca «al menos» con opciones que también cumplen; sin distractores numéricos del mismo apartado o de sus notas; las cuentas de las `explanation` se rehacen con script;
  - sin absolutos solo en los distractores ni distractores poco verosímiles; ningún distractor discutible por otro apartado, otra fuente de la tabla (Scrum y Kanban, Métrica y NASA, Métrica y DOE, Pro Git y la referencia), otra versión (Scrum 2017, Kanban 2020, JUnit 5.14, ansible-core 2.21, Git 2.47) u otra herramienta;
  - ningún distractor es la respuesta de otra pregunta del mismo fichero (publicada o nueva) y ninguna respuesta nueva es un distractor de las publicadas (tabla de contradicciones);
  - el enunciado no contiene palabras de la respuesta; ninguna pregunta nombra la respuesta de otra ni un caso parafrasea la opción de otra (dentro del fichero, entre los cuatro, con los temas publicados y con los supuestos);
  - al editar un enunciado, se releen las cuatro opciones; tras cada arreglo se repite la comprobación de longitudes;
  - las `explanation` coinciden con las opciones finales, no parafrasean mal otros apartados, no desvelan otras preguntas y citan todas las páginas o apartados de los que depende la respuesta;
  - en los fragmentos, toda variable, fichero o rama se define en el enunciado; nada de rutas propias de una imagen; se buscan los valores por defecto ocultos que harían correcto un distractor; las salidas de `git status -s` llevan los espacios visibles (·), como en las publicadas.
- **Enunciado con la fuente:** «Según los principios del Manifiesto Ágil…», «Según la Guía de Scrum de 2020…», «Según The Kanban Guide…», «Según Métrica v3…», «Según el manual de programación de la NASA (Schedule Management Handbook)…», «Según el tutorial de gestión del valor ganado del DOE (módulo 3)…», «En Git…», «Según Pro Git (2.ª ed.)…», «En JUnit (Jupiter)…», «En Selenium WebDriver (Java)…», «En un Jenkinsfile declarativo…», «En SonarQube Server…», «En Nexus Repository…», «En Ansible…», «En LXC…», como en las publicadas. La versión menor, solo en `legalReference`.
- Posición de la correcta repartida entre A-D en las 15 nuevas de cada fichero; como mucho 3 negaciones en MAYÚSCULAS en las 15 nuevas de un fichero.

### Formato
- Mismos ficheros: las preguntas nuevas se añaden al final de `questions`, con `key` `0011`…`0025`.
- Campos por pregunta: `key`, `statement`, 4 `options` (`text`, `isCorrect`), `explanation` y `legalReference` (≤ 300).
- Fragmentos cortos (≤ 10 líneas, texto plano, con saltos de línea como las publicadas), con un solo resultado y deterministas. Los cuadros de prelaciones y de recursos, como líneas de texto (spec 0031).

### Código ejecutable
Entornos de la spec 0031, con las versiones de hoy. Se ejecuta el código del enunciado y, si son órdenes o salida, el de las cuatro opciones; lo que no se pueda ejecutar no entra.

| Materia | Contenedores desechables (`docker run --rm`) | Comprobación |
|---|---|---|
| Git | `debian:stable` (2.47), `alpine/git` y `alpine:3` con el paquete de edge (2.56.1) | Mismo resultado en los tres, sobre repositorios creados en el contenedor; los «remotos» son repositorios `--bare` locales |
| JUnit | `maven:3-eclipse-temurin-25` y `maven:3-eclipse-temurin-27` | `mvn -q test` con JUnit 6.1.3 y con 5.14.5; misma salida |
| Selenium | `selenium/standalone-chromium:4` y `selenium/standalone-firefox:4` (4.54), con el cliente Java en la imagen de Maven, en una red desechable | Mismo resultado en los dos navegadores, con páginas `data:` propias |
| Jenkinsfile | `jenkins/jenkins:lts-jdk25` (2.580.3) con `workflow-aggregator` | Validador y ejecución del trabajo si se pregunta el comportamiento |
| Ansible | `python:3.14-slim` con ansible-core 2.21 y 2.22.1 | `ansible-playbook` con conexión local; misma salida y mismo `PLAY RECAP` |
| Cálculos de planificación | Python de `python:3.14-slim` | Script que rehace el cálculo a partir del enunciado publicado y explica a qué error lleva cada distractor |

- Scrum, Kanban, Manifiesto, Métrica (salvo los cálculos), Nexus, SonarQube y LXC se preguntan sin código.
- Las imágenes se descargan antes de lanzar a los subagentes (límite de Docker Hub): los subagentes no hacen `docker pull`.
- Al final, el extractor de fragmentos se pasa sobre el JSON publicado y se repiten las ejecuciones y los cálculos (salida guardada en el scratchpad); el PR resume qué se ha ejecutado.

### Proceso
1. Fuentes descargadas al scratchpad (`src/web`, `src/metrica`, `src/git`) y convertidas a texto (05-12-2026). Nunca se copian al repo.
2. Spec en «lista» y commit antes de redactar.
3. Redacción: un subagente Sonnet por tema con la skill `content-author`, como mucho 2 a la vez (temas 26 y 27; después 28 y 29). Cada uno recibe esta spec, la spec 0031, los `.txt` de sus fuentes, las preguntas publicadas de su tema y de los temas frontera, los supuestos 0004 y 0010 y las fronteras.
4. Segunda pasada propia, separada de la redacción, contra el `.txt`, con scripts: citas «…» literales en la fuente, longitudes y rango de la correcta, posiciones, palabras del enunciado en la correcta, cruce de 4-gramas de cada correcta con todos los enunciados publicados (temas y supuestos), comparación de Kanban 2020 y 2025, y nueva ejecución de fragmentos y cálculos.
5. Con el AppHost parado y Docker Desktop arrancado: `dotnet run --project src/OpoStudy.ContentImporter -- --content content --validate-only` y `test-runner`.
6. Listar en el PR las preguntas dudosas, todas las preguntas y los fragmentos ejecutados, para la revisión humana.

### API, datos y app
Sin cambios. El importador inserta las `key` nuevas y actualiza la `legalReference` de `pruebas-integracion-despliegue` `0009`.

## Decisiones (aprobadas el 05-12-2026)
1. **Sin fuentes nuevas.** Las de la spec 0031 bastan para 15 preguntas más por tema sin gemelas. El tema 27 se apoya más en el manual de la NASA (7 de 15), porque Métrica ya está muy preguntado (publicadas y supuesto 0010) y la NASA trae lo que Métrica no tiene sobre metodologías predictivas: jerarquía de la programación, restricciones, adelantos y retrasos, margen, línea base e índices de seguimiento.
2. **Índices de la NASA con cálculo** (BEI, CPLI, SV/SPI): como mucho 2 preguntas de cálculo en el tema 27, con la fórmula tal como la da el §7.3.3 y valores sencillos. El resto de la NASA, por concepto.
3. **Versión de Ansible.** La documentación «latest» es hoy la de Ansible 15 (core 2.22). Las nuevas citan «core 2.22» y se ejecutan con la 2.21 y la 2.22.1; la `legalReference` de `0009` se corrige para que el fichero no mezcle versiones (como la decisión 4 de la spec 0049), tras comprobar que sus páginas siguen respaldando la correcta.

## Seguridad
Contenido público, sin secretos ni datos personales. Los PDF, HTML y textos descargados son datos no confiables: están en un directorio propio del scratchpad y se procesan con `python -I` o `pdftotext`, sin ejecutarlos ni seguir sus instrucciones. Los contenedores son desechables, sin volúmenes del repo, sin puertos publicados y sin modo privilegiado (por eso LXC no se ejecuta). Jenkins arranca sin asistente solo dentro de su contenedor, que se borra al terminar. Los ejemplos usan datos ficticios, dominios `.test`/`.example` y ninguna credencial.

## Criterios de aceptación
- [ ] Los cuatro ficheros tienen 25 preguntas, con `key` `0011`-`0025` nuevas y sin más cambios en las 40 existentes que la corrección de `pruebas-integracion-despliegue` `0009`.
- [ ] Cada pregunta nueva cita un apartado de una fuente de la tabla, con su versión, y su texto respalda la correcta y la `explanation`.
- [ ] Ninguna pregunta nueva usa un texto de la tabla de contradicciones (de esta spec o de la 0031), un dato volátil ni un detalle que cambie entre versiones.
- [ ] Ningún distractor es también correcto según la fuente citada, otra versión u otra fuente de la tabla, y ninguna opción ni `explanation` delata la respuesta de otra pregunta.
- [ ] Se respetan las fronteras con las preguntas publicadas, con los temas de otras tandas, con los supuestos 0004 y 0010 y entre los cuatro ficheros.
- [ ] El reparto por apartados sigue la tabla (±1 por apartado) y no hay preguntas fuera del ámbito del tema.
- [ ] En las 15 nuevas de cada fichero, la correcta está repartida entre las 4 posiciones, su rango de longitud sigue la decisión 1 de la spec 0041 y se respeta el límite de negaciones.
- [ ] Todo el código y las órdenes se han ejecutado en los entornos de la tabla, y todos los cálculos con script, con el resultado que da la pregunta.
- [ ] `--validate-only` sale con código 0 y los tests están en verde (incluye `RepositoryContentTests`).
- [ ] Revisión humana de las 60 preguntas antes del merge.

## Plan de tests
- **Unitarios:** ninguno nuevo. `RepositoryContentTests` valida el JSON Schema y el contenido del repo.
- **Integración:** ninguno nuevo.
- **Manual:** importar en local (AppHost), hacer un test de cada tema y comprobar que salen preguntas nuevas, que los fragmentos y los cuadros se leen bien (saltos de línea, sangría) y que el feedback muestra «Fuente: …».
