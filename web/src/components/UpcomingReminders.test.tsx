import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';

import type { Reminder } from '../api/applicationTypes';
import { getReminders, markReminderDone } from '../api/remindersApi';
import ToastProvider from './toast/ToastProvider';
import UpcomingReminders from './UpcomingReminders';

// The component talks to the API through this module, so the tests replace it.
vi.mock('../api/remindersApi', () => ({ getReminders: vi.fn(), markReminderDone: vi.fn() }));

const mockGetReminders = vi.mocked(getReminders);
const mockMarkReminderDone = vi.mocked(markReminderDone);

function makeReminder(id: string, company: string, isDue: boolean): Reminder {
  return {
    applicationId: id,
    title: 'Software Engineer',
    company,
    stage: 'applied',
    followUpOn: '2026-12-03',
    isDue,
  };
}

function renderReminders(onDueCountChange = vi.fn()) {
  render(
    <MemoryRouter>
      <ToastProvider>
        <UpcomingReminders onDueCountChange={onDueCountChange} />
      </ToastProvider>
    </MemoryRouter>,
  );
}

describe('UpcomingReminders', () => {
  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it('lists the reminders, marks the due ones and links each one to its application', async () => {
    mockGetReminders.mockResolvedValue([
      makeReminder('a', 'Example Labs', true),
      makeReminder('b', 'Sample Studio', false),
    ]);
    const onDueCountChange = vi.fn();
    renderReminders(onDueCountChange);

    const link = await screen.findByRole('link', { name: 'Example Labs' });
    expect(link.getAttribute('href')).toBe('/applications/a');
    // One "Due" group and one "Upcoming" group, and the page is told one is due.
    expect(screen.getByRole('heading', { name: 'Due' })).toBeTruthy();
    expect(screen.getByRole('heading', { name: 'Upcoming' })).toBeTruthy();
    expect(onDueCountChange).toHaveBeenLastCalledWith(1);
  });

  it('removes a reminder once it is marked as done', async () => {
    mockGetReminders.mockResolvedValue([makeReminder('a', 'Example Labs', true)]);
    mockMarkReminderDone.mockResolvedValue(null);
    const onDueCountChange = vi.fn();
    renderReminders(onDueCountChange);

    fireEvent.click(
      await screen.findByRole('button', { name: 'Mark the follow-up with Example Labs as done' }),
    );

    expect(await screen.findByText('No follow-ups planned')).toBeTruthy();
    expect(mockMarkReminderDone).toHaveBeenCalledWith('a');
    expect(onDueCountChange).toHaveBeenLastCalledWith(0);
  });

  it('keeps the reminder and shows the error when marking it fails', async () => {
    mockGetReminders.mockResolvedValue([makeReminder('a', 'Example Labs', true)]);
    mockMarkReminderDone.mockRejectedValue(new Error('Application not found.'));
    renderReminders();

    fireEvent.click(
      await screen.findByRole('button', { name: 'Mark the follow-up with Example Labs as done' }),
    );

    expect(await screen.findByText('Application not found.')).toBeTruthy();
    expect(screen.getByRole('link', { name: 'Example Labs' })).toBeTruthy();
  });

  it('shows an empty state when nothing is planned', async () => {
    mockGetReminders.mockResolvedValue([]);
    renderReminders();

    expect(await screen.findByText('No follow-ups planned')).toBeTruthy();
  });
});
