using OfferHub.Application.Maps;
using OfferHub.Domain.Sites;

namespace OfferHub.Application.Sites;

/// <summary>
/// Sales Representative use case: find how far the customer's pickup address is from each branch,
/// so the nearest branch can be suggested as the receiver and the distance does not have to be looked up.
/// </summary>
public sealed class BranchFinder(IBranchRepository branches, IRouteDistanceService routes)
{
    /// <summary>
    /// Assumed ratio between driving distance and straight-line distance in Denmark, used when no route is found.
    /// </summary>
    public const decimal RoadFactor = 1.3m;

    /// <summary>All branches with their driving distance from the pickup address, nearest first.</summary>
    public async Task<IReadOnlyList<BranchDistance>> FindDistancesAsync(GeoPoint pickupLocation, CancellationToken cancellationToken = default)
    {
        var all = await branches.GetAllAsync(cancellationToken);
        var driving = await routes.GetDrivingDistancesKmAsync(pickupLocation, [.. all.Select(b => b.Location)], cancellationToken);

        return [.. all
            .Select((branch, i) => i < driving.Count && driving[i] is { } km
                ? new BranchDistance(branch, Math.Round(km, 1), IsEstimated: false)
                : new BranchDistance(branch, Estimate(pickupLocation, branch.Location), IsEstimated: true))
            .OrderBy(d => d.DistanceKm)];
    }

    /// <summary>
    /// The driving distance from the pickup address to another destination, e.g. an external receiver; estimated from
    /// the straight line when no route is found.
    /// </summary>
    public async Task<DestinationDistance> FindDistanceAsync(GeoPoint pickupLocation, GeoPoint destination, CancellationToken cancellationToken = default)
    {
        var driving = await routes.GetDrivingDistancesKmAsync(pickupLocation, [destination], cancellationToken);
        return driving.Count > 0 && driving[0] is { } km
            ? new DestinationDistance(Math.Round(km, 1), IsEstimated: false)
            : new DestinationDistance(Estimate(pickupLocation, destination), IsEstimated: true);
    }

    private static decimal Estimate(GeoPoint from, GeoPoint to) =>
        Math.Round((decimal)from.StraightLineKmTo(to) * RoadFactor, 1);
}
