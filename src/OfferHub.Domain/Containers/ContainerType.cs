namespace OfferHub.Domain.Containers;

/// <summary>A container size Stena rents out, e.g. a 660 L minicontainer.</summary>
/// <param name="ItemNumber">Stena's rental item number.</param>
/// <param name="Name">Danish display name.</param>
/// <param name="CapacityLiters">Volume of one container.</param>
/// <param name="MaxUnits">The most units of this size it makes sense to place at one customer.</param>
/// <param name="CostPerMonth">
/// Stena's rental cost per container per month, negative as in the quotation workbook.
/// </param>
/// <param name="MaxLoadKg">The most weight one container may hold, or null if there is no known limit.</param>
/// <param name="SizeClass">Mini, midi or maxi; when null it is derived from the capacity.</param>
public sealed record ContainerType(
    string ItemNumber,
    string Name,
    decimal CapacityLiters,
    int MaxUnits,
    decimal CostPerMonth,
    decimal? MaxLoadKg = null,
    ContainerSizeClass? SizeClass = null);
