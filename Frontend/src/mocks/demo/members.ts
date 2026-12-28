import type { PhotoDto } from '../../api/generated';
import { people } from '../people';

/** A member as the server stores it. */
export interface DemoMember {
  id: string;
  userName: string;
  displayName: string;
  mainPhotoId: string | null;
  bio: string;
  notifyByEmail: boolean;
  photos: PhotoDto[];
}

const bios: Record<string, string> = {
  ava: 'I keep this place running. Ask me when something does not work.',
  bob: 'Museums, long walks and short films.\n\nI plan something nearly every month, and new people are always welcome.',
  jane: 'Runner, reader, always hungry.',
  mia: 'I play the cello in a small orchestra.',
};

/** Invented names for a full room. Nobody of them can sign in. */
const firstNames = ['Alma', 'Ben', 'Clara', 'David', 'Emil', 'Fanni', 'Greta', 'Hugo'];
const lastNames = ['Arden', 'Berger', 'Conti', 'Dahl', 'Ellis'];
const crowd = lastNames.flatMap((last) => firstNames.map((first) => `${first} ${last}`));

export const guestIds = crowd.map((_, index) => idOf(100 + index));

function idOf(number: number): string {
  return `0198f000-0000-7000-8000-${String(number).padStart(12, '0')}`;
}

export function demoMembers(): DemoMember[] {
  const members = people.map(({ id, userName, displayName, mainPhotoId }) => ({
    id,
    userName,
    displayName,
    mainPhotoId,
    bio: bios[userName] ?? '',
    notifyByEmail: true,
    photos: mainPhotoId ? photosOf(userName, mainPhotoId) : [],
  }));
  const guests = crowd.map((displayName, index) => ({
    id: guestIds[index]!,
    userName: displayName.toLowerCase().replace(' ', '.'),
    displayName,
    mainPhotoId: null,
    bio: '',
    notifyByEmail: false,
    photos: [],
  }));
  return [...members, ...guests];
}

/** Jane has as many as there can be. */
const photoCounts: Record<string, number> = { bob: 3, jane: 12 };

function photosOf(userName: string, mainPhotoId: string): PhotoDto[] {
  const others = Array.from(
    { length: (photoCounts[userName] ?? 1) - 1 },
    (_, index) => `photo-${index + 2}-of-${userName}`,
  );
  return [mainPhotoId, ...others].map((id, index) => ({
    id,
    isMain: index === 0,
    width: 640,
    height: 640,
    createdAt: `2026-11-${String(20 - index).padStart(2, '0')}T10:00:00Z`,
  }));
}

export function demoFollows() {
  const id = (name: string) => people.find(({ userName }) => userName === name)!.id;
  const pairs = [
    ['bob', 'jane'],
    ['bob', 'mia'],
    ['jane', 'bob'],
    ['sam', 'bob'],
    ['mia', 'bob'],
    ['ava', 'jane'],
  ] as const;
  const follows = pairs.map(([follower, followed]) => ({
    follower: id(follower),
    followed: id(followed),
  }));
  return [...guestIds.map((follower) => ({ follower, followed: id('jane') })), ...follows];
}
