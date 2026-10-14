using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using OfferHub.Application.Maps;
using OfferHub.Domain.Sites;

namespace OfferHub.Infrastructure.GoogleMaps;

/// <summary>
/// <see cref="IAddressSearch"/> and <see cref="IRouteDistanceService"/> on Google Maps Platform: Places API (New) for address search and
/// Routes API (route matrix) for driving distances.
/// </summary>
/// <remarks>
/// Calls are made from the server, so the API key never reaches the browser. Failures are logged and reported as
/// "no result", so the sales representative can always continue by hand.
/// </remarks>
internal sealed class GoogleMapService(HttpClient http, ILogger<GoogleMapService> logger) : IAddressSearch, IRouteDistanceService
{
    internal const string AutocompleteUrl = "https://places.googleapis.com/v1/places:autocomplete";
    internal const string PlaceDetailsUrl = "https://places.googleapis.com/v1/places/";
    internal const string RouteMatrixUrl = "https://routes.googleapis.com/distanceMatrix/v2:computeRouteMatrix";

    private const string FieldMaskHeader = "X-Goog-FieldMask";
    private const decimal MetersPerKm = 1000m;

    public bool IsAvailable => true;

    public async Task<IReadOnlyList<AddressSuggestion>> SearchAddressesAsync(
        string input, string sessionToken, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return [];
        }

        var body = new AutocompleteRequest(input, ["dk"], "da", sessionToken);
        using var request = new HttpRequestMessage(HttpMethod.Post, AutocompleteUrl) { Content = JsonContent.Create(body) };
        request.Headers.Add(FieldMaskHeader, "suggestions.placePrediction.placeId,suggestions.placePrediction.text.text");

        var response = await SendAsync<AutocompleteResponse>(request, cancellationToken);
        return [.. (response?.Suggestions ?? [])
            .Select(s => s.PlacePrediction)
            .OfType<PlacePrediction>()
            .Where(p => p.PlaceId is not null && p.Text?.Text is not null)
            .Select(p => new AddressSuggestion(p.PlaceId!, p.Text!.Text!))];
    }

    public async Task<ResolvedAddress?> ResolveAddressAsync(
        string suggestionId, string sessionToken, CancellationToken cancellationToken = default)
    {
        var url = $"{PlaceDetailsUrl}{Uri.EscapeDataString(suggestionId)}"
            + $"?languageCode=da&sessionToken={Uri.EscapeDataString(sessionToken)}";
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add(FieldMaskHeader, "formattedAddress,location,addressComponents");

        var place = await SendAsync<PlaceDetails>(request, cancellationToken);
        if (place?.Location is not { } location || place.FormattedAddress is null)
        {
            return null;
        }

        var postalCodeText = place.AddressComponents?
            .FirstOrDefault(c => c.Types?.Contains("postal_code") == true)?.LongText;
        int? postalCode = int.TryParse(postalCodeText, NumberStyles.None, CultureInfo.InvariantCulture, out var code) ? code : null;

        return new ResolvedAddress(place.FormattedAddress, postalCode, new GeoPoint(location.Latitude, location.Longitude));
    }

    public async Task<IReadOnlyList<decimal?>> GetDrivingDistancesKmAsync(
        GeoPoint origin, IReadOnlyList<GeoPoint> destinations, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destinations);
        if (destinations.Count == 0)
        {
            return [];
        }

        var body = new RouteMatrixRequest(
            [new RouteMatrixWaypoint(Waypoint.At(origin))],
            [.. destinations.Select(d => new RouteMatrixWaypoint(Waypoint.At(d)))],
            "DRIVE");
        using var request = new HttpRequestMessage(HttpMethod.Post, RouteMatrixUrl) { Content = JsonContent.Create(body) };
        request.Headers.Add(FieldMaskHeader, "originIndex,destinationIndex,distanceMeters,condition");

        var elements = await SendAsync<List<RouteMatrixElement>>(request, cancellationToken);
        if (elements is null)
        {
            return [];
        }

        var distances = new decimal?[destinations.Count];
        foreach (var element in elements)
        {
            // Index 0 is left out of the JSON (proto3 default), which deserializes to 0 as intended.
            if (element.Condition == "ROUTE_EXISTS" && element.DistanceMeters is { } meters
                && element.DestinationIndex >= 0 && element.DestinationIndex < distances.Length)
            {
                distances[element.DestinationIndex] = meters / MetersPerKm;
            }
        }

        return distances;
    }

    private async Task<T?> SendAsync<T>(HttpRequestMessage request, CancellationToken cancellationToken)
        where T : class
    {
        try
        {
            using var response = await http.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogWarning("Google Maps request to {Url} failed with {Status}: {Error}",
                    request.RequestUri?.GetLeftPart(UriPartial.Path), (int)response.StatusCode, error);
                return null;
            }

            return await response.Content.ReadFromJsonAsync<T>(cancellationToken);
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException
            or TaskCanceledException { CancellationToken.IsCancellationRequested: false })
        {
            logger.LogWarning(ex, "Google Maps request to {Url} failed", request.RequestUri?.GetLeftPart(UriPartial.Path));
            return null;
        }
    }

    private sealed record AutocompleteRequest(
        string Input, IReadOnlyList<string> IncludedRegionCodes, string LanguageCode, string SessionToken);

    private sealed record AutocompleteResponse(IReadOnlyList<Suggestion>? Suggestions);

    private sealed record Suggestion(PlacePrediction? PlacePrediction);

    private sealed record PlacePrediction(string? PlaceId, FormattableText? Text);

    private sealed record FormattableText(string? Text);

    private sealed record PlaceDetails(string? FormattedAddress, LatLng? Location, IReadOnlyList<AddressComponent>? AddressComponents);

    private sealed record AddressComponent(string? LongText, IReadOnlyList<string>? Types);

    private sealed record LatLng(double Latitude, double Longitude);

    private sealed record RouteMatrixRequest(
        IReadOnlyList<RouteMatrixWaypoint> Origins, IReadOnlyList<RouteMatrixWaypoint> Destinations, string TravelMode);

    private sealed record RouteMatrixWaypoint(Waypoint Waypoint);

    private sealed record Waypoint(Location Location)
    {
        public static Waypoint At(GeoPoint point) => new(new Location(new LatLng(point.Latitude, point.Longitude)));
    }

    private sealed record Location([property: JsonPropertyName("latLng")] LatLng LatLng);

    private sealed record RouteMatrixElement(int OriginIndex, int DestinationIndex, int? DistanceMeters, string? Condition);
}
