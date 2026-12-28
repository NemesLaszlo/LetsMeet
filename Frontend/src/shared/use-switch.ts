import { notifyManager } from '@tanstack/react-query';
import { useState } from 'react';
import { useAction } from './use-action';

/**
 * Something that is on or off for the person, such as following a member. It changes at once, and changes back when the server refuses.
 * `change` tells the server and then loads again what shows it.
 */
export function useSwitch(isOn: boolean, change: (on: boolean) => Promise<unknown>) {
  /** What the person has just asked for, until the data is loaded again. */
  const [wanted, setWanted] = useState<boolean>();
  const shown = wanted ?? isOn;
  const { run } = useAction(async () => {
    setWanted(!shown);
    try {
      await change(!shown);
    } finally {
      // In the line behind the data that was loaded again. Before it, the old state would show for a moment.
      notifyManager.schedule(() => setWanted(undefined));
    }
  });
  return { isOn: shown, toggle: () => void run() };
}
