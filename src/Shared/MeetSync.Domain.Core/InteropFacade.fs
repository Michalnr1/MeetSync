namespace MeetSync.Domain.Core.Interop

open System
open System.Collections.Generic
open MeetSync.Domain.Core

// ============================================================
// CLS / C#-friendly enums (hide F# Discriminated Unions)
// ============================================================

type RoomStatusCode =
    | Available = 0
    | Occupied = 1
    | CleaningInProgress = 2
    | OutOfService = 3
    | Retired = 4

type ReservationStatusCode =
    | Pending = 0
    | Confirmed = 1
    | InProgress = 2
    | Completed = 3
    | Cancelled = 4

type PaymentStatusCode =
    | Pending = 0
    | Paid = 1
    | Rejected = 2
    | Refunded = 3

type TimeSlotTypeCode =
    | Booking = 0
    | CleaningBuffer = 1
    | TechnicalBlock = 2

type CleaningTaskStatusCode =
    | Scheduled = 0
    | AwaitingEntry = 1
    | InProgress = 2
    | CompletedOnTime = 3
    | CompletedEarly = 4
    | MissedTimeout = 5

type RoomTransitionCommand =
    | Occupy = 0
    | StartCleaning = 1
    | ReleaseToAvailable = 2
    | ApplyTechnicalBlock = 3
    | LiftTechnicalBlock = 4
    | Retire = 5

type ReservationTransitionCommand =
    | ConfirmPayment = 0
    | StartSession = 1
    | CompleteSession = 2
    | Cancel = 3

type PaymentTransitionCommand =
    | MarkPaid = 0
    | MarkRejected = 1
    | MarkRefunded = 2

type CleaningTaskTransitionCommand =
    | OpenWindow = 0
    | StaffEntered = 1
    | CompleteOnTime = 2
    | CompleteEarly = 3
    | MarkMissedTimeout = 4

// ============================================================
// CLS / C#-friendly result & DTO classes
// ============================================================

/// C#-friendly wrapper representing either a valid domain result or a structured DomainError.
[<Sealed>]
type DomainValidationResult<'T> private (isSuccess: bool, value: 'T, errorCode: string, errorMessage: string) =
    member _.IsSuccess = isSuccess
    member _.Value = value
    member _.ErrorCode = errorCode
    member _.ErrorMessage = errorMessage

    static member Success(value: 'T) =
        DomainValidationResult<'T>(true, value, String.Empty, String.Empty)

    static member Failure(errorCode: string, errorMessage: string) =
        DomainValidationResult<'T>(false, Unchecked.defaultof<'T>, errorCode, errorMessage)

[<Sealed>]
type ExistingSlotDto
    (
        slotId: Guid,
        roomCode: string,
        slotType: TimeSlotTypeCode,
        startUtc: DateTimeOffset,
        endUtc: Nullable<DateTimeOffset>,
        isActive: bool
    ) =
    member _.SlotId = slotId
    member _.RoomCode = roomCode
    member _.SlotType = slotType
    member _.StartUtc = startUtc
    member _.EndUtc = endUtc
    member _.IsActive = isActive

[<Sealed>]
type PricingTierDto
    (
        tierId: Guid,
        hourlyNetRate: decimal,
        vatRatePercent: int,
        currency: string,
        validFromUtc: DateTimeOffset,
        validToUtc: Nullable<DateTimeOffset>
    ) =
    member _.TierId = tierId
    member _.HourlyNetRate = hourlyNetRate
    member _.VatRatePercent = vatRatePercent
    member _.Currency = currency
    member _.ValidFromUtc = validFromUtc
    member _.ValidToUtc = validToUtc

[<Sealed>]
type PlannedBookingSlotsDto
    (
        bookingStartUtc: DateTimeOffset,
        bookingEndUtc: DateTimeOffset,
        cleaningStartUtc: DateTimeOffset,
        cleaningEndUtc: DateTimeOffset,
        bookingDurationMinutes: int,
        cleaningDurationMinutes: int
    ) =
    member _.BookingStartUtc = bookingStartUtc
    member _.BookingEndUtc = bookingEndUtc
    member _.CleaningStartUtc = cleaningStartUtc
    member _.CleaningEndUtc = cleaningEndUtc
    member _.BookingDurationMinutes = bookingDurationMinutes
    member _.CleaningDurationMinutes = cleaningDurationMinutes

[<Sealed>]
type PriceBreakdownDto
    (
        hourlyNetRate: decimal,
        hourlyGrossRate: decimal,
        vatRatePercent: int,
        bookingDurationMinutes: int,
        totalNet: decimal,
        vatAmount: decimal,
        totalGross: decimal,
        totalGrossMinorUnits: int64,
        currency: string
    ) =
    member _.HourlyNetRate = hourlyNetRate
    member _.HourlyGrossRate = hourlyGrossRate
    member _.VatRatePercent = vatRatePercent
    member _.BookingDurationMinutes = bookingDurationMinutes
    member _.TotalNet = totalNet
    member _.VatAmount = vatAmount
    member _.TotalGross = totalGross
    member _.TotalGrossMinorUnits = totalGrossMinorUnits
    member _.Currency = currency

[<Sealed>]
type BookingQuoteDto(slots: PlannedBookingSlotsDto, pricing: PriceBreakdownDto) =
    member _.Slots = slots
    member _.Pricing = pricing

[<Sealed>]
type TechnicalBlockBoundsDto(startUtc: DateTimeOffset, endUtc: Nullable<DateTimeOffset>) =
    member _.StartUtc = startUtc
    member _.EndUtc = endUtc
    member _.IsIndefinite = not endUtc.HasValue

// ============================================================
// Internal mapping helpers
// ============================================================

module internal InteropMappings =

    let toResult (res: Result<'T, DomainError>) : DomainValidationResult<'T> =
        match res with
        | Ok v -> DomainValidationResult.Success(v)
        | Error err -> DomainValidationResult.Failure(DomainError.code err, DomainError.message err)

    let toRoomStatus (code: RoomStatusCode) : Result<RoomStatus, DomainError> =
        match code with
        | RoomStatusCode.Available -> Ok RoomStatus.Available
        | RoomStatusCode.Occupied -> Ok RoomStatus.Occupied
        | RoomStatusCode.CleaningInProgress -> Ok RoomStatus.CleaningInProgress
        | RoomStatusCode.OutOfService -> Ok RoomStatus.OutOfService
        | RoomStatusCode.Retired -> Ok RoomStatus.Retired
        | other -> Error (InvalidEnumValue (nameof RoomStatusCode, int other))

    let fromRoomStatus (status: RoomStatus) : RoomStatusCode =
        match status with
        | RoomStatus.Available -> RoomStatusCode.Available
        | RoomStatus.Occupied -> RoomStatusCode.Occupied
        | RoomStatus.CleaningInProgress -> RoomStatusCode.CleaningInProgress
        | RoomStatus.OutOfService -> RoomStatusCode.OutOfService
        | RoomStatus.Retired -> RoomStatusCode.Retired

    let toRoomCommand (cmd: RoomTransitionCommand) : Result<RoomCommand, DomainError> =
        match cmd with
        | RoomTransitionCommand.Occupy -> Ok RoomCommand.Occupy
        | RoomTransitionCommand.StartCleaning -> Ok RoomCommand.StartCleaning
        | RoomTransitionCommand.ReleaseToAvailable -> Ok RoomCommand.ReleaseToAvailable
        | RoomTransitionCommand.ApplyTechnicalBlock -> Ok RoomCommand.ApplyTechnicalBlock
        | RoomTransitionCommand.LiftTechnicalBlock -> Ok RoomCommand.LiftTechnicalBlock
        | RoomTransitionCommand.Retire -> Ok RoomCommand.Retire
        | other -> Error (InvalidEnumValue (nameof RoomTransitionCommand, int other))

    let toReservationStatus (code: ReservationStatusCode) : Result<ReservationStatus, DomainError> =
        match code with
        | ReservationStatusCode.Pending -> Ok ReservationStatus.Pending
        | ReservationStatusCode.Confirmed -> Ok ReservationStatus.Confirmed
        | ReservationStatusCode.InProgress -> Ok ReservationStatus.InProgress
        | ReservationStatusCode.Completed -> Ok ReservationStatus.Completed
        | ReservationStatusCode.Cancelled -> Ok ReservationStatus.Cancelled
        | other -> Error (InvalidEnumValue (nameof ReservationStatusCode, int other))

    let fromReservationStatus (status: ReservationStatus) : ReservationStatusCode =
        match status with
        | ReservationStatus.Pending -> ReservationStatusCode.Pending
        | ReservationStatus.Confirmed -> ReservationStatusCode.Confirmed
        | ReservationStatus.InProgress -> ReservationStatusCode.InProgress
        | ReservationStatus.Completed -> ReservationStatusCode.Completed
        | ReservationStatus.Cancelled -> ReservationStatusCode.Cancelled

    let toReservationCommand (cmd: ReservationTransitionCommand) : Result<ReservationCommand, DomainError> =
        match cmd with
        | ReservationTransitionCommand.ConfirmPayment -> Ok ReservationCommand.ConfirmPayment
        | ReservationTransitionCommand.StartSession -> Ok ReservationCommand.StartSession
        | ReservationTransitionCommand.CompleteSession -> Ok ReservationCommand.CompleteSession
        | ReservationTransitionCommand.Cancel -> Ok ReservationCommand.Cancel
        | other -> Error (InvalidEnumValue (nameof ReservationTransitionCommand, int other))

    let toPaymentStatus (code: PaymentStatusCode) : Result<PaymentStatus, DomainError> =
        match code with
        | PaymentStatusCode.Pending -> Ok PaymentStatus.Pending
        | PaymentStatusCode.Paid -> Ok PaymentStatus.Paid
        | PaymentStatusCode.Rejected -> Ok PaymentStatus.Rejected
        | PaymentStatusCode.Refunded -> Ok PaymentStatus.Refunded
        | other -> Error (InvalidEnumValue (nameof PaymentStatusCode, int other))

    let fromPaymentStatus (status: PaymentStatus) : PaymentStatusCode =
        match status with
        | PaymentStatus.Pending -> PaymentStatusCode.Pending
        | PaymentStatus.Paid -> PaymentStatusCode.Paid
        | PaymentStatus.Rejected -> PaymentStatusCode.Rejected
        | PaymentStatus.Refunded -> PaymentStatusCode.Refunded

    let toPaymentCommand (cmd: PaymentTransitionCommand) : Result<PaymentCommand, DomainError> =
        match cmd with
        | PaymentTransitionCommand.MarkPaid -> Ok PaymentCommand.MarkPaid
        | PaymentTransitionCommand.MarkRejected -> Ok PaymentCommand.MarkRejected
        | PaymentTransitionCommand.MarkRefunded -> Ok PaymentCommand.MarkRefunded
        | other -> Error (InvalidEnumValue (nameof PaymentTransitionCommand, int other))

    let toCleaningStatus (code: CleaningTaskStatusCode) : Result<CleaningTaskStatus, DomainError> =
        match code with
        | CleaningTaskStatusCode.Scheduled -> Ok CleaningTaskStatus.Scheduled
        | CleaningTaskStatusCode.AwaitingEntry -> Ok CleaningTaskStatus.AwaitingEntry
        | CleaningTaskStatusCode.InProgress -> Ok CleaningTaskStatus.InProgress
        | CleaningTaskStatusCode.CompletedOnTime -> Ok CleaningTaskStatus.CompletedOnTime
        | CleaningTaskStatusCode.CompletedEarly -> Ok CleaningTaskStatus.CompletedEarly
        | CleaningTaskStatusCode.MissedTimeout -> Ok CleaningTaskStatus.MissedTimeout
        | other -> Error (InvalidEnumValue (nameof CleaningTaskStatusCode, int other))

    let fromCleaningStatus (status: CleaningTaskStatus) : CleaningTaskStatusCode =
        match status with
        | CleaningTaskStatus.Scheduled -> CleaningTaskStatusCode.Scheduled
        | CleaningTaskStatus.AwaitingEntry -> CleaningTaskStatusCode.AwaitingEntry
        | CleaningTaskStatus.InProgress -> CleaningTaskStatusCode.InProgress
        | CleaningTaskStatus.CompletedOnTime -> CleaningTaskStatusCode.CompletedOnTime
        | CleaningTaskStatus.CompletedEarly -> CleaningTaskStatusCode.CompletedEarly
        | CleaningTaskStatus.MissedTimeout -> CleaningTaskStatusCode.MissedTimeout

    let toCleaningCommand (cmd: CleaningTaskTransitionCommand) : Result<CleaningTaskCommand, DomainError> =
        match cmd with
        | CleaningTaskTransitionCommand.OpenWindow -> Ok CleaningTaskCommand.OpenWindow
        | CleaningTaskTransitionCommand.StaffEntered -> Ok CleaningTaskCommand.StaffEntered
        | CleaningTaskTransitionCommand.CompleteOnTime -> Ok CleaningTaskCommand.CompleteOnTime
        | CleaningTaskTransitionCommand.CompleteEarly -> Ok CleaningTaskCommand.CompleteEarly
        | CleaningTaskTransitionCommand.MarkMissedTimeout -> Ok CleaningTaskCommand.MarkMissedTimeout
        | other -> Error (InvalidEnumValue (nameof CleaningTaskTransitionCommand, int other))

    let toSlotType (code: TimeSlotTypeCode) : Result<TimeSlotType, DomainError> =
        match code with
        | TimeSlotTypeCode.Booking -> Ok TimeSlotType.Booking
        | TimeSlotTypeCode.CleaningBuffer -> Ok TimeSlotType.CleaningBuffer
        | TimeSlotTypeCode.TechnicalBlock -> Ok TimeSlotType.TechnicalBlock
        | other -> Error (InvalidEnumValue (nameof TimeSlotTypeCode, int other))

    let toExistingSlots (dtos: IReadOnlyList<ExistingSlotDto>) : Result<ExistingSlot list, DomainError> =
        let folder acc (dto: ExistingSlotDto) =
            acc
            |> Result.bind (fun items ->
                toSlotType dto.SlotType
                |> Result.map (fun slotType ->
                    let bounds =
                        if dto.EndUtc.HasValue then
                            SlotBounds.Finite (dto.StartUtc, dto.EndUtc.Value)
                        else
                            SlotBounds.OpenEnded dto.StartUtc

                    { SlotId = dto.SlotId
                      RoomCode = dto.RoomCode
                      SlotType = slotType
                      Bounds = bounds
                      IsActive = dto.IsActive }
                    :: items))

        dtos |> Seq.fold folder (Ok []) |> Result.map List.rev

    let toPricingTiers (dtos: IReadOnlyList<PricingTierDto>) : PricingTier list =
        dtos
        |> Seq.map (fun d ->
            { TierId = d.TierId
              HourlyNetRate = d.HourlyNetRate
              VatRatePercent = d.VatRatePercent
              Currency = d.Currency
              ValidFromUtc = d.ValidFromUtc
              ValidToUtc = Option.ofNullable d.ValidToUtc })
        |> Seq.toList

    let fromPlannedSlots (slots: PlannedBookingSlots) : PlannedBookingSlotsDto =
        PlannedBookingSlotsDto(
            slots.BookingStartUtc,
            slots.BookingEndUtc,
            slots.CleaningStartUtc,
            slots.CleaningEndUtc,
            slots.BookingDurationMinutes,
            slots.CleaningDurationMinutes
        )

    let fromPriceBreakdown (price: PriceBreakdown) : PriceBreakdownDto =
        PriceBreakdownDto(
            price.HourlyNetRate,
            price.HourlyGrossRate,
            price.VatRatePercent,
            price.BookingDurationMinutes,
            price.TotalNet,
            price.VatAmount,
            price.TotalGross,
            price.TotalGrossMinorUnits,
            price.Currency
        )

// ============================================================
// Public static facade consumed by C# 15 services and clients
// ============================================================

/// CLS-compliant entry point into the MeetSync F# domain core for C# callers.
[<AbstractClass; Sealed>]
type DomainFacade =

    /// Validates a reservation request, computes the atomic booking + 30-min cleaning slots,
    /// and calculates the full VAT/gross price breakdown using the pricing tier active at booking start.
    static member PlanAndPriceBooking
        (
            nowUtc: DateTimeOffset,
            roomStatus: RoomStatusCode,
            roomCapacity: int,
            declaredAttendees: int,
            startUtc: DateTimeOffset,
            endUtc: DateTimeOffset,
            existingSlots: IReadOnlyList<ExistingSlotDto>,
            pricingTiers: IReadOnlyList<PricingTierDto>
        ) : DomainValidationResult<BookingQuoteDto> =
        InteropMappings.toRoomStatus roomStatus
        |> Result.bind (fun status ->
            InteropMappings.toExistingSlots existingSlots
            |> Result.bind (fun slots ->
                SchedulingEngine.planBookingSlots nowUtc status roomCapacity declaredAttendees startUtc endUtc slots
                |> Result.bind (fun planned ->
                    let tiers = InteropMappings.toPricingTiers pricingTiers
                    PricingEngine.findActiveTier planned.BookingStartUtc tiers
                    |> Result.bind (fun activeTier ->
                        PricingEngine.calculateBookingPrice activeTier planned.BookingDurationMinutes
                        |> Result.map (fun breakdown ->
                            BookingQuoteDto(
                                InteropMappings.fromPlannedSlots planned,
                                InteropMappings.fromPriceBreakdown breakdown
                            ))))))
        |> InteropMappings.toResult

    /// Validates a finite or indefinite technical block (FR-21).
    static member ValidateTechnicalBlock
        (startUtc: DateTimeOffset, endUtc: Nullable<DateTimeOffset>)
        : DomainValidationResult<TechnicalBlockBoundsDto> =
        SchedulingEngine.validateTechnicalBlock startUtc (Option.ofNullable endUtc)
        |> Result.map (fun bounds ->
            match bounds with
            | SlotBounds.Finite (s, e) -> TechnicalBlockBoundsDto(s, Nullable e)
            | SlotBounds.OpenEnded s -> TechnicalBlockBoundsDto(s, Nullable()))
        |> InteropMappings.toResult

    /// Finds IDs of all active existing slots colliding with a candidate technical block (FR-22).
    static member FindConflictingSlotIds
        (
            blockStartUtc: DateTimeOffset,
            blockEndUtc: Nullable<DateTimeOffset>,
            existingSlots: IReadOnlyList<ExistingSlotDto>
        ) : DomainValidationResult<IReadOnlyList<Guid>> =
        SchedulingEngine.validateTechnicalBlock blockStartUtc (Option.ofNullable blockEndUtc)
        |> Result.bind (fun bounds ->
            InteropMappings.toExistingSlots existingSlots
            |> Result.map (fun slots ->
                SchedulingEngine.findConflictingSlots bounds slots
                |> List.map (fun s -> s.SlotId)
                |> Array.ofList
                :> IReadOnlyList<Guid>))
        |> InteropMappings.toResult

    /// Calculates expiration timestamp for a Pending reservation hold (default 5 minutes).
    static member CalculatePendingHoldExpiration(createdAtUtc: DateTimeOffset) : DomainValidationResult<DateTimeOffset> =
        SchedulingEngine.calculatePendingHoldExpiration createdAtUtc
        |> InteropMappings.toResult

    static member TryTransitionRoom
        (current: RoomStatusCode, command: RoomTransitionCommand)
        : DomainValidationResult<RoomStatusCode> =
        InteropMappings.toRoomStatus current
        |> Result.bind (fun st ->
            InteropMappings.toRoomCommand command
            |> Result.bind (RoomStateMachine.transition st)
            |> Result.map InteropMappings.fromRoomStatus)
        |> InteropMappings.toResult

    static member TryTransitionReservation
        (current: ReservationStatusCode, command: ReservationTransitionCommand)
        : DomainValidationResult<ReservationStatusCode> =
        InteropMappings.toReservationStatus current
        |> Result.bind (fun st ->
            InteropMappings.toReservationCommand command
            |> Result.bind (ReservationStateMachine.transition st)
            |> Result.map InteropMappings.fromReservationStatus)
        |> InteropMappings.toResult

    static member TryTransitionPayment
        (current: PaymentStatusCode, command: PaymentTransitionCommand)
        : DomainValidationResult<PaymentStatusCode> =
        InteropMappings.toPaymentStatus current
        |> Result.bind (fun st ->
            InteropMappings.toPaymentCommand command
            |> Result.bind (PaymentStateMachine.transition st)
            |> Result.map InteropMappings.fromPaymentStatus)
        |> InteropMappings.toResult

    static member TryTransitionCleaningTask
        (current: CleaningTaskStatusCode, command: CleaningTaskTransitionCommand)
        : DomainValidationResult<CleaningTaskStatusCode> =
        InteropMappings.toCleaningStatus current
        |> Result.bind (fun st ->
            InteropMappings.toCleaningCommand command
            |> Result.bind (CleaningTaskStateMachine.transition st)
            |> Result.map InteropMappings.fromCleaningStatus)
        |> InteropMappings.toResult
