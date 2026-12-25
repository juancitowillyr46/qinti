# CLAUDE.md (apps/simulator)

Reglas propias del simulador. El contexto del negocio está en el `CLAUDE.md` de la raíz; el diseño, en `docs/architecture.md` (sección 9), y las convenciones, en `docs/conventions.md` (sección 5).

La página todavía no existe: se crea en el hito 8 de `PLAN.md`. Estas reglas valen desde ese momento.

## Qué es

Una página web, como `demo/chat/actors.html`, con un chat por número de teléfono (cliente, caja, domiciliario y dueño) conectado a la API real. Sirve para probar el agente a ojo, como se verá en WhatsApp. En el hito 9, el fundador escribe desde su WhatsApp, como cliente, y los demás actores responden desde la página. **Nunca se publica:** la sirve la API solo en `Development`, en `/simulator` (decisión del fundador, 2026-12-25, en lugar de una app Expo).

## Vistas

- **Los chats lado a lado**, como en `actors.html`.
- **Un solo chat en toda la ventana,** con el número en la dirección, para abrir una ventana por actor.
- Sin vista para celular: el fundador la usa en el PC.

## Estructura

- `index.html` y, si crece, sus archivos de CSS y JavaScript al lado, en `kebab-case`. Sin `package.json`, sin dependencias y sin compilación: se cambia el archivo y se recarga el navegador.
- La API sirve esta carpeta en `Development`. Como la página y los endpoints están en la misma dirección, no hay CORS ni URL de la API que configurar.

## Reglas

- **La demo es la referencia visual, no una dependencia.** No se carga nada de `demo/chat/`: lo que haga falta (burbujas, botones, listas y tarjetas) se copia aquí y se adapta. La demo de venta no cambia por culpa del simulador.
- **Estilo genérico, sin imitar a WhatsApp** (ni logo, ni nombre, ni íconos, ni ticks, ni fondo con dibujos). El comprobante es un recuadro genérico, como en la demo.
- **Dibuja `OutboundMessage` tal como llega** (`docs/architecture.md`, sección 7) y no decide nada: los precios, los destinatarios y los límites de WhatsApp viven en la API.
- **`fetch` para escribir y el `EventSource` del navegador para las respuestas en vivo.** Sin librerías.
- **Sin secretos ni datos reales:** todo lo que tiene la página queda en el navegador, y los números son los del seed, ficticios.
- Textos de la interfaz en español y de usted.

## Estilos

Los colores, los radios y la tipografía de `brand/tokens.css`, copiados como variables de CSS, como hace la demo. Sin colores ni medidas sueltas fuera de esas variables.

## Pruebas

Sin pruebas automatizadas ni trabajo en el CI (`docs/testing.md`, sección 6). Lo que puede romperse en silencio se prueba en la API, también que la página no exista fuera de `Development`.

## Cómo se abre

Supabase local (`corepack pnpm db:start` desde la raíz) y la API en `Development` (`dotnet run --project apps/api/src/Qinti.Api`). Después, `http://localhost:5070/simulator`.
