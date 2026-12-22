namespace MeetSync.Domain.Core

open System

[<RequireQualifiedAccess>]
type RoomStatus =
    | Available
    | Occupied
    | CleaningInProgress
    | OutOfService
    | Retired

[<RequireQualifiedAccess>]
type ReservationStatus =
    | Pending
    | Confirmed
    | InProgress
    | Completed
    | Cancelled

[<RequireQualifiedAccess>]
type PaymentStatus =
    | Pending
    | Paid
    | Rejected
    | Refunded

[<RequireQualifiedAccess>]
type TimeSlotType =
    | Booking
    | CleaningBuffer
    | TechnicalBlock

[<RequireQualifiedAccess>]
type CleaningTaskStatus =
    | Scheduled
    | AwaitingEntry
    | InProgress
    | CompletedOnTime
    | CompletedEarly
    | MissedTimeout

[<RequireQualifiedAccess>]
type IssueStatus =
    | New
    | InRepair
    | Resolved

/// Half-open UTC time bounds matching PostgreSQL tstzrange('[start, end)') semantics.
/// Only TechnicalBlock slots may be OpenEnded (indefinite block).
[<RequireQualifiedAccess>]
type SlotBounds =
    | Finite of startUtc: DateTimeOffset * endUtc: DateTimeOffset
    | OpenEnded of startUtc: DateTimeOffset

/// Lightweight projection of an existing room schedule slot used for overlap validation.
type ExistingSlot =
    { SlotId: Guid
      RoomCode: string
      SlotType: TimeSlotType
      Bounds: SlotBounds
      IsActive: bool }

/// Atomic pair of slots planned for a single room reservation (booking + 30-min cleaning buffer).
type PlannedBookingSlots =
    { BookingStartUtc: DateTimeOffset
      BookingEndUtc: DateTimeOffset
      CleaningStartUtc: DateTimeOffset
      CleaningEndUtc: DateTimeOffset
      BookingDurationMinutes: int
      CleaningDurationMinutes: int }

/// Tariff definition for a conference room.
type PricingTier =
    { TierId: Guid
      HourlyNetRate: decimal
      VatRatePercent: int
      Currency: string
      ValidFromUtc: DateTimeOffset
      ValidToUtc: DateTimeOffset option }

/// Calculated monetary breakdown for a reservation (cleaning buffer is never billed).
type PriceBreakdown =
    { HourlyNetRate: decimal
      HourlyGrossRate: decimal
      VatRatePercent: int
      BookingDurationMinutes: int
      TotalNet: decimal
      VatAmount: decimal
      TotalGross: decimal
      TotalGrossMinorUnits: int64
      Currency: string }
