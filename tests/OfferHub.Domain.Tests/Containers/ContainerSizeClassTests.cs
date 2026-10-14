using OfferHub.Domain.Containers;

namespace OfferHub.Domain.Tests.Containers;

public class ContainerSizeClassTests
{
    [Theory]
    [InlineData(120, ContainerSizeClass.Mini)]
    [InlineData(1_100, ContainerSizeClass.Mini)]
    [InlineData(4_500, ContainerSizeClass.Midi)]
    [InlineData(15_000, ContainerSizeClass.Maxi)]
    [InlineData(39_000, ContainerSizeClass.Maxi)]
    public void GetSizeClass_Capacity_ReturnsClass(int liters, ContainerSizeClass expected)
    {
        Assert.Equal(expected, new ContainerType("1", "Test", liters, 1, -1m).GetSizeClass());
    }

    [Fact]
    public void GetSizeClass_ClassSetOnContainer_WinsOverCapacity()
    {
        // Stena's 16 m³ midicontainer is larger than its smallest maxicontainer (15 m³).
        var midi = new ContainerType("846865", "16 m³ midicontainer", 16_000m, 3, -399.73m, SizeClass: ContainerSizeClass.Midi);

        Assert.Equal(ContainerSizeClass.Midi, midi.GetSizeClass());
    }
}
