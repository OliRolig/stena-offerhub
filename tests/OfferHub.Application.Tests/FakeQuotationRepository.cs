using OfferHub.Application.Quotations;
using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Tests;

internal sealed class FakeQuotationRepository : IQuotationRepository
{
    private readonly Dictionary<Guid, Quotation> _quotations = [];

    public int SaveCount { get; private set; }

    public Task<Quotation?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_quotations.GetValueOrDefault(id));

    public Task<IReadOnlyList<Quotation>> GetAllAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<Quotation>>([.. _quotations.Values]);

    public Task SaveAsync(Quotation quotation, CancellationToken cancellationToken = default)
    {
        _quotations[quotation.Id] = quotation;
        SaveCount++;
        return Task.CompletedTask;
    }
}

internal sealed class FakePdfRenderer : IQuotationPdfRenderer
{
    public byte[] Render(Quotation quotation) => [.. "%PDF"u8];
}

internal sealed class FakePdfStore : IQuotationPdfStore
{
    public Exception? FailWith { get; set; }

    public Dictionary<Guid, byte[]> Pdfs { get; } = [];

    public Task<string?> SaveAsync(Quotation quotation, byte[] pdf, CancellationToken cancellationToken = default)
    {
        if (FailWith is not null)
        {
            throw FailWith;
        }

        Pdfs[quotation.Id] = pdf;
        return Task.FromResult<string?>($"Tilbud {quotation.Number}.pdf");
    }
}

internal sealed class FixedTimeProvider(DateTimeOffset now) : TimeProvider
{
    public override DateTimeOffset GetUtcNow() => now;
}
