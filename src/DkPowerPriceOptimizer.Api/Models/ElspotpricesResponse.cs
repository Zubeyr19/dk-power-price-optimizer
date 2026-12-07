using System.Text.Json.Serialization;

namespace DkPowerPriceOptimizer.Api.Models;

/// <summary>
/// Raw response shape returned by the Energi Data Service "Elspotprices" dataset.
/// </summary>
public sealed class ElspotpricesResponse
{
    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("records")]
    public List<ElspotpriceRecord> Records { get; set; } = new();
}

/// <summary>
/// A single hourly spot-price record as delivered by the upstream API.
/// Prices are expressed in currency per MWh.
/// </summary>
public sealed class ElspotpriceRecord
{
    [JsonPropertyName("HourUTC")]
    public DateTime HourUtc { get; set; }

    [JsonPropertyName("HourDK")]
    public DateTime HourDk { get; set; }

    [JsonPropertyName("PriceArea")]
    public string PriceArea { get; set; } = string.Empty;

    [JsonPropertyName("SpotPriceDKK")]
    public decimal? SpotPriceDkk { get; set; }

    [JsonPropertyName("SpotPriceEUR")]
    public decimal? SpotPriceEur { get; set; }
}
