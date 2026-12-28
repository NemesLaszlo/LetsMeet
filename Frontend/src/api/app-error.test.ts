import { expect, it } from 'vitest';
import { AppError, errorFromAnswer, toAppError } from './app-error';

it.each([
  [400, 'invalid'],
  [401, 'unauthorized'],
  [403, 'forbidden'],
  [404, 'notFound'],
  [409, 'conflict'],
  [413, 'invalid'],
  [429, 'tooMany'],
  [500, 'server'],
  [503, 'offline'],
  [418, 'unexpected'],
] as const)('reads %i as %s', (status, kind) => {
  expect(errorFromAnswer(status, undefined).kind).toBe(kind);
});

it('takes text, code, fields and request number out of the answer', () => {
  const error = errorFromAnswer(400, {
    requestId: 'R-1',
    error: 'InvalidInput',
    message: 'Some values are wrong.',
    details: { UserName: ['It is taken.', 'It is too long.'], email: 'It is missing.', count: 3 },
  });
  expect(error).toMatchObject({
    message: 'Some values are wrong.',
    code: 'InvalidInput',
    fields: { userName: 'It is taken.', email: 'It is missing.' },
    requestId: 'R-1',
  });
});

it('keeps texts about the inside of the server away, but not the request number', () => {
  const error = errorFromAnswer(500, { requestId: 'R-2', message: 'NullReferenceException' });
  expect(error.message).not.toContain('NullReference');
  expect(error.requestId).toBe('R-2');
});

it('says what is wrong when only the photos cannot be reached', () => {
  const answer = { requestId: 'R-3', error: 'FileStoreUnavailable', message: 'The store is away.' };
  expect(errorFromAnswer(503, answer)).toMatchObject({
    kind: 'server',
    message: 'Photos cannot be reached right now. Try again in a few minutes.',
    code: 'FileStoreUnavailable',
    requestId: 'R-3',
  });
});

it.each([
  ['1', 'Too many. Try again in 1 second.'],
  ['35', 'Too many. Try again in 35 seconds.'],
  ['150', 'Too many. Try again in 3 minutes.'],
  ['80000', 'Too many. Try again in 23 hours.'],
  [null, 'Too many.'],
  ['Mon, 04 Jan 2027 10:00:00 GMT', 'Too many.'],
])('says with Retry-After %s: %s', (retryAfter, message) => {
  expect(errorFromAnswer(429, { message: 'Too many.' }, retryAfter).message).toBe(message);
});

it('has a better text for some codes', () => {
  const answer = { error: 'ReportAlreadyClosed', message: 'The report is closed.' };
  expect(errorFromAnswer(409, answer)).toMatchObject({
    kind: 'conflict',
    message: 'Another moderator was faster and has closed this report.',
  });
});

it('reads an answer that a proxy wrote', () => {
  expect(errorFromAnswer(502, '<html>').message).toContain('cannot be reached');
});

it('makes everything else an AppError', () => {
  const cause = new TypeError('x is undefined');
  expect(toAppError(cause)).toMatchObject({ kind: 'unexpected', cause });
  const error = new AppError('conflict');
  expect(toAppError(error)).toBe(error);
});
