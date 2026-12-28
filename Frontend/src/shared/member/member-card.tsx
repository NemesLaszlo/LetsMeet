import type { ReactNode } from 'react';
import { Link } from 'react-router';
import type { MemberCardDto } from '../../api/generated';
import { Badge } from '../badge';
import { paths } from '../paths';
import { MemberAvatar } from './member-avatar';
import classes from './member-card.module.css';

interface Props {
  member: MemberCardDto;
  /** A short word next to the name, such as "Host". */
  note?: string;
  /** At the end of the row, usually a `FollowButton`. */
  action?: ReactNode;
}

/** A member in a list: photo and name, which lead to the page of the member. */
export function MemberCard({ member, note, action }: Props) {
  return (
    <div className={classes.card}>
      <div className={classes.who}>
        <Link to={paths.member(member.id)} className={classes.link}>
          <MemberAvatar name={member.displayName} photoId={member.mainPhotoId} />
          <span className={classes.name}>{member.displayName}</span>
        </Link>
        {note && <Badge>{note}</Badge>}
      </div>
      {action && <div className={classes.action}>{action}</div>}
    </div>
  );
}
