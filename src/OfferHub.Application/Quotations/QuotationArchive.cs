using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Quotations;

/// <summary>
/// Saves quotation drafts with the PDF for the customer, and finds saved quotations, e.g. to send them again or follow
/// up on them later.
/// </summary>
public sealed class QuotationArchive(
    IQuotationRepository quotations,
    IQuotationPdfRenderer pdfRenderer,
    IQuotationPdfStore pdfStore,
    TimeProvider timeProvider)
{
    /// <summary>
    /// Saves the draft as a quotation, then its PDF. The first save gives it the next quotation number; saving the
    /// same draft again replaces that quotation and its PDF.
    /// </summary>
    /// <remarks>
    /// The quotation is saved even if the PDF cannot be written (e.g. the old PDF is open in a viewer);
    /// <see cref="QuotationSaveResult.IsPdfSaved"/> then is false, and saving again retries.
    /// </remarks>
    /// <exception cref="InvalidOperationException">The draft has no customer name or no priced fraction.</exception>
    public async Task<QuotationSaveResult> SaveAsync(QuotationDraft draft, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(draft);

        if (!draft.CanBeSaved)
        {
            throw new InvalidOperationException("A quotation needs a customer name and at least one fraction.");
        }

        var id = draft.QuotationId ?? Guid.NewGuid();
        var number = draft.QuotationNumber ?? await NextNumberAsync(cancellationToken);
        var quotation = draft.ToQuotation(id, number, timeProvider.GetUtcNow());
        await quotations.SaveAsync(quotation, cancellationToken);
        draft.MarkSaved(quotation);

        try
        {
            var location = await pdfStore.SaveAsync(quotation, pdfRenderer.Render(quotation), cancellationToken);
            return new QuotationSaveResult(quotation, IsPdfSaved: true, location);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return new QuotationSaveResult(quotation, IsPdfSaved: false, PdfLocation: null);
        }
    }

    public Task<Quotation?> GetAsync(Guid id, CancellationToken cancellationToken = default) =>
        quotations.GetAsync(id, cancellationToken);

    /// <summary>All saved quotations, newest number first.</summary>
    public async Task<IReadOnlyList<Quotation>> GetAllAsync(CancellationToken cancellationToken = default) =>
        [.. (await quotations.GetAllAsync(cancellationToken)).OrderByDescending(q => q.Number)];

    /// <summary>The customer PDF of a saved quotation, e.g. to download it again.</summary>
    public byte[] RenderPdf(Quotation quotation)
    {
        ArgumentNullException.ThrowIfNull(quotation);

        return pdfRenderer.Render(quotation);
    }

    private async Task<int> NextNumberAsync(CancellationToken cancellationToken)
    {
        var saved = await quotations.GetAllAsync(cancellationToken);
        return saved.Count == 0 ? 1 : saved.Max(q => q.Number) + 1;
    }
}
