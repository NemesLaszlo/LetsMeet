import { Stack, Title } from '@mantine/core';
import { NotBuiltYet } from '../../shared/states/not-built-yet';

/** The comments of the activity whose page it is in. The address has the id, and `useOutletContext<ActivityDto>()` gives the activity. */
export function Component() {
  return (
    <Stack component="section" aria-labelledby="comments">
      <Title order={2} id="comments">
        Comments
      </Title>
      <NotBuiltYet />
    </Stack>
  );
}
