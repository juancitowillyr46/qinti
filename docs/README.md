# Qinti: documentación técnica

Diseño del agente y de su API, consolidado en las sesiones de análisis del 24 de diciembre de 2026. Estos documentos son la base de la v0.1, cuyo plan en 9 hitos está en `PLAN.md` (sección "Cadena mínima (v0.1)"). El código vive en `apps/api/` desde el hito 1, el esqueleto de la API.

El contexto del negocio y las decisiones cerradas están en [`CLAUDE.md`](../CLAUDE.md); las fases y las tareas, en [`PLAN.md`](../PLAN.md).

## Índice

| Archivo | Contenido |
|---|---|
| [architecture.md](architecture.md) | Stack, estructura de la API, orden de trabajo (consola, simulador, WhatsApp), flujo de un mensaje, el agente, los canales, el contrato de la v0.1 y lo que queda fuera |
| [data-model.md](data-model.md) | Convenciones, relaciones, diccionario de las 19 tablas con ejemplos y estados del pedido |
| [security.md](security.md) | Las dos puertas (portal y webhook), las 5 barreras, un mensaje por dentro, Supabase, reglas del agente y el simulador |
| [conventions.md](conventions.md) | Idioma y nombres, código .NET (estilo, comentarios, slices, entidades y concurrencia), API REST, commits, ramas y PR, y TypeScript y React |
| [testing.md](testing.md) | Estrategia mínima de pruebas y evaluación del modelo |

Documentos del producto:

| Archivo | Contenido |
|---|---|
| [BRIEF_DEMO.md](BRIEF_DEMO.md) | Marca, logo, maqueta del chat y guion (fase 0) |
| [courier-flow.md](courier-flow.md) | Flujo del domiciliario |
| [faq.md](faq.md) | Preguntas frecuentes de los dueños |

## Ubicación en el repositorio

| Qué | Dónde |
|---|---|
| Contexto del negocio y decisiones | `CLAUDE.md` |
| Fases, tareas y lista de ideas | `PLAN.md` |
| Diseño técnico | `docs/` (este índice y un archivo por tema) |
| Reglas para trabajar en la API | `apps/api/CLAUDE.md` |
| Reglas para trabajar en el simulador | `apps/simulator/CLAUDE.md` |
| Contrato de la API | `apps/api/openapi/v1.json` (generado) |
| SQL de funciones, políticas, roles y datos de prueba | `database/` |
| Supabase local (CLI fijada en `package.json`) | `supabase/config.jsonc` |
| Maqueta del chat, publicada en Vercel | `demo/chat/` |
| Marca y materiales de venta | `brand/`, `outreach/` |

Algunas carpetas aparecen con su primer archivo, en el paso del plan que las necesita.

Cada cambio actualiza en el mismo commit los documentos de `docs/` que afecta. Las decisiones y los riesgos no se repiten aquí: siguen en `CLAUDE.md`.
