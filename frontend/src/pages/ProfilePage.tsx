import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { useAuth } from '@/context/AuthContext';
import { ApiError, authApi, locationsApi } from '@/lib/api';
import { clearPastSearches, getPastSearches, type PastSearchEntry } from '@/lib/searchHistory';
import type { PatientProfile } from '@/types';

export function ProfilePage() {
  const { user, logout } = useAuth();
  const [profile, setProfile] = useState<PatientProfile | null>(null);
  const [savedLocations, setSavedLocations] = useState<
    Array<{ locationId: number; latitude: number; longitude: number; recordedAt: string }>
  >([]);
  const [pastSearches, setPastSearches] = useState<PastSearchEntry[]>(() => getPastSearches());
  const [error, setError] = useState<string | null>(null);
  const [loading, setLoading] = useState(true);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    Promise.all([
      authApi.getProfile(),
      locationsApi.getMine().catch(() => []),
    ])
      .then(([data, locs]) => {
        if (!cancelled) {
          setProfile(data);
          setSavedLocations(locs);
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

  const handleClearSearches = () => {
    clearPastSearches();
    setPastSearches([]);
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem', maxWidth: '720px', margin: '0 auto' }}>
      <section className="card" aria-labelledby="profile-heading">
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
              <Link to="/reservations" className="btn btn-primary">
                Active Reservations
              </Link>
              <Link to="/medicines" className="btn btn-outline">
                Search Medicines
              </Link>
              <button type="button" className="btn btn-outline" onClick={() => void logout()}>
                Log Out
              </button>
            </div>
          </div>
        )}
      </section>

      <section className="card" aria-labelledby="past-searches-heading">
        <div className="controls-row" style={{ marginBottom: '0.75rem' }}>
          <h2 id="past-searches-heading" style={{ marginBottom: 0 }}>
            Past Searches
          </h2>
          {pastSearches.length > 0 && (
            <button type="button" className="btn btn-outline" onClick={handleClearSearches}>
              Clear History
            </button>
          )}
        </div>

        {pastSearches.length === 0 ? (
          <p className="field-hint" style={{ margin: 0 }}>
            Your recent medicine searches will appear here.
          </p>
        ) : (
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.5rem' }}>
            {pastSearches.map((entry) => (
              <Link
                key={entry.term}
                to={`/medicines?query=${encodeURIComponent(entry.term)}`}
                className="chip-button"
                style={{ textDecoration: 'none' }}
              >
                {entry.term}
              </Link>
            ))}
          </div>
        )}
      </section>

      <section className="card" aria-labelledby="saved-locations-heading">
        <h2 id="saved-locations-heading">Captured Locations</h2>
        {savedLocations.length === 0 ? (
          <p className="field-hint" style={{ margin: 0 }}>
            No locations saved yet. Capture your GPS location on the Search Dashboard or Pharmacies page.
          </p>
        ) : (
          <ul className="hours-list">
            {savedLocations.slice(0, 5).map((loc) => (
              <li key={loc.locationId}>
                <span>
                  {loc.latitude.toFixed(4)}, {loc.longitude.toFixed(4)}
                </span>
                <span className="field-hint">{new Date(loc.recordedAt).toLocaleString()}</span>
              </li>
            ))}
          </ul>
        )}
      </section>
    </div>
  );
}
