/**
 * The addresses of all pages, so that a feature can link to another one without importing it. Names of people never go into an address,
 * because a name from a company directory can have any sign in it.
 */
export const paths = {
  signIn: '/sign-in',
  register: '/register',
  confirmEmail: '/confirm-email',
  forgotPassword: '/forgot-password',
  resetPassword: '/reset-password',

  activities: '/activities',
  newActivity: '/activities/new',
  activity: (id: string) => `/activities/${id}`,
  editActivity: (id: string) => `/activities/${id}/edit`,
  member: (id: string) => `/members/${id}`,
  account: '/account',

  moderation: '/moderation',
  report: (id: string) => `/moderation/${id}`,

  administration: '/admin',
  users: '/admin/users',
  audit: '/admin/audit',
  apiErrors: '/admin/errors',
  logFiles: '/admin/logs',
  status: '/admin/status',
  settings: '/admin/settings',
} as const;
