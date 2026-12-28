import { useQuery } from '@tanstack/react-query';
import { Navigate } from 'react-router';
import { Page } from '../../shared/page';
import { paths } from '../../shared/paths';
import { signInMethodsQuery } from '../../shared/session/session';
import { NotBuiltYet } from '../../shared/states/not-built-yet';

export function Component() {
  const methods = useQuery(signInMethodsQuery);
  // The first account of a new installation is its administrator, and the sign-in page has the form for it.
  if (methods.data?.setupOpen) return <Navigate replace to={paths.signIn} />;
  return (
    <Page title="Create an account">
      <NotBuiltYet />
    </Page>
  );
}
