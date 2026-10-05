namespace OfferHub.Domain.Pricing;

/// <summary>
/// A numbered price list maintained by the Pricing Administrator, with its full version history.
/// </summary>
public sealed class PriceList
{
    private readonly List<PriceListVersion> _versions = [];

    public PriceList(int number, string name)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(number);
        ArgumentException.ThrowIfNullOrWhiteSpace(name);

        Number = number;
        Name = name;
    }

    public int Number { get; }

    public string Name { get; }

    /// <summary>All versions, oldest first. Earlier versions are kept for traceability.</summary>
    public IReadOnlyList<PriceListVersion> Versions => _versions.AsReadOnly();

    /// <summary>
    /// Publishes new prices as a new version. Versions cannot be back-dated, so history is never rewritten.
    /// </summary>
    public PriceListVersion PublishVersion(DateOnly validFrom, IEnumerable<FractionPrice> prices)
    {
        if (_versions.Count > 0 && validFrom <= _versions[^1].ValidFrom)
        {
            throw new InvalidOperationException(
                $"A new version of price list {Number} must be valid from a date after {_versions[^1].ValidFrom:yyyy-MM-dd}.");
        }

        var version = new PriceListVersion(Guid.NewGuid(), Number, validFrom, prices);
        _versions.Add(version);
        return version;
    }

    /// <summary>Returns the version that applies on the given date, or null if the list has no prices yet then.</summary>
    public PriceListVersion? GetVersionValidOn(DateOnly date) =>
        _versions.LastOrDefault(v => v.ValidFrom <= date);

    public PriceListVersion? GetVersion(Guid versionId) =>
        _versions.Find(v => v.Id == versionId);
}
