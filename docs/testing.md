# Pruebas

Estado: estrategia para la v0.1 (2026-12-24). La meta es probar poco, pero de forma efectiva: unas 16 pruebas en lugar de las cerca de 90 de la POC de pizza o las más de 550 de la academia.

## 1. Principio

**Solo lo que puede romperse en silencio merece una prueba automatizada** (regla de `academy-platform`). Además:
- una prueba por **riesgo**, no por método;
- tablas de casos con `[Theory]`;
- PostgreSQL real y modelo con guion: nada de EF InMemory, SQLite ni simulaciones de la base;
- los nombres se leen como criterios (`Takes_a_whole_order_and_creates_it_only_once`);
- primero las pruebas del cambio y después el código hasta que pasen, como en la academia.

**Las pruebas miden el código; la evaluación (sección 7) mide el modelo.**

## 2. Unitarias

Sin Docker y en menos de un segundo. Son unas 7:

| Prueba | Qué riesgo cubre |
|---|---|
| Total del pedido | (precio + recargo) × cantidad + domicilio; para recoger, sin domicilio |
| Transiciones de estado | Una sola tabla con las válidas y las inválidas (como la POC: 1 prueba) |
| Búsqueda de platos | "pollo guisado" encuentra uno; "pollo" con dos platos pregunta; un alias funciona; lo que no existe no se encuentra |
| Normalización del teléfono | "300 000 0011" → "+573000000011". **Si falla, la caja se atiende como cliente y nadie se da cuenta** |
| Día de servicio | Un pedido a las 23:30 de Bogotá cae en el día correcto, y el #17 se reinicia cada día |
| Límites de WhatsApp en `OutboundMessage` | 4 botones, un título de 21 caracteres o una lista de 11 filas se rechazan |
| `ClaimCheck` (de la POC) | El modelo dice "ya confirmé" sin haber llamado a la función |
| Firma de Meta | Firma válida, cuerpo alterado, sin encabezado, secreto equivocado y API sin secreto |

## 3. Integración

Testcontainers con la imagen `supabase/postgres` (trae el esquema `auth` y los roles de Supabase que usan las políticas RLS y `tenant_members.user_id`), `WebApplicationFactory` y el `ScriptedChatClient` de la POC, que responde como el modelo según un guion. Son unas 8:

| Prueba | Qué riesgo cubre |
|---|---|
| **Pedido de punta a punta** | La columna vertebral: Sofía pide, la caja recibe la comanda y toca Listo, el domiciliario sale y entrega, y el pedido queda `DELIVERED` con $17.000. Recorre la cola, el negocio, los roles, los botones, los estados y los destinatarios |
| **El modelo no puede inventar** | Pide un plato que no está hoy o con otro precio, o elige la modalidad sin que el cliente la diga, y el código lo rechaza. Una nota o una dirección que el cliente no escribió no se guardan, aunque el plato o el nombre sí. Si deja sin guardar lo que el cliente pidió, o el plato que cambió sigue en el pedido, se le devuelve una vez. El resumen usa el precio de la base (decisión 6) |
| **Aislamiento entre negocios** | El mismo número escribe a dos negocios y cada uno ve solo lo suyo. Es la prueba obligatoria de la academia |
| **Mensaje duplicado** | El mismo `externalId` dos veces produce una sola respuesta |
| **Botones revalidados** | El cliente usa el id del botón "Listo" de la caja y no pasa nada. La caja toca dos veces y el pedido cambia una sola vez |
| **Simulador cerrado en producción y por el túnel** | Con el entorno `Production`, `/api/v1/simulator/*` responde 404; en `Development`, también si llega por el túnel del webhook, con otra dirección como host |
| **Contrato OpenAPI** | El documento generado debe ser igual al guardado en el repositorio. Una sola prueba protege todo el contrato |
| **Enums y `check`** | Cada enum de C# coincide con el `check` de su columna en la base, como en la academia. Si se agrega un valor sin su migración, guardar falla en segundo plano y la persona solo recibe "Perdone, ¿me lo repite?" |
| Webhook | Firma inválida → 401; válida → se guarda, responde 200 y la respuesta sale por WhatsApp con el token del canal; canal desconocido, o con otro WABA → 200 y se ignora |
| Canal de cada destinatario | El cliente pide por WhatsApp; la caja, que escribió una vez desde el simulador, recibe ahí la comanda, y su "Listo" le llega al cliente por WhatsApp. Nada de la caja sale por WhatsApp (`docs/architecture.md`, sección 7) |
| Reintento de envíos a WhatsApp | Un envío que falla en el camino (la conexión se corta, o Meta responde 5xx o 429) se repite hasta que llega; uno que Meta rechaza por su contenido (otro 4xx) no se repite y queda `FAILED` |

## 4. Lo que no se prueba a propósito

- Cada regla de validación por separado: la cubren la prueba del contrato y la de punta a punta.
- El mapeo de EF: lo recorre la prueba de punta a punta.
- El transporte SSE: las pruebas leen el historial con `GET /api/v1/simulator/messages`, y el SSE se revisa a ojo en el simulador.
- Juntar los textos seguidos del cliente: depende del reloj, así que las pruebas no esperan (`Agent:WaitForMoreSeconds` en 0) y se revisa a ojo con el modelo real.
- La arquitectura: la API es un solo proyecto. La interfaz tiene su propia sección (6).
- El inventario manual de pruebas de la academia: su costo hoy no se justifica.

## 5. Para que corran rápido

- **Un solo contenedor** por corrida, como en la POC y la academia.
- **Cada prueba crea su propio negocio** con ids nuevos. No hace falta limpiar entre pruebas, y el aislamiento entre negocios queda cubierto de paso.
- Un ayudante espera a que el mensaje quede `PROCESSED`, con un máximo de 5 segundos. Con el modelo con guion es casi inmediato.
- CI en GitHub Actions, como en la academia:
  - `secrets.yml` busca claves con gitleaks en todo PR y en cada cambio de `main`.
  - `api.yml` compila, revisa el formato y corre las pruebas en todo PR, porque `build-test` es un check obligatorio de `main` y un PR de solo documentación también debe reportarlo. En `main`, corre solo cuando cambian `apps/api/`, `database/` o la configuración de compilación.

## 6. La interfaz

El simulador se revisa a ojo. Es una página en React que solo corre en el PC ([conventions.md](conventions.md), sección 5), así que no tiene trabajo en el CI ni pruebas automatizadas; antes del PR pasa su chequeo de tipos (`corepack pnpm --filter @qinti/simulator typecheck`). Lo que puede romperse en silencio (límites de WhatsApp, roles y destinatarios) se prueba en la API, igual que sus endpoints, que solo existen en `Development`. La página no es de la API: la sirve Vite en el PC y nunca se publica. Las pruebas de un portal, si llega, se deciden con él.

## 7. Evaluación del modelo

Las **20 conversaciones** con Ollama, y con Haiku en enero, **no son pruebas de CI**: son lentas y no siempre dan el mismo resultado. Viven en `apps/api/evals/`, se corren a mano con la consola y dejan un informe con:
- pedidos correctos;
- inventos (deben ser 0);
- mensajes por pedido;
- tiempo por mensaje.

Cómo se corren, cómo se juzga cada conversación y qué cuenta como invento está en `apps/api/evals/README.md`.

## 8. En números

| | POC | Academia | **Qinti v0.1** |
|---|---|---|---|
| Unitarias | ~24 | 56 | **~7**, con tablas de casos |
| Integración | ~64 | 465 | **~8**, más 3 con WhatsApp |
| Tiempo estimado | — | — | Unitarias en menos de 1 s; integración en unos 30 s, casi todo por el arranque del contenedor |
