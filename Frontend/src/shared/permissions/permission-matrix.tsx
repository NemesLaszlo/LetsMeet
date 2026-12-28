import { Checkbox, Fieldset, VisuallyHidden } from '@mantine/core';
import { useId, useState } from 'react';
import type { OfferedPermission } from '../../api/account';
import classes from './permission-matrix.module.css';
import { change, withIncluded } from './selection';
import { type PermissionText, permissionGroups, permissionText } from './texts';

interface Props {
  /** The list of the server, which says what each permission includes. */
  offered: OfferedPermission[];
  /** What the account holds. It does not matter whether the included ones are in it. */
  value: string[];
  /** Gets everything that is ticked, the included ones too. */
  onChange: (value: string[]) => void;
}

const groups = Object.entries(permissionGroups) as [PermissionText['group'], string][];

/** A row with a checkbox for each permission. Ticking one ticks what it includes, and unticking one unticks what includes it. */
export function PermissionMatrix({ offered, value, onChange }: Props) {
  const [news, setNews] = useState('');
  const ticked = withIncluded(offered, value);

  const press = (permission: string, give: boolean) => {
    const next = change(offered, value, permission, give);
    const others = offered
      .map(({ name }) => name)
      .filter((name) => name !== permission && ticked.includes(name) !== next.includes(name))
      .map((name) => permissionText(name).name);
    setNews(others.length > 0 ? `Also ${give ? 'ticked' : 'unticked'}: ${others.join(', ')}` : '');
    onChange(next);
  };

  return (
    <div className={classes.matrix}>
      {groups.map(([group, title]) => {
        const rows = offered.filter(({ name }) => permissionText(name).group === group);
        if (rows.length === 0) return null;
        return (
          <Fieldset
            key={group}
            variant="unstyled"
            legend={title}
            classNames={{ root: classes.group, legend: classes.title }}
          >
            <div className={classes.rows}>
              {rows.map(({ name }) => (
                <Row
                  key={name}
                  permission={name}
                  ticked={ticked.includes(name)}
                  onPress={(give) => press(name, give)}
                />
              ))}
            </div>
          </Fieldset>
        );
      })}
      {/* The other rows change without being pressed, which a screen reader would not notice. */}
      <VisuallyHidden role="status">{news}</VisuallyHidden>
    </div>
  );
}

interface RowProps {
  permission: string;
  ticked: boolean;
  onPress: (give: boolean) => void;
}

/** The sentence is in the label too, so that a finger can press the whole row. A screen reader still gets it as a description. */
function Row({ permission, ticked, onPress }: RowProps) {
  const id = useId();
  const { name, allows } = permissionText(permission);
  return (
    <Checkbox
      label={
        <>
          <span id={`${id}-name`} className={classes.name}>
            {name}
          </span>
          <span id={`${id}-allows`} className={classes.allows}>
            {allows}
          </span>
        </>
      }
      aria-labelledby={`${id}-name`}
      aria-describedby={`${id}-allows`}
      checked={ticked}
      disabled={permission === 'Public'}
      onChange={(event) => onPress(event.currentTarget.checked)}
      classNames={{ root: classes.row, labelWrapper: classes.texts, label: classes.label }}
    />
  );
}
