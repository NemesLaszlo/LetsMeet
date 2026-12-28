import { Readable } from 'node:stream';
import { getResponse, type RequestHandler } from 'msw';
import type { Plugin } from 'vite';

/**
 * `npm run dev:mocks`: the development server answers `/api` itself, with the same answers as the tests. MOCKS holds a scenario as JSON,
 * for example `{"user":"sam"}`; without it, the administrator Ava is signed in. There is no hub, so the comments say "Reconnecting" and
 * ask every five seconds.
 */
export function mockServer(): Plugin {
  return {
    name: 'mock-server',
    apply: 'serve',
    async configureServer(server) {
      const { createStandIn } = await server.ssrLoadModule('/src/mocks/handlers.ts');
      const { handlers }: { handlers: RequestHandler[] } = createStandIn(
        JSON.parse(process.env.MOCKS ?? '{"user":"ava"}'),
      );

      server.middlewares.use(async (incoming, outgoing, next) => {
        if (!incoming.url?.startsWith('/api/')) return next();
        const { method = 'GET', headers } = incoming;
        const hasBody = method !== 'GET' && method !== 'HEAD';
        const answer = await getResponse(
          handlers,
          new Request(new URL(incoming.url, `http://${headers.host}`), {
            method,
            headers: headers as Record<string, string>,
            body: hasBody ? (Readable.toWeb(incoming) as ReadableStream) : undefined,
            duplex: 'half',
          } as RequestInit),
        );
        outgoing.statusCode = answer?.status ?? 404;
        answer?.headers.forEach((value, name) => outgoing.setHeader(name, value));
        outgoing.end(new Uint8Array((await answer?.arrayBuffer()) ?? new ArrayBuffer()));
      });
    },
  };
}
