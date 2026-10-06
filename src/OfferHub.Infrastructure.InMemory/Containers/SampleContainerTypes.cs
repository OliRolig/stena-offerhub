using OfferHub.Domain.Containers;

namespace OfferHub.Infrastructure.InMemory.Containers;

/// <summary>
/// Stena's standard rental containers, one per size, from "Kapacitet_og_enhed_opdateret".
/// </summary>
/// <remarks>
/// The source lists 79 items. Left out: items without capacity or rental cost, own and borrowed containers,
/// ad hoc rentals, compactors (their compression is not known), truck tippers and closed containers with side lids.
/// Where a size has several items, the plain standard item is used (e.g. not "m/lås" or customer-specific ones).
/// </remarks>
public static class SampleContainerTypes
{
    private const int MaxMiniUnits = 6;
    private const int MaxLargeUnits = 3;

    public static IReadOnlyList<ContainerType> Create() =>
    [
        new("840903", "120 L minicontainer", 120m, MaxMiniUnits, -21.35m),
        new("841480", "240 L minicontainer", 240m, MaxMiniUnits, -24.25m),
        new("840907", "400 L minicontainer (4 hjul)", 400m, MaxMiniUnits, -23.76m),
        new("840585", "660 L minicontainer", 660m, MaxMiniUnits, -66.54m),
        new("841456", "770 L minicontainer", 770m, MaxMiniUnits, -28.21m),
        new("841460", "1100 L minicontainer", 1_100m, MaxMiniUnits, -55.50m),
        new("846800", "4,5 m³ midicontainer", 4_500m, MaxLargeUnits, -313.95m),
        new("846810", "6 m³ midicontainer", 6_000m, MaxLargeUnits, -262.55m),
        new("846820", "8 m³ midicontainer", 8_000m, MaxLargeUnits, -260.16m),
        new("846830", "10 m³ midicontainer", 10_000m, MaxLargeUnits, -351.28m),
        new("846845", "12 m³ midicontainer", 12_000m, MaxLargeUnits, -387.76m),
        new("846865", "16 m³ midicontainer", 16_000m, MaxLargeUnits, -399.73m),
        new("844350", "15 m³ maxicontainer", 15_000m, MaxLargeUnits, -334.90m),
        new("844600", "22 m³ maxicontainer", 22_000m, MaxLargeUnits, -403.79m),
        new("844800", "28 m³ maxicontainer", 28_000m, MaxLargeUnits, -369.52m),
        new("845000", "36 m³ maxicontainer", 36_000m, MaxLargeUnits, -387.89m),
        new("845050", "39 m³ maxicontainer", 39_000m, MaxLargeUnits, -527.18m),
    ];
}
