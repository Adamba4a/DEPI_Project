namespace MedicineFinder.Core.DTOs.Reservation;

public record CreateReservationRequest(
    int ListingId
);

public record ReservationDto(
    int ReservationId,
    int ListingId,
    string MedicineName,
    string PharmacyName,
    string Status,
    DateTime ReservedAt
);
