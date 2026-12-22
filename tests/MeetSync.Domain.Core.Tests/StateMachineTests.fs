module MeetSync.Domain.Core.Tests.StateMachineTests

open Xunit
open MeetSync.Domain.Core

[<Fact>]
let ``Retired room rejects all further state transitions (NFR-12)`` () =
    let allCommands =
        [ RoomCommand.Occupy
          RoomCommand.StartCleaning
          RoomCommand.ReleaseToAvailable
          RoomCommand.ApplyTechnicalBlock
          RoomCommand.LiftTechnicalBlock
          RoomCommand.Retire ]

    for cmd in allCommands do
        let result = RoomStateMachine.transition RoomStatus.Retired cmd
        Assert.True(Result.isError result)

[<Fact>]
let ``Room lifecycle transitions follow valid booking and cleaning flow`` () =
    let result =
        Ok RoomStatus.Available
        |> Result.bind (fun s -> RoomStateMachine.transition s RoomCommand.Occupy)
        |> Result.bind (fun s -> RoomStateMachine.transition s RoomCommand.StartCleaning)
        |> Result.bind (fun s -> RoomStateMachine.transition s RoomCommand.ReleaseToAvailable)

    Assert.Equal(Ok RoomStatus.Available, result)

[<Fact>]
let ``Cancelled reservation cannot be confirmed later`` () =
    let result = ReservationStateMachine.transition ReservationStatus.Cancelled ReservationCommand.ConfirmPayment
    Assert.True(Result.isError result)

[<Fact>]
let ``Payment can only be refunded after being marked Paid`` () =
    let pendingRefund = PaymentStateMachine.transition PaymentStatus.Pending PaymentCommand.MarkRefunded
    let paidRefund = PaymentStateMachine.transition PaymentStatus.Paid PaymentCommand.MarkRefunded

    Assert.True(Result.isError pendingRefund)
    Assert.Equal(Ok PaymentStatus.Refunded, paidRefund)

[<Fact>]
let ``Cleaning task supports early completion transition (FR-16)`` () =
    let result =
        Ok CleaningTaskStatus.Scheduled
        |> Result.bind (fun s -> CleaningTaskStateMachine.transition s CleaningTaskCommand.OpenWindow)
        |> Result.bind (fun s -> CleaningTaskStateMachine.transition s CleaningTaskCommand.StaffEntered)
        |> Result.bind (fun s -> CleaningTaskStateMachine.transition s CleaningTaskCommand.CompleteEarly)

    Assert.Equal(Ok CleaningTaskStatus.CompletedEarly, result)
