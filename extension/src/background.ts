// The extension's service worker: checks the follow-up reminders on a schedule, keeps the
// toolbar badge with the number of due ones, and shows a notification for each new due one.
// Chrome stops the worker when it is idle; the alarm wakes it up again.

import { WEB_URL } from './config';
import { syncReminders } from './reminderSync';

const ALARM_NAME = 'check-reminders';
const CHECK_EVERY_MINUTES = 30;

// Creating it again with the same name replaces the old one, so this is safe on every start.
function scheduleChecks(): void {
  void chrome.alarms.create(ALARM_NAME, { periodInMinutes: CHECK_EVERY_MINUTES });
}

// A failed check is only logged: the next alarm tries again.
function check(): void {
  syncReminders().catch((error) => console.error('JobTrail: reminder check failed', error));
}

chrome.runtime.onInstalled.addListener(() => {
  scheduleChecks();
  check();
});

chrome.runtime.onStartup.addListener(() => {
  scheduleChecks();
  check();
});

chrome.alarms.onAlarm.addListener((alarm) => {
  if (alarm.name === ALARM_NAME) {
    check();
  }
});

// The notification id is the application id (reminderSync.ts): open its page in the web app.
chrome.notifications.onClicked.addListener((notificationId) => {
  void chrome.tabs.create({ url: `${WEB_URL}/applications/${notificationId}` });
  void chrome.notifications.clear(notificationId);
});
