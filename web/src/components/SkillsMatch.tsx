import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getSkillsMatch } from '../api/applicationsApi';
import type { SkillMatchResponse } from '../api/applicationTypes';
import { addSkill } from '../api/skillsApi';
import Modal from './Modal';
import ErrorState from './states/ErrorState';
import LoadingState from './states/LoadingState';
import { useToast } from '../hooks/useToast';
import { getErrorMessage } from '../utils/errorMessage';
import '../styles/SkillsMatch.css';

interface SkillsMatchProps {
  applicationId: string;
  onAddDescription: () => void;
}

export default function SkillsMatch({ applicationId, onAddDescription }: SkillsMatchProps) {
  const [match, setMatch] = useState<SkillMatchResponse | null>(null);
  const [loadError, setLoadError] = useState('');
  const [reloads, setReloads] = useState(0);
  // The missing skill the user clicked, while the "add it?" window is open.
  const [skillToAdd, setSkillToAdd] = useState<string | null>(null);
  const [adding, setAdding] = useState(false);
  const [addError, setAddError] = useState('');
  const { showToast } = useToast();

  useEffect(() => {
    let ignore = false;

    getSkillsMatch(applicationId)
      .then((loaded) => {
        if (!ignore) {
          setMatch(loaded);
        }
      })
      .catch((error) => {
        if (!ignore) {
          setLoadError(getErrorMessage(error));
        }
      });

    return () => {
      ignore = true;
    };
  }, [applicationId, reloads]);

  function handleRetry() {
    setLoadError('');
    setReloads((value) => value + 1);
  }

  function openAddSkill(skill: string) {
    setAddError('');
    setSkillToAdd(skill);
  }

  // Adds the skill to the user's list and reloads the match, so it moves to "Matched" without leaving the page.
  async function handleAddSkill() {
    if (!skillToAdd) {
      return;
    }

    setAdding(true);
    setAddError('');
    try {
      const skill = await addSkill(skillToAdd);
      setSkillToAdd(null);
      setReloads((value) => value + 1);
      showToast({ kind: 'success', message: `"${skill.name}" added to your skills.` });
    } catch (error) {
      setAddError(getErrorMessage(error));
    } finally {
      setAdding(false);
    }
  }

  return (
    <section className="details-panel" aria-labelledby="skills-match-title">
      <h2 id="skills-match-title">Skills match</h2>

      {loadError ? (
        <ErrorState message={loadError} onRetry={handleRetry} />
      ) : !match ? (
        <LoadingState message="Loading skills match..." />
      ) : !match.hasDescription ? (
        <div className="details-placeholder">
          <p>Add a job description to see the match.</p>
          <button type="button" className="details-inline-button" onClick={onAddDescription}>
            Add a description
          </button>
        </div>
      ) : !match.hasSkills ? (
        <div className="details-placeholder">
          <p>Add your skills to see the match.</p>
          <Link to="/skills" className="details-inline-button">
            Add skills
          </Link>
        </div>
      ) : match.matched.length === 0 && match.missing.length === 0 ? (
        <p className="skills-match-message">No recognized skills found in the job description.</p>
      ) : (
        <div className="skills-match-content">
          <div className="skills-match-score">
            <span>
              {match.matched.length} of {match.matched.length + match.missing.length} skills
            </span>
            <strong>{match.score}%</strong>
          </div>

          <progress
            className="skills-match-progress"
            value={match.score}
            max={100}
            aria-label="Skills match score"
          />

          <div className="skills-match-group">
            <h3>Matched skills ({match.matched.length})</h3>
            {match.matched.length > 0 ? (
              <ul className="skills-match-list">
                {match.matched.map((skill) => (
                  <li key={skill} className="skills-match-matched">
                    {skill}
                  </li>
                ))}
              </ul>
            ) : (
              <p className="skills-match-message">No matching skills.</p>
            )}
          </div>

          <div className="skills-match-group">
            <h3>Missing skills ({match.missing.length})</h3>
            {match.missing.length > 0 ? (
              <ul className="skills-match-list">
                {match.missing.map((skill) => (
                  <li key={skill} className="skills-match-missing">
                    <button
                      type="button"
                      onClick={() => openAddSkill(skill)}
                      title={`Add ${skill} to your skills`}
                    >
                      {skill}
                    </button>
                  </li>
                ))}
              </ul>
            ) : (
              <p className="skills-match-message">No missing skills.</p>
            )}
          </div>
        </div>
      )}

      {skillToAdd && (
        <Modal title="Add skill" small onClose={() => setSkillToAdd(null)}>
          <div className="applications-form">
            <h2>Add skill</h2>
            <p className="applications-confirm-message">
              Do you want to add <strong>{skillToAdd}</strong> to your skills?
            </p>

            {addError && (
              <p className="applications-error" role="alert">
                {addError}
              </p>
            )}

            <div className="applications-form-actions">
              <button
                type="button"
                className="applications-secondary"
                onClick={() => setSkillToAdd(null)}
                disabled={adding}
              >
                Cancel
              </button>
              <button
                type="button"
                className="applications-primary"
                onClick={handleAddSkill}
                disabled={adding}
                autoFocus
              >
                {adding ? 'Adding...' : 'Add skill'}
              </button>
            </div>
          </div>
        </Modal>
      )}
    </section>
  );
}
