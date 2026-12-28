import { act, screen, waitFor, within } from '@testing-library/react';
import { http, HttpResponse } from 'msw/http';
import { describe, expect, it } from 'vitest';
import { activityId } from '../../mocks/demo/activities';
import { openApp } from '../../mocks/render';
import { mockServer } from '../../mocks/test-setup';
import { remove, write } from './mocks';

const museum = activityId(3);
const crowded = activityId(9);
const page = (id = museum) => `/activities/${id}`;

const list = () => screen.findByRole('list', { name: 'Comments' });
const field = () => screen.findByRole('textbox', { name: 'Write a comment' });
const texts = async () =>
  within(await list())
    .queryAllByRole('article')
    .map((one) => one.textContent);
const menu = async (author: string, index = 0) =>
  (await screen.findAllByRole('button', { name: `More about the comment of ${author}` }))[index]!;

/** Opens the page and waits until messages arrive. */
async function openLive(userName: string, id = museum) {
  const app = openApp(page(id), { user: userName });
  await list();
  await waitFor(() => expect(app.world.hub.hears(id)).toBe(true));
  return app;
}

describe('the comments of an activity', () => {
  it('shows them, the newest first, with who wrote them', async () => {
    openApp(page(), { user: 'zoe' });
    const all = await texts();
    expect(all).toHaveLength(6);
    expect(all[0]).toMatch(/Zoe.*Looking forward to it!$/);
    expect(all[4]).toContain('Bob LindgrenHost');
  });

  it('says when there are none', async () => {
    openApp(page(activityId(5)), { user: 'bob' });
    expect(await screen.findByText(/^Nobody has written anything yet/)).toBeInTheDocument();
  });

  it('loads the earlier ones in parts', async () => {
    const { user } = openApp(page(crowded), { user: 'bob' });
    expect(await texts()).toHaveLength(50);
    await user.click(screen.getByRole('button', { name: 'Earlier comments' }));
    await waitFor(async () => expect(await texts()).toHaveLength(100));
    await user.click(screen.getByRole('button', { name: 'Earlier comments' }));
    await waitFor(async () => expect(await texts()).toHaveLength(120));
    expect(screen.queryByRole('button', { name: 'Earlier comments' })).not.toBeInTheDocument();
  });

  it('shows a text as text', async () => {
    const { world } = await openLive('bob');
    const body = '<img src="x" onerror="alert(1)"> javascript:alert(1)';
    act(() => void write(world, { activityId: museum, by: 'tom', body }));
    expect(await screen.findByText(body)).toBeInTheDocument();
  });
});

describe('writing a comment', () => {
  it('sends with Enter and makes a new line with Shift', async () => {
    const { user, world } = await openLive('jane');
    await user.type(await field(), ' One{Shift>}{Enter}{/Shift}two {Enter}');
    await waitFor(async () => expect((await texts())[0]).toContain('One\ntwo'));
    expect(world.comments.at(-1)?.body).toBe('One\ntwo');
    expect(await texts()).toHaveLength(7);
    expect(await field()).toHaveValue('');
    expect(await field()).toHaveFocus();
  });

  it('refuses an empty and a long one before it is sent', async () => {
    const { user } = await openLive('jane');
    await user.type(await field(), '{Enter}');
    expect(await screen.findByText('Write something first.')).toBeInTheDocument();
    await user.click(await field());
    await user.paste('x'.repeat(1001));
    await user.click(screen.getByRole('button', { name: 'Send' }));
    expect(await screen.findByText('Use at most 1000 characters.')).toBeInTheDocument();
  });

  it('stores one comment when the answer got lost and it is sent again', async () => {
    const { user, world } = await openLive('jane');
    mockServer.use(
      http.post(
        `*/api/activities/${museum}/comments`,
        async ({ request }) => {
          const comment = (await request.json()) as { id: string; body: string };
          write(world, { ...comment, activityId: museum, by: 'jane', isLost: true });
          return HttpResponse.error();
        },
        { once: true },
      ),
    );
    await user.type(await field(), 'Only once{Enter}');
    expect(await screen.findByText(/^The server cannot be reached/)).toBeInTheDocument();
    expect(await field()).toHaveValue('Only once');
    await user.click(screen.getByRole('button', { name: 'Send' }));
    await waitFor(() => expect(screen.getAllByText('Only once')).toHaveLength(1));
    expect(await field()).toHaveValue('');
    expect(world.comments.filter(({ body }) => body === 'Only once')).toHaveLength(1);
  });

  it('does not show one that was removed before it was sent again', async () => {
    const { user, world } = await openLive('jane');
    mockServer.use(
      http.post(
        `*/api/activities/${museum}/comments`,
        async ({ request }) => {
          const comment = (await request.json()) as { id: string; body: string };
          const written = { ...comment, activityId: museum, by: 'jane', isLost: true };
          remove(world, write(world, written), { isLost: true });
          return HttpResponse.error();
        },
        { once: true },
      ),
    );
    await user.type(await field(), 'Gone{Enter}');
    await user.click(await screen.findByRole('button', { name: 'Send' }));
    await waitFor(async () => expect(await field()).toHaveValue(''));
    expect(await texts()).toHaveLength(6);
  });

  it('says how long to wait after too many', async () => {
    const { user, world } = await openLive('jane');
    act(() => {
      for (let count = 0; count < 10; count++) {
        write(world, { activityId: crowded, by: 'jane', body: 'Again' });
      }
    });
    await user.type(await field(), 'One more{Enter}');
    expect(
      await screen.findByText('Too many comments in a minute. Try again in 35 seconds.'),
    ).toBeInTheDocument();
    expect(await field()).toHaveValue('One more');
  });
});

describe('removing and reporting', () => {
  it.each([
    ['zoe', 'Zoe', ['Remove']],
    ['zoe', 'Mia Castellanos', ['Report']],
    ['bob', 'Mia Castellanos', ['Report', 'Remove']],
    ['sam', 'Mia Castellanos', ['Report', 'Remove']],
  ])('offers %s about the comment of %s: %j', async (reader, author, items) => {
    const { user } = openApp(page(), { user: reader });
    await user.click(await menu(author));
    const names = (await screen.findAllByRole('menuitem')).map((item) => item.textContent);
    expect(names).toEqual(items);
  });

  it('removes it after a question, and the focus goes to the next one', async () => {
    const { user } = openApp(page(), { user: 'bob' });
    await user.click(await menu('Zoe'));
    await user.click(await screen.findByRole('menuitem', { name: 'Remove' }));
    await user.click(await screen.findByRole('button', { name: 'Remove comment' }));
    expect(await screen.findByText('The comment is removed.')).toBeInTheDocument();
    expect(await texts()).toHaveLength(5);
    const next = await menu('Mia Castellanos');
    await waitFor(() => expect(next).toHaveFocus());
  });

  it('reports it', async () => {
    const { user } = openApp(page(), { user: 'zoe' });
    await user.click(await menu('Mia Castellanos'));
    await user.click(await screen.findByRole('menuitem', { name: 'Report' }));
    expect(await screen.findByRole('dialog', { name: 'Report this comment' })).toBeInTheDocument();
  });
});

describe('what others do meanwhile', () => {
  it('shows a new comment, reads it out, and takes a removed one away', async () => {
    const { world } = await openLive('bob');
    let written!: ReturnType<typeof write>;
    act(() => void (written = write(world, { activityId: museum, by: 'tom', body: 'I am here' })));
    expect(await screen.findByText('Tom Adeyemi wrote: I am here')).toBeInTheDocument();
    expect(await texts()).toHaveLength(7);
    act(() => remove(world, written));
    await waitFor(async () => expect(await texts()).toHaveLength(6));
  });

  it('asks for what is missing when a message got lost', async () => {
    const { world } = await openLive('bob');
    act(() => {
      write(world, { activityId: museum, by: 'tom', body: 'First', isLost: true });
      write(world, { activityId: museum, by: 'tom', body: 'Second' });
    });
    expect(await screen.findByText('First')).toBeInTheDocument();
    const all = await texts();
    expect(all[0]).toContain('Second');
    expect(all[1]).toContain('First');
  });

  it('connects again after the connection was lost, and catches up more than one answer holds', async () => {
    const { world } = await openLive('bob');
    world.hub.isUp = false;
    act(() => world.hub.drop());
    expect(await screen.findByText(/^Reconnecting/)).toBeInTheDocument();
    for (let count = 1; count <= 250; count++) {
      write(world, { activityId: museum, by: 'tom', body: `Number ${count}`, isLost: true });
    }
    world.hub.isUp = true;
    await waitFor(() => expect(screen.queryByText(/^Reconnecting/)).not.toBeInTheDocument());
    await waitFor(async () => expect(await texts()).toHaveLength(256));
  });

  it('leads to the sign-in page when the session has ended', async () => {
    const { world, address } = await openLive('bob');
    world.user = null;
    act(() => world.hub.drop());
    expect(await screen.findByRole('heading', { level: 1, name: 'Sign in' })).toBeInTheDocument();
    expect(address()).toContain('/sign-in');
  });

  it('says that the activity is gone', async () => {
    const { world } = await openLive('bob');
    world.activities.splice(0);
    act(() => world.hub.drop());
    expect(await screen.findByText('This activity is no longer available.')).toBeInTheDocument();
  });

  it('hears nothing any more after the page was left', async () => {
    const { world, router } = await openLive('bob');
    await act(() => router.navigate('/activities'));
    await waitFor(() => expect(world.hub.hears(museum)).toBe(false));
  });
});
