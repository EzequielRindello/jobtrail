import '../../styles/States.css';

interface EmptyStateProps {
  title: string;
  message?: string;
  // The next step, usually a button (for example "Add application" or "Clear filters").
  children?: React.ReactNode;
}

// Shown instead of a blank area when there is nothing to list.
export default function EmptyState({ title, message, children }: EmptyStateProps) {
  return (
    <div className="state state-empty">
      <p className="state-title">{title}</p>
      {message && <p>{message}</p>}
      {children && <div className="state-actions">{children}</div>}
    </div>
  );
}
