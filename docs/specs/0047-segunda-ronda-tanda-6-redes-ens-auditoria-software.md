# 0047 — Contenido, 2.ª ronda, tanda 6: redes, ENS, auditoría y protección del software (temas 11, 12, 14 y 16)

- **Issue:** #124 (sub-issue de #97)
- **Milestone:** v0.8.0
- **Estado:** implementada

> Sexta tanda de la segunda ronda de preguntas (plan completo en la spec 0040). Solo contenido: sin cambios de código, de esquema ni de modelo.
> Reglas canónicas: formato en la spec 0003, criterios de calidad y proceso en la spec 0004, fuentes técnicas en la spec 0022. Modelos: spec 0046 (tanda 5 de esta ronda), spec 0041 (decisión 1, longitudes), spec 0028 (primera ronda de los temas 11, 12 y 14) y spec 0024 (primera ronda del tema 16). Procedimiento: skill `content-author`.

## Objetivo
Llevar a 25 preguntas los temas 11, 12, 14 y 16 (60 preguntas nuevas), redactadas y verificadas contra el texto consolidado del BOE y, en los temas 11 y 16, contra unas pocas fuentes técnicas (IETF y Junta de Andalucía). Son los temas técnico-jurídicos del Bloque II-A: redes de las Administraciones, seguridad, auditoría y software.

## Recuento actual (`topics/*.json`, 04-12-2026)
700 preguntas: 20 temas con 25 y 20 temas con 10. Los temas 11, 12, 14 y 16 tienen 10 cada uno (`0001`-`0010`). Tras esta tanda: 760.

## Alcance
**Incluye:**
- `topics/redes-sara-nerea.json`, `topics/ens.json`, `topics/auditoria-informatica.json` y `topics/proteccion-software.json`: 15 preguntas nuevas cada uno (`0011`-`0025`).

**No incluye:**
- Preguntas de otros temas (tandas 7 a 10).
- Guías CCN-STIC (802, 808, 817, IC-01/19): el BOE da material de sobra para los temas 12 y 14, y `ccn-cert.cni.es` bloquea la descarga automática (spec 0028).
- Normas ISO/IEC (27001, 19770 de gestión de activos de software) y estándares IEEE (802.1Q): no son fuente admitida o no se pueden descargar sin registro (spec 0022).
- Directiva 2009/24/CE: la transpone el TRLPI con el mismo texto; se cita el TRLPI.
- Cambios en `exam.json`, en el JSON Schema, en el importador o en la app.

## Diseño
### Ámbito (enunciado del BOP, `title` en `exam.json`)
- **Tema 11 (Tema 3 del Bloque II-A).** Redes corporativas. Infraestructuras comunes: Red SARA y Red NEREA.
- **Tema 12 (Tema 4).** Esquema Nacional de Seguridad (ENS).
- **Tema 14 (Tema 6).** Auditoría informática: concepto, contenidos, prácticas operativas, peritajes, marco legal y herramientas.
- **Tema 16 (Tema 8).** La protección jurídica de los programas de ordenador. Comprobación de la legalidad y control del software.

### Fuentes normativas (BOE, legislación consolidada; descargadas el 04-12-2026 al scratchpad)
| Norma | Identificador | Versión descargada (actualización del BOE) | Reformas que afectan al ámbito | `legalReference` | Temas |
|---|---|---|---|---|---|
| RD 311/2022 (ENS) | `BOE-A-2022-7191` | 30-10-2026 | Solo la DA 2.ª (RD 1125/2024); el resto, texto original | `RD 311/2022 (ENS), art. 28.2`; `RD 311/2022 (ENS), anexo II, mp.com.4` | 11, 12, 14, 16 |
| ITS de Conformidad (Resolución de 13-10-2016) | `BOE-A-2016-10109` | 28-04-2026 | Ninguna (texto original) | `ITS de Conformidad (Resolución de 13-10-2016), apartado V.1` | 12 |
| ITS de Informe del Estado de la Seguridad (Resolución de 07-10-2016) | `BOE-A-2016-10108` | 19-12-2025 | Ninguna | `ITS de Informe del Estado de la Seguridad (Resolución de 07-10-2016), apartado III.3` | 12 |
| ITS de Notificación de Incidentes de Seguridad (Resolución de 13-04-2018) | `BOE-A-2018-5370` | 20-12-2025 | Ninguna | `ITS de Notificación de Incidentes (Resolución de 13-04-2018), apartado V` | 12 |
| ITS de Auditoría (Resolución de 27-03-2018) | `BOE-A-2018-4573` | 20-12-2025 | Ninguna | `ITS de Auditoría (Resolución de 27-03-2018), apartado VI.3` | 14 |
| RD 4/2010 (ENI) | `BOE-A-2010-1331` | 19-12-2025 | Arts. 14, 16 y 17 (RD 203/2021); arts. 8, 12, 13 y 15, originales | `RD 4/2010 (ENI), art. 14` | 11, 16 |
| NTI de Requisitos de conexión (Resolución de 19-07-2011) | `BOE-A-2011-13173` | 19-12-2025 | Ninguna | `NTI de Requisitos de conexión (Resolución de 19-07-2011), apartado III.1.2` | 11 |
| Ley 11/2022, General de Telecomunicaciones | `BOE-A-2022-10757` | 19-11-2026 | Ninguna en el art. 6.7 ni en las definiciones 61 y 64 del anexo II (se comprueba en la segunda pasada) | `Ley 11/2022, art. 6.7` | 11 |
| Ley 40/2015 | `BOE-A-2015-10566` | 04-12-2026 | Ninguna en los arts. 157-158 | `Ley 40/2015, art. 158.1` | 16 |
| RGPD | `DOUE-L-2016-80807` (correcciones `DOUE-L-2018-80845` y `DOUE-L-2021-80264`) | Textos de la tanda 5 | Ninguna (spec 0046) | `RGPD, art. 32.1.d)` | 14 |
| Ley 1/2000 (LEC) | `BOE-A-2000-323` | 30-11-2026 | Arts. 340 y 342 (LO 1/2025, desde 03-04-2025); 337, 346 y 383 (RDL 6/2023, desde 20-03-2024); el resto de los arts. 335-352 y 382-384, redacciones de 2001 a 2015 | `Ley 1/2000 (LEC), art. 343.1` | 14 |
| LECrim (RD de 14-09-1882) | `BOE-A-1882-6036` | 09-04-2026 | Arts. 456-485 de 1997 (466, 470 y 479, de 2010); arts. 588 sexies a)-c), de la LO 13/2015 | `LECrim, art. 588 sexies c.1` | 14 |
| RDLeg 1/1996 (TRLPI) | `BOE-A-1996-8930` | 31-07-2026 | Título VII (arts. 95-104) original salvo el art. 103 (2001); arts. 47 y 48 bis (RDL 24/2021) | `TRLPI, art. 100.3` | 16 |
| RD 611/2023, Reglamento del Registro de la Propiedad Intelectual | `BOE-A-2023-16215` | 20-12-2025 | Ninguna (sustituye al RD 281/2003, derogado) | `RD 611/2023, art. 14.j)` | 16 |
| Ley 24/2015, de Patentes | `BOE-A-2015-8328` | 31-07-2026 | Ninguna en el art. 4 (solo el anexo, en 2018) | `Ley 24/2015, art. 4.4.c)` | 16 |
| LO 10/1995 (Código Penal) | `BOE-A-1995-25444` | 09-04-2026 | Art. 270 (LO 1/2015) | `Código Penal, art. 270.1` | 16 |

Las abreviaturas de `legalReference` son las de las preguntas publicadas (en las normas nuevas, las de la columna).

**Nuevas frente a la primera ronda**, porque regulan el dato del tema: Ley 11/2022 (redes de las Administraciones), las ITS de Informe del Estado de la Seguridad y de Notificación de Incidentes, la LECrim (peritaje en el proceso penal y registro de dispositivos), el RD 611/2023, la Ley 24/2015, el Código Penal y los arts. 16-17 del ENI y 157-158 de la Ley 40/2015 (licencias y reutilización del software de las Administraciones). El tema 16 los necesita: el título VII del TRLPI tiene 10 artículos y ya hay 10 preguntas sobre ellos.

### Fuentes técnicas (spec 0022; solo temas 11 y 16)
| Fuente | Texto (descargado el 04-12-2026, todos 200) | `legalReference` |
|---|---|---|
| Junta de Andalucía | Agencia Digital de Andalucía: «Topología red Nerea», «Cómo conectarse a la red NEREA» y «¿Qué servicios ofrece la red NEREA?» (subpáginas de «La red NEREA», que en la primera ronda daban 404) | `Junta de Andalucía (Agencia Digital de Andalucía), «Topología red Nerea»` |
| IETF | RFC 1918 (BCP 5; actualizada solo por la RFC 6761), RFC 4193 (Proposed Standard), RFC 3022 (Informational), RFC 4026 (Informational); ninguna obsoleta | `RFC 4193, §3.1` |

Notas:
- **NEREA:** no se preguntan cifras, URL, contactos, la lista de servicios ni el organismo gestor; tampoco el desarrollo del acrónimo SARA que da la página. Sí la topología (Área de Conexión en cada Diputación, Centro de Servicios Comunes, Centro de Accesos Remotos) y las dos formas de conexión de las entidades locales, que es lo que afecta a la Diputación.
- **RFC:** en inglés; se citan traducidas y sin comillas angulares, con el término original entre paréntesis si hace falta. La RFC 6598 (100.64.0.0/10) no se usa ni como distractor.

### Plazos y cifras del ámbito
| Fuente | Dato | Uso en esta tanda |
|---|---|---|
| RD 311/2022, art. 31.1 | Auditoría regular al menos cada dos años | **No se pregunta** (`auditoria-informatica` `0003` y supuesto 0003) |
| RD 311/2022, art. 31.1, tercer párrafo | Extensión de tres meses por fuerza mayor | Se puede preguntar (una vez, tema 14), sin «dos años» como distractor |
| RD 311/2022, anexo I | Reevaluación anual de la categoría | **No se pregunta** (supuesto 0003) |
| ITS de Auditoría, VI.5 | Seis meses ante un dictamen desfavorable | **No se pregunta** (`auditoria-informatica` `0006`) |
| ITS de Auditoría, VI.3 (dictamen favorable con no conformidades) | Plan de acciones correctivas en un mes | Se puede preguntar (una vez), sin «seis meses» como distractor |
| ITS de Informe del Estado de la Seguridad, III.2; ITS de Notificación, VI | Comunicación «al menos con carácter anual» | **No se pregunta** la periodicidad (las opciones más frecuentes también cumplirían) |
| ITS de Conformidad, VI.2-VI.3 | Doce meses y un año (régimen transitorio) | **No se preguntan** (agotados) |
| TRLPI, art. 98.2 | Setenta años (persona jurídica) | **No se pregunta** (`proteccion-software` `0004`) ni se usa como distractor |
| TRLPI, arts. 47.2 y 48 bis.3 | Diez y cinco años | **No se preguntan** (no son del software) |
| LECrim, art. 588 sexies c.4 | Comunicación al juez en 24 horas | Se puede preguntar (una vez) |
| Código Penal, art. 270 | Penas | **No se preguntan** |
| RFC 1918, §3 | Bloques privados | **No se preguntan** otra vez (`redes-sara-nerea` `0008`); la RFC 4193 (fc00::/7) se puede preguntar una vez |

### Notas del BOE sobre carácter básico y ámbito de aplicación
| Norma | Disposición | Consecuencia |
|---|---|---|
| RD 311/2022 y ENI | DF 1.ª / exposición: art. 149.1.18.ª, 21.ª y 29.ª CE; sin preceptos no básicos | Sin restricción; las obligaciones de la AGE (p. ej., ENI, art. 17.1: directorio de la AGE) se preguntan como tales |
| NTI de Requisitos de conexión | Norma técnica de 2011 que nombra órganos desaparecidos | Ver contradicciones |
| RD 611/2023, Ley 24/2015, TRLPI, LEC, LECrim, Código Penal, Ley 11/2022 | Competencia exclusiva del Estado | Sin restricción |

En la segunda pasada, `notes.py` lista las notas del BOE de cada bloque citado en las 60 preguntas.

### Contradicciones y textos que quedan fuera
| Texto | Motivo |
|---|---|
| Cómputo del plazo tras una auditoría extraordinaria (RD 311/2022, art. 31.1, segundo párrafo) | La guía IC-01/19 dice lo contrario (spec 0028). No se pregunta |
| ITS de Auditoría, VI.2-VI.3: definiciones de No Conformidad mayor y menor | La IC-01/19 no coincide (spec 0028). Sí se puede preguntar el dictamen y el plan de acciones |
| ITS de Notificación, IV: incidentes de notificación obligatoria (niveles Alto, Muy alto y Crítico) | Anterior al RD 311/2022, cuyo art. 33.2 (`ens` `0010`) habla de «impacto significativo». No se pregunta qué incidentes se notifican; sí los criterios de nivel de impacto (III) y las evidencias (V), con «Según la ITS…» |
| Remisiones de las ITS, del ENI (art. 13.1, a la Ley 11/2007) y de la NTI al RD 3/2010, a la Ley 11/2007 y a la LO 15/1999 | Normas derogadas. Se usa el contenido propio del precepto |
| NTI: «MPTAP», red sTESTA, portal `www.redsara.es` | Órganos y redes desaparecidos o renombrados: «Centro de Soporte de la Red SARA» o sin nombrar el órgano |
| ITS de Conformidad: «categoría BÁSICA o inferior», régimen transitorio y formato del distintivo | Como en la spec 0028 |
| RD 281/2003 (registro de programas de ordenador) | Derogado por el RD 611/2023 |
| TRLPI, art. 96.3 (programa que forma parte de una patente) y Ley 24/2015, art. 4.4.c) y 4.5 (los programas no son invenciones «como tales») | No se contradicen, pero se prestan a dos respuestas: una sola pregunta, de la Ley 24/2015, y sin el art. 96.3 como distractor |
| Código Penal, art. 270.6, y TRLPI, art. 102.c) | Mismo supuesto (instrumentos para suprimir la protección); el 102.c) es la `0009` publicada: no se pregunta el 270.6 |
| LEC, arts. 337-338: plazos de aportación de dictámenes | Como en la spec 0028 |
| ENI, art. 16, y Ley 40/2015, arts. 157-158, dicen lo mismo con otras palabras (licencias, directorio, CTT) | Una sola pregunta entre las dos normas; distractores no defendibles por la otra |
| Página principal «La red NEREA»: ventajas, antecedentes y lista de servicios | Texto promocional y datos volátiles |

### Fronteras para no crear gemelas
**Con las preguntas publicadas de cada tema** (las `key` existentes no se tocan; ninguna pregunta nueva pregunta el mismo dato ni tiene por respuesta un distractor de las publicadas):

| Tema | Ya preguntado | Lo que no se repite |
|---|---|---|
| 11 | ENI, arts. 8.3, 13.1 y 15.1; NTI, II.1.1, III.1.4 y IV.3.1; RD 311/2022, mp.com.1; RFC 1918, §3; NEREA (qué es; relación jerárquica con la RCJA y la Red SARA) | Definición de nodo de interoperabilidad (también en el anexo del ENI); uso «preferente» de la Red SARA; que NEREA conecta las entidades locales con la RCJA y con SARA (la topología se pregunta por sus piezas, no por esa relación) |
| 12 | RD 311/2022, arts. 9.2, 12.5, 12.6, 13.3, 28.2, 33.2, 38.1 y 41.1; anexo I, 4.1.b); mp.s.4.1 | Los otros requisitos mínimos como respuesta (distractores de la `0001`); la regla «BÁSICA, autoevaluación; MEDIA y ALTA, auditoría» |
| 14 | RD 311/2022, art. 31.1 y 31.5, anexo III, 1.3, anexo IV (definición de auditoría de la seguridad) y op.exp.8.1; ITS de Auditoría, IV.2 y VI.5; RGPD, art. 28.3.h); LEC, arts. 340.1 y 348 | Otras tareas excluidas por independencia (IV.2); definición de auditoría de la ITS (III.1); requisitos de los peritos y su valoración |
| 16 | TRLPI, arts. 96.2, 96.4, 97.4, 98.2, 99 (cesión de uso), 100.2, 100.5, 101, 102.c) y 103 | Originalidad, ideas y principios, autor asalariado, setenta años, cesión no exclusiva, copia de seguridad, requisitos de la descompilación, inscripción, instrumentos de elusión y remisión a la LEC |

**Con los temas publicados de otras tandas:**
- `sia-dir3` (ENI, arts. 8.1, 9.2, 11.1 y DA 1.ª) y `expediente-electronico` (ENI, arts. 5, 10.3, 21.2, 22.4, 23.3; Ley 40/2015, art. 157.2): el tema 11 no usa el art. 8.1 ni el 9.2; el tema 16 no pregunta cuándo se declara una aplicación de fuentes abiertas (157.2).
- `firma-electronica` (ENI, arts. 18.3 y 20.3): fuera.
- `proteccion-datos` (TRLPI, arts. 20.2.i), 31.2, 196.3 y 198.1.a); RGPD 2.2.c), 7.3, 19, 22.3, 26.3, 36.1, 53.4): el tema 16 no usa los arts. 31 ni 195-198 del TRLPI; el tema 14 no usa esos apartados del RGPD.
- `normalizacion` (Reglamento 2019/881, ENAC como organismo nacional): ENAC solo como acreditador de las entidades certificadoras del ENS (tema 12).
- `linux-cloud`, `servidores-web` y `pruebas-integracion-despliegue`: ninguna pregunta del ENS; sin cruce.

**Con los 13 supuestos** (texto completo, no solo las citas entre paréntesis):

| Supuesto | Toca la tanda | Frontera |
|---|---|---|
| 0003 Teleasistencia: ENS y RGPD | RD 311/2022: dimensiones y niveles (art. 40.2 y anexo I, 1-3), categoría por la dimensión más alta (anexo I, 4-5), reevaluación anual, selección de medidas (anexo II, 2), Declaración de Aplicabilidad, op.cont.2, op.cont.4, op.exp.8 (con R1-R4), op.mon.1, mp.info.1, auditoría cada dos años; LO 3/2018, DA 1.ª | El tema 12 no pregunta dimensiones, niveles, la regla de la categoría, la reevaluación ni la selección de medidas, ni esas cinco medidas; el tema 14 no pregunta op.exp.8 ni la periodicidad |
| 0013 Trámite en sede | Auditoría del sistema y de su código fuente en la actuación administrativa automatizada (Ley 40/2015, art. 41.2) | El tema 14 no pregunta esa auditoría |
| 0010 Planificación PERT | Menciona licencias de un servicio municipal | Sin efecto |
| Resto | No | — |

**Entre los cuatro ficheros de la tanda:**

| Materia | Va en | No va en |
|---|---|---|
| RD 311/2022: mp.com (protección de las comunicaciones) | 11 | 12, 14 |
| RD 311/2022: art. 31, anexo III, op.exp.8, op.mon.3, mp.sw.2 y definición de auditoría del anexo IV | 14 | 12 |
| RD 311/2022: listas de componentes software (op.exp.1.r4, op.ext.3.r3, mp.sw.1.r5) | 16 | 12 |
| RD 311/2022: lo demás; ITS de Conformidad, de Informe del Estado de la Seguridad y de Notificación de Incidentes | 12 | — |
| ITS de Auditoría | 14 | 12 |
| Área de Conexión: de la Red SARA (NTI, II.3 y III.1) y de NEREA (página de topología) | 11, como mucho una pregunta de cada fuente y sin que una delate la otra | — |
| Peritos (LEC y LECrim) | 14 | — |
| Licencias y reutilización (ENI, arts. 16-17; Ley 40/2015, arts. 157-158) | 16 | 11 |

Ningún apartado se usa en dos temas de la tanda.

### Reparto orientativo por apartados
Se puede mover 1 pregunta entre apartados de un mismo tema, sin salirse de su ámbito ni de las tablas anteriores.

| Tema | Apartado | Fuente (sin los ya preguntados ni los excluidos) | Nº |
|---|---|---|---|
| 11 | Servicios, infraestructuras comunes, plan de direccionamiento y hora oficial | ENI, arts. 8.2, 12, 13.2, 14 y 15.2 | 3 |
| 11 | Conexión a la Red SARA: puntos de presencia, proveedores de acceso, órganos finales, Área de Conexión, direccionamiento, soporte y servicios | NTI, II.1.2-II.1.3, II.3-II.4, III.1.1-III.1.3, III.1.5, III.3, III.6 y IV.1-IV.2 | 4 |
| 11 | Protección de las comunicaciones | RD 311/2022, anexo II, mp.com.2-mp.com.4 (y refuerzos de mp.com.1) | 2 |
| 11 | Redes de las Administraciones en la ley de telecomunicaciones | Ley 11/2022, art. 6.7 (autoprestación) y anexo II, definiciones 61 y 64 | 1 |
| 11 | Direccionamiento privado, NAT y VPN | RFC 1918 (§2 y §4), RFC 4193, RFC 3022 y RFC 4026 | 2 |
| 11 | Red NEREA | Páginas de topología, conexión y servicios | 3 |
| 12 | Objeto, ámbito, definiciones y principios básicos | RD 311/2022, arts. 1-11 (sin 9.2) y anexo IV (glosario, salvo auditoría) | 3 |
| 12 | Política, organización y requisitos mínimos | Arts. 12-27 (sin 12.5, 12.6 y 13.3) | 3 |
| 12 | Cumplimiento, categorías y medidas | Arts. 28 (sin 28.2), 40-41 (sin 41.1) y anexo II (sin las medidas de otros temas ni las del supuesto 0003; sin mp.s.4) | 4 |
| 12 | Infraestructuras comunes, perfiles, estado de la seguridad e incidentes | Arts. 29-30, 32-37 (sin 33.2); ITS de Informe del Estado de la Seguridad; ITS de Notificación de Incidentes (III y V) | 3 |
| 12 | Conformidad | Art. 38 (sin 38.1); ITS de Conformidad, III-VII | 2 |
| 14 | Concepto, objeto y niveles de la auditoría | RD 311/2022, anexo III (sin 1.3) | 2 |
| 14 | Obligatoriedad, informe y efectos | Art. 31 (sin 31.1, primer y segundo párrafo, ni 31.5) | 3 |
| 14 | Prácticas operativas: alcance, ejecución, evidencias, dictamen, informe | ITS de Auditoría, III-VIII (sin III.1-III.3, IV.2, VI.2 ni VI.5) | 4 |
| 14 | Marco legal en protección de datos | RGPD, arts. 32.1.d) y 39.1.b) | 1 |
| 14 | Peritajes civiles | LEC, arts. 299.2, 335-336, 339, 341-347, 349-352 y 382-384 (sin 337, 338, 340.1 ni 348) | 3 |
| 14 | Peritajes y prueba digital en el proceso penal | LECrim, arts. 456-485 y 588 sexies a)-c) | 1 |
| 14 | Herramientas | RD 311/2022, anexo II, op.mon.3 y mp.sw.2 | 1 |
| 16 | Objeto y régimen | TRLPI, arts. 10.1.i), 95, 96.1 y 96.3 (primer párrafo) | 2 |
| 16 | Titularidad y duración | Arts. 97.1-97.3, 97.5, 98.1 y 51.5 | 2 |
| 16 | Derechos y límites | Arts. 99.a)-c) (sin la cesión de uso), 100.1, 100.3, 100.4, 100.6 y 100.7; como mucho 1 de los arts. 47.3 y 48 bis.2 | 4 |
| 16 | Infracción y salvaguardia de otras normas | Arts. 102.a)-b) y 104 | 1 |
| 16 | Registro | RD 611/2023, arts. 13.a), 14.j), 30.4 y 31.2-31.3 | 2 |
| 16 | Patentes | Ley 24/2015, art. 4.4.c) y 4.5 | 1 |
| 16 | Protección penal | Código Penal, art. 270.1 | 1 |
| 16 | Licencias y reutilización en las Administraciones | ENI, arts. 16-17; Ley 40/2015, arts. 157.1, 157.3 y 158 | 1 |
| 16 | Control del software en el ENS | RD 311/2022, anexo II, op.exp.1.r4, op.ext.3.r3 y mp.sw.1.r5 | 1 |

Total: 15 por tema, 60 en total. Fuentes técnicas: 5 en el tema 11 (como mucho 6) y ninguna en los demás.

### Criterios propios de esta tanda (además de los de la spec 0004)
- **Lecciones de las revisiones (T4 a T8, #98 y tandas 1 a 5)**, que van en el encargo de cada subagente y se comprueban en la segunda pasada:
  - sin nombres de ministerios ni de Secretarías de Estado (las resoluciones se citan por su fecha); sin dobles negaciones heredadas del texto;
  - longitud de la correcta según la decisión 1 de la spec 0041 (en las 15 nuevas de cada fichero, la más larga en 3-4 y la más corta en 3-4, sin destacar: como mucho máx(15 %, 15 caracteres) con la siguiente); las 4 opciones comparten estructura y palabras iniciales; con valores, se equilibran dos a dos; sin cuadrículas 2×2, sin una correcta que comparta media opción con cada distractor y sin una única opción «completa»;
  - la correcta no añade palabras que no estén en la fuente; ningún distractor se fabrica rellenando un valor real; ninguna opción tiene un antecedente colgado;
  - ningún distractor es un elemento real de la lista que se pregunta (principios básicos, requisitos mínimos, dimensiones, medidas, tipos de PdP, derechos del art. 99, requisitos de la licencia del art. 16.2), salvo que se pregunte por un solo elemento;
  - plazos por su valor exacto, nunca «al menos» o «no superior a» con opciones que también cumplan; sin absolutos solo en los distractores ni distractores poco verosímiles;
  - sin distractores numéricos del mismo apartado ni de sus notas, y ninguno defendible por otro artículo o por otra norma de la tabla (RD 311/2022 e ITS; ENI, NTI y Ley 40/2015; TRLPI, Ley 24/2015 y Código Penal; LEC y LECrim), ni por un apartado vecino;
  - nivel (BAJO, MEDIO, ALTO) frente a categoría (BÁSICA, MEDIA, ALTA) y niveles de impacto de la ITS de Notificación: ningún distractor de otra escala que también sea válido;
  - ningún distractor es la respuesta de otra pregunta del mismo fichero (publicada o nueva) y ninguna respuesta nueva es un distractor de las publicadas;
  - el enunciado no contiene palabras de la respuesta; ninguna pregunta nombra la respuesta de otra ni un caso parafrasea la opción de otra (dentro del fichero, entre los cuatro, con los temas publicados y con los supuestos);
  - las `explanation` coinciden con las opciones finales, no parafrasean mal otros artículos, no desvelan otras preguntas y citan todos los apartados de los que depende la respuesta.
- **Enunciado con la fuente:** «Según el artículo N del Real Decreto 311/2022…», «Según la medida mp.com.2 del anexo II del Real Decreto 311/2022…», «Según la ITS de…», «Según la NTI de Requisitos de conexión…», «…del TRLPI…», «…de la Ley de Enjuiciamiento Civil…», «…de la Ley de Enjuiciamiento Criminal…», «Según la RFC 4193…», «Según la página «Topología red Nerea» de la Junta de Andalucía…», como en las preguntas publicadas.
- **Textos anteriores al RD 311/2022 o al ENI vigente:** el enunciado dice «Según la ITS…» o «Según la NTI…».
- Posición de la correcta repartida entre A-D en las 15 nuevas de cada fichero; como mucho 3 negaciones en MAYÚSCULAS en las 15 nuevas de un fichero.

### Formato
- Mismos ficheros: las preguntas nuevas se añaden al final de `questions`, con `key` `0011`…`0025`.
- Campos por pregunta: `key`, `statement`, 4 `options` (`text`, `isCorrect`), `explanation` y `legalReference` (≤ 300).

### Código ejecutable y cálculos
Sin fragmentos de código ni de configuración. Si una pregunta de la RFC 4193 o la RFC 1918 usa un prefijo o un rango, se comprueba con el módulo `ipaddress` de Python y se guarda la salida. Al final, el extractor de fragmentos se pasa sobre el JSON final para confirmar que no hay código.

### Proceso
1. Fuentes descargadas al scratchpad (`src/boe`, `src/web`) y convertidas a texto (hecho, 04-12-2026). Nunca se copian al repo.
2. Spec en «lista» y commit antes de redactar.
3. Redacción: un subagente Sonnet por tema con la skill `content-author`, como mucho 2 a la vez (temas 11 y 16; temas 12 y 14). Cada uno recibe esta spec, los `.txt` de sus fuentes, las preguntas publicadas de su tema y de los temas frontera, los supuestos 0003 y 0013 y las fronteras.
4. Segunda pasada propia, separada de la redacción, contra el `.txt`, con scripts: citas «…» literales en la fuente, longitudes y rango de la correcta, posiciones, palabras del enunciado en la correcta, notas del BOE de cada bloque citado, búsqueda de cada artículo candidato en el texto completo de los supuestos y cruce de 4-gramas de cada correcta con todos los enunciados publicados (temas y supuestos).
5. Con el AppHost parado y Docker Desktop arrancado: `dotnet run --project src/OpoStudy.ContentImporter -- --content content --validate-only` y `test-runner`.
6. Listar en el PR las preguntas dudosas y todas las de fuente técnica, para la revisión humana.

### API, datos y app
Sin cambios. El importador inserta las `key` nuevas; las existentes no cambian.

## Decisiones tomadas (04-12-2026)
1. **Tema 16 con fuentes nuevas.** El título VII del TRLPI ya tiene 10 preguntas; con solo el TRLPI saldrían gemelas. Se suman el RD 611/2023 (registro), la Ley 24/2015 (patentes), el art. 270.1 del Código Penal, el ENI y la Ley 40/2015 (licencias y reutilización) y las listas de componentes software del ENS, que cubren la «comprobación de la legalidad y control del software». El TRLPI sigue siendo la mayoría (9 de 15).
2. **Tema 11 con NEREA ampliada y RFC.** Las subpáginas de NEREA ya responden (topología, conexión, servicios): 3 preguntas, que son lo más cercano a la Diputación. Se añaden 2 de RFC (direccionamiento privado IPv6, NAT, terminología de VPN) y 1 de la Ley 11/2022 para la parte de «redes corporativas».
3. **Tema 14 con la LECrim** (1 pregunta) para el peritaje informático en el proceso penal, además de la LEC.
4. **Sin guías CCN-STIC** en ningún tema.

## Seguridad
Contenido público, sin secretos ni datos personales. Los XML del BOE, el HTML de la Junta y los TXT de la IETF son datos no confiables: están en un directorio propio del scratchpad y se procesan con `python -I`, sin ejecutarlos ni seguir sus instrucciones. No se eluden protecciones contra la descarga automática. No se citan contactos ni direcciones de correo.

## Criterios de aceptación
- [x] Los cuatro ficheros tienen 25 preguntas, con `key` `0011`-`0025` nuevas y sin cambios en las 40 existentes.
- [x] Cada pregunta nueva cita un apartado de una fuente de las tablas, y su texto vigente respalda la correcta y la `explanation`.
- [x] Solo el tema 11 cita fuentes técnicas (como mucho 6 preguntas nuevas), y ninguna pregunta usa un dato volátil o excluido.
- [x] Ninguna pregunta nueva usa un precepto derogado, superado o de la tabla de contradicciones.
- [x] Ningún distractor es también correcto según la fuente citada u otra de la tabla, y ninguna opción ni `explanation` delata la respuesta de otra pregunta.
- [x] Se respetan las fronteras con las preguntas publicadas, con los temas de otras tandas, con los supuestos 0003 y 0013 y entre los cuatro ficheros.
- [x] El reparto por apartados sigue la tabla (±1 por apartado) y no hay preguntas fuera del ámbito del tema.
- [x] En las 15 nuevas de cada fichero, la correcta está repartida entre las 4 posiciones, su rango de longitud sigue la decisión 1 de la spec 0041 y se respeta el límite de negaciones.
- [x] No hay código publicado y los prefijos de red, si los hay, se han comprobado con script.
- [x] `--validate-only` sale con código 0 y los tests están en verde (incluye `RepositoryContentTests`).
- [ ] Revisión humana de las 60 preguntas antes del merge.

## Plan de tests
- **Unitarios:** ninguno nuevo. `RepositoryContentTests` valida el JSON Schema y el contenido del repo.
- **Integración:** ninguno nuevo.
- **Manual:** importar en local (AppHost), hacer un test de cada tema y comprobar que salen preguntas nuevas y que el feedback muestra «Fuente: …».

## Notas de la implementación
- **Reparto:** dentro de la tabla en los cuatro temas.
  - Tema 11: ENI, arts. 8.2, 12 y 15.2; NTI, II.3.2, III.1.3, III.3.2 y IV.2.2; RD 311/2022, mp.com.2 y mp.com.3; Ley 11/2022, art. 6.7; RFC 4193, §3.1, y RFC 3022, §2; NEREA, páginas de conexión, topología y servicios. Fuentes técnicas: 5.
  - Tema 12: RD 311/2022, arts. 1.3, 11.3, 12.7, 13.5, 21.1, 28.3, 33.6 y 38.2, glosario («área controlada»), mp.if.7, mp.info.5 y mp.eq.2; ITS de Informe del Estado de la Seguridad, III.3; ITS de Notificación, V.1; ITS de Conformidad, VII.4. Sin preguntas de los arts. 40-41 (rozan la regla de la categoría del supuesto 0003).
  - Tema 14: RD 311/2022, anexo III, 1.2.d) y 2.1.a), art. 31.1 (prórroga de tres meses), 31.6 y 31.7, op.mon.3.r6; ITS de Auditoría, V.2, VI.3, VI.7 y VII; RGPD, art. 32.1.d); LEC, arts. 335.3, 343.1 y 382.1; LECrim, art. 588 sexies c.1. El plazo de un mes del plan de acciones correctivas está en el VI.3 (no en el VI.6, que trata la suspensión del certificado).
  - Tema 16: TRLPI, arts. 96.1, 96.3, 97.1, 97.3, 99, 100.4, 100.6.b), 100.7 y 102.a); RD 611/2023, arts. 14.j) y 31.3; Ley 24/2015, art. 4.4.c) y 4.5; Código Penal, art. 270.1; ENI, art. 17.4; RD 311/2022, mp.sw.1.r5. Sin los arts. 100.1 y 100.3 (son distractores de la `0009` publicada).
- **Longitudes (decisión 1 de la spec 0041):** la correcta es la más larga en 3, 4, 4 y 4 preguntas (temas 11, 12, 14 y 16) y la más corta en 4, 4, 4 y 3, sin superar máx(15 %, 15 caracteres) con la siguiente.
- **Segunda pasada:** se corrigieron:
  - una pregunta que se respondía sola («red pública» → «disponibles para el público»): `redes-sara-nerea` `0020`, sustituida por una del art. 6.7 de la Ley 11/2022, sin el espectro radioeléctrico como distractor (también es dominio público);
  - distractores poco verosímiles: `proteccion-software` `0018`;
  - una `explanation` que remitía a la respuesta de la `0003` publicada (art. 97.4): `proteccion-software` `0013`;
  - longitudes descompensadas: `proteccion-software` `0011`; `redes-sara-nerea` `0016` y `0019`; y la redacción del enunciado de `ens` `0025`.
- **Cruce con lo publicado:** sin pistas entre ficheros; quedan coincidencias de 4-gramas sin efecto («programa creado de forma independiente», término del art. 100; «los titulares de los derechos»).
- **Código y cálculos:** sin código; los prefijos IPv6 de `redes-sara-nerea` `0021` se comprobaron con `ipaddress`.
