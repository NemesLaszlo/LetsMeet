import '@testing-library/jest-dom/vitest';
import { notifications } from '@mantine/notifications';
import { cleanup, configure } from '@testing-library/react';
import { setupServer } from 'msw/node';
import { afterAll, afterEach, beforeAll, vi } from 'vitest';

// The first test of a file loads its page, which can take longer than the usual second on a busy computer.
configure({ asyncUtilTimeout: 10_000 });

export const mockServer = setupServer();

beforeAll(() => mockServer.listen({ onUnhandledFrame: 'error' }));
afterEach(() => {
  cleanup();
  // Messages are kept outside of React, and an error stays until somebody closes it.
  notifications.clean();
  mockServer.resetHandlers();
  history.replaceState(null, '', '/');
});
afterAll(() => mockServer.close());

// What Mantine needs and jsdom does not have, see https://mantine.dev/guides/vitest/
const { getComputedStyle } = window;
window.getComputedStyle = (element) => getComputedStyle(element);
window.HTMLElement.prototype.scrollIntoView = vi.fn();
window.scrollTo = vi.fn();
Object.defineProperty(window, 'matchMedia', {
  writable: true,
  value: (query: string) => ({
    matches: false,
    media: query,
    onchange: null,
    addEventListener: vi.fn(),
    removeEventListener: vi.fn(),
    dispatchEvent: vi.fn(),
  }),
});
Object.defineProperty(document, 'fonts', {
  writable: true,
  value: { addEventListener: vi.fn(), removeEventListener: vi.fn() },
});
/** Nothing ever comes into view, so a list loads its next part only when a test presses the button. */
window.IntersectionObserver = class {
  observe = vi.fn();
  unobserve = vi.fn();
  disconnect = vi.fn();
  takeRecords = vi.fn(() => []);
  root = null;
  rootMargin = '';
  scrollMargin = '';
  thresholds = [];
};
window.ResizeObserver = class {
  observe = vi.fn();
  unobserve = vi.fn();
  disconnect = vi.fn();
};
