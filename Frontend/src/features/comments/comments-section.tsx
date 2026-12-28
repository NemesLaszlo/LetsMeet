import { Button, Skeleton, Stack, Text, Title, VisuallyHidden } from '@mantine/core';
import { useRef, useState } from 'react';
import { useOutletContext } from 'react-router';
import type { ActivityDto } from '../../api/generated';
import { useUser } from '../../shared/session/user-context';
import { QueryView } from '../../shared/states/query-view';
import { useFocusAfterRemoval } from '../../shared/use-focus-after-removal';
import { Comment } from './comment';
import { CommentForm } from './comment-form';
import classes from './comments.module.css';
import type { Comments } from './merge';
import { useComments } from './use-comments';

/** The comments of the activity whose page this is in. */
export function Component() {
  const activity = useOutletContext<ActivityDto>();
  // With another activity everything here begins again, also what somebody was typing.
  return <Section key={activity.id} activity={activity} />;
}

function Section({ activity }: { activity: ActivityDto }) {
  const { query, isReconnecting, add, remove, older } = useComments(activity.id);
  return (
    <Stack component="section" aria-labelledby="comments">
      <Title order={2} id="comments">
        Comments
      </Title>
      <CommentForm activityId={activity.id} onSent={add} />
      <Text role="status" size="sm" c="dimmed" className={classes.connection}>
        {isReconnecting && 'Reconnecting. New comments can come a little later.'}
      </Text>
      <QueryView query={query} loading={<Loading />}>
        {(comments) => (
          <List
            activity={activity}
            comments={comments}
            onRemoved={remove}
            older={() => void older.run()}
            isLoadingOlder={older.busy}
          />
        )}
      </QueryView>
    </Stack>
  );
}

interface ListProps {
  activity: ActivityDto;
  comments: Comments;
  onRemoved: (id: string) => void;
  older: () => void;
  isLoadingOlder: boolean;
}

function List({ activity, comments, onRemoved, older, isLoadingOlder }: ListProps) {
  const { items, last, hasOlder } = comments;
  const newestFirst = items.toReversed();
  const place = useRef<HTMLDivElement>(null);
  const removing = useFocusAfterRemoval(
    place,
    newestFirst.map(({ id }) => id),
  );
  const user = useUser();
  const [lastAtFirst] = useState(last);
  // A screen reader hears what others write from now on, and not every part that loads.
  const heard = newestFirst.find(
    ({ author, sequence }) => author.id !== user.id && sequence > lastAtFirst,
  );

  return (
    <div ref={place} tabIndex={-1} className={classes.place}>
      <VisuallyHidden aria-live="polite">
        {heard && `${heard.author.displayName} wrote: ${heard.body}`}
      </VisuallyHidden>
      {items.length === 0 && !hasOlder && (
        <Text c="dimmed">Nobody has written anything yet. Ask something, or say hello.</Text>
      )}
      <ul className={classes.list} aria-label="Comments">
        {newestFirst.map((comment) => (
          <li key={comment.id}>
            <Comment
              comment={comment}
              hostId={activity.host.id}
              onRemoved={(id) => {
                removing(id);
                onRemoved(id);
              }}
            />
          </li>
        ))}
      </ul>
      {hasOlder && (
        <Button
          variant="default"
          onClick={() => {
            // The button goes away after the last part.
            place.current?.focus({ preventScroll: true });
            older();
          }}
          aria-disabled={isLoadingOlder}
        >
          Earlier comments
        </Button>
      )}
    </div>
  );
}

function Loading() {
  return (
    <Stack>
      <Skeleton height={64} />
      <Skeleton height={64} />
      <Skeleton height={64} />
    </Stack>
  );
}
