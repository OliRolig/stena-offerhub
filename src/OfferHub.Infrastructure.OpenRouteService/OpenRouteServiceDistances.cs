using System.Net.Http.Json;
using Microsoft.Extensions.Logging;
using OfferHub.Application.Maps;
using OfferHub.Domain.Sites;

namespace OfferHub.Infrastructure.OpenRouteService;

/// <summary>
/// <see cref="IRouteDistanceService"/> on OpenRouteService (OpenStreetMap data), whose free plan needs no payment card.
/// One matrix request covers all branches.
/// </summary>
/// <remarks>Failures are logged and reported as "no distances", so <c>BranchFinder</c> falls back to estimates.</remarks>
internal sealed class OpenRouteServiceDistances(HttpClient http, ILogger<OpenRouteServiceDistances> logger) : IRouteDistanceService
{
    internal const string MatrixUrl = "https://api.openrouteservice.org/v2/matrix/driving-car";

    public async Task<IReadOnlyList<decimal?>> GetDrivingDistancesKmAsync(
        GeoPoint origin, IReadOnlyList<GeoPoint> destinations, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(destinations);
        if (destinations.Count == 0)
        {
            return [];
        }

        // Location 0 is the origin; OpenRouteService takes [longitude, latitude].
        var body = new MatrixRequest(
            [[origin.Longitude, origin.Latitude], .. destinations.Select(d => new[] { d.Longitude, d.Latitude })],
            Sources: [0],
            Destinations: [.. Enumerable.Range(1, destinations.Count)],
            Metrics: ["distance"],
            Units: "km");

        try
        {
            using var response = await http.PostAsJsonAsync(MatrixUrl, body, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                var error = await response.Content.ReadAsStringAsync(cancellationToken);
                logger.LogWarning("OpenRouteService matrix request failed with {Status}: {Error}", (int)response.StatusCode, error);
                return [];
            }

            var result = await response.Content.ReadFromJsonAsync<MatrixResponse>(cancellationToken);
            if (result?.Distances is not [var fromOrigin, ..] || fromOrigin.Count != destinations.Count)
            {
                logger.LogWarning("OpenRouteService matrix response had no distances for {Count} destinations", destinations.Count);
                return [];
            }

            // Unreachable destinations are null.
            return [.. fromOrigin.Select(km => km is { } d ? (decimal?)d : null)];
        }
        catch (Exception ex) when (ex is HttpRequestException or System.Text.Json.JsonException
            or TaskCanceledException { CancellationToken.IsCancellationRequested: false })
        {
            logger.LogWarning(ex, "OpenRouteService matrix request failed");
            return [];
        }
    }

    private sealed record MatrixRequest(
        IReadOnlyList<double[]> Locations,
        IReadOnlyList<int> Sources,
        IReadOnlyList<int> Destinations,
        IReadOnlyList<string> Metrics,
        string Units);

    private sealed record MatrixResponse(IReadOnlyList<IReadOnlyList<double?>>? Distances);
}
