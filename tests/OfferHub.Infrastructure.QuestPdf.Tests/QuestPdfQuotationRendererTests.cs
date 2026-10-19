using System.Text;
using OfferHub.Domain.Pricing;
using OfferHub.Domain.Quotations;

namespace OfferHub.Infrastructure.QuestPdf.Tests;

public class QuestPdfQuotationRendererTests
{
    private static QuotedFraction Fraction(int index) => new()
    {
        ItemNumber = $"1132{index:00}",
        Description = $"Fraktion {index} – pap og papir",
        WasteStream = new WasteStream(index % 3 + 1, $"Affaldsstrøm {index % 3 + 1}"),
        AnnualVolumeKg = 20_000m + index,
        CustomerPricePerKg = index % 2 == 0 ? 0.25m : -0.4m,
        CostPricePerKg = 0.3m,
        Container = new QuotedContainer("844800", "28 m³ maxicontainer", 1m, -620m, -600m),
        Transport = new QuotedTransport("834110", "Ophaler FV byt/tøm - 10 Km", 12m, -1_000m, -900m, -1_000m, 9m),
    };

    private static Quotation CreateQuotation(int fractionCount, string comments = "") => new()
    {
        Id = Guid.NewGuid(),
        Number = 7,
        SavedAt = DateTimeOffset.UnixEpoch,
        QuotationDate = new DateOnly(2026, 10, 16),
        Customer = new QuotationCustomer("Kunde ApS", "12345678", "Torvet 1, 8500 Grenaa", 8500),
        PreparedBy = "Sælger",
        Comments = comments,
        Segment = CustomerSegment.C,
        Basis = CalculationBasis.TerminalPrice,
        Fractions = [.. Enumerable.Range(1, fractionCount).Select(Fraction)],
        Result = new BvResult(0m, 0m, 0m, 0m, 0m),
    };

    [Fact]
    public void Render_Quotation_ReturnsPdf()
    {
        var pdf = new QuestPdfQuotationRenderer().Render(CreateQuotation(2, "Opstart 1. november."));

        Assert.Equal("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }

    [Fact]
    public void Render_ManyFractionsAndLongComments_SpansSeveralPages()
    {
        var comments = string.Join('\n', Enumerable.Repeat("Mængderne er kundens eget skøn og reguleres efter første kvartal.", 40));

        var pdf = new QuestPdfQuotationRenderer().Render(CreateQuotation(40, comments));

        Assert.True(CountPages(pdf) > 1);
    }

    [Fact]
    public void Render_FractionsWithoutContainerOrTransport_ReturnsPdf()
    {
        var quotation = CreateQuotation(1) with { Fractions = [Fraction(1) with { Container = null, Transport = null }] };

        var pdf = new QuestPdfQuotationRenderer().Render(quotation);

        Assert.Equal(1, CountPages(pdf));
    }

    [Theory]
    [InlineData(QuotationLayout.PerFraction)]
    [InlineData(QuotationLayout.ByWasteStream)]
    [InlineData(QuotationLayout.Sections)]
    public void Render_AnyLayout_ReturnsPdf(QuotationLayout layout)
    {
        var quotation = CreateQuotation(30) with { Layout = layout };

        var pdf = new QuestPdfQuotationRenderer().Render(quotation);

        Assert.Equal("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }

    [Fact]
    public void Render_ThirtyFractionsByWasteStream_IsShorterThanPerFraction()
    {
        var quotation = CreateQuotation(30);
        var renderer = new QuestPdfQuotationRenderer();

        var grouped = CountPages(renderer.Render(quotation with { Layout = QuotationLayout.ByWasteStream }));
        var perFraction = CountPages(renderer.Render(quotation with { Layout = QuotationLayout.PerFraction }));

        Assert.True(grouped < perFraction, $"{grouped} pages by waste stream, {perFraction} per fraction");
    }

    private static int CountPages(byte[] pdf) =>
        Encoding.Latin1.GetString(pdf).Split("/Type /Page").Length - 1
        - (Encoding.Latin1.GetString(pdf).Split("/Type /Pages").Length - 1);
}
