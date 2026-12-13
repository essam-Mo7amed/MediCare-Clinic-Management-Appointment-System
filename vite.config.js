import { fileURLToPath } from 'node:url';
import { defineConfig } from 'vite';
import react from '@vitejs/plugin-react';

const sourceDirectory = fileURLToPath(new URL('./src', import.meta.url));

export default defineConfig({
  base: './',
  server: {
watch: { ignored: ['**/.vs/**'] },
    proxy: {
      '/api': {
        target: process.env.MEDICARE_API_TARGET || 'http://localhost:5001',
        changeOrigin: true,
        ws: true,
      },
    },
  },
  plugins: [react()],
  resolve: {
    alias: {
      '@': sourceDirectory,
    },
  },
  test: {
    environment: 'node',
    include: ['src/logic/**/*.test.js'],
  },
});
