using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Quotations;

/// <summary>
/// Port for producing the quotation the customer receives, as a PDF. It shows prices to the customer only; never
/// cost prices or BV.
/// </summary>
public interface IQuotationPdfRenderer
{
    byte[] Render(Quotation quotation);
}
