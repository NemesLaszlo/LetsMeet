import { notifications } from '@mantine/notifications';
import { toAppError } from '../api/app-error';
import { ErrorText } from './states/error-text';

/** Short messages at the edge of the screen. */
export const toasts = {
  /** Says that something worked. It goes away by itself. */
  done(text: string): void {
    notifications.show({ message: text, color: 'teal', autoClose: 5000 });
  },
  /** Says what failed. It stays until it is closed, because it may need more time to read. */
  failed(error: unknown): void {
    notifications.show({
      message: <ErrorText error={toAppError(error)} />,
      color: 'red',
      autoClose: false,
    });
  },
};
