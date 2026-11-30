import '../../styles/States.css';

interface LoadingStateProps {
  message?: string;
}

// Shown while a page or a block waits for its data. role="status" makes screen readers announce it.
export default function LoadingState({ message = 'Loading...' }: LoadingStateProps) {
  return (
    <div className="state state-loading" role="status">
      <span className="state-spinner" aria-hidden="true" />
      <p>{message}</p>
    </div>
  );
}
