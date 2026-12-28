import type { RouteObject } from 'react-router';
import { paths } from '../../shared/paths';

export const moderationRoutes: RouteObject[] = [
  { path: paths.moderation, lazy: () => import('./reports-page') },
  { path: paths.report(':id'), lazy: () => import('./report-page') },
];
