namespace OfferHub.Domain.Pricing;

/// <summary>
/// An immutable, dated snapshot of a price list. A price change never edits a version; it publishes a new one,
/// so a quotation can always be traced back to the prices it was calculated on.
/// </summary>
public sealed class PriceListVersion
{
    private readonly Dictionary<string, FractionPrice> _pricesByItemNumber;

    internal PriceListVersion(Guid id, int priceListNumber, DateOnly validFrom, IEnumerable<FractionPrice> prices)
    {
        ArgumentNullException.ThrowIfNull(prices);

        var priceArray = prices.ToArray();
        _pricesByItemNumber = new Dictionary<string, FractionPrice>(StringComparer.OrdinalIgnoreCase);
        foreach (var price in priceArray)
        {
            if (!_pricesByItemNumber.TryAdd(price.ItemNumber, price))
            {
                throw new ArgumentException($"Item number '{price.ItemNumber}' appears more than once.", nameof(prices));
            }
        }

        Id = id;
        PriceListNumber = priceListNumber;
        ValidFrom = validFrom;
        Prices = Array.AsReadOnly(priceArray);
    }

    public Guid Id { get; }

    public int PriceListNumber { get; }

    /// <summary>First date the prices apply; they apply until the next version's <see cref="ValidFrom"/>.</summary>
    public DateOnly ValidFrom { get; }

    public IReadOnlyList<FractionPrice> Prices { get; }

    public FractionPrice? FindPrice(string itemNumber) =>
        _pricesByItemNumber.GetValueOrDefault(itemNumber);
}
