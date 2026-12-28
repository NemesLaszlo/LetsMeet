import { MantineProvider } from '@mantine/core';
import { ModalsProvider } from '@mantine/modals';
import { Notifications } from '@mantine/notifications';
import { type QueryClient, QueryClientProvider } from '@tanstack/react-query';
import { render } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import type { ReactNode } from 'react';
import { createMemoryRouter, type RouteObject, RouterProvider } from 'react-router';
import { routes } from '../app/routes';
import { createQueryClient } from '../shared/session/query-client';
import { colorVariables, theme } from '../styles/theme';
import { createStandIn } from './handlers';
import type { Scenario } from './scenario';
import { connectTo } from './socket';
import { mockServer } from './test-setup';

/** Starts the whole application at an address, against the stand-in for the server. */
export function openApp(path: string, scenario: Scenario = {}) {
  return open(routes, path, scenario);
}

/** Shows one component, for tests of a single part. */
export function show(
  element: ReactNode,
  { path = '/', ...scenario }: Scenario & { path?: string } = {},
) {
  return open([{ path: '*', element }], path, scenario);
}

function open(routes: RouteObject[], path: string, scenario: Scenario) {
  const { handlers, world } = createStandIn(scenario);
  mockServer.use(...handlers);
  connectTo(world.hub);
  const client: QueryClient = createQueryClient();
  client.setDefaultOptions({
    ...client.getDefaultOptions(),
    queries: { ...client.getDefaultOptions().queries, retry: false },
  });
  const router = createMemoryRouter(routes, { initialEntries: [path] });
  render(
    <MantineProvider theme={theme} cssVariablesResolver={colorVariables} env="test">
      <QueryClientProvider client={client}>
        <ModalsProvider>
          <RouterProvider router={router} />
        </ModalsProvider>
        <Notifications />
      </QueryClientProvider>
    </MantineProvider>,
  );
  return {
    user: userEvent.setup(),
    client,
    router,
    world,
    /** The address with its search part, as the browser would show it. */
    address: () => router.state.location.pathname + router.state.location.search,
  };
}
