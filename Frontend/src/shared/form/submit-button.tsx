import { Button, type ButtonProps, Loader, VisuallyHidden } from '@mantine/core';
import type { ReactNode } from 'react';

interface Props extends ButtonProps {
  busy: boolean;
  children: ReactNode;
}

/**
 * Sends a form. While it is being sent the button keeps its name and the focus, which a disabled one would lose. `Form` ignores more clicks.
 */
export function SubmitButton({ busy, children, ...others }: Props) {
  return (
    <>
      <Button
        type="submit"
        aria-disabled={busy}
        leftSection={busy && <Loader size={16} color="currentColor" aria-hidden />}
        {...others}
      >
        {children}
      </Button>
      {/* Beside the button: a screen reader takes everything inside it as its name. */}
      <VisuallyHidden role="status">{busy && 'Sending…'}</VisuallyHidden>
    </>
  );
}
