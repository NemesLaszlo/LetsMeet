import type { Role, User } from '../api/server';

// Invented people. Their addresses do not exist, and their pictures are drawn.
const names: [userName: string, displayName: string, roles: Role[], hasPhoto?: boolean][] = [
  ['ava', 'Ava Moreno', ['Member', 'Admin'], true],
  ['sam', 'Sam Okafor', ['Member', 'Moderator'], true],
  ['bob', 'Bob Lindgren', ['Member'], true],
  ['jane', 'Jane Whitfield', ['Member'], true],
  ['tom', 'Tom Adeyemi', ['Member']],
  ['mia', 'Mia Castellanos', ['Member'], true],
  ['leo', 'Leo Brandt', ['Member'], true],
  ['zoe', 'Zoe', ['Member']],
];

export interface Person extends User {
  mainPhotoId: string | null;
}

export const people: Person[] = names.map(([userName, displayName, roles, hasPhoto], index) => ({
  id: `0198f000-0000-7000-8000-00000000000${index + 1}`,
  userName,
  displayName,
  email: `${userName}@example.com`,
  emailConfirmed: true,
  roles,
  mainPhotoId: hasPhoto ? `photo-of-${userName}` : null,
}));
