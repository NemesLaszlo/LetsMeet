import { startPage } from './brand';

/**
 * The page to go to after signing in. Only a path of this application counts. A browser reads `//name` and `/\name` as another site, and
 * such a path can also come out of dots, as in `/x/..//evil.example`, so the finished path is checked too.
 */
export function safePath(value: string | null | undefined): string {
  if (!value?.startsWith('/')) return startPage;
  try {
    const { origin, pathname, search, hash } = new URL(value, location.origin);
    const path = pathname + search + hash;
    return origin === location.origin && !/^\/[/\\]/.test(path) ? path : startPage;
  } catch {
    return startPage;
  }
}
