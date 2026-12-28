import { defineConfig } from 'vite'
import vue from '@vitejs/plugin-vue'

export default defineConfig({
  plugins: [vue()],
  build: {
    rollupOptions: {
      output: {
        manualChunks(id) {
          if (id.includes('/node_modules/zrender/')) return 'charts-renderer'
          if (id.includes('/node_modules/echarts/')) return 'charts'
        },
      },
    },
  },
  server: {
    port: 5173,
    strictPort: true,
    proxy: {
      '/api': { target: 'http://localhost:5180', changeOrigin: true },
      '/hubs': { target: 'http://localhost:5180', changeOrigin: true, ws: true },
      '/health': {
        target: 'http://localhost:5180',
        changeOrigin: true,
      },
    },
  },
})
