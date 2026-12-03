import { useEffect, useState } from 'react';
import { Link, useNavigate, useParams } from 'react-router-dom';
import { PharmacyMapView } from '@/components/pharmacy/PharmacyMapView';
import { useAuth } from '@/context/AuthContext';
import { LOCATION_PRESETS, useUserLocation } from '@/hooks/useUserLocation';
import { ApiError, medicinesApi, reservationsApi, waitlistsApi } from '@/lib/api';
import type { MedicineDetail } from '@/types';

export function MedicineDetailPage() {
  const { id } = useParams<{ id: string }>();
  const medicineId = Number(id);
  const navigate = useNavigate();
  const { isAuthenticated } = useAuth();

  const { location, permissionStatus, locationError, requestGpsLocation, selectPreset } = useUserLocation();

  const [detail, setDetail] = useState<MedicineDetail | null>(null);
  const [hideClosed, setHideClosed] = useState(false);
  const [sortBy, setSortBy] = useState<'distance' | 'price'>('distance');
  const [viewMode, setViewMode] = useState<'list' | 'map'>('list');
  const [altRadiusMiles, setAltRadiusMiles] = useState<number>(10);

  const [waitlistRadius, setWaitlistRadius] = useState<number>(5);
  const [waitlistMessage, setWaitlistMessage] = useState<string | null>(null);
  const [waitlistError, setWaitlistError] = useState<string | null>(null);
  const [waitlistSaving, setWaitlistSaving] = useState(false);

  const [reservingListingId, setReservingListingId] = useState<number | null>(null);
  const [actionError, setActionError] = useState<string | null>(null);

  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (!Number.isInteger(medicineId) || medicineId <= 0) {
      setError('Invalid medicine ID.');
      setLoading(false);
      return;
    }

    let cancelled = false;
    setLoading(true);
    setError(null);

    medicinesApi
      .getById(medicineId, {
        latitude: location?.latitude,
        longitude: location?.longitude,
        hideClosed,
        sortBy,
        radiusMiles: altRadiusMiles,
      })
      .then((res) => {
        if (!cancelled) setDetail(res);
      })
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.message : 'Unable to load medicine details.');
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [medicineId, location?.latitude, location?.longitude, hideClosed, sortBy, altRadiusMiles]);

  const handleReserve = async (listingId: number) => {
    setActionError(null);
    if (!isAuthenticated) {
      navigate('/login', { state: { from: `/reservations?listingId=${listingId}` } });
      return;
    }

    setReservingListingId(listingId);
    try {
      await reservationsApi.create(listingId);
      navigate('/reservations');
    } catch (err) {
      setActionError(err instanceof ApiError ? err.message : 'Could not complete reservation.');
    } finally {
      setReservingListingId(null);
    }
  };

  const handleJoinWaitlist = async () => {
    setWaitlistMessage(null);
    setWaitlistError(null);

    if (!isAuthenticated) {
      navigate('/login', { state: { from: `/medicines/${medicineId}` } });
      return;
    }

    if (!location) {
      setWaitlistError('Please enable GPS or choose an area first.');
      return;
    }

    setWaitlistSaving(true);
    try {
      const created = await waitlistsApi.add({
        medicineId,
        latitude: location.latitude,
        longitude: location.longitude,
        maxRadiusMiles: waitlistRadius,
      });

      setWaitlistMessage(
        created.matches.length > 0
          ? `Waitlist active! Good news: ${created.matches.length} pharmacy(s) already match within ${waitlistRadius} miles.`
          : `Waitlist active! We will notify you with a direct reservation link as soon as ${detail?.name ?? 'this medicine'} is available within ${waitlistRadius} miles.`
      );
    } catch (err) {
      setWaitlistError(err instanceof ApiError ? err.message : 'Could not create waitlist alert.');
    } finally {
      setWaitlistSaving(false);
    }
  };

  if (loading && !detail) {
    return (
      <div className="card">
        <p className="field-hint" style={{ margin: 0 }}>
          Loading pharmacy inventory and operating hours...
        </p>
      </div>
    );
  }

  if (error) {
    return (
      <div className="card">
        <div className="alert alert-error" role="alert">
          {error}
        </div>
        <Link to="/medicines" className="btn btn-outline" style={{ marginTop: '1rem' }}>
          Back to Search
        </Link>
      </div>
    );
  }

  if (!detail) return null;

  const availableListings = detail.listings.filter((l) => l.isAvailable);
  const lowestPrice =
    availableListings.length > 0 ? Math.min(...availableListings.map((l) => l.price)) : null;

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      <nav aria-label="Breadcrumb" className="field-hint">
        <Link to="/medicines">Search results</Link> &rsaquo; {detail.name}
      </nav>

      <section className="card">
        <h1>
          {detail.name} {detail.dosageStrength ?? ''}
        </h1>
        <p className="field-hint" style={{ marginBottom: '1rem' }}>
          {[
            detail.brandName ? `Brand: ${detail.brandName}` : null,
            detail.ingredientName ? `Active ingredient: ${detail.ingredientName}` : null,
            detail.dosageForm,
            detail.route,
          ]
            .filter(Boolean)
            .join(' · ')}
        </p>

        <div className="summary-cards">
          <div className="summary-stat">
            <span className="field-hint">Lowest available price</span>
            <strong>{lowestPrice !== null ? `EGP ${lowestPrice.toFixed(2)}` : 'Out of stock'}</strong>
          </div>
          <div className="summary-stat">
            <span className="field-hint">Pharmacies with stock</span>
            <strong>
              {availableListings.length} of {detail.listings.length} providers
            </strong>
          </div>
          <div className="summary-stat">
            <span className="field-hint">Distance origin</span>
            <strong>{location ? location.label : 'Not set'}</strong>
          </div>
        </div>

        {/* User Story 5: Notify me when available closer */}
        <div className="surface-blue" style={{ marginTop: '1.25rem' }}>
          <div style={{ display: 'flex', flexWrap: 'wrap', justifyContent: 'space-between', gap: '1rem', alignItems: 'center' }}>
            <div>
              <strong>Need it closer or waiting on a restock?</strong>
              <p className="field-hint" style={{ margin: '0.2rem 0 0' }}>
                Get alerted with a direct reservation link as soon as a pharmacy within your radius has stock.
              </p>
            </div>

            <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.6rem', alignItems: 'center' }}>
              <label htmlFor="waitlist-radius" className="field-label">
                Max radius:
              </label>
              <select
                id="waitlist-radius"
                className="input-control"
                style={{ width: 'auto' }}
                value={waitlistRadius}
                onChange={(e) => setWaitlistRadius(Number(e.target.value))}
              >
                <option value={1}>1 mile</option>
                <option value={3}>3 miles</option>
                <option value={5}>5 miles</option>
                <option value={10}>10 miles</option>
                <option value={25}>25 miles</option>
              </select>

              <button
                type="button"
                className="btn btn-primary"
                disabled={waitlistSaving}
                onClick={handleJoinWaitlist}
              >
                {waitlistSaving ? 'Saving alert...' : 'Notify me when available closer'}
              </button>
            </div>
          </div>

          {waitlistMessage && (
            <div className="alert alert-success" role="status" style={{ marginTop: '0.75rem' }}>
              {waitlistMessage}{' '}
              <Link to="/waitlists">View my waitlist</Link>
            </div>
          )}
          {waitlistError && (
            <div className="alert alert-error" role="alert" style={{ marginTop: '0.75rem' }}>
              {waitlistError}
            </div>
          )}
        </div>
      </section>

      <section className="card" aria-label="Location and display controls">
        <div className="controls-row">
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.6rem', alignItems: 'center' }}>
            <button type="button" className="btn btn-primary" onClick={requestGpsLocation}>
              {permissionStatus === 'requesting' ? 'Detecting GPS...' : 'Use My GPS Location'}
            </button>

            <label htmlFor="detail-preset" className="field-label" style={{ marginLeft: '0.25rem' }}>
              Area:
            </label>
            <select
              id="detail-preset"
              className="input-control"
              style={{ width: 'auto' }}
              value={
                Object.entries(LOCATION_PRESETS).find(
                  ([, v]) =>
                    v.latitude === location?.latitude && v.longitude === location?.longitude
                )?.[0] ?? ''
              }
              onChange={(e) => {
                if (e.target.value && e.target.value in LOCATION_PRESETS) {
                  selectPreset(e.target.value as keyof typeof LOCATION_PRESETS);
                }
              }}
            >
              <option value="">Custom GPS</option>
              {Object.entries(LOCATION_PRESETS).map(([key, preset]) => (
                <option key={key} value={key}>
                  {preset.label}
                </option>
              ))}
            </select>
          </div>

          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.6rem', alignItems: 'center' }}>
            <label className="checkbox-label">
              <input
                type="checkbox"
                checked={hideClosed}
                onChange={(e) => setHideClosed(e.target.checked)}
              />
              Hide closed pharmacies
            </label>

            <label htmlFor="detail-sort" className="field-label">
              Sort:
            </label>
            <select
              id="detail-sort"
              className="input-control"
              style={{ width: 'auto' }}
              value={sortBy}
              onChange={(e) => setSortBy(e.target.value as 'distance' | 'price')}
            >
              <option value="distance">Closest first</option>
              <option value="price">Lowest price</option>
            </select>

            <div role="group" aria-label="View mode" style={{ display: 'flex', gap: '0.35rem' }}>
              <button
                type="button"
                className={`btn ${viewMode === 'list' ? 'btn-primary' : 'btn-outline'}`}
                onClick={() => setViewMode('list')}
              >
                List View
              </button>
              <button
                type="button"
                className={`btn ${viewMode === 'map' ? 'btn-primary' : 'btn-outline'}`}
                onClick={() => setViewMode('map')}
              >
                Map View
              </button>
            </div>
          </div>
        </div>

        {locationError && (
          <p className="field-hint" style={{ marginTop: '0.75rem', color: 'var(--color-stale)' }}>
            {locationError}
          </p>
        )}
      </section>

      {actionError && (
        <div className="alert alert-error" role="alert">
          {actionError}
        </div>
      )}

      <section className="card" aria-labelledby="compare-providers-heading">
        <h2 id="compare-providers-heading">Compare Pharmacies</h2>

        {detail.listings.length === 0 ? (
          <p className="field-hint">
            No pharmacies match your current filter. Try unchecking &ldquo;Hide closed pharmacies&rdquo;.
          </p>
        ) : viewMode === 'map' ? (
          <PharmacyMapView
            userLocation={location}
            pharmacies={detail.listings.map((l) => ({
              providerId: l.provider.providerId,
              name: l.provider.name,
              address: l.provider.address,
              city: l.provider.city,
              latitude: l.provider.latitude,
              longitude: l.provider.longitude,
              isOpenNow: l.provider.isOpenNow,
              hoursStatus: l.provider.hoursStatus,
              todayHours: l.provider.todayHours,
              distanceMiles: l.provider.distanceMiles,
              distanceKm: l.provider.distanceKm,
              estimatedDriveMinutes: l.provider.estimatedDriveMinutes,
              price: l.price,
              isAvailable: l.isAvailable,
            }))}
          />
        ) : (
          <div className="table-scroll">
            <table className="provider-table">
              <thead>
                <tr>
                  <th>Pharmacy</th>
                  <th>Distance</th>
                  <th>Operating Hours</th>
                  <th>Price</th>
                  <th>Stock &amp; Freshness</th>
                  <th>Actions</th>
                </tr>
              </thead>
              <tbody>
                {detail.listings.map((listing) => {
                  const closed = !listing.provider.isOpenNow;
                  return (
                    <tr key={listing.listingId} className={closed ? 'pharmacy-closed-row' : undefined}>
                      <td>
                        <strong>{listing.provider.name}</strong>
                        <div className="field-hint">
                          {listing.provider.address || listing.provider.city
                            ? [listing.provider.address, listing.provider.city].filter(Boolean).join(', ')
                            : listing.provider.latitude !== null && listing.provider.longitude !== null
                              ? `Coords: ${listing.provider.latitude.toFixed(4)}, ${listing.provider.longitude.toFixed(4)}`
                              : 'Location in provider_location'}
                        </div>
                      </td>
                      <td>
                        {listing.provider.distanceMiles !== null ? (
                          <>
                            <strong>{listing.provider.distanceMiles} mi</strong> ({listing.provider.distanceKm} km)
                            <div className="field-hint">
                              ~{listing.provider.estimatedDriveMinutes} min drive · ~
                              {listing.provider.estimatedWalkMinutes} min walk
                            </div>
                          </>
                        ) : (
                          '—'
                        )}
                      </td>
                      <td>
                        <span className={`status-badge ${closed ? 'status-unavailable' : 'status-available'}`}>
                          {closed ? '✗ Closed' : '✓ Open Now'}
                        </span>
                        <div className="field-hint" style={{ marginTop: '0.25rem' }}>
                          {listing.provider.todayHours}
                        </div>
                      </td>
                      <td>
                        <strong>EGP {listing.price.toFixed(2)}</strong>
                      </td>
                      <td>
                        <div style={{ display: 'flex', flexDirection: 'column', gap: '0.35rem', alignItems: 'flex-start' }}>
                          <span
                            className={`status-badge ${
                              listing.isAvailable ? 'status-available' : 'status-unavailable'
                            }`}
                          >
                            {listing.isAvailable ? `✓ In stock (${listing.stockQuantity})` : '✗ Out of stock'}
                          </span>
                          {listing.isStale && (
                            <span className="status-badge status-stale">
                              ⏱ {listing.freshnessStatus}
                            </span>
                          )}
                          <span className="field-hint">
                            {listing.lastObservedAt
                              ? `Updated ${new Date(listing.lastObservedAt).toLocaleDateString()}`
                              : 'No recent update'}
                          </span>
                        </div>
                      </td>
                      <td>
                        <div style={{ display: 'flex', flexDirection: 'column', gap: '0.4rem' }}>
                          <button
                            type="button"
                            className="btn btn-primary"
                            disabled={!listing.isAvailable || reservingListingId === listing.listingId}
                            onClick={() => handleReserve(listing.listingId)}
                          >
                            {reservingListingId === listing.listingId ? 'Reserving...' : 'Reserve'}
                          </button>
                          <Link to={`/reports?listingId=${listing.listingId}`} className="btn btn-outline">
                            Report Issue
                          </Link>
                        </div>
                      </td>
                    </tr>
                  );
                })}
              </tbody>
            </table>
          </div>
        )}
      </section>

      {/* User Story 6: Clinically equivalent alternatives verified In Stock within radius */}
      <section className="card" aria-labelledby="alternatives-heading">
        <div className="controls-row" style={{ marginBottom: '0.75rem' }}>
          <div>
            <h2 id="alternatives-heading" style={{ marginBottom: '0.2rem' }}>
              Verified Equivalent Alternatives
            </h2>
            <p className="field-hint" style={{ margin: 0 }}>
              Strictly matches exact Active Ingredient ({detail.ingredientName ?? 'N/A'}), Strength (
              {detail.dosageStrength ?? 'N/A'}), Route ({detail.route ?? 'N/A'}), and Form (
              {detail.dosageForm ?? 'N/A'}) — verified In Stock within your radius.
            </p>
          </div>

          <div style={{ display: 'flex', gap: '0.5rem', alignItems: 'center' }}>
            <label htmlFor="alt-radius" className="field-label">
              Search radius:
            </label>
            <select
              id="alt-radius"
              className="input-control"
              style={{ width: 'auto' }}
              value={altRadiusMiles}
              onChange={(e) => setAltRadiusMiles(Number(e.target.value))}
            >
              <option value={3}>3 miles</option>
              <option value={5}>5 miles</option>
              <option value={10}>10 miles</option>
              <option value={25}>25 miles</option>
            </select>
          </div>
        </div>

        {detail.alternatives.length === 0 ? (
          <div className="surface-blue">
            <p style={{ margin: 0 }}>
              No clinically equivalent alternatives are currently verified In Stock within {altRadiusMiles} miles.
              Try expanding the search radius or joining the waitlist above.
            </p>
          </div>
        ) : (
          <div className="results-grid">
            {detail.alternatives.map((alt) => (
              <div key={alt.medicineId} className="surface-blue">
                <div style={{ display: 'flex', justifyContent: 'space-between', gap: '0.5rem', alignItems: 'flex-start' }}>
                  <div>
                    <strong>{alt.name}</strong> {alt.dosageStrength ?? ''}{' '}
                    {alt.brandName ? `(${alt.brandName})` : ''}
                    <div className="field-hint">
                      {[alt.ingredientName, alt.route, alt.dosageForm].filter(Boolean).join(' · ')}
                    </div>
                  </div>
                  <span className="status-badge status-available">✓ In stock</span>
                </div>

                <p className="field-hint" style={{ margin: '0.5rem 0 0.75rem' }}>
                  From <strong>EGP {alt.lowestPrice?.toFixed(2)}</strong> · {alt.availableProviderCount}{' '}
                  pharmacy(s) within {altRadiusMiles} mi
                  {alt.closestPharmacyName && (
                    <>
                      <br />
                      Closest: <strong>{alt.closestPharmacyName}</strong>
                      {alt.closestDistanceMiles !== null ? ` (${alt.closestDistanceMiles} mi)` : ''}
                    </>
                  )}
                </p>

                <div style={{ display: 'flex', gap: '0.5rem', flexWrap: 'wrap' }}>
                  <Link to={`/medicines/${alt.medicineId}`} className="btn btn-outline">
                    Compare Pharmacies
                  </Link>
                  {alt.closestListingId && (
                    <button
                      type="button"
                      className="btn btn-primary"
                      onClick={() => handleReserve(alt.closestListingId!)}
                    >
                      Reserve Closest
                    </button>
                  )}
                </div>
              </div>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
