# CLAUDE.md (apps/simulator)

Reglas propias del simulador. El contexto del negocio está en el `CLAUDE.md` de la raíz; el diseño, en `docs/architecture.md` (sección 9), y las convenciones, en `docs/conventions.md` (sección 5).

La app todavía no existe: se crea en el paso 2 del plan de la v0.1, después de la consola. Estas reglas valen desde ese momento.

## Qué es

Una app Expo (React Native) que se abre en el navegador y muestra cuatro celulares (cliente, caja, domiciliario y dueño) conectados a la API real. Sirve para probar el agente a ojo, como se verá en WhatsApp. **Nunca se publica:** corre solo con el servidor de desarrollo de Expo.

## Estructura

- Expo SDK 58 (React Native 0.88, React 19.3), `react-native-web`, Expo Router, NativeWind v5 y TypeScript, como el móvil de `academy-platform`, pero sin Supabase ni gluestack.
- `app/`: rutas delgadas que solo montan la pantalla de su feature. `app/_layout.tsx` monta los proveedores y carga la fuente de la marca (Nunito).
- `src/features/<feature>/` (`screens/`, `components/`, `api.ts`, `hooks/`) y `src/shared/` (`ui/`, `theme/`). Una feature no importa otra, y `shared/` no importa features. Alias `@/` = `src/`.
- Archivos en `kebab-case` (`chat-bubble.tsx`); las rutas, con los nombres que pide Expo Router (`_layout.tsx`, `index.tsx`, `[phone].tsx`).

## Reglas

- **La demo es la referencia visual, no una dependencia.** No se importa nada de `demo/chat/`: las burbujas, los botones, las listas y las tarjetas se reescriben en React. La demo de venta no cambia por culpa del simulador.
- **Estilo genérico, sin imitar a WhatsApp** (ni logo, ni nombre, ni íconos, ni ticks, ni fondo con dibujos). El comprobante es un recuadro genérico, como en la demo.
- **Dibuja `OutboundMessage` tal como llega** (`docs/architecture.md`, sección 7) y no decide nada: los precios, los destinatarios y los límites de WhatsApp viven en la API.
- **Responsive:** en el PC, los cuatro celulares lado a lado; en un celular, uno a la vez, con pestañas.
- **SSE con el `EventSource` del navegador.** En la app nativa haría falta una librería; se decide solo si se usa.
- **`EXPO_PUBLIC_*` solo con valores públicos** (la URL de la API). Sin secretos: quedan en el navegador.
- Textos de la interfaz en español y de usted (la academia usa tú).

## Estilos

Solo los tokens de `global.css`, que salen de `brand/tokens.css`: colores, radios, tipografía y espacios en base 4. La paleta de Tailwind se quita, como en la academia, y no se usan valores escritos a mano (`bg-[#fff]`, `h-[52px]`).

## Versiones fijadas

Las mismas de la academia:
- `nativewind` 5.0.0-rc.2, `react-native-css` 4.0.0-rc.1 y `lightningcss` 1.30.1: otra versión de `lightningcss` rompe la compilación del CSS.
- ESLint 9: `eslint-plugin-react` (de `eslint-config-expo`) no funciona con ESLint 10.
- `nativewind-env.d.ts` lo genera Metro y se sube al repositorio.
- Las dependencias de Expo se agregan con `npx expo install`, no con `pnpm add`. Como `npx expo install` llama a `pnpm` directamente, en esa terminal: `corepack enable --install-directory <carpeta temporal>` y esa carpeta al inicio del PATH, solo para ese comando.

## Pruebas

Sin pruebas automatizadas al inicio: typecheck y lint en el CI (`docs/testing.md`, sección 6). Lo que puede romperse en silencio se prueba en la API.

## Comandos

Desde `apps/simulator`:

```bash
corepack pnpm start       # servidor de Expo; la tecla w abre el navegador
corepack pnpm typecheck
corepack pnpm lint
```

Antes, Supabase local (`corepack pnpm db:start` desde la raíz) y la API en `Development`.
