# 0061 — Enlace al artículo del BOE desde la aclaración

- **Issue:** #191
- **Milestone:** v0.11.0
- **Estado:** lista

## Objetivo
La fuente de cada pregunta es solo texto (`legalReference`, p. ej. «Ley 39/2015, art. 9.4»). Abrir el artículo exacto del texto consolidado ayuda a estudiar la letra de la ley y a comprobar la respuesta. Además, la URL deja en cada pregunta el identificador de su norma (`BOE-A-…`), que necesita la #192 (avisos de cambios normativos).

## Decisiones previas
- Campo **opcional** `sourceUrl` en la pregunta (temas, supuestos y exámenes oficiales). En el glosario: «Enlace a la fuente» → `SourceUrl`.
- **Dominios permitidos:** `www.boe.es` (legislación española y autonómica consolidada) y `eur-lex.europa.eu` (reglamentos de la UE: RGPD, eIDAS…). Solo `https`. Los enlaces a fuentes técnicas (Microsoft Learn, PostgreSQL, W3C…) **no entran** en esta issue: esas preguntas no muestran enlace.
- Formato BOE: `https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565#a9`. El ancla es el `id` del bloque en el índice del texto consolidado (API de datos abiertos, ver abajo). Si no se identifica el bloque, el enlace va sin ancla.
- Formato EUR-Lex: `https://eur-lex.europa.eu/legal-content/ES/TXT/?uri=CELEX:32016R0679`, con ancla `#art_N` solo si se comprueba en el HTML; si no, sin ancla.
- El contenido es la fuente de verdad: un script rellena `sourceUrl` en los JSON una vez y el resultado se versiona. La app y la API no llaman nunca al BOE.

## Alcance
**Incluye:**
- `sourceUrl` en los esquemas de contenido, el lector, el importador, el dominio, la BD y los DTO.
- Script `tools/source-links/` (app de un solo fichero de .NET 10, `dotnet run link-sources.cs`) con la tabla norma → URL base en `tools/source-links/norms.json`.
- Rellenar `sourceUrl` en todo el contenido con norma identificable (temas, supuestos y examen oficial C1.2003).
- Botón «Ver en el BOE» / «Ver en EUR-Lex» en la corrección de la pregunta durante el test, en el resumen final (y por tanto en el historial, que reutiliza ese resumen), y en el resultado de simulacros y exámenes oficiales.

**No incluye:**
- Enlaces a fuentes técnicas.
- Consultar la fecha de actualización de las normas (#192).
- Cambios en `legalReference`.

## Diseño
### Dominio
- `Limits.SourceUrl = 500`.
- `Question.SourceUrl` (`string?`). Se añade como **último parámetro opcional** (`string? sourceUrl = null`) a `Create`, `CreateForPracticalCase`, `CreateForOfficialExam`, `Update`, `UpdateForPracticalCase` y `UpdateForOfficialExam`, así no hay que cambiar las llamadas existentes.
- Validación (nueva clase estática `SourceUrlPolicy` en `Domain/Questions`): un texto vacío o en blanco se guarda como `null`. Si tiene valor, tiene que ser una URI absoluta `https`, con el host exacto en `SourceUrlPolicy.AllowedHosts = ["www.boe.es", "eur-lex.europa.eu"]`, sin usuario ni contraseña y con 500 caracteres como mucho. Si no, `DomainException` con código `question.invalid_source_url`.
- Glosario del ADR 0001: añadir la fila `| Enlace a la fuente | SourceUrl |` junto a `LegalReference`.

### API
No hay rutas nuevas. Se añade `string? SourceUrl` como **último** parámetro posicional en:
- `AnswerFeedback` (test, resumen e historial),
- `MockExamResultItem`,
- `OfficialExamResultItem`,
- `OfflineQuestionResponse` (paquete offline; `OfflineQuizBuilder` lo pasa al `AnswerFeedback` local).

Los endpoints que construyen esos DTO (`QuizzesEndpoints`, `MockExamsEndpoints`, `OfficialExamsEndpoints`, offline) copian `question.SourceUrl`.

### Datos
- Columna `SourceUrl varchar(500) NULL` en `Questions` (`QuestionConfigurations`: `HasMaxLength(Limits.SourceUrl)`). Migración `AddQuestionSourceUrl` (skill `new-ef-migration`).
- Esquemas `topic.schema.json`, `practical-case.schema.json` y `official-exam.schema.json`: propiedad opcional
  `"sourceUrl": { "type": "string", "maxLength": 500, "pattern": "^https://(www\\.boe\\.es|eur-lex\\.europa\\.eu)/" }`.
- `FileModels`: `public string? SourceUrl { get; init; }` en los dos modelos de pregunta. `QuestionContent` lo lleva. `ContentReader` lo valida con el dominio (el error indica fichero y ruta, como el resto). `ContentImporter` lo pasa al crear y al actualizar, y lo incluye en la comparación de «sin cambios» (línea ~68): comparar `null` con `null`, sin `Trim` sobre `null`.

### Script `tools/source-links/`
- `norms.json`: lista de `{ "prefix": "Ley 39/2015", "url": "https://www.boe.es/buscar/act.php?id=BOE-A-2015-10565" }`. El prefijo coincide con el texto de `legalReference` antes de la primera coma. Candidatos (**comprobar cada id** con `GET https://www.boe.es/datosabiertos/api/legislacion-consolidada/id/{id}/metadatos`, `Accept: application/json`, y que el título corresponde a la norma):

  | Prefijo | Id |
  |---|---|
  | CE | BOE-A-1978-31229 |
  | Ley 39/2015 | BOE-A-2015-10565 |
  | Ley 40/2015 | BOE-A-2015-10566 |
  | Ley 7/1985 | BOE-A-1985-5392 |
  | TREBEP | BOE-A-2015-11719 |
  | TRLRHL | BOE-A-2004-4214 |
  | Ley 9/2017 | BOE-A-2017-12902 |
  | RD 203/2021 | BOE-A-2021-5032 |
  | RD 311/2022 (ENS) | BOE-A-2022-7191 |
  | RD 4/2010 (ENI) | BOE-A-2010-1331 |
  | TRLPI | BOE-A-1996-8930 |
  | LO 3/2018 | BOE-A-2018-16673 |
  | Ley 19/2013 | BOE-A-2013-12887 |
  | Ley 25/2013 | BOE-A-2013-13722 |
  | RD 1112/2018 | BOE-A-2018-12699 |
  | Ley 31/1995 | BOE-A-1995-24292 |
  | LO 3/2007 | BOE-A-2007-6115 |

  El resto de prefijos con norma publicada en el BOE (Orden HAP/1074/2014, Ley 12/2007 de Andalucía, Ley 1/2014 de Andalucía, Ley 6/2020, Orden HAP/492/2014, RD 500/1990, RD 424/2017, RD 1619/2012, Ley 21/1992, RD 2200/1995, RDLeg 1/2013, RD 611/2023, Ley 1/2000 (LEC), LECrim, Orden PRE/1838/2014…) se buscan con la API de datos abiertos y se añaden si tienen texto consolidado. EU: `RGPD` → CELEX 32016R0679; `Reglamento (UE) 910/2014 (eIDAS)` → la versión consolidada vigente en EUR-Lex (`CELEX:02014R0910-AAAAMMDD`); `Reglamento (UE) 2019/881`, `Reglamento (UE) 1025/2012` y `Reglamento (CE) 765/2008`, igual. Las NTI y resoluciones sin texto consolidado se quedan sin enlace.
- Ancla BOE: el script descarga una vez por norma el índice `GET …/legislacion-consolidada/id/{id}/texto/indice` (`Accept: application/json`) y busca el bloque cuyo título coincide con la referencia: `art. 92 bis.2` → «Artículo 92 bis»; `disposición adicional primera` → «Disposición adicional primera»; `anexo IV` → «ANEXO IV». Usa el `id` del bloque como ancla. Si hay varios artículos (`arts. 1-169`) o no hay coincidencia, deja el enlace sin ancla y lo apunta en el informe.
- Escritura: **inserción de texto**, no reserialización (el JSON tiene que quedar igual salvo la línea nueva): tras la línea `"legalReference": "…"` añade la coma y la línea `"sourceUrl": "…"` con la misma sangría. Es idempotente: si la pregunta ya tiene `sourceUrl`, no la toca.
- Cortesía con el BOE: como mucho una petición por segundo y caché en disco (en el scratchpad o en `tools/source-links/.cache/`, ignorada por git).
- Salida: un informe por consola (enlazadas con ancla, sin ancla y sin norma reconocida) que se revisa a mano antes de hacer commit.

### App
- `Mobile.Core/Content/SourceLinkTexts` (nuevo): `Label(string url)` → «Ver en el BOE» para `www.boe.es` y «Ver en EUR-Lex» para `eur-lex.europa.eu`; `Description(string url)` → «{Label}, enlace externo»; `Hint` → «Abre el artículo en el navegador».
- `QuizViewModel`: propiedades `SourceUrl`, `HasSourceUrl` y `SourceLinkText` en el panel de corrección (se rellenan en el mismo sitio que `LegalReferenceText`, línea ~971, y se vacían en la ~947). `SummaryItem` gana `string? SourceUrl = null` (último parámetro) con `HasSourceUrl` y `SourceLinkText`.
- `MockExamResultLine` gana `SourceUrl` y se rellena en los dos `ToLine`.
- Un comando por ViewModel, `OpenSourceUrlCommand(string? url)`, igual que el `OpenSourceAsync` de `MockExamViewModel`: solo abre URIs absolutas `https` con un host de `SourceUrlPolicy.AllowedHosts`, mediante `IExternalLinkOpener`; si no, o si falla, muestra un error («No se ha podido abrir el enlace»). Mobile.Core solo referencia a Contracts, así que la lista de hosts permitidos se copia en `SourceLinkTexts.AllowedHosts`, con un test que compruebe que coincide con la de `SourceUrlPolicy`, en un proyecto de tests que vea los dos (p. ej. `*.Architecture.Tests`).
- Vistas (`QuizPage.xaml` corrección y resumen, `MockExamPage.xaml` resultado): debajo del texto «Fuente: …», un botón secundario/enlace visible solo con `HasSourceUrl`, con `SemanticProperties.Description` y `Hint` de `SourceLinkTexts`, y objetivo táctil ≥ 48 dp. Sigue la skill `maui-ui` (sistema de diseño, capturas en tema claro y oscuro).

## Seguridad
- Sin rutas nuevas ni datos de usuario. La URL viene solo del contenido versionado y se valida tres veces: esquema JSON, dominio (importador) y app (antes de abrirla), siempre con lista de hosts permitidos y `https`. Así una URL manipulada no puede abrir `javascript:`, `intent:` ni otros dominios.
- No hace falta ningún secreto: la API de datos abiertos del BOE es pública y solo la usa el script en local.

## Criterios de aceptación
- [ ] Las preguntas con norma de `norms.json` (Bloque I incluido) tienen `sourceUrl` de esa norma, con ancla al artículo cuando la referencia cita un solo artículo que existe en el índice del BOE.
- [ ] Los esquemas de contenido, el lector y el dominio rechazan una URL que no sea `https` o cuyo host no esté permitido. Una pregunta sin `sourceUrl` sigue siendo válida.
- [ ] El importador guarda y actualiza `SourceUrl`, y un cambio solo en la URL cuenta como actualización.
- [ ] Los DTO de corrección, simulacro, examen oficial y offline incluyen `SourceUrl`.
- [ ] En la app, «Ver en el BOE» / «Ver en EUR-Lex» abre el navegador del sistema en el test, el resumen, el historial y los resultados de simulacros. No aparece si la pregunta no tiene enlace. TalkBack lo anuncia como enlace externo.
- [ ] Glosario, roadmap (README y ADR) y CHANGELOG actualizados.

## Plan de tests
- Unitarios (Domain): `Create_WithBoeUrl_StoresUrl`, `Create_WithBlankUrl_StoresNull`, `Create_WithHttpUrl_Throws`, `Create_WithDisallowedHost_Throws`, `Create_WithTooLongUrl_Throws`, `Update_WithNewUrl_ReplacesUrl`.
- Infrastructure: el lector rechaza `sourceUrl` no permitida (error con fichero y ruta). El esquema la rechaza. El importador crea con URL, actualiza cuando solo cambia la URL y no actualiza si nada cambia. `RepositoryContentTests`: cada pregunta cuyo `legalReference` empieza por un prefijo de `tools/source-links/norms.json` seguido de `,` tiene `sourceUrl` que empieza por la URL de esa norma.
- Integración (API): responder una pregunta con URL devuelve `SourceUrl` en `AnswerFeedback`. El resultado de un simulacro y el paquete offline la incluyen. Una pregunta sin URL devuelve `null`.
- Mobile.Core: tras responder, `HasSourceUrl` y el texto según el host. `OpenSourceUrlCommand` llama a `IExternalLinkOpener` con la URI. No abre `http`, hosts no permitidos ni texto inválido, y muestra el error. Lo mismo en `SummaryItem` y `MockExamResultLine`. `SourceLinkTexts` para los dos hosts.
- Manual: en el emulador, responder una pregunta de la Ley 39/2015 y abrir el enlace (llega al artículo). Ídem en el resumen, el historial y un simulacro. Una pregunta de PostgreSQL no muestra enlace. TalkBack en el botón. Capturas en tema claro y oscuro.
