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

    /// <summary>
    /// The order in which a customer's price lists are searched for a fraction's price: the assigned lists, lowest
    /// number first, then <see cref="DefaultPriceListNumber"/>. The first list with a price for the fraction applies,
    /// so a fraction missing from the customer's lists still gets the safety price.
    /// </summary>
    /// <remarks>
    /// The user group (21.10.2026) wants to assign several price lists to a customer (fractions, transport, ...) and
    /// have prices filled in from them; a single fraction is only on some of them.
    /// </remarks>
    public static IReadOnlyList<int> InPriorityOrder(IEnumerable<int> assignedPriceListNumbers)
    {
        ArgumentNullException.ThrowIfNull(assignedPriceListNumbers);

        return [.. assignedPriceListNumbers.Distinct().Order().Append(DefaultPriceListNumber).Distinct()];
    }
}
