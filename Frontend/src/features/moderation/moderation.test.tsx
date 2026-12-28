import { act, screen, waitFor, within } from '@testing-library/react';
import { describe, expect, it } from 'vitest';
import { reportId } from '../../mocks/demo/reports';
import { openApp } from '../../mocks/render';

const [comment, activity, photo, member, aboutSam, dismissed, removed] = [1, 2, 3, 4, 5, 6, 7].map(
  (number) => `/moderation/${reportId(number)}`,
) as [string, string, string, string, string, string, string];

const press = async (user: ReturnType<typeof openApp>['user'], name: string) =>
  user.click(await screen.findByRole('button', { name }));
const answerWith = async (user: ReturnType<typeof openApp>['user'], name: string) =>
  user.click(within(await screen.findByRole('dialog')).getByRole('button', { name }));

describe('the list of reports', () => {
  it('shows the open ones, the oldest first, and the closed ones on demand', async () => {
    const { user, address } = openApp('/moderation', { user: 'sam' });
    const names = async (label: string) =>
      within(await screen.findByRole('table', { name: label }))
        .getAllByRole('link')
        .map((link) => link.textContent);
    expect(await names('Open reports')).toEqual([
      'Comment by Mia Castellanos',
      'Activity by Jane Whitfield',
      'Photo of Bob Lindgren',
      'Member Jane Whitfield',
      'Member Sam Okafor',
    ]);
    await user.click(screen.getByRole('radio', { name: 'Closed' }));
    expect(await names('Closed reports')).toEqual(['Activity by Jane Whitfield', 'Comment']);
    expect(address()).toBe('/moderation?show=closed');
  });

  it('says when nothing waits', async () => {
    const { world, client } = openApp('/moderation', { user: 'sam' });
    world.reports = [];
    await client.invalidateQueries();
    expect(await screen.findByRole('heading', { name: 'No open reports' })).toBeInTheDocument();
  });
});

describe('a report', () => {
  it('shows a comment with its activity, the reason and who sent it', async () => {
    openApp(comment, { user: 'sam' });
    const subject = await screen.findByRole('region', { name: 'What was reported' });
    expect(subject).toHaveTextContent('The plan of the rooms');
    expect(within(subject).getByRole('link', { name: 'Museum night' })).toBeInTheDocument();
    const why = screen.getByRole('region', { name: 'Why' });
    expect(why).toHaveTextContent('Spam or advertising');
    expect(why).toHaveTextContent('advertising for a guided tour');
    expect(within(why).getByRole('link', { name: 'Jane Whitfield' })).toBeInTheDocument();
  });

  it('shows a photo', async () => {
    openApp(photo, { user: 'sam' });
    expect(await screen.findByRole('img', { name: 'Photo of Bob Lindgren' })).toBeInTheDocument();
  });

  it('shows no link to what belongs to a disabled account', async () => {
    const { world, router } = openApp(comment, { user: 'sam' });
    world.disabledIds.push(
      world.reports[0]!.reportedMemberId!,
      world.reports[2]!.reportedMemberId!,
    );
    await act(() => router.navigate(photo));
    expect(
      await screen.findByText('The photo cannot be shown while the account is disabled.'),
    ).toBeInTheDocument();
    expect(screen.getByText('The account is disabled or deleted.')).toBeInTheDocument();
    expect(screen.queryByRole('img', { name: /^Photo of/ })).not.toBeInTheDocument();
  });

  it('says what became of a closed one, and that the thing is gone', async () => {
    openApp(removed, { user: 'sam' });
    expect(await screen.findByText('It was removed.')).toBeInTheDocument();
    expect(screen.getByText('It no longer exists.')).toBeInTheDocument();
    expect(screen.queryByRole('region', { name: 'Decision' })).not.toBeInTheDocument();
  });

  it('says when it does not exist', async () => {
    openApp('/moderation/nothing', { user: 'sam' });
    expect(await screen.findByText('This report does not exist.')).toBeInTheDocument();
  });
});

describe('deciding', () => {
  it('closes it and leads back to the list, with one less in the menu', async () => {
    const { user, address, world } = openApp(activity, { user: 'sam' });
    await screen.findByRole('button', { name: /5 open reports/ });
    await press(user, 'Nothing is wrong');
    expect(await screen.findByText('The report is closed.')).toBeInTheDocument();
    expect(address()).toBe('/moderation');
    expect(world.reports[1]!.resolution).toBe('Dismissed');
    expect(world.activities.some(({ title }) => title.startsWith('Tasting'))).toBe(true);
    await screen.findByRole('button', { name: /4 open reports/ });
  });

  it('asks before it removes the thing', async () => {
    const { user, world } = openApp(comment, { user: 'sam' });
    const count = world.comments.length;
    await press(user, 'Remove comment');
    await answerWith(user, 'Cancel');
    expect(world.reports[0]!.resolution).toBe('None');
    await press(user, 'Remove comment');
    await answerWith(user, 'Remove comment');
    expect(await screen.findByText('The report is closed.')).toBeInTheDocument();
    expect(world.comments).toHaveLength(count - 1);
  });

  it('shows what another moderator has decided a moment before', async () => {
    const { user, world } = openApp(photo, { user: 'sam' });
    await screen.findByRole('region', { name: 'Decision' });
    Object.assign(world.reports[2]!, { resolution: 'Handled', closedAt: new Date().toISOString() });
    await press(user, 'Nothing is wrong');
    expect(await screen.findByText(/^Another moderator was faster/)).toBeInTheDocument();
    expect(await screen.findByText('It was handled.')).toBeInTheDocument();
    expect(screen.queryByRole('region', { name: 'Decision' })).not.toBeInTheDocument();
  });

  it('clears the text of a member, and closing the report is the next step', async () => {
    const { user, world } = openApp(member, { user: 'sam' });
    await screen.findByText('Runner, reader, always hungry.');
    expect(screen.queryByRole('button', { name: /^Remove/ })).not.toBeInTheDocument();
    await press(user, 'Clear text');
    await answerWith(user, 'Clear text');
    expect(await screen.findByText(/There is no text on the page/)).toBeInTheDocument();
    expect(world.reports[3]!.resolution).toBe('None');
    const next = screen.getByRole('button', { name: 'Close as handled' });
    await waitFor(() => expect(next).toHaveFocus());
    await user.click(next);
    expect(await screen.findByText('The report is closed.')).toBeInTheDocument();
    expect(world.reports[3]!.resolution).toBe('Handled');
  });

  it('clears the text also while the account is disabled', async () => {
    const { user, world, router } = openApp('/activities', { user: 'sam' });
    const { targetId } = world.reports[3]!;
    world.disabledIds.push(targetId);
    await act(() => router.navigate(member));
    await press(user, 'Clear text');
    await answerWith(user, 'Clear text');
    await screen.findByRole('button', { name: 'Close as handled' });
    expect(world.members.find(({ id }) => id === targetId)!.bio).toBe('');
  });

  it('closes the other reports about the same thing, and the list shows it', async () => {
    const { user, world } = openApp('/moderation', { user: 'sam' });
    world.reports.push({ ...world.reports[0]!, id: reportId(90), reporterId: null });
    const [first, second] = await screen.findAllByRole('link', { name: /^Comment by Mia/ });
    expect(second).toBeInTheDocument();
    await user.click(first!);
    await press(user, 'I took care of it');
    await screen.findByRole('table', { name: 'Open reports' });
    await waitFor(() =>
      expect(screen.queryByRole('link', { name: /^Comment by Mia/ })).not.toBeInTheDocument(),
    );
    expect(screen.getAllByRole('row')).toHaveLength(5);
  });

  it.each([
    ['sam', /ask an administrator to disable the account/],
    ['ava', /disable the account on the page Users/],
  ])('tells %s how the account can be disabled', async (userName, text) => {
    openApp(member, { user: userName });
    const decision = await screen.findByRole('region', { name: 'Decision' });
    expect(decision).toHaveTextContent(text);
  });
});

describe('a report about the reader', () => {
  it('does not say who sent it, and leaves the decision to somebody else', async () => {
    openApp(aboutSam, { user: 'sam' });
    expect(await screen.findByText(/^This report is about you/)).toBeInTheDocument();
    expect(screen.getByText(/^Another moderator or an administrator decides/)).toBeInTheDocument();
    expect(screen.queryByText(/for no reason/)).not.toBeInTheDocument();
    expect(screen.queryByRole('button', { name: 'Nothing is wrong' })).not.toBeInTheDocument();
  });

  it('can be closed by an administrator', async () => {
    const { user, world } = openApp(dismissed, { user: 'ava' });
    const report = world.reports[4]!;
    report.reportedMemberId = world.user!.id;
    await screen.findByText('There was nothing wrong.');
    await user.click(screen.getByRole('link', { name: 'All reports' }));
    await user.click(await screen.findByRole('link', { name: 'Member Ava Moreno' }));
    expect(await screen.findByText(/^This report is about you/)).toBeInTheDocument();
    await press(user, 'Nothing is wrong');
    expect(await screen.findByText('The report is closed.')).toBeInTheDocument();
    expect(report.resolution).toBe('Dismissed');
  });
});
