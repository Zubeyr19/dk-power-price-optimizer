namespace DkPowerPriceOptimizer.Api.Services;

/// <summary>
/// Validation helpers for Danish price areas.
/// </summary>
public static class PriceArea
{
    public const string Dk1 = "DK1";
    public const string Dk2 = "DK2";

    private static readonly HashSet<string> Valid = new(StringComparer.OrdinalIgnoreCase)
    {
        Dk1,
        Dk2
    };

    /// <summary>
    /// Returns the canonical upper-case area code, or null when the input is not
    /// one of the supported Danish price areas.
    /// </summary>
    public static string? Normalize(string? area)
    {
        if (string.IsNullOrWhiteSpace(area))
        {
            return null;
        }

        var trimmed = area.Trim();
        return Valid.Contains(trimmed) ? trimmed.ToUpperInvariant() : null;
    }
}
