import { screen } from '@testing-library/react';
import { useState } from 'react';
import { describe, expect, it, vi } from 'vitest';
import type { OfferedPermission } from '../../api/account';
import { offeredPermissions } from '../../mocks/permissions';
import { show } from '../../mocks/render';
import contract from '../../../../Backend/LetsMeet/openapi.json';
import { PermissionMatrix } from './permission-matrix';
import { change, withIncluded } from './selection';
import { permissionTexts } from './texts';

it('every permission of the server has a name and a sentence, and no text is left over', () => {
  expect(Object.keys(permissionTexts).sort()).toEqual(
    offeredPermissions.map(({ name }) => name).sort(),
  );
  for (const { name, allows } of Object.values(permissionTexts)) {
    expect(name).not.toBe('');
    expect(allows).toMatch(/\.$/);
  }
});

it('every permission that the contract asks for has a text', () => {
  // The contract has no list of all permissions, only the one that each operation needs.
  const needed = JSON.stringify(contract.paths).matchAll(/"x-permission":"(\w+)"/g);
  const names = new Set([...needed].map(([, name]) => name));
  expect(names.size).toBeGreaterThan(1);
  for (const name of names) expect(Object.keys(permissionTexts)).toContain(name);
});

describe('what is ticked', () => {
  const all = offeredPermissions.map(({ name }) => name);

  it.each([
    [[], ['Public']],
    [['UserAdmin'], ['Public', 'UserReader', 'UserAdmin']],
    [['SuperAdmin'], all],
    // A permission that the server does not know anymore.
    [
      ['Gone', 'AuditReader'],
      ['Public', 'AuditReader'],
    ],
  ])('with %j', (held, expected) => {
    expect(withIncluded(offeredPermissions, held)).toEqual(expected);
  });

  it.each([
    ['gives what it includes', [], 'UserAdmin', true, ['Public', 'UserReader', 'UserAdmin']],
    [
      'takes what includes it',
      ['UserAdmin', 'AuditReader'],
      'UserReader',
      false,
      ['Public', 'AuditReader'],
    ],
    ['keeps what it included', ['UserAdmin'], 'UserAdmin', false, ['Public', 'UserReader']],
    [
      'keeps the rest of an administrator',
      ['SuperAdmin'],
      'StatusReader',
      false,
      all.filter((name) => name !== 'StatusReader' && name !== 'SuperAdmin'),
    ],
  ] as const)('%s', (_, held, permission, give, expected) => {
    expect(change(offeredPermissions, [...held], permission, give)).toEqual(expected);
  });
});

describe('PermissionMatrix', () => {
  const box = (name: string) => screen.getByRole('checkbox', { name });

  function Example({
    offered = offeredPermissions,
    onChange,
  }: {
    offered?: OfferedPermission[];
    onChange?: (value: string[]) => void;
  }) {
    const [value, setValue] = useState<string[]>([]);
    return (
      <PermissionMatrix
        offered={offered}
        value={value}
        onChange={(next) => {
          setValue(next);
          onChange?.(next);
        }}
      />
    );
  }

  it('has a checkbox with a name and a sentence for each permission, in groups', () => {
    show(<Example />);
    expect(screen.getAllByRole('checkbox')).toHaveLength(offeredPermissions.length);
    expect(screen.getAllByRole('group')).toHaveLength(3);
    expect(screen.getByRole('group', { name: 'Monitoring' })).toContainElement(box('Audit'));
    expect(box('Audit')).toHaveAccessibleDescription(permissionTexts.AuditReader.allows);
  });

  it('ticks and unticks the others that belong together, and says so', async () => {
    const onChange = vi.fn();
    const { user } = show(<Example onChange={onChange} />);
    await user.click(box('Manage users'));
    expect(box('See users')).toBeChecked();
    expect(screen.getByRole('status')).toHaveTextContent('Also ticked: See users');
    expect(onChange).toHaveBeenLastCalledWith(['Public', 'UserReader', 'UserAdmin']);

    await user.click(box('See users'));
    expect(box('Manage users')).not.toBeChecked();
    expect(screen.getByRole('status')).toHaveTextContent('Also unticked: Manage users');
    expect(onChange).toHaveBeenLastCalledWith(['Public']);

    await user.click(box('Audit'));
    expect(screen.getByRole('status')).toBeEmptyDOMElement();
  });

  it('has basic access ticked for everybody', () => {
    show(<Example />);
    expect(box('Basic access')).toBeChecked();
    expect(box('Basic access')).toBeDisabled();
  });

  it('shows a permission without a text under the name of the server', async () => {
    const onChange = vi.fn();
    const offered = [...offeredPermissions, { name: 'RoomAdmin', includes: ['Public'] }];
    const { user } = show(<Example offered={offered} onChange={onChange} />);
    await user.click(box('RoomAdmin'));
    expect(onChange).toHaveBeenLastCalledWith(['Public', 'RoomAdmin']);
  });
});
