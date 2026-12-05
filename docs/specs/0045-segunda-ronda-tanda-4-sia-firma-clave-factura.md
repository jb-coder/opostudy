# 0045 — Contenido, 2.ª ronda, tanda 4: SIA y DIR3, firma electrónica, Cl@ve y factura electrónica (temas 30, 35, 36 y 37)

- **Issue:** #122 (sub-issue de #97)
- **Milestone:** v0.8.0
- **Estado:** implementada

> Cuarta tanda de la segunda ronda de preguntas (plan completo en la spec 0040). Solo contenido: sin cambios de código, de esquema ni de modelo.
> Reglas canónicas: formato en la spec 0003, criterios de calidad y proceso en la spec 0004, fuentes técnicas en la spec 0022. Modelos: spec 0044 (tanda 3 de esta ronda), spec 0041 (decisión 1, longitudes) y spec 0040 (decisión 3: la Ley 39/2015 en los temas del II-C). Procedimiento: skill `content-author`.

## Objetivo
Llevar a 25 preguntas los temas 30, 35, 36 y 37 (60 preguntas nuevas), redactadas y verificadas contra el texto consolidado del BOE y, para eIDAS, contra el DOUE. Son los servicios comunes de la administración electrónica del Bloque II-C: inventarios, identificación y firma, y factura electrónica.

## Recuento actual (`topics/*.json`, 04-12-2026)
580 preguntas: los temas 1 a 8 y 31 a 34, 25 cada uno; los temas 30, 35, 36 y 37, 10 cada uno (`0001`-`0010`). Tras esta tanda: 640.

## Alcance
**Incluye:**
- `topics/sia-dir3.json`, `topics/firma-electronica.json`, `topics/clave.json` y `topics/factura-electronica.json`: 15 preguntas nuevas cada uno (`0011`-`0025`).

**No incluye:**
- Preguntas de otros temas (tandas 5 a 10).
- Páginas y manuales del PAe en los temas 35, 36 y 37 (@firma, TS@, VALIDe, Autofirma, manuales de Cl@ve, manuales de FACe). Ver «Decisiones», punto 1.
- De la Ley 39/2015, cualquier artículo (spec 0040, decisión 3: estos temas solo tienen ya el 9.4 y el 10.5, que no se repiten).
- Formato y firma de la factura (Ley 25/2013, art. 5, DA 2.ª y DT 2.ª; Orden HAP/1074/2014, arts. 5, 5 bis, 5 ter, DT única y anexos I-III; RD 1619/2012) y factura entre empresarios (RD 238/2026 y Orden HAC/1028/2026): tema 38 (tanda 5).
- La Resolución de 23-02-2022 (firma no criptográfica vinculada a AutenticA) y la Resolución de 06-07-2023 (sistemas de registro distribuido): solo para la Administración del Estado y sin preguntas en la primera ronda.
- Los actos de ejecución de eIDAS (Reglamentos de 2015 y de 2025, Decisión 2015/1506 y el Reglamento 2026/248 que la deroga).
- Sede electrónica (RD 203/2021, arts. 9-12 y 18; Ley 40/2015, arts. 38 y 39): tema 32 (tanda 3). Entornos cerrados (Ley 40/2015, art. 44; RD 203/2021, art. 25): tema 31 (tanda 3). Red SARA y nodos (RD 4/2010, arts. 8.2, 8.3 y 12-15): tanda 6. Reutilización y CTT (Ley 40/2015, arts. 157-158; RD 4/2010, arts. 16-17): tema 34 (tanda 3).
- Cambios en `exam.json`, en el JSON Schema, en el importador o en la app.

## Diseño
### Ámbito (enunciado del BOP, `title` en `exam.json`)
- **Tema 30 (Tema 22 del BOP).** Sistema de Información Administrativa (SIA). Directorio Común (DIR3). Servicios web e integraciones. RD 4/2010, art. 8.1, art. 9.2 y DA 1.ª; Orden HAP/492/2014 (codificación DIR3 de las facturas); NTI de Expediente y SICRES 4.0 (metadatos y direccionamiento); PAe de SIA y DIR3 (decisión 1).
- **Tema 35 (Tema 27).** Firma electrónica. Plataforma @firma. Autoridades de certificación. Reglamento eIDAS. Reglamento (UE) 910/2014, arts. 3 y 13-45 terdecies; Ley 6/2020; Ley 40/2015, arts. 40.2, 43 y 45; RD 203/2021, arts. 14-17 y 19-24 (salvo lo resuelto por el supuesto 0013); RD 4/2010, art. 18; NTI de Política de firma y sello (2016).
- **Tema 36 (Tema 28).** Gestión de identidades. Cl@ve. Reglamento (UE) 910/2014, arts. 3 (puntos 1-5), 5 bis-12 ter; RD 203/2021, arts. 26-36 y DA 3.ª; Orden PRE/1838/2014; Resolución de 14-12-2015.
- **Tema 37 (Tema 29).** Ley 25/2013. Punto General de Entrada de Facturas Electrónicas. Integración. Ley 25/2013 (salvo art. 5 y lo del supuesto 0006); Orden HAP/1074/2014 (salvo formato); Orden HAP/492/2014; Resoluciones de 10-10-2014 y de 25-06-2014.

### Fuentes (BOE, legislación consolidada, y DOUE; descargadas el 04-12-2026 al scratchpad)
| Norma | Identificador | Versión descargada (actualización del BOE) | Reformas que afectan al ámbito | `legalReference` |
|---|---|---|---|---|
| Reglamento (UE) 910/2014 (eIDAS) | `DOUE-L-2014-81822` | XML del BOE + consolidado de la Oficina de Publicaciones `CELEX 02014R0910-20241018` (español) | Reglamento 2024/1183 (`DOUE-L-2024-80608`); art. 19 suprimido (Directiva 2022/2555); correcciones `DOUE-L-2016-82007`, `DOUE-L-2017-80776` y `DOUE-L-2025-80570`. Ningún otro acto lo modifica (SPARQL de la Oficina de Publicaciones, 04-12-2026) | `Reglamento (UE) 910/2014 (eIDAS), art. 25.2` |
| Ley 6/2020, servicios electrónicos de confianza | `BOE-A-2020-14046` | 20-12-2025 | Arts. 19 bis y 20 (Ley 11/2023); el resto, texto original | `Ley 6/2020, art. 4.2` |
| Ley 40/2015 | `BOE-A-2015-10566` | 03-12-2026 | Ninguna en los arts. 40-45 (texto original, vigente desde 02-10-2016) | `Ley 40/2015, art. 43.1` |
| RD 203/2021 | `BOE-A-2021-5032` | 05-11-2026 | Arts. 27.1 y 28.1 (RD 255/2025, desde 02-04-2025); DT 1.ª anulada; STC 20/2023 (ver notas) | `RD 203/2021, art. 16.2` |
| RD 4/2010 (ENI) | `BOE-A-2010-1331` | 19-12-2025 | Arts. 9, 18 y DA 1.ª (RD 203/2021); art. 19 suprimido; DA 1.ª.2 (RD 1125/2024) | `RD 4/2010 (ENI), art. 8.1` |
| NTI de Política de firma y sello electrónicos y de certificados (Resolución de 27-10-2016) | `BOE-A-2016-10146` | 19-12-2025 | Ninguna | `NTI de Política de Firma (Resolución de 27-10-2016), apartado II.3` |
| NTI SICRES 4.0 (Resolución de 22-07-2021) | `BOE-A-2021-13749` | 20-12-2025 | Ninguna | `NTI SICRES 4.0 (Resolución de 22-07-2021), apartado II` |
| Orden PRE/1838/2014 (Cl@ve) | `BOE-A-2014-10264` | 19-12-2025 | Ninguna | `Orden PRE/1838/2014, apartado tercero.2` |
| Resolución de 14-12-2015 (prescripciones técnicas de Cl@ve) | `BOE-A-2015-14215` | 19-12-2025 | Ninguna | `Resolución de 14-12-2015 (prescripciones técnicas de Cl@ve), apartado V.2` |
| Ley 25/2013, factura electrónica | `BOE-A-2013-13722` | 19-12-2025 | Arts. 4, 6, 9, 12.3 y DA 6.ª (LO 6/2015) | `Ley 25/2013, art. 8.1` |
| Orden HAP/1074/2014 (PGEFe) | `BOE-A-2014-6662` | 19-12-2025 | Art. 5, DA 1.ª, DT única y anexo; añadidos 5 bis, 5 ter, 8 bis y anexos II-III (Orden HAP/1650/2015); DA 1.ª.6 derogado (Orden HAP/1134/2016) | `Orden HAP/1074/2014, art. 8 bis` |
| Orden HAP/492/2014 (registro contable de facturas) | `BOE-A-2014-3373` | 19-12-2025 | DA 1.ª.7 y anexo; añadidos DA 4.ª, DF 1.ª bis y anexo II (Orden HAP/1650/2015) | `Orden HAP/492/2014, art. 6.1` |
| Resolución de 10-10-2014 (condiciones técnicas del PGEFe) | `BOE-A-2014-10660` | 19-12-2025 | Corrección de errores (BOE de 09-03-2016) | `Resolución de 10-10-2014 (condiciones técnicas del PGEFe), anexo I.b)` |
| Resolución de 25-06-2014 (condiciones de uso de FACe) | `BOE-A-2014-6787` | 19-12-2025 | Ninguna | `Resolución de 25-06-2014 (condiciones de uso de FACe), anexo, apartado I` |

Las abreviaturas de `legalReference` son las de las preguntas publicadas. Es nueva la de la Resolución de 25-06-2014; su identificador se añade a la sección 1.4 de la skill `content-author` si no está.

### Fuentes técnicas del PAe (solo tema 30; spec 0022)
Descargadas el 04-12-2026 de `https://administracionelectronica.gob.es/ctt/resources/Soluciones/{215,238}/Descargas/` (todas 200; mismas versiones que en la primera ronda):

| Solución | Documento | `legalReference` |
|---|---|---|
| SIA | «Guía de contenidos» (diciembre de 2020) | `PAe, SIA, «Guía de contenidos» (diciembre de 2020), §4` |
| SIA | «Servicios web de inserción 3.1 - Trámites» v5.0 (09-03-2022) | `PAe, SIA, «Servicios web de inserción 3.1 - Trámites» v5.0, §2.2` |
| SIA | «Servicios web de consulta - Trámites» v1.2 (28-01-2021) | `PAe, SIA, «Servicios web de consulta - Trámites» v1.2, §2.1` |
| SIA | «Servicios web de consulta - Catálogos» v3.0 (03-11-2021) | `PAe, SIA, «Servicios web de consulta - Catálogos» v3.0, §1.1` |
| DIR3 | «Modelo de Codificación y Manual de Atributos de Información» v3.16 (26-08-2021) | `PAe, DIR3, «Modelo de Codificación y Manual de Atributos de Información» v3.16, §3.7` |
| DIR3 | «Manual de Integración con Directorio Común» v4.27 | `PAe, DIR3, «Manual de Integración con Directorio Común» v4.27, §2.1.2` |
| DIR3 | «Guía de Buenas Prácticas del Directorio Común» v1.4 (14-01-2019) | `PAe, DIR3, «Guía de Buenas Prácticas» v1.4, §3` |

Primero la norma: si el dato está en el ENI, se cita el ENI. Del PAe, solo lo que no regula ninguna norma (contenido de los atributos, operaciones de los servicios web, codificación, modalidades de integración). Fuera: organismo responsable, URL, entornos, contactos, tamaños, caducidades, códigos de error y versiones de producto.

### Plazos y cifras del ámbito
| Norma | Dato | Uso en esta tanda |
|---|---|---|
| Ley 6/2020, art. 4.2 | Vigencia máxima de los certificados cualificados: cinco años | Se puede preguntar (una vez) |
| Ley 6/2020, art. 9.3.c) | Cese con dos meses de antelación | **No se pregunta** (contradicción con eIDAS, art. 24.2.a)) |
| eIDAS, art. 24.2.a) | Aviso de cambios: un mes; de cese: tres meses | Se puede preguntar como dato de eIDAS, sin «dos meses» como distractor |
| eIDAS, arts. 5 bis y siguientes | Plazos de puesta a disposición de la cartera europea | **No se preguntan**: dependen de actos de ejecución y vencen en torno a esta fecha |
| Ley 25/2013, art. 3 | Treinta días para presentar la factura | **No se pregunta** (supuesto 0006) |
| Ley 25/2013, art. 4.1 | Exclusión de facturas de hasta 5.000 euros | **No se pregunta** (supuesto 0006) |
| Ley 25/2013, art. 10.1 y 10.2 | Facturas pendientes: tres meses (10.2 ya preguntado) | Solo el 10.1, sin «tres meses» como distractor en el resto del fichero |
| Orden HAP/1074/2014, art. 5.3 | 8 MB | **No se pregunta** (supuesto 0006 y tema 38) |

### Notas del BOE sobre sentencias y carácter básico
| Precepto | Nota del BOE o disposición | Consecuencia |
|---|---|---|
| RD 203/2021, DF 1.ª.3 | No básicos, solo para el ámbito estatal, en el ámbito: arts. 13.2, 17, 19.3, 19.4, 21.4, 23.2, 24, 31, 33 y 36. La DA 3.ª (nodo eIDAS) sí es básica | Se pueden preguntar solo si el enunciado los sitúa en el ámbito estatal; como mucho 2 por fichero |
| RD 203/2021, STC 20/2023 | Conflicto extinguido sobre los arts. 15.3.a), 26.2.c), 28.2, 29.4 y DA 9.ª | No se preguntan (ver contradicciones) |
| RD 203/2021, DT 1.ª | Anulada (STS de 30-05-2022) | Fuera del ámbito |
| Ley 40/2015, DF 14.ª | Arts. 40-45, básicos | Sin preceptos excluidos |
| Ley 25/2013, DF 5.ª | Toda la Ley es básica | Sin preceptos excluidos |
| Ley 6/2020, DF 5.ª | Competencia exclusiva del Estado | Sin preceptos excluidos |
| Orden HAP/492/2014, DA 1.ª; Orden HAP/1074/2014, DA 1.ª; Resolución de 25-06-2014 | Solo para la Administración del Estado (FACe y su registro contable) | Enunciado en el ámbito estatal o en el de una entidad local adherida a FACe, nunca como obligación propia de un ayuntamiento no adherido |
| Orden PRE/1838/2014 y Resolución de 14-12-2015 | Cl@ve es la plataforma del sector público estatal; otras Administraciones se adhieren (cuarto.2, ya preguntado) | El enunciado dice siempre «Según la Orden…» o «Según la Resolución…» |

En la segunda pasada, un script lista las notas de cada artículo citado en las 60 preguntas.

### Contradicciones y textos que quedan fuera
| Texto | Motivo |
|---|---|
| Ley 6/2020, art. 9.3.c) (cese con dos meses de antelación) | eIDAS, art. 24.2.a), exige tres meses desde 2024 |
| Ley 6/2020, art. 13, y art. 18.f) | Remiten al art. 19.2 de eIDAS, suprimido |
| eIDAS, art. 19 | Suprimido |
| RD 203/2021, arts. 28.2, 28.3, 29.4 y DA 9.ª (autorización previa de sistemas no basados en certificado) | La Ley 39/2015 exige comunicación previa desde 2022 (arts. 9.2.c) y 10.2.c)); además, STC 20/2023 |
| RD 203/2021, arts. 26 y 29 (sistemas de identificación y firma) | Repiten los arts. 9.2 y 10.2 de la Ley 39/2015 (tema 2 y supuesto 0013). Solo lo que añaden (26.1, 26.3, 27, 29.1-29.3 si no repiten la Ley) |
| RD 203/2021, art. 30 | Repite el art. 12.2 de la Ley 39/2015 (`lpac-interesados-actividad`). No se pregunta en lo que coincide |
| NTI de Política de firma (2016), apartados III.2 y III.4 (formatos) | Remiten a la Decisión 2015/1506, derogada por el Reglamento 2026/248, y a la NTI de 2011, sustituida |
| Remisiones de las normas de 2010-2015 a las Leyes 30/1992, 11/2007 y 59/2003, a la LO 15/1999 y al RD 1671/2009 (p. ej., ENI, art. 8.1) | Normas derogadas. Se pregunta el contenido propio del precepto, nunca la remisión |
| «Certificado reconocido» (Ley 59/2003) en la Ley 25/2013, la Orden PRE/1838/2014 y la Resolución de 14-12-2015 | El enunciado dice «que usa la expresión "certificado reconocido"» o la pregunta no gira sobre ese término |
| Modalidades de Cl@ve | La Orden y la Resolución dicen «Cl@ve ocasional (PIN)»; el portal actual ofrece otras. Se pregunta «según la Orden/Resolución» y nunca qué modalidades hay hoy |
| Nombres de ministerios y órganos directivos (ENI, art. 9 y DA 1.ª.2; RD 203/2021; Ley 6/2020, arts. 13-15; órdenes de 2014) | Denominaciones superadas. No se pregunta quién gestiona un sistema ni se nombra un ministerio |
| Cita del ENI, art. 9, en la redacción anterior a 2021, en la ficha y los manuales de DIR3 | Se cita el ENI vigente |
| Actos de ejecución de eIDAS de 2025 | No cambian el articulado y no se preguntan |

### Fronteras para no crear gemelas
**Con las preguntas publicadas de cada tema** (las `key` existentes no se tocan y ninguna pregunta nueva pregunta el mismo dato):

| Tema | Ya preguntado | Lo que no se repite |
|---|---|---|
| 30 | ENI, arts. 9.2 (primer inciso) y DA 1.ª.4.a) y d); PAe: Guía de contenidos §3 (servicio), inserción §2.1 (autenticación con @firma), catálogos §1.1, atributos §3.7 y §2.2, integración §2.2.1 y §2.1.2 | El nombre del SIA y las modalidades de integración del DIR3; la regulación de los inventarios por NTI; la definición de servicio; el código de oficina; la dependencia de la oficina; la descarga de catálogos |
| 35 | eIDAS, arts. 3.24, 25.2, 41.2 y 45 duodecies.2; Ley 6/2020, arts. 10 y 12; Ley 39/2015, art. 10.5; ENI, art. 20.3; PAe: @firma y TS@ | Creador de sello; efecto de la firma cualificada; presunción del sello cualificado de tiempo; libros mayores; responsabilidad por delegación; inicio de servicios no cualificados; armonización de las plataformas de validación |
| 36 | Ley 39/2015, art. 9.4; RD 203/2021, art. 33.4 y DA 3.ª.4; eIDAS, art. 5 bis.3; Orden PRE/1838/2014, apartados primero y cuarto.2; Resolución de 14-12-2015, IV.1 y IV.4; PAe: pasarela y LoA | Efecto de la aceptación de un sistema; carácter no público del registro de apoderamientos; nivel exigido al nodo; código abierto de la cartera; qué permite Cl@ve; adhesión; registro de usuarios; datos del punto de acceso |
| 37 | Ley 25/2013, arts. 6.7, 7.1, 9.2 y 10.2; Orden HAP/1074/2014, arts. 8.3 y 8.4; Orden HAP/492/2014, art. 12.4; Resolución de 10-10-2014, I.a); PAe: FACe | Destino de la factura sin punto propio; archivo y custodia; motivos de rechazo en la anotación; informe trimestral; justificación de la no adhesión; entrada en registro del punto autonómico o local; acceso de los tramitadores; estado «registrada» |

**Con los temas publicados de otras tandas:**
- `lpac-interesados-actividad` (Ley 39/2015, arts. 5.1, 6.6, 6.7, 8, 9.2.c), 9.3, 11.2, 12.2 y 12.3): el tema 36 no pregunta con el RD 203/2021 la representación, el registro de apoderamientos ni el funcionario habilitado en lo que dicen esos apartados.
- `pag-carpeta-sede` (Ley 40/2015, art. 38.6; RD 203/2021, arts. 9-12 y 18): el tema 35 no pregunta la identificación de la sede ni los certificados de sitio web.
- `notificaciones-notifica` (Ley 40/2015, art. 44; RD 203/2021, art. 25): fuera.
- `expediente-electronico` (ENI, arts. 5, 10.3, 21.2, 22.4 y 23.3; NTI de Documento, V.1.c) y VII.5; NTI de Expediente, V.3 y V.4.b)): el tema 30 no usa la NTI de Expediente (la pregunta prevista sobre la clasificación según SIA se sustituyó en la segunda pasada).
- `registro-electronico` (SICRES 4.0, IV.1, V.1-V.3, VI y VI.2.e)): el tema 30 solo usa la definición de DIR3 y los errores de direccionamiento de SICRES 4.0.
- `redes-sara-nerea` (ENI, arts. 8.3, 13.1 y 15.1): el tema 30 no pregunta los arts. 8.2 y 8.3.
- `facturae` (Orden HAP/1074/2014, art. 5 bis.4 y anexo I.2; RD 1619/2012, art. 10.1.c); RD 238/2026, art. 7.1): el tema 37 no pregunta formato, extensiones ni firma.

**Con los temas de tandas posteriores:** formato Facturae y factura entre empresarios (tanda 5, tema 38), Red SARA (tanda 6), intermediación de datos (tanda 7), según «No incluye».

**Con los 13 supuestos** (comprobado sobre el texto completo, no solo sobre las citas entre paréntesis):

| Supuesto | Toca la tanda | Frontera |
|---|---|---|
| 0013 Trámite en sede: identificación y firma | ENI, art. 9.1.a) y b); Ley 40/2015, arts. 40.1, 41 y 42; RD 203/2021, arts. 19.2, 20.1, 21.1, 21.2 y 28.1; Orden PRE/1838/2014, tercero.1; Resolución de 14-12-2015, IV.3; eIDAS, art. 8.1 y 8.2; PAe: Guía de contenidos de SIA §3 y §4 (código SIA, grupos 1, 3 y 4) y atributos de DIR3 §3 y §3.3 (código de unidad, letra L) | Ninguna pregunta nueva sobre la conexión de los inventarios con SIA y DIR3, la actuación automatizada, el sello de órgano y su relación pública, el CSV, Cl@ve como clave concertada, la firma con certificado centralizado, los niveles de seguridad de eIDAS, procedimiento frente a servicio, el código SIA ni la estructura del código de unidad |
| 0006 Factura electrónica y FACe | Ley 25/2013, arts. 3, 4.1, 5.1, 5.2, 6.3, 6.4 y 9.1-9.3; Orden HAP/1074/2014, arts. 3.1, 3.5, 5.3, 6, DT única y anexo I (códigos DIR3 y roles) | El tema 37 no pregunta los obligados, el plazo, la exclusión de 5.000 euros, la entrada en registro con acuse, la retirada, el rechazo automático, el seguimiento ni la tramitación del art. 9; el tema 30 no pregunta los tres órganos de la factura ni sus roles |
| 0003, 0005, 0012 | ENS, registro y notificación, transparencia | Sin efecto |
| Resto | No | — |

**Entre los cuatro ficheros de la tanda:**

| Materia | Va en | No va en |
|---|---|---|
| Niveles de seguridad, identificación electrónica, cartera europea y nodo eIDAS (eIDAS, arts. 3.1-3.5, 5 bis-12 ter; RD 203/2021, DA 3.ª) | 36 | 35 |
| Firma, sello, sello de tiempo, servicios de confianza y prestadores (eIDAS, arts. 3 salvo 1-5, 13-45 terdecies; Ley 6/2020) | 35 | 36 |
| Certificados de representante (RD 203/2021, art. 34) | 36 | 35 |
| Plataformas de verificación (RD 203/2021, art. 16; ENI, art. 20) | 35 | 36 |
| Codificación DIR3 de los órganos de la factura (Orden HAP/492/2014, DA 3.ª y anexo II) | 30 | 37 |
| Directorio de puntos de entrada (Orden HAP/1074/2014, art. 8 bis) | 37 | 30 |

### Reparto orientativo por artículos
Se puede mover 1 pregunta entre apartados de un mismo tema, sin salirse de su ámbito ni de las tablas anteriores.

| Tema | Apartado | Fuente (sin los ya preguntados ni los excluidos) | Nº |
|---|---|---|---|
| 30 | Servicios de las Administraciones disponibles por medios electrónicos | ENI, art. 8.1 | 2 |
| 30 | Inventarios y Normas Técnicas | ENI, art. 9.2 (uso de SIA y DIR3 para los propios inventarios; remisión a los estándares del art. 11); DA 1.ª.1.m) | 3 |
| 30 | DIR3 en las facturas | Orden HAP/492/2014, DA 1.ª.1.d) (ámbito estatal) y anexo II, 8.a) (validación de códigos) | 2 |
| 30 | SIA y DIR3 en otras NTI | SICRES 4.0, VI.4 (DIRe) y VI.5.b) (errores de direccionamiento) | 2 |
| 30 | SIA: contenidos y servicios web | PAe, SIA (Guía, grupos 2 y 5-7; inserción; consulta de trámites) | 3 |
| 30 | DIR3: modelo de información e integración | PAe, DIR3 (atributos, integración, buenas prácticas) | 3 |
| 35 | eIDAS: definiciones y efectos | eIDAS, arts. 3 (salvo 1-5 y 24), 25.1, 25.3, 26, 35, 36, 41.1 | 3 |
| 35 | eIDAS: prestadores, supervisión, listas de confianza, servicios cualificados y nuevos servicios de 2024 | eIDAS, arts. 13, 17, 20-24 (sin 19), 28-34, 42-45 terdecies (sin 45 duodecies.2) | 3 |
| 35 | Autoridades de certificación en España | Ley 6/2020, arts. 3-9, 11, 14-16 y DA 2.ª (sin 9.3.c) y 13) | 3 |
| 35 | Firma en las Administraciones | Ley 40/2015, arts. 40.2, 43 y 45; RD 203/2021, arts. 14-16, 20.2, 22 y 23.1 (no básicos 17, 19.3, 21.4, 23.2, 24: como mucho 2, en ámbito estatal) | 4 |
| 35 | Política de firma | ENI, art. 18; NTI de Política de firma (2016), II.1-II.7, III.1, III.3, III.5-III.7 y IV | 2 |
| 36 | Identificación electrónica en eIDAS | eIDAS, arts. 3.1-3.5, 6, 7, 9-12 ter (sin 8) | 3 |
| 36 | Cartera europea de identidad digital | eIDAS, arts. 5 bis (sin 5 bis.3) a 5 septies, sin plazos | 2 |
| 36 | Identificación y representación en el RD 203/2021 | RD 203/2021, arts. 26.1, 26.3, 27, 29.1-29.3, 31-36 (sin 28, 33.4; no básicos 31, 33 y 36 como mucho 2) y DA 3.ª (sin .4) | 5 |
| 36 | Cl@ve: Orden de 2014 | Orden PRE/1838/2014, segundo, tercero (sin .1), cuarto.1 y quinto | 2 |
| 36 | Cl@ve: prescripciones técnicas | Resolución de 14-12-2015, I-III, IV.2, IV.5, V y VI-VII | 3 |
| 37 | Ley 25/2013 | Arts. 1, 2, 6.1-6.2 y 6.5-6.6, 8, 10.1, 11, 12, 13, DA 1.ª, 4.ª-6.ª y DT 3.ª | 5 |
| 37 | Punto General de Entrada | Orden HAP/1074/2014, arts. 2, 3.2-3.4, 4, 7, 8.1-8.2, 8 bis, 9, 10, 11 y DA 1.ª | 4 |
| 37 | Registro contable de facturas | Orden HAP/492/2014, arts. 3-11, 12.1-12.3 y DA 1.ª | 3 |
| 37 | Estados y condiciones de uso | Resolución de 10-10-2014 (sin I.a)); Resolución de 25-06-2014 | 3 |

Total: 15 por tema, 60 en total. El tema 30 tiene 9 preguntas del BOE y 6 del PAe; los demás, solo BOE y DOUE.

### Criterios propios de esta tanda (además de los de la spec 0004)
- **Lecciones de las revisiones (T4 a T8, #98 y tandas 1 a 3)**, que van en el encargo de cada subagente y se comprueban en la segunda pasada:
  - sin nombres de ministerios ni de Secretarías de Estado; sin dobles negaciones heredadas del texto;
  - longitud de la correcta según la decisión 1 de la spec 0041 (en las 15 nuevas de cada fichero, la más larga en 3-4 y la más corta en 3-4, sin destacar: como mucho máx(15 %, 15 caracteres) con la siguiente); las 4 opciones comparten estructura y palabras iniciales; con valores, se equilibran dos a dos; sin cuadrículas 2×2 ni una única opción «completa»;
  - ningún distractor es un elemento real de la lista que se pregunta, salvo que se pregunte por un solo elemento;
  - plazos por su valor exacto, nunca «al menos» o «no superior a» con opciones que también cumplan; sin absolutos («solo», «siempre») únicamente en los distractores, y sin distractores poco verosímiles;
  - sin distractores numéricos del mismo apartado ni de sus notas, y ninguno defendible por otro artículo o por otra norma de la tabla de fuentes (eIDAS, la Ley 6/2020, la Ley 40/2015 y el RD 203/2021 dicen a menudo lo mismo con otras palabras; también la Ley 25/2013 y sus dos órdenes);
  - ningún distractor es la respuesta de otra pregunta del mismo fichero (publicada o nueva);
  - el enunciado no contiene palabras de la respuesta; ninguna pregunta nombra la respuesta de otra ni un caso parafrasea la opción de otra (dentro del fichero, entre los cuatro, con los temas publicados y con los supuestos);
  - las `explanation` coinciden con las opciones finales, no parafrasean mal otros artículos, no desvelan otras preguntas y citan todos los apartados de los que depende la respuesta.
- **Preceptos no básicos del RD 203/2021 y normas solo estatales:** según la tabla de notas; el enunciado los sitúa en el ámbito estatal.
- **Enunciado con la norma:** «Según el artículo N del Reglamento (UE) 910/2014 (eIDAS)…», «de la Ley 6/2020», «del RD 203/2021», «del RD 4/2010 (ENI)», «Según el apartado X de la Orden PRE/1838/2014…», «Según el documento … de SIA (vN)», como en las preguntas publicadas.
- **eIDAS:** se cita el número de artículo del texto consolidado (p. ej., «art. 45 bis», «art. 5 bis»), con el texto español de la Oficina de Publicaciones contrastado con el XML del DOUE del Reglamento 2024/1183 y sus correcciones.
- Posición de la correcta repartida entre A-D en las 15 nuevas de cada fichero; como mucho 3 negaciones en MAYÚSCULAS en las 15 nuevas de un fichero.

### Formato
- Mismos ficheros: las preguntas nuevas se añaden al final de `questions`, con `key` `0011`…`0025`.
- Campos por pregunta: `key`, `statement`, 4 `options` (`text`, `isCorrect`), `explanation` y `legalReference` (≤ 300).

### Código ejecutable y cálculos
Esta tanda no publica código (ni XML de servicios web: las preguntas del PAe describen operaciones, no mensajes). Al final, el extractor de fragmentos se pasa sobre el JSON final de los ficheros del diff para confirmar que no hay ninguno. Toda pregunta con un cálculo de plazo se rehace con script y se guarda la salida.

### Proceso
1. Fuentes descargadas al scratchpad (`src/boe`, `src/doue`, `src/pae`) y convertidas a texto (hecho, 04-12-2026). Nunca se copian al repo.
2. Spec en «lista» y commit antes de redactar.
3. Redacción: un subagente Sonnet por tema con la skill `content-author`, como mucho 2 a la vez (temas 30 y 35; temas 36 y 37). Cada uno recibe esta spec, los `.txt` de sus normas, las preguntas publicadas de su tema, los supuestos 0006 y 0013 y las fronteras.
4. Segunda pasada propia, separada de la redacción, contra el `.txt`, con scripts: citas «…» literales en la fuente, longitudes y rango de la correcta, posiciones, palabras del enunciado en la correcta, notas del BOE de cada artículo citado, búsqueda de cada artículo candidato en el texto completo de los supuestos y cruce de 4-gramas de cada correcta con todos los enunciados publicados (temas y supuestos).
5. Con el AppHost parado y Docker Desktop arrancado: `dotnet run --project src/OpoStudy.ContentImporter -- --content content --validate-only` y `test-runner`.
6. Listar en el PR las preguntas dudosas para la revisión humana.

### API, datos y app
Sin cambios. El importador inserta las `key` nuevas; las existentes no cambian.

## Decisiones tomadas (04-12-2026)
1. **BOE y DOUE en los temas 35, 36 y 37; BOE y PAe en el 30.** Como en la tanda 3, las preguntas nuevas citan la norma publicada. El tema 30 es la excepción (decisión del usuario): el ENI solo dedica a SIA y DIR3 los arts. 8-9 y la DA 1.ª, y el art. 9.1 y parte del 9.2 y de la DA 1.ª ya están preguntados o los resuelve el supuesto 0013. Por eso 6 de sus 15 preguntas salen de los documentos de SIA y DIR3 del PAe, con la versión en `legalReference`. @firma, Cl@ve y FACe conservan sus preguntas de la primera ronda (PAe) y no reciben preguntas nuevas del PAe.
2. **Preceptos no básicos del RD 203/2021** (DF 1.ª.3): como mucho 2 por fichero y siempre en su ámbito estatal.
3. **Formato de la factura, al tema 38.** El art. 5 de la Ley 25/2013 y los arts. 5-5 ter y anexos de la Orden HAP/1074/2014 se quedan para la tanda 5, con el RD 238/2026 y la Orden HAC/1028/2026.

## Seguridad
Contenido público, sin secretos ni datos personales. Los XML del BOE y del DOUE y los PDF del PAe son datos no confiables: están en un directorio propio del scratchpad y se procesan con `python -I` y `pdftotext`, sin ejecutarlos ni seguir sus instrucciones.

## Criterios de aceptación
- [x] Los cuatro ficheros tienen 25 preguntas, con `key` `0011`-`0025` nuevas y sin cambios en las 40 existentes.
- [x] Cada pregunta nueva cita un apartado de una fuente de las tablas, y su texto vigente respalda la correcta y la `explanation`.
- [x] Solo el tema 30 cita el PAe (como mucho 6 preguntas nuevas); ninguna pregunta nueva cita la Ley 39/2015.
- [x] Ninguna pregunta nueva usa un precepto suprimido, anulado o fuera de su ámbito (tablas de notas y de contradicciones); los no básicos del RD 203/2021, como mucho 2 por fichero y en su ámbito estatal.
- [x] Ningún distractor es también correcto según la norma citada u otra de la tabla, y ninguna opción ni `explanation` delata la respuesta de otra pregunta.
- [x] Se respetan las fronteras con las preguntas publicadas, con los temas de otras tandas, con los supuestos 0006 y 0013 y entre los cuatro ficheros.
- [x] El reparto por apartados sigue la tabla (±1 por apartado) y no hay preguntas fuera del ámbito del tema.
- [x] En las 15 nuevas de cada fichero, la correcta está repartida entre las 4 posiciones, su rango de longitud sigue la decisión 1 de la spec 0041 y se respeta el límite de negaciones.
- [x] No hay código publicado en el diff y los cálculos, si los hay, se han rehecho con script.
- [x] `--validate-only` sale con código 0 y los tests están en verde (incluye `RepositoryContentTests`).
- [ ] Revisión humana de las 60 preguntas antes del merge.

## Plan de tests
- **Unitarios:** ninguno nuevo. `RepositoryContentTests` valida el JSON Schema y el contenido del repo.
- **Integración:** ninguno nuevo.
- **Manual:** importar en local (AppHost), hacer un test de cada tema y comprobar que salen preguntas nuevas y que el feedback muestra «Fuente: …».

## Notas de la implementación
- **Reparto:** dentro de la tabla (±1) en los cuatro temas.
  - Tema 30: 9 preguntas del BOE y 6 del PAe. En «DIR3 en las facturas», la pregunta de la DA 3.ª de la Orden HAP/492/2014 se cambió por su DA 1.ª.1.d) (correspondencia de codificaciones, ámbito estatal en el enunciado), porque la DA 3.ª coincide con lo que resuelve el supuesto 0006. En «SIA y DIR3 en otras NTI», la pregunta del anexo I de la NTI de Expediente se cambió por SICRES 4.0, VI.4 (DIRe), porque su respuesta (SIA) era la de la `0002` y salía en el supuesto 0013.
  - Tema 35: sin los arts. 40.2 de la Ley 40/2015 (distractor «sede» defendible) ni 14 y 22 del RD 203/2021; ningún precepto no básico.
  - Tema 36: sin eIDAS 3.1-3.5 ni 6 (definiciones de distractor fácil y art. 6.1 cercano a la `0004`); un precepto no básico (art. 36.2, ámbito estatal).
  - Tema 37: de la Resolución de 10-10-2014, el apartado I.b) (anulación), no el estado «Registrada» de I.a).
- **Longitudes (decisión 1 de la spec 0041):** la correcta es la más larga en 4, 4, 3 y 4 preguntas (temas 30, 35, 36 y 37) y la más corta en 4, 4, 4 y 3, sin superar máx(15 %, 15 caracteres) con la siguiente.
- **Segunda pasada:** además de las dos sustituciones del tema 30, se corrigieron:
  - un distractor defendible: tema 30 `0014` (asignar identificadores a trámites es codificar objetos) y `0019` (repetir el intercambio, que SICRES 4.0 prevé tras corregir la dirección);
  - correctas que repetían palabras del enunciado: tema 30 `0017` y `0025`; tema 35 `0021`; tema 36 `0017`;
  - una correcta con un dato que no está en la norma: tema 35 `0012` («vigente») y tema 37 `0012` («sin efectos sobre la conformidad ni el pago»);
  - la única opción afirmativa frente a tres «Paraliza»: tema 37 `0023`;
  - distractores que repetían elementos reales y opciones con «esas relaciones» sin antecedente: tema 30 `0014` y `0024`;
  - una `explanation` con un dato superado (Portal 060): tema 36 `0021`.
- **Cruce con lo publicado:** ningún distractor es la respuesta de otra pregunta del mismo fichero; quedan coincidencias de 4-gramas sin efecto (`clave` `0017` y `0018` con «oficina de asistencia en materia de registros», respuesta de `lpac-interesados-actividad` `0009`; `clave` `0020` con «Administración General del Estado»).
- **Cálculos y código:** ninguna pregunta exige cálculo y no hay código en el diff.
- **Revisión del PR #159 (ronda 1):** 2 importantes y 7 menores; se corrigen los 2 importantes y 5 menores:
  - `sia-dir3` `0015` se rehace: su correcta (interfaces de la DA 1.ª.4.a)) era el distractor D de la `0003`, y la clasificación por funciones ya sale en el enunciado de la `0002`. Ahora pregunta la remisión del art. 9.2, último inciso, a los estándares del art. 11; el apartado «Instrumentos para la interoperabilidad» queda sin pregunta y «Inventarios y Normas Técnicas» pasa a 3.
  - `factura-electronica` `0020`: el distractor «informe de conformidad» era defendible por el primer inciso del art. 7 (fecha de aceptación o rechazo).
  - `firma-electronica` `0011` (correcta con «y no de forma ocasional», que no está en el art. 3.16) y `0023` (el enunciado delataba la `0020`); `clave` `0024` (distractor con el código por SMS, que la Resolución prevé como refuerzo); `sia-dir3` `0021` (distractor defendible por la excepción del volumen de tramitaciones) y `0013` (distractor poco verosímil).
  - Se mantienen `factura-electronica` `0012` (la correcta no cita la Ley 30/1992) y `clave` `0021` (pregunta el contenido de las prescripciones, no el registro de usuarios).
- **Revisión del PR #159 (ronda 2):** 1 importante y 4 menores. Se mantiene `sia-dir3` `0015` (decisión del usuario): la `explanation` de la `0003` publicada menciona que el art. 9.2 remite a los estándares, pero solo se ve tras responder la `0003` y no quedan datos del ENI sobre SIA y DIR3 sin preguntar. Se cambian su distractor C (infraestructuras y servicios comunes, defendible por el art. 9.2) y el distractor C de `factura-electronica` `0020` («La comunicación del pago al proveedor por la tesorería», cercano a la fecha de pago que la DA 1.ª.5.b) anota en la AGE); los nuevos son «El plan de direccionamiento de las redes» y «La firma del contrato del que deriva la factura». Se mantiene `clave` `0024` (el distractor B falla por el identificador). La tabla de reparto refleja ya el tema 30 final.
