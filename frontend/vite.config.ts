import { defineConfig } from 'vite'
import react from '@vitejs/plugin-react'

export default defineConfig({
  plugins: [react()],
  server: {
    proxy: {
      // In dev (Vite), forward /api/* to the ASP.NET Core backend.
      // In production, nginx handles this proxy instead.
      '/api': {
        target: 'http://localhost:5191',
        changeOrigin: true,
      },
    },
  },
})
