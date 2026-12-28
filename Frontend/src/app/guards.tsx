import { useQuery } from '@tanstack/react-query';
import { Navigate, Outlet, useLocation } from 'react-router';
import { toAppError } from '../api/app-error';
import { paths } from '../shared/paths';
import type { Permission } from '../shared/permissions/texts';
import { hasPermission, sessionQuery } from '../shared/session/session';
import { UserContext, useUser } from '../shared/session/user-context';
import { ErrorPanel } from '../shared/states/error-panel';
import { ForbiddenPage } from './error-pages';
import { AppLoading } from './root';

/** The one place that leads to the sign-in page, whenever nobody is signed in: at the start, after signing out, after a 401. */
export function RequireSignedIn() {
  const session = useQuery(sessionQuery);
  const { pathname, search, hash } = useLocation();

  if (!session.data) {
    if (!session.isError) return <AppLoading />;
    return (
      <main>
        <ErrorPanel
          error={toAppError(session.error)}
          retry={() => void session.refetch()}
          retrying={session.isFetching}
        />
      </main>
    );
  }

  const { user, left } = session.data;
  if (!user) {
    const place = pathname + search + hash;
    const from = left || place === '/' ? '' : `?${new URLSearchParams({ returnUrl: place })}`;
    return <Navigate replace to={paths.signIn + from} />;
  }
  return (
    // The key builds all pages anew when somebody else has signed in, so nothing of the previous person stays in them.
    <UserContext key={user.id} value={user}>
      <Outlet />
    </UserContext>
  );
}

export function RequirePermission({ permission }: { permission: Permission }) {
  return hasPermission(useUser(), permission) ? <Outlet /> : <ForbiddenPage />;
}
