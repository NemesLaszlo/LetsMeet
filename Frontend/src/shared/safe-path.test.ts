import { describe, expect, it } from 'vitest';
import { startPage } from './brand';
import { safePath } from './safe-path';

describe('safePath', () => {
  it.each([
    '/account',
    '/members/1?tab=photos',
    '/moderation/7#text',
    '/activities?day=2027-01-05',
  ])('keeps %s', (path) => {
    expect(safePath(path)).toBe(path);
  });

  it.each([
    null,
    undefined,
    '',
    'account',
    'https://evil.example/',
    'javascript:alert(1)',
    '//evil.example',
    '/\\evil.example',
    '/.//evil.example',
    '/x/..//evil.example',
    '/%2e//evil.example',
    '/./\\evil.example',
    '/x/%2E%2e//evil.example',
    '/\t/evil.example',
    '/\n\\evil.example',
    '//[',
  ])('leads %j to the start page', (path) => {
    expect(safePath(path)).toBe(startPage);
  });

  it('never gives an address of another site', () => {
    for (const path of ['/.//evil.example', '/%2e//evil.example/x', '/a/b/../..//evil.example']) {
      expect(new URL(safePath(path), location.origin).origin).toBe(location.origin);
    }
  });
});
