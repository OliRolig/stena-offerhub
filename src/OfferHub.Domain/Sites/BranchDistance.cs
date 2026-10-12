namespace OfferHub.Domain.Sites;

/// <summary>The distance from a customer's pickup address to a branch.</summary>
/// <param name="Branch">The branch.</param>
/// <param name="DistanceKm">One-way driving distance in km, rounded to one decimal.</param>
/// <param name="IsEstimated">
/// True when no route was found and the distance is estimated from the straight-line distance.
/// </param>
public sealed record BranchDistance(Branch Branch, decimal DistanceKm, bool IsEstimated);
