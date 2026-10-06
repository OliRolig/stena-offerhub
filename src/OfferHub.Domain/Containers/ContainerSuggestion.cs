namespace OfferHub.Domain.Containers;

/// <summary>A suggested container setup for one fraction.</summary>
/// <param name="Container">The suggested container size.</param>
/// <param name="Count">Number of containers placed at the customer.</param>
/// <param name="EmptyingsPerYear">
/// Expected emptyings per year: the fixed frequency, or how often the containers get full when emptied on demand.
/// </param>
/// <param name="AnnualVolumeLiters">The fraction's yearly volume, from weight and bulk density.</param>
/// <param name="FillShare">How full the containers are at each emptying (0-1).</param>
public sealed record ContainerSuggestion(
    ContainerType Container,
    int Count,
    int EmptyingsPerYear,
    decimal AnnualVolumeLiters,
    decimal FillShare);
