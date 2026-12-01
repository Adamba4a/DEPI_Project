import { useState, type FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { useAuth } from '@/context/AuthContext';
import { ApiError, authApi } from '@/lib/api';

const CHRONIC_DISEASE_OPTIONS = [
  'Diabetes',
  'Hypertension',
  'Asthma',
  'Heart Disease',
  'Thyroid Disorder',
  'Kidney Disease',
] as const;

interface FormErrors {
  name?: string;
  age?: string;
  username?: string;
  password?: string;
}

export function RegisterPage() {
  const navigate = useNavigate();
  const { loginWithAuthResponse } = useAuth();

  const [name, setName] = useState('');
  const [age, setAge] = useState('');
  const [username, setUsername] = useState('');
  const [password, setPassword] = useState('');
  const [showPassword, setShowPassword] = useState(false);

  const [selectedConditions, setSelectedConditions] = useState<string[]>([]);
  const [otherConditions, setOtherConditions] = useState('');

  const [fieldErrors, setFieldErrors] = useState<FormErrors>({});
  const [serverError, setServerError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  const toggleCondition = (condition: string) => {
    setSelectedConditions((prev) =>
      prev.includes(condition) ? prev.filter((item) => item !== condition) : [...prev, condition]
    );
  };

  const validate = (): FormErrors => {
    const errors: FormErrors = {};
    if (name.trim().length < 2) {
      errors.name = 'Please enter your full name (at least 2 characters).';
    }

    const parsedAge = Number(age);
    if (!age.trim() || !Number.isInteger(parsedAge) || parsedAge < 1 || parsedAge > 130) {
      errors.age = 'Please enter a valid age between 1 and 130.';
    }

    if (username.trim().length < 3) {
      errors.username = 'Please enter a valid email address or username (at least 3 characters).';
    }

    if (password.length < 8) {
      errors.password = 'Password must be at least 8 characters long.';
    }

    return errors;
  };

  const buildChronicDiseasesPayload = (): string | null => {
    const entries = [...selectedConditions];
    const extra = otherConditions.trim();
    if (extra) {
      entries.push(extra);
    }
    return entries.length > 0 ? entries.join(', ') : null;
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setServerError(null);

    const errors = validate();
    setFieldErrors(errors);
    if (Object.keys(errors).length > 0) {
      return;
    }

    setIsSubmitting(true);
    try {
      const auth = await authApi.register({
        name: name.trim(),
        age: Number(age),
        username: username.trim(),
        password,
        chronicDiseases: buildChronicDiseasesPayload(),
      });

      // User Story 1: auto-login and redirect to main search dashboard
      loginWithAuthResponse(auth);
      navigate('/', { replace: true });
    } catch (err) {
      if (err instanceof ApiError) {
        setServerError(err.message);
      } else {
        setServerError('Unable to reach the server. Please try again in a moment.');
      }
    } finally {
      setIsSubmitting(false);
    }
  };

  return (
    <section className="card auth-card" aria-labelledby="register-heading">
      <h1 id="register-heading">Create Patient Account</h1>
      <p className="field-hint" style={{ marginBottom: '1.25rem' }}>
        Register to search nearby pharmacies, track shortages, and reserve medications.
      </p>

      {serverError && (
        <div className="alert alert-error" role="alert" style={{ marginBottom: '1rem' }}>
          {serverError}
        </div>
      )}

      <form className="form-grid" onSubmit={handleSubmit} noValidate>
        <div className="form-row-2">
          <div className="field-group">
            <label htmlFor="register-name" className="field-label">
              Full Name <span className="required-mark" aria-hidden="true">*</span>
            </label>
            <input
              id="register-name"
              name="name"
              type="text"
              className="input-control"
              value={name}
              onChange={(e) => setName(e.target.value)}
              placeholder="e.g., Sara Ahmed"
              autoComplete="name"
              required
              aria-required="true"
              aria-invalid={Boolean(fieldErrors.name)}
              aria-describedby={fieldErrors.name ? 'register-name-error' : undefined}
            />
            {fieldErrors.name && (
              <p id="register-name-error" className="field-error">
                {fieldErrors.name}
              </p>
            )}
          </div>

          <div className="field-group">
            <label htmlFor="register-age" className="field-label">
              Age <span className="required-mark" aria-hidden="true">*</span>
            </label>
            <input
              id="register-age"
              name="age"
              type="number"
              min={1}
              max={130}
              className="input-control"
              value={age}
              onChange={(e) => setAge(e.target.value)}
              placeholder="e.g., 32"
              required
              aria-required="true"
              aria-invalid={Boolean(fieldErrors.age)}
              aria-describedby={fieldErrors.age ? 'register-age-error' : undefined}
            />
            {fieldErrors.age && (
              <p id="register-age-error" className="field-error">
                {fieldErrors.age}
              </p>
            )}
          </div>
        </div>

        <div className="field-group">
          <label htmlFor="register-username" className="field-label">
            Email or Username <span className="required-mark" aria-hidden="true">*</span>
          </label>
          <input
            id="register-username"
            name="username"
            type="text"
            className="input-control"
            value={username}
            onChange={(e) => setUsername(e.target.value)}
            placeholder="sara@example.com or sara_ahmed"
            autoComplete="username"
            required
            aria-required="true"
            aria-invalid={Boolean(fieldErrors.username)}
            aria-describedby={fieldErrors.username ? 'register-username-error' : undefined}
          />
          {fieldErrors.username && (
            <p id="register-username-error" className="field-error">
              {fieldErrors.username}
            </p>
          )}
        </div>

        <div className="field-group">
          <label htmlFor="register-password" className="field-label">
            Password <span className="required-mark" aria-hidden="true">*</span>
          </label>
          <div style={{ display: 'flex', gap: '0.5rem' }}>
            <input
              id="register-password"
              name="password"
              type={showPassword ? 'text' : 'password'}
              className="input-control"
              value={password}
              onChange={(e) => setPassword(e.target.value)}
              placeholder="At least 8 characters"
              autoComplete="new-password"
              required
              aria-required="true"
              aria-invalid={Boolean(fieldErrors.password)}
              aria-describedby={fieldErrors.password ? 'register-password-error' : 'register-password-hint'}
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
          {fieldErrors.password ? (
            <p id="register-password-error" className="field-error">
              {fieldErrors.password}
            </p>
          ) : (
            <p id="register-password-hint" className="field-hint">
              Stored salted and hashed — never saved in plain text.
            </p>
          )}
        </div>

        <div className="surface-blue field-group">
          <div className="field-label">
            <span>Chronic Diseases</span>
            <span className="optional-badge">Optional</span>
          </div>
          <p className="field-hint">
            Select any that apply or skip this section completely. Health information is encrypted at rest.
          </p>

          <div className="chip-group" role="group" aria-label="Optional chronic conditions">
            {CHRONIC_DISEASE_OPTIONS.map((condition) => {
              const selected = selectedConditions.includes(condition);
              return (
                <button
                  key={condition}
                  type="button"
                  className="chip-button"
                  aria-pressed={selected}
                  onClick={() => toggleCondition(condition)}
                >
                  {selected ? `✓ ${condition}` : condition}
                </button>
              );
            })}
          </div>

          <label htmlFor="register-chronic-other" className="field-label" style={{ marginTop: '0.35rem' }}>
            Other condition(s) <span className="optional-badge">Optional</span>
          </label>
          <input
            id="register-chronic-other"
            name="chronicDiseasesOther"
            type="text"
            className="input-control"
            value={otherConditions}
            onChange={(e) => setOtherConditions(e.target.value)}
            placeholder="Optional — leave blank if none"
          />
        </div>

        <button type="submit" className="btn btn-primary" disabled={isSubmitting}>
          {isSubmitting ? 'Creating your account...' : 'Create Account & Continue'}
        </button>

        <p className="field-hint" style={{ textAlign: 'center' }}>
          Already have an account? <Link to="/login">Log in here</Link>
        </p>
      </form>
    </section>
  );
}
