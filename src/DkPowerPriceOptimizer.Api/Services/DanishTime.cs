namespace DkPowerPriceOptimizer.Api.Services;

/// <summary>Conversions between UTC and Danish local time.</summary>
public static class DanishTime
{
    private static readonly TimeZoneInfo Zone = ResolveTimeZone();

    public static DateTime FromUtc(DateTime utc)
        => TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), Zone);

    public static DateTime ToUtc(DateTime danishTime)
        => TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(danishTime, DateTimeKind.Unspecified), Zone);

    private static TimeZoneInfo ResolveTimeZone()
    {
        // The IANA name works on Linux and modern Windows, the other on older Windows.
        return TimeZoneInfo.TryFindSystemTimeZoneById("Europe/Copenhagen", out var zone)
            ? zone
            : TimeZoneInfo.FindSystemTimeZoneById("Central European Standard Time");
    }
}
