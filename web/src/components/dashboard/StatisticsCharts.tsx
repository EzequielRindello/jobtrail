import { useEffect, useState } from 'react';
import { Bar, BarChart, CartesianGrid, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts';

import { getStatistics } from '../../api/statisticsApi';
import type { StatisticsResponse } from '../../api/statisticsTypes';
import { getErrorMessage } from '../../utils/errorMessage';
import { formatDay } from '../../utils/formatDay';
import EmptyState from '../states/EmptyState';
import ErrorState from '../states/ErrorState';
import LoadingState from '../states/LoadingState';

// Displays all three dashboard statistics using data from a single API request.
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

  // Display the number of applications submitted during each of the last eight weeks.
  function renderWeeklyChart() {
    if (loading) {
      return <LoadingState message="Loading your statistics..." />;
    }

    if (error) {
      return <ErrorState message={error} onRetry={handleRetry} />;
    }

    // Show an empty state if there were no applications during this period.
    if (!statistics || statistics.applicationsPerWeek.every((week) => week.count === 0)) {
      return <EmptyState title="Not enough data yet" />;
    }

    // Calculate five evenly spaced integer ticks based on the highest weekly count.
    // Keep a minimum scale of 0 to 4 when the application count is low.
    const maxCount = Math.max(4, ...statistics.applicationsPerWeek.map((week) => week.count));

    const step = Math.ceil(maxCount / 4);
    const ticks = Array.from({ length: 5 }, (_, index) => index * step);

    return (
      <ResponsiveContainer width="100%" height="100%" minHeight={160}>
        <BarChart
          data={statistics.applicationsPerWeek}
          barCategoryGap={6}
          margin={{ top: 10, right: 8, bottom: 10, left: 15 }}
        >
          <CartesianGrid stroke="var(--jt-border)" vertical={false} />

          <XAxis
            dataKey="weekStart"
            tickFormatter={(day: string) => formatDay(day).split(',')[0]}
            tickLine={false}
            axisLine={false}
            height={50}
            tickMargin={8}
            label={{
              value: 'Week starting',
              position: 'insideBottom',
              offset: 5,
            }}
          />

          <YAxis
            allowDecimals={false}
            tickLine={false}
            axisLine={false}
            width={45}
            tickMargin={8}
            ticks={ticks}
            domain={[0, step * 4]}
            interval={0}
            label={{
              value: 'Applications',
              angle: -90,
              position: 'insideLeft',
              offset: 5,
              textAnchor: 'middle',
            }}
          />

          <Tooltip
            cursor={{ fill: 'var(--jt-surface)' }}
            labelFormatter={(label) => (typeof label === 'string' ? formatDay(label) : label)}
          />

          <Bar dataKey="count" name="Applications" fill="var(--jt-primary)" radius={[4, 4, 0, 0]} />
        </BarChart>
      </ResponsiveContainer>
    );
  }

  // Display the percentage of applications that received a response.
  function renderResponseRate() {
    if (loading) {
      return <LoadingState message="Loading your statistics..." />;
    }

    if (error) {
      return <ErrorState message={error} onRetry={handleRetry} />;
    }

    // A null percentage means there is not enough data.
    // A response rate of 0% is still a valid result.
    if (!statistics || statistics.responseRate.percentage === null) {
      return <EmptyState title="Not enough data yet" />;
    }

    return <p className="statistics-number">{statistics.responseRate.percentage}%</p>;
  }

  // Display the average time spent in each application stage.
  function renderStagesChart() {
    if (loading) {
      return <LoadingState message="Loading your statistics..." />;
    }

    if (error) {
      return <ErrorState message={error} onRetry={handleRetry} />;
    }

    // Null values represent stages without completed stage durations.
    // Show an empty state only when no stage has enough data.
    if (
      !statistics ||
      statistics.averageDaysPerStage.every((stage) => stage.averageDays === null)
    ) {
      return <EmptyState title="Not enough data yet" />;
    }

    return (
      <ResponsiveContainer width="100%" height="100%" minHeight={160}>
        <BarChart
          data={statistics.averageDaysPerStage}
          layout="vertical"
          barCategoryGap={6}
          margin={{ top: 10, right: 8, bottom: 10, left: 0 }}
        >
          <CartesianGrid stroke="var(--jt-border)" horizontal={false} />

          <XAxis
            type="number"
            tickLine={false}
            axisLine={false}
            height={50}
            tickMargin={8}
            label={{
              value: 'Average days',
              position: 'insideBottom',
              offset: 5,
            }}
          />

          <YAxis
            type="category"
            dataKey="stage"
            tickLine={false}
            axisLine={false}
            width={85}
            tickMargin={8}
            interval={0}
            tickFormatter={(stage: string) => stage.charAt(0).toUpperCase() + stage.slice(1)}
          />

          <Tooltip
            cursor={{ fill: 'var(--jt-surface)' }}
            labelFormatter={(label) =>
              typeof label === 'string' ? label.charAt(0).toUpperCase() + label.slice(1) : label
            }
          />

          <Bar
            dataKey="averageDays"
            name="Average days"
            fill="var(--jt-primary)"
            radius={[0, 4, 4, 0]}
          />
        </BarChart>
      </ResponsiveContainer>
    );
  }

  // Render the three dashboard statistics panels
  return (
    <>
      <section className="dashboard-panel statistics-panel statistics-weekly">
        <div className="dashboard-panel-header">
          <h2>Applications per week</h2>
        </div>
        <p className="statistics-description">
          How many jobs you applied to in each of the last 8 weeks.
        </p>
        <div className="statistics-chart">{renderWeeklyChart()}</div>
      </section>

      <section className="dashboard-panel statistics-panel statistics-rate">
        <div className="dashboard-panel-header">
          <h2>Response rate</h2>
        </div>
        <p className="statistics-description">How many of your applications got an answer.</p>
        <div className="statistics-chart">{renderResponseRate()}</div>
      </section>

      <section className="dashboard-panel statistics-panel">
        <div className="dashboard-panel-header">
          <h2>Average days per stage</h2>
        </div>
        <p className="statistics-description">How long applications stay in each stage.</p>
        <div className="statistics-chart">{renderStagesChart()}</div>
      </section>
    </>
  );
}
