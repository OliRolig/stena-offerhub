using Microsoft.Extensions.DependencyInjection;
using OfferHub.Application.Pricing;
using OfferHub.Application.Quotations;

namespace OfferHub.Application.Tests;

public class DependencyInjectionTests
{
    [Fact]
    public void AddApplication_WithRepository_ResolvesUseCases()
    {
        var services = new ServiceCollection();
        services.AddSingleton<IPriceListRepository>(new FakePriceListRepository());
        services.AddSingleton<IQuotationRepository>(new FakeQuotationRepository());
        services.AddSingleton<IQuotationPdfRenderer>(new FakePdfRenderer());
        services.AddSingleton<IQuotationPdfStore>(new FakePdfStore());

        services.AddApplication();

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        Assert.NotNull(scope.ServiceProvider.GetService<PriceListAdministration>());
        Assert.NotNull(scope.ServiceProvider.GetService<PriceLookup>());
        Assert.NotNull(scope.ServiceProvider.GetService<QuotationArchive>());
    }
}
