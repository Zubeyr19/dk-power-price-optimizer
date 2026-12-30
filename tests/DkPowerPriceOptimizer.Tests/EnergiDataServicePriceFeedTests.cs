using DkPowerPriceOptimizer.Api.Services;
using Microsoft.Extensions.Logging.Abstractions;

namespace DkPowerPriceOptimizer.Tests;

public sealed class EnergiDataServicePriceFeedTests
{
    private static string BuildUri(DateTime startUtc, DateTime endUtc)
        => EnergiDataServicePriceFeed.BuildRequestUri(startUtc, endUtc);

    [Fact]
    public void BuildRequestUri_TargetsDayAheadPricesDatasetWithoutARowLimit()
    {
        var uri = BuildUri(
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));

        Assert.StartsWith("dataset/DayAheadPrices?", uri);
        Assert.Contains("limit=0", uri);
    }

    [Fact]
    public void BuildRequestUri_ConvertsBoundsToDanishWinterTime()
    {
        var uri = BuildUri(
            new DateTime(2026, 1, 14, 23, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 1, 15, 23, 0, 0, DateTimeKind.Utc));

        Assert.Contains("start=2026-01-15T00:00", uri);
        Assert.Contains("end=2026-01-16T00:00", uri);
    }

    [Fact]
    public void BuildRequestUri_ConvertsBoundsToDanishSummerTime()
    {
        var uri = BuildUri(
            new DateTime(2026, 6, 30, 22, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 7, 1, 22, 0, 0, DateTimeKind.Utc));

        Assert.Contains("start=2026-07-01T00:00", uri);
        Assert.Contains("end=2026-07-02T00:00", uri);
    }

    [Fact]
    public void BuildRequestUri_UrlEncodesPriceAreaFilter()
    {
        var uri = BuildUri(
            new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Utc));

        // The raw filter {"PriceArea":["DK1","DK2"]} must be percent-encoded.
        Assert.Contains("filter=%7B%22PriceArea%22%3A%5B%22DK1%22%2C%22DK2%22%5D%7D", uri);
        Assert.DoesNotContain("filter={", uri);
    }

    [Fact]
    public async Task FetchAsync_ReportsATimeoutAsAFailedRequest()
    {
        using var client = new HttpClient(new HangingHandler())
        {
            BaseAddress = new Uri("http://localhost/"),
            Timeout = TimeSpan.FromMilliseconds(20)
        };
        var feed = new EnergiDataServicePriceFeed(client, NullLogger<EnergiDataServicePriceFeed>.Instance);

        await Assert.ThrowsAsync<HttpRequestException>(() => feed.FetchAsync(DateTime.UtcNow, DateTime.UtcNow));
    }

    private sealed class HangingHandler : HttpMessageHandler
    {
        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
            throw new InvalidOperationException("Unreachable");
        }
    }
}
