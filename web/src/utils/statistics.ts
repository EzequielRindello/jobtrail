// Helpers that turn the /api/statistics numbers into what the Dashboard shows. Pure functions, so
// they are easy to test and the components only render.

import type {
  FunnelStats,
  ResumeVersionStats,
  StageDuration,
  WeekCount,
} from '../api/statisticsTypes';

// One row of a horizontal bar list: a label, the value written next to the bar, and how full the
// bar is (0 to 1).
export interface BarRow {
  label: string;
  value: string;
  ratio: number;
  detail?: string;
}

// Stages where an application can wait. Offer and Rejected are final, so they never have a duration.
const WAITING_STAGES = ['saved', 'applied', 'interview'];

// Whole percentage of part over total, or null when there is nothing to divide by.
export function percentOf(part: number, total: number): number | null {
  if (total === 0) {
    return null;
  }

  return Math.round((100 * part) / total);
}

// "8.2 days", "1 day". One decimal place, the same on every machine.
export function formatDays(days: number): string {
  const rounded = Math.round(days * 10) / 10;
  return `${rounded.toFixed(rounded % 1 === 0 ? 0 : 1)} ${rounded === 1 ? 'day' : 'days'}`;
}

// "saved" -> "Saved".
export function capitalize(text: string): string {
  return text.charAt(0).toUpperCase() + text.slice(1);
}

// Total applications in the chart and the average per week, for the line under the title.
export function summarizeWeeks(weeks: WeekCount[]) {
  const total = weeks.reduce((sum, week) => sum + week.count, 0);
  const average = weeks.length === 0 ? 0 : Math.round((total / weeks.length) * 10) / 10;
  return { total, average };
}

// Applied -> Answered -> Interview -> Offer, each bar compared with Applied.
export function buildFunnelRows(funnel: FunnelStats): BarRow[] {
  const steps = [
    { label: 'Applied', count: funnel.applied },
    { label: 'Got an answer', count: funnel.responded },
    { label: 'Interview', count: funnel.interview },
    { label: 'Offer', count: funnel.offer },
  ];

  return steps.map((step) => {
    const percent = percentOf(step.count, funnel.applied);
    return {
      label: step.label,
      value: String(step.count),
      ratio: funnel.applied === 0 ? 0 : step.count / funnel.applied,
      detail: percent === null ? undefined : `${percent}%`,
    };
  });
}

// Average days in each waiting stage, the longest bar full. Stages without data are left out.
export function buildStageRows(stages: StageDuration[]): BarRow[] {
  const withData = stages.filter(
    (stage) => WAITING_STAGES.includes(stage.stage) && stage.averageDays !== null,
  );
  const longest = Math.max(0, ...withData.map((stage) => stage.averageDays ?? 0));

  return withData.map((stage) => {
    const days = stage.averageDays ?? 0;
    return {
      label: capitalize(stage.stage),
      value: formatDays(days),
      ratio: longest === 0 ? 0 : days / longest,
    };
  });
}

// Response rate per resume version: the bar is the share of applications that got an answer.
export function buildResumeRows(versions: ResumeVersionStats[]): BarRow[] {
  return versions.map((version) => ({
    label: version.version ?? 'No resume version',
    value: version.percentage === null ? '-' : `${Math.round(version.percentage)}%`,
    ratio: version.percentage === null ? 0 : version.percentage / 100,
    detail: `${version.responded} of ${version.applied} answered`,
  }));
}
