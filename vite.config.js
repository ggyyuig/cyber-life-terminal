import { defineConfig } from "vite";
import react from "@vitejs/plugin-react";
export default defineConfig({
    plugins: [react()],
    // Use relative paths so Electron can load assets from file://
    base: "./",
    server: {
        host: "0.0.0.0",
        proxy: {
            "/api/hotlist": {
                target: "https://api.vvhan.com",
                changeOrigin: true,
                rewrite: (path) => path.replace(/^\/api\/hotlist/, "/api/hotlist"),
            },
        },
    },
    build: {
        outDir: "dist",
        emptyOutDir: true,
    },
});
