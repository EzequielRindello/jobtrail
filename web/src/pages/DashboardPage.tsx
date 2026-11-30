import { useState } from 'react';
import PageHeader from '../components/PageHeader';
import UpcomingReminders from '../components/UpcomingReminders';
import StatisticsPlaceholder from '../components/dashboard/StatisticsPlaceholder';

import '../styles/Dashboard.css';

// The overview of the job search: follow-ups to do (left, first on small screens) and the
// statistics (right). The three statistics are placeholders until issue #40 replaces each one
// with its chart; the layout around them stays.
export default function DashboardPage() {
  // How many follow-ups are due, reported by the follow-ups panel once it loads.
  const [dueCount, setDueCount] = useState(0);

  const subtitle =
    dueCount > 0 ? `${dueCount} ${dueCount === 1 ? 'follow-up' : 'follow-ups'} due` : undefined;

  return (
    <div className="dashboard">
      <PageHeader title="Dashboard" subtitle={subtitle} />

      <div className="dashboard-grid">
        <UpcomingReminders onDueCountChange={setDueCount} />

        <div className="dashboard-stats">
          {/* #40 (Vera): replace with the applications-per-week chart. */}
          <StatisticsPlaceholder
            shape="weekly"
            title="Applications per week"
            description="How many jobs you applied to in each of the last 8 weeks."
          />
          {/* #40 (Vera): replace with the response rate. */}
          <StatisticsPlaceholder
            shape="rate"
            title="Response rate"
            description="How many of your applications got an answer."
          />
          {/* #40 (Vera): replace with the average-days-per-stage chart. */}
          <StatisticsPlaceholder
            shape="stages"
            title="Average days per stage"
            description="How long applications stay in each stage."
          />
        </div>
      </div>
    </div>
  );
}
