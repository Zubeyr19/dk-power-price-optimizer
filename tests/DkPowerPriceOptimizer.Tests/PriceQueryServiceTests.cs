using DkPowerPriceOptimizer.Api.Models;
using DkPowerPriceOptimizer.Api.Services;
using DkPowerPriceOptimizer.Tests.Fakes;

namespace DkPowerPriceOptimizer.Tests;

public sealed class PriceQueryServiceTests
{
    private static HourlyPrice Hour(DateTime utc, decimal dkkPerKwh, string area)
        => new()
        {
            HourUtc = DateTime.SpecifyKind(utc, DateTimeKind.Utc),
            HourDk = utc.AddHours(1),
            PriceArea = area,
            PriceDkkPerKwh = dkkPerKwh,
            PriceDkkPerMwh = dkkPerKwh * 1000m
        };

    private static List<HourlyPrice> TwoDaysOfPrices()
    {
        var prices = new List<HourlyPrice>();
        // 2024-01-15 and 2024-01-16, 24 hours each, for DK1.
        for (var h = 0; h < 48; h++)
        {
            var utc = new DateTime(2024, 1, 15, 0, 0, 0, DateTimeKind.Utc).AddHours(h);
            // Deterministic varying price, cheapest at hour 36.
            var price = 1.00m + Math.Abs(36 - h) * 0.01m;
            prices.Add(Hour(utc, price, "DK1"));
        }
        return prices;
    }

    [Fact]
    public async Task GetTodayAsync_ReturnsOnlyPricesWithinTheDanishDay()
    {
        // Midday on 2024-01-15 UTC (so well within the Danish day).
        var clock = new FixedTimeProvider(new DateTimeOffset(2024, 1, 15, 12, 0, 0, TimeSpan.Zero));
        var source = new FakePriceSource(TwoDaysOfPrices());
        var service = new PriceQueryService(source, new PriceCalculator(), clock);

        var today = await service.GetTodayAsync("DK1");

        Assert.NotEmpty(today);
        // Danish winter day starts 23:00 UTC the previous day and ends 23:00 UTC same day.
        Assert.All(today, p => Assert.True(p.HourUtc < new DateTime(2024, 1, 15, 23, 0, 0, DateTimeKind.Utc)));
        Assert.Equal(1, source.CallCount);
    }

    [Fact]
    public async Task GetCheapestAsync_UsesTheFakeSourceAndNeverHitsTheNetwork()
    {
        var clock = new FixedTimeProvider(new DateTimeOffset(2024, 1, 15, 12, 0, 0, TimeSpan.Zero));
        var source = new FakePriceSource(TwoDaysOfPrices());
        var service = new PriceQueryService(source, new PriceCalculator(), clock);

        var result = await service.GetCheapestAsync("DK1", hours: 3);

        Assert.Equal("DK1", result.PriceArea);
        Assert.Equal(3, result.CheapestHours.Count);
        Assert.NotNull(result.BestHour);
        Assert.Equal(1, source.CallCount);
    }
}
