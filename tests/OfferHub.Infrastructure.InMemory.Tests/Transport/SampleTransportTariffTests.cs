using OfferHub.Domain.Transport;
using OfferHub.Infrastructure.InMemory.Sites;
using OfferHub.Infrastructure.InMemory.Transport;

namespace OfferHub.Infrastructure.InMemory.Tests.Transport;

public class SampleTransportTariffTests
{
    private static readonly TransportTariff _tariff = SampleTransportTariff.Create();

    [Fact]
    public void Create_Always_HasUniqueItemNumbersPerCategoryAndCostsForStena()
    {
        Assert.All(_tariff.Services.GroupBy(s => s.Category), g =>
            Assert.Equal(g.Count(), g.Select(s => s.ItemNumber).Distinct().Count()));
        // Workbook sign convention: the customer pays, so both prices are negative.
        Assert.All(_tariff.Services, s => Assert.True(s.CostPricePerTrip < 0 && s.CustomerPricePerTrip < s.CostPricePerTrip));
    }

    [Theory]
    [InlineData("Ophaler FV byt/tøm", 10, "834110", -900)]
    [InlineData("Kran FV- fuldt læs", 60, "835460", -1_800)]
    public void Select_WorkbookExample_MatchesWorkbookCost(string service, int km, string expectedItem, int expectedCost)
    {
        var selected = _tariff.Select(TransportCategory.HaulerAndCrane, service, km, zone: null);

        Assert.Equal(expectedItem, selected?.ItemNumber);
        Assert.Equal(expectedCost, selected?.CostPricePerTrip);
    }

    [Fact]
    public void Create_LargerMidicontainer_CostsMoreToEmpty()
    {
        decimal Cost(string service) => _tariff.Select(TransportCategory.CompactorTruck, service, null, zone: 1)!.CostPricePerTrip;

        // Guards the "16m3" vs "6m3" match in the estimate.
        Assert.True(Cost("Tømning 16m3 midicontainer") < Cost("Tømning 12m3 midicontainer"));
        Assert.True(Cost("Tømning 12m3 midicontainer") < Cost("Tømning 6m3 midicontainer"));
    }

    [Fact]
    public void Select_HaulerAt37Km_Picks40KmBand()
    {
        Assert.Equal("834140", _tariff.Select(TransportCategory.HaulerAndCrane, "Ophaler FV byt/tøm", 37m, null)?.ItemNumber);
    }

    [Theory]
    [InlineData(TransportCategory.CompactorTruck, 2100, 1)]
    [InlineData(TransportCategory.LiftTruck, 2640, 2)]
    public void FindZone_WorkbookPostalCodes_ReturnsWorkbookZone(TransportCategory category, int postalCode, int expectedZone)
    {
        Assert.Equal(expectedZone, _tariff.FindZone(category, postalCode));
    }

    [Fact]
    public void Branches_Always_HaveUniqueCodesAndPositionsInDenmark()
    {
        var branches = SampleBranches.Create();

        Assert.Equal(branches.Count, branches.Select(b => b.Code).Distinct().Count());
        Assert.All(branches, b => Assert.InRange(b.Location.Latitude, 54.5, 57.8));
        Assert.All(branches, b => Assert.InRange(b.Location.Longitude, 8.0, 15.2));
    }
}
