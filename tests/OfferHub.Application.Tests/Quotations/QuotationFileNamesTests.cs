using OfferHub.Application.Quotations;
using OfferHub.Domain.Pricing;
using OfferHub.Domain.Quotations;

namespace OfferHub.Application.Tests.Quotations;

public class QuotationFileNamesTests
{
    private static Quotation CreateQuotation(int number, string customerName) => new()
    {
        Id = Guid.NewGuid(),
        Number = number,
        SavedAt = DateTimeOffset.UnixEpoch,
        QuotationDate = new DateOnly(2026, 10, 16),
        Customer = new QuotationCustomer(customerName, string.Empty, string.Empty, null),
        Segment = CustomerSegment.C,
        Basis = CalculationBasis.TerminalPrice,
        Result = new BvResult(0m, 0m, 0m, 0m, 0m),
    };

    [Theory]
    [InlineData(12, "Kunde ApS", "Tilbud 0012 - Kunde ApS.pdf")]
    [InlineData(1, "A/S Smed & Søn: Øst?", "Tilbud 0001 - A S Smed & Søn Øst.pdf")]
    [InlineData(3, "  ", "Tilbud 0003.pdf")]
    public void Pdf_CustomerName_MakesSafeFileName(int number, string customerName, string expected)
    {
        Assert.Equal(expected, QuotationFileNames.Pdf(CreateQuotation(number, customerName)));
    }
}
