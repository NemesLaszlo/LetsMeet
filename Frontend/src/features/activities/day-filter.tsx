import { Button, Popover } from '@mantine/core';
import { DatePicker } from '@mantine/dates';
import { IconCalendar } from '@tabler/icons-react';
import { useState } from 'react';
import { readerZone, shortDay, startOfDay } from '../../shared/activity/time';
import { useIsWide } from '../../shared/use-is-wide';
import classes from './day-filter.module.css';

interface Props {
  /** As `2027-01-14`. Null: from now on. */
  day: string | null;
  onChange: (day: string | null) => void;
}

/** From which day on the list begins: a calendar next to the list, or a button that opens it where there is no room. */
export function DayFilter({ day, onChange }: Props) {
  const isWide = useIsWide();
  const [opened, setOpened] = useState(false);

  function pick(next: string | null): void {
    onChange(next);
    setOpened(false);
  }

  const calendar = (
    <div className={classes.calendar}>
      <DatePicker
        size="md"
        classNames={{
          day: classes.cell,
          calendarHeaderControl: classes.cell,
          calendarHeaderLevel: classes.cell,
          monthsListControl: classes.cell,
          yearsListControl: classes.cell,
        }}
        value={day}
        defaultDate={day ?? undefined}
        onChange={pick}
      />
      {day && (
        <Button variant="subtle" fullWidth onClick={() => pick(null)}>
          Show from now on
        </Button>
      )}
    </div>
  );
  if (isWide) {
    return (
      <section aria-label="First day" className={classes.rail}>
        {calendar}
      </section>
    );
  }
  const zone = readerZone();
  return (
    <Popover opened={opened} onChange={setOpened} position="bottom-end" trapFocus returnFocus>
      <Popover.Target>
        <Button
          variant="default"
          leftSection={<IconCalendar size={18} aria-hidden />}
          onClick={() => setOpened(!opened)}
        >
          {day ? `From ${shortDay(startOfDay(day, zone).toISOString(), zone)}` : 'Pick a day'}
        </Button>
      </Popover.Target>
      <Popover.Dropdown aria-label="First day">{calendar}</Popover.Dropdown>
    </Popover>
  );
}
