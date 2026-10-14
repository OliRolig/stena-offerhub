using Microsoft.Extensions.DependencyInjection;
using OfferHub.Application.Maps;

namespace OfferHub.Infrastructure.OpenRouteService;

public static class DependencyInjection
{
    /// <summary>Registers OpenRouteService as the <see cref="IRouteDistanceService"/>.</summary>
    public static IServiceCollection AddOpenRouteService(this IServiceCollection services, string apiKey)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(apiKey);

        services.AddHttpClient<IRouteDistanceService, OpenRouteServiceDistances>(client =>
        {
            client.DefaultRequestHeaders.Add("Authorization", apiKey);
            client.Timeout = TimeSpan.FromSeconds(10);
        });
        return services;
    }
}
