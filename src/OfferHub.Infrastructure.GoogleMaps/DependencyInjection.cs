using Microsoft.Extensions.DependencyInjection;
using OfferHub.Application.Maps;

namespace OfferHub.Infrastructure.GoogleMaps;

public static class DependencyInjection
{
    private const string ApiKeyHeader = "X-Goog-Api-Key";

    /// <summary>Registers Google Places API (New) as the <see cref="IAddressSearch"/>.</summary>
    public static IServiceCollection AddGoogleMapsAddressSearch(this IServiceCollection services, string apiKey)
    {
        AddClient(services, apiKey);
        services.AddTransient<IAddressSearch>(sp => sp.GetRequiredService<GoogleMapService>());
        return services;
    }

    /// <summary>Registers Google Routes API as the <see cref="IRouteDistanceService"/>.</summary>
    public static IServiceCollection AddGoogleMapsRoutes(this IServiceCollection services, string apiKey)
    {
        AddClient(services, apiKey);
        services.AddTransient<IRouteDistanceService>(sp => sp.GetRequiredService<GoogleMapService>());
        return services;
    }

    /// <summary>Registers the HTTP client once, even when Google is used for both address search and routes.</summary>
    private static void AddClient(IServiceCollection services, string apiKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);
        if (services.Any(d => d.ServiceType == typeof(GoogleMapService)))
        {
            return;
        }

        services.AddHttpClient<GoogleMapService>(client =>
        {
            client.DefaultRequestHeaders.Add(ApiKeyHeader, apiKey);
            client.Timeout = TimeSpan.FromSeconds(10);
        });
    }
}
