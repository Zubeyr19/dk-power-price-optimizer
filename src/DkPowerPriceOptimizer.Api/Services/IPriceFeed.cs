using DkPowerPriceOptimizer.Api.Models;

namespace DkPowerPriceOptimizer.Api.Services;

/// <summary>
/// Fetches prices from the upstream provider. Every call is a network request,
/// so callers should go through <see cref="IPriceSource"/> instead.
/// </summary>
public interface IPriceFeed
{
    /// <summary>
    /// Returns hourly prices for both Danish price areas between
    /// <paramref name="startUtc"/> (inclusive) and <paramref name="endUtc"/> (exclusive).
    /// </summary>
    Task<IReadOnlyList<HourlyPrice>> FetchAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken = default);
}
