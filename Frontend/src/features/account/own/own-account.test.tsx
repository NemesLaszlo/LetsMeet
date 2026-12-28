import { screen, waitFor } from '@testing-library/react';
import { http, HttpResponse } from 'msw/http';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { refuse } from '../../../mocks/answers';
import { openApp } from '../../../mocks/render';
import { mockServer } from '../../../mocks/test-setup';
import { emptyZip } from './mocks';

it('has its page', async () => {
  openApp('/account', { user: 'bob' });
  expect(await screen.findByRole('heading', { level: 1 })).toHaveTextContent('Account');
  expect(document.title).toBe('Account · LetsMeet');
});

/** The start of a file, and then the connection is gone. */
function brokenOff() {
  const parts = [emptyZip.slice(0, 4)];
  const body = new ReadableStream<Uint8Array>({
    pull(controller) {
      const part = parts.shift();
      if (part) controller.enqueue(part);
      else controller.error(new TypeError('network error'));
    },
  });
  return new HttpResponse(body, { headers: { 'Content-Type': 'application/zip' } });
}

describe('downloading my data', () => {
  /** What the browser was given to store. */
  let saved: { name: string; file: Blob }[];
  const button = () => screen.findByRole('button', { name: 'Download my data' });
  const exported = '*/api/members/me/export';

  beforeEach(() => {
    saved = [];
    let file: Blob;
    URL.createObjectURL = vi.fn((one: Blob) => {
      file = one;
      return 'blob:data';
    });
    URL.revokeObjectURL = vi.fn();
    vi.spyOn(HTMLAnchorElement.prototype, 'click').mockImplementation(function (
      this: HTMLAnchorElement,
    ) {
      if (this.href === 'blob:data') saved.push({ name: this.download, file });
    });
  });
  afterEach(() => vi.restoreAllMocks());

  it('gives the file of the server to the browser, with its name', async () => {
    const { user } = openApp('/account', { user: 'bob' });
    await user.click(await button());
    expect(await screen.findByText('Your data is in your downloads.')).toBeInTheDocument();
    expect(saved).toHaveLength(1);
    expect(saved[0]!.name).toBe('letsmeet-data.zip');
    expect(new Uint8Array(await saved[0]!.file.arrayBuffer())).toEqual(emptyZip);
  });

  it('says that it is being prepared, and asks the server only once', async () => {
    let release!: () => void;
    const held = new Promise<void>((resolve) => (release = resolve));
    const asked = vi.fn();
    const { user } = openApp('/account', { user: 'bob' });
    mockServer.use(
      // Answers nothing itself, so that the next handler does.
      http.get(exported, async () => {
        asked();
        await held;
      }),
    );
    await user.click(await button());
    expect(
      await screen.findByText('Your file is being prepared and downloaded.'),
    ).toBeInTheDocument();
    await user.click(await button());
    release();
    await screen.findByText('Your data is in your downloads.');
    expect(asked).toHaveBeenCalledOnce();
    expect(
      screen.queryByText('Your file is being prepared and downloaded.'),
    ).not.toBeInTheDocument();
  });

  it.each([
    [
      'the photos cannot be read',
      () => refuse(503, 'FileStoreUnavailable', 'The file store does not answer.'),
      /^Photos cannot be reached right now/,
    ],
    [
      'something else answers',
      () => HttpResponse.html('<h1>Sign in to the network</h1>'),
      /^The server has a problem/,
    ],
    ['the server is gone', () => HttpResponse.error(), /^The server cannot be reached/],
    ['the file breaks off', () => brokenOff(), /^The server cannot be reached/],
  ])('says so when %s, and stores nothing', async (_, reply, text) => {
    const { user } = openApp('/account', { user: 'bob' });
    mockServer.use(http.get(exported, reply));
    await user.click(await button());
    expect(await screen.findByText(text)).toBeInTheDocument();
    expect(saved).toHaveLength(0);
    await waitFor(async () => expect(await button()).toHaveAttribute('aria-disabled', 'false'));
  });
});
