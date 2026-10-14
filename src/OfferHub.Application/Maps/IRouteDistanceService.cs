using OfferHub.Domain.Sites;

namespace OfferHub.Application.Maps;

/// <summary>
/// Port for driving distances, e.g. OpenRouteService or Google Routes.
/// </summary>
public interface IRouteDistanceService
{
    /// <summary>
    /// One-way driving distance in km from the origin to each destination, in the same order. An item is null when
    /// no route was found. Returns an empty list if the service is not configured or could not be reached.
    /// </summary>
    Task<IReadOnlyList<decimal?>> GetDrivingDistancesKmAsync(
        GeoPoint origin, IReadOnlyList<GeoPoint> destinations, CancellationToken cancellationToken = default);
}
