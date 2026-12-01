import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { PharmacyMapView } from '@/components/pharmacy/PharmacyMapView';
import { LOCATION_PRESETS, useUserLocation } from '@/hooks/useUserLocation';
import { ApiError, pharmaciesApi } from '@/lib/api';
import type { PharmacyItem } from '@/types';

const DAY_NAMES: Record<number, string> = {
  1: 'Mon',
  2: 'Tue',
  3: 'Wed',
  4: 'Thu',
  5: 'Fri',
  6: 'Sat',
  7: 'Sun',
};

export function PharmaciesPage() {
  const { location, permissionStatus, locationError, requestGpsLocation, selectPreset } = useUserLocation();

  const [nameFilter, setNameFilter] = useState('');
  const [cityFilter, setCityFilter] = useState('');
  const [hideClosed, setHideClosed] = useState(false);
  const [viewMode, setViewMode] = useState<'list' | 'map'>('list');

  const [pharmacies, setPharmacies] = useState<PharmacyItem[]>([]);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    setError(null);

    pharmaciesApi
      .search({
        name: nameFilter || undefined,
        city: cityFilter || undefined,
        latitude: location?.latitude,
        longitude: location?.longitude,
        hideClosed,
        page: 1,
        pageSize: 30,
      })
      .then((res) => {
        if (!cancelled) {
          setPharmacies(res.items);
          setTotal(res.total);
        }
      })
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.message : 'Unable to load pharmacies.');
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [nameFilter, cityFilter, location?.latitude, location?.longitude, hideClosed]);

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      <section className="card">
        <h1>Nearby Pharmacies</h1>
        <p className="field-hint" style={{ marginBottom: '1rem' }}>
          Sorted closest to furthest using {location?.label ?? 'your coordinates'}, with live Open Now / Closed status.
        </p>

        <div className="controls-row">
          <div style={{ display: 'flex', flexWrap: 'wrap', gap: '0.6rem', alignItems: 'center' }}>
            <button type="button" className="btn btn-primary" onClick={requestGpsLocation}>
              {permissionStatus === 'requesting' ? 'Detecting GPS...' : 'Use My GPS Location'}
            </button>

            <select
              aria-label="Fallback city area"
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

        <div className="filter-bar">
          <div className="field-group" style={{ flex: '1 1 220px' }}>
            <label htmlFor="pharmacy-name-filter" className="field-label">
              Pharmacy Name
            </label>
            <input
              id="pharmacy-name-filter"
              type="search"
              className="input-control"
              value={nameFilter}
              onChange={(e) => setNameFilter(e.target.value)}
              placeholder="e.g., Nile Pharmacy"
            />
          </div>

          <div className="field-group" style={{ flex: '1 1 180px' }}>
            <label htmlFor="pharmacy-city-filter" className="field-label">
              City
            </label>
            <input
              id="pharmacy-city-filter"
              type="search"
              className="input-control"
              value={cityFilter}
              onChange={(e) => setCityFilter(e.target.value)}
              placeholder="e.g., Cairo"
            />
          </div>
        </div>

        {locationError && (
          <p className="field-hint" style={{ marginTop: '0.75rem', color: 'var(--color-stale)' }}>
            {locationError}
          </p>
        )}
      </section>

      {error && (
        <div className="alert alert-error" role="alert">
          {error}
        </div>
      )}

      {loading ? (
        <div className="card">
          <p className="field-hint" style={{ margin: 0 }}>
            Loading pharmacies...
          </p>
        </div>
      ) : viewMode === 'map' ? (
        <section className="card">
          <PharmacyMapView userLocation={location} pharmacies={pharmacies} />
        </section>
      ) : (
        <section>
          <p className="field-hint" style={{ marginBottom: '0.75rem' }}>
            Showing {pharmacies.length} of {total} pharmacy(s).
          </p>
          <div className="results-grid">
            {pharmacies.map((p) => {
              const closed = !p.isOpenNow;
              return (
                <article
                  key={p.providerId}
                  className={`card result-card${closed ? ' pharmacy-closed-card' : ''}`}
                >
                  <div style={{ display: 'flex', justifyContent: 'space-between', gap: '0.75rem', alignItems: 'flex-start' }}>
                    <div>
                      <h2 style={{ marginBottom: '0.25rem' }}>{p.name}</h2>
                      <p className="field-hint" style={{ margin: 0 }}>
                        {[p.address, p.city].filter(Boolean).join(', ')}
                      </p>
                    </div>
                    <span className={`status-badge ${closed ? 'status-unavailable' : 'status-available'}`}>
                      {closed ? '✗ Closed' : '✓ Open Now'}
                    </span>
                  </div>

                  <p style={{ margin: '0.75rem 0' }}>
                    <strong>Today&apos;s Hours:</strong> {p.todayHours}
                    {p.distanceMiles !== null && (
                      <>
                        <br />
                        <strong>Distance:</strong> {p.distanceMiles} mi ({p.distanceKm} km) · ~
                        {p.estimatedDriveMinutes} min drive
                      </>
                    )}
                  </p>

                  {p.operatingHours.length > 0 && (
                    <details style={{ marginBottom: '0.75rem' }}>
                      <summary style={{ cursor: 'pointer', fontWeight: 600, color: 'var(--color-prussian)' }}>
                        Weekly schedule
                      </summary>
                      <ul className="hours-list">
                        {p.operatingHours.map((h) => (
                          <li key={h.dayOfWeek}>
                            <span>{DAY_NAMES[h.dayOfWeek] ?? `Day ${h.dayOfWeek}`}</span>
                            <span>{h.isClosed ? 'Closed' : `${h.openTime} - ${h.closeTime}`}</span>
                          </li>
                        ))}
                      </ul>
                    </details>
                  )}

                  <Link to={`/reports?providerId=${p.providerId}`} className="btn btn-outline">
                    Report Issue for this Pharmacy
                  </Link>
                </article>
              );
            })}
          </div>
        </section>
      )}
    </div>
  );
}
