namespace MeetSync.Contracts.Messaging;

public sealed record CleanerAvailabilityChangedEvent(
    Guid MessageId,
    DateTimeOffset OccurredAtUtc,
    string CorrelationId,
    Guid StaffAccountId,
    string? AssignedLocation,
    bool IsOnDuty) : IntegrationEvent(MessageId, OccurredAtUtc, CorrelationId);

public sealed record UserContactSyncedEvent(
    Guid MessageId,
    DateTimeOffset OccurredAtUtc,
    string CorrelationId,
    Guid AccountId,
    string FirstName,
    string Email,
    string? PushToken,
    bool IsAnonymized) : IntegrationEvent(MessageId, OccurredAtUtc, CorrelationId);
