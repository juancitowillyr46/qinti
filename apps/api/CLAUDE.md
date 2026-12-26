# CLAUDE.md (apps/api)

Reglas propias de la API. El contexto del negocio está en el `CLAUDE.md` de la raíz; el diseño, en `docs/` (índice en `docs/README.md`).

## Cómo se trabaja

Como en la academia (su `CLAUDE.md`), sin OpenSpec. Claude avanza los hitos de `PLAN.md` sin pedir aprobación (decisión del fundador, 2026-12-24):
- Cada hito empieza en una conversación nueva, desde `PLAN.md` y los documentos que el hito cita, y va en su propia rama y su PR (`docs/conventions.md`, sección 4).
- Primero, una evaluación corta: qué cambia, qué puede fallar, qué se verificó y qué no. Va en la descripción del PR, junto con las decisiones técnicas tomadas dentro del diseño de `docs/`.
- Primero las pruebas del hito, solo las que pide `docs/testing.md`, y después el código hasta que pasen.
- Siempre se separa lo verificado de lo supuesto. Nada se da por hecho.
- El PR se fusiona con squash cuando el CI pasa y la revisión de "Antes de abrir el PR" está completa. Las actividades terminadas se marcan en `PLAN.md` dentro del mismo PR.
- Al cerrar el hito, un informe corto para el fundador: qué quedó, cómo comprobarlo, el enlace del PR y lo que no se verificó.

**Se para y se le pregunta al fundador** solo si:
- el código y los documentos no coinciden, o hace falta una decisión grande (arquitectura, un servicio de pago, borrar o reescribir mucho);
- hay que tocar el texto de `demo/chat/scenarios.js` o la demo publicada;
- algo solo lo puede hacer él (la cuenta de Meta, los secretos);
- falla una prueba de aislamiento y no se encuentra la causa.

## Estructura

- Solución `Qinti.slnx`, .NET 10. `Directory.Build.props` con `Nullable`, `TreatWarningsAsErrors` y `EnforceCodeStyleInBuild`; las versiones de los paquetes, en `Directory.Packages.props`.
- `src/Qinti.Api`: un solo proyecto, como la POC de pizza.
  - `Features/<Área>/<CasoDeUso>/`: un slice por caso de uso, con un archivo por pieza y el caso de uso como prefijo (`SendMessageEndpoint.cs`, `…Request`, `…Response`, `…Validator`, `…Handler`).
  - `Agent/`: ciclo del modelo, funciones, borrador y `ClaimCheck`.
  - `Domain/`: `Result`, `Error`, estados, totales y `OutboundMessage`.
  - `Infrastructure/`: `Database`, `Http`, `Models`, `Channels` y `Tenancy`.
- `src/Qinti.Console`: cliente de consola sobre los endpoints del simulador.
- `tests/Qinti.UnitTests` y `tests/Qinti.Integration.Tests`, con los nombres que usan la POC y la academia.
- `evals/`: las 20 conversaciones contra el modelo real; no corren en CI.
- `openapi/v1.json`: el contrato generado; una prueba lo compara con el código.

## Reglas

- Estilo, comentarios, slices, entidades, concurrencia y "Código terminado en la primera entrega": `docs/conventions.md` (sección 2). Sin repositorios sobre EF, sin mediador y sin abstracciones nuevas sin una razón concreta; los canales sí la tienen: dos implementaciones reales.
- **El código decide** precios, menú, disponibilidad, totales, estados y destinatarios; el modelo entiende el texto y redacta (decisión 6).
- **Ninguna función del modelo recibe identificadores** (negocio, cliente, teléfono ni destinatario), y cada rol ve solo sus funciones.
- **El negocio sale solo del canal del mensaje** (o de la ruta, en el portal). El contexto se abre por mensaje, no por petición. Ver `docs/security.md`.
- Los endpoints del simulador se registran solo en `Development` y solo operan sobre canales `SIMULATOR`. La página no es de la API: la sirve Vite en el PC y le pasa `/api`, así que no hay CORS (`apps/simulator/CLAUDE.md`). Desde el hito 9 (túnel del webhook), los endpoints solo responden en `localhost`.
- Enums en PascalCase en C#, guardados como `text` en UPPER_SNAKE. Errores de negocio con `Result`; Problem Details con `code` y `traceId`. Ver `docs/conventions.md`.
- Migraciones solo con EF Core; el SQL de `database/` viaja dentro de ellas.
- Secretos en User Secrets durante el desarrollo; nunca en `appsettings.json` ni en el repositorio.

## Pruebas

Solo lo que puede romperse en silencio (`docs/testing.md`): PostgreSQL real con Testcontainers (`supabase/postgres`), el modelo con guion (`ScriptedChatClient`) y nada de EF InMemory. Cada prueba crea su propio negocio.

## Antes de abrir el PR

- `build`, `test` y `format` pasan.
- El diff cumple "Código terminado en la primera entrega" (`docs/conventions.md`, sección 2).
- **Aislamiento entre negocios.** Son los 8 puntos de la academia (su `.claude/agents/tenant-isolation-reviewer.md`), adaptados a las dos puertas de Qinti, más dos propios. Cada punto queda OK o FALLA, con archivo y línea, y la lista va en la descripción del PR:
  1. El negocio sale solo del canal del mensaje (o de la ruta, en el portal). Ninguna petición trae `tenantId`.
  2. Ninguna función del modelo recibe identificadores: ni negocio, ni cliente, ni teléfono, ni destinatario.
  3. Lo de otro negocio no se revela: un recurso ajeno responde 404, nunca 403, y desde el simulador un canal real también; por WhatsApp, un número no autorizado se atiende como cliente.
  4. Nadie desactiva el filtro `Tenant` de EF.
  5. Nadie asigna `TenantId` a mano: lo hace el interceptor de `SaveChanges`.
  6. Cada tabla nueva tiene RLS, sus políticas en `database/` dentro de la migración y sus llaves foráneas con `tenant_id`; cada vista nueva, `security_invoker = true`.
  7. Lo nuevo que lee o escribe datos de un negocio queda cubierto por una prueba de aislamiento ("A no lee ni escribe B").
  8. Nada usa `service_role` ni `bypassrls`: el agente se conecta como `app_agent` y el portal, cuando llegue, como `app_api`.
  9. Los destinatarios los decide el código, nunca el modelo.
  10. Los botones se validan de nuevo: rol, negocio y estado.
- Si el cambio toca seguridad, aislamiento, dinero o datos personales, se dice en la sección "Para el fundador" del PR y en el informe. El PR se fusiona igual cuando el CI pasa, y el fundador lo revisa después; si algo no le convence, se corrige en un PR nuevo (decisión del fundador, 2026-12-24). El hito 9, WhatsApp, sí espera su visto bueno, porque usa números reales.

## Comandos

```bash
dotnet build apps/api/Qinti.slnx
dotnet test  apps/api/Qinti.slnx
dotnet format apps/api/Qinti.slnx --verify-no-changes
dotnet run --project apps/api/src/Qinti.Api       # http://localhost:5070: /health y, en Development, /scalar
ollama pull qwen3.5:4b   # el modelo del agente (sección Model de appsettings.json); Ollama escucha en http://localhost:11434
dotnet run --project apps/api/src/Qinti.Console   # escribe como cualquier número a un negocio de prueba: /numero, /negocio, /boton, /imagen, /salir
corepack pnpm simulator   # la página del simulador en http://localhost:5173, con la API encendida
dotnet run --project apps/api/src/Qinti.Api -- --Model:Name=qwen2.5:7b   # la API con otro modelo
dotnet run --project apps/api/src/Qinti.Console -- evals qwen3.5:4b   # las 20 conversaciones, con la base como nueva (apps/api/evals/README.md)
UPDATE_OPENAPI=1 dotnet test apps/api/Qinti.slnx --filter OpenApiContract   # regenera openapi/v1.json
corepack pnpm db:start   # Supabase local; antes, apague el de la academia
corepack pnpm db:reset   # base local como nueva: migraciones, contraseña de app_agent y datos de prueba
corepack pnpm db:stop
# Una vez: la API se conecta como app_agent (la contraseña local la pone db:reset)
dotnet user-secrets set ConnectionStrings:Default "Host=127.0.0.1;Port=54322;Database=postgres;Username=app_agent;Password=app_agent_local_password" --project apps/api/src/Qinti.Api
# WhatsApp (hito 9). Los secretos los guarda el fundador, una vez; los nombres están en .env.example
dotnet user-secrets set WhatsApp:AppSecret "<secreto de la app de Meta>" --project apps/api/src/Qinti.Api
dotnet user-secrets set WhatsApp:VerifyToken "<token de verificación del webhook>" --project apps/api/src/Qinti.Api
dotnet user-secrets set WhatsApp:AccessTokens:whatsapp-token-dona-rosa "<token de acceso>" --project apps/api/src/Qinti.Api
# El canal de WhatsApp de la base local: un insert en channels con el phone_number_id, el WABA y access_token_ref, en local/whatsapp-channel.sql (git lo ignora); db:reset lo carga
ngrok http 5070 --url https://<su-dominio>.ngrok-free.dev   # el túnel del webhook; en Meta: https://<su-dominio>.ngrok-free.dev/api/v1/webhooks/whatsapp
```
