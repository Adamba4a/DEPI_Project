import { useCallback, useEffect, useState } from 'react';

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

  useEffect(() => {
    if (location) {
      localStorage.setItem(STORAGE_KEY, JSON.stringify(location));
    }
  }, [location]);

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
        setLocation({
          latitude: Number(pos.coords.latitude.toFixed(6)),
          longitude: Number(pos.coords.longitude.toFixed(6)),
          label: 'Your GPS Location',
        });
        setPermissionStatus('granted');
      },
      () => {
        setPermissionStatus('denied');
        setLocationError('Location permission denied. Showing distances from selected fallback area.');
      },
      { enableHighAccuracy: true, timeout: 8000 }
    );
  }, []);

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
