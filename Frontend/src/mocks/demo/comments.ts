import { people } from '../people';
import { activityId } from './activities';
import { guestIds } from './members';

/** A comment as the server stores it. */
export interface DemoComment {
  id: string;
  activityId: string;
  authorId: string;
  body: string;
  /** New and removed comments of an activity share one count. */
  sequence: number;
  removedSequence: number | null;
  createdAt: string;
}

/** Hours ago, who, and what. */
const museum: [number, string, string][] = [
  [30, 'jane', 'I have never been there in the evening. Is the third floor open too?'],
  [29, 'bob', 'Yes, all of them until ten.'],
  [26, 'leo', 'I come a little later. Where do I find you?'],
  [
    25,
    'bob',
    'We start on the first floor and go up slowly.\n\nWrite here when you arrive, and somebody comes down to the entrance.',
  ],
  [
    3,
    'mia',
    'The plan of the rooms: https://museum.example.com/visitors/plans/evening/2026/all-floors-with-the-new-exhibition.pdf',
  ],
  [0.2, 'zoe', 'Looking forward to it!'],
];

export function demoComments(): DemoComment[] {
  const crowded = Array.from(
    { length: 120 },
    (_, index) =>
      [130 - index, guestIds[index % guestIds.length]!, `Comment number ${index + 1}`] as const,
  );
  const id = (name: string) => people.find(({ userName }) => userName === name)!.id;
  return [
    ...comments(
      3,
      museum.map(([hours, name, body]) => [hours, id(name), body]),
    ),
    ...comments(9, crowded),
  ];
}

function comments(
  activity: number,
  rows: (readonly [hours: number, authorId: string, body: string])[],
): DemoComment[] {
  return rows.map(([hours, authorId, body], index) => ({
    id: `0198f000-0000-7000-8000-00${String(activity).padStart(4, '0')}${String(index).padStart(6, '0')}`,
    activityId: activityId(activity),
    authorId,
    body,
    sequence: index + 1,
    removedSequence: null,
    createdAt: new Date(Date.now() - hours * 3_600_000).toISOString(),
  }));
}
