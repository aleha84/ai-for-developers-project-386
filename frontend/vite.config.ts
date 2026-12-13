import react from '@vitejs/plugin-react'
import { defineConfig } from 'vitest/config'

const backendUrl = 'http://localhost:5000'

const backendProxy = {
  '/api': backendUrl,
  '/health': backendUrl,
}

// https://vite.dev/config/
export default defineConfig({
  plugins: [react()],
  server: {
    proxy: backendProxy,
  },
  preview: {
    port: 5173,
    strictPort: true,
    proxy: backendProxy,
  },
  test: {
    environment: 'jsdom',
    setupFiles: './src/setupTests.ts',
    // Браузерные сценарии Playwright живут в `e2e` и в Vitest не запускаются.
    include: ['src/**/*.{test,spec}.{ts,tsx}'],
  },
})
