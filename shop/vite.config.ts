import { fileURLToPath, URL } from 'node:url'
import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

const api = process.env.CENVO_API_URL ?? 'http://localhost:5000'

// Customer app. Runs next to the staff app (:5173, sometimes :5174) and talks only to /api/shop.
export default defineConfig({
  plugins: [react(), tailwindcss()],
  resolve: { alias: { '@': fileURLToPath(new URL('./src', import.meta.url)) } },
  server: {
    port: 5180,
    proxy: { '/api': api },
  },
})
