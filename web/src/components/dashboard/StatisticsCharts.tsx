import { lazy, Suspense, useEffect, useState } from 'react';

import { getStatistics } from '../../api/statisticsApi';
import type { StatisticsResponse } from '../../api/statisticsTypes';
import { getErrorMessage } from '../../utils/errorMessage';
import {
  buildFunnelRows,
  buildResumeRows,
  buildStageRows,
  formatDays,
  summarizeWeeks,
} from '../../utils/statistics';
import EmptyState from '../states/EmptyState';
import ErrorState from '../states/ErrorState';
import LoadingState from '../states/LoadingState';
import BarList from './BarList';
import StatsSummary from './StatsSummary';

// The chart library (recharts) is large and only this chart uses it, so it is downloaded on its own
// when the Dashboard opens instead of slowing down the first load of every page.
const WeeklyChart = lazy(() => import('./WeeklyChart'));

// The statistics side of the Dashboard. One API request feeds every panel: a summary of the search,
// applications per week, the response funnel, the time spent in each stage and the response rate
// per resume version.
export default function StatisticsCharts() {
  const [statistics, setStatistics] = useState<StatisticsResponse | null>(null);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  const [reloads, setReloads] = useState(0);

  // Load statistics when the component mounts or the user retries.
  useEffect(() => {
    let ignore = false;

    getStatistics()
      .then((loaded) => {
        if (!ignore) {
          setStatistics(loaded);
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

  // Reset the error state and trigger another API request.
  function handleRetry() {
    setError('');
    setLoading(true);
    setReloads((value) => value + 1);
  }

  // Loading, error and "no applications yet" replace the whole statistics area.
  if (loading) {
    return (
      <section className="dashboard-panel statistics-status">
        <LoadingState message="Loading your statistics..." />
      </section>
    );
  }

  if (error || !statistics) {
    return (
      <section className="dashboard-panel statistics-status">
        <ErrorState message={error || 'Statistics are not available.'} onRetry={handleRetry} />
      </section>
    );
  }

  if (statistics.summary.total === 0) {
    return (
      <section className="dashboard-panel statistics-status">
        <EmptyState
          title="No statistics yet"
          message="Save or add applications on the board and your numbers will show up here."
        />
      </section>
    );
  }

  const weeks = summarizeWeeks(statistics.applicationsPerWeek);
  const funnelRows = buildFunnelRows(statistics.funnel);
  const stageRows = buildStageRows(statistics.averageDaysPerStage);
  const resumeRows = buildResumeRows(statistics.resumeVersions);
  const firstAnswerDays = statistics.responseRate.averageDaysToFirstResponse;
  const funnelDescription =
    firstAnswerDays === null
      ? 'How far your applications got.'
      : `How far your applications got. The first answer takes ${formatDays(firstAnswerDays)} on average.`;

  return (
    <>
      <StatsSummary statistics={statistics} />

      <section className="dashboard-panel statistics-panel statistics-weekly">
        <div className="dashboard-panel-header">
          <h2>Applications per week</h2>
          <span className="statistics-meta">
            {weeks.total} in 8 weeks, {weeks.average} a week on average
          </span>
        </div>
        <div className="statistics-chart">
          {weeks.total === 0 ? (
            <EmptyState title="No applications sent in the last 8 weeks" />
          ) : (
            <Suspense fallback={<LoadingState message="Loading the chart..." />}>
              <WeeklyChart weeks={statistics.applicationsPerWeek} average={weeks.average} />
            </Suspense>
          )}
        </div>
      </section>

      <section className="dashboard-panel statistics-panel">
        <div className="dashboard-panel-header">
          <h2>Response funnel</h2>
        </div>
        <p className="statistics-description">{funnelDescription}</p>
        {statistics.funnel.applied === 0 ? (
          <EmptyState title="Nothing applied yet" />
        ) : (
          <BarList label="Response funnel" rows={funnelRows} />
        )}
      </section>

      <section className="dashboard-panel statistics-panel">
        <div className="dashboard-panel-header">
          <h2>Response by resume</h2>
        </div>
        <p className="statistics-description">Which resume version gets more answers.</p>
        {resumeRows.length === 0 ? (
          <EmptyState title="Nothing applied yet" />
        ) : (
          <BarList label="Response rate by resume version" rows={resumeRows} />
        )}
      </section>

      <section className="dashboard-panel statistics-panel">
        <div className="dashboard-panel-header">
          <h2>Days per stage</h2>
        </div>
        <p className="statistics-description">How long applications wait before they move on.</p>
        {stageRows.length === 0 ? (
          <EmptyState title="Not enough data yet" />
        ) : (
          <BarList label="Average days per stage" rows={stageRows} />
        )}
      </section>
    </>
  );
}
