using DkPowerPriceOptimizer.Api.Models;
using DkPowerPriceOptimizer.Api.Services;

namespace DkPowerPriceOptimizer.Tests;

public sealed class PriceCalculatorTests
{
    private readonly PriceCalculator _calculator = new();

    private static HourlyPrice Hour(int utcHour, decimal dkkPerKwh, string area = "DK1")
    {
        var utc = new DateTime(2024, 1, 15, utcHour, 0, 0, DateTimeKind.Utc);
        return new HourlyPrice
        {
            HourUtc = utc,
            HourDk = utc.AddHours(1),
            PriceArea = area,
            PriceDkkPerKwh = dkkPerKwh,
            PriceDkkPerMwh = dkkPerKwh * 1000m
        };
    }

    private static IReadOnlyList<HourlyPrice> SamplePrices() => new List<HourlyPrice>
    {
        Hour(10, 1.20m),
        Hour(11, 0.80m),
        Hour(12, 0.40m),
        Hour(13, 0.95m),
        Hour(14, 0.25m),
        Hour(15, 0.60m)
    };

    [Fact]
    public void Evaluate_ReturnsRequestedNumberOfCheapestHoursInPriceOrder()
    {
        var now = new DateTime(2024, 1, 15, 10, 30, 0, DateTimeKind.Utc);

        var result = _calculator.Evaluate(SamplePrices(), hours: 3, now);

        Assert.Equal(3, result.CheapestHours.Count);
        var kwh = result.CheapestHours.Select(h => h.PriceDkkPerKwh).ToArray();
        Assert.Equal(new[] { 0.25m, 0.40m, 0.60m }, kwh);
    }

    [Fact]
    public void Evaluate_RecommendsWaitWhenACheaperHourIsAhead()
    {
        // "now" is inside the 10:00 UTC hour priced at 1.20; 14:00 is cheapest at 0.25.
        var now = new DateTime(2024, 1, 15, 10, 15, 0, DateTimeKind.Utc);

        var result = _calculator.Evaluate(SamplePrices(), hours: 3, now);

        Assert.Equal(RunRecommendation.Wait, result.Recommendation);
        Assert.Equal(1.20m, result.CurrentHour!.PriceDkkPerKwh);
        Assert.Equal(0.25m, result.BestHour!.PriceDkkPerKwh);
        Assert.Equal(0.95m, result.PotentialSavingDkkPerKwh);
    }

    [Fact]
    public void Evaluate_RecommendsRunNowWhenCurrentHourIsCheapest()
    {
        // "now" is inside the 14:00 UTC hour, which is the cheapest at 0.25.
        var now = new DateTime(2024, 1, 15, 14, 5, 0, DateTimeKind.Utc);

        var result = _calculator.Evaluate(SamplePrices(), hours: 3, now);

        Assert.Equal(RunRecommendation.RunNow, result.Recommendation);
        Assert.Equal(result.CurrentHour!.HourUtc, result.BestHour!.HourUtc);
        Assert.Equal(0m, result.PotentialSavingDkkPerKwh);
    }

    [Fact]
    public void Evaluate_IgnoresHoursThatHaveAlreadyPassed()
    {
        // "now" is inside the 13:00 UTC hour, so 10-12 are in the past.
        var now = new DateTime(2024, 1, 15, 13, 30, 0, DateTimeKind.Utc);

        var result = _calculator.Evaluate(SamplePrices(), hours: 5, now);

        Assert.All(result.CheapestHours, h => Assert.True(h.HourUtc.AddHours(1) > now));
        // Only 13, 14, 15 remain upcoming.
        Assert.Equal(3, result.CheapestHours.Count);
        Assert.Equal(0.25m, result.BestHour!.PriceDkkPerKwh);
    }

    [Fact]
    public void Evaluate_WhenNowBeforeData_TreatsFirstHourAsCurrent()
    {
        var now = new DateTime(2024, 1, 15, 8, 0, 0, DateTimeKind.Utc);

        var result = _calculator.Evaluate(SamplePrices(), hours: 2, now);

        Assert.Equal(10, result.CurrentHour!.HourUtc.Hour);
    }

    [Fact]
    public void Evaluate_ClampsHoursToAtLeastOne()
    {
        var now = new DateTime(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

        var result = _calculator.Evaluate(SamplePrices(), hours: 0, now);

        Assert.Single(result.CheapestHours);
    }

    [Fact]
    public void Evaluate_CapsResultsToAvailableUpcomingHours()
    {
        var now = new DateTime(2024, 1, 15, 15, 0, 0, DateTimeKind.Utc);

        var result = _calculator.Evaluate(SamplePrices(), hours: 10, now);

        // Only the 15:00 hour is still upcoming.
        Assert.Single(result.CheapestHours);
    }

    [Fact]
    public void Evaluate_WithNoUpcomingHours_ReturnsEmptyWaitResult()
    {
        var now = new DateTime(2024, 1, 16, 0, 0, 0, DateTimeKind.Utc);

        var result = _calculator.Evaluate(SamplePrices(), hours: 3, now);

        Assert.Empty(result.CheapestHours);
        Assert.Null(result.CurrentHour);
        Assert.Null(result.BestHour);
        Assert.Equal(RunRecommendation.Wait, result.Recommendation);
    }

    [Fact]
    public void Evaluate_WithEmptyInput_DoesNotThrow()
    {
        var now = new DateTime(2024, 1, 15, 10, 0, 0, DateTimeKind.Utc);

        var result = _calculator.Evaluate(Array.Empty<HourlyPrice>(), hours: 3, now);

        Assert.Empty(result.CheapestHours);
        Assert.Equal(string.Empty, result.PriceArea);
    }
}
