using OfferHub.Domain.Pricing;
using OfferHub.Infrastructure.InMemory.Pricing;

namespace OfferHub.Infrastructure.InMemory.Tests.Pricing;

public class InMemoryPriceListRepositoryTests
{
    [Fact]
    public async Task GetAsync_UnknownNumber_ReturnsNull()
    {
        var repository = new InMemoryPriceListRepository([]);

        Assert.Null(await repository.GetAsync(100));
    }

    [Fact]
    public async Task SaveAsync_NewPriceList_CanBeRetrieved()
    {
        var repository = new InMemoryPriceListRepository([]);
        var priceList = new PriceList(100, "Standard");

        await repository.SaveAsync(priceList);

        Assert.Same(priceList, await repository.GetAsync(100));
    }

    [Fact]
    public async Task GetAllAsync_SeveralPriceLists_ReturnsThemOrderedByNumber()
    {
        var repository = new InMemoryPriceListRepository([new PriceList(300, "C"), new PriceList(15, "A"), new PriceList(100, "B")]);

        var all = await repository.GetAllAsync();

        Assert.Equal([15, 100, 300], all.Select(p => p.Number));
    }

    [Fact]
    public async Task GetVersionAsync_VersionOnAnyPriceList_ReturnsVersion()
    {
        var priceList = new PriceList(100, "Standard");
        var version = priceList.PublishVersion(new DateOnly(2026, 8, 1), []);
        var repository = new InMemoryPriceListRepository([new PriceList(15, "Small"), priceList]);

        Assert.Same(version, await repository.GetVersionAsync(version.Id));
        Assert.Null(await repository.GetVersionAsync(Guid.NewGuid()));
    }
}
