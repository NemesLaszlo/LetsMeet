import type { RequestHandler } from 'msw';
import { http, HttpResponse } from 'msw/http';
import type { AccountErrorCode } from '../api/account';
import type { ErrorResponseDto } from '../api/generated';

type ErrorCode = ErrorResponseDto['error'] | AccountErrorCode;

/** A refusal in the form of the server: `{ requestId, error, message, details }`. */
export function refuse(
  status: number,
  error: ErrorCode,
  message: string,
  details?: Record<string, string[]>,
) {
  return HttpResponse.json(
    { requestId: '0HNA7QK2M4T1C:0000002B', error, message, details },
    { status },
  );
}

/** What the generated client knows of an operation: `ActivitiesGetData`. */
interface Operation {
  url: string;
  path?: unknown;
  body?: unknown;
}

interface Asked<Data extends Operation> {
  path: Data['path'];
  /** Always text, as in the address. */
  query: URLSearchParams;
  body: () => Promise<Data['body']>;
}

type Reply<Responses> = Responses[keyof Responses] | Response;

/**
 * Answers an operation of the contract: `answer<ActivitiesGetData, ActivitiesGetResponses>('get', '/api/activities/{id}', …)`. The types
 * refuse an address, a parameter or an answer that the server does not have. Without a value the answer is 204.
 */
export function answer<Data extends Operation, Responses>(
  method: 'get' | 'post' | 'put' | 'delete',
  url: Data['url'],
  reply: (asked: Asked<Data>) => Reply<Responses> | Promise<Reply<Responses>>,
): RequestHandler {
  const pattern = `*${url.replace(/\{(\w+)\}/g, ':$1')}`;
  return http[method](pattern, async ({ params, request }) => {
    const value = await reply({
      path: params as Data['path'],
      query: new URL(request.url).searchParams,
      body: () => request.json() as Promise<Data['body']>,
    });
    if (value instanceof Response) return value;
    if (value === undefined) return new HttpResponse(null, { status: 204 });
    return HttpResponse.json(value as object);
  });
}
