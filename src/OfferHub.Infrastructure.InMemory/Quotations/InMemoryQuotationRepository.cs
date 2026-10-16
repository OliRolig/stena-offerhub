using OfferHub.Application.Quotations;
using OfferHub.Domain.Quotations;

namespace OfferHub.Infrastructure.InMemory.Quotations;

/// <summary>
/// Keeps saved quotations in memory. Data is lost when the application stops.
/// </summary>
public sealed class InMemoryQuotationRepository : IQuotationRepository
{
    private readonly Lock _lock = new();
    private readonly Dictionary<Guid, Quotation> _quotations = [];

    public Task<Quotation?> GetAsync(Guid id, CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            return Task.FromResult(_quotations.GetValueOrDefault(id));
        }
    }

    public Task<IReadOnlyList<Quotation>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        lock (_lock)
        {
            IReadOnlyList<Quotation> result = [.. _quotations.Values.OrderBy(q => q.Number)];
            return Task.FromResult(result);
        }
    }

    public Task SaveAsync(Quotation quotation, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(quotation);

        lock (_lock)
        {
            _quotations[quotation.Id] = quotation;
        }

        return Task.CompletedTask;
    }
}
