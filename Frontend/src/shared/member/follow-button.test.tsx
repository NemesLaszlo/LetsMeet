import { screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import { http, HttpResponse } from 'msw/http';
import { refuse } from '../../mocks/answers';
import { people } from '../../mocks/people';
import { show } from '../../mocks/render';
import { mockServer } from '../../mocks/test-setup';
import { UserContext } from '../session/user-context';
import { FollowButton } from './follow-button';

const [ava, sam] = people;

function showFor(member = sam!, isFollowing = false) {
  return show(
    <UserContext value={ava!}>
      <FollowButton member={member} isFollowing={isFollowing} />
    </UserContext>,
    { user: 'ava' },
  );
}

describe('FollowButton', () => {
  it('changes at once, before the server has answered', async () => {
    let answer: () => void = vi.fn();
    const { user } = showFor();
    mockServer.use(
      http.put('*/api/members/:id/follow', async () => {
        await new Promise<void>((resolve) => (answer = resolve));
        return new HttpResponse(null, { status: 204 });
      }),
    );
    await user.click(screen.getByRole('button', { name: 'Follow Sam Okafor' }));
    expect(screen.getByRole('button', { name: 'Unfollow Sam Okafor' })).toBeInTheDocument();
    answer();
  });

  it('changes back and says why when the server refuses', async () => {
    const { user } = showFor(sam, true);
    mockServer.use(
      http.delete('*/api/members/:id/follow', () =>
        refuse(404, 'MemberNotFound', 'This member is no longer here.'),
      ),
    );
    await user.click(screen.getByRole('button', { name: 'Unfollow Sam Okafor' }));
    expect(await screen.findByText('This member is no longer here.')).toBeInTheDocument();
    await waitFor(() =>
      expect(screen.getByRole('button', { name: 'Unfollow Sam Okafor' })).toBeInTheDocument(),
    );
  });

  it('is not there for oneself', () => {
    showFor(ava);
    expect(screen.queryByRole('button')).not.toBeInTheDocument();
  });
});
