import { AppError, errorFromAnswer } from './app-error';
import type { CreateClientConfig } from './generated/client.gen';

/** The settings of the generated client. It reads them when it is loaded. */
export const createClientConfig: CreateClientConfig = (config) => ({
  ...config,
  baseUrl: location.origin,
  // Not guessed from the header: a proxy that answers with a page of its own must not look like data.
  parseAs: 'json',
  fetch: (request) => send(request as Request),
});

/**
 * Everything that goes wrong becomes an `AppError`, for every call of the client. The whole body is read here, because a connection can also
 * break in the middle of an answer.
 */
async function send(request: Request): Promise<Response> {
  let response: Response;
  let body: ArrayBuffer;
  try {
    response = await fetch(request);
    body = await response.arrayBuffer();
  } catch (error) {
    // A request that the page itself has stopped is no error of the connection.
    if (request.signal.aborted) throw error;
    throw new AppError('offline', { cause: error });
  }
  if (!response.ok) {
    throw errorFromAnswer(response.status, parse(body), response.headers.get('Retry-After'));
  }
  // An answer without content must not get one, not even an empty one.
  return new Response(body.byteLength ? body : null, response);
}

function parse(body: ArrayBuffer): unknown {
  try {
    return JSON.parse(new TextDecoder().decode(body));
  } catch {
    return undefined;
  }
}
