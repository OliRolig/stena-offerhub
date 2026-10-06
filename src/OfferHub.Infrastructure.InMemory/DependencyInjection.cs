using Microsoft.Extensions.DependencyInjection;
using OfferHub.Application.Containers;
using OfferHub.Application.Pricing;
using OfferHub.Infrastructure.InMemory.Containers;
using OfferHub.Infrastructure.InMemory.Pricing;

namespace OfferHub.Infrastructure.InMemory;

public static class DependencyInjection
{
    /// <summary>
    /// Registers the in-memory repositories (sample data) for the ports defined in OfferHub.Application.
    /// </summary>
    public static IServiceCollection AddInMemoryInfrastructure(this IServiceCollection services)
    {
        // Singleton: the in-memory data lives as long as the application.
        services.AddSingleton<IPriceListRepository>(_ => new InMemoryPriceListRepository(SamplePriceLists.Create()));
        services.AddSingleton<IContainerTypeRepository>(_ => new InMemoryContainerTypeRepository(SampleContainerTypes.Create()));
        return services;
    }
}
