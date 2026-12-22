namespace MeetSync.Domain.Core

open System

/// Represents all domain validation and invariant violations in the booking and scheduling core.
type DomainError =
    | NonUtcTimestamp of fieldName: string
    | InvalidTimeRange of startUtc: DateTimeOffset * endUtc: DateTimeOffset
    | BookingInPast of startUtc: DateTimeOffset * nowUtc: DateTimeOffset
    | SlotNotAlignedTo30Minutes of fieldName: string * timestampUtc: DateTimeOffset
    | InvalidSlotDuration of durationMinutes: int
    | SlotOverlapDetected of conflictingSlotId: Guid
    | InvalidAttendeesCount of declared: int * roomCapacity: int
    | RoomNotBookable of currentStatus: string
    | InvalidPricingRate of rate: decimal
    | InvalidVatRate of vatPercent: int
    | InvalidCurrency of currency: string
    | NoActivePricingTier of atUtc: DateTimeOffset
    | InvalidStateTransition of entity: string * fromState: string * toState: string
    | InvalidEnumValue of enumName: string * rawValue: int

module DomainError =

    /// Returns a stable, machine-readable error code suitable for API ProblemDetails responses.
    let code (error: DomainError) : string =
        match error with
        | NonUtcTimestamp _ -> "NON_UTC_TIMESTAMP"
        | InvalidTimeRange _ -> "INVALID_TIME_RANGE"
        | BookingInPast _ -> "BOOKING_IN_PAST"
        | SlotNotAlignedTo30Minutes _ -> "SLOT_NOT_ALIGNED_30_MIN"
        | InvalidSlotDuration _ -> "INVALID_SLOT_DURATION"
        | SlotOverlapDetected _ -> "SLOT_OVERLAP"
        | InvalidAttendeesCount _ -> "INVALID_ATTENDEES_COUNT"
        | RoomNotBookable _ -> "ROOM_NOT_BOOKABLE"
        | InvalidPricingRate _ -> "INVALID_PRICING_RATE"
        | InvalidVatRate _ -> "INVALID_VAT_RATE"
        | InvalidCurrency _ -> "INVALID_CURRENCY"
        | NoActivePricingTier _ -> "NO_ACTIVE_PRICING_TIER"
        | InvalidStateTransition _ -> "INVALID_STATE_TRANSITION"
        | InvalidEnumValue _ -> "INVALID_ENUM_VALUE"

    /// Returns a human-readable diagnostic message in English.
    let message (error: DomainError) : string =
        match error with
        | NonUtcTimestamp fieldName ->
            $"Timestamp '{fieldName}' must be specified in UTC (offset +00:00)."
        | InvalidTimeRange (startUtc, endUtc) ->
            $"End time ({endUtc:O}) must be strictly greater than start time ({startUtc:O})."
        | BookingInPast (startUtc, nowUtc) ->
            $"Booking start time ({startUtc:O}) must be in the future relative to current UTC time ({nowUtc:O})."
        | SlotNotAlignedTo30Minutes (fieldName, ts) ->
            $"Timestamp '{fieldName}' ({ts:O}) must be aligned to exact 30-minute boundaries (:00 or :30)."
        | InvalidSlotDuration minutes ->
            $"Booking duration ({minutes} min) must be a positive multiple of 30 minutes."
        | SlotOverlapDetected conflictingSlotId ->
            $"Requested time range (including the 30-minute cleaning buffer) overlaps with active slot '{conflictingSlotId}'."
        | InvalidAttendeesCount (declared, capacity) ->
            $"Declared attendees count ({declared}) must be between 1 and room capacity ({capacity})."
        | RoomNotBookable status ->
            $"Room cannot be booked in its current status '{status}'."
        | InvalidPricingRate rate ->
            $"Hourly net rate ({rate}) must be greater than zero."
        | InvalidVatRate vat ->
            $"VAT rate ({vat}%%) must be between 0 and 100."
        | InvalidCurrency currency ->
            $"Currency code '{currency}' must be a valid 3-letter ISO-4217 code."
        | NoActivePricingTier atUtc ->
            $"No active pricing tier is available for timestamp {atUtc:O}."
        | InvalidStateTransition (entity, fromState, toState) ->
            $"Transition of '{entity}' from '{fromState}' using '{toState}' is not allowed."
        | InvalidEnumValue (enumName, rawValue) ->
            $"Value '{rawValue}' is not valid for enum '{enumName}'."
