import type { OfferedPermission } from '../../api/account';

/** What somebody has who holds these permissions: all that they include too, and `Public`. In the order of the server. */
export function withIncluded(offered: OfferedPermission[], held: string[]): string[] {
  const has = new Set(['Public', ...held]);
  for (const { name, includes } of offered) {
    if (held.includes(name)) includes.forEach((included) => has.add(included));
  }
  return offered.map(({ name }) => name).filter((name) => has.has(name));
}

/** Giving a permission gives what it includes. Taking one takes every other one that includes it, because that would give it again. */
export function change(
  offered: OfferedPermission[],
  held: string[],
  permission: string,
  give: boolean,
): string[] {
  if (give) return withIncluded(offered, [...held, permission]);
  const taken = offered
    .filter(({ name, includes }) => name === permission || includes.includes(permission))
    .map(({ name }) => name);
  return withIncluded(offered, held).filter((name) => !taken.includes(name));
}
