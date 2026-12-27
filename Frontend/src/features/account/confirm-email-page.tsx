import { Page } from '../../shared/page';
import { NotBuiltYet } from '../../shared/states/not-built-yet';

export function Component() {
  return (
    <Page title="Confirm your email">
      <NotBuiltYet />
    </Page>
  );
}
