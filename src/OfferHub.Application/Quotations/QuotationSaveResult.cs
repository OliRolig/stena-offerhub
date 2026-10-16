using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Quotations;

/// <summary>The outcome of saving a quotation.</summary>
/// <param name="Quotation">The saved quotation.</param>
/// <param name="IsPdfSaved">False when the quotation was saved but its PDF could not be written.</param>
/// <param name="PdfLocation">Where the PDF was saved, or null when it is not kept as a file or was not saved.</param>
public sealed record QuotationSaveResult(Quotation Quotation, bool IsPdfSaved, string? PdfLocation);
