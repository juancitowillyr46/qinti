# CLAUDE.md (apps/simulator)

Reglas propias del simulador. El contexto del negocio está en el `CLAUDE.md` de la raíz; el diseño, en `docs/architecture.md` (sección 9), y las convenciones, en `docs/conventions.md` (sección 5).

## Qué es

Una página web, como `demo/chat/actors.html`, con un chat por número de teléfono (cliente, caja, domiciliario y dueño) conectado a la API real. Sirve para probar el agente a ojo, como se verá en WhatsApp. En el hito 9, el fundador escribe desde su WhatsApp, como cliente, y los demás actores responden desde la página.

Es React con TypeScript y Vite (decisiones del fundador, 2026-12-25: una página en lugar de una app Expo, y en React en lugar de HTML sin dependencias). **Nunca se compila ni se publica:** Vite la sirve en el PC, en `http://localhost:5173`, y le pasa a la API (`http://localhost:5070`) todo lo que va a `/api`. Así la página y los endpoints quedan en la misma dirección: no hay CORS ni dirección de la API que configurar.

## Vistas

- **Los chats lado a lado** (`?canal=<canal>&cliente=<número>`): el cliente (Sofía, si no se elige otro número), la caja, el domiciliario y el dueño, como en `actors.html`. Arriba se eligen el negocio y el número del cliente.
- **Un solo chat en toda la ventana** (`?canal=<canal>&numero=<número>`): "Abrir aparte" abre una ventana por actor. Mientras esa ventana está abierta, su chat sale de la vista lado a lado, y vuelve cuando se cierra: cada chat abierto mantiene una conexión, y el navegador admite 6 por dirección.
- Sin vista para celular: el fundador la usa en el PC.

## Estructura

- `index.html`, `vite.config.ts` (el puerto y el paso de `/api` a la API) y `tsconfig.json`.
- `src/`, en `kebab-case`: `api.ts` (los endpoints y sus formas), `use-chat.ts` (los mensajes de un número), `chat-view.tsx`, `message-line.tsx`, `app.tsx` (las dos vistas), `roles.ts`, `windows.ts` (las ventanas aparte) y `styles.css`.
- Es un paquete del workspace de pnpm de la raíz (`pnpm-workspace.yaml`), con las versiones fijas.

## Reglas

- **La demo es la referencia visual, no una dependencia.** No se carga nada de `demo/chat/`: lo que haga falta (burbujas, botones, listas y tarjetas) se copia aquí y se adapta. La demo de venta no cambia por culpa del simulador.
- **Estilo genérico, sin imitar a WhatsApp** (ni logo, ni nombre, ni íconos, ni ticks, ni fondo con dibujos). El comprobante es un recuadro genérico, como en la demo.
- **Dibuja `OutboundMessage` tal como llega** (`docs/architecture.md`, sección 7) y no decide nada: los precios, los destinatarios y los límites de WhatsApp viven en la API.
- **`fetch` para escribir y el `EventSource` del navegador para las respuestas en vivo.** React y nada más: otra librería se pregunta antes.
- **Sin secretos ni datos reales:** todo lo que tiene la página queda en el navegador, y los números son los del seed, ficticios.
- Textos de la interfaz en español y de usted.

## Estilos

`styles.css` importa `brand/tokens.css`: los colores, los radios, los espacios y la tipografía salen de sus variables. Sin colores ni medidas sueltas; las medidas propias del simulador (el ancho de un chat) son variables al comienzo del archivo.

## Pruebas

Sin pruebas automatizadas ni trabajo en el CI (`docs/testing.md`, sección 6). Lo que puede romperse en silencio se prueba en la API, también que sus endpoints no existan fuera de `Development`. Antes del PR, el chequeo de tipos pasa y el recorrido de los cuatro actores se hace en el navegador.

## Cómo se abre

Una vez, `corepack pnpm install` en la raíz. Después: Supabase local (`corepack pnpm db:start`), la API en `Development` (`dotnet run --project apps/api/src/Qinti.Api`) y la página. Se abre `http://localhost:5173`.

```bash
corepack pnpm simulator                             # la página, en http://localhost:5173
corepack pnpm --filter @qinti/simulator typecheck   # el chequeo de tipos
```
