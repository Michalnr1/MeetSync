namespace MeetSync.Contracts.Messaging;

public abstract record IntegrationEvent(
    Guid MessageId,
    DateTimeOffset OccurredAtUtc,
    string CorrelationId);
