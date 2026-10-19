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

    /// <summary>A unit price with two or three decimals, e.g. "0,875": kilo prices on the price lists have three.</summary>
    public static string Price(decimal value) => value.ToString("#,##0.00#", _danish);

    public static string Number(decimal value, int decimals = 0) =>
        value.ToString($"N{decimals}", _danish);
}
