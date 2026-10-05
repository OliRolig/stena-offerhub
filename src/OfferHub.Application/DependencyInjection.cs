using Microsoft.Extensions.DependencyInjection;
using OfferHub.Application.Pricing;
using OfferHub.Application.Quotations;

namespace OfferHub.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<PriceListAdministration>();
        services.AddScoped<PriceLookup>();
        services.AddScoped<QuotationDraftPricing>();
        return services;
    }
}
