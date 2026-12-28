import { type RefObject, useEffect, useRef } from 'react';

/**
 * After somebody has deleted an item of a list, its button is gone and with it the focus. This moves it to the button of the item that
 * follows, or to the container when none is left, which needs `tabIndex={-1}`. `ids` are the items in the order of the list, and each one is
 * an `li` with a button.
 */
export function useFocusAfterRemoval(container: RefObject<HTMLElement | null>, ids: string[]) {
  const removing = useRef<{ id: string; index: number }>(null);

  useEffect(() => {
    const gone = removing.current;
    if (!gone || ids.includes(gone.id)) return;
    removing.current = null;
    const { activeElement } = document;
    // Somebody may be busy elsewhere by now. The question before deleting can still be closing, and has the focus until then.
    const isLost =
      !activeElement ||
      activeElement === document.body ||
      activeElement.closest('[role="dialog"]') !== null;
    if (!isLost) return;
    const buttons = container.current?.querySelectorAll<HTMLElement>('li button');
    const next = buttons?.[Math.min(gone.index, buttons.length - 1)];
    (next ?? container.current)?.focus({ preventScroll: true });
  });

  /** Call it before the item disappears. */
  return (id: string) => {
    removing.current = { id, index: ids.indexOf(id) };
  };
}
