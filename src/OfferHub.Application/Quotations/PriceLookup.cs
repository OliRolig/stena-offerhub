using OfferHub.Application.Pricing;
using OfferHub.Domain.Pricing;

namespace OfferHub.Application.Quotations;

/// <summary>
/// Sales Representative use case: find the applicable prices for a fraction, so they do not have to be
/// looked up manually in several price list files.
/// </summary>
/// <remarks>
/// The customer's price lists are searched in <see cref="PriceListRules.InPriorityOrder"/>: the first list (lowest
/// number) with a price for the fraction applies, and the default list catches fractions on none of them.
/// </remarks>
public sealed class PriceLookup(IPriceListRepository priceLists)
{
    /// <summary>All price lists that can be assigned to a customer, by number.</summary>
    public async Task<IReadOnlyList<PriceListOption>> GetPriceListOptionsAsync(CancellationToken cancellationToken = default)
    {
        var all = await priceLists.GetAllAsync(cancellationToken);
        return [.. all
            .OrderBy(p => p.Number)
            .Select(p => new PriceListOption(p.Number, p.Name, p.Versions.Count > 0 ? p.Versions[^1].Prices.Count : 0))];
    }

    /// <summary>
    /// The fractions on the customer's price lists (and the default list) on the given date, ordered by waste stream
    /// and then description.
    /// </summary>
    public async Task<IReadOnlyList<FractionOption>> GetAvailableFractionsAsync(
        IReadOnlyCollection<int> assignedPriceListNumbers,
        DateOnly quotationDate,
        CancellationToken cancellationToken = default)
    {
        var versions = await GetVersionsInPriorityOrderAsync(assignedPriceListNumbers, quotationDate, cancellationToken);
        return [.. versions
            .SelectMany(v => v.Prices)
            .DistinctBy(p => p.ItemNumber, StringComparer.OrdinalIgnoreCase)
            .OrderBy(p => p.WasteStream?.Number ?? int.MaxValue)
            .ThenBy(p => p.Description, StringComparer.CurrentCulture)
            .Select(p => new FractionOption(p.ItemNumber, p.Description, p.WasteStream))];
    }

    /// <summary>
    /// Returns the prices from the first of the customer's price lists that has the fraction on the quotation date,
    /// or null if none of them (nor the default list) has it.
    /// </summary>
    public async Task<PriceLookupResult?> FindPriceAsync(PriceLookupRequest request, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        var versions = await GetVersionsInPriorityOrderAsync(request.AssignedPriceListNumbers, request.QuotationDate, cancellationToken);
        foreach (var version in versions)
        {
            if (version.FindPrice(request.ItemNumber) is { } price)
            {
                return new PriceLookupResult(
                    version.PriceListNumber,
                    version.Id,
                    version.ValidFrom,
                    price.ItemNumber,
                    price.Description,
                    price.GetCustomerPricePerKg(request.Segment),
                    price.GetCostPricePerKg(request.Basis),
                    price.WasteStream);
            }
        }

        return null;
    }

    private async Task<List<PriceListVersion>> GetVersionsInPriorityOrderAsync(
        IReadOnlyCollection<int> assignedPriceListNumbers, DateOnly date, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(assignedPriceListNumbers);

        var versions = new List<PriceListVersion>();
        foreach (var number in PriceListRules.InPriorityOrder(assignedPriceListNumbers))
        {
            if ((await priceLists.GetAsync(number, cancellationToken))?.GetVersionValidOn(date) is { } version)
            {
                versions.Add(version);
            }
        }

        return versions;
    }
}
