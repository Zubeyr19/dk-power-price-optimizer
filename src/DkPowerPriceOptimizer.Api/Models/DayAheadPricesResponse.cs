using System.Text.Json.Serialization;

namespace DkPowerPriceOptimizer.Api.Models;

/// <summary>
/// Raw response shape returned by the Energi Data Service "DayAheadPrices" dataset.
/// </summary>
public sealed class DayAheadPricesResponse
{
    [JsonPropertyName("total")]
    public int Total { get; set; }

    [JsonPropertyName("records")]
    public List<DayAheadPriceRecord> Records { get; set; } = new();
}

/// <summary>
/// A single day-ahead price record as delivered by the upstream API. The market
/// has used 15-minute periods since 1 October 2025, so there are normally four
/// records per hour. Prices are expressed in currency per MWh.
/// </summary>
public sealed class DayAheadPriceRecord
{
    [JsonPropertyName("TimeUTC")]
    public DateTime TimeUtc { get; set; }

    [JsonPropertyName("TimeDK")]
    public DateTime TimeDk { get; set; }

    [JsonPropertyName("PriceArea")]
    public string PriceArea { get; set; } = string.Empty;

    [JsonPropertyName("DayAheadPriceDKK")]
    public decimal? DayAheadPriceDkk { get; set; }

    [JsonPropertyName("DayAheadPriceEUR")]
    public decimal? DayAheadPriceEur { get; set; }
}
