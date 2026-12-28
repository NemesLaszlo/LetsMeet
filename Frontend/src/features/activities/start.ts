import {
  clock,
  dayOf,
  isKnownZone,
  isSameClock,
  longDay,
  momentsOf,
  readerZone,
  zoneName,
} from '../../shared/activity/time';

/** The date field works with `2027-01-14 18:00:00` and the server with `2027-01-14T18:00`. Neither knows a time zone. */
export function fromPicker(value: string): string {
  return value.slice(0, 16).replace(' ', 'T');
}

export function toPicker(local: string): string {
  return `${local.replace('T', ' ')}:00`;
}

/** The first day that can be picked. */
export function today(zone: string | null): string {
  return dayOf(new Date().toISOString(), zone && isKnownZone(zone) ? zone : readerZone());
}

/**
 * The name that a zone has in the list of the server, or null when it is not there. A browser may still use the old name of a zone, such as
 * `Asia/Calcutta`, and says the same one for the new name.
 */
export function findZone(zone: string, list: string[]): string | null {
  if (list.includes(zone)) return zone;
  const nameHere = (name: string) =>
    new Intl.DateTimeFormat('en-US', { timeZone: name }).resolvedOptions().timeZone;
  return list.find((name) => isKnownZone(name) && nameHere(name) === zone) ?? null;
}

/** What is wrong with a start. The server checks it again, and alone when this browser does not know the zone. */
export function mistakeInStart(value: string | null, zone: string | null): string | null {
  if (!value) return 'Choose when it starts.';
  if (!zone || !isKnownZone(zone)) return null;
  const [moment] = momentsOf(fromPicker(value), zone);
  if (!moment) {
    return 'This time does not exist on that day, because the clocks go forward. Choose another one.';
  }
  return +moment <= Date.now() ? 'Choose a start in the future.' : null;
}

/** What the reader should know about a start: that its time comes twice, and what their own clock shows then. Null: nothing. */
export function describeStart(
  value: string | null,
  zone: string | null,
  reader: string,
): string | null {
  if (!value || !zone || !isKnownZone(zone)) return null;
  const moments = momentsOf(fromPicker(value), zone);
  const start = moments[0]?.toISOString();
  if (!start) return null;
  const notes = [
    moments.length > 1 &&
      'The clocks go back that night, so this time comes twice. The first one counts.',
    !isSameClock(start, zone, reader) &&
      `For you that is ${longDay(start, reader)}, ${clock(start, reader)} (${zoneName(reader)}).`,
  ].filter(Boolean);
  return notes.length ? notes.join(' ') : null;
}
