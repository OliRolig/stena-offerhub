using OfferHub.Domain.Sites;

namespace OfferHub.Application.Maps;

/// <summary>A selected address with its position.</summary>
/// <param name="FormattedAddress">The full address, e.g. "Plutovej 3, 8500 Grenaa, Danmark".</param>
/// <param name="PostalCode">Danish postal code, or null if the address has none.</param>
/// <param name="Location">Position of the address.</param>
public sealed record ResolvedAddress(string FormattedAddress, int? PostalCode, GeoPoint Location);
