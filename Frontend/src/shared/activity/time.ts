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

/**
 * The start on the clock of the place, when it is not the one of the reader: "9:00 AM New York time", with the day when that is another one
 * too. Null: there is nothing to add.
 */
export function timeAtPlace(at: string, zone: string, reader: string): string | null {
  if (!isKnownZone(zone) || isSameClock(at, zone, reader)) return null;
  const time = `${clock(at, zone)} ${zoneName(zone)}`;
  return dayOf(at, zone) === dayOf(at, reader) ? time : `${shortDay(at, zone)}, ${time}`;
}
