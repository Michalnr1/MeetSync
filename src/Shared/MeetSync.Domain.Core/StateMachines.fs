namespace MeetSync.Domain.Core

[<RequireQualifiedAccess>]
type RoomCommand =
    | Occupy
    | StartCleaning
    | ReleaseToAvailable
    | ApplyTechnicalBlock
    | LiftTechnicalBlock
    | Retire

[<RequireQualifiedAccess>]
type ReservationCommand =
    | ConfirmPayment
    | StartSession
    | CompleteSession
    | Cancel

[<RequireQualifiedAccess>]
type PaymentCommand =
    | MarkPaid
    | MarkRejected
    | MarkRefunded

[<RequireQualifiedAccess>]
type CleaningTaskCommand =
    | OpenWindow
    | StaffEntered
    | CompleteOnTime
    | CompleteEarly
    | MarkMissedTimeout

module RoomStateMachine =

    let transition (current: RoomStatus) (command: RoomCommand) : Result<RoomStatus, DomainError> =
        match current, command with
        | RoomStatus.Available, RoomCommand.Occupy -> Ok RoomStatus.Occupied
        | RoomStatus.Available, RoomCommand.ApplyTechnicalBlock -> Ok RoomStatus.OutOfService
        | RoomStatus.Available, RoomCommand.Retire -> Ok RoomStatus.Retired
        | RoomStatus.Occupied, RoomCommand.StartCleaning -> Ok RoomStatus.CleaningInProgress
        | RoomStatus.Occupied, RoomCommand.ApplyTechnicalBlock -> Ok RoomStatus.OutOfService
        | RoomStatus.CleaningInProgress, RoomCommand.ReleaseToAvailable -> Ok RoomStatus.Available
        | RoomStatus.CleaningInProgress, RoomCommand.ApplyTechnicalBlock -> Ok RoomStatus.OutOfService
        | RoomStatus.OutOfService, RoomCommand.LiftTechnicalBlock -> Ok RoomStatus.Available
        | RoomStatus.OutOfService, RoomCommand.Retire -> Ok RoomStatus.Retired
        // Retired is a terminal soft-delete state (NFR-12)
        | state, cmd ->
            Error (InvalidStateTransition ("Room", string state, string cmd))

module ReservationStateMachine =

    let transition
        (current: ReservationStatus)
        (command: ReservationCommand)
        : Result<ReservationStatus, DomainError> =
        match current, command with
        | ReservationStatus.Pending, ReservationCommand.ConfirmPayment -> Ok ReservationStatus.Confirmed
        | ReservationStatus.Pending, ReservationCommand.Cancel -> Ok ReservationStatus.Cancelled
        | ReservationStatus.Confirmed, ReservationCommand.StartSession -> Ok ReservationStatus.InProgress
        | ReservationStatus.Confirmed, ReservationCommand.Cancel -> Ok ReservationStatus.Cancelled
        | ReservationStatus.InProgress, ReservationCommand.CompleteSession -> Ok ReservationStatus.Completed
        | ReservationStatus.InProgress, ReservationCommand.Cancel -> Ok ReservationStatus.Cancelled
        | state, cmd ->
            Error (InvalidStateTransition ("Reservation", string state, string cmd))

module PaymentStateMachine =

    let transition (current: PaymentStatus) (command: PaymentCommand) : Result<PaymentStatus, DomainError> =
        match current, command with
        | PaymentStatus.Pending, PaymentCommand.MarkPaid -> Ok PaymentStatus.Paid
        | PaymentStatus.Pending, PaymentCommand.MarkRejected -> Ok PaymentStatus.Rejected
        | PaymentStatus.Paid, PaymentCommand.MarkRefunded -> Ok PaymentStatus.Refunded
        | state, cmd ->
            Error (InvalidStateTransition ("Payment", string state, string cmd))

module CleaningTaskStateMachine =

    let transition
        (current: CleaningTaskStatus)
        (command: CleaningTaskCommand)
        : Result<CleaningTaskStatus, DomainError> =
        match current, command with
        | CleaningTaskStatus.Scheduled, CleaningTaskCommand.OpenWindow -> Ok CleaningTaskStatus.AwaitingEntry
        | CleaningTaskStatus.Scheduled, CleaningTaskCommand.StaffEntered -> Ok CleaningTaskStatus.InProgress
        | CleaningTaskStatus.AwaitingEntry, CleaningTaskCommand.StaffEntered -> Ok CleaningTaskStatus.InProgress
        | CleaningTaskStatus.AwaitingEntry, CleaningTaskCommand.MarkMissedTimeout -> Ok CleaningTaskStatus.MissedTimeout
        | CleaningTaskStatus.InProgress, CleaningTaskCommand.CompleteOnTime -> Ok CleaningTaskStatus.CompletedOnTime
        | CleaningTaskStatus.InProgress, CleaningTaskCommand.CompleteEarly -> Ok CleaningTaskStatus.CompletedEarly
        | CleaningTaskStatus.InProgress, CleaningTaskCommand.MarkMissedTimeout -> Ok CleaningTaskStatus.MissedTimeout
        | state, cmd ->
            Error (InvalidStateTransition ("CleaningTask", string state, string cmd))
