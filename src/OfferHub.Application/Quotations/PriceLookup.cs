using OfferHub.Application.Pricing;
using OfferHub.Domain.Pricing;

namespace OfferHub.Application.Quotations;

/// <summary>
/// Sales Representative use case: find the applicable prices for a fraction, so they do not have to be
/// looked up manually in several price list files.
/// </summary>
public sealed class PriceLookup(IPriceListRepository priceLists)
{
    /// <summary>All price lists that can be assigned to a customer.</summary>
    public async Task<IReadOnlyList<PriceListOption>> GetPriceListOptionsAsync(CancellationToken cancellationToken = default)
    {
        var all = await priceLists.GetAllAsync(cancellationToken);
        return [.. all.Select(p => new PriceListOption(p.Number, p.Name))];
    }

    /// <summary>
    /// The fractions on the price list that applies to the customer on the given date,
    /// ordered by waste stream and then description.
    /// </summary>
    public async Task<IReadOnlyList<FractionOption>> GetAvailableFractionsAsync(
        IReadOnlyCollection<int> assignedPriceListNumbers,
        DateOnly quotationDate,
        CancellationToken cancellationToken = default)
    {
        var priceListNumber = PriceListRules.SelectApplicablePriceList(assignedPriceListNumbers);
        var priceList = await priceLists.GetAsync(priceListNumber, cancellationToken);
        var version = priceList?.GetVersionValidOn(quotationDate);
        if (version is null)
        {
            return [];
        }

        return [.. version.Prices
            .OrderBy(p => p.WasteStream?.Number ?? int.MaxValue)
            .ThenBy(p => p.Description, StringComparer.CurrentCulture)
            .Select(p => new FractionOption(p.ItemNumber, p.Description, p.WasteStream))];
    }

    /// <summary>
    /// Returns the prices from the applicable price list version, or null if the price list, a valid version
    /// or the fraction is missing.
    /// </summary>
    public async Task<PriceLookupResult?> FindPriceAsync(PriceLookupRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var priceListNumber = PriceListRules.SelectApplicablePriceList(request.AssignedPriceListNumbers);
        var priceList = await priceLists.GetAsync(priceListNumber, cancellationToken);
        var version = priceList?.GetVersionValidOn(request.QuotationDate);
        var price = version?.FindPrice(request.ItemNumber);
        if (version is null || price is null)
        {
            return null;
        }

        return new PriceLookupResult(
            priceListNumber,
            version.Id,
            version.ValidFrom,
            price.ItemNumber,
            price.Description,
            price.GetCustomerPricePerKg(request.Segment),
            price.GetCostPricePerKg(request.Basis));
    }
}
