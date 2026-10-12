namespace OfferHub.Domain.Containers;

/// <summary>A suggested container setup for one fraction.</summary>
/// <param name="Container">The suggested container size.</param>
/// <param name="Count">Number of containers placed at the customer.</param>
/// <param name="EmptyingsPerYear">
/// Expected emptyings per year: the fixed frequency, or how often the containers get full when emptied on demand.
/// </param>
/// <param name="AnnualVolumeLiters">The fraction's yearly volume, from weight and bulk density.</param>
/// <param name="FillShare">How full the containers are at each emptying (0-1).</param>
/// <param name="AnnualRent">Stena's yearly rent for the containers, as a positive amount.</param>
/// <param name="CostPerEmptying">
/// Stena's transport cost to empty one container, as a positive amount; null when transport is not part of the comparison.
/// </param>
/// <param name="IsWithinLimits">
/// False when no setup fits (too many units, too frequent emptyings or too heavy) and this is only the closest one.
/// </param>
public sealed record ContainerSuggestion(
    ContainerType Container,
    int Count,
    int EmptyingsPerYear,
    decimal AnnualVolumeLiters,
    decimal FillShare,
    decimal AnnualRent = 0m,
    decimal? CostPerEmptying = null,
    bool IsWithinLimits = true)
{
    /// <summary>Yearly transport cost: every container is emptied at every emptying.</summary>
    public decimal AnnualEmptyingCost => (CostPerEmptying ?? 0m) * EmptyingsPerYear * Count;

    /// <summary>Rent plus emptyings per year, the amount suggestions are compared on.</summary>
    public decimal AnnualTotalCost => AnnualRent + AnnualEmptyingCost;
}
