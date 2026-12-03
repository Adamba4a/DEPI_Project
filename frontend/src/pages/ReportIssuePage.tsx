import { useEffect, useState, type ChangeEvent, type FormEvent } from 'react';
import { Link, useSearchParams } from 'react-router-dom';
import { ApiError, listingsApi, pharmaciesApi, reportsApi } from '@/lib/api';
import type {
  ListingSummary,
  PharmacyItem,
  ProviderListingItem,
  UserReportItem,
} from '@/types';

export function ReportIssuePage() {
  const [searchParams] = useSearchParams();
  const initialListingId = Number(searchParams.get('listingId') ?? '');
  const initialReservationId = Number(searchParams.get('reservationId') ?? '');
  const initialProviderId = Number(searchParams.get('providerId') ?? '');

  const [categories, setCategories] = useState<string[]>([
    'Item out of stock',
    'Pharmacy was closed',
    'Price did not match',
    'Reservation not honored',
    'Packaging concern',
    'Other',
  ]);
  const [pharmacies, setPharmacies] = useState<PharmacyItem[]>([]);
  const [selectedProviderId, setSelectedProviderId] = useState<number>(
    Number.isInteger(initialProviderId) && initialProviderId > 0 ? initialProviderId : 0
  );
  const [providerListings, setProviderListings] = useState<ProviderListingItem[]>([]);
  const [listingId, setListingId] = useState<number>(
    Number.isInteger(initialListingId) && initialListingId > 0 ? initialListingId : 0
  );
  const [listingPreview, setListingPreview] = useState<ListingSummary | null>(null);

  const [issueType, setIssueType] = useState<string>('Item out of stock');
  const [photoFile, setPhotoFile] = useState<File | null>(null);
  const [photoPreviewUrl, setPhotoPreviewUrl] = useState<string | null>(null);

  const [myReports, setMyReports] = useState<UserReportItem[]>([]);
  const [submitting, setSubmitting] = useState(false);
  const [submittedConfirmation, setSubmittedConfirmation] = useState<UserReportItem | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;
    Promise.all([
      reportsApi.getCategories().catch(() => null),
      pharmaciesApi.search({ page: 1, pageSize: 50 }).catch(() => null),
      reportsApi.getMine().catch(() => []),
      Number.isInteger(initialListingId) && initialListingId > 0
        ? listingsApi.getById(initialListingId).catch(() => null)
        : Promise.resolve(null),
    ]).then(([cats, pharms, reports, listing]) => {
      if (cancelled) return;
      if (cats && cats.length > 0) {
        setCategories(cats);
        setIssueType(cats[0]);
      }
      if (pharms) setPharmacies(pharms.items);
      setMyReports(reports);
      if (listing) {
        setListingPreview(listing);
        setSelectedProviderId(listing.providerId);
        setListingId(listing.listingId);
      }
    });

    return () => {
      cancelled = true;
    };
  }, [initialListingId]);

  useEffect(() => {
    if (!selectedProviderId) {
      setProviderListings([]);
      return;
    }
    let cancelled = false;
    listingsApi
      .getByProvider(selectedProviderId)
      .then((items) => {
        if (!cancelled) {
          setProviderListings(items);
          if (!listingId && items.length > 0) {
            setListingId(items[0].listingId);
          }
        }
      })
      .catch(() => {
        if (!cancelled) setProviderListings([]);
      });
    return () => {
      cancelled = true;
    };
  }, [selectedProviderId, listingId]);

  const handlePhotoChange = (e: ChangeEvent<HTMLInputElement>) => {
    const file = e.target.files?.[0] ?? null;
    setPhotoFile(file);
    if (photoPreviewUrl) URL.revokeObjectURL(photoPreviewUrl);
    setPhotoPreviewUrl(file ? URL.createObjectURL(file) : null);
  };

  const handleSubmit = async (e: FormEvent) => {
    e.preventDefault();
    setError(null);
    setSubmittedConfirmation(null);

    if (!listingId) {
      setError('Please select a pharmacy and medicine listing to report.');
      return;
    }

    setSubmitting(true);
    try {
      let uploadedPhotoUrl: string | null = null;
      if (photoFile) {
        const uploaded = await reportsApi.uploadPhoto(photoFile);
        uploadedPhotoUrl = uploaded.photoUrl;
      }

      const created = await reportsApi.create({
        reservationId:
          Number.isInteger(initialReservationId) && initialReservationId > 0
            ? initialReservationId
            : null,
        listingId,
        issueType,
        photoUrl: uploadedPhotoUrl,
      });

      setSubmittedConfirmation(created);
      setPhotoFile(null);
      if (photoPreviewUrl) URL.revokeObjectURL(photoPreviewUrl);
      setPhotoPreviewUrl(null);
      setMyReports(await reportsApi.getMine());
    } catch (err) {
      setError(err instanceof ApiError ? err.message : 'Could not submit your report.');
    } finally {
      setSubmitting(false);
    }
  };

  return (
    <div style={{ display: 'flex', flexDirection: 'column', gap: '1.5rem' }}>
      <section className="card auth-card" style={{ maxWidth: '700px' }}>
        <h1>Report Inaccurate Listing or Reservation Issue</h1>
        <p className="field-hint" style={{ marginBottom: '1.25rem' }}>
          Help keep pharmacy stock and price data honest. Optionally attach a photo (e.g., a closed sign or shelf).
        </p>

        {submittedConfirmation && (
          <div className="alert alert-success" role="status" style={{ marginBottom: '1rem' }}>
            <strong>Feedback Submitted &mdash; Thank You!</strong> Report #{submittedConfirmation.reportId} logged for{' '}
            {submittedConfirmation.medicineName} at {submittedConfirmation.pharmacyName} (
            {submittedConfirmation.issueType}).
          </div>
        )}

        {error && (
          <div className="alert alert-error" role="alert" style={{ marginBottom: '1rem' }}>
            {error}
          </div>
        )}

        <form className="form-grid" onSubmit={handleSubmit}>
          {listingPreview ? (
            <div className="surface-blue">
              <strong>Reporting Listing #{listingPreview.listingId}:</strong> {listingPreview.medicineName} at{' '}
              <strong>{listingPreview.pharmacyName}</strong>
              {Number.isInteger(initialReservationId) && initialReservationId > 0 && (
                <div className="field-hint">Linked to Digital Receipt #{initialReservationId}</div>
              )}
            </div>
          ) : (
            <>
              <div className="field-group">
                <label htmlFor="report-pharmacy" className="field-label">
                  Pharmacy <span className="required-mark" aria-hidden="true">*</span>
                </label>
                <select
                  id="report-pharmacy"
                  className="input-control"
                  value={selectedProviderId}
                  onChange={(e) => {
                    setSelectedProviderId(Number(e.target.value));
                    setListingId(0);
                  }}
                  required
                >
                  <option value={0}>Select a pharmacy...</option>
                  {pharmacies.map((p) => (
                    <option key={p.providerId} value={p.providerId}>
                      {p.name}{p.city ? ` (${p.city})` : ''}
                    </option>
                  ))}
                </select>
              </div>

              <div className="field-group">
                <label htmlFor="report-listing" className="field-label">
                  Medicine Listing <span className="required-mark" aria-hidden="true">*</span>
                </label>
                <select
                  id="report-listing"
                  className="input-control"
                  value={listingId}
                  onChange={(e) => setListingId(Number(e.target.value))}
                  disabled={!selectedProviderId || providerListings.length === 0}
                  required
                >
                  <option value={0}>
                    {selectedProviderId ? 'Select a medicine listing...' : 'Select a pharmacy first'}
                  </option>
                  {providerListings.map((l) => (
                    <option key={l.listingId} value={l.listingId}>
                      {l.medicineName} {l.dosageStrength ?? ''} — EGP {l.price.toFixed(2)}
                    </option>
                  ))}
                </select>
              </div>
            </>
          )}

          <div className="field-group">
            <label htmlFor="report-issue-type" className="field-label">
              Issue Category <span className="required-mark" aria-hidden="true">*</span>
            </label>
            <select
              id="report-issue-type"
              className="input-control"
              value={issueType}
              onChange={(e) => setIssueType(e.target.value)}
              required
            >
              {categories.map((cat) => (
                <option key={cat} value={cat}>
                  {cat}
                </option>
              ))}
            </select>
          </div>

          <div className="field-group">
            <label htmlFor="report-photo" className="field-label">
              Photo Evidence <span className="optional-badge">Optional</span>
            </label>
            <input
              id="report-photo"
              type="file"
              accept=".jpg,.jpeg,.png,.webp,image/jpeg,image/png,image/webp"
              className="input-control"
              onChange={handlePhotoChange}
            />
            <p className="field-hint">Optional JPG, PNG, or WEBP up to 5 MB (e.g., closed sign or receipt).</p>
            {photoPreviewUrl && (
              <img src={photoPreviewUrl} alt="Selected report evidence preview" className="report-photo-preview" />
            )}
          </div>

          <div style={{ display: 'flex', gap: '0.75rem', flexWrap: 'wrap' }}>
            <button type="submit" className="btn btn-primary" disabled={submitting}>
              {submitting ? 'Submitting report...' : 'Submit Report'}
            </button>
            <Link to="/reservations" className="btn btn-outline">
              Back to Reservations
            </Link>
          </div>
        </form>
      </section>

      <section className="card" aria-labelledby="my-reports-heading">
        <h2 id="my-reports-heading">My Submitted Reports</h2>
        {myReports.length === 0 ? (
          <p className="field-hint" style={{ margin: 0 }}>
            You haven&apos;t submitted any reports yet.
          </p>
        ) : (
          <div className="results-grid">
            {myReports.map((rep) => (
              <article key={rep.reportId} className="surface-blue">
                <strong>{rep.issueType}</strong>
                <p className="field-hint" style={{ margin: '0.25rem 0 0.5rem' }}>
                  {rep.medicineName} at <strong>{rep.pharmacyName}</strong>
                  {rep.reservationId ? ` · Receipt #${rep.reservationId}` : ''}
                  <br />
                  Submitted {new Date(rep.reportedAt).toLocaleString()}
                </p>
                {rep.photoUrl && (
                  <a href={rep.photoUrl} target="_blank" rel="noreferrer">
                    View attached photo ↗
                  </a>
                )}
              </article>
            ))}
          </div>
        )}
      </section>
    </div>
  );
}
