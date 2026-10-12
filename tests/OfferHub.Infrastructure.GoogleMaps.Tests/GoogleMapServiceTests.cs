using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using OfferHub.Domain.Sites;
using OfferHub.Infrastructure.GoogleMaps;

namespace OfferHub.Infrastructure.GoogleMaps.Tests;

public class GoogleMapServiceTests
{
    private static readonly GeoPoint _customer = new(56.40, 10.90);

    private static (GoogleMapService Service, FakeHandler Handler) Create(HttpStatusCode status, string json)
    {
        var handler = new FakeHandler(status, json);
        return (new GoogleMapService(new HttpClient(handler), NullLogger<GoogleMapService>.Instance), handler);
    }

    [Fact]
    public async Task GetDrivingDistancesKmAsync_IndexZeroOmitted_MapsDistancesToDestinationOrder()
    {
        // Google leaves out zero-valued fields, so the first destination has no destinationIndex.
        var (service, _) = Create(HttpStatusCode.OK, """
            [
              { "destinationIndex": 2, "distanceMeters": 61250, "condition": "ROUTE_EXISTS" },
              { "distanceMeters": 12300, "condition": "ROUTE_EXISTS" },
              { "destinationIndex": 1, "condition": "ROUTE_NOT_FOUND" }
            ]
            """);

        var distances = await service.GetDrivingDistancesKmAsync(_customer, [new(56.4, 10.9), new(55.0, 12.0), new(56.5, 10.0)]);

        Assert.Equal([12.3m, null, 61.25m], distances);
    }

    [Fact]
    public async Task GetDrivingDistancesKmAsync_RequestFails_ReturnsEmpty()
    {
        var (service, _) = Create(HttpStatusCode.Forbidden, """{ "error": { "message": "API key not valid" } }""");

        Assert.Empty(await service.GetDrivingDistancesKmAsync(_customer, [new(56.4, 10.9)]));
    }

    [Fact]
    public async Task GetDrivingDistancesKmAsync_Request_SendsLatLngAndFieldMask()
    {
        var (service, handler) = Create(HttpStatusCode.OK, "[]");

        await service.GetDrivingDistancesKmAsync(_customer, [new(56.419178, 10.926612)]);

        Assert.Equal(GoogleMapService.RouteMatrixUrl, handler.Request?.RequestUri?.ToString());
        Assert.Contains("distanceMeters", handler.Request?.Headers.GetValues("X-Goog-FieldMask").Single());
        Assert.Contains("\"latLng\":{\"latitude\":56.419178,\"longitude\":10.926612}", handler.Body);
        Assert.Contains("\"travelMode\":\"DRIVE\"", handler.Body);
    }

    [Fact]
    public async Task SearchAddressesAsync_PlacePredictions_ReturnsSuggestions()
    {
        var (service, handler) = Create(HttpStatusCode.OK, """
            {
              "suggestions": [
                { "placePrediction": { "placeId": "abc", "text": { "text": "Plutovej 3, 8500 Grenaa, Danmark" } } },
                { "queryPrediction": { "text": { "text": "Plutovej" } } }
              ]
            }
            """);

        var suggestions = await service.SearchAddressesAsync("Plutovej 3", "session-1");

        var suggestion = Assert.Single(suggestions);
        Assert.Equal("abc", suggestion.Id);
        Assert.Equal("Plutovej 3, 8500 Grenaa, Danmark", suggestion.Text);
        Assert.Contains("\"includedRegionCodes\":[\"dk\"]", handler.Body);
        Assert.Contains("\"sessionToken\":\"session-1\"", handler.Body);
    }

    [Fact]
    public async Task ResolveAddressAsync_PlaceDetails_ReturnsAddressPostalCodeAndLocation()
    {
        var (service, handler) = Create(HttpStatusCode.OK, """
            {
              "formattedAddress": "Plutovej 3, 8500 Grenaa, Danmark",
              "location": { "latitude": 56.419178, "longitude": 10.926612 },
              "addressComponents": [
                { "longText": "3", "types": ["street_number"] },
                { "longText": "8500", "types": ["postal_code"] }
              ]
            }
            """);

        var address = await service.ResolveAddressAsync("abc", "session-1");

        Assert.NotNull(address);
        Assert.Equal("Plutovej 3, 8500 Grenaa, Danmark", address.FormattedAddress);
        Assert.Equal(8500, address.PostalCode);
        Assert.Equal(new GeoPoint(56.419178, 10.926612), address.Location);
        Assert.Equal("https://places.googleapis.com/v1/places/abc?languageCode=da&sessionToken=session-1", handler.Request?.RequestUri?.ToString());
    }

    [Fact]
    public async Task ResolveAddressAsync_NoLocation_ReturnsNull()
    {
        var (service, _) = Create(HttpStatusCode.OK, """{ "formattedAddress": "Danmark" }""");

        Assert.Null(await service.ResolveAddressAsync("abc", "session-1"));
    }

    private sealed class FakeHandler(HttpStatusCode status, string json) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        public string Body { get; private set; } = string.Empty;

        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            Body = request.Content is null ? string.Empty : await request.Content.ReadAsStringAsync(cancellationToken);
            return new HttpResponseMessage(status) { Content = new StringContent(json, Encoding.UTF8, "application/json") };
        }
    }
}
