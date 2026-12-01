import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { getSkillsMatch } from '../api/applicationsApi';
import type { SkillMatchResponse } from '../api/applicationTypes';
import ErrorState from './states/ErrorState';
import LoadingState from './states/LoadingState';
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
                    <Link to="/skills">{skill}</Link>
                  </li>
                ))}
              </ul>
            ) : (
              <p className="skills-match-message">No missing skills.</p>
            )}
          </div>
        </div>
      )}
    </section>
  );
}
