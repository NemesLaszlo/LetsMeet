import { describe, expect, it } from 'vitest';
import type { CommentDto } from '../../api/generated';
import {
  type Comments,
  fromFirstPart,
  hasGap,
  withChanges,
  withComment,
  withOlder,
  withoutComment,
} from './merge';

const comment = (sequence: number, body = `Number ${sequence}`) =>
  ({ id: `c${sequence}`, body, sequence }) as CommentDto;
const numbers = ({ items }: Comments) => items.map(({ sequence }) => sequence);

const part = (sequences: number[], lastSequence: number, hasMore = false) => ({
  items: sequences.map((sequence) => comment(sequence)),
  lastSequence,
  hasMore,
});
const changes = (added: number[], removed: number[], lastSequence: number) => ({
  added: added.map((sequence) => comment(sequence)),
  removedIds: removed.map((sequence) => `c${sequence}`),
  lastSequence,
  more: false,
});
/** 4 and 5 are there. 6 was the removal of an older one. */
const known = fromFirstPart(part([5, 4], 6, true));

it('puts the first part into the order of the numbers', () => {
  expect(numbers(known)).toEqual([4, 5]);
  expect(known).toMatchObject({ last: 6, hasOlder: true });
});

it('adds an older part, and does not take its number for its own', () => {
  const all = withOlder(known, part([3, 1], 9));
  expect(numbers(all)).toEqual([1, 3, 4, 5]);
  expect(all).toMatchObject({ last: 6, hasOlder: false });
});

describe('a message about a new comment', () => {
  it('is the next one, and comes once even when it is told twice', () => {
    const once = withComment(known, comment(7));
    expect(once.last).toBe(7);
    expect(numbers(withComment(once, comment(7)))).toEqual([4, 5, 7]);
  });

  it('shows after a gap too, but does not claim to know what is missing', () => {
    const ahead = withComment(known, comment(9));
    expect(numbers(ahead)).toEqual([4, 5, 9]);
    expect(ahead.last).toBe(6);
    expect(hasGap(known, 9)).toBe(true);
    expect(hasGap(known, 7)).toBe(false);
    const complete = withChanges(ahead, changes([7, 8, 9], [], 9));
    expect(numbers(complete)).toEqual([4, 5, 7, 8, 9]);
    expect(complete.last).toBe(9);
  });

  it('is too late when the comment was removed before the list was loaded', () => {
    expect(numbers(withComment(known, comment(3)))).toEqual([4, 5]);
  });

  it('shows nothing for one that was sent again and is removed', () => {
    expect(numbers(withComment(known, comment(7, '')))).toEqual([4, 5]);
  });
});

describe('a removed comment', () => {
  it('goes away with the next number', () => {
    const left = withoutComment(known, { commentId: 'c4', sequence: 7 });
    expect(numbers(left)).toEqual([5]);
    expect(left.last).toBe(7);
  });

  it('goes away at once for whoever removed it, and its message still counts', () => {
    const left = withoutComment(known, { commentId: 'c4' });
    expect(numbers(left)).toEqual([5]);
    expect(withoutComment(left, { commentId: 'c4', sequence: 7 }).last).toBe(7);
  });

  it('never comes back, whatever is still on its way', () => {
    // The message about the removal overtakes the one about the comment, and an answer from before both.
    const left = withoutComment(known, { commentId: 'c7', sequence: 8 });
    expect(numbers(withComment(left, comment(7)))).toEqual([4, 5]);
    expect(numbers(withChanges(left, changes([7], [], 7)))).toEqual([4, 5]);
    expect(numbers(withOlder(withoutComment(known, { commentId: 'c3' }), part([3, 2], 7)))).toEqual(
      [2, 4, 5],
    );
  });

  it('is told by the changes too', () => {
    expect(numbers(withChanges(known, changes([8], [5, 1], 9)))).toEqual([4, 8]);
  });
});

it('does not go back when an old answer comes late', () => {
  expect(withChanges(known, changes([], [], 4)).last).toBe(6);
});
