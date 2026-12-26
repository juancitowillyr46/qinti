# Qinti

WhatsApp AI assistant that takes orders for small Colombian food businesses, so owners don't have to answer chats one by one.

Estado: validación. Todavía no hay producto en producción.

## Empezar
1. Lea `CLAUDE.md` (contexto) y `PLAN.md` (fases y tareas).
2. El diseño técnico está en `docs/` (índice en `docs/README.md`); las reglas de la API y del simulador, en `apps/api/CLAUDE.md` y `apps/simulator/CLAUDE.md`.
3. La demo: `docs/BRIEF_DEMO.md` y el guion en `demo/chat/scenarios.js`.
4. En desarrollo, los secretos van en User Secrets; `.env.example` solo nombra las variables del servidor. Nunca suba un `.env`.

Todos los datos de la demo son ficticios.

## Herramientas
- .NET SDK 10 (versión fijada en `global.json`), Node 24 con corepack y Docker Desktop.
- `corepack pnpm install` instala la CLI de Supabase del proyecto (no se instala globalmente) y lo que usa la página del simulador.
- `corepack pnpm db:start` y `corepack pnpm db:stop` encienden y apagan Supabase local. Usa los puertos por defecto, así que va un proyecto a la vez: antes, apague el de la academia.
- `corepack pnpm db:reset` deja la base local como nueva: aplica las migraciones y carga los datos de prueba ficticios. Al final imprime el comando de User Secrets que conecta la API como `app_agent`; ese se ejecuta una sola vez.
- `dotnet run --project apps/api/src/Qinti.Api` enciende la API en `http://localhost:5070`; `GET /health` dice si responde y si llega a la base de datos.
- `corepack pnpm simulator` abre el simulador en `http://localhost:5173`: un chat por actor, contra la API encendida.
