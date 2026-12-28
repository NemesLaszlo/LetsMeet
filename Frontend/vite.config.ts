import react from '@vitejs/plugin-react';
import { defineConfig } from 'vitest/config';
import { appHtml } from './vite/app-html.ts';
import { mockServer } from './vite/mock-server.ts';

/** The port of the development server. PORT moves it, so that several copies of the repository can run at once. */
const port = Number(process.env.PORT ?? 4230);
const backend = process.env.BACKEND ?? 'http://localhost:5300';

export default defineConfig(({ mode }) => {
  const mocks = mode === 'mocks';
  return {
    plugins: [react(), appHtml(), mocks && mockServer()],
    server: {
      port,
      strictPort: true,
      proxy: mocks
        ? undefined
        : {
            '/api': { target: backend },
            '/health': { target: backend },
            '/hubs': { target: backend, ws: true },
          },
    },
    // Every address that no file answers is a page, in the development server like on the real one.
    appType: 'spa',
    build: {
      rolldownOptions: {
        output: {
          // The libraries change less often than the application, so browsers keep them after an update.
          codeSplitting: {
            groups: [
              {
                name: 'react',
                test: /node_modules[\\/](react|react-dom|react-router|scheduler|@tanstack)[\\/]/,
              },
              { name: 'mantine', test: /node_modules[\\/](@mantine|@floating-ui)[\\/](?!dates)/ },
            ],
          },
        },
      },
    },
    test: {
      environment: 'jsdom',
      include: ['src/**/*.test.{ts,tsx}', 'eslint.config.test.ts'],
      setupFiles: './src/mocks/test-setup.ts',
      restoreMocks: true,
      // The zone of the browser tests too. A computer in another one must not change what the tests see.
      env: { TZ: 'Europe/Budapest' },
      // The tests start the whole application, which takes long on a busy computer.
      testTimeout: 30_000,
    },
  };
});
