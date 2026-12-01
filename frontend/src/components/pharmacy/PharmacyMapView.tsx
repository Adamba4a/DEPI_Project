import { useState } from 'react';
import type { UserCoordinates } from '@/hooks/useUserLocation';

export interface MapPharmacyPin {
  providerId: number;
  name: string;
  address: string | null;
  city: string | null;
  latitude: number | null;
  longitude: number | null;
  isOpenNow: boolean;
  hoursStatus: string;
  todayHours: string;
  distanceMiles: number | null;
  distanceKm: number | null;
  estimatedDriveMinutes: number | null;
  price?: number;
  isAvailable?: boolean;
}

interface PharmacyMapViewProps {
  userLocation: UserCoordinates | null;
  pharmacies: MapPharmacyPin[];
}

export function PharmacyMapView({ userLocation, pharmacies }: PharmacyMapViewProps) {
  const validPins = pharmacies.filter(
    (p): p is MapPharmacyPin & { latitude: number; longitude: number } =>
      p.latitude !== null && p.longitude !== null
  );

  const [selectedId, setSelectedId] = useState<number | null>(validPins[0]?.providerId ?? null);

  if (validPins.length === 0) {
    return (
      <div className="surface-blue">
        <p style={{ margin: 0 }}>No pharmacies with map coordinates match your current filter.</p>
      </div>
    );
  }

  const allLats = validPins.map((p) => p.latitude);
  const allLngs = validPins.map((p) => p.longitude);
  if (userLocation) {
    allLats.push(userLocation.latitude);
    allLngs.push(userLocation.longitude);
  }

  const minLat = Math.min(...allLats);
  const maxLat = Math.max(...allLats);
  const minLng = Math.min(...allLngs);
  const maxLng = Math.max(...allLngs);

  const latSpan = Math.max(maxLat - minLat, 0.015);
  const lngSpan = Math.max(maxLng - minLng, 0.015);

  const project = (lat: number, lng: number) => {
    const x = 12 + ((lng - minLng) / lngSpan) * 76;
    const y = 86 - ((lat - minLat) / latSpan) * 70;
    return { x, y };
  };

  const selected = validPins.find((p) => p.providerId === selectedId) ?? validPins[0];
  const userPoint = userLocation ? project(userLocation.latitude, userLocation.longitude) : null;

  return (
    <div className="map-layout">
      <div className="map-canvas" role="region" aria-label="Interactive pharmacy distance map">
        <svg viewBox="0 0 100 100" className="map-svg" aria-hidden="true">
          <rect x="0" y="0" width="100" height="100" fill="#EBF1F6" />
          <g stroke="#D1DFEC" strokeWidth="0.4">
            <line x1="20" y1="0" x2="20" y2="100" />
            <line x1="40" y1="0" x2="40" y2="100" />
            <line x1="60" y1="0" x2="60" y2="100" />
            <line x1="80" y1="0" x2="80" y2="100" />
            <line x1="0" y1="20" x2="100" y2="20" />
            <line x1="0" y1="40" x2="100" y2="40" />
            <line x1="0" y1="60" x2="100" y2="60" />
            <line x1="0" y1="80" x2="100" y2="80" />
          </g>

          {userPoint &&
            validPins.map((p) => {
              const pt = project(p.latitude, p.longitude);
              return (
                <line
                  key={`line-${p.providerId}`}
                  x1={userPoint.x}
                  y1={userPoint.y}
                  x2={pt.x}
                  y2={pt.y}
                  stroke={p.isOpenNow ? '#2E7D5B' : '#B3261E'}
                  strokeDasharray="1.5 1.5"
                  strokeWidth={p.providerId === selected.providerId ? '0.8' : '0.4'}
                  opacity="0.6"
                />
              );
            })}
        </svg>

        {userPoint && (
          <div
            className="map-user-pin"
            style={{ left: `${userPoint.x}%`, top: `${userPoint.y}%` }}
            title={userLocation?.label}
          >
            You
          </div>
        )}

        {validPins.map((p, idx) => {
          const pt = project(p.latitude, p.longitude);
          const isSelected = p.providerId === selected.providerId;
          return (
            <button
              key={p.providerId}
              type="button"
              className={`map-pharmacy-pin${p.isOpenNow ? ' open' : ' closed'}${isSelected ? ' selected' : ''}`}
              style={{ left: `${pt.x}%`, top: `${pt.y}%` }}
              onClick={() => setSelectedId(p.providerId)}
              aria-label={`${p.name}, ${p.hoursStatus}${p.distanceMiles !== null ? `, ${p.distanceMiles} miles` : ''}`}
            >
              {idx + 1}
            </button>
          );
        })}
      </div>

      <div className={`card map-detail-card${!selected.isOpenNow ? ' pharmacy-closed-card' : ''}`}>
        <div style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'flex-start', gap: '0.75rem' }}>
          <h3 style={{ marginBottom: '0.25rem' }}>{selected.name}</h3>
          <span className={`status-badge ${selected.isOpenNow ? 'status-available' : 'status-unavailable'}`}>
            {selected.isOpenNow ? '✓ Open Now' : '✗ Closed'}
          </span>
        </div>

        <p className="field-hint" style={{ marginBottom: '0.75rem' }}>
          {[selected.address, selected.city].filter(Boolean).join(', ') || 'Address unavailable'}
        </p>

        <div className="surface-blue" style={{ display: 'flex', flexDirection: 'column', gap: '0.35rem' }}>
          {selected.price !== undefined && (
            <div>
              <strong>Price:</strong> EGP {selected.price.toFixed(2)}{' '}
              <span className={`status-badge ${selected.isAvailable ? 'status-available' : 'status-unavailable'}`}>
                {selected.isAvailable ? '✓ In stock' : '✗ Out of stock'}
              </span>
            </div>
          )}
          <div>
            <strong>Today&apos;s Hours:</strong> {selected.todayHours}
          </div>
          {selected.distanceMiles !== null && (
            <div>
              <strong>Distance:</strong> {selected.distanceMiles} mi ({selected.distanceKm} km) · ~
              {selected.estimatedDriveMinutes} min drive
            </div>
          )}
        </div>

        <a
          className="btn btn-outline"
          style={{ marginTop: '0.9rem' }}
          href={`https://www.openstreetmap.org/?mlat=${selected.latitude}&mlon=${selected.longitude}#map=16/${selected.latitude}/${selected.longitude}`}
          target="_blank"
          rel="noreferrer"
        >
          Open Route on Map ↗
        </a>
      </div>
    </div>
  );
}
