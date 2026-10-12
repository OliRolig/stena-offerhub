using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using OfferHub.Infrastructure.Adressevaelger;

namespace OfferHub.Infrastructure.Adressevaelger.Tests;

public class AdressevaelgerAddressSearchTests
{
    private static (AdressevaelgerAddressSearch Search, FakeHandler Handler) Create(HttpStatusCode status, string json)
    {
        var handler = new FakeHandler(status, json);
        var search = new AdressevaelgerAddressSearch(
            new HttpClient(handler), new AdressevaelgerToken("test-token"), NullLogger<AdressevaelgerAddressSearch>.Instance);
        return (search, handler);
    }

    [Fact]
    public async Task SearchAddressesAsync_HouseNumberHits_ReturnsSuggestions()
    {
        // Shortened response from the live API (Oct 2026).
        var (search, handler) = Create(HttpStatusCode.OK, """
            {"status":"ok","beskrivelse":"","fund":[
              {"type":"husnummer","id":"03bd6ec6-5641-49ce-a629-a43aa3570cd6","titel":"Plutovej 3, 8500 Grenaa","vejnavn":"Plutovej","husnummer":"3"},
              {"type":"navngivenvej","id":"e559dbe0-1ff0-4f08-98dd-cb4707ebeeac","titel":"Plutovej, 8500 Grenaa"}
            ]}
            """);

        var suggestions = await search.SearchAddressesAsync("Plutovej 3, 8500", "unused");

        var suggestion = Assert.Single(suggestions);
        Assert.Equal("03bd6ec6-5641-49ce-a629-a43aa3570cd6", suggestion.Id);
        Assert.Equal("Plutovej 3, 8500 Grenaa", suggestion.Text);
        Assert.Equal(
            "https://adressevaelger.dk/husnumre/soeg?tekst=Plutovej%203%2C%208500&token=test-token",
            handler.Request?.RequestUri?.AbsoluteUri);
    }

    [Fact]
    public async Task SearchAddressesAsync_LongInput_IsCutToApiLimit()
    {
        var (search, handler) = Create(HttpStatusCode.OK, """{"status":"ok","fund":[]}""");

        await search.SearchAddressesAsync(new string('a', 100), "unused");

        Assert.Contains($"tekst={new string('a', 73)}&", handler.Request?.RequestUri?.AbsoluteUri);
    }

    [Fact]
    public async Task SearchAddressesAsync_InvalidToken_ReturnsEmpty()
    {
        var (search, _) = Create(HttpStatusCode.BadRequest, "Ugyldigt token (forkert)");

        Assert.Empty(await search.SearchAddressesAsync("Plutovej", "unused"));
    }

    [Fact]
    public async Task ResolveAddressAsync_HouseNumber_ReturnsAddressPostalCodeAndPositionInDegrees()
    {
        // Shortened response from the live API (Oct 2026).
        var (search, handler) = Create(HttpStatusCode.OK, """
            {"status":"ok","husnummer":{
              "id_lokalid":"03bd6ec6-5641-49ce-a629-a43aa3570cd6","husnummertekst":"3",
              "adgangsadressebetegnelse":"Plutovej 3, 8500 Grenaa","vejnavn":"Plutovej",
              "adgangspunkt":{"geometri":{"type":"Point","crs":{"type":"name","properties":{"name":"EPSG:25832"}},
                "coordinates":[618893.82,6254535.57]},"koordinater":{"x":618893.82,"y":6254535.57}},
              "postnummer":{"navn":"Grenaa","postnr":"8500"}}}
            """);

        var address = await search.ResolveAddressAsync("03bd6ec6-5641-49ce-a629-a43aa3570cd6", "unused");

        Assert.NotNull(address);
        Assert.Equal("Plutovej 3, 8500 Grenaa", address.FormattedAddress);
        Assert.Equal(8500, address.PostalCode);
        Assert.Equal(56.420388, address.Location.Latitude, precision: 5);
        Assert.Equal(10.927447, address.Location.Longitude, precision: 5);
        Assert.Equal(
            "https://adressevaelger.dk/husnumre/03bd6ec6-5641-49ce-a629-a43aa3570cd6?token=test-token",
            handler.Request?.RequestUri?.AbsoluteUri);
    }

    [Fact]
    public async Task ResolveAddressAsync_UnexpectedCoordinateSystem_ReturnsNull()
    {
        var (search, _) = Create(HttpStatusCode.OK, """
            {"status":"ok","husnummer":{"adgangsadressebetegnelse":"Plutovej 3, 8500 Grenaa",
              "adgangspunkt":{"geometri":{"crs":{"properties":{"name":"EPSG:4326"}},"coordinates":[10.9,56.4]}}}}
            """);

        Assert.Null(await search.ResolveAddressAsync("x", "unused"));
    }

    [Fact]
    public async Task ResolveAddressAsync_StatusNotOk_ReturnsNull()
    {
        var (search, _) = Create(HttpStatusCode.OK, """{"status":"fejl","beskrivelse":"Ukendt id"}""");

        Assert.Null(await search.ResolveAddressAsync("x", "unused"));
    }

    private sealed class FakeHandler(HttpStatusCode status, string body) : HttpMessageHandler
    {
        public HttpRequestMessage? Request { get; private set; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Request = request;
            return Task.FromResult(new HttpResponseMessage(status) { Content = new StringContent(body, Encoding.UTF8, "application/json") });
        }
    }
}
