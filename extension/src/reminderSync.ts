import { ApiError, getReminders, type Reminder } from './api';
import { badgeText, pickNew } from './reminders';
import { getSession } from './session';

// Where the keys of the reminders already notified are kept between checks.
const NOTIFIED_KEY = 'notifiedReminders';

const BADGE_COLOR = '#67349e';

async function setBadge(dueCount: number): Promise<void> {
  await chrome.action.setBadgeBackgroundColor({ color: BADGE_COLOR });
  await chrome.action.setBadgeText({ text: badgeText(dueCount) });
}

// Asks the API for the reminders, sets the badge to the number of due ones and shows one
// notification per due reminder that was not notified before. Used by the service worker on a
// schedule and by the popup after signing in or marking one as done.
// Returns the pending reminders, or null when they could not be read (no session, API down).
export async function syncReminders(): Promise<Reminder[] | null> {
  const session = await getSession();
  if (!session) {
    await setBadge(0);
    return null;
  }

  let reminders: Reminder[];
  try {
    reminders = await getReminders(session.token);
  } catch (error) {
    // A token that no longer works means nothing is known: no badge. If the API is just down,
    // the last badge stays until the next check.
    if (error instanceof ApiError && error.status === 401) {
      await setBadge(0);
    }
    return null;
  }

  const due = reminders.filter((reminder) => reminder.isDue);
  await setBadge(due.length);

  const stored = await chrome.storage.local.get(NOTIFIED_KEY);
  const { toNotify, keys } = pickNew(due, (stored[NOTIFIED_KEY] as string[] | undefined) ?? []);
  // Saved before notifying, so a check that runs at the same time (popup and alarm) finds them
  // already taken and does not notify them again.
  await chrome.storage.local.set({ [NOTIFIED_KEY]: keys });
  for (const reminder of toNotify) {
    // The id is the application, so a click can open its page (see background.ts).
    await chrome.notifications.create(reminder.applicationId, {
      type: 'basic',
      iconUrl: chrome.runtime.getURL('icons/icon-128.png'),
      title: `Follow up with ${reminder.company}`,
      message: reminder.title,
    });
  }

  return reminders;
}
