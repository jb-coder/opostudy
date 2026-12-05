# 0048 — Contenido, 2.ª ronda, tanda 7: Linux y nube, SQL, BPMN y SOA (temas 9, 10, 13 y 24)

- **Issue:** #125 (sub-issue de #97)
- **Milestone:** v0.8.0
- **Estado:** implementada

> Séptima tanda de la segunda ronda de preguntas (plan completo en la spec 0040). Solo contenido: sin cambios de código, de esquema ni de modelo.
> Reglas canónicas: formato en la spec 0003, criterios de calidad y proceso en la spec 0004, fuentes técnicas en la spec 0022. Modelos: spec 0047 (tanda 6 de esta ronda), spec 0041 (decisión 1, longitudes) y spec 0029 (primera ronda de estos cuatro temas: fuentes, contradicciones y reglas de SQL estándar frente a PostgreSQL, que siguen vigentes). Procedimiento: skill `content-author`.

## Objetivo
Llevar a 25 preguntas los temas 9, 10, 13 y 24 (60 preguntas nuevas), redactadas y verificadas contra el texto de su fuente técnica (y, en una pregunta, contra el BOE), con los fragmentos de SQL, XML y órdenes de Linux ejecutados en contenedores.

## Recuento actual (`topics/*.json`, 04-12-2026)
760 preguntas: 24 temas con 25 y 16 temas con 10. Los temas 9, 10, 13 y 24 tienen 10 cada uno (`0001`-`0010`). Tras esta tanda: 820.

## Alcance
**Incluye:**
- `topics/linux-cloud.json`, `topics/bases-de-datos-sql.json`, `topics/bpmn.json` y `topics/soa-servicios-web.json`: 15 preguntas nuevas cada uno (`0011`-`0025`).
- **Corrección de versión en `linux-cloud`** (decisión 1): en las `legalReference` de `0001`-`0005`, «Linux man-pages 6.19» pasa a «Linux man-pages 6.20», y en la `0004`, «GNU coreutils 9.11» pasa a «GNU coreutils 9.12». Ni las `key` ni los enunciados, opciones o `explanation` cambian.

**No incluye:**
- Preguntas de otros temas (tandas 8 a 10).
- Lo que la spec 0029 dejó fuera y sigue fuera: contenedores, espacios de nombres, cgroups y capacidades de Linux (tema 29, LXC); firma XML (XMLDSig, XAdES) como objeto de la pregunta (temas 35 y 38); los servicios web de SIA, DIR3, Notifica, INSIDE o Cl@ve; UDDI, BPEL y REST; BPMN DI y el formato XML de intercambio de BPMN.
- WS-Addressing y las páginas de manual de otros proyectos (`crontab(5)`, `bash(1)`, `find(1)`, `sudo(8)`, shadow-utils, systemd): las de `bash`, `find` y `crontab` ya las usa el supuesto 0008, y el resto cambia entre distribuciones.
- Cambios en `exam.json`, en el JSON Schema, en el importador o en la app.

## Diseño
### Ámbito (enunciado del BOP, `title` en `exam.json`)
- **Tema 9 (Tema 1 del Bloque II-A).** El sistema operativo Linux. Computación en la nube: IaaS, PaaS, SaaS. Nubes privadas, públicas e híbridas.
- **Tema 10 (Tema 2).** Sistemas gestores de bases de datos relacionales. Modelo entidad-relación. SQL.
- **Tema 13 (Tema 5).** Modelado de procesos de negocio. Notación BPMN 2.0.
- **Tema 24 (Tema 16 del Bloque II-B).** Arquitectura SOA. Servicios web. Tecnologías XML. WS-Security. SAML.

### Fuentes técnicas (spec 0022; descargadas el 04-12-2026 al scratchpad, todas con respuesta 200)
| Fuente | Versión vigente | `legalReference` | Temas |
|---|---|---|---|
| Linux man-pages (secciones 2, 5 y 7) | 6.20 (21-10-2026, kernel.org). man7.org aún muestra la 6.19; el fuente groff de las 31 páginas candidatas es idéntico en las dos (`diff` vacío salvo `proc(5)` y `capabilities(7)`, que no se usan) | `Linux man-pages 6.20, path_resolution(7)` | 9 |
| GNU coreutils, manual | 9.12 (`gnu.org`; `perm.texi` idéntico a la 9.11) | `GNU coreutils 9.12, «cp invocation»` | 9 |
| NIST SP 800-145 | Septiembre de 2011, final, sin revisión posterior | `NIST SP 800-145, §2` | 9 |
| NIST SP 500-292, *Cloud Computing Reference Architecture* | Septiembre de 2011, final (**nueva**, decisión 2) | `NIST SP 500-292, §2.5` | 9 |
| PostgreSQL, documentación | 19 (19.0; el contenedor `postgres:19` da 19.0 y `postgres:17` da 17.12) | `PostgreSQL 19, §5.5.4`; `PostgreSQL 19, «GRANT»` | 10 |
| Métrica v3, «Técnicas y prácticas» (PAe) | Única versión | `Métrica v3, Técnicas y prácticas, «Normalización»` | 10, 13 |
| OMG BPMN | 2.0.2 (formal/2013-12-09; la OMG no ha publicado otra) | `BPMN 2.0.2, §10.6.2` | 13 |
| OASIS SOA-RM | 1.0 (estándar, 12-10-2006) | `OASIS SOA-RM 1.0, §3.1` | 24 |
| W3C XML 1.0 y Namespaces in XML 1.0 | Quinta edición (26-11-2008) y tercera edición (08-12-2009) | `XML 1.0 (5.ª ed.), §2.8` | 24 |
| W3C XML Schema (XSD) 1.1, partes 1 y 2 | 05-04-2012 | `XML Schema 1.1, parte 1, §3.3` | 24 |
| W3C XPath 3.1 y XSLT 3.0 | 21-03-2017 y 08-06-2017 | `XPath 3.1, §3.2.1`; `XSLT 3.0, §6.4` | 24 |
| W3C SOAP 1.2, partes 1 y 2 | Segunda edición (27-04-2007) | `SOAP 1.2, parte 1, §5.4` | 24 |
| W3C WSDL 2.0, partes 1 y 2 (*Adjuncts*) | 26-06-2007 | `WSDL 2.0, parte 2, §2.2.3` | 24 |
| OASIS WS-Security 1.1.1: SOAP Message Security, UsernameToken Profile y X.509 Token Profile | 18-05-2012 | `WS-Security 1.1.1 (UsernameToken Profile), §3.1` | 24 |
| OASIS SAML 2.0: Core, Bindings, Profiles y Glossary, con las Approved Errata 05 | 15-03-2005 / 01-05-2012 | `SAML 2.0 (Profiles), §4.1.2` | 24 |

Las abreviaturas son las de las preguntas publicadas; en las fuentes nuevas, las de la tabla.

### Fuentes normativas
| Norma | Identificador | Versión (actualización del BOE) | Uso |
|---|---|---|---|
| NTI de Protocolos de intermediación de datos (Resolución de 28-06-2012) | `BOE-A-2012-10049` | 26-01-2026, sin reformas | Tema 24, una pregunta del apartado III.5.3.c) (seguridad de los servicios web). `legalReference`: `NTI de Protocolos de intermediación de datos (Resolución de 28-06-2012), apartado III.5.3.c)` |
| RDL 12/2018 | `BOE-A-2018-12257` | 20-12-2025, vigente | No se usa: su definición de servicio de computación en nube choca con el NIST (spec 0029) |

**Búsqueda de norma (spec 0022):** como en la spec 0029, ninguna norma define Linux, SQL, el modelo E-R, BPMN, SOA, SOAP, XML, WS-Security ni SAML, ni los modelos de servicio o despliegue de la nube.

Notas:
- **man-pages:** solo páginas del proyecto Linux man-pages; se lee el HTML de man7.org (6.19) y se cita la 6.20 porque el fuente es idéntico. Enunciado «En Linux…», con la página solo en `legalReference`.
- **coreutils:** se pregunta el comportamiento documentado en el manual, igual en `debian:stable-slim` (Debian 13.8, coreutils 9.7) y `ubuntu:24.04` (coreutils 9.4); fuera opciones GNU recientes o poco comunes.
- **NIST SP 500-292:** solo los actores de la arquitectura de referencia (§2.1-2.6: consumidor, proveedor, auditor, intermediario —*broker*— y transportista —*carrier*—) y los servicios del intermediario. El reparto del control (§2.7) no se pregunta: repetiría `linux-cloud` `0007` y `0008`. Sin el §3 ni las figuras.
- **Fuentes en inglés:** se citan traducidas y sin comillas angulares; el término original, entre paréntesis si hace falta.
- **Datos volátiles excluidos:** versiones del núcleo y de los productos, fechas, valores por defecto de configuración, distribuciones, proveedores y productos de nube, URL.

### SQL estándar y PostgreSQL
Las reglas de la spec 0029 siguen: «En PostgreSQL…» si la documentación se aparta del estándar, lo amplía, lo deja definido por la implementación o no dice nada; sintaxis del estándar cuando existan las dos (`FETCH FIRST` antes que `LIMIT`); ningún distractor verdadero en el estándar ni en otro gestor si el enunciado no dice «En PostgreSQL…». Fuera lo nuevo de la 18 y la 19 (restricciones `NOT ENFORCED`, columnas generadas virtuales, claves temporales, `GROUP BY ALL`, grafos, `RETURNING old/new`).

### Contradicciones y textos que quedan fuera
Siguen todas las de la spec 0029 (definición general de nube, nube comunitaria como objeto, ubicación de la nube privada, rutas de `hier(7)` que cambian entre distribuciones, ACL y valor típico de la máscara, contraseña en `/etc/passwd` o `/etc/shadow`, setuid o sticky en scripts y numeración de señales, contradicciones internas de Métrica v3, aislamiento de PostgreSQL frente al estándar, marcador de instancias múltiples y recuentos de tipos de BPMN, marca «X» de la puerta exclusiva, BPMN 1.x, XML 1.1, diferencias XSD 1.0/1.1 y XPath 1.0/3.1, WSDL 1.1 y SOAP 1.1, algoritmos de WS-Security, `actor`/`role`, textos corregidos por las errata de SAML, texto valorativo de SOA-RM, NTI III.5.4 y III.6-III.7). Además:

| Texto | Motivo |
|---|---|
| Bit setuid como respuesta | Es distractor de `linux-cloud` `0004`. Tampoco el bit setgid en directorios (supuesto 0008, `03`) ni el sticky (`0004`) |
| Definiciones ACID (atomicidad, consistencia, durabilidad) | Son los distractores de `bases-de-datos-sql` `0004` |
| Métrica v3: supertipo, agregación, relación débil y obligatoria | Son los distractores de `bases-de-datos-sql` `0001` y `0002` |
| BPMN: definición de lane, group y subproceso expandido; proceso público; tareas de envío, de servicio y de usuario | Son los distractores de `bpmn` `0004`, `0002` y `0006` |
| WSDL 2.0: definición de Interface, Service y Endpoint | Son los distractores de `soa-servicios-web` `0005` |
| SOA-RM: definición de descripción del servicio y de contexto de ejecución; las otras precondiciones de la visibilidad | Distractores de `0001` o gemelas de `0002` |
| SAML: AttributeStatement, AuthzDecisionStatement, AudienceRestriction y la descripción de los enlaces HTTP POST, Redirect y Artifact | Distractores o respuesta de `soa-servicios-web` `0009` y `0010` |
| WS-Security: lo que el §1 deja dentro o fuera del ámbito | `soa-servicios-web` `0008` |
| XSLT: lo que difiere entre XSLT 1.0 y 3.0 | El motor disponible (.NET, `xsltproc`) solo ejecuta XSLT 1.0. Solo se pregunta lo que es igual en las dos, y se cita la 3.0 |
| `capabilities(7)`, `namespaces(7)`, `cgroups(7)` | Tema 29 (LXC) y `pruebas-integracion-despliegue` `0010` |
| `proc(5)` | Cambia entre la 6.19 y la 6.20 y su contenido depende del núcleo |
| NIST SP 500-292: cifras, figuras y la «arquitectura conceptual» como diagrama | No se pueden preguntar sin la figura |

### Fronteras para no crear gemelas
**Con las preguntas publicadas de cada tema** (las `key` existentes no cambian salvo la corrección de versión; ninguna pregunta nueva pregunta el mismo dato ni tiene por respuesta un distractor de las publicadas):

| Tema | Ya preguntado | Lo que no se repite |
|---|---|---|
| 9 | `hier(7)` `/dev`; grupos adicionales en `/etc/group`; `umask` 027; sticky bit; SIGKILL y SIGSTOP; servicio medido; capacidad de PaaS; control en SaaS; nube híbrida (caso); ubicación de la nube pública | Esos datos, sus distractores como respuesta y otro caso de nube híbrida o pública |
| 10 | Categoría y relación exclusiva (E/R extendido); dependencia transitiva; aislamiento; vista materializada `WITH NO DATA`; nulos en `UNIQUE`; `ON DELETE SET NULL`; `NOT IN` con nulos; `WITH RECURSIVE`; `UNION` | Las otras acciones de `ON DELETE` como respuesta de una pregunta sobre la misma clave; ninguna construcción ya usada como objeto |
| 13 | Proceso en Métrica (actividades y procedimientos); coreografía; flujo de mensaje; pool; actividad de llamada; tarea de recepción; evento de fin sin salidas; evento adjunto que captura; puerta paralela que converge; puerta basada en eventos | Esos elementos como objeto; la descomposición de Métrica |
| 24 | Definición de SOA; alcanzabilidad; NTI III.5.3.b); Envelope; Binding; `count(//item[1])`; atributos sin prefijo; no repudio; AuthnStatement; HTTP Artifact | Esos datos; otra pregunta de predicados posicionales de XPath |

**Con los temas publicados de otras tandas:**
- `pruebas-integracion-despliegue` (LXC, contenedores sin privilegios): el tema 9 no pregunta espacios de nombres, cgroups ni capacidades.
- `servidores-web` (`0008`-`0010`: inyección SQL con PDO, `COMMIT` implícito y `REPLACE` de MySQL): el tema 10 no pregunta inyección, `COMMIT` implícito ni `REPLACE`, y no usa MySQL.
- `redes-sara-nerea` (RFC 1918, NAT, VPN, TLS en la Red SARA): el tema 9 no pregunta redes; el 24 solo usa TLS en la pregunta de la NTI.
- `firma-electronica` y `facturae` (XAdES, política de firma, esquema de Facturae): el tema 24 pregunta el mecanismo de WS-Security, no el formato de firma, y ningún ejemplo de XSD es de Facturae.
- `clave` (`0010`, RelayState; niveles eIDAS): SAML solo por la especificación, sin RelayState, eIDAS ni Cl@ve.
- `sia-dir3`, `notificaciones-notifica`, `expediente-electronico` y `registro-electronico` (servicios web de plataformas): el tema 24 no pregunta por ninguna plataforma.
- `ens` (op.nub, mp.com): el tema 9 no usa el ENS.
- `arquitectura-mvc` (Métrica v3, casos de uso): ninguna técnica de Métrica que no sea E/R, normalización o modelado de procesos.

**Con los supuestos** (texto completo, no solo las citas):

| Supuesto | Toca la tanda | Frontera |
|---|---|---|
| 0002 Plan provincial de obras (SQL) | E-R y paso a tablas: entidad débil y dependencia en identificación, tabla para M:N, clave ajena de una 1:N, columnas opcionales y `CHECK` combinado, `NUMERIC` frente a `FLOAT`; `LEFT JOIN` para no perder filas, `COUNT(DISTINCT …)`, `SUM` con `COALESCE`, `HAVING` frente a `WHERE`, subconsulta escalar con `AVG`, `DISTINCT`; `BEGIN`/`COMMIT`/`ROLLBACK`, `SELECT … FOR UPDATE`, aislamiento por defecto; índices sobre claves ajenas e implícitos de `PRIMARY KEY` y `UNIQUE` | El tema 10 no pregunta nada de esto ni usa sus tablas o datos |
| 0007 Consultas del padrón (SQL) | `LEFT JOIN` con `COUNT(*)`; condición en `ON` frente a `WHERE` en un join externo; `WHERE` frente a `HAVING`; agregados sin filas; `NULLS FIRST` en `DESC`; `concat` con nulos; subconsulta escalar con `AVG`; `BETWEEN` y `COUNT(DISTINCT …)`; `NOT EXISTS`; `ROW_NUMBER() OVER (PARTITION BY …)` | El tema 10 no pregunta esas construcciones ni usa sus tablas; una pregunta de funciones de ventana usa otra función (`rank`, `dense_rank`, marco por defecto) |
| 0008 Servidor Linux | `chmod` simbólico y numérico, setgid en directorios, `chown usuario:`, enlaces duros y simbólicos (`ln`, contador, `rm`), redirecciones, `grep`, `cut`, `sort`, `uniq`, `find`, estado de salida con `&&`/`||`, `crontab` | El tema 9 no pregunta nada de esto; las órdenes de coreutils de la tanda son otras (`cp`, `mv`, `rm` sin enlaces, `mkdir`, `ls` sin permisos ni enlaces, `test`, `head`/`tail`, `wc`, `tr`, `du`, `df`…) |
| 0011 Cita previa (PHP y MySQL) | `UNIQUE (slot_id)`, transacción con PDO, `SELECT … FOR UPDATE` | El tema 10 no pregunta `FOR UPDATE` ni la unicidad como protección de reservas |
| 0001 Subvenciones (EF Core) | `CHECK` de importe y índice único del código INE | Sin efecto (otro contexto) |
| Resto | No | — |

**Entre los cuatro ficheros de la tanda:**

| Materia | Va en | No va en |
|---|---|---|
| Métrica v3: E/R y normalización | 10 | 13 |
| Métrica v3: modelado de procesos | 13 | 10 |
| Servicios: tarea de servicio de BPMN frente a SOAP/WSDL | 24 (la tarea de servicio ya es distractor de `bpmn` `0006` y no se pregunta) | 13 |
| XML, XPath y XSLT (también el `xpath()` de PostgreSQL como motor de prueba) | 24 | 10 |
| Nube | 9 | 24 (SOA no se compara con la nube) |

### Reparto orientativo por apartados
Se puede mover 1 pregunta entre apartados de un mismo tema, sin salirse de su ámbito ni de las tablas anteriores.

| Tema | Apartado | Fuente (sin lo ya preguntado ni lo excluido) | Nº |
|---|---|---|---|
| 9 | Ficheros: jerarquía, tipos de fichero y marcas de tiempo | `hier(7)` (sin `/dev` ni las rutas excluidas), `inode(7)`, `stat(2)` | 2 |
| 9 | Usuarios, grupos y credenciales de los procesos | `passwd(5)`, `group(5)`, `credentials(7)` | 2 |
| 9 | Permisos y resolución de rutas | `path_resolution(7)`, `link(2)`, `unlink(2)`, `rename(2)`, `chmod(2)`, `chown(2)` | 2 |
| 9 | Procesos, señales y comunicación | `fork(2)`, `execve(2)`, `wait(2)`, `kill(2)`, `signal(7)` (sin SIGKILL/SIGSTOP), `pipe(7)`, `fifo(7)` | 2 |
| 9 | Órdenes de GNU coreutils (2 con orden ejecutada) | Manual de coreutils 9.12, sin las órdenes del supuesto 0008 | 2 |
| 9 | Nube: características esenciales, IaaS y nube privada, como casos | NIST SP 800-145, §2 | 3 |
| 9 | Nube: actores de la arquitectura de referencia | NIST SP 500-292, §2.1-2.6 | 2 |
| 10 | Modelo E/R extendido | Métrica v3, «Modelo Entidad/Relación Extendido» (sin lo excluido); «Reglas de Obtención del Modelo Físico» (jerarquías) | 2 |
| 10 | Normalización: dependencia funcional completa, 1FN, 2FN, FNBC, 4FN | Métrica v3, «Normalización» (sin dependencia transitiva ni la definición de 3FN) | 2 |
| 10 | SGBD relacional: concurrencia (MVCC, fenómenos de aislamiento, bloqueos), índices y glosario | PostgreSQL 19, cap. 11, cap. 13 y glosario (sin ACID) | 3 |
| 10 | SQL de definición y control: restricciones (`CHECK` con nulos, `NOT NULL`, acciones referenciales), vistas actualizables y `WITH CHECK OPTION`, `GRANT`/`REVOKE`, `TRUNCATE`, identidad y secuencias (2 con fragmento ejecutado) | PostgreSQL 19, cap. 5, «GRANT», «REVOKE», «CREATE VIEW», «TRUNCATE», «CREATE TABLE» | 4 |
| 10 | SQL de consulta: `INTERSECT`/`EXCEPT`, `FULL`/`CROSS JOIN`, `CASE`, `NULLIF`, `IS DISTINCT FROM`, lógica de tres valores, `ANY`/`ALL`, ventana (`rank`, marco por defecto), `GROUPING SETS`/`ROLLUP`, `FETCH FIRST … WITH TIES` (3 con fragmento ejecutado) | PostgreSQL 19, caps. 7 y 9, «SELECT» | 4 |
| 13 | Proceso en Métrica v3 | «Modelado de Procesos de la Organización» (sin la descomposición) | 1 |
| 13 | Tipos de procesos y diagramas | BPMN 2.0.2, §7.2, §7.4, §9.5 (conversaciones) y §10.2 | 1 |
| 13 | Flujos, datos y artefactos: flujo condicional y por defecto, objetos y almacenes de datos, asociación y anotación | BPMN 2.0.2, §7.3, §8.4.1 (artefactos), §8.4.13 (flujo de secuencia) y §10.4 (datos) (sin flujo de mensaje, pool, lane ni group) | 3 |
| 13 | Actividades: tareas manual, de regla de negocio y de script; subproceso de evento, de transacción y ad hoc; bucle y compensación | BPMN 2.0.2, §10.3 (sin las tareas excluidas ni la actividad de llamada) | 3 |
| 13 | Eventos: terminación, error, señal frente a mensaje, enlace, temporizador, escalado, compensación, adjuntos no interruptores | BPMN 2.0.2, §10.5 | 4 |
| 13 | Puertas: exclusiva (condiciones y flujo por defecto), inclusiva (división y convergencia) y compleja | BPMN 2.0.2, §10.6 (sin la paralela que converge ni la basada en eventos) | 3 |
| 24 | SOA: servicio, políticas y contratos, interacción, efecto en el mundo real | OASIS SOA-RM 1.0, §3 (sin lo excluido) | 2 |
| 24 | Servicios web en el intercambio de datos: seguridad | NTI de Protocolos de intermediación, III.5.3.c) | 1 |
| 24 | SOAP: `mustUnderstand`, roles e intermediarios, faltas, enlace HTTP | SOAP 1.2, partes 1 y 2 (sin la estructura del Envelope) | 2 |
| 24 | WSDL: patrones de intercambio de mensajes (MEP) y propagación de faltas, operaciones | WSDL 2.0, partes 1 y 2 (sin Binding, Interface, Service ni Endpoint como respuesta) | 2 |
| 24 | Tecnologías XML: documento bien formado, espacios de nombres en elementos, esquema, XPath o XSLT (2 con fragmento ejecutado) | XML 1.0, Namespaces, XSD 1.1, XPath 3.1, XSLT 3.0 | 4 |
| 24 | WS-Security: cabecera Security, Timestamp, UsernameToken (nonce y fecha de creación) y BinarySecurityToken | WS-Security 1.1.1 y sus perfiles | 2 |
| 24 | SAML: confirmación del sujeto, condiciones, identificadores de nombre, perfil Web Browser SSO y cierre de sesión único | SAML 2.0 Core y Profiles, contrastado con las Errata 05 | 2 |

Total: 15 por tema, 60 en total. Una pregunta con norma (tema 24) y 59 con fuente técnica; todas las de fuente técnica se listan en el PR.

### Criterios propios de esta tanda (además de los de las specs 0004, 0022 y 0029)
- **Lecciones de las revisiones (T4 a T8, #98 y tandas 1 a 6)**, que van en el encargo de cada subagente y se comprueban en la segunda pasada:
  - sin nombres de ministerios ni de Secretarías de Estado (la NTI se cita por su fecha); sin dobles negaciones heredadas del texto;
  - longitud de la correcta según la decisión 1 de la spec 0041 (en las 15 nuevas de cada fichero, la más larga en 3-4 y la más corta en 3-4, sin destacar: como mucho máx(15 %, 15 caracteres) con la siguiente); las 4 opciones comparten estructura y palabras iniciales; con valores, se equilibran dos a dos; sin cuadrículas 2×2, sin una correcta que comparta media opción con cada distractor y sin una única opción «completa»;
  - la correcta no añade palabras que no estén en la fuente; ningún distractor se fabrica rellenando un valor real; ninguna opción tiene un antecedente colgado;
  - ningún distractor es un elemento real de la lista que se pregunta (características esenciales, actores, tipos de tarea o de evento, fenómenos de aislamiento, MEP), salvo que se pregunte por un solo elemento;
  - sin absolutos solo en los distractores ni distractores poco verosímiles; sin distractores numéricos del mismo apartado;
  - ningún distractor es correcto en otra versión (SOAP 1.1, WSDL 1.1, XPath 1.0, XSD 1.0, XSLT 1.0, PostgreSQL 17), en el SQL estándar, en otra distribución o en otro apartado de la misma fuente;
  - ningún distractor es la respuesta de otra pregunta del mismo fichero (publicada o nueva) y ninguna respuesta nueva es un distractor de las publicadas;
  - el enunciado no contiene palabras de la respuesta; ninguna pregunta nombra la respuesta de otra ni un caso parafrasea la opción de otra (dentro del fichero, entre los cuatro, con los temas publicados y con los supuestos);
  - las `explanation` coinciden con las opciones finales, no parafrasean mal otros apartados, no desvelan otras preguntas y citan todos los apartados de los que depende la respuesta;
  - en los fragmentos, toda variable, tabla o fichero se define en el enunciado; nada de rutas propias de una imagen.
- **Enunciado con la fuente:** «En Linux…», «Según el NIST SP 800-145…», «Según el NIST SP 500-292…», «En PostgreSQL…» (o sin coletilla si el estándar coincide), «Según Métrica v3…», «Según BPMN 2.0.2…», «Según el modelo de referencia… (SOA-RM 1.0)», «Según SOAP 1.2 (parte 1)…», «Según WSDL 2.0…», «Según XML 1.0 (quinta edición)…», «Según WS-Security…», «Según SAML 2.0 (Profiles)…», «Según el apartado III.5.3 de la NTI de Protocolos de intermediación de datos…», como en las publicadas.
- Posición de la correcta repartida entre A-D en las 15 nuevas de cada fichero; como mucho 3 negaciones en MAYÚSCULAS en las 15 nuevas de un fichero.

### Formato
- Mismos ficheros: las preguntas nuevas se añaden al final de `questions`, con `key` `0011`…`0025`.
- Campos por pregunta: `key`, `statement`, 4 `options` (`text`, `isCorrect`), `explanation` y `legalReference` (≤ 300).
- Fragmentos de código cortos (≤ 10 líneas, texto plano, con saltos de línea como las publicadas), con un solo resultado y ordenados si devuelven varias filas.

### Código ejecutable
- **SQL:** contenedores desechables `postgres:17` y `postgres:19` (`docker run --rm`), con el DDL y los datos en el scratchpad. Se ejecutan el enunciado y, si son código, las cuatro opciones; el resultado coincide en las dos versiones.
- **Linux:** las órdenes, en `debian:stable-slim` y `ubuntu:24.04`, con el mismo resultado. Las preguntas de llamadas al sistema (`fork`, `execve`, `wait`, `kill`) se preguntan como conceptos, sin código C.
- **XML, XSD, XPath y XSLT:** `System.Xml` (.NET, sin resolver entidades externas) para el análisis, la validación con esquema, XPath y XSLT 1.0; XPath también con `xpath()` de PostgreSQL (libxml2). Mismo resultado en los dos motores.
- Los que no se puedan ejecutar no entran. Al final, el extractor de fragmentos se pasa sobre el JSON publicado y se repiten las ejecuciones (salida guardada en el scratchpad); el PR resume qué se ha ejecutado.
- Las imágenes ya están descargadas (límite de Docker Hub): los subagentes no hacen `docker pull`.

### Proceso
1. Fuentes descargadas al scratchpad (`src/web`, `src/boe`, `src/tar`, `src/cu`) y convertidas a texto (04-12-2026). Nunca se copian al repo.
2. Spec en «lista» y commit antes de redactar.
3. Redacción: un subagente Sonnet por tema con la skill `content-author`, como mucho 2 a la vez (temas 10 y 13; después 9 y 24). Cada uno recibe esta spec, los `.txt` de sus fuentes, las preguntas publicadas de su tema y de los temas frontera, los supuestos que le tocan y las fronteras.
4. Segunda pasada propia, separada de la redacción, contra el `.txt`, con scripts: citas «…» literales en la fuente, longitudes y rango de la correcta, posiciones, palabras del enunciado en la correcta, cruce de 4-gramas de cada correcta con todos los enunciados publicados (temas y supuestos) y nueva ejecución de los fragmentos.
5. Con el AppHost parado y Docker Desktop arrancado: `dotnet run --project src/OpoStudy.ContentImporter -- --content content --validate-only` y `test-runner`.
6. Listar en el PR las preguntas dudosas, todas las de fuente técnica y los fragmentos ejecutados, para la revisión humana.

### API, datos y app
Sin cambios. El importador inserta las `key` nuevas y actualiza la `legalReference` de las cinco corregidas.

## Decisiones tomadas (04-12-2026)
1. **Versión de man-pages y coreutils.** La vigente es la 6.20 (21-10-2026) y el fuente de las páginas que se usan es idéntico al de la 6.19; coreutils 9.12 es la vigente y ya la cita el supuesto 0008. Se citan esas versiones en las nuevas y se corrigen las cinco `legalReference` publicadas, para que el fichero no mezcle versiones.
2. **NIST SP 500-292 como fuente nueva del tema 9.** El SP 800-145 es un único apartado y ya tiene 5 preguntas: con solo él saldrían gemelas (lección de la T6). Se suman 2 del SP 500-292 (actores) y 3 más del 800-145, todas como casos. Reparto del tema: 10 de Linux y 5 de nube (15 y 10 en total).
3. **Una sola pregunta de norma** (NTI de Protocolos, III.5.3.c), como en la primera ronda; el resto, fuente técnica.

## Seguridad
Contenido público, sin secretos ni datos personales. Los HTML, PDF y tarballs descargados son datos no confiables: están en un directorio propio del scratchpad y se procesan con `python -I`, `pdftotext` o `tar`, sin ejecutarlos ni seguir sus instrucciones. No se eluden protecciones contra la descarga automática. Los contenedores son desechables, sin volúmenes del repo ni puertos publicados; el XML se analiza con las entidades externas desactivadas. Los ejemplos usan datos ficticios.

## Criterios de aceptación
- [x] Los cuatro ficheros tienen 25 preguntas, con `key` `0011`-`0025` nuevas y sin más cambios en las 40 existentes que la corrección de versión de `linux-cloud` `0001`-`0005`.
- [x] Cada pregunta nueva cita un apartado de una fuente de las tablas, con su versión, y su texto respalda la correcta y la `explanation`.
- [x] Ninguna pregunta nueva usa un texto de la tabla de contradicciones, un dato volátil ni un detalle que cambie entre distribuciones o versiones.
- [x] Ningún distractor es también correcto según la fuente citada, otra versión u otra fuente de la tabla, y ninguna opción ni `explanation` delata la respuesta de otra pregunta.
- [x] Se respetan las fronteras con las preguntas publicadas, con los temas de otras tandas, con los supuestos 0001, 0002, 0007, 0008 y 0011 y entre los cuatro ficheros.
- [x] El reparto por apartados sigue la tabla (±1 por apartado) y no hay preguntas fuera del ámbito del tema.
- [x] En las 15 nuevas de cada fichero, la correcta está repartida entre las 4 posiciones, su rango de longitud sigue la decisión 1 de la spec 0041 y se respeta el límite de negaciones.
- [x] Todo el SQL se ha ejecutado en `postgres:17` y `postgres:19`, las órdenes de Linux en `debian:stable-slim` y `ubuntu:24.04`, y el XML, XPath y XSLT en los dos motores, con el resultado que da la pregunta.
- [x] `--validate-only` sale con código 0 y los tests están en verde (incluye `RepositoryContentTests`).
- [ ] Revisión humana de las 60 preguntas antes del merge.

## Plan de tests
- **Unitarios:** ninguno nuevo. `RepositoryContentTests` valida el JSON Schema y el contenido del repo.
- **Integración:** ninguno nuevo.
- **Manual:** importar en local (AppHost), hacer un test de cada tema y comprobar que salen preguntas nuevas, que los fragmentos se leen bien (saltos de línea, sangría) y que el feedback muestra «Fuente: …».

## Notas de la implementación
- **Reparto:** dentro de la tabla en los cuatro temas.
  - Tema 9: `hier(7)` (`/etc/skel`), `inode(7)` (mtime de un directorio), `credentials(7)`, `passwd(5)`, `rename(2)`, `path_resolution(7)`, `wait(2)`, `fifo(7)`; coreutils, «cp invocation» y «tr invocation»; NIST SP 800-145, §2 (agrupación de recursos, IaaS y nube privada, como casos); NIST SP 500-292, §2.4 y §2.5 (auditor e intermediario).
  - Tema 10: Métrica v3, dominio (E/R extendido), atributo discriminante de una jerarquía total (modelo físico), 2FN y relación entre formas normales; PostgreSQL 19, §13.1 (MVCC), §13.2.2, §11.3, §5.5.1-5.5.2 (`CHECK` con nulo), «CREATE VIEW» (`WITH CHECK OPTION`), «TRUNCATE» (identidad), «GRANT» (revocación de columna), «SELECT» (`WITH TIES`), §4.2.8 (marco por defecto), §7.2.4 (`ROLLUP`) y §9.2 (`IS DISTINCT FROM`). Métrica v3 no trata FNBC ni 4FN: la segunda de normalización pregunta la relación entre 1FN, 2FN y 3FN.
  - Tema 13: Métrica v3 (nombre de la caja de proceso); BPMN 2.0.2, §9.5 (subconversación), §8.4.13 (flujo condicional), §8.4.1 (asociación de datos), §10.4.1 (almacén de datos), §10.3.3-10.3.5 y §10.3.8 (tarea manual, subproceso de evento, bucle estándar), §10.5.1, §10.5.5 y §10.5.6 (señal, compensación, enlace, evento adjunto no interruptor), §10.6, §10.6.2 y §10.6.3 (puerta frente a actividad, flujo por defecto con condición, inclusiva que converge). Sin puerta compleja ni inclusiva que diverge: sus descripciones son distractores de `bpmn` `0010`.
  - Tema 24: SOA-RM, §3.1 y §3.3.2; NTI, III.5.3.c); SOAP 1.2, parte 1, §2.4, y parte 2, §7.4; WSDL 2.0, parte 2, §2.2-2.3 y §3.1; XML 1.0, §2.8; Namespaces, §6.1-6.2; XSD 1.1, parte 1, §2.7.2 y §3.3.4.3; XSLT 3.0, §6.7.1; UsernameToken Profile, §3.1; X.509 Token Profile, §3.1; SAML 2.0 Core, §2.5.1.2, y Profiles, §4.4.2 y §4.4.3.2 (las Errata 05 solo añaden al primero una recomendación sobre el desfase de reloj).
- **Longitudes (decisión 1 de la spec 0041):** la correcta es la más larga en 3, 3, 4 y 4 preguntas (temas 9, 10, 13 y 24) y la más corta en 4, 3, 4 y 4, sin superar máx(15 %, 15 caracteres) con la siguiente.
- **Segunda pasada:** se corrigieron:
  - distractores contradichos por el propio caso o poco verosímiles: `linux-cloud` `0023`; `bpmn` `0013`, `0015` y `0019`; `bases-de-datos-sql` `0014`;
  - un distractor que el texto del *skip scan* de PostgreSQL 18-19 hacía discutible (columnas con más valores distintos): `bases-de-datos-sql` `0017`;
  - un absoluto solo en un distractor y aperturas de opciones desiguales: `bpmn` `0012` y `0018`;
  - una cita partida en la `explanation`: `soa-servicios-web` `0022`.
- **Cruce con lo publicado:** sin pistas entre ficheros ni con los supuestos; quedan coincidencias de 4-gramas sin efecto («los ficheros que contiene», «falla con un error porque»).
- **Código ejecutado** (salida en el scratchpad, repetida sobre el JSON final): 8 fragmentos SQL de `bases-de-datos-sql` en `postgres:17` (17.12) y `postgres:19` (19.0), con la misma salida; `cp -r` y `tr -s` de `linux-cloud` en Debian 13 (coreutils 9.7) y Ubuntu 24.04 (9.4); el documento de espacios de nombres de `soa-servicios-web` `0019` con `System.Xml.XPath` y `xpath()` de PostgreSQL 17 y 19 (4 elementos), y la hoja XSLT de la `0021` con `XslCompiledTransform` en versión 3.0 y 1.0 (`1[2]3`).
- **Incidencia:** el subagente del tema 24 se detuvo por el límite de uso justo al final; la ejecución pendiente (XPath en PostgreSQL) y la segunda pasada se hicieron en la sesión principal.
