using OfferHub.Domain.Containers;

namespace OfferHub.Infrastructure.InMemory.Containers;

/// <summary>
/// Stena's standard rental containers, one per size, from "Kapacitet_og_enhed_opdateret".
/// </summary>
/// <remarks>
/// The source lists 79 items. Left out: items without capacity or rental cost, own and borrowed containers,
/// ad hoc rentals, compactors (their compression is not known), truck tippers and closed containers with side lids.
/// Where a size has several items, the plain standard item is used (e.g. not "m/lås" or customer-specific ones).
/// <para>
/// Minicontainers: only the sizes Stena uses today, 240, 660 and 1100 L (Anne Sørensen, user group 21.10.2026). The
/// source's 120 L, 400 L (4 wheels) and 770 L items are outdated and left out, so they are never suggested.
/// </para>
/// <para>
/// Weight limits are assumptions until Stena confirms them (the source has none): minicontainers about 0.4 kg per
/// liter (the nominal load of wheeled bins in EN 840), maxicontainers 10 t (a typical hook-lift payload).
/// Midicontainers have no limit set, as no figure is known.
/// </para>
/// </remarks>
public static class SampleContainerTypes
{
    private const int MaxMiniUnits = 6;
    private const int MaxLargeUnits = 3;
    private const decimal MiniKgPerLiter = 0.4m;
    private const decimal MaxiMaxLoadKg = 10_000m;

    public static IReadOnlyList<ContainerType> Create() =>
    [
        Mini("841480", "240 L minicontainer", 240m, -24.25m),
        Mini("840585", "660 L minicontainer", 660m, -66.54m),
        Mini("841460", "1100 L minicontainer", 1_100m, -55.50m),
        Midi("846800", "4,5 m³ midicontainer", 4_500m, -313.95m),
        Midi("846810", "6 m³ midicontainer", 6_000m, -262.55m),
        Midi("846820", "8 m³ midicontainer", 8_000m, -260.16m),
        Midi("846830", "10 m³ midicontainer", 10_000m, -351.28m),
        Midi("846845", "12 m³ midicontainer", 12_000m, -387.76m),
        Midi("846865", "16 m³ midicontainer", 16_000m, -399.73m),
        Maxi("844350", "15 m³ maxicontainer", 15_000m, -334.90m),
        Maxi("844600", "22 m³ maxicontainer", 22_000m, -403.79m),
        Maxi("844800", "28 m³ maxicontainer", 28_000m, -369.52m),
        Maxi("845000", "36 m³ maxicontainer", 36_000m, -387.89m),
        Maxi("845050", "39 m³ maxicontainer", 39_000m, -527.18m),
    ];

    private static ContainerType Mini(string itemNumber, string name, decimal liters, decimal costPerMonth) =>
        new(itemNumber, name, liters, MaxMiniUnits, costPerMonth, liters * MiniKgPerLiter, ContainerSizeClass.Mini);

    private static ContainerType Midi(string itemNumber, string name, decimal liters, decimal costPerMonth) =>
        new(itemNumber, name, liters, MaxLargeUnits, costPerMonth, SizeClass: ContainerSizeClass.Midi);

    private static ContainerType Maxi(string itemNumber, string name, decimal liters, decimal costPerMonth) =>
        new(itemNumber, name, liters, MaxLargeUnits, costPerMonth, MaxiMaxLoadKg, ContainerSizeClass.Maxi);
}
