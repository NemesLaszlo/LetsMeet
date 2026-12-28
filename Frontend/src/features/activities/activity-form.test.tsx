import { screen, waitFor } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import type { ActivitiesUpdateData, ActivitiesUpdateResponses } from '../../api/generated';
import { answer, refuse } from '../../mocks/answers';
import { openApp } from '../../mocks/render';
import { mockServer } from '../../mocks/test-setup';
import * as time from '../../shared/activity/time';
import { activityId } from '../../mocks/demo/activities';

const editMuseum = `/activities/${activityId(3)}/edit`;
const start = () => screen.getByRole('button', { name: /^Start/ });

describe('a new activity', () => {
  it('leads to the first mistake', async () => {
    const { user } = openApp('/activities/new', { user: 'bob' });
    await user.click(await screen.findByRole('button', { name: 'Create activity' }));
    for (const text of [
      'Give the activity a title.',
      'Choose a category.',
      'Say what you are going to do.',
      'Enter the city.',
      'Enter where you meet.',
      'Choose when it starts.',
    ]) {
      expect(screen.getByText(text)).toBeInTheDocument();
    }
    expect(screen.getByLabelText('Title')).toHaveFocus();
  });

  it('begins with the time zone of the browser', async () => {
    openApp('/activities/new', { user: 'bob' });
    expect(await screen.findByRole('combobox', { name: 'Time zone' })).toHaveValue(
      'Europe/Budapest',
    );
  });
});

describe('without the zone of the browser in the list of the server', () => {
  it('asks for one and sends nothing before', async () => {
    vi.spyOn(time, 'readerZone').mockReturnValue('America/Coyhaique');
    const { user } = openApp('/activities/new', { user: 'bob' });
    const zone = await screen.findByRole('combobox', { name: 'Time zone' });
    expect(zone).toHaveValue('');
    expect(screen.getByText(/^Coyhaique time is not in the list of this server/)).toBeVisible();
    await user.click(screen.getByRole('button', { name: 'Create activity' }));
    expect(zone).toHaveAccessibleDescription(/Choose the time zone of the city where you meet/);
  });

  it('says so when the list does not load', async () => {
    openApp('/activities/new', {
      user: 'bob',
      broken: [{ path: '/api/app/time-zones', how: 500 }],
    });
    expect(await screen.findByText('This could not be loaded')).toBeInTheDocument();
    expect(screen.queryByLabelText('Title')).not.toBeInTheDocument();
  });
});

describe('changing an activity', () => {
  it('sends the start as the clocks of the place show it, and shows the change', async () => {
    const { user, address } = openApp(editMuseum, { user: 'bob' });
    const title = await screen.findByLabelText('Title');
    expect(start()).toHaveTextContent(/6:00 PM$/);
    await user.clear(title);
    await user.type(title, '  Night at the museum ');
    const zone = screen.getByRole('combobox', { name: 'Time zone' });
    await user.click(zone);
    await user.clear(zone);
    await user.type(zone, 'tokyo');
    await user.click(await screen.findByRole('option', { name: 'Asia/Tokyo' }));
    expect(
      screen.getByText(/^For you that is .* 10:00\sAM \(Budapest time\)\.$/),
    ).toBeInTheDocument();
    await user.click(screen.getByRole('button', { name: 'Save' }));

    await waitFor(() => expect(address()).toBe(`/activities/${activityId(3)}`));
    expect(
      await screen.findByRole('heading', { level: 1, name: 'Night at the museum' }),
    ).toBeInTheDocument();
    expect(await screen.findByText(/6:00\sPM Tokyo time$/)).toBeInTheDocument();
  });

  it('shows at the field what the server says about the time', async () => {
    const { user } = openApp(editMuseum, { user: 'bob' });
    mockServer.use(
      answer<ActivitiesUpdateData, ActivitiesUpdateResponses>('put', '/api/activities/{id}', () =>
        refuse(400, 'InvalidLocalTime', 'This time does not exist.'),
      ),
    );
    await user.click(await screen.findByRole('button', { name: 'Save' }));
    await waitFor(() => expect(start()).toHaveAccessibleDescription('This time does not exist.'));
    expect(start()).toHaveFocus();
  });

  it.each([
    ['jane', 3, 'Only the host can change it.'],
    ['jane', 8, 'It is canceled. Reactivate it first.'],
    ['mia', 2, 'It has already started.'],
  ])('is not offered to %s for activity %i', async (user, number, text) => {
    openApp(`/activities/${activityId(number)}/edit`, { user });
    expect(await screen.findByText(text)).toBeInTheDocument();
    expect(screen.queryByLabelText('Title')).not.toBeInTheDocument();
  });
});
