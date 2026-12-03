import type {
  AlternativeMedicine,
  ApiErrorBody,
  AuthUser,
  ListingSummary,
  LoginPayload,
  MedicineDetail,
  MedicineSearchResponse,
  MedicineSuggestion,
  PatientProfile,
  PharmacyItem,
  PharmacyMedicineListing,
  PharmacySearchResponse,
  ProviderListingItem,
  RegisterPayload,
  ReservationItem,
  ShortageAlert,
  UserReportItem,
  WaitlistItem,
  WaitlistNotification,
} from '@/types';

const TOKEN_STORAGE_KEY = 'medicine_finder_auth';

export class ApiError extends Error {
  status: number;
  fieldErrors?: Record<string, string[]>;

  constructor(message: string, status: number, fieldErrors?: Record<string, string[]>) {
    super(message);
    this.name = 'ApiError';
    this.status = status;
    this.fieldErrors = fieldErrors;
  }
}

export function getStoredAuth(): AuthUser | null {
  try {
    const raw = localStorage.getItem(TOKEN_STORAGE_KEY);
    if (!raw) return null;
    const parsed = JSON.parse(raw) as AuthUser;
    if (!parsed.token || !parsed.expiresAt) return null;
    if (new Date(parsed.expiresAt).getTime() <= Date.now()) {
      localStorage.removeItem(TOKEN_STORAGE_KEY);
      return null;
    }
    return parsed;
  } catch {
    localStorage.removeItem(TOKEN_STORAGE_KEY);
    return null;
  }
}

export function setStoredAuth(auth: AuthUser): void {
  localStorage.setItem(TOKEN_STORAGE_KEY, JSON.stringify(auth));
}

export function clearStoredAuth(): void {
  localStorage.removeItem(TOKEN_STORAGE_KEY);
}

export function getUserUtcOffsetMinutes(): number {
  return -new Date().getTimezoneOffset();
}

function buildQuery(params: Record<string, string | number | boolean | undefined | null>): string {
  const search = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== null && value !== '') {
      search.set(key, String(value));
    }
  }
  const qs = search.toString();
  return qs ? `?${qs}` : '';
}

async function parseError(response: Response): Promise<ApiError> {
  let body: ApiErrorBody | null = null;
  try {
    body = (await response.json()) as ApiErrorBody;
  } catch {
    // Non-JSON response
  }

  if (body?.errors) {
    const firstMessage = Object.values(body.errors).flat()[0];
    return new ApiError(firstMessage ?? 'Validation failed. Please check the form.', response.status, body.errors);
  }

  return new ApiError(
    body?.error ?? body?.title ?? `Request failed (${response.status})`,
    response.status
  );
}

export async function apiRequest<T>(path: string, options: RequestInit = {}): Promise<T> {
  const auth = getStoredAuth();
  const headers = new Headers(options.headers);
  const isFormData = typeof FormData !== 'undefined' && options.body instanceof FormData;
  if (!isFormData && !headers.has('Content-Type') && options.body) {
    headers.set('Content-Type', 'application/json');
  }
  if (auth?.token && !headers.has('Authorization')) {
    headers.set('Authorization', `Bearer ${auth.token}`);
  }

  const response = await fetch(path, { ...options, headers });
  if (!response.ok) {
    throw await parseError(response);
  }
  if (response.status === 204) {
    return undefined as T;
  }
  return (await response.json()) as T;
}

export const authApi = {
  register(payload: RegisterPayload): Promise<AuthUser> {
    return apiRequest<AuthUser>('/api/auth/register', {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },
  login(payload: LoginPayload): Promise<AuthUser> {
    return apiRequest<AuthUser>('/api/auth/login', {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },
  getProfile(): Promise<PatientProfile> {
    return apiRequest<PatientProfile>('/api/auth/me');
  },
  logout(): Promise<void> {
    return apiRequest<void>('/api/auth/logout', { method: 'POST' });
  },
};

export const medicinesApi = {
  search(params: {
    query?: string;
    dosageForm?: string;
    route?: string;
    page?: number;
    pageSize?: number;
  }): Promise<MedicineSearchResponse> {
    return apiRequest<MedicineSearchResponse>(`/api/medicines${buildQuery(params)}`);
  },
  suggest(q: string, limit = 8): Promise<MedicineSuggestion[]> {
    return apiRequest<MedicineSuggestion[]>(`/api/medicines/suggest${buildQuery({ q, limit })}`);
  },
  getById(
    id: number,
    params: {
      latitude?: number | null;
      longitude?: number | null;
      utcOffsetMinutes?: number;
      hideClosed?: boolean;
      sortBy?: 'distance' | 'price';
      radiusMiles?: number | null;
    } = {}
  ): Promise<MedicineDetail> {
    return apiRequest<MedicineDetail>(
      `/api/medicines/${id}${buildQuery({
        utcOffsetMinutes: getUserUtcOffsetMinutes(),
        ...params,
      })}`
    );
  },
  getAlternatives(
    id: number,
    params: {
      latitude?: number | null;
      longitude?: number | null;
      radiusMiles?: number | null;
    } = {}
  ): Promise<AlternativeMedicine[]> {
    return apiRequest<AlternativeMedicine[]>(`/api/medicines/${id}/alternatives${buildQuery(params)}`);
  },
};

export const pharmaciesApi = {
  search(params: {
    city?: string;
    name?: string;
    latitude?: number | null;
    longitude?: number | null;
    radiusMiles?: number | null;
    utcOffsetMinutes?: number;
    hideClosed?: boolean;
    page?: number;
    pageSize?: number;
  }): Promise<PharmacySearchResponse> {
    return apiRequest<PharmacySearchResponse>(
      `/api/pharmacies${buildQuery({
        utcOffsetMinutes: getUserUtcOffsetMinutes(),
        ...params,
      })}`
    );
  },
  byMedicine(params: {
    medicineId: number;
    latitude?: number | null;
    longitude?: number | null;
    utcOffsetMinutes?: number;
    hideClosed?: boolean;
    sortBy?: 'distance' | 'price';
  }): Promise<PharmacyMedicineListing[]> {
    return apiRequest<PharmacyMedicineListing[]>(
      `/api/pharmacies/by-medicine${buildQuery({
        utcOffsetMinutes: getUserUtcOffsetMinutes(),
        ...params,
      })}`
    );
  },
  getById(
    id: number,
    params: { latitude?: number | null; longitude?: number | null; utcOffsetMinutes?: number } = {}
  ): Promise<PharmacyItem> {
    return apiRequest<PharmacyItem>(
      `/api/pharmacies/${id}${buildQuery({
        utcOffsetMinutes: getUserUtcOffsetMinutes(),
        ...params,
      })}`
    );
  },
};

export const listingsApi = {
  getById(id: number): Promise<ListingSummary> {
    return apiRequest<ListingSummary>(`/api/listings/${id}`);
  },
  getByProvider(providerId: number): Promise<ProviderListingItem[]> {
    return apiRequest<ProviderListingItem[]>(`/api/listings/by-provider/${providerId}`);
  },
};

export const reservationsApi = {
  create(listingId: number): Promise<ReservationItem> {
    return apiRequest<ReservationItem>('/api/reservations', {
      method: 'POST',
      body: JSON.stringify({ listingId }),
    });
  },
  getMine(): Promise<ReservationItem[]> {
    return apiRequest<ReservationItem[]>('/api/reservations/mine');
  },
  cancel(reservationId: number): Promise<void> {
    return apiRequest<void>(`/api/reservations/${reservationId}`, {
      method: 'DELETE',
    });
  },
};

export const waitlistsApi = {
  add(payload: {
    medicineId: number;
    latitude?: number;
    longitude?: number;
    maxRadiusMiles: number;
  }): Promise<WaitlistItem> {
    return apiRequest<WaitlistItem>('/api/waitlists', {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },
  getMine(): Promise<WaitlistItem[]> {
    return apiRequest<WaitlistItem[]>('/api/waitlists/mine');
  },
  getNotifications(): Promise<WaitlistNotification[]> {
    return apiRequest<WaitlistNotification[]>('/api/waitlists/notifications');
  },
  remove(waitlistId: number): Promise<void> {
    return apiRequest<void>(`/api/waitlists/${waitlistId}`, {
      method: 'DELETE',
    });
  },
};

export const reportsApi = {
  getCategories(): Promise<string[]> {
    return apiRequest<string[]>('/api/reports/categories');
  },
  uploadPhoto(file: File): Promise<{ photoUrl: string }> {
    const formData = new FormData();
    formData.append('file', file);
    return apiRequest<{ photoUrl: string }>('/api/uploads/report-photo', {
      method: 'POST',
      body: formData,
    });
  },
  create(payload: {
    reservationId?: number | null;
    listingId: number;
    issueType: string;
    photoUrl?: string | null;
  }): Promise<UserReportItem> {
    return apiRequest<UserReportItem>('/api/reports', {
      method: 'POST',
      body: JSON.stringify(payload),
    });
  },
  getMine(): Promise<UserReportItem[]> {
    return apiRequest<UserReportItem[]>('/api/reports/mine');
  },
};

export const shortagesApi = {
  getActive(): Promise<ShortageAlert[]> {
    return apiRequest<ShortageAlert[]>('/api/shortages');
  },
};

export const locationsApi = {
  save(latitude: number, longitude: number): Promise<{ locationId: number; latitude: number; longitude: number; recordedAt: string }> {
    return apiRequest('/api/locations', {
      method: 'POST',
      body: JSON.stringify({ latitude, longitude }),
    });
  },
  getMine(): Promise<Array<{ locationId: number; latitude: number; longitude: number; recordedAt: string }>> {
    return apiRequest('/api/locations/mine');
  },
};
