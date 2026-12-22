import { defineConfig } from "vite";

export default defineConfig({
  build: { outDir: "../src/Dunya20.Web/wwwroot", emptyOutDir: true },
  server: { proxy: { "/api": "http://localhost:5080" } },
});
