import { cleanup, fireEvent, render, screen } from '@testing-library/react';
import { MemoryRouter } from 'react-router-dom';
import { afterEach, describe, expect, it, vi } from 'vitest';

import { addSkill, getSkills } from '../api/skillsApi';
import ToastProvider from '../components/toast/ToastProvider';
import SkillsPage from './SkillsPage';

// The page talks to the API through this module, so the tests replace it.
vi.mock('../api/skillsApi', () => ({
  getSkills: vi.fn(),
  addSkill: vi.fn(),
  deleteSkill: vi.fn(),
}));

const mockGetSkills = vi.mocked(getSkills);
const mockAddSkill = vi.mocked(addSkill);

function renderPage(url = '/skills') {
  render(
    <MemoryRouter initialEntries={[url]}>
      <ToastProvider>
        <SkillsPage />
      </ToastProvider>
    </MemoryRouter>,
  );
}

describe('SkillsPage', () => {
  afterEach(() => {
    cleanup();
    vi.clearAllMocks();
  });

  it('shows a loading state, then the skills and how many there are', async () => {
    mockGetSkills.mockResolvedValue([
      { id: '1', name: 'React' },
      { id: '2', name: 'SQL' },
    ]);
    renderPage();

    expect(screen.getByRole('status').textContent).toContain('Loading your skills...');
    expect(await screen.findByText('React')).toBeTruthy();
    expect(screen.getByText('2 skills')).toBeTruthy();
    expect(screen.getByRole('button', { name: 'Remove SQL' })).toBeTruthy();
  });

  it('says there are no skills yet, and adds one from the field without a modal', async () => {
    mockGetSkills.mockResolvedValue([]);
    mockAddSkill.mockResolvedValue({ id: '1', name: 'TypeScript' });
    renderPage();

    expect(await screen.findByText('No skills yet')).toBeTruthy();
    fireEvent.change(screen.getByLabelText('Add a skill'), { target: { value: '  TypeScript ' } });
    fireEvent.click(screen.getByRole('button', { name: 'Add skill' }));

    expect(await screen.findByText('TypeScript')).toBeTruthy();
    expect(mockAddSkill).toHaveBeenCalledWith('TypeScript');
    expect((screen.getByLabelText('Add a skill') as HTMLInputElement).value).toBe('');
  });

  it('asks for a name instead of sending an empty skill', async () => {
    mockGetSkills.mockResolvedValue([]);
    renderPage();

    await screen.findByText('No skills yet');
    fireEvent.click(screen.getByRole('button', { name: 'Add skill' }));

    expect(screen.getByRole('alert').textContent).toBe('Enter the skill.');
    expect(mockAddSkill).not.toHaveBeenCalled();
  });

  it('shows the error without the empty message, and loads again on "Try again"', async () => {
    mockGetSkills.mockRejectedValueOnce(new Error('We could not reach the JobTrail server.'));
    mockGetSkills.mockResolvedValueOnce([{ id: '1', name: 'TypeScript' }]);
    renderPage();

    expect((await screen.findByRole('alert')).textContent).toContain(
      'We could not reach the JobTrail server.',
    );
    expect(screen.queryByText('No skills yet')).toBeNull();

    fireEvent.click(screen.getByRole('button', { name: 'Try again' }));

    expect(await screen.findByText('TypeScript')).toBeTruthy();
    expect(mockGetSkills).toHaveBeenCalledTimes(2);
  });

  it('offers to clear the search when no skill matches it', async () => {
    mockGetSkills.mockResolvedValue([{ id: '1', name: 'React' }]);
    renderPage('/skills?search=python');

    expect(await screen.findByText('No skills match this search')).toBeTruthy();
    fireEvent.click(screen.getAllByRole('button', { name: 'Clear filters' })[1]);
    expect(await screen.findByText('React')).toBeTruthy();
  });
});
