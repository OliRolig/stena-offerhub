namespace OfferHub.Application.Maps;

/// <summary>An address suggested while the sales representative types.</summary>
/// <param name="Id">The map service's id for the address, passed to <see cref="IAddressSearch.ResolveAddressAsync"/>.</param>
/// <param name="Text">The address as shown in the list.</param>
public sealed record AddressSuggestion(string Id, string Text);
