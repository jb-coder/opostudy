# 0044 — Contenido, 2.ª ronda, tanda 3: notificaciones, sede, registro y expediente electrónico (temas 31 a 34)

- **Issue:** #121 (sub-issue de #97)
- **Milestone:** v0.8.0
- **Estado:** implementada

> Tercera tanda de la segunda ronda de preguntas (plan completo en la spec 0040). Solo contenido: sin cambios de código, de esquema ni de modelo.
> Reglas canónicas: formato en la spec 0003, criterios de calidad y proceso en la spec 0004. Modelos: spec 0041 (tanda 2 de esta ronda) y spec 0040 (decisión 3: la Ley 39/2015 en los temas del II-C). Procedimiento: skill `content-author`.

## Objetivo
Llevar a 25 preguntas los temas 31 a 34 (60 preguntas nuevas), redactadas y verificadas contra el texto consolidado del BOE. Son el núcleo de la administración electrónica del Bloque II-C, del que sale parte del segundo ejercicio.

## Recuento actual (`topics/*.json`, 04-12-2026)
520 preguntas: los temas 1 a 8, 25 cada uno; los temas 31 a 34, 10 cada uno (`0001`-`0010`). Tras esta tanda: 580.

## Alcance
**Incluye:**
- `topics/notificaciones-notifica.json`, `topics/pag-carpeta-sede.json`, `topics/registro-electronico.json` y `topics/expediente-electronico.json`: 15 preguntas nuevas cada uno (`0011`-`0025`).

**No incluye:**
- Preguntas de otros temas (tandas 4 a 10).
- Páginas y manuales del PAe (fichas del CTT de Notifica, Carpeta Ciudadana, ORVE, GEISER, INSIDE y Archive; manual de servicios web de Notifica). Ver «Decisiones», punto 1.
- La Orden PCM/1382/2021 (solo para la AGE; ya tiene una pregunta, `registro-electronico` `0005`).
- De la Ley 39/2015, todo salvo los arts. 16, 26 y 31 (spec 0040, decisión 3).
- Identificación y firma (RD 203/2021, arts. 15-36; Ley 40/2015, arts. 40-43 y 45; RD 4/2010, arts. 18-20): tanda 4 (temas 35 y 36).
- SIA y DIR3 (RD 4/2010, arts. 8-9 y DA 1.ª): tanda 4 (tema 30). Red SARA, plan de direccionamiento y hora oficial (RD 4/2010, arts. 12-15) y el ENS (Ley 40/2015, art. 156.2): tanda 6.
- Transmisiones de datos e intermediación (Ley 40/2015, art. 155; RD 203/2021, arts. 61 y 62): tanda 7 (tema 24, que ya cita la NTI de Protocolos de intermediación).
- Cambios en `exam.json`, en el JSON Schema, en el importador o en la app.

## Diseño
### Ámbito (enunciado del BOP, `title` en `exam.json`)
- **Tema 31 (Tema 23 del BOP).** Notificaciones y comunicaciones en las Leyes 39/2015 y 40/2015. Notifica. Servicios web e integraciones. En esta tanda: RD 203/2021, arts. 41-45 y 56; Ley 40/2015, arts. 3.2 y 44; RD 203/2021, art. 25 (entornos cerrados).
- **Tema 32 (Tema 24).** Punto de Acceso General electrónico. Carpeta Ciudadana. Sede electrónica. RD 203/2021, arts. 4-12, 18.1, 58 y 59; Ley 40/2015, arts. 38 y 39.
- **Tema 33 (Tema 25).** Registro de entrada/salida. SICRES 4.0. Registro Electrónico Común. SIR, GEISER y ORVE. Ley 39/2015, arts. 16 y 31; RD 203/2021, arts. 37-40 y 60; NTI SICRES 4.0.
- **Tema 34 (Tema 26).** Archivo, documento y expediente electrónico. INSIDE y Archive. ENI y Normas Técnicas. Ley 39/2015, art. 26; Ley 40/2015, arts. 46, 156.1, 157 y 158; RD 203/2021, arts. 46-55 y 63; RD 4/2010, arts. 1-7, 10-11, 16-17 y 21-23; NTI de Documento electrónico y de Expediente electrónico.

### Fuentes (BOE, legislación consolidada; descargadas el 04-12-2026 al scratchpad)
| Norma | Identificador | Versión descargada (actualización del BOE) | Reformas que afectan al ámbito | `legalReference` |
|---|---|---|---|---|
| Ley 39/2015, del Procedimiento Administrativo Común | `BOE-A-2015-10565` | 19-11-2026 | Ninguna en los arts. 16, 26 y 31 (texto original, vigente desde 02-10-2016) | `Ley 39/2015, art. 16.7` |
| Ley 40/2015, de Régimen Jurídico del Sector Público | `BOE-A-2015-10566` | 03-12-2026 | Ninguna en los arts. 3, 38, 39, 44, 46, 156-158. El art. 155 (fuera del ámbito) es de 2019 | `Ley 40/2015, art. 38.3` |
| RD 203/2021, Reglamento de actuación y funcionamiento del sector público por medios electrónicos | `BOE-A-2021-5032` | 05-11-2026 | Arts. 27.1 y 28.1 (RD 255/2025), fuera del ámbito. DT 1.ª anulada (STS de 30-05-2022). Conflicto extinguido sobre los arts. 15.3.a), 26.2.c), 28.2, 29.4 y DA 9.ª (STC 20/2023), fuera del ámbito | `RD 203/2021, art. 43.2` |
| RD 4/2010, Esquema Nacional de Interoperabilidad (ENI) | `BOE-A-2010-1331` | 19-12-2025 | Arts. 9, 11, 14, 16-18 y anexo (RD 203/2021, desde 02-04-2021); art. 19 suprimido; DA 1.ª.2 (RD 1125/2024) | `RD 4/2010 (ENI), art. 21.1` |
| NTI de Documento electrónico (Resolución de 19-07-2011) | `BOE-A-2011-13169` | 19-12-2025 | Ninguna | `NTI de Documento Electrónico (Resolución de 19-07-2011), apartado VI.1` |
| NTI de Expediente electrónico (Resolución de 19-07-2011) | `BOE-A-2011-13170` | 19-12-2025 | Ninguna | `NTI de Expediente Electrónico (Resolución de 19-07-2011), apartado IV.1` |
| NTI SICRES 4.0 (Resolución de 22-07-2021) | `BOE-A-2021-13749` | 20-12-2025 | Ninguna | `NTI SICRES 4.0 (Resolución de 22-07-2021), apartado V.1` |

Todos los identificadores ya están en la sección 1.4 de la skill `content-author`. Las abreviaturas de `legalReference` son las de las preguntas publicadas de estos temas.

### Plazos y cifras del ámbito
| Norma | Dato | Uso en esta tanda |
|---|---|---|
| RD 203/2021, arts. 44.6 y 45.2 | Rechazo presunto a los diez días naturales | **No se pregunta** ni es distractor: es el dato del art. 43.2 de la Ley 39/2015 (`lpac-acto-administrativo` `0008`), y el art. 45.2 lo resuelve el supuesto 0005 |
| RD 203/2021, art. 42.4 | Comunicación de la sucesión: 15 días hábiles | Se puede preguntar |
| RD 203/2021, art. 53.1 y 53.2 | Documentos no devueltos: seis meses a disposición del interesado | Una pregunta como mucho, sin «seis meses» como distractor en el resto del fichero |
| Ley 39/2015, art. 31.2.a) | Registro abierto todos los días del año, 24 horas | Se puede preguntar |
| NTI SICRES 4.0 | Tamaños, reintentos, códigos y estados del intercambio | Solo los que fija el texto; ningún valor de configuración del PAe |

### Notas del BOE sobre sentencias y carácter básico
Revisadas con script en los `.txt` de las siete normas (notas «Sentencia», «nulo», «inconstitucional», «carácter básico», «interpretado») y en las disposiciones finales sobre títulos competenciales:

| Precepto | Nota del BOE o disposición | Consecuencia |
|---|---|---|
| RD 203/2021, DF 1.ª.3 | No básicos, solo para el ámbito estatal, en el ámbito: arts. 3.3 (párrafo segundo), 6, 7.4, 8, 10.3, 10.4, 18.2, 25.4, 38.1, 39.4 (párrafo segundo), 40, 42.5, 48, 53.5, 55.2, 57 y 60.3 | Se pueden preguntar solo si el enunciado los sitúa en el ámbito estatal («la Carpeta Ciudadana del sector público estatal», «en el ámbito de la Administración General del Estado»), nunca como obligación de una entidad local. Como mucho 2 por fichero |
| RD 203/2021, DT 1.ª | Anulada (STS de 30-05-2022) | No se pregunta la destrucción de documentos en papel anterior a la digitalización (ni como distractor) |
| RD 203/2021, STC 20/2023 | Conflicto extinguido (arts. 15.3.a), 26.2.c), 28.2, 29.4, DA 9.ª) | Fuera del ámbito |
| Ley 40/2015, DF 14.ª | No básicos: Título I, capítulos II-V y VIII del Título II, etc. | Ninguno en el ámbito (arts. 3, 38, 39, 44, 46, 156-158 son básicos) |
| Ley 40/2015, STC 132/2018 | Incisos del art. 52.2 (convenios) | Fuera del ámbito |
| Ley 39/2015, DF 1.ª y STC 55/2018 | Ninguna nota en los arts. 16, 26 y 31 | Sin preceptos excluidos |
| RD 4/2010 y las tres NTI | Sin notas de sentencias | Ver contradicciones (modificaciones de 2021 y referencias a la Ley 11/2007) |

En la segunda pasada, un script lista las notas de cada artículo citado en las 60 preguntas para comprobar que ninguna cae en esta tabla.

### Contradicciones y textos que quedan fuera
| Texto | Motivo |
|---|---|
| Ley 39/2015, arts. 40-46, frente al RD 203/2021, arts. 41-45 | El tema 31 cita solo el RD 203/2021 (decisión 3 de la spec 0040) y no pregunta un dato que ya pregunta la Ley 39/2015 en el tema 3 o en el 31: art. 42.1, párrafo segundo (gemela de `notificaciones-notifica` `0002`, art. 41.7); art. 43.1, párrafo segundo, validez sin aviso (art. 41.6, que resuelve el supuesto 0005); art. 45.3 (art. 43.3, supuesto 0005); arts. 44.6 y 45.2 (diez días) |
| RD 203/2021, arts. 44.5 y 45.1 (información previa al acceso) | Dicen lo mismo para la DEHú y para la sede: como mucho una pregunta |
| RD 203/2021, art. 12.1 | Repite el art. 38.2 de la Ley 40/2015 (`pag-carpeta-sede` `0006`). No se pregunta |
| Ley 40/2015, art. 38.6, frente al RD 203/2021, art. 18.1 | Certificados de autenticación de sitio web: como mucho una pregunta, con la norma que contiene el dato literal |
| Ley 39/2015, art. 16.1, frente al RD 203/2021, art. 37.2 (Registro Electrónico General) | Se cita la Ley 39/2015; el RD 203/2021, solo para lo que añade (37.1, 37.3) |
| Ley 39/2015, art. 16.8, frente al RD 203/2021, art. 37.4 | Como mucho una pregunta; con el RD si se pregunta qué hace el órgano |
| Ley 39/2015, art. 31.2.c), frente al RD 203/2021, art. 41.a) | El inicio del cómputo para la Administración va en el tema 33 (art. 31.2.c)); el tema 31 no pregunta el art. 41.a) |
| RD 203/2021, nombres de ministerios (arts. 38.1, 40.2, 44.1, 60.2) | Denominaciones de 2021, ya cambiadas. No se pregunta quién gestiona un sistema ni se nombra un ministerio |
| NTI de Documento y de Expediente (2011) y RD 4/2010 | Citan la Ley 11/2007, derogada. Ninguna `explanation` la cita como vigente; se pregunta el contenido técnico de la NTI |
| RD 4/2010, arts. modificados por el RD 203/2021 y art. 19 suprimido | Solo el texto vigente |
| Ley 40/2015, art. 38.5, y RD 203/2021, art. 2.c) (accesibilidad) | La accesibilidad queda para el tema 17 (tanda 8; `accesibilidad-usabilidad` `0004` ya cita el art. 2.c)). Ninguna respuesta es «accesibilidad» |

### Fronteras para no crear gemelas
**Con las preguntas publicadas de cada tema** (las `key` existentes no se tocan y ninguna pregunta nueva pregunta el mismo dato):

| Tema | Ya preguntado | Lo que no se repite |
|---|---|---|
| 31 | Ley 39/2015, arts. 41.3, 41.7 y 42.1; RD 203/2021, arts. 42.3 y 44.4; Ley 40/2015, art. 44.3; PAe: vías de Notifica (DEHú), Adviser, `altaRemesaEnvios()` | El acuse de recibo y su contenido (42.3); la incidencia técnica de la DEHú (44.4); el convenio entre Administraciones (44.3); la DEHú como vía de Notifica |
| 32 | RD 203/2021, arts. 7.3, 8.1, 10.2, 12.2, 58, 59 y anexo («Punto de Acceso General»); Ley 40/2015, arts. 38.2 y 39; PAe: «Mis registros» de la Carpeta | Definiciones del PAG, del portal y de la Carpeta Ciudadana; la publicación de la creación de la sede (10.2); la responsabilidad del titular (38.2, 12.1, 12.2); la adhesión (58, 59) |
| 33 | Ley 39/2015, arts. 16.3 y 31.2.b); RD 203/2021, arts. 39.4 y 40.1; Orden PCM/1382/2021, art. 1.3; SICRES 4.0, apartados IV.1, V.3 y VI.2.e); PAe: ORVE y GEISER | El recibo (16.3); la presentación en día inhábil (31.2.b)); el repositorio por tamaño (39.4); la naturaleza de las oficinas (40.1); el ACK; la diferencia de SICRES 4.0 con la 3.0 |
| 34 | Ley 39/2015, arts. 26.1 y 70.4; RD 203/2021, art. 55.2; RD 4/2010, arts. 10.3 y 21.2; NTI de Documento, V.1.c); NTI de Expediente, V.4.b); NTI de Política de gestión, IV; PAe: INSIDE y Archive | Los metadatos mínimos inalterables; el índice con huella; los actores de la política; el CISE; la Comisión Superior Calificadora |

**Con los temas publicados de otras tandas:**
- `lpac-acto-administrativo` (arts. 40.2-46): el tema 31 no pregunta, con el RD 203/2021, los datos de sus preguntas (41.2, 41.4, 42.2, 42.3, 43.1, 43.2, 44, 45.1.b), 45.4, 46). Sin preguntas sobre el tablón de anuncios o edictos en la sede (art. 45.4).
- `lpac-interesados-actividad` `0009` (art. 16.5, digitalización en la oficina de asistencia): el tema 33 no pregunta el art. 16.5 ni la digitalización del art. 39.3 del RD 203/2021 con la misma mecánica.
- `lpac-fases-procedimiento` `0011` (art. 53.1.c)) y la `explanation` de `lpac-acto-administrativo` `0023` (art. 53.1.a), consulta del estado de tramitación): el tema 34 pregunta el art. 52 del RD 203/2021 sin el derecho de consulta del 53.1.a).
- `clave` (RD 203/2021, art. 33.4 y DA 3.ª), `firma-electronica` (RD 4/2010, art. 20.3), `sia-dir3` (RD 4/2010, arts. 9.2 y DA 1.ª), `redes-sara-nerea` (RD 4/2010, arts. 8.3, 13.1 y 15.1), `soa-servicios-web` (NTI de intermediación) y `accesibilidad-usabilidad` (RD 203/2021, art. 2.c)): fuera del ámbito de esta tanda; ninguna pregunta nueva los usa ni como distractor.

**Con los temas de tandas posteriores** (para no dejarles gemelas): identificación y firma (tanda 4), SIA y DIR3 (tanda 4), Red SARA y hora oficial (tanda 6), transmisiones de datos e intermediación (tanda 7) y accesibilidad (tanda 8), según «No incluye».

**Con los 13 supuestos:**

| Supuesto | Toca los temas 31 a 34 | Frontera |
|---|---|---|
| 0005 Registro, SIR y Notifica | Ley 39/2015, arts. 16.3-16.5, 26.2, 31.2.b), 40.2, 41.1, 43.2, 70.3 (y los datos de 40.4, 41.5, 41.6, 43.3); RD 203/2021, arts. 39.4, 39.5, 45.2, 51.1, 51.3 y 60.2; NTI de Documento, III; NTI de Expediente, III.1 | Ninguna pregunta nueva sobre esos apartados: ni los lugares de presentación (16.4), ni los requisitos del documento (26.2), ni la devolución tras digitalizar (39.5), ni el foliado con índice autenticado y su firma (51.1, 51.3), ni el SIR como vía obligatoria (60.2), ni los componentes del documento y del expediente |
| 0013 Trámite en sede: identificación y firma | Ley 40/2015, arts. 40.1, 41 y 42; RD 203/2021, arts. 11.1.d), 11.1.h), 11.1.i), 11.2.a), 11.3, 19.2, 20.1, 21.1, 21.2 y 28.1; RD 4/2010, art. 9.1 | El tema 32 no pregunta las letras d), h) e i) del art. 11.1, la a) del 11.2 ni el 11.3 (11.1.d) y 11.2.a), que el supuesto también resuelve, añadidos en la segunda pasada); ninguna pregunta sobre actuación automatizada, sellos o CSV |
| 0003, 0006, 0012 | Citan otras normas de administración electrónica (ENS, FACe, Ley 19/2013), no las de esta tanda | Sin efecto |
| Resto | No | — |

**Entre los cuatro ficheros de la tanda:**

| Materia | Va en | No va en |
|---|---|---|
| DEHú (RD 203/2021, art. 44), también su alojamiento en la sede del PAGe (44.2) | 31 | 32 |
| Sede electrónica: concepto, creación, contenido (Ley 40/2015, art. 38; RD 203/2021, arts. 9-12) | 32 | 31 y 33 |
| Fecha y hora oficial de la sede y calendario de días inhábiles (Ley 39/2015, art. 31.2-31.3; RD 203/2021, art. 11.1.f)) | 33 | 32 |
| Canales de asistencia (RD 203/2021, art. 4) | 32 | 33 |
| Oficinas de asistencia en materia de registros y sus funciones (Ley 39/2015, art. 16.7; RD 203/2021, art. 40) | 33 | 32 |
| Digitalización de documentos en papel (RD 203/2021, art. 39.3) | 33 | 34 (el art. 24 del RD 4/2010 y el art. 49 del RD 203/2021 no se preguntan) |
| Archivo de los documentos intercambiados por registro (RD 203/2021, art. 39.6) | 33 | 34 |
| Remisión de expedientes entre Administraciones (RD 203/2021, art. 63) | 34 | 31 |
| Relaciones electrónicas entre Administraciones (Ley 40/2015, art. 3.2; RD 203/2021, arts. 56 y 57) | 31 | 33 y 34 |

### Reparto orientativo por artículos
Se puede mover 1 pregunta entre apartados de un mismo tema, sin salirse de su ámbito ni de las tablas anteriores.

| Tema | Apartado | Artículos (sin los ya preguntados ni los excluidos) | Nº |
|---|---|---|---|
| 31 | Comunicaciones a las personas interesadas | RD 203/2021, art. 41 (salvo a)) | 2 |
| 31 | Práctica de la notificación electrónica: comparecencia voluntaria, sucesión | RD 203/2021, arts. 42.1 (párrafo primero), 42.2 y 42.4 | 3 |
| 31 | Aviso de puesta a disposición | RD 203/2021, art. 43.1 (salvo la validez sin aviso), 43.2 y 43.3 | 2 |
| 31 | Dirección Electrónica Habilitada única y notificación en sede | RD 203/2021, arts. 44.1-44.3, 44.5 (o 45.1) y 44.6 (sin el plazo) | 4 |
| 31 | Relaciones electrónicas entre Administraciones | Ley 40/2015, art. 3.2; RD 203/2021, arts. 56 y 57 | 2 |
| 31 | Entornos cerrados de comunicación | Ley 40/2015, arts. 44.1, 44.2 y 44.4; RD 203/2021, art. 25 | 2 |
| 32 | Canales de asistencia y portales | RD 203/2021, arts. 4, 5 y 6 | 3 |
| 32 | Punto de Acceso General electrónico | RD 203/2021, art. 7 (salvo 7.3, primer inciso) | 2 |
| 32 | Carpeta Ciudadana del sector público estatal | RD 203/2021, art. 8 (salvo 8.1) | 2 |
| 32 | Sede electrónica: concepto, principios, comunicaciones seguras, identificación | Ley 40/2015, arts. 38.1, 38.3, 38.4 y 38.6 (o RD 203/2021, art. 18.1); RD 203/2021, art. 9 | 3 |
| 32 | Creación, contenido y responsabilidad | RD 203/2021, arts. 10.1, 10.3, 11 (salvo 11.1.d), f), h), i), 11.2.a) y 11.3) y 12.3 | 5 |
| 33 | Registro Electrónico General y registros de los organismos | Ley 39/2015, art. 16.1; RD 203/2021, arts. 37.1 y 37.3 | 3 |
| 33 | Asientos, pago, oficinas y documentos no admitidos | Ley 39/2015, arts. 16.2, 16.6, 16.7 y 16.8 (o RD 203/2021, art. 37.4) | 3 |
| 33 | Cómputo de plazos en los registros | Ley 39/2015, arts. 31.1, 31.2.a), 31.2.c) y 31.3 | 2 |
| 33 | Presentación y tratamiento en registro; REG y oficinas de la AGE; SIR | RD 203/2021, arts. 38, 39.1-39.3, 39.6, 40.3 y 60.1 | 4 |
| 33 | SICRES 4.0 | NTI SICRES 4.0, apartados I-VII (salvo IV.1, V.3 y VI.2.e)) | 3 |
| 34 | Documento administrativo electrónico | Ley 39/2015, art. 26.3; RD 203/2021, art. 46; NTI de Documento, IV-VIII (salvo V.1.c)) | 3 |
| 34 | Copias auténticas y referencia temporal | RD 203/2021, arts. 47 y 50 | 2 |
| 34 | Expediente electrónico: acceso, remisión, metadatos, intercambio | RD 203/2021, arts. 51.2, 52 y 63; NTI de Expediente, IV y V (salvo V.4.b)) | 3 |
| 34 | Conservación y archivo electrónico | Ley 40/2015, art. 46; RD 203/2021, arts. 53 (salvo 53.5), 54 y 55.1 | 3 |
| 34 | ENI: concepto, principios, estándares, reutilización, conservación | Ley 40/2015, arts. 156.1, 157 y 158; RD 4/2010, arts. 1-7, 10-11 (salvo 10.3), 16-17 y 21-23 (salvo 21.2) | 4 |

Total: 15 por tema, 60 en total.

### Criterios propios de esta tanda (además de los de la spec 0004)
- **Lecciones de las revisiones (T4 a T8, #98 y tandas 1 y 2)**, que van en el encargo de cada subagente y se comprueban en la segunda pasada:
  - sin nombres de ministerios ni de Secretarías de Estado; sin dobles negaciones heredadas del texto;
  - longitud de la correcta según la decisión 1 de la spec 0041 (en las 15 nuevas de cada fichero, la más larga en 3-4 y la más corta en 3-4, sin destacar: como mucho máx(15 %, 15 caracteres) con la siguiente); las 4 opciones comparten estructura y palabras iniciales; con valores, se equilibran dos a dos; sin cuadrículas 2×2 ni una única opción «completa»;
  - ningún distractor es un elemento real de la lista que se pregunta, salvo que se pregunte por un solo elemento;
  - plazos por su valor exacto, nunca «al menos» o «no superior a» con opciones que también cumplan; sin absolutos («solo», «siempre») únicamente en los distractores, y sin distractores poco verosímiles;
  - sin distractores numéricos del mismo apartado ni de sus notas, y ninguno defendible por otro artículo o por otra norma de la tabla de fuentes (en estos temas, la Ley 39/2015, la Ley 40/2015 y el RD 203/2021 dicen a menudo lo mismo con otras palabras);
  - ningún distractor es la respuesta de otra pregunta del mismo fichero (publicada o nueva);
  - el enunciado no contiene palabras de la respuesta; ninguna pregunta nombra la respuesta de otra ni un caso parafrasea la opción de otra (dentro del fichero, entre los cuatro, con los temas publicados y con los supuestos);
  - las `explanation` coinciden con las opciones finales, no parafrasean mal otros artículos, no desvelan otras preguntas y citan todos los apartados de los que depende la respuesta.
- **Preceptos no básicos del RD 203/2021:** según la tabla de notas; el enunciado los sitúa en el ámbito estatal.
- **Enunciado con la norma:** «Según el artículo N del RD 203/2021…», «de la Ley 40/2015», «de la Ley 39/2015», «del RD 4/2010 (ENI)», «Según el apartado X de la NTI de…», como en las preguntas publicadas.
- Posición de la correcta repartida entre A-D en las 15 nuevas de cada fichero; como mucho 3 negaciones en MAYÚSCULAS en las 15 nuevas de un fichero.

### Formato
- Mismos ficheros: las preguntas nuevas se añaden al final de `questions`, con `key` `0011`…`0025`.
- Campos por pregunta: `key`, `statement`, 4 `options` (`text`, `isCorrect`), `explanation` y `legalReference` (≤ 300).

### Código ejecutable y cálculos
Esta tanda no publica código. Al final, el extractor de fragmentos del scratchpad se pasa sobre el JSON final de los ficheros del diff para confirmar que no hay ninguno. Toda pregunta con un cálculo de plazo (por ejemplo, art. 42.4 o 53.1 del RD 203/2021) se rehace con script a partir del enunciado publicado y se guarda la salida.

### Proceso
1. Fuentes descargadas al scratchpad (`src/boe`) y convertidas a texto (hecho, 04-12-2026). Nunca se copian al repo.
2. Spec en «lista» y commit antes de redactar.
3. Redacción: un subagente Sonnet por tema con la skill `content-author`, como mucho 2 a la vez (temas 31 y 32; temas 33 y 34). Cada uno recibe esta spec, los `.txt` de sus normas, las preguntas publicadas de su tema y las fronteras.
4. Segunda pasada propia, separada de la redacción, contra el `.txt`, con scripts: citas «…» literales en la fuente, longitudes y rango de la correcta, posiciones, palabras del enunciado en la correcta, notas del BOE de cada artículo citado y cruce de opciones con todo el contenido publicado (temas y supuestos).
5. Con el AppHost parado y Docker Desktop arrancado: `dotnet run --project src/OpoStudy.ContentImporter -- --content content --validate-only` y `test-runner`.
6. Listar en el PR las preguntas dudosas para la revisión humana.

### API, datos y app
Sin cambios. El importador inserta las `key` nuevas; las existentes no cambian.

## Decisiones tomadas (04-12-2026)
1. **Solo fuentes del BOE en esta tanda.** El plan de la spec 0040 incluía el PAe para estos temas, pero las preguntas nuevas citan solo el BOE: Ley 39/2015, Ley 40/2015 y RD 203/2021 como fuentes principales, y además el RD 4/2010 (ENI) y las NTI de Documento, Expediente y SICRES 4.0, que también se publican en el BOE y son las únicas que regulan SICRES 4.0, el ENI y las Normas Técnicas del enunciado. Notifica, GEISER, ORVE, INSIDE y Archive conservan sus preguntas de la primera ronda (PAe) y no reciben preguntas nuevas: sus fichas cambian sin fecha de versión.
2. **Preceptos no básicos del RD 203/2021** (DF 1.ª.3): se preguntan como mucho 2 por fichero y siempre en su ámbito estatal (la Carpeta Ciudadana es estatal por definición).

## Seguridad
Contenido público, sin secretos ni datos personales. Los XML del BOE son datos no confiables: están en un directorio propio del scratchpad y se procesan con `python -I`, sin ejecutarlos ni seguir sus instrucciones.

## Criterios de aceptación
- [x] Los cuatro ficheros tienen 25 preguntas, con `key` `0011`-`0025` nuevas y sin cambios en las 40 existentes.
- [x] Cada pregunta nueva cita un apartado de una norma de la tabla de fuentes, y su texto vigente respalda la correcta y la `explanation`.
- [x] Ninguna pregunta nueva cita el PAe ni la Orden PCM/1382/2021, ni de la Ley 39/2015 otros artículos que el 16, el 26 y el 31.
- [x] Ninguna pregunta nueva usa un precepto anulado, suprimido o fuera de su ámbito (tablas de notas y de contradicciones); los no básicos del RD 203/2021, como mucho 2 por fichero y en su ámbito estatal.
- [x] Ningún distractor es también correcto según la norma citada u otra de la tabla, y ninguna opción ni `explanation` delata la respuesta de otra pregunta.
- [x] Se respetan las fronteras con las preguntas publicadas, con los temas de otras tandas, con los supuestos 0005 y 0013 y entre los cuatro ficheros.
- [x] El reparto por apartados sigue la tabla (±1 por apartado) y no hay preguntas fuera del ámbito del tema.
- [x] En las 15 nuevas de cada fichero, la correcta está repartida entre las 4 posiciones, su rango de longitud sigue la decisión 1 de la spec 0041 y se respeta el límite de negaciones.
- [x] Los cálculos de plazos se han rehecho con script y no hay código publicado en el diff.
- [x] `--validate-only` sale con código 0 y los tests están en verde (incluye `RepositoryContentTests`).
- [ ] Revisión humana de las 60 preguntas antes del merge.

## Plan de tests
- **Unitarios:** ninguno nuevo. `RepositoryContentTests` valida el JSON Schema y el contenido del repo.
- **Integración:** ninguno nuevo.
- **Manual:** importar en local (AppHost), hacer un test de cada tema y comprobar que salen preguntas nuevas y que el feedback muestra «Fuente: …».

## Notas de la implementación
- **Reparto:** dentro de la tabla (±1). Tema 31, exacto (sin el art. 57, no básico). Tema 32: canales y portales 2 (art. 6, no básico, fuera) y sede 4 (arts. 38.3, 38.4 y 38.6 de la Ley 40/2015 y 9.1 del RD 203/2021). Tema 33: asientos y oficinas 2 (sin el art. 16.6, cuyo «sin perjuicio» hace defendibles los distractores, ni el 16.7, ver abajo) y cómputo 3 (arts. 31.1, 31.2.c) y 31.3). Tema 34, exacto. Preceptos no básicos del RD 203/2021: 2 en el tema 32 (art. 8, Carpeta Ciudadana) y 1 en el 33 (art. 40.3), con el enunciado en el ámbito estatal.
- **Longitudes (decisión 1 de la spec 0041):** la correcta es la más larga en 4, 3, 3 y 3 preguntas (temas 31 a 34) y la más corta en 4, 4, 4 y 3. En ninguna de las extremas la diferencia con la siguiente supera máx(15 %, 15 caracteres).
- **Segunda pasada:** se sustituyeron cinco preguntas:
  - en el tema 32, la `0023` y la `0024` (arts. 11.1.d) y 11.2.a), que resuelve el supuesto 0013; pasan a los arts. 11.1.c) y 11.1.e)) y la `0025` (art. 12.3, misma mecánica que la `0009` y defendible por el art. 38.2 de la Ley 40/2015; pasa al art. 11.2.g));
  - en el tema 33, la `0017` (art. 31.2.a), que resuelve el supuesto 0005; pasa al art. 31.3), la `0015` (art. 16.7: su respuesta, las oficinas de asistencia, aparece en el enunciado de la `0022` y de la `0004`; pasa al art. 31.1) y la `0013` (publicación de la creación del registro en la sede, gemela de la `0024` del tema 32; pasa a la anotación de salidas del art. 16.1).

  La `0011` del tema 32 (art. 4) pasa del canal presencial («oficinas de asistencia», de nuevo la respuesta) a los canales que enumera el artículo. También se corrigieron:
  - distractores que eran la respuesta de otra pregunta del fichero: tema 31, `0013` (aviso del art. 43.1); tema 33, `0019` (ámbito de la Orden PCM/1382/2021, respuesta de la `0005`); tema 34, `0021` (Comisión Superior Calificadora, respuesta de la `0001`);
  - correctas que repetían palabras del enunciado: tema 31, `0014` y `0017`; tema 34, `0015` y `0024`;
  - absolutos solo en distractores: tema 31, `0013`; tema 32, `0013`, `0015` y `0018` («Solo» en los tres distractores); tema 33, `0012` y `0020`;
  - una cuadrícula de opciones: tema 32, `0024`, antes de sustituirla;
  - una `explanation` que no coincidía con las opciones: tema 32, `0022`;
  - enunciados que nombraban la respuesta de otra pregunta: tema 32, `0015` (la sede del PAGe, respuesta de `notificaciones-notifica` `0018`); tema 33, `0016` (el órgano que tramita, respuesta de la `0021`, también en su `explanation`);
  - el enunciado de la `0020` del tema 31, que no se entendía.
- **Cálculos y código:** ninguna pregunta exige cálculo (los plazos de `notificaciones-notifica` `0015` y `expediente-electronico` `0020` son literales) y no hay código en el diff.
- **Revisión del PR #158:** listo para merge, con 2 menores. Se corrige `pag-carpeta-sede` `0012` (art. 5.2): la correcta era la única que combinaba los dos datos del apartado y se acertaba por descarte. Ahora el enunciado da los criterios de imagen institucional y las opciones preguntan solo el primer inciso; la correcta sigue siendo la más larga (3 en el fichero). Se mantiene «la Administración» en el enunciado de `registro-electronico` `0016`: «el órgano competente para la tramitación» es la respuesta de la `0021`.
