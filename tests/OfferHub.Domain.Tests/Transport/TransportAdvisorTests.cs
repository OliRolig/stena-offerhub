using OfferHub.Domain.Containers;
using OfferHub.Domain.Transport;

namespace OfferHub.Domain.Tests.Transport;

public class TransportAdvisorTests
{
    private static readonly TransportTariff _tariff = new(
        [
            new("834110", "Ophaler FV byt/tøm - 10 Km", TransportCategory.HaulerAndCrane, TransportAdvisor.HaulerService, 10, null, -900m, -990m),
            new("832000", "Transport 1. enhed liftbil - Zone 1", TransportCategory.LiftTruck, TransportAdvisor.LiftTruckService, null, 1, -650m, -720m),
            new("832340", "Tømning 660L minicontainer - Zone 1", TransportCategory.CompactorTruck, "Tømning 660L minicontainer", null, 1, -70m, -80m),
            new("832345", "Tømn. 660L minicont efterf enh - Zone 1", TransportCategory.CompactorTruck, "Tømn. 660L minicont efterf enh", null, 1, -40m, -50m),
            new("832640", "Tømning 6m3 midicont. Folie", TransportCategory.CompactorTruck, "Tømning 6m3 midicont. Folie", null, null, -300m, -330m),
            new("832395", "Tømning 6m3 midicontainer - Zone 1", TransportCategory.CompactorTruck, "Tømning 6m3 midicontainer", null, 1, -320m, -360m),
        ],
        []);

    private static ContainerType Container(string name, decimal liters) => new("1", name, liters, 3, -100m);

    [Theory]
    [InlineData("660 L minicontainer", 660, TransportCategory.CompactorTruck, "Tømning 660L minicontainer")]
    [InlineData("6 m³ midicontainer", 6_000, TransportCategory.CompactorTruck, "Tømning 6m3 midicontainer")]
    [InlineData("770 L minicontainer", 770, TransportCategory.LiftTruck, TransportAdvisor.LiftTruckService)]
    [InlineData("28 m³ maxicontainer", 28_000, TransportCategory.HaulerAndCrane, TransportAdvisor.HaulerService)]
    [InlineData("15 m³ maxicontainer", 15_000, TransportCategory.HaulerAndCrane, TransportAdvisor.HaulerService)]
    public void Suggest_ContainerSize_PicksVehicleAndService(string name, int liters, TransportCategory category, string service)
    {
        var suggestion = TransportAdvisor.Suggest(Container(name, liters), _tariff);

        Assert.Equal(category, suggestion?.Category);
        Assert.Equal(service, suggestion?.ServiceName);
    }

    [Fact]
    public void Suggest_16CubicMeterMidi_IsEmptiedByCompactorNotHauler()
    {
        var tariff = new TransportTariff(
            [.. _tariff.Services,
             new("832420", "Tømning 16m3 midicontainer - Zone 1", TransportCategory.CompactorTruck, "Tømning 16m3 midicontainer", null, 1, -560m, -620m)],
            []);
        var midi = new ContainerType("846865", "16 m³ midicontainer", 16_000m, 3, -399.73m, SizeClass: ContainerSizeClass.Midi);

        var suggestion = TransportAdvisor.Suggest(midi, tariff);

        Assert.Equal(TransportCategory.CompactorTruck, suggestion?.Category);
        Assert.Equal("Tømning 16m3 midicontainer", suggestion?.ServiceName);
    }

    [Fact]
    public void Suggest_MidiContainerWithoutEmptyingItem_ReturnsNull()
    {
        Assert.Null(TransportAdvisor.Suggest(Container("8 m³ midicontainer", 8_000m), _tariff));
    }

    [Fact]
    public void Suggest_ServiceNotInTariff_ReturnsNull()
    {
        Assert.Null(TransportAdvisor.Suggest(Container("28 m³ maxicontainer", 28_000m), new TransportTariff([], [])));
    }
}
