namespace DkPowerPriceOptimizer.Api.Models;

/// <summary>
/// A normalised hourly electricity price for a single price area.
/// Spot prices from the upstream source are quoted per MWh; this model
/// exposes the more useful consumer unit of DKK per kWh.
/// </summary>
public sealed record HourlyPrice
{
    /// <summary>Start of the hour in UTC.</summary>
    public required DateTime HourUtc { get; init; }

    /// <summary>Start of the hour in Danish local time.</summary>
    public required DateTime HourDk { get; init; }

    /// <summary>Price area, e.g. "DK1" or "DK2".</summary>
    public required string PriceArea { get; init; }

    /// <summary>Spot price in DKK per kWh.</summary>
    public required decimal PriceDkkPerKwh { get; init; }

    /// <summary>Original spot price in DKK per MWh as supplied by the source.</summary>
    public required decimal PriceDkkPerMwh { get; init; }
}
