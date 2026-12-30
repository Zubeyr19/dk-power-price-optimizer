using DkPowerPriceOptimizer.Api.Models;

namespace DkPowerPriceOptimizer.Api.Services;

/// <summary>
/// <see cref="IPriceSource"/> that keeps the latest prices in memory. Energi Data
/// Service rejects frequent requests with 429 Too Many Requests, so one upstream
/// call covers both price areas for today and tomorrow and is shared by all callers.
/// </summary>
public sealed class CachingPriceSource : IPriceSource
{
    /// <summary>Short enough to pick up tomorrow's prices soon after they are published.</summary>
    internal static readonly TimeSpan TimeToLive = TimeSpan.FromMinutes(10);

    private static readonly TimeSpan Window = TimeSpan.FromDays(2);

    private readonly Func<IPriceFeed> _feedFactory;
    private readonly TimeProvider _timeProvider;
    private readonly ILogger<CachingPriceSource> _logger;
    private readonly SemaphoreSlim _refreshLock = new(1, 1);
    private Entry? _entry;

    /// <param name="feedFactory">
    /// Creates a feed per fetch, so this singleton does not hold on to one HttpClient.
    /// </param>
    public CachingPriceSource(
        Func<IPriceFeed> feedFactory,
        TimeProvider timeProvider,
        ILogger<CachingPriceSource> logger)
    {
        _feedFactory = feedFactory;
        _timeProvider = timeProvider;
        _logger = logger;
    }

    public async Task<IReadOnlyList<HourlyPrice>> GetPricesAsync(
        string priceArea,
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken = default)
    {
        var entry = await GetEntryAsync(startUtc, endUtc, cancellationToken);

        return entry.Prices
            .Where(p => p.PriceArea == priceArea && p.HourUtc >= startUtc && p.HourUtc < endUtc)
            .ToList();
    }

    private async Task<Entry> GetEntryAsync(DateTime startUtc, DateTime endUtc, CancellationToken cancellationToken)
    {
        await _refreshLock.WaitAsync(cancellationToken);
        try
        {
            var now = _timeProvider.GetUtcNow();
            var cached = _entry is { } e && e.StartUtc <= startUtc && e.EndUtc >= endUtc ? e : null;
            if (cached is not null && now - cached.FetchedAt < TimeToLive)
            {
                return cached;
            }

            var fetchEndUtc = endUtc > startUtc + Window ? endUtc : startUtc + Window;
            try
            {
                var prices = await _feedFactory().FetchAsync(startUtc, fetchEndUtc, cancellationToken);
                return _entry = new Entry(startUtc, fetchEndUtc, now, prices);
            }
            catch (HttpRequestException ex) when (cached is not null)
            {
                // Published day-ahead prices do not change, so older data is still right.
                _logger.LogWarning(ex, "Could not refresh prices, serving those from {FetchedAt}", cached.FetchedAt);
                return cached;
            }
        }
        finally
        {
            _refreshLock.Release();
        }
    }

    private sealed record Entry(
        DateTime StartUtc,
        DateTime EndUtc,
        DateTimeOffset FetchedAt,
        IReadOnlyList<HourlyPrice> Prices);
}
