using System.Collections.Concurrent;
using OfferHub.Application.Quotations;
using OfferHub.Domain.Quotations;

namespace OfferHub.Infrastructure.InMemory.Quotations;

/// <summary>
/// Keeps the latest PDF per quotation in memory; it is not saved as a file. The PDF can still be downloaded, since it
/// is rendered from the saved quotation.
/// </summary>
public sealed class InMemoryQuotationPdfStore : IQuotationPdfStore
{
    private readonly ConcurrentDictionary<Guid, byte[]> _pdfs = new();

    public Task<string?> SaveAsync(Quotation quotation, byte[] pdf, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(quotation);
        ArgumentNullException.ThrowIfNull(pdf);

        _pdfs[quotation.Id] = pdf;
        return Task.FromResult<string?>(null);
    }
}
