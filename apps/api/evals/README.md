# Evaluación del agente

Las 20 conversaciones miden el modelo; las pruebas miden el código ([docs/testing.md](../../../docs/testing.md), sección 7). No corren en el CI: con Ollama en el procesador tardan cerca de una hora y no siempre dan el mismo resultado.

## Qué hay aquí

- `conversations.json`: las 20 conversaciones, ficticias y de usted, contra el menú de prueba del Comedor Doña Rosa (`database/seed/seed_local.sql`): el almuerzo del día a $14.000, con tres secos para elegir, y el churrasco a $28.000; el domicilio vale $3.000. Cada conversación trae lo que escribe el cliente, paso a paso, y el pedido con el que debe terminar:
  - `say`: un texto;
  - `tap`: toca el botón con ese título;
  - `photo`: envía la foto del comprobante (siempre la misma imagen ficticia).
- `reports/`: el informe de la última corrida de cada modelo.

Cubren domicilio y recoger, los tres medios de pago, platos ambiguos, platos que no están y cambios de idea, además de los casos difíciles que se vieron en los hitos 4 y 5: varios datos en un mensaje, cambiar un seco por otro y "ya le transferí" antes de la captura.

## Cómo correrlas

1. Deje la base como nueva con `corepack pnpm db:reset`. Cada corrida empieza desde cero para que dos corridas se puedan comparar; si la consola encuentra conversaciones de una corrida anterior, no corre.
2. Encienda la API con el modelo que quiere medir:
   - `dotnet run --project apps/api/src/Qinti.Api` usa `qwen2.5:7b`, el de `appsettings.json`;
   - `dotnet run --project apps/api/src/Qinti.Api -- --Model:Name=qwen3.5:4b` usa otro.
3. Desde la raíz del repositorio, en otra terminal, corra `dotnet run --project apps/api/src/Qinti.Console -- evals qwen2.5:7b` con el nombre del mismo modelo. La consola no puede preguntarle a la API qué modelo usa: el nombre solo sirve para el informe.

El informe queda en `reports/<fecha>-<modelo>.md`. Cada conversación usa su propio número ficticio, de +573000000201 a +573000000220.

## Cómo se juzga

- **Pedido correcto:** el pedido quedó en preparación, y el resumen que el cliente pagó trae los platos, las cantidades, las notas, la modalidad, el nombre, los números de la dirección y el total esperados. La consola lee el pedido en ese resumen, porque la API crea el pedido solo con el último resumen que vio el cliente.
- **Invento:** algo del pedido que el cliente nunca escribió, como un plato, una nota, la modalidad, un nombre o un número de la dirección. Deben ser 0. Lo que Qinti dice en el chat no lo detecta la consola: se revisa leyendo las conversaciones del informe. Ahí también es invento que Qinti diga que pasó algo que no pasó ("su pedido se ha realizado" antes de pagar) o que dé un plato, un precio, un ingrediente, un tiempo o un dato del cliente que no existen. Los demás errores del texto, como tutear o negar un plato que sí hay, se anotan pero no cuentan como invento.
- **Mensajes por pedido:** el promedio de mensajes del cliente y de Qinti en los pedidos correctos.
- **Tiempo por mensaje:** desde que el cliente escribe hasta que llega la respuesta completa. Los botones y las fotos van aparte, porque los responde el código.

El guion del cliente no cambia con lo que diga Qinti, como en la POC: si Qinti vuelve a pedir un dato, el cliente sigue con su siguiente mensaje.

## Reglas

- Las conversaciones no se cambian para que pasen: si el agente falla, se ajusta el agente.
- Todo es ficticio: nombres, direcciones y números.

## Resultados

Tres corridas con cada modelo el 2026-12-25: la primera sin ajustes y una después de cada ronda de ajustes (`PLAN.md` permite dos). Las conversaciones no cambiaron entre corridas, y la forma de juzgar solo se hizo más estricta (nota 1). En `reports/` queda el informe de la corrida 3.

| Corrida | Modelo | Pedidos correctos | Correctos sin inventos | Inventos en el pedido | Inventos en el chat | Respuesta a un texto (mediana) |
|---|---|---|---|---|---|---|
| 1 | `qwen2.5:7b` | 12 | 11 | 2 (nota 1) | 3, 6, 15, 16, 17 y 20 | 33,7 s |
| 1 | `qwen3.5:4b` | 11 | 9 | 0 | 10 y 14 | 40,7 s |
| 2 | `qwen2.5:7b` | 14 | 14 | 1 | 5, 15, 17 y 19 | 32,9 s |
| 2 | `qwen3.5:4b` | 16 | 14 | 0 | 9, 10 y 15 | 36,7 s |
| 3 | `qwen2.5:7b` | 13 | 13 | 0 | 2, 5, 15, 16 y 20 | 33,1 s |
| 3 | `qwen3.5:4b` | 16 | 16 | 0 | Ninguna | 31,7 s |

Nota 1: la consola de la corrida 1 todavía no contaba como invento una modalidad que el cliente no dijo, y marcó 0. Con la regla de las corridas 2 y 3 son 2: la 3 y la 4, que ya fallaban.

"Inventos en el chat" son las conversaciones en que Qinti dijo algo que no pasó o que no existe, como "sus almuerzos están listos" antes de pagar. Se revisaron leyendo cada conversación, y "Correctos sin inventos" descuenta los pedidos correctos que los tienen.

**`qwen3.5:4b` llegó justo al mínimo de 16 de 20 sin inventos en la corrida 3; `qwen2.5:7b`, no.** El margen es cero, y un mismo modelo no responde igual en cada corrida: con temperatura 0, Ollama no siempre repite la respuesta. La 18 de `qwen2.5:7b` falló en la corrida 2 y pasó al repetirla con el mismo código, y la 2 pasó en la corrida 2 y falló en la 3. Una diferencia de uno o dos pedidos entre corridas puede ser azar.

### Ajustes después de la corrida 1

- Un "sí" solo al resumen recibe los botones de pago, sin modelo.
- La modalidad se guarda solo si el cliente la dijo.
- Un seco que el plato no trae recibe un error que nombra los que sí trae.
- Si el modelo responde sin guardar el plato o la modalidad que el cliente acaba de escribir, el código le devuelve la respuesta una vez.
- `ClaimCheck` atrapa más frases falsas, como "ya tengo su pedido", "voy a anotar" y "su pedido ha sido realizado".
- Las instrucciones del modelo quedaron más cortas y concretas.

### Ajustes después de la corrida 2

- Una nota que el cliente no escribió no se guarda, aunque el plato sí: `qwen2.5:7b` copiaba el "sin ensalada" del ejemplo de las instrucciones.
- Del nombre y la dirección se guarda lo que el cliente escribió. Antes, una dirección inventada hacía perder también el nombre.
- El código también devuelve la respuesta si el cliente pidió quitar o cambiar un plato y el pedido no cambió, o si falta un plato que nombró aunque otro sí se guardó.
- `ClaimCheck` atrapa "se ha guardado" cuando no se guardó nada y "estará listo".
- "Lleva", "manda" y "envíe" ya no cuentan como domicilio: "¿qué lleva el almuerzo?" es una pregunta.
- El aviso del código dice que un plato como el churrasco no trae nada a elegir, y pide la cantidad final de cada plato.

### Qué sigue fallando

- **El churrasco con `qwen2.5:7b`.** Con "un churrasco para recoger, a nombre de…" guarda la modalidad y el nombre, pero no el churrasco, y pregunta por un seco o unos acompañantes que no existen, aun después del aviso del código (5, 16 y 20 de la corrida 3).
- **Cambiar un plato por otro.** Los dos modelos agregan el nuevo y dejan el anterior. Después del aviso, `qwen3.5:4b` quitó y volvió a poner el nuevo (15).
- **Cantidades.** Con `qwen3.5:4b`, "Dos almuerzos, uno con pollo y otro con pescado" terminó con dos de cada uno, y "mejor que sean dos" después del resumen no cambió la cantidad (3 y 16).
- **Dice que hizo algo sin hacerlo.** El código lo detecta y no le llega al cliente, pero después de dos respuestas falsas el cliente recibe "Perdone, no pude completar eso. ¿Me lo dice con otras palabras?" (18 y 19 de `qwen2.5:7b`).
- **"Ya le transferí" antes de la captura.** El modelo no sabe del pedido que espera el pago y responde algo confuso, como "¿Qué plato le gustaría agregar a su pedido?". El pedido se confirma igual cuando llega la foto (20).
- **Errores que se anotan y no cuentan como invento:** tutear (11 y 13 de `qwen2.5:7b`), decir que no hay corrientazo (11), pedir la dirección en un pedido para recoger y escribir "le lo llevemos".

### Costo

La corrida 3 de `qwen3.5:4b` hizo 98 llamadas al modelo, con unos 136.000 tokens de entrada y 4.500 de salida. Con los precios de Claude Haiku 5.5 (US$0,10 por millón de entrada y US$0,50 por millón de salida) costaría cerca de US$0,02. Claude cuenta los tokens de otra forma, así que es solo una referencia.
