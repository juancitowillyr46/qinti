# Convenciones

Estado: 2026-12-24. Tomadas de `academy-platform` (su `docs/conventions.md`, secciones 6.1 y 6.2) y de la POC de pizza; las del simulador, del móvil de la academia. Donde los dos proyectos difieren, gana la academia, porque el portal del dueño vendrá después, salvo en el dinero (pesos enteros, como la POC). Las convenciones de la base de datos están en [data-model.md](data-model.md) (sección 1).

## 1. Idioma y nombres

- **En inglés:** el código, los nombres de archivos y carpetas, las claves de JSON, las ramas, los commits, los comentarios, los mensajes de los scripts y los errores técnicos.
- **En español y de usted:** lo que lee una persona (mensajes del agente, la demo, los documentos como este).
- **Archivos en `kebab-case`**, sin espacios, tildes ni ñ. Excepciones:
  - `CLAUDE.md`, `PLAN.md`, `BRIEF_DEMO.md`, `PALETTE.md` y `README.md`, en mayúsculas;
  - el código .NET, en PascalCase (`Qinti.Api`, `Program.cs`), como en los dos proyectos;
  - cada SQL de `database/`, con el nombre de su objeto (`resolve_channel.sql`, `app_agent.sql`);
  - las rutas de Expo Router, con los nombres que pide la librería (`_layout.tsx`, `[phone].tsx` y carpetas de grupo como `(phones)`).

## 2. Código .NET

**Lo verifican las herramientas, no la revisión manual:**
- `Directory.Build.props`, el mismo de la POC y de la academia: `Nullable` activado, `TreatWarningsAsErrors`, `EnforceCodeStyleInBuild`, `AnalysisLevel` `latest` y `AnalysisMode` `Recommended`.
- `.editorconfig` en la raíz, con las reglas de C# como `warning`. El CI ejecuta `dotnet format --verify-no-changes`.

**Estilo:**
- Espacios de nombres por archivo; clases `sealed` por omisión; `record` para peticiones, respuestas y DTOs; constructores primarios para inyectar dependencias; `CancellationToken` de punta a punta; nunca `async void`.
- Nombres: casos de uso con verbo + objeto (`SendMessage`, `MarkOrderReady`); interfaces con `I`; campos privados `_camelCase`.
- Métodos cortos, con un solo nivel de abstracción. Si un handler crece, sus reglas pasan a la entidad o a métodos privados con nombre.

**Comentarios** (como en la academia, decisión del 2026-12-17):
- El código se explica solo. Antes de escribir un comentario se extrae un método o se nombra la condición o la constante, también en concurrencia, seguridad y reglas de negocio.
- Solo queda el comentario que cuenta algo externo que ningún nombre puede decir: un límite de WhatsApp o de Supabase, una llave foránea que agrega la migración.
- Los `<summary>` van en una línea y solo en los tipos que publica Scalar; en lo interno no repiten el nombre.
- Sin código comentado. Un `TODO` dice en qué hito o idea de `PLAN.md` se resuelve (`// TODO PLAN.md ideas: several couriers`).

**Slices:**
- Cada caso de uso vive en `Features/<Área>/<CasoDeUso>/`, con un archivo por pieza y el nombre del caso de uso como prefijo, como en los dos proyectos: `SendMessageEndpoint.cs`, `SendMessageRequest.cs`, `SendMessageResponse.cs`, `SendMessageValidator.cs` y `SendMessageHandler.cs`.
- El endpoint llama al handler y convierte su `Result` en HTTP (Problem Details si falla).
- Sin repositorios sobre EF, sin mediador, sin AutoMapper (mapeos a mano), sin clases `Helper` o `Utils`, sin herencia de más de un nivel y sin abstracciones nuevas sin una razón concreta. Los canales sí la tienen: dos implementaciones reales (simulador y WhatsApp).
- Si varios slices repiten una consulta, se extrae como extensión de `IQueryable` (como `MenuQueries` en la POC), no como repositorio.
- Errores de negocio con `Result` y `Error(Code, Title, Detail, Status)`, agrupados en una clase estática por área en `Domain/` (`OrderErrors`, `MenuErrors`), como en la POC; FluentValidation para la forma de las peticiones.

**Entidades y datos:**
- Las entidades son clases `sealed` en `Infrastructure/Database/`, con su configuración de EF (`IEntityTypeConfiguration`) en el mismo archivo, como en la academia. Sus reglas viven en métodos pequeños de la entidad (`order.MarkReady()`); las que involucran varias entidades (totales, transiciones de estado) van en `Domain/`.
- Los ids son uuid v7 y los genera la API (`Guid.CreateVersion7()`), nunca la base.
- Enums en PascalCase en C#, guardados como `text` en UPPER_SNAKE con un conversor aplicado a todos (`UpperSnakeEnumConverter<T>`, como en la academia). El `check` de cada columna sale del enum ([data-model.md](data-model.md), sección 1).
- **Escrituras que pueden chocar:** toda escritura que pueda cruzarse con otra va en una transacción serializable con reintento, como `SerializableTransaction` en la academia: confirma solo si el `Result` es un éxito. Por ejemplo, el número del día y el contador de vendidos cuando dos pedidos se confirman a la vez, o un cambio de estado.

**Arranque y configuración:**
- `Program.cs` solo llama a extensiones por área (`AddDatabase`, `AddAgent`, `AddFeatures`, `MapFeatures`), como en la POC, y no se edita al agregar un caso de uso.
- Una clase de opciones por sección (`AgentOptions`, con su `Section`), validada al arrancar (`ValidateOnStart`). Los secretos, en User Secrets ([apps/api/CLAUDE.md](../apps/api/CLAUDE.md)).

**Código terminado en la primera entrega** (como en la academia, decisión del 2026-12-13): el código se escribe en su forma final; nada se deja para refactorizar después. Vale para la API y para el simulador. Antes del PR se revisa el diff:
- **Base de datos:** cada handler va a la base las veces necesarias y no más; sin consultas repetidas, sin cargar entidades o columnas que no usa y sin N+1.
- **Una regla, un lugar:** un filtro, una condición o un cálculo no se copia entre slices o pantallas; se extrae.
- **Legible:** nombres que dicen qué hace el código; métodos cortos; sin condicionales duplicados.
- **Sin sobrar:** ninguna abstracción sin razón, nada "por si acaso" y sin código muerto.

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
- Errores con Problem Details: `code` en UPPER_SNAKE, `traceId`, `detail` en español y `errors` por campo cuando falla la validación. El `type` sale del código (`https://qinti/errors/resource-not-found`), como en la academia.
- Cada endpoint declara sus errores con `ProducesProblem(status)`, también el 400, como en la POC y la academia: el contrato los documenta todos con el esquema `ApiProblem`. `ProducesValidationProblem` dejaría en el contrato un esquema que la API no envía.
- OpenAPI generado desde el código y guardado en `apps/api/openapi/v1.json`; una prueba lo compara. Scalar solo en `Development`.
- Los resultados de las funciones llegan al modelo en memoria, sin HTTP: el JSON de éxito o `{ code, title, detail }`, para que el modelo se corrija.

**Códigos de error de la v0.1:**

| Código | HTTP | Cuándo |
|---|---|---|
| `VALIDATION_ERROR` | 400 | La petición no cumple el contrato; trae `errors` por campo |
| `INVALID_SIGNATURE` | 401 | La firma del webhook no es válida |
| `RESOURCE_NOT_FOUND` | 404 | No existe, es de otro negocio o es un canal real visto desde el simulador (para no revelarlo) |
| `METHOD_NOT_ALLOWED` | 405 | La ruta existe, pero no con ese método HTTP (como en la POC y la academia) |
| `RATE_LIMITED` | 429 | Demasiados mensajes de un número; trae `Retry-After` |
| `INTERNAL_ERROR` | 500 | Error inesperado, sin detalles internos |

Un 4xx que arma el framework sin código propio (por ejemplo, 415 por un `Content-Type` equivocado) sale como `VALIDATION_ERROR` con su estado, y un 5xx, como `INTERNAL_ERROR`.

## 4. Commits y PR

**Conventional Commits en inglés**, como en `academy-platform` y en la POC:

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

**Ámbito, siempre**, como en la academia: el área que cambia.

| Ámbito | Qué cubre |
|---|---|
| `api` | La API .NET (`apps/api/`) y su diseño en `docs/` |
| `agent` | El ciclo del modelo, sus funciones y las evaluaciones |
| `db` | `database/`, `supabase/` y las migraciones |
| `simulator` | El simulador (`apps/simulator/`) |
| `whatsapp` | El canal de WhatsApp |
| `demo` | La maqueta del chat (`demo/`) y su guion |
| `brand` | Logo, paleta y textos del perfil (`brand/`) |
| `outreach` | Mensajes en frío y hoja de observación (`outreach/`) |
| `product` | Decisiones, plan e ideas (`CLAUDE.md`, `PLAN.md`) y documentos del producto (`faq.md`, `courier-flow.md`) |
| `repo` | Orden del repositorio y herramientas (`.gitignore`, `.editorconfig`, `package.json`) |
| `ci` | Workflows de GitHub Actions |

- Si el cambio toca varias áreas, lleva el ámbito de la principal: un escenario nuevo de la demo que además anota su decisión en `CLAUDE.md` es `feat(demo)`.
- La descripción empieza en minúscula y no lleva punto final; los nombres propios conservan su mayúscula (`chore(repo): pin the Supabase CLI`).
- Ejemplos: `feat(agent): take a lunch order by chat`, `fix(demo): keep the list button inside the bubble`, `docs(product): add the cashier decision`.
- **Cuerpo** opcional, en inglés, para explicar el porqué; si el cambio es grande, con una lista corta de lo que toca.
- Cuando Claude participa, el commit termina con su línea `Co-Authored-By`.
- Sin código de historia al final: Qinti no tiene un backlog con códigos (la academia usa `HU-NN.MM`).

**Ramas y PR**, como en la academia:
- Todo cambio llega a `main` por un PR, también la documentación. Cada hito va en su propia rama.
- La rama se llama `<tipo>/<descripción>`, en inglés y en `kebab-case`, como en la POC (`feat/api-foundation`, `fix/agent-local-model`).
- El PR se abre como borrador con el primer push, para que el CI corra en cada push, y pasa a listo cuando se cumple el "Listo cuando" del hito. La descripción va en español y sigue `.github/pull_request_template.md`.
- **GitHub exige las reglas en `main`**, porque el repositorio es público (decisión del fundador, 2026-12-24). Solo se entra por PR, con la rama al día y los checks obligatorios en verde: `secrets` desde ya y `build-test` desde el hito 1. Las reglas valen también para el administrador, y `main` no acepta *force push* ni se puede borrar.
- Se fusiona con *squash* y se borra la rama. El **título del PR** lleva el formato de los commits, porque GitHub lo usa como mensaje del commit en `main`.
- Antes de abrir el PR se revisa el diff contra "Código terminado en la primera entrega" (sección 2) y, si toca la API o la base, contra la lista de `apps/api/CLAUDE.md`.

## 5. TypeScript y React

Para el simulador, como el móvil de la academia (su `docs/conventions.md`, sección 6.5), pero recortado: sin Supabase, sin gluestack y sin formularios. Las reglas para trabajar en la app están en `apps/simulator/CLAUDE.md`.

| Pieza | Elección | Nota |
|---|---|---|
| Base | Expo SDK 58 (React Native 0.88, React 19.3) con `react-native-web` | La web es el objetivo; la app nativa, una opción |
| Navegación | Expo Router | Rutas por archivo |
| Estilos | NativeWind v5 (Tailwind CSS v4) | Versiones fijadas como en la academia: `nativewind` 5.0.0-rc.2, `react-native-css` 4.0.0-rc.1 y `lightningcss` 1.30.1 |
| Lenguaje | TypeScript ~6.0, en modo estricto | |
| Calidad | `tsc --noEmit` y ESLint 9 con `eslint-config-expo` | En el CI; sin pruebas al inicio ([testing.md](testing.md), sección 6) |

**Reglas:**
- **Archivos en `kebab-case`**, también los de componentes (`chat-bubble.tsx`, `phone-screen.tsx`); el componente se exporta en PascalCase (`ChatBubble`). Las rutas llevan los nombres que pide Expo Router (sección 1).
- **Rutas delgadas:** cada archivo de `app/` solo monta la pantalla de su feature. La lógica vive en `src/features/<feature>/` (`screens/`, `components/`, `api.ts`, `hooks/`) y lo compartido, en `src/shared/` (`ui/`, `theme/`). Una feature no importa otra, y `shared/` no importa features. Alias `@/` = `src/`.
- **Estilos solo con los tokens** de `global.css`, que salen de `brand/tokens.css`: colores, radios, tipografía y espacios. Sin colores ni medidas escritas a mano (`bg-[#fff]`, `h-[52px]`).
- **Textos de la interfaz en español y de usted**, como en todo Qinti (la academia usa tú).
- **Variables `EXPO_PUBLIC_*` solo con valores públicos** (la URL de la API). Nunca secretos: quedan en el navegador.
- Dependencias de Expo con `npx expo install`, para que sus versiones coincidan con el SDK.
