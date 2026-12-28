import { Outlet } from 'react-router';
import { Page } from '../../shared/page';
import { NotBuiltYet } from '../../shared/states/not-built-yet';

export function Component() {
  return (
    <Page title="Activity">
      <NotBuiltYet />
      <Outlet />
    </Page>
  );
}
