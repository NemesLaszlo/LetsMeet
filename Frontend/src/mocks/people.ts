import type { User } from '../api/account';
import type { Permission } from '../shared/permissions/texts';
import { holding } from './permissions';

// Invented people. Their addresses do not exist, and their pictures are drawn. There is one for each kind of work.
const names: [userName: string, displayName: string, holds: Permission, hasPhoto?: boolean][] = [
  ['ava', 'Ava Moreno', 'SuperAdmin', true],
  ['sam', 'Sam Okafor', 'Moderator', true],
  ['bob', 'Bob Lindgren', 'Public', true],
  ['jane', 'Jane Whitfield', 'Public', true],
  ['tom', 'Tom Adeyemi', 'Public'],
  ['mia', 'Mia Castellanos', 'Public', true],
  ['leo', 'Leo Brandt', 'Public', true],
  ['zoe', 'Zoe', 'Public'],
  ['ida', 'Ida Novak', 'AuditReader', true],
];

export interface Person extends User {
  mainPhotoId: string | null;
}

export const people: Person[] = names.map(([userName, displayName, holds, hasPhoto], index) => ({
  id: `0198f000-0000-7000-8000-00000000000${index + 1}`,
  userName,
  displayName,
  email: `${userName}@example.com`,
  emailConfirmed: true,
  permissions: holding(holds),
  mainPhotoId: hasPhoto ? `photo-of-${userName}` : null,
}));
