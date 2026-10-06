using OfferHub.Application.Containers;
using OfferHub.Domain.Containers;

namespace OfferHub.Infrastructure.InMemory.Containers;

/// <summary>Keeps the container sizes in memory.</summary>
public sealed class InMemoryContainerTypeRepository(IReadOnlyList<ContainerType> containerTypes) : IContainerTypeRepository
{
    public Task<IReadOnlyList<ContainerType>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(containerTypes);
}
