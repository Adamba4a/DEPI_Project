export interface AuthUser {
  patientId: number;
  name: string;
  username: string;
  token: string;
  expiresAt: string;
}

export interface PatientProfile {
  patientId: number;
  name: string;
  username: string;
  age: number | null;
  chronicDiseases: string | null;
}

export interface RegisterPayload {
  name: string;
  username: string;
  password: string;
  age: number;
  chronicDiseases?: string | null;
}

export interface LoginPayload {
  username: string;
  password: string;
}

export interface MedicineItem {
  medicineId: number;
  name: string;
  brandName: string | null;
  dosageStrength: string | null;
  route: string | null;
  dosageForm: string | null;
  ingredientName: string | null;
  lowestPrice: number | null;
  availableProviderCount: number;
}

export interface MedicineSuggestion {
  medicineId: number;
  name: string;
  brandName: string | null;
  ingredientName: string | null;
  dosageStrength: string | null;
  dosageForm: string | null;
  lowestPrice: number | null;
  availableProviderCount: number;
  matchType: 'Name' | 'Brand' | 'Ingredient' | string;
}

export interface MedicineSearchResponse {
  items: MedicineItem[];
  total: number;
  page: number;
  pageSize: number;
}

export interface AlternativeMedicine {
  medicineId: number;
  name: string;
  brandName: string | null;
  dosageStrength: string | null;
  route: string | null;
  dosageForm: string | null;
  ingredientName: string | null;
  lowestPrice: number | null;
  availableProviderCount: number;
  closestDistanceMiles: number | null;
  closestPharmacyName: string | null;
  closestListingId: number | null;
}

export interface ProviderSummary {
  providerId: number;
  name: string;
  city: string | null;
  address: string | null;
  latitude: number | null;
  longitude: number | null;
  isOpenNow: boolean;
  hoursStatus: string;
  todayHours: string;
  distanceMiles: number | null;
  distanceKm: number | null;
  estimatedDriveMinutes: number | null;
  estimatedWalkMinutes: number | null;
}

export interface ListingItem {
  listingId: number;
  price: number;
  stockQuantity: number;
  provider: ProviderSummary;
  isAvailable: boolean;
  lastObservedAt: string | null;
  isStale: boolean;
  freshnessStatus: string;
}

export interface MedicineDetail {
  medicineId: number;
  name: string;
  brandName: string | null;
  dosageStrength: string | null;
  route: string | null;
  dosageForm: string | null;
  ingredientName: string | null;
  alternatives: AlternativeMedicine[];
  listings: ListingItem[];
}

export interface OperatingHoursItem {
  dayOfWeek: number;
  openTime: string | null;
  closeTime: string | null;
  isClosed: boolean;
}

export interface PharmacyItem {
  providerId: number;
  name: string;
  city: string | null;
  address: string | null;
  latitude: number | null;
  longitude: number | null;
  isOpenNow: boolean;
  hoursStatus: string;
  todayHours: string;
  distanceMiles: number | null;
  distanceKm: number | null;
  estimatedDriveMinutes: number | null;
  estimatedWalkMinutes: number | null;
  operatingHours: OperatingHoursItem[];
}

export interface PharmacySearchResponse {
  items: PharmacyItem[];
  total: number;
  page: number;
  pageSize: number;
}

export interface PharmacyMedicineListing {
  listingId: number;
  medicineId: number;
  medicineName: string;
  price: number;
  stockQuantity: number;
  isAvailable: boolean;
  providerId: number;
  pharmacyName: string;
  city: string | null;
  address: string | null;
  latitude: number | null;
  longitude: number | null;
  isOpenNow: boolean;
  hoursStatus: string;
  todayHours: string;
  distanceMiles: number | null;
  distanceKm: number | null;
  estimatedDriveMinutes: number | null;
  estimatedWalkMinutes: number | null;
  lastObservedAt: string | null;
  isStale: boolean;
  freshnessStatus: string;
}

export interface ListingSummary {
  listingId: number;
  medicineId: number;
  medicineName: string;
  dosageStrength: string | null;
  providerId: number;
  pharmacyName: string;
  address: string | null;
  city: string | null;
  price: number;
  stockQuantity: number;
  isAvailable: boolean;
}

export interface ProviderListingItem {
  listingId: number;
  medicineId: number;
  medicineName: string;
  dosageStrength: string | null;
  price: number;
  stockQuantity: number;
  isAvailable: boolean;
}

export interface ReservationItem {
  reservationId: number;
  listingId: number;
  medicineId: number;
  providerId: number;
  medicineName: string;
  pharmacyName: string;
  pharmacyAddress: string | null;
  price: number;
  status: string;
  reservedAt: string;
}

export interface WaitlistMatch {
  listingId: number;
  medicineId: number;
  medicineName: string;
  providerId: number;
  pharmacyName: string;
  address: string | null;
  price: number;
  distanceMiles: number | null;
  isOpenNow: boolean;
  reservationDeepLink: string;
}

export interface WaitlistItem {
  waitlistId: number;
  medicineId: number;
  medicineName: string;
  locationId: number;
  latitude: number;
  longitude: number;
  maxRadiusMiles: number | null;
  createdAt: string;
  matches: WaitlistMatch[];
}

export interface WaitlistNotification {
  notificationId: string;
  waitlistId: number;
  medicineId: number;
  medicineName: string;
  listingId: number;
  providerId: number;
  pharmacyName: string;
  price: number;
  distanceMiles: number;
  message: string;
  reservationDeepLink: string;
  triggeredAt: string;
}

export interface UserReportItem {
  reportId: number;
  patientId: number;
  reservationId: number | null;
  listingId: number;
  medicineName: string;
  pharmacyName: string;
  issueType: string;
  photoUrl: string | null;
  reportedAt: string;
}

export interface ShortageAlert {
  shortageId: number;
  medicineId: number;
  medicineName: string;
  brandName: string | null;
  ingredientName: string | null;
  severity: string | null;
  detectedAt: string | null;
}

export interface ApiErrorBody {
  error?: string;
  title?: string;
  errors?: Record<string, string[]>;
}
