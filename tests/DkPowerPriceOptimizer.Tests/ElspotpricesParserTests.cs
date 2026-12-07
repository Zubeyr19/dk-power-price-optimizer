using DkPowerPriceOptimizer.Api.Services;

namespace DkPowerPriceOptimizer.Tests;

public sealed class ElspotpricesParserTests
{
    private static string LoadFixture(string name)
        => File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Fixtures", name));

    [Fact]
    public void Parse_ReadsAllUsableRecords()
    {
        var prices = ElspotpricesParser.Parse(LoadFixture("elspotprices-dk1.json"));

        Assert.Equal(6, prices.Count);
        Assert.All(prices, p => Assert.Equal("DK1", p.PriceArea));
    }

    [Fact]
    public void Parse_ConvertsMwhPricesToPerKwh()
    {
        var prices = ElspotpricesParser.Parse(LoadFixture("elspotprices-dk1.json"));

        var first = prices.First(p => p.HourUtc == new DateTime(2024, 1, 15, 0, 0, 0, DateTimeKind.Utc));

        Assert.Equal(365.90m, first.PriceDkkPerMwh);
        // 365.90 DKK/MWh / 1000 = 0.3659 DKK/kWh.
        Assert.Equal(0.3659m, first.PriceDkkPerKwh);
    }

    [Fact]
    public void Parse_OrdersRecordsOldestFirst()
    {
        var prices = ElspotpricesParser.Parse(LoadFixture("elspotprices-dk1.json"));

        var timestamps = prices.Select(p => p.HourUtc).ToList();
        var sorted = timestamps.OrderBy(t => t).ToList();

        Assert.Equal(sorted, timestamps);
    }

    [Fact]
    public void Parse_TreatsHourUtcAsUtcKind()
    {
        var prices = ElspotpricesParser.Parse(LoadFixture("elspotprices-dk1.json"));

        Assert.All(prices, p => Assert.Equal(DateTimeKind.Utc, p.HourUtc.Kind));
    }

    [Fact]
    public void Parse_SkipsRecordsMissingDkkPrice()
    {
        var prices = ElspotpricesParser.Parse(LoadFixture("elspotprices-with-nulls.json"));

        // One of the three records has a null SpotPriceDKK and must be dropped.
        Assert.Equal(2, prices.Count);
        Assert.DoesNotContain(prices, p => p.HourUtc == new DateTime(2024, 1, 15, 2, 0, 0, DateTimeKind.Utc));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Parse_ReturnsEmptyForBlankInput(string json)
    {
        var prices = ElspotpricesParser.Parse(json);

        Assert.Empty(prices);
    }

    [Fact]
    public void Parse_ReturnsEmptyWhenNoRecords()
    {
        var prices = ElspotpricesParser.Parse("{\"total\":0,\"records\":[]}");

        Assert.Empty(prices);
    }
}
