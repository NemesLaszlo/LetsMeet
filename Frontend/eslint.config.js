import js from '@eslint/js';
import reactHooks from 'eslint-plugin-react-hooks';
import reactRefresh from 'eslint-plugin-react-refresh';
import { defineConfig, globalIgnores } from 'eslint/config';
import globals from 'globals';
import { readdirSync } from 'node:fs';
import tseslint from 'typescript-eslint';

const useMantine = 'Use the component of Mantine or the one in src/shared instead.';

/** Controls that every browser draws in its own way. */
const nativeControls = [
  {
    selector:
      'JSXOpeningElement[name.name=/^(button|dialog|input|meter|option|progress|select|textarea)$/]',
    message: `No default controls of the browser. ${useMantine}`,
  },
  {
    selector: 'JSXOpeningElement[name.name="form"]',
    message: 'Use Form in src/shared/form, which handles errors, focus and double clicks.',
  },
  {
    selector:
      'JSXAttribute[name.name="type"][value.value=/^(color|date|datetime-local|file|month|range|time|week)$/]',
    message: `This type opens a control of the browser. ${useMantine}`,
  },
];

const mocks = {
  group: ['**/mocks/*', '**/mocks', 'msw', 'msw/*'],
  message: 'Mocks are for tests only.',
};
const oneOfEach = [
  {
    name: '@mantine/core',
    importNames: ['NativeSelect'],
    message: 'It is a control of the browser. Use Select.',
  },
  { name: '@mantine/core', importNames: ['Badge'], message: 'Use Badge in src/shared.' },
  {
    name: '@mantine/core',
    importNames: ['Modal'],
    message: 'Use Dialog or confirm in src/shared.',
  },
  {
    name: '@mantine/core',
    importNames: ['PasswordInput'],
    message: 'Use PasswordField in src/shared/form.',
  },
  { name: '@mantine/core', importNames: ['Avatar'], message: 'Use MemberAvatar in src/shared.' },
  { name: '@mantine/notifications', message: 'Use toasts in src/shared.' },
  { name: '@mantine/modals', message: 'Use confirm in src/shared.' },
  {
    name: 'react-router',
    importNames: ['Form', 'useSubmit'],
    message: 'Use Form in src/shared/form.',
  },
];

const features = readdirSync(`${import.meta.dirname}/src/features`);

export default defineConfig(
  globalIgnores(['dist', 'test-results', 'playwright-report', 'src/api/generated']),
  js.configs.recommended,
  tseslint.configs.strict,
  tseslint.configs.stylistic,
  {
    rules: {
      '@typescript-eslint/no-non-null-assertion': 'off',
      '@typescript-eslint/no-unused-vars': [
        'error',
        { argsIgnorePattern: '^_', varsIgnorePattern: '^_', ignoreRestSiblings: true },
      ],
      'no-restricted-globals': [
        'error',
        ...['alert', 'confirm', 'prompt'].map((name) => ({
          name,
          message: 'Use confirm or toasts in src/shared.',
        })),
      ],
      'no-restricted-properties': [
        'error',
        ...['alert', 'confirm', 'prompt'].map((property) => ({
          object: 'window',
          property,
          message: 'Use confirm or toasts in src/shared.',
        })),
      ],
    },
  },
  {
    files: ['src/**/*.{ts,tsx}', 'e2e/parts/*.tsx'],
    extends: [reactHooks.configs.flat['recommended-latest'], reactRefresh.configs.vite],
    languageOptions: { globals: globals.browser },
    rules: {
      'no-restricted-syntax': ['error', ...nativeControls],
      'no-restricted-imports': ['error', { patterns: [mocks] }],
      // A route file names its page `Component`, and the parts of a test page live next to it.
      'react-refresh/only-export-components': ['error', { allowConstantExport: true }],
    },
  },
  ...features.map((feature) => ({
    files: [`src/features/${feature}/**/*.{ts,tsx}`],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          paths: oneOfEach,
          patterns: [
            mocks,
            {
              group: features.filter((other) => other !== feature).map((other) => `**/${other}/**`),
              message: 'A feature does not import another one. Move what both need to src/shared.',
            },
            { group: ['**/app/*'], message: 'A feature does not know the frame around it.' },
          ],
        },
      ],
    },
  })),
  {
    files: ['src/shared/**/*.{ts,tsx}'],
    rules: {
      'no-restricted-imports': [
        'error',
        {
          patterns: [
            mocks,
            { group: ['**/features/**', '**/app/*'], message: 'Shared parts know no feature.' },
          ],
        },
      ],
    },
  },
  {
    files: ['**/*.test.{ts,tsx}', '**/mocks.ts', 'src/mocks/**'],
    rules: { 'no-restricted-imports': 'off', 'react-refresh/only-export-components': 'off' },
  },
  {
    files: ['*.{js,ts}', 'vite/**', 'e2e/**/*.{ts,js,mjs}'],
    languageOptions: { globals: globals.node },
  },
  { files: ['public/*.js'], languageOptions: { globals: globals.browser, sourceType: 'script' } },
);
