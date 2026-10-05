using OfferHub.Application.Pricing;
using OfferHub.Domain.Pricing;

namespace OfferHub.Application.Quotations;

/// <summary>
/// Sales Representative use case: find the applicable prices for a fraction, so they do not have to be
/// looked up manually in several price list files.
/// </summary>
public sealed class PriceLookup(IPriceListRepository priceLists)
{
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
