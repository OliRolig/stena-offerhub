using OfferHub.Domain.Containers;
using OfferHub.Infrastructure.InMemory.Containers;

namespace OfferHub.Infrastructure.InMemory.Tests.Containers;

public class SampleContainerTypesTests
{
    [Fact]
    public void Create_Always_HasUniqueItemNumbersAndPositiveCapacity()
    {
        var containers = SampleContainerTypes.Create();

        Assert.Equal(containers.Count, containers.Select(c => c.ItemNumber).Distinct().Count());
        Assert.All(containers, c => Assert.True(c.CapacityLiters > 0));
        Assert.All(containers, c => Assert.True(c.MaxUnits > 0));
    }

    [Fact]
    public void Create_Always_RentIsACostForStena()
    {
        // Workbook sign convention: Stena's costs are negative.
        Assert.All(SampleContainerTypes.Create(), c => Assert.True(c.CostPerMonth < 0));
    }

    [Fact]
    public void Create_Minicontainers_OnlySizesStenaUsesToday()
    {
        var minis = SampleContainerTypes.Create().Where(c => c.GetSizeClass() == ContainerSizeClass.Mini);

        Assert.Equal([240m, 660m, 1_100m], minis.Select(c => c.CapacityLiters).Order());
    }
}
