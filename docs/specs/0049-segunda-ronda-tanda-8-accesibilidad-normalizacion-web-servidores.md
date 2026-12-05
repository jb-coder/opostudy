# 0049 — Contenido, 2.ª ronda, tanda 8: accesibilidad, normalización, HTML/CSS/JavaScript y servidores web (temas 17, 18, 21 y 25)

- **Issue:** #126 (sub-issue de #97)
- **Milestone:** v0.8.0
- **Estado:** lista

> Octava tanda de la segunda ronda de preguntas (plan completo en la spec 0040). Solo contenido: sin cambios de código, de esquema ni de modelo.
> Reglas canónicas: formato en la spec 0003, criterios de calidad y proceso en la spec 0004, fuentes técnicas en la spec 0022. Modelos: spec 0048 (tanda 7 de esta ronda), spec 0041 (decisión 1, longitudes), spec 0028 (primera ronda de los temas 17 y 18) y spec 0030 (primera ronda de los temas 21 y 25: fuentes, contradicciones, fronteras con los temas 19, 20 y 22 y entornos de ejecución, que siguen vigentes). Procedimiento: skill `content-author`.

## Objetivo
Llevar a 25 preguntas los temas 17, 18, 21 y 25 (60 preguntas nuevas). Los temas 17 y 18 se redactan contra el BOE y el DOUE (y el 17, también contra el W3C); los temas 21 y 25, contra su fuente técnica, con los fragmentos de HTML, CSS, JavaScript, configuración de servidores, PHP y SQL ejecutados en contenedores.

## Recuento actual (`topics/*.json`, 05-12-2026)
820 preguntas: 28 temas con 25 y 12 temas con 10. Los temas 17, 18, 21 y 25 tienen 10 cada uno (`0001`-`0010`). Tras esta tanda: 880.

## Alcance
**Incluye:**
- `topics/accesibilidad-usabilidad.json`, `topics/normalizacion.json`, `topics/html-css-javascript.json` y `topics/servidores-web.json`: 15 preguntas nuevas cada uno (`0011`-`0025`).
- **Corrección de fecha en `html-css-javascript`** (decisión 4): en las `legalReference` de `0001`-`0003`, «HTML Living Standard (WHATWG, 25-11-2026)» pasa a «(WHATWG, 05-12-2026)», tras comprobar que los apartados citados (§4.3.2, §4.12.1, §4.10.19.6) siguen respaldando la correcta y la `explanation`. Ni las `key` ni los enunciados, opciones o `explanation` cambian.

**No incluye:**
- Preguntas de otros temas (tandas 9 y 10).
- La EN 301 549 como objeto de pregunta (decisión 1).
- Lo que las specs 0028 y 0030 dejaron fuera y sigue fuera: Ley 11/2023 y RD 193/2023 (accesibilidad de productos y servicios); propuestas no aprobadas (COM(2026) 780, revisión del Reglamento 2019/881); los temas 19, 20 y 22 (Java, .NET y lenguaje PHP); MVC (tema 23).
- Cambios en `exam.json`, en el JSON Schema, en el importador o en la app.

## Diseño
### Ámbito (enunciado del BOP, `title` en `exam.json`)
- **Tema 17 (Tema 9 del Bloque II-A).** Accesibilidad y usabilidad. W3C. Diseño universal. Diseño web adaptativo.
- **Tema 18 (Tema 10).** Organizaciones de normalización. Pruebas de conformidad y certificación.
- **Tema 21 (Tema 13 del Bloque II-B).** Desarrollo web con HTML y CSS. Lenguaje JavaScript.
- **Tema 25 (Tema 17).** Servidores web. Tecnologías para el desarrollo de aplicaciones web. Aplicaciones en entornos PHP y MySQL.

### Fuentes normativas (descargadas el 05-12-2026 al scratchpad, todas con respuesta 200)
BOE, con la API de legislación consolidada; DOUE, con el servicio de contenidos de la Oficina de Publicaciones (`publications.europa.eu/resource/celex/…`, en español). EUR-Lex responde 202 sin contenido a las descargas automáticas: no se elude y no se usa.

| Norma | Identificador | Versión | `legalReference` | Temas |
|---|---|---|---|---|
| RD 1112/2018 | `BOE-A-2018-12699` | Texto original, con las notas de la STC 100/2019 | `RD 1112/2018, art. 7.3` | 17 |
| RDLeg 1/2013 | `BOE-A-2013-12632` | Art. 2 vigente desde 23-10-2026 (Ley 4/2026) | `RDLeg 1/2013, art. 2.m)` | 17 |
| Decisión de Ejecución (UE) 2018/1523 (modelo de declaración de accesibilidad) | `CELEX 32018D1523` | Sin modificaciones; corrección de 2019 (comprobada) | `Decisión de Ejecución (UE) 2018/1523, anexo, «Situación de cumplimiento»` | 17 (**nueva**, decisión 2) |
| Decisión de Ejecución (UE) 2018/1524 (metodología de seguimiento) | `CELEX 32018D1524` | Sin modificaciones; correcciones de 2018 y 2019 | `Decisión de Ejecución (UE) 2018/1524, anexo I, punto 1.2` | 17 (**nueva**, decisión 2) |
| Reglamento (UE) 1025/2012 | `CELEX 02012R1025-20241213` | Consolidado de 13-12-2024; la corrección de 2025 es solo de la versión italiana | `Reglamento (UE) 1025/2012, art. 10.1` | 18 |
| Ley 21/1992, de Industria | `BOE-A-1992-17363` | Art. 8.11 de 2014 (Ley 32/2014), arts. 15-16 de 2014, art. 19 de 2009 | `Ley 21/1992, art. 19.1` | 18 |
| RD 2200/1995 | `BOE-A-1996-2468` | Arts. 9, 20, 23, 26, 29, 31, 34, 36 y 39 de 2010; arts. 10-11 y 41-45 de 2015 | `RD 2200/1995, art. 20` | 18 |
| Reglamento (CE) 765/2008 | `CELEX 02008R0765-20210716` | Consolidado de 16-07-2021 (Reglamento 2019/1020) | `Reglamento (CE) 765/2008, art. 6.1` | 18 |
| Decisión 768/2008/CE (marco común de comercialización) | `CELEX 32008D0768` | Sin modificaciones; las correcciones de 2025 son de las versiones rumana y alemana | `Decisión 768/2008/CE, anexo II, módulo A` | 18 (**nueva**, decisión 3) |
| Reglamento (UE) 2019/881 | `CELEX 02019R0881-20250204` | Consolidado de 04-02-2025 (Reglamento 2025/37); la corrección de 2026 es solo de la versión checa | `Reglamento (UE) 2019/881, art. 52.1` | 18 |
| RD 1715/2010 | `BOE-A-2011-398` | Sin modificaciones | No se usa: su artículo único ya está preguntado (`normalizacion` `0008`) | — |

**EN 301 549 V4.1.1 (issue, criterio 4; spec 0040, decisión 4): sigue sin citarse en el DOUE a 05-12-2026.** Comprobado en el punto SPARQL de la Oficina de Publicaciones: la Decisión de Ejecución (UE) 2018/2048 solo tiene la modificación 2021/1339 (V3.2.1) y dos correcciones de 2019, y no hay ningún acto de 2025 o 2026 que cite la «301 549», la Directiva 2016/2102 o la Decisión 2018/2048 en su título (solo dos sentencias por incumplimiento de la Directiva).

### Fuentes técnicas (spec 0022; descargadas el 05-12-2026, todas con respuesta 200)
| Fuente | Versión vigente | `legalReference` | Temas |
|---|---|---|---|
| W3C WCAG 2.2 | Recomendación de 12-12-2024 (sin revisión posterior) | `WCAG 2.2, criterio 2.5.8` | 17 |
| W3C Media Queries Level 3 | Recomendación de 21-05-2024 | `W3C Media Queries Level 3, §2` | 17 |
| W3C Process Document | 18-08-2025 (sigue siendo el vigente) | `W3C Process Document (2025), §6.2` | 17 |
| HTML Living Standard (WHATWG) | 05-12-2026 | `HTML Living Standard (WHATWG, 05-12-2026), §4.4.13` | 21 |
| DOM Living Standard (WHATWG) | 04-12-2026 | `DOM Living Standard (WHATWG, 04-12-2026), §2.9` | 21 |
| CSS: CSS 2 (última revisión), Cascade 4, Values 3, Variables 1, Box 3, Flexbox 1, Color 4 (CSS Snapshot 2026, §2.1) | Las mismas (UI 3 es recomendación desde 07-04-2026) | `CSS 2 (W3C), §8.3.1`; `CSS Cascade 4 (W3C), §7.3` | 21 |
| ECMA-262 | 17.ª edición (ECMAScript 2026, junio de 2026) | `ECMA-262 (2026), §14.3.1` | 21 |
| RFC 9110, 9111 y 9112 | STD 97-99 (junio de 2022), sin actualizar | `RFC 9110, §15.4.5` | 25 |
| RFC 6265 | Abril de 2011. La 6265bis (borrador 22) sigue en la cola del RFC Editor («Final Approval Pending») | `RFC 6265, §5.2.2` | 25 |
| RFC 8259 y RFC 3875 | STD 90 (2017) y RFC informativa (2004) | `RFC 8259, §4` | 25 |
| Apache HTTP Server | 2.4.71 (11-11-2026) | `Apache HTTP Server 2.4, «mod_rewrite», RewriteRule` | 25 |
| nginx | 1.30.8 estable, 1.31.10 principal | `Documentación de nginx, «Module ngx_http_core_module», directiva try_files` | 25 |
| Manual de PHP | 8.6 con soporte activo; se pregunta lo que es igual en la 8.5 y la 8.6 | `Manual de PHP, «PDOStatement::rowCount»` | 25 |
| MySQL | 9.7.4 LTS (20-10-2026); 8.4 LTS; 26.10 Innovation | `MySQL 9.7, «INSERT ... ON DUPLICATE KEY UPDATE Statement»` | 25 |

Notas:
- **WCAG 2.2:** las preguntas dicen «Según las WCAG 2.2» y nunca que el RD 1112/2018 las exija (spec 0028). Se preguntan por concepto o criterio estable; el número del criterio puede ir en el enunciado entre paréntesis, como en las publicadas. Las notas «Understanding» y WCAG-EM no son fuente.
- **Living Standards:** se pregunta el núcleo estable y la `legalReference` lleva la fecha del texto descargado.
- **nginx:** solo lo que la página no marca como nuevo desde la 1.29 y que se ejecuta igual en la 1.30 y la 1.31.
- **MySQL:** se cita la 9.7 (LTS) y se pregunta solo lo que es igual en la 8.4 y la 26.10, que también se ejecutan (spec 0030, decisión 2).
- **Fuentes en inglés:** se citan traducidas y sin comillas angulares; el término original, entre paréntesis si hace falta.
- **Datos volátiles excluidos:** ministerios y órganos de la AGE, fechas de plazos ya vencidos (RD 1112/2018, arts. 17.6 y 18.3, DF 5.ª), valores por defecto de configuración, versiones de productos, rutas de instalación, nombres de paquetes y URL.

### Notas del BOE sobre carácter básico (RD 1112/2018, STC 100/2019)
No obligan a una entidad local andaluza y no se preguntan: arts. 12.1, 12.3, 12.4 y 12.6; art. 13 (inciso del apartado 1 y apartados 2 a 6); art. 15.3; art. 16.2; primera frase del art. 17.4; inciso del art. 19.3; inciso de la DA 2.ª; DT única. Los arts. 12.2, 12.5, 16.3 y 19.1 sí son básicos.

### Contradicciones y textos que quedan fuera
Siguen todas las de las specs 0028 (temas 17 y 18) y 0030 (temas 21 y 25). Además:

| Texto | Motivo |
|---|---|
| EN 301 549 (cualquier versión) y Decisiones 2018/2048 y 2021/1339 | La V3.2.1 ya la pregunta el supuesto 0009 (apartado 3) y la V4.1.1 no está citada (decisión 1) |
| RD 1112/2018, art. 6.2-6.4 | EN 301 549 V1.1.2, superada (spec 0028) |
| RD 1112/2018, arts. 18 y 19.2-19.3 y 20.1 | Nombran un ministerio |
| RD 1112/2018, art. 3.4 (otra exclusión como respuesta) | Gemela de `accesibilidad-usabilidad` `0001`. Solo cabe un caso que aplique una exclusión distinta de la e) |
| Contraste (1.4.3, 1.4.6, 1.4.11) y reflujo (1.4.10) de las WCAG | `accesibilidad-usabilidad` `0007` y `0009`; 3:1, 6:1 y 7:1 son sus distractores |
| WCAG 2.2: criterios 1.1.1, 1.3.5, 2.4.4, 3.1.1 y 3.3.2 | Supuesto 0009 (apartado 2) |
| WCAG 2.2: requisito de conformidad 1 (niveles) | `accesibilidad-usabilidad` `0006` |
| W3C Process: etapas FPWD, WD, CR y REC como respuesta | Opciones de `accesibilidad-usabilidad` `0010` |
| RDLeg 1/2013, art. 2.l) (diseño universal) | `accesibilidad-usabilidad` `0005`. La de ajustes razonables (2.m) no puede tener como respuesta «modificaciones y adaptaciones que cada persona solicite», que es un distractor de esa pregunta |
| Ley 21/1992, art. 8: definiciones de norma, certificación, homologación, inspección, auditoría de la calidad y calibración como respuesta | Son distractores de `normalizacion` `0001` y `0004` |
| ISO, IEC y UIT como respuesta; CEN como respuesta a «organización europea» | Opciones de `normalizacion` `0003` |
| Reglamento 765/2008: control, retirada y expedición de certificados de acreditación como respuesta | Distractores de `normalizacion` `0007` |
| Reglamento 2019/881: autoridad nacional de certificación, organismo acreditado y GECC como responsables de la autoevaluación | Opciones de `normalizacion` `0010` |
| Decisión 768/2008/CE como norma directamente aplicable | Es un marco para la legislación sectorial: el enunciado dice «Según la Decisión 768/2008/CE…» y nunca que un producto concreto deba usar un módulo |
| HTML: `article`, `section`, `nav` y `aside` como respuesta; `action`, `enctype` y `target` del formulario | Opciones de `html-css-javascript` `0001` y `0003` |
| HTML: `label`, `required`, `pattern`, `type="email"`, `novalidate`, algoritmo de envío del formulario; `fetch`, `response.ok`, `preventDefault()` y `textContent` | Supuesto 0011 (apartado 1) y `html-css-javascript` `0003` |
| CSS: especificidad, `box-sizing` y reparto de `flex-grow` | `html-css-javascript` `0004`-`0006` |
| CSS: consultas de medios, píxel CSS y unidades de la ventana | Tema 17 (spec 0030) |
| JavaScript: igualdad laxa (`==`) | Ya está en `php` `0001` (spec 0030: solo en uno de los dos) |
| JavaScript: `async`/`await` como objeto | Ya está en `dotnet` (spec 0030: solo en uno de los dos) |
| JavaScript: `typeof`, `this` en un método extraído, clausuras de `var` en un bucle y orden de promesas | `html-css-javascript` `0007`-`0010` |
| `Array.prototype.sort` sin función de comparación sobre valores no numéricos de distinto tipo | El orden de los `undefined` y los huecos es fácil de discutir; si entra, solo con números o solo con cadenas |
| HTTP: 405, 501, 406, 415; PUT idempotente; método «seguro» como respuesta con el texto «su semántica es de lectura» | Opciones de `servidores-web` `0001` y `0002` |
| HTTP: 400, 404 y 409 como respuesta | Supuesto 0001 (spec 0030) |
| RFC 9111: `no-cache`, `no-store`, `private` y `no-transform` como respuesta | Opciones de `servidores-web` `0003` |
| Apache: elección del host virtual por nombre, orden de combinación de secciones, `mod_proxy_fcgi`, `Redirect permanent`, `SetHandler "proxy:fcgi://…"`, `mod_ssl` y `httpd -t` | `servidores-web` `0004`, `0005` y `0007`, y supuesto 0011 (apartado 3) |
| nginx: prioridad entre `location` (prefijo, expresión regular, `=` y `^~`) y `fastcgi_pass` | `servidores-web` `0006` (gemela) y supuesto 0011 |
| PHP y MySQL: inyección y concatenación, `bindValue()` frente a `bindParam()` por el entrecomillado, confirmación implícita, `REPLACE`, transacción con `FOR UPDATE`, `UNIQUE` contra reservas duplicadas, error 1062, `ATTR_ERRMODE` y `ATTR_EMULATE_PREPARES` | `servidores-web` `0008`-`0010` y supuesto 0011 (apartado 2) |
| MySQL: `TRUNCATE` y `GRANT` | `bases-de-datos-sql` ya pregunta `TRUNCATE` (identidad) y `GRANT` (revocación) en PostgreSQL |

### Fronteras para no crear gemelas
**Con las preguntas publicadas de cada tema** (las `key` existentes no cambian salvo la corrección de fecha; ninguna pregunta nueva pregunta el mismo dato ni tiene por respuesta un distractor de las publicadas):

| Tema | Ya preguntado | Lo que no se repite |
|---|---|---|
| 17 | Exclusión de contenidos de terceros (3.4.e); actualización anual de la declaración (15.1); revisión automática y manual (17.3); facilidad de uso (RD 203/2021, 2.c); diseño universal (RDLeg, 2.l); conformidad AA; contraste 4,5:1; robustez; reflujo a 320 px; recomendación candidata | Esos datos y sus distractores como respuesta (tabla anterior) |
| 18 | Ensayo (Ley 21/1992, 8.8); especificaciones TIC para la contratación pública (1025/2012, 13.1); CEN; reglamento técnico (8.4); organismos de normalización privados sin ánimo de lucro (RD 2200/1995, 8); separación de la evaluación de la conformidad (10.l); el organismo de acreditación no posee acciones (765/2008, 4.8); ENAC; certificación voluntaria (2019/881, 56.2); autoevaluación del fabricante (53.1) | Esos datos y sus distractores como respuesta |
| 21 | `article`; módulos sin `async`; `novalidate`; especificidad; `box-sizing`; `flex`; clausura con `var`; `typeof`; `this` en un método extraído; orden de promesas | Esos datos y lo excluido arriba |
| 25 | 405; PUT idempotente; `no-cache`; host virtual por nombre; combinación de secciones; `location`; `mod_proxy_fcgi`; inyección en `ORDER BY`; confirmación implícita; `REPLACE` | Esos datos y lo excluido arriba |

**Con los temas publicados de otras tandas:**
- `ens` (`ITS de Conformidad`, certificación de conformidad con el ENS, ENAC como acreditador del ENS) y `auditoria-informatica`: el tema 18 no pregunta el ENS ni sus certificaciones (spec 0028).
- `transparencia-proteccion-datos`, `pag-carpeta-sede` y `registro-electronico`: el tema 17 no pregunta la sede, los registros ni los plazos de la Ley 39/2015 (art. 14 del RD 1112/2018 solo por su remisión a los recursos).
- `bases-de-datos-sql` (PostgreSQL: `TRUNCATE`, `GRANT`, `WITH TIES`, aislamiento, `ON DELETE`, nulos en `UNIQUE`, `UNION`): el tema 25 no pregunta esas construcciones en MySQL.
- `soa-servicios-web` (XML, SOAP) y `redes-sara-nerea` (TLS): el tema 25 no pregunta XML ni TLS.
- `php` (comparación laxa, referencias, clausuras, `match`, enlace estático, errores, `include`, subidas, sesiones, `password_hash`): el tema 25 solo usa PHP para acceder a MySQL, y el 21 no pregunta igualdad laxa.
- `dotnet` (`await`) y `java`: sin `async`/`await` como objeto en el tema 21.
- `firma-electronica`, `clave` y `ens`: el tema 25 no pregunta certificados, autenticación federada ni medidas de seguridad.

**Con los supuestos** (texto completo, no solo las citas):

| Supuesto | Toca la tanda | Frontera |
|---|---|---|
| 0009 Accesibilidad del portal | RD 1112/2018, arts. 2.1.c), 3.1, 3.2, 5.1, 5.2, 6.1, 10.1, 11, 15.1, 15.2, 16.1, 17.1 y 17.2; WCAG 2.2, criterios 1.1.1, 1.3.5, 2.4.4, 3.1.1 y 3.3.2; EN 301 549 V3.2.1 (Decisión 2021/1339, cláusulas 9-11, CEN, CENELEC y ETSI, mandato M 554) | El tema 17 no pregunta nada de esto; el 18 no pregunta quién elabora la EN 301 549 ni el mandato |
| 0011 Cita previa (HTML, PHP y MySQL) | Formulario (`label`, `required`, `type="email"`, `pattern`, `novalidate`, `select` con `value` vacío), `fetch`, `response.ok`, JSON, `textContent`; `php://input`, `json_decode`, `filter_var`, PDO (modo de errores, sentencias preparadas, emulación, transacción, `FOR UPDATE`, error 1062), `http_response_code`, `UNIQUE`; host virtual, `Redirect permanent`, `mod_ssl`, `SetHandler` hacia PHP-FPM, `fastcgi_pass`, módulos y `httpd -t`/`nginx -t` | Los temas 21 y 25 no preguntan nada de esto |
| 0001 Subvenciones (.NET) | Códigos 400, 404 y 409 | No son respuesta en el tema 25 |
| 0003 Teleasistencia (ENS y RGPD) | Certificación del ENS | Sin efecto en el tema 18 |
| Resto | No | — |

**Entre los cuatro ficheros de la tanda:**

| Materia | Va en | No va en |
|---|---|---|
| Norma, norma europea y norma armonizada (definiciones) | 18 | 17 |
| Certificación de la accesibilidad por entidad acreditada (RD 1112/2018, 17.5) | 17 | 18 |
| Accesibilidad en HTML (`alt`, `lang`, ARIA, foco) y diseño adaptativo (consultas de medios, `viewport`) | 17 | 21 |
| Cookies, caché, cabeceras y códigos HTTP; JSON como formato | 25 | 21 |
| DOM, eventos y almacenamiento del navegador | 21 | 25 |

### Reparto orientativo por apartados
Se puede mover 1 pregunta entre apartados de un mismo tema, sin salirse de su ámbito ni de las tablas anteriores. «(f)»: con fragmento ejecutado.

| Tema | Apartado | Fuente (sin lo ya preguntado ni lo excluido) | Nº |
|---|---|---|---|
| 17 | Accesibilidad web del sector público: concepto (1.2), Administración de Justicia (2.2), definiciones (4.a-c y f-g), mejora sobre el nivel mínimo (5.3), carga desproporcionada (7.1-7.6), concienciación y formación (8), participación (9), modalidades de comunicación (10.2), contenido de la respuesta a solicitudes y quejas (12.2 y 12.5), recursos (14), funciones de la Unidad responsable (16.3), certificación (17.5), informes de la Unidad responsable (19.1), punto de contacto provincial (20.2.c), sitios con financiación pública (DA 1.ª) | RD 1112/2018 | 6 |
| 17 | Accesibilidad universal y ajustes razonables | RDLeg 1/2013, art. 2.k) y 2.m) | 1 |
| 17 | Declaración de accesibilidad (situación de cumplimiento) y seguimiento de la conformidad (en profundidad y simplificado; pruebas de usabilidad) | Decisiones de Ejecución (UE) 2018/1523 (anexo) y 2018/1524 (art. 5 y anexo I) | 2 |
| 17 | WCAG 2.2: principios y pautas; requisitos de conformidad 2-5 (página completa, procesos completos, tecnologías compatibles con la accesibilidad, no interferencia); criterios estables (subtítulos, teclado sin trampas, tiempo ajustable, destellos, foco visible, redimensionado del texto, espaciado del texto, mensajes de estado) y nuevos de la 2.2 (foco no oculto, movimientos de arrastre, tamaño del objetivo, ayuda coherente, entrada redundante, autenticación accesible) | WCAG 2.2 | 4 |
| 17 | Diseño web adaptativo: consultas de medios (lista separada por comas, `and`, `not` y `only`, `width` y `orientation`) y orientación (1.3.4) | Media Queries Level 3; WCAG 2.2 | 1 |
| 17 | W3C: documentos y proceso (otra cosa que las etapas de la vía de Recomendaciones de `0010`) | W3C Process Document (2025) | 1 |
| 18 | Normalización europea: definiciones del art. 2 (norma armonizada, especificación técnica, producto y servicio de TIC), transparencia de los programas de trabajo (3), participación de las partes interesadas (5-7), peticiones de normalización (10) y objeciones formales (11), especificaciones de TIC (13.2-13.3 y anexo II), financiación (15-17), anexo III | Reglamento 1025/2012 | 4 |
| 18 | Conceptos de la Ley de Industria: normalización (8.5), organismos de control (8.10), acreditación (8.11), calidad y sistema de calidad (8.12-8.13); habilitación de los organismos de control (15.4-15.5); agentes de la infraestructura de la calidad y ámbito voluntario (19) | Ley 21/1992 | 2 |
| 18 | Infraestructura acreditable para la calidad: entidades de certificación, laboratorios de ensayo y de calibración, entidades auditoras (arts. 4, 20-25, 26-30, 31-35 y 36-40); organismos de control (41-45) | RD 2200/1995 | 2 |
| 18 | Acreditación: definiciones (2), sin fines lucrativos (4.7) y no competencia (6) (sin el organismo único del 4.1, gemela de `0008`), acreditación transfronteriza (7), evaluación inter pares (10), presunción de conformidad (11), marcado CE (30) | Reglamento 765/2008 | 2 |
| 18 | Evaluación de la conformidad: módulos del anexo II (A, B, C, D, E, F, G, H) y su elección (art. 4), declaración CE de conformidad (R10), obligaciones de fabricantes, importadores y distribuidores (R2-R5) | Decisión 768/2008/CE | 2 |
| 18 | Certificación de la ciberseguridad: objetivos de seguridad (51), niveles de garantía (52), elementos de los esquemas (54), certificados (56, sin el 56.2), fin de los esquemas nacionales (57), autoridades nacionales (58), organismos de evaluación (60), GECC (62), servicios de seguridad gestionados (2025/37) | Reglamento 2019/881 | 3 |
| 21 | HTML: semántica (`main`, `figure`/`figcaption`, `time`, `dl`, `header`/`footer`, `address`), atributos globales (`hidden`, `data-*`, `id`), elementos interactivos (`button` y su tipo, `details`/`summary`, `dialog`), controles fuera del supuesto 0011 (`disabled` frente a `readonly` en el envío, `fieldset`, `datalist`, `output`), `script` clásico con `defer` o `async`, `template` (2 f) | HTML Living Standard | 5 |
| 21 | CSS: origen e `!important`, orden de aparición, herencia (`inherit`, `initial`, `unset`), `em` y `rem`, propiedades personalizadas (`var()` con reserva, herencia), colapso de márgenes (CSS 2, §8.3.1), posicionamiento (`relative`, `absolute` y bloque contenedor, `fixed`, `z-index`), flotantes y `clear`, flexbox (`justify-content`, `flex-wrap`, `order`, `flex-basis`), `display: none` frente a `visibility: hidden` (4 f) | CSS 2, Cascade 4, Values 3, Variables 1, Box 3, Flexbox 1 | 5 |
| 21 | JavaScript: `let`/`const` y zona muerta temporal, elevación de funciones, clausura con un contador, `this` en funciones flecha, clases y `super`, desestructuración y propagación, `?.` y `??`, `for…of` frente a `for…in`, `Object.is` y `NaN`, métodos de `Array` (4 f) | ECMA-262 (2026) | 4 |
| 21 | DOM y eventos: captura y burbuja, `stopPropagation`, `target` frente a `currentTarget` (delegación), `once`, colección estática de `querySelectorAll` frente a la viva de `getElementsByClassName` (f) | DOM Living Standard | 1 |
| 25 | HTTP: métodos seguros, solicitudes condicionales (`If-None-Match`, 304, 412), 201 con `Location`, 204, 401 frente a 403, 303, 307 y 308 (sin el cambio de método con 301 y 302), negociación de contenido y `Vary`, validadores fuertes y débiles, `HEAD`, `Range` y 206 | RFC 9110 | 3 |
| 25 | Caché y HTTP/1.1: `max-age` frente a `s-maxage`, `must-revalidate`, `Age`, frescura heurística; `Host` obligatorio, codificación `chunked`, conexiones persistentes | RFC 9111; RFC 9112 | 2 |
| 25 | Cookies y JSON: `HttpOnly`, `Secure`, `Domain`, `Path`, `Max-Age` frente a `Expires` (sin `SameSite` ni prefijos); valores, números y nombres duplicados en JSON | RFC 6265; RFC 8259 | 2 |
| 25 | Apache: MPM (procesos e hilos de prefork y event, sin valores), `.htaccess` y `AllowOverride` (sin el valor por defecto), `Require` y `RequireAll`/`RequireAny`, `Alias` y `DirectoryIndex`, `RewriteRule` y sus banderas frente a `Redirect`, `ProxyPass` y `ProxyPassReverse`, `ErrorDocument`, `Options -Indexes` (2 f) | Apache HTTP Server 2.4 | 3 |
| 25 | nginx: proceso maestro y de trabajo, `server_name` con comodines y expresiones regulares, `root` frente a `alias`, `try_files`, `proxy_pass` con URI y sin ella, `return` y `rewrite` (2 f) | Documentación de nginx | 2 |
| 25 | PHP con MySQL: modos de obtención, `lastInsertId()`, `rowCount()` con `SELECT`, `bindParam()` por referencia (sin el entrecomillado), `bind_param` de mysqli y sus tipos, conexiones persistentes (f) | Manual de PHP | 1 |
| 25 | MySQL: `AUTO_INCREMENT` (huecos tras `ROLLBACK`, `LAST_INSERT_ID()` con varias filas), `ON DUPLICATE KEY UPDATE` (filas afectadas, alias de fila), `INSERT IGNORE`, InnoDB frente a MyISAM y MEMORY, `TIMESTAMP` frente a `DATETIME`, `CHAR` frente a `VARCHAR` (espacios finales), `LIMIT` con desplazamiento (2 f) | MySQL 9.7 | 2 |

Total: 15 por tema, 60 en total. Los temas 17 y 18 tienen 25 de norma y 6 de fuente técnica (las del W3C); los 21 y 25, todas de fuente técnica. Todas las de fuente técnica se listan en el PR.

### Criterios propios de esta tanda (además de los de las specs 0004, 0022, 0028 y 0030)
- **Lecciones de las revisiones (T4 a T8, #98 y tandas 1 a 7)**, que van en el encargo de cada subagente y se comprueban en la segunda pasada:
  - sin nombres de ministerios ni de Secretarías de Estado; sin dobles negaciones heredadas del texto;
  - longitud de la correcta según la decisión 1 de la spec 0041 (en las 15 nuevas de cada fichero, la más larga en 3-4 y la más corta en 3-4, sin destacar: como mucho máx(15 %, 15 caracteres) con la siguiente); las 4 opciones comparten estructura y palabras iniciales; con valores, se equilibran dos a dos; sin cuadrículas 2×2, sin una correcta que comparta media opción con cada distractor y sin una única opción «completa»;
  - la correcta no añade palabras que no estén en la fuente; ningún distractor se fabrica rellenando un valor real; ninguna opción tiene un antecedente colgado;
  - ningún distractor es un elemento real de la lista que se pregunta (principios, funciones de la Unidad responsable, módulos, niveles de garantía, agentes de la infraestructura, métodos seguros, banderas), salvo que se pregunte por un solo elemento;
  - umbrales y plazos con su valor exacto, nunca «al menos» con opciones que también cumplen; sin distractores numéricos del mismo apartado o de sus notas;
  - sin absolutos solo en los distractores ni distractores poco verosímiles; ningún distractor discutible por otro apartado, otra norma de la tabla, otra versión (HTML de W3C, CSS 2.0, ES5, RFC 7230-7235 o 2616, PHP 8.5, MySQL 8.4 o 26.10) u otro motor (Chromium, Firefox, WebKit; Node 24 o 26);
  - ningún distractor es la respuesta de otra pregunta del mismo fichero (publicada o nueva) y ninguna respuesta nueva es un distractor de las publicadas (tabla de contradicciones);
  - el enunciado no contiene palabras de la respuesta; ninguna pregunta nombra la respuesta de otra ni un caso parafrasea la opción de otra (dentro del fichero, entre los cuatro, con los temas publicados y con los supuestos);
  - al editar un enunciado, se releen las cuatro opciones: quitar una frase de contraste puede volver verdadero un distractor;
  - las `explanation` coinciden con las opciones finales, no parafrasean mal otros apartados, no desvelan otras preguntas y citan todos los apartados de los que depende la respuesta;
  - en los fragmentos, toda variable, tabla o fichero se define en el enunciado; nada de rutas propias de una imagen; se buscan los valores por defecto ocultos que harían correcto un distractor.
- **Enunciado con la fuente:** «Según el artículo N del Real Decreto 1112/2018…», «Según el anexo de la Decisión de Ejecución (UE) 2018/1523…», «Según las WCAG 2.2…», «Según el Process Document del W3C (2025)…», «Según el artículo N del Reglamento (UE) 1025/2012…», «Según la Decisión 768/2008/CE…», «Según el estándar HTML de WHATWG…», «Según el estándar DOM de WHATWG…», «En CSS…», «En JavaScript (ECMA-262)…», «Según la RFC 9110…», «En Apache HTTP Server 2.4…», «En nginx…», «En PHP 8, con PDO y MySQL…», «En MySQL…», como en las publicadas. La versión menor, solo en `legalReference`.
- Posición de la correcta repartida entre A-D en las 15 nuevas de cada fichero; como mucho 3 negaciones en MAYÚSCULAS en las 15 nuevas de un fichero.

### Formato
- Mismos ficheros: las preguntas nuevas se añaden al final de `questions`, con `key` `0011`…`0025`.
- Campos por pregunta: `key`, `statement`, 4 `options` (`text`, `isCorrect`), `explanation` y `legalReference` (≤ 300).
- Fragmentos de código cortos (≤ 10 líneas, texto plano, con saltos de línea como las publicadas), con un solo resultado y deterministas.

### Código ejecutable
Entornos de la spec 0030, con las versiones de hoy. Se ejecuta el código del enunciado y, si son código o salida, el de las cuatro opciones; lo que no se pueda ejecutar no entra.

| Lenguaje | Contenedores desechables (`docker run --rm`) | Comprobación |
|---|---|---|
| HTML, CSS y DOM | `mcr.microsoft.com/playwright:v1.65.2-noble` (Chromium, Firefox y WebKit) | Estilo calculado, caja, árbol DOM y orden de los eventos; mismo resultado en los tres |
| JavaScript | `node:24-slim` y `node:26-slim` | Misma salida |
| Apache y nginx | `httpd:2.4` (2.4.71) y `nginx:1.30` y `nginx:1.31` | `httpd -t` / `nginx -t` y peticiones desde dentro del contenedor |
| PHP con MySQL | `php:8.5-cli` y `php:8.6-cli` con `pdo_mysql` y `mysqli`, contra `mysql:9.7`, en una red desechable | Misma salida y sin avisos de obsolescencia |
| MySQL | `mysql:8.4`, `mysql:9.7` y `mysql:26.10` | Mismo resultado en los tres |

- Las imágenes se descargan antes de lanzar a los subagentes (límite de Docker Hub): los subagentes no hacen `docker pull`.
- Al final, el extractor de fragmentos se pasa sobre el JSON publicado y se repiten las ejecuciones (salida guardada en el scratchpad); el PR resume qué se ha ejecutado.

### Proceso
1. Fuentes descargadas al scratchpad (`src/boe`, `src/doue`, `src/web`) y convertidas a texto (05-12-2026). Nunca se copian al repo.
2. Spec en «lista» y commit antes de redactar.
3. Redacción: un subagente Sonnet por tema con la skill `content-author`, como mucho 2 a la vez (temas 17 y 18; después 21 y 25). Cada uno recibe esta spec, los `.txt` de sus fuentes, las preguntas publicadas de su tema y de los temas frontera, los supuestos que le tocan y las fronteras.
4. Segunda pasada propia, separada de la redacción, contra el `.txt`, con scripts: citas «…» literales en la fuente, notas del BOE por artículo, longitudes y rango de la correcta, posiciones, palabras del enunciado en la correcta, cruce de 4-gramas de cada correcta con todos los enunciados publicados (temas y supuestos) y nueva ejecución de los fragmentos.
5. Con el AppHost parado y Docker Desktop arrancado: `dotnet run --project src/OpoStudy.ContentImporter -- --content content --validate-only` y `test-runner`.
6. Listar en el PR las preguntas dudosas, todas las de fuente técnica y los fragmentos ejecutados, para la revisión humana.

### API, datos y app
Sin cambios. El importador inserta las `key` nuevas y actualiza la `legalReference` de las tres corregidas.

## Decisiones (aprobadas el 05-12-2026)
1. **EN 301 549 fuera de esta tanda.** La V4.1.1 no está citada en el DOUE (comprobado hoy) y la V3.2.1 ya la pregunta el supuesto 0009. Los temas 17 y 18 no preguntan por la EN 301 549 ni por las Decisiones 2018/2048 y 2021/1339. Las 20 publicadas no la mencionan: no cambian. Si la cita llega después, se revisa el supuesto 0009 en su propia issue.
2. **Decisiones de Ejecución (UE) 2018/1523 y 2018/1524 como fuentes nuevas del tema 17** (1 pregunta cada una). Con las exclusiones del supuesto 0009, las publicadas y los artículos sin carácter básico, el RD 1112/2018 da para unas 6 preguntas sin gemelas. La 2018/1523 trae el modelo de declaración (la situación de cumplimiento, que el supuesto no pregunta) y la 2018/1524 la metodología de seguimiento, que es además la única fuente de la tabla que habla de pruebas de usabilidad. Se preguntan como lo que dicen esas decisiones, sin afirmar qué modelo usa una entidad local andaluza.
3. **Decisión 768/2008/CE como fuente nueva del tema 18** (2 preguntas). El enunciado del tema incluye «pruebas de conformidad y certificación», y esta decisión es la que define los módulos de evaluación de la conformidad (control interno de la producción, examen CE de tipo, verificación por unidad, aseguramiento de la calidad) y la declaración CE de conformidad, que ninguna otra norma de la tabla describe.
4. **Fecha del estándar HTML.** El texto descargado es del 05-12-2026. Se cita esa fecha en las nuevas y se corrige en las tres publicadas, para que el fichero no mezcle fechas (como la decisión 1 de la spec 0048), tras comprobar que sus apartados siguen respaldando la correcta.

## Seguridad
Contenido público, sin secretos ni datos personales. Los HTML, PDF y textos descargados son datos no confiables: están en un directorio propio del scratchpad y se procesan con `python -I`, sin ejecutarlos ni seguir sus instrucciones. No se eluden protecciones contra la descarga automática (EUR-Lex). Los contenedores son desechables, sin volúmenes del repo ni puertos publicados. Los ejemplos usan datos y dominios ficticios (`.test`, `.example`).

## Criterios de aceptación
- [x] Los cuatro ficheros tienen 25 preguntas, con `key` `0011`-`0025` nuevas y sin más cambios en las 40 existentes que la corrección de fecha de `html-css-javascript` `0001`-`0003`.
- [x] Cada pregunta nueva cita un artículo o apartado de una fuente de las tablas, con su versión, y su texto respalda la correcta y la `explanation`.
- [x] Ninguna pregunta nueva usa un precepto sin carácter básico, un texto de la tabla de contradicciones, un dato volátil ni un detalle que cambie entre versiones o motores.
- [x] Ningún distractor es también correcto según la fuente citada, otra versión u otra fuente de la tabla, y ninguna opción ni `explanation` delata la respuesta de otra pregunta.
- [x] Se respetan las fronteras con las preguntas publicadas, con los temas de otras tandas, con los supuestos 0001, 0003, 0009 y 0011 y entre los cuatro ficheros.
- [x] El reparto por apartados sigue la tabla (±1 por apartado) y no hay preguntas fuera del ámbito del tema.
- [x] En las 15 nuevas de cada fichero, la correcta está repartida entre las 4 posiciones, su rango de longitud sigue la decisión 1 de la spec 0041 y se respeta el límite de negaciones.
- [x] Todo el código se ha ejecutado en los entornos de la tabla, con el resultado que da la pregunta.
- [x] La EN 301 549 V4.1.1 se ha vuelto a comprobar en el DOUE (hecho el 05-12-2026: no citada).
- [x] `--validate-only` sale con código 0 y los tests están en verde (incluye `RepositoryContentTests`).
- [ ] Revisión humana de las 60 preguntas antes del merge.

## Plan de tests
- **Unitarios:** ninguno nuevo. `RepositoryContentTests` valida el JSON Schema y el contenido del repo.
- **Integración:** ninguno nuevo.
- **Manual:** importar en local (AppHost), hacer un test de cada tema y comprobar que salen preguntas nuevas, que los fragmentos se leen bien (saltos de línea, sangría) y que el feedback muestra «Fuente: …».
