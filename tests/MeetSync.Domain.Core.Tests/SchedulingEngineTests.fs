module MeetSync.Domain.Core.Tests.SchedulingEngineTests

open System
open Xunit
open MeetSync.Domain.Core

let private utc y m d h min = DateTimeOffset(y, m, d, h, min, 0, TimeSpan.Zero)

[<Fact>]
let ``Valid booking atomically plans booking slot plus 30-minute cleaning buffer`` () =
    let now = utc 2026 12 22 9 0
    let startUtc = utc 2026 12 22 10 0
    let endUtc = utc 2026 12 22 11 30

    let result = SchedulingEngine.planBookingSlots now RoomStatus.Available 10 6 startUtc endUtc []

    match result with
    | Ok planned ->
        Assert.Equal(startUtc, planned.BookingStartUtc)
        Assert.Equal(endUtc, planned.BookingEndUtc)
        Assert.Equal(endUtc, planned.CleaningStartUtc)
        Assert.Equal(utc 2026 12 22 12 0, planned.CleaningEndUtc)
        Assert.Equal(90, planned.BookingDurationMinutes)
        Assert.Equal(30, planned.CleaningDurationMinutes)
    | Error err ->
        Assert.Fail($"Expected Ok, got Error: {err}")

[<Fact>]
let ``Booking fails when its 30-minute cleaning buffer overlaps an existing slot`` () =
    let now = utc 2026 12 22 9 0
    let conflictId = Guid.NewGuid()
    let existing =
        [ { SlotId = conflictId
            RoomCode = "ROOM-01"
            SlotType = TimeSlotType.Booking
            Bounds = SlotBounds.Finite (utc 2026 12 22 11 0, utc 2026 12 22 12 0)
            IsActive = true } ]

    // Booking 10:00-11:00 requires cleaning buffer 11:00-11:30 -> overlaps existing 11:00-12:00
    let result =
        SchedulingEngine.planBookingSlots
            now RoomStatus.Available 10 4 (utc 2026 12 22 10 0) (utc 2026 12 22 11 0) existing

    Assert.Equal(Error (SlotOverlapDetected conflictId), result)

[<Fact>]
let ``Inactive cleaning buffer slot (released early FR-16) does not block new bookings`` () =
    let now = utc 2026 12 22 9 0
    let releasedBuffer =
        [ { SlotId = Guid.NewGuid()
            RoomCode = "ROOM-01"
            SlotType = TimeSlotType.CleaningBuffer
            Bounds = SlotBounds.Finite (utc 2026 12 22 10 0, utc 2026 12 22 10 30)
            IsActive = false } ]

    let result =
        SchedulingEngine.planBookingSlots
            now RoomStatus.Available 10 4 (utc 2026 12 22 10 0) (utc 2026 12 22 11 0) releasedBuffer

    Assert.True(Result.isOk result)

[<Fact>]
let ``Indefinite technical block overlaps all future bookings`` () =
    let now = utc 2026 12 22 9 0
    let blockId = Guid.NewGuid()
    let indefiniteBlock =
        [ { SlotId = blockId
            RoomCode = "ROOM-01"
            SlotType = TimeSlotType.TechnicalBlock
            Bounds = SlotBounds.OpenEnded (utc 2026 12 22 10 0)
            IsActive = true } ]

    let result =
        SchedulingEngine.planBookingSlots
            now RoomStatus.OutOfService 10 2 (utc 2026 12 23 14 0) (utc 2026 12 23 15 0) indefiniteBlock

    Assert.Equal(Error (SlotOverlapDetected blockId), result)

[<Fact>]
let ``Non-UTC timestamps are rejected (NFR-20)`` () =
    let nowUtc = utc 2026 12 22 9 0
    let nonUtcStart = DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.FromHours(1.0))
    let endUtc = utc 2026 12 22 11 0

    let result = SchedulingEngine.planBookingSlots nowUtc RoomStatus.Available 10 2 nonUtcStart endUtc []
    Assert.Equal(Error (NonUtcTimestamp "startUtc"), result)

[<Fact>]
let ``Retired room cannot be booked (NFR-12)`` () =
    let now = utc 2026 12 22 9 0
    let result =
        SchedulingEngine.planBookingSlots
            now RoomStatus.Retired 10 2 (utc 2026 12 22 10 0) (utc 2026 12 22 11 0) []

    Assert.Equal(Error (RoomNotBookable "Retired"), result)
