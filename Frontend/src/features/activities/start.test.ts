import { describe, expect, it, vi } from 'vitest';
import { describeStart, findZone, fromPicker, mistakeInStart, today, toPicker } from './start';

const budapest = 'Europe/Budapest';

it('goes from the date field to the server and back', () => {
  expect(fromPicker('2027-01-14 18:30:00')).toBe('2027-01-14T18:30');
  expect(toPicker('2027-01-14T18:30')).toBe('2027-01-14 18:30:00');
});

describe('findZone', () => {
  it('takes only names of the list', () => {
    expect(findZone(budapest, ['Asia/Tokyo', budapest])).toBe(budapest);
    expect(findZone('America/Coyhaique', ['America/Santiago', budapest])).toBeNull();
    expect(findZone(budapest, ['Europe/Atlantis'])).toBeNull();
  });

  it('finds the new name of a zone for which the browser has an old one', () => {
    const { timeZone } = new Intl.DateTimeFormat('en-US', {
      timeZone: 'Asia/Kolkata',
    }).resolvedOptions();
    expect(findZone(timeZone, [budapest, 'Asia/Kolkata'])).toBe('Asia/Kolkata');
  });
});

it('begins with the day that it is at the place', () => {
  vi.useFakeTimers({ now: new Date('2027-01-14T20:00:00Z') });
  expect(today('Asia/Tokyo')).toBe('2027-01-15');
  expect(today('Europe/Atlantis')).toBe('2027-01-14');
  expect(today(null)).toBe('2027-01-14');
  vi.useRealTimers();
});

describe('mistakeInStart', () => {
  it.each([
    [null, budapest, /Choose when/],
    ['2020-01-14 18:00:00', budapest, /in the future/],
    ['2031-03-30 02:30:00', budapest, /does not exist/],
    ['2031-03-30 02:30:00', 'Asia/Tokyo', null],
    ['2031-01-14 18:00:00', budapest, null],
    ['2020-01-14 18:00:00', null, null],
    // The server has to say it.
    ['2020-01-14 18:00:00', 'Europe/Atlantis', null],
  ])('%s in %s', (value, zone, text) => {
    const mistake = mistakeInStart(value, zone);
    if (text) expect(mistake).toMatch(text);
    else expect(mistake).toBeNull();
  });
});

describe('describeStart', () => {
  const read = (value: string | null, zone: string | null, reader: string) =>
    describeStart(value, zone, reader)?.replace(/\s/g, ' ');

  it('says what the own clock shows', () => {
    expect(read('2031-01-14 18:00:00', budapest, 'Asia/Tokyo')).toBe(
      'For you that is Wednesday, January 15, 2031, 2:00 AM (Tokyo time).',
    );
  });

  it('says when a time comes twice', () => {
    expect(read('2031-10-26 02:30:00', budapest, budapest)).toBe(
      'The clocks go back that night, so this time comes twice. The first one counts.',
    );
  });

  it('is silent when there is nothing to say', () => {
    expect(read(null, budapest, budapest)).toBeUndefined();
    expect(read('2031-01-14 18:00:00', null, budapest)).toBeUndefined();
    expect(read('2031-01-14 18:00:00', budapest, 'Europe/Berlin')).toBeUndefined();
    expect(read('2031-03-30 02:30:00', budapest, 'Asia/Tokyo')).toBeUndefined();
  });
});
