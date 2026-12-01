# 0040 — Contenido, 2.ª ronda, tanda 1: Constitución y Ley 39/2015 (temas 1 a 4)

- **Issue:** #97
- **Milestone:** v0.6.0
- **Estado:** implementada

> Primera tanda de la segunda ronda de preguntas (objetivo: unas 25 por tema). Solo contenido: sin cambios de código, de esquema ni de modelo.
> Reglas canónicas: formato en la spec 0003, criterios de calidad y proceso en la spec 0004, fuentes técnicas en la spec 0022. Modelo: spec 0023 (tanda 1 de la v0.4.0). Procedimiento: skill `content-author`.

## Objetivo
Llevar a 25 preguntas los cuatro temas de la Constitución y la Ley 39/2015 (50 preguntas nuevas), redactadas y verificadas contra el texto consolidado del BOE, y corregir dos asuntos pendientes de tandas anteriores. Se empieza por el Bloque I porque es el que más se repite en los simulacros: el primer ejercicio saca 55 preguntas de un banco de 90, y el segundo, 75 de 320.

## Plan de la segunda ronda (todas las tandas)
### Recuento actual (`topics/*.json`, 01-12-2026)
410 preguntas en 40 temas: `constitucion` tiene 20 y los otros 39 temas, 10 cada uno. Para llegar a 25 en todos faltan **590**: 5 de la Constitución y 15 en cada uno de los otros 39 temas.

| Bloque | Temas | Hoy | Objetivo | Faltan | Preguntas por simulacro |
|---|---|---|---|---|---|
| I. Materias comunes | 1-8 | 90 | 200 | 110 | 55 (primer ejercicio) |
| II-A | 9-18 | 100 | 250 | 150 | 75 entre II-A, II-B y II-C (segundo ejercicio) |
| II-B | 19-29 | 110 | 275 | 165 | |
| II-C | 30-40 | 110 | 275 | 165 | |
| **Total** | 40 | **410** | **1000** | **590** | |

### Reparto en tandas
590 preguntas no caben en un PR revisable: las tandas de la v0.4.0 tenían 40-50 y cada una necesitó una o dos rondas de revisión. Se proponen **10 tandas de 50-60 preguntas** (4 temas × 15, salvo la primera), agrupadas por fuentes compartidas para reutilizar las descargas y vigilar las fronteras dentro del mismo PR.

| Tanda | Temas (nº en `exam.json`) | Nuevas | Fuentes principales |
|---|---|---|---|
| **1 (esta spec)** | 1 `constitucion` (+5), 2 `lpac-interesados-actividad`, 3 `lpac-acto-administrativo`, 4 `lpac-fases-procedimiento` | 50 | CE, Ley 39/2015 |
| 2 | 5 `regimen-local`, 6 `personal-entidades-locales`, 7 `presupuesto-local`, 8 `contratos-sector-publico` | 60 | Ley 7/1985, TREBEP, TRLRHL, RD 500/1990, RD 424/2017, LCSP |
| 3 | 31 `notificaciones-notifica`, 32 `pag-carpeta-sede`, 33 `registro-electronico`, 34 `expediente-electronico` | 60 | Leyes 39 y 40/2015, RD 203/2021, NTI, PAe |
| 4 | 30 `sia-dir3`, 35 `firma-electronica`, 36 `clave`, 37 `factura-electronica` | 60 | ENI, eIDAS, Ley 6/2020, Cl@ve, Ley 25/2013, PAe |
| 5 | 15 `proteccion-datos`, 38 `facturae`, 39 `transparencia-proteccion-datos`, 40 `prevencion-igualdad` | 60 | RGPD, LOPDGDD, Facturae, Ley 19/2013, Ley 1/2014 de Andalucía, LPRL, LO 3/2007, Ley 12/2007 de Andalucía |
| 6 | 11 `redes-sara-nerea`, 12 `ens`, 14 `auditoria-informatica`, 16 `proteccion-software` | 60 | ENS, ENI, NTI, TRLPI |
| 7 | 9 `linux-cloud`, 10 `bases-de-datos-sql`, 13 `bpmn`, 24 `soa-servicios-web` | 60 | man-pages, coreutils, NIST, PostgreSQL, BPMN, SOAP/WSDL |
| 8 | 17 `accesibilidad-usabilidad`, 18 `normalizacion`, 21 `html-css-javascript`, 25 `servidores-web` | 60 | RD 1112/2018, WCAG 2.2, EN 301 549, Reglamento 1025/2012, WHATWG, ECMA-262, RFC 9110, Apache, nginx |
| 9 | 19 `java`, 20 `dotnet`, 22 `php`, 23 `arquitectura-mvc` | 60 | JLS, Microsoft Learn, Manual de PHP, UML, Métrica v3 |
| 10 | 26 `metodologias-agiles`, 27 `gantt-pert`, 28 `control-versiones`, 29 `pruebas-integracion-despliegue` | 60 | Scrum, Kanban, Métrica v3, NASA, Pro Git, JUnit, Jenkins… |
| | | **590** | |

- **Orden:** Bloque I primero (tandas 1 y 2). Después el II-C, que comparte normas con el Bloque I y es el núcleo de la administración electrónica de la Diputación; luego el II-A y el II-B. No hay datos de exámenes anteriores que permitan ordenar los temas del Bloque II por frecuencia.
- **Sub-issues:** se propone dividir la #97. La #97 queda como issue madre (se cierra con la última tanda); esta tanda 1 se hace en su rama (`feature/97-segunda-ronda-preguntas`) y su PR dice «Parte de #97», sin cerrarla. Las tandas 2 a 10 se abren con `new-issue` como sub-issues de la #97, cada una con su spec al empezarla. **Todas las tandas van en el milestone v0.6.0** («Decisiones tomadas al aprobar», punto 1).
- Cada tanda revisa al empezar las fronteras con lo publicado hasta entonces (incluidas las tandas anteriores de esta ronda) y las correcciones pendientes que le toquen.

## Alcance de la tanda 1
**Incluye:**
- `topics/constitucion.json`: 5 preguntas nuevas (`0021`-`0025`).
- `topics/lpac-interesados-actividad.json`, `topics/lpac-acto-administrativo.json` y `topics/lpac-fases-procedimiento.json`: 15 preguntas nuevas cada uno (`0011`-`0025`).
- **Corrección 1, `gantt-pert`:** en las preguntas `0004`, `0005`, `0006` y `0007`, `legalReference` pasa de `NASA Schedule Management Handbook (SP-2010-3403 Rev. 1)` a `(SP-2010-3403 Rev. 2)`. La vigente es la Rev. 2 (efectiva el 15-03-2024; PDF `schedule-management-handbook-20240315-update.pdf` de nasa.gov, enlazado desde la página de manuales de EVM). Comprobado el 01-12-2026 con las dos revisiones descargadas: §5.5.8.1 («Assign Activity Dependencies», definición de comienzo-comienzo), §5.5.10 («Identify the Critical Path(s)», holgura total y libre) y §5.5.11 («Establish and Allocate Margin», «Free Float (Free Slack)» y «Total Float (Total Slack)») conservan número, título y texto de las definiciones. La Rev. 2 añade en §5.5.10 una viñeta «Critical Path» que no contradice las explicaciones. Las `key`, enunciados, opciones y `explanation` no cambian; la segunda pasada confirma que las `explanation` siguen respaldadas por la Rev. 2.
- **Corrección 2, EN 301 549 V4.1.1:** comprobación sin cambios en el contenido. Ver «Decisiones», punto 4.

**No incluye:**
- Preguntas de otros temas (tandas 2 a 10).
- Revisión de oficio y recursos (Título V, también la declaración de lesividad del art. 107) e iniciativa legislativa y potestad reglamentaria (Título VI) de la Ley 39/2015.
- La Ley 40/2015: no está en el enunciado de los temas 2 a 4.
- Cambios en `exam.json`, en el JSON Schema, en el importador o en la app.

## Diseño
### Ámbito (enunciado del BOP, `title` en `exam.json`)
- **Tema 1.** La Constitución española de 1978: principios generales. Características y estructura. Reforma de la Constitución.
- **Tema 2.** Procedimiento Administrativo Común (I): derechos del ciudadano, el interesado (concepto y capacidad de obrar), identificación y firma, y normas generales de actuación de las Administraciones Públicas. Según la spec 0004: Ley 39/2015, arts. 3-12 y 13-33 (Título II, capítulos I y II, con términos y plazos).
- **Tema 3.** Procedimiento Administrativo Común (II): el acto administrativo. Concepto, elementos y clases. Requisitos: motivación y forma. Eficacia. Notificación y publicación. Según la spec 0004: arts. 34-46; esta spec añade los arts. 47-52, nulidad y anulabilidad (decisión 2).
- **Tema 4.** Procedimiento Administrativo Común (III): fases del procedimiento (iniciación, ordenación, instrucción y finalización). La ejecución. Según la spec 0004: arts. 53-105.

### Fuentes (BOE, legislación consolidada; descargadas el 01-12-2026 al scratchpad)
| Norma | Identificador | Versión descargada | Abreviatura en `legalReference` |
|---|---|---|---|
| Constitución Española | `BOE-A-1978-31229` | Actualización del BOE de 04-11-2026. Última reforma: art. 69.3, Reforma de 19-05-2026 (`BOE-A-2026-10881`), vigente desde 20-05-2026 | `CE, art. 167.2` |
| Ley 39/2015, del Procedimiento Administrativo Común | `BOE-A-2015-10565` | Actualización del BOE de 19-11-2026. Última modificación de un artículo: art. 77.3 bis (Ley 15/2022), vigente desde 14-07-2022; DA 4.ª, desde 07-11-2024 | `Ley 39/2015, art. 68.4` |
| NASA Schedule Management Handbook (solo corrección 1) | NASA/SP-2010-3403, Rev. 2 | Efectiva el 15-03-2024 (comparada con la Rev. 1, de 30-01-2020) | `NASA Schedule Management Handbook (SP-2010-3403 Rev. 2), §5.5.11` |

Ninguna fuente nueva para la skill: los dos identificadores ya están en su sección 1.4.

### Notas del BOE sobre sentencias del TC y carácter básico
Revisadas en el `.txt` de las dos normas (notas «Sentencia», «nulo», «inconstitucional», «carácter básico», «interpretado»):

| Precepto | Nota del BOE | Consecuencia |
|---|---|---|
| Ley 39/2015, art. 6.4, párrafo segundo | Inconstitucional y nulo (STC 55/2018) | No se pregunta. Del art. 6 solo los apartados 1-3, 4 (párrafo primero), 5 y 6 |
| Ley 39/2015, arts. 129, 130, 132 y 133 | Contrarios al orden constitucional de competencias, en parte nulos (STC 55/2018) | Fuera del ámbito (Título VI). No se citan ni como distractor |
| Ley 39/2015, DA 2.ª, párrafo segundo | No inconstitucional interpretado según el FJ 11 f) (STC 55/2018) | Fuera del ámbito |
| Ley 39/2015, DF 1.ª.2 | Inconstitucional y nulo (STC 55/2018) | Fuera del ámbito |
| Ley 39/2015, DF 1.ª.3 | Arts. 92 (párrafo primero), 111, 114.2 y DT 2.ª, solo para la AGE | No se pregunta el art. 92, párrafo primero (órgano que resuelve la responsabilidad patrimonial en la AGE). Los arts. 111 y 114.2 están fuera del ámbito |
| CE | Sin notas de sentencias. Reformas: arts. 13.2 (1992), 135 (2011), 49 (2024) y 69.3 (2026) | Ver contradicciones |

La Ley 39/2015 no tiene preceptos marcados «carece de carácter básico»: su DF 1.ª.1 la dicta entera al amparo del art. 149.1.18.ª CE, salvo lo que excluye la DF 1.ª.3.

### Decisiones que se aprueban con esta spec
1. **Bloque I primero** y tandas de 4 temas, como en el plan de arriba.
2. **Nulidad y anulabilidad entran en el tema 3** (arts. 47-52, Título III, capítulo III), con 2 preguntas. El enunciado no las nombra, pero son el reverso de los requisitos y la eficacia del acto (decisión del 01-12-2026). La revisión de oficio (arts. 106-111) sigue fuera.
3. **Ley 39/2015 en los temas del II-C.** Los arts. 9-12, 14, 16, 26-28, 31 y 40-46 están también en el ámbito de los temas 31 a 36. Reparto para esta ronda:
   - el tema 2 se queda con las reglas de los arts. 3-15, 17-25, 27-30, 32 y 33;
   - el tema 3, con los arts. 34-46;
   - en las tandas 3 y 4, los temas 31 a 36 solo preguntan de la Ley 39/2015 los arts. 16, 26 y 31 (registro y documento electrónico) y las preguntas que ya tienen (9.4, 10.5, 41.3, 41.7 y 42.1); lo demás lo preguntan desde el RD 203/2021, la Ley 40/2015, las NTI o el PAe.
4. **EN 301 549 V4.1.1: no está citada en el DOUE a 01-12-2026.** Comprobado en el punto SPARQL de la Oficina de Publicaciones: la Decisión de Ejecución (UE) 2018/2048 solo tiene una modificación, la 2021/1339 (V3.2.1), y no hay ninguna decisión de ejecución de 2026 sobre accesibilidad. Según fuentes secundarias, ETSI publicó la V4.1.1 el 02-09-2026 y la cita está prevista para el 16-12-2026; no hay confirmación oficial. Efecto:
   - `accesibilidad-usabilidad` y `normalizacion`: ninguna de sus 20 preguntas menciona la EN 301 549, la norma armonizada ni la presunción de conformidad (citan WCAG 2.2, RD 1112/2018 y el Reglamento 1025/2012). No cambian.
   - Supuesto 0009, apartado 3: anclado a la V3.2.1 y a la Decisión 2021/1339 como hechos fechados (spec 0039), sigue siendo correcto aunque se cite la V4.1.1.
   - Se repite la comprobación al empezar la tanda 8 (temas 17 y 18). Si para entonces está citada, sus preguntas pueden usarla con la fecha de la decisión; si no, se pregunta por la V3.2.1 como hecho fechado.

### Contradicciones y textos que quedan fuera
| Texto | Motivo |
|---|---|
| CE: número de reformas o «última reforma» | Cambió el 19-05-2026 (art. 69.3: Ibiza y Formentera) y puede volver a cambiar. No se pregunta. Si una `explanation` cita una reforma, va con su fecha |
| CE, art. 69.3 | Su eficacia está pospuesta a las primeras elecciones al Senado (DT única de la Reforma). Además está fuera del ámbito (Título III) |
| CE, «características» (rígida, extensa, de consenso…) | Son doctrina, no texto. Solo se pregunta lo que dice el articulado: títulos, capítulos, procedimientos |
| CE: preguntas de estructura que repiten la mecánica de `0001`-`0003` (cuántos artículos, disposiciones, capítulos) | Gemelas. La de estructura nueva pregunta qué título regula una materia |
| Ley 39/2015, art. 6.4 (párrafo segundo), arts. 129-133, DF 1.ª.2 | Nulos o contrarios a la distribución de competencias (tabla anterior) |
| Ley 39/2015, art. 92 (párrafo primero) | Solo para la AGE (DF 1.ª.3) |
| Ley 39/2015, art. 24.1: regla general del silencio positivo | El supuesto 0012 la explica (silencio negativo de la Ley 19/2013). El art. 24 se pregunta por sus efectos (24.2-24.4) o por una excepción concreta, sin acceso a la información pública |
| Ley 39/2015, art. 30.2-30.5 (cómputo de días y meses) | Es el objeto de dos preguntas del supuesto 0012. Del art. 30, solo 30.1 (horas), 30.6 y 30.7 |
| Ley 39/2015, arts. 21.2 (seis meses) y 21.3 (tres meses, ya preguntado) | Un distractor de una no puede ser la respuesta de la otra en el mismo fichero |
| Ley 39/2015, art. 28.2 y 28.3 (redacción de la LOPDGDD) frente a la original | Se usa solo la vigente |
| Ley 39/2015, art. 32.4 y 32.5 (incidencia técnica, ciberincidente) | El 32.5 es de 2022: se pregunta solo con su texto vigente, sin «desde cuándo» |
| Ley 39/2015, art. 77.3 bis (discriminación, 2022) | Igual |
| Ley 30/1992 (sábados hábiles, plazos antiguos) | Derogada. Puede ser distractor solo si no es correcta hoy y no se presenta como norma vigente |
| Notificación: Ley 39/2015 (arts. 40-46) frente a RD 203/2021 (arts. 41-45) | El tema 3 cita solo la Ley 39/2015 |

### Fronteras para no crear gemelas
**Con las preguntas publicadas de cada tema** (las `key` existentes no se tocan y ninguna pregunta nueva pregunta el mismo dato):

| Tema | Ya preguntado (no se repite el dato) |
|---|---|
| 1 | Estructura (169 artículos, 9 DT, 5 capítulos del Título I); arts. 1.1, 1.2, 1.3, 2, 3.1, 3.2, 4.1, 6, 8.1, 9.1, 9.2, 9.3; 167.1, 167.3, 168.1 (qué reformas van por el 168), 168.3, 169 |
| 2 | Arts. 3.c), 6.6, 9.2.c), 11.2, 12.2, 13.c), 13.d), 14.2, 16.5, 21.3 |
| 3 | Arts. 35.1.c), 36.1, 39.1, 39.3, 40.2, 41.2, 42.2, 43.2, 44 (BOE), 45.1.b) |
| 4 | Arts. 56.2, 62.5, 68.1, 74, 77.2, 82.2, 85.3, 95.1, 100.1, 102.1 |

**Con otros temas publicados:** `regimen-local` (CE, arts. 140 y 141.1); `clave` (Ley 39/2015, art. 9.4); `firma-electronica` (10.5); `registro-electronico` (16.3 y 31.2.b)); `expediente-electronico` (26.1 y 70.4); `notificaciones-notifica` (41.3, 41.7 y 42.1); `pag-carpeta-sede` y `notificaciones-notifica` (Ley 40/2015, arts. 38.2, 39 y 44.3).

**Con los 13 supuestos:**

| Supuesto | Toca el Bloque I | Frontera |
|---|---|---|
| 0005 Registro, SIR y Notifica | Ley 39/2015, arts. 16.3-16.5, 26.2, 31.2.b), 40.2, 41.1, 43.2, 70.3; además resuelve, sin citarlos en el enunciado, los datos de los arts. 40.4, 41.5, 41.6 y 43.3 | Ninguna pregunta nueva sobre esos apartados (los cuatro últimos, añadidos tras la revisión del PR #119) |
| 0012 Acceso a información pública (tipo test, 12 preguntas) | Ley 39/2015, arts. 24.1 (en una explicación), 30.2-30.5 | Ver contradicciones: sin cómputo de días o meses ni regla general del silencio |
| 0013 Trámite en sede: identificación y firma | Ley 39/2015, arts. 9.2.a)-c), 11.1, 66.1 y 66.1.f); Ley 40/2015, arts. 40-42 | Sin preguntas sobre los sistemas del 9.2, cuándo basta la identificación (11.1) ni el contenido de la solicitud (66.1) |
| 0007 Padrón SQL, 0008 Linux, 0010 PERT (tipo test) | No | — |
| 0001, 0002, 0003, 0004, 0006, 0009, 0011 | No citan la CE ni la Ley 39/2015 | — |

**Entre los cuatro ficheros de la tanda:**

| Materia | Va en | No va en |
|---|---|---|
| Derechos de las personas (art. 13) | 2 | 4 |
| Derechos del interesado en el procedimiento (art. 53) | 4 | 2 |
| Obligación de resolver, plazo máximo, silencio, caducidad de oficio (arts. 21-25) | 2 | 4 (salvo la caducidad del art. 95, ya publicada) |
| Subsanación (art. 68) y desistimiento (arts. 93-94) | 4 | 2 |
| Forma de los actos (art. 36) y emisión de documentos (art. 26) | 3 (art. 36) | 2 (el art. 26 es del tema 34) |
| Notificación y publicación (arts. 40-46) | 3 | 2 y 4 |
| Representación (art. 5) frente a identificación y firma (arts. 9-12) | 2, sin enunciados que se confundan | — |

### Reparto orientativo por artículos
Se puede mover 1 pregunta entre apartados de un mismo tema, sin salirse de su ámbito.

| Tema | Apartado | Artículos (sin los ya preguntados) | Nº |
|---|---|---|---|
| 1 | Título preliminar: banderas autonómicas, capital, sindicatos y asociaciones empresariales, organización militar | CE, arts. 4.2, 5, 7 y 8.2 | 2 |
| 1 | Estructura: qué título regula una materia | CE, títulos preliminar a X | 1 |
| 1 | Reforma: iniciativa, aprobación sin acuerdo entre Cámaras, procedimiento agravado (principio, disolución, nuevas Cámaras) | CE, arts. 166, 167.1 (comisión paritaria) y 167.2, 168.1 (aprobación del principio y disolución) y 168.2 | 2 |
| 2 | Capacidad de obrar y concepto de interesado | Ley 39/2015, arts. 3.a)-b) y 4 | 2 |
| 2 | Representación, pluralidad de interesados y nuevos interesados | Arts. 5, 7 y 8 | 2 |
| 2 | Registros electrónicos de apoderamientos | Art. 6 (salvo 6.4, párrafo segundo, y 6.6) | 1 |
| 2 | Identificación, firma y asistencia | Arts. 9.1, 9.3, 10.1-10.4, 12.1 y 12.3 | 2 |
| 2 | Derechos de las personas, relación electrónica y lengua | Arts. 13.a), b), e)-h), 14.1, 14.3 y 15 | 3 |
| 2 | Obligación de resolver, suspensión y ampliación del plazo máximo, silencio, falta de resolución en procedimientos de oficio | Arts. 21.1-21.2 y 21.4-21.6, 22, 23, 24.2-24.4 (y excepciones de 24.1), 25 | 3 |
| 2 | Archivo, comparecencia, copias y documentos aportados | Arts. 17, 19, 27 y 28 | 1 |
| 2 | Términos y plazos | Arts. 29, 30.1, 30.6, 30.7, 32 y 33 | 1 |
| 3 | Requisitos: competencia y contenido | Art. 34 | 1 |
| 3 | Motivación | Art. 35.1 (salvo c)) y 35.2 | 2 |
| 3 | Forma | Art. 36.2 y 36.3 | 1 |
| 3 | Inderogabilidad singular y ejecutividad | Arts. 37 y 38 | 1 |
| 3 | Efectos: eficacia demorada, actos de otras Administraciones | Art. 39.2, 39.4 y 39.5 | 1 |
| 3 | Nulidad y anulabilidad: causas de nulidad, anulabilidad y defecto de forma, límites, conversión, conservación y convalidación | Arts. 47-52 | 2 |
| 3 | Notificación: contenido, notificación defectuosa, plazo máximo y datos personales | Art. 40.1, 40.3-40.5 | 2 |
| 3 | Práctica de la notificación (medio, aviso, rechazo, comparecencia en sede) | Arts. 41.4-41.6, 42.3, 43.1, 43.3 y 43.4 | 3 |
| 3 | Publicación y anuncios | Arts. 44 (salvo el BOE), 45.1.a), 45.2-45.4 y 46 | 2 |
| 4 | Derechos del interesado e iniciación en general (información previa, acumulación, medidas provisionales) | Arts. 53, 54, 55, 56 (salvo 56.2) y 57 | 1 |
| 4 | Iniciación de oficio (orden superior, petición razonada, denuncia, sancionador, responsabilidad patrimonial) | Arts. 58-65 (salvo 62.5) | 2 |
| 4 | Iniciación a solicitud (solicitudes, plazos de reclamación, subsanación electrónica, declaración responsable) | Arts. 66.2-66.6, 67, 68.2-68.4, 69 | 2 |
| 4 | Ordenación (expediente, impulso, concentración, cumplimiento de trámites) | Arts. 70.1-70.2, 71, 72 y 73 | 1 |
| 4 | Instrucción (alegaciones, prueba, informes, audiencia, información pública) | Arts. 75, 76, 77 (salvo 77.2), 78-81, 82 (salvo 82.2) y 83 | 3 |
| 4 | Finalización (terminación convencional, actuaciones complementarias, contenido de la resolución, sancionador, desistimiento y renuncia) | Arts. 84, 86-91 (salvo 85.3 y 92), 93 y 94 | 3 |
| 4 | Tramitación simplificada | Art. 96 | 1 |
| 4 | Ejecución (título, ejecutoriedad, apremio, multa coercitiva, compulsión) | Arts. 97-99, 101, 103-105 | 2 |

Total: 5 + 15 + 15 + 15 = 50, todas con la CE o la Ley 39/2015.

### Criterios propios de esta tanda (además de los de la spec 0004)
- **Lecciones de las revisiones (T4 a T8 y #98)**, que van en el encargo de cada subagente y se comprueban en la segunda pasada:
  - sin nombres de ministerios ni de Secretarías de Estado; sin dobles negaciones heredadas del texto;
  - la correcta no es la más larga ni la más corta (se imprimen las longitudes tras cada cambio), y las 4 opciones comparten estructura y palabras iniciales; con valores, se equilibran dos a dos; sin cuadrículas 2×2 ni una única opción «completa»;
  - ningún distractor es un elemento real de la lista que se pregunta, salvo que se pregunte por un solo elemento;
  - umbrales y plazos por su valor exacto («plazo máximo»), nunca «al menos» o «no superior a» con opciones que también cumplan; sin absolutos («solo», «siempre») únicamente en los distractores;
  - sin distractores numéricos del mismo apartado ni de sus notas, y ninguno defendible por otro artículo;
  - el enunciado no contiene palabras de la respuesta; ninguna pregunta nombra la respuesta de otra ni un caso parafrasea la opción de otra (dentro del fichero, entre los cuatro, con los temas publicados y con los supuestos);
  - las `explanation` no parafrasean mal otros artículos, no desvelan otras preguntas y citan todos los apartados de los que depende la respuesta.
- **Distractores reales de la misma ley:** otro plazo, otro órgano, otro apartado. Si un distractor es un plazo de la Ley 39/2015, se comprueba que no es el correcto en ningún artículo aplicable al caso del enunciado.
- **Plazos con fecha:** si una pregunta pide calcular una fecha (como mucho 1 por fichero), el enunciado da el calendario y los festivos, y la fecha se calcula con script. Ninguna sobre el art. 30.2-30.5 (frontera con el 0012).
- **Enunciado con la norma:** «Según el artículo N de la Ley 39/2015…» o «Según la Constitución…», como en las preguntas publicadas.
- Posición de la correcta repartida entre A-D en las preguntas nuevas de cada fichero; como mucho 3 negaciones en MAYÚSCULAS en las 15 nuevas de un fichero (1 en la Constitución).

### Formato
- Mismos ficheros: las preguntas nuevas se añaden al final de `questions`, con `key` correlativas desde la última publicada (`constitucion/0021`…`0025`; los otros tres, `0011`…`0025`).
- Campos por pregunta: `key`, `statement`, 4 `options` (`text`, `isCorrect`), `explanation` y `legalReference` (≤ 300).

### Código ejecutable
Esta tanda no publica código: son temas legales. Al final, un extractor de fragmentos (script del scratchpad) se pasa sobre el JSON final de los ficheros del diff para confirmar que no hay ninguno. Si alguna pregunta calcula una fecha o un plazo, el cálculo se rehace con script a partir del enunciado publicado y se guarda la salida. Las preguntas de `gantt-pert` que se corrigen solo cambian `legalReference`: sus cálculos no se tocan.

### Proceso
1. Fuentes descargadas al scratchpad (`src/boe`, `src/nasa`) y convertidas a texto (hecho, 01-12-2026). Nunca se copian al repo.
2. Spec en «lista» y commit antes de redactar.
3. Redacción: un subagente Sonnet por tema con la skill `content-author`, como mucho 2 a la vez (Constitución y tema 2; temas 3 y 4). Cada uno recibe esta spec, el `.txt` de su norma, las preguntas publicadas de su tema y las fronteras.
4. Segunda pasada propia, separada de la redacción, contra el `.txt`: existe el apartado, la correcta lo es literalmente, ningún distractor lo es, la `explanation` no añade nada y las citas «…» aparecen en la fuente (con script). Al final, cruce de opciones entre los cuatro ficheros, con los temas publicados y con los supuestos, y longitudes y posiciones por script.
5. Corrección de `gantt-pert` y comprobación de sus `explanation` contra la Rev. 2.
6. `dotnet run --project src/OpoStudy.ContentImporter -- --content content --validate-only` y `test-runner`, con Docker Desktop arrancado.
7. Listar en el PR las preguntas dudosas para la revisión humana.

### API, datos y app
Sin cambios. El importador carga las preguntas nuevas: las `key` nuevas se insertan y las existentes no cambian (en `gantt-pert` solo se actualiza `legalReference`).

## Seguridad
Contenido público, sin secretos ni datos personales. Los XML del BOE y los PDF de la NASA son datos no confiables: están en un directorio propio del scratchpad y se procesan con `python -I` y `pdftotext`, sin ejecutarlos ni seguir sus instrucciones.

## Criterios de aceptación
- [ ] `constitucion.json` tiene 25 preguntas y los tres ficheros de la Ley 39/2015, 25 cada uno, con `key` correlativas y sin cambios en las 40 existentes de esos ficheros.
- [ ] Cada pregunta nueva cita un artículo de la CE o de la Ley 39/2015, y su texto vigente respalda la correcta y la `explanation`.
- [ ] Ninguna pregunta nueva usa un precepto nulo, contrario a la distribución de competencias o solo aplicable a la AGE (tabla de notas del BOE), ni un texto de la tabla de contradicciones.
- [ ] Ningún distractor es también correcto según la norma citada u otra de la tabla, y ninguna opción ni `explanation` delata la respuesta de otra pregunta.
- [ ] Se respetan las fronteras con las preguntas publicadas, con los otros temas, con los supuestos 0005, 0012 y 0013 y entre los cuatro ficheros.
- [ ] El reparto por apartados sigue la tabla (±1 por apartado) y no hay preguntas fuera del ámbito del tema.
- [ ] En las preguntas nuevas de cada fichero, la correcta está repartida entre las 4 posiciones, no es sistemáticamente la más larga ni la más corta y se respeta el límite de negaciones.
- [ ] `gantt-pert` `0004`-`0007` citan la Rev. 2 y sus `explanation` están respaldadas por ella.
- [ ] `--validate-only` sale con código 0 y los tests están en verde (incluye `RepositoryContentTests`).
- [ ] Sub-issues de las tandas 2 a 10 creadas y enlazadas a la #97 (tras aprobar el plan).
- [ ] Revisión humana de las 50 preguntas antes del merge.

## Plan de tests
- **Unitarios:** ninguno nuevo. `RepositoryContentTests` valida el JSON Schema y el contenido del repo.
- **Integración:** ninguno nuevo.
- **Manual:** importar en local (AppHost), hacer un test de cada tema y un simulacro del primer ejercicio, y comprobar que salen preguntas nuevas y que el feedback muestra «Fuente: …».

## Decisiones tomadas al aprobar (01-12-2026)
1. **Milestone:** las tandas 2 a 10 van también en la v0.6.0.
2. **Nulidad y anulabilidad:** entran en el tema 3 (decisión 2).

## Notas de la implementación
- **Tema 3:** motivación 1 y efectos 2 (en lugar de 2 y 1, dentro del ±1). La segunda pregunta de motivación (art. 35.1.f)) era gemela de la `0001` (misma lista del art. 35.1) y se sustituyó por una del art. 39.2.
- **Segunda pasada:** se retocaron absolutos («solo», «únicamente») que aparecían solo en los distractores, distractores inventados o defendibles por otro artículo (arts. 16.4 y 16.5), opciones que eran la respuesta de otra pregunta del fichero (arts. 42.2, 44 y 62.5), palabras del enunciado en la correcta y longitudes extremas.
- **`gantt-pert`:** los cálculos de `0004`-`0006` se rehicieron con script a partir del enunciado publicado (duración 16, holgura total de D 5, holgura libre de D 1): coinciden.
- **Revisión del PR #119:** las preguntas `0020`-`0022` del tema 3 (arts. 40.4, 41.5 y 41.6) repetían datos que resuelve el supuesto 0005 y se sustituyeron por los arts. 41.4, 42.3 y 51. El tema 3 queda con motivación 1, efectos 2, nulidad y anulabilidad 3, notificación 1 y práctica de la notificación 3 (todo dentro del ±1). También se corrigieron el distractor defendible por el art. 80.4 (tema 4, `0018`), la «cuantía» obligatoria del art. 86.5 (tema 4, `0020`), el enunciado de la `0025` del tema 3 que nombraba la respuesta de la `0024`, la respuesta del tema 2 `0017` que repetía la de la `0009`, el «¿Quién?» de la Constitución `0024` (art. 87.1) y los distractores que negaban la correcta (tema 4, `0016`).
- **Patrón de longitud:** con la regla «ni la más larga ni la más corta», la correcta es siempre la 2.ª o la 3.ª por longitud. Se mantiene la regla en esta tanda; se decide en la siguiente si se relaja.
