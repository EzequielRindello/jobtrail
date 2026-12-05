import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { syncReminders } from './reminderSync';

const fetchMock = vi.fn();
vi.stubGlobal('fetch', fetchMock);

// A minimal in-memory chrome: storage, badge and notifications.
let store: Record<string, unknown>;
const setBadgeText = vi.fn();
const createNotification = vi.fn();

vi.stubGlobal('chrome', {
  storage: {
    local: {
      get: async (key: string) => (key in store ? { [key]: store[key] } : {}),
      set: async (items: Record<string, unknown>) => {
        Object.assign(store, items);
      },
      remove: async (key: string) => {
        delete store[key];
      },
    },
  },
  action: {
    setBadgeText,
    setBadgeBackgroundColor: vi.fn(),
  },
  notifications: { create: createNotification },
  runtime: { getURL: (path: string) => `chrome-extension://id/${path}` },
});

function signIn() {
  store.session = {
    token: 'token',
    expiresAt: new Date(Date.now() + 60_000).toISOString(),
    user: { id: '1', email: 'me@example.com', displayName: 'Me' },
  };
}

function remindersResponse(...items: { id: string; isDue: boolean }[]): Response {
  const body = items.map((item) => ({
    applicationId: item.id,
    title: 'Software Engineer',
    company: `Company ${item.id}`,
    stage: 'applied',
    followUpOn: '2026-12-03',
    isDue: item.isDue,
  }));
  return new Response(JSON.stringify(body), { status: 200 });
}

beforeEach(() => {
  store = {};
});

afterEach(() => {
  fetchMock.mockReset();
  setBadgeText.mockReset();
  createNotification.mockReset();
});

describe('syncReminders', () => {
  it('clears the badge and asks nothing when signed out', async () => {
    const result = await syncReminders();

    expect(result).toBeNull();
    expect(fetchMock).not.toHaveBeenCalled();
    expect(setBadgeText).toHaveBeenCalledWith({ text: '' });
  });

  it('counts only the due reminders on the badge and notifies each one once', async () => {
    signIn();
    fetchMock.mockImplementation(async () =>
      remindersResponse({ id: 'a', isDue: true }, { id: 'b', isDue: false }),
    );

    await syncReminders();
    await syncReminders();

    expect(setBadgeText).toHaveBeenLastCalledWith({ text: '1' });
    expect(createNotification).toHaveBeenCalledTimes(1);
    expect(createNotification.mock.calls[0][0]).toBe('a');
    expect(createNotification.mock.calls[0][1].title).toBe('Follow up with Company a');
  });

  it('clears the badge when the token no longer works', async () => {
    signIn();
    fetchMock.mockResolvedValue(
      new Response(JSON.stringify({ title: 'Unauthorized' }), { status: 401 }),
    );

    const result = await syncReminders();

    expect(result).toBeNull();
    expect(setBadgeText).toHaveBeenCalledWith({ text: '' });
  });

  it('keeps the last badge when the API cannot be reached', async () => {
    signIn();
    fetchMock.mockRejectedValue(new TypeError('Failed to fetch'));

    const result = await syncReminders();

    expect(result).toBeNull();
    expect(setBadgeText).not.toHaveBeenCalled();
  });
});
