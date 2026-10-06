using OfferHub.Domain.Containers;

namespace OfferHub.Domain.Tests.Containers;

public class ContainerAdvisorTests
{
    // Cardboard from 159 apartments in the key figure study: 6,310 kg a year at 0.03 kg/L = 210,333 L.
    private const decimal CardboardKg = 6_310m;
    private const decimal CardboardDensity = 0.03m;

    // A subset of Stena's rental containers with their monthly cost.
    private static readonly IReadOnlyList<ContainerType> _containers =
    [
        new("841480", "240 L minicontainer", 240m, 6, -24.25m),
        new("840585", "660 L minicontainer", 660m, 6, -66.54m),
        new("841460", "1100 L minicontainer", 1_100m, 6, -55.50m),
        new("846810", "6 m³ midicontainer", 6_000m, 3, -262.55m),
        new("846830", "10 m³ midicontainer", 10_000m, 3, -351.28m),
        new("844600", "22 m³ maxicontainer", 22_000m, 3, -403.79m),
    ];

    [Fact]
    public void Suggest_WeeklyCardboard_ChoosesLowestMonthlyRent()
    {
        var suggestion = ContainerAdvisor.Suggest(CardboardKg, CardboardDensity, PickupFrequency.Weekly, _containers);

        // 4,045 L a week: 1 x 6 m³ (262.55 kr.) is cheaper than 5 x 1100 L (277.50 kr.).
        Assert.NotNull(suggestion);
        Assert.Equal("846810", suggestion.Container.ItemNumber);
        Assert.Equal(1, suggestion.Count);
        Assert.Equal(52, suggestion.EmptyingsPerYear);
        Assert.InRange(suggestion.FillShare, 0.67m, 0.68m);
    }

    [Fact]
    public void Suggest_WeeklySmallerVolume_UsesSeveralMinicontainersWhenCheaper()
    {
        // 2,000 L a week: 3 x 1100 L (166.50 kr.) beats 4 x 660 L and 1 x 6 m³.
        var suggestion = ContainerAdvisor.Suggest(104_000m, 1m, PickupFrequency.Weekly, _containers);

        Assert.NotNull(suggestion);
        Assert.Equal("841460", suggestion.Container.ItemNumber);
        Assert.Equal(3, suggestion.Count);
    }

    [Fact]
    public void Suggest_OnDemandCardboard_ChoosesCheapestContainerFullAtMostEveryOtherWeek()
    {
        var suggestion = ContainerAdvisor.Suggest(CardboardKg, CardboardDensity, PickupFrequency.OnDemand, _containers);

        // A 10 m³ container would be full 27 times a year; only 22 m³ stays within 26.
        Assert.NotNull(suggestion);
        Assert.Equal("844600", suggestion.Container.ItemNumber);
        Assert.Equal(1, suggestion.Count);
        Assert.Equal(12, suggestion.EmptyingsPerYear);
    }

    [Fact]
    public void Suggest_SmallVolumeOnDemand_ChoosesCheapestAndEmptiesAtLeastOnce()
    {
        var suggestion = ContainerAdvisor.Suggest(10m, 0.13m, PickupFrequency.OnDemand, _containers);

        Assert.NotNull(suggestion);
        Assert.Equal("841480", suggestion.Container.ItemNumber);
        Assert.Equal(1, suggestion.EmptyingsPerYear);
    }

    [Fact]
    public void Suggest_VolumeTooLargeForAnySetup_UsesLargestContainerWithEnoughUnits()
    {
        var suggestion = ContainerAdvisor.Suggest(1_000_000m, 0.03m, PickupFrequency.EveryFourWeeks, _containers);

        Assert.NotNull(suggestion);
        Assert.Equal("844600", suggestion.Container.ItemNumber);
        Assert.True(suggestion.Count * suggestion.Container.CapacityLiters * ContainerAdvisor.UsableShare
            >= suggestion.AnnualVolumeLiters / 13);
    }

    [Theory]
    [InlineData(0, 0.03)]
    [InlineData(1000, 0.0)]
    [InlineData(1000, null)]
    public void Suggest_MissingVolumeOrDensity_ReturnsNull(int kg, double? density)
    {
        Assert.Null(ContainerAdvisor.Suggest(kg, (decimal?)density, PickupFrequency.Weekly, _containers));
    }

    [Fact]
    public void Suggest_NoContainers_ReturnsNull()
    {
        Assert.Null(ContainerAdvisor.Suggest(CardboardKg, CardboardDensity, PickupFrequency.Weekly, []));
    }
}
