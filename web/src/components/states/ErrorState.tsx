import '../../styles/States.css';

interface ErrorStateProps {
  // Already readable: pass it through getErrorMessage.
  message: string;
  // Loads the data again. Without it there is no "Try again" button.
  onRetry?: () => void;
  // Extra actions next to "Try again" (for example a link back to the board).
  children?: React.ReactNode;
}

// Shown when the data of a page or a block could not be loaded. role="alert" makes screen
// readers announce it at once.
export default function ErrorState({ message, onRetry, children }: ErrorStateProps) {
  return (
    <div className="state state-error" role="alert">
      <p className="state-title">We could not load this.</p>
      <p>{message}</p>
      {(onRetry || children) && (
        <div className="state-actions">
          {onRetry && (
            <button type="button" className="state-secondary" onClick={onRetry}>
              Try again
            </button>
          )}
          {children}
        </div>
      )}
    </div>
  );
}
