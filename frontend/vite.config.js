import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';
import basicSsl from '@vitejs/plugin-basic-ssl';
import { VitePWA } from 'vite-plugin-pwa';

// `npm run dev:https` sets this so a phone on the LAN gets a secure context (GPS, camera).
const useHttps = Boolean(process.env.VITE_HTTPS);

// https://vitejs.dev/config/
export default defineConfig({
  plugins: [
    react(),
    useHttps && basicSsl(),
    VitePWA({
      registerType: 'autoUpdate',
      manifest: {
        name: 'SmartBus SL',
        short_name: 'SmartBus',
        description: 'Intelligent Transit System',
        theme_color: '#0B1424',
        background_color: '#0B1424',
        display: 'standalone',
        start_url: '/',
        icons: [
          { src: 'pwa-192x192.png', sizes: '192x192', type: 'image/png' },
          { src: 'pwa-512x512.png', sizes: '512x512', type: 'image/png' },
          { src: 'pwa-512x512.png', sizes: '512x512', type: 'image/png', purpose: 'maskable' }
        ]
      },
      workbox: {
        // Precache the built app shell only.
        globPatterns: ['**/*.{js,css,html}'],
        navigateFallbackDenylist: [/^\/api/],
        // Live data, tickets and wallet balances must never come from a cache.
        // Matches on the path, so it also covers the API on another origin (localhost:5000).
        runtimeCaching: [
          {
            urlPattern: ({ url }) => url.pathname.startsWith('/api'),
            handler: 'NetworkOnly'
          }
        ]
      }
    })
  ],
  server: {
    port: 3000,
    host: true,
    proxy: {
      '/api': { target: 'http://localhost:5000', changeOrigin: true }
    }
  }
});

