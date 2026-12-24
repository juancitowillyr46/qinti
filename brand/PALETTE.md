# Qinti: paleta y tipografía

Fuente de verdad para el código: `brand/tokens.css`. Este documento explica cuándo usar cada color.

## Colores base (del brief)
| Nombre | Hex | Uso |
|---|---|---|
| Esmeralda | `#0E9F6E` | Color principal: cuerpo del colibrí, rellenos, íconos, texto grande (24 px o más, o 19 px en negrita). |
| Magenta | `#D6336C` | Acento pequeño: garganta del colibrí, detalles. Fondo de botones con texto blanco. |
| Tinta | `#14201B` | Texto, pico del colibrí, palabra "Qinti". |
| Fondo | `#F7F7F2` | Fondo general claro. |

## Tonos derivados (propuestos para cumplir AA en texto)
El esmeralda y el magenta base no llegan a 4,5:1 como texto normal sobre fondos claros. Para texto pequeño se usan estos tonos más oscuros, de la misma familia:

| Nombre | Hex | Uso |
|---|---|---|
| Esmeralda profundo | `#0B7A55` | Texto y enlaces en esmeralda; botón esmeralda con texto blanco. |
| Magenta profundo | `#B4245A` | Texto en magenta. |
| Tinta suave | `#5B6B64` | Texto secundario: horas, notas, etiquetas. |
| Magenta suave | `#FBE6EE` | Burbuja del cliente en la maqueta. |
| Esmeralda suave | `#E3F4EC` | Burbuja del dueño (modo administrador). |
| Blanco | `#FFFFFF` | Burbuja del negocio y tarjetas. |

## Contraste (WCAG 2.1)
AA exige 4,5:1 para texto normal y 3:1 para texto grande y elementos gráficos.

| Texto | Fondo | Razón | Texto normal | Texto grande / gráfico |
|---|---|---|---|---|
| Tinta | Fondo | 15,61 | Sí | Sí |
| Tinta | Blanco | 16,77 | Sí | Sí |
| Tinta | Magenta suave | 14,10 | Sí | Sí |
| Tinta | Esmeralda suave | 14,71 | Sí | Sí |
| Fondo | Tinta | 15,61 | Sí | Sí |
| Esmeralda | Fondo | 3,15 | **No** | Sí |
| Esmeralda | Blanco | 3,39 | **No** | Sí |
| Blanco | Esmeralda | 3,39 | **No** | Sí |
| Magenta | Fondo | 4,30 | **No** | Sí |
| Magenta | Blanco | 4,62 | Sí | Sí |
| Blanco | Magenta | 4,62 | Sí | Sí |
| Esmeralda profundo | Fondo | 4,97 | Sí | Sí |
| Esmeralda profundo | Blanco | 5,34 | Sí | Sí |
| Blanco | Esmeralda profundo | 5,34 | Sí | Sí |
| Magenta profundo | Fondo | 5,85 | Sí | Sí |
| Blanco | Magenta profundo | 6,29 | Sí | Sí |
| Tinta suave | Blanco | 5,63 | Sí | Sí |
| Tinta suave | Fondo | 5,24 | Sí | Sí |
| Tinta suave | Magenta suave | 4,73 | Sí | Sí |
| Tinta suave | Esmeralda suave | 4,94 | Sí | Sí |

## Reglas
- Nunca poner texto pequeño en esmeralda base ni texto blanco pequeño sobre esmeralda base: usar esmeralda profundo.
- Sin degradados ni sombras en el logo.
- No combinar un globo de chat con el esmeralda en piezas de marca: se confunde con la identidad de WhatsApp.

## Tipografía
- **Nunito** (licencia SIL Open Font License), pesos 400 y 800. En la maqueta va incrustada para que funcione sin conexión.
- Respaldo: `system-ui, "Segoe UI", Roboto, sans-serif`.
- La palabra "Qinti" del logo está dibujada a mano en SVG; no depende de ninguna fuente.
- Texto mínimo de 16 px en la maqueta.

## Logo
- `logo/qinti-square.svg`: perfil de Instagram (con fondo, margen seguro para el recorte circular).
- `logo/qinti-horizontal.svg`: a color, fondo transparente.
- `logo/qinti-mono.svg`: una sola tinta (`currentColor`); el ojo es un hueco real, sirve sobre fondos claros y oscuros.
- `logo/qinti-profile-1080.png`: exportado del cuadrado, 1080 × 1080.
