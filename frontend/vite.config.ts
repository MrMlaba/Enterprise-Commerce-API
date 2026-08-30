import tailwindcss from '@tailwindcss/vite'
import react from '@vitejs/plugin-react'
import { defineConfig } from 'vite'

// https://vite.dev/config/
export default defineConfig({
  plugins: [react(), tailwindcss()],
  server: {
    // Pinned rather than left to Vite's "next free port" fallback — the API's CORS policy
    // (Cors:AllowedOrigins in appsettings.Development.json) is configured for this exact origin.
    port: 5173,
    strictPort: true,
  },
})
