using OfferHub.Application.Transport;
using OfferHub.Domain.Transport;

namespace OfferHub.Infrastructure.InMemory.Transport;

public sealed class InMemoryTransportTariffRepository(TransportTariff tariff) : ITransportTariffRepository
{
    public Task<TransportTariff> GetAsync(CancellationToken cancellationToken = default) => Task.FromResult(tariff);
}
