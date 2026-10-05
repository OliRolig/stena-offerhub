using Microsoft.Extensions.DependencyInjection;

namespace OfferHub.Infrastructure.InMemory;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the in-memory repositories (fictitious data) for the ports defined in OfferHub.Application.
    /// </summary>
    public static IServiceCollection AddInMemoryInfrastructure(this IServiceCollection services)
    {
        return services;
    }
}
