import { useState, type FormEvent } from 'react';
import { Link, useLocation, useNavigate } from 'react-router-dom';
import { useAuth } from '@/context/AuthContext';
import { ApiError, authApi } from '@/lib/api';

interface LoginLocationState {
  from?: string;
}

export function LoginPage() {
  const navigate = useNavigate();
  const location = useLocation();
  const { loginWithAuthResponse } = useAuth();

  const state = location.state as LoginLocationState | null;
  const redirectTo = state?.from || '/';

  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);
  const [errorMessage, setErrorMessage] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setErrorMessage(null);

    if (!username.trim() || !password) {
      setErrorMessage('Please enter both your email/username and password.');
      return;
    }

    setIsSubmitting(true);
    try {
      const auth = await authApi.login({
        username: username.trim(),
        password,
      });
      loginWithAuthResponse(auth);
      navigate(redirectTo, { replace: true });
    } catch (err) {
      if (err instanceof ApiError && err.status === 401) {
        // Generic secure message to prevent account enumeration
        setErrorMessage('Invalid credentials provided.');
      } else if (err instanceof ApiError) {
        setErrorMessage(err.message);
      } else {
        setErrorMessage('Unable to reach the server. Please try again.');
      }
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <section className="card auth-card" aria-labelledby="login-heading">
      <h1 id="login-heading">Patient Log In</h1>
      <p className="field-hint" style={{ marginBottom: '1.25rem' }}>
        Sign in with your registered email address or username to access your profile and reservations.
      </p>

      {errorMessage && (
        <div className="alert alert-error" role="alert" style={{ marginBottom: '1rem' }}>
          {errorMessage}
        </div>
      )}

      <form className="form-grid" onSubmit={handleSubmit} noValidate>
        <div className="field-group">
          <label htmlFor="login-username" className="field-label">
            Email or Username <span className="required-mark" aria-hidden="true">*</span>
          </label>
          <input
            id="login-username"
            name="username"
            type="text"
            className="input-control"
            value={username}
            onChange={(e) => setUsername(e.target.value)}
            placeholder="ahmed.test@medicinefinder.local or username"
            autoComplete="username"
            required
          />
        </div>

        <div className="field-group">
          <label htmlFor="login-password" className="field-label">
            Password <span className="required-mark" aria-hidden="true">*</span>
          </label>
          <div style={{ display: 'flex', gap: '0.5rem' }}>
            <input
              id="login-password"
              name="password"
              type={showPassword ? 'text' : 'password'}
              className="input-control"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              placeholder="Enter your password"
              autoComplete="current-password"
              required
            />
            <button
              type="button"
              className="btn btn-outline"
              onClick={() => setShowPassword((prev) => !prev)}
              aria-label={showPassword ? 'Hide password' : 'Show password'}
            >
              {showPassword ? 'Hide' : 'Show'}
            </button>
          </div>
        </div>

        <button type="submit" className="btn btn-primary" disabled={isSubmitting}>
          {isSubmitting ? 'Signing in...' : 'Log In'}
        </button>

        <p className="field-hint" style={{ textAlign: 'center' }}>
          New to Medicine Finder? <Link to="/register">Create a patient account</Link>
        </p>
      </form>
    </section>
  );
}
