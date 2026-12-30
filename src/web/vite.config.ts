import { dirname, resolve } from "node:path";
import { fileURLToPath } from "node:url";
import { defineConfig } from "vite";

const raiz = dirname(fileURLToPath(import.meta.url));

export default defineConfig({
  base: "./",
  build: {
    outDir: "dist",
    emptyOutDir: true,
    rollupOptions: {
      input: {
        inicio: resolve(raiz, "index.html"),
        login: resolve(raiz, "login.html"),
        registro: resolve(raiz, "registro.html"),
        recuperar: resolve(raiz, "recuperar.html"),
        panel: resolve(raiz, "panel.html"),
        privacidad: resolve(raiz, "privacidad.html"),
        terminos: resolve(raiz, "terminos.html")
      }
    }
  }
});
