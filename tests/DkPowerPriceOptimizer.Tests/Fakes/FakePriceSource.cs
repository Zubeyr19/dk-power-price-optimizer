using DkPowerPriceOptimizer.Api.Models;
using DkPowerPriceOptimizer.Api.Services;

namespace DkPowerPriceOptimizer.Tests.Fakes;

/// <summary>
/// In-memory <see cref="IPriceSource"/> for tests. Returns preloaded prices that
/// overlap the requested window, so no network call is ever made.
/// </summary>
public sealed class FakePriceSource : IPriceSource
{
    private readonly IReadOnlyList<HourlyPrice> _prices;

    public int CallCount { get; private set; }

    public FakePriceSource(IReadOnlyList<HourlyPrice> prices)
    {
        _prices = prices;
    }

    public Task<IReadOnlyList<HourlyPrice>> GetPricesAsync(
        string priceArea,
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken = default)
    {
        CallCount++;

        var slice = _prices
            .Where(p => string.Equals(p.PriceArea, priceArea, StringComparison.OrdinalIgnoreCase)
                        && p.HourUtc >= startUtc
                        && p.HourUtc < endUtc)
            .OrderBy(p => p.HourUtc)
            .ToList();

        return Task.FromResult<IReadOnlyList<HourlyPrice>>(slice);
    }
}
