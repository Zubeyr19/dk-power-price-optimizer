using System.Globalization;
using DkPowerPriceOptimizer.Api.Models;

namespace DkPowerPriceOptimizer.Api.Services;

/// <summary>
/// <see cref="IPriceSource"/> backed by the public Energi Data Service
/// "Elspotprices" dataset. No API key is required.
/// </summary>
public sealed class EnergiDataServicePriceSource : IPriceSource
{
    private readonly HttpClient _httpClient;
    private readonly ILogger<EnergiDataServicePriceSource> _logger;

    public EnergiDataServicePriceSource(
        HttpClient httpClient,
        ILogger<EnergiDataServicePriceSource> logger)
    {
        _httpClient = httpClient;
        _logger = logger;
    }

    public async Task<IReadOnlyList<HourlyPrice>> GetPricesAsync(
        string priceArea,
        DateTime startUtc,
        DateTime endUtc,
        CancellationToken cancellationToken = default)
    {
        var requestUri = BuildRequestUri(priceArea, startUtc, endUtc);
        _logger.LogInformation("Fetching spot prices from {RequestUri}", requestUri);

        using var response = await _httpClient.GetAsync(requestUri, cancellationToken);
        response.EnsureSuccessStatusCode();

        var json = await response.Content.ReadAsStringAsync(cancellationToken);
        return ElspotpricesParser.Parse(json);
    }

    /// <summary>
    /// Build the dataset query. The dataset uses Danish local time for its
    /// start/end bounds, so the UTC window is converted accordingly.
    /// </summary>
    internal static string BuildRequestUri(string priceArea, DateTime startUtc, DateTime endUtc)
    {
        var start = startUtc.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
        var end = endUtc.ToString("yyyy-MM-ddTHH:mm", CultureInfo.InvariantCulture);
        var filter = Uri.EscapeDataString($"{{\"PriceArea\":[\"{priceArea}\"]}}");

        return "dataset/Elspotprices" +
               $"?start={start}&end={end}" +
               "&sort=HourUTC%20ASC" +
               $"&filter={filter}";
    }
}
