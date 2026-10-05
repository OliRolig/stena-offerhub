using OfferHub.Application.Pricing;
using OfferHub.Domain.Pricing;

namespace OfferHub.Application.Tests;

internal sealed class FakePriceListRepository(params PriceList[] priceLists) : IPriceListRepository
{
    private readonly Dictionary<int, PriceList> _priceLists = priceLists.ToDictionary(p => p.Number);

    public int SaveCount { get; private set; }

    public Task<PriceList?> GetAsync(int number, CancellationToken cancellationToken = default) =>
        Task.FromResult(_priceLists.GetValueOrDefault(number));

    public Task<IReadOnlyList<PriceList>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<PriceList>>([.. _priceLists.Values]);

    public Task<PriceListVersion?> GetVersionAsync(Guid versionId, CancellationToken cancellationToken = default) =>
        Task.FromResult(_priceLists.Values.Select(p => p.GetVersion(versionId)).FirstOrDefault(v => v is not null));

    public Task SaveAsync(PriceList priceList, CancellationToken cancellationToken = default)
    {
        _priceLists[priceList.Number] = priceList;
        SaveCount++;
        return Task.CompletedTask;
    }
}
