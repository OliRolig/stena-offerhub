using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Quotations;

/// <summary>
/// Port for keeping the customer PDF with the saved quotation, ready to be sent.
/// </summary>
public interface IQuotationPdfStore
{
    /// <summary>
    /// Saves the PDF, replacing the quotation's earlier PDF. Returns where it was saved, to show the user, or null
    /// when it is not kept as a file.
    /// </summary>
    /// <exception cref="IOException">The file could not be written, e.g. because it is open in a PDF viewer.</exception>
    /// <exception cref="UnauthorizedAccessException">The folder cannot be written to.</exception>
    Task<string?> SaveAsync(Quotation quotation, byte[] pdf, CancellationToken cancellationToken = default);
}
