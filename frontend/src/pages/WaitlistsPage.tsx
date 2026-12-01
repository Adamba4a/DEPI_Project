import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { ApiError, waitlistsApi } from '@/lib/api';
import type { WaitlistItem, WaitlistNotification } from '@/types';

export function WaitlistsPage() {
  const [waitlists, setWaitlists] = useState<WaitlistItem[]>([]);
  const [notifications, setNotifications] = useState<WaitlistNotification[]>([]);
  const [loading, setLoading] = useState(true);
  const [removingId, setRemovingId] = useState<number | null>(null);
  const [error, setError] = useState<string | null>(null);

  const loadData = async () => {
    const [wl, notifs] = await Promise.all([
      waitlistsApi.getMine(),
      waitlistsApi.getNotifications(),
    ]);
    setWaitlists(wl);
    setNotifications(notifs);
  };

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    loadData()
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.message : 'Unable to load waitlist.');
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, []);

  const handleRemove = async (waitlistId: number) => {
    setRemovingId(waitlistId);
    setError(null);
    try {
      await waitlistsApi.remove(waitlistId);
      await loadData();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not remove waitlist entry.');
    } finally {
      setRemovingId(null);
    }
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      <section className="card">
        <div className="controls-row">
          <div>
            <h1>Out-of-Stock Waitlist &amp; Alerts</h1>
            <p className="field-hint" style={{ marginBottom: 0 }}>
              Periodic inventory checks match restocked pharmacies inside your chosen radius.
            </p>
          </div>
          <button
            type="button"
            className="btn btn-outline"
            onClick={() => void loadData()}
          >
            Refresh Inventory Matches
          </button>
        </div>
      </section>

      {error && (
        <div className="alert alert-error" role="alert">
          {error}
        </div>
      )}

      {notifications.length > 0 && (
        <section className="card" aria-labelledby="notifications-heading">
          <h2 id="notifications-heading">In-Stock Notifications Ready to Reserve</h2>
          <div style={{ display: 'flex', flexDirection: 'column', gap: '0.75rem' }}>
            {notifications.map((n) => (
              <div
                key={n.notificationId}
                className="alert alert-success"
                style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center', flexWrap: 'wrap', gap: '0.75rem' }}
              >
                <div>
                  <strong>{n.message}</strong>
                </div>
                <Link to={n.reservationDeepLink} className="btn btn-primary">
                  Reserve Now &rarr;
                </Link>
              </div>
            ))}
          </div>
        </section>
      )}

      {loading ? (
        <div className="card">
          <p className="field-hint" style={{ margin: 0 }}>
            Checking active waitlist requests...
          </p>
        </div>
      ) : waitlists.length === 0 ? (
        <div className="card">
          <p style={{ marginBottom: '1rem' }}>
            You are not watching any medications yet. Open any medicine and click &ldquo;Notify me when available
            closer&rdquo;.
          </p>
          <Link to="/medicines" className="btn btn-primary">
            Browse Medicines
          </Link>
        </div>
      ) : (
        <div className="results-grid">
          {waitlists.map((w) => (
            <article key={w.waitlistId} className="card">
              <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '0.5rem' }}>
                <div>
                  <h2 style={{ marginBottom: '0.2rem' }}>{w.medicineName}</h2>
                  <p className="field-hint" style={{ margin: 0 }}>
                    Radius: <strong>{w.maxRadiusMiles ?? 5} miles</strong> · Saved{' '}
                    {new Date(w.createdAt).toLocaleDateString()}
                  </p>
                </div>
                <span className={`status-badge ${w.matches.length > 0 ? 'status-available' : 'status-stale'}`}>
                  {w.matches.length > 0 ? `✓ ${w.matches.length} Match(es)` : '⏱ Watching'}
                </span>
              </div>

              {w.matches.length > 0 && (
                <div className="surface-blue" style={{ marginTop: '0.75rem' }}>
                  {w.matches.map((m) => (
                    <div
                      key={m.listingId}
                      style={{
                        display: 'flex',
                        justifyContent: 'space-between',
                        alignItems: 'center',
                        gap: '0.5rem',
                        padding: '0.35rem 0',
                      }}
                    >
                      <div>
                        <strong>{m.pharmacyName}</strong> ({m.distanceMiles ?? '?'} mi) · EGP {m.price.toFixed(2)}
                      </div>
                      <Link to={m.reservationDeepLink} className="btn btn-primary">
                        Reserve
                      </Link>
                    </div>
                  ))}
                </div>
              )}

              <div style={{ display: 'flex', gap: '0.6rem', marginTop: '1rem', flexWrap: 'wrap' }}>
                <Link to={`/medicines/${w.medicineId}`} className="btn btn-outline">
                  View Medicine
                </Link>
                <button
                  type="button"
                  className="btn btn-outline"
                  disabled={removingId === w.waitlistId}
                  onClick={() => handleRemove(w.waitlistId)}
                >
                  {removingId === w.waitlistId ? 'Removing...' : 'Remove Watch'}
                </button>
              </div>
            </article>
          ))}
        </div>
      )}
    </div>
  );
}
