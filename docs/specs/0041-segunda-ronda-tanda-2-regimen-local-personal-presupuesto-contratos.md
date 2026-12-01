# 0041 — Contenido, 2.ª ronda, tanda 2: régimen local, personal, presupuesto y contratos (temas 5 a 8)

- **Issue:** #120 (sub-issue de #97)
- **Milestone:** v0.6.0
- **Estado:** implementada

> Segunda tanda de la segunda ronda de preguntas (plan completo en la spec 0040). Solo contenido: sin cambios de código, de esquema ni de modelo.
> Reglas canónicas: formato en la spec 0003, criterios de calidad y proceso en la spec 0004. Modelos: spec 0040 (tanda 1 de esta ronda) y spec 0023 (ámbito de estos temas en la v0.4.0). Procedimiento: skill `content-author`.

## Objetivo
Llevar a 25 preguntas los temas 5 a 8 (60 preguntas nuevas), redactadas y verificadas contra el texto consolidado del BOE. Con esta tanda, el Bloque I (materias comunes) llega a 200 preguntas: 25 por tema, el banco del que sale el primer ejercicio del simulacro (55 preguntas).

## Recuento actual (`topics/*.json`, 01-12-2026)
460 preguntas: los temas 1 a 4, 25 cada uno; los temas 5 a 8, 10 cada uno (`0001`-`0010`). Tras esta tanda: 520.

## Alcance
**Incluye:**
- `topics/regimen-local.json`, `topics/personal-entidades-locales.json`, `topics/presupuesto-local.json` y `topics/contratos-sector-publico.json`: 15 preguntas nuevas cada uno (`0011`-`0025`).
- Erratas pendientes de la tanda 1 (ver «Decisiones tomadas», punto 2).

**No incluye:**
- Preguntas de otros temas (tandas 3 a 10).
- Normativa autonómica (LAULA, Ley 5/2023 de Función Pública de Andalucía): los enunciados citan solo la CE y la legislación estatal.
- Tema 5: régimen de los municipios de gran población (Título X de la Ley 7/1985), información y participación ciudadana (arts. 69-72), entidades distintas del municipio, la provincia y la isla (arts. 42-45), régimen jurídico de actos y acuerdos (arts. 48-68).
- Tema 6: carrera y retribuciones (TREBEP, Título III, capítulos II y III), provisión de puestos y movilidad (arts. 78-84), régimen disciplinario (arts. 93-98), negociación colectiva y permisos (arts. 31-46 y 48-49).
- Tema 7: tributos locales, endeudamiento, tesorería y contabilidad (salvo la cuenta general), Instrucción de contabilidad y órdenes de estructura presupuestaria.
- Tema 8: preparación, adjudicación, efectos y extinción de los contratos (Libros II a IV de la LCSP) y sus disposiciones adicionales, como la DA 2.ª (órgano de contratación en las entidades locales).
- Cambios en `exam.json`, en el JSON Schema, en el importador o en la app.

## Diseño
### Ámbito (enunciado del BOP, `title` en `exam.json`)
- **Tema 5.** Régimen local español: principios constitucionales y Ley 7/1985. Organización y competencias provinciales y municipales. CE, arts. 137-142; Ley 7/1985, arts. 1-41 y 46 (régimen de sesiones del Pleno, por ser organización del órgano).
- **Tema 6.** Personal al servicio de las entidades locales: función pública local, selección, situaciones administrativas, derechos y deberes. Ley 7/1985, arts. 89-104 bis; TREBEP, arts. 8-13, 14-15, 47, 50, 52-63 y 85-92; TRRL, arts. 167 y 169.
- **Tema 7.** El presupuesto de las entidades locales: elaboración, aprobación, ejecución, control y fiscalización. TRLRHL, arts. 162-193, 212 y 213-223; RD 500/1990; RD 424/2017.
- **Tema 8.** Ley de Contratos del Sector Público: objeto, ámbito de aplicación y tipos contractuales. Ley 9/2017, arts. 1-27 (Título preliminar).

### Fuentes (BOE, legislación consolidada; descargadas el 01-12-2026 al scratchpad)
| Norma | Identificador | Versión descargada (actualización del BOE) | Reformas recientes que afectan al ámbito | `legalReference` |
|---|---|---|---|---|
| Constitución Española | `BOE-A-1978-31229` | 04-11-2026 | Ninguna en los arts. 137-142 | `CE, art. 141.2` |
| Ley 7/1985, Reguladora de las Bases del Régimen Local | `BOE-A-1985-5392` | 05-10-2026 | Art. 25.2.p) (RDL 7/2026, convalidado el 26-03-2026) y 25.2.q) (Ley 4/2026), desde 23-10-2026; art. 92 bis.6 (RDL 13/2026, convalidado el 18-06-2026), desde 04-06-2026; arts. 13, 16, 17 y 28 (RDL 6/2023), desde 21-12-2023; art. 46.3 (sesiones a distancia), desde 02-04-2020 | `Ley 7/1985, art. 46.2.a)` |
| RDLeg 781/1986, texto refundido de Régimen Local (TRRL) | `BOE-A-1986-9865` | 17-12-2025 | Art. 172 (2024), fuera del ámbito | `RDLeg 781/1986, art. 167.2` |
| RDLeg 5/2015, TREBEP | `BOE-A-2015-11719` | 25-11-2026 | **Arts. 48 y 49 (permisos), por el RDL 42/2026, de 24-11-2026, pendiente de convalidación**; art. 7 (2025); art. 89 (LO 2/2024), desde 22-08-2024; arts. 14, 53 y 95 (2023); arts. 10 y 11 (Ley 20/2021) | `TREBEP, art. 10.1` |
| RDLeg 2/2004, TRLRHL | `BOE-A-2004-4214` | 01-12-2026 | Solo en tributos (arts. 20, 24, 72, 74, 103, 107) y DA 16.ª, fuera del ámbito. En el ámbito, art. 212 (desde 01-01-2021) | `TRLRHL, art. 177.5` |
| RD 500/1990, presupuestos de las entidades locales | `BOE-A-1990-9664` | 27-03-2026 | Ninguna (solo la corrección de errores de 1990) | `RD 500/1990, art. 67` |
| RD 424/2017, control interno en el sector público local | `BOE-A-2017-5192` | 19-12-2025 | Ninguna desde su entrada en vigor (01-07-2018) | `RD 424/2017, art. 17` |
| Ley 9/2017, de Contratos del Sector Público | `BOE-A-2017-12902` | 01-12-2026 | Arts. 20-23 (umbrales, Orden HAC/1517/2025), desde 01-01-2026; arts. 201, 211 y 212, desde 19-11-2026, y DA 4.ª, 58.ª-60.ª, fuera del ámbito | `Ley 9/2017, art. 13.1` |

Los ocho identificadores ya están en la sección 1.4 de la skill `content-author`.

### Importes y umbrales vigentes
| Norma | Dato | Valor vigente (01-12-2026) | Uso en esta tanda |
|---|---|---|---|
| LCSP, art. 20.1 y 23.1.a) | Umbral SARA de obras y concesiones | 5.404.000 € | **No se pregunta** (ni como distractor): se revisa cada dos años por orden ministerial; el próximo cambio se espera el 01-01-2028 |
| LCSP, arts. 21.1.b), 22.1.b) y 23.1.b) | Umbral SARA de suministros y servicios (entidades distintas de la AGE) | 216.000 € | No se pregunta, por el mismo motivo |
| LCSP, arts. 21.1.a) y 22.1.a) | Umbral para la AGE | 140.000 € | No se pregunta: además de cambiar, **no es básico** (DF 1.ª.3) |
| LCSP, art. 22.1.c) | Servicios sociales y otros del anexo IV | 750.000 € | Se puede preguntar: las órdenes de 2017-2025 no lo han cambiado |
| LCSP, arts. 20.2, 21.2 y 22.2 | Lotes exceptuables de la regulación armonizada | Valor estimado inferior a 1.000.000 € (obras) u 80.000 € (suministros y servicios), y como máximo el 20 por 100 del valor acumulado | Se puede preguntar (texto original de 2017) |
| TRLRHL, art. 174.3 | Gastos plurianuales | Hasta 4 ejercicios; 70, 60 y 50 por ciento | Se puede preguntar (texto de 2004) |
| TRLRHL, art. 177.5 | Operaciones de crédito para gastos corrientes urgentes | 5 por ciento de los recursos corrientes; carga financiera hasta el 25 por ciento | Se puede preguntar |
| TRLRHL, art. 212 | Cuenta general | Rendición antes del 15 de mayo; informe de la Comisión Especial antes del 1 de junio; exposición 15 días; Pleno antes del 1 de octubre | Una pregunta como mucho, sin «15 de octubre» ni «15 días» como distractor (son respuestas de `0001`, `0002` y `0010` del tema 7) |
| Ley 7/1985, art. 46.2.a) | Sesiones ordinarias del Pleno | Mensual en municipios de más de 20.000 habitantes y en las Diputaciones; bimestral entre 5.001 y 20.000; trimestral hasta 5.000 | Se puede preguntar |

### Notas del BOE sobre sentencias del TC y carácter básico
Revisadas con script en los `.txt` de las ocho normas (notas «Sentencia», «nulo», «inconstitucional», «carácter básico», «interpretado») y en las disposiciones finales sobre títulos competenciales:

| Precepto | Nota del BOE o disposición | Consecuencia |
|---|---|---|
| Ley 7/1985, arts. 2.2 y 25.3 | No inconstitucionales, interpretados (STC 214/1989) | No se preguntan |
| Ley 7/1985, art. 4.2 (inciso), art. 5 | Nulidad del inciso; nulo si se interpreta según el FJ 5 (STC 214/1989) | No se preguntan |
| Ley 7/1985, art. 20.1.c) y 20.2 | Incisos nulos (STC 214/1989) | Del art. 20, solo 20.1.a), b) (ya preguntado), d) y e) |
| Ley 7/1985, art. 26.2 | Incisos nulos (STC 111/2016) | No se pregunta |
| Ley 7/1985, art. 32.2 | Incisos nulos (STC 214/1989) | Del art. 32, solo 32.1 |
| Ley 7/1985, art. 36.1.g) y 36.2.a), párrafo segundo | Interpretados (STC 111/2016) | No se preguntan |
| Ley 7/1985, arts. 45.2.b), 48, 57 bis, 104 bis.3-4, 126.2 y DA 16.ª | No básico, nulos o fuera del ámbito | No se preguntan ni se usan como distractor |
| TRRL, DF 7.ª | En el Título VII (personal) solo son básicos los arts. 151.a), 167 y 169 (redacción de la Ley 53/2002) | Del TRRL, solo los arts. 167 y 169, como mucho 1 pregunta |
| TREBEP, DF 4.ª | Los capítulos II y III del Título III (salvo el art. 25.2) y el capítulo III del Título V surten efecto con las leyes de función pública | Fuera del ámbito (carrera, retribuciones, provisión) |
| TREBEP, DF 1.ª | Todo el Estatuto es básico (art. 149.1.18.ª, 7.ª y 13.ª CE) | Sin preceptos excluidos |
| TRLRHL | Sentencias solo sobre tributos (arts. 107 y 110) y desestimación sobre los arts. 213 y 218 (STC 44/2017) | Los arts. 213 y 218 se pueden preguntar |
| RD 424/2017 | Conflicto desestimado sobre el art. 1.2 (STC 79/2018) | Sin preceptos excluidos |
| RD 500/1990 | Sin notas | — |
| LCSP, DF 1.ª.3 | No básicos, en el ámbito: arts. 21.1.a) y 22.1.a) (umbrales de la AGE). Sentencias de la STC 68/2021 solo fuera del ámbito (arts. 41, 46, 52, 58, 72, 80, 82, 122 y siguientes) | Ver «Importes y umbrales» |

En la segunda pasada, un script lista las notas de cada artículo citado en las 60 preguntas para comprobar que ninguna cae en esta tabla.

### Contradicciones y textos que quedan fuera
| Texto | Motivo |
|---|---|
| LCSP, umbrales bienales (arts. 20.1, 21.1, 22.1.a)-b), 23.1) | Cambian cada dos años (ver «Importes y umbrales») |
| TREBEP, arts. 48 y 49 (permisos) | Reformados por el RDL 42/2026 (24-11-2026), pendiente de convalidación en el Congreso (CE, art. 86.2): si no se convalida, vuelve el texto anterior |
| Ley 7/1985, art. 25.2 (lista de materias) | Las letras p) y q) son de 2026 y la lista puede seguir creciendo. Sin preguntas de «cuál NO está en la lista»; del art. 25, solo 25.1, 25.4 y 25.5 |
| TRLRHL, art. 174.2.b) | Remite al RDLeg 2/2000, derogado. No se pregunta su texto |
| TRLRHL, art. 179.2 («grupos de función») | La estructura vigente usa «áreas de gasto» (orden ministerial fuera del ámbito). Se pregunta solo el texto literal del TRLRHL |
| RD 500/1990 frente al TRLRHL | El RD 500/1990 desarrolla la Ley 39/1988, refundida en el TRLRHL. Si los dos regulan lo mismo, se cita el TRLRHL; el RD 500/1990, solo para lo que el TRLRHL no detalla (tipos de modificación, fases del gasto, acumulación de fases) |
| TRLRHL, arts. 213-222, frente al RD 424/2017 | Se cita la norma que contiene el dato literal y no se mezclan en una pregunta |
| Ley 7/1985 frente al TREBEP (selección, clases de personal) | Igual que en la spec 0023: se cita la norma que contiene el dato literal |
| TRRL, art. 134 (promoción interna hasta el 50 por 100) | No es básico y lo desplazan el TREBEP y la ley autonómica. No se pregunta |
| Ley 7/1985, art. 92 bis.6 | Reformado en 2026; no aporta al ámbito. No se pregunta |

### Fronteras para no crear gemelas
**Con las preguntas publicadas de cada tema** (las `key` existentes no se tocan y ninguna pregunta nueva pregunta el mismo dato ni la misma lista):

| Tema | Ya preguntado | Lo que no se repite |
|---|---|---|
| 5 | CE, arts. 140 (Alcaldes) y 141.1; Ley 7/1985, arts. 4.1, 20.1.b), 22.2.d), 26.1.c), 27.1, 33.2.d), 35.1 y 36.1.b) | El art. 140 entero (concejales, concejo abierto); el art. 23.1 (Junta de Gobierno Local, «un tercio», gemela de `0010`); otras letras de los arts. 22.2 y 33.2 (misma lista que `0005` y `0008`); como mucho 1 pregunta del art. 26.1, sin el tramo de 20.000 |
| 6 | TREBEP, arts. 8.2, 15, 54.3, 56.1.c), 59.1, 61.8, 89.2 y 90.1; Ley 7/1985, arts. 92 bis.2 y 104.2 | Otras letras del art. 56.1 (misma lista que `0004`); el art. 8.2; los derechos colectivos del art. 15; la excedencia por interés particular |
| 7 | TRLRHL, arts. 168.4, 169.1, 169.6, 177.1, 179.2, 191.3 y 223.2; RD 500/1990, art. 54.1; RD 424/2017, arts. 3.1 y 4.3 | El art. 213 (función interventora y control financiero, gemela de `0008`); la definición del crédito extraordinario o del suplemento de crédito en espejo de `0006`; como mucho 1 definición de fase del gasto (`0004` ya define la autorización) |
| 8 | Ley 9/2017, arts. 1.3, 3.1.h), 3.2.a), 6.1.a), 11.1, 14.4, 16.3.b), 17, 18.1.a) y 25.1.a) | Otras letras de los arts. 3.1 y 3.2 (misma lista que `0002` y `0003`); otros apartados del art. 11 con la mecánica de `0004`; el riesgo operacional de la concesión de obras |

**Con la tanda 1 y otros temas publicados:**
- `constitucion` `0023` pregunta qué título regula los municipios, las provincias y las Comunidades Autónomas y su autonomía. El tema 5 no pregunta el art. 137 como enumeración de entidades ni «qué título».
- `lpac-acto-administrativo` `0020` (Ley 39/2015, art. 41.4) cita el Padrón Municipal y el INE. Las preguntas del padrón (Ley 7/1985, arts. 15-17) no tratan la consulta del domicilio por la Administración.
- `lpac-interesados-actividad` `0007` usa la Ley 7/1985 como distractor del art. 13.d): sin efecto en esta tanda.
- Ningún otro tema publicado cita la Ley 7/1985, el TREBEP, el TRLRHL, el RD 500/1990, el RD 424/2017, la LCSP ni el TRRL (comprobado por script).

**Con los temas de tandas posteriores** (para no dejarles gemelas):
- Tema 40 (`prevencion-igualdad`, tanda 5): planes de igualdad (TREBEP, DA 7.ª) y permisos de conciliación quedan para él.
- Tema 39 (`transparencia-proteccion-datos`, tanda 5): la publicidad activa de presupuestos y contratos (Ley 19/2013) queda para él; el tema 7 solo pregunta la publicación del TRLRHL.
- Tema 37 (`factura-electronica`, tanda 4): el registro contable de facturas (Ley 25/2013) queda para él.

**Con los 13 supuestos:**

| Supuesto | Toca los temas 5 a 8 | Frontera |
|---|---|---|
| 0003 Teleasistencia, ENS y RGPD | Cita la Ley 7/1985, art. 36.1, como fuente de la competencia de la Diputación | Ninguna pregunta cuya respuesta sea que la competencia de la Diputación sale del art. 36.1 en general |
| 0002 Plan provincial de obras y servicios (SQL) | El contexto es el plan provincial de cooperación (art. 36.2.a)), sin citarlo | Del art. 36.2.a) solo el párrafo primero, y sin parafrasear el enunciado del supuesto |
| 0012 Acceso a información pública (tipo test) | Una opción sobre los límites del acceso en la contratación pública (Ley 19/2013) | Sin efecto: el tema 8 no trata la transparencia de los contratos |
| 0007, 0008 y 0010 (tipo test) | No | — |
| 0001, 0004, 0005, 0006, 0009, 0011 y 0013 | No citan estas normas | — |

**Entre los cuatro ficheros de la tanda:**

| Materia | Va en | No va en |
|---|---|---|
| Atribuciones del Alcalde, del Presidente y del Pleno en materia de personal (arts. 21.1.g)-h), 22.2.i), 33.2.f), 34.1.g)-h)) | Ninguno (las dos preguntas acabarían siendo gemelas) | 5 y 6 |
| Plantillas y relaciones de puestos (Ley 7/1985, art. 90; TRRL, art. 126) | 6 (art. 90.1) | 5 y 7 |
| Aprobación del presupuesto por el Pleno (arts. 22.2.e) y 33.2.c)) | Ninguno: ya lo dan por supuesto `presupuesto-local` `0001` y `0002` | 5 y 7 |
| Fiscalización previa y contratos menores (TRLRHL, art. 219.1) | 7 | 8 (el art. 118 está fuera del ámbito) |
| Personal eventual (Ley 7/1985, arts. 104 y 104 bis; TREBEP, art. 12) | 6 | 5 |

### Reparto orientativo por artículos
Se puede mover 1 pregunta entre apartados de un mismo tema, sin salirse de su ámbito ni de las tablas anteriores.

| Tema | Apartado | Artículos (sin los ya preguntados ni los excluidos) | Nº |
|---|---|---|---|
| 5 | Principios constitucionales: gobierno de la provincia, agrupaciones de municipios, islas, haciendas locales | CE, arts. 141.2-141.4 y 142 | 2 |
| 5 | Entidades locales, clases de competencias | Ley 7/1985, arts. 1, 3 y 7 | 2 |
| 5 | Territorio y población: término municipal, alteración, padrón, vecinos | Arts. 12, 13, 15-18 | 2 |
| 5 | Organización municipal: órganos necesarios, atribuciones y delegaciones del Alcalde, sesiones del Pleno | Arts. 19, 20.1.a), d) y e), 21 (salvo personal), 22.4, 23.2-23.4, 24 y 46.2 | 3 |
| 5 | Competencias municipales: determinación por ley, servicios mínimos, dispensa, delegación | Arts. 25.1, 25.4, 25.5, 26.1 (un tramo distinto de 20.000), 26.3, 27.3 | 3 |
| 5 | Provincia: fines, órganos, Presidente, Vicepresidentes, competencias, cooperación | Arts. 31, 32.1, 34, 35.2-35.4, 36.1 (salvo b) y g)), 36.2 (salvo el párrafo segundo de a)) | 3 |
| 6 | Clases de personal y función pública local | TREBEP, arts. 9-13; Ley 7/1985, arts. 89, 90.1, 92, 92 bis.1, 104.1 y 104 bis.1-2; TRRL, arts. 167 y 169 (como mucho 1) | 4 |
| 6 | Selección, adquisición y pérdida de la condición de funcionario | TREBEP, arts. 55, 56.2-56.3, 57, 60, 61 (salvo 61.8), 62 y 63; Ley 7/1985, arts. 91 y 100 | 4 |
| 6 | Situaciones administrativas | TREBEP, arts. 85-88, 89 (salvo 89.2), 90.2-90.3, 91 y 92 | 3 |
| 6 | Derechos, deberes, jornada y vacaciones, código de conducta | TREBEP, arts. 14, 47, 50, 52, 53 y 54 (salvo 54.3) | 4 |
| 7 | Concepto, contenido, elaboración, aprobación y reclamaciones | TRLRHL, arts. 162-171 (salvo 168.4, 169.1 y 169.6) | 4 |
| 7 | Créditos y sus modificaciones | TRLRHL, arts. 172-182 (salvo 174.2.b), 177.1 y 179.2); RD 500/1990, art. 34 | 4 |
| 7 | Fases del gasto y ejecución del pago | RD 500/1990, arts. 52-68 (salvo 54.1; como mucho 1 definición); TRLRHL, arts. 185-187 | 2 |
| 7 | Liquidación y cuenta general | TRLRHL, arts. 191 (salvo 191.3), 192, 193 y 212 (como mucho 1) | 2 |
| 7 | Control y fiscalización | TRLRHL, arts. 214-220 y 223.1; RD 424/2017 (salvo 3.1 y 4.3) | 3 |
| 8 | Objeto y finalidad | Ley 9/2017, art. 1.1 | 1 |
| 8 | Ámbito subjetivo: contratos del sector público, poderes adjudicadores, otras entidades | Arts. 2, 3.3, 3.4 y 3.5 | 3 |
| 8 | Negocios y contratos excluidos | Arts. 4-10 y 11 (salvo 11.1), con mecánicas distintas | 3 |
| 8 | Tipos contractuales | Arts. 12-18 (salvo 14.4, 16.3.b), 17 y 18.1.a)) | 5 |
| 8 | Regulación armonizada | Arts. 19, 20.2, 21.2, 22.1.c) y 22.2 | 1 |
| 8 | Contratos administrativos y privados, jurisdicción | Arts. 24-27 (salvo 25.1.a)) | 2 |

Total: 15 por tema, 60 en total.

### Criterios propios de esta tanda (además de los de la spec 0004)
- **Lecciones de las revisiones (T4 a T8, #98 y tanda 1)**, que van en el encargo de cada subagente y se comprueban en la segunda pasada:
  - sin nombres de ministerios ni de Secretarías de Estado; sin dobles negaciones heredadas del texto;
  - longitud de la correcta según la decisión 1 (3-4 veces la más larga y 3-4 la más corta de 15, sin destacar); las 4 opciones comparten estructura y palabras iniciales; con valores, se equilibran dos a dos; sin cuadrículas 2×2 ni una única opción «completa»;
  - ningún distractor es un elemento real de la lista que se pregunta, salvo que se pregunte por un solo elemento;
  - umbrales y plazos por su valor exacto, nunca «al menos» o «no superior a» con opciones que también cumplan; sin absolutos («solo», «siempre») únicamente en los distractores;
  - sin distractores numéricos del mismo apartado ni de sus notas, y ninguno defendible por otro artículo;
  - ningún distractor es la respuesta de otra pregunta del mismo fichero (publicada o nueva);
  - el enunciado no contiene palabras de la respuesta; ninguna pregunta nombra la respuesta de otra ni un caso parafrasea la opción de otra (dentro del fichero, entre los cuatro, con los temas publicados y con los supuestos);
  - las `explanation` no parafrasean mal otros artículos, no desvelan otras preguntas y citan todos los apartados de los que depende la respuesta.
- **Tramos de población (temas 5 y 6):** los distractores son otros tramos reales del mismo artículo. Si los tramos son acumulativos (art. 26.1), se pregunta el tramo a partir del cual es obligatorio un servicio, nunca qué servicio presta un tramo alto (todos los de los tramos inferiores también serían correctos).
- **Tema 6:** cuando la Ley 7/1985 y el TREBEP regulan lo mismo, se cita la norma que contiene el dato literal, sin mezclarlas en una pregunta. Plazos iguales en artículos distintos (tres años en los arts. 10.4 y 70.1 del TREBEP): como mucho una pregunta.
- **Tema 7:** fechas y plazos solo del texto vigente; sin distractores que sean fechas respuesta de otra pregunta del fichero (15 de octubre, 1 de marzo, 15 días).
- **Enunciado con la norma:** «Según el artículo N de la Ley 7/1985…», «del TREBEP», «del TRLRHL», «del Real Decreto 500/1990», «del Real Decreto 424/2017», «de la Ley 9/2017», como en las preguntas publicadas.
- Posición de la correcta repartida entre A-D en las 15 nuevas de cada fichero; como mucho 3 negaciones en MAYÚSCULAS en las 15 nuevas de un fichero.

### Formato
- Mismos ficheros: las preguntas nuevas se añaden al final de `questions`, con `key` `0011`…`0025`.
- Campos por pregunta: `key`, `statement`, 4 `options` (`text`, `isCorrect`), `explanation` y `legalReference` (≤ 300).

### Código ejecutable y cálculos
Esta tanda no publica código: son temas legales. Al final, el extractor de fragmentos del scratchpad se pasa sobre el JSON final de los ficheros del diff para confirmar que no hay ninguno. Toda pregunta con un cálculo de plazo, fecha, porcentaje o importe (por ejemplo, art. 174.3 o 177.5 del TRLRHL) se rehace con script a partir del enunciado publicado y se guarda la salida.

### Proceso
1. Fuentes descargadas al scratchpad (`src/boe`) y convertidas a texto (hecho, 01-12-2026). Nunca se copian al repo.
2. Spec en «lista» y commit antes de redactar.
3. Redacción: un subagente Sonnet por tema con la skill `content-author`, como mucho 2 a la vez (temas 5 y 6; temas 7 y 8). Cada uno recibe esta spec, los `.txt` de sus normas, las preguntas publicadas de su tema y las fronteras.
4. Segunda pasada propia, separada de la redacción, contra el `.txt`, con scripts: citas «…» literales en la fuente, longitudes y rango de la correcta, posiciones, palabras del enunciado en la correcta, notas del BOE de cada artículo citado y cruce de opciones con todo el contenido publicado (temas y supuestos).
5. `dotnet run --project src/OpoStudy.ContentImporter -- --content content --validate-only` y `test-runner`, con Docker Desktop arrancado.
6. Listar en el PR las preguntas dudosas para la revisión humana.

### API, datos y app
Sin cambios. El importador inserta las `key` nuevas; las existentes no cambian (salvo la errata de `lpac-acto-administrativo` `0023`, que solo cambia el texto de una opción y la `explanation`).

## Decisiones tomadas (01-12-2026)
1. **Regla de longitud de la correcta (sustituye a «ni la más larga ni la más corta»).** En la tanda 1, con esa regla, las 50 nuevas quedaron en la 2.ª o 3.ª posición por longitud: quien lo sepa puede descartar dos opciones sin leerlas. En las 410 de la primera ronda, la correcta era la más larga en 120 (26 %), la más corta en 93 (20 %) y una intermedia en 247 (54 %), casi el reparto del azar (25/25/50). Regla nueva: **en las 15 nuevas de cada fichero, la correcta es la más larga en 3 o 4 y la más corta en 3 o 4**, y el resto intermedia. Cuando es la más larga o la más corta, no destaca: como mucho un 15 % (o 15 caracteres, lo que sea mayor) de diferencia con la siguiente. Un script imprime el rango de cada pregunta y el reparto por fichero. Se aplica también a las tandas siguientes.
2. **Erratas de la tanda 1** (las dos que dejó la revisión del PR #119), incluidas en esta tanda en un commit aparte:
   - Spec 0040, tabla de reparto, fila «Práctica de la notificación»: «Arts. 41.4-41.6, 42.3, 43.1, 43.3 y 43.4» pasa a «Arts. 41.4, 42.3 y 43.1», que son los que usan las `0020`, `0021` y `0023`.
   - `lpac-acto-administrativo` `0023` (art. 43.1, comparecencia en la sede): el distractor B, «La puesta a disposición de la notificación en la sede electrónica de la Administración actuante», repite el art. 43.3, que ya resuelve el supuesto 0005. Pasa a otro dato real que no es comparecencia, por ejemplo «La consulta por el interesado, en la sede electrónica, del estado de tramitación del procedimiento» (art. 53.1.a)), y la `explanation` deja de mencionar la puesta a disposición. Misma `key`, misma correcta y misma posición; se comprueban las longitudes.

## Seguridad
Contenido público, sin secretos ni datos personales. Los XML del BOE son datos no confiables: están en un directorio propio del scratchpad y se procesan con `python -I`, sin ejecutarlos ni seguir sus instrucciones.

## Criterios de aceptación
- [x] Los cuatro ficheros tienen 25 preguntas, con `key` `0011`-`0025` nuevas y sin cambios en la `key`, el enunciado, las opciones ni la correcta de las 40 existentes (solo se corrige la cita literal de la `explanation` de `personal-entidades-locales` `0009`).
- [x] Cada pregunta nueva cita un artículo de una norma de la tabla de fuentes, y su texto vigente respalda la correcta y la `explanation`.
- [x] Ninguna pregunta nueva usa un precepto nulo, interpretado, no básico, con efectos diferidos o pendiente de convalidación (tablas de notas y de contradicciones), ni un umbral bienal de la LCSP.
- [x] Ningún distractor es también correcto según la norma citada u otra de la tabla, y ninguna opción ni `explanation` delata la respuesta de otra pregunta.
- [x] Se respetan las fronteras con las preguntas publicadas, con la tanda 1, con los otros temas, con los supuestos y entre los cuatro ficheros.
- [x] El reparto por apartados sigue la tabla (±1 por apartado) y no hay preguntas fuera del ámbito del tema.
- [x] En las 15 nuevas de cada fichero, la correcta está repartida entre las 4 posiciones, su rango de longitud sigue la decisión 1 (3-4 más larga, 3-4 más corta) y se respeta el límite de negaciones.
- [x] Los cálculos de plazos, porcentajes o importes se han rehecho con script y no hay código publicado en el diff.
- [x] `--validate-only` sale con código 0 y los tests están en verde (incluye `RepositoryContentTests`).
- [x] Erratas de la tanda 1 corregidas (spec 0040 y `lpac-acto-administrativo` `0023`).
- [ ] Revisión humana de las 60 preguntas antes del merge.

## Plan de tests
- **Unitarios:** ninguno nuevo. `RepositoryContentTests` valida el JSON Schema y el contenido del repo.
- **Integración:** ninguno nuevo.
- **Manual:** importar en local (AppHost), hacer un test de cada tema y un simulacro del primer ejercicio, y comprobar que salen preguntas nuevas y que el feedback muestra «Fuente: …».

## Notas de la implementación
- **Reparto:** todo dentro de la tabla. Tema 5: el art. 7.3 sustituye al art. 1 (mismo apartado) y no hay pregunta del art. 26.1 (la tabla lo permitía, no lo exigía). Tema 6: ninguna del TRRL (era opcional). Tema 8: una sola definición pura de tipo contractual (art. 13.3); la calificación de la concesión de servicios va como caso (art. 15).
- **Longitudes (decisión 1):** en las 15 nuevas de cada fichero, la correcta es la más larga en 4, 3, 4 y 3 (temas 5 a 8) y la más corta en 4, 4, 3 y 4; el resto, intermedia o empatada (en las preguntas de cifras las cuatro opciones miden casi lo mismo). En ninguna de las extremas la diferencia con la siguiente supera máx(15 %, 15 caracteres).
- **Segunda pasada:** se retocaron distractores con «solo» que no tenía la correcta (tema 8, `0016` y `0020`), distractores poco verosímiles (tema 7, `0012`; tema 5, `0024`, que además rozaba el art. 36.1.f)), un distractor que pasaba a «contrato de obras» sin que el caso tuviera obras (tema 8, `0019`), una `explanation` que desvelaba la respuesta de `contratos-sector-publico` `0009` (tema 8, `0022`), `explanation` que no coincidían con las opciones (tema 5, `0022` y `0025`; tema 7, `0013`), palabras del enunciado en la correcta (tema 5, `0016`; tema 7, `0014`) y la cita literal del art. 15.c) del TREBEP en la `explanation` de la `0009` del tema 6 (ya publicada).
- **Cálculos:** `presupuesto-local` `0015` (art. 174.3: 50 % de 300.000 = 150.000 euros) y `0016` (art. 177.5: 5 % de 12.000.000 = 600.000 euros), rehechos con script desde el JSON publicado. No hay código publicado en el diff.
- **Revisión del PR #129 (ronda 1):** se corrigieron los dos hallazgos importantes y 11 de los 12 menores. Importantes: el distractor de `personal-entidades-locales` `0020` (la Administración que convoca la provisión coincidía en la práctica con la de destino) y `contratos-sector-publico` `0016`, rehecha con «Exige / No exige» para que las cuatro opciones compartan estructura. Menores:
  - distractores que rozaban otro apartado o eran demasiado obvios (tema 5: `0020`, art. 25.6; `0025`; `0013` y `0022`, con el enunciado acotado a la «enumeración» del art. 27.3);
  - «Dieciocho años» en `personal-entidades-locales` `0023`, sustituido por «Quince años»: «Catorce años» era la respuesta de `proteccion-datos` `0003`;
  - `personal-entidades-locales` `0018`, que pasa al art. 61.7 del TREBEP, porque su respuesta («oferta de empleo público») aparecía en el enunciado de la `0005`;
  - distractores de la `0016` del tema 6 que repetían los enunciados de la `0020` y la `0021`;
  - la doble negación de la `0021` del tema 6;
  - `explanation` que iban más allá del artículo (tema 6: `0014` y `0017`; tema 7: `0024`);
  - una fecha equivalente a otra en `presupuesto-local` `0011`.

  Se mantiene `contratos-sector-publico` `0017` (art. 11.2), que el reviewer considera aceptable. Los rangos de longitud siguen dentro de la decisión 1: más larga 3/4/3/3 y más corta 4/4/3/4.
- **Revisión del PR #129 (ronda 2):** listo para merge, con 3 menores. Se corrigen dos: la concordancia en la `explanation` de `personal-entidades-locales` `0020` y el distractor D de `regimen-local` `0022` («licencias de caza y pesca» se podía leer dentro del art. 27.3.b); pasa a «permisos de conducir», y la correcta queda intermedia: más corta 3/4/3/4). También se ajusta una cita de `presupuesto-local` `0011` a la mayúscula del BOE. Se mantiene la pareja «Exige / No exige» de `contratos-sector-publico` `0016`: la ronda 1 pidió esa estructura, y cualquier otra vuelve a dejar «solo» únicamente en los distractores o hace defendible una opción.
