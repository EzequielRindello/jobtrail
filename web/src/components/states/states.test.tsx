import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { afterEach, describe, expect, it, vi } from 'vitest';

import EmptyState from './EmptyState';
import ErrorState from './ErrorState';
import LoadingState from './LoadingState';

describe('state components', () => {
  afterEach(() => {
    cleanup();
  });

  it('announces loading to screen readers', () => {
    render(<LoadingState message="Loading your skills..." />);

    expect(screen.getByRole('status').textContent).toContain('Loading your skills...');
  });

  it('shows the empty message with its next step', () => {
    render(
      <EmptyState title="No applications yet" message="Add one by hand.">
        <button type="button">+ Add application</button>
      </EmptyState>,
    );

    expect(screen.getByText('No applications yet')).toBeTruthy();
    expect(screen.getByText('Add one by hand.')).toBeTruthy();
    expect(screen.getByRole('button', { name: '+ Add application' })).toBeTruthy();
  });

  it('announces an error and loads again on "Try again"', () => {
    const onRetry = vi.fn();
    render(<ErrorState message="We could not reach the JobTrail server." onRetry={onRetry} />);

    expect(screen.getByRole('alert').textContent).toContain(
      'We could not reach the JobTrail server.',
    );
    fireEvent.click(screen.getByRole('button', { name: 'Try again' }));
    expect(onRetry).toHaveBeenCalledTimes(1);
  });

  it('has no "Try again" button when nothing can be retried', () => {
    render(<ErrorState message="Application not found." />);

    expect(screen.queryByRole('button', { name: 'Try again' })).toBeNull();
  });
});
