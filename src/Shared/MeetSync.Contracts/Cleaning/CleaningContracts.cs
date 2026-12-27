namespace MeetSync.Contracts.Cleaning;

public sealed record CleaningTaskDto(
    string TaskNumber,
    string ReservationNumber,
    string RoomCode,
    string Status,
    DateTimeOffset WindowStartUtc,
    DateTimeOffset MaxWindowEndUtc,
    DateTimeOffset? ActualReleaseUtc,
    bool ReleasedEarly,
    string? ServiceNote,
    IReadOnlyList<Guid> AssignedStaffIds);

public sealed record CompleteCleaningEarlyRequest(
    string? ServiceNote);

public sealed record UpdateCleanerPresenceRequest(
    bool IsOnDuty,
    string? AssignedLocation);
