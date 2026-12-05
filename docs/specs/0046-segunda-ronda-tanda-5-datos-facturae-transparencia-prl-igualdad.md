# 0046 — Contenido, 2.ª ronda, tanda 5: protección de datos, Facturae, transparencia, prevención e igualdad (temas 15, 38, 39 y 40)

- **Issue:** #123 (sub-issue de #97)
- **Milestone:** v0.8.0
- **Estado:** implementada

> Quinta tanda de la segunda ronda de preguntas (plan completo en la spec 0040). Solo contenido: sin cambios de código, de esquema ni de modelo.
> Reglas canónicas: formato en la spec 0003, criterios de calidad y proceso en la spec 0004, fuentes técnicas en la spec 0022. Modelos: spec 0045 (tanda 4 de esta ronda), spec 0041 (decisión 1, longitudes) y spec 0024 (primera ronda de los temas 15, 39 y 40). Procedimiento: skill `content-author`.

## Objetivo
Llevar a 25 preguntas los temas 15, 38, 39 y 40 (60 preguntas nuevas), redactadas y verificadas contra el texto consolidado del BOE, el texto del DOUE (RGPD) y, solo en el tema 38, los documentos técnicos de facturae.gob.es. Son los temas legales de los bloques II-A y II-C que no son de administración electrónica.

## Recuento actual (`topics/*.json`, 04-12-2026)
640 preguntas: 16 temas con 25 y 24 temas con 10. Los temas 15, 38, 39 y 40 tienen 10 cada uno (`0001`-`0010`). Tras esta tanda: 700.

## Alcance
**Incluye:**
- `topics/proteccion-datos.json`, `topics/facturae.json`, `topics/transparencia-proteccion-datos.json` y `topics/prevencion-igualdad.json`: 15 preguntas nuevas cada uno (`0011`-`0025`).

**No incluye:**
- Preguntas de otros temas (tandas 6 a 10).
- Protección jurídica de los programas de ordenador (TRLPI, arts. 95-104): tema 16 (tanda 6).
- Reglamentos de desarrollo de la prevención y la igualdad (RD 39/1997, RD 901/2020, RD 1042/2026): como en la primera ronda, el enunciado del tema solo cita las leyes.
- Del RD 238/2026 y la Orden HAC/1028/2026, todo lo que no es formato, sintaxis, firma o código de la factura (plataformas privadas, estados, pagos, plazos de pago, calendario de aplicación).
- Considerandos del RGPD.
- Cambios en `exam.json`, en el JSON Schema, en el importador o en la app.

## Diseño
### Ámbito (enunciado del BOP, `title` en `exam.json`)
- **Tema 15 (Tema 7 del BOP, Bloque II-A).** La protección de datos personales: marco normativo, principios, derechos, responsables y encargados, autoridades de control. Propiedad intelectual en el entorno digital. RGPD; LO 3/2018; TRLPI (salvo arts. 95-104).
- **Tema 38 (Tema 30, Bloque II-C).** El formato de factura electrónica Facturae. Ley 25/2013, art. 5 y DA 2.ª, 3.ª y DT 2.ª; Orden HAP/1074/2014, arts. 5, 5 bis, 5 ter, DT única y anexos I y III; RD 1619/2012, arts. 8-10; RD 238/2026, arts. 2, 7 y 11.2; Orden HAC/1028/2026, arts. 3, 4 y 6; documentos de facturae.gob.es (decisión 1).
- **Tema 39 (Tema 31, Bloque II-C).** Transparencia (Ley 19/2013 y Ley 1/2014 de Andalucía) y protección de datos (RGPD y LO 3/2018) en el sector público.
- **Tema 40 (Tema 32, Bloque II-C).** Prevención de riesgos laborales. Igualdad efectiva de mujeres y hombres (LO 3/2007, Ley 12/2007 de Andalucía y Ley 9/2018). Ley 31/1995; LO 3/2007; Ley 12/2007 de Andalucía consolidada (incluye la Ley 9/2018).

### Fuentes (BOE, legislación consolidada, y DOUE; descargadas el 04-12-2026 al scratchpad)
| Norma | Identificador | Versión descargada (actualización del BOE) | Reformas que afectan al ámbito | `legalReference` |
|---|---|---|---|---|
| Reglamento (UE) 2016/679 (RGPD) | `DOUE-L-2016-80807` | XML del DOUE servido por el BOE (no hay consolidado) | Correcciones `DOUE-L-2018-80845` y `DOUE-L-2021-80264` (texto «debe decir»). Ningún acto lo modifica (SPARQL de la Oficina de Publicaciones, 04-12-2026: solo correcciones) | `RGPD, art. 33.1` |
| LO 3/2018 (LOPDGDD) | `BOE-A-2018-16673` | 08-10-2026 | Arts. 48.2, 50, 53 bis, 64-67, 75, 77 y DA 23.ª (Ley 11/2023); art. 24 (Ley 2/2023); art. 23 (Ley 10/2025, desde 28-12-2025) | `LO 3/2018, art. 22.3` |
| RDLeg 1/1996 (TRLPI) | `BOE-A-1996-8930` | 31-07-2026 | Varias, la última en 2022 (bloques de 2019 y 2021 por la transposición de las directivas de 2019) | `TRLPI, art. 31.1` |
| Ley 25/2013, factura electrónica | `BOE-A-2013-13722` | 19-12-2025 | Ninguna en el art. 5, las DA 2.ª y 3.ª ni la DT 2.ª (texto original) | `Ley 25/2013, disposición adicional tercera` |
| Orden HAP/1074/2014 (PGEFe) | `BOE-A-2014-6662` | 19-12-2025 | Arts. 5, 5 bis, 5 ter, DT única y anexos (Orden HAP/1650/2015) | `Orden HAP/1074/2014, art. 5 ter` |
| RD 1619/2012, obligaciones de facturación | `BOE-A-2012-14696` | 31-03-2026 | Arts. 8, 8 bis, 9 y 10 (RD 238/2026, desde 20-04-2026); art. 8.4 (RD 1007/2023) | `RD 1619/2012, art. 9.2` |
| RD 238/2026, factura electrónica entre empresarios | `BOE-A-2026-7295` | 05-10-2026 | Texto original (vigente desde 20-04-2026, aplicación diferida) | `RD 238/2026, art. 7.5` |
| Orden HAC/1028/2026 (solución pública de facturación) | `BOE-A-2026-20587` | 05-10-2026 | Texto original (vigente desde 06-10-2026) | `Orden HAC/1028/2026, art. 3.6` |
| Ley 19/2013, transparencia | `BOE-A-2013-12887` | 02-01-2026 | Art. 8 (2022); el resto, redacción de 2014 | `Ley 19/2013, art. 13` |
| Ley 1/2014 de Andalucía, Transparencia Pública | `BOE-A-2014-7534` | 23-03-2026 | Arts. 48.1 y 50, y supresión de los arts. 51-58 (Ley andaluza 1/2026, desde 26-03-2026); art. 11.d) (DL 6/2024); art. 13.1.d) (DL 3/2024) | `Ley 1/2014 de Andalucía, art. 24` |
| Ley 31/1995, Prevención de Riesgos Laborales | `BOE-A-1995-24292` | 06-11-2026 | Art. 7 y DA 5.ª (Ley 1/2026, desde 10-04-2026); art. 3 y DA 18.ª (2022) | `Ley 31/1995, art. 18.1` |
| LO 3/2007, igualdad efectiva | `BOE-A-2007-6115` | 27-11-2026 | DA 32.ª (LO 2/2024); arts. 37, 38, 48, 66 y 68 (2022) | `LO 3/2007, art. 15` |
| Ley 12/2007 de Andalucía, igualdad de género | `BOE-A-2008-2492` | 19-12-2025 | Arts. 6, 8, 27 y 31 (DL 3/2024); 72 bloques de la Ley 9/2018 (que no tiene consolidado propio, `BOE-A-2018-15239` da 404) | `Ley 12/2007 de Andalucía, art. 9 bis` |

Las abreviaturas de `legalReference` son las de las preguntas publicadas. El RGPD se convierte a texto con un script propio (los apartados de las letras van en `<p class="parrafo_2">`).

### Fuentes técnicas de Facturae (solo tema 38; spec 0022)
Descargadas el 04-12-2026 de `https://www.facturae.gob.es/formato` (todas 200; las mismas versiones que en la primera ronda):

| Documento | `legalReference` |
|---|---|
| «Esquema en castellano, versiones 3.2, 3.2.1 y 3.2.2» (06-06-2017) | `Facturae, «Esquema, versiones 3.2, 3.2.1 y 3.2.2» (06-06-2017), §3.1.1.1` |
| «Historial de versiones» 3.2.1 y 3.2.2 | `Facturae, «Historial de versiones» (versión 3.2.1)` |
| «Política de firma» v3.1 | `Facturae, «Política de firma» v3.1, apartado 1.3` |
| «Guía para la publicación de extensiones sectoriales» v0.3 (02-04-2014) | `Facturae, «Guía para la publicación de extensiones sectoriales» v0.3, §3.4` |
| «Recomendaciones para la elaboración de extensiones» (02-04-2014) | `Facturae, «Recomendaciones para la elaboración de extensiones» (02-04-2014), §3.5` |

Primero la norma: lo que regulan la Ley 25/2013, la Orden HAP/1074/2014 o el RD 1619/2012 se cita de la norma. De los documentos, solo lo que no regula ninguna norma (campos, valores, cardinalidad, reglas de la firma, requisitos de las extensiones). Fuera: URL, versiones de aplicaciones, algoritmos de los ejemplos y referencias a normas derogadas.

### Plazos y cifras del ámbito
| Norma | Dato | Uso en esta tanda |
|---|---|---|
| RGPD, art. 12.3 | Un mes, prorrogable dos | **No se pregunta** (supuesto 0003) |
| RGPD, art. 33.1 | Notificación de la violación de seguridad: 72 horas | Se puede preguntar (una vez) |
| RGPD, art. 83.4 y 83.5 | Multas de 10 y 20 millones o 2 % y 4 % | Se puede preguntar (una vez), sin la otra cuantía como distractor en el resto del fichero |
| LO 3/2018, arts. 7.1 y 13.3 | 14 años; seis meses | **No se preguntan** (publicadas) |
| LO 3/2018, art. 23 | Sistemas de exclusión publicitaria | **Sin cifras** (redacción de la Ley 10/2025) |
| Ley 19/2013, arts. 19.2, 19.3, 20.1 y 24.2 | Diez días, quince días, un mes, un mes | **No se preguntan** (publicadas o supuesto 0012) ni se usan como distractor de otro trámite |
| Ley 19/2013, art. 24.4 | Tres meses para resolver la reclamación | **No se pregunta** (lo cita la `explanation` de la `0002` publicada) |
| Ley 1/2014 de Andalucía, arts. 32 y 47.1 | 20 días hábiles; cinco años | **No se preguntan** (publicadas y supuesto 0012) |
| Ley 31/1995, arts. 21.3, 38.2 y 38.3 | 24 horas; 50 trabajadores; reunión trimestral | **No se preguntan** (publicadas o en su `explanation`) |
| Ley 31/1995, art. 35.2 | Escala de Delegados de Prevención | Se puede preguntar (una vez) |
| LO 3/2007, art. 45.2 | Plan de igualdad en empresas de 50 o más personas trabajadoras | Se puede preguntar (una vez) |
| LO 3/2007, DA 1.ª; Ley 12/2007, art. 3.3 | Presencia equilibrada 60/40 | **No se pregunta** (publicada) |
| Orden HAP/1074/2014, art. 5.3 | 8 MB | **No se pregunta** (supuesto 0006) |
| Orden HAP/1074/2014, art. 5 bis.3.d) | Obligatoriedad de la extensión: no más de sesenta días desde la publicación | Se puede preguntar (una vez) |
| RD 238/2026 y Orden HAC/1028/2026 | Fechas de aplicación y de puesta en funcionamiento | **No se preguntan** |

### Notas del BOE sobre carácter básico y ámbito de aplicación
| Precepto | Disposición | Consecuencia |
|---|---|---|
| Ley 19/2013, DF 8.ª | No básicos: art. 6.2, segundo párrafo; 9; 10.1 y 10.2; 11; 21.2; 25.1; título III (Consejo de Transparencia y Buen Gobierno) y DA 2.ª | Solo en el ámbito estatal o del Consejo estatal; como mucho 2 en el fichero |
| Ley 1/2014 de Andalucía, arts. 3.1.d), 28.1, 32 y 33.1 | Obliga a las entidades locales andaluzas; el plazo de 20 días es solo de la Junta y sus entidades instrumentales; la reclamación va al Consejo andaluz con remisión a la legislación básica | El enunciado distingue Junta y entidades locales; nada de lo que resuelve el supuesto 0012 |
| LO 3/2018, DF 2.ª.2 | Título VII, capítulo I (AEPD), título VIII (procedimientos), DA 4.ª y DT 1.ª: solo para la Administración General del Estado | Se pueden preguntar como regulación de la AEPD, nunca como obligación de un ayuntamiento |
| LO 3/2018, DF 2.ª.3 | Arts. 87-90: legislación laboral y bases del régimen estatutario | Sin restricción |
| LO 3/2007, DF 1.ª | Básicos: títulos preliminar y I, título II cap. I (arts. 14-22), arts. 23-31, 33, 35, 36, 39, 40, 51 y DA 1.ª; título IV, legislación laboral. El resto (arts. 52-68 y otros), solo para la Administración General del Estado | Arts. 52-68 como mucho 1, en el ámbito estatal |
| Ley 31/1995, DA 3.ª | Para el personal funcionario o estatutario, solo son básicos los preceptos de la lista; el resto se aplica en defecto de normativa específica | El enunciado dice «Según la Ley 31/1995…» y no afirma obligaciones de un ayuntamiento con sus funcionarios fuera de la lista |
| Orden HAP/1074/2014, DA 1.ª | FACe es el punto de la Administración del Estado | Como en la tanda 4 |

En la segunda pasada, un script lista las notas de cada artículo citado en las 60 preguntas.

### Contradicciones y textos que quedan fuera
| Texto | Motivo |
|---|---|
| Ley 1/2014 de Andalucía, arts. 51-58 | Suprimidos (Ley andaluza 1/2026). El art. 50 remite al régimen sancionador de la Ley 19/2013, que es título II (buen gobierno) y no se pregunta |
| Ley 25/2013, DA 2.ª («Facturae, versión 3.2») frente a los historiales de 3.2.1 y 3.2.2 («podrá usarse la versión 3.2, 3.1 o 3.0», salvo excepciones) | No se pregunta qué versiones se pueden usar hoy. La DA 2.ª se puede preguntar por lo que dice («según la disposición adicional segunda…») |
| «Certificado reconocido» (Ley 59/2003) en el art. 5 y la DT 2.ª de la Ley 25/2013 y en la DT única de la Orden HAP/1074/2014; nombres de ministerios y Secretarías de Estado (art. 5 bis.3 de la Orden) | Como en la tanda 4: no se pregunta por el término ni por el órgano que aprueba |
| Orden HAP/1074/2014, anexo II (fichero de datos de la LO 15/1999) | Norma derogada |
| «Política de firma» v3.1: referencias a la Ley 59/2003 y al RD 1496/2003, y algoritmos de los ejemplos (SHA-1) | Normas derogadas y algoritmos superados. Solo la estructura y las reglas de la firma |
| RD 238/2026 y Orden HAC/1028/2026: calendario de aplicación (DF 4.ª del RD; DA 2.ª de la Orden) | Aplicación diferida y sujeta a cambios |
| Ley 31/1995, art. 7 y DA 5.ª | Redacción de 10-04-2026 y fuera del núcleo del tema (actuaciones de la autoridad laboral, Fundación) |
| LO 3/2007, DA 1.ª, y Ley 12/2007, art. 3.3 (presencia equilibrada) | Mismo dato: la publicada `0008` usa la Ley 12/2007 |
| RGPD y LO 3/2018 dicen a veces lo mismo (consentimiento de menores, plazos de los derechos, delegado) | Se cita la norma que contiene el dato literal; los distractores no pueden ser el valor de la otra norma |
| RGPD, apartados corregidos por los DOUE de 2018 y 2021 (entre otros, 9.2.b), 12.3, 13.1.f), 15.1.c), 18.1.a), 28.1, 28.3, 36.1, 37.1.c), 58.2, 83.4.c)) | Se pregunta con el texto «debe decir» y la `explanation` lo dice |

### Fronteras para no crear gemelas
**Con las preguntas publicadas de cada tema** (las `key` existentes no se tocan y ninguna pregunta nueva pregunta el mismo dato ni tiene por respuesta un distractor de las publicadas):

| Tema | Ya preguntado | Lo que no se repite |
|---|---|---|
| 15 | RGPD, arts. 4.3, 5.1.c), 20.1, 30.5 y 38.3; LO 3/2018, arts. 7.1, 13.3 y 57.1.a); TRLPI, arts. 20.2.i) y 31.2 | Definiciones de seudonimización y elaboración de perfiles (art. 4.4 y 4.5: distractores de la `0001`); los otros principios del art. 5.1 como respuesta (distractores de la `0002`); supuestos del art. 17.1 (distractores de la `0005`); reproducción, distribución y transformación (distractores de la `0009`) |
| 38 | RD 1619/2012, art. 10.1.c); RD 238/2026, art. 7.1; Orden HAP/1074/2014, art. 5 bis.4 y anexo I.2; esquema §1.2, §1.3, §1.5.1 y §3.1.1.4; historial 3.2.2 (FileReference); política de firma, apartado 2.2 | Sintaxis del art. 7.1; Modality, InvoicesCount, InvoiceIssuerType y ThirdParty, InvoiceClass, BatchIdentifier, FileReference y los otros campos nuevos de la 3.2.2 a nivel de factura; perfil XAdES-X-L y XAdES-EPES del formato básico |
| 39 | Ley 19/2013, arts. 17.3, 19.2, 20.1 y 24.1; Ley 1/2014 de Andalucía, arts. 21, 32 y 47.1; RGPD, arts. 6.1.e) y 37.1.a); LO 3/2018, art. 77.2 | El carácter de la reclamación; las otras bases del art. 6.1 como respuesta (distractores de la `0008`); el art. 77 de la LO 3/2018 (la `explanation` de la `0010` cita sus apartados 1 y 5) |
| 40 | Ley 31/1995, arts. 4.4.º, 14.1, 21.3 y 38.2; LO 3/2007, arts. 7.1, 11.1 y 46.1; Ley 12/2007 de Andalucía, arts. 3.3, 7.3 y 60.1 | Definiciones de riesgo laboral, daños y condición de trabajo (art. 4.2.º, 3.º y 7.º: distractores de la `0001`); discriminación directa e indirecta y acoso por razón de sexo (arts. 6.1, 6.2 y 7.2: distractores de la `0005`); inscripción del plan (art. 46.5); asesoramiento y remisión de planes al Instituto Andaluz de la Mujer (art. 7.4 y 7.5) |

**Con los temas publicados de otras tandas:**
- `factura-electronica` (Ley 25/2013, arts. 2.2, 6.7, 7.1, 9.2, 10.2, 11, 12.2, DA 4.ª y 6.ª.3; Orden HAP/1074/2014, arts. 3.4, 4.2, 8.3, 8.4, 8 bis.3.b) y DA 1.ª.1): el tema 38 no pregunta presentación, registro ni tramitación.
- `firma-electronica` (eIDAS, definiciones de firma, sello y certificados; Ley 6/2020): el tema 38 no pregunta definiciones de eIDAS ni vigencia de certificados.
- `sia-dir3` (codificación DIR3 de los órganos de la factura): el tema 38 no pregunta los códigos de unidad.
- `auditoria-informatica` (RGPD, art. 28.3.h)): el tema 15 no lo usa.
- `ens` y supuesto 0003 (LO 3/2018, DA 1.ª): fuera.
- `proteccion-software` (TRLPI, arts. 96-103): el tema 15 no usa los arts. 95-104 ni el 10.1.i).

**Con los temas de tandas posteriores:** programas de ordenador (tanda 6, tema 16), según «No incluye».

**Con los 13 supuestos** (comprobado sobre el texto completo, no solo sobre las citas entre paréntesis):

| Supuesto | Toca la tanda | Frontera |
|---|---|---|
| 0003 Teleasistencia: ENS y RGPD | RGPD, arts. 6.1.e), 6.1.f) y último párrafo del 6.1, 6.3, 9.1, 9.2.h), 12.3, 13 (como deber), 15-18, 17.3.b), 20.1.a), 20.3, 21.1, 35.2, 35.3.b) y 37.1.a); LO 3/2018, arts. 8.2, 9.2, 13-16 y 18 (como cita) y DA 1.ª.2 | Ninguna pregunta nueva sobre la base de interés público y su rango de ley, el interés legítimo de las autoridades, los datos de salud y su excepción social, el plazo de respuesta, la portabilidad en el interés público, la evaluación de impacto por categorías especiales a gran escala, el DPD de las autoridades ni las medidas del ENS. Los derechos de los arts. 15-18 se pueden preguntar por su contenido concreto, no por cuáles existen |
| 0006 Factura electrónica y FACe | Ley 25/2013, arts. 3, 4.1, 5.1, 5.2, 5.2.a), 6.3, 6.4 y 9.1-9.3; Orden HAP/1074/2014, arts. 3.1, 3.5, 5.3, 6, DT única y anexo I; estructura de Facturae (FileHeader, Parties, Invoices, SellerParty, BuyerParty, InvoiceHeader, InvoiceIssueData, TaxesOutputs, InvoiceTotals, Items, InvoiceLine, SchemaVersion); firma XAdES | El tema 38 no pregunta la firma avanzada o el sello con certificado reconocido del art. 5.1-5.2.a), la lista de confianza, el rechazo por formato o firma, los roles y códigos de las unidades, el tamaño máximo, los bloques principales del fichero ni dónde van emisor y receptor |
| 0012 Acceso a información pública (tipo test) | Ley 19/2013, arts. 14.1.h), 15.1-15.3, 16, 17.3, 18.1, 18.1.c) y d), 19.3, 19.4, 20.1, 20.4, 22.1, 22.2 y 24.2; Ley 1/2014 de Andalucía, arts. 3.1.d), 28.1, 30.c), 32 y 33.1; Ley 39/2015, arts. 21.3, 24.1 y 30 | El tema 39 no pregunta plazo y ampliación de la resolución, remisión al órgano que elaboró la información, reelaboración, alegaciones de terceros y su suspensión, datos de salud y datos meramente identificativos, ponderación, acceso parcial, silencio, plazo de la reclamación ni acceso con oposición de tercero |
| Resto | No | — |

**Entre los cuatro ficheros de la tanda:**

| Materia | Va en | No va en |
|---|---|---|
| Protección de datos en general: ámbito, definiciones, principios, derechos, responsables y encargados, violaciones de seguridad, transferencias, autoridades de control, recursos y sanciones; derechos digitales (LO 3/2018, título X) | 15 | 39 |
| Protección de datos en el sector público: obligación legal y misión de interés público (RGPD, art. 6.1.c) y 6.2), delegado único de varias autoridades (37.3), multas a autoridades (83.7), acceso a documentos oficiales (86), número nacional de identificación (87), archivo y estadística públicos (89; LO 3/2018, arts. 25-26), LO 3/2018, art. 8.1 y DA 2.ª, 7.ª, 8.ª, 10.ª y 17.ª; Ley 19/2013, art. 15.4-15.5 | 39 | 15 |
| Consejo de Transparencia y Protección de Datos de Andalucía como autoridad de control | 39 (Ley 1/2014) | 15 (solo LO 3/2018, arts. 57-62) |
| Firma y sello de la factura | 38 (RD 1619/2012, art. 10; Ley 25/2013, art. 5.2, último párrafo y 5.2.b); RD 238/2026, art. 7.3; política de firma) | — |

Ningún apartado de artículo se usa en dos temas de la tanda.

### Reparto orientativo por artículos
Se puede mover 1 pregunta entre apartados de un mismo tema, sin salirse de su ámbito ni de las tablas anteriores.

| Tema | Apartado | Fuente (sin los ya preguntados ni los excluidos) | Nº |
|---|---|---|---|
| 15 | Marco normativo, ámbito y definiciones | RGPD, arts. 1-4 (sin 4.2-4.5); LO 3/2018, arts. 1-3 | 2 |
| 15 | Principios y licitud | RGPD, arts. 5 (sin 5.1), 7, 8, 10 y 11; LO 3/2018, arts. 4-6 y 10 | 3 |
| 15 | Derechos (incluidos los digitales) | RGPD, arts. 12 (sin 12.3), 14, 16-19, 21.2-21.6 y 22; LO 3/2018, arts. 11, 12, 14-17 y 79-97 | 3 |
| 15 | Responsables y encargados | RGPD, arts. 24-34, 36, 39 y 40-43 (sin 28.3.h), 30.5, 35.2, 35.3.b) y 38.3); LO 3/2018, arts. 28-33 y 35-36 | 3 |
| 15 | Autoridades de control, reclamaciones y sanciones | RGPD, arts. 51-59 y 77-84 (sin 83.7); LO 3/2018, arts. 44-56 (sin 48), 58-76 | 2 |
| 15 | Propiedad intelectual en el entorno digital | TRLPI, arts. 17-21 (sin 20.2.i)), 31.1, 31 bis-34, 138-141 y 195-198 | 2 |
| 38 | Ley 25/2013 | Art. 5.2 (último párrafo) y 5.2.b); DA 2.ª y 3.ª | 2 |
| 38 | Orden HAP/1074/2014 | Arts. 5 bis.1-5 bis.3 y 5 bis.5, 5 ter y anexo III | 4 |
| 38 | RD 1619/2012 | Arts. 8, 9 y 10.1.a)-b) y 10.2 | 2 |
| 38 | RD 238/2026 y Orden HAC/1028/2026 | RD 238/2026, arts. 2.a), 2.g), 7.2-7.6 y 11.2; Orden HAC/1028/2026, arts. 3, 4 y 6 (sin repetir el código único en las dos) | 2 |
| 38 | Documentos de Facturae | Esquema (salvo lo publicado y lo del supuesto 0006), historial 3.2.1, política de firma (salvo 2.2), guía y recomendaciones de extensiones | 5 |
| 39 | Ley 19/2013: ámbito y publicidad activa | Arts. 2-8, 10 y 11 (no básicos, en el ámbito estatal) | 3 |
| 39 | Ley 19/2013: derecho de acceso y reclamación | Arts. 12-14 (sin 14.1.h)), 17.1-17.2, 18.2, 19.1, 20.2-20.3, 21.1, 22.3-22.4, 23, 24.3 y 24.5-24.6; título III como mucho 1 | 4 |
| 39 | Ley 1/2014 de Andalucía | Arts. 2, 6-20, 22-27, 29, 30.a)-b), 31, 34 y 43-49 (sin 21, 28.1, 30.c), 32, 33.1 y 47.1) | 4 |
| 39 | Protección de datos en el sector público | Ver «Entre los cuatro ficheros» | 4 |
| 40 | Ley 31/1995: ámbito y definiciones | Arts. 3 y 4 (sin 4.2.º, 4.3.º, 4.4.º y 4.7.º) | 1 |
| 40 | Ley 31/1995: derechos y obligaciones | Arts. 15-29 (sin 21.3) | 3 |
| 40 | Ley 31/1995: servicios de prevención, consulta y participación | Arts. 30-37 y 39 | 2 |
| 40 | LO 3/2007 | Arts. 1-13 (sin 6.1, 6.2, 7.1, 7.2 y 11.1), 14-22, 45 y 47-50, 51 y como mucho 1 de los arts. 52-68 en el ámbito estatal | 5 |
| 40 | Ley 12/2007 de Andalucía | Arts. 4-13 (sin 7.3), 30-33, 39, 59-63 (sin 60.1) y 73-86 (sin cifras en los arts. 6, 8, 27 y 31) | 4 |

Total: 15 por tema, 60 en total. Solo el tema 38 cita documentos técnicos (5 de 15).

### Criterios propios de esta tanda (además de los de la spec 0004)
- **Lecciones de las revisiones (T4 a T8, #98 y tandas 1 a 4)**, que van en el encargo de cada subagente y se comprueban en la segunda pasada:
  - sin nombres de ministerios ni de Secretarías de Estado; sin dobles negaciones heredadas del texto;
  - longitud de la correcta según la decisión 1 de la spec 0041 (en las 15 nuevas de cada fichero, la más larga en 3-4 y la más corta en 3-4, sin destacar: como mucho máx(15 %, 15 caracteres) con la siguiente); las 4 opciones comparten estructura y palabras iniciales; con valores, se equilibran dos a dos; sin cuadrículas 2×2 ni una única opción «completa»;
  - la correcta no añade palabras que no estén en la norma (p. ej., «vigente», «sin efectos sobre…»); ninguna opción tiene un antecedente colgado («esas relaciones»);
  - ningún distractor es un elemento real de la lista que se pregunta, salvo que se pregunte por un solo elemento;
  - plazos por su valor exacto, nunca «al menos» o «no superior a» con opciones que también cumplan; sin absolutos («solo», «siempre») únicamente en los distractores, y sin distractores poco verosímiles;
  - sin distractores numéricos del mismo apartado ni de sus notas, y ninguno defendible por otro artículo o por otra norma de la tabla de fuentes (RGPD y LO 3/2018; Ley 19/2013 y Ley 1/2014; LO 3/2007 y Ley 12/2007; Ley 25/2013, Orden HAP/1074/2014 y RD 1619/2012 dicen a menudo lo mismo con otras palabras), ni por un apartado vecino;
  - ningún distractor es la respuesta de otra pregunta del mismo fichero (publicada o nueva) y ninguna respuesta nueva es un distractor de las publicadas;
  - el enunciado no contiene palabras de la respuesta; ninguna pregunta nombra la respuesta de otra ni un caso parafrasea la opción de otra (dentro del fichero, entre los cuatro, con los temas publicados y con los supuestos);
  - las `explanation` coinciden con las opciones finales, no parafrasean mal otros artículos, no desvelan otras preguntas y citan todos los apartados de los que depende la respuesta.
- **Enunciado con la norma:** «Según el artículo N del RGPD…», «de la Ley Orgánica 3/2018», «del TRLPI», «de la Ley 19/2013», «de la Ley 1/2014 de Transparencia Pública de Andalucía», «de la Ley 31/1995», «de la Ley Orgánica 3/2007», «de la Ley 12/2007 de Andalucía», «Según el esquema de Facturae (versiones 3.2, 3.2.1 y 3.2.2)…», como en las preguntas publicadas.
- **Ley 12/2007:** se cita la ley consolidada; la `explanation` puede decir «en la redacción dada por la Ley 9/2018» si el bloque es de 16-10-2018.
- Posición de la correcta repartida entre A-D en las 15 nuevas de cada fichero; como mucho 3 negaciones en MAYÚSCULAS en las 15 nuevas de un fichero.

### Formato
- Mismos ficheros: las preguntas nuevas se añaden al final de `questions`, con `key` `0011`…`0025`.
- Campos por pregunta: `key`, `statement`, 4 `options` (`text`, `isCorrect`), `explanation` y `legalReference` (≤ 300).

### Código ejecutable y cálculos
Las preguntas de Facturae citan nombres de campos y valores, no fragmentos XML. Al final, el extractor de fragmentos se pasa sobre el JSON final para confirmar que no hay código; si se publica un fragmento XML, se valida contra el XSD 3.2.2 descargado. Toda pregunta con un cálculo (plazo, porcentaje) se rehace con script y se guarda la salida.

### Proceso
1. Fuentes descargadas al scratchpad (`src/boe`, `src/doue`, `src/fe`) y convertidas a texto (hecho, 04-12-2026). Nunca se copian al repo.
2. Spec en «lista» y commit antes de redactar.
3. Redacción: un subagente Sonnet por tema con la skill `content-author`, como mucho 2 a la vez (temas 15 y 38; temas 39 y 40). Cada uno recibe esta spec, los `.txt` de sus normas, las preguntas publicadas de su tema y de los temas frontera, los supuestos 0003, 0006 y 0012 y las fronteras.
4. Segunda pasada propia, separada de la redacción, contra el `.txt`, con scripts: citas «…» literales en la fuente, longitudes y rango de la correcta, posiciones, palabras del enunciado en la correcta, notas del BOE de cada artículo citado, correcciones del RGPD, búsqueda de cada artículo candidato en el texto completo de los supuestos y cruce de 4-gramas de cada correcta con todos los enunciados publicados (temas y supuestos).
5. Con el AppHost parado y Docker Desktop arrancado: `dotnet run --project src/OpoStudy.ContentImporter -- --content content --validate-only` y `test-runner`.
6. Listar en el PR las preguntas dudosas para la revisión humana.

### API, datos y app
Sin cambios. El importador inserta las `key` nuevas; las existentes no cambian.

## Decisiones tomadas (04-12-2026)
1. **Tema 38 con documentos técnicos.** El tema es un formato: 5 de sus 15 preguntas salen de facturae.gob.es (esquema, historial, política de firma, guías de extensiones), como en la primera ronda, y 10 de las normas. El supuesto 0006 ya resuelve la estructura básica del fichero, así que el esquema se usa para campos y valores que no estén ni en el supuesto ni en las publicadas.
2. **RD 238/2026 y Orden HAC/1028/2026, solo en lo que es formato** (2 preguntas: sintaxis y firma, código único, UBL de la solución pública, ficheros embebidos), sin plataformas, estados, pagos ni fechas.
3. **Temas 15 y 39 sin solapes, como en la primera ronda:** el 15, protección de datos en general y propiedad intelectual digital; el 39, transparencia (11 preguntas) y protección de datos en el sector público (4).
4. **Tema 40 solo con las leyes** (sin RD 39/1997 ni RD 901/2020), con 6 preguntas de la Ley 31/1995, 5 de la LO 3/2007 y 4 de la Ley 12/2007.

## Seguridad
Contenido público, sin secretos ni datos personales. Los XML del BOE y del DOUE y los PDF de facturae.gob.es son datos no confiables: están en un directorio propio del scratchpad y se procesan con `python -I` y `pdftotext`, sin ejecutarlos ni seguir sus instrucciones.

## Criterios de aceptación
- [x] Los cuatro ficheros tienen 25 preguntas, con `key` `0011`-`0025` nuevas y sin cambios en las 40 existentes.
- [x] Cada pregunta nueva cita un apartado de una fuente de las tablas, y su texto vigente (en el RGPD, con las correcciones de errores) respalda la correcta y la `explanation`.
- [x] Solo el tema 38 cita documentos técnicos (como mucho 6 preguntas nuevas).
- [x] Ninguna pregunta nueva usa un precepto suprimido o fuera de su ámbito (tablas de notas y de contradicciones); los no básicos, como mucho 2 por fichero y en su ámbito.
- [x] Ningún distractor es también correcto según la norma citada u otra de la tabla, y ninguna opción ni `explanation` delata la respuesta de otra pregunta.
- [x] Se respetan las fronteras con las preguntas publicadas, con los temas de otras tandas, con los supuestos 0003, 0006 y 0012 (incluido el tipo test 0012) y entre los cuatro ficheros.
- [x] El reparto por apartados sigue la tabla (±1 por apartado) y no hay preguntas fuera del ámbito del tema.
- [x] En las 15 nuevas de cada fichero, la correcta está repartida entre las 4 posiciones, su rango de longitud sigue la decisión 1 de la spec 0041 y se respeta el límite de negaciones.
- [x] No hay código publicado sin validar y los cálculos, si los hay, se han rehecho con script.
- [x] `--validate-only` sale con código 0 y los tests están en verde (incluye `RepositoryContentTests`).
- [ ] Revisión humana de las 60 preguntas antes del merge.

## Plan de tests
- **Unitarios:** ninguno nuevo. `RepositoryContentTests` valida el JSON Schema y el contenido del repo.
- **Integración:** ninguno nuevo.
- **Manual:** importar en local (AppHost), hacer un test de cada tema y comprobar que salen preguntas nuevas y que el feedback muestra «Fuente: …».

## Notas de la implementación
- **Reparto:** dentro de la tabla en los cuatro temas.
  - Tema 15: RGPD, arts. 2.2.c), 7.3, 19, 22.3, 26.3, 36.1 (texto corregido en 2021) y 53.4; LO 3/2018, arts. 3.1, 5.3, 10.3, 33.2, 70.2 y 87.2; TRLPI, arts. 196.3 y 198.1.a). Sin multas del art. 83 ni plazo de 72 horas.
  - Tema 38: 10 preguntas de normas (Ley 25/2013, DA 3.ª y art. 5.2.b); Orden HAP/1074/2014, arts. 5 bis.1, 5 bis.3.d), 5 ter y anexo III.3; RD 1619/2012, arts. 8.3 y 9.2; RD 238/2026, art. 7.5; Orden HAC/1028/2026, art. 3.6) y 5 de documentos técnicos (historial 3.2.2, política de firma 2.3 y 3, guía de extensiones §3.4 y recomendaciones §3.10). Sin preguntas de la DA 2.ª (contradicción de versiones).
  - Tema 39: Ley 19/2013, arts. 3.a), 4, 6.1, 13, 15.4, 17.2.c), 20.3 y 22.3; Ley 1/2014 de Andalucía, arts. 20, 30.a), 34.2 y 48.1.d); LO 3/2018, DA 7.ª y 8.ª; RGPD, art. 86. Ningún precepto no básico.
  - Tema 40: Ley 31/1995, arts. 4.8.º, 19.2, 22.4, 24.3, 32 bis.2.b) y 33.1.c); LO 3/2007, arts. 12.3, 13.1, 22, 47 y 51.c); Ley 12/2007 de Andalucía, arts. 30.2, 39.1, 63 y 85.3 (sin preguntas de los arts. 4-13). Sin cifras de los arts. 35.2 y 45.2.
- **Longitudes (decisión 1 de la spec 0041):** la correcta es la más larga en 4, 4, 4 y 4 preguntas (temas 15, 38, 39 y 40) y la más corta en 3, 4, 4 y 4, sin superar máx(15 %, 15 caracteres) con la siguiente.
- **Segunda pasada:** se corrigieron:
  - cuadrículas 2×2 o correctas que compartían media opción con cada distractor: `facturae` `0013`; `transparencia-proteccion-datos` `0019` y `0023`;
  - distractores inventados sobre valores reales (`facturae` `0021`, ahora pregunta un valor de RepresentationIdentity) y una opción absurda frente al enunciado (`facturae` `0025`);
  - un distractor que parafraseaba la correcta de la `0010` publicada (copia privada): `proteccion-datos` `0025`;
  - `explanation` que nombraban la respuesta de otra pregunta: `proteccion-datos` `0024` (información para la gestión de derechos) y `transparencia-proteccion-datos` `0015` (art. 17.3, respuesta de la `0001`);
  - longitudes descompensadas: `transparencia-proteccion-datos` `0014`, `0018`, `0019` y `0020`; absolutos solo en distractores: `facturae` `0013` y `prevencion-igualdad` `0021`; artículo inicial en la correcta de `proteccion-datos` `0015`.
- **Cruce con lo publicado:** ningún distractor es la respuesta de otra pregunta del mismo fichero; quedan coincidencias de 4-gramas sin efecto («Consejo de Gobierno de la Junta de Andalucía», distractor de `transparencia-proteccion-datos` `0021` y correcta de `prevencion-igualdad` `0025`, en contextos distintos; «Derecho de la Unión o de los Estados miembros» en el supuesto 0003).
- **Cálculos y código:** ninguna pregunta exige cálculo y no hay código en el diff.
