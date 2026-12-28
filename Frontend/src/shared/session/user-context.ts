import { createContext, use } from 'react';
import type { User } from '../../api/account';

export const UserContext = createContext<User | null>(null);

/** The signed-in user. It works on every page behind `RequireSignedIn`, which is all but the account pages. */
export function useUser(): User {
  const user = use(UserContext);
  if (!user) throw new Error('This component is only for pages of signed-in people.');
  return user;
}
