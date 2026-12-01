import { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { ApiError, listingsApi, reservationsApi } from '@/lib/api';
import type { ListingSummary, ReservationItem } from '@/types';

export function ReservationsPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const deepLinkListingId = Number(searchParams.get('listingId') ?? '');

  const [pendingListing, setPendingListing] = useState<ListingSummary | null>(null);
  const [reservations, setReservations] = useState<ReservationItem[]>([]);
  const [loading, setLoading] = useState(true);
  const [confirming, setConfirming] = useState(false);
  const [cancellingId, setCancellingId] = useState<number | null>(null);
  const [feedback, setFeedback] = useState<string | null>(null);
  const [error, setError] = useState<string | null>(null);

  const loadReservations = async () => {
    const list = await reservationsApi.getMine();
    setReservations(list);
  };

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    setError(null);

    Promise.all([
      reservationsApi.getMine(),
      Number.isInteger(deepLinkListingId) && deepLinkListingId > 0
        ? listingsApi.getById(deepLinkListingId).catch(() => null)
        : Promise.resolve(null),
    ])
      .then(([mine, listing]) => {
        if (!cancelled) {
          setReservations(mine);
          setPendingListing(listing);
        }
      })
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.message : 'Unable to load reservations.');
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [deepLinkListingId]);

  const confirmDeepLinkReservation = async () => {
    if (!pendingListing) return;
    setConfirming(true);
    setError(null);
    setFeedback(null);

    try {
      const created = await reservationsApi.create(pendingListing.listingId);
      setFeedback(`Reservation #${created.reservationId} confirmed at ${created.pharmacyName}.`);
      setPendingListing(null);
      setSearchParams({});
      await loadReservations();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Unable to complete reservation.');
    } finally {
      setConfirming(false);
    }
  };

  const handleCancel = async (reservationId: number) => {
    setCancellingId(reservationId);
    setError(null);
    setFeedback(null);
    try {
      await reservationsApi.cancel(reservationId);
      setFeedback(`Reservation #${reservationId} cancelled and stock restored.`);
      await loadReservations();
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not cancel reservation.');
    } finally {
      setCancellingId(null);
    }
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      <section className="card">
        <h1>My Medicine Reservations</h1>
        <p className="field-hint" style={{ marginBottom: 0 }}>
          Digital reservation receipts and direct pharmacy accountability reporting.
        </p>
      </section>

      {feedback && (
        <div className="alert alert-success" role="status">
          {feedback}
        </div>
      )}

      {error && (
        <div className="alert alert-error" role="alert">
          {error}
        </div>
      )}

      {pendingListing && (
        <section className="card surface-blue" aria-labelledby="confirm-deeplink-heading">
          <h2 id="confirm-deeplink-heading">Confirm Pharmacy Reservation</h2>
          <p style={{ marginBottom: '0.75rem' }}>
            <strong>{pendingListing.medicineName}</strong> {pendingListing.dosageStrength ?? ''} at{' '}
            <strong>{pendingListing.pharmacyName}</strong>
            <br />
            Price: <strong>EGP {pendingListing.price.toFixed(2)}</strong> ·{' '}
            {pendingListing.isAvailable
              ? `In stock (${pendingListing.stockQuantity} available)`
              : 'Currently out of stock'}
          </p>
          <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
            <button
              type="button"
              className="btn btn-primary"
              disabled={!pendingListing.isAvailable || confirming}
              onClick={confirmDeepLinkReservation}
            >
              {confirming ? 'Confirming...' : 'Confirm Reservation'}
            </button>
            <button
              type="button"
              className="btn btn-outline"
              onClick={() => {
                setPendingListing(null);
                setSearchParams({});
              }}
            >
              Dismiss
            </button>
          </div>
        </section>
      )}

      {loading ? (
        <div className="card">
          <p className="field-hint" style={{ margin: 0 }}>
            Loading reservation receipts...
          </p>
        </div>
      ) : reservations.length === 0 ? (
        <div className="card">
          <p style={{ marginBottom: '1rem' }}>You have no medicine reservations yet.</p>
          <Link to="/medicines" className="btn btn-primary">
            Search Medicines
          </Link>
        </div>
      ) : (
        <div className="results-grid">
          {reservations.map((r) => {
            const isCancelled = r.status.toLowerCase() === 'cancelled';
            return (
              <article key={r.reservationId} className="card receipt-card">
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '0.5rem' }}>
                  <div>
                    <div className="field-hint">Digital Receipt #{r.reservationId}</div>
                    <h2 style={{ marginBottom: '0.2rem' }}>{r.medicineName}</h2>
                  </div>
                  <span className={`status-badge ${isCancelled ? 'status-unavailable' : 'status-available'}`}>
                    {r.status}
                  </span>
                </div>

                <p style={{ margin: '0.5rem 0 1rem' }}>
                  <strong>Pharmacy:</strong> {r.pharmacyName}
                  {r.pharmacyAddress ? ` (${r.pharmacyAddress})` : ''}
                  <br />
                  <strong>Price:</strong> EGP {r.price.toFixed(2)}
                  <br />
                  <strong>Reserved at:</strong> {new Date(r.reservedAt).toLocaleString()}
                </p>

                <div style={{ display: 'flex', gap: '0.6rem', flexWrap: 'wrap' }}>
                  {/* User Story 7: Report Issue button directly from digital reservation receipt */}
                  <Link
                    to={`/reports?listingId=${r.listingId}&reservationId=${r.reservationId}`}
                    className="btn btn-outline"
                  >
                    Report Issue
                  </Link>

                  {!isCancelled && (
                    <button
                      type="button"
                      className="btn btn-outline"
                      disabled={cancellingId === r.reservationId}
                      onClick={() => handleCancel(r.reservationId)}
                    >
                      {cancellingId === r.reservationId ? 'Cancelling...' : 'Cancel Reservation'}
                    </button>
                  )}
                </div>
              </article>
            );
          })}
        </div>
      )}
    </div>
  );
}
