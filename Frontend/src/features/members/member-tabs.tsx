import { Tabs } from '@mantine/core';
import { type ReactNode, useEffect, useRef } from 'react';
import { Outlet, useSearchParams } from 'react-router';
import type { MemberDto } from '../../api/generated';
import { About } from './about';
import { Followers } from './followers';
import { Following } from './following';
import { MemberActivities } from './member-activities';
import classes from './member-page.module.css';

const tabs = ['about', 'photos', 'activities', 'followers', 'following'] as const;
type Tab = (typeof tabs)[number];

interface Props {
  member: MemberDto;
  isOwn: boolean;
}

/** The parts of the page of a member. Which one is shown is in the address. */
export function MemberTabs({ member, isOwn }: Props) {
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
