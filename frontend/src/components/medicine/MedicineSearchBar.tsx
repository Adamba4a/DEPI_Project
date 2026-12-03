import { useEffect, useId, useRef, useState, type FormEvent, type KeyboardEvent } from 'react';
import { useNavigate } from 'react-router-dom';
import { medicinesApi } from '@/lib/api';
import { recordPastSearch } from '@/lib/searchHistory';
import type { MedicineSuggestion } from '@/types';

interface MedicineSearchBarProps {
  initialQuery?: string;
  onSearchSubmit?: (query: string) => void;
  placeholder?: string;
}

export function MedicineSearchBar({
  initialQuery = '',
  onSearchSubmit,
  placeholder = 'Search by brand name (e.g., Panadol, Advil) or active ingredient (e.g., Paracetamol, Ibuprofen)',
}: MedicineSearchBarProps) {
  const navigate = useNavigate();
  const inputId = useId();
  const listboxId = useId();
  const containerRef = useRef<HTMLDivElement>(null);

  const [query, setQuery] = useState(initialQuery);
  const [suggestions, setSuggestions] = useState<MedicineSuggestion[]>([]);
  const [isOpen, setIsOpen] = useState(false);
  const [isLoading, setIsLoading] = useState(false);
  const [activeIndex, setActiveIndex] = useState(-1);

  useEffect(() => {
    setQuery(initialQuery);
  }, [initialQuery]);

  // Real-time predictive autocomplete once user types >= 3 characters
  useEffect(() => {
    const trimmed = query.trim();
    if (trimmed.length < 3) {
      setSuggestions([]);
      setIsOpen(false);
      setActiveIndex(-1);
      return;
    }

    let cancelled = false;
    const timer = window.setTimeout(async () => {
      setIsLoading(true);
      try {
        const items = await medicinesApi.suggest(trimmed, 8);
        if (!cancelled) {
          setSuggestions(items);
          setIsOpen(true);
          setActiveIndex(-1);
        }
      } catch {
        if (!cancelled) {
          setSuggestions([]);
        }
      } finally {
        if (!cancelled) setIsLoading(false);
      }
    }, 220);

    return () => {
      cancelled = true;
      window.clearTimeout(timer);
    };
  }, [query]);

  useEffect(() => {
    const onClickOutside = (event: MouseEvent) => {
      if (containerRef.current && !containerRef.current.contains(event.target as Node)) {
        setIsOpen(false);
      }
    };
    document.addEventListener('mousedown', onClickOutside);
    return () => document.removeEventListener('mousedown', onClickOutside);
  }, []);

  const selectSuggestion = (item: MedicineSuggestion) => {
    setIsOpen(false);
    setQuery(item.name);
    recordPastSearch(item.name);
    navigate(`/medicines/${item.medicineId}`);
  };

  const submitSearch = (e?: FormEvent) => {
    e?.preventDefault();
    setIsOpen(false);
    const trimmed = query.trim();
    if (trimmed) recordPastSearch(trimmed);
    if (onSearchSubmit) {
      onSearchSubmit(trimmed);
    } else {
      navigate(trimmed ? `/medicines?query=${encodeURIComponent(trimmed)}` : '/medicines');
    }
  };

  const handleKeyDown = (e: KeyboardEvent<HTMLInputElement>) => {
    if (!isOpen || suggestions.length === 0) return;

    if (e.key === 'ArrowDown') {
      e.preventDefault();
      setActiveIndex((prev) => (prev + 1) % suggestions.length);
    } else if (e.key === 'ArrowUp') {
      e.preventDefault();
      setActiveIndex((prev) => (prev <= 0 ? suggestions.length - 1 : prev - 1));
    } else if (e.key === 'Enter' && activeIndex >= 0) {
      e.preventDefault();
      selectSuggestion(suggestions[activeIndex]);
    } else if (e.key === 'Escape') {
      setIsOpen(false);
      setActiveIndex(-1);
    }
  };

  return (
    <div ref={containerRef} className="search-bar-wrapper">
      <form className="search-form" onSubmit={submitSearch} role="search">
        <div className="search-input-col">
          <label htmlFor={inputId} className="field-label">
            Search Medication (Brand Name or Active Ingredient)
          </label>
          <input
            id={inputId}
            type="search"
            className="input-control"
            value={query}
            onChange={(e) => setQuery(e.target.value)}
            onFocus={() => {
              if (query.trim().length >= 3 && suggestions.length > 0) setIsOpen(true);
            }}
            onKeyDown={handleKeyDown}
            placeholder={placeholder}
            role="combobox"
            aria-autocomplete="list"
            aria-expanded={isOpen}
            aria-controls={listboxId}
            aria-activedescendant={activeIndex >= 0 ? `${listboxId}-opt-${activeIndex}` : undefined}
          />
          <p className="field-hint" style={{ marginTop: '0.3rem' }}>
            {query.trim().length > 0 && query.trim().length < 3
              ? `Type ${3 - query.trim().length} more character(s) for live brand & ingredient suggestions.`
              : 'Live brand and active ingredient suggestions appear after 3 characters.'}
          </p>
        </div>

        <button type="submit" className="btn btn-primary search-submit-btn">
          Search
        </button>
      </form>

      {isOpen && (
        <div id={listboxId} role="listbox" className="autocomplete-dropdown" aria-label="Medicine suggestions">
          {isLoading && <div className="autocomplete-empty">Searching drug dictionary...</div>}

          {!isLoading && suggestions.length === 0 && (
            <div className="autocomplete-empty">
              No dictionary matches for &ldquo;{query.trim()}&rdquo;. Press Search to browse all medicines.
            </div>
          )}

          {!isLoading &&
            suggestions.map((item, idx) => (
              <button
                key={item.medicineId}
                id={`${listboxId}-opt-${idx}`}
                type="button"
                role="option"
                aria-selected={idx === activeIndex}
                className={`autocomplete-option${idx === activeIndex ? ' active' : ''}`}
                onClick={() => selectSuggestion(item)}
              >
                <div>
                  <strong>{item.name}</strong>
                  {item.brandName ? ` (${item.brandName})` : ''}
                  {item.dosageStrength ? ` · ${item.dosageStrength}` : ''}
                  {item.dosageForm ? ` ${item.dosageForm}` : ''}
                  <div className="autocomplete-meta">
                    {item.ingredientName ? `Ingredient: ${item.ingredientName}` : 'No ingredient listed'} ·{' '}
                    <span className="match-pill">Matched {item.matchType}</span>
                  </div>
                </div>
                <div className="autocomplete-price">
                  {item.lowestPrice !== null ? `From EGP ${item.lowestPrice.toFixed(2)}` : 'Check stock'}
                  <div className="autocomplete-meta">{item.availableProviderCount} in stock</div>
                </div>
              </button>
            ))}
        </div>
      )}
    </div>
  );
}
