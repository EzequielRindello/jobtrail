import { Check } from 'lucide-react';
import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import type { Reminder } from '../api/applicationTypes';
import { getReminders, markReminderDone } from '../api/remindersApi';
import { useToast } from '../hooks/useToast';
import { getErrorMessage } from '../utils/errorMessage';
import { describeFollowUp, localToday, splitDay } from '../utils/followUp';
import EmptyState from './states/EmptyState';
import ErrorState from './states/ErrorState';
import LoadingState from './states/LoadingState';

import '../styles/Reminders.css';

// Follow-up reminders on the Dashboard (issue #35): the pending ones, due first (today and
// overdue), then the upcoming ones. The extension shows the due ones too, with a badge.
interface UpcomingRemindersProps {
  // Tells the page how many are due (it shows "2 follow-ups due" under its title).
  onDueCountChange?: (count: number) => void;
}

function countDue(reminders: Reminder[]) {
  return reminders.filter((reminder) => reminder.isDue).length;
}

export default function UpcomingReminders({ onDueCountChange }: UpcomingRemindersProps) {
  const [reminders, setReminders] = useState<Reminder[]>([]);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState('');
  // Changes on "Try again", to load the list again.
  const [reloads, setReloads] = useState(0);
  // The reminder being marked as done, so its button cannot be pressed twice.
  const [markingId, setMarkingId] = useState<string | null>(null);
  const { showToast } = useToast();

  useEffect(() => {
    let ignore = false;

    getReminders()
      .then((loaded) => {
        if (!ignore) {
          setReminders(loaded);
          onDueCountChange?.(countDue(loaded));
        }
      })
      .catch((error) => {
        if (!ignore) {
          setError(getErrorMessage(error));
        }
      })
      .finally(() => {
        if (!ignore) {
          setLoading(false);
        }
      });

    return () => {
      ignore = true;
    };
  }, [reloads, onDueCountChange]);

  function handleRetry() {
    setError('');
    setLoading(true);
    setReloads((value) => value + 1);
  }

  async function handleDone(reminder: Reminder) {
    setMarkingId(reminder.applicationId);
    try {
      await markReminderDone(reminder.applicationId);
      const remaining = reminders.filter((item) => item.applicationId !== reminder.applicationId);
      setReminders(remaining);
      onDueCountChange?.(countDue(remaining));
      showToast({ kind: 'success', message: `Follow-up with ${reminder.company} done.` });
    } catch (error) {
      showToast({ kind: 'error', message: getErrorMessage(error) });
    } finally {
      setMarkingId(null);
    }
  }

  // The API sends them soonest first, so each group keeps that order.
  const today = localToday();
  const due = reminders.filter((reminder) => reminder.isDue);
  const upcoming = reminders.filter((reminder) => !reminder.isDue);

  function renderItem(reminder: Reminder) {
    const { date, month } = splitDay(reminder.followUpOn);
    const label = describeFollowUp(reminder.followUpOn, today);
    const marking = markingId === reminder.applicationId;

    return (
      <li key={reminder.applicationId} className={`followup followup-${label.tone}`}>
        <span className="followup-date" aria-hidden="true">
          <span className="followup-date-day">{date}</span>
          <span className="followup-date-month">{month}</span>
        </span>
        <div className="followup-text">
          <Link to={`/applications/${reminder.applicationId}`}>{reminder.company}</Link>
          <span className="followup-title">{reminder.title}</span>
          <span className="followup-when">{label.text}</span>
        </div>
        <button
          type="button"
          className="followup-done"
          aria-label={`Mark the follow-up with ${reminder.company} as done`}
          title="Mark as done"
          disabled={marking}
          onClick={() => handleDone(reminder)}
        >
          <Check size={18} aria-hidden="true" />
        </button>
      </li>
    );
  }

  function renderGroup(title: string, items: Reminder[]) {
    if (items.length === 0) {
      return null;
    }

    return (
      <div className="followups-group">
        <h3>{title}</h3>
        <ul>{items.map(renderItem)}</ul>
      </div>
    );
  }

  function renderContent() {
    if (loading) {
      return <LoadingState message="Loading your follow-ups..." />;
    }

    if (error) {
      return <ErrorState message={error} onRetry={handleRetry} />;
    }

    if (reminders.length === 0) {
      return (
        <EmptyState
          title="No follow-ups planned"
          message="Set a follow-up date when you add an application or on its details page."
        />
      );
    }

    return (
      <>
        {renderGroup('Due', due)}
        {renderGroup('Upcoming', upcoming)}
      </>
    );
  }

  return (
    <section className="dashboard-panel followups" aria-labelledby="followups-title">
      <div className="dashboard-panel-header">
        <h2 id="followups-title">Follow-ups</h2>
        <Link to="/kanban" className="dashboard-panel-link">
          Open board
        </Link>
      </div>
      {renderContent()}
    </section>
  );
}
