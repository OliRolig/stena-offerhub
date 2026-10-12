using OfferHub.Domain.Transport;

namespace OfferHub.Domain.Tests.Transport;

public class TransportTariffTests
{
    private const string Hauler = "Ophaler FV byt/tøm";
    private const string Emptying = "Tømning 660L minicontainer";

    private static readonly TransportTariff _tariff = new(
        [
            new("834110", "Ophaler FV byt/tøm - 10 Km", TransportCategory.HaulerAndCrane, Hauler, 10, null, -900m, -990m),
            new("834140", "Ophaler FV byt/tøm - 40 Km", TransportCategory.HaulerAndCrane, Hauler, 40, null, -1_650m, -1_820m),
            new("834120", "Ophaler FV byt/tøm - 20 Km", TransportCategory.HaulerAndCrane, Hauler, 20, null, -1_150m, -1_270m),
            new("832340", "Tømning 660L minicontainer - Zone 1", TransportCategory.CompactorTruck, Emptying, null, 1, -70m, -80m),
            new("832475", "Tømning 660L minicontainer - Zone 2", TransportCategory.CompactorTruck, Emptying, null, 2, -90m, -100m),
            new("831302", "Forgæves kørsel, pr. time", TransportCategory.HaulerAndCrane, "Forgæves kørsel, pr. time", null, null, -600m, -660m),
        ],
        [
            new(800, 2635, LiftTruckZone: 1, CompactorTruckZone: 1),
            new(8000, 8999, LiftTruckZone: 3, CompactorTruckZone: 2),
        ]);

    [Theory]
    [InlineData(10, "834110")]
    [InlineData(10.4, "834120")]
    [InlineData(37, "834140")]
    [InlineData(0, "834110")]
    public void Select_DistanceBands_PicksSmallestBandCoveringDistance(double km, string expectedItem)
    {
        var service = _tariff.Select(TransportCategory.HaulerAndCrane, Hauler, (decimal)km, zone: null);

        Assert.Equal(expectedItem, service?.ItemNumber);
    }

    [Fact]
    public void Select_DistanceBeyondLastBand_PicksLastBand()
    {
        Assert.Equal("834140", _tariff.Select(TransportCategory.HaulerAndCrane, Hauler, 300m, null)?.ItemNumber);
    }

    [Fact]
    public void Select_DistanceBandsWithoutDistance_ReturnsNull()
    {
        Assert.Null(_tariff.Select(TransportCategory.HaulerAndCrane, Hauler, null, null));
    }

    [Fact]
    public void Select_ZonedService_PicksZone()
    {
        Assert.Equal("832475", _tariff.Select(TransportCategory.CompactorTruck, Emptying, null, zone: 2)?.ItemNumber);
        Assert.Null(_tariff.Select(TransportCategory.CompactorTruck, Emptying, null, zone: null));
    }

    [Fact]
    public void Select_ServiceWithoutVariants_PicksTheOnlyItem()
    {
        Assert.Equal("831302", _tariff.Select(TransportCategory.HaulerAndCrane, "Forgæves kørsel, pr. time", null, null)?.ItemNumber);
    }

    [Fact]
    public void GetServiceNames_Category_ListsEachServiceOnce()
    {
        Assert.Equal([Hauler, "Forgæves kørsel, pr. time"], _tariff.GetServiceNames(TransportCategory.HaulerAndCrane));
    }

    [Theory]
    [InlineData(TransportCategory.LiftTruck, 8500, 3)]
    [InlineData(TransportCategory.CompactorTruck, 8500, 2)]
    [InlineData(TransportCategory.CompactorTruck, 2100, 1)]
    public void FindZone_PostalCodeInRange_ReturnsCategoryZone(TransportCategory category, int postalCode, int expectedZone)
    {
        Assert.Equal(expectedZone, _tariff.FindZone(category, postalCode));
    }

    [Theory]
    [InlineData(TransportCategory.CompactorTruck, 5000)]
    [InlineData(TransportCategory.HaulerAndCrane, 8500)]
    public void FindZone_UnknownPostalCodeOrCategoryWithoutZones_ReturnsNull(TransportCategory category, int postalCode)
    {
        Assert.Null(_tariff.FindZone(category, postalCode));
    }
}
