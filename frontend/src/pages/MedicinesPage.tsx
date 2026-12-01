import { useEffect, useState } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { MedicineSearchBar } from '@/components/medicine/MedicineSearchBar';
import { ApiError, medicinesApi } from '@/lib/api';
import type { MedicineItem } from '@/types';

export function MedicinesPage() {
  const [searchParams, setSearchParams] = useSearchParams();
  const queryParam = searchParams.get('query') ?? '';
  const formParam = searchParams.get('dosageForm') ?? '';
  const routeParam = searchParams.get('route') ?? '';

  const [items, setItems] = useState<MedicineItem[]>([]);
  const [total, setTotal] = useState(0);
  const [loading, setLoading] = useState(true);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    setLoading(true);
    setError(null);

    medicinesApi
      .search({
        query: queryParam || undefined,
        dosageForm: formParam || undefined,
        route: routeParam || undefined,
        page: 1,
        pageSize: 25,
      })
      .then((res) => {
        if (!cancelled) {
          setItems(res.items);
          setTotal(res.total);
        }
      })
      .catch((err) => {
        if (!cancelled) {
          setError(err instanceof ApiError ? err.message : 'Unable to search medicines.');
        }
      })
      .finally(() => {
        if (!cancelled) setLoading(false);
      });

    return () => {
      cancelled = true;
    };
  }, [queryParam, formParam, routeParam]);

  const updateFilter = (key: string, value: string) => {
    const next = new URLSearchParams(searchParams);
    if (value) next.set(key, value);
    else next.delete(key);
    setSearchParams(next);
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      <section className="card">
        <h1>Search Medicines</h1>
        <MedicineSearchBar
          initialQuery={queryParam}
          onSearchSubmit={(q) => updateFilter('query', q)}
        />

        <div className="filter-bar">
          <div className="field-group" style={{ minWidth: '180px' }}>
            <label htmlFor="filter-form" className="field-label">
              Dosage Form
            </label>
            <select
              id="filter-form"
              className="input-control"
              value={formParam}
              onChange={(e) => updateFilter('dosageForm', e.target.value)}
            >
              <option value="">All forms</option>
              <option value="Tablet">Tablet</option>
              <option value="Capsule">Capsule</option>
              <option value="Syrup">Syrup</option>
              <option value="Injection">Injection</option>
            </select>
          </div>

          <div className="field-group" style={{ minWidth: '180px' }}>
            <label htmlFor="filter-route" className="field-label">
              Route
            </label>
            <select
              id="filter-route"
              className="input-control"
              value={routeParam}
              onChange={(e) => updateFilter('route', e.target.value)}
            >
              <option value="">All routes</option>
              <option value="Oral">Oral</option>
              <option value="Topical">Topical</option>
              <option value="IV">IV</option>
            </select>
          </div>
        </div>
      </section>

      {error && (
        <div className="alert alert-error" role="alert">
          {error}
        </div>
      )}

      {loading ? (
        <div className="card">
          <p className="field-hint" style={{ margin: 0 }}>
            Searching drug catalog...
          </p>
        </div>
      ) : (
        <section aria-label="Search results">
          <p className="field-hint" style={{ marginBottom: '0.75rem' }}>
            Showing {items.length} of {total} medication(s)
            {queryParam ? ` matching "${queryParam}"` : ''}.
          </p>

          {items.length === 0 ? (
            <div className="card">
              <p style={{ margin: 0 }}>No medications matched your filters. Try searching by active ingredient.</p>
            </div>
          ) : (
            <div className="results-grid">
              {items.map((med) => (
                <article key={med.medicineId} className="card result-card">
                  <div style={{ display: 'flex', justifyContent: 'space-between', gap: '0.75rem', alignItems: 'flex-start' }}>
                    <div>
                      <h2 style={{ marginBottom: '0.25rem' }}>{med.name}</h2>
                      <p className="field-hint" style={{ margin: 0 }}>
                        {[med.brandName, med.dosageStrength, med.dosageForm, med.route].filter(Boolean).join(' · ')}
                      </p>
                    </div>
                    <span
                      className={`status-badge ${med.availableProviderCount > 0 ? 'status-available' : 'status-unavailable'}`}
                    >
                      {med.availableProviderCount > 0 ? `✓ ${med.availableProviderCount} in stock` : '✗ Out of stock'}
                    </span>
                  </div>

                  <p style={{ margin: '0.75rem 0' }}>
                    <strong>Active Ingredient:</strong> {med.ingredientName ?? 'Not specified'}
                    <br />
                    <strong>Lowest Price:</strong>{' '}
                    {med.lowestPrice !== null ? `EGP ${med.lowestPrice.toFixed(2)}` : 'Unavailable'}
                  </p>

                  <Link to={`/medicines/${med.medicineId}`} className="btn btn-primary">
                    Compare Pharmacies &amp; Hours
                  </Link>
                </article>
              ))}
            </div>
          )}
        </section>
      )}
    </div>
  );
}
