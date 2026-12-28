import { Button, Skeleton, Stack } from '@mantine/core';
import { useQuery } from '@tanstack/react-query';
import { Link, useParams } from 'react-router';
import { membersGetOptions } from '../../api/generated/@tanstack/react-query.gen';
import { FollowButton } from '../../shared/member/follow-button';
import { MemberAvatar } from '../../shared/member/member-avatar';
import { Page } from '../../shared/page';
import { paths } from '../../shared/paths';
import { ReportButton } from '../../shared/report-dialog';
import { useUser } from '../../shared/session/user-context';
import { QueryView } from '../../shared/states/query-view';
import { shownData } from '../../shared/states/shown-data';
import classes from './member-page.module.css';
import { MemberTabs } from './member-tabs';

export function Component() {
  const { id } = useParams() as { id: string };
  const isOwn = useUser().id === id;
  const query = useQuery(membersGetOptions({ path: { id } }));
  const member = shownData(query);
  return (
    <Page
      title={member?.displayName ?? 'Member'}
      picture={
        member && <MemberAvatar name={member.displayName} photoId={member.mainPhotoId} size={72} />
      }
      actions={
        member &&
        (isOwn ? (
          <Button component={Link} to={paths.account} variant="default">
            Edit profile
          </Button>
        ) : (
          <div className={classes.actions}>
            <FollowButton member={member} isFollowing={member.isFollowing} />
            <ReportButton kind="Member" targetId={id} name={member.displayName} />
          </div>
        ))
      }
    >
      <QueryView query={query} loading={<Loading />}>
        {(loaded) => <MemberTabs member={loaded} isOwn={isOwn} />}
      </QueryView>
    </Page>
  );
}

function Loading() {
  return (
    <Stack>
      <Skeleton height={44} />
      <Skeleton height={120} />
    </Stack>
  );
}
