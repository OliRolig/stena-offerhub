using Microsoft.Extensions.DependencyInjection;
using OfferHub.Application.Pricing;
using OfferHub.Application.Quotations;
using OfferHub.Application.Sites;

namespace OfferHub.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<PriceListAdministration>();
        services.AddScoped<PriceLookup>();
        services.AddScoped<QuotationDraftPricing>();
        services.AddScoped<BranchFinder>();
        return services;
    }
}
