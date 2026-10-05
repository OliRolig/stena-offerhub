namespace OfferHub.Domain.Pricing;

/// <summary>
/// Rules for which price list applies to a customer, as described by Stena.
/// </summary>
public static class PriceListRules
{
    /// <summary>Safety price list for customers without a price agreement, so they never get a zero price.</summary>
    public const int DefaultPriceListNumber = 15000;

    /// <summary>Price list for very small customers, with a high margin to cover administrative costs.</summary>
    public const int SmallCustomerPriceListNumber = 15;

    /// <summary>
    /// A customer can have several price lists; the one with the lowest number applies.
    /// Customers without a price list get <see cref="DefaultPriceListNumber"/>.
    /// </summary>
    public static int SelectApplicablePriceList(IEnumerable<int> assignedPriceListNumbers)
    {
        ArgumentNullException.ThrowIfNull(assignedPriceListNumbers);

        return assignedPriceListNumbers.DefaultIfEmpty(DefaultPriceListNumber).Min();
    }
}
