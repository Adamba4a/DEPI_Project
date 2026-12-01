namespace MedicineFinder.Core.DTOs.Reservation;

public record CreateReservationRequest(
    int ListingId
);

public record ReservationDto(
    int ReservationId,
    int ListingId,
    int MedicineId,
    int ProviderId,
    string MedicineName,
    string PharmacyName,
    string? PharmacyAddress,
    decimal Price,
    string Status,
    DateTime ReservedAt
);
