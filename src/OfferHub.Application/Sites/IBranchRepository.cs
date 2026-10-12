using OfferHub.Domain.Sites;

namespace OfferHub.Application.Sites;

/// <summary>
/// Port for Stena's branches. Implemented by each data source in its own Infrastructure project.
/// </summary>
public interface IBranchRepository
{
    Task<IReadOnlyList<Branch>> GetAllAsync(CancellationToken cancellationToken = default);
}
