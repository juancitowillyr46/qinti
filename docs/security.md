# Seguridad

Estado: diseño para la v0.1 (2026-12-24). Desde el hito 2 existen en el código `resolve_channel`, el filtro `Tenant` con sus interceptores (B4) y RLS con el rol `app_agent` (B5). Desde el hito 3, la entrada del simulador, el trabajador que responde en segundo plano y dos funciones más que leen antes de saber el negocio (sección 2). Desde el hito 4, los pasos 10 a 15 con el cliente: sus tres funciones (`set_item`, `set_modality` y `set_customer`), el tope de llamadas al modelo y `ClaimCheck`. Desde el hito 5, los pedidos y los comprobantes con sus políticas, la consulta del cliente limitada a sus pedidos (sección 5) y la validación de las imágenes (sección 6). Desde el hito 7, la caja, el domiciliario y el dueño: sus mensajes no pasan por el modelo, cada botón se valida de nuevo (rol, negocio y estado) y el código decide a quién va cada mensaje (sección 5). Desde el hito 9, el webhook de WhatsApp (pasos 0 a 6: la verificación, la firma sobre el cuerpo crudo y el canal por su `phone_number_id` y su WABA), el envío con el token que nombra el canal, la descarga de las imágenes desde Meta y el simulador solo en `localhost` (sección 7). El detalle multi-tenant del portal web (invitaciones, validación del JWT con JWKS, auditoría) se define cuando llegue el portal. Aquí está lo que el agente necesita desde el primer día.

## 1. Dos puertas de entrada

En la academia, quien usa el sistema inicia sesión y el negocio sale de la ruta. En Qinti casi nadie inicia sesión: el cliente, la caja y el domiciliario se identifican por su número de WhatsApp, y el negocio, por el número que recibe el mensaje.

| | Portal web (dueño), más adelante | Webhook de WhatsApp (agente) |
|---|---|---|
| Quién llama | Una persona con sesión | Los servidores de Meta |
| Cómo prueba quién es | JWT de Supabase, firmado con las llaves de Supabase (JWKS) | Firma HMAC-SHA256 en el encabezado `X-Hub-Signature-256`, calculada con el App Secret que solo conocen Meta y Qinti |
| Qué garantiza | El usuario es quien dice y el token no fue alterado | El mensaje viene de Meta y no fue alterado |
| De dónde sale el negocio | De la ruta `/api/v1/tenants/{tenantId}` | Del `phone_number_id` del mensaje firmado |
| De dónde sale la persona | `sub` del JWT → miembro | `from` del mensaje firmado → miembro con rol, o cliente. WhatsApp ya verificó ese número |

La firma es al webhook lo que el JWT es al portal: ninguno de los dos se acepta sin verificarlo primero. El webhook no lleva JWT, porque Meta no puede enviar un token de Supabase.

- **Configuración inicial:** Meta llama una sola vez con un GET que trae `hub.verify_token`. Si coincide con el secreto, se devuelve `hub.challenge` y el webhook queda registrado.
- **Respuestas a Meta:** se envían con el token de acceso de Meta (`Authorization: Bearer ...`), que vive en los secretos.
- **El agente no es un endpoint:** corre en segundo plano después del webhook, entra a la base con su propio rol (`app_agent`) y RLS lo limita al negocio del mensaje.
- **Simulador y consola:** solo existen en desarrollo (sección 7).

## 2. Las 5 barreras

Son las mismas cinco de `academy-platform`, con dos puertas de entrada:

| Barrera | Portal web (dueño), como en la academia | Webhook de WhatsApp |
|---|---|---|
| **B1** De dónde sale el negocio | Solo de la ruta `/api/v1/tenants/{tenantId}` | Solo del `phone_number_id` de un mensaje firmado, buscado en `channels`. Nunca del texto ni del modelo |
| **B2** No revelar | Un recurso de otro negocio responde 404 | Un número no autorizado se atiende como cliente; para él no existen las funciones de caja ni de administrador |
| **B3** Quién es | JWT de Supabase + miembro activo | Firma de Meta + canal + número de quien escribe → rol en ese negocio |
| **B4** EF Core | Filtro `Tenant` + interceptor que asigna el negocio | Igual; el contexto se llena por mensaje, no por petición |
| **B5** RLS | Rol `app_api` con políticas de miembro (JWT) | **Rol aparte `app_agent`**, también sin `bypassrls`, con políticas por `app.tenant_id`. Así un error en una puerta no abre la otra |

`resolve_channel` cumple el papel que cumple `resolve_tenant_access` en la academia: es lo único que lee un mensaje que entra antes de saber su negocio, y solo devuelve el negocio, el canal y su estado.

Fuera de los mensajes hay dos lecturas más antes de saber el negocio (desde el hito 3). También son `security definer` y devuelven solo ids:
- `list_pending_conversations`: el trabajador la usa al arrancar para recuperar las conversaciones que quedaron con mensajes pendientes;
- `list_simulator_channels`: da al simulador sus canales de prueba, solo los `SIMULATOR` activos de negocios activos.

Después de cada una, el negocio se abre como siempre y RLS limita todo lo que se lee.

## 3. Un mensaje por dentro

```
    Meta           API webhook      Base de datos        Agente            Modelo
      │                 │                 │                 │                 │
      │ 1 POST + firma  │                 │                 │                 │
      │────────────────▶│                 │                 │                 │
      │                 │ 2 ¿firma ok?    │                 │                 │
      │                 │ 3 busca canal   │                 │                 │
      │                 │────────────────▶│                 │                 │
      │                 │ 4 negocio ok    │                 │                 │
      │                 │◀────────────────│                 │                 │
      │                 │ 5 guarda        │                 │                 │
      │                 │────────────────▶│                 │                 │
      │ 6 200 OK        │                 │                 │                 │
      │◀────────────────│                 │                 │                 │
      │                 │ 7 encola el mensaje               │                 │
      │                 │─────────────────┼────────────────▶│                 │
      │                 │                 │                 │ 8 negocio + rol │
      │                 │                 │ 9 lee datos     │                 │
      │                 │                 │◀────────────────│                 │
      │                 │                 │                 │ 10 historial    │
      │                 │                 │                 │────────────────▶│
      │                 │                 │                 │ 11 set_item     │
      │                 │                 │                 │◀────────────────│
      │                 │                 │ 12 guarda       │                 │
      │                 │                 │◀────────────────│                 │
      │                 │                 │                 │ 13 resultado    │
      │                 │                 │                 │────────────────▶│
      │                 │                 │                 │ 14 texto        │
      │                 │                 │                 │◀────────────────│
      │                 │                 │                 │ 15 lo revisa    │
      │ 16 envía la respuesta con el token del canal        │                 │
      │◀────────────────┼─────────────────┼─────────────────│                 │
      │                 │                 │ 17 PROCESSED    │                 │
      │                 │                 │◀────────────────│                 │
```

| Paso | Qué pasa | Control de seguridad |
|---|---|---|
| 0 (una vez) | Meta verifica el webhook con un GET | Compara `hub.verify_token` con el secreto y devuelve `hub.challenge` |
| 1 | Meta envía el mensaje | Solo HTTPS (lo pone el túnel y, en producción, el servidor) y un cuerpo de hasta 3 MB, el máximo de Meta |
| 2 | Calcula el HMAC-SHA256 del **cuerpo crudo** con el App Secret y lo compara con `X-Hub-Signature-256` | Comparación en tiempo constante. Si falla: 401, sin leer el JSON |
| 3–4 | Busca el `phone_number_id` (y el WABA) en `channels` con la función `resolve_channel` | **El negocio sale solo de ahí.** Canal desconocido, o con otro WABA: se descarta con 200 y se registra. Negocio suspendido: por ahora se descarta igual, porque en la v0.1 no hay cómo suspender un negocio; el mensaje fijo está en la lista de ideas de `PLAN.md` |
| 5 | Guarda el mensaje como `PENDING` | `external_id` único: el reintento de Meta no duplica nada |
| 6 | Responde 200 | Se responde **después de guardar**: si la app se reinicia, el mensaje no se pierde |
| 7–8 | El agente abre un contexto **por mensaje**: el negocio del canal y el rol del número que escribe | Un mismo POST puede traer mensajes de varios negocios. Con ese contexto funcionan B4 y B5 |
| 9, 12 | Lee y guarda datos | Filtro `Tenant` de EF y RLS con `app.tenant_id`: solo ve los datos de Doña Rosa |
| 10–14 | El modelo recibe el historial, el menú y **las funciones de ese rol** | Las funciones no aceptan negocio, cliente ni teléfono: los pone el servidor |
| 15 | Revisa lo que dice el modelo (`ClaimCheck` de la POC) | Precios, totales y promesas los controla el código |
| 16 | Envía la respuesta | **El destinatario lo decide el código, nunca el modelo.** El token sale del secreto que nombra `access_token_ref` |
| 17 | Marca `PROCESSED` | Si falla, reintenta con un límite y queda en `FAILED` para revisarlo |

## 4. Supabase

- **API de datos.** Supabase publica las tablas del esquema `public` por HTTP con la clave pública `anon`: si una tabla no tiene RLS, cualquiera con esa clave puede leerla. Qinti no usa esa API (todo pasa por la API .NET), así que desde la primera migración todas las tablas tienen RLS activado y sin políticas, y `anon` no ve nada.
- **Dos roles, ninguno con `bypassrls`.** `app_agent`, para el agente, con políticas por `app.tenant_id`; y `app_api`, para el portal, con políticas de miembro a partir del JWT. Las migraciones corren con `postgres`.
- **Pool de conexiones.** Al abrir cada conexión se ponen en la sesión de PostgreSQL el negocio (y, en el portal, el usuario), y se borran al cerrarla, como hace `RlsSessionInterceptor` en la academia.

## 5. Reglas del agente

El modelo se trata como un componente no confiable:
- **Ninguna función del modelo recibe identificadores:** ni negocio, ni cliente, ni teléfono, ni destinatario. Es el equivalente a "ningún DTO trae `tenantId`" de la academia.
- **Funciones según el rol.** El cliente solo tiene funciones sobre su pedido. Consultar ventas existe solo para ADMIN. Si alguien escribe "muéstrame todos los pedidos", no hay función que lo haga.
- **El cliente solo consulta sus pedidos.** "¿Cómo va el #18?" busca únicamente entre los pedidos de esa conversación.
- **Los botones se vuelven a validar:** rol, negocio y estado. Si alguien toca dos veces un botón [Listo] viejo, el pedido no cambia dos veces.

## 6. Además

- **Límite por número** (mensajes por minuto) y **largo máximo del texto**, porque cada llamada al modelo cuesta.
- **Imágenes:** se descargan solo de Meta y se validan el tipo (JPEG o PNG, por su contenido y no por lo que diga el mensaje) y el tamaño (hasta 5 MB). El comprobante se guarda en `payment_receipts`, en la base y bajo la RLS de su negocio, y no en Supabase Storage, porque su API pediría `service_role` (decisión del fundador, 2026-12-25). Cualquier otra imagen se borra al responder el mensaje.
- **Secretos** (App Secret, token de verificación, tokens de acceso): en User Secrets durante el desarrollo y en variables de entorno o en un almacén de secretos en producción; nunca en el repositorio. `.env.example` solo los nombra.
- **Registros (logs):** teléfonos enmascarados y sin el texto de los clientes en producción (Ley 1581).

## 7. El simulador

El simulador **suplanta números a propósito**: quien lo usa elige "ser" Sofía, la caja o el domiciliario. Por eso la barrera principal no es solo quién entra, sino **qué puede tocar**:
- solo opera sobre canales `SIMULATOR` activos de negocios activos, nunca sobre el WhatsApp real de un negocio: un canal real responde 404, igual que uno que no existe;
- los mensajes a sus números van al navegador, nunca a un WhatsApp real;
- los pedidos de prueba se reconocen por su canal y no cuentan en el cierre ni en los planes;
- sus endpoints existen solo en `Development`, con una prueba que verifica que en producción responden 404;
- la página no se compila ni se publica: la sirve Vite en el PC y le pasa `/api` a la API, así que no hace falta CORS;
- desde el hito 9 (WhatsApp), los endpoints solo responden en `localhost`, y Vite ya escucha solo en `localhost`: el túnel del webhook expone la API local a internet, pero no el simulador. Una prueba lo verifica con otra dirección como host, y con ngrok se comprobó a mano (2026-12-25): por el túnel responde 404, y un `Host: localhost` falso no pasa de ngrok (421). Por el túnel sí responden `/health` y, en `Development`, Scalar, que no muestran nada que no esté en el repositorio.

**Credenciales por etapa:**

| Etapa | Credencial |
|---|---|
| **Ahora:** el fundador, en su PC o en su celular dentro de su red local | Ninguna. Sirve en una red de confianza, no en una red pública |
| **Mostrarlo por internet** (por ejemplo, a un restaurante amigo) | Rápido: Cloudflare Access delante del túnel (gratis hasta 50 usuarios, por verificar), dejando fuera la ruta del webhook. Bien hecho: inicio de sesión con Supabase (JWT corto) |
| **Portal del dueño** | JWT de Supabase con las 5 barreras |
| **Pruebas automáticas** | Ninguna: corren dentro del proceso, como `ApiFixture` en la POC |

Descartado: **un JWT sin vencimiento**, porque no se puede revocar; si se filtra, sirve para siempre. Lo que se busca con él (que la sesión no se corte) ya lo da Supabase: el token dura una hora y se renueva solo con un token de refresco que sí se puede revocar. Una API key sirve solo entre máquinas (scripts, CI).

**SSE no envía encabezados.** El `EventSource` del navegador no permite agregar `Authorization`. Si el simulador lleva credencial, el flujo se lee con `fetch` (unas 30 líneas, con la reconexión escrita a mano), que no deja tokens en las URLs ni en los registros del servidor.
