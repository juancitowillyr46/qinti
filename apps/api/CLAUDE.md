# CLAUDE.md (apps/api)

Reglas propias de la API. El contexto del negocio está en el `CLAUDE.md` de la raíz; el diseño, en `docs/` (índice en `docs/README.md`).

La solución todavía no existe: se crea en el primer paso del plan de la v0.1. Estas reglas valen desde ese momento.

## Estructura

- Solución `Qinti.slnx`, .NET 10. `Directory.Build.props` con `Nullable`, `TreatWarningsAsErrors` y `EnforceCodeStyleInBuild`; las versiones de los paquetes, en `Directory.Packages.props`.
- `src/Qinti.Api`: un solo proyecto, como la POC de pizza.
  - `Features/<Área>/<CasoDeUso>/`: un slice por caso de uso (`Request`, `Response`, `Validator`, `Handler`, `Endpoint`).
  - `Agent/`: ciclo del modelo, funciones, borrador y `ClaimCheck`.
  - `Domain/`: `Result`, `Error`, estados, totales y `OutboundMessage`.
  - `Infrastructure/`: `Database`, `Http`, `Models`, `Channels` y `Tenancy`.
- `src/Qinti.Console`: cliente de consola sobre los endpoints del simulador.
- `tests/Qinti.UnitTests` y `tests/Qinti.IntegrationTests`.
- `evals/`: las 20 conversaciones contra el modelo real; no corren en CI.
- `openapi/v1.json`: el contrato generado; una prueba lo compara con el código.

## Reglas

- Sin repositorios sobre EF, sin mediador y sin abstracciones nuevas sin una razón concreta. Los canales sí la tienen: dos implementaciones reales.
- **El código decide** precios, menú, disponibilidad, totales, estados y destinatarios; el modelo entiende el texto y redacta (decisión 6).
- **Ninguna función del modelo recibe identificadores** (negocio, cliente, teléfono ni destinatario), y cada rol ve solo sus funciones.
- **El negocio sale solo del canal del mensaje** (o de la ruta, en el portal). El contexto se abre por mensaje, no por petición. Ver `docs/security.md`.
- Los endpoints del simulador se registran solo en `Development` y solo operan sobre canales `SIMULATOR`. CORS, también solo en `Development` y para los orígenes del servidor de Expo del simulador.
- Enums en PascalCase en C#, guardados como `text` en UPPER_SNAKE. Errores de negocio con `Result`; Problem Details con `code` y `traceId`. Ver `docs/conventions.md`.
- Migraciones solo con EF Core; el SQL de `database/` viaja dentro de ellas.
- Secretos en User Secrets durante el desarrollo; nunca en `appsettings.json` ni en el repositorio.

## Pruebas

Solo lo que puede romperse en silencio (`docs/testing.md`): PostgreSQL real con Testcontainers (`supabase/postgres`), el modelo con guion (`ScriptedChatClient`) y nada de EF InMemory. Cada prueba crea su propio negocio.

## Comandos

```bash
dotnet build apps/api/Qinti.slnx
dotnet test  apps/api/Qinti.slnx
dotnet format apps/api/Qinti.slnx --verify-no-changes
corepack pnpm db:start   # Supabase local; antes, apague el de la academia
corepack pnpm db:stop
```
