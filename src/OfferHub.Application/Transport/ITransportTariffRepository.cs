using OfferHub.Domain.Transport;

namespace OfferHub.Application.Transport;

/// <summary>
/// Port for Stena's transport services and zones. Implemented by each data source in its own Infrastructure project.
/// </summary>
public interface ITransportTariffRepository
{
    Task<TransportTariff> GetAsync(CancellationToken cancellationToken = default);
}
