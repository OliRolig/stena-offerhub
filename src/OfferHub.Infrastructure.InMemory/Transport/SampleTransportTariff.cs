using OfferHub.Domain.Transport;

namespace OfferHub.Infrastructure.InMemory.Transport;

/// <summary>
/// Sample transport tariff covering Stena's full transport catalogue (<see cref="TransportCatalogue"/>).
/// </summary>
/// <remarks>
/// The quotation workbook has no transport prices: the sales representative types them by hand. The prices here
/// are therefore estimated until Stena's real tariff is available. The distance-based estimate matches the
/// workbook example: "Ophaler FV byt/tøm - 10 Km" costs 900 and "Kran FV- fuldt læs - 60 Km" costs 1,800 per trip.
/// Item numbers, descriptions and zones are real.
/// </remarks>
public static class SampleTransportTariff
{
    /// <summary>Suggested customer price as a share above Stena's cost.</summary>
    private const decimal CustomerMarkup = 0.10m;

    /// <summary>Estimated cost per trip for distance-banded services: a fixed amount plus a price per km.</summary>
    private static readonly (string Prefix, decimal Fixed, decimal PerKm)[] _distanceRates =
    [
        ("Ophaler FV", 650m, 25m),
        ("Ophaler Træk", 850m, 30m),
        ("Kran FV", 900m, 15m),
        ("Kran Træk", 1_100m, 18m),
        ("Kran Grab", 1_000m, 20m),
    ];

    public static TransportTariff Create() =>
        new(TransportCatalogue.Entries.Select(ToService), PostalCodeZones.Ranges);

    private static TransportService ToService(TransportCatalogueEntry entry)
    {
        var cost = -EstimateCost(entry);
        // Rounded up, so small amounts still carry a markup.
        var customer = -(Math.Ceiling(Math.Abs(cost) * (1 + CustomerMarkup) / 10m) * 10m);
        return new TransportService(
            entry.ItemNumber, entry.Description, entry.Category, entry.ServiceName, entry.DistanceKm, entry.Zone, cost, customer);
    }

    /// <summary>Estimated cost per trip as a positive amount.</summary>
    private static decimal EstimateCost(TransportCatalogueEntry entry)
    {
        var zoneFactor = 1m + (((entry.Zone ?? 1) - 1) * 0.25m);
        var description = entry.Description;

        return entry.Category switch
        {
            TransportCategory.HaulerAndCrane when entry.DistanceKm is { } km =>
                _distanceRates.Where(r => description.StartsWith(r.Prefix, StringComparison.Ordinal))
                    .Select(r => r.Fixed + (r.PerKm * km))
                    .DefaultIfEmpty(900m + (20m * km))
                    .First(),
            TransportCategory.HaulerAndCrane when description.Contains("100", StringComparison.Ordinal) => 3_500m,
            TransportCategory.HaulerAndCrane => 600m,
            TransportCategory.CompactorTruck => RoundToTen(CompactorBase(description) * zoneFactor),
            TransportCategory.LiftTruck => RoundToTen(LiftBase(description) * zoneFactor),
            TransportCategory.SeparatorEmptying => SeparatorCost(description),
            _ => 500m,
        };
    }

    private static decimal CompactorBase(string description)
    {
        var baseCost = description switch
        {
            _ when description.Contains("240L", StringComparison.Ordinal) => 45m,
            _ when description.Contains("660L", StringComparison.Ordinal) => 70m,
            _ when description.Contains("1100L", StringComparison.Ordinal) => 90m,
            // 16m3 before 6m3, as "16m3" contains "6m3".
            _ when description.Contains("16m3", StringComparison.Ordinal) => 560m,
            _ when description.Contains("6m3", StringComparison.Ordinal) => 320m,
            _ when description.Contains("10m3", StringComparison.Ordinal) => 420m,
            _ when description.Contains("12m3", StringComparison.Ordinal) => 470m,
            _ => 450m,
        };

        // A following unit on the same stop ("efterf. enh.") costs less than the first.
        return description.Contains("efterf", StringComparison.OrdinalIgnoreCase) ? baseCost * 0.6m : baseCost;
    }

    private static decimal LiftBase(string description) => description switch
    {
        _ when description.StartsWith("Transport 1. enhed", StringComparison.Ordinal) => 650m,
        _ when description.StartsWith("Efterflg. enhed", StringComparison.Ordinal) => 220m,
        _ when description.Contains("120L DAKA", StringComparison.Ordinal) => 90m,
        _ when description.Contains("240L DAKA", StringComparison.Ordinal) => 130m,
        _ => 350m,
    };

    /// <summary>Oil separators, sand traps and grease separators cost more the larger they are.</summary>
    private static decimal SeparatorCost(string description) => description switch
    {
        _ when description.Contains('>') => 4_800m,
        _ when description.Contains("4000", StringComparison.Ordinal) => 4_200m,
        _ when description.Contains("3000", StringComparison.Ordinal) => 3_600m,
        _ when description.Contains("2000", StringComparison.Ordinal) => 3_000m,
        _ when description.Contains("1000", StringComparison.Ordinal) => 2_400m,
        _ when description.Contains("0-999", StringComparison.Ordinal) => 1_800m,
        _ => 300m,
    };

    private static decimal RoundToTen(decimal amount) => Math.Round(amount / 10m, MidpointRounding.AwayFromZero) * 10m;
}
