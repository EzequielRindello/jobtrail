import { describe, expect, it } from 'vitest';
import type { Reminder } from './api';
import { badgeText, formatDay, pickNew, reminderKey } from './reminders';

function reminder(id: string, followUpOn = '2026-12-03'): Reminder {
  return {
    applicationId: id,
    title: 'Software Engineer',
    company: `Company ${id}`,
    stage: 'applied',
    followUpOn,
    isDue: true,
  };
}

describe('badgeText', () => {
  it('is empty when nothing is due', () => {
    expect(badgeText(0)).toBe('');
  });

  it('shows the count, and 9+ when it does not fit', () => {
    expect(badgeText(3)).toBe('3');
    expect(badgeText(9)).toBe('9');
    expect(badgeText(12)).toBe('9+');
  });
});

describe('pickNew', () => {
  it('notifies every due reminder the first time', () => {
    const result = pickNew([reminder('a'), reminder('b')], []);

    expect(result.toNotify.map((r) => r.applicationId)).toEqual(['a', 'b']);
    expect(result.keys).toEqual([reminderKey(reminder('a')), reminderKey(reminder('b'))]);
  });

  it('does not notify the same reminder twice', () => {
    const first = pickNew([reminder('a')], []);

    const second = pickNew([reminder('a'), reminder('b')], first.keys);

    expect(second.toNotify.map((r) => r.applicationId)).toEqual(['b']);
  });

  it('notifies again when the follow-up date changes', () => {
    const first = pickNew([reminder('a', '2026-12-03')], []);

    const second = pickNew([reminder('a', '2026-12-10')], first.keys);

    expect(second.toNotify).toHaveLength(1);
  });

  it('forgets reminders that are no longer due', () => {
    const first = pickNew([reminder('a'), reminder('b')], []);

    const second = pickNew([reminder('b')], first.keys);

    expect(second.toNotify).toHaveLength(0);
    expect(second.keys).toEqual([reminderKey(reminder('b'))]);
  });
});

describe('formatDay', () => {
  it('keeps the same calendar day whatever the time zone', () => {
    expect(formatDay('2026-12-03')).toBe(
      new Date(2026, 11, 3).toLocaleDateString(undefined, { month: 'short', day: 'numeric' }),
    );
  });
});
