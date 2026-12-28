import type { RequestHandler } from 'msw';
import { http, HttpResponse } from 'msw/http';
import type {
  CommentDto,
  CommentsCreateData,
  CommentsCreateResponses,
  CommentsDeleteData,
  CommentsDeleteResponses,
  CommentsListChangesData,
  CommentsListChangesResponses,
  CommentsListData,
  CommentsListResponses,
} from '../../api/generated';
import { answer, refuse } from '../../mocks/answers';
import type { DemoComment } from '../../mocks/demo/comments';
import { cardOf, type World } from '../../mocks/world';

const mostInAMinute = 10;
const changesInOneAnswer = 200;

function dto(world: World, { authorId, removedSequence, ...comment }: DemoComment): CommentDto {
  return {
    ...comment,
    body: removedSequence === null ? comment.body : '',
    author: cardOf(world, authorId),
  };
}

const lastOf = (world: World, activityId: string) =>
  Math.max(
    0,
    ...world.comments
      .filter((one) => one.activityId === activityId)
      .map(({ sequence, removedSequence }) => removedSequence ?? sequence),
  );

interface Written extends Pick<DemoComment, 'activityId' | 'body'> {
  id?: string;
  /** The user name of who writes it. */
  by: string;
  /** The message about it never arrives. */
  isLost?: boolean;
}

/** Somebody writes a comment, and the open pages hear about it. */
export function write(world: World, { by, isLost, ...comment }: Written): DemoComment {
  const written: DemoComment = {
    id: crypto.randomUUID(),
    ...comment,
    authorId: world.members.find(({ userName }) => userName === by)!.id,
    sequence: lastOf(world, comment.activityId) + 1,
    removedSequence: null,
    createdAt: new Date().toISOString(),
  };
  world.comments.push(written);
  if (!isLost) world.hub.tell('CommentAdded', dto(world, written));
  return written;
}

/** Somebody removes a comment, and the open pages hear about it. */
export function remove(world: World, comment: DemoComment, { isLost = false } = {}): void {
  const { id: commentId, activityId } = comment;
  const sequence = lastOf(world, activityId) + 1;
  comment.removedSequence = sequence;
  if (!isLost) world.hub.tell('CommentRemoved', { activityId, commentId, sequence });
}

export function commentMocks(world: World): RequestHandler[] {
  const me = () => world.user!;
  const activity = (id: string) => world.activities.find((one) => one.id === id);
  const gone = () => refuse(404, 'ActivityNotFound', 'This activity is no longer available.');
  const those = (activityId: string) =>
    world.comments.filter((one) => one.activityId === activityId);

  return [
    http.post('*/hubs/comments/negotiate', () => {
      if (!world.user) return refuse(401, 'LoginRequired', 'Please sign in.');
      return HttpResponse.json({
        negotiateVersion: 1,
        connectionId: 'one',
        connectionToken: 'one',
        availableTransports: [{ transport: 'WebSockets', transferFormats: ['Text', 'Binary'] }],
      });
    }),
    answer<CommentsListData, CommentsListResponses>(
      'get',
      '/api/activities/{id}/comments',
      ({ path, query }) => {
        if (!activity(path.id)) return gone();
        const before = Number(query.get('before') ?? Infinity);
        const count = Number(query.get('count') ?? 50);
        const all = those(path.id)
          .filter(({ sequence, removedSequence }) => sequence < before && removedSequence === null)
          .sort((one, other) => other.sequence - one.sequence);
        return {
          items: all.slice(0, count).map((one) => dto(world, one)),
          lastSequence: lastOf(world, path.id),
          hasMore: all.length > count,
        };
      },
    ),
    answer<CommentsListChangesData, CommentsListChangesResponses>(
      'get',
      '/api/activities/{id}/comments/changes',
      ({ path, query }) => {
        if (!activity(path.id)) return gone();
        const after = Number(query.get('after'));
        const last = lastOf(world, path.id);
        const until = Math.min(last, after + changesInOneAnswer);
        const isNew = (sequence: number | null) =>
          sequence !== null && sequence > after && sequence <= until;
        return {
          added: those(path.id)
            .filter((one) => isNew(one.sequence) && one.removedSequence === null)
            .map((one) => dto(world, one)),
          removedIds: those(path.id)
            .filter((one) => isNew(one.removedSequence))
            .map(({ id }) => id),
          lastSequence: until,
          more: until < last,
        };
      },
    ),
    answer<CommentsCreateData, CommentsCreateResponses>(
      'post',
      '/api/activities/{id}/comments',
      async ({ path, body }) => {
        if (!activity(path.id)) return gone();
        const { id, body: text } = await body();
        const stored = world.comments.find((one) => one.id === id);
        if (stored) return HttpResponse.json(dto(world, stored));
        const minuteAgo = new Date(Date.now() - 60_000).toISOString();
        const recent = world.comments.filter(
          ({ authorId, createdAt }) => authorId === me().id && createdAt > minuteAgo,
        );
        if (recent.length >= mostInAMinute) {
          const refusal = refuse(429, 'TooManyComments', 'Too many comments in a minute.');
          refusal.headers.set('Retry-After', '35');
          return refusal;
        }
        const written = write(world, {
          id,
          activityId: path.id,
          by: me().userName,
          body: text.trim(),
        });
        return HttpResponse.json(dto(world, written), { status: 201 });
      },
    ),
    answer<CommentsDeleteData, CommentsDeleteResponses>(
      'delete',
      '/api/activities/{id}/comments/{commentId}',
      ({ path }) => {
        const host = activity(path.id)?.hostId;
        if (!host) return gone();
        const comment = those(path.id).find(({ id }) => id === path.commentId);
        if (!comment) return refuse(404, 'CommentNotFound', 'There is no such comment.');
        const isAllowed =
          [comment.authorId, host].includes(me().id) || me().permissions.includes('Moderator');
        if (!isAllowed) return refuse(403, 'Forbidden', 'You may not do this.');
        if (comment.removedSequence === null) remove(world, comment);
      },
    ),
  ];
}
