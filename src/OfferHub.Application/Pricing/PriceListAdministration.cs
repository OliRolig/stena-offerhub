using OfferHub.Domain.Pricing;

namespace OfferHub.Application.Pricing;

/// <summary>
/// Pricing Administrator use cases: maintaining price lists and publishing new price versions.
/// </summary>
public sealed class PriceListAdministration(IPriceListRepository priceLists)
{
    public Task<IReadOnlyList<PriceList>> GetPriceListsAsync(CancellationToken cancellationToken = default) =>
        priceLists.GetAllAsync(cancellationToken);

    public async Task<PriceList> CreatePriceListAsync(int number, string name, CancellationToken cancellationToken = default)
    {
        if (await priceLists.GetAsync(number, cancellationToken) is not null)
        {
            throw new InvalidOperationException($"Price list {number} already exists.");
        }

        var priceList = new PriceList(number, name);
        await priceLists.SaveAsync(priceList, cancellationToken);
        return priceList;
    }

    public async Task<PriceListVersion> PublishVersionAsync(
        int priceListNumber,
        DateOnly validFrom,
        IEnumerable<FractionPrice> prices,
        CancellationToken cancellationToken = default)
    {
        var priceList = await priceLists.GetAsync(priceListNumber, cancellationToken)
            ?? throw new InvalidOperationException($"Price list {priceListNumber} does not exist.");

        var version = priceList.PublishVersion(validFrom, prices);
        await priceLists.SaveAsync(priceList, cancellationToken);
        return version;
    }
}
