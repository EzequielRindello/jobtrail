import type { Reminder } from './api';

// One key per reminder and date: a reminder notifies once, and again only if its date changes.
export function reminderKey(reminder: Reminder): string {
  return `${reminder.applicationId}:${reminder.followUpOn}`;
}

// The toolbar badge: nothing when no reminder is due, and "9+" when the number does not fit.
export function badgeText(dueCount: number): string {
  if (dueCount === 0) {
    return '';
  }
  return dueCount > 9 ? '9+' : String(dueCount);
}

// Which due reminders still need a notification, and the keys to remember for the next check.
// Only the keys of reminders that are still due are kept, so the list never grows forever.
export function pickNew(
  due: Reminder[],
  notifiedKeys: string[],
): { toNotify: Reminder[]; keys: string[] } {
  const notified = new Set(notifiedKeys);
  return {
    toNotify: due.filter((reminder) => !notified.has(reminderKey(reminder))),
    keys: due.map(reminderKey),
  };
}

// "Dec 3" for a yyyy-mm-dd day, built as a local date so it never shifts a day.
export function formatDay(day: string): string {
  const [year, month, date] = day.split('-').map(Number);
  return new Date(year, month - 1, date).toLocaleDateString(undefined, {
    month: 'short',
    day: 'numeric',
  });
}
