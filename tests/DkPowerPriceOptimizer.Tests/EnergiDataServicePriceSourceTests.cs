using DkPowerPriceOptimizer.Api.Services;

namespace DkPowerPriceOptimizer.Tests;

public sealed class EnergiDataServicePriceSourceTests
{
    [Fact]
    public void BuildRequestUri_TargetsElspotpricesDataset()
    {
        var uri = EnergiDataServicePriceSource.BuildRequestUri(
            "DK1",
            new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc));

        Assert.StartsWith("dataset/Elspotprices?", uri);
    }

    [Fact]
    public void BuildRequestUri_IncludesStartAndEndInMinuteResolution()
    {
        var uri = EnergiDataServicePriceSource.BuildRequestUri(
            "DK2",
            new DateTime(2024, 3, 10, 6, 0, 0, DateTimeKind.Utc),
            new DateTime(2024, 3, 11, 6, 0, 0, DateTimeKind.Utc));

        Assert.Contains("start=2024-03-10T06:00", uri);
        Assert.Contains("end=2024-03-11T06:00", uri);
    }

    [Fact]
    public void BuildRequestUri_UrlEncodesPriceAreaFilter()
    {
        var uri = EnergiDataServicePriceSource.BuildRequestUri(
            "DK1",
            new DateTime(2024, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2024, 1, 2, 0, 0, 0, DateTimeKind.Utc));

        // The raw filter {"PriceArea":["DK1"]} must be percent-encoded.
        Assert.Contains("filter=%7B%22PriceArea%22%3A%5B%22DK1%22%5D%7D", uri);
        Assert.DoesNotContain("filter={", uri);
    }
}
