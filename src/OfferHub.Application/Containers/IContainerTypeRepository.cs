using OfferHub.Domain.Containers;

namespace OfferHub.Application.Containers;

/// <summary>
/// Port for the container sizes Stena rents out. Implemented by each data source in its own Infrastructure project.
/// </summary>
public interface IContainerTypeRepository
{
    Task<IReadOnlyList<ContainerType>> GetAllAsync(CancellationToken cancellationToken = default);
}
