namespace MeetSync.Contracts.Rooms;

public sealed record RoomEquipmentDto(
    string ItemCode,
    string Name,
    string Category,
    int Quantity,
    bool IsOperational);

public sealed record PricingTierContractDto(
    Guid TierId,
    decimal HourlyNetRate,
    int VatRatePercent,
    decimal HourlyGrossRate,
    string Currency,
    DateTimeOffset ValidFromUtc,
    DateTimeOffset? ValidToUtc);

public sealed record RoomSummaryDto(
    string RoomCode,
    string Name,
    string FloorLocation,
    int Capacity,
    string Status,
    decimal CurrentHourlyGrossRate,
    string Currency);

public sealed record RoomDetailsDto(
    string RoomCode,
    string Name,
    string FloorLocation,
    int Capacity,
    string Status,
    DateTimeOffset CreatedAtUtc,
    IReadOnlyList<RoomEquipmentDto> Equipment,
    IReadOnlyList<PricingTierContractDto> PricingTiers);

public sealed record TimeSlotDto(
    Guid SlotId,
    string RoomCode,
    DateTimeOffset StartUtc,
    DateTimeOffset? EndUtc,
    string SlotType,
    bool IsActive);

public sealed record CreateRoomRequest(
    string RoomCode,
    string Name,
    string FloorLocation,
    int Capacity,
    decimal InitialHourlyNetRate,
    int VatRatePercent,
    string Currency);

public sealed record UpdateRoomRequest(
    string Name,
    string FloorLocation,
    int Capacity);

public sealed record CreateTechnicalBlockRequest(
    string Reason,
    DateTimeOffset StartUtc,
    DateTimeOffset? EndUtc);

public sealed record TechnicalBlockResponse(
    Guid BlockId,
    string RoomCode,
    Guid SlotId,
    string Reason,
    DateTimeOffset StartUtc,
    DateTimeOffset? EndUtc,
    bool IsActive,
    IReadOnlyList<string> CancelledReservationNumbers);
