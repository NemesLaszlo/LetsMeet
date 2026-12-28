import { Text } from '@mantine/core';
import { modals } from '@mantine/modals';

interface Question {
  /** Names the thing: "Delete “Museum night”?" */
  title: string;
  /** What happens then, and whether it can be undone. */
  text: string;
  /** The button says what it does: "Delete activity", not "OK". */
  confirm: string;
  cancel?: string;
  danger?: boolean;
}

/** Asks before something is lost. Resolves to false when the dialog is closed in any other way than with the button. */
export function confirm({ title, text, confirm, cancel = 'Cancel', danger }: Question) {
  return new Promise<boolean>((resolve) => {
    modals.openConfirmModal({
      title,
      children: <Text>{text}</Text>,
      labels: { confirm, cancel },
      confirmProps: { color: danger ? 'red' : undefined },
      onConfirm: () => resolve(true),
      // Also runs after onConfirm, when the promise has its answer already.
      onClose: () => resolve(false),
    });
  });
}
