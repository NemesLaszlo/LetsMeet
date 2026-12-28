import type { SaveActivityDto } from '../../api/generated';
import { people } from '../people';
import { guestIds } from './members';

/** An activity as the server stores it. */
export interface DemoActivity extends SaveActivityDto {
  id: string;
  canceled: boolean;
  hostId: string;
  /** Without the host, who always goes. */
  guestIds: string[];
}

const id = (name: string) => people.find(({ userName }) => userName === name)!.id;

/** The day so many days from now, as `2027-01-14`. The demo data never gets old. */
function inDays(days: number): string {
  const day = new Date(Date.now() + days * 86_400_000);
  return day.toISOString().slice(0, 10);
}

export const activityId = (number: number) =>
  `0198f000-0000-7000-8000-000000001${String(number).padStart(3, '0')}`;

type Row = [
  day: number,
  time: string,
  title: string,
  category: DemoActivity['category'],
  venue: string,
  city: string,
  host: string,
  guests: string[],
];

const rows: Row[] = [
  [
    -20,
    '18:00',
    'Board games in December',
    'Culture',
    'Office kitchen',
    'Budapest',
    'bob',
    ['jane'],
  ],
  [-6, '19:30', 'Winter concert', 'Music', 'Union Chapel', 'London', 'mia', ['bob', 'leo']],
  [
    1,
    '18:00',
    'Museum night',
    'Culture',
    'National Museum, main entrance',
    'Budapest',
    'bob',
    ['jane', 'tom', 'mia', 'sam', 'leo', 'zoe'],
  ],
  [1, '20:30', 'Late film: The Harbor', 'Film', 'Corvin Cinema', 'Budapest', 'jane', ['bob']],
  [2, '08:30', 'Breakfast before the bridge', 'Food', 'City Hall Park', 'New York', 'tom', ['ava']],
  [3, '19:00', 'Noodles in Shibuya', 'Food', 'Hachiko exit', 'Tokyo', 'leo', ['bob', 'mia']],
  [
    5,
    '09:00',
    'A walk along the river with a long stop at the old boat house and coffee for everybody',
    'Travel',
    'Margaret Bridge, tram stop on the Buda side',
    'Budapest',
    'mia',
    ['bob', 'jane'],
  ],
  [6, '18:30', 'Tasting: six ciders', 'Drinks', 'The Orchard', 'London', 'jane', ['leo']],
  [
    9,
    '17:00',
    'Everybody meets',
    'Drinks',
    'Canteen, second floor',
    'Budapest',
    'ava',
    ['bob', 'jane', 'tom'],
  ],
  [12, '19:00', 'Open rehearsal', 'Music', 'Music Academy', 'Budapest', 'mia', ['jane']],
];

const zones: Record<string, string> = {
  Budapest: 'Europe/Budapest',
  London: 'Europe/London',
  'New York': 'America/New_York',
  Tokyo: 'Asia/Tokyo',
};

export const demoTimeZones = [
  'America/Los_Angeles',
  ...Object.values(zones).sort(),
  'Europe/Paris',
  'UTC',
];

const text =
  'We meet at the entrance ten minutes earlier and go in together.\n\nBring a warm coat, because we walk home along the river. If you come later, write a comment, and somebody will pick you up at the door.';

/** Enough for a second part of the list: lunch together every week. */
const lunches: Row[] = Array.from({ length: 16 }, (_, week) => [
  14 + week * 7,
  '12:00',
  'Lunch together',
  'Food',
  'Market hall',
  'Budapest',
  week % 2 ? 'jane' : 'sam',
  [],
]);

export function demoActivities(): DemoActivity[] {
  return [...rows, ...lunches].map(
    ([day, time, title, category, venue, city, host, guests], index) => ({
      id: activityId(index + 1),
      title,
      description: text,
      category,
      venue,
      city,
      startsAtLocal: `${inDays(day)}T${time}`,
      timeZone: zones[city]!,
      canceled: title.startsWith('Tasting'),
      hostId: id(host),
      guestIds: [...guests.map(id), ...(title === 'Everybody meets' ? guestIds : [])],
    }),
  );
}
