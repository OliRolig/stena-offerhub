namespace OfferHub.Domain.Containers;

/// <summary>
/// Suggests containers for a fraction from its yearly weight, bulk density and pickup frequency.
/// Pure calculation, so it can run on every keystroke.
/// </summary>
/// <remarks>
/// Setups are compared on the yearly cost of rent plus emptyings, because the emptyings usually cost far more than
/// the rent: a small container is cheap to rent but needs many trips, a large one needs few trips but may stand
/// half empty. Without emptying costs, only the rent is compared.
/// </remarks>
public static class ContainerAdvisor
{
    /// <summary>Containers are never filled completely; plan with this share of the volume.</summary>
    public const decimal UsableShare = 0.8m;

    /// <summary>On demand, choose a container that is full at most this often (every other week).</summary>
    public const int MaxOnDemandEmptyingsPerYear = 26;

    private const int MonthsPerYear = 12;

    /// <summary>The best setup, or null when the weight or density is not known yet, or there are no containers.</summary>
    /// <param name="annualVolumeKg">The fraction's yearly weight.</param>
    /// <param name="densityKgPerLiter">Bulk density of the fraction.</param>
    /// <param name="frequency">How often the containers are emptied.</param>
    /// <param name="containers">The container sizes to choose from.</param>
    /// <param name="costPerEmptying">
    /// Transport cost to empty one container of a size (positive), or null if the size cannot be emptied with a
    /// standard service; such sizes are then not suggested. Leave out to compare rent only.
    /// </param>
    public static ContainerSuggestion? Suggest(
        decimal annualVolumeKg,
        decimal? densityKgPerLiter,
        PickupFrequency frequency,
        IReadOnlyList<ContainerType> containers,
        Func<ContainerType, decimal?>? costPerEmptying = null) =>
        Rank(annualVolumeKg, densityKgPerLiter, frequency, containers, costPerEmptying).FirstOrDefault();

    /// <summary>
    /// All setups that fit, best (cheapest per year) first, at most one per container size. When nothing fits, the
    /// largest size that can be emptied is returned alone, marked as not within limits, so there is always something
    /// to start from.
    /// </summary>
    public static IReadOnlyList<ContainerSuggestion> Rank(
        decimal annualVolumeKg,
        decimal? densityKgPerLiter,
        PickupFrequency frequency,
        IReadOnlyList<ContainerType> containers,
        Func<ContainerType, decimal?>? costPerEmptying = null)
    {
        ArgumentNullException.ThrowIfNull(containers);

        if (annualVolumeKg <= 0 || densityKgPerLiter is not > 0 || containers.Count == 0)
        {
            return [];
        }

        var density = densityKgPerLiter.Value;
        var annualLiters = annualVolumeKg / density;
        var fixedEmptyings = frequency.EmptyingsPerYear();

        // Sizes that cannot be emptied are left out when transport is part of the comparison.
        var candidates = containers
            .Select(c => (Container: c, Trip: costPerEmptying?.Invoke(c)))
            .Where(c => costPerEmptying is null || c.Trip is not null)
            .OrderBy(c => c.Container.CapacityLiters)
            .ToList();
        if (candidates.Count == 0)
        {
            return [];
        }

        var setups = candidates
            .Select(c => fixedEmptyings is { } emptyings
                ? ForFixedFrequency(c.Container, c.Trip, annualLiters, emptyings)
                : ForOnDemand(c.Container, c.Trip, annualLiters))
            .ToList();

        var fitting = setups
            .Where(s => s.Count <= s.Container.MaxUnits)
            .Where(s => frequency != PickupFrequency.OnDemand || s.EmptyingsPerYear <= MaxOnDemandEmptyingsPerYear)
            .Where(s => s.Container.MaxLoadKg is not { } maxKg || LoadPerContainerKg(s, density) <= maxKg)
            .OrderBy(s => costPerEmptying is null ? s.AnnualRent : s.AnnualTotalCost)
            .ThenBy(s => s.Count)
            .ThenBy(s => s.Container.CapacityLiters)
            .ToList();

        return fitting.Count > 0 ? fitting : [setups[^1] with { IsWithinLimits = false }];
    }

    /// <summary>The containers must hold what is collected between two emptyings.</summary>
    private static ContainerSuggestion ForFixedFrequency(ContainerType container, decimal? trip, decimal annualLiters, int emptyingsPerYear)
    {
        var litersPerEmptying = annualLiters / emptyingsPerYear;
        var count = UnitsNeeded(litersPerEmptying, container);
        return new ContainerSuggestion(
            container, count, emptyingsPerYear, annualLiters, litersPerEmptying / (count * container.CapacityLiters),
            AnnualRent(container, count), trip);
    }

    /// <summary>One container, emptied when full.</summary>
    private static ContainerSuggestion ForOnDemand(ContainerType container, decimal? trip, decimal annualLiters)
    {
        var emptyings = UnitsNeeded(annualLiters, container);
        return new ContainerSuggestion(
            container, 1, emptyings, annualLiters, annualLiters / emptyings / container.CapacityLiters,
            AnnualRent(container, 1), trip);
    }

    private static decimal LoadPerContainerKg(ContainerSuggestion setup, decimal density) =>
        setup.FillShare * setup.Container.CapacityLiters * density;

    private static decimal AnnualRent(ContainerType container, int count) =>
        Math.Abs(container.CostPerMonth) * MonthsPerYear * count;

    /// <summary>How many usable container volumes the liters fill, at least one.</summary>
    private static int UnitsNeeded(decimal liters, ContainerType container) =>
        Math.Max(1, (int)Math.Ceiling(liters / (container.CapacityLiters * UsableShare)));
}
