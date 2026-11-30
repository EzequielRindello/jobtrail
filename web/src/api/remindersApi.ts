import { apiRequest } from './client';
import type { Reminder } from './applicationTypes';

// The user's pending follow-ups, soonest first.
export async function getReminders() {
  return apiRequest<Reminder[]>('/api/reminders', undefined, 'GET');
}

export async function markReminderDone(applicationId: string) {
  return apiRequest(`/api/reminders/${applicationId}/done`, undefined, 'PUT');
}
