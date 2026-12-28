import { screen, waitFor, within } from '@testing-library/react';
import { http } from 'msw/http';
import { describe, expect, it, vi } from 'vitest';
import type { ActivitiesJoinData, ActivitiesJoinResponses } from '../../api/generated';
import { answer, refuse } from '../../mocks/answers';
import { openApp } from '../../mocks/render';
import { mockServer } from '../../mocks/test-setup';
import * as time from '../../shared/activity/time';
import { activityId } from '../../mocks/demo/activities';

/** By the numbers of `demo.ts`. */
const [past, museum, newYork, cider, crowded] = [2, 3, 5, 8, 9].map(
  (number) => `/activities/${activityId(number)}`,
) as [string, string, string, string, string];

const facts = () => screen.findByRole('region', { name: 'When and where' });

describe('the page of an activity', () => {
  it('shows what it is, who goes, and where the comments are', async () => {
    openApp(museum, { user: 'ida' });
    expect(
      await screen.findByRole('heading', { level: 1, name: 'Museum night' }),
    ).toBeInTheDocument();
    expect(document.title).toBe('Museum night · LetsMeet');
    expect(await facts()).toHaveTextContent('National Museum, main entrance');
    expect(screen.getByRole('heading', { level: 2, name: '7 going' })).toBeInTheDocument();
    const people = await screen.findByRole('list', { name: 'Who is going' });
    expect(within(people).getAllByRole('listitem')[0]).toHaveTextContent('Bob LindgrenHost');
    expect(await screen.findByRole('heading', { level: 2, name: 'Comments' })).toBeInTheDocument();
  });

  it('shows the time of the place where the clock of the reader differs', async () => {
    openApp(newYork, { user: 'bob' });
    expect(await facts()).toHaveTextContent(/2:30\sPM8:30\sAM New York time/);
  });

  it('joins at once and shows the reader among the people', async () => {
    const { user } = openApp(museum, { user: 'ava' });
    await user.click(await screen.findByRole('button', { name: 'Join' }));
    expect(screen.getByRole('button', { name: 'Leave' })).toBeInTheDocument();
    expect(await screen.findByRole('heading', { level: 2, name: '8 going' })).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Leave' }));
    expect(await screen.findByRole('heading', { level: 2, name: '7 going' })).toBeInTheDocument();
  });

  it('changes back when joining is refused', async () => {
    const { user } = openApp(museum, { user: 'ava' });
    mockServer.use(
      answer<ActivitiesJoinData, ActivitiesJoinResponses>(
        'put',
        '/api/activities/{id}/attendance',
        () => refuse(409, 'ActivityCanceled', 'This activity is canceled.'),
      ),
    );
    await user.click(await screen.findByRole('button', { name: 'Join' }));
    expect(await screen.findByText('This activity is canceled.')).toBeInTheDocument();
    expect(await screen.findByRole('button', { name: 'Join' })).toBeInTheDocument();
  });

  it('loads those who go in parts', async () => {
    const { user } = openApp(crowded, { user: 'zoe' });
    const people = await screen.findByRole('list', { name: 'Who is going' });
    expect(within(people).getAllByRole('listitem')).toHaveLength(20);
    await user.click(screen.getByRole('button', { name: 'More people' }));
    await waitFor(() => expect(within(people).getAllByRole('listitem')).toHaveLength(40));
  });

  it('lets the host cancel and reactivate', async () => {
    const { user } = openApp(museum, { user: 'bob' });
    await user.click(await screen.findByRole('button', { name: 'Cancel activity' }));
    const question = within(await screen.findByRole('dialog', { name: 'Cancel “Museum night”?' }));
    await user.click(question.getByRole('button', { name: 'Cancel activity' }));
    await waitFor(async () => expect(await facts()).toHaveTextContent('Canceled'));
    expect(screen.queryByRole('link', { name: 'Edit' })).not.toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Reactivate' }));
    await waitFor(async () => expect(await facts()).not.toHaveTextContent('Canceled'));
  });

  it('lets the host delete it, and goes back to the list', async () => {
    const { user, address } = openApp(museum, { user: 'bob' });
    await user.click(await screen.findByRole('button', { name: 'Delete' }));
    const question = within(await screen.findByRole('dialog', { name: 'Delete “Museum night”?' }));
    await user.click(question.getByRole('button', { name: 'Delete activity' }));
    await waitFor(() => expect(address()).toBe('/activities'));
    expect(await screen.findByText('The activity is deleted.')).toBeInTheDocument();
    expect(await screen.findByText('Late film: The Harbor')).toBeInTheDocument();
    expect(screen.queryByText('Museum night')).not.toBeInTheDocument();
  });

  it.each([
    ['ida', museum, ['Join', 'Report “Museum night”']],
    ['zoe', museum, ['Leave', 'Report “Museum night”']],
    ['sam', newYork, ['Join', 'Report “Breakfast before the bridge”', 'Delete']],
    ['bob', museum, ['Edit', 'Cancel activity', 'Delete']],
    ['zoe', cider, ['Report “Tasting: six ciders”']],
    ['jane', cider, ['Reactivate', 'Delete']],
    ['zoe', past, ['Report “Winter concert”']],
    ['mia', past, ['Delete']],
  ])('offers %s only what the server allows on %s', async (user, path, names) => {
    openApp(path, { user });
    const box = within(await facts());
    const offered = [
      ...box.queryAllByRole('button'),
      ...box.queryAllByRole('link', { name: 'Edit' }),
    ];
    const found = offered.map((one) => one.getAttribute('aria-label') ?? one.textContent);
    expect(found.sort()).toEqual([...names].sort());
  });

  it('says which of the two times it is when the clocks go back', async () => {
    vi.spyOn(time, 'momentsOf').mockReturnValue([new Date(0), new Date(1)]);
    openApp(museum, { user: 'zoe' });
    expect(await facts()).toHaveTextContent('This is the first of the two times.');
  });

  it('keeps its title when only loading it again fails', async () => {
    const { client } = openApp(museum, { user: 'zoe' });
    const title = await screen.findByRole('heading', { level: 1, name: 'Museum night' });
    mockServer.use(
      http.get('*/api/activities/:id', () => refuse(500, 'Unexpected', 'This is a test.')),
    );
    await client.invalidateQueries();
    expect(await screen.findByText(/^This could not be loaded again/)).toBeInTheDocument();
    expect(title).toHaveTextContent('Museum night');
  });

  it('says that it is no longer available', async () => {
    openApp('/activities/0198f000-0000-7000-8000-000000009999', { user: 'bob' });
    expect(await screen.findByText('This activity is no longer available.')).toBeInTheDocument();
    expect(screen.getByRole('heading', { level: 1 })).toHaveTextContent('Activity');
  });
});
