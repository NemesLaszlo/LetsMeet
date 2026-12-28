import { screen, waitFor, within } from '@testing-library/react';
import { http } from 'msw/http';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { answer, refuse } from '../../mocks/answers';
import { openApp } from '../../mocks/render';
import { mockServer } from '../../mocks/test-setup';
import * as time from '../../shared/activity/time';
import type { ActivitiesListData, ActivitiesListResponses } from '../../api/generated';

const cards = () => screen.queryAllByRole('article');
const loaded = () => waitFor(() => expect(cards()).not.toHaveLength(0));

/** The addresses that the page has asked for. */
function watchLists(): URLSearchParams[] {
  const asked: URLSearchParams[] = [];
  mockServer.events.on('request:start', ({ request }) => {
    const { pathname, searchParams } = new URL(request.url);
    if (pathname === '/api/activities') asked.push(searchParams);
  });
  return asked;
}
afterEach(() => mockServer.events.removeAllListeners());

describe('the list', () => {
  it('has a heading for each day and loads its next part with the button', async () => {
    const { user } = openApp('/activities', { user: 'bob' });
    await loaded();
    expect(cards()).toHaveLength(20);
    const tomorrow = screen.getByRole('heading', { level: 2, name: /^Tomorrow, / });
    const names = within(tomorrow.parentElement!).getAllByRole('heading', { level: 3 });
    expect(names.map((name) => name.textContent)).toEqual([
      'Museum night',
      'Late film: The Harbor',
    ]);

    await user.click(screen.getByRole('button', { name: 'More activities' }));
    await waitFor(() => expect(cards().length).toBeGreaterThan(20));
    expect(screen.queryByRole('button', { name: 'More activities' })).not.toBeInTheDocument();
  });

  it('groups by the day of the reader, not by the one of the place', async () => {
    // The film begins at 20:30 in Budapest, when it is the next day in Tokyo.
    vi.spyOn(time, 'readerZone').mockReturnValue('Asia/Tokyo');
    openApp('/activities', { user: 'bob' });
    const film = (await screen.findByRole('link', { name: /Late film/ })).closest('article')!;
    const [, placeDay] = /\((\w+, \w+ \d+)/.exec(film.textContent)!;
    const heading = within(film.closest('section')!).getByRole('heading', { level: 2 });
    const [, month, day] = /, (\w{3})\w* (\d+), \d+$/.exec(heading.textContent)!;
    expect(placeDay).toBeTruthy();
    expect(`${month} ${day}`).not.toBe(placeDay!.split(', ')[1]);
  });

  it('keeps the filter in the address', async () => {
    const asked = watchLists();
    const { user, address } = openApp('/activities', { user: 'jane' });
    await loaded();
    await user.click(screen.getByRole('radio', { name: 'Hosting' }));
    await waitFor(() => expect(address()).toBe('/activities?show=Hosting'));
    await waitFor(() => expect(asked.at(-1)?.get('filter')).toBe('Hosting'));
    await waitFor(() => {
      for (const card of cards()) expect(card).toHaveTextContent('Hosted by you');
    });
  });

  it('asks for the picked day as a moment on the clock of the reader', async () => {
    const asked = watchLists();
    openApp('/activities?from=2031-01-14', { user: 'bob' });
    expect(await screen.findByText('Nothing from this day on')).toBeInTheDocument();
    expect(asked.at(-1)?.get('from')).toBe('2031-01-13T23:00:00.000Z');
  });

  it.each(['/activities?from=2031-02-30&show=Nothing', '/activities?from=soon'])(
    'ignores what makes no sense in %s',
    async (path) => {
      const asked = watchLists();
      openApp(path, { user: 'bob' });
      await loaded();
      expect(asked.at(-1)?.get('from')).toBeNull();
      expect(asked.at(-1)?.get('filter')).toBe('All');
    },
  );

  it.each([
    ['', 'Nothing is coming up'],
    ['?show=Going', 'You have no plans yet'],
    ['?show=Hosting', 'You are not hosting anything'],
  ])('says what to do when %s is empty', async (search, text) => {
    openApp(`/activities${search}`, { user: 'zoe' });
    mockServer.use(
      answer<ActivitiesListData, ActivitiesListResponses>('get', '/api/activities', () => ({
        items: [],
        nextCursor: null,
      })),
    );
    expect(await screen.findByText(text)).toBeInTheDocument();
  });

  it('keeps what it has when the next part fails', async () => {
    const { user } = openApp('/activities', { user: 'bob' });
    await loaded();
    mockServer.use(
      http.get('*/api/activities', () => refuse(500, 'Unexpected', 'This is a test.'), {
        once: true,
      }),
    );
    await user.click(screen.getByRole('button', { name: 'More activities' }));
    const again = await screen.findByRole('button', { name: 'Try again' });
    expect(cards()).toHaveLength(20);
    await user.click(again);
    await waitFor(() => expect(cards().length).toBeGreaterThan(20));
  });

  it.each([
    [500 as const, 'This could not be loaded'],
    ['offline' as const, 'No connection'],
  ])('with %s says what is wrong', async (how, title) => {
    openApp('/activities', { user: 'bob', broken: [{ path: '/api/activities', how }] });
    expect(await screen.findByText(title)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Try again' })).toBeInTheDocument();
  });
});
