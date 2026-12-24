# Qinti: plan de trabajo

Última actualización: 2026-12-24. Marca cada tarea al terminarla. Si algo no está aquí para la fase actual, no se construye todavía.

## Orden de trabajo (respuesta corta)
1. Logo mínimo (1 hora)
2. Maqueta del chat y guion del video
3. Grabar el video e Instagram
4. Mensajes a negocios
5. Cadena mínima del agente
6. Landing: opcional, al final

La landing no va primero: sin visitas no sirve, y Instagram con el video cumple su función mientras no haya clientes.

## Fase 0: preparar (23 al 25 de dic)
El detalle de cada entregable de logo, maqueta, guion, Instagram y mensajes en frío está en `docs/BRIEF_DEMO.md`. Léelo antes de empezar.

Aprovechar el uso 2x de Claude y el restablecimiento gratis (vence el 25 dic a las 2:59 a.m. hora de Lima).

- [ ] Verificar el nombre: usuario `qinti` en Instagram, búsqueda en Google junto con "WhatsApp" y "chatbot", y que 3 personas lo entiendan. Si el usuario está tomado: `qinti.app`, `qintichat`, etc.
- [ ] Crear el repositorio privado `qinti` en GitHub y subir este contenido (ya trae `.gitignore` y `.env.example`). Revisar que no haya claves ni números reales antes del primer commit.
- [ ] **Logo mínimo** (`brand/`): palabra "Qinti" más un colibrí sencillo en SVG, diseño propio, dos colores, versión cuadrada (perfil) y horizontal. No copiar logos existentes.
- [ ] **Maqueta del chat** (`demo/chat/index.html`): HTML autocontenido con estilo de chat, sin logo ni marca de WhatsApp, negocio ficticio (un restaurante con almuerzo del día). Los mensajes aparecen uno por uno con "escribiendo…", botón de reiniciar y control de velocidad.
- [x] **Guion del video** (`demo/chat/scenarios.js`): escrito, con catorce escenarios en usted (`delivery-order`, `pickup-order`, `out-of-menu`, `human-handoff`, `owner-uploads-menu`, `order-alert-and-close`, `today-menu`, `orders-so-far`, `courier-delivery`, `assign-courier`, `dish-sold-out`, `customer-cancels`, `unfinished-order`, `cashier-tickets`). Pendiente: que el fundador lo pruebe en la maqueta y ajuste el texto.
- [x] **Mensajes en frío** (`outreach/cold-messages.md`): borrador de 3 versiones en usted. Pendiente: aprobación del fundador.
- [x] **Hoja de observación** (`outreach/observation-sheet.csv`): plantilla creada. Columnas previstas: nombre, tipo (restaurante, panadería, otro), enlace de Instagram o WhatsApp visible, ¿tiene domicilio?, ¿domiciliario propio?, ¿apps (Rappi, otras)?, ¿cómo recibe pedidos?, ¿menú en imagen o catálogo?, ¿el menú cambia a diario?, ¿qué sistema usa para cobrar o facturar?, ¿quién lleva las cuentas?, hora pico, quién contesta, problemas que se ven, clasificación A/B/C/D, estado del contacto.

Clasificación: A = domiciliario propio y también apps; B = domiciliario propio sin apps; C = solo domiciliarios de apps; D = sin domicilio. Prioridad: A y B primero.

## Fase 1: salir a mostrarlo (26 dic al 3 ene)
- [ ] Publicar la maqueta en Vercel (decisión 10 de `CLAUDE.md`) y presentarla desde el celular con el recorrido de 3 casos de la pantalla de escenarios. Esto reemplaza al video para presentar a los negocios; falta decidir si Instagram y los mensajes en frío usan el enlace, un video corto o ambos.
- [ ] Perfil de Instagram: nombre, frase ("Qinti toma sus pedidos por WhatsApp mientras usted atiende su negocio"), enlace `wa.me` a un WhatsApp Business con mensaje ya escrito, 2 o 3 publicaciones sobre el problema.
- [ ] Recorrer la zona y completar la hoja con 15 negocios.
- [ ] Enviar los primeros 10 mensajes (3 por día) con el video.
- [ ] Empezar la **cadena mínima** en `apps/api/` (orden y diseño en `docs/architecture.md`): webhook de WhatsApp → modelo con el menú → guardar el pedido → avisar al dueño. Sin panel, sin PIN. Capa de modelo intercambiable. Probar con Ollama.
- [ ] Armar un conjunto de 20 conversaciones de prueba y medir cuántas terminan en un pedido correcto.

Herramientas gratuitas sugeridas: número de prueba de la consola de desarrolladores de Meta (verificar límites) y un túnel gratuito para exponer el webhook local (verificar límites).

## Fase 2: piloto (enero)
- [ ] Ofrecer a quienes respondan una prueba gratis de dos semanas con su menú, presentada como versión piloto.
- [ ] Un negocio amigo, en horario de almuerzo, con una línea aparte (chip prepago en WhatsApp Business) promovida con un QR y en su Instagram.
- [ ] Pasar el modelo a Haiku cuando lleguen los créditos y repetir las 20 conversaciones de prueba.
- [ ] Disponibilidad de platos según la decisión 15 de `CLAUDE.md`: hora de cierre, cupo opcional por plato, botón "Se acabó un plato" en el aviso, mensaje "se acabó X / volvió X" y "No hay [plato]" con cambio ofrecido al cliente.
- [ ] Medir cuatro números: clientes que usaron la línea, pedidos completados sin ayuda del dueño, pedidos escalados, mensajes por pedido.

## Fase 3: decisión
- Si 2 o 3 negocios quieren seguir: panel mínimo (menú, pedidos, cierre), PIN para precios y ventas, informe diario, y definir precio.
- Si nadie responde después de 30 a 50 contactos, o el piloto no se usa: cambiar el rubro o la promesa antes de escribir más código.

## Landing (opcional)
Solo cuando alguien la pida o haya 10 contactos interesados. Una sola página, con el video, tres beneficios y un botón `wa.me`. Se aloja en Cloudflare Pages o GitHub Pages, no en el plan Hobby de Vercel. Dominio propio solo cuando haya un cliente.

## Reglas
- No hay más arquitectura hasta que 3 negocios hayan respondido.
- Por cada día de código, 3 mensajes a posibles clientes.
- Sin facturación electrónica.
- Cada mensaje del agente cuesta: respuestas cortas, pocas preguntas.

## Lista de ideas para después (no construir todavía)
Panel completo, coexistencia con el número del negocio, registro manual de ventas de otros canales (por ejemplo, la caja escribe "Mostrador: 2 almuerzos, efectivo" o un total del día; solo si un piloto lo pide, por el riesgo de que no se registre todo), varios cajeros y turnos rotativos (cada número de caja marca **[Empiezo turno] [Termino turno]**, lo que además abre gratis la ventana de 24 horas de WhatsApp; las comandas van a quien está de turno y, si no hay nadie, al administrador; al cambiar de turno el agente le pasa a quien entra los pedidos sin "Listo"; con dos cajas al tiempo, una sola recibe las comandas para no imprimir doble y cualquiera puede marcar Listo, y si otra ya lo marcó el agente lo dice; por decidir: si cada cajero ve el efectivo cobrado en su turno para cuadrar caja, porque hoy la caja no ve ventas), tiempo aproximado de entrega (preparación según los pedidos en cocina más un tiempo por barrio o zona que fija el dueño; se dice al confirmar y al salir), botón del domiciliario "Estoy llegando" y su ubicación fija enviada al cliente, seguimiento del domiciliario en tiempo real con un enlace a una página con mapa (la ubicación en tiempo real de WhatsApp no pasa por la API, por verificar; el domiciliario mantiene la página abierta y en iPhone es más limitado), rol de cocina, detección de comprobantes que no coinciden con el total (excepciones al dueño), pregunta "¿Con cuánto va a pagar?" en efectivo a domicilio para que el domiciliario lleve el cambio, varios domiciliarios con "Tomar pedido" (ver `docs/courier-flow.md`), plantillas de WhatsApp (cierre automático, aviso de pedido), "pedidos sin terminar" en el cierre del día (ventas que se escaparon), inventario atómico (para que dos pedidos simultáneos no pasen el cupo de un plato), preguntas programadas al dueño sobre agotados, QR de verificación del comprobante de Nequi (el agente no verifica, pero el dueño puede escanearlo en las excepciones, por ejemplo si el monto no coincide), pruebas de lectura de comprobantes (monto, fecha, referencia) con las imágenes de ejemplo que publican Nequi y Bancolombia, guardadas solo en `local/` (ignorada por git) porque son marcas de terceros, y nunca con comprobantes reales de clientes, pagos con enlace, otros rubros (citas, inmobiliarias), línea deportiva "Chinca".

Mensajes interactivos de WhatsApp (la demo ya usa botones para la forma de pago): botones para modalidad (domicilio o recoger) y para confirmar el resumen; lista (hasta 10 opciones) para elegir plato; WhatsApp Flows para un formulario de pedido; catálogo con carrito para la carta fija. Con coexistencia, el dueño necesitará otro número personal para actuar como administrador (pregunta abierta). Antes del piloto, verificar cómo se ven los botones en WhatsApp Web, en versiones viejas de la app y con coexistencia.
