namespace MeetSync.Contracts.Access;

public sealed record AuthTokenResponse(
    string AccessToken,
    DateTimeOffset AccessTokenExpiresAtUtc,
    string RefreshToken,
    Guid AccountId,
    string Role,
    DateTimeOffset ServerUtcNow);

public sealed record AccessGrantPayload(
    Guid KeyId,
    Guid UserId,
    string Role,
    string RoomCode,
    DateTimeOffset ValidFromUtc,
    DateTimeOffset ValidToUtc);

public sealed record OfflineAccessGrantSyncDto(
    AccessGrantPayload Grant,
    string GrantSignatureEd25519Base64,
    string DerivedKeySecretBase64,
    string GrantType,
    string SourceId,
    int RefreshIntervalSeconds);

public sealed record OfflineSyncBundleResponse(
    DateTimeOffset ServerUtcNow,
    IReadOnlyList<OfflineAccessGrantSyncDto> ActiveGrants);

public sealed record RemoteUnlockRequest(
    Guid KeyId,
    string RoomCode,
    DateTimeOffset TimestampUtc,
    string HmacSignatureBase64);

public sealed record RemoteUnlockResponse(
    bool Unlocked,
    DateTimeOffset ExecutedAtUtc,
    string? ErrorCode);

public sealed record AuditLogEntryDto(
    Guid EntryId,
    DateTimeOffset TimestampUtc,
    string RoomCode,
    string? ControllerSerialNumber,
    Guid? AccountId,
    string EventType,
    bool IsAuthorized,
    bool IsAccessIncident,
    string? RoleAtEvent,
    string? ReasonOrErrorCode);
