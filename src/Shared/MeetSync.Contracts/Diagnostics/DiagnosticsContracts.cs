namespace MeetSync.Contracts.Diagnostics;

public sealed record DependencyHealthDto(
    string Name,
    string Status,
    double DurationMilliseconds,
    string? Description);

public sealed record ServiceHealthDto(
    string ServiceName,
    string Status,
    DateTimeOffset CheckedAtUtc,
    IReadOnlyList<DependencyHealthDto> Dependencies);

public sealed record IoTGatewayHealthDto(
    string ControllerSerialNumber,
    string RoomCode,
    string Status,
    DateTimeOffset LastPingUtc,
    double ResponseTimeSeconds,
    bool IsLatchReleased);

public sealed record SystemDiagnosticsResponse(
    string OverallStatus,
    DateTimeOffset AggregatedAtUtc,
    IReadOnlyList<ServiceHealthDto> Services,
    IReadOnlyList<IoTGatewayHealthDto> IoTGateways);
