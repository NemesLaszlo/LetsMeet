import { type ErrorKind, toAppError } from '../../api/app-error';

const final: ErrorKind[] = ['notFound', 'forbidden'];

/**
 * What a query has loaded, as long as a page may show it. When loading again fails, the old data stays, but not when the server says that it
 * is gone or forbidden now. For what is outside of `QueryView`, such as the title of the page.
 */
export function shownData<T>(query: {
  data: T | undefined;
  error: unknown;
  isError: boolean;
}): T | undefined {
  return query.isError && final.includes(toAppError(query.error).kind) ? undefined : query.data;
}
