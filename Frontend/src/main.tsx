import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { createBrowserRouter } from 'react-router';
import { RouterProvider } from 'react-router/dom';
import { App } from './app/app';
import { routes } from './app/routes';
import { createQueryClient } from './shared/session/query-client';

const client = createQueryClient();
const router = createBrowserRouter(routes);

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App client={client}>
      <RouterProvider router={router} />
    </App>
  </StrictMode>,
);
