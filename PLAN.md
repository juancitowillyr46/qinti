# Qinti: plan de trabajo

Última actualización: 2026-12-26. Marca cada tarea al terminarla. Si algo no está aquí para la fase actual, no se construye todavía.

## Orden de trabajo (respuesta corta)
1. Logo mínimo (1 hora)
2. Maqueta del chat y su guion
3. Publicar la demo e Instagram, sin video
4. Mensajes a negocios
5. Cadena mínima del agente
6. Landing: opcional, al final

La landing no va primero: sin visitas no sirve, y Instagram con el enlace de la demo cumple su función mientras no haya clientes.

## Fase 0: preparar (23 al 25 de dic)
El detalle de cada entregable de logo, maqueta, guion, Instagram y mensajes en frío está en `docs/BRIEF_DEMO.md`. Léelo antes de empezar.

Aprovechar el uso 2x de Claude y el restablecimiento gratis (vence el 25 dic a las 2:59 a.m. hora de Lima).

- [ ] Verificar el nombre: usuario `qinti` en Instagram, búsqueda en Google junto con "WhatsApp" y "chatbot", y que 3 personas lo entiendan. Si el usuario está tomado: `qinti.app`, `qintichat`, etc.
- [x] Crear el repositorio privado `qinti` en GitHub y subir este contenido (ya trae `.gitignore` y `.env.example`). Revisar que no haya claves ni números reales antes del primer commit. Desde el 2026-12-24 es público (decisión del fundador).
- [x] **Logo mínimo** (`brand/`): palabra "Qinti" más un colibrí sencillo en SVG, diseño propio, dos colores, versión cuadrada (perfil) y horizontal. No copiar logos existentes.
- [x] **Maqueta del chat** (`demo/chat/index.html`): HTML autocontenido con estilo de chat, sin logo ni marca de WhatsApp, negocio ficticio (un restaurante con almuerzo del día). Los mensajes aparecen uno por uno con "escribiendo…", botón de reiniciar y control de velocidad.
- [x] **Guion de la demo** (`demo/chat/scenarios.js`): escrito, con catorce escenarios en usted (`delivery-order`, `pickup-order`, `out-of-menu`, `human-handoff`, `owner-uploads-menu`, `order-alert-and-close`, `today-menu`, `orders-so-far`, `courier-delivery`, `assign-courier`, `dish-sold-out`, `customer-cancels`, `unfinished-order`, `cashier-tickets`). Pendiente: que el fundador lo pruebe en la maqueta y ajuste el texto.
- [x] **Mensajes en frío** (`outreach/cold-messages.md`): 3 versiones en usted, con el enlace de la demo. Aprobados por el fundador el 2026-12-24.
- [x] **Hoja de observación** (`outreach/observation-sheet.csv`): plantilla creada. Columnas previstas: nombre, tipo (restaurante, panadería, otro), enlace de Instagram o WhatsApp visible, ¿tiene domicilio?, ¿domiciliario propio?, ¿apps (Rappi, otras)?, ¿cómo recibe pedidos?, ¿menú en imagen o catálogo?, ¿el menú cambia a diario?, ¿qué sistema usa para cobrar o facturar?, ¿quién lleva las cuentas?, hora pico, quién contesta, problemas que se ven, clasificación A/B/C/D, estado del contacto.

Clasificación: A = domiciliario propio y también apps; B = domiciliario propio sin apps; C = solo domiciliarios de apps; D = sin domicilio. Prioridad: A y B primero.

## Fase 1: salir a mostrarlo (26 dic al 3 ene)
- [ ] Publicar la maqueta en Vercel (decisión 10 de `CLAUDE.md`) y presentarla desde el celular con el recorrido de 3 casos de la pantalla de escenarios. Ya está publicada en `https://qinti-blond.vercel.app`; falta presentarla. No se hace video (decisión del fundador, 2026-12-24): todo se muestra con ese enlace, también en los mensajes en frío y en Instagram, y si hace falta, el flujo de punta a punta se muestra en una laptop.
- [ ] Perfil de Instagram: nombre, frase ("Qinti toma sus pedidos por WhatsApp mientras usted atiende su negocio"), enlaces a la demo y a `wa.me` (un WhatsApp Business con mensaje ya escrito), 2 o 3 publicaciones sobre el problema.
- [ ] Recorrer la zona y completar la hoja con 15 negocios. La hoja llena se guarda en `local/`, que git ignora: el repositorio es público y la hoja lleva datos de negocios reales.
- [ ] Enviar los primeros 10 mensajes (3 por día) con el enlace de la demo.
- [ ] Empezar la **cadena mínima** en `apps/api/`, en los 9 hitos de la sección siguiente (diseño en `docs/`). Sin panel, sin PIN. Capa de modelo intercambiable. Probar con Ollama.

Herramientas gratuitas sugeridas: número de prueba de la consola de desarrolladores de Meta (verificar límites) y un túnel gratuito para exponer el webhook local (verificar límites).

## Cadena mínima (v0.1)

Nueve hitos, en este orden (decisión del fundador, 2026-12-24). El 2026-12-25 el fundador cambió el final: en el hito 7 la comanda va como texto y su PDF pasa a la fase 2. Ese mismo día dejó el piloto para después de las pruebas: el simulador web pasa a ser una página como `demo/chat/actors.html`, en lugar de una app Expo, y va primero (hito 8; durante el hito pidió hacerla con React); después viene WhatsApp (hito 9), donde él le escribe desde su WhatsApp, como cliente, al número de prueba de Meta, y los demás actores responden desde la página. Claude los avanza sin pedir aprobación: cada hito empieza en una conversación nueva ("Sigue con el hito N de PLAN.md"), va en su propia rama y su PR, y cada actividad se marca aquí al terminarla. Cómo se trabaja y cuándo se le pregunta al fundador: `apps/api/CLAUDE.md`. Estimación del 2026-12-24: la consola (hitos 1 a 6) hacia la tercera semana de enero y WhatsApp a comienzos de febrero. La consola quedó lista el 2026-12-25.

### Hito 1: esqueleto (`feat/api-skeleton`)
Listo cuando el CI pasa en el PR y `/health` responde.

- [x] Solución `Qinti.slnx` con la API, la consola y los dos proyectos de pruebas; el `Directory.Build.props` de la academia y las mismas versiones de paquetes que la POC y la academia.
- [x] Prueba del contrato OpenAPI.
- [x] `Result` y `Error`, Problem Details, el filtro de validación, `/health` y Scalar solo en `Development`.
- [x] `api.yml` como el de la academia: compilación, formato y pruebas en todo PR, y `build-test` como check obligatorio de `main`. La búsqueda de claves ya corre en todo PR.

### Hito 2: base de datos (`feat/db-tenancy`)
Listo cuando Supabase local queda con las tablas y los datos de prueba, y las pruebas pasan.

- [x] `DbContext` con nombres en snake_case y enums guardados como texto, con su `check`.
- [x] Tablas del negocio, sus miembros y roles, los canales y los medios de pago, con llaves foráneas que incluyen el negocio.
- [x] En `database/`: RLS, el rol `app_agent` y `resolve_channel`, todo dentro de la migración.
- [x] Filtro de negocio de EF y los interceptores que asignan el negocio y lo ponen en cada conexión.
- [x] Datos de prueba ficticios: Doña Rosa con su caja, su domiciliario y su canal de prueba, y un segundo negocio para el aislamiento.
- [x] Base de pruebas con Testcontainers y la prueba de enums contra su `check`.

### Hito 3: mensaje de ida y vuelta, sin modelo (`feat/api-simulator-messages`)
Listo cuando, en la consola, Sofía escribe "Buenas tardes" y recibe el saludo fijo de Doña Rosa.

- [x] Pruebas: teléfono, límites de WhatsApp, mensaje duplicado, simulador cerrado en producción y aislamiento entre negocios.
- [x] Tablas de clientes, conversaciones y mensajes.
- [x] Entrada: guarda el mensaje como pendiente y responde 202.
- [x] Trabajador en segundo plano: un mensaje a la vez por conversación, el contexto con el negocio y el rol, y recupera lo pendiente si la app se reinicia.
- [x] Salida con `OutboundMessage`: el canal del simulador, el flujo SSE, el historial y la lista de canales.
- [x] Consola: escribir como cualquier número y ver las respuestas.

### Hito 4: el agente arma el pedido (`feat/agent-take-order`)
Listo cuando Sofía pide un almuerzo a domicilio y recibe el resumen de $17.000 con los 3 botones de pago.

- [x] Pruebas: total, búsqueda de platos, `ClaimCheck` y que el modelo no pueda inventar.
- [x] Tablas del menú y del registro de llamadas al modelo, y un menú del día en los datos de prueba.
- [x] Ciclo del agente con Ollama (`qwen2.5:7b`): tope de llamadas y solo las funciones del rol cliente.
- [x] Borrador en el servidor, búsqueda de platos (exacto, ambiguo, alias) y totales calculados por el código.
- [x] Resumen escrito por el código, con los 3 botones de pago, y `ClaimCheck` sobre lo que dice el modelo.

### Hito 5: el pedido se confirma (`feat/agent-confirm-order`)
Listo cuando un pedido en efectivo queda "#1 en preparación" y uno con Nequi pasa a preparación al llegar el comprobante.

- [x] Pruebas: cambios de estado (la del día de servicio se adelantó al hito 4, que la necesita para encontrar el menú de hoy).
- [x] Tablas de pedidos, sus platos, su historial, el contador del día y los comprobantes.
- [x] Efectivo: el pedido queda en preparación con su número del día, en una transacción serializable.
- [x] Nequi o Bancolombia: los datos de pago; el comprobante se guarda en la base, bajo la RLS del negocio (decisión del fundador, 2026-12-25), y el pedido pasa a preparación.
- [x] "¿Cómo va mi pedido?" lo responde el código, sin modelo.

### Hito 6: las 20 conversaciones (`feat/agent-evals`)
Listo cuando hay informe de los dos modelos. Con este hito termina la consola.

- [x] Las 20 conversaciones, ficticias y de usted: domicilio y recoger, los tres medios de pago, plato ambiguo, plato que no está y cambio de idea.
- [x] Modo de la consola que las corre y deja el informe: pedidos correctos, inventos, mensajes por pedido y tiempo por mensaje.
- [x] Correrlas con `qwen2.5:7b` y con `qwen3.5:4b` (cerca de una hora cada corrida) y ajustar el agente donde falle, en dos rondas como máximo y sin debilitar las pruebas.
- [x] Anotar aquí si se llegó al mínimo de 16 de 20 sin inventos. **Se llegó con `qwen3.5:4b`**, justo en el mínimo: 16 de 20 en la tercera corrida, el 2026-12-25. `qwen2.5:7b` quedó en 13. El detalle está en `apps/api/evals/README.md`. Desde ese día, `qwen3.5:4b` es el modelo por defecto de la API (decisión del fundador).

### Hito 7: caja, domiciliario y dueño (`feat/agent-roles`)
Listo cuando pasa la prueba de punta a punta y el pedido queda entregado, con $17.000.

- [x] Pruebas: pedido de punta a punta y botones validados de nuevo.
- [x] La comanda a la caja, como texto, con [Listo]; si es a domicilio, el pedido pasa al domiciliario con [Salí]. Con varios domiciliarios, el código elige el que tiene menos pedidos por entregar.
- [x] [Salí] avisa al cliente; [Entregado] o [Entregado y cobrado] cierran el pedido; si es para recoger, la caja marca la entrega.
- [x] El dueño pregunta "¿Cómo va el 17?" sin cambiar nada; cada botón revisa rol, negocio y estado.

### Hito 8: simulador web (`feat/simulator-page`)
Listo cuando el recorrido completo de los cuatro actores se hace a mano en el navegador.

- [x] Una página como `demo/chat/actors.html`, en `apps/simulator/`, hecha con React y Vite (decisión del fundador, 2026-12-25, durante el hito, en lugar de una página sin dependencias que sirviera la API): Vite la sirve en el PC y le pasa `/api` a la API, así que no hay CORS, y nunca se compila ni se publica. Los colores de `brand/tokens.css`.
- [x] Un chat por número, con mensajes, caja de texto y respuestas en vivo.
- [x] Botones, listas, imagen adjunta y la comanda como texto.
- [x] Dos vistas: los chats lado a lado, o uno solo en toda la ventana, con el número en la dirección, para abrir una ventana por actor. Sin vista para celular: el fundador la usa en el PC.
- [x] Prueba: el simulador no existe fuera de `Development`. Como la API ya no sirve la página, alcanza la prueba del hito 3: en `Production`, sus endpoints responden 404.

### Hito 9: WhatsApp (`feat/whatsapp-channel`)
Listo cuando el fundador hace un pedido de punta a punta desde su WhatsApp, como cliente, y la caja y el domiciliario lo atienden desde la página. Solo si el hito 6 llegó a 16 de 20 sin inventos. Usa el número de prueba de Meta, que ya le escribe al WhatsApp del fundador (lo comprobó el 2026-12-25). Necesita al fundador: los secretos guardados con `dotnet user-secrets` y la dirección del webhook en la app de Meta.

- [x] Pruebas: firma de Meta, webhook y canal de cada destinatario.
- [x] Webhook: verificación, firma sobre el cuerpo del mensaje y la misma cola del simulador. Además del `phone_number_id`, el canal se compara con el WABA de la notificación.
- [x] Canal de WhatsApp: traduce `OutboundMessage` a la API de Meta. Un mensaje que WhatsApp rechaza queda `FAILED`; las fotos del cliente se descargan de Meta con el token del canal.
- [x] Cada mensaje sale por el canal donde su destinatario le escribió por última vez al negocio: el cliente, por WhatsApp; la caja y el domiciliario, por la página, después de escribir una vez (`docs/architecture.md`, sección 7).
- [x] Túnel gratuito para el webhook local (ngrok, con el dominio gratis del fundador). El túnel no expone el simulador: su página y sus endpoints solo responden en `localhost`.
- [x] Juntar los mensajes seguidos del cliente: esperar unos segundos después del último antes de responder (5, `Agent:WaitForMoreSeconds`), para contestar una sola vez a "un almuerzo", "con pollo" y "a domicilio" (fundador, 2026-12-25).
- [x] Reintento de los envíos a WhatsApp (fundador, 2026-12-26): un envío que falla en el camino se repite hasta 5 veces, en cerca de un minuto; uno que Meta rechaza no se repite y queda `FAILED` (`docs/architecture.md`, sección 7).
- [x] El pedido de punta a punta del fundador desde su WhatsApp: el 2026-12-25 en efectivo y el 2026-12-26 por Nequi, con la foto del comprobante. Los dos quedaron entregados, con $17.000.

## Fase 2: piloto (enero)
- [ ] Ofrecer a quienes respondan una prueba gratis de dos semanas con su menú, presentada como versión piloto.
- [ ] Un negocio amigo, en horario de almuerzo, con una línea aparte (chip prepago en WhatsApp Business) promovida con un QR y en su Instagram.
- [ ] La comanda en PDF, de 58 y 80 mm, con QuestPDF, como la academia (licencia comunitaria gratuita por debajo de US$1 millón al año de ingresos), cuando se sepa cómo imprime el negocio del piloto desde el celular y el ancho de su rollo (decisión 18 de `CLAUDE.md`). Mientras tanto, la comanda llega como texto (hito 7).
- [ ] Pasar el modelo a Haiku cuando lleguen los créditos y repetir las 20 conversaciones de prueba.
- [ ] Antes de abrir la línea del piloto, un aviso mínimo al dueño (fundador, 2026-12-25): si el cliente reclama o pide hablar con una persona, el agente le avisa que el negocio se pondrá en contacto, y al dueño le llega el número del cliente con su mensaje, para llamarle o escribirle. Así el piloto puede contar los pedidos escalados y se cumple lo de ofrecer una persona (`CLAUDE.md`). "Lo atiendo yo" completo (decisión 16) sigue para después de la v0.1.
- [ ] Antes de abrir la línea del piloto, el fin de cada atención (fundador, 2026-12-26). La conversación con un cliente termina en tres casos: cuando su pedido se entrega o se cancela, cuando un pedido sin terminar vence (decisión 17) o, si no pidió nada, al acabar el día. El siguiente mensaje del cliente, sea cual sea (no solo "Hola"), empieza una atención nueva: el saludo fijo (decisión 13) con los botones [Ver el menú] [Hacer un pedido], sin el historial ni el pedido anteriores. Si el cliente escribe con un pedido a medio hacer, se sigue con ese pedido. Hoy la conversación nunca se cierra: los estados `EXPIRED` y `CLOSED` existen, pero nada los usa. Por eso el saludo sale una sola vez por cliente y el modelo lee mensajes de días anteriores. Queda por decidir al hacerlo: qué responde el agente a un "gracias" después del mensaje final (en la prueba del hito 9 fue al modelo y contestó como si empezara de nuevo), qué hace cada botón y si se usan los ice breakers de WhatsApp, frases para tocar que aparecen antes de que el cliente escriba, solo la primera vez.
- [ ] Antes de abrir la línea del piloto, la aprobación de cada transferencia (decisión 13, actualizada por el fundador el 2026-12-26). Con Nequi o Bancolombia, el pedido pasa a cocina apenas llega el comprobante, como hoy, pero no se entrega hasta que una persona apruebe el pago. A quien aprueba le llegan la foto del comprobante, el número del pedido y el monto, con los botones [Pago recibido] [No ha llegado], y lo revisa en la app del banco del negocio. Sin "Pago recibido", el pedido no pasa al domiciliario ni la caja lo entrega en el local. Cada negocio elige quién aprueba, la caja o el dueño, porque no siempre la caja ve el banco. Hoy la caja no ve la foto: solo el texto "Pagado por Nequi, con comprobante". Queda por decidir al hacerlo: qué se le dice al cliente con "No ha llegado" y cuánto se espera, y cómo se reciben otros bancos. Con más de 3 formas de pago no caben los botones, así que habría que usar una lista (hasta 10) o una sola opción "Transferencia" con la llave Bre-B del negocio (por verificar). La demo todavía muestra el flujo anterior; cambiarla necesita el visto bueno del fundador.
- [ ] Disponibilidad de platos según la decisión 15 de `CLAUDE.md`: hora de cierre, cupo opcional por plato, botón "Se acabó un plato" en el aviso, mensaje "se acabó X / volvió X" y "No hay [plato]" con cambio ofrecido al cliente.
- [ ] Medir cuatro números: clientes que usaron la línea, pedidos completados sin ayuda del dueño, pedidos escalados, mensajes por pedido.

## Fase 3: decisión
- Si 2 o 3 negocios quieren seguir: panel mínimo (menú, pedidos, cierre), PIN para precios y ventas, informe diario, y definir precio.
- Si nadie responde después de 30 a 50 contactos, o el piloto no se usa: cambiar el rubro o la promesa antes de escribir más código.

## Landing (opcional)
Solo cuando alguien la pida o haya 10 contactos interesados. Una sola página, con el enlace de la demo, tres beneficios y un botón `wa.me`. Se aloja en Cloudflare Pages o GitHub Pages, no en el plan Hobby de Vercel. Dominio propio solo cuando haya un cliente.

## Reglas
- No hay más arquitectura hasta que 3 negocios hayan respondido.
- Por cada día de código, 3 mensajes a posibles clientes.
- Sin facturación electrónica.
- Cada mensaje del agente cuesta: respuestas cortas, pocas preguntas.

## Lista de ideas para después (no construir todavía)
Panel completo, coexistencia con el número del negocio, registro manual de ventas de otros canales (por ejemplo, la caja escribe "Mostrador: 2 almuerzos, efectivo" o un total del día; solo si un piloto lo pide, por el riesgo de que no se registre todo), varios cajeros y turnos rotativos (cada número de caja marca **[Empiezo turno] [Termino turno]**, lo que además abre gratis la ventana de 24 horas de WhatsApp; las comandas van a quien está de turno y, si no hay nadie, al administrador; al cambiar de turno el agente le pasa a quien entra los pedidos sin "Listo"; con dos cajas al tiempo, una sola recibe las comandas para no imprimir doble y cualquiera puede marcar Listo, y si otra ya lo marcó el agente lo dice; por decidir: si cada cajero ve el efectivo cobrado en su turno para cuadrar caja, porque hoy la caja no ve ventas), tiempo aproximado de entrega (preparación según los pedidos en cocina más un tiempo por barrio o zona que fija el dueño; se dice al confirmar y al salir), botón del domiciliario "Estoy llegando" y su ubicación fija enviada al cliente, seguimiento del domiciliario en tiempo real con un enlace a una página con mapa (la ubicación en tiempo real de WhatsApp no pasa por la API, por verificar; el domiciliario mantiene la página abierta y en iPhone es más limitado), rol de cocina, detección de comprobantes que no coinciden con el total (excepciones al dueño), pregunta "¿Con cuánto va a pagar?" en efectivo a domicilio para que el domiciliario lleve el cambio, varios domiciliarios con "Tomar pedido" (ver `docs/courier-flow.md`), plantillas de WhatsApp (cierre automático, aviso de pedido), "pedidos sin terminar" en el cierre del día (ventas que se escaparon), inventario atómico (para que dos pedidos simultáneos no pasen el cupo de un plato), preguntas programadas al dueño sobre agotados, QR de verificación del comprobante de Nequi (el agente no verifica, pero el dueño puede escanearlo en las excepciones, por ejemplo si el monto no coincide), pruebas de lectura de comprobantes (monto, fecha, referencia) con las imágenes de ejemplo que publican Nequi y Bancolombia, guardadas solo en `local/` (ignorada por git) porque son marcas de terceros, y nunca con comprobantes reales de clientes, notas de voz del cliente (pasarlas a texto para que el agente las entienda; en el piloto, contar cuántos clientes piden por audio; hoy un audio, un PDF o un sticker no reciben respuesta), mensaje fijo para un negocio suspendido (`docs/security.md`, pasos 3 y 4; hoy sus mensajes se descartan, y en la v0.1 no hay cómo suspender un negocio), volver a enviar más tarde un mensaje que sigue sin llegar después de los reintentos (hoy queda `FAILED`), límite de mensajes por número (`RATE_LIMITED`), pagos con enlace, otros rubros (citas, inmobiliarias), línea deportiva "Chinca".

Del hito 7 quedaron para después: "Listo el 21" escrito por la caja (decisión 18), "Hubo un problema" del domiciliario (decisión 16) y la lista para que el dueño elija domiciliario cuando nadie está libre (`docs/courier-flow.md`).

"Lo atiendo yo" (decisión 16) queda para después de la v0.1 (fundador, 2026-12-25): mientras tanto, el agente dice que es un asistente automático si se lo preguntan, pero todavía no pasa la conversación a una persona. Antes del piloto va un aviso mínimo al dueño (fase 2). Comprobantes en Supabase Storage solo si el espacio de la base lo pide (hoy van en la base: unos 60 MB en dos semanas de piloto, de 500 MB gratis).

Mensajes interactivos de WhatsApp (la demo ya usa botones para la forma de pago): botones para modalidad (domicilio o recoger) y para confirmar el resumen; lista (hasta 10 opciones) para elegir plato; WhatsApp Flows para un formulario de pedido; catálogo con carrito para la carta fija. Con coexistencia, el dueño necesitará otro número personal para actuar como administrador (pregunta abierta). Antes del piloto, verificar cómo se ven los botones en WhatsApp Web, en versiones viejas de la app y con coexistencia.
