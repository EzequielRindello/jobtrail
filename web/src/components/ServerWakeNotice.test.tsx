import { act, cleanup, render, screen } from '@testing-library/react';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';

import ServerWakeNotice, { WAKE_NOTICE_DELAY_MS } from './ServerWakeNotice';

describe('ServerWakeNotice', () => {
  beforeEach(() => {
    vi.useFakeTimers();
  });

  afterEach(() => {
    cleanup();
    vi.useRealTimers();
  });

  it('stays empty while the request is fast', () => {
    render(<ServerWakeNotice />);

    act(() => {
      vi.advanceTimersByTime(WAKE_NOTICE_DELAY_MS - 1);
    });

    expect(screen.getByRole('status').textContent).toBe('');
  });

  it('explains the wait when the request takes longer', () => {
    render(<ServerWakeNotice />);

    act(() => {
      vi.advanceTimersByTime(WAKE_NOTICE_DELAY_MS);
    });

    expect(screen.getByRole('status').textContent).toContain('Waking up the server');
  });
});
