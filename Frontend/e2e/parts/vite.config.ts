import react from '@vitejs/plugin-react';
import { fileURLToPath } from 'node:url';
import { defineConfig } from 'vite';

/** Builds the page with all shared parts for the browser tests. */
export default defineConfig({
  root: fileURLToPath(new URL('.', import.meta.url)),
  base: '/parts/',
  publicDir: fileURLToPath(new URL('../../public', import.meta.url)),
  plugins: [react()],
  build: {
    outDir: fileURLToPath(new URL('../../test-results/parts', import.meta.url)),
    emptyOutDir: true,
    chunkSizeWarningLimit: 2000,
  },
});
