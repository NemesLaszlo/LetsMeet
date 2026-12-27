import { checkPages } from './support';

checkPages([
  { name: 'own-account', path: '/account', heading: 'Account', scenario: { user: 'bob' } },
]);
