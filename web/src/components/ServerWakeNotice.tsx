import { Coffee } from 'lucide-react';
import { useEffect, useState } from 'react';

// A warm API answers in well under a second, so a request still running after this is a sleeping server.
export const WAKE_NOTICE_DELAY_MS = 3000;

// The deployed API sleeps after 15 minutes without requests (Render free plan) and needs up to a minute to
// start again. Render it while a login or sign-up request runs: if the request is still going after a few
// seconds, it explains the wait instead of leaving the button spinning with no reason. Fast requests never
// show it, and it disappears with the request because the page stops rendering it.
export default function ServerWakeNotice() {
  const [visible, setVisible] = useState(false);

  useEffect(() => {
    const timer = setTimeout(() => setVisible(true), WAKE_NOTICE_DELAY_MS);
    return () => clearTimeout(timer);
  }, []);

  // The live region exists from the start (empty), so screen readers announce the text when it appears.
  return (
    <div className={visible ? 'wake-notice' : undefined} role="status">
      {visible && (
        <>
          <p className="wake-notice-title">
            <Coffee size={18} aria-hidden="true" />
            Waking up the server
          </p>
          <div className="wake-notice-bar" aria-hidden="true">
            <span />
          </div>
          <p className="wake-notice-text">
            The free server sleeps when nobody uses it, so the first request can take up to a
            minute. Hang tight, you will be in as soon as it is up.
          </p>
        </>
      )}
    </div>
  );
}
