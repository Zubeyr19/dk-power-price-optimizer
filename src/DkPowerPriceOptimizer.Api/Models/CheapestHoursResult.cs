namespace DkPowerPriceOptimizer.Api.Models;

/// <summary>
/// The outcome of a "run now vs. wait" evaluation for a price area.
/// </summary>
public sealed record CheapestHoursResult
{
    public required string PriceArea { get; init; }

    /// <summary>The N cheapest upcoming hours, ordered cheapest first.</summary>
    public required IReadOnlyList<HourlyPrice> CheapestHours { get; init; }

    /// <summary>The price of the current / next available hour, if known.</summary>
    public HourlyPrice? CurrentHour { get; init; }

    /// <summary>The single cheapest upcoming hour, if any.</summary>
    public HourlyPrice? BestHour { get; init; }

    /// <summary>Recommended action for the user.</summary>
    public required RunRecommendation Recommendation { get; init; }

    /// <summary>Human-readable explanation of the recommendation.</summary>
    public required string Explanation { get; init; }

    /// <summary>
    /// Potential saving in DKK/kWh from waiting for the best hour instead of
    /// running in the current hour. Zero when running now is already optimal.
    /// </summary>
    public decimal PotentialSavingDkkPerKwh { get; init; }
}

/// <summary>
/// Whether the user should start their load now or wait for a cheaper hour.
/// Named to avoid any clash with BCL types.
/// </summary>
public enum RunRecommendation
{
    RunNow,
    Wait
}
