namespace MeetSync.Contracts.Realtime;

public static class SignalRHubPaths
{
    public const string RoomStatus = "/hubs/rooms";
    public const string IoTGateway = "/hubs/iot";
}

public sealed record RoomStatusChangedMessage(
    string RoomCode,
    string Status,
    DateTimeOffset ChangedAtUtc,
    string? Reason);

public sealed record UnlockDoorCommand(
    string ControllerSerialNumber,
    string RoomCode,
    int UnlockDurationSeconds,
    string CorrelationId,
    Guid? InitiatedByAccountId,
    string? RoleAtEvent);

public sealed record UnlockDoorResult(
    string ControllerSerialNumber,
    string CorrelationId,
    bool Succeeded,
    DateTimeOffset ExecutedAtUtc,
    string? ErrorCode);

public sealed record CrlUpdateMessage(
    Guid KeyId,
    string RoomCode,
    DateTimeOffset RevokedAtUtc,
    DateTimeOffset ExpiresAtUtc);

public sealed record IoTHeartbeatMessage(
    string ControllerSerialNumber,
    string RoomCode,
    string FirmwareVersion,
    bool IsLatchReleased,
    DateTimeOffset PingUtc,
    double ResponseTimeSeconds,
    bool HasHardwareFault);

public sealed record IoTAuditEntryDto(
    Guid EntryId,
    DateTimeOffset TimestampUtc,
    string RoomCode,
    string ControllerSerialNumber,
    Guid? AccountId,
    string EventType,
    bool IsAuthorized,
    bool IsAccessIncident,
    string? RoleAtEvent,
    string? ReasonOrErrorCode);

public sealed record IoTAuditBatchMessage(
    string ControllerSerialNumber,
    IReadOnlyList<IoTAuditEntryDto> Entries);
