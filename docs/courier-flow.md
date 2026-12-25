# Flujo del domiciliario

Cómo trabaja el domiciliario con Qinti. La demo lo muestra en el escenario `courier-delivery`. Desde el hito 7 existen en el código la tarjeta para entregar, "Salí con el pedido" y "Entregado y cobrado" (o "Entregado"), por ahora en el simulador; lo demás es diseño.

## 1. Alta (una vez)
- El domiciliario usa **su propio celular** con WhatsApp. No necesita el celular del dueño ni instalar nada.
- El dueño lo registra desde su chat de administrador, por ejemplo: "Agregar domiciliario Jorge 300 000 0001" (número ficticio).
- Desde ese momento el número queda autorizado como domiciliario (decisión 4: el agente reconoce el rol por el número).
- El domiciliario guarda el número del negocio en sus contactos.

## 2. Cómo sabe qué llevar
- Cuando la caja toca **Listo** en un pedido a domicilio (decisión 18), el agente le envía una tarjeta: número de pedido, nombre del cliente, dirección, productos y si cobra. El enlace al mapa queda para después.
- Botón opcional "Llamar al cliente". Por protección de datos (Ley 1581 de 2012) solo se comparte lo necesario para entregar, y el aviso de autorización del primer contacto debe mencionar que los datos se comparten con el domiciliario.
- **Un domiciliario:** todos los pedidos a domicilio le llegan a él.
- **Varios domiciliarios:** el código asigna el pedido al domiciliario activo con menos pedidos por entregar, y la caja recibe el aviso ("Le pasé el pedido #17 a Pedro, que estaba disponible"; decisión 18). Si nadie está libre, por ahora va igual al que tiene menos; queda para después que el dueño reciba una lista de WhatsApp ("Elegir domiciliario") con el estado de cada uno (en ruta con el pedido #N) y elija quién lo lleva en su próxima salida. El estado sale de los botones del domiciliario ("Salí con el pedido" lo pone en ruta; "Entregado y cobrado" lo deja disponible). Lo muestra el escenario `assign-courier`.
- La lista solo se puede enviar si el dueño escribió en las últimas 24 horas (normalmente sí, porque en la mañana envía el menú). Si no, primero va una plantilla con un botón y, al tocarlo, la lista.
- Alternativa para después: el primero que toque "Tomar pedido" se lo queda, sin que el dueño intervenga.

## 3. Cómo sabe si cobra
La tarjeta lo dice sin ambigüedad:
- "Cobrar en efectivo: $31.000", o
- "Pagado por Nequi. No cobrar."

Idea para después: cuando el cliente elige efectivo, el agente pregunta "¿Con cuánto va a pagar?" y la tarjeta dice "Lleve cambio de $50.000". Cuesta una pregunta más por pedido.

## 4. Durante y después de la entrega
- **"Salí con el pedido":** el agente avisa al cliente que su pedido va en camino.
- **"Entregado y cobrado":** el pedido queda pagado (efectivo) y entregado.
- **"Hubo un problema":** el agente pregunta qué pasó con botones (**No contesta**, **Dirección errada**, **Otro problema**). Con "No contesta", le escribe al cliente ("Pedro, su domiciliario, está en la puerta…") y le pide al domiciliario esperar 5 minutos. Solo si el cliente sigue sin responder avisa al dueño, con los botones **Que espere 5 más** y **Que regrese**; cuando se resuelve, le cuenta al dueño en una línea. Lo muestra la historia "Problema en la entrega" de `demo/chat/actors.html` (decisión 16 de `CLAUDE.md`).
- Al final del turno, el agente le envía su resumen ("Hoy cobró $150.000 en efectivo, en 9 pedidos"). El dueño ve lo mismo en "Pedidos" y en el cierre, para recibirle la plata.

## 5. Requisitos y costos (verificar antes del piloto)
- Smartphone con WhatsApp y datos.
- El primer aviso del día lo inicia el negocio: plantilla de utilidad, ≈ US$0,0008 por mensaje en Colombia. Mientras el domiciliario siga tocando botones, la ventana de 24 horas queda abierta y los mensajes siguientes son de servicio.
- Verificar los botones en versiones viejas de WhatsApp.
