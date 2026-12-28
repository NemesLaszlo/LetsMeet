import { ActionIcon, Menu, Text } from '@mantine/core';
import { IconDots, IconFlag, IconTrash } from '@tabler/icons-react';
import { useState } from 'react';
import { Link } from 'react-router';
import { type CommentDto, commentsDelete } from '../../api/generated';
import { dayAndClock, readerZone } from '../../shared/activity/time';
import { Badge } from '../../shared/badge';
import { confirm } from '../../shared/confirm';
import { MemberAvatar } from '../../shared/member/member-avatar';
import { paths } from '../../shared/paths';
import { ReportDialog } from '../../shared/report-dialog';
import { hasPermission } from '../../shared/session/session';
import { useUser } from '../../shared/session/user-context';
import { toasts } from '../../shared/toasts';
import { useAction } from '../../shared/use-action';
import classes from './comments.module.css';

interface Props {
  comment: CommentDto;
  /** The host can remove every comment of the activity. */
  hostId: string;
  onRemoved: (id: string) => void;
}

/** One comment, with what the reader can do about it. The text is shown as it was typed, never as HTML and without links. */
export function Comment({ comment, hostId, onRemoved }: Props) {
  const { id, activityId, author, body, createdAt } = comment;
  const user = useUser();
  const [isReporting, setIsReporting] = useState(false);
  const isOwn = author.id === user.id;
  const canRemove = isOwn || hostId === user.id || hasPermission(user, 'Moderator');

  const removal = useAction(async () => {
    const sure = await confirm({
      title: 'Remove this comment?',
      text: 'It disappears for everybody. This cannot be undone.',
      confirm: 'Remove comment',
      danger: true,
    });
    if (!sure) return;
    await commentsDelete({ path: { id: activityId, commentId: id } });
    onRemoved(id);
    toasts.done('The comment is removed.');
  });

  return (
    <article className={classes.comment}>
      <MemberAvatar name={author.displayName} photoId={author.mainPhotoId} size={36} />
      <div className={classes.texts}>
        <div className={classes.head}>
          <Link to={paths.member(author.id)} className={classes.author}>
            {author.displayName}
          </Link>
          {author.id === hostId && <Badge>Host</Badge>}
          <Text component="time" dateTime={createdAt} size="sm" c="dimmed">
            {dayAndClock(createdAt, readerZone())}
          </Text>
        </div>
        <Text className={classes.body}>{body}</Text>
      </div>
      <Menu position="bottom-end">
        <Menu.Target>
          <ActionIcon aria-label={`More about the comment of ${author.displayName}`}>
            <IconDots aria-hidden />
          </ActionIcon>
        </Menu.Target>
        <Menu.Dropdown>
          {!isOwn && (
            <Menu.Item
              leftSection={<IconFlag size={20} aria-hidden />}
              onClick={() => setIsReporting(true)}
            >
              Report
            </Menu.Item>
          )}
          {canRemove && (
            <Menu.Item
              leftSection={<IconTrash size={20} aria-hidden />}
              onClick={() => void removal.run()}
            >
              Remove
            </Menu.Item>
          )}
        </Menu.Dropdown>
      </Menu>
      <ReportDialog
        kind="Comment"
        targetId={id}
        name="this comment"
        opened={isReporting}
        onClose={() => setIsReporting(false)}
      />
    </article>
  );
}
