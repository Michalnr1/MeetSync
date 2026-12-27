namespace MeetSync.Contracts.Messaging;

public sealed record ReservationConfirmedEvent(
    Guid MessageId,
    DateTimeOffset OccurredAtUtc,
    string CorrelationId,
    string ReservationNumber,
    string RoomCode,
    Guid TenantAccountId,
    Guid BookingSlotId,
    Guid CleaningSlotId,
    DateTimeOffset BookingStartUtc,
    DateTimeOffset BookingEndUtc,
    DateTimeOffset CleaningStartUtc,
    DateTimeOffset CleaningEndUtc) : IntegrationEvent(MessageId, OccurredAtUtc, CorrelationId);

public sealed record ReservationCancelledEvent(
    Guid MessageId,
    DateTimeOffset OccurredAtUtc,
    string CorrelationId,
    string ReservationNumber,
    string RoomCode,
    Guid TenantAccountId,
    Guid BookingSlotId,
    Guid CleaningSlotId,
    string Reason) : IntegrationEvent(MessageId, OccurredAtUtc, CorrelationId);

public sealed record RoomBlockedEvent(
    Guid MessageId,
    DateTimeOffset OccurredAtUtc,
    string CorrelationId,
    Guid BlockId,
    string RoomCode,
    Guid AdministratorAccountId,
    string Reason,
    DateTimeOffset StartUtc,
    DateTimeOffset? EndUtc,
    IReadOnlyList<string> CancelledReservationNumbers) : IntegrationEvent(MessageId, OccurredAtUtc, CorrelationId);

public sealed record RoomRetiredEvent(
    Guid MessageId,
    DateTimeOffset OccurredAtUtc,
    string CorrelationId,
    string RoomCode,
    Guid AdministratorAccountId) : IntegrationEvent(MessageId, OccurredAtUtc, CorrelationId);
