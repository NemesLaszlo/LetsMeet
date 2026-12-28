export type ErrorKind =
  | 'offline'
  | 'invalid'
  | 'unauthorized'
  | 'forbidden'
  | 'notFound'
  | 'conflict'
  | 'tooMany'
  | 'server'
  | 'unexpected';

const texts: Record<ErrorKind, string> = {
  offline: 'The server cannot be reached. Check your connection and try again.',
  invalid: 'Some of the values are not valid.',
  unauthorized: 'Please sign in again.',
  forbidden: 'You do not have permission to do this.',
  notFound: 'This does not exist, or it was deleted.',
  conflict: 'Somebody else changed this in the meantime. Reload the page and try again.',
  tooMany: 'Too many attempts. Wait a moment and try again.',
  server: 'The server has a problem. Try again in a few minutes.',
  unexpected: 'Something went wrong. Try again.',
};

/**
 * Errors inside the server that need a text of their own, by the code. Every other refusal brings its text along, and every other error inside
 * the server gets the general one.
 */
const textsByCode = new Map([
  ['FileStoreUnavailable', 'Photos cannot be reached right now. Try again in a few minutes.'],
]);

interface Details {
  message?: string | null;
  /** The code of the server, for example `ActivityStarted`. */
  code?: string | null;
  fields?: Record<string, string>;
  requestId?: string | null;
  cause?: unknown;
}

/** The only kind of error that pages see. `message` can be shown as it is. */
export class AppError extends Error {
  readonly kind: ErrorKind;
  readonly code: string | null;
  /** Texts for single fields, by the name of the field in the request. */
  readonly fields: Record<string, string>;
  /** Finds the request in the log files of the server. */
  readonly requestId: string | null;

  constructor(kind: ErrorKind, details: Details = {}) {
    super(details.message || texts[kind], { cause: details.cause });
    this.name = 'AppError';
    this.kind = kind;
    this.code = details.code ?? null;
    this.fields = details.fields ?? {};
    this.requestId = details.requestId ?? null;
  }
}

/** Turns anything that was thrown into an `AppError`. */
export function toAppError(error: unknown): AppError {
  return error instanceof AppError ? error : new AppError('unexpected', { cause: error });
}

/** Reads a refused answer. The body is `{ requestId, error, message, details }`, or anything when a proxy wrote it. */
export function errorFromAnswer(status: number, body: unknown): AppError {
  if (!isRecord(body)) return new AppError(kindOf(status));
  const code = textOf(body.error);
  const ownText = textsByCode.get(code ?? '');
  // Such an answer has the status of a server that is away, but this one has answered.
  const kind = ownText ? 'server' : kindOf(status);
  // A text about an error inside the server helps nobody who uses the page.
  const internal = kind === 'server' || kind === 'offline';
  return new AppError(kind, {
    message: internal ? ownText : textOf(body.message),
    code,
    fields: fieldsOf(body.details),
    requestId: textOf(body.requestId),
  });
}

function kindOf(status: number): ErrorKind {
  switch (status) {
    case 502:
    case 503:
    case 504:
      return 'offline';
    case 400:
    case 413:
    case 422:
      return 'invalid';
    case 401:
      return 'unauthorized';
    case 403:
      return 'forbidden';
    case 404:
      return 'notFound';
    case 409:
      return 'conflict';
    case 429:
      return 'tooMany';
    default:
      return status >= 500 ? 'server' : 'unexpected';
  }
}

function fieldsOf(details: unknown): Record<string, string> {
  if (!isRecord(details)) return {};
  const fields: Record<string, string> = {};
  for (const [name, value] of Object.entries(details)) {
    const text: unknown = Array.isArray(value) ? value[0] : value;
    if (typeof text === 'string') fields[name.charAt(0).toLowerCase() + name.slice(1)] = text;
  }
  return fields;
}

function isRecord(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}

function textOf(value: unknown): string | null {
  return typeof value === 'string' && value ? value : null;
}
