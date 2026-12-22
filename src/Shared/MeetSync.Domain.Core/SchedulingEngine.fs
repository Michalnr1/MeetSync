namespace MeetSync.Domain.Core

open System

module SchedulingEngine =

    [<Literal>]
    let SlotIncrementMinutes = 30

    [<Literal>]
    let DefaultCleaningBufferMinutes = 30

    [<Literal>]
    let DefaultPendingHoldMinutes = 5

    /// Validates that the given timestamp is explicitly in UTC (+00:00).
    let validateUtc (fieldName: string) (timestamp: DateTimeOffset) : Result<DateTimeOffset, DomainError> =
        if timestamp.Offset = TimeSpan.Zero then
            Ok timestamp
        else
            Error (NonUtcTimestamp fieldName)

    /// Validates that the timestamp falls exactly on a 30-minute boundary (:00 or :30 with zero seconds/subseconds).
    let validateAlignedTo30Minutes
        (fieldName: string)
        (timestampUtc: DateTimeOffset)
        : Result<DateTimeOffset, DomainError> =
        let isExactMinute = timestampUtc.Ticks % TimeSpan.TicksPerMinute = 0L
        if isExactMinute && (timestampUtc.Minute % SlotIncrementMinutes = 0) then
            Ok timestampUtc
        else
            Error (SlotNotAlignedTo30Minutes (fieldName, timestampUtc))

    /// Checks whether two half-open UTC intervals [start, end) overlap.
    /// Adjacent intervals (e.g., [10:00, 11:00) and [11:00, 11:30)) do NOT overlap.
    /// Semantics match PostgreSQL tstzrange('[)') && operator exactly.
    let intervalsOverlap (left: SlotBounds) (right: SlotBounds) : bool =
        match left, right with
        | SlotBounds.Finite (s1, e1), SlotBounds.Finite (s2, e2) -> s1 < e2 && s2 < e1
        | SlotBounds.Finite (_, e1), SlotBounds.OpenEnded s2 -> s2 < e1
        | SlotBounds.OpenEnded s1, SlotBounds.Finite (_, e2) -> s1 < e2
        | SlotBounds.OpenEnded _, SlotBounds.OpenEnded _ -> true

    /// Returns all active existing slots that overlap with the candidate bounds.
    let findConflictingSlots (candidate: SlotBounds) (existingSlots: ExistingSlot list) : ExistingSlot list =
        existingSlots
        |> List.filter (fun slot -> slot.IsActive && intervalsOverlap candidate slot.Bounds)

    /// Validates a reservation request and produces the atomic pair of slots:
    /// 1) Booking slot [startUtc, endUtc)
    /// 2) Cleaning buffer slot [endUtc, endUtc + 30 min)
    /// Note: Retired rooms are always rejected; time-bounded technical blocks are enforced via active slot overlaps.
    let planBookingSlots
        (nowUtc: DateTimeOffset)
        (roomStatus: RoomStatus)
        (roomCapacity: int)
        (declaredAttendees: int)
        (startUtc: DateTimeOffset)
        (endUtc: DateTimeOffset)
        (existingSlots: ExistingSlot list)
        : Result<PlannedBookingSlots, DomainError> =
        validateUtc "nowUtc" nowUtc
        |> Result.bind (fun validNow ->
            validateUtc "startUtc" startUtc
            |> Result.bind (fun validStart ->
                validateUtc "endUtc" endUtc
                |> Result.bind (fun validEnd ->
                    if roomStatus = RoomStatus.Retired then
                        Error (RoomNotBookable (string roomStatus))
                    elif roomCapacity <= 0 || declaredAttendees <= 0 || declaredAttendees > roomCapacity then
                        Error (InvalidAttendeesCount (declaredAttendees, roomCapacity))
                    elif validStart <= validNow then
                        Error (BookingInPast (validStart, validNow))
                    elif validEnd <= validStart then
                        Error (InvalidTimeRange (validStart, validEnd))
                    else
                        validateAlignedTo30Minutes "startUtc" validStart
                        |> Result.bind (fun alignedStart ->
                            validateAlignedTo30Minutes "endUtc" validEnd
                            |> Result.bind (fun alignedEnd ->
                                let durationMinutes = int ((alignedEnd - alignedStart).TotalMinutes)
                                if durationMinutes <= 0 || durationMinutes % SlotIncrementMinutes <> 0 then
                                    Error (InvalidSlotDuration durationMinutes)
                                else
                                    let cleaningStart = alignedEnd
                                    let cleaningEnd = alignedEnd.AddMinutes(float DefaultCleaningBufferMinutes)
                                    // Contiguous union of booking + cleaning buffer: [alignedStart, cleaningEnd)
                                    let combinedBounds = SlotBounds.Finite (alignedStart, cleaningEnd)
                                    match findConflictingSlots combinedBounds existingSlots with
                                    | conflict :: _ -> Error (SlotOverlapDetected conflict.SlotId)
                                    | [] ->
                                        Ok
                                            { BookingStartUtc = alignedStart
                                              BookingEndUtc = alignedEnd
                                              CleaningStartUtc = cleaningStart
                                              CleaningEndUtc = cleaningEnd
                                              BookingDurationMinutes = durationMinutes
                                              CleaningDurationMinutes = DefaultCleaningBufferMinutes })))))

    /// Validates a finite or indefinite (EndUtc = None) technical block requested by an Administrator (FR-21).
    let validateTechnicalBlock
        (startUtc: DateTimeOffset)
        (endUtc: DateTimeOffset option)
        : Result<SlotBounds, DomainError> =
        validateUtc "startUtc" startUtc
        |> Result.bind (fun validStart ->
            match endUtc with
            | None -> Ok (SlotBounds.OpenEnded validStart)
            | Some rawEnd ->
                validateUtc "endUtc" rawEnd
                |> Result.bind (fun validEnd ->
                    if validEnd <= validStart then
                        Error (InvalidTimeRange (validStart, validEnd))
                    else
                        Ok (SlotBounds.Finite (validStart, validEnd))))

    /// Computes expiration timestamp for a Pending reservation hold (default 5 minutes, ADR-05).
    let calculatePendingHoldExpiration (createdAtUtc: DateTimeOffset) : Result<DateTimeOffset, DomainError> =
        validateUtc "createdAtUtc" createdAtUtc
        |> Result.map (fun validCreated -> validCreated.AddMinutes(float DefaultPendingHoldMinutes))
