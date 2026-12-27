import { screen, waitFor } from '@testing-library/react';
import { http, HttpResponse } from 'msw/http';
import { describe, expect, it, vi } from 'vitest';
import { refuse } from '../../mocks/answers';
import { people } from '../../mocks/people';
import { openApp } from '../../mocks/render';
import { mockServer } from '../../mocks/test-setup';
import { openReportsQuery } from '../open-reports';
import { endSession, hasRole, publicData, sessionQuery } from './session';

const byName = (name: string) => people.find(({ userName }) => userName === name)!;

describe('roles', () => {
  it.each([
    ['bob', [true, false, false]],
    ['sam', [true, true, false]],
    ['ava', [true, true, true]],
  ])('%s', (name, expected) => {
    const user = byName(name);
    expect([hasRole(user, 'Member'), hasRole(user, 'Moderator'), hasRole(user, 'Admin')]).toEqual(
      expected,
    );
  });
});

describe('when nobody is signed in anymore', () => {
  it('an answer with 401 leads to the sign-in page, and back to the same place afterwards', async () => {
    const { client, address } = openApp('/moderation?state=Closed', { user: 'sam' });
    await screen.findByRole('heading', { name: 'Moderation' });
    mockServer.use(
      http.get('*/api/moderation/summary', () => refuse(401, 'NotSignedIn', 'Please sign in.')),
    );
    await client.refetchQueries(openReportsQuery);

    expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument();
    expect(address()).toBe(`/sign-in?returnUrl=${encodeURIComponent('/moderation?state=Closed')}`);
  });

  it('signing out does not lead the next person to the page of this one', async () => {
    const { user, client, address } = openApp('/account', { user: 'sam' });
    await waitFor(() => expect(client.getQueryData(openReportsQuery.queryKey)).toBe(3));
    await user.click(await screen.findByRole('button', { name: /^Menu of Sam/ }));
    await user.click(await screen.findByRole('menuitem', { name: 'Sign out' }));

    expect(await screen.findByRole('heading', { name: 'Sign in' })).toBeInTheDocument();
    expect(address()).toBe('/sign-in');
    expect(client.getQueryData(openReportsQuery.queryKey)).toBeUndefined();
  });

  it('signing out counts also when another request notices the end first', async () => {
    const { user, client, address } = openApp('/moderation', { user: 'sam' });
    await user.click(await screen.findByRole('button', { name: /^Menu of Sam/ }));
    let answer: () => void = vi.fn();
    mockServer.use(
      http.get('*/api/moderation/summary', () => refuse(401, 'NotSignedIn', 'Please sign in.')),
      http.post('*/api/account/logout', async () => {
        await new Promise<void>((resolve) => (answer = resolve));
        return new HttpResponse(null, { status: 204 });
      }),
    );
    await user.click(await screen.findByRole('menuitem', { name: 'Sign out' }));
    await client.refetchQueries(openReportsQuery);
    await waitFor(() => expect(address()).toBe('/sign-in'));
    answer();
  });

  it('signing out works when the session has already ended', async () => {
    const { user, address } = openApp('/account', { user: 'bob' });
    await user.click(await screen.findByRole('button', { name: /^Menu of Bob/ }));
    mockServer.use(
      http.post('*/api/account/logout', () => refuse(401, 'NotSignedIn', 'Please sign in.')),
    );
    await user.click(await screen.findByRole('menuitem', { name: 'Sign out' }));
    await waitFor(() => expect(address()).toBe('/sign-in'));
  });

  it('nothing that was loaded for the person stays', async () => {
    const { client } = openApp('/account', { user: 'bob' });
    await screen.findByRole('heading', { name: 'Account' });
    client.setQueryData(['members', 'someone'], { bio: 'private' });
    client.setQueryData([publicData, 'something'], 'for everybody');

    endSession(client, { left: true });
    expect(client.getQueryData(['members', 'someone'])).toBeUndefined();
    expect(client.getQueryData([publicData, 'something'])).toBe('for everybody');
  });
});

it('shows the pages of the new person when somebody else has signed in in another tab', async () => {
  const { client } = openApp('/activities', { user: 'sam' });
  await screen.findByRole('button', { name: 'Menu of Sam Okafor, 3 open reports' });
  client.setQueryData(['activities', 'list'], ['what Sam sees']);

  const { mainPhotoId: _, ...bob } = byName('bob');
  mockServer.use(http.get('*/api/account/me', () => HttpResponse.json(bob)));
  await client.invalidateQueries({ queryKey: sessionQuery.queryKey });

  expect(await screen.findByRole('button', { name: 'Menu of Bob Lindgren' })).toBeInTheDocument();
  expect(screen.queryByRole('link', { name: /Moderation/ })).not.toBeInTheDocument();
  expect(client.getQueryData(['activities', 'list'])).toBeUndefined();
});

it('says when the server cannot be reached at the start, and goes on when it is back', async () => {
  const { user } = openApp('/activities', {
    user: 'bob',
    broken: [{ path: '/api/account/me', how: 'offline' }],
  });
  await screen.findByRole('heading', { name: 'No connection' });
  const { mainPhotoId: _, ...bob } = byName('bob');
  mockServer.use(http.get('*/api/account/me', () => HttpResponse.json(bob)));
  await user.click(screen.getByRole('button', { name: 'Try again' }));
  expect(await screen.findByRole('heading', { name: 'Activities' })).toBeInTheDocument();
});

it('stays signed in when only the connection is lost', async () => {
  const { client } = openApp('/activities', { user: 'bob' });
  await screen.findByRole('heading', { name: 'Activities' });
  const failed = vi.fn(() => HttpResponse.error());
  mockServer.use(http.get('*/api/account/me', failed));
  await client.refetchQueries({ queryKey: sessionQuery.queryKey });
  expect(failed).toHaveBeenCalled();
  expect(screen.getByRole('heading', { name: 'Activities' })).toBeInTheDocument();
});
