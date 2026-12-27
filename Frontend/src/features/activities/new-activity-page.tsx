import { Page } from '../../shared/page';
import { NotBuiltYet } from '../../shared/states/not-built-yet';

export function Component() {
  return (
    <Page title="New activity">
      <NotBuiltYet />
    </Page>
  );
}
