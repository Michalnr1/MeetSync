module MeetSync.Domain.Core.Tests.InteropAndPropertyTests

open System
open Xunit
open FsCheck
open FsCheck.Xunit
open MeetSync.Domain.Core
open MeetSync.Domain.Core.Interop

[<Fact>]
let ``DomainFacade produces full booking quote for C# consumers`` () =
    let now = DateTimeOffset(2026, 12, 22, 9, 0, 0, TimeSpan.Zero)
    let startUtc = DateTimeOffset(2026, 12, 22, 10, 0, 0, TimeSpan.Zero)
    let endUtc = DateTimeOffset(2026, 12, 22, 12, 0, 0, TimeSpan.Zero)

    let tiers =
        [| PricingTierDto(
               Guid.NewGuid(),
               150.00m,
               23,
               "PLN",
               DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero),
               Nullable()
           ) |]

    let result =
        DomainFacade.PlanAndPriceBooking(
            now,
            RoomStatusCode.Available,
            12,
            8,
            startUtc,
            endUtc,
            Array.empty<ExistingSlotDto>,
            tiers
        )

    Assert.True(result.IsSuccess)
    Assert.Equal(120, result.Value.Slots.BookingDurationMinutes)
    Assert.Equal(30, result.Value.Slots.CleaningDurationMinutes)
    Assert.Equal(369.00m, result.Value.Pricing.TotalGross)
    Assert.Equal(36900L, result.Value.Pricing.TotalGrossMinorUnits)

[<Property>]
let ``Interval overlap relation is always symmetric for finite intervals``
    (NonNegativeInt startAOffset)
    (PositiveInt lenA)
    (NonNegativeInt startBOffset)
    (PositiveInt lenB)
    =
    let baseTime = DateTimeOffset(2026, 12, 22, 0, 0, 0, TimeSpan.Zero)
    let a = SlotBounds.Finite (baseTime.AddMinutes(float startAOffset), baseTime.AddMinutes(float (startAOffset + lenA)))
    let b = SlotBounds.Finite (baseTime.AddMinutes(float startBOffset), baseTime.AddMinutes(float (startBOffset + lenB)))

    SchedulingEngine.intervalsOverlap a b = SchedulingEngine.intervalsOverlap b a

[<Property>]
let ``Planned booking slot and its attached 30-min cleaning buffer never overlap``
    (PositiveInt halfHoursCount)
    =
    let clampedHalfHours = (halfHoursCount % 16) + 1
    let now = DateTimeOffset(2026, 12, 22, 8, 0, 0, TimeSpan.Zero)
    let startUtc = DateTimeOffset(2026, 12, 22, 9, 0, 0, TimeSpan.Zero)
    let endUtc = startUtc.AddMinutes(float (clampedHalfHours * 30))

    match SchedulingEngine.planBookingSlots now RoomStatus.Available 20 5 startUtc endUtc [] with
    | Ok planned ->
        let bookingBounds = SlotBounds.Finite (planned.BookingStartUtc, planned.BookingEndUtc)
        let cleaningBounds = SlotBounds.Finite (planned.CleaningStartUtc, planned.CleaningEndUtc)
        not (SchedulingEngine.intervalsOverlap bookingBounds cleaningBounds)
        && planned.CleaningDurationMinutes = 30
        && planned.BookingDurationMinutes = clampedHalfHours * 30
    | Error _ -> false

[<Property>]
let ``Price breakdown always preserves TotalGross = TotalNet + VatAmount and non-negative VAT``
    (PositiveInt netCents)
    (NonNegativeInt rawVat)
    (PositiveInt halfHours)
    =
    let netRate = decimal ((netCents % 100000) + 100) / 100m
    let vatPercent = rawVat % 101
    let durationMinutes = ((halfHours % 16) + 1) * 30

    let tier =
        { TierId = Guid.NewGuid()
          HourlyNetRate = netRate
          VatRatePercent = vatPercent
          Currency = "PLN"
          ValidFromUtc = DateTimeOffset(2026, 1, 1, 0, 0, 0, TimeSpan.Zero)
          ValidToUtc = None }

    match PricingEngine.calculateBookingPrice tier durationMinutes with
    | Ok price ->
        price.TotalGross = price.TotalNet + price.VatAmount
        && price.TotalGross >= price.TotalNet
        && price.VatAmount >= 0m
        && price.TotalGrossMinorUnits = int64 (Math.Round(price.TotalGross * 100m, 0, MidpointRounding.AwayFromZero))
    | Error _ -> false
