import { http, HttpResponse } from 'msw/http';
import { describe, expect, it } from 'vitest';
import { mockServer } from '../mocks/test-setup';
import { AppError } from './app-error';
import { activitiesGet, activitiesJoin } from './generated';

const activity = '*/api/activities/:id';
const get = (signal?: AbortSignal) => activitiesGet({ path: { id: 'a/b' }, signal });

describe('the generated client', () => {
  it('gives the data, and nothing for an answer without content', async () => {
    mockServer.use(
      http.get(activity, ({ params }) => HttpResponse.json({ id: params.id })),
      http.put(`${activity}/attendance`, () => new HttpResponse(null, { status: 204 })),
    );
    await expect(get()).resolves.toMatchObject({ data: { id: 'a/b' } });
    await expect(activitiesJoin({ path: { id: '1' } })).resolves.toMatchObject({ data: {} });
  });

  it('throws what the server has refused as an AppError', async () => {
    const body = { requestId: 'R-1', error: 'ActivityNotFound', message: 'It is gone.' };
    mockServer.use(http.get(activity, () => HttpResponse.json(body, { status: 404 })));
    const error = await get().catch((thrown: unknown) => thrown);
    expect(error).toBeInstanceOf(AppError);
    expect(error).toMatchObject({
      kind: 'notFound',
      code: 'ActivityNotFound',
      message: 'It is gone.',
      requestId: 'R-1',
    });
  });

  it('is offline without an answer, also when it breaks off in the middle', async () => {
    mockServer.use(http.get(activity, () => HttpResponse.error()));
    await expect(get()).rejects.toMatchObject({ kind: 'offline' });

    const broken = new ReadableStream({
      start(controller) {
        controller.enqueue(new TextEncoder().encode('{"id":'));
        controller.error(new TypeError('The connection was lost.'));
      },
    });
    mockServer.use(http.get(activity, () => new HttpResponse(broken)));
    await expect(get()).rejects.toMatchObject({ kind: 'offline' });
  });

  it('does not call a request that the page has stopped an error of the connection', async () => {
    const stop = new AbortController();
    mockServer.use(
      http.get(activity, () => {
        stop.abort();
        return HttpResponse.json({});
      }),
    );
    await expect(get(stop.signal)).rejects.toMatchObject({ name: 'AbortError' });
  });

  it('does not take the page of a proxy for data', async () => {
    mockServer.use(http.get(activity, () => HttpResponse.html('<h1>Please sign in</h1>')));
    await expect(get()).rejects.toThrow();
  });
});
