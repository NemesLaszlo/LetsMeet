import type { RouteObject } from 'react-router';
import { paths } from '../../shared/paths';

export const activityRoutes: RouteObject[] = [
  { path: paths.activities, lazy: () => import('./activities-page') },
  { path: paths.newActivity, lazy: () => import('./new-activity-page') },
  { path: paths.activity(':id'), lazy: () => import('./activity-page') },
  { path: paths.editActivity(':id'), lazy: () => import('./edit-activity-page') },
];
