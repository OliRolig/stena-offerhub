using OfferHub.Application.Pricing;
using OfferHub.Domain.Pricing;

namespace OfferHub.Application.Tests.Pricing;

public class PriceListAdministrationTests
{
    private static FractionPrice Cardboard() =>
        new("F-100", "Cardboard", 0.8m, 0.7m, new Dictionary<CustomerSegment, decimal> { [CustomerSegment.A] = 0.6m });

    [Fact]
    public async Task CreatePriceListAsync_NewNumber_SavesPriceList()
    {
        var repository = new FakePriceListRepository();
        var administration = new PriceListAdministration(repository);

        await administration.CreatePriceListAsync(100, "Standard");

        Assert.NotNull(await repository.GetAsync(100));
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public async Task CreatePriceListAsync_ExistingNumber_ThrowsInvalidOperationException()
    {
        var repository = new FakePriceListRepository(new PriceList(100, "Standard"));
        var administration = new PriceListAdministration(repository);

        await Assert.ThrowsAsync<InvalidOperationException>(() => administration.CreatePriceListAsync(100, "Duplicate"));
        Assert.Equal(0, repository.SaveCount);
    }

    [Fact]
    public async Task PublishVersionAsync_ExistingPriceList_AddsAndSavesVersion()
    {
        var repository = new FakePriceListRepository(new PriceList(100, "Standard"));
        var administration = new PriceListAdministration(repository);

        var version = await administration.PublishVersionAsync(100, new DateOnly(2026, 8, 1), [Cardboard()]);

        Assert.Same(version, await repository.GetVersionAsync(version.Id));
        Assert.Equal(1, repository.SaveCount);
    }

    [Fact]
    public async Task PublishVersionAsync_UnknownPriceList_ThrowsInvalidOperationException()
    {
        var administration = new PriceListAdministration(new FakePriceListRepository());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            administration.PublishVersionAsync(100, new DateOnly(2026, 8, 1), [Cardboard()]));
    }
}
