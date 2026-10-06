namespace OfferHub.Domain.Containers;

/// <summary>
/// Suggests containers for a fraction from its yearly weight, bulk density and pickup frequency.
/// Pure calculation, so it can run on every keystroke.
/// </summary>
public static class ContainerAdvisor
{
    /// <summary>Containers are never filled completely; plan with this share of the volume.</summary>
    public const decimal UsableShare = 0.8m;

    /// <summary>On demand, choose a container that is full at most this often (every other week).</summary>
    public const int MaxOnDemandEmptyingsPerYear = 26;

    /// <summary>Returns null when the weight or density is not known yet, or there are no containers.</summary>
    public static ContainerSuggestion? Suggest(
        decimal annualVolumeKg,
        decimal? densityKgPerLiter,
        PickupFrequency frequency,
        IReadOnlyList<ContainerType> containers)
    {
        ArgumentNullException.ThrowIfNull(containers);

        if (annualVolumeKg <= 0 || densityKgPerLiter is not > 0 || containers.Count == 0)
        {
            return null;
        }

        var bySize = containers.OrderBy(c => c.CapacityLiters).ToList();
        var annualLiters = annualVolumeKg / densityKgPerLiter.Value;
        return frequency.EmptyingsPerYear() is { } emptyings
            ? SuggestForFixedFrequency(annualLiters, emptyings, bySize)
            : SuggestForOnDemand(annualLiters, bySize);
    }

    /// <summary>
    /// The containers must hold what is collected between two emptyings. Chooses the setup with the lowest
    /// monthly rent, then fewer units, then the smallest size. Falls back to the largest size if no size
    /// fits within its unit limit.
    /// </summary>
    private static ContainerSuggestion SuggestForFixedFrequency(
        decimal annualLiters, int emptyingsPerYear, IReadOnlyList<ContainerType> bySize)
    {
        var litersPerEmptying = annualLiters / emptyingsPerYear;
        var options = bySize
            .Select(c => (Container: c, Count: UnitsNeeded(litersPerEmptying, c)))
            .ToList();
        var (container, count) = options
            .Where(o => o.Count <= o.Container.MaxUnits)
            .OrderBy(o => o.Count * Math.Abs(o.Container.CostPerMonth))
            .ThenBy(o => o.Count)
            .ThenBy(o => o.Container.CapacityLiters)
            .DefaultIfEmpty(options[^1])
            .First();

        return new ContainerSuggestion(
            container, count, emptyingsPerYear, annualLiters, litersPerEmptying / (count * container.CapacityLiters));
    }

    /// <summary>
    /// One container, emptied when full. Chooses the cheapest size that is not full more often than
    /// <see cref="MaxOnDemandEmptyingsPerYear"/>; the largest size if none is big enough.
    /// </summary>
    private static ContainerSuggestion SuggestForOnDemand(decimal annualLiters, IReadOnlyList<ContainerType> bySize)
    {
        var container = bySize
            .Where(c => UnitsNeeded(annualLiters, c) <= MaxOnDemandEmptyingsPerYear)
            .OrderBy(c => Math.Abs(c.CostPerMonth))
            .ThenBy(c => c.CapacityLiters)
            .FirstOrDefault() ?? bySize[^1];
        var emptyings = UnitsNeeded(annualLiters, container);

        return new ContainerSuggestion(
            container, 1, emptyings, annualLiters, annualLiters / emptyings / container.CapacityLiters);
    }

    /// <summary>How many usable container volumes the liters fill, at least one.</summary>
    private static int UnitsNeeded(decimal liters, ContainerType container) =>
        Math.Max(1, (int)Math.Ceiling(liters / (container.CapacityLiters * UsableShare)));
}
