import { useState } from 'react';
import PageHeader from '../components/PageHeader';
import UpcomingReminders from '../components/UpcomingReminders';
import StatisticsCharts from '../components/dashboard/StatisticsCharts';

import '../styles/Dashboard.css';

// The overview of the job search: follow-ups to do (left, first on small screens) and the
// statistics (right): a summary, applications per week, the response funnel, the response rate
// per resume version and the days spent in each stage.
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
          <StatisticsCharts />
        </div>
      </div>
    </div>
  );
}
