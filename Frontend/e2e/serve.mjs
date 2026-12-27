// Serves the built application like the backend does: files as they are, index.html for every other address, and the
// Content-Security-Policy of the plan, so that something it blocks is noticed here. The tests answer /api themselves.
import { existsSync, statSync } from 'node:fs';
import { readFile } from 'node:fs/promises';
import { createServer } from 'node:http';
import { extname, join, normalize, sep } from 'node:path';
import { fileURLToPath } from 'node:url';

const application = fileURLToPath(new URL('../dist', import.meta.url));
/** The page with all shared parts, which is not in the build of the application. */
const parts = fileURLToPath(new URL('../test-results/parts', import.meta.url));

const types = {
  '.html': 'text/html; charset=utf-8',
  '.js': 'text/javascript',
  '.css': 'text/css',
  '.svg': 'image/svg+xml',
};
const policy =
  "default-src 'self'; script-src 'self'; style-src 'self' 'unsafe-inline'; img-src 'self' blob: data:; connect-src 'self'; font-src 'self'; object-src 'none'; base-uri 'self'; frame-ancestors 'none'";

if (!existsSync(join(application, 'index.html'))) {
  throw new Error('There is no build. Run "npm run build" first.');
}

createServer(async (request, response) => {
  const { pathname } = new URL(request.url ?? '/', 'http://localhost');
  if (/^\/(api|hubs)\//.test(pathname)) {
    response.writeHead(404).end();
    return;
  }
  const isPart = pathname.startsWith('/parts/');
  const root = isPart ? parts : application;
  const wanted = normalize(join(root, decodeURIComponent(isPart ? pathname.slice(6) : pathname)));
  const isFile = wanted.startsWith(root + sep) && existsSync(wanted) && statSync(wanted).isFile();
  const file = isFile ? wanted : join(root, 'index.html');
  response.writeHead(200, {
    'Content-Type': types[extname(file)] ?? 'application/octet-stream',
    'Content-Security-Policy': policy,
  });
  response.end(await readFile(file));
}).listen(Number(process.env.PORT ?? 4231), '127.0.0.1');
