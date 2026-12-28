import type {
  CommentChangesDto,
  CommentDto,
  CommentListDto,
  CommentRemovedDto,
} from '../../api/generated';

/*
 * New and removed comments of an activity share one count. A page learns about them in three ways, which overtake each other: the first
 * list, messages, and the answer to "what has changed since this number". These functions put them together, so that every comment is there
 * once, in its order, and a removed one never comes back.
 */

export interface Comments {
  /** Oldest first. */
  items: CommentDto[];
  /** Everything up to this number is known. The next question asks for what came after it. */
  last: number;
  hasOlder: boolean;
  removedIds: string[];
}

export function fromFirstPart({ items, lastSequence, hasMore }: CommentListDto): Comments {
  return { items: items.toReversed(), last: lastSequence, hasOlder: hasMore, removedIds: [] };
}

/** The number of this part is left out, because it says nothing about newer comments. */
export function withOlder(known: Comments, { items, hasMore }: CommentListDto): Comments {
  return { ...known, items: merge(known, items), hasOlder: hasMore };
}

export function withChanges(
  known: Comments,
  { added, removedIds, lastSequence }: CommentChangesDto,
): Comments {
  const removed = { ...known, removedIds: [...known.removedIds, ...removedIds] };
  return { ...removed, items: merge(removed, added), last: Math.max(known.last, lastSequence) };
}

/** One comment, from a message or as the answer to writing it. */
export function withComment(known: Comments, comment: CommentDto): Comments {
  // Everything up to `last` is known. One that is not in the list was removed before its message arrived.
  if (comment.sequence <= known.last) return known;
  return { ...known, items: merge(known, [comment]), last: next(known, comment.sequence) };
}

/** Without a number, right after somebody has removed it here: the message about it comes as well. */
export function withoutComment(
  known: Comments,
  { commentId, sequence }: Pick<CommentRemovedDto, 'commentId'> & { sequence?: number },
): Comments {
  const removed = { ...known, removedIds: [...known.removedIds, commentId] };
  return { ...removed, items: merge(removed, []), last: next(known, sequence) };
}

/** Whether something between is missing, so that the page has to ask for the changes. */
export function hasGap({ last }: Comments, sequence: number): boolean {
  return sequence > last + 1;
}

function next({ last }: Comments, sequence?: number): number {
  return sequence === last + 1 ? sequence : last;
}

function merge({ items, removedIds }: Comments, more: CommentDto[]): CommentDto[] {
  const byId = new Map([...items, ...more].map((comment) => [comment.id, comment]));
  for (const id of removedIds) byId.delete(id);
  return (
    [...byId.values()]
      // The answer to a comment that is sent again and was removed meanwhile.
      .filter(({ body }) => body !== '')
      .sort((one, other) => one.sequence - other.sequence)
  );
}
