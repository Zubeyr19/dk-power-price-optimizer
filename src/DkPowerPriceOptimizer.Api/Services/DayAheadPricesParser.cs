using System.Text.Json;
using DkPowerPriceOptimizer.Api.Models;

namespace DkPowerPriceOptimizer.Api.Services;

/// <summary>
/// Converts raw Energi Data Service payloads into normalised <see cref="HourlyPrice"/> values.
/// Kept free of any I/O so the parsing rules can be unit tested in isolation.
/// </summary>
public static class DayAheadPricesParser
{
    private const decimal MwhToKwh = 1000m;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    /// <summary>Parse a raw JSON document returned by the dataset endpoint.</summary>
    public static IReadOnlyList<HourlyPrice> Parse(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return Array.Empty<HourlyPrice>();
        }

        var response = JsonSerializer.Deserialize<DayAheadPricesResponse>(json, JsonOptions);
        return Parse(response);
    }

    /// <summary>
    /// Normalise an already-deserialised response. The 15-minute prices are
    /// averaged into one price per hour and area, which is what a load running
    /// evenly through that hour pays.
    /// </summary>
    public static IReadOnlyList<HourlyPrice> Parse(DayAheadPricesResponse? response)
    {
        if (response?.Records is not { Count: > 0 })
        {
            return Array.Empty<HourlyPrice>();
        }

        // Group on UTC, not Danish time: the local hour 02:00 occurs twice when
        // daylight saving time ends and the two must not be merged.
        return response.Records
            .Where(r => r.DayAheadPriceDkk is not null)
            .GroupBy(r => (r.PriceArea, HourUtc: StartOfHour(r.TimeUtc)))
            .Select(quarters =>
            {
                var dkkPerMwh = quarters.Average(r => r.DayAheadPriceDkk!.Value);
                return new HourlyPrice
                {
                    HourUtc = DateTime.SpecifyKind(quarters.Key.HourUtc, DateTimeKind.Utc),
                    HourDk = StartOfHour(quarters.First().TimeDk),
                    PriceArea = quarters.Key.PriceArea,
                    PriceDkkPerMwh = Math.Round(dkkPerMwh, 4, MidpointRounding.AwayFromZero),
                    PriceDkkPerKwh = Math.Round(dkkPerMwh / MwhToKwh, 4, MidpointRounding.AwayFromZero)
                };
            })
            .OrderBy(p => p.HourUtc)
            .ThenBy(p => p.PriceArea, StringComparer.Ordinal)
            .ToList();
    }

    private static DateTime StartOfHour(DateTime time) => time.Date.AddHours(time.Hour);
}
