import '@mantine/core/styles.css';
import '@mantine/dates/styles.css';
import '@mantine/notifications/styles.css';
import '../styles/global.css';

import { localStorageColorSchemeManager, MantineProvider } from '@mantine/core';
import { ModalsProvider } from '@mantine/modals';
import { Notifications } from '@mantine/notifications';
import { type QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { type ReactNode, useEffect } from 'react';
import { listenToOtherTabs } from '../shared/session/session';
import { colorVariables, theme } from '../styles/theme';

const colorSchemeManager = localStorageColorSchemeManager({ key: 'letsmeet-color-scheme' });

/** Everything around the pages: theme, dialogs, messages and the store of the server data. */
export function App({ client, children }: { client: QueryClient; children: ReactNode }) {
  useEffect(() => listenToOtherTabs(client), [client]);
  return (
    <MantineProvider
      theme={theme}
      cssVariablesResolver={colorVariables}
      colorSchemeManager={colorSchemeManager}
      defaultColorScheme="auto"
    >
      <QueryClientProvider client={client}>
        <ModalsProvider labels={{ confirm: 'OK', cancel: 'Cancel' }}>{children}</ModalsProvider>
        <Notifications position="top-right" limit={3} />
      </QueryClientProvider>
    </MantineProvider>
  );
}
