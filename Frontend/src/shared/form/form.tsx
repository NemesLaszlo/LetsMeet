import { Alert, Group, Stack, VisuallyHidden } from '@mantine/core';
import type { UseFormReturnType } from '@mantine/form';
import { useQueryClient } from '@tanstack/react-query';
import { type ReactNode, type SubmitEvent, useEffect, useRef, useState } from 'react';
import { type AppError, toAppError } from '../../api/app-error';
import { endSession } from '../session/session';
import { ErrorText } from '../states/error-text';
import { SubmitButton } from './submit-button';

interface Props<Values, Sent> {
  form: UseFormReturnType<Values, Sent>;
  /** Sends the values. What the server refuses about a field is shown at the field, everything else above the button. */
  send: (values: Sent) => Promise<unknown>;
  submitLabel: string;
  /** Refusals that belong to one field, by the code of the server: `{ UserNameTaken: 'userName' }`. */
  fieldOfCode?: Record<string, string>;
  /** For deleting. */
  danger?: boolean;
  /** Other buttons, for example "Cancel". */
  actions?: ReactNode;
  children: ReactNode;
}

/**
 * Every form of the application. It never uses the messages of the browser, sends only once at a time, moves the focus to the first wrong
 * field, and keeps what was typed when the server refuses it.
 */
export function Form<Values, Sent>(props: Props<Values, Sent>) {
  const { form, send, submitLabel, fieldOfCode = {}, danger, actions, children } = props;
  const client = useQueryClient();
  const element = useRef<HTMLFormElement>(null);
  const running = useRef(false);
  const [busy, setBusy] = useState(false);
  const [failure, setFailure] = useState<AppError | null>(null);
  /** Counts the refused attempts. A new number moves the focus again, and makes a screen reader read the same text again. */
  const [refused, setRefused] = useState(0);

  useEffect(() => {
    if (!refused) return;
    const wrong = element.current?.querySelector<HTMLElement>('[aria-invalid="true"]');
    // A group of choices cannot have the focus itself.
    (wrong?.querySelector('input') ?? wrong)?.focus();
  }, [refused]);

  function fieldOf({ code }: AppError): string | undefined {
    return code ? fieldOfCode[code] : undefined;
  }

  async function sendValues(values: Sent): Promise<void> {
    running.current = true;
    setBusy(true);
    setFailure(null);
    try {
      await send(values);
    } catch (thrown) {
      const error = toAppError(thrown);
      if (error.kind === 'unauthorized') endSession(client);
      const field = fieldOf(error);
      form.setErrors(field ? { [field]: error.message } : error.fields);
      setFailure(error);
      setRefused((count) => count + 1);
    } finally {
      running.current = false;
      setBusy(false);
    }
  }

  function showMistakes(): void {
    setFailure(null);
    setRefused((count) => count + 1);
  }

  function onSubmit(event: SubmitEvent<HTMLFormElement>): void {
    event.preventDefault();
    if (!running.current) form.onSubmit(sendValues, showMistakes)(event);
  }

  return (
    // The one form of the application.
    // eslint-disable-next-line no-restricted-syntax
    <form ref={element} noValidate onSubmit={onSubmit}>
      <Stack>
        {children}
        {failure &&
          (fieldOf(failure) ? (
            // The text is at its field already. A screen reader would not read it there when the focus has never left the field.
            <VisuallyHidden key={refused} role="alert">
              {failure.message}
            </VisuallyHidden>
          ) : (
            <Alert key={refused} color="red" role="alert">
              <ErrorText error={failure} />
            </Alert>
          ))}
        <Group justify={actions ? 'flex-end' : undefined} grow={!actions}>
          {actions}
          <SubmitButton busy={busy} color={danger ? 'red' : undefined}>
            {submitLabel}
          </SubmitButton>
        </Group>
      </Stack>
    </form>
  );
}
