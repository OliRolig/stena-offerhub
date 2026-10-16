using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Quotations;

/// <summary>
/// Port for storing saved quotations. Implemented by each data source in its own Infrastructure project.
/// </summary>
public interface IQuotationRepository
{
    Task<Quotation?> GetAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyList<Quotation>> GetAllAsync(CancellationToken cancellationToken = default);

    /// <summary>Adds the quotation, or replaces the saved quotation with the same id.</summary>
    Task SaveAsync(Quotation quotation, CancellationToken cancellationToken = default);
}
