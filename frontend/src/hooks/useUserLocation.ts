import { useCallback, useEffect, useRef, useState } from 'react';
import { getStoredAuth, locationsApi } from '@/lib/api';

export interface UserCoordinates {
  latitude: number;
  longitude: number;
  label: string;
}

export const LOCATION_PRESETS: Record<string, UserCoordinates> = {
  tahrir: { latitude: 30.0444, longitude: 31.2357, label: 'Tahrir Square, Cairo' },
  gardenCity: { latitude: 30.0378, longitude: 31.2294, label: 'Garden City, Cairo' },
  heliopolis: { latitude: 30.0878, longitude: 31.3262, label: 'Heliopolis, Cairo' },
};

const STORAGE_KEY = 'medicine_finder_location';
const PROMPTED_KEY = 'medicine_finder_gps_prompted';

export function useUserLocation() {
  const [location, setLocation] = useState<UserCoordinates | null>(() => {
    try {
      const raw = localStorage.getItem(STORAGE_KEY);
      return raw ? (JSON.parse(raw) as UserCoordinates) : LOCATION_PRESETS.tahrir;
    } catch {
      return LOCATION_PRESETS.tahrir;
    }
  });
  const [permissionStatus, setPermissionStatus] = useState<'idle' | 'requesting' | 'granted' | 'denied'>('idle');
  const [locationError, setLocationError] = useState<string | null>(null);
  const lastSavedRef = useRef<string>('');

  const persistLocationToBackend = useCallback((coords: UserCoordinates) => {
    if (!getStoredAuth()?.token) return;
    const key = `${coords.latitude.toFixed(4)},${coords.longitude.toFixed(4)}`;
    if (lastSavedRef.current === key) return;
    lastSavedRef.current = key;
    locationsApi.save(coords.latitude, coords.longitude).catch(() => {
      // Non-blocking persistence to USER_LOCATION
    });
  }, []);

  useEffect(() => {
    if (location) {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(location));
      persistLocationToBackend(location);
    }
  }, [location, persistLocationToBackend]);

  const requestGpsLocation = useCallback(() => {
    if (!('geolocation' in navigator)) {
      setPermissionStatus('denied');
      setLocationError('Geolocation is not supported by this browser. Using fallback area.');
      return;
    }

    setPermissionStatus('requesting');
    setLocationError(null);

    navigator.geolocation.getCurrentPosition(
      (pos) => {
        const next: UserCoordinates = {
          latitude: Number(pos.coords.latitude.toFixed(6)),
          longitude: Number(pos.coords.longitude.toFixed(6)),
          label: 'Your GPS Location',
        };
        setLocation(next);
        setPermissionStatus('granted');
      },
      () => {
        setPermissionStatus('denied');
        setLocationError('Location permission denied. Showing closest pharmacies from fallback area.');
      },
      { enableHighAccuracy: true, timeout: 8000 }
    );
  }, []);

  // Automatically capture user location on first visit to the website
  useEffect(() => {
    if (!('geolocation' in navigator)) return;
    const alreadyPrompted = sessionStorage.getItem(PROMPTED_KEY);
    if (alreadyPrompted) return;
    sessionStorage.setItem(PROMPTED_KEY, '1');
    requestGpsLocation();
  }, [requestGpsLocation]);

  const selectPreset = useCallback((presetKey: keyof typeof LOCATION_PRESETS) => {
    setLocation(LOCATION_PRESETS[presetKey]);
    setLocationError(null);
  }, []);

  return {
    location,
    setLocation,
    permissionStatus,
    locationError,
    requestGpsLocation,
    selectPreset,
  };
}
