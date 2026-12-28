import type { Plugin } from 'vite';
import { defaultName } from '../src/shared/brand.ts';

/** Puts the name of the application into `index.html`, so that it is written in one place only. */
export function appHtml(): Plugin {
  return {
    name: 'app-html',
    transformIndexHtml: (html) => html.replaceAll('%APP_NAME%', defaultName),
  };
}
