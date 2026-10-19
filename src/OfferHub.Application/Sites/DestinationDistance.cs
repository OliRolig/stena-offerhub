namespace OfferHub.Application.Sites;

/// <summary>The distance from the pickup address to a destination.</summary>
/// <param name="DistanceKm">One-way driving distance in km, rounded to one decimal.</param>
/// <param name="IsEstimated">True when no route was found and the distance is estimated from the straight line.</param>
public sealed record DestinationDistance(decimal DistanceKm, bool IsEstimated);
