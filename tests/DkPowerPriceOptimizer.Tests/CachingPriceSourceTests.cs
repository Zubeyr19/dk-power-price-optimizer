using DkPowerPriceOptimizer.Api.Models;
using DkPowerPriceOptimizer.Api.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace DkPowerPriceOptimizer.Tests;

public sealed class CachingPriceSourceTests
{
    private static readonly DateTime Start = new(2026, 1, 14, 23, 0, 0, DateTimeKind.Utc);

    private readonly StubFeed _feed = new();
    private readonly AdjustableTimeProvider _clock = new();
    private readonly CachingPriceSource _source;

    public CachingPriceSourceTests()
    {
        _source = new CachingPriceSource(() => _feed, _clock, NullLogger<CachingPriceSource>.Instance);
    }

    [Fact]
    public async Task GetPricesAsync_SharesOneFetchBetweenConcurrentCallsForBothAreas()
    {
        var results = await Task.WhenAll(
            _source.GetPricesAsync("DK1", Start, Start.AddDays(1)),
            _source.GetPricesAsync("DK1", Start, Start.AddDays(2)),
            _source.GetPricesAsync("DK2", Start, Start.AddDays(1)));

        Assert.Equal(1, _feed.CallCount);
        Assert.Equal(new[] { 24, 48, 24 }, results.Select(r => r.Count));
        Assert.All(results[2], p => Assert.Equal("DK2", p.PriceArea));
    }

    [Fact]
    public async Task GetPricesAsync_FetchesAgainWhenTheCacheHasExpired()
    {
        await _source.GetPricesAsync("DK1", Start, Start.AddDays(1));
        _clock.Advance(CachingPriceSource.TimeToLive);
        await _source.GetPricesAsync("DK1", Start, Start.AddDays(1));

        Assert.Equal(2, _feed.CallCount);
    }

    [Fact]
    public async Task GetPricesAsync_FetchesAgainWhenTheDayChanges()
    {
        await _source.GetPricesAsync("DK1", Start, Start.AddDays(1));
        await _source.GetPricesAsync("DK1", Start.AddDays(1), Start.AddDays(3));

        Assert.Equal(2, _feed.CallCount);
    }

    [Fact]
    public async Task GetPricesAsync_ServesOlderPricesWhenARefreshIsRejected()
    {
        await _source.GetPricesAsync("DK1", Start, Start.AddDays(1));
        _clock.Advance(CachingPriceSource.TimeToLive);
        _feed.Fail = true;

        var prices = await _source.GetPricesAsync("DK1", Start, Start.AddDays(1));

        Assert.Equal(24, prices.Count);
    }

    [Fact]
    public async Task GetPricesAsync_ThrowsWhenTheFirstFetchFails()
    {
        _feed.Fail = true;

        await Assert.ThrowsAsync<HttpRequestException>(
            () => _source.GetPricesAsync("DK1", Start, Start.AddDays(1)));
    }

    private sealed class StubFeed : IPriceFeed
    {
        public int CallCount { get; private set; }

        public bool Fail { get; set; }

        public async Task<IReadOnlyList<HourlyPrice>> FetchAsync(
            DateTime startUtc,
            DateTime endUtc,
            CancellationToken cancellationToken = default)
        {
            CallCount++;
            await Task.Yield();
            if (Fail)
            {
                throw new HttpRequestException("429 Too Many Requests");
            }

            var hours = (int)(endUtc - startUtc).TotalHours;
            return Enumerable.Range(0, hours)
                .SelectMany(h => new[] { "DK1", "DK2" }.Select(area => new HourlyPrice
                {
                    HourUtc = startUtc.AddHours(h),
                    HourDk = startUtc.AddHours(h + 1),
                    PriceArea = area,
                    PriceDkkPerKwh = 1m,
                    PriceDkkPerMwh = 1000m
                }))
                .ToList();
        }
    }

    private sealed class AdjustableTimeProvider : TimeProvider
    {
        private DateTimeOffset _now = new(2026, 1, 15, 12, 0, 0, TimeSpan.Zero);

        public void Advance(TimeSpan by) => _now += by;

        public override DateTimeOffset GetUtcNow() => _now;
    }
}
