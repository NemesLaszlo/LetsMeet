import { screen } from '@testing-library/react';
import { describe, expect, it, vi } from 'vitest';
import type { ActivitySummaryDto } from '../../api/generated';
import { people } from '../../mocks/people';
import { show } from '../../mocks/render';
import { ActivityCard } from './activity-card';
import * as time from './time';

const [ava, sam] = people;
const activity: ActivitySummaryDto = {
  id: '1',
  title: 'Museum night',
  excerpt: '',
  category: 'Culture',
  city: 'Budapest',
  venue: 'National Museum',
  startsAt: '2031-01-14T17:00:00Z',
  timeZone: 'Europe/Budapest',
  canceled: false,
  host: ava!,
  attendeeCount: 2,
  attendees: [ava!, sam!],
  isGoing: false,
  isHost: false,
};

describe('ActivityCard', () => {
  it('leads to the activity and says when and where on the clock of the reader', () => {
    vi.spyOn(time, 'readerZone').mockReturnValue('Asia/Tokyo');
    show(<ActivityCard activity={activity} withDay />);
    expect(screen.getByRole('link', { name: 'Museum night' })).toHaveAttribute(
      'href',
      '/activities/1',
    );
    expect(screen.getByRole('article')).toHaveTextContent(
      'Wed, Jan 15, 2031, 2:00 AM (Tue, Jan 14, 2031, 6:00 PM Budapest time)',
    );
    expect(screen.getByRole('article')).toHaveTextContent('National Museum, Budapest');
    expect(screen.getByRole('article')).toHaveTextContent('2 going · Hosted by Ava Moreno');
  });

  it.each([
    [{}, null],
    [{ isGoing: true }, 'Going'],
    [{ isGoing: true, isHost: true }, 'Hosting'],
    [{ isGoing: true, isHost: true, canceled: true }, 'Canceled'],
  ])('with %j shows %s', (change, state) => {
    show(<ActivityCard activity={{ ...activity, ...change }} />);
    const shown = ['Going', 'Hosting', 'Canceled'].filter((text) => screen.queryByText(text));
    expect(shown).toEqual(state ? [state] : []);
  });
});
