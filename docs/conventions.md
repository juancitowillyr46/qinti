# Convenciones

Estado: 2026-12-24. Tomadas de `academy-platform` (su `docs/conventions.md`, secciones 6.1 y 6.2) y de la POC de pizza. Donde los dos proyectos difieren, gana la academia, porque el portal del dueño vendrá después, salvo en el dinero (pesos enteros, como la POC). Las convenciones de la base de datos están en [data-model.md](data-model.md) (sección 1).

## 1. Idioma y nombres

- **En inglés:** el código, los nombres de archivos y carpetas, las claves de JSON, las ramas, los commits, los comentarios, los mensajes de los scripts y los errores técnicos.
- **En español y de usted:** lo que lee una persona (mensajes del agente, la demo, los documentos como este).
- **Archivos en `kebab-case`**, sin espacios, tildes ni ñ. Excepciones:
  - `CLAUDE.md`, `PLAN.md`, `BRIEF_DEMO.md`, `PALETTE.md` y `README.md`, en mayúsculas;
  - el código .NET, en PascalCase (`Qinti.Api`, `Program.cs`), como en los dos proyectos;
  - cada SQL de `database/`, con el nombre de su objeto (`resolve_channel.sql`, `app_agent.sql`).

## 2. Código .NET

**Lo verifican las herramientas, no la revisión manual:**
- `Directory.Build.props`: `Nullable` activado, `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild` y `AnalysisMode` `Recommended`.
- `.editorconfig` en la raíz, con las reglas de C# como `warning`. El CI ejecuta `dotnet format --verify-no-changes`.

**Estilo:**
- Espacios de nombres por archivo; clases `sealed` por omisión; `record` para peticiones, respuestas y DTOs; constructores primarios para inyectar dependencias; `CancellationToken` de punta a punta; nunca `async void`.
- Nombres: casos de uso con verbo + objeto (`SendMessage`, `MarkOrderReady`); interfaces con `I`; campos privados `_camelCase`.
- Métodos cortos, con un solo nivel de abstracción. Si un handler crece, sus reglas pasan a la entidad o a métodos privados con nombre.

**Slices:**
- Cada caso de uso vive en `Features/<Área>/<CasoDeUso>/`, con `Request`, `Response`, `Validator`, `Handler` y `Endpoint`.
- Sin repositorios sobre EF, sin mediador y sin abstracciones nuevas sin una razón concreta. Los canales sí la tienen: dos implementaciones reales (simulador y WhatsApp).
- Errores de negocio con `Result` y `Error(Code, Title, Detail, Status)`; FluentValidation para la forma de las peticiones.
- Enums en PascalCase en C#, guardados como `text` en UPPER_SNAKE.

## 3. API REST

| Tema | POC de pizza | Academia | **Qinti** |
|---|---|---|---|
| Éxito | Recurso directo, sin envoltorio | Igual | Igual |
| Errores | Problem Details, `code` en minúsculas | Problem Details, `code` en MAYÚSCULAS + `traceId` | **Como la academia** |
| `detail` del error | En inglés (lo leía el modelo) | En español | **En español**: lo leerá el portal |
| Rutas | `/chat`, sin versión | `/api/v1/...` | **`/api/v1/...`** |
| Dinero | Pesos enteros | Número + moneda | **Pesos enteros** (solo COP) |
| JSON | camelCase, ids como texto | camelCase, enums UPPER_SNAKE, números estrictos | **Como la academia** |
| Contrato | OpenAPI + Scalar | OpenAPI generado y guardado en el repositorio, con una prueba que lo compara | **Como la academia** |
| Errores de las funciones del modelo | `{code, title, detail}` para que se corrija solo | — | **Como la POC** |

**Reglas:**
- Rutas bajo `/api/v1`, en inglés, con recursos en plural y en `kebab-case`. Las acciones de negocio van como subrecurso con verbo (`POST .../orders/{id}/cancel`).
- Éxito sin envoltorio: GET 200; POST 201 con `Location` al crear, o 202 si la acción es asíncrona (los mensajes); PUT y PATCH 200; DELETE 204.
- Listas como `{ items }` en la v0.1. Con el portal, `{ items, page, pageSize, totalCount, totalPages }`, con un máximo de 100, como en la academia.
- JSON en camelCase; enums en UPPER_SNAKE; ids `uuid` como texto; fechas ISO 8601 en UTC; `null` explícito.
- Dinero en pesos enteros.
- Errores con Problem Details: `code` en UPPER_SNAKE, `traceId`, `detail` en español y `errors` por campo cuando falla la validación.
- OpenAPI generado desde el código y guardado en `apps/api/openapi/v1.json`; una prueba lo compara. Scalar solo en `Development`.
- Los resultados de las funciones llegan al modelo en memoria, sin HTTP: el JSON de éxito o `{ code, title, detail }`, para que el modelo se corrija.

**Códigos de error de la v0.1:**

| Código | HTTP | Cuándo |
|---|---|---|
| `VALIDATION_ERROR` | 400 | La petición no cumple el contrato; trae `errors` por campo |
| `INVALID_SIGNATURE` | 401 | La firma del webhook no es válida |
| `RESOURCE_NOT_FOUND` | 404 | No existe, es de otro negocio o es un canal real visto desde el simulador (para no revelarlo) |
| `RATE_LIMITED` | 429 | Demasiados mensajes de un número; trae `Retry-After` |
| `INTERNAL_ERROR` | 500 | Error inesperado, sin detalles internos |

## 4. Commits y PR

**Conventional Commits en inglés**, como en `academy-platform` y en la POC. Se usan desde el 2026-12-24; los commits anteriores no se reescriben.

```
<tipo>(<ámbito>): <descripción en inglés, en imperativo y en minúsculas>
```

| Tipo | Cuándo |
|---|---|
| `feat` | Funcionalidad nueva |
| `fix` | Corrección |
| `test` | Solo pruebas |
| `refactor` | Cambio interno sin cambiar el comportamiento |
| `docs` | Documentación |
| `ci`, `build`, `chore` | Workflows, paquetes, herramientas y orden del repositorio |

- **Ámbito**, opcional: el área (`api`, `agent`, `db`, `simulator`, `whatsapp`, `demo`, `brand`, `outreach`, `ci`).
- Ejemplos: `feat(agent): take a lunch order by chat`, `fix(demo): keep the list button inside the bubble`, `docs: add the data model`.
- **Cuerpo** opcional, en inglés, para explicar el porqué.
- Cuando Claude participa, el commit termina con su línea `Co-Authored-By`.
- **Título del PR** con el mismo formato: al fusionar con *squash*, GitHub lo usa como mensaje del commit en `main`.
- Sin código de historia al final: Qinti no tiene un backlog con códigos (la academia usa `HU-NN.MM`).
