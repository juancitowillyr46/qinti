import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

// Vite serves the page in development and passes /api to the API, so both share an address and there is no CORS.
// It listens only on localhost: the webhook's tunnel (hito 9) exposes the API's port, never this one.
export default defineConfig({
  plugins: [react()],
  server: {
    port: 5173,
    strictPort: true,
    proxy: { "/api": { target: "http://localhost:5070", changeOrigin: true } },
  },
});
