import { createContext, type RefObject, useContext, useEffect } from 'react';

/** What a form tells the dialog around it. */
export interface DialogLock {
  /** Whether the form inside is sending something. */
  isSending: () => boolean;
}

export const DialogLockContext = createContext<RefObject<DialogLock | null> | null>(null);

/**
 * Keeps the dialog around a form open while `sending` is true, so that the answer has a place. It is a ref and not a state, because a state
 * counts only after the next render, and Escape can come sooner than that after the click.
 */
export function useDialogLock(sending: RefObject<boolean>): void {
  const lockRef = useContext(DialogLockContext);
  useEffect(() => {
    if (!lockRef) return;
    lockRef.current = { isSending: () => sending.current };
    return () => {
      lockRef.current = null;
    };
  }, [lockRef, sending]);
}
