import { act, screen, waitFor } from '@testing-library/react';
import { http } from 'msw/http';
import { describe, expect, it } from 'vitest';
import { activityId } from '../mocks/demo/activities';
import { openApp } from '../mocks/render';
import { mockServer } from '../mocks/test-setup';

const museum = `/activities/${activityId(3)}`;

describe('going back', () => {
  it('while a form is being sent says that it worked, and leads nowhere else', async () => {
    const { user, router, address } = openApp(museum, { user: 'bob' });
    await user.click(await screen.findByRole('link', { name: 'Edit' }));
    let release!: () => void;
    const held = new Promise<void>((resolve) => (release = resolve));
    // Answers nothing itself, so that the next handler does.
    mockServer.use(http.put('*/api/activities/:id', () => held.then(() => undefined)));
    await user.click(await screen.findByRole('button', { name: 'Save' }));
    await act(() => router.navigate('/activities'));
    release();
    expect(await screen.findByText('Your changes are saved.')).toBeInTheDocument();
    expect(address()).toBe('/activities');
  });

  it('closes an open question, and does nothing', async () => {
    const { user, router, world } = openApp('/activities', { user: 'bob' });
    await act(() => router.navigate(museum));
    await user.click(await screen.findByRole('button', { name: 'Delete' }));
    await screen.findByRole('dialog', { name: 'Delete “Museum night”?' });
    await act(() => router.navigate(-1));
    await waitFor(() => expect(screen.queryByRole('dialog')).not.toBeInTheDocument());
    expect(await screen.findByRole('heading', { level: 1, name: 'Activities' })).toHaveFocus();
    expect(world.activities.some(({ id }) => id === activityId(3))).toBe(true);
  });
});
