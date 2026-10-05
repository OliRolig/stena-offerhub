using OfferHub.Application.Pricing;
using OfferHub.Domain.Pricing;

namespace OfferHub.Infrastructure.InMemory.Pricing;

/// <summary>
/// Keeps price lists in memory. Data is lost when the application stops.
/// </summary>
public sealed class InMemoryPriceListRepository : IPriceListRepository
{
    private readonly Lock _lock = new();
    private readonly Dictionary<int, PriceList> _priceLists = [];

    public InMemoryPriceListRepository(IEnumerable<PriceList> initialPriceLists)
    {
        ArgumentNullException.ThrowIfNull(initialPriceLists);

        foreach (var priceList in initialPriceLists)
        {
            _priceLists.Add(priceList.Number, priceList);
        }
    }

    public Task<PriceList?> GetAsync(int number, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult(_priceLists.GetValueOrDefault(number));
        }
    }

    public Task<IReadOnlyList<PriceList>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<PriceList> result = [.. _priceLists.Values.OrderBy(p => p.Number)];
            return Task.FromResult(result);
        }
    }

    public Task<PriceListVersion?> GetVersionAsync(Guid versionId, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            var version = _priceLists.Values
                .Select(p => p.GetVersion(versionId))
                .FirstOrDefault(v => v is not null);
            return Task.FromResult(version);
        }
    }

    public Task SaveAsync(PriceList priceList, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(priceList);

        lock (_lock)
        {
            _priceLists[priceList.Number] = priceList;
        }

        return Task.CompletedTask;
    }
}
