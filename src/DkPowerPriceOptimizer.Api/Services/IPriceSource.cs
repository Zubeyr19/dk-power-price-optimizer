using DkPowerPriceOptimizer.Api.Models;

namespace DkPowerPriceOptimizer.Api.Services;

/// <summary>
/// Supplies hourly electricity prices for a price area over a time window.
/// Abstracting this lets the API be tested with a fake source that never
/// touches the network.
/// </summary>
public interface IPriceSource
{
    /// <summary>
    /// Returns hourly prices for the given price area between <paramref name="startUtc"/>
    /// (inclusive) and <paramref name="endUtc"/> (exclusive), ordered oldest first.
    /// </summary>
    Task<IReadOnlyList<HourlyPrice>> GetPricesAsync(
        string priceArea,
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken = default);
}
