import { describe, expect, it } from 'vitest';
import {
  clock,
  dayOf,
  isKnownZone,
  isSameClock,
  longDay,
  shortDay,
  timeAtPlace,
  zoneName,
} from './time';

/** Between the time and AM or PM stands a narrow space. */
const plain = (text: string | null) => text?.replace(/\s/g, ' ');
const tokyo = 'Asia/Tokyo';
const budapest = 'Europe/Budapest';
const newYork = 'America/New_York';

describe('an evening in Budapest', () => {
  const start = '2031-01-14T17:00:00Z';

  it.each([
    [budapest, '6:00 PM', '2031-01-14', 'Tue, Jan 14, 2031'],
    [newYork, '12:00 PM', '2031-01-14', 'Tue, Jan 14, 2031'],
    [tokyo, '2:00 AM', '2031-01-15', 'Wed, Jan 15, 2031'],
  ])('in %s', (zone, time, day, name) => {
    expect(plain(clock(start, zone))).toBe(time);
    expect(dayOf(start, zone)).toBe(day);
    expect(shortDay(start, zone)).toBe(name);
  });

  it('has the time of the place next to it only where the clocks differ', () => {
    expect(timeAtPlace(start, budapest, budapest)).toBeNull();
    expect(timeAtPlace(start, budapest, 'Europe/Berlin')).toBeNull();
    expect(plain(timeAtPlace(start, budapest, newYork))).toBe('6:00 PM Budapest time');
    expect(plain(timeAtPlace(start, budapest, tokyo))).toBe(
      'Tue, Jan 14, 2031, 6:00 PM Budapest time',
    );
  });
});

it('follows the clocks when they change', () => {
  // The clocks go forward in New York on March 14 and in Budapest on March 28, 2027.
  expect(plain(clock('2027-03-13T17:00:00Z', newYork))).toBe('12:00 PM');
  expect(plain(clock('2027-03-14T17:00:00Z', newYork))).toBe('1:00 PM');
  expect(isSameClock('2027-01-10T12:00:00Z', 'Europe/London', 'UTC')).toBe(true);
  expect(isSameClock('2027-07-10T12:00:00Z', 'Europe/London', 'UTC')).toBe(false);
});

it('leaves the year away only in the present one', () => {
  const now = new Date().toISOString();
  expect(shortDay(now, budapest)).not.toMatch(/\d{4}/);
  expect(longDay('2027-01-14T17:00:00Z', budapest)).toBe('Thursday, January 14, 2027');
});

it.each([
  ['America/Argentina/Buenos_Aires', 'Buenos Aires time'],
  ['Europe/Budapest', 'Budapest time'],
  ['UTC', 'UTC'],
])('%s is called %s', (zone, name) => {
  expect(zoneName(zone)).toBe(name);
});

it('goes on without a zone that the browser does not know', () => {
  expect(isKnownZone('Europe/Atlantis')).toBe(false);
  expect(timeAtPlace('2027-01-14T17:00:00Z', 'Europe/Atlantis', budapest)).toBeNull();
});
