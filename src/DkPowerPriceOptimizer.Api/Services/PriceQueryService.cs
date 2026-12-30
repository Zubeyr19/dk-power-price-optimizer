using DkPowerPriceOptimizer.Api.Models;

namespace DkPowerPriceOptimizer.Api.Services;

/// <summary>
/// Coordinates fetching raw prices and running the analysis, and owns the
/// notion of "today" in Danish local time.
/// </summary>
public interface IPriceQueryService
{
    Task<IReadOnlyList<HourlyPrice>> GetTodayAsync(string priceArea, CancellationToken cancellationToken = default);

    Task<CheapestHoursResult> GetCheapestAsync(string priceArea, int hours, CancellationToken cancellationToken = default);
}

public sealed class PriceQueryService : IPriceQueryService
{
    private readonly IPriceSource _priceSource;
    private readonly IPriceCalculator _calculator;
    private readonly TimeProvider _timeProvider;

    public PriceQueryService(
        IPriceSource priceSource,
        IPriceCalculator calculator,
        TimeProvider timeProvider)
    {
        _priceSource = priceSource;
        _calculator = calculator;
        _timeProvider = timeProvider;
    }

    public async Task<IReadOnlyList<HourlyPrice>> GetTodayAsync(
        string priceArea,
        CancellationToken cancellationToken = default)
    {
        var (startUtc, endUtc) = TodayWindowUtc();
        return await _priceSource.GetPricesAsync(priceArea, startUtc, endUtc, cancellationToken);
    }

    public async Task<CheapestHoursResult> GetCheapestAsync(
        string priceArea,
        int hours,
        CancellationToken cancellationToken = default)
    {
        // Look from the start of today through the end of tomorrow so that late
        // in the day there are still upcoming hours to recommend.
        var (startUtc, _) = TodayWindowUtc();
        var endUtc = startUtc.AddDays(2);

        var prices = await _priceSource.GetPricesAsync(priceArea, startUtc, endUtc, cancellationToken);
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        return _calculator.Evaluate(prices, hours, nowUtc);
    }

    private (DateTime StartUtc, DateTime EndUtc) TodayWindowUtc()
    {
        var nowUtc = _timeProvider.GetUtcNow().UtcDateTime;
        var startOfDayDk = DanishTime.FromUtc(nowUtc).Date;

        var startUtc = DanishTime.ToUtc(startOfDayDk);
        var endUtc = DanishTime.ToUtc(startOfDayDk.AddDays(1));
        return (startUtc, endUtc);
    }
}
