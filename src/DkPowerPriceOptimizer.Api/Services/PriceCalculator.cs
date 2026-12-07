using DkPowerPriceOptimizer.Api.Models;

namespace DkPowerPriceOptimizer.Api.Services;

/// <summary>
/// Pure price-analysis logic: picking the cheapest upcoming hours and turning
/// that into a "run now vs. wait" recommendation. Stateless and side-effect free
/// so it can be exercised directly from unit tests.
/// </summary>
public interface IPriceCalculator
{
    /// <summary>
    /// Evaluate the cheapest upcoming hours relative to <paramref name="nowUtc"/>.
    /// </summary>
    /// <param name="prices">Hourly prices for a single area, any order.</param>
    /// <param name="hours">How many of the cheapest upcoming hours to return (min 1).</param>
    /// <param name="nowUtc">The reference "now" instant, in UTC.</param>
    CheapestHoursResult Evaluate(IReadOnlyList<HourlyPrice> prices, int hours, DateTime nowUtc);
}

public sealed class PriceCalculator : IPriceCalculator
{
    public CheapestHoursResult Evaluate(IReadOnlyList<HourlyPrice> prices, int hours, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(prices);
        var take = Math.Max(1, hours);
        var now = DateTime.SpecifyKind(nowUtc, DateTimeKind.Utc);

        var area = prices.Count > 0 ? prices[0].PriceArea : string.Empty;

        // "Upcoming" = any hour whose window has not fully elapsed yet, i.e. the
        // current hour and everything after it.
        var upcoming = prices
            .Where(p => p.HourUtc.AddHours(1) > now)
            .OrderBy(p => p.HourUtc)
            .ToList();

        if (upcoming.Count == 0)
        {
            return new CheapestHoursResult
            {
                PriceArea = area,
                CheapestHours = Array.Empty<HourlyPrice>(),
                CurrentHour = null,
                BestHour = null,
                Recommendation = RunRecommendation.Wait,
                Explanation = "No upcoming price data is available for this area.",
                PotentialSavingDkkPerKwh = 0m
            };
        }

        // The current hour is the one whose window contains "now"; if "now" is
        // before the first data point, treat the first upcoming hour as current.
        var currentHour = upcoming.FirstOrDefault(p => p.HourUtc <= now && now < p.HourUtc.AddHours(1))
                          ?? upcoming[0];

        var cheapest = upcoming
            .OrderBy(p => p.PriceDkkPerKwh)
            .ThenBy(p => p.HourUtc)
            .Take(take)
            .ToList();

        var bestHour = cheapest[0];

        var saving = currentHour.PriceDkkPerKwh - bestHour.PriceDkkPerKwh;
        if (saving < 0m)
        {
            saving = 0m;
        }

        RunRecommendation recommendation;
        string explanation;

        if (bestHour.HourUtc == currentHour.HourUtc || saving <= 0m)
        {
            recommendation = RunRecommendation.RunNow;
            explanation =
                $"The current hour ({currentHour.HourDk:HH:mm}) at {currentHour.PriceDkkPerKwh:0.000} DKK/kWh " +
                "is already the cheapest upcoming option. Run now.";
        }
        else
        {
            recommendation = RunRecommendation.Wait;
            explanation =
                $"Waiting for {bestHour.HourDk:HH:mm} at {bestHour.PriceDkkPerKwh:0.000} DKK/kWh saves " +
                $"{saving:0.000} DKK/kWh versus the current hour ({currentHour.PriceDkkPerKwh:0.000} DKK/kWh).";
        }

        return new CheapestHoursResult
        {
            PriceArea = area,
            CheapestHours = cheapest,
            CurrentHour = currentHour,
            BestHour = bestHour,
            Recommendation = recommendation,
            Explanation = explanation,
            PotentialSavingDkkPerKwh = Math.Round(saving, 4, MidpointRounding.AwayFromZero)
        };
    }
}
