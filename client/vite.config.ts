import adapter from "@sveltejs/adapter-node";
import { sveltekit } from "@sveltejs/kit/vite";
import { vitePreprocess } from "@sveltejs/vite-plugin-svelte";
import tailwindcss from "@tailwindcss/vite";
import { defineConfig, type ServerOptions, type UserConfig } from "vite";

export default defineConfig(({ mode }) => {
    const isDev = mode === "development";

    const plugins: UserConfig["plugins"] = [
        tailwindcss(),
        sveltekit({
            adapter: adapter({ precompress: true }),
            alias: {
                "@/common": "../common/src"
            },
            files: {
                assets: "public"
            },
            preprocess: vitePreprocess()
        })
    ];

    const serverOptions: ServerOptions = {
        port: 3000,
        strictPort: true,
        host: "127.0.0.1",
        proxy: {
            "/api": {
                // `bun dev:local` runs its own API on another port.
                target: process.env.API_URL ?? "http://127.0.0.1:5096",
                changeOrigin: true,
                secure: false
            }
        }
    };

    return {
        css: {
            devSourcemap: isDev
        },
        json: {
            stringify: true
        },
        plugins,
        server: serverOptions,
        preview: serverOptions
    };
});
