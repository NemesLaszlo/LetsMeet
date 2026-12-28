import { screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { people } from '../../mocks/people';
import { openApp } from '../../mocks/render';

const page = (userName: string, search = '') =>
  `/members/${people.find((one) => one.userName === userName)!.id}${search}`;
const heading = (name: string) => screen.findByRole('heading', { level: 1, name });

describe('the page of a member', () => {
  it('shows who it is, and keeps the tab in the address', async () => {
    const { user, address } = openApp(page('bob'), { user: 'zoe' });
    expect(await heading('Bob Lindgren')).toBeInTheDocument();
    expect(document.title).toBe('Bob Lindgren · LetsMeet');
    expect(screen.getByText(/^Museums, long walks/)).toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Report Bob Lindgren' })).toBeInTheDocument();
    await user.click(screen.getByRole('tab', { name: 'Followers (3)' }));
    expect(address()).toBe(page('bob', '?tab=followers'));
    const list = await screen.findByRole('list', { name: 'Followers' });
    expect(within(list).getAllByRole('listitem')).toHaveLength(3);
  });

  it('follows, and the number changes', async () => {
    const { user } = openApp(page('bob'), { user: 'zoe' });
    await user.click(await screen.findByRole('button', { name: 'Follow Bob Lindgren' }));
    expect(await screen.findByRole('tab', { name: 'Followers (4)' })).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Unfollow Bob Lindgren' }));
    expect(await screen.findByRole('tab', { name: 'Followers (3)' })).toBeInTheDocument();
  });

  it('loads many followers in parts', async () => {
    const { user } = openApp(page('jane', '?tab=followers'), { user: 'zoe' });
    const list = await screen.findByRole('list', { name: 'Followers' });
    expect(within(list).getAllByRole('listitem')).toHaveLength(20);
    await user.click(screen.getByRole('button', { name: 'More people' }));
    await waitFor(() => expect(within(list).getAllByRole('listitem')).toHaveLength(40));
  });

  it('shows past activities, the last one first', async () => {
    const { user, address } = openApp(page('bob', '?tab=activities'), { user: 'zoe' });
    await user.click(await screen.findByRole('radio', { name: 'Past' }));
    expect(address()).toBe(page('bob', '?tab=activities&kind=Past'));
    await waitFor(() =>
      expect(
        screen.getAllByRole('heading', { level: 3 }).map((title) => title.textContent),
      ).toEqual(['Winter concert', 'Board games in December']),
    );
  });

  it('offers the owner to edit it, and nothing that is for others', async () => {
    openApp(page('zoe'), { user: 'zoe' });
    expect(await heading('Zoe')).toBeInTheDocument();
    expect(screen.getAllByRole('link', { name: 'Edit profile' })).toHaveLength(2);
    expect(screen.queryByRole('button', { name: /^(Follow|Report)/ })).not.toBeInTheDocument();
  });

  it.each([
    ['', 'Nothing here yet'],
    ['?tab=photos', 'No photos yet'],
    ['?tab=following', 'Not following anybody yet'],
    ['?tab=followers', 'No followers yet'],
    ['?tab=activities&kind=Past', 'No activities'],
    ['?tab=nothing', 'Nothing here yet'],
  ])('%s says when there is nothing', async (search, text) => {
    openApp(page('zoe', search), { user: 'bob' });
    expect(await screen.findByText(text)).toBeInTheDocument();
  });

  it('says that a member is no longer here', async () => {
    openApp('/members/0198f000-0000-7000-8000-000000009999', { user: 'bob' });
    expect(await screen.findByText('This member is no longer here.')).toBeInTheDocument();
    expect(await heading('Member')).toBeInTheDocument();
  });
});
