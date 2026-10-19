using OfferHub.Application.Quotations;
using OfferHub.Domain.Pricing;

namespace OfferHub.Application.Tests.Quotations;

public class PriceLookupTests
{
    private static readonly DateOnly _august = new(2026, 8, 1);
    private static readonly DateOnly _september = new(2026, 9, 1);

    private static FractionPrice Cardboard(decimal priceA) =>
        new("F-100", "Cardboard", 0.8m, 0.7m, new Dictionary<CustomerSegment, decimal>
        {
            [CustomerSegment.A] = priceA,
            [CustomerSegment.B] = priceA - 0.1m,
        });

    private static PriceList PriceListWithOneVersion(int number, decimal priceA)
    {
        var priceList = new PriceList(number, $"List {number}");
        priceList.PublishVersion(_august, [Cardboard(priceA)]);
        return priceList;
    }

    private static PriceLookupRequest Request(
        int[] assignedPriceLists,
        string itemNumber = "F-100",
        CustomerSegment segment = CustomerSegment.A,
        CalculationBasis basis = CalculationBasis.TerminalPrice,
        DateOnly? date = null) =>
        new(assignedPriceLists, itemNumber, segment, basis, date ?? _september);

    [Fact]
    public async Task FindPriceAsync_SeveralAssignedPriceLists_UsesLowestNumber()
    {
        var lookup = new PriceLookup(new FakePriceListRepository(
            PriceListWithOneVersion(100, priceA: 0.6m),
            PriceListWithOneVersion(200, priceA: 0.9m)));

        var result = await lookup.FindPriceAsync(Request([200, 100]));

        Assert.NotNull(result);
        Assert.Equal(100, result.PriceListNumber);
        Assert.Equal(0.6m, result.CustomerPricePerKg);
        Assert.Equal(0.8m, result.CostPricePerKg);
    }

    [Fact]
    public async Task FindPriceAsync_NoAssignedPriceLists_UsesDefaultPriceList()
    {
        var lookup = new PriceLookup(new FakePriceListRepository(
            PriceListWithOneVersion(PriceListRules.DefaultPriceListNumber, priceA: 0.1m)));

        var result = await lookup.FindPriceAsync(Request([]));

        Assert.Equal(PriceListRules.DefaultPriceListNumber, result?.PriceListNumber);
        Assert.Equal(0.1m, result?.CustomerPricePerKg);
    }

    [Fact]
    public async Task FindPriceAsync_QuotationDateBeforeNewVersion_UsesOldVersion()
    {
        var priceList = new PriceList(100, "Standard");
        var august = priceList.PublishVersion(_august, [Cardboard(priceA: 0.6m)]);
        var september = priceList.PublishVersion(_september, [Cardboard(priceA: 0.7m)]);
        var lookup = new PriceLookup(new FakePriceListRepository(priceList));

        var old = await lookup.FindPriceAsync(Request([100], date: _september.AddDays(-1)));
        var current = await lookup.FindPriceAsync(Request([100], date: _september));

        Assert.Equal(august.Id, old?.PriceListVersionId);
        Assert.Equal(0.6m, old?.CustomerPricePerKg);
        Assert.Equal(september.Id, current?.PriceListVersionId);
        Assert.Equal(0.7m, current?.CustomerPricePerKg);
    }

    [Fact]
    public async Task FindPriceAsync_BranchBasisAndSegmentB_ReturnsBranchCostAndSegmentPrice()
    {
        var lookup = new PriceLookup(new FakePriceListRepository(PriceListWithOneVersion(100, priceA: 0.6m)));

        var result = await lookup.FindPriceAsync(Request([100], segment: CustomerSegment.B, basis: CalculationBasis.BranchPrice));

        Assert.Equal(0.5m, result?.CustomerPricePerKg);
        Assert.Equal(0.7m, result?.CostPricePerKg);
    }

    [Fact]
    public async Task FindPriceAsync_SegmentNotOnPriceList_ReturnsCostPriceWithoutCustomerPrice()
    {
        var lookup = new PriceLookup(new FakePriceListRepository(PriceListWithOneVersion(100, priceA: 0.6m)));

        var result = await lookup.FindPriceAsync(Request([100], segment: CustomerSegment.D));

        Assert.NotNull(result);
        Assert.Null(result.CustomerPricePerKg);
        Assert.Equal(0.8m, result.CostPricePerKg);
    }

    [Theory]
    [InlineData(100, "F-999")]
    [InlineData(300, "F-100")]
    public async Task FindPriceAsync_UnknownFractionOrPriceList_ReturnsNull(int priceListNumber, string itemNumber)
    {
        var lookup = new PriceLookup(new FakePriceListRepository(PriceListWithOneVersion(100, priceA: 0.6m)));

        Assert.Null(await lookup.FindPriceAsync(Request([priceListNumber], itemNumber: itemNumber)));
    }

    [Fact]
    public async Task GetPriceListOptionsAsync_SeveralPriceLists_ReturnsNumbersAndNames()
    {
        var lookup = new PriceLookup(new FakePriceListRepository(PriceListWithOneVersion(100, priceA: 0.6m)));

        var options = await lookup.GetPriceListOptionsAsync();

        Assert.Equal(new PriceListOption(100, "List 100", FractionCount: 1), Assert.Single(options));
    }

    [Fact]
    public async Task GetAvailableFractionsAsync_ApplicablePriceList_ReturnsItsFractions()
    {
        var lookup = new PriceLookup(new FakePriceListRepository(
            PriceListWithOneVersion(100, priceA: 0.6m),
            PriceListWithOneVersion(PriceListRules.DefaultPriceListNumber, priceA: 0.1m)));

        var fractions = await lookup.GetAvailableFractionsAsync([100], _september);

        Assert.Equal(new FractionOption("F-100", "Cardboard"), Assert.Single(fractions));
    }

    [Fact]
    public async Task GetAvailableFractionsAsync_NoValidVersion_ReturnsEmpty()
    {
        var lookup = new PriceLookup(new FakePriceListRepository(PriceListWithOneVersion(100, priceA: 0.6m)));

        Assert.Empty(await lookup.GetAvailableFractionsAsync([100], _august.AddDays(-1)));
        Assert.Empty(await lookup.GetAvailableFractionsAsync([], _september));
    }

    [Fact]
    public async Task FindPriceAsync_QuotationDateBeforeFirstVersion_ReturnsNull()
    {
        var lookup = new PriceLookup(new FakePriceListRepository(PriceListWithOneVersion(100, priceA: 0.6m)));

        Assert.Null(await lookup.FindPriceAsync(Request([100], date: _august.AddDays(-1))));
    }

    [Fact]
    public async Task GetAvailableFractionsAsync_SeveralWasteStreams_OrdersByWasteStreamThenDescription()
    {
        var iron = new WasteStream(1, "Jern");
        var paper = new WasteStream(4, "Pap og papir");
        var noSegments = new Dictionary<CustomerSegment, decimal>();
        var priceList = new PriceList(100, "List 100");
        priceList.PublishVersion(_august,
        [
            new FractionPrice("433010", "Avis rotation", 0.6m, 0.5m, noSegments, paper),
            new FractionPrice("112510", "20-Jern - Til klip", 1.4m, 1.3m, noSegments, iron),
            new FractionPrice("113210", "10-Jern - Færdig", 1.4m, 1.3m, noSegments, iron),
        ]);
        var lookup = new PriceLookup(new FakePriceListRepository(priceList));

        var fractions = await lookup.GetAvailableFractionsAsync([100], _september);

        Assert.Equal(["113210", "112510", "433010"], fractions.Select(f => f.ItemNumber));
        Assert.Equal(iron, fractions[0].WasteStream);
    }

    private static PriceList PriceListWith(int number, params FractionPrice[] prices)
    {
        var priceList = new PriceList(number, $"List {number}");
        priceList.PublishVersion(_august, prices);
        return priceList;
    }

    private static FractionPrice Plastic(decimal price) =>
        new("F-200", "Plastic", 1.2m, 1.0m, new Dictionary<CustomerSegment, decimal> { [CustomerSegment.A] = price });

    [Fact]
    public async Task FindPriceAsync_FractionOnlyOnHigherAssignedList_UsesThatList()
    {
        var lookup = new PriceLookup(new FakePriceListRepository(
            PriceListWith(33, Cardboard(0.6m)),
            PriceListWith(9657, Plastic(0.9m))));

        var result = await lookup.FindPriceAsync(Request([33, 9657], itemNumber: "F-200"));

        Assert.Equal(9657, result?.PriceListNumber);
        Assert.Equal(0.9m, result?.CustomerPricePerKg);
    }

    [Fact]
    public async Task FindPriceAsync_FractionOnNoAssignedList_FallsBackToDefaultList()
    {
        var lookup = new PriceLookup(new FakePriceListRepository(
            PriceListWith(33, Cardboard(0.6m)),
            PriceListWith(PriceListRules.DefaultPriceListNumber, Plastic(0.2m))));

        var result = await lookup.FindPriceAsync(Request([33], itemNumber: "F-200"));

        Assert.Equal(PriceListRules.DefaultPriceListNumber, result?.PriceListNumber);
        Assert.Equal(0.2m, result?.CustomerPricePerKg);
    }

    [Fact]
    public async Task FindPriceAsync_Fraction_ReturnsItsWasteStream()
    {
        var paper = new WasteStream(4, "Pap og papir");
        var noSegments = new Dictionary<CustomerSegment, decimal>();
        var lookup = new PriceLookup(new FakePriceListRepository(
            PriceListWith(100, new FractionPrice("433010", "Avis rotation", 0.6m, 0.5m, noSegments, paper))));

        var result = await lookup.FindPriceAsync(Request([100], itemNumber: "433010"));

        Assert.Equal(paper, result?.WasteStream);
    }

    [Fact]
    public async Task GetAvailableFractionsAsync_SeveralAssignedLists_ReturnsFractionsOfAllListsAndDefault()
    {
        var oil = new FractionPrice("F-300", "Oil", 1m, 1m, new Dictionary<CustomerSegment, decimal>());
        var lookup = new PriceLookup(new FakePriceListRepository(
            PriceListWith(33, Cardboard(0.6m)),
            PriceListWith(9657, Plastic(0.9m), Cardboard(0.7m)),
            PriceListWith(PriceListRules.DefaultPriceListNumber, oil),
            PriceListWith(500, new FractionPrice("F-400", "Not assigned", 1m, 1m, new Dictionary<CustomerSegment, decimal>()))));

        var fractions = await lookup.GetAvailableFractionsAsync([33, 9657], _september);

        Assert.Equal(["F-100", "F-200", "F-300"], fractions.Select(f => f.ItemNumber).Order());
    }
}
