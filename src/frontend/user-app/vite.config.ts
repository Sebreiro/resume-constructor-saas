import { fileURLToPath } from "node:url";
import react from "@vitejs/plugin-react";
import { defineConfig } from "vite";

const backendUrl = process.env["BACKEND_URL"] ?? "http://localhost:5080";

export default defineConfig({
  plugins: [react()],
  publicDir: false,
  resolve: {
    alias: {
      "@": fileURLToPath(new URL("./src", import.meta.url)),
    },
  },
  server: {
    port: 5173,
    strictPort: true,
    // The dev server forwards two paths to the backend, each as it came: the routes of the product, and the page
    // of the local stand-in for Google sign-in, which the backend serves in development only. The list is pinned
    // by tooling/dev-server-forward.test.ts.
    proxy: {
      "/api/": { target: backendUrl },
      "/dev/google-stand-in/": { target: backendUrl },
    },
  },
});
