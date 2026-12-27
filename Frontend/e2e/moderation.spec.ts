import { checkPages } from './support';

checkPages([
  { name: 'moderation', path: '/moderation', heading: 'Moderation', scenario: { user: 'sam' } },
  { name: 'report', path: '/moderation/1', heading: 'Report', scenario: { user: 'sam' } },
]);
