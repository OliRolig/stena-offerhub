using OfferHub.Application.Quotations;
using OfferHub.Domain.Pricing;

namespace OfferHub.Application.Tests.Quotations;

public class QuotationDraftPricingTests
{
    private static readonly DateOnly _august = new(2026, 8, 1);

    private static PriceList StandardPriceList()
    {
        var priceList = new PriceList(100, "Standard");
        priceList.PublishVersion(_august,
        [
            new FractionPrice("F-100", "Cardboard", 0.8m, 0.7m, new Dictionary<CustomerSegment, decimal>
            {
                [CustomerSegment.A] = 0.6m,
                [CustomerSegment.C] = 0.4m,
            }),
            new FractionPrice("F-200", "Plastic", 1.2m, 1.0m, new Dictionary<CustomerSegment, decimal>
            {
                [CustomerSegment.A] = 0.9m,
                [CustomerSegment.C] = 0.7m,
            }),
        ]);
        return priceList;
    }

    private static (QuotationDraftPricing Pricing, QuotationDraft Draft) Setup()
    {
        var pricing = new QuotationDraftPricing(new PriceLookup(new FakePriceListRepository(StandardPriceList())));
        var draft = new QuotationDraft { QuotationDate = _august, Segment = CustomerSegment.A };
        draft.AssignedPriceListNumbers.Add(100);
        return (pricing, draft);
    }

    [Fact]
    public async Task ApplyPriceAsync_SelectedItem_FillsPriceFromApplicablePriceList()
    {
        var (pricing, draft) = Setup();
        var line = new FractionDraftLine { ItemNumber = "F-200" };

        await pricing.ApplyPriceAsync(draft, line);

        Assert.Equal(0.9m, line.CustomerPricePerKg);
        Assert.Equal(1.2m, line.CostPricePerKg);
    }

    [Fact]
    public async Task ApplyPriceAsync_NoItemSelected_LeavesLineUnchanged()
    {
        var (pricing, draft) = Setup();
        var line = new FractionDraftLine { CustomerPricePerKg = 5m };

        await pricing.ApplyPriceAsync(draft, line);

        Assert.Equal(5m, line.CustomerPricePerKg);
        Assert.False(line.IsPriceMissing);
    }

    [Fact]
    public async Task RefreshPricesAsync_SegmentAndBasisChanged_UpdatesUnadjustedLinesOnly()
    {
        var (pricing, draft) = Setup();
        var cardboard = new FractionDraftLine { ItemNumber = "F-100" };
        var plastic = new FractionDraftLine { ItemNumber = "F-200" };
        draft.Fractions.AddRange([cardboard, plastic]);
        await pricing.RefreshPricesAsync(draft);
        plastic.CustomerPricePerKg = 0.85m;

        draft.Segment = CustomerSegment.C;
        draft.Basis = CalculationBasis.BranchPrice;
        await pricing.RefreshPricesAsync(draft);

        Assert.Equal(0.4m, cardboard.CustomerPricePerKg);
        Assert.Equal(0.7m, cardboard.CostPricePerKg);
        Assert.Equal(0.85m, plastic.CustomerPricePerKg);
        Assert.Equal(1.0m, plastic.CostPricePerKg);
    }

    [Fact]
    public async Task RefreshPricesAsync_PriceListRemoved_MarksPricesMissing()
    {
        var (pricing, draft) = Setup();
        var line = new FractionDraftLine { ItemNumber = "F-100" };
        draft.Fractions.Add(line);
        await pricing.RefreshPricesAsync(draft);

        draft.AssignedPriceListNumbers.Clear();
        await pricing.RefreshPricesAsync(draft);

        Assert.True(line.IsPriceMissing);
    }

    [Fact]
    public async Task AddFractionsAsync_SeveralFractions_AddsPricedLines()
    {
        var (pricing, draft) = Setup();

        var lines = await pricing.AddFractionsAsync(draft, [new("F-100", "Cardboard"), new("F-200", "Plastic")]);

        Assert.Equal(2, draft.Fractions.Count);
        Assert.Equal([0.6m, 0.9m], lines.Select(l => l.CustomerPricePerKg));
        Assert.All(lines, l => Assert.Equal(100, l.PriceListNumber));
    }
}
