import { defineConfig } from "vitest/config";
import { fileURLToPath } from "node:url";
try { process.loadEnvFile(".env.local"); } catch {}
export default defineConfig({
  resolve: { alias: { "@": fileURLToPath(new URL(".", import.meta.url)) } },
  test: { include: ["tests/**/*.test.ts"], testTimeout: 30000 },
});
