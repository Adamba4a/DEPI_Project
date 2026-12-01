import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { MedicineSearchBar } from '@/components/medicine/MedicineSearchBar';
import { useAuth } from '@/context/AuthContext';
import { shortagesApi } from '@/lib/api';
import type { ShortageAlert } from '@/types';

const QUICK_SEARCHES = ['Panadol', 'Paracetamol', 'Brufen', 'Ibuprofen', 'Amoclan', 'Glucophage'] as const;

export function DashboardPage() {
  const { user, isAuthenticated } = useAuth();
  const navigate = useNavigate();
  const [shortages, setShortages] = useState<ShortageAlert[]>([]);

  useEffect(() => {
    let cancelled = false;
    shortagesApi
      .getActive()
      .then((items) => {
        if (!cancelled) setShortages(items);
      })
      .catch(() => {
        // Non-blocking dashboard alert strip
      });
    return () => {
      cancelled = true;
    };
  }, []);

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      <section className="card">
        <h1>
          {isAuthenticated
            ? `Welcome, ${user?.name || user?.username}`
            : 'Find Your Medicine Nearby'}
        </h1>
        <p className="field-hint" style={{ fontSize: '1.05rem', marginBottom: '1.25rem' }}>
          Search by proprietary brand name or active pharmaceutical ingredient to compare prices, check open hours,
          reserve stock, and discover safe alternatives.
        </p>

        <div className="surface-blue">
          <MedicineSearchBar />

          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.5rem', marginTop: '1rem', alignItems: 'center' }}>
            <span className="field-hint" style={{ fontWeight: 600 }}>
              Quick examples:
            </span>
            {QUICK_SEARCHES.map((term) => (
              <button
                key={term}
                type="button"
                className="chip-button"
                onClick={() => navigate(`/medicines?query=${encodeURIComponent(term)}`)}
              >
                {term}
              </button>
            ))}
          </div>
        </div>
      </section>

      {shortages.length > 0 && (
        <section className="card" aria-labelledby="shortages-heading">
          <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.5rem' }}>
            <h2 id="shortages-heading" style={{ marginBottom: 0 }}>
              Active Medicine Shortage Alerts
            </h2>
            <span className="status-badge status-stale">⏱ Shortage monitoring active</span>
          </div>
          <p className="field-hint" style={{ marginTop: '0.35rem' }}>
            Check equivalent in-stock alternatives or join a closer-pharmacy waitlist on these medications:
          </p>
          <div className="results-grid">
            {shortages.map((s) => (
              <div key={s.shortageId} className="surface-blue">
                <div style={{ display: 'flex', justifyContent: 'space-between', gap: '0.5rem', alignItems: 'center' }}>
                  <strong>
                    {s.medicineName} {s.brandName ? `(${s.brandName})` : ''}
                  </strong>
                  <span className="status-badge status-unavailable">{s.severity ?? 'Alert'}</span>
                </div>
                <p className="field-hint" style={{ margin: '0.35rem 0 0.75rem' }}>
                  {s.ingredientName ? `Active ingredient: ${s.ingredientName}` : 'Shortage detected'}
                </p>
                <Link to={`/medicines/${s.medicineId}`} className="btn btn-outline">
                  View Alternatives &amp; Waitlist
                </Link>
              </div>
            ))}
          </div>
        </section>
      )}

      <div className="dashboard-grid">
        <section className="card">
          <h2>Browse Pharmacies Near You</h2>
          <p className="field-hint">
            View pharmacies sorted from closest to furthest with real-time &ldquo;Open Now&rdquo; and &ldquo;Closed&rdquo;
            badges.
          </p>
          <Link to="/pharmacies" className="btn btn-primary">
            Explore Nearby Pharmacies
          </Link>
        </section>

        <section className="card">
          <h2>{isAuthenticated ? 'Your Active Session' : 'Patient Account'}</h2>
          {isAuthenticated ? (
            <>
              <p className="field-hint">
                Signed in as <strong>{user?.username}</strong>. Access your reservations, waitlists, or encrypted profile.
              </p>
              <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
                <Link to="/reservations" className="btn btn-primary">
                  My Reservations
                </Link>
                <Link to="/profile" className="btn btn-outline">
                  Patient Profile
                </Link>
              </div>
            </>
          ) : (
            <>
              <p className="field-hint">
                Sign in or create an account to reserve medicines, join waitlists, and submit pharmacy reports.
              </p>
              <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
                <Link to="/login" className="btn btn-primary">
                  Log In
                </Link>
                <Link to="/register" className="btn btn-outline">
                  Create Account
                </Link>
              </div>
            </>
          )}
        </section>
      </div>
    </div>
  );
}
