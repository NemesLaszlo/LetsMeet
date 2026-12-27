import { Button } from '@mantine/core';
import {
  IconAlertTriangle,
  IconCloudOff,
  type Icon,
  IconLock,
  IconZoomQuestion,
} from '@tabler/icons-react';
import { type AppError, type ErrorKind } from '../../api/app-error';
import { ErrorText } from './error-text';
import { StatePanel } from './state-panel';

interface Props {
  error: AppError;
  retry?: () => void;
  retrying?: boolean;
}

const looks: Partial<Record<ErrorKind, { title: string; icon: Icon; final?: boolean }>> = {
  offline: { title: 'No connection', icon: IconCloudOff },
  notFound: { title: 'Not found', icon: IconZoomQuestion, final: true },
  forbidden: { title: 'No permission', icon: IconLock, final: true },
};

/** What failed, and "Try again" where that can help. */
export function ErrorPanel({ error, retry, retrying }: Props) {
  const { title, icon, final } = looks[error.kind] ?? {
    title: 'This could not be loaded',
    icon: IconAlertTriangle,
  };
  return (
    <StatePanel
      icon={icon}
      title={title}
      action={
        retry &&
        !final && (
          <Button variant="default" onClick={retry} aria-disabled={retrying}>
            {retrying ? 'Trying again' : 'Try again'}
          </Button>
        )
      }
    >
      <ErrorText error={error} />
    </StatePanel>
  );
}
