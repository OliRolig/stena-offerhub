namespace OfferHub.Domain.Containers;

/// <summary>Container size classes, e.g. to limit suggestions to what there is room for at the customer.</summary>
public enum ContainerSizeClass
{
    /// <summary>Minicontainers on wheels, up to 1100 L.</summary>
    Mini,

    /// <summary>Midicontainers for compactor trucks, about 4.5 to 16 m³.</summary>
    Midi,

    /// <summary>Maxicontainers for hook-lift trucks, 15 m³ and up.</summary>
    Maxi,
}

public static class ContainerSizeClassExtensions
{
    private const decimal MiniMaxLiters = 1_100m;
    private const decimal MaxiMinLiters = 15_000m;

    /// <summary>
    /// The container's size class. Sizes overlap (Stena has a 16 m³ midi and a 15 m³ maxi), so a class set on the
    /// container wins; otherwise it is derived from the capacity.
    /// </summary>
    public static ContainerSizeClass GetSizeClass(this ContainerType container)
    {
        ArgumentNullException.ThrowIfNull(container);

        return container.SizeClass ?? container.CapacityLiters switch
        {
            <= MiniMaxLiters => ContainerSizeClass.Mini,
            < MaxiMinLiters => ContainerSizeClass.Midi,
            _ => ContainerSizeClass.Maxi,
        };
    }
}
