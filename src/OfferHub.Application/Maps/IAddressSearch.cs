namespace OfferHub.Application.Maps;

/// <summary>
/// Port for searching Danish addresses while typing, e.g. Klimadatastyrelsen's Adressevælger or Google Places.
/// </summary>
public interface IAddressSearch
{
    /// <summary>False when no address search is configured; the address is then typed by hand.</summary>
    bool IsAvailable { get; }

    /// <summary>Danish addresses matching what has been typed so far.</summary>
    /// <param name="input">The text typed in the address field.</param>
    /// <param name="sessionToken">Groups the searches and the final <see cref="ResolveAddressAsync"/> into one session, if the service uses sessions.</param>
    /// <param name="cancellationToken">Cancels the search, e.g. when the user types on.</param>
    Task<IReadOnlyList<AddressSuggestion>> SearchAddressesAsync(string input, string sessionToken, CancellationToken cancellationToken = default);

    /// <summary>The full address and position of a suggestion, or null if it cannot be found.</summary>
    Task<ResolvedAddress?> ResolveAddressAsync(string suggestionId, string sessionToken, CancellationToken cancellationToken = default);
}
