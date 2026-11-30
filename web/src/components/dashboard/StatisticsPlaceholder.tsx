// A reserved place on the Dashboard for one of the statistics of issue #40 (Vera). It says what
// will be shown there and draws a faint outline of it, with no numbers, so it never passes for
// real data. Each one is replaced by its chart when #40 lands.

type PlaceholderShape = 'weekly' | 'rate' | 'stages';

interface StatisticsPlaceholderProps {
  title: string;
  description: string;
  shape: PlaceholderShape;
}

// How many bars each outline draws (their sizes are in Dashboard.css).
const BAR_COUNT: Record<PlaceholderShape, number> = { weekly: 8, stages: 4, rate: 0 };

function renderShape(shape: PlaceholderShape) {
  if (shape === 'rate') {
    return <p className="placeholder-number">%</p>;
  }

  const bars = Array.from({ length: BAR_COUNT[shape] }, (_, index) => <span key={index} />);
  return (
    <div className={shape === 'weekly' ? 'placeholder-columns' : 'placeholder-rows'}>{bars}</div>
  );
}

export default function StatisticsPlaceholder({
  title,
  description,
  shape,
}: StatisticsPlaceholderProps) {
  return (
    <section className={`dashboard-panel placeholder placeholder-${shape}`}>
      <div className="dashboard-panel-header">
        <h2>{title}</h2>
        <span className="placeholder-tag">Coming soon</span>
      </div>
      <p className="placeholder-description">{description}</p>
      <div className="placeholder-shape" aria-hidden="true">
        {renderShape(shape)}
      </div>
    </section>
  );
}
