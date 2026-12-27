import { IconTools } from '@tabler/icons-react';
import { StatePanel } from './state-panel';

/** Stands in the place of a page that is still to be built. This file goes away with the last one. */
export function NotBuiltYet() {
  return (
    <StatePanel icon={IconTools} title="Not built yet">
      This page is on its way. Its address and its place in the navigation are ready.
    </StatePanel>
  );
}
