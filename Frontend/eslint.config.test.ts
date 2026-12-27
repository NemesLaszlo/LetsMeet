import { ESLint } from 'eslint';
import tseslint from 'typescript-eslint';
import { expect, it } from 'vitest';

// The rules tested here need no types, and reading the types of the whole application takes long.
const eslint = new ESLint({ overrideConfig: [tseslint.configs.disableTypeChecked] });

async function problems(code: string, filePath = 'src/features/activities/example.tsx') {
  const [result] = await eslint.lintText(code, { filePath });
  return result!.messages.map(({ ruleId }) => ruleId);
}

it.each([
  '<select />',
  '<input />',
  '<button />',
  '<textarea />',
  '<form />',
  '<Example type="date" />',
])('refuses the default control %s', async (element) => {
  expect(await problems(`export const a = () => ${element};`)).toContain('no-restricted-syntax');
});

it.each([
  "import { memberRoutes } from '../members/routes';",
  "import { createHandlers } from '../../mocks/handlers';",
  "import { Shell } from '../../app/shell';",
  "import { NativeSelect } from '@mantine/core';",
  "import { modals } from '@mantine/modals';",
  "import { PasswordInput } from '@mantine/core';",
])('refuses in a feature: %s', async (line) => {
  expect(await problems(line)).toContain('no-restricted-imports');
});

it('refuses the dialogs of the browser', async () => {
  expect(await problems("window.confirm('Sure?');")).toContain('no-restricted-properties');
  expect(await problems("alert('Done');")).toContain('no-restricted-globals');
});

it('lets shared parts know no feature', async () => {
  const line = "import { memberRoutes } from '../features/members/routes';";
  expect(await problems(line, 'src/shared/example.ts')).toContain('no-restricted-imports');
});
