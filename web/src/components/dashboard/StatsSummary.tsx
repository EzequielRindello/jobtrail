import type { StatisticsResponse } from '../../api/statisticsTypes';
import { formatDays, percentOf } from '../../utils/statistics';

interface StatsSummaryProps {
  statistics: StatisticsResponse;
}

interface SummaryItem {
  label: string;
  value: string;
  detail: string;
}

function plural(count: number, word: string) {
  return `${count} ${count === 1 ? word : `${word}s`}`;
}

// The search in one line: four numbers with the context that makes each one useful.
export default function StatsSummary({ statistics }: StatsSummaryProps) {
  const { summary, funnel, responseRate } = statistics;
  const responsePercent = percentOf(funnel.responded, funnel.applied);

  const items: SummaryItem[] = [
    {
      label: 'Applications',
      value: String(summary.total),
      detail: `${funnel.applied} applied, ${summary.saved} saved`,
    },
    {
      label: 'Active',
      value: String(summary.active),
      detail:
        summary.awaitingResponse > 0
          ? `${summary.awaitingResponse} waiting 2+ weeks`
          : 'None waiting 2+ weeks',
    },
    {
      label: 'Response rate',
      value: responsePercent === null ? '-' : `${responsePercent}%`,
      detail:
        responseRate.averageDaysToFirstResponse === null
          ? 'No answers yet'
          : `First answer in ${formatDays(responseRate.averageDaysToFirstResponse)}`,
    },
    {
      label: 'Interviews',
      value: String(funnel.interview),
      detail: plural(funnel.offer, 'offer'),
    },
  ];

  function renderItem(item: SummaryItem) {
    return (
      <div key={item.label} className="stats-summary-item">
        <dt>{item.label}</dt>
        <dd className="stats-summary-value">{item.value}</dd>
        <dd className="stats-summary-detail">{item.detail}</dd>
      </div>
    );
  }

  return (
    <section className="dashboard-panel stats-summary" aria-label="Search summary">
      <dl>{items.map(renderItem)}</dl>
    </section>
  );
}
