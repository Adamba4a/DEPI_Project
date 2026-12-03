import { getStoredAuth } from '@/lib/api';

const STORAGE_PREFIX = 'medicine_finder_past_searches_';
const MAX_HISTORY = 10;

function getKey(): string {
  const auth = getStoredAuth();
  return `${STORAGE_PREFIX}${auth ? auth.patientId : 'guest'}`;
}

export interface PastSearchEntry {
  term: string;
  searchedAt: string;
}

export function getPastSearches(): PastSearchEntry[] {
  try {
    const raw = localStorage.getItem(getKey());
    return raw ? (JSON.parse(raw) as PastSearchEntry[]) : [];
  } catch {
    return [];
  }
}

export function recordPastSearch(term: string): void {
  const cleaned = term.trim();
  if (!cleaned) return;

  const existing = getPastSearches().filter(
    (entry) => entry.term.toLowerCase() !== cleaned.toLowerCase()
  );
  const updated: PastSearchEntry[] = [
    { term: cleaned, searchedAt: new Date().toISOString() },
    ...existing,
  ].slice(0, MAX_HISTORY);

  localStorage.setItem(getKey(), JSON.stringify(updated));
}

export function clearPastSearches(): void {
  localStorage.removeItem(getKey());
}
