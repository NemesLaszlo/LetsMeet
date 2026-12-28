import type { OfferedPermission } from '../api/account';
import type { Permission } from '../shared/permissions/texts';

const others: OfferedPermission[] = [
  { name: 'Public', includes: [] },
  { name: 'UserReader', includes: ['Public'] },
  { name: 'UserAdmin', includes: ['Public', 'UserReader'] },
  { name: 'AuditReader', includes: ['Public'] },
  { name: 'ErrorAuditReader', includes: ['Public'] },
  { name: 'LogFilesReader', includes: ['Public'] },
  { name: 'StatusReader', includes: ['Public'] },
  { name: 'Moderator', includes: ['Public'] },
];

/** What the server answers when it is asked for its permissions. */
export const offeredPermissions: OfferedPermission[] = [
  ...others,
  { name: 'SuperAdmin', includes: others.map(({ name }) => name) },
];

/** The permissions of somebody who was given only this one, as the server sends them: with all that it includes. */
export function holding(permission: Permission): string[] {
  const { includes } = offeredPermissions.find(({ name }) => name === permission)!;
  return [...includes, permission];
}
