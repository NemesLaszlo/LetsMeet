import { Stack } from '@mantine/core';
import { Page } from '../../../shared/page';
import { NotBuiltYet } from '../../../shared/states/not-built-yet';
import classes from './own-account.module.css';
import { OwnData } from './own-data';

export function Component() {
  return (
    <Page title="Account">
      <Stack className={classes.parts}>
        <OwnData />
        <NotBuiltYet />
      </Stack>
    </Page>
  );
}
