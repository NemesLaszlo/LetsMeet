import { Alert, Skeleton, Stack } from '@mantine/core';
import { useQuery } from '@tanstack/react-query';
import { Navigate, useSearchParams } from 'react-router';
import { useAppInfo } from '../../shared/app-info';
import { Page } from '../../shared/page';
import { safePath } from '../../shared/safe-path';
import { sessionQuery, signInMethodsQuery } from '../../shared/session/session';
import { QueryView } from '../../shared/states/query-view';
import { SetupForm } from './setup-form';
import { SignInMethodsView } from './sign-in-methods-view';

/** Shows every way to sign in that the server offers. In a new installation it asks for the first administrator instead. */
export function Component() {
  const { name, demo } = useAppInfo();
  const [search] = useSearchParams();
  const returnUrl = safePath(search.get('returnUrl'));
  const session = useQuery(sessionQuery);
  const methods = useQuery(signInMethodsQuery);

  // Also the way on after signing in here or in another tab.
  if (session.data?.user) return <Navigate replace to={returnUrl} />;

  const setupOpen = methods.data?.setupOpen;
  return (
    <Page
      title={setupOpen ? `Set up ${name}` : 'Sign in'}
      description={
        setupOpen && 'Create the first administrator, who manages the users and the settings.'
      }
    >
      <QueryView query={methods} loading={<FormSkeleton />}>
        {(offered) =>
          offered.setupOpen ? (
            <SetupForm />
          ) : (
            <Stack>
              {demo && (
                <Alert variant="default" title="Demo data is on">
                  Sign in as <strong>bob</strong>. The password is in the README.
                </Alert>
              )}
              <SignInMethodsView methods={offered} returnUrl={returnUrl} />
            </Stack>
          )
        }
      </QueryView>
    </Page>
  );
}

function FormSkeleton() {
  return (
    <Stack>
      <Skeleton height={68} />
      <Skeleton height={68} />
      <Skeleton height={44} />
    </Stack>
  );
}
