import { StrictMode } from 'react';
import { createRoot } from 'react-dom/client';
import { MemoryRouter } from 'react-router';
import { App } from '../../src/app/app';
import { createQueryClient } from '../../src/shared/session/query-client';
import { Parts } from './parts';

createRoot(document.getElementById('root')!).render(
  <StrictMode>
    <App client={createQueryClient()}>
      <MemoryRouter>
        <Parts />
      </MemoryRouter>
    </App>
  </StrictMode>,
);
