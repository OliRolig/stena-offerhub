using OfferHub.Domain.Sites;

namespace OfferHub.Application.Sites;

/// <summary>
/// Port for the external receivers fractions can be driven to. Implemented by each data source in its own
/// Infrastructure project.
/// </summary>
public interface IExternalReceiverRepository
{
    Task<IReadOnlyList<ExternalReceiver>> GetAllAsync(CancellationToken cancellationToken = default);
}
