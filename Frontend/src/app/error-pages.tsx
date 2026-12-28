import { Button } from '@mantine/core';
import { IconAlertTriangle, IconLock, IconZoomQuestion } from '@tabler/icons-react';
import { Link } from 'react-router';
import { startPage } from '../shared/brand';
import { Page } from '../shared/page';
import { StatePanel } from '../shared/states/state-panel';

export function NotFoundPage() {
  return (
    <Page title="Page not found">
      <StatePanel
        icon={IconZoomQuestion}
        title="There is no page at this address"
        action={
          <Button component={Link} to={startPage}>
            Go to the activities
          </Button>
        }
      >
        The address may have a mistake in it, or the page was removed.
      </StatePanel>
    </Page>
  );
}

/** The page is there, but not for this person. The server would refuse its data too. */
export function ForbiddenPage() {
  return (
    <Page title="You may not open this">
      <StatePanel
        icon={IconLock}
        title="Your account has no permission for this page"
        action={
          <Button component={Link} to={startPage}>
            Go to the activities
          </Button>
        }
      >
        If you need it for your work, ask an administrator for the permission.
      </StatePanel>
    </Page>
  );
}

/** A page that failed while it was drawn, or whose files are gone because a new version was installed. */
export function PageError() {
  return (
    <Page title="Something went wrong">
      <StatePanel
        icon={IconAlertTriangle}
        title="This page could not be shown"
        action={<Button onClick={() => location.reload()}>Reload the page</Button>}
      >
        A new version may have been installed in the meantime. Reloading usually helps.
      </StatePanel>
    </Page>
  );
}
