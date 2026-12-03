import { describe, expect, it } from 'vitest';

import {
  buildFunnelRows,
  buildResumeRows,
  buildStageRows,
  formatDays,
  percentOf,
  summarizeWeeks,
} from './statistics';

describe('percentOf', () => {
  it('rounds to a whole percentage', () => {
    expect(percentOf(18, 40)).toBe(45);
    expect(percentOf(2, 3)).toBe(67);
  });

  it('returns null when there is nothing to divide by', () => {
    expect(percentOf(0, 0)).toBeNull();
  });
});

describe('formatDays', () => {
  it('writes one decimal place only when needed', () => {
    expect(formatDays(8.24)).toBe('8.2 days');
    expect(formatDays(3)).toBe('3 days');
    expect(formatDays(1)).toBe('1 day');
  });
});

describe('summarizeWeeks', () => {
  it('adds the weeks and averages them with one decimal place', () => {
    const weeks = [3, 5, 0, 7].map((count, index) => ({
      weekStart: `2026-11-0${index + 1}`,
      count,
    }));

    expect(summarizeWeeks(weeks)).toEqual({ total: 15, average: 3.8 });
  });

  it('handles no weeks', () => {
    expect(summarizeWeeks([])).toEqual({ total: 0, average: 0 });
  });
});

describe('buildFunnelRows', () => {
  it('compares every step with Applied', () => {
    const rows = buildFunnelRows({ applied: 40, responded: 18, interview: 9, offer: 1 });

    expect(rows.map((row) => [row.label, row.value, row.detail])).toEqual([
      ['Applied', '40', '100%'],
      ['Got an answer', '18', '45%'],
      ['Interview', '9', '23%'],
      ['Offer', '1', '3%'],
    ]);
    expect(rows[1].ratio).toBeCloseTo(0.45);
  });

  it('draws empty bars without a percentage when nothing was applied', () => {
    const rows = buildFunnelRows({ applied: 0, responded: 0, interview: 0, offer: 0 });

    expect(rows.every((row) => row.ratio === 0 && row.detail === undefined)).toBe(true);
  });
});

describe('buildStageRows', () => {
  it('keeps the waiting stages with data and fills the longest bar', () => {
    const rows = buildStageRows([
      { stage: 'saved', averageDays: 2 },
      { stage: 'applied', averageDays: 8 },
      { stage: 'interview', averageDays: null },
      { stage: 'offer', averageDays: null },
      { stage: 'rejected', averageDays: null },
    ]);

    expect(rows).toEqual([
      { label: 'Saved', value: '2 days', ratio: 0.25 },
      { label: 'Applied', value: '8 days', ratio: 1 },
    ]);
  });
});

describe('buildResumeRows', () => {
  it('names applications without a version and shows the answered count', () => {
    const rows = buildResumeRows([
      { version: 'Full stack v3', applied: 12, responded: 7, percentage: 58.3 },
      { version: null, applied: 2, responded: 0, percentage: 0 },
    ]);

    expect(rows).toEqual([
      { label: 'Full stack v3', value: '58%', ratio: 0.583, detail: '7 of 12 answered' },
      { label: 'No resume version', value: '0%', ratio: 0, detail: '0 of 2 answered' },
    ]);
  });
});
