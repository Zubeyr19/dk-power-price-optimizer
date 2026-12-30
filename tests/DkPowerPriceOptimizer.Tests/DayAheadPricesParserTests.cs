using DkPowerPriceOptimizer.Api.Models;
using DkPowerPriceOptimizer.Api.Services;

namespace DkPowerPriceOptimizer.Tests;

public sealed class DayAheadPricesParserTests
{
    private static string LoadFixture(string name)
        => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

    private static DayAheadPriceRecord Quarter(string utc, string dk, decimal dkkPerMwh, string area = "DK1")
        => new()
        {
            TimeUtc = DateTime.Parse(utc),
            TimeDk = DateTime.Parse(dk),
            PriceArea = area,
            DayAheadPriceDkk = dkkPerMwh
        };

    [Fact]
    public void Parse_CombinesQuartersIntoOnePricePerHour()
    {
        var prices = DayAheadPricesParser.Parse(LoadFixture("dayaheadprices-dk1.json"));

        // 24 quarter-hour records cover six hours.
        Assert.Equal(6, prices.Count);
        Assert.All(prices, p => Assert.Equal("DK1", p.PriceArea));
        Assert.All(prices, p => Assert.Equal(0, p.HourUtc.Minute));
        Assert.All(prices, p => Assert.Equal(0, p.HourDk.Minute));
    }

    [Fact]
    public void Parse_AveragesQuartersAndConvertsMwhPricesToPerKwh()
    {
        var prices = DayAheadPricesParser.Parse(LoadFixture("dayaheadprices-dk1.json"));

        var first = prices.First(p => p.HourUtc == new DateTime(2026, 1, 15, 0, 0, 0, DateTimeKind.Utc));

        // Quarters: 353.90, 361.90, 369.90, 377.90 DKK/MWh.
        Assert.Equal(365.90m, first.PriceDkkPerMwh);
        Assert.Equal(0.3659m, first.PriceDkkPerKwh);
        Assert.Equal(new DateTime(2026, 1, 15, 1, 0, 0), first.HourDk);
    }

    [Fact]
    public void Parse_OrdersRecordsOldestFirst()
    {
        var prices = DayAheadPricesParser.Parse(LoadFixture("dayaheadprices-dk1.json"));

        var timestamps = prices.Select(p => p.HourUtc).ToList();
        var sorted = timestamps.OrderBy(t => t).ToList();

        Assert.Equal(sorted, timestamps);
    }

    [Fact]
    public void Parse_TreatsHourUtcAsUtcKind()
    {
        var prices = DayAheadPricesParser.Parse(LoadFixture("dayaheadprices-dk1.json"));

        Assert.All(prices, p => Assert.Equal(DateTimeKind.Utc, p.HourUtc.Kind));
    }

    [Fact]
    public void Parse_SkipsRecordsMissingDkkPrice()
    {
        var prices = DayAheadPricesParser.Parse(LoadFixture("dayaheadprices-with-nulls.json"));

        // The 02:00 hour has no usable price and is dropped. The 01:00 hour
        // averages the two quarters that do have one.
        Assert.Equal(2, prices.Count);
        Assert.DoesNotContain(prices, p => p.HourUtc.Hour == 2);
        Assert.Equal(550m, prices.Single(p => p.HourUtc.Hour == 1).PriceDkkPerMwh);
    }

    [Fact]
    public void Parse_KeepsPriceAreasApart()
    {
        var prices = DayAheadPricesParser.Parse(new DayAheadPricesResponse
        {
            Records =
            {
                Quarter("2026-01-15T00:00", "2026-01-15T01:00", 100m, "DK1"),
                Quarter("2026-01-15T00:00", "2026-01-15T01:00", 300m, "DK2")
            }
        });

        Assert.Equal(new[] { ("DK1", 100m), ("DK2", 300m) }, prices.Select(p => (p.PriceArea, p.PriceDkkPerMwh)));
    }

    [Fact]
    public void Parse_KeepsTheRepeatedHourApartWhenDaylightSavingTimeEnds()
    {
        // 25 October 2026: 02:00 Danish time happens twice.
        var prices = DayAheadPricesParser.Parse(new DayAheadPricesResponse
        {
            Records =
            {
                Quarter("2026-10-25T00:00", "2026-10-25T02:00", 100m),
                Quarter("2026-10-25T01:00", "2026-10-25T02:00", 300m)
            }
        });

        Assert.Equal(new[] { 100m, 300m }, prices.Select(p => p.PriceDkkPerMwh));
        Assert.All(prices, p => Assert.Equal(2, p.HourDk.Hour));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_ReturnsEmptyForBlankInput(string json)
    {
        var prices = DayAheadPricesParser.Parse(json);

        Assert.Empty(prices);
    }

    [Fact]
    public void Parse_ReturnsEmptyWhenNoRecords()
    {
        var prices = DayAheadPricesParser.Parse("{\"total\":0,\"records\":[]}");

        Assert.Empty(prices);
    }
}
