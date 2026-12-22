module MeetSync.Domain.Core.Tests.PricingEngineTests

open System
open Xunit
open MeetSync.Domain.Core

let private utc y m d h min = DateTimeOffset(y, m, d, h, min, 0, TimeSpan.Zero)

[<Fact>]
let ``Calculates net, 23% VAT, gross, and Stripe minor units for 90-minute booking`` () =
    let tier =
        { TierId = Guid.NewGuid()
          HourlyNetRate = 100.00m
          VatRatePercent = 23
          Currency = "pln"
          ValidFromUtc = utc 2026 1 1 0 0
          ValidToUtc = None }

    let result = PricingEngine.calculateBookingPrice tier 90

    match result with
    | Ok price ->
        Assert.Equal("PLN", price.Currency)
        Assert.Equal(123.00m, price.HourlyGrossRate)
        Assert.Equal(150.00m, price.TotalNet)
        Assert.Equal(34.50m, price.VatAmount)
        Assert.Equal(184.50m, price.TotalGross)
        Assert.Equal(18450L, price.TotalGrossMinorUnits)
    | Error err ->
        Assert.Fail($"Expected Ok, got Error: {err}")

[<Fact>]
let ``Selects pricing tier active at booking start timestamp`` () =
    let oldTier =
        { TierId = Guid.NewGuid()
          HourlyNetRate = 80.00m
          VatRatePercent = 23
          Currency = "PLN"
          ValidFromUtc = utc 2026 1 1 0 0
          ValidToUtc = Some (utc 2026 12 1 0 0) }

    let currentTier =
        { TierId = Guid.NewGuid()
          HourlyNetRate = 120.00m
          VatRatePercent = 23
          Currency = "PLN"
          ValidFromUtc = utc 2026 12 1 0 0
          ValidToUtc = None }

    let result = PricingEngine.findActiveTier (utc 2026 12 22 10 0) [ oldTier; currentTier ]

    match result with
    | Ok found -> Assert.Equal(currentTier.TierId, found.TierId)
    | Error err -> Assert.Fail($"Expected Ok, got Error: {err}")
