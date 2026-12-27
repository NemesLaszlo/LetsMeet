import type { RouteObject } from 'react-router';
import { paths } from '../../shared/paths';

export const adminRoutes: RouteObject[] = [
  { path: paths.audit, lazy: () => import('./audit-page') },
  { path: paths.apiErrors, lazy: () => import('./api-errors-page') },
  { path: paths.logFiles, lazy: () => import('./log-files-page') },
  { path: paths.status, lazy: () => import('./status-page') },
  { path: paths.settings, lazy: () => import('./settings-page') },
];
