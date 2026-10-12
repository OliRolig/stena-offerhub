using OfferHub.Domain.Sites;

namespace OfferHub.Application.Maps;

/// <summary>Used when no address search is configured: no suggestions, so the address is typed by hand.</summary>
public sealed class UnavailableAddressSearch : IAddressSearch
{
    public bool IsAvailable => false;

    public Task<IReadOnlyList<AddressSuggestion>> SearchAddressesAsync(string input, string sessionToken, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<AddressSuggestion>>([]);

    public Task<ResolvedAddress?> ResolveAddressAsync(string suggestionId, string sessionToken, CancellationToken cancellationToken = default) =>
        Task.FromResult<ResolvedAddress?>(null);
}

/// <summary>
/// Used when no route service is configured: no driving distances, so <see cref="Sites.BranchFinder"/> estimates them
/// from the straight-line distance.
/// </summary>
public sealed class UnavailableRouteDistanceService : IRouteDistanceService
{
    public Task<IReadOnlyList<decimal?>> GetDrivingDistancesKmAsync(
        GeoPoint origin, IReadOnlyList<GeoPoint> destinations, CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<decimal?>>([]);
}
