# 0039 — Más supuestos prácticos

- **Issue:** #98
- **Milestone:** v0.6.0
- **Estado:** implementada

> Solo contenido. Formato y reglas: specs 0016 y 0017 (supuestos de desarrollo) y 0038 (supuestos tipo test). Procedimiento: skill `content-author`, sección 5. Glosario: ADR 0001.

## Objetivo
Hay 7 supuestos y cubren 14 de los 24 temas del bloque II. Esta spec añade **6 supuestos** (2 por bloque, 3 de desarrollo y 3 tipo test) para cubrir 12 temas más, priorizando los que admiten un ejercicio práctico verificable: cálculo, código que se ejecuta o normativa aplicada a un caso.

## Cobertura actual (exam.json y practical-cases/*.json, 30-11-2026)
| Bloque | Tema del BOP | Supuestos |
|---|---|---|
| II-A | 1 Linux y nube | — |
| II-A | 2 SGBD, E-R, SQL | 0002, 0007 |
| II-A | 3 Redes, SARA y NEREA | — |
| II-A | 4 ENS | 0003 |
| II-A | 5 BPMN 2.0 | — |
| II-A | 6 Auditoría informática | — |
| II-A | 7 Protección de datos y propiedad intelectual | 0003 (solo datos) |
| II-A | 8 Protección jurídica del software | — |
| II-A | 9 Accesibilidad y usabilidad | — |
| II-A | 10 Normalización y conformidad | — |
| II-B | 11 Java | 0004 (solo JUnit) |
| II-B | 12 .NET | 0001 |
| II-B | 13 HTML, CSS y JavaScript | — |
| II-B | 14 PHP | — |
| II-B | 15 DNA, MVC y casos de uso | 0001 (MVC y capas) |
| II-B | 16 SOA, XML, WS-Security y SAML | — |
| II-B | 17 Servidores web, PHP y MySQL | — |
| II-B | 18 Ágiles, gestión de proyectos y Métrica | 0004 (Scrum) |
| II-B | 19 Gantt y PERT | — |
| II-B | 20 Control de versiones | 0004 |
| II-B | 21 JUnit, Selenium, Nexus, Jenkins, SonarQube, Ansible y LXC | 0004 (JUnit, Jenkins, SonarQube y Nexus) |
| II-C | 22 SIA, DIR3 | — |
| II-C | 23 Notificaciones y Notifica | 0005 |
| II-C | 24 PAG, Carpeta Ciudadana y sede | — |
| II-C | 25 Registro, SICRES, SIR | 0005 |
| II-C | 26 Documento y expediente electrónico, ENI | 0005 |
| II-C | 27 Firma electrónica, @firma, eIDAS | 0006 (solo validación con @firma) |
| II-C | 28 Cl@ve | — |
| II-C | 29 Ley 25/2013 y FACe | 0006 |
| II-C | 30 Facturae | 0006 |
| II-C | 31 Transparencia y protección de datos | — (datos: 0003, en II-A) |
| II-C | 32 PRL e igualdad | — |

## Alcance
**Incluye:** los 6 supuestos de la tabla siguiente, con sus fuentes descargadas y verificadas, y el código o los cálculos ejecutados.

**No incluye:**
- Cambios de código, esquema, API o app: el formato tipo test ya existe (0038).
- Cambios en los supuestos 0001-0007.
- Los temas que siguen sin supuesto tras esta spec: 3 (redes), 5 (BPMN), 6 (auditoría), 8 (software), 16 (SOA), 32 (PRL e igualdad), y Selenium, Ansible y LXC. Se proponen para una issue posterior. 3, 6, 8 y 32 dan más para preguntas que para un supuesto. 5 y 16, por su parte, necesitarían diagramas o validación de XML que hoy no se ejecutan en el flujo.

## Diseño

### Supuestos nuevos
Las `key` van en el orden de los bloques. Los slugs pueden variar.

| Key / fichero | Bloque | Temas | Formato | Contenido |
|---|---|---|---|---|
| `0008-administracion-servidor-linux` | II-A | 1 | Tipo test, 12 preguntas, 30 min | Un servidor Linux de la Diputación: el enunciado da el árbol de ficheros, los usuarios y los grupos, y cada pregunta pide la salida o el efecto de una orden: `ls -l` y permisos (simbólicos y octales, setgid en directorios), `chown`/`chgrp`, enlaces duros y simbólicos (contador de enlaces), redirecciones (`2>&1` y su orden, `>>`), tuberías con `sort`, `uniq -c`, `cut`, `grep -v`/`-c`, `find` con `-type`, `-name` y `-perm`, códigos de salida con `&&` y `\|\|`, y una línea de `crontab`. |
| `0009-accesibilidad-portal-municipal` | II-A | 9, 10 | Desarrollo, 3 apartados, 75 min | El portal y la sede de un ayuntamiento de la provincia: 1) obligaciones del RD 1112/2018 (ámbito, requisitos y presunción de conformidad, declaración de accesibilidad, comunicaciones y quejas, unidad responsable y revisiones); 2) revisión de un formulario HTML con 5 incumplimientos de las WCAG 2.2 (criterio y nivel de cada uno) y el HTML corregido; 3) normalización: la norma armonizada EN 301 549, su relación con las WCAG y la presunción de conformidad. |
| `0010-planificacion-proyecto-pert` | II-B | 19 (y 18) | Tipo test, 10 preguntas, 30 min | La migración de una aplicación municipal: cuadro de prelaciones de unas 9 actividades con estimaciones optimista, más probable y pesimista. Preguntas: duración esperada del proyecto, camino crítico, holgura total y libre de actividades concretas, efecto de un retraso, una relación comienzo-comienzo con desfase, un encadenamiento orgánico en el Gantt (un mismo técnico en dos actividades) e hitos. |
| `0011-cita-previa-php-mysql` | II-B | 13, 14, 17 | Desarrollo, 3 apartados, 80 min | Cita previa web de un ayuntamiento: 1) formulario HTML con validación nativa y envío con `fetch` (JavaScript); 2) script PHP con PDO, sentencias preparadas, transacción y restricción `UNIQUE` que impide reservar dos veces el mismo hueco, escape de salida y respuesta JSON con el código HTTP adecuado; 3) configuración del servidor web (host virtual, redirección a HTTPS y PHP-FPM con Apache `mod_proxy_fcgi` o nginx). |
| `0012-solicitud-acceso-informacion-publica` | II-C | 31 | Tipo test, 12 preguntas, 30 min | Un vecino pide información a un ayuntamiento de la provincia, con fechas concretas y un calendario de días inhábiles dado. Preguntas: régimen y plazo aplicables a una entidad local, cálculo de la fecha límite, ampliación, remisión al órgano competente, terceros afectados, causas de inadmisión, datos especialmente protegidos y meramente identificativos, acceso parcial, silencio, plazo de la reclamación ante el Consejo de Transparencia y Protección de Datos de Andalucía y formalización del acceso. |
| `0013-tramite-sede-identificacion-firma` | II-C | 22, 24, 27, 28 | Desarrollo, 3 apartados, 75 min | Un ayuntamiento pone en su sede un trámite nuevo y un certificado que se emite de forma automatizada: 1) identificación y firma de los interesados (Ley 39/2015, arts. 9-11; Cl@ve y niveles de seguridad); 2) actuación administrativa automatizada y sello de órgano o CSV (Ley 40/2015, arts. 41-42; RD 203/2021); 3) alta del procedimiento en SIA, unidad tramitadora en DIR3 y contenido de la sede (RD 203/2021, ENI y manuales del PAe). |

Después de esta spec quedan 13 supuestos: II-A, 5; II-B, 4; II-C, 4. De ellos, 4 son tipo test.

### Reglas comunes
- **Desarrollo:** de 2 a 4 apartados (aquí, 3) y criterios observables que no se solapan, con puntos enteros que suman **25**. La respuesta modelo cubre los criterios en orden y cita el artículo, y tiene entre 60 y 90 minutos (0017 y `content-author` 5.2-5.4).
- **Tipo test:** entre 5 y 40 preguntas con keys `<case>/NN` (`01`, `02`…) en orden creciente, 4 opciones, una correcta y la posición de la correcta repartida. Cada respuesta es verificable: sale de ejecutar el fragmento o del cálculo, o se cita literalmente. `legalReference` en cada pregunta (0038).
- Datos ficticios pero verosímiles (Villasierra, la Diputación), sin datos personales reales. El enunciado define todas las variables, ficheros y tablas que usan las preguntas.
- Lecciones de `content-batch-lessons`:
  - La correcta no es ni la más larga ni la más corta, y todas las opciones tienen la misma estructura.
  - Ningún distractor es correcto según otro apartado o artículo.
  - Los plazos se preguntan por su valor exacto.
  - El enunciado no contiene palabras de la respuesta.
  - Cada aritmética se recalcula.

### Fuentes (se descargan al scratchpad; versiones comprobadas al empezar a redactar)
| Supuesto | Fuente | Versión | Formato de cita |
|---|---|---|---|
| 0008 | GNU Coreutils, Findutils y Grep (manuales); Linux man-pages (`crontab(5)`, `bash(1)` para redirecciones) | Las de los contenedores `debian:13-slim` y `ubuntu:24.04`; se cita la del manual en línea vigente | `GNU coreutils 9.x, «ls invocation»`; `Bash Reference Manual 5.x, §3.6` |
| 0009 | RD 1112/2018 (`BOE-A-2018-12699`) | Consolidado actualizado el 26-01-2026 | `RD 1112/2018, art. 15.2` |
| 0009 | WCAG 2.2 (W3C Recommendation) | 12-12-2024 | `WCAG 2.2, criterio 3.3.2` |
| 0009 | ETSI EN 301 549 y la Decisión de Ejecución (UE) que la referencia como armonizada | Se comprueba la vigente: V3.2.1 o una V4 si ya está publicada y referenciada | `EN 301 549 V3.2.1, cláusula 9` |
| 0010 | Métrica v3 («PERT», «Diagrama de Gantt»), NASA Schedule Management Handbook (SP-2010-3403 Rev. 1, §5.5.8-5.5.11) y DOE, Earned Value Management Tutorial, módulo 3 | Las mismas que la spec 0031 | Las de la spec 0031 |
| 0011 | HTML Living Standard (WHATWG), ECMA-262 y Fetch Standard | La del día | `HTML Living Standard, §4.10.5.3` |
| 0011 | Manual de PHP (PDO, `htmlspecialchars`, `http_response_code`, `json_encode`) | PHP 8.4 y 8.5; se pregunta lo que es igual en las dos | `Manual de PHP, «PDO::beginTransaction»` |
| 0011 | MySQL Reference Manual (InnoDB, `UNIQUE` y errores de clave duplicada) | 8.4 LTS y 9.x; igual en las dos | `MySQL 8.4, «Unique Indexes»` |
| 0011 | Apache HTTP Server 2.4 (`mod_proxy_fcgi`, `VirtualHost`, `Redirect`) o nginx | 2.4 / la estable | Las de la spec 0030 |
| 0012 | Ley 19/2013 (`BOE-A-2013-12887`) | Consolidado actualizado el 02-01-2026 | `Ley 19/2013, art. 19.3` |
| 0012 | Ley 1/2014 de Andalucía (`BOE-A-2014-7534`) | Consolidado actualizado el 23-03-2026 | `Ley 1/2014 de Andalucía, art. 33.1` |
| 0012 | Ley 39/2015 (`BOE-A-2015-10565`), cómputo de plazos (art. 30) | Consolidado actualizado el 19-11-2026 | `Ley 39/2015, art. 30.4` |
| 0013 | Ley 39/2015, Ley 40/2015 (`BOE-A-2015-10566`, actualizado el 30-11-2026) y RD 203/2021 (`BOE-A-2021-5032`, actualizado el 05-11-2026) | Consolidados | `Ley 40/2015, art. 42.b)` |
| 0013 | Ley 6/2020 (`BOE-A-2020-14046`) y eIDAS (DOUE, con el 2024/1183 y sus correcciones, como en la spec 0027) | Consolidado del 20-12-2025; eIDAS, como en la 0027 | Las de la spec 0027 |
| 0013 | Orden PRE/1838/2014 (`BOE-A-2014-10264`) y Resolución de 14-12-2015 (`BOE-A-2015-14215`) | Sin modificaciones | Las de la spec 0027 |
| 0013 | RD 4/2010 (ENI) y manuales del PAe de SIA y DIR3 | Los mismos que en la spec 0027, o una versión más nueva si la hay | Las de la spec 0027 |

Si una descarga se bloquea, no se elude: se avisa y se reduce el alcance de esa parte.

### Fronteras con las preguntas de temas publicadas (no se crean gemelas)
Ningún supuesto pregunta, como dato suelto y con el mismo ángulo, lo que ya pregunta un tema. Lo aplica a los datos del caso o no lo pregunta.

| Tema publicado | Ya preguntado | Regla en el supuesto |
|---|---|---|
| `linux-cloud` | `/dev` (hier), grupos en `/etc/group`, umask 027, chmod 1777 (sticky), SIGKILL/SIGSTOP, NIST (5) | 0008 no pregunta umask, sticky, señales, `/etc/group` ni la nube. Los permisos se preguntan con setgid, modos simbólicos y `ls -l` |
| `accesibilidad-usabilidad` | RD 1112/2018: arts. 3.4.e), 4 (robustez), 15.1 (actualización anual) y 17.3; WCAG 1.4.3, 1.4.10 y conformidad AA; diseño universal | Los incumplimientos de 0009 no usan los criterios 1.4.3 ni 1.4.10, y ningún criterio de la rúbrica es la periodicidad de la declaración ni los tipos de revisión |
| `normalizacion` | Ley 21/1992, RD 2200/1995, Reglamento 1025/2012 (art. 13.1, anexo I), 765/2008 y 2019/881 | 0009 se limita a la EN 301 549 y a su presunción de conformidad en el RD 1112/2018 |
| `gantt-pert` | Suceso, casillas del grafo, fórmula de tres valores (11 días), duración CPM (16), holgura (5 y 1), relación SS, encadenamiento orgánico, patrón de límites y WBS | 0010 no pregunta definiciones ni la fórmula sola: las duraciones esperadas entran en cálculos de la red. La varianza y la probabilidad quedan fuera mientras no haya una fuente oficial que las dé (decisión 4 de la 0031) |
| `php`, `html-css-javascript`, `servidores-web` | `password_hash`, sesiones, `match`, sentencias preparadas, transacciones y commit implícito de MySQL, `REPLACE`, host virtual por nombre, `mod_proxy_fcgi`, `location` de nginx, RFC 9110/9111 | 0011 es de desarrollo: los criterios piden escribir y justificar código, no definir. Nada de `password_hash` ni de `REPLACE` |
| `transparencia-proteccion-datos` | Ley 19/2013, arts. 17.3, 19.2, 20.1 (un mes) y 24.1 (carácter potestativo); Ley 1/2014, arts. 21, 32 (20 días hábiles, Junta) y 47.1; RGPD 6.1.e) y 37.1.a); LOPDGDD 77.2 | 0012 no pregunta el carácter de la reclamación ni la subsanación del art. 19.2. El plazo se pregunta aplicado a una fecha y a una entidad local (ver contradicciones) |
| `pag-carpeta-sede`, `firma-electronica`, `clave`, `sia-dir3` | Ver las preguntas publicadas de cada tema | Los criterios de 0013 aplican la norma al trámite. No piden el dato literal de una de esas preguntas (p. ej. RD 203/2021, art. 10.2 o DA 3.ª) |
| Supuestos 0003, 0005 y 0006 | RGPD (base de licitud, derechos), registro y SIR, notificaciones, validación con @firma | 0012 y 0013 no repiten esas rúbricas |

La issue #97 (segunda ronda de preguntas por tema) también es de este milestone. Cuando se haga, comprobará estas fronteras en sentido inverso.

### Contradicciones y textos que quedan fuera
| Texto | Decisión |
|---|---|
| Ley 1/2014 de Andalucía, art. 32: 20 días hábiles «en el ámbito de la Administración de la Junta de Andalucía y sus entidades instrumentales», frente a la Ley 19/2013, art. 20.1: un mes | Un ayuntamiento aplica el mes de la Ley 19/2013. Es el centro de una pregunta de 0012, con el art. 32 citado como distractor razonado |
| Cl@ve: las normas de 2014-2015 citan «Cl@ve ocasional (PIN)», y el portal actual no la ofrece | Como en la 0027: no se pregunta qué modalidades hay hoy |
| EN 301 549 V3.2.1 remite a WCAG 2.1, y el RD 1112/2018 se apoya en ella; el tema usa WCAG 2.2 | En 0009, los incumplimientos son de criterios que están igual en 2.1 y 2.2. La rúbrica no exige WCAG 2.2 como norma armonizada |
| `awk` (mawk en Debian frente a gawk), opciones GNU recientes y salida de `ls` según la configuración regional | 0008 no usa `awk`, fija `LC_ALL=C` y solo pregunta lo que da lo mismo en los dos contenedores |
| Valores por defecto de PHP (`display_errors`, modo de errores de PDO antes de la 8.0) y de MySQL (`sql_mode`) | 0011 los fija explícitamente en el código |

### Verificación (obligatoria y separada de la redacción)
- **Ejecutar todo el código publicado**, extraído del JSON con un script, y guardar la salida en el scratchpad:
  - **0008:** las órdenes, en `debian:13-slim` y `ubuntu:24.04`, con `LC_ALL=C` y la misma salida en los dos.
  - **0010:** el CPM, con un script de Python que calcule los tiempos, las holguras y el camino crítico.
  - **0011:**
    - El SQL, en `mysql:8.4` y `mysql:9`.
    - El PHP, en `php:8.4-cli` y `php:8.5-cli` (con `pdo_mysql`): servidor integrado contra el MySQL y peticiones con curl. Se prueban la reserva correcta, el hueco repetido y una entrada inválida.
    - El HTML, con el Nu Html Checker (`ghcr.io/validator/validator`).
    - La configuración del servidor, con `httpd -t` o `nginx -t` en su imagen oficial.
  - **0012:** las fechas, con un script de cómputo.
  - **SQL de PostgreSQL** (si algún supuesto lo lleva), en `postgres:17-alpine` y `postgres:19`.
- **Imágenes:** se descargan todas antes de lanzar a los subagentes, por el límite de Docker Hub. No se usan espejos.
- **Segunda pasada propia contra la fuente:** cada cita existe y dice eso en la versión vigente. Ningún distractor es correcto. Los criterios cubren la respuesta modelo y suman 25.
- Lo que no se pueda ejecutar (JavaScript en el navegador, por ejemplo) se revisa a mano y se lista en el PR.

## Seguridad
Sin código ni datos nuevos. Las fuentes descargadas son datos no confiables: van al scratchpad, nunca al repo. Los contenedores son temporales y no reciben secretos.

## Criterios de aceptación
- [x] Hay 6 supuestos nuevos (`0008`-`0013`), con el `section` exacto de su bloque: 2 en II-A, 2 en II-B y 2 en II-C.
- [x] Los de desarrollo (0009, 0011 y 0013) tienen 3 apartados y suman 25 puntos. Cada criterio es observable y lo cubre la respuesta modelo.
- [x] Los tipo test (0008, 0010 y 0012) tienen keys `<case>/NN` en orden y respuestas verificadas por ejecución, por cálculo o con una cita literal.
- [x] Todo el código y todos los cálculos publicados se han ejecutado, con la salida guardada. El PR lista lo que no se ha ejecutado y las dudas.
- [x] Ninguna pregunta ni ningún criterio es gemelo de una pregunta de tema publicada (tabla de fronteras).
- [x] `--validate-only` sale con código 0 y `test-runner` pasa (`RepositoryContentTests`).

## Plan de tests
- **Automáticos:** `dotnet run --project src/OpoStudy.ContentImporter -- --content content --validate-only` y `test-runner` (incluye el JSON Schema y los 25 puntos).
- **Verificación de contenido:** la de la sección «Verificación».
- **Manual:** revisión humana de los 6 supuestos en el PR. Opcional: arrancar el AppHost y hacer en la app un supuesto tipo test.

## Decisiones de implementación
- **Imágenes ejecutadas** (las vigentes el 30-11-2026, que cambian algunas de las previstas):
  - `debian:stable-slim` (Debian 13.8, coreutils 9.7) y `ubuntu:24.04` (coreutils 9.4).
  - PHP 8.5.13 y 8.6.0 (8.6 es la estable), con `pdo_mysql`.
  - `mysql:8.4` (8.4.13 LTS) y `mysql:9.7` (9.7.4).
  - `httpd:2.4` y el Nu Html Checker.
  - Ningún supuesto lleva SQL de PostgreSQL.
- **0008:** gnu.org no respondió para los manuales de Findutils y Bash, y no se ha eludido. Se citan `bash(1)` y `find(1)` de Debian trixie, y los manuales de GNU coreutils 9.12 y Grep 3.12. La pregunta del crontab no se ejecuta: es cita literal de `crontab(5)`.
- **0009:**
  - **Art. 12.3 del RD 1112/2018 fuera de la rúbrica.** Su plazo de veinte días hábiles carece de carácter básico (STC 100/2019), igual que los arts. 12.1, 12.4, 12.6, 13.2-13.6, 15.3, 16.2 y 17.4. Ninguno se cita como obligación del Ayuntamiento, y su criterio pasa al art. 5.2.
  - **Apartado 3 anclado a la V3.2.1.** La EN 301 549 V4.1.1 (09-2026, WCAG 2.2) aún no está citada en el DOUE, y hay fuentes que anuncian su cita para diciembre de 2026. Por eso el apartado pregunta por la V3.2.1 y la Decisión de Ejecución (UE) 2021/1339 como hechos fechados, que no caducan.
  - EUR-Lex devolvió un reto anti-bot y no se ha eludido: el texto de la Decisión sale de publications.europa.eu.
- **0010:** la versión vigente del manual de la NASA es la **Rev. 2 (15-03-2024)**, no la Rev. 1 que citaba la spec 0031. Los apartados 5.5.8.1, 5.5.8.2, 5.5.10 y 5.5.11 conservan la numeración, y las definiciones de holgura total, holgura libre y relación comienzo-comienzo son iguales. El supuesto cita la Rev. 2; las preguntas publicadas de `gantt-pert` siguen citando la Rev. 1.
- **0011:** el DNI se valida con `\z` y no con `$`, que acepta un salto de línea final, y un último `catch (Throwable)` responde 500 en JSON (cambios de la revisión del PR). La respuesta modelo usa Apache, y el criterio admite nginx (`fastcgi_pass`), que no se ha ejecutado. El JavaScript se ha revisado a mano frente a la Fetch Standard y el DOM Standard, sin ejecutarlo. No hay criterio de `htmlspecialchars`, porque la salida es JSON.
- **0012:**
  - **Plazos de alegación en días hábiles.** Los «quince días» del art. 19.3 de la Ley 19/2013 se cuentan hábiles (Ley 39/2015, art. 30.2).
  - **Cómputo del mes.** El mes del art. 20.1 se cuenta de fecha a fecha desde la recepción por el órgano competente (art. 30.4), y si el último día es inhábil pasa al siguiente hábil (art. 30.5).
- **0013:**
  - **Comunicación, no autorización.** Se cita la comunicación previa con declaración responsable de la Ley 39/2015 (arts. 9.2.c y 10.2.c), no la autorización previa que aún recogen los arts. 28-29 del RD 203/2021.
  - **Entidades locales.** Tras la revisión del PR se retira el criterio de la DA 8.ª del RD 128/2018 (al que remite el art. 13.3 del RD 203/2021), porque su aplicación a la actuación automatizada era discutible. Lo sustituye el de las garantías del CSV (RD 203/2021, art. 21.2).
  - **Sin la Ley 6/2020 ni el nombre del órgano.** La Ley 6/2020 no se usa, y no se nombra el órgano ministerial.
