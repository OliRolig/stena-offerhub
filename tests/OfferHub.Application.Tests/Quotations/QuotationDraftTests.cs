using OfferHub.Application.Quotations;
using OfferHub.Domain.Containers;
using OfferHub.Domain.Pricing;

namespace OfferHub.Application.Tests.Quotations;

public class QuotationDraftTests
{
    private static PriceLookupResult Result(decimal? customerPrice, decimal costPrice = 1.5m) =>
        new(100, Guid.NewGuid(), new DateOnly(2026, 8, 1), "F-100", "Cardboard", customerPrice, costPrice);

    [Fact]
    public void Calculate_WorkbookExampleEnteredAsDraft_MatchesWorkbookResults()
    {
        var draft = new QuotationDraft();
        draft.Fractions.Add(new FractionDraftLine { ItemNumber = "F-1", AnnualVolumeKg = 20_000m, CustomerPricePerKg = 1m, CostPricePerKg = 1.5m, IsMovedBetweenSites = true });
        draft.Fractions.Add(new FractionDraftLine { ItemNumber = "F-2", AnnualVolumeKg = 70_000m, CustomerPricePerKg = 1m, CostPricePerKg = 1.5m, IsMovedBetweenSites = true });
        draft.Transports.Add(new TransportDraftLine { TripsPerYear = 4m, CustomerPricePerTrip = -1_000m, CostPricePerTrip = -900m });
        draft.Transports.Add(new TransportDraftLine { TripsPerYear = 17m, CustomerPricePerTrip = -2_000m, CostPricePerTrip = -1_800m });
        draft.Containers.Add(new ContainerDraftLine { Count = 1m, CustomerRentPerMonth = -620m, CostPerMonth = -600m });
        draft.Containers.Add(new ContainerDraftLine { Count = 1m, CustomerRentPerMonth = -620m, CostPerMonth = -600m });

        var result = draft.Calculate();

        // The workbook example also has a 1,400 fee, which drafts do not support yet.
        Assert.Equal(46_400m - 1_400m, result.Bv1);
        Assert.Equal(50_680m - 1_400m, result.Bv2);
        Assert.Equal(43_480m - 1_400m, result.Bv3);
    }

    [Fact]
    public void Calculate_FractionWithoutSelectedItem_IsIgnored()
    {
        var draft = new QuotationDraft();
        draft.Fractions.Add(new FractionDraftLine { AnnualVolumeKg = 10_000m, CustomerPricePerKg = 1m, CostPricePerKg = 2m });

        var result = draft.Calculate();

        Assert.Equal(0m, result.TotalVolumeTons);
        Assert.Equal(0m, result.Bv1);
    }

    [Fact]
    public void Calculate_FractionNotMovedBetweenSites_HasNoHandlingCost()
    {
        var draft = new QuotationDraft();
        draft.Fractions.Add(new FractionDraftLine { ItemNumber = "F-1", AnnualVolumeKg = 10_000m, CustomerPricePerKg = 1m, CostPricePerKg = 1.5m });

        var result = draft.Calculate();

        Assert.Equal(5_000m, result.Bv2);
        Assert.Equal(5_000m, result.Bv3);
    }

    [Fact]
    public void ApplicablePriceListNumber_NoAssignedPriceLists_IsDefault()
    {
        Assert.Equal(PriceListRules.DefaultPriceListNumber, new QuotationDraft().ApplicablePriceListNumber);
    }

    [Fact]
    public void ApplyPrice_NewLine_FillsPricesAndVersion()
    {
        var line = new FractionDraftLine { ItemNumber = "F-100" };
        var price = Result(customerPrice: 0.6m, costPrice: 0.8m);

        line.ApplyPrice(price);

        Assert.Equal("Cardboard", line.Description);
        Assert.Equal(0.6m, line.CustomerPricePerKg);
        Assert.Equal(0.8m, line.CostPricePerKg);
        Assert.Equal(price.PriceListVersionId, line.PriceListVersionId);
        Assert.False(line.IsPriceAdjusted);
        Assert.False(line.IsPriceMissing);
    }

    [Fact]
    public void ApplyPrice_AdjustedPrice_KeepsAdjustmentAndUpdatesSuggestion()
    {
        var line = new FractionDraftLine { ItemNumber = "F-100" };
        line.ApplyPrice(Result(customerPrice: 0.6m));
        line.CustomerPricePerKg = 0.55m;

        line.ApplyPrice(Result(customerPrice: 0.7m));

        Assert.Equal(0.55m, line.CustomerPricePerKg);
        Assert.Equal(0.7m, line.SuggestedCustomerPricePerKg);
        Assert.True(line.IsPriceAdjusted);
    }

    [Fact]
    public void ApplyPrice_NoPriceFound_MarksPriceMissing()
    {
        var line = new FractionDraftLine { ItemNumber = "F-100" };
        line.ApplyPrice(Result(customerPrice: 0.6m));

        line.ApplyPrice(null);

        Assert.True(line.IsPriceMissing);
        Assert.Null(line.PriceListVersionId);
        Assert.Null(line.SuggestedCustomerPricePerKg);
    }

    [Fact]
    public void ResetToSuggestedPrice_AdjustedPrice_RestoresPriceListPrice()
    {
        var line = new FractionDraftLine { ItemNumber = "F-100" };
        line.ApplyPrice(Result(customerPrice: 0.6m));
        line.CustomerPricePerKg = 0.4m;

        line.ResetToSuggestedPrice();

        Assert.Equal(0.6m, line.CustomerPricePerKg);
        Assert.False(line.IsPriceAdjusted);
    }

    [Fact]
    public void ClearFraction_LineWithPrice_RemovesFractionAndPricesButKeepsVolume()
    {
        var line = new FractionDraftLine { ItemNumber = "F-100", AnnualVolumeKg = 5_000m, WasteStreamNumber = 4 };
        line.ApplyPrice(Result(customerPrice: 0.6m));

        line.ClearFraction();

        Assert.Equal(string.Empty, line.ItemNumber);
        Assert.Equal(0m, line.CustomerPricePerKg);
        Assert.Equal(0m, line.CostPricePerKg);
        Assert.Null(line.SuggestedCustomerPricePerKg);
        Assert.Null(line.PriceListVersionId);
        Assert.Equal(5_000m, line.AnnualVolumeKg);
        Assert.Equal(4, line.WasteStreamNumber);
    }

    [Fact]
    public void ApplyDensityKeyFigure_CardboardFraction_PrefillsDensity()
    {
        var line = new FractionDraftLine { WasteStreamNumber = 4, ItemNumber = "436100", Description = "Blandet pap og papir" };

        line.ApplyDensityKeyFigure();

        Assert.Equal(0.03m, line.DensityKgPerLiter);
        Assert.Equal("Pap", line.DensityKeyFigure?.Name);
    }

    [Fact]
    public void AddContainerSuggestion_FractionWithSuggestion_AddsContainerWithRentCostAndEmptyings()
    {
        ContainerType[] containers =
        [
            new("841460", "1100 L minicontainer", 1_100m, 6, -55.50m),
            new("846810", "6 m³ midicontainer", 6_000m, 3, -262.55m),
        ];
        var draft = new QuotationDraft();
        var line = new FractionDraftLine
        {
            ItemNumber = "436100",
            Description = "Blandet pap og papir",
            AnnualVolumeKg = 6_310m,
            DensityKgPerLiter = 0.03m,
            Pickup = PickupFrequency.Weekly,
        };

        Assert.True(draft.AddContainerSuggestion(line, containers));

        var container = Assert.Single(draft.Containers);
        Assert.Equal(1m, container.Count);
        Assert.Equal(-262.55m, container.CostPerMonth);
        Assert.Contains("6 m³ midicontainer", container.Description);
        Assert.Equal(52m, Assert.Single(draft.Transports).TripsPerYear);
    }

    [Fact]
    public void AddContainerSuggestion_UnknownDensity_AddsNothing()
    {
        var draft = new QuotationDraft();
        var line = new FractionDraftLine { ItemNumber = "112510", AnnualVolumeKg = 20_000m };

        Assert.False(draft.AddContainerSuggestion(line, [new("841460", "1100 L minicontainer", 1_100m, 6, -55.50m)]));
        Assert.Empty(draft.Containers);
        Assert.Empty(draft.Transports);
    }
}
