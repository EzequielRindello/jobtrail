import { describe, expect, it } from 'vitest';

import { describeFollowUp, localToday, splitDay } from './followUp';

describe('describeFollowUp', () => {
  it('counts overdue days, in singular and plural', () => {
    expect(describeFollowUp('2026-11-29', '2026-11-30')).toEqual({
      text: 'Overdue by 1 day',
      tone: 'overdue',
    });
    expect(describeFollowUp('2026-11-25', '2026-11-30').text).toBe('Overdue by 5 days');
  });

  it('says today and tomorrow', () => {
    expect(describeFollowUp('2026-11-30', '2026-11-30')).toEqual({ text: 'Today', tone: 'today' });
    expect(describeFollowUp('2026-12-01', '2026-11-30')).toEqual({
      text: 'Tomorrow',
      tone: 'upcoming',
    });
  });

  it('counts days ahead across a month and a year end', () => {
    expect(describeFollowUp('2026-12-03', '2026-11-30').text).toBe('In 3 days');
    expect(describeFollowUp('2027-01-02', '2026-12-30').text).toBe('In 3 days');
  });
});

describe('localToday', () => {
  it('uses the local calendar day, with two-digit month and day', () => {
    expect(localToday(new Date(2026, 0, 5, 23, 30))).toBe('2026-01-05');
  });
});

describe('splitDay', () => {
  it('returns the day number and the short month of that same local day', () => {
    expect(splitDay('2026-12-03')).toEqual({
      date: '3',
      month: new Date(2026, 11, 3).toLocaleDateString(undefined, { month: 'short' }),
    });
  });
});
