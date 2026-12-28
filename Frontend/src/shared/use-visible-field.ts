import { useEffect } from 'react';

/**
 * Keeps the field in use in sight when the on-screen keyboard opens and makes the window lower. The browser does this for a field that
 * gets the focus, but not when the keyboard changes its height later.
 */
export function useVisibleField(): void {
  useEffect(() => {
    function show(): void {
      const field = document.activeElement;
      if (field?.matches('input, textarea, [contenteditable="true"]')) {
        field.scrollIntoView({ block: 'nearest' });
      }
    }
    const viewport = window.visualViewport;
    viewport?.addEventListener('resize', show);
    return () => viewport?.removeEventListener('resize', show);
  }, []);
}
