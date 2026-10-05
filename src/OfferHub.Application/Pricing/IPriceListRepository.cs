using OfferHub.Domain.Pricing;

namespace OfferHub.Application.Pricing;

/// <summary>
/// Port for storing price lists. Implemented by each data source in its own Infrastructure project.
/// </summary>
public interface IPriceListRepository
{
    Task<PriceList?> GetAsync(int number, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<PriceList>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Finds a version by id, e.g. to show the prices a stored quotation was calculated on.</summary>
    Task<PriceListVersion?> GetVersionAsync(Guid versionId, CancellationToken cancellationToken = default);

    /// <summary>Adds the price list or saves its new versions.</summary>
    Task SaveAsync(PriceList priceList, CancellationToken cancellationToken = default);
}
