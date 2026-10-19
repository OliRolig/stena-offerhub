using System.Text.RegularExpressions;

namespace OfferHub.Domain.Containers;

/// <summary>How far a key figure can be trusted for a fraction.</summary>
public enum DensityReliability
{
    /// <summary>
    /// The fraction varies a lot between customers (e.g. mixed paper and cardboard, karton, plastic): the figure is
    /// only shown as a starting point and is not used until the sales representative chooses to.
    /// </summary>
    Uncertain,

    /// <summary>A guideline figure for a uniform fraction (corrugated cardboard, newspapers, office paper); pre-filled.</summary>
    Guideline,
}

/// <summary>A bulk density (how much a fraction weighs per liter in a container).</summary>
/// <param name="Name">The study's category, e.g. "Pap".</param>
/// <param name="KgPerLiter">Bulk density.</param>
/// <param name="Reliability">How far the figure can be trusted for the fraction it was found for.</param>
public sealed record DensityKeyFigure(string Name, decimal KgPerLiter, DensityReliability Reliability = DensityReliability.Uncertain)
{
    public bool IsGuideline => Reliability == DensityReliability.Guideline;
}

/// <summary>
/// Bulk densities from Stena's study "Undersøgelse af nøgletal for enkelte fraktioner"
/// (household waste from apartment blocks, 2022).
/// </summary>
/// <remarks>
/// <para>
/// Only used for waste streams where the study's categories fit: paper and cardboard (4), plastic (5) and
/// other waste (7, "ØVA"). The study's metal figure is for household metal (cans), not industrial scrap,
/// so metals, hazardous waste, electronics and batteries get no key figure and must be entered by hand.
/// </para>
/// <para>
/// The user group (21.10.2026) found the figures usable for uniform fractions such as corrugated cardboard, newspapers
/// and office paper, but not for mixed materials, whose density differs from customer to customer. Only those
/// fractions get a <see cref="DensityReliability.Guideline"/> figure; baled or shredded variants and all other
/// fractions are <see cref="DensityReliability.Uncertain"/>.
/// </para>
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
            PaperAndCardboardStream when IsUniformPaperOrCardboard(description) =>
                (CorrugatedPattern().IsMatch(description) ? Cardboard : Paper) with { Reliability = DensityReliability.Guideline },
            // Mixed paper and cardboard counts as cardboard: the lighter material decides the volume.
            PaperAndCardboardStream => CardboardPattern().IsMatch(description) ? Cardboard : Paper,
            PlasticStream => Plastic,
            OtherWasteStream when GlassPattern().IsMatch(description) => Glass,
            OtherWasteStream when FoodWastePattern().IsMatch(description) => FoodWaste,
            OtherWasteStream when ResidualWastePattern().IsMatch(description) => ResidualWaste,
            _ => null,
        };
    }

    private static bool IsUniformPaperOrCardboard(string description) =>
        UniformPattern().IsMatch(description) && !PressedOrShreddedPattern().IsMatch(description);

    [GeneratedRegex("bølgepap|avis|kontorpapir", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex UniformPattern();

    // Bales and shredded paper have a very different density from loose material.
    [GeneratedRegex("balle|makul", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex PressedOrShreddedPattern();

    [GeneratedRegex("bølgepap", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CorrugatedPattern();

    [GeneratedRegex("pap(?!ir)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex CardboardPattern();

    [GeneratedRegex(@"\bglas(?!fiber)", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex GlassPattern();

    [GeneratedRegex("madaffald|organisk|køkkenaffald|madspild", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex FoodWastePattern();

    [GeneratedRegex("restaffald|brændbart|dagrenovation", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant)]
    private static partial Regex ResidualWastePattern();
}
