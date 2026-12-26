# Qinti: contexto para Claude Code

Última actualización: 2026-12-26. Este archivo es el contexto estable del proyecto. El plan con fechas y tareas está en `PLAN.md`.

## Qué es Qinti
Qinti (qinti = colibrí en quechua) es un asistente de WhatsApp con IA para negocios pequeños de Colombia.
Promesa inicial: "Qinti toma sus pedidos por WhatsApp mientras usted atiende su negocio". Es general para cualquier negocio que vende productos (restaurante, panadería, tienda); el ejemplo de cada rubro va en una segunda línea (ver `docs/BRIEF_DEMO.md`, sección 2).

Estado: **validación**. No hay clientes ni producto en producción. Lo primero que se necesita es que un negocio real diga "quiero probarlo".

Primer rubro candidato: **restaurantes pequeños con domicilio** (almuerzo del día, menú que cambia a diario y que hoy se envía como foto). Se confirma o se cambia con la observación local (ver `PLAN.md`, fase 1).

## Quién trabaja y con qué límites
- Fundador: desarrollador .NET, Colombia/Perú, hispanohablante.
- Tiempo: unas 5 h por semana.
- Trabajo remoto y por escrito; sin llamadas por ahora.
- Sin presupuesto. Todo debe poder hacerse gratis o casi gratis.
- Puede observar negocios de su zona caminando (restaurantes, panaderías), sin hablar con nadie.
- IA: solo Ollama local hasta enero de 2027. Se esperan créditos de la API de Anthropic en enero. Claude Code va por suscripción.
- Stack preferido (de su proyecto anterior): API .NET, PostgreSQL en Supabase, Supabase Auth, multi-tenant con Tenant y TenantMembership y filtros globales de EF Core. El simulador de pruebas es una página web en React con Vite, como `demo/chat/actors.html`, que solo corre en el PC (decisiones del fundador, 2026-12-25: una página en lugar de la app Expo del 2026-12-24, y en React en lugar de HTML sin dependencias). Para la cadena mínima vale lo más simple que funcione. El diseño técnico del agente (2026-12-24) está en `docs/`, y las reglas para trabajar en la API y en el simulador, en `apps/api/CLAUDE.md` y `apps/simulator/CLAUDE.md`.

## Decisiones cerradas
1. **Nombre comercial: Qinti.** Pendiente confirmar usuario de Instagram y dominio libres. Se descartaron ChatIn (ya existe un producto de chatbot con ese nombre y "chatín" es jerga en Perú), Chinka, Teño y Comanda. Chinca queda reservado para una futura línea de deportes y Teño para uso personal.
2. **Alcance: pedidos e informes. Nada de facturación electrónica ni comprobantes.** El negocio sigue facturando con su propio sistema. Qinti le entrega cada pedido estructurado.
3. **Informes:** "cierre del día de pedidos por WhatsApp" (total por forma de pago, domicilios, anulados, más pedidos, horas pico). Es un informe operativo, no contable. No cubre ventas de mostrador ni de apps como Rappi, salvo que el dueño las registre a mano con un mensaje.
4. **Roles por WhatsApp, un mismo número** (actualizado 2026-12-23). El agente distingue por el número de quien escribe: números autorizados como **administrador** (ventas, cierre, precios, excepciones), como **caja** (recibe las comandas; ver decisión 18), como **domiciliario** y el resto = **cliente**. Un mismo número puede tener varios roles: en un negocio pequeño, el dueño suele ser administrador y caja a la vez.
5. **Cada pedido tiene una modalidad:** domicilio propio o recoger en el local.
6. **Los precios, el menú y la disponibilidad salen de la base de datos, nunca del modelo.** El código controla los pasos del pedido y los totales; el modelo entiende el texto del cliente y redacta.
7. **Capa de modelo intercambiable** (Ollama ahora, Claude Haiku en enero) con una sola configuración.
8. **PIN del administrador: pospuesto** (2026-12-23). Es difícil de entender para el dueño en esta etapa; la demo no lo muestra y, si alguien pregunta por la seguridad, se explica de palabra. Idea para después: PIN corto para cambiar precios y ver ventas (con hash, 3 intentos y bloqueo de 15 minutos). La consulta de pedidos ("Pedidos") y su exportación (archivo de Excel por WhatsApp) contienen montos y datos personales: el dueño queda responsable de ellos. El flujo del domiciliario está en `docs/courier-flow.md`.
9. **Canal de adquisición: Instagram + mensajes directos por escrito.** Sin anuncios pagos. No hay landing al principio.
10. **Hosting.** La maqueta del chat (`demo/chat/`) se publica en el plan gratuito (Hobby) de **Vercel** y se presenta a los negocios desde el celular, en lugar de un video (decisión del fundador, 2026-12-23, tomada sabiendo el riesgo). Riesgo aceptado: el plan Hobby es solo para uso personal no comercial y mostrarla para vender puede contar como uso comercial; si Vercel avisa o suspende el proyecto, pasar a Cloudflare Pages (gratis, permite uso comercial, `npx wrangler pages deploy demo/chat`). Está publicada en `https://qinti-blond.vercel.app`; `qinti.vercel.app` es de otra persona. Sin video (decisión del fundador, 2026-12-24): todo se muestra con ese enlace y, si hace falta, el flujo de punta a punta se muestra en una laptop. La página pública que promociona el servicio (landing) no va en Vercel Hobby: Cloudflare Pages o GitHub Pages, revisando sus términos.
11. **Número de WhatsApp** (actualizado por el fundador, 2026-12-23): la **demo** se muestra con un número propio del fundador. En el **piloto**, el número es del negocio (lo consigue y lo administra el negocio, por ejemplo un chip prepago a su nombre) y el fundador hace la configuración técnica; así el número y los chats son del negocio desde el primer día. **Producción:** el número de siempre del negocio vía coexistencia (por verificar: disponibilidad en Colombia, proveedor o registro como proveedor técnico de Meta, y costo).
12. **Cuando alguien pregunte "¿ya funciona?":** ofrecer una prueba gratis de dos semanas con su propio menú, presentada como versión piloto. Si hay una persona supervisando detrás, decirlo. Las respuestas a las preguntas frecuentes de los dueños están en `docs/faq.md` (cada una dice si se ve en la demo o es para el piloto o más adelante).
13. **Flujo del cliente:** saludo programado fijo del negocio ("Gracias por comunicarse con [negocio]. Cuéntenos por favor en qué podemos servirle."), luego pedido, modalidad, nombre y dirección (no se pide el celular: WhatsApp ya lo entrega), resumen con total y forma de pago con botones (Nequi, Bancolombia o efectivo). El agente trata de usted por omisión (configurable por negocio más adelante) y nunca dice que verificó un pago. **Pagos** (actualizado por el fundador, 2026-12-26): con transferencia (Nequi o Bancolombia), el agente acepta el comprobante y pasa el pedido a preparación sin esperar a nadie, pero el pedido no se entrega hasta que una persona apruebe el pago. A quien aprueba (la caja o el dueño, según elija cada negocio) le llega la foto del comprobante con **[Pago recibido] [No ha llegado]**. Lo revisa en la app del banco del negocio, y sin "Pago recibido" el domiciliario no sale con el pedido ni la caja lo entrega en el local. Así no se entrega comida sin pago y la cocina no se frena: un comprobante falso solo cuesta lo ya cocinado. Con efectivo a domicilio, el domiciliario confirma con un botón ("Entregado y cobrado"); el mismo domiciliario dispara el aviso al cliente cuando sale ("Salí con el pedido") y la confirmación de entrega ("Su pedido #17 fue entregado"). Con efectivo al recoger, se cobra en el local y entra al cierre. Aparte de esa aprobación, el dueño no revisa los pagos uno por uno: ve el informe de pedidos y el cierre.
14. **Comprobantes de pago en la demo:** imagen genérica y ficticia, sin replicar la pantalla, logo ni colores de Nequi ni de ningún banco.
15. **Disponibilidad de platos (piloto)** (decisión del fundador, 2026-12-23). El agente sabe qué hay por cinco vías, todas guardadas en la base de datos (nunca las decide el modelo): (a) **hora de cierre** del menú del día al subir el menú ("almuerzo hasta las 2:30"); después, el agente no lo ofrece. (b) **Cupo opcional por plato** para WhatsApp ("pescado solo 8"); el código descuenta con cada pedido confirmado, avisa al dueño cuando quedan pocos y en cero deja de ofrecerlo. No es el inventario total: el mostrador y otros canales también venden. Sin cupo, el plato está disponible hasta que se marque agotado. (c) Botón **"Se acabó un plato"** en cada aviso de pedido al dueño, que abre la lista de platos del día. (d) Mensaje libre **"se acabó X" / "volvió X"**; el agente confirma con el nombre completo lo que marcó, con un botón **[Deshacer]** por si se equivocó. El código compara contra los nombres del menú aprobado por el dueño (no lo decide el modelo): si coincide con un solo plato, lo marca; si coincide con varios ("pollo" con pollo a la plancha y pollo apanado), no marca nada y pregunta con botones, uno por plato más **[Los dos]** o **[Todos]** para cuando se acabó el ingrediente (lista si son más de 3 opciones). Igual con "volvió X" y con el cliente que pide "pollo". (e) **Red de seguridad:** en el aviso, **"No hay [plato]"** para un pedido ya tomado; el agente le ofrece al cliente un cambio o quitar el plato, con botones, y el código recalcula el total. El dueño nunca le da la mala noticia al cliente. Para después: preguntas programadas al dueño, número de cocina que solo marca agotados, aprender de la historia, inventario real.
16. **Pasar a una persona y problemas de entrega** (decisión del fundador, 2026-12-23). **Persona:** cuando el cliente reclama o lo pide, el agente le dice que lo atiende el dueño por el mismo chat y al dueño le llega el caso con el botón **[Lo atiendo yo]**. Al tocarlo, lo que el dueño escribe en su chat con Qinti le llega al cliente como un mensaje normal del negocio (sin etiqueta; el dueño se presenta: "soy Rosa"), y las respuestas del cliente le llegan al dueño; con **[Volver al asistente]** el agente retoma. El dueño no cambia de número ni de app. **Entrega:** "Hubo un problema" abre **[No contesta] [Dirección errada] [Otro problema]**. Con "No contesta", el agente le escribe al cliente y le pide al domiciliario esperar 5 minutos; solo si el cliente sigue sin responder avisa al dueño, con **[Que espere 5 más] [Que regrese]**, y le cuenta al dueño cuando se resuelve. Lo muestran las historias de `demo/chat/actors.html`.
17. **Cancelaciones y pedidos sin terminar** (decisión del fundador, 2026-12-23). **Antes de confirmar** (sin forma de pago elegida o sin comprobante), el agente cancela solo, sin insistir y sin avisar al dueño. **Después de confirmar**, el pedido ya está en preparación: el agente le dice al cliente que consulta y al dueño le llega la solicitud con **[Cancelar pedido] [Ya no se puede]**; si lo cancela, el agente avisa al cliente y al domiciliario ("No salga con él") y el pedido sale del cierre como anulado. **Las devoluciones las hace y las confirma el dueño**; el agente nunca devuelve ni promete devolver por su cuenta. **Sin respuesta del cliente:** un solo recordatorio a los 15 minutos con **[Sí, continuar] [Cancelar]**; si sigue sin responder, el borrador vence en silencio a la hora de cierre del almuerzo (después de 24 horas WhatsApp no permite escribirle sin plantilla paga).
18. **Caja y comandas** (decisión del fundador, 2026-12-23). En un negocio pequeño no hay tablet en la cocina y el celular se usa poco: los pedidos se centralizan en **la caja** (el dueño, el administrador o el cajero). Cada pedido confirmado le llega a la caja como **comanda en PDF para impresora térmica** (rollo de 58 u 80 mm), que imprime desde el celular y pasa a la cocina como hoy; el mensaje trae una vista previa y el botón **[Listo]** (también vale escribir "Listo el 21"). Con "Listo": si es para recoger, el agente avisa al cliente y, cuando lo recoge, la caja toca **[Entregado]** o **[Entregado y cobrado]** y el agente le confirma la entrega; si es domicilio, se lo pasa al domiciliario libre. La caja **no ve** ventas ni cierre. Si el administrador no está en la caja, recibe solo excepciones y lo que pregunte. Por verificar antes del piloto: cómo imprime el negocio desde el celular (app de la impresora o una app de impresión por Bluetooth; en iPhone suele ser más limitado) y el ancho del rollo. Registrar ventas del local por la caja queda en la lista de ideas.

## Convenciones del repositorio
- **Todo en inglés:** nombres de archivos y carpetas, claves de JSON, variables, funciones, ramas y mensajes de commit.
- **Textos en español:** lo que lee una persona (mensajes de la maqueta, copy de Instagram, documentos de contexto como este).
- Nombres de archivos en minúsculas con guiones (`kebab-case`), sin espacios, tildes ni ñ. Excepciones: `CLAUDE.md`, `PLAN.md`, `BRIEF_DEMO.md`, `PALETTE.md` y `README.md`, que van en mayúsculas; el código .NET, en PascalCase (`Qinti.Api`, `Program.cs`); cada SQL de `database/`, con el nombre de su objeto (`resolve_channel.sql`), como en los proyectos de referencia, y los nombres que exige una herramienta (`.github/pull_request_template.md`).
- Ejemplos: `scenarios.js`, `cold-messages.md`, `observation-sheet.csv`, `qinti-square.svg`, `qinti-profile-1080.png`.
- **Commits con Conventional Commits en inglés**, como en los proyectos de referencia: `<tipo>(<ámbito>): <descripción en imperativo y minúsculas>`, siempre con ámbito, por ejemplo `feat(agent): take a lunch order by chat` o `docs(product): add the cashier decision`. Tipos, ámbitos y detalle en `docs/conventions.md` (sección 4).
- **El repositorio es público** (decisión del fundador, 2026-12-24), para que GitHub exija el CI sin pagar un plan: todo lo que se sube queda a la vista. Nunca claves, datos personales ni números reales. Las reglas de `main` están en `docs/conventions.md` (sección 4).

## Marca y demo (resumen; el detalle está en `docs/BRIEF_DEMO.md`)
- Tono: cercano, ágil, confiable y respetuoso. **Se trata de usted** (el agente con los clientes y los mensajes en frío a dueños); sin tecnicismos.
- Términos de Colombia: **domiciliario** para quien entrega (no "repartidor"; en el habla también se dice "el domicilio"), **domicilio** para el servicio y **restaurante** para el negocio ("comedero" allá se entiende como un conjunto de locales).
- Logo: palabra "Qinti" más un colibrí minimalista en SVG propio; tres versiones (cuadrada, horizontal, monocroma). Paleta inicial: esmeralda `#0E9F6E`, magenta `#D6336C`, tinta `#14201B`, fondo `#F7F7F2`.
- Maqueta del chat: un HTML autocontenido con estilo de chat **genérico**, sin imitar a WhatsApp (nada de su logo, nombre, íconos, ticks ni fondo con dibujos). Datos y negocio ficticios; sin etiqueta "Demostración" en la maqueta (al presentarla se aclara que es una demostración con un negocio ficticio).
- Antes de diseñar el logo o la maqueta, lee `docs/BRIEF_DEMO.md`. Si la skill `frontend-design` está disponible, úsala para el estilo.
- **Ya está escrito** `demo/chat/scenarios.js` con catorce escenarios (fuente de verdad del guion). La maqueta (`demo/chat/index.html`) debe leerlo, no duplicar los textos.
- Los materiales de la marca no usan los nombres "Chinca" ni "Teño".

## Fuera de alcance por ahora
- Inmobiliarias y reparaciones (en pausa).
- Facturación electrónica y cualquier integración con la DIAN.
- Panel web completo, PIN, coexistencia, concurrencia avanzada, varios rubros a la vez.
- Verificación automática de pagos y conciliación bancaria automática. El agente acepta el comprobante sin verificarlo, y antes de entregar el pedido una persona revisa su app del banco y lo aprueba con un botón (decisión 13). Pagos con enlace de una pasarela, en la lista de ideas.
- Mensajes de marketing por WhatsApp (son los más caros).

## Reglas de trabajo para Claude Code
- Primera tarea sugerida: leer `docs/BRIEF_DEMO.md`, proponer 3 opciones de logo y luego construir `demo/chat/index.html` leyendo `demo/chat/scenarios.js`.
- Habla en español. Explica brevemente lo que haces y por qué.
- Pasos pequeños, que funcionen de punta a punta antes de añadir cosas.
- Antes de decisiones grandes (arquitectura, servicios de pago, borrar o reescribir mucho), pregunta.
- No sobreingenierices. Si algo no está en `PLAN.md` para la fase actual, no lo construyas; anótalo en la lista de ideas.
- Nunca subas claves, tokens ni archivos `.env` al repositorio. Usa variables de entorno y deja un `.env.example`.
- No copies logos, marcas ni textos de otros productos (incluida la identidad visual de WhatsApp).
- Todo texto que vea el cliente de un negocio debe decir que es un asistente automático cuando se le pregunte, y ofrecer hablar con una persona.
- Mantén los costos en mente: cada respuesta del agente en WhatsApp cuesta. Prefiere respuestas cortas y pocas preguntas por pedido.
- Regla de validación del fundador: no hay más arquitectura hasta que 3 negocios hayan respondido, y por cada día de código se envían 3 mensajes a posibles clientes.

## Estructura del repositorio (repo público `qinti`)
```
qinti/
  CLAUDE.md          contexto estable
  PLAN.md            fases, tareas y fechas
  docs/              diseño técnico (índice en docs/README.md) y documentos del producto
  docs/BRIEF_DEMO.md brief de marca, logo, maqueta y guion (Fase 0)
  brand/             logo, paleta, textos del perfil de Instagram
  demo/              maqueta del chat en HTML; Vercel publica demo/chat
  outreach/          mensajes en frío, hoja de observación (plantilla)
  apps/api/          API .NET con el agente, la consola y las pruebas (reglas en apps/api/CLAUDE.md)
  apps/simulator/    simulador para desarrollo: una página en React con los chats de los actores, que Vite sirve en el PC (reglas en apps/simulator/CLAUDE.md)
  database/          SQL de funciones, políticas, roles y datos de prueba
  supabase/          Supabase local (config.jsonc; la CLI va fijada en package.json)
  scripts/           db-reset.mjs: deja la base local como nueva (corepack pnpm db:reset)
  apps/landing/      opcional, solo si alguien la pide
```

Sigue la forma de `academy-platform` (`apps/`, `database/`, `supabase/`, `docs/`) y, dentro de `apps/api/`, la de la POC de pizza. Cada carpeta aparece con su primer archivo.

## Referencias de costos (estimaciones; verificar antes de fijar precios)
- WhatsApp, Colombia, tarifas de lista desde 1-oct-2026: utilidad y autenticación ≈ US$0,0008 por mensaje; marketing ≈ US$0,0125. Los mensajes del cliente no se cobran. Las respuestas de servicio son gratis hasta 1.000 al mes por número y luego se cobran por mensaje. Las tarifas cambian por trimestre.
- Claude Haiku 5.5: US$0,10 por millón de tokens de entrada y US$0,50 de salida (prompts de hasta 100.000 tokens). Sonnet 5.5: US$2 y US$10.
- Supuesto de trabajo: un pedido ≈ 10 mensajes. Con Haiku ≈ US$0,012 por pedido en total; con Sonnet ≈ US$0,083. Son supuestos, hay que medirlos en el piloto.
- Dominio: ≈ US$11 al año cuando haga falta. Supabase gratis para empezar (500 MB de base de datos; pausa tras 1 semana sin actividad); el plan Pro parte en US$25 al mes. Alternativa sin costo extra: PostgreSQL en el mismo VPS, con copias de seguridad propias.
- VPS: Hetzner CX23 (2 vCPU, 4 GB) ≈ €5,49 al mes más €0,50 por IPv4 tras el alza de junio de 2026; a veces no se puede pedir. Otras opciones de ≈ US$5–7 al mes (verificar al contratar).
- Por verificar: una fuente dice que Colombia sube de US$0,0008 a US$0,002 por mensaje (utilidad, autenticación y servicio) desde el 1 de enero de 2027. Revisar la tabla oficial de Meta.
- Estimación por restaurante con 30 pedidos al día (≈ 780 al mes, ≈ 7.800 mensajes): WhatsApp ≈ US$5,5 al mes (≈ US$14 si sube la tarifa) y Haiku ≈ US$3–9 al mes; el VPS y la base de datos se reparten entre todos los negocios. (Estimación del 2026-12-23.)

## Riesgos y preguntas abiertas
- Con coexistencia, Qinti contesta en el número del negocio y el dueño no puede escribirse a sí mismo: necesitará otro número personal para hablar con Qinti como administrador. Verificar cómo lo resuelven los proveedores.
- Lo que la demo muestra como mensajes estructurados (pedido, menú, informe, cierre) llega por WhatsApp como texto con formato; listas y botones sí existen, pero solo dentro de la ventana de 24 horas (fuera de ella, plantillas con botones y sin listas).
- "Qinti" suena parecido a Tutti (soytutti.com), un competidor de asistentes de WhatsApp para oficios. Comprobar si genera confusión.
- `qinti.vercel.app` es de otro producto llamado QINTI, en inglés: una guía para contratistas sobre sistemas de IA que contestan el teléfono. Tenerlo en cuenta al verificar el nombre.
- Verificar disponibilidad de usuario de Instagram, dominio y marca (SIC).
- Verificar términos de hosting gratuito para uso comercial.
- Averiguar proveedores y costos de coexistencia de WhatsApp.
- Medir si un modelo local pequeño completa pedidos de forma fiable (comparar luego con Haiku usando el mismo conjunto de 20 conversaciones de prueba).
- Meta ofrece su propio agente de IA para empresas; vigilarlo como competidor.
- Datos personales (nombre, dirección): en Colombia aplica la normativa de protección de datos (Ley 1581 de 2012, habeas data). Verificar los requisitos y agregar un aviso corto de autorización en el primer contacto antes del piloto.
- Funciones que la demo insinúa y no existen aún: aviso al cliente cuando el pedido sale, botones del domiciliario, asignación de domiciliario, consulta y exportación de pedidos, cierre del día y manejo de platos agotados (cupo, "Se acabó un plato", cambio ofrecido al cliente), atención del dueño desde su chat ("Lo atiendo yo") y escalamiento de problemas de entrega. Decirlo al mostrar la demo.
