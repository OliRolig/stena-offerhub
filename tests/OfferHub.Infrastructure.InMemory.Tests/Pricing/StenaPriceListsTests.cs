using OfferHub.Domain.Pricing;
using OfferHub.Infrastructure.InMemory.Pricing;

namespace OfferHub.Infrastructure.InMemory.Tests.Pricing;

public class StenaPriceListsTests
{
    private static readonly PriceListVersion _version = Assert.Single(Assert.Single(StenaPriceLists.Create()).Versions);

    [Fact]
    public void Create_Always_PublishesOneListUsedWhenCustomerHasNoPriceList()
    {
        var priceList = Assert.Single(StenaPriceLists.Create());

        Assert.Equal(PriceListRules.DefaultPriceListNumber, priceList.Number);
    }

    [Fact]
    public void Create_Always_EveryPriceHasWasteStreamAndAllSegments()
    {
        Assert.True(_version.Prices.Count > 690);
        Assert.All(_version.Prices, p =>
        {
            Assert.NotNull(p.WasteStream);
            Assert.All(Enum.GetValues<CustomerSegment>(), s => Assert.NotNull(p.GetCustomerPricePerKg(s)));
        });
    }

    [Fact]
    public void Create_SeveralListsOnNewestDate_TakesTerminalList()
    {
        // 10-Jern - Færdig: lists 4, 15, 15000 and others all start 06-10-2026; list 4 has 2.30.
        Assert.Equal(2.3m, _version.FindPrice("113210")!.GetCustomerPricePerKg(CustomerSegment.A));
    }

    [Fact]
    public void Create_AnyFraction_TakesTerminalPriceFromListFourAndBranchPriceFromListSix()
    {
        var price = _version.FindPrice("431074")!;

        Assert.Equal(-0.326m, price.TerminalPricePerKg);
        Assert.Equal(0.895m, price.BranchPricePerKg);
    }

    [Fact]
    public void Create_Always_VersionIsValidFromNewestStartDate()
    {
        Assert.Equal(new DateOnly(2026, 10, 9), _version.ValidFrom);
    }
}
