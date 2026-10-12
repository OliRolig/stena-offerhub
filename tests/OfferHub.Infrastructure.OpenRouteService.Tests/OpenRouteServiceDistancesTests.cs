using System.Net;
using System.Text;
using Microsoft.Extensions.Logging.Abstractions;
using OfferHub.Domain.Sites;
using OfferHub.Infrastructure.OpenRouteService;

namespace OfferHub.Infrastructure.OpenRouteService.Tests;

public class OpenRouteServiceDistancesTests
{
    private static readonly GeoPoint _customer = new(56.41, 10.88);

    private static (OpenRouteServiceDistances Service, FakeHandler Handler) Create(HttpStatusCode status, string json)
    {
        var handler = new FakeHandler(status, json);
        return (new OpenRouteServiceDistances(new HttpClient(handler), NullLogger<OpenRouteServiceDistances>.Instance), handler);
    }

    [Fact]
    public async Task GetDrivingDistancesKmAsync_Matrix_ReturnsDistancesWithNullForUnreachable()
    {
        var (service, _) = Create(HttpStatusCode.OK, """
            { "distances": [[4.31, null, 61.24]], "destinations": [], "sources": [], "metadata": {} }
            """);

        var distances = await service.GetDrivingDistancesKmAsync(_customer, [new(56.42, 10.93), new(55.0, 15.0), new(56.46, 10.06)]);

        Assert.Equal([4.31m, null, 61.24m], distances);
    }

    [Fact]
    public async Task GetDrivingDistancesKmAsync_Request_SendsLonLatWithOriginAsOnlySource()
    {
        var (service, handler) = Create(HttpStatusCode.OK, """{ "distances": [[1.0, 2.0]] }""");

        await service.GetDrivingDistancesKmAsync(_customer, [new(56.42, 10.93), new(56.46, 10.06)]);

        Assert.Equal(OpenRouteServiceDistances.MatrixUrl, handler.Request?.RequestUri?.ToString());
        Assert.Contains("\"locations\":[[10.88,56.41],[10.93,56.42],[10.06,56.46]]", handler.Body);
        Assert.Contains("\"sources\":[0]", handler.Body);
        Assert.Contains("\"destinations\":[1,2]", handler.Body);
        Assert.Contains("\"metrics\":[\"distance\"]", handler.Body);
        Assert.Contains("\"units\":\"km\"", handler.Body);
    }

    [Fact]
    public async Task GetDrivingDistancesKmAsync_AccessDenied_ReturnsEmpty()
    {
        // Response from the live API for an invalid key (Oct 2026).
        var (service, _) = Create(HttpStatusCode.Forbidden, """{ "error": "Access to this API has been disallowed" }""");

        Assert.Empty(await service.GetDrivingDistancesKmAsync(_customer, [new(56.42, 10.93)]));
    }

    [Fact]
    public async Task GetDrivingDistancesKmAsync_WrongNumberOfDistances_ReturnsEmpty()
    {
        var (service, _) = Create(HttpStatusCode.OK, """{ "distances": [[1.0]] }""");

        Assert.Empty(await service.GetDrivingDistancesKmAsync(_customer, [new(56.42, 10.93), new(56.46, 10.06)]));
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
