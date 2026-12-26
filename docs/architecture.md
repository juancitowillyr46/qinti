# Arquitectura

Estado: diseño para la v0.1 (2026-12-24). El código empezó con el hito 1, el esqueleto de la API.

## 1. Qué se construye

La API de Qinti recibe los mensajes de un canal (primero el simulador, que usan la consola y la página del hito 8, y después WhatsApp), los pasa al agente y envía cada respuesta por el canal de su destinatario (sección 7). El agente entiende el texto con un modelo de lenguaje, pero **los precios, el menú, la disponibilidad, los totales y los destinatarios los decide el código** (decisión 6 de `CLAUDE.md`).

Es multi-tenant desde el inicio: un mismo servidor atiende a varios negocios y cada mensaje se procesa dentro del negocio de su canal. Ver [security.md](security.md).

## 2. Stack

| Pieza | Elección | Nota |
|---|---|---|
| API | .NET 10, minimal APIs y vertical slices | Un solo proyecto, como la POC de pizza |
| Datos | PostgreSQL de Supabase con EF Core, Npgsql y `EFCore.NamingConventions` (snake_case) | Supabase local con la CLI y Docker; la nube, para el piloto |
| Validación | FluentValidation | La forma de las peticiones; las reglas de negocio van en el código del caso de uso |
| Modelo | `IChatClient` de Microsoft.Extensions.AI | Ollama (OllamaSharp) ahora; Claude Haiku con el SDK oficial de Anthropic (`AsIChatClient`) desde enero |
| Documentación de la API | OpenAPI generado desde el código y Scalar | Scalar solo en `Development` |
| Pruebas | xUnit, `WebApplicationFactory` y Testcontainers | Ver [testing.md](testing.md) |
| Tiempo real del simulador | SSE (`TypedResults.ServerSentEvents`) | Ver la sección 7 |
| Interfaz | Una página web en React con TypeScript, que Vite sirve solo en el PC | Es el simulador, para las pruebas (decisiones del fundador, 2026-12-25: una página en lugar de una app Expo, y en React). El portal, si llega, se decide entonces |

Modelos de Ollama instalados hoy:

| Modelo | Sirve para |
|---|---|
| `qwen2.5:7b` | Texto y funciones; no lee imágenes. Es el de la POC |
| `qwen3.5:4b` | Texto, funciones e **imágenes** (comprobantes, foto del menú). Razona por omisión: la API se lo apaga, porque `Model:Think` vale `false` si no se configura. Es el de la API desde el hito 6, donde llegó a 16 de 20 |
| `granite4:tiny-h`, `qwen2.5:3b` | Texto y funciones; alternativas livianas |

Cambiar de modelo es configuración, no código (decisión 7).

## 3. Estructura

```
apps/api/
├── CLAUDE.md                     reglas para trabajar en la API
├── Qinti.slnx
├── Directory.Build.props         advertencias como errores y análisis de código
├── Directory.Packages.props      versiones de paquetes centralizadas
├── openapi/v1.json               contrato generado; una prueba lo compara
├── evals/                        las 20 conversaciones para medir el modelo
├── src/
│   ├── Qinti.Api/
│   │   ├── Features/             un slice por caso de uso
│   │   ├── Agent/                ciclo del modelo, funciones, borrador, ClaimCheck
│   │   ├── Domain/               Result, Error, estados, totales, OutboundMessage
│   │   ├── Infrastructure/       Database, Http, Models, Channels, Tenancy
│   │   └── Migrations/
│   └── Qinti.Console/            cliente de consola sobre los endpoints del simulador
└── tests/
    ├── Qinti.UnitTests/
    └── Qinti.Integration.Tests/
apps/simulator/                   página del simulador, en React; Vite la sirve solo en el PC
database/                         roles, funciones y políticas (viajan en las migraciones) y el seed
supabase/config.jsonc             Supabase local
scripts/db-reset.mjs              deja la base local como nueva: migraciones y seed
```

El repositorio sigue la forma de `academy-platform` (`apps/`, `database/`, `supabase/`, `docs/`) y la API por dentro sigue la POC de pizza. No se usa la división en módulos de la academia: si Qinti crece, un área de `Features/` puede pasar a ser un módulo.

## 4. Orden de trabajo

| Paso | Qué | Para qué |
|---|---|---|
| 1. Consola | El agente con Ollama, con el rol de cliente | Afinar el ciclo modelo ↔ funciones y correr las 20 conversaciones |
| 2. Simulador web | Una página con los chats en vivo: cliente, caja, domiciliario y dueño | Probar a ojo el flujo completo con caja y botones, como se ve en WhatsApp |
| 3. WhatsApp | Webhook y canal de WhatsApp | Con el agente en 16 de 20 sin inventos (hito 6) y el número de prueba de Meta. El fundador es el cliente, desde su WhatsApp, y los demás actores responden desde la página |

El simulador web va antes que WhatsApp (decisión del fundador, 2026-12-25): la prueba de WhatsApp lo usa para la caja, el domiciliario y el dueño, y como página es corto. Esa decisión deshace otra del mismo día, que ponía WhatsApp primero para llegar antes al piloto: ahora van primero las pruebas. Conectar WhatsApp sigue siendo un traductor delgado sobre la cola del simulador, que es asíncrona. La consola no desaparece con el simulador web: queda para las pruebas automáticas, y el simulador web para las pruebas a ojo.

## 5. Flujo de un mensaje

Las dos entradas llegan a la misma cola y al mismo agente:

```
WhatsApp ─▶ Meta ─▶ webhook (firma HMAC) ──────────┐
                                                   ├─▶ misma cola ─▶ agente ─▶ respuesta
Simulador web ─▶ /simulator/... (solo desarrollo) ─┘    (canal WHATSAPP o SIMULATOR)
```

1. **Entrada.** El mensaje se guarda como `PENDING` en `messages`, con un `external_id` único: el `wamid` de WhatsApp o el id que genera el simulador. Un reintento de Meta o un doble clic no se procesan dos veces.
2. **Respuesta inmediata.** 200 a Meta o 202 al simulador, **después de guardar**. Si la app se reinicia, el mensaje no se pierde.
3. **Proceso en segundo plano.** Un trabajador toma el mensaje y abre un contexto **por mensaje**: el negocio del canal y el rol del número que escribe (miembro con rol, o cliente). Los textos seguidos de un cliente se contestan juntos (hito 9): el trabajador espera unos segundos después del último (`Agent:WaitForMoreSeconds`, 5 por omisión) y el agente los lee como un solo mensaje, así "un almuerzo", "con pollo" y "a domicilio" reciben una sola respuesta. Un botón, una foto o un mensaje de la caja o del domiciliario se contestan enseguida.
4. **Agente.** El modelo recibe el historial, el menú del día y **solo las funciones de ese rol**. Las funciones validan todo contra la base.
5. **Revisión.** El código revisa lo que dice el modelo (`ClaimCheck`) y arma los resúmenes y los totales.
6. **Salida.** El código decide los destinatarios (el cliente, la caja o el domiciliario) y envía cada `OutboundMessage` por el canal de su destinatario (sección 7).
7. **Cierre.** El mensaje queda `PROCESSED`. Si algo falla, se reintenta con un límite y queda `FAILED`, y la persona recibe un texto fijo ("Perdone, ¿me lo repite?").

El mismo recorrido, con los controles de seguridad de cada paso, está en [security.md](security.md) (sección 3).

### Entre los actores: domicilio con efectivo

```
   Cliente            Qinti             Caja          Domiciliario          Dueño
      │                 │                 │                 │                 │
      │ 1 Buenas tardes │                 │                 │                 │
      │────────────────▶│                 │                 │                 │
      │ 2 saludo fijo   │                 │                 │                 │
      │◀────────────────│                 │                 │                 │
      │ 3 un almuerzo a │                 │                 │                 │
      │ domicilio       │                 │                 │                 │
      │────────────────▶│                 │                 │                 │
      │ 4 ¿nombre y     │                 │                 │                 │
      │ dirección?      │                 │                 │                 │
      │◀────────────────│                 │                 │                 │
      │ 5 Sofía Castro, │                 │                 │                 │
      │ Cra 12 #25-14   │                 │                 │                 │
      │────────────────▶│                 │                 │                 │
      │ 6 total $17.000 │                 │                 │                 │
      │ y 3 botones     │                 │                 │                 │
      │◀────────────────│                 │                 │                 │
      │ 7 [Efectivo al  │                 │                 │                 │
      │ recibir]        │                 │                 │                 │
      │────────────────▶│                 │                 │                 │
      │ 8 #17 en        │                 │                 │                 │
      │ preparación     │                 │                 │                 │
      │◀────────────────│                 │                 │                 │
      │                 │ 9 comanda #17   │                 │                 │
      │                 │ [Listo]         │                 │                 │
      │                 │────────────────▶│                 │                 │
      │                 │ 10 toca [Listo] │                 │                 │
      │                 │◀────────────────│                 │                 │
      │                 │ 11 va con Pedro │                 │                 │
      │                 │────────────────▶│                 │                 │
      │                 │ 12 pedido #17 + [Salí]            │                 │
      │                 │─────────────────┼────────────────▶│                 │
      │                 │ 13 toca [Salí]  │                 │                 │
      │                 │◀────────────────┼─────────────────│                 │
      │ 14 va en camino │                 │                 │                 │
      │◀────────────────│                 │                 │                 │
      │                 │ 15 toca [Entregado y cobrado]     │                 │
      │                 │◀────────────────┼─────────────────│                 │
      │ 16 entregado y  │                 │                 │                 │
      │ cobrado         │                 │                 │                 │
      │◀────────────────│                 │                 │                 │
      │                 │ 17 ¿Cómo va el 17?                │                 │
      │                 │◀────────────────┼─────────────────┼─────────────────│
      │                 │ 18 entregado a las 13:27, en efectivo               │
      │                 │─────────────────┼─────────────────┼────────────────▶│
```

| Pasos | Lo que queda en la base de datos |
|---|---|
| 1–5 | `messages` de entrada y de salida; el pedido en curso, en `conversations.draft` |
| 6 | Nada nuevo: **el código** arma el resumen desde el borrador ($14.000 + $3.000) |
| 7 | `orders` #17 en `IN_PREPARATION` con `CASH`, `order_items`, `order_counters` = 17, `sold_count` + 1 y `order_status_history`; el borrador queda vacío |
| 8–9 | `messages` de salida al cliente y a la caja; la comanda lleva `order_id` |
| 10–11 | `READY` a las 13:14 (`source` MEMBER, Luisa) y `courier_member_id` = Pedro |
| 12–14 | `OUT_FOR_DELIVERY` a las 13:15 |
| 15–16 | `DELIVERED`, con `paid_at` y `delivered_at` a las 13:27 |
| 17–18 | Solo lectura: Rosa tiene el rol ADMIN; no cambia nada |

Variantes:
- **Con Nequi o Bancolombia:** en el paso 7 el pedido queda en `PENDING_PAYMENT`. Qinti envía los datos de pago, el cliente manda la imagen (se guarda en `payment_receipts`) y el pedido pasa a `IN_PREPARATION`. En el paso 15 el domiciliario toca solo [Entregado].
- **Para recoger:** no hay domiciliario. En el paso 11 Qinti le avisa al cliente que el pedido está listo, y cuando lo recoge, la caja toca [Entregado] o [Entregado y cobrado].

## 6. El agente

Se mantienen las lecciones de la POC de pizza, que logró 9 de 10 conversaciones correctas y 0 precios inventados, con unos 34 s por mensaje con Ollama en CPU:

- **El borrador vive en el servidor** (`conversations.draft`). No hay fila en `orders` hasta que el cliente acepta el resumen.
- **El modelo ve pocas funciones y propone cambios.** El código es dueño del borrador, los precios, el resumen y la confirmación.
- **Se rechaza lo inventado:** productos que nadie mencionó, datos que el cliente no dio, una modalidad que no dijo, opciones que no existen. Una nota que el cliente no escribió no se guarda, aunque el plato sí; con el nombre y la dirección, se guarda solo el que el cliente dio.
- **Sin modelo cuando no hace falta.** Un "sí" a secas, los botones y las preguntas de estado los resuelve el código.
- **`ClaimCheck`.** Si el modelo afirma algo falso ("ya confirmé su pedido" sin haberlo hecho), se le pide que lo corrija. También si responde sin guardar el plato o la modalidad que el cliente acaba de escribir, o sin quitar o cambiar el plato que pidió quitar o cambiar, lo que los modelos pequeños hacen a menudo (hito 6). Hay una sola corrección por mensaje.
- **Funciones según el rol**, y ninguna recibe identificadores de negocio, cliente, teléfono ni destinatario. Ver [security.md](security.md) (sección 5).
- **Formato de WhatsApp desde el inicio:** `*negrita*` con un asterisco. El simulador lo dibuja igual.

## 7. Canales

La salida es una interfaz con dos implementaciones reales, que son la razón concreta para tener esa abstracción:

| Canal | Cómo entrega |
|---|---|
| `SimulatorChannel` | Publica el mensaje en el flujo SSE del número destino |
| `WhatsAppChannel` | Lo traduce a la API de WhatsApp Cloud y lo envía con el token del canal |

**Cada destinatario, por su canal** (hito 9; decisión del fundador, 2026-12-25). Un negocio puede tener un canal de WhatsApp y otro del simulador. Cada mensaje sale por el canal donde su destinatario le escribió por última vez a ese negocio; si nunca le escribió, por el del mensaje que se contesta. Así, en la prueba de WhatsApp, el fundador hace el pedido desde su WhatsApp, y la caja y el domiciliario lo atienden desde la página después de escribir una vez. Con un solo canal, como en el piloto, todo sale por ese canal. La búsqueda pasa por el filtro del negocio: un número que les escribe a dos negocios recibe lo de cada uno por el canal de ese negocio. Un mensaje que su canal no logra entregar queda `FAILED`, para revisarlo.

**Reintento de los envíos a WhatsApp** (decisión del fundador, 2026-12-26). En las dos pruebas del fundador se perdió un resumen porque la conexión falló justo al enviarlo. Por eso, un envío que falla en el camino (la conexión se corta o no contesta, o Meta responde 429 o 5xx) se repite hasta 5 veces, con esperas que se doblan: 2, 4, 8, 16 y 32 segundos, cerca de un minuto en total (`WhatsApp:SendRetries` y `WhatsApp:FirstRetryDelay`). Mientras tanto solo espera esa conversación, porque cada una se atiende en orden y por separado; las demás siguen. Un mensaje que Meta rechaza por su contenido (cualquier otro 4xx) no se repite. Si Meta lo rechaza, o sigue fallando después del último intento, queda `FAILED`. Riesgo aceptado: si Meta recibió el mensaje y solo se perdió su respuesta, la persona lo lee dos veces; es mejor que no leerlo.

**SSE y no SignalR para el simulador.** El navegador escribe con un `POST` normal y el servidor responde por SSE, que es nativo en el navegador y en .NET. No hace falta el canal de ida y vuelta de SignalR, y en el navegador no se necesita ninguna librería (`EventSource`). SignalR puede tener sentido más adelante en el portal del dueño, para ver pedidos en vivo con grupos por negocio y varios servidores.

### `OutboundMessage`, el contrato central

El mismo objeto lo dibuja el simulador y lo traduce el canal de WhatsApp. Lleva los límites de WhatsApp como reglas del dominio:
- `text`: hasta 4.096 caracteres; con botones o lista, hasta 1.024, el límite del cuerpo de un mensaje interactivo.
- `buttons`: hasta 3, con títulos de hasta 20 caracteres.
- `list`: botón de hasta 20 caracteres y hasta 10 filas, con título de hasta 24 y descripción de hasta 72.
- `attachment`: imagen o documento (la comanda en PDF, en la fase 2; hasta entonces la comanda va como texto).
- `buttons` y `list` no van juntos: un mensaje interactivo de WhatsApp lleva uno u otro.
- `list` y `attachment` no van juntos.
- `orderId`: el pedido del que habla el mensaje, si es uno solo (la comanda, la tarjeta del domiciliario o un aviso al cliente). Se guarda en `messages.order_id` desde el hito 7.

## 8. Contrato de la v0.1

Las reglas generales (respuestas sin envoltorio, Problem Details, JSON) están en [conventions.md](conventions.md) (sección 3).

**La diferencia con la POC:** su `/chat` era síncrono, con la respuesta en el mismo 200. Qinti es **asíncrono**: 202 al recibir el mensaje y las respuestas por SSE. Hay dos razones: WhatsApp funciona así, y una respuesta puede ir a **otro número** (la comanda a la caja). Por eso, si el modelo falla o tarda, no hay 503 ni 504: el mensaje queda en `FAILED` y la persona recibe un texto fijo.

| Endpoint | Para qué | Respuesta |
|---|---|---|
| `POST /api/v1/simulator/messages` | El simulador o la consola escribe como un número | **202** `{ messageId, status }` |
| `GET /api/v1/simulator/stream?channelId&phone` | Lo que Qinti le envía a ese número, en vivo | `text/event-stream` |
| `GET /api/v1/simulator/messages?channelId&phone` | Historial al recargar la página; también lo usan las pruebas | 200 `{ items }` |
| `GET /api/v1/simulator/channels` | Negocios de prueba con sus números y roles, para armar los chats | 200 `{ items }` |
| `GET /health` | Salud; no va en el contrato OpenAPI, como en la academia | 200 `{ status }`, o 503 si algo falla |
| `GET /api/v1/webhooks/whatsapp` | Verificación de Meta | Texto de `hub.challenge`, o 403 |
| `POST /api/v1/webhooks/whatsapp` | Mensajes de Meta | 200 vacío después de guardar, también si el canal no existe; 401 si la firma no es válida |

Los endpoints del simulador **solo existen en `Development`** y **solo aceptan canales `SIMULATOR`**; su página no es de la API (sección 9). Desde el hito 9, también **solo responden en `localhost`**: el túnel del webhook expone la API local, pero no el simulador.

**Mensaje entrante** (texto o botón tocado):

```json
{
  "channelId": "0194a3b2-7c1e-7000-8000-000000000001",
  "from": "+573000000101",
  "externalId": "sim-5f2c9a",
  "type": "BUTTON_REPLY",
  "buttonId": "pay:cash",
  "text": "Efectivo al recibir"
}
```

- `type` puede ser `TEXT`, `BUTTON_REPLY`, `LIST_REPLY` o `IMAGE`. La imagen va en el campo `image`, en base64: un JPEG o un PNG de hasta 5 MB.
- `externalId` lo genera el simulador y cumple el papel del `wamid` de WhatsApp. Si se hace doble clic, el mensaje no se procesa dos veces, y se reutiliza la misma protección contra duplicados del webhook.

**202 Accepted:**

```json
{ "messageId": "0194a3c1-2d4e-7000-8000-00000000a017", "status": "PENDING" }
```

**Lo que llega por SSE**, en este caso la comanda a la caja, como texto desde el hito 7:

```
event: message
id: 0194a3c9-0b1f-7000-8000-00000000b001
data: {"id":"0194a3c9-…","to":"+573000000011","text":"*Pedido #17, domicilio.* Páselo a la cocina.\n1 x Almuerzo del día con pollo guisado\nCobrar en efectivo al entregar: $17.000","buttons":[{"id":"ready:0194a3c5-…","title":"Listo"}],"list":null,"orderId":"0194a3c5-…","createdAt":"2027-01-15T18:05:00Z"}
```

El `id:` de cada evento permite que, si el navegador se reconecta, el servidor reenvíe desde la base lo que faltó.

**Error:**

```json
{
  "type": "https://qinti/errors/resource-not-found",
  "title": "No encontrado",
  "status": 404,
  "detail": "El canal no existe o no es de prueba.",
  "code": "RESOURCE_NOT_FOUND",
  "traceId": "4bf92f3577b34da6a3ce929d0e0e4736"
}
```

La consola usa los mismos endpoints del simulador. En la v0.1, el menú, los miembros y los canales se cargan con el seed (`database/seed/seed_local.sql`). Los endpoints del portal (`/api/v1/tenants/{tenantId}/...`, con JWT y listas paginadas) llegan después.

## 9. El simulador

Es una página web en React con TypeScript, como `demo/chat/actors.html` (decisiones del fundador, 2026-12-25: una página en lugar de la app Expo del 2026-12-24, y en React en lugar de HTML sin dependencias). Vite la sirve solo en el PC, en `http://localhost:5173`, y le pasa a la API todo lo que va a `/api`: la página y los endpoints quedan en la misma dirección, sin CORS. Nunca se compila ni se publica. Las reglas para trabajar en ella están en `apps/simulator/CLAUDE.md`.

Tiene dos vistas, que se eligen con la dirección:
- **Los chats lado a lado** (`?canal=…&cliente=…`): cliente, caja, domiciliario y dueño, como en `actors.html`.
- **Un solo chat en toda la ventana** (`?canal=…&numero=…`): así se abre una ventana por actor y se acomodan en la pantalla. Mientras esa ventana está abierta, su chat sale de la vista lado a lado: cada chat abierto mantiene una conexión, y el navegador admite 6 por dirección.

No tiene vista para celular, porque el fundador la usa en el PC.

La demo es la referencia visual: ya dibuja lo mismo que manda WhatsApp (texto, botones hasta 3, listas hasta 10, el comprobante como imagen y la comanda como documento), y `actors.html` muestra los cuatro celulares. El simulador la toma como modelo y cambia esto:

| La demo hoy | El simulador |
|---|---|
| Reproduce `scenarios.js` | Habla con la API real |
| Botones que se "tocan solos" | Botones y listas que se tocan |
| Sin caja de texto | Caja de texto para escribir |
| Comprobante ficticio fijo | Botón para adjuntar una imagen |
| Un guion por celular | Cada chat es **un número de teléfono** con su rol |

Con WhatsApp (hito 9), el cliente puede ser el WhatsApp del fundador: él le escribe al número de prueba de Meta desde su celular, y la caja, el domiciliario y el dueño responden desde la página (sección 7).

Cuatro cuidados:
1. **La demo queda congelada.** Está publicada en Vercel y sirve para vender. El simulador no comparte código con ella: copia lo que necesita para dibujar (burbujas, botones, listas y tarjetas) con los colores y las medidas de `brand/tokens.css`, que importa. Si compartieran código, un cambio del simulador podría romper la demo de venta.
2. **El simulador nunca se publica.** Vite sirve la página solo en el PC y le pasa `/api` a la API, así que no hace falta CORS; los endpoints existen solo en `Development`. Permiten escribir "como" cualquier número y cualquier rol: en producción, eso sería un hueco. Desde el hito 9, los endpoints solo responden en `localhost`, porque el túnel del webhook expone la API local; Vite ya escucha solo en `localhost`.
3. **SSE con lo que trae el navegador** (`EventSource`), y `fetch` para escribir. React, y ninguna otra librería.
4. **No se pule.** La interfaz debe ser funcional: se parece a la demo, pero sin animaciones ni guion.

Los mensajes a los números del simulador van al navegador, nunca a un WhatsApp real. Los pedidos de prueba se reconocen por su canal y no cuentan en el cierre ni en los planes. Las credenciales, cuando hagan falta, están en [security.md](security.md) (sección 7).

## 10. Fuera de la v0.1

Quedan fuera a propósito porque no los necesita el primer pedido:
- problemas de entrega y "Lo atiendo yo";
- solicitudes de cancelación;
- cierres del día (se calculan con consultas; no son una tabla);
- planes y suscripciones;
- invitaciones, auditoría y el portal web;
- zonas de domicilio (hoy, un valor fijo en `tenants`).

## 11. Ideas que salieron del diseño

- **"Pruebe su asistente" en el portal.** El simulador puede convertirse en una pantalla donde el dueño conversa con su asistente, con su propio menú, antes de conectar WhatsApp. Usaría el JWT del portal y un canal `SIMULATOR` de su negocio, y serviría para incorporar a cada restaurante. Como el simulador ya está en React, sus componentes del chat servirían para esa pantalla.
- **[Empiezo turno].** La ventana de 24 horas de WhatsApp también vale para la caja y el domiciliario: si no han escrito en 24 horas, la comanda necesita una plantilla paga. Un botón para empezar el turno abre la ventana gratis (ya está en la lista de ideas de `PLAN.md`).
