import { HttpResponse } from 'msw/http';

/** A refusal in the form of the server: `{ requestId, error, message, details }`. */
export function refuse(
  status: number,
  error: string,
  message: string,
  details?: Record<string, string[]>,
) {
  return HttpResponse.json(
    { requestId: '0HNA7QK2M4T1C:0000002B', error, message, details },
    { status },
  );
}
