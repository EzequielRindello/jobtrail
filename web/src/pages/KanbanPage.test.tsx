import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { searchApplications } from '../api/applicationsApi';
import type { ApplicationSummary } from '../api/applicationTypes';
import ToastProvider from '../components/toast/ToastProvider';
import KanbanPage from './KanbanPage';

// The board loads through this module, so the tests replace it. The check for changes made
// elsewhere (polling) is not part of these tests.
vi.mock('../api/applicationsApi', () => ({
  searchApplications: vi.fn(),
  changeApplicationStage: vi.fn(),
  exportApplications: vi.fn(),
}));
// Same functions on every render, like the real hook (they are dependencies of the load effect).
const boardUpdates = { markLocalChange: () => {}, clearNotice: () => {} };
vi.mock('../hooks/useBoardUpdates', () => ({ useBoardUpdates: () => boardUpdates }));

const mockSearchApplications = vi.mocked(searchApplications);

const card: ApplicationSummary = {
  id: 'a',
  title: 'Backend Developer',
  company: 'Example Labs',
  location: null,
  stage: 'applied',
  appliedOn: '2026-11-20',
  createdAt: '2026-11-20T12:00:00Z',
  updatedAt: '2026-11-20T12:00:00Z',
};

function renderBoard(url = '/kanban') {
  render(
    <MemoryRouter initialEntries={[url]}>
      <ToastProvider>
        <KanbanPage />
      </ToastProvider>
    </MemoryRouter>,
  );
}

describe('KanbanPage states', () => {
  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it('shows a loading state, then the columns, with a note in the empty ones', async () => {
    mockSearchApplications.mockResolvedValue([card]);
    renderBoard();

    expect(screen.getByRole('status').textContent).toContain('Loading your applications...');
    expect(await screen.findByText('Backend Developer')).toBeTruthy();
    // Four of the five columns have no card.
    expect(screen.getAllByText('No applications')).toHaveLength(4);
  });

  it('invites the user to add the first application when the board is empty', async () => {
    mockSearchApplications.mockResolvedValue([]);
    renderBoard();

    expect(await screen.findByText('No applications yet')).toBeTruthy();
  });

  it('offers to clear the filters when nothing matches them', async () => {
    mockSearchApplications.mockResolvedValue([]);
    renderBoard('/kanban?search=nothing');

    expect(await screen.findByText('No applications match')).toBeTruthy();
  });

  it('shows the error with "Try again" when the first load fails', async () => {
    mockSearchApplications.mockRejectedValueOnce(new Error('We could not reach the server.'));
    mockSearchApplications.mockResolvedValueOnce([card]);
    renderBoard();

    expect((await screen.findByRole('alert')).textContent).toContain(
      'We could not reach the server.',
    );
    fireEvent.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await screen.findByText('Backend Developer')).toBeTruthy();
  });
});
