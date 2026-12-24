// Qinti demo: chat scenarios.
// Keys are in English; text shown to people is in Spanish (usted).
// All data is fictional. Format documented in docs/BRIEF_DEMO.md, section 9.
//
// Scenario fields: id, title, summary (one line for the scenario menu on phones), mode ("customer" | "admin" | "cashier" | "courier"), business, messages.
//
// Message fields:
//   from:    "customer" | "business" | "owner" | "courier" | "cashier"
//   origin:  (business only) "scheduled-greeting" | "agent" | "human" (a person writes; shown like any business message, no label)
//   type:    "text" | "image" | "order-card" | "closing-card" | "menu-card" | "orders-card" | "document" | "button-reply" | "list-reply"
//   buttons: (business only, optional) [{ id, title }] reply buttons under the message; max 3, title max 20 chars (WhatsApp API limits)
//   buttons may follow any business message type (text or card); a "button-reply" can come from the customer or the owner
//   list:    (business only, optional) { button, title, rows: [{ id, title, description }] }; WhatsApp list message: max 10 rows, button max 20 chars, row title max 24, description max 72
//   rowId:   (list-reply only) id of the row chosen; text = that row's title
//   order.footer: optional closing line of an order message (e.g. who it was assigned to)
//   image:   (image only) { kind: "payment-receipt" | "menu-board", ... }; a receipt has title, amount and rows [{ label, value }] (generic fields, no bank look)
//   document: (document only) { fileName, kindLabel, size, icon ("pdf" or spreadsheet by default), preview (ticket lines) }; text is the caption
//   buttonId: (button-reply only) id of the button the customer tapped; text = that button's title
//   text:    supports "\n" for line breaks and **bold**
//   time:    "HH:MM" shown on the bubble
//   typingMs: how long "escribiendo..." shows before a business message (0 = instant)
//   pauseMs:  pause before a customer or owner message appears
//   masked:   true for a PIN message (render as dots, never real digits)
//   readMs:   optional, overrides the default reading pause after a bubble

// readMs: extra pause after each bubble so the viewer can read it (the video should last ~40 s for delivery-order).
window.SCENARIO_DEFAULTS = { typingMs: 1500, pauseMs: 900, readMs: 1200, endPauseMs: 2500 };

(function () {
  var BUSINESS = { name: "Comedor Doña Rosa", initials: "DR" };

  var GREETING = {
    from: "business",
    origin: "scheduled-greeting",
    type: "text",
    text: "Gracias por comunicarse con Comedor Doña Rosa. Cuéntenos por favor en qué podemos servirle.",
    time: "12:03",
    typingMs: 0
  };

  // Payment methods offered as reply buttons (WhatsApp allows up to 3).
  function paymentButtons(cashTitle) {
    return [
      { id: "nequi", title: "Nequi" },
      { id: "bancolombia", title: "Bancolombia" },
      { id: "cash", title: cashTitle }
    ];
  }

  window.SCENARIOS = [
    // 1. Delivery order, paid with Nequi (main video, ~40 s)
    {
      id: "delivery-order",
      title: "Pedido con domicilio",
      summary: "Pide dos almuerzos a domicilio y paga con Nequi.",
      mode: "customer",
      business: BUSINESS,
      messages: [
        { from: "customer", type: "text", text: "Buenas tardes.", time: "12:03", pauseMs: 800 },
        GREETING,
        { from: "customer", type: "text", text: "¿Qué hay hoy de almuerzo?", time: "12:03", pauseMs: 1000 },
        { from: "business", origin: "agent", type: "text", text: "Hoy el almuerzo está a $14.000: sopa de ajiaco, arroz, ensalada y jugo. Secos: pollo guisado, carne asada o pescado frito. ¿Qué desea?", time: "12:04", typingMs: 1800 },
        { from: "customer", type: "text", text: "Dos almuerzos, uno con pollo y otro con pescado sin ensalada.", time: "12:04", pauseMs: 1200 },
        { from: "business", origin: "agent", type: "text", text: "Listo: 1 pollo guisado y 1 pescado frito sin ensalada. ¿Se lo llevamos o pasa a recogerlo?", time: "12:04", typingMs: 1500 },
        { from: "customer", type: "text", text: "Que me lo lleven.", time: "12:05", pauseMs: 900 },
        { from: "business", origin: "agent", type: "text", text: "Perfecto. ¿A nombre de quién dejamos el pedido y cuál es la dirección? El domicilio cuesta $3.000.", time: "12:05", typingMs: 1500 },
        { from: "customer", type: "text", text: "Carlos Pérez, Cra 10 #20-30, apto 301.", time: "12:06", pauseMs: 1200 },
        { from: "business", origin: "agent", type: "text", text: "Gracias, Carlos. Resumen: 2 almuerzos ($28.000) + domicilio ($3.000) = **$31.000**. ¿Cómo desea pagar?", time: "12:06", typingMs: 1800, buttons: paymentButtons("Efectivo al recibir") },
        { from: "customer", type: "button-reply", buttonId: "nequi", text: "Nequi", time: "12:06", pauseMs: 1400 },
        { from: "business", origin: "agent", type: "text", text: "Puede enviar $31.000 al Nequi 300 000 0000, a nombre de Comedor Doña Rosa. Cuando lo haga, por favor envíenos la captura.", time: "12:07", typingMs: 1800 },
        {
          from: "customer", type: "image", time: "12:08", pauseMs: 1500,
          alt: "Comprobante de pago de ejemplo",
          image: { kind: "payment-receipt", title: "Comprobante de transferencia (ejemplo)", amount: 31000, rows: [{ label: "Pagado a", value: "Comedor Doña Rosa" }, { label: "Fecha", value: "Hoy, 12:08 p. m." }, { label: "Referencia", value: "M000000" }], note: "Imagen ficticia y genérica, sin logos, colores ni diseño de ninguna entidad." }
        },
        { from: "business", origin: "agent", type: "text", text: "Recibimos su comprobante, gracias. Su pedido #14 ya está en preparación; le avisamos cuando salga.", time: "12:08", typingMs: 1800 }
      ]
    },

    // 2. Pickup order, pays in cash at the counter
    {
      id: "pickup-order",
      title: "Pedido para recoger",
      summary: "Pide un almuerzo para recoger y paga en efectivo en el local.",
      mode: "customer",
      business: BUSINESS,
      messages: [
        { from: "customer", type: "text", text: "Buenas tardes.", time: "12:20", pauseMs: 800 },
        Object.assign({}, GREETING, { time: "12:20" }),
        { from: "customer", type: "text", text: "Quiero un almuerzo con carne asada para recoger a la 1.", time: "12:20", pauseMs: 1200 },
        { from: "business", origin: "agent", type: "text", text: "Con gusto: 1 almuerzo con carne asada ($14.000), para recoger a la 1:00 p. m. ¿A nombre de quién lo dejamos?", time: "12:21", typingMs: 1800 },
        { from: "customer", type: "text", text: "Marta Gómez.", time: "12:21", pauseMs: 800 },
        { from: "business", origin: "agent", type: "text", text: "Gracias, Marta. ¿Cómo desea pagar?", time: "12:21", typingMs: 1500, buttons: paymentButtons("Efectivo al recoger") },
        { from: "customer", type: "button-reply", buttonId: "cash", text: "Efectivo al recoger", time: "12:22", pauseMs: 1400 },
        { from: "business", origin: "agent", type: "text", text: "Listo. Su pedido #15 queda para la 1:00 p. m. Lo esperamos en la Cra 9 #15-20. Si cambia la hora, avísenos por aquí.", time: "12:22", typingMs: 1800 }
      ]
    },

    // 3. Out of menu and sold-out dish
    {
      id: "out-of-menu",
      title: "Algo fuera del menú o agotado",
      summary: "Pregunta por un plato que no hay y otro agotado; el agente no inventa.",
      mode: "customer",
      business: BUSINESS,
      messages: [
        { from: "customer", type: "text", text: "Buenas tardes.", time: "12:30", pauseMs: 800 },
        Object.assign({}, GREETING, { time: "12:30" }),
        { from: "customer", type: "text", text: "¿Tienen bandeja paisa?", time: "12:30", pauseMs: 1000 },
        { from: "business", origin: "agent", type: "text", text: "Hoy no tenemos bandeja paisa. El almuerzo del día es sopa de ajiaco con pollo guisado, carne asada o pescado frito, a $14.000. ¿Le sirvo alguno?", time: "12:31", typingMs: 1800 },
        { from: "customer", type: "text", text: "Pescado frito.", time: "12:31", pauseMs: 900 },
        { from: "business", origin: "agent", type: "text", text: "Disculpe, el pescado frito se agotó hace un momento. Nos quedan pollo guisado y carne asada. ¿Cuál prefiere?", time: "12:31", typingMs: 1600 },
        { from: "customer", type: "text", text: "Carne asada.", time: "12:32", pauseMs: 800 },
        { from: "business", origin: "agent", type: "text", text: "Listo: 1 almuerzo con carne asada, $14.000. ¿Se lo llevamos o pasa a recogerlo?", time: "12:32", typingMs: 1500 }
      ]
    },

    // 4. Handoff to a person (complaint)
    {
      id: "human-handoff",
      title: "Pasar a una persona",
      summary: "Hace un reclamo y el agente se lo pasa a Doña Rosa.",
      mode: "customer",
      business: BUSINESS,
      messages: [
        { from: "customer", type: "text", text: "Buenas tardes.", time: "14:10", pauseMs: 800 },
        Object.assign({}, GREETING, { time: "14:10" }),
        { from: "customer", type: "text", text: "Mi almuerzo de ayer llegó frío y quiero que me lo reconozcan.", time: "14:10", pauseMs: 1400 },
        { from: "business", origin: "agent", type: "text", text: "Lamento lo ocurrido. Este caso lo debe atender directamente Doña Rosa. ¿Me confirma su nombre y el número del pedido?", time: "14:11", typingMs: 1800 },
        { from: "customer", type: "text", text: "Carlos Pérez, pedido 12.", time: "14:11", pauseMs: 1000 },
        { from: "business", origin: "agent", type: "text", text: "Gracias, Carlos. Ya le pasé su caso a Doña Rosa y ella le responderá por este mismo chat.", time: "14:11", typingMs: 1600 },
        { from: "business", origin: "human", type: "text", text: "Hola Carlos, soy Rosa. Qué pena lo de ayer. Mañana le repongo su almuerzo, ¿le parece?", time: "14:15", typingMs: 2500 }
      ]
    },

    // 5. Owner sends a photo of the menu (admin mode, no greeting)
    {
      id: "owner-uploads-menu",
      title: "El dueño sube la foto del menú",
      summary: "Envía la foto del menú y queda publicado, con porciones limitadas.",
      mode: "admin",
      business: BUSINESS,
      messages: [
        {
          from: "owner", type: "image", time: "10:45", pauseMs: 800,
          alt: "Foto del menú del día escrito en un tablero",
          image: { kind: "menu-board", lines: ["MENÚ DEL DÍA", "Almuerzo $14.000", "Ajiaco", "Pollo guisado", "Carne asada", "Pescado frito", "Incluye arroz, ensalada y jugo"], note: "Imagen ficticia del tablero del menú." }
        },
        { from: "business", origin: "agent", type: "text", text: "Recibí la foto. Esto es lo que entendí:\n• Almuerzo: $14.000\n• Sopa: ajiaco\n• Secos: pollo guisado, carne asada, pescado frito\n• Incluye arroz, ensalada y jugo\n\n¿Está bien? Responda **sí** para publicarlo o dígame qué corregir.", time: "10:45", typingMs: 2200 },
        { from: "owner", type: "text", text: "Sí, pero de pescado solo hay 10 porciones.", time: "10:46", pauseMs: 1400 },
        { from: "business", origin: "agent", type: "text", text: "Anotado: pescado frito, 10 porciones. Menú del día publicado; lo ofrezco hasta las 2:30, como siempre. Le aviso cuando el pescado se agote.", time: "10:46", typingMs: 2000 }
      ]
    },

    // 6. Order alert (informative, no action needed) and end-of-day summary (admin mode; PIN postponed, not shown)
    {
      id: "order-alert-and-close",
      title: "Aviso de pedido y cierre del día",
      summary: "Recibe el aviso de un pedido y, al final del día, el cierre.",
      mode: "admin",
      business: BUSINESS,
      messages: [
        {
          from: "business", origin: "agent", type: "order-card", time: "12:09", typingMs: 1200,
          order: {
            number: 14,
            customer: "Carlos Pérez",
            items: ["1 pollo guisado", "1 pescado frito sin ensalada"],
            modality: "delivery",
            address: "Cra 10 #20-30, apto 301",
            total: 31000,
            payment: "Nequi, comprobante recibido"
          }
        },
        { from: "owner", type: "text", text: "Cierre.", time: "15:30", pauseMs: 1200 },
        {
          from: "business", origin: "agent", type: "closing-card", time: "15:31", typingMs: 1800,
          closing: {
            title: "Cierre de hoy, pedidos por WhatsApp",
            orders: 23,
            total: 612000,
            byPayment: [
              { label: "Nequi (comprobantes)", amount: 280000 },
              { label: "Bancolombia (comprobantes)", amount: 100000 },
              { label: "Efectivo cobrado por domiciliarios", amount: 150000 },
              { label: "Efectivo en el local", amount: 82000 }
            ],
            reconcileNote: "Cruce las transferencias con su app de Nequi y Bancolombia.",
            delivery: 14,
            pickup: 9,
            cancelledNote: "1 pedido anulado, no incluido",
            topItem: "pollo guisado",
            peakHours: "12:15 a 12:45",
            disclaimer: "No incluye ventas de mostrador ni de apps."
          }
        }
      ]
    },

    // 7. Customer asks for today's menu: daily lunch plus à la carte dishes (menu data comes from the database, not the model)
    {
      id: "today-menu",
      title: "El cliente pide el menú de hoy",
      summary: "Pide el menú, elige un plato a la carta y paga por Bancolombia.",
      mode: "customer",
      business: BUSINESS,
      messages: [
        { from: "customer", type: "text", text: "Buenas tardes.", time: "12:40", pauseMs: 800 },
        Object.assign({}, GREETING, { time: "12:40" }),
        { from: "customer", type: "text", text: "¿Me puede enviar el menú de hoy?", time: "12:40", pauseMs: 1000 },
        {
          from: "business", origin: "agent", type: "menu-card", time: "12:41", typingMs: 1600, readMs: 3500,
          menu: {
            title: "Menú de hoy",
            daily: {
              name: "Almuerzo del día",
              price: 14000,
              lines: ["Sopa: ajiaco", "Seco a elegir: pollo guisado, carne asada o pescado frito", "Incluye arroz, ensalada y jugo"]
            },
            aLaCarte: [
              { name: "Mojarra frita", price: 24000, detail: "Con patacón y ensalada" },
              { name: "Churrasco", price: 28000, detail: "Con papa a la francesa y ensalada" },
              { name: "Pechuga a la plancha", price: 19000, detail: "Con arroz y ensalada" }
            ],
            note: "Domicilio: $3.000",
            footer: "¿Qué desea pedir?"
          }
        },
        { from: "customer", type: "text", text: "Un churrasco y un almuerzo con pollo guisado.", time: "12:41", pauseMs: 1400 },
        { from: "business", origin: "agent", type: "text", text: "Listo: 1 churrasco ($28.000) y 1 almuerzo con pollo guisado ($14.000). Total: **$42.000**. ¿Se lo llevamos o pasa a recogerlo?", time: "12:42", typingMs: 1800 },
        { from: "customer", type: "text", text: "Que me lo lleven.", time: "12:42", pauseMs: 900 },
        { from: "business", origin: "agent", type: "text", text: "Perfecto. ¿A nombre de quién dejamos el pedido y cuál es la dirección?", time: "12:43", typingMs: 1400 },
        { from: "customer", type: "text", text: "Andrea Ruiz, Calle 18 #7-45, casa 2.", time: "12:43", pauseMs: 1200 },
        { from: "business", origin: "agent", type: "text", text: "Gracias, Andrea. Resumen: 1 churrasco ($28.000) + 1 almuerzo ($14.000) + domicilio ($3.000) = **$45.000**. ¿Cómo desea pagar?", time: "12:43", typingMs: 1800, buttons: paymentButtons("Efectivo al recibir") },
        { from: "customer", type: "button-reply", buttonId: "bancolombia", text: "Bancolombia", time: "12:44", pauseMs: 1400 },
        { from: "business", origin: "agent", type: "text", text: "Puede transferir $45.000 a la cuenta de ahorros Bancolombia 000-000000-00, a nombre de Comedor Doña Rosa. Cuando lo haga, por favor envíenos la captura.", time: "12:44", typingMs: 1800 },
        {
          from: "customer", type: "image", time: "12:45", pauseMs: 1500,
          alt: "Comprobante de pago de ejemplo",
          image: { kind: "payment-receipt", title: "Comprobante de transferencia (ejemplo)", amount: 45000, rows: [{ label: "Pagado a", value: "Comedor Doña Rosa" }, { label: "Fecha", value: "Hoy, 12:45 p. m." }, { label: "Referencia", value: "M000000" }], note: "Imagen ficticia y genérica, sin logos, colores ni diseño de ninguna entidad." }
        },
        { from: "business", origin: "agent", type: "text", text: "Recibimos su comprobante, gracias. Su pedido #16 ya está en preparación; le avisamos cuando salga.", time: "12:45", typingMs: 1800 }
      ]
    },

    // 8. Owner checks today's orders so far: report only, no actions (PIN postponed, not shown).
    {
      id: "orders-so-far",
      title: "El dueño consulta los pedidos",
      summary: "Ve los pedidos del día y los medios de pago, y exporta a Excel.",
      mode: "admin",
      business: BUSINESS,
      messages: [
        { from: "owner", type: "text", text: "Pedidos.", time: "12:50", pauseMs: 900 },
        {
          from: "business", origin: "agent", type: "orders-card", time: "12:51", typingMs: 1600, readMs: 7000,
          orders: {
            title: "Pedidos de hoy",
            asOf: "12:50",
            groups: [
              { status: "preparing", label: "En preparación", orders: [
                { number: 16, customer: "Andrea Ruiz", detail: "Domicilio, Bancolombia" },
                { number: 15, customer: "Marta Gómez", detail: "Recoger a la 1:00 p. m., efectivo" }
              ] },
              { status: "on-the-way", label: "En camino", orders: [
                { number: 14, customer: "Carlos Pérez", detail: "Domicilio, Nequi" }
              ] },
              { status: "delivered", label: "Entregados", orders: [
                { number: 13, customer: "Luis Rojas", detail: "Domicilio, efectivo cobrado" }
              ] }
            ],
            summary: {
              byPayment: [
                { label: "Nequi (comprobantes)", amount: 31000 },
                { label: "Bancolombia (comprobantes)", amount: 45000 },
                { label: "Efectivo de domiciliarios", amount: 31000 },
                { label: "Efectivo en el local, por cobrar", amount: 14000 }
              ],
              total: 121000,
              delivery: 3,
              pickup: 1,
              deliveryFees: 9000,
              courierCash: [{ name: "Jorge", amount: 31000 }]
            },
            note: "El cierre completo del día sale al escribir \"Cierre\"."
          }
        },
        { from: "owner", type: "text", text: "Exportar.", time: "12:52", pauseMs: 1400 },
        {
          from: "business", origin: "agent", type: "text", text: "¿Qué periodo desea exportar?", time: "12:52", typingMs: 1200,
          buttons: [
            { id: "today", title: "Hoy" },
            { id: "week", title: "Esta semana" },
            { id: "month", title: "Este mes" }
          ]
        },
        { from: "owner", type: "button-reply", buttonId: "today", text: "Hoy", time: "12:52", pauseMs: 1400 },
        {
          from: "business", origin: "agent", type: "document", time: "12:52", typingMs: 1600,
          document: { fileName: "pedidos-2026-12-23.xlsx", kindLabel: "Hoja de cálculo", size: "8 KB" },
          text: "Pedidos de hoy hasta las 12:52: cliente, productos, entrega, forma de pago y valor de cada pedido."
        }
      ]
    },

    // 9. Courier delivers and collects cash (courier mode: authorized courier number). One tap notifies the customer; another confirms payment.
    {
      id: "courier-delivery",
      title: "El domiciliario entrega y cobra",
      summary: "Recibe el pedido, avisa que salió y confirma que cobró.",
      mode: "courier",
      business: BUSINESS,
      messages: [
        {
          from: "business", origin: "agent", type: "order-card", time: "12:25", typingMs: 1200,
          order: {
            heading: "Pedido para entregar",
            number: 13,
            customer: "Luis Rojas",
            items: ["2 almuerzos con carne asada"],
            modality: "delivery",
            address: "Calle 22 #11-08",
            total: 31000,
            payment: "Cobrar en efectivo: $31.000"
          },
          buttons: [{ id: "picked-up-13", title: "Salí con el pedido" }]
        },
        { from: "courier", type: "button-reply", buttonId: "picked-up-13", text: "Salí con el pedido", time: "12:27", pauseMs: 1600 },
        {
          from: "business", origin: "agent", type: "text", text: "Listo. Le avisé a Luis que su pedido va en camino. Cuando lo entregue, toque un botón.", time: "12:27", typingMs: 1400,
          buttons: [
            { id: "delivered-13", title: "Entregado y cobrado" },
            { id: "problem-13", title: "Hubo un problema" }
          ]
        },
        { from: "courier", type: "button-reply", buttonId: "delivered-13", text: "Entregado y cobrado", time: "12:38", pauseMs: 1800 },
        { from: "business", origin: "agent", type: "text", text: "Gracias, Jorge. Pedido #13 entregado y cobrado: $31.000 en efectivo.", time: "12:38", typingMs: 1400 }
      ]
    },

    // 10. Courier assignment (admin mode). Automatic when a courier is free (the owner is only informed);
    //     when nobody is free, the owner picks who takes it next from a WhatsApp list. Courier status comes from the courier's buttons.
    {
      id: "assign-courier",
      title: "Asignación de domiciliario",
      summary: "Los pedidos van solos al domiciliario libre; si no hay, el dueño elige.",
      mode: "admin",
      business: BUSINESS,
      messages: [
        {
          from: "business", origin: "agent", type: "order-card", time: "13:05", typingMs: 1200, readMs: 2500,
          order: {
            number: 17,
            customer: "Sofía Castro",
            items: ["1 almuerzo con pollo guisado"],
            modality: "delivery",
            address: "Cra 12 #25-14, apto 502",
            total: 17000,
            payment: "Efectivo al recibir",
            footer: "Lo asigné a Pedro, que estaba disponible. Ya le envié la dirección y el valor a cobrar."
          }
        },
        {
          from: "business", origin: "agent", type: "order-card", time: "13:12", typingMs: 1200,
          order: {
            number: 18,
            customer: "Diego Moreno",
            items: ["2 almuerzos con carne asada"],
            modality: "delivery",
            address: "Calle 30 #9-21",
            total: 31000,
            payment: "Nequi, comprobante recibido",
            footer: "Ningún domiciliario está libre. ¿Quién lo lleva en su próxima salida?"
          },
          list: {
            button: "Elegir domiciliario",
            title: "Elija un domiciliario",
            rows: [
              { id: "jorge", title: "Jorge", description: "En ruta con el pedido #16" },
              { id: "pedro", title: "Pedro", description: "En ruta con el pedido #17" }
            ]
          }
        },
        { from: "owner", type: "list-reply", rowId: "jorge", text: "Jorge", time: "13:13", pauseMs: 3600 },
        { from: "business", origin: "agent", type: "text", text: "Listo. El pedido #18 queda para Jorge; se lo envío apenas marque entregado el #16.", time: "13:13", typingMs: 1500 }
      ]
    },

    // 11. A dish sells out (admin mode). Availability lives in the database (CLAUDE.md, decision 15):
    //     per-dish quota for WhatsApp, "Se acabó un plato" button on the order alert, "Falta en este pedido"
    //     safety net (the agent offers the customer a swap) and free text "volvió X".
    {
      id: "dish-sold-out",
      title: "Se acabó un plato",
      summary: "Marca un plato agotado desde el aviso y el agente le ofrece un cambio al cliente.",
      mode: "admin",
      business: BUSINESS,
      messages: [
        {
          from: "business", origin: "agent", type: "order-card", time: "13:20", typingMs: 1200, readMs: 2500,
          order: {
            number: 21,
            customer: "Laura Gómez",
            items: ["1 almuerzo con pescado frito"],
            modality: "delivery",
            address: "Calle 18 #7-40",
            total: 17000,
            payment: "Nequi, comprobante recibido",
            footer: "Quedan 2 porciones de pescado frito para WhatsApp."
          },
          buttons: [
            { id: "sold-out", title: "Se acabó un plato" },
            { id: "missing", title: "Falta en este pedido" }
          ]
        },
        { from: "owner", type: "button-reply", buttonId: "sold-out", text: "Se acabó un plato", time: "13:21", pauseMs: 1400 },
        {
          from: "business", origin: "agent", type: "text", text: "¿Qué plato se acabó?", time: "13:21", typingMs: 1000,
          list: {
            button: "Ver platos",
            title: "Platos de hoy",
            rows: [
              { id: "ajiaco", title: "Ajiaco", description: "Sopa del almuerzo" },
              { id: "pollo-guisado", title: "Pollo guisado", description: "Sin cupo" },
              { id: "carne-asada", title: "Carne asada", description: "Sin cupo" },
              { id: "pescado-frito", title: "Pescado frito", description: "Quedan 2 por WhatsApp" }
            ]
          }
        },
        { from: "owner", type: "list-reply", rowId: "pescado-frito", text: "Pescado frito", time: "13:21", pauseMs: 3200 },
        {
          from: "business", origin: "agent", type: "text", text: "Listo, marqué **pescado frito** como agotado y ya no lo ofrezco. El pedido #21 de Laura lleva pescado frito: ¿alcanza para ese pedido?", time: "13:21", typingMs: 1600,
          buttons: [
            { id: "enough", title: "Sí, alcanza" },
            { id: "not-enough", title: "No alcanza" },
            { id: "undo", title: "Deshacer" }
          ]
        },
        { from: "owner", type: "button-reply", buttonId: "not-enough", text: "No alcanza", time: "13:22", pauseMs: 1400 },
        { from: "business", origin: "agent", type: "text", text: "Le escribo a Laura para ofrecerle pollo guisado o carne asada. Le aviso cuando elija.", time: "13:22", typingMs: 1400 },
        { from: "business", origin: "agent", type: "text", text: "Laura cambió a **carne asada**. Pedido #21 actualizado: 1 almuerzo con carne asada, **$17.000**; el total no cambia.", time: "13:24", typingMs: 1800 },
        { from: "owner", type: "text", text: "Volvió el pescado, hay 5 más.", time: "14:05", pauseMs: 1600 },
        { from: "business", origin: "agent", type: "text", text: "Listo: **pescado frito** disponible otra vez, 5 porciones por WhatsApp.", time: "14:05", typingMs: 1400 }
      ]
    },

    // 12. The customer changes their mind before confirming: the agent closes politely, no owner alert.
    {
      id: "customer-cancels",
      title: "El cliente cambia de opinión",
      summary: "Pide, ve el total y decide no pedir; el agente cierra sin insistir.",
      mode: "customer",
      business: BUSINESS,
      messages: [
        { from: "customer", type: "text", text: "Buenas tardes.", time: "13:20", pauseMs: 800 },
        Object.assign({}, GREETING, { time: "13:20" }),
        { from: "customer", type: "text", text: "¿Cuánto vale el almuerzo a domicilio?", time: "13:20", pauseMs: 1000 },
        { from: "business", origin: "agent", type: "text", text: "El almuerzo está a $14.000 y el domicilio a $3.000. Hoy hay pollo guisado, carne asada o pescado frito. ¿Qué desea?", time: "13:21", typingMs: 1600 },
        { from: "customer", type: "text", text: "Un pollo guisado.", time: "13:21", pauseMs: 900 },
        { from: "business", origin: "agent", type: "text", text: "Listo: 1 almuerzo con pollo guisado ($14.000) + domicilio ($3.000) = **$17.000**. ¿A nombre de quién y cuál es la dirección?", time: "13:21", typingMs: 1600 },
        { from: "customer", type: "text", text: "Mejor lo dejo para otro día, gracias.", time: "13:22", pauseMs: 1300 },
        { from: "business", origin: "agent", type: "text", text: "Listo, no hay problema. Si más tarde desea pedir, aquí estamos.", time: "13:22", typingMs: 1300 }
      ]
    },

    // 13. The customer stops answering: one reminder after 15 minutes, with buttons; the order resumes.
    //     Without an answer, the draft would expire silently at the lunch closing time.
    {
      id: "unfinished-order",
      title: "Pedido sin terminar",
      summary: "Deja de responder; a los 15 minutos el agente le recuerda una vez y el pedido sigue.",
      mode: "customer",
      business: BUSINESS,
      messages: [
        { from: "customer", type: "text", text: "Buenas tardes.", time: "12:20", pauseMs: 800 },
        Object.assign({}, GREETING, { time: "12:20" }),
        { from: "customer", type: "text", text: "Un almuerzo con pollo guisado, para domicilio.", time: "12:20", pauseMs: 1000 },
        { from: "business", origin: "agent", type: "text", text: "Listo: 1 almuerzo con pollo guisado. ¿A nombre de quién y cuál es la dirección? El domicilio cuesta $3.000.", time: "12:21", typingMs: 1500, readMs: 2600 },
        {
          from: "business", origin: "agent", type: "text", text: "¿Seguimos con su pedido? 1 almuerzo con pollo guisado + domicilio = **$17.000**. Solo me falta su nombre y la dirección.", time: "12:36", typingMs: 1200,
          buttons: [{ id: "continue", title: "Sí, continuar" }, { id: "cancel", title: "Cancelar" }]
        },
        { from: "customer", type: "button-reply", buttonId: "continue", text: "Sí, continuar", time: "12:40", pauseMs: 2000 },
        { from: "business", origin: "agent", type: "text", text: "Perfecto. ¿A nombre de quién y cuál es la dirección?", time: "12:40", typingMs: 1100 },
        { from: "customer", type: "text", text: "Juliana Mora, Calle 15 #8-33.", time: "12:41", pauseMs: 1200 },
        { from: "business", origin: "agent", type: "text", text: "Gracias, Juliana. Resumen: 1 almuerzo ($14.000) + domicilio ($3.000) = **$17.000**. ¿Cómo desea pagar?", time: "12:41", typingMs: 1500, buttons: paymentButtons("Efectivo al recibir") }
      ]
    },

    // 14. The cashier (authorized "caja" number) receives each confirmed order as a ticket PDF to print on a
    //     thermal printer from the phone, and passes it to the kitchen as today. "Listo" notifies the customer
    //     (pickup) or hands the order to a free courier (delivery). See CLAUDE.md, decision 18.
    {
      id: "cashier-tickets",
      title: "La caja recibe las comandas",
      summary: "Cada pedido llega como comanda para imprimir; con Listo se avisa al cliente o al domiciliario.",
      mode: "cashier",
      business: BUSINESS,
      messages: [
        {
          from: "business", origin: "agent", type: "document", time: "13:20", typingMs: 1000, readMs: 2200,
          document: {
            fileName: "comanda-21.pdf", kindLabel: "PDF para impresora de tickets", size: "1 página", icon: "pdf",
            preview: ["**COMANDA #21**", "13:20  DOMICILIO", "--------------------", "1 almuerzo pollo guisado", "1 almuerzo carne asada", "  sin ensalada", "--------------------", "Pago: Nequi (comprobante)"]
          },
          text: "Pedido #21, domicilio. Imprímalo y páselo a la cocina.",
          buttons: [{ id: "ready-21", title: "Listo" }]
        },
        {
          from: "business", origin: "agent", type: "document", time: "13:22", typingMs: 1000, readMs: 2200,
          document: {
            fileName: "comanda-22.pdf", kindLabel: "PDF para impresora de tickets", size: "1 página", icon: "pdf",
            preview: ["**COMANDA #22**", "13:22  RECOGER: ANDRÉS", "--------------------", "1 almuerzo carne asada", "--------------------", "Pago: efectivo en el local"]
          },
          text: "Pedido #22, para recoger. Imprímalo y páselo a la cocina.",
          buttons: [{ id: "ready-22", title: "Listo" }]
        },
        { from: "cashier", type: "button-reply", buttonId: "ready-22", text: "Listo", time: "13:34", pauseMs: 1800 },
        { from: "business", origin: "agent", type: "text", text: "Listo. Le avisé a Andrés que su pedido #22 está listo para recoger.", time: "13:34", typingMs: 1200 },
        { from: "cashier", type: "text", text: "Listo el 21.", time: "13:38", pauseMs: 1500 },
        { from: "business", origin: "agent", type: "text", text: "Listo. Le pasé el pedido #21 a Pedro, que estaba disponible.", time: "13:38", typingMs: 1200 }
      ]
    }
  ];

  // Multi-actor stories for actors.html: chats side by side (customer, owner, cashier, courier); only the
  // lanes a story uses are shown (up to four fit a laptop screen).
  // Each story has build(options) -> { lanes, steps }. Options: payment ("nequi" | "bancolombia" | "cash")
  // for stories that list "payments", and modality ("delivery" | "pickup") for stories that list
  // "modalities". Each step goes to one lane; "together: true" starts it at the same
  // time as the previous step. Message fields are the same as in SCENARIOS.
  var PAYMENTS = {
    nequi: { label: "Nequi", transfer: true, instructions: "Puede enviar $17.000 al Nequi 300 000 0000, a nombre de Comedor Doña Rosa. Cuando lo haga, por favor envíenos la captura." },
    bancolombia: { label: "Bancolombia", transfer: true, instructions: "Puede transferir $17.000 a la cuenta de ahorros Bancolombia 000-000000-00, a nombre de Comedor Doña Rosa. Cuando lo haga, por favor envíenos la captura." },
    cash: { label: "Efectivo", transfer: false }
  };

  function receiptImage(amount, time) {
    return {
      from: "customer", type: "image", time: time, pauseMs: 1500,
      alt: "Comprobante de pago de ejemplo",
      image: { kind: "payment-receipt", title: "Comprobante de transferencia (ejemplo)", amount: amount, rows: [{ label: "Pagado a", value: "Comedor Doña Rosa" }, { label: "Fecha", value: "Hoy, " + time + " p. m." }, { label: "Referencia", value: "M000000" }], note: "Imagen ficticia y genérica, sin logos, colores ni diseño de ninguna entidad." }
    };
  }

  var LANES_ALL = {
    customer: { label: "Cliente: Sofía", mode: "customer", business: BUSINESS, startTime: "13:02" },
    owner: { label: "Dueño del negocio", mode: "admin", business: BUSINESS, startTime: "13:02" },
    cashier: { label: "Caja", mode: "cashier", business: BUSINESS, startTime: "13:02" },
    courier: { label: "Domiciliario: Pedro", mode: "courier", business: BUSINESS, startTime: "13:02" }
  };

  // One delivery order from start to finish; the payment method changes what each actor sees.
  function fullOrder(options) {
    var key = (options && options.payment) || "nequi";
    var pay = PAYMENTS[key] || PAYMENTS.nequi;
    if (options && options.modality === "pickup") return fullOrderPickup(key, pay);
    var c = function (m) { return { lane: "customer", message: m }; };
    var steps = [
      c({ from: "customer", type: "text", text: "Buenas tardes.", time: "13:02", pauseMs: 800 }),
      c(Object.assign({}, GREETING, { time: "13:02" })),
      c({ from: "customer", type: "text", text: "Un almuerzo con pollo guisado, para domicilio.", time: "13:03", pauseMs: 1000 }),
      c({ from: "business", origin: "agent", type: "text", text: "Listo: 1 almuerzo con pollo guisado. ¿A nombre de quién y cuál es la dirección? El domicilio cuesta $3.000.", time: "13:03", typingMs: 1500 }),
      c({ from: "customer", type: "text", text: "Sofía Castro, Cra 12 #25-14, apto 502.", time: "13:04", pauseMs: 1100 }),
      c({ from: "business", origin: "agent", type: "text", text: "Gracias, Sofía. Resumen: 1 almuerzo ($14.000) + domicilio ($3.000) = **$17.000**. ¿Cómo desea pagar?", time: "13:04", typingMs: 1600, buttons: paymentButtons("Efectivo al recibir") })
    ];
    if (pay.transfer) {
      steps.push(
        c({ from: "customer", type: "button-reply", buttonId: key, text: pay.label, time: "13:04", pauseMs: 1400 }),
        c({ from: "business", origin: "agent", type: "text", text: pay.instructions, time: "13:04", typingMs: 1600 }),
        c(receiptImage(17000, "13:05")),
        c({ from: "business", origin: "agent", type: "text", text: "Recibimos su comprobante, gracias. Su pedido #17 ya está en preparación; le avisamos cuando salga.", time: "13:05", typingMs: 1500 })
      );
    } else {
      steps.push(
        c({ from: "customer", type: "button-reply", buttonId: "cash", text: "Efectivo al recibir", time: "13:04", pauseMs: 1400 }),
        c({ from: "business", origin: "agent", type: "text", text: "Listo. Su pedido #17 ya está en preparación; lo paga en efectivo al recibirlo. Le avisamos cuando salga.", time: "13:05", typingMs: 1500 })
      );
    }
    var order = {
      number: 17,
      customer: "Sofía Castro",
      items: ["1 almuerzo con pollo guisado"],
      modality: "delivery",
      address: "Cra 12 #25-14, apto 502",
      total: 17000
    };
    steps.push(
      // The confirmed order reaches the cashier as a ticket to print (decision 18).
      {
        lane: "cashier",
        message: {
          from: "business", origin: "agent", type: "document", time: "13:05", typingMs: 1000, readMs: 2200,
          document: {
            fileName: "comanda-17.pdf", kindLabel: "PDF para impresora de tickets", size: "1 página", icon: "pdf",
            preview: ["**COMANDA #17**", "13:05  DOMICILIO", "--------------------", "1 almuerzo pollo guisado", "--------------------"].concat(
              pay.transfer ? ["Pago: " + pay.label, "  con comprobante"] : ["Cobrar: $17.000", "  en efectivo"]
            )
          },
          text: "Pedido #17, domicilio. Imprímalo y páselo a la cocina.",
          buttons: [{ id: "ready-17", title: "Listo" }]
        }
      },
      { lane: "cashier", message: { from: "cashier", type: "button-reply", buttonId: "ready-17", text: "Listo", time: "13:14", pauseMs: 1800 } },
      { lane: "cashier", message: { from: "business", origin: "agent", type: "text", text: "Listo. Le pasé el pedido #17 a Pedro, que estaba disponible.", time: "13:14", typingMs: 1200 } },
      {
        lane: "courier", together: true,
        message: {
          from: "business", origin: "agent", type: "order-card", time: "13:14", typingMs: 1000, readMs: 2000,
          order: Object.assign({}, order, {
            heading: "Pedido para entregar",
            payment: pay.transfer ? "transferencia por " + pay.label + ". **No cobrar.**" : "Cobrar en efectivo: $17.000"
          }),
          buttons: [{ id: "picked-up-17", title: "Salí con el pedido" }]
        }
      },
      { lane: "courier", message: { from: "courier", type: "button-reply", buttonId: "picked-up-17", text: "Salí con el pedido", time: "13:15", pauseMs: 1600 } },
      {
        lane: "courier",
        message: {
          from: "business", origin: "agent", type: "text", text: "Listo. Le avisé a Sofía que su pedido va en camino. Cuando lo entregue, toque un botón.", time: "13:15", typingMs: 1300,
          buttons: [
            pay.transfer ? { id: "delivered-17", title: "Entregado" } : { id: "delivered-17", title: "Entregado y cobrado" },
            { id: "problem-17", title: "Hubo un problema" }
          ]
        }
      },
      {
        lane: "customer", together: true,
        message: { from: "business", origin: "agent", type: "text", text: pay.transfer ? "Su pedido #17 va en camino." : "Su pedido #17 va en camino. Tenga listos $17.000 en efectivo, por favor.", time: "13:15", typingMs: 1300 }
      },
      { lane: "courier", message: { from: "courier", type: "button-reply", buttonId: "delivered-17", text: pay.transfer ? "Entregado" : "Entregado y cobrado", time: "13:27", pauseMs: 1800 } },
      { lane: "courier", message: { from: "business", origin: "agent", type: "text", text: pay.transfer ? "Gracias, Pedro. Pedido #17 entregado." : "Gracias, Pedro. Pedido #17 entregado y cobrado: $17.000 en efectivo.", time: "13:27", typingMs: 1300 } },
      {
        lane: "customer", together: true,
        message: { from: "business", origin: "agent", type: "text", text: pay.transfer ? "Su pedido #17 fue entregado. ¡Gracias por su compra y buen provecho!" : "Su pedido #17 fue entregado; recibimos $17.000 en efectivo. ¡Gracias por su compra y buen provecho!", time: "13:27", typingMs: 1300 }
      },
      { lane: "owner", message: { from: "owner", type: "text", text: "¿Cómo va el 17?", time: "13:30", pauseMs: 1200 } },
      {
        lane: "owner",
        message: {
          from: "business", origin: "agent", type: "text",
          text: pay.transfer
            ? "El pedido #17 de Sofía se entregó a las 13:27. Pago: " + pay.label + ", comprobante recibido."
            : "El pedido #17 de Sofía se entregó a las 13:27. Pedro cobró $17.000 en efectivo.",
          time: "13:30", typingMs: 1400
        }
      }
    );
    return { lanes: LANES_ALL, steps: steps };
  }

  // The same order picked up at the counter: no courier; the cashier hands it over and confirms.
  function fullOrderPickup(key, pay) {
    var c = function (m) { return { lane: "customer", message: m }; };
    var steps = [
      c({ from: "customer", type: "text", text: "Buenas tardes.", time: "13:02", pauseMs: 800 }),
      c(Object.assign({}, GREETING, { time: "13:02" })),
      c({ from: "customer", type: "text", text: "Un almuerzo con pollo guisado, para recoger.", time: "13:03", pauseMs: 1000 }),
      c({ from: "business", origin: "agent", type: "text", text: "Listo: 1 almuerzo con pollo guisado, $14.000, para recoger. ¿A nombre de quién lo dejamos?", time: "13:03", typingMs: 1500 }),
      c({ from: "customer", type: "text", text: "Sofía Castro.", time: "13:04", pauseMs: 900 }),
      c({ from: "business", origin: "agent", type: "text", text: "Gracias, Sofía. Total: **$14.000**. ¿Cómo desea pagar?", time: "13:04", typingMs: 1300, buttons: paymentButtons("Efectivo al recoger") })
    ];
    if (pay.transfer) {
      steps.push(
        c({ from: "customer", type: "button-reply", buttonId: key, text: pay.label, time: "13:04", pauseMs: 1400 }),
        c({ from: "business", origin: "agent", type: "text", text: pay.instructions.replace("$17.000", "$14.000"), time: "13:04", typingMs: 1600 }),
        c(receiptImage(14000, "13:05")),
        c({ from: "business", origin: "agent", type: "text", text: "Recibimos su comprobante, gracias. Su pedido #17 ya está en preparación; le avisamos cuando esté listo para recoger.", time: "13:05", typingMs: 1500 })
      );
    } else {
      steps.push(
        c({ from: "customer", type: "button-reply", buttonId: "cash", text: "Efectivo al recoger", time: "13:04", pauseMs: 1400 }),
        c({ from: "business", origin: "agent", type: "text", text: "Listo. Su pedido #17 ya está en preparación; lo paga al recogerlo. Le avisamos cuando esté listo.", time: "13:05", typingMs: 1500 })
      );
    }
    var done = pay.transfer ? "Entregado" : "Entregado y cobrado";
    steps.push(
      on("cashier", {
        from: "business", origin: "agent", type: "document", time: "13:05", typingMs: 1000, readMs: 2200,
        document: {
          fileName: "comanda-17.pdf", kindLabel: "PDF para impresora de tickets", size: "1 página", icon: "pdf",
          preview: ["**COMANDA #17**", "13:05  RECOGER: SOFÍA", "--------------------", "1 almuerzo pollo guisado", "--------------------"].concat(
            pay.transfer ? ["Pago: " + pay.label, "  con comprobante"] : ["Cobrar: $14.000", "  al recoger"]
          )
        },
        text: "Pedido #17, para recoger. Imprímalo y páselo a la cocina.",
        buttons: [{ id: "ready-17", title: "Listo" }]
      }),
      on("cashier", { from: "cashier", type: "button-reply", buttonId: "ready-17", text: "Listo", time: "13:14", pauseMs: 1800 }),
      on("cashier", {
        from: "business", origin: "agent", type: "text", text: "Listo. Le avisé a Sofía que su pedido #17 está listo para recoger. Cuando se lo entregue, toque el botón.", time: "13:14", typingMs: 1300,
        buttons: [{ id: "delivered-17", title: done }]
      }),
      on("customer", { from: "business", origin: "agent", type: "text", text: pay.transfer ? "Su pedido #17 está listo. Puede pasar a recogerlo cuando quiera." : "Su pedido #17 está listo. Puede pasar a recogerlo; lo paga en el local: $14.000.", time: "13:14", typingMs: 1300 }, true),
      on("customer", { from: "customer", type: "text", text: "Voy para allá, gracias.", time: "13:15", pauseMs: 1200 }),
      on("cashier", { from: "cashier", type: "button-reply", buttonId: "delivered-17", text: done, time: "13:22", pauseMs: 2000 }),
      on("cashier", { from: "business", origin: "agent", type: "text", text: pay.transfer ? "Gracias. Pedido #17 entregado." : "Gracias. Pedido #17 entregado y cobrado: $14.000 en efectivo.", time: "13:22", typingMs: 1200 }),
      on("customer", { from: "business", origin: "agent", type: "text", text: pay.transfer ? "Su pedido #17 fue entregado. ¡Gracias por su compra y buen provecho!" : "Su pedido #17 fue entregado; recibimos $14.000 en efectivo. ¡Gracias por su compra y buen provecho!", time: "13:22", typingMs: 1200 }, true),
      on("owner", { from: "owner", type: "text", text: "¿Cómo va el 17?", time: "13:30", pauseMs: 1200 }),
      on("owner", {
        from: "business", origin: "agent", type: "text",
        text: pay.transfer
          ? "Sofía recogió el pedido #17 a las 13:22. Pago: " + pay.label + ", comprobante recibido."
          : "Sofía recogió el pedido #17 a las 13:22 y lo pagó en la caja: $14.000 en efectivo.",
        time: "13:30", typingMs: 1400
      })
    );
    return { lanes: LANES_ALL, steps: steps };
  }

  function scenarioMessage(id, index, changes) {
    var sc = window.SCENARIOS.filter(function (x) { return x.id === id; })[0];
    return Object.assign({}, sc.messages[index], changes || {});
  }
  function lanes(customerName, startTimes) {
    return {
      customer: Object.assign({}, LANES_ALL.customer, { label: "Cliente: " + customerName, startTime: startTimes.customer }),
      owner: Object.assign({}, LANES_ALL.owner, { startTime: startTimes.owner }),
      cashier: Object.assign({}, LANES_ALL.cashier, { startTime: startTimes.cashier || startTimes.owner }),
      courier: Object.assign({}, LANES_ALL.courier, { startTime: startTimes.courier || startTimes.owner })
    };
  }
  function on(lane, message, together) { return together ? { lane: lane, together: true, message: message } : { lane: lane, message: message }; }

  // A. One day: the owner publishes the menu, a customer orders from it, the day closes.
  function menuToClose() {
    return {
      lanes: lanes("Andrés", { owner: "10:45", customer: "12:10" }),
      steps: [
        on("owner", scenarioMessage("owner-uploads-menu", 0)),
        on("owner", scenarioMessage("owner-uploads-menu", 1)),
        on("owner", { from: "owner", type: "text", text: "Sí.", time: "10:46", pauseMs: 1000 }),
        on("owner", { from: "business", origin: "agent", type: "text", text: "Menú del día publicado; lo ofrezco hasta las 2:30, como siempre.", time: "10:46", typingMs: 1400 }),
        on("customer", { from: "customer", type: "text", text: "Buenas tardes, ¿qué hay de almuerzo hoy?", time: "12:10", pauseMs: 1000 }),
        on("customer", Object.assign({}, GREETING, { time: "12:10" })),
        on("customer", { from: "business", origin: "agent", type: "text", text: "Hoy el almuerzo está a $14.000: sopa de ajiaco, arroz, ensalada y jugo. Secos: pollo guisado, carne asada o pescado frito. ¿Qué desea?", time: "12:10", typingMs: 1700 }),
        on("customer", { from: "customer", type: "text", text: "Un almuerzo con carne asada, para recoger.", time: "12:11", pauseMs: 1100 }),
        on("customer", { from: "business", origin: "agent", type: "text", text: "Listo: 1 almuerzo con carne asada, $14.000, para recoger. ¿A nombre de quién lo dejamos?", time: "12:11", typingMs: 1500 }),
        on("customer", { from: "customer", type: "text", text: "Andrés Gil.", time: "12:11", pauseMs: 900 }),
        on("customer", { from: "business", origin: "agent", type: "text", text: "Gracias, Andrés. ¿Cómo desea pagar?", time: "12:11", typingMs: 1200, buttons: paymentButtons("Efectivo al recoger") }),
        on("customer", { from: "customer", type: "button-reply", buttonId: "cash", text: "Efectivo al recoger", time: "12:12", pauseMs: 1400 }),
        on("customer", { from: "business", origin: "agent", type: "text", text: "Listo, Andrés. Su pedido #9 estará listo en 15 minutos; lo paga al recogerlo.", time: "12:12", typingMs: 1400 }),
        on("owner", {
          from: "business", origin: "agent", type: "order-card", time: "12:12", typingMs: 1000, readMs: 1800,
          order: { number: 9, customer: "Andrés Gil", items: ["1 almuerzo con carne asada"], modality: "pickup", total: 14000, payment: "Efectivo en el local" }
        }, true),
        on("owner", { from: "owner", type: "text", text: "Cierre.", time: "15:30", pauseMs: 1400 }),
        on("owner", scenarioMessage("order-alert-and-close", 2, { readMs: 3500 }))
      ]
    };
  }

  // B. The owner says a dish ran out while a customer is ordering it; the agent offers a swap.
  function liveSoldOut() {
    return {
      lanes: lanes("Mónica", { owner: "12:50", customer: "12:50" }),
      steps: [
        on("customer", { from: "customer", type: "text", text: "¿Todavía hay pescado frito?", time: "12:50", pauseMs: 900 }),
        on("customer", { from: "business", origin: "agent", type: "text", text: "Sí, hoy hay pescado frito. ¿Cuántos almuerzos desea?", time: "12:50", typingMs: 1300 }),
        on("customer", { from: "customer", type: "text", text: "Dos, para domicilio.", time: "12:51", pauseMs: 1000 }),
        on("owner", { from: "owner", type: "text", text: "Se acabó el pescado.", time: "12:51", pauseMs: 900 }),
        on("owner", {
          from: "business", origin: "agent", type: "text", text: "Listo, marqué **pescado frito** como agotado y ya no lo ofrezco. Hay un cliente pidiéndolo en este momento; le ofrezco otro plato.", time: "12:51", typingMs: 1500,
          buttons: [{ id: "undo", title: "Deshacer" }]
        }),
        on("customer", {
          from: "business", origin: "agent", type: "text", text: "Disculpe, el pescado frito se acabó hace un momento. ¿Se los cambio por pollo guisado o carne asada?", time: "12:51", typingMs: 1500,
          buttons: [{ id: "chicken", title: "Pollo guisado" }, { id: "beef", title: "Carne asada" }, { id: "cancel", title: "Cancelar" }]
        }),
        on("customer", { from: "customer", type: "button-reply", buttonId: "beef", text: "Carne asada", time: "12:52", pauseMs: 1400 }),
        on("customer", { from: "business", origin: "agent", type: "text", text: "Listo: 2 almuerzos con carne asada. ¿A nombre de quién y cuál es la dirección?", time: "12:52", typingMs: 1400 })
      ]
    };
  }

  // C. A complaint goes to the owner, who answers from his own chat and then hands back to the assistant.
  function humanHandoff() {
    var reply = "Hola Carlos, soy Rosa. Qué pena lo de ayer. Mañana le repongo su almuerzo, ¿le parece?";
    return {
      lanes: lanes("Carlos", { owner: "14:10", customer: "14:10" }),
      steps: [
        on("customer", { from: "customer", type: "text", text: "Mi almuerzo de ayer llegó frío y quiero que me lo reconozcan.", time: "14:10", pauseMs: 1300 }),
        on("customer", { from: "business", origin: "agent", type: "text", text: "Lamento lo ocurrido. Ya le paso su caso a Doña Rosa, que le responderá por este mismo chat.", time: "14:10", typingMs: 1600 }),
        on("owner", {
          from: "business", origin: "agent", type: "text", text: "**Un cliente necesita hablar con usted.**\nCarlos Pérez: «Mi almuerzo de ayer llegó frío y quiero que me lo reconozcan.»", time: "14:10", typingMs: 1000,
          buttons: [{ id: "take-over", title: "Lo atiendo yo" }]
        }),
        on("owner", { from: "owner", type: "button-reply", buttonId: "take-over", text: "Lo atiendo yo", time: "14:12", pauseMs: 1500 }),
        on("owner", { from: "business", origin: "agent", type: "text", text: "Lo que escriba aquí le llega a Carlos. Cuando termine, toque **Volver al asistente**.", time: "14:12", typingMs: 1200 }),
        on("owner", { from: "owner", type: "text", text: reply, time: "14:13", pauseMs: 1200 }),
        on("customer", { from: "business", origin: "human", type: "text", text: reply, time: "14:13", typingMs: 800 }),
        on("customer", { from: "customer", type: "text", text: "Listo, gracias.", time: "14:14", pauseMs: 1300 }),
        on("owner", {
          from: "business", origin: "agent", type: "text", text: "**Carlos:** Listo, gracias.", time: "14:14", typingMs: 700,
          buttons: [{ id: "hand-back", title: "Volver al asistente" }]
        }),
        on("owner", { from: "owner", type: "button-reply", buttonId: "hand-back", text: "Volver al asistente", time: "14:15", pauseMs: 1500 }),
        on("owner", { from: "business", origin: "agent", type: "text", text: "Listo, el asistente vuelve a atender a Carlos.", time: "14:15", typingMs: 1100 })
      ]
    };
  }

  // D. The customer does not answer: the courier reports it, the agent insists, and only then asks the owner.
  function deliveryProblem() {
    var deliveryButtons = [{ id: "delivered-19", title: "Entregado y cobrado" }, { id: "problem-19", title: "Hubo un problema" }];
    return {
      lanes: lanes("Andrea", { owner: "13:40", customer: "13:40", courier: "13:40" }),
      steps: [
        on("courier", {
          from: "business", origin: "agent", type: "order-card", time: "13:40", typingMs: 1000, readMs: 1800,
          order: { heading: "Pedido para entregar", number: 19, customer: "Andrea Ruiz", items: ["1 almuerzo con pollo guisado"], modality: "delivery", address: "Calle 40 #15-22", total: 17000, payment: "Cobrar en efectivo: $17.000" },
          buttons: [{ id: "picked-up-19", title: "Salí con el pedido" }]
        }),
        on("courier", { from: "courier", type: "button-reply", buttonId: "picked-up-19", text: "Salí con el pedido", time: "13:42", pauseMs: 1400 }),
        on("courier", { from: "business", origin: "agent", type: "text", text: "Listo. Le avisé a Andrea que su pedido va en camino. Cuando lo entregue, toque un botón.", time: "13:42", typingMs: 1200, buttons: deliveryButtons }),
        on("customer", { from: "business", origin: "agent", type: "text", text: "Su pedido #19 va en camino. Tenga listos $17.000 en efectivo, por favor.", time: "13:42", typingMs: 1200 }, true),
        on("courier", { from: "courier", type: "button-reply", buttonId: "problem-19", text: "Hubo un problema", time: "13:52", pauseMs: 1600 }),
        on("courier", {
          from: "business", origin: "agent", type: "text", text: "¿Qué pasó?", time: "13:52", typingMs: 900,
          buttons: [{ id: "no-answer", title: "No contesta" }, { id: "wrong-address", title: "Dirección errada" }, { id: "other", title: "Otro problema" }]
        }),
        on("courier", { from: "courier", type: "button-reply", buttonId: "no-answer", text: "No contesta", time: "13:52", pauseMs: 1300 }),
        on("courier", { from: "business", origin: "agent", type: "text", text: "Le escribo a Andrea. Espere 5 minutos en la dirección, por favor.", time: "13:52", typingMs: 1200 }),
        on("customer", { from: "business", origin: "agent", type: "text", text: "Pedro, su domiciliario, está en la puerta con su pedido #19. ¿Puede salir a recibirlo?", time: "13:52", typingMs: 1200 }, true),
        on("owner", {
          from: "business", origin: "agent", type: "text", text: "**Problema con el pedido #19.**\nAndrea Ruiz no contesta; Pedro lleva 5 minutos en Calle 40 #15-22.", time: "13:57", typingMs: 1200,
          buttons: [{ id: "wait-more", title: "Que espere 5 más" }, { id: "come-back", title: "Que regrese" }]
        }),
        on("owner", { from: "owner", type: "button-reply", buttonId: "wait-more", text: "Que espere 5 más", time: "13:58", pauseMs: 1500 }),
        on("courier", { from: "business", origin: "agent", type: "text", text: "Doña Rosa pide esperar 5 minutos más.", time: "13:58", typingMs: 1000 }),
        on("customer", { from: "customer", type: "text", text: "Ya bajo, disculpe.", time: "13:59", pauseMs: 1300 }),
        on("courier", { from: "business", origin: "agent", type: "text", text: "Andrea ya va a salir. Cuando lo entregue, toque un botón.", time: "13:59", typingMs: 1000, buttons: deliveryButtons }),
        on("courier", { from: "courier", type: "button-reply", buttonId: "delivered-19", text: "Entregado y cobrado", time: "14:01", pauseMs: 1600 }),
        on("courier", { from: "business", origin: "agent", type: "text", text: "Gracias, Pedro. Pedido #19 entregado y cobrado: $17.000 en efectivo.", time: "14:01", typingMs: 1100 }),
        on("customer", { from: "business", origin: "agent", type: "text", text: "Su pedido #19 fue entregado; recibimos $17.000 en efectivo. ¡Gracias por su compra y buen provecho!", time: "14:01", typingMs: 1100 }, true),
        on("owner", { from: "business", origin: "agent", type: "text", text: "Pedido #19 resuelto: entregado y cobrado.", time: "14:01", typingMs: 1000 })
      ]
    };
  }

  // E. A confirmed order is cancelled: the agent asks the owner, who decides; refunds are the owner's.
  function cancelConfirmed() {
    var order = { number: 17, customer: "Sofía Castro", items: ["1 almuerzo con pollo guisado"], modality: "delivery", address: "Cra 12 #25-14, apto 502", total: 17000 };
    return {
      lanes: lanes("Sofía", { owner: "13:05", customer: "13:05", courier: "13:05" }),
      steps: [
        on("customer", { from: "business", origin: "agent", type: "text", text: "Recibimos su comprobante, gracias. Su pedido #17 ya está en preparación; le avisamos cuando salga.", time: "13:05", typingMs: 0 }),
        on("owner", {
          from: "business", origin: "agent", type: "order-card", time: "13:05", typingMs: 0, readMs: 1600,
          order: Object.assign({}, order, { payment: "Nequi, comprobante recibido", footer: "Lo asigné a Pedro, que estaba disponible. Ya le envié la dirección." })
        }, true),
        on("courier", {
          from: "business", origin: "agent", type: "order-card", time: "13:05", typingMs: 0, readMs: 1600,
          order: Object.assign({}, order, { heading: "Pedido para entregar", payment: "transferencia por Nequi. **No cobrar.**" }),
          buttons: [{ id: "picked-up-17", title: "Salí con el pedido" }]
        }, true),
        on("customer", { from: "customer", type: "text", text: "Necesito cancelar mi pedido, me surgió un imprevisto.", time: "13:08", pauseMs: 1300 }),
        on("customer", { from: "business", origin: "agent", type: "text", text: "Le consulto a Doña Rosa si todavía se puede cancelar; ya le respondo.", time: "13:08", typingMs: 1300 }),
        on("owner", {
          from: "business", origin: "agent", type: "text", text: "**Sofía Castro pide cancelar el pedido #17.**\nPagó por Nequi: si lo cancela, hay que devolverle $17.000.", time: "13:08", typingMs: 1100,
          buttons: [{ id: "cancel-order", title: "Cancelar pedido" }, { id: "too-late", title: "Ya no se puede" }]
        }),
        on("owner", { from: "owner", type: "button-reply", buttonId: "cancel-order", text: "Cancelar pedido", time: "13:09", pauseMs: 1600 }),
        on("owner", { from: "business", origin: "agent", type: "text", text: "Listo, pedido #17 cancelado. Les avisé a Sofía y a Pedro. Recuerde devolverle $17.000 por Nequi.", time: "13:09", typingMs: 1300 }),
        on("courier", { from: "business", origin: "agent", type: "text", text: "Pedido #17 cancelado. No salga con él.", time: "13:09", typingMs: 900 }, true),
        on("customer", { from: "business", origin: "agent", type: "text", text: "Su pedido #17 quedó cancelado. Doña Rosa le confirmará la devolución de los $17.000 por este chat.", time: "13:09", typingMs: 1300 }),
        on("customer", { from: "customer", type: "text", text: "Gracias, qué pena.", time: "13:10", pauseMs: 1200 })
      ]
    };
  }

  window.STORIES = [
    { id: "full-order", title: "Un pedido de punta a punta", lead: "Un pedido completo, a domicilio o para recoger en el local: la caja imprime la comanda y avisa cuando está listo; el dueño solo pregunta cómo va.", modalities: [{ id: "delivery", label: "Domicilio" }, { id: "pickup", label: "Recoger en el local" }], payments: ["nequi", "bancolombia", "cash"], defaultPayment: "cash", build: fullOrder },
    { id: "menu-to-close", title: "Del menú al cierre", lead: "Un día de trabajo: el dueño publica el menú, un cliente pide con ese menú y en la tarde llega el cierre.", build: menuToClose },
    { id: "live-sold-out", title: "Se acabó el plato en vivo", lead: "El dueño avisa que se acabó un plato y el agente se lo cambia a un cliente que lo estaba pidiendo.", build: liveSoldOut },
    { id: "human-handoff-live", title: "Pasar a una persona", lead: "Un reclamo pasa del asistente al dueño, que responde desde su propio chat y luego se lo devuelve.", build: humanHandoff },
    { id: "cancel-confirmed", title: "Cancelar un pedido confirmado", lead: "El cliente pide cancelar un pedido ya pagado: el agente le pregunta al dueño, que decide y hace la devolución.", build: cancelConfirmed },
    { id: "delivery-problem", title: "Problema en la entrega", lead: "El cliente no contesta: el domiciliario avisa, el agente insiste y solo entonces le pregunta al dueño.", build: deliveryProblem }
  ];
  window.STORY_PAYMENTS = PAYMENTS;
})();
