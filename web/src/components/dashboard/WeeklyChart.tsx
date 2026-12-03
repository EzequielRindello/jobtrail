import {
  Bar,
  BarChart,
  CartesianGrid,
  Cell,
  ReferenceLine,
  ResponsiveContainer,
  Tooltip,
  XAxis,
  YAxis,
} from 'recharts';

import type { WeekCount } from '../../api/statisticsTypes';
import { formatDay } from '../../utils/formatDay';

interface WeeklyChartProps {
  weeks: WeekCount[];
  average: number;
}

// "Oct 12" for the axis.
function formatWeek(day: string) {
  return formatDay(day).split(',')[0];
}

// Tooltip title: "Week of Nov 23, 2026", or "This week" for the last bar, which is still going.
function formatTooltipLabel(label: unknown, lastWeek: string) {
  if (typeof label !== 'string') {
    return '';
  }

  return label === lastWeek ? 'This week (so far)' : `Week of ${formatDay(label)}`;
}

// Applications sent in each of the last 8 weeks, with a dashed line at the weekly average. The
// current week is lighter because it is not over yet.
export default function WeeklyChart({ weeks, average }: WeeklyChartProps) {
  const lastWeek = weeks[weeks.length - 1]?.weekStart ?? '';

  // Whole-number ticks: at least 0 to 4, so one or two applications do not fill the chart.
  const maxCount = Math.max(4, ...weeks.map((week) => week.count));
  const step = Math.ceil(maxCount / 4);
  const ticks = Array.from({ length: 5 }, (_, index) => index * step);

  function renderCell(week: WeekCount) {
    const fill = week.weekStart === lastWeek ? 'var(--stats-bar-partial)' : 'var(--stats-bar)';
    return <Cell key={week.weekStart} fill={fill} />;
  }

  return (
    <ResponsiveContainer width="100%" height="100%" minHeight={200}>
      <BarChart
        data={weeks}
        barCategoryGap="28%"
        margin={{ top: 16, right: 8, bottom: 0, left: 0 }}
      >
        <CartesianGrid stroke="var(--jt-border)" strokeOpacity={0.6} vertical={false} />

        <XAxis
          dataKey="weekStart"
          tickFormatter={formatWeek}
          tickLine={false}
          axisLine={false}
          tickMargin={8}
        />

        <YAxis
          allowDecimals={false}
          tickLine={false}
          axisLine={false}
          width={32}
          tickMargin={6}
          ticks={ticks}
          domain={[0, step * 4]}
          interval={0}
        />

        <Tooltip
          cursor={{ fill: 'var(--stats-cursor)' }}
          labelFormatter={(label) => formatTooltipLabel(label, lastWeek)}
        />

        {average > 0 && (
          <ReferenceLine
            y={average}
            stroke="var(--jt-muted)"
            strokeDasharray="4 4"
            label={{
              value: `avg ${average}`,
              position: 'insideTopRight',
              className: 'stats-avg-label',
            }}
          />
        )}

        <Bar dataKey="count" name="Applications" radius={[4, 4, 0, 0]} maxBarSize={48}>
          {weeks.map(renderCell)}
        </Bar>
      </BarChart>
    </ResponsiveContainer>
  );
}
