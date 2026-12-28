/** The parts of the permission table, in this order. */
export const permissionGroups = {
  accounts: 'Accounts',
  monitoring: 'Monitoring',
  activities: 'Activities',
} as const;

export interface PermissionText {
  group: keyof typeof permissionGroups;
  name: string;
  /** One sentence that says what somebody with this permission can do. */
  allows: string;
}

/**
 * How the permissions of the server are called here. This is the only place in the frontend that lists them: another permission is one more
 * entry. What a permission includes is not repeated, because the server says it.
 */
export const permissionTexts = {
  Public: {
    group: 'accounts',
    name: 'Basic access',
    allows: 'Use every page that needs no other permission, as everybody can.',
  },
  UserReader: {
    group: 'accounts',
    name: 'See users',
    allows: 'Open the page Users with all accounts and their permissions.',
  },
  UserAdmin: {
    group: 'accounts',
    name: 'Manage users',
    allows:
      'Disable, enable and delete accounts that have only basic access, and create links for a new password.',
  },
  SuperAdmin: {
    group: 'accounts',
    name: 'Administrator',
    allows: 'Do everything, also what nobody else can: give permissions and change the settings.',
  },
  AuditReader: {
    group: 'monitoring',
    name: 'Audit',
    allows: 'Open and export the audit, which says who changed what.',
  },
  ErrorAuditReader: {
    group: 'monitoring',
    name: 'API errors',
    allows: 'Open and export the list of requests that failed.',
  },
  LogFilesReader: {
    group: 'monitoring',
    name: 'Log files',
    allows: 'Open the log files of the server.',
  },
  StatusReader: {
    group: 'monitoring',
    name: 'Status',
    allows: 'See whether the server and everything it needs are working.',
  },
  Moderator: {
    group: 'activities',
    name: 'Moderator',
    allows: 'Handle reports, remove activities, comments and photos, and clear texts.',
  },
} satisfies Record<string, PermissionText>;

export type Permission = keyof typeof permissionTexts;

/** The server may be newer than this page. Its permission then shows with the name that the server uses, so that it can be given and taken. */
export function permissionText(permission: string): PermissionText {
  const texts: Record<string, PermissionText> = permissionTexts;
  return texts[permission] ?? { group: 'activities', name: permission, allows: '' };
}
