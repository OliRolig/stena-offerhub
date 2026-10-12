using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using OfferHub.Application.Maps;
using OfferHub.Domain.Sites;

namespace OfferHub.Infrastructure.Adressevaelger;

/// <summary>
/// <see cref="IAddressSearch"/> on Klimadatastyrelsen's Adressevælger, the free official replacement for DAWA's
/// autocomplete. Searches house numbers ("husnumre"), then looks up the chosen one for its position and postal code.
/// </summary>
/// <remarks>
/// Positions come in EPSG:25832 (UTM zone 32) and are converted to degrees. Failures are logged and reported as
/// "no result", so the sales representative can always continue by hand. The token is sent as a query parameter,
/// as the API requires; only the path is logged.
/// </remarks>
internal sealed class AdressevaelgerAddressSearch(HttpClient http, AdressevaelgerToken token, ILogger<AdressevaelgerAddressSearch> logger)
    : IAddressSearch
{
    internal const string BaseUrl = "https://adressevaelger.dk/";

    /// <summary>The API's limit on the search text.</summary>
    private const int MaxInputLength = 73;
    private const int MaxSuggestions = 8;
    private const string HouseNumberType = "husnummer";
    private const string UtmZone32 = "EPSG:25832";

    public bool IsAvailable => true;

    public async Task<IReadOnlyList<AddressSuggestion>> SearchAddressesAsync(
        string input, string sessionToken, CancellationToken cancellationToken = default)
    {
        var text = input?.Trim() ?? string.Empty;
        if (text.Length == 0)
        {
            return [];
        }

        if (text.Length > MaxInputLength)
        {
            text = text[..MaxInputLength];
        }

        var url = $"{BaseUrl}husnumre/soeg?tekst={Uri.EscapeDataString(text)}&token={Uri.EscapeDataString(token.Value)}";
        var response = await GetAsync<SearchResponse>(url, cancellationToken);
        return [.. (response?.Fund ?? [])
            .Where(f => f.Type == HouseNumberType && f.Id is not null && f.Titel is not null)
            .Take(MaxSuggestions)
            .Select(f => new AddressSuggestion(f.Id!, f.Titel!))];
    }

    public async Task<ResolvedAddress?> ResolveAddressAsync(
        string suggestionId, string sessionToken, CancellationToken cancellationToken = default)
    {
        var url = $"{BaseUrl}husnumre/{Uri.EscapeDataString(suggestionId)}?token={Uri.EscapeDataString(token.Value)}";
        var house = (await GetAsync<HouseNumberResponse>(url, cancellationToken))?.Husnummer;
        var geometry = house?.Adgangspunkt?.Geometri;
        if (house?.Adgangsadressebetegnelse is not { } address
            || geometry?.Coordinates is not [var easting, var northing]
            || geometry.Crs?.Properties?.Name != UtmZone32)
        {
            return null;
        }

        int? postalCode = int.TryParse(house.Postnummer?.Postnr, out var code) ? code : null;
        return new ResolvedAddress(address, postalCode, GeoPoint.FromUtm(easting, northing));
    }

    private async Task<T?> GetAsync<T>(string url, CancellationToken cancellationToken)
        where T : class, IAdressevaelgerResponse
    {
        var path = new Uri(url).GetLeftPart(UriPartial.Path);
        try
        {
            using var response = await http.GetAsync(url, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogWarning("Adressevælger request to {Url} failed with {Status}: {Error}", path, (int)response.StatusCode, error);
                return null;
            }

            var result = await response.Content.ReadFromJsonAsync<T>(cancellationToken);
            if (result?.Status != "ok")
            {
                logger.LogWarning("Adressevælger request to {Url} returned status {Status}", path, result?.Status);
                return null;
            }

            return result;
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException
            or TaskCanceledException { CancellationToken.IsCancellationRequested: false })
        {
            logger.LogWarning(ex, "Adressevælger request to {Url} failed", path);
            return null;
        }
    }

    private interface IAdressevaelgerResponse
    {
        string? Status { get; }
    }

    private sealed record SearchResponse(string? Status, IReadOnlyList<SearchHit>? Fund) : IAdressevaelgerResponse;

    private sealed record SearchHit(string? Type, string? Id, string? Titel);

    private sealed record HouseNumberResponse(string? Status, HouseNumber? Husnummer) : IAdressevaelgerResponse;

    private sealed record HouseNumber(string? Adgangsadressebetegnelse, AccessPoint? Adgangspunkt, PostalCode? Postnummer);

    private sealed record AccessPoint(Geometry? Geometri);

    private sealed record Geometry(IReadOnlyList<double>? Coordinates, Crs? Crs);

    private sealed record Crs(CrsProperties? Properties);

    private sealed record CrsProperties(string? Name);

    private sealed record PostalCode(string? Postnr);
}
