using OfferHub.Domain.Pricing;
using OfferHub.Domain.Quotations;

namespace OfferHub.Domain.Tests.Quotations;

public class QuotationTests
{
    private static Quotation CreateQuotation(params QuotedFraction[] fractions) => new()
    {
        Id = Guid.NewGuid(),
        Number = 1,
        SavedAt = new DateTimeOffset(2026, 10, 16, 9, 0, 0, TimeSpan.Zero),
        QuotationDate = new DateOnly(2026, 10, 16),
        Customer = new QuotationCustomer("Kunde A/S", "12345678", "Torvet 1, 8500 Grenaa", 8500),
        Segment = CustomerSegment.C,
        Basis = CalculationBasis.TerminalPrice,
        Fractions = fractions,
        Result = new BvResult(0m, 0m, 0m, 0m, 0m),
    };

    private static QuotedFraction Fraction(
        decimal volumeKg, decimal customerPrice, QuotedContainer? container = null, QuotedTransport? transport = null) => new()
        {
            ItemNumber = "F-1",
            Description = "Pap",
            AnnualVolumeKg = volumeKg,
            CustomerPricePerKg = customerPrice,
            CostPricePerKg = 1.5m,
            Container = container,
            Transport = transport,
        };

    [Fact]
    public void ToQuotationLines_FractionsWithContainerOrTransport_IncludesOnlyChosenContainersAndTransports()
    {
        var quotation = CreateQuotation(
            Fraction(20_000m, 1m, new QuotedContainer("844800", "28 m3 maxicontainer", 1m, -620m, -600m)),
            Fraction(70_000m, 1m, transport: new QuotedTransport("834110", "Ophaler", 4m, -1_000m, -900m, -1_000m, 10m)));

        var lines = quotation.ToQuotationLines();

        Assert.Equal(2, lines.Fractions.Count);
        Assert.Single(lines.Containers);
        Assert.Single(lines.Transports);
        Assert.Equal(2, lines.FractionCosts.Count);
    }

    [Fact]
    public void CalculateCustomerAmountPerYear_FractionRentAndTransport_SumsRevenueAndRent()
    {
        var quotation = CreateQuotation(Fraction(
            20_000m,
            0.5m,
            new QuotedContainer("844800", "28 m3 maxicontainer", 2m, -100m, -90m),
            new QuotedTransport("834110", "Ophaler", 4m, -1_000m, -900m, -1_000m, 10m)));

        var amount = quotation.CalculateCustomerAmountPerYear();

        // 20,000 kg x 0.5 - 2 x 100 x 12 - 4 x 1,000
        Assert.Equal(10_000m - 2_400m - 4_000m, amount);
    }

    [Fact]
    public void IsPriceAdjusted_CustomerPriceDiffersFromPriceList_ReturnsTrue()
    {
        var fraction = Fraction(1_000m, 0.8m) with { SuggestedCustomerPricePerKg = 1m };

        Assert.True(fraction.IsPriceAdjusted);
        Assert.False((fraction with { CustomerPricePerKg = 1m }).IsPriceAdjusted);
    }
}
