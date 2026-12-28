import { Button, type ButtonProps, Loader, Text, VisuallyHidden } from '@mantine/core';
import type { ReactNode } from 'react';

interface Props extends ButtonProps {
  busy: boolean;
  /** What a screen reader says in the meantime. */
  busyText: string;
  /** Everybody sees the text, for work that can take longer than a moment. */
  showBusyText?: boolean;
  type?: 'submit' | 'button';
  onClick?: () => void;
  children: ReactNode;
}

/**
 * Shows that its work is going on. In the meantime it keeps its name and the focus, which a disabled button would lose, so whoever uses it has
 * to ignore more clicks. `Form` and `useAction` do.
 */
export function BusyButton({
  busy,
  busyText,
  showBusyText = false,
  type = 'button',
  children,
  ...others
}: Props) {
  const news = busy && busyText;
  return (
    <>
      <Button
        type={type}
        aria-disabled={busy}
        leftSection={busy && <Loader size={16} color="currentColor" aria-hidden />}
        {...others}
      >
        {children}
      </Button>
      {/* Beside the button: a screen reader takes everything inside it as its name. */}
      {showBusyText ? (
        <Text role="status" size="sm" c="dimmed">
          {news}
        </Text>
      ) : (
        <VisuallyHidden role="status">{news}</VisuallyHidden>
      )}
    </>
  );
}
