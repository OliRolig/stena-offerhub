namespace OfferHub.Domain.Transport;

/// <summary>
/// Stena's transport services and postal-code zones, and the rules for picking the right item number.
/// </summary>
public sealed class TransportTariff
{
    private readonly IReadOnlyList<TransportService> _services;
    private readonly IReadOnlyList<PostalCodeZoneRange> _zones;

    public TransportTariff(IEnumerable<TransportService> services, IEnumerable<PostalCodeZoneRange> zones)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(zones);

        _services = [.. services];
        _zones = [.. zones.OrderBy(z => z.FromPostalCode)];
    }

    public IReadOnlyList<TransportService> Services => _services;

    /// <summary>The services in a category, each name once, in catalogue order.</summary>
    public IReadOnlyList<string> GetServiceNames(TransportCategory category) =>
        [.. _services.Where(s => s.Category == category).Select(s => s.ServiceName).Distinct()];

    public IReadOnlyList<TransportService> GetVariants(TransportCategory category, string serviceName) =>
        [.. _services.Where(s => s.Category == category && s.ServiceName == serviceName)];

    public bool HasDistanceBands(TransportCategory category, string serviceName) =>
        GetVariants(category, serviceName).Any(s => s.DistanceKm is not null);

    public bool HasZones(TransportCategory category, string serviceName) =>
        GetVariants(category, serviceName).Any(s => s.Zone is not null);

    /// <summary>
    /// Picks the item number for a service. With distance bands, the smallest band that covers the distance is used
    /// (37 km gives "40 Km"); beyond the last band, the last band is used. With zones, the given zone is used.
    /// Returns null when the service is unknown, or the distance or zone it needs is missing or has no match.
    /// </summary>
    public TransportService? Select(TransportCategory category, string serviceName, decimal? distanceKm, int? zone)
    {
        var variants = GetVariants(category, serviceName);
        if (variants.Count == 0)
        {
            return null;
        }

        var bands = variants.Where(v => v.DistanceKm is not null).OrderBy(v => v.DistanceKm).ToList();
        if (bands.Count > 0)
        {
            return distanceKm is { } distance
                ? bands.FirstOrDefault(v => v.DistanceKm >= distance) ?? bands[^1]
                : null;
        }

        if (variants.Any(v => v.Zone is not null))
        {
            return zone is null ? null : variants.FirstOrDefault(v => v.Zone == zone);
        }

        return variants[0];
    }

    /// <summary>The zone of a postal code for the category, or null if the category has no zones or the code is unknown.</summary>
    public int? FindZone(TransportCategory category, int postalCode)
    {
        var range = _zones.LastOrDefault(z => z.FromPostalCode <= postalCode);
        if (range is null || postalCode > range.ToPostalCode)
        {
            return null;
        }

        return category switch
        {
            TransportCategory.LiftTruck => range.LiftTruckZone,
            TransportCategory.CompactorTruck => range.CompactorTruckZone,
            _ => null,
        };
    }
}
