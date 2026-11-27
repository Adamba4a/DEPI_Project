using Microsoft.EntityFrameworkCore;
using MedicineFinder.Core.Models;

namespace MedicineFinder.Infrastructure.Data;

public class AppDbContext : DbContext
{
    public AppDbContext(DbContextOptions<AppDbContext> options) : base(options) { }

    public DbSet<ActiveIngredient> ActiveIngredients => Set<ActiveIngredient>();
    public DbSet<Medicine> Medicines => Set<Medicine>();
    public DbSet<Provider> Providers => Set<Provider>();
    public DbSet<OperatingHours> OperatingHours => Set<OperatingHours>();
    public DbSet<Patient> Patients => Set<Patient>();
    public DbSet<Alternative> Alternatives => Set<Alternative>();
    public DbSet<ShortagePrediction> ShortagePredictions => Set<ShortagePrediction>();
    public DbSet<Listing> Listings => Set<Listing>();
    public DbSet<Session> Sessions => Set<Session>();
    public DbSet<UserLocation> UserLocations => Set<UserLocation>();
    public DbSet<StockHistory> StockHistories => Set<StockHistory>();
    public DbSet<Reservation> Reservations => Set<Reservation>();
    public DbSet<Waitlist> Waitlists => Set<Waitlist>();
    public DbSet<UserReport> UserReports => Set<UserReport>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.Entity<ActiveIngredient>(e =>
        {
            e.ToTable("INGREDIENT");
            e.HasKey(x => x.IngredientId);
            e.Property(x => x.IngredientId).HasColumnName("ingredient_id");
            e.Property(x => x.Name).HasColumnName("ingredient_name").HasMaxLength(255);
            e.HasIndex(x => x.Name).IsUnique();
        });

        modelBuilder.Entity<Medicine>(e =>
        {
            e.ToTable("MEDICINE");
            e.HasKey(x => x.MedicineId);
            e.Property(x => x.MedicineId).HasColumnName("medicine_id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
            e.Property(x => x.BrandName).HasColumnName("brand_name").HasMaxLength(255);
            e.Property(x => x.IngredientId).HasColumnName("ingredient_id");
            e.Property(x => x.DosageStrength).HasColumnName("dosage_strength").HasMaxLength(100);
            e.Property(x => x.Route).HasColumnName("route").HasMaxLength(100);
            e.Property(x => x.DosageForm).HasColumnName("dosage_form").HasMaxLength(100);
            e.HasOne(x => x.Ingredient).WithMany(x => x.Medicines).HasForeignKey(x => x.IngredientId);
        });

        modelBuilder.Entity<Provider>(e =>
        {
            e.ToTable("PROVIDER");
            e.HasKey(x => x.ProviderId);
            e.Property(x => x.ProviderId).HasColumnName("provider_id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
            e.Property(x => x.City).HasColumnName("city").HasMaxLength(100);
            e.Property(x => x.Address).HasColumnName("address").HasMaxLength(500);
            e.Property(x => x.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
            e.Property(x => x.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
            e.Property(x => x.IsClosed).HasColumnName("is_closed").HasDefaultValue(false);
        });

        modelBuilder.Entity<OperatingHours>(e =>
        {
            e.ToTable("PROVIDER_WORKING_HOURS");
            e.HasKey(x => x.HoursId);
            e.Property(x => x.HoursId).HasColumnName("working_hours_id");
            e.Property(x => x.ProviderId).HasColumnName("provider_id");
            e.Property(x => x.DayOfWeek).HasColumnName("day_of_week");
            e.Property(x => x.OpenTime).HasColumnName("open_time");
            e.Property(x => x.CloseTime).HasColumnName("close_time");
            e.Property(x => x.IsClosed).HasColumnName("is_closed").HasDefaultValue(false);
            e.HasIndex(x => new { x.ProviderId, x.DayOfWeek }).IsUnique();
            e.HasOne(x => x.Provider).WithMany(x => x.OperatingHours).HasForeignKey(x => x.ProviderId);
        });

        modelBuilder.Entity<Patient>(e =>
        {
            e.ToTable("PATIENT");
            e.HasKey(x => x.PatientId);
            e.Property(x => x.PatientId).HasColumnName("patient_id");
            e.Property(x => x.Name).HasColumnName("name").HasMaxLength(255);
            e.Property(x => x.Username).HasColumnName("username_email").HasMaxLength(255);
            e.Property(x => x.PasswordHash).HasColumnName("password_hash").HasMaxLength(255);
            e.Property(x => x.Age).HasColumnName("age");
            e.Property(x => x.ChronicDiseases).HasColumnName("chronic_diseases");
            e.HasIndex(x => x.Username).IsUnique();
        });

        modelBuilder.Entity<Alternative>(e =>
        {
            e.ToTable("ALTERNATIVE");
            e.HasKey(x => x.AlternativeId);
            e.Property(x => x.AlternativeId).HasColumnName("alternative_id");
            e.Property(x => x.MedicineId).HasColumnName("medicine_id");
            e.Property(x => x.AltMedicineId).HasColumnName("alt_medicine_id");
            e.HasIndex(x => new { x.MedicineId, x.AltMedicineId }).IsUnique();
            e.HasOne(x => x.Medicine).WithMany(x => x.AlternativesAsSource)
                .HasForeignKey(x => x.MedicineId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(x => x.AltMedicine).WithMany()
                .HasForeignKey(x => x.AltMedicineId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<ShortagePrediction>(e =>
        {
            e.ToTable("SHORTAGE_MEDICINES");
            e.HasKey(x => x.ShortageId);
            e.Property(x => x.ShortageId).HasColumnName("shortage_id");
            e.Property(x => x.MedicineId).HasColumnName("medicine_id");
            e.Property(x => x.DetectedAt).HasColumnName("detected_at").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.ResolvedAt).HasColumnName("resolved_at");
            e.Property(x => x.Severity).HasColumnName("severity").HasMaxLength(50);
            e.HasOne(x => x.Medicine).WithMany(x => x.ShortagePredictions).HasForeignKey(x => x.MedicineId);
        });

        modelBuilder.Entity<Listing>(e =>
        {
            e.ToTable("LISTING");
            e.HasKey(x => x.ListingId);
            e.Property(x => x.ListingId).HasColumnName("listing_id");
            e.Property(x => x.MedicineId).HasColumnName("medicine_id");
            e.Property(x => x.ProviderId).HasColumnName("provider_id");
            e.Property(x => x.Price).HasColumnName("price").HasPrecision(10, 2);
            e.Property(x => x.StockQuantity).HasColumnName("stock_quantity").HasDefaultValue(0);
            e.Property(x => x.IsAvailable).HasColumnName("is_available").HasDefaultValue(true);
            e.HasOne(x => x.Medicine).WithMany(x => x.Listings).HasForeignKey(x => x.MedicineId);
            e.HasOne(x => x.Provider).WithMany(x => x.Listings).HasForeignKey(x => x.ProviderId);
        });

        modelBuilder.Entity<Session>(e =>
        {
            e.ToTable("SESSION");
            e.HasKey(x => x.SessionId);
            e.Property(x => x.SessionId).HasColumnName("session_id");
            e.Property(x => x.PatientId).HasColumnName("patient_id");
            e.Property(x => x.JwtToken).HasColumnName("jwt_token");
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("SYSDATETIME()");
            e.Property(x => x.ExpiresAt).HasColumnName("expires_at");
            e.HasOne(x => x.Patient).WithMany(x => x.Sessions).HasForeignKey(x => x.PatientId);
        });

        modelBuilder.Entity<UserLocation>(e =>
        {
            e.ToTable("USER_LOCATION");
            e.HasKey(x => x.LocationId);
            e.Property(x => x.LocationId).HasColumnName("location_id");
            e.Property(x => x.PatientId).HasColumnName("patient_id");
            e.Property(x => x.Latitude).HasColumnName("latitude").HasPrecision(9, 6);
            e.Property(x => x.Longitude).HasColumnName("longitude").HasPrecision(9, 6);
            e.Property(x => x.RecordedAt).HasColumnName("recorded_at").HasDefaultValueSql("SYSDATETIME()");
            e.HasOne(x => x.Patient).WithMany(x => x.Locations).HasForeignKey(x => x.PatientId);
        });

        modelBuilder.Entity<StockHistory>(e =>
        {
            e.ToTable("STOCK_HISTORY");
            e.HasKey(x => x.StockId);
            e.Property(x => x.StockId).HasColumnName("stock_id");
            e.Property(x => x.ListingId).HasColumnName("listing_id");
            e.Property(x => x.Quantity).HasColumnName("quantity");
            e.Property(x => x.ChangeType).HasColumnName("change_type").HasMaxLength(50);
            e.Property(x => x.RecordedAt).HasColumnName("recorded_at").HasDefaultValueSql("SYSDATETIME()");
            e.HasOne(x => x.Listing).WithMany(x => x.StockHistories).HasForeignKey(x => x.ListingId);
        });

        modelBuilder.Entity<Reservation>(e =>
        {
            e.ToTable("RESERVATION");
            e.HasKey(x => x.ReservationId);
            e.Property(x => x.ReservationId).HasColumnName("reservation_id");
            e.Property(x => x.PatientId).HasColumnName("patient_id");
            e.Property(x => x.ListingId).HasColumnName("listing_id");
            e.Property(x => x.Status).HasColumnName("status").HasMaxLength(50).HasDefaultValue("Pending");
            e.Property(x => x.ReservedAt).HasColumnName("reserved_at").HasDefaultValueSql("SYSDATETIME()");
            e.HasOne(x => x.Patient).WithMany(x => x.Reservations).HasForeignKey(x => x.PatientId);
            e.HasOne(x => x.Listing).WithMany(x => x.Reservations).HasForeignKey(x => x.ListingId);
        });

        modelBuilder.Entity<Waitlist>(e =>
        {
            e.ToTable("WAITLIST");
            e.HasKey(x => x.WaitlistId);
            e.Property(x => x.WaitlistId).HasColumnName("waitlist_id");
            e.Property(x => x.PatientId).HasColumnName("patient_id");
            e.Property(x => x.MedicineId).HasColumnName("medicine_id");
            e.Property(x => x.LocationId).HasColumnName("location_id");
            e.Property(x => x.MaxRadiusMiles).HasColumnName("max_radius_miles").HasPrecision(10, 2);
            e.Property(x => x.CreatedAt).HasColumnName("created_at").HasDefaultValueSql("SYSDATETIME()");
            e.HasOne(x => x.Patient).WithMany(x => x.Waitlists).HasForeignKey(x => x.PatientId);
            e.HasOne(x => x.Medicine).WithMany(x => x.Waitlists).HasForeignKey(x => x.MedicineId);
            e.HasOne(x => x.Location).WithMany(x => x.Waitlists).HasForeignKey(x => x.LocationId);
        });

        modelBuilder.Entity<UserReport>(e =>
        {
            e.ToTable("USER_REPORT");
            e.HasKey(x => x.ReportId);
            e.Property(x => x.ReportId).HasColumnName("report_id");
            e.Property(x => x.PatientId).HasColumnName("patient_id");
            e.Property(x => x.ReservationId).HasColumnName("reservation_id");
            e.Property(x => x.ListingId).HasColumnName("listing_id");
            e.Property(x => x.IssueType).HasColumnName("issue_type").HasMaxLength(100);
            e.Property(x => x.PhotoUrl).HasColumnName("photo_url").HasMaxLength(1000);
            e.Property(x => x.ReportedAt).HasColumnName("reported_at").HasDefaultValueSql("SYSDATETIME()");
            e.HasOne(x => x.Patient).WithMany(x => x.UserReports).HasForeignKey(x => x.PatientId);
            e.HasOne(x => x.Reservation).WithMany(x => x.UserReports).HasForeignKey(x => x.ReservationId);
            e.HasOne(x => x.Listing).WithMany(x => x.UserReports).HasForeignKey(x => x.ListingId);
        });
    }
}
