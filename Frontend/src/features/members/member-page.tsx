import { Button, Skeleton, Stack, Tabs, Text } from '@mantine/core';
import { IconMessage2, IconUsers } from '@tabler/icons-react';
import { useQuery } from '@tanstack/react-query';
import { type ReactNode, useEffect, useRef } from 'react';
import { Link, Outlet, useParams, useSearchParams } from 'react-router';
import type { MemberDto } from '../../api/generated';
import {
  followsListFollowersInfiniteOptions,
  followsListFollowingInfiniteOptions,
  membersGetOptions,
} from '../../api/generated/@tanstack/react-query.gen';
import { byOffset, useParts } from '../../shared/list/parts';
import { FollowButton } from '../../shared/member/follow-button';
import { MemberAvatar } from '../../shared/member/member-avatar';
import { MemberList } from '../../shared/member/member-list';
import { Page } from '../../shared/page';
import { paths } from '../../shared/paths';
import { ReportButton } from '../../shared/report-dialog';
import { useUser } from '../../shared/session/user-context';
import { QueryView } from '../../shared/states/query-view';
import { shownData } from '../../shared/states/shown-data';
import { StatePanel } from '../../shared/states/state-panel';
import { MemberActivities } from './member-activities';
import classes from './member-page.module.css';

const tabs = ['about', 'photos', 'activities', 'followers', 'following'] as const;
type Tab = (typeof tabs)[number];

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
        {(loaded) => <Content member={loaded} isOwn={isOwn} />}
      </QueryView>
    </Page>
  );
}

function Content({ member, isOwn }: { member: MemberDto; isOwn: boolean }) {
  const [search, setSearch] = useSearchParams();
  const tab = tabs.find((name) => name === search.get('tab')) ?? 'about';
  const names: Record<Tab, string> = {
    about: 'About',
    photos: withCount('Photos', member.photos.length),
    activities: 'Activities',
    followers: withCount('Followers', member.followerCount),
    following: withCount('Following', member.followingCount),
  };
  const contents: Record<Tab, () => ReactNode> = {
    about: () => <About member={member} isOwn={isOwn} />,
    // The photos are a feature of their own, see `routes.tsx`.
    photos: () => <Outlet context={member} />,
    activities: () => <MemberActivities member={member} isOwn={isOwn} />,
    followers: () => <Followers member={member} isOwn={isOwn} />,
    following: () => <Following member={member} isOwn={isOwn} />,
  };
  const list = useRef<HTMLDivElement>(null);
  useEffect(() => {
    // On a phone the row of tabs is wider than the screen. The picked one comes into view.
    const picked = list.current?.querySelector<HTMLElement>('[aria-selected="true"]');
    if (list.current && picked) list.current.scrollLeft = picked.offsetLeft - 32;
  }, [tab]);

  return (
    <Tabs
      value={tab}
      onChange={(next) =>
        setSearch(next && next !== 'about' ? { tab: next } : {}, { preventScrollReset: true })
      }
    >
      <Tabs.List ref={list} className={classes.tabs} aria-label={member.displayName}>
        {tabs.map((name) => (
          <Tabs.Tab key={name} value={name} className={classes.tab}>
            {names[name]}
          </Tabs.Tab>
        ))}
      </Tabs.List>
      <Tabs.Panel value={tab} pt="lg">
        {contents[tab]()}
      </Tabs.Panel>
    </Tabs>
  );
}

const withCount = (name: string, count: number) => (count ? `${name} (${count})` : name);

interface TabProps {
  member: MemberDto;
  isOwn: boolean;
}

function About({ member: { displayName, bio }, isOwn }: TabProps) {
  if (bio) return <Text className={classes.bio}>{bio}</Text>;
  return (
    <StatePanel
      icon={IconMessage2}
      title={isOwn ? 'Say something about yourself' : 'Nothing here yet'}
      action={
        isOwn && (
          <Button component={Link} to={paths.account} variant="default">
            Edit profile
          </Button>
        )
      }
    >
      {isOwn
        ? 'A few words help others to know who they are going to meet.'
        : `${displayName} has not written anything.`}
    </StatePanel>
  );
}

function Followers({ member: { id, displayName }, isOwn }: TabProps) {
  const query = useParts(followsListFollowersInfiniteOptions({ path: { id } }), byOffset);
  return (
    <MemberList
      label="Followers"
      query={query}
      empty={
        <StatePanel icon={IconUsers} title="No followers yet">
          {isOwn ? 'People who follow you' : `People who follow ${displayName}`} are listed here.
        </StatePanel>
      }
    />
  );
}

function Following({ member: { id, displayName }, isOwn }: TabProps) {
  const query = useParts(followsListFollowingInfiniteOptions({ path: { id } }), byOffset);
  return (
    <MemberList
      label="Following"
      query={query}
      empty={
        <StatePanel icon={IconUsers} title="Not following anybody yet">
          {isOwn ? 'People whom you follow' : `People whom ${displayName} follows`} are listed here.
        </StatePanel>
      }
    />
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
