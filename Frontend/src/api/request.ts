import { AppError, errorFromAnswer } from './app-error';

interface Options {
  method?: 'GET' | 'POST' | 'PUT' | 'DELETE';
  body?: unknown;
  signal?: AbortSignal;
}

/**
 * Sends a request to the server and reads its JSON. Everything that goes wrong is thrown as an `AppError`.
 *
 * The generated client replaces the callers of this function. It then gets the two rules that are here: no answer means `offline`, and
 * a refused one goes through `errorFromAnswer`.
 */
export async function request<T>(path: string, options: Options = {}): Promise<T> {
  const { method = 'GET', body, signal } = options;
  let response: Response;
  let text: string;
  try {
    response = await fetch(new URL(path, location.origin), {
      method,
      signal,
      headers: {
        Accept: 'application/json',
        ...(body !== undefined && { 'Content-Type': 'application/json' }),
      },
      body: body === undefined ? undefined : JSON.stringify(body),
    });
    text = await response.text();
  } catch (error) {
    // A request that the page itself has stopped is no error of the connection.
    if (signal?.aborted) throw error;
    throw new AppError('offline', { cause: error });
  }

  const json = parse(text);
  if (!response.ok) throw errorFromAnswer(response.status, json);
  return json as T;
}

function parse(text: string): unknown {
  try {
    return text ? JSON.parse(text) : undefined;
  } catch {
    return undefined;
  }
}
