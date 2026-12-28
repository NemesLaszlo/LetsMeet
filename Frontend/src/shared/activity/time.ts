/*
 * The start of an activity is a moment, and everybody reads it on their own clock. So a day and an hour always belong to a time zone here:
 * the one of the reader or the one of the place. Nothing reads them from a `Date`, which knows only the zone of the browser.
 */
const locale = 'en-US';

export function readerZone(): string {
  return Intl.DateTimeFormat().resolvedOptions().timeZone;
}

function format(at: string, timeZone: string, options: Intl.DateTimeFormatOptions): string {
  return new Intl.DateTimeFormat(locale, { ...options, timeZone }).format(new Date(at));
}

/** "6:00 PM" */
export function clock(at: string, zone: string): string {
  return format(at, zone, { hour: 'numeric', minute: '2-digit' });
}

/** "Thu, Jan 14", with the year when it is not the present one. */
export function shortDay(at: string, zone: string): string {
  const year = (moment: string) => format(moment, zone, { year: 'numeric' });
  const isThisYear = year(at) === year(new Date().toISOString());
  return format(at, zone, {
    weekday: 'short',
    month: 'short',
    day: 'numeric',
    year: isThisYear ? undefined : 'numeric',
  });
}

/** "10:05 AM" for today, and with its day for every other one: "Thu, Jan 14, 10:05 AM". */
export function dayAndClock(at: string, zone: string): string {
  const isToday = nearDay(dayOf(at, zone), zone) === 'Today';
  return isToday ? clock(at, zone) : `${shortDay(at, zone)}, ${clock(at, zone)}`;
}

/** "Thursday, January 14, 2027" */
export function longDay(at: string, zone: string): string {
  return format(at, zone, { dateStyle: 'full' });
}

/** The day as `2027-01-14`. Two moments on the same day of this zone have the same text. */
export function dayOf(at: string, zone: string): string {
  // Sweden writes its dates like this.
  return new Intl.DateTimeFormat('sv-SE', { dateStyle: 'short', timeZone: zone }).format(
    new Date(at),
  );
}

/** `America/Argentina/Buenos_Aires` is "Buenos Aires time". */
export function zoneName(zone: string): string {
  return zone === 'UTC' ? zone : `${zone.split('/').at(-1)!.replaceAll('_', ' ')} time`;
}

/** An old browser may not know a zone that the server has. */
export function isKnownZone(zone: string): boolean {
  try {
    new Intl.DateTimeFormat(locale, { timeZone: zone });
    return true;
  } catch {
    return false;
  }
}

/** Whether the clocks of both zones show the same at this moment. Budapest and Berlin always do. */
export function isSameClock(at: string, one: string, other: string): boolean {
  return dayOf(at, one) === dayOf(at, other) && clock(at, one) === clock(at, other);
}

const dayLength = 86_400_000;

/** What the clocks of a zone show at a moment, read as if it were UTC. */
function wallClock(at: number, zone: string): number {
  const text = new Intl.DateTimeFormat('sv-SE', {
    dateStyle: 'short',
    timeStyle: 'medium',
    timeZone: zone,
  }).format(at);
  return Date.parse(`${text.replace(' ', 'T')}Z`);
}

/**
 * The moments at which the clocks of a zone show this time, written as `2027-01-14T18:00`. Usually it is one. In the hour that is left out
 * when the clocks go forward it is none, and in the hour that comes twice when they go back it is two, the first one first.
 */
export function momentsOf(local: string, zone: string): Date[] {
  const wanted = Date.parse(`${local}Z`);
  // How far the clocks are from UTC, before and after a change of that night.
  const offsets = [wanted - dayLength, wanted + dayLength].map((at) => wallClock(at, zone) - at);
  return [...new Set(offsets)]
    .map((offset) => wanted - offset)
    .filter((at) => wallClock(at, zone) === wanted)
    .sort((one, other) => one - other)
    .map((at) => new Date(at));
}

/** The first moment of a day. There are places where the clocks go forward at midnight, so a day can begin at one o'clock. */
export function startOfDay(day: string, zone: string): Date {
  return momentsOf(`${day}T00:00`, zone)[0] ?? momentsOf(`${day}T01:00`, zone)[0]!;
}

/** "Today", "Tomorrow" or null, for a day that is written as `2027-01-14`. */
export function nearDay(day: string, zone: string): 'Today' | 'Tomorrow' | null {
  const today = dayOf(new Date().toISOString(), zone);
  if (day === today) return 'Today';
  const tomorrow = new Date(Date.parse(today) + dayLength).toISOString().slice(0, 10);
  return day === tomorrow ? 'Tomorrow' : null;
}

/**
 * The start on the clock of the place, when it is not the one of the reader: "9:00 AM New York time", with the day when that is another one
 * too. Null: there is nothing to add.
 */
export function timeAtPlace(at: string, zone: string, reader: string): string | null {
  if (!isKnownZone(zone) || isSameClock(at, zone, reader)) return null;
  const time = `${clock(at, zone)} ${zoneName(zone)}`;
  return dayOf(at, zone) === dayOf(at, reader) ? time : `${shortDay(at, zone)}, ${time}`;
}
