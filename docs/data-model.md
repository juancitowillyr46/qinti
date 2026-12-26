# Modelo de datos

Estado: diseño para la v0.1 (2026-12-24). Son 19 tablas. Las cinco de "Negocio y acceso" existen desde el hito 2 (migración `InitialTenancy`). Las tres de "Clientes y conversaciones" (`customers`, `conversations` y `messages`) existen desde el hito 3 (migración `Conversations`); `messages.order_id` llegó con la comanda a la caja, en el hito 7 (migración `AgentRoles`), que además dejó opcional `conversations.last_inbound_at`. Las cuatro del menú del día, `tool_calls`, `model_calls` y la columna `conversations.draft` existen desde el hito 4 (migración `TakeOrder`). Las cinco de "Pedidos" y la columna `messages.media` existen desde el hito 5 (migración `ConfirmOrder`). Las demás tablas llegan con sus hitos.

Todo el documento usa un mismo ejemplo ficticio, el de la demo: **Comedor Doña Rosa, viernes 15 de enero de 2027, pedido #17 de Sofía Castro, a domicilio y en efectivo.** Todos los números de teléfono y de cuenta son ficticios.

## 1. Convenciones

- Nombres en `snake_case` (EF Core con `EFCore.NamingConventions`).
- **Columnas comunes**, que no se repiten en cada tabla:
  - `id uuid` (v7, generado en la API);
  - `tenant_id uuid` → `tenants.id`, en todas salvo `tenants`, **incluidas las tablas hijas**, porque lo necesitan el filtro de EF (B4) y las políticas RLS (B5);
  - `created_at timestamptz`, y `updated_at` en las que cambian. Las pone la API al guardar, con su reloj, como en la academia; el `now()` de la base queda para el seed.
- **Llaves foráneas con el negocio**, como en la academia: toda relación entre tablas de un negocio incluye `tenant_id`, por ejemplo `orders (tenant_id, customer_id)` → `customers (tenant_id, id)`. Cada tabla tiene la clave única `(tenant_id, id)` que lo permite. Así la base impide que un pedido apunte al cliente de otro negocio, aunque el código falle.
- Fechas en `timestamptz` (UTC). El **día de servicio** (`service_date`) se calcula en la zona horaria del negocio (`America/Bogota`).
- Listas cerradas como `text` + `check`, en UPPER_SNAKE. El `check` se genera desde el enum de C#, y una prueba compara cada enum con su `check` en la base ([testing.md](testing.md), sección 3), como en la academia.
- **Dinero en pesos enteros** (`integer`), como en la POC de pizza. La academia usa `numeric(12,2)`, pero en Colombia no se cobran centavos y la academia terminó rechazándolos.
- Teléfonos en formato E.164, siempre ficticios en los datos de prueba.
- **RLS activado desde la primera migración** en todas las tablas. `anon` no tiene políticas, así que la API de datos de Supabase no ve nada; `app_agent` tiene las suyas, por `app.tenant_id`. Ver [security.md](security.md) (sección 4).
- **Las migraciones las lleva solo EF Core.** Las funciones, las políticas y los roles se escriben en `database/` y viajan dentro de las migraciones, como en la academia. No se mezclan con `supabase migration`.

## 2. Relaciones

```
tenants ─┬─ tenant_members ── member_roles
         ├─ channels ── conversations ─┬─ messages
         ├─ payment_methods            ├─ tool_calls / model_calls
         ├─ dishes                     └─ orders ─┬─ order_items ── menu_offer_options
         ├─ daily_menus ── menu_offers ── menu_offer_options ─┘   ├─ order_status_history
         ├─ customers ─────────────────────── orders              └─ payment_receipts
         └─ order_counters
```

`channels` cumple en WhatsApp el papel que la ruta cumple en la academia: el número que recibe el mensaje dice de qué negocio es. El simulador es un canal más.

## 3. Diccionario de datos

### Negocio y acceso

**`tenants`**: el negocio

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `name` | text, obligatorio | Nombre comercial | Comedor Doña Rosa |
| `status` | ACTIVE, SUSPENDED | Suspendido: el agente solo responde un mensaje fijo (por ahora sus mensajes se descartan; lista de ideas de `PLAN.md`) | ACTIVE |
| `timezone` | text (IANA) | Define el día de servicio | America/Bogota |
| `greeting_text` | text | Saludo fijo (decisión 13) | Gracias por comunicarse con Comedor Doña Rosa. Cuéntenos por favor en qué podemos servirle. |
| `delivery_fee` | integer ≥ 0 | Domicilio fijo (v0.1) | 3000 |

**`tenant_members`**: números autorizados (único por negocio y número)

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `phone` | text E.164 | Número de WhatsApp | +573000000012 |
| `display_name` | text | Cómo lo nombra el agente | Pedro |
| `status` | ACTIVE, DISABLED | Deshabilitado: se le atiende como cliente | ACTIVE |
| `user_id` | uuid opcional → `auth.users` | Cuenta de Supabase para el portal | Rosa: su cuenta; Pedro: vacío |

**`member_roles`**: sin `id`; la clave es `member_id` + `role`

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `member_id` | uuid → `tenant_members` | | Rosa |
| `role` | OWNER, ADMIN, CASHIER, COURIER | Un número puede tener varios (decisión 4) | Rosa: OWNER y ADMIN; Luisa: CASHIER; Pedro: COURIER |

**`channels`**: el número que recibe los mensajes

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `kind` | WHATSAPP, SIMULATOR | | WHATSAPP |
| `external_id` | text, **único en todo el sistema** | `phone_number_id` de Meta; en un canal SIMULATOR, el `id` del propio canal (lo exige un `check`). **De aquí sale el negocio**, con `resolve_channel(kind, external_id, waba_id)` | 100000000000001 |
| `waba_id` | text opcional | Cuenta de WhatsApp Business. Segunda comprobación: `resolve_channel` la compara con la de la notificación firmada de Meta. Vacío en un canal SIMULATOR | 200000000000001 |
| `display_phone` | text | Número visible del negocio | +573000000001 |
| `status` | ACTIVE, DISABLED | | ACTIVE |
| `access_token_ref` | text | **Nombre** del secreto que guarda el token, nunca el token | whatsapp-token-dona-rosa |

**`payment_methods`**: único por negocio y tipo

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `kind` | NEQUI, BANCOLOMBIA, CASH | | NEQUI |
| `account_number` | text, obligatorio salvo en CASH | Para las instrucciones de pago | 300 000 0000 |
| `account_type` | SAVINGS, CHECKING; obligatorio en BANCOLOMBIA | Solo para bancos | Bancolombia: SAVINGS |
| `holder_name` | text, obligatorio salvo en CASH | | Comedor Doña Rosa |
| `is_enabled`, `sort_order` | boolean, integer | Qué botones salen y en qué orden | true, 1 |

### Menú del día

**`dishes`**: catálogo del negocio, que se reutiliza cada día

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `name` | text, único por negocio | | Pollo guisado |
| `category` | SOUP, MAIN, SIDE, DRINK, DESSERT | | MAIN |
| `aliases` | text[] | Otras formas de nombrarlo, para reconocerlo con código | {pollo, guiso de pollo} |
| `is_active` | boolean | | true |

Los sinónimos generales ("corrientazo", "bandeja") van en el código del agente, como `Spanish.cs` en la POC.

**`daily_menus`**: único por negocio y día

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `service_date` | date | Día en la zona horaria del negocio | 2027-01-15 |
| `status` | DRAFT, PUBLISHED, CLOSED | Solo se vende lo publicado (el dueño lo aprueba; escenario 5) | PUBLISHED |
| `orders_until` | timestamptz | Hora de cierre del almuerzo (decisión 15a) | 2027-01-15 14:30 -05 |
| `source_image_path` | text opcional | Foto del menú en Storage privado | menus/…/2027-01-15.jpg |

**`menu_offers`**: lo que se vende ese día

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `daily_menu_id` | uuid → `daily_menus` | | Menú del 15 de enero |
| `name` | text | | Almuerzo del día; Churrasco |
| `description` | text | Lo que incluye, para el agente y la comanda | Sopa de ajiaco, arroz, ensalada y jugo |
| `price` | integer ≥ 0 | Precio base | 14000; 28000 |
| `choice_label` | text opcional | Nombre de la elección cuando hay varias opciones | Seco; vacío en el churrasco |
| `sort_order` | integer | | 1 |

**`menu_offer_options`**: toda oferta tiene al menos una opción; un plato a la carta tiene una sola

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `offer_id` | uuid → `menu_offers` | | Almuerzo del día |
| `dish_id` | uuid → `dishes` | | Pescado frito |
| `extra_price` | integer ≥ 0, 0 por omisión | Recargo sobre el precio base | 0 (si costara $2.000 más: 2000) |
| `quota` | integer opcional | Cupo para WhatsApp (decisión 15b); vacío = sin cupo | 8 |
| `sold_count` | integer ≥ 0 | Vendidos por WhatsApp. El código lo suma al confirmar, sin pasar el cupo | 6 |
| `sold_out_at` | timestamptz opcional | "Se acabó" (decisiones 15c y 15d) | vacío |

Con este modelo, "almuerzo de $14.000 con seco a elegir" es una oferta con opciones; "el pescado vale $2.000 más" es `extra_price`; "pescado solo 8" es `quota`, y "se acabó" es `sold_out_at`.

### Clientes y conversaciones

**`customers`**: único por negocio y número

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `phone` | text E.164 | | +573000000101 |
| `name` | text opcional | Último nombre que dio | Sofía Castro |
| `last_address` | text opcional | Última dirección | Cra 12 #25-14, apto 502 |
| `data_consent_at` | timestamptz opcional | Cuándo aceptó el aviso de datos (Ley 1581) | 2027-01-15 12:58 |

Los clientes no son miembros: van aparte y por negocio, porque cada restaurante es responsable de los datos de sus clientes.

**`conversations`**: una activa por negocio, canal y número

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `channel_id` | uuid → `channels` | | WhatsApp de Doña Rosa |
| `phone` | text E.164 | Quién escribe, sea cliente o miembro | +573000000101 |
| `customer_id` | uuid opcional | Solo si es cliente | Sofía |
| `status` | ACTIVE, EXPIRED, CLOSED | | ACTIVE |
| `draft` | jsonb opcional | Pedido en curso antes de confirmar (lección de la POC): platos, modalidad, nombre, dirección y el último resumen mostrado | {"items":[{"optionId":"…","quantity":1}],"modality":"DELIVERY","name":"Sofía Castro"} |
| `last_inbound_at` | timestamptz opcional | Último mensaje de esa persona; abre la ventana de 24 h. Vacío en un chat que abre Qinti, como el de la caja con su primera comanda | 2027-01-15 13:04 |
| `last_activity_at` | timestamptz | Para el recordatorio y el vencimiento (decisión 17) | 2027-01-15 13:05 |

La ventana de 24 horas **también vale para la caja y el domiciliario**: si no han escrito en 24 horas, la comanda necesita una plantilla paga.

**`messages`**: entrada y salida

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `conversation_id` | uuid | | Conversación de Sofía |
| `direction` | IN, OUT | | IN |
| `kind` | TEXT, BUTTON_REPLY, LIST_REPLY, IMAGE, DOCUMENT, INTERACTIVE, UNSUPPORTED | | BUTTON_REPLY |
| `body` | text opcional | Texto visible | Efectivo al recibir |
| `payload` | jsonb opcional | Id del botón, botones enviados, id de la imagen | {"buttonId":"pay:cash"} |
| `media` | bytea opcional | La imagen que mandó la persona, solo hasta responder el mensaje: un comprobante pasa a `payment_receipts` y lo demás se borra | (vacía después de responder) |
| `external_id` | text, único por negocio | `wamid` de Meta o id del simulador; descarta duplicados. Es único por negocio y no en todo el sistema: con RLS, un choque con el id de otro negocio no se podría resolver y además lo delataría | wamid.HBgM… |
| `order_id` | uuid opcional | Pedido al que se refiere un mensaje de salida: la comanda, la tarjeta del domiciliario o un aviso al cliente | #17 |
| `status` | Entrada: PENDING, PROCESSED, FAILED, IGNORED. Salida: SENT, DELIVERED, READ, FAILED | Bandeja de entrada y estado del envío | PROCESSED |
| `attempts` | integer | Reintentos del procesamiento | 1 |

**`tool_calls`**: además de `conversation_id`

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `message_id` | uuid → `messages` | Mensaje que la causó | "un almuerzo a domicilio" |
| `tool_name` | text | | set_item |
| `arguments` | jsonb | Lo que pidió el modelo | {"offer":"Almuerzo del día","option":"pollo guisado","quantity":1} |
| `result` | jsonb | Lo que respondió el código: el texto que lee el modelo | "Guardado: 1 x Almuerzo del día con pollo guisado. Falta: nombre, dirección." |
| `is_error`, `duration_ms` | boolean, integer | | false, 12 |

**`model_calls`**: el contador de uso desde el primer día

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `message_id` | uuid | | |
| `model` | text | | qwen3.5:4b (hoy); claude-haiku-5-5 (enero) |
| `input_tokens`, `output_tokens` | integer | Costo por negocio, base para los planes | 1840, 96 |
| `duration_ms` | integer | | 34000 (Ollama en CPU) |

### Pedidos

**`orders`**: número único por negocio y día

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `number` | integer > 0 | Número del día que ven el cliente y la caja | 17 |
| `service_date` | date | | 2027-01-15 |
| `customer_id`, `conversation_id` | uuid | Quién lo pidió y dónde nació | Sofía |
| `modality` | DELIVERY, PICKUP | | DELIVERY |
| `customer_name` | text | Copia del nombre que dio en este pedido | Sofía Castro |
| `address` | text, obligatoria si es DELIVERY | | Cra 12 #25-14, apto 502 |
| `status` | PENDING_PAYMENT, IN_PREPARATION, READY, OUT_FOR_DELIVERY, DELIVERED, CANCELLED, EXPIRED | Ver la sección 4 | DELIVERED |
| `payment_method` | NEQUI, BANCOLOMBIA, CASH | | CASH |
| `subtotal`, `delivery_fee`, `total` | integer; total = subtotal + domicilio | Los calcula el código | 14000, 3000, 17000 |
| `paid_at` | timestamptz opcional | Comprobante recibido o efectivo cobrado | 2027-01-15 13:27 |
| `courier_member_id` | uuid opcional → `tenant_members` | | Pedro |
| `confirmed_at`, `delivered_at` | timestamptz | Atajos para reportes; el detalle está en el historial | 13:05, 13:27 |

**`order_items`**: copia al momento del pedido

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `order_id` | uuid | | #17 |
| `option_id` | uuid → `menu_offer_options` | | Pollo guisado del almuerzo |
| `offer_name`, `option_name` | text | Copias: cambiar el menú no altera los pedidos viejos | Almuerzo del día, Pollo guisado |
| `unit_price`, `extra_price` | integer | Copias de los precios | 14000, 0 |
| `quantity` | integer > 0 | | 1 |
| `notes` | text opcional | | sin ensalada |
| `line_total` | integer calculado | (precio + recargo) × cantidad | 14000 |

**`order_status_history`**

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `order_id` | uuid | | #17 |
| `status` | los mismos de `orders` | | READY |
| `changed_at` | timestamptz | | 2027-01-15 13:14 |
| `source` | AGENT, MEMBER, SYSTEM | Quién lo cambió | MEMBER |
| `member_id`, `message_id` | uuid opcionales | La persona y el botón que lo causaron | Luisa, botón [Listo] |

**`order_counters`**: sin `id`; la clave es negocio + día

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `service_date` | date | | 2027-01-15 |
| `last_number` | integer | Se suma en la misma transacción que crea el pedido | 17 |

**`payment_receipts`**

| Campo | Tipo y regla | Descripción | Ejemplo |
|---|---|---|---|
| `order_id`, `message_id` | uuid; uno por pedido | El pedido y el mensaje con la imagen | #18, pagado con Nequi |
| `content` | bytea | La imagen, en la base y bajo la RLS de su negocio, no en Supabase Storage: su API pediría `service_role`, que el agente no usa (decisión del fundador, 2026-12-25) | (los bytes del JPEG) |
| `mime_type`, `size_bytes` | text, integer calculado | Solo image/jpeg o image/png, de hasta 5 MB; el tamaño lo calcula la base | image/jpeg, 182340 |

## 4. Estados del pedido

```
PENDING_PAYMENT ─▶ IN_PREPARATION ─▶ READY ─▶ OUT_FOR_DELIVERY ─▶ DELIVERED
      │                 │              └──────(recoger)───────────▶ DELIVERED
      ▼                 ▼
   EXPIRED          CANCELLED
```

- Con efectivo, el pedido pasa directo a `IN_PREPARATION`. Con transferencia, pasa al llegar el comprobante (decisión 13).
- `EXPIRED` son los pedidos sin terminar de la decisión 17, útiles para el cierre.
- `READY` es el "Listo" de la caja (decisión 18).
- El diagrama muestra el camino principal. La tabla exacta de transiciones vive en el código y tiene su prueba (ver [testing.md](testing.md)).

## 5. Fuera de la v0.1

Quedan fuera del modelo a propósito: problemas de entrega y "Lo atiendo yo", solicitudes de cancelación, cierres del día (se calculan con consultas), planes y suscripciones, invitaciones, auditoría y zonas de domicilio (hoy, el valor fijo `tenants.delivery_fee`).
