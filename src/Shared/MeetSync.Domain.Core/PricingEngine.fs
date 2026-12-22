namespace MeetSync.Domain.Core

open System

module PricingEngine =

    let private roundMoney (amount: decimal) : decimal =
        Math.Round(amount, 2, MidpointRounding.AwayFromZero)

    /// Validates structural and temporal invariants of a pricing tier.
    let validatePricingTier (tier: PricingTier) : Result<PricingTier, DomainError> =
        if tier.HourlyNetRate <= 0m then
            Error (InvalidPricingRate tier.HourlyNetRate)
        elif tier.VatRatePercent < 0 || tier.VatRatePercent > 100 then
            Error (InvalidVatRate tier.VatRatePercent)
        elif String.IsNullOrWhiteSpace(tier.Currency) || tier.Currency.Trim().Length <> 3 then
            Error (InvalidCurrency tier.Currency)
        else
            SchedulingEngine.validateUtc "ValidFromUtc" tier.ValidFromUtc
            |> Result.bind (fun validFrom ->
                match tier.ValidToUtc with
                | None ->
                    Ok { tier with Currency = tier.Currency.Trim().ToUpperInvariant() }
                | Some rawTo ->
                    SchedulingEngine.validateUtc "ValidToUtc" rawTo
                    |> Result.bind (fun validTo ->
                        if validTo <= validFrom then
                            Error (InvalidTimeRange (validFrom, validTo))
                        else
                            Ok { tier with Currency = tier.Currency.Trim().ToUpperInvariant() }))

    /// Computes hourly gross rate from net rate and VAT percentage.
    let calculateHourlyGross (hourlyNetRate: decimal) (vatRatePercent: int) : decimal =
        let vatMultiplier = 1m + (decimal vatRatePercent / 100m)
        roundMoney (hourlyNetRate * vatMultiplier)

    /// Selects the pricing tier active at the specified UTC timestamp.
    let findActiveTier (atUtc: DateTimeOffset) (tiers: PricingTier list) : Result<PricingTier, DomainError> =
        SchedulingEngine.validateUtc "atUtc" atUtc
        |> Result.bind (fun validAt ->
            let isActive (t: PricingTier) =
                t.ValidFromUtc <= validAt
                && match t.ValidToUtc with
                   | None -> true
                   | Some validTo -> validAt < validTo

            match tiers |> List.tryFind isActive with
            | Some tier -> validatePricingTier tier
            | None -> Error (NoActivePricingTier validAt))

    /// Calculates total net, VAT, gross, and Stripe minor units (e.g., grosze for PLN) for a booking duration.
    /// Cleaning buffer duration is intentionally excluded from billing.
    let calculateBookingPrice
        (tier: PricingTier)
        (bookingDurationMinutes: int)
        : Result<PriceBreakdown, DomainError> =
        if bookingDurationMinutes <= 0 || bookingDurationMinutes % SchedulingEngine.SlotIncrementMinutes <> 0 then
            Error (InvalidSlotDuration bookingDurationMinutes)
        else
            validatePricingTier tier
            |> Result.map (fun validTier ->
                let hours = decimal bookingDurationMinutes / 60m
                let vatMultiplier = 1m + (decimal validTier.VatRatePercent / 100m)
                let hourlyGross = calculateHourlyGross validTier.HourlyNetRate validTier.VatRatePercent
                let totalNet = roundMoney (validTier.HourlyNetRate * hours)
                let totalGross = roundMoney (totalNet * vatMultiplier)
                let vatAmount = totalGross - totalNet
                let minorUnits = int64 (Math.Round(totalGross * 100m, 0, MidpointRounding.AwayFromZero))

                { HourlyNetRate = validTier.HourlyNetRate
                  HourlyGrossRate = hourlyGross
                  VatRatePercent = validTier.VatRatePercent
                  BookingDurationMinutes = bookingDurationMinutes
                  TotalNet = totalNet
                  VatAmount = vatAmount
                  TotalGross = totalGross
                  TotalGrossMinorUnits = minorUnits
                  Currency = validTier.Currency })
