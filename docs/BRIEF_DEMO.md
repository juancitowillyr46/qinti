# Qinti: brief de marca, logo, maqueta del chat y guion

Es la guía de la Fase 0 de `PLAN.md`. Léelo completo antes de diseñar o programar nada de la demo.

## 1. Entregables (definición de terminado)
- [ ] `brand/logo/qinti-square.svg` (perfil de Instagram, legible a 110 px)
- [ ] `brand/logo/qinti-horizontal.svg`
- [ ] `brand/logo/qinti-mono.svg` (un solo color, para fondos claros y oscuros)
- [ ] `brand/logo/qinti-profile-1080.png` (exportado del cuadrado)
- [ ] `brand/PALETTE.md` y `brand/tokens.css` (colores, tipografía, radios, espaciado)
- [ ] `demo/chat/index.html` (maqueta animada, un solo archivo, sin dependencias externas)
- [x] `demo/chat/scenarios.js` (**ya escrito**: catorce escenarios; se carga con una etiqueta script para que funcione con doble clic)
- [x] `outreach/cold-messages.md` (**aprobados** por el fundador, 2026-12-24)
- [x] `outreach/instagram.md` (**borrador escrito**)
- [x] `outreach/observation-sheet.csv` (**plantilla escrita**)

## 2. Marca
- **Nombre:** Qinti. En quechua, colibrí o picaflor: pequeño, rapidísimo, va de flor en flor. La metáfora es el agente atendiendo muchos clientes a la vez.
- **Frase corta (general):** "Qinti toma sus pedidos por WhatsApp mientras usted atiende su negocio." Sirve para cualquier negocio que vende productos; dice quién lo hace y lo que gana el dueño (tiempo), en positivo. Reemplaza a "Pedidos por WhatsApp sin contestar uno por uno" (decisión del fundador, 2026-12-23).
- **Línea por rubro** (mensajes en frío, publicaciones y demo de cada negocio): restaurante: "El menú del día, los domicilios y el cierre, sin soltar la cocina." Otros rubros, cuando se validen.
- **Personalidad:** cercana, ágil, confiable, respetuosa. **Se trata de usted** (así hablan los negocios en Colombia). Sin tecnicismos ni palabras como "plataforma" o "solución integral". El tratamiento podrá configurarse por negocio más adelante; la demo y los mensajes en frío usan usted.
- **Quién lo lee:** dueños de restaurantes y negocios pequeños de Colombia, desde el celular, con poco tiempo.
- **Reservado y fuera de esta marca:** "Chinca" (línea deportiva futura) y "Teño" (uso personal). No usarlos en materiales.

### Logo
- Palabra "Qinti" con Q mayúscula, más un colibrí minimalista dibujado como SVG propio (formas simples, pocos trazos).
- Máximo 2 colores más neutros. Sin degradados complejos ni sombras.
- Tres versiones: cuadrada, horizontal y monocroma. Debe verse bien a 48 px.
- Entregar 3 opciones distintas antes de elegir. Elegir una con el fundador.
- **No copiar** logos existentes ni calcar colibríes de bancos de imágenes. Diseño propio.

### Paleta inicial (ajustable)
- Esmeralda `#0E9F6E` (principal)
- Magenta `#D6336C` (acento)
- Tinta `#14201B` (texto)
- Fondo `#F7F7F2`
- Verifica contraste de texto (WCAG AA) en todas las combinaciones.

### Tipografía
Una sans-serif amigable de Google Fonts (por ejemplo Nunito o Poppins). Incrustarla o usar una pila de respaldo, para que la maqueta funcione sin conexión.

## 3. Maqueta del chat
**Objetivo:** grabar un video de 30 a 60 segundos que muestre a un cliente pidiendo y a un agente respondiendo, con el estilo visual de Qinti.

> **Sin video** (decisión del fundador, 2026-12-24): la demo se muestra desde https://qinti-blond.vercel.app y, si hace falta, el flujo de punta a punta se muestra en una laptop. Lo que este documento dice del video queda como referencia.

### Reglas de apariencia
- Estilo de **chat genérico**: burbujas a los lados, fondo claro liso, hora en cada mensaje, indicador "escribiendo…" solo en el encabezado (sin burbuja ni colibrí animado en el chat; se puede retomar en la app real).
- **No imitar WhatsApp:** nada de su logo, nombre, íconos, ticks de lectura ni el fondo con dibujos. Las burbujas usan los colores de Qinti (cliente en un tono suave del acento a la derecha, negocio en blanco a la izquierda).
- Sin etiqueta "Demostración" dentro de la maqueta (decisión del fundador, 2026-12-23). Al presentar la demo, aclarar que es una demostración con un negocio ficticio, para que no se lea como un cliente real.
- **Interacción de chat de mensajería, con estilo propio:** encabezado con flecha para volver, avatar, nombre, estado ("Asistente automático", que cambia a "escribiendo…" mientras el agente escribe) y menú de tres puntos; abajo, un campo de texto donde se ve escribir letra por letra lo que envían el cliente, el dueño o el domiciliario, con botón de adjuntar (+) y botón de enviar (flecha en tinta). Los botones y listas se tocan, sin escribir. Nada de la barra verde, los íconos ni los ticks de WhatsApp.
- Negocio y datos **ficticios**: "Comedor Doña Rosa". Teléfonos y direcciones inventados (por ejemplo, `300 000 0000`). Nada real.
- **Los comprobantes de pago son genéricos.** La imagen del tipo `payment-receipt` es un recuadro simple con borde punteado y los colores de Qinti: título "Comprobante de transferencia (ejemplo)", monto y tres datos genéricos que trae cualquier comprobante (Pagado a, Fecha, Referencia ficticia M000000). Los campos se tomaron como referencia de comprobantes reales, sin copiar su diseño. **No replicar** la pantalla, el logo ni los colores de Nequi ni de ningún banco. Nombrar "Nequi" o "Bancolombia" en el texto del chat es correcto.
- **Medios de pago de la demo:** Nequi, transferencia a Bancolombia y efectivo (al recibir o al recoger). Cuentas y números ficticios (`300 000 0000`, `000-000000-00`).
- **Botones de respuesta:** la forma de pago se elige con 3 botones (el máximo que permite WhatsApp). Se dibujan con el estilo de Qinti, sin imitar los de WhatsApp; al tocar uno se resalta y aparece la respuesta del cliente como "Opción elegida".
- La imagen `menu-board` es un tablero dibujado en HTML/CSS con las líneas del menú, sin fotos reales.

### Comportamiento
- Un solo archivo HTML con CSS y JS incrustados. Sin CDNs ni librerías externas.
- **Dos vistas en el mismo `index.html`:**
  - **Video (computador):** iPhone dibujado de 390 × 844 px, centrado y escalado para caber en la pantalla, con controles y tecla R.
  - **Celular (pantallas de hasta 600 px):** sin marco, el chat ocupa toda la pantalla. Abre en una pantalla de escenarios: arriba, el **recorrido para presentar** (3 casos numerados: `today-menu`, `orders-so-far`, `order-alert-and-close`; el cliente pide y paga, el dueño ve sus pedidos y cierra el día) y debajo los demás casos agrupados (Cliente, Dueño del negocio, Domiciliario), con el título y la línea `summary` de cada uno y el botón **Comenzar**. Al terminar un caso del recorrido, **Siguiente: [caso]**; al terminar cualquiera, **Volver a los escenarios** o **Repetir**; la flecha del encabezado también vuelve. El recorrido se define en `index.html` (no cambia `scenarios.js`). Se puede forzar con `?vista=celular` o `?vista=video`.
- **Página de los chats de cada actor (`demo/chat/actors.html`, solo computador):** hasta cuatro teléfonos lado a lado (Cliente, Caja, Domiciliario, Dueño del negocio) que reproducen juntos una historia de `window.STORIES` en `scenarios.js` (cada historia se arma con `build(opciones)`; selector de historia cuando hay más de una, de **entrega** (domicilio o recoger en el local) y de **forma de pago** (Nequi, Bancolombia o efectivo) en las que aplica; los carriles que una historia no usa se ocultan). La primera, `full-order`: Sofía pide y paga (con transferencia envía el comprobante genérico; con efectivo paga al recibir), a la caja le llega la comanda en PDF (con lo que hay que cobrar o "con comprobante"), la caja toca **Listo** y el agente le pasa a Pedro la tarjeta para entregar ("Cobrar en efectivo: $17.000" o "transferencia por Nequi. **No cobrar.**"; botón "Entregado y cobrado" o "Entregado"); "Salí con el pedido" avisa a Sofía; "Entregado y cobrado" (o "Entregado") le confirma a Sofía la entrega; el dueño no recibe cada pedido (decisión 18) y solo pregunta "¿Cómo va el 17?". **Para recoger** no hay domiciliario: con Listo el agente le avisa a Sofía que puede pasar, y cuando ella lo recoge la caja toca "Entregado" o "Entregado y cobrado" y el agente le confirma la entrega. El título del chat que se activa por un mensaje de otro se resalta. Cada teléfono es `index.html?embed=1`, manejado por la página (no se duplica el código del chat). Se abre desde el enlace "Ver los chats de cada actor" de los controles; en pantallas angostas muestra un aviso con enlace a la maqueta.
- **Historias de varios chats** (selector en `actors.html`): `full-order` Un pedido de punta a punta (a domicilio: cliente, caja, domiciliario y dueño; para recoger: cliente, caja y dueño; por defecto domicilio en efectivo; también Nequi y Bancolombia), `menu-to-close` Del menú al cierre (dueño y cliente), `live-sold-out` Se acabó el plato en vivo (dueño y cliente), `human-handoff-live` Pasar a una persona ("Lo atiendo yo" / "Volver al asistente"), `cancel-confirmed` Cancelar un pedido confirmado (el dueño decide y hace la devolución) y `delivery-problem` Problema en la entrega (domiciliario, cliente y dueño). Reutilizan textos de los escenarios sueltos cuando se puede.
- **Cómo se edita:** no se toca `demo/chat/index.html` a mano. La fuente está en `demo/chat/src/` (`index.template.html` más la fuente Nunito, licencia OFL) y se arma con `node demo/chat/src/build.js`, que incrusta la fuente para que la página funcione sin internet. `demo/chat/.vercelignore` deja `src/` fuera de lo publicado.
- Los escenarios se leen de `demo/chat/scenarios.js` (formato en la sección 9). Cada mensaje del agente aparece tras "escribiendo…" de 1 a 2 s (campo `typingMs`). El **saludo programado** (`origin: "scheduled-greeting"`, `typingMs: 0`) aparece al instante, sin "escribiendo…".
- Escenarios con `mode: "admin"` muestran una etiqueta discreta "Modo administrador", y con `mode: "courier"`, "Modo domiciliario". Ninguno lleva saludo programado.
- Los mensajes con `origin: "human"` (los escribe una persona) se ven como cualquier mensaje del negocio, sin etiqueta ni borde, como en un chat real (decisión del fundador, 2026-12-23). La persona se presenta en el texto ("Hola Carlos, soy Rosa").
- Los mensajes con `masked: true` (PIN) se dibujan como puntos; nunca escribir un PIN real.
- Tras cada burbuja se espera `readMs` (por omisión 1,2 s) para que se pueda leer; con eso `delivery-order` dura unos 35 a 40 s a velocidad 1x.
- Botón **Iniciar/Reiniciar**, selector de escenario y selector de velocidad (0,5x, 1x, 2x).
- **Modo grabación:** oculta los controles (tecla `R`) para que no salgan en el video.
- Pantalla de apertura de 2 s con el logo y la frase, y pantalla de cierre con "Pruébelo con su menú" y el usuario de Instagram.
- Texto de al menos 16 px y buen contraste.
- `order-card`, `menu-card`, `orders-card` y `closing-card` se muestran como **texto con formato** (negrita, saltos de línea y viñetas), porque así llegan por WhatsApp: no existen tarjetas. Los datos siguen estructurados en `scenarios.js`, como si salieran de la base de datos. Lo que sí existe en WhatsApp y la maqueta dibuja con estilo propio: imágenes, archivos, botones de respuesta (hasta 3) y listas (panel con opciones y botón "Enviar").
- Los textos admiten `\n` y `**negrita**`; no usar `innerHTML` con texto sin escapar.

## 4. Menú y conversaciones de ejemplo
**Menú del día, $14.000:** sopa de ajiaco; seco a elegir (pollo guisado, carne asada o pescado frito); arroz, ensalada y jugo. Domicilio: $3.000.

Las conversaciones completas están en `demo/chat/scenarios.js` (fuente de verdad). Resumen:

| Escenario | Qué demuestra |
|---|---|
| `delivery-order` | Pedido de punta a punta con domicilio; elige Nequi con botones (video principal, ~40 s) |
| `pickup-order` | Pedido para recoger; elige "Efectivo al recoger" con botones |
| `out-of-menu` | No inventa platos; lo agotado sale de la base de datos |
| `human-handoff` | Un reclamo se escala a una persona y el agente se hace a un lado |
| `owner-uploads-menu` | La foto del menú se vuelve menú publicado, con límite de porciones |
| `order-alert-and-close` | Aviso de pedido al dueño (solo informativo, con comprobante recibido) y cierre del día (sin PIN por ahora), desglosado para cuadrar transferencias y efectivo |
| `today-menu` | El cliente pide el menú de hoy: tarjeta con el almuerzo del día y platos a la carta (datos de la base de datos), pide uno a la carta, domicilio y pago por transferencia Bancolombia (botones) |
| `orders-so-far` | El dueño escribe "Pedidos" y ve los pedidos del día (sin PIN por ahora): estados, consolidado por medio de pago, total hasta ahora, domicilios y efectivo por entregar de cada domiciliario; luego "Exportar" (botones Hoy, Esta semana, Este mes) y llega una hoja de Excel |
| `courier-delivery` | El domiciliario recibe el pedido, toca "Salí con el pedido" (aviso al cliente) y "Entregado y cobrado" (efectivo) |
| `assign-courier` | El agente asigna solo al domiciliario disponible y el dueño queda avisado (#17); si nadie está libre, el dueño elige de una lista quién lo lleva en su próxima salida (#18) |
| `dish-sold-out` | Disponibilidad de platos (decisión 15 de `CLAUDE.md`): el aviso del pedido #21 muestra el cupo que queda y trae **Se acabó un plato** y **Falta en este pedido**; el dueño marca el pescado agotado desde una lista (la confirmación trae **Deshacer**), dice que no alcanza para el #21 y el agente le ofrece un cambio a la clienta; luego "Volvió el pescado, hay 5 más". En el producto real, todos los avisos de pedido traen esos dos botones; los escenarios 6 y 10 no los muestran para no recargarlos. |
| `customer-cancels` | El cliente ve el total y escribe "Mejor lo dejo para otro día"; el agente cierra amable, sin insistir y sin avisar al dueño (decisión 17) |
| `unfinished-order` | El cliente deja de responder; a los 15 minutos llega un solo recordatorio con **Sí, continuar** y **Cancelar**; toca continuar y el pedido sigue (decisión 17) |
| `cashier-tickets` | Modo caja: llegan dos comandas en PDF con vista previa de ticket para imprimir en la impresora térmica; **Listo** en la #22 avisa al cliente que puede recoger, y "Listo el 21" se la pasa al domiciliario (decisión 18) |

**Flujo del cliente (reglas del agente):**
1. **Saludo programado** (mensaje fijo del negocio): "Gracias por comunicarse con [negocio]. Cuéntenos por favor en qué podemos servirle."
2. Tomar el pedido (producto, cantidad, variaciones).
3. Modalidad: domicilio o recoger.
4. Pedir **nombre y dirección** (o solo nombre si recoge). **No se pide el número de celular:** WhatsApp ya lo entrega.
5. Resumen con total, y forma de pago con 3 botones: Nequi, Bancolombia y efectivo.
6. Instrucciones de pago. Con comprobante de transferencia, el pedido pasa a preparación sin esperar al dueño; el agente **nunca dice que verificó el pago** (el dueño cruza con su banco al final del día). Con efectivo a domicilio, el domiciliario confirma el cobro con un botón.

**Orden de los escenarios en el video de 60 s:** `owner-uploads-menu` (10 s) → `delivery-order` (35 s) → aviso de `order-alert-and-close` (10 s) → cierre con el usuario de Instagram. Los escenarios 2, 3 y 4 se publican como clips sueltos.

**Funciones que la demo insinúa y que aún no existen** (decirlo al presentar la prueba): aviso al cliente cuando el pedido sale, botones del domiciliario, consulta de pedidos y cierre del día.

## 5. Instagram (`outreach/instagram.md`)
- **Nombre:** "Qinti | Pedidos por WhatsApp".
- **Bio:** "Qinti toma sus pedidos por WhatsApp mientras usted atiende su negocio. Hecho en Colombia. Escríbanos 👇"
- **Enlace:** `https://wa.me/57XXXXXXXXXX?text=Hola%2C%20quiero%20ver%20la%20demo` (el número real lo pone el fundador; no publicar números en el repositorio).
- **Publicaciones iniciales:** (1) el video de la demo, (2) el problema: el menú en foto y el dueño contestando varios chats, (3) cómo se ve el aviso de pedido para el dueño.
- Verificar que el usuario `qinti` esté libre; si no, probar `qinti.app` o `qintichat`.

## 6. Mensajes en frío (`outreach/cold-messages.md`)
Se escriben de usted. Reglas: personalizar la primera línea, máximo 3 mensajes por día, no insistir, responder siempre. Los textos aprobados están en el archivo.

## 7. Cómo usar las herramientas
- Si tienes disponible la skill `frontend-design` (revisa tus skills y plugins instalados en Claude Code), úsala para las decisiones de estilo del logo y la maqueta, para que no salga una plantilla genérica.
- El logo se dibuja como SVG a mano. Los PNG se exportan con alguna herramienta local (por ejemplo, Node con una librería de imágenes o `rsvg-convert`, lo que esté disponible).
- Para grabar el video: grabador de pantalla del sistema operativo sobre `demo/chat/index.html` en modo grabación. Si hay una skill de video disponible, se puede evaluar generar el clip directamente.
- Idea posterior: convertir las reglas de marca en una skill propia (`qinti-brand`) para que Claude Code las aplique siempre.

## 8. Criterios de aceptación
- El logo es legible a 110 px y en una sola tinta.
- La maqueta corre abriendo el HTML con doble clic, sin internet, y reproduce los catorce escenarios de `scenarios.js`.
- El video se graba de corrido, sin controles visibles ni errores.
- Nada en la maqueta o el video se confunde con la marca de WhatsApp, de Nequi o de un banco, ni con datos reales.
- El fundador aprueba el logo, el guion y el texto de los mensajes antes de publicar.

## 9. Formato de `scenarios.js`
El archivo define `window.SCENARIO_DEFAULTS` (tiempos por omisión) y `window.SCENARIOS` (arreglo de escenarios). **Las claves están en inglés; el texto que ve la persona está en español.**

```js
window.SCENARIO_DEFAULTS = { typingMs: 1500, pauseMs: 900, readMs: 1200, endPauseMs: 2500 };

window.SCENARIOS = [
  {
    id: "delivery-order",
    title: "Pedido con domicilio",
    mode: "customer",                 // "customer" | "admin"
    business: { name: "Comedor Doña Rosa", initials: "DR" },
    messages: [
      { from: "customer", type: "text", text: "Buenas tardes.", time: "12:03", pauseMs: 800 },
      { from: "business", origin: "scheduled-greeting", type: "text", text: "Gracias por comunicarse con...", time: "12:03", typingMs: 0 },
      { from: "business", origin: "agent", type: "text", text: "Hoy el almuerzo está a $14.000...", time: "12:04", typingMs: 1800 },
      { from: "customer", type: "image", alt: "Comprobante de pago de ejemplo", time: "12:08", pauseMs: 1500,
        image: { kind: "payment-receipt", title: "Comprobante de transferencia (ejemplo)", amount: 31000,
          rows: [{ label: "Pagado a", value: "Comedor Doña Rosa" }, { label: "Fecha", value: "Hoy, 12:08 p. m." }, { label: "Referencia", value: "M000000" }] } }
    ]
  }
];
```

Campos de cada mensaje:
- `from`: `customer`, `business` (el negocio, es decir, el agente o una persona) , `owner` (el administrador, en modo administrador) o `courier` (el domiciliario, en modo domiciliario). En `order-card`, `order.heading` cambia el título ("Pedido para entregar"); en `closing-card`, `closing.reconcileNote` agrega la nota para cuadrar.
- `origin` (solo `business`): `scheduled-greeting`, `agent` o `human` (se ve igual que los demás mensajes del negocio).
- `type`: `text`, `image`, `order-card` (usa `order`), `closing-card` (usa `closing`) , `orders-card` (usa `orders`: `title`, `asOf`, `groups` con `status`, `label` y `orders` de `number`, `customer`, `detail` y `total` opcional, `summary` opcional con `byPayment`, `total`, `delivery`, `pickup`, `deliveryFees` y `courierCash` de `name` y `amount`, `note`) o `menu-card` (usa `menu`: `title`, `daily` con `name`, `price` y `lines`, `aLaCarte` con `name`, `price` y `detail`, `note`, `footer`).
- `image.kind`: `payment-receipt` o `menu-board`.
- `buttons` (solo `business`, opcional): `[{ id, title }]`, máximo 3 y títulos de hasta 20 caracteres (límites de WhatsApp).
- `list` (solo `business`, opcional): `{ button, title, rows: [{ id, title, description }] }`, mensaje de lista de WhatsApp (máximo 10 filas; botón de hasta 20 caracteres, título de fila de hasta 24 y descripción de hasta 72). La maqueta lo dibuja como un panel genérico que sube desde abajo.
- `type: "list-reply"`: `rowId` de la fila elegida y `text` igual a su título.
- `type: "document"`: `document: { fileName, kindLabel, size }` y `text` como pie del archivo. Solo visual.
- `type: "button-reply"` (cliente, dueño o domiciliario; los botones pueden ir bajo cualquier mensaje del negocio): `buttonId` del botón tocado y `text` igual a su título.
- `typingMs`, `pauseMs`, `readMs`, `masked`, `time`: ver `scenarios.js`.

Versión 2 (después): `parallel-chats`, tres chats respondidos a la vez.
