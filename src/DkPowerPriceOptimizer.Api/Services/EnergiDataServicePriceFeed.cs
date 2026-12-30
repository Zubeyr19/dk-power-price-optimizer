using System.Globalization;
using DkPowerPriceOptimizer.Api.Models;

namespace DkPowerPriceOptimizer.Api.Services;

/// <summary>
/// <see cref="IPriceFeed"/> backed by the public Energi Data Service
/// "DayAheadPrices" dataset. No API key is required.
/// </summary>
public sealed class EnergiDataServicePriceFeed : IPriceFeed
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<EnergiDataServicePriceFeed> _logger;

    public EnergiDataServicePriceFeed(
        HttpClient httpClient,
        ILogger<EnergiDataServicePriceFeed> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<IReadOnlyList<HourlyPrice>> FetchAsync(
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken = default)
    {
        var requestUri = BuildRequestUri(startUtc, endUtc);
        _logger.LogInformation("Fetching day-ahead prices from {RequestUri}", requestUri);

        try
        {
            using var response = await _httpClient.GetAsync(requestUri, cancellationToken);
            response.EnsureSuccessStatusCode();

            var json = await response.Content.ReadAsStringAsync(cancellationToken);
            return DayAheadPricesParser.Parse(json);
        }
        catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            // HttpClient reports its own timeout as a cancellation.
            throw new HttpRequestException("The price service did not respond in time.", ex);
        }
    }

    /// <summary>
    /// Build the dataset query. The dataset uses Danish local time for its
    /// start/end bounds, so the UTC window is converted accordingly.
    /// </summary>
    internal static string BuildRequestUri(DateTime startUtc, DateTime endUtc)
    {
        var start = DanishTime.FromUtc(startUtc).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
        var end = DanishTime.FromUtc(endUtc).ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
        var filter = Uri.EscapeDataString($"{{\"PriceArea\":[\"{PriceArea.Dk1}\",\"{PriceArea.Dk2}\"]}}");

        // limit=0 means "no limit".
        return "dataset/DayAheadPrices" +
               $"?start={start}&end={end}" +
               "&limit=0" +
               "&sort=TimeUTC%20ASC" +
               $"&filter={filter}";
    }
}
