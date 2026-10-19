namespace OfferHub.Domain.Sites;

/// <summary>
/// A receiver outside Stena that fractions can be driven to directly, e.g. a disposal or recycling company, instead
/// of a Stena branch.
/// </summary>
/// <remarks>
/// Certain materials go to certain receivers (Rebecca Skjødt, user group 21.10.2026), so a receiver lists the waste
/// streams and item numbers it takes; it is suggested for those fractions first.
/// </remarks>
/// <param name="Name">Display name, e.g. a company and its site.</param>
/// <param name="Address">Street address.</param>
/// <param name="Location">Position of the site, for the driving distance; null when typed by hand without address search.</param>
/// <param name="WasteStreamNumbers">Waste streams the receiver takes.</param>
/// <param name="ItemNumbers">Single fractions the receiver takes, besides whole waste streams.</param>
public sealed record ExternalReceiver(
    string Name,
    string Address,
    GeoPoint? Location,
    IReadOnlyList<int> WasteStreamNumbers,
    IReadOnlyList<string> ItemNumbers)
{
    /// <summary>True when the receiver takes the fraction, by item number or waste stream.</summary>
    public bool Accepts(string itemNumber, int? wasteStreamNumber) =>
        ItemNumbers.Contains(itemNumber, StringComparer.OrdinalIgnoreCase)
        || (wasteStreamNumber is { } stream && WasteStreamNumbers.Contains(stream));
}
