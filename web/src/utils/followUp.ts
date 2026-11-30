// Helpers to show a follow-up date (yyyy-mm-dd, a plain calendar day) relative to the user's today.

export type FollowUpTone = 'overdue' | 'today' | 'upcoming';

export interface FollowUpLabel {
  text: string;
  tone: FollowUpTone;
}

const DAY_MS = 24 * 60 * 60 * 1000;

// The device's calendar day as yyyy-mm-dd (the same day the API uses with the X-Time-Zone header).
export function localToday(now = new Date()): string {
  const month = String(now.getMonth() + 1).padStart(2, '0');
  const day = String(now.getDate()).padStart(2, '0');
  return `${now.getFullYear()}-${month}-${day}`;
}

// Whole days from one yyyy-mm-dd to another. UTC math, so a daylight saving change never
// turns a day into 23 or 25 hours.
function daysBetween(from: string, to: string): number {
  const [fromYear, fromMonth, fromDay] = from.split('-').map(Number);
  const [toYear, toMonth, toDay] = to.split('-').map(Number);
  return Math.round(
    (Date.UTC(toYear, toMonth - 1, toDay) - Date.UTC(fromYear, fromMonth - 1, fromDay)) / DAY_MS,
  );
}

// "Overdue by 2 days", "Today", "Tomorrow", "In 3 days".
export function describeFollowUp(day: string, today: string): FollowUpLabel {
  const days = daysBetween(today, day);

  if (days < 0) {
    const late = -days;
    return { text: `Overdue by ${late} ${late === 1 ? 'day' : 'days'}`, tone: 'overdue' };
  }
  if (days === 0) {
    return { text: 'Today', tone: 'today' };
  }
  return { text: days === 1 ? 'Tomorrow' : `In ${days} days`, tone: 'upcoming' };
}

// The day number and the short month name, for the date tile ("30" and "Nov").
export function splitDay(day: string): { date: string; month: string } {
  const [year, month, date] = day.split('-').map(Number);
  return {
    date: String(date),
    month: new Date(year, month - 1, date).toLocaleDateString(undefined, { month: 'short' }),
  };
}
