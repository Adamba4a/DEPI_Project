import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '@/context/AuthContext';
import { ApiError, authApi } from '@/lib/api';
import type { PatientProfile } from '@/types';

export function ProfilePage() {
  const { user, logout } = useAuth();
  const [profile, setProfile] = useState<PatientProfile | null>(null);
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    authApi
      .getProfile()
      .then((data) => {
        if (!cancelled) {
          setProfile(data);
          setError(null);
        }
      })
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.message : 'Could not load profile.');
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, []);

  return (
    <section className="card auth-card" aria-labelledby="profile-heading">
      <h1 id="profile-heading">Patient Profile</h1>

      {loading && <p className="field-hint">Loading your encrypted profile...</p>}

      {error && (
        <div className="alert alert-error" role="alert">
          {error}
        </div>
      )}

      {!loading && !error && profile && (
        <div style={{ display: 'flex', flexDirection: 'column', gap: '1rem' }}>
          <div className="surface-blue">
            <p style={{ margin: '0 0 0.5rem' }}>
              <strong>Name:</strong> {profile.name}
            </p>
            <p style={{ margin: '0 0 0.5rem' }}>
              <strong>Email / Username:</strong> {profile.username}
            </p>
            <p style={{ margin: '0 0 0.5rem' }}>
              <strong>Age:</strong> {profile.age ?? 'Not specified'}
            </p>
            <p style={{ margin: 0 }}>
              <strong>Chronic Diseases:</strong>{' '}
              {profile.chronicDiseases ? profile.chronicDiseases : 'None listed (optional)'}
            </p>
          </div>

          <p className="field-hint" style={{ margin: 0 }}>
            Session expires: {user?.expiresAt ? new Date(user.expiresAt).toLocaleString() : 'Active'}
          </p>

          <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
            <Link to="/medicines" className="btn btn-primary">
              Search Medicines
            </Link>
            <button type="button" className="btn btn-outline" onClick={() => void logout()}>
              Log Out
            </button>
          </div>
        </div>
      )}
    </section>
  );
}
