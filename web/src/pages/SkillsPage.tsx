import { X } from 'lucide-react';
import { useEffect, useRef, useState } from 'react';
import { addSkill, deleteSkill, getSkills, type Skill } from '../api/skillsApi';
import ConfirmDeleteModal from '../components/ConfirmDeleteModal';
import PageHeader from '../components/PageHeader';
import FilterBar from '../components/filters/FilterBar';
import SearchField from '../components/filters/SearchField';
import SortMenu from '../components/filters/SortMenu';
import EmptyState from '../components/states/EmptyState';
import ErrorState from '../components/states/ErrorState';
import LoadingState from '../components/states/LoadingState';
import { useToast } from '../hooks/useToast';
import { useUrlFilters } from '../hooks/useUrlFilters';
import { getErrorMessage } from '../utils/errorMessage';

import '../styles/Applications.css';
import '../styles/Skills.css';

const SORT_OPTIONS = [
  { value: 'az', label: 'Name (A to Z)' },
  { value: 'za', label: 'Name (Z to A)' },
] as const;

type SortOption = (typeof SORT_OPTIONS)[number]['value'];

// What the skills page keeps in the URL (same idea as the board, issue #49).
const URL_DEFAULTS = { search: '', sort: 'az' };

// Same limit as the API (SkillService.MaxNameLength).
const MAX_SKILL_LENGTH = 50;

function sortByName(skills: Skill[]): Skill[] {
  return [...skills].sort((a, b) =>
    a.name.localeCompare(b.name, undefined, { sensitivity: 'base' }),
  );
}

// The user's skills: a field to add one right away, then the list as chips. The skills are
// compared with the saved job descriptions (Skills Matching).
export default function SkillsPage() {
  const [skills, setSkills] = useState<Skill[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  // Changes on "Try again", to load the skills again.
  const [reloads, setReloads] = useState(0);
  // The add field: what is typed, whether it is saving, and its own error message.
  const [name, setName] = useState('');
  const [saving, setSaving] = useState(false);
  const [formError, setFormError] = useState('');
  // The skill the user is being asked to confirm removing, if any.
  const [skillToDelete, setSkillToDelete] = useState<Skill | null>(null);
  const nameInput = useRef<HTMLInputElement>(null);
  const url = useUrlFilters(URL_DEFAULTS);
  const { showToast } = useToast();
  const sortBy: SortOption = url.values.sort === 'za' ? 'za' : 'az';

  // The skills list is small and already loaded, so search and sort happen here.
  const search = url.values.search.trim().toLowerCase();
  const visible = sortByName(skills.filter((skill) => skill.name.toLowerCase().includes(search)));
  if (sortBy === 'za') {
    visible.reverse();
  }

  useEffect(() => {
    let ignore = false;

    getSkills()
      .then((loaded) => {
        if (!ignore) {
          setSkills(loaded);
        }
      })
      .catch((error) => {
        if (!ignore) {
          setError(getErrorMessage(error));
        }
      })
      .finally(() => {
        if (!ignore) {
          setLoading(false);
        }
      });

    return () => {
      ignore = true;
    };
  }, [reloads]);

  function handleRetry() {
    setError('');
    setLoading(true);
    setReloads((value) => value + 1);
  }

  async function handleAdd(event: React.SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    setFormError('');

    if (name.trim() === '') {
      setFormError('Enter the skill.');
      nameInput.current?.focus();
      return;
    }

    setSaving(true);
    try {
      const skill = await addSkill(name.trim());
      setSkills((current) => sortByName([...current, skill]));
      setName('');
      showToast({ kind: 'success', message: `"${skill.name}" added to your skills.` });
    } catch (error) {
      setFormError(getErrorMessage(error));
    } finally {
      setSaving(false);
      // Ready for the next one, without reaching for the mouse.
      nameInput.current?.focus();
    }
  }

  // Runs when the user confirms in the delete modal. If it throws, the modal shows the error.
  async function handleDelete(skill: Skill) {
    await deleteSkill(skill.id);
    setSkills((current) => current.filter((item) => item.id !== skill.id));
    setSkillToDelete(null);
    showToast({ kind: 'success', message: `"${skill.name}" removed from your skills.` });
  }

  function handleSort(value: SortOption) {
    url.update({ sort: value });
    const label = SORT_OPTIONS.find((option) => option.value === value)?.label ?? value;
    showToast({ id: 'sort', kind: 'info', message: `Sorted by ${label}.` });
  }

  function handleClearFilters() {
    url.clear(['search']);
    showToast({ id: 'filters', kind: 'info', message: 'Filters cleared.' });
  }

  // "8 skills" under the title once they are loaded; nothing while loading or when there are none.
  const countText =
    !loading && skills.length > 0
      ? `${skills.length} ${skills.length === 1 ? 'skill' : 'skills'}`
      : undefined;

  function renderList() {
    if (loading) {
      return <LoadingState message="Loading your skills..." />;
    }

    if (error) {
      return <ErrorState message={error} onRetry={handleRetry} />;
    }

    if (skills.length === 0) {
      return <EmptyState title="No skills yet" message="Add the first one above." />;
    }

    return (
      <>
        <div className="skills-toolbar">
          <FilterBar activeCount={url.countActive(['search'])} onClear={handleClearFilters}>
            <SortMenu options={SORT_OPTIONS} value={sortBy} onChange={handleSort} />
            <SearchField
              value={url.values.search}
              onChange={(value) => url.update({ search: value })}
              placeholder="Search skills"
              label="Search skills"
            />
          </FilterBar>
        </div>

        {visible.length === 0 ? (
          <EmptyState title="No skills match this search">
            <button type="button" className="state-secondary" onClick={handleClearFilters}>
              Clear filters
            </button>
          </EmptyState>
        ) : (
          <ul className="skills-chips">
            {visible.map((skill) => (
              <li key={skill.id}>
                <span>{skill.name}</span>
                <button
                  type="button"
                  aria-label={`Remove ${skill.name}`}
                  title="Remove"
                  onClick={() => setSkillToDelete(skill)}
                >
                  <X size={14} aria-hidden="true" />
                </button>
              </li>
            ))}
          </ul>
        )}
      </>
    );
  }

  return (
    <div className="skills-page">
      <PageHeader title="My skills" subtitle={countText} />

      {skillToDelete && (
        <ConfirmDeleteModal
          title="Remove skill"
          message={`"${skillToDelete.name}" will be removed from your skills.`}
          confirmLabel="Remove"
          onConfirm={() => handleDelete(skillToDelete)}
          onCancel={() => setSkillToDelete(null)}
        />
      )}

      <section className="skills-panel" aria-label="Your skills">
        <form className="skills-add" onSubmit={handleAdd} noValidate>
          <div className="applications-field">
            <label htmlFor="skill-name">Add a skill</label>
            <div className="skills-add-row">
              <input
                ref={nameInput}
                id="skill-name"
                type="text"
                value={name}
                onChange={(event) => setName(event.target.value)}
                maxLength={MAX_SKILL_LENGTH}
                placeholder="For example: React"
                aria-describedby="skill-hint"
                autoComplete="off"
              />
              <button type="submit" className="applications-primary" disabled={saving}>
                {saving ? 'Adding...' : 'Add skill'}
              </button>
            </div>
          </div>
          <p id="skill-hint" className="skills-hint">
            Compared with the job descriptions you save, to show what a job asks for.
          </p>
          {formError && (
            <p className="applications-error" role="alert">
              {formError}
            </p>
          )}
        </form>

        <div className="skills-list">{renderList()}</div>
      </section>
    </div>
  );
}
