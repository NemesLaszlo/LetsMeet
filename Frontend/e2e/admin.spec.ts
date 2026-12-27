import { checkPages } from './support';

checkPages([
  { name: 'audit', path: '/admin/audit', heading: 'Audit', scenario: { user: 'ava' } },
  { name: 'api-errors', path: '/admin/errors', heading: 'API errors', scenario: { user: 'ava' } },
  { name: 'log-files', path: '/admin/logs', heading: 'Log files', scenario: { user: 'ava' } },
  { name: 'status', path: '/admin/status', heading: 'Status', scenario: { user: 'ava' } },
  { name: 'settings', path: '/admin/settings', heading: 'Settings', scenario: { user: 'ava' } },
]);
