using System.Text.RegularExpressions;

namespace OfferHub.Domain.Containers;

/// <summary>A bulk density (how much a fraction weighs per liter in a container).</summary>
public sealed record DensityKeyFigure(string Name, decimal KgPerLiter);

/// <summary>
/// Bulk densities from Stena's study "Undersøgelse af nøgletal for enkelte fraktioner"
/// (household waste from apartment blocks, 2022).
/// </summary>
/// <remarks>
/// Only used for waste streams where the study's categories fit: paper and cardboard (4), plastic (5) and
/// other waste (7, "ØVA"). The study's metal figure is for household metal (cans), not industrial scrap,
/// so metals, hazardous waste, electronics and batteries get no key figure and must be entered by hand.
/// </remarks>
public static partial class DensityKeyFigures
{
    public static DensityKeyFigure ResidualWaste { get; } = new("Restaffald", 0.13m);

    public static DensityKeyFigure FoodWaste { get; } = new("Madaffald", 0.21m);

    public static DensityKeyFigure Glass { get; } = new("Glas", 0.30m);

    public static DensityKeyFigure Paper { get; } = new("Papir", 0.20m);

    public static DensityKeyFigure Cardboard { get; } = new("Pap", 0.03m);

    public static DensityKeyFigure Plastic { get; } = new("Plast", 0.03m);

    private const int PaperAndCardboardStream = 4;
    private const int PlasticStream = 5;
    private const int OtherWasteStream = 7;

    /// <summary>Finds the key figure for a fraction, or null if the study has none that fits.</summary>
    public static DensityKeyFigure? Find(int? wasteStreamNumber, string description)
    {
        ArgumentNullException.ThrowIfNull(description);

        return wasteStreamNumber switch
        {
            // Mixed paper and cardboard counts as cardboard: the lighter material decides the volume.
            PaperAndCardboardStream => CardboardPattern().IsMatch(description) ? Cardboard : Paper,
            PlasticStream => Plastic,
            OtherWasteStream when GlassPattern().IsMatch(description) => Glass,
            OtherWasteStream when FoodWastePattern().IsMatch(description) => FoodWaste,
            OtherWasteStream when ResidualWastePattern().IsMatch(description) => ResidualWaste,
            _ => null,
        };
    }

    [GeneratedRegex("pap(?!ir)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CardboardPattern();

    [GeneratedRegex(@"\bglas(?!fiber)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex GlassPattern();

    [GeneratedRegex("madaffald|organisk|køkkenaffald|madspild", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FoodWastePattern();

    [GeneratedRegex("restaffald|brændbart|dagrenovation", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ResidualWastePattern();
}
