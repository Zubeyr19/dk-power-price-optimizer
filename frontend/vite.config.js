import vue from '@vitejs/plugin-vue'
import { defineConfig } from 'vite'

// During development, proxy /api calls to the ASP.NET Core backend so the
// frontend can use same-origin relative URLs.
export default defineConfig({
  plugins: [vue()],
  server: {
    proxy: {
      '/api': {
        target: 'http://localhost:5080',
        changeOrigin: true,
      },
    },
  },
})
