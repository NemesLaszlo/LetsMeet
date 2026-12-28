import { createClient } from '@hey-api/openapi-ts';
import { readdirSync, readFileSync } from 'node:fs';
import { join } from 'node:path';
import config from './openapi-ts.config.ts';

/*
 * `npm run api:check` fails when the client in `src/api/generated` is not the one that the contract gives today: the contract has changed, or
 * somebody has edited the client by hand. It needs no git, so it also works before a commit.
 */
const folder = join(import.meta.dirname, 'src/api/generated');

function read(): Map<string, string> {
  const files = readdirSync(folder, { recursive: true, withFileTypes: true });
  const paths = files
    .filter((file) => file.isFile())
    .map((file) => join(file.parentPath, file.name));
  return new Map(paths.map((path) => [path, readFileSync(path, 'utf8')]));
}

const before = read();
await createClient(await config);
const after = read();
const changed = [...new Set([...before.keys(), ...after.keys()])].filter(
  (path) => before.get(path) !== after.get(path),
);
if (changed.length > 0) {
  console.error(`The client did not fit the contract. It is written again: ${changed.join(', ')}`);
  process.exitCode = 1;
}
