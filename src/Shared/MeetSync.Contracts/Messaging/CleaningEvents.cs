namespace MeetSync.Contracts.Messaging;

public sealed record CleaningCompletedEarlyEvent(
    Guid MessageId,
    DateTimeOffset OccurredAtUtc,
    string CorrelationId,
    string TaskNumber,
    string RoomCode,
    Guid CleaningSlotId,
    Guid CompletedByStaffAccountId,
    DateTimeOffset ReleasedAtUtc) : IntegrationEvent(MessageId, OccurredAtUtc, CorrelationId);

public sealed record AccessGrantRequestedEvent(
    Guid MessageId,
    DateTimeOffset OccurredAtUtc,
    string CorrelationId,
    string GrantType,
    string SourceId,
    string RoomCode,
    Guid AccountId,
    string Role,
    DateTimeOffset ValidFromUtc,
    DateTimeOffset ValidToUtc) : IntegrationEvent(MessageId, OccurredAtUtc, CorrelationId);

public sealed record AccessGrantRevokedEvent(
    Guid MessageId,
    DateTimeOffset OccurredAtUtc,
    string CorrelationId,
    string SourceId,
    string RoomCode,
    Guid? AccountId,
    string Reason) : IntegrationEvent(MessageId, OccurredAtUtc, CorrelationId);
