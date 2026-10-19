using OfferHub.Application.Maps;
using OfferHub.Application.Quotations;
using OfferHub.Application.Sites;
using OfferHub.Domain.Containers;
using OfferHub.Domain.Pricing;
using OfferHub.Domain.Quotations;
using OfferHub.Domain.Sites;
using OfferHub.Domain.Transport;

namespace OfferHub.Application.Tests.Quotations;

public class QuotationDraftTests
{
    private static PriceLookupResult Result(decimal? customerPrice, decimal costPrice = 1.5m) =>
        new(100, Guid.NewGuid(), new DateOnly(2026, 8, 1), "F-100", "Cardboard", customerPrice, costPrice);

    private const string Hauler = "Ophaler FV byt/tøm";
    private const string Emptying = "Tømning 660L minicontainer";

    private static readonly ContainerType _maxiContainer = new("844800", "28 m³ maxicontainer", 28_000m, 3, -600m);

    private static readonly TransportTariff _tariff = new(
        [
            new("834110", "Ophaler FV byt/tøm - 10 Km", TransportCategory.HaulerAndCrane, Hauler, 10, null, -900m, -1_000m),
            new("834160", "Ophaler FV byt/tøm - 60 Km", TransportCategory.HaulerAndCrane, Hauler, 60, null, -1_800m, -2_000m),
            new("832340", "Tømning 660L minicontainer - Zone 1", TransportCategory.CompactorTruck, Emptying, null, 1, -70m, -80m),
            new("832475", "Tømning 660L minicontainer - Zone 2", TransportCategory.CompactorTruck, Emptying, null, 2, -90m, -100m),
        ],
        [new(8000, 8999, LiftTruckZone: 3, CompactorTruckZone: 2)]);

    private static readonly Branch _grenaa = new("GRE", "Stena Grenaa", "Plutovej 3, 8500 Grenaa", new(56.419178, 10.926612));
    private static readonly Branch _randers = new("RAN", "Stena Randers", "Kulholmsvej 36, 8930 Randers", new(56.46081, 10.056409));
    private static readonly ResolvedAddress _grenaaCustomer = new("Torvet 1, 8500 Grenaa", 8500, new(56.41, 10.88));

    /// <summary>A fraction line from the workbook example: container rent -620/-600 and a hauler transport.</summary>
    private static FractionDraftLine AddWorkbookLine(QuotationDraft draft, decimal volumeKg, decimal distanceKm, decimal trips)
    {
        var line = draft.AddFraction();
        line.ItemNumber = "F-1";
        line.AnnualVolumeKg = volumeKg;
        line.CustomerPricePerKg = 1m;
        line.CostPricePerKg = 1.5m;
        line.IsMovedBetweenSites = true;
        line.Container.SelectType(_maxiContainer);
        line.Container.CustomerRentPerMonth = -620m;
        line.Transport.SelectCategory(TransportCategory.HaulerAndCrane, _tariff, postalCode: null);
        line.Transport.DistanceKm = distanceKm;
        line.Transport.SelectService(Hauler, _tariff);
        line.Transport.TripsPerYear = trips;
        return line;
    }

    [Fact]
    public void Calculate_WorkbookExampleEnteredAsDraft_MatchesWorkbookResults()
    {
        var draft = new QuotationDraft();
        AddWorkbookLine(draft, 20_000m, distanceKm: 10m, trips: 4m);
        AddWorkbookLine(draft, 70_000m, distanceKm: 60m, trips: 17m);

        var result = draft.Calculate();

        // The workbook example also has a 1,400 fee, which drafts do not support yet.
        Assert.Equal(46_400m - 1_400m, result.Bv1);
        Assert.Equal(50_680m - 1_400m, result.Bv2);
        Assert.Equal(43_480m - 1_400m, result.Bv3);
    }

    [Fact]
    public void ToQuotationLines_CategoryWithoutService_HasNoTransportOrContainerLines()
    {
        var draft = new QuotationDraft();
        var line = draft.AddFraction();
        line.ItemNumber = "F-1";
        line.Transport.SelectCategory(TransportCategory.HaulerAndCrane, _tariff, postalCode: null);

        var lines = draft.ToQuotationLines();

        Assert.Single(lines.Fractions);
        Assert.Empty(lines.Transports);
        Assert.Empty(lines.Containers);
    }

    [Fact]
    public void ToQuotationLines_FractionWithoutSelectedItem_LeavesOutItsContainerAndTransport()
    {
        var draft = new QuotationDraft();
        var line = AddWorkbookLine(draft, 20_000m, distanceKm: 10m, trips: 4m);
        line.ItemNumber = string.Empty;

        var lines = draft.ToQuotationLines();

        Assert.Empty(lines.Transports);
        Assert.Empty(lines.Containers);
    }

    [Fact]
    public void SetPickupAddress_ExistingFraction_SendsToNearestBranchWithDistanceAndZone()
    {
        var draft = new QuotationDraft();
        var line = draft.AddFraction();
        line.Transport.SelectCategory(TransportCategory.CompactorTruck, _tariff, postalCode: null);
        line.Transport.SelectService(Emptying, _tariff);

        draft.SetPickupAddress(_grenaaCustomer, [new(_randers, 61.2m, false), new(_grenaa, 4.3m, false)], _tariff);

        Assert.Equal("GRE", draft.NearestBranch?.Branch.Code);
        Assert.Equal("GRE", line.ReceivingBranchCode);
        Assert.Equal(4.3m, line.Transport.DistanceKm);
        Assert.Equal(2, line.Transport.Zone);
        Assert.Equal("832475", line.Transport.ItemNumber);
    }

    [Fact]
    public void AddFraction_AfterAddressIsSet_DefaultsToNearestBranch()
    {
        var draft = new QuotationDraft();
        draft.SetPickupAddress(_grenaaCustomer, [new(_grenaa, 4.3m, false)], _tariff);

        var line = draft.AddFraction();

        Assert.Equal("GRE", line.ReceivingBranchCode);
        Assert.Equal(4.3m, line.Transport.DistanceKm);
    }

    [Fact]
    public void SelectReceivingBranch_OtherBranch_UsesItsDistanceAndBand()
    {
        var draft = new QuotationDraft();
        draft.SetPickupAddress(_grenaaCustomer, [new(_grenaa, 4.3m, false), new(_randers, 55.0m, false)], _tariff);
        var line = draft.AddFraction();
        line.Transport.SelectCategory(TransportCategory.HaulerAndCrane, _tariff, draft.PickupPostalCode);
        line.Transport.SelectService(Hauler, _tariff);
        Assert.Equal("834110", line.Transport.ItemNumber);

        draft.SelectReceivingBranch(line, "RAN", _tariff);

        Assert.Equal("RAN", line.ReceivingBranchCode);
        Assert.Equal(55.0m, line.Transport.DistanceKm);
        Assert.Equal("834160", line.Transport.ItemNumber);
        Assert.Equal(-2_000m, line.Transport.CustomerPricePerTrip);
    }

    [Fact]
    public void ApplyTariff_AdjustedPriceSameItem_KeepsAdjustment()
    {
        var transport = new TransportDraftLine { DistanceKm = 8m };
        transport.SelectCategory(TransportCategory.HaulerAndCrane, _tariff, postalCode: null);
        transport.SelectService(Hauler, _tariff);
        transport.CustomerPricePerTrip = -1_100m;

        transport.DistanceKm = 9m;
        transport.ApplyTariff(_tariff);

        Assert.Equal(-1_100m, transport.CustomerPricePerTrip);
        Assert.True(transport.IsPriceAdjusted);
    }

    [Fact]
    public void ApplyTariff_AdjustedPriceOtherBand_UsesNewTariffPrice()
    {
        var transport = new TransportDraftLine { DistanceKm = 8m };
        transport.SelectCategory(TransportCategory.HaulerAndCrane, _tariff, postalCode: null);
        transport.SelectService(Hauler, _tariff);
        transport.CustomerPricePerTrip = -1_100m;

        transport.DistanceKm = 45m;
        transport.ApplyTariff(_tariff);

        Assert.Equal("834160", transport.ItemNumber);
        Assert.Equal(-2_000m, transport.CustomerPricePerTrip);
        Assert.Equal(-1_800m, transport.CostPricePerTrip);
    }

    [Fact]
    public void SelectCategory_ZonedCategoryWithPostalCode_PrefillsZone()
    {
        var transport = new TransportDraftLine();

        transport.SelectCategory(TransportCategory.CompactorTruck, _tariff, postalCode: 8500);
        transport.SelectService(Emptying, _tariff);

        Assert.Equal(2, transport.Zone);
        Assert.Equal("832475", transport.ItemNumber);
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
    public void ApplyDensityKeyFigure_CorrugatedCardboard_PrefillsGuidelineDensity()
    {
        var line = new FractionDraftLine { WasteStreamNumber = 4, ItemNumber = "436041", Description = "Bølgepap" };

        line.ApplyDensityKeyFigure();

        Assert.Equal(0.03m, line.DensityKgPerLiter);
        Assert.True(line.DensityKeyFigure?.IsGuideline);
        Assert.True(line.IsDensityFromKeyFigure);
    }

    [Fact]
    public void ApplyDensityKeyFigure_MixedPaperAndCardboard_OffersFigureWithoutUsingIt()
    {
        var line = new FractionDraftLine { WasteStreamNumber = 4, ItemNumber = "436100", Description = "Blandet pap og papir" };

        line.ApplyDensityKeyFigure();

        Assert.Null(line.DensityKgPerLiter);
        Assert.Equal("Pap", line.DensityKeyFigure?.Name);
        Assert.False(line.DensityKeyFigure?.IsGuideline);
    }

    [Fact]
    public void UseDensityKeyFigure_UncertainFigure_UsesItAsDensity()
    {
        var line = new FractionDraftLine { WasteStreamNumber = 5, ItemNumber = "520010", Description = "ABS mix" };
        line.ApplyDensityKeyFigure();

        line.UseDensityKeyFigure();

        Assert.Equal(0.03m, line.DensityKgPerLiter);
        Assert.True(line.IsDensityFromKeyFigure);
    }

    private static readonly ContainerType _miniContainer = new("840585", "660 L minicontainer", 660m, 6, -66.54m, MaxLoadKg: 264m);

    [Fact]
    public void SuggestContainers_SmallVolume_RanksByRentPlusEmptyingsWithEstimatedTrip()
    {
        // 1,000 L a year, on demand: the 660 L is full twice a year, the 28 m³ once.
        var line = new FractionDraftLine { ItemNumber = "F-1", AnnualVolumeKg = 300m, DensityKgPerLiter = 0.3m };

        var suggestions = line.SuggestContainers([_maxiContainer, _miniContainer], _tariff, postalCode: null);

        Assert.Equal(["840585", "844800"], suggestions.Select(s => s.Container.ItemNumber));
        var mini = suggestions[0];
        Assert.Equal(2, mini.EmptyingsPerYear);
        Assert.Equal(70m, mini.CostPerEmptying); // zone unknown: cheapest variant (zone 1)
        Assert.Equal((66.54m * 12) + (2 * 70m), mini.AnnualTotalCost);
        Assert.True(line.IsEmptyingCostEstimated(postalCode: null));
    }

    [Fact]
    public void SuggestContainers_PostalCodeKnown_UsesZonePrice()
    {
        var line = new FractionDraftLine { ItemNumber = "F-1", AnnualVolumeKg = 300m, DensityKgPerLiter = 0.3m };

        var mini = line.SuggestContainers([_miniContainer], _tariff, postalCode: 8500)[0];

        Assert.Equal(90m, mini.CostPerEmptying); // 8500 is compactor zone 2
    }

    [Fact]
    public void SuggestContainers_SizeWithoutEmptyingService_IsLeftOut()
    {
        var line = new FractionDraftLine { ItemNumber = "F-1", AnnualVolumeKg = 300m, DensityKgPerLiter = 0.3m };

        var suggestions = line.SuggestContainers(
            [_miniContainer, new("846800", "4,5 m³ midicontainer", 4_500m, 3, -313.95m)], _tariff, postalCode: null);

        Assert.Equal("840585", Assert.Single(suggestions).Container.ItemNumber);
    }

    [Fact]
    public void ApplyContainerSuggestion_Suggestion_SelectsContainerVehicleAndTrips()
    {
        // Cardboard, weekly: 4,045 L a week needs 8 x 660 L (over the limit of 6), so only the maxicontainer fits.
        var line = new FractionDraftLine
        {
            ItemNumber = "436100",
            AnnualVolumeKg = 6_310m,
            DensityKgPerLiter = 0.03m,
            Pickup = PickupFrequency.Weekly,
        };
        var suggestion = Assert.Single(line.SuggestContainers([_miniContainer, _maxiContainer], _tariff, postalCode: null));

        line.ApplyContainerSuggestion(suggestion, _tariff, postalCode: null);

        Assert.Equal("844800", line.Container.ItemNumber);
        Assert.Equal(1m, line.Container.Count);
        Assert.Equal(-600m, line.Container.CostPerMonth);
        Assert.Equal(TransportCategory.HaulerAndCrane, line.Transport.Category);
        Assert.Equal(52m, line.Transport.TripsPerYear);
    }

    [Fact]
    public void ApplyContainerSuggestion_SeveralContainers_TripsCountEveryContainer()
    {
        // 2,000 L a week in 660 L containers: 4 containers, each emptied weekly.
        var line = new FractionDraftLine
        {
            ItemNumber = "F-1",
            AnnualVolumeKg = 104_000m,
            DensityKgPerLiter = 1m,
            Pickup = PickupFrequency.Weekly,
        };
        var mini = line.SuggestContainers([new("840585", "660 L minicontainer", 660m, 6, -66.54m)], _tariff, null)[0];

        line.ApplyContainerSuggestion(mini, _tariff, postalCode: null);

        Assert.Equal(4m, line.Container.Count);
        Assert.Equal(52m * 4, line.Transport.TripsPerYear);
    }

    [Fact]
    public void SuggestContainers_RoomOnlyForMinicontainers_LeavesOutLargerSizes()
    {
        var line = new FractionDraftLine
        {
            ItemNumber = "F-1",
            AnnualVolumeKg = 300m,
            DensityKgPerLiter = 0.3m,
            LargestContainerSize = ContainerSizeClass.Mini,
        };

        var suggestions = line.SuggestContainers([_maxiContainer, _miniContainer], _tariff, postalCode: null);

        Assert.Equal("840585", Assert.Single(suggestions).Container.ItemNumber);
    }

    [Fact]
    public void SuggestContainers_UnknownDensity_ReturnsNothing()
    {
        var line = new FractionDraftLine { ItemNumber = "112510", AnnualVolumeKg = 20_000m };

        Assert.Empty(line.SuggestContainers([_miniContainer], _tariff, postalCode: null));
    }

    [Fact]
    public void SelectContainerType_MiniContainer_SelectsCompactorEmptyingInZone()
    {
        var line = new FractionDraftLine();
        line.Transport.TripsPerYear = 26m;

        line.SelectContainerType(new("840585", "660 L minicontainer", 660m, 6, -66.54m), _tariff, postalCode: 8500);

        Assert.Equal(TransportCategory.CompactorTruck, line.Transport.Category);
        Assert.Equal(Emptying, line.Transport.ServiceName);
        Assert.Equal("832475", line.Transport.ItemNumber);
        Assert.Equal(26m, line.Transport.TripsPerYear);
        Assert.NotNull(line.Transport.SuggestionReason);
    }

    [Fact]
    public void SelectContainerType_MaxiContainer_SelectsHaulerAndBandFromDistance()
    {
        var line = new FractionDraftLine();
        line.Transport.DistanceKm = 45m;

        line.SelectContainerType(_maxiContainer, _tariff, postalCode: null);

        Assert.Equal(TransportCategory.HaulerAndCrane, line.Transport.Category);
        Assert.Equal("834160", line.Transport.ItemNumber);
    }

    [Fact]
    public void SelectContainerType_NoSuggestionAfterAutomaticChoice_RemovesTransport()
    {
        var line = new FractionDraftLine();
        line.SelectContainerType(_maxiContainer, _tariff, postalCode: null);

        line.SelectContainerType(new("846800", "4,5 m³ midicontainer", 4_500m, 3, -313.95m), _tariff, postalCode: null);

        Assert.Null(line.Transport.Category);
        Assert.False(line.Transport.IsSelected);
    }

    [Fact]
    public void SelectContainerType_NoSuggestionAfterManualChoice_KeepsTransport()
    {
        var line = new FractionDraftLine();
        line.Transport.DistanceKm = 5m;
        line.Transport.SelectCategory(TransportCategory.HaulerAndCrane, _tariff, postalCode: null);
        line.Transport.SelectService(Hauler, _tariff);

        line.SelectContainerType(new("846800", "4,5 m³ midicontainer", 4_500m, 3, -313.95m), _tariff, postalCode: null);

        Assert.Equal("834110", line.Transport.ItemNumber);
        Assert.Null(line.Transport.SuggestionReason);
    }

    private static readonly ExternalReceiver _receiver = new("Modtager A/S", "Vej 1, 4000 Roskilde", new(55.64, 12.08), [7], ["F-9"]);

    [Fact]
    public void AddFraction_NewLine_StenaCollectsByDefault()
    {
        var line = new QuotationDraft().AddFraction();

        Assert.Equal(DeliveryMethod.StenaCollects, line.Delivery);
        Assert.True(line.IsTransportMissing);
    }

    [Fact]
    public void SetDelivery_CustomerDelivers_RemovesTransportFromCalculation()
    {
        var draft = new QuotationDraft();
        var line = AddWorkbookLine(draft, 20_000m, distanceKm: 10m, trips: 4m);

        line.SetDelivery(DeliveryMethod.CustomerDelivers, [_maxiContainer], _tariff, postalCode: null);

        Assert.False(line.Transport.IsSelected);
        Assert.False(line.IsTransportMissing);
        Assert.Empty(draft.ToQuotationLines().Transports);
        Assert.Single(draft.ToQuotationLines().Containers);
    }

    [Fact]
    public void SetDelivery_BackToStenaCollects_SuggestsTransportForContainerAgain()
    {
        var line = new FractionDraftLine();
        line.SetDelivery(DeliveryMethod.CustomerDelivers, [_maxiContainer], _tariff, postalCode: null);
        line.SelectContainerType(_maxiContainer, _tariff, postalCode: null);
        Assert.Null(line.Transport.Category);

        line.SetDelivery(DeliveryMethod.StenaCollects, [_maxiContainer], _tariff, postalCode: null);

        Assert.Equal(TransportCategory.HaulerAndCrane, line.Transport.Category);
        Assert.Equal(Hauler, line.Transport.ServiceName);
    }

    [Fact]
    public void SelectExternalReceiver_WithDistance_SendsFractionThereAndPicksDistanceBand()
    {
        var draft = new QuotationDraft();
        draft.SetPickupAddress(_grenaaCustomer, [new(_grenaa, 4.3m, false)], _tariff);
        var line = draft.AddFraction();
        line.Transport.SelectCategory(TransportCategory.HaulerAndCrane, _tariff, draft.PickupPostalCode);
        line.Transport.SelectService(Hauler, _tariff);

        draft.SelectExternalReceiver(line, _receiver, new DestinationDistance(33m, IsEstimated: false), _tariff);

        Assert.Null(line.ReceivingBranchCode);
        Assert.Same(_receiver, line.ExternalReceiver);
        Assert.Equal(33m, line.Transport.DistanceKm);
        Assert.Equal("834160", line.Transport.ItemNumber);
    }

    [Fact]
    public void SelectReceivingBranch_AfterExternalReceiver_RemovesReceiver()
    {
        var draft = new QuotationDraft();
        draft.SetPickupAddress(_grenaaCustomer, [new(_grenaa, 4.3m, false)], _tariff);
        var line = draft.AddFraction();
        draft.SelectExternalReceiver(line, _receiver, null, _tariff);

        draft.SelectReceivingBranch(line, "GRE", _tariff);

        Assert.Null(line.ExternalReceiver);
        Assert.Equal("GRE", line.ReceivingBranchCode);
        Assert.Equal(4.3m, line.Transport.DistanceKm);
    }

    [Fact]
    public void SetPickupAddress_LineWithExternalReceiver_KeepsReceiverButClearsDistance()
    {
        var draft = new QuotationDraft();
        var line = draft.AddFraction();
        draft.SelectExternalReceiver(line, _receiver, new DestinationDistance(33m, IsEstimated: false), _tariff);

        draft.SetPickupAddress(_grenaaCustomer, [new(_grenaa, 4.3m, false)], _tariff);

        Assert.Same(_receiver, line.ExternalReceiver);
        Assert.Null(line.Transport.DistanceKm);
        Assert.Equal(_grenaaCustomer.Location, draft.PickupLocation);
    }

    [Theory]
    [InlineData("F-9", null, true)]
    [InlineData("F-1", 7, true)]
    [InlineData("F-1", 4, false)]
    public void Accepts_ItemOrWasteStream_MatchesReceiverList(string itemNumber, int? wasteStream, bool expected)
    {
        Assert.Equal(expected, _receiver.Accepts(itemNumber, wasteStream));
    }

    [Fact]
    public void AddFractions_SeveralFractions_AddsOneNamedLinePerFractionToNearestBranch()
    {
        var draft = new QuotationDraft();
        draft.SetPickupAddress(_grenaaCustomer, [new(_grenaa, 4.3m, false)], _tariff);
        var cardboard = new WasteStream(4, "Pap og papir");

        var lines = draft.AddFractions([new("436041", "Bølgepap", cardboard), new("434010", "Nye Aviser", cardboard)]);

        Assert.Equal(["Bølgepap (436041)", "Nye Aviser (434010)"], lines.Select(l => l.DisplayName));
        Assert.All(lines, l => Assert.Equal(4, l.WasteStreamNumber));
        Assert.All(lines, l => Assert.Equal("GRE", l.ReceivingBranchCode));
        Assert.Equal(2, draft.Fractions.Count);
    }

    [Fact]
    public void IsComplete_PricedFractionWithVolumeAndTransport_IsTrue()
    {
        var draft = new QuotationDraft();
        var line = AddWorkbookLine(draft, 20_000m, distanceKm: 10m, trips: 4m);
        line.ApplyPrice(Result(customerPrice: 1m));

        Assert.True(line.IsComplete);

        line.Transport.SelectCategory(null, _tariff, postalCode: null);
        Assert.False(line.IsComplete);
    }
}
