using OfferHub.Application.Sites;
using OfferHub.Domain.Sites;

namespace OfferHub.Infrastructure.InMemory.Sites;

public sealed class InMemoryBranchRepository(IReadOnlyList<Branch> branches) : IBranchRepository
{
    public Task<IReadOnlyList<Branch>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(branches);
}
