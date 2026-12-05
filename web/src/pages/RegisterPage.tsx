import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { register } from '../api/authApi';
import { wakeServer } from '../api/client';
import ServerWakeNotice from '../components/ServerWakeNotice';
import { useToast } from '../hooks/useToast';
import '../styles/AuthPages.css';
import { setToken } from '../utils/authSession';
import { validateEmail, validatePassword } from '../utils/authValidation';
import { getErrorMessage } from '../utils/errorMessage';

export default function RegisterPage() {
  const navigate = useNavigate();
  const [error, setError] = useState('');
  // True while the request runs, so the form cannot be sent twice.
  const [submitting, setSubmitting] = useState(false);
  const { showToast } = useToast();

  // Wakes the API while the user types, so the request below rarely has to wait for it.
  useEffect(() => {
    wakeServer();
  }, []);

  async function handleSubmit(event: React.SubmitEvent<HTMLFormElement>) {
    event.preventDefault();
    setError('');

    const form = new FormData(event.currentTarget);
    const displayName = String(form.get('displayName'));
    const email = String(form.get('email'));
    const password = String(form.get('password'));
    const confirmPassword = String(form.get('confirmPassword'));

    if (!validateEmail(email)) {
      setError('Enter a valid email.');
      return;
    }

    if (!validatePassword(password)) {
      setError('The password must have at least 8 characters.');
      return;
    }

    if (password !== confirmPassword) {
      setError('Passwords do not match.');
      return;
    }

    setSubmitting(true);
    try {
      const result = await register({ displayName, email, password });
      setToken(result.token, result.expiresAt);
      showToast({ kind: 'success', message: 'Your account is ready. Welcome to JobTrail!' });
      navigate('/dashboard', { replace: true });
    } catch (error) {
      setError(getErrorMessage(error));
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="auth-page">
      <div className="auth-container">
        <div className="auth-content">
          <p className="auth-eyebrow">GET STARTED</p>
          <h1>Create your account</h1>

          <form className="auth-form" onSubmit={handleSubmit}>
            <label htmlFor="register-name">Display name</label>
            <input
              id="register-name"
              name="displayName"
              type="text"
              placeholder="Enter your name"
              autoComplete="name"
              maxLength={100}
              required
            />

            <label htmlFor="register-email">Email</label>
            <input
              id="register-email"
              name="email"
              type="email"
              placeholder="Enter your email"
              autoComplete="email"
              required
            />

            <label htmlFor="register-password">Password</label>
            <input
              id="register-password"
              name="password"
              type="password"
              placeholder="Create a password"
              autoComplete="new-password"
              required
            />

            <label htmlFor="register-confirm-password">Confirm password</label>
            <input
              id="register-confirm-password"
              name="confirmPassword"
              type="password"
              placeholder="Confirm your password"
              autoComplete="new-password"
              required
            />

            {error && (
              <p className="auth-error" role="alert">
                {error}
              </p>
            )}

            <button type="submit" disabled={submitting}>
              {submitting && <span className="auth-button-spinner" aria-hidden="true" />}
              {submitting ? 'Creating account...' : 'Create Account'}
            </button>

            {submitting && <ServerWakeNotice />}

            <p className="auth-switch">
              Already have an account? <Link to="/login">Log in</Link>
            </p>
          </form>
        </div>

        <div className="auth-visual">
          <img
            src="/images/login-illustration.png"
            alt="Laptop showing a job application tracker"
          />
        </div>
      </div>
    </div>
  );
}
