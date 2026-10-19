using OfferHub.Application.Sites;
using OfferHub.Domain.Sites;

namespace OfferHub.Infrastructure.InMemory.Sites;

public sealed class InMemoryExternalReceiverRepository(IReadOnlyList<ExternalReceiver> receivers) : IExternalReceiverRepository
{
    public Task<IReadOnlyList<ExternalReceiver>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(receivers);
}
