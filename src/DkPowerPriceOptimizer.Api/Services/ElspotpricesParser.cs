using System.Text.Json;
using DkPowerPriceOptimizer.Api.Models;

namespace DkPowerPriceOptimizer.Api.Services;

/// <summary>
/// Converts raw Energi Data Service payloads into normalised <see cref="HourlyPrice"/> values.
/// Kept free of any I/O so the parsing rules can be unit tested in isolation.
/// </summary>
public static class ElspotpricesParser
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

        var response = JsonSerializer.Deserialize<ElspotpricesResponse>(json, JsonOptions);
        return Parse(response);
    }

    /// <summary>Normalise an already-deserialised response.</summary>
    public static IReadOnlyList<HourlyPrice> Parse(ElspotpricesResponse? response)
    {
        if (response?.Records is not { Count: > 0 })
        {
            return Array.Empty<HourlyPrice>();
        }

        var prices = new List<HourlyPrice>(response.Records.Count);
        foreach (var record in response.Records)
        {
            // The upstream feed occasionally omits the DKK price for the most
            // recent hours; such records are not usable and are skipped.
            if (record.SpotPriceDkk is not { } dkkPerMwh)
            {
                continue;
            }

            prices.Add(new HourlyPrice
            {
                HourUtc = DateTime.SpecifyKind(record.HourUtc, DateTimeKind.Utc),
                HourDk = record.HourDk,
                PriceArea = record.PriceArea,
                PriceDkkPerMwh = dkkPerMwh,
                PriceDkkPerKwh = Math.Round(dkkPerMwh / MwhToKwh, 4, MidpointRounding.AwayFromZero)
            });
        }

        // Upstream returns newest-first; present oldest-first for a natural timeline.
        prices.Sort((a, b) => a.HourUtc.CompareTo(b.HourUtc));
        return prices;
    }
}
