import { defineConfig } from '@hey-api/openapi-ts';

/** `npm run api` writes the client from the contract of the server, which the build of the backend writes. */
export default defineConfig({
  input: '../Backend/LetsMeet/openapi.json',
  output: 'src/api/generated',
  plugins: [
    {
      name: '@hey-api/client-fetch',
      runtimeConfigPath: './src/api/client-config',
      throwOnError: true,
    },
    '@hey-api/typescript',
    '@hey-api/sdk',
    '@tanstack/react-query',
  ],
});
