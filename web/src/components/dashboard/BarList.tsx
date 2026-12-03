import type { BarRow } from '../../utils/statistics';

interface BarListProps {
  label: string;
  rows: BarRow[];
}

// A list of horizontal bars made with plain HTML: label and value on top, the bar below. The numbers
// are written as text, so the bars are decoration for screen readers.
export default function BarList({ label, rows }: BarListProps) {
  function renderRow(row: BarRow) {
    return (
      <li key={row.label} className="bar-list-row">
        <div className="bar-list-text">
          <span className="bar-list-label">{row.label}</span>
          <span className="bar-list-value">
            {row.value}
            {row.detail && <span className="bar-list-detail">{row.detail}</span>}
          </span>
        </div>
        <div className="bar-list-track" aria-hidden="true">
          {/* The width is the only runtime value, so it is the one inline style. */}
          <div className="bar-list-fill" style={{ width: `${Math.max(row.ratio, 0) * 100}%` }} />
        </div>
      </li>
    );
  }

  return (
    <ul className="bar-list" aria-label={label}>
      {rows.map(renderRow)}
    </ul>
  );
}
