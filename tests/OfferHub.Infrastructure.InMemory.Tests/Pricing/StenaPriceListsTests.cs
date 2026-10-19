using OfferHub.Domain.Pricing;
using OfferHub.Infrastructure.InMemory.Pricing;

namespace OfferHub.Infrastructure.InMemory.Tests.Pricing;

public class StenaPriceListsTests
{
    private static readonly IReadOnlyDictionary<int, PriceList> _priceLists = StenaPriceLists.Create().ToDictionary(p => p.Number);

    private static PriceListVersion Version(int number) => Assert.Single(_priceLists[number].Versions);

    [Fact]
    public void Create_Always_PublishesEveryListOfTheExportIncludingTheDefaultList()
    {
        Assert.True(_priceLists.Count > 1000);
        Assert.Contains(PriceListRules.DefaultPriceListNumber, _priceLists.Keys);
        Assert.Contains(PriceListRules.SmallCustomerPriceListNumber, _priceLists.Keys);
        Assert.Contains(33, _priceLists.Keys);
    }

    [Fact]
    public void Create_Always_EveryPriceHasWasteStreamAndAllSegments()
    {
        var version = Version(PriceListRules.DefaultPriceListNumber);

        Assert.True(version.Prices.Count > 600);
        Assert.All(version.Prices, p =>
        {
            Assert.NotNull(p.WasteStream);
            Assert.All(Enum.GetValues<CustomerSegment>(), s => Assert.NotNull(p.GetCustomerPricePerKg(s)));
        });
    }

    [Theory]
    [InlineData(4, 2.3)]
    [InlineData(15, 0.625)]
    [InlineData(15000, 0.875)]
    public void Create_SameFractionOnSeveralLists_EachListHasItsOwnCustomerPrice(int priceListNumber, decimal expected)
    {
        // 10-Jern - Færdig.
        Assert.Equal(expected, Version(priceListNumber).FindPrice("113210")!.GetCustomerPricePerKg(CustomerSegment.A));
    }

    [Theory]
    [InlineData(4)]
    [InlineData(15000)]
    public void Create_AnyList_TakesTerminalPriceFromListFourAndBranchPriceFromListSix(int priceListNumber)
    {
        var price = Version(priceListNumber).FindPrice("431074")!;

        Assert.Equal(-0.326m, price.TerminalPricePerKg);
        Assert.Equal(0.895m, price.BranchPricePerKg);
    }

    [Theory]
    [InlineData(4, 2026, 10, 9)]
    [InlineData(33, 2026, 10, 1)]
    public void Create_AnyList_VersionIsValidFromNewestStartDateOnThatList(int priceListNumber, int year, int month, int day)
    {
        Assert.Equal(new DateOnly(year, month, day), Version(priceListNumber).ValidFrom);
    }

    [Fact]
    public void Create_KnownLists_AreNamedAfterTheirUse()
    {
        Assert.Equal("Prisliste 15000 (standard)", _priceLists[PriceListRules.DefaultPriceListNumber].Name);
        Assert.Equal("Prisliste 33", _priceLists[33].Name);
    }
}
