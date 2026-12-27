import { Text } from '@mantine/core';
import type { AppError } from '../../api/app-error';

/** What went wrong, with the number that finds the request in the log files. */
export function ErrorText({ error }: { error: AppError }) {
  return (
    <>
      {error.message}
      {error.requestId && (
        <Text span display="block" size="sm" c="dimmed" mt={4}>
          Request number: {error.requestId}
        </Text>
      )}
    </>
  );
}
