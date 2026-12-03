import { useEffect, useState } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { MedicineSearchBar } from '@/components/medicine/MedicineSearchBar';
import { useAuth } from '@/context/AuthContext';
import { LOCATION_PRESETS, useUserLocation } from '@/hooks/useUserLocation';
import { pharmaciesApi, shortagesApi } from '@/lib/api';
import type { PharmacyItem, ShortageAlert } from '@/types';

const QUICK_SEARCHES = ['Panadol', 'Paracetamol', 'Brufen', 'Ibuprofen', 'Amoclan', 'Glucophage'] as const;

export function DashboardPage() {
  const { user, isAuthenticated } = useAuth();
  const navigate = useNavigate();
  const { location, permissionStatus, locationError, requestGpsLocation, selectPreset } = useUserLocation();

  const [shortages, setShortages] = useState<ShortageAlert[]>([]);
  const [closestPharmacies, setClosestPharmacies] = useState<PharmacyItem[]>([]);
  const [loadingPharmacies, setLoadingPharmacies] = useState(true);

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

  useEffect(() => {
    let cancelled = false;
    setLoadingPharmacies(true);
    pharmaciesApi
      .search({
        latitude: location?.latitude,
        longitude: location?.longitude,
        page: 1,
        pageSize: 6,
      })
      .then((res) => {
        if (!cancelled) setClosestPharmacies(res.items);
      })
      .catch(() => {
        if (!cancelled) setClosestPharmacies([]);
      })
      .finally(() => {
        if (!cancelled) setLoadingPharmacies(false);
      });
    return () => {
      cancelled = true;
    };
  }, [location?.latitude, location?.longitude]);

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      <section className="card">
        <h1>
          {isAuthenticated
            ? `Welcome, ${user?.name || user?.username}`
            : 'Find Your Medicine Nearby'}
        </h1>
        <p className="field-hint" style={{ fontSize: '1.05rem', marginBottom: '1.25rem' }}>
          Search by proprietary brand name or active pharmaceutical ingredient to compare prices, check open pharmacies,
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

      <section className="card" aria-labelledby="closest-pharmacies-heading">
        <div className="controls-row" style={{ marginBottom: '0.75rem' }}>
          <div>
            <h2 id="closest-pharmacies-heading" style={{ marginBottom: '0.2rem' }}>
              Closest Pharmacies to You
            </h2>
            <p className="field-hint" style={{ margin: 0 }}>
              Using <strong>{location?.label ?? 'your location'}</strong>
              {location ? ` (${location.latitude.toFixed(4)}, ${location.longitude.toFixed(4)})` : ''}.
            </p>
          </div>

          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.6rem', alignItems: 'center' }}>
            <button type="button" className="btn btn-primary" onClick={requestGpsLocation}>
              {permissionStatus === 'requesting' ? 'Capturing GPS...' : 'Capture My GPS Location'}
            </button>

            <select
              aria-label="Fallback area"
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

            <Link to="/pharmacies" className="btn btn-outline">
              View All &amp; Map
            </Link>
          </div>
        </div>

        {locationError && (
          <p className="field-hint" style={{ color: 'var(--color-stale)', marginBottom: '0.75rem' }}>
            {locationError}
          </p>
        )}

        {loadingPharmacies ? (
          <p className="field-hint" style={{ margin: 0 }}>
            Finding closest pharmacies...
          </p>
        ) : closestPharmacies.length === 0 ? (
          <p className="field-hint" style={{ margin: 0 }}>
            No pharmacies found in the database yet.
          </p>
        ) : (
          <div className="results-grid">
            {closestPharmacies.map((p, index) => (
              <article
                key={p.providerId}
                className={`surface-blue${!p.isOpenNow ? ' pharmacy-closed-card' : ''}`}
              >
                <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '0.5rem' }}>
                  <strong>
                    #{index + 1} · {p.name}
                  </strong>
                  <span className={`status-badge ${p.isOpenNow ? 'status-available' : 'status-unavailable'}`}>
                    {p.isOpenNow ? '✓ Open Now' : '✗ Closed'}
                  </span>
                </div>
                <p className="field-hint" style={{ margin: '0.4rem 0 0' }}>
                  {p.distanceMiles !== null
                    ? `${p.distanceMiles} mi (${p.distanceKm} km) · ~${p.estimatedDriveMinutes} min drive`
                    : 'Coordinates pending in provider_location'}
                </p>
              </article>
            ))}
          </div>
        )}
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
    </div>
  );
}
