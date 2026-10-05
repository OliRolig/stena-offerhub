using System.Globalization;

namespace OfferHub.Web.Components;

/// <summary>
/// Number formatting for the UI. Users are Danish, so amounts use Danish separators.
/// </summary>
public static class DisplayFormat
{
    private static readonly CultureInfo _danish = CultureInfo.GetCultureInfo("da-DK");

    /// <summary>Whole kroner, e.g. "46.400 kr.".</summary>
    public static string Kroner(decimal value) => $"{value.ToString("N0", _danish)} kr.";

    /// <summary>Kroner with two decimals, e.g. "515,56 kr.".</summary>
    public static string KronerWithDecimals(decimal? value) =>
        value is { } v ? $"{v.ToString("N2", _danish)} kr." : "–";

    public static string Number(decimal value, int decimals = 0) =>
        value.ToString($"N{decimals}", _danish);
}
