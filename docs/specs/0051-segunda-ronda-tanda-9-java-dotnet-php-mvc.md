# 0051 — Contenido, 2.ª ronda, tanda 9: Java, .NET, PHP y arquitectura MVC (temas 19, 20, 22 y 23)

- **Issue:** #127 (sub-issue de #97)
- **Milestone:** v0.8.0
- **Estado:** lista

> Novena tanda de la segunda ronda de preguntas (plan completo en la spec 0040), la última pendiente: con ella los 40 temas llegan a 25 y se cierra la #97. Solo contenido: sin cambios de código, de esquema ni de modelo.
> Reglas canónicas: formato en la spec 0003, criterios de calidad y proceso en la spec 0004, fuentes técnicas en la spec 0022. Modelos: spec 0050 (tanda 10 de esta ronda), spec 0049 (tanda 8, fronteras con los temas 21 y 25), spec 0041 (decisión 1, longitudes), spec 0030 (primera ronda de los temas 19, 20 y 22: fuentes admitidas, versiones, contradicciones, reparto de lo común y fronteras con los supuestos 0001 y 0004) y spec 0031 (primera ronda del tema 23: Windows DNA fuera, Métrica y UML para los casos de uso, frontera con el supuesto 0001). Lo que fijan esas specs sigue vigente. Procedimiento: skill `content-author`.

## Objetivo
Llevar a 25 preguntas los temas 19, 20, 22 y 23 (60 preguntas nuevas), todas con fuente técnica (ninguno de estos temas tiene norma; spec 0030, decisión 3). El código Java, C#, PHP y de ASP.NET Core MVC se ejecuta antes de entrar.

## Recuento actual (`topics/*.json`, 05-12-2026)
940 preguntas: 36 temas con 25 y 4 con 10. Los temas 19, 20, 22 y 23 tienen 10 cada uno (`0001`-`0010`). Tras esta tanda: 1000, y los 40 temas con 25.

## Alcance
**Incluye:**
- `topics/java.json`, `topics/dotnet.json`, `topics/php.json` y `topics/arquitectura-mvc.json`: 15 preguntas nuevas cada uno (`0011`-`0025`).

**No incluye:**
- Cambios en las 40 preguntas publicadas: sus `legalReference` citan versiones que siguen siendo las de esta tanda (Java SE 25, Jakarta EE 11, Spring Framework 7.1, .NET 10, ASP.NET Core 10, UML 2.5.1).
- Preguntas de otros temas.
- Lo que las specs 0030 y 0031 dejaron fuera y sigue fuera: Windows DNA (decisión 1); Hibernate, Spring Boot, Laravel, Symfony, Composer y XAMPP; .NET Framework, Visual Studio, MAUI, Blazor, EF Core y la plataforma Windows; TLS, contenedores, REST y CORS; ASP.NET MVC 5 y Web Forms; la página retirada «Model-View-Controller» de patterns & practices.
- Cambios en `exam.json`, en el JSON Schema, en el importador o en la app.

## Diseño
### Ámbito (enunciado del BOP, `title` en `exam.json`)
- **Tema 19 (Tema 11 del Bloque II-B).** Lenguaje de programación Java. Arquitectura. Frameworks.
- **Tema 20 (Tema 12).** Entorno de desarrollo Microsoft .NET.
- **Tema 22 (Tema 14).** Programación de páginas y aplicaciones web con PHP.
- **Tema 23 (Tema 15).** Arquitectura de programación DNA. Modelo-Vista-Controlador (MVC). Casos de uso.

### Fuentes técnicas (descargadas el 05-12-2026 al scratchpad, todas con respuesta 200)
Algunas páginas han cambiado de dirección desde la primera ronda, con el mismo título: «Service lifetimes» de .NET (ahora bajo `dependency-injection/`) y las de excepciones y errores del manual de PHP (ahora bajo `language.error-handling`). Las `legalReference` citan el título, así que las publicadas no cambian.
Las admitidas por las specs 0030 y 0031, con la versión de hoy. No se añade ninguna fuente nueva.

| Fuente | Vigente (05-12-2026) | Se cita | `legalReference` | Temas |
|---|---|---|---|---|
| JLS, JVMS y API de Java SE | Java SE 27 (no LTS); 25, última LTS | Java SE 25; igual en la 27 | `JLS (Java SE 25), §12.5`; `JVMS (Java SE 25), §5.4.2`; `API de Java SE 25, java.util.List` | 19 |
| Jakarta EE | Jakarta EE 11 (la 12, en desarrollo) | Servlet 6.1, Persistence 3.2, CDI 4.1 | `Jakarta Servlet 6.1, §2.3.3.1`; `Jakarta CDI 4.1, §5.2.2` | 19 |
| Spring Framework | 7.1.0 (19-11-2026) | 7.1 | `Spring Framework 7.1, «Bean Scopes»`; `Spring Framework 7.1, «DispatcherServlet»` | 19 y 23 |
| .NET, C# y ASP.NET Core (Microsoft Learn) | .NET 11 y C# 15 (STS); .NET 10.0.15, última LTS (las dos con soporte hasta el 14-11-2028); .NET 8 y 9, sin soporte | .NET 10 y C# 14; igual en .NET 11 | `Microsoft Learn (.NET 10), «Service lifetimes»`; `Microsoft Learn (ASP.NET Core 10), «Views in ASP.NET Core MVC»` | 20 y 23 |
| PHP | 8.6.0 y 8.5.13 con soporte activo (también 8.4) | Manual de PHP; igual en la 8.5 y la 8.6 | `Manual de PHP, «Name resolution rules»` | 22 |
| Métrica v3 | Versión 3 (PDF del PAe) | La misma | `Métrica v3, Técnicas y prácticas, «Casos de Uso»`; `Métrica v3, Análisis del Sistema de Información, ASI 2.2` | 23 |
| UML | OMG UML 2.5.1 (12-2017), sin versión posterior | 2.5.1 | `UML 2.5.1 (OMG), §18.1.3.1` | 23 |

Notas:
- **Fuentes en inglés:** se citan traducidas y sin comillas angulares; el término original, entre paréntesis si hace falta. Los títulos de página y de apartado van en su idioma y exactos (se comprueban en el `.txt`).
- **Java 25 y 27:** los capítulos y apartados citados se comparan con script; solo entra lo que dicen igual. Nada en preview ni incubación.
- **Microsoft Learn:** se descarga la página con `view=aspnetcore-10.0` cuando la tiene y se compara con la de `aspnetcore-11.0`. Los artículos de .NET y C# no están versionados: solo entra lo que el texto no limita a C# 15 ni a .NET 11.
- **PHP:** manual en inglés; las notas de usuarios no son fuente. Se repasan las guías de migración de la 8.5 y la 8.6 (incompatibilidades y obsolescencias) antes de admitir un dato.
- **Métrica v3:** los pies de página de los PDF nombran un ministerio: no se copian.
- **Datos volátiles excluidos:** valores por defecto que dependen de la configuración, límites, puertos, rutas de instalación, nombres de paquetes, fechas y duración del soporte, opciones de línea de órdenes recientes y versiones.

### Contradicciones y textos que quedan fuera
Siguen todas las de las specs 0030 (Java, .NET y PHP) y 0031 (MVC y casos de uso). Además, por lo ya publicado (lo que es respuesta o distractor de una publicada no es respuesta de una nueva):

| Texto | Motivo |
|---|---|
| JVMS: montículo (heap) como respuesta; pila de la JVM, registro pc y pila de métodos nativos como respuesta de «qué área comparten los hilos» | `java` `0001` (respuesta y distractores) |
| JLS: inicialización de clase por una variable constante; literales de cadena e internado (`==` frente a `equals`); ocultación de campos frente a sobrescritura; dos métodos por defecto en conflicto; orden de cierre de `try` con recursos; borrado de tipos en las listas genéricas | `java` `0002`-`0007` |
| Servlet: fallo de `init` y `destroy`; Persistence: `merge` sobre una entidad desasociada; Spring: métodos de destrucción de un bean prototype | `java` `0008`-`0010` |
| .NET: CIL y metadatos; `CLSCompliantAttribute`; generaciones del GC; `using` declaración y bloque; publicación autocontenida (y dependiente del marco, DLL portable y fichero único como sus distractores); copia de `struct` frente a `class`; `override` frente a `new`; `yield break`; dónde se usa `await`; liberación de los singleton | `dotnet` `0001`-`0010` |
| PHP: igualdad laxa (`0 == "a"`); arrays por valor y por referencia; `use` en clausuras frente a función flecha; `match` y `UnhandledMatchError`; `self::` frente a `static::`; `TypeError` como `Error`; ámbito de `include`; `move_uploaded_file`; `session_destroy`; `password_hash` | `php` `0001`-`0010` |
| PHP y MySQL: PDO, `mysqli`, inyección, transacciones, `bindParam`/`bindValue`, `lastInsertId`, `rowCount`, `REPLACE`, `INSERT IGNORE`, `AUTO_INCREMENT` | Tema 25 (`servidores-web` `0008`-`0010` y `0023`-`0025`) y supuesto 0011 |
| PHP: `declare(strict_types=1)` con `json_decode`, `JSON_THROW_ON_ERROR`, `JsonException`, `php://input`, `filter_var`, `preg_match` con `\z`, `in_array` estricto, `http_response_code`, `header('Content-Type…')`, `getenv`, `htmlspecialchars` frente a salida JSON | Supuesto 0011 (apartado 2): ni respuesta ni objeto |
| MVC: dependencia del modelo; `ViewModel` creado por el controlador; enrutamiento por atributos con `[controller]/[action]`; error de enlace frente a error de validación en `ModelState`; secciones del layout no renderizadas; `DispatcherServlet` como controlador frontal | `arquitectura-mvc` `0001`-`0006` |
| Casos de uso: actor como papel; escenarios; punto de extensión definido en el caso extendido; dependencia de la inclusión; precondiciones, postcondiciones y descomposición como respuesta de «escenario» | `arquitectura-mvc` `0007`-`0010` (respuestas y distractores) |
| MVC: las tres responsabilidades y las capas como definición directa; API REST con DTO, Minimal API, `ProblemDetails`, códigos 400/404/409/204, EF Core, LINQ y su ejecución diferida, `TimeProvider`, `Enum.TryParse`, `WebApplicationFactory`, `record` como DTO | Supuesto 0001 (spec 0030 y 0031): ni en el 20 ni en el 23 |
| Java: JUnit, Maven, `BigDecimal` y su redondeo, `IllegalArgumentException` por validar rangos | Supuesto 0004 y tema 29 |
| JavaScript: igualdad laxa, `async`/`await`, clausuras de `var` en un bucle | Temas 21 y 22 publicados (spec 0030: igualdad laxa solo en PHP; `async`/`await` solo en .NET) |
| Java: sentencias antes de `super(...)` o `this(...)` (cuerpos de constructor flexibles, contexto de construcción temprana, Java 25) | Cambian el orden clásico de creación de instancias. Los fragmentos de §12.5 no ponen nada antes de la llamada al constructor de la superclase |
| PHP: desestructurar valores que no son arrays (aviso desde la 8.5); enlace de los traits antes que la clase padre (8.5); `return` en `finally`, `let`, `is` o `_` como identificador (obsoletos en la 8.6); `ValueError` de `array_filter()` con un modo no válido (8.6) | Cambian en la 8.5 o la 8.6 (guías de migración). Los fragmentos no dependen de ellos |
| Métrica: la relación «usa» como forma de sacar un comportamiento común a otro caso de uso | El enunciado de `arquitectura-mvc` `0010` ya lo dice («contiene una parte común a otros casos de uso»). Una nueva de Métrica pregunta otra cosa: la relación de comunicación, el sentido de las flechas, «extiende» por su definición, la especificación |

### Fronteras para no crear gemelas
**Con las preguntas publicadas de cada tema:** las `key` existentes no cambian; ninguna pregunta nueva pregunta el mismo dato ni tiene por respuesta un distractor de las publicadas (tabla anterior).

**Con los temas publicados de otras tandas:**
- `html-css-javascript` (21): clausuras, `this`, igualdad y promesas son de JavaScript; las nuevas de PHP y C# no repiten el mismo ángulo (spec 0030, reparto de lo común).
- `servidores-web` (25): HTTP, cookies por la RFC 6265, Apache, nginx, PHP-FPM, PDO y MySQL. El 22 no pregunta acceso a bases de datos ni atributos de las cookies; de `setcookie()` solo su relación con la salida y con `$_COOKIE`.
- `pruebas-integracion-despliegue` (29): JUnit, Selenium, Maven, Nexus, Jenkins. El 19 no pregunta pruebas ni construcción.
- `soa-servicios-web` (24) y `bases-de-datos-sql` (10): sin XML, JAXB, JAX-WS ni `System.Xml`; JPQL y Persistence sin SQL de la tabla del tema 10 (aislamiento, claves ajenas).
- `ens`, `proteccion-datos`: el 22 pregunta las funciones de PHP para sesiones y contraseñas, no medidas de seguridad de una norma.

**Con los supuestos** (texto completo, no solo las citas):

| Supuesto | Toca la tanda | Frontera |
|---|---|---|
| 0001 Subvenciones (.NET) | MVC y capas, DTO, EF Core, LINQ, Minimal API, `ProblemDetails`, códigos de estado, `TimeProvider`, `Enum.TryParse`, `WebApplicationFactory`, `record` como DTO, `AsNoTracking`, `CancellationToken`, `DateOnly`, `decimal` | Nada de esto es respuesta, objeto ni ejemplo en el 20 ni en el 23. El 23 pregunta aplicaciones MVC con vistas |
| 0004 Scrum e integración continua | JUnit 5, Maven, Jenkins, SonarQube, Nexus, `BigDecimal` | El 19 no lo pregunta ni usa sus clases |
| 0011 Cita previa (HTML, PHP y MySQL) | `strict_types`, `php://input`, `json_decode` con excepciones, `filter_var`, `preg_match`, `in_array` estricto, PDO, transacción, `http_response_code`, `header`, `htmlspecialchars` | El 22 no pregunta nada de esto (tampoco `strict_types` con funciones de la extensión JSON); si pregunta `strict_types`, es por su alcance en las llamadas entre ficheros |
| Resto | No | — |

**Entre los cuatro ficheros** (reparto de lo común de la spec 0030, ampliado):

| Materia | Va en | No va en |
|---|---|---|
| Records | 19 (`record` de Java: componentes, constructor compacto) y 20 (igualdad por valor y `with`) | Mismo ángulo en los dos |
| Sobrecarga, conversiones y desbordamiento | 19 (resolución de sobrecarga, asignación compuesta) y 20 (`checked`) y 22 (entero que pasa a `float`) | Mismo ángulo en dos ficheros |
| Clausuras y lambdas | 19 (variables efectivamente finales) y 20 (captura de variables) | 22 (ya está `0003`) |
| `switch` con patrones | 19 (exhaustividad con clases selladas) o 20 (expresión `switch`), con ángulos distintos | 22 (`match` ya está en `0004`) |
| Excepciones y `finally` | 19 (`finally` que termina bruscamente, excepciones suprimidas) y 20 (`throw;` frente a `throw ex;`, filtros `when`) | 22: sin `return` en `finally` (obsoleto en la 8.6) |
| Inyección de dependencias | 19 (Spring, CDI) y 20 (contenedor de .NET) | 23 |
| Servlet | 19 | 23 (salvo `DispatcherServlet`) |
| ASP.NET Core: host, configuración, entornos, middleware, DI | 20 | 23 |
| ASP.NET Core MVC: controladores, enlace, validación, vistas, filtros | 23 | 20 |
| Spring: contenedor, ámbitos, AOP, transacciones | 19 | 23 |
| Spring MVC | 23 | 19 |
| Escape de la salida | 22 (`htmlspecialchars`) y 23 (codificación de Razor) | Mismo enunciado |
| Sesiones, cookies y superglobales | 22 | 19, 20 y 23 |

### Reparto orientativo por apartados
Se puede mover 1 pregunta entre apartados de un mismo tema, sin salirse de su ámbito ni de las tablas anteriores. «(f)»: con fragmento ejecutado.

| Tema | Apartado | Fuente (sin lo ya preguntado ni lo excluido) | Nº |
|---|---|---|---|
| 19 | Arquitectura de la JVM: marcos (variables locales y pila de operandos), errores de las pilas (`StackOverflowError` frente a `OutOfMemoryError`), cargadores (iniciador y definidor, delegación, cargador de arranque), enlace (verificación, preparación con valores por defecto, resolución) | JVMS §2.5-2.6, §5.3-5.4 | 2 |
| 19 | Creación de instancias: orden (constructor de la superclase, inicializadores, cuerpo) y método sobrescrito llamado desde el constructor de la superclase (f) | JLS §12.5 | 1 |
| 19 | Tipos y conversiones: asignación compuesta con estrechamiento, boxing garantizado entre −128 y 127, fases de la resolución de sobrecarga (ampliación, boxing, aridad variable) (2 f) | JLS cap. 4 y 5, §15.12.2, §15.26.2 | 2 |
| 19 | Clases e interfaces: records (componentes, accesores, constructor compacto), clases selladas (`permits`, `non-sealed`), métodos estáticos de interfaz que no se heredan, clases internas frente a anidadas estáticas (1 f) | JLS cap. 8 y 9 | 2 |
| 19 | Sentencias y excepciones: `switch` con flechas y `yield`, exhaustividad con clases selladas, `finally` que termina bruscamente, excepciones suprimidas en `try` con recursos, comprobadas frente a no comprobadas (2 f) | JLS cap. 11, §14.11, §14.20 | 2 |
| 19 | Lambdas, genéricos y colecciones: variables efectivamente finales, interfaz funcional, comodín `? extends`, `List.of` inmodificable, `remove(int)` frente a `remove(Object)`, contrato de `equals` y `hashCode`, operaciones intermedias perezosas y un solo uso del stream (2 f) | JLS §4.5, §9.8, §15.27; API de Java SE 25 | 3 |
| 19 | Frameworks: Servlet (una instancia atendida por varios hilos, cadena de filtros, `ServletContext`), Persistence (estados de la entidad, contexto de persistencia, bloqueo optimista con `@Version`), CDI (dependencias no satisfechas o ambiguas, ámbitos), Spring (prototype inyectado en un singleton, singletons preinstanciados, autoinvocación y proxies AOP, varios candidatos con `@Primary` y `@Qualifier`) | Jakarta Servlet 6.1, Persistence 3.2, CDI 4.1; Spring Framework 7.1 | 3 |
| 20 | Entorno de desarrollo: SDK frente a runtime, `dotnet` CLI (`new`, `restore`, `build`, `run`, `publish`), proyecto de estilo SDK, moniker de la plataforma de destino (TFM), `global.json`, paquetes NuGet y `PackageReference`, avance (roll forward) del runtime | Microsoft Learn (.NET 10) | 3 |
| 20 | Compilación y publicación: JIT, ReadyToRun y Native AOT por definición de cada uno, recorte (trimming), fichero único | Microsoft Learn (.NET 10) | 1 |
| 20 | Recursos y GC: finalizadores frente a `Dispose`, patrón de liberación y `GC.SuppressFinalize`, `IAsyncDisposable` y `await using` | Microsoft Learn (.NET 10) | 1 |
| 20 | C#, tipos: igualdad de `record` y expresión `with` (f), tipos que admiten valores nulos (`int?`, `??`, `??=`), `ref`, `out` e `in` (f), boxing como copia (f), `checked` y desbordamiento (f), genéricos y restricciones | Microsoft Learn (C#) | 4 |
| 20 | C#, clases: `abstract`, `sealed`, miembros de interfaz por defecto, métodos de extensión frente a métodos de instancia (f), `const` frente a `readonly`, modificadores de acceso (`internal`, `protected internal`, `private protected`) | Microsoft Learn (C#) | 2 |
| 20 | C#, funciones y excepciones: delegados multidifusión (f), captura de variables en lambdas (f), expresión `switch` con patrones, `throw;` frente a `throw ex;`, filtros de excepción `when` | Microsoft Learn (C#) | 2 |
| 20 | Extensiones de .NET y ASP.NET Core: orden de los proveedores de configuración, entornos y `appsettings.{Environment}.json`, `IOptions`/`IOptionsSnapshot`/`IOptionsMonitor`, servicios transient y scoped, orden y cortocircuito del middleware (f), secretos de usuario en desarrollo | Microsoft Learn (.NET 10, ASP.NET Core 10) | 2 |
| 22 | Tipos y conversiones: cadenas numéricas iniciales y no numéricas en aritmética, desbordamiento de enteros a `float`, `/` frente a `intdiv` y signo de `%`, conversión de claves de array, `<=>`, `strpos` que devuelve 0 (2 f) | Manual de PHP | 3 |
| 22 | Variables y ámbito: variables `static` en funciones, `global`, variables variables (f) | Manual de PHP | 1 |
| 22 | Funciones: alcance de `strict_types` (fichero que llama), argumentos con nombre, variádicas y desempaquetado, tipos que admiten `null`, de unión y `never`, sintaxis de callable de primera clase (1 f) | Manual de PHP | 2 |
| 22 | Arrays y control: `+` frente a `array_merge` (f), desestructuración, comparación laxa de `switch` frente a `match`, `continue 2` (1 f) | Manual de PHP | 2 |
| 22 | Objetos: promoción de propiedades en el constructor, propiedades `readonly`, enumeraciones (`from`, `tryFrom`, `cases`), resolución de conflictos de traits (`insteadof`, `as`), `clone` superficial y `__clone`, comparación de objetos (`==` frente a `===`), métodos mágicos (`__get`, `__toString`), operador nullsafe (2 f) | Manual de PHP | 3 |
| 22 | Excepciones y generadores: excepción anterior (`getPrevious`), captura múltiple, claves y `send` de un generador, `yield from` (f) | Manual de PHP | 1 |
| 22 | Organización: resolución de nombres en espacios de nombres (reserva global de funciones y constantes, no de clases) (f), `use`, autocarga con `spl_autoload_register`, `require` frente a `include` con un fichero que no existe | Manual de PHP | 1 |
| 22 | Aplicación web: `header()` tras enviar salida y almacenamiento en búfer, cookie que no está en `$_COOKIE` hasta la siguiente petición, puntos y espacios de los nombres de las variables externas, campos `name[]`, `session_regenerate_id`, `password_needs_rehash`, códigos de error de `$_FILES` | Manual de PHP | 2 |
| 23 | Controladores y acciones: resultados de acción (`View`, `RedirectToAction`), enrutamiento convencional con su plantilla (f), fuentes del enlace de modelos y atributos `[FromRoute]`, `[FromQuery]` y `[FromForm]` (sin preguntar un orden entre fuentes, que la página ya no da), sobreenvío (overposting), validación en cliente y en servidor, `ModelState.IsValid`, áreas | Microsoft Learn (ASP.NET Core 10) | 4 |
| 23 | Filtros y seguridad: tipos de filtro y su orden, ámbitos (global, controlador, acción), falsificación de solicitudes (`[ValidateAntiForgeryToken]` y el token del formulario) | Microsoft Learn (ASP.NET Core 10) | 2 |
| 23 | Vistas: búsqueda de vistas (carpeta del controlador y `Shared`) (f), `_ViewStart` y `_ViewImports`, vistas parciales frente a componentes de vista, Tag Helpers (`asp-for`, `asp-action`), `ViewData` y `ViewBag` frente a `TempData`, codificación HTML de Razor y `Html.Raw` | Microsoft Learn (ASP.NET Core 10) | 3 |
| 23 | Spring MVC: beans especiales (`HandlerMapping`, `HandlerAdapter`, `ViewResolver`, `HandlerExceptionResolver`), interceptor con `preHandle` que devuelve `false`, prefijo `redirect:`, `@ResponseBody` y `@RestController`, `@ModelAttribute`, `@ControllerAdvice` | Spring Framework 7.1 | 2 |
| 23 | Casos de uso (Métrica): relación de comunicación entre actor y caso de uso, «extiende» por su definición, sentido de las flechas de «usa» y «extiende», tareas y actividades que trabajan con casos de uso (ASI 2.2, ASI 4, DSI 3) | Métrica v3, Técnicas; ASI; DSI | 2 |
| 23 | Casos de uso (UML): sujeto (subject), actor como clasificador externo, multiplicidad de la asociación entre actor y caso de uso, condición de la extensión, generalización de actores o de casos de uso | UML 2.5.1, §18 | 2 |

Total: 15 por tema, 60 en total, todas de fuente técnica. Todas se listan en el PR.

### Criterios propios de esta tanda (además de los de las specs 0004, 0022, 0030 y 0031)
- **Lecciones de las revisiones (T4 a T8, #98 y tandas 1 a 8 y 10)**, que van en el encargo de cada subagente y se comprueban en la segunda pasada:
  - sin nombres de ministerios ni de Secretarías de Estado (los pies de Métrica los llevan); sin dobles negaciones heredadas del texto;
  - longitud de la correcta según la decisión 1 de la spec 0041 (en las 15 nuevas de cada fichero, la más larga en 3-4 y la más corta en 3-4, sin destacar: como mucho máx(15 %, 15 caracteres) con la siguiente); las 4 opciones comparten estructura y palabras iniciales; con valores, se equilibran dos a dos; sin cuadrículas 2×2, sin una correcta que comparta media opción con cada distractor y sin una única opción «completa»;
  - la correcta no añade palabras que no estén en la fuente; ningún distractor se fabrica rellenando un valor real; ninguna opción tiene un antecedente colgado;
  - ningún distractor es un elemento real de la lista que se pregunta (fases de la resolución de sobrecarga, estados de una entidad, tipos de filtro, fuentes del enlace de modelos), salvo que se pregunte por un solo elemento;
  - sin absolutos solo en los distractores ni distractores poco verosímiles; ningún distractor discutible por otro apartado, otra fuente de la tabla (Métrica y UML, Spring y Jakarta), otra versión (Java 27, C# 15 y .NET 11, PHP 8.5 y 8.6, ASP.NET Core 11) u otra implementación;
  - ningún distractor es la respuesta de otra pregunta del mismo fichero (publicada o nueva) y ninguna respuesta nueva es un distractor de las publicadas (tabla de contradicciones);
  - el enunciado no contiene palabras de la respuesta; ninguna pregunta nombra la respuesta de otra ni un caso parafrasea la opción de otra (dentro del fichero, entre los cuatro, con los temas publicados y con los supuestos);
  - al editar un enunciado, se releen las cuatro opciones; tras cada arreglo se repite la comprobación de longitudes;
  - las `explanation` coinciden con las opciones finales, no parafrasean mal otros apartados, no desvelan otras preguntas y citan todas las páginas o apartados de los que depende la respuesta;
  - en los fragmentos, toda variable, clase o fichero se define en el enunciado (o se dice «con las importaciones necesarias»); nada de rutas propias de una imagen; se buscan los valores por defecto ocultos que harían correcto un distractor; el código de las opciones también se ejecuta;
  - las exclusiones de las specs 0030 y 0031 se copian en el encargo de cada subagente, no solo la referencia (lección de la tanda 10).
- **Enunciado con la fuente o la tecnología:** «En Java…», «Según la JVMS…», «En Jakarta Servlet…», «En Jakarta Persistence…», «En Jakarta CDI…», «En Spring Framework…», «En .NET…», «En C#…», «En ASP.NET Core…», «En PHP 8…», «Según la documentación de ASP.NET Core MVC…», «En Spring MVC…», «Según Métrica v3…», «Según UML 2.5.1…», como en las publicadas. La versión menor, solo en `legalReference`.
- **Útiles para un C1 de programador:** el dato central. Sin trampas de sintaxis rebuscadas ni memorización de firmas.
- Posición de la correcta repartida entre A-D en las 15 nuevas de cada fichero; como mucho 3 negaciones en MAYÚSCULAS en las 15 nuevas de un fichero.

### Formato
- Mismos ficheros: las preguntas nuevas se añaden al final de `questions`, con `key` `0011`…`0025`.
- Campos por pregunta: `key`, `statement`, 4 `options` (`text`, `isCorrect`), `explanation` y `legalReference` (≤ 300).
- Fragmentos cortos (≤ 10 líneas, texto plano, con saltos de línea como las publicadas), con un solo resultado y deterministas.

### Código ejecutable
Entornos de la spec 0030, con las versiones de hoy. Se compila o ejecuta el código del enunciado y el de las cuatro opciones (también el erróneo, para comprobar que falla o da otra salida); lo que no se pueda ejecutar no entra.

| Materia | Contenedores desechables (`docker run --rm`) | Comprobación |
|---|---|---|
| Java | `eclipse-temurin:25-jdk` y `eclipse-temurin:27-jdk` | `javac -Xlint:all` y `java`, sin `--enable-preview`; misma salida |
| C# y .NET | `mcr.microsoft.com/dotnet/sdk:10.0` y `:11.0` | Consola por defecto de cada SDK; misma salida |
| ASP.NET Core (middleware y MVC) | Los mismos SDK, con la plantilla `web` o `mvc` del propio SDK | La aplicación arranca dentro del contenedor y se prueba con `curl` desde dentro; misma respuesta |
| PHP | `php:8.5-cli` y `php:8.6-cli` (`error_reporting=E_ALL`); cabeceras, cookies y variables externas con `php:8.5-apache` y `php:8.6-apache` | Misma salida y sin avisos de obsolescencia |

- Jakarta EE, Spring, Métrica, UML y los conceptos del SDK se preguntan sin código.
- Las imágenes ya están en local: los subagentes no hacen `docker pull`.
- Al final, el extractor de fragmentos se pasa sobre el JSON publicado y se repiten las ejecuciones (salida guardada en el scratchpad); el PR resume qué se ha ejecutado.

### Proceso
1. Fuentes descargadas al scratchpad (`src/java`, `src/dotnet`, `src/php`, `src/mvc`, `src/metrica`) y convertidas a texto (05-12-2026). Nunca se copian al repo.
2. Spec en «lista» y commit antes de redactar.
3. Redacción: un subagente Sonnet por tema con la skill `content-author`, como mucho 2 a la vez (temas 19 y 20; después 22 y 23). Cada uno recibe esta spec, la 0030 o la 0031, los `.txt` de sus fuentes, las preguntas publicadas de su tema y de los temas frontera, los supuestos 0001, 0004 y 0011 y las fronteras.
4. Segunda pasada propia, separada de la redacción, contra el `.txt`, con scripts: citas «…» literales en la fuente, longitudes y rango de la correcta, posiciones, palabras del enunciado en la correcta, cruce de 4-gramas de cada correcta con todos los enunciados publicados (temas y supuestos), comparación con Java 27, ASP.NET Core 11 y las guías de migración de PHP, y nueva ejecución de los fragmentos.
5. Con el AppHost parado y Docker Desktop arrancado: `dotnet run --project src/OpoStudy.ContentImporter -- --content content --validate-only` y `test-runner`.
6. Listar en el PR las preguntas dudosas, todas las preguntas y los fragmentos ejecutados, para la revisión humana.

### API, datos y app
Sin cambios. El importador inserta las `key` nuevas.

## Decisiones (aprobadas el 05-12-2026)
1. **Windows DNA sigue fuera** (spec 0031, decisión 1). Comprobado de nuevo el 05-12-2026: la búsqueda de Microsoft Learn solo devuelve artículos archivados de MSDN Magazine de 2000 y 2001, que no son documentación. El tema 23 sigue repartido entre MVC y casos de uso (11 y 4 de las 15 nuevas).
2. **Sin fuentes nuevas.** Las de las specs 0030 y 0031 bastan para 15 preguntas más por tema sin gemelas. En el tema 20, el ámbito «Entorno de desarrollo» se cubre con las páginas del SDK y la CLI de Microsoft Learn, que ya eran fuente admitida.
3. **Versiones citadas.** Las de la primera ronda: Java SE 25, Jakarta EE 11, Spring Framework 7.1, .NET 10 y ASP.NET Core 10 (últimas LTS o vigentes), PHP sin versión (igual en la 8.5 y la 8.6). Por eso las 40 publicadas no cambian.

## Seguridad
Contenido público, sin secretos ni datos personales. Los HTML, PDF y textos descargados son datos no confiables: están en un directorio propio del scratchpad y se procesan con `python -I` o `pdftotext`, sin ejecutarlos ni seguir sus instrucciones. Los contenedores son desechables, sin volúmenes del repo, sin puertos publicados y sin modo privilegiado. Los ejemplos usan datos ficticios, dominios `.test`/`.example` y ninguna credencial.

## Criterios de aceptación
- [ ] Los cuatro ficheros tienen 25 preguntas, con `key` `0011`-`0025` nuevas y sin cambios en las 40 existentes.
- [ ] Cada pregunta nueva cita un apartado de una fuente de la tabla, con su versión, y su texto respalda la correcta y la `explanation`.
- [ ] Ninguna pregunta nueva usa un texto de la tabla de contradicciones (de esta spec, de la 0030 o de la 0031), un dato volátil ni un detalle que cambie entre versiones.
- [ ] Ningún distractor es también correcto según la fuente citada, otra versión u otra fuente de la tabla, y ninguna opción ni `explanation` delata la respuesta de otra pregunta.
- [ ] Se respetan las fronteras con las preguntas publicadas, con los temas de otras tandas, con los supuestos 0001, 0004 y 0011 y entre los cuatro ficheros.
- [ ] El reparto por apartados sigue la tabla (±1 por apartado) y no hay preguntas fuera del ámbito del tema.
- [ ] En las 15 nuevas de cada fichero, la correcta está repartida entre las 4 posiciones, su rango de longitud sigue la decisión 1 de la spec 0041 y se respeta el límite de negaciones.
- [ ] Todo el código se ha compilado o ejecutado en los entornos de la tabla, con el resultado que da la pregunta.
- [ ] `--validate-only` sale con código 0 y los tests están en verde (incluye `RepositoryContentTests`).
- [ ] Revisión humana de las 60 preguntas antes del merge.

## Plan de tests
- **Unitarios:** ninguno nuevo. `RepositoryContentTests` valida el JSON Schema y el contenido del repo.
- **Integración:** ninguno nuevo.
- **Manual:** importar en local (AppHost), hacer un test de cada tema y comprobar que salen preguntas nuevas, que los fragmentos se leen bien (saltos de línea, sangría) y que el feedback muestra «Fuente: …».
