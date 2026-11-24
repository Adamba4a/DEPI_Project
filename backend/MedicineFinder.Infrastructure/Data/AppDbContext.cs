using Microsoft.EntityFrameworkCore;
using MedicineFinder.Core.Models;

namespace MedicineFinder.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    // ─── DbSets ──────────────────────────────────────────
    public DbSet<ActiveIngredient> ActiveIngredients => Set<ActiveIngredient>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<Provider> Providers => Set<Provider>();
    public DbSet<OperatingHours> OperatingHours => Set<OperatingHours>();
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<Alternative> Alternatives => Set<Alternative>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<ShortagePrediction> ShortagePredictions => Set<ShortagePrediction>();
    public DbSet<PriceObservation> PriceObservations => Set<PriceObservation>();
    public DbSet<AvailabilityObservation> AvailabilityObservations => Set<AvailabilityObservation>();
    public DbSet<StockHistory> StockHistories => Set<StockHistory>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<UserLocation> UserLocations => Set<UserLocation>();
    public DbSet<IssueReport> IssueReports => Set<IssueReport>();
    public DbSet<Waitlist> Waitlists => Set<Waitlist>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // ─── ActiveIngredient ────────────────────────────
        modelBuilder.Entity<ActiveIngredient>(e =>
        {
            e.ToTable("active_ingredient");
            e.HasKey(x => x.IngredientId);
            e.Property(x => x.IngredientId).HasColumnName("ingredient_id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
        });

        // ─── Medicine ────────────────────────────────────
        modelBuilder.Entity<Medicine>(e =>
        {
            e.ToTable("medicine");
            e.HasKey(x => x.MedicineId);
            e.Property(x => x.MedicineId).HasColumnName("medicine_id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
            e.Property(x => x.BrandName).HasColumnName("brand_name").HasMaxLength(255);
            e.Property(x => x.IngredientId).HasColumnName("ingredient_id");
            e.Property(x => x.DosageStrength).HasColumnName("dosage_strength").HasMaxLength(100);
            e.Property(x => x.Route).HasColumnName("route").HasMaxLength(100);
            e.Property(x => x.DosageForm).HasColumnName("dosage_form").HasMaxLength(100);

            e.HasOne(x => x.Ingredient)
                .WithMany(x => x.Medicines)
                .HasForeignKey(x => x.IngredientId);
        });

        // ─── Provider ────────────────────────────────────
        modelBuilder.Entity<Provider>(e =>
        {
            e.ToTable("provider");
            e.HasKey(x => x.ProviderId);
            e.Property(x => x.ProviderId).HasColumnName("provider_id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
            e.Property(x => x.City).HasColumnName("city").HasMaxLength(255);
            e.Property(x => x.Address).HasColumnName("address").HasMaxLength(500);
            e.Property(x => x.Latitude).HasColumnName("latitude").HasPrecision(10, 7);
            e.Property(x => x.Longitude).HasColumnName("longitude").HasPrecision(10, 7);
        });

        // ─── OperatingHours ──────────────────────────────
        modelBuilder.Entity<OperatingHours>(e =>
        {
            e.ToTable("operating_hours");
            e.HasKey(x => x.HoursId);
            e.Property(x => x.HoursId).HasColumnName("hours_id");
            e.Property(x => x.ProviderId).HasColumnName("provider_id");
            e.Property(x => x.DayOfWeek).HasColumnName("day_of_week");
            e.Property(x => x.OpenTime).HasColumnName("open_time");
            e.Property(x => x.CloseTime).HasColumnName("close_time");

            e.HasOne(x => x.Provider)
                .WithMany(x => x.OperatingHours)
                .HasForeignKey(x => x.ProviderId);
        });

        // ─── Listing ─────────────────────────────────────
        modelBuilder.Entity<Listing>(e =>
        {
            e.ToTable("listing");
            e.HasKey(x => x.ListingId);
            e.Property(x => x.ListingId).HasColumnName("listing_id");
            e.Property(x => x.MedicineId).HasColumnName("medicine_id");
            e.Property(x => x.Price).HasColumnName("price").HasPrecision(10, 2);
            e.Property(x => x.ProviderId).HasColumnName("provider_id");

            e.HasOne(x => x.Medicine).WithMany(x => x.Listings).HasForeignKey(x => x.MedicineId);
            e.HasOne(x => x.Provider).WithMany(x => x.Listings).HasForeignKey(x => x.ProviderId);
        });

        // ─── Alternative ─────────────────────────────────
        modelBuilder.Entity<Alternative>(e =>
        {
            e.ToTable("alternative");
            e.HasKey(x => x.AlternativeId);
            e.Property(x => x.AlternativeId).HasColumnName("alternative_id");
            e.Property(x => x.MedicineId).HasColumnName("medicine_id");
            e.Property(x => x.AltMedicineId).HasColumnName("alt_medicine_id");

            e.HasOne(x => x.Medicine)
                .WithMany(x => x.AlternativesAsSource)
                .HasForeignKey(x => x.MedicineId)
                .OnDelete(DeleteBehavior.Restrict);

            e.HasOne(x => x.AltMedicine)
                .WithMany()
                .HasForeignKey(x => x.AltMedicineId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // ─── Patient ─────────────────────────────────────
        modelBuilder.Entity<Patient>(e =>
        {
            e.ToTable("patient");
            e.HasKey(x => x.PatientId);
            e.Property(x => x.PatientId).HasColumnName("patient_id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
            e.Property(x => x.Username).HasColumnName("username").HasMaxLength(255);
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(255);
            e.Property(x => x.Age).HasColumnName("age");
            e.Property(x => x.ChronicDiseases).HasColumnName("chronic_diseases");

            e.HasIndex(x => x.Username).IsUnique();
        });

        // ─── ShortagePrediction ──────────────────────────
        modelBuilder.Entity<ShortagePrediction>(e =>
        {
            e.ToTable("shortage_predictions");
            e.HasKey(x => x.ShortageId);
            e.Property(x => x.ShortageId).HasColumnName("shortage_id");
            e.Property(x => x.MedicineId).HasColumnName("medicine_id");
            e.Property(x => x.DetectedAt).HasColumnName("detected_at");
            e.Property(x => x.ResolvedAt).HasColumnName("resolved_at");
            e.Property(x => x.Severity).HasColumnName("severity").HasMaxLength(50);

            e.HasOne(x => x.Medicine).WithMany(x => x.ShortagePredictions).HasForeignKey(x => x.MedicineId);
        });

        // ─── PriceObservation ────────────────────────────
        modelBuilder.Entity<PriceObservation>(e =>
        {
            e.ToTable("price_observation");
            e.HasKey(x => x.PriceId);
            e.Property(x => x.PriceId).HasColumnName("price_id");
            e.Property(x => x.ListingId).HasColumnName("listing_id");
            e.Property(x => x.Price).HasColumnName("price").HasPrecision(10, 2);
            e.Property(x => x.DateTime).HasColumnName("datetime");

            e.HasOne(x => x.Listing).WithMany(x => x.PriceObservations).HasForeignKey(x => x.ListingId);
        });

        // ─── AvailabilityObservation ─────────────────────
        modelBuilder.Entity<AvailabilityObservation>(e =>
        {
            e.ToTable("availability_observation");
            e.HasKey(x => x.AvailabilityId);
            e.Property(x => x.AvailabilityId).HasColumnName("availability_id");
            e.Property(x => x.ListingId).HasColumnName("listing_id");
            e.Property(x => x.IsAvailable).HasColumnName("is_available");
            e.Property(x => x.ObservedAt).HasColumnName("observed_at");

            e.HasOne(x => x.Listing).WithMany(x => x.AvailabilityObservations).HasForeignKey(x => x.ListingId);
        });

        // ─── StockHistory ────────────────────────────────
        modelBuilder.Entity<StockHistory>(e =>
        {
            e.ToTable("stock_history");
            e.HasKey(x => x.StockId);
            e.Property(x => x.StockId).HasColumnName("stock_id");
            e.Property(x => x.ListingId).HasColumnName("listing_id");
            e.Property(x => x.Quantity).HasColumnName("quantity");
            e.Property(x => x.ChangeType).HasColumnName("change_type").HasMaxLength(50);
            e.Property(x => x.RecordedAt).HasColumnName("recorded_at");

            e.HasOne(x => x.Listing).WithMany(x => x.StockHistories).HasForeignKey(x => x.ListingId);
        });

        // ─── Reservation ─────────────────────────────────
        modelBuilder.Entity<Reservation>(e =>
        {
            e.ToTable("reservation");
            e.HasKey(x => x.ReservationId);
            e.Property(x => x.ReservationId).HasColumnName("reservation_id");
            e.Property(x => x.PatientId).HasColumnName("patient_id");
            e.Property(x => x.ListingId).HasColumnName("listing_id");
            e.Property(x => x.ReservedAt).HasColumnName("reserved_at");

            e.HasOne(x => x.Patient).WithMany(x => x.Reservations).HasForeignKey(x => x.PatientId);
            e.HasOne(x => x.Listing).WithMany(x => x.Reservations).HasForeignKey(x => x.ListingId);
        });

        // ─── Session ─────────────────────────────────────
        modelBuilder.Entity<Session>(e =>
        {
            e.ToTable("session");
            e.HasKey(x => x.SessionId);
            e.Property(x => x.SessionId).HasColumnName("session_id");
            e.Property(x => x.PatientId).HasColumnName("patient_id");
            e.Property(x => x.JwtToken).HasColumnName("jwt_token");
            e.Property(x => x.CreatedAt).HasColumnName("created_at");
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at");

            e.HasOne(x => x.Patient).WithMany(x => x.Sessions).HasForeignKey(x => x.PatientId);
        });

        // ─── UserLocation ────────────────────────────────
        modelBuilder.Entity<UserLocation>(e =>
        {
            e.ToTable("user_location");
            e.HasKey(x => x.LocationId);
            e.Property(x => x.LocationId).HasColumnName("location_id");
            e.Property(x => x.PatientId).HasColumnName("patient_id");
            e.Property(x => x.Latitude).HasColumnName("latitude").HasPrecision(10, 7);
            e.Property(x => x.Longitude).HasColumnName("longitude").HasPrecision(10, 7);
            e.Property(x => x.RecordedAt).HasColumnName("recorded_at");

            e.HasOne(x => x.Patient).WithMany(x => x.Locations).HasForeignKey(x => x.PatientId);
        });

        // ─── IssueReport ─────────────────────────────────
        modelBuilder.Entity<IssueReport>(e =>
        {
            e.ToTable("issue_report");
            e.HasKey(x => x.ReportId);
            e.Property(x => x.ReportId).HasColumnName("report_id");
            e.Property(x => x.PatientId).HasColumnName("patient_id");
            e.Property(x => x.ReservationId).HasColumnName("reservation_id");
            e.Property(x => x.Listable).HasColumnName("listable");
            e.Property(x => x.IssueType).HasColumnName("issue_type").HasMaxLength(100);
            e.Property(x => x.PlainSet).HasColumnName("plain_set");
            e.Property(x => x.ReportedAt).HasColumnName("reported_at");

            e.HasOne(x => x.Patient).WithMany(x => x.IssueReports).HasForeignKey(x => x.PatientId);
            e.HasOne(x => x.Reservation).WithMany(x => x.IssueReports).HasForeignKey(x => x.ReservationId);
        });

        // ─── Waitlist ────────────────────────────────────
        modelBuilder.Entity<Waitlist>(e =>
        {
            e.ToTable("waitlist");
            e.HasKey(x => x.WaitlistId);
            e.Property(x => x.WaitlistId).HasColumnName("waitlist_id");
            e.Property(x => x.PatientId).HasColumnName("patient_id");
            e.Property(x => x.MedicineId).HasColumnName("medicine_id");
            e.Property(x => x.LocationId).HasColumnName("location_id");
            e.Property(x => x.MaxRadiusMiles).HasColumnName("max_radius_miles").HasPrecision(10, 2);
            e.Property(x => x.CreatedAt).HasColumnName("created_at");

            e.HasOne(x => x.Patient).WithMany(x => x.Waitlists).HasForeignKey(x => x.PatientId);
            e.HasOne(x => x.Medicine).WithMany(x => x.Waitlists).HasForeignKey(x => x.MedicineId);
            e.HasOne(x => x.Location).WithMany(x => x.Waitlists).HasForeignKey(x => x.LocationId);
        });
    }
}
