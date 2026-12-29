namespace MeetSync.Contracts.Reservations;

public sealed record CreateReservationRequest(
    string RoomCode,
    DateTimeOffset StartUtc,
    DateTimeOffset EndUtc,
    int DeclaredAttendees);

public sealed record ReservationInitResponse(
    string ReservationNumber,
    string RoomCode,
    string Status,
    DateTimeOffset BookingStartUtc,
    DateTimeOffset BookingEndUtc,
    DateTimeOffset HoldExpiresAtUtc,
    decimal TotalNet,
    decimal VatAmount,
    decimal TotalGross,
    string Currency,
    string PaymentClientSecret);

public sealed record PaymentUnavailableResponse(
    string ReservationNumber,
    string Status,
    DateTimeOffset HoldExpiresAtUtc,
    int RetryAfterSeconds,
    string Message);

public sealed record BookingConfirmationDto(
    string DocumentNumber,
    string ReservationNumber,
    DateTimeOffset IssuedAtUtc,
    decimal PaidAmount,
    string Currency,
    string DocumentHash);

public sealed record ReservationDetailsDto(
    string ReservationNumber,
    string RoomCode,
    Guid TenantAccountId,
    string Status,
    int DeclaredAttendees,
    DateTimeOffset BookingStartUtc,
    DateTimeOffset BookingEndUtc,
    decimal TotalGross,
    string Currency,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? CancelledAtUtc,
    int ConcurrencyVersion,
    BookingConfirmationDto? Confirmation);
